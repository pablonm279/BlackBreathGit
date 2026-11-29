using System;
using System.Collections.Generic;
using UnityEngine;

// Mecanica central de los rituales Kale'Tav (Paso Vientohelado, zona ID 2).
// - Fuerza Kale'Tav: sube al completarse rituales (y por algunos eventos). Buff unico en batalla
//   para las unidades con tag "Kale'Tav" que escala por punto.
// - Maldicion Kale'Tav: cada punto que sube la Fuerza, la caravana tira TS Mental vs 10 + 2 x Fuerza.
//   Los que fallan quedan malditos hasta salir de la zona o hasta interrumpir un ritual.
// Los eventos estaticos son ganchos para la capa visual (widget, aura, adornos del mapa, VFX).
public static class KaleTavRituales
{
    public const int IdZonaPasoVientoHelado = 2;
    public const int FuerzaInicial = 1;
    public const int FuerzaMaxima = 4;
    public const string TagKaleTav = "Kale'Tav";

    // Nombres internos de los buffs (claves estables; el texto visible se traduce aparte).
    public const string BuffFuerzaNombre = "Fuerza Kale'Tav";
    public const string BuffMaldicionNombre = "Maldición Kale'Tav";

    // Fuerza: valores por punto.
    public const int DanioPorPunto = 10;        // +% daño
    public const int VidaPorcentajePorPunto = 10; // +% HP maximo
    public const int TsPorPunto = 1;            // +TS Mental y Fortaleza
    public const int ResDivinaPorPunto = -3;    // Resistencia Divina

    // Aparicion de rituales (CampaignManager.PasoVientoHeladoMecanicaRituales).
    public const int ChanceExtraPorTiradaSinRitual = 15;   // +% por cada tirada fallida seguida
    public const int PosicionPrimerRitualGarantizado = 3;  // posicionCaravana desde la que el primero es seguro

    // Maldicion.
    public const int DificultadBaseMaldicion = 10;
    public const int DificultadPorFuerza = 2;
    public const float MultiplicadorCuracionMaldito = 0.85f;
    public const int PenalizacionTSMaldito = -1;
    public const int PenalizacionDefensaMaldito = -1;

    // Ganchos visuales (Codex).
    public static event Action<int, int> AlCambiarFuerza;            // (anterior, nueva)
    public static event Action<Nodo> AlAparecerRitual;
    public static event Action<Nodo> AlCompletarRitual;
    public static event Action<Nodo> AlInterrumpirRitual;
    public static event Action<List<Personaje>> AlMaldecirPersonajes; // los que fallaron la TS
    public static event Action AlLimpiarMaldiciones;

    static CampaignManager Manager => CampaignManager.Instance;

    public static bool EstaEnPasoVientoHelado()
    {
        return Manager != null
            && Manager.scAtributosZona != null
            && Manager.scAtributosZona.ID == IdZonaPasoVientoHelado;
    }

    public static int FuerzaActual
    {
        get
        {
            return EstaEnPasoVientoHelado()
                ? LimitarFuerza(Manager.scAtributosZona.PasoVientoHelado_FuerzaKaleTav)
                : 0;
        }
    }

    public static int LimitarFuerza(int fuerza) => Mathf.Clamp(fuerza, FuerzaInicial, FuerzaMaxima);

    // Intensidad 0..1. Fuera del Paso la Fuerza es cero.
    public static float IntensidadVisual(int fuerza)
    {
        return Mathf.Clamp01(fuerza / (float)FuerzaMaxima);
    }

    public static int DificultadMaldicion(int fuerza)
    {
        return DificultadBaseMaldicion + DificultadPorFuerza * Mathf.Max(0, fuerza);
    }

    #region Fuerza

    public static void CambiarFuerza(int delta)
    {
        if (delta == 0 || !EstaEnPasoVientoHelado())
        {
            return;
        }

        int anterior = FuerzaActual;
        int nueva = anterior + Mathf.Clamp(delta, FuerzaInicial - anterior, FuerzaMaxima - anterior);
        if (nueva == anterior)
        {
            return;
        }

        Manager.scAtributosZona.PasoVientoHelado_FuerzaKaleTav = nueva;
        AlCambiarFuerza?.Invoke(anterior, nueva);

        // Cada punto ganado obliga a la caravana a resistir la maldicion.
        for (int fuerza = anterior + 1; fuerza <= nueva; fuerza++)
        {
            TirarMaldicionCaravana(fuerza);
        }
    }

    public static void NotificarRitualAparecido(Nodo nodo)
    {
        AlAparecerRitual?.Invoke(nodo);
    }

    public static void CompletarRitual(Nodo nodo)
    {
        if (nodo != null && EstaEnPasoVientoHelado()) nodo.marcaRitualKaleTav = true;
        AlCompletarRitual?.Invoke(nodo);
        if (Manager != null)
        {
            string mensaje = FuerzaActual < FuerzaMaxima
                ? TRADU.i.Traducir("<color=#FF3D00>-Un ritual Kale'Tav ha sido completado. La fuerza de Kale'Tav aumenta en 1.</color>")
                : "<color=#FF3D00>" + T(
                    "-Se completó un ritual. La Fuerza Kale'Tav ya está al máximo.",
                    "-A ritual was completed. Kale'Tav Strength is already at its maximum.",
                    "-Um ritual foi concluído. A Força Kale'Tav já está no máximo.",
                    "-一场仪式已完成。凯尔塔夫之力已达上限。") + "</color>";
            Manager.EscribirLog(mensaje);
        }
        CambiarFuerza(1);
    }

    public static void InterrumpirRitual(Nodo nodo)
    {
        AlInterrumpirRitual?.Invoke(nodo);
        LimpiarMaldiciones(true);
    }

    // Buff unico (no acumulable) con los valores totales de la Fuerza actual.
    public static void AplicarBuffFuerza(Unidad unidad)
    {
        if (unidad == null || !EstaEnPasoVientoHelado() || !unidad.TieneTag(TagKaleTav))
        {
            return;
        }

        int fuerza = FuerzaActual;
        if (fuerza <= 0 || unidad.TieneBuffNombre(BuffFuerzaNombre))
        {
            return;
        }

        bool estabaConVidaCompleta = unidad.HP_actual >= unidad.mod_maxHP - 0.01f;

        Buff buff = new Buff();
        buff.buffNombre = BuffFuerzaNombre;
        buff.buffDescr = DescripcionBuffFuerza(fuerza);
        buff.boolfDebufftBuff = true;
        buff.DuracionBuffRondas = -1;
        buff.esStackeable = false;
        buff.cantDanioPorcentaje = DanioPorPunto * fuerza;
        buff.percHPMax = VidaPorcentajePorPunto * fuerza;
        buff.cantTsMental = TsPorPunto * fuerza;
        buff.cantTsFortaleza = TsPorPunto * fuerza;
        buff.cantResDiv = ResDivinaPorPunto * fuerza;
        buff.AplicarBuff(unidad, null, false);
        ComponentCopier.CopyComponent(buff, unidad.gameObject);

        if (estabaConVidaCompleta)
        {
            unidad.HP_actual = unidad.mod_maxHP;
        }
    }

    static string DescripcionBuffFuerza(int fuerza)
    {
        return T(
            "Los rituales completados fortalecen a la tribu. Fuerza " + fuerza + ".",
            "Completed rituals empower the tribe. Strength " + fuerza + ".",
            "Os rituais completados fortalecem a tribo. Força " + fuerza + ".",
            "完成的仪式强化了部族。力量 " + fuerza + "。");
    }

    #endregion

    #region Maldicion

    public static bool EstaMaldito(Personaje personaje)
    {
        return personaje != null && personaje.Camp_MalditoKaleTav;
    }

    public static bool EsInmune(Personaje personaje)
    {
        return personaje != null && personaje.IDClase == 3; // Purificadora
    }

    public static int PenalizacionTSDe(Personaje personaje)
    {
        return EstaMaldito(personaje) ? PenalizacionTSMaldito : 0;
    }

    public static float AplicarMultiplicadorCuracion(Personaje personaje, float cantidad)
    {
        return EstaMaldito(personaje) ? cantidad * MultiplicadorCuracionMaldito : cantidad;
    }

    static List<Personaje> PersonajesCaravana()
    {
        if (Manager == null || Manager.scMenuPersonajes == null || Manager.scMenuPersonajes.listaPersonajes == null)
        {
            return new List<Personaje>();
        }

        return Manager.scMenuPersonajes.listaPersonajes;
    }

    static void TirarMaldicionCaravana(int fuerza)
    {
        if (Manager == null || !EstaEnPasoVientoHelado())
        {
            return;
        }

        int dificultad = DificultadMaldicion(fuerza);
        var malditos = new List<Personaje>();
        var resistieron = new List<string>();

        foreach (Personaje pers in PersonajesCaravana())
        {
            if (pers == null || pers.Camp_Muerto || EstaMaldito(pers) || EsInmune(pers))
            {
                continue;
            }

            int tirada = UnityEngine.Random.Range(1, 21) + pers.ObtenerTSMentalTotalCampania();
            if (tirada >= dificultad)
            {
                resistieron.Add(pers.sNombre);
                continue;
            }

            pers.Camp_MalditoKaleTav = true;
            malditos.Add(pers);
        }

        string encabezado = T(
            "-Los tambores Kale'Tav resuenan en el paso. TS Mental CD " + dificultad + ".",
            "-Kale'Tav drums echo through the pass. Mental Save DC " + dificultad + ".",
            "-Os tambores Kale'Tav ecoam pelo passo. TS Mental CD " + dificultad + ".",
            "-凯尔塔夫的鼓声回荡在山口。心智豁免 DC " + dificultad + "。");
        Manager.EscribirLog("<color=#B3122E>" + encabezado + "</color>");

        if (malditos.Count > 0)
        {
            var nombres = new List<string>();
            foreach (Personaje p in malditos) { nombres.Add(p.sNombre); }
            bool variosMalditos = malditos.Count > 1;
            Manager.EscribirLog("<color=#B3122E>-" + string.Join(", ", nombres) + (variosMalditos
                ? T(" han sido maldecidos por los Kale'Tav.",
                    " have been cursed by the Kale'Tav.",
                    " foram amaldiçoados pelos Kale'Tav.",
                    " 被凯尔塔夫诅咒了。")
                : T(" ha sido maldecido por los Kale'Tav.",
                    " has been cursed by the Kale'Tav.",
                    " foi amaldiçoado pelos Kale'Tav.",
                    " 被凯尔塔夫诅咒了。")) + "</color>");
            AlMaldecirPersonajes?.Invoke(malditos);
        }

        if (resistieron.Count > 0)
        {
            bool variosResisten = resistieron.Count > 1;
            Manager.EscribirLog("-" + string.Join(", ", resistieron) + (variosResisten
                ? T(" resisten la maldición.",
                    " resist the curse.",
                    " resistem à maldição.",
                    " 抵抗了诅咒。")
                : T(" resiste la maldición.",
                    " resists the curse.",
                    " resiste à maldição.",
                    " 抵抗了诅咒。")));
        }

        RefrescarUIPersonajes();
    }

    // conLog: true al interrumpir un ritual; false al salir de la zona.
    public static void LimpiarMaldiciones(bool conLog)
    {
        bool habiaMalditos = false;
        foreach (Personaje pers in PersonajesCaravana())
        {
            if (pers == null || !pers.Camp_MalditoKaleTav)
            {
                continue;
            }

            pers.Camp_MalditoKaleTav = false;
            habiaMalditos = true;
        }

        if (!habiaMalditos)
        {
            return;
        }

        if (conLog && Manager != null)
        {
            Manager.EscribirLog("<color=#a0e812>" + T(
                "-Al romperse el ritual, la Maldición Kale'Tav se disipa de la caravana.",
                "-With the ritual broken, the Kale'Tav Curse fades from the caravan.",
                "-Com o ritual rompido, a Maldição Kale'Tav se dissipa da caravana.",
                "-仪式被打断，凯尔塔夫诅咒从车队中消散。") + "</color>");
        }

        AlLimpiarMaldiciones?.Invoke();
        RefrescarUIPersonajes();
    }

    static void RefrescarUIPersonajes()
    {
        if (Manager != null && Manager.scMenuPersonajes != null)
        {
            Manager.scMenuPersonajes.RefrescarListaVisual();
        }
    }

    // Debuff de batalla para personajes malditos.
    public static void AplicarBuffMaldicion(Personaje personaje, Unidad unidad)
    {
        if (!EstaMaldito(personaje) || unidad == null)
        {
            return;
        }

        Buff buff = new Buff();
        buff.buffNombre = BuffMaldicionNombre;
        buff.buffDescr = T(
            "Los tambores Kale'Tav pesan sobre su espíritu.",
            "The Kale'Tav drums weigh on their spirit.",
            "Os tambores Kale'Tav pesam sobre seu espírito.",
            "凯尔塔夫的鼓声压在其心头。");
        buff.boolfDebufftBuff = false;
        buff.DuracionBuffRondas = -1;
        buff.esStackeable = false;
        buff.cantDefensa = PenalizacionDefensaMaldito;
        buff.cantTsMental = PenalizacionTSMaldito;
        buff.cantTsFortaleza = PenalizacionTSMaldito;
        buff.cantTsReflejos = PenalizacionTSMaldito;
        buff.AplicarBuff(unidad, null, false);
        ComponentCopier.CopyComponent(buff, unidad.gameObject);
    }

    #endregion

    static string T(string es, string en, string pt, string zh)
    {
        return BitacoraTextos.T(es, en, pt, zh);
    }
}
