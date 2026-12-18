using System.Collections.Generic;
using UnityEngine;

// Reproduce los mensajes OnMouseEnter/Over/Exit/Down/Drag/Up/UpAsButton de Unity usando el cursor virtual.
// Mientras el modo mando esta activo, el eventMask de las camaras queda en 0 para que Unity no envie los
// mensajes nativos con la posicion (quieta) del mouse del sistema; al volver al mouse se restaura tal cual.
// La seleccion del objeto imita a SendMouseEvents: camaras sin RenderTexture ordenadas por profundidad,
// mascara cullingMask & eventMask (sin "Ignore Raycast"), un objetivo 3D y uno 2D por separado.
internal sealed class EmuladorOnMouseMando
{
  private const int CapaIgnoreRaycast = 1 << 2;

  private struct Objetivo
  {
    public GameObject hover;
    public GameObject presionado;
  }

  private readonly Dictionary<Camera, int> mascarasOriginales = new Dictionary<Camera, int>();
  private readonly List<Camera> camarasARestaurar = new List<Camera>();
  private Camera[] camaras = new Camera[8];
  private Objetivo objetivo3D;
  private Objetivo objetivo2D;
  private bool activo;

  public void Activar()
  {
    activo = true;
    NeutralizarCamaras();
  }

  public void Desactivar()
  {
    if (!activo) { return; }
    activo = false;

    // Un clic con A que quedo a medias se cierra, igual que si se soltara el boton.
    Enviar(objetivo3D.presionado, "OnMouseUp");
    Enviar(objetivo2D.presionado, "OnMouseUp");
    Enviar(objetivo3D.hover, "OnMouseExit");
    Enviar(objetivo2D.hover, "OnMouseExit");
    objetivo3D = default;
    objetivo2D = default;

    camarasARestaurar.Clear();
    camarasARestaurar.AddRange(mascarasOriginales.Keys);
    for (int i = 0; i < camarasARestaurar.Count; i++)
    {
      Camera camara = camarasARestaurar[i];
      if (camara != null)
      {
        camara.eventMask = mascarasOriginales[camara];
      }
    }

    mascarasOriginales.Clear();
  }

  public void Procesar(Vector2 posicion, bool down, bool held)
  {
    if (!activo) { return; }

    NeutralizarCamaras();
    BuscarObjetivos(posicion, out GameObject hit3D, out GameObject hit2D);
    Despachar(ref objetivo3D, hit3D, down, held);
    Despachar(ref objetivo2D, hit2D, down, held);
  }

  private void NeutralizarCamaras()
  {
    int cantidad = CargarCamaras();
    for (int i = 0; i < cantidad; i++)
    {
      Camera camara = camaras[i];
      if (camara == null || mascarasOriginales.ContainsKey(camara)) { continue; }
      mascarasOriginales[camara] = camara.eventMask;
      camara.eventMask = 0;
    }

    // Camaras destruidas (cambio de escena): se olvidan.
    if (mascarasOriginales.Count > cantidad)
    {
      camarasARestaurar.Clear();
      foreach (Camera camara in mascarasOriginales.Keys)
      {
        if (camara == null) { camarasARestaurar.Add(camara); }
      }

      for (int i = 0; i < camarasARestaurar.Count; i++)
      {
        mascarasOriginales.Remove(camarasARestaurar[i]);
      }
    }
  }

  private int CargarCamaras()
  {
    int total = Camera.allCamerasCount;
    if (camaras.Length < total)
    {
      camaras = new Camera[Mathf.NextPowerOfTwo(total)];
    }

    return Camera.GetAllCameras(camaras);
  }

  private void BuscarObjetivos(Vector2 posicion, out GameObject hit3D, out GameObject hit2D)
  {
    hit3D = null;
    hit2D = null;

    int cantidad = CargarCamaras();
    System.Array.Sort(camaras, 0, cantidad, ComparadorProfundidad.Instancia);

    for (int i = 0; i < cantidad; i++)
    {
      Camera camara = camaras[i];
      if (camara == null || camara.targetTexture != null) { continue; }
      if (!camara.pixelRect.Contains(posicion)) { continue; }

      int mascaraEventos;
      if (!mascarasOriginales.TryGetValue(camara, out mascaraEventos))
      {
        mascaraEventos = camara.eventMask;
      }

      if (mascaraEventos == 0) { continue; }

      int mascara = camara.cullingMask & mascaraEventos & ~CapaIgnoreRaycast;
      Ray rayo = camara.ScreenPointToRay(posicion);
      float direccionZ = rayo.direction.z;
      float distancia = Mathf.Approximately(0f, direccionZ)
        ? Mathf.Infinity
        : Mathf.Abs((camara.farClipPlane - camara.nearClipPlane) / direccionZ);
      bool limpiaFondo = camara.clearFlags == CameraClearFlags.Skybox || camara.clearFlags == CameraClearFlags.SolidColor;

      if (Physics.Raycast(rayo, out RaycastHit hit, distancia, mascara))
      {
        hit3D = hit.rigidbody != null ? hit.rigidbody.gameObject : hit.collider.gameObject;
      }
      else if (limpiaFondo)
      {
        hit3D = null;
      }

      RaycastHit2D hit2 = Physics2D.GetRayIntersection(rayo, distancia, mascara);
      if (hit2.collider != null)
      {
        hit2D = hit2.collider.attachedRigidbody != null ? hit2.collider.attachedRigidbody.gameObject : hit2.collider.gameObject;
      }
      else if (limpiaFondo)
      {
        hit2D = null;
      }
    }
  }

  private static void Despachar(ref Objetivo objetivo, GameObject hit, bool down, bool held)
  {
    if (down)
    {
      if (hit != null)
      {
        objetivo.presionado = hit;
        Enviar(hit, "OnMouseDown");
      }
    }
    else if (!held)
    {
      if (objetivo.presionado != null)
      {
        GameObject presionado = objetivo.presionado;
        objetivo.presionado = null;
        if (presionado == hit)
        {
          Enviar(presionado, "OnMouseUpAsButton");
        }

        Enviar(presionado, "OnMouseUp");
      }
      else
      {
        objetivo.presionado = null;
      }
    }
    else if (objetivo.presionado != null)
    {
      Enviar(objetivo.presionado, "OnMouseDrag");
    }

    if (hit == objetivo.hover)
    {
      Enviar(hit, "OnMouseOver");
    }
    else
    {
      Enviar(objetivo.hover, "OnMouseExit");
      Enviar(hit, "OnMouseEnter");
      Enviar(hit, "OnMouseOver");
    }

    objetivo.hover = hit;
  }

  private static void Enviar(GameObject objetivo, string mensaje)
  {
    if (objetivo != null)
    {
      objetivo.SendMessage(mensaje, SendMessageOptions.DontRequireReceiver);
    }
  }

  private sealed class ComparadorProfundidad : IComparer<Camera>
  {
    public static readonly ComparadorProfundidad Instancia = new ComparadorProfundidad();

    public int Compare(Camera a, Camera b)
    {
      if (a == b) { return 0; }
      if (a == null) { return -1; }
      if (b == null) { return 1; }
      return a.depth.CompareTo(b.depth);
    }
  }
}
