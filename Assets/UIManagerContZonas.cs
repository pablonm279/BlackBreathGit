using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManagerContZonas : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Transform contenedor;
    [SerializeField] private UiClimaZonaMenu prefabClimaZona;
    [SerializeField] private bool ocultarPlantillasIniciales = true;

    [Header("Sprites de clima")]
    [SerializeField] private Sprite climaSol;
    [SerializeField] private Sprite climaCalor;
    [SerializeField] private Sprite climaLluvia;
    [SerializeField] private Sprite climaNieve;
    [SerializeField] private Sprite climaNiebla;
    [SerializeField] private Sprite climaAlmasDanzantes;
    [SerializeField] private Sprite climaAuroraBoreal;
    [SerializeField] private Sprite climaNedukazalNormal;
    [SerializeField] private Sprite climaNedukazalMasacre;

    private readonly List<UiClimaZonaMenu> instancias = new List<UiClimaZonaMenu>();
    internal IReadOnlyList<UiClimaZonaMenu> Instancias => instancias;
    private readonly List<UiClimaZonaMenu> plantillasIniciales = new List<UiClimaZonaMenu>();
    private bool plantillasInicialesCapturadas;
    private int zonaActual = -1;
    private MetaprogresionSaveData metaprogresionActual;

    private void Awake()
    {
        AutoVincular();
        CapturarPlantillasIniciales();
    }

    private void OnDisable()
    {
        LimpiarInstancias();
    }

    public void MostrarRegion(int zonaId, MetaprogresionSaveData metaprogresion)
    {
        zonaActual = zonaId;
        metaprogresionActual = metaprogresion;

        AutoVincular();
        CapturarPlantillasIniciales();
        LimpiarInstancias();

        if (contenedor == null || zonaId <= 0)
        {
            return;
        }

        List<ClimaZonaProbabilidad> climas = ClimaZonaCatalog.ObtenerProbabilidadesZona(zonaId, ObtenerAtributosZona(zonaId));
        climas.Sort(CompararClimasPorProbabilidad);
        for (int i = 0; i < climas.Count; i++)
        {
            ClimaZonaProbabilidad clima = climas[i];
            if (clima.porcentaje <= 0)
            {
                continue;
            }

            UiClimaZonaMenu item = CrearItem();
            if (item == null)
            {
                continue;
            }

            item.TipoClima = clima.tipoClima;
            bool descubierto = EstaDescubierto(clima.tipoClima);
            Sprite sprite = ObtenerSpriteClima(clima.tipoClima);
            string textoTooltip = descubierto
                ? ClimaZonaCatalog.ObtenerTooltipCampania(clima.tipoClima)
                : ClimaZonaCatalog.ObtenerTextoClimaExclusivoDesconocido();

            item.Configurar(
                sprite,
                clima.porcentaje,
                textoTooltip,
                traducirTooltip: false);
            item.gameObject.name = descubierto
                ? "UiClimaszonaMenu_" + ClimaZonaCatalog.ObtenerNombreInterno(clima.tipoClima)
                : "UiClimaszonaMenu_ClimaExclusivoDesconocido";

            instancias.Add(item);
        }
    }

    public void Refrescar()
    {
        if (zonaActual >= 0)
        {
            MostrarRegion(zonaActual, metaprogresionActual);
        }
    }

    private void AutoVincular()
    {
        if (contenedor == null)
        {
            contenedor = transform;
        }

        if (prefabClimaZona == null && contenedor != null)
        {
            prefabClimaZona = BuscarPlantillaClima();
        }
    }

    private UiClimaZonaMenu BuscarPlantillaClima()
    {
        if (contenedor == null)
        {
            return null;
        }

        UiClimaZonaMenu[] existentes = contenedor.GetComponentsInChildren<UiClimaZonaMenu>(true);
        for (int i = 0; i < existentes.Length; i++)
        {
            UiClimaZonaMenu existente = existentes[i];
            if (existente != null && existente.transform != contenedor)
            {
                return existente;
            }
        }

        return null;
    }

    private void CapturarPlantillasIniciales()
    {
        if (plantillasInicialesCapturadas || contenedor == null)
        {
            return;
        }

        UiClimaZonaMenu[] existentes = contenedor.GetComponentsInChildren<UiClimaZonaMenu>(true);
        for (int i = 0; i < existentes.Length; i++)
        {
            UiClimaZonaMenu existente = existentes[i];
            if (existente == null || existente.transform == contenedor)
            {
                continue;
            }

            if (prefabClimaZona == null)
            {
                prefabClimaZona = existente;
            }

            plantillasIniciales.Add(existente);
            if (ocultarPlantillasIniciales)
            {
                existente.gameObject.SetActive(false);
            }
        }

        plantillasInicialesCapturadas = true;
    }

    private UiClimaZonaMenu CrearItem()
    {
        if (prefabClimaZona != null)
        {
            UiClimaZonaMenu item = Instantiate(prefabClimaZona, contenedor);
            item.gameObject.SetActive(true);
            return item;
        }

        return CrearItemFallback();
    }

    private UiClimaZonaMenu CrearItemFallback()
    {
        GameObject itemGo = new GameObject("UiClimaszonaMenu", typeof(RectTransform), typeof(Image));
        itemGo.transform.SetParent(contenedor, false);

        RectTransform rect = itemGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(80f, 80f);

        Image imagen = itemGo.GetComponent<Image>();
        imagen.raycastTarget = true;
        imagen.preserveAspect = true;

        GameObject chancesGo = new GameObject("Chances", typeof(RectTransform), typeof(TextMeshProUGUI));
        chancesGo.transform.SetParent(itemGo.transform, false);
        RectTransform chancesRect = chancesGo.GetComponent<RectTransform>();
        chancesRect.anchorMin = new Vector2(0.5f, 0f);
        chancesRect.anchorMax = new Vector2(0.5f, 0f);
        chancesRect.anchoredPosition = new Vector2(0f, -8f);
        chancesRect.sizeDelta = new Vector2(120f, 32f);

        TextMeshProUGUI texto = chancesGo.GetComponent<TextMeshProUGUI>();
        texto.font = TipografiaInterfaz.Datos;
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = 24f;
        texto.raycastTarget = false;

        return itemGo.AddComponent<UiClimaZonaMenu>();
    }

    private void LimpiarInstancias()
    {
        for (int i = 0; i < instancias.Count; i++)
        {
            if (instancias[i] != null)
            {
                Destroy(instancias[i].gameObject);
            }
        }

        instancias.Clear();
    }

    private bool EstaDescubierto(int tipoClima)
    {
        if (!ClimaZonaCatalog.EsClimaExclusivoRegion(tipoClima))
        {
            return true;
        }

        if (metaprogresionActual != null
            && metaprogresionActual.climasExclusivosDescubiertos != null
            && metaprogresionActual.climasExclusivosDescubiertos.Contains(tipoClima))
        {
            return true;
        }

        return MetaprogresionManager.Instance != null
            && MetaprogresionManager.Instance.ClimaExclusivoDescubierto(tipoClima);
    }

    private static int CompararClimasPorProbabilidad(ClimaZonaProbabilidad a, ClimaZonaProbabilidad b)
    {
        int comparacion = b.porcentaje.CompareTo(a.porcentaje);
        return comparacion != 0
            ? comparacion
            : a.tipoClima.CompareTo(b.tipoClima);
    }

    private AtributosZona ObtenerAtributosZona(int zonaId)
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.scAtributosZona == null || campaign.scAtributosZona.ID != zonaId)
        {
            return null;
        }

        return campaign.scAtributosZona;
    }

    private Sprite ObtenerSpriteClima(int tipoClima)
    {
        if (tipoClima == ClimaZonaCatalog.ClimaFuegoFurioso) return ClimaZonaCatalog.IconoFuegoFurioso();
        if (tipoClima == ClimaZonaCatalog.ClimaAlmasDanzantes) return ClimaZonaCatalog.IconoFantasma();
        if (tipoClima == CampaignManager.ClimaDerrumbe) return ClimaZonaCatalog.IconoDerrumbe();
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign != null)
        {
            switch (tipoClima)
            {
                case ClimaZonaCatalog.ClimaSol: return campaign.clima_sol;
                case ClimaZonaCatalog.ClimaCalor: return campaign.clima_calor;
                case ClimaZonaCatalog.ClimaLluvia: return campaign.clima_lluvia;
                case ClimaZonaCatalog.ClimaNieve: return campaign.clima_nieve;
                case ClimaZonaCatalog.ClimaTormentaNieve: return campaign.ObtenerSpriteTormentaNieve();
                case ClimaZonaCatalog.ClimaNiebla: return campaign.clima_niebla;
                case ClimaZonaCatalog.ClimaAuroraBoreal: return campaign.clima_auroraboreal;
                case ClimaZonaCatalog.ClimaNedukazalNormal: return campaign.clima_NedukazalNormal;
                case ClimaZonaCatalog.ClimaNedukazalMasacre: return campaign.clima_NedukazalMasacre;
            }
        }

        switch (tipoClima)
        {
            case ClimaZonaCatalog.ClimaSol:
                return climaSol != null ? climaSol : Resources.Load<Sprite>("Imagenes/clima_despejado");
            case ClimaZonaCatalog.ClimaCalor:
                return climaCalor != null ? climaCalor : Resources.Load<Sprite>("Imagenes/calor");
            case ClimaZonaCatalog.ClimaLluvia:
                return climaLluvia != null ? climaLluvia : Resources.Load<Sprite>("Imagenes/clima_lluvia 1");
            case ClimaZonaCatalog.ClimaNieve:
                return climaNieve != null ? climaNieve : Resources.Load<Sprite>("Imagenes/clima_frio");
            case ClimaZonaCatalog.ClimaTormentaNieve:
                return Resources.Load<Sprite>("Imagenes/clima_tormenta_nieve");
            case ClimaZonaCatalog.ClimaNiebla:
                return climaNiebla != null ? climaNiebla : Resources.Load<Sprite>("Imagenes/clima_niebla 1");
            case ClimaZonaCatalog.ClimaAuroraBoreal:
                return climaAuroraBoreal != null ? climaAuroraBoreal : Resources.Load<Sprite>("Clima_Aurora");
            case ClimaZonaCatalog.ClimaNedukazalNormal:
                return climaNedukazalNormal != null ? climaNedukazalNormal : Resources.Load<Sprite>("Imagenes/clima_normal, nedukazal");
            case ClimaZonaCatalog.ClimaNedukazalMasacre:
                return climaNedukazalMasacre != null ? climaNedukazalMasacre : Resources.Load<Sprite>("Imagenes/Nedukazal_masacre");
            default:
                return null;
        }
    }
}

public struct ClimaZonaProbabilidad
{
    public int tipoClima;
    public int porcentaje;

    public ClimaZonaProbabilidad(int tipoClima, int porcentaje)
    {
        this.tipoClima = tipoClima;
        this.porcentaje = porcentaje;
    }
}

public static class ClimaZonaCatalog
{
    public const int ClimaSol = 1;
    public const int ClimaCalor = 2;
    public const int ClimaLluvia = 3;
    public const int ClimaNieve = 4;
    public const int ClimaNiebla = 5;
    public const int ClimaAlmasDanzantes = 6;
    public const int ClimaAuroraBoreal = 7;
    public const int ClimaNedukazalNormal = 8;
    public const int ClimaNedukazalMasacre = 9;
    public const int ClimaTormentaNieve = 10;
    public const int ChancesDerrumbeNedukazal = 20;
    public const int ClimaFuegoFurioso = 12;
    public static Sprite IconoFuegoFurioso() => Resources.Load<Sprite>("Ascua/Almas");
    public static Sprite IconoFantasma() => Resources.Load<Sprite>("Ascua/Fantasma");
    public static Sprite IconoDerrumbe() => Resources.Load<Sprite>("Imagenes/clima_derrumbe");
    // Tormenta de Nieve: tirada independiente antes del clima del Paso (ver MenuDescanso.TiradaClima).
    public const int ChancesTormentaNieveBase = 20;
    public const int BonusTormentaNieveTrasNieve = 20;

    public static List<ClimaZonaProbabilidad> ObtenerProbabilidadesZona(int zonaId)
    {
        return ObtenerProbabilidadesZona(zonaId, null);
    }

    public static List<ClimaZonaProbabilidad> ObtenerProbabilidadesZona(int zonaId, AtributosZona atributosZona)
    {
        List<ClimaZonaProbabilidad> climas = new List<ClimaZonaProbabilidad>();
        int tipoEspecial1;
        int tipoEspecial2;
        ObtenerTiposEspeciales(zonaId, out tipoEspecial1, out tipoEspecial2);

        if (tipoEspecial1 == 0)
        {
            return climas;
        }

        if (atributosZona != null && atributosZona.ID == zonaId)
        {
            AgregarDesdeUmbrales(
                climas,
                atributosZona.Clima_chances_Sol,
                atributosZona.Clima_chances_Calor,
                atributosZona.Clima_chances_Lluvia,
                atributosZona.Clima_chances_Nieve,
                atributosZona.Clima_chances_Niebla,
                atributosZona.Clima_chances_EspecialZona1,
                atributosZona.Clima_chances_EspecialZona2,
                tipoEspecial1,
                tipoEspecial2);
            AgregarClimaIndependiente(climas, zonaId);
            return climas;
        }

        switch (zonaId)
        {
            case PrePartidaManager.ZonaBosqueArdiente:
                AgregarDesdeUmbrales(climas, 40, 60, 70, 70, 85, 100, 0, ClimaAlmasDanzantes, 0);
                break;
            case PrePartidaManager.ZonaPasoVientoHelado:
                AgregarDesdeUmbrales(climas, 40, 40, 43, 75, 91, 100, 0, ClimaAuroraBoreal, ClimaTormentaNieve);
                break;
            case PrePartidaManager.ZonaNedukazal:
                AgregarDesdeUmbrales(climas, 0, 0, 0, 0, 0, 62, 100, ClimaNedukazalNormal, ClimaNedukazalMasacre);
                break;
        }

        AgregarClimaIndependiente(climas, zonaId);
        return climas;
    }

    // Probabilidades base de las tiradas independientes, sin modificadores del día anterior.
    private static void AgregarClimaIndependiente(List<ClimaZonaProbabilidad> climas, int zonaId)
    {
        bool derrumbe = zonaId == PrePartidaManager.ZonaNedukazal;
        if (!derrumbe && zonaId != PrePartidaManager.ZonaPasoVientoHelado) return;

        int tipo = derrumbe ? CampaignManager.ClimaDerrumbe : ClimaTormentaNieve;
        int chance = derrumbe ? ChancesDerrumbeNedukazal : ChancesTormentaNieveBase;
        climas.RemoveAll(c => c.tipoClima == tipo);
        int restante = 100 - chance;
        int asignado = 0;
        int indiceMayor = -1;
        for (int i = 0; i < climas.Count; i++)
        {
            ClimaZonaProbabilidad clima = climas[i];
            clima.porcentaje = Mathf.RoundToInt(clima.porcentaje * restante / 100f);
            climas[i] = clima;
            asignado += clima.porcentaje;
            if (indiceMayor < 0 || clima.porcentaje > climas[indiceMayor].porcentaje)
            {
                indiceMayor = i;
            }
        }

        if (indiceMayor >= 0 && asignado != restante)
        {
            ClimaZonaProbabilidad mayor = climas[indiceMayor];
            mayor.porcentaje += restante - asignado;
            climas[indiceMayor] = mayor;
        }

        climas.Add(new ClimaZonaProbabilidad(tipo, chance));
    }

    private static void ObtenerTiposEspeciales(int zonaId, out int tipoEspecial1, out int tipoEspecial2)
    {
        tipoEspecial1 = 0;
        tipoEspecial2 = 0;

        switch (zonaId)
        {
            case PrePartidaManager.ZonaBosqueArdiente:
                tipoEspecial1 = ClimaAlmasDanzantes;
                break;
            case PrePartidaManager.ZonaPasoVientoHelado:
                tipoEspecial1 = ClimaAuroraBoreal;
                tipoEspecial2 = ClimaTormentaNieve;
                break;
            case PrePartidaManager.ZonaNedukazal:
                tipoEspecial1 = ClimaNedukazalNormal;
                tipoEspecial2 = ClimaNedukazalMasacre;
                break;
        }
    }

    public static bool EsClimaExclusivoRegion(int tipoClima)
    {
        return tipoClima == ClimaFuegoFurioso || tipoClima == ClimaAlmasDanzantes
            || tipoClima == ClimaAuroraBoreal
            || tipoClima == ClimaNedukazalNormal
            || tipoClima == ClimaNedukazalMasacre
            || tipoClima == CampaignManager.ClimaDerrumbe
            || tipoClima == ClimaTormentaNieve;
    }

    public static string ObtenerTooltipCampania(int tipoClima)
    {
        int idioma = ObtenerIdiomaActual();
        switch (tipoClima)
        {
            case ClimaSol:
                return LocalizarTooltip(
                    idioma,
                    "Despejado: +10% Rango de Visión de día.",
                    "Clear: +10% Vision Range during the day.",
                    "Céu limpo: +10% Alcance de Visão durante o dia.",
                    "晴天：白天视野范围 +10%。");
            case ClimaFuegoFurioso:
                return LocalizarTooltip(idioma,
                    "Durante 12 horas, los incendios del Bosque Ardiente se intensifican y los focos crecen un 30 % más rápido.",
                    "For 12 hours, fires in the Burning Forest intensify and spread 30% faster.",
                    "Durante 12 horas, os incêndios na Floresta Ardente se intensificam e os focos se alastram 30% mais rápido.",
                    "在这12小时内，燃烧森林的火势加剧，蔓延速度提高30%。");
            case ClimaCalor:
                return LocalizarTooltip(
                    idioma,
                    "Ola de Calor: +1 Fatiga. Día Libre da +5 Esperanza, otras Tareas Civiles dan -3.",
                    "Heat Wave: +1 Fatigue. Day Off grants +5 Hope; other Civil Tasks grant -3.",
                    "Onda de Calor: +1 Fadiga. Dia Livre concede +5 Esperança; outras Tarefas Civis concedem -3.",
                    "热浪：+1 疲劳。休息日给予 +5 希望，其他平民任务给予 -3。");
            case ClimaLluvia:
                return LocalizarTooltip(
                    idioma,
                    "Lluvia: -5 Esperanza. -15% Recolección de Suministros, -10% probabilidad de Emboscada.",
                    "Rain: -5 Hope. -15% Supply Gathering, -10% Ambush chance.",
                    "Chuva: -5 Esperança. -15% Coleta de Suprimentos, -10% chance de Emboscada.",
                    "雨天：-5 希望。补给采集 -15%，伏击概率 -10%。");
            case ClimaNieve:
                return LocalizarTooltip(
                    idioma,
                    "Nieve: -15% velocidad de viaje y Recolecciones, -20% Emboscada. Cada tramo recorrido da -3 Esperanza.",
                    "Snow: -15% travel speed and Gathering, -20% Ambush chance. Each traveled segment causes -3 Hope.",
                    "Neve: -15% de velocidade de viagem e Coletas, -20% de Emboscada. Cada trecho percorrido causa -3 Esperança.",
                    "降雪：旅行速度与采集 -15%，伏击 -20%。每经过一段路程 -3 希望。");
            case ClimaTormentaNieve:
                return LocalizarTooltip(
                    idioma,
                    "Tormenta de Nieve: solo permite Descansar, Guardia o la Barrera contra la Intemperie. -20% velocidad de viaje, -20% Recolecciones, -25% Emboscada. Cada tramo recorrido da -3 Esperanza.",
                    "Snowstorm: only Rest, Guard or Weather Ward is allowed. -20% travel speed, -20% Gathering, -25% Ambush chance. Each traveled segment causes -3 Hope.",
                    "Tempestade de Neve: só permite Descansar, Vigiar ou a Barreira contra as Intempéries. -20% de velocidade de viagem, -20% de Coletas, -25% de Emboscada. Cada trecho percorrido causa -3 Esperança.",
                    "暴风雪：仅允许休息、警戒或风雨屏障。旅行速度 -20%，采集 -20%，伏击 -25%。每经过一段路程 -3 希望。");
            case ClimaNiebla:
                return LocalizarTooltip(
                    idioma,
                    "Niebla: -15% Visión, -20% Recolecciones, -10% Exploración, -20% Emboscada.",
                    "Fog: -15% Vision, -20% Gathering, -10% Exploration, -20% Ambush chance.",
                    "Névoa: -15% Visão, -20% Coletas, -10% Exploração, -20% chance de Emboscada.",
                    "迷雾：视野 -15%，采集 -20%，探索 -10%，伏击 -20%。");
            case ClimaAlmasDanzantes:
                return LocalizarTooltip(
                    idioma,
                    "Almas Danzantes: +3 Esperanza por viaje, -100% probabilidad de Emboscada.",
                    "Dancing Souls: +3 Hope per journey, -100% Ambush chance.",
                    "Almas Dançantes: +3 Esperança por viagem, -100% chance de Emboscada.",
                    "舞动的亡魂：每段旅程 +3 希望，伏击概率 -100%。");
            case ClimaAuroraBoreal:
                return LocalizarTooltip(
                    idioma,
                    "Aurora Boreal: +10 Esperanza.",
                    "Aurora Borealis: +10 Hope.",
                    "Aurora Boreal: +10 Esperança.",
                    "北极光：+10 希望。");
            case CampaignManager.ClimaDerrumbe:
                return LocalizarTooltip(idioma,
                    "Derrumbe: -40% Visión, los viajes tardan +10%, -20% Emboscada. Dura hasta el próximo amanecer.",
                    "Cave-in: -40% Vision, travel takes +10% longer, -20% Ambush. Lasts until the next dawn.",
                    "Desabamento: -40% Visão, viagens demoram +10%, -20% Emboscada. Dura até o próximo amanhecer.",
                    "塌方：视野 -40%，旅行耗时 +10%，伏击 -20%。持续到下一次黎明。");
            case ClimaNedukazalNormal:
                return LocalizarTooltip(
                    idioma,
                    "Nedukazal está a oscuras.",
                    "Nedukazal is shrouded in darkness.",
                    "Nedukazal está às escuras.",
                    "内杜卡赞陷入黑暗。");
            case ClimaNedukazalMasacre:
                return LocalizarTooltip(
                    idioma,
                    "Masacre: Nedukazal está siendo atacada. -10 Esperanza. +10% Emboscada. Los Zúrkil están potenciados.",
                    "Massacre: Nedukazal is under attack. -10 Hope. +10% Ambush chance. The Zúrkil are empowered.",
                    "Massacre: Nedukazal está sendo atacada. -10 Esperança. +10% de Emboscada. Os Zúrkil estão fortalecidos.",
                    "屠杀：内杜卡赞正遭到攻击。-10 希望。伏击 +10%。扎奇尔得到强化。");
            default:
                return string.Empty;
        }
    }

    public static string ObtenerTextoClimaExclusivoDesconocido()
    {
        int idioma = ObtenerIdiomaActual();

        switch (idioma)
        {
            case TRADU.IdiomaChinoSimplificado:
                return "未知的专属天气";
            case TRADU.IdiomaIngles:
                return "Unknown exclusive weather";
            case TRADU.IdiomaPortugues:
                return "Clima exclusivo desconhecido";
            default:
                return "Clima exclusivo desconocido";
        }
    }

    private static int ObtenerIdiomaActual()
    {
        return TRADU.i != null
            ? TRADU.i.nIdioma
            : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);
    }

    private static string LocalizarTooltip(int idioma, string es, string en, string pt, string zh)
    {
        switch (idioma)
        {
            case TRADU.IdiomaChinoSimplificado:
                return zh;
            case TRADU.IdiomaIngles:
                return en;
            case TRADU.IdiomaPortugues:
                return pt;
            default:
                return es;
        }
    }

    public static string ObtenerNombreInterno(int tipoClima)
    {
        switch (tipoClima)
        {
            case ClimaSol: return "Despejado";
            case ClimaFuegoFurioso: return "FuegoFurioso";
            case ClimaCalor: return "Calor";
            case ClimaLluvia: return "Lluvia";
            case ClimaNieve: return "Nieve";
            case ClimaTormentaNieve: return "TormentaNieve";
            case ClimaNiebla: return "Niebla";
            case ClimaAlmasDanzantes: return "AlmasDanzantes";
            case ClimaAuroraBoreal: return "AuroraBoreal";
            case CampaignManager.ClimaDerrumbe: return "NedukazalDerrumbe";
            case ClimaNedukazalNormal: return "NedukazalOscuridad";
            case ClimaNedukazalMasacre: return "NedukazalMasacre";
            default: return "Desconocido";
        }
    }

    private static void AgregarDesdeUmbrales(
        List<ClimaZonaProbabilidad> climas,
        int sol,
        int calor,
        int lluvia,
        int nieve,
        int niebla,
        int especial1,
        int especial2,
        int tipoEspecial1,
        int tipoEspecial2)
    {
        int anterior = 0;
        anterior = AgregarTramo(climas, ClimaSol, anterior, sol);
        anterior = AgregarTramo(climas, tipoEspecial1 == ClimaAlmasDanzantes ? ClimaFuegoFurioso : ClimaCalor, anterior, calor);
        anterior = AgregarTramo(climas, ClimaLluvia, anterior, lluvia);
        anterior = AgregarTramo(climas, ClimaNieve, anterior, nieve);
        anterior = AgregarTramo(climas, ClimaNiebla, anterior, niebla);

        if (tipoEspecial1 > 0)
        {
            anterior = AgregarTramo(climas, tipoEspecial1, anterior, especial1);
        }

        if (tipoEspecial2 > 0)
        {
            AgregarTramo(climas, tipoEspecial2, anterior, especial2);
        }
    }

    private static int AgregarTramo(List<ClimaZonaProbabilidad> climas, int tipoClima, int anterior, int umbral)
    {
        int porcentaje = Mathf.Clamp(umbral - anterior, 0, 100);
        if (porcentaje > 0)
        {
            climas.Add(new ClimaZonaProbabilidad(tipoClima, porcentaje));
        }

        return Mathf.Max(anterior, umbral);
    }
}
