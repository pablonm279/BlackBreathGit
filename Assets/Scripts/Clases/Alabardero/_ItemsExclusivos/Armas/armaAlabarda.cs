using UnityEngine;

// Linea de armas Alabarda del Alabardero (IDClase 7), de Comun a Epico. Los datos de cada item viven en su
// prefab (los genera Editor/GenerarRecursosAlabardero.cs); habilidadAtaque = AtaqueAlabarda.
public class armaAlabarda : Arma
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

    AgregarStatsArmaaDescripcion();
  }
}
