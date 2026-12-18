using System.Collections.Generic;
using UnityEngine;

// Intrinseca: Alcance de alabarda (la logica vive en AlabarderoComun.CalcularAlcance).
public class REPRESENTACIONAlcanceDeAlabarda : PasivaAlabardero
{
  public override void Awake()
  {
    ConfigurarPasiva("Alcance de alabarda", 0, "Alabardero_AlcanceDeAlabarda");
    ActualizarDescripcion();
  }

  public override void ActualizarDescripcion()
  {
    txtDescripcion = ConstruirDescripcionGrilla(
      AlabarderoComun.L("Alcance de alabarda", "Halberd Reach", "Alcance de alabarda", "长戟距离"),
      AlabarderoComun.L("El asta larga alcanza al enemigo de atrás.", "The long haft reaches the enemy behind.", "A haste longa alcança o inimigo de trás.", "长柄能够触及后方的敌人。"),
      new List<LineaDescripcionNormalizada>
      {
        FilaGrilla(EtiquetaGrilla.Efecto, AlabarderoComun.L(
          "Sus ataques cuerpo a cuerpo también alcanzan la columna de atrás.",
          "Their melee attacks also reach the column behind.",
          "Seus ataques corpo a corpo também alcançam a coluna de trás.",
          "其近战攻击也能触及后方一列。"))
      });
  }
}
