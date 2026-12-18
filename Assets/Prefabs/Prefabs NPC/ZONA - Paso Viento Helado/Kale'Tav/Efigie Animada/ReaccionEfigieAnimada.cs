using UnityEngine;

public class ReaccionEfigieAnimada : Reaccion
{
  internal const int TurnosMalaSuerte = 1;
  private Unidad causanteMortal;

  void Start()
  {
    TipoTrigger = 3;
    usos = 1;
    permanente = true;
    nombre = "Mala Suerte";
    scEstaUnidad = GetComponent<Unidad>();
    descripcion = DescripcionMuerte();
  }

  internal static string DescripcionMuerte()
  {
    return BitacoraTextos.T(
      "Reacción: al morir, quien da el golpe final recibe Mala Suerte durante 1 turno.",
      "Reaction: when destroyed, whoever dealt the final blow gains Bad Luck for 1 turn.",
      "Reação: ao morrer, quem deu o golpe final recebe Má Sorte por 1 turno.",
      "反应：被摧毁时，造成最后一击的单位获得坏运气，持续 1 回合。");
  }

  internal void RegistrarCausanteMortal(Unidad causante)
  {
    causanteMortal = causante;
  }

  public override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
  {
    if (usos <= 0 || uTriggerer == null || uTriggerer != scEstaUnidad || uTriggerer.HP_actual >= 1f) return;

    // Consume la reaccion antes de aplicar el estado. No atribuir una muerte sin fuente al turno activo.
    usos = 0;
    Unidad causante = causanteMortal;
    causanteMortal = null;
    if (causante == null || causante == scEstaUnidad || causante.HP_actual < 1f || !causante.gameObject.activeInHierarchy)
      return;

    AudioCombateVariado.Sonar("AudioNPC/Acciones/Perdicion", .54f, .22f);
    SecuenciaNPC.De(uTriggerer)?.Lanzar("Caida");
    SuerteCombate.Aplicar(causante, scEstaUnidad, false, TurnosMalaSuerte, garantizarTurnoCompleto: true);
  }
}
