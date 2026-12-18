using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipConsumibleBatalla : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
  [SerializeField] private int slotConsumible = 1;
  private bool tooltipConsumibleVisible;

  public void ConfigurarSlot(int slot)
  {
    slotConsumible = slot;
  }

  public void OnPointerEnter(PointerEventData eventData)
  {
    Unidad unidad = BattleManager.Instance != null ? BattleManager.Instance.unidadActiva : null;
    if (unidad == null)
    {
      return;
    }

    Consumible consumible = slotConsumible == 1 ? unidad.ConsumibleA : unidad.ConsumibleB;
    if (consumible == null)
    {
      return;
    }

    string texto = ItemTooltipFormatter.ConstruirTooltipSoloEfectos(consumible);
    if (string.IsNullOrWhiteSpace(texto))
    {
      return;
    }

    string nombre = consumible.sNombreItem;
    if (TRADU.i != null && !string.IsNullOrWhiteSpace(nombre)) nombre = TRADU.i.Traducir(nombre);
    TooltipBatalla.Instance?.MostrarConsumible(this, nombre, texto);
    tooltipConsumibleVisible = true;
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    OcultarTooltipConsumible();
  }

  private void OnDisable()
  {
    OcultarTooltipConsumible();
  }

  private void OcultarTooltipConsumible()
  {
    if (!tooltipConsumibleVisible)
    {
      return;
    }

    TooltipBatalla.Instance?.OcultarDe(this);
    tooltipConsumibleVisible = false;
  }
}
