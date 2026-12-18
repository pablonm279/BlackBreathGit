using UnityEngine;

// Actividad 22 - Alabardero: Costear Banquete. La resuelve AlabarderoCampania cada 24 h.
public class Actividad_CostearBanquete : Actividad
{
  void Awake()
  {
    IDActividad = AlabarderoCampania.ActividadCostearBanquete;
    desc = "Costear Banquete";
  }

  public override string ObtenerDescripcion(Personaje personaje = null)
  {
    int costo = CampaignManager.Instance != null ? AlabarderoCampania.CalcularCostoBanquete(CampaignManager.Instance) : 0;
    return AplicarColorDescripcionSuperior(AlabarderoComun.L(
      $"<color=#0cca74><b>Costear Banquete: </b></color><color=#d3d3d3><i>Paga de su bolsillo un banquete que nadie olvidará.</color></i>\n\nCada 24 h activas: consume {costo} suministros, +1 Energía a la caravana y +{AlabarderoCampania.EsperanzaBanquete} Esperanza.",
      $"<color=#0cca74><b>Pay for a Banquet: </b></color><color=#d3d3d3><i>He pays for a banquet no one will forget.</color></i>\n\nEvery 24 active hours: consumes {costo} supplies, +1 Energy to the caravan and +{AlabarderoCampania.EsperanzaBanquete} Hope.",
      $"<color=#0cca74><b>Custear Banquete: </b></color><color=#d3d3d3><i>Paga do próprio bolso um banquete inesquecível.</color></i>\n\nA cada 24 h ativas: consome {costo} suprimentos, +1 Energia à caravana e +{AlabarderoCampania.EsperanzaBanquete} Esperança.",
      $"<color=#0cca74><b>操办宴席: </b></color><color=#d3d3d3><i>自掏腰包办一场难忘的宴席。</color></i>\n\n每活跃 24 小时：消耗 {costo} 补给，车队精力 +1、希望 +{AlabarderoCampania.EsperanzaBanquete}。"));
  }
}
