using System.Collections.Generic;
using UnityEngine;

// Tipo de la habilidad hostil que esta resolviendo el atacante (la fija Habilidad al ejecutarse; para la IA se lee de
// IAUnidad.HabilidadIAEnEjecucion). Sin contexto (daño de estados, reacciones, etc.) los modificadores de equipo
// que dependen del tipo de ataque (distancia / cuerpo a cuerpo / area) no se aplican.
public struct ContextoHabilidadAtacante
{
    public bool valido;
    public bool melee;
    public bool area;
    public bool magico; // la habilidad tiene origenMagico = true
}

// Runtime de los modificadores procedurales de armadura y accesorios que se resuelven en combate. Se agrega a la unidad al
// iniciar el combate solo si el equipo tiene alguno. Una unidad sin este componente (modsArmadura == null) no cambia,
// salvo que reciba un aura de un aliado (ver EquipoEfectos).
// Las estadisticas planas (Armadura, Defensa, TS, resistencias, regeneracion de Vida, resistencia a estados, RM, atributos,
// daño elemental 1dX, evasion inicial) NO pasan por aqui: se suman en el propio item al generarlo y el sistema de equipo las aplica.
public class ModificadoresArmaduraUnidad : MonoBehaviour
{
    private const int MaxAcumulacionesAdaptativa = 3;
    private const int TurnosRegeneracionArmadura = 3;
    private const int GolpesParaMemoriaAcero = 3;
    private const int ImpactosParaSeptimaHerida = 7;

    public EfectosArmaCompilados fx = new EfectosArmaCompilados();
    private Unidad unidad;

    // Estado por combate (la unidad se crea nueva en cada combate, y Configurar lo reinicia).
    private bool segundaOportunidadUsada;
    private int acumulacionesAdaptativa;
    private int turnosPropios;
    private bool vitalidadAplicada;

    // Efectos que dependen del orden de acciones
    public int AtaqueTemporal { get; private set; }
    public int DefensaTemporal { get; private set; }
    public int ArmaduraTemporal { get; private set; }
    public int ResFuegoTemporal { get; private set; }
    public int FortalezaTemporal { get; private set; }
    private int turnosArmaduraTemporal;
    private int turnosResFuegoTemporal;
    private int turnosFortalezaTemporal;
    private bool habilidadUsadaEsteTurno;
    private bool relojRotoUsadoTurno;
    private bool campanaUsada;
    private bool corazonCenizaUsado;
    private int golpesRecibidosMemoria;
    private bool memoriaAceroLista;
    private int impactosInfligidos;

    public bool HabilidadUsadaEsteTurno { get { return habilidadUsadaEsteTurno; } }

    // ------------------------------------------------------------------ Configuracion

    public static void Configurar(Unidad unidad, EfectosArmaCompilados fx)
    {
        if (unidad == null || fx == null || !fx.TieneEfectosDeCombateArmadura())
        {
            return;
        }

        ModificadoresArmaduraUnidad m = unidad.GetComponent<ModificadoresArmaduraUnidad>();
        if (m == null) { m = unidad.gameObject.AddComponent<ModificadoresArmaduraUnidad>(); }

        m.unidad = unidad;
        m.fx = fx;
        m.segundaOportunidadUsada = false;
        m.acumulacionesAdaptativa = 0;
        m.turnosPropios = 0;
        m.AtaqueTemporal = 0; m.DefensaTemporal = 0; m.ArmaduraTemporal = 0; m.ResFuegoTemporal = 0; m.FortalezaTemporal = 0;
        m.turnosArmaduraTemporal = 0; m.turnosResFuegoTemporal = 0; m.turnosFortalezaTemporal = 0;
        m.habilidadUsadaEsteTurno = false; m.relojRotoUsadoTurno = false;
        m.campanaUsada = false; m.corazonCenizaUsado = false;
        m.golpesRecibidosMemoria = 0; m.memoriaAceroLista = false; m.impactosInfligidos = 0;
        unidad.modsArmadura = m;

        // Vitalidad: % de la Vida maxima efectiva mientras el equipo esta puesto. Se aplica una sola vez por unidad
        // (si se reconfigura no se duplica) y se registra para no convertirla en Vida permanente al terminar el combate.
        if (fx.vitalidadPct > 0 && !m.vitalidadAplicada)
        {
            float delta = Mathf.Round(unidad.mod_maxHP * fx.vitalidadPct / 100f);
            if (delta > 0f)
            {
                m.vitalidadAplicada = true;
                unidad.mod_maxHP += delta;
                if (unidad.HP_actual > 0f) { unidad.HP_actual = Mathf.Min(unidad.HP_actual + delta, unidad.mod_maxHP); }
                unidad.bonusVidaArmaduraAplicado += delta;
                unidad.ActualizarBarraVidaPropia();
            }
        }

        // Efectos de inicio de combate de accesorios
        int valentia = fx.ef[(int)Ef.ValentiaInicial];
        if (valentia > 0) { unidad.AjustarValentiaInicialSinLog(valentia); }

        int ligereza = fx.ef[(int)Ef.PiesLigeros];
        if (ligereza > 0) { Estados.Aplicar_MovimientoAbaratado(unidad, ligereza, unidad); }

        // Auras: se registra el portador y se recalculan las auras persistentes (Vida maxima fija) del bando.
        if (fx.TieneAura())
        {
            EquipoEfectos.RegistrarPortadorDeAura(unidad);
            EquipoEfectos.ActualizarAurasPersistentes(unidad);
        }
    }

    // ------------------------------------------------------------------ Contexto del ataque

    public static ContextoHabilidadAtacante CapturarContexto(Unidad atacante)
    {
        if (atacante == null) { return default(ContextoHabilidadAtacante); }

        ContextoHabilidadAtacante c = atacante.contextoHabilidadActual;
        if (c.valido) { return c; }

        IAUnidad ia = atacante.GetComponent<IAUnidad>();
        IAHabilidad h = ia != null ? ia.HabilidadIAEnEjecucion : null;
        if (h != null && h.esHostil)
        {
            return new ContextoHabilidadAtacante { valido = true, melee = h.esMelee, area = h.hAncho > 1, magico = h.origenMagico };
        }

        return default(ContextoHabilidadAtacante);
    }

    // ------------------------------------------------------------------ Reducciones y bonus de estadisticas

    // Reduccion porcentual de daño recibido de esta armadura/accesorios. Se suma a la reduccion global existente de la unidad
    // (mismo clamp 0-95 y un solo redondeo) dentro de Unidad.AplicarMitigacionDefensivaAlDanioRecibido.
    public int ReduccionPorcentual(int tipoDanio, ContextoHabilidadAtacante ctx)
    {
        int pct = 0;
        bool fisico = tipoDanio >= 1 && tipoDanio <= 3;

        if (fisico)
        {
            pct += fx.resFisicaPct;
            if (ctx.valido) { pct += ctx.melee ? fx.protCuerpoACuerpoPct : fx.protDistanciaPct; }
        }

        if (ctx.valido && ctx.area) { pct += fx.protAreaPct; }

        if (fx.ultimoBastionPct > 0 && unidad != null && unidad.mod_maxHP > 0f
            && unidad.HP_actual < unidad.mod_maxHP * 0.25f)
        {
            pct += fx.ultimoBastionPct;
        }

        if (acumulacionesAdaptativa > 0) { pct += acumulacionesAdaptativa * fx.adaptativaPctPorAcumulacion; }

        return pct;
    }

    // Reduccion (%) del daño ADICIONAL de un critico (bonus de daño critico del atacante y dados de remate).
    public int ReduccionCriticoAdicionalPct { get { return fx.resCriticoAdicionalPct; } }

    // Defensa desesperada: se evalua cada vez que se consulta la Defensa, asi se activa y desactiva sola y no se acumula.
    public int BonusDefensaDesesperada()
    {
        if (fx.defensaDesesperada <= 0 || unidad == null || unidad.mod_maxHP <= 0f) { return 0; }
        return unidad.HP_actual < unidad.mod_maxHP * 0.5f ? fx.defensaDesesperada : 0;
    }

    // ------------------------------------------------------------------ Eventos de combate

    // Protección contra críticos: convierte el crítico recibido en un impacto normal (sin efectos de crítico).
    public bool IntentarAnularCritico()
    {
        if (fx.protCriticoPct <= 0 || Random.Range(1, 101) > fx.protCriticoPct) { return false; }

        if (unidad != null)
        {
            unidad.GenerarTextoFlotante(T("Crítico anulado", "Critical negated", "Crítico anulado"), new Color(1f, 0.9f, 0.3f), FloatingTextContext.Resist);
            Log(T(" anula un golpe crítico (queda como impacto normal).", " negates a critical hit (it lands as a normal hit).", " anula um golpe crítico (vira um impacto normal)."));
        }
        return true;
    }

    // Resistencia al deterioro: probabilidad de evitar cada deterioro de Armadura (propia + aura).
    public bool EvitaDeterioro()
    {
        int chance = fx.evitarDeterioroPct + EquipoEfectos.Aura(unidad, Ef.EvitarDeterioroPct);
        return chance > 0 && Random.Range(1, 101) <= chance;
    }

    // Protección contra Sangrado / Veneno (se consulta antes que la resistencia general a estados).
    public bool IntentarProteccionEstado(string nombreEstado)
    {
        int chance = 0;
        if (nombreEstado == "Sangrado") { chance = fx.protSangradoPct; }
        else if (nombreEstado == "Veneno") { chance = fx.protVenenoPct; }

        return chance > 0 && Random.Range(1, 101) <= chance;
    }

    // Segunda oportunidad: una sola vez por combate, un daño que dejaria a la unidad a 0 la deja con 1 de Vida.
    // Devuelve true si se activo (danioTotal queda reducido para que la unidad conserve 1 de Vida).
    public bool IntentarSegundaOportunidad(ref int danioTotal)
    {
        if (!fx.segundaOportunidad || segundaOportunidadUsada || unidad == null) { return false; }
        if (danioTotal <= 0 || unidad.HP_actual < 1f || unidad.HP_actual - danioTotal >= 1f) { return false; }

        segundaOportunidadUsada = true;
        danioTotal = Mathf.Max(0, Mathf.FloorToInt(unidad.HP_actual - 1f));
        unidad.GenerarTextoFlotante(T("Segunda oportunidad", "Second chance", "Segunda chance"), new Color(1f, 0.9f, 0.3f), FloatingTextContext.Resist);
        Log(T(" sobrevive con 1 de Vida gracias a su equipo (Segunda oportunidad).", " survives with 1 HP thanks to its gear (Second Chance).", " sobrevive com 1 de Vida graças ao equipamento (Segunda chance)."));
        return true;
    }

    // Ultima chispa: ante un golpe letal (que ninguna proteccion evito), probabilidad de dañar al atacante antes de caer.
    public void IntentarUltimaChispa(Unidad causante)
    {
        int chance = fx.ef[(int)Ef.UltimaChispaPct];
        if (chance <= 0 || unidad == null || causante == null || causante == unidad || causante.HP_actual <= 0f) { return; }
        if (Random.Range(1, 101) > chance) { return; }

        int danio = SuerteCombate.TirarDanioUnity(unidad, 2, 6);
        Log(T(" libera su Última chispa contra " + NombreDe(causante) + " (" + danio + " Arcano).", " unleashes its Last Spark on " + NombreDe(causante) + " (" + danio + " Arcane).", " libera sua Última centelha contra " + NombreDe(causante) + " (" + danio + " Arcano).", " 对" + NombreDe(causante) + "释放最后火花（" + danio + " 奥术）。"));
        causante.RecibirDanioReflejado(danio, 8, unidad);
    }

    // Comienzo de turno de la unidad.
    public void AlInicioTurno()
    {
        if (unidad == null) { return; }

        turnosPropios++;
        habilidadUsadaEsteTurno = false;
        relojRotoUsadoTurno = false;

        // Efectos "hasta tu siguiente turno"
        AtaqueTemporal = 0;
        DefensaTemporal = 0;
        if (turnosArmaduraTemporal > 0 && --turnosArmaduraTemporal == 0) { ArmaduraTemporal = 0; }
        if (turnosResFuegoTemporal > 0 && --turnosResFuegoTemporal == 0) { ResFuegoTemporal = 0; }
        if (turnosFortalezaTemporal > 0 && --turnosFortalezaTemporal == 0) { FortalezaTemporal = 0; }

        // Regeneracion de Armadura cada 3 turnos (solo recupera Armadura perdida: nunca supera el maximo).
        if (fx.regenArmaduraCada3Turnos > 0 && turnosPropios % TurnosRegeneracionArmadura == 0 && unidad.estado_armaduraModificador > 0)
        {
            int recuperada = Mathf.Min(unidad.estado_armaduraModificador, fx.regenArmaduraCada3Turnos);
            if (recuperada > 0)
            {
                unidad.estado_armaduraModificador -= recuperada;
                Log(T(" regenera " + recuperada + " Armadura.", " regenerates " + recuperada + " Armor.", " regenera " + recuperada + " de Armadura.", " 恢复了 " + recuperada + " 点护甲。"));
                if (BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
                {
                    BattleManager.Instance.scUIInfoChar.RefrescarSiVisible(unidad);
                }
            }
        }

        // Campana del ultimo turno: con 1 de Vida al empezar el turno, recupera Vida (una vez por combate).
        int campana = fx.ef[(int)Ef.CampanaUltimoTurno];
        if (campana > 0 && !campanaUsada && unidad.HP_actual >= 1f && unidad.HP_actual <= 1f)
        {
            campanaUsada = true;
            Log(T(" suena la Campana del último turno.", " the Bell of the last turn rings.", " o Sino do último turno soa."));
            unidad.RecibirCuracion(campana, false);
        }
    }

    // La unidad uso una habilidad (hostil o no).
    public void AlUsarHabilidad(bool hostil)
    {
        if (unidad == null) { return; }
        habilidadUsadaEsteTurno = true;

        if (!hostil) { return; }

        // El precio del poder: perder Vida al atacar (nunca baja de 1).
        if (fx.ef[(int)Ef.PrecioPoderPct] > 0 && unidad.HP_actual > 1f)
        {
            unidad.HP_actual = Mathf.Max(1f, unidad.HP_actual - 2f);
            unidad.ActualizarBarraVidaPropia();
        }

        // Memoria del acero: el siguiente ataque tras 3 golpes recibidos ignora Armadura adicional.
        int memoria = fx.ef[(int)Ef.MemoriaAcero];
        if (memoria > 0 && memoriaAceroLista)
        {
            memoriaAceroLista = false;
            unidad.penetracionArmaduraHabilidadActual += memoria; // Habilidad restaura el valor anterior al terminar
        }
    }

    // Esfuerzo usado: Aliento prestado (Defensa hasta el siguiente turno).
    public void AlUsarEsfuerzo()
    {
        int aliento = fx.ef[(int)Ef.AlientoPrestado];
        if (aliento > 0) { DefensaTemporal = Mathf.Max(DefensaTemporal, aliento); }
    }

    // El portador recibio daño real (danioEfectivo > 0). "reflejado" = el daño ya era una represalia: no genera nada nuevo (sin bucles).
    public void AlRecibirDanioReal(Unidad causante, int danioEfectivo, bool reflejado, int tipoDanio)
    {
        if (reflejado || unidad == null || danioEfectivo <= 0) { return; }

        // Protección adaptativa: cada impacto que causa daño suma una acumulacion (maximo 3) hasta que termina el combate.
        if (fx.adaptativaPctPorAcumulacion > 0 && acumulacionesAdaptativa < MaxAcumulacionesAdaptativa)
        {
            acumulacionesAdaptativa++;
        }

        // Memoria del acero: cuenta los golpes recibidos.
        if (fx.ef[(int)Ef.MemoriaAcero] > 0 && !memoriaAceroLista && ++golpesRecibidosMemoria >= GolpesParaMemoriaAcero)
        {
            golpesRecibidosMemoria = 0;
            memoriaAceroLista = true;
        }

        // Ceniza que recuerda: tras recibir daño de Fuego, resistencia temporal a Fuego.
        int ceniza = fx.ef[(int)Ef.CenizaRecuerdaPct];
        if (ceniza > 0 && tipoDanio == 4)
        {
            ResFuegoTemporal = Mathf.Max(ResFuegoTemporal, ceniza);
            turnosResFuegoTemporal = 2;
        }

        // Corazon de ceniza: al caer por debajo del 25% de Vida, daña con Fuego a los enemigos adyacentes (una vez por combate).
        int corazon = fx.ef[(int)Ef.CorazonCenizaDano];
        if (corazon > 0 && !corazonCenizaUsado && unidad.HP_actual > 0f && unidad.mod_maxHP > 0f && unidad.HP_actual < unidad.mod_maxHP * 0.25f)
        {
            corazonCenizaUsado = true;
            List<Unidad> enemigos = unidad.ObtenerListaEnemigos();
            for (int i = 0; i < enemigos.Count; i++)
            {
                Unidad e = enemigos[i];
                if (e != null && e.HP_actual > 0f && EnemigoAdyacente(unidad, e)) { e.RecibirDanioReflejado(corazon, 4, unidad); }
            }
            Log(T(" estalla en llamas (Corazón de ceniza).", " bursts into flames (Ashen Heart).", " explode em chamas (Coração de cinza)."));
        }

        if (causante == null || causante == unidad || causante.HP_actual <= 0f) { return; }

        // Represalia: devuelve un % del daño efectivo recibido.
        if (fx.represaliaPct > 0)
        {
            int devuelto = Mathf.RoundToInt(danioEfectivo * fx.represaliaPct / 100f);
            if (devuelto > 0)
            {
                Log(T(" devuelve " + devuelto + " de daño a " + NombreDe(causante) + ".", " returns " + devuelto + " damage to " + NombreDe(causante) + ".", " devolve " + devuelto + " de dano a " + NombreDe(causante) + ".", " 将 " + devuelto + " 点伤害返还给" + NombreDe(causante) + "。"));
                causante.RecibirDanioReflejado(devuelto, 10, unidad);
            }
        }

        // Represalia elemental: el atacante tira Reflejos (DC 9 + tier); si falla recibe 1d{caras} del elemento del modificador.
        for (int tipo = 4; tipo <= 11; tipo++)
        {
            int caras = fx.represaliaElemCaras[tipo];
            if (caras <= 0) { continue; }
            if (causante.HP_actual <= 0f) { break; }

            bool noSeSalva = causante.TiradaSalvacion(2, fx.represaliaElemDC[tipo]); // 2 = Reflejos
            if (!noSeSalva) { continue; }

            int danio = SuerteCombate.TirarDanioUnity(unidad, 1, caras);
            causante.RecibirDanioReflejado(danio, tipo, unidad);
        }
    }

    // El portador esquivo un ataque (fallo del atacante): La sombra que sigue.
    public void AlEsquivar()
    {
        int chance = fx.ef[(int)Ef.SombraSigueePct];
        if (chance > 0 && Random.Range(1, 101) <= chance) { AtaqueTemporal = Mathf.Max(AtaqueTemporal, 1); }
    }

    // Fallo una salvacion Mental: Rezo sin dioses.
    public void AlFallarSalvacion(int tipoSalvacion)
    {
        int rezo = fx.ef[(int)Ef.RezoSinDioses];
        if (rezo > 0 && tipoSalvacion == 3)
        {
            FortalezaTemporal = Mathf.Max(FortalezaTemporal, rezo);
            turnosFortalezaTemporal = 1;
        }
    }

    // Recibio Sangrado: Sangre de hierro.
    public void AlRecibirSangrado()
    {
        int hierro = fx.ef[(int)Ef.SangreHierro];
        if (hierro > 0)
        {
            ArmaduraTemporal = Mathf.Max(ArmaduraTemporal, hierro);
            turnosArmaduraTemporal = 2;
        }
    }

    // El portador infligio daño (danio > 0).
    public void AlInfligirDanio(Unidad objetivo, int danio, int tipoDanio)
    {
        if (unidad == null || objetivo == null || danio <= 0) { return; }
        // Herida persistente
        int herida = fx.ef[(int)Ef.HeridaPersistentePct];
        if (herida > 0 && objetivo.HP_actual > 0f && Random.Range(1, 101) <= herida) { objetivo.RecibirHerida(); }

        // Hambre del vacio: roba Vida al infligir daño Necrotico.
        int hambre = fx.ef[(int)Ef.HambreVacio];
        if (hambre > 0 && tipoDanio == 9) { unidad.RecibirCuracion(hambre, false); }

        // Septima herida: cada septimo impacto causa daño verdadero adicional.
        int septima = fx.ef[(int)Ef.SeptimaHerida];
        if (septima > 0 && ++impactosInfligidos % ImpactosParaSeptimaHerida == 0 && objetivo.HP_actual > 0f)
        {
            objetivo.RecibirDanioReflejado(septima, 10, unidad);
        }
    }

    // El portador derroto a un enemigo.
    public void AlMatar()
    {
        if (unidad == null) { return; }

        int cura = fx.ef[(int)Ef.EcoVerdugoCura];
        if (cura > 0) { unidad.RecibirCuracion(cura, false); }

        int gloria = fx.ef[(int)Ef.ValentiaGloria];
        if (gloria > 0)
        {
            unidad.SumarValentia(gloria, NombreDe(unidad) + T(" se enorgullece de su victoria", " takes pride in the victory", " se orgulha da vitória"));
        }

        int moneda = fx.ef[(int)Ef.MonedaCondenadosPct];
        if (moneda > 0 && Random.Range(1, 101) <= moneda)
        {
            switch (Random.Range(0, 5))
            {
                case 0: unidad.RecibirCuracion(3, false); break;
                case 1: unidad.CambiarAPActual(1); break;
                case 2: unidad.SumarValentia(1, NombreDe(unidad) + T(" recibe la moneda de los condenados", " receives the coin of the condemned", " recebe a moeda dos condenados")); break;
                case 3: unidad.estado_evasion += 1; break;
                default: unidad.barreraDeDanio += 2f; break;
            }
        }
    }

    // Reloj roto: una vez por turno, al quedarse con 0 PA, probabilidad de recuperar 1 PA.
    public bool PuedeRelojRoto()
    {
        if (relojRotoUsadoTurno) { return false; }
        int chance = fx.ef[(int)Ef.RelojRotoPct];
        if (chance <= 0 || Random.Range(1, 101) > chance) { return false; }
        relojRotoUsadoTurno = true;
        return true;
    }

    // ------------------------------------------------------------------ Utilidades

    private static bool EnemigoAdyacente(Unidad a, Unidad e)
    {
        Casilla ca = a.CasillaPosicion;
        Casilla ce = e.CasillaPosicion;
        if (ca == null || ce == null || ca.lado == ce.lado) { return false; }
        // Frentes enfrentados: ambas unidades en la primera fila y a una fila de distancia como maximo.
        return ca.posX >= 3 && ce.posX >= 3 && Mathf.Abs(ca.posY - ce.posY) <= 1;
    }

    private void Log(string sufijo)
    {
        if (BattleManager.Instance == null || unidad == null) { return; }
        BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(NombreDe(unidad) + sufijo));
    }

    private static string NombreDe(Unidad u)
    {
        return TRADU.i != null ? TRADU.i.Traducir(u.uNombre) : u.uNombre;
    }

    private static string T(string es, string en, string pt, string zh = null)
    {
        int idioma = CatalogoModificadoresArma.IdiomaActual();
        return idioma == 1 ? TextosEquipoZh.Z(en, zh) : idioma == 2 ? pt : es;
    }
}
