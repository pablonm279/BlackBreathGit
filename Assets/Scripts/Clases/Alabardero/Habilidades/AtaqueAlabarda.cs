using System.Collections.Generic;
using UnityEngine;

// Ataque basico del arma Alabarda (habilidadAtaque del arma base del Alabardero).
// 3 AP, Fuerza, 1d8 + Fuerza perforante, ignora 1 de Armadura, Alcance de alabarda y Ataques en linea.
// Critico: efectos normales de critico perforante y ademas el Sangrado del critico cortante, en el mismo impacto.
public class AtaqueAlabarda : HabilidadAtaqueAlabarda
{
  protected override bool UsaAtaquesEnLinea => true;

  public override void Awake()
  {
    ConfigurarAtaqueBase("Alabardazo");
    costoAP = 3;
    esforzable = 1;
    cooldownMax = 0;
    bonusAtaque = 0;
    XdDanio = 1;
    daniodX = 8;
    tipoDanio = 2;
    criticoRangoHab = 0;
    penetracionArmadura = 1;

    imHab = AlabarderoComun.CargarIcono("Alabardero_Alabardazo");
    ActualizarDescripcion();
  }

  protected override void AplicarDanio(Unidad objetivo, float danio, bool critico, bool esSecundario)
  {
    base.AplicarDanio(objetivo, danio, critico, esSecundario);

    if (critico && objetivo != null)
    {
      // Sangrado del critico cortante (danio / 4), con el bonus de daño critico del atacante.
      float bonusCritico = scEstaUnidad != null ? Mathf.Max(0f, scEstaUnidad.mod_CriticoDañoBonus) : 0f;
      int stacks = (int)(danio * (100f + bonusCritico) / 100f / 4f);
      if (stacks > 0 && objetivo.HP_actual > 0f)
      {
        Estados.Aplicar_Sangrado(objetivo, stacks, scEstaUnidad);
      }
    }
  }

  public override void ActualizarDescripcion()
  {
    string danioTxt = TextoDanio(1, 8, 0, TerminoDescripcionId.DanioPerforante, AlabarderoComun.L("daño Perforante", "Piercing damage", "dano Perfurante", "穿刺伤害"), "dano_perforante");
    List<LineaDescripcionNormalizada> filas = FilasAtaqueBase(danioTxt);
    string sangrado = TerminoDescripcion(TerminoDescripcionId.Sangrado, AlabarderoComun.L("Sangrado", "Bleed", "Sangramento", "流血"));
    filas.Add(FilaGrilla(EtiquetaGrilla.Efecto, AlabarderoComun.L(
      $"El crítico también causa {sangrado}.",
      $"Crits also cause {sangrado}.",
      $"O crítico também causa {sangrado}.",
      $"暴击时还会造成{sangrado}。")));
    filas.Add(HuecoGrilla());
    filas.Add(FilaEsfuerzoGrilla(esforzable));

    txtDescripcion = ConstruirDescripcionGrilla(
      AlabarderoComun.L("Alabardazo", "Halberd Strike", "Golpe de Alabarda", "长戟击"),
      AlabarderoComun.L("Una estocada larga, con la punta y el filo de la alabarda.", "A long thrust with the halberd's point and blade.", "Uma estocada longa, com a ponta e o fio da alabarda.", "以长戟的尖端与刃口发出的一记长刺。"),
      filas,
      mostrarIconoMelee: true);
  }
}
