using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Sequito de Herreros. Su interfaz (tienda, mejora de items y mantenimiento) se arma en HerreriaVentana;
// los objetos viejos del prefab quedan apagados. La mejora de armas civiles de las Milicias ya no existe.
public class SequitoHerreria : MonoBehaviour
{
   //Campos del prefab anterior (ya no se muestran)
   [SerializeField] TextMeshProUGUI txtDescrMejoraMilicia;
   [SerializeField] TextMeshProUGUI txtTierMilicia;
   [SerializeField] TextMeshProUGUI txtCostoMejoraMilicia;
   [SerializeField] GameObject btnMejorarMilicias;
   [SerializeField] TextMeshProUGUI txtDescrMantArma;
   [SerializeField] TextMeshProUGUI txtCostoMantArma;
   [SerializeField] TextMeshProUGUI txtDescrMantArmaduras;
   [SerializeField] TextMeshProUGUI txtCostoMantArmaduras;

   public void MantenerArmas()
   {
     HerreriaServicio.MantenerArmas();
   }

   public void MantenerArmaduras()
   {
     HerreriaServicio.MantenerArmaduras();
   }
}
