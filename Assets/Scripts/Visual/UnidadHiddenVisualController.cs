using UnityEngine;
using UnityEngine.UI;

// El ojo es el único elemento del panel antiguo que se conserva.
// La selección, el sigilo y el sombreado comparten la ilustración animada.
[DisallowMultipleComponent]
public sealed class UnidadHiddenVisualController : MonoBehaviour
{
  private Unidad unidad;
  private Image imagen;
  private GameObject panelOjo;
  private bool sombreada;
  private MarcadorSiluetaUnidad.Seleccion seleccion;
  private MarcadorSiluetaUnidad marcador;

  internal bool MarcaHostilVisible => isActiveAndEnabled && !sombreada
    && seleccion == MarcadorSiluetaUnidad.Seleccion.Hostil
    && imagen != null && imagen.isActiveAndEnabled;

  private void Awake()
  {
    unidad = GetComponent<Unidad>();
  }

  private void LateUpdate()
  {
    if (unidad == null) return;
    unidad.SincronizarVisualEscondido();
    Refrescar();
  }

  internal void Marcar(MarcadorSiluetaUnidad.Seleccion nueva)
  {
    seleccion = nueva;
    Refrescar();
  }

  internal void Sombrear(bool activo)
  {
    sombreada = activo;
    Refrescar();
  }

  internal void Refrescar()
  {
    if (unidad == null || !isActiveAndEnabled) return;
    if (imagen != unidad.uImage)
    {
      Desvincular();
      imagen = unidad.uImage;
      if (imagen == null) return;
      Transform panel = imagen.transform.Find("Escondido");
      if (panel != null)
      {
        panelOjo = panel.gameObject;
        if (panel.TryGetComponent(out Image fondo)) fondo.enabled = false;
        Transform ojo = panel.Find("Ojo");
        if (ojo != null && ojo.TryGetComponent(out Image icono)) icono.raycastTarget = false;
      }
    }

    bool visible = imagen != null && !unidad.EstaOcultoVisualmenteParaJugador();
    bool escondida = visible && unidad.ObtenerEstaEscondido() > 0 && unidad.HP_actual > 0;
    bool mostrarOjo = escondida && !sombreada;
    if (panelOjo != null && panelOjo.activeSelf != mostrarOjo)
      panelOjo.SetActive(mostrarOjo);

    if (visible)
      marcador.Actualizar(imagen, seleccion, escondida, sombreada, VinetaBatalla.MarcaProvocacion(unidad));
    else
      marcador.Limpiar();
  }

  private void Desvincular()
  {
    if (panelOjo != null) panelOjo.SetActive(false);
    panelOjo = null;
    imagen = null;
    marcador.Limpiar();
  }

  private void OnDisable()
  {
    seleccion = MarcadorSiluetaUnidad.Seleccion.Ninguna;
    sombreada = false;
    Desvincular();
  }
}

// Salud baja y congelación aún necesitan copiar la deformación de la ilustración.
public sealed class EspejoMallaUnidad : BaseMeshEffect
{
  public UnidadAnimacionIlustrada fuente;

  public override void ModifyMesh(VertexHelper vh)
  {
    if (fuente != null)
    {
      fuente.ModifyMesh(vh);
    }
  }
}
