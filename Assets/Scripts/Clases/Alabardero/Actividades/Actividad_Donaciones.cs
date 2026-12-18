using UnityEngine;

// Actividad 24 - Alabardero: Donaciones. La resuelve AlabarderoCampania cada 24 h.
public class Actividad_Donaciones : Actividad
{
  void Awake()
  {
    IDActividad = AlabarderoCampania.ActividadDonaciones;
    desc = "Donaciones";
  }

  public override string ObtenerDescripcion(Personaje personaje = null)
  {
    int dc = AlabarderoCampania.DificultadDonaciones;
    int oro = CampaignManager.Instance != null ? Mathf.Max(0, CampaignManager.Instance.GetEsperanzaActual() * 2) : 0;
    return AplicarColorDescripcionSuperior(AlabarderoComun.L(
      $"<color=#0cca74><b>Donaciones: </b></color><color=#d3d3d3><i>Abre la bolsa familiar en público.</color></i>\n\nCada 24 h activas: dona {oro} de Oro (Esperanza x2). Realiza una TS Mental DC {dc}; si falla, obtiene Moral Baja durante 24 h.",
      $"<color=#0cca74><b>Donations: </b></color><color=#d3d3d3><i>He opens the family purse in public.</color></i>\n\nEvery 24 active hours: donates {oro} Gold (Hope x2). He makes a Mental Save DC {dc}; on a failure, he gets Low Morale for 24 h.",
      $"<color=#0cca74><b>Doações: </b></color><color=#d3d3d3><i>Abre a bolsa da família em público.</color></i>\n\nA cada 24 h ativas: doa {oro} de Ouro (Esperança x2). Faz um Teste Mental CD {dc}; se falhar, fica com Moral Baixa durante 24 h.",
      $"<color=#0cca74><b>捐献: </b></color><color=#d3d3d3><i>当众打开家族钱袋。</color></i>\n\n每活跃 24 小时：捐出 {oro} 金币（希望 x2）。自身进行精神豁免 DC {dc}；失败则士气低落 24 小时。"));
  }
}
