using System.Collections.Generic;
using UnityEngine;

public enum ResultadoCaidaCampania
{
    Nada = 0,
    Leve = 1,
    Grave = 2,
    Moribundo = 3,
    Muerte = 4
}

// Heridas de campania: tirada de Gravedad al caer, Cicatrices, camillas del Sequito de Curanderos,
// Moribundos con plazo, evento de camilla y produccion pasiva de pociones/unguentos.
// La Corrupcion sigue igual que antes (MenuBatallas.AdministrarHeridas).
public static class SistemaHeridasCampania
{
    public const int IdSequitoCuranderos = 2;
    public const int TierMaximoCuranderos = 3;

    internal static (int ataque, int defensa, int apMax) ModificadoresCombate(
        GravedadHeridaCampania gravedad) => gravedad switch
    {
        GravedadHeridaCampania.Leve => (-1, -1, 0),
        GravedadHeridaCampania.Grave => (-1, -2, -1),
        _ => (0, 0, 0)
    };

    // Tirada de Gravedad: 1d20 + TS Fortaleza vs DC. Empatar es ganar.
    public const int DcBaseGravedad = 9;
    public const int DcPorCicatriz = 3;
    public const int DcPorDerrota = 3;
    public const int DcPorEndeble = 3;
    public const float DanioSobrantePorPuntoDc = 3f;
    // Margenes de derrota (tirada - DC): -1..-3 Leve, -4..-7 Grave, -8..-12 Moribundo, -13 o peor Muerte.
    public const int MargenMinLeve = -3;
    public const int MargenMinGrave = -7;
    public const int MargenMinMoribundo = -12;

    public const float HorasLeveMin = 24f, HorasLeveMax = 48f;
    public const float HorasGraveMin = 72f, HorasGraveMax = 120f;
    public const float HorasMoribundoMin = 8f, HorasMoribundoMax = 24f;
    public const float VidaTrasCaerSinMorir = 5f;

    // Camilla: un Moribundo se estabiliza en 48 h - 6 h por tier; Leve/Grave se curan al doble de velocidad.
    public const float HorasEstabilizacionBase = 48f;
    public const float HorasEstabilizacionPorTier = 6f;
    public const float MultiplicadorCuracionCamilla = 2f;
    public const float BonusCuracionCamillaPorTier = 0.05f; // +5% por tier del sequito sobre el x2 de la camilla

    // Evento de camilla (solo Moribundos, a mitad del tratamiento): 1d20 + TS Mental vs 10 + cicatrices previas.
    public const int DcBaseEventoCamilla = 10;
    public const int MargenRecuperacionTotal = 5;
    public const float FactorTiempoEventoBueno = 0.3f;
    public const float FactorTiempoEventoMalo = 1.3f;
    public const int MargenMinTiempoExtra = -3;
    public const int MargenMinMedicina = -5;
    public const int CostoMedicinaEvento = 50;

    // Produccion pasiva: una cada 48 h - 6 h por tier; los Unguentos tardan 8 h mas.
    public const float HorasProduccionBase = 48f;
    public const float HorasProduccionPorTier = 6f;
    public const float HorasExtraUnguento = 8f;
    public const float ChanceModeradaBase = 0.20f;
    public const float ChanceModeradaPorTier = 0.05f;
    public const int ModoProduccionPociones = 0;
    public const int ModoProduccionUnguentos = 1;
    public const string IdPocionMenor = "ITEM_SCRIPTS_CONSUMIBLES_POCI_N_CURACI_N_MENOR_POCION_CURACIONMENOR";
    public const string IdPocionMedia = "ITEM_SCRIPTS_CONSUMIBLES_POCI_N_DE_CURACI_N_MEDIA_POCION_CURACIONMEDIA";

    private static bool refrescoPendiente;

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    // ------------------------------------------------------------------ Sequito y camillas

    public static bool TieneCuranderos(CampaignManager cm)
    {
        return cm != null && cm.scMenuSequito != null && cm.scMenuSequito.TieneSequito(IdSequitoCuranderos);
    }

    public static int TierCuranderos(CampaignManager cm)
    {
        if (cm == null)
        {
            return 0;
        }

        int tier = Mathf.RoundToInt((cm.sequitoCuranderosMejoraCuracion * 100f - 10f) / 5f);
        return Mathf.Clamp(tier, 0, TierMaximoCuranderos);
    }

    public static int CapacidadCamillas(CampaignManager cm)
    {
        return TieneCuranderos(cm) ? 1 + TierCuranderos(cm) : 0;
    }

    public static int CamillasOcupadas(CampaignManager cm)
    {
        int ocupadas = 0;
        foreach (Personaje pers in Personajes(cm))
        {
            if (pers != null && !pers.Camp_Muerto && pers.EstaEnCamilla)
            {
                ocupadas++;
            }
        }

        return ocupadas;
    }

    // Ritmo de curacion de Leve/Grave en camilla: x2, +5% por tier de los Curanderos.
    public static float MultiplicadorCamilla(CampaignManager cm)
    {
        return MultiplicadorCuracionCamilla * (1f + BonusCuracionCamillaPorTier * TierCuranderos(cm));
    }

    // Mejora de caravana Tiendas: Leve/Grave sanan 3% mas rapido por nivel desde el II (pedido de Pablo 2026-12-15).
    public const float BonusCuracionHeridaPorNivelTiendas = 0.03f;

    public static float MultiplicadorTiendas(CampaignManager cm)
    {
        int nivel = cm != null ? cm.mejoraCaravanaTiendas : 1;
        return 1f + BonusCuracionHeridaPorNivelTiendas * Mathf.Max(0, nivel - 1);
    }

    public static float HorasEstabilizacion(CampaignManager cm)
    {
        return HorasEstabilizacionBase - HorasEstabilizacionPorTier * TierCuranderos(cm);
    }

    public static float HorasPeriodoProduccion(CampaignManager cm)
    {
        float periodo = HorasProduccionBase - HorasProduccionPorTier * TierCuranderos(cm);
        if (cm != null && cm.curanderosProduccionModo == ModoProduccionUnguentos)
        {
            periodo += HorasExtraUnguento;
        }

        return Mathf.Max(1f, periodo);
    }

    public static float ChancePocionModerada(CampaignManager cm)
    {
        return ChanceModeradaBase + ChanceModeradaPorTier * TierCuranderos(cm);
    }

    // Acuesta o levanta a un herido. Devuelve el mensaje para el log (vacio si no hizo nada).
    public static string AlternarCamilla(Personaje pers, CampaignManager cm)
    {
        if (pers == null || pers.Camp_Muerto || cm == null)
        {
            return string.Empty;
        }

        if (pers.EstaEnCamilla)
        {
            pers.EstablecerEnCamilla(false);
            if (pers.EstaMoribundo)
            {
                return "-" + pers.sNombre + T(
                    " deja la camilla. Sigue Moribundo: muere en " + Horas(pers.HorasLimiteMoribundo) + " si no vuelve a una.",
                    " leaves the stretcher. Still Dying: dies in " + Horas(pers.HorasLimiteMoribundo) + " unless returned to one.",
                    " deixa a maca. Continua Moribundo: morre em " + Horas(pers.HorasLimiteMoribundo) + " se não voltar a uma.",
                    " 离开了担架。仍处于濒死状态：若不回到担架，将在" + Horas(pers.HorasLimiteMoribundo) + "后死亡。");
            }

            return "-" + pers.sNombre + T(" deja la camilla.", " leaves the stretcher.", " deixa a maca.", " 离开了担架。");
        }

        if (pers.GravedadHerida == GravedadHeridaCampania.Ninguna)
        {
            return string.Empty;
        }

        if (CamillasOcupadas(cm) >= CapacidadCamillas(cm))
        {
            return T("-No quedan camillas libres. Levanta a alguien para hacer lugar.",
                "-No free stretchers left. Take someone off one to make room.",
                "-Não há macas livres. Tire alguém de uma para abrir espaço.",
                "-没有空闲的担架了。先让一名伤员离开担架腾出位置。");
        }

        AcostarEnCamilla(pers, cm);
        return "-" + pers.sNombre + T(" es acostado en una camilla de los Curanderos.",
            " is laid on one of the Healers' stretchers.",
            " é deitado em uma das macas dos Curandeiros.",
            " 被安置在医者的担架上。");
    }

    private static void AcostarEnCamilla(Personaje pers, CampaignManager cm)
    {
        pers.EstablecerEnCamilla(true);
        if (pers.EstaMoribundo && pers.HorasRestantesHerida <= 0.0001f)
        {
            pers.IniciarEstabilizacionCamilla(HorasEstabilizacion(cm));
        }
    }

    // ------------------------------------------------------------------ Caida en combate

    // Se llama una vez por personaje que termino la batalla fuera de combate.
    public static ResultadoCaidaCampania ResolverCaida(Personaje pers, Unidad uni, bool derrota, bool esTutorial,
        out string resumen, out DetalleCaidaCampania detalle)
    {
        resumen = string.Empty;
        detalle = null;
        CampaignManager cm = CampaignManager.Instance;
        if (pers == null || pers.Camp_Muerto)
        {
            return ResultadoCaidaCampania.Nada;
        }

        int cicatricesPrevias = Mathf.Max(0, pers.Camp_Cicatrices);
        float sobrante = uni != null ? Mathf.Max(0f, uni.danioSobranteAlCaer) : 0f;
        bool endeble = pers.TieneRasgo(PersonajeTraitCatalog.TraitEndeble);
        detalle = new DetalleCaidaCampania
        {
            danioSobrante = sobrante,
            dcSobrante = Mathf.FloorToInt(sobrante / DanioSobrantePorPuntoDc),
            dcCicatrices = DcPorCicatriz * cicatricesPrevias,
            cicatricesPrevias = cicatricesPrevias,
            dcDerrota = derrota ? DcPorDerrota : 0,
            dcEndeble = endeble ? DcPorEndeble : 0,
            tutorial = esTutorial
        };
        int dc = DcBaseGravedad + detalle.dcSobrante + detalle.dcCicatrices + detalle.dcDerrota + detalle.dcEndeble;
        int dado = Random.Range(1, 21);
        int bonus = pers.ObtenerTSFortalezaTotalCampania();
        int margen = dado + bonus - dc;

        ResultadoCaidaCampania resultado = ResultadoPorMargen(margen);
        // Tutorial protegido: nunca peor que una Herida Leve, y no deja Cicatriz.
        if (esTutorial && resultado > ResultadoCaidaCampania.Leve)
        {
            resultado = ResultadoCaidaCampania.Leve;
        }

        detalle.dado = dado;
        detalle.bonus = bonus;
        detalle.dc = dc;
        detalle.resultado = resultado;

        if (!esTutorial)
        {
            pers.Camp_Cicatrices = cicatricesPrevias + 1;
            DiarioPersonal.Anotar(pers, pers.sNombre + T(" ganó una cicatriz. A partir de ahora recuperará la vida más despacio.", " gained a scar. Health will recover more slowly.", " ganhou uma cicatriz. A vida se recuperará mais devagar.", "多了一道伤疤，今后生命恢复会变慢。"));
        }

        string causa = cm != null && cm.logDeCampania != null ? cm.logDeCampania.FaccionNombreBatallaPendiente : string.Empty;
        string faccion = cm != null && cm.logDeCampania != null ? cm.logDeCampania.FaccionIdBatallaPendiente : string.Empty;
        string tirada = T("Gravedad", "Severity", "Gravidade", "伤势严重度") + ": " + dado + (bonus >= 0 ? " + " : " - ") + Mathf.Abs(bonus)
            + " = " + (dado + bonus) + " vs DC " + dc;

        switch (resultado)
        {
            case ResultadoCaidaCampania.Nada:
                pers.fVidaActual = Mathf.Max(pers.fVidaActual, Mathf.Min(VidaTrasCaerSinMorir, pers.fVidaMaxima));
                resumen = pers.sNombre + T(" cayó, pero se levanta sin heridas", " fell, but gets up unharmed",
                    " caiu, mas se levanta sem ferimentos", "倒下了，但毫发无伤地站了起来");
                break;

            case ResultadoCaidaCampania.Leve:
            case ResultadoCaidaCampania.Grave:
                AplicarHeridaPorCaida(pers, (GravedadHeridaCampania)(int)resultado, causa, faccion);
                pers.fVidaActual = Mathf.Max(pers.fVidaActual, Mathf.Min(VidaTrasCaerSinMorir, pers.fVidaMaxima));
                resumen = pers.GravedadHerida == GravedadHeridaCampania.Grave
                    ? pers.sNombre + T(" sufre una Herida Grave", " suffers a Severe Wound", " sofre uma Ferida Grave", "身受重伤")
                    : pers.sNombre + T(" sufre una Herida Leve", " suffers a Light Wound", " sofre uma Ferida Leve", "受了轻伤");
                break;

            case ResultadoCaidaCampania.Moribundo:
                pers.AplicarMoribundo(Random.Range(HorasMoribundoMin, HorasMoribundoMax), causa, faccion);
                resumen = pers.sNombre + T(" queda MORIBUNDO: necesita una camilla en " + Horas(pers.HorasLimiteMoribundo) + " o morirá",
                    " is DYING: needs a stretcher within " + Horas(pers.HorasLimiteMoribundo) + " or will die",
                    " está MORIBUNDO: precisa de uma maca em " + Horas(pers.HorasLimiteMoribundo) + " ou morrerá",
                    " 濒临死亡：必须在" + Horas(pers.HorasLimiteMoribundo) + "内躺上担架，否则将会死去");
                if (TieneCuranderos(cm) && CamillasOcupadas(cm) < CapacidadCamillas(cm))
                {
                    AcostarEnCamilla(pers, cm);
                    resumen += T(". Los Curanderos lo acuestan en una camilla", ". The Healers lay them on a stretcher",
                        ". Os Curandeiros o deitam em uma maca", "。医者把他安置在担架上");
                }
                break;

            case ResultadoCaidaCampania.Muerte:
                pers.Camp_Muerto = true;
                pers.fVidaActual = 0f;
                if (cm != null)
                {
                    cm.AplicarTraitHeroeLocalMuerteSiCorresponde(pers);
                }
                resumen = pers.sNombre + T(" no sobrevive a sus heridas", " does not survive their wounds",
                    " não sobrevive aos ferimentos", "伤重不治");
                break;
        }

        if (!esTutorial)
        {
            resumen += T(" (Cicatrices: ", " (Scars: ", " (Cicatrizes: ", "（伤疤：") + pers.Camp_Cicatrices + ")";
        }

        resumen += ". " + tirada + ".";

        detalle.cicatricesTotales = pers.Camp_Cicatrices;
        detalle.gravedadFinal = pers.GravedadHerida;
        detalle.horasHerida = HorasRealesRestantesHerida(pers);
        detalle.horasMoribundo = pers.HorasLimiteMoribundo;
        detalle.enCamilla = pers.EstaEnCamilla;
        return resultado;
    }

    // Desgaste: quien NO cayo pero termino la pelea con poca Vida tira Fortaleza. Con 40% o menos, DC 10 o Herida Leve;
    // con 20% o menos, DC 12 o Herida Grave. Sin cicatriz. Devuelve false si no corresponde tirar.
    public const float UmbralDesgasteLeve = 0.40f;
    public const float UmbralDesgasteGrave = 0.20f;
    public const int DcDesgasteLeve = 10;
    public const int DcDesgasteGrave = 12;

    public static bool ResolverDesgaste(Personaje pers, bool esTutorial, out string resumen, out DetalleCaidaCampania detalle)
    {
        resumen = string.Empty;
        detalle = null;
        if (pers == null || pers.Camp_Muerto || pers.EstaMoribundo || esTutorial)
        {
            return false;
        }

        float maximo = pers.ObtenerVidaMaximaConFuerza();
        float porcentaje = maximo > 0f ? pers.ObtenerVidaActualConFuerza() / maximo : 1f;
        if (porcentaje > UmbralDesgasteLeve)
        {
            return false;
        }

        bool grave = porcentaje <= UmbralDesgasteGrave;
        int dc = grave ? DcDesgasteGrave : DcDesgasteLeve;
        int dado = Random.Range(1, 21);
        int bonus = pers.ObtenerTSFortalezaTotalCampania();
        bool resiste = dado + bonus >= dc; // empatar es ganar
        ResultadoCaidaCampania resultado = resiste
            ? ResultadoCaidaCampania.Nada
            : (grave ? ResultadoCaidaCampania.Grave : ResultadoCaidaCampania.Leve);

        if (!resiste)
        {
            CampaignManager cm = CampaignManager.Instance;
            string causa = cm != null && cm.logDeCampania != null ? cm.logDeCampania.FaccionNombreBatallaPendiente : string.Empty;
            string faccion = cm != null && cm.logDeCampania != null ? cm.logDeCampania.FaccionIdBatallaPendiente : string.Empty;
            AplicarHeridaPorCaida(pers, (GravedadHeridaCampania)(int)resultado, causa, faccion);
        }

        detalle = new DetalleCaidaCampania
        {
            porDesgaste = true,
            porcentajeVida = Mathf.RoundToInt(porcentaje * 100f),
            resultado = resultado,
            dado = dado,
            bonus = bonus,
            dc = dc,
            cicatricesTotales = pers.Camp_Cicatrices,
            gravedadFinal = pers.GravedadHerida,
            horasHerida = HorasRealesRestantesHerida(pers)
        };

        string tirada = T("Fortaleza", "Fortitude", "Fortaleza", "坚韧") + ": " + dado + (bonus >= 0 ? " + " : " - ") + Mathf.Abs(bonus)
            + " = " + (dado + bonus) + " vs DC " + dc;
        resumen = resiste
            ? pers.sNombre + T(" terminó muy golpeado, pero resiste", " ended badly battered, but holds up",
                " terminou muito machucado, mas resiste", "伤痕累累，但挺住了")
            : pers.sNombre + (pers.GravedadHerida == GravedadHeridaCampania.Grave
                ? T(" terminó muy golpeado y sufre una Herida Grave", " ended badly battered and suffers a Severe Wound",
                    " terminou muito machucado e sofre uma Ferida Grave", "伤痕累累，身受重伤")
                : T(" terminó muy golpeado y sufre una Herida Leve", " ended badly battered and suffers a Light Wound",
                    " terminou muito machucado e sofre uma Ferida Leve", "伤痕累累，受了轻伤"));
        resumen += " (" + detalle.porcentajeVida + T("% de Vida", "% Health", "% de Vida", "% 生命") + "). " + tirada + ".";
        return true;
    }


    public static ResultadoCaidaCampania ResultadoPorMargen(int margen)
    {
        if (margen >= 0) return ResultadoCaidaCampania.Nada;
        if (margen >= MargenMinLeve) return ResultadoCaidaCampania.Leve;
        if (margen >= MargenMinGrave) return ResultadoCaidaCampania.Grave;
        if (margen >= MargenMinMoribundo) return ResultadoCaidaCampania.Moribundo;
        return ResultadoCaidaCampania.Muerte;
    }

    // Si ya estaba herido queda la peor herida y el contador vuelve al maximo de esa gravedad.
    private static void AplicarHeridaPorCaida(Personaje pers, GravedadHeridaCampania nueva, string causa, string faccion)
    {
        GravedadHeridaCampania peor = pers.GravedadHerida > nueva ? pers.GravedadHerida : nueva;
        if (peor == GravedadHeridaCampania.Moribundo)
        {
            return;
        }

        float horas = HorasPara(peor);
        pers.AplicarHerida(peor, horas, causa, faccion);
        if (peor == GravedadHeridaCampania.Grave)
        {
            pers.AplicarMoralBajaHoras(horas, DiarioPersonal.HeridaGrave);
        }
    }

    public static float HorasPara(GravedadHeridaCampania gravedad)
    {
        switch (gravedad)
        {
            case GravedadHeridaCampania.Leve: return Random.Range(HorasLeveMin, HorasLeveMax);
            case GravedadHeridaCampania.Grave: return Random.Range(HorasGraveMin, HorasGraveMax);
            default: return 0f;
        }
    }

    // DEBUG (HeridasDebugUI): aplica la gravedad pedida sin tirada.
    public static void DebugHerir(Personaje pers, GravedadHeridaCampania gravedad)
    {
        if (pers == null || pers.Camp_Muerto)
        {
            return;
        }

        if (gravedad == GravedadHeridaCampania.Moribundo)
        {
            pers.EstablecerEnCamilla(false);
            pers.AplicarMoribundo(Random.Range(HorasMoribundoMin, HorasMoribundoMax), null, null);
        }
        else
        {
            float horas = HorasPara(gravedad);
            pers.EstablecerEnCamilla(false);
            pers.AplicarHerida(gravedad, horas, null, null);
            if (gravedad == GravedadHeridaCampania.Grave)
            {
                pers.AplicarMoralBajaHoras(horas, DiarioPersonal.HeridaGrave);
            }
        }

        CampaignManager.Instance?.EscribirLog("-[DEBUG] " + pers.sNombre + ": " + gravedad + ".");
    }

    // Eventos de campania que hieren: Herida Leve (o se renueva la actual).
    public static void AplicarHeridaLeveDeEvento(Personaje pers)
    {
        if (pers == null || pers.Camp_Muerto || pers.EstaMoribundo)
        {
            return;
        }

        AplicarHeridaPorCaida(pers, GravedadHeridaCampania.Leve, null, null);
    }

    // Rasgo Resistente: la herida baja un nivel.
    public static bool BajarNivelHerida(Personaje pers)
    {
        if (pers == null || pers.Camp_Muerto)
        {
            return false;
        }

        switch (pers.GravedadHerida)
        {
            case GravedadHeridaCampania.Grave:
                pers.AplicarHerida(GravedadHeridaCampania.Leve, HorasPara(GravedadHeridaCampania.Leve), null, null);
                return true;
            case GravedadHeridaCampania.Leve:
                pers.LimpiarHerida();
                return true;
            default:
                return false;
        }
    }

    // ------------------------------------------------------------------ Paso del tiempo

    // Por personaje, en cada tramo de tiempo de campania.
    public static void ProcesarHorasPersonaje(Personaje pers, float horas, CampaignManager cm)
    {
        if (pers == null || pers.Camp_Muerto || horas <= 0f || pers.GravedadHerida == GravedadHeridaCampania.Ninguna)
        {
            return;
        }

        if (pers.EstaMoribundo)
        {
            if (pers.EstaEnCamilla)
            {
                pers.ReducirHorasHerida(horas * pers.MultiplicadorCuracionPorCicatrices());
                if (pers.CamillaEventoEnHoras >= 0f && pers.HorasRestantesHerida <= pers.CamillaEventoEnHoras)
                {
                    pers.ConsumirEventoCamilla();
                    ResolverEventoCamilla(pers, cm);
                    if (pers.Camp_Muerto || !pers.EstaMoribundo)
                    {
                        return;
                    }
                }

                if (pers.HorasRestantesHerida <= 0.0001f)
                {
                    Estabilizar(pers, cm);
                }
            }
            else
            {
                pers.ReducirLimiteMoribundo(horas);
                if (pers.HorasLimiteMoribundo <= 0.0001f)
                {
                    MatarPorHeridas(pers, cm, "-" + pers.sNombre + T(
                        " muere por sus heridas: nadie llegó a atenderlo a tiempo.",
                        " dies of their wounds: no one tended them in time.",
                        " morre por seus ferimentos: ninguém o atendeu a tempo.",
                        " 因伤势过重而死：没有人及时救治他。"));
                }
            }
            return;
        }

        float ritmo = (pers.EstaEnCamilla ? MultiplicadorCamilla(cm) : 1f) * pers.MultiplicadorCuracionPorCicatrices()
            * MultiplicadorTiendas(cm);
        pers.ReducirHorasHerida(horas * ritmo);
        if (pers.HorasRestantesHerida <= 0.0001f)
        {
            bool estabaEnCamilla = pers.EstaEnCamilla;
            pers.LimpiarHerida();
            cm?.EscribirLog("-" + pers.sNombre + (estabaEnCamilla
                ? T(" se recupera de sus heridas y deja la camilla.", " recovers from their wounds and leaves the stretcher.",
                    " se recupera dos ferimentos e deixa a maca.", " 伤势痊愈，离开了担架。")
                : T(" se recupera de sus heridas.", " recovers from their wounds.", " se recupera dos ferimentos.", " 伤势痊愈。")));
            RuntimeAnalytics.TrackCharacterState(pers, "recovered", "wound_timer");
            refrescoPendiente = true;
        }
    }

    private static void Estabilizar(Personaje pers, CampaignManager cm)
    {
        float horas = HorasPara(GravedadHeridaCampania.Grave);
        pers.AplicarHerida(GravedadHeridaCampania.Grave, horas, null, null);
        pers.AplicarMoralBajaHoras(horas, DiarioPersonal.HeridaGrave);
        pers.fVidaActual = Mathf.Max(pers.fVidaActual, 1f);
        cm?.EscribirLog("-" + pers.sNombre + T(
            " se estabiliza en la camilla. Ahora tiene una Herida Grave.",
            " stabilizes on the stretcher. They now have a Severe Wound.",
            " se estabiliza na maca. Agora tem uma Ferida Grave.",
            " 在担架上稳定了下来，现在身负重伤。"));
        refrescoPendiente = true;
    }

    private static void ResolverEventoCamilla(Personaje pers, CampaignManager cm)
    {
        int cicatricesPrevias = Mathf.Max(0, pers.Camp_Cicatrices - 1);
        int dc = DcBaseEventoCamilla + cicatricesPrevias;
        int dado = Random.Range(1, 21);
        int bonus = pers.ObtenerTSMentalTotalCampania();
        int margen = dado + bonus - dc;
        string tirada = " (" + T("Mental", "Mental", "Mental", "心智") + ": " + dado + (bonus >= 0 ? " + " : " - ") + Mathf.Abs(bonus)
            + " = " + (dado + bonus) + " vs DC " + dc + ")";

        if (margen >= MargenRecuperacionTotal)
        {
            pers.LimpiarHerida();
            pers.fVidaActual = Mathf.Max(pers.fVidaActual, 1f);
            cm?.EscribirLog("-" + pers.sNombre + T(
                " reacciona de forma asombrosa al tratamiento y se recupera del todo.",
                " responds astonishingly well to treatment and fully recovers.",
                " reage de forma surpreendente ao tratamento e se recupera totalmente.",
                " 对治疗反应惊人，完全康复了。") + tirada);
        }
        else if (margen >= 0)
        {
            pers.MultiplicarHorasHerida(FactorTiempoEventoBueno);
            cm?.EscribirLog("-" + pers.sNombre + T(
                " responde bien al tratamiento: el tiempo restante se reduce mucho.",
                " responds well to treatment: the remaining time is greatly reduced.",
                " responde bem ao tratamento: o tempo restante diminui muito.",
                " 对治疗反应良好：剩余时间大幅缩短。") + tirada);
        }
        else if (margen >= MargenMinTiempoExtra)
        {
            pers.MultiplicarHorasHerida(FactorTiempoEventoMalo);
            cm?.EscribirLog("-" + pers.sNombre + T(
                " tiene una recaída: el tratamiento se alarga.",
                " suffers a relapse: the treatment takes longer.",
                " tem uma recaída: o tratamento se prolonga.",
                " 病情反复：治疗时间延长。") + tirada);
        }
        else if (margen >= MargenMinMedicina)
        {
            if (cm != null && cm.GetOroActuales() >= CostoMedicinaEvento)
            {
                cm.CambiarOroActual(-CostoMedicinaEvento);
                cm.EscribirLog("-" + pers.sNombre + T(
                    " empeora de golpe. Los Curanderos gastan medicinas por " + CostoMedicinaEvento + " de oro para sostenerlo.",
                    " suddenly worsens. The Healers spend " + CostoMedicinaEvento + " gold on medicine to keep them alive.",
                    " piora de repente. Os Curandeiros gastam " + CostoMedicinaEvento + " de ouro em remédios para mantê-lo vivo.",
                    " 病情骤然恶化。医者花费" + CostoMedicinaEvento + "金币购买药物以保住他的性命。") + tirada);
            }
            else
            {
                MatarPorHeridas(pers, cm, "-" + pers.sNombre + T(
                    " empeora de golpe y no hay oro para las medicinas que necesitaba. Muere en la camilla.",
                    " suddenly worsens and there is no gold for the medicine they needed. Dies on the stretcher.",
                    " piora de repente e não há ouro para os remédios de que precisava. Morre na maca.",
                    " 病情骤然恶化，却没有钱购买所需的药物，死在了担架上。") + tirada);
            }
        }
        else
        {
            MatarPorHeridas(pers, cm, "-" + pers.sNombre + T(
                " sufre una complicación durante el tratamiento y muere en la camilla.",
                " suffers a complication during treatment and dies on the stretcher.",
                " sofre uma complicação durante o tratamento e morre na maca.",
                " 在治疗中出现并发症，死在了担架上。") + tirada);
        }

        refrescoPendiente = true;
    }

    // Muerte fuera de la batalla (Moribundo sin atender o evento de camilla): Obituario, duelo y rasgos.
    public static void MatarPorHeridas(Personaje pers, CampaignManager cm, string mensajeLog)
    {
        if (pers == null || pers.Camp_Muerto)
        {
            return;
        }

        string causa = pers.CausaHerida;
        string faccion = pers.FaccionHerida;
        bool enCamilla = pers.EstaEnCamilla;
        pers.Camp_Muerto = true;
        pers.fVidaActual = 0f;
        pers.LimpiarHerida();

        if (cm == null)
        {
            return;
        }

        cm.EscribirLog(mensajeLog);
        cm.AplicarTraitHeroeLocalMuerteSiCorresponde(pers);
        ObituarioRegistroSaveData registro = BitacoraArchivo.RegistrarCaida(pers, causa, cm.numeroTurno, faccion);
        if (registro != null)
        {
            registro.muerteDiferida = true;
            registro.muerteEnCamilla = enCamilla;
            string palabras = UltimasPalabras.LineaBitacora(registro);
            if (!string.IsNullOrEmpty(palabras) && cm.logDeCampania != null)
            {
                cm.logDeCampania.Escribir(palabras);
            }

            if (cm.scMenuPersonajes != null)
            {
                ObituarioHomenajes.ResolverDuelo(new[] { registro }, cm.scMenuPersonajes.listaPersonajes);
            }

            AvisoMuerteUI.Mostrar(pers, registro); // avisa al jugador y le deja escribir el epitafio
        }

        RuntimeAnalytics.TrackCharacterState(pers, "dead", "wounds");
        refrescoPendiente = true;
    }

    // Una vez por tramo de tiempo, despues de procesar a los personajes.
    public static void ProcesarHorasCaravana(CampaignManager cm, float horas)
    {
        if (cm == null || horas <= 0f)
        {
            return;
        }

        LiberarCamillasSobrantes(cm);

        if (TieneCuranderos(cm))
        {
            cm.curanderosProduccionHoras += horas;
            float periodo = HorasPeriodoProduccion(cm);
            while (cm.curanderosProduccionHoras >= periodo)
            {
                if (!Producir(cm))
                {
                    // Inventario lleno: el encargo queda listo y espera, sin acumular horas de mas ni perderse.
                    cm.curanderosProduccionHoras = periodo;
                    break;
                }

                cm.curanderosProduccionHoras -= periodo;
            }
        }

        if (refrescoPendiente)
        {
            refrescoPendiente = false;
            cm.RefrescarBarraPersonajesCampania(true);
            SequitoCuranderos curanderos = cm.scMenuSequito != null ? cm.scMenuSequito.ObtenerSequitoCuranderosActivo() : null;
            if (curanderos != null && curanderos.isActiveAndEnabled)
            {
                curanderos.Actualizar();
            }
        }
    }

    // Si se pierde el sequito (o baja la capacidad) se levanta a los que sobran; los Moribundos son los ultimos.
    private static void LiberarCamillasSobrantes(CampaignManager cm)
    {
        int sobrantes = CamillasOcupadas(cm) - CapacidadCamillas(cm);
        if (sobrantes <= 0)
        {
            return;
        }

        List<Personaje> pacientes = new List<Personaje>();
        foreach (Personaje pers in Personajes(cm))
        {
            if (pers != null && !pers.Camp_Muerto && pers.EstaEnCamilla)
            {
                pacientes.Add(pers);
            }
        }

        pacientes.Sort((a, b) => a.EstaMoribundo.CompareTo(b.EstaMoribundo));
        for (int i = 0; i < pacientes.Count && sobrantes > 0; i++, sobrantes--)
        {
            cm.EscribirLog(AlternarCamilla(pacientes[i], cm));
        }

        refrescoPendiente = true;
    }

    private static bool avisoInventarioLlenoMostrado;

    // Devuelve false solo si no hay lugar en el inventario (el encargo espera); true si se produjo o no habia nada que hacer.
    private static bool Producir(CampaignManager cm)
    {
        Equipo equipo = cm.scMenuPersonajes != null ? cm.scMenuPersonajes.scEquipo : null;
        if (equipo != null && !equipo.HayEspacioInventario())
        {
            if (!avisoInventarioLlenoMostrado)
            {
                avisoInventarioLlenoMostrado = true;
                cm.EscribirLog(T(
                    "-Los Curanderos tienen listo un encargo, pero el inventario está lleno. Libera espacio para recibirlo.",
                    "-The Healers have an order ready, but the inventory is full. Free up space to receive it.",
                    "-Os Curandeiros têm uma encomenda pronta, mas o inventário está cheio. Libere espaço para recebê-la.",
                    "-医者已备好一份成品，但物品栏已满。腾出空间后即可领取。"));
                IndicadorCuranderosUI.Mostrar(true);
            }

            return false;
        }

        avisoInventarioLlenoMostrado = false;
        ItemDatabase db = ItemSaveCatalog.GetRuntimeItemDatabase(cm);
        Item item = null;
        if (cm.curanderosProduccionModo == ModoProduccionUnguentos)
        {
            item = InstanciarUnguento(db);
        }
        else
        {
            bool moderada = Random.value < ChancePocionModerada(cm);
            item = db != null ? ItemSaveCatalog.InstantiateItemById(moderada ? IdPocionMedia : IdPocionMenor, db) : null;
            if (item == null && cm.scContprefab != null && cm.scContprefab.pocioncuracion != null)
            {
                item = Object.Instantiate(cm.scContprefab.pocioncuracion);
            }
        }

        if (item == null || equipo == null)
        {
            return true;
        }

        equipo.listInventario.Add(item.gameObject);
        RuntimeAnalytics.TrackItemAcquired(item, "healers_production");
        cm.EscribirLog(T("-Los Curanderos preparan: ", "-The Healers prepare: ", "-Os Curandeiros preparam: ", "-医者制作了：")
            + item.sNombreItem + ".");
        IndicadorCuranderosUI.Mostrar(false); // marca en el boton de Sequitos hasta que se abra el panel de Curanderos
        return true;
    }

    public static Item InstanciarUnguento(ItemDatabase db)
    {
        if (db == null || db.items == null)
        {
            return null;
        }

        foreach (ItemDatabaseEntry entry in db.items)
        {
            if (entry != null && entry.prefab is Cons_UnguentoCicatrices)
            {
                return ItemSaveCatalog.InstantiateItemById(entry.id, db);
            }
        }

        return null;
    }

    // ------------------------------------------------------------------ Textos de UI

    // Horas de reloj que faltan para curar la herida (o estabilizar al Moribundo en camilla), al ritmo actual.
    public static float HorasRealesRestantesHerida(Personaje pers)
    {
        if (pers == null)
        {
            return 0f;
        }

        float ritmo = pers.MultiplicadorCuracionPorCicatrices();
        if (!pers.EstaMoribundo && pers.EstaEnCamilla)
        {
            ritmo *= MultiplicadorCamilla(CampaignManager.Instance);
        }
        if (!pers.EstaMoribundo)
        {
            ritmo *= MultiplicadorTiendas(CampaignManager.Instance);
        }

        return pers.HorasRestantesHerida / Mathf.Max(0.01f, ritmo);
    }

    public static string Horas(float horas)
    {
        int h = Mathf.Max(1, Mathf.CeilToInt(horas));
        return h + " h";
    }

    private static IEnumerable<Personaje> Personajes(CampaignManager cm)
    {
        if (cm == null || cm.scMenuPersonajes == null || cm.scMenuPersonajes.listaPersonajes == null)
        {
            yield break;
        }

        foreach (Personaje pers in cm.scMenuPersonajes.listaPersonajes)
        {
            yield return pers;
        }
    }
}
