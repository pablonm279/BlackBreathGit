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

  public GlifoMando Glifo => glifo;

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

    activos.RemoveAll(a => a == null);
    if (activos.Count == 0) { return; }

    bool hayMando = EntradaMando.HayMando;
    bool glifos = hayMando && EntradaMando.MostrarGlifos;
    for (int i = 0; i < activos.Count; i++)
    {
      activos[i].ActualizarInsignia(glifos);
    }

    if (!hayMando || Hotkeys.Capturing || EntradaMando.ClicProgramado) { return; }

    // Un solo control por boton apretado: el que se dibuja mas arriba de los que recibirian el clic.
    for (int i = 0; i < activos.Count; i++)
    {
      GlifoMando g = activos[i].glifo;
      if (!EntradaMando.GlifoPresionado(g) || EntradaMando.GlifoReservado(g)) { continue; }

      AtajoBotonMando elegido = null;
      long mejorOrden = long.MinValue;
      for (int j = i; j < activos.Count; j++)
      {
        AtajoBotonMando candidato = activos[j];
        if (candidato.glifo != g || !candidato.EsUsable() || !candidato.RecibiriaClic()) { continue; }

        long orden = OrdenDibujo(candidato.gameObject);
        if (orden > mejorOrden)
        {
          mejorOrden = orden;
          elegido = candidato;
        }
      }

      if (elegido == null) { continue; }

      EntradaMando.ReservarGlifo(g);
      EntradaMando.ProgramarClic(elegido.CentroEnPantalla());
      return;
    }
  }

  private bool EsUsable()
  {
    if (!isActiveAndEnabled) { return false; }
    return selectable == null || (selectable.isActiveAndEnabled && selectable.IsInteractable());
  }

  // El glifo se ve solo si el control se puede usar ahora (revisado cada pocos frames: es un raycast de UI).
  private void ActualizarInsignia(bool glifos)
  {
    if (!glifos)
    {
      if (usable) { usable = false; MostrarInsignia(false); }
      return;
    }

    if (Time.frameCount >= proximaRevision)
    {
      proximaRevision = Time.frameCount + FramesEntreRevisiones;
      usable = EsUsable() && RecibiriaClic();
    }
    else if (usable && !EsUsable())
    {
      usable = false;
    }

    MostrarInsignia(usable);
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
  private bool RecibiriaClic()
  {
    EventSystem sistema = EventSystem.current;
    if (sistema == null) { return false; }

    if (datosPuntero == null || sistemaDatos != sistema)
    {
      datosPuntero = new PointerEventData(sistema);
      sistemaDatos = sistema;
    }

    datosPuntero.Reset();
    datosPuntero.position = CentroEnPantalla();
    resultados.Clear();
    sistema.RaycastAll(datosPuntero, resultados);
    bool llega = false;
    for (int i = 0; i < resultados.Count; i++)
    {
      GameObject golpeado = resultados[i].gameObject;
      if (golpeado == null) { continue; }
      llega = golpeado.transform.IsChildOf(transform);
      break;
    }

    resultados.Clear();
    return llega;
  }

  private Vector2 CentroEnPantalla()
  {
    RectTransform rect = (RectTransform)transform;
    Canvas canvas = GetComponentInParent<Canvas>();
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
