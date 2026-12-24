using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Data;
using System;
using UnityEngine.UI;
using System.Threading.Tasks;
using UnityEngine.EventSystems;

public class MenuDescanso : MonoBehaviour
{
  const int MaxExtraSuministrosDescanso = 20;
  const int TipoNodoClaro = 3;
  const int TipoNodoAsentamiento = 4;
  const int TipoNodoRecursos = 5;
  const int TipoNodoPuestoComercial = 6;
  const int TipoNodoSantuario = 14;
  const string TooltipEmboscadaNormalId = "campania_emboscada_normal";


  public TextMeshProUGUI tareaCivilDescripcion;

  // SFX de descanso: arrastrar clip desde el Inspector
  public AudioClip sfxDescanso;
  [Range(0f, 1f)] public float sfxDescansoVolumen = 0.9f;
  private AudioSource sfxDescansoSource;

  // Maneja audio al descansar: iniciar/terminar, con control de emboscada
  void IniciarAudioDescansoSimple()
  {
    if (MusicManager.Instance != null && sfxDescanso != null)
    {
      MusicManager.Instance.PlaySFXYReanudar(sfxDescanso, sfxDescansoVolumen, 0.8f);
    }
  }

  [SerializeField] private GameObject btnRecoleccionSum;
  [SerializeField] private GameObject btnRecoleccionMat;
  [SerializeField] private GameObject btnFiesta;
  [SerializeField] private GameObject btnDiaLibre;
  [SerializeField] private GameObject btnAlerta;

  [SerializeField] private TextMeshProUGUI textExploracionChances;
  [SerializeField] private TextMeshProUGUI textEmboscadaChances;

  public int chancesAtaqueACaravana;
  private int chancesExploracion;
  private int tareaCivilSeleccionada;
  private bool descansoEnCurso;
  internal bool DescansoActivo => descansoEnCurso;
  private bool forzarEventoBroteTutorialEnDescanso;
  private bool hoversTareasCivilesConfigurados;
  private GameObject botonPedirAyuda;
  private MenuDescansoVista vistaDescanso;
  private bool bajasRacionesPrevistas;
  private void LateUpdate()
  {
    if (!vistaDescansoActiva) return;
    var cm = CampaignManager.Instance;
    if (cm && bajasRacionesPrevistas != cm.BajasRaciones) ActualizarVistaDescanso();
    else vistaDescanso?.Ubicar();
  }
  private bool vistaDescansoActiva;
  private bool ayudaDescansoAbierta;
  private Graphic fondoDescansoAnterior;
  private bool fondoDescansoAnteriorVisible;
  private readonly List<CanvasGroup> gruposDescansoAnterior = new List<CanvasGroup>();
  private readonly Dictionary<GameObject, Vector3> escalaOriginalBotonesTareasCiviles = new Dictionary<GameObject, Vector3>();

  float valor = 0;

  void Awake()
  {
    ConfigurarHoversTareasCiviles();
    ActualizarVisibilidadBotonPedirAyuda();
  }

  private CampamentoDescanso campamentoVisual;

  void OnEnable()
  {
    ActualizarVisibilidadBotonPedirAyuda();
    ObituarioHomenajes.RegistrarDescanso(this, true);
    PrepararVistaDescanso();
    ActualizarBotonHomenajes();
    campamentoVisual = CampamentoDescanso.Abrir(CampaignManager.Instance);
  }

  void OnDisable()
  {
    if (campamentoVisual) campamentoVisual.CerrarMenu();
    ObituarioHomenajes.RegistrarDescanso(this, false);
    BitacoraPestanas.Instance?.SalirDeTributos(this);
    ayudaDescansoAbierta = false;
    vistaDescanso?.Mostrar(false);
  }

  private void PrepararVistaDescanso()
  {
    vistaDescansoActiva = CampaignManager.Instance != null && !LibroUI.TutorialClasico;
    if (vistaDescansoActiva && vistaDescanso == null)
    {
      fondoDescansoAnterior = GetComponent<Graphic>();
      fondoDescansoAnteriorVisible = fondoDescansoAnterior != null && fondoDescansoAnterior.enabled;
      foreach (Transform hijo in transform)
        gruposDescansoAnterior.Add(hijo.gameObject.AddComponent<CanvasGroup>());
      vistaDescanso = new MenuDescansoVista((RectTransform)transform, SeleccionarActividadCivil, Descansar,
        () => gameObject.SetActive(false), AbrirObituarioDesdeDescanso, AlternarPanelAyudaNuevo,
        AlternarSolicitudAyudaNueva, CerrarPanelAyudaNuevo, AbrirMejorasDesdeDescanso);
    }

    if (fondoDescansoAnterior != null)
      fondoDescansoAnterior.enabled = !vistaDescansoActiva && fondoDescansoAnteriorVisible;
    foreach (CanvasGroup grupo in gruposDescansoAnterior)
    {
      grupo.enabled = vistaDescansoActiva;
      grupo.alpha = 0;
      grupo.blocksRaycasts = false;
      grupo.interactable = false;
    }

    vistaDescanso?.Mostrar(vistaDescansoActiva);
    if (!vistaDescansoActiva) return;
    if (widgetTributos != null) widgetTributos.gameObject.SetActive(false);
    if (toggleMenuMisiones != null) toggleMenuMisiones.SetIsOnWithoutNotify(false);
    if (goMenuMisiones != null) goMenuMisiones.SetActive(false);
    ActualizarVistaDescanso();
  }

  internal static int DuracionTareaCivil(int tarea) => tarea == 5 ? 6 : tarea == 4 ? 10 : 8;
  // La Feria gasta un 20% de la racion diaria extra al terminar el descanso.
  const float ExtraRacionFeria = 0.2f;
  internal const int EsperanzaBaseFeria = 15;

  internal static string RelatoFeria() => VistaCampaniaUI.L(
    "Los civiles organizan una feria para levantar el ánimo de la caravana.",
    "The civilians hold a fair to lift the caravan’s spirits.",
    "Os civis organizam uma feira para animar a caravana.",
    "平民举办集市，为商队打气。");

  private void AbrirMejorasDesdeDescanso()
  {
    var menu = CampaignManager.Instance ? CampaignManager.Instance.scMenuCaravana : null;
    if (!menu) return;
    if (!menu.MenuMejorasEstaAbierto()) menu.AbrirMenuMejoras();
    // Si el tutorial impide abrir Mejoras, no cerrar el descanso ni saltar el paso.
    if (menu.MenuMejorasEstaAbierto()) gameObject.SetActive(false);
  }

  private void ActualizarVistaDescanso()
  {
    if (!vistaDescansoActiva || vistaDescanso == null) return;
    int tarea = tareaCivilSeleccionada > 0 ? tareaCivilSeleccionada : 1;
    bool solicitaAyuda = toggleMenuMisiones != null && toggleMenuMisiones.isOn;
    string sinTirada = null;
    if (solicitaAyuda)
      sinTirada = VistaCampaniaUI.L("Con una misión de salvamento activa se omite la tirada de emboscada.",
        "An active rescue mission skips the ambush roll.", "Uma missão de resgate ativa pula a rolagem de emboscada.", "启用救援任务后，跳过伏击判定。");
    else if (CampaignManager.Instance != null && CampaignManager.Instance.DebugIgnorarCombatesActivo)
      sinTirada = VistaCampaniaUI.L("La configuración actual omite los combates.", "The current settings skip battles.",
        "A configuração atual pula os combates.", "当前设置跳过战斗。");
    var cm = CampaignManager.Instance;
    if (!cm) return;
    bajasRacionesPrevistas = cm.BajasRaciones;
    int minimo = 0, maximo = 0;
    if (tarea == 1)
    {
      minimo = (int)cm.AplicarRecoleccionSuministrosPresagios(valor);
      maximo = (int)cm.AplicarRecoleccionSuministrosPresagios(valor + MaxExtraSuministrosDescanso);
    }
    else if (tarea == 2)
    {
      minimo = (int)cm.AplicarRecoleccionMaterialesPresagios(valor);
      maximo = (int)cm.AplicarRecoleccionMaterialesPresagios(valor + 10);
    }
    vistaDescanso.Actualizar(tarea, DuracionTareaCivil(tarea), minimo, maximo, ExtraRacionFeria,
      chancesExploracion, chancesAtaqueACaravana, sinTirada, FeriaBloqueadaPorLluvia(),
      ObituarioHomenajes.CantidadPendientes, ObituarioHomenajes.CantidadProgramados, solicitaAyuda);
  }

  private void AlternarPanelAyudaNuevo()
  {
    ayudaDescansoAbierta = !ayudaDescansoAbierta;
    RefrescarPanelAyudaNuevo();
  }

  private void CerrarPanelAyudaNuevo()
  {
    ayudaDescansoAbierta = false;
    RefrescarPanelAyudaNuevo();
  }

  private void AlternarSolicitudAyudaNueva()
  {
    if (toggleMenuMisiones == null) return;
    if (!toggleMenuMisiones.isOn && (MetaprogresionManager.Instance == null || MetaprogresionManager.Instance.MisionesSalvamento < 1)) return;
    toggleMenuMisiones.SetIsOnWithoutNotify(!toggleMenuMisiones.isOn);
    ActualizarVistaDescanso();
    RefrescarPanelAyudaNuevo();
  }

  private void RefrescarPanelAyudaNuevo()
  {
    var meta = MetaprogresionManager.Instance;
    int suministros = 30 + (meta != null ? meta.SerriaTierGranjas * 15 : 0);
    string recompensa = VistaCampaniaUI.L(
      $"+25 Esperanza · +{suministros} Suministros\n+20 Materiales · +200 Oro\n+1 Explorador o Acechador",
      $"+25 Hope · +{suministros} Supplies\n+20 Materials · +200 Gold\n+1 Explorer or Stalker",
      $"+25 Esperança · +{suministros} Suprimentos\n+20 Materiais · +200 Ouro\n+1 Explorador ou Espreitador",
      $"+25 希望 · +{suministros} 补给\n+20 材料 · +200 金币\n+1 探索者或潜猎者");
    vistaDescanso?.MostrarAyuda(ayudaDescansoAbierta, meta != null ? meta.MisionesSalvamento : 0,
      toggleMenuMisiones != null && toggleMenuMisiones.isOn, recompensa);
  }

  // ---------- Homenajes a los caidos (ver ObituarioHomenajes) ----------
  private RectTransform widgetTributos;
  internal Transform AccesoHomenajes => vistaDescansoActiva ? vistaDescanso?.AccesoHomenajes : widgetTributos?.Find("Abrir Obituario");
  private TextMeshProUGUI tituloTributos;
  private TextMeshProUGUI cantidadTributos;
  private ScrollRect tributosElegidos;
  private Sprite velaTributo;
  private Sprite placaTributo;
  private Vector2 posicionPedirAyuda;

  // Lo llama el Obituario al elegir/quitar un homenaje: recalcula chances y el widget.
  public void RefrescarPorHomenajes()
  {
    if (!gameObject.activeInHierarchy)
    {
      return;
    }

    SeleccionarActividadCivil(tareaCivilSeleccionada > 0 ? tareaCivilSeleccionada : 1);
    ActualizarBotonHomenajes();
  }

  private TMP_FontAsset FuenteTributos()
  {
    return BitacoraTextos.Idioma == TRADU.IdiomaChinoSimplificado
      ? CampaignManager.Instance?.logDeCampania?.PlantillaTexto?.font ?? textEmboscadaChances.font
      : textEmboscadaChances.font;
  }

  private void ActualizarBotonHomenajes()
  {
    bool enTutorial = CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial();
    if (vistaDescansoActiva)
    {
      ActualizarVistaDescanso();
      return;
    }
    bool mostrar = !enTutorial && ObituarioHomenajes.HayHomenajesPendientes && textEmboscadaChances != null;
    if (botonPedirAyuda != null && botonPedirAyuda.transform is RectTransform ayuda)
      ayuda.anchoredPosition = posicionPedirAyuda + (mostrar ? Vector2.up * 17f : Vector2.zero);

    if (!mostrar)
    {
      if (widgetTributos != null)
        widgetTributos.gameObject.SetActive(false);
      return;
    }

    if (widgetTributos == null)
      CrearWidgetTributos();

    widgetTributos.gameObject.SetActive(true);
    tituloTributos.font = cantidadTributos.font = FuenteTributos();
    tituloTributos.text = BitacoraTextos.T("Tributos", "Tributes", "Tributos", "悼念");
    cantidadTributos.text = ObituarioHomenajes.CantidadPendientes.ToString();
    ActualizarRetratosTributos();
  }

  private void CrearWidgetTributos()
  {
    const float ancho = 132f;
    velaTributo = Resources.Load<Sprite>("Bitacora/VelaFuneraria");
    placaTributo = Resources.Load<Sprite>("Bitacora/PlacaTributos");
    var llama = Resources.Load<Sprite>("Bitacora/LlamaFuneraria");

    // La placa ocupa el pie del compartimento de Pedir ayuda.
    widgetTributos = VistaCampaniaUI.Rect(transform, "WidgetTributos");
    if (goMenuMisiones != null && goMenuMisiones.transform.parent == transform)
      widgetTributos.SetSiblingIndex(goMenuMisiones.transform.GetSiblingIndex());
    widgetTributos.anchorMin = widgetTributos.anchorMax = new Vector2(0.5f, 0.5f);
    widgetTributos.pivot = new Vector2(0f, 1f);
    Vector2 centro = botonPedirAyuda != null ? posicionPedirAyuda : new Vector2(-156f, -159.9f);
    widgetTributos.anchoredPosition = centro + new Vector2(-ancho * 0.5f, -4f);
    widgetTributos.sizeDelta = new Vector2(ancho, 40f);

    RectTransform placa = VistaCampaniaUI.Rect(widgetTributos, "Abrir Obituario");
    VistaCampaniaUI.Ubicar(placa, 0, 0, ancho, 40);
    FondoTributo(placa, true);
    AgregarBotonTributo(placa, AbrirObituarioDesdeDescanso);

    ObituarioVisualDescanso.CrearVela(placa, velaTributo, llama, new Vector2(-42f, -6f), 23f);
    tituloTributos = TextoTributo(placa, "Tributos", 17, VistaCampaniaUI.Marfil, 38, 8, 63, 24);
    cantidadTributos = TextoTributo(placa, "Cantidad", 20, new Color32(239, 195, 130, 255), 101, 8, 22, 24);

    RectTransform ventana = VistaCampaniaUI.Rect(widgetTributos, "Tributos elegidos");
    ventana.SetAsFirstSibling();
    VistaCampaniaUI.Ubicar(ventana, -130, 0, 134, 0);
    VistaCampaniaUI.Sólido(ventana, Color.clear, true);
    ventana.gameObject.AddComponent<RectMask2D>();
    tributosElegidos = ventana.gameObject.AddComponent<ScrollRect>();
    tributosElegidos.viewport = ventana;
    tributosElegidos.content = VistaCampaniaUI.Rect(ventana, "Retratos");
    tributosElegidos.horizontal = false;
    tributosElegidos.movementType = ScrollRect.MovementType.Clamped;
    tributosElegidos.scrollSensitivity = 34f;
  }

  private void ActualizarRetratosTributos()
  {
    RectTransform contenido = tributosElegidos.content;
    for (int i = contenido.childCount - 1; i >= 0; i--)
    {
      GameObject anterior = contenido.GetChild(i).gameObject;
      anterior.SetActive(false);
      Destroy(anterior);
    }

    const float paso = 52f;
    int fila = 0;
    foreach (ObituarioRegistroSaveData registro in BitacoraArchivo.Obituario)
    {
      if (!ObituarioHomenajes.EstaProgramado(registro))
        continue;

      RectTransform tarjeta = VistaCampaniaUI.Rect(contenido, "Homenaje a " + registro.nombre);
      VistaCampaniaUI.Ubicar(tarjeta, 0, fila * paso, 134, 49);
      FondoTributo(tarjeta, false);
      Sprite retrato = CampaignManager.Instance.ObtenerRetratoObituario(registro);
      Image imagen = ImagenTributo(tarjeta, "Retrato", retrato ?? velaTributo, new Color32(160, 146, 132, 255), 8, 3, 42, 43);
      if (retrato != null) FichaPersonajeCampania.AplicarFiltro(imagen);

      var nombre = TextoTributo(tarjeta, registro.nombre, 15, VistaCampaniaUI.Marfil, 51, 11, 55, 26);
      nombre.font = FuenteTributos();
      nombre.richText = false;
      nombre.overflowMode = TextOverflowModes.Ellipsis;

      RectTransform cancelar = VistaCampaniaUI.Rect(tarjeta, "Cancelar homenaje de " + registro.nombre);
      VistaCampaniaUI.Ubicar(cancelar, 106, 11, 21, 26);
      VistaCampaniaUI.Sólido(cancelar, new Color32(101, 55, 44, 224), true);
      AgregarBotonTributo(cancelar, () => ObituarioHomenajes.AlternarProgramado(registro));
      var cruz = TextoTributo(cancelar, "×", 19, VistaCampaniaUI.Marfil, 0, 0, 21, 26);
      cruz.font = FuenteTributos();
      fila++;
    }

    float alto = fila * paso;
    VistaCampaniaUI.Ubicar(contenido, 0, 0, 134, alto);
    tributosElegidos.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(alto, 2f * paso));
    tributosElegidos.StopMovement();
    tributosElegidos.gameObject.SetActive(fila > 0);
  }

  private void FondoTributo(RectTransform rect, bool raycast)
  {
    Image fondo = VistaCampaniaUI.Sólido(rect, placaTributo != null ? Color.white : new Color32(29, 24, 21, 255), raycast);
    fondo.sprite = placaTributo;
  }

  private static void AgregarBotonTributo(RectTransform rect, UnityEngine.Events.UnityAction accion)
  {
    var boton = rect.gameObject.AddComponent<Button>();
    boton.targetGraphic = rect.GetComponent<Image>();
    ColorBlock colores = boton.colors;
    colores.highlightedColor = colores.selectedColor = new Color32(255, 229, 186, 255);
    colores.pressedColor = new Color32(193, 166, 139, 255);
    colores.fadeDuration = 0.12f;
    boton.colors = colores;
    boton.onClick.AddListener(accion);
  }

  private static Image ImagenTributo(Transform padre, string nombre, Sprite sprite, Color color,
      float x, float y, float ancho, float alto)
  {
    RectTransform rect = VistaCampaniaUI.Rect(padre, nombre);
    VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
    Image imagen = VistaCampaniaUI.Sólido(rect, color);
    imagen.sprite = sprite;
    imagen.preserveAspect = true;
    imagen.enabled = sprite != null;
    return imagen;
  }

  private static TextMeshProUGUI TextoTributo(Transform padre, string texto, float tamano, Color color,
      float x, float y, float ancho, float alto)
  {
    var etiqueta = VistaCampaniaUI.Texto(padre, "Etiqueta", tamano, color, TextAlignmentOptions.Center, FontStyles.Bold);
    VistaCampaniaUI.Ubicar(etiqueta.rectTransform, x, y, ancho, alto);
    VistaCampaniaUI.AjustarTexto(etiqueta, 11, tamano);
    etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
    etiqueta.text = texto;
    return etiqueta;
  }

  private void AbrirObituarioDesdeDescanso()
  {
    if (BitacoraPestanas.Instance == null && CampaignManager.Instance != null)
    {
      BitacoraPestanas.Asegurar(CampaignManager.Instance.logDeCampania);
    }

    BitacoraPestanas.Instance?.MostrarTributoPendiente(this);
  }

  private void ActualizarVisibilidadBotonPedirAyuda()
  {
    if (botonPedirAyuda == null)
    {
      Transform contenedor = transform.Find("Misiones");
      botonPedirAyuda = contenedor != null ? contenedor.gameObject : null;
      if (contenedor is RectTransform ayuda)
        posicionPedirAyuda = ayuda.anchoredPosition;
    }

    bool enTutorial = CampaignManager.Instance != null
      && CampaignManager.Instance.DebeUsarConfiguracionTutorial();
    if (botonPedirAyuda != null)
    {
      botonPedirAyuda.SetActive(!enTutorial);
    }

    if (enTutorial && goMenuMisiones != null)
    {
      goMenuMisiones.SetActive(false);
    }
    if (enTutorial && toggleMenuMisiones != null)
    {
      toggleMenuMisiones.SetIsOnWithoutNotify(false);
    }
  }

  private void ConfigurarHoversTareasCiviles()
  {
    if (hoversTareasCivilesConfigurados)
    {
      return;
    }

    hoversTareasCivilesConfigurados = true;
    RegistrarHoverTareaCivil(btnRecoleccionSum, 1);
    RegistrarHoverTareaCivil(btnRecoleccionMat, 2);
    RegistrarHoverTareaCivil(btnFiesta, 3);
    RegistrarHoverTareaCivil(btnDiaLibre, 4);
    RegistrarHoverTareaCivil(btnAlerta, 5);
  }

  private void RegistrarHoverTareaCivil(GameObject boton, int tareaCivil)
  {
    if (boton == null)
    {
      return;
    }
    if (!escalaOriginalBotonesTareasCiviles.ContainsKey(boton))
    {
      escalaOriginalBotonesTareasCiviles.Add(boton, boton.transform.localScale);
    }

    EventTrigger trigger = boton.GetComponent<EventTrigger>();
    if (trigger == null)
    {
      trigger = boton.AddComponent<EventTrigger>();
    }
    if (trigger.triggers == null)
    {
      trigger.triggers = new List<EventTrigger.Entry>();
    }

    AgregarEventoTareaCivil(trigger, EventTriggerType.PointerEnter, () => MostrarDescripcionHoverTareaCivil(tareaCivil));
    AgregarEventoTareaCivil(trigger, EventTriggerType.PointerExit, RestaurarDescripcionTareaCivilSeleccionada);
  }

  private void AgregarEventoTareaCivil(EventTrigger trigger, EventTriggerType tipo, Action accion)
  {
    EventTrigger.Entry entrada = new EventTrigger.Entry { eventID = tipo };
    entrada.callback.AddListener(_ => accion());
    trigger.triggers.Add(entrada);
  }

  private void MostrarDescripcionHoverTareaCivil(int tareaCivil)
  {
    if (tareaCivilSeleccionada <= 0)
    {
      SeleccionarActividadCivil(1);
    }

    int tareaSeleccionadaGuardada = tareaCivilSeleccionada;
    int chancesAtaqueGuardadas = chancesAtaqueACaravana;
    int chancesExploracionGuardadas = chancesExploracion;
    float valorGuardado = valor;
    string textoEmboscadaGuardado = textEmboscadaChances != null ? textEmboscadaChances.text : null;
    string textoExploracionGuardado = textExploracionChances != null ? textExploracionChances.text : null;

    SeleccionarActividadCivil(tareaCivil);

    tareaCivilSeleccionada = tareaSeleccionadaGuardada;
    chancesAtaqueACaravana = chancesAtaqueGuardadas;
    chancesExploracion = chancesExploracionGuardadas;
    valor = valorGuardado;
    ActualizarEscalaTareaCivilSeleccionada();

    if (textEmboscadaChances != null)
    {
      textEmboscadaChances.text = textoEmboscadaGuardado;
    }

    if (textExploracionChances != null)
    {
      textExploracionChances.text = textoExploracionGuardado;
    }
  }

  private void RestaurarDescripcionTareaCivilSeleccionada()
  {
    SeleccionarActividadCivil(tareaCivilSeleccionada > 0 ? tareaCivilSeleccionada : 1);
  }

  private void ActualizarEscalaTareaCivilSeleccionada()
  {
    ActualizarEscalaBotonTareaCivil(btnRecoleccionSum, tareaCivilSeleccionada == 1);
    ActualizarEscalaBotonTareaCivil(btnRecoleccionMat, tareaCivilSeleccionada == 2);
    ActualizarEscalaBotonTareaCivil(btnFiesta, tareaCivilSeleccionada == 3);
    ActualizarEscalaBotonTareaCivil(btnDiaLibre, tareaCivilSeleccionada == 4);
    ActualizarEscalaBotonTareaCivil(btnAlerta, tareaCivilSeleccionada == 5);
  }

  private void ActualizarEscalaBotonTareaCivil(GameObject boton, bool seleccionado)
  {
    if (boton == null)
    {
      return;
    }

    if (!escalaOriginalBotonesTareasCiviles.TryGetValue(boton, out Vector3 escalaOriginal))
    {
      escalaOriginal = boton.transform.localScale;
      escalaOriginalBotonesTareasCiviles.Add(boton, escalaOriginal);
    }

    boton.transform.localScale = seleccionado ? escalaOriginal * 1.15f : escalaOriginal;
  }

  private bool FeriaBloqueadaPorLluvia()
  {
    return CampaignManager.Instance != null && CampaignManager.Instance.intTipoClima == 3;
  }

  private void ActualizarDisponibilidadFeria()
  {
    if (btnFiesta == null)
    {
      return;
    }

    bool bloqueada = FeriaBloqueadaPorLluvia();
    if (btnFiesta.transform.childCount > 0)
    {
      btnFiesta.transform.GetChild(0).gameObject.SetActive(!bloqueada);
    }

    Button boton = btnFiesta.GetComponent<Button>();
    if (boton != null)
    {
      boton.interactable = !bloqueada;
    }
  }

  public void SeleccionarActividadCivil(int n)
  {
    ActualizarDisponibilidadFeria();

    if (FeriaBloqueadaPorLluvia()) //Lluvia desactiva fiesta
    {
      if (n == 3)
      { n = 1; }
    }


    Actualizar();
    if (n == 1) //Suministros
    {
     /* btnRecoleccionSum.transform.gameObject.SetActive(false);
      btnRecoleccionMat.transform.gameObject.SetActive(true);
      btnFiesta.transform.gameObject.SetActive(true);
      btnDiaLibre.transform.gameObject.SetActive(true);
      btnAlerta.transform.gameObject.SetActive(true);*/



      tareaCivilSeleccionada = n;
      valor = (CampaignManager.Instance.GetCivilesActual() / 3) / 100 * (100 + CampaignManager.Instance.scAtributosZona.modRecoleccionSuministros);

      // Lluvia/Nieve -15%, Tormenta de Nieve -20% (Barrera contra la Intemperie: -8% / -10%)
      valor = valor * BarreraIntemperie.MultiplicadorRecoleccion(CampaignManager.Instance.intTipoClima, BarreraIntemperie.Activa);
      if (CampaignManager.Instance.intTipoClima == 5) //Niebla
      {
        valor = valor * 0.80f; // -20% recoleccion suministors si hay niebla
      }
      if (CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == 5) //Bonus recoleccion nodo recursos
      {
        valor = valor * 1.2f; // +20% recoleccion
      }
      // Carro Almacen (Despensa): +10% de Recoleccion de Suministros por nivel desde el II.
      valor = valor * (1f + MejorasCaravanaBalance.BonusRecoleccionSuministrosAlmacen(CampaignManager.Instance.mejoraCaravanaAlmacen) / 100f);


      tareaCivilDescripcion.text = TRADU.i.Traducir("<b><u>Recolección de Suministros</b></u>\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("Los civiles reúnen suministros cerca del campamento.\n\n");
      int suministrosMinimos = (int)CampaignManager.Instance.AplicarRecoleccionSuministrosPresagios(valor);
      int suministrosMaximos = (int)CampaignManager.Instance.AplicarRecoleccionSuministrosPresagios(valor + MaxExtraSuministrosDescanso);
      tareaCivilDescripcion.text += "<color=#d8a205>• +" + suministrosMinimos + "–" + suministrosMaximos + " " + TRADU.i.Traducir("Suministros") + "</color>\n\n";

      chancesAtaqueACaravana = 25 + CampaignManager.Instance.scAtributosZona.modChanceEmboscada;
      chancesExploracion = 60 + CampaignManager.Instance.scAtributosZona.modChanceExploracion;


    }
    else if (n == 2) //Materiales
    {
      /*btnRecoleccionSum.gameObject.SetActive(true);
      btnRecoleccionMat.gameObject.SetActive(false);
      btnFiesta.gameObject.SetActive(true);
      btnDiaLibre.gameObject.SetActive(true);
      btnAlerta.gameObject.SetActive(true);*/

      tareaCivilSeleccionada = n;
      valor = (CampaignManager.Instance.GetCivilesActual() / 5) / 100 * (100 + CampaignManager.Instance.scAtributosZona.modRecoleccionMateriales);
      if (CampaignManager.Instance.intTipoClima == 5) //Niebla
      {
        valor = valor * 0.80f; // -20% recoleccion materiales si hay niebla
      }
      if (CampaignManager.Instance.intTipoClima == 4 || CampaignManager.Instance.intTipoClima == 10) //Nieve -15%, Tormenta -20% (Barrera: -8% / -10%)
      {
        valor = valor * BarreraIntemperie.MultiplicadorRecoleccion(CampaignManager.Instance.intTipoClima, BarreraIntemperie.Activa);
      }
      if (CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == 5) //Bonus recoleccion nodo recursos
      {
        valor = valor * 1.2f; // +20% recoleccion 
      }


      tareaCivilDescripcion.text = TRADU.i.Traducir("<b><u>Recolección de Materiales</b></u>\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("Los civiles reúnen materiales básicos de la región.\n\n");
      int materialesMinimos = (int)CampaignManager.Instance.AplicarRecoleccionMaterialesPresagios(valor);
      int materialesMaximos = (int)CampaignManager.Instance.AplicarRecoleccionMaterialesPresagios(valor + 10);
      tareaCivilDescripcion.text += "<color=#d8a205>• +" + materialesMinimos + "–" + materialesMaximos + " " + TRADU.i.Traducir("Materiales") + "</color>\n\n";

      chancesAtaqueACaravana = 25 + CampaignManager.Instance.scAtributosZona.modChanceEmboscada;
      chancesExploracion = 60 + CampaignManager.Instance.scAtributosZona.modChanceExploracion;




    }
    else if (n == 3) //Fiesta
    {
     /* btnRecoleccionSum.transform.gameObject.SetActive(true);
      btnRecoleccionMat.transform.gameObject.SetActive(true);
      btnFiesta.transform.gameObject.SetActive(false);
      btnDiaLibre.transform.gameObject.SetActive(true);
      btnAlerta.transform.gameObject.SetActive(true);*/

      tareaCivilSeleccionada = n;

      tareaCivilDescripcion.text = TRADU.i.Traducir("<b><u>Feria</b></u>\n\n");
      tareaCivilDescripcion.text += RelatoFeria() + "\n\n";
      tareaCivilDescripcion.text += $"<color=#d8a205>+{EsperanzaBaseFeria} {TRADU.i.Traducir("Esperanza")}</color>\n";

      chancesAtaqueACaravana = 30 + CampaignManager.Instance.scAtributosZona.modChanceEmboscada;
      chancesExploracion = 60 + CampaignManager.Instance.scAtributosZona.modChanceExploracion;


    }
    else if (n == 4) //Dia Libre
    {
     /* btnRecoleccionSum.transform.gameObject.SetActive(true);
      btnRecoleccionMat.transform.gameObject.SetActive(true);
      btnFiesta.transform.gameObject.SetActive(true);
      btnDiaLibre.transform.gameObject.SetActive(false);
      btnAlerta.transform.gameObject.SetActive(true);*/

      tareaCivilSeleccionada = n;

      tareaCivilDescripcion.text = TRADU.i.Traducir("<b><u>Día Libre</b></u>\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("Los civiles descansan para recobrar fuerzas.\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#d8a205>• +6 Esperanza</color>\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#d8a205>• Fatiga se reinicia a 0</color>\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#d8a205>• Curación de personajes +10%</color>\n\n");

      chancesAtaqueACaravana = 20 + CampaignManager.Instance.scAtributosZona.modChanceEmboscada;
      chancesExploracion = 50 + CampaignManager.Instance.scAtributosZona.modChanceExploracion;



    }
    else if (n == 5) //Alerta
    {
    /*  btnRecoleccionSum.transform.gameObject.SetActive(true);
      btnRecoleccionMat.transform.gameObject.SetActive(true);
      btnFiesta.transform.gameObject.SetActive(true);
      btnDiaLibre.transform.gameObject.SetActive(true);
      btnAlerta.transform.gameObject.SetActive(false);*/

      tareaCivilSeleccionada = n;

      tareaCivilDescripcion.text = TRADU.i.Traducir("<b><u>Estado de Alerta</b></u>\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("Los civiles más aptos vigilan los alrededores del campamento.\n\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#d8a205>• Riesgo de ataque a la caravana: reducido</color>\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#d8a205>• Exploración +20%</color>\n");
      tareaCivilDescripcion.text += TRADU.i.Traducir("<color=#bb280d>• Esperanza −10</color>\n\n");

      chancesAtaqueACaravana = 0 + CampaignManager.Instance.scAtributosZona.modChanceEmboscada;
      chancesExploracion = 80 + CampaignManager.Instance.scAtributosZona.modChanceExploracion;


    }

    int horasTarea = DuracionTareaCivil(n);
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    string etiquetaDuracion = idioma == TRADU.IdiomaIngles
      ? "Duration: "
      : idioma == TRADU.IdiomaPortugues ? "Duração: "
      : idioma == TRADU.IdiomaChinoSimplificado ? "持续时间：" : "Duración: ";
    tareaCivilDescripcion.text += "<color=#B8C7D9>" + etiquetaDuracion + Mathf.RoundToInt(horasTarea) + "h</color>";

    Actualizar();
    ActualizarEscalaTareaCivilSeleccionada();
    ActualizarVistaDescanso();

  }

  private void Actualizar()
  {
    CampaignManager campaignManager = CampaignManager.Instance;
    bool enTutorial = campaignManager != null && campaignManager.DebeUsarConfiguracionTutorial();

    if (CampaignManager.Instance.intTipoClima == 3) // Lluvia
    {
      chancesAtaqueACaravana -= 10;
    }
    else if (CampaignManager.Instance.intTipoClima == 4 || CampaignManager.Instance.intTipoClima == 5) // Nieve o niebla
    {
      chancesAtaqueACaravana -= 20;
    }
    if (CampaignManager.Instance.intTipoClima == 10) //Tormenta de Nieve
    {
      chancesAtaqueACaravana -= 25;
    }
    if (CampaignManager.Instance.intTipoClima == 5) //Niebla
    {
      chancesExploracion -= 10;
    }


    chancesExploracion += MetaprogresionManager.Instance.SerriaTierAlmenaras * 3;

    
    //Aliento negro aumenta chances de ataque a caravana
    chancesAtaqueACaravana += (int)(CampaignManager.Instance.GetValorAlientoNegro() / 10f);

    //Actividades que toquen emboscada y exploracion van aca 
    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
      if (pers == null || !pers.PuedeRealizarActividades())
      {
        continue;
      }

      if (pers.ActividadSeleccionada == 7) //Explorador: Caza
      {
        chancesAtaqueACaravana += 3;

      }
      if (pers.ActividadSeleccionada == 14) //Acechador: Vigilar Desde Las Sombras
      {
        chancesAtaqueACaravana -= 5;

      }

    }



    if (CampaignManager.Instance.scMenuSequito.TieneSequito(5)) { chancesAtaqueACaravana += 2; } //Herboristas, aumentan chances 2%
    chancesAtaqueACaravana += CampaignManager.Instance.ObtenerModificadorChanceEmboscadaTraits();

    chancesExploracion += 3 + ((CampaignManager.Instance.mejoraCaravanaCatalejos - 1) * 2);

    chancesExploracion += CampaignManager.Instance.ExploracionSumadaPorActividades();
    chancesExploracion += CampaignManager.Instance.ObtenerModificadorChanceExploracionTraits();

    if (CampaignManager.Instance != null && CampaignManager.Instance.estadosCaravana != null)
    {
      chancesExploracion += CampaignManager.Instance.estadosCaravana.ObtenerModificadorExploracionPendiente();
      chancesAtaqueACaravana += CampaignManager.Instance.estadosCaravana.ObtenerModificadorEmboscadaDescansoPendiente();
    }

    float duracionDescansoHoras = DuracionTareaCivil(tareaCivilSeleccionada);
    if (campaignManager.AccionIncluyeNoche(duracionDescansoHoras))
    {
      chancesAtaqueACaravana += 5;
    }

    int modificadorDescansoExploracion = tareaCivilSeleccionada == 5 ? 20 : 0;
    chancesExploracion = CampaignManager.Instance.ObtenerChanceExploracionDescanso(modificadorDescansoExploracion);

    // +10% por cada homenaje a un caido elegido para este descanso.
    chancesAtaqueACaravana += ObituarioHomenajes.ModificadorEmboscadaDescanso;

    // Descansar en un nodo de pelea (normal/elite) tras la batalla: -15%. En Zona Expuesta: -25%.
    if (CampaignManager.Instance.scMapaManager.nodoActual != null)
    {
      int tipoNodoDescanso = CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo;
      if (tipoNodoDescanso == 1 || tipoNodoDescanso == 8) { chancesAtaqueACaravana -= 15; }
      else if (tipoNodoDescanso == 11) { chancesAtaqueACaravana -= 25; }
    }

    if (CampaignManager.Instance.intTipoClima == 6) //Almas Danzantes
    {
      chancesAtaqueACaravana = 0;
    }
    if (CampaignManager.Instance.intTipoClima == 9) //Masacre Zarkil
    {
      chancesAtaqueACaravana += 10;
    }
    if (CampaignManager.Instance.intTipoClima == CampaignManager.ClimaDerrumbe) //Derrumbe: ni los Zarkil se acercan
    {
      chancesAtaqueACaravana -= 20;
    }

    if (enTutorial)
    {
      chancesAtaqueACaravana = 0;
    }
    if (CampaignManager.Instance.scMapaManager.nodoActual != null &&
        CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoAsentamiento)
    {
      chancesAtaqueACaravana = 0;
    }

    chancesAtaqueACaravana = CampaignManager.Instance.LuzSagrada ? 0 : Mathf.Clamp(chancesAtaqueACaravana, 0, 100);

    chancesExploracion = Mathf.Clamp(chancesExploracion, 0, 100);

    textEmboscadaChances.text = TRADU.i.Traducir("Las probabilidades de sufrir un ataque a la Caravana ") + chancesAtaqueACaravana + "%";
    textExploracionChances.text = TRADU.i.Traducir("Las probabilidades de exploración: ") + chancesExploracion + "%";

  }

  public void Descansar()
  {
    if (CampaignManager.Instance != null &&
        CampaignManager.Instance.scMapaManager != null &&
        CampaignManager.Instance.scMapaManager.nodoActual != null &&
        CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoAsentamiento)
    {
      CampaignManager.Instance.EscribirAdvertenciaLog(TRADU.i.Traducir("<color=#FF6666>El descanso normal no está disponible dentro de un Asentamiento.</color>"));
      gameObject.SetActive(false);
      return;
    }
    forzarEventoBroteTutorialEnDescanso = DebeForzarEventoDescansoTutorial();
    TutorialEvents.Emit("ui.descanso_confirmado", gameObject);
    EjecutarDescansoSeguro();
  }

  private async void EjecutarDescansoSeguro()
  {
    if (descansoEnCurso)
    {
      return;
    }

    descansoEnCurso = true;
    try
    {
      await DescansarAsync();
    }
    catch (OperationCanceledException)
    {
      // Se cargo otra partida o se volvio al menu durante el descanso.
    }
    catch (Exception ex)
    {
      Debug.LogException(ex, this);
    }
    finally
    {
      if (campamentoVisual && campamentoVisual.Reproduciendo) campamentoVisual.Terminar(true);
      descansoEnCurso = false;
    }
  }

  public async Task CompletarResultadosDescansoTrasCarga(int tareaCivil)
  {
    tareaCivilSeleccionada = tareaCivil;
    CampaignManager.Instance.ObtenerSnapshotResultadosDescanso(
      out _,
      out valor,
      out chancesExploracion,
      out chancesAtaqueACaravana);
    await DescansarAsync(true);
  }

  private void IntentarEncontrarAtajoSuperficieTrasDescanso()
  {
    Nodo nodoActual = CampaignManager.Instance != null &&
                      CampaignManager.Instance.scMapaManager != null
      ? CampaignManager.Instance.scMapaManager.nodoActual
      : null;

    if (nodoActual == null)
    {
      return;
    }

    int chanceAtajo = Mathf.Clamp(Mathf.FloorToInt(chancesExploracion * 0.5f), 0, 100);
    chanceAtajo = CampaignManager.Instance.AjustarChanceAtajoSuperficiePresagios(chanceAtajo);
    if (UnityEngine.Random.Range(0, 100) >= chanceAtajo)
    {
      return;
    }

    if (nodoActual.IntentarEncontrarAtajoSuperficie())
    {
      CampaignManager.Instance.EscribirLog(ObtenerTextoLogAtajoSuperficieEncontrado());
    }
  }

  private string ObtenerTextoLogAtajoSuperficieEncontrado()
  {
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    switch (idioma)
    {
      case TRADU.IdiomaIngles:
        return "-During the rest, the scouts found a hidden route.";
      case TRADU.IdiomaPortugues:
        return "-Durante o descanso, os exploradores encontraram uma rota oculta.";
      case TRADU.IdiomaChinoSimplificado:
        return "-休整期间，斥候发现了一条隐秘的路线。";
      default:
        return "-Durante el descanso los exploradores han encontrado una ruta oculta.";
    }
  }

  private bool DebeForzarEventoDescansoTutorial()
  {
    TutorialDirector director = TutorialDirector.Instance;
    TutorialStep pasoActual = director != null ? director.CurrentStep : null;
    if (pasoActual != null)
    {
      if (pasoActual.id == "Descanso1")
      {
        return true;
      }

      if (pasoActual.advanceConditions != null)
      {
        for (int i = 0; i < pasoActual.advanceConditions.Count; i++)
        {
          TutorialCondition condition = pasoActual.advanceConditions[i];
          if (condition != null && condition.eventId == TutorialEventNames.CampaignRestRandomEventContinued)
          {
            return true;
          }
        }
      }
    }

    TutorialManager tutorialLegacy = CampaignManager.Instance != null ? CampaignManager.Instance.scTutorialManager : null;
    return tutorialLegacy != null
      && tutorialLegacy.tutorialActivo
      && (tutorialLegacy.pasoActual == 24 || tutorialLegacy.pasoActual == 25);
  }

  private async Task DescansarAsync(bool omitirTranscurso = false)
  {
    CampaignManager campaignManager = CampaignManager.Instance;
    bool enTutorial = campaignManager != null && campaignManager.DebeUsarConfiguracionTutorial();
    bool autosavePendienteTrasDescanso = true;
    bool forzarEventoBroteTutorial = forzarEventoBroteTutorialEnDescanso;
    forzarEventoBroteTutorialEnDescanso = false;
    int climaInicioDescanso;
    if (omitirTranscurso)
    {
      campaignManager.ObtenerSnapshotResultadosDescanso(
        out climaInicioDescanso,
        out _,
        out _,
        out _);
    }
    else
    {
      climaInicioDescanso = campaignManager.intTipoClima;
    }
    float duracionDescansoHoras = DuracionTareaCivil(tareaCivilSeleccionada);
    Nodo nodoDescanso = campaignManager != null && campaignManager.scMapaManager != null
      ? campaignManager.scMapaManager.nodoActual
      : null;
    bool esClaro = nodoDescanso != null && nodoDescanso.tipoNodo == TipoNodoClaro;
    float multiplicadorCuracion = 1f;
    if (esClaro) multiplicadorCuracion *= 1.1f;
    if (nodoDescanso != null && nodoDescanso.tipoNodo == TipoNodoRecursos) multiplicadorCuracion *= 1.2f;
    if (tareaCivilSeleccionada == 4) multiplicadorCuracion *= 1.1f;
    Personaje purificadoraRitualDescanso = omitirTranscurso
      ? campaignManager.ObtenerPurificadoraRitualDescansoPendiente()
      : campaignManager.scMenuPersonajes.listaPersonajes.Find(personaje =>
        personaje != null
        && personaje.PuedeRealizarActividades()
        && personaje.ActividadSeleccionada == 10
        && campaignManager.EsActividadPermitidaPorClimaCampania(10));

    bool emboscadaProgramada = omitirTranscurso
      && campaignManager.DescansoTuvoEmboscadaPendienteResultados();
    if (!omitirTranscurso)
    {
    // Homenajes elegidos en el Obituario: se pagan y aplican al confirmar el descanso (antes de guardar la continuacion).
    ObituarioHomenajes.EjecutarProgramados();
    float multiplicadorAliento = esClaro ? 0.5f : 1f;
    int tiradaEmboscadaDescanso = UnityEngine.Random.Range(1, 101);
    emboscadaProgramada = !enTutorial
      && !campaignManager.DebugIgnorarCombatesActivo
      && !toggleMenuMisiones.isOn
      && nodoDescanso != null
      && nodoDescanso.tipoNodo != TipoNodoAsentamiento
      && tiradaEmboscadaDescanso <= chancesAtaqueACaravana;
    float horasHastaEmboscada = emboscadaProgramada
      ? UnityEngine.Random.Range(0f, duracionDescansoHoras)
      : duracionDescansoHoras;

    campaignManager.GuardarContinuacionDescanso(
      duracionDescansoHoras,
      tareaCivilSeleccionada,
      esClaro,
      campaignManager.ObtenerHoraActual(),
      purificadoraRitualDescanso,
      climaInicioDescanso,
      valor,
      chancesExploracion,
      chancesAtaqueACaravana,
      emboscadaProgramada,
      horasHastaEmboscada,
      tiradaEmboscadaDescanso);

    // Audio: al presionar Descansar, cortar másica con fade, reproducir SFX y reanudar.
    IniciarAudioDescansoSimple();
    if (CampaignManager.Instance.logDeCampania != null)
    {
      CampaignManager.Instance.logDeCampania.RegistrarDescanso();
    }

    gameObject.SetActive(false);

    BanterCampaignDirector.NotificarDescansoIniciado();
    await TranscurrirHorasDescanso(horasHastaEmboscada, multiplicadorAliento, multiplicadorCuracion, true, duracionDescansoHoras);
    if (emboscadaProgramada && !campaignManager.DebugIgnorarCombatesActivo)
    {
      if (campamentoVisual) campamentoVisual.Terminar(true);
      float horasRestantesTrasEmboscada = Mathf.Max(0f, duracionDescansoHoras - horasHastaEmboscada);
      campaignManager.MarcarEmboscadaDescansoConsumida(campaignManager.ObtenerHoraActual());
      campaignManager.CapturarHoraCombatePendiente(campaignManager.ObtenerHoraActual());
      campaignManager.BATALLA_EnCurso = 11;
      campaignManager.EMBOSCADA_EnCurso = 3;
      campaignManager.EscribirLog(TRADU.i.Traducir("-La Caravana ha sufrido un Ataque durante el descanso. Probabilidades ") + chancesAtaqueACaravana + TRADU.i.Traducir("% - Tirada: 1d100 = ") + tiradaEmboscadaDescanso,
        textoFlotante: CampaignManager.TextoFlotanteAtaqueDescanso());
      campaignManager.TryAutosaveCampania("descanso_interrumpido", out _);
      TutorialTooltipManager.TryShow(TooltipEmboscadaNormalId);
      // Homenaje interrumpido: toda la caravana pelea Furiosa (AdministradorEscenas) y abre con banters de furia.
      ObituarioHomenajes.HomenajeInterrumpido = ObituarioHomenajes.RealizadosEnUltimoDescanso.Count > 0;
      if (ObituarioHomenajes.HomenajeInterrumpido)
      {
        campaignManager.EscribirLog(BitacoraTextos.T(
          "-La emboscada interrumpe el homenaje a los caídos. La caravana pelea Furiosa.",
          "-The ambush interrupts the tribute to the fallen. The caravan fights Furious.",
          "-A emboscada interrompe a homenagem aos caídos. A caravana luta Furiosa.",
          "-伏击打断了对逝者的悼念。整支车队怒火中烧地投入战斗。"));
      }
      campaignManager.scMenuBatallas.EventoBatallaCaravana(0, 3);

      while (campaignManager.BATALLA_EnCurso > 0)
      {
        await Task.Yield();
        CancelarSiLaEscenaSeCerro();
      }
      ObituarioHomenajes.HomenajeInterrumpido = false;

      await TranscurrirHorasDescanso(
        horasRestantesTrasEmboscada,
        multiplicadorAliento,
        multiplicadorCuracion,
        true);
    }
    campaignManager.FinalizarContinuacionDescanso();
    }
    IntentarEncontrarAtajoSuperficieTrasDescanso();

    if (tareaCivilSeleccionada == 1)
    {
      int random = UnityEngine.Random.Range(0, MaxExtraSuministrosDescanso + 1);
      float total = CampaignManager.Instance.AplicarRecoleccionSuministrosPresagios(valor + random);

      CampaignManager.Instance.CambiarSuministrosActuales((int)total);

    } //Recoleccion Suministros

    if (tareaCivilSeleccionada == 2)
    {
      int random = UnityEngine.Random.Range(0, 11);
      float total = CampaignManager.Instance.AplicarRecoleccionMaterialesPresagios(valor + random);
      CampaignManager.Instance.CambiarMaterialesActuales((int)total);

    } //Recoleccion Materiales

    // La recolección de este descanso puede cubrir una mejora que faltaba pagar.
    campaignManager.ResolverEncargosAlTerminarDescanso();
    // Reponer una sola vez, con el nivel de Mercaderes ya actualizado.
    campaignManager.scSequitoMercaderes.GenerarItemsVendidos();

    // Consumo diario (2026-12-15): la racion se come al amanecer (CampaignManager.ConsumirRacionDiaria).
    // Aca solo queda el extra de la Feria: un 20% de la racion diaria.
    float consumo = 0f;
    if (tareaCivilSeleccionada == 3)
    {
      consumo = CampaignManager.Instance.ObtenerConsumoDiarioSuministros() * ExtraRacionFeria;
      CampaignManager.Instance.CambiarEsperanzaActual(EsperanzaBaseFeria);
    } //Fiesta

    //Modificadores de Climas
    if (climaInicioDescanso == 2) //Calor capturado al comenzar el descanso
    {
      if (tareaCivilSeleccionada == 4) // y se descansa, da +5 esperanza
      {
        CampaignManager.Instance.CambiarEsperanzaActual(5);
        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Tener un Día Libre en plena Ola de Calor cayó bien entre los Civiles. +5 Esperanza"));
      }
      else
      {
        Personaje barreraTrabajo = BarreraIntemperie.ObtenerProtector(); // Canalizador: Barrera contra la Intemperie (-1 en vez de -3)
        CampaignManager.Instance.CambiarEsperanzaActual(-BarreraIntemperie.EsperanzaPorTrabajarConCalor(barreraTrabajo != null)); //si se hace otra cosa, -3
        CampaignManager.Instance.EscribirLog(barreraTrabajo != null
          ? BarreraIntemperie.LogTrabajoCalor(barreraTrabajo)
          : TRADU.i.Traducir("-Tener que trabajar en plena Ola de Calor cayó mal entre los Civiles. -3 Esperanza"));
      }

    }


    //Actividades Personajes Al Descansar
    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
      //Saca Fatiga de campaña
      pers.SetCampFatigado(false);

      if (pers.TieneRasgo(PersonajeTraitCatalog.TraitDulcesSuenos))
      {
        pers.AplicarMoralAltaHoras(48f, DiarioPersonal.Sueno);
        int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
        string mensajeDulcesSuenos = idiomaTrait switch
        {
          TRADU.IdiomaIngles => pers.sNombre + " sleeps peacefully. Gains High Morale for 48h.",
          TRADU.IdiomaPortugues => pers.sNombre + " dorme em paz. Recebe Moral Alta por 48h.",
          _ => pers.sNombre + " duerme plácidamente. Obtiene Moral Alta por 48h."
        };
        CampaignManager.Instance.EscribirLog("-" + mensajeDulcesSuenos);
      }

      if (pers.TieneRasgo(PersonajeTraitCatalog.TraitPesadillasRecurrentes))
      {
        pers.AplicarMoralBajaHoras(24f, DiarioPersonal.Pesadilla);
        int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
        string mensajePesadillas = idiomaTrait switch
        {
          TRADU.IdiomaIngles => pers.sNombre + " suffers recurring nightmares. Gains Low Morale for 1 day.",
          TRADU.IdiomaPortugues => pers.sNombre + " sofre pesadelos recorrentes. Recebe Moral Baixa por 1 dia.",
          _ => pers.sNombre + " sufre pesadillas recurrentes. Obtiene Baja Moral por 1 día."
        };
        CampaignManager.Instance.EscribirLog("-" + mensajePesadillas);
      }

    }

    //Efectos de Sequitos al descansar
    if (CampaignManager.Instance.scMenuSequito.TieneSequito(4) && tareaCivilSeleccionada == 3) //Artistas
    {
      CampaignManager.Instance.CambiarEsperanzaActual(5);
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-En la Feria, los Artistas han realizado un espectáculo que ha levantado el ánimo de los Civiles. +5 Esperanza"));
    }
    if (CampaignManager.Instance.scMenuSequito.TieneSequito(5)) //Herboristas
    {
      CampaignManager.Instance.scSequitoHerboristas.cantBalsamoFort = 2;
      CampaignManager.Instance.scSequitoHerboristas.cantBalsamoReflej = 2;
      CampaignManager.Instance.scSequitoHerboristas.cantBalsamoMental = 2;
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Herboristas han preparado sus Bálsamos."));
    }
    if (CampaignManager.Instance.scMenuSequito.TieneSequito(11)) //Esclavos
    {
      int random = UnityEngine.Random.Range(10, 16);

      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Esclavos han recolectado ") + random + TRADU.i.Traducir(" Materiales."));
      CampaignManager.Instance.CambiarMaterialesActuales(random);
    }

    if (CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoPuestoComercial)
    {
      int oroGenerado = Mathf.RoundToInt(CampaignManager.Instance.GetCivilesActual()) * 2;
      if (oroGenerado > 0)
      {
        CampaignManager.Instance.CambiarOroActual(oroGenerado);

        string mensajeComercio = TRADU.i.nIdioma switch
        {
          TRADU.IdiomaIngles => "-The civilians traded goods at the Trading Post and generated " + oroGenerado + " Gold, which they donated to the Caravan.",
          TRADU.IdiomaPortugues => "-Os civis trocaram mercadorias no Posto Comercial e geraram " + oroGenerado + " de Ouro, que doaram para a Caravana.",
          TRADU.IdiomaChinoSimplificado => "-平民在贸易站交换了货物，获得了 " + oroGenerado + " 金币，并将其捐赠给了车队。",
          _ => "-Los civiles intercambiaron bienes en el Puesto Comercial y han generado " + oroGenerado + " Oro, que han donado a la Caravana."
        };

        CampaignManager.Instance.EscribirLog(mensajeComercio);
      }
    }

    if (CampaignManager.Instance.PuedeBendecirAlDescansar)
    {
      CampaignManager.Instance.BendecirPersonajesSantuario(96f);
      CampaignManager.Instance.DescansoEnRelicario();

      string mensajeSantuario = TRADU.i.nIdioma switch
      {
        TRADU.IdiomaIngles => "-Resting in the Sanctuary blesses all characters for 96 h.",
        TRADU.IdiomaPortugues => "-Descansar no Santuário abençoa todos os personagens por 96 h.",
        TRADU.IdiomaChinoSimplificado => "-在圣所休整会为所有角色赋予持续96小时的祝福。",
        _ => "-Descansar en el Santuario bendice a todos los personajes por 96 h."
      };

      CampaignManager.Instance.EscribirLog(mensajeSantuario);
    }






    CampaignManager.Instance.BosqueArdienteMecanicaIncendio(40);
    CampaignManager.Instance.PasoVientoHeladoMecanicaRituales(30);

    int fatiga = CampaignManager.Instance.GetFatigaActual();
    if (tareaCivilSeleccionada == 4)
    { fatiga++; CampaignManager.Instance.CambiarEsperanzaActual(6); } //Día libre

    if (tareaCivilSeleccionada == 5)
    { CampaignManager.Instance.CambiarEsperanzaActual(-10); } //Alerta



    // Refugiados y hambre: ahora viven en la racion diaria del amanecer (CampaignManager.ConsumirRacionDiaria).
    CampaignManager.Instance.CambiarFatigaActual(-fatiga);
    if (consumo > 0f)
    {
      CampaignManager.Instance.CambiarSuministrosActuales(-Mathf.Min((int)consumo, CampaignManager.Instance.GetSuministrosActuales()));
    }

    CampaignManager.Instance.AplicarPresagiosDescanso();
    gameObject.SetActive(false);

    int alcanceExploracion = Mathf.Max(1, CampaignManager.Instance.ObtenerDistanciaVisionEfectiva());
    CampaignManager.Instance.scMapaManager.nodoActual.TiradaExploracion(chancesExploracion, true, "", false, alcanceExploracion, pasiva: true);

    //Efectos Esperanza en Descanso - Se van Civiles
    if (CampaignManager.Instance.GetEsperanzaActual() < 20 && CampaignManager.Instance.GetEsperanzaActual() > 10)
    {
      int random = UnityEngine.Random.Range(1, 5);
      CampaignManager.Instance.CambiarCivilesActuales(-random);
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Por la baja Esperanza, ") + random + TRADU.i.Traducir(" Civiles han abandonado la Caravana."));

    }
    else if (CampaignManager.Instance.GetEsperanzaActual() <= 10)
    {
      int random = UnityEngine.Random.Range(1, 11);
      CampaignManager.Instance.CambiarCivilesActuales(-random);
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Por la muy baja Esperanza, ") + random + TRADU.i.Traducir(" Civiles han abandonado la Caravana."));
    }

    //Efectos Esperanza en Descanso 
    if (CampaignManager.Instance.GetEsperanzaActual() > 79 && CampaignManager.Instance.GetEsperanzaActual() < 90)
    {
      int random = Mathf.RoundToInt(UnityEngine.Random.Range(1, 21) + CampaignManager.Instance.GetCivilesActual() / 3f);
      CampaignManager.Instance.CambiarOroActual(random);

      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Debido al optimismo que rodea la Caravana, los Civiles han donado Oro: ") + random);
    }
    else if (CampaignManager.Instance.GetEsperanzaActual() >= 90)
    {
      int random = Mathf.RoundToInt(UnityEngine.Random.Range(1, 21) + CampaignManager.Instance.GetCivilesActual() / 2f);
      CampaignManager.Instance.CambiarOroActual(random);
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Debido al gran optimismo que rodea la Caravana, los Civiles han donado Oro: ") + random);

    }

    if (purificadoraRitualDescanso != null)
    {
      CampaignManager.Instance.CambiarValorAlientoNegroHoras(-5f);
      string mensajeRitualDescanso = TRADU.i.nIdioma switch
      {
        TRADU.IdiomaIngles => " keeps the protective circles burning while the Caravan sleeps. As the rest ends, the Black Breath recedes by 5 h.",
        TRADU.IdiomaPortugues => " mantém os círculos de proteção acesos enquanto a Caravana dorme. Ao fim do descanso, o Sopro Negro recua 5 h.",
        TRADU.IdiomaChinoSimplificado => "会让防护法阵在车队沉睡时持续燃烧。休整结束时，黑息会后退5小时。",
        _ => " mantiene encendidos los círculos de protección mientras la Caravana duerme. Al concluir el descanso, el Aliento Negro retrocede 5 h."
      };
      CampaignManager.Instance.EscribirLog("-" + purificadoraRitualDescanso.sNombre + mensajeRitualDescanso);
    }

    CampaignManager.Instance.FinalizarAccionTemporal();
    CampaignManager.Instance.AplicarTraitsMoraleAmbientales();

    #region Acechadores Sueldo
    //Sueldo Acechadores
    int cantidadAcechadores = CampaignManager.Instance.CuantosPersonajesSonDeTalClase(4); //Acechadores
    if (cantidadAcechadores > 0 && CampaignManager.Instance.GetEsperanzaActual() < 70) //Si la esperanza es menor a 70, los Acechadores cobran su sueldo.
    {
      int sueldoAcechadores = cantidadAcechadores * 20;
      CampaignManager.Instance.CambiarOroActual(-sueldoAcechadores);
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Acechadores en la Caravana se han cobrado su sueldo por Oro: ") + sueldoAcechadores);
    }
    else if (cantidadAcechadores > 0) //Si la esperanza es mayor o igual a 70, no cobran.
    {
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Debido a la alta Esperanza, los Acechadores han decidido no cobrar su sueldo esta vez."));

    }
    #endregion

    float randomEvento = UnityEngine.Random.Range(0, 100);
    float factorEventoBuenoMalo = 36 + CampaignManager.Instance.GetEsperanzaActual() / 5 + CampaignManager.Instance.ObtenerModificadorChanceEventoTraits();
    factorEventoBuenoMalo = CampaignManager.Instance.AjustarChanceEventoBuenoPresagios(factorEventoBuenoMalo);
    bool descansoEnNodoEvento = CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == 2;
    bool descansoEnAsentamiento = CampaignManager.Instance.scMapaManager.nodoActual != null &&
                                  CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoAsentamiento;

    // Las Tiendas ya no dan Esperanza al descansar: ahora amplian la capacidad de personajes y de milicianos.



    if (forzarEventoBroteTutorial)
    {
      CampaignManager.Instance.EmpezarEvento(IdsEventoCampania.BroteEntreLasBrasas);
      autosavePendienteTrasDescanso = false;
    }
    else if (!toggleMenuMisiones.isOn) //Si no pidió rescate, todo normal
    {
      //Probabilidad emboscada
      // (Audio) Se maneja al principio de Descansar()

      if (emboscadaProgramada)
      {
        // La emboscada ya se resolvió en la hora sorteada y el descanso continuó al regresar.
        // (Audio) Ignorado: la másica de batalla se maneja en AdministradorEscenas
      }
      else //no puede haber evento y emboscada
      {
        if (!enTutorial && !descansoEnNodoEvento)
        {
          bool eventoBueno = randomEvento < factorEventoBuenoMalo
            || CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoClaro;

          bool eventoIniciado = eventoBueno
            ? CampaignManager.Instance.EmpezarEventoBueno(TipoOrigenEventoCampania.Descanso)
            : CampaignManager.Instance.EmpezarEventoMalo(TipoOrigenEventoCampania.Descanso);

          if (eventoIniciado)
          {
            autosavePendienteTrasDescanso = false;
          }
        }

        // (Audio) Ya se reanudó desde MusicManager tras terminar el SFX

      }
    }
    else
    {
      if (!enTutorial)
      {
        CampaignManager.Instance.EmpezarEvento(IdsEventoCampania.MisionSalvamento); //Evento de Mision de Rescate
        autosavePendienteTrasDescanso = false;
        MetaprogresionManager.Instance.MisionesSalvamento--;
      }
    }

    if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 26)
    { CampaignManager.Instance.scTutorialManager.SiguientePaso(); }
    goMenuMisiones.SetActive(false);
    CampaignManager.Instance.RefrescarBarraPersonajesCampania(true);

    if (autosavePendienteTrasDescanso &&
        CampaignManager.Instance.scMapaManager != null &&
        CampaignManager.Instance.scMapaManager.nodoActual != null &&
        CampaignManager.Instance.scMapaManager.nodoActual.tipoNodo == TipoNodoPuestoComercial)
    {
      CampaignManager.Instance.AbrirPuestoComercial(false);
    }

    campaignManager.MarcarResultadosDescansoCompletados(otorgarPremioClaro: true);
    if (autosavePendienteTrasDescanso)
    {
      campaignManager.TryAutosaveCampania("descanso", out _);
    }
    else
    {
      campaignManager.AutoguardarAlCerrarEventoDeDescanso();
    }
  }

  internal async Task TranscurrirHorasDescanso(
    float horas,
    float multiplicadorAliento,
    float multiplicadorCuracion,
    bool actualizarContinuacionPendiente,
    float? horasPrevistas = null)
  {
    if (horas <= .0001f) return;
    campamentoVisual = CampamentoDescanso.Abrir(CampaignManager.Instance);
    try
    {
      // Mostrar la duración prevista evita anticipar una emboscada.
      if (campamentoVisual) campamentoVisual.Iniciar(horasPrevistas ?? horas);
      await AvanzarHorasDescanso(horas, multiplicadorAliento, multiplicadorCuracion, actualizarContinuacionPendiente);
    }
    finally
    {
      if (campamentoVisual) campamentoVisual.Terminar();
    }
  }

  // Las tareas async sobreviven a la escena: sin este corte, un descanso abandonado seguia corriendo sobre la partida cargada despues.
  private void CancelarSiLaEscenaSeCerro()
  {
    if (this == null) throw new OperationCanceledException();
  }

  private async Task AvanzarHorasDescanso(float horas, float multiplicadorAliento, float multiplicadorCuracion,
    bool actualizarContinuacionPendiente)
  {
    float restantes = Mathf.Max(0f, horas);
    while (restantes > 0.0001f)
    {
      CancelarSiLaEscenaSeCerro();
      float delta = Mathf.Min(restantes, Mathf.Max(0f, Time.deltaTime));
      if (delta > 0f)
      {
        CampaignManager.Instance.AvanzarTiempoCampania(
          delta,
          TipoAvanceTiempoCampania.Descanso,
          multiplicadorAliento,
          multiplicadorCuracion,
          true);
        restantes -= delta;
        if (actualizarContinuacionPendiente)
        {
          CampaignManager.Instance.AvanzarProgresoDescansoPendiente(delta);
        }
      }
      await Task.Yield();
    }
  }

  public GameObject climaNieve;
  public GameObject climaLluvia;
  public GameObject climaNiebla;
  public GameObject climaAlmasDanzantes;
  public GameObject climaAuroraBoreal;
  public GameObject climaMasacre;

  void ResetearVisualesClima()
  {
    climaNieve.SetActive(false);
    climaLluvia.SetActive(false);
    climaNiebla.SetActive(false);
    climaAuroraBoreal.SetActive(false);
    climaMasacre.SetActive(false);
    climaAlmasDanzantes.SetActive(false);
  }

  public void SincronizarVisualesClimaDesdeEstadoActual()
  {
    ResetearVisualesClima();

    if (CampaignManager.Instance == null)
    {
      return;
    }

    switch (CampaignManager.Instance.intTipoClima)
    {
      case 3:
        if (climaLluvia != null) climaLluvia.SetActive(true);
        break;
      case 4:
      case 10:
        if (climaNieve != null) climaNieve.SetActive(true);
        break;
      case 5:
        if (climaNiebla != null) climaNiebla.SetActive(true);
        break;
      case 6:
        if (climaAlmasDanzantes != null) ActivarAlmasDanzantes();
        break;
      case 7:
        if (climaAuroraBoreal != null) climaAuroraBoreal.SetActive(true);
        break;
      case 9:
        if (climaMasacre != null) climaMasacre.SetActive(true);
        break;
    }
  }

  bool IntentarAplicarMasacreNedukazalDebug()
  {
    if (CampaignManager.Instance == null
      || !CampaignManager.Instance.EstaActivoDebugForzarMasacreNedukazal()
      || CampaignManager.Instance.scAtributosZona == null
      || CampaignManager.Instance.scAtributosZona.ID != 3)
    {
      return false;
    }

    ResetearVisualesClima();
    if (climaMasacre != null)
    {
      climaMasacre.SetActive(true);
    }

    CampaignManager.Instance.AplicarClimaMasacreNedukazalForzada();
    CampaignManager.Instance.CambiarEsperanzaActual(-10);
    return true;
  }

  bool IntentarAplicarAuroraPasoVientoHeladoDebug()
  {
    if (CampaignManager.Instance == null)
    {
      return false;
    }

    return CampaignManager.Instance.IntentarAplicarClimaAuroraPasoVientoHeladoDebug(false, true);
  }

  bool DebeForzarAlmasDanzantesTutorial()
  {
    if (CampaignManager.Instance == null || !CampaignManager.Instance.DebeUsarConfiguracionTutorial())
    {
      return false;
    }

    bool tutorialLegacyActivo = CampaignManager.Instance.scTutorialManager != null
      && CampaignManager.Instance.scTutorialManager.tutorialActivo;
    int pasoTutorial = tutorialLegacyActivo ? CampaignManager.Instance.scTutorialManager.pasoActual : 5;
    return pasoTutorial > 4;
  }

  void ActivarAlmasDanzantes()
  {
    if (!climaAlmasDanzantes.TryGetComponent<AlmasCaravana>(out _))
      climaAlmasDanzantes.AddComponent<AlmasCaravana>();
    climaAlmasDanzantes.SetActive(true);
  }

  void AplicarClimaAlmasDanzantesTutorial()
  {
    ResetearVisualesClima();
    if (climaAlmasDanzantes != null)
    {
      ActivarAlmasDanzantes();
    }

    CampaignManager.Instance.intTipoClima = 6;
    CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
    if (CampaignManager.Instance.widgetClima != null)
    {
      CampaignManager.Instance.widgetClima.sprite = ClimaZonaCatalog.IconoFantasma();
    }

    CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Las Almas Danzantes de animales inocentes guían a la caravana. Mientras permanezcan, no habrá emboscadas."));
    CampaignManager.Instance.RefrescarVfxClimaCalor();
    if (CampaignManager.Instance.scMapaManager != null)
    {
      CampaignManager.Instance.scMapaManager.RefrescarVisibilidadExploracion();
    }
  }

  static string TextoClimaLocalizado(string es, string en, string pt, string zh)
  {
    switch (TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol)
    {
      case TRADU.IdiomaIngles: return en;
      case TRADU.IdiomaPortugues: return pt;
      case TRADU.IdiomaChinoSimplificado: return zh;
      default: return es;
    }
  }

  public void TiradaClima()
  {
    if (IntentarAplicarAuroraPasoVientoHeladoDebug())
    {
      return;
    }

    if (IntentarAplicarMasacreNedukazalDebug())
    {
      return;
    }

    bool climaAnteriorTormenta = CampaignManager.Instance.intTipoClima == 10;
    bool climaAnteriorDerrumbe = CampaignManager.Instance.intTipoClima == CampaignManager.ClimaDerrumbe;
    bool climaAnteriorNieve = CampaignManager.Instance.intTipoClima == 4;
    int random = UnityEngine.Random.Range(0, 100);
    if (CampaignManager.Instance.DebeUsarConfiguracionTutorial())
    {
      if (DebeForzarAlmasDanzantesTutorial())
      {
        AplicarClimaAlmasDanzantesTutorial();
        return;
      }
      else
      { random = 1; } //Siempre sol en los primeros pasos del tutorial
    }

    bool bloquearCalorPorInicioDeZona = CampaignManager.Instance != null
      && CampaignManager.Instance.ConsumirBloqueoOlaDeCalorEnSiguienteTiradaClima();
    bool bosque = CampaignManager.Instance.scAtributosZona.ID == FocosIncendioBosque.IdZona;
    if (bosque && CampaignManager.Instance.intTipoClima == ClimaZonaCatalog.ClimaFuegoFurioso)
    {
      // Sortear directamente entre los demás climas, conservando sus pesos relativos.
      var zona = CampaignManager.Instance.scAtributosZona;
      int excluidos = zona.Clima_chances_Calor - zona.Clima_chances_Sol;
      random = UnityEngine.Random.Range(0, 100 - excluidos);
      if (random >= zona.Clima_chances_Sol) random += excluidos;
    }
    if (bloquearCalorPorInicioDeZona)
    {
      int inicioRangoCalor = CampaignManager.Instance.scAtributosZona.Clima_chances_Sol;
      int finRangoCalor = CampaignManager.Instance.scAtributosZona.Clima_chances_Calor;
      int intentos = 0;
      while (random >= inicioRangoCalor && random < finRangoCalor && intentos < 32)
      {
        random = UnityEngine.Random.Range(0, 100);
        intentos++;
      }

      if (random >= inicioRangoCalor && random < finRangoCalor)
      {
        random = Mathf.Clamp(finRangoCalor, 1, 100);
      }
    }

    // Tormenta de Nieve (Paso Viento Helado): tirada propia antes del clima; si sale, se ignora la tirada de clima.
    // 20% base, +20% si el clima actual es Nieve. Nunca dura más de un día.
    AtributosZona zonaClima = CampaignManager.Instance.scAtributosZona;
    bool enPasoVientoHelado = zonaClima != null && zonaClima.ID == 2;
    bool tormentaNieve = false;
    if (enPasoVientoHelado && !CampaignManager.Instance.DebeUsarConfiguracionTutorial())
    {
      if (bloquearCalorPorInicioDeZona && CampaignManager.Instance.EstaActivoDebugTormentaNieveInicialPaso())
      {
        tormentaNieve = true; // Debug: clima inicial del Paso = Tormenta de Nieve
      }
      else if (!climaAnteriorTormenta)
      {
        int chancesTormenta = ClimaZonaCatalog.ChancesTormentaNieveBase
          + (climaAnteriorNieve ? ClimaZonaCatalog.BonusTormentaNieveTrasNieve : 0);
        tormentaNieve = UnityEngine.Random.Range(0, 100) < chancesTormenta;
      }
    }

    // Derrumbe (Nedukazal, pedido de Pablo 2026-12-13): tirada propia como la Tormenta de Nieve.
    // 20%; si no sale, Oscuridad/Masacre se reparten 62/38 (= 50/30 del total). Nunca dos días seguidos (dura hasta el próximo amanecer, máx. 24 h).
    bool derrumbe = zonaClima != null && zonaClima.ID == 3
      && !CampaignManager.Instance.DebeUsarConfiguracionTutorial()
      && !climaAnteriorDerrumbe
      && UnityEngine.Random.Range(0, 100) < ClimaZonaCatalog.ChancesDerrumbeNedukazal;

    ResetearVisualesClima();





    if (tormentaNieve)
    {
      AplicarClimaTormentaNieve();
    }
    else if (derrumbe)
    {
      AplicarClimaDerrumbe();
    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_Sol)
    {
      CampaignManager.Instance.intTipoClima = 1;
      CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_sol;

      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Es un día hermoso. +10% Rango de Visión."));

    }
    else if (bosque && random < zonaClima.Clima_chances_Calor)
    {
      CampaignManager.Instance.IniciarFuegoFurioso();
    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_Calor)
    {
      CampaignManager.Instance.intTipoClima = 2;
      CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_calor;

      Personaje barreraCalor = BarreraIntemperie.ObtenerProtector(); // Canalizador: Barrera contra la Intemperie
      if (barreraCalor != null)
      {
        CampaignManager.Instance.EscribirLog(BarreraIntemperie.LogCalor(barreraCalor));
      }
      else
      {
        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-La Ola de Calor se hace insoportable. +1 Fatiga."));
      }
      CampaignManager.Instance.CambiarFatigaActual(BarreraIntemperie.FatigaPorCalor(barreraCalor != null));
    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_Lluvia)
    {
      climaLluvia.SetActive(true);
      CampaignManager.Instance.intTipoClima = 3;
      CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_lluvia;

      Personaje barreraLluvia = BarreraIntemperie.ObtenerProtector(); // Canalizador: Barrera contra la Intemperie
      if (barreraLluvia != null)
      {
        CampaignManager.Instance.EscribirLog(BarreraIntemperie.LogLluvia(barreraLluvia));
      }
      else
      {
        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-La Lluvia hace el viaje más difícil. -5 Esperanza."));
      }
      CampaignManager.Instance.CambiarEsperanzaActual(-BarreraIntemperie.EsperanzaPorLluvia(barreraLluvia != null));

      CampaignManager.Instance.DesactivarIncendiosPorLluvia(true);

    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_Nieve)
    {
      climaNieve.SetActive(true);
      CampaignManager.Instance.intTipoClima = 4;
      CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_nieve;
      CampaignManager.Instance.EscribirLog(TextoClimaLocalizado(
        "-La Nieve cubre el camino y entorpece la marcha de la caravana.",
        "-Snow covers the road and slows the caravan's march.",
        "-A Neve cobre o caminho e atrasa a marcha da caravana.",
        "-积雪覆盖道路，拖慢了车队的行进。"));
    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_Niebla)
    {
      climaNiebla.SetActive(true);
      CampaignManager.Instance.intTipoClima = 5;
      CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_niebla;
    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_EspecialZona1)
    {
      if (CampaignManager.Instance.scAtributosZona.ID == 1) //Bosque Ardiente - Almas Danzantes
      {
        ActivarAlmasDanzantes();

        CampaignManager.Instance.intTipoClima = 6;
        CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
        CampaignManager.Instance.widgetClima.sprite = ClimaZonaCatalog.IconoFantasma();


        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Las Almas Danzantes de animales inocentes guían a la caravana. Mientras permanezcan, no habrá emboscadas."));
      }
      if (CampaignManager.Instance.scAtributosZona.ID == 2) //Paso Helado - Aurora Boreal
      {
        climaAuroraBoreal.SetActive(true);

        CampaignManager.Instance.intTipoClima = 7;
        CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
        CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_auroraboreal;


        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-La Aurora Boreal maravilla a toda la caravana. +10 Esperanza"));
        CampaignManager.Instance.CambiarEsperanzaActual(10);
      }

      if (CampaignManager.Instance.scAtributosZona.ID == 3) //Nedukazal - Oscuridad
      {
        CampaignManager.Instance.intTipoClima = 8;
        CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
        CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_NedukazalNormal;

      }


    }
    else if (random < CampaignManager.Instance.scAtributosZona.Clima_chances_EspecialZona2)
    {
      if (CampaignManager.Instance.scAtributosZona.ID == 3) //Nedukazal - Masacre
      {
        climaMasacre.SetActive(true);
        CampaignManager.Instance.intTipoClima = 9;
        CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
        CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.clima_NedukazalMasacre;
        CampaignManager.Instance.CambiarEsperanzaActual(-10);
      }


    }




    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.RefrescarVfxClimaCalor();
      if (CampaignManager.Instance.scMapaManager != null)
      {
        CampaignManager.Instance.scMapaManager.RefrescarVisibilidadExploracion();
      }
    }

  }

  private void AplicarClimaDerrumbe()
  {
    CampaignManager.Instance.intTipoClima = CampaignManager.ClimaDerrumbe;
    CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
    CampaignManager.Instance.widgetClima.sprite = ClimaZonaCatalog.IconoDerrumbe();
    CampaignManager.Instance.EscribirLog(TextoClimaLocalizado(
      "-Un Derrumbe sacude la bóveda: polvo y piedras caen sobre Nedukazal. Se ve menos y la marcha es más lenta, pero ni los Zarkil se acercan.",
      "-A Cave-in shakes the vault: dust and stones fall over Nedukazal. Vision drops and the march slows, but not even the Zarkil come near.",
      "-Um Desabamento sacode a abóbada: poeira e pedras caem sobre Nedukazal. Vê-se menos e a marcha fica mais lenta, mas nem os Zarkil se aproximam.",
      "-塌方震动了穹顶：尘土与碎石落满奈杜卡萨尔。视野变差、行军变慢，但连扎基尔也不敢靠近。"));
  }

  private void AplicarClimaTormentaNieve()
  {
    if (climaNieve != null) climaNieve.SetActive(true);
    CampaignManager.Instance.intTipoClima = 10;
    CampaignManager.Instance.RegistrarClimaExclusivoDescubierto(CampaignManager.Instance.intTipoClima);
    CampaignManager.Instance.widgetClima.sprite = CampaignManager.Instance.ObtenerSpriteTormentaNieve();
    CampaignManager.Instance.EscribirLog(TextoClimaLocalizado(
      "-Una Tormenta de Nieve azota el Paso. Solo se puede Descansar, hacer Guardia o sostener la Barrera contra la Intemperie.",
      "-A Snowstorm lashes the Pass. Only Rest, Guard or Weather Ward is possible.",
      "-Uma Tempestade de Neve açoita o Passo. Só é possível Descansar, Vigiar ou sustentar a Barreira contra as Intempéries.",
      "-暴风雪席卷山口。只能休息、警戒或维持风雨屏障。"));
    CampaignManager.Instance.NormalizarActividadesPorClimaCampania();
  }

  public TextMeshProUGUI txtCantidadMisionesdisp;
  public TextMeshProUGUI txtResMision;
 

  public GameObject goMenuMisiones;

  public GameObject descIngles;
  public GameObject descEsp;
  
  public Toggle toggleMenuMisiones;
  public void AbrirMenuMisiones()
  {
    if (CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial())
    {
      if (goMenuMisiones != null)
      {
        goMenuMisiones.SetActive(false);
      }
      return;
    }

    goMenuMisiones.SetActive(!goMenuMisiones.activeInHierarchy);
    int misionesDisponibles = MetaprogresionManager.Instance.MisionesSalvamento;
    txtCantidadMisionesdisp.text = TRADU.i.Traducir("Misiones Disponibles: ") + misionesDisponibles;
    toggleMenuMisiones.isOn = false;

    if (MetaprogresionManager.Instance.MisionesSalvamento < 1) { toggleMenuMisiones.interactable = false; }
    else { toggleMenuMisiones.interactable = true; }

    if (TRADU.i.nIdioma == 1) //Español
    {
      descIngles.SetActive(false);
      descEsp.SetActive(true);
      int suministros = 30;
      suministros += MetaprogresionManager.Instance.SerriaTierGranjas * 15;

      txtResMision.text = $"+25 Esperanza\n+{suministros} Suministros\n+20 Materiales\n+200 Oro\n+1 Explorador o Acechador";
    }
    else if (TRADU.i.nIdioma == 2)
    {
      descIngles.SetActive(true);
      descEsp.SetActive(false);
      int suministros = 30;
      suministros += MetaprogresionManager.Instance.SerriaTierGranjas * 15;
      txtResMision.text = $"+25 Hope\n+{suministros} Supplies\n+20 Materials\n+200 Gold\n+1 Explorer or Stalker";

    }
    else if (TRADU.i.nIdioma == TRADU.IdiomaPortugues)
    {
      descIngles.SetActive(false);
      descEsp.SetActive(true);
      int suministros = 30;
      suministros += MetaprogresionManager.Instance.SerriaTierGranjas * 15;
      txtResMision.text = $"+25 Esperança\n+{suministros} Suprimentos\n+20 Materiais\n+200 Ouro\n+1 Explorador ou Espreitador";
    }
    else if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      descIngles.SetActive(false);
      descEsp.SetActive(true);
      int suministros = 30;
      suministros += MetaprogresionManager.Instance.SerriaTierGranjas * 15;
      txtResMision.text = $"+25 希望\n+{suministros} 补给\n+20 材料\n+200 金币\n+1 探路者或潜猎者";
    }




  }



}
