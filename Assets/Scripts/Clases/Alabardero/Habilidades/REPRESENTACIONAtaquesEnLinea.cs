using System.Collections.Generic;
using UnityEngine;

// Pasiva: Ataques en linea (IDenClase 2). Aplica al ataque basico y a Ruptura (HabilidadAtaqueAlabarda).
public class REPRESENTACIONAtaquesEnLinea : PasivaAlabardero
{
  public static int PenalizadorAtaque(int nivel)
  {
    switch (nivel)
    {
      case 3: return 1;
      case 4: return 1;
      case 5: return 0;
      default: return 2; // I y II
    }
  }

  public static int PenalizadorDanioPorcentaje(int nivel)
  {
    switch (nivel)
    {
      case 1: return 15;
      case 5: return 5;
      default: return 10; // II, III y IV a
    }
  }

  public static bool PermiteCritico(int nivel)
  {
    return nivel == 4;
  }

  public override void Awake()
  {
    ConfigurarPasiva("Ataques en línea", 2, "Alabardero_AtaquesEnLinea");
    ActualizarDescripcion();
  }

  public override void ActualizarDescripcion()
  {
    int nivel = Mathf.Max(1, NIVEL);
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string critico = TerminoDescripcion(TerminoDescripcionId.Critico, AlabarderoComun.L("crítico", "crit", "crítico", "暴击"));
    int penAtk = PenalizadorAtaque(nivel);
    int penDmg = PenalizadorDanioPorcentaje(nivel);
    string secundario = (penAtk > 0 ? $"-{penAtk} {ataque}, " : string.Empty) + AlabarderoComun.L($"-{penDmg}% daño", $"-{penDmg}% damage", $"-{penDmg}% de dano", $"伤害 -{penDmg}%");
    secundario += PermiteCritico(nivel)
      ? AlabarderoComun.L($", puede hacer {critico}", $", can {critico}", $", pode causar {critico}", $"，可以{critico}")
      : AlabarderoComun.L($", sin {critico}", $", no {critico}", $", sem {critico}", $"，不能{critico}");
    secundario += AlabarderoComun.L(" contra el objetivo secundario.", " against the secondary target.", " contra o alvo secundário.", "（对副目标）。");

    txtDescripcion = ConstruirDescripcionGrilla(
      TituloNivel(AlabarderoComun.L("Ataques en línea", "Line Attacks", "Ataques em linha", "连线攻击")),
      AlabarderoComun.L("Pasiva: un solo barrido atraviesa a dos enemigos alineados.", "Passive: a single sweep runs through two lined-up enemies.", "Passiva: um só golpe atravessa dois inimigos alinhados.", "被动：一记横扫贯穿两名成列的敌人。"),
      new List<LineaDescripcionNormalizada>
      {
        FilaGrilla(EtiquetaGrilla.Activacion, AlabarderoComun.L("Ataque básico o Ruptura.", "Basic attack or Rupture.", "Ataque básico ou Ruptura.", "基础攻击或破甲。")),
        FilaGrilla(EtiquetaGrilla.Objetivo, AlabarderoComun.L(
          "También golpea al enemigo de adelante o atrás, en la misma fila.",
          "Also hits the enemy in front or behind, in the same row.",
          "Também golpeia o inimigo da frente ou de trás, na mesma fileira.",
          "同时击中同一行前方或后方的敌人。")),
        FilaGrilla(EtiquetaGrilla.Efecto, secundario)
      },
      proximaMejora: ProximaMejoraPasiva(
        AlabarderoComun.L("II: secundario -10% daño.", "II: secondary -10% damage.", "II: secundário -10% de dano.", "II：副目标伤害 -10%。"),
        AlabarderoComun.L("III: secundario -1 Ataque.", "III: secondary -1 Attack.", "III: secundário -1 Ataque.", "III：副目标攻击 -1。"),
        AlabarderoComun.L("Como III y el secundario puede hacer crítico.", "As III and the secondary can crit.", "Como III e o secundário pode causar crítico.", "同III，副目标可以暴击。"),
        AlabarderoComun.L("Secundario sin penalizador de Ataque, -5% daño, sin crítico.", "Secondary without Attack penalty, -5% damage, no crit.", "Secundário sem penalidade de Ataque, -5% de dano, sem crítico.", "副目标无攻击惩罚，伤害 -5%，不能暴击。")));
  }
}
