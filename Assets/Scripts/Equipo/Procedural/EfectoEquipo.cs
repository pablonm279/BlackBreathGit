using System;
using System.Collections.Generic;
using UnityEngine;

// Efectos de equipo que se resuelven en combate y que pueden venir de un modificador propio (valor "personal", se suma)
// o de un aura (se toma el MAYOR de las auras del mismo tipo que alcanzan a la unidad). Los indices son solo runtime
// (lo que se guarda en las partidas son los ids de modificador, no estos valores).
public enum Ef
{
    // ---- Auras / estadisticas dinamicas
    TSMental, TSFortaleza, TSReflejos, Ataque, Defensa, Armadura, RegenVida, DanioFisicoPct, RM, ResFisicaPct, ResElemPct,
    Iniciativa, ResCritAdicionalPct, ResEstadosPct, EvitarDeterioroPct, RecuperaEsfuerzo, CeleridadPct, SangreFriaPct,
    VidaMaxFija, AtaqueVsAfligidos, DanioVsAfligidosPct, DefensaVsDistancia, DanioEliteJefePct, EvitarSangradoPct,
    EvitarVenenoPct, ResDirectaDivNecro, Penetracion, ResAreaPct, AtaquePrimerAtaque, CritChancePct, FortalezaBajaVida,
    CuracionRecibidaPct, TSVinculo, EcoBuffPct, AnclaPct, CenizasDano, EscarchaDano, DefensaPrimerAtaque, DisciplinaPct,
    RedencionCura, TSMentalVsMagia,
    ResPctFuego, ResPctHielo, ResPctRayo, ResPctAcido, ResPctArcano, ResPctNecro, ResPctDivino,
    // ---- Solo personales
    DanioVsHeridosPct, DanioElementalGeneralPct, SangreEspesaPct, AntidotoPct, HeridaPersistentePct, CorazonCenizaDano,
    RelojRotoPct, JuramentoCaidoPct, EcoVerdugoCura, MonedaCondenadosPct, HambreVacio, AlientoPrestado, EscudoCobarde,
    UltimaChispaPct, MemoriaAcero, CirculoSalPct, SeptimaHerida, SangreHierro, PrecioPoderPct, BendicionAgrietada,
    VotoSilencio, SombraSigueePct, RezoSinDioses, HuesoPeregrinoPct, CampanaUltimoTurno, AplomoPA, InstintoArea, CorazonCompartidoPct,
    CenizaRecuerdaPct, PesoNombres, ValentiaInicial, ValentiaGloria, ValentiaTemplePct, PiesLigeros,
    Count
}

// Consulta de efectos de equipo (personal + auras). Una aura alcanza a su portador y a los aliados en las 8 casillas
// vecinas (diagonales incluidas), de forma continua: se evalua en el momento de consultar, asi se actualiza sola
// cuando se mueven el portador o los aliados y desaparece al salir del alcance.
public static class EquipoEfectos
{
    private static readonly List<Unidad> portadoresDeAura = new List<Unidad>();

    // true si hay algun portador de aura en combate: los chequeos baratos salen antes si no hay ninguno.
    public static bool HayAuras { get { return portadoresDeAura.Count > 0; } }

    public static void RegistrarPortadorDeAura(Unidad u)
    {
        if (u != null && !portadoresDeAura.Contains(u)) { portadoresDeAura.Add(u); }
    }

    // Lo llama el inicio de cada combate para no arrastrar unidades del combate anterior.
    public static void ReiniciarRegistro()
    {
        portadoresDeAura.Clear();
        for (int i = 0; i < caidosPorLado.Length; i++) { caidosPorLado[i] = 0; }
    }

    // ------------------------------------------------------------------ Consultas

    public static int Personal(Unidad u, Ef k)
    {
        return u != null && u.modsArmadura != null ? u.modsArmadura.fx.ef[(int)k] : 0;
    }

    // Mayor valor del aura de este tipo que alcanza a la unidad (propia o de aliados vecinos).
    public static int Aura(Unidad u, Ef k)
    {
        if (u == null || portadoresDeAura.Count == 0) { return 0; }

        int mejor = 0;
        for (int i = portadoresDeAura.Count - 1; i >= 0; i--)
        {
            Unidad b = portadoresDeAura[i];
            if (b == null) { portadoresDeAura.RemoveAt(i); continue; }
            if (b.modsArmadura == null || b.HP_actual <= 0f) { continue; }

            int v = b.modsArmadura.fx.aura[(int)k];
            if (v <= mejor) { continue; }
            if (b == u || EnAlcance(b, u)) { mejor = v; }
        }
        return mejor;
    }

    // Personal + aura (los efectos de distinto origen coexisten; las auras iguales no se acumulan entre si).
    public static int V(Unidad u, Ef k)
    {
        return Personal(u, k) + Aura(u, k);
    }

    private static readonly List<Unidad> listaVacia = new List<Unidad>();

    // Lista de unidades del bando (la que mantiene LadoManager) sin forzar su actualizacion: se consulta muy seguido.
    public static List<Unidad> AliadosDelBando(Unidad u)
    {
        if (u == null || u.CasillaPosicion == null || u.CasillaPosicion.ladoGO == null) { return listaVacia; }
        LadoManager lm = u.CasillaPosicion.ladoGO.GetComponent<LadoManager>();
        return lm != null && lm.unidadesLado != null ? lm.unidadesLado : listaVacia;
    }

    // Aliados (otros) en el alcance de un aura (8 vecinas) de la unidad.
    public static int AliadosAdyacentes(Unidad u)
    {
        if (u == null || u.CasillaPosicion == null) { return 0; }
        List<Unidad> aliados = AliadosDelBando(u);
        int n = 0;
        for (int i = 0; i < aliados.Count; i++)
        {
            Unidad a = aliados[i];
            if (a != null && a != u && a.HP_actual > 0f && EnAlcance(u, a)) { n++; }
        }
        return n;
    }

    // Aliados caidos (sin Vida) del bando de la unidad durante este combate.
    private static readonly int[] caidosPorLado = new int[3];

    public static int AliadosCaidos(Unidad u)
    {
        if (u == null || u.CasillaPosicion == null) { return 0; }
        int lado = u.CasillaPosicion.lado;
        return lado >= 0 && lado < caidosPorLado.Length ? caidosPorLado[lado] : 0;
    }

    // Lo llama Unidad.UnidadMuere: cuenta la baja y recalcula las auras que dependen de las posiciones.
    public static void RegistrarMuerte(Unidad u, Casilla casillaMuerte)
    {
        if (u == null) { return; }
        Casilla c = casillaMuerte != null ? casillaMuerte : u.CasillaPosicion;
        if (c != null && c.lado >= 0 && c.lado < caidosPorLado.Length) { caidosPorLado[c.lado]++; }
        ActualizarAurasPersistentes(u);
    }

    // Aura de Vida maxima fija: se aplica y quita segun el alcance, sin curar al entrar.
    public static void ActualizarAurasPersistentes(Unidad foco)
    {
        if (foco == null || (portadoresDeAura.Count == 0 && foco.bonusVidaAuraAplicada == 0f)) { return; }

        List<Unidad> aliados = AliadosDelBando(foco);
        for (int i = 0; i < aliados.Count; i++)
        {
            Unidad u = aliados[i];
            if (u == null) { continue; }
            float objetivo = Aura(u, Ef.VidaMaxFija);
            float delta = objetivo - u.bonusVidaAuraAplicada;
            if (Mathf.Approximately(delta, 0f)) { continue; }

            u.mod_maxHP += delta;
            u.bonusVidaAuraAplicada = objetivo;
            if (u.HP_actual > u.mod_maxHP) { u.HP_actual = u.mod_maxHP; }
            u.ActualizarBarraVidaPropia();
        }
    }

    public static bool EnAlcance(Unidad a, Unidad b)
    {
        if (a == null || b == null) { return false; }
        Casilla ca = a.CasillaPosicion;
        Casilla cb = b.CasillaPosicion;
        if (ca == null || cb == null || ca.lado != cb.lado) { return false; }
        return Mathf.Abs(ca.posX - cb.posX) <= 1 && Mathf.Abs(ca.posY - cb.posY) <= 1;
    }

    // Primera fila: la columna mas cercana al bando contrario.
    public static bool EnPrimeraFila(Unidad u)
    {
        if (u == null || u.CasillaPosicion == null) { return false; }
        return u.CasillaPosicion.posX >= 3; // la columna 3 es el frente (ver Unidad.ForzarMoverAPrimeraFila)
    }

    // ------------------------------------------------------------------ Bonus agregados por tipo de consulta

    // Bonus de Ataque de equipo (auras + personales dinamicos). Se suma en la tirada de ataque y en la probabilidad mostrada.
    public static int BonusAtaque(Unidad atacante, Unidad objetivo)
    {
        if (atacante == null) { return 0; }
        int total = V(atacante, Ef.Ataque);
        int vsAfligidos = V(atacante, Ef.AtaqueVsAfligidos);
        if (vsAfligidos > 0 && objetivo != null && ModificadoresArmaUnidad.ContarEstadosNegativos(objetivo) > 0) { total += vsAfligidos; }
        if (!atacante.equipoPrimerAtaqueUsado) { total += V(atacante, Ef.AtaquePrimerAtaque); }
        total += Personal(atacante, Ef.PesoNombres) > 0 ? Mathf.Min(AliadosCaidos(atacante), 4) * Personal(atacante, Ef.PesoNombres) : 0;
        total += atacante.modsArmadura != null ? atacante.modsArmadura.AtaqueTemporal : 0;
        return total;
    }

    // Solo para pruebas: fuerza el contexto de la accion en curso (null = usar el de la unidad que esta actuando).
    public static ContextoHabilidadAtacante? contextoForzado;

    // Efecto hostil que se esta resolviendo sobre el defensor: se deduce de la unidad que esta actuando (habilidad de jugador o de IA).
    public static ContextoHabilidadAtacante ContextoDeLaAccionEnCurso(Unidad defensor)
    {
        if (contextoForzado.HasValue) { return contextoForzado.Value; }
        BattleManager bm = BattleManager.Instance;
        Unidad actor = bm != null ? bm.unidadActiva : null;
        if (actor == null || actor == defensor) { return default(ContextoHabilidadAtacante); }
        return ModificadoresArmaduraUnidad.CapturarContexto(actor);
    }

    // true mientras se tira una salvacion contra un efecto que quita PA (lo fija Unidad al resolver impactos de arma).
    public static bool salvacionPorPerdidaPA;

    // Bonus de salvacion (auras + personales por condicion de Vida o por tipo de efecto).
    public static int BonusTS(Unidad u, int tipoSalvacion)
    {
        if (u == null) { return 0; }
        int total = 0;

        // Contra magia (Mental), contra efectos de area (Reflejos) y contra perdida de PA (Fortaleza).
        if (tipoSalvacion == 3)
        {
            int claridad = V(u, Ef.TSMentalVsMagia);
            if (claridad > 0 && ContextoDeLaAccionEnCurso(u).magico) { total += claridad; }
        }
        else if (tipoSalvacion == 2)
        {
            int instinto = V(u, Ef.InstintoArea);
            if (instinto > 0 && ContextoDeLaAccionEnCurso(u).area) { total += instinto; }
        }
        else if (tipoSalvacion == 1 && salvacionPorPerdidaPA) { total += V(u, Ef.AplomoPA); }

        switch (tipoSalvacion)
        {
            case 1: total += V(u, Ef.TSFortaleza) + (u.modsArmadura != null ? u.modsArmadura.FortalezaTemporal : 0); break;
            case 2: total += V(u, Ef.TSReflejos); break;
            case 3: total += V(u, Ef.TSMental); break;
        }

        bool bajo25 = u.mod_maxHP > 0f && u.HP_actual < u.mod_maxHP * 0.25f;
        if (bajo25)
        {
            if (tipoSalvacion == 1) { total += V(u, Ef.FortalezaBajaVida); }
            total += Personal(u, Ef.BendicionAgrietada);
        }

        int vinculo = V(u, Ef.TSVinculo);
        if (vinculo > 0)
        {
            // El aura de vinculo exige otro aliado dentro del aura: el portador necesita un vecino; los vecinos ya tienen al portador.
            bool esPortador = Personal(u, Ef.TSVinculo) == 0 && u.modsArmadura != null && u.modsArmadura.fx.aura[(int)Ef.TSVinculo] > 0;
            if (!esPortador || AliadosAdyacentes(u) > 0) { total += vinculo; }
        }
        return total;
    }

    // Bonus de Defensa dinamico (no contextual).
    public static int BonusDefensa(Unidad u)
    {
        if (u == null) { return 0; }
        int total = V(u, Ef.Defensa);
        int cobarde = Personal(u, Ef.EscudoCobarde);
        if (cobarde > 0 && AliadosAdyacentes(u) == 0) { total += cobarde; }
        if (u.modsArmadura != null) { total += u.modsArmadura.DefensaTemporal; }
        return total;
    }

    // Bonus de Defensa contra un atacante concreto (distancia / primer ataque recibido).
    public static int BonusDefensaContextual(Unidad defensor, Unidad atacante, bool melee)
    {
        if (defensor == null || atacante == null) { return 0; }
        int total = 0;
        if (!melee) { total += Aura(defensor, Ef.DefensaVsDistancia); }
        if (!defensor.equipoPrimerAtaqueRecibidoUsado) { total += Aura(defensor, Ef.DefensaPrimerAtaque); }
        return total;
    }

    public static int PenetracionExtra(Unidad atacante)
    {
        return atacante == null ? 0 : V(atacante, Ef.Penetracion);
    }

    // Resistencia (%) a un elemento: la general mas la del propio elemento (aura).
    public static int ResistenciaElementalPct(Unidad u, int tipoDanio)
    {
        if (u == null) { return 0; }
        int pct = V(u, Ef.ResElemPct);
        int idx = -1;
        switch (tipoDanio)
        {
            case 4: idx = (int)Ef.ResPctFuego; break;
            case 5: idx = (int)Ef.ResPctHielo; break;
            case 6: idx = (int)Ef.ResPctRayo; break;
            case 7: idx = (int)Ef.ResPctAcido; break;
            case 8: idx = (int)Ef.ResPctArcano; break;
            case 9: idx = (int)Ef.ResPctNecro; break;
            case 11: idx = (int)Ef.ResPctDivino; break;
        }
        if (idx >= 0) { pct += V(u, (Ef)idx); }
        return pct;
    }

    // Reduccion (%) de daño recibido proveniente de auras y efectos personales de tipo Ef (se suma a la reduccion global).
    public static int ReduccionPorcentual(Unidad u, int tipoDanio, ContextoHabilidadAtacante ctx)
    {
        if (u == null) { return 0; }
        int pct = 0;
        bool fisico = tipoDanio >= 1 && tipoDanio <= 3;
        if (fisico) { pct += Aura(u, Ef.ResFisicaPct); }
        if (ctx.valido && ctx.area) { pct += Aura(u, Ef.ResAreaPct); }
        if (u.mod_maxHP > 0f && u.HP_actual < u.mod_maxHP * 0.5f) { pct += Aura(u, Ef.SangreFriaPct); }
        int hueso = Personal(u, Ef.HuesoPeregrinoPct);
        if (hueso > 0 && EnPrimeraFila(u)) { pct += hueso; }
        return pct;
    }

    // Reduccion (%) del daño adicional de critico proveniente de auras.
    public static int ReduccionCriticoAura(Unidad u)
    {
        return Aura(u, Ef.ResCritAdicionalPct);
    }

    // Proteccion contra un estado concreto (Sangrado / Veneno) por aura o efecto personal; se tira un solo dado.
    public static bool ProtegeContraEstado(Unidad u, string nombreEstado)
    {
        int chance = 0;
        if (nombreEstado == "Sangrado") { chance = V(u, Ef.EvitarSangradoPct); }
        else if (nombreEstado == "Veneno") { chance = V(u, Ef.EvitarVenenoPct); }
        return chance > 0 && UnityEngine.Random.Range(1, 101) <= chance;
    }

    // ------------------------------------------------------------------ Estadisticas dinamicas

    public static int BonusArmadura(Unidad u)
    {
        if (u == null) { return 0; }
        return V(u, Ef.Armadura) + (u.modsArmadura != null ? u.modsArmadura.ArmaduraTemporal : 0);
    }

    // Resistencia directa (plana) dinamica. tipoRes: 1 Fuego, 2 Hielo, 3 Rayo, 4 Acido, 5 Arcano, 6 Necro, 7 Divino.
    public static int BonusResistenciaDirecta(Unidad u, int tipoRes)
    {
        if (u == null) { return 0; }
        int total = 0;
        if (tipoRes == 6 || tipoRes == 7) { total += Aura(u, Ef.ResDirectaDivNecro); }
        if (tipoRes == 1 && u.modsArmadura != null) { total += u.modsArmadura.ResFuegoTemporal; }
        return total;
    }

    // Resistencia Magica (%) dinamica: auras + Circulo de sal (solo contra magia de area) + Voto de silencio.
    public static int BonusRM(Unidad u, Unidad atacante)
    {
        if (u == null) { return 0; }
        int total = Aura(u, Ef.RM);
        if (atacante != null && atacante.contextoHabilidadActual.valido && atacante.contextoHabilidadActual.area) { total += Personal(u, Ef.CirculoSalPct); }
        if (u.modsArmadura != null && !u.modsArmadura.HabilidadUsadaEsteTurno) { total += Personal(u, Ef.VotoSilencio); }
        return total;
    }

    public static int BonusIniciativa(Unidad u)
    {
        return V(u, Ef.Iniciativa);
    }

    public static float FactorCuracionRecibida(Unidad u)
    {
        return Mathf.Max(0f, 1f + V(u, Ef.CuracionRecibidaPct) / 100f);
    }

    public static bool ResisteDesplazamiento(Unidad u)
    {
        int chance = Aura(u, Ef.AnclaPct);
        return chance > 0 && UnityEngine.Random.Range(1, 101) <= chance;
    }

    public static bool EcoBuff(Unidad u)
    {
        int chance = Aura(u, Ef.EcoBuffPct);
        return chance > 0 && UnityEngine.Random.Range(1, 101) <= chance;
    }

    // Probabilidad adicional de critico (se tira una sola vez por ataque).
    public static bool ProcCritExtra(Unidad atacante)
    {
        int chance = V(atacante, Ef.CritChancePct);
        return chance > 0 && UnityEngine.Random.Range(1, 101) <= chance;
    }

    public static bool IgnoraPerdidaValentia(Unidad u)
    {
        int chance = Personal(u, Ef.ValentiaTemplePct);
        return chance > 0 && UnityEngine.Random.Range(1, 101) <= chance;
    }

    // Reduccion (%) de la perdida de Vida maxima por Sangrado y del daño por Veneno.
    public static float FactorSangrado(Unidad u) { return Mathf.Clamp01(1f - Personal(u, Ef.SangreEspesaPct) / 100f); }
    public static float FactorVeneno(Unidad u) { return Mathf.Clamp01(1f - Personal(u, Ef.AntidotoPct) / 100f); }

    // ------------------------------------------------------------------ Eventos (aura-aware)

    private static int RondaActual()
    {
        return BattleManager.Instance != null ? BattleManager.Instance.RondaNro : 0;
    }

    // Inicio del turno de la unidad: efectos propios + auras de regeneracion y de recuperacion de Esfuerzo.
    public static void AlInicioTurno(Unidad u)
    {
        if (u == null) { return; }
        if (u.modsArmadura != null) { u.modsArmadura.AlInicioTurno(); }
        if (portadoresDeAura.Count == 0 || u.HP_actual <= 0f) { return; }

        int regen = Aura(u, Ef.RegenVida);
        if (regen > 0) { u.RecibirCuracion(regen, false); }

        int esfuerzo = Aura(u, Ef.RecuperaEsfuerzo);
        if (esfuerzo > 0)
        {
            Buff[] buffs = u.GetComponents<Buff>();
            for (int i = 0; i < buffs.Length && esfuerzo > 0; i++)
            {
                Buff b = buffs[i];
                if (b != null && !b.RemocionAplicada && b.buffNombre == "Esfuerzo") { b.RemoverBuff(u); esfuerzo--; }
            }
        }
    }

    // El receptor recibio daño real: auras de Cenizas / Escarcha (atacantes cuerpo a cuerpo) y Corazon compartido de aliados vecinos.
    public static void AlRecibirDanio(Unidad receptor, Unidad causante, int danioEfectivo, ContextoHabilidadAtacante ctx, bool reflejado)
    {
        if (reflejado || receptor == null || danioEfectivo <= 0) { return; }

        if (causante != null && causante != receptor && causante.HP_actual > 0f && ctx.valido && ctx.melee)
        {
            int ceniza = Aura(receptor, Ef.CenizasDano);
            if (ceniza > 0 && causante.TiradaSalvacion(2, 12)) { causante.RecibirDanioReflejado(ceniza, 4, receptor); }

            int escarcha = Aura(receptor, Ef.EscarchaDano);
            if (escarcha > 0 && causante.HP_actual > 0f && causante.TiradaSalvacion(2, 12)) { causante.RecibirDanioReflejado(escarcha, 5, receptor); }
        }

        if (receptor.HP_actual <= 0f) { return; }
        List<Unidad> aliados = AliadosDelBando(receptor);
        for (int i = 0; i < aliados.Count; i++)
        {
            Unidad a = aliados[i];
            if (a == null || a == receptor || a.HP_actual <= 0f) { continue; }
            int pct = Personal(a, Ef.CorazonCompartidoPct);
            if (pct <= 0 || !EnAlcance(a, receptor)) { continue; }
            int cura = Mathf.RoundToInt(danioEfectivo * pct / 100f);
            if (cura > 0) { receptor.RecibirCuracion(cura, false); }
        }
    }

    // El atacante derroto a un enemigo.
    public static void AlMatar(Unidad atacante, Unidad victima)
    {
        if (atacante == null || victima == null || atacante == victima) { return; }
        bool enemigos = atacante.CasillaPosicion != null && victima.CasillaPosicion != null
            && atacante.CasillaPosicion.lado != victima.CasillaPosicion.lado;
        if (!enemigos) { return; }

        if (atacante.modsArmadura != null) { atacante.modsArmadura.AlMatar(); }
        if (portadoresDeAura.Count == 0) { return; }

        int ronda = RondaActual();

        int celeridad = Aura(atacante, Ef.CeleridadPct);
        if (celeridad > 0 && atacante.rondaCeleridad != ronda && UnityEngine.Random.Range(1, 101) <= celeridad)
        {
            atacante.rondaCeleridad = ronda;
            atacante.CambiarAPActual(1);
        }

        int redencion = Aura(atacante, Ef.RedencionCura);
        if (redencion > 0 && atacante.rondaRedencion != ronda)
        {
            atacante.rondaRedencion = ronda;
            List<Unidad> aliados = AliadosDelBando(atacante);
            for (int i = 0; i < aliados.Count; i++)
            {
                Unidad a = aliados[i];
                if (a != null && a != atacante && a.HP_actual > 0f && EnAlcance(atacante, a)) { a.RecibirCuracion(redencion, false); }
            }
        }
    }

    public static void AlInfligirDanio(Unidad atacante, Unidad objetivo, int danio, int tipoDanio)
    {
        if (atacante != null && atacante.modsArmadura != null) { atacante.modsArmadura.AlInfligirDanio(objetivo, danio, tipoDanio); }
    }

    // La unidad va a usar Esfuerzo: Disciplina puede ahorrar 1 punto; Aliento prestado da Defensa.
    public static void AlUsarEsfuerzo(Unidad u, ref int esfuerzo)
    {
        if (u == null || esfuerzo <= 0) { return; }
        int disciplina = V(u, Ef.DisciplinaPct);
        if (disciplina > 0 && UnityEngine.Random.Range(1, 101) <= disciplina) { esfuerzo--; }
        if (u.modsArmadura != null) { u.modsArmadura.AlUsarEsfuerzo(); }
    }

    // Bonus (%) al daño infligido por efectos de tipo Ef (auras y personales).
    public static float BonusDanioPct(Unidad atacante, Unidad objetivo, int tipoDanio)
    {
        if (atacante == null || objetivo == null) { return 0f; }
        float pct = 0f;
        bool fisico = tipoDanio >= 1 && tipoDanio <= 3;
        bool elemental = tipoDanio >= 4 && tipoDanio <= 11 && tipoDanio != 10;

        if (fisico) { pct += V(atacante, Ef.DanioFisicoPct); }
        if (elemental) { pct += Personal(atacante, Ef.DanioElementalGeneralPct); }

        int vsAfligidos = V(atacante, Ef.DanioVsAfligidosPct);
        if (vsAfligidos > 0 && ModificadoresArmaUnidad.ContarEstadosNegativos(objetivo) > 0) { pct += vsAfligidos; }

        int elite = V(atacante, Ef.DanioEliteJefePct);
        if (elite > 0 && ModificadoresArmaUnidad.EsEliteOJefe(objetivo)) { pct += elite; }

        int heridos = Personal(atacante, Ef.DanioVsHeridosPct);
        if (heridos > 0 && objetivo.TieneBuffNombre("Herida")) { pct += heridos; }

        int caido = Personal(atacante, Ef.JuramentoCaidoPct);
        if (caido > 0 && AliadosCaidos(atacante) > 0) { pct += caido; }

        pct += Personal(atacante, Ef.PrecioPoderPct);
        return pct;
    }
}
