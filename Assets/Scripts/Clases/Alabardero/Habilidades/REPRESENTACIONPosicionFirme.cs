using System.Collections.Generic;
using UnityEngine;

// Pasiva: Posicion Firme (IDenClase 1). La aplica ClaseAlabardero al terminar el turno sin moverse.
public class REPRESENTACIONPosicionFirme : PasivaAlabardero
{
  public override void Awake()
  {
    ConfigurarPasiva("Posición Firme", 1, "Alabardero_PosicionFirme");
    ActualizarDescripcion();
  }

  public override void ActualizarDescripcion()
  {
    int nivel = Mathf.Max(1, NIVEL);
    int pct = ClaseAlabardero.PorcentajeReduccionFirme(nivel);
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    string valentia = TerminoDescripcion(TerminoDescripcionId.Valentia, AlabarderoComun.L("Valentía", "Valour", "Valentia", "勇气"));
    string efecto = AlabarderoComun.L($"-{pct}% daño cuerpo a cuerpo recibido", $"-{pct}% melee damage taken", $"-{pct}% de dano corpo a corpo recebido", $"受到的近战伤害 -{pct}%");
    if (nivel >= 3) { efecto += $", +1 {defensa}"; }

    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Activacion, AlabarderoComun.L("Termina su turno sin moverse.", "Ends their turn without moving.", "Termina o turno sem se mover.", "回合结束时未移动。")),
      FilaGrilla(EtiquetaGrilla.Efecto, efecto),
      FilaGrilla(EtiquetaGrilla.Termina, AlabarderoComun.L("Al inicio de su próximo turno.", "At the start of their next turn.", "No início do seu próximo turno.", "其下回合开始时。"))
    };
    if (nivel == 5)
    {
      filas.Add(FilaGrilla(EtiquetaGrilla.Bonificacion, AlabarderoComun.L($"+1 {valentia} al tomar la postura.", $"+1 {valentia} when taking the stance.", $"+1 {valentia} ao assumir a postura.", $"进入架势时 +1 {valentia}。")));
    }

    txtDescripcion = ConstruirDescripcionGrilla(
      TituloNivel(AlabarderoComun.L("Posición Firme", "Firm Stance", "Posição Firme", "稳固架势")),
      AlabarderoComun.L("Pasiva: un noble no retrocede; planta la alabarda y espera.", "Passive: a noble does not give ground; they plant the halberd and wait.", "Passiva: um nobre não recua; finca a alabarda e espera.", "被动：贵族绝不后退，立戟以待。"),
      filas,
      proximaMejora: ProximaMejoraPasiva(
        AlabarderoComun.L("II: -25% daño cuerpo a cuerpo.", "II: -25% melee damage.", "II: -25% de dano corpo a corpo.", "II：近战伤害 -25%。"),
        AlabarderoComun.L("III: +1 Defensa en la postura.", "III: +1 Defense in the stance.", "III: +1 Defesa na postura.", "III：架势中防御 +1。"),
        AlabarderoComun.L("-35% daño cuerpo a cuerpo y +1 Defensa.", "-35% melee damage and +1 Defense.", "-35% de dano corpo a corpo e +1 Defesa.", "近战伤害 -35%，防御 +1。"),
        AlabarderoComun.L("Como III y +1 Valentía al tomar la postura.", "As III and +1 Valour when taking the stance.", "Como III e +1 Valentia ao assumir a postura.", "同III，进入架势时 +1 勇气。")));
  }
}
