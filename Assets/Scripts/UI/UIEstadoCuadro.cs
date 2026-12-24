using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class UIEstadoCuadro : MonoBehaviour, ICanvasRaycastFilter
{
  // El icono se dibuja muy chico en los canvas de las unidades. Ampliamos solo
  // su zona de hover; el filtro de raycast de abajo resuelve los solapamientos.
  private static readonly Vector4 PaddingRaycast = new Vector4(24f, 24f, 24f, 24f);

  public int indexEstadoRepresentado;
  private Image Retrato;
  private static readonly Dictionary<string, Sprite> CacheSpritesFallback = new Dictionary<string, Sprite>();

  public GameObject goTooltip;
  public TextMeshProUGUI textTooltip;

  public TextMeshProUGUI textStacks;
  private string textoTooltipActual = string.Empty;
  private int valorTextoStacksActual;
  private int? acumulacionesBuff;
  private bool compactoEnBarra;
  private bool textoStacksConfigurado;
  private Buff buffDuracionAsociado;
  private bool usarDuracionBuffAsociado;
  private readonly List<TextMeshProUGUI> textosStacksCache = new List<TextMeshProUGUI>();
  private readonly List<float> tamanosBaseStacks = new List<float>();
  // En la vista compacta los numeros de acumulaciones van un poco mas chicos.
  private const float EscalaNumeroStacksCompacto = 0.8f;
  private readonly List<TextMeshProUGUI> textosStacksEncontrados = new List<TextMeshProUGUI>();
  private bool textosStacksCacheados;
  private int ultimoValorTextoStacksAplicado = int.MinValue;
  private UnidadCanvas unidadCanvasBarraVida;
  private bool tooltipDeFicha;
  private Image focoFicha;
  private TooltipEstadoBatalla tooltipCompacto;
  private System.Func<string> obtenerTooltipDinamico;

  internal void ConfigurarParaFicha(Image foco, bool hoverIcono)
  {
    tooltipDeFicha = true;
    focoFicha = foco;
    if (focoFicha != null)
      focoFicha.enabled = false;
    if (goTooltip != null)
      goTooltip.SetActive(false);
    CachearTextosStacks();
    foreach (TextMeshProUGUI contador in textosStacksCache)
      contador.enabled = false;
    if (Retrato != null)
    {
      Retrato.preserveAspect = true;
      Retrato.raycastTarget = hoverIcono;
      Retrato.raycastPadding = Vector4.zero;
    }
  }

  internal void UsarContadorCompacto(bool compacto)
  {
    if (compactoEnBarra == compacto) { return; }
    compactoEnBarra = compacto;
    if (textoStacksConfigurado)
      AplicarTextoStacks(valorTextoStacksActual);
  }

  internal static TextMeshProUGUI CrearContador(Transform padre, Vector2 ancla, Vector2 tamano, float fuente)
  {
    var objeto = new GameObject("Contador de estados", typeof(RectTransform), typeof(Image));
    objeto.layer = padre.gameObject.layer;
    var rect = (RectTransform)objeto.transform;
    rect.SetParent(padre, false);
    rect.anchorMin = rect.anchorMax = ancla;
    rect.sizeDelta = tamano;
    rect.anchoredPosition = Vector2.zero;

    Image fondo = objeto.GetComponent<Image>();
    ArteInfoBatalla.Marco(fondo, "tooltip", 9, new Color32(21, 19, 18, 245));
    fondo.raycastTarget = false;

    var texto = new GameObject("Número", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
    texto.gameObject.layer = objeto.layer;
    texto.transform.SetParent(rect, false);
    texto.rectTransform.anchorMin = Vector2.zero;
    texto.rectTransform.anchorMax = Vector2.one;
    texto.rectTransform.offsetMin = new Vector2(1f, 0f);
    texto.rectTransform.offsetMax = new Vector2(-1f, 0f);
    var fuenteCardo = TipografiaInterfaz.Datos;
    if (fuenteCardo != null)
      texto.font = fuenteCardo;
    texto.fontStyle = FontStyles.Bold;
    texto.fontSize = fuente;
    texto.enableAutoSizing = true;
    texto.fontSizeMin = fuente * 0.45f;
    texto.fontSizeMax = fuente;
    texto.textWrappingMode = TextWrappingModes.NoWrap;
    texto.alignment = TextAlignmentOptions.Center;
    texto.color = ArteInfoBatalla.Marfil;
    texto.raycastTarget = false;
    return texto;
  }

  internal void ConfigurarTooltipDinamico(System.Func<string> obtenerTexto)
  {
    obtenerTooltipDinamico = obtenerTexto;
  }

  internal void RefrescarTooltipVisible()
  {
    if (tooltipCompacto != null && tooltipCompacto.MuestraA(this))
      MostrarTooltip();
  }

  void Awake()
  {
    Retrato = gameObject.GetComponent<Image>();
    if (Retrato != null)
    {
      Retrato.raycastPadding = -PaddingRaycast;
    }

    CachearTextosStacks();
  }

  void OnEnable()
  {
    HoverIconosEstadoBarra.Registrar(this);
    ultimoValorTextoStacksAplicado = int.MinValue;
    if (textoStacksConfigurado && !tooltipDeFicha)
    {
      AplicarTextoStacks(valorTextoStacksActual);
    }
  }

  void OnDisable()
  {
    HoverIconosEstadoBarra.Quitar(this);
    hoverManual = false;
    if (iconoBarraVidaBajoPuntero == this) { iconoBarraVidaBajoPuntero = null; }
    NotificarPunteroSobreEstado(false);
    OcultarTooltipCompacto();
  }

  private void NotificarPunteroSobreEstado(bool encima)
  {
    if (!debarravida) { return; }

    if (unidadCanvasBarraVida == null)
    {
      unidadCanvasBarraVida = GetComponentInParent<UnidadCanvas>(true);
    }
    unidadCanvasBarraVida?.EstablecerPunteroSobreEstado(this, encima);
  }

  void Update()
  {
    ActualizarTextoDesdeBuffAsociado();
  }

  // Los iconos de la barra de vida viven en canvas world-space (uno por unidad) y el raycast del
  // EventSystem los tapa o los pierde. Su hover no depende de eventos: lo resuelve
  // HoverIconosEstadoBarra una vez por cuadro, despues de todo lo demas, con la geometria del icono
  // en pantalla. Gana un solo icono en toda la batalla (el de centro mas cercano al puntero).
  // Mientras el puntero siga sobre el icono, su tooltip tiene prioridad: el resto de los tooltips
  // de batalla no lo ocultan (ver TooltipBatalla) y se reafirma cada cuadro.
  private const float MargenHoverPixeles = 6f;
  private const float MargenHoverRelativo = 0.3f;
  private static readonly Vector3[] esquinasHover = new Vector3[4];
  private static UIEstadoCuadro iconoBarraVidaBajoPuntero;
  internal static bool HayIconoBarraVidaBajoPuntero => iconoBarraVidaBajoPuntero != null;

  private bool hoverManual;
  private Canvas canvasHover;

  private bool HoverPorGeometria => debarravida && !tooltipDeFicha;
  internal bool ParticipaEnHoverBarra => HoverPorGeometria && isActiveAndEnabled;
  internal Camera CamaraHoverPropia => CamaraHover(ObtenerCanvasHover());

  internal void EntrarHoverBarra()
  {
    iconoBarraVidaBajoPuntero = this;
    hoverManual = true;
    TooltipBatalla.InstanceCostoMovimiento?.HideTooltipSinAnim();
    MostrarTooltip();
  }

  // Otros sistemas (hover de casillas/unidades, refresco de iconos) ocultan tooltips de batalla
  // en cualquier momento; si el puntero sigue sobre el icono, se vuelve a mostrar.
  internal void MantenerHoverBarra()
  {
    iconoBarraVidaBajoPuntero = this;
    hoverManual = true;
    if (tooltipCompacto != null && tooltipCompacto.MuestraA(this)) { return; }
    if (tooltipCompacto == null && (TooltipBatalla.Instance == null || string.IsNullOrEmpty(ObtenerTextoTooltip()))) { return; }

    MostrarTooltip();
  }

  internal void SalirHoverBarra()
  {
    if (iconoBarraVidaBajoPuntero == this) { iconoBarraVidaBajoPuntero = null; }
    if (!hoverManual) { return; }

    hoverManual = false;
    OcultarTooltip();
  }

  private Canvas ObtenerCanvasHover()
  {
    if (canvasHover == null)
    {
      canvasHover = GetComponentInParent<Canvas>();
      if (canvasHover != null) { canvasHover = canvasHover.rootCanvas; }
    }

    return canvasHover;
  }

  internal static Camera CamaraHover(Canvas canvas)
  {
    if (canvas == null) { return Camera.main; }

    Canvas raiz = canvas.rootCanvas;
    if (raiz.renderMode == RenderMode.ScreenSpaceOverlay) { return null; }

    return raiz.worldCamera != null ? raiz.worldCamera : Camera.main;
  }

  // Zona de hover del icono en pixeles de pantalla: su rectangulo proyectado mas un margen
  // minimo en pixeles, para que un icono chico siga siendo facil de apuntar.
  internal bool RectHoverPantalla(Camera camara, out Rect zona, out Vector2 centro)
  {
    zona = default;
    centro = default;
    RectTransform rectTransform = transform as RectTransform;
    if (rectTransform == null) { return false; }

    Canvas canvas = ObtenerCanvasHover();
    if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && camara == null) { return false; }

    rectTransform.GetWorldCorners(esquinasHover);
    Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
    Vector2 max = new Vector2(float.MinValue, float.MinValue);
    for (int i = 0; i < 4; i++)
    {
      Vector2 punto = RectTransformUtility.WorldToScreenPoint(camara, esquinasHover[i]);
      min = Vector2.Min(min, punto);
      max = Vector2.Max(max, punto);
    }

    Vector2 tamano = max - min;
    if (tamano.x <= 0f || tamano.y <= 0f) { return false; }

    float margen = Mathf.Max(MargenHoverPixeles, Mathf.Min(tamano.x, tamano.y) * MargenHoverRelativo);
    centro = (min + max) * 0.5f;
    zona = Rect.MinMaxRect(min.x - margen, min.y - margen, max.x + margen, max.y + margen);
    return true;
  }

  private void AsegurarRetrato()
  {
    if (Retrato == null)
    {
      Retrato = gameObject.GetComponent<Image>();
      if (Retrato != null)
      {
        Retrato.raycastPadding = -PaddingRaycast;
      }
    }
  }

  public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
  {
    Transform contenedor = transform.parent;
    if (contenedor == null)
    {
      return true;
    }

    UIEstadoCuadro masCercano = this;
    float distanciaMasCercana = DistanciaCuadradaAlCentro(screenPoint, eventCamera);

    for (int i = 0; i < contenedor.childCount; i++)
    {
      UIEstadoCuadro candidato = contenedor.GetChild(i).GetComponent<UIEstadoCuadro>();
      if (candidato == null || !candidato.isActiveAndEnabled || !candidato.EstaDentroDelAreaRaycast(screenPoint, eventCamera))
      {
        continue;
      }

      float distancia = candidato.DistanciaCuadradaAlCentro(screenPoint, eventCamera);
      if (distancia < distanciaMasCercana)
      {
        masCercano = candidato;
        distanciaMasCercana = distancia;
      }
    }

    return masCercano == this;
  }

  private float DistanciaCuadradaAlCentro(Vector2 screenPoint, Camera eventCamera)
  {
    Vector2 centro = RectTransformUtility.WorldToScreenPoint(eventCamera, transform.position);
    return (screenPoint - centro).sqrMagnitude;
  }

  private bool EstaDentroDelAreaRaycast(Vector2 screenPoint, Camera eventCamera)
  {
    RectTransform rectTransform = transform as RectTransform;
    if (rectTransform == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 puntoLocal))
    {
      return false;
    }

    Rect rect = rectTransform.rect;
    return puntoLocal.x >= rect.xMin - PaddingRaycast.x
      && puntoLocal.x <= rect.xMax + PaddingRaycast.z
      && puntoLocal.y >= rect.yMin - PaddingRaycast.y
      && puntoLocal.y <= rect.yMax + PaddingRaycast.w;
  }

  public Sprite imArdiendo;
  public Sprite imAturdido;
  public Sprite imAcido;
  public Sprite imCongelado;
  public Sprite ResRed;
  public Sprite ArmMod;
  public Sprite imSangrado;
  public Sprite imVeneno;
  public Sprite imApMod;
  public Sprite imBuff;
  public Sprite imDebuff;
  public Sprite imReaccion;
  public Sprite imMarca;
  public Sprite imRegvid;
  public Sprite imRegArm;
  public Sprite imEvasion;
  public Sprite imFlechas;
  public Sprite imBonusFuego;
  public Sprite imBonusArcano;
  public Sprite imBonusHielo;
  public Sprite imBonusRayo;
  public Sprite imBonusAcido;
  public Sprite imBonusNecro;
  public Sprite imBonusDivino;
  public Sprite imPurificadoraFervor;
  public Sprite imBarrera;
  public Sprite imResiduoTejido;
  public Sprite imEstaEscondido;
  public Sprite imCorrupto;
  public Sprite imVolador;
  public Sprite imCondena;
  public Sprite imEscudado;
  public Sprite imMovimientoAbaratado;
  public Sprite imProvocado;
  public Sprite imTierEnergia; //Canalizador
  public void RepresentarEstado(int index, int stacks, bool desdeBarraVida = false, int turnosCondenaAcumulados = 0)
  {
    AsegurarRetrato();
    debarravida = desdeBarraVida;
    usarDuracionBuffAsociado = false;
    buffDuracionAsociado = null;
    acumulacionesBuff = null;
    ActualizarTextoStacks(desdeBarraVida ? stacks : 0);



    //1 - Ardiendo
    //2 - Aturdido
    //3 - Acido
    //4 - Congelado
    //5 - Resistencias Reducidas
    //6 - Armadura Modificador
    //7 - AP Modificador
    //8 - Sangrado
    //9 - Veneno
    //10 - Regenera Vida
    //11 - Regenera Armadura
    //12 - Evasion
    //13 - Explorador Flechas
    //---Daño elemental
    //20 - Purificadora Fervor
    //21 - Bonus daño divino
    //22 - Barrera
    //23 - Residuo de Tejido
    //24 - Escondido Tier I
    //25 - Escondido Tier II
    //26 - Canalizador: Tier Energia
    //27 - Corrupto
    //28 - Volando
    //29 - Condena
    //31 - Movimiento Abaratado
    //32 - Provocado
    indexEstadoRepresentado = index;
    if (Retrato == null) { return; }
    switch (index)
    {
      case 1: Retrato.sprite = ResolverSprite(imArdiendo, "Imagenes/Estado_ardiendo"); AsignarTextoTooltip(TRADU.i.Traducir("Ardiendo: causa daño cada turno según sus acumulaciones y pierde 1 acumulación al final del turno.")); break;
      case 2: Retrato.sprite = ResolverSprite(imAturdido, "Imagenes/Estado_aturdido"); AsignarTextoTooltip(TRADU.i.Traducir("Aturdido: no puede actuar.")); break;
      case 3: Retrato.sprite = ResolverSprite(imAcido, "Imagenes/Estado_acido"); AsignarTextoTooltip(TRADU.i.Traducir("Ácido: cada acumulación reduce en 1 la armadura.")); break;
      case 4: Retrato.sprite = ResolverSprite(imCongelado, "Imagenes/Estado_congelado"); AsignarTextoTooltip(TRADU.i.Traducir("Congelado: reduce PA disponibles y aumenta armadura.")); break;
      case 5: Retrato.sprite = ResolverSprite(ResRed, "Imagenes/Estado_resreducidas"); AsignarTextoTooltip(BitacoraTextos.T("Resistencias Reducidas: -5% a todas las resistencias elementales por acumulación.", "Reduced Resistances: -5% to all elemental resistances per stack.", "Resistências Reduzidas: -5% em todas as resistências elementais por acúmulo.", "抗性降低：每层使所有元素抗性 -5%。")); break;
      case 6: Retrato.sprite = ResolverSprite(ArmMod, "Imagenes/Estado_armadurareducida"); AsignarTextoTooltip(TRADU.i.Traducir("Armadura Rota: reduce la armadura en 1 por acumulación.")); break;
      // case 7: Retrato.sprite = imApMod;  break;
      case 8: Retrato.sprite = ResolverSprite(imSangrado, "Imagenes/Estado_sangrando"); AsignarTextoTooltip(TRADU.i.Traducir("Sangrado: cada acumulación resta 2 HP máxima por turno y previene 2 de curación.")); break;
      case 9: Retrato.sprite = ResolverSprite(imVeneno, "Imagenes/Estado_veneno"); AsignarTextoTooltip(TRADU.i.Traducir("Veneno: provoca daño por turno, se debe hacer una tirada de salvación de Fortaleza cada turno para curarse, si falla se incrementa en 1.")); break;
      case 10: Retrato.sprite = ResolverSprite(imRegvid, "Imagenes/Estado_regeneravida"); AsignarTextoTooltip(TRADU.i.Traducir("Regeneración: recupera vida cada turno.")); break;
      case 11: Retrato.sprite = ResolverSprite(imRegArm, "Imagenes/Estado_regeneraAramdura"); AsignarTextoTooltip(TRADU.i.Traducir("Regeneración Armadura: recupera Armadura perdida cada turno.")); break;
      case 12: Retrato.sprite = ResolverSprite(imEvasion, "Imagenes/Estado_EVASION"); AsignarTextoTooltip(TRADU.i.Traducir("Evasión: cada stack aumenta 1 la Defensa, se elimina al recibir daño.")); break;
      case 13: Retrato.sprite = ResolverSprite(imFlechas, "Imagenes/Estado_flechas"); AsignarTextoTooltip(TRADU.i.Traducir("Flechas: Cantidad de flechas disponibles.")); break;
      case 14: Retrato.sprite = ResolverSprite(imBonusAcido, "Imagenes/est_acido"); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Acido.")); break;
      case 15: Retrato.sprite = ResolverSprite(imBonusArcano, null); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Arcano.")); break;
      case 16: Retrato.sprite = ResolverSprite(imBonusFuego, "Imagenes/est_fuego"); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Fuego.")); break;
      case 17: Retrato.sprite = ResolverSprite(imBonusHielo, null); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Hielo.")); break;
      case 18: Retrato.sprite = ResolverSprite(imBonusNecro, null); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Necro.")); break;
      case 19: Retrato.sprite = ResolverSprite(imBonusRayo, "Imagenes/est_rayo"); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Rayo.")); break;
      case 20: Retrato.sprite = ResolverSprite(imPurificadoraFervor, "Imagenes/Estado_Fervor"); AsignarTextoTooltip(TRADU.i.Traducir("Fervor: Cantidad de Fervor que tiene la purificadora.")); break;
      case 21: Retrato.sprite = ResolverSprite(imBonusDivino, null); AsignarTextoTooltip(TRADU.i.Traducir("Bonus daño elemental Divino.")); break;
      case 22: Retrato.sprite = ResolverSprite(imBarrera, "Imagenes/Estado_Barrera"); AsignarTextoTooltip(TRADU.i.Traducir("Barrera: previene X cantidad de daño.")); break;
      case 23: Retrato.sprite = ResolverSprite(imResiduoTejido, "Imagenes/Estado_residuocurativo"); AsignarTextoTooltip(TRADU.i.Traducir("Residuo de Tejido: se obtiene al recibir curación de origen mágico. Previene X puntos de curación.")); break;
      case 24: Retrato.sprite = ResolverSprite(imEstaEscondido, "Imagenes/Estado_oculto"); AsignarTextoTooltip(TRADU.i.Traducir("Escondido I: Esta unidad está escondida y los enemigos no pueden atacarla. El efecto se remueve al atacar o recibir daño.")); break;
      case 25: Retrato.sprite = ResolverSprite(imEstaEscondido, "Imagenes/Estado_oculto"); AsignarTextoTooltip(TRADU.i.Traducir("Escondido II: Esta unidad está escondida y los enemigos no pueden atacarla. El efecto no se remueve al recibir daño.")); break;
      case 26: Retrato.sprite = ResolverSprite(imTierEnergia, "Imagenes/Estado_acumularenergia"); AsignarTextoTooltip(TRADU.i.Traducir("Energía: Nivel de Energía Acumulada por el Canalizador.")); break;
      case 27: Retrato.sprite = ResolverSprite(imCorrupto, "Imagenes/Estado_Corrupto"); AsignarTextoTooltip(TRADU.i.Traducir("Corrupto: Recibe daño adicional de enemigos Corrompidos que además se curan al dañarlo. Si lo deja fuera de combate un enemigo corrompido, muere.")); break;
      case 28: Retrato.sprite = ResolverSprite(imVolador, "Imagenes/estado_volando"); AsignarTextoTooltip(TRADU.i.Traducir("Volador: Esta unidad no puede ser alcanzada por ataques melee, puede perder el vuelo al ser dañado o fallar un ataque.")); break;
      case 29: Retrato.sprite = ResolverSprite(imCondena, "Imagenes/Estado_condena"); AsignarTextoTooltip(GenerarTextoTooltipCondena(stacks, turnosCondenaAcumulados)); break;
      case 30: Retrato.sprite = ResolverSprite(imEscudado, "Imagenes/Estado_escudado"); AsignarTextoTooltip(TRADU.i.Traducir("Escudado: 10% chances por stack de evitar un ataque físico. Al evitar uno, pierde un stack.")); break;
      case 31: Retrato.sprite = ResolverSprite(imMovimientoAbaratado, "Imagenes/Estado_movimientoabaratado"); AsignarTextoTooltip(TRADU.i.Traducir("Impulso: el próximo movimiento a casilla o intercambio cuesta 1 PA menos y consume 1 stack.")); break;
      case Estados.IconoSilenciado: Retrato.sprite = IconoSilencio(); AsignarTextoTooltip(Estados.MotivoSilenciado()); break;
      case 32: Retrato.sprite = ResolverSprite(imProvocado, "Imagenes/Estado_Provocado"); AsignarTextoTooltip(TRADU.i.Traducir("Provocado: solo puede usar acciones hostiles contra quien aplicó este estado.")); break;

    }
  }

  private static Sprite iconoSilencio;

  private static Sprite IconoSilencio()
  {
    if (iconoSilencio != null) return iconoSilencio;
    const int lado = 32;
    var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { name = "Estado_silenciado", filterMode = FilterMode.Bilinear };
    var pixeles = new Color32[lado * lado];
    for (int y = 0; y < lado; y++)
    for (int x = 0; x < lado; x++)
    {
      float dx = x - 15.5f, dy = y - 15.5f;
      bool placa = Mathf.Abs(dx) + Mathf.Abs(dy) < 16.5f;
      if (!placa) continue;
      bool marco = Mathf.Abs(dx) + Mathf.Abs(dy) > 14f;
      bool boca = Mathf.Abs(dx) < 8 && Mathf.Abs(dy) < 2.1f;
      bool sello = Mathf.Abs(dy - dx) < 1.7f && Mathf.Abs(dx) < 8;
      pixeles[y * lado + x] = sello ? new Color32(219, 149, 102, 255) :
        boca ? new Color32(205, 196, 178, 255) :
        marco ? new Color32(114, 90, 126, 255) : new Color32(43, 32, 53, 246);
    }
    textura.SetPixels32(pixeles);
    textura.Apply(false, true);
    iconoSilencio = Sprite.Create(textura, new Rect(0, 0, lado, lado), new Vector2(.5f, .5f));
    iconoSilencio.name = "Estado_silenciado";
    return iconoSilencio;
  }

  private Sprite ResolverSprite(Sprite spriteSerializado, string rutaResources)
  {
    if (spriteSerializado != null)
    {
      return spriteSerializado;
    }

    if (string.IsNullOrEmpty(rutaResources))
    {
      return null;
    }

    if (!CacheSpritesFallback.TryGetValue(rutaResources, out Sprite spriteFallback) || spriteFallback == null)
    {
      spriteFallback = Resources.Load<Sprite>(rutaResources);
      CacheSpritesFallback[rutaResources] = spriteFallback;
    }

    return spriteFallback;
  }

  public TooltipBatalla scTooltipBatalla;
  void OnStart()
  {
    BuscartooltipBatallaTag();
  }

  void BuscartooltipBatallaTag()
  {
    if (TooltipBatalla.Instance != null)
    {
      scTooltipBatalla = TooltipBatalla.Instance;
      return;
    }

    GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
    foreach (var go in all)
    {
      if (go.CompareTag("TooltipBatalla"))
      {
        TooltipBatalla tooltipBatalla = go.GetComponent<TooltipBatalla>();
        if (tooltipBatalla != null && !tooltipBatalla.usoSoloCostoMov)
        {
          scTooltipBatalla = tooltipBatalla;
          break;
        }
      }
    }
  }
  public void RepresentarBuff(Buff buff, bool desdeBarraVida = false, int stackCount = 1, Buff buffDuracion = null)
  {
    AsegurarRetrato();
    debarravida = desdeBarraVida;
    acumulacionesBuff = stackCount;
    buffDuracionAsociado = !ReferenceEquals(buffDuracion, null) ? buffDuracion : buff;
    usarDuracionBuffAsociado = desdeBarraVida && !ReferenceEquals(buffDuracionAsociado, null);

    AsignarTextoTooltip(GenerarDescripcionBuff(buff)); //Efectos del buff
    if (Retrato != null)
    {
      string ruta = ReferenceEquals(buff, null) ? null : buff.buffNombre switch
      {
        KaleTavRituales.BuffFuerzaNombre => "Imagenes/Estado_fuerza_kaletav",
        KaleTavRituales.BuffMaldicionNombre => "Imagenes/Estado_maldicion_kaletav",
        SuerteCombate.Buena => "Imagenes/Estado_buenasuerte",
        SuerteCombate.Mala => "Imagenes/Estado_malasuerte",
        "Esfuerzo" => "Imagenes/Estado_esfuerzo",
        _ => null
      };
      Sprite icono = ruta != null ? ResolverSprite(null, ruta) : null;
      Retrato.sprite = icono != null ? icono : !ReferenceEquals(buff, null) && buff.boolfDebufftBuff
        ? ResolverSprite(imBuff, "Imagenes/Estado_buff")
        : ResolverSprite(imDebuff, "Imagenes/Estado_debuff");
    }

    if (usarDuracionBuffAsociado)
    {
      ActualizarTextoDesdeBuffAsociado();
    }
    else
    {
      ActualizarTextoStacks(0);
    }
  }

  public void RepresentarReaccion(Reaccion buff, bool desdeBarraVida = false)
  {
    debarravida = desdeBarraVida;
    usarDuracionBuffAsociado = false;
    buffDuracionAsociado = null;
    ActualizarTextoStacks(0);

    AsignarTextoTooltip(buff != null ? buff.descripcion : string.Empty); //Efectos del buff
    Sprite spriteReaccion = ResolverSprite(imReaccion, "Imagenes/Estado_reaccion");
    if (Retrato != null && spriteReaccion != null)
    {
      Retrato.sprite = spriteReaccion;
    }
  }

  public void RepresentarMarca(Marca buff, bool desdeBarraVida = false)
  {
    debarravida = desdeBarraVida;
    usarDuracionBuffAsociado = false;
    buffDuracionAsociado = null;
    ActualizarTextoStacks(desdeBarraVida && buff != null ? buff.duracion : 0);

    AsignarTextoTooltip(buff != null ? buff.descripcion : string.Empty); //Efectos del buff

     Sprite spriteMarca = ResolverSprite(imMarca, "Imagenes/Estado_Marcado");
     if (Retrato != null && spriteMarca != null)
    {
      Retrato.sprite = spriteMarca;
    }
  }

  private string GenerarDescripcionBuff(Buff buff)
  {
    if (ReferenceEquals(buff, null))
    {
      return string.Empty;
    }

    string descripcionAlientoNegro = GenerarDescripcionAlientoNegro(buff);
    if (!string.IsNullOrEmpty(descripcionAlientoNegro))
    {
      return descripcionAlientoNegro;
    }

    bool fuerzaKaleTav = buff.buffNombre == KaleTavRituales.BuffFuerzaNombre;
    string nombre = buff.buffNombre switch
    {
      KaleTavRituales.BuffFuerzaNombre => BitacoraTextos.T("Fuerza Kale'Tav", "Kale'Tav Strength", "Força Kale'Tav", "凯尔塔夫之力"),
      KaleTavRituales.BuffMaldicionNombre => BitacoraTextos.T("Maldición Kale'Tav", "Kale'Tav Curse", "Maldição Kale'Tav", "凯尔塔夫诅咒"),
      _ => TraducirSeguro(buff.buffNombre)
    };
    string descripcion = nombre + "\n";
    string descripcionBuff = TraducirSeguro(buff.buffDescr);
    if (!string.IsNullOrWhiteSpace(descripcionBuff)) descripcion += descripcionBuff + "\n";

    if (fuerzaKaleTav && buff.percHPMax != 0)
    {
      string etiqueta = BitacoraTextos.T("HP Máximo", "Max HP", "PV Máximos", "最大生命值");
      descripcion += etiqueta + ": <color=#83d589>" + buff.percHPMax.ToString("+0.##;-0.##") + "%</color>\n";
    }
    else if (buff.percHPMax != 0) descripcion += TRADU.i.Traducir("HP Máximo: ") + "<color=" + (buff.percHPMax > 0 ? "green" : "red") + ">" + buff.percHPMax + "%" + "</color>\n";

    if (fuerzaKaleTav && buff.cantResDiv != 0)
    {
      string etiqueta = BitacoraTextos.T("Resistencia Divina", "Divine Resistance", "Resistência Divina", "神圣抗性");
      descripcion += etiqueta + ": <color=#f47c72>" + Unidad.TextoBonusResistenciaElemental(buff.cantResDiv) + "</color>\n";
    }
    if (buff.cantHPMax != 0) descripcion += TRADU.i.Traducir("HP Máximo: ") + "<color=" + (buff.cantHPMax > 0 ? "green" : "red") + ">" + buff.cantHPMax + "</color>\n";

    if (buff.percIniciativa != 0) descripcion += TRADU.i.Traducir("Iniciativa: ") + "<color=" + (buff.percIniciativa > 0 ? "green" : "red") + ">" + buff.percIniciativa + "%" + "</color>\n";
    if (buff.cantIniciativa != 0) descripcion += TRADU.i.Traducir("Iniciativa: ") + "<color=" + (buff.cantIniciativa > 0 ? "green" : "red") + ">" + buff.cantIniciativa + "</color>\n";

    if (buff.percAPMax != 0) descripcion += TRADU.i.Traducir("PA Máximo: ") + "<color=" + (buff.percAPMax > 0 ? "green" : "red") + ">" + buff.percAPMax + "%" + "</color>\n";
    if (buff.cantAPMax != 0) descripcion += TRADU.i.Traducir("PA Máximo: ") + "<color=" + (buff.cantAPMax > 0 ? "green" : "red") + ">" + buff.cantAPMax + "</color>\n";

    if (buff.percPMMax != 0) descripcion += TRADU.i.Traducir("PM Máximo: ") + "<color=" + (buff.percPMMax > 0 ? "green" : "red") + ">" + buff.percPMMax + "%" + "</color>\n";
    if (buff.cantPMMax != 0) descripcion += TRADU.i.Traducir("PM Máximo: ") + "<color=" + (buff.cantPMMax > 0 ? "green" : "red") + ">" + buff.cantPMMax + "</color>\n";

    if (buff.percAtFue != 0) descripcion += TRADU.i.Traducir("Fuerza: ") + "<color=" + (buff.percAtFue > 0 ? "green" : "red") + ">" + buff.percAtFue + "%" + "</color>\n";
    if (buff.cantAtFue != 0) descripcion += TRADU.i.Traducir("Fuerza: ") + "<color=" + (buff.cantAtFue > 0 ? "green" : "red") + ">" + buff.cantAtFue + "</color>\n";

    if (buff.percAtAgi != 0) descripcion += TRADU.i.Traducir("Agilidad: ") + "<color=" + (buff.percAtAgi > 0 ? "green" : "red") + ">" + buff.percAtAgi + "%" + "</color>\n";
    if (buff.cantAtAgi != 0) descripcion += TRADU.i.Traducir("Agilidad: ") + "<color=" + (buff.cantAtAgi > 0 ? "green" : "red") + ">" + buff.cantAtAgi + "</color>\n";

    if (buff.percAtFPod != 0) descripcion += TRADU.i.Traducir("Poder: ") + "<color=" + (buff.percAtFPod > 0 ? "green" : "red") + ">" + buff.percAtFPod + "%" + "</color>\n";
    if (buff.cantAtPod != 0) descripcion += TRADU.i.Traducir("Poder: ") + "<color=" + (buff.cantAtPod > 0 ? "green" : "red") + ">" + buff.cantAtPod + "</color>\n";

    if (buff.percArmadura != 0) descripcion += TRADU.i.Traducir("Armadura: ") + "<color=" + (buff.percArmadura > 0 ? "green" : "red") + ">" + buff.percArmadura + "%" + "</color>\n";
    if (buff.cantArmadura != 0) descripcion += TRADU.i.Traducir("Armadura: ") + "<color=" + (buff.cantArmadura > 0 ? "green" : "red") + ">" + buff.cantArmadura + "</color>\n";

    if (buff.percResFue != 0) descripcion += TRADU.i.Traducir("Resistencia Fuego: ") + "<color=" + (buff.percResFue > 0 ? "green" : "red") + ">" + buff.percResFue + "%" + "</color>\n";
    if (buff.cantResFue != 0) descripcion += TRADU.i.Traducir("Resistencia Fuego: ") + "<color=" + (buff.cantResFue > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResFue) + "</color>\n";

    if (buff.percResHie != 0) descripcion += TRADU.i.Traducir("Resistencia Hielo: ") + "<color=" + (buff.percResHie > 0 ? "green" : "red") + ">" + buff.percResHie + "%" + "</color>\n";
    if (buff.cantResHie != 0) descripcion += TRADU.i.Traducir("Resistencia Hielo: ") + "<color=" + (buff.cantResHie > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResHie) + "</color>\n";

    if (buff.percResRay != 0) descripcion += TRADU.i.Traducir("Resistencia Rayo: ") + "<color=" + (buff.percResRay > 0 ? "green" : "red") + ">" + buff.percResRay + "%" + "</color>\n";
    if (buff.cantResRay != 0) descripcion += TRADU.i.Traducir("Resistencia Rayo: ") + "<color=" + (buff.cantResRay > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResRay) + "</color>\n";

    if (buff.percResAci != 0) descripcion += TRADU.i.Traducir("Resistencia Ácido: ") + "<color=" + (buff.percResAci > 0 ? "green" : "red") + ">" + buff.percResAci + "%" + "</color>\n";
    if (buff.cantResAci != 0) descripcion += TRADU.i.Traducir("Resistencia Ácido: ") + "<color=" + (buff.cantResAci > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResAci) + "</color>\n";

    if (buff.percResArc != 0) descripcion += TRADU.i.Traducir("Resistencia Arcano: ") + "<color=" + (buff.percResArc > 0 ? "green" : "red") + ">" + buff.percResArc + "%" + "</color>\n";
    if (buff.cantResArc != 0) descripcion += TRADU.i.Traducir("Resistencia Arcano: ") + "<color=" + (buff.cantResArc > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResArc) + "</color>\n";

    if (buff.percResNec != 0) descripcion += TRADU.i.Traducir("Resistencia Necrótica: ") + "<color=" + (buff.percResNec > 0 ? "green" : "red") + ">" + buff.percResNec + "%" + "</color>\n";
    if (buff.cantResNec != 0) descripcion += TRADU.i.Traducir("Resistencia Necrótica: ") + "<color=" + (buff.cantResNec > 0 ? "green" : "red") + ">" + Unidad.TextoBonusResistenciaElemental(buff.cantResNec) + "</color>\n";

    if (buff.percDefensa != 0) descripcion += TRADU.i.Traducir("Defensa: ") + "<color=" + (buff.percDefensa > 0 ? "green" : "red") + ">" + buff.percDefensa + "%" + "</color>\n";
    if (buff.cantDefensa != 0) descripcion += TRADU.i.Traducir("Defensa: ") + "<color=" + (buff.cantDefensa > 0 ? "green" : "red") + ">" + buff.cantDefensa + "</color>\n";

    if (buff.percAtaque != 0) descripcion += TRADU.i.Traducir("Ataque: ") + "<color=" + (buff.percAtaque > 0 ? "green" : "red") + ">" + buff.percAtaque + "%" + "</color>\n";
    if (buff.cantAtaque != 0) descripcion += TRADU.i.Traducir("Ataque: ") + "<color=" + (buff.cantAtaque > 0 ? "green" : "red") + ">" + buff.cantAtaque + "</color>\n";

    if (buff.cantDanioPorcentaje != 0) descripcion += TRADU.i.Traducir("Daño: ") + "<color=" + (buff.cantDanioPorcentaje > 0 ? "green" : "red") + ">" + buff.cantDanioPorcentaje + "%" + "</color>\n";

    // 1 dado de critico = 5% de probabilidad: el critico siempre se muestra en %.
    if (buff.cantCritDado != 0) descripcion += TRADU.i.Traducir("Crítico Dado: ") + "<color=" + (buff.cantCritDado > 0 ? "green" : "red") + ">" + PorcentajeConSigno(buff.cantCritDado * 5) + "</color>\n";
    if (buff.cantCritDadoRecibido != 0) descripcion += BitacoraTextos.T("Probabilidad de crítico recibido: ", "Incoming crit chance: ", "Chance de crítico recebido: ", "受到暴击几率：") + "<color=" + (buff.cantCritDadoRecibido > 0 ? "green" : "red") + ">" + (buff.cantCritDadoRecibido * 5) + "%</color>\n";
    if (buff.cantPenetracionArmadura != 0) descripcion += BitacoraTextos.T("Penetración de armadura: ", "Armor Penetration: ", "Penetração de armadura: ", "护甲穿透：") + "<color=" + (buff.cantPenetracionArmadura > 0 ? "green" : "red") + ">" + buff.cantPenetracionArmadura + "</color>\n";
    if (buff.cantReduccionDanioRecibidoPorcentaje != 0) descripcion += BitacoraTextos.T("Reducción de daño recibido: ", "Damage reduction: ", "Redução de dano recebido: ", "受到伤害减免：") + "<color=" + (buff.cantReduccionDanioRecibidoPorcentaje > 0 ? "green" : "red") + ">" + buff.cantReduccionDanioRecibidoPorcentaje + "%" + "</color>\n";
    if (buff.cantReduccionDanioCriticoRecibidoPorcentaje != 0) descripcion += BitacoraTextos.T("Reducción de daño crítico recibido: ", "Critical damage reduction: ", "Redução de dano crítico recebido: ", "受到暴击伤害减免：") + "<color=" + (buff.cantReduccionDanioCriticoRecibidoPorcentaje > 0 ? "green" : "red") + ">" + buff.cantReduccionDanioCriticoRecibidoPorcentaje + "%" + "</color>\n";
    if (buff.cantAumentoDanioCriticoRecibidoPorcentaje != 0) descripcion += BitacoraTextos.T("Daño crítico recibido: ", "Incoming critical damage: ", "Dano crítico recebido: ", "受到暴击伤害：") + "<color=" + (buff.cantAumentoDanioCriticoRecibidoPorcentaje > 0 ? "green" : "red") + ">" + buff.cantAumentoDanioCriticoRecibidoPorcentaje + "%" + "</color>\n";
    if (buff.cantResistenciaEstadosPorcentaje != 0) descripcion += BitacoraTextos.T("Resistencia a estados: ", "Status resistance: ", "Resistência a estados: ", "状态抗性：") + "<color=" + (buff.cantResistenciaEstadosPorcentaje > 0 ? "green" : "red") + ">" + buff.cantResistenciaEstadosPorcentaje + "%" + "</color>\n";
    if (buff.cantResistenciaMagicaPorcentaje != 0) descripcion += BitacoraTextos.T("Resistencia mágica: ", "Magic resistance: ", "Resistência mágica: ", "魔法抗性：") + "<color=" + (buff.cantResistenciaMagicaPorcentaje > 0 ? "green" : "red") + ">" + buff.cantResistenciaMagicaPorcentaje + "%" + "</color>\n";
    if (buff.cantEspinasDanioPlano != 0) descripcion += BitacoraTextos.T("Espinas, daño fijo: ", "Flat thorns damage: ", "Espinhos, dano fixo: ", "荆棘固定伤害：") + "<color=" + (buff.cantEspinasDanioPlano > 0 ? "green" : "red") + ">" + buff.cantEspinasDanioPlano + "</color>\n";
    if (buff.cantEspinasDanioPorcentaje != 0) descripcion += BitacoraTextos.T("Espinas, daño %: ", "Thorns damage %: ", "Espinhos, dano %: ", "荆棘伤害%：") + "<color=" + (buff.cantEspinasDanioPorcentaje > 0 ? "green" : "red") + ">" + buff.cantEspinasDanioPorcentaje + "%" + "</color>\n";

    if (buff.percCritDaño != 0) descripcion += TRADU.i.Traducir("Daño Crítico: ") + "<color=" + (buff.percCritDaño > 0 ? "green" : "red") + ">" + PorcentajeConSigno(buff.percCritDaño) + "</color>\n";
    if (buff.cantCritDaño != 0) descripcion += TRADU.i.Traducir("Daño Crítico: ") + "<color=" + (buff.cantCritDaño > 0 ? "green" : "red") + ">" + PorcentajeConSigno(buff.cantCritDaño) + "</color>\n";

    if (buff.percTsReflejos != 0) descripcion += TRADU.i.Traducir("TS Reflejos: ") + "<color=" + (buff.percTsReflejos > 0 ? "green" : "red") + ">" + buff.percTsReflejos + "%" + "</color>\n";
    if (buff.cantTsReflejos != 0) descripcion += TRADU.i.Traducir("TS Reflejos: ") + "<color=" + (buff.cantTsReflejos > 0 ? "green" : "red") + ">" + buff.cantTsReflejos + "</color>\n";

    if (buff.percTsFortaleza != 0) descripcion += TRADU.i.Traducir("TS Fortaleza: ") + "<color=" + (buff.percTsFortaleza > 0 ? "green" : "red") + ">" + buff.percTsFortaleza + "%" + "</color>\n";
    if (buff.cantTsFortaleza != 0) descripcion += TRADU.i.Traducir("TS Fortaleza: ") + "<color=" + (buff.cantTsFortaleza > 0 ? "green" : "red") + ">" + buff.cantTsFortaleza + "</color>\n";

    if (buff.percTsMental != 0) descripcion += TRADU.i.Traducir("TS Mental: ") + "<color=" + (buff.percTsMental > 0 ? "green" : "red") + ">" + buff.percTsMental + "%" + "</color>\n";
    if (buff.cantTsMental != 0) descripcion += TRADU.i.Traducir("TS Mental: ") + "<color=" + (buff.cantTsMental > 0 ? "green" : "red") + ">" + buff.cantTsMental + "</color>\n";

    if (buff.cantDamBonusElementalAci != 0) descripcion += TRADU.i.Traducir("Bonus daño Ácido: ") + "<color=" + (buff.cantDamBonusElementalAci > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalAci + "</color>\n";
    if (buff.cantDamBonusElementalArc != 0) descripcion += TRADU.i.Traducir("Bonus daño arcano: ") + "<color=" + (buff.cantDamBonusElementalArc > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalArc + "</color>\n";
    if (buff.cantDamBonusElementalFue != 0) descripcion += TRADU.i.Traducir("Bonus daño fuego: ") + "<color=" + (buff.cantDamBonusElementalFue > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalFue + "</color>\n";
    if (buff.cantDamBonusElementalHie != 0) descripcion += TRADU.i.Traducir("Bonus daño hielo: ") + "<color=" + (buff.cantDamBonusElementalHie > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalHie + "</color>\n";
    if (buff.cantDamBonusElementalNec != 0) descripcion += TRADU.i.Traducir("Bonus daño necro: ") + "<color=" + (buff.cantDamBonusElementalNec > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalNec + "</color>\n";
    if (buff.cantDamBonusElementalRay != 0) descripcion += TRADU.i.Traducir("Bonus daño rayo: ") + "<color=" + (buff.cantDamBonusElementalRay > 0 ? "green" : "red") + ">" + buff.cantDamBonusElementalRay + "</color>\n";

    if (buff.DuracionBuffRondas > 0) descripcion += TRADU.i.Traducir("Duración: ") + buff.DuracionBuffRondas + (buff.DuracionBuffRondas == 1 ? BitacoraTextos.T(" turno", " turn", " turno", " 回合") : BitacoraTextos.T(" turnos", " turns", " turnos", " 回合")) + "\n";
    else if (buff.DuracionBuffRondas < 0) descripcion += TRADU.i.Traducir("Duración: Permanente\n");
    if (buff.seConsumeAlRecibirAtaque) descripcion += TRADU.i.Traducir("Se consume al recibir el próximo ataque.") + "\n";

    return descripcion;
  }

  private string GenerarDescripcionAlientoNegro(Buff buff)
  {
    bool esAlientoNegro = buff.buffNombre == "Aliento Negro: Débil"
      || buff.buffNombre == "Aliento Negro: Presente"
      || buff.buffNombre == "Aliento Negro: Fuerte"
      || buff.buffNombre == "Aliento Negro: Empoderante";
    if (!esAlientoNegro)
    {
      return string.Empty;
    }

    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    string efecto = idioma switch
    {
      TRADU.IdiomaIngles => buff.buffNombre switch
      {
        "Aliento Negro: Débil" => "-5% Damage · -1 Attack · -25% Necrotic Res. · -1% Saves",
        "Aliento Negro: Presente" => "+5% Max HP · +4 Necrotic Damage · +1 HP/turn · +1% Saves",
        "Aliento Negro: Fuerte" => "+10% Max HP · +6 Necrotic Damage · +1 Attack · +3 HP/turn · +2% Saves",
        _ => "+15% Max HP · +8 Necrotic Damage · +2 Attack · +5 HP/turn · +3% Saves"
      },
      TRADU.IdiomaPortugues => buff.buffNombre switch
      {
        "Aliento Negro: Débil" => "-5% Dano · -1 Ataque · -25% Res. Necrótica · -1% Salvaguardas",
        "Aliento Negro: Presente" => "+5% PV Máx. · +4 Dano Necrótico · +1 PV/turno · +1% Salvaguardas",
        "Aliento Negro: Fuerte" => "+10% PV Máx. · +6 Dano Necrótico · +1 Ataque · +3 PV/turno · +2% Salvaguardas",
        _ => "+15% PV Máx. · +8 Dano Necrótico · +2 Ataque · +5 PV/turno · +3% Salvaguardas"
      },
      TRADU.IdiomaChinoSimplificado => buff.buffNombre switch
      {
        "Aliento Negro: Débil" => "-5% 伤害 · -1 攻击 · -25% 死灵抗性 · -1% 豁免",
        "Aliento Negro: Presente" => "+5% 最大生命值 · +4 死灵伤害 · 每回合 +1 生命值 · +1% 豁免",
        "Aliento Negro: Fuerte" => "+10% 最大生命值 · +6 死灵伤害 · +1 攻击 · 每回合 +3 生命值 · +2% 豁免",
        _ => "+15% 最大生命值 · +8 死灵伤害 · +2 攻击 · 每回合 +5 生命值 · +3% 豁免"
      },
      _ => buff.buffNombre switch
      {
        "Aliento Negro: Débil" => "-5% Daño · -1 Ataque · -25% Res. Necrótica · -1% Salvaciones",
        "Aliento Negro: Presente" => "+5% PV Máx. · +4 Daño Necrótico · +1 PV/turno · +1% Salvaciones",
        "Aliento Negro: Fuerte" => "+10% PV Máx. · +6 Daño Necrótico · +1 Ataque · +3 PV/turno · +2% Salvaciones",
        _ => "+15% PV Máx. · +8 Daño Necrótico · +2 Ataque · +5 PV/turno · +3% Salvaciones"
      }
    };

    return TraducirSeguro(buff.buffNombre) + "\n" + efecto;
  }

  private void ActualizarTextoStacks(int valor)
  {
    EscribirTextoStacks(valor);
  }

  private void ActualizarTextoDesdeBuffAsociado()
  {
    if (!usarDuracionBuffAsociado)
    {
      return;
    }

    EscribirTextoStacks(!ReferenceEquals(buffDuracionAsociado, null) ? buffDuracionAsociado.DuracionBuffRondas : 0);
  }

  private void EscribirTextoStacks(int valor)
  {
    bool cambioValor = !textoStacksConfigurado || valorTextoStacksActual != valor;
    valorTextoStacksActual = valor;
    textoStacksConfigurado = true;
    if (cambioValor || ultimoValorTextoStacksAplicado != valor)
    {
      AplicarTextoStacks(valor);
    }
  }

  private void AplicarTextoStacks(int valor)
  {
    CachearTextosStacks();
    int cantidad = compactoEnBarra ? acumulacionesBuff ?? valor : valor;
    int minimoVisible = compactoEnBarra ? 2 : 1;
    string texto = cantidad >= minimoVisible ? cantidad.ToString() : string.Empty;

    for (int i = 0; i < textosStacksCache.Count; i++)
    {
      TextMeshProUGUI textoStacksActual = textosStacksCache[i];
      if (textoStacksActual == null) { continue; }

      if (!textoStacksActual.gameObject.activeSelf)
      {
        textoStacksActual.gameObject.SetActive(true);
      }
      if (!textoStacksActual.enabled)
      {
        textoStacksActual.enabled = true;
      }
      if (textoStacksActual.text != texto)
      {
        textoStacksActual.SetText(texto);
      }

      if (i < tamanosBaseStacks.Count)
      {
        float tamano = tamanosBaseStacks[i] * (compactoEnBarra ? EscalaNumeroStacksCompacto : 1f);
        if (!Mathf.Approximately(textoStacksActual.fontSize, tamano))
        {
          textoStacksActual.fontSize = tamano;
        }
      }
    }

    ultimoValorTextoStacksAplicado = valor;
  }

  private void CachearTextosStacks()
  {
    if (textosStacksCacheados)
    {
      return;
    }

    textosStacksCache.Clear();
    textosStacksEncontrados.Clear();
    GetComponentsInChildren(true, textosStacksEncontrados);

    AgregarTextoStack(textosStacksCache, textStacks);

    for (int i = 0; i < textosStacksEncontrados.Count; i++)
    {
      AgregarTextoStack(textosStacksCache, textosStacksEncontrados[i]);
    }

    textosStacksEncontrados.Clear();
    tamanosBaseStacks.Clear();
    for (int i = 0; i < textosStacksCache.Count; i++)
    {
      tamanosBaseStacks.Add(textosStacksCache[i].fontSize);
    }
    textosStacksCacheados = true;
  }

  private void AgregarTextoStack(List<TextMeshProUGUI> textos, TextMeshProUGUI candidato)
  {
    if (candidato == null) { return; }
    if (EsTextoTooltip(candidato)) { return; }
    if (textos.Contains(candidato)) { return; }

    textos.Add(candidato);
  }

  private bool EsTextoTooltip(TextMeshProUGUI candidato)
  {
    if (candidato == textTooltip) { return true; }

    Transform actual = candidato.transform;
    while (actual != null && actual != transform)
    {
      if (actual.name.Contains("Tooltip") || actual.name.Contains("tooltip"))
      {
        return true;
      }

      actual = actual.parent;
    }

    return false;
  }

  private string GenerarTextoTooltipCondena(int turnosRestantes, int turnosAcumulados)
  {
    string texto = TraducirSeguro("Condena: En X cantidad de turnos recibirá daño verdadero igual al 10% de su vida máxima por turno con el efecto.");
    texto = texto.Replace("X", Mathf.Max(1, turnosRestantes).ToString());

    int porcentajeAcumulado = Mathf.Max(1, turnosAcumulados) * 10;
    return texto + "\n" + EtiquetaCondenaAcumulado() + porcentajeAcumulado + "%";
  }

  private string EtiquetaCondenaAcumulado()
  {
    if (TRADU.i == null)
    {
      return "Acumulado: ";
    }

    switch (TRADU.i.nIdioma)
    {
      case TRADU.IdiomaIngles:
        return "Accumulated: ";
      case TRADU.IdiomaPortugues:
        return "Acumulado: ";
      case TRADU.IdiomaChinoSimplificado:
        return "累计：";
      default:
        return "Acumulado: ";
    }
  }

  private static string PorcentajeConSigno(float valor)
  {
    return (valor > 0 ? "+" : string.Empty) + valor.ToString("0.##") + "%";
  }

  private static string TraducirSeguro(string texto)
  {
    if (string.IsNullOrEmpty(texto))
    {
      return string.Empty;
    }

    return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
  }

  private void AsignarTextoTooltip(string texto)
  {
    textoTooltipActual = texto ?? string.Empty;
    if (textTooltip != null)
    {
      textTooltip.text = textoTooltipActual;
    }
  }

  // Texto del tooltip ya traducido (el InfoChar lo usa para nombrar el estado en la lista).
  public string TextoTooltip => ObtenerTextoTooltip();

  private string ObtenerTextoTooltip()
  {
    if (obtenerTooltipDinamico != null)
      return obtenerTooltipDinamico();

    if (!string.IsNullOrEmpty(textoTooltipActual))
    {
      return textoTooltipActual;
    }

    return textTooltip != null ? textTooltip.text : string.Empty;
  }

  public void ActivarTooltip()
  {
    if (HoverPorGeometria) { return; }
    MostrarTooltip();
  }

  public void DesactivarTooltip()
  {
    if (HoverPorGeometria) { return; }
    OcultarTooltip();
  }

  private void MostrarTooltip()
  {
    NotificarPunteroSobreEstado(true);
    string textoTooltip = ObtenerTextoTooltip();
    if (string.IsNullOrEmpty(textoTooltip))
    {
      return;
    }

    if (tooltipDeFicha)
    {
      tooltipCompacto = TooltipEstadoBatalla.Mostrar(GetComponentInParent<Canvas>(), this, textoTooltip);
      if (focoFicha != null)
        focoFicha.enabled = tooltipCompacto != null;
    }
    else if (debarravida)
    {
      BuscartooltipBatallaTag();
      if (scTooltipBatalla != null)
        tooltipCompacto = scTooltipBatalla.MostrarEstado(this, textoTooltip);
    }
    else if (goTooltip != null)
    {
      goTooltip.SetActive(true);
    }
  }

  private void OcultarTooltip()
  {
    NotificarPunteroSobreEstado(false);
    OcultarTooltipCompacto();
    if (!tooltipDeFicha && !debarravida && goTooltip != null)
      goTooltip.SetActive(false);
  }

  private void OcultarTooltipCompacto()
  {
    if (tooltipCompacto != null)
      tooltipCompacto.Ocultar(this);
    tooltipCompacto = null;
    if (focoFicha != null)
      focoFicha.enabled = false;
  }

  public bool debarravida = false;

 
 
}
