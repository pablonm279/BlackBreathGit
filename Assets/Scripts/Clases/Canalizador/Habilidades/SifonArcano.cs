using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class SifonArcano : Habilidad
{
      public const int DificultadSalvacionMentalBase = 12;

      public static int ObtenerBonusDanioBase(int nivel)
    {
      return nivel > 1 ? 5 : 4;
    }
   
      public override void  Awake()
    {
      nombre = "Sifón Arcano";
      IDenClase = 7;
      costoAP = 3;
      costoPM = 1;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = false;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      cooldownMax = 5;
      bAfectaObstaculos = false;

      imHab = Resources.Load<Sprite>("imHab/Canalizador_SifonArcano");
      ActualizarDescripcion();
     
  }
  public override void ActualizarDescripcion()
  {
    var statsUI = ObtenerStatsDescripcionUI();
    int poderActual = statsUI.Poder;
    int duracionTurnos = NIVEL == 5 ? 4 : 3;
    int bonusDanioBase = ObtenerBonusDanioBase(NIVEL);
    string rangoDanioEs = FormatearRangoDados(1, 10, bonusDanioBase);

    string tituloEs = "Sifon Arcano I";
    string tituloEn = "Arcane Siphon I";
    if (NIVEL == 2) { tituloEs = "Sifon Arcano II"; tituloEn = "Arcane Siphon II"; }
    if (NIVEL == 3) { tituloEs = "Sifon Arcano III"; tituloEn = "Arcane Siphon III"; }
    if (NIVEL == 4) { tituloEs = "Sifon Arcano IV a"; tituloEn = "Arcane Siphon IV a"; }
    if (NIVEL == 5) { tituloEs = "Sifon Arcano IV b"; tituloEn = "Arcane Siphon IV b"; }

    string lineaDanioEs = bonusDanioBase > 0
      ? $"<b>Daño por turno:</b> ({rangoDanioEs}) x (1 + Residuos Energeticos) | <b>Tipo:</b> Arcano"
      : "<b>Daño por turno:</b> 1-10 x (1 + Residuos Energeticos) | <b>Tipo:</b> Arcano";
    string lineaDanioEn = bonusDanioBase > 0
      ? $"<b>Turn Damage:</b> (1d10 + {bonusDanioBase}) x (1 + Energy Residues) | <b>Type:</b> Arcane"
      : "<b>Turn Damage:</b> 1d10 x (1 + Energy Residues) | <b>Type:</b> Arcane";

    bool esInglesFormato = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortuguesFormato = TRADU.i != null && TRADU.i.nIdioma == 3;
    string tituloPtFormato = "Sifao Arcano I";
    if (NIVEL == 2) { tituloPtFormato = "Sifao Arcano II"; }
    if (NIVEL == 3) { tituloPtFormato = "Sifao Arcano III"; }
    if (NIVEL == 4) { tituloPtFormato = "Sifao Arcano IV a"; }
    if (NIVEL == 5) { tituloPtFormato = "Sifao Arcano IV b"; }
    if (esInglesFormato)
    {
      string salvacionMental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "Mental", "ic_mental");
      string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Power ({poderActual})");
      string sifon = TerminoDescripcion(TerminoDescripcionId.SifonArcano, "Arcane Siphon");
      string residuos = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, "Energy Residues", "Estado_acumularenergia");
      string danioArcano = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "Arcane damage", "dano_arcano");
      string apMax = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "Max AP", "ap");
      string energia = TerminoDescripcion(TerminoDescripcionId.Energia, "Energy tier");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "+1 base turn damage."; }
        else if (NIVEL == 2) { proximaMejora = "Unlocks the IV upgrade path; no direct mechanical change."; }
        else if (NIVEL == 3) { proximaMejora = "Option A: no implemented change.\nOption B: +1 turn duration."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaIngles(
        tituloEn,
        "Links one enemy to an Arcane siphon whose damage scales with Energy Residues.",
        new[]
        {
          LineaDescripcion("Target", "1 enemy"),
          LineaDescripcion("Effect", "The target makes a save."),
          LineaDescripcion("Save", $"{salvacionMental} vs DC {DificultadSalvacionMentalBase} + {poder}.", 1),
          LineaDescripcion("Failed save", $"Applies {sifon} for {duracionTurnos} turns.", 1),
          LineaDescripcion("Turn damage", $"Suffers {rangoDanioEs} x (1 + number of {residuos} on the battlefield) as {danioArcano}.", 1),
          LineaDescripcion("On kill", $"The Channeler gains +1 {apMax} and +10% Damage for the rest of the battle; gains +1 {energia}."),
          LineaDescripcion("Effort", $"Up to {esforzable} AP.")
        },
        proximaMejora);
      return;
    }
    if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      string tituloZh = "奥术汲取 I";
      if (NIVEL == 2) { tituloZh = "奥术汲取 II"; }
      if (NIVEL == 3) { tituloZh = "奥术汲取 III"; }
      if (NIVEL == 4) { tituloZh = "奥术汲取 IV a"; }
      if (NIVEL == 5) { tituloZh = "奥术汲取 IV b"; }

      string salvacionMentalZh = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "心智豁免", "ic_mental");
      string poderZh = TerminoDescripcion(TerminoDescripcionId.Poder, $"威力（{poderActual}）");
      string sifonZh = TerminoDescripcion(TerminoDescripcionId.SifonArcano, "奥术汲取");
      string residuosZh = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, "能量残留", "Estado_acumularenergia");
      string danioArcanoZh = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "奥术伤害", "dano_arcano");
      string apMaxZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "最大行动点", "ap");
      string energiaZh = TerminoDescripcion(TerminoDescripcionId.Energia, "能量等级");
      string proximaMejoraZh = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejoraZh = "每回合基础伤害 +1。"; }
        else if (NIVEL == 2) { proximaMejoraZh = "解锁 IV 级升级路线，无直接机制变化。"; }
        else if (NIVEL == 3) { proximaMejoraZh = "选项A：无实装变化。\n选项B：持续时间 +1 回合。"; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloZh,
        $"将一名敌人与一道奥术汲取相连，其伤害随{residuosZh}的数量提升。",
        new[]
        {
          LineaDescripcion("目标", "1 名敌人"),
          LineaDescripcion("效果", "目标进行一次豁免。"),
          LineaDescripcion("豁免", $"{salvacionMentalZh}，对抗难度 {DificultadSalvacionMentalBase} + {poderZh}。", 1),
          LineaDescripcion("豁免失败", $"施加{sifonZh}，持续 {duracionTurnos} 回合。", 1),
          LineaDescripcion("每回合伤害", $"受到 {rangoDanioEs} × （1 + 战场上{residuosZh}的数量）点{danioArcanoZh}。", 1),
          LineaDescripcion("击杀时", $"引导者获得 +1 {apMaxZh}，且在本场战斗剩余时间内 +10% 伤害；获得 +1 {energiaZh}。"),
          LineaDescripcion("耗力", $"最多 {esforzable} 点行动点。")
        },
        proximaMejoraZh);
      return;
    }
    {
      bool pt = esPortuguesFormato;
      string salvacionMental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, pt ? "Mental" : "Mental", "ic_mental");
      string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
      string sifon = TerminoDescripcion(TerminoDescripcionId.SifonArcano, pt ? "Sifão Arcano" : "Sifón Arcano");
      string residuos = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, pt ? "Resíduos Energéticos" : "Residuos Energéticos", "Estado_acumularenergia");
      string danioArcano = TerminoDescripcion(TerminoDescripcionId.DanioArcano, pt ? "dano Arcano" : "daño Arcano", "dano_arcano");
      string apMax = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP Máx.", "ap");
      string energia = TerminoDescripcion(TerminoDescripcionId.Energia, pt ? "nível de Energia" : "nivel de Energía");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = pt ? "+1 de dano base por turno." : "+1 de daño base por turno."; }
        else if (NIVEL == 2) { proximaMejora = pt ? "Desbloqueia o caminho de melhorias IV; sem mudança mecânica direta." : "Desbloquea la rama de mejoras IV; sin cambio mecánico directo."; }
        else if (NIVEL == 3) { proximaMejora = pt ? "Opção A: sem mudança implementada.\nOpção B: +1 turno de duração." : "Opción A: sin cambio implementado.\nOpción B: +1 turno de duración."; }
      }
      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        pt ? tituloPtFormato : tituloEs,
        pt ? "Vincula um inimigo a um sifão Arcano cujo dano escala com os Resíduos Energéticos." : "Vincula a un enemigo con un sifón Arcano cuyo daño escala con los Residuos Energéticos.",
        new[]
        {
          LineaDescripcion(pt ? "Alvo" : "Objetivo", pt ? "1 inimigo" : "1 enemigo"),
          LineaDescripcion(pt ? "Efeito" : "Efecto", pt ? "O alvo faz um salvamento." : "El objetivo hace una salvación."),
          LineaDescripcion(pt ? "Salvamento" : "Salvación", $"{salvacionMental} vs CD {DificultadSalvacionMentalBase} + {poder}.", 1),
          LineaDescripcion(pt ? "Falha no salvamento" : "Salvación fallida", $"{(pt ? "Aplica" : "Aplica")} {sifon} {(pt ? "por" : "durante")} {duracionTurnos} turnos.", 1),
          LineaDescripcion(pt ? "Dano por turno" : "Daño por turno", $"{(pt ? "Sofre" : "Sufre")} {rangoDanioEs} x (1 + {(pt ? "quantidade de" : "cantidad de")} {residuos} {(pt ? "no campo de batalha" : "en el campo de batalla")}) como {danioArcano}.", 1),
          LineaDescripcion(pt ? "Ao matar" : "Al matar", $"{(pt ? "O Canalizador recebe" : "El Canalizador obtiene")} +1 {apMax} {(pt ? "e" : "y")} +10% {(pt ? "de Dano" : "de Daño")} {(pt ? "pelo resto da batalha" : "durante el resto de la batalla")}; {(pt ? "recebe" : "obtiene")} +1 {energia}."),
          LineaDescripcion(pt ? "Esforço" : "Esfuerzo", $"{(pt ? "Até" : "Hasta")} {esforzable} AP.")
        },
        proximaMejora);
      return;
    }
    string colorEncabezado = "#44d3ec";
    string colorValor = "#ffffff";
    string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
    string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
    string iconoDebuff = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_debuff\"></voffset></size><space=-0.35em>";
    string iconoBuff = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_buff\"></voffset></size><space=-0.35em>";
    string iconoEnergia = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_acumularenergia\"></voffset></size><space=-0.35em>";
    string costoSuperior = cooldownMax > 0
      ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
      : $"{costoAP} {iconoAP}";
    string tituloFormato = esInglesFormato ? tituloEn : esPortuguesFormato ? tituloPtFormato : tituloEs;
    string subtituloFormato = esInglesFormato
      ? "Applies a turn-damage siphon if the target fails a Mental save; damage scales with Energy Residues."
      : esPortuguesFormato
        ? "Aplica dano por turno se o alvo falhar na resistencia Mental; o dano escala com Residuos Energeticos."
        : "Aplica daño por turno si el objetivo falla TS Mental; el daño escala con Residuos Energeticos.";
    string cuerpoFormato = "";
    if (esInglesFormato)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Ranged debuff (5 range)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>1 enemy on the opposite side</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Mental vs DC {DificultadSalvacionMentalBase} + Power ({poderActual})</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Effect:</b></color> <color={colorValor}>{iconoDebuff} Applies Arcane Siphon for {duracionTurnos} turns on failed save</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Turn damage:</b></color> <color={colorValor}>{rangoDanioEs} x (1 + {iconoEnergia} Energy Residues). Type: Arcane</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>On kill:</b></color> <color={colorValor}>{iconoBuff} +1 permanent Max AP, +10% Damage, {iconoEnergia} +1 Energy</color>";
    }
    else if (esPortuguesFormato)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Debuff a distancia (5 alcance)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>1 inimigo no lado oposto</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Resistencia:</b></color> <color={colorValor}>Mental vs CD {DificultadSalvacionMentalBase} + Poder ({poderActual})</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Efeito:</b></color> <color={colorValor}>{iconoDebuff} Aplica Sifao Arcano por {duracionTurnos} turnos se falhar</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Dano por turno:</b></color> <color={colorValor}>{rangoDanioEs} x (1 + {iconoEnergia} Residuos Energeticos). Tipo: Arcano</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Ao matar:</b></color> <color={colorValor}>{iconoBuff} +1 AP Max permanente, +10% Dano, {iconoEnergia} +1 Energia</color>";
    }
    else
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Debuff a distancia (5 alcance)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>1 enemigo del lado opuesto</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Mental vs DC {DificultadSalvacionMentalBase} + Poder ({poderActual})</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Efecto:</b></color> <color={colorValor}>{iconoDebuff} Aplica Sifon Arcano por {duracionTurnos} turnos si falla</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Daño por turno:</b></color> <color={colorValor}>{rangoDanioEs} x (1 + {iconoEnergia} Residuos Energeticos). Tipo: Arcano</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Al matar:</b></color> <color={colorValor}>{iconoBuff} +1 AP Max permanente, +10% Daño, {iconoEnergia} +1 Energía</color>";
    }

    txtDescripcion =
      $"<size=115%><color=#5dade2><b>{tituloFormato}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
      $"<color=#8f8f8f><i>{subtituloFormato}</i></color>\n\n" +
      "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
      cuerpoFormato;

    if (EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0)
    {
      if (esInglesFormato)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 base turn damage.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: unlocks IV upgrade path.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A or B (IV upgrades).</color>"; }
      }
      else if (esPortuguesFormato)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +1 no dano base por turno.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: desbloqueia melhorias IV.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A ou Opcao B (melhorias IV).</color>"; }
      }
      else
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 al daño base por turno.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: desbloquea mejoras IV.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A u Opción B (mejoras IV).</color>"; }
      }
    }
    if (!string.IsNullOrEmpty(txtDescripcion))
    {
      return;
    }

    if (TRADU.i != null && TRADU.i.nIdioma == 2)
    {
      string cuerpo = "";
      cuerpo += "<b>Type:</b> Ranged (5 range)\n";
      cuerpo += "<b>Target:</b> 1 enemy unit on the opposite side\n";
      cuerpo += $"<b>Save:</b> Mental. Target rolls 1d20 + Mental vs DC {DificultadSalvacionMentalBase} + Power ({poderActual})\n";
      cuerpo += $"<b>Effect:</b> Applies Arcane Siphon for {duracionTurnos} turns on failed save\n";
      cuerpo += lineaDanioEn + "\n";
      cuerpo += "<b>On kill by this effect:</b> +1 permanent AP max, +10% Damage and +1 Energy";

      string costos = $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM} ";

      txtDescripcion = ConstruirDescripcionEstandar(
        tituloEn,
        "Marks the target with an unstable link that drains vitality over time if it fails a Mental save, amplified by Energy Residues.",
        cuerpo,
        costos,
        "#5dade2");

      if (EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 base turn damage.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: unlocks IV upgrade path.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A or B (IV upgrades).</color>"; }
      }
      return;
    }
    if (TRADU.i != null && TRADU.i.nIdioma == 3)
    {
      string corpo = "";
      corpo += "<b>Tipo:</b> Distancia (5 alcance)\n";
      corpo += "<b>Alvo:</b> 1 unidade inimiga do lado oposto\n";
      corpo += $"<b>Resistencia:</b> Mental. O alvo rola 1d20 + Mental vs CD {DificultadSalvacionMentalBase} + Poder ({poderActual})\n";
      corpo += $"<b>Efeito:</b> aplica Sifao Arcano por {duracionTurnos} turnos se falhar\n";
      corpo += (bonusDanioBase > 0
        ? $"<b>Dano por turno:</b> (1d10 + {bonusDanioBase}) x (1 + Residuos Energeticos) | <b>Tipo:</b> Arcano"
        : "<b>Dano por turno:</b> 1d10 x (1 + Residuos Energeticos) | <b>Tipo:</b> Arcano");
      corpo += "\n";
      corpo += "<b>Se matar com este efeito:</b> +1 AP max permanente, +10% Dano e +1 Energia";

      string costos = $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM} ";

      txtDescripcion = ConstruirDescripcionEstandar(
        "Sifao Arcano",
        "Marca o alvo com um vinculo instavel que drena vitalidade por turnos se falhar na resistencia Mental, amplificado por Residuos Energeticos.",
        corpo,
        costos,
        "#5dade2");

      if (EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +1 no dano base por turno.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: desbloqueia melhorias IV.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A ou Opcao B (melhorias IV).</color>"; }
      }
      return;
    }

    {
      string cuerpo = "";
      cuerpo += "<b>Tipo:</b> Rango (5 alcance)\n";
      cuerpo += "<b>Objetivo:</b> 1 unidad enemiga del lado opuesto\n";
      cuerpo += $"<b>TS:</b> Mental. El objetivo tira 1d20 + Mental vs DC {DificultadSalvacionMentalBase} + Poder ({poderActual})\n";
      cuerpo += $"<b>Efecto:</b> aplica Sifon Arcano por {duracionTurnos} turnos si falla\n";
      cuerpo += lineaDanioEs + "\n";
      cuerpo += "<b>Si mata con este efecto:</b> +1 AP max permanente, +10% Daño y +1 Energía";

      string costos = $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM} ";

      txtDescripcion = ConstruirDescripcionEstandar(
        tituloEs,
        "Marca al objetivo con un vinculo inestable que drena vitalidad por turnos si falla TS Mental, amplificado por Residuos Energeticos.",
        cuerpo,
        costos,
        "#5dade2");

      if (EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 al daño base por turno.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: desbloquea mejoras IV.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A u Opción B (mejoras IV).</color>"; }
      }
    }
  }
    Casilla Origen;
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

        
    }
    
    

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
    {

    if (obj is Unidad uni) //Acá van los efectos a Unidades.
    {
      bool sifonado = uni.TiradaSalvacion(3, ObtenerDificultadSalvacionMental());
      if (!sifonado) { CanalizadorVfx.Pulso(uni, 0.58f, resistido: true); }
      if (sifonado)
      {
        //Agrega la reacción 
        ReaccionSifonArcano reaccion = new ReaccionSifonArcano();
        reaccion.variableUnidad = scEstaUnidad;
        reaccion.NIVEL = NIVEL;
        reaccion.nombre = "Sifón Arcano";
        reaccion.variableUnidad = scEstaUnidad;
        ComponentCopier.CopyComponent(reaccion, uni.gameObject);
        ReproducirSonidoSifon(uni.gameObject);
        CanalizadorVfx.Pulso(uni);
      }

    }
     
    }

  protected override float? CalcularProbabilidadEspecialSobreObjetivo(Unidad objetivo)
  {
    if (objetivo == null || scEstaUnidad == null)
    {
      return null;
    }

    return CalcularProbabilidadFallarTS(objetivo.mod_TSMental, ObtenerDificultadSalvacionMental());
  }

  protected override string ObtenerTextoProbabilidadSobreObjetivo(Unidad objetivo, float probabilidad)
  {
    return FormatearTextoProbabilidadExito(probabilidad);
  }

  private int ObtenerDificultadSalvacionMental()
  {
    return DificultadSalvacionMentalBase + Mathf.RoundToInt(scEstaUnidad != null ? scEstaUnidad.mod_CarPoder : 0);
  }
    
  private void ReproducirSonidoSifon(GameObject objetivo)
  {
    GameObject prefab = Resources.Load<GameObject>("VFX/VFX_SifonArcano");
    if (prefab != null)
    {
      GameObject vfx = AudioClases.Visual(prefab, objetivo.transform.position, objetivo.transform.rotation, objetivo.transform);
      VFXSoloSonido.OcultarVisuales(vfx);
    }
  }

    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
     
      lObjetivosPosibles.Clear();
    
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasLadoOpuesto();
    
    
      foreach(Casilla c in lCasillasafectadas)
      {
        c.ActivarCapaColorRojo();
        
        if(c.Presente == null)
        {
            continue;
        }
       
        if(!bAfectaObstaculos) //Si no afecta obstaculos se descarta la casilla si no hay unidad, si afecta obstaculo se descarta si tampoco hay obstaculo
        {
           if(c.Presente.GetComponent<Unidad>() == null)
           {
            continue;
           }

        if (c.Presente.GetComponent<Unidad>() != null)
        {
          c.ActivarCapaColorRojo();
          lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());
         
        }
          

        }
        else
        {
           if(c.Presente.GetComponent<Unidad>() == null && c.Presente.GetComponent<Obstaculo>() == null)
           {
            continue;
           }

           if(c.Presente.GetComponent<Unidad>() != null)
           {
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());;
           }

           if(c.Presente.GetComponent<Obstaculo>() != null)
           {
             lObstaculosPosibles.Add(c.Presente.GetComponent<Obstaculo>());;
           }

        }

      }
    

      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);

      foreach(Unidad uni in BattleManager.Instance.lUnidadesPosiblesHabilidadActiva)
      {
      }

      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
       
    
        



      
         
    }

   
 
}
