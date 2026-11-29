using System.Collections.Generic;
using UnityEngine;

// Instantanea del "ataque en curso" del atacante, capturada al inicio de Unidad.RecibirDanio
// (antes de cualquier await) para que el calculo no dependa de cuando se resuelva el impacto.
public struct ContextoGolpeArma
{
    public bool valido;
    public bool golpeInicial;
    public bool venganza;
    public bool impulso;
    public bool esforzado;
    public bool contraataque;
}

// Runtime de los modificadores procedurales del arma equipada. Se agrega a la unidad al iniciar el combate
// (solo si el arma tiene modificadores) y expone los puntos de integracion que usa Unidad.RecibirDanio.
// Una unidad sin este componente (modsArma == null) no sufre ningun cambio de comportamiento.
public class ModificadoresArmaUnidad : MonoBehaviour
{
    private const string NombreBuffPasivo = "Modificadores de arma";
    private const int TierMinimoElite = 2;     // tierEnemigo >= 2 se considera elite (los elites de encuentro salen de tier 2+)
    private const int DadoRemateCritico = 6;   // "dados de daño crítico" = d6

    public EfectosArmaCompilados fx = new EfectosArmaCompilados();
    private Unidad unidad;

    // Estado por combate.
    private bool primerAtaqueUsado;
    private bool venganzaActiva;
    private bool impulsoActivo;

    // Sesion de ataque (una habilidad hostil o un contraataque).
    private bool enAtaque;
    private ContextoGolpeArma sesion;
    private int ataqueTemporal;
    private bool venganzaRearmada;
    private bool impulsoRearmado;

    // ------------------------------------------------------------------ Configuracion

    // Agrega al fx los modificadores procedurales de los accesorios equipados (sus efectos se reparten por campo:
    // el arma consume los ofensivos, la armadura/equipo los defensivos y los de tipo Ef).
    public static void CompilarAccesorios(EfectosArmaCompilados fx, Accesorio a1, Accesorio a2)
    {
        if (fx == null) { return; }
        if (a1 != null && a1.procedural != null) { GeneradorArmasProcedurales.CompilarManuales(a1.procedural.positivos, fx); }
        if (a2 != null && a2.procedural != null) { GeneradorArmasProcedurales.CompilarManuales(a2.procedural.positivos, fx); }
    }

    private static bool TieneProcedural(Accesorio a)
    {
        return a != null && a.procedural != null && a.procedural.TieneModificadores();
    }

    public static void Configurar(Unidad unidad, Arma arma, Accesorio acc1 = null, Accesorio acc2 = null)
    {
        bool tieneProcedural = arma != null && arma.procedural != null && arma.procedural.TieneModificadores();
        bool tieneManuales = arma != null && arma.modificadoresEquipo != null && arma.modificadoresEquipo.Count > 0;
        bool tieneAccesorios = TieneProcedural(acc1) || TieneProcedural(acc2);
        if (unidad == null || (!tieneProcedural && !tieneManuales && !tieneAccesorios))
        {
            return;
        }

        EfectosArmaCompilados fx = GeneradorArmasProcedurales.Compilar(arma != null ? arma.procedural : null);
        if (tieneManuales) { GeneradorArmasProcedurales.CompilarManuales(arma.modificadoresEquipo, fx); }
        CompilarAccesorios(fx, acc1, acc2);

        // Solo accesorios: el componente del arma se crea unicamente si traen efectos ofensivos.
        if (!tieneProcedural && !tieneManuales && !fx.TieneEfectosDeArma())
        {
            return;
        }

        ModificadoresArmaUnidad m = unidad.GetComponent<ModificadoresArmaUnidad>();
        if (m == null) { m = unidad.gameObject.AddComponent<ModificadoresArmaUnidad>(); }
        m.unidad = unidad;
        m.fx = fx;
        m.primerAtaqueUsado = false;
        m.venganzaActiva = false;
        m.impulsoActivo = false;
        m.enAtaque = false;
        unidad.modsArma = m;

        // Efectos de impacto: se suman a los debuffs de impacto existentes del arma.
        if (unidad.debuffsImpactoArma == null) { unidad.debuffsImpactoArma = new List<DebuffImpactoArmaData>(); }
        unidad.debuffsImpactoArma.AddRange(fx.impactos);

        // Stats pasivos mediante un Buff oculto permanente (igual que el bonus por nivelMejora).
        if (fx.ataque != 0 || fx.critDado != 0 || fx.critDanioPct != 0 || fx.penetracion != 0)
        {
            Buff buff = new Buff();
            buff.buffNombre = NombreBuffPasivo;
            buff.boolfDebufftBuff = true;
            buff.cantAtaque += fx.ataque;
            buff.cantCritDado += fx.critDado;
            buff.cantCritDaño += fx.critDanioPct;
            buff.cantPenetracionArmadura += fx.penetracion;
            buff.esBuffVisibleUI = false;
            buff.DuracionBuffRondas = -1;
            buff.AplicarBuff(unidad);
            ComponentCopier.CopyComponent(buff, unidad.gameObject);
        }
    }

    // Modificadores "contra tag" de la armadura equipada: reducciones de daño recibido segun el tag del atacante.
    // Sin modificadores no se toca la unidad (unidad.reduccionesContraTag queda null).
    public static void ConfigurarArmadura(Unidad unidad, Armadura armadura, Accesorio acc1 = null, Accesorio acc2 = null)
    {
        if (unidad == null)
        {
            return;
        }

        bool tieneManuales = armadura != null && armadura.modificadoresEquipo != null && armadura.modificadoresEquipo.Count > 0;
        bool tieneProcedural = armadura != null && armadura.procedural != null && armadura.procedural.TieneModificadores();
        bool tieneAccesorios = TieneProcedural(acc1) || TieneProcedural(acc2);
        if (!tieneManuales && !tieneProcedural && !tieneAccesorios)
        {
            return;
        }

        // Efectos compilados desde los modificadores procedurales y los cargados a mano en el prefab (armadura + accesorios).
        EfectosArmaCompilados fx = GeneradorArmasProcedurales.Compilar(armadura != null ? armadura.procedural : null);
        if (tieneManuales) { GeneradorArmasProcedurales.CompilarManuales(armadura.modificadoresEquipo, fx); }
        CompilarAccesorios(fx, acc1, acc2);

        unidad.reduccionesContraTag = fx.reduccionContraTag.Count > 0 ? fx.reduccionContraTag : null;

        // Efectos de combate de la armadura procedural (reducciones, represalias, regeneracion, etc.).
        ModificadoresArmaduraUnidad.Configurar(unidad, fx);
    }

    // ------------------------------------------------------------------ Sesion de ataque

    // Devuelve true si abrio la sesion (el llamador debe cerrarla con FinalizarAtaque).
    public bool IniciarAtaque(bool hostil, bool esforzado, bool contraataque)
    {
        if (!hostil || enAtaque) { return false; }

        enAtaque = true;
        sesion = new ContextoGolpeArma
        {
            valido = true,
            golpeInicial = !primerAtaqueUsado,
            venganza = venganzaActiva,
            impulso = impulsoActivo,
            esforzado = esforzado,
            contraataque = contraataque
        };
        venganzaRearmada = false;
        impulsoRearmado = false;

        if (esforzado && fx.precisionPresionAtaque != 0 && unidad != null)
        {
            ataqueTemporal = fx.precisionPresionAtaque;
            unidad.mod_Ataque += ataqueTemporal;
        }
        return true;
    }

    public void FinalizarAtaque()
    {
        if (!enAtaque) { return; }
        enAtaque = false;

        if (ataqueTemporal != 0 && unidad != null)
        {
            unidad.mod_Ataque -= ataqueTemporal;
        }
        ataqueTemporal = 0;

        primerAtaqueUsado = true;
        if (sesion.venganza && !venganzaRearmada) { venganzaActiva = false; }
        if (sesion.impulso && !impulsoRearmado) { impulsoActivo = false; }
        sesion = default(ContextoGolpeArma);
    }

    public ContextoGolpeArma Snapshot()
    {
        return enAtaque ? sesion : new ContextoGolpeArma { valido = true };
    }

    public static ContextoGolpeArma CapturarContexto(Unidad atacante)
    {
        if (atacante == null || atacante.modsArma == null) { return default(ContextoGolpeArma); }
        return atacante.modsArma.Snapshot();
    }

    // ------------------------------------------------------------------ Punto 1: dano entrante (antes de mitigacion)

    // Bonus de daño critico (mod_CriticoDañoBonus) para cualquier atacante + condicionales del arma procedural.
    // Los porcentajes se suman entre si y se aplican una sola vez sobre el dano.
    public static float AjustarDanioEntrante(ContextoGolpeArma ctx, Unidad atacante, Unidad objetivo, float danio, int tipoDanio, bool esCritico)
    {
        if (atacante == null || objetivo == null || atacante == objetivo || danio <= 0f) { return danio; }

        float pct = 0f;

        // La armadura puede reducir (%) solo el daño ADICIONAL del critico: el bonus de daño critico del atacante y los dados de remate.
        float factorCritico = 1f;
        if (esCritico)
        {
            int reduccionCritico = (objetivo.modsArmadura != null ? objetivo.modsArmadura.ReduccionCriticoAdicionalPct : 0) + EquipoEfectos.ReduccionCriticoAura(objetivo);
            factorCritico = Mathf.Clamp01(1f - reduccionCritico / 100f);
        }

        // Accesorios: auras y efectos personales de daño (físico, elemental, contra afligidos, élites, heridos, etc.).
        pct += EquipoEfectos.BonusDanioPct(atacante, objetivo, tipoDanio);

        // Bestiario: estudio completo (nivel 4) del enemigo = +% de dano de todos tus personajes. No rige en el tutorial.
        if (!TutorialDeCombateActivo()) { pct += BestiarioReglas.ObtenerBonusDanioContra(atacante, objetivo); }

        if (esCritico && atacante.mod_CriticoDañoBonus != 0f && !TutorialDeCombateActivo())
        {
            pct += atacante.mod_CriticoDañoBonus > 0f ? atacante.mod_CriticoDañoBonus * factorCritico : atacante.mod_CriticoDañoBonus;
        }

        ModificadoresArmaUnidad m = atacante.modsArma;
        if (m != null)
        {
            EfectosArmaCompilados f = m.fx;
            bool fisico = tipoDanio >= 1 && tipoDanio <= 3;

            // Remate critico: dados extra (se suman a la base antes de aplicar los porcentajes).
            if (esCritico && f.remateCriticoDados > 0 && TieneBuffNombre(objetivo, "Herida"))
            {
                int extra = 0;
                for (int i = 0; i < f.remateCriticoDados; i++) { extra += Random.Range(1, DadoRemateCritico + 1); }
                danio += extra * factorCritico;
            }

            if (fisico) { pct += f.danioFisicoPct; }

            if (f.cazadorAfligidosPct != 0 || f.explotacionPct != 0)
            {
                int negativos = ContarEstadosNegativos(objetivo);
                if (negativos > 0)
                {
                    pct += f.cazadorAfligidosPct;
                    pct += f.explotacionPct * negativos;
                }
            }

            if (f.ejecucionPct != 0) { pct += f.ejecucionPct * PasosVidaPerdida(objetivo); }
            if (f.primerGolpePct != 0 && objetivo.HP_actual >= objetivo.mod_maxHP) { pct += f.primerGolpePct; }
            if (ctx.golpeInicial) { pct += f.golpeInicialPct; }
            if (ctx.venganza) { pct += f.venganzaPct; }
            if (f.furiaPct != 0) { pct += f.furiaPct * PasosVidaPerdida(atacante); }
            if (ctx.esforzado) { pct += f.esforzadoPct; }
            if (f.certeroPct != 0 && objetivo.ObtenerdefensaActual() < objetivo.mod_Defensa) { pct += f.certeroPct; }
            if (ctx.contraataque) { pct += f.contraataquePct; }
            if (ctx.impulso) { pct += f.impulsoPct; }
            if (fisico && f.castigoBlindajePct != 0) { pct += f.castigoBlindajePct * Mathf.Max(0f, objetivo.ObtenerArmaduraActual()); }
            if (esCritico && f.cazadorElitesCritPct != 0 && EsEliteOJefe(objetivo)) { pct += f.cazadorElitesCritPct; }

            // Contra tag: cada modificador suma una sola vez si el objetivo tiene su tag (da igual cuantos otros tags tenga).
            if (f.bonusContraTag.Count > 0 && SonBandosOpuestos(atacante, objetivo) && !TutorialDeCombateActivo())
            {
                for (int i = 0; i < f.bonusContraTag.Count; i++)
                {
                    if (objetivo.TieneTag(f.bonusContraTag[i].tag)) { pct += f.bonusContraTag[i].danioPct; }
                }
            }
        }

        if (pct == 0f) { return danio; }
        return danio * Mathf.Max(0f, 1f + pct / 100f);
    }

    // Ataque extra (estadistica de ataque) del arma contra los tags del objetivo. Se suma a mod_Ataque en la tirada de ataque
    // y en la probabilidad mostrada. Cada modificador cuenta una sola vez aunque el objetivo tenga varios tags.
    public static int BonusAtaqueContraTag(Unidad atacante, Unidad objetivo)
    {
        if (atacante == null || objetivo == null) { return 0; }

        // Bonus de Ataque de accesorios (auras y efectos personales): se suma junto al del arma "contra tag".
        int total = EquipoEfectos.BonusAtaque(atacante, objetivo);

        if (atacante.modsArma == null) { return total; }
        List<BonusContraTagFx> lista = atacante.modsArma.fx.bonusContraTag;
        if (lista.Count == 0 || !SonBandosOpuestos(atacante, objetivo) || TutorialDeCombateActivo()) { return total; }

        for (int i = 0; i < lista.Count; i++)
        {
            if (objetivo.TieneTag(lista[i].tag)) { total += lista[i].ataque; }
        }
        return total;
    }

    // Reduccion de daño recibido (%) de la armadura segun los tags del atacante. Se suma a la reduccion global
    // (mismo clamp y mismo redondeo unico). Devuelve 0 si no hay atacante enemigo o la armadura no tiene el modificador.
    public static int ReduccionContraTagAtacante(Unidad defensor, Unidad atacante)
    {
        if (defensor == null || atacante == null || defensor.reduccionesContraTag == null) { return 0; }
        if (!SonBandosOpuestos(defensor, atacante) || TutorialDeCombateActivo()) { return 0; }

        int total = 0;
        List<ReduccionContraTagFx> lista = defensor.reduccionesContraTag;
        for (int i = 0; i < lista.Count; i++)
        {
            if (atacante.TieneTag(lista[i].tag)) { total += lista[i].pct; }
        }
        return total;
    }

    // Los bonus "contra tag" solo rigen entre bandos distintos (no con fuego amigo). Sin casilla no se descarta el efecto.
    private static bool SonBandosOpuestos(Unidad a, Unidad b)
    {
        if (a == null || b == null || a == b) { return false; }
        if (a.CasillaPosicion == null || b.CasillaPosicion == null) { return true; }
        return a.CasillaPosicion.lado != b.CasillaPosicion.lado;
    }

    // ------------------------------------------------------------------ Punto 2: dano ya aplicado

    public static void AlInfligirDanio(Unidad atacante, Unidad objetivo, int danioTotal, float hpAntes)
    {
        if (atacante == null || objetivo == null || atacante == objetivo || danioTotal <= 0) { return; }
        ModificadoresArmaUnidad m = atacante.modsArma;
        if (m == null) { return; }
        EfectosArmaCompilados f = m.fx;

        // Robo de vida sobre el daño efectivo (no cuenta el exceso sobre la vida restante).
        if (f.roboVidaPct > 0)
        {
            float efectivo = hpAntes > 0f ? Mathf.Min(danioTotal, hpAntes) : danioTotal;
            int cura = Mathf.Max(1, Mathf.RoundToInt(efectivo * f.roboVidaPct / 100f));
            atacante.RecibirCuracion(cura, false);
        }

        // Ruptura: deterioro adicional de Armadura, respetando las reglas propias de cada objetivo.
        for (int i = 0; i < f.ruptura; i++) { objetivo.ReducirArmaduraPorGolpeProtegido(danioTotal); }

        // Golpe preciso: deterioro adicional de Defensa (con el tope existente).
        if (f.golpePreciso > 0) { objetivo.AplicarDeterioroDefensaExtra(f.golpePreciso); }
    }

    public static void AlMatar(Unidad atacante, Unidad victima)
    {
        if (atacante == null || victima == null || atacante == victima) { return; }
        ModificadoresArmaUnidad m = atacante.modsArma;
        if (m == null) { return; }

        bool enemigos = atacante.CasillaPosicion != null && victima.CasillaPosicion != null
            && atacante.CasillaPosicion.lado != victima.CasillaPosicion.lado;
        if (!enemigos) { return; }

        EfectosArmaCompilados f = m.fx;

        if (f.curaAlMatarPct > 0)
        {
            float cura = atacante.mod_maxHP * f.curaAlMatarPct / 100f;
            if (cura > 0f) { atacante.RecibirCuracion(cura, false); }
        }

        if (f.revitalizantePA > 0)
        {
            int libre = Mathf.FloorToInt(atacante.mod_maxAccionP - atacante.ObtenerAPActual());
            int ganancia = Mathf.Min(f.revitalizantePA, libre);
            if (ganancia > 0) { atacante.CambiarAPActual(ganancia); }
        }

        if (f.impulsoPct > 0)
        {
            m.impulsoActivo = true; // no acumulable
            m.impulsoRearmado = true;
        }
    }

    // El portador recibio daño real: arma Venganza.
    public void AlRecibirDanio()
    {
        if (fx.venganzaPct <= 0) { return; }
        venganzaActiva = true; // no acumulable
        venganzaRearmada = true;
    }

    // ------------------------------------------------------------------ Punto 3: criticos elementales del daño adicional

    // El daño elemental adicional habilita el efecto critico de su elemento (escalado con ese daño).
    // Si el golpe base ya es de ese elemento, el efecto critico existente ya se aplico: no se duplica.
    public static void AplicarCriticosElementales(Unidad atacante, Unidad objetivo, int[] bonusPorElemento, int tipoGolpe)
    {
        if (atacante == null || objetivo == null || bonusPorElemento == null) { return; }
        ModificadoresArmaUnidad m = atacante.modsArma;
        if (m == null) { return; }

        for (int tipo = 4; tipo <= 11; tipo++)
        {
            if (tipo == 10 || tipo == tipoGolpe || tipo >= m.fx.elementoCritico.Length) { continue; }
            int bonus = bonusPorElemento[tipo];
            if (bonus <= 0 || !m.fx.elementoCritico[tipo]) { continue; }

            switch (tipo)
            {
                case 4: if (bonus / 3 > 0) { Estados.Aplicar_Ardiendo(objetivo, bonus / 3, atacante); } break;
                case 5: if (bonus / 4 > 0) { Estados.Aplicar_Congelado(objetivo, bonus / 4, atacante); } break;
                case 6: Estados.Aplicar_Aturdido(objetivo, 1, atacante); break;
                case 7: if (bonus / 5 > 0) { Estados.Aplicar_Acido(objetivo, bonus / 5, atacante); } break;
                case 8:
                    if (!objetivo.IntentarResistenciaEstado("Resistencias reducidas", atacante)) { objetivo.estado_ResistenciasReducidas += 1; }
                    break;
                case 9:
                    if (Random.Range(0, 100) < (bonus / 2)) { objetivo.HP_actual = 0f; } // mismo efecto que el critico necrotico existente
                    break;
                case 11:
                    if (objetivo.TiradaSalvacion(3, 17) && !objetivo.IntentarResistenciaEstado("Condenado", atacante))
                    {
                        Buff buff = new Buff();
                        buff.buffNombre = "Condenado";
                        buff.boolfDebufftBuff = false;
                        buff.DuracionBuffRondas = -1;
                        buff.cantAtaque -= 1;
                        buff.cantResDiv -= 5;
                        buff.AplicarBuff(objetivo);
                        ComponentCopier.CopyComponent(buff, objetivo.gameObject);
                    }
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ Utilidades de combate

    private static bool TutorialDeCombateActivo()
    {
        BattleManager bm = BattleManager.Instance;
        return bm != null && bm.scTutorialCombate != null && bm.scTutorialCombate.tutorialCombateActivo;
    }

    private static bool TieneBuffNombre(Unidad u, string nombre)
    {
        return u.TieneBuffNombre(nombre);
    }

    // Estados negativos distintos: varias acumulaciones del mismo estado cuentan como uno.
    public static int ContarEstadosNegativos(Unidad u)
    {
        if (u == null) { return 0; }
        HashSet<string> distintos = new HashSet<string>();
        if (u.estado_ardiendo > 0) { distintos.Add("ardiendo"); }
        if (u.estado_congelado > 0) { distintos.Add("congelado"); }
        if (u.estado_aturdido > 0) { distintos.Add("aturdido"); }
        if (u.estado_inmovil > 0) { distintos.Add("inmovil"); }
        if (u.estado_acido > 0) { distintos.Add("acido"); }
        if (u.estado_sangrado > 0) { distintos.Add("sangrado"); }
        if (u.estado_veneno > 0) { distintos.Add("veneno"); }
        if (u.estado_Condenado > 0) { distintos.Add("Condenado"); }
        if (u.estado_ResistenciasReducidas > 0) { distintos.Add("Resistencias reducidas"); }

        Buff[] buffs = u.GetComponents<Buff>();
        for (int i = 0; i < buffs.Length; i++)
        {
            Buff b = buffs[i];
            if (b != null && !b.RemocionAplicada && !b.boolfDebufftBuff && !string.IsNullOrEmpty(b.buffNombre)) { distintos.Add(b.buffNombre); }
        }
        return distintos.Count;
    }

    // Pasos completos de 25% de vida maxima perdida (0..3).
    public static int PasosVidaPerdida(Unidad u)
    {
        if (u == null || u.mod_maxHP <= 0f) { return 0; }
        float perdidoPct = (1f - Mathf.Clamp01(u.HP_actual / u.mod_maxHP)) * 100f;
        return Mathf.Clamp(Mathf.FloorToInt(perdidoPct + 0.001f) / 25, 0, 4);
    }

    public static bool EsEliteOJefe(Unidad u)
    {
        if (u == null) { return false; }
        if (u.TieneTag("Jefe") || u.TieneTag("Elite")) { return true; }
        IAUnidad ia = u.GetComponent<IAUnidad>();
        return ia != null && ia.tierEnemigo >= TierMinimoElite;
    }
}
