using UnityEngine;
using UnityEngine.EventSystems;

// Muestra la definicion de un termino del glosario (CatalogoTerminosJuego) al pasar el mouse por un elemento
// de UI (por ejemplo, el icono de Resistencia Magica del InfoChar). Reutiliza TerminoHoverPopup.
public class TooltipTerminoUI : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
  public string idTermino;

  public void OnPointerEnter(PointerEventData eventData)
  {
    Mostrar(eventData);
  }

  public void OnPointerMove(PointerEventData eventData)
  {
    Mostrar(eventData);
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    Ocultar();
  }

  private void OnDisable()
  {
    Ocultar();
  }

  private void Mostrar(PointerEventData eventData)
  {
    CatalogoTerminosJuego catalogo = CatalogoTerminosJuego.Instancia;
    TerminoJuegoDefinicion definicion = catalogo != null ? catalogo.ObtenerPorId(idTermino) : null;
    string descripcion = definicion != null ? definicion.ObtenerDescripcion() : null;
    if (string.IsNullOrEmpty(descripcion))
    {
      Ocultar();
      return;
    }

    TerminoHoverPopup.Instancia.Mostrar(descripcion, eventData.position);
  }

  private void Ocultar()
  {
    TerminoHoverPopup.Instancia.Ocultar();
  }
}
