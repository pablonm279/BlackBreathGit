using System.Collections.Generic;
using UnityEngine;

// Intrinseca: Arma pesada (la logica vive en ClaseAlabardero.NotificarMovimientoVoluntario).
public class REPRESENTACIONArmaPesada : PasivaAlabardero
{
  protected override bool EsDebilidad => true; // titulo rojo, como Armadura Limitante del Caballero

  public override void Awake()
  {
    ConfigurarPasiva("Arma pesada", 0, "Alabardero_ArmaPesada");
    ActualizarDescripcion();
  }

  public override void ActualizarDescripcion()
  {
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    txtDescripcion = ConstruirDescripcionGrilla(
      AlabarderoComun.L("Arma pesada", "Heavy Weapon", "Arma pesada", "沉重武器"),
      AlabarderoComun.L("La alabarda no se maneja bien a la carrera.", "The halberd is awkward on the move.", "A alabarda não se maneja bem em movimento.", "移动中难以挥舞长戟。"),
      new List<LineaDescripcionNormalizada>
      {
        FilaGrilla(EtiquetaGrilla.Activacion, AlabarderoComun.L("Se mueve voluntariamente.", "Moves voluntarily.", "Move-se voluntariamente.", "主动移动。")),
        FilaGrilla(EtiquetaGrilla.Efecto, $"-2 {ataque}, -1 {defensa}"),
        FilaGrilla(EtiquetaGrilla.Termina, AlabarderoComun.L("Al inicio de su próximo turno. No se acumula.", "At the start of their next turn. Does not stack.", "No início do seu próximo turno. Não acumula.", "其下回合开始时。不可叠加。"))
      });
  }
}
