using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Después del hover de BattleManager y antes de replicar el cursor en CursorVirtualMando.
[DefaultExecutionOrder(100)]
public class CursorVisualManager : MonoBehaviour
{
  private const string RutaConfiguracion = "CursorVisualConfig";
  private const string RutaConfiguracionSteamDeck = "CursorVisualConfigSteamDeck";

  private static CursorVisualManager instancia;
  private static readonly HashSet<Object> OrigenesAlerta = new HashSet<Object>();

  private readonly List<RaycastResult> resultadosUI = new List<RaycastResult>(16);
  private PointerEventData datosPuntero;
  private EventSystem eventSystemDatosPuntero;
  private CursorVisualConfig configuracion;
  private Texture2D texturaAplicada;
  private Vector2 hotspotAplicado;
  private CursorMode modoAplicado;
  private bool cursorAplicado;
  private bool estadoInteractuableCacheInicializado;
  private bool estadoInteractuableCache;
  private Vector3 ultimaPosicionPuntero;
  private float proximaRevisionInteractuable;
  private Camera camaraPrincipal;

  private const float IntervaloRevisionInteractuableSteamDeck = 0.1f;

  // Textura y hotspot aplicados al cursor del sistema; el cursor virtual del mando los replica.
  public static Texture2D TexturaActual { get; private set; }
  public static Vector2 HotspotActual { get; private set; }

  // Si lo que esta bajo el cursor tambien responde al clic derecho (X en el mando): nodos del mapa, items de
  // tienda, ranuras de equipo, actividades. Lo usa el cursor virtual para mostrar la ayuda del boton X.
  private static bool ultimoConClicDerecho;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  private static void CrearAntesDeCargarEscena()
  {
    if (instancia != null)
    {
      return;
    }

    CursorVisualManager existente = FindFirstObjectByType<CursorVisualManager>(FindObjectsInactive.Include);
    if (existente != null)
    {
      instancia = existente;
      return;
    }

    GameObject go = new GameObject("CursorVisualManager");
    instancia = go.AddComponent<CursorVisualManager>();
    DontDestroyOnLoad(go);
  }

  public static void EstablecerAlerta(Object origen, bool activa)
  {
    if (origen == null)
    {
      return;
    }

    if (activa)
    {
      OrigenesAlerta.Add(origen);
    }
    else
    {
      OrigenesAlerta.Remove(origen);
    }
  }

  private void Awake()
  {
    if (instancia != null && instancia != this)
    {
      Destroy(gameObject);
      return;
    }

    instancia = this;
    DontDestroyOnLoad(gameObject);
    bool esSteamDeck = PlataformaRuntime.EsSteamDeck;
    string rutaConfiguracion = esSteamDeck
      ? RutaConfiguracionSteamDeck
      : RutaConfiguracion;
    configuracion = Resources.Load<CursorVisualConfig>(rutaConfiguracion);
    bool configuracionSteamDeckActiva = esSteamDeck && configuracion != null;
    if (configuracion == null && esSteamDeck)
    {
      Debug.LogWarning(
        $"[CursorVisualManager] No se encontro Resources/{rutaConfiguracion}.asset; se usara el cursor predeterminado.");
      configuracion = Resources.Load<CursorVisualConfig>(RutaConfiguracion);
    }

    if (configuracion == null)
    {
      Debug.LogWarning($"[CursorVisualManager] No se encontro Resources/{RutaConfiguracion}.asset.");
    }
    else if (configuracionSteamDeckActiva)
    {
      Debug.Log("[CursorVisualManager] Cursor de alto contraste activado para Steam Deck.");
    }
  }

  private void LateUpdate()
  {
    if (configuracion == null)
    {
      return;
    }

    LimpiarOrigenesAlertaDestruidos();
    EstadoCursorVisual estado = ObtenerEstadoDeseado();
    EntradaMando.CursorSobreInteractuable = estado == EstadoCursorVisual.Interactivo
      || estado == EstadoCursorVisual.ObjetivoEnemigo;
    EntradaMando.CursorSobreClicDerecho = estado == EstadoCursorVisual.Interactivo && ultimoConClicDerecho;
    Aplicar(estado);
  }

  private EstadoCursorVisual ObtenerEstadoDeseado()
  {
    if (OrigenesAlerta.Count > 0)
    {
      return EstadoCursorVisual.Alerta;
    }

    if (EntradaPuntero.GetMouseButton(0))
    {
      return EstadoCursorVisual.Presionado;
    }

    if (BattleManager.Instance != null
      && (BattleManager.Instance.CursorSobreObjetivoEnemigo || BattleManager.Instance.CursorSobreObstaculoEnemigo))
    {
      return EstadoCursorVisual.ObjetivoEnemigo;
    }

    return HayInteractuableBajoCursorConCacheSteamDeck()
      ? EstadoCursorVisual.Interactivo
      : EstadoCursorVisual.Normal;
  }

  private bool HayInteractuableBajoCursorConCacheSteamDeck()
  {
    if (!PlataformaRuntime.EsSteamDeck)
    {
      return HayInteractuableBajoCursor();
    }

    Vector3 posicionPuntero = EntradaPuntero.Posicion;
    bool punteroSeMovio = !estadoInteractuableCacheInicializado || posicionPuntero != ultimaPosicionPuntero;
    if (punteroSeMovio || Time.unscaledTime >= proximaRevisionInteractuable)
    {
      ultimaPosicionPuntero = posicionPuntero;
      estadoInteractuableCache = HayInteractuableBajoCursor();
      estadoInteractuableCacheInicializado = true;
      proximaRevisionInteractuable = Time.unscaledTime + IntervaloRevisionInteractuableSteamDeck;
    }

    return estadoInteractuableCache;
  }

  private bool HayInteractuableBajoCursor()
  {
    ultimoConClicDerecho = false;
    if (TryEvaluarUI(out bool hayElementoUI))
    {
      return true;
    }

    if (hayElementoUI)
    {
      return false;
    }

    if (camaraPrincipal == null || !camaraPrincipal.isActiveAndEnabled)
    {
      camaraPrincipal = Camera.main;
    }

    if (camaraPrincipal == null)
    {
      return false;
    }

    Ray rayo = camaraPrincipal.ScreenPointToRay(EntradaPuntero.Posicion);
    if (Physics.Raycast(rayo, out RaycastHit hit3D, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
    {
      return EsInteractuableMundo(hit3D.transform);
    }

    RaycastHit2D hit2D = Physics2D.GetRayIntersection(rayo, Mathf.Infinity, Physics2D.DefaultRaycastLayers);
    return hit2D.collider != null && EsInteractuableMundo(hit2D.transform);
  }

  private bool TryEvaluarUI(out bool hayElementoUI)
  {
    hayElementoUI = false;
    EventSystem eventSystemActual = EventSystem.current;
    if (eventSystemActual == null)
    {
      datosPuntero = null;
      return false;
    }

    if (datosPuntero == null || eventSystemDatosPuntero != eventSystemActual)
    {
      datosPuntero = new PointerEventData(eventSystemActual);
      eventSystemDatosPuntero = eventSystemActual;
    }

    datosPuntero.Reset();
    datosPuntero.position = EntradaPuntero.Posicion;
    resultadosUI.Clear();
    eventSystemActual.RaycastAll(datosPuntero, resultadosUI);

    for (int i = 0; i < resultadosUI.Count; i++)
    {
      GameObject objetivo = resultadosUI[i].gameObject;
      if (objetivo == null)
      {
        continue;
      }

      hayElementoUI = true;
      return EsInteractuableUI(objetivo);
    }

    return false;
  }

  private static bool EsInteractuableUI(GameObject objetivo)
  {
    ultimoConClicDerecho = objetivo.GetComponentInParent<btnItemEnVenta>() != null
      || objetivo.GetComponentInParent<MercaderesFila>() != null
      || objetivo.GetComponentInParent<EquipoSlotPointerHandler>() != null
      || objetivo.GetComponentInParent<btnActividad>() != null;
    CursorInteractuable marca = objetivo.GetComponentInParent<CursorInteractuable>();
    if (marca != null)
    {
      return marca.EstaHabilitado;
    }

    Selectable selectable = objetivo.GetComponentInParent<Selectable>();
    if (selectable != null)
    {
      return selectable.isActiveAndEnabled && selectable.IsInteractable();
    }

    return TieneHandlerActivo<IPointerClickHandler>(objetivo)
      || TieneHandlerActivo<IPointerDownHandler>(objetivo)
      || TieneHandlerActivo<IBeginDragHandler>(objetivo);
  }

  private static bool TieneHandlerActivo<T>(GameObject objetivo) where T : IEventSystemHandler
  {
    GameObject receptor = ExecuteEvents.GetEventHandler<T>(objetivo);
    if (receptor == null)
    {
      return false;
    }

    Component componente = receptor.GetComponent(typeof(T));
    Behaviour comportamiento = componente as Behaviour;
    return comportamiento == null || comportamiento.isActiveAndEnabled;
  }

  private static bool EsInteractuableMundo(Transform objetivo)
  {
    if (objetivo == null)
    {
      return false;
    }

    CursorInteractuable marca = objetivo.GetComponentInParent<CursorInteractuable>();
    if (marca != null)
    {
      return marca.EstaHabilitado;
    }

    Nodo nodo = objetivo.GetComponentInParent<Nodo>();
    if (nodo != null)
    {
      ultimoConClicDerecho = true;
      return nodo.isActiveAndEnabled && nodo.EstaVisiblePorVision();
    }

    Unidad unidad = objetivo.GetComponentInParent<Unidad>();
    if (unidad != null)
    {
      return unidad.isActiveAndEnabled
        && !unidad.EstaOcultoVisualmenteParaJugador()
        && (BattleManager.Instance == null || !BattleManager.Instance.EntradaBatallaBloqueadaPorUI);
    }

    Casilla casilla = objetivo.GetComponentInParent<Casilla>();
    return casilla != null
      && casilla.isActiveAndEnabled
      && BattleManager.Instance != null
      && !BattleManager.Instance.EntradaBatallaBloqueadaPorUI;
  }

  private void Aplicar(EstadoCursorVisual estado)
  {
    Texture2D textura = configuracion.ObtenerTextura(estado);
    Vector2 hotspot = configuracion.ObtenerHotspot(estado);
    CursorMode modo = configuracion.ModoCursor;

    if (cursorAplicado && texturaAplicada == textura && hotspotAplicado == hotspot && modoAplicado == modo)
    {
      return;
    }

    texturaAplicada = textura;
    hotspotAplicado = hotspot;
    modoAplicado = modo;
    cursorAplicado = true;
    TexturaActual = textura;
    HotspotActual = hotspot;
    Cursor.SetCursor(textura, hotspot, modo);
  }

  private static void LimpiarOrigenesAlertaDestruidos()
  {
    OrigenesAlerta.RemoveWhere(origen => origen == null);
  }
}
