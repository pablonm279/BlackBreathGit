using UnityEngine;

// Actividad 23 - Alabardero: Presuncion. Efecto al elegirla (btnActividad) y cada 24 h (AlabarderoCampania).
public class Actividad_Presuncion : Actividad
{
  void Awake()
  {
    IDActividad = AlabarderoCampania.ActividadPresuncion;
    desc = "Presunción";
  }

  public override string ObtenerDescripcion(Personaje personaje = null)
  {
    int dc = AlabarderoCampania.DificultadPresuncion;
    int pct = AlabarderoCampania.DanioPorcentajePresuncion;
    return AplicarColorDescripcionSuperior(AlabarderoComun.L(
      $"<color=#0cca74><b>Presunción: </b></color><color=#d3d3d3><i>Se asegura de que toda la caravana lo vea.</color></i>\n\nAl elegirla y cada 24 h activas: Moral Alta durante 24 h y +{pct}% Daño en el próximo combate. Sus compañeros realizan una TS Mental DC {dc}; quienes fallan obtienen Moral Baja durante 24 h.",
      $"<color=#0cca74><b>Swagger: </b></color><color=#d3d3d3><i>He makes sure the whole caravan sees him.</color></i>\n\nWhen chosen and every 24 active hours: High Morale for 24 h and +{pct}% Damage in the next battle. His companions make a Mental Save DC {dc}; those who fail get Low Morale for 24 h.",
      $"<color=#0cca74><b>Presunção: </b></color><color=#d3d3d3><i>Garante que toda a caravana o veja.</color></i>\n\nAo escolhê-la e a cada 24 h ativas: Moral Alta durante 24 h e +{pct}% de Dano no próximo combate. Seus companheiros fazem um Teste Mental CD {dc}; quem falhar fica com Moral Baixa durante 24 h.",
      $"<color=#0cca74><b>自负: </b></color><color=#d3d3d3><i>确保整支车队都看见他。</color></i>\n\n选择时及每活跃 24 小时：士气高昂 24 小时，下一场战斗伤害 +{pct}%。同伴进行精神豁免 DC {dc}；失败者士气低落 24 小时。"));
  }
}
