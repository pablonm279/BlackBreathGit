using System.Collections;
using System.Collections.Generic;
//using Unity.VisualScripting;
//using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum TipoCaminoCampania
{
  Normal,
  Dificil,
  AtajoSubterraneo,
  AtajoSuperficie
}

public enum EstadoVisualCamino
{
  Neutral,
  Disponible,
  Inactivo,
  Recorrido,
  Hint
}

[System.Serializable]
public class CaminoConexion
{
  [System.NonSerialized] public Nodo origen;
  [System.NonSerialized] public Nodo destino;
  [System.NonSerialized] public Transform linea;

  public TipoCaminoCampania tipo;
  public int costoMovimiento = 1;
  public bool rutaHaciaAldea;
  public bool recorridoPorCaravana;
  [System.NonSerialized] public EstadoVisualCamino estadoVisual = EstadoVisualCamino.Neutral;
  [System.NonSerialized] public bool hoverActivo;
  [System.NonSerialized] public float anchoVisualBase;
  [System.NonSerialized] internal CaminoRegional regional;
  [System.NonSerialized] internal float longitudSinSeparacion;
  [System.NonSerialized] public bool boundsCullingInicializados;
  [System.NonSerialized] public Vector2 boundsCullingMin;
  [System.NonSerialized] public Vector2 boundsCullingMax;
  [System.NonSerialized] public CaminoMesh caminoMeshCulling;
  [System.NonSerialized] public LineRenderer lineRendererCulling;
  [System.NonSerialized] public MeshRenderer meshRendererCulling;

  public bool EsAtajoSubterraneo => tipo == TipoCaminoCampania.AtajoSubterraneo;
  public bool EsAtajoSuperficie => tipo == TipoCaminoCampania.AtajoSuperficie;
  public bool EsAtajoSuperficieLateral => EsAtajoSuperficie && origen != null && destino != null
    && origen.posXNodo == destino.posXNodo;
}

public class Nodo : MonoBehaviour
{
  private ContenedorDeNodos scContenedorNodos2;

  // --- Datos del nodo ---
  public int tipoNodo;     //1-Batalla  2-Elie  3-Evento  4-Claro
  public int posXNodo;
  internal bool EsViajeCentral { get; set; }
  // Los destinos preexistentes conservan su tabla y sus límites de generación.
  int columnaOriginal = -1;
  internal int ColumnaOriginal
  {
    get => columnaOriginal < 0 ? posXNodo : columnaOriginal;
    set => columnaOriginal = value;
  }
  public int posYNodo;     // 1..5 (A..E)
  public bool nodoDespejado;
  public int cantidadConexiones = 0;
  [System.NonSerialized] public readonly List<Nodo> DestinosPosibles = new List<Nodo>();
  public bool revelado = false;
  public List<int> ObligatorioEnZona = new List<int>();
  public List<int> ProhibidoEnZona = new List<int>();

  [Header("Ambiente del nodo")]
  [SerializeField, Range(0.55f, 0.98f)] float momentoBandadaEscapeMisterio = 0.70f;
  [SerializeField, Range(0.35f, 0.70f)] float momentoAvisoEmboscadaBandada = 0.50f;
  [System.NonSerialized] bool bandadaEscapeActivada;

  public MapaManager scMapaManager;

  // --- Visual caminos ---
  [Header("Caminos")]
  public GameObject linePrefab;          // Debe traer LineRenderer
  public float lineWidth = 0.6f;         // Ancho de la cinta (CaminoMesh)
  public float lineHeightOffset = 0.02f; // Evitar z-fighting
  const float CaminoAnchoBaseMultiplicador = 0.8f;
  const float CaminoAnchoDificilMultiplicador = 0.62f;
  const float CaminoAAldeaAnchoMultiplicador = 1.65f;
  const float CaminoAtajoSuperficieAnchoMultiplicador = 0.62f;
  const float CaminoSubterraneoAnchoMultiplicador = 0.8f;
  const float CaminoAlturaMinimaSobreRelieve = 0.055f;
  const float CaminoYOffsetMallaMinimo = 0.025f;
  const float CaminoAnchoGlobalMultiplicador = 0.75f;
  const float ToleranciaCoincidenciaCaminoXZ = 0.18f;
  const float TramoContinuacionVisionVisible = 0.28f;
  const float MultiplicadorAnchoContinuacionVision = 0.507f;
  const string NombreLineaContinuacionVision = "LineaVisionCorta";
  const string NombreLineaRecortadaVision = "LineaVisionRecortada";
  const float PulsoNodoMovibleVelocidad = 2.2f;
  const float PulsoNodoMovibleEscalaMax = 1.16f;
  const float PulsoNodoMovibleEscalaMaxHover = 1.22f;
  const float PulsoNodoMovibleGlowColorBlend = 0.4f;
  const float OscurecimientoNodoInaccesible = 0.19f;
  const float BrilloNodoAccesible = 0.90f;
  const float DuracionSalidaVisualCaravana = 0.7f;
  const float DescensoVisualCaravana = 0.55f;
  // Atajo subterraneo: bocas de tunel, polvo, sacudida y vision reducida (ver CaminoSubterraneoFx.cs).
  const float IntensidadSacudidaBoca = 0.05f;        // amplitud de la sacudida respecto del tamano del carro
  const float MultiplicadorVisionSubterranea = 0.4f; // radio de vision mientras va bajo tierra
  const float DuracionFadeVisionNodo = 0.18f;
  const float DuracionFadeVisionCamino = 0.14f;
  const float RetrasoPasoXFadeVision = 0.028f;
  const float RetrasoPasoYFadeVision = 0.006f;
  const float RetrasoMaximoFadeVision = 0.11f;
  const string NombreLineaIntroCampania = "LineaIntroCampania";
  const string NombreLineaOutroCampania = "LineaOutroCampania";
  const int SegmentosLineaIntroCampania = 5;
  const int SegmentosLineaOutroCampania = 6;
  const int ResolucionLineaIntroCampania = 12;
  const int ResolucionLineaOutroCampania = 48;
  const float AlphaIntroCampaniaMinimo = 0.16f;
  const float AlphaIntroCampaniaMaximo = 0.82f;
  const float MultiplicadorLongitudOutroCampania = 1.18f;
  const float LongitudMinimaOutroCampania = 5.4f;
  const float LongitudMaximaOutroCampania = 8.35f;
  const float CurvaturaLateralOutroCampania = 0.34f;
  const float SinuosidadOutroCampania = 0.12f;
  const float VelocidadIntroCampania = 1.0f;
  const float SeparacionIntroCampania = 0.62f;
  const float LateralMaximoIntroCampania = 0.38f;
  const float RotacionIntroCampania = 5.5f;
  const float LookAheadIntroCampania = 0.45f;
  const float DeltaMaximoIntroCampania = 1f / 30f;
  const float OffsetConvoyIntroSobreRelieve = 0.03f;
  const string TooltipZonaExpuestaId = "campania_personaje_zonaExpuesta";
  const string TooltipAsentamientoId = "campania_asentamiento";
  internal const string TooltipAtajoSubterraneoId = "campania_atajo_sup";
  static readonly int ShaderColorId = Shader.PropertyToID("_Color");
  static readonly int ShaderBaseColorId = Shader.PropertyToID("_BaseColor");
  static readonly int ShaderEmissionColorId = Shader.PropertyToID("_EmissionColor");
  static Shader shaderCaminoVision;
  // Materiales
  public Material MaterialCaminoOriginal;
  public Material MaterialCaminoMarcado;
  public Material MaterialCaminoUsado;
  public Material MaterialAtajo;
  public Material MaterialCaminoHint;
  public Material caminoLento;
  public Material caminoAAldea;
  private Material materialAtajoSubterraneoVisual;
  private Material materialCaminoHintVisual;
  private Material materialCaminoHintPasoVientoHeladoVisual;
  private bool usarMaterialCaminoHintZona;
  private MaterialesCaminosZona materialesCaminosZonaActual;
  public Material materialAtajoSuperficieVisual;

  struct MaterialesCaminosOriginales
  {
    public Material original, marcado, usado, atajo, hint, lento, aldea, atajoSuperficie;
  }
  MaterialesCaminosOriginales materialesCaminosOriginales;
  bool materialesCaminosOriginalesCapturados;

  // Lógica movimiento
  public float velocidadMovimiento = 4f;

  // Internos
  public bool yatiroConexiones = false;
  Nodo vieneDeNodo;
  bool esMisterioso = false; // Nodo no revelado visualmente
  bool misteriosoPorFueraDeVision = false; // true solo si esMisterioso vino de AsegurarMisteriosoAdyacenteFueraDeVision (no de una exploracion fallida)
  bool preparandoTipoParaPresagios = false;
  bool reveladoPorZonaCartografiada = false;
  bool descubiertoPorMecanicaEspecial = false;
  bool misterioForzadoTutorial = false;
  bool revelandoPorExpedicionTutorial = false;
  bool reveladoPorExpedicionTutorial = false;
  public bool nodoIncendiado = false;
  internal int ServicioAsentamientoQuemado { get; private set; }
  internal void MarcarServicioAsentamientoQuemado(int servicio)
  {
    if (EsSettlement() && !UsaConfiguracionTutorial() && ServicioAsentamientoQuemado == 0
        && (servicio == 1 || servicio == 2 || servicio == 4))
      ServicioAsentamientoQuemado = servicio;
  }
  public bool nodoRitual = false;
  public bool marcaRitualKaleTav;
  public int tipoNodoOriginalRitual = 0;
  int numVisualActual = -1;
  const int CodigoSettlement = 4;
  public const int CodigoMarcadorSalidaSubterranea = 13;
  public const int CodigoMarcadorEntradaSubterranea = 17;
  const int IndiceVisualSettlement = 4;
  const float MultiplicadorEscalaSettlement = 1.18f;
  bool escalaSettlementInicializada = false;
  Vector3 escalaSettlementOriginal = Vector3.one;
  bool atajoSubterraneoPendiente = false;
  private static GameObject undergroundTravelMarker;
  bool pulsoMovimientoActivo;
  Transform visualPulsoMovimientoActual;
  Vector3 escalaBaseVisualPulsoMovimiento = Vector3.one;
  readonly List<Renderer> renderersPulsoMovimientoActuales = new List<Renderer>();
  static readonly HashSet<Nodo> nodosConPulsoMovimientoActivos = new HashSet<Nodo>();
  readonly List<CaminoConexion> conexionesSalientes = new List<CaminoConexion>();
  readonly Dictionary<string, Material> variantesMaterialCamino = new Dictionary<string, Material>();
  readonly Dictionary<string, Material> variantesMaterialVisionCamino = new Dictionary<string, Material>();
  CaminoConexion conexionHoverActiva;
  Transform lineaHoverTemporalActiva;
  bool lineaHoverTemporalEstabaActiva;
  bool lineaHoverTemporalMeshEstabaVisible;
  CaminoConexion conexionLlegada;
  readonly Dictionary<Nodo, Transform> lineasContinuacionVisionPorDestino = new Dictionary<Nodo, Transform>();
  readonly Dictionary<Nodo, List<Transform>> lineasRecortadasVisionPorDestino = new Dictionary<Nodo, List<Transform>>();
  readonly HashSet<Transform> lineasReveladas = new HashSet<Transform>();
  readonly HashSet<Transform> lineasPendientesVision = new HashSet<Transform>();
  readonly HashSet<Transform> lineasConFadeVisionAplicado = new HashSet<Transform>();
  readonly HashSet<Nodo> continuacionesVisionConfiguradas = new HashSet<Nodo>();
  readonly Dictionary<Transform, Coroutine> rutinasFadeVisionLineas = new Dictionary<Transform, Coroutine>();
  readonly Dictionary<Transform, List<FadeRendererState>> estadosFadeVisionLineas = new Dictionary<Transform, List<FadeRendererState>>();
  readonly Dictionary<Transform, List<FadeCaminoMeshState>> estadosFadeVisionMeshesLineas = new Dictionary<Transform, List<FadeCaminoMeshState>>();
  List<FadeRendererState> estadosFadeVisionNodo;
  List<FadeTransformState> estadosFadeVisionTransformNodo;
  List<FadeTransformState> graficosSalidaCaravana;
  float tiempoSalidaCaravana;
  bool caravanaSaliendoDelNodo;
  MaterialPropertyBlock bloqueFadeVision;
  MaterialPropertyBlock bloquePulsoMovimiento;
  MaterialPropertyBlock bloqueNodoInaccesible;
  bool estadoVisualInaccesible;
  bool cursorSobreNodo;
  bool visibleForzadaPorReveladoEspecial;
  bool visiblePorVision = true;
  EstadoVisibilidadNodoCampania estadoVisibilidadCampania = EstadoVisibilidadNodoCampania.EnVision;
  string faccionScoutReveladaId = "";
  string faccionScoutReveladaNombre = "";
  Coroutine rutinaFadeVisionNodo;
  bool nodoConFadeVisionAplicado;

  class FadeRendererState
  {
    public Renderer renderer;
    public bool usaColor;
    public Color colorOriginal;
    public bool usaBaseColor;
    public Color baseColorOriginal;
  }

  class FadeTransformState
  {
    public Transform transform;
    public Vector3 escalaOriginal;
    public Vector3 posicionLocalOriginal;
  }

  class FadeCaminoMeshState
  {
    public CaminoMesh caminoMesh;
    public float anchoOriginal;
  }

  bool EsSettlement()
  {
    return tipoNodo == CodigoSettlement;
  }

  bool PuedeTenerIncendioPersistente()
  {
    return !EsSettlement() && !UsaConfiguracionTutorial();
  }

  bool PuedeTenerRitualPersistente()
  {
    return !EsSettlement();
  }

  bool UsaConfiguracionTutorial()
  {
    return CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial();
  }

  void LimpiarEstadosPersistentesNoValidos()
  {
    bool tutorialActivo = UsaConfiguracionTutorial();
    if (tutorialActivo || !EsSettlement()) ServicioAsentamientoQuemado = 0;

    if (!PuedeTenerIncendioPersistente())
    {
      nodoIncendiado = false;
    }

    if (tutorialActivo || !PuedeTenerRitualPersistente())
    {
      nodoRitual = false;
    }
    if (tutorialActivo) marcaRitualKaleTav = false;
  }

  public void LimpiarEstadosEspecialesTutorial()
  {
    esMisterioso = false;
    misterioForzadoTutorial = false;
    revelandoPorExpedicionTutorial = false;
    reveladoPorExpedicionTutorial = false;
    atajoSubterraneoPendiente = false;
    nodoIncendiado = false;
    ServicioAsentamientoQuemado = 0;
    if (numVisualActual == 12 || numVisualActual == 13)
    {
      numVisualActual = tipoNodo;
    }

    SincronizarVFXPersistentes();
  }

  private class UndergroundAudioFxState
  {
    public AudioReverbFilter reverb;
    public AudioLowPassFilter lowPass;
    public AudioEchoFilter echo;

    public bool createdReverb;
    public bool createdLowPass;
    public bool createdEcho;

    public bool reverbWasEnabled;
    public bool lowPassWasEnabled;
    public bool echoWasEnabled;

    public AudioReverbPreset reverbPresetBefore;
    public float lowPassCutoffBefore;
    public float lowPassResonanceBefore;
    public float echoWetBefore;
    public float echoDryBefore;
    public float echoDelayBefore;
    public float echoDecayBefore;
  }

  void Awake()
  {
    CapturarMaterialesCaminosOriginales();
    bloqueFadeVision = new MaterialPropertyBlock();
    bloquePulsoMovimiento = new MaterialPropertyBlock();
    bloqueNodoInaccesible = new MaterialPropertyBlock();
  }

  void CapturarMaterialesCaminosOriginales()
  {
    if (materialesCaminosOriginalesCapturados) return;
    materialesCaminosOriginales = new MaterialesCaminosOriginales
    {
      original = MaterialCaminoOriginal,
      marcado = MaterialCaminoMarcado,
      usado = MaterialCaminoUsado,
      atajo = MaterialAtajo,
      hint = MaterialCaminoHint,
      lento = caminoLento,
      aldea = caminoAAldea,
      atajoSuperficie = materialAtajoSuperficieVisual
    };
    materialesCaminosOriginalesCapturados = true;
  }

  public void AplicarMaterialesZona(MaterialesCaminosZona materiales)
  {
    CapturarMaterialesCaminosOriginales();
    materialesCaminosZonaActual = materiales;
    Material atajoAnterior = MaterialAtajo;
    Material hintAnterior = MaterialCaminoHint;
    Material originalAnterior = MaterialCaminoOriginal;

    MaterialCaminoOriginal = materiales != null && materiales.caminoOriginal != null ? materiales.caminoOriginal : materialesCaminosOriginales.original;
    MaterialCaminoMarcado = materiales != null && materiales.caminoMarcado != null ? materiales.caminoMarcado : materialesCaminosOriginales.marcado;
    MaterialCaminoUsado = materiales != null && materiales.caminoUsado != null ? materiales.caminoUsado : materialesCaminosOriginales.usado;
    MaterialAtajo = materiales != null && materiales.atajoSubterraneo != null ? materiales.atajoSubterraneo : materialesCaminosOriginales.atajo;
    MaterialCaminoHint = materiales != null && materiales.caminoHint != null ? materiales.caminoHint : materialesCaminosOriginales.hint;
    usarMaterialCaminoHintZona = materiales != null && materiales.caminoHint != null;
    caminoLento = materiales != null && materiales.caminoLento != null ? materiales.caminoLento : materialesCaminosOriginales.lento;
    caminoAAldea = materiales != null && materiales.caminoAAldea != null ? materiales.caminoAAldea : materialesCaminosOriginales.aldea;
    materialAtajoSuperficieVisual = materiales != null && materiales.atajoSuperficie != null ? materiales.atajoSuperficie : materialesCaminosOriginales.atajoSuperficie;

    if (atajoAnterior != MaterialAtajo && materialAtajoSubterraneoVisual != null)
    {
      Destroy(materialAtajoSubterraneoVisual);
      materialAtajoSubterraneoVisual = null;
    }
    if (hintAnterior != MaterialCaminoHint || originalAnterior != MaterialCaminoOriginal)
    {
      if (materialCaminoHintVisual != null) Destroy(materialCaminoHintVisual);
      if (materialCaminoHintPasoVientoHeladoVisual != null) Destroy(materialCaminoHintPasoVientoHeladoVisual);
      materialCaminoHintVisual = null;
      materialCaminoHintPasoVientoHeladoVisual = null;
    }
    if (CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null
        && CampaignManager.Instance.scAtributosZona.ID == 1)
    {
      var mallasOcultas = new List<MeshRenderer>();
      foreach (var camino in GetComponentsInChildren<CaminoMesh>(true))
      {
        var renderer = camino.GetMeshRenderer();
        if (renderer != null && !renderer.enabled) mallasOcultas.Add(renderer);
      }
      foreach (var conexion in conexionesSalientes)
        if (conexion != null) AplicarEstadoVisualCamino(conexion, conexion.estadoVisual);
      SincronizarMaterialCaminosRecortados();
      foreach (var renderer in mallasOcultas) if (renderer != null) renderer.enabled = false;
    }
  }

  void Start()
  {
    scContenedorNodos2 = CampaignManager.Instance.scMapaManager.scContenedordeNodos;
    PrepararMaterialAtajoSubterraneo();

    EsconderSiNedukazal();
  }

  void Update()
  {
    ActualizarPulsoMovimientoNodo();
    ActualizarSalidaVisualCaravana();
  }

  public void LlegoCaravana()
  {
    CampaignManager.Instance.MoviendoCaravana = false;
    if (conexionLlegada != null)
    {
      conexionLlegada.recorridoPorCaravana = true;
    }
    scMapaManager.nodoActual = this;
    caravanaSaliendoDelNodo = false;
    RestablecerTransformsSalidaCaravana();
    if (numVisualActual == CodigoMarcadorSalidaSubterranea && tipoNodo > 0)
      AplicarVisualGuardado(tipoNodo, false);
    if (scMapaManager != null)
    {
      scMapaManager.NotificarFinViajeCaravana();
    }
    DeterminarConexiones();

    // Apagar animaciones con un retraso aleatorio hasta 0.25s por cada follower
    if (scMapaManager != null)
    {
      IEnumerator SetWalkingFalseAfterRandomDelay(GameObject follower)
      {
      if (follower == null) yield break;
      float delay = UnityEngine.Random.Range(0f, 0.25f);
      yield return new WaitForSeconds(delay);
      if (follower.transform.childCount > 0)
      {
        var animator = follower.transform.GetChild(0).GetComponent<Animator>();
        if (animator != null) animator.SetBool("IsWalking", false);
      }
      }

      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower1));
      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower2));
      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower3));
      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower4));
      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower5));
      StartCoroutine(SetWalkingFalseAfterRandomDelay(scMapaManager.goCaravanafollower6));
    }

    string hayExploracionExplorador = "";
    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
      if (pers.PuedeRealizarActividades() && pers.ActividadSeleccionada == 9) hayExploracionExplorador = pers.sNombre;
    }

    int chanceExploracion = CampaignManager.Instance.ObtenerChanceExploracionViaje(duranteViaje: true);
    int alcanceExploracion = Mathf.Max(1, CampaignManager.Instance.ObtenerDistanciaVisionEfectiva());
    TiradaExploracion(chanceExploracion, true, hayExploracionExplorador, string.IsNullOrEmpty(hayExploracionExplorador), alcanceExploracion, pasiva: true);

    int esperanzaSuma = 0;

    int excesoCargaAlLlegar = CampaignManager.Instance.ObtenerExcesoCargaActual();
    int perdidaEsperanzaCarga = CampaignManager.PenalizacionEsperanzaPorSobrecarga(excesoCargaAlLlegar);
    if (perdidaEsperanzaCarga > 0)
    {
      esperanzaSuma -= perdidaEsperanzaCarga;
      CampaignManager.Instance.EscribirLog(BitacoraTextos.T(
        $"-La caravana llegó con {excesoCargaAlLlegar} puntos de sobrecarga. -{perdidaEsperanzaCarga} Esperanza.",
        $"-The caravan arrived {excesoCargaAlLlegar} points overloaded. -{perdidaEsperanzaCarga} Hope.",
        $"-A caravana chegou com {excesoCargaAlLlegar} pontos de excesso de carga. -{perdidaEsperanzaCarga} Esperança.",
        $"-商队抵达时超重 {excesoCargaAlLlegar} 点。希望 -{perdidaEsperanzaCarga}。"));
    }

    int chancesAtajo = 15;
    chancesAtajo += 5 * CampaignManager.Instance.CuantosPersonajesHacenTalActividad(9);
    chancesAtajo = CampaignManager.Instance.AjustarChanceAtajoSubterraneoPresagios(chancesAtajo);
    if (CampaignManager.Instance.scAtributosZona.ID == 3) { chancesAtajo = 0; } // En Nedukazal no hay atajos
    if (CampaignManager.Instance.DebeUsarConfiguracionTutorial()) { chancesAtajo = 0; } // En Tutorial no hay atajos
    
    Nodo nodoAtajoSubterraneoEncontrado = null;
    if (UnityEngine.Random.Range(0, 100) < chancesAtajo && ColumnaOriginal < 9)
    {
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Se ha encontrado un atajo subterráneo."));
      nodoAtajoSubterraneoEncontrado = EncontrarAtajo(2, 0);
    }

    CampaignManager.Instance.CambiarEsperanzaActual(esperanzaSuma);
    CampaignManager.Instance.LlegarANodo(ObtenerTipoNodoAlLlegar(), posXNodo, this);
    TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignNodeArrived, gameObject)
      .Add("nodeId", ObtenerTutorialTargetId())
      .Add("type", tipoNodo)
      .Add("x", posXNodo)
      .Add("y", posYNodo));

    CampaignManager.Instance?.scTutorialManager?.RevelarEmboscadaMov3AlLlegar(this);
    scMapaManager.RefrescarVisibilidadExploracion();
    CampaignManager.Instance?.MarcarNodoCampaniaTemporal(nodoAtajoSubterraneoEncontrado, TipoHighlightNodoCampania.AtajoSubterraneo);
    if (tipoNodo != CodigoSettlement) CampaignManager.Instance?.AutoguardarViaje("viaje-llegada"); // el asentamiento ya guarda al abrirse
  }

  public Nodo EncontrarAtajo(int X, int Y)
  {
    if (UsaConfiguracionTutorial())
    {
      return null;
    }

    if (CampaignManager.Instance != null
      && CampaignManager.Instance.TienePresagioActivo(PresagioCatalog.Derrumbado))
    {
      return null;
    }

    if (scContenedorNodos2 == null)
      scContenedorNodos2 = CampaignManager.Instance.scMapaManager.scContenedordeNodos;
    int zonaId = -1;
    if (CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null)
      zonaId = CampaignManager.Instance.scAtributosZona.ID;

    int nextX = posXNodo + X;
    List<Nodo> posiblesAtajos = new List<Nodo>();

    for (int dy = -Y; dy <= Y; dy++)
    {
      int y = posYNodo + dy;
      if (y < 1 || y > 5) continue;

      Nodo c = scContenedorNodos2.ObtenerNodoSegunXY(nextX, y);
      if (c == null) continue;
      if (c.tipoNodo == CodigoSettlement) continue;
      if (!EstaPermitidoEnZona(c, zonaId)) continue;
      if (DestinosPosibles.Contains(c)) continue;

      bool hayRutaIntermedia = false;
      foreach (var b in DestinosPosibles)
      {
        if (b == null) continue;
        if (b.posXNodo != posXNodo + 1) continue;
        if (b.DestinosPosibles != null && b.DestinosPosibles.Contains(c))
        {
          hayRutaIntermedia = true;
          break;
        }
      }

      if (!hayRutaIntermedia) posiblesAtajos.Add(c);
    }

    if (posiblesAtajos.Count == 0)
    {
      if (Y < 2)
      {
        return EncontrarAtajo(X, Y + 1);
      }

      for (int dy = -2; dy <= 2; dy++)
      {
        int y = posYNodo + dy;
        if (y < 1 || y > 5) continue;

        Nodo c = scContenedorNodos2.ObtenerNodoSegunXY(nextX, y);
        if (c != null && c.tipoNodo != CodigoSettlement && !DestinosPosibles.Contains(c) && EstaPermitidoEnZona(c, zonaId))
          posiblesAtajos.Add(c);
      }
    }

    if (posiblesAtajos.Count > 0)
    {
      Nodo elegido = posiblesAtajos[UnityEngine.Random.Range(0, posiblesAtajos.Count)];
      ConectarConNodo(elegido, true, false);
      elegido.PrepararSalidaSubterraneaSinRevelarNodo();
      if (scMapaManager != null)
      {
        scMapaManager.RefrescarVisibilidadExploracion();
      }
      ContextualTips.Request(TooltipAtajoSubterraneoId, transform, () => this && scMapaManager
        && scMapaManager.nodoActual == this && !DebeOcultarGraficosPorSalidaCaravana()
        && elegido && elegido.ObtenerCodigoMarcadorCampania() == CodigoMarcadorSalidaSubterranea);
      return elegido;
    }

    return null;
  }

  public bool IntentarEncontrarAtajoSuperficie()
  {
    if (CampaignManager.Instance == null ||
        CampaignManager.Instance.scMapaManager == null ||
        CampaignManager.Instance.DebeUsarConfiguracionTutorial())
    {
      return false;
    }

    if (CampaignManager.Instance.TienePresagioActivo(PresagioCatalog.CaminosBorrados))
    {
      return false;
    }

    if (CampaignManager.Instance.scAtributosZona != null && CampaignManager.Instance.scAtributosZona.ID == 3)
    {
      return false;
    }

    if (ColumnaOriginal >= 10)
    {
      return false;
    }

    if (scContenedorNodos2 == null)
      scContenedorNodos2 = CampaignManager.Instance.scMapaManager.scContenedordeNodos;

    if (scContenedorNodos2 == null)
    {
      return false;
    }

    int zonaId = CampaignManager.Instance.scAtributosZona != null
      ? CampaignManager.Instance.scAtributosZona.ID
      : -1;

    List<Nodo> posiblesAtajos = new List<Nodo>(4);
    int primero = UnityEngine.Random.value < 0.5f ? -1 : 1;

    for (int i = 0; i < 2; i++)
    {
      int dy = i == 0 ? primero : -primero;
      int y = posYNodo + dy;
      if (y < 1 || y > 5) continue;

      AgregarCandidatoAtajoSuperficie(posXNodo + 1, y, zonaId, posiblesAtajos);
      if (posXNodo > 0) AgregarCandidatoAtajoSuperficie(posXNodo, y, zonaId, posiblesAtajos);
    }

    if (posiblesAtajos.Count == 0)
    {
      return false;
    }

    Nodo elegido = posiblesAtajos[UnityEngine.Random.Range(0, posiblesAtajos.Count)];
    ConectarConNodo(elegido, false, elegido.posXNodo > posXNodo, false, true);
    if (!DestinosPosibles.Contains(elegido))
    {
      return false;
    }

    elegido.RevelarComoMisterioso();
    elegido.MarcarDescubiertoPorMecanicaEspecial();

    if (scMapaManager != null)
    {
      scMapaManager.RefrescarVisibilidadExploracion();
    }

    elegido.ActivarVfxDescubrimiento();
    CampaignManager.Instance?.MarcarNodoCampaniaTemporal(elegido, TipoHighlightNodoCampania.AtajoSuperficie);
    return true;
  }

  void AgregarCandidatoAtajoSuperficie(int x, int y, int zonaId, List<Nodo> candidatos)
  {
    Nodo destino = scContenedorNodos2.ObtenerNodoSegunXY(x, y);
    if (destino == null || !destino.gameObject.activeInHierarchy || destino.nodoDespejado
        || destino.DebeOcultarGraficosPorSalidaCaravana() || !EstaPermitidoEnZona(destino, zonaId)
        || DestinosPosibles.Contains(destino)) return;

    if (x == posXNodo)
    {
      // El cruce lateral cambia a un ramal existente; nunca crea un callejon ni una vuelta.
      bool tieneSalidaAdelante = destino.DestinosPosibles.Exists(salida => salida != null
        && salida.gameObject.activeInHierarchy && salida.posXNodo > x
        && EstaPermitidoEnZona(salida, zonaId));
      if (!tieneSalidaAdelante || CierraCicloAtajoSuperficie(destino)) return;
    }

    candidatos.Add(destino);
  }

  bool CierraCicloAtajoSuperficie(Nodo destino)
  {
    var pendientes = new Stack<Nodo>();
    var vistos = new HashSet<Nodo>();
    pendientes.Push(destino);
    while (pendientes.Count > 0)
    {
      Nodo nodo = pendientes.Pop();
      if (nodo == this) return true;
      if (!vistos.Add(nodo)) continue;
      foreach (Nodo siguiente in nodo.DestinosPosibles)
      {
        if (siguiente != null) pendientes.Push(siguiente);
      }
    }
    return false;
  }

  #region LOGICA CAMINOS
  public IReadOnlyList<CaminoConexion> ConexionesSalientes => conexionesSalientes;
  internal int RevisionCaminos { get; private set; }

  public CaminoConexion ObtenerConexionHacia(Nodo destino)
  {
    return destino == null ? null : conexionesSalientes.Find(conexion => conexion != null && conexion.destino == destino);
  }

  public bool TieneConexionHacia(Nodo destino)
  {
    return ObtenerConexionHacia(destino) != null;
  }

  public void LimpiarConexiones()
  {
    conexionHoverActiva = null;
    conexionLlegada = null;
    foreach (var camino in conexionesSalientes)
      if (camino?.destino != null) camino.destino.RevisionCaminos++;
    RevisionCaminos++;
    conexionesSalientes.Clear();
    DestinosPosibles.Clear();
  }

  public void DeterminarConexiones()
  {
    int xadelante = posXNodo + 1;
    scContenedorNodos2 = CampaignManager.Instance.scMapaManager.scContenedordeNodos;
    int zonaId = -1;
    if (CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null)
      zonaId = CampaignManager.Instance.scAtributosZona.ID;

    if (yatiroConexiones) return;
    yatiroConexiones = true;

    if ((posXNodo == 0) && (posYNodo == 0)) // Nodo origen
    {
      IntentarConectar(1, 1, zonaId);
      IntentarConectar(1, 3, zonaId);
      IntentarConectar(1, 5, zonaId);
      AsegurarBifurcacionMinimaOrigen(zonaId);

      RevelarNodosFuturosIniciales(3);

      if (CampaignManager.Instance != null)
      {
        int chanceExploracionInicial = CampaignManager.Instance.ObtenerChanceExploracionViaje();
        TiradaExploracion(chanceExploracionInicial, true, "", true, 1, pasiva: true);
      }
    }
    else if (posXNodo == 1)
    {
      if (posYNodo == 1)
        IntentarConectar(xadelante, 2, zonaId);
      else
        IntentarConectar(xadelante, posYNodo - 1, zonaId);

      IntentarConectar(xadelante, posYNodo, zonaId);
    }
    else if (posYNodo == 1 && ColumnaOriginal < 10)
    {
      int random1 = UnityEngine.Random.Range(1, 11);
      if (random1 <= 2) IntentarConectar(xadelante, 1, zonaId);
      else if (random1 <= 4) IntentarConectar(xadelante, 2, zonaId);
      else { IntentarConectar(xadelante, 1, zonaId); IntentarConectar(xadelante, 2, zonaId); }
    }
    else if (posYNodo == 2 && ColumnaOriginal < 10)
    {
      int random2 = UnityEngine.Random.Range(1, 6);
      if (random2 == 1) IntentarConectar(xadelante, 1, zonaId);
      else if (random2 == 2) { IntentarConectar(xadelante, 2, zonaId); IntentarConectar(xadelante, 3, zonaId); }
      else if (random2 == 3) IntentarConectar(xadelante, 2, zonaId);
      else if (random2 == 4) { IntentarConectar(xadelante, 2, zonaId); IntentarConectar(xadelante, 3, zonaId); }
      else if (random2 == 5) IntentarConectar(xadelante, 3, zonaId);
    }
    else if (posYNodo == 3 && ColumnaOriginal < 10)
    {
      int random3 = UnityEngine.Random.Range(1, 6);
      if (random3 == 1) IntentarConectar(xadelante, 2, zonaId);
      else if (random3 == 2) IntentarConectar(xadelante, 3, zonaId);
      else if (random3 == 3) { IntentarConectar(xadelante, 2, zonaId); IntentarConectar(xadelante, 4, zonaId); }
      else if (random3 == 4) { IntentarConectar(xadelante, 3, zonaId); IntentarConectar(xadelante, 4, zonaId); }
      else if (random3 == 5) { IntentarConectar(xadelante, 3, zonaId); IntentarConectar(xadelante, 2, zonaId); IntentarConectar(xadelante, 4, zonaId); }
    }
    else if (posYNodo == 4 && ColumnaOriginal < 10)
    {
      int random4 = UnityEngine.Random.Range(1, 6);
      if (random4 == 1) IntentarConectar(xadelante, 4, zonaId);
      else if (random4 == 2) { IntentarConectar(xadelante, 4, zonaId); IntentarConectar(xadelante, 5, zonaId); }
      else if (random4 == 3) IntentarConectar(xadelante, 3, zonaId);
      else if (random4 == 4) IntentarConectar(xadelante, 4, zonaId);
      else if (random4 == 5) { IntentarConectar(xadelante, 4, zonaId); IntentarConectar(xadelante, 3, zonaId); }
    }
    else if (posYNodo == 5 && ColumnaOriginal < 10)
    {
      int random5 = UnityEngine.Random.Range(1, 5);
      if (random5 == 1) IntentarConectar(xadelante, 5, zonaId);
      else if (random5 == 2) { IntentarConectar(xadelante, 5, zonaId); IntentarConectar(xadelante, 4, zonaId); }
      else if (random5 == 3) IntentarConectar(xadelante, 4, zonaId);
      else if (random5 == 4) { IntentarConectar(xadelante, 4, zonaId); IntentarConectar(xadelante, 5, zonaId); }
    }
    else if (ColumnaOriginal == 10)
    {
      IntentarConectar(xadelante, 10, zonaId);
    }

    float chanceRamaCentral = 0.5f;
    if (CampaignManager.Instance != null)
    {
      float multiplicadorBifurcaciones = CampaignManager.Instance.ObtenerMultiplicadorBifurcacionesPresagios();
      if (multiplicadorBifurcaciones > 1f)
      {
        chanceRamaCentral = Mathf.Clamp01(chanceRamaCentral * multiplicadorBifurcaciones);
      }
    }

    if (DestinosPosibles.Count == 1 &&
        ColumnaOriginal < 10 &&
        posYNodo >= 3 && posYNodo <= 5 &&
        UnityEngine.Random.value < chanceRamaCentral)
    {
      IntentarAgregarRamaCentral(xadelante, zonaId);
    }

    if (DestinosPosibles.Count == 0 && ColumnaOriginal < 10)
      ConectarFallbackSiguienteColumna(xadelante, zonaId);
  }

  void AsegurarBifurcacionMinimaOrigen(int zonaId)
  {
    if (posXNodo != 0 || posYNodo != 0 || DestinosPosibles.Count >= 2)
    {
      return;
    }

    for (int y = 1; y <= 5 && DestinosPosibles.Count < 2; y++)
    {
      IntentarConectar(1, y, zonaId);
    }
  }

  void IntentarAgregarRamaCentral(int nextX, int zonaId)
  {
    List<int> filasCandidatas = new List<int>(3);
    int filaMinima = Mathf.Max(1, posYNodo - 1);
    int filaMaxima = Mathf.Min(5, posYNodo + 1);

    for (int y = filaMinima; y <= filaMaxima; y++)
    {
      Nodo candidato = ObtenerNodoPermitido(nextX, y, zonaId);
      if (candidato != null && !DestinosPosibles.Contains(candidato))
      {
        filasCandidatas.Add(y);
      }
    }

    while (filasCandidatas.Count > 0)
    {
      int indice = UnityEngine.Random.Range(0, filasCandidatas.Count);
      int y = filasCandidatas[indice];
      filasCandidatas.RemoveAt(indice);

      if (IntentarConectar(nextX, y, zonaId))
      {
        return;
      }
    }
  }

  public void ConectarConNodo(
    Nodo nodoB,
    bool esPorAbajo = false,
    bool propagar = true,
    bool ignorarRestricciones = false,
    bool esAtajoSuperficie = false,
    TipoCaminoCampania? tipoForzado = null,
    int costoMovimientoForzado = 0,
    bool rutaHaciaAldea = false)
  {
    if (nodoB == null) return;
    if (UsaConfiguracionTutorial() && (esPorAbajo || esAtajoSuperficie))
    {
      return;
    }

    int zonaId = -1;
    if (CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null)
      zonaId = CampaignManager.Instance.scAtributosZona.ID;
    if (!ignorarRestricciones && !EstaPermitidoEnZona(nodoB, zonaId)) return;
    if (DestinosPosibles.Contains(nodoB)) return;

    AsegurarMapaManagerRuntime();
    Nodo nodoA = this;
    int chanceCaminoSinuoso = 20;
    if (CampaignManager.Instance != null)
    {
      chanceCaminoSinuoso = CampaignManager.Instance.AjustarChanceCaminoSinuosoPresagios(chanceCaminoSinuoso);
    }

    TipoCaminoCampania tipoCamino = tipoForzado ?? (
      esPorAbajo
        ? TipoCaminoCampania.AtajoSubterraneo
        : esAtajoSuperficie
          ? TipoCaminoCampania.AtajoSuperficie
          : nodoB.posXNodo > 1 && UnityEngine.Random.Range(0, 100) < chanceCaminoSinuoso
            ? TipoCaminoCampania.Dificil
            : TipoCaminoCampania.Normal);
    bool esRutaRegularHaciaAldea = rutaHaciaAldea
      && tipoCamino != TipoCaminoCampania.AtajoSubterraneo
      && tipoCamino != TipoCaminoCampania.AtajoSuperficie;
    if (esRutaRegularHaciaAldea)
    {
      tipoCamino = TipoCaminoCampania.Normal;
    }

    int costoMovimientoCamino = esRutaRegularHaciaAldea
      ? 1
      : costoMovimientoForzado > 0
      ? costoMovimientoForzado
      : tipoCamino == TipoCaminoCampania.Normal || tipoCamino == TipoCaminoCampania.AtajoSuperficie ? 1 : 2;
    bool esCaminoDificil = tipoCamino == TipoCaminoCampania.Dificil;
    esPorAbajo = tipoCamino == TipoCaminoCampania.AtajoSubterraneo;
    esAtajoSuperficie = tipoCamino == TipoCaminoCampania.AtajoSuperficie;
    CaminoConexion conexion = new CaminoConexion
    {
      origen = nodoA,
      destino = nodoB,
      tipo = tipoCamino,
      costoMovimiento = costoMovimientoCamino,
      rutaHaciaAldea = rutaHaciaAldea
    };
    conexionesSalientes.Add(conexion);
    RevisionCaminos++;
    nodoB.RevisionCaminos++;
    nodoA.DestinosPosibles.Add(nodoB);
    cantidadConexiones++;

    // Crear línea
    GameObject lineObject = Instantiate(linePrefab, this.transform);
    lineObject.name = esPorAbajo ? "LineaCaminosSubterraneo" : esAtajoSuperficie ? "LineaCaminosAtajoSuperficie" : "LineaCaminos";
    conexion.linea = lineObject.transform;

    LineRenderer lineRenderer = lineObject.GetComponent<LineRenderer>();
    if (lineRenderer == null)
    {
      Debug.LogError("El prefab de línea no tiene LineRenderer.");
      return;
    }

    // Aseguramos world space para que CaminoMesh convierta bien a local
    lineRenderer.useWorldSpace = true;

    Vector3 p0 = scMapaManager != null ? scMapaManager.PosicionLogicaParaViaje(nodoA) : nodoA.transform.position;
    Vector3 p3 = scMapaManager != null ? scMapaManager.PosicionLogicaParaViaje(nodoB) : nodoB.transform.position;
    MapDecorator mapDecorator = ObtenerDecoradorMapa();

    // Dirección y perpendicular para "empujar" la curva
    Vector3 dir = (p3 - p0);
    dir.y = 0f;
    float dist = dir.magnitude;
    if (dist < 0.001f) dist = 0.001f;
    dir /= dist;

    Vector3 perp = Vector3.Cross(Vector3.up, dir);
    if (perp.sqrMagnitude < 0.0001f) perp = Vector3.Cross(Vector3.forward, dir);
    perp.Normalize();

    float factorLongitudCurva = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 7.5f, dist));
    float probabilidadCurvaNormal = Mathf.Lerp(0.18f, 0.72f, factorLongitudCurva);
    bool caminoNormalCurvo = !esPorAbajo && !esCaminoDificil
      && (dist >= 7.5f || UnityEngine.Random.value < probabilidadCurvaNormal);

    // Curvatura: los caminos normales cortos también pueden quedar rectos.
    float outward;
    if (esPorAbajo)
    {
      // atajo subterraneo: curva amplia y mas abierta
      outward = UnityEngine.Random.Range(3.1f, 4.35f);
    }
    else if (esCaminoDificil)
    {
      outward = UnityEngine.Random.Range(0.36f, 0.67f);
    }
    else
    {
      if (!caminoNormalCurvo)
        outward = UnityEngine.Random.Range(0.03f, 0.10f);
      else if (UnityEngine.Random.value < 0.38f && dist > 5.5f)
        outward = UnityEngine.Random.Range(0.90f, 1.28f);
      else
        outward = UnityEngine.Random.Range(0.55f, 0.90f);
    }

    // Evitar que los primeros 2 ramos salgan muy curvos
    if (!esPorAbajo && cantidadConexiones < 2)
      outward *= esCaminoDificil ? 0.88f : 0.92f;

    float outwardMaximo = esPorAbajo
      ? Mathf.Max(3f, dist * 0.3f)
      : esCaminoDificil
        ? Mathf.Clamp(dist * 0.125f, 0.3f, 0.67f)
        : Mathf.Clamp(dist * 0.12f, 0.52f, 1.15f);
    outward = Mathf.Min(outward, outwardMaximo);

    float sideSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
    float probabilidadCurvaDoble = Mathf.Lerp(0.38f, 0.66f, Mathf.InverseLerp(4.75f, 10f, dist));
    bool curvaDobleSuave = caminoNormalCurvo && dist > 4.75f && UnityEngine.Random.value < probabilidadCurvaDoble;
    float sideSignFinal = curvaDobleSuave ? -sideSign : sideSign;

    // Dónde colocar puntos de control
    float t1 = esPorAbajo
      ? UnityEngine.Random.Range(0.1f, 0.17f)
      : curvaDobleSuave
        ? UnityEngine.Random.Range(0.22f, 0.31f)
        : UnityEngine.Random.Range(0.17f, 0.27f);
    float t2 = esPorAbajo
      ? UnityEngine.Random.Range(0.79f, 0.9f)
      : curvaDobleSuave
        ? UnityEngine.Random.Range(0.67f, 0.78f)
        : UnityEngine.Random.Range(0.68f, 0.82f);

    // Pequeña variación lateral
    float jitter1 = UnityEngine.Random.Range(-0.5f, 0.5f);
    float jitter2 = UnityEngine.Random.Range(-0.5f, 0.5f);

    float intensidadCurva1 = esPorAbajo
      ? (0.78f + 0.4f * Mathf.Abs(jitter1))
      : esCaminoDificil
        ? (0.35f + 0.65f * Mathf.Abs(jitter1))
        : (0.72f + 0.48f * Mathf.Abs(jitter1));
    float intensidadCurva2 = esPorAbajo
      ? (0.78f + 0.4f * Mathf.Abs(jitter2))
      : esCaminoDificil
        ? (0.35f + 0.65f * Mathf.Abs(jitter2))
        : (0.72f + 0.48f * Mathf.Abs(jitter2));
    Vector3 p1 = p0 + dir * (dist * t1) + perp * (sideSign * outward * intensidadCurva1);
    Vector3 p2 = p3 - dir * (dist * (1f - t2)) + perp * (sideSignFinal * outward * intensidadCurva2);
    if (esAtajoSuperficie)
    {
      // Una sola S suave y reproducible al cargar, tambien al cruzar entre ramales.
      float lado = ((nodoA.posXNodo + nodoA.posYNodo + nodoB.posYNodo) & 1) == 0 ? 1f : -1f;
      Vector3 desvio = perp * (lado * Mathf.Min(dist * .27f, 1.45f));
      p1 = p0 + dir * (dist * .26f) + desvio;
      p2 = p3 - dir * (dist * .26f) - desvio;
    }

    // Curva Bézier: SIEMPRE PLANA en Y (evita hundirse bajo el suelo)
    int resolutionMinima = esCaminoDificil ? 30 : 22;
    int resolutionMaxima = esCaminoDificil ? 54 : 42;
    float densidadMuestreo = esCaminoDificil ? 10.5f : 8.5f;
    int resolution = Mathf.Clamp(Mathf.RoundToInt(dist * densidadMuestreo), resolutionMinima, resolutionMaxima);
    float frecuenciaCaminoSinuoso = esCaminoDificil ? UnityEngine.Random.Range(1.14f, 1.34f) : 0f;
    float amplitudCaminoSinuoso = esCaminoDificil ? Mathf.Min(dist * 0.045f, UnityEngine.Random.Range(0.125f, 0.21f)) : 0f;
    float caosCaminoSinuoso = esCaminoDificil ? UnityEngine.Random.Range(0.011f, 0.025f) : 0f;
    float faseCaminoSinuoso = esCaminoDificil ? UnityEngine.Random.Range(0f, Mathf.PI * 2f) : 0f;
    float semillaCaosCaminoSinuoso = esCaminoDificil ? UnityEngine.Random.Range(0f, 100f) : 0f;
    float offsetCaminoSobreRelieve = Mathf.Max(CaminoAlturaMinimaSobreRelieve, lineHeightOffset * 3f);
    lineRenderer.positionCount = resolution;
    for (int i = 0; i < resolution; i++)
    {
      float t = i / (float)(resolution - 1);
      Vector3 point = BezierCurve.GetPoint(p0, p1, p2, p3, t);

      // Forzamos Y a la interpolación del tramo (plano) + leve offset si querés
      if (esCaminoDificil && i > 0 && i < resolution - 1)
      {
        point += perp * CalcularDesvioCaminoSinuoso(t, frecuenciaCaminoSinuoso, amplitudCaminoSinuoso, caosCaminoSinuoso, faseCaminoSinuoso, semillaCaosCaminoSinuoso);
      }

      if (mapDecorator != null && mapDecorator.TrySampleSurface(point, out var surfacePoint, out _, offsetCaminoSobreRelieve))
      {
        point.y = surfacePoint.y;
      }
      else
      {
        point.y = Mathf.Lerp(p0.y, p3.y, t);
      }

      lineRenderer.SetPosition(i, point);
    }

    // Construir malla plana del camino
    var caminoMesh = lineObject.GetComponent<CaminoMesh>();
    if (caminoMesh == null) caminoMesh = lineObject.AddComponent<CaminoMesh>();
    float anchoCamino = ObtenerAnchoVisualCamino(esCaminoDificil);
    if (esRutaRegularHaciaAldea)
    {
      anchoCamino *= ObtenerMultiplicadorAnchoCaminoAAldea();
    }
    if (esAtajoSuperficie)
    {
      anchoCamino *= CaminoAtajoSuperficieAnchoMultiplicador;
    }
    if (esPorAbajo)
    {
      anchoCamino *= CaminoSubterraneoAnchoMultiplicador;
    }
    caminoMesh.SetWidth(anchoCamino);
    conexion.anchoVisualBase = anchoCamino;
    caminoMesh.SetYOffset(Mathf.Max(CaminoYOffsetMallaMinimo, lineHeightOffset));
    if (!esRutaRegularHaciaAldea)
      AcomodarExtremosDeNodosSeparados(conexion, lineRenderer, mapDecorator, offsetCaminoSobreRelieve);
    bool tutorial = UsaConfiguracionTutorial();
    if ((!tutorial || zonaId == 1) && !esRutaRegularHaciaAldea)
      CaminoRegional.Vincular(conexion, caminoMesh, lineRenderer, zonaId, mapDecorator, offsetCaminoSobreRelieve, soloVisual: tutorial);
    if (caminoMesh.Regional == null && !esRutaRegularHaciaAldea) caminoMesh.RebuildFromLine();

    if (esRutaRegularHaciaAldea)
    {
      EnderezarGeometriaCaminoAAldea(conexion);
      if (!tutorial || zonaId == 1)
        CaminoRegional.Vincular(conexion, caminoMesh, lineRenderer, zonaId, mapDecorator, offsetCaminoSobreRelieve, soloVisual: tutorial);
    }

    // Material según tipo (normal vs atajo)
    AplicarEstadoVisualCamino(conexion, EstadoVisualCamino.Neutral);
    caminoMesh.SetVisible(!esPorAbajo);

    // Continuar tirando conexiones
    if (propagar)
      nodoB.DeterminarConexiones();
  }

  public LineRenderer CrearLineaIntroCampaniaDesdeIzquierda(Vector3 direccionIzquierda)
  {
    if (linePrefab == null)
    {
      return null;
    }

    Transform lineaAnterior = transform.Find(NombreLineaIntroCampania);
    if (lineaAnterior != null)
    {
      Destroy(lineaAnterior.gameObject);
    }

    direccionIzquierda.y = 0f;
    if (direccionIzquierda.sqrMagnitude <= 0.0001f)
    {
      direccionIzquierda = Vector3.left;
    }
    direccionIzquierda.Normalize();

    float longitud = CalcularLongitudIntroCampania();
    Vector3 fin = transform.position;
    Vector3 inicio = fin + direccionIzquierda * longitud;
    GameObject lineaGO = Instantiate(linePrefab, transform);
    lineaGO.name = NombreLineaIntroCampania;

    LineRenderer lr = lineaGO.GetComponent<LineRenderer>();
    if (lr == null)
    {
      Destroy(lineaGO);
      return null;
    }

    lr.useWorldSpace = true;
    ConfigurarPuntosLineaIntro(lr, inicio, fin, ResolucionLineaIntroCampania);
    OcultarRenderersLineaIntro(lineaGO);
    CrearSegmentosVisualesIntro(lineaGO.transform, lr);
    return lr;
  }

  public void EliminarLineaIntroCampania()
  {
    Transform lineaIntro = transform.Find(NombreLineaIntroCampania);
    if (lineaIntro != null)
    {
      lineaIntro.gameObject.SetActive(false);
      Destroy(lineaIntro.gameObject);
    }
  }

  float CalcularLongitudIntroCampania()
  {
    float distanciaPrimerTramo = 0f;
    for (int i = 0; i < DestinosPosibles.Count; i++)
    {
      Nodo destino = DestinosPosibles[i];
      if (destino == null || !destino.gameObject.activeSelf)
      {
        continue;
      }

      distanciaPrimerTramo = Vector3.Distance(transform.position, destino.transform.position);
      break;
    }

    if (distanciaPrimerTramo <= 0.001f)
    {
      distanciaPrimerTramo = 6.7f;
    }

    return Mathf.Clamp(distanciaPrimerTramo * 0.663f, 4.42f, 7.1825f);
  }

  void ConfigurarPuntosLineaIntro(LineRenderer lr, Vector3 inicio, Vector3 fin, int resolucion)
  {
    if (lr == null)
    {
      return;
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    int cantidadPuntos = Mathf.Max(2, resolucion);
    lr.positionCount = cantidadPuntos;

    for (int i = 0; i < cantidadPuntos; i++)
    {
      float t = i / (float)(cantidadPuntos - 1);
      Vector3 punto = Vector3.Lerp(inicio, fin, t);
      punto = AjustarPuntoIntroASuelo(punto, mapDecorator);
      lr.SetPosition(i, punto);
    }
  }

  Vector3 AjustarPuntoIntroASuelo(Vector3 punto, MapDecorator mapDecorator)
  {
    float offsetCaminoSobreRelieve = Mathf.Max(CaminoAlturaMinimaSobreRelieve, lineHeightOffset * 3f);
    if (mapDecorator != null && mapDecorator.TrySampleSurface(punto, out var surfacePoint, out _, offsetCaminoSobreRelieve))
    {
      punto.y = surfacePoint.y;
    }

    return punto;
  }

  void OcultarRenderersLineaIntro(GameObject lineaGO)
  {
    if (lineaGO == null)
    {
      return;
    }

    LineRenderer lr = lineaGO.GetComponent<LineRenderer>();
    if (lr != null)
    {
      lr.enabled = false;
    }

    MeshRenderer meshRenderer = lineaGO.GetComponent<MeshRenderer>();
    if (meshRenderer != null)
    {
      meshRenderer.enabled = false;
    }
  }

  void CrearSegmentosVisualesDecorativos(Transform raizLinea, LineRenderer lineaBase, string nombreBase, int cantidadSegmentos)
  {
    if (raizLinea == null || lineaBase == null || lineaBase.positionCount < 2)
    {
      return;
    }

    for (int i = 0; i < cantidadSegmentos; i++)
    {
      float t0 = i / (float)cantidadSegmentos;
      float t1 = (i + 1) / (float)cantidadSegmentos;
      float alpha = Mathf.Lerp(AlphaIntroCampaniaMinimo, AlphaIntroCampaniaMaximo, t1);

      GameObject segmentoGO = Instantiate(linePrefab, raizLinea);
      segmentoGO.name = nombreBase + "_Segmento_" + (i + 1);
      ConfigurarSegmentoVisualIntro(segmentoGO, lineaBase, t0, t1, alpha);
    }
  }

  void CrearSegmentosVisualesOutro(Transform raizOutro, LineRenderer lineaBase)
  {
    CrearSegmentosVisualesDecorativos(raizOutro, lineaBase, NombreLineaOutroCampania, SegmentosLineaOutroCampania);
  }

  public LineRenderer CrearLineaDecorativaFinalHaciaDerecha(Vector3 direccionDerecha)
  {
    if (linePrefab == null)
    {
      return null;
    }

    Transform lineaAnterior = transform.Find(NombreLineaOutroCampania);
    if (lineaAnterior != null)
    {
      Destroy(lineaAnterior.gameObject);
    }

    direccionDerecha.y = 0f;
    if (direccionDerecha.sqrMagnitude <= 0.0001f)
    {
      direccionDerecha = Vector3.right;
    }
    direccionDerecha.Normalize();

    float longitud = CalcularLongitudOutroCampania();
    Vector3 inicio = transform.position;
    Vector3 fin = inicio + direccionDerecha * longitud;
    GameObject lineaGO = Instantiate(linePrefab, transform);
    lineaGO.name = NombreLineaOutroCampania;

    LineRenderer lr = lineaGO.GetComponent<LineRenderer>();
    if (lr == null)
    {
      Destroy(lineaGO);
      return null;
    }

    lr.useWorldSpace = true;
    ConfigurarPuntosLineaOutro(lr, inicio, fin, ResolucionLineaOutroCampania);
    OcultarRenderersLineaIntro(lineaGO);
    CrearSegmentosVisualesOutro(lineaGO.transform, lr);
    return lr;
  }

  float CalcularLongitudOutroCampania()
  {
    float distanciaUltimoTramo = 0f;
    if (scContenedorNodos2 != null && scContenedorNodos2.listTodosNodos != null)
    {
      for (int i = 0; i < scContenedorNodos2.listTodosNodos.Count; i++)
      {
        Nodo origen = scContenedorNodos2.listTodosNodos[i];
        if (origen == null || !origen.TieneConexionHacia(this))
        {
          continue;
        }

        distanciaUltimoTramo = Vector3.Distance(origen.transform.position, transform.position);
        break;
      }
    }

    if (distanciaUltimoTramo <= 0.001f)
    {
      distanciaUltimoTramo = 6.2f;
    }

    return Mathf.Clamp(distanciaUltimoTramo * MultiplicadorLongitudOutroCampania, LongitudMinimaOutroCampania, LongitudMaximaOutroCampania);
  }

  void ConfigurarPuntosLineaOutro(LineRenderer lr, Vector3 inicio, Vector3 fin, int resolucion)
  {
    if (lr == null)
    {
      return;
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    int cantidadPuntos = Mathf.Max(2, resolucion);
    lr.positionCount = cantidadPuntos;

    Vector3 direccion = (fin - inicio).normalized;
    Vector3 perpendicular = Vector3.Cross(Vector3.up, direccion);
    if (perpendicular.sqrMagnitude <= 0.0001f)
    {
      perpendicular = Vector3.forward;
    }
    perpendicular.Normalize();

    for (int i = 0; i < cantidadPuntos; i++)
    {
      float t = i / (float)(cantidadPuntos - 1);
      Vector3 punto = Vector3.Lerp(inicio, fin, t);
      float envolvente = Mathf.Sin(t * Mathf.PI);
      float desplazamiento = Mathf.Sin(t * Mathf.PI * 1.65f) * CurvaturaLateralOutroCampania;
      desplazamiento += Mathf.Sin(t * Mathf.PI * 3.1f) * SinuosidadOutroCampania;
      punto += perpendicular * (desplazamiento * envolvente);
      if (mapDecorator != null && mapDecorator.TrySampleSurface(punto, out var surfacePoint, out _, 0f))
      {
        punto.y = surfacePoint.y;
      }
      lr.SetPosition(i, punto);
    }
  }

  internal bool EsNodoFinalZona()
  {
    return ColumnaOriginal == ContenedorDeNodos.FinalOriginal;
  }

  void AsegurarNodoFinalSiempreRevelado()
  {
    if (!EsNodoFinalZona())
    {
      return;
    }

    if (tipoNodo <= 0)
    {
      tipoNodo = 10;
    }

    revelado = true;
    esMisterioso = false;
    numVisualActual = tipoNodo;
  }

  void SincronizarLineaDecorativaNodoFinal()
  {
    Transform lineaOutro = transform.Find(NombreLineaOutroCampania);
    // El Bosque genera su camino sobre la malla de la región.
    var zonaSalida = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
    if (!EsNodoFinalZona() || (zonaSalida != null && zonaSalida.ID == 1 && zonaSalida.SalidaBosque.z > 0))
    {
      if (lineaOutro != null)
      {
        Destroy(lineaOutro.gameObject);
      }
      return;
    }

    bool mostrar = visiblePorVision && revelado && gameObject.activeInHierarchy;
    if (!mostrar)
    {
      if (lineaOutro != null)
      {
        lineaOutro.gameObject.SetActive(false);
      }
      return;
    }

    if (lineaOutro == null)
    {
      LineRenderer lr = CrearLineaDecorativaFinalHaciaDerecha(Vector3.right);
      lineaOutro = lr != null ? lr.transform : null;
    }

    if (lineaOutro != null)
    {
      lineaOutro.gameObject.SetActive(true);
    }
  }

  void CrearSegmentosVisualesIntro(Transform raizIntro, LineRenderer lineaBase)
  {
    if (raizIntro == null || lineaBase == null || lineaBase.positionCount < 2)
    {
      return;
    }
    CrearSegmentosVisualesDecorativos(raizIntro, lineaBase, NombreLineaIntroCampania, SegmentosLineaIntroCampania);
  }

  void ConfigurarSegmentoVisualIntro(GameObject segmentoGO, LineRenderer lineaBase, float t0, float t1, float alpha)
  {
    if (segmentoGO == null)
    {
      return;
    }

    LineRenderer lrSegmento = segmentoGO.GetComponent<LineRenderer>();
    if (lrSegmento == null)
    {
      Destroy(segmentoGO);
      return;
    }

    const int puntosPorSegmento = 4;
    lrSegmento.useWorldSpace = true;
    lrSegmento.positionCount = puntosPorSegmento;
    lrSegmento.startWidth = 0f;
    lrSegmento.endWidth = 0f;

    for (int i = 0; i < puntosPorSegmento; i++)
    {
      float t = Mathf.Lerp(t0, t1, i / (float)(puntosPorSegmento - 1));
      lrSegmento.SetPosition(i, CalcularPosicionEnCurva(lineaBase, t));
    }

    CaminoMesh caminoMesh = segmentoGO.GetComponent<CaminoMesh>();
    if (caminoMesh == null)
    {
      caminoMesh = segmentoGO.AddComponent<CaminoMesh>();
    }

    caminoMesh.SetWidth(ObtenerAnchoVisualCamino(false));
    caminoMesh.SetYOffset(Mathf.Max(CaminoYOffsetMallaMinimo, lineHeightOffset));
    caminoMesh.RebuildFromLine();
    AplicarMaterialIntroCampania(segmentoGO.transform, CrearMaterialIntroCampania(alpha));
  }

  Material CrearMaterialIntroCampania(float alpha)
  {
    Material materialBase = MaterialCaminoOriginal != null ? MaterialCaminoOriginal : MaterialCaminoMarcado;
    if (materialBase == null)
    {
      return null;
    }

    Material material = new Material(materialBase);
    material.name = materialBase.name + "_IntroCampania_" + Mathf.RoundToInt(alpha * 100f);
    Color color = Color.white;
    if (material.HasProperty(ShaderBaseColorId))
    {
      color = material.GetColor(ShaderBaseColorId);
    }
    else if (material.HasProperty(ShaderColorId))
    {
      color = material.GetColor(ShaderColorId);
    }

    color.a = Mathf.Clamp01(alpha);
    if (material.HasProperty(ShaderColorId))
    {
      material.SetColor(ShaderColorId, color);
    }
    if (material.HasProperty(ShaderBaseColorId))
    {
      material.SetColor(ShaderBaseColorId, color);
    }

    ConfigurarMaterialTransparenteIntro(material);
    return material;
  }

  void ConfigurarMaterialTransparenteIntro(Material material)
  {
    if (material == null)
    {
      return;
    }

    if (material.HasProperty("_Surface"))
    {
      material.SetFloat("_Surface", 1f);
    }
    if (material.HasProperty("_Mode"))
    {
      material.SetFloat("_Mode", 3f);
    }

    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    material.SetInt("_ZWrite", 0);
    material.DisableKeyword("_ALPHATEST_ON");
    material.EnableKeyword("_ALPHABLEND_ON");
    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
  }

  void AplicarMaterialIntroCampania(Transform linea, Material material)
  {
    if (linea == null || material == null)
    {
      return;
    }

    LineRenderer lr = linea.GetComponent<LineRenderer>();
    if (lr != null)
    {
      lr.sharedMaterial = material;
    }

    CaminoMesh caminoMesh = linea.GetComponent<CaminoMesh>();
    if (caminoMesh != null)
    {
      caminoMesh.SetMaterial(material, materialesCaminosZonaActual != null && materialesCaminosZonaActual.caminoOriginal != null);
    }
    else
    {
      MeshRenderer mr = linea.GetComponent<MeshRenderer>();
      if (mr != null)
      {
        mr.sharedMaterial = material;
      }
    }
  }
  // Resetea este nodo para reutilizarlo en una nueva zona
  public void ResetearParaNuevaZona()
  {
    ServicioAsentamientoQuemado = 0;
    caravanaSaliendoDelNodo = false;
    RestablecerTransformsSalidaCaravana();
    AplicarEstadoVisualInaccesible(false);
    tipoNodo = 0;
    tipoNodoOriginalRitual = 0;
    nodoDespejado = false;
    cantidadConexiones = 0;
    revelado = false;
    yatiroConexiones = false;
    LimpiarConexiones();
    nodoIncendiado = false;
    nodoRitual = false;
    marcaRitualKaleTav = false;
    esMisterioso = false;
    reveladoPorZonaCartografiada = false;
    descubiertoPorMecanicaEspecial = false;
    numVisualActual = -1;
    atajoSubterraneoPendiente = false;
    visiblePorVision = true;
    estadoVisibilidadCampania = EstadoVisibilidadNodoCampania.EnVision;
    visibleForzadaPorReveladoEspecial = false;
    faccionScoutReveladaId = "";
    faccionScoutReveladaNombre = "";
    vieneDeNodo = null;
    lineasContinuacionVisionPorDestino.Clear();
    lineasRecortadasVisionPorDestino.Clear();
    lineasReveladas.Clear();
    lineasPendientesVision.Clear();
    lineasConFadeVisionAplicado.Clear();
    continuacionesVisionConfiguradas.Clear();
    CancelarTodosLosFadesVision();
    nodoConFadeVisionAplicado = false;

    var destruir = new List<GameObject>();
    foreach (Transform child in transform)
    {
      if (child.name.Contains("LineaCaminos")) destruir.Add(child.gameObject);
      if (child.name.Contains(NombreLineaIntroCampania)) destruir.Add(child.gameObject);
      if (child.name.Contains(NombreLineaContinuacionVision)) destruir.Add(child.gameObject);
      if (child.name.Contains(NombreLineaRecortadaVision)) destruir.Add(child.gameObject);
      if (child.name.Contains(NombreLineaOutroCampania)) destruir.Add(child.gameObject);
      if (child.name.Contains("Nodo")) child.gameObject.SetActive(false);
    }
    foreach (var go in destruir) Destroy(go);

    AplicarEstiloVisualSettlement(false);
    transform.GetChild(0).gameObject.SetActive(true);
    transform.GetChild(0).GetChild(0).gameObject.SetActive(true);
    SincronizarVFXPersistentes();
    Invoke("EsconderSiNedukazal", 0.15f);
    gameObject.SetActive(true);
  }

  public void RestaurarDesdeSave(NodeSaveData data, int saveVersion = SaveFileData.CurrentVersion)
  {
    if (data == null)
    {
      return;
    }

    caravanaSaliendoDelNodo = false;
    RestablecerTransformsSalidaCaravana();
    gameObject.SetActive(true);
    tipoNodo = data.tipoNodo;
    tipoNodoOriginalRitual = data.tipoNodoOriginalRitual;
    nodoDespejado = data.nodoDespejado;
    cantidadConexiones = 0;
    revelado = data.revelado;
    yatiroConexiones = data.yatiroConexiones;
    nodoIncendiado = data.nodoIncendiado;
    ServicioAsentamientoQuemado = 0;
    MarcarServicioAsentamientoQuemado(data.servicioAsentamientoQuemado);
    nodoRitual = data.nodoRitual;
    marcaRitualKaleTav = data.marcaRitualKaleTav;
    atajoSubterraneoPendiente = data.atajoSubterraneoPendiente;
    visiblePorVision = true;
    estadoVisibilidadCampania = EstadoVisibilidadNodoCampania.EnVision;
    visibleForzadaPorReveladoEspecial = data.visibilidadForzadaEspecial;
    faccionScoutReveladaId = data.faccionScoutReveladaId ?? "";
    faccionScoutReveladaNombre = data.faccionScoutReveladaNombre ?? "";
    reveladoPorZonaCartografiada = data.reveladoPorZonaCartografiada;
    descubiertoPorMecanicaEspecial = saveVersion >= 24
      ? data.descubiertoPorMecanicaEspecial
      : InferirDescubrimientoEspecialLegacy(data);
    LimpiarConexiones();
    vieneDeNodo = null;
    lineasContinuacionVisionPorDestino.Clear();
    lineasRecortadasVisionPorDestino.Clear();
    lineasReveladas.Clear();
    lineasPendientesVision.Clear();
    lineasConFadeVisionAplicado.Clear();
    continuacionesVisionConfiguradas.Clear();
    CancelarTodosLosFadesVision();
    nodoConFadeVisionAplicado = false;
    DestruirContinuacionesCortasPorVision();
    if (tipoNodo == 15 && !nodoRitual && tipoNodoOriginalRitual > 0)
    {
      tipoNodo = tipoNodoOriginalRitual;
      tipoNodoOriginalRitual = 0;
    }
    LimpiarEstadosPersistentesNoValidos();
    AplicarVisualGuardado(data.visualCode, data.esMisterioso);
    SincronizarVFXPersistentes();
    SincronizarLineaDecorativaNodoFinal();
    gameObject.SetActive(data.activo);
  }

  public void AplicarVisualGuardado(int visualCode, bool estadoMisterioso)
  {
    DesactivarGraficosNodo();
    bool tutorialActivo = UsaConfiguracionTutorial();
    bool permiteMisterioTutorial = tutorialActivo && misterioForzadoTutorial && visualCode == 12 && estadoMisterioso;
    esMisterioso = tutorialActivo && !permiteMisterioTutorial ? false : estadoMisterioso;
    numVisualActual = visualCode;

    if (EsNodoFinalZona())
    {
      AsegurarNodoFinalSiempreRevelado();
    }

    if (tutorialActivo && !permiteMisterioTutorial && (numVisualActual == 12 || numVisualActual == 13))
    {
      numVisualActual = tipoNodo;
    }

    int codigoAAplicar = numVisualActual > 0 ? numVisualActual : tipoNodo;
    if (codigoAAplicar <= 0)
    {
      ActivarVisualBaseNoRevelado();
      return;
    }

    if (!ActivarVisualPorCodigo(codigoAAplicar))
    {
      numVisualActual = -1;
      ActivarVisualBaseNoRevelado();
    }
  }

  public void ForzarSettlement(bool mostrarVisualDesdeInicio)
  {
    if (UsaConfiguracionTutorial())
    {
      return;
    }

    tipoNodo = CodigoSettlement;
    tipoNodoOriginalRitual = 0;
    esMisterioso = false;
    atajoSubterraneoPendiente = false;
    nodoIncendiado = false;
    nodoRitual = false;
    SincronizarVFXPersistentes();

    if (mostrarVisualDesdeInicio)
    {
      MarcarDescubiertoPorMecanicaEspecial();
      revelado = true;
      ActivarNodoVisual(CodigoSettlement, false, true);
      CampaignManager.Instance?.MarcarNodoCampaniaTemporal(this, TipoHighlightNodoCampania.Asentamiento);
      return;
    }

    revelado = false;
    numVisualActual = -1;
    DesactivarGraficosNodo();
    ActivarVisualBaseNoRevelado();
  }

  bool InferirDescubrimientoEspecialLegacy(NodeSaveData data)
  {
    if (data == null) return false;
    return data.visibilidadForzadaEspecial
      || data.reveladoPorZonaCartografiada
      || data.atajoSubterraneoPendiente
      || data.nodoRitual
      || data.tipoNodo == 15
      || data.tipoNodo == 16
      || EsNodoFinalZona()
      || (data.tipoNodo == CodigoSettlement && data.revelado)
      || (data.tipoNodo == 11 && data.revelado);
  }

  internal void DescubrirConReliquia(bool presagio, bool luz)
  {
    if ((!presagio && !luz) || posXNodo <= 0 || EsNodoFinalZona() || !gameObject.activeInHierarchy) return;
    if (tipoNodo <= 0)
    {
      bool previo = revelado;
      preparandoTipoParaPresagios = true;
      try { Revelar(false, false); }
      finally { preparandoTipoParaPresagios = false; revelado = previo; }
    }
    if (tipoNodo <= 0 || (!luz && !EstadoReliquia.EsDestino(tipoNodo))) return;
    MarcarDescubiertoPorMecanicaEspecial();
    if (!revelado || esMisterioso)
    {
      misteriosoPorFueraDeVision = false;
      RevelarCompletamente();
    }
  }

  public void AplicarPresagiosInicialesDeNodos()
  {
    CampaignManager campaign = CampaignManager.Instance;
    if (campaign == null
      || campaign.DebeUsarConfiguracionTutorial()
      || !campaign.DebePrepararTiposNodoPorPresagios())
    {
      return;
    }

    if (EsNodoFinalZona())
    {
      MarcarDescubiertoPorMecanicaEspecial();
      Revelar(false, false);
      return;
    }

    bool estabaRevelado = revelado;
    if (tipoNodo <= 0)
    {
      preparandoTipoParaPresagios = true;
      Revelar(false, false);
      preparandoTipoParaPresagios = false;
    }

    if (tipoNodo <= 0)
    {
      revelado = estabaRevelado;
      return;
    }

    if (campaign.DebeRevelarTipoNodoPorPresagio(tipoNodo))
    {
      MarcarDescubiertoPorMecanicaEspecial();
      revelado = true;
      esMisterioso = false;
      AplicarVisualGuardado(tipoNodo, false);
      return;
    }

    if (campaign.DebeForzarTipoNodoMisteriosoPorPresagio(tipoNodo))
    {
      // No marcar como descubierto: el nodo solo debe verse (como misterioso) cuando lo revele la vision de la caravana.
      if (estabaRevelado)
      {
        revelado = true;
        esMisterioso = true;
        misteriosoPorFueraDeVision = false; // misterio forzado por presagio: no se revela solo por volver a estar en rango de vision
        AplicarVisualGuardado(12, true);
      }
      else
      {
        revelado = false;
        esMisterioso = false;
        numVisualActual = -1;
        DesactivarTodosGraficosNodo();
        ActivarVisualBaseNoRevelado();
      }
      return;
    }

    if (!estabaRevelado)
    {
      revelado = false;
      esMisterioso = false;
      numVisualActual = -1;
      DesactivarTodosGraficosNodo();
      ActivarVisualBaseNoRevelado();
    }
  }

  public void RevelarPorZonaCartografiada()
  {
    reveladoPorZonaCartografiada = true;
    MarcarDescubiertoPorMecanicaEspecial();

    if (EsNodoFinalZona())
    {
      AsegurarNodoFinalSiempreRevelado();
      AplicarVisualGuardado(tipoNodo, false);
      return;
    }

    if (posXNodo == 0)
    {
      revelado = true;
      esMisterioso = false;
      return;
    }

    if (tipoNodo <= 0)
    {
      preparandoTipoParaPresagios = true;
      Revelar(false, false);
      preparandoTipoParaPresagios = false;
    }

    if (tipoNodo <= 0)
    {
      return;
    }

    revelado = true;
    esMisterioso = false;
    AplicarVisualGuardado(tipoNodo, false);
  }

  public bool FueReveladoPorZonaCartografiada()
  {
    return reveladoPorZonaCartografiada;
  }

  public bool PuedeCambiarTipoPorEspejismo()
  {
    return gameObject.activeSelf
      && revelado
      && !esMisterioso
      && !nodoDespejado
      && !reveladoPorZonaCartografiada
      && !nodoRitual
      && tipoNodoOriginalRitual <= 0
      && !nodoIncendiado
      && !EsNodoFinalZona()
      && !atajoSubterraneoPendiente
      && numVisualActual != 13
      && EsTipoBasicoParaEspejismo(tipoNodo);
  }

  public bool CambiarTipoPorEspejismo(int nuevoTipo)
  {
    if (!PuedeCambiarTipoPorEspejismo() || !EsTipoBasicoParaEspejismo(nuevoTipo))
    {
      return false;
    }

    if (tipoNodo != nuevoTipo)
    {
      tipoNodo = nuevoTipo;
      faccionScoutReveladaId = "";
      faccionScoutReveladaNombre = "";
      AplicarVisualGuardado(tipoNodo, false);
      SincronizarVFXPersistentes();

      if (!visiblePorVision)
      {
        DesactivarTodosGraficosNodo();
      }
    }

    return true;
  }

  static bool EsTipoBasicoParaEspejismo(int tipo)
  {
    return tipo == 1  // Batalla
      || tipo == 2    // Evento
      || tipo == 3    // Claro
      || tipo == 5    // Recursos
      || tipo == 6    // Puesto Comercial
      || tipo == 7    // Campamento en el Camino
      || tipo == 8    // Batalla Elite
      || tipo == 11   // Región Expuesta
      || tipo == 14;  // Altar
  }

  int ObtenerTipoNodoAlLlegar()
  {
    bool llegoPorAtajo = conexionLlegada != null && conexionLlegada.EsAtajoSubterraneo;
    if (llegoPorAtajo && (!revelado || esMisterioso || tipoNodo <= 0))
    {
      RevelarCompletamente();
    }
    else if (!revelado || tipoNodo <= 0)
    {
      Revelar(false);
    }

    if (CampaignManager.Instance != null && CampaignManager.Instance.DebugForzarTipoNodoAlLlegar > 0)
    {
      tipoNodo = CampaignManager.Instance.DebugForzarTipoNodoAlLlegar;
      return tipoNodo;
    }

    int tipoNodoLlegada = tipoNodo;

    if (llegoPorAtajo && atajoSubterraneoPendiente)
    {
      atajoSubterraneoPendiente = false;
      tipoNodoLlegada = 12;
    }

    return tipoNodoLlegada;
  }

  // Se mantiene la tirada y el tipo reservados al encontrar el túnel, pero
  // descubrir una boca no cambia el estado de descubrimiento del lugar.
  void PrepararSalidaSubterraneaSinRevelarNodo()
  {
    AsegurarMapaManagerRuntime();
    bool previo = revelado;
    bool preparandoAntes = preparandoTipoParaPresagios;
    preparandoTipoParaPresagios = true;
    try { Revelar(false, false); }
    finally { preparandoTipoParaPresagios = preparandoAntes; revelado = previo; }
    ConfigurarResultadoAtajoSubterraneo();
    NodoVisualRework.Asegurar(this);
  }

  void ConfigurarResultadoAtajoSubterraneo()
  {
    atajoSubterraneoPendiente = false;

    if (scMapaManager == null)
    {
      return;
    }

    if (scMapaManager.TirarEmboscadaSubterraneaAtajo(this))
    {
      atajoSubterraneoPendiente = true;
    }
  }

  public void RefrescarCaminosMarcadosDesdeEstadoActual()
  {
    MarcarCaminosPosibles();
  }

  public void AplicarMaterialCaminosSegunAlcance(HashSet<Nodo> nodosAlcanzables)
  {
    if (nodosAlcanzables == null)
    {
      return;
    }

    bool origenAlcanzable = nodosAlcanzables.Contains(this);
    Nodo nodoActual = scMapaManager != null ? scMapaManager.nodoActual : null;
    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      if (conexion == null || conexion.destino == null)
      {
        continue;
      }

      bool caminoAlcanzable = origenAlcanzable && nodosAlcanzables.Contains(conexion.destino);
      EstadoVisualCamino estado = this == nodoActual && OfreceSalida(conexion)
        ? EstadoVisualCamino.Disponible
        : conexion.recorridoPorCaravana
          ? EstadoVisualCamino.Recorrido
          : caminoAlcanzable
            ? EstadoVisualCamino.Neutral
            : EstadoVisualCamino.Inactivo;
      AplicarEstadoVisualCamino(conexion, estado);
    }
  }

  public bool EstaVisiblePorVision()
  {
    return visiblePorVision;
  }

  public bool EstaCursorSobreNodo()
  {
    return cursorSobreNodo;
  }

  public bool EstaVisualmenteInaccesible()
  {
    return estadoVisualInaccesible;
  }

  public bool TieneVisibilidadForzadaPorReveladoEspecial()
  {
    return visibleForzadaPorReveladoEspecial;
  }

  public bool FueDescubiertoPorMecanicaEspecial()
  {
    return descubiertoPorMecanicaEspecial;
  }

  public void MarcarDescubiertoPorMecanicaEspecial()
  {
    descubiertoPorMecanicaEspecial = true;
  }

  public bool EsDescubiertoRemoto()
  {
    return estadoVisibilidadCampania == EstadoVisibilidadNodoCampania.DescubiertoRemoto;
  }

  public EstadoVisibilidadNodoCampania ObtenerEstadoVisibilidadCampania()
  {
    return estadoVisibilidadCampania;
  }

  public void ForzarVisibleSinRevelarEspecial()
  {
    visibleForzadaPorReveladoEspecial = true;
    descubiertoPorMecanicaEspecial = true;
  }

  public void ForzarVisiblePorReveladoEspecial()
  {
    visibleForzadaPorReveladoEspecial = true;
    descubiertoPorMecanicaEspecial = true;
    Revelar(false);
  }

  public bool EstaReveladoParaExploradores()
  {
    return revelado && !esMisterioso;
  }

  public void AplicarVisibilidadPorVision(bool visible)
  {
    AplicarEstadoVisibilidadCampania(
      visible ? EstadoVisibilidadNodoCampania.EnVision : EstadoVisibilidadNodoCampania.Oculto);
  }

  public void AplicarEstadoVisibilidadCampania(EstadoVisibilidadNodoCampania estado)
  {
    estadoVisibilidadCampania = estado;
    bool visible = estado != EstadoVisibilidadNodoCampania.Oculto;
    visiblePorVision = visible;
    RestaurarPreviewHoverCaminosPosibles();

    if (graficosSalidaCaravana != null)
    {
      return;
    }

    if (!visible || DebeOcultarGraficosPorSalidaCaravana())
    {
      CancelarFadeVisionNodo();
      DesactivarPulsoMovimientoNodo();
      DesactivarTodosGraficosNodo();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    if (DebeAplicarFadeVisionNodo())
    {
      ProgramarFadeVisionNodo();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    RefrescarVisualSegunRevelado();
    RestaurarAlphaGraficosNodoActivos();
    SincronizarLineaDecorativaNodoFinal();
  }

  public bool TieneEstadoVisibilidadCampania(EstadoVisibilidadNodoCampania estado)
  {
    return estadoVisibilidadCampania == estado;
  }

  public void OcultarCaminosPorVision()
  {
    OcultarContinuacionesCortasPorVision();

    foreach (List<Transform> lineas in lineasRecortadasVisionPorDestino.Values)
    {
      for (int i = 0; i < lineas.Count; i++)
      {
        if (lineas[i] != null) lineas[i].gameObject.SetActive(false);
      }
    }

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("LineaCaminos"))
      {
        continue;
      }

      CancelarFadeVisionLinea(child);
      child.gameObject.SetActive(false);
    }
  }

  public void MostrarTodosLosCaminosDebug()
  {
    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      Transform linea = conexion?.linea;
      if (linea == null)
      {
        continue;
      }

      CancelarFadeVisionLinea(linea);
      linea.gameObject.SetActive(true);
      RestaurarAlphaTransform(linea);
      OcultarDecoracionSobreCamino(linea);
    }
  }

  public void PrepararCaminosParaMascaraVision()
  {
    OcultarContinuacionesCortasPorVision();

    foreach (List<Transform> lineas in lineasRecortadasVisionPorDestino.Values)
    {
      for (int i = 0; i < lineas.Count; i++)
      {
        if (lineas[i] != null) lineas[i].gameObject.SetActive(false);
      }
    }

    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      Transform linea = conexion?.linea;
      if (linea == null)
      {
        continue;
      }

      bool destinoActivo = conexion.destino != null && conexion.destino.gameObject.activeSelf;
      CancelarFadeVisionLinea(linea);
      linea.gameObject.SetActive(destinoActivo);
      if (destinoActivo)
      {
        RestaurarAlphaTransform(linea);
      }
    }
  }

  public void ActualizarCullingCaminos(
    Vector3 centroVision,
    float radioDecoracion,
    float radioCulling,
    bool mostrarTodos)
  {
    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      Transform linea = conexion?.linea;
      if (linea == null)
      {
        continue;
      }

      bool destinoActivo = conexion.destino != null && conexion.destino.gameObject.activeSelf;
      bool debeRenderizar = destinoActivo
        && (mostrarTodos
          || conexion.recorridoPorCaravana
          || CaminoPuedeTocarVision(conexion, centroVision, radioCulling));
      bool visibleParaDecoracion = destinoActivo
        && !conexion.EsAtajoSubterraneo
        && (mostrarTodos
          || conexion.recorridoPorCaravana
          || CaminoTocaCirculoExacto(conexion, centroVision, radioDecoracion));

      CaminoMesh caminoMesh = conexion.caminoMeshCulling;
      if (caminoMesh == null)
      {
        caminoMesh = linea.GetComponent<CaminoMesh>();
        conexion.caminoMeshCulling = caminoMesh;
      }
      if (caminoMesh != null)
      {
        caminoMesh.SetCulledByVision(!debeRenderizar);
        caminoMesh.SetVisibleParaDecoracion(visibleParaDecoracion);
        if (visibleParaDecoracion)
        {
          OcultarDecoracionSobreCamino(linea);
        }
        continue;
      }

      LineRenderer lr = conexion.lineRendererCulling;
      if (lr == null)
      {
        lr = linea.GetComponent<LineRenderer>();
        conexion.lineRendererCulling = lr;
      }
      if (lr != null) lr.forceRenderingOff = !debeRenderizar;
      MeshRenderer mr = conexion.meshRendererCulling;
      if (mr == null)
      {
        mr = linea.GetComponent<MeshRenderer>();
        conexion.meshRendererCulling = mr;
      }
      if (mr != null) mr.forceRenderingOff = !debeRenderizar;
      if (visibleParaDecoracion)
      {
        OcultarDecoracionSobreCamino(linea);
      }
    }
  }

  bool CaminoTocaCirculoExacto(CaminoConexion conexion, Vector3 centro, float radio)
  {
    if (!CaminoPuedeTocarVision(conexion, centro, radio))
    {
      return false;
    }

    LineRenderer lr = conexion.lineRendererCulling;
    if (lr == null)
    {
      lr = conexion.linea != null ? conexion.linea.GetComponent<LineRenderer>() : null;
      conexion.lineRendererCulling = lr;
    }
    if (lr == null || lr.positionCount < 2)
    {
      return true;
    }

    float radioSqr = radio * radio;
    Vector3 anterior = lr.GetPosition(0);
    if (!lr.useWorldSpace) anterior = lr.transform.TransformPoint(anterior);
    for (int i = 1; i < lr.positionCount; i++)
    {
      Vector3 actual = lr.GetPosition(i);
      if (!lr.useWorldSpace) actual = lr.transform.TransformPoint(actual);
      if (DistanciaPuntoSegmentoXZSqr(centro, anterior, actual) <= radioSqr)
      {
        return true;
      }
      anterior = actual;
    }

    return false;
  }

  static float DistanciaPuntoSegmentoXZSqr(Vector3 punto, Vector3 a, Vector3 b)
  {
    float abX = b.x - a.x;
    float abZ = b.z - a.z;
    float longitudSqr = abX * abX + abZ * abZ;
    if (longitudSqr <= 0.000001f)
    {
      float dxPunto = punto.x - a.x;
      float dzPunto = punto.z - a.z;
      return dxPunto * dxPunto + dzPunto * dzPunto;
    }

    float t = Mathf.Clamp01(
      ((punto.x - a.x) * abX + (punto.z - a.z) * abZ) / longitudSqr);
    float cercanoX = a.x + abX * t;
    float cercanoZ = a.z + abZ * t;
    float dx = punto.x - cercanoX;
    float dz = punto.z - cercanoZ;
    return dx * dx + dz * dz;
  }

  bool CaminoPuedeTocarVision(CaminoConexion conexion, Vector3 centro, float radio)
  {
    if (!AsegurarBoundsCullingCamino(conexion))
    {
      return true;
    }

    float xCercano = Mathf.Clamp(centro.x, conexion.boundsCullingMin.x, conexion.boundsCullingMax.x);
    float zCercano = Mathf.Clamp(centro.z, conexion.boundsCullingMin.y, conexion.boundsCullingMax.y);
    float dx = centro.x - xCercano;
    float dz = centro.z - zCercano;
    return dx * dx + dz * dz <= radio * radio;
  }

  bool AsegurarBoundsCullingCamino(CaminoConexion conexion)
  {
    if (conexion == null || conexion.linea == null)
    {
      return false;
    }
    if (conexion.boundsCullingInicializados)
    {
      return true;
    }

    LineRenderer lr = conexion.lineRendererCulling;
    if (lr == null)
    {
      lr = conexion.linea.GetComponent<LineRenderer>();
      conexion.lineRendererCulling = lr;
    }
    if (lr == null || lr.positionCount < 2)
    {
      return false;
    }

    float minX = float.PositiveInfinity;
    float minZ = float.PositiveInfinity;
    float maxX = float.NegativeInfinity;
    float maxZ = float.NegativeInfinity;
    for (int i = 0; i < lr.positionCount; i++)
    {
      Vector3 punto = lr.GetPosition(i);
      if (!lr.useWorldSpace)
      {
        punto = lr.transform.TransformPoint(punto);
      }

      minX = Mathf.Min(minX, punto.x);
      minZ = Mathf.Min(minZ, punto.z);
      maxX = Mathf.Max(maxX, punto.x);
      maxZ = Mathf.Max(maxZ, punto.z);
    }

    conexion.boundsCullingMin = new Vector2(minX, minZ);
    conexion.boundsCullingMax = new Vector2(maxX, maxZ);
    conexion.boundsCullingInicializados = true;
    return true;
  }

  void OcultarContinuacionesCortasPorVision()
  {
    foreach (KeyValuePair<Nodo, Transform> kvp in lineasContinuacionVisionPorDestino)
    {
      OcultarContinuacionCortaPorVisionHacia(kvp.Key);
    }
  }

  public void OcultarContinuacionCortaPorVisionHacia(Nodo destino)
  {
    if (destino == null
        || !lineasContinuacionVisionPorDestino.TryGetValue(destino, out Transform linea)
        || linea == null
        || !linea.gameObject.activeSelf)
    {
      return;
    }

    CancelarFadeVisionLinea(linea);
    linea.gameObject.SetActive(false);
  }

  void DestruirContinuacionesCortasPorVision()
  {
    var destruir = new List<GameObject>();
    foreach (Transform child in transform)
    {
      if (child.name.Contains(NombreLineaContinuacionVision) || child.name.Contains(NombreLineaRecortadaVision))
      {
        destruir.Add(child.gameObject);
      }
    }

    for (int i = 0; i < destruir.Count; i++)
    {
      Destroy(destruir[i]);
    }
  }

  void RevelarNodosFuturosIniciales(int profundidad)
  {
    if (profundidad <= 0 || DestinosPosibles == null || DestinosPosibles.Count == 0)
    {
      return;
    }

    HashSet<Nodo> visitados = new HashSet<Nodo>();
    RevelarNodosFuturosInicialesRecursivo(this, profundidad, visitados);
  }

  static void RevelarNodosFuturosInicialesRecursivo(Nodo origen, int profundidadRestante, HashSet<Nodo> visitados)
  {
    if (origen == null || profundidadRestante <= 0)
    {
      return;
    }

    foreach (Nodo destino in origen.DestinosPosibles)
    {
      if (destino == null || !visitados.Add(destino))
      {
        continue;
      }

      origen.MostrarCaminoPorVisionHacia(destino);
      if (origen.posXNodo == 0 && origen.posYNodo == 0 && destino.posXNodo == 1)
      {
        if (origen.scMapaManager != null && !origen.scMapaManager.NodoDentroDeVision(destino))
        {
          destino.RevelarComoMisterioso();
        }
        else
        {
          destino.Revelar(false, false);
        }
      }
      else if (CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial())
      {
        destino.ForzarVisibleSinRevelarEspecial();
      }
      RevelarNodosFuturosInicialesRecursivo(destino, profundidadRestante - 1, visitados);
    }
  }

  public void MostrarCaminoPorVisionHacia(Nodo destino)
  {
    if (destino == null)
    {
      return;
    }

    Transform linea = ObtenerConexionHacia(destino)?.linea;
    if (linea != null)
    {
      MostrarLineaPorVision(linea, destino);
      return;
    }

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("LineaCaminos")) continue;

      Nodo nodoDestino = ObtenerDestinoSegunTransformLinea(child);
      if (nodoDestino == destino)
      {
        MostrarLineaPorVision(child, destino);
        return;
      }
    }
  }

  public bool TieneCaminoVisiblePorVisionHacia(Nodo destino)
  {
    if (destino == null)
    {
      return false;
    }

    Transform linea = ObtenerConexionHacia(destino)?.linea;
    if (linea != null)
    {
      return linea.gameObject.activeSelf || lineasPendientesVision.Contains(linea);
    }

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("LineaCaminos"))
      {
        continue;
      }

      if (ObtenerDestinoSegunTransformLinea(child) == destino)
      {
        return child.gameObject.activeSelf || lineasPendientesVision.Contains(child);
      }
    }

    return false;
  }

  public bool EstaCaminoReveladoPorVision(CaminoConexion conexion)
  {
    Transform linea = conexion?.linea;
    return linea != null && (lineasReveladas.Contains(linea) || lineasPendientesVision.Contains(linea));
  }

  public void RestaurarCaminoReveladoPorVisionHacia(Nodo destino)
  {
    if (destino == null)
    {
      return;
    }

    Transform linea = ObtenerConexionHacia(destino)?.linea;
    if (linea == null)
    {
      return;
    }

    CancelarFadeVisionLinea(linea);
    lineasReveladas.Add(linea);
    lineasConFadeVisionAplicado.Add(linea);
    linea.gameObject.SetActive(true);
    RestaurarAlphaTransform(linea);
    OcultarDecoracionSobreCamino(linea);
  }

  public void MostrarContinuacionCortaPorVisionHacia(Nodo destino)
  {
    if (destino == null || linePrefab == null)
    {
      return;
    }

    CaminoConexion conexion = ObtenerConexionHacia(destino);
    if (conexion != null && conexion.EsAtajoSubterraneo)
    {
      return;
    }

    Transform lineaOriginal = conexion?.linea;
    if (lineaOriginal == null)
    {
      foreach (Transform child in transform)
      {
        if (!child.name.Contains("LineaCaminos"))
        {
          continue;
        }

        if (ObtenerDestinoSegunTransformLinea(child) == destino)
        {
          lineaOriginal = child;
          break;
        }
      }
    }

    if (lineaOriginal == null)
    {
      return;
    }

    LineRenderer lrOriginal = lineaOriginal.GetComponent<LineRenderer>();
    if (lrOriginal == null || lrOriginal.positionCount < 2)
    {
      return;
    }

    if (!lineasContinuacionVisionPorDestino.TryGetValue(destino, out Transform lineaContinuacion) || lineaContinuacion == null)
    {
      GameObject lineaContinuacionGO = Instantiate(linePrefab, transform);
      lineaContinuacionGO.name = NombreLineaContinuacionVision;
      lineaContinuacion = lineaContinuacionGO.transform;
      lineasContinuacionVisionPorDestino[destino] = lineaContinuacion;
      continuacionesVisionConfiguradas.Remove(destino);
    }

    if (!continuacionesVisionConfiguradas.Contains(destino))
    {
      ConfigurarContinuacionCortaPorVision(lineaContinuacion, lrOriginal);
      continuacionesVisionConfiguradas.Add(destino);
    }

    MostrarLineaPorVision(lineaContinuacion, destino);
  }

  void ConfigurarContinuacionCortaPorVision(Transform lineaContinuacion, LineRenderer lineaOriginal)
  {
    if (lineaContinuacion == null || lineaOriginal == null)
    {
      return;
    }

    LineRenderer lrContinuacion = lineaContinuacion.GetComponent<LineRenderer>();
    if (lrContinuacion == null)
    {
      return;
    }

    int cantidadOriginal = lineaOriginal.positionCount;
    if (cantidadOriginal < 2)
    {
      lineaContinuacion.gameObject.SetActive(false);
      return;
    }

    float indiceFinalF = Mathf.Clamp((cantidadOriginal - 1) * TramoContinuacionVisionVisible, 1f, cantidadOriginal - 1);
    int indiceFinalEntero = Mathf.Clamp(Mathf.FloorToInt(indiceFinalF), 1, cantidadOriginal - 1);
    float tSegmentoFinal = Mathf.Clamp01(indiceFinalF - indiceFinalEntero);

    List<Vector3> puntos = new List<Vector3>(indiceFinalEntero + 2);
    for (int i = 0; i <= indiceFinalEntero; i++)
    {
      puntos.Add(lineaOriginal.GetPosition(i));
    }

    if (indiceFinalEntero < cantidadOriginal - 1)
    {
      Vector3 puntoInterpolado = Vector3.Lerp(lineaOriginal.GetPosition(indiceFinalEntero), lineaOriginal.GetPosition(indiceFinalEntero + 1), tSegmentoFinal);
      if (!CoincidePosicionCamino(puntos[puntos.Count - 1], puntoInterpolado))
      {
        puntos.Add(puntoInterpolado);
      }
    }

    if (puntos.Count < 2)
    {
      lineaContinuacion.gameObject.SetActive(false);
      return;
    }

    lrContinuacion.useWorldSpace = true;
    lrContinuacion.positionCount = puntos.Count;
    lrContinuacion.SetPositions(puntos.ToArray());

    SetMaterialCamino(lineaContinuacion, ObtenerMaterialCaminoHintVisual());
    AplicarAnchoContinuacionVision(lineaContinuacion, lineaOriginal.transform);
    CaminoMesh caminoHint = lineaContinuacion.GetComponent<CaminoMesh>();
    if (caminoHint != null) caminoHint.SetVisibleParaDecoracion(false);
  }

  void AplicarAnchoContinuacionVision(Transform lineaContinuacion, Transform lineaOriginal = null)
  {
    if (lineaContinuacion == null)
    {
      return;
    }

    LineRenderer lr = lineaContinuacion.GetComponent<LineRenderer>();
    if (lr != null)
    {
      lr.startWidth = 0f;
      lr.endWidth = 0f;
    }

    CaminoMesh caminoMesh = lineaContinuacion.GetComponent<CaminoMesh>();
    if (caminoMesh == null)
    {
      caminoMesh = lineaContinuacion.gameObject.AddComponent<CaminoMesh>();
    }

    float anchoBase = ObtenerAnchoVisualCamino(false);
    CaminoMesh caminoOriginal = lineaOriginal != null ? lineaOriginal.GetComponent<CaminoMesh>() : null;
    if (caminoOriginal != null)
    {
      anchoBase = caminoOriginal.GetWidth();
    }

    caminoMesh.SetWidth(anchoBase * MultiplicadorAnchoContinuacionVision);
    caminoMesh.SetYOffset(Mathf.Max(CaminoYOffsetMallaMinimo, lineHeightOffset));
    caminoMesh.RebuildFromLine();
  }

  void MostrarLineaPorVision(Transform linea, Nodo destino = null)
  {
    if (linea == null)
    {
      return;
    }

    bool esContinuacionVision = linea.name.Contains(NombreLineaContinuacionVision);
    if (!esContinuacionVision)
    {
      lineasReveladas.Add(linea);
    }

    bool aplicarFade = DebeAplicarFadeVisionLinea(linea, destino);
    lineasPendientesVision.Add(linea);

    if (!aplicarFade)
    {
      linea.gameObject.SetActive(true);
      RestaurarAlphaTransform(linea);
      lineasConFadeVisionAplicado.Add(linea);
      lineasPendientesVision.Remove(linea);
    }
    else if (!rutinasFadeVisionLineas.ContainsKey(linea))
    {
      linea.gameObject.SetActive(false);
      rutinasFadeVisionLineas[linea] = StartCoroutine(FadeInLineaVision(linea, CalcularRetrasoFadeVision(destino), DuracionFadeVisionCamino));
    }

    OcultarDecoracionSobreCamino(linea);
  }

  public void MostrarCaminoRecortadoPorVisionHacia(Nodo destino, Vector3 centro, float radio)
  {
    CaminoConexion conexion = ObtenerConexionHacia(destino);
    Transform lineaOriginal = conexion?.linea;
    if (destino == null || lineaOriginal == null || radio <= 0f || linePrefab == null)
    {
      return;
    }

    LineRenderer lrOriginal = lineaOriginal.GetComponent<LineRenderer>();
    if (lrOriginal == null || lrOriginal.positionCount < 2)
    {
      return;
    }

    List<List<Vector3>> segmentos = RecortarPolilineaContraCirculo(lrOriginal, centro, radio);
    if (!lineasRecortadasVisionPorDestino.TryGetValue(destino, out List<Transform> pool))
    {
      pool = new List<Transform>();
      lineasRecortadasVisionPorDestino[destino] = pool;
    }

    for (int i = 0; i < segmentos.Count; i++)
    {
      while (pool.Count <= i)
      {
        GameObject lineaGO = Instantiate(linePrefab, transform);
        lineaGO.name = NombreLineaRecortadaVision;
        pool.Add(lineaGO.transform);
      }

      ConfigurarLineaRecortada(pool[i], lineaOriginal, conexion, segmentos[i]);
    }

    for (int i = segmentos.Count; i < pool.Count; i++)
    {
      if (pool[i] != null) pool[i].gameObject.SetActive(false);
    }
  }

  public void SincronizarMaterialCaminosRecortados()
  {
    foreach (KeyValuePair<Nodo, List<Transform>> kvp in lineasRecortadasVisionPorDestino)
    {
      CaminoConexion conexion = ObtenerConexionHacia(kvp.Key);
      if (conexion == null) continue;
      Material material = ResolverMaterialCamino(conexion, conexion.estadoVisual, false);
      for (int i = 0; i < kvp.Value.Count; i++)
      {
        if (kvp.Value[i] != null) SetMaterialCamino(kvp.Value[i], material);
      }
    }
  }

  void ConfigurarLineaRecortada(Transform lineaRecortada, Transform lineaOriginal, CaminoConexion conexion, List<Vector3> puntos)
  {
    if (lineaRecortada == null || puntos == null || puntos.Count < 2) return;
    LineRenderer lr = lineaRecortada.GetComponent<LineRenderer>();
    if (lr == null) return;

    lr.useWorldSpace = true;
    lr.positionCount = puntos.Count;
    lr.SetPositions(puntos.ToArray());
    SetMaterialCamino(lineaRecortada, ResolverMaterialCamino(conexion, conexion.estadoVisual, false));

    CaminoMesh mesh = lineaRecortada.GetComponent<CaminoMesh>();
    if (mesh == null) mesh = lineaRecortada.gameObject.AddComponent<CaminoMesh>();
    CaminoMesh meshOriginal = lineaOriginal.GetComponent<CaminoMesh>();
    mesh.SetWidth(meshOriginal != null ? meshOriginal.GetWidth() : ObtenerAnchoVisualCamino(false));
    mesh.SetYOffset(Mathf.Max(CaminoYOffsetMallaMinimo, lineHeightOffset));
    mesh.RebuildFromLine();
    lineaRecortada.gameObject.SetActive(true);
    RestaurarAlphaTransform(lineaRecortada);
    OcultarDecoracionSobreCamino(lineaRecortada);
  }

  List<List<Vector3>> RecortarPolilineaContraCirculo(LineRenderer linea, Vector3 centro, float radio)
  {
    List<List<Vector3>> resultado = new List<List<Vector3>>();
    List<Vector3> actual = null;
    bool usaMundo = linea.useWorldSpace;

    for (int i = 0; i < linea.positionCount - 1; i++)
    {
      Vector3 p0 = linea.GetPosition(i);
      Vector3 p1 = linea.GetPosition(i + 1);
      if (!usaMundo)
      {
        p0 = linea.transform.TransformPoint(p0);
        p1 = linea.transform.TransformPoint(p1);
      }

      if (!ObtenerIntervaloSegmentoDentroCirculo(p0, p1, centro, radio, out float desde, out float hasta))
      {
        actual = null;
        continue;
      }

      Vector3 inicio = Vector3.Lerp(p0, p1, desde);
      Vector3 fin = Vector3.Lerp(p0, p1, hasta);
      if (actual == null || actual.Count == 0 || !CoincidePosicionCamino(actual[actual.Count - 1], inicio))
      {
        actual = new List<Vector3>();
        resultado.Add(actual);
        actual.Add(inicio);
      }

      if (!CoincidePosicionCamino(actual[actual.Count - 1], fin)) actual.Add(fin);
      if (hasta < 0.9999f) actual = null;
    }

    resultado.RemoveAll(segmento => segmento == null || segmento.Count < 2);
    return resultado;
  }

  static bool ObtenerIntervaloSegmentoDentroCirculo(
    Vector3 p0,
    Vector3 p1,
    Vector3 centro,
    float radio,
    out float desde,
    out float hasta)
  {
    float dx = p1.x - p0.x;
    float dz = p1.z - p0.z;
    float fx = p0.x - centro.x;
    float fz = p0.z - centro.z;
    float a = dx * dx + dz * dz;
    float c = fx * fx + fz * fz - radio * radio;
    desde = 0f;
    hasta = 1f;

    if (a <= 0.000001f) return c <= 0f;
    float b = 2f * (fx * dx + fz * dz);
    float discriminante = b * b - 4f * a * c;
    if (discriminante < 0f) return c <= 0f;

    float raiz = Mathf.Sqrt(discriminante);
    float t0 = (-b - raiz) / (2f * a);
    float t1 = (-b + raiz) / (2f * a);
    desde = Mathf.Max(0f, Mathf.Min(t0, t1));
    hasta = Mathf.Min(1f, Mathf.Max(t0, t1));
    return hasta >= desde && hasta >= 0f && desde <= 1f;
  }

  void OcultarDecoracionSobreCamino(Transform linea, bool forzar = false)
  {
    if (linea == null)
    {
      return;
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    if (mapDecorator == null)
    {
      return;
    }

    LineRenderer lr = linea.GetComponent<LineRenderer>();
    if (lr == null)
    {
      return;
    }

    mapDecorator.OcultarDecoracionRemovibleSobreCamino(lr, forzar);
  }

  public bool EsBatallaNormalOElite() => tipoNodo == 1 || tipoNodo == 8;

  public void RegistrarFaccionScoutRevelada(string factionId, string factionName)
  {
    faccionScoutReveladaId = factionId ?? "";
    faccionScoutReveladaNombre = factionName ?? "";
  }

  public bool TieneFaccionScoutRevelada()
  {
    return !string.IsNullOrEmpty(faccionScoutReveladaId);
  }

  public string ObtenerFaccionScoutReveladaId()
  {
    return faccionScoutReveladaId;
  }

  public string ObtenerFaccionScoutReveladaNombre()
  {
    return faccionScoutReveladaNombre;
  }

  public void PosicionarObjetoEnNodo(GameObject go)
  {
    if (go == null)
    {
      return;
    }

    go.transform.position = transform.position;
  }

  private void OnMouseDown()
  {
    if (DebeIgnorarEventosOnMousePorRaycastManual())
    {
      return;
    }

    ProcesarClickIzquierdoDesdeRaycast();
  }

  CaminoConexion ConexionParaClick(CaminoConexion atajo)
  {
    var origen = scMapaManager != null ? scMapaManager.nodoActual : null;
    var camino = origen != null ? origen.ObtenerConexionHacia(this) : null;
    if (camino == null) return null;
    if (!camino.EsAtajoSubterraneo) return atajo == null ? camino : null;
    // Nunca deducir el uso del túnel por el nodo. Exigir el acceso vigente bajo el puntero.
    return camino == atajo && EsAtajoSubterraneoVigente(camino) && camino.linea != null ? camino : null;
  }

  public void ProcesarClickIzquierdoDesdeRaycast(CaminoConexion atajo = null)
  {
    CaminoConexion conexionSeleccionada = ConexionParaClick(atajo);
    if (conexionSeleccionada == null || DebeIgnorarInputMouseNodo(porCueva: atajo != null))
      return;

    TutorialDirector tutorialNuevo = TutorialDirector.Instance;
    bool tutorialNuevoActivo = tutorialNuevo != null && tutorialNuevo.IsRunning;
    var tm = CampaignManager.Instance != null ? CampaignManager.Instance.scTutorialManager : null;
    if (!tutorialNuevoActivo && tm != null && tm.tutorialActivo)
    {
      // permitir interacción solo en los pasos 2, 11, 17, 21 durante el tutorial
      if (!(tm.pasoActual == 2 || tm.pasoActual == 11 || tm.pasoActual == 17 || tm.pasoActual == 21|| tm.pasoActual == 30))
        return;
    }

    if (!EntradaPuntero.GetMouseButtonDown(0) && !EntradaPuntero.GetMouseButton(0))
    {
      return;
    }

    if (CampaignManager.Instance != null && !CampaignManager.Instance.IntentarIniciarViajeDesdeNodoActual())
    {
      return;
    }

    if (!tutorialNuevoActivo && tm != null && tm.tutorialActivo)
    {
      if (tm.pasoActual == 2)
        tm.cerrarPasoEspecifico(2);

      if (tm.pasoActual == 11 || tm.pasoActual == 17 || tm.pasoActual == 21 || tm.pasoActual == 30)
        tm.SiguientePaso();
    }

    CampaignManager.Instance.AutoguardarViaje("viaje-salida");
    CampaignManager.Instance.MoviendoCaravana = true;
    LimpiarPulsosMovimientoNodos();
    RuntimeAnalytics.TrackDesign(
      "campaign",
      "node",
      "selected",
      RuntimeAnalytics.SanitizeToken("type_" + tipoNodo));
    TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignNodeSelected, gameObject)
      .Add("nodeId", ObtenerTutorialTargetId())
      .Add("type", tipoNodo)
      .Add("x", posXNodo)
      .Add("y", posYNodo));
    MoverJugadorANodo(scMapaManager.nodoActual, this);

    if (!tutorialNuevoActivo && CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 7)
      CampaignManager.Instance.scTutorialManager.SiguientePaso();

    if (conexionSeleccionada.EsAtajoSubterraneo)
    {
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Al viajar por el atajo subterráneo, la moral de la caravana disminuye. -5 Esperanza"));
      CampaignManager.Instance.CambiarEsperanzaActual(-5);
    }
  }

  private void OnMouseOver()
  {
    if (DebeIgnorarEventosOnMousePorRaycastManual())
    {
      return;
    }

    ProcesarClickDerechoDesdeRaycast();
  }

  public void ProcesarClickDerechoDesdeRaycast()
  {
    if (!EntradaPuntero.GetMouseButtonDown(1))
    {
      return;
    }

    if (DebeIgnorarInputMouseNodo(true))
    {
      return;
    }

    CampaignManager.Instance.IntentarEnviarExploradores(this);
  }

  bool DebeIgnorarEventosOnMousePorRaycastManual()
  {
    return CampaignManager.Instance != null && CampaignManager.Instance.UsaRaycastManualNodosCampania;
  }

  bool DebeIgnorarInputMouseNodo(bool esEnvioExploradores = false, bool porCueva = false)
  {
    // La boca descubierta puede seguir visible aunque la niebla oculte el nodo.
    if ((!porCueva && (!visiblePorVision || EsDescubiertoRemoto())) || CampaignManager.Instance == null)
    {
      return true;
    }

    AsentamientoManager asentamientoManager = CampaignManager.Instance.ObtenerAsentamientoManager();
    if (asentamientoManager != null && asentamientoManager.TieneInteraccionActiva)
    {
      return true;
    }

    TutorialDirector tutorialNuevo = TutorialDirector.Instance;
    TutorialStep pasoTutorialNuevo = tutorialNuevo != null ? tutorialNuevo.CurrentStep : null;
    if (tutorialNuevo != null && tutorialNuevo.IsRunning && pasoTutorialNuevo != null && pasoTutorialNuevo.id == "postbatalla2")
    {
      return true;
    }

    if (tutorialNuevo != null && tutorialNuevo.IsRunning && !esEnvioExploradores && DebeBloquearViajeEnPasoTutorial(pasoTutorialNuevo))
    {
      return true;
    }

    if (tutorialNuevo != null && tutorialNuevo.IsRunning && !tutorialNuevo.AllowsInput(ObtenerTutorialTargetId()))
    {
      return !(esEnvioExploradores && DebePermitirEnvioExploradoresTutorial(pasoTutorialNuevo));
    }

    // TutorialManager legacy deshabilitado: no debe seguir filtrando input de nodos.
    // var tm = CampaignManager.Instance.scTutorialManager;
    // if (tm != null && tm.tutorialActivo)
    // {
    //   // Permitir interaccion solo en los pasos de mapa durante el tutorial.
    //   bool permitirExploradoresTutorial = esEnvioExploradores && tm.pasoActual == 20 && EsClaroMisteriosoTutorial();
    //   if (!(permitirExploradoresTutorial || tm.pasoActual == 2 || tm.pasoActual == 11 || tm.pasoActual == 17 || tm.pasoActual == 21 || tm.pasoActual == 30))
    //     return true;
    // }

    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
    {
      bool tooltipActivo = TooltipNodos.Instance != null &&
                           TooltipNodos.Instance.tooltipObject != null &&
                           TooltipNodos.Instance.tooltipObject.activeInHierarchy;
      bool permitirExploradoresSobreUI = esEnvioExploradores && EsClaroMisteriosoTutorial();
      bool permitirNodoTutorialSobreUI = !esEnvioExploradores && DebePermitirClickNodoTutorialSobreUI(pasoTutorialNuevo);
      if (!tooltipActivo && !permitirExploradoresSobreUI && !permitirNodoTutorialSobreUI)
        return true;
    }

    return false;
  }

  bool DebePermitirClickNodoTutorialSobreUI(TutorialStep pasoTutorial)
  {
    if (pasoTutorial == null || !EsPasoInteraccionNodoTutorial(pasoTutorial))
    {
      return false;
    }

    return string.Equals(pasoTutorial.targetId, ObtenerTutorialTargetId(), System.StringComparison.OrdinalIgnoreCase);
  }

  static bool EsPasoInteraccionNodoTutorial(TutorialStep pasoTutorial)
  {
    if (pasoTutorial == null || !EsTargetNodoTutorialCampania(pasoTutorial.targetId))
    {
      return false;
    }

    if (pasoTutorial.id == "Exploracion2" || pasoTutorial.id == "exploracion2")
    {
      return true;
    }

    if (pasoTutorial.advanceMode != TutorialAdvanceMode.Event || pasoTutorial.advanceConditions == null)
    {
      return false;
    }

    for (int i = 0; i < pasoTutorial.advanceConditions.Count; i++)
    {
      TutorialCondition condition = pasoTutorial.advanceConditions[i];
      if (condition != null && EsEventoInteraccionNodoTutorial(condition.eventId))
      {
        return true;
      }
    }

    return false;
  }

  static bool EsTargetNodoTutorialCampania(string targetId)
  {
    return !string.IsNullOrEmpty(targetId)
      && (targetId.StartsWith("tut_nodo", System.StringComparison.OrdinalIgnoreCase)
        || targetId.StartsWith("tuto_nodo", System.StringComparison.OrdinalIgnoreCase));
  }

  static bool EsEventoInteraccionNodoTutorial(string eventId)
  {
    return eventId == TutorialEventNames.CampaignNodeSelected
      || eventId == TutorialEventNames.CampaignNodeArrived
      || eventId == TutorialEventNames.CampaignResourceNodeContinued
      || eventId == TutorialEventNames.CampaignTutorialAshesContinued
      || eventId == TutorialEventNames.CampaignMissingPeopleEventContinued
      || eventId == TutorialEventNames.CampaignRestNodeContinued
      || eventId == TutorialEventNames.CampaignRestRandomEventContinued
      || eventId == TutorialEventNames.CampaignScoutsExplorationCompleted;
  }

  bool DebeBloquearViajeEnPasoTutorial(TutorialStep pasoTutorial)
  {
    if (pasoTutorial == null)
    {
      return false;
    }

    if (pasoTutorial.id == "Exploracion2" || pasoTutorial.id == "exploracion2")
    {
      return EsClaroMisteriosoTutorial();
    }

    return pasoTutorial.id == "Fatiga2"
      || pasoTutorial.id == "fatiga2"
      || pasoTutorial.id == "Descanso1"
      || pasoTutorial.id == "descanso1"
      || pasoTutorial.id == "Clima1"
      || pasoTutorial.id == "clima1";
  }

  public string ObtenerTutorialTargetId()
  {
    TutorialTarget target = GetComponent<TutorialTarget>();
    if (target != null && !string.IsNullOrEmpty(target.targetId))
    {
      return target.targetId;
    }

    return "nodo_" + posXNodo + "_" + posYNodo;
  }

  bool DebePermitirEnvioExploradoresTutorial(TutorialStep pasoTutorial)
  {
    if (pasoTutorial == null || !EsClaroMisteriosoTutorial())
    {
      return false;
    }

    if (pasoTutorial.id == "Exploracion2" || pasoTutorial.id == "exploracion2")
    {
      return true;
    }

    if (!string.IsNullOrEmpty(pasoTutorial.targetId) && pasoTutorial.targetId.StartsWith("tuto_nodoclaromist"))
    {
      return true;
    }

    if (pasoTutorial.advanceConditions == null)
    {
      return false;
    }

    for (int i = 0; i < pasoTutorial.advanceConditions.Count; i++)
    {
      TutorialCondition condition = pasoTutorial.advanceConditions[i];
      if (condition != null && condition.eventId == TutorialEventNames.CampaignScoutsExplorationCompleted)
      {
        return true;
      }
    }

    return false;
  }

  bool EsClaroMisteriosoTutorial()
  {
    return CampaignManager.Instance != null
      && CampaignManager.Instance.scTutorialManager != null
      && CampaignManager.Instance.scTutorialManager.EsClaroMisteriosoTutorial(this);
  }

  bool DebeMantenerMisteriosoHastaExpedicion()
  {
    return EsClaroMisteriosoTutorial()
      && !revelandoPorExpedicionTutorial
      && !reveladoPorExpedicionTutorial;
  }

  bool EsNodoInicialSinMisterio()
  {
    return posXNodo == 1;
  }


  public void MoverJugadorANodo(Nodo nodoOrigen, Nodo nodoDestino)
  {
    CaminoConexion conexion = nodoOrigen != null ? nodoOrigen.ObtenerConexionHacia(nodoDestino) : null;
    if (nodoDestino == null || conexion == null)
    {
      Debug.LogWarning("Nodo destino no vélido o no está en la lista de destinos posibles.");
      return;
    }

    velocidadMovimiento = CampaignManager.Instance.ObtenerVelocidadViajeUnidadesPorHora(
      conexion,
      CampaignManager.Instance.ObtenerHoraActual(),
      true);

    Transform lineaTransform = conexion.linea;

    if (lineaTransform == null)
    {
      Debug.LogWarning("No se encontró la línea correspondiente entre los nodos.");
      return;
    }

    bool viajeSubterraneo = conexion.EsAtajoSubterraneo;

    vieneDeNodo = nodoOrigen;
    conexionLlegada = conexion;
    CampaignManager.Instance.ViajeIniciado(conexion);

    if (scMapaManager != null && scMapaManager.goCaravana != null)
    {
      var girarCaravana = scMapaManager.goCaravana.GetComponent<GirarCaravana>();
      if (girarCaravana != null)
        girarCaravana.CambiarSpriteSegunRuta(nodoOrigen, nodoDestino);
    }

   /* StartCoroutine(MoverAloLargoDeLaCurva(0.0f, true, scMapaManager.goCaravana, lineaTransform.GetComponent<LineRenderer>(), 1.5f));
    StartCoroutine(MoverAloLargoDeLaCurva(0.35f, false, scMapaManager.goCaravanafollower1, lineaTransform.GetComponent<LineRenderer>(), 1.3f));
    StartCoroutine(MoverAloLargoDeLaCurva(0.5f, false, scMapaManager.goCaravanafollower2, lineaTransform.GetComponent<LineRenderer>(), 1.15f));
    StartCoroutine(MoverAloLargoDeLaCurva(0.75f, false, scMapaManager.goCaravanafollower3, lineaTransform.GetComponent<LineRenderer>(), 1.0f));
    StartCoroutine(MoverAloLargoDeLaCurva(1.0f, false, scMapaManager.goCaravanafollower4, lineaTransform.GetComponent<LineRenderer>(), 0.95f));
    StartCoroutine(MoverAloLargoDeLaCurva(1.15f, false, scMapaManager.goCaravanafollower5, lineaTransform.GetComponent<LineRenderer>(), 0.85f));
    StartCoroutine(MoverAloLargoDeLaCurva(1.25f, false, scMapaManager.goCaravanafollower6, lineaTransform.GetComponent<LineRenderer>(), 0.8f));
*/
    StartCoroutine(MoverConvoyEnLinea(lineaTransform.GetComponent<LineRenderer>(), viajeSubterraneo));
  }

  public bool ReanudarViajeDesdeGuardado(Nodo nodoOrigen, float progresoNormalizado)
  {
    AsegurarMapaManagerRuntime();
    CaminoConexion conexion = nodoOrigen != null ? nodoOrigen.ObtenerConexionHacia(this) : null;
    LineRenderer linea = conexion != null && conexion.linea != null
      ? conexion.linea.GetComponent<LineRenderer>()
      : null;
    if (nodoOrigen == null || conexion == null || linea == null || scMapaManager == null || scMapaManager.goCaravana == null)
    {
      return false;
    }

    vieneDeNodo = nodoOrigen;
    conexionLlegada = conexion;
    velocidadMovimiento = CampaignManager.Instance != null
      ? CampaignManager.Instance.ObtenerVelocidadViajeUnidadesPorHora(
          conexion,
          CampaignManager.Instance.ObtenerHoraActual(),
          false)
      : velocidadMovimiento;

    PrepararConvoyParaReanudarViaje(linea, nodoOrigen, Mathf.Clamp01(progresoNormalizado));
    GirarCaravana girarCaravana = scMapaManager.goCaravana.GetComponent<GirarCaravana>();
    if (girarCaravana != null)
    {
      girarCaravana.CambiarSpriteSegunRuta(nodoOrigen, this);
    }

    StartCoroutine(MoverConvoyEnLinea(linea, conexion.EsAtajoSubterraneo,
      salidaVisualYaAnimada: progresoNormalizado > 0f, progresoAtajo: Mathf.Clamp01(progresoNormalizado)));
    return true;
  }

  private void PrepararConvoyParaReanudarViaje(LineRenderer linea, Nodo nodoOrigen, float progresoNormalizado)
  {
    if (linea == null || linea.positionCount < 2 || scMapaManager == null)
    {
      return;
    }

    List<GameObject> convoy = new List<GameObject>
    {
      scMapaManager.goCaravana,
      scMapaManager.goCaravanafollower1,
      scMapaManager.goCaravanafollower2,
      scMapaManager.goCaravanafollower3,
      scMapaManager.goCaravanafollower4,
      scMapaManager.goCaravanafollower5,
      scMapaManager.goCaravanafollower6
    };
    convoy.RemoveAll(go => go == null);
    if (convoy.Count == 0)
    {
      return;
    }

    Vector3[] puntos = new Vector3[linea.positionCount];
    for (int i = 0; i < linea.positionCount; i++)
    {
      Vector3 punto = linea.GetPosition(i);
      puntos[i] = linea.useWorldSpace ? punto : linea.transform.TransformPoint(punto);
    }
    AjustarExtremosTrayectoConvoy(puntos, nodoOrigen.transform.position, transform.position, 0.18f);

    float[] segmentos = new float[puntos.Length - 1];
    float[] acumuladas = new float[puntos.Length];
    for (int i = 0; i < segmentos.Length; i++)
    {
      segmentos[i] = Vector3.Distance(puntos[i], puntos[i + 1]);
      acumuladas[i + 1] = acumuladas[i] + segmentos[i];
    }

    float distanciaLider = acumuladas[acumuladas.Length - 1] * progresoNormalizado;
    float separacion = Mathf.Max(0.0001f, gapDist);
    for (int i = 0; i < convoy.Count; i++)
    {
      float distancia = Mathf.Max(0f, distanciaLider - separacion * i);
      convoy[i].transform.position = PointAtDistance(puntos, segmentos, acumuladas, distancia);
    }
  }

  /* private IEnumerator MoverAloLargoDeLaCurva(float delay, bool esLaLider, GameObject caravana, LineRenderer lineRenderer, float velRotacion)
  {
    if (caravana == null) yield break;

    GameObject caravanarotacion = esLaLider ? caravana.transform.GetChild(4).gameObject : caravana.transform.GetChild(0).gameObject;

    int resolution = lineRenderer.positionCount;

    Vector3 inicio = lineRenderer.GetPosition(0);
    Vector3 fin = lineRenderer.GetPosition(resolution - 1);
    Vector3 dirAvance = (fin - inicio).normalized;

    // Ajustes
    float velocidadRotacion = velRotacion;                 // más alto = gira más rápido
    float lookAhead = Mathf.Max(0.01f, 2f / Mathf.Max(2, resolution)); // cuánto "mira" hacia adelante en la curva

    // --- Rotación durante el delay (no mover aún) ---
    float elapsed = 0f;
    while (elapsed < delay)
    {
      float tFuture = Mathf.Clamp01(0f + lookAhead);
      Vector3 posFutura = CalcularPosicionEnCurva(lineRenderer, tFuture);

      Vector3 forward = (posFutura - caravanarotacion.transform.position);
      forward.y = 0f;
      if (forward.sqrMagnitude > 0.000001f)
      {
        Quaternion rotObjetivo = Quaternion.LookRotation(forward.normalized, Vector3.up);
        float k = 1f - Mathf.Exp(-velocidadRotacion * Time.deltaTime);
        caravanarotacion.transform.rotation = Quaternion.Slerp(caravanarotacion.transform.rotation, rotObjetivo, k);
      }

      elapsed += Time.deltaTime;
      yield return null;
    }

  // Comienza el movimiento
float t = 0f;
Vector3 ultima = caravana.transform.position;

// Cuánto del recorrido usás para acelerar y frenar (0.15 = 15%)
const float ramp = 0.35f;

while (t < 1f)
{
  float tNorm = Mathf.Clamp01(t);

  // Factor de velocidad: acelera al inicio y frena al final
  float inF  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tNorm / ramp));
  float outF = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - tNorm) / ramp));

  float speedFactor = inF * outF;

  // Piso para que no se quede "cerquita" eternamente
  speedFactor = Mathf.Max(0.03f, speedFactor);

  // Avance de t (acá va el suavizado)
  t += Time.deltaTime * velocidadMovimiento / resolution * speedFactor;

  // Snap final
  if (t >= 0.999f) t = 1f;

  float tClamped = Mathf.Clamp01(t);

  // Posición SIEMPRE con tClamped (monótono)
  Vector3 nuevaPosicion = CalcularPosicionEnCurva(lineRenderer, tClamped);

  Vector3 delta = nuevaPosicion - ultima;
  if (Vector3.Dot(delta, dirAvance) < 0f)
    nuevaPosicion = ultima;

  // Rotación siguiendo la curva (lookahead también con tClamped)
  float tFuturo = Mathf.Clamp01(tClamped + lookAhead);
  Vector3 posFutura = CalcularPosicionEnCurva(lineRenderer, tFuturo);

  Vector3 forward = (posFutura - nuevaPosicion);
  forward.y = 0f;

  if (forward.sqrMagnitude > 0.000001f)
  {
    Quaternion rotObjetivo = Quaternion.LookRotation(forward.normalized, Vector3.up);
    float k = 1f - Mathf.Exp(-velocidadRotacion * Time.deltaTime);
    caravanarotacion.transform.rotation =
      Quaternion.Slerp(caravanarotacion.transform.rotation, rotObjetivo, k);
  }

  caravana.transform.position = nuevaPosicion;
  ultima = nuevaPosicion;

  yield return null;
}

caravana.transform.position = fin;
if (esLaLider)
{
  LlegoCaravana();
}
  }*/



  private Vector3 CalcularPosicionEnCurva(LineRenderer lineRenderer, float t)
  {
    t = Mathf.Clamp01(t);
    int resolution = lineRenderer.positionCount;

    int indexA = Mathf.FloorToInt(t * (resolution - 1));
    int indexB = Mathf.Clamp(indexA + 1, 0, resolution - 1);

    Vector3 posicionA = lineRenderer.GetPosition(indexA);
    Vector3 posicionB = lineRenderer.GetPosition(indexB);

    float tLocal = t * (resolution - 1) - indexA;

    return Vector3.Lerp(posicionA, posicionB, tLocal);
  }

  private MapDecorator ObtenerDecoradorMapa()
  {
    if (CampaignManager.Instance == null || CampaignManager.Instance.scAtributosZona == null)
    {
      return null;
    }

    return CampaignManager.Instance.scAtributosZona.GetComponent<MapDecorator>();
  }

  private Quaternion CalcularRotacionConvoyPorRelieve(Vector3 posActual, Vector3 posFutura, bool viajeSubterraneo)
  {
    Vector3 forward = posFutura - posActual;
    if (forward.sqrMagnitude <= 0.000001f)
    {
      return Quaternion.identity;
    }

    if (viajeSubterraneo)
    {
      forward.y = 0f;
      return forward.sqrMagnitude > 0.000001f
        ? Quaternion.LookRotation(forward.normalized, Vector3.up)
        : Quaternion.identity;
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    Vector3 up = Vector3.up;
    if (mapDecorator != null && mapDecorator.TrySampleSurface(posActual, out _, out var terrainNormal, 0f))
    {
      up = Vector3.RotateTowards(Vector3.up, terrainNormal.normalized, Mathf.Deg2Rad * 10f, 0f);
    }

    Vector3 forwardPlano = Vector3.ProjectOnPlane(forward, up);
    if (forwardPlano.sqrMagnitude <= 0.000001f)
    {
      forwardPlano = new Vector3(forward.x, 0f, forward.z);
    }

    return forwardPlano.sqrMagnitude > 0.000001f
      ? Quaternion.LookRotation(forwardPlano.normalized, up)
      : Quaternion.identity;
  }

  private float ObtenerAnchoVisualCamino(bool esCaminoDificil)
  {
    float multiplicadorZona = materialesCaminosZonaActual != null ? materialesCaminosZonaActual.multiplicadorAnchoBase : 1f;
    return lineWidth * (esCaminoDificil ? CaminoAnchoDificilMultiplicador : CaminoAnchoBaseMultiplicador) * CaminoAnchoGlobalMultiplicador * multiplicadorZona;
  }

  private static float CalcularDesvioCaminoSinuoso(float t, float frecuencia, float amplitud, float caos, float fase, float semilla)
  {
    const float inicioSinuosidad = 0.22f;
    const float finSinuosidad = 0.78f;
    const float suavizadoBorde = 0.11f;

    if (t <= inicioSinuosidad || t >= finSinuosidad)
    {
      return 0f;
    }

    float tNormalizado = Mathf.InverseLerp(inicioSinuosidad, finSinuosidad, t);
    float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - inicioSinuosidad) / suavizadoBorde));
    float salida = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((finSinuosidad - t) / suavizadoBorde));
    float envolvente = entrada * salida;
    float curvaPrincipal = Mathf.Sin(tNormalizado * Mathf.PI) * Mathf.Sin(tNormalizado * Mathf.PI * 2f) * amplitud;
    float zigzagSuave = Mathf.Sin((tNormalizado * frecuencia * Mathf.PI * 2f) + fase) * (amplitud * 0.3f);
    float ruido = (Mathf.PerlinNoise(semilla, tNormalizado * 3.3f) - 0.5f) * 2f * caos;
    return (curvaPrincipal + zigzagSuave + ruido) * envolvente;
  }

  // --- Helper materiales: aplica al LR y a la malla ---
  private void SetMaterialCamino(Transform linea, Material mat)
  {
    if (linea == null)
    {
      return;
    }

    CaminoConexion conexion = ObtenerConexionSegunTransformLinea(linea);
    bool esSenderoBosque = CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null
      && CampaignManager.Instance.scAtributosZona.ID == 1 && (conexion == null || !conexion.EsAtajoSubterraneo);
    bool preservarMaterial = !esSenderoBosque && MaterialCaminoConfiguradoEnZona(conexion, linea);
    Material materialVisual = ObtenerMaterialCaminoConVision(linea, mat);
    bool recorrido = conexion != null && conexion.recorridoPorCaravana;

    var lr = linea.GetComponent<LineRenderer>();
    if (lr != null) lr.sharedMaterial = materialVisual;

    if (conexion != null && conexion.EsAtajoSubterraneo)
    {
      MarcaCaminoSubterraneo marcaSubterranea = MarcaCaminoSubterraneo.Asegurar(linea, conexion.anchoVisualBase);
      if (marcaSubterranea != null) marcaSubterranea.SetRecorrido(recorrido);
    }

    var caminoMesh = linea.GetComponent<CaminoMesh>();
    if (caminoMesh != null)
    {
      caminoMesh.SetEstadoRecorrido(recorrido);
      caminoMesh.SetMaterial(materialVisual, preservarMaterial);
    }
    else
    {
      var mr = linea.GetComponent<MeshRenderer>();
      if (mr != null) mr.sharedMaterial = materialVisual;
    }

    AjustarAnchoCaminoSegunEstado(linea);
  }

  bool MaterialCaminoConfiguradoEnZona(CaminoConexion conexion, Transform linea = null)
  {
    MaterialesCaminosZona zona = materialesCaminosZonaActual;
    if (zona == null) return false;
    if (linea != null && linea.name.Contains(NombreLineaContinuacionVision)) return zona.caminoHint != null;
    if (conexion == null) return zona.caminoOriginal != null || zona.caminoMarcado != null || zona.caminoUsado != null;
    if (conexion.estadoVisual == EstadoVisualCamino.Hint) return zona.caminoHint != null;
    if (conexion.EsAtajoSubterraneo) return zona.atajoSubterraneo != null;
    if (conexion.EsAtajoSuperficie) return zona.atajoSuperficie != null;
    if (conexion.rutaHaciaAldea) return zona.caminoAAldea != null;
    if (conexion.tipo == TipoCaminoCampania.Dificil) return zona.caminoLento != null;
    if (conexion.estadoVisual == EstadoVisualCamino.Disponible && zona.caminoMarcado != null) return true;
    if ((conexion.estadoVisual == EstadoVisualCamino.Inactivo || conexion.estadoVisual == EstadoVisualCamino.Recorrido)
        && zona.caminoUsado != null) return true;
    return zona.caminoOriginal != null;
  }

  Material ObtenerMaterialCaminoConVision(Transform linea, Material materialBase)
  {
    if (!Application.isPlaying || materialBase == null)
    {
      return materialBase;
    }

    // El hint debe poder asomarse apenas dentro de la niebla; la propia niebla
    // ya lo atenúa y evita que se lea como un camino completo.
    if (linea != null && linea.name.Contains(NombreLineaContinuacionVision))
    {
      return materialBase;
    }

    if (shaderCaminoVision == null)
    {
      shaderCaminoVision = Resources.Load<Shader>("CaminoVision");
    }

    if (shaderCaminoVision == null)
    {
      return materialBase;
    }

    CaminoConexion conexion = ObtenerConexionSegunTransformLinea(linea);
    bool recorrido = conexion != null && conexion.recorridoPorCaravana;
    string clave = materialBase.GetInstanceID() + "_Vision_" + recorrido;
    if (variantesMaterialVisionCamino.TryGetValue(clave, out Material variante)
        && variante != null)
    {
      return variante;
    }

    variante = new Material(shaderCaminoVision)
    {
      name = materialBase.name + (recorrido ? " Recorrido" : "") + " Vision (Runtime)",
      hideFlags = HideFlags.DontSave
    };
    variante.CopyPropertiesFromMaterial(materialBase);
    bool materialBaseUsabaEmision = materialBase.IsKeywordEnabled("_EMISSION")
      || (materialBase.HasProperty("_EmissionEnabled") && materialBase.GetFloat("_EmissionEnabled") > 0.5f);
    if (!materialBaseUsabaEmision && variante.HasProperty("_EmissionColor"))
    {
      variante.SetColor("_EmissionColor", Color.black);
    }
    int colaMaterialBase = materialBase.renderQueue;
    if (colaMaterialBase < 0 && materialBase.shader != null)
    {
      colaMaterialBase = materialBase.shader.renderQueue;
    }
    bool materialBaseUsabaAlpha = materialBase.IsKeywordEnabled("_ALPHATEST_ON")
      || materialBase.IsKeywordEnabled("_ALPHABLEND_ON")
      || materialBase.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON")
      || colaMaterialBase >= (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
    variante.SetFloat("_UsarAlphaCorte", materialBaseUsabaAlpha ? 1f : 0f);
    variante.SetFloat("_CaminoRecorrido", recorrido ? 1f : 0f);
    variante.SetFloat("_Mode", 1f);
    variante.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
    variante.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
    variante.SetInt("_ZWrite", 1);
    variante.SetOverrideTag("RenderType", "TransparentCutout");
    variante.DisableKeyword("_ALPHABLEND_ON");
    variante.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    variante.EnableKeyword("_ALPHATEST_ON");
    variante.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
    variantesMaterialVisionCamino[clave] = variante;
    return variante;
  }

  void AjustarAnchoCaminoSegunEstado(Transform linea)
  {
    if (linea == null)
    {
      return;
    }

    Nodo nodoOrigen = linea.parent != null ? linea.parent.GetComponent<Nodo>() : null;
    if (nodoOrigen == null)
    {
      return;
    }

    CaminoConexion conexion = nodoOrigen.ObtenerConexionSegunTransformLinea(linea);
    bool esAtajoSuperficie = conexion != null && conexion.EsAtajoSuperficie;
    bool esCaminoSubterraneo = conexion != null && conexion.EsAtajoSubterraneo;
    bool esCaminoDificil = conexion != null && conexion.tipo == TipoCaminoCampania.Dificil;
    bool esCaminoAAldea = conexion != null && conexion.rutaHaciaAldea && !esAtajoSuperficie && !esCaminoSubterraneo;

    float ancho = nodoOrigen.ObtenerAnchoVisualCamino(esCaminoDificil && !esCaminoAAldea);
    if (esCaminoAAldea)
    {
      ancho *= ObtenerMultiplicadorAnchoCaminoAAldea();
    }
    if (esAtajoSuperficie)
    {
      ancho *= CaminoAtajoSuperficieAnchoMultiplicador;
    }
    if (esCaminoSubterraneo)
    {
      ancho *= CaminoSubterraneoAnchoMultiplicador;
    }
    if (conexion != null)
    {
      conexion.anchoVisualBase = ancho;
    }

    LineRenderer lr = linea.GetComponent<LineRenderer>();
    if (lr != null)
    {
      // El LineRenderer solo define la curva; el ancho visible lo controla CaminoMesh.
      // Mantenerlo en 0 evita inflar las exclusiones de MapDecorator.
      lr.startWidth = 0f;
      lr.endWidth = 0f;
    }

    CaminoMesh caminoMesh = linea.GetComponent<CaminoMesh>();
    if (caminoMesh != null)
    {
      caminoMesh.SetWidth(ancho);
      caminoMesh.RebuildFromLine();
    }
  }

  private void PrepararMaterialAtajoSubterraneo()
  {
    if (MaterialAtajo == null || materialAtajoSubterraneoVisual != null)
    {
      return;
    }

    materialAtajoSubterraneoVisual = new Material(MaterialAtajo);

    if (materialAtajoSubterraneoVisual.HasProperty("_Color"))
    {
      Color colorBase = MaterialAtajo.color;
      Color marronSubterraneo = new Color(0.15f, 0.095f, 0.055f, colorBase.a);
      materialAtajoSubterraneoVisual.color = Color.Lerp(colorBase, marronSubterraneo, 0.85f);
    }

    if (materialAtajoSubterraneoVisual.HasProperty("_Metallic"))
      materialAtajoSubterraneoVisual.SetFloat("_Metallic", 0f);
    if (materialAtajoSubterraneoVisual.HasProperty("_Glossiness"))
      materialAtajoSubterraneoVisual.SetFloat("_Glossiness", 0f);
    if (materialAtajoSubterraneoVisual.HasProperty("_Smoothness"))
      materialAtajoSubterraneoVisual.SetFloat("_Smoothness", 0f);
    if (materialAtajoSubterraneoVisual.HasProperty("_EmissionColor"))
    {
      materialAtajoSubterraneoVisual.SetColor("_EmissionColor", Color.black);
      materialAtajoSubterraneoVisual.DisableKeyword("_EMISSION");
    }
  }

  private Material ObtenerMaterialAtajoSubterraneoVisual()
  {
    if (materialesCaminosZonaActual != null && materialesCaminosZonaActual.atajoSubterraneo != null)
    {
      return MaterialAtajo;
    }

    PrepararMaterialAtajoSubterraneo();
    return materialAtajoSubterraneoVisual != null ? materialAtajoSubterraneoVisual : MaterialAtajo;
  }

  private Material ObtenerMaterialAtajoSuperficie()
  {
    if (materialAtajoSuperficieVisual != null)
    {
      return materialAtajoSuperficieVisual;
    }

    materialAtajoSuperficieVisual = Resources.Load<Material>("Imagenes/Materials/CaminoAtajoSup");
    return materialAtajoSuperficieVisual != null ? materialAtajoSuperficieVisual : MaterialAtajo != null ? MaterialAtajo : MaterialCaminoMarcado;
  }

  private Material ObtenerMaterialCaminoHintVisual()
  {
    if (usarMaterialCaminoHintZona)
    {
      return MaterialCaminoHint;
    }

    if (EsZonaPasoVientoHelado())
    {
      return ObtenerMaterialCaminoHintPasoVientoHeladoVisual();
    }

    if (MaterialCaminoHint != null)
    {
      return MaterialCaminoHint;
    }

    return ObtenerMaterialCaminoHintBaseRuntime();
  }

  private Material ObtenerMaterialCaminoHintPasoVientoHeladoVisual()
  {
    if (materialCaminoHintPasoVientoHeladoVisual != null)
    {
      return materialCaminoHintPasoVientoHeladoVisual;
    }

    Material materialBase = MaterialCaminoHint != null ? MaterialCaminoHint : ObtenerMaterialCaminoHintBaseRuntime();
    if (materialBase == null)
    {
      return MaterialCaminoOriginal;
    }

    materialCaminoHintPasoVientoHeladoVisual = new Material(materialBase);
    materialCaminoHintPasoVientoHeladoVisual.name = "Caminos Hint Paso Viento Helado (Runtime)";
    AplicarColorHintCamino(
      materialCaminoHintPasoVientoHeladoVisual,
      new Color(0.42f, 0.68f, 0.82f, 0.94f),
      new Color(0.12f, 0.26f, 0.34f, 1f));

    return materialCaminoHintPasoVientoHeladoVisual;
  }

  private Material ObtenerMaterialCaminoHintBaseRuntime()
  {
    if (MaterialCaminoHint != null)
    {
      return MaterialCaminoHint;
    }

    if (materialCaminoHintVisual != null)
    {
      return materialCaminoHintVisual;
    }

    Shader shader = MaterialCaminoOriginal != null ? MaterialCaminoOriginal.shader : ShaderCache.Find("Standard");
    if (shader == null)
    {
      return MaterialCaminoOriginal;
    }

    materialCaminoHintVisual = new Material(shader);
    materialCaminoHintVisual.name = "Caminos Hint (Runtime)";

    Texture texturaPrincipal = Resources.Load<Texture>("Imagenes/Materials/textura camino normal");
    Texture texturaNormal = Resources.Load<Texture>("ObjetosMapa/Normal_BosqueArdiente");

    if (materialCaminoHintVisual.HasProperty("_MainTex") && texturaPrincipal != null)
    {
      materialCaminoHintVisual.SetTexture("_MainTex", texturaPrincipal);
      materialCaminoHintVisual.SetTextureScale("_MainTex", new Vector2(2.5f, 1.05f));
      materialCaminoHintVisual.SetTextureOffset("_MainTex", new Vector2(0f, 0.95f));
    }

    if (materialCaminoHintVisual.HasProperty("_BumpMap") && texturaNormal != null)
    {
      materialCaminoHintVisual.SetTexture("_BumpMap", texturaNormal);
    }

    if (materialCaminoHintVisual.HasProperty("_Color"))
    {
      materialCaminoHintVisual.color = new Color(0.5f, 0.124193646f, 0.073113196f, 0.9372549f);
    }

    if (materialCaminoHintVisual.HasProperty("_EmissionColor"))
    {
      materialCaminoHintVisual.SetColor("_EmissionColor", new Color(0.254717f, 0.16321342f, 0f, 1f));
      materialCaminoHintVisual.EnableKeyword("_EMISSION");
    }

    if (materialCaminoHintVisual.HasProperty("_BumpScale")) materialCaminoHintVisual.SetFloat("_BumpScale", 1f);
    if (materialCaminoHintVisual.HasProperty("_GlossMapScale")) materialCaminoHintVisual.SetFloat("_GlossMapScale", 0.583f);
    if (materialCaminoHintVisual.HasProperty("_Glossiness")) materialCaminoHintVisual.SetFloat("_Glossiness", 0f);
    if (materialCaminoHintVisual.HasProperty("_Metallic")) materialCaminoHintVisual.SetFloat("_Metallic", 1f);
    if (materialCaminoHintVisual.HasProperty("_Mode")) materialCaminoHintVisual.SetFloat("_Mode", 2f);
    if (materialCaminoHintVisual.HasProperty("_SrcBlend")) materialCaminoHintVisual.SetFloat("_SrcBlend", 5f);
    if (materialCaminoHintVisual.HasProperty("_DstBlend")) materialCaminoHintVisual.SetFloat("_DstBlend", 10f);
    if (materialCaminoHintVisual.HasProperty("_ZWrite")) materialCaminoHintVisual.SetFloat("_ZWrite", 0f);
    if (materialCaminoHintVisual.HasProperty("_Cull")) materialCaminoHintVisual.SetFloat("_Cull", 2f);
    if (materialCaminoHintVisual.HasProperty("_Cutoff")) materialCaminoHintVisual.SetFloat("_Cutoff", 0.5f);

    materialCaminoHintVisual.SetOverrideTag("RenderType", "Transparent");
    materialCaminoHintVisual.renderQueue = 3000;
    materialCaminoHintVisual.EnableKeyword("_ALPHABLEND_ON");
    if (texturaNormal != null)
    {
      materialCaminoHintVisual.EnableKeyword("_NORMALMAP");
    }
    materialCaminoHintVisual.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
    materialCaminoHintVisual.DisableKeyword("_ALPHATEST_ON");
    materialCaminoHintVisual.DisableKeyword("_ALPHAPREMULTIPLY_ON");

    return materialCaminoHintVisual;
  }

  static void AplicarColorHintCamino(Material material, Color color, Color emision)
  {
    if (material == null)
    {
      return;
    }

    if (material.HasProperty(ShaderColorId))
    {
      material.SetColor(ShaderColorId, color);
    }

    if (material.HasProperty(ShaderBaseColorId))
    {
      material.SetColor(ShaderBaseColorId, color);
    }

    if (material.HasProperty(ShaderEmissionColorId))
    {
      material.SetColor(ShaderEmissionColorId, emision);
      material.EnableKeyword("_EMISSION");
    }
  }

  static bool EsZonaPasoVientoHelado()
  {
    return CampaignManager.Instance != null
      && CampaignManager.Instance.scAtributosZona != null
      && CampaignManager.Instance.scAtributosZona.ID == 2;
  }

  static float ObtenerMultiplicadorAnchoCaminoAAldea()
  {
    const float EscalaVisualPiedra = .85f;
    return (UsaAnchoAldeaPaso() ? 1.20f : CaminoAAldeaAnchoMultiplicador) * EscalaVisualPiedra;
  }

  static bool UsaAnchoAldeaPaso()
  {
    var zona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
    return zona != null && (zona.ID == 1 || zona.ID == 2);
  }

  private bool CoincideExtremoLineaConPosicion(LineRenderer lineRenderer, Vector3 posicionObjetivo)
  {
    if (lineRenderer == null || lineRenderer.positionCount <= 0)
    {
      return false;
    }

    return CoincidePosicionCamino(lineRenderer.GetPosition(lineRenderer.positionCount - 1), posicionObjetivo);
  }

  private bool CoincidePosicionCamino(Vector3 posicionA, Vector3 posicionB)
  {
    Vector2 aXZ = new Vector2(posicionA.x, posicionA.z);
    Vector2 bXZ = new Vector2(posicionB.x, posicionB.z);
    return (aXZ - bXZ).sqrMagnitude <= ToleranciaCoincidenciaCaminoXZ * ToleranciaCoincidenciaCaminoXZ;
  }

  private Nodo ObtenerDestinoSegunLinea(LineRenderer lineRenderer)
  {
    if (lineRenderer == null)
    {
      return null;
    }

    return DestinosPosibles.Find(n => n != null && CoincideExtremoLineaConPosicion(lineRenderer, n.transform.position));
  }

  Nodo ObtenerDestinoSegunTransformLinea(Transform linea)
  {
    return ObtenerConexionSegunTransformLinea(linea)?.destino;
  }

  CaminoConexion ObtenerConexionSegunTransformLinea(Transform linea)
  {
    if (linea == null)
    {
      return null;
    }

    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      if (conexion != null && conexion.linea == linea)
      {
        return conexion;
      }
    }

    LineRenderer lr = linea.GetComponent<LineRenderer>();
    Nodo destino = ObtenerDestinoSegunLinea(lr);
    return ObtenerConexionHacia(destino);
  }

  private void ActivarPulsoMovimientoNodo()
  {
    pulsoMovimientoActivo = true;
    nodosConPulsoMovimientoActivos.Add(this);
  }

  private void DesactivarPulsoMovimientoNodo()
  {
    pulsoMovimientoActivo = false;
    nodosConPulsoMovimientoActivos.Remove(this);
    RestablecerPulsoMovimientoNodo();
  }

  void AplicarEstadoVisualCamino(CaminoConexion conexion, EstadoVisualCamino estado)
  {
    if (conexion == null)
    {
      return;
    }

    conexion.estadoVisual = estado;
    if (conexion.regional != null)
    {
      if (estado != EstadoVisualCamino.Disponible) conexion.hoverActivo = false;
      conexion.regional.ActualizarAcabado();
      return;
    }
    SetMaterialCamino(conexion.linea, ResolverMaterialCamino(conexion, estado, conexion.hoverActivo));
    AplicarAnchoEstadoCamino(conexion);
  }

  void AplicarAnchoEstadoCamino(CaminoConexion conexion)
  {
    if (conexion == null || conexion.linea == null)
    {
      return;
    }

    CaminoMesh caminoMesh = conexion.linea.GetComponent<CaminoMesh>();
    if (caminoMesh == null)
    {
      return;
    }

    if (conexion.anchoVisualBase <= 0f)
    {
      conexion.anchoVisualBase = caminoMesh.GetWidth();
    }

    float multiplicador = conexion.hoverActivo
      ? 1.34f
      : conexion.estadoVisual == EstadoVisualCamino.Disponible
        ? 1.20f
        : conexion.estadoVisual == EstadoVisualCamino.Recorrido
          ? 1.06f
          : conexion.estadoVisual == EstadoVisualCamino.Inactivo
            ? 0.92f
            : 1f;
    float anchoObjetivo = conexion.anchoVisualBase * multiplicador;
    if (Mathf.Abs(caminoMesh.GetWidth() - anchoObjetivo) <= 0.001f)
    {
      return;
    }

    caminoMesh.SetWidth(anchoObjetivo);
    caminoMesh.RebuildFromLine();
  }

  Material ResolverMaterialCamino(CaminoConexion conexion, EstadoVisualCamino estado, bool hover)
  {
    if (estado == EstadoVisualCamino.Hint)
    {
      return ObtenerMaterialCaminoHintVisual();
    }

    Material materialBase = ObtenerMaterialFisicoCamino(conexion);
    if (materialBase == null)
    {
      return MaterialCaminoOriginal;
    }

    bool esNormalSinRuta = conexion != null
      && conexion.tipo == TipoCaminoCampania.Normal
      && !conexion.rutaHaciaAldea;
    if (esNormalSinRuta)
    {
      materialBase = estado switch
      {
        EstadoVisualCamino.Disponible => MaterialCaminoMarcado != null ? MaterialCaminoMarcado : materialBase,
        EstadoVisualCamino.Inactivo => MaterialCaminoUsado != null ? MaterialCaminoUsado : materialBase,
        EstadoVisualCamino.Recorrido => MaterialCaminoUsado != null ? MaterialCaminoUsado : materialBase,
        _ => materialBase
      };
      if (!hover && estado != EstadoVisualCamino.Disponible && estado != EstadoVisualCamino.Recorrido)
      {
        return materialBase;
      }
    }

    if (estado == EstadoVisualCamino.Neutral && !hover)
    {
      return materialBase;
    }

    bool materialConfiguradoZona = MaterialCaminoConfiguradoEnZona(conexion);
    if (!hover && materialConfiguradoZona)
    {
      return materialBase;
    }

    string clave = materialBase.GetInstanceID() + "_" + estado + "_" + hover + "_Zona_" + materialConfiguradoZona;
    if (variantesMaterialCamino.TryGetValue(clave, out Material variante) && variante != null)
    {
      return variante;
    }

    variante = new Material(materialBase)
    {
      name = materialBase.name + " " + estado + (hover ? " Hover" : "") + " (Runtime)"
    };
    AplicarTinteEstadoCamino(
      variante,
      materialBase,
      estado,
      hover,
      conexion != null && conexion.EsAtajoSubterraneo,
      materialConfiguradoZona);
    variantesMaterialCamino[clave] = variante;
    return variante;
  }

  Material ObtenerMaterialFisicoCamino(CaminoConexion conexion)
  {
    if (conexion == null)
    {
      return MaterialCaminoOriginal;
    }

    if (conexion.EsAtajoSubterraneo)
    {
      return ObtenerMaterialAtajoSubterraneoVisual();
    }

    if (conexion.EsAtajoSuperficie)
    {
      return ObtenerMaterialAtajoSuperficie();
    }

    if (conexion.rutaHaciaAldea && caminoAAldea != null)
    {
      return caminoAAldea;
    }

    if (conexion.tipo == TipoCaminoCampania.Dificil && caminoLento != null)
    {
      return caminoLento;
    }

    return MaterialCaminoOriginal;
  }

  static void AplicarTinteEstadoCamino(
    Material variante,
    Material materialBase,
    EstadoVisualCamino estado,
    bool hover,
    bool esAtajoSubterraneo,
    bool materialConfiguradoZona)
  {
    if (variante == null || materialBase == null)
    {
      return;
    }

    if (variante.HasProperty("_Color") && materialBase.HasProperty("_Color"))
    {
      Color color = materialBase.GetColor("_Color");
      if (!materialConfiguradoZona && estado == EstadoVisualCamino.Disponible)
      {
        Color destinoDisponible = esAtajoSubterraneo
          ? new Color(0.24f, 0.15f, 0.09f, color.a)
          : new Color(1f, 0.93f, 0.68f, color.a);
        color = Color.Lerp(color, destinoDisponible, esAtajoSubterraneo ? 0.22f : 0.49f);
      }
      else if (!materialConfiguradoZona && estado == EstadoVisualCamino.Inactivo)
      {
        float gris = color.grayscale;
        color = Color.Lerp(color, new Color(gris, gris, gris, color.a), 0.62f) * 0.42f;
        color.a = materialBase.GetColor("_Color").a;
      }
      else if (!materialConfiguradoZona && estado == EstadoVisualCamino.Recorrido)
      {
        float grisClaro = Mathf.Lerp(color.grayscale, 1f, 0.32f);
        color = Color.Lerp(color, new Color(grisClaro, grisClaro, grisClaro, color.a), 0.72f);
      }

      if (hover)
      {
        Color destinoHover = esAtajoSubterraneo
          ? new Color(0.30f, 0.20f, 0.12f, color.a)
          : new Color(1f, 0.96f, 0.78f, color.a);
        float intensidadHover = materialConfiguradoZona ? 0.12f : esAtajoSubterraneo ? 0.20f : 0.44f;
        color = Color.Lerp(color, destinoHover, intensidadHover);
      }

      variante.SetColor("_Color", color);
    }

    if (variante.HasProperty("_EmissionColor"))
    {
      bool emisionBaseActiva = materialBase.IsKeywordEnabled("_EMISSION")
        || (materialBase.HasProperty("_EmissionEnabled") && materialBase.GetFloat("_EmissionEnabled") > 0.5f);
      Color emisionBase = emisionBaseActiva && materialBase.HasProperty("_EmissionColor")
        ? materialBase.GetColor("_EmissionColor")
        : Color.black;
      Color colorBase = materialBase.HasProperty("_Color") ? materialBase.GetColor("_Color") : Color.white;
      Color emision = materialConfiguradoZona
        ? emisionBase
        : estado == EstadoVisualCamino.Inactivo
          ? emisionBase * 0.25f
          : estado == EstadoVisualCamino.Recorrido
          ? emisionBase + colorBase * 0.14f
          : estado == EstadoVisualCamino.Disponible
            ? emisionBase + colorBase * 0.204f
            : emisionBase;
      if (hover)
      {
        emision += colorBase * (materialConfiguradoZona ? 0.035f : 0.17f);
      }

      if (!hover && estado != EstadoVisualCamino.Disponible)
        emision *= estado == EstadoVisualCamino.Recorrido ? 0.78f : 0.65f;

      if (esAtajoSubterraneo)
      {
        emision = Color.black;
      }

      variante.SetColor("_EmissionColor", emision);
      if (esAtajoSubterraneo)
        variante.DisableKeyword("_EMISSION");
      else
        variante.EnableKeyword("_EMISSION");
    }
  }

  public bool EsAtajoSuperficieHacia(Nodo nodoDestino)
  {
    return ObtenerConexionHacia(nodoDestino)?.EsAtajoSuperficie ?? false;
  }

  public void MarcarCaminoAAldeaHacia(Nodo nodoDestino)
  {
    if (nodoDestino == null)
    {
      return;
    }

    CaminoConexion conexion = ObtenerConexionHacia(nodoDestino);
    if (conexion == null || conexion.EsAtajoSubterraneo || conexion.EsAtajoSuperficie)
    {
      return;
    }

    conexion.tipo = TipoCaminoCampania.Normal;
    conexion.costoMovimiento = 1;
    conexion.rutaHaciaAldea = true;
    EnderezarGeometriaCaminoAAldea(conexion);
    ActualizarMaterialCaminoHaciaDestino(nodoDestino);
  }

  void EnderezarGeometriaCaminoAAldea(CaminoConexion conexion)
  {
    if (conexion == null || conexion.linea == null)
    {
      return;
    }

    LineRenderer lr = conexion.linea.GetComponent<LineRenderer>();
    if (lr == null || lr.positionCount < 2)
    {
      return;
    }

    int cantidadPuntos = lr.positionCount;
    Vector3 inicio = lr.GetPosition(0);
    Vector3 fin = lr.GetPosition(cantidadPuntos - 1);
    if (conexion.regional != null)
    {
      // Conservar el muestreo original de la aldea aunque las curvas usen otra resolución.
      cantidadPuntos = conexion.regional.ResolucionBase;
      lr.positionCount = cantidadPuntos;
    }
    if (!lr.useWorldSpace)
    {
      inicio = lr.transform.TransformPoint(inicio);
      fin = lr.transform.TransformPoint(fin);
    }

    if (scMapaManager != null && conexion.longitudSinSeparacion > 0f)
    {
      inicio = scMapaManager.PosicionLogicaParaViaje(conexion.origen);
      fin = scMapaManager.PosicionLogicaParaViaje(conexion.destino);
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    float offsetCaminoSobreRelieve = Mathf.Max(CaminoAlturaMinimaSobreRelieve, lineHeightOffset * 3f);
    for (int i = 0; i < cantidadPuntos; i++)
    {
      float t = i / (float)(cantidadPuntos - 1);
      Vector3 punto = Vector3.Lerp(inicio, fin, t);
      if (mapDecorator != null && mapDecorator.TrySampleSurface(punto, out var superficie, out _, offsetCaminoSobreRelieve))
      {
        punto.y = superficie.y;
      }

      lr.SetPosition(i, lr.useWorldSpace ? punto : lr.transform.InverseTransformPoint(punto));
    }
    AcomodarExtremosDeNodosSeparados(conexion, lr, mapDecorator, offsetCaminoSobreRelieve);
    if (conexion.regional != null)
    {
      conexion.anchoVisualBase = ObtenerAnchoVisualCamino(false)
        * (ObtenerMultiplicadorAnchoCaminoAAldea());
      conexion.linea.GetComponent<CaminoMesh>().SetWidth(conexion.anchoVisualBase);
      conexion.regional.TrasGenerarLineaBase();
    }
    if (conexion.origen != null) conexion.origen.RevisionCaminos++;
    if (conexion.destino != null) conexion.destino.RevisionCaminos++;

    CaminoMesh caminoMesh = conexion.linea.GetComponent<CaminoMesh>();
    if (caminoMesh != null && conexion.regional == null)
    {
      caminoMesh.RebuildFromLine();
    }

    conexion.boundsCullingInicializados = false;

    OcultarDecoracionSobreCamino(conexion.linea, true);
  }

  // Preservar la longitud previa a la composición, incluidos los atajos.
  // La línea visible y navegada se sigue posando sobre el terreno nuevo.
  void AcomodarExtremosDeNodosSeparados(CaminoConexion conexion, LineRenderer lr, MapDecorator suelo, float offset)
  {
    if (scMapaManager == null || !lr.useWorldSpace) return;
    Vector3 inicio = conexion.origen.transform.position - scMapaManager.PosicionLogicaParaViaje(conexion.origen);
    Vector3 fin = conexion.destino.transform.position - scMapaManager.PosicionLogicaParaViaje(conexion.destino);
    if (inicio.sqrMagnitude + fin.sqrMagnitude <= .000001f) return;
    conexion.longitudSinSeparacion = SepararPolilinea(lr, inicio, fin, suelo, offset);
  }

  internal static float SepararPolilinea(LineRenderer lr, Vector3 inicio, Vector3 fin, MapDecorator suelo, float offset)
  {
    Vector3 anterior = lr.GetPosition(0);
    float longitud = 0f;
    for (int i = 0; i < lr.positionCount; ++i)
    {
      Vector3 original = lr.GetPosition(i);
      if (i > 0) longitud += Vector3.Distance(anterior, original);
      anterior = original;
      Vector3 p = original + Vector3.Lerp(inicio, fin, i / (float)(lr.positionCount - 1));
      if (suelo != null && suelo.TrySampleSurface(p, out Vector3 superficie, out _, offset))
        p.y = superficie.y;
      lr.SetPosition(i, p);
    }
    return longitud;
  }

  public void LimpiarCaminosAAldea()
  {
    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      if (conexion != null)
      {
        conexion.rutaHaciaAldea = false;
      }
    }
  }

  void ActualizarMaterialCaminoHaciaDestino(Nodo nodoDestino)
  {
    if (nodoDestino == null)
    {
      return;
    }

    CaminoConexion conexion = ObtenerConexionHacia(nodoDestino);
    Transform linea = conexion?.linea;
    if (linea != null)
    {
      AplicarEstadoVisualCamino(conexion, conexion.estadoVisual);
      return;
    }

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("LineaCaminos")) continue;

      LineRenderer lr = child.GetComponent<LineRenderer>();
      if (lr == null || !CoincideExtremoLineaConPosicion(lr, nodoDestino.transform.position))
      {
        continue;
      }

      if (conexion != null)
      {
        AplicarEstadoVisualCamino(conexion, conexion.estadoVisual);
      }
      return;
    }
  }

  private static void LimpiarPulsosMovimientoNodos()
  {
    if (nodosConPulsoMovimientoActivos.Count == 0)
    {
      return;
    }

    List<Nodo> nodosActivos = new List<Nodo>(nodosConPulsoMovimientoActivos);
    foreach (Nodo nodo in nodosActivos)
    {
      if (nodo != null)
      {
        nodo.DesactivarPulsoMovimientoNodo();
      }
    }

    nodosConPulsoMovimientoActivos.Clear();
  }

  private void ActualizarPulsoMovimientoNodo()
  {
    if (!pulsoMovimientoActivo || !gameObject.activeInHierarchy)
    {
      if (visualPulsoMovimientoActual != null)
      {
        RestablecerPulsoMovimientoNodo();
      }

      return;
    }

    Transform visualObjetivo = ObtenerVisualPrincipalNodoParaPulso();
    if (visualObjetivo == null)
    {
      RestablecerPulsoMovimientoNodo();
      return;
    }

    if (visualPulsoMovimientoActual != visualObjetivo)
    {
      RestablecerPulsoMovimientoNodo();
      visualPulsoMovimientoActual = visualObjetivo;
      escalaBaseVisualPulsoMovimiento = visualObjetivo.localScale;
      CachearRenderersPulsoMovimiento(visualObjetivo);
    }

    float desfase = (posXNodo * 0.37f) + (posYNodo * 0.19f);
    float pulso = 0.5f + (0.5f * Mathf.Sin((Time.time * PulsoNodoMovibleVelocidad) + desfase));
    float escalaMaxima = cursorSobreNodo ? PulsoNodoMovibleEscalaMaxHover : PulsoNodoMovibleEscalaMax;
    float multiplicadorEscala = Mathf.Lerp(1f, escalaMaxima, pulso);
    visualPulsoMovimientoActual.localScale = escalaBaseVisualPulsoMovimiento * multiplicadorEscala;
    ActualizarGlowPulsoMovimientoNodo(pulso);
  }

  private void RestablecerPulsoMovimientoNodo()
  {
    RestablecerGlowPulsoMovimientoNodo();

    if (visualPulsoMovimientoActual != null)
    {
      visualPulsoMovimientoActual.localScale = escalaBaseVisualPulsoMovimiento;
    }

    visualPulsoMovimientoActual = null;
    escalaBaseVisualPulsoMovimiento = Vector3.one;
    renderersPulsoMovimientoActuales.Clear();
  }

  void CachearRenderersPulsoMovimiento(Transform visualObjetivo)
  {
    renderersPulsoMovimientoActuales.Clear();
    if (visualObjetivo == null)
    {
      return;
    }

    Renderer[] renderers = visualObjetivo.GetComponentsInChildren<Renderer>(true);
    for (int i = 0; i < renderers.Length; i++)
    {
      if (renderers[i] != null)
      {
        renderersPulsoMovimientoActuales.Add(renderers[i]);
      }
    }
  }

  void ActualizarGlowPulsoMovimientoNodo(float pulso)
  {
    if (bloquePulsoMovimiento == null || renderersPulsoMovimientoActuales.Count == 0)
    {
      return;
    }

    float intensidadGlow = Mathf.Lerp(0.2f, 1f, pulso);
    for (int i = 0; i < renderersPulsoMovimientoActuales.Count; i++)
    {
      Renderer renderer = renderersPulsoMovimientoActuales[i];
      if (renderer == null)
      {
        continue;
      }

      Material materialBase = renderer.sharedMaterial;
      if (materialBase == null)
      {
        continue;
      }

      renderer.GetPropertyBlock(bloquePulsoMovimiento);
      Color colorBase = ObtenerColorBasePulsoMovimiento(materialBase);
      Color colorPulso = Color.Lerp(colorBase, Color.white, PulsoNodoMovibleGlowColorBlend * intensidadGlow);

      if (materialBase.HasProperty("_Color"))
      {
        bloquePulsoMovimiento.SetColor(ShaderColorId, colorPulso);
      }

      if (materialBase.HasProperty("_BaseColor"))
      {
        bloquePulsoMovimiento.SetColor(ShaderBaseColorId, colorPulso);
      }

      if (materialBase.HasProperty("_EmissionColor"))
      {
        Color emissionBase = materialBase.GetColor("_EmissionColor");
        bloquePulsoMovimiento.SetColor(ShaderEmissionColorId, emissionBase);
      }

      renderer.SetPropertyBlock(bloquePulsoMovimiento);
    }
  }

  void RestablecerGlowPulsoMovimientoNodo()
  {
    if (bloquePulsoMovimiento == null)
    {
      return;
    }

    bloquePulsoMovimiento.Clear();
    for (int i = 0; i < renderersPulsoMovimientoActuales.Count; i++)
    {
      Renderer renderer = renderersPulsoMovimientoActuales[i];
      if (renderer != null)
      {
        renderer.SetPropertyBlock(bloquePulsoMovimiento);
      }
    }
  }

  static Color ObtenerColorBasePulsoMovimiento(Material materialBase)
  {
    if (materialBase == null)
    {
      return Color.white;
    }

    if (materialBase.HasProperty("_BaseColor"))
    {
      return materialBase.GetColor("_BaseColor");
    }

    if (materialBase.HasProperty("_Color"))
    {
      return materialBase.GetColor("_Color");
    }

    return Color.white;
  }

  private Transform ObtenerVisualPrincipalNodoParaPulso()
  {
    if (transform.childCount <= 0)
    {
      return null;
    }

    int indiceVisual = ObtenerIndiceVisualPorCodigo(numVisualActual > 0 ? numVisualActual : tipoNodo);
    if (indiceVisual >= 0 && indiceVisual < transform.childCount)
    {
      Transform visual = transform.GetChild(indiceVisual);
      if (visual != null && visual.gameObject.activeInHierarchy)
      {
        return visual;
      }
    }

    Transform visualBase = transform.GetChild(0);
    return visualBase != null && visualBase.gameObject.activeInHierarchy ? visualBase : null;
  }

  // Compartir los criterios persistentes de entrada, no los transitorios de UI.
  // El viaje pendiente se decide sólo en el clic (puede disparar un combate).
  bool OfreceSalida(CaminoConexion conexion)
  {
    if (conexion?.regional == null) return true; // Tutorial y atajos conservan su trato específico.
    if (conexion.destino == null || conexion.linea == null ||
        !conexion.destino.gameObject.activeInHierarchy || !DestinosPosibles.Contains(conexion.destino)) return false;
    return !conexion.recorridoPorCaravana && conexion.destino.EstaVisiblePorVision()
      && !conexion.destino.EsDescubiertoRemoto();
  }

  void MarcarCaminosPosibles()
  {
    LimpiarPulsosMovimientoNodos();

    // Salientes del nodo actual
    foreach (Transform child in transform)
    {
      if (!child.name.Contains("LineaCaminos")) continue;
      var lr = child.GetComponent<LineRenderer>();
      if (lr == null) continue;

      Nodo nodoDestino = ObtenerDestinoSegunLinea(lr);
      if (nodoDestino == null)
      {
        SetMaterialCamino(child, MaterialCaminoOriginal);
        continue;
      }

      // Camino normal, lento o atajo
      var salida = ObtenerConexionHacia(nodoDestino);
      if (!OfreceSalida(salida))
      {
        if (salida.estadoVisual == EstadoVisualCamino.Disponible)
          AplicarEstadoVisualCamino(salida, salida.recorridoPorCaravana ? EstadoVisualCamino.Recorrido : EstadoVisualCamino.Inactivo);
        continue;
      }
      AplicarEstadoVisualCamino(salida, EstadoVisualCamino.Disponible);
      nodoDestino.ActivarPulsoMovimientoNodo();
    }
  }
  #endregion

  public void Revelar(bool esAtajo)
  {
    Revelar(esAtajo, true);
  }

  public void RevelarCompletamente()
  {
    Revelar(false, false);
    if (tipoNodo <= 0)
    {
      return;
    }

    revelado = true;
    esMisterioso = false;
    AplicarVisualGuardado(tipoNodo, false);
  }

  // Paso Vientohelado: chances (en %) de suavizar combates al tirar el tipo de nodo.
  const int ChancePasoBatallaAOtroNodo = 30;
  const int ChancePasoEliteABatalla = 30;
  const int ChancePasoEliteAEvento = 10;

  // La tirada es por destino y se conserva al explorar, revelar o cargar.
  internal static int TipoViajeCentral(int tirada)
  {
    if (tirada < 65) return 1;  // Batalla
    if (tirada < 80) return 8;  // Élite
    if (tirada < 85) return 11; // Emboscada de caravana
    if (tirada < 95) return 2;  // Evento
    return 14;                  // Santuario de Purificadores
  }

  void Revelar(bool esAtajo, bool permitirNodoMisterioso)
  {
    if (DebeMantenerMisteriosoHastaExpedicion())
    {
      ForzarMisteriosoTutorial();
      return;
    }

    bool estabaRevelado = revelado;
    bool estabaReveladoReal = revelado && !esMisterioso;
    revelado = true;

    if (estabaRevelado && !esMisterioso && !esAtajo && tipoNodo > 0 && !preparandoTipoParaPresagios)
    {
      if (visiblePorVision)
      {
        RefrescarVisualSegunRevelado();
        RestaurarAlphaGraficosNodoActivos();
      }

      return;
    }

    //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
   
    if (tipoNodo == 0 && EsViajeCentral)
    {
      tipoNodo = TipoViajeCentral(UnityEngine.Random.Range(0, 100));
    }
    else if (tipoNodo == 0)
    {
      int rand = UnityEngine.Random.Range(1, 8);

      if (ColumnaOriginal == 1)
      {
        switch (rand)
        {
          
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 2; break;
          case 4: tipoNodo = 5; break;
          case 5: tipoNodo = 8; break;
          case 6: tipoNodo = 5; break;
          case 7: tipoNodo = 1; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 2)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 7; break;
          case 4: tipoNodo = 2; break;
          case 5: tipoNodo = 5; break;
          case 6: tipoNodo = 6; break;
          case 7: tipoNodo = 8; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 3)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 11; break;
          case 3: tipoNodo = 8; break;
          case 4: tipoNodo = 2; break;
          case 5: tipoNodo = 1; break;
          case 6: tipoNodo = 11; break;
          case 7: tipoNodo = 3; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 4)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 8; break;
          case 4: tipoNodo = 11; break;
          case 5: tipoNodo = 5; break;
          case 6: tipoNodo = 1; break;
          case 7: tipoNodo = 6; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 5)
      {
        switch (rand)
        {
          case 1: tipoNodo = 3; break;
          case 2: tipoNodo = 3; break;
          case 3: tipoNodo = 3; break;
          case 4: tipoNodo = 14; break;
          case 5: tipoNodo = 5; break;
          case 6: tipoNodo = 7; break;
          case 7: tipoNodo = 5; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 6)
      {
        switch (rand)
        {
          case 1: tipoNodo = 11; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 8; break;
          case 4: tipoNodo = 2; break;
          case 5: tipoNodo = 8; break;
          case 6: tipoNodo = 11; break;
          case 7: tipoNodo = 1; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 7)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 3; break;
          case 4: tipoNodo = 2; break;
          case 5: tipoNodo = 1; break;
          case 6: tipoNodo = 6; break;
          case 7: tipoNodo = 3; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 8)
      {
        switch (rand)
        {
          case 1: tipoNodo = 14; break;
          case 2: tipoNodo = 1; break;
          case 3: tipoNodo = 14; break;
          case 4: tipoNodo = 2; break;
          case 5: tipoNodo = 5; break;
          case 6: tipoNodo = 7; break;
          case 7: tipoNodo = 1; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 9)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 8; break;
          case 3: tipoNodo = 2; break;
          case 4: tipoNodo = 8; break;
          case 5: tipoNodo = 11; break;
          case 6: tipoNodo = 6; break;
          case 7: tipoNodo = 1; break;
        }
      }
      //1 Batalla - 2 Evento - 3 Claro - 4 Asentamiento (NO) - 5 Recurso
    // 6 Comercio - 7 Sequito -8 Elite -11 Emboscada - 14 Santuario
      if (ColumnaOriginal == 10)
      {
        switch (rand)
        {
          case 1: tipoNodo = 1; break;
          case 2: tipoNodo = 3; break;
          case 3: tipoNodo = 2; break;
          case 4: tipoNodo = 14; break;
          case 5: tipoNodo = 3; break;
          case 6: tipoNodo = 3; break;
          case 7: tipoNodo = 3; break;
        }
      }
      if (ColumnaOriginal == 11) { tipoNodo = 10; }

      // Paso Vientohelado: menos combates comunes y élite para compensar los combates de ritual Kale'Tav.
      // Solo en la tirada inicial del tipo (no afecta nodos ya revelados ni cargados desde save).
      if (CampaignManager.Instance.scAtributosZona.ID == 2)
      {
        int tirada = UnityEngine.Random.Range(0, 100);
        if (tipoNodo == 1 && tirada < ChancePasoBatallaAOtroNodo)
        {
          int[] reemplazos = { 2, 5, 7, 14, 6 }; // Evento, Recursos, Campamento, Santuario, Puesto Comercial
          tipoNodo = reemplazos[UnityEngine.Random.Range(0, reemplazos.Length)];
        }
        else if (tipoNodo == 8)
        {
          if (tirada < ChancePasoEliteABatalla) { tipoNodo = 1; }
          else if (tirada < ChancePasoEliteABatalla + ChancePasoEliteAEvento) { tipoNodo = 2; }
        }
      }
    }

    //Correctores por zona
    // En Nedukazal sólo el viaje central admite un santuario.
    if (!EsViajeCentral && CampaignManager.Instance.scAtributosZona.ID == 3)
    {
      if (tipoNodo == 14) tipoNodo = 1; //Santuario a Batalla normal
    }

    if (CampaignManager.Instance.DebeEliminarAltaresPorPresagio() && tipoNodo == 14)
    {
      tipoNodo = 1;
    }

    if (preparandoTipoParaPresagios)
    {
      return;
    }

    ActivarNodoVisual(tipoNodo, esAtajo, estabaRevelado, permitirNodoMisterioso);

    if (esAtajo)
    {
      ConfigurarResultadoAtajoSubterraneo();
    }

    if (!visiblePorVision)
    {
      DesactivarTodosGraficosNodo();
    }

    EvaluarTooltipZonaExpuestaRevelada(estabaRevelado);
    EvaluarConsejoRutaIncendiada();
    EvaluarTooltipAsentamientoRevelado(estabaRevelado);
    if (!estabaReveladoReal && !esMisterioso)
    {
      NodoVisualRework.Asegurar(this)?.ReproducirAnimacionRevelado();
      BanterCampaignDirector.NotificarNodoRevelado(this, esAtajo);
    }
  }

  internal bool PuedeSenalarAyuda() =>
    revelado && !esMisterioso && visiblePorVision && gameObject.activeInHierarchy &&
    !DebeOcultarGraficosPorSalidaCaravana() && scMapaManager != null && scMapaManager.nodoActual != null &&
    scMapaManager.nodoActual.DestinosPosibles.Contains(this);

  void EvaluarTooltipZonaExpuestaRevelada(bool estabaRevelado)
  {
    if (estabaRevelado || tipoNodo != 11 || esMisterioso)
    {
      return;
    }

    if (scMapaManager == null || scMapaManager.nodoActual == null)
    {
      return;
    }

    if (!scMapaManager.nodoActual.DestinosPosibles.Contains(this))
    {
      return;
    }

    ContextualTips.Request(TooltipZonaExpuestaId, transform, () => this && PuedeSenalarAyuda() && tipoNodo == 11);
  }

  void EvaluarTooltipAsentamientoRevelado(bool estabaRevelado)
  {
    if (estabaRevelado || tipoNodo != 4 || esMisterioso)
    {
      return;
    }

    ContextualTips.Request(TooltipAsentamientoId, transform, () => this && PuedeSenalarAyuda() && tipoNodo == 4);
    CampaignManager.Instance?.MarcarNodoCampaniaTemporal(this, TipoHighlightNodoCampania.Asentamiento);
  }

  public void RevelarPorExploradores()
  {
    revelandoPorExpedicionTutorial = EsClaroMisteriosoTutorial();
    Revelar(false);
    if (revelandoPorExpedicionTutorial)
    {
      reveladoPorExpedicionTutorial = true;
      revelandoPorExpedicionTutorial = false;
      misterioForzadoTutorial = false;
    }

    if (!esMisterioso)
    {
      ActivarVfxDescubrimiento();
      return;
    }

    esMisterioso = false;
    ActivarNodoVisual(tipoNodo, false, true);
    NodoVisualRework.Asegurar(this)?.ReproducirAnimacionRevelado();
    ActivarVfxDescubrimiento();
    if (!visiblePorVision)
    {
      DesactivarTodosGraficosNodo();
    }
  }

  // Contraparte de RevelarComoMisterioso(): cuando un nodo adyacente quedo marcado "?"
  // solo por estar fuera del alcance de vision (no por una exploracion fallida ni un
  // misterio forzado de tutorial/presagio), y ese alcance vuelve a cubrirlo -por ejemplo
  // al mejorar los Catalejos-, se revela de verdad en vez de quedar misterioso para siempre.
  public void RevelarPorRegresoAVision()
  {
    if (!esMisterioso || !misteriosoPorFueraDeVision)
    {
      return;
    }

    esMisterioso = false;
    misteriosoPorFueraDeVision = false;
    ActivarNodoVisual(tipoNodo, false, true);
    NodoVisualRework.Asegurar(this)?.ReproducirAnimacionRevelado();
    if (!visiblePorVision)
    {
      DesactivarTodosGraficosNodo();
    }
  }

  void MarcarComoMisteriosoPorExploracionFallida()
  {
    if (EsNodoFinalZona())
    {
      Revelar(false, false);
      return;
    }

    if (revelado || tipoNodo == 16 || UsaConfiguracionTutorial() || EsNodoInicialSinMisterio() || reveladoPorZonaCartografiada)
    {
      return;
    }

    revelado = true;
    esMisterioso = true;
    misteriosoPorFueraDeVision = false; // exploracion fallida: no se debe revelar solo por volver a estar en rango de vision
    numVisualActual = 12;
    AplicarVisualGuardado(numVisualActual, esMisterioso);
    SincronizarVFXPersistentes();

    if (!visiblePorVision)
    {
      DesactivarTodosGraficosNodo();
    }
  }

  public void RevelarComoMisterioso()
  {
    if (revelado && !esMisterioso && tipoNodo > 0)
    {
      return;
    }

    if (reveladoPorZonaCartografiada)
    {
      revelado = true;
      esMisterioso = false;
      misteriosoPorFueraDeVision = false;
      AplicarVisualGuardado(tipoNodo, false);
      return;
    }

    if (EsNodoFinalZona())
    {
      Revelar(false, false);
      return;
    }

    if (UsaConfiguracionTutorial())
    {
      Revelar(false, false);
      return;
    }

    if (EsNodoInicialSinMisterio())
    {
      Revelar(false, false);
      return;
    }

    if (!revelado || tipoNodo <= 0)
    {
      Revelar(false, false);
    }

    revelado = true;
    esMisterioso = true;
    misteriosoPorFueraDeVision = true;
    numVisualActual = 12;
    AplicarVisualGuardado(numVisualActual, esMisterioso);
    SincronizarVFXPersistentes();

    if (!visiblePorVision)
    {
      DesactivarTodosGraficosNodo();
    }
  }

  const int MargenParaIdentificarFaccion = 25;

  public void TiradaExploracion(int chances, bool continua, string actividadExploradorON = "", bool sinLog = false, int distanciaRestante = -1, bool marcarFallosComoMisterioso = true, bool pasiva = false)
  {
    if (UsaConfiguracionTutorial())
    {
      marcarFallosComoMisterioso = false;
    }

    if (distanciaRestante < 0 && CampaignManager.Instance != null)
    {
      distanciaRestante = Mathf.Max(1, CampaignManager.Instance.ObtenerDistanciaVisionEfectiva());
    }

    if (distanciaRestante == 0)
    {
      return;
    }

    bool yaAvisoLog = sinLog;
    int cappedChance = Mathf.Clamp(chances, 0, 100);

    foreach (Nodo nodo in DestinosPosibles)
    {
      if (nodo == null
          || scMapaManager == null
          || !scMapaManager.NodoDentroDeVision(nodo))
      {
        continue;
      }

      int tirada = UnityEngine.Random.Range(0, 100);
      if (tirada >= cappedChance)
      {
        if (marcarFallosComoMisterioso)
        {
          nodo.MarcarComoMisteriosoPorExploracionFallida();
        }
        continue;
      }

      if (nodo.DebeMantenerMisteriosoHastaExpedicion())
      {
        nodo.ForzarMisteriosoTutorial();
        continue;
      }

      bool nuevoDescubrimiento = !nodo.EstaReveladoParaExploradores();
      nodo.Revelar(false, false);
      if (pasiva && nuevoDescubrimiento && nodo.EsBatallaNormalOElite()
          && cappedChance - tirada >= MargenParaIdentificarFaccion)
      {
        CampaignManager.Instance?.RevelarFaccionScout(nodo);
      }
      int logChance = Mathf.Min(cappedChance, 90);

      if ((continua || !string.IsNullOrEmpty(actividadExploradorON)) && logChance > 36)
      {
        if (!yaAvisoLog)
        {
          string textoTirada = TRADU.i.Traducir("Tirada: ");
          if (!string.IsNullOrEmpty(actividadExploradorON))
            CampaignManager.Instance.EscribirLog("<color=#7ED6F7>-" + actividadExploradorON + TRADU.i.Traducir(" ha Explorado con Éxito el camino adelante.</color>") + $"({textoTirada}{tirada} < {cappedChance})",
              textoFlotante: "<color=#7ED6F7>-" + actividadExploradorON + TRADU.i.Traducir(" ha Explorado con Éxito el camino adelante.</color>"));
          else
            CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("<color=#7ED6F7>-Durante el Descanso, se ha Explorado con Éxito el camino adelante.</color>") + $"({textoTirada}{tirada} < {cappedChance})",
              textoFlotante: TRADU.i.Traducir("<color=#7ED6F7>-Durante el Descanso, se ha Explorado con Éxito el camino adelante.</color>"));

          yaAvisoLog = true;
        }

        if (continua)
        {
          int nextChance = Mathf.Clamp(logChance - 15, 0, 90);
          int siguienteDistancia = distanciaRestante > 0 ? distanciaRestante - 1 : -1;
          if (nextChance > 0) nodo.TiradaExploracion(nextChance, true, "", true, siguienteDistancia, marcarFallosComoMisterioso, pasiva);
        }
      }
    }

    if (scMapaManager != null)
    {
      scMapaManager.RefrescarVisibilidadExploracion();
    }
  }

  public void DesactivarGraficosNodo()
  {
    foreach (Transform child in transform)
    {
      if (!child.name.Contains("Nodo")) continue;
      int idx = child.GetSiblingIndex();
      if (idx == 14 && nodoIncendiado) continue; 
      if (idx == 15 && nodoRitual) continue;  

      child.gameObject.SetActive(false);
    }
  }

  void DesactivarTodosGraficosNodo()
  {
    foreach (Transform child in transform)
    {
      if (child.name.Contains("Nodo"))
      {
        child.gameObject.SetActive(false);
      }
    }
  }

  void IniciarSalidaVisualCaravana(bool ocultarDeInmediato)
  {
    RestablecerTransformsSalidaCaravana();
    CancelarFadeVisionNodo();
    DesactivarPulsoMovimientoNodo();
    if (cursorSobreNodo) TooltipNodos.Instance?.HideTooltip();
    caravanaSaliendoDelNodo = true;

    if (ocultarDeInmediato)
    {
      DesactivarTodosGraficosNodo();
      return;
    }

    tiempoSalidaCaravana = 0f;
    graficosSalidaCaravana = CapturarTransformsGraficosNodoActivos();
  }

  void ActualizarSalidaVisualCaravana()
  {
    if (graficosSalidaCaravana == null)
    {
      return;
    }

    tiempoSalidaCaravana += Time.deltaTime;
    float progreso = Mathf.SmoothStep(0f, 1f, tiempoSalidaCaravana / DuracionSalidaVisualCaravana);
    Vector3 descenso = transform.InverseTransformVector(Vector3.down * DescensoVisualCaravana);
    foreach (FadeTransformState estado in graficosSalidaCaravana)
    {
      if (estado.transform == null) continue;
      estado.transform.localScale = estado.escalaOriginal * (1f - progreso);
      estado.transform.localPosition = estado.posicionLocalOriginal + descenso * progreso;
    }

    if (tiempoSalidaCaravana >= DuracionSalidaVisualCaravana)
    {
      DesactivarTodosGraficosNodo();
      RestablecerTransformsSalidaCaravana();
    }
  }

  void RestablecerTransformsSalidaCaravana()
  {
    if (graficosSalidaCaravana == null)
    {
      return;
    }

    foreach (FadeTransformState estado in graficosSalidaCaravana)
    {
      if (estado.transform == null) continue;
      estado.transform.localScale = estado.escalaOriginal;
      estado.transform.localPosition = estado.posicionLocalOriginal;
    }

    graficosSalidaCaravana = null;
  }

  bool DebeOcultarGraficosPorSalidaCaravana()
  {
    CampaignManager campania = CampaignManager.Instance;
    MapaManager mapa = scMapaManager != null ? scMapaManager : campania?.scMapaManager;
    Nodo nodoActual = mapa != null ? mapa.nodoActual : null;
    if (nodoActual == null || graficosSalidaCaravana != null)
    {
      return false;
    }

    if (this == nodoActual)
    {
      return caravanaSaliendoDelNodo && campania != null && campania.MoviendoCaravana;
    }

    // Las conexiones recorridas también se restauran al cargar la partida.
    foreach (CaminoConexion conexion in conexionesSalientes)
    {
      if (conexion != null && conexion.recorridoPorCaravana) return true;
    }

    return false;
  }

  void RefrescarVisualSegunRevelado()
  {
    if (graficosSalidaCaravana != null)
    {
      return;
    }

    if (!visiblePorVision || DebeOcultarGraficosPorSalidaCaravana())
    {
      DesactivarTodosGraficosNodo();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    if (!revelado)
    {
      DesactivarTodosGraficosNodo();
      ActivarVisualBaseNoRevelado();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    AplicarVisualGuardado(numVisualActual, esMisterioso);
    SincronizarVFXPersistentes();
    SincronizarLineaDecorativaNodoFinal();
  }

  public void AplicarEstadoVisualInaccesible(bool inaccesible)
  {
    estadoVisualInaccesible = inaccesible;
    if (bloqueNodoInaccesible == null)
    {
      bloqueNodoInaccesible = new MaterialPropertyBlock();
    }

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("Nodo"))
      {
        continue;
      }

      Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
      for (int i = 0; i < renderers.Length; i++)
      {
        Renderer renderer = renderers[i];
        Material material = renderer != null ? renderer.sharedMaterial : null;
        if (material == null)
        {
          continue;
        }

        bloqueNodoInaccesible.Clear();
        if (material.HasProperty(ShaderColorId))
        {
          Color color = material.GetColor(ShaderColorId);
          float brillo = inaccesible ? OscurecimientoNodoInaccesible : BrilloNodoAccesible;
          color.r *= brillo;
          color.g *= brillo;
          color.b *= brillo;
          bloqueNodoInaccesible.SetColor(ShaderColorId, color);
        }

        if (material.HasProperty(ShaderBaseColorId))
        {
          Color colorBase = material.GetColor(ShaderBaseColorId);
          float brillo = inaccesible ? OscurecimientoNodoInaccesible : BrilloNodoAccesible;
          colorBase.r *= brillo;
          colorBase.g *= brillo;
          colorBase.b *= brillo;
          bloqueNodoInaccesible.SetColor(ShaderBaseColorId, colorBase);
        }

        if (material.HasProperty(ShaderEmissionColorId))
        {
          Color emission = material.GetColor(ShaderEmissionColorId);
          bloqueNodoInaccesible.SetColor(
            ShaderEmissionColorId,
            emission * (inaccesible ? OscurecimientoNodoInaccesible : BrilloNodoAccesible));
        }

        renderer.SetPropertyBlock(bloqueNodoInaccesible);
      }
    }
  }

  bool DebeAplicarFadeVisionNodo()
  {
    return Application.isPlaying
      && estadoVisibilidadCampania == EstadoVisibilidadNodoCampania.EnVision
      && !nodoConFadeVisionAplicado
      && !EsNodoFinalZona()
      && scMapaManager != null
      && scMapaManager.nodoActual != null
      && posXNodo > scMapaManager.nodoActual.posXNodo;
  }

  bool DebeAplicarFadeVisionLinea(Transform linea, Nodo destino)
  {
    if (!Application.isPlaying || linea == null || lineasConFadeVisionAplicado.Contains(linea))
    {
      return false;
    }

    if (destino == null)
    {
      destino = ObtenerDestinoSegunTransformLinea(linea);
    }

    return destino != null
      && scMapaManager != null
      && scMapaManager.nodoActual != null
      && destino.posXNodo > scMapaManager.nodoActual.posXNodo;
  }

  float CalcularRetrasoFadeVision(Nodo destino = null)
  {
    if (scMapaManager == null || scMapaManager.nodoActual == null)
    {
      return 0f;
    }

    int posXObjetivo = destino != null ? destino.posXNodo : posXNodo;
    int posYObjetivo = destino != null ? destino.posYNodo : posYNodo;
    int distanciaX = Mathf.Max(0, posXObjetivo - scMapaManager.nodoActual.posXNodo);
    int distanciaY = Mathf.Abs(posYObjetivo - scMapaManager.nodoActual.posYNodo);
    return Mathf.Min(RetrasoMaximoFadeVision, (distanciaX * RetrasoPasoXFadeVision) + (distanciaY * RetrasoPasoYFadeVision));
  }

  void ProgramarFadeVisionNodo()
  {
    CancelarFadeVisionNodo();
    DesactivarTodosGraficosNodo();
    rutinaFadeVisionNodo = StartCoroutine(FadeInNodoVision(CalcularRetrasoFadeVision(), DuracionFadeVisionNodo));
  }

  IEnumerator FadeInNodoVision(float retraso, float duracion)
  {
    if (retraso > 0f)
    {
      yield return new WaitForSeconds(retraso);
    }

    if (!visiblePorVision || !gameObject.activeInHierarchy)
    {
      rutinaFadeVisionNodo = null;
      yield break;
    }

    RefrescarVisualSegunRevelado();
    List<FadeRendererState> renderers = CapturarRenderersGraficosNodoActivos();
    List<FadeTransformState> transformStates = CapturarTransformsGraficosNodoActivos();
    if (renderers.Count == 0 && transformStates.Count == 0)
    {
      nodoConFadeVisionAplicado = true;
      rutinaFadeVisionNodo = null;
      yield break;
    }

    estadosFadeVisionNodo = renderers;
    estadosFadeVisionTransformNodo = transformStates;
    yield return EjecutarFadeVision(renderers, null, transformStates, duracion);
    estadosFadeVisionNodo = null;
    estadosFadeVisionTransformNodo = null;
    nodoConFadeVisionAplicado = true;
    rutinaFadeVisionNodo = null;
  }

  IEnumerator FadeInLineaVision(Transform linea, float retraso, float duracion)
  {
    if (retraso > 0f)
    {
      yield return new WaitForSeconds(retraso);
    }

    if (linea == null || !lineasPendientesVision.Contains(linea) || !gameObject.activeInHierarchy)
    {
      if (linea != null)
      {
        rutinasFadeVisionLineas.Remove(linea);
      }

      yield break;
    }

    linea.gameObject.SetActive(true);
    OcultarDecoracionSobreCamino(linea);
    List<FadeRendererState> renderers = CapturarRenderersActivos(linea);
    List<FadeCaminoMeshState> caminoMeshes = CapturarCaminoMeshesActivos(linea);
    estadosFadeVisionLineas[linea] = renderers;
    estadosFadeVisionMeshesLineas[linea] = caminoMeshes;

    if (renderers.Count > 0 || caminoMeshes.Count > 0)
    {
      yield return EjecutarFadeVision(renderers, caminoMeshes, null, duracion);
    }
    else
    {
      RestaurarAlphaTransform(linea);
    }

    estadosFadeVisionLineas.Remove(linea);
    estadosFadeVisionMeshesLineas.Remove(linea);
    lineasConFadeVisionAplicado.Add(linea);
    lineasPendientesVision.Remove(linea);
    rutinasFadeVisionLineas.Remove(linea);
  }

  IEnumerator EjecutarFadeVision(List<FadeRendererState> renderers, List<FadeCaminoMeshState> caminoMeshes, List<FadeTransformState> transforms, float duracion)
  {
    AplicarAlphaRenderers(renderers, 0f);
    AplicarAnchoCaminoMeshes(caminoMeshes, 0f);
    AplicarEscalaTransforms(transforms, 0f);
    float tiempo = 0f;
    duracion = Mathf.Max(0.01f, duracion);

    while (tiempo < duracion)
    {
      tiempo += Time.deltaTime;
      float progreso = Mathf.Clamp01(tiempo / duracion);
      AplicarAlphaRenderers(renderers, progreso);
      AplicarAnchoCaminoMeshes(caminoMeshes, progreso);
      AplicarEscalaTransforms(transforms, progreso);
      yield return null;
    }

    AplicarAlphaRenderers(renderers, 1f);
    AplicarAnchoCaminoMeshes(caminoMeshes, 1f);
    AplicarEscalaTransforms(transforms, 1f);
  }

  List<FadeRendererState> CapturarRenderersGraficosNodoActivos()
  {
    List<FadeRendererState> renderers = new List<FadeRendererState>();

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("Nodo") || !child.gameObject.activeInHierarchy)
      {
        continue;
      }

      AgregarRenderersActivos(child, renderers);
    }

    return renderers;
  }

  List<FadeTransformState> CapturarTransformsGraficosNodoActivos()
  {
    List<FadeTransformState> transforms = new List<FadeTransformState>();

    foreach (Transform child in transform)
    {
      if (!child.name.Contains("Nodo") || !child.gameObject.activeInHierarchy)
      {
        continue;
      }

      transforms.Add(new FadeTransformState
      {
        transform = child,
        escalaOriginal = child.localScale,
        posicionLocalOriginal = child.localPosition
      });
    }

    return transforms;
  }

  List<FadeRendererState> CapturarRenderersActivos(Transform raiz)
  {
    List<FadeRendererState> renderers = new List<FadeRendererState>();
    AgregarRenderersActivos(raiz, renderers);
    return renderers;
  }

  List<FadeCaminoMeshState> CapturarCaminoMeshesActivos(Transform raiz)
  {
    List<FadeCaminoMeshState> caminoMeshes = new List<FadeCaminoMeshState>();
    if (raiz == null || !raiz.gameObject.activeInHierarchy)
    {
      return caminoMeshes;
    }

    CaminoMesh[] encontrados = raiz.GetComponentsInChildren<CaminoMesh>(true);
    for (int i = 0; i < encontrados.Length; i++)
    {
      CaminoMesh caminoMesh = encontrados[i];
      if (caminoMesh == null || !caminoMesh.gameObject.activeInHierarchy)
      {
        continue;
      }

      caminoMeshes.Add(new FadeCaminoMeshState
      {
        caminoMesh = caminoMesh,
        anchoOriginal = caminoMesh.GetWidth()
      });
    }

    return caminoMeshes;
  }

  void AgregarRenderersActivos(Transform raiz, List<FadeRendererState> renderers)
  {
    if (raiz == null)
    {
      return;
    }

    Renderer[] encontrados = raiz.GetComponentsInChildren<Renderer>(true);
    for (int i = 0; i < encontrados.Length; i++)
    {
      Renderer renderer = encontrados[i];
      if (renderer == null || !renderer.gameObject.activeInHierarchy)
      {
        continue;
      }

      Material material = renderer.sharedMaterial;
      if (material == null)
      {
        continue;
      }

      bool usaColor = material.HasProperty(ShaderColorId);
      bool usaBaseColor = material.HasProperty(ShaderBaseColorId);
      if (!usaColor && !usaBaseColor)
      {
        continue;
      }

      renderers.Add(new FadeRendererState
      {
        renderer = renderer,
        usaColor = usaColor,
        colorOriginal = usaColor ? material.GetColor(ShaderColorId) : Color.white,
        usaBaseColor = usaBaseColor,
        baseColorOriginal = usaBaseColor ? material.GetColor(ShaderBaseColorId) : Color.white
      });
    }
  }

  public void ForzarMisteriosoTutorial()
  {
    if (EsNodoFinalZona())
    {
      Revelar(false, false);
      return;
    }

    misterioForzadoTutorial = true;
    reveladoPorExpedicionTutorial = false;
    revelandoPorExpedicionTutorial = false;
    revelado = true;
    esMisterioso = true;
    misteriosoPorFueraDeVision = false; // misterio de tutorial: no se revela solo por volver a estar en rango de vision
    numVisualActual = 12;
    RefrescarVisualSegunRevelado();
  }

  void AplicarAlphaRenderers(List<FadeRendererState> renderers, float alphaNormalizado)
  {
    if (renderers == null)
    {
      return;
    }

    float alpha = Mathf.Clamp01(alphaNormalizado);

    for (int i = 0; i < renderers.Count; i++)
    {
      FadeRendererState estado = renderers[i];
      if (estado == null || estado.renderer == null)
      {
        continue;
      }

      bloqueFadeVision.Clear();

      if (estado.usaColor)
      {
        Color color = estado.colorOriginal;
        color.a *= alpha;
        bloqueFadeVision.SetColor(ShaderColorId, color);
      }

      if (estado.usaBaseColor)
      {
        Color colorBase = estado.baseColorOriginal;
        colorBase.a *= alpha;
        bloqueFadeVision.SetColor(ShaderBaseColorId, colorBase);
      }

      estado.renderer.SetPropertyBlock(bloqueFadeVision);
    }
  }

  void AplicarAnchoCaminoMeshes(List<FadeCaminoMeshState> caminoMeshes, float alphaNormalizado)
  {
    // El alpha de los renderers ya resuelve el fade. Reconstruir la malla para
    // animar también el ancho provocaba un RebuildFromLine por camino y frame.
    // Sólo restauramos al final si otro estado llegó a modificarlo.
    if (caminoMeshes == null || alphaNormalizado < 0.999f)
    {
      return;
    }

    for (int i = 0; i < caminoMeshes.Count; i++)
    {
      FadeCaminoMeshState estado = caminoMeshes[i];
      if (estado == null || estado.caminoMesh == null)
      {
        continue;
      }

      if (Mathf.Abs(estado.caminoMesh.GetWidth() - estado.anchoOriginal) <= 0.001f)
      {
        continue;
      }

      estado.caminoMesh.SetWidth(estado.anchoOriginal);
      estado.caminoMesh.RebuildFromLine();
    }
  }

  void AplicarEscalaTransforms(List<FadeTransformState> transforms, float alphaNormalizado)
  {
    if (transforms == null)
    {
      return;
    }

    float escala = Mathf.SmoothStep(0.78f, 1f, Mathf.Clamp01(alphaNormalizado));
    for (int i = 0; i < transforms.Count; i++)
    {
      FadeTransformState estado = transforms[i];
      if (estado == null || estado.transform == null)
      {
        continue;
      }

      estado.transform.localScale = estado.escalaOriginal * escala;
    }
  }

  void RestaurarAlphaGraficosNodoActivos()
  {
    AplicarAlphaRenderers(CapturarRenderersGraficosNodoActivos(), 1f);
  }

  void RestaurarAlphaTransform(Transform raiz)
  {
    AplicarAlphaRenderers(CapturarRenderersActivos(raiz), 1f);
  }

  void CancelarFadeVisionNodo()
  {
    if (rutinaFadeVisionNodo != null)
    {
      StopCoroutine(rutinaFadeVisionNodo);
      rutinaFadeVisionNodo = null;
    }

    AplicarAlphaRenderers(estadosFadeVisionNodo, 1f);
    AplicarEscalaTransforms(estadosFadeVisionTransformNodo, 1f);
    estadosFadeVisionNodo = null;
    estadosFadeVisionTransformNodo = null;
  }

  void CancelarFadeVisionLinea(Transform linea)
  {
    if (linea == null)
    {
      return;
    }

    if (rutinasFadeVisionLineas.TryGetValue(linea, out Coroutine rutina) && rutina != null)
    {
      StopCoroutine(rutina);
      rutinasFadeVisionLineas.Remove(linea);
    }

    if (estadosFadeVisionLineas.TryGetValue(linea, out List<FadeRendererState> renderers))
    {
      AplicarAlphaRenderers(renderers, 1f);
      estadosFadeVisionLineas.Remove(linea);
    }

    if (estadosFadeVisionMeshesLineas.TryGetValue(linea, out List<FadeCaminoMeshState> caminoMeshes))
    {
      AplicarAnchoCaminoMeshes(caminoMeshes, 1f);
      estadosFadeVisionMeshesLineas.Remove(linea);
    }

    lineasPendientesVision.Remove(linea);
  }

  void CancelarTodosLosFadesVision()
  {
    CancelarFadeVisionNodo();

    if (rutinasFadeVisionLineas.Count > 0)
    {
      List<Coroutine> rutinas = new List<Coroutine>(rutinasFadeVisionLineas.Values);
      for (int i = 0; i < rutinas.Count; i++)
      {
        if (rutinas[i] != null)
        {
          StopCoroutine(rutinas[i]);
        }
      }

      rutinasFadeVisionLineas.Clear();
    }

    foreach (List<FadeRendererState> renderers in estadosFadeVisionLineas.Values)
    {
      AplicarAlphaRenderers(renderers, 1f);
    }

    foreach (List<FadeCaminoMeshState> caminoMeshes in estadosFadeVisionMeshesLineas.Values)
    {
      AplicarAnchoCaminoMeshes(caminoMeshes, 1f);
    }

    estadosFadeVisionLineas.Clear();
    estadosFadeVisionMeshesLineas.Clear();
    lineasPendientesVision.Clear();
  }

  bool ActivarVisualPorCodigo(int codigo)
  {

    int indice = -1;
    AplicarEstiloVisualSettlement(codigo == CodigoSettlement);
    switch (codigo)
    {
      case 1: indice = 1; break;  // 1: Combate directo (batalla normal)
      case 2: indice = 2; break;  // 2: Evento aleatorio
      case 3: indice = 3; break;  // 3: Claro tranquilo (posible descanso / efecto benigno)
      case 4: indice = 4; break;  // 4: Asentamiento
      case 5: indice = 5; break;  // 5: Recolección de recursos
      case 6: indice = 6; break;  // 6: Puesto de comercio
      case 7: indice = 7; break;  // 7: Campamento
      case 8: indice = 8; break;  // 8: Combate contra enemigos de élite
      case 10: indice = 8; break; // 10: Batalla final de la zona (visual similar a élite)
      case 11: indice = 9; break; // 11: Zona expuesta (emboscada)
      case 12: indice = 10; break; // 12: Nodo misterioso / posible batalla subterránea
      case 13: indice = 11; break; // 13: Salida del atajo subterráneo
      case 14: indice = 12; break; //14: Santuario
      case 15: indice = 15; break; //15: Ritual Kale'Tav
      case 16: indice = 16; break; //16: Misión de Salvamento
    }


    if (indice < 0 || indice >= transform.childCount) return false;
    Transform visual = transform.GetChild(indice);
    if (codigo == 15) OcultarCirculoRitualHeredado(visual);
    visual.gameObject.SetActive(!DebeOcultarGraficosPorSalidaCaravana());
    return true;
  }

  int ObtenerIndiceVisualPorCodigo(int codigo)
  {
    switch (codigo)
    {
      case 1: return 1;  // 1: Combate directo (batalla normal)
      case 2: return 2;  // 2: Evento aleatorio
      case 3: return 3;  // 3: Claro tranquilo (posible descanso / efecto benigno)
      case 4: return 4;  // 4: Asentamiento
      case 5: return 5;  // 5: Recoleccion de recursos
      case 6: return 6;  // 6: Puesto de comercio
      case 7: return 7;  // 7: Campamento
      case 8: return 8;  // 8: Combate contra enemigos de elite
      case 10: return 8; // 10: Batalla final de la zona (visual similar a elite)
      case 11: return 9; // 11: Zona expuesta (emboscada)
      case 12: return 10; // 12: Nodo misterioso / posible batalla subterranea
      case 13: return 11; // 13: Salida del atajo subterraneo
      case 14: return 12; //14: Santuario
      case 15: return 15; //15: Ritual Kale'Tav
      case 16: return 16; //16: Mision de Salvamento
      default: return -1;
    }
  }

  void AplicarEstiloVisualSettlement(bool destacar)
  {
    if (IndiceVisualSettlement < 0 || IndiceVisualSettlement >= transform.childCount)
    {
      return;
    }

    Transform visualSettlement = transform.GetChild(IndiceVisualSettlement);
    if (visualSettlement == null)
    {
      return;
    }

    if (!escalaSettlementInicializada)
    {
      escalaSettlementOriginal = visualSettlement.localScale;
      escalaSettlementInicializada = true;
    }

    float multiplicador = destacar ? MultiplicadorEscalaSettlement : 1f;
    visualSettlement.localScale = escalaSettlementOriginal * multiplicador;
  }

  public void ActivarNodoVisual(int num, bool esAtajo, bool estabaRevelado, bool permitirNodoMisterioso = true)
  {
    DesactivarGraficosNodo();

    if (!revelandoPorExpedicionTutorial)
    {
      misterioForzadoTutorial = false;
    }
    esMisterioso = false;

    bool esTutorial = UsaConfiguracionTutorial();

    if (esTutorial)
    {
      esAtajo = false;
      num = tipoNodo; // en tutorial no variamos el visual
    }

    if (!esTutorial
      && !EsNodoInicialSinMisterio()
      && !nodoRitual
      && !nodoIncendiado
      && !reveladoPorZonaCartografiada
      && CampaignManager.Instance.DebeForzarTipoNodoMisteriosoPorPresagio(tipoNodo))
    {
      num = 12;
      esMisterioso = true;
      misteriosoPorFueraDeVision = false; // misterio forzado por presagio: no se revela solo por volver a estar en rango de vision
    }
    if (esAtajo) num = 13; // salida atajo

    if (EsNodoFinalZona())
    {
      num = tipoNodo > 0 ? tipoNodo : 10;
      esAtajo = false;
      esMisterioso = false;
      revelado = true;
    }

    numVisualActual = num;
    if (!ActivarVisualPorCodigo(numVisualActual))
      numVisualActual = -1;

    if (CampaignManager.Instance.scMapaManager.nodoActual != null && transform.childCount > 13)
    {
      int nodoenXactual = CampaignManager.Instance.scMapaManager.nodoActual.posXNodo;
      if (nodoenXactual >= posXNodo) { return; } //No activa VFx de revelado en nodos de la misma altura en X

      if (!CampaignManager.Instance.scMapaManager.nodoActual.DestinosPosibles.Contains(this) || esAtajo)
      {
        if (tipoNodo != 16) //no vfx en misión de salvamento
        { transform.GetChild(13).gameObject.SetActive(true); }
      } // vfx de revelado (no inmediatos)
    }

  }

  public void ActivarVfxDescubrimiento()
  {
    if (!gameObject.activeInHierarchy || tipoNodo == 16 || transform.childCount <= 13
      || DebeOcultarGraficosPorSalidaCaravana())
    {
      return;
    }

    transform.GetChild(13).gameObject.SetActive(true);
  }

  public string descripcion;

  void OnEnable()
  {
    if (!Application.isPlaying)
    {
      return;
    }

    // Sincronizar VFX persistentes con estado lógico al reactivar (antes de cualquier early-return)
    //SincronizarVFXPersistentes();
    SincronizarVFXPersistentes();
    Invoke(nameof(SincronizarVFXPersistentes), 0.1f);

    if (tipoNodo == 15 && nodoRitual && numVisualActual == 16)
    {
      numVisualActual = 15;
    }

    if (!visiblePorVision || DebeOcultarGraficosPorSalidaCaravana())
    {
      DesactivarTodosGraficosNodo();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    if (!revelado)
    {
      DesactivarTodosGraficosNodo();
      ActivarVisualBaseNoRevelado();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    int codigoAAplicar = numVisualActual > 0 ? numVisualActual : tipoNodo;
    if (codigoAAplicar <= 0)
    {
      ActivarVisualBaseNoRevelado();
      return;
    }
    DesactivarGraficosNodo();

    bool visualActivado = ActivarVisualPorCodigo(codigoAAplicar);
    if (visualActivado)
    {
      numVisualActual = codigoAAplicar;
    }
    else if (codigoAAplicar != tipoNodo && tipoNodo > 0)
    {
      visualActivado = ActivarVisualPorCodigo(tipoNodo);
      if (visualActivado)
        numVisualActual = tipoNodo;
    }

    if (!visualActivado)
    {
      ActivarVisualBaseNoRevelado();
      SincronizarLineaDecorativaNodoFinal();
      return;
    }

    SincronizarLineaDecorativaNodoFinal();

    if (CampaignManager.Instance != null &&
        CampaignManager.Instance.scMapaManager != null &&
        CampaignManager.Instance.scMapaManager.nodoActual != null &&
        transform.childCount > 13)
    {
      bool esAtajoActivo = numVisualActual == 13;
      int nodoenXactual = CampaignManager.Instance.scMapaManager.nodoActual.posXNodo;
      if (nodoenXactual == posXNodo) { return; } //No activa VFx de revelado en nodos de la misma altura en X
      if (!CampaignManager.Instance.scMapaManager.nodoActual.DestinosPosibles.Contains(this) || esAtajoActivo)
        transform.GetChild(13).gameObject.SetActive(true);
    }
  }

  void OnDisable()
  {
    if (!Application.isPlaying)
    {
      return;
    }

    RestablecerTransformsSalidaCaravana();
    CancelarTodosLosFadesVision();
    RestaurarPreviewHoverCaminosPosibles();
    DesactivarPulsoMovimientoNodo();
  }

  void OnMouseEnter()
  {
    if (DebeIgnorarEventosOnMousePorRaycastManual())
    {
      return;
    }

    ProcesarMouseEnterDesdeRaycast();
  }

  public void ProcesarMouseEnterDesdeRaycast(CaminoConexion atajo = null)
  {
    if ((!visiblePorVision && atajo == null) || DebeOcultarGraficosPorSalidaCaravana()) return;
    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
    cursorSobreNodo = true;
    if (atajo != null || !EsDescubiertoRemoto())
    {
      AplicarPreviewHoverCaminosPosibles(atajo);
    }

    if (TooltipNodos.Instance != null) TooltipNodos.Instance.ShowTooltip(this, atajo);
  }

  void OnMouseExit()
  {
    if (DebeIgnorarEventosOnMousePorRaycastManual())
    {
      return;
    }

    ProcesarMouseExitDesdeRaycast();
  }

  public void ProcesarMouseExitDesdeRaycast()
  {
    cursorSobreNodo = false;
    RestaurarPreviewHoverCaminosPosibles();
    if (TooltipNodos.Instance != null) TooltipNodos.Instance.HideTooltip();
  }

  void AplicarPreviewHoverCaminosPosibles(CaminoConexion atajo)
  {
    if (!gameObject.activeInHierarchy ||
        CampaignManager.Instance == null ||
        CampaignManager.Instance.scMapaManager == null ||
        CampaignManager.Instance.scMapaManager.nodoActual == null)
    {
      return;
    }

    CaminoConexion conexion = atajo ?? CampaignManager.Instance.scMapaManager.nodoActual.ObtenerConexionHacia(this);
    if (conexion == null || (conexion.EsAtajoSubterraneo && atajo == null)
        || conexion.estadoVisual != EstadoVisualCamino.Disponible)
    {
      return;
    }

    RestaurarPreviewHoverCaminosPosibles();
    conexionHoverActiva = conexion;
    conexion.hoverActivo = true;
    AplicarEstadoVisualCamino(conexion, conexion.estadoVisual);
    MostrarCaminoSubterraneoHoverTemporal(conexion);
  }

  void RestaurarPreviewHoverCaminosPosibles()
  {
    if (conexionHoverActiva == null)
    {
      return;
    }

    conexionHoverActiva.hoverActivo = false;
    AplicarEstadoVisualCamino(conexionHoverActiva, conexionHoverActiva.estadoVisual);
    RestaurarCaminoSubterraneoHoverTemporal();
    conexionHoverActiva = null;
  }

  void MostrarCaminoSubterraneoHoverTemporal(CaminoConexion conexion)
  {
    if (conexion == null || !conexion.EsAtajoSubterraneo || conexion.linea == null)
    {
      return;
    }

    lineaHoverTemporalActiva = conexion.linea;
    lineaHoverTemporalEstabaActiva = lineaHoverTemporalActiva.gameObject.activeSelf;
    lineaHoverTemporalMeshEstabaVisible = EstaMeshCaminoVisible(lineaHoverTemporalActiva);

    lineaHoverTemporalActiva.gameObject.SetActive(true);
    MarcaCaminoSubterraneo marcaHover = MarcaCaminoSubterraneo.Asegurar(lineaHoverTemporalActiva, conexion.anchoVisualBase);
    SetMeshCaminoVisible(lineaHoverTemporalActiva, false);
    if (marcaHover != null) marcaHover.Previsualizar(conexion);
    RestaurarAlphaTransform(lineaHoverTemporalActiva);
  }

  void RestaurarCaminoSubterraneoHoverTemporal()
  {
    if (lineaHoverTemporalActiva == null)
    {
      return;
    }

    RestaurarAlphaTransform(lineaHoverTemporalActiva);
    MarcaCaminoSubterraneo.Obtener(lineaHoverTemporalActiva)?.Previsualizar(null);
    SetMeshCaminoVisible(lineaHoverTemporalActiva, lineaHoverTemporalMeshEstabaVisible);
    lineaHoverTemporalActiva.gameObject.SetActive(lineaHoverTemporalEstabaActiva);
    lineaHoverTemporalActiva = null;
    lineaHoverTemporalEstabaActiva = false;
    lineaHoverTemporalMeshEstabaVisible = false;
  }

  bool EstaMeshCaminoVisible(Transform linea)
  {
    if (linea == null)
    {
      return false;
    }

    CaminoMesh caminoMesh = linea.GetComponent<CaminoMesh>();
    MeshRenderer meshRenderer = caminoMesh != null ? caminoMesh.GetMeshRenderer() : linea.GetComponent<MeshRenderer>();
    return meshRenderer != null && meshRenderer.enabled;
  }

  void SetMeshCaminoVisible(Transform linea, bool visible)
  {
    if (linea == null)
    {
      return;
    }

    CaminoMesh caminoMesh = linea.GetComponent<CaminoMesh>();
    if (caminoMesh != null)
    {
      caminoMesh.SetVisible(visible);
      return;
    }

    MeshRenderer meshRenderer = linea.GetComponent<MeshRenderer>();
    if (meshRenderer != null)
    {
      meshRenderer.enabled = visible;
    }
  }


  public void ActivarIncendio()
  {
    if (!PuedeTenerIncendioPersistente())
    {
      nodoIncendiado = false;
      if (transform.childCount > 14)
        transform.GetChild(14).gameObject.SetActive(false);
      return;
    }

    print("ActivarIncendio called");
    MarcarDescubiertoPorMecanicaEspecial();
    nodoIncendiado = true;
    EvaluarConsejoRutaIncendiada();
    if (transform.childCount > 14)
      transform.GetChild(14).gameObject.SetActive(true);

  }

  void EvaluarConsejoRutaIncendiada()
  {
    if (nodoIncendiado && PuedeSenalarAyuda())
      ContextualTips.Request("burning_route_first", transform,
        () => this && nodoIncendiado && PuedeSenalarAyuda());
  }

  public void DesactivarIncendio()
  {
    print("DesactivarIncendio called");
    nodoIncendiado = false;
    if (transform.childCount > 14)
      transform.GetChild(14).gameObject.SetActive(false);
  }

  public void ActivarRitual()
  {
    if (!PuedeTenerRitualPersistente())
    {
      nodoRitual = false;
      if (transform.childCount > 15)
        transform.GetChild(15).gameObject.SetActive(false);
      return;
    }

    print("ActivarRitual called");
    MarcarDescubiertoPorMecanicaEspecial();
    nodoRitual = true;
    if (transform.childCount > 15)
    {
      Transform visual = transform.GetChild(15);
      OcultarCirculoRitualHeredado(visual);
      visual.gameObject.SetActive(true);
    }
  }

  public void DesactivarRitual()
  {
    print("DesactivarRitual called");
    nodoRitual = false;
    if (transform.childCount > 15)
      transform.GetChild(15).gameObject.SetActive(false);
    RestaurarTipoOriginalTrasRitual();
  }

  void RestaurarTipoOriginalTrasRitual()
  {
    if (tipoNodo != 15 || tipoNodoOriginalRitual <= 0)
    {
      return;
    }

    tipoNodo = tipoNodoOriginalRitual;
    tipoNodoOriginalRitual = 0;
    AplicarVisualGuardado(tipoNodo, false);
  }

  static void OcultarCirculoRitualHeredado(Transform visual)
  {
    // El Quad del prefab contiene el círculo. El resto incluye la efigie y los tambores.
    Transform circulo = visual.Find("Quad");
    if (circulo != null) circulo.gameObject.SetActive(false);
  }

  public void SincronizarVFXPersistentes()
  {
    LimpiarEstadosPersistentesNoValidos();

    if (!visiblePorVision || !revelado || DebeOcultarGraficosPorSalidaCaravana())
    {
      if (transform.childCount > 14)
        transform.GetChild(14).gameObject.SetActive(false);
      if (transform.childCount > 15)
        transform.GetChild(15).gameObject.SetActive(false);

      for (int i = 0; i < transform.childCount; i++)
      {
        var child = transform.GetChild(i);
        string name = child.name.ToLowerInvariant();
        if (name.Contains("nodoincendiado") || name.Contains("nodoritual"))
        {
          child.gameObject.SetActive(false);
        }
      }
      return;
    }

    // Fallback por índice (prefab original)
    if (transform.childCount > 14)
      transform.GetChild(14).gameObject.SetActive(nodoIncendiado);
    if (transform.childCount > 15)
    {
      Transform visual = transform.GetChild(15);
      OcultarCirculoRitualHeredado(visual);
      visual.gameObject.SetActive(nodoRitual);
    }

    // Refuerzo por nombre (por si cambia el orden de hijos)
    for (int i = 0; i < transform.childCount; i++)
    {
      var child = transform.GetChild(i);
      string name = child.name.ToLowerInvariant();
      if (name.Contains("nodoincendiado"))
      {
        child.gameObject.SetActive(nodoIncendiado);
      }
      else if (name.Contains("nodoritual"))
      {
        OcultarCirculoRitualHeredado(child);
        child.gameObject.SetActive(nodoRitual);
      }
    }
  }

  void ActivarVisualBaseNoRevelado()
  {
    AplicarEstiloVisualSettlement(false);

    if (transform.childCount == 0)
    {
      return;
    }

    Transform visualBase = transform.GetChild(0);
    if (visualBase == null)
    {
      return;
    }

    visualBase.gameObject.SetActive(!DebeOcultarGraficosPorSalidaCaravana());

    if (visualBase.childCount == 0)
    {
      return;
    }

    // Nedukazal: el marcador de nodo no revelado solo se oculta con la mecanica de luces activa (apagada desde 2026-12-12).
    bool mostrarSubVisual = CampaignManager.Instance == null
      || CampaignManager.Instance.scAtributosZona == null
      || CampaignManager.Instance.scAtributosZona.ID != 3
      || !AtributosZona.MecanicaLucesNedukazal;

    visualBase.GetChild(0).gameObject.SetActive(mostrarSubVisual);
  }

  bool EstaPermitidoEnZona(Nodo nodo, int zonaId)
  {
    if (nodo == null) return false;
    if (zonaId <= 0) return true;
    return nodo.ProhibidoEnZona == null || !nodo.ProhibidoEnZona.Contains(zonaId);
  }

  Nodo ObtenerNodoPermitido(int x, int y, int zonaId)
  {
    if (scContenedorNodos2 == null) return null;
    Nodo destino = scContenedorNodos2.ObtenerNodoSegunXY(x, y);
    if (!EstaPermitidoEnZona(destino, zonaId)) return null;
    return destino;
  }

  bool IntentarConectar(int x, int y, int zonaId, bool esPorAbajo = false)
  {
    Nodo destino = ObtenerNodoPermitido(x, y, zonaId);
    if (destino == null) return false;
    if (!esPorAbajo && CruzariaConexionExistente(destino)) return false;

    if (!esPorAbajo
      && posXNodo > 0
      && DestinosPosibles.Count > 0
      && CampaignManager.Instance != null)
    {
      float multiplicadorBifurcaciones = CampaignManager.Instance.ObtenerMultiplicadorBifurcacionesPresagios();
      if (multiplicadorBifurcaciones < 1f
        && UnityEngine.Random.value >= multiplicadorBifurcaciones)
      {
        return false;
      }
    }

    ConectarConNodo(destino, esPorAbajo);
    return true;
  }

  bool CruzariaConexionExistente(Nodo destino)
  {
    if (destino == null || scContenedorNodos2 == null || destino.posXNodo != posXNodo + 1)
      return false;

    foreach (Nodo otroOrigen in scContenedorNodos2.listTodosNodos)
    {
      if (otroOrigen == null || otroOrigen == this || otroOrigen.posXNodo != posXNodo)
        continue;

      foreach (Nodo otroDestino in otroOrigen.DestinosPosibles)
      {
        if (otroDestino != null &&
            otroDestino.posXNodo == destino.posXNodo &&
            (posYNodo - otroOrigen.posYNodo) * (destino.posYNodo - otroDestino.posYNodo) < 0)
          return true;
      }
    }

    return false;
  }

  void ConectarFallbackSiguienteColumna(int nextX, int zonaId)
  {
    if (scContenedorNodos2 == null) return;

    Nodo mejor = null;
    int mejorDistY = int.MaxValue;

    foreach (Nodo candidato in scContenedorNodos2.listTodosNodos)
    {
      if (candidato == null) continue;
      if (candidato.posXNodo != nextX) continue;
      if (!EstaPermitidoEnZona(candidato, zonaId)) continue;
      if (CruzariaConexionExistente(candidato)) continue;

      int distY = Mathf.Abs(candidato.posYNodo - posYNodo);
      if (distY < mejorDistY)
      {
        mejorDistY = distY;
        mejor = candidato;
        if (mejorDistY == 0) break;
      }
    }

    if (mejor != null)
      ConectarConNodo(mejor);
  }

  public void EsconderSiNedukazal()
  {
    if (CampaignManager.Instance.scAtributosZona.ID == 3 && AtributosZona.MecanicaLucesNedukazal)
    {
      transform.GetChild(0).GetChild(0).gameObject.SetActive(false);
    }
    else
    { transform.GetChild(0).GetChild(0).gameObject.SetActive(true); }
  }
  
  [Header("Convoy")]
public float rotSpeed = 10f;            // suavizado de rotación
public float lookAheadDist = 0.5f;    // "mira" hacia adelante para orientar
internal const float gapDist = 0.66f; // distancia entre vehículos
public void MoverConvoyIntroEnLinea(LineRenderer lr, System.Action alFinalizar, Transform rotacionLiderOverride = null, float progresoInicial = 0f)
{
    AsegurarMapaManagerRuntime();
    if (lr == null || scMapaManager == null || scMapaManager.goCaravana == null)
    {
      alFinalizar?.Invoke();
      return;
    }

    StartCoroutine(MoverConvoyIntroSuave(lr, alFinalizar, rotacionLiderOverride, progresoInicial));
}

public void PrepararConvoyIntroEnLinea(LineRenderer lr, Transform rotacionLiderOverride = null, float progresoInicial = 0f)
{
    AsegurarMapaManagerRuntime();
    if (lr == null || lr.positionCount < 2 || scMapaManager == null || scMapaManager.goCaravana == null)
    {
      return;
    }

    var convoy = new List<(GameObject go, Transform rot)>();
    ConstruirConvoyIntro(convoy, rotacionLiderOverride);
    if (convoy.Count == 0)
    {
      return;
    }

    Vector3[] pts = ObtenerPuntosLineaIntro(lr);
    float[] segLen;
    float[] cumLen;
    CalcularLongitudesLineaIntro(pts, out segLen, out cumLen);
    Vector3[] offsetsIniciales = CalcularOffsetsFormacionIntro(convoy, pts);
    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    float totalLen = cumLen[cumLen.Length - 1];
    float distanciaInicial = totalLen * Mathf.Clamp01(progresoInicial);
    AplicarFormacionIntro(convoy, PointAtDistance(pts, segLen, cumLen, distanciaInicial), PointAtDistance(pts, segLen, cumLen, Mathf.Min(totalLen, distanciaInicial + LookAheadIntroCampania)), offsetsIniciales, mapDecorator, 1f);
}

private IEnumerator MoverConvoyIntroSuave(LineRenderer lr, System.Action alFinalizar, Transform rotacionLiderOverride, float progresoInicial)
{
    var convoy = new List<(GameObject go, Transform rot)>();
    ConstruirConvoyIntro(convoy, rotacionLiderOverride);

    if (lr == null || lr.positionCount < 2 || convoy.Count == 0)
    {
      alFinalizar?.Invoke();
      yield break;
    }

    int n = lr.positionCount;
    Vector3[] pts = ObtenerPuntosLineaIntro(lr);
    float[] segLen;
    float[] cumLen;
    CalcularLongitudesLineaIntro(pts, out segLen, out cumLen);

    float totalLen = cumLen[n - 1];
    if (totalLen <= 0.0001f)
    {
      alFinalizar?.Invoke();
      yield break;
    }

    Vector3[] offsetsIniciales = CalcularOffsetsFormacionIntro(convoy, pts);
    SetAnimacionCaravanaIntro(true);
    SetWalkingFollowersIntro(true);
    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.IniciarSonidoMovimientoCaravanaIntro();
    }

    MapDecorator mapDecorator = ObtenerDecoradorMapa();
    float distanciaInicial = totalLen * Mathf.Clamp01(progresoInicial);
    float longitudRestante = Mathf.Max(0.01f, totalLen - distanciaInicial);
    float duracion = Mathf.Max(1.2f, longitudRestante / Mathf.Max(0.1f, VelocidadIntroCampania));
    float tiempo = 0f;

    while (tiempo < duracion)
    {
      float dt = Mathf.Min(Time.deltaTime, DeltaMaximoIntroCampania);
      tiempo += dt;
      float t = Mathf.Clamp01(tiempo / duracion);
      float progreso = t * t * (3f - 2f * t);
      float leaderS = Mathf.Lerp(distanciaInicial, totalLen, progreso);
      Vector3 posicionLider = PointAtDistance(pts, segLen, cumLen, leaderS);
      Vector3 posicionLiderFutura = PointAtDistance(pts, segLen, cumLen, Mathf.Min(totalLen, leaderS + LookAheadIntroCampania));
      AplicarFormacionIntro(convoy, posicionLider, posicionLiderFutura, offsetsIniciales, mapDecorator, dt);

      yield return null;
    }

    AplicarFormacionIntro(convoy, pts[n - 1], pts[n - 1], offsetsIniciales, mapDecorator, 1f);

    SetAnimacionCaravanaIntro(false);
    SetWalkingFollowersIntro(false);
    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.DetenerSonidoMovimientoCaravanaIntro();
    }
    alFinalizar?.Invoke();
}

void ConstruirConvoyIntro(List<(GameObject go, Transform rot)> convoy, Transform rotacionLiderOverride)
{
    if (convoy == null || scMapaManager == null)
    {
      return;
    }

    void AddIf(GameObject go, bool esLider)
    {
        if (go == null) return;
        int idx = esLider ? 4 : 0;
        Transform rotT = (esLider && rotacionLiderOverride != null) ? rotacionLiderOverride : (go.transform.childCount > idx) ? go.transform.GetChild(idx) : null;
        convoy.Add((go, rotT));
    }

    AddIf(scMapaManager.goCaravana, true);
    AddIf(scMapaManager.goCaravanafollower1, false);
    AddIf(scMapaManager.goCaravanafollower2, false);
    AddIf(scMapaManager.goCaravanafollower3, false);
    AddIf(scMapaManager.goCaravanafollower4, false);
    AddIf(scMapaManager.goCaravanafollower5, false);
    AddIf(scMapaManager.goCaravanafollower6, false);
}

static Vector3[] ObtenerPuntosLineaIntro(LineRenderer lr)
{
    int n = lr.positionCount;
    Vector3[] pts = new Vector3[n];
    for (int i = 0; i < n; i++)
    {
      Vector3 p = lr.GetPosition(i);
      pts[i] = lr.useWorldSpace ? p : lr.transform.TransformPoint(p);
    }

    return pts;
}

static void CalcularLongitudesLineaIntro(Vector3[] pts, out float[] segLen, out float[] cumLen)
{
    int n = pts.Length;
    segLen = new float[n - 1];
    cumLen = new float[n];
    cumLen[0] = 0f;
    for (int i = 0; i < n - 1; i++)
    {
      segLen[i] = Vector3.Distance(pts[i], pts[i + 1]);
      cumLen[i + 1] = cumLen[i] + segLen[i];
    }
}

static Vector3[] CalcularOffsetsFormacionIntro(List<(GameObject go, Transform rot)> convoy, Vector3[] pts)
{
    Vector3 direccionIntro = ObtenerDireccionIntroCampania(pts);
    Vector3 lateralIntro = Vector3.Cross(Vector3.up, direccionIntro).normalized;
    Vector3 posicionLiderInicial = convoy[0].go.transform.position;
    Vector3[] offsetsIniciales = new Vector3[convoy.Count];

    for (int i = 0; i < convoy.Count; i++)
    {
      offsetsIniciales[i] = CalcularOffsetFormacionIntro(convoy[i].go.transform.position - posicionLiderInicial, i, direccionIntro, lateralIntro);
    }

    return offsetsIniciales;
}

void AplicarFormacionIntro(List<(GameObject go, Transform rot)> convoy, Vector3 posicionLider, Vector3 posicionLiderFutura, Vector3[] offsetsIniciales, MapDecorator mapDecorator, float dt)
{
    for (int i = 0; i < convoy.Count; i++)
    {
      Vector3 posicion = AplicarAlturaConvoyIntro(posicionLider + offsetsIniciales[i], mapDecorator);
      convoy[i].go.transform.position = posicion;

      if (convoy[i].rot == null)
      {
        continue;
      }

      Vector3 futuro = AplicarAlturaConvoyIntro(posicionLiderFutura + offsetsIniciales[i], mapDecorator);
      Quaternion target = CalcularRotacionConvoyPorRelieve(posicion, futuro, false);
      if (target == Quaternion.identity)
      {
        continue;
      }

      float k = 1f - Mathf.Exp(-RotacionIntroCampania * dt);
      convoy[i].rot.rotation = Quaternion.Slerp(convoy[i].rot.rotation, target, k);
    }
}

static Vector3 ObtenerDireccionIntroCampania(Vector3[] pts)
{
    for (int i = 0; i < pts.Length - 1; i++)
    {
      Vector3 dir = pts[i + 1] - pts[i];
      dir.y = 0f;
      if (dir.sqrMagnitude > 0.000001f)
      {
        return dir.normalized;
      }
    }

    return Vector3.right;
}

static Vector3 CalcularOffsetFormacionIntro(Vector3 offsetOriginal, int indice, Vector3 direccionIntro, Vector3 lateralIntro)
{
    if (indice == 0)
    {
      return Vector3.zero;
    }

    offsetOriginal.y = 0f;
    float lateral = Mathf.Clamp(Vector3.Dot(offsetOriginal, lateralIntro), -LateralMaximoIntroCampania, LateralMaximoIntroCampania);
    return -direccionIntro * (SeparacionIntroCampania * indice) + lateralIntro * lateral;
}

Vector3 AplicarAlturaConvoyIntro(Vector3 posicion, MapDecorator mapDecorator)
{
    if (mapDecorator != null && mapDecorator.TrySampleSurface(posicion, out var surfacePoint, out _, OffsetConvoyIntroSobreRelieve))
    {
      posicion.y = surfacePoint.y;
    }

    return posicion;
}

void SetAnimacionCaravanaIntro(bool activa)
{
    if (CampaignManager.Instance == null || CampaignManager.Instance.animCaravana == null)
    {
      return;
    }

    CampaignManager.Instance.animCaravana.SetBool("IsWalking", activa);
    CampaignManager.Instance.animCaravana.speed = 1f;
}

void SetWalkingFollowersIntro(bool walking)
{
    if (scMapaManager == null)
    {
      return;
    }

    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower1, walking);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower2, walking);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower3, walking);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower4, walking);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower5, walking);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower6, walking);
}

private IEnumerator MoverConvoyEnLinea(LineRenderer lr, bool viajeSubterraneo = false, bool ejecutarLlegadaCaravana = true, System.Action alFinalizar = null, float velocidadOverride = -1f, Transform rotacionLiderOverride = null, bool salidaVisualYaAnimada = false, float progresoAtajo = 0f)
{
    AsegurarMapaManagerRuntime();
    bool nodoEraMisteriosoAlIniciarViaje = esMisterioso;
    // Ajustes de suavizado (si querés tunear, subilos a fields públicos)
    const float tramoSuavizadoExtremos = 0.18f;
    float easeInTime = 0.28f;       // segundos para acelerar al inicio
    float easeOutDist = 0.6f;       // metros antes del final para frenar líder
    float easeOutTailDist = 0.08f;   // "error" de cola para frenar al final
    float minSpeedFactor = 0.10f;   // piso para que no se quede "cerquita"
    float snapEps = 0.03f;          // snap final del líder (en metros aprox)

    if (lr == null)
    {
      if (!ejecutarLlegadaCaravana) alFinalizar?.Invoke();
      yield break;
    }

    // Convoy ordenado
    var convoy = new List<(GameObject go, Transform rot)>();
    void AddIf(GameObject go, bool esLider)
    {
        if (go == null) return;
        int idx = esLider ? 4 : 0; // tu setup
        Transform rotT = (esLider && rotacionLiderOverride != null) ? rotacionLiderOverride : (go.transform.childCount > idx) ? go.transform.GetChild(idx) : null;
        convoy.Add((go, rotT));
    }

    AddIf(scMapaManager.goCaravana, true);
    AddIf(scMapaManager.goCaravanafollower1, false);
    AddIf(scMapaManager.goCaravanafollower2, false);
    AddIf(scMapaManager.goCaravanafollower3, false);
    AddIf(scMapaManager.goCaravanafollower4, false);
    AddIf(scMapaManager.goCaravanafollower5, false);
    AddIf(scMapaManager.goCaravanafollower6, false);

    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower1, true);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower2, true);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower3, true);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower4, true);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower5, true);
    SetWalkingConvoyIfPresent(scMapaManager.goCaravanafollower6, true);

    int m = convoy.Count;
    float velocidadBaseMovimiento = velocidadOverride > 0f ? velocidadOverride : velocidadMovimiento;
    if (m == 0)
    {
      if (!ejecutarLlegadaCaravana) alFinalizar?.Invoke();
      yield break;
    }

    var undergroundRenderers = new List<Renderer>();
    var undergroundRendererInitialStates = new List<bool>();
    var rangosRenderersVagon = new List<Vector2Int>();
    bool[] vagonOculto = null;
    NodoVisualRework vistaEntrada = null, vistaSalida = null;
    BarricadaBosque.Acceso entrada = null, salida = null;
    float largoOriginal = 0f;
    float tamVagon = 0.5f;
    int capaFx = lr != null ? lr.gameObject.layer : 0;
    GameObject markerGO = null;
    Vector3 markerBaseScale = new Vector3(0.24f, 0.24f, 0.24f);
    const float markerYOffset = 0.2f;
    const float markerPulseSpeed = 8f;
    const float markerPulseAmp = 0.1f;
    const float pitchSubterraneoMax = 7f;
    const float overlayAlphaMax = 0.322f; // +15% más oscuro
    GameObject overlayGO = null;
    Image overlayImage = null;
    UndergroundAudioFxState undergroundAudioFx = null;

    // Puntos del camino en WORLD
    int n = lr.positionCount;
    if (n < 2)
    {
      if (!ejecutarLlegadaCaravana) alFinalizar?.Invoke();
      yield break;
    }

    Vector3[] pts = new Vector3[n];
    for (int i = 0; i < n; i++)
    {
        Vector3 p = lr.GetPosition(i);
        pts[i] = lr.useWorldSpace ? p : lr.transform.TransformPoint(p);
    }

    // En una reanudación regional, usar el origen real de la ruta, no la posición
    // intermedia del carro: deformaría la curva y volvería a cobrar el tramo andado.
    bool reanudaRegional = ejecutarLlegadaCaravana && progresoAtajo > 0f &&
      conexionLlegada != null && (conexionLlegada.regional != null || conexionLlegada.longitudSinSeparacion > .001f)
      && vieneDeNodo != null;
    if (viajeSubterraneo && vieneDeNodo != null)
    {
      vistaEntrada = NodoVisualRework.Asegurar(vieneDeNodo);
      vistaSalida = NodoVisualRework.Asegurar(this);
      entrada = vistaEntrada.PrepararCueva(false,true);
      salida = vistaSalida.PrepararCueva(true,true);
      AjustarExtremosTrayectoConvoy(pts, vieneDeNodo.transform.position, transform.position, tramoSuavizadoExtremos);
      pts = BarricadaBosque.Acceso.Trayecto(entrada,salida,pts,out largoOriginal);
      n = pts.Length;
    }
    else
    {
      viajeSubterraneo = false;
      var inicioReal = reanudaRegional ? vieneDeNodo.transform.position : convoy[0].go.transform.position;
      AjustarExtremosTrayectoConvoy(pts, inicioReal, transform.position, tramoSuavizadoExtremos);
    }

    // Longitudes acumuladas del tramo
    float[] segLen = new float[n - 1];
    float[] cumLen = new float[n];
    cumLen[0] = 0f;
    for (int i = 0; i < n - 1; i++)
    {
        float L = Vector3.Distance(pts[i], pts[i + 1]);
        segLen[i] = L;
        cumLen[i + 1] = cumLen[i] + L;
    }

    float totalLen = cumLen[n - 1];
    if (totalLen <= 0.0001f)
    {
      if (!ejecutarLlegadaCaravana) alFinalizar?.Invoke();
      yield break;
    }
    if (ejecutarLlegadaCaravana && vieneDeNodo != null && vieneDeNodo != this)
    {
      vieneDeNodo.IniciarSalidaVisualCaravana(salidaVisualYaAnimada);
    }

    float duracionDesvanecidoSonido = Mathf.Lerp(0.08f, 0.2f, Mathf.InverseLerp(2.5f, 9f, totalLen));

    // Gap desde el Inspector (no lo pises con un local)
    float gap = Mathf.Max(0.0001f, gapDist);
    easeInTime = Mathf.Lerp(0.24f, 0.4f, Mathf.InverseLerp(2.5f, 9f, totalLen));
    easeOutDist = Mathf.Clamp(totalLen * 0.07f, 0.2f, 0.45f);
    easeOutTailDist = Mathf.Clamp(gap * 0.28f, 0.04f, 0.12f);
    minSpeedFactor = 0.18f;
    snapEps = 0.0001f;

    if (viajeSubterraneo)
    {
      for (int i = 0; i < convoy.Count; i++)
      {
        int inicioRango = undergroundRenderers.Count;
        RegistrarRenderersSubterraneos(convoy[i].rot, undergroundRenderers, undergroundRendererInitialStates);
        rangosRenderersVagon.Add(new Vector2Int(inicioRango, undergroundRenderers.Count - inicioRango));
      }
      vagonOculto = new bool[convoy.Count];
      tamVagon = CalcularTamanoVagonSubterraneo(undergroundRenderers, rangosRenderersVagon);
      markerGO = GetOrCreateUndergroundTravelMarker();
      // La oscuridad bajo tierra la da la vision reducida (MapaManager.EstablecerVisionSubterranea),
      // ya no el tinte marron de pantalla completa.
      undergroundAudioFx = PrepararAudioSubterraneo();
      ActualizarAudioSubterraneo(undergroundAudioFx, 0f);
    }


    // Trail del líder: seed con estado actual (cola -> ... -> líder) para cero teleports
    var trailPos = new List<Vector3>(256);
    var trailRot = new List<Quaternion>(256);
    var trailS   = new List<float>(256);

    for (int i = m - 1; i >= 0; i--)
    {
        Vector3 p = convoy[i].go.transform.position;
        Quaternion r = (convoy[i].rot != null) ? convoy[i].rot.rotation : Quaternion.identity;

        if (trailPos.Count == 0)
        {
            trailPos.Add(p);
            trailRot.Add(r);
            trailS.Add(0f);
        }
        else
        {
            float add = Vector3.Distance(trailPos[trailPos.Count - 1], p);
            trailPos.Add(p);
            trailRot.Add(r);
            trailS.Add(trailS[trailS.Count - 1] + add);
        }
    }

    // "odómetro" de cada follower sobre el TRAIL (esto es lo que permite que sigan moviéndose al final)
    float[] followerS = new float[m];
    for (int i = 0; i < m; i++)
        followerS[i] = ProjectDistanceOnTrail(trailPos, trailS, convoy[i].go.transform.position);

    // Arrancamos líder en su proyección al tramo nuevo
    float leaderS = viajeSubterraneo || reanudaRegional
      ? totalLen * progresoAtajo : ProjectDistanceOnPolyline(pts, cumLen, convoy[0].go.transform.position);
    // Distancia visual distinta, tiempo y avance de la simulación originales.
    if (ejecutarLlegadaCaravana && conexionLlegada != null)
    {
      if (conexionLlegada.regional != null) largoOriginal = conexionLlegada.regional.LongitudLogica;
      else if (conexionLlegada.longitudSinSeparacion > .001f) largoOriginal = conexionLlegada.longitudSinSeparacion;
    }
    float factorRuta = largoOriginal > .001f ? totalLen/largoOriginal : 1;
    float umbralEntrada = viajeSubterraneo ? entrada.longitud : 0;
    float umbralSalida = viajeSubterraneo ? totalLen-salida.longitud : totalLen;
    float Interior(float s) => Mathf.Min(s-umbralEntrada,umbralSalida-s);
    float inicioSenda = trailS[trailS.Count-1]-leaderS;
    if (viajeSubterraneo && leaderS>0)
      for (int i=1;i<m;i++) followerS[i]=Mathf.Max(inicioSenda, inicioSenda+leaderS-gap*i);
    float inicioVisual = leaderS;
    float distanciaVisualAnterior = leaderS;
    bool suavizarMarcha = ejecutarLlegadaCaravana && !viajeSubterraneo && CampaignManager.Instance != null;
    float rampaVisual = suavizarMarcha ? Mathf.Min((totalLen - leaderS) * .28f, easeOutDist * 1.6f) : 0f;
    // La corrección se anula en los extremos y en el tramo de crucero.
    // El reloj y los eventos siguen usando la distancia lógica del viaje.
    static float DistanciaVisualConvoy(float distancia, float inicio, float fin, float rampa)
    {
        if (rampa <= .0001f) return distancia;
        float cerca = Mathf.Min(distancia - inicio, fin - distancia);
        if (cerca <= 0f || cerca >= rampa) return distancia;
        float k = 1f - cerca / rampa;
        float ajuste = .78f * cerca * k * k * k;
        return distancia - inicio < fin - distancia ? distancia - ajuste : distancia + ajuste;
    }


    const float minSampleDist = 0.02f;
    float maxTrailBack = gap * (m - 1) + 2.0f;

    float elapsed = 0f;
    float horasViajeTranscurridas = 0f;
    bool tiempoViajeFinalizado = false;
    bool leaderArrived = false;
    bool sonidoMovimientoDesvanecido = false;
    float speedFactorSmoothed = 0f;
    const float speedSmooth = 10f; // subí a 12-16 si aún hay tirán
    
    try
    {
      while (true)
      {
      float dt = Time.deltaTime;
      elapsed += dt;
      bool leaderArrivedPrevio = leaderArrived;

      // Factor de aceleración inicial
      float easeIn = (easeInTime <= 0.0001f) ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / easeInTime));

      // Factor de frenado (líder) o drenado (cola)
      float easeOutFactor;

      if (!leaderArrived)
      {
        float remaining = totalLen - leaderS;

        // Snap para que no quede "cerquita"
        if (remaining <= snapEps)
        {
          leaderS = totalLen;
          leaderArrived = true;
          remaining = 0f;
        }

        // 1 lejos, 0 cerca del final
        easeOutFactor = (easeOutDist <= 0.0001f)
            ? 1f
            : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(remaining / easeOutDist));
      }
      else
      {
        // Drenado: si la cola todavía tiene error grande, seguimos a buena velocidad;
        // si el error es chico, frenamos suave.
        float headTrailS2 = trailS[trailS.Count - 1];
        float maxErr = 0f;

        for (int i = 1; i < m; i++)
        {
          float targetS = headTrailS2 - gap * i;
          if (targetS < trailS[0]) targetS = trailS[0];
          float err = Mathf.Abs(followerS[i] - targetS);
          if (err > maxErr) maxErr = err;
        }

        easeOutFactor = (easeOutTailDist <= 0.0001f)
            ? 1f
            : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(maxErr / easeOutTailDist));
      }

      float speedFactorTarget = Mathf.Max(minSpeedFactor, easeIn * easeOutFactor);
      float speedFloor = Mathf.Lerp(0f, minSpeedFactor, easeIn);
      speedFactorTarget = Mathf.Max(speedFloor, easeIn * easeOutFactor);

// suavizado exponencial independiente del FPS
float kSpeed = 1f - Mathf.Exp(-speedSmooth * dt);
speedFactorSmoothed = Mathf.Lerp(speedFactorSmoothed, speedFactorTarget, kSpeed);

float velocidadDinamica = velocidadBaseMovimiento;
if (ejecutarLlegadaCaravana && CampaignManager.Instance != null)
{
    velocidadDinamica = CampaignManager.Instance.ObtenerVelocidadViajeUnidadesPorHora(
        conexionLlegada,
        CampaignManager.Instance.ObtenerHoraActual(),
        false);
}
// Velocidad de caravana elegida en opciones: la caravana avanza mas rapido y el tiempo de juego pasa en la misma proporcion,
// asi el viaje consume las mismas horas en menos tiempo real.
float dtViaje = dt;
if (ejecutarLlegadaCaravana && CampaignManager.Instance != null)
{
    dtViaje = dt * GameSpeedSettings.CaravanMultiplier;
    // El atajo sigue cobrando menos horas, sin acelerar el convoy en pantalla.
    if (conexionLlegada != null && conexionLlegada.EsAtajoSubterraneo)
        dtViaje *= CampaignManager.MultiplicadorDuracionAtajoSubterraneo;
}
// El desvío visual conserva la duración lógica de la conexión.
float step = Mathf.Max(0f, velocidadDinamica) * dtViaje * factorRuta;

if (ejecutarLlegadaCaravana && !leaderArrived && CampaignManager.Instance != null)
{
    float horasAvanzadas = Mathf.Min(dtViaje, Mathf.Max(0f, totalLen - leaderS) / Mathf.Max(0.001f, velocidadDinamica * factorRuta));
    CampaignManager.Instance.AvanzarTiempoDuranteViaje(horasAvanzadas);
    horasViajeTranscurridas += horasAvanzadas;
}


      // Mover líder hasta el final (luego se queda)
      if (!leaderArrived)
      {
        leaderS = Mathf.MoveTowards(leaderS, totalLen, step);
        if (totalLen - leaderS <= snapEps)
        {
          leaderS = totalLen;
          leaderArrived = true;
        }
      }

      if (ejecutarLlegadaCaravana && leaderArrived && !leaderArrivedPrevio && !sonidoMovimientoDesvanecido && CampaignManager.Instance != null)
      {
        CampaignManager.Instance.DesvanecerSonidoMovimientoCaravana(duracionDesvanecidoSonido);
        CampaignManager.Instance.RegistrarFinViaje(horasViajeTranscurridas);
        tiempoViajeFinalizado = true;
        sonidoMovimientoDesvanecido = true;
      }

      float distanciaVisual = DistanciaVisualConvoy(leaderS, inicioVisual, totalLen, rampaVisual);
      float pasoSeguidores = suavizarMarcha && !leaderArrivedPrevio
          ? Mathf.Max(0f, distanciaVisual - distanciaVisualAnterior) : step;
      distanciaVisualAnterior = distanciaVisual;
      Vector3 leaderPosCamino = PointAtDistance(pts, segLen, cumLen, distanciaVisual);
      float progresoLlegada = totalLen <= 0.0001f ? 1f : Mathf.Clamp01(leaderS / totalLen);
      if (nodoEraMisteriosoAlIniciarViaje
          && PuedeEspantarBandadaDuranteViaje(viajeSubterraneo, ejecutarLlegadaCaravana))
      {
        bool emboscadaEnemigaAnticipada = false;
        if (EsCombateConChanceEmboscada()
            && progresoLlegada >= Mathf.Clamp(momentoAvisoEmboscadaBandada, 0.35f, 0.70f)
            && CampaignManager.Instance != null)
        {
          emboscadaEnemigaAnticipada = CampaignManager.Instance.PrepararEmboscadaViajeAnticipada(this) == 1;
        }

        bool momentoMisterioAlcanzado = progresoLlegada
          >= Mathf.Clamp(momentoBandadaEscapeMisterio, 0.55f, 0.98f);
        if (emboscadaEnemigaAnticipada || momentoMisterioAlcanzado)
        {
          RevelarTipoDuranteAproximacionBandada();
          if (BandadasBosqueArdiente.IntentarLanzarBandadaEscape(transform.position, leaderPosCamino))
          {
            bandadaEscapeActivada = true;
          }
        }
      }

      float offsetYSubterraneo = 0f;

      if (viajeSubterraneo)
      {
        float interior = Interior(leaderS);
        bool ocultarAhora = interior > .19f;

        if (markerGO != null)
        {
          markerGO.SetActive(ocultarAhora);
          if (ocultarAhora)
          {
            float pulse = 1f + markerPulseAmp * Mathf.Sin(elapsed * markerPulseSpeed);
            markerGO.transform.localScale = markerBaseScale * (pulse * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.64f,interior)));
            markerGO.transform.position = leaderPosCamino + Vector3.up * markerYOffset;
          }
        }

        float intensidadSubterranea = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.22f,.92f,interior));
        ActualizarAudioSubterraneo(undergroundAudioFx, intensidadSubterranea);
        if (scMapaManager != null)
        {
          scMapaManager.EstablecerVisionSubterranea(Mathf.Lerp(1f, MultiplicadorVisionSubterranea, intensidadSubterranea));
        }
        offsetYSubterraneo = -BarricadaBosque.Acceso.Hundimiento(interior);
      }

      Vector3 leaderPos = leaderPosCamino;
      leaderPos.y += offsetYSubterraneo;
      convoy[0].go.transform.position = leaderPos;

      // Rotación del líder por tangente
      Quaternion leaderRot = Quaternion.identity;
      if (convoy[0].rot != null)
      {
        float vista = viajeSubterraneo ? .13f : lookAheadDist;
        float sAtras = Mathf.Max(distanciaVisual - vista, 0f);
        float sF = Mathf.Min(distanciaVisual + vista, totalLen);
        Vector3 posAtras = PointAtDistance(pts, segLen, cumLen, sAtras);
        Vector3 posF = PointAtDistance(pts, segLen, cumLen, sF);
        float pitchSubterraneo = viajeSubterraneo ? pitchSubterraneoMax *
          (leaderS-umbralEntrada < umbralSalida-leaderS ? 1 : -1) *
          Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.48f,0,Interior(leaderS))) : 0;

        Vector3 origenRotacion = leaderPos;
        Vector3 destinoRotacion = posF;

        if ((destinoRotacion - origenRotacion).sqrMagnitude <= 0.000001f)
        {
          origenRotacion = posAtras;
          destinoRotacion = leaderPos;
        }

        Quaternion target = CalcularRotacionConvoyPorRelieve(origenRotacion, destinoRotacion, viajeSubterraneo);
        if (viajeSubterraneo && target != Quaternion.identity)
        {
          target *= Quaternion.Euler(pitchSubterraneo, 0f, 0f);
        }

        if (target != Quaternion.identity)
        {
          float k = 1f - Mathf.Exp(-rotSpeed * dt);
          convoy[0].rot.rotation = Quaternion.Slerp(convoy[0].rot.rotation, target, k);
        }
        leaderRot = convoy[0].rot.rotation;
      }

      // Guardar sample del líder en el trail (siempre consistente)
Vector3 lastPos = trailPos[trailPos.Count - 1];
float moved = Vector3.Distance(lastPos, leaderPos);

// si el líder realmente se movió, agregamos un sample nuevo
if (moved > 0.00001f)
{
    trailPos.Add(leaderPos);
    trailRot.Add(leaderRot);
    trailS.Add(viajeSubterraneo ? inicioSenda+leaderS : trailS[trailS.Count - 1]+moved);
}
else
{
    // si no se movió, actualizamos rot/pos por prolijidad
    trailPos[trailPos.Count - 1] = leaderPos;
    trailRot[trailRot.Count - 1] = leaderRot;
}


      float headTrailS = trailS[trailS.Count - 1];

      // Followers: avanzan por el trail con su propio odómetro (esto permite "terminar" después)
      bool allFollowersAtTarget = true;

      for (int i = 1; i < m; i++)
      {
        float targetS = headTrailS - gap * i;
        if (targetS < trailS[0]) targetS = trailS[0];

        followerS[i] = Mathf.MoveTowards(followerS[i], targetS, pasoSeguidores);

        SampleTrail(trailPos, trailRot, trailS, followerS[i], out var p, out var r);
        // Al cargar no hay historial de curvas. Reconstruir la pose desde el odómetro.
        if (viajeSubterraneo && followerS[i] >= inicioSenda)
        {
          float s = followerS[i]-inicioSenda;
          p = PointAtDistance(pts,segLen,cumLen,s);
          var frente = PointAtDistance(pts,segLen,cumLen,Mathf.Min(totalLen,s+.13f));
          r = CalcularRotacionConvoyPorRelieve(p,frente,true);
          float inclinacion = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.48f,0,Interior(s)));
          r *= Quaternion.Euler((s-umbralEntrada < umbralSalida-s ? 1 : -1)*pitchSubterraneoMax*inclinacion,0,0);
          p.y -= BarricadaBosque.Acceso.Hundimiento(Interior(s));
        }
        convoy[i].go.transform.position = p;

        if (convoy[i].rot != null)
        {
          float k = 1f - Mathf.Exp(-rotSpeed * dt);
          convoy[i].rot.rotation = Quaternion.Slerp(convoy[i].rot.rotation, r, k);
        }

        if (Mathf.Abs(followerS[i] - targetS) > 0.01f)
          allFollowersAtTarget = false;
      }

      // Atajo subterraneo: cada carro entra y sale por la boca del tunel segun SU avance.
      if (viajeSubterraneo && vagonOculto != null)
      {
        for (int i = 0; i < m; i++)
        {
          float avance = i==0 ? leaderS : followerS[i]-inicioSenda;
          bool ocultar = Interior(avance) > .19f;
          if (ocultar == vagonOculto[i])
          {
            continue;
          }

          vagonOculto[i] = ocultar;
          SetRenderersVisibleRango(undergroundRenderers, undergroundRendererInitialStates, rangosRenderersVagon[i], !ocultar);

          // Al reanudar un viaje guardado los carros arrancan lejos de la boca: sin efectos ahi.
          if (Mathf.Abs(Interior(avance)-.19f)>.46f) continue;
          var boca = ocultar ? entrada : salida;
          if (i==0) CaminoSubterraneoFx.Sacudir(tamVagon * IntensidadSacudidaBoca * .62f,.32f);
          CaminoSubterraneoFx.Polvo(boca.boca+boca.frente*.14f,tamVagon,i==0?11:5,capaFx);
        }
      }

      // Recorte del trail
      while (trailS.Count > 2 && (headTrailS - trailS[0]) > maxTrailBack)
      {
        trailS.RemoveAt(0);
        trailPos.RemoveAt(0);
        trailRot.RemoveAt(0);

        // Clamp por si justo recortaste "debajo" de algún follower
        for (int i = 1; i < m; i++)
          if (followerS[i] < trailS[0]) followerS[i] = trailS[0];
      }

      // Salida: líder llegó y cola drenó
      if (leaderArrived && allFollowersAtTarget)
        break;

      yield return null;
      }

      // Snap final líder al último punto exacto del LR
      convoy[0].go.transform.position = pts[n - 1];
    }
    finally
    {
      if (viajeSubterraneo)
      {
        RestaurarRenderers(undergroundRenderers, undergroundRendererInitialStates);
        if (markerGO != null) markerGO.SetActive(false);
        AplicarTinteSubterraneo(overlayImage, 0f, overlayAlphaMax);
        RestaurarAudioSubterraneo(undergroundAudioFx);
        if (overlayGO != null) Destroy(overlayGO);
        if (vistaEntrada) vistaEntrada.TerminarCruce();
        if (vistaSalida) vistaSalida.TerminarCruce();
        if (scMapaManager != null) scMapaManager.EstablecerVisionSubterranea(1f);
      }
    }

    if (ejecutarLlegadaCaravana)
    {
      if (!tiempoViajeFinalizado && CampaignManager.Instance != null)
      {
        CampaignManager.Instance.RegistrarFinViaje(horasViajeTranscurridas);
      }
      LlegoCaravana();
    }
    else
    {
      alFinalizar?.Invoke();
    }
}

bool PuedeEspantarBandadaDuranteViaje(bool viajeSubterraneo, bool ejecutarLlegadaCaravana)
{
    if (bandadaEscapeActivada
        || nodoDespejado
        || posXNodo <= 1
        || viajeSubterraneo
        || !ejecutarLlegadaCaravana
        || EsSettlement()
        || !BandadasBosqueArdiente.SistemaEscapeActivo())
    {
      return false;
    }

    return CampaignManager.Instance != null;
}

bool EsCombateConChanceEmboscada()
{
    return tipoNodo == 1 || tipoNodo == 8;
}

void RevelarTipoDuranteAproximacionBandada()
{
    if (!esMisterioso)
    {
      return;
    }

    RevelarCompletamente();
    ActivarVfxDescubrimiento();
}

void AsegurarMapaManagerRuntime()
{
    if (scMapaManager != null)
    {
      return;
    }

    if (CampaignManager.Instance != null)
    {
      scMapaManager = CampaignManager.Instance.scMapaManager;
    }
}

// Helper: proyecta posición al TRAIL (polilínea) y devuelve "s"
private static void SetWalkingConvoyIfPresent(GameObject go, bool walking)
{
    if (go == null || go.transform.childCount == 0)
    {
      return;
    }

    Animator animator = go.transform.GetChild(0).GetComponent<Animator>();
    if (animator != null)
    {
      animator.SetBool("IsWalking", walking);
    }
}

private static void AjustarExtremosTrayectoConvoy(Vector3[] pts, Vector3 origenReal, Vector3 destinoReal, float tramoSuavizado)
{
    if (pts == null || pts.Length == 0)
    {
        return;
    }

    if (pts.Length == 1)
    {
        pts[0] = destinoReal;
        return;
    }

    Vector3 offsetInicio = origenReal - pts[0];
    Vector3 offsetFin = destinoReal - pts[pts.Length - 1];

    if (offsetInicio.sqrMagnitude <= 0.000001f && offsetFin.sqrMagnitude <= 0.000001f)
    {
        return;
    }

    float blend = Mathf.Clamp01(tramoSuavizado);
    float blendSeguro = Mathf.Max(0.0001f, blend);
    int ultimo = pts.Length - 1;

    for (int i = 0; i <= ultimo; i++)
    {
        float t = i / (float)ultimo;
        float pesoInicio = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / blendSeguro));
        float pesoFin = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / blendSeguro));
        pts[i] += offsetInicio * pesoInicio + offsetFin * pesoFin;
    }

    pts[0] = origenReal;
    pts[ultimo] = destinoReal;
}

private static float ProjectDistanceOnTrail(List<Vector3> trailPos, List<float> trailS, Vector3 worldPos)
{
    Vector3 p = worldPos; p.y = 0f;
    float bestS = trailS[0];
    float bestD2 = float.PositiveInfinity;

    for (int i = 0; i < trailPos.Count - 1; i++)
    {
        Vector3 a = trailPos[i]; a.y = 0f;
        Vector3 b = trailPos[i + 1]; b.y = 0f;

        Vector3 ab = b - a;
        float ab2 = Vector3.Dot(ab, ab);
        if (ab2 <= 0.000001f) continue;

        float t = Vector3.Dot(p - a, ab) / ab2;
        t = Mathf.Clamp01(t);

        Vector3 proj = a + ab * t;
        float d2 = (p - proj).sqrMagnitude;

        if (d2 < bestD2)
        {
            bestD2 = d2;
            float segL = Mathf.Sqrt(ab2);
            bestS = trailS[i] + segL * t;
        }
    }

    return bestS;
}


// Helpers (los mismos de antes)
private static float ProjectDistanceOnPolyline(Vector3[] pts, float[] cumLen, Vector3 worldPos)
{
    Vector3 p = worldPos; p.y = 0f;

    float bestS = 0f;
    float bestD2 = float.PositiveInfinity;

    for (int i = 0; i < pts.Length - 1; i++)
    {
        Vector3 a = pts[i]; a.y = 0f;
        Vector3 b = pts[i + 1]; b.y = 0f;

        Vector3 ab = b - a;
        float ab2 = Vector3.Dot(ab, ab);
        if (ab2 <= 0.000001f) continue;

        float t = Vector3.Dot(p - a, ab) / ab2;
        t = Mathf.Clamp01(t);

        Vector3 proj = a + ab * t;
        float d2 = (p - proj).sqrMagnitude;

        if (d2 < bestD2)
        {
            bestD2 = d2;
            float segL = Mathf.Sqrt(ab2);
            bestS = cumLen[i] + segL * t;
        }
    }

    return bestS;
}

private static Vector3 PointAtDistance(Vector3[] pts, float[] segLen, float[] cumLen, float s)
{
    if (s <= 0f) return pts[0];
    float total = cumLen[cumLen.Length - 1];
    if (s >= total) return pts[pts.Length - 1];

    for (int i = 0; i < segLen.Length; i++)
    {
        float a = cumLen[i];
        float b = cumLen[i + 1];
        if (s > b) continue;

        float L = segLen[i];
        if (L <= 0.000001f) return pts[i];

        float t = (s - a) / L;
        return Vector3.Lerp(pts[i], pts[i + 1], t);
    }

    return pts[pts.Length - 1];
}

private static void SampleTrail(
    List<Vector3> pos,
    List<Quaternion> rot,
    List<float> s,
    float targetS,
    out Vector3 outPos,
    out Quaternion outRot)
{
    int last = s.Count - 1;

    if (targetS <= s[0]) { outPos = pos[0]; outRot = rot[0]; return; }
    if (targetS >= s[last]) { outPos = pos[last]; outRot = rot[last]; return; }

    int j = 1;
    while (j < s.Count && s[j] < targetS) j++;

    int a = j - 1;
    int b = j;

    float t = Mathf.InverseLerp(s[a], s[b], targetS);
    outPos = Vector3.Lerp(pos[a], pos[b], t);
    outRot = Quaternion.Slerp(rot[a], rot[b], t);
}

private static void RegistrarRenderersSubterraneos(Transform root, List<Renderer> renderers, List<bool> enabledInicial)
{
  if (root == null) return;

  Renderer[] encontrados = root.GetComponentsInChildren<Renderer>(true);
  for (int i = 0; i < encontrados.Length; i++)
  {
    Renderer r = encontrados[i];
    if (r == null) continue;

    renderers.Add(r);
    enabledInicial.Add(r.enabled);
  }
}

private static void SetRenderersVisible(List<Renderer> renderers, bool visible)
{
  if (renderers == null) return;

  for (int i = 0; i < renderers.Count; i++)
  {
    Renderer r = renderers[i];
    if (r == null) continue;
    r.enabled = visible;
  }
}

private static void SetRenderersVisibleRango(List<Renderer> renderers, List<bool> enabledInicial, Vector2Int rango, bool visible)
{
  if (renderers == null) return;

  int fin = Mathf.Min(renderers.Count, rango.x + rango.y);
  for (int i = Mathf.Max(0, rango.x); i < fin; i++)
  {
    Renderer r = renderers[i];
    if (r == null) continue;
    bool estabaHabilitado = enabledInicial == null || i >= enabledInicial.Count || enabledInicial[i];
    r.enabled = visible && estabaHabilitado;
  }
}

// Tamano horizontal del carro lider: escala bocas, polvo y sacudida sin depender de las unidades del mapa.
private static float CalcularTamanoVagonSubterraneo(List<Renderer> renderers, List<Vector2Int> rangos)
{
  if (renderers == null || rangos == null || rangos.Count == 0) return 0.5f;

  Vector2Int rango = rangos[0];
  bool hayBounds = false;
  Bounds bounds = new Bounds();
  int fin = Mathf.Min(renderers.Count, rango.x + rango.y);
  for (int i = Mathf.Max(0, rango.x); i < fin; i++)
  {
    Renderer r = renderers[i];
    if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
    if (!hayBounds)
    {
      bounds = r.bounds;
      hayBounds = true;
    }
    else
    {
      bounds.Encapsulate(r.bounds);
    }
  }

  if (!hayBounds) return 0.5f;
  return Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z), 0.15f, 3f);
}


private static void RestaurarRenderers(List<Renderer> renderers, List<bool> enabledInicial)
{
  if (renderers == null || enabledInicial == null) return;
  int n = Mathf.Min(renderers.Count, enabledInicial.Count);

  for (int i = 0; i < n; i++)
  {
    Renderer r = renderers[i];
    if (r == null) continue;
    r.enabled = enabledInicial[i];
  }
}


public int ObtenerVisualCodeActual()
{
  return numVisualActual;
}

public int ObtenerCodigoMarcadorCampania()
{
  Nodo actual = scMapaManager != null ? scMapaManager.nodoActual : null;
  // La boca del túnel tiene visibilidad propia, no es el nodo normal.
  if (actual != null && !UsaConfiguracionTutorial() && actual != this
      && EsAtajoSubterraneoVigente(actual.ObtenerConexionHacia(this)))
    return CodigoMarcadorSalidaSubterranea;

  if (!revelado) return 0;
  if (actual == this && !UsaConfiguracionTutorial())
  {
    foreach (CaminoConexion conexion in conexionesSalientes)
      if (EsAtajoSubterraneoVigente(conexion)) return CodigoMarcadorEntradaSubterranea;
  }

  // El código guardado de un atajo ya descartado no debe volver a crear una salida.
  if (numVisualActual == CodigoMarcadorSalidaSubterranea)
    return tipoNodo;
  return numVisualActual > 0 ? numVisualActual : tipoNodo;
}

internal static bool EsAtajoSubterraneoVigente(CaminoConexion conexion)
{
  return conexion != null && conexion.EsAtajoSubterraneo && !conexion.recorridoPorCaravana
    && conexion.destino != null && conexion.destino.gameObject.activeInHierarchy;
}

public bool ObtenerEstadoMisterioso()
{
  return esMisterioso;
}

public bool ObtenerAtajoSubterraneoPendiente()
{
  return atajoSubterraneoPendiente;
}


private static GameObject CrearOverlayViajeSubterraneo(out Image overlayImage)
{
  overlayImage = null;

  GameObject canvasGO = new GameObject("UndergroundTravelOverlay", typeof(Canvas));
  Canvas canvas = canvasGO.GetComponent<Canvas>();
  canvas.renderMode = RenderMode.ScreenSpaceOverlay;
  canvas.sortingOrder = 8000;

  GameObject tintGO = new GameObject("Tint", typeof(RectTransform), typeof(Image));
  tintGO.transform.SetParent(canvasGO.transform, false);

  RectTransform rt = tintGO.GetComponent<RectTransform>();
  rt.anchorMin = Vector2.zero;
  rt.anchorMax = Vector2.one;
  rt.offsetMin = Vector2.zero;
  rt.offsetMax = Vector2.zero;

  overlayImage = tintGO.GetComponent<Image>();
  overlayImage.raycastTarget = false;
  overlayImage.color = new Color(0.2f, 0.12f, 0.06f, 0f);

  return canvasGO;
}

private static void AplicarTinteSubterraneo(Image overlayImage, float intensidad, float alphaMax)
{
  if (overlayImage == null) return;

  Color c = overlayImage.color;
  c.a = Mathf.Clamp01(intensidad) * Mathf.Clamp01(alphaMax);
  overlayImage.color = c;
}

private static AudioListener ObtenerAudioListenerActivo()
{
  if (Camera.main != null)
  {
    AudioListener mainListener = Camera.main.GetComponent<AudioListener>();
    if (mainListener != null) return mainListener;
  }

  return Object.FindObjectOfType<AudioListener>();
}

private static UndergroundAudioFxState PrepararAudioSubterraneo()
{
  AudioListener listener = ObtenerAudioListenerActivo();
  if (listener == null) return null;

  GameObject go = listener.gameObject;
  var estado = new UndergroundAudioFxState();

  estado.reverb = go.GetComponent<AudioReverbFilter>();
  if (estado.reverb == null)
  {
    estado.reverb = go.AddComponent<AudioReverbFilter>();
    estado.createdReverb = true;
  }
  estado.reverbWasEnabled = estado.reverb.enabled;
  estado.reverbPresetBefore = estado.reverb.reverbPreset;
  estado.reverb.enabled = true;

  estado.lowPass = go.GetComponent<AudioLowPassFilter>();
  if (estado.lowPass == null)
  {
    estado.lowPass = go.AddComponent<AudioLowPassFilter>();
    estado.createdLowPass = true;
  }
  estado.lowPassWasEnabled = estado.lowPass.enabled;
  estado.lowPassCutoffBefore = estado.lowPass.cutoffFrequency;
  estado.lowPassResonanceBefore = estado.lowPass.lowpassResonanceQ;
  estado.lowPass.enabled = true;

  estado.echo = go.GetComponent<AudioEchoFilter>();
  if (estado.echo == null)
  {
    estado.echo = go.AddComponent<AudioEchoFilter>();
    estado.createdEcho = true;
  }
  estado.echoWasEnabled = estado.echo.enabled;
  estado.echoWetBefore = estado.echo.wetMix;
  estado.echoDryBefore = estado.echo.dryMix;
  estado.echoDelayBefore = estado.echo.delay;
  estado.echoDecayBefore = estado.echo.decayRatio;
  estado.echo.enabled = true;

  return estado;
}

private static void ActualizarAudioSubterraneo(UndergroundAudioFxState estado, float intensidad)
{
  if (estado == null) return;

  float blend = Mathf.Clamp01(intensidad);

  if (estado.reverb != null)
  {
    estado.reverb.enabled = blend > 0.001f;
    estado.reverb.reverbPreset = AudioReverbPreset.Cave;
  }

  if (estado.lowPass != null)
  {
    estado.lowPass.enabled = blend > 0.001f;
    estado.lowPass.cutoffFrequency = Mathf.Lerp(22000f, 1200f, blend);
    estado.lowPass.lowpassResonanceQ = Mathf.Lerp(1f, 1.15f, blend);
  }

  if (estado.echo != null)
  {
    estado.echo.enabled = blend > 0.001f;
    estado.echo.wetMix = Mathf.Lerp(0f, 0.25f, blend);
    estado.echo.dryMix = 1f;
    estado.echo.delay = Mathf.Lerp(30f, 140f, blend);
    estado.echo.decayRatio = Mathf.Lerp(0f, 0.18f, blend);
  }
}

private static void RestaurarAudioSubterraneo(UndergroundAudioFxState estado)
{
  if (estado == null) return;

  if (estado.reverb != null)
  {
    if (estado.createdReverb)
      Object.Destroy(estado.reverb);
    else
    {
      estado.reverb.reverbPreset = estado.reverbPresetBefore;
      estado.reverb.enabled = estado.reverbWasEnabled;
    }
  }

  if (estado.lowPass != null)
  {
    if (estado.createdLowPass)
      Object.Destroy(estado.lowPass);
    else
    {
      estado.lowPass.cutoffFrequency = estado.lowPassCutoffBefore;
      estado.lowPass.lowpassResonanceQ = estado.lowPassResonanceBefore;
      estado.lowPass.enabled = estado.lowPassWasEnabled;
    }
  }

  if (estado.echo != null)
  {
    if (estado.createdEcho)
      Object.Destroy(estado.echo);
    else
    {
      estado.echo.wetMix = estado.echoWetBefore;
      estado.echo.dryMix = estado.echoDryBefore;
      estado.echo.delay = estado.echoDelayBefore;
      estado.echo.decayRatio = estado.echoDecayBefore;
      estado.echo.enabled = estado.echoWasEnabled;
    }
  }
}

private static GameObject GetOrCreateUndergroundTravelMarker()
{
  if (undergroundTravelMarker != null) return undergroundTravelMarker;

  undergroundTravelMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
  undergroundTravelMarker.name = "UndergroundTravelMarker";
  undergroundTravelMarker.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);

  Collider col = undergroundTravelMarker.GetComponent<Collider>();
  if (col != null) Object.Destroy(col);

  Renderer renderer = undergroundTravelMarker.GetComponent<Renderer>();
  if (renderer != null)
  {
    Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Additive");
    if (shader == null) shader = ShaderCache.Find("Unlit/Color");
    if (shader == null) shader = ShaderCache.Find("Standard");

    Material markerMaterial = new Material(shader);
    markerMaterial.color = new Color(0.62f, 0.98f, 0.76f, 0.85f);
    renderer.sharedMaterial = markerMaterial;
    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    renderer.receiveShadows = false;
  }

  undergroundTravelMarker.SetActive(false);
  return undergroundTravelMarker;
}




}



