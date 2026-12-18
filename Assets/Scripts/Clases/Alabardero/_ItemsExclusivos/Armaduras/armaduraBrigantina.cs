using UnityEngine;

// Linea de armaduras Brigantina del Alabardero (IDClase 7): entre la Coraza y el Gambeson.
// Los datos de cada item viven en su prefab (los genera Editor/GenerarRecursosAlabardero.cs).
public class armaduraBrigantina : Armadura
{
  void Awake()
  {
    if (!ItemsAlabarderoTextos.Localizar(this))
    {
      string nmejora = nivelMejora > 0 ? "+" + nivelMejora : "";
      if (!string.IsNullOrEmpty(nmejora) && !string.IsNullOrEmpty(sNombreItem) && !sNombreItem.Contains(nmejora))
      {
        sNombreItem = sNombreItem + " " + nmejora;
      }
    }

    AgregarStatsArmaduraaDescripcion();
  }
}
