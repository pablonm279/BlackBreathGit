using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UnidadCanvas : MonoBehaviour
{
    private const string RutaFuenteTextoFlotanteDanio = "Fuentes/SpectralSC/TextoFlotanteDaño";
    private const float EscalaTextoProbabilidad = 0.68f;
    private const float OffsetYTextoProbabilidad = 5.8f;
    private static readonly Vector2 PaddingFondoTextoProbabilidad = new Vector2(0.8f, 0.35f);
    private static readonly Color ColorFondoTextoProbabilidad = new Color(0.015f, 0.02f, 0.025f, 0.72f);
    private const float AmplitudPulsoTextoProbabilidad = 0.035f;
    private const float VelocidadPulsoTextoProbabilidad = 3.1f;
    private const float AlphaMinPulsoTextoProbabilidad = 0.9f;
    private const float AlphaMaxPulsoTextoProbabilidad = 1f;
    private const float AlphaGlowTextoProbabilidad = 0.34f;
    private const float DuracionMinimaRotuloHabilidadIA = 4f;

    public GameObject unidadCanvas;
    public TextMeshProUGUI txtDaño;
    public TextMeshProUGUI txtArmadura;
    public GameObject PrefabtxtDaño;
    public GameObject PrefabtxtValentia;
    public GameObject imMarcador;
    public TextMeshProUGUI txtProbabilidad;
    public GameObject PrefabtxtProbabilidad;

    public TextMeshProUGUI txtVida;


    public RectTransform barraVida;
    private Vector3 escalaBase;
    [SerializeField] private Image barraVidaDamageFill;
    [SerializeField] private Color barraVidaDamageColor = new Color(0.75f, 0.12f, 0.12f, 0.6f);
    [SerializeField] private float barraVidaDamageDelay = 0.12f;
    [SerializeField] private float barraVidaDamageSpeed = 0.9f;
    [SerializeField] private Image barraVidaHealFill;
    [SerializeField] private Color barraVidaHealColor = new Color(1f, 0.85f, 0.2f, 0.6f);
    [SerializeField] private float barraVidaHealDelay = 0.08f;
    [SerializeField] private float barraVidaHealSpeed = 0.9f;
    [SerializeField] private Color barraVidaColorVidaBaja = new Color(0.42f, 0.02f, 0.02f, 1f);
    [SerializeField] private Color barraVidaSangradoColor = new Color(0.28f, 0.015f, 0.015f, 1f);
    [SerializeField] private float barraVidaRatioInicioRojo = 0.2f;
    [SerializeField] private float barraVidaOscurecerTurnoPasado = 0.72f;
    private float barraVidaLastRatio = -1f;
    private float barraVidaDamageRatio = -1f;
    private float barraVidaHealRatio = -1f;
    private Coroutine barraVidaDamageCoroutine;
    private Coroutine barraVidaHealCoroutine;
    private RectTransform barraVidaFillRect;
    private Slider barraVidaSlider;
    private Image barraVidaFillImage;
    private Image barraVidaSangradoFill;
    private Image barraVidaPreviewDanioFill;
    private Image barraVidaPreviewDanioMinimoFill;
    private Coroutine barraVidaPreviewDanioCoroutine;
    [SerializeField] private Color barraVidaPreviewDanioColor = new Color(1f, 0.42f, 0.08f, 0.82f);
    [SerializeField] private Color barraVidaPreviewDanioMinimoColor = new Color(0.16f, 0.008f, 0.005f, 0.96f);
    [SerializeField] private float barraVidaPreviewDanioVelocidadPulso = 6f;
    private Image indicadorMuerteGarantizada;
    private Coroutine indicadorMuerteGarantizadaCoroutine;
    [SerializeField] private float indicadorMuerteGarantizadaVelocidadPulso = 4.5f;
    private Color barraVidaFillColorBase = Color.white;
    private bool barraVidaFillColorBaseInicializado;
    private TMP_FontAsset fuenteTextoProbabilidad;
    [Header("Rotulo Habilidad IA")]
    [SerializeField] private Vector2 rotuloHabilidadOffset = new Vector2(0f, 2.1f);
    [SerializeField] private Vector2 rotuloHabilidadPadding = new Vector2(0.34f, 0.16f);
    [SerializeField] private float rotuloHabilidadDuracion = 3.0f;
    [SerializeField] private Color rotuloHabilidadFondo = new Color(0.09f, 0.012f, 0.012f, 0.82f);
    [SerializeField] private Color rotuloHabilidadBorde = new Color(0.35f, 0.07f, 0.06f, 0.72f);
    private RectTransform rotuloHabilidadRoot;
    private TextMeshProUGUI txtRotuloHabilidadIA;
    private Image imgRotuloHabilidadIA;
    private Outline outlineRotuloHabilidadIA;
    private CanvasGroup canvasGroupRotuloHabilidadIA;
    private Coroutine rotuloHabilidadCoroutine;
    private Outline outlineTextoProbabilidad;
    private Image fondoTextoProbabilidad;
    private Vector3 escalaBaseTextoProbabilidad = Vector3.one;
    private float fasePulsoTextoProbabilidad;
    private Unidad unidadCacheada;
    private float ultimaArmaduraMostrada = float.NaN;
    private int ultimaVidaMostrada = int.MinValue;
    private int ultimaVidaMaximaMostrada = int.MinValue;
    private int ultimaBarreraMostrada = int.MinValue;
    private float ultimoRatioVidaVisual = -1f;
    private float ultimoMaxHPPerdidoPorSangrado = -1f;
    private float ultimoRatioColorVida = -1f;
    private bool ultimoEstadoTurnoPasado;
    private bool estadoTurnoPasadoInicializado;
    private int ultimaFilaEscala = int.MinValue;
    private const float DuracionMinimaVisibilidadTemporal = 4f;
    [Header("Visibilidad barra de vida")]
    [SerializeField] private float duracionVisibilidadTemporal = DuracionMinimaVisibilidadTemporal;
    [SerializeField] private float duracionMovimientoEstados = 0.12f;
    private readonly List<Graphic> graficosBarraVida = new List<Graphic>();
    private readonly List<bool> estadosBaseGraficosBarraVida = new List<bool>();
    private bool mouseEncima;
    private bool objetivoValido;
    private bool objetivoSeleccionado;
    private bool turnoActivo;
    private bool mostrarTemporalmente;
    private bool? barraVidaVisible;
    private Coroutine visibilidadTemporalCoroutine;
    private RectTransform rectTransformEstados;
    private Vector2 posicionEstadosConBarra;
    private Vector2 posicionEstadosSinBarra;
    private bool posicionesEstadosInicializadas;
    private Coroutine movimientoEstadosCoroutine;
    private readonly HashSet<UIEstadoCuadro> estadosConPuntero = new HashSet<UIEstadoCuadro>();
    private bool posicionEstadosPendiente;
    private bool mostrarBarraEstadosPendiente;
    private bool punteroCercaEstados;
    private Canvas canvasHoverEstados;
    private readonly List<Buff> buffsFirmaBuffer = new List<Buff>();
    private readonly List<Reaccion> reaccionesFirmaBuffer = new List<Reaccion>();
    private readonly List<Marca> marcasFirmaBuffer = new List<Marca>();

    void Awake()
    {
        unidadCacheada = GetComponentInParent<Unidad>();
        if (barraVida != null)
        {
            barraVidaSlider = barraVida.GetComponent<Slider>();
        }
    }

    void Start()
    {
        if(barraVida != null)
        {
            escalaBase = barraVida.localScale;   // guardás la escala original
        }
        PrepararBarraDanio();
        PrepararGraficosBarraVida();
        PrepararPosicionesEstados();
        ActualizarVisibilidadBarraVida();
        fasePulsoTextoProbabilidad = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (unidadCacheada == null)
        {
            unidadCacheada = GetComponentInParent<Unidad>();
        }

        if (unidadCacheada == null) { return; }

        ActualizarTextosSiCambian(unidadCacheada);
        ActualizarBarraVidaSiCambia(unidadCacheada);
        ActualizarEscalaBarraSiCambia(unidadCacheada);
        ActualizarPulsoTextoProbabilidad();
        ActualizarEstadosIconos();
        ActualizarPunteroCercaEstados();
    }

    // Mientras el puntero ande cerca de los iconos de estado (en la posicion con barra o sin barra),
    // el contenedor no se desliza: asi el icono no se corre justo cuando el mouse llega a el.
    private void ActualizarPunteroCercaEstados()
    {
        bool cerca = CalcularPunteroCercaEstados();
        if (cerca == punteroCercaEstados) { return; }

        punteroCercaEstados = cerca;
        if (cerca)
        {
            if (movimientoEstadosCoroutine != null)
            {
                StopCoroutine(movimientoEstadosCoroutine);
                movimientoEstadosCoroutine = null;
                mostrarBarraEstadosPendiente = barraVidaVisible == true;
                posicionEstadosPendiente = true;
            }
            return;
        }

        estadosConPuntero.RemoveWhere(icono => icono == null);
        if (estadosConPuntero.Count == 0 && posicionEstadosPendiente)
        {
            posicionEstadosPendiente = false;
            ActualizarPosicionEstados(mostrarBarraEstadosPendiente, false);
        }
    }

    private bool CalcularPunteroCercaEstados()
    {
        if (!posicionesEstadosInicializadas || rectTransformEstados == null || rectTransformEstados.parent == null)
        {
            return false;
        }

        if (canvasHoverEstados == null)
        {
            canvasHoverEstados = rectTransformEstados.GetComponentInParent<Canvas>();
        }

        Camera camara = UIEstadoCuadro.CamaraHover(canvasHoverEstados);
        bool hayIconos = false;
        Rect zona = default;
        foreach (Transform hijo in rectTransformEstados)
        {
            UIEstadoCuadro icono = hijo.GetComponent<UIEstadoCuadro>();
            if (icono == null || !icono.isActiveAndEnabled) { continue; }
            if (!icono.RectHoverPantalla(camara, out Rect rectIcono, out _)) { continue; }

            zona = hayIconos ? Rect.MinMaxRect(
                Mathf.Min(zona.xMin, rectIcono.xMin), Mathf.Min(zona.yMin, rectIcono.yMin),
                Mathf.Max(zona.xMax, rectIcono.xMax), Mathf.Max(zona.yMax, rectIcono.yMax)) : rectIcono;
            hayIconos = true;
        }

        if (!hayIconos) { return false; }

        Vector2 puntero = Input.mousePosition;
        if (zona.Contains(puntero)) { return true; }

        // La misma zona trasladada a las dos posiciones posibles del contenedor.
        Vector2 actual = rectTransformEstados.anchoredPosition;
        Vector3 origenMundo = rectTransformEstados.position;
        Vector2 origenPantalla = RectTransformUtility.WorldToScreenPoint(camara, origenMundo);
        return ContieneDesplazada(zona, puntero, camara, origenMundo, origenPantalla, posicionEstadosConBarra - actual)
            || ContieneDesplazada(zona, puntero, camara, origenMundo, origenPantalla, posicionEstadosSinBarra - actual);
    }

    private bool ContieneDesplazada(Rect zona, Vector2 puntero, Camera camara, Vector3 origenMundo, Vector2 origenPantalla, Vector2 desplazamientoLocal)
    {
        if (desplazamientoLocal.sqrMagnitude < 0.0001f) { return false; }

        Vector3 desplazamientoMundo = rectTransformEstados.parent.TransformVector(desplazamientoLocal);
        Vector2 destinoPantalla = RectTransformUtility.WorldToScreenPoint(camara, origenMundo + desplazamientoMundo);
        Rect desplazada = zona;
        desplazada.position += destinoPantalla - origenPantalla;
        return desplazada.Contains(puntero);
    }

    private void ActualizarTextosSiCambian(Unidad unidad)
    {
        float armaduraActual = unidad.ObtenerArmaduraActual();
        if (txtArmadura != null
            && (float.IsNaN(ultimaArmaduraMostrada) || !Mathf.Approximately(ultimaArmaduraMostrada, armaduraActual)))
        {
            ultimaArmaduraMostrada = armaduraActual;
            txtArmadura.text = armaduraActual.ToString();
        }

        int vidaActual = (int)unidad.HP_actual;
        int vidaMaxima = (int)unidad.mod_maxHP;
        int barreraActual = unidad.barreraDeDanio > 0f ? Mathf.RoundToInt(unidad.barreraDeDanio) : 0;
        if (txtVida != null
            && (vidaActual != ultimaVidaMostrada
                || vidaMaxima != ultimaVidaMaximaMostrada
                || barreraActual != ultimaBarreraMostrada))
        {
            ultimaVidaMostrada = vidaActual;
            ultimaVidaMaximaMostrada = vidaMaxima;
            ultimaBarreraMostrada = barreraActual;

            string textoVida = vidaActual + "/" + vidaMaxima;
            if (barreraActual > 0)
            {
                textoVida += $" <size=90%><color=#4FC3F7>+({barreraActual})</color></size>";
            }

            txtVida.text = textoVida;
        }
    }

    private void ActualizarBarraVidaSiCambia(Unidad unidad)
    {
        if (barraVida == null) { return; }

        if (barraVidaSlider == null)
        {
            barraVidaSlider = barraVida.GetComponent<Slider>();
        }

        float maxHPVisual = Mathf.Max(0f, unidad.mod_maxHP) + Mathf.Max(0f, unidad.maxHPPerdidoPorSangrado);
        float ratioVida = maxHPVisual > 0f ? Mathf.Clamp01(unidad.HP_actual / maxHPVisual) : 0f;
        float ratioMaxActual = maxHPVisual > 0f ? Mathf.Clamp01(unidad.mod_maxHP / maxHPVisual) : 0f;
        bool cambioRatio = ultimoRatioVidaVisual < 0f
            || !Mathf.Approximately(ultimoRatioVidaVisual, ratioVida)
            || !Mathf.Approximately(ultimoMaxHPPerdidoPorSangrado, unidad.maxHPPerdidoPorSangrado);
        if (cambioRatio)
        {
            if (barraVidaSlider != null)
            {
                barraVidaSlider.value = ratioVida * 100f;
            }

            SetBarraSangradoRatio(ratioMaxActual);
            ActualizarBarraDanio(unidad);
            ultimoRatioVidaVisual = ratioVida;
            ultimoMaxHPPerdidoPorSangrado = unidad.maxHPPerdidoPorSangrado;
            ActualizarVisibilidadBarraVida();
        }

        BattleManager battleManager = BattleManager.Instance;
        int posicionUnidad = battleManager != null && battleManager.lUnidadesTotal != null
            ? battleManager.lUnidadesTotal.IndexOf(unidad)
            : -1;
        bool turnoPasado = battleManager != null
            && posicionUnidad >= 0
            && battleManager.indexTurno > posicionUnidad + 1;

        Image barraFillImage = ObtenerImagenFillBarraVida();
        if (barraFillImage == null
            || (!cambioRatio
                && estadoTurnoPasadoInicializado
                && turnoPasado == ultimoEstadoTurnoPasado
                && Mathf.Approximately(ultimoRatioColorVida, ratioVida)))
        {
            return;
        }

        if (!barraVidaFillColorBaseInicializado)
        {
            barraVidaFillColorBase = barraFillImage.color;
            barraVidaFillColorBaseInicializado = true;
        }

        float tVidaBaja = barraVidaRatioInicioRojo > 0f ? Mathf.Clamp01(ratioVida / barraVidaRatioInicioRojo) : 1f;
        Color colorFill = Color.Lerp(barraVidaColorVidaBaja, barraVidaFillColorBase, tVidaBaja);
        if (turnoPasado)
        {
            colorFill.r *= barraVidaOscurecerTurnoPasado;
            colorFill.g *= barraVidaOscurecerTurnoPasado;
            colorFill.b *= barraVidaOscurecerTurnoPasado;
        }

        colorFill.a = 1f;
        barraFillImage.color = colorFill;
        ultimoRatioColorVida = ratioVida;
        ultimoEstadoTurnoPasado = turnoPasado;
        estadoTurnoPasadoInicializado = true;
    }

    private void ActualizarEscalaBarraSiCambia(Unidad unidad)
    {
        int filaActual = unidad.CasillaPosicion != null ? unidad.CasillaPosicion.posY : int.MinValue;
        if (filaActual == ultimaFilaEscala)
        {
            return;
        }

        ultimaFilaEscala = filaActual;
        ActualizarEscalaBarra(unidad);
    }

    void PrepararBarraDanio()
    {
        if (barraVida == null) { return; }
        if (barraVidaSlider == null)
        {
            barraVidaSlider = barraVida.GetComponent<Slider>();
        }
        if (barraVidaSlider == null || barraVidaSlider.fillRect == null) { return; }

        barraVidaFillRect = barraVidaSlider.fillRect;

        RectTransform parent = barraVidaFillRect.parent as RectTransform;
        if (parent == null) { return; }

        Image fillImg = barraVidaFillRect.GetComponent<Image>();
        if (fillImg != null && !barraVidaFillColorBaseInicializado)
        {
            barraVidaFillImage = fillImg;
            barraVidaFillColorBase = fillImg.color;
            barraVidaFillColorBaseInicializado = true;
        }

        if (barraVidaDamageFill == null)
        {
            GameObject go = new GameObject("DamageFill", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = barraVidaFillRect.anchorMin;
            rt.anchorMax = barraVidaFillRect.anchorMax;
            rt.pivot = barraVidaFillRect.pivot;
            rt.offsetMin = barraVidaFillRect.offsetMin;
            rt.offsetMax = barraVidaFillRect.offsetMax;
            rt.localScale = Vector3.one;

            Image img = go.GetComponent<Image>();
            if (fillImg != null)
            {
                img.sprite = fillImg.sprite;
                img.type = fillImg.type;
                img.fillMethod = fillImg.fillMethod;
                img.fillOrigin = fillImg.fillOrigin;
                img.fillClockwise = fillImg.fillClockwise;
                img.preserveAspect = fillImg.preserveAspect;
                img.material = fillImg.material;
            }
            img.color = barraVidaDamageColor;
            img.raycastTarget = false;

            int fillIndex = barraVidaFillRect.GetSiblingIndex();
            rt.SetSiblingIndex(fillIndex);

            barraVidaDamageFill = img;
        }

        if (barraVidaSangradoFill == null)
        {
            GameObject go = new GameObject("SangradoMaxFill", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = barraVidaFillRect.anchorMin;
            rt.anchorMax = barraVidaFillRect.anchorMax;
            rt.pivot = barraVidaFillRect.pivot;
            rt.offsetMin = barraVidaFillRect.offsetMin;
            rt.offsetMax = barraVidaFillRect.offsetMax;
            rt.localScale = Vector3.one;

            Image img = go.GetComponent<Image>();
            if (fillImg != null)
            {
                img.sprite = fillImg.sprite;
                img.type = fillImg.type;
                img.fillMethod = fillImg.fillMethod;
                img.fillOrigin = fillImg.fillOrigin;
                img.fillClockwise = fillImg.fillClockwise;
                img.preserveAspect = fillImg.preserveAspect;
                img.material = fillImg.material;
            }
            img.color = barraVidaSangradoColor;
            img.raycastTarget = false;
            rt.SetSiblingIndex(barraVidaFillRect.GetSiblingIndex());
            barraVidaSangradoFill = img;
            barraVidaSangradoFill.gameObject.SetActive(false);
        }

        if (barraVidaHealFill != null)
        {
            barraVidaHealFill.color = new Color(barraVidaHealColor.r, barraVidaHealColor.g, barraVidaHealColor.b, 0f);
            barraVidaHealFill.gameObject.SetActive(false);
        }
    }

    Image ObtenerImagenFillBarraVida()
    {
        if (barraVidaFillImage != null) { return barraVidaFillImage; }

        if (barraVidaSlider == null && barraVida != null)
        {
            barraVidaSlider = barraVida.GetComponent<Slider>();
        }

        if (barraVidaSlider != null && barraVidaSlider.fillRect != null)
        {
            barraVidaFillImage = barraVidaSlider.fillRect.GetComponent<Image>();
        }

        if (barraVidaFillImage == null && barraVida != null)
        {
            Transform barraTransform = barraVida.gameObject.transform;
            if (barraTransform.childCount > 2 && barraTransform.GetChild(2).childCount > 0)
            {
                barraVidaFillImage = barraTransform.GetChild(2).GetChild(0).GetComponentInChildren<Image>();
            }
        }

        return barraVidaFillImage;
    }

    void ActualizarBarraDanio(Unidad unidad)
    {
        if (unidad == null || barraVida == null) { return; }
        if (barraVidaDamageFill == null || barraVidaFillRect == null)
        {
            PrepararBarraDanio();
            if (barraVidaDamageFill == null || barraVidaFillRect == null) { return; }
        }

        float maxHPVisual = Mathf.Max(0f, unidad.mod_maxHP) + Mathf.Max(0f, unidad.maxHPPerdidoPorSangrado);
        if (maxHPVisual <= 0f) { return; }
        float ratio = Mathf.Clamp01(unidad.HP_actual / maxHPVisual);

        if (barraVidaLastRatio < 0f)
        {
            barraVidaLastRatio = ratio;
            barraVidaDamageRatio = ratio;
            SetBarraDanioRatio(ratio);
            return;
        }

        if (ratio < barraVidaLastRatio - 0.0001f)
        {
            barraVidaDamageRatio = Mathf.Max(barraVidaDamageRatio, barraVidaLastRatio);
            if (barraVidaDamageCoroutine != null) { StopCoroutine(barraVidaDamageCoroutine); }
            barraVidaDamageCoroutine = StartCoroutine(AnimarBarraDanio(ratio));

        }
        else if (ratio > barraVidaLastRatio + 0.0001f)
        {
            if (barraVidaDamageCoroutine != null) { StopCoroutine(barraVidaDamageCoroutine); barraVidaDamageCoroutine = null; }
            barraVidaDamageRatio = ratio;
            SetBarraDanioRatio(ratio);
        }

        barraVidaLastRatio = ratio;
    }

    IEnumerator AnimarBarraDanio(float targetRatio)
    {
        if (barraVidaDamageFill == null) { yield break; }
        float startRatio = barraVidaDamageRatio;
        if (targetRatio >= startRatio)
        {
            barraVidaDamageRatio = targetRatio;
            SetBarraDanioRatio(targetRatio);
            yield break;
        }

        if (barraVidaDamageDelay > 0f) { yield return new WaitForSeconds(barraVidaDamageDelay); }

        while (barraVidaDamageRatio > targetRatio + 0.0001f)
        {
            barraVidaDamageRatio = Mathf.MoveTowards(barraVidaDamageRatio, targetRatio, barraVidaDamageSpeed * Time.deltaTime);
            SetBarraDanioRatio(barraVidaDamageRatio);
            yield return null;
        }

        barraVidaDamageRatio = targetRatio;
        SetBarraDanioRatio(targetRatio);
    }

    IEnumerator AnimarBarraCuracion(float targetRatio)
    {
        if (barraVidaHealFill == null) { yield break; }
        float startRatio = barraVidaHealRatio;
        if (targetRatio <= startRatio)
        {
            barraVidaHealRatio = targetRatio;
            SetBarraCuracionRatio(targetRatio);
            yield break;
        }

        if (barraVidaHealDelay > 0f) { yield return new WaitForSeconds(barraVidaHealDelay); }

        while (barraVidaHealRatio < targetRatio - 0.0001f)
        {
            barraVidaHealRatio = Mathf.MoveTowards(barraVidaHealRatio, targetRatio, barraVidaHealSpeed * Time.deltaTime);
            SetBarraCuracionRatio(barraVidaHealRatio);
            yield return null;
        }

        barraVidaHealRatio = targetRatio;
        SetBarraCuracionRatio(targetRatio);
        if (barraVidaHealFill != null)
        {
            barraVidaHealFill.color = new Color(barraVidaHealColor.r, barraVidaHealColor.g, barraVidaHealColor.b, 0f);
        }
    }

    void SetBarraDanioRatio(float ratio)
    {
        if (barraVidaDamageFill == null || barraVidaFillRect == null) { return; }
        RectTransform rt = barraVidaDamageFill.rectTransform;
        Vector2 anchorMin = rt.anchorMin;
        Vector2 anchorMax = rt.anchorMax;
        anchorMin.x = barraVidaFillRect.anchorMin.x;
        anchorMax.x = Mathf.Clamp01(ratio);
        anchorMin.y = barraVidaFillRect.anchorMin.y;
        anchorMax.y = barraVidaFillRect.anchorMax.y;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = barraVidaFillRect.offsetMin;
        rt.offsetMax = barraVidaFillRect.offsetMax;
    }

    void SetBarraCuracionRatio(float ratio)
    {
        if (barraVidaHealFill == null || barraVidaFillRect == null) { return; }
        RectTransform rt = barraVidaHealFill.rectTransform;
        Vector2 anchorMin = rt.anchorMin;
        Vector2 anchorMax = rt.anchorMax;
        anchorMin.x = barraVidaFillRect.anchorMin.x;
        anchorMax.x = Mathf.Clamp01(ratio);
        anchorMin.y = barraVidaFillRect.anchorMin.y;
        anchorMax.y = barraVidaFillRect.anchorMax.y;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = barraVidaFillRect.offsetMin;
        rt.offsetMax = barraVidaFillRect.offsetMax;
    }

    void SetBarraSangradoRatio(float ratioMaxActual)
    {
        if (barraVidaSangradoFill == null || barraVidaFillRect == null)
        {
            PrepararBarraDanio();
            if (barraVidaSangradoFill == null || barraVidaFillRect == null) { return; }
        }

        bool mostrar = ratioMaxActual < 0.9999f;
        barraVidaSangradoFill.gameObject.SetActive(mostrar);
        if (!mostrar) { return; }

        RectTransform rt = barraVidaSangradoFill.rectTransform;
        Vector2 anchorMin = rt.anchorMin;
        Vector2 anchorMax = rt.anchorMax;
        anchorMin.x = Mathf.Clamp01(ratioMaxActual);
        anchorMax.x = 1f;
        anchorMin.y = barraVidaFillRect.anchorMin.y;
        anchorMax.y = barraVidaFillRect.anchorMax.y;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = barraVidaFillRect.offsetMin;
        rt.offsetMax = barraVidaFillRect.offsetMax;
    }

    private void PrepararGraficosBarraVida()
    {
        graficosBarraVida.Clear();
        estadosBaseGraficosBarraVida.Clear();
        if (barraVida == null) { return; }

        Transform estados = contenedorCasillasEstados != null ? contenedorCasillasEstados.transform : null;
        Graphic[] graficos = barraVida.GetComponentsInChildren<Graphic>(true);
        foreach (Graphic grafico in graficos)
        {
            if (grafico == null || (estados != null && grafico.transform.IsChildOf(estados)))
            {
                continue;
            }

            graficosBarraVida.Add(grafico);
            estadosBaseGraficosBarraVida.Add(grafico.enabled);
        }
    }

    private void PrepararPosicionesEstados()
    {
        if (posicionesEstadosInicializadas || contenedorCasillasEstados == null || barraVida == null)
        {
            return;
        }

        rectTransformEstados = contenedorCasillasEstados.GetComponent<RectTransform>();
        if (rectTransformEstados == null || rectTransformEstados.parent == null) { return; }

        posicionEstadosConBarra = rectTransformEstados.anchoredPosition;
        Vector3 posicionBarraEnPadre = rectTransformEstados.parent.InverseTransformPoint(barraVida.position);
        float desplazamientoY = posicionBarraEnPadre.y - rectTransformEstados.localPosition.y;
        posicionEstadosSinBarra = posicionEstadosConBarra + Vector2.up * desplazamientoY;
        posicionesEstadosInicializadas = true;
    }

    private void ActualizarPosicionEstados(bool mostrarBarra, bool inmediato)
    {
        PrepararPosicionesEstados();
        if (!posicionesEstadosInicializadas || rectTransformEstados == null) { return; }

        Vector2 posicionObjetivo = mostrarBarra ? posicionEstadosConBarra : posicionEstadosSinBarra;
        estadosConPuntero.RemoveWhere(estado => estado == null);
        if (!inmediato && (estadosConPuntero.Count > 0 || punteroCercaEstados))
        {
            mostrarBarraEstadosPendiente = mostrarBarra;
            posicionEstadosPendiente = true;
            return;
        }

        if (movimientoEstadosCoroutine != null)
        {
            StopCoroutine(movimientoEstadosCoroutine);
            movimientoEstadosCoroutine = null;
        }

        if (inmediato || duracionMovimientoEstados <= 0f || !isActiveAndEnabled)
        {
            rectTransformEstados.anchoredPosition = posicionObjetivo;
            return;
        }

        movimientoEstadosCoroutine = StartCoroutine(MoverEstados(posicionObjetivo));
    }

    public void EstablecerPunteroSobreEstado(UIEstadoCuadro estado, bool encima)
    {
        if (estado == null) { return; }

        if (encima)
        {
            estadosConPuntero.Add(estado);
            if (movimientoEstadosCoroutine != null)
            {
                StopCoroutine(movimientoEstadosCoroutine);
                movimientoEstadosCoroutine = null;
                mostrarBarraEstadosPendiente = barraVidaVisible == true;
                posicionEstadosPendiente = true;
            }
            return;
        }

        estadosConPuntero.Remove(estado);
        estadosConPuntero.RemoveWhere(icono => icono == null);
        if (estadosConPuntero.Count == 0 && !punteroCercaEstados && posicionEstadosPendiente)
        {
            posicionEstadosPendiente = false;
            ActualizarPosicionEstados(mostrarBarraEstadosPendiente, false);
        }
    }

    private IEnumerator MoverEstados(Vector2 posicionObjetivo)
    {
        Vector2 posicionInicial = rectTransformEstados.anchoredPosition;
        float tiempo = 0f;
        while (tiempo < duracionMovimientoEstados)
        {
            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / duracionMovimientoEstados);
            t = t * t * (3f - 2f * t);
            rectTransformEstados.anchoredPosition = Vector2.LerpUnclamped(posicionInicial, posicionObjetivo, t);
            yield return null;
        }

        rectTransformEstados.anchoredPosition = posicionObjetivo;
        movimientoEstadosCoroutine = null;
    }

    public void EstablecerMouseEncima(bool valor)
    {
        if (mouseEncima == valor) { return; }
        mouseEncima = valor;
        ActualizarVisibilidadBarraVida();
    }

    public void EstablecerObjetivoValido(bool valor)
    {
        if (objetivoValido == valor) { return; }
        objetivoValido = valor;
        ActualizarVisibilidadBarraVida();
    }

    public void EstablecerObjetivoSeleccionado(bool valor)
    {
        if (objetivoSeleccionado == valor) { return; }
        objetivoSeleccionado = valor;
        ActualizarVisibilidadBarraVida();
    }

    public void EstablecerTurnoActivo(bool valor)
    {
        if (turnoActivo == valor) { return; }
        turnoActivo = valor;
        ActualizarVisibilidadBarraVida();
    }

    public void MostrarBarraVidaTemporalmente()
    {
        if (visibilidadTemporalCoroutine != null)
        {
            StopCoroutine(visibilidadTemporalCoroutine);
        }

        mostrarTemporalmente = true;
        ActualizarVisibilidadBarraVida();
        visibilidadTemporalCoroutine = StartCoroutine(OcultarBarraVidaTrasDelay());
    }

    private IEnumerator OcultarBarraVidaTrasDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(DuracionMinimaVisibilidadTemporal, duracionVisibilidadTemporal));
        mostrarTemporalmente = false;
        visibilidadTemporalCoroutine = null;
        ActualizarVisibilidadBarraVida();
    }

    public void ActualizarVisibilidadBarraVida()
    {
        if (unidadCacheada == null)
        {
            unidadCacheada = GetComponentInParent<Unidad>();
        }

        if (unidadCacheada == null || barraVida == null) { return; }

        bool vidaBaja = unidadCacheada.mod_maxHP > 0f
            && unidadCacheada.HP_actual < unidadCacheada.mod_maxHP * 0.5f;
        bool siempreVisible = unidadCacheada.TieneTag("Jefe");
        bool mostrar = turnoActivo
            || mouseEncima
            || objetivoValido
            || objetivoSeleccionado
            || mostrarTemporalmente
            || vidaBaja
            || siempreVisible;

        if (barraVidaVisible == mostrar) { return; }
        bool primeraEvaluacion = !barraVidaVisible.HasValue;
        barraVidaVisible = mostrar;
        ActualizarPosicionEstados(mostrar, primeraEvaluacion);

        for (int i = 0; i < graficosBarraVida.Count; i++)
        {
            Graphic grafico = graficosBarraVida[i];
            if (grafico != null)
            {
                grafico.enabled = mostrar && estadosBaseGraficosBarraVida[i];
            }
        }
    }

    public void MostrarPreviewDanio(int danioMinimo, int danioMaximo)
    {
        if (unidadCacheada == null) { unidadCacheada = GetComponentInParent<Unidad>(); }
        if (unidadCacheada == null || danioMaximo <= 0) { LimpiarPreviewDanio(); return; }
        if (barraVidaFillRect == null) { PrepararBarraDanio(); }
        if (barraVidaFillRect == null) { return; }

        if (barraVidaPreviewDanioFill == null)
        {
            GameObject go = new GameObject("PreviewDamageFill", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(barraVidaFillRect.parent, false);
            rt.pivot = barraVidaFillRect.pivot;
            rt.localScale = Vector3.one;

            Image fillBase = ObtenerImagenFillBarraVida();
            Image img = go.GetComponent<Image>();
            if (fillBase != null)
            {
                img.sprite = fillBase.sprite;
                img.type = fillBase.type;
                img.fillMethod = fillBase.fillMethod;
                img.fillOrigin = fillBase.fillOrigin;
                img.fillClockwise = fillBase.fillClockwise;
                img.preserveAspect = fillBase.preserveAspect;
                img.material = fillBase.material;
            }
            img.raycastTarget = false;
            barraVidaPreviewDanioFill = img;
            rt.SetSiblingIndex(barraVidaFillRect.GetSiblingIndex() + 1);
        }

        if (barraVidaPreviewDanioMinimoFill == null)
        {
            GameObject go = new GameObject("PreviewMinimumDamageFill", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(barraVidaFillRect.parent, false);
            rt.pivot = barraVidaFillRect.pivot;
            rt.localScale = Vector3.one;

            Image fillBase = ObtenerImagenFillBarraVida();
            Image img = go.GetComponent<Image>();
            if (fillBase != null)
            {
                img.sprite = fillBase.sprite;
                img.type = fillBase.type;
                img.fillMethod = fillBase.fillMethod;
                img.fillOrigin = fillBase.fillOrigin;
                img.fillClockwise = fillBase.fillClockwise;
                img.preserveAspect = fillBase.preserveAspect;
                img.material = fillBase.material;
            }
            img.color = barraVidaPreviewDanioMinimoColor;
            img.raycastTarget = false;
            barraVidaPreviewDanioMinimoFill = img;
            rt.SetSiblingIndex(barraVidaFillRect.GetSiblingIndex() + 2);
        }

        float maxHPVisual = Mathf.Max(0f, unidadCacheada.mod_maxHP) + Mathf.Max(0f, unidadCacheada.maxHPPerdidoPorSangrado);
        if (maxHPVisual <= 0f) { LimpiarPreviewDanio(); return; }
        float ratioActual = Mathf.Clamp01(unidadCacheada.HP_actual / maxHPVisual);
        float ratioTrasMinimo = Mathf.Clamp01((unidadCacheada.HP_actual - danioMinimo) / maxHPVisual);
        float ratioTrasMaximo = Mathf.Clamp01((unidadCacheada.HP_actual - danioMaximo) / maxHPVisual);
        RectTransform previewRect = barraVidaPreviewDanioFill.rectTransform;
        previewRect.anchorMin = new Vector2(ratioTrasMaximo, barraVidaFillRect.anchorMin.y);
        previewRect.anchorMax = new Vector2(ratioTrasMinimo, barraVidaFillRect.anchorMax.y);
        previewRect.offsetMin = barraVidaFillRect.offsetMin;
        previewRect.offsetMax = barraVidaFillRect.offsetMax;
        barraVidaPreviewDanioFill.gameObject.SetActive(ratioTrasMinimo > ratioTrasMaximo + 0.0001f);

        RectTransform minimoRect = barraVidaPreviewDanioMinimoFill.rectTransform;
        minimoRect.anchorMin = new Vector2(ratioTrasMinimo, barraVidaFillRect.anchorMin.y);
        minimoRect.anchorMax = new Vector2(ratioActual, barraVidaFillRect.anchorMax.y);
        minimoRect.offsetMin = barraVidaFillRect.offsetMin;
        minimoRect.offsetMax = barraVidaFillRect.offsetMax;
        barraVidaPreviewDanioMinimoFill.color = barraVidaPreviewDanioMinimoColor;
        barraVidaPreviewDanioMinimoFill.gameObject.SetActive(ratioActual > ratioTrasMinimo + 0.0001f);

        ActualizarIndicadorMuerteGarantizada(unidadCacheada.HP_actual - danioMinimo < 1f);

        if (barraVidaPreviewDanioCoroutine != null) { StopCoroutine(barraVidaPreviewDanioCoroutine); }
        if (barraVidaPreviewDanioFill.gameObject.activeSelf)
        {
            barraVidaPreviewDanioCoroutine = StartCoroutine(PulsarPreviewDanio());
        }
    }

    public void LimpiarPreviewDanio()
    {
        if (barraVidaPreviewDanioCoroutine != null)
        {
            StopCoroutine(barraVidaPreviewDanioCoroutine);
            barraVidaPreviewDanioCoroutine = null;
        }
        if (barraVidaPreviewDanioFill != null)
        {
            barraVidaPreviewDanioFill.gameObject.SetActive(false);
        }
        if (barraVidaPreviewDanioMinimoFill != null)
        {
            barraVidaPreviewDanioMinimoFill.gameObject.SetActive(false);
        }
        OcultarIndicadorMuerteGarantizada();
    }

    private IEnumerator PulsarPreviewDanio()
    {
        while (barraVidaPreviewDanioFill != null && barraVidaPreviewDanioFill.gameObject.activeSelf)
        {
            float pulso = Mathf.Sin(Time.unscaledTime * barraVidaPreviewDanioVelocidadPulso) * 0.5f + 0.5f;
            Color color = barraVidaPreviewDanioColor;
            color.a *= Mathf.Lerp(0.28f, 1f, pulso);
            barraVidaPreviewDanioFill.color = color;
            yield return null;
        }
        barraVidaPreviewDanioCoroutine = null;
    }

    private void ActualizarIndicadorMuerteGarantizada(bool mostrar)
    {
        if (!mostrar)
        {
            OcultarIndicadorMuerteGarantizada();
            return;
        }

        if (indicadorMuerteGarantizada == null)
        {
            Sprite calavera = Resources.Load<Sprite>("Imagenes/Calavera");
            if (calavera == null || barraVida == null) { return; }

            GameObject go = new GameObject("GuaranteedKillIndicator", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(barraVida, false);
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            float lado = Mathf.Max(2.4f, barraVida.rect.height * 0.46f);
            rt.sizeDelta = new Vector2(lado, lado);
            rt.anchoredPosition = new Vector2(Mathf.Max(7f, lado * 0.8f), 0f);

            indicadorMuerteGarantizada = go.GetComponent<Image>();
            indicadorMuerteGarantizada.sprite = calavera;
            indicadorMuerteGarantizada.preserveAspect = true;
            indicadorMuerteGarantizada.raycastTarget = false;
            indicadorMuerteGarantizada.SetNativeSize();
            rt.sizeDelta = new Vector2(lado, lado);
            rt.SetAsLastSibling();
        }

        RectTransform indicadorRect = indicadorMuerteGarantizada.rectTransform;
        Vector3 escalaBarra = barraVida.lossyScale;
        float compensacionHorizontal = Mathf.Abs(escalaBarra.x) > 0.0001f
            ? Mathf.Abs(escalaBarra.y / escalaBarra.x)
            : 1f;
        indicadorRect.localScale = new Vector3(compensacionHorizontal, 1f, 1f);

        indicadorMuerteGarantizada.gameObject.SetActive(true);
        if (indicadorMuerteGarantizadaCoroutine != null)
        {
            StopCoroutine(indicadorMuerteGarantizadaCoroutine);
        }
        indicadorMuerteGarantizadaCoroutine = StartCoroutine(PulsarIndicadorMuerteGarantizada());
    }

    private void OcultarIndicadorMuerteGarantizada()
    {
        if (indicadorMuerteGarantizadaCoroutine != null)
        {
            StopCoroutine(indicadorMuerteGarantizadaCoroutine);
            indicadorMuerteGarantizadaCoroutine = null;
        }
        if (indicadorMuerteGarantizada != null)
        {
            indicadorMuerteGarantizada.gameObject.SetActive(false);
        }
    }

    private IEnumerator PulsarIndicadorMuerteGarantizada()
    {
        Color colorClaro = new Color(0.82f, 0.82f, 0.82f, 1f);
        Color colorOscuro = new Color(0.015f, 0.015f, 0.015f, 0.96f);
        while (indicadorMuerteGarantizada != null && indicadorMuerteGarantizada.gameObject.activeSelf)
        {
            float pulso = Mathf.Sin(Time.unscaledTime * indicadorMuerteGarantizadaVelocidadPulso) * 0.5f + 0.5f;
            indicadorMuerteGarantizada.color = Color.Lerp(colorClaro, colorOscuro, pulso);
            yield return null;
        }
        indicadorMuerteGarantizadaCoroutine = null;
    }


    [SerializeField] private GameObject casillaEstadoPrefab;
    [SerializeField] private GameObject contenedorCasillasEstados;
    private int firmaEstadosUI = int.MinValue;

    void OnEnable()
    {
        barraVidaVisible = null;
        movimientoEstadosCoroutine = null;
        firmaEstadosUI = int.MinValue;
        ultimaArmaduraMostrada = float.NaN;
        ultimaVidaMostrada = int.MinValue;
        ultimaVidaMaximaMostrada = int.MinValue;
        ultimaBarreraMostrada = int.MinValue;
        ultimoRatioVidaVisual = -1f;
        ultimoMaxHPPerdidoPorSangrado = -1f;
        ultimoRatioColorVida = -1f;
        estadoTurnoPasadoInicializado = false;
        ultimaFilaEscala = int.MinValue;
    }

    void ActualizarEscalaBarra(Unidad unidad)
    {
        Casilla casilla = unidad.CasillaPosicion;
        if (casilla == null) return;

        // filas X = 1..5
        float minScale = 1.4f;   // 100%
        float maxScale = 2.0f;   // 120%
        float t = Mathf.InverseLerp(1f, 5f, Mathf.Clamp(casilla.posY, 1f, 5f));
        float factor = Mathf.Lerp(minScale, maxScale, t);

        if (barraVida == null) return;
        // Escala uniforme: mismo factor en X e Y (Z queda en 1)
        barraVida.localScale = new Vector3(
        escalaBase.x * factor,
        escalaBase.y * factor,
        1f
    );
    }


    void ActualizarEstadosIconos()
    {
        if (contenedorCasillasEstados == null) return;
        Unidad scUnidadMostrada = unidadCacheada;
        if (scUnidadMostrada == null) return;

        int firmaActual = CalcularFirmaEstadosUI(scUnidadMostrada);
        if (firmaActual == firmaEstadosUI) { return; }
        firmaEstadosUI = firmaActual;

        if (TooltipBatalla.Instance != null)
        {
            TooltipBatalla.Instance.HideTooltipSinAnim();
        }

        // Limpiar los iconos previos antes de agregar los nuevos
        foreach (Transform child in contenedorCasillasEstados.transform)
        {
            Destroy(child.gameObject);
        }

        // Mostrar Buffs
        List<BuffUIHelper.BuffStack> buffStacks = BuffUIHelper.GetVisibleBuffStacks(scUnidadMostrada, true);
        foreach (BuffUIHelper.BuffStack stack in buffStacks)
        {
            if (!stack.AggregatedBuff.esRemovible) { continue; }

            GameObject buffCuadro = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
            buffCuadro.GetComponent<UIEstadoCuadro>().RepresentarBuff(stack.AggregatedBuff, true, stack.StackCount, stack.SourceBuff);
        }

        // Mostrar Reacciones
        foreach (Reaccion buff in reaccionesFirmaBuffer)
        {
            GameObject buffCuadro = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
            buffCuadro.GetComponent<UIEstadoCuadro>().RepresentarReaccion(buff, true);
        }

        // Mostrar Marcas
        foreach (Marca buff in marcasFirmaBuffer)
        {
            GameObject buffCuadro = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
            buffCuadro.GetComponent<UIEstadoCuadro>().RepresentarMarca(buff, true);
        }

        MostrarEstados(scUnidadMostrada);
    }

    private static int MezclarHash(int actual, int valor)
    {
        unchecked { return (actual * 31) + valor; }
    }

    private static int HashTexto(string texto)
    {
        return string.IsNullOrEmpty(texto) ? 0 : texto.GetHashCode();
    }

    private int CalcularFirmaEstadosUI(Unidad unidad)
    {
        unchecked
        {
            int h = 17;
            h = MezclarHash(h, unidad.GetInstanceID());

            // Estados mostrados como iconos en barra de vida
            h = MezclarHash(h, unidad.estado_ardiendo);
            h = MezclarHash(h, unidad.estado_aturdido);
            h = MezclarHash(h, unidad.estado_acido);
            h = MezclarHash(h, unidad.estado_congelado);
            h = MezclarHash(h, unidad.estado_ResistenciasReducidas);
            h = MezclarHash(h, unidad.estado_sangrado);
            h = MezclarHash(h, unidad.estado_veneno);
            h = MezclarHash(h, unidad.estado_regeneravida);
            h = MezclarHash(h, unidad.estado_regeneraarmadura);
            h = MezclarHash(h, unidad.estado_evasion);
            h = MezclarHash(h, unidad.bonusdam_acido);
            h = MezclarHash(h, unidad.bonusdam_arcano);
            h = MezclarHash(h, unidad.bonusdam_fuego);
            h = MezclarHash(h, unidad.bonusdam_hielo);
            h = MezclarHash(h, unidad.bonusdam_necro);
            h = MezclarHash(h, unidad.bonusdam_rayo);
            h = MezclarHash(h, unidad.bonusdam_divino);
            h = MezclarHash(h, (int)unidad.tejidoCuracMagica);
            if (unidad is ClasePurificadora purificadora)
            {
                h = MezclarHash(h, purificadora.ObtenerFervor());
            }
            if (unidad is ClaseCanalizador canalizador)
            {
                h = MezclarHash(h, canalizador.ObtenerEnergia());
            }
            if (unidad is ClaseExplorador explorador)
            {
                h = MezclarHash(h, explorador.ObtenerCantidadFlechas());
            }
            h = MezclarHash(h, unidad.ObtenerEstaEscondido());
            h = MezclarHash(h, unidad.estado_Corrupto ? 1 : 0);
            h = MezclarHash(h, unidad.estado_Volando ? 1 : 0);
            h = MezclarHash(h, unidad.estado_Condenado);
            h = MezclarHash(h, unidad.estado_CondenadoTurnosSeguidos);
            h = MezclarHash(h, unidad.estado_Escudado);
            h = MezclarHash(h, unidad.estado_MovimientoAbaratado);

            // Buffs visibles en barra (mismo filtro de render)
            int firmaBuffs = BuffUIHelper.CalculateVisibleBuffSignature(
                unidad,
                true,
                true,
                buffsFirmaBuffer);
            h = MezclarHash(h, firmaBuffs);
            h = MezclarHash(h, TieneBuffActivo(Unidad.BuffNombreProvocado) ? 1 : 0);

            // Reacciones mostradas
            reaccionesFirmaBuffer.Clear();
            unidad.GetComponents(reaccionesFirmaBuffer);
            h = MezclarHash(h, reaccionesFirmaBuffer.Count);
            for (int i = 0; i < reaccionesFirmaBuffer.Count; i++)
            {
                Reaccion r = reaccionesFirmaBuffer[i];
                if (r == null) { continue; }
                h = MezclarHash(h, r.GetInstanceID());
                h = MezclarHash(h, r.usos);
                h = MezclarHash(h, HashTexto(r.descripcion));
            }

            // Marcas mostradas
            marcasFirmaBuffer.Clear();
            unidad.GetComponents(marcasFirmaBuffer);
            h = MezclarHash(h, marcasFirmaBuffer.Count);
            for (int i = 0; i < marcasFirmaBuffer.Count; i++)
            {
                Marca m = marcasFirmaBuffer[i];
                if (m == null) { continue; }
                h = MezclarHash(h, m.GetInstanceID());
                h = MezclarHash(h, m.duracion);
                h = MezclarHash(h, HashTexto(m.descripcion));
            }

            return h;
        }
    }

    private bool TieneBuffActivo(string nombreBuff)
    {
        for (int i = 0; i < buffsFirmaBuffer.Count; i++)
        {
            Buff buff = buffsFirmaBuffer[i];
            if (buff != null
                && !buff.RemocionAplicada
                && buff.buffNombre == nombreBuff)
            {
                return true;
            }
        }

        return false;
    }

    public void CrearTextoProbabilidad()
    {
        if (txtProbabilidad != null)
        {
            ConfigurarTextoProbabilidad(txtProbabilidad);
            return;
        }

        GameObject goNuevo = null;
        if (PrefabtxtProbabilidad != null && unidadCanvas != null)
        {
            goNuevo = Instantiate(PrefabtxtProbabilidad, unidadCanvas.transform);
        }
        if (goNuevo == null)
        {
            goNuevo = new GameObject("txtProbabilidad");
            goNuevo.transform.SetParent(unidadCanvas != null ? unidadCanvas.transform : transform, false);
            TextMeshProUGUI tmp = goNuevo.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
          
        }

        txtProbabilidad = goNuevo.GetComponent<TextMeshProUGUI>() ?? goNuevo.GetComponentInChildren<TextMeshProUGUI>();
        ConfigurarTextoProbabilidad(txtProbabilidad);

        if (txtProbabilidad != null)
        {
            txtProbabilidad.gameObject.SetActive(false);
            ActualizarFondoTextoProbabilidad();
        }
    }

    private void ConfigurarTextoProbabilidad(TextMeshProUGUI texto)
    {
        if (texto == null)
        {
            return;
        }

        texto.raycastTarget = false;
        RectTransform rectTransform = texto.rectTransform;
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = new Vector2(0f, OffsetYTextoProbabilidad);
        }

        ConfigurarFondoTextoProbabilidad(texto);

        escalaBaseTextoProbabilidad = Vector3.one;
        texto.transform.localScale = escalaBaseTextoProbabilidad;
        outlineTextoProbabilidad = texto.GetComponent<Outline>();
        if (outlineTextoProbabilidad == null)
        {
            outlineTextoProbabilidad = texto.gameObject.AddComponent<Outline>();
        }
        outlineTextoProbabilidad.effectDistance = new Vector2(1.2f, -1.2f);
        outlineTextoProbabilidad.effectColor = new Color(1f, 0.95f, 0.6f, AlphaGlowTextoProbabilidad);
        outlineTextoProbabilidad.useGraphicAlpha = true;

        TextMeshProUGUI textoReferencia = PrefabtxtDaño != null
            ? (PrefabtxtDaño.GetComponent<TextMeshProUGUI>() ?? PrefabtxtDaño.GetComponentInChildren<TextMeshProUGUI>())
            : null;

        if (textoReferencia != null)
        {
            texto.font = textoReferencia.font;
            texto.fontSharedMaterial = textoReferencia.fontSharedMaterial;
            texto.fontSize = textoReferencia.fontSize * EscalaTextoProbabilidad;
            texto.enableAutoSizing = textoReferencia.enableAutoSizing;
            texto.fontSizeMin = textoReferencia.fontSizeMin * EscalaTextoProbabilidad;
            texto.fontSizeMax = textoReferencia.fontSizeMax * EscalaTextoProbabilidad;
            texto.fontStyle = textoReferencia.fontStyle;
            texto.characterSpacing = textoReferencia.characterSpacing;
            texto.wordSpacing = textoReferencia.wordSpacing;
            texto.lineSpacing = textoReferencia.lineSpacing;
            texto.alignment = textoReferencia.alignment;
            return;
        }

        if (fuenteTextoProbabilidad == null)
        {
            fuenteTextoProbabilidad = Resources.Load<TMP_FontAsset>(RutaFuenteTextoFlotanteDanio);
        }

        if (fuenteTextoProbabilidad != null)
        {
            texto.font = fuenteTextoProbabilidad;
            texto.fontSharedMaterial = fuenteTextoProbabilidad.material;
        }
    }

    private void ConfigurarFondoTextoProbabilidad(TextMeshProUGUI texto)
    {
        RectTransform textoRect = texto != null ? texto.rectTransform : null;
        if (textoRect == null || textoRect.parent == null)
        {
            return;
        }

        if (fondoTextoProbabilidad == null)
        {
            GameObject fondo = new GameObject("FondoProbabilidad", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fondo.transform.SetParent(textoRect.parent, false);
            fondoTextoProbabilidad = fondo.GetComponent<Image>();
        }

        fondoTextoProbabilidad.raycastTarget = false;
        fondoTextoProbabilidad.color = ColorFondoTextoProbabilidad;

        RectTransform fondoRect = fondoTextoProbabilidad.rectTransform;
        fondoRect.anchorMin = textoRect.anchorMin;
        fondoRect.anchorMax = textoRect.anchorMax;
        fondoRect.pivot = textoRect.pivot;
        fondoRect.anchoredPosition = textoRect.anchoredPosition;
        fondoRect.localRotation = textoRect.localRotation;
        int indiceTexto = textoRect.GetSiblingIndex();
        int indiceFondo = fondoRect.GetSiblingIndex();
        fondoRect.SetSiblingIndex(indiceFondo < indiceTexto ? indiceTexto - 1 : indiceTexto);
        ActualizarFondoTextoProbabilidad();
    }

    private void ActualizarFondoTextoProbabilidad()
    {
        if (txtProbabilidad == null || fondoTextoProbabilidad == null)
        {
            return;
        }

        bool mostrar = txtProbabilidad.gameObject.activeInHierarchy;
        if (fondoTextoProbabilidad.gameObject.activeSelf != mostrar)
        {
            fondoTextoProbabilidad.gameObject.SetActive(mostrar);
        }
        if (!mostrar)
        {
            return;
        }

        RectTransform textoRect = txtProbabilidad.rectTransform;
        RectTransform fondoRect = fondoTextoProbabilidad.rectTransform;
        Vector2 medidaTexto = txtProbabilidad.GetPreferredValues(txtProbabilidad.text);
        fondoRect.anchoredPosition = textoRect.anchoredPosition;
        fondoRect.sizeDelta = medidaTexto + PaddingFondoTextoProbabilidad;
        fondoRect.localScale = textoRect.localScale;
    }

    private void ActualizarPulsoTextoProbabilidad()
    {
        if (txtProbabilidad == null)
        {
            return;
        }

        if (!txtProbabilidad.gameObject.activeSelf)
        {
            txtProbabilidad.transform.localScale = escalaBaseTextoProbabilidad;
            ActualizarFondoTextoProbabilidad();
            return;
        }

        float pulso = 0.5f + (0.5f * Mathf.Sin((Time.unscaledTime * VelocidadPulsoTextoProbabilidad) + fasePulsoTextoProbabilidad));
        float escala = 1f + (((pulso * 2f) - 1f) * AmplitudPulsoTextoProbabilidad);
        txtProbabilidad.transform.localScale = escalaBaseTextoProbabilidad * escala;

        Color colorActual = txtProbabilidad.color;
        colorActual.a = Mathf.Lerp(AlphaMinPulsoTextoProbabilidad, AlphaMaxPulsoTextoProbabilidad, pulso);
        txtProbabilidad.color = colorActual;

        if (outlineTextoProbabilidad != null)
        {
            Color glow = outlineTextoProbabilidad.effectColor;
            glow.a = Mathf.Lerp(AlphaGlowTextoProbabilidad * 0.7f, AlphaGlowTextoProbabilidad, pulso);
            outlineTextoProbabilidad.effectColor = glow;
        }

        ActualizarFondoTextoProbabilidad();
    }

    public void MostrarRotuloHabilidadIA(string texto, Color color, float duracion = -1f)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return;
        }

        AsegurarRotuloHabilidadIA();
        if (rotuloHabilidadRoot == null || txtRotuloHabilidadIA == null || canvasGroupRotuloHabilidadIA == null)
        {
            return;
        }

        if (rotuloHabilidadCoroutine != null)
        {
            StopCoroutine(rotuloHabilidadCoroutine);
        }

        Vector2 posicionBase = ObtenerPosicionBaseRotuloHabilidadIA();
        rotuloHabilidadRoot.anchoredPosition = posicionBase;
        rotuloHabilidadRoot.localScale = Vector3.one;
        rotuloHabilidadRoot.SetAsLastSibling();
        rotuloHabilidadRoot.gameObject.SetActive(true);

        string textoFormateado = texto.Trim().ToUpperInvariant();
        txtRotuloHabilidadIA.richText = true;
        txtRotuloHabilidadIA.text = "<b>" + textoFormateado + "</b>";
        txtRotuloHabilidadIA.color = color;

        if (imgRotuloHabilidadIA != null)
        {
            imgRotuloHabilidadIA.color = rotuloHabilidadFondo;
        }

        if (outlineRotuloHabilidadIA != null)
        {
            outlineRotuloHabilidadIA.effectColor = rotuloHabilidadBorde;
        }

        AjustarTamanioRotuloHabilidadIA(posicionBase);

        float duracionBase = duracion > 0f ? duracion : rotuloHabilidadDuracion;
        float duracionFinal = Mathf.Max(DuracionMinimaRotuloHabilidadIA, duracionBase);
        rotuloHabilidadCoroutine = StartCoroutine(AnimarRotuloHabilidadIA(duracionFinal, posicionBase));
    }

    private void AsegurarRotuloHabilidadIA()
    {
        if (rotuloHabilidadRoot != null && txtRotuloHabilidadIA != null && canvasGroupRotuloHabilidadIA != null)
        {
            return;
        }

        Transform parent = unidadCanvas != null ? unidadCanvas.transform : transform;
        if (parent == null)
        {
            return;
        }

        GameObject root = new GameObject("RotuloHabilidadIA", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Outline));
        root.transform.SetParent(parent, false);

        rotuloHabilidadRoot = root.GetComponent<RectTransform>();
        rotuloHabilidadRoot.anchorMin = new Vector2(0.5f, 0.5f);
        rotuloHabilidadRoot.anchorMax = new Vector2(0.5f, 0.5f);
        rotuloHabilidadRoot.pivot = new Vector2(0.5f, 0.5f);
        rotuloHabilidadRoot.localScale = Vector3.one;

        canvasGroupRotuloHabilidadIA = root.GetComponent<CanvasGroup>();
        canvasGroupRotuloHabilidadIA.alpha = 0f;
        canvasGroupRotuloHabilidadIA.interactable = false;
        canvasGroupRotuloHabilidadIA.blocksRaycasts = false;

        imgRotuloHabilidadIA = root.GetComponent<Image>();
        imgRotuloHabilidadIA.color = rotuloHabilidadFondo;
        imgRotuloHabilidadIA.raycastTarget = false;

        outlineRotuloHabilidadIA = root.GetComponent<Outline>();
        outlineRotuloHabilidadIA.effectColor = rotuloHabilidadBorde;
        outlineRotuloHabilidadIA.effectDistance = new Vector2(0.25f, -0.25f);

        GameObject textGO = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(root.transform, false);

        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;

        txtRotuloHabilidadIA = textGO.GetComponent<TextMeshProUGUI>();
        ConfigurarTextoRotuloHabilidadIA(txtRotuloHabilidadIA);

        root.SetActive(false);
    }

    private void ConfigurarTextoRotuloHabilidadIA(TextMeshProUGUI texto)
    {
        if (texto == null)
        {
            return;
        }

        TextMeshProUGUI textoReferencia = PrefabtxtDaño != null
            ? (PrefabtxtDaño.GetComponent<TextMeshProUGUI>() ?? PrefabtxtDaño.GetComponentInChildren<TextMeshProUGUI>())
            : null;

        if (textoReferencia != null)
        {
            texto.font = textoReferencia.font;
            texto.fontSharedMaterial = textoReferencia.fontSharedMaterial;
            texto.enableAutoSizing = true;
            texto.fontSizeMin = Mathf.Max(1.36f, textoReferencia.fontSizeMin * 0.455f);
            texto.fontSizeMax = Mathf.Max(texto.fontSizeMin, textoReferencia.fontSizeMax * 0.455f);
            texto.fontStyle = FontStyles.Bold;
            texto.characterSpacing = Mathf.Max(0.03f, textoReferencia.characterSpacing * 0.08f);
            texto.wordSpacing = Mathf.Min(textoReferencia.wordSpacing, 0f);
            texto.lineSpacing = textoReferencia.lineSpacing;
        }
        else
        {
            if (fuenteTextoProbabilidad == null)
            {
                fuenteTextoProbabilidad = Resources.Load<TMP_FontAsset>(RutaFuenteTextoFlotanteDanio);
            }

            if (fuenteTextoProbabilidad != null)
            {
                texto.font = fuenteTextoProbabilidad;
                texto.fontSharedMaterial = fuenteTextoProbabilidad.material;
            }

            texto.enableAutoSizing = true;
            texto.fontSizeMin = 1.42f;
            texto.fontSizeMax = 1.98f;
            texto.fontStyle = FontStyles.Bold;
            texto.characterSpacing = 0.06f;
        }

        texto.alignment = TextAlignmentOptions.Center;
        texto.richText = true;
        texto.raycastTarget = false;
        texto.overflowMode = TextOverflowModes.Overflow;
        texto.horizontalMapping = TextureMappingOptions.Character;
        texto.verticalMapping = TextureMappingOptions.Character;
    }

    private void AjustarTamanioRotuloHabilidadIA(Vector2 posicionBase)
    {
        if (rotuloHabilidadRoot == null || txtRotuloHabilidadIA == null)
        {
            return;
        }

        txtRotuloHabilidadIA.ForceMeshUpdate();
        Vector2 textSize = new Vector2(
            Mathf.Ceil(txtRotuloHabilidadIA.preferredWidth),
            Mathf.Ceil(txtRotuloHabilidadIA.preferredHeight));
        Vector2 cajaCompacta = new Vector2(
            Mathf.Max(0.6f, textSize.x * 0.9f),
            Mathf.Max(0.3f, textSize.y * 0.88f));

        RectTransform textRect = txtRotuloHabilidadIA.rectTransform;
        textRect.sizeDelta = cajaCompacta;
        textRect.anchoredPosition = Vector2.zero;

        rotuloHabilidadRoot.sizeDelta = cajaCompacta + rotuloHabilidadPadding;
        rotuloHabilidadRoot.anchoredPosition = posicionBase;
    }

    private Vector2 ObtenerPosicionBaseRotuloHabilidadIA()
    {
        if (barraVida != null)
        {
            float offsetBarra = barraVida.rect.height * 0.5f;
            return barraVida.anchoredPosition + new Vector2(0f, offsetBarra + rotuloHabilidadOffset.y);
        }

        return rotuloHabilidadOffset;
    }

    private IEnumerator AnimarRotuloHabilidadIA(float duracion, Vector2 posicionBase)
    {
        if (rotuloHabilidadRoot == null || canvasGroupRotuloHabilidadIA == null)
        {
            yield break;
        }

        float elapsed = 0f;
        float fadeIn = Mathf.Min(0.16f, duracion * 0.3f);
        float fadeOut = Mathf.Min(0.24f, duracion * 0.34f);
        float fadeOutStart = Mathf.Max(fadeIn, duracion - fadeOut);

        while (elapsed < duracion)
        {
            float alpha;
            if (elapsed <= fadeIn)
            {
                alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, fadeIn)));
            }
            else if (elapsed >= fadeOutStart)
            {
                alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((elapsed - fadeOutStart) / Mathf.Max(0.0001f, duracion - fadeOutStart)));
            }
            else
            {
                alpha = 1f;
            }

            float progreso = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, duracion));
            float rise = Mathf.Lerp(0f, 4f, progreso);
            float scale = elapsed <= fadeIn
                ? Mathf.Lerp(0.97f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, fadeIn)))
                : 1f;

            canvasGroupRotuloHabilidadIA.alpha = alpha;
            rotuloHabilidadRoot.anchoredPosition = posicionBase + Vector2.up * rise;
            rotuloHabilidadRoot.localScale = Vector3.one * scale;

            elapsed += Time.deltaTime;
            yield return null;
        }

        canvasGroupRotuloHabilidadIA.alpha = 0f;
        rotuloHabilidadRoot.anchoredPosition = posicionBase;
        rotuloHabilidadRoot.localScale = Vector3.one;
        rotuloHabilidadRoot.gameObject.SetActive(false);
        rotuloHabilidadCoroutine = null;
    }

   void MostrarEstados(Unidad scUnidadMostrada)
   {
      if (scUnidadMostrada.estado_ardiendo > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(1, scUnidadMostrada.estado_ardiendo, true);
      }
      if (scUnidadMostrada.estado_aturdido > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(2, scUnidadMostrada.estado_aturdido, true);
      }
      if (scUnidadMostrada.estado_acido > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(3, scUnidadMostrada.estado_acido, true);
      }
      if (scUnidadMostrada.estado_congelado > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(4, scUnidadMostrada.estado_congelado, true);
      }
      if (scUnidadMostrada.estado_ResistenciasReducidas > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(5, scUnidadMostrada.estado_ResistenciasReducidas, true);
      }
      /*if(scUnidadMostrada.estado_armaduraModificador > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(6,-1,true);
      }*/
      if (scUnidadMostrada.estado_sangrado > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(8, scUnidadMostrada.estado_sangrado, true);
      }
      if (scUnidadMostrada.estado_veneno > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(9, scUnidadMostrada.estado_veneno, true);
      }
      if (scUnidadMostrada.estado_APModificador > 0)
      {
         /*GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(7,scUnidadMostrada.estado_APModificador); */
      }
      if (scUnidadMostrada.estado_regeneravida > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(10, scUnidadMostrada.estado_regeneravida, true);
      }
      if (scUnidadMostrada.estado_regeneraarmadura > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(11, scUnidadMostrada.estado_regeneraarmadura, true);
      }
      if (scUnidadMostrada.estado_evasion > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(12, scUnidadMostrada.estado_evasion, true);
      }

      if (scUnidadMostrada is ClaseExplorador explorador)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(13, explorador.ObtenerCantidadFlechas(), true);
      }
      if (scUnidadMostrada.bonusdam_acido > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(14, scUnidadMostrada.bonusdam_acido, true);
      }
      if (scUnidadMostrada.bonusdam_arcano > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(15, scUnidadMostrada.bonusdam_arcano, true);
      }
      if (scUnidadMostrada.bonusdam_fuego > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(16, scUnidadMostrada.bonusdam_fuego, true);
      }
      if (scUnidadMostrada.bonusdam_hielo > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(17, scUnidadMostrada.bonusdam_hielo, true);
      }
      if (scUnidadMostrada.bonusdam_necro > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(18, scUnidadMostrada.bonusdam_necro, true);
      }
      if (scUnidadMostrada.bonusdam_rayo > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(19, scUnidadMostrada.bonusdam_rayo, true);
      }
      if (scUnidadMostrada is ClasePurificadora purificadora && purificadora.ObtenerFervor() > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(20, purificadora.ObtenerFervor(), true);
      }
      if (scUnidadMostrada.bonusdam_divino > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(21, scUnidadMostrada.bonusdam_divino, true);
      }
      /*  if(scUnidadMostrada.barreraDeDanio > 0)
       { 
          GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
          GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(22,-1,true);
       }*/
      if (scUnidadMostrada.tejidoCuracMagica > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(23, (int)scUnidadMostrada.tejidoCuracMagica, true);
      }
      if (scUnidadMostrada.ObtenerEstaEscondido() == 1)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(24, -1, true);
      }
      if (scUnidadMostrada.ObtenerEstaEscondido() == 2)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(25, -1, true);
      }
      if (scUnidadMostrada is ClaseCanalizador canalizador && canalizador.ObtenerEnergia() > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(26, canalizador.ObtenerEnergia(), true);
      }
      if (scUnidadMostrada.estado_Corrupto)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(27, -1, true);
      }
      if (scUnidadMostrada.estado_Volando)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(28, -1, true);
      }
      if (scUnidadMostrada.estado_Condenado > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(29, scUnidadMostrada.estado_Condenado, true, scUnidadMostrada.estado_CondenadoTurnosSeguidos + 1);
      }
      if (scUnidadMostrada.estado_Escudado > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(30, scUnidadMostrada.estado_Escudado, true);
      }
      if (scUnidadMostrada.estado_MovimientoAbaratado > 0)
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(31, scUnidadMostrada.estado_MovimientoAbaratado, true);
      }
      if (scUnidadMostrada.TieneBuffNombre(Unidad.BuffNombreProvocado))
      {
         GameObject GTarjeta = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         GTarjeta.GetComponent<UIEstadoCuadro>().RepresentarEstado(32, -1, true);
      }
    }

}


