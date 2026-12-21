using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TutorialPresenter : MonoBehaviour
{
  private const string DefaultLocalizationPath = "Tutoriales/TutorialVerticalSlice_Textos";
  private const string NarratorMutedKey = "TutorialNuevo_NarradorSilenciado";
  private const float NarratorMusicDuckingMaxVolume = 0.15f;
  private const float NarratorTextAudioDurationFactor = 0.85f;

  [SerializeField] private TutorialLocalizationTable localizationTable;
  [SerializeField] private GameObject panelRoot;
  [SerializeField] private GameObject combatPanelRoot;
  [SerializeField] private TextMeshProUGUI titleText;
  [SerializeField] private TextMeshProUGUI narratorText;
  [SerializeField] private TextMeshProUGUI bodyText;
  [SerializeField] private TextMeshProUGUI combatTitleText;
  [SerializeField] private TextMeshProUGUI combatNarratorText;
  [SerializeField] private TextMeshProUGUI combatBodyText;
  [SerializeField] private TMP_SpriteAsset inlineSpriteAsset;
  [SerializeField] private bool autoUseCampaignInlineSprites = true;
  [SerializeField] private bool animateNarratorText = true;
  [SerializeField, Min(1f)] private float narratorCharactersPerSecond = 45f;
  [SerializeField] private bool showNextAfterNarration = true;
  [SerializeField] private bool hidePanelWhileCampaignTravels = true;
  [SerializeField] private bool fitPanelInsideParent = true;
  [SerializeField, Min(0f)] private float panelViewportMargin = 24f;
  [SerializeField] private GameObject nextButtonRoot;
  [SerializeField] private Button nextButton;
  [SerializeField] private Button backButton;
  [SerializeField] private Button skipButton;
  [SerializeField] private Button muteButton;
  [SerializeField] private Button replayButton;
  [SerializeField] private AudioSource narratorAudioSource;
  [SerializeField, Min(0f)] private float narratorVolumeMultiplier = 2.875f;
  [SerializeField] private Graphic muteStateGraphic;
  [SerializeField] private Color muteColor = new Color(0.55f, 0.55f, 0.55f, 1f);
  [SerializeField] private Color unmuteColor = Color.white;
  [SerializeField] private GameObject mutedIndicator;
  [SerializeField] private GameObject unmutedIndicator;
  [SerializeField] private RectTransform highlight;
  [SerializeField] private RectTransform pointer;
  [SerializeField] private GameObject inputBlocker;

  private RawImage brilloObjetivo;
  private Material materialBrilloObjetivo;

  private TutorialDirector director;
  private RectTransform panelRootRect;
  private RectTransform combatPanelRootRect;
  private GameObject activePanelRoot;
  private RectTransform activePanelRootRect;
  private TextMeshProUGUI activeTitleText;
  private TextMeshProUGUI activeNarratorText;
  private TextMeshProUGUI activeBodyText;
  private AudioClip currentNarratorAudio;
  private Coroutine narratorTextCoroutine;
  private Coroutine revealNextButtonCoroutine;
  private Coroutine narratorMusicDuckingCoroutine;
  private int narratorTextTotalCharacters;
  private TutorialStep currentStep;
  private bool hiddenForCampaignTravel;
  private bool ocultoPorVentanaDeCampania;
  private bool hideUntilRestRandomEvent;
  private bool narratorMuted;
  private bool panelLayoutCached;
  private TutorialInputBlockerRaycastFilter inputBlockerRaycastFilter;
  private Vector2 panelOriginalAnchorMin;
  private Vector2 panelOriginalAnchorMax;
  private Vector2 panelOriginalPivot;
  private Vector2 panelOriginalAnchoredPosition;
  private Vector2 panelOriginalSizeDelta;
  private Vector3 panelOriginalScale;
  private TutorialTarget inputBlockerPassthroughTarget;
  private string inputBlockerTargetId = string.Empty;

  private void Reset()
  {
    AutoBindReferences();
  }

  private void Awake()
  {
    AutoBindReferences();
    SetActive(highlight != null ? highlight.gameObject : null, false);
    narratorMuted = PlayerPrefs.GetInt(NarratorMutedKey, 0) != 0;
  }

  private readonly List<RaycastResult> raycastsAyudaTutorial = new();
  private PointerEventData punteroAyudaTutorial;
  private int recursoDebajoDelBloqueador;
  // Códigos propios (no son de TooltipRecursoEntrar): clima y Aliento Negro también muestran su ayuda bajo el bloqueador.
  private const int AyudaClima = 100;
  private const int AyudaAliento = 101;

  private static void MostrarAyudaBajoBloqueador(CampaignManager campania, int recurso, bool mostrar)
  {
    if (recurso == AyudaClima) campania.ActivartooltipClima(mostrar ? 1 : 0);
    else if (recurso == AyudaAliento) campania.ActivarTooltipAlientoNegro(mostrar ? 1 : 0);
    else if (mostrar) campania.TooltipRecursoEntrar(recurso);
    else campania.TooltipRecursoSalir();
  }

  private void RevisarAyudaDeRecursos()
  {
    int recurso = 0;
    var campania = CampaignManager.Instance;
    if (currentStep != null && inputBlocker && inputBlocker.activeInHierarchy &&
        campania && !campania.VistaExploradoresActiva && !campania.DebeBloquearPaneoCamaraCampania() &&
        EventSystem.current is EventSystem eventos)
    {
      if (punteroAyudaTutorial == null) punteroAyudaTutorial = new PointerEventData(eventos);
      punteroAyudaTutorial.position = EntradaPuntero.Posicion;
      raycastsAyudaTutorial.Clear();
      eventos.RaycastAll(punteroAyudaTutorial, raycastsAyudaTutorial);
      // Solo prestar el hover cuando el bloqueador sea el primer receptor; nunca reenviar clics.
      if (raycastsAyudaTutorial.Count > 0 && raycastsAyudaTutorial[0].gameObject == inputBlocker)
      {
        for (int i = 1; i < raycastsAyudaTutorial.Count; i++)
        {
          if (raycastsAyudaTutorial[i].module is not GraphicRaycaster) continue;
          for (Transform t = raycastsAyudaTutorial[i].gameObject.transform; t; t = t.parent)
          {
            if (t.name == "AlientoNegroWidget") { recurso = AyudaAliento; break; }
            if (!t.parent || t.parent.name is not ("V2-BarraSuperior" or "V2-PanelViaje")) continue;
            recurso = t.name switch
            {
              "CEsperanza" => 1, "CCiviles" => 2, "CSuministros" => 3, "CMateriales" => 4,
              "CCarga" => 5, "COro" => 6, "CFatiga" => 7, "CClima" => AyudaClima, _ => 0
            };
            break;
          }
          break;
        }
      }
    }
    if (recurso == recursoDebajoDelBloqueador) return;
    if (recursoDebajoDelBloqueador != 0 && campania) MostrarAyudaBajoBloqueador(campania, recursoDebajoDelBloqueador, false);
    recursoDebajoDelBloqueador = recurso;
    if (recurso != 0 && campania) MostrarAyudaBajoBloqueador(campania, recurso, true);
  }

  private void Update()
  {
    RevisarAyudaDeRecursos();
    if (narratorTextCoroutine != null && EntradaPuntero.GetMouseButtonDown(0))
    {
      RevealNarratorTextImmediately();
      RevealNextButtonNow();
    }
  }

  private void OnEnable()
  {
    Canvas.preWillRenderCanvases += SincronizarResolucion;
    TutorialEvents.EventEmitted += OnTutorialEvent;
  }

  private void OnDisable()
  {
    if (recursoDebajoDelBloqueador != 0 && CampaignManager.Instance)
      MostrarAyudaBajoBloqueador(CampaignManager.Instance, recursoDebajoDelBloqueador, false);
    recursoDebajoDelBloqueador = 0;
    Canvas.preWillRenderCanvases -= SincronizarResolucion;
    TutorialEvents.EventEmitted -= OnTutorialEvent;
    ClearInputBlockerTarget();
    SetActive(inputBlocker, false);
    SetActive(highlight != null ? highlight.gameObject : null, false);
    OcultarBrilloObjetivo();
  }

  private void OnDestroy()
  {
    Destroy(materialBrilloObjetivo);
    if (brilloObjetivo != null)
    {
      Destroy(brilloObjetivo.gameObject);
    }
  }

  private Vector2Int ultimoTamano;
  private void SincronizarResolucion()
  {
    if (currentStep == null || !vistaAscua || ultimoTamano == new Vector2Int(Screen.width,Screen.height)) return;
    LateUpdate();
  }

  private void LateUpdate()
  {
    ultimoTamano = new Vector2Int(Screen.width,Screen.height);
    CampaignManager campania = CampaignManager.Instance;
    if (campania != null && (campania.VistaExploradoresActiva ||
        (campania.scAdministradorEscenas != null && campania.scAdministradorEscenas.OcultarTutorialDuranteEntradaBatalla)))
    {
      ocultoPorVentanaDeCampania = true;
      SetTutorialVisualsVisible(false);
      return;
    }

    if (ocultoPorVentanaDeCampania)
    {
      ocultoPorVentanaDeCampania = false;
      SetTutorialVisualsVisible(currentStep != null && !hiddenForCampaignTravel);
    }

    if (currentStep != null && !hiddenForCampaignTravel)
    {
      if (ShouldHideNodeTargetVisualsForCampaignMenu())
      {
        SetActive(highlight != null ? highlight.gameObject : null, false);
        SetActive(pointer != null ? pointer.gameObject : null, false);
        OcultarBrilloObjetivo();
      }
      else
      {
        VincularRetratoNivelDelTutorial();
        PositionTargetVisuals(currentStep);
      }
    }

    RefreshInputBlockerTargetIfNeeded();
  }

  private void VincularRetratoNivelDelTutorial()
  {
    if (currentStep?.id != "postbatalla2") return;
    string id = currentStep.targetId;
    if (TutorialTarget.Find(id) is TutorialTarget objetivo && objetivo &&
        objetivo.GetComponentInParent<btnPersonaje>() != null) return;
    var barra = CampaignManager.Instance?.goCanvas?.transform.Find("V2-BarraPersonajes");
    if (!barra) return;
    foreach (var boton in barra.GetComponentsInChildren<btnPersonaje>())
    {
      // Es el mismo recluta al que el propio boton deja subir de nivel en este paso.
      if (boton.personajeRepresentado && boton.personajeRepresentado.IDClase == 4 &&
          boton.RectRetratoTutorial is RectTransform retrato && retrato.gameObject.activeInHierarchy)
      {
        TutorialTarget.Vincular(retrato,id);
        return;
      }
    }
  }

  public void Configure(TutorialDirector tutorialDirector)
  {
    if (director == tutorialDirector)
    {
      return;
    }

    director = tutorialDirector;
    AutoBindReferences();
    ApplyInlineSpriteAsset();

    if (nextButton != null)
    {
      nextButton.onClick.RemoveListener(OnNextClicked);
      nextButton.onClick.AddListener(OnNextClicked);
    }

    if (backButton != null)
    {
      backButton.onClick.RemoveListener(OnBackClicked);
      backButton.onClick.AddListener(OnBackClicked);
    }

    if (skipButton != null && !UsesSameButton(skipButton, nextButton) && !UsesSameButton(skipButton, backButton))
    {
      skipButton.onClick.RemoveListener(OnSkipClicked);
      skipButton.onClick.AddListener(OnSkipClicked);
    }

    if (muteButton != null)
    {
      muteButton.onClick.RemoveListener(OnMuteClicked);
      muteButton.onClick.AddListener(OnMuteClicked);
    }

    if (replayButton != null)
    {
      replayButton.onClick.RemoveListener(OnReplayClicked);
      replayButton.onClick.AddListener(OnReplayClicked);
    }

    UpdateMuteVisualState();
  }

  public void Show(TutorialStep step, bool canGoBack)
  {
    if (step == null)
    {
      Hide();
      return;
    }

    currentStep = step;
    hiddenForCampaignTravel = false;
    ConfigureInputBlockerTarget(step);
    AudioClip narratorAudio = GetNarratorAudioForCurrentLanguage(step);
    SelectActivePanel(step);
    vistaAscua = null;
    if (ShouldShowPanel(step) && activePanelRootRect && TutorialAscua.Leer(step.id, out var ficha))
    {
      StopRevealNextButtonDelay();
      StopNarratorTextAnimation();
      SetActive(panelRoot, activePanelRoot == panelRoot);
      SetActive(combatPanelRoot, activePanelRoot == combatPanelRoot);
      SetActive(inputBlocker, step.inputBlockMode != TutorialInputBlockMode.None);
      vistaAscua = TutorialAscua.Instalar(activePanelRootRect);
      MostrarGuia(ficha,narratorAudio);
      PlayNarratorAudio(narratorAudio);
      PositionTargetVisuals(step);
      ArrangeTutorialLayers();
      if (hideUntilRestRandomEvent && CurrentStepWaitsForEvent(TutorialEventNames.CampaignRestRandomEventContinued))
      {
        hiddenForCampaignTravel = true;
        SetTutorialVisualsVisible(false);
      }
      return;
    }
    ApplyPanelPresentation(step);
    if (step.presentationMode != TutorialPresentationMode.Full)
    {
      FitActivePanelInsideParent();
    }
    ConfigurePanelContentVisibility(step);
    SetActive(panelRoot, activePanelRoot == panelRoot && ShouldShowPanel(step));
    SetActive(combatPanelRoot, activePanelRoot == combatPanelRoot && ShouldShowPanel(step));
    SetActive(inputBlocker, step.inputBlockMode != TutorialInputBlockMode.None);
    ArrangeTutorialLayers();

    if (activeTitleText != null)
    {
      TipografiaInterfaz.Asignar(activeTitleText, TipografiaInterfaz.Nombre);
      activeTitleText.text = Translate(step.titleKey);
    }

    if (activeBodyText != null)
    {
      TipografiaInterfaz.Asignar(activeBodyText, TipografiaInterfaz.Detalle);
      activeBodyText.text = Translate(step.bodyKey);
    }

    if (activeNarratorText != null)
    {
      ShowNarratorText(Translate(step.narratorKey), narratorAudio);
    }

    ApplyInlineSpriteAsset();
    ConfigureNextButtonVisibility(step, narratorAudio);
    SetActive(backButton != null ? backButton.gameObject : null, step.canGoBack && canGoBack);
    if (skipButton != null && !UsesSameButton(skipButton, nextButton) && !UsesSameButton(skipButton, backButton))
    {
      SetActive(skipButton.gameObject, step.canSkip);
    }
    PositionTargetVisuals(step);
    PlayNarratorAudio(narratorAudio);
    UpdateMuteVisualState();
    ArrangeTutorialLayers();

    if (hideUntilRestRandomEvent && CurrentStepWaitsForEvent(TutorialEventNames.CampaignRestRandomEventContinued))
    {
      hiddenForCampaignTravel = true;
      SetTutorialVisualsVisible(false);
    }
  }

  private TutorialAscua vistaAscua;

  private void MostrarGuia(TutorialAscua.Ficha ficha, AudioClip clip)
  {
    var paso = currentStep;
    System.Action continuar = paso.showNextButton ? OnNextClicked : null;
    string opcion = null;
    System.Action secundaria = null;
    if (paso.id is "MenuPersonaje2" or "Alforjas2" or "SequitosExit")
    {
      continuar = CerrarMenuGuiado;
    }
    if (paso.id == "Intro")
    {
      opcion = BitacoraTextos.T("Salir del tutorial","Leave tutorial","Sair do tutorial","退出教程");
      secundaria = () => vistaAscua.Mostrar(new TutorialAscua.Ficha(new[]{
        "salir", BitacoraTextos.T("¿Volver al menú?","Return to the menu?","Voltar ao menu?","返回主菜单？"),
        BitacoraTextos.T("Se interrumpirá este viaje.","This journey will end.","Esta viagem terminará.","本次旅程将结束。")}),
        () => { MostrarGuia(ficha,clip); vistaAscua.EnfocarConsulta(false); }, opcion, OnSkipClicked,
        vuelta:BitacoraTextos.T("Cancelar","Cancel","Cancelar","取消"));
    }
    if (paso.id == "Alforjas2" && CampaignManager.Instance && TutorialAscua.Leer(paso.id,out var baseCarga))
    {
      int carga = CampaignManager.Instance.GetCargaLlevadaActual(out int capacidad);
      string cifras = BitacoraTextos.T("Carga","Load","Carga","载重") + "   " + carga + " / " + capacidad;
      ficha = new TutorialAscua.Ficha(new[]{ficha.id,ficha.titulo,baseCarga.cuerpo+"\n"+cifras,ficha.orden});
    }
    string relato = (Translate(paso.narratorKey) ?? "").Trim().Trim('“','”','«','»').Trim();
    relato = System.Text.RegularExpressions.Regex.Replace(relato, @"\s+", " ");
    if (relato == paso.narratorKey) relato = "";
    int anterior = paso.canGoBack && director && director.ActiveDefinition
      ? IndiceDeLecturaAnterior(director.ActiveDefinition.GetStepIndex(paso.id)) : -1;
    vistaAscua.Mostrar(ficha,continuar,opcion,secundaria,relato,clip ? OnMuteClicked : null,
      clip ? OnReplayClicked : null,narratorMuted,paso.presentationMode == TutorialPresentationMode.Compact,
      anterior >= 0 ?
        () => ConsultarAnterior(anterior, () => {
          MostrarGuia(ficha,clip);
          vistaAscua.EnfocarConsulta(true);
        }) : null, navegar:paso.inputBlockMode == TutorialInputBlockMode.All && continuar != null);
  }

  // Repasar nunca vuelve a ejecutar órdenes, compras ni eventos de un paso anterior.
  private int IndiceDeLecturaAnterior(int desde)
  {
    var ruta = director.ActiveDefinition;
    for (int i = ruta.GetPreviousActiveStepIndex(desde-1); i >= 0; i = ruta.GetPreviousActiveStepIndex(i-1))
      if (TutorialAscua.Leer(ruta.GetStep(i).id,out _)) return i;
    return -1;
  }

  private void ConsultarAnterior(int indice,System.Action volver)
  {
    if (!TutorialAscua.Leer(director.ActiveDefinition.GetStep(indice).id,out var ficha)) { volver(); return; }
    var lectura = new TutorialAscua.Ficha(new[]{ficha.id,ficha.titulo,
      ficha.cuerpo + (ficha.orden.Length>0 ? " " + ficha.orden : "")});
    int anterior = IndiceDeLecturaAnterior(indice);
    void MostrarLectura()
    {
      vistaAscua.Mostrar(lectura,volver,
        anterior>=0 ? BitacoraTextos.T("Anterior","Previous","Anterior","上一步") : null,
        anterior>=0 ? () => ConsultarAnterior(anterior, () => { MostrarLectura(); vistaAscua.EnfocarConsulta(false); }) : null,
        vuelta:BitacoraTextos.T("Volver","Back","Voltar","返回"));
    }
    MostrarLectura();
  }

  private void CerrarMenuGuiado()
  {
    var m = CampaignManager.Instance?.scMenuCaravana;
    if (!m || currentStep == null) return;
    switch (currentStep.id)
    {
      case "MenuPersonaje2": if (m.MenuPersonajesEstaAbierto()) m.AbrirMenuPersonajesDesdeHotkey(); break;
      case "Alforjas2": if (m.MenuMejorasEstaAbierto()) m.AbrirMenuMejorasDesdeHotkey(); break;
      case "SequitosExit": if (m.MenuSequitosEstaAbierto()) m.AbrirMenuSequitosDesdeHotkey(); break;
    }
  }

  public void Hide()
  {
    vistaAscua = null;
    ClearInputBlockerTarget();
    currentStep = null;
    StopRevealNextButtonDelay();
    StopNarratorTextAnimation();
    StopNarratorAudio();
    SetActive(panelRoot, false);
    SetActive(combatPanelRoot, false);
    SetActive(inputBlocker, false);
    SetActive(highlight != null ? highlight.gameObject : null, false);
    SetActive(pointer != null ? pointer.gameObject : null, false);
    OcultarBrilloObjetivo();
  }

  public void StopCurrentStepNarration()
  {
    StopRevealNextButtonDelay();
    StopNarratorTextAnimation();
    StopNarratorAudio();
  }

  private string Translate(string key)
  {
    return localizationTable != null ? localizationTable.Get(key) : key;
  }

  private void AutoBindReferences()
  {
    if (localizationTable == null)
    {
      localizationTable = Resources.Load<TutorialLocalizationTable>(DefaultLocalizationPath);
    }

    if (panelRoot == null)
    {
      Transform panel = FindChild("PanelTutorial");
      panelRoot = panel != null ? panel.gameObject : gameObject;
    }

    if (panelRootRect == null && panelRoot != null)
    {
      panelRootRect = panelRoot.GetComponent<RectTransform>();
    }

    if (combatPanelRoot == null)
    {
      Transform combatPanel = FindChild("PanelTutorialCombate") ?? FindChild("CombatPanelTutorial");
      combatPanelRoot = combatPanel != null ? combatPanel.gameObject : null;
    }

    if (combatPanelRootRect == null && combatPanelRoot != null)
    {
      combatPanelRootRect = combatPanelRoot.GetComponent<RectTransform>();
    }

    if (activePanelRoot == null)
    {
      activePanelRoot = panelRoot;
      activePanelRootRect = panelRootRect;
      activeTitleText = titleText;
      activeNarratorText = narratorText;
      activeBodyText = bodyText;
    }

    if (titleText == null)
    {
      titleText = FindText("Titulo");
    }

    if (bodyText == null)
    {
      bodyText = FindText("Cuerpo");
    }

    if (narratorText == null)
    {
      narratorText = FindText("Narrador");
    }

    if (combatPanelRoot != null)
    {
      if (combatTitleText == null)
      {
        combatTitleText = FindTextIn(combatPanelRoot, "Titulo");
      }

      if (combatBodyText == null)
      {
        combatBodyText = FindTextIn(combatPanelRoot, "Cuerpo");
      }

      if (combatNarratorText == null)
      {
        combatNarratorText = FindTextIn(combatPanelRoot, "Narrador");
      }
    }

    if (nextButton == null)
    {
      nextButton = FindButton("btnSiguiente");
    }

    if (nextButtonRoot == null)
    {
      nextButtonRoot = nextButton != null ? nextButton.gameObject : FindChildGameObject("btnSiguiente");
    }

    if (nextButton == null && nextButtonRoot != null)
    {
      nextButton = nextButtonRoot.GetComponent<Button>() ?? nextButtonRoot.GetComponentInChildren<Button>(true);
    }

    if (backButton == null)
    {
      backButton = FindButton("btnAnterior");
    }

    if (skipButton == null)
    {
      skipButton = FindButton("btnOmitir");
    }

    if (muteButton == null)
    {
      muteButton = FindButton("btnMute");
    }

    if (replayButton == null)
    {
      replayButton = FindButton("btnReplayNarrador") ?? FindButton("btnReplay");
    }

    if (muteStateGraphic == null && muteButton != null)
    {
      muteStateGraphic = muteButton.GetComponent<Graphic>();
    }

    if (mutedIndicator == null)
    {
      Transform muted = FindChild("MutedIndicator") ?? FindChild("IconoMute");
      mutedIndicator = muted != null ? muted.gameObject : null;
    }

    if (unmutedIndicator == null)
    {
      Transform unmuted = FindChild("UnmutedIndicator") ?? FindChild("IconoAudio");
      unmutedIndicator = unmuted != null ? unmuted.gameObject : null;
    }

    if (narratorAudioSource == null)
    {
      narratorAudioSource = GetComponent<AudioSource>();
    }

    if (narratorAudioSource == null)
    {
      narratorAudioSource = gameObject.AddComponent<AudioSource>();
      narratorAudioSource.playOnAwake = false;
    }

    if (inputBlocker == null)
    {
      Transform blocker = FindChild("OverlayInputBlocker") ?? FindChild("InputBlocker");
      inputBlocker = blocker != null ? blocker.gameObject : null;
    }

    ConfigureInputBlockerRaycastFilter();

    if (highlight == null)
    {
      Transform highlightTransform = FindChild("Highlight");
      highlight = highlightTransform != null ? highlightTransform.GetComponent<RectTransform>() : null;
    }

    if (pointer == null)
    {
      Transform pointerTransform = FindChild("Pointer") ?? FindChild("Flecha");
      pointer = pointerTransform != null ? pointerTransform.GetComponent<RectTransform>() : null;
    }

    if (inlineSpriteAsset == null && autoUseCampaignInlineSprites)
    {
      inlineSpriteAsset = FindInlineSpriteAsset();
    }
  }

  private void ArrangeTutorialLayers()
  {
    if (inputBlocker != null)
    {
      inputBlocker.transform.SetAsLastSibling();
    }

    if (brilloObjetivo != null)
    {
      brilloObjetivo.rectTransform.SetAsLastSibling();
    }

    if (highlight != null)
    {
      highlight.SetAsLastSibling();
    }

    if (pointer != null)
    {
      pointer.SetAsLastSibling();
    }

    if (panelRoot != null)
    {
      panelRoot.transform.SetAsLastSibling();
    }

    if (combatPanelRoot != null && combatPanelRoot.activeSelf)
    {
      combatPanelRoot.transform.SetAsLastSibling();
    }
  }

  private TMP_SpriteAsset FindInlineSpriteAsset()
  {
    LogDeCampania log = FindObjectOfType<LogDeCampania>(true);
    if (log != null && log.SpriteAssetRecursos != null)
    {
      return log.SpriteAssetRecursos;
    }

    if (BattleManager.Instance != null && BattleManager.Instance.SpriteAssetCombate != null)
    {
      return BattleManager.Instance.SpriteAssetCombate;
    }

    return null;
  }

  private void ApplyInlineSpriteAsset()
  {
    if (inlineSpriteAsset == null && autoUseCampaignInlineSprites)
    {
      inlineSpriteAsset = FindInlineSpriteAsset();
    }

    if (inlineSpriteAsset == null)
    {
      return;
    }

   // ApplyInlineSpriteAsset(activeTitleText);
    ApplyInlineSpriteAsset(activeBodyText);
  }

  private void ApplyInlineSpriteAsset(TextMeshProUGUI text)
  {
    if (text == null)
    {
      return;
    }

    text.spriteAsset = inlineSpriteAsset;
    text.richText = true;
  }

  private TextMeshProUGUI FindText(string childName)
  {
    Transform child = FindChild(childName);
    return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
  }

  private static TextMeshProUGUI FindTextIn(GameObject root, string childName)
  {
    if (root == null || string.IsNullOrEmpty(childName))
    {
      return null;
    }

    TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
    for (int i = 0; i < texts.Length; i++)
    {
      if (texts[i] != null && texts[i].name == childName)
      {
        return texts[i];
      }
    }

    return null;
  }

  private Button FindButton(string childName)
  {
    Transform child = FindChild(childName);
    if (child == null)
    {
      return null;
    }

    return child.GetComponent<Button>() ?? child.GetComponentInChildren<Button>(true);
  }

  private GameObject FindChildGameObject(string childName)
  {
    Transform child = FindChild(childName);
    return child != null ? child.gameObject : null;
  }

  private Transform FindChild(string childName)
  {
    if (string.IsNullOrEmpty(childName))
    {
      return null;
    }

    Transform[] children = GetComponentsInChildren<Transform>(true);
    for (int i = 0; i < children.Length; i++)
    {
      if (children[i] != null && children[i].name == childName)
      {
        return children[i];
      }
    }

    return null;
  }

  private void PositionTargetVisuals(TutorialStep step)
  {
    string targetId = step != null ? step.targetId : string.Empty;
    TutorialTarget target = TutorialTarget.Find(targetId);
    Vector3 targetPosition = Vector3.zero;
    bool hasTarget = target != null && target.TryGetScreenPosition(out targetPosition);

    bool nodo = CurrentStepTargetsCampaignNode();
    bool ocultarMarca = false;
    if (nodo && hasTarget && target.worldTransform)
    {
      var objetivo = target.worldTransform.GetComponentInParent<Nodo>();
      ocultarMarca = objetivo != null && objetivo.EstaCursorSobreNodo();
      Camera camara = target.worldCamera != null ? target.worldCamera : Camera.main;
      if (camara && target.worldTransform.GetComponentInParent<NodoVisualRework>() is NodoVisualRework visual && visual)
        targetPosition = camara.WorldToScreenPoint(visual.CentroCirculoGuia);
    }

    if (vistaAscua)
    {
      if (vistaAscua.Id != step.id)
      {
        SetActive(highlight ? highlight.gameObject : null,false);
        SetActive(pointer ? pointer.gameObject : null,false);
        vistaAscua.Ubicar(true);
        return;
      }
      SenalarPaso(step, target, hasTarget, targetPosition, ocultarMarca);
      return;
    }
    if (ocultarMarca)
    {
      SetActive(highlight ? highlight.gameObject : null, false);
      SetActive(pointer ? pointer.gameObject : null, false);
      OcultarBrilloObjetivo();
      return;
    }

    bool mostrarRecuadro = hasTarget && step.showHighlight && nodo && highlight != null;
    if (mostrarRecuadro)
    {
      highlight.position = targetPosition;
      Vector2 tamano = Vector2.Scale(target.GetHighlightSize(), GetHighlightScale(step)) * SenalAscua.EscalaMarcaNodo;
      highlight.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tamano.x);
      highlight.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tamano.y);
    }
    SetActive(highlight != null ? highlight.gameObject : null, mostrarRecuadro);

    int idSequito = targetId switch
    {
      "tut_sequ_herr" => 1,
      "tut_sequ_cur" => 2,
      "tut_sequ_merc" => 3,
      _ => 0
    };
    RectTransform anclaSequito = idSequito != 0
      ? CampaignManager.Instance?.scMenuSequito?.ObtenerInstanciaSequito(idSequito)?.transform as RectTransform
      : null;
    bool showPointer = step != null && step.showPointer
      && (idSequito != 0 ? anclaSequito != null && anclaSequito.gameObject.activeInHierarchy : hasTarget);
    SetActive(pointer != null ? pointer.gameObject : null, showPointer);

    if (hasTarget && idSequito == 0
      && targetId is not ("tut_empezacombate1" or "tut_personajesatr" or "tut_actividades")
      && (step.showPointer || step.showHighlight))
    {
      ActualizarBrilloObjetivo(target, targetPosition, step);
    }
    else
    {
      OcultarBrilloObjetivo();
    }

    if (pointer != null && showPointer)
    {
      Vector2 desplazamiento = step.pointerOffset;
      if (targetId is ("tuto_botonbatalla1" or "tuto_botondescanso1") &&
          pointer.GetComponentInParent<Canvas>() is Canvas mapa)
      {
        desplazamiento = Vector2.up * (ViajeAscuaCampania.Diametro * .5f + 42f) * mapa.rootCanvas.scaleFactor;
      }
      else if (targetId is ("tut_personajes1" or "tut_carga_1" or "tut_recursos")
        && pointer.GetComponentInParent<Canvas>() is Canvas lienzo)
      {
        desplazamiento *= lienzo.rootCanvas.scaleFactor;
      }
      if (anclaSequito != null)
      {
        Rect fila = anclaSequito.rect;
        targetPosition = anclaSequito.TransformPoint(fila.xMin - 32f, fila.center.y, 0f);
      }
      pointer.position = targetPosition + (Vector3)desplazamiento;
      pointer.localScale = Vector3.one * Mathf.Max(0.01f, step.pointerScale) * (nodo ? SenalAscua.EscalaMarcaNodo : 1f);
      pointer.localRotation = Quaternion.Euler(0f, 0f, GetPointerRotation(step.pointerDirection));
      if (director != null && director.ActiveDefinition != null
        && director.ActiveDefinition.tutorialId == TutorialDirector.DefaultTutorialId)
      {
        // Vaiven leve sobre la posicion base, incluso si el tutorial pausa el juego.
        float displacement = Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / 1.4f)) * 8f;
        pointer.position += pointer.right * displacement;
      }
    }
  }

  private void SenalarPaso(TutorialStep paso, TutorialTarget destino, bool existe, Vector3 punto, bool ocultarMarca)
  {
    Rect? zona = null;
    bool nodo = CurrentStepTargetsCampaignNode();
    int indice = paso.targetId switch { "tut_sequ_cur" => 2, "tut_sequ_merc" => 3, _ => 0 };
    var fila = indice > 0 ? CampaignManager.Instance?.scMenuSequito?.ObtenerInstanciaSequito(indice)?.transform as RectTransform : null;
    if (fila && fila.gameObject.activeInHierarchy)
      zona = ProyectarZonaBrillo(fila,fila.rect,CamaraDelLienzo(fila.GetComponentInParent<Canvas>()?.rootCanvas));
    else if (paso.id == "postbatalla2" && destino && destino.GetComponentInParent<btnPersonaje>()?.RectRetratoTutorial is RectTransform retrato)
      zona = ProyectarZonaBrillo(retrato,retrato.rect,CamaraDelLienzo(retrato.GetComponentInParent<Canvas>()?.rootCanvas));
    else if (existe && (paso.showPointer || paso.showHighlight) && pointer &&
      pointer.GetComponentInParent<Canvas>() is Canvas lienzo &&
      ObtenerZonaBrillo(destino,punto,paso,lienzo.rootCanvas,out Rect area,out _))
      zona = area;

    float k = SenalAscua.Escala;
    bool inicio = paso.id is "Intro" or "Intro2" or "intro4" or "mov1" or "prebatalla1";
    if (paso.id is "Intro2" or "intro4" && destino && destino.rectTransform && zona.HasValue)
    {
      var grupo = destino.rectTransform.parent;
      var numero = grupo.Find(paso.id=="Intro2" ? "txtCiviles" : "txtEsperanza") as RectTransform;
      if (numero)
      {
        var cam = CamaraDelLienzo(numero.GetComponentInParent<Canvas>()?.rootCanvas);
        var valor = ProyectarZonaBrillo(numero,numero.rect,cam);
        zona = Rect.MinMaxRect(Mathf.Min(zona.Value.xMin,valor.xMin),Mathf.Min(zona.Value.yMin,valor.yMin),
          Mathf.Max(zona.Value.xMax,valor.xMax),Mathf.Max(zona.Value.yMax,valor.yMax));
        if (paso.id=="Intro2")
        {
          var milicia=grupo.Find("txtMilicias") as RectTransform;
          float fin=milicia ? ProyectarZonaBrillo(milicia,milicia.rect,cam).xMax : zona.Value.xMax+28*k;
          zona=Rect.MinMaxRect(zona.Value.xMin,zona.Value.yMin,Mathf.Max(fin,zona.Value.xMax+28*k),Screen.height);
        }
      }
    }
    if(paso.id=="Peso1" && CampaignManager.Instance && CampaignManager.Instance.IndicadorPesoTutorial)
    {
      var cantidad=CampaignManager.Instance.IndicadorPesoTutorial;
      var cam=CamaraDelLienzo(cantidad.GetComponentInParent<Canvas>()?.rootCanvas);
      Rect a=ProyectarZonaBrillo(cantidad,cantidad.rect,cam);
      if(cantidad.parent.Find("txtCarga") is RectTransform etiqueta)
      {
        Rect b=ProyectarZonaBrillo(etiqueta,etiqueta.rect,cam);
        a=Rect.MinMaxRect(Mathf.Min(a.xMin,b.xMin),Mathf.Min(a.yMin,b.yMin),Mathf.Max(a.xMax,b.xMax),Mathf.Max(a.yMax,b.yMax));
      }
      zona=a;
    }
    if (paso.id=="Recursos1" && zona.HasValue && destino && destino.rectTransform)
    {
      var barra = destino.rectTransform.parent?.parent;
      var materiales = barra ? barra.Find("CMateriales/txtMateriales") as RectTransform : null;
      if (materiales)
      {
        var camara = CamaraDelLienzo(materiales.GetComponentInParent<Canvas>()?.rootCanvas);
        Rect cantidad = ProyectarZonaBrillo(materiales,materiales.rect,camara);
        zona = Rect.MinMaxRect(zona.Value.xMin, Mathf.Min(zona.Value.yMin,cantidad.yMin)-30*k,
          cantidad.xMax+30*k, Screen.height+20*k);
      }
    }
    if (nodo && existe && pointer && punto.z >= 0 && (punto.x<90*k || punto.x>Screen.width-90*k || punto.y<90*k || punto.y>Screen.height-90*k))
    {
      Vector2 borde = new Vector2(Mathf.Clamp(punto.x,42*k,Screen.width-42*k),
        Mathf.Clamp(punto.y,190*k,Screen.height-150*k));
      Vector2 direccion = (Vector2)punto - new Vector2(Screen.width,Screen.height)*.5f;
      vistaAscua.Ubicar(inicio || punto.x<Screen.width*.5f);
      SetActive(highlight ? highlight.gameObject : null,false);
      SetActive(pointer.gameObject,!ocultarMarca);
      OcultarBrilloObjetivo();
      if (!ocultarMarca) SenalAscua.Flecha(pointer,borde,Mathf.Atan2(direccion.y,direccion.x)*Mathf.Rad2Deg,true);
      return;
    }
    if (nodo && zona.HasValue)
    {
      float lado = 104*k*SenalAscua.EscalaMarcaNodo;
      zona = new Rect((Vector2)punto-Vector2.one*lado*.5f,Vector2.one*lado);
    }
    bool derecha = paso.id is not ("MenuPersonaje" or "Alforjas1" or "Alforjas2" or "Descanso1")
      && !paso.id.StartsWith("Sequitos",System.StringComparison.Ordinal)
      && paso.panelAnchor != TutorialPanelAnchor.CenterLeft && paso.panelAnchor != TutorialPanelAnchor.TopLeft;
    if (zona.HasValue && !nodo && (zona.Value.center.y > Screen.height*.84f || zona.Value.center.y < Screen.height*.16f))
      derecha = zona.Value.center.x < Screen.width*.5f;
    bool panelNivel = paso.id == "MenuPersonaje";
    vistaAscua.Ubicar(!panelNivel && (inicio || derecha),paso.presentationMode == TutorialPresentationMode.Compact ? .73f : .52f,
      panelNivel ? null : zona, panelNivel ? .4f : 0f);
    bool mostrar = zona.HasValue && !ocultarMarca;
    SetActive(highlight ? highlight.gameObject : null,mostrar);
    SetActive(pointer ? pointer.gameObject : null,mostrar);
    OcultarBrilloObjetivo();
    if (!mostrar) return;
    Rect r = zona.Value;
    float limite = 13*k;
    r=Rect.MinMaxRect(Mathf.Max(limite,r.xMin),Mathf.Max(limite,r.yMin),Mathf.Min(Screen.width-limite,r.xMax),Mathf.Min(Screen.height-limite,r.yMax));
    if (highlight) SenalAscua.Marco(highlight,r,nodo);
    if (!pointer) return;
    if (paso.id=="MenuPersonaje" && destino && destino.name is "Opciones de atributo" or "Opciones de habilidad")
    {
      SenalAscua.Flecha(pointer,new Vector2(r.xMax+14*k,r.center.y),180);
      return;
    }
    bool arriba = r.center.y < Screen.height*.5f;
    if (nodo)
    {
      float signo = r.center.x < Screen.width*.64f ? 1 : -1;
      SenalAscua.Flecha(pointer,r.center+new Vector2(signo*58,23)*k*SenalAscua.EscalaMarcaNodo,signo > 0 ? 202 : -22,true);
    }
    else if (paso.targetId is "tuto_botonbatalla1" or "tuto_botondescanso1")
      SenalAscua.Flecha(pointer,new Vector2(r.center.x,r.yMax+16*k),270);
    else if (paso.id=="prebatalla2")
      SenalAscua.Flecha(pointer,new Vector2(r.xMax+15*k,r.center.y),180);
    else if (indice > 0)
    {
      if (indice==2 || r.xMax+150*k > Screen.width)
        SenalAscua.Flecha(pointer,new Vector2(r.xMin-14*k,r.center.y),0);
      else SenalAscua.Flecha(pointer,new Vector2(r.xMax+14*k,r.center.y),180);
    }
    else if (paso.id=="MenuPersonaje") SenalAscua.Flecha(pointer,new Vector2(r.xMin-14*k,r.center.y),0);
    else if (r.height > 220*k)
    {
      bool izq = r.center.x > Screen.width*.5f;
      SenalAscua.Flecha(pointer,new Vector2(izq ? r.xMin-14*k : r.xMax+14*k,r.center.y),izq ? 0 : 180);
    }
    else SenalAscua.Flecha(pointer,new Vector2(r.center.x,arriba ? r.yMax+13*k : r.yMin-13*k),arriba ? 270 : 90);
  }

  private void ActualizarBrilloObjetivo(TutorialTarget target, Vector3 posicion, TutorialStep step)
  {
    var contenedor = (pointer != null ? pointer.parent : highlight?.parent) as RectTransform;
    var lienzo = contenedor != null ? contenedor.GetComponentInParent<Canvas>()?.rootCanvas : null;
    bool soloContorno = step.targetId == "tut_tareacivil1";
    if (lienzo == null || !ObtenerZonaBrillo(target, posicion, step, lienzo, out Rect zona, out Sprite sprite)
      || (soloContorno && sprite == null))
    {
      OcultarBrilloObjetivo();
      return;
    }

    Camera camara = CamaraDelLienzo(lienzo);
    float difusion = 18f;
    if (soloContorno)
    {
      difusion = 2f;
    }
    else if (sprite != null)
    {
      difusion = Mathf.Clamp(Mathf.Min(zona.width, zona.height) / lienzo.scaleFactor * .26f, 9f, 15f);
    }
    Vector2 margen = Vector2.one * (difusion * lienzo.scaleFactor);
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(contenedor, zona.min - margen, camara, out Vector2 min)
      || !RectTransformUtility.ScreenPointToLocalPointInRectangle(contenedor, zona.max + margen, camara, out Vector2 max))
    {
      OcultarBrilloObjetivo();
      return;
    }

    if (brilloObjetivo == null)
    {
      Shader shader = Resources.Load<Shader>("Tutoriales/HaloObjetivo");
      if (shader == null)
      {
        return;
      }

      materialBrilloObjetivo = new Material(shader);
      var objeto = new GameObject("Brillo tutorial - objetivo", typeof(RectTransform), typeof(RawImage));
      objeto.transform.SetParent(contenedor, false);
      brilloObjetivo = objeto.GetComponent<RawImage>();
      brilloObjetivo.material = materialBrilloObjetivo;
      brilloObjetivo.raycastTarget = false;
      ArrangeTutorialLayers();
    }

    Vector2 tamano = zona.size / lienzo.scaleFactor;
    materialBrilloObjetivo.SetVector("_Zona", new Vector4(tamano.x, tamano.y, difusion, 0f));
    materialBrilloObjetivo.SetFloat("_UsarSilueta", soloContorno ? 2f : sprite != null ? 1f : 0f);
    if (sprite != null)
    {
      materialBrilloObjetivo.SetTexture("_Silueta", sprite.texture);
      materialBrilloObjetivo.SetVector("_UvsSilueta", DataUtility.GetOuterUV(sprite));
    }

    brilloObjetivo.rectTransform.sizeDelta = max - min;
    brilloObjetivo.rectTransform.localPosition = (min + max) * 0.5f;
    float pulso = Mathf.Sin(Time.unscaledTime * 2.5f);
    float alpha = step.targetId switch
    {
      "tut_tareacivil1" => .86f,
      "tut_personajes1" or "tut_carga_1" or "tut_civiles" or "tut_esperanza" or "tut_aliento"
        or "tut_recursos" or "tut_mejorascaravana" or "tut_mejorabtnalforjas" or "tuto_botondescanso1" or "tuto_botonbatalla1"
        or "tut_sequitos" => .28f + .04f * pulso,
      _ => .77f + .10f * pulso
    };
    brilloObjetivo.color = new Color(1f, .79f, .33f, alpha);
    SetActive(brilloObjetivo.gameObject, true);
  }

  private bool ObtenerZonaBrillo(TutorialTarget target, Vector3 posicion, TutorialStep step, Canvas lienzo,
    out Rect zona, out Sprite sprite)
  {
    sprite = null;
    RectTransform rect = target.rectTransform;
    if (rect == null)
    {
      Vector2 size = target.GetHighlightSize() * lienzo.scaleFactor;
      zona = new Rect((Vector2)posicion - size * 0.5f, size);
      return zona.width > 0f && zona.height > 0f && zona.Overlaps(lienzo.pixelRect);
    }

    zona = default;
    if (!rect.gameObject.activeInHierarchy)
    {
      return false;
    }

    Image imagen = ObtenerImagenObjetivo(rect, step.targetId);
    if (imagen != null && imagen.isActiveAndEnabled && imagen.type == Image.Type.Simple && !rect.GetComponent<UnityEngine.UI.Button>())
    {
      Sprite fuente = imagen.overrideSprite;
      if (fuente != null && (!fuente.packed || fuente.packingRotation == SpritePackingRotation.None))
      {
        sprite = fuente;
        rect = imagen.rectTransform;
      }
    }

    Camera camara = CamaraDelLienzo(rect.GetComponentInParent<Canvas>()?.rootCanvas);
    if (sprite != null)
    {
      Rect dibujo = ObtenerRectanguloDeSprite(imagen, sprite);
      zona = ProyectarZonaBrillo(rect, dibujo, camara);
    }
    else if (step.showHighlight && rect.name.StartsWith("marcaTuto", System.StringComparison.Ordinal))
    {
      // Las marcas sin una silueta visible solo indican el área de atención.
      Vector2 centro = RectTransformUtility.WorldToScreenPoint(camara, rect.position);
      Vector2 size = Vector2.Scale(target.GetHighlightSize(), GetHighlightScale(step)) * lienzo.scaleFactor;
      zona = new Rect(centro - size * 0.5f, size);
    }
    else
    {
      zona = ProyectarZonaBrillo(rect, rect.rect, camara);
    }

    return zona.width > 0f && zona.height > 0f && zona.Overlaps(lienzo.pixelRect);
  }

  private static Image ObtenerImagenObjetivo(RectTransform rect, string id)
  {
    // Los marcadores junto a un icono o botón apuntan a su imagen visible.
    switch (id)
    {
      case "tut_civiles": return rect.parent.Find("Civiles")?.GetComponent<Image>();
      case "tut_esperanza": return rect.parent.Find("Esperanza")?.GetComponent<Image>();
      case "tut_aliento": return rect.parent.GetComponent<Image>();
      case "tut_recursos": return rect.parent.Find("Suministros")?.GetComponent<Image>();
      case "tut_tareacivil1": return rect.parent.Find("Descansar")?.GetComponent<Image>();
      default: return rect.GetComponent<Image>();
    }
  }

  private static Rect ObtenerRectanguloDeSprite(Image imagen, Sprite sprite)
  {
    Rect dibujo = imagen.GetPixelAdjustedRect();
    Vector2 size = sprite.rect.size;
    if (imagen.preserveAspect)
    {
      float escala = Mathf.Min(dibujo.width / size.x, dibujo.height / size.y);
      Vector2 ajustado = size * escala;
      dibujo.position += Vector2.Scale(dibujo.size - ajustado, imagen.rectTransform.pivot);
      dibujo.size = ajustado;
    }

    Vector4 padding = DataUtility.GetPadding(sprite);
    return Rect.MinMaxRect(
      dibujo.xMin + padding.x / size.x * dibujo.width,
      dibujo.yMin + padding.y / size.y * dibujo.height,
      dibujo.xMax - padding.z / size.x * dibujo.width,
      dibujo.yMax - padding.w / size.y * dibujo.height);
  }

  internal static Rect ProyectarZonaBrillo(RectTransform rect, Rect dibujo, Camera camara)
  {
    Vector2 a = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(dibujo.min));
    Vector2 b = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(dibujo.xMin, dibujo.yMax, 0f));
    Vector2 c = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(dibujo.max));
    Vector2 d = RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(dibujo.xMax, dibujo.yMin, 0f));
    Vector2 min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
    Vector2 max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
    return new Rect(min, max - min);
  }

  private static Camera CamaraDelLienzo(Canvas lienzo)
  {
    return lienzo != null && lienzo.renderMode != RenderMode.ScreenSpaceOverlay ? lienzo.worldCamera : null;
  }

  private void OcultarBrilloObjetivo()
  {
    SetActive(brilloObjetivo != null ? brilloObjetivo.gameObject : null, false);
  }

  private static float GetPointerRotation(TutorialPointerDirection direction)
  {
    switch (direction)
    {
      case TutorialPointerDirection.Left:
        return 180f;
      case TutorialPointerDirection.Up:
        return 90f;
      case TutorialPointerDirection.Down:
        return -90f;
      default:
        return 0f;
    }
  }

  private static Vector2 GetHighlightScale(TutorialStep step)
  {
    if (step == null)
    {
      return Vector2.one;
    }

    if (step.targetId is "tut_carga_1" or "tut_fatiga_1" or "tuto_botondescanso1" or "tuto_botonbatalla1")
      return Vector2.one;
    Vector2 scale = step.highlightScaleXY;
    if (scale == Vector2.zero)
    {
      scale = Vector2.one * step.highlightScale;
    }

    return new Vector2(Mathf.Max(0.01f, scale.x), Mathf.Max(0.01f, scale.y));
  }

  private void OnNextClicked()
  {
    RevealNarratorTextImmediately();
    StopRevealNextButtonDelay();

    if (director != null)
    {
      director.NextStep();
    }
  }

  private void OnBackClicked()
  {
    if (director != null)
    {
      director.PreviousStep();
    }
  }

  private void OnSkipClicked()
  {
    if (director != null)
    {
      director.SkipTutorial();
    }
  }

  private void OnMuteClicked()
  {
    narratorMuted = !narratorMuted;
    if (vistaAscua) vistaAscua.Silencio(narratorMuted);
    PlayerPrefs.SetInt(NarratorMutedKey, narratorMuted ? 1 : 0);
    PlayerPrefs.Save();

    if (narratorMuted)
    {
      StopNarratorAudio();
      UpdateMuteVisualState();
      return;
    }

    PlayNarratorAudio(currentNarratorAudio);
    UpdateMuteVisualState();
  }

  private void OnReplayClicked()
  {
    PlayNarratorAudio(currentNarratorAudio);
  }

  private void OnTutorialEvent(TutorialEventPayload payload)
  {
    if (!hidePanelWhileCampaignTravels || payload == null)
    {
      return;
    }

    if (payload.eventId == TutorialEventNames.CampaignNodeSelected)
    {
      StopCurrentStepNarration();
      hiddenForCampaignTravel = true;
      SetTutorialVisualsVisible(false);
      return;
    }

    if (payload.eventId == "ui.descanso_confirmado" &&
        (hideUntilRestRandomEvent || CurrentStepWaitsForEvent(TutorialEventNames.CampaignRestRandomEventContinued)))
    {
      StopCurrentStepNarration();
      hideUntilRestRandomEvent = true;
      hiddenForCampaignTravel = true;
      SetTutorialVisualsVisible(false);
      return;
    }

    if (payload.eventId == TutorialEventNames.CampaignRestRandomEventContinued)
    {
      hideUntilRestRandomEvent = false;
      hiddenForCampaignTravel = false;
      return;
    }

    if (payload.eventId == TutorialEventNames.CampaignNodeArrived && hiddenForCampaignTravel)
    {
      if (currentStep == null)
      {
        hiddenForCampaignTravel = false;
        return;
      }

      if (ShouldKeepTutorialHiddenUntilCampaignEvent())
      {
        return;
      }

      hiddenForCampaignTravel = false;
      SetTutorialVisualsVisible(true);
      ArrangeTutorialLayers();
    }
  }

  private bool CurrentStepWaitsForEvent(string eventId)
  {
    if (currentStep == null || currentStep.advanceConditions == null || string.IsNullOrEmpty(eventId))
    {
      return false;
    }

    for (int i = 0; i < currentStep.advanceConditions.Count; i++)
    {
      TutorialCondition condition = currentStep.advanceConditions[i];
      if (condition != null && condition.eventId == eventId)
      {
        return true;
      }
    }

    return false;
  }

  private bool ShouldKeepTutorialHiddenUntilCampaignEvent()
  {
    return CurrentStepWaitsForEvent(TutorialEventNames.CampaignResourceNodeContinued)
      || CurrentStepWaitsForEvent(TutorialEventNames.CampaignTutorialAshesContinued)
      || CurrentStepWaitsForEvent(TutorialEventNames.CampaignMissingPeopleEventContinued)
      || CurrentStepWaitsForEvent(TutorialEventNames.CampaignRestNodeContinued)
      || CurrentStepWaitsForEvent(TutorialEventNames.CampaignRestRandomEventContinued);
  }

  private bool ShouldHideNodeTargetVisualsForCampaignMenu()
  {
    return CurrentStepTargetsCampaignNode()
      && CampaignManager.Instance != null
      && CampaignManager.Instance.DebeBloquearPaneoCamaraCampania();
  }

  private bool CurrentStepTargetsCampaignNode()
  {
    return currentStep != null
      && !string.IsNullOrEmpty(currentStep.targetId)
      && currentStep.targetId.ToLowerInvariant().Contains("nodo");
  }

  private void SetTutorialVisualsVisible(bool visible)
  {
    SetActive(panelRoot, visible && activePanelRoot == panelRoot && ShouldShowPanel(currentStep));
    SetActive(combatPanelRoot, visible && activePanelRoot == combatPanelRoot && ShouldShowPanel(currentStep));
    SetActive(pointer != null ? pointer.gameObject : null, visible && currentStep != null && currentStep.showPointer);
    SetActive(inputBlocker, visible && currentStep != null && currentStep.inputBlockMode != TutorialInputBlockMode.None);
    if (!visible)
    {
      SetActive(highlight != null ? highlight.gameObject : null, false);
      OcultarBrilloObjetivo();
    }
  }

  private void ConfigureInputBlockerTarget(TutorialStep step)
  {
    string targetId = step != null && step.inputBlockMode == TutorialInputBlockMode.AllExceptTarget
      ? step.targetId
      : string.Empty;

    if (inputBlockerTargetId != targetId)
    {
      inputBlockerTargetId = targetId;
      inputBlockerPassthroughTarget = null;
      inputBlockerRaycastFilter?.SetDynamicPassthroughTarget(
        null,
        !string.IsNullOrEmpty(inputBlockerTargetId));
    }

    RefreshInputBlockerTargetIfNeeded();
  }

  private void RefreshInputBlockerTargetIfNeeded()
  {
    if (inputBlockerRaycastFilter == null)
    {
      return;
    }

    bool needsTarget = !string.IsNullOrEmpty(inputBlockerTargetId);
    if (!needsTarget)
    {
      return;
    }

    TutorialTarget resolvedTarget = TutorialTarget.Find(inputBlockerTargetId);
    if (resolvedTarget == inputBlockerPassthroughTarget)
    {
      return;
    }

    inputBlockerPassthroughTarget = resolvedTarget;
    inputBlockerRaycastFilter.SetDynamicPassthroughTarget(inputBlockerPassthroughTarget, true);
  }

  private void ClearInputBlockerTarget()
  {
    inputBlockerTargetId = string.Empty;
    inputBlockerPassthroughTarget = null;
    inputBlockerRaycastFilter?.SetDynamicPassthroughTarget(null, false);
  }

  private void ConfigureInputBlockerRaycastFilter()
  {
    if (inputBlocker == null)
    {
      inputBlockerRaycastFilter = null;
      return;
    }

    if (inputBlockerRaycastFilter != null && inputBlockerRaycastFilter.gameObject == inputBlocker)
    {
      inputBlockerRaycastFilter.SetDynamicPassthroughTarget(
        inputBlockerPassthroughTarget,
        !string.IsNullOrEmpty(inputBlockerTargetId));
      return;
    }

    inputBlockerRaycastFilter = inputBlocker.GetComponent<TutorialInputBlockerRaycastFilter>();
    if (inputBlockerRaycastFilter == null)
    {
      inputBlockerRaycastFilter = inputBlocker.AddComponent<TutorialInputBlockerRaycastFilter>();
    }

    List<RectTransform> passthroughTargets = new List<RectTransform>();
    AddPassthroughTarget(passthroughTargets, GetRectTransform(nextButtonRoot));
    AddPassthroughTarget(passthroughTargets, nextButton != null ? nextButton.GetComponent<RectTransform>() : null);
    AddPassthroughTarget(passthroughTargets, backButton != null ? backButton.GetComponent<RectTransform>() : null);
    AddPassthroughTarget(passthroughTargets, skipButton != null ? skipButton.GetComponent<RectTransform>() : null);
    AddPassthroughTarget(passthroughTargets, muteButton != null ? muteButton.GetComponent<RectTransform>() : null);
    AddPassthroughTarget(passthroughTargets, replayButton != null ? replayButton.GetComponent<RectTransform>() : null);
    AddOptionsPassthroughTargets(passthroughTargets);

    inputBlockerRaycastFilter.SetPassthroughTargets(passthroughTargets.ToArray());
    inputBlockerRaycastFilter.SetDynamicPassthroughTarget(
      inputBlockerPassthroughTarget,
      !string.IsNullOrEmpty(inputBlockerTargetId));
  }

  private static void AddOptionsPassthroughTargets(List<RectTransform> targets)
  {
    OpcionesCargarPlayerPrefsUI[] optionsMenus = Resources.FindObjectsOfTypeAll<OpcionesCargarPlayerPrefsUI>();
    for (int i = 0; i < optionsMenus.Length; i++)
    {
      OpcionesCargarPlayerPrefsUI optionsMenu = optionsMenus[i];
      if (optionsMenu != null && optionsMenu.gameObject.scene.IsValid())
      {
        AddPassthroughTarget(targets, optionsMenu.transform as RectTransform);
      }
    }

    AddPassthroughTarget(targets, FindActiveRectTransform("btnOpciones"));
    AddPassthroughTarget(targets, FindActiveRectTransform("bt_opciones"));
    AddPassthroughTarget(targets, FindActiveRectTransform("menuOpciones"));
  }

  private static RectTransform FindActiveRectTransform(string objectName)
  {
    GameObject target = GameObject.Find(objectName);
    return target != null ? target.transform as RectTransform : null;
  }

  private static void AddPassthroughTarget(List<RectTransform> targets, RectTransform target)
  {
    if (targets == null || target == null || targets.Contains(target))
    {
      return;
    }

    targets.Add(target);
  }

  private static RectTransform GetRectTransform(GameObject target)
  {
    return target != null ? target.GetComponent<RectTransform>() : null;
  }

  private static bool ShouldShowPanel(TutorialStep step)
  {
    return step == null || step.presentationMode != TutorialPresentationMode.HintOnly;
  }

  private void SelectActivePanel(TutorialStep step)
  {
    GameObject selectedPanel = step != null
      && step.presentationMode == TutorialPresentationMode.Compact
      && combatPanelRoot != null
        ? combatPanelRoot
        : panelRoot;

    RectTransform selectedRect = selectedPanel == combatPanelRoot ? combatPanelRootRect : panelRootRect;
    if (activePanelRoot == selectedPanel)
    {
      activePanelRootRect = selectedRect;
      RefreshActivePanelTextReferences();
      return;
    }

    activePanelRoot = selectedPanel;
    activePanelRootRect = selectedRect;
    RefreshActivePanelTextReferences();
    panelLayoutCached = false;
  }

  private void RefreshActivePanelTextReferences()
  {
    if (activePanelRoot == combatPanelRoot)
    {
      activeTitleText = combatTitleText != null ? combatTitleText : titleText;
      activeNarratorText = combatNarratorText != null ? combatNarratorText : narratorText;
      activeBodyText = combatBodyText != null ? combatBodyText : bodyText;
      return;
    }

    activeTitleText = titleText;
    activeNarratorText = narratorText;
    activeBodyText = bodyText;
  }

  private void ApplyPanelPresentation(TutorialStep step)
  {
    CachePanelLayout();
    if (activePanelRootRect == null || step == null)
    {
      return;
    }

    if (step.presentationMode == TutorialPresentationMode.Full)
    {
      RestorePanelLayout();
      ApplyFullPanelAnchor(step);
      return;
    }

    ApplyAnchoredPanelLayout(step);
  }

  private void CachePanelLayout()
  {
    if (panelLayoutCached || activePanelRootRect == null)
    {
      return;
    }

    panelOriginalAnchorMin = activePanelRootRect.anchorMin;
    panelOriginalAnchorMax = activePanelRootRect.anchorMax;
    panelOriginalPivot = activePanelRootRect.pivot;
    panelOriginalAnchoredPosition = activePanelRootRect.anchoredPosition;
    panelOriginalSizeDelta = activePanelRootRect.sizeDelta;
    panelOriginalScale = activePanelRootRect.localScale;
    panelLayoutCached = true;
  }

  private void RestorePanelLayout()
  {
    if (!panelLayoutCached || activePanelRootRect == null)
    {
      return;
    }

    activePanelRootRect.anchorMin = panelOriginalAnchorMin;
    activePanelRootRect.anchorMax = panelOriginalAnchorMax;
    activePanelRootRect.pivot = panelOriginalPivot;
    activePanelRootRect.anchoredPosition = panelOriginalAnchoredPosition;
    activePanelRootRect.sizeDelta = panelOriginalSizeDelta;
    activePanelRootRect.localScale = panelOriginalScale;
  }

  private void ApplyAnchoredPanelLayout(TutorialStep step)
  {
    Vector2 anchor = GetPanelAnchor(step.panelAnchor);
    activePanelRootRect.anchorMin = anchor;
    activePanelRootRect.anchorMax = anchor;
    activePanelRootRect.pivot = anchor;
    activePanelRootRect.localScale = Vector3.one;

    Vector2 size = step.compactPanelSize;
    if (size.x > 0f && size.y > 0f)
    {
      activePanelRootRect.sizeDelta = size;
    }

    activePanelRootRect.anchoredPosition = GetPanelOffset(step.panelAnchor, step.panelOffset);
  }

  private void ApplyFullPanelAnchor(TutorialStep step)
  {
    if (step.panelAnchor == TutorialPanelAnchor.Center)
    {
      activePanelRootRect.anchoredPosition = panelOriginalAnchoredPosition + step.panelOffset;
      return;
    }

    if (step.panelAnchor == TutorialPanelAnchor.CenterRight)
    {
      AlignFullPanelToHorizontalEdge(true, step.panelOffset);
      return;
    }

    if (step.panelAnchor == TutorialPanelAnchor.CenterLeft)
    {
      AlignFullPanelToHorizontalEdge(false, step.panelOffset);
      return;
    }

    activePanelRootRect.anchoredPosition = panelOriginalAnchoredPosition + step.panelOffset;
  }

  private void AlignFullPanelToHorizontalEdge(bool rightEdge, Vector2 offset)
  {
    RectTransform parentRect = activePanelRootRect.parent as RectTransform;
    if (parentRect == null)
    {
      activePanelRootRect.anchoredPosition = panelOriginalAnchoredPosition + offset;
      return;
    }

    Canvas.ForceUpdateCanvases();

    Vector3[] parentCorners = new Vector3[4];
    Vector3[] panelCorners = new Vector3[4];
    parentRect.GetWorldCorners(parentCorners);
    activePanelRootRect.GetWorldCorners(panelCorners);

    float margin = Mathf.Max(0f, panelViewportMargin);
    float parentEdge = parentRect.InverseTransformPoint(parentCorners[rightEdge ? 2 : 0]).x;
    float panelEdge = parentRect.InverseTransformPoint(panelCorners[rightEdge ? 2 : 0]).x;
    float targetEdge = parentEdge + (rightEdge ? -margin : margin) + offset.x;
    float deltaX = targetEdge - panelEdge;

    activePanelRootRect.anchoredPosition = panelOriginalAnchoredPosition + new Vector2(deltaX, offset.y);
  }

  private static Vector2 GetPanelAnchor(TutorialPanelAnchor anchor)
  {
    switch (anchor)
    {
      case TutorialPanelAnchor.TopLeft:
        return new Vector2(0f, 1f);
      case TutorialPanelAnchor.TopRight:
        return new Vector2(1f, 1f);
      case TutorialPanelAnchor.BottomLeft:
        return new Vector2(0f, 0f);
      case TutorialPanelAnchor.BottomRight:
        return new Vector2(1f, 0f);
      case TutorialPanelAnchor.CenterLeft:
        return new Vector2(0f, 0.5f);
      case TutorialPanelAnchor.CenterRight:
        return new Vector2(1f, 0.5f);
      default:
        return new Vector2(0.5f, 0.5f);
    }
  }

  private static Vector2 GetPanelOffset(TutorialPanelAnchor anchor, Vector2 offset)
  {
    const float defaultMargin = 28f;
    switch (anchor)
    {
      case TutorialPanelAnchor.TopLeft:
        return new Vector2(defaultMargin + offset.x, -defaultMargin + offset.y);
      case TutorialPanelAnchor.TopRight:
        return new Vector2(-defaultMargin + offset.x, -defaultMargin + offset.y);
      case TutorialPanelAnchor.BottomLeft:
        return new Vector2(defaultMargin + offset.x, defaultMargin + offset.y);
      case TutorialPanelAnchor.BottomRight:
        return new Vector2(-defaultMargin + offset.x, defaultMargin + offset.y);
      case TutorialPanelAnchor.CenterLeft:
        return new Vector2(defaultMargin + offset.x, offset.y);
      case TutorialPanelAnchor.CenterRight:
        return new Vector2(-defaultMargin + offset.x, offset.y);
      default:
        return offset;
    }
  }

  private void FitActivePanelInsideParent()
  {
    if (!fitPanelInsideParent || activePanelRootRect == null)
    {
      return;
    }

    RectTransform parentRect = activePanelRootRect.parent as RectTransform;
    if (parentRect == null)
    {
      return;
    }

    Vector2 parentSize = parentRect.rect.size;
    Vector2 panelSize = activePanelRootRect.rect.size;
    if (parentSize.x <= 0f || parentSize.y <= 0f || panelSize.x <= 0f || panelSize.y <= 0f)
    {
      return;
    }

    float margin = Mathf.Max(0f, panelViewportMargin);
    float availableWidth = Mathf.Max(1f, parentSize.x - margin * 2f);
    float availableHeight = Mathf.Max(1f, parentSize.y - margin * 2f);
    Vector3 currentScale = activePanelRootRect.localScale;
    float scaledWidth = panelSize.x * Mathf.Abs(currentScale.x);
    float scaledHeight = panelSize.y * Mathf.Abs(currentScale.y);
    float fitScale = Mathf.Min(1f, availableWidth / scaledWidth, availableHeight / scaledHeight);

    if (fitScale < 1f)
    {
      currentScale = new Vector3(currentScale.x * fitScale, currentScale.y * fitScale, currentScale.z);
      activePanelRootRect.localScale = currentScale;
      scaledWidth = panelSize.x * Mathf.Abs(currentScale.x);
      scaledHeight = panelSize.y * Mathf.Abs(currentScale.y);
    }

    if (activePanelRootRect.anchorMin != activePanelRootRect.anchorMax)
    {
      return;
    }

    Vector2 anchor = activePanelRootRect.anchorMin;
    Vector2 pivot = activePanelRootRect.pivot;
    Vector2 pos = activePanelRootRect.anchoredPosition;

    float minX = -anchor.x * parentSize.x + margin + pivot.x * scaledWidth;
    float maxX = (1f - anchor.x) * parentSize.x - margin - (1f - pivot.x) * scaledWidth;
    float minY = -anchor.y * parentSize.y + margin + pivot.y * scaledHeight;
    float maxY = (1f - anchor.y) * parentSize.y - margin - (1f - pivot.y) * scaledHeight;

    pos.x = minX <= maxX ? Mathf.Clamp(pos.x, minX, maxX) : (minX + maxX) * 0.5f;
    pos.y = minY <= maxY ? Mathf.Clamp(pos.y, minY, maxY) : (minY + maxY) * 0.5f;
    activePanelRootRect.anchoredPosition = pos;
  }

  private void ConfigurePanelContentVisibility(TutorialStep step)
  {
    bool full = step == null || step.presentationMode == TutorialPresentationMode.Full;
    bool compact = step != null && step.presentationMode == TutorialPresentationMode.Compact;

    SetActive(activeTitleText != null ? activeTitleText.gameObject : null, full || compact);
    SetActive(activeBodyText != null ? activeBodyText.gameObject : null, full || compact);
    SetActive(activeNarratorText != null ? activeNarratorText.gameObject : null, full);
    SetActive(muteButton != null ? muteButton.gameObject : null, full);
    SetActive(replayButton != null ? replayButton.gameObject : null, full);
  }

  private void ShowNarratorText(string text, AudioClip audioClip)
  {
    StopNarratorTextAnimation();

    if (activeNarratorText == null)
    {
      return;
    }

    TipografiaInterfaz.Asignar(activeNarratorText, TipografiaInterfaz.Relato);
    activeNarratorText.text = text;

    if (!animateNarratorText || string.IsNullOrEmpty(text))
    {
      activeNarratorText.maxVisibleCharacters = int.MaxValue;
      return;
    }

    activeNarratorText.ForceMeshUpdate();
    narratorTextTotalCharacters = activeNarratorText.textInfo.characterCount;
    if (narratorTextTotalCharacters <= 0)
    {
      activeNarratorText.maxVisibleCharacters = int.MaxValue;
      return;
    }

    float duration = audioClip != null && audioClip.length > 0.05f
      ? audioClip.length * NarratorTextAudioDurationFactor
      : narratorTextTotalCharacters / Mathf.Max(1f, narratorCharactersPerSecond);

    narratorTextCoroutine = StartCoroutine(AnimateNarratorText(narratorTextTotalCharacters, duration));
  }

  private System.Collections.IEnumerator AnimateNarratorText(int totalCharacters, float duration)
  {
    activeNarratorText.maxVisibleCharacters = 0;
    float elapsed = 0f;
    float safeDuration = Mathf.Max(0.01f, duration);

    while (elapsed < safeDuration)
    {
      elapsed += Time.unscaledDeltaTime;
      float progress = Mathf.Clamp01(elapsed / safeDuration);
      activeNarratorText.maxVisibleCharacters = Mathf.Clamp(Mathf.CeilToInt(totalCharacters * progress), 0, totalCharacters);
      yield return null;
    }

    activeNarratorText.maxVisibleCharacters = int.MaxValue;
    narratorTextCoroutine = null;
  }

  private void StopNarratorTextAnimation()
  {
    if (narratorTextCoroutine != null)
    {
      StopCoroutine(narratorTextCoroutine);
      narratorTextCoroutine = null;
    }

    if (activeNarratorText != null)
    {
      activeNarratorText.maxVisibleCharacters = int.MaxValue;
    }
  }

  private void RevealNarratorTextImmediately()
  {
    StopNarratorTextAnimation();
    if (activeNarratorText != null)
    {
      activeNarratorText.maxVisibleCharacters = narratorTextTotalCharacters > 0 ? narratorTextTotalCharacters : int.MaxValue;
    }
  }

  private void ConfigureNextButtonVisibility(TutorialStep step, AudioClip audioClip)
  {
    StopRevealNextButtonDelay();

    if (nextButtonRoot == null)
    {
      return;
    }

    if (step == null || !step.showNextButton)
    {
      SetActive(nextButtonRoot, false);
      return;
    }

    if (step.presentationMode == TutorialPresentationMode.HintOnly)
    {
      SetActive(nextButtonRoot, false);
      return;
    }

    float delay = GetNextButtonRevealDelay(step, audioClip);
    if (!showNextAfterNarration || delay <= 0f)
    {
      SetActive(nextButtonRoot, true);
      return;
    }

    SetActive(nextButtonRoot, false);
    revealNextButtonCoroutine = StartCoroutine(RevealNextButtonAfterDelay(delay));
  }

  private float GetNextButtonRevealDelay(TutorialStep step, AudioClip audioClip)
  {
    if (step == null)
    {
      return 0f;
    }

    float delay = 0f;
    if (!narratorMuted && audioClip != null)
    {
      delay = Mathf.Max(delay, audioClip.length);
    }

    if (animateNarratorText && activeNarratorText != null)
    {
      activeNarratorText.ForceMeshUpdate();
      int totalCharacters = activeNarratorText.textInfo.characterCount;
      if (totalCharacters > 0)
      {
        float typewriterDuration = audioClip != null && audioClip.length > 0.05f
          ? audioClip.length * NarratorTextAudioDurationFactor
          : totalCharacters / Mathf.Max(1f, narratorCharactersPerSecond);
        delay = Mathf.Max(delay, typewriterDuration);
      }
    }

    return delay;
  }

  private AudioClip GetNarratorAudioForCurrentLanguage(TutorialStep step)
  {
    if (step == null)
    {
      return null;
    }

    int idioma = TRADU.i != null ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);
    switch (idioma)
    {
      case TRADU.IdiomaIngles:
        return step.narratorAudioInglesMoody ? step.narratorAudioInglesMoody : step.narratorAudioIngles;
      // La primera versión china utiliza la narración inglesa existente.
      case TRADU.IdiomaChinoSimplificado:
        return step.narratorAudioIngles;
      case TRADU.IdiomaPortugues:
        return step.narratorAudioPortugues;
      default:
        return step.narratorAudio;
    }
  }

  private System.Collections.IEnumerator RevealNextButtonAfterDelay(float delay)
  {
    yield return new WaitForSecondsRealtime(Mathf.Max(0f, delay));
    revealNextButtonCoroutine = null;
    if (currentStep != null && currentStep.showNextButton)
    {
      SetActive(nextButtonRoot, true);
    }
  }

  private void StopRevealNextButtonDelay()
  {
    if (revealNextButtonCoroutine == null)
    {
      return;
    }

    StopCoroutine(revealNextButtonCoroutine);
    revealNextButtonCoroutine = null;
  }

  private void RevealNextButtonNow()
  {
    StopRevealNextButtonDelay();
    if (currentStep != null && currentStep.showNextButton)
    {
      SetActive(nextButtonRoot, true);
    }
  }

  private void PlayNarratorAudio(AudioClip audioClip)
  {
    StopNarratorMusicDucking();
    currentNarratorAudio = audioClip;
    if (narratorAudioSource == null)
    {
      return;
    }

    narratorAudioSource.Stop();
    narratorAudioSource.clip = null;

    if (narratorMuted || audioClip == null)
    {
      return;
    }

    narratorAudioSource.clip = audioClip;
    narratorAudioSource.volume = 1f;
    narratorAudioSource.PlayOneShot(audioClip, Mathf.Max(0f, narratorVolumeMultiplier));
    StartNarratorMusicDucking(audioClip);
  }

  private void StartNarratorMusicDucking(AudioClip audioClip)
  {
    if (MusicManager.Instance == null || audioClip == null)
    {
      return;
    }

    MusicManager.Instance.SetDuckingNarradorTutorial(true, NarratorMusicDuckingMaxVolume);
    narratorMusicDuckingCoroutine = StartCoroutine(RestoreNarratorMusicWhenAudioEnds(audioClip));
  }

  private System.Collections.IEnumerator RestoreNarratorMusicWhenAudioEnds(AudioClip audioClip)
  {
    float elapsed = 0f;
    float duration = audioClip != null ? audioClip.length : 0f;
    while (elapsed < duration
      && narratorAudioSource != null
      && narratorAudioSource.clip == audioClip)
    {
      elapsed += Time.unscaledDeltaTime;
      yield return null;
    }

    narratorMusicDuckingCoroutine = null;
    RestoreNarratorMusicDucking();
  }

  private void StopNarratorMusicDucking()
  {
    if (narratorMusicDuckingCoroutine != null)
    {
      StopCoroutine(narratorMusicDuckingCoroutine);
      narratorMusicDuckingCoroutine = null;
    }

    RestoreNarratorMusicDucking();
  }

  private void RestoreNarratorMusicDucking()
  {
    if (MusicManager.Instance != null)
    {
      MusicManager.Instance.SetDuckingNarradorTutorial(false, NarratorMusicDuckingMaxVolume);
    }
  }

  private void UpdateMuteVisualState()
  {
    if (muteStateGraphic != null)
    {
      muteStateGraphic.color = narratorMuted ? muteColor : unmuteColor;
    }

    bool showAudioControls = currentStep == null || currentStep.presentationMode == TutorialPresentationMode.Full;
    SetActive(mutedIndicator, showAudioControls && narratorMuted);
    SetActive(unmutedIndicator, showAudioControls && !narratorMuted);
  }

  private void StopNarratorAudio()
  {
    StopNarratorMusicDucking();

    if (narratorAudioSource == null)
    {
      return;
    }

    narratorAudioSource.Stop();
    narratorAudioSource.clip = null;
  }

  private static void SetActive(GameObject target, bool active)
  {
    if (target != null && target.activeSelf != active)
    {
      target.SetActive(active);
    }
  }

  private static bool UsesSameButton(Button a, Button b)
  {
    return a != null && b != null && a == b;
  }
}

public class TutorialInputBlockerRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
{
  private const float MinimumWorldTargetSize = 48f;

  private RectTransform[] passthroughTargets;
  private TutorialTarget dynamicPassthroughTarget;
  private bool requiresDynamicPassthroughTarget;

  public void SetPassthroughTargets(params RectTransform[] targets)
  {
    passthroughTargets = targets;
  }

  public void SetDynamicPassthroughTarget(TutorialTarget target, bool required)
  {
    dynamicPassthroughTarget = target;
    requiresDynamicPassthroughTarget = required;
  }

  public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
  {
    bool hasValidDynamicTarget = TryIsInsideDynamicTarget(screenPoint, eventCamera, out bool isInsideDynamicTarget);
    if (isInsideDynamicTarget)
    {
      return false;
    }

    // Si el objetivo aun no aparecio o quedo fuera de pantalla, no cerramos
    // toda la UI: el tutorial se recupera en cuanto el target se registra.
    if (requiresDynamicPassthroughTarget && !hasValidDynamicTarget)
    {
      return false;
    }

    if (passthroughTargets != null)
    {
      for (int i = 0; i < passthroughTargets.Length; i++)
      {
        RectTransform target = passthroughTargets[i];
        if (target == null || !target.gameObject.activeInHierarchy)
        {
          continue;
        }

        if (ContainsScreenPoint(target, screenPoint, eventCamera))
        {
          return false;
        }
      }
    }

    return true;
  }

  private bool TryIsInsideDynamicTarget(Vector2 screenPoint, Camera eventCamera, out bool isInside)
  {
    isInside = false;
    TutorialTarget target = dynamicPassthroughTarget;
    if (target == null || !target.gameObject.activeInHierarchy)
    {
      return false;
    }

    RectTransform targetRect = GetInteractiveRect(target);
    if (targetRect != null && targetRect.gameObject.activeInHierarchy)
    {
      isInside = ContainsScreenPoint(targetRect, screenPoint, eventCamera);
      return true;
    }

    if (!target.TryGetScreenPosition(out Vector3 targetPosition))
    {
      return false;
    }

    Vector2 targetSize = target.GetHighlightSize();
    float halfWidth = Mathf.Max(MinimumWorldTargetSize, targetSize.x) * 0.5f;
    float halfHeight = Mathf.Max(MinimumWorldTargetSize, targetSize.y) * 0.5f;
    isInside = Mathf.Abs(screenPoint.x - targetPosition.x) <= halfWidth
      && Mathf.Abs(screenPoint.y - targetPosition.y) <= halfHeight;
    return true;
  }

  private static RectTransform GetInteractiveRect(TutorialTarget target)
  {
    Selectable selectable = target.GetComponentInParent<Selectable>();
    if (selectable != null && selectable.IsActive())
    {
      RectTransform selectableRect = selectable.transform as RectTransform;
      if (selectableRect != null)
      {
        return selectableRect;
      }
    }

    return target.rectTransform;
  }

  private static bool ContainsScreenPoint(RectTransform target, Vector2 screenPoint, Camera fallbackCamera)
  {
    Canvas canvas = target.GetComponentInParent<Canvas>();
    Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
    Camera targetCamera = rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
      ? null
      : rootCanvas.worldCamera != null
        ? rootCanvas.worldCamera
        : fallbackCamera;

    return RectTransformUtility.RectangleContainsScreenPoint(target, screenPoint, targetCamera);
  }
}
