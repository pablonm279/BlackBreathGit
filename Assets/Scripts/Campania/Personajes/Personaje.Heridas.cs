using UnityEngine;

public enum GravedadHeridaCampania
{
    Ninguna = 0,
    Leve = 1,
    Grave = 2,
    Moribundo = 3
}

// Estado de heridas, camilla y cicatrices del personaje (ver SistemaHeridasCampania).
// Camp_Herido se mantiene sincronizado (true con cualquier herida) para no romper a quienes ya lo leen.
public partial class Personaje
{
    [SerializeField] private GravedadHeridaCampania campHeridaGravedad;
    // Leve/Grave: horas de curacion restantes. Moribundo en camilla: horas hasta estabilizarse.
    [SerializeField, Min(0f)] private float campHeridaHorasRestantes;
    // Moribundo fuera de camilla: horas hasta morir.
    [SerializeField, Min(0f)] private float campMoribundoHorasLimite;
    // Para el relleno del retrato: plazo con el que quedo Moribundo y duracion total de la estabilizacion en camilla.
    [SerializeField, Min(0f)] private float campMoribundoHorasLimiteInicial;
    [SerializeField, Min(0f)] private float campCamillaHorasTotales;
    [SerializeField] private bool campEnCamilla;
    // Moribundo en camilla: el evento ocurre cuando las horas restantes bajan de este valor. < 0 = ya ocurrio.
    [SerializeField] private float campCamillaEventoEnHoras = -1f;
    public int Camp_Cicatrices;
    // Quien lo dejo asi, para el Obituario si muere fuera de la batalla.
    [SerializeField] private string campHeridaCausa;
    [SerializeField] private string campHeridaFaccionId;

    public GravedadHeridaCampania GravedadHerida => campHeridaGravedad;
    public bool EstaMoribundo => campHeridaGravedad == GravedadHeridaCampania.Moribundo;
    public bool EstaEnCamilla => campEnCamilla;
    public float HorasRestantesHerida => Mathf.Max(0f, campHeridaHorasRestantes);
    public float HorasLimiteMoribundo => Mathf.Max(0f, campMoribundoHorasLimite);
    public float HorasLimiteMoribundoInicial => campMoribundoHorasLimiteInicial;
    public float HorasCamillaTotales => campCamillaHorasTotales;

    // 0 = recien caido, 1 = muere (Moribundo fuera de camilla).
    public float ProgresoHaciaMuerte()
    {
        float inicial = campMoribundoHorasLimiteInicial > 0.0001f
            ? campMoribundoHorasLimiteInicial
            : Mathf.Max(campMoribundoHorasLimite, 24f); // partidas guardadas antes de este campo
        return Mathf.Clamp01(1f - campMoribundoHorasLimite / inicial);
    }

    // 1 = recien acostado, 0 = estabilizado (Moribundo en camilla).
    public float ProgresoRestanteEstabilizacion()
    {
        float total = campCamillaHorasTotales > 0.0001f
            ? campCamillaHorasTotales
            : Mathf.Max(campHeridaHorasRestantes, 48f); // partidas guardadas antes de este campo
        return Mathf.Clamp01(campHeridaHorasRestantes / total);
    }
    public float CamillaEventoEnHoras => campCamillaEventoEnHoras;
    public string CausaHerida => campHeridaCausa ?? string.Empty;
    public string FaccionHerida => campHeridaFaccionId ?? string.Empty;

    // Moribundos y pacientes en camilla no combaten ni hacen actividades.
    public bool EstaIncapacitadoPorHeridas()
    {
        return !Camp_Muerto && (EstaMoribundo || campEnCamilla);
    }

    // Cada cicatriz hace un 10% mas lenta la curacion de Vida y de heridas en campania (multiplicativo).
    public float MultiplicadorCuracionPorCicatrices()
    {
        return Mathf.Pow(0.9f, Mathf.Max(0, Camp_Cicatrices));
    }

    public void AplicarHerida(GravedadHeridaCampania gravedad, float horas, string causa, string faccionId)
    {
        if (gravedad != GravedadHeridaCampania.Ninguna)
            DiarioPersonal.Herida(this, gravedad, horas, causa);
        campHeridaGravedad = gravedad;
        campHeridaHorasRestantes = Mathf.Max(0f, horas);
        campCamillaEventoEnHoras = -1f;
        if (!string.IsNullOrEmpty(causa) || !string.IsNullOrEmpty(faccionId))
        {
            campHeridaCausa = causa;
            campHeridaFaccionId = faccionId;
        }
        Camp_Herido = gravedad != GravedadHeridaCampania.Ninguna;
    }

    public void AplicarMoribundo(float horasLimite, string causa, string faccionId)
    {
        AplicarHerida(GravedadHeridaCampania.Moribundo, 0f, causa, faccionId);
        campMoribundoHorasLimite = Mathf.Max(0f, horasLimite);
        campMoribundoHorasLimiteInicial = campMoribundoHorasLimite;
        campCamillaHorasTotales = 0f;
        fVidaActual = 0f;
    }

    public void LimpiarHerida()
    {
        if (campHeridaGravedad != GravedadHeridaCampania.Ninguna && !Camp_Muerto)
            DiarioPersonal.Anotar(this, sNombre + BitacoraTextos.T(" se recuperó de sus heridas. Por fin puede dejar las vendas.", " recovered from the wounds and put the bandages aside.", " se recuperou dos ferimentos e deixou as ataduras de lado.", "伤势痊愈，终于可以拆掉绷带了。"));
        campHeridaGravedad = GravedadHeridaCampania.Ninguna;
        campHeridaHorasRestantes = 0f;
        campMoribundoHorasLimite = 0f;
        campCamillaEventoEnHoras = -1f;
        campEnCamilla = false;
        Camp_Herido = false;
    }

    public void EstablecerEnCamilla(bool enCamilla)
    {
        campEnCamilla = enCamilla && campHeridaGravedad != GravedadHeridaCampania.Ninguna && !Camp_Muerto;
    }

    public void IniciarEstabilizacionCamilla(float horas)
    {
        campHeridaHorasRestantes = Mathf.Max(0f, horas);
        campCamillaHorasTotales = campHeridaHorasRestantes;
        campCamillaEventoEnHoras = campHeridaHorasRestantes * 0.5f;
    }

    public void ConsumirEventoCamilla()
    {
        campCamillaEventoEnHoras = -1f;
    }

    public void MultiplicarHorasHerida(float factor)
    {
        campHeridaHorasRestantes = Mathf.Max(0f, campHeridaHorasRestantes * Mathf.Max(0f, factor));
    }

    public void ReducirHorasHerida(float horas)
    {
        campHeridaHorasRestantes = Mathf.Max(0f, campHeridaHorasRestantes - Mathf.Max(0f, horas));
    }

    public void ReducirLimiteMoribundo(float horas)
    {
        campMoribundoHorasLimite = Mathf.Max(0f, campMoribundoHorasLimite - Mathf.Max(0f, horas));
    }

    public void RestaurarEstadoHeridas(
        int gravedad,
        float horas,
        float limiteMoribundo,
        bool enCamilla,
        float eventoEnHoras,
        int cicatrices,
        string causa,
        string faccionId,
        bool heridoLegacy)
    {
        campHeridaGravedad = (GravedadHeridaCampania)Mathf.Clamp(gravedad, 0, 3);
        campHeridaHorasRestantes = Mathf.Max(0f, horas);
        campMoribundoHorasLimite = Mathf.Max(0f, limiteMoribundo);
        campCamillaEventoEnHoras = eventoEnHoras;
        Camp_Cicatrices = Mathf.Max(0, cicatrices);
        campHeridaCausa = causa;
        campHeridaFaccionId = faccionId;

        // Partidas anteriores al sistema: el Herido viejo pasa a Herida Leve de 1 dia.
        if (campHeridaGravedad == GravedadHeridaCampania.Ninguna && heridoLegacy)
        {
            campHeridaGravedad = GravedadHeridaCampania.Leve;
            campHeridaHorasRestantes = 24f;
        }

        Camp_Herido = campHeridaGravedad != GravedadHeridaCampania.Ninguna;
        campEnCamilla = enCamilla && Camp_Herido;
    }

    public void RestaurarProgresoMoribundo(float limiteInicial, float camillaTotales)
    {
        campMoribundoHorasLimiteInicial = Mathf.Max(0f, limiteInicial);
        campCamillaHorasTotales = Mathf.Max(0f, camillaTotales);
    }
}
