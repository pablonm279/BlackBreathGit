using System.Collections.Generic;
using UnityEngine;

// Activa 6 (IDenClase 8): Ruptura. Tajo que ignora toda la Armadura y rompe placas (sistema de desgaste).
public class Ruptura : HabilidadAtaqueAlabarda
{
  int dificultadFortaleza = 11;
  int armaduraRota = 2;

  protected override bool UsaAtaquesEnLinea => true;
  protected override bool IgnoraArmaduraTotal => true;

  public override void Awake()
  {
    ConfigurarAtaqueBase("Ruptura");
    IDenClase = 8;
    costoAP = 4;
    esforzable = 2;
    tipoDanio = 1;
    XdDanio = 2;
    daniodX = 8;
    cooldownMax = 3;
    penetracionArmadura = 0;
    ActualizarParametrosPorNivel();
    imHab = AlabarderoComun.CargarIcono("Alabardero_Ruptura");
    ActualizarDescripcion();
  }

  protected override void ActualizarParametrosPorNivel()
  {
    dificultadFortaleza = NIVEL >= 2 ? 12 : 11;
    bonusDanioPlano = NIVEL >= 3 ? 3 : 0;
    bonusAtaque = NIVEL == 4 ? 2 : 0;
    armaduraRota = NIVEL == 5 ? 3 : 2;
    cooldownMax = 3;
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
  {
    ActualizarParametrosPorNivel();
    base.AplicarEfectosHabilidad(obj, tirada, nada);
  }

  protected override void ReproducirVfx(Unidad objetivo, int resultado, bool esSecundario)
  {
    AlabarderoVfx.Ruptura(scEstaUnidad, objetivo, resultado, esSecundario);
  }

  protected override void AlcanzarObjetivo(Unidad objetivo, int resultado, bool esSecundario)
  {
    if (objetivo == null || objetivo.HP_actual <= 0f) { return; }
    if (!objetivo.TiradaSalvacion(1, dificultadFortaleza)) { return; }

    AlabarderoVfx.ArmaduraRota(objetivo);

    for (int i = 0; i < armaduraRota; i++)
    {
      objetivo.ReducirArmaduraPorGolpeProtegido(1f);
    }
  }

  public override void ActualizarDescripcion()
  {
    ActualizarParametrosPorNivel();
    string danioTxt = TextoDanio(2, 8, bonusDanioPlano, TerminoDescripcionId.DanioCortante, AlabarderoComun.L("daño Cortante", "Slashing damage", "dano Cortante", "劈砍伤害"), "dano_cortante");
    List<LineaDescripcionNormalizada> filas = FilasAtaqueBase(danioTxt);
    string armadura = TerminoDescripcion(TerminoDescripcionId.Armadura, AlabarderoComun.L("Armadura", "Armor", "Armadura", "护甲"), "IconoArmadura");
    string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, AlabarderoComun.L("Fortaleza", "Fortitude", "Fortitude", "强韧"));
    filas.Add(FilaGrilla(EtiquetaGrilla.Penetracion, AlabarderoComun.L($"Ignora toda la {armadura}.", $"Ignores all {armadura}.", $"Ignora toda a {armadura}.", $"无视全部{armadura}。")));
    filas.Add(FilaGrilla(EtiquetaGrilla.Salvacion, $"{fortaleza} DC {dificultadFortaleza}"));
    filas.Add(FilaGrilla(EtiquetaGrilla.SalvacionFallida, AlabarderoComun.L($"Pierde {armaduraRota} de {armadura}.", $"Loses {armaduraRota} {armadura}.", $"Perde {armaduraRota} de {armadura}.", $"损失 {armaduraRota} 点{armadura}。")));
    filas.Add(HuecoGrilla());
    filas.Add(FilaEsfuerzoGrilla(esforzable));

    txtDescripcion = ConstruirDescripcionGrilla(
      NombreConNivel("Ruptura", "Rupture", "Ruptura", "破甲"),
      AlabarderoComun.L("Un tajo de arriba abajo que parte placas y cotas.", "A top-down cleave that splits plates and mail.", "Um talho de cima a baixo que parte placas e cotas.", "自上而下的劈斩，劈开甲片与锁子甲。"),
      filas,
      mostrarIconoMelee: true,
      proximaMejora: ProximaMejora(
        AlabarderoComun.L("II: +1 a la dificultad.", "II: +1 to the DC.", "II: +1 na dificuldade.", "II：难度 +1。"),
        AlabarderoComun.L("III: +3 de daño.", "III: +3 damage.", "III: +3 de dano.", "III：伤害 +3。"),
        AlabarderoComun.L("+2 Ataque.", "+2 Attack.", "+2 Ataque.", "攻击 +2。"),
        AlabarderoComun.L("Rompe 3 de Armadura.", "Breaks 3 Armor.", "Quebra 3 de Armadura.", "破坏 3 点护甲。")));
  }
}
