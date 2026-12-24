using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using System;
using Unity.VisualScripting;
using TMPro;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using Stopwatch = System.Diagnostics.Stopwatch;



public class BattleManager : MonoBehaviour
{
  private const string TooltipObstaculoId = "combate_obstaculo";
  private const string TooltipEscapeId = "combate_escape";
  private const string TooltipHostilSinObjetivosId = "combate_hostil_sin_objetivos";
  private static bool aplicacionCerrandose;
  private readonly Dictionary<Casilla, EstadoVisualCasillaPreview> estadosPreviewHoverHostil = new Dictionary<Casilla, EstadoVisualCasillaPreview>();
  private readonly HashSet<Casilla> casillasPreviewHoverHostil = new HashSet<Casilla>();
  private readonly List<Unidad> unidadesPosiblesPreviewHoverHostil = new List<Unidad>();
  private readonly List<Obstaculo> obstaculosPosiblesPreviewHoverHostil = new List<Obstaculo>();
  private Casilla casillaOrigenPreviewHoverHostil;
  private bool previewHoverMeleeGenericoActivo;
  private GameObject fantasmaPreviewHoverHostil;
  private Image imagenFantasmaPreviewHoverHostil;
  private Canvas canvasFantasmaPreviewHoverHostil;
  private readonly Dictionary<Casilla, EstadoVisualCasillaPreview> estadosAmenazaMeleeIA = new Dictionary<Casilla, EstadoVisualCasillaPreview>();
  private readonly HashSet<Casilla> casillasRojasAmenazaMeleeIA = new HashSet<Casilla>();
  private readonly HashSet<Casilla> casillasNegrasAmenazaMeleeIA = new HashSet<Casilla>();
  private readonly Dictionary<Renderer, MaterialPropertyBlock> propiedadesVisualesAmenazaMeleeIA = new Dictionary<Renderer, MaterialPropertyBlock>();
  private readonly Dictionary<GameObject, bool> estadosVisualesMovimientoAmenazaMeleeIA = new Dictionary<GameObject, bool>();
  private readonly Dictionary<Transform, EstadoTransformAmenazaMeleeIA> transformsFlechasAmenazaMeleeIA = new Dictionary<Transform, EstadoTransformAmenazaMeleeIA>();
  private Unidad unidadAmenazaMeleeIA;
  private Casilla origenAmenazaMeleeIA;
  private Unidad unidadAmenazaMeleeIASuprimida;

  [Header("Ajustes visuales de batalla")]
  [SerializeField] public float TAMANIO_UNIDADES = 1f;
  [Header("Compensacion de perspectiva")]
  [SerializeField] private bool compensarPerspectivaPorPosY = true;
  [SerializeField] private float escalaUnidadBaseEnY1 = 1f;
  [SerializeField] private float escalaUnidadPorPasoY = 0.12f;
  [SerializeField] private float escalaUnidadMaximaPorPosY = 1.35f;
  [Header("Debug mouse")]
  [SerializeField] private KeyCode teclaDebugBajoMouse = KeyCode.F10;
  [SerializeField] private int maxHitsDebugBajoMouse = 12;

  public TutorialCombate scTutorialCombate;

  [SerializeField] public Image retratoPers;
  [SerializeField] private TextMeshProUGUI nombrePersonaje;
  public GameObject prefabUnidad;
  public GameObject prefabUnidadCaballero;
  public GameObject prefabUnidadExplorador;
  public GameObject prefabUnidadPurificadora;
  public GameObject prefabUnidadAcechador;
  public GameObject prefabUnidadCanalizador;
  public GameObject prefabUnidadDuelista;
  public GameObject prefabUnidadAlabardero; // si queda vacio se carga Resources/Alabardero/UnidadAlabardero

  public GameObject ObtenerPrefabUnidadAlabardero()
  {
    if (prefabUnidadAlabardero == null)
    {
      prefabUnidadAlabardero = Resources.Load<GameObject>("Alabardero/UnidadAlabardero");
    }
    return prefabUnidadAlabardero;
  }
  public GameObject prefabOstaculo;
  public GameObject prefabUnidadEnemiga;

  public ContenedorPrefabs contenedorPrefabs;

  public static BattleManager Instance { get; private set; }
  public BattleIntroController ControladorIntroBatalla { get; private set; }
  public bool IntroBatallaActiva => ControladorIntroBatalla != null && ControladorIntroBatalla.IntroActiva;
  public int RondaNro;
  public Unidad unidadActiva;
  // Silencia logs de combate durante preparación (buffs/estados iniciales)
  public bool silenciarLogCombate = false;

  public GameObject PantallaNegraAcciones;

  public LadoManager ladoA; //Enemigo
  public LadoManager ladoB; //Jugador
  private int tipoEmboscadaOrdenIniciativa = 0;

  public List<Unidad> lUnidadesTotal = new List<Unidad>();
  public List<Casilla> lCasillasTotal = new List<Casilla>();
  private bool vistaTacticaActiva;
  public bool VistaTacticaActiva => vistaTacticaActiva;
  private bool vistaCombateExtendida;
  public bool VistaCombateCompacta => isActiveAndEnabled && !vistaCombateExtendida;
  public bool VistaCombateExtendida => isActiveAndEnabled && vistaCombateExtendida;
  private readonly List<UnidadCanvas.FilaEstadosPantalla> filasEstadosPantalla = new List<UnidadCanvas.FilaEstadosPantalla>();
  private TextMeshProUGUI textoModoCombate;
  private Coroutine avisoModoCombate;

  private List<Unidad> _lUnidadesPosiblesHabilidadActiva = new List<Unidad>();
  public List<Unidad> lUnidadesPosiblesHabilidadActiva
  {
    get => _lUnidadesPosiblesHabilidadActiva;
    set
    {
      _lUnidadesPosiblesHabilidadActiva = value ?? new List<Unidad>();
      ActualizarVisibilidadBarrasVidaObjetivos();
    }
  }
  public List<Obstaculo> lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>();
  private readonly HashSet<Unidad> unidadesObjetivoValidoBarraVida = new HashSet<Unidad>();
  private readonly HashSet<Unidad> unidadesConFadeHoverObjetivoHabilidad = new HashSet<Unidad>();
  private const int ColumnaFrontalBotonObjetivo = 3;
  private const float AlphaGrupoBotonObjetivo = 0.20f;
  private Unidad unidadHoverBotonObjetivo;
  private HashSet<Unidad> unidadesConFadeGrupoBotonObjetivo = new HashSet<Unidad>();
  private HashSet<Unidad> bufferFadeGrupoBotonObjetivo = new HashSet<Unidad>();
  private readonly HashSet<Unidad> unidadesConFadeAliadoDebajoUnidadActivaFrontal = new HashSet<Unidad>();
  private readonly HashSet<Unidad> nuevasConFadeAliadoDebajoBuffer = new HashSet<Unidad>();
  public event EventHandler OnRondaNueva;
  public event EventHandler OnTurnoNuevo;
  public event Action<float> OnValourGlobalAliadosCambiado;

  private const float UmbralValourMuyAlto = 90f;
  private const float UmbralValourAlto = 70f;
  private const float UmbralValourBajo = 40f;
  private const float UmbralValourMuyBajo = 15f;
  private const float ValourGlobalBasePct = 50f;
  private const float ValourGlobalPctPorPuntoPromedio = 8f;
  private const float TimeScaleNormal = 1f;
  private const float TimeScaleModoRapido = 1.35f;
  private const int DcValourBase = 15;
  private const int DcValourMin = 8;
  private const int DcValourMax = 22;
  private const int MaxHuidasMoralPorRonda = 1;
  private const float DelayFinBatallaTrasHuidaMoral = 2f;
  private int huidasMoralEstaRonda = 0;
  private Coroutine finBatallaTrasHuidaMoralRoutine;
  private float ultimoValourGlobalAliadosPct = -1f;
  [SerializeField, Range(0f, 1f)] private float alphaHoverObjetivoNoAfectado = 0.35f;
  [SerializeField, Range(0f, 1f)] private float alphaAliadoDebajoUnidadActivaFrontal = 0.35f;


  public UIBotonesHabilidades scUIBotonesHab;
  public UIContadorAP scUIContadorAP;
  public UIBarraOrdenTurno scUIBarraOrdenTurno;
  public UIInfoChar scUIInfoChar;
  [Header("Banter")]
  [SerializeField] private GameObject prefabBanter;


  public GameObject botonConsumibleA;
  public GameObject botonConsumibleB;

  public GameObject UICanvasTurnoJugador;
  public GameObject UICanvasTurnoAI;

  public GameObject UIGOPasarTurno;
  public GameObject UIGOEsforzar;
  public GameObject SeparadorAliados;
  public GameObject SeparadorEnemigos;
  public Image widgetClima;
  public GameObject climaTooltip;
  public TextMeshProUGUI textClimaTooltip;
  [Header("Tooltip Valour Global")]
  public GameObject tooltipValorES;
  public GameObject tooltipValorEN;
  public GameObject tooltipValorPO;
  public GameObject tooltipValorCH;
  [SerializeField] private float tooltipValorHoverDelay = 0.25f;
  private const float MargenHoverUnidadPixeles = 12f;
  public TextMeshProUGUI rondaText;
  public TextMeshProUGUI apDisponible;

  public GameObject txtSeleccionaobj;
  public bool bOcupado; //Variable de control de flujo de batalla

  public GameObject nocheLienzo;
  private Coroutine coroutineTooltipValorDelay;
  private bool tooltipValorHoverActivo;
  internal bool PunteroSobreValentia => tooltipValorHoverActivo;
  private Unidad unidadHoverBajoMouse;
  private Unidad unidadMarcadaHoverObjetivoHabilidad;
  private bool poseTurnoActivoMarcadaPorSeleccion;
  private bool redirigiendoClickUnidadCentralizado;
  private int frameUltimoClickUnidadCentralizado = -1;
  private GameObject panelSuperiorIntroBatalla;
  private bool panelSuperiorActivoAntesIntro;
  private bool textoRondaActivoAntesIntro;
  private bool uiSuperiorOcultaPorIntro;
  private Coroutine fadeUISuperiorIntroRoutine;
  private const float DuracionFadeUISuperiorIntro = 0.22f;

  public GameObject panelhabizquierda;
  public GameObject panelhabderecha;
  private Habilidad habilidadPanelDescripcionFijada;
  private GameObject panelDescripcionHabilidadVisible;
  private readonly Dictionary<GameObject, float> anchoBasePanelDescripcion = new Dictionary<GameObject, float>();
  private const float MargenInferiorPanelDescripcion = 24f;
  private readonly Dictionary<GameObject, Vector2> desplazamientoPanelDescripcion = new Dictionary<GameObject, Vector2>();
  private UbicadorPanelesBatalla.Lugar lugarPanelDescripcion;
  private Habilidad habilidadUltimoLugarPanel;
  private bool descripcionSobreIcono;
  internal GameObject PanelDescripcionHabilidadActual =>
    panelhabizquierda != null && panelhabizquierda.activeInHierarchy ? panelhabizquierda
    : PanelDescripcionHabilidadDerechoVisible ? panelhabderecha : null;
  // El diálogo sólo cede el lugar al panel lateral, no a la ayuda de la barra inferior.
  public bool PanelDescripcionHabilidadIzquierdoVisible =>
    !descripcionSobreIcono && panelhabizquierda != null && panelhabizquierda.activeInHierarchy;
  public bool PanelDescripcionHabilidadDerechoVisible =>
    panelhabderecha != null && panelhabderecha.activeInHierarchy;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  private static void ResetearEstadoEstaticoCombate()
  {
    Instance = null;
    aplicacionCerrandose = false;
  }
  private readonly Dictionary<int, Vector3> escalaBaseUnidadesBatalla = new Dictionary<int, Vector3>();
  private readonly List<RaycastResult> resultadosRaycastUnidadBajoMouse = new List<RaycastResult>();

  private struct EstadoVisualCasillaPreview
  {
    public bool capaAzulActiva;
    public bool capaRojaActiva;
    public bool capaNegraActiva;
    public bool meshRendererActivo;
    public bool marcaMeleeAtraviesaActiva;
  }

  private struct EstadoTransformAmenazaMeleeIA
  {
    public Quaternion rotacionLocal;
    public Vector3 escalaLocal;
  }

  private void OnValidate()
  {
    if (!Application.isPlaying)
    {
      return;
    }

    AplicarTamanioUnidadesEnBatalla();
  }

  public float ObtenerMultiplicadorEscalaPerspectivaUnidad(int posY)
  {
    if (!compensarPerspectivaPorPosY)
    {
      return 1f;
    }

    float multiplicador = escalaUnidadBaseEnY1 + (Mathf.Max(0, posY - 1) * escalaUnidadPorPasoY);
    return Mathf.Min(multiplicador, escalaUnidadMaximaPorPosY);
  }

  public void RefrescarVfxClimaCalor(bool activo)
  {
    Canvas canvasObjetivo = null;
    if (widgetClima != null && widgetClima.canvas != null)
    {
      canvasObjetivo = widgetClima.canvas.rootCanvas != null ? widgetClima.canvas.rootCanvas : widgetClima.canvas;
    }
    else
    {
      canvasObjetivo = GetComponentInChildren<Canvas>(true);
    }

    HeatWaveScreenEffect heatWaveEffect = HeatWaveScreenEffect.Ensure(canvasObjetivo);
    if (heatWaveEffect != null)
    {
      heatWaveEffect.SetEffectActive(false);
    }
  }

  public void SetClimaUIVisible(bool visible)
  {
    if (widgetClima != null)
    {
      widgetClima.gameObject.SetActive(visible);
    }

    if (!visible && climaTooltip != null)
    {
      UIFadeSlideUtility.Hide(climaTooltip);
    }
  }

  private void Awake()
  {
    if (Instance != null)
    {
      Destroy(gameObject);
      return;
    }

    aplicacionCerrandose = false;
    Instance = this;
    tiltCamaraSeleccionHabilidadActivo = true;
  }

  private void OnApplicationQuit()
  {
    aplicacionCerrandose = true;
    CancelarCambioEstadoPausaDelay();
  }

  private void OnDisable()
  {
    ActualizarMarcadoHoverObstaculo(null);
    VinetaBatalla.LimpiarProvocacion(this);
    if (tooltipValorHoverActivo)
    {
      CerrarTooltipValor();
    }
    if (avisoModoCombate != null)
    {
      StopCoroutine(avisoModoCombate);
      avisoModoCombate = null;
    }
    if (textoModoCombate != null)
      UIFadeSlideUtility.HideImmediate(textoModoCombate.gameObject);

    ActualizarFadeGrupoBotonObjetivo(null, null);
  }

  private void OnDestroy()
  {
    if (Instance != this)
    {
      return;
    }

    pausaPorLogActiva = false;
    pausaManualCombateActiva = false;
    pausaTooltipTutorialActiva = false;
    ultimaVisibilidadLogActiva = false;
    CancelarCambioEstadoPausaDelay();
    AplicarEscalaTiempoCombate();
    Instance = null;
  }

  public BattleIntroController ObtenerOCrearControladorIntroBatalla()
  {
    if (ControladorIntroBatalla == null)
    {
      ControladorIntroBatalla = GetComponent<BattleIntroController>();
      if (ControladorIntroBatalla == null)
      {
        ControladorIntroBatalla = gameObject.AddComponent<BattleIntroController>();
      }
    }

    ControladorIntroBatalla.Inicializar(this);
    return ControladorIntroBatalla;
  }

  public void PrepararUIParaIntroBatalla()
  {
    if (!uiSuperiorOcultaPorIntro)
    {
      FinalizarFadeUISuperiorInmediato();
      panelSuperiorIntroBatalla = ObtenerPanelSuperiorBatalla();
      panelSuperiorActivoAntesIntro = panelSuperiorIntroBatalla != null && panelSuperiorIntroBatalla.activeSelf;
      textoRondaActivoAntesIntro = rondaText != null && rondaText.gameObject.activeSelf;

      panelSuperiorIntroBatalla?.SetActive(false);
      if (rondaText != null)
      {
        rondaText.gameObject.SetActive(false);
      }
      uiSuperiorOcultaPorIntro = true;
    }

    if (UICanvasTurnoJugador != null)
    {
      UICanvasTurnoJugador.SetActive(false);
    }

    if (UICanvasTurnoAI != null)
    {
      for (int i = 0; i < UICanvasTurnoAI.transform.childCount; i++)
      {
        UICanvasTurnoAI.transform.GetChild(i).gameObject.SetActive(false);
      }
    }

    if (UIGOPasarTurno != null)
    {
      UIGOPasarTurno.SetActive(false);
    }

    scUIBotonesHab?.UIDesactivarBotones();
  }

  private GameObject ObtenerPanelSuperiorBatalla()
  {
    Transform canvasBatalla = rondaText != null ? rondaText.transform.parent : null;
    Transform candidato = scUIBarraOrdenTurno != null ? scUIBarraOrdenTurno.transform : null;
    while (candidato != null && candidato.parent != null && candidato.parent != canvasBatalla)
    {
      candidato = candidato.parent;
    }

    if (candidato != null && candidato.parent == canvasBatalla)
    {
      return candidato.gameObject;
    }

    return canvasBatalla != null ? canvasBatalla.Find("imTopBar")?.gameObject : null;
  }

  private void RestaurarUISuperiorTrasIntroBatalla()
  {
    if (!uiSuperiorOcultaPorIntro)
    {
      return;
    }

    if (panelSuperiorIntroBatalla != null)
    {
      panelSuperiorIntroBatalla.SetActive(panelSuperiorActivoAntesIntro);
    }
    if (rondaText != null)
    {
      rondaText.gameObject.SetActive(textoRondaActivoAntesIntro);
    }

    uiSuperiorOcultaPorIntro = false;
    IniciarFadeUISuperiorTrasIntro();
  }

  private void IniciarFadeUISuperiorTrasIntro()
  {
    List<CanvasGroup> grupos = new List<CanvasGroup>();
    if (panelSuperiorActivoAntesIntro && panelSuperiorIntroBatalla != null)
    {
      grupos.Add(ObtenerOCrearCanvasGroup(panelSuperiorIntroBatalla));
    }
    if (textoRondaActivoAntesIntro && rondaText != null)
    {
      grupos.Add(ObtenerOCrearCanvasGroup(rondaText.gameObject));
    }

    grupos.RemoveAll(grupo => grupo == null);
    if (grupos.Count < 1)
    {
      return;
    }

    for (int i = 0; i < grupos.Count; i++)
    {
      grupos[i].alpha = 0f;
    }
    fadeUISuperiorIntroRoutine = StartCoroutine(FadeUISuperiorTrasIntro(grupos));
  }

  private IEnumerator FadeUISuperiorTrasIntro(List<CanvasGroup> grupos)
  {
    float transcurrido = 0f;
    while (transcurrido < DuracionFadeUISuperiorIntro)
    {
      transcurrido += Time.unscaledDeltaTime;
      float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transcurrido / DuracionFadeUISuperiorIntro));
      for (int i = 0; i < grupos.Count; i++)
      {
        if (grupos[i] != null)
        {
          grupos[i].alpha = alpha;
        }
      }
      yield return null;
    }

    for (int i = 0; i < grupos.Count; i++)
    {
      if (grupos[i] != null)
      {
        grupos[i].alpha = 1f;
      }
    }
    fadeUISuperiorIntroRoutine = null;
  }

  private void FinalizarFadeUISuperiorInmediato()
  {
    if (fadeUISuperiorIntroRoutine != null)
    {
      StopCoroutine(fadeUISuperiorIntroRoutine);
      fadeUISuperiorIntroRoutine = null;
    }

    CanvasGroup grupoPanel = panelSuperiorIntroBatalla != null
      ? panelSuperiorIntroBatalla.GetComponent<CanvasGroup>()
      : null;
    CanvasGroup grupoRonda = rondaText != null ? rondaText.GetComponent<CanvasGroup>() : null;
    if (grupoPanel != null) { grupoPanel.alpha = 1f; }
    if (grupoRonda != null) { grupoRonda.alpha = 1f; }
  }

  private static CanvasGroup ObtenerOCrearCanvasGroup(GameObject objetivo)
  {
    if (objetivo == null)
    {
      return null;
    }

    CanvasGroup grupo = objetivo.GetComponent<CanvasGroup>();
    return grupo != null ? grupo : objetivo.AddComponent<CanvasGroup>();
  }
  public int indexTurno = 0;

  private void OnEnable()
  {
    if (finBatallaTrasHuidaMoralRoutine != null)
    {
      StopCoroutine(finBatallaTrasHuidaMoralRoutine);
    }
    finBatallaTrasHuidaMoralRoutine = null;
    BanterBattleUI.Instalar(this, prefabBanter);
  }

  private void Start()
  {
    HUDPizarraBatalla.Instalar(this);
    VinetaBatalla.Instalar(this);
    ConfigurarMicroAnimacionesUI();
    OcultarPanelDescripcionHabilidadInmediato(panelhabizquierda);
    OcultarPanelDescripcionHabilidadInmediato(panelhabderecha);

    ArmarListadeCasillastotales();
    var handicapDificultad = GetComponent<Sistema.HandicapDificultad>();
    if (handicapDificultad != null)
    {
      handicapDificultad.AplicarDificultadDesdePlayerPrefs();
    }

    RondaNro = 1;

    //OBSTACULOS---------
    #region 

    /* GameObject obst1 = Instantiate(prefabOstaculo);
     obst1.GetComponent<Obstaculo>().oName = "Roca";
     obst1.GetComponent<Obstaculo>().hpMax = 40.0f;
     obst1.GetComponent<Obstaculo>().iDureza = 4.0f;
     obst1.GetComponent<Obstaculo>().bPermiteAtacarDetras = true;
     ladoA.c3x5.PonerObjetoEnCasilla(obst1); //Asi se posicionan

     GameObject obst2 = Instantiate(prefabOstaculo);
     obst2.GetComponent<Obstaculo>().oName = "Roca";
     obst2.GetComponent<Obstaculo>().hpMax = 40.0f;
     obst2.GetComponent<Obstaculo>().iDureza = 4.0f;
     obst2.GetComponent<Obstaculo>().bPermiteAtacarDetras = true;
     ladoA.c3x4.PonerObjetoEnCasilla(obst2); //Asi se posicionan

     GameObject obst3 = Instantiate(prefabOstaculo);
     obst3.GetComponent<Obstaculo>().oName = "Roca";
     obst3.GetComponent<Obstaculo>().hpMax = 40.0f;
     obst3.GetComponent<Obstaculo>().iDureza = 4.0f;
     obst3.GetComponent<Obstaculo>().bPermiteAtacarDetras = true;
     ladoA.c3x3.PonerObjetoEnCasilla(obst3); //Asi se posicionan

    /* GameObject obst4 = Instantiate(prefabOstaculo);
     obst4.GetComponent<Obstaculo>().oName = "Roca";
     obst4.GetComponent<Obstaculo>().hpMax = 40.0f;
     obst4.GetComponent<Obstaculo>().iDureza = 4.0f;
     obst4.GetComponent<Obstaculo>().bPermiteAtacarDetras = true;
     ladoA.c3x1.PonerObjetoEnCasilla(obst4); //Asi se posicionan

     GameObject obst5 = Instantiate(prefabOstaculo);
     obst5.GetComponent<Obstaculo>().oName = "Roca";
     obst5.GetComponent<Obstaculo>().hpMax = 40.0f;
     obst5.GetComponent<Obstaculo>().iDureza = 4.0f;
     obst5.GetComponent<Obstaculo>().bPermiteAtacarDetras = true;
     ladoA.c3x2.PonerObjetoEnCasilla(obst5); //Asi se posicionan*/
    #endregion

    //UNIDADES
    /* #region 
     GameObject unidad2 = Instantiate(prefabUnidadCaballero);
     unidad2.GetComponent<ClaseCaballero>().CrearUnidad(2,"Claude",32,30,4,5,7,3,3,6,3,2,0,1,1,19,0,0,0,4,5,2); //Asi se determinan atributos
     unidad2.GetComponent<ClaseCaballero>().uImage.sprite = contenedorPrefabs.Heroe1;
     unidad2.GetComponent<ClaseCaballero>().ValentiaP_actual = 3;
     unidad2.GetComponent<ClaseCaballero>().PASIVA_Implacable = 5;
     Estados.Aplicar_Sangrado(unidad2.GetComponent<ClaseCaballero>(), 4);
     unidad2.AddComponent<Cortevertical>();
     unidad2.AddComponent<SiguesTu>(); 
     unidad2.AddComponent<HombroConHombro>();
     ladoB.c2x4.PonerObjetoEnCasilla(unidad2); //Asi se posicionan
     unidad2.GetComponent<ClaseCaballero>().ConsumibleA = Instantiate(BattleManager.Instance.contenedorPrefabs.consPocionCuracion); //Asi se ponen consumibles
     unidad2.GetComponent<Unidad>().ComienzoBatallaClase();

     GameObject unidad1 = Instantiate(prefabUnidadCaballero);
     unidad1.GetComponent<ClaseCaballero>().CrearUnidad(1,"Jonan",32,30,4,5,7,3,3,6,3,2,0,1,1,19,0,0,0,4,5,2); //Asi se determinan atributos
     unidad1.GetComponent<ClaseCaballero>().uImage.sprite = contenedorPrefabs.Heroe1;
     unidad1.GetComponent<ClaseCaballero>().ValentiaP_actual = 3;
     unidad1.GetComponent<ClaseCaballero>().PASIVA_Implacable = 4;
     unidad1.AddComponent<SiguesTu>(); 
     unidad1.AddComponent<HombroConHombro>();
     unidad1.GetComponent<HombroConHombro>().NIVEL = 5;
     unidad1.AddComponent<Cortevertical>(); 
     unidad1.AddComponent<PosturaDefensiva>();
     ladoB.c2x5.PonerObjetoEnCasilla(unidad1); //Asi se posicionan
     unidad1.GetComponent<ClaseCaballero>().ConsumibleA = Instantiate(BattleManager.Instance.contenedorPrefabs.consPocionCuracion); //Asi se ponen consumibles
     unidad1.GetComponent<Unidad>().ComienzoBatallaClase();

     GameObject unidad3 = Instantiate(prefabUnidadCaballero);
     unidad3.GetComponent<ClaseCaballero>().CrearUnidad(2,"Alan",32,30,4,5,7,3,3,6,3,2,0,1,1,19,0,0,0,4,5,2); //Asi se determinan atributos
     unidad3.GetComponent<ClaseCaballero>().uImage.sprite = contenedorPrefabs.Heroe1;
     unidad3.GetComponent<ClaseCaballero>().ValentiaP_actual = 3;
     unidad3.GetComponent<ClaseCaballero>().PASIVA_Implacable = 5;
     unidad3.AddComponent<Cortevertical>();
     unidad3.AddComponent<SiguesTu>(); 
     unidad3.AddComponent<HombroConHombro>();
     ladoB.c2x1.PonerObjetoEnCasilla(unidad3); //Asi se posicionan
     unidad3.GetComponent<ClaseCaballero>().ConsumibleA = Instantiate(BattleManager.Instance.contenedorPrefabs.consPocionCuracion); //Asi se ponen consumibles
     unidad3.GetComponent<Unidad>().ComienzoBatallaClase();

  /*   GameObject aliado = Instantiate(prefabUnidad);
     aliado.GetComponent<Unidad>().CrearUnidad(2,"Peter",62,4,4,5,2,2,5,2,5,3,2,0,1,16,0,10,1,8,2,2);
     aliado.GetComponent<Unidad>().uImage.sprite = contenedorPrefabs.Heroe1;
     aliado.GetComponent<Unidad>().estado_veneno = 3;
     aliado.GetComponent<Unidad>().estado_sangrado = 3;
     aliado.AddComponent<AtaqueBasico>();
     aliado.AddComponent<BoladeFuego>();
     ladoB.c3x1.PonerObjetoEnCasilla(aliado);*/


    /*

        GameObject unidad4 = Instantiate(prefabUnidadEnemiga);
        unidad4.GetComponent<Unidad>().CrearUnidad(4,"Goblin 1",20,2,2,3,2,2,5,1,2,4,2,2,4,10,0,0,2,3,2,1);
        unidad4.GetComponent<Unidad>().uImage.sprite = contenedorPrefabs.Goblin1;
        unidad4.AddComponent<IAPatada>();
        unidad4.GetComponent<IAPatada>().pPrioridad = 1;
        ladoA.c2x4.PonerObjetoEnCasilla(unidad4);

        GameObject unidad5 = Instantiate(prefabUnidadEnemiga);
        unidad5.GetComponent<Unidad>().CrearUnidad(4,"Goblin 2",20,2,2,3,2,2,5,1,2,4,2,2,4,10,0,0,2,3,2,1);
        unidad5.GetComponent<Unidad>().uImage.sprite = contenedorPrefabs.Goblin1;
        unidad5.AddComponent<IAPatada>();
        unidad5.GetComponent<IAPatada>().pPrioridad = 1;
        ladoA.c1x4.PonerObjetoEnCasilla(unidad5);

        GameObject unidad6 = Instantiate(prefabUnidadEnemiga);
        unidad6.GetComponent<Unidad>().CrearUnidad(4,"Goblin 3",20,2,2,3,2,2,5,1,2,4,2,2,4,10,0,0,2,3,2,1);
        unidad6.GetComponent<Unidad>().uImage.sprite = contenedorPrefabs.Goblin1;
        unidad6.AddComponent<IAPatada>();
        unidad6.GetComponent<IAPatada>().pPrioridad = 1;
        ladoA.c3x4.PonerObjetoEnCasilla(unidad6);

        #endregion*/

    //TRAMPAS
    /* #region 
     TrampaFuego trmp = ladoB.c2x3.gameObject.AddComponent<TrampaFuego>();
     trmp.Inicializar();
      TrampaFuego trmp1 = ladoA.c2x5.gameObject.AddComponent<TrampaFuego>();
     trmp1.Inicializar();
      TrampaFuego trmp2 = ladoA.c2x3.gameObject.AddComponent<TrampaFuego>();
     trmp2.Inicializar();
      TrampaFuego trmp3 = ladoA.c2x4.gameObject.AddComponent<TrampaFuego>();
     trmp3.Inicializar();
     #endregion*/

    ReordenarTodoPorY();
    AplicarTamanioUnidadesEnBatalla();
    ActualizarAliadosRefUI();
    //  RondaNueva();

  }

  public void AplicarTamanioUnidadBatalla(Unidad unidad)
  {
    if (unidad == null)
    {
      return;
    }

    int id = unidad.GetInstanceID();
    if (!escalaBaseUnidadesBatalla.ContainsKey(id))
    {
      escalaBaseUnidadesBatalla[id] = unidad.transform.localScale;
    }

    float multiplicador = Mathf.Max(0.01f, TAMANIO_UNIDADES);
    unidad.transform.localScale = escalaBaseUnidadesBatalla[id] * multiplicador;
    unidad.CasillaPosicion?.AplicarEscalaPerspectivaUnidad(unidad.gameObject);
  }

  private void AplicarTamanioUnidadesEnBatalla()
  {
    if (lUnidadesTotal != null)
    {
      foreach (Unidad unidad in lUnidadesTotal)
      {
        AplicarTamanioUnidadBatalla(unidad);
      }
    }

    if (lCasillasTotal == null)
    {
      return;
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null || casilla.Presente == null)
      {
        continue;
      }

      Unidad unidad = casilla.Presente.GetComponent<Unidad>();
      AplicarTamanioUnidadBatalla(unidad);
    }
  }

  private void ConfigurarMicroAnimacionesUI()
  {
    ultimaVisibilidadLogActiva = goLog != null && goLog.activeInHierarchy;

    if (goLog != null)
    {
      UIFadeSlide animLog = UIFadeSlideUtility.Ensure(goLog);
      if (animLog != null)
      {
        animLog.SetDurations(0.16f, 0.14f);
        animLog.SetOffsets(new Vector2(0f, -16f), new Vector2(0f, -8f));
        animLog.SetFollowMouse(false, Vector2.zero);
      }
    }

    if (climaTooltip != null)
    {
      UIFadeSlide animClima = UIFadeSlideUtility.Ensure(climaTooltip);
      if (animClima != null)
      {
        animClima.SetDurations(0.14f, 0.12f);
        animClima.SetOffsets(new Vector2(0f, -10f), new Vector2(0f, -6f));
        animClima.SetFollowMouse(false, Vector2.zero);
      }
    }

    ConfigurarAnimTooltipValour(tooltipValorES);
    ConfigurarAnimTooltipValour(tooltipValorEN);
    ConfigurarAnimTooltipValour(tooltipValorPO);
    ConfigurarAnimTooltipValour(tooltipValorCH);
  }

  private void ConfigurarAnimTooltipValour(GameObject tooltip)
  {
    if (tooltip == null) { return; }

    UIFadeSlide anim = UIFadeSlideUtility.Ensure(tooltip);
    if (anim != null)
    {
      anim.SetDurations(0.2f, 0.16f);
      anim.SetOffsets(new Vector2(0f, -6f), new Vector2(0f, -4f));
      anim.SetFollowMouse(false, Vector2.zero);
    }
  }

  public bool TryMostrarPanelDescripcionHabilidad(Habilidad habilidad, bool fijar)
  {
    return TryMostrarPanelDescripcionHabilidad(habilidad, fijar, null);
  }

  internal bool TryMostrarPanelDescripcionHabilidad(Habilidad habilidad, bool fijar, RectTransform origen)
  {
    if (habilidad == null)
    {
      return false;
    }

    if (habilidadPanelDescripcionFijada != null && habilidadPanelDescripcionFijada != habilidad && !fijar)
    {
      return true;
    }

    if (panelhabizquierda == null || panelhabderecha == null)
    {
      return false;
    }

    habilidad.ActualizarDescripcion();

    TMP_SpriteAsset spriteAsset = SpriteAssetCombate;
    if (spriteAsset != null)
    {
      TextoIconosCombate.NormalizarSpriteAsset(spriteAsset);
    }

    if (fijar || habilidadPanelDescripcionFijada != null) origen = null;
    GameObject panel = UbicarPanelDescripcionHabilidad(habilidad, spriteAsset, origen);
    TextMeshProUGUI texto = panel.GetComponent<TooltipFolioCombate>()?.Controlador;
    if (texto == null)
    {
      return false;
    }

    TerminoHoverDetector.AsegurarEn(texto, habilidad, () => TryMostrarPanelDescripcionHabilidad(habilidad, habilidadPanelDescripcionFijada == habilidad, origen));

    GameObject otroPanel = panel == panelhabderecha ? panelhabizquierda : panelhabderecha;
    if (otroPanel != null && otroPanel != panel)
    {
      OcultarPanelDescripcionHabilidadInmediato(otroPanel);
    }

    panelDescripcionHabilidadVisible = panel;
    panel.SetActive(true);
    scUIInfoChar?.RefrescarSegunEstadoActual();

    if (PanelDescripcionHabilidadIzquierdoVisible)
    {
      BanterBattleUI.CancelarPorPanelHabilidad();
    }

    if (fijar)
    {
      habilidadPanelDescripcionFijada = habilidad;
    }

    return true;
  }

  // Elige lado y altura segun donde estan quien la usa, los objetivos y el resto (ver UbicadorPanelesBatalla).
  // El puntero conserva la descripción de campaña sobre su icono. Al fijarla se liberan los objetivos.
  private GameObject UbicarPanelDescripcionHabilidad(Habilidad habilidad, TMP_SpriteAsset spriteAsset, RectTransform origen)
  {
    PrepararPanelDescripcionHabilidad(panelhabizquierda, habilidad, spriteAsset);
    PrepararPanelDescripcionHabilidad(panelhabderecha, habilidad, spriteAsset);
    Canvas.ForceUpdateCanvases();

    RectTransform izquierdo = panelhabizquierda.transform as RectTransform;
    float escalaPantalla = izquierdo.lossyScale.y;
    Vector3 esquinaSuperior = izquierdo.TransformPoint(new Vector3(izquierdo.rect.xMin, izquierdo.rect.yMax));
    Vector2 tamano = Vector2.Scale(izquierdo.rect.size, izquierdo.lossyScale);

    descripcionSobreIcono = false;
    if (origen != null && TryGetComponent(out HUDPizarraBatalla hud) &&
        hud.IntentarAnclarAyuda(origen, izquierdo, out Vector2 desplazamiento))
    {
      if (!IntersecaAccesoRegistro(izquierdo, out _))
      {
        descripcionSobreIcono = true;
        desplazamientoPanelDescripcion[panelhabizquierda] = desplazamiento;
        return panelhabizquierda;
      }
      // Si una solapa intercepta el hover, usar el posicionador de los lados
      // en vez de superponer dos superficies interactivas.
      izquierdo.anchoredPosition -= desplazamiento;
    }

    UbicadorPanelesBatalla.PrepararParaHabilidad(this, habilidad);
    UbicadorPanelesBatalla.Lugar? anterior = habilidadUltimoLugarPanel == habilidad
      ? lugarPanelDescripcion : (UbicadorPanelesBatalla.Lugar?)null;
    // Hostil: los objetivos estan enfrente, el panel va del lado propio. De apoyo: al reves.
    bool ladoHabitualDerecho = !habilidad.esHostil;
    lugarPanelDescripcion = UbicadorPanelesBatalla.Elegir(tamano, Mathf.Max(0f, esquinaSuperior.x),
      Screen.height - esquinaSuperior.y, MargenInferiorPanelDescripcion * escalaPantalla, ladoHabitualDerecho, anterior);
    habilidadUltimoLugarPanel = habilidad;

    GameObject panel = lugarPanelDescripcion.derecha ? panelhabderecha : panelhabizquierda;
    RectTransform rect = panel.transform as RectTransform;
    float superior = rect.TransformPoint(new Vector3(0f, rect.rect.yMax)).y;
    float bajadaLocal = (superior - esquinaSuperior.y + lugarPanelDescripcion.bajada) / Mathf.Max(0.0001f, rect.parent.lossyScale.y);
    Vector2 ajuste = Vector2.down * bajadaLocal;
    if (!lugarPanelDescripcion.derecha && scTutorialCombate && scTutorialCombate.tutorialCombateActivo)
    {
      // Reservar el borde de la pestaña del registro cuando la ayuda llega a media pantalla.
      float borde = superior - tamano.y - bajadaLocal * rect.parent.lossyScale.y;
      if (borde < Screen.height * .56f)
        ajuste.x = Mathf.Max(0,Screen.width * .044f - esquinaSuperior.x) / Mathf.Max(.0001f,rect.parent.lossyScale.x);
    }
    rect.anchoredPosition += ajuste;
    if (!lugarPanelDescripcion.derecha && IntersecaAccesoRegistro(rect, out float bordeRegistro)
      && bordeRegistro + CajaFolioEnPantalla(rect).width + 8f < Screen.width)
    {
      float salto = Mathf.Max(0, bordeRegistro + 8f - CajaFolioEnPantalla(rect).xMin) / Mathf.Max(.0001f, rect.parent.lossyScale.x);
      rect.anchoredPosition += Vector2.right * salto;
      ajuste.x += salto;
    }
    desplazamientoPanelDescripcion[panel] = ajuste;
    return panel;
  }

  private bool IntersecaAccesoRegistro(RectTransform tooltip, out float borde)
  {
    borde = 0;
    if (!UbicadorPanelesBatalla.TryRectPantalla(AnclaLogCombate, out Rect log)) return false;
    Rect caja = CajaFolioEnPantalla(tooltip);
    // El ancla puede abarcar el registro abierto; reservamos sólo la franja
    // lateral que ocupa su acceso, no toda la página.
    borde = Mathf.Min(log.xMax, Screen.width * .085f);
    log.xMax = borde;
    return log.width > 0 && caja.Overlaps(log);
  }

  private static Rect CajaFolioEnPantalla(RectTransform panel)
  {
    // El tooltip se posiciona antes de activarse; sus puntos siguen siendo válidos.
    Canvas canvas = panel.GetComponentInParent<Canvas>(true);
    Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, panel.TransformPoint(panel.rect.min));
    Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, panel.TransformPoint(panel.rect.max));
    return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
  }

  private void PrepararPanelDescripcionHabilidad(GameObject panel, Habilidad habilidad, TMP_SpriteAsset spriteAsset)
  {
    if (desplazamientoPanelDescripcion.TryGetValue(panel, out Vector2 desplazamiento))
    {
      ((RectTransform)panel.transform).anchoredPosition -= desplazamiento;
      desplazamientoPanelDescripcion.Remove(panel);
    }

    TextMeshProUGUI texto = panel.GetComponent<TooltipFolioCombate>()?.Controlador
      ?? panel.GetComponentInChildren<TextMeshProUGUI>(true);
    if (texto == null)
    {
      return;
    }

    if (spriteAsset != null)
    {
      texto.spriteAsset = spriteAsset;
    }

    if (!panel.TryGetComponent(out TooltipFolioCombate folio))
      folio = panel.AddComponent<TooltipFolioCombate>();
    folio.Preparar(texto, habilidad, texto.spriteAsset,
      BotonHabilidad.ConstruirDescripcionFormateada(habilidad, spriteAsset), mandoBatalla: true);
    AjustarAlturaPanelDescripcionHabilidad(panel, folio);
  }

  internal void RefrescarDescripcionFijada()
  {
    if (habilidadPanelDescripcionFijada != null && PanelDescripcionHabilidadActual != null)
      TryMostrarPanelDescripcionHabilidad(habilidadPanelDescripcionFijada, true);
  }

  public void OcultarPanelDescripcionHabilidad(Habilidad habilidad, bool liberarFijada)
  {
    if (habilidadPanelDescripcionFijada != null)
    {
      if (!liberarFijada || habilidadPanelDescripcionFijada != habilidad)
      {
        return;
      }

      habilidadPanelDescripcionFijada = null;
    }

    OcultarPanelDescripcionHabilidadInmediato(panelDescripcionHabilidadVisible);
    panelDescripcionHabilidadVisible = null;
  }

  private void OcultarPanelDescripcionHabilidadInmediato(GameObject panel)
  {
    if (panel != null)
    {
      panel.SetActive(false);
      scUIInfoChar?.RefrescarSegunEstadoActual();
    }
  }

  private void AjustarAlturaPanelDescripcionHabilidad(GameObject panel, TooltipFolioCombate folio)
  {
    RectTransform panelRect = panel != null ? panel.GetComponent<RectTransform>() : null;
    if (panelRect == null || folio == null)
    {
      return;
    }
    if (!anchoBasePanelDescripcion.TryGetValue(panel, out float anchoBase))
    {
      anchoBase = panelRect.rect.width * 1.12f;
      anchoBasePanelDescripcion.Add(panel, anchoBase);
    }

    // Conservar el borde superior y el exterior. En fichas largas ganar ancho
    // antes de que el autoajuste tenga que reducir la letra.
    var padre = panelRect.parent as RectTransform;
    float escala = panelRect.localScale.y;
    float superior = panelRect.localPosition.y + panelRect.rect.yMax * escala;
    float altoLibre = padre != null ? Mathf.Max(120f, (superior - padre.rect.yMin - 20f) / escala) : Mathf.Infinity;
    float anchoMaximo = padre != null ? Mathf.Max(120f, padre.rect.width * .48f / Mathf.Max(.01f, panelRect.localScale.x)) : anchoBase;
    float ancho = Mathf.Min(anchoBase, anchoMaximo);
    float alto = folio.Medir(ancho, Mathf.Infinity, false).y;
    if (padre != null && alto > altoLibre * .75f)
    {
      float limite = Mathf.Min(anchoBase * 1.4f, anchoMaximo);
      ancho = Mathf.Clamp(ancho * alto / (altoLibre * .75f), ancho, Mathf.Max(limite, ancho));
    }
    Vector2 reducido = folio.Medir(ancho, altoLibre, true);
    ancho = reducido.x;
    float delta = ancho - panelRect.rect.width;
    float signo = panelRect.anchorMin.x < .5f ? 1f : -1f;
    panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);
    panelRect.anchoredPosition += Vector2.right * (signo * delta * panelRect.localScale.x * .5f);
    AjustarAlturaManteniendoBordeSuperior(panelRect, reducido.y);
  }

  private static void AjustarAlturaManteniendoBordeSuperior(RectTransform rect, float altura)
  {
    float diferenciaAltura = altura - rect.rect.height;
    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, altura);
    rect.anchoredPosition -= Vector2.up * (diferenciaAltura * rect.localScale.y * (1f - rect.pivot.y));
  }
  public void ArrancarTurno() //Arranca el turno de la unidad activa
  {
    LimpiarPreviewAmenazaMeleeIA();
    unidadAmenazaMeleeIASuprimida = null;
    AplicarEscalaTiempoCombate(); // con "solo turnos enemigos" la velocidad depende de quien juega

    if (unidadActiva != null)
    {
      RuntimeAnalytics.RecordBattleTurn(RondaNro);
      RefrescarPosesUnidadesPorCambioDeTurno();
      ActualizarFadeAliadoDebajoUnidadActivaFrontal();

      if (retratoPers != null)
      {
        Sprite retratoActual = unidadActiva.uRetrato;
        if (retratoActual == null && unidadActiva.uImage != null)
        {
          retratoActual = unidadActiva.uImage.sprite;
        }

        retratoPers.sprite = retratoActual;
        EspejoRetratoUI.Aplicar(retratoPers, !unidadActiva.EsEnemigoParaJugador());
        retratoPers.enabled = retratoActual != null;
      }

      ActualizarNombrePersonajeTurno();

      //Control si corresponde a IA o Jugador para activar UI correspondiente
      if (unidadActiva.GetComponent<IAUnidad>() != null)
      {
        if (unidadActiva.GetComponent<Unidad>().CasillaPosicion.lado == 1)
        {
          UIActivarCanvas0Jugadoro1AI(1);//Enemigo
        }
        else
        {
          UIActivarCanvas0Jugadoro1AI(2);//Aliado

        }
      }
      else
      {
        UIActivarCanvas0Jugadoro1AI(0);
      }

      CalcularCasillasAMovimiento();


      /*---*/
      SincronizarHabilidadDestruirObstaculo(unidadActiva, true);
      SincronizarHabilidadEscapar(unidadActiva);
      ActualizarlistaHabilidades();//dejar aca y abajo, se llama 2 veces

      OnTurnoNuevo?.Invoke(this, EventArgs.Empty);
      BanterBattleDirector.NotificarInicioTurno(unidadActiva);

      unidadActiva.ArrancaTurnoEstaUnidad();
      scUIInfoChar.RefrescarSegunEstadoActual();
      /*---*/
      SincronizarHabilidadDestruirObstaculo(unidadActiva, true);
      SincronizarHabilidadEscapar(unidadActiva);
      ActualizarlistaHabilidades();//dejar aca y arriba, se llama 2 veces

      indexTurno++;

    }
  }

  private void ActualizarNombrePersonajeTurno()
  {
    if (nombrePersonaje == null && UICanvasTurnoJugador != null)
    {
      TextMeshProUGUI[] textosTurnoJugador = UICanvasTurnoJugador.GetComponentsInChildren<TextMeshProUGUI>(true);
      nombrePersonaje = textosTurnoJugador.FirstOrDefault(texto => texto != null && texto.gameObject.name == "NombrePersonaje");
    }

    if (nombrePersonaje == null || unidadActiva == null)
    {
      return;
    }

    nombrePersonaje.text = TRADU.i != null
      ? TRADU.i.Traducir(unidadActiva.uNombre)
      : unidadActiva.uNombre;
  }

  [SerializeField] private TextMeshProUGUI textoTurno;
  private bool _isFlashingTurnButton;
  private int _turnButtonPulseVersion;


  public void RevisarAPUnidadActiva()
  {
    if (TryGetComponent<HUDPizarraBatalla>(out _))
    {
      return;
    }

    if (unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null && unidadActiva.ObtenerAPActual() <= 0)
    {
      if (!_isFlashingTurnButton && textoTurno != null)
      {
        StartCoroutine(FlashBotonTurnoAlpha());
      }
    }
  }

  private IEnumerator FlashBotonTurnoAlpha()
  {
    Button botonTurno = textoTurno != null ? textoTurno.GetComponentInParent<Button>() : null;
    Graphic graficoBoton = botonTurno != null ? botonTurno.targetGraphic : null;
    if (graficoBoton == null)
    {
      _isFlashingTurnButton = false;
      yield break;
    }

    _isFlashingTurnButton = true;
    int versionPulso = _turnButtonPulseVersion;
    Color colorOriginal = graficoBoton.color;
    Color colorPulsoMaximo = Color.Lerp(colorOriginal, Color.white, 0.32f);
    colorPulsoMaximo.a = colorOriginal.a;
    const float duracionPulso = 1.6f;

    while (versionPulso == _turnButtonPulseVersion)
    {
      float tiempo = 0f;
      while (tiempo < duracionPulso && versionPulso == _turnButtonPulseVersion)
      {
        tiempo += Time.unscaledDeltaTime;
        float progreso = Mathf.Clamp01(tiempo / duracionPulso);
        float pulso = (1f - Mathf.Cos(progreso * Mathf.PI * 2f)) * 0.5f;
        graficoBoton.color = Color.Lerp(colorOriginal, colorPulsoMaximo, pulso);
        yield return null;
      }
    }

    graficoBoton.color = colorOriginal;
    _isFlashingTurnButton = false;
  }





  public void TerminarTurnoManual()
  {
    // El botón puede recibir un último clic durante el fundido, después de retirar las unidades.
    if (!unidadActiva || EntradaBatallaBloqueadaPorUI || unidadActiva.TurnoInterrumpidoPorDerribo)
    {
      return;
    }

    if (scTutorialCombate != null && !scTutorialCombate.PermiteTerminarTurno())
    {
      return;
    }

    TerminarTurno(true);
  }

  private int contraataquesPendientes;
  private TaskCompletionSource<bool> finContraataquesPendientes;
  private bool finTurnoDiferidoPorContraataque;
  private bool finTurnoDiferidoManual;

  internal void AbrirContraataquePendiente()
  {
    if (contraataquesPendientes++ == 0)
    {
      finContraataquesPendientes = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
  }

  internal void CerrarContraataquePendiente()
  {
    if (contraataquesPendientes <= 0 || --contraataquesPendientes != 0) return;
    TaskCompletionSource<bool> terminado = finContraataquesPendientes;
    finContraataquesPendientes = null;
    terminado?.TrySetResult(true);
  }

  internal bool HayContraataquesPendientes => contraataquesPendientes > 0;

  internal async Task EsperarContraataquesPendientesAsync()
  {
    while (finContraataquesPendientes != null && !DebeAbortarDelayPorCierre())
    {
      await finContraataquesPendientes.Task;
    }
  }

  internal bool SigueTurnoContraataque(Unidad turno, int ronda)
  {
    return this != null && isActiveAndEnabled && Instance == this && !DebeAbortarDelayPorCierre()
      && unidadActiva == turno && RondaNro == ronda;
  }

  private async Task CompletarFinDeTurnoTrasContraataqueAsync(Unidad turno, int ronda)
  {
    bool manual;
    try
    {
      await EsperarContraataquesPendientesAsync();
      // Si se pidio fin de turno durante la animacion, espera tambien a que la habilidad
      // que causo el contraataque termine su limpieza antes de avanzar.
      while (SigueTurnoContraataque(turno, ronda) && bOcupado)
      {
        await Task.Yield();
      }
      manual = finTurnoDiferidoManual;
    }
    finally
    {
      finTurnoDiferidoPorContraataque = false;
      finTurnoDiferidoManual = false;
    }
    if (turno != null && SigueTurnoContraataque(turno, ronda)) TerminarTurno(manual);
  }

  public void TerminarTurno(bool fueManualConBoton = false) //Termina el turno de la unidad activa
  {
    if (!unidadActiva) return;
    if (HayContraataquesPendientes || finTurnoDiferidoPorContraataque)
    {
      finTurnoDiferidoManual |= fueManualConBoton;
      if (!finTurnoDiferidoPorContraataque)
      {
        finTurnoDiferidoPorContraataque = true;
        _ = CompletarFinDeTurnoTrasContraataqueAsync(unidadActiva, RondaNro);
      }
      return;
    }
    _turnButtonPulseVersion++;

    TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.BattleTurnEnded, gameObject)
      .Add("manual", fueManualConBoton ? 1 : 0)
      .Add("unit", unidadActiva != null ? unidadActiva.uNombre : string.Empty));

    scUIBotonesHab.UIDesactivarBotones();

    unidadActiva.TerminaTurnoEstaUnidad(fueManualConBoton);

    // RondaNueva puede ejecutarse sincrónicamente si este era el último turno.
    if (scTutorialCombate != null && scTutorialCombate.EsPasoFinTurno())
      scTutorialCombate.SiguientePasoCombate();

    if (indexTurno >= 0 && indexTurno < lUnidadesTotal.Count)
    {
      unidadActiva = lUnidadesTotal[indexTurno];



      ArrancarTurno();
    }
    else
    {
      AcelerarRefuerzosSiLadoSinUnidades();

      RondaNueva();
    }


  }
  public void RondaNueva() //Finaliza la ronda y se reordenan las unidades según iniciativa
  {
    RestaurarUISuperiorTrasIntroBatalla();

    RondaNro++;
    huidasMoralEstaRonda = 0;
    silenciarLogCombate = false;
    string rondaInicio = (TRADU.i != null)
      ? TRADU.i.Traducir("==== Ronda ") + RondaNro + TRADU.i.Traducir(" comienza ====")
      : "==== Ronda " + RondaNro + " comienza ====";
    EscribirLog(rondaInicio, false);

    OnRondaNueva?.Invoke(this, EventArgs.Empty);
    if (RondaNro <= 1) { BitacoraArchivo.IniciarBatalla(); }
    BitacoraArchivo.RegistrarEncuentros(ladoA, CampaignManager.Instance != null ? CampaignManager.Instance.numeroTurno : 1); // Bestiario
    ObtenerAdministradorEscenasActual()?.ProcesarTraitsInicioRonda();
    GenerarViasEscapeRondaTres();

    AdministrarListas();
    AcelerarRefuerzosSiLadoSinUnidades();

    AplicarReglasValourGlobalInicioRonda();
    AdministrarListas();

    bool derrotaSinRefuerzos = ladoB != null && ladoB.unidadesLado.Count < 1 && aliadosRefuerzos.Count < 1;
    bool victoriaSinRefuerzos = ladoA != null && ladoA.unidadesLado.Count < 1 && enemigosRefuerzos.Count < 1;
    if (derrotaSinRefuerzos || victoriaSinRefuerzos)
    {
      ChequearFinBatalla();
      return;
    }
    EstablecerOrdenPorIniciativa();

    ActualizarRefuerzosUI();
    ActualizarAliadosRefUI();
    DisminuirDuracionObstaculos(); //Se disminuye la duracion de los obstaculos al final de la ronda

    indexTurno = 0;
    if (lUnidadesTotal.Count > 0)
    { unidadActiva = lUnidadesTotal[indexTurno]; }

    //         print("turno de  "+ unidadActiva.uNombre);

    scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();

    // scUIBarraOrdenTurno.gameObject.transform.GetChild(0).GetComponent<Image>().color = Color.red; //

    // EfectosTrampasenCasillas();//Obsoleto, las trampas persistentes ahora aplican efectos al comenzar turno unidad en su casilla

    ArrancarTurno();

    if (HayRefuerzoEnemigoDisponibleEstaRonda())
    {
      AdministrarRefuerzosEnemigos();
    }

    if (RondaNro > delayAliados)
    {
      AdministrarRefuerzosAliados();
    }

    rondaText.text = TRADU.i.Traducir("Ronda") + " " + RondaNro;
    //  BorrarLog();

     if (scTutorialCombate.EsPasoNuevaRonda())
    {
      scTutorialCombate.SiguientePasoCombate();
    }

  }

  void DisminuirDuracionObstaculos()
  {
    foreach (Casilla cas in ladoA.casillasLado)
    {
      if (cas.Presente != null)
      {
        if (cas.Presente.GetComponent<Obstaculo>() != null)
        {
          cas.Presente.GetComponent<Obstaculo>().ReducirDuracion(1);
        }
      }
    }
    //---
    foreach (Casilla cas in ladoB.casillasLado)
    {
      if (cas.Presente != null)
      {
        if (cas.Presente.GetComponent<Obstaculo>() != null)
        {
          cas.Presente.GetComponent<Obstaculo>().ReducirDuracion(1);
        }
      }
    }
  }

  void GenerarViasEscapeRondaTres()
  {
    bool tutorialActivo =
      (CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial())
      || (scTutorialCombate != null && scTutorialCombate.tutorialCombateActivo);
    if (tutorialActivo)
    {
      return;
    }

    if (RondaNro != ObtenerRondaAparicionViasEscape() || ladoB == null || ladoB.casillasLado == null)
    {
      return;
    }

    List<Casilla> casillasLibres = new List<Casilla>();
    List<Casilla> casillasConPersonaje = new List<Casilla>();
    int viasGeneradas = 0;

    foreach (Casilla casilla in ladoB.casillasLado)
    {
      if (!EsCasillaValidaParaViaEscape(casilla, out bool tienePersonaje))
      {
        continue;
      }

      if (tienePersonaje)
      {
        casillasConPersonaje.Add(casilla);
      }
      else
      {
        casillasLibres.Add(casilla);
      }
    }

    TrampaEscape primeraVia = null;
    for (int i = 0; i < 2; i++)
    {
      Casilla destino = ExtraerCasillaAleatoria(casillasLibres);
      if (destino == null)
      {
        destino = ExtraerCasillaAleatoria(casillasConPersonaje);
      }

      if (destino == null)
      {
        continue;
      }

      TrampaEscape trampa = destino.gameObject.AddComponent<TrampaEscape>();
      trampa.Inicializar();
      if (!primeraVia) primeraVia = trampa;
      viasGeneradas++;
    }

    if (viasGeneradas > 0)
    {
      ContextualTips.Request(TooltipEscapeId, primeraVia.transform, () => primeraVia && primeraVia.isActiveAndEnabled);
      string mensaje = TRADU.i != null
        ? TRADU.i.Traducir(viasGeneradas == 1
          ? "Se abre 1 vía de escape en la retaguardia aliada."
          : "Se abren 2 vías de escape en la retaguardia aliada.")
        : (viasGeneradas == 1
          ? "Se abre 1 vía de escape en la retaguardia aliada."
          : "Se abren 2 vías de escape en la retaguardia aliada.");
      EscribirLog(mensaje, false);
    }
  }

  bool EsCasillaValidaParaViaEscape(Casilla casilla, out bool tienePersonaje)
  {
    tienePersonaje = false;
    if (casilla == null || casilla.posX != 1)
    {
      return false;
    }

    if (casilla.GetComponent<Trampa>() != null)
    {
      return false;
    }

    if (casilla.Presente == null)
    {
      return true;
    }

    if (casilla.Presente.GetComponent<Obstaculo>() != null)
    {
      return false;
    }

    if (casilla.Presente.GetComponent<Unidad>() != null)
    {
      tienePersonaje = true;
      return true;
    }

    return false;
  }

  Casilla ExtraerCasillaAleatoria(List<Casilla> casillas)
  {
    if (casillas == null || casillas.Count < 1)
    {
      return null;
    }

    int indice = UnityEngine.Random.Range(0, casillas.Count);
    Casilla seleccionada = casillas[indice];
    casillas.RemoveAt(indice);
    return seleccionada;
  }

  public void ActualizarRefuerzosUI()
  {
    int tiempoRestante = ObtenerTiempoRestanteProximoRefuerzoEnemigo();
    if (tiempoRestante < 0) { tiempoRestante = 0; }
    txtRefuerzosContador.text = "" + enemigosRefuerzos.Count();

    txtRefuerzosTiempo.text = "" + tiempoRestante;
    if (enemigosRefuerzos.Count < 1)
    { goRefuerzos.SetActive(false); }
    else { goRefuerzos.SetActive(true); }
  }

  public List<GameObject> enemigosRefuerzos = new List<GameObject>();
  readonly Dictionary<GameObject, int> rondaMinimaRefuerzoEnemigo = new Dictionary<GameObject, int>();
  readonly HashSet<Unidad> refuerzosEnemigosPrioridadSiguienteRonda = new HashSet<Unidad>();
  public int delayRefuerzo = 0; //La cantidad de turnos para que empiecen a aparecer los refuerzos.
  public bool enviarUnRefuerzoEnemigoPorRonda = false;
  bool refuerzosEscalonadosProcedurales;
  int ultimaRondaRefuerzoEscalonado;

  internal void ConfigurarRefuerzosEscalonados()
  {
    refuerzosEscalonadosProcedurales = true;
    enviarUnRefuerzoEnemigoPorRonda = true;
  }

  bool CupoRefuerzoEscalonadoDisponible()
  {
    return !refuerzosEscalonadosProcedurales || (RondaNro >= 2 && ultimaRondaRefuerzoEscalonado != RondaNro);
  }
  public bool ignorarModificadoresDelayRefuerzosEnemigos = false;
  public TextMeshProUGUI txtRefuerzosContador;
  public TextMeshProUGUI txtRefuerzosTiempo;
  public GameObject goRefuerzos;

  public void RegistrarRefuerzoEnemigoProgramado(GameObject refuerzo, int rondaMinima)
  {
    if (refuerzo == null)
    {
      return;
    }

    if (!enemigosRefuerzos.Contains(refuerzo))
    {
      enemigosRefuerzos.Add(refuerzo);
    }

    rondaMinimaRefuerzoEnemigo[refuerzo] = Mathf.Max(1, rondaMinima);
  }


  public TextMeshProUGUI txtAliadosContador;
  public TextMeshProUGUI txtAliadosRefTiempo;
  public List<GameObject> aliadosRefuerzos = new List<GameObject>();
  public GameObject goAliadosRefuerzos;
  int delayAliados = 1;

  private readonly HashSet<GameObject> raicesPlantadasPendientes = new HashSet<GameObject>();
  private static readonly int[] filasFrenteRaizPlantada = { 3, 2, 4, 1, 5 };

  internal void RegistrarRaizPlantadaPendiente(GameObject raiz)
  {
    if (raiz != null) raicesPlantadasPendientes.Add(raiz);
  }

  internal static Casilla ObtenerFrenteRaizPlantada(LadoManager lado, Unidad raiz)
  {
    if (lado == null || raiz == null) return null;
    foreach (int fila in filasFrenteRaizPlantada)
    {
      Casilla casilla = lado.ObtenerCasillaPorIndex(3, fila);
      if (casilla != null && casilla.Presente == null && raiz.PuedeOcuparCasilla(casilla)
        && !raiz.ObtenerCasillasHuella(casilla).Any(c => c.GetComponent<Trampa>() != null))
        return casilla;
    }
    return null;
  }

  private void DescartarRaicesBloqueadasSiCampoVacio()
  {
    if (ladoA == null || ladoA.unidadesLado.Count > 0 || raicesPlantadasPendientes.Count == 0)
      return;

    bool actualizado = false;
    for (int i = enemigosRefuerzos.Count - 1; i >= 0; i--)
    {
      GameObject raiz = enemigosRefuerzos[i];
      if (!raicesPlantadasPendientes.Contains(raiz) ||
          (raiz != null && ObtenerFrenteRaizPlantada(ladoA, raiz.GetComponent<Unidad>()) != null))
        continue;
      // Sin enemigos en campo un frente bloqueado no debe impedir cerrar el combate.
      enemigosRefuerzos.RemoveAt(i);
      rondaMinimaRefuerzoEnemigo.Remove(raiz);
      raicesPlantadasPendientes.Remove(raiz);
      if (raiz != null) Destroy(raiz);
      actualizado = true;
    }
    if (actualizado) ActualizarRefuerzosUI();
  }

  public void ReiniciarEstadoRefuerzos()
  {
    raicesPlantadasPendientes.Clear();
    SecuenciaNPC.ReiniciarMilicia();
    DestruirRefuerzosPendientes(enemigosRefuerzos);
    DestruirRefuerzosPendientes(aliadosRefuerzos);
    enemigosRefuerzos.Clear();
    aliadosRefuerzos.Clear();
    rondaMinimaRefuerzoEnemigo.Clear();
    refuerzosEnemigosPrioridadSiguienteRonda.Clear();
    delayRefuerzo = 0;
    enviarUnRefuerzoEnemigoPorRonda = false;
    refuerzosEscalonadosProcedurales = false;
    ultimaRondaRefuerzoEscalonado = 0;
    ignorarModificadoresDelayRefuerzosEnemigos = false;
    delayAliados = 1;
    ActualizarRefuerzosUI();
    ActualizarAliadosRefUI();
  }

  // Cancela los refuerzos enemigos que todavia no entraron (p. ej. al caer el Totem en un ritual Kale'Tav).
  public int CancelarRefuerzosEnemigosPendientes()
  {
    raicesPlantadasPendientes.Clear();
    int cantidad = 0;
    foreach (GameObject refuerzo in enemigosRefuerzos)
    {
      if (refuerzo != null)
      {
        cantidad++;
      }
    }

    DestruirRefuerzosPendientes(enemigosRefuerzos);
    enemigosRefuerzos.Clear();
    rondaMinimaRefuerzoEnemigo.Clear();
    refuerzosEnemigosPrioridadSiguienteRonda.Clear();
    ActualizarRefuerzosUI();
    return cantidad;
  }

  void DestruirRefuerzosPendientes(List<GameObject> listaRefuerzos)
  {
    if (listaRefuerzos == null)
    {
      return;
    }

    foreach (GameObject refuerzo in listaRefuerzos)
    {
      if (refuerzo != null)
      {
        Destroy(refuerzo);
      }
    }
  }

  public void ActualizarAliadosRefUI()
  {
    int tiempoRestante = delayAliados - RondaNro + 1;
    if (tiempoRestante < 0) { tiempoRestante = 0; }
    txtAliadosContador.text = "" + aliadosRefuerzos.Count();
    txtAliadosRefTiempo.text = "" + tiempoRestante;

    if (aliadosRefuerzos.Count < 1)
    { goAliadosRefuerzos.SetActive(false); }
    else { goAliadosRefuerzos.SetActive(true); }
  }
  void AdministrarRefuerzosEnemigos()
  {
    if (enemigosRefuerzos.Count < 1)
    { goRefuerzos.SetActive(false); }
    else
    { goRefuerzos.SetActive(true); }

    int enemigosEnCampo = ladoA.unidadesLado.Count;
    if (enemigosEnCampo > 6)
    {
      delayRefuerzo += 1;
      ActualizarRefuerzosUI();
      return; // No mandar refuerzos si hay más de 6 enemigos
    }

    int refuerzosDisponibles = ContarRefuerzosEnemigosDisponiblesEstaRonda();
    bool noHayEnemigosVivos = enemigosEnCampo < 1;
    // Si el campo enemigo quedo vacio y hay mas de un refuerzo pendiente, entran 2 juntos.
    // Se mantiene tambien la regla existente para listas largas de refuerzos.
    int cantidadAEnviar = enviarUnRefuerzoEnemigoPorRonda
      ? 1
      : ((noHayEnemigosVivos && refuerzosDisponibles > 1) || refuerzosDisponibles > 3 ? 2 : 1);
    for (int i = 0; i < cantidadAEnviar; i++)
    {
      int indiceRefuerzo = BuscarIndiceRefuerzoEnemigoDisponible();
      if (indiceRefuerzo < 0)
      {
        break;
      }

      GameObject refuerzo = enemigosRefuerzos[indiceRefuerzo];
      bool seEnvio = MandarRefuerzoEnemigo(refuerzo);
      if (seEnvio)
      {
        enemigosRefuerzos.RemoveAt(indiceRefuerzo);
        rondaMinimaRefuerzoEnemigo.Remove(refuerzo);
        if (refuerzosEscalonadosProcedurales) ultimaRondaRefuerzoEscalonado = RondaNro;
      }
      else
      {
        break;
      }
    }

    ActualizarRefuerzosUI();

  }

  public bool EnviarSiguienteRefuerzoEnemigoSiCampoVacio()
  {
    if (ladoA == null || enemigosRefuerzos == null || enemigosRefuerzos.Count < 1
      || !CupoRefuerzoEscalonadoDisponible())
    {
      return false;
    }

    ladoA.ActualizarListaDeUnidadesEnLado();
    if (ladoA.unidadesLado.Count > 0)
    {
      return false;
    }

    DescartarRaicesBloqueadasSiCampoVacio();
    int indiceRefuerzo = enemigosRefuerzos.FindIndex(refuerzo => refuerzo != null);
    if (indiceRefuerzo < 0)
    {
      ActualizarRefuerzosUI();
      return false;
    }

    GameObject refuerzo = enemigosRefuerzos[indiceRefuerzo];
    if (!MandarRefuerzoEnemigo(refuerzo))
    {
      return false;
    }

    Unidad unidadRefuerzo = refuerzo.GetComponent<Unidad>();
    if (unidadRefuerzo != null)
    {
      refuerzosEnemigosPrioridadSiguienteRonda.Add(unidadRefuerzo);
    }

    enemigosRefuerzos.RemoveAt(indiceRefuerzo);
    rondaMinimaRefuerzoEnemigo.Remove(refuerzo);
    if (refuerzosEscalonadosProcedurales) ultimaRondaRefuerzoEscalonado = RondaNro;
    ladoA.ActualizarListaDeUnidadesEnLado();
    ActualizarRefuerzosUI();
    ActualizarCasillasMelee();
    return true;
  }

  void AdministrarRefuerzosAliados()
  {

    if (aliadosRefuerzos.Count < 1)
    { goAliadosRefuerzos.SetActive(false); }
    else
    { goAliadosRefuerzos.SetActive(true); }

    // Contar aliados en el campo de batalla
    int aliadosEnCampo = ladoB.unidadesLado.Count;
    if (aliadosEnCampo > 5)
    {
      delayAliados += 1;
      ActualizarAliadosRefUI();
      return; // No mandar refuerzos si hay más de 5 aliados
    }

    if (aliadosRefuerzos.Count > 0) // Si hay 3 o menos
    {
      // Mandar un solo refuerzo y quitarlo de la lista
      bool seEnvio = MandarRefuerzoAliado(aliadosRefuerzos[0]);
      if (seEnvio)
      {
        aliadosRefuerzos.RemoveAt(0);
        // Hacer que los aliados solo lleguen cada 2 turnos, desde el 2do turno
        delayAliados += 2;
      }

    }


    ActualizarAliadosRefUI();
  }

  bool MandarRefuerzoEnemigo(GameObject enemigo)
  {
    bool seColoco = false;
    Unidad unidadRefuerzo = enemigo != null ? enemigo.GetComponent<Unidad>() : null;
    if (unidadRefuerzo == null)
    {
      return false;
    }

    bool raizPlantada = raicesPlantadasPendientes.Contains(enemigo);
    if (raizPlantada)
    {
      Casilla frente = ObtenerFrenteRaizPlantada(ladoA, unidadRefuerzo);
      if (frente == null) return false;
      enemigo.SetActive(true);
      if (!frente.PonerObjetoEnCasilla(enemigo))
      {
        enemigo.SetActive(false);
        return false;
      }
      unidadRefuerzo.EstablecerAPActualA(0);
      BrujaQuemadaVfx.Brotar(frente);
      raicesPlantadasPendientes.Remove(enemigo);
      seColoco = true;
    }
    else
    {
      Casilla[] entradasEnemigas = unidadRefuerzo.bGrande
        ? new[] { ladoA.c2x3, ladoA.c2x2, ladoA.c2x4, ladoA.c2x1 }
        : new[] { ladoA.c1x3, ladoA.c1x2, ladoA.c1x4, ladoA.c1x5, ladoA.c1x1 };

      List<Casilla> entradasDisponibles = new List<Casilla>();
      foreach (Casilla casillaEntrada in entradasEnemigas)
      {
        if (casillaEntrada == null
          || !unidadRefuerzo.PuedeOcuparCasilla(casillaEntrada)
          || unidadRefuerzo.ObtenerCasillasHuella(casillaEntrada).Any(casilla => casilla.GetComponent<Trampa>() != null))
        {
          continue;
        }

        entradasDisponibles.Add(casillaEntrada);
      }

      if (entradasDisponibles.Count > 0)
      {
        Casilla casillaEntrada = entradasDisponibles[UnityEngine.Random.Range(0, entradasDisponibles.Count)];
        enemigo.SetActive(true);
        casillaEntrada.PonerObjetoEnCasillaAnimado(enemigo, 2);
        unidadRefuerzo.EstablecerAPActualA(0);
        seColoco = true;
      }

    }

    if (!seColoco)
    {
      return false;
    }

    AplicarTamanioUnidadBatalla(unidadRefuerzo);
    string nombreRefuerzoEnemigo = ObtenerNombreTraducidoParaLog(unidadRefuerzo.uNombre);
    string txtSeUnio = TRADU.i != null ? TRADU.i.Traducir(" se ha unido a la batalla. Quedan ") : " se ha unido a la batalla. Quedan ";
    string txtRefuerzosRestantes = TRADU.i != null ? TRADU.i.Traducir(" refuerzos.</color> ") : " refuerzos.</color> ";
    EscribirLog("<color=#d92b08>" + nombreRefuerzoEnemigo + txtSeUnio + (enemigosRefuerzos.Count() - 1) + txtRefuerzosRestantes, false);
    AplicarImpactoValentiaPorRefuerzo(true, unidadRefuerzo);
    AplicarEfectosInicioCombate(unidadRefuerzo);
    if (unidadRefuerzo is EnemigoUnidadRufianEspadachin espadachin
        && unidadRefuerzo.CasillaPosicion != null && unidadRefuerzo.CasillaPosicion.Presente == enemigo)
      espadachin.AplicarEvasionInicialUnaVez();
    BanterBattleDirector.NotificarRefuerzoEnemigo();
    return true;
  }
  bool MandarRefuerzoAliado(GameObject enemigo)
  {
    bool seColoco = false;
    Unidad unidadRefuerzo = enemigo != null ? enemigo.GetComponent<Unidad>() : null;
    if (unidadRefuerzo == null)
    {
      return false;
    }

    unidadRefuerzo.entroComoAliado = true;

    List<Casilla> casillasSinTrampa = new List<Casilla>();
    List<Casilla> casillasConTrampa = new List<Casilla>();
    Casilla[] casillasRetaguardiaAliada = unidadRefuerzo.bGrande
      ? new[] { ladoB.c2x1, ladoB.c2x2, ladoB.c2x3, ladoB.c2x4 }
      : new[] { ladoB.c1x1, ladoB.c1x2, ladoB.c1x3, ladoB.c1x4, ladoB.c1x5 };

    foreach (Casilla casilla in casillasRetaguardiaAliada)
    {
      if (casilla == null || !unidadRefuerzo.PuedeOcuparCasilla(casilla))
      {
        continue;
      }

      if (casilla.GetComponent<Trampa>() == null)
      {
        casillasSinTrampa.Add(casilla);
      }
      else
      {
        casillasConTrampa.Add(casilla);
      }
    }

    List<Casilla> casillasCandidatas = casillasSinTrampa.Count > 0 ? casillasSinTrampa : casillasConTrampa;
    if (casillasCandidatas.Count > 0)
    {
      Casilla casillaEntrada = casillasCandidatas[UnityEngine.Random.Range(0, casillasCandidatas.Count)];
      enemigo.SetActive(true);
      casillaEntrada.PonerObjetoEnCasillaAnimado(enemigo, 1);
      unidadRefuerzo.EstablecerAPActualA(0);
      seColoco = true;
    }

    if (!seColoco)
    {
      return false;
    }

    AplicarTamanioUnidadBatalla(unidadRefuerzo);
    AplicarEfectosInicioCombate(unidadRefuerzo);
    if (unidadRefuerzo.CasillaPosicion != null && unidadRefuerzo.CasillaPosicion.Presente == enemigo)
      ObtenerAdministradorEscenasActual()?.AplicarRasgoSuerteAlDesplegar(unidadRefuerzo);
    AplicarTraitLiderCaravanaSiCorresponde(unidadRefuerzo);
    string nombreRefuerzoAliado = ObtenerNombreTraducidoParaLog(unidadRefuerzo.uNombre);
    string txtSeUnio = TRADU.i != null ? TRADU.i.Traducir(" se ha unido a la batalla. Quedan ") : " se ha unido a la batalla. Quedan ";
    string txtRefuerzosRestantes = TRADU.i != null ? TRADU.i.Traducir(" refuerzos.</color> ") : " refuerzos.</color> ";
    EscribirLog("<color=#d92b08>" + nombreRefuerzoAliado + txtSeUnio + (aliadosRefuerzos.Count() - 1) + txtRefuerzosRestantes, false);
    AplicarImpactoValentiaPorRefuerzo(false, unidadRefuerzo);
    return true;
  }

  void AplicarImpactoValentiaPorRefuerzo(bool esRefuerzoEnemigo, Unidad refuerzo)
  {
    if (ladoB == null || ladoB.unidadesLado == null || ladoB.unidadesLado.Count < 1)
    {
      return;
    }

    string nombreRefuerzo = refuerzo != null ? ObtenerNombreTraducidoParaLog(refuerzo.uNombre) : "";
    bool enIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool enChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
    int cambioValentia = esRefuerzoEnemigo ? -1 : 1;
    bool huboImpacto = false;

    foreach (Unidad aliado in ladoB.unidadesLado)
    {
      if (aliado == null || aliado.HP_actual <= 0)
      {
        continue;
      }

      aliado.AjustarValentiaInicialSinLog(cambioValentia, false);
      huboImpacto = true;
    }

    if (!huboImpacto)
    {
      return;
    }

    string mensajeValentia = esRefuerzoEnemigo
      ? (enIngles
        ? "Enemy reinforcement " + nombreRefuerzo + " lowers allied valour (-1 VAL)."
        : enChino
          ? "敌方增援 " + nombreRefuerzo + " 降低了友军的勇气（-1 勇气）。"
          : IdiomaPortuguesActivo() ? "O reforço inimigo " + nombreRefuerzo + " reduz a Valentia aliada (-1 VAL)." : "El refuerzo enemigo " + nombreRefuerzo + " reduce la Valentía aliada (-1 VAL).")
      : (enIngles
        ? "Allied reinforcement " + nombreRefuerzo + " boosts allied valour (+1 VAL)."
        : enChino
          ? "友方增援 " + nombreRefuerzo + " 提升了友军的勇气（+1 勇气）。"
          : IdiomaPortuguesActivo() ? "O reforço aliado " + nombreRefuerzo + " aumenta a Valentia aliada (+1 VAL)." : "El refuerzo aliado " + nombreRefuerzo + " aumenta la Valentía aliada (+1 VAL).");
    EscribirLog(CombatLogFormatter.EventoValour(mensajeValentia), false);

    if (scUIInfoChar != null)
    {
      scUIInfoChar.RefrescarSegunEstadoActual();
    }

    NotificarCambioValourGlobal();
  }

  public float ObtenerValourGlobalAliadosPctActual()
  {
    List<Unidad> aliadosJugador = ObtenerAliadosJugadorParaValourGlobal();
    if (aliadosJugador.Count < 1)
    {
      return 50f;
    }

    return CalcularValourGlobalAliadosPct(aliadosJugador);
  }

  public void NotificarCambioValourGlobal(bool forzar = false)
  {
    float pctActual = ObtenerValourGlobalAliadosPctActual();
    if (!forzar && Mathf.Abs(pctActual - ultimoValourGlobalAliadosPct) < 0.01f)
    {
      return;
    }

    ultimoValourGlobalAliadosPct = pctActual;
    OnValourGlobalAliadosCambiado?.Invoke(pctActual);
    BanterBattleDirector.NotificarMoral(pctActual);
  }

  void AplicarReglasValourGlobalInicioRonda()
  {
    List<Unidad> aliadosJugador = ObtenerAliadosJugadorParaValourGlobal();
    if (aliadosJugador.Count < 1)
    {
      return;
    }

    float valourGlobalPct = CalcularValourGlobalAliadosPct(aliadosJugador);
    int valourMostrado = Mathf.RoundToInt(valourGlobalPct);
    bool enIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool enChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;

    if (valourGlobalPct >= UmbralValourMuyAlto)
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? "Global Valour Very High (" + valourMostrado + "%): allies gain +15% damage and +1 AP this round."
        : enChino
          ? "全局勇气极高（" + valourMostrado + "%）：友军本回合获得 +15% 伤害和 +1 行动点。"
          : IdiomaPortuguesActivo() ? "Valentia global Muito Alta (" + valourMostrado + "%): os aliados ganham +15% de dano e +1 PA nesta rodada." : "Valentía global Muy Alta (" + valourMostrado + "%): los aliados ganan +15% daño y +1 PA esta ronda."));
      AplicarBuffGlobalValourDanio(aliadosJugador);
      AplicarBuffGlobalValourAP(aliadosJugador);
      return;
    }

    if (valourGlobalPct >= UmbralValourAlto)
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? "Global Valour High (" + valourMostrado + "%): allies gain +1 AP this round."
        : enChino
          ? "全局勇气高（" + valourMostrado + "%）：友军本回合获得 +1 行动点。"
          : IdiomaPortuguesActivo() ? "Valentia global Alta (" + valourMostrado + "%): os aliados ganham +1 PA nesta rodada." : "Valentía global Alta (" + valourMostrado + "%): los aliados ganan +1 PA esta ronda."));
      AplicarBuffGlobalValourAP(aliadosJugador);
      return;
    }

    if (valourGlobalPct < UmbralValourMuyBajo)
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? "Global Valour Very Low (" + valourMostrado + "%): all allies roll Mental Save (DC 15 - current VAL, min 8 max 22). On fail: flee in shame (max 1 per round)."
        : enChino
          ? "全局勇气极低（" + valourMostrado + "%）：所有友军进行心智豁免（难度 = 15 - 当前勇气，最低8最高22）。若失败：羞愧地逃跑（每回合最多1名）。"
          : IdiomaPortuguesActivo() ? "Valentia global Muito Baixa (" + valourMostrado + "%): todos os aliados fazem TS Mental (CD 15 - VAL atual, mín 8 máx 22). Se falharem: fogem envergonhados (máx 1 por rodada)." : "Valentía global Muy Baja (" + valourMostrado + "%): todos los aliados tiran TS Mental (DC 15 - VAL actual, mín 8 máx 22). Si fallan: huyen avergonzados (máx 1 por ronda)."));
      AplicarChequeoMoralGlobal(aliadosJugador, true);
      return;
    }

    if (valourGlobalPct < UmbralValourBajo)
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? "Global Valour Low (" + valourMostrado + "%): all allies roll Mental Save (DC 15 - current VAL, min 8 max 22). On fail: Doubting for 1 turn (-10% damage, -1 Defense)."
        : enChino
          ? "全局勇气低（" + valourMostrado + "%）：所有友军进行心智豁免（难度 = 15 - 当前勇气，最低8最高22）。若失败：获得持续1回合的犹疑（-10% 伤害，-1 防御）。"
          : IdiomaPortuguesActivo() ? "Valentia global Baixa (" + valourMostrado + "%): todos os aliados fazem TS Mental (CD 15 - VAL atual, mín 8 máx 22). Se falharem: Hesitante por 1 turno (-10% de dano, -1 Defesa)." : "Valentía global Baja (" + valourMostrado + "%): todos los aliados tiran TS Mental (DC 15 - VAL actual, mín 8 máx 22). Si fallan: Dudando 1 turno (-10% daño, -1 Defensa)."));
      AplicarChequeoMoralGlobal(aliadosJugador, false);
    }
  }

  List<Unidad> ObtenerAliadosJugadorParaValourGlobal()
  {
    List<Unidad> aliados = new List<Unidad>();
    if (ladoB == null || ladoB.unidadesLado == null)
    {
      return aliados;
    }

    foreach (Unidad unidad in ladoB.unidadesLado)
    {
      if (unidad == null || unidad.HP_actual <= 0 || unidad.GetComponent<IAUnidad>() != null || !unidad.gameObject.activeInHierarchy)
      {
        continue;
      }

      aliados.Add(unidad);
    }

    return aliados;
  }

  float CalcularValourGlobalAliadosPct(List<Unidad> aliadosJugador)
  {
    if (aliadosJugador == null || aliadosJugador.Count < 1)
    {
      return 0f;
    }

    float suma = 0f;
    int cantidadValidos = 0;
    foreach (Unidad unidad in aliadosJugador)
    {
      if (unidad == null)
      {
        continue;
      }

      suma += unidad.ValentiaP_actual;
      cantidadValidos++;
    }

    if (cantidadValidos < 1)
    {
      return 50f;
    }

    float promedioValentia = suma / cantidadValidos;
    float pct = ValourGlobalBasePct + (promedioValentia * ValourGlobalPctPorPuntoPromedio);
    return Mathf.Clamp(pct, 0f, 100f);
  }

  bool DebeIgnorarValorGrupalPorTraits(Unidad unidad)
  {
    if (unidad == null || CampaignManager.Instance == null || CampaignManager.Instance.scAdministradorEscenas == null)
    {
      return false;
    }

    return CampaignManager.Instance.scAdministradorEscenas.DebeIgnorarValorGrupalPorLoboSolitario(unidad);
  }

  void AplicarBuffGlobalValourDanio(List<Unidad> aliadosJugador)
  {
    foreach (Unidad aliado in aliadosJugador)
    {
      if (aliado == null || DebeIgnorarValorGrupalPorTraits(aliado)) { continue; }

      RefrescarBuffTemporalValour(aliado, "Valentía Global Muy Alta", buff =>
      {
        buff.boolfDebufftBuff = true;
        buff.buffDescr = "La moral colectiva desborda. +15% daño y +1 PA máximo esta ronda.";
        buff.DuracionBuffRondas = 1;
        buff.cantDanioPorcentaje += 15;
      });
    }
  }

  void AplicarBuffGlobalValourAP(List<Unidad> aliadosJugador)
  {
    foreach (Unidad aliado in aliadosJugador)
    {
      if (aliado == null || DebeIgnorarValorGrupalPorTraits(aliado)) { continue; }

      RefrescarBuffTemporalValour(aliado, "Valentía Global Alta", buff =>
      {
        buff.boolfDebufftBuff = true;
        buff.buffDescr = "La moral colectiva impulsa al grupo. +1 PA máximo esta ronda.";
        buff.DuracionBuffRondas = 1;
        buff.cantAPMax += 1;
      });
    }
  }

  void RefrescarBuffTemporalValour(Unidad unidad, string nombreBuff, Action<Buff> configurarBuff)
  {
    if (unidad == null || string.IsNullOrWhiteSpace(nombreBuff) || configurarBuff == null)
    {
      return;
    }

    // Compat: limpia alias viejos/nuevos para evitar duplicados por cambio de nombre.
    if (nombreBuff == "Valentía Global Alta" || nombreBuff == "Valentia Global Alta" || nombreBuff == "Valour Global Alto")
    {
      unidad.RemoverBuffNombre("Valour Global Alto");
      unidad.RemoverBuffNombre("Valentía Global Alta");
      unidad.RemoverBuffNombre("Valentia Global Alta");
    }
    else if (nombreBuff == "Valentía Global Muy Alta" || nombreBuff == "Valentia Global Muy Alta" || nombreBuff == "Valour Global Muy Alto")
    {
      unidad.RemoverBuffNombre("Valour Global Muy Alto");
      unidad.RemoverBuffNombre("Valentía Global Muy Alta");
      unidad.RemoverBuffNombre("Valentia Global Muy Alta");
    }

    unidad.RemoverBuffNombre(nombreBuff);

    Buff buff = new Buff();
    buff.buffNombre = nombreBuff;
    // Los efectos de Valentia Global se explican en la UI de la barra global;
    // no deben aparecer como buffs individuales en la UI de unidad.
    buff.esBuffVisibleUI = false;
    buff.suprimeTextoFlotante = true;
    buff.suprimeLogCombate = true;
    buff.ocultarEnBarraVida = true;
    configurarBuff(buff);
    buff.AplicarBuff(unidad);
    Buff buffComponent = ComponentCopier.CopyComponent(buff, unidad.gameObject);
  }

  void AplicarChequeoMoralGlobal(List<Unidad> aliadosJugador, bool modoMuyBajo)
  {
    if (aliadosJugador == null || aliadosJugador.Count < 1)
    {
      return;
    }

    List<Unidad> aliadosSnapshot = new List<Unidad>(aliadosJugador);
    foreach (Unidad aliado in aliadosSnapshot)
    {
      if (aliado == null || aliado.HP_actual <= 0 || !aliado.gameObject.activeInHierarchy || DebeIgnorarValorGrupalPorTraits(aliado))
      {
        continue;
      }

      int dc = Mathf.Clamp(DcValourBase - Mathf.RoundToInt(aliado.ValentiaP_actual), DcValourMin, DcValourMax);
      bool noSeSalva = aliado.TiradaSalvacion(3, dc, true);
      if (!noSeSalva)
      {
        continue;
      }

      if (modoMuyBajo && huidasMoralEstaRonda < MaxHuidasMoralPorRonda && ProcesarHuidaPorMoral(aliado, dc))
      {
        continue;
      }

      AplicarDebuffDudando(aliado, dc, modoMuyBajo && huidasMoralEstaRonda >= MaxHuidasMoralPorRonda);
    }
  }

  bool ProcesarHuidaPorMoral(Unidad aliado, int dc)
  {
    if (aliado == null)
    {
      return false;
    }

    if (UnidadTieneTrait(aliado, PersonajeTraitCatalog.TraitTenaz))
    {
      bool enInglesTenaz = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool enPortuguesTenaz = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool enChinoTenaz = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
      string nombreAliadoTenaz = TRADU.i != null ? TRADU.i.Traducir(aliado.uNombre) : aliado.uNombre;
      EscribirLog(CombatLogFormatter.EventoValour(enInglesTenaz
        ? nombreAliadoTenaz + " fails Mental Save (DC " + dc + ") but refuses to flee."
        : enPortuguesTenaz
          ? nombreAliadoTenaz + " falha no TS Mental (DC " + dc + "), mas se recusa a fugir."
          : enChinoTenaz
            ? nombreAliadoTenaz + "未通过心智豁免（难度 " + dc + "），但拒绝逃跑。"
            : nombreAliadoTenaz + " falla la TS Mental (DC " + dc + "), pero se rehusa a huir."));
      return false;
    }

    if (!aliado.RetirarseDeBatallaPorMoral())
    {
      return false;
    }

    huidasMoralEstaRonda++;

    if (ladoB != null
        && ladoB.unidadesLado.Count < 1
        && aliadosRefuerzos.Count < 1)
    {
      ProgramarFinBatallaTrasHuidaMoral(aliado);
    }

    AdministradorEscenas admin = ObtenerAdministradorEscenasActual();
    if (admin != null)
    {
      admin.MarcarAvergonzadoDesdeUnidad(aliado);
    }

    bool enIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool enChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
    string nombreAliado = TRADU.i != null ? TRADU.i.Traducir(aliado.uNombre) : aliado.uNombre;
    EscribirLog(CombatLogFormatter.EventoValour(enIngles
      ? nombreAliado + " fails Mental Save (DC " + dc + ") and flees the battle in shame."
      : enChino
        ? nombreAliado + "未通过心智豁免（难度 " + dc + "），羞愧地逃离了战斗。"
        : IdiomaPortuguesActivo() ? nombreAliado + " falha no TS Mental (CD " + dc + ") e foge envergonhado da batalha." : nombreAliado + " falla la TS Mental (DC " + dc + ") y huye avergonzado de la batalla."));
    return true;
  }

  void ProgramarFinBatallaTrasHuidaMoral(Unidad unidadQueEscapa)
  {
    if (finBatallaTrasHuidaMoralRoutine == null)
    {
      finBatallaTrasHuidaMoralRoutine = StartCoroutine(
        FinalizarBatallaTrasHuidaMoral(unidadQueEscapa));
    }
  }

  IEnumerator FinalizarBatallaTrasHuidaMoral(Unidad unidadQueEscapa)
  {
    while (unidadQueEscapa != null && unidadQueEscapa.RetiradaPorMoralEnCurso)
    {
      yield return null;
    }

    yield return new WaitForSeconds(DelayFinBatallaTrasHuidaMoral);
    finBatallaTrasHuidaMoralRoutine = null;
    ChequearFinBatalla();
  }

  void AplicarDebuffDudando(Unidad aliado, int dc, bool porLimiteHuida)
  {
    if (aliado == null)
    {
      return;
    }

    aliado.RemoverBuffNombre("Dudando");

    Buff dudando = new Buff();
    dudando.buffNombre = "Dudando";
    dudando.buffDescr = "La moral flaquea por la presión del combate.";
    dudando.esBuffVisibleUI = true;
    dudando.suprimeTextoFlotante = true;
    dudando.ocultarEnBarraVida = true;
    dudando.boolfDebufftBuff = false;
    dudando.DuracionBuffRondas = 1;
    dudando.cantDanioPorcentaje -= 10;
    dudando.cantDefensa -= 1;
    dudando.AplicarBuff(aliado);
    Buff buffComponent = ComponentCopier.CopyComponent(dudando, aliado.gameObject);

    bool enIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool enChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
    string nombreAliado = TRADU.i != null ? TRADU.i.Traducir(aliado.uNombre) : aliado.uNombre;
    if (porLimiteHuida)
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? nombreAliado + " fails Mental Save (DC " + dc + "). Doubting applied for 1 turn (-10% damage, -1 Defense). Flee limit reached this round."
        : enChino
          ? nombreAliado + "未通过心智豁免（难度 " + dc + "）。获得持续1回合的犹疑（-10% 伤害，-1 防御）。本回合逃跑名额已用完。"
          : IdiomaPortuguesActivo() ? nombreAliado + " falha no TS Mental (CD " + dc + "). Fica Hesitante por 1 turno (-10% de dano, -1 Defesa). Limite de fugas atingido nesta rodada." : nombreAliado + " falla la TS Mental (DC " + dc + "). Se aplica Dudando por 1 turno (-10% daño, -1 Defensa). Se alcanzó el límite de huida en esta ronda."));
    }
    else
    {
      EscribirLog(CombatLogFormatter.EventoValour(enIngles
        ? nombreAliado + " fails Mental Save (DC " + dc + ") and becomes Doubting for 1 turn (-10% damage, -1 Defense)."
        : enChino
          ? nombreAliado + "未通过心智豁免（难度 " + dc + "），获得持续1回合的犹疑（-10% 伤害，-1 防御）。"
          : IdiomaPortuguesActivo() ? nombreAliado + " falha no TS Mental (CD " + dc + ") e fica Hesitante por 1 turno (-10% de dano, -1 Defesa)." : nombreAliado + " falla la TS Mental (DC " + dc + ") y entra en Dudando por 1 turno (-10% daño, -1 Defensa)."));
    }
  }

  AdministradorEscenas ObtenerAdministradorEscenasActual()
  {
    if (transform == null || transform.parent == null || transform.parent.parent == null)
    {
      return null;
    }

    if (administradorEscenasCacheado == null)
    {
      administradorEscenasCacheado = transform.parent.parent.gameObject.GetComponent<AdministradorEscenas>();
    }

    return administradorEscenasCacheado;
  }

  private AdministradorEscenas administradorEscenasCacheado;

  void AplicarEfectosInicioCombate(Unidad u)
  {
    //Aca van los efectos y controles a aplicar que deben recibir los refuerzos.
    //Kale'Tav fuerza
    KaleTavRituales.AplicarBuffFuerza(u);

    //Zarkil Masacre
    if (u.TieneTag("Zarkil") && CampaignManager.Instance.scAtributosZona.ID == 3 && CampaignManager.Instance.intTipoClima == 9)
    {
      // BUFF ---- Así se aplica un buff/debuff
      Buff buff = new Buff();
      buff.buffNombre = "Masacre Zarkil";
      buff.boolfDebufftBuff = true;
      buff.DuracionBuffRondas = -1;
      buff.cantCritDado += 2;
      buff.percCritDaño += 20;
      buff.AplicarBuff(u);
      // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
      Buff buffComponent = ComponentCopier.CopyComponent(buff, u.gameObject);
    }

  }

  public List<Casilla> lCasillasMovimiento = new List<Casilla>();
  public List<Casilla> CalcularCasillasAMovimiento()
  {
    lCasillasMovimiento.Clear();

    lCasillasMovimiento = unidadActiva.CasillaPosicion.ObtenerCasillasAlrededorParaMovimiento()
      .Where(casilla => casilla != null
        && ((casilla.Presente != null && casilla.Presente != unidadActiva.gameObject && !unidadActiva.bGrande)
          || unidadActiva.PuedeOcuparCasilla(casilla)))
      .ToList();


    return lCasillasMovimiento;
  }


  private void ArmarListadeCasillastotales()
  {
    //Arma lista con todas las casillas
    ladoA.ActualizarListaDeCasillasEnLado();
    ladoB.ActualizarListaDeCasillasEnLado();
    lCasillasTotal.AddRange(ladoA.casillasLado);
    lCasillasTotal.AddRange(ladoB.casillasLado);
  }
  // Independent from initiative, action dice and encounter composition.
  System.Random azarRecargasIniciales;
  readonly HashSet<Behaviour> habilidadesConRecargaInicial = new HashSet<Behaviour>();
  readonly Dictionary<Behaviour, int> primerTickRecargaInicial = new Dictionary<Behaviour, int>();

  internal void ConfigurarRecargasIniciales(bool tutorialProtegido, int? semilla = null)
  {
    habilidadesConRecargaInicial.Clear();
    primerTickRecargaInicial.Clear();
    azarRecargasIniciales = tutorialProtegido ? null
      : semilla.HasValue ? new System.Random(semilla.Value) : new System.Random();
  }

  internal void InicializarRecargasDeUnidad(Unidad unidad)
  {
    if (azarRecargasIniciales == null || unidad == null || !unidad.isActiveAndEnabled || unidad.GetComponent<IAUnidad>() == null
        || unidad.CasillaPosicion == null || unidad.HP_actual <= 0)
    {
      return;
    }

    foreach (Habilidad habilidad in unidad.GetComponents<Habilidad>())
    {
      if (RegistrarRecargaInicial(habilidad, habilidad.cooldownMax, out int recarga))
      {
        habilidad.cooldownActual = recarga;
      }
    }
    foreach (IAHabilidad habilidad in unidad.GetComponents<IAHabilidad>())
    {
      int maximaInicial = habilidad is IALlamadaEspectral
        ? System.Math.Min(habilidad.hCooldownMax, 3)
        : habilidad.hCooldownMax;
      if (RegistrarRecargaInicial(habilidad, maximaInicial, out int recarga))
      {
        // Consumir el mismo sorteo para conservar las recargas de los demás.
        // La mordida y el golpe del Treant entran listos y sólo se bloquean después de usarlos.
        habilidad.hActualCooldown = habilidad is IAMordidaVagranilo || habilidad is IAMordidaVagraniloMayor || habilidad is GolpeEnredadera
          ? 0 : recarga;
      }
    }
  }

  private bool RegistrarRecargaInicial(Behaviour habilidad, int maximo, out int recarga)
  {
    recarga = 0;
    if (maximo <= 0 || !habilidad.isActiveAndEnabled || !habilidadesConRecargaInicial.Add(habilidad))
    {
      return false;
    }

    recarga = azarRecargasIniciales.Next(maximo) + 1;
    primerTickRecargaInicial.Add(habilidad, recarga);
    return true;
  }

  internal bool ConservarRecargaEnPrimerTurno(Behaviour habilidad, int recargaActual)
  {
    if (!primerTickRecargaInicial.TryGetValue(habilidad, out int inicial))
    {
      return false;
    }

    primerTickRecargaInicial.Remove(habilidad);
    // Keep the actual first turn blocked, not just the entry display.
    return recargaActual == inicial;
  }

  public void AdministrarListas()
  {
    ladoA.ActualizarListaDeUnidadesEnLado();
    ladoB.ActualizarListaDeUnidadesEnLado();

    lUnidadesTotal.Clear();
    lUnidadesTotal.AddRange(ladoA.GetComponent<LadoManager>().unidadesLado);
    lUnidadesTotal.AddRange(ladoB.GetComponent<LadoManager>().unidadesLado);
    lUnidadesTotal = lUnidadesTotal.Distinct().ToList();
    foreach (Unidad unidad in lUnidadesTotal)
    {
      InicializarRecargasDeUnidad(unidad);
    }
    AplicarTamanioUnidadesEnBatalla();
    NotificarCambioValourGlobal();
  }

  public bool RemoverUnidadDeOrdenTurno(Unidad unidad)
  {
    if (unidad == null || lUnidadesTotal == null)
    {
      return false;
    }

    int indiceUnidad = lUnidadesTotal.IndexOf(unidad);
    if (indiceUnidad < 0)
    {
      return false;
    }

    lUnidadesTotal.RemoveAt(indiceUnidad);

    // Si se elimina una unidad ubicada antes del próximo turno, el índice debe retroceder
    // para no saltear al siguiente combatiente.
    if (indiceUnidad < indexTurno)
    {
      indexTurno--;
    }

    if (indexTurno < 0)
    {
      indexTurno = 0;
    }
    else if (indexTurno > lUnidadesTotal.Count)
    {
      indexTurno = lUnidadesTotal.Count;
    }

    return true;
  }

  void AcelerarRefuerzosSiLadoSinUnidades()
  {
    DescartarRaicesBloqueadasSiCampoVacio();
    if (ladoA != null && ladoA.unidadesLado.Count < 1 && HayRefuerzoEnemigoNormalPendiente())
    {
      if (delayRefuerzo > RondaNro)
      {
        delayRefuerzo = RondaNro;
        ActualizarRefuerzosUI();
      }
    }

    if (ladoB != null && ladoB.unidadesLado.Count < 1 && aliadosRefuerzos != null && aliadosRefuerzos.Count > 0)
    {
      if (delayAliados > RondaNro)
      {
        delayAliados = RondaNro;
        ActualizarAliadosRefUI();
      }
    }
  }
  public void EstablecerOrdenPorIniciativa()
  {

    if (RondaNro < 2)
    {
      foreach (Unidad u in lUnidadesTotal)
      {

        u.TirarIniciativa();

      }
    }
    // Ordena la lista de unidades por iniciativa de mayor a menor
    if (RondaNro < 2 && (tipoEmboscadaOrdenIniciativa == 1 || tipoEmboscadaOrdenIniciativa == 2))
    {
      lUnidadesTotal = lUnidadesTotal
        .OrderBy(u => refuerzosEnemigosPrioridadSiguienteRonda.Contains(u) ? 0 : 1)
        .ThenBy(u => ObtenerPrioridadOrdenEmboscada(u))
        .ThenByDescending(u => u.iniciativa_actual)
        .ToList();
      refuerzosEnemigosPrioridadSiguienteRonda.Clear();
      return;
    }

    lUnidadesTotal = lUnidadesTotal
      .OrderBy(u => refuerzosEnemigosPrioridadSiguienteRonda.Contains(u) ? 0 : 1)
      .ThenByDescending(u => u.iniciativa_actual)
      .ToList();
    refuerzosEnemigosPrioridadSiguienteRonda.Clear();

  }

  public bool EsEmboscadaDelJugadorSilenciador => tipoEmboscadaOrdenIniciativa == 2;

  public void ConfigurarOrdenIniciativaPorEmboscada(int tipoEmboscada)
  {
    tipoEmboscadaOrdenIniciativa = tipoEmboscada;
  }

  private int ObtenerPrioridadOrdenEmboscada(Unidad unidad)
  {
    if (unidad == null)
    {
      return 2;
    }

    bool esEnemigo = ladoA != null && ladoA.unidadesLado.Contains(unidad);
    bool esAliado = ladoB != null && ladoB.unidadesLado.Contains(unidad);

    if (tipoEmboscadaOrdenIniciativa == 1)
    {
      if (esEnemigo) { return 0; }
      if (esAliado) { return 1; }
    }

    if (tipoEmboscadaOrdenIniciativa == 2)
    {
      if (esAliado) { return 0; }
      if (esEnemigo) { return 1; }
    }

    return 2;
  }



  private void ActualizarlistaHabilidades()
  {
    scUIBotonesHab.ActualizarBotonesHabilidad();
    _requiereActualizarBotones = false;

  }

  private void CancelarHabilidadActiva()
  {
    LiberarPoseTurnoActivoMarcadaPorSeleccion();
    unidadMarcadaHoverObjetivoHabilidad?.Marcar(0);
    unidadMarcadaHoverObjetivoHabilidad = null;

    if (HabilidadActiva == null)
    {
      ActualizarVisibilidadIndicadorEsfuerzo();
      return;
    }

    scUIBotonesHab?.DeseleccionarTodas();
    HabilidadActiva = null;
    SeleccionandoObjetivo = false;
    LimpiarCapasCasillas();
    scUIContadorAP?.ResetearCirculos();
    ActualizarVisibilidadIndicadorEsfuerzo();
  }

  private bool _requiereActualizarBotones;
  // Cache para restaurar estado de render de obstáculos tras sombrear
  private readonly Dictionary<Renderer, (int sortingLayerId, int sortingOrder)> _renderOriginalObstaculos = new Dictionary<Renderer, (int sortingLayerId, int sortingOrder)>();
  private readonly Dictionary<SortingGroup, (int sortingLayerId, int sortingOrder)> _sortingGroupOriginalObstaculos = new Dictionary<SortingGroup, (int sortingLayerId, int sortingOrder)>();
  private readonly Dictionary<Canvas, (bool overrideSorting, int sortingOrder)> _canvasOriginalObstaculos = new Dictionary<Canvas, (bool overrideSorting, int sortingOrder)>();
  private readonly Dictionary<Transform, int> _siblingOriginalObstaculos = new Dictionary<Transform, int>();

  private void SolicitarActualizarBotones()
  {
    _requiereActualizarBotones = true;
  }

  private bool DebeTenerHabilidadDestruirObstaculo(Unidad unidad)
  {
    if (unidad == null)
    {
      return false;
    }

    if (unidad.GetComponent<IAUnidad>() != null)
    {
      return false;
    }

    if (unidad.CasillaPosicion == null)
    {
      return false;
    }

    List<Casilla> casillas = unidad.CasillaPosicion.ObtenerCasillasAlrededor(1);
    foreach (Casilla casilla in casillas)
    {
      if (casilla == null || casilla.Presente == null)
      {
        continue;
      }

      if (casilla.lado != unidad.CasillaPosicion.lado)
      {
        continue;
      }

      Obstaculo obstaculo = casilla.Presente.GetComponent<Obstaculo>();
      if (obstaculo != null && obstaculo.destruiblePorMismoLado)
      {
        return true;
      }
    }

    return false;
  }

  private bool DebeTenerHabilidadEscapar(Unidad unidad)
  {
    if (unidad == null || unidad.CasillaPosicion == null)
    {
      return false;
    }

    if (unidad.GetComponent<IAUnidad>() != null)
    {
      return false;
    }

    if (unidad.CasillaPosicion.lado != 2)
    {
      return false;
    }

    if (UnidadTieneTrait(unidad, PersonajeTraitCatalog.TraitTenaz))
    {
      return false;
    }

    return unidad.CasillaPosicion.GetComponent<TrampaEscape>() != null;
  }

  bool UnidadTieneTrait(Unidad unidad, int traitId)
  {
    if (unidad == null)
    {
      return false;
    }

    AdministradorEscenas admin = ObtenerAdministradorEscenasActual();
    if (admin == null)
    {
      return false;
    }

    Personaje personaje = admin.ObtenerPersonajeAliadoSeleccionadoPorUnidad(unidad);
    return personaje != null && personaje.TieneRasgo(traitId);
  }

  public void AplicarTraitLiderCaravanaSiCorresponde(Unidad unidadLider)
  {
    if (unidadLider == null || ladoB == null)
    {
      return;
    }

    AdministradorEscenas admin = ObtenerAdministradorEscenasActual();
    Personaje lider = admin != null ? admin.ObtenerPersonajeDesdeUnidad(unidadLider) : null;
    if (lider == null
      || !lider.TieneRasgo(PersonajeTraitCatalog.TraitLiderCaravana)
      || lider.TraitLiderCaravanaAplicadoEnCombate)
    {
      return;
    }

    lider.TraitLiderCaravanaAplicadoEnCombate = true;
    ladoB.ActualizarListaDeUnidadesEnLado();

    int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
    string motivo = idiomaTrait switch
    {
      TRADU.IdiomaIngles => lider.sNombre + " leads the Caravan into battle.",
      TRADU.IdiomaPortugues => lider.sNombre + " lidera a Caravana na batalha.",
      TRADU.IdiomaChinoSimplificado => lider.sNombre + "率领车队投入战斗。",
      _ => lider.sNombre + " lidera a la Caravana en combate."
    };

    foreach (Unidad aliado in ladoB.unidadesLado)
    {
      if (aliado == null || aliado == unidadLider || aliado.HP_actual <= 0)
      {
        continue;
      }

      aliado.SumarValentia(2, motivo);
    }

    NotificarCambioValourGlobal();
  }

  private static bool IdiomaPortuguesActivo()
  {
    return TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaPortugues;
  }

  int ObtenerRondaAparicionViasEscape()
  {
    int rondaBase = 3;
    if (AliadosTienenTrait(PersonajeTraitCatalog.TraitTactico))
    {
      return Mathf.Max(1, rondaBase - 1);
    }

    return rondaBase;
  }

  int ObtenerDelayRefuerzosEnemigosConTraits()
  {
    int delayAjustado = delayRefuerzo;
    if (ignorarModificadoresDelayRefuerzosEnemigos)
    {
      return delayAjustado;
    }

    if (AliadosTienenTrait(PersonajeTraitCatalog.TraitTactico))
    {
      delayAjustado += 1;
    }

    return delayAjustado;
  }

  bool HayRefuerzoEnemigoNormalPendiente()
  {
    if (enemigosRefuerzos == null)
    {
      return false;
    }

    foreach (GameObject refuerzo in enemigosRefuerzos)
    {
      if (refuerzo != null && !rondaMinimaRefuerzoEnemigo.ContainsKey(refuerzo))
      {
        return true;
      }
    }

    return false;
  }

  int ObtenerRondaMinimaRefuerzoProgramado(GameObject refuerzo)
  {
    if (refuerzo == null || !rondaMinimaRefuerzoEnemigo.TryGetValue(refuerzo, out int rondaMinima))
    {
      return 0;
    }

    if (!ignorarModificadoresDelayRefuerzosEnemigos && AliadosTienenTrait(PersonajeTraitCatalog.TraitTactico))
    {
      rondaMinima += 1;
    }

    return rondaMinima;
  }

  bool PuedeEntrarRefuerzoEnemigoEstaRonda(GameObject refuerzo)
  {
    if (!CupoRefuerzoEscalonadoDisponible()) return false;
    if (raicesPlantadasPendientes.Contains(refuerzo) &&
        ObtenerFrenteRaizPlantada(ladoA, refuerzo.GetComponent<Unidad>()) == null)
      return false;
    int rondaProgramada = ObtenerRondaMinimaRefuerzoProgramado(refuerzo);
    return rondaProgramada > 0
      ? RondaNro >= rondaProgramada
      : RondaNro > ObtenerDelayRefuerzosEnemigosConTraits();
  }

  int BuscarIndiceRefuerzoEnemigoDisponible()
  {
    for (int i = 0; i < enemigosRefuerzos.Count; i++)
    {
      if (enemigosRefuerzos[i] != null && PuedeEntrarRefuerzoEnemigoEstaRonda(enemigosRefuerzos[i]))
      {
        return i;
      }
    }

    return -1;
  }

  int ContarRefuerzosEnemigosDisponiblesEstaRonda()
  {
    int cantidad = 0;
    foreach (GameObject refuerzo in enemigosRefuerzos)
    {
      if (refuerzo != null && PuedeEntrarRefuerzoEnemigoEstaRonda(refuerzo))
      {
        cantidad++;
      }
    }

    return cantidad;
  }

  bool HayRefuerzoEnemigoDisponibleEstaRonda()
  {
    return BuscarIndiceRefuerzoEnemigoDisponible() >= 0;
  }

  int ObtenerTiempoRestanteProximoRefuerzoEnemigo()
  {
    if (enemigosRefuerzos == null || enemigosRefuerzos.Count == 0)
    {
      return 0;
    }

    int minimo = int.MaxValue;
    foreach (GameObject refuerzo in enemigosRefuerzos)
    {
      if (refuerzo == null)
      {
        continue;
      }

      int rondaProgramada = ObtenerRondaMinimaRefuerzoProgramado(refuerzo);
      int restante = rondaProgramada > 0
        ? rondaProgramada - RondaNro
        : ObtenerDelayRefuerzosEnemigosConTraits() - RondaNro + 1;
      minimo = Mathf.Min(minimo, Mathf.Max(0, restante));
    }

    return minimo == int.MaxValue ? 0 : minimo;
  }

  bool AliadosTienenTrait(int traitId)
  {
    AdministradorEscenas admin = ObtenerAdministradorEscenasActual();
    if (admin == null)
    {
      return false;
    }

    return PersonajeTieneTraitAliadoEnCombate(admin.Personaje1, traitId)
      || PersonajeTieneTraitAliadoEnCombate(admin.Personaje2, traitId)
      || PersonajeTieneTraitAliadoEnCombate(admin.Personaje3, traitId)
      || PersonajeTieneTraitAliadoEnCombate(admin.Personaje4, traitId);
  }

  bool PersonajeTieneTraitAliadoEnCombate(Personaje personaje, int traitId)
  {
    return personaje != null && !personaje.Camp_Muerto && personaje.TieneRasgo(traitId);
  }

  public void SincronizarHabilidadDestruirObstaculo(Unidad unidad, bool mostrarTooltipSiCorresponde = false)
  {
    if (unidad == null)
    {
      return;
    }

    DestruirObstaculo habilidad = unidad.GetComponent<DestruirObstaculo>();
    bool requiere = DebeTenerHabilidadDestruirObstaculo(unidad);

    if (requiere && habilidad == null)
    {
      habilidad = unidad.gameObject.AddComponent<DestruirObstaculo>();
      habilidad.NIVEL = Mathf.Max(1, habilidad.NIVEL);
      SolicitarActualizarBotones();
    }
    else if (!requiere && habilidad != null)
    {
      if (HabilidadActiva == habilidad)
      {
        CancelarHabilidadActiva();
      }
      Destroy(habilidad);
      SolicitarActualizarBotones();
    }

    if (mostrarTooltipSiCorresponde && requiere && unidad == unidadActiva)
    {
      TutorialTooltipManager.TryShow(TooltipObstaculoId);
    }
  }

  void RefrescarPosesUnidadesPorCambioDeTurno()
  {
    if (lUnidadesTotal == null)
    {
      return;
    }

    foreach (Unidad unidad in lUnidadesTotal)
    {
      if (unidad == null)
      {
        continue;
      }

      UnidadPoseController poseController = unidad.GetComponent<UnidadPoseController>();
      if (poseController != null)
      {
        poseController.RefrescarPoseActual();
      }
    }
  }

  public void SincronizarHabilidadEscapar(Unidad unidad)
  {
    if (unidad == null)
    {
      return;
    }

    Escapar habilidad = unidad.GetComponent<Escapar>();
    bool requiere = DebeTenerHabilidadEscapar(unidad);

    if (requiere && habilidad == null)
    {
      habilidad = unidad.gameObject.AddComponent<Escapar>();
      habilidad.NIVEL = Mathf.Max(1, habilidad.NIVEL);
      if (unidad == unidadActiva && scUIBotonesHab != null)
      {
        scUIBotonesHab.ActualizarBotonesHabilidad();
        _requiereActualizarBotones = false;
      }
      else
      {
        SolicitarActualizarBotones();
      }
    }
    else if (!requiere && habilidad != null)
    {
      if (HabilidadActiva == habilidad)
      {
        CancelarHabilidadActiva();
      }
      habilidad.enabled = false;
      Destroy(habilidad);
      StartCoroutine(RefrescarBotonesTrasRemoverEscapar(unidad));
    }
  }

  IEnumerator RefrescarBotonesTrasRemoverEscapar(Unidad unidad)
  {
    yield return null;

    if (unidad == unidadActiva && scUIBotonesHab != null)
    {
      scUIBotonesHab.ActualizarBotonesHabilidad();
      _requiereActualizarBotones = false;
    }
    else
    {
      SolicitarActualizarBotones();
    }
  }
  public void LimpiarCapasCasillas()
  {
    LimpiarPreviewAmenazaMeleeIA();
    LimpiarPreviewHoverHostil();

    foreach (Casilla cas in lCasillasTotal)
    {
      cas.DesactivarCapas();
    }

  }

  public void LimpiarSeleccionHabilidadActual()
  {
    OcultarPanelDescripcionHabilidad(_habilidadActiva, true);
    LiberarPoseTurnoActivoMarcadaPorSeleccion();
    unidadMarcadaHoverObjetivoHabilidad?.Marcar(0);
    unidadMarcadaHoverObjetivoHabilidad = null;

    LimpiarFadeHoverObjetivoHabilidad();
    LimpiarPreviewHoverHostil();
    _habilidadActiva?.LimpiarMarcasUnidadesPosibles();
    DesmarcarTodasLasUnidades();
    LimpiarCapasCasillas();
    lUnidadesPosiblesHabilidadActiva.Clear();
    lObstaculosPosiblesHabilidadActiva.Clear();
    SeleccionandoObjetivo = false;
    HabilidadActiva = null;
    ActualizarTextoSeleccionObjetivo();
  }

  private bool seleccionandoObjetivo;
  public bool SeleccionandoObjetivo
  {
    get => seleccionandoObjetivo;
    set
    {
      if (seleccionandoObjetivo == value) { return; }
      seleccionandoObjetivo = value;
      if (!value)
      {
        ActualizarFadeGrupoBotonObjetivo(null, null);
      }
      ActualizarVisibilidadBarrasVidaObjetivos();
    }
  }
  private Habilidad _habilidadActiva;
  public Habilidad HabilidadActiva
  {
    get => _habilidadActiva;
    set
    {
      if (_habilidadActiva == value)
      {
        return;
      }

      LimpiarFadeHoverObjetivoHabilidad();
      ActualizarFadeGrupoBotonObjetivo(null, null);
      LimpiarPreviewHoverHostil();
      _habilidadActiva?.LimpiarPreviewCasilla();
      _habilidadActiva?.LimpiarMarcasUnidadesPosibles();
      if (value == null)
      {
        OcultarPanelDescripcionHabilidad(_habilidadActiva, true);
      }
      _habilidadActiva = value;
      ActualizarVisibilidadBarrasVidaObjetivos();
      ActualizarVisibilidadIndicadorEsfuerzo();
    }
  }

  public void ActualizarVisibilidadBarrasVidaObjetivos()
  {
    HashSet<Unidad> nuevosObjetivos = new HashSet<Unidad>();
    if (SeleccionandoObjetivo && HabilidadActiva != null)
    {
      IEnumerable<Unidad> unidadesValidas = PreviewHoverHostilActivo()
        ? unidadesPosiblesPreviewHoverHostil
        : lUnidadesPosiblesHabilidadActiva;
      if (unidadesValidas != null)
      {
        foreach (Unidad unidad in unidadesValidas)
        {
          if (unidad != null)
          {
            nuevosObjetivos.Add(unidad);
          }
        }
      }
    }

    foreach (Unidad unidad in unidadesObjetivoValidoBarraVida)
    {
      if (unidad != null && !nuevosObjetivos.Contains(unidad))
      {
        unidad.EstablecerObjetivoValidoBarraVida(false);
      }
    }

    foreach (Unidad unidad in nuevosObjetivos)
    {
      if (!unidadesObjetivoValidoBarraVida.Contains(unidad))
      {
        unidad.EstablecerObjetivoValidoBarraVida(true);
      }
    }

    unidadesObjetivoValidoBarraVida.Clear();
    unidadesObjetivoValidoBarraVida.UnionWith(nuevosObjetivos);
  }

  public bool EsUnidadObjetivoVisualHabilidadActiva(Unidad unidad)
  {
    if (unidad == null || !SeleccionandoObjetivo || HabilidadActiva == null)
    {
      return false;
    }

    // Enemigo escondido: no se marca como objetivo (ni círculo en su casilla) para no delatarlo.
    if (unidad.EstaOcultoVisualmenteParaJugador())
    {
      return false;
    }

    if (PreviewHoverHostilActivo())
    {
      return unidadesPosiblesPreviewHoverHostil.Contains(unidad);
    }

    return lUnidadesPosiblesHabilidadActiva != null && lUnidadesPosiblesHabilidadActiva.Contains(unidad);
  }

  public bool EsObstaculoObjetivoVisualHabilidadActiva(Obstaculo obstaculo)
  {
    if (obstaculo == null || !SeleccionandoObjetivo || HabilidadActiva == null)
    {
      return false;
    }

    if (PreviewHoverHostilActivo())
    {
      return obstaculosPosiblesPreviewHoverHostil.Contains(obstaculo);
    }

    return lObstaculosPosiblesHabilidadActiva != null && lObstaculosPosiblesHabilidadActiva.Contains(obstaculo);
  }

  public void AplicarFadeHoverObjetivoHabilidad(IEnumerable<Unidad> unidadesMantenerVisibles)
  {
    if (!SeleccionandoObjetivo || HabilidadActiva == null)
    {
      LimpiarFadeHoverObjetivoHabilidad();
      return;
    }

    HashSet<Unidad> visibles = new HashSet<Unidad>();
    if (unidadesMantenerVisibles != null)
    {
      foreach (Unidad unidad in unidadesMantenerVisibles)
      {
        if (unidad != null)
        {
          visibles.Add(unidad);
        }
      }
    }

    HashSet<Unidad> nuevasConFade = new HashSet<Unidad>();
    HashSet<Unidad> unidadesActualizar = new HashSet<Unidad>(unidadesConFadeHoverObjetivoHabilidad);
    if (lUnidadesPosiblesHabilidadActiva != null)
    {
      foreach (Unidad unidad in lUnidadesPosiblesHabilidadActiva)
      {
        if (unidad == null)
        {
          continue;
        }

        unidadesActualizar.Add(unidad);
        if (visibles.Contains(unidad))
        {
          continue;
        }

        nuevasConFade.Add(unidad);
      }
    }

    unidadesConFadeHoverObjetivoHabilidad.Clear();
    foreach (Unidad unidad in nuevasConFade)
    {
      unidadesConFadeHoverObjetivoHabilidad.Add(unidad);
    }

    foreach (Unidad unidad in unidadesActualizar)
    {
      AplicarAlphaVisualCompuesto(unidad);
    }
  }

  public void LimpiarFadeHoverObjetivoHabilidad()
  {
    if (unidadesConFadeHoverObjetivoHabilidad.Count == 0)
    {
      return;
    }

    List<Unidad> unidadesActualizar = new List<Unidad>(unidadesConFadeHoverObjetivoHabilidad);
    unidadesConFadeHoverObjetivoHabilidad.Clear();

    foreach (Unidad unidad in unidadesActualizar)
    {
      if (unidad != null)
      {
        AplicarAlphaVisualCompuesto(unidad);
      }
    }
  }

  private void ActualizarFadeAliadoDebajoUnidadActivaFrontal()
  {
    // Se ejecuta cada frame: se reutiliza el set para no generar basura.
    nuevasConFadeAliadoDebajoBuffer.Clear();
    HashSet<Unidad> nuevasConFade = nuevasConFadeAliadoDebajoBuffer;
    Unidad aliadoDebajo = ObtenerAliadoDebajoUnidadActivaFrontal();
    if (aliadoDebajo != null)
    {
      nuevasConFade.Add(aliadoDebajo);
    }

    if (unidadesConFadeAliadoDebajoUnidadActivaFrontal.SetEquals(nuevasConFade))
    {
      return;
    }

    HashSet<Unidad> unidadesActualizar = new HashSet<Unidad>(unidadesConFadeAliadoDebajoUnidadActivaFrontal);
    foreach (Unidad unidad in nuevasConFade)
    {
      unidadesActualizar.Add(unidad);
    }

    unidadesConFadeAliadoDebajoUnidadActivaFrontal.Clear();
    foreach (Unidad unidad in nuevasConFade)
    {
      unidadesConFadeAliadoDebajoUnidadActivaFrontal.Add(unidad);
    }

    foreach (Unidad unidad in unidadesActualizar)
    {
      AplicarAlphaVisualCompuesto(unidad);
    }
  }

  private Unidad ObtenerAliadoDebajoUnidadActivaFrontal()
  {
    if (unidadActiva == null || unidadActiva.GetComponent<IAUnidad>() != null)
    {
      return null;
    }

    Casilla casillaActiva = unidadActiva.CasillaPosicion;
    if (casillaActiva == null || casillaActiva.posX != 3)
    {
      return null;
    }

    Casilla casillaDebajo = null;
    LadoManager lado = casillaActiva.ladoGO != null ? casillaActiva.ladoGO.GetComponent<LadoManager>() : null;
    if (lado != null)
    {
      casillaDebajo = lado.ObtenerCasillaPorIndex(casillaActiva.posX, casillaActiva.posY - 1);
    }

    if (casillaDebajo == null && lCasillasTotal != null)
    {
      casillaDebajo = lCasillasTotal.FirstOrDefault(casilla => casilla != null
        && casilla.lado == casillaActiva.lado
        && casilla.posX == casillaActiva.posX
        && casilla.posY == casillaActiva.posY - 1);
    }

    if (casillaDebajo == null || casillaDebajo.Presente == null)
    {
      return null;
    }

    Unidad aliadoDebajo = casillaDebajo.Presente.GetComponent<Unidad>();
    if (aliadoDebajo == null || aliadoDebajo == unidadActiva || aliadoDebajo.CasillaPosicion == null)
    {
      return null;
    }

    return aliadoDebajo.CasillaPosicion.lado == casillaActiva.lado ? aliadoDebajo : null;
  }

  private void AplicarAlphaVisualCompuesto(Unidad unidad)
  {
    if (unidad == null)
    {
      return;
    }

    float alpha = 1f;
    if (unidadesConFadeGrupoBotonObjetivo.Contains(unidad))
    {
      alpha = AlphaGrupoBotonObjetivo;
    }
    else if (unidad != unidadHoverBotonObjetivo && unidadesConFadeHoverObjetivoHabilidad.Contains(unidad))
    {
      alpha = alphaHoverObjetivoNoAfectado;
    }

    if (unidadesConFadeAliadoDebajoUnidadActivaFrontal.Contains(unidad))
    {
      alpha = Mathf.Min(alpha, alphaAliadoDebajoUnidadActivaFrontal);
    }

    unidad.EstablecerMultiplicadorAlphaVisual(alpha);
  }

  private void ActualizarVisibilidadIndicadorEsfuerzo()
  {
    if (UIGOEsforzar == null)
    {
      return;
    }

    bool mostrarEsfuerzo = SeleccionandoObjetivo
      && !bOcupado
      && HabilidadActiva != null
      && HabilidadActiva.seEsforzaria > 0;

    UIGOEsforzar.SetActive(mostrarEsfuerzo);
  }

  public bool DebeRestringirMeleePorInmovilizacion(Unidad unidad, bool habilidadEsMelee)
  {
    return unidad != null && habilidadEsMelee && unidad.estado_inmovil > 0;
  }

  public bool EsObjetivoMeleeAdyacentePermitido(Unidad atacante, object objetivo)
  {
    if (atacante == null || atacante.CasillaPosicion == null || objetivo == null)
    {
      return false;
    }

    Casilla casillaObjetivo = null;
    if (objetivo is Unidad unidadObjetivo)
    {
      casillaObjetivo = unidadObjetivo.CasillaPosicion;
    }
    else if (objetivo is Obstaculo obstaculoObjetivo)
    {
      casillaObjetivo = obstaculoObjetivo.CasillaPosicion;
    }

    return EsCasillaMeleeAdyacentePermitida(atacante, casillaObjetivo);
  }

  private bool EsCasillaMeleeAdyacentePermitida(Unidad atacante, Casilla casillaObjetivo)
  {
    if (atacante == null || atacante.CasillaPosicion == null || casillaObjetivo == null)
    {
      return false;
    }

    if (casillaObjetivo.lado == atacante.CasillaPosicion.lado)
    {
      return false;
    }

    Unidad unidadObjetivo = casillaObjetivo.Presente != null
      ? casillaObjetivo.Presente.GetComponent<Unidad>()
      : null;
    List<Casilla> casillasAtacante = atacante.ObtenerCasillasHuella();
    List<Casilla> casillasObjetivo = unidadObjetivo != null
      ? unidadObjetivo.ObtenerCasillasHuella()
      : new List<Casilla> { casillaObjetivo };

    foreach (Casilla casillaAtacante in casillasAtacante)
    {
      if (casillaAtacante == null || casillaAtacante.posX != 3)
      {
        continue;
      }

      foreach (Casilla casillaObjetivoHuella in casillasObjetivo)
      {
        if (casillaObjetivoHuella != null
          && casillaObjetivoHuella.posX == 3
          && Mathf.Abs(casillaObjetivoHuella.posY - casillaAtacante.posY) <= 1)
        {
          return true;
        }
      }
    }
    return false;
  }

  public bool TryFiltrarObjetivosMeleePorInmovilizacion(Unidad atacante, bool habilidadEsMelee, List<object> objetivosOriginales, out List<object> objetivosFiltrados)
  {
    if (!DebeRestringirMeleePorInmovilizacion(atacante, habilidadEsMelee))
    {
      objetivosFiltrados = objetivosOriginales;
      return true;
    }

    if (objetivosOriginales == null || objetivosOriginales.Count == 0)
    {
      objetivosFiltrados = objetivosOriginales;
      return false;
    }

    objetivosFiltrados = new List<object>(objetivosOriginales.Count);
    foreach (object objetivo in objetivosOriginales)
    {
      if (EsObjetivoMeleeAdyacentePermitido(atacante, objetivo))
      {
        objetivosFiltrados.Add(objetivo);
      }
    }

    return objetivosFiltrados.Count > 0;
  }

  public bool TryFiltrarObjetivosHostilesPorProvocacion(Unidad atacante, bool habilidadEsHostil, List<object> objetivosOriginales, out List<object> objetivosFiltrados)
  {
    if (!habilidadEsHostil || atacante == null)
    {
      objetivosFiltrados = objetivosOriginales;
      return true;
    }

    Unidad provocador = atacante.ObtenerProvocadorVigente();
    if (provocador == null)
    {
      objetivosFiltrados = objetivosOriginales;
      return true;
    }

    if (objetivosOriginales == null || objetivosOriginales.Count == 0)
    {
      objetivosFiltrados = objetivosOriginales;
      return false;
    }

    objetivosFiltrados = new List<object>(1);
    foreach (object objetivo in objetivosOriginales)
    {
      if (objetivo is Unidad unidadObjetivo && unidadObjetivo == provocador)
      {
        objetivosFiltrados.Add(unidadObjetivo);
        break;
      }
    }

    return objetivosFiltrados.Count > 0;
  }
  // Casilla clickeada para resolver la habilidad (para VFX con referencia de clic)
  public Casilla casillaClickHabilidad;
  private static readonly KeyCode[] _habilidadHotkeys = new[]
  {
    KeyCode.Alpha1,
    KeyCode.Alpha2,
    KeyCode.Alpha3,
    KeyCode.Alpha4,
    KeyCode.Alpha5,
    KeyCode.Alpha6,
    KeyCode.Alpha7,
    KeyCode.Alpha8,
    KeyCode.Alpha9,
    KeyCode.Alpha0
  };

  private void Update()
  {
    bool tutorialActivo = scTutorialCombate != null && scTutorialCombate.tutorialCombateActivo;
    bool esPrimerCombateTutorial = ObtenerAdministradorEscenasActual()?.EsPrimerCombateTutorialEnCurso == true;
    bool hotkeysBatallaBloqueados = tutorialActivo || esPrimerCombateTutorial;
    // El tutorial se diseño con las teclas originales: mientras corre se ignoran los bindings del jugador.
    Hotkeys.TutorialBattle = hotkeysBatallaBloqueados;

    if (BitacoraPestanas.CerradaEnCombateEsteFrame) return;
    if (EntradaBatallaBloqueadaPorUI)
    {
      if (!hotkeysBatallaBloqueados && EntradaMando.EscapeDown() && CerrarOpcionesSiEstanAbiertasEnCombate())
      {
        return;
      }

      return;
    }

    SincronizarPausaConVisibilidadLog();
    if (PreviewHoverHostilActivo() && !ShiftPreviewHoverHostilPresionado())
    {
      LimpiarPreviewHoverHostil();
    }
    ActualizarFadeHoverObjetivoHabilidadPorMouse();
    ActualizarFadeAliadoDebajoUnidadActivaFrontal();

    if (!hotkeysBatallaBloqueados && Input.GetKeyDown(teclaDebugBajoMouse))
    {
      DebugObjetosBajoMouse();
    }

    if (!hotkeysBatallaBloqueados && Hotkeys.Down(HotkeyAction.BattleUnitDisplay))
    {
      vistaCombateExtendida = !vistaCombateExtendida;
      MostrarAvisoModoCombate();
    }

    if (vistaTacticaActiva)
    {
      RefrescarVistaTactica();
    }

    if (pausaManualCombateActiva && (unidadActiva == null || unidadActiva.GetComponent<IAUnidad>() == null))
    {
      SetPausaManualCombate(false);
    }

    if (unidadActiva != null && unidadActiva.TurnoInterrumpidoPorDerribo)
    {
      // Deja que la acción y el descenso terminen antes de cambiar la unidad activa.
      IAUnidad ia = unidadActiva.GetComponent<IAUnidad>();
      if (!bOcupado && !PausaCombateActiva && !pausaPorLogActiva && !unidadActiva.movimientoEnCurso
          && !unidadActiva.DescensoPorDerriboEnCurso && (ia == null || !ia.TurnoIAEnCurso))
      {
        CancelarHabilidadActiva();
        RestaurarCamaraHabilidad();
        TerminarTurno();
      }
      return;
    }

    // Deshacer la capa actual antes de procesar una orden del tablero.
    if (!hotkeysBatallaBloqueados && EntradaMando.EscapeDown())
    {
      if (EsperaPorLecturaLogActiva && goLog && goLog.activeInHierarchy)
      {
        ActivarLog(0);
        return;
      }
      if (scUIInfoChar && scUIInfoChar.unidadFijadaActual)
      {
        scUIInfoChar.botonSalirDeseleccionar();
        return;
      }
    }

    if (Hotkeys.Down(HotkeyAction.BattleEndTurn))
    {
      bool conMando = EntradaMando.GlifoPresionado(GlifoMando.Norte);
      if (conMando && (!AdmiteOrdenesMando || bOcupado || (scUIInfoChar && scUIInfoChar.unidadFijadaActual))) return;
      if (unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null && !hotkeysBatallaBloqueados)
      {
        if (TryConfirmarHabilidadAutoObjetivo())
        {
          return;
        }

        if (!conMando || !SeleccionandoObjetivo) TerminarTurno();
        return;
      }
    }

    if (EntradaMando.EscapeDown() && hotkeysBatallaBloqueados)
    {
      return;
    }

    if (PausaCombateActiva)
    {
      return;
    }

    if (!TryProcesarClickObjetivoPorPuntero())
    {
      ProcesarClickUnidadCentralizadoSinCollider();
    }

    // Si el jugador hace clic derecho o ESC mientras hay una habilidad activa, cancelarla
    if ((EntradaPuntero.GetMouseButtonDown(1) || EntradaMando.EscapeDown()) && (unidadActiva != null && HabilidadActiva != null))
    {
      if (tutorialActivo) { return; }
      var habilidad = HabilidadActiva;
      CancelarHabilidadActiva();
      if (EntradaMando.EscapeDown()) scUIBotonesHab?.EnfocarHabilidad(habilidad);
    }
    else if (EntradaMando.EscapeDown())
    {
      AbrirOpcionesDesdeCombate();
    }

    if (!hotkeysBatallaBloqueados && Hotkeys.Down(HotkeyAction.BattleEnemyInfo))
    {
      var folio = PanelDescripcionHabilidadActual;
      var mando = EntradaMando.GlifoPresionado(GlifoMando.StickDerClic);
      if (!mando || !folio || !folio.TryGetComponent<TooltipFolioCombate>(out var ficha) || !ficha.AlternarDetalle())
        scUIInfoChar.BotonInfoenemigos();
    }
    if (!hotkeysBatallaBloqueados && Hotkeys.Down(HotkeyAction.BattleFastMode)
        && (!EntradaMando.GlifoPresionado(GlifoMando.StickIzqClic) || AdmiteOrdenesMando))
    {
      ActivarModoRapido(!modoRapidoActivado);
    }
    if (!esPrimerCombateTutorial)
    {
      ManejarHotkeysHabilidadesJugador(tutorialActivo);
    }

    if (unidadActiva != null && scUIBotonesHab != null && unidadActiva.GetComponent<IAUnidad>() == null)
    {
      bool requiereHabilidad = DebeTenerHabilidadDestruirObstaculo(unidadActiva);
      bool tieneHabilidad = unidadActiva.GetComponent<DestruirObstaculo>() != null;
      if (requiereHabilidad != tieneHabilidad)
      {
        SincronizarHabilidadDestruirObstaculo(unidadActiva);
        scUIBotonesHab.ActualizarBotonesHabilidad();
      }
    }

    if (unidadActiva != null && scUIBotonesHab != null)
    {
      bool requiereEscape = DebeTenerHabilidadEscapar(unidadActiva);
      Escapar habilidadEscape = unidadActiva.GetComponent<Escapar>();
      bool tieneEscape = habilidadEscape != null && habilidadEscape.enabled;
      if (!requiereEscape && tieneEscape)
      {
        SincronizarHabilidadEscapar(unidadActiva);
      }
    }

    ActualizarVisibilidadIndicadorEsfuerzo();

    // Mostrar AP (sin texto adicional de esfuerzo).
    if (apDisponible != null && unidadActiva != null)
    {
      int apActualInt = (int)unidadActiva.ObtenerAPActual();
      int apMaxInt = (int)unidadActiva.mod_maxAccionP;
      if (apActualInt != apTextoCacheActual || apMaxInt != apTextoCacheMax || apDisponible.text.Length == 0)
      {
        apTextoCacheActual = apActualInt;
        apTextoCacheMax = apMaxInt;
        apDisponible.text = $"{apActualInt}/{apMaxInt}";
      }
    }
    else if (apDisponible != null)
    {
      if (apDisponible.text.Length != 0)
      {
        apDisponible.text = string.Empty;
      }
      apTextoCacheActual = int.MinValue;
    }
  }

  private int apTextoCacheActual = int.MinValue;
  private int apTextoCacheMax = int.MinValue;

  public bool HoverUnidadesCentralizadoActivo => true;

  public bool DebeMostrarProbabilidadSobreObjetivo(Unidad unidad)
  {
    AdministradorEscenas administradorEscenas = CampaignManager.Instance != null
      ? CampaignManager.Instance.scAdministradorEscenas
      : null;
    if (administradorEscenas == null)
    {
      administradorEscenas = ObtenerAdministradorEscenasActual();
    }

    return administradorEscenas?.EsPrimerCombateTutorialEnCurso == true
      || (unidad != null && unidad == unidadHoverBajoMouse && EsUnidadObjetivoVisualHabilidadActiva(unidad));
  }

  public bool SeleccionHabilidadSoloCasillaActiva => !TutorialCombateActivo()
    && SeleccionandoObjetivo
    && HabilidadActivaSeleccionaCasilla();

  public bool TryRedirigirClickUnidadCentralizado(Unidad unidadQueRecibioClick)
  {
    if (!redirigiendoClickUnidadCentralizado
      && (frameUltimoClickUnidadCentralizado == Time.frameCount || TryProcesarClickObjetivoPorPuntero()))
    {
      return true;
    }

    if (unidadQueRecibioClick == null
      || redirigiendoClickUnidadCentralizado
      || vistaTacticaActiva
      || !SeleccionandoObjetivo
      || HabilidadActiva == null)
    {
      return false;
    }

    if (!TutorialCombateActivo() && HabilidadActivaSeleccionaCasilla())
    {
      return TryRedirigirClickACasillaCentralizada();
    }

    bool punteroSobreUIExterna = EstaPunteroSobreUIExterna();
    if (punteroSobreUIExterna && !TutorialCombateActivo())
    {
      return true;
    }

    Unidad unidadObjetivo = ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles);
    if (unidadObjetivo == null)
    {
      return punteroSobreUIExterna;
    }

    if (unidadObjetivo == unidadQueRecibioClick)
    {
      return false;
    }

    redirigiendoClickUnidadCentralizado = true;
    try
    {
      unidadObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }

    return true;
  }

  public bool TryRedirigirClickCasillaAUnidadGrande(Casilla casillaQueRecibioClick)
  {
    if (!redirigiendoClickUnidadCentralizado
      && (frameUltimoClickUnidadCentralizado == Time.frameCount || TryProcesarClickObjetivoPorPuntero()))
    {
      return true;
    }

    if (casillaQueRecibioClick == null
      || redirigiendoClickUnidadCentralizado
      || TutorialCombateActivo()
      || vistaTacticaActiva
      || !SeleccionandoObjetivo
      || HabilidadActiva == null
      || HabilidadActivaSeleccionaCasilla()
      || bOcupado)
    {
      return false;
    }

    Unidad unidadObjetivo = casillaQueRecibioClick.Presente != null
      ? casillaQueRecibioClick.Presente.GetComponent<Unidad>()
      : null;
    if (unidadObjetivo == null
      || !unidadObjetivo.bGrande
      || !EsUnidadObjetivoVisualHabilidadActiva(unidadObjetivo))
    {
      return false;
    }

    frameUltimoClickUnidadCentralizado = Time.frameCount;
    redirigiendoClickUnidadCentralizado = true;
    try
    {
      unidadObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }
    return true;
  }

  public bool TryRedirigirClickObstaculoCentralizado(Obstaculo obstaculoQueRecibioClick)
  {
    if (!redirigiendoClickUnidadCentralizado
      && (frameUltimoClickUnidadCentralizado == Time.frameCount || TryProcesarClickObjetivoPorPuntero()))
    {
      return true;
    }

    if (obstaculoQueRecibioClick == null
      || redirigiendoClickUnidadCentralizado
      || vistaTacticaActiva
      || !SeleccionandoObjetivo
      || HabilidadActiva == null)
    {
      return false;
    }

    if (!TutorialCombateActivo() && HabilidadActivaSeleccionaCasilla())
    {
      return TryRedirigirClickACasillaCentralizada();
    }

    bool punteroSobreUIExterna = EstaPunteroSobreUIExterna();
    if (punteroSobreUIExterna && !TutorialCombateActivo())
    {
      return true;
    }

    Unidad unidadObjetivo = ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles);
    if (unidadObjetivo == null)
    {
      return punteroSobreUIExterna;
    }

    redirigiendoClickUnidadCentralizado = true;
    try
    {
      unidadObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }

    return true;
  }

  public bool DebeConsumirClickCasillaPorUnidadCentralizada()
  {
    if (redirigiendoClickUnidadCentralizado)
    {
      return false;
    }

    if (frameUltimoClickUnidadCentralizado == Time.frameCount)
    {
      return true;
    }

    if (TutorialCombateActivo()
      || vistaTacticaActiva
      || !SeleccionandoObjetivo
      || HabilidadActiva == null
      || HabilidadActivaSeleccionaCasilla()
      || bOcupado
      || EstaPunteroSobreUIExterna())
    {
      return false;
    }

    return ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles) != null;
  }

  private bool SeleccionHostilDirectaPorPuntero => BotonesObjetivoHabilitados
    && HabilidadActiva.esHostil
    && !HabilidadActivaSeleccionaCasilla();

  private bool EsEnemigoElegiblePorPuntero(Unidad unidad)
  {
    return EsUnidadObjetivoVisualHabilidadActiva(unidad)
      && EsIAEnemigaDeUnidadActiva(unidad)
      && unidad.HP_actual > 0f
      && !unidad.EstaOcultoVisualmenteParaJugador()
      && unidad.ObtenerEstaEscondido() <= 0
      && !(HabilidadActiva.esMelee && unidad.estado_Volando);
  }

  private bool TryProcesarClickObjetivoPorPuntero()
  {
    if (!EntradaPuntero.GetMouseButtonDown(0)
      || frameUltimoClickUnidadCentralizado == Time.frameCount
      || EntradaBatallaBloqueadaPorUI)
    {
      return false;
    }

    if (TryProcesarClickBotonObjetivo())
    {
      return true;
    }

    if (SeleccionHabilidadSoloCasillaActiva && !bOcupado && !PausaCombateActiva
      && !vistaTacticaActiva && !PreviewHoverHostilActivo()
      && unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null)
    {
      return TryRedirigirClickACasillaCentralizada(actualizarPreview: true);
    }

    if (!SeleccionHostilDirectaPorPuntero)
    {
      return false;
    }

    // El bloqueo didactico deja un hueco en el objetivo, no sobre los demas controles.
    if (EstaPunteroSobreUIExterna())
    {
      return true;
    }

    Unidad unidadObjetivo = ObtenerUnidadHoverCentralizada();
    if (!EsEnemigoElegiblePorPuntero(unidadObjetivo))
    {
      return false;
    }

    // MouseDown de Unity y Update pueden llegar en cualquier orden. Despachar una sola vez.
    frameUltimoClickUnidadCentralizado = Time.frameCount;
    redirigiendoClickUnidadCentralizado = true;
    try
    {
      unidadObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }

    return true;
  }

  private void ProcesarClickUnidadCentralizadoSinCollider()
  {
    if (!EntradaPuntero.GetMouseButtonDown(0)
      || frameUltimoClickUnidadCentralizado == Time.frameCount
      || TutorialCombateActivo()
      || vistaTacticaActiva
      || !SeleccionandoObjetivo
      || HabilidadActiva == null
      || HabilidadActivaSeleccionaCasilla()
      || bOcupado
      || EstaPunteroSobreUIExterna())
    {
      return;
    }

    Unidad unidadObjetivo = ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles);
    if (unidadObjetivo == null || PrimerColliderBajoMouseEsUnidadUObstaculo())
    {
      return;
    }

    frameUltimoClickUnidadCentralizado = Time.frameCount;
    redirigiendoClickUnidadCentralizado = true;
    try
    {
      unidadObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }
  }

  private bool TryRedirigirClickACasillaCentralizada(bool actualizarPreview = false)
  {
    if (EstaPunteroSobreUIExterna())
    {
      return true;
    }

    Casilla casillaObjetivo = ObtenerCasillaBajoMouse();
    if (casillaObjetivo == null)
    {
      return true;
    }

    if (actualizarPreview)
    {
      frameUltimoClickUnidadCentralizado = Time.frameCount;
    }
    redirigiendoClickUnidadCentralizado = true;
    try
    {
      // Areas y lineas calculan afectados al previsualizar el centro. No usar la lista
      // del puntero anterior cuando este se movio en el mismo cuadro que el clic.
      if (actualizarPreview)
      {
        casillaObjetivo.OnMouseOver();
      }
      casillaObjetivo.OnMouseDown();
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }

    return true;
  }

  private bool confirmandoObjetivoMando;

  internal bool PuedeApuntarConMando => isActiveAndEnabled && SeleccionandoObjetivo && HabilidadActiva
    && unidadActiva && !unidadActiva.GetComponent<IAUnidad>() && !unidadActiva.TurnoInterrumpidoPorDerribo
    && !bOcupado && !confirmandoObjetivoMando && !HayContraataquesPendientes
    && !EntradaBatallaBloqueadaPorUI && !PausaCombateActiva && !EsperaPorLecturaLogActiva
    && (!scUIInfoChar || !scUIInfoChar.unidadFijadaActual)
    && !ShiftPreviewHoverHostilPresionado() && !PreviewHoverHostilActivo()
    && (!scTutorialCombate || scTutorialCombate.PermiteApuntarObjetivo)
    && (!TutorialTooltipManager.Instance || !TutorialTooltipManager.Instance.EstaMostrandoTooltip)
    && !EntradaTextoUI.BloquearAtajos && !Hotkeys.Capturing;

  private Casilla CentroObjetivoMando(Unidad objetivo)
  {
    var centros = HabilidadActiva.lCasillasafectadas;
    if (centros == null || HabilidadActiva.poneObstaculo) return null;
    if (centros.Contains(objetivo.CasillaPosicion)) return objetivo.CasillaPosicion;
    // Una parte de una unidad grande puede estar en alcance aunque su ancla quede afuera.
    if (objetivo.bGrande)
      foreach (Casilla centro in centros)
        if (centro && centro.Presente == objetivo.gameObject) return centro;
    return null;
  }

  internal bool EsObjetivoDeCruceta(Unidad objetivo)
  {
    return objetivo && objetivo.isActiveAndEnabled && objetivo.CasillaPosicion && objetivo.HP_actual > 0
      && (VistaTacticaActiva ? objetivo.CasillaPosicion.RetratoTacticoVisible && Camera.main
        : objetivo.uImage && objetivo.uImage.isActiveAndEnabled)
      && !objetivo.EstaOcultoVisualmenteParaJugador()
      && !(HabilidadActiva.esMelee && objetivo.estado_Volando)
      && !(HabilidadActiva.esHostil && objetivo.ObtenerEstaEscondido() > 0)
      && (!HabilidadActivaSeleccionaCasilla() || CentroObjetivoMando(objetivo));
  }

  internal async void ConfirmarObjetivoConMando(Unidad objetivo)
  {
    if (!PuedeApuntarConMando || !lUnidadesPosiblesHabilidadActiva.Contains(objetivo)
      || !EsObjetivoDeCruceta(objetivo) || frameUltimoClickUnidadCentralizado == Time.frameCount) return;

    confirmandoObjetivoMando = true;
    frameUltimoClickUnidadCentralizado = Time.frameCount;
    try
    {
      if (HabilidadActivaSeleccionaCasilla())
        await CentroObjetivoMando(objetivo).ConfirmarCentroConMando();
      else
        await objetivo.ResolverObjetivoDirecto(HabilidadActiva);
    }
    finally
    {
      confirmandoObjetivoMando = false;
    }
  }

  private bool HabilidadActivaSeleccionaCasilla()
  {
    return HabilidadActiva != null
      && (HabilidadActiva.esZonal
        || HabilidadActiva.enArea > 0
        || HabilidadActiva.targetEspecial > 0
        || HabilidadActiva.poneTrampas
        || HabilidadActiva.poneObstaculo);
  }

  private bool PrimerColliderBajoMouseEsUnidadUObstaculo()
  {
    Camera cam = Camera.main;
    if (cam == null)
    {
      cam = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    }

    if (cam == null)
    {
      return false;
    }

    Ray ray = cam.ScreenPointToRay(EntradaPuntero.Posicion);
    int cantidadHits3D = RaycastOrdenadoPorDistancia(ray, out RaycastHit[] hits3D);

    for (int i = 0; i < cantidadHits3D; i++)
    {
      Collider collider = hits3D[i].collider;
      if (collider == null)
      {
        continue;
      }

      return collider.GetComponentInParent<Unidad>() != null
        || collider.GetComponentInParent<Obstaculo>() != null;
    }

    return false;
  }

  private static readonly RaycastHit[] bufferHitsMouse3D = new RaycastHit[64];

  private sealed class ComparadorHitPorDistancia : IComparer<RaycastHit>
  {
    public static readonly ComparadorHitPorDistancia Instancia = new ComparadorHitPorDistancia();

    public int Compare(RaycastHit a, RaycastHit b)
    {
      return a.distance.CompareTo(b.distance);
    }
  }

  // Equivale a RaycastAll + OrderBy(distance), pero sin reservar memoria en el caso normal
  // (se usa cada frame al pasar el mouse). Devuelve la cantidad valida dentro de hits.
  private static int RaycastOrdenadoPorDistancia(Ray ray, out RaycastHit[] hits)
  {
    int cantidad = Physics.RaycastNonAlloc(ray, bufferHitsMouse3D, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
    if (cantidad >= bufferHitsMouse3D.Length)
    {
      hits = Physics.RaycastAll(ray, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
      Array.Sort(hits, ComparadorHitPorDistancia.Instancia);
      return hits.Length;
    }

    hits = bufferHitsMouse3D;
    Array.Sort(bufferHitsMouse3D, 0, cantidad, ComparadorHitPorDistancia.Instancia);
    return cantidad;
  }

  private readonly Dictionary<Casilla, RawImage> botonesObjetivo = new Dictionary<Casilla, RawImage>();
  private Canvas canvasBotonesObjetivo;
  private Texture2D texturaBotonObjetivo;
  private static readonly Color ColorBaseBotonObjetivo = new Color(0.95f, 0.84f, 0.84f, 0.88f);
  private static readonly Color ColorBrilloBotonObjetivo = new Color(1f, 0.98f, 0.98f, 0.98f);

  private bool BotonesObjetivoHabilitados => SeleccionandoObjetivo
    && HabilidadActiva != null
    && unidadActiva != null
    && unidadActiva.GetComponent<IAUnidad>() == null
    && !bOcupado
    && !PausaCombateActiva
    && !vistaTacticaActiva
    && !PreviewHoverHostilActivo()
    && !HabilidadActiva.poneObstaculo;

  private Unidad ObtenerEnemigoFrontalVisible(Casilla casilla)
  {
    return casilla != null && casilla.posX == ColumnaFrontalBotonObjetivo
      && casilla.isActiveAndEnabled && casilla.Presente != null
      && casilla.Presente.TryGetComponent(out Unidad unidad)
      && unidad.HP_actual > 0f && !unidad.EstaOcultoVisualmenteParaJugador()
      && !EsAliadaDeUnidadActiva(unidad)
        ? unidad
        : null;
  }

  private Unidad ObtenerUnidadParaBotonObjetivo(Casilla casilla)
  {
    Unidad unidad = ObtenerEnemigoFrontalVisible(casilla);
    if (unidad == null || !EsUnidadObjetivoVisualHabilidadActiva(unidad)
      || (HabilidadActiva.esMelee && unidad.estado_Volando)
      || (HabilidadActiva.esHostil && unidad.ObtenerEstaEscondido() > 0)
      || (HabilidadActivaSeleccionaCasilla() && !HabilidadActiva.lCasillasafectadas.Contains(casilla)))
    {
      return null;
    }
    return unidad;
  }

  private bool EsObjetivoAgrupadoParaBoton(Casilla casilla)
  {
    Unidad objetivo = ObtenerUnidadParaBotonObjetivo(casilla);
    if (objetivo == null)
    {
      return false;
    }

    foreach (Casilla vecina in casilla.ObtenerCasillasAdyacentesEnColumna())
    {
      Unidad otroObjetivo = ObtenerUnidadParaBotonObjetivo(vecina);
      if (otroObjetivo != null && otroObjetivo != objetivo)
      {
        return true;
      }
    }

    return false;
  }

  private void ActualizarBotonesObjetivo()
  {
    Camera camara = BotonesObjetivoHabilitados ? Camera.main : null;
    if (camara == null)
    {
      if (canvasBotonesObjetivo != null)
      {
        canvasBotonesObjetivo.gameObject.SetActive(false);
      }
      return;
    }

    float diametro = Mathf.Clamp(camara.pixelHeight * 0.024f, 18f, 36f) * 1.15f;
    Unidad fuente = unidadActiva?.ObtenerFuenteProvocacionEnCurso();
    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null)
      {
        continue;
      }

      botonesObjetivo.TryGetValue(casilla, out RawImage boton);
      if ((fuente != null && casilla != fuente.CasillaPosicion) || !EsObjetivoAgrupadoParaBoton(casilla)
        || !TryUbicarBotonObjetivo(casilla, camara, diametro, out Vector2 posicion))
      {
        if (boton != null)
        {
          boton.gameObject.SetActive(false);
        }
        continue;
      }

      if (boton == null)
      {
        if (canvasBotonesObjetivo == null)
        {
          texturaBotonObjetivo = Resources.Load<Texture2D>("BotonObjetivoCombate");
          if (texturaBotonObjetivo == null)
          {
            return;
          }
          GameObject capa = new GameObject("Botones de objetivo", typeof(Canvas));
          capa.transform.SetParent(transform, false);
          canvasBotonesObjetivo = capa.GetComponent<Canvas>();
          canvasBotonesObjetivo.renderMode = RenderMode.ScreenSpaceOverlay;
          canvasBotonesObjetivo.sortingOrder = -1;
        }

        boton = new GameObject("Objetivo " + casilla.name, typeof(RawImage)).GetComponent<RawImage>();
        boton.transform.SetParent(canvasBotonesObjetivo.transform, false);
        boton.rectTransform.anchorMin = boton.rectTransform.anchorMax = Vector2.zero;
        boton.texture = texturaBotonObjetivo;
        boton.raycastTarget = false;
        botonesObjetivo.Add(casilla, boton);
      }

      boton.rectTransform.anchoredPosition = posicion;
      boton.rectTransform.sizeDelta = Vector2.one * diametro;
      boton.gameObject.SetActive(true);
    }

    if (canvasBotonesObjetivo != null)
    {
      canvasBotonesObjetivo.gameObject.SetActive(true);
      Casilla bajoMouse = EstaPunteroSobreUIExterna(soloPantalla: true) ? null : ObtenerBotonObjetivoBajoMouse();
      float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / 2.2f));
      Color colorEnReposo = Color.Lerp(ColorBaseBotonObjetivo, ColorBrilloBotonObjetivo, pulso);
      foreach (KeyValuePair<Casilla, RawImage> par in botonesObjetivo)
      {
        par.Value.color = par.Key == bajoMouse ? Color.white : colorEnReposo;
      }
    }
  }

  private bool TryUbicarBotonObjetivo(Casilla casilla, Camera camara, float diametro, out Vector2 posicion)
  {
    posicion = default;
    LadoManager lado = casilla.ladoOpuesto != null ? casilla.ladoOpuesto.GetComponent<LadoManager>() : null;
    Casilla opuesta = lado != null
      ? lado.ObtenerCasillaPorIndex(ColumnaFrontalBotonObjetivo, casilla.posY)
      : null;
    if (opuesta == null)
    {
      return false;
    }

    // La raíz de la casilla puede tener un renderer sin malla. El borde sí define su ancho visual.
    MeshRenderer mallaBorde = casilla.Borde != null ? casilla.Borde.GetComponent<MeshRenderer>() : null;
    Transform referencia;
    Bounds bordes;
    if (mallaBorde != null && mallaBorde.localBounds.size.x > 0f)
    {
      referencia = mallaBorde.transform;
      bordes = mallaBorde.localBounds;
    }
    else if (casilla.TryGetComponent(out BoxCollider superficie))
    {
      referencia = superficie.transform;
      Vector3 centroSuelo = superficie.center - Vector3.up * (superficie.size.y * 0.5f);
      bordes = new Bounds(centroSuelo, superficie.size);
    }
    else
    {
      return false;
    }

    Vector3 centroOpuesto = referencia.InverseTransformPoint(opuesta.transform.position);
    float sentido = Mathf.Sign(centroOpuesto.x - bordes.center.x);
    Vector3 bordeFrontal = bordes.center + Vector3.right * (bordes.extents.x * sentido);
    Vector3 proyectado = camara.WorldToScreenPoint(referencia.TransformPoint(bordeFrontal));
    Vector3 centroPantalla = camara.WorldToScreenPoint(referencia.TransformPoint(bordes.center));
    float ladoPantalla = Mathf.Sign(proyectado.x - centroPantalla.x);
    posicion = (Vector2)proyectado + Vector2.right * ladoPantalla * (diametro * 0.62f);
    return proyectado.z > 0f && camara.pixelRect.Contains(posicion);
  }

  private Casilla ObtenerBotonObjetivoBajoMouse()
  {
    if (!BotonesObjetivoHabilitados || canvasBotonesObjetivo == null || !canvasBotonesObjetivo.isActiveAndEnabled)
    {
      return null;
    }

    Casilla masCercana = null;
    float menorDistancia = float.PositiveInfinity;
    Vector2 mouse = EntradaPuntero.Posicion;
    foreach (KeyValuePair<Casilla, RawImage> par in botonesObjetivo)
    {
      if (!par.Value.gameObject.activeInHierarchy)
      {
        continue;
      }

      RectTransform rect = par.Value.rectTransform;
      float distancia = (mouse - rect.anchoredPosition).sqrMagnitude;
      float radio = rect.sizeDelta.x * 0.5f;
      if (distancia <= radio * radio && distancia <= menorDistancia && EsObjetivoAgrupadoParaBoton(par.Key))
      {
        menorDistancia = distancia;
        masCercana = par.Key;
      }
    }
    return masCercana;
  }

  private bool TryProcesarClickBotonObjetivo()
  {
    if (!EntradaPuntero.GetMouseButtonDown(0) || EntradaBatallaBloqueadaPorUI)
    {
      return false;
    }

    Casilla casilla = ObtenerBotonObjetivoBajoMouse();
    if (casilla == null || EstaPunteroSobreUIExterna(soloPantalla: true))
    {
      return false;
    }

    frameUltimoClickUnidadCentralizado = Time.frameCount;
    redirigiendoClickUnidadCentralizado = true;
    try
    {
      if (HabilidadActivaSeleccionaCasilla())
      {
        casilla.OnMouseOver();
        casilla.OnMouseDown();
      }
      else
      {
        ObtenerUnidadParaBotonObjetivo(casilla).OnMouseDown();
      }
    }
    finally
    {
      redirigiendoClickUnidadCentralizado = false;
    }
    return true;
  }

  private void ActualizarFadeGrupoBotonObjetivo(Casilla casilla, Unidad objetivo)
  {
    bufferFadeGrupoBotonObjetivo.Clear();
    if (casilla != null && objetivo != null)
    {
      // Un enemigo fuera del alcance de la habilidad también puede tapar al objetivo.
      for (int sentido = -1; sentido <= 1; sentido += 2)
      {
        for (int fila = casilla.posY + sentido; ; fila += sentido)
        {
          Casilla vecinaFrontal = lCasillasTotal.Find(candidata => candidata != null
            && candidata.lado == casilla.lado && candidata.posX == casilla.posX && candidata.posY == fila);
          Unidad vecina = ObtenerEnemigoFrontalVisible(vecinaFrontal);
          if (vecina == null)
          {
            break;
          }
          if (vecina != objetivo)
          {
            bufferFadeGrupoBotonObjetivo.Add(vecina);
          }
        }
      }
    }

    Unidad objetivoAnterior = unidadHoverBotonObjetivo;
    unidadHoverBotonObjetivo = objetivo;
    (unidadesConFadeGrupoBotonObjetivo, bufferFadeGrupoBotonObjetivo) =
      (bufferFadeGrupoBotonObjetivo, unidadesConFadeGrupoBotonObjetivo);

    foreach (Unidad unidad in bufferFadeGrupoBotonObjetivo)
    {
      if (!unidadesConFadeGrupoBotonObjetivo.Contains(unidad))
      {
        AplicarAlphaVisualCompuesto(unidad);
      }
    }
    if (objetivoAnterior != objetivo)
    {
      AplicarAlphaVisualCompuesto(objetivoAnterior);
    }

    foreach (Unidad unidad in unidadesConFadeGrupoBotonObjetivo)
    {
      AplicarAlphaVisualCompuesto(unidad);
    }
    AplicarAlphaVisualCompuesto(objetivo);
  }

  private void ActualizarHoverUnidadBajoMouse()
  {
    UIInfoChar infoChar = scUIInfoChar;
    bool tutorialCombateActivo = TutorialCombateActivo();
    Casilla casillaBoton = ObtenerBotonObjetivoBajoMouse();
    bool punteroSobreUIExterna = EstaPunteroSobreUIExterna(soloPantalla: casillaBoton != null);
    Unidad nuevaUnidadHover = null;
    if (!vistaTacticaActiva)
    {
      if (!punteroSobreUIExterna)
      {
        nuevaUnidadHover = casillaBoton != null
          ? ObtenerUnidadParaBotonObjetivo(casillaBoton)
          : ObtenerUnidadHoverCentralizada();
      }
      else if (tutorialCombateActivo && SeleccionandoObjetivo && !SeleccionHostilDirectaPorPuntero)
      {
        nuevaUnidadHover = ObtenerUnidadBajoMouse(true, MargenHoverUnidadPixeles);
      }
    }

    // Enemigo escondido: el puntero no lo detecta (sin hover, ficha ni amenaza).
    if (nuevaUnidadHover != null && nuevaUnidadHover.EstaOcultoVisualmenteParaJugador())
    {
      nuevaUnidadHover = null;
    }

    ActualizarFadeGrupoBotonObjetivo(casillaBoton, casillaBoton != null && !punteroSobreUIExterna ? nuevaUnidadHover : null);

    if (nuevaUnidadHover != unidadHoverBajoMouse)
    {
      if (unidadHoverBajoMouse != null)
      {
        unidadHoverBajoMouse.EstablecerMouseEncimaBarraVida(false);
        infoChar?.LimpiarHover(unidadHoverBajoMouse);
      }

      unidadHoverBajoMouse = nuevaUnidadHover;
      if (unidadHoverBajoMouse != null)
      {
        unidadHoverBajoMouse.EstablecerMouseEncimaBarraVida(true);
        if (!SeleccionandoObjetivo)
        {
          TooltipBatalla.Instance?.HideTooltipSinAnim();
        }

        infoChar?.MostrarHover(unidadHoverBajoMouse);
      }
    }

    ActualizarMarcadoHoverObjetivoHabilidad(nuevaUnidadHover, infoChar);
    ActualizarMarcadoHoverObstaculo(ObtenerObstaculoAtacableBajoPuntero(casillaBoton, punteroSobreUIExterna, nuevaUnidadHover));
  }

  private bool TutorialCombateActivo()
  {
    return scTutorialCombate != null && scTutorialCombate.tutorialCombateActivo;
  }

  private Unidad ObtenerUnidadHoverCentralizada()
  {
    if (SeleccionandoObjetivo)
    {
      if (!TutorialCombateActivo() && HabilidadActivaSeleccionaCasilla())
      {
        return null;
      }

      Unidad unidadBajoMouse = ObtenerUnidadBajoMouse(true, MargenHoverUnidadPixeles);
      if (unidadBajoMouse != null)
      {
        return unidadBajoMouse;
      }

      Casilla casillaBajoMouse = ObtenerCasillaBajoMouse();
      Unidad unidadGrande = casillaBajoMouse != null && casillaBajoMouse.Presente != null
        ? casillaBajoMouse.Presente.GetComponent<Unidad>()
        : null;
      return unidadGrande != null
        && !HabilidadActivaSeleccionaCasilla()
        && unidadGrande.bGrande
        && EsUnidadObjetivoVisualHabilidadActiva(unidadGrande)
          ? unidadGrande
          : null;
    }

    bool turnoJugador = unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null;
    if (!turnoJugador)
    {
      return ObtenerUnidadBajoMouse(true, MargenHoverUnidadPixeles);
    }

    Unidad unidadPorCollider = ObtenerUnidadBajoMouse(false);
    if (unidadPorCollider != null)
    {
      return unidadPorCollider;
    }

    Unidad unidadPorImagen = ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles);
    return EsAliadaDeUnidadActiva(unidadPorImagen) ? null : unidadPorImagen;
  }

  private bool EsAliadaDeUnidadActiva(Unidad unidad)
  {
    return unidad != null
      && unidadActiva != null
      && unidad.CasillaPosicion != null
      && unidadActiva.CasillaPosicion != null
      && unidad.CasillaPosicion.lado == unidadActiva.CasillaPosicion.lado;
  }

  private void ActualizarMarcadoHoverObjetivoHabilidad(Unidad unidadBajoMouse, UIInfoChar infoChar)
  {
    Unidad nuevaUnidadMarcada = !vistaTacticaActiva
      && SeleccionandoObjetivo
      && HabilidadActiva != null
      && EsUnidadObjetivoVisualHabilidadActiva(unidadBajoMouse)
        ? unidadBajoMouse
        : null;

    bool debeReaplicarMarcadoInfo = unidadMarcadaHoverObjetivoHabilidad != null
      && nuevaUnidadMarcada == null
      && !SeleccionandoObjetivo;

    if (unidadMarcadaHoverObjetivoHabilidad != nuevaUnidadMarcada)
    {
      LiberarPoseTurnoActivoMarcadaPorSeleccion();
      unidadMarcadaHoverObjetivoHabilidad?.Marcar(0);
      unidadMarcadaHoverObjetivoHabilidad = nuevaUnidadMarcada;
      ActivarPoseTurnoActivoMarcadaPorSeleccion();
    }

    unidadMarcadaHoverObjetivoHabilidad?.Marcar(1);

    if (debeReaplicarMarcadoInfo)
    {
      infoChar?.ReaplicarMarcadoPrioritario();
    }
  }

  private Obstaculo obstaculoMarcadoHoverObjetivo;

  private void ActualizarMarcadoHoverObstaculo(Obstaculo siguiente)
  {
    if (obstaculoMarcadoHoverObjetivo != siguiente)
    {
      obstaculoMarcadoHoverObjetivo?.MarcarAtaquePorPuntero(false);
      obstaculoMarcadoHoverObjetivo = siguiente;
    }

    obstaculoMarcadoHoverObjetivo?.MarcarAtaquePorPuntero(true);
  }

  private Obstaculo ObtenerObstaculoAtacableBajoPuntero(Casilla botonObjetivo, bool punteroSobreUI, Unidad unidadBajoPuntero)
  {
    if (!BotonesObjetivoHabilitados || !HabilidadActiva.esHostil || punteroSobreUI || botonObjetivo != null)
      return null;

    Camera camara = Camera.main;
    if (camara == null)
      camara = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    if (camara == null)
      return null;

    int cantidad = RaycastOrdenadoPorDistancia(camara.ScreenPointToRay(EntradaPuntero.Posicion), out RaycastHit[] impactos);
    Obstaculo obstaculo = null;
    for (int i = 0; i < cantidad; i++)
    {
      Collider collider = impactos[i].collider;
      if (collider == null)
        continue;
      obstaculo = collider.GetComponentInParent<Obstaculo>();
      break;
    }

    if (!EsObstaculoHostilElegibleParaCursor(obstaculo))
      return null;

    if (HabilidadActivaSeleccionaCasilla() && !TutorialCombateActivo())
    {
      // En una selección por casilla, el clic usa los obstáculos de la vista previa del centro.
      // La rama zonal sin área de Casilla.OnMouseDown resuelve solamente unidades.
      if (!HabilidadActiva.bAfectaObstaculos || HabilidadActiva.poneTrampas
        || (HabilidadActiva.enArea <= 0 && HabilidadActiva.targetEspecial <= 0))
        return null;

      Casilla centro = ObtenerCasillaBajoMouse();
      return centro != null && HabilidadActiva.lCasillasafectadas.Contains(centro)
        && (scTutorialCombate == null || scTutorialCombate.PermiteClickCasilla(centro))
        && centro.obstaculosEnCasAzul.Contains(obstaculo) ? obstaculo : null;
    }

    // El despacho centralizado y la redirección del collider mantienen prioridad para las unidades.
    if (EsEnemigoElegiblePorPuntero(unidadBajoPuntero)
      || ObtenerUnidadBajoMousePorRectImagen(EntradaPuntero.Posicion, MargenHoverUnidadPixeles) != null)
      return null;

    return lObstaculosPosiblesHabilidadActiva != null && lObstaculosPosiblesHabilidadActiva.Contains(obstaculo) ? obstaculo : null;
  }

  private bool EsObstaculoHostilElegibleParaCursor(Obstaculo obstaculo)
  {
    if (!BotonesObjetivoHabilitados || !HabilidadActiva.esHostil
      || obstaculo == null || !obstaculo.isActiveAndEnabled || obstaculo.hpCurr <= 0f
      || obstaculo.CasillaPosicion == null || obstaculo.CasillaPosicion.Presente != obstaculo.gameObject
      || unidadActiva.CasillaPosicion == null
      || obstaculo.CasillaPosicion.lado == unidadActiva.CasillaPosicion.lado
      || unidadActiva.ObtenerProvocadorVigente() != null)
      return false;

    return !DebeRestringirMeleePorInmovilizacion(unidadActiva, HabilidadActiva.esMelee)
      || EsObjetivoMeleeAdyacentePermitido(unidadActiva, obstaculo);
  }

  public bool CursorSobreObstaculoEnemigo =>
    isActiveAndEnabled && EsObstaculoHostilElegibleParaCursor(obstaculoMarcadoHoverObjetivo);

  // El marcado ya resuelve qué unidad está bajo el puntero, incluso si se superponen.
  public bool CursorSobreObjetivoEnemigo => isActiveAndEnabled
    && BotonesObjetivoHabilitados
    && HabilidadActiva.esHostil
    && EsEnemigoElegiblePorPuntero(unidadMarcadaHoverObjetivoHabilidad)
    && (!HabilidadActivaSeleccionaCasilla()
      || (ObtenerBotonObjetivoBajoMouse() == unidadMarcadaHoverObjetivoHabilidad.CasillaPosicion
        && !EstaPunteroSobreUIExterna(soloPantalla: true)));

  private bool DebeMostrarPoseTurnoActivoAlSeleccionar(Unidad unidad)
  {
    if (unidad == null || HabilidadActiva == null || !HabilidadActiva.esHostil || unidadActiva == null)
    {
      return false;
    }

    if (unidad.GetComponent<IAUnidad>() == null
      || unidad.CasillaPosicion == null
      || unidadActiva.CasillaPosicion == null)
    {
      return false;
    }

    return unidad.CasillaPosicion.lado != unidadActiva.CasillaPosicion.lado;
  }

  // Reutiliza la misma regla que el hover (habilidad hostil + objetivo IA + bando opuesto) para que
  // Habilidad.Resolver() pueda sostener la pose de "objetivo hostil" en el/los objetivo/s confirmados
  // durante todo el ataque, sin duplicar la condicion y sin tocar el mecanismo de hover existente.
  public bool DebeMantenerPoseObjetivoHostilDuranteAtaque(Unidad unidad)
  {
    return DebeMostrarPoseTurnoActivoAlSeleccionar(unidad);
  }

  private void ActivarPoseTurnoActivoMarcadaPorSeleccion()
  {
    if (poseTurnoActivoMarcadaPorSeleccion || !DebeMostrarPoseTurnoActivoAlSeleccionar(unidadMarcadaHoverObjetivoHabilidad))
    {
      return;
    }

    UnidadPoseController pose = unidadMarcadaHoverObjetivoHabilidad.GetComponent<UnidadPoseController>();
    if (pose == null || !pose.PuedeMostrarObjetivoHostil)
    {
      return;
    }

    pose.EnterPoseObjetivoHostil();
    poseTurnoActivoMarcadaPorSeleccion = true;
  }

  private void LiberarPoseTurnoActivoMarcadaPorSeleccion()
  {
    if (!poseTurnoActivoMarcadaPorSeleccion)
    {
      return;
    }

    UnidadPoseController pose = unidadMarcadaHoverObjetivoHabilidad != null
      ? unidadMarcadaHoverObjetivoHabilidad.GetComponent<UnidadPoseController>()
      : null;
    pose?.ExitPoseObjetivoHostil();
    poseTurnoActivoMarcadaPorSeleccion = false;
  }

  private PointerEventData pointerDataReutilizable;
  private EventSystem eventSystemPointerDataReutilizable;

  // Evita crear un PointerEventData nuevo en cada consulta de hover/click (se llama por frame).
  private PointerEventData ObtenerPointerDataReutilizable(Vector2 posicion)
  {
    EventSystem eventSystemActual = EventSystem.current;
    if (pointerDataReutilizable == null || eventSystemPointerDataReutilizable != eventSystemActual)
    {
      pointerDataReutilizable = new PointerEventData(eventSystemActual);
      eventSystemPointerDataReutilizable = eventSystemActual;
    }

    pointerDataReutilizable.position = posicion;
    return pointerDataReutilizable;
  }

  internal bool EstaPunteroSobreUIExterna(bool soloPantalla = false)
  {
    if (EventSystem.current == null)
    {
      return false;
    }

    PointerEventData pointerData = ObtenerPointerDataReutilizable(EntradaPuntero.Posicion);

    resultadosRaycastUnidadBajoMouse.Clear();
    EventSystem.current.RaycastAll(pointerData, resultadosRaycastUnidadBajoMouse);
    for (int i = 0; i < resultadosRaycastUnidadBajoMouse.Count; i++)
    {
      GameObject go = resultadosRaycastUnidadBajoMouse[i].gameObject;
      if (go == null)
      {
        continue;
      }

      if (soloPantalla)
      {
        Canvas canvasGrafico = go.GetComponentInParent<Canvas>();
        if (canvasGrafico != null && canvasGrafico.rootCanvas.renderMode != RenderMode.WorldSpace)
        {
          return true;
        }
        continue;
      }

      UIEstadoCuadro estadoBarraVida = go.GetComponentInParent<UIEstadoCuadro>();
      if (estadoBarraVida != null && estadoBarraVida.debarravida)
      {
        return true;
      }

      if (go.GetComponentInParent<Unidad>() != null)
      {
        return false;
      }

      Canvas canvas = go.GetComponentInParent<Canvas>();
      return canvas != null && canvas.renderMode != RenderMode.WorldSpace;
    }

    return false;
  }

  private void ResolverFilasEstadosCompactas()
  {
    filasEstadosPantalla.Clear();
    foreach (Unidad unidad in lUnidadesTotal)
    {
      if (unidad == null || !unidad.gameObject.activeInHierarchy || unidad.EstaOcultoVisualmenteParaJugador())
        continue;

      UnidadCanvas visual = unidad.ObtenerUnidadCanvas();
      if (visual != null && visual.TryObtenerFilaEstados(out UnidadCanvas.FilaEstadosPantalla fila))
        filasEstadosPantalla.Add(fila);
    }

    // Regla simple: en vista compacta se ven hasta 3 estados y el resto va a un contador "+N".
    // La fila se muestra completa en el turno de la unidad, cuando es el objetivo seleccionado o
    // mientras el puntero esta sobre la unidad o sobre sus estados (ver UnidadCanvas.EstadosExpandidos).
    foreach (UnidadCanvas.FilaEstadosPantalla fila in filasEstadosPantalla)
    {
      int estadosVisibles = fila.Prioritaria || fila.Cantidad <= MaxEstadosCompactos
        ? fila.Cantidad
        : MaxEstadosCompactos;
      fila.Visual.MostrarEstadosVisibles(estadosVisibles);
    }
  }

  private const int MaxEstadosCompactos = 3;

  private void MostrarAvisoModoCombate()
  {
    if (textoModoCombate == null)
    {
      Canvas canvas = UICanvasTurnoJugador != null ? UICanvasTurnoJugador.GetComponentInParent<Canvas>(true) : null;
      if (canvas == null && txtLog != null)
        canvas = txtLog.GetComponentInParent<Canvas>(true);
      if (canvas == null)
        return;

      var aviso = new GameObject("Aviso de modo de combate", typeof(RectTransform), typeof(TextMeshProUGUI));
      var rect = (RectTransform)aviso.transform;
      rect.SetParent(canvas.rootCanvas.transform, false);
      rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
      rect.anchoredPosition = new Vector2(0f, 190f);
      rect.sizeDelta = new Vector2(420f, 48f);

      textoModoCombate = aviso.GetComponent<TextMeshProUGUI>();
      TMP_FontAsset fuente = Resources.Load<TMP_FontAsset>(ArteInfoBatalla.Fuente);
      if (fuente != null)
        textoModoCombate.font = fuente;
      textoModoCombate.fontSize = 32f;
      textoModoCombate.alignment = TextAlignmentOptions.Center;
      textoModoCombate.color = ArteInfoBatalla.Marfil;
      textoModoCombate.raycastTarget = false;

      var anim = UIFadeSlideUtility.Ensure(aviso);
      anim.SetDurations(0.10f, 0.25f);
      anim.SetOffsets(Vector2.zero, Vector2.zero);
      UIFadeSlideUtility.HideImmediate(aviso);
    }

    textoModoCombate.transform.SetAsLastSibling();
    textoModoCombate.text = vistaCombateExtendida
      ? BitacoraTextos.T("Modo extendido", "Extended mode", "Modo estendido", "详细模式")
      : BitacoraTextos.T("Modo compacto", "Compact mode", "Modo compacto", "简略模式");
    UIFadeSlideUtility.Show(textoModoCombate.gameObject);
    if (avisoModoCombate != null)
      StopCoroutine(avisoModoCombate);
    avisoModoCombate = StartCoroutine(OcultarAvisoModoCombate());
  }

  private IEnumerator OcultarAvisoModoCombate()
  {
    yield return new WaitForSecondsRealtime(1.25f);
    if (textoModoCombate != null)
      UIFadeSlideUtility.Hide(textoModoCombate.gameObject);
    avisoModoCombate = null;
  }

  public void ActivarVistaTactica(bool activa)
  {
    if (vistaTacticaActiva == activa)
    {
      RefrescarVistaTactica();
      return;
    }

    vistaTacticaActiva = activa;
    RefrescarVistaTactica();
  }

  public void RefrescarVistaTactica()
  {
    HashSet<Unidad> unidadesVistaTactica = new HashSet<Unidad>();
    foreach (Unidad unidad in lUnidadesTotal)
    {
      if (unidad == null)
      {
        continue;
      }

      unidadesVistaTactica.Add(unidad);
    }

    if (lCasillasTotal == null)
    {
      return;
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null)
      {
        continue;
      }

      Unidad unidadPresente = casilla.Presente != null ? casilla.Presente.GetComponent<Unidad>() : null;
      if (unidadPresente != null)
      {
        unidadesVistaTactica.Add(unidadPresente);
      }

      casilla.ActualizarVistaTactica(vistaTacticaActiva);
    }

    foreach (Unidad unidad in unidadesVistaTactica)
    {
      unidad.AplicarVistaTactica(vistaTacticaActiva);
    }
  }

  internal bool AdmiteOrdenesMando => isActiveAndEnabled && !Hotkeys.TutorialBattle && !Hotkeys.Capturing
    && !EntradaTextoUI.BloquearAtajos && !EntradaBatallaBloqueadaPorUI && !PausaCombateActiva && !EsperaPorLecturaLogActiva;

  internal bool MuestraFinTurnoMando => unidadActiva && !unidadActiva.GetComponent<IAUnidad>()
    && !unidadActiva.TurnoInterrumpidoPorDerribo && !bOcupado && !SeleccionandoObjetivo
    && (!scUIInfoChar || !scUIInfoChar.unidadFijadaActual);

  // Se puede reanudar la marcha cuando termina la acción, aunque siga visible su descripción.
  internal bool PuedeDarPasoConMando => MuestraFinTurnoMando && !confirmandoObjetivoMando && !HayContraataquesPendientes;

  internal bool PuedeCancelarObjetivoConMando => unidadActiva && HabilidadActiva && !PausaCombateActiva
    && !EntradaBatallaBloqueadaPorUI && !Hotkeys.TutorialBattle && !EsperaPorLecturaLogActiva
    && (!scUIInfoChar || !scUIInfoChar.unidadFijadaActual);

  private void AbrirOpcionesDesdeCombate()
  {
    AdministradorEscenas administradorEscenas = CampaignManager.Instance != null
      ? CampaignManager.Instance.scAdministradorEscenas
      : null;

    if (administradorEscenas == null)
    {
      return;
    }

    administradorEscenas.RefrescarUICompartidaSegunEscena();
    administradorEscenas.abrirOpciones();
  }

  private bool CerrarOpcionesSiEstanAbiertasEnCombate()
  {
    AdministradorEscenas administradorEscenas = CampaignManager.Instance != null
      ? CampaignManager.Instance.scAdministradorEscenas
      : null;

    if (administradorEscenas == null || administradorEscenas.MenuOpciones == null || !administradorEscenas.MenuOpciones.activeInHierarchy)
    {
      return false;
    }

    administradorEscenas.MenuOpciones.SetActive(false);
    return true;
  }

  private void LateUpdate()
  {
    bool bloqueoUI = EntradaBatallaBloqueadaPorUI;
    var escenaUI = CampaignManager.Instance ? CampaignManager.Instance.scAdministradorEscenas : ObtenerAdministradorEscenasActual();
    VinetaBatalla.ActualizarProvocacion(this, bloqueoUI || (escenaUI && escenaUI.escenaActual != 1));
    if (bloqueoUI)
    {
      if (canvasBotonesObjetivo != null)
      {
        canvasBotonesObjetivo.gameObject.SetActive(false);
      }
      LimpiarPreviewAmenazaMeleeIA();
      LimpiarInteraccionCampoPorUI();
      return;
    }

    FiltrarObjetivosActivosPorProvocacion();

    FiltrarObjetivosActivosMeleePorInmovilizacion();

    ActualizarBotonesObjetivo();
    ActualizarHoverUnidadBajoMouse();
    if (VistaCombateCompacta)
      ResolverFilasEstadosCompactas();
    SincronizarMarcasHabilidadActiva();
    Unidad hover = unidadHoverBajoMouse;
    scUIBarraOrdenTurno?.MostrarHoverHostil(hover != null && hover.isActiveAndEnabled
      && hover.HP_actual > 0f && hover.EsEnemigoParaJugador()
      && !hover.EstaOcultoVisualmenteParaJugador() && hover.TieneMarcaHostilVisible ? hover : null);
    ActualizarTextoSeleccionObjetivo();
    ActualizarPreviewAmenazaMeleeIA();
  }

  public bool EntradaBatallaBloqueadaPorUI
  {
    get
    {
      AdministradorEscenas administradorEscenas = CampaignManager.Instance != null
        ? CampaignManager.Instance.scAdministradorEscenas
        : ObtenerAdministradorEscenasActual();

      return IntroBatallaActiva
        || OpcionesCargarPlayerPrefsUI.HayAbierta // cualquier ventana de Opciones abierta bloquea el campo de batalla
        || (scTutorialCombate != null && scTutorialCombate.EsPasoSeleccionBallesta())
        || (administradorEscenas != null
          && ((administradorEscenas.MenuOpciones != null && administradorEscenas.MenuOpciones.activeInHierarchy)
            || administradorEscenas.HandbookBatallaAbierto));
    }
  }

  private void LimpiarInteraccionCampoPorUI()
  {
    scUIBarraOrdenTurno?.MostrarHoverHostil(null);
    ActualizarMarcadoHoverObstaculo(null);
    LimpiarFadeHoverObjetivoHabilidad();
    ActualizarFadeGrupoBotonObjetivo(null, null);
    LimpiarPreviewHoverHostil();

    if (unidadMarcadaHoverObjetivoHabilidad != null)
    {
      LiberarPoseTurnoActivoMarcadaPorSeleccion();
      unidadMarcadaHoverObjetivoHabilidad.Marcar(0);
      unidadMarcadaHoverObjetivoHabilidad = null;
    }

    if (unidadHoverBajoMouse != null)
    {
      unidadHoverBajoMouse.EstablecerMouseEncimaBarraVida(false);
      scUIInfoChar?.LimpiarHover(unidadHoverBajoMouse);
      unidadHoverBajoMouse = null;
    }
  }

  private void DebugObjetosBajoMouse()
  {
    List<string> lineasDebug = new List<string>();
    Vector3 mousePos = EntradaPuntero.Posicion;
    lineasDebug.Add("[MouseDebug] Posicion mouse: " + mousePos);

    if (EventSystem.current != null)
    {
      PointerEventData pointerData = new PointerEventData(EventSystem.current)
      {
        position = mousePos
      };

      List<RaycastResult> resultadosUI = new List<RaycastResult>();
      EventSystem.current.RaycastAll(pointerData, resultadosUI);
      lineasDebug.Add("[MouseDebug] UI hits: " + resultadosUI.Count + " | IsPointerOverGameObject: " + EventSystem.current.IsPointerOverGameObject());

      for (int i = 0; i < resultadosUI.Count && i < maxHitsDebugBajoMouse; i++)
      {
        RaycastResult hit = resultadosUI[i];
        lineasDebug.Add("  UI[" + i + "] " + DescribirJerarquia(hit.gameObject) + " | dist=" + hit.distance.ToString("0.###") + " | sort=" + hit.sortingOrder + " | layer=" + LayerMask.LayerToName(hit.gameObject.layer));
      }
    }
    else
    {
      lineasDebug.Add("[MouseDebug] Sin EventSystem activo.");
    }

    Camera cam = Camera.main;
    if (cam == null)
    {
      cam = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    }

    if (cam == null)
    {
      lineasDebug.Add("[MouseDebug] Sin camara activa para raycast 3D.");
      Debug.Log(string.Join("\n", lineasDebug));
      return;
    }

    Ray ray = cam.ScreenPointToRay(mousePos);
    RaycastHit[] hits3D = Physics.RaycastAll(ray, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
      .OrderBy(h => h.distance)
      .ToArray();

    lineasDebug.Add("[MouseDebug] 3D hits: " + hits3D.Length + " | camara: " + cam.name);
    for (int i = 0; i < hits3D.Length && i < maxHitsDebugBajoMouse; i++)
    {
      RaycastHit hit = hits3D[i];
      GameObject go = hit.collider != null ? hit.collider.gameObject : null;
      if (go == null)
      {
        continue;
      }

      lineasDebug.Add(
        "  3D[" + i + "] " + DescribirJerarquia(go)
        + " | collider=" + hit.collider.GetType().Name
        + " | dist=" + hit.distance.ToString("0.###")
        + " | layer=" + LayerMask.LayerToName(go.layer)
        + " | tag=" + go.tag);
    }

    Debug.Log(string.Join("\n", lineasDebug));
  }

  private void ActualizarFadeHoverObjetivoHabilidadPorMouse()
  {
    if (!SeleccionandoObjetivo || HabilidadActiva == null)
    {
      LimpiarFadeHoverObjetivoHabilidad();
      return;
    }

    Casilla casillaBajoMouse = ObtenerBotonObjetivoBajoMouse();
    if (casillaBajoMouse != null && !EstaPunteroSobreUIExterna(soloPantalla: true))
    {
      casillaBajoMouse.OnMouseOver();
      return;
    }

    if (!TutorialCombateActivo() && HabilidadActivaSeleccionaCasilla())
    {
      casillaBajoMouse = ObtenerCasillaBajoMouse();
    }
    else
    {
      Unidad unidadBajoMouse = ObtenerUnidadBajoMouse();
      casillaBajoMouse = unidadBajoMouse != null ? unidadBajoMouse.CasillaPosicion : ObtenerCasillaBajoMouse();
    }

    if (casillaBajoMouse == null)
    {
      LimpiarFadeHoverObjetivoHabilidad();
      return;
    }

    casillaBajoMouse.OnMouseOver();
  }

  private Unidad ObtenerUnidadBajoMouse(bool incluirImagenYUI = true, float margenPantallaPixeles = 0f)
  {
    Vector3 mousePos = EntradaPuntero.Posicion;
    if (incluirImagenYUI)
    {
      if (EventSystem.current != null)
      {
        PointerEventData pointerData = ObtenerPointerDataReutilizable(mousePos);

        resultadosRaycastUnidadBajoMouse.Clear();
        EventSystem.current.RaycastAll(pointerData, resultadosRaycastUnidadBajoMouse);
        for (int i = 0; i < resultadosRaycastUnidadBajoMouse.Count; i++)
        {
          GameObject go = resultadosRaycastUnidadBajoMouse[i].gameObject;
          if (go == null)
          {
            continue;
          }

          UIEstadoCuadro estadoBarraVida = go.GetComponentInParent<UIEstadoCuadro>();
          if (estadoBarraVida != null && estadoBarraVida.debarravida)
          {
            return null;
          }

          Unidad unidadUI = go.GetComponentInParent<Unidad>();
          if (unidadUI != null)
          {
            return unidadUI;
          }
        }
      }

      Unidad unidadPorRect = ObtenerUnidadBajoMousePorRectImagen(mousePos, margenPantallaPixeles);
      if (unidadPorRect != null)
      {
        return unidadPorRect;
      }
    }

    Camera cam = Camera.main;
    if (cam == null)
    {
      cam = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    }

    if (cam == null)
    {
      return null;
    }

    Ray ray = cam.ScreenPointToRay(mousePos);
    int cantidadHits3D = RaycastOrdenadoPorDistancia(ray, out RaycastHit[] hits3D);

    for (int i = 0; i < cantidadHits3D; i++)
    {
      Collider collider = hits3D[i].collider;
      if (collider == null)
      {
        continue;
      }

      Unidad unidad3D = collider.GetComponentInParent<Unidad>();
      if (unidad3D != null)
      {
        return unidad3D;
      }
    }

    return null;
  }

  private Unidad ObtenerUnidadBajoMousePorRectImagen(Vector3 mousePos, float margenPantallaPixeles = 0f)
  {
    if (lUnidadesTotal == null || lUnidadesTotal.Count == 0)
    {
      return null;
    }

    Unidad mejorUnidad = null;
    float mejorDistancia = float.MaxValue;
    bool limitarAObjetivosValidos = SeleccionandoObjetivo && HabilidadActiva != null;

    foreach (Unidad unidad in lUnidadesTotal)
    {
      if (unidad == null
        || unidad.uImage == null
        || !unidad.gameObject.activeInHierarchy
        || !unidad.uImage.gameObject.activeInHierarchy
        || !unidad.uImage.enabled
        || unidad.EstaOcultoVisualmenteParaJugador()
        || (limitarAObjetivosValidos
          && (lUnidadesPosiblesHabilidadActiva == null
            || !lUnidadesPosiblesHabilidadActiva.Contains(unidad))))
      {
        continue;
      }

      RectTransform rect = unidad.uImage.rectTransform;
      Camera camaraUI = ObtenerCamaraParaRectTransform(unidad.uImage.canvas);
      if (!EstaDentroDelRectImagen(rect, mousePos, camaraUI, margenPantallaPixeles))
      {
        continue;
      }

      Vector3 puntoBase = rect.TransformPoint(new Vector3(rect.rect.center.x, rect.rect.yMin + rect.rect.height * 0.2f));
      Vector3 puntoBasePantalla = RectTransformUtility.WorldToScreenPoint(camaraUI, puntoBase);
      float distancia = (puntoBasePantalla - mousePos).sqrMagnitude;
      if (distancia < mejorDistancia)
      {
        mejorDistancia = distancia;
        mejorUnidad = unidad;
      }
    }

    return mejorUnidad;
  }

  private static bool EstaDentroDelRectImagen(RectTransform rect, Vector2 puntoPantalla, Camera camaraUI, float margenPantallaPixeles)
  {
    if (margenPantallaPixeles <= 0f)
    {
      return RectTransformUtility.RectangleContainsScreenPoint(rect, puntoPantalla, camaraUI);
    }

    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, puntoPantalla, camaraUI, out Vector2 puntoLocal))
    {
      return false;
    }

    Rect rectLocal = rect.rect;
    Vector3 centroLocal = rectLocal.center;
    float anchoPantalla = Vector2.Distance(
      RectTransformUtility.WorldToScreenPoint(camaraUI, rect.TransformPoint(new Vector3(rectLocal.xMin, centroLocal.y))),
      RectTransformUtility.WorldToScreenPoint(camaraUI, rect.TransformPoint(new Vector3(rectLocal.xMax, centroLocal.y))));
    float altoPantalla = Vector2.Distance(
      RectTransformUtility.WorldToScreenPoint(camaraUI, rect.TransformPoint(new Vector3(centroLocal.x, rectLocal.yMin))),
      RectTransformUtility.WorldToScreenPoint(camaraUI, rect.TransformPoint(new Vector3(centroLocal.x, rectLocal.yMax))));

    float margenLocalX = margenPantallaPixeles * rectLocal.width / Mathf.Max(anchoPantalla, 0.001f);
    float margenLocalY = margenPantallaPixeles * rectLocal.height / Mathf.Max(altoPantalla, 0.001f);
    return puntoLocal.x >= rectLocal.xMin - margenLocalX
      && puntoLocal.x <= rectLocal.xMax + margenLocalX
      && puntoLocal.y >= rectLocal.yMin - margenLocalY
      && puntoLocal.y <= rectLocal.yMax + margenLocalY;
  }

  private Camera ObtenerCamaraParaRectTransform(Canvas canvas)
  {
    if (canvas != null)
    {
      if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
      {
        return null;
      }

      if (canvas.worldCamera != null)
      {
        return canvas.worldCamera;
      }
    }

    Camera cam = Camera.main;
    if (cam == null)
    {
      cam = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    }

    return cam;
  }

  private Casilla ObtenerCasillaBajoMouse()
  {
    Vector3 mousePos = EntradaPuntero.Posicion;
    Camera cam = Camera.main;
    if (cam == null)
    {
      cam = Camera.allCameras.FirstOrDefault(c => c != null && c.enabled);
    }

    if (cam == null)
    {
      return null;
    }

    Ray ray = cam.ScreenPointToRay(mousePos);
    int cantidadHits3D = RaycastOrdenadoPorDistancia(ray, out RaycastHit[] hits3D);

    for (int i = 0; i < cantidadHits3D; i++)
    {
      Collider collider = hits3D[i].collider;
      if (collider == null)
      {
        continue;
      }

      Casilla casilla = collider.GetComponentInParent<Casilla>();
      if (casilla != null)
      {
        return casilla;
      }
    }

    return null;
  }

  private static string DescribirJerarquia(GameObject go)
  {
    if (go == null)
    {
      return "(null)";
    }

    List<string> nombres = new List<string>();
    Transform actual = go.transform;
    while (actual != null)
    {
      nombres.Add(actual.name);
      actual = actual.parent;
    }

    nombres.Reverse();
    return string.Join("/", nombres);
  }

  private void FiltrarObjetivosActivosPorProvocacion()
  {
    if (!SeleccionandoObjetivo || HabilidadActiva == null || unidadActiva == null)
    {
      return;
    }

    if (!HabilidadActiva.esHostil)
    {
      return;
    }

    // Las listas de área siguen incluyendo a quienes queden dentro del efecto.
    // Los controles de selección sólo ofrecen el centro real del provocador.
    if (unidadActiva.ObtenerFuenteProvocacionEnCurso() != null) return;
    Unidad provocador = unidadActiva.ObtenerProvocadorVigente();
    if (provocador == null)
    {
      return;
    }

    if (lUnidadesPosiblesHabilidadActiva != null)
    {
      int cantidadAnterior = lUnidadesPosiblesHabilidadActiva.Count;
      lUnidadesPosiblesHabilidadActiva.RemoveAll(unidadObjetivo => unidadObjetivo != provocador);
      if (cantidadAnterior != lUnidadesPosiblesHabilidadActiva.Count)
      {
        ActualizarVisibilidadBarrasVidaObjetivos();
      }
    }

    if (lObstaculosPosiblesHabilidadActiva != null)
    {
      lObstaculosPosiblesHabilidadActiva.Clear();
    }
  }

  private void FiltrarObjetivosActivosMeleePorInmovilizacion()
  {
    if (!SeleccionandoObjetivo || HabilidadActiva == null || unidadActiva == null)
    {
      return;
    }

    if (HabilidadActiva is CargaDeEstoque)
    {
      return;
    }

    if (!DebeRestringirMeleePorInmovilizacion(unidadActiva, HabilidadActiva.esMelee))
    {
      return;
    }

    if (lUnidadesPosiblesHabilidadActiva != null)
    {
      int cantidadAnterior = lUnidadesPosiblesHabilidadActiva.Count;
      lUnidadesPosiblesHabilidadActiva.RemoveAll(unidadObjetivo => !EsObjetivoMeleeAdyacentePermitido(unidadActiva, unidadObjetivo));
      if (cantidadAnterior != lUnidadesPosiblesHabilidadActiva.Count)
      {
        ActualizarVisibilidadBarrasVidaObjetivos();
      }
    }

    if (lObstaculosPosiblesHabilidadActiva != null)
    {
      lObstaculosPosiblesHabilidadActiva.RemoveAll(obstaculoObjetivo => !EsObjetivoMeleeAdyacentePermitido(unidadActiva, obstaculoObjetivo));
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null)
      {
        continue;
      }

      bool estabaMarcadaComoAlcanzable = casilla.TieneCapaHostilActiva();
      casilla.DesactivarCapaColorNegro();
      if (estabaMarcadaComoAlcanzable && EsCasillaMeleeAdyacentePermitida(unidadActiva, casilla))
      {
        casilla.ActivarCapaColorRojo();
      }
      else
      {
        casilla.DesactivarCapaColorRojo();
      }
    }
  }

  private void ActualizarTextoSeleccionObjetivo()
  {
    if (txtSeleccionaobj == null)
    {
      return;
    }

    if (!SeleccionandoObjetivo || HabilidadActiva == null)
    {
      txtSeleccionaobj.SetActive(false);
      return;
    }

    TextMeshProUGUI tmp = txtSeleccionaobj.GetComponentInChildren<TextMeshProUGUI>(true);

    bool hayObjetivos = (lUnidadesPosiblesHabilidadActiva != null && lUnidadesPosiblesHabilidadActiva.Count > 0) ||
                        (lObstaculosPosiblesHabilidadActiva != null && lObstaculosPosiblesHabilidadActiva.Count > 0);

    txtSeleccionaobj.SetActive(true);

    if (PreviewHoverHostilActivo())
    {
      if (tmp != null)
      {
        tmp.text = TRADU.i != null ? TRADU.i.Traducir("Preview") : "Preview";
        tmp.color = new Color(1f, 0.82f, 0.35f);
      }
      return;
    }

    bool permiteCasillaVacia = HabilidadActiva is CorteHorizontal
      && HabilidadActiva.lCasillasafectadas.Count > 0
      && !DebeRestringirMeleePorInmovilizacion(unidadActiva, HabilidadActiva.esMelee)
      && (unidadActiva == null || unidadActiva.ObtenerProvocadorVigente() == null);
    if (!hayObjetivos && !permiteCasillaVacia)
    {
      if (HabilidadActiva.esHostil)
      {
        Unidad provocador = unidadActiva != null ? unidadActiva.ObtenerProvocadorVigente() : null;
        if (provocador == null && unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null)
        {
          TutorialTooltipManager.TryShow(TooltipHostilSinObjetivosId);
        }

        if (tmp != null)
        {
          if (provocador != null)
          {
            string nombreProvocador = TRADU.i != null ? TRADU.i.Traducir(provocador.uNombre) : provocador.uNombre;
            tmp.text = TRADU.i.Traducir("Provocado: solo puedes atacar a ") + nombreProvocador + ".";
          }
          else
          {
            tmp.text = BitacoraTextos.T(
              "Sin objetivos al alcance. Acércate o cambia de habilidad.",
              "No targets in reach. Move closer or choose another ability.",
              "Sem alvos ao alcance. Aproxime-se ou escolha outra habilidade.",
              "范围内没有目标。请靠近或选择其他技能。");
          }
          tmp.color = Color.red;
        }
      }
      else
      {
        txtSeleccionaobj.SetActive(false);
      }
      return;
    }

    if (tmp != null)
    {
      tmp.text = EntradaMando.MostrarGlifos && AdmiteOrdenesMando && (!scUIInfoChar || !scUIInfoChar.unidadFijadaActual)
        && ObjetivoAutomatico() != null
        ? GlifosTMP.Etiqueta(GlifoMando.Norte) + " " + BitacoraTextos.T("Confirmar", "Confirm", "Confirmar", "确认")
        : TRADU.i.Traducir("Selecciona un objetivo.");
      tmp.color = HabilidadActiva.esHostil ? Color.red : new Color(0.55f, 0.75f, 1f);
    }
  }

  private void SincronizarMarcasHabilidadActiva()
  {
    if (HabilidadActiva == null)
    {
      return;
    }

    if (SeleccionandoObjetivo)
    {
      if (PreviewHoverHostilActivo())
      {
        HabilidadActiva.SincronizarMarcasUnidadesPosibles(unidadesPosiblesPreviewHoverHostil);
      }
      else
      {
        HabilidadActiva.SincronizarMarcasUnidadesPosibles();
      }
    }
    else
    {
      HabilidadActiva.LimpiarMarcasUnidadesPosibles();
    }
  }

  private void ManejarHotkeysHabilidadesJugador(bool soloHotkeyDos)
  {
    if (unidadActiva == null || scUIBotonesHab == null)
    {
      return;
    }

    if (unidadActiva.GetComponent<IAUnidad>() != null)
    {
      return;
    }

    for (int i = 0; i < _habilidadHotkeys.Length; i++)
    {
      if (soloHotkeyDos && i != 1)
      {
        continue;
      }

      if (Hotkeys.Down(HotkeyAction.BattleSkill1 + i))
      {
        scUIBotonesHab.ActivarHabilidadPorHotkeyIndex(i);
        break;
      }
    }

    if (_requiereActualizarBotones && (HabilidadActiva == null || !SeleccionandoObjetivo))
    {
      _requiereActualizarBotones = false;
      scUIBotonesHab?.ActualizarBotonesHabilidad();
    }
  }

  private Unidad ObjetivoAutomatico()
  {
    if (!SeleccionandoObjetivo || HabilidadActiva == null || unidadActiva == null || bOcupado)
    {
      return null;
    }

    if (HabilidadActiva.esZonal
      || HabilidadActiva.poneTrampas
      || HabilidadActiva.poneObstaculo
      || HabilidadActiva.targetEspecial > 0)
    {
      return null;
    }

    if (lObstaculosPosiblesHabilidadActiva != null && lObstaculosPosiblesHabilidadActiva.Count > 0)
    {
      return null;
    }

    if (lUnidadesPosiblesHabilidadActiva == null)
    {
      return null;
    }

    Unidad usuario = HabilidadActiva.scEstaUnidad ? HabilidadActiva.scEstaUnidad : unidadActiva;
    if (lUnidadesPosiblesHabilidadActiva.Count == 0) return null;
    foreach (var posible in lUnidadesPosiblesHabilidadActiva)
      if (posible != usuario) return null;
    return usuario;
  }

  public bool TryConfirmarHabilidadAutoObjetivo()
  {
    var objetivo = ObjetivoAutomatico();
    if (!objetivo) return false;
    _ = HabilidadActiva.Resolver(new List<object> { objetivo });
    return true;
  }


  /* public void OpacarCasillasMelee()
  {
     if (HabilidadActiva.esMelee && unidadActiva.GetComponent<Unidad>().CasillaPosicion.posX == 3)
     {
         LadoManager ladoOpuesto = unidadActiva.CasillaPosicion.ladoOpuesto.GetComponent<LadoManager>();

         if (!HayUnidadEnColumna(ladoOpuesto, 3))
         {
             OscurecerCasillasEnColumna(ladoOpuesto, 3);
         }
         if (!HayUnidadEnColumna(ladoOpuesto, 2) && !HayUnidadEnColumna(ladoOpuesto, 3))
         {
             OscurecerCasillasEnColumna(ladoOpuesto, 2);
         }
     }
  }
 */
  bool HayUnidadEnColumna(LadoManager lado, int columna)
  {
    foreach (Transform cas in lado.transform)
    {
      Casilla scCas = cas.GetComponent<Casilla>();
      if (scCas.posX == columna && scCas.Presente != null && scCas.Presente.GetComponent<Unidad>())
      {
        return true;
      }
    }
    return false;
  }
  /*
  void OscurecerCasillasEnColumna(LadoManager lado, int columna)
  {
      foreach (Transform cas in lado.transform)
      {
          Casilla scCas = cas.GetComponent<Casilla>();
          if (scCas.posX == columna)
          {
              scCas.ActivarCapaColorNegro();
          }
      }
  }   */

  public void UIActivarCanvas0Jugadoro1AI(int value)
  {
    if (value == 0 && pausaManualCombateActiva)
    {
      SetPausaManualCombate(false);
    }

    bool mostrarSeparadorAliados = value == 0 || value == 2;
    if (SeparadorAliados != null)
    {
      SeparadorAliados.SetActive(mostrarSeparadorAliados);
    }
    if (SeparadorEnemigos != null)
    {
      SeparadorEnemigos.SetActive(value == 1);
    }

    if (value == 0) //Jugador
    {
      UICanvasTurnoJugador.SetActive(true);
      UICanvasTurnoAI.transform.GetChild(0).gameObject.SetActive(false);
      UICanvasTurnoAI.transform.GetChild(1).gameObject.SetActive(false);
      UIGOPasarTurno.SetActive(true);

    }
    else if (value == 1)//Enemigo
    {
      UICanvasTurnoJugador.SetActive(false);
      UICanvasTurnoAI.transform.GetChild(0).gameObject.SetActive(true);
      UICanvasTurnoAI.transform.GetChild(1).gameObject.SetActive(false);
      UIGOPasarTurno.SetActive(false);

    }
    else if (value == 2)//Aliado
    {
      UICanvasTurnoJugador.SetActive(false);
      UICanvasTurnoAI.transform.GetChild(0).gameObject.SetActive(false);
      UICanvasTurnoAI.transform.GetChild(1).gameObject.SetActive(true);
      UIGOPasarTurno.SetActive(false);

    }

  }

  public void ReducirDuracionTrampasDeUnidad(Unidad creador)
  {
    if (creador == null) { return; }

    foreach (Transform trans in ladoA.transform)
    {
      ReduceDuracionTrampasCasillas(trans, creador);
    }
    foreach (Transform trans in ladoB.transform)
    {
      ReduceDuracionTrampasCasillas(trans, creador);
    }
  }

  void ReduceDuracionTrampasCasillas(Transform trans, Unidad creador)
  {
    // Obtener todos los componentes Trampa en el objeto y sus hijos
    Trampa[] trampas = trans.GetComponentsInChildren<Trampa>();

    foreach (Trampa trmp in trampas)
    {
      // Reduce la duracion solo para las trampas del creador
      if (trmp.unidadCreadora == creador)
      {
        trmp.ReducirDuracion(1);
      }
    }
  }

  public GameObject goCamara;

  public bool seTilteo = false;
  [Header("Camara - seleccion de habilidades")]
  [SerializeField, Tooltip("Activa el giro sutil de la camara hacia el lado enemigo al seleccionar un boton de habilidad hostil.")]
  private bool tiltCamaraSeleccionHabilidadActivo = true;
  [SerializeField, Tooltip("Angulo en grados del giro lateral al seleccionar una habilidad hostil. Valores chicos evitan bamboleo.")]
  private float tiltCamaraSeleccionAngulo = 2.4f;
  [SerializeField, Tooltip("Duracion en segundos para entrar al tilt de seleccion.")]
  private float tiltCamaraSeleccionEntradaDuracion = 0.22f;
  [SerializeField, Tooltip("Duracion en segundos para volver del tilt cuando no hay zoom de habilidad integrando la salida.")]
  private float tiltCamaraSeleccionSalidaDuracion = 0.34f;
  [Header("Camara - foco de habilidades")]
  [SerializeField, Tooltip("Activa el zoom/paneo sutil al resolver habilidades.")]
  private bool focoCamaraHabilidadesActivo = true;
  [SerializeField, Tooltip("Si esta activo, las habilidades de IA tambien usan el foco de camara.")]
  private bool focoCamaraIncluyeIA = true;
  [SerializeField, Tooltip("Si esta activo, solo las habilidades hostiles disparan el foco de camara.")]
  private bool focoCamaraSoloHostiles = false;
  [SerializeField, Tooltip("Cambio de Field of View durante el foco. Negativo acerca la camara; positivo la aleja.")]
  private float focoCamaraFovDelta = -2f;
  [SerializeField, Tooltip("Desplazamiento hacia adelante en direccion de la camara durante el foco. Mantener bajo para que sea sutil.")]
  private float focoCamaraAvanceLocal = 0.08f;
  [SerializeField, Tooltip("Cuanto acompania la camara el centro entre usuario y objetivos. 0 no panea; valores altos siguen mas al objetivo.")]
  private float focoCamaraSeguimientoObjetivo = 0.16f;
  [SerializeField, Tooltip("Limite maximo del desplazamiento lateral/vertical del foco, para que la escena no se pierda.")]
  private float focoCamaraDesplazamientoMax = 0.18f;
  [SerializeField, Tooltip("Limite maximo del desplazamiento vertical del foco. Baja este valor si la camara cae demasiado en eje Y.")]
  private float focoCamaraDesplazamientoVerticalMax = 0.1f;
  [SerializeField, Tooltip("Zoom extra por cada columna de distancia en Y entre caster y foco. Valor positivo: suma zoom haciendo el FOV mas negativo.")]
  private float focoCamaraFovDeltaPorDistanciaY = 0.3f;
  [SerializeField, Range(0.2f, 1.5f), Tooltip("Multiplicador de intensidad para habilidades melee. 1 usa el foco base.")]
  private float focoCamaraMeleeMultiplicador = 1f;
  [SerializeField, Range(0.2f, 0.8f), Tooltip("En habilidades de rango, peso del objetivo en el punto de foco. 0.5 enfoca entre caster y objetivo; menor mantiene mas visible al caster.")]
  private float focoCamaraRangoPesoObjetivo = 0.45f;
  [SerializeField, Range(0.2f, 1f), Tooltip("Multiplicador de intensidad para habilidades de rango. Reduce zoom y paneo respecto de melee.")]
  private float focoCamaraRangoMultiplicador = 0.65f;
  [SerializeField, Range(0.2f, 1f), Tooltip("Multiplicador de intensidad para habilidades de area. Valores menores abren mas el encuadre.")]
  private float focoCamaraAreaMultiplicador = 0.55f;
  [SerializeField, Range(0.1f, 1f), Tooltip("Multiplicador de intensidad para habilidades de soporte, buffs o curaciones.")]
  private float focoCamaraSoporteMultiplicador = 0.45f;
  [SerializeField, Range(0f, 0.25f), Tooltip("Reduccion extra de intensidad por cada objetivo adicional. Ayuda a que multiples objetivos no queden fuera de pantalla.")]
  private float focoCamaraReduccionPorObjetivoExtra = 0.08f;
  [SerializeField, Range(0.2f, 1f), Tooltip("Limite minimo del multiplicador aplicado por cantidad de objetivos.")]
  private float focoCamaraMultiplesObjetivosMin = 0.55f;
  [SerializeField, Range(0f, 20f), Tooltip("Giro lateral en Y aplicado durante el foco de habilidad hacia el lado del receptor.")]
  private float focoCamaraGiroYAngulo = 4f;
  [SerializeField, Tooltip("Duracion en segundos de la entrada al foco de habilidad.")]
  private float focoCamaraEntradaDuracion = 0.34f;
  [SerializeField, Tooltip("Duracion en segundos de la vuelta al estado original. Tambien integra la vuelta del tilt si corresponde.")]
  private float focoCamaraSalidaDuracion = 0.42f;
  [SerializeField, Tooltip("Espera en segundos antes de iniciar la vuelta del foco al terminar la habilidad.")]
  private float focoCamaraDelayRetorno = 0f;
  [SerializeField, Tooltip("Activa un refuerzo breve del zoom cuando un impacto critico o muerte ocurre durante el foco.")]
  private bool focoCamaraImpactosImportantesActivo = true;
  [SerializeField, Tooltip("Zoom extra por impacto critico durante el foco. Negativo acerca la camara.")]
  private float focoCamaraCriticoFovDelta = -0.7f;
  [SerializeField, Tooltip("Zoom extra por muerte durante el foco. Negativo acerca la camara.")]
  private float focoCamaraMuerteFovDelta = -1f;
  [SerializeField, Tooltip("Avance extra breve de la camara en criticos o muertes.")]
  private float focoCamaraImpactoAvanceLocal = 0.035f;
  [SerializeField, Tooltip("Duracion en segundos del refuerzo de zoom por critico o muerte.")]
  private float focoCamaraImpactoDuracion = 0.12f;
  [SerializeField, Tooltip("Tiempo minimo entre refuerzos de zoom por impactos importantes.")]
  private float focoCamaraImpactoCooldown = 0.08f;
  private Quaternion rotacionOrigenCamaraLocal = Quaternion.identity;
  private bool rotacionOrigenCamaraInicializada;
  private Coroutine corrutinaTiltCamara;
  private bool retornoTiltCamaraIntegradoEnCurso;
  private Camera componenteCamaraBatalla;
  private Oscilacioncamara oscilacionCamaraBatalla;
  private BattleWheelPerspective perspectivaRuedaBatalla;
  private Vector3 posicionOrigenFocoCamara;
  private float fovOrigenFocoCamara;
  private bool focoCamaraInicializado;
  private bool focoCamaraEnUso;
  private bool retornoFocoCamaraEnCurso;
  private float ultimoRefuerzoImpactoCamara = -999f;
  private int versionFocoCamara;
  private Coroutine corrutinaFocoCamara;
  private Quaternion rotacionObjetivoFocoCamaraLocal = Quaternion.identity;
  public void TiltearCamaraLadoEnemigo(bool cBool)
  {
    if (goCamara == null)
    {
      return;
    }

    InicializarRotacionOrigenCamaraSiHaceFalta();

    if (!tiltCamaraSeleccionHabilidadActivo)
    {
      if (corrutinaTiltCamara != null)
      {
        StopCoroutine(corrutinaTiltCamara);
        corrutinaTiltCamara = null;
      }

      seTilteo = false;
      if (!cBool && !EstaCamaraEnRotacionOrigen())
      {
        goCamara.transform.localRotation = rotacionOrigenCamaraLocal;
      }
      return;
    }

    if (cBool)
    {
      retornoTiltCamaraIntegradoEnCurso = false;
      if (seTilteo)
      {
        return;
      }

      seTilteo = true;
      Quaternion rotacionObjetivo = rotacionOrigenCamaraLocal * Quaternion.Euler(0f, tiltCamaraSeleccionAngulo, 0f);
      IniciarTiltCamara(rotacionObjetivo, 0f, tiltCamaraSeleccionEntradaDuracion);
      return;
    }

    if (retornoTiltCamaraIntegradoEnCurso)
    {
      return;
    }

    if (!seTilteo && EstaCamaraEnRotacionOrigen())
    {
      return;
    }

    seTilteo = false;
    IniciarTiltCamara(rotacionOrigenCamaraLocal, 0f, tiltCamaraSeleccionSalidaDuracion);
  }

  private void InicializarRotacionOrigenCamaraSiHaceFalta()
  {
    if (rotacionOrigenCamaraInicializada || goCamara == null)
    {
      return;
    }

    rotacionOrigenCamaraLocal = goCamara.transform.localRotation;
    rotacionOrigenCamaraInicializada = true;
  }

  private bool EstaCamaraEnRotacionOrigen()
  {
    if (!rotacionOrigenCamaraInicializada || goCamara == null)
    {
      return false;
    }

    return Quaternion.Angle(goCamara.transform.localRotation, rotacionOrigenCamaraLocal) <= 0.08f;
  }

  private void IniciarTiltCamara(Quaternion rotacionObjetivo, float delay, float duracion)
  {
    if (corrutinaTiltCamara != null)
    {
      StopCoroutine(corrutinaTiltCamara);
    }

    corrutinaTiltCamara = StartCoroutine(RotateCameraSmoothly(rotacionObjetivo, delay, duracion));
  }

  private IEnumerator RotateCameraSmoothly(Quaternion targetRotation, float delay, float duration)
  {
    float elapsedTime = 0f;
    duration = Mathf.Max(0.01f, duration);

    if (delay > 0)
    {
      yield return new WaitForSeconds(delay);
    }

    Quaternion initialRotation = goCamara.transform.localRotation;

    while (elapsedTime < duration)
    {
      float t = SuavizadoFocoCamara(elapsedTime / duration);
      goCamara.transform.localRotation = Quaternion.Slerp(initialRotation, targetRotation, t);
      elapsedTime += Time.deltaTime;
      yield return null;
    }

    goCamara.transform.localRotation = targetRotation; // Asegura que la rotacion final sea exacta
    corrutinaTiltCamara = null;
  }

  public void EnfocarCamaraHabilidad(Unidad usuario, List<object> objetivos, bool esHostil, bool desdeIA, float intensidad = 1f, bool esMelee = false, bool esArea = false)
  {
    if (!focoCamaraHabilidadesActivo || goCamara == null)
    {
      return;
    }

    if (desdeIA && !focoCamaraIncluyeIA)
    {
      return;
    }

    if (focoCamaraSoloHostiles && !esHostil)
    {
      return;
    }

    InicializarRotacionOrigenCamaraSiHaceFalta();
    InicializarFocoCamaraSiHaceFalta();
    if (componenteCamaraBatalla == null)
    {
      return;
    }

    int cantidadObjetivos = ContarObjetivosFoco(objetivos);
    TipoFocoCamaraHabilidad tipoFoco = DeterminarTipoFocoCamara(esHostil, esMelee, esArea, cantidadObjetivos);
    intensidad = Mathf.Clamp(intensidad, 0.15f, 2f) * ObtenerMultiplicadorTipoFoco(tipoFoco);
    if (cantidadObjetivos > 1)
    {
      float multiplicadorMultiples = Mathf.Max(focoCamaraMultiplesObjetivosMin, 1f - ((cantidadObjetivos - 1) * focoCamaraReduccionPorObjetivoExtra));
      intensidad *= multiplicadorMultiples;
    }

    Vector3 centro = CalcularCentroFocoHabilidad(usuario, objetivos, tipoFoco);
    float distanciaYFoco = CalcularDistanciaYFoco(usuario, objetivos);
    Transform camaraTransform = goCamara.transform;
    Vector3 direccionCentro = centro - posicionOrigenFocoCamara;
    Vector3 paneo = Vector3.ProjectOnPlane(direccionCentro, camaraTransform.forward);
    float paneoMagnitud = Mathf.Min(paneo.magnitude * focoCamaraSeguimientoObjetivo * intensidad, focoCamaraDesplazamientoMax * intensidad);
    Vector3 offsetPaneo = paneo.sqrMagnitude > 0.0001f ? paneo.normalized * paneoMagnitud : Vector3.zero;
    Vector3 offsetAvance = camaraTransform.forward * focoCamaraAvanceLocal * intensidad;
    Vector3 offsetObjetivo = offsetPaneo + offsetAvance;
    float limiteVertical = focoCamaraDesplazamientoVerticalMax * intensidad;
    offsetObjetivo.y = Mathf.Clamp(offsetObjetivo.y, -limiteVertical, limiteVertical);
    float fovDeltaAjustado = focoCamaraFovDelta - (distanciaYFoco * focoCamaraFovDeltaPorDistanciaY);
    float multiplicadorZoomPorAlcance = esMelee ? 0.9f : 0.5984f;
    float fovObjetivo = Mathf.Clamp(fovOrigenFocoCamara + (fovDeltaAjustado * intensidad * 1.15f * 2.028f * 0.81f * multiplicadorZoomPorAlcance), 25f, 80f);
    // Encuadre: bajar a los actores en pantalla segun la fila del objetivo (filas 1-5: 0%, 0%, 3%, 7%, 10%).
    float porcentajeBajadaEncuadre = ObtenerPorcentajeBajadaEncuadrePorFila(objetivos);
    if (porcentajeBajadaEncuadre > 0f)
    {
      float distanciaEncuadre = Mathf.Max(0.5f, Vector3.Dot(centro - (posicionOrigenFocoCamara + offsetObjetivo), camaraTransform.forward));
      float altoEncuadre = 2f * distanciaEncuadre * Mathf.Tan(fovObjetivo * 0.5f * Mathf.Deg2Rad);
      offsetObjetivo += camaraTransform.up * (altoEncuadre * porcentajeBajadaEncuadre);
    }
    Quaternion rotacionObjetivo = CalcularRotacionFocoHabilidad(objetivos);

    if (corrutinaTiltCamara != null)
    {
      StopCoroutine(corrutinaTiltCamara);
      corrutinaTiltCamara = null;
    }

    focoCamaraEnUso = true;
    retornoFocoCamaraEnCurso = false;
    IniciarFocoCamara(offsetObjetivo, fovObjetivo, rotacionObjetivo, focoCamaraEntradaDuracion, 0f, false);
  }

  public void ReforzarFocoCamaraImpacto(Unidad causante, Unidad objetivo, bool esCritico, bool causaMuerte)
  {
    EstudioBatalla.ModoEstudio.NotificarImpacto(causante, objetivo, esCritico, causaMuerte); // Estudio de Batalla
    if (!focoCamaraImpactosImportantesActivo || !focoCamaraInicializado || !focoCamaraEnUso || goCamara == null || componenteCamaraBatalla == null)
    {
      return;
    }

    if (!esCritico && !causaMuerte)
    {
      return;
    }

    if (Time.time - ultimoRefuerzoImpactoCamara < focoCamaraImpactoCooldown)
    {
      return;
    }

    ultimoRefuerzoImpactoCamara = Time.time;
    float fovDelta = 0f;
    if (esCritico)
    {
      fovDelta += focoCamaraCriticoFovDelta;
    }
    if (causaMuerte)
    {
      fovDelta += focoCamaraMuerteFovDelta;
    }

    float intensidadAvance = (esCritico ? 1f : 0f) + (causaMuerte ? 1.25f : 0f);
    Vector3 offsetObjetivo = ObtenerOffsetFocoCamaraActual() + (goCamara.transform.forward * focoCamaraImpactoAvanceLocal * intensidadAvance);
    float fovMinimo = Mathf.Max(25f, fovOrigenFocoCamara + focoCamaraFovDelta - 2.5f);
    float fovObjetivo = Mathf.Clamp(componenteCamaraBatalla.fieldOfView + fovDelta, fovMinimo, 80f);

    retornoFocoCamaraEnCurso = false;
    IniciarFocoCamara(offsetObjetivo, fovObjetivo, rotacionObjetivoFocoCamaraLocal, focoCamaraImpactoDuracion, 0f, false);
  }

  public void RestaurarCamaraHabilidad()
  {
    if (!focoCamaraInicializado || goCamara == null)
    {
      return;
    }

    if (!focoCamaraEnUso && EstaFocoCamaraEnOrigen())
    {
      return;
    }

    if (retornoFocoCamaraEnCurso)
    {
      return;
    }

    bool integrarRetornoTilt = tiltCamaraSeleccionHabilidadActivo && rotacionOrigenCamaraInicializada && (seTilteo || !EstaCamaraEnRotacionOrigen());
    if (integrarRetornoTilt)
    {
      if (corrutinaTiltCamara != null)
      {
        StopCoroutine(corrutinaTiltCamara);
        corrutinaTiltCamara = null;
      }

      seTilteo = false;
    }

    focoCamaraEnUso = false;
    retornoFocoCamaraEnCurso = true;
    IniciarFocoCamara(Vector3.zero, fovOrigenFocoCamara, rotacionOrigenCamaraLocal, focoCamaraSalidaDuracion, focoCamaraDelayRetorno, integrarRetornoTilt);
  }

  private void InicializarFocoCamaraSiHaceFalta()
  {
    if (focoCamaraInicializado || goCamara == null)
    {
      return;
    }

    componenteCamaraBatalla = goCamara.GetComponent<Camera>();
    oscilacionCamaraBatalla = goCamara.GetComponent<Oscilacioncamara>();
    perspectivaRuedaBatalla = goCamara.transform.parent != null
      ? goCamara.transform.parent.GetComponent<BattleWheelPerspective>()
      : null;
    posicionOrigenFocoCamara = oscilacionCamaraBatalla != null ? oscilacionCamaraBatalla.PosicionBase : goCamara.transform.position;
    fovOrigenFocoCamara = componenteCamaraBatalla != null ? componenteCamaraBatalla.fieldOfView : 52f;
    rotacionObjetivoFocoCamaraLocal = rotacionOrigenCamaraLocal;
    focoCamaraInicializado = true;
  }

  private enum TipoFocoCamaraHabilidad
  {
    Melee,
    Rango,
    Area,
    Soporte
  }

  private TipoFocoCamaraHabilidad DeterminarTipoFocoCamara(bool esHostil, bool esMelee, bool esArea, int cantidadObjetivos)
  {
    if (!esHostil)
    {
      return TipoFocoCamaraHabilidad.Soporte;
    }

    if (esArea || cantidadObjetivos > 1)
    {
      return TipoFocoCamaraHabilidad.Area;
    }

    return esMelee ? TipoFocoCamaraHabilidad.Melee : TipoFocoCamaraHabilidad.Rango;
  }

  private float ObtenerMultiplicadorTipoFoco(TipoFocoCamaraHabilidad tipoFoco)
  {
    switch (tipoFoco)
    {
      case TipoFocoCamaraHabilidad.Melee:
        return focoCamaraMeleeMultiplicador;
      case TipoFocoCamaraHabilidad.Area:
        return focoCamaraAreaMultiplicador;
      case TipoFocoCamaraHabilidad.Soporte:
        return focoCamaraSoporteMultiplicador;
      default:
        return focoCamaraRangoMultiplicador;
    }
  }

  private int ContarObjetivosFoco(List<object> objetivos)
  {
    if (objetivos == null)
    {
      return 0;
    }

    int cantidad = 0;
    foreach (object objetivo in objetivos)
    {
      if (TryObtenerPosicionFoco(objetivo, out _))
      {
        cantidad++;
      }
    }

    return cantidad;
  }

  private float ObtenerPorcentajeBajadaEncuadrePorFila(List<object> objetivos)
  {
    if (objetivos == null)
    {
      return 0f;
    }

    int cantidad = 0;
    float acumuladoY = 0f;
    foreach (object objetivo in objetivos)
    {
      if (TryObtenerPosYFoco(objetivo, out int objetivoY))
      {
        acumuladoY += objetivoY;
        cantidad++;
      }
    }

    if (cantidad == 0)
    {
      return 0f;
    }

    // posY 1 = fila delantera (abajo en pantalla), posY 5 = fila del fondo.
    int fila = Mathf.RoundToInt(acumuladoY / cantidad);
    if (fila >= 5)
    {
      return 0.10f;
    }

    if (fila == 4)
    {
      return 0.07f;
    }

    return fila == 3 ? 0.03f : 0f;
  }

  private float CalcularDistanciaYFoco(Unidad usuario, List<object> objetivos)
  {
    if (usuario == null || usuario.CasillaPosicion == null || objetivos == null)
    {
      return 0f;
    }

    int usuarioY = usuario.CasillaPosicion.posY;
    int cantidad = 0;
    float distanciaAcumulada = 0f;

    foreach (object objetivo in objetivos)
    {
      if (TryObtenerPosYFoco(objetivo, out int objetivoY))
      {
        distanciaAcumulada += Mathf.Abs(objetivoY - usuarioY);
        cantidad++;
      }
    }

    return cantidad > 0 ? distanciaAcumulada / cantidad : 0f;
  }

  private Vector3 CalcularCentroFocoHabilidad(Unidad usuario, List<object> objetivos, TipoFocoCamaraHabilidad tipoFoco)
  {
    Vector3 acumulado = Vector3.zero;
    int cantidad = 0;
    Vector3 objetivosAcumulado = Vector3.zero;
    int cantidadObjetivos = 0;

    if (usuario != null)
    {
      acumulado += usuario.transform.position;
      cantidad++;
    }

    if (objetivos != null)
    {
      foreach (object objetivo in objetivos)
      {
        if (TryObtenerPosicionFoco(objetivo, out Vector3 posicion))
        {
          acumulado += posicion;
          cantidad++;
          objetivosAcumulado += posicion;
          cantidadObjetivos++;
        }
      }
    }

    if (tipoFoco == TipoFocoCamaraHabilidad.Rango && usuario != null && cantidadObjetivos > 0)
    {
      Vector3 centroObjetivos = objetivosAcumulado / cantidadObjetivos;
      return Vector3.Lerp(usuario.transform.position, centroObjetivos, focoCamaraRangoPesoObjetivo);
    }

    if (tipoFoco == TipoFocoCamaraHabilidad.Area && cantidadObjetivos > 0)
    {
      return objetivosAcumulado / cantidadObjetivos;
    }

    return cantidad > 0 ? acumulado / cantidad : posicionOrigenFocoCamara;
  }

  private Quaternion CalcularRotacionFocoHabilidad(List<object> objetivos)
  {
    if (!rotacionOrigenCamaraInicializada || goCamara == null || Mathf.Abs(focoCamaraGiroYAngulo) <= 0.01f)
    {
      return rotacionOrigenCamaraLocal;
    }

    if (!TryCalcularCentroObjetivosFoco(objetivos, out Vector3 centroObjetivos))
    {
      return rotacionOrigenCamaraLocal;
    }

    Transform padreCamara = goCamara.transform.parent;
    Vector3 origenLocal = padreCamara != null ? padreCamara.InverseTransformPoint(posicionOrigenFocoCamara) : posicionOrigenFocoCamara;
    Vector3 objetivoLocal = padreCamara != null ? padreCamara.InverseTransformPoint(centroObjetivos) : centroObjetivos;
    Vector3 deltaLocalOrigen = Quaternion.Inverse(rotacionOrigenCamaraLocal) * (objetivoLocal - origenLocal);
    float direccionLateral = deltaLocalOrigen.x;
    if (Mathf.Abs(direccionLateral) <= 0.01f)
    {
      return rotacionOrigenCamaraLocal;
    }

    float angulo = Mathf.Sign(direccionLateral) * focoCamaraGiroYAngulo;
    return rotacionOrigenCamaraLocal * Quaternion.Euler(0f, angulo, 0f);
  }

  private bool TryCalcularCentroObjetivosFoco(List<object> objetivos, out Vector3 centroObjetivos)
  {
    if (objetivos != null)
    {
      Vector3 acumulado = Vector3.zero;
      int cantidad = 0;
      foreach (object objetivo in objetivos)
      {
        if (TryObtenerPosicionFoco(objetivo, out Vector3 posicion))
        {
          acumulado += posicion;
          cantidad++;
        }
      }

      if (cantidad > 0)
      {
        centroObjetivos = acumulado / cantidad;
        return true;
      }
    }

    centroObjetivos = Vector3.zero;
    return false;
  }

  private bool TryObtenerPosicionFoco(object objetivo, out Vector3 posicion)
  {
    if (objetivo is Unidad unidad)
    {
      posicion = unidad.transform.position;
      return true;
    }

    if (objetivo is Obstaculo obstaculo)
    {
      posicion = obstaculo.transform.position;
      return true;
    }

    if (objetivo is Casilla casilla)
    {
      posicion = casilla.transform.position;
      return true;
    }

    if (objetivo is UnityEngine.Component componente)
    {
      posicion = componente.transform.position;
      return true;
    }

    if (objetivo is GameObject gameObjectObjetivo)
    {
      posicion = gameObjectObjetivo.transform.position;
      return true;
    }

    posicion = Vector3.zero;
    return false;
  }

  private bool TryObtenerPosYFoco(object objetivo, out int posY)
  {
    if (objetivo is Unidad unidad && unidad.CasillaPosicion != null)
    {
      posY = unidad.CasillaPosicion.posY;
      return true;
    }

    if (objetivo is Casilla casilla)
    {
      posY = casilla.posY;
      return true;
    }

    if (objetivo is UnityEngine.Component componente)
    {
      Unidad unidadComponente = componente.GetComponent<Unidad>();
      if (unidadComponente != null && unidadComponente.CasillaPosicion != null)
      {
        posY = unidadComponente.CasillaPosicion.posY;
        return true;
      }

      Casilla casillaComponente = componente.GetComponent<Casilla>();
      if (casillaComponente != null)
      {
        posY = casillaComponente.posY;
        return true;
      }
    }

    if (objetivo is GameObject gameObjectObjetivo)
    {
      Unidad unidadGameObject = gameObjectObjetivo.GetComponent<Unidad>();
      if (unidadGameObject != null && unidadGameObject.CasillaPosicion != null)
      {
        posY = unidadGameObject.CasillaPosicion.posY;
        return true;
      }

      Casilla casillaGameObject = gameObjectObjetivo.GetComponent<Casilla>();
      if (casillaGameObject != null)
      {
        posY = casillaGameObject.posY;
        return true;
      }
    }

    posY = 0;
    return false;
  }

  private void IniciarFocoCamara(Vector3 offsetObjetivo, float fovObjetivo, Quaternion rotacionObjetivo, float duracion, float delay, bool integrarRetornoTilt)
  {
    int version = ++versionFocoCamara;
    retornoTiltCamaraIntegradoEnCurso = integrarRetornoTilt;
    rotacionObjetivoFocoCamaraLocal = rotacionObjetivo;

    if (corrutinaFocoCamara != null)
    {
      StopCoroutine(corrutinaFocoCamara);
    }

    corrutinaFocoCamara = StartCoroutine(AnimarFocoCamara(offsetObjetivo, fovObjetivo, rotacionObjetivo, duracion, delay, version, integrarRetornoTilt));
  }

  private IEnumerator AnimarFocoCamara(Vector3 offsetObjetivo, float fovObjetivo, Quaternion rotacionObjetivo, float duracion, float delay, int version, bool integrarRetornoTilt)
  {
    if (delay > 0f)
    {
      yield return new WaitForSeconds(delay);
    }

    if (version != versionFocoCamara)
    {
      yield break;
    }

    Vector3 offsetInicial = ObtenerOffsetFocoCamaraActual();
    float fovInicial = componenteCamaraBatalla != null ? componenteCamaraBatalla.fieldOfView : fovObjetivo;
    Quaternion rotacionInicial = goCamara != null ? goCamara.transform.localRotation : Quaternion.identity;
    float perspectivaInicial = perspectivaRuedaBatalla != null ? perspectivaRuedaBatalla.FocoHabilidad : 0f;
    bool vuelveAlOrigen = offsetObjetivo == Vector3.zero
      && componenteCamaraBatalla != null
      && Mathf.Abs(fovObjetivo - fovOrigenFocoCamara) <= 0.01f;
    float perspectivaObjetivo = vuelveAlOrigen ? 0f : 1f;
    float elapsedTime = 0f;
    duracion = Mathf.Max(0.01f, duracion);

    while (elapsedTime < duracion)
    {
      if (version != versionFocoCamara)
      {
        yield break;
      }

      float t = SuavizadoFocoCamara(elapsedTime / duracion);
      AplicarOffsetFocoCamara(Vector3.Lerp(offsetInicial, offsetObjetivo, t));
      if (componenteCamaraBatalla != null)
      {
        componenteCamaraBatalla.fieldOfView = Mathf.Lerp(fovInicial, fovObjetivo, t);
      }
      if (goCamara != null)
      {
        goCamara.transform.localRotation = Quaternion.Slerp(rotacionInicial, rotacionObjetivo, t);
      }
      if (perspectivaRuedaBatalla != null)
      {
        perspectivaRuedaBatalla.SetFocoHabilidad(Mathf.Lerp(perspectivaInicial, perspectivaObjetivo, t));
      }

      elapsedTime += Time.deltaTime;
      yield return null;
    }

    if (version != versionFocoCamara)
    {
      yield break;
    }

    AplicarOffsetFocoCamara(offsetObjetivo);
    if (componenteCamaraBatalla != null)
    {
      componenteCamaraBatalla.fieldOfView = fovObjetivo;
    }
    if (goCamara != null)
    {
      goCamara.transform.localRotation = rotacionObjetivo;
    }
    if (perspectivaRuedaBatalla != null)
    {
      perspectivaRuedaBatalla.SetFocoHabilidad(perspectivaObjetivo);
    }
    if (integrarRetornoTilt)
    {
      retornoTiltCamaraIntegradoEnCurso = false;
    }

    if (vuelveAlOrigen)
    {
      retornoFocoCamaraEnCurso = false;
    }

    corrutinaFocoCamara = null;
  }

  private static float SuavizadoFocoCamara(float t)
  {
    t = Mathf.Clamp01(t);
    return t * t * t * (t * (6f * t - 15f) + 10f);
  }

  private bool EstaFocoCamaraEnOrigen()
  {
    bool offsetEnOrigen = ObtenerOffsetFocoCamaraActual().sqrMagnitude <= 0.0004f;
    bool fovEnOrigen = componenteCamaraBatalla == null || Mathf.Abs(componenteCamaraBatalla.fieldOfView - fovOrigenFocoCamara) <= 0.05f;
    return offsetEnOrigen && fovEnOrigen;
  }

  private Vector3 ObtenerOffsetFocoCamaraActual()
  {
    if (oscilacionCamaraBatalla != null)
    {
      return oscilacionCamaraBatalla.OffsetExterno;
    }

    return goCamara != null ? goCamara.transform.position - posicionOrigenFocoCamara : Vector3.zero;
  }

  private void AplicarOffsetFocoCamara(Vector3 offset)
  {
    if (oscilacionCamaraBatalla != null)
    {
      oscilacionCamaraBatalla.EstablecerOffsetExterno(offset);
      return;
    }

    if (goCamara != null)
    {
      goCamara.transform.position = posicionOrigenFocoCamara + offset;
    }
  }

  public void DesmarcarTodasLasUnidades()
  {
    foreach (Unidad uni in lUnidadesTotal)
    {
      uni.Marcar(0);
      uni.OcultarProbabilidad();
    }


  }

  internal void DerrumbarBandoEnemigo(Unidad jefe)
  {
    enemigosRefuerzos.Clear();
    ActualizarRefuerzosUI();
    foreach (Unidad enemigo in new List<Unidad>(ladoA.unidadesLado))
    {
      if (enemigo != null && enemigo != jefe) enemigo.UnidadMuere();
    }
  }

  public void ChequearFinBatalla()
  {

    if (finBatallaTrasHuidaMoralRoutine != null)
    {
      return;
    }

    // Asegurar listas actualizadas antes de chequear victoria/derrota
    // Esto cubre el caso donde entran refuerzos en la misma ronda
    // y aún no se actualizó la lista de unidades del lado.
    ladoA.ActualizarListaDeUnidadesEnLado();
    ladoB.ActualizarListaDeUnidadesEnLado();
    AcelerarRefuerzosSiLadoSinUnidades();

    bool enemigosSinUnidades = ladoA.unidadesLado.Count < 1 && enemigosRefuerzos.Count < 1;
    bool aliadosSinUnidades = ladoB.unidadesLado.Count < 1 && aliadosRefuerzos.Count < 1;

    //Lado Enemigos
    if (aliadosSinUnidades)
    {
      BanterBattleUI.Finalizar();
      transform.parent.parent.gameObject.GetComponent<AdministradorEscenas>().FinDeBatalla(0); //Perdió jugador
    }
    else if (enemigosSinUnidades && scTutorialCombate?.EsperandoCierreEspadaCorta != true)
    {
      BanterBattleUI.Finalizar();
      transform.parent.parent.gameObject.GetComponent<AdministradorEscenas>().FinDeBatalla(1); //Ganó jugador
    }


  }

  [SerializeField] TextMeshProUGUI txtLog;
  [SerializeField] GameObject goLog;
  internal RectTransform AnclaLogCombate => goLog != null ? goLog.transform.parent as RectTransform : null;
  public List<string> lineas;
  [SerializeField] private LogDeCampania logDeCampania;
  public TMP_SpriteAsset SpriteAssetCombate => logDeCampania != null ? logDeCampania.SpriteAssetCombate : null;
  private bool pausaPorLogActiva;
  private bool pausaManualCombateActiva;
  private bool pausaTooltipTutorialActiva;
  private bool ultimaVisibilidadLogActiva;
  private bool logCombateActivoPorEscena;
  private CancellationTokenSource cambioEstadoPausaDelayCts = new CancellationTokenSource();
  private GameObject goTextoPausaCombate;
  private TextMeshProUGUI txtPausaCombate;
  private readonly Dictionary<string, string> cacheNombresTraducidosLog = new Dictionary<string, string>();
  private int idiomaCacheNombresTraducidosLog = int.MinValue;

  public void EscribirLog(string log, bool normalizarNombresActores = true)
  {
    if (txtLog == null) return;

    string logNormalizado = normalizarNombresActores
      ? TraducirNombresActoresEnLog(log)
      : log;

    if (string.IsNullOrWhiteSpace(logNormalizado))
    {
      return;
    }

    TMP_SpriteAsset spriteAssetCombate = SpriteAssetCombate;
    if (spriteAssetCombate != null && txtLog.spriteAsset != spriteAssetCombate)
    {
      txtLog.spriteAsset = spriteAssetCombate;
    }

    txtLog.textWrappingMode = TextWrappingModes.Normal;
    txtLog.richText = true;
    txtLog.enableAutoSizing = false;
    txtLog.overflowMode = TextOverflowModes.Truncate;

    string etiquetaRonda = TRADU.i != null ? TRADU.i.Traducir("Ronda") : "Ronda";
    List<string> lineasActuales = string.IsNullOrEmpty(txtLog.text)
      ? new List<string>()
      : new List<string>(txtLog.text.Split('\n'));

    while (lineasActuales.Count > 13)
    {
      lineasActuales.RemoveAt(0);
    }

    StringBuilder sb = new StringBuilder(txtLog.text.Length + logNormalizado.Length + 96);
    foreach (string linea in lineasActuales)
    {
      if (string.IsNullOrEmpty(linea))
      {
        continue;
      }

      if (linea.Contains($"{etiquetaRonda} {RondaNro}"))
      {
        sb.Append(linea).Append('\n');
      }
      else
      {
        sb.Append("<size=70%>").Append(linea).Append("</size>\n");
      }
    }

    sb.Append('\n')
      .Append("<size=120%><color=#cdcdcd>-")
      .Append(etiquetaRonda)
      .Append(' ')
      .Append(RondaNro)
      .Append(": </color></size>")
      .Append("<size=100%>")
      .Append(logNormalizado)
      .Append("</size>");

    List<string> nuevasLineas = new List<string>(sb.ToString().Split('\n'));
    while (nuevasLineas.Count > 13)
    {
      nuevasLineas.RemoveAt(0);
    }

    txtLog.text = string.Join("\n", nuevasLineas);
  }

  private string ObtenerNombreTraducidoParaLog(string nombreOriginal)
  {
    if (string.IsNullOrWhiteSpace(nombreOriginal) || TRADU.i == null)
    {
      return nombreOriginal;
    }

    int idiomaActual = TRADU.i.nIdioma;
    if (idiomaActual == TRADU.IdiomaEspanol)
    {
      return nombreOriginal;
    }

    if (idiomaCacheNombresTraducidosLog != idiomaActual)
    {
      cacheNombresTraducidosLog.Clear();
      idiomaCacheNombresTraducidosLog = idiomaActual;
    }

    if (cacheNombresTraducidosLog.TryGetValue(nombreOriginal, out string nombreTraducido))
    {
      return nombreTraducido;
    }

    nombreTraducido = TRADU.i.Traducir(nombreOriginal);
    if (string.IsNullOrWhiteSpace(nombreTraducido))
    {
      nombreTraducido = nombreOriginal;
    }

    cacheNombresTraducidosLog[nombreOriginal] = nombreTraducido;
    return nombreTraducido;
  }

  private string TraducirNombresActoresEnLog(string log)
  {
    if (string.IsNullOrEmpty(log) || TRADU.i == null || TRADU.i.nIdioma == TRADU.IdiomaEspanol)
    {
      return log;
    }

    Dictionary<string, string> reemplazos = new Dictionary<string, string>();

    void RegistrarNombre(string nombreOriginal)
    {
      if (string.IsNullOrWhiteSpace(nombreOriginal))
      {
        return;
      }

      string nombreTraducido = ObtenerNombreTraducidoParaLog(nombreOriginal);
      if (string.IsNullOrWhiteSpace(nombreTraducido) || nombreTraducido == nombreOriginal)
      {
        return;
      }

      if (!reemplazos.ContainsKey(nombreOriginal))
      {
        reemplazos.Add(nombreOriginal, nombreTraducido);
      }
    }

    if (lUnidadesTotal != null)
    {
      foreach (Unidad unidad in lUnidadesTotal)
      {
        if (unidad == null) continue;
        RegistrarNombre(unidad.uNombre);
      }
    }

    if (enemigosRefuerzos != null)
    {
      foreach (GameObject refuerzo in enemigosRefuerzos)
      {
        if (refuerzo == null) continue;
        Unidad unidadRefuerzo = refuerzo.GetComponent<Unidad>();
        if (unidadRefuerzo == null) continue;
        RegistrarNombre(unidadRefuerzo.uNombre);
      }
    }

    if (aliadosRefuerzos != null)
    {
      foreach (GameObject refuerzo in aliadosRefuerzos)
      {
        if (refuerzo == null) continue;
        Unidad unidadRefuerzo = refuerzo.GetComponent<Unidad>();
        if (unidadRefuerzo == null) continue;
        RegistrarNombre(unidadRefuerzo.uNombre);
      }
    }

    if (unidadActiva != null)
    {
      RegistrarNombre(unidadActiva.uNombre);
    }

    if (reemplazos.Count == 0)
    {
      return log;
    }

    string logNormalizado = log;
    foreach (string nombreOriginal in reemplazos.Keys.OrderByDescending(n => n.Length))
    {
      string patron = $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(nombreOriginal)}(?![\p{{L}}\p{{N}}])";
      logNormalizado = Regex.Replace(logNormalizado, patron, reemplazos[nombreOriginal]);
    }

    return logNormalizado;
  }

  public void BorrarLog()
  {
    if (txtLog != null)
    {
      txtLog.text = "";
    }
  }

  public void SetLogCombateActivoPorEscena(bool activo)
  {
    logCombateActivoPorEscena = activo;

    if (goLog == null)
    {
      return;
    }

    GameObject root = ObtenerRootLogCombate();
    Transform logInteractivo = goLog.transform.parent;

    if (activo)
    {
      if (root != null)
      {
        root.SetActive(true);
        if (root.transform.localScale == Vector3.zero)
        {
          root.transform.localScale = Vector3.one;
        }
      }

      if (logInteractivo != null)
      {
        logInteractivo.gameObject.SetActive(true);
      }

      UIFadeSlideUtility.HideImmediate(goLog);
      ultimaVisibilidadLogActiva = false;
    }
    else
    {
      UIFadeSlideUtility.HideImmediate(goLog);
      if (logInteractivo != null)
      {
        logInteractivo.gameObject.SetActive(false);
      }

      if (root != null && !EsRootUICompartidaLogHandbook(root))
      {
        root.SetActive(false);
      }

      ultimaVisibilidadLogActiva = false;
    }

    SetPausaPorLog(false);
  }

  public bool LogCombateActivoPorEscena
  {
    get { return logCombateActivoPorEscena; }
  }

  private GameObject ObtenerRootLogCombate()
  {
    Transform actual = goLog.transform;
    while (actual.parent != null)
    {
      actual = actual.parent;
      if (actual.name.Contains("CanvasLog") || actual.name.Contains("Handbook"))
      {
        return actual.gameObject;
      }
    }

    return goLog.transform.parent != null ? goLog.transform.parent.gameObject : goLog;
  }

  private static bool EsRootUICompartidaLogHandbook(GameObject root)
  {
    return root != null
      && root.name.Contains("CanvasLog");
  }

  public void ActivarLog(int n)
  {
    if (goLog == null)
    {
      return;
    }

    if (n == 1)
    {
      UIFadeSlideUtility.Show(goLog);
      ultimaVisibilidadLogActiva = goLog != null && goLog.activeInHierarchy;
      SetPausaPorLog(true);
    }
    else
    {
      UIFadeSlideUtility.Hide(goLog);
      SetPausaPorLog(false);
    }

  }



  public void ActivartooltipClima(int n)
  {
    if (widgetClima == null || !widgetClima.gameObject.activeInHierarchy)
    {
      if (climaTooltip != null)
      {
        UIFadeSlideUtility.Hide(climaTooltip);
      }
      return;
    }

    if (n == 1)
    {
      UIFadeSlideUtility.Show(climaTooltip);

      switch (CampaignManager.Instance.intTipoClima)
      {
        case 1: textClimaTooltip.text = TRADU.i.Traducir("Clima normal."); break;
        case 2: textClimaTooltip.text = TRADU.i.Traducir("Calor: todas las unidades obtienen 'Acalorado'."); break;
        case 3: textClimaTooltip.text = TRADU.i.Traducir("Lluvia: todas las unidades obtienen 'Mojado'."); break;
        case 4: textClimaTooltip.text = TRADU.i.Traducir("Nieve: todas las unidades obtienen 'Frío'."); break;
        case 10:
        {
          int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
          textClimaTooltip.text = idioma == TRADU.IdiomaIngles ? "Snowstorm: all units gain 'Cold', -2 Reflex Save. -2 Attack to ranged abilities."
            : idioma == TRADU.IdiomaPortugues ? "Tempestade de Neve: todas as unidades recebem 'Frio' e -2 TR Reflexos. -2 Ataque em habilidades à distância."
            : idioma == TRADU.IdiomaChinoSimplificado ? "暴风雪：所有单位获得“寒冷”，反射豁免 -2。远程技能攻击 -2。"
            : "Tormenta de Nieve: todas las unidades obtienen 'Frío' y -2 TS Reflejos. -2 Ataque a habilidades de rango.";
          break;
        }
        case 5: textClimaTooltip.text = TRADU.i.Traducir("Niebla: -1 Ataque a habilidades de rango."); break;
      }


    }
    else
    {
      UIFadeSlideUtility.Hide(climaTooltip);

    }

  }

  public void AbrirTooltipValor()
  {
    tooltipValorHoverActivo = true;
    if (coroutineTooltipValorDelay != null)
    {
      StopCoroutine(coroutineTooltipValorDelay);
    }

    coroutineTooltipValorDelay = StartCoroutine(AbrirTooltipValorConDelay());
  }

  public void CerrarTooltipValor()
  {
    tooltipValorHoverActivo = false;
    if (coroutineTooltipValorDelay != null)
    {
      StopCoroutine(coroutineTooltipValorDelay);
      coroutineTooltipValorDelay = null;
    }

    // El tooltip es hijo de la barra y se deformaría durante el repliegue.
    UIFadeSlideUtility.HideImmediate(tooltipValorES);
    UIFadeSlideUtility.HideImmediate(tooltipValorEN);
    UIFadeSlideUtility.HideImmediate(tooltipValorPO);
    UIFadeSlideUtility.HideImmediate(tooltipValorCH);
  }

  private IEnumerator AbrirTooltipValorConDelay()
  {
    float delay = Mathf.Max(0f, tooltipValorHoverDelay);
    if (delay > 0f)
    {
      yield return new WaitForSecondsRealtime(delay);
    }

    coroutineTooltipValorDelay = null;
    if (!tooltipValorHoverActivo)
    {
      yield break;
    }

    if (tooltipValorES != null)
    {
      UIFadeSlideUtility.Hide(tooltipValorES);
    }

    if (tooltipValorEN != null)
    {
      UIFadeSlideUtility.Hide(tooltipValorEN);
    }

    if (tooltipValorPO != null)
    {
      UIFadeSlideUtility.Hide(tooltipValorPO);
    }

    if (tooltipValorCH != null)
    {
      UIFadeSlideUtility.Hide(tooltipValorCH);
    }

    int idioma = TRADU.i != null ? TRADU.i.nIdioma : 1;
    GameObject tooltipSeleccionado = null;
    switch (idioma)
    {
      case 1: // Español
        tooltipSeleccionado = tooltipValorES;
        break;
      case 2: // Inglés
        tooltipSeleccionado = tooltipValorEN;
        break;
      case 3: // Portugués
        tooltipSeleccionado = tooltipValorPO;
        break;
      case TRADU.IdiomaChinoSimplificado:
        tooltipSeleccionado = tooltipValorCH != null ? tooltipValorCH : tooltipValorES;
        break;
      default:
        tooltipSeleccionado = tooltipValorES;
        break;
    }

    if (tooltipSeleccionado != null)
    {
      UIFadeSlideUtility.Show(tooltipSeleccionado);
    }
  }

  public void SombrearANoParticipantesHabilidad(List<object> unidades)
  {
    if (oscurecedor == null)
    {
      return;
    }

    ConfigurarCanvasOscurecedorCampoCompleto();

    Transform oscurecedorTransform = ObtenerTransformOscurecedorActivo();
    if (oscurecedorTransform == null)
    {
      return;
    }

    HashSet<object> unidadesSet = (unidades != null) ? new HashSet<object>(unidades) : new HashSet<object>();
    int ordenOscurecedor = ObtenerOrdenOscurecedor(oscurecedorTransform);
    foreach (Unidad uni in lUnidadesTotal)
    {
      Transform unidadTransform = uni.transform;
      bool esNoParticipante = ListaContieneObjeto(unidadesSet, uni, uni.gameObject);
      int posY = (uni.CasillaPosicion != null) ? uni.CasillaPosicion.posY : 0;
      AplicarOrdenDuranteOscurecedor(uni.gameObject, posY, !esNoParticipante, ordenOscurecedor);
      if (esNoParticipante)
      {
        // Sombrear y colocar respecto al oscurecedor según el modo visual.
        ConfigurarOscurecidoVisualUnidad(uni, true);
        if (usarOscurecimientoClasicoSoloUnidades)
        {
          AjustarOrdenRespectoOscurecedor(unidadTransform, oscurecedorTransform, true);
        }
      }
      else if (usarOscurecimientoClasicoSoloUnidades)
      {
        AjustarOrdenRespectoOscurecedor(unidadTransform, oscurecedorTransform, false);
      }
    }

    foreach (GameObject obstaculoGO in GameObject.FindGameObjectsWithTag("Obstaculo"))
    {
      Obstaculo obstaculo = obstaculoGO.GetComponent<Obstaculo>();
      if (obstaculo == null)
      {
        continue;
      }

      bool sombrearObstaculo = ListaContieneObjeto(unidadesSet, obstaculo, obstaculoGO);
      AjustarObstaculoDuranteSeleccion(obstaculo, sombrearObstaculo, oscurecedorTransform, ordenOscurecedor);
    }
  }

  public GameObject oscurecedor;
  [SerializeField] private bool usarOscurecimientoClasicoSoloUnidades;
  [SerializeField] private float margenExtraOscurecedor = 360f;
  [SerializeField] private float duracionEntradaOscurecedor = 0.1f;
  [SerializeField] private float duracionSalidaOscurecedor = 0.1f;
  private Canvas canvasOscurecedorCampoCompleto;
  private CanvasGroup grupoOscurecedorCampoCompleto;
  private GameObject oscurecedorCampoCompletoRuntime;
  private Coroutine corrutinaFadeOscurecedor;
  private const int OrdenOscurecedorCampoCompleto = 150;
  private const int OffsetOscurecedorParticipante = 200;
  private const int OffsetOscurecedorNoParticipante = -200;

  private void AjustarOscurecedorPantalla()
  {
    RectTransform rect = oscurecedor != null ? oscurecedor.GetComponent<RectTransform>() : null;
    if (rect == null || rect.parent == null)
    {
      return;
    }

    float margen = Mathf.Max(0f, margenExtraOscurecedor);
    float zLocal = rect.localPosition.z;

    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.offsetMin = new Vector2(-margen, -margen);
    rect.offsetMax = new Vector2(margen, margen);
    rect.localScale = Vector3.one;
    rect.localRotation = Quaternion.identity;

    Vector3 posicionLocal = rect.localPosition;
    posicionLocal.z = zLocal;
    rect.localPosition = posicionLocal;
  }

  private void ConfigurarCanvasOscurecedorCampoCompleto()
  {
    bool campoCompleto = !usarOscurecimientoClasicoSoloUnidades;
    oscurecedor.SetActive(!campoCompleto);
    if (!campoCompleto)
    {
      AjustarOscurecedorPantalla();
      if (oscurecedorCampoCompletoRuntime != null)
      {
        oscurecedorCampoCompletoRuntime.SetActive(false);
      }
      return;
    }

    if (oscurecedorCampoCompletoRuntime == null)
    {
      oscurecedorCampoCompletoRuntime = new GameObject(
        "OscurecedorCampoCompletoRuntime",
        typeof(RectTransform),
        typeof(Canvas),
        typeof(CanvasGroup));
      oscurecedorCampoCompletoRuntime.transform.SetParent(transform, false);

      canvasOscurecedorCampoCompleto = oscurecedorCampoCompletoRuntime.GetComponent<Canvas>();
      grupoOscurecedorCampoCompleto = oscurecedorCampoCompletoRuntime.GetComponent<CanvasGroup>();
      canvasOscurecedorCampoCompleto.renderMode = RenderMode.ScreenSpaceCamera;
      canvasOscurecedorCampoCompleto.worldCamera = Camera.main != null
        ? Camera.main
        : FindObjectOfType<Camera>();
      canvasOscurecedorCampoCompleto.planeDistance = 1f;
      canvasOscurecedorCampoCompleto.overrideSorting = true;
      canvasOscurecedorCampoCompleto.sortingLayerID = SortingLayer.NameToID("UI3D");
      canvasOscurecedorCampoCompleto.sortingOrder = OrdenOscurecedorCampoCompleto;
      grupoOscurecedorCampoCompleto.alpha = 0f;
      grupoOscurecedorCampoCompleto.interactable = false;
      grupoOscurecedorCampoCompleto.blocksRaycasts = false;

      GameObject panelGO = new GameObject(
        "Fondo",
        typeof(RectTransform),
        typeof(CanvasRenderer),
        typeof(Image));
      panelGO.transform.SetParent(oscurecedorCampoCompletoRuntime.transform, false);

      RectTransform panelRect = panelGO.GetComponent<RectTransform>();
      panelRect.anchorMin = Vector2.zero;
      panelRect.anchorMax = Vector2.one;
      panelRect.offsetMin = Vector2.zero;
      panelRect.offsetMax = Vector2.zero;

      Image imagenOriginal = oscurecedor.GetComponent<Image>();
      Image imagenCampoCompleto = panelGO.GetComponent<Image>();
      imagenCampoCompleto.color = imagenOriginal != null
        ? imagenOriginal.color
        : new Color(0f, 0f, 0f, 0.9f);
      imagenCampoCompleto.raycastTarget = false;
    }

    oscurecedorCampoCompletoRuntime.SetActive(true);
    IniciarFadeOscurecedor(true);
  }

  private void IniciarFadeOscurecedor(bool mostrar, Action alCompletar = null)
  {
    if (grupoOscurecedorCampoCompleto == null)
    {
      alCompletar?.Invoke();
      return;
    }

    if (corrutinaFadeOscurecedor != null)
    {
      StopCoroutine(corrutinaFadeOscurecedor);
    }

    float duracion = mostrar ? duracionEntradaOscurecedor : duracionSalidaOscurecedor;
    corrutinaFadeOscurecedor = StartCoroutine(
      FadeOscurecedorCoroutine(mostrar ? 1f : 0f, duracion, mostrar, alCompletar));
  }

  private IEnumerator FadeOscurecedorCoroutine(float alphaObjetivo, float duracion, bool mantenerActivo, Action alCompletar)
  {
    float alphaOrigen = grupoOscurecedorCampoCompleto.alpha;
    float tiempo = 0f;
    duracion = Mathf.Max(0f, duracion);

    while (tiempo < duracion)
    {
      tiempo += Time.unscaledDeltaTime;
      float progreso = duracion > 0f ? Mathf.Clamp01(tiempo / duracion) : 1f;
      grupoOscurecedorCampoCompleto.alpha = Mathf.Lerp(
        alphaOrigen,
        alphaObjetivo,
        Mathf.SmoothStep(0f, 1f, progreso));
      yield return null;
    }

    grupoOscurecedorCampoCompleto.alpha = alphaObjetivo;
    if (!mantenerActivo && oscurecedorCampoCompletoRuntime != null)
    {
      oscurecedorCampoCompletoRuntime.SetActive(false);
    }

    corrutinaFadeOscurecedor = null;
    alCompletar?.Invoke();
  }

  private Transform ObtenerTransformOscurecedorActivo()
  {
    if (!usarOscurecimientoClasicoSoloUnidades && oscurecedorCampoCompletoRuntime != null)
    {
      return oscurecedorCampoCompletoRuntime.transform;
    }

    return oscurecedor.activeInHierarchy ? oscurecedor.transform : null;
  }

  private int CalcularOrdenDuranteOscurecedor(int posY, bool esParticipante, int ordenOscurecedor)
  {
    int baseOrden = RenderOrderHelper.CalcularOrdenPorY(posY);
    int offset = esParticipante ? OffsetOscurecedorParticipante : OffsetOscurecedorNoParticipante;
    return ordenOscurecedor + offset + baseOrden;
  }

  private void AplicarOrdenDuranteOscurecedor(GameObject objetivo, int posY, bool esParticipante, int ordenOscurecedor)
  {
    if (objetivo == null)
    {
      return;
    }

    int ordenFinal = CalcularOrdenDuranteOscurecedor(posY, esParticipante, ordenOscurecedor);
    RenderOrderHelper.AplicarOrdenBase(objetivo, ordenFinal, "UI3D");
  }

  private static void ConfigurarOscurecidoVisualUnidad(Unidad unidad, bool sombrear)
  {
    if (unidad == null)
    {
      return;
    }

    unidad.SombrearPorHabilidad(sombrear);

    GameObject barraVida = unidad.ObtenerBarraVidaGO();
    if (barraVida != null)
    {
      barraVida.SetActive(!sombrear);
    }
  }

  public void MarcarUnidadComoParticipanteDuranteOscurecedor(Unidad unidad)
  {
    Transform oscurecedorTransform = ObtenerTransformOscurecedorActivo();
    if (unidad == null || oscurecedorTransform == null)
    {
      return;
    }

    int posY = unidad.CasillaPosicion != null ? unidad.CasillaPosicion.posY : 0;
    int ordenOscurecedor = ObtenerOrdenOscurecedor(oscurecedorTransform);
    AplicarOrdenDuranteOscurecedor(unidad.gameObject, posY, true, ordenOscurecedor);
    ConfigurarOscurecidoVisualUnidad(unidad, false);
    if (usarOscurecimientoClasicoSoloUnidades)
    {
      AjustarOrdenRespectoOscurecedor(unidad.transform, oscurecedorTransform, false);
    }
  }

  public void RefrescarOrdenVisualBatalla()
  {
    ReordenarTodoPorY();
  }

  private void ReordenarTodoPorY()
  {
    foreach (Unidad uni in lUnidadesTotal)
    {
      if (uni == null)
      {
        continue;
      }

      int posY = uni.CasillaPosicion != null ? uni.CasillaPosicion.posY : 0;
      RenderOrderHelper.AplicarOrdenPorY(uni.gameObject, posY, "UI3D");
    }

    foreach (GameObject obstaculoGO in GameObject.FindGameObjectsWithTag("Obstaculo"))
    {
      Obstaculo obstaculo = obstaculoGO.GetComponent<Obstaculo>();
      if (obstaculo == null)
      {
        continue;
      }

      int posY = obstaculo.CasillaPosicion != null ? obstaculo.CasillaPosicion.posY : 0;
      RenderOrderHelper.AplicarOrdenPorY(obstaculo.gameObject, posY);
    }
  }
  public void DesombrearANoParticipantesHabilidad(List<object> unidades)
  {
    if (oscurecedor == null)
    {
      return;
    }

    bool desvanecerCampoCompleto = !usarOscurecimientoClasicoSoloUnidades
      && oscurecedorCampoCompletoRuntime != null
      && oscurecedorCampoCompletoRuntime.activeInHierarchy;
    oscurecedor.SetActive(false);


    if (unidades != null)
    {
      foreach (var unidad in unidades)
      {
        if (unidad is Unidad)
        {
          ConfigurarOscurecidoVisualUnidad((Unidad)unidad, false);
        }
        else if (unidad is Obstaculo)
        {
          RestaurarObstaculoTrasDesombrear((Obstaculo)unidad);
        }
        else if (unidad is GameObject && ((GameObject)unidad).CompareTag("Obstaculo"))
        {
          Obstaculo obstaculo = ((GameObject)unidad).GetComponent<Obstaculo>();
          if (obstaculo != null)
          {
            RestaurarObstaculoTrasDesombrear(obstaculo);
          }
        }
      }
    }

    if (desvanecerCampoCompleto)
    {
      IniciarFadeOscurecedor(false, FinalizarDesombreadoVisual);
    }
    else
    {
      FinalizarDesombreadoVisual();
    }
  }

  private void FinalizarDesombreadoVisual()
  {
    RestaurarTodosLosObstaculosTrasDesombrear();
    ReordenarTodoPorY();
    oscurecedor.transform.SetAsFirstSibling();
  }

  // Pasarela para configurar dificultad desde BattleManager
  public void EstablecerDificultadCombate(int nivel)
  {
    var hd = GetComponent<Sistema.HandicapDificultad>();
    if (hd != null)
    {
      hd.EstablecerDificultadCombate(nivel);
    }
  }

  private static bool ListaContieneObjeto(HashSet<object> objetos, params object[] candidatos)
  {
    if (objetos == null || objetos.Count == 0)
    {
      return false;
    }

    foreach (object candidato in candidatos)
    {
      if (candidato != null && objetos.Contains(candidato))
      {
        return true;
      }
    }

    return false;
  }

  private static void AjustarOrdenRespectoOscurecedor(Transform objetivo, Transform oscurecedorTransform, bool colocarEncima)
  {
    if (objetivo == null || oscurecedorTransform == null)
    {
      return;
    }

    // Si no comparten padre, al menos mueve el objetivo al extremo de su propio padre
    // para que no quede siempre sobre el resto.
    if (objetivo.parent != oscurecedorTransform.parent)
    {
      if (objetivo.parent != null)
      {
        int maxIndex2 = objetivo.parent.childCount - 1;
        int newIndex2 = colocarEncima ? maxIndex2 : 0;
        newIndex2 = Mathf.Clamp(newIndex2, 0, maxIndex2);
        objetivo.SetSiblingIndex(newIndex2);
      }
      return;
    }

    int oscurecedorIndex = oscurecedorTransform.GetSiblingIndex();
    int maxIndex = objetivo.parent.childCount - 1;
    int newIndex = colocarEncima ? Mathf.Min(oscurecedorIndex + 1, maxIndex) : Mathf.Max(oscurecedorIndex - 1, 0);

    objetivo.SetSiblingIndex(newIndex);
  }

  private void AjustarObstaculoDuranteSeleccion(Obstaculo obstaculo, bool sombrear, Transform oscurecedorTransform, int ordenOscurecedor)
  {
    if (obstaculo == null)
    {
      return;
    }

    Transform obstaculoTransform = obstaculo.transform;
    if (!_siblingOriginalObstaculos.ContainsKey(obstaculoTransform) && obstaculoTransform.parent != null)
    {
      _siblingOriginalObstaculos[obstaculoTransform] = obstaculoTransform.GetSiblingIndex();
    }
    // En el modo clásico conserva el orden histórico por jerarquía.
    if (usarOscurecimientoClasicoSoloUnidades && obstaculoTransform.parent != null)
    {
      obstaculoTransform.SetSiblingIndex(0);
    }
    else if (usarOscurecimientoClasicoSoloUnidades)
    {
      AjustarOrdenRespectoOscurecedor(obstaculoTransform, oscurecedorTransform, false);
    }

    int posY = obstaculo.CasillaPosicion != null ? obstaculo.CasillaPosicion.posY : 0;
    int ordenObstaculo = CalcularOrdenDuranteOscurecedor(posY, !sombrear, ordenOscurecedor);

    AjustarRenderersObstaculo(obstaculoTransform, sombrear, ordenObstaculo, ordenObstaculo);

    Canvas obstaculoCanvas = obstaculoTransform.GetComponentInChildren<Canvas>(true);
    if (obstaculoCanvas != null)
    {
      if (!_canvasOriginalObstaculos.ContainsKey(obstaculoCanvas))
      {
        _canvasOriginalObstaculos[obstaculoCanvas] = (obstaculoCanvas.overrideSorting, obstaculoCanvas.sortingOrder);
      }

      obstaculoCanvas.overrideSorting = true;
      obstaculoCanvas.sortingOrder = ordenObstaculo;

      Transform barraVida = obstaculoCanvas.transform.Find("BarraVida");
      if (barraVida != null)
      {
        barraVida.gameObject.SetActive(!sombrear);
      }
    }
  }

  private int ObtenerOrdenOscurecedor(Transform oscurecedorTransform)
  {
    if (oscurecedorTransform == null)
    {
      return 0;
    }

    SortingGroup sg = oscurecedorTransform.GetComponentInChildren<SortingGroup>(true);
    if (sg != null)
    {
      return sg.sortingOrder;
    }

    Canvas canvas = oscurecedorTransform.GetComponentInChildren<Canvas>(true);
    if (canvas != null)
    {
      return canvas.sortingOrder;
    }

    Renderer rend = oscurecedorTransform.GetComponentInChildren<Renderer>(true);
    if (rend != null)
    {
      return rend.sortingOrder;
    }

    return 0;
  }

  private void AjustarRenderersObstaculo(Transform obstaculoTransform, bool sombrear, int ordenSombreado, int ordenDestacado)
  {
    foreach (SortingGroup sg in obstaculoTransform.GetComponentsInChildren<SortingGroup>(true))
    {
      if (!_sortingGroupOriginalObstaculos.ContainsKey(sg))
      {
        _sortingGroupOriginalObstaculos[sg] = (sg.sortingLayerID, sg.sortingOrder);
      }
      sg.sortingOrder = sombrear ? ordenSombreado : ordenDestacado;
    }

    foreach (Renderer renderer in obstaculoTransform.GetComponentsInChildren<Renderer>(true))
    {
      if (!_renderOriginalObstaculos.ContainsKey(renderer))
      {
        _renderOriginalObstaculos[renderer] = (renderer.sortingLayerID, renderer.sortingOrder);
      }

      renderer.sortingOrder = sombrear ? ordenSombreado : ordenDestacado;
    }
  }

  private void RestaurarTodosLosObstaculosTrasDesombrear()
  {
    foreach (GameObject obstaculoGO in GameObject.FindGameObjectsWithTag("Obstaculo"))
    {
      Obstaculo obstaculo = obstaculoGO.GetComponent<Obstaculo>();
      if (obstaculo == null)
      {
        continue;
      }

      RestaurarObstaculoTrasDesombrear(obstaculo);
    }
  }

  private void RestaurarObstaculoTrasDesombrear(Obstaculo obstaculo)
  {
    if (obstaculo == null)
    {
      return;
    }

    if (_siblingOriginalObstaculos.TryGetValue(obstaculo.transform, out int siblingIndex) && obstaculo.transform.parent != null)
    {
      int maxIndex = Mathf.Max(obstaculo.transform.parent.childCount - 1, 0);
      obstaculo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, maxIndex));
    }

    bool restauroOrden = RestaurarOrdenObstaculo(obstaculo.transform);

    Canvas obstaculoCanvas = obstaculo.transform.GetComponentInChildren<Canvas>(true);
    if (obstaculoCanvas != null)
    {
      if (_canvasOriginalObstaculos.TryGetValue(obstaculoCanvas, out var original))
      {
        obstaculoCanvas.overrideSorting = original.overrideSorting;
        obstaculoCanvas.sortingOrder = original.sortingOrder;
        restauroOrden = true;
      }
      else
      {
        obstaculoCanvas.overrideSorting = false;
        obstaculoCanvas.sortingOrder = 0;
      }

      Transform barraVida = obstaculoCanvas.transform.Find("BarraVida");
      if (barraVida != null)
      {
        barraVida.gameObject.SetActive(true);
      }
    }

    if (!restauroOrden)
    {
      int posY = obstaculo.CasillaPosicion != null
        ? obstaculo.CasillaPosicion.posY
        : 0;
      RenderOrderHelper.AplicarOrdenPorY(obstaculo.gameObject, posY);
    }
  }

  private bool RestaurarOrdenObstaculo(Transform obstaculoTransform)
  {
    bool restauro = false;
    foreach (SortingGroup sg in obstaculoTransform.GetComponentsInChildren<SortingGroup>(true))
    {
      if (_sortingGroupOriginalObstaculos.TryGetValue(sg, out var original))
      {
        sg.sortingLayerID = original.sortingLayerId;
        sg.sortingOrder = original.sortingOrder;
        restauro = true;
      }
    }

    foreach (Renderer renderer in obstaculoTransform.GetComponentsInChildren<Renderer>(true))
    {
      if (_renderOriginalObstaculos.TryGetValue(renderer, out var original))
      {
        renderer.sortingLayerID = original.sortingLayerId;
        renderer.sortingOrder = original.sortingOrder;
        restauro = true;
      }
    }

    return restauro;
  }

  public bool modoRapidoActivado = false;
  public GameObject btnModoRapido;

  public bool PausaCombateActiva
  {
    get { return pausaManualCombateActiva || pausaTooltipTutorialActiva; }
  }

  // Leer el log no congela el combate: solo retiene a las unidades entre acciones (fondo, idle y VFX siguen).
  public bool EsperaPorLecturaLogActiva => pausaPorLogActiva;

  // Espera mientras el jugador lee el log. Devuelve true si tuvo que esperar.
  public static async Task<bool> EsperarLecturaLogCombateAsync()
  {
    bool espero = false;
    BattleManager battleManager = Instance;
    while (battleManager != null && battleManager.pausaPorLogActiva && !DebeAbortarDelayPorCierre())
    {
      espero = true;
      try
      {
        await Task.Delay(Timeout.InfiniteTimeSpan, battleManager.ObtenerTokenCambioEstadoPausa());
      }
      catch (TaskCanceledException)
      {
      }

      battleManager = Instance;
    }

    return espero;
  }

  public static async Task DelayCombateAsync(int milliseconds)
  {
    await DelayCombateAsync(TimeSpan.FromMilliseconds(Mathf.Max(0, milliseconds)));
  }

  public static async Task DelayCombateAsync(TimeSpan duration)
  {
    if (duration <= TimeSpan.Zero || DebeAbortarDelayPorCierre())
    {
      return;
    }

    BattleManager battleManager = Instance;
    if (battleManager == null)
    {
      await Task.Delay(duration);
      return;
    }

    double restanteMs = duration.TotalMilliseconds;

    while (restanteMs > 0d)
    {
      if (DebeAbortarDelayPorCierre())
      {
        return;
      }

      battleManager = Instance;
      if (battleManager == null)
      {
        if (DebeAbortarDelayPorCierre())
        {
          return;
        }

        await Task.Delay(TimeSpan.FromMilliseconds(restanteMs));
        return;
      }

      while (battleManager.PausaCombateActiva)
      {
        if (DebeAbortarDelayPorCierre())
        {
          return;
        }

        CancellationToken tokenCambioEstadoPausa = battleManager.ObtenerTokenCambioEstadoPausa();
        try
        {
          await Task.Delay(Timeout.InfiniteTimeSpan, tokenCambioEstadoPausa);
        }
        catch (TaskCanceledException)
        {
          if (DebeAbortarDelayPorCierre())
          {
            return;
          }
        }

        battleManager = Instance;
        if (battleManager == null)
        {
          if (DebeAbortarDelayPorCierre())
          {
            return;
          }

          await Task.Delay(TimeSpan.FromMilliseconds(restanteMs));
          return;
        }
      }

      CancellationToken tokenDelayActiva = battleManager.ObtenerTokenCambioEstadoPausa();
      Stopwatch cronometro = Stopwatch.StartNew();
      try
      {
        await Task.Delay(TimeSpan.FromMilliseconds(restanteMs), tokenDelayActiva);
        return;
      }
      catch (TaskCanceledException)
      {
        if (DebeAbortarDelayPorCierre())
        {
          return;
        }

        restanteMs = Math.Max(0d, restanteMs - cronometro.Elapsed.TotalMilliseconds);
      }
    }
  }

  private static bool DebeAbortarDelayPorCierre()
  {
    return aplicacionCerrandose || !Application.isPlaying;
  }

  private void TogglePausaManualCombate()
  {
    SetPausaManualCombate(!pausaManualCombateActiva);
  }

  private void SetPausaPorLog(bool activa)
  {
    if (pausaPorLogActiva == activa)
    {
      return;
    }

    pausaPorLogActiva = activa;
    NotificarCambioEstadoPausaCombate();
  }

  private void SetPausaManualCombate(bool activa)
  {
    if (pausaManualCombateActiva == activa)
    {
      ActualizarIndicadorPausaCombate();
      return;
    }

    pausaManualCombateActiva = activa;
    NotificarCambioEstadoPausaCombate();
    ActualizarIndicadorPausaCombate();
    AplicarEscalaTiempoCombate();
  }

  public void SetPausaTooltipTutorial(bool activa)
  {
    if (pausaTooltipTutorialActiva == activa)
    {
      return;
    }

    pausaTooltipTutorialActiva = activa;
    NotificarCambioEstadoPausaCombate();
    AplicarEscalaTiempoCombate();
  }

  private void SincronizarPausaConVisibilidadLog()
  {
    bool logActivo = goLog != null && goLog.activeInHierarchy;
    if (logActivo == ultimaVisibilidadLogActiva)
    {
      return;
    }

    ultimaVisibilidadLogActiva = logActivo;

    if (logActivo && !pausaPorLogActiva)
    {
      SetPausaPorLog(true);
    }
    else if (!logActivo && pausaPorLogActiva)
    {
      SetPausaPorLog(false);
    }
  }

  private CancellationToken ObtenerTokenCambioEstadoPausa()
  {
    if (cambioEstadoPausaDelayCts == null)
    {
      cambioEstadoPausaDelayCts = new CancellationTokenSource();
    }

    return cambioEstadoPausaDelayCts.Token;
  }

  private void NotificarCambioEstadoPausaCombate()
  {
    CancellationTokenSource ctsAnterior = cambioEstadoPausaDelayCts;
    cambioEstadoPausaDelayCts = new CancellationTokenSource();

    if (ctsAnterior == null)
    {
      return;
    }

    try
    {
      ctsAnterior.Cancel();
    }
    catch (ObjectDisposedException)
    {
    }
    finally
    {
      ctsAnterior.Dispose();
    }
  }

  private void CancelarCambioEstadoPausaDelay()
  {
    if (cambioEstadoPausaDelayCts == null)
    {
      return;
    }

    try
    {
      cambioEstadoPausaDelayCts.Cancel();
    }
    catch (ObjectDisposedException)
    {
    }
    finally
    {
      cambioEstadoPausaDelayCts.Dispose();
      cambioEstadoPausaDelayCts = null;
    }
  }

  private void ActualizarIndicadorPausaCombate()
  {
    EnsureTextoPausaCombate();
    if (goTextoPausaCombate == null || txtPausaCombate == null)
    {
      return;
    }

    txtPausaCombate.text = ObtenerTextoPausa();

    if (pausaManualCombateActiva)
    {
      UIFadeSlideUtility.Show(goTextoPausaCombate);
    }
    else
    {
      UIFadeSlideUtility.Hide(goTextoPausaCombate);
    }
  }

  private void EnsureTextoPausaCombate()
  {
    if (goTextoPausaCombate != null)
    {
      return;
    }

    Canvas canvasObjetivo = null;
    if (txtLog != null && txtLog.canvas != null)
    {
      canvasObjetivo = txtLog.canvas.rootCanvas != null ? txtLog.canvas.rootCanvas : txtLog.canvas;
    }
    else if (UICanvasTurnoJugador != null)
    {
      Canvas canvasJugador = UICanvasTurnoJugador.GetComponentInParent<Canvas>(true);
      if (canvasJugador != null)
      {
        canvasObjetivo = canvasJugador.rootCanvas != null ? canvasJugador.rootCanvas : canvasJugador;
      }
    }
    else
    {
      canvasObjetivo = GetComponentInChildren<Canvas>(true);
    }

    if (canvasObjetivo == null)
    {
      return;
    }

    goTextoPausaCombate = new GameObject("TextoPausaCombate", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
    goTextoPausaCombate.transform.SetParent(canvasObjetivo.transform, false);

    RectTransform rect = (RectTransform)goTextoPausaCombate.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.anchoredPosition = new Vector2(0f, 28f);
    rect.sizeDelta = new Vector2(420f, 90f);

    txtPausaCombate = goTextoPausaCombate.GetComponent<TextMeshProUGUI>();
    txtPausaCombate.alignment = TextAlignmentOptions.Center;
    txtPausaCombate.fontSize = 42f;
    txtPausaCombate.fontStyle = FontStyles.SmallCaps;
    txtPausaCombate.enableWordWrapping = false;
    txtPausaCombate.raycastTarget = false;
    txtPausaCombate.color = new Color(1f, 1f, 1f, 0.72f);
    txtPausaCombate.text = "Pausa";

    if (txtLog != null && txtLog.font != null)
    {
      txtPausaCombate.font = txtLog.font;
    }
    else if (rondaText != null && rondaText.font != null)
    {
      txtPausaCombate.font = rondaText.font;
    }

    UIFadeSlide anim = UIFadeSlideUtility.Ensure(goTextoPausaCombate);
    if (anim != null)
    {
      anim.SetDurations(0.12f, 0.1f);
      anim.SetOffsets(new Vector2(0f, 12f), new Vector2(0f, -12f));
      anim.SetFollowMouse(false, Vector2.zero);
    }

    UIFadeSlideUtility.HideImmediate(goTextoPausaCombate);
  }

  private string ObtenerTextoPausa()
  {
    if (TRADU.i == null)
    {
      return "Pausa";
    }

    string traducido = TRADU.i.Traducir("Pausa");
    if (TRADU.i.nIdioma == 2)
    {
      return string.IsNullOrWhiteSpace(traducido) || string.Equals(traducido, "Pausa", StringComparison.OrdinalIgnoreCase)
        ? "Pause"
        : traducido;
    }

    return string.IsNullOrWhiteSpace(traducido) ? "Pausa" : traducido;
  }

  private void AplicarEscalaTiempoCombate()
  {
    Time.timeScale = PausaCombateActiva
      ? 0f
      : ObtenerEscalaTiempoCombate();
  }

  // En el tutorial se usa siempre la velocidad rapida original y se ignora "solo turnos enemigos".
  public int NivelVelocidadCombateEfectivo
  {
    get { return GameSpeedSettings.CombatLevel; }
  }

  private float ObtenerEscalaTiempoCombate()
  {
    if (!modoRapidoActivado)
    {
      return TimeScaleNormal;
    }

    if (GameSpeedSettings.CombatOnlyEnemies && !EsTurnoEnemigoActivo())
    {
      return TimeScaleNormal;
    }

    return GameSpeedSettings.CombatTimeScale(NivelVelocidadCombateEfectivo);
  }

  private bool EsTurnoEnemigoActivo()
  {
    return unidadActiva != null && unidadActiva.CasillaPosicion != null && unidadActiva.CasillaPosicion.lado == 1;
  }

  public void RefrescarEscalaTiempoCombate()
  {
    AplicarEscalaTiempoCombate();
  }

  public void btnCambiarEstadoModoRapido()
  {
    if (EntradaBatallaBloqueadaPorUI)
    {
      return;
    }

    ActivarModoRapido(!modoRapidoActivado);
  }
  public void ActivarModoRapido(bool activar)
  {
    if (activar)
    {
      modoRapidoActivado = true;
      PlayerPrefs.SetInt("modoRapido", modoRapidoActivado ? 1 : 0);
      PlayerPrefs.Save();

      btnModoRapido.transform.GetChild(0).gameObject.SetActive(false);
      btnModoRapido.transform.GetChild(1).gameObject.SetActive(true);

    }
    else
    {
      modoRapidoActivado = false;
      PlayerPrefs.SetInt("modoRapido", modoRapidoActivado ? 1 : 0);
      PlayerPrefs.Save();

      btnModoRapido.transform.GetChild(0).gameObject.SetActive(true);
      btnModoRapido.transform.GetChild(1).gameObject.SetActive(false);
    }

    AplicarEscalaTiempoCombate();
    GameSpeedSettings.NotificarCambioModoRapido();

  }

  public void ActualizarCasillasMelee()
  {
    if (lCasillasTotal == null)
    {
      return;
    }


    foreach (Casilla casillas in lCasillasTotal)
    {
      if (casillas != null)
      {
        casillas.activarCapaMelee(false);
      }
    } //Resetear todas las casillas
    if (unidadActiva == null)
    {
      return;
    }

    if (unidadActiva.GetComponent<IAUnidad>() != null) //IA descartados
    {
      return;
    }

    if (unidadActiva.ObtenerAPActual() < 1)
    {
      return;
    }

    bool tieneAlgunahabilidadMelee = false;
    foreach (Habilidad habilidadActiva in unidadActiva.GetComponents<Habilidad>())
    {
      if (habilidadActiva.esMelee)
      {
        tieneAlgunahabilidadMelee = true;
        break;
      }
      else
      {
        tieneAlgunahabilidadMelee = false;
      }
    }

    if (!tieneAlgunahabilidadMelee)
    { return; }


    // Marcar solo casillas vacías que sean atacables en melee.
    // Regla: columna 3 siempre atacable; columna 2 atacable solo si la casilla delante contiene
    // un obstáculo que permite atacar por detrás o una unidad

    Casilla casillaActual = unidadActiva.CasillaPosicion;
    if (casillaActual == null || casillaActual.Presente != unidadActiva.gameObject)
    {
      casillaActual = lCasillasTotal.FirstOrDefault(c => c.Presente == unidadActiva.gameObject);
      if (casillaActual != null)
      {
        unidadActiva.CasillaPosicion = casillaActual;
      }
    }

    if (EstaEnPosMelee(casillaActual, true))
    { return; } //Si ya está en melee no marcar nada

    if (ladoB == null || ladoB.casillasLado == null)
    {
      return;
    }

    foreach (Casilla casilla in ladoB.casillasLado)
    {
      if (casilla == null)
      {
        continue;
      }

      if (EstaEnPosMelee(casilla))
      {
        casilla.activarCapaMelee(true);

      }
      else
      {
        casilla.activarCapaMelee(false);
      }
    }

  }

  public bool MostrarPreviewHoverHostilDesdeCasilla(Casilla origenPreview)
  {
    if (!PuedeMostrarPreviewHoverHostil(origenPreview))
    {
      if (PreviewHoverHostilActivo())
      {
        LimpiarPreviewHoverHostil();
      }
      return false;
    }

    if (casillaOrigenPreviewHoverHostil == origenPreview)
    {
      MostrarFantasmaPreviewHoverHostil(origenPreview);
      return true;
    }

    if (PreviewHoverHostilActivo())
    {
      LimpiarPreviewHoverHostil();
    }

    previewHoverMeleeGenericoActivo = false;
    if (!TryInferirPatronRangoHostil(out int alcanceBase, out int ancho))
    {
      return false;
    }

    GuardarEstadoVisualPreviewHoverHostil();
    casillaOrigenPreviewHoverHostil = origenPreview;

    foreach (Casilla casilla in lCasillasTotal)
    {
      OcultarCapasHostilesParaPreview(casilla);
    }

    HashSet<Casilla> casillasNegras;
    HashSet<Casilla> casillasRojas = CalcularCasillasRangoHostilDesde(origenPreview, alcanceBase, ancho, HabilidadActiva.esMelee, out casillasNegras);
    ActualizarUnidadesPosiblesPreviewHoverHostil(casillasRojas);
    ActualizarVisibilidadBarrasVidaObjetivos();

    foreach (Casilla casillaNegra in casillasNegras)
    {
      if (casillaNegra == null)
      {
        continue;
      }

      casillaNegra.ActivarCapaColorNegro();
      casillasPreviewHoverHostil.Add(casillaNegra);
    }

    foreach (Casilla casillaRoja in casillasRojas)
    {
      if (casillaRoja == null)
      {
        continue;
      }

      casillaRoja.ActivarCapaColorRojo();
      casillasPreviewHoverHostil.Add(casillaRoja);
    }

    MostrarFantasmaPreviewHoverHostil(origenPreview);
    SincronizarMarcasHabilidadActiva();
    ActualizarTextoSeleccionObjetivo();
    return true;
  }

  public bool MostrarPreviewHoverMeleeGenericoDesdeCasilla(Casilla origenPreview)
  {
    if (!PuedeMostrarPreviewHoverMeleeGenerico(origenPreview))
    {
      if (previewHoverMeleeGenericoActivo)
      {
        LimpiarPreviewHoverHostil();
      }
      return false;
    }

    if (previewHoverMeleeGenericoActivo && casillaOrigenPreviewHoverHostil == origenPreview)
    {
      MostrarFantasmaPreviewHoverHostil(origenPreview);
      return true;
    }

    if (PreviewHoverHostilActivo())
    {
      LimpiarPreviewHoverHostil();
    }

    GuardarEstadoVisualPreviewHoverHostil();
    casillaOrigenPreviewHoverHostil = origenPreview;
    previewHoverMeleeGenericoActivo = true;

    foreach (Casilla casilla in lCasillasTotal)
    {
      OcultarCapasHostilesParaPreview(casilla);
    }

    HashSet<Casilla> casillasNegras;
    HashSet<Casilla> casillasRojas = CalcularCasillasRangoHostilDesde(origenPreview, 1, 1, true, out casillasNegras);
    unidadesPosiblesPreviewHoverHostil.Clear();
    obstaculosPosiblesPreviewHoverHostil.Clear();
    ActualizarVisibilidadBarrasVidaObjetivos();

    foreach (Casilla casillaNegra in casillasNegras)
    {
      if (casillaNegra == null)
      {
        continue;
      }

      casillaNegra.ActivarCapaColorNegro();
      casillasPreviewHoverHostil.Add(casillaNegra);
    }

    foreach (Casilla casillaRoja in casillasRojas)
    {
      if (casillaRoja == null)
      {
        continue;
      }

      casillaRoja.ActivarCapaColorRojo();
      casillasPreviewHoverHostil.Add(casillaRoja);
    }

    MostrarFantasmaPreviewHoverHostil(origenPreview);
    SincronizarMarcasHabilidadActiva();
    ActualizarTextoSeleccionObjetivo();
    return true;
  }

  public void LimpiarPreviewHoverHostil()
  {
    if (!PreviewHoverHostilActivo())
    {
      unidadesPosiblesPreviewHoverHostil.Clear();
      obstaculosPosiblesPreviewHoverHostil.Clear();
      previewHoverMeleeGenericoActivo = false;
      OcultarFantasmaPreviewHoverHostil();
      ActualizarVisibilidadBarrasVidaObjetivos();
      return;
    }

    foreach (KeyValuePair<Casilla, EstadoVisualCasillaPreview> par in estadosPreviewHoverHostil)
    {
      RestaurarEstadoVisualCasillaPreview(par.Key, par.Value);
    }

    estadosPreviewHoverHostil.Clear();
    casillasPreviewHoverHostil.Clear();
    unidadesPosiblesPreviewHoverHostil.Clear();
    obstaculosPosiblesPreviewHoverHostil.Clear();
    casillaOrigenPreviewHoverHostil = null;
    previewHoverMeleeGenericoActivo = false;
    OcultarFantasmaPreviewHoverHostil();
    ActualizarVisibilidadBarrasVidaObjetivos();
    SincronizarMarcasHabilidadActiva();
    ActualizarTextoSeleccionObjetivo();
  }

  private void ActualizarPreviewAmenazaMeleeIA()
  {
    Unidad unidadPreview = ObtenerUnidadAmenazaMeleeIAObjetivo();
    Casilla origenPreview = unidadPreview != null ? unidadPreview.CasillaPosicion : null;
    bool esTurnoJugador = unidadActiva != null && unidadActiva.GetComponent<IAUnidad>() == null;
    if (unidadPreview == unidadAmenazaMeleeIA && origenPreview == origenAmenazaMeleeIA)
    {
      ReaplicarCapasAmenazaMeleeIA();
      if (!esTurnoJugador && estadosVisualesMovimientoAmenazaMeleeIA.Count > 0)
      {
        OcultarVisualesMovimientoDuranteAmenazaMeleeIA();
      }
      return;
    }

    LimpiarPreviewAmenazaMeleeIA();
    if (unidadPreview == null || origenPreview == null || lCasillasTotal == null)
    {
      return;
    }

    HashSet<Casilla> casillasRojasMelee = new HashSet<Casilla>();
    HashSet<Casilla> casillasRojasRango = new HashSet<Casilla>();
    HashSet<Casilla> casillasNegras = new HashSet<Casilla>();
    IAUnidad iaUnidadPreview = unidadPreview.GetComponent<IAUnidad>();
    bool mostrarRangoEnHover = esTurnoJugador && iaUnidadPreview != null;
    foreach (IAHabilidad habilidad in unidadPreview.GetComponents<IAHabilidad>())
    {
      if (habilidad == null || !habilidad.enabled || !habilidad.esHostil)
      {
        continue;
      }

      bool incluirMelee = habilidad.esMelee && habilidad.hActualCooldown <= 0;
      bool incluirRango = mostrarRangoEnHover && !habilidad.esMelee && !(habilidad is DestruirObstaculo);
      if (!incluirMelee && !incluirRango)
      {
        continue;
      }

      HashSet<Casilla> negrasHabilidad;
      HashSet<Casilla> rojasHabilidad = CalcularCasillasRangoHostilDesde(
        origenPreview,
        Mathf.Max(0, habilidad.hAlcance),
        Mathf.Max(0, habilidad.hAncho),
        incluirMelee,
        out negrasHabilidad,
        unidadPreview);
      if (incluirMelee)
      {
        if (HayObjetivoValidoMeleeEnCasillas(unidadPreview, habilidad, rojasHabilidad))
        {
          casillasRojasMelee.UnionWith(rojasHabilidad);
          casillasNegras.UnionWith(negrasHabilidad);
        }
      }
      else
      {
        casillasRojasRango.UnionWith(rojasHabilidad);
      }
    }

    bool mostrarMelee = casillasRojasMelee.Count > 0;
    HashSet<Casilla> casillasRojas = mostrarMelee ? casillasRojasMelee : casillasRojasRango;
    if (!mostrarMelee)
    {
      casillasNegras.Clear();
    }

    unidadAmenazaMeleeIA = unidadPreview;
    origenAmenazaMeleeIA = origenPreview;
    if (casillasRojas.Count == 0 && casillasNegras.Count == 0)
    {
      return;
    }

    if (!esTurnoJugador)
    {
      OcultarVisualesMovimientoDuranteAmenazaMeleeIA();
    }
    casillasNegras.ExceptWith(casillasRojas);

    foreach (Casilla casilla in casillasNegras)
    {
      GuardarEstadoAmenazaMeleeIA(casilla);
      casillasNegrasAmenazaMeleeIA.Add(casilla);
      casilla.ActivarCapaColorNegro();
      AtenuarRenderersAmenazaMeleeIA(casilla.MarcaMeleeAtraviesa);
      ConfigurarFlechaAmenazaMeleeIA(casilla.MarcaMeleeAtraviesa);
    }

    foreach (Casilla casilla in casillasRojas)
    {
      GuardarEstadoAmenazaMeleeIA(casilla);
      casillasRojasAmenazaMeleeIA.Add(casilla);
      casilla.ActivarCapaColorRojo();
      GameObject capaRoja = casilla.transform.childCount > 1
        ? casilla.transform.GetChild(1).gameObject
        : null;
      bool esSoloRango = casillasRojasRango.Contains(casilla) && !casillasRojasMelee.Contains(casilla);
      AtenuarRenderersAmenazaMeleeIA(capaRoja, esSoloRango);
    }
  }

  private bool HayObjetivoValidoMeleeEnCasillas(Unidad atacante, IAHabilidad habilidad, IEnumerable<Casilla> casillas)
  {
    if (atacante == null || habilidad == null || casillas == null || atacante.CasillaPosicion == null)
    {
      return false;
    }

    IAUnidad iaAtacante = atacante.GetComponent<IAUnidad>();
    Unidad provocador = atacante.ObtenerProvocadorVigente();
    foreach (Casilla casilla in casillas)
    {
      if (casilla == null || casilla.Presente == null)
      {
        continue;
      }

      Unidad objetivo = casilla.Presente.GetComponent<Unidad>();
      if (objetivo != null)
      {
        bool esEnemigo = objetivo.CasillaPosicion != null
          && objetivo.CasillaPosicion.lado != atacante.CasillaPosicion.lado;
        bool puedeVerlo = objetivo.ObtenerEstaEscondido() <= 0
          || (iaAtacante != null && iaAtacante.bPuedeVerEscondidos);
        if (esEnemigo && objetivo.HP_actual > 0f && puedeVerlo && (provocador == null || objetivo == provocador))
        {
          return true;
        }

        continue;
      }

      if (provocador == null && habilidad.afectaObstaculos && casilla.Presente.GetComponent<Obstaculo>() != null)
      {
        return true;
      }
    }

    return false;
  }

  private Unidad ObtenerUnidadAmenazaMeleeIAObjetivo()
  {
    if (unidadActiva == null || SeleccionandoObjetivo || HabilidadActiva != null || vistaTacticaActiva)
    {
      return null;
    }

    IAUnidad iaActiva = unidadActiva.GetComponent<IAUnidad>();
    if (iaActiva != null)
    {
      // En el turno de un enemigo escondido no se pinta su amenaza: delataría dónde está.
      return unidadActiva != unidadAmenazaMeleeIASuprimida
        && !unidadActiva.EstaOcultoVisualmenteParaJugador()
        && unidadActiva.CasillaPosicion != null
        && unidadActiva.CasillaPosicion.lado == 1
          ? unidadActiva
          : null;
    }

    Unidad unidadHover = EsIAEnemigaDeUnidadActiva(unidadHoverBajoMouse) ? unidadHoverBajoMouse : null;
    if (unidadHover != null)
    {
      return unidadHover;
    }

    Unidad unidadFijada = scUIInfoChar != null ? scUIInfoChar.unidadFijadaActual : null;
    return EsIAEnemigaDeUnidadActiva(unidadFijada) && !unidadFijada.EstaOcultoVisualmenteParaJugador() ? unidadFijada : null;
  }

  private bool EsIAEnemigaDeUnidadActiva(Unidad unidad)
  {
    return unidad != null
      && unidad.GetComponent<IAUnidad>() != null
      && unidad.CasillaPosicion != null
      && unidadActiva != null
      && unidadActiva.CasillaPosicion != null
      && unidad.CasillaPosicion.lado != unidadActiva.CasillaPosicion.lado;
  }

  private void GuardarEstadoAmenazaMeleeIA(Casilla casilla)
  {
    if (casilla == null || estadosAmenazaMeleeIA.ContainsKey(casilla))
    {
      return;
    }

    MeshRenderer meshRenderer = casilla.GetComponent<MeshRenderer>();
    estadosAmenazaMeleeIA.Add(casilla, new EstadoVisualCasillaPreview
    {
      capaAzulActiva = ObtenerCapaCasillaActiva(casilla, 0),
      capaRojaActiva = ObtenerCapaCasillaActiva(casilla, 1),
      capaNegraActiva = ObtenerCapaCasillaActiva(casilla, 2),
      meshRendererActivo = meshRenderer == null || meshRenderer.enabled,
      marcaMeleeAtraviesaActiva = casilla.MarcaMeleeAtraviesa != null && casilla.MarcaMeleeAtraviesa.activeSelf
    });
  }

  private void ReaplicarCapasAmenazaMeleeIA()
  {
    foreach (Casilla casilla in casillasNegrasAmenazaMeleeIA)
    {
      casilla?.ActivarCapaColorNegro();
    }

    foreach (Casilla casilla in casillasRojasAmenazaMeleeIA)
    {
      casilla?.ActivarCapaColorRojo();
    }
  }

  private void AtenuarRenderersAmenazaMeleeIA(GameObject visual, bool esPreviewRango = false)
  {
    if (visual == null)
    {
      return;
    }

    foreach (Renderer rendererVisual in visual.GetComponentsInChildren<Renderer>(true))
    {
      if (rendererVisual == null || propiedadesVisualesAmenazaMeleeIA.ContainsKey(rendererVisual))
      {
        continue;
      }

      MaterialPropertyBlock propiedadesOriginales = new MaterialPropertyBlock();
      rendererVisual.GetPropertyBlock(propiedadesOriginales);
      propiedadesVisualesAmenazaMeleeIA.Add(rendererVisual, propiedadesOriginales);

      Material material = rendererVisual.sharedMaterial;
      if (material == null)
      {
        continue;
      }

      string propiedadColor = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
      if (!material.HasProperty(propiedadColor))
      {
        continue;
      }

      Color colorBase = material.GetColor(propiedadColor);
      float intensidadColor = esPreviewRango ? 0.18f : 0.28f;
      float intensidadAlpha = esPreviewRango ? 0.35f : 0.5f;
      MaterialPropertyBlock propiedadesAtenuadas = new MaterialPropertyBlock();
      rendererVisual.GetPropertyBlock(propiedadesAtenuadas);
      propiedadesAtenuadas.SetColor(propiedadColor, new Color(
        colorBase.r * intensidadColor,
        colorBase.g * intensidadColor,
        colorBase.b * intensidadColor,
        colorBase.a * intensidadAlpha));
      rendererVisual.SetPropertyBlock(propiedadesAtenuadas);
    }
  }

  private void OcultarVisualesMovimientoDuranteAmenazaMeleeIA()
  {
    if (lCasillasTotal == null)
    {
      return;
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null)
      {
        continue;
      }

      OcultarVisualMovimientoAmenazaMeleeIA(casilla.Mover);
      OcultarVisualMovimientoAmenazaMeleeIA(casilla.MoverCostoso);
      OcultarVisualMovimientoAmenazaMeleeIA(casilla.Desplazable);
      OcultarVisualMovimientoAmenazaMeleeIA(casilla.MarcaMelee);
    }
  }

  private void OcultarVisualMovimientoAmenazaMeleeIA(GameObject visual)
  {
    if (visual == null)
    {
      return;
    }

    if (!estadosVisualesMovimientoAmenazaMeleeIA.ContainsKey(visual))
    {
      estadosVisualesMovimientoAmenazaMeleeIA.Add(visual, visual.activeSelf);
    }

    if (visual.activeSelf)
    {
      visual.SetActive(false);
    }
  }

  private void ConfigurarFlechaAmenazaMeleeIA(GameObject flecha)
  {
    if (flecha == null)
    {
      return;
    }

    Transform transformFlecha = flecha.transform;
    if (!transformsFlechasAmenazaMeleeIA.TryGetValue(transformFlecha, out EstadoTransformAmenazaMeleeIA estadoOriginal))
    {
      estadoOriginal = new EstadoTransformAmenazaMeleeIA
      {
        rotacionLocal = transformFlecha.localRotation,
        escalaLocal = transformFlecha.localScale
      };
      transformsFlechasAmenazaMeleeIA.Add(transformFlecha, estadoOriginal);
    }

    transformFlecha.localRotation = estadoOriginal.rotacionLocal * Quaternion.Euler(0f, 180f, 0f);
    transformFlecha.localScale = estadoOriginal.escalaLocal * 0.78f;
  }

  public void OcultarAmenazaMeleeIAPorEjecucion(Unidad unidad)
  {
    if (unidad == null)
    {
      return;
    }

    unidadAmenazaMeleeIASuprimida = unidad;
    LimpiarPreviewAmenazaMeleeIA();
  }

  public void LimpiarPreviewAmenazaMeleeIA()
  {
    foreach (KeyValuePair<Transform, EstadoTransformAmenazaMeleeIA> par in transformsFlechasAmenazaMeleeIA)
    {
      if (par.Key != null)
      {
        par.Key.localRotation = par.Value.rotacionLocal;
        par.Key.localScale = par.Value.escalaLocal;
      }
    }

    transformsFlechasAmenazaMeleeIA.Clear();
    foreach (KeyValuePair<Renderer, MaterialPropertyBlock> par in propiedadesVisualesAmenazaMeleeIA)
    {
      if (par.Key != null)
      {
        par.Key.SetPropertyBlock(par.Value);
      }
    }

    propiedadesVisualesAmenazaMeleeIA.Clear();
    foreach (KeyValuePair<GameObject, bool> par in estadosVisualesMovimientoAmenazaMeleeIA)
    {
      if (par.Key != null)
      {
        par.Key.SetActive(par.Value);
      }
    }

    estadosVisualesMovimientoAmenazaMeleeIA.Clear();
    foreach (KeyValuePair<Casilla, EstadoVisualCasillaPreview> par in estadosAmenazaMeleeIA)
    {
      RestaurarEstadoVisualCasillaPreview(par.Key, par.Value);
    }

    estadosAmenazaMeleeIA.Clear();
    casillasRojasAmenazaMeleeIA.Clear();
    casillasNegrasAmenazaMeleeIA.Clear();
    unidadAmenazaMeleeIA = null;
    origenAmenazaMeleeIA = null;
  }

  private bool PreviewHoverHostilActivo()
  {
    return casillaOrigenPreviewHoverHostil != null || estadosPreviewHoverHostil.Count > 0 || casillasPreviewHoverHostil.Count > 0;
  }

  private bool ShiftPreviewHoverHostilPresionado()
  {
    if (scTutorialCombate != null && scTutorialCombate.tutorialCombateActivo)
    {
      return false;
    }

    return Hotkeys.Held(HotkeyAction.BattlePreviewHostile);
  }

  private bool PuedeMostrarPreviewHoverHostil(Casilla origenPreview)
  {
    if (!ShiftPreviewHoverHostilPresionado())
    {
      return false;
    }

    if (origenPreview == null || unidadActiva == null || HabilidadActiva == null || !SeleccionandoObjetivo)
    {
      return false;
    }

    if (!HabilidadActiva.esHostil || unidadActiva.GetComponent<IAUnidad>() != null)
    {
      return false;
    }

    Casilla casillaUnidad = unidadActiva.CasillaPosicion;
    return casillaUnidad != null && origenPreview.lado == casillaUnidad.lado;
  }

  private bool PuedeMostrarPreviewHoverMeleeGenerico(Casilla origenPreview)
  {
    if (!ShiftPreviewHoverHostilPresionado())
    {
      return false;
    }

    if (origenPreview == null || unidadActiva == null)
    {
      return false;
    }

    if (HabilidadActiva != null && HabilidadActiva.esMelee)
    {
      return false;
    }

    if (unidadActiva.GetComponent<IAUnidad>() != null || unidadActiva.ObtenerAPActual() < 1)
    {
      return false;
    }

    if (origenPreview.MarcaMelee == null || !origenPreview.MarcaMelee.activeInHierarchy)
    {
      return false;
    }

    Casilla casillaUnidad = unidadActiva.CasillaPosicion;
    return casillaUnidad != null && origenPreview.lado == casillaUnidad.lado;
  }

  private void ActualizarUnidadesPosiblesPreviewHoverHostil(IEnumerable<Casilla> casillasRojas)
  {
    unidadesPosiblesPreviewHoverHostil.Clear();
    obstaculosPosiblesPreviewHoverHostil.Clear();
    if (casillasRojas == null)
    {
      return;
    }

    Unidad provocador = unidadActiva != null ? unidadActiva.ObtenerProvocadorVigente() : null;
    HashSet<Unidad> unidadesAgregadas = new HashSet<Unidad>();
    foreach (Casilla casilla in casillasRojas)
    {
      if (casilla == null || casilla.Presente == null)
      {
        continue;
      }

      Unidad unidadObjetivo = casilla.Presente.GetComponent<Unidad>();
      if (unidadObjetivo == null)
      {
        Obstaculo obstaculoObjetivo = casilla.Presente.GetComponent<Obstaculo>();
        if (obstaculoObjetivo != null && HabilidadActiva != null && HabilidadActiva.bAfectaObstaculos && provocador == null)
        {
          obstaculosPosiblesPreviewHoverHostil.Add(obstaculoObjetivo);
        }

        continue;
      }

      if (provocador != null && unidadObjetivo != provocador)
      {
        continue;
      }

      if (unidadesAgregadas.Add(unidadObjetivo))
      {
        unidadesPosiblesPreviewHoverHostil.Add(unidadObjetivo);
      }
    }
  }

  private void GuardarEstadoVisualPreviewHoverHostil()
  {
    estadosPreviewHoverHostil.Clear();
    if (lCasillasTotal == null)
    {
      return;
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla == null)
      {
        continue;
      }

      MeshRenderer meshRenderer = casilla.GetComponent<MeshRenderer>();
      EstadoVisualCasillaPreview estado = new EstadoVisualCasillaPreview
      {
        capaAzulActiva = ObtenerCapaCasillaActiva(casilla, 0),
        capaRojaActiva = ObtenerCapaCasillaActiva(casilla, 1),
        capaNegraActiva = ObtenerCapaCasillaActiva(casilla, 2),
        meshRendererActivo = meshRenderer == null || meshRenderer.enabled,
        marcaMeleeAtraviesaActiva = casilla.MarcaMeleeAtraviesa != null && casilla.MarcaMeleeAtraviesa.activeSelf
      };
      estadosPreviewHoverHostil[casilla] = estado;
    }
  }

  private void RestaurarEstadoVisualCasillaPreview(Casilla casilla, EstadoVisualCasillaPreview estado)
  {
    if (casilla == null)
    {
      return;
    }

    EstablecerCapaCasillaActiva(casilla, 0, estado.capaAzulActiva);
    EstablecerCapaCasillaActiva(casilla, 1, estado.capaRojaActiva);
    EstablecerCapaCasillaActiva(casilla, 2, estado.capaNegraActiva);

    MeshRenderer meshRenderer = casilla.GetComponent<MeshRenderer>();
    if (meshRenderer != null)
    {
      meshRenderer.enabled = estado.meshRendererActivo;
    }

    if (casilla.MarcaMeleeAtraviesa != null)
    {
      casilla.MarcaMeleeAtraviesa.SetActive(estado.marcaMeleeAtraviesaActiva);
    }
  }

  private void OcultarCapasHostilesParaPreview(Casilla casilla)
  {
    if (casilla == null)
    {
      return;
    }

    EstablecerCapaCasillaActiva(casilla, 1, false);
    EstablecerCapaCasillaActiva(casilla, 2, false);

    MeshRenderer meshRenderer = casilla.GetComponent<MeshRenderer>();
    if (meshRenderer != null)
    {
      meshRenderer.enabled = true;
    }

    if (casilla.MarcaMeleeAtraviesa != null)
    {
      casilla.MarcaMeleeAtraviesa.SetActive(false);
    }
  }

  private bool ObtenerCapaCasillaActiva(Casilla casilla, int indice)
  {
    if (casilla == null || casilla.transform.childCount <= indice)
    {
      return false;
    }

    return casilla.transform.GetChild(indice).gameObject.activeSelf;
  }

  private void EstablecerCapaCasillaActiva(Casilla casilla, int indice, bool activa)
  {
    if (casilla == null || casilla.transform.childCount <= indice)
    {
      return;
    }

    casilla.transform.GetChild(indice).gameObject.SetActive(activa);
  }

  private bool TryInferirPatronRangoHostil(out int alcanceBase, out int ancho)
  {
    alcanceBase = 0;
    ancho = 0;

    if (unidadActiva == null || unidadActiva.CasillaPosicion == null || HabilidadActiva == null)
    {
      return false;
    }

    HashSet<Casilla> casillasObjetivo = ObtenerCasillasRojasActuales();
    if (casillasObjetivo.Count == 0 && TryObtenerPatronDeclaradoHabilidadActiva(out alcanceBase, out ancho, true))
    {
      return true;
    }

    if (casillasObjetivo.Count == 0 && HabilidadActiva.lCasillasafectadas != null)
    {
      foreach (Casilla casilla in HabilidadActiva.lCasillasafectadas)
      {
        if (casilla != null)
        {
          casillasObjetivo.Add(casilla);
        }
      }
    }

    if (casillasObjetivo.Count == 0)
    {
      return false;
    }

    Casilla origenActual = unidadActiva.CasillaPosicion;
    for (int alcance = 0; alcance <= 12; alcance++)
    {
      for (int anchoCandidato = 0; anchoCandidato <= 5; anchoCandidato++)
      {
        HashSet<Casilla> casillasCandidatas = CalcularCasillasRangoHostilDesde(origenActual, alcance, anchoCandidato, HabilidadActiva.esMelee, out _);
        if (casillasCandidatas.SetEquals(casillasObjetivo))
        {
          alcanceBase = alcance;
          ancho = anchoCandidato;
          return true;
        }
      }
    }

    return TryObtenerPatronDeclaradoHabilidadActiva(out alcanceBase, out ancho, false);
  }

  private bool TryObtenerPatronDeclaradoHabilidadActiva(out int alcanceBase, out int ancho, bool permitirMeleeGenerico)
  {
    alcanceBase = 0;
    ancho = 0;

    if (HabilidadActiva == null)
    {
      return false;
    }

    if (TryObtenerCampoEnteroHabilidad(HabilidadActiva, "hAlcance", out int alcanceDeclarado)
      && TryObtenerCampoEnteroHabilidad(HabilidadActiva, "hAncho", out int anchoDeclarado)
      && alcanceDeclarado >= 0
      && anchoDeclarado >= 0)
    {
      alcanceBase = alcanceDeclarado;
      ancho = anchoDeclarado;
      return true;
    }

    if (permitirMeleeGenerico && HabilidadActiva.esMelee)
    {
      alcanceBase = 1;
      ancho = 1;
      return true;
    }

    return false;
  }

  private bool TryObtenerCampoEnteroHabilidad(Habilidad habilidad, string nombreCampo, out int valor)
  {
    valor = 0;
    if (habilidad == null || string.IsNullOrEmpty(nombreCampo))
    {
      return false;
    }

    Type tipo = habilidad.GetType();
    while (tipo != null && tipo != typeof(MonoBehaviour))
    {
      FieldInfo campo = tipo.GetField(nombreCampo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
      if (campo != null && campo.FieldType == typeof(int))
      {
        valor = (int)campo.GetValue(habilidad);
        return true;
      }

      tipo = tipo.BaseType;
    }

    return false;
  }

  private HashSet<Casilla> ObtenerCasillasRojasActuales()
  {
    HashSet<Casilla> casillasRojas = new HashSet<Casilla>();
    if (lCasillasTotal == null)
    {
      return casillasRojas;
    }

    foreach (Casilla casilla in lCasillasTotal)
    {
      if (casilla != null && ObtenerCapaCasillaActiva(casilla, 1))
      {
        casillasRojas.Add(casilla);
      }
    }

    return casillasRojas;
  }

  private HashSet<Casilla> CalcularCasillasRangoHostilDesde(Casilla origen, int alcanceBase, int ancho, bool esMelee, out HashSet<Casilla> casillasNegras, Unidad atacantePreview = null)
  {
    casillasNegras = new HashSet<Casilla>();
    HashSet<Casilla> casillasRojas = new HashSet<Casilla>();
    if (origen == null)
    {
      return casillasRojas;
    }

    int alcanceFinal = alcanceBase;
    if (esMelee)
    {
      Unidad atacante = atacantePreview != null ? atacantePreview : unidadActiva;
      if (origen.posX == 3)
      {
        alcanceFinal += CalcularAumentoRangoMeleePreviewSinPintar(origen, casillasNegras, atacante);
      }

      if (TieneObstaculoOUnidadAdelanteMeleePreview(origen) != 0)
      {
        alcanceFinal++;
      }
    }

    List<Casilla> casillasAfectadas = origen.ObtenerCasillasRango(Mathf.Max(0, alcanceFinal), Mathf.Max(0, ancho));
    foreach (Casilla casilla in casillasAfectadas)
    {
      if (casilla != null && !casillasNegras.Contains(casilla))
      {
        casillasRojas.Add(casilla);
      }
    }

    return casillasRojas;
  }

  private int CalcularAumentoRangoMeleePreviewSinPintar(Casilla origenPreview, HashSet<Casilla> casillasNegras, Unidad atacante)
  {
    LadoManager ladoOpuesto = origenPreview != null && origenPreview.ladoOpuesto != null
      ? origenPreview.ladoOpuesto.GetComponent<LadoManager>()
      : null;
    if (ladoOpuesto == null)
    {
      return 0;
    }

    int posYorigen = origenPreview.posY;
    List<Casilla> casillasAdyacentesyFrenteColumna1 = new List<Casilla>();
    List<Casilla> casillasAdyacentesyFrenteColumna2 = new List<Casilla>();

    foreach (Transform child in ladoOpuesto.transform)
    {
      Casilla casilla = child.GetComponent<Casilla>();
      if (casilla == null)
      {
        continue;
      }

      int distanciaY = Math.Abs(casilla.posY - posYorigen);
      if (distanciaY >= 2)
      {
        continue;
      }

      if (casilla.posX == 3)
      {
        casillasAdyacentesyFrenteColumna1.Add(casilla);
      }
      else if (casilla.posX == 2)
      {
        casillasAdyacentesyFrenteColumna2.Add(casilla);
      }
    }

    foreach (Casilla casilla in casillasAdyacentesyFrenteColumna1)
    {
      if (casilla.BloqueaAvanceMeleeDesdeFila(posYorigen, atacante))
      {
        return 0;
      }
    }

    foreach (Casilla casilla in casillasAdyacentesyFrenteColumna1)
    {
      casillasNegras.Add(casilla);
    }

    foreach (Casilla casilla in casillasAdyacentesyFrenteColumna2)
    {
      if (casilla.BloqueaAvanceMeleeDesdeFila(posYorigen, atacante))
      {
        return 1;
      }
    }

    foreach (Casilla casilla in casillasAdyacentesyFrenteColumna2)
    {
      casillasNegras.Add(casilla);
    }

    return 2;
  }

  private void MostrarFantasmaPreviewHoverHostil(Casilla origenPreview)
  {
    if (origenPreview == null || unidadActiva == null || unidadActiva.uImage == null || unidadActiva.uImage.sprite == null)
    {
      OcultarFantasmaPreviewHoverHostil();
      return;
    }

    AsegurarFantasmaPreviewHoverHostil();
    if (fantasmaPreviewHoverHostil == null || imagenFantasmaPreviewHoverHostil == null)
    {
      return;
    }

    Canvas canvasReferencia = unidadActiva.uImage.GetComponentInParent<Canvas>(true);
    RectTransform rectReferencia = unidadActiva.uImage.rectTransform;
    RectTransform rectFantasma = fantasmaPreviewHoverHostil.GetComponent<RectTransform>();
    if (rectReferencia != null && rectFantasma != null)
    {
      Vector2 size = rectReferencia.rect.size;
      if (size.x <= 0f || size.y <= 0f)
      {
        size = rectReferencia.sizeDelta;
      }

      rectFantasma.sizeDelta = new Vector2(size.x * 1.08f, size.y * 1.18f);
      rectFantasma.pivot = rectReferencia.pivot;
    }

    imagenFantasmaPreviewHoverHostil.sprite = unidadActiva.uImage.sprite;
    imagenFantasmaPreviewHoverHostil.color = new Color(0.55f, 0.9f, 1f, 0.92f);

    Vector3 offset = Vector3.zero;
    if (unidadActiva.CasillaPosicion != null)
    {
      offset = unidadActiva.transform.position - unidadActiva.CasillaPosicion.transform.position;
    }

    if (canvasReferencia != null)
    {
      offset += canvasReferencia.transform.up * 0.12f;
    }

    fantasmaPreviewHoverHostil.transform.position = origenPreview.transform.position + offset;
    if (canvasReferencia != null)
    {
      fantasmaPreviewHoverHostil.transform.rotation = canvasReferencia.transform.rotation;
      fantasmaPreviewHoverHostil.transform.localScale = canvasReferencia.transform.lossyScale;

      canvasFantasmaPreviewHoverHostil.worldCamera = canvasReferencia.worldCamera;
      canvasFantasmaPreviewHoverHostil.sortingLayerID = canvasReferencia.sortingLayerID;
    }

    canvasFantasmaPreviewHoverHostil.sortingOrder = RenderOrderHelper.CalcularOrdenPorY(origenPreview.posY) + 8;
    fantasmaPreviewHoverHostil.SetActive(true);
  }

  private void AsegurarFantasmaPreviewHoverHostil()
  {
    if (fantasmaPreviewHoverHostil != null)
    {
      return;
    }

    fantasmaPreviewHoverHostil = new GameObject("PreviewHostilFantasma", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
    fantasmaPreviewHoverHostil.transform.SetParent(transform, false);

    canvasFantasmaPreviewHoverHostil = fantasmaPreviewHoverHostil.GetComponent<Canvas>();
    canvasFantasmaPreviewHoverHostil.renderMode = RenderMode.WorldSpace;
    canvasFantasmaPreviewHoverHostil.overrideSorting = true;

    CanvasGroup canvasGroup = fantasmaPreviewHoverHostil.GetComponent<CanvasGroup>();
    canvasGroup.alpha = 0.6f;
    canvasGroup.interactable = false;
    canvasGroup.blocksRaycasts = false;

    GameObject imagenGO = new GameObject("Silueta", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    imagenGO.transform.SetParent(fantasmaPreviewHoverHostil.transform, false);
    imagenFantasmaPreviewHoverHostil = imagenGO.GetComponent<Image>();
    imagenFantasmaPreviewHoverHostil.raycastTarget = false;
    imagenFantasmaPreviewHoverHostil.preserveAspect = true;

    RectTransform rectImagen = imagenGO.GetComponent<RectTransform>();
    rectImagen.anchorMin = Vector2.zero;
    rectImagen.anchorMax = Vector2.one;
    rectImagen.offsetMin = Vector2.zero;
    rectImagen.offsetMax = Vector2.zero;
  }

  private void OcultarFantasmaPreviewHoverHostil()
  {
    if (fantasmaPreviewHoverHostil != null)
    {
      fantasmaPreviewHoverHostil.SetActive(false);
    }
  }

  private int TieneObstaculoOUnidadAdelanteMeleePreview(Casilla origenPreview)
  {
    if (origenPreview == null || origenPreview.posX != 2 || origenPreview.ladoGO == null)
    {
      return 0;
    }

    Casilla casillaRevisar = null;
    foreach (Transform child in origenPreview.ladoGO.transform)
    {
      Casilla casilla = child.GetComponent<Casilla>();
      if (casilla != null && casilla.posY == origenPreview.posY && casilla.posX == origenPreview.posX + 1)
      {
        casillaRevisar = casilla;
        break;
      }
    }

    if (casillaRevisar == null || casillaRevisar.Presente == null)
    {
      return 0;
    }

    if (casillaRevisar.Presente.GetComponent<Unidad>() != null)
    {
      return 1;
    }

    Obstaculo obstaculo = casillaRevisar.Presente.GetComponent<Obstaculo>();
    return obstaculo != null && obstaculo.bPermiteAtacarDetras ? 2 : 0;
  }

  bool EstaEnPosMelee(Casilla casilla, bool ignorarPresente = false)
  {
    if (casilla == null)
    { return false; }
    if (!ignorarPresente && casilla.Presente != null)
    {
      return false;
    }

    int x = casilla.posX;
    int y = casilla.posY;

    if (x == 3)
    {

      return true;
    }

    if (x == 2)
    {
      Casilla frente = ladoB.ObtenerCasillaPorIndex(x + 1, y);
      if (frente?.Presente != null)
      {
        Obstaculo obst = frente.Presente.GetComponent<Obstaculo>();
        Unidad unidadFrente = frente.Presente.GetComponent<Unidad>();
        if (unidadFrente == unidadActiva)
        {
          unidadFrente = null; // No cuenta si es la misma unidad
        }
        if ((obst != null && obst.bPermiteAtacarDetras) || (unidadFrente != null))
        {

          return true;
        }
      }
    }

    return false;

  }

 

}
