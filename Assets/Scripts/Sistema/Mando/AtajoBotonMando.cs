using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Un boton del mando para un control de la interfaz: Y confirma la ventana, B la cierra, la cruceta elige entre
// opciones, LB / RB cambian de pestaña... (la lista esta en ReglasAtajosMando). Al lado del control se ve el glifo.
//
// Al apretar el boton, el cursor va al control y hace un clic real: mismos sonidos, mismos bloqueos del tutorial y
// mismas reglas que con el mouse. Solo actua si ese clic llegaria al control (visible, interactuable y sin nada
// encima), asi que una ventana tapada no responde. Si responde, ese boton no dispara su atajo normal en ese frame
// (Y no abre Personajes mientras confirma una ventana; B cierra la ventana de arriba y no la de abajo).
public sealed class AtajoBotonMando : MonoBehaviour
{
  private const int FramesEntreRevisiones = 8;

  private static readonly List<AtajoBotonMando> activos = new List<AtajoBotonMando>();
  private static readonly List<RaycastResult> resultados = new List<RaycastResult>();
  private static PointerEventData datosPuntero;
  private static EventSystem sistemaDatos;
  private static int frameProcesado = -1;

  private GlifoMando glifo = GlifoMando.Ninguno;
  private Vector2 esquina = new Vector2(1f, 1f);
  private Selectable selectable;
  private InsigniaGlifoMando insignia;
  private int proximaRevision;
  private bool usable;
  private System.Action accionDirecta;

  private static Transform focoPendiente;
  private static bool focoDeLectura;
  private static Vector2 cursorAlPedirFoco;
  private static float venceFoco;
  private long ordenVisible;

  internal static AtajoBotonMando Volver(Component control)
  {
    return Asignar(control.gameObject, GlifoMando.Este, new Vector2(0f, .5f));
  }

  internal static AtajoBotonMando Principal(Component control)
  {
    return Asignar(control.gameObject, GlifoMando.Norte, Vector2.one);
  }

  // La página que acaba de abrirse puede reconstruir sus botones hasta el final del frame.
  internal static void Enfocar(Transform control, bool lectura = false)
  {
    if (!control || !EntradaMando.SuprimirNavegacionUI || !EntradaMando.MostrarGlifos) { return; }
    if (!EntradaMando.ModoMandoActivo) { EntradaMando.MoverCursorA(Input.mousePosition); }
    focoPendiente = control;
    focoDeLectura = lectura;
    cursorAlPedirFoco = EntradaMando.PosicionCursor;
    venceFoco = Time.unscaledTime + .5f;
  }

  private static void AplicarFoco()
  {
    Transform control = focoPendiente;
    if (!control || !control.gameObject.activeInHierarchy || !EntradaMando.ModoMandoActivo || !EntradaMando.MostrarGlifos
        || Time.unscaledTime > venceFoco || EntradaMando.ClicProgramado
        || (EntradaMando.PosicionCursor - cursorAlPedirFoco).sqrMagnitude > 4f)
    {
      focoPendiente = null;
      return;
    }
    var sistema = EventSystem.current;
    if (!sistema || sistema.alreadySelecting || !Alcanzable(control, focoDeLectura)) { return; }
    if (control.TryGetComponent<Selectable>(out var boton) && (!boton.isActiveAndEnabled || !boton.IsInteractable())) { return; }
    focoPendiente = null;
    EntradaMando.MoverCursorA(CentroEnPantalla(control));
    sistema.SetSelectedGameObject(control.gameObject);
  }

  // La cruceta sólo desplaza el foco dentro del panel. A conserva el clic del cursor.
  internal static void RecorrerPanel(IReadOnlyList<Selectable> controles)
  {
    if (!EntradaMando.HayMando || EntradaMando.ClicProgramado) { return; }
    Vector2 eje;
    if (EntradaMando.CrucetaDown(0)) eje = Vector2.up;
    else if (EntradaMando.CrucetaDown(1)) eje = Vector2.right;
    else if (EntradaMando.CrucetaDown(2)) eje = Vector2.down;
    else if (EntradaMando.CrucetaDown(3)) eje = Vector2.left;
    else return;

    Vector2 origen = EntradaMando.ModoMandoActivo ? EntradaMando.PosicionCursor : (Vector2)Input.mousePosition;
    Transform mejor = null;
    float minimo = float.PositiveInfinity;
    foreach (var control in controles)
    {
      if (!control || !control.isActiveAndEnabled || !control.IsInteractable()) continue;
      Vector2 delta = CentroEnPantalla(control.transform) - origen;
      float avance = Vector2.Dot(delta, eje);
      float lateral = Mathf.Abs(delta.x * eje.y - delta.y * eje.x);
      float coste = avance + 3f * lateral;
      if (avance < 4f || avance < lateral * .5f || coste >= minimo || !RecibiriaClic(control.transform)) continue;
      minimo = coste;
      mejor = control.transform;
    }
    if (mejor) Enfocar(mejor);
  }

  public GlifoMando Glifo => glifo;
  // Un panel modal conserva la pulsación durante sus fases sin acción disponible.
  internal bool Disponible { get; set; } = true;

  // Las ayudas no modales sólo toman B mientras se consulta su tarjeta en el overlay.
  internal RectTransform ZonaDelCursor { get; set; }
  private bool CursorEnZona => !ZonaDelCursor || RectTransformUtility.RectangleContainsScreenPoint(
      ZonaDelCursor, EntradaMando.ModoMandoActivo ? EntradaMando.PosicionCursor : (Vector2)Input.mousePosition);

  // Estos selectores activan el mismo botón que el clic sin desplazar el cursor ni cambiar el hover.
  internal static void VincularDirecto(GameObject objetivo, GlifoMando glifo, Vector2 esquina, System.Action accion)
  {
    Asignar(objetivo, glifo, esquina).accionDirecta = accion;
  }

  internal static bool UsaGatillo(GlifoMando glifo)
  {
    foreach (var atajo in activos)
      if (atajo && atajo.glifo == glifo && atajo.EsUsable() && RecibiriaClic(atajo.transform)) return true;
    return false;
  }

  // Un control puede tener un atajo por boton del mando (por ejemplo, ↑ y B en el "No" de una confirmacion).
  public static AtajoBotonMando Asignar(GameObject objetivo, GlifoMando glifo, Vector2 esquina)
  {
    if (objetivo == null || glifo == GlifoMando.Ninguno || !(objetivo.transform is RectTransform)) { return null; }

    foreach (AtajoBotonMando existente in objetivo.GetComponents<AtajoBotonMando>())
    {
      if (existente.glifo == glifo) { return existente; }
    }

    AtajoBotonMando atajo = objetivo.AddComponent<AtajoBotonMando>();
    atajo.glifo = glifo;
    atajo.esquina = esquina;
    atajo.selectable = objetivo.GetComponent<Selectable>();
    atajo.proximaRevision = Time.frameCount + (activos.Count % FramesEntreRevisiones);
    return atajo;
  }

  private void OnEnable()
  {
    if (!activos.Contains(this)) { activos.Add(this); }
    usable = false;
    proximaRevision = Time.frameCount;
  }

  private void OnDisable()
  {
    activos.Remove(this);
    usable = false;
    MostrarInsignia(false);
  }

  private void OnDestroy()
  {
    activos.Remove(this);
  }

  // Una vez por frame, desde ControladorEntradaMando (antes que cualquier otro Update del juego).
  internal static void ProcesarTodos()
  {
    if (frameProcesado == Time.frameCount) { return; }
    frameProcesado = Time.frameCount;

    AplicarFoco();
    activos.RemoveAll(a => a == null);
    if (activos.Count == 0) { return; }

    bool hayMando = EntradaMando.HayMando;
    bool glifos = hayMando && EntradaMando.MostrarGlifos;
    AtajoBotonMando volver = null, principal = null;
    for (int i = 0; i < activos.Count; i++)
    {
      var control = activos[i];
      control.ActualizarDisponibilidad(glifos);
      if (!control.usable) { continue; }
      if (control.glifo == GlifoMando.Este && (!volver || control.ordenVisible > volver.ordenVisible)) { volver = control; }
      if (control.glifo == GlifoMando.Norte && (!principal || control.ordenVisible > principal.ordenVisible)) { principal = control; }
    }
    for (int i = 0; i < activos.Count; i++)
    {
      var control = activos[i];
      control.MostrarInsignia(control.usable
          && (control.glifo != GlifoMando.Este || control == volver)
          && (control.glifo != GlifoMando.Norte || control == principal));
    }

    if (!hayMando || Hotkeys.Capturing || TecladoPantallaSteamDeck.OcupaEntrada || EntradaMando.ClicProgramado) { return; }

    // Un solo control por boton apretado: el que se dibuja mas arriba de los que recibirian el clic.
    for (int i = 0; i < activos.Count; i++)
    {
      GlifoMando g = activos[i].glifo;
      if (!EntradaMando.GlifoPresionado(g) || EntradaMando.GlifoReservado(g)) { continue; }

      AtajoBotonMando elegido = null;
      long mejorOrden = long.MinValue;
      bool reservaSinAccion = false;
      for (int j = i; j < activos.Count; j++)
      {
        AtajoBotonMando candidato = activos[j];
        if (candidato.glifo != g || !candidato.CursorEnZona) { continue; }
        bool accionDeVentana = g == GlifoMando.Este || g == GlifoMando.Norte;
        if ((!accionDeVentana && !candidato.EsUsable()) || !RecibiriaClic(candidato.transform)) { continue; }

        if (!candidato.EsUsable())
        {
          reservaSinAccion = true;
          continue;
        }
        long orden = OrdenDibujo(candidato.gameObject);
        if (orden > mejorOrden)
        {
          mejorOrden = orden;
          elegido = candidato;
        }
      }

      if (elegido == null)
      {
        if (reservaSinAccion) { EntradaMando.ReservarGlifo(g); }
        continue;
      }

      EntradaMando.ReservarGlifo(g);
      if (elegido.accionDirecta != null) elegido.accionDirecta();
      else EntradaMando.ProgramarClicUI(elegido.transform, elegido);
      return;
    }
  }

  internal bool EsUsable()
  {
    if (!Disponible || !isActiveAndEnabled || !CursorEnZona) { return false; }
    if (accionDirecta != null && (EntradaTextoUI.BloquearAtajos || OpcionesCargarPlayerPrefsUI.HayAbierta || Hotkeys.Capturing)) return false;
    return selectable == null || (selectable.isActiveAndEnabled && selectable.IsInteractable());
  }

  // El glifo se ve solo si el control se puede usar ahora (revisado cada pocos frames: es un raycast de UI).
  private void ActualizarDisponibilidad(bool glifos)
  {
    if (!glifos || !CursorEnZona)
    {
      usable = false;
      return;
    }

    if (Time.frameCount >= proximaRevision)
    {
      proximaRevision = Time.frameCount + FramesEntreRevisiones;
      usable = EsUsable() && RecibiriaClic(transform);
      if (usable && (glifo == GlifoMando.Este || glifo == GlifoMando.Norte)) { ordenVisible = OrdenDibujo(gameObject); }
    }
    else if (usable && !EsUsable())
    {
      usable = false;
    }

  }

  private void MostrarInsignia(bool mostrar)
  {
    if (insignia == null)
    {
      if (!mostrar) { return; }
      insignia = InsigniaGlifoMando.Asegurar(gameObject, glifo, esquina);
      if (insignia == null) { return; }
    }

    insignia.Glifo = mostrar ? glifo : GlifoMando.Ninguno;
  }

  // Lo que recibiria un clic en el centro del control es el control mismo (o algo suyo), y no otra ventana.
  internal static bool RecibiriaClic(Transform objetivo) => Alcanzable(objetivo, false);

  internal static bool Alcanzable(Transform objetivo, bool lectura)
  {
    EventSystem sistema = EventSystem.current;
    if (sistema == null) { return false; }

    if (datosPuntero == null || sistemaDatos != sistema)
    {
      datosPuntero = new PointerEventData(sistema);
      sistemaDatos = sistema;
    }

    datosPuntero.Reset();
    Vector2 centro = CentroEnPantalla(objetivo);
    if (centro.x < 0 || centro.y < 0 || centro.x >= Screen.width || centro.y >= Screen.height) { return false; }
    datosPuntero.position = centro;
    resultados.Clear();
    sistema.RaycastAll(datosPuntero, resultados);
    bool llega = false;
    for (int i = 0; i < resultados.Count; i++)
    {
      GameObject golpeado = resultados[i].gameObject;
      if (golpeado == null) { continue; }
      llega = lectura ? golpeado.transform.IsChildOf(objetivo) : ExecuteEvents.GetEventHandler<IPointerClickHandler>(golpeado) == objetivo.gameObject;
      break;
    }

    resultados.Clear();
    return llega;
  }

  internal static Vector2 CentroEnPantalla(Transform objetivo)
  {
    RectTransform rect = (RectTransform)objetivo;
    Canvas canvas = objetivo.GetComponentInParent<Canvas>();
    Camera camara = null;
    if (canvas != null)
    {
      Canvas raiz = canvas.rootCanvas;
      if (raiz.renderMode != RenderMode.ScreenSpaceOverlay)
      {
        camara = raiz.worldCamera != null ? raiz.worldCamera : Camera.main;
      }
    }

    return RectTransformUtility.WorldToScreenPoint(camara, rect.TransformPoint(rect.rect.center));
  }

  // Orden en que se dibuja: primero el del Canvas, despues la profundidad dentro de el.
  private static long OrdenDibujo(GameObject objeto)
  {
    Graphic grafico = objeto.GetComponent<Graphic>();
    if (grafico == null) { grafico = objeto.GetComponentInChildren<Graphic>(); }
    Canvas canvas = grafico != null ? grafico.canvas : objeto.GetComponentInParent<Canvas>();
    int orden = 0;
    if (canvas != null)
    {
      orden = canvas.overrideSorting || canvas.isRootCanvas ? canvas.sortingOrder : canvas.rootCanvas.sortingOrder;
    }

    int profundidad = grafico != null ? grafico.depth : 0;
    return ((long)orden << 32) + profundidad;
  }
}
