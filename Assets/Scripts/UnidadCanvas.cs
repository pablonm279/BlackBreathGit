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
    private const float EscalaCartelaVida = 1.15f;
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
    private bool ultimoEstadoEnemigo;
    private Image barraVidaPrestadaFill;
    private RawImage barraVidaPrestadaRayado;
    private Image barraVidaPrestadaSeparador;
    private static readonly Color ColorVidaPrestada = new Color32(204, 160, 106, 255);
    private static readonly Color ColorVidaPrestadaInactiva = new Color32(159, 124, 84, 255);
    private static readonly Color ColorRayadoVidaPrestada = new Color32(113, 80, 54, 255);
    private static readonly Color ColorRayadoVidaPrestadaInactiva = new Color32(89, 64, 45, 255);
    private static readonly Color ColorSeparadorVidaPrestada = new Color32(241, 217, 169, 255);
    private static readonly Color ColorSeparadorVidaPrestadaInactivo = new Color32(193, 163, 117, 255);
    private static Texture2D texturaVidaPrestada;
    private static readonly Color ColorVidaEnemigo = new Color32(194, 52, 58, 255);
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
    private UIValentiaBatalla iconoValentia;
    private GameObject cartelaValentia;
    private bool mantenerBarraPorValentia;
    private bool vistaCompacta;
    private bool vistaExtendida;
    private GridLayoutGroup grillaEstados;
    private Vector2 espacioEstadosOriginal;
    private readonly List<UIEstadoCuadro> estadosBarra = new List<UIEstadoCuadro>();
    private RectTransform casillaResumenEstados;
    private TextMeshProUGUI resumenEstados;
    private int cantidadEstadosVisibles = -1;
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
            PrepararEscalaCartelaVida();
        }
    }

    private void PrepararEscalaCartelaVida()
    {
        Transform estados = contenedorCasillasEstados != null ? contenedorCasillasEstados.transform : null;
        bool estadosDentroDeBarra = estados != null && estados.IsChildOf(barraVida);
        Vector3 posicionEstados = estadosDentroDeBarra ? estados.position : Vector3.zero;

        escalaBase = barraVida.localScale;
        escalaBase.x *= EscalaCartelaVida;
        escalaBase.y *= EscalaCartelaVida;
        barraVida.localScale = escalaBase;

        // La fila sigue heredando la escala por profundidad, pero conserva su tamaño y anclaje originales.
        if (estadosDentroDeBarra)
        {
            Vector3 escalaEstados = estados.localScale;
            escalaEstados.x /= EscalaCartelaVida;
            escalaEstados.y /= EscalaCartelaVida;
            estados.localScale = escalaEstados;
            estados.position = posicionEstados;
        }
    }

    void Start()
    {
        PrepararCartelaVida();
        PrepararBarraDanio();
        PrepararGraficosBarraVida();
        PrepararValentia();
        PrepararPosicionesEstados();
        ActualizarModoVisual();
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

        ActualizarModoVisual();
        ActualizarTextosSiCambian(unidadCacheada);
        ActualizarBarraVidaSiCambia(unidadCacheada);
        ActualizarEscalaBarraSiCambia(unidadCacheada);
        if (vistaExtendida && iconoValentia != null)
            iconoValentia.MostrarEnBarra();
        if (!barraVidaVisible.HasValue || mantenerBarraPorValentia)
            ActualizarVisibilidadBarraVida();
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

        // El contador "+N" tambien cuenta: pasar el puntero por el despliega la fila.
        if (casillaResumenEstados != null && casillaResumenEstados.gameObject.activeInHierarchy && resumenEstados != null)
        {
            RectTransform contador = resumenEstados.rectTransform.parent as RectTransform;
            if (contador != null && TryRectPantalla(contador, camara, out Rect rectContador))
            {
                zona = hayIconos ? Rect.MinMaxRect(
                    Mathf.Min(zona.xMin, rectContador.xMin), Mathf.Min(zona.yMin, rectContador.yMin),
                    Mathf.Max(zona.xMax, rectContador.xMax), Mathf.Max(zona.yMax, rectContador.yMax)) : rectContador;
                hayIconos = true;
            }
        }

        if (!hayIconos) { return false; }

        Vector2 puntero = EntradaPuntero.Posicion;
        if (zona.Contains(puntero)) { return true; }

        // La misma zona trasladada a las dos posiciones posibles del contenedor.
        Vector2 actual = rectTransformEstados.anchoredPosition;
        Vector3 origenMundo = rectTransformEstados.position;
        Vector2 origenPantalla = RectTransformUtility.WorldToScreenPoint(camara, origenMundo);
        return ContieneDesplazada(zona, puntero, camara, origenMundo, origenPantalla, posicionEstadosConBarra - actual)
            || ContieneDesplazada(zona, puntero, camara, origenMundo, origenPantalla, posicionEstadosSinBarra - actual);
    }

    private static readonly Vector3[] esquinasContador = new Vector3[4];

    private static bool TryRectPantalla(RectTransform rect, Camera camara, out Rect zona)
    {
        rect.GetWorldCorners(esquinasContador);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector2 punto = RectTransformUtility.WorldToScreenPoint(camara, esquinasContador[i]);
            min = Vector2.Min(min, punto);
            max = Vector2.Max(max, punto);
        }

        const float margen = 6f;
        zona = Rect.MinMaxRect(min.x - margen, min.y - margen, max.x + margen, max.y + margen);
        return max.x > min.x && max.y > min.y;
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

        bool enemigo = unidad.EsEnemigoParaJugador();
        ActualizarTramoVidaPrestada(ratioVida, enemigo || maxHPVisual <= 0f ? 0f : unidad.ObtenerVidaPrestadaPorCuracion() / maxHPVisual, turnoPasado);

        Image barraFillImage = ObtenerImagenFillBarraVida();
        if (barraFillImage == null
            || (!cambioRatio
                && estadoTurnoPasadoInicializado
                && enemigo == ultimoEstadoEnemigo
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
        Color colorFill = Color.Lerp(barraVidaColorVidaBaja, enemigo ? ColorVidaEnemigo : barraVidaFillColorBase, tVidaBaja);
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
        ultimoEstadoEnemigo = enemigo;
        estadoTurnoPasadoInicializado = true;
    }

    private void ActualizarTramoVidaPrestada(float ratioVida, float ratioPrestado, bool turnoPasado)
    {
        if (ratioPrestado <= 0.0001f)
        {
            if (barraVidaPrestadaFill != null && barraVidaPrestadaFill.gameObject.activeSelf)
                barraVidaPrestadaFill.gameObject.SetActive(false);
            return;
        }

        if (barraVidaFillRect == null) PrepararBarraDanio();
        if (barraVidaFillRect == null) return;

        if (barraVidaPrestadaFill == null)
        {
            barraVidaPrestadaFill = CrearGraficoVidaPrestada("VidaPrestada", barraVidaFillRect.parent);
            barraVidaPrestadaFill.rectTransform.SetSiblingIndex(barraVidaFillRect.GetSiblingIndex() + 1);
            if (barraVidaFillRect.GetComponent<Image>() is Image relleno)
            {
                barraVidaPrestadaFill.sprite = relleno.sprite;
                barraVidaPrestadaFill.type = relleno.type == Image.Type.Sliced ? Image.Type.Sliced : Image.Type.Simple;
            }

            var objetoRayado = new GameObject("Rayado diagonal", typeof(RectTransform), typeof(RawImage));
            objetoRayado.layer = barraVidaPrestadaFill.gameObject.layer;
            objetoRayado.transform.SetParent(barraVidaPrestadaFill.transform, false);
            barraVidaPrestadaRayado = objetoRayado.GetComponent<RawImage>();
            barraVidaPrestadaRayado.texture = ObtenerTexturaVidaPrestada();
            barraVidaPrestadaRayado.raycastTarget = false;
            graficosBarraVida.Add(barraVidaPrestadaRayado);
            estadosBaseGraficosBarraVida.Add(true);
            barraVidaPrestadaRayado.enabled = barraVidaVisible != false;
            var rectRayado = barraVidaPrestadaRayado.rectTransform;
            rectRayado.anchorMin = Vector2.zero;
            rectRayado.anchorMax = Vector2.one;
            rectRayado.offsetMin = rectRayado.offsetMax = Vector2.zero;

            barraVidaPrestadaSeparador = CrearGraficoVidaPrestada("Separador vida prestada", barraVidaPrestadaFill.transform);
            RectTransform rectSeparador = barraVidaPrestadaSeparador.rectTransform;
            rectSeparador.anchorMin = Vector2.zero;
            rectSeparador.anchorMax = Vector2.up;
            rectSeparador.offsetMin = rectSeparador.offsetMax = Vector2.zero;
        }

        RectTransform tramo = barraVidaPrestadaFill.rectTransform;
        float comienzo = Mathf.Clamp01(ratioVida - ratioPrestado);
        tramo.anchorMin = new Vector2(comienzo, barraVidaFillRect.anchorMin.y);
        tramo.anchorMax = new Vector2(ratioVida, barraVidaFillRect.anchorMax.y);
        tramo.offsetMin = barraVidaFillRect.offsetMin;
        tramo.offsetMax = barraVidaFillRect.offsetMax;
        tramo.localScale = barraVidaFillRect.localScale;
        barraVidaPrestadaFill.color = turnoPasado ? ColorVidaPrestadaInactiva : ColorVidaPrestada;
        float ancho = Mathf.Max(0f, tramo.rect.width);
        float alto = Mathf.Max(0f, tramo.rect.height);
        const float pasoRayado = 5f;
        // Una baldosa cuadrada conserva el ángulo aunque cambie el alto de la barra.
        barraVidaPrestadaRayado.uvRect = new Rect(0f, 0f, ancho / pasoRayado, alto / pasoRayado);
        barraVidaPrestadaRayado.color = turnoPasado ? ColorRayadoVidaPrestadaInactiva : ColorRayadoVidaPrestada;
        barraVidaPrestadaSeparador.color = turnoPasado ? ColorSeparadorVidaPrestadaInactivo : ColorSeparadorVidaPrestada;
        // En una curación de un píxel, el separador no debe tapar ni desbordar todo el tramo.
        barraVidaPrestadaSeparador.rectTransform.offsetMax = new Vector2(Mathf.Min(1.25f, ancho * 0.5f), 0f);
        if (!barraVidaPrestadaFill.gameObject.activeSelf) barraVidaPrestadaFill.gameObject.SetActive(true);
    }

    private static Texture2D ObtenerTexturaVidaPrestada()
    {
        if (texturaVidaPrestada != null) return texturaVidaPrestada;
        const int medida = 32;
        var textura = new Texture2D(medida, medida, TextureFormat.RGBA32, false)
        {
            name = "Rayado VidaPrestada",
            filterMode = FilterMode.Bilinear,
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixeles = new Color32[medida * medida];
        for (int y = 0; y < medida; y++)
        for (int x = 0; x < medida; x++)
        {
            int fase = (x - y + medida) % medida;
            byte alfa = fase < 10 ? (byte)255 : fase == 10 ? (byte)112 : (byte)0;
            pixeles[y * medida + x] = new Color32(255, 255, 255, alfa);
        }
        textura.SetPixels32(pixeles);
        textura.Apply(false, true);
        texturaVidaPrestada = textura;
        return textura;
    }

    private Image CrearGraficoVidaPrestada(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        Image grafico = go.GetComponent<Image>();
        grafico.raycastTarget = false;
        graficosBarraVida.Add(grafico);
        estadosBaseGraficosBarraVida.Add(true);
        grafico.enabled = barraVidaVisible != false;
        return grafico;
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

    internal readonly struct FilaEstadosPantalla
    {
        public readonly UnidadCanvas Visual;
        public readonly int Cantidad;
        public readonly bool Prioritaria;
        private readonly Vector2 centro;
        private readonly Vector2 tamano;
        private readonly float paso;

        public FilaEstadosPantalla(UnidadCanvas visual, int cantidad, bool prioritaria, Vector2 centro, Vector2 tamano, float paso)
        {
            Visual = visual;
            Cantidad = cantidad;
            Prioritaria = prioritaria;
            this.centro = centro;
            this.tamano = tamano;
            this.paso = paso;
        }

        public Rect Area(int casillas)
        {
            float mitadAncho = (tamano.x + Mathf.Max(0, casillas - 1) * paso) * 0.5f + 2f;
            float mitadAlto = tamano.y * 0.5f + 2f;
            return Rect.MinMaxRect(centro.x - mitadAncho, centro.y - mitadAlto, centro.x + mitadAncho, centro.y + mitadAlto);
        }
    }

    private void ActualizarModoVisual()
    {
        BattleManager batalla = BattleManager.Instance;
        bool compacto = batalla != null && batalla.VistaCombateCompacta;
        bool extendido = batalla != null && batalla.VistaCombateExtendida;
        if (vistaCompacta == compacto && vistaExtendida == extendido) { return; }
        if (vistaExtendida != extendido)
            firmaEstadosUI = int.MinValue;
        vistaCompacta = compacto;
        vistaExtendida = extendido;

        if (grillaEstados != null && casillaEstadoPrefab != null)
        {
            Vector2 espacio = espacioEstadosOriginal;
            if (compacto)
            {
                float pasoOriginal = grillaEstados.cellSize.x + espacio.x;
                float anchoIcono = grillaEstados.cellSize.x * casillaEstadoPrefab.transform.localScale.x;
                espacio.x = Mathf.Min(pasoOriginal, Mathf.Max(anchoIcono + 4f, pasoOriginal * 0.85f)) - grillaEstados.cellSize.x;
            }
            grillaEstados.spacing = espacio;
        }
        foreach (UIEstadoCuadro estado in estadosBarra)
            estado.UsarContadorCompacto(compacto);
        if (!compacto)
            MostrarEstadosVisibles(estadosBarra.Count);

        ActualizarVisibilidadBarraVida();
    }

    internal bool TryObtenerFilaEstados(out FilaEstadosPantalla fila)
    {
        fila = default;
        if (!vistaCompacta || grillaEstados == null || !grillaEstados.isActiveAndEnabled || estadosBarra.Count == 0)
            return false;

        if (canvasHoverEstados == null)
            canvasHoverEstados = rectTransformEstados.GetComponentInParent<Canvas>();
        Camera camara = UIEstadoCuadro.CamaraHover(canvasHoverEstados);
        Vector3 centroMundo = rectTransformEstados.TransformPoint(rectTransformEstados.rect.center);
        if (camara != null && camara.WorldToScreenPoint(centroMundo).z <= 0f)
            return false;

        Vector2 centro = RectTransformUtility.WorldToScreenPoint(camara, centroMundo);
        Vector2 celda = grillaEstados.cellSize;
        float pasoLocal = celda.x + grillaEstados.spacing.x;
        Vector2 escala = (Vector2)casillaEstadoPrefab.transform.localScale;
        Vector2 tamanoLocal = Vector2.Max(Vector2.Scale(celda, escala), Vector2.Scale(celda, new Vector2(0.46f, 0.56f)));
        Vector2 derecha = RectTransformUtility.WorldToScreenPoint(camara,
            centroMundo + rectTransformEstados.TransformVector(Vector3.right * pasoLocal));
        Vector2 arriba = RectTransformUtility.WorldToScreenPoint(camara,
            centroMundo + rectTransformEstados.TransformVector(Vector3.up * tamanoLocal.y));
        float paso = Mathf.Abs(derecha.x - centro.x);
        float ancho = pasoLocal > 0f ? paso * tamanoLocal.x / pasoLocal : 0f;
        float alto = Mathf.Abs(arriba.y - centro.y);
        fila = new FilaEstadosPantalla(this, estadosBarra.Count, EstadosExpandidos,
            centro, new Vector2(ancho, alto), paso);
        return true;
    }

    // En vista compacta la fila de estados se despliega entera en el turno de la unidad, si es el
    // objetivo seleccionado o mientras el puntero esta sobre la unidad o sobre sus estados.
    private bool EstadosExpandidos => turnoActivo || objetivoSeleccionado || mouseEncima || punteroCercaEstados;

    internal void MostrarEstadosVisibles(int cantidad)
    {
        if (cantidadEstadosVisibles == cantidad) { return; }
        cantidadEstadosVisibles = cantidad;
        for (int i = 0; i < estadosBarra.Count; i++)
            estadosBarra[i].gameObject.SetActive(i < cantidad);

        int ocultos = estadosBarra.Count - cantidad;
        if (ocultos > 0 && resumenEstados == null && grillaEstados != null)
        {
            var objeto = new GameObject("Estados adicionales", typeof(RectTransform));
            casillaResumenEstados = (RectTransform)objeto.transform;
            casillaResumenEstados.SetParent(rectTransformEstados, false);
            Vector2 escalaIcono = (Vector2)casillaEstadoPrefab.transform.localScale;
            Vector2 tamano = Vector2.Scale(grillaEstados.cellSize, escalaIcono);
            tamano.y *= 0.8f;
            float fuente = tamano.x * 0.68f;
            resumenEstados = UIEstadoCuadro.CrearContador(casillaResumenEstados, new Vector2(0.5f, 0.5f), tamano, fuente);

            // La fila tiene una escala distinta en cada eje por la barra de vida.
            Vector3 escalaFila = rectTransformEstados.lossyScale;
            float correccion = Mathf.Abs(escalaFila.y) > Mathf.Epsilon ? Mathf.Abs(escalaFila.x / escalaFila.y) : 1f;
            AjustarTextoCartela(resumenEstados, Vector2.zero, tamano * 0.85f, fuente, correccion);
        }
        if (resumenEstados != null)
        {
            resumenEstados.text = ocultos > 0 ? "+" + ocultos : "";
            casillaResumenEstados.gameObject.SetActive(ocultos > 0);
        }
    }

    private void PrepararCartelaVida()
    {
        if (barraVidaSlider == null || barraVidaSlider.fillRect == null || txtVida == null)
            return;

        Image marco = barraVida.Find("Background")?.GetComponent<Image>();
        Sprite arteMarco = ArteInfoBatalla.Sprite("cartela-vida-marco");
        Sprite arteArmadura = ArteInfoBatalla.Sprite("cartela-vida-armadura");
        Sprite arteEscudo = ArteInfoBatalla.Sprite("cartela-vida-escudo");
        Image armadura = barraVida.Find("Armadura")?.GetComponent<Image>();
        if (marco == null || arteMarco == null || (txtArmadura != null
            && (armadura == null || arteArmadura == null || arteEscudo == null)))
            return;

        float ancho = barraVida.rect.width;
        float correccion = CorreccionVerticalBarra();
        float alto = ancho * 0.195f * correccion;
        AjustarRectCartela(marco.rectTransform, Vector2.zero, new Vector2(ancho, alto));
        marco.sprite = arteMarco;
        marco.color = Color.white;
        marco.type = Image.Type.Simple;
        marco.preserveAspect = false;
        if (barraVida.Find("UnidadActiva")?.GetComponent<Image>() is Image adornoAnterior)
            adornoAnterior.enabled = false;

        RectTransform fill = barraVidaSlider.fillRect;
        if (fill.parent is RectTransform areaFill)
        {
            // La textura de relleno tiene filas transparentes arriba y abajo.
            AjustarRectCartela(areaFill, Vector2.zero, new Vector2(ancho * 0.95f, alto * 1.21f));
            fill.localScale = Vector3.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            if (fill.GetComponent<Image>() is Image imagenFill)
            {
                imagenFill.color = new Color32(62, 116, 46, 255);

                Image fondoVidaPerdida = CrearImagenCartela("Fondo de vida perdida", areaFill);
                fondoVidaPerdida.sprite = imagenFill.sprite;
                fondoVidaPerdida.color = new Color32(5, 4, 3, 205);
                RectTransform rectFondo = fondoVidaPerdida.rectTransform;
                rectFondo.anchorMin = Vector2.zero;
                rectFondo.anchorMax = Vector2.one;
                rectFondo.offsetMin = rectFondo.offsetMax = Vector2.zero;
                rectFondo.SetAsFirstSibling();
            }
        }

        AjustarTextoCartela(txtVida, Vector2.zero, new Vector2(ancho * 0.88f, alto), 23f, correccion);
        txtVida.color = ArteInfoBatalla.Marfil;

        if (txtArmadura == null)
            return;

        AjustarRectCartela(armadura.rectTransform, new Vector2(0f, -alto * 0.89f),
            new Vector2(ancho, alto));
        armadura.sprite = arteArmadura;
        armadura.type = Image.Type.Simple;
        armadura.preserveAspect = false;
        armadura.color = Color.white;

        AjustarTextoCartela(txtArmadura, new Vector2(ancho * 0.342f, -alto * 0.04f),
            new Vector2(ancho * 0.24f, alto * 0.82f), 21f, correccion);
        Image escudo = CrearImagenCartela("Escudo de Armadura", armadura.rectTransform);
        escudo.sprite = arteEscudo;
        AjustarRectCartela(escudo.rectTransform, new Vector2(ancho * 0.195f, -alto * 0.04f),
            new Vector2(ancho * 0.116f, alto * 0.74f));
    }

    private void PrepararValentia()
    {
        if (barraVida == null || unidadCacheada == null || unidadCacheada.GetComponent<IAUnidad>() != null)
            return;

        float correccion = CorreccionVerticalBarra();
        const float escalaValentia = 1.32f;
        Image soporte = CrearImagenCartela("Cartela de Valentía", barraVida);
        soporte.sprite = ArteInfoBatalla.Sprite("cartela-vida-valentia");
        soporte.enabled = soporte.sprite != null;
        AjustarRectCartela(soporte.rectTransform, new Vector2(7f - barraVida.rect.width * 0.5f, -2f * correccion),
            new Vector2(27f, 42f * correccion) * escalaValentia);
        cartelaValentia = soporte.gameObject;

        Image imagen = CrearImagenCartela("Valentía", soporte.rectTransform);
        AjustarRectCartela(imagen.rectTransform, Vector2.zero, new Vector2(16f, 29f * correccion) * escalaValentia);
        iconoValentia = imagen.gameObject.AddComponent<UIValentiaBatalla>();
        iconoValentia.Configurar(imagen, unidadCacheada, true);
        iconoValentia.MostrarEnBarra();
        cartelaValentia.SetActive(vistaExtendida && barraVidaVisible == true);
    }

    private float CorreccionVerticalBarra()
    {
        Vector3 escala = barraVida.lossyScale;
        return Mathf.Abs(escala.y) > Mathf.Epsilon ? Mathf.Abs(escala.x / escala.y) : 1f;
    }

    private static Image CrearImagenCartela(string nombre, RectTransform padre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        objeto.layer = padre.gameObject.layer;
        var imagen = objeto.GetComponent<Image>();
        imagen.rectTransform.SetParent(padre, false);
        imagen.raycastTarget = false;
        return imagen;
    }

    private static void AjustarRectCartela(RectTransform rect, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = posicion;
        rect.sizeDelta = tamano;
        rect.localScale = Vector3.one;
    }

    private static void AjustarTextoCartela(TextMeshProUGUI texto, Vector2 posicion, Vector2 tamano,
        float fuente, float correccion)
    {
        RectTransform rect = texto.rectTransform;
        TipografiaInterfaz.Asignar(texto, TipografiaInterfaz.Datos);
        AjustarRectCartela(rect, posicion, new Vector2(tamano.x, tamano.y / correccion));
        rect.localScale = new Vector3(1f, correccion, 1f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.margin = Vector4.zero;
        texto.fontSizeMin = fuente * 0.55f;
        texto.fontSizeMax = fuente;
        texto.fontSize = fuente;
        texto.enableAutoSizing = true;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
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
        grillaEstados = rectTransformEstados.GetComponent<GridLayoutGroup>();
        if (grillaEstados != null)
            espacioEstadosOriginal = grillaEstados.spacing;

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
        bool mostrar = (vistaExtendida && unidadCacheada.CasillaPosicion != null
            && unidadCacheada.HP_actual > 0f && !unidadCacheada.EstaOcultoVisualmenteParaJugador())
            || turnoActivo
            || mouseEncima
            || objetivoValido
            || objetivoSeleccionado
            || mostrarTemporalmente
            || vidaBaja
            || siempreVisible;

        mantenerBarraPorValentia = vistaExtendida && !mostrar && iconoValentia != null && iconoValentia.ContienePuntero();
        mostrar |= mantenerBarraPorValentia;
        if (cartelaValentia != null)
            cartelaValentia.SetActive(vistaExtendida && mostrar);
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
        if (contenedorCasillasEstados == null || casillaEstadoPrefab == null) return;
        Unidad scUnidadMostrada = unidadCacheada;
        if (scUnidadMostrada == null) return;

        int firmaActual = CalcularFirmaEstadosUI(scUnidadMostrada);
        if (firmaActual == firmaEstadosUI) { return; }
        firmaEstadosUI = firmaActual;

        if (TooltipBatalla.Instance != null)
        {
            TooltipBatalla.Instance.HideTooltipSinAnim();
        }

        var contenedor = contenedorCasillasEstados.transform;
        for (int i = contenedor.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contenedor.GetChild(i);
            if (hijo == casillaResumenEstados) { continue; }
            hijo.gameObject.SetActive(false);
            hijo.SetParent(null, false);
            Destroy(hijo.gameObject);
        }

        // Mostrar Buffs
        List<BuffUIHelper.BuffStack> buffStacks = BuffUIHelper.GetVisibleBuffStacks(scUnidadMostrada, true);
        foreach (BuffUIHelper.BuffStack stack in buffStacks)
        {
            if (!vistaExtendida && !stack.AggregatedBuff.esRemovible) { continue; }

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
        estadosBarra.Clear();
        foreach (Transform hijo in contenedor)
        {
            if (hijo.TryGetComponent<UIEstadoCuadro>(out var estado))
            {
                estado.UsarContadorCompacto(vistaCompacta);
                estadosBarra.Add(estado);
            }
        }
        if (casillaResumenEstados != null)
            casillaResumenEstados.SetAsLastSibling();
        cantidadEstadosVisibles = -1;
        MostrarEstadosVisibles(estadosBarra.Count);
        // Los iconos nuevos nacen en la posicion del prefab hasta que el layout se reconstruye antes de
        // dibujar. Se acomodan ya, para que el hover (que se resuelve en este mismo cuadro) los encuentre
        // en su lugar y el tooltip del icono bajo el puntero no parpadee al refrescarse los estados.
        if (contenedor is RectTransform rectContenedor)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectContenedor);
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
            h = MezclarHash(h, unidad.estado_silenciado);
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
                !vistaExtendida,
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
            TipografiaInterfaz.Asignar(texto, TipografiaInterfaz.Datos);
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
            fuenteTextoProbabilidad = TipografiaInterfaz.Datos ?? Resources.Load<TMP_FontAsset>(RutaFuenteTextoFlotanteDanio);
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

    private RectTransform interrogacionesIARoot;
    private CanvasGroup interrogacionesIAAlpha;
    private readonly TextMeshProUGUI[] interrogacionesIA = new TextMeshProUGUI[3];
    private GestoDudaSigiloFx gestoDudaIA;
    private Vector2 offsetSeguroDudaIA;
    private float proximaRevisionDudaIA;
    private int cantidadDudaIA;
    private Canvas lienzoDudaIA;
    private float direccionLetraDudaIA = 1f;
    private readonly Vector3[] esquinasDudaIA = new Vector3[4];

    private void OnDisable()
    {
        OcultarInterrogacionIA();
    }

    public void MostrarRotuloHabilidadIA(string texto, Color color, float duracion = -1f)
    {
        if (!PrepararRotuloIA(texto, color)) return;
        float duracionBase = duracion > 0f ? duracion : rotuloHabilidadDuracion;
        float duracionFinal = Mathf.Max(DuracionMinimaRotuloHabilidadIA, duracionBase);
        rotuloHabilidadCoroutine = StartCoroutine(AnimarRotuloHabilidadIA(duracionFinal, ObtenerPosicionBaseRotuloHabilidadIA()));
    }

    internal void ActualizarInterrogacionIA(float segundos, float duracion)
    {
        if (unidadCacheada == null) unidadCacheada = GetComponentInParent<Unidad>();
        bool reducir = AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes;
        Image cuerpo = unidadCacheada != null ? unidadCacheada.uImage : null;
        if (!reducir && cuerpo != null && unidadCacheada.gameObject.activeInHierarchy &&
            unidadCacheada.HP_actual > 0f &&
            unidadCacheada.estado_aturdido <= 0 && unidadCacheada.estado_congelado <= 0)
        {
            if (gestoDudaIA == null || gestoDudaIA.gameObject != cuerpo.gameObject)
            {
                if (gestoDudaIA != null) gestoDudaIA.Terminar();
                gestoDudaIA = cuerpo.GetComponent<GestoDudaSigiloFx>();
                if (gestoDudaIA == null) gestoDudaIA = cuerpo.gameObject.AddComponent<GestoDudaSigiloFx>();
            }
            gestoDudaIA.Mostrar(segundos, duracion);
        }
        else if (gestoDudaIA != null) gestoDudaIA.Terminar();

        AsegurarInterrogacionesIA();
        if (interrogacionesIARoot == null) return;
        if (!interrogacionesIARoot.gameObject.activeSelf)
        {
            // Antes se sustituía el rótulo de la habilidad anterior. No
            // dejar esa placa debajo de los signos al entrar en este caso.
            if (rotuloHabilidadCoroutine != null)
            {
                StopCoroutine(rotuloHabilidadCoroutine);
                rotuloHabilidadCoroutine = null;
                if (rotuloHabilidadRoot != null) rotuloHabilidadRoot.gameObject.SetActive(false);
            }
            interrogacionesIARoot.gameObject.SetActive(true);
            interrogacionesIARoot.SetAsLastSibling();
            proximaRevisionDudaIA = -1f;
        }

        Vector2 basePos = BaseInterrogacionesIA();
        if (segundos >= proximaRevisionDudaIA || segundos + .18f < proximaRevisionDudaIA)
        {
            BuscarEspacioInterrogacionesIA(basePos);
            proximaRevisionDudaIA = segundos + .16f;
        }
        interrogacionesIARoot.anchoredPosition = basePos + offsetSeguroDudaIA;
        interrogacionesIAAlpha.alpha = Mathf.SmoothStep(1f, 0f,
            Mathf.Clamp01((segundos - (duracion - .48f)) / .48f));
        for (int i = 0; i < interrogacionesIA.Length; i++)
        {
            TextMeshProUGUI signo = interrogacionesIA[i];
            bool visible = i < cantidadDudaIA;
            if (signo.gameObject.activeSelf != visible) signo.gameObject.SetActive(visible);
            if (!visible) continue;
            float altura = reducir ? 0f : Mathf.Sin(segundos * 2.35f - i * .61f);
            float columna = i - (cantidadDudaIA - 1) * .5f;
            signo.rectTransform.anchoredPosition =
                new Vector2(columna * 1.56f, (i == 1 && cantidadDudaIA == 3 ? .26f : 0f) + .17f * altura);
            signo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, columna * -9.5f + 2.8f * altura);
            float escala = 1f + .045f * altura;
            signo.rectTransform.localScale = new Vector3(escala * direccionLetraDudaIA, escala, escala);
            Color oro = i == 1 && cantidadDudaIA == 3
                ? new Color(1f, .88f, .39f, 1f) : new Color(1f, .76f, .24f, 1f);
            oro.a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((segundos - i * .075f) / .23f));
            signo.color = oro;
        }
    }

    internal void OcultarInterrogacionIA()
    {
        if (gestoDudaIA != null) gestoDudaIA.Terminar();
        if (interrogacionesIARoot != null && interrogacionesIARoot.gameObject.activeSelf)
            interrogacionesIARoot.gameObject.SetActive(false);
    }

    private Vector2 BaseInterrogacionesIA()
    {
        if (barraVida == null || !(interrogacionesIARoot.parent is RectTransform padre))
            return rotuloHabilidadOffset + Vector2.up * .65f;
        Rect rectBarra = barraVida.rect;
        Vector3 anclaMundo = barraVida.TransformPoint(new Vector3(rectBarra.center.x, rectBarra.yMax));
        Vector2 anclaLocal = padre.InverseTransformPoint(anclaMundo);
        return anclaLocal - padre.rect.center + Vector2.up * 1.18f;
    }

    private void AsegurarInterrogacionesIA()
    {
        if (interrogacionesIARoot != null) return;
        Transform padre = unidadCanvas != null ? unidadCanvas.transform : transform;
        var raiz = new GameObject("InterrogacionesSigilo", typeof(RectTransform), typeof(CanvasGroup));
        interrogacionesIARoot = raiz.GetComponent<RectTransform>();
        interrogacionesIARoot.SetParent(padre, false);
        interrogacionesIARoot.anchorMin = interrogacionesIARoot.anchorMax = new Vector2(.5f, .5f);
        interrogacionesIARoot.sizeDelta = new Vector2(5.8f, 3.4f);
        interrogacionesIAAlpha = raiz.GetComponent<CanvasGroup>();
        interrogacionesIAAlpha.interactable = false;
        interrogacionesIAAlpha.blocksRaycasts = false;
        lienzoDudaIA = padre.GetComponentInParent<Canvas>();
        for (int i = 0; i < interrogacionesIA.Length; i++)
        {
            var go = new GameObject("Interrogacion_" + (i + 1), typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(interrogacionesIARoot, false);
            var signo = go.GetComponent<TextMeshProUGUI>();
            ConfigurarTextoRotuloHabilidadIA(signo);
            signo.enableAutoSizing = false;
            signo.fontSize = i == 1 ? 3.51f : 3.22f;
            signo.text = "?";
            signo.rectTransform.anchorMin = signo.rectTransform.anchorMax = new Vector2(.5f, .5f);
            signo.rectTransform.sizeDelta = new Vector2(2.6f, 3.35f);
            interrogacionesIA[i] = signo;
        }
        raiz.SetActive(false);
    }

    // El rótulo no utiliza un panel opaco y no tapa al siguiente combatiente
    // de la fila. Si falta sitio, busca otra posición cercana y baja a dos.
    private void BuscarEspacioInterrogacionesIA(Vector2 origen)
    {
        var batalla = BattleManager.Instance;
        offsetSeguroDudaIA = Vector2.zero;
        cantidadDudaIA = 3;
        if (batalla == null || batalla.lUnidadesTotal == null || lienzoDudaIA == null) return;
        Camera camara = UIEstadoCuadro.CamaraHover(lienzoDudaIA);
        RectTransform padre = interrogacionesIARoot.parent as RectTransform;
        if (padre == null || (camara == null && lienzoDudaIA.renderMode != RenderMode.ScreenSpaceOverlay)) return;
        Vector2 anclaLocal = padre.rect.center + origen;
        Vector2 anclaPantalla = RectTransformUtility.WorldToScreenPoint(camara,padre.TransformPoint(anclaLocal));
        Vector2 derechaPantalla = RectTransformUtility.WorldToScreenPoint(camara,padre.TransformPoint(anclaLocal+Vector2.right));
        direccionLetraDudaIA = derechaPantalla.x < anclaPantalla.x ? -1f : 1f;
        float anchoBarraPx = 32f;
        if (barraVida != null)
        {
            Rect bar = barraVida.rect;
            Vector2 izq = RectTransformUtility.WorldToScreenPoint(camara,barraVida.TransformPoint(new Vector3(bar.xMin,bar.center.y)));
            Vector2 der = RectTransformUtility.WorldToScreenPoint(camara,barraVida.TransformPoint(new Vector3(bar.xMax,bar.center.y)));
            anchoBarraPx = Mathf.Max(22f, Vector2.Distance(izq,der));
        }
        float ladoTablero = anclaPantalla.x >= (camara != null ? camara.pixelRect.center.x : Screen.width*.5f) ? 1f : -1f;
        for (int cantidad = 3; cantidad >= 2; cantidad--)
        for (int opcion = 0; opcion < (cantidad == 3 ? 7 : 13); opcion++)
        {
            float signo = (opcion & 1) == 0 ? -ladoTablero : ladoTablero;
            Vector2 desvio = opcion == 0 ? Vector2.zero
                : opcion == 1 ? Vector2.up * anchoBarraPx * .23f
                : opcion <= 3 ? new Vector2(signo*.40f,.09f)*anchoBarraPx
                : opcion <= 5 ? new Vector2(signo*.73f,.12f)*anchoBarraPx
                : opcion == 6 ? Vector2.up * anchoBarraPx * .45f
                : opcion <= 8 ? new Vector2(signo*1.00f,.10f)*anchoBarraPx
                : opcion <= 10 ? new Vector2(signo*1.32f,.20f)*anchoBarraPx
                : new Vector2(signo*1.58f,.06f)*anchoBarraPx;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    padre, anclaPantalla + desvio, camara, out Vector2 punto)) continue;
            Vector2 ajuste = punto - anclaLocal;
            Vector2 tam = new Vector2(cantidad == 3 ? 2.65f : 1.91f, 1.53f);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camara,padre.TransformPoint(punto-tam));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camara,padre.TransformPoint(punto+tam));
            var caja = Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
            Rect visor = camara != null ? camara.pixelRect : new Rect(0,0,Screen.width,Screen.height);
            if (caja.xMin < visor.xMin+5f || caja.yMin < visor.yMin+5f ||
                caja.xMax > visor.xMax-5f || caja.yMax > visor.yMax-5f) continue;
            bool libre = true;
            foreach (Unidad otra in batalla.lUnidadesTotal)
            {
                if (otra == null || otra == unidadCacheada || otra.HP_actual <= 0f || otra.uImage == null ||
                    !otra.uImage.isActiveAndEnabled || otra.EstaOcultoVisualmenteParaJugador()) continue;
                otra.uImage.rectTransform.GetWorldCorners(esquinasDudaIA);
                Vector2 minimo = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
                Vector2 maximo = new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                foreach (Vector3 esquina in esquinasDudaIA)
                {
                    Vector2 p = RectTransformUtility.WorldToScreenPoint(camara,esquina);
                    minimo = Vector2.Min(minimo,p); maximo = Vector2.Max(maximo,p);
                }
                // Recortar un poco el ancho vacío, pero no la altura: un
                // treant detrás tiene ramas y tronco cerca de los extremos.
                float margenX = (maximo.x-minimo.x)*.22f;
                float aireY = Mathf.Max(3f,(maximo.y-minimo.y)*.025f);
                if (!caja.Overlaps(Rect.MinMaxRect(minimo.x+margenX,minimo.y-aireY,maximo.x-margenX,maximo.y+aireY))) continue;
                libre = false;
                break;
            }
            if (!libre) continue;
            offsetSeguroDudaIA = ajuste;
            cantidadDudaIA = cantidad;
            return;
        }
        // No atribuir los signos al combatiente vecino si no hay espacio.
        // El gesto de cabeza se conserva y la próxima revisión vuelve a intentar.
        cantidadDudaIA = 0;
    }

    private bool PrepararRotuloIA(string texto, Color color)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        AsegurarRotuloHabilidadIA();
        if (rotuloHabilidadRoot == null || txtRotuloHabilidadIA == null || canvasGroupRotuloHabilidadIA == null)
        {
            return false;
        }

        if (rotuloHabilidadCoroutine != null)
        {
            StopCoroutine(rotuloHabilidadCoroutine);
            rotuloHabilidadCoroutine = null;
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
        return true;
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
            TipografiaInterfaz.Asignar(texto, TipografiaInterfaz.Datos);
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
                fuenteTextoProbabilidad = TipografiaInterfaz.Datos ?? Resources.Load<TMP_FontAsset>(RutaFuenteTextoFlotanteDanio);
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
      if (scUnidadMostrada.estado_silenciado > 0)
      {
         GameObject tarjetaSilencio = Instantiate(casillaEstadoPrefab, contenedorCasillasEstados.transform);
         tarjetaSilencio.GetComponent<UIEstadoCuadro>().RepresentarEstado(Estados.IconoSilenciado, scUnidadMostrada.estado_silenciado, true);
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


