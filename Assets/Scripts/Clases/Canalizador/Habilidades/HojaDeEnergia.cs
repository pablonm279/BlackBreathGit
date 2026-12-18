using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;
using System.Data.Common;

public class HojaDeEnergia : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano

   
     public override void  Awake()
    {
      nombre = "Hoja de Energía";
      IDenClase = 5;
      costoAP = 3;
      costoPM = 1;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = true;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = true;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      cooldownMax = 3;
      bAfectaObstaculos = true;
       tipoPorcentaje = 1;
      targetEspecial = 3;
      if (NIVEL == 4) { targetEspecial = 4;}

      bonusAtaque = 3;
      if(NIVEL > 2){bonusAtaque += 1;}
      XdDanio = 2;
      daniodX = 6; //2d6
      tipoDanio = 10; //Verdadero
      criticoRangoHab = 0;

      imHab = Resources.Load<Sprite>("imHab/Canalizador_HojaDeEnergia");
      
      
    }

  public override void ActualizarDescripcion()
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
    bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
    var statsUI = ObtenerStatsDescripcionUI();

    int fuerzaActual = statsUI.Fuerza;
    int ataqueActual = statsUI.Ataque;
    int criticoMin = Mathf.Clamp(19 - statsUI.CriticoRango, 2, 20);
    int bonusAtaqueNivel = NIVEL > 2 ? 0 : -1;
    int bonusDanioNivel = NIVEL > 1 ? 2 : 0;
    int ancho = NIVEL == 4 ? 3 : 2;
    int sangrado = NIVEL == 5 ? 3 : 2;
    int reduccionRes = NIVEL == 5 ? 5 : 3;
    string lineaSalvacionEs = ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Fortaleza, 12);
    string lineaSalvacionEn = ConstruirLineaSalvacion(true, TipoSalvacionDescripcion.Fortaleza, 12);

    string tituloEs = "Hoja Energetica I";
    string tituloEn = "Energy Blade I";
    string tituloPt = "Lamina Energetica I";
    string tituloZh = "能量之刃 I";
    if (NIVEL == 2) { tituloEs = "Hoja Energetica II"; tituloEn = "Energy Blade II"; }
    if (NIVEL == 3) { tituloEs = "Hoja Energetica III"; tituloEn = "Energy Blade III"; }
    if (NIVEL == 4) { tituloEs = "Hoja Energetica IV a"; tituloEn = "Energy Blade IV a"; }
    if (NIVEL == 5) { tituloEs = "Hoja Energetica IV b"; tituloEn = "Energy Blade IV b"; }
    if (NIVEL == 2) { tituloPt = "Lamina Energetica II"; }
    if (NIVEL == 3) { tituloPt = "Lamina Energetica III"; }
    if (NIVEL == 4) { tituloPt = "Lamina Energetica IV a"; }
    if (NIVEL == 5) { tituloPt = "Lamina Energetica IV b"; }
    if (NIVEL == 2) { tituloZh = "能量之刃 II"; }
    if (NIVEL == 3) { tituloZh = "能量之刃 III"; }
    if (NIVEL == 4) { tituloZh = "能量之刃 IV a"; }
    if (NIVEL == 5) { tituloZh = "能量之刃 IV b"; }

    string bonusAtaqueEs = bonusAtaqueNivel >= 0 ? $" + {bonusAtaqueNivel}" : $" - {Mathf.Abs(bonusAtaqueNivel)}";
    string bonusAtaqueEn = bonusAtaqueNivel >= 0 ? $" + {bonusAtaqueNivel}" : $" - {Mathf.Abs(bonusAtaqueNivel)}";
    string rangoDanioEs = FormatearRangoDados(2, 6, bonusDanioNivel);
    int criticoPorcentajeNormalizado = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
    string bonusTirada = FormatoModificadorDescripcion(ataqueActual) + FormatoModificadorDescripcion(bonusAtaqueNivel);

    if (esIngles)
    {
      string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Strength ({fuerzaActual})");
      string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
      string danioVerdadero = TerminoDescripcion(TerminoDescripcionId.DanioVerdadero, "True damage");
      string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
      string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortitude", "ic_fortaleza");
      string sangradoTermino = TerminoDescripcion(TerminoDescripcionId.Sangrado, "Bleed", "Estado_sangrano");
      string resistencias = TerminoDescripcion(TerminoDescripcionId.Resistencias, "all Resistances", "Estado_resreducidas");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "+2 damage."; }
        else if (NIVEL == 2) { proximaMejora = "Removes the -1 Attack Roll penalty."; }
        else if (NIVEL == 3) { proximaMejora = "Option A: +1 area width.\nOption B: +1 Bleed and -10% additional Resistances."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaIngles(
        tituloEn,
        "Sweeps a condensed energy blade across the front line.",
        new[]
        {
          LineaDescripcion("Target", $"{ancho}-wide frontal area"),
          LineaDescripcion("Effect", $"On hit, deals {rangoDanioEs} + {fuerza} as {danioVerdadero}."),
          LineaDescripcion("Attack Roll", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. Fumble: 5%. {critico}: {criticoPorcentajeNormalizado}%."),
          LineaDescripcion("Save", $"{fortaleza} vs DC 12.", 1),
          LineaDescripcion("Failed save", $"Gains {sangrado} {sangradoTermino}; -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% to {resistencias}.", 1),
          LineaDescripcion("Effort", $"Up to {esforzable} AP.")
        },
        proximaMejora,
        mostrarIconoMelee: true);
      return;
    }

    if (esChino)
    {
      string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"力量（{fuerzaActual}）");
      string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
      string danioVerdaderoZh = TerminoDescripcion(TerminoDescripcionId.DanioVerdadero, "真实伤害");
      string criticoZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
      string fortalezaZh = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "坚韧", "ic_fortaleza");
      string sangradoTerminoZh = TerminoDescripcion(TerminoDescripcionId.Sangrado, "流血", "Estado_sangrano");
      string resistenciasZh = TerminoDescripcion(TerminoDescripcionId.Resistencias, "所有抗性", "Estado_resreducidas");
      string proximaMejoraZh = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejoraZh = "伤害 +2。"; }
        else if (NIVEL == 2) { proximaMejoraZh = "移除攻击检定 -1 的惩罚。"; }
        else if (NIVEL == 3) { proximaMejoraZh = "选项A：区域宽度 +1。\n选项B：流血 +1，额外抗性 -10%。"; }
      }
      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloZh,
        "挥动一柄凝聚的能量之刃横扫正面。",
        new[]
        {
          LineaDescripcion("目标", $"{ancho} 格宽的正面区域"),
          LineaDescripcion("效果", $"命中时造成 {rangoDanioEs} + {fuerzaZh} 点{danioVerdaderoZh}。"),
          LineaDescripcion("攻击检定", $"1d20 + {fuerzaZh}{bonusTirada}，对抗{defensaZh}。大失败：5%。{criticoZh}：{criticoPorcentajeNormalizado}%。"),
          LineaDescripcion("豁免", $"{fortalezaZh} 豁免，对抗难度 12。", 1),
          LineaDescripcion("豁免失败", $"叠加 {sangrado} 层{sangradoTerminoZh}；{resistenciasZh} -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}%。", 1),
          LineaDescripcion("努力施为", $"最多消耗 {esforzable} 点行动点。")
        },
        proximaMejoraZh,
        mostrarIconoMelee: true);
      return;
    }

    {
      bool pt = esPortugues;
      string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"{(pt ? "Força" : "Fuerza")} ({fuerzaActual})");
      string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, pt ? "Defesa" : "Defensa", "IconoDefensa");
      string danioVerdadero = TerminoDescripcion(TerminoDescripcionId.DanioVerdadero, pt ? "dano Verdadeiro" : "daño Verdadero");
      string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
      string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, pt ? "Fortitude" : "Fortaleza", "ic_fortaleza");
      string sangradoTermino = TerminoDescripcion(TerminoDescripcionId.Sangrado, pt ? "Sangramento" : "Sangrado", "Estado_sangrano");
      string resistencias = TerminoDescripcion(TerminoDescripcionId.Resistencias, pt ? "todas as Resistências" : "todas las Resistencias", "Estado_resreducidas");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = pt ? "+2 de dano." : "+2 de daño."; }
        else if (NIVEL == 2) { proximaMejora = pt ? "Remove a penalidade de -1 na Rolagem de ataque." : "Elimina la penalización de -1 a la Tirada de ataque."; }
        else if (NIVEL == 3) { proximaMejora = pt ? "Opção A: +1 de largura da área.\nOpção B: +1 Sangramento e -10% adicionais às Resistências." : "Opción A: +1 al ancho del área.\nOpción B: +1 Sangrado y -10% adicional a las Resistencias."; }
      }
      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        pt ? tituloPt : tituloEs,
        pt ? "Varre a linha frontal com uma lâmina de energia condensada." : "Barre la línea frontal con una hoja de energía condensada.",
        new[]
        {
          LineaDescripcion(pt ? "Alvo" : "Objetivo", $"{(pt ? "Área frontal com" : "Área frontal de")} {ancho} {(pt ? "de largura" : "de ancho")}"),
          LineaDescripcion(pt ? "Efeito" : "Efecto", $"{(pt ? "Ao acertar, causa" : "Al impactar, inflige")} {rangoDanioEs} + {fuerza} como {danioVerdadero}."),
          LineaDescripcion(pt ? "Rolagem de ataque" : "Tirada de ataque", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. {(pt ? "Falha crítica" : "Pifia")}: 5%. {critico}: {criticoPorcentajeNormalizado}%."),
          LineaDescripcion(pt ? "Salvamento" : "Salvación", $"{fortaleza} vs CD 12.", 1),
          LineaDescripcion(pt ? "Falha no salvamento" : "Salvación fallida", $"{(pt ? "Recebe" : "Obtiene")} {sangrado} {sangradoTermino}; -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% {(pt ? "a" : "a")} {resistencias}.", 1),
          LineaDescripcion(pt ? "Esforço" : "Esfuerzo", $"{(pt ? "Até" : "Hasta")} {esforzable} AP.")
        },
        proximaMejora,
        mostrarIconoMelee: true);
      return;
    }

    string danioEs = $"{rangoDanioEs} + <color=#ea0606>Fue ({fuerzaActual})</color>";
    string danioEn = bonusDanioNivel > 0
      ? $"2d6 + {bonusDanioNivel} + <color=#ea0606>Strength ({fuerzaActual})</color>"
      : $"2d6 + <color=#ea0606>Strength ({fuerzaActual})</color>";
    string danioPt = bonusDanioNivel > 0
      ? $"2d6 + {bonusDanioNivel} + <color=#ea0606>Forca ({fuerzaActual})</color>"
      : $"2d6 + <color=#ea0606>Forca ({fuerzaActual})</color>";

    string cuerpo = "";
    if (esIngles)
    {
      cuerpo += "<b>Type:</b> Melee\n";
      cuerpo += $"<b>Target:</b> Front area ({ancho} width)\n";
      cuerpo += $"<b>Roll:</b> 1d20 + <color=#ea0606>Strength ({fuerzaActual})</color>  {bonusAtaqueEn} vs Defense. Fumble: 1. Crit: {criticoMin}-20\n";
      cuerpo += $"<b>Damage:</b> {danioEn} | <b>Type:</b> True\n";
      cuerpo += lineaSalvacionEn + "\n";
      cuerpo += $"<b>On failed save:</b> +{sangrado} Bleed and -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% to all Resistances";
    }
    else if (esPortugues)
    {
      cuerpo += "<b>Tipo:</b> Melee\n";
      cuerpo += $"<b>Alvo:</b> Area frontal ({ancho} de largura)\n";
      cuerpo += $"<b>Rolagem:</b> 1d20 + <color=#ea0606>Forca ({fuerzaActual})</color> + Ataque ({ataqueActual}){bonusAtaqueEs} vs Defesa. Falha critica: 1. Critico: {criticoMin}-20\n";
      cuerpo += $"<b>Dano:</b> {danioPt} | <b>Tipo:</b> Verdadeiro\n";
      cuerpo += $"{ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Fortaleza, 12)}\n";
      cuerpo += $"<b>Se falhar TS:</b> +{sangrado} Sangramento e -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% em todas as Resistencias";
    }
    else
    {
      cuerpo += "<b>Tipo:</b> Melee\n";
      cuerpo += $"<b>Objetivo:</b> Área frontal ({ancho} de ancho)\n";
      cuerpo += $"<b>Tirada:</b> 1d20 + <color=#ea0606>Fue ({fuerzaActual})</color> + Ataque ({ataqueActual}){bonusAtaqueEs} vs Defensa. Pifia: 1. Crítico: {criticoMin}-20\n";
      cuerpo += $"<b>Daño:</b> {danioEs} | <b>Tipo:</b> Verdadero\n";
      cuerpo += lineaSalvacionEs + "\n";
      cuerpo += $"<b>Si falla TS:</b> +{sangrado} Sangrado y -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% a todas las Resistencias";
    }

    string costos = esIngles
      ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM}\n- Effortable: Yes ({esforzable})"
      : esPortugues
        ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM}\n- Esforcavel: Sim ({esforzable})"
        : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM}\n- Esforzable: Si ({esforzable})";

    txtDescripcion = ConstruirDescripcionEstandar(
      esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs,
      esIngles
        ? "A condensed arcane blade cuts through the front line with true damage."
        : esPortugues
          ? "Uma lamina arcana condensada atravessa a linha de frente com dano verdadeiro."
        : "Una hoja arcana condensada atraviesa la primera línea con daño verdadero.",
      cuerpo,
      costos,
      "#5dade2");

    int pifiaPorcentaje = 5;
    int criticoPorcentaje = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
    int modificadorAtaqueExtra = ataqueActual + bonusAtaqueNivel;
    string ataqueTxt = modificadorAtaqueExtra == 0
      ? string.Empty
      : modificadorAtaqueExtra > 0 ? $" + {modificadorAtaqueExtra}" : $" - {Mathf.Abs(modificadorAtaqueExtra)}";
    string colorEncabezado = "#44d3ec";
    string colorValor = "#ffffff";
    string colorFuerza = "#d9822b";
    string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
    string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
    string iconoSangrado = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_sangrano\"></voffset></size><space=-0.35em>";
    string iconoDebuff = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_debuff\"></voffset></size><space=-0.35em>";
    string costoSuperior = cooldownMax > 0
      ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
      : $"{costoAP} {iconoAP}";
    string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
    string subtituloFormato = esIngles
      ? $"Melee true-damage attack against a frontal {ancho}-tile area."
      : esPortugues
        ? $"Ataque melee de dano verdadeiro em area frontal de {ancho} casas."
        : $"Ataque melee de daño verdadero en área frontal de {ancho} casillas.";
    string cuerpoFormato = "";
    if (esIngles)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Melee attack</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>Frontal area ({ancho} width)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Roll:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Strength ({fuerzaActual})</color>{ataqueTxt} vs Defense. Fumble: {pifiaPorcentaje}%. Crit: {criticoPorcentaje}%</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{rangoDanioEs} + <color={colorFuerza}>Strength ({fuerzaActual})</color>. Type: True</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Fortitude vs DC 12</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>On failed save:</b></color> <color={colorValor}>{iconoSangrado} +{sangrado} Bleed, {iconoDebuff} -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% all Resistances</color>";
    }
    else if (esPortugues)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque melee</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>Area frontal ({ancho} largura)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Rolagem:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Forca ({fuerzaActual})</color>{ataqueTxt} vs Defesa. Falha critica: {pifiaPorcentaje}%. Critico: {criticoPorcentaje}%</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{rangoDanioEs} + <color={colorFuerza}>Forca ({fuerzaActual})</color>. Tipo: Verdadeiro</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Resistencia:</b></color> <color={colorValor}>Fortitude vs CD 12</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Se falhar:</b></color> <color={colorValor}>{iconoSangrado} +{sangrado} Sangramento, {iconoDebuff} -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% todas as Resistencias</color>";
    }
    else
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque melee</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>Área frontal ({ancho} ancho)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Tirada:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>{ataqueTxt} vs Defensa. Pifia: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{rangoDanioEs} + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>. Tipo: Verdadero</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Fortaleza vs DC 12</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Si falla:</b></color> <color={colorValor}>{iconoSangrado} +{sangrado} Sangrado, {iconoDebuff} -{reduccionRes * Unidad.PorcentajePorPuntoResistenciaElementalInt}% todas las Resistencias</color>";
    }

    txtDescripcion =
      $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
      $"<color=#8f8f8f><i>{subtituloFormato}</i></color>\n\n" +
      "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
      cuerpoFormato;

    bool mostrarProximoNivel = EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
    if (!mostrarProximoNivel)
    {
      return;
    }

    if (esIngles)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +2 damage.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 attack roll bonus.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 width) or Option B (+1 Bleed and -10% Resistances).</color>"; }
    }
    else if (esPortugues)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +2 de dano.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 no bonus de ataque.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 largura) ou Opcao B (+1 Sangramento e -10% Resistencias).</color>"; }
    }
    else
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +2 de daño.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 al bono de ataque.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 ancho) u Opción B (+1 Sangrado y -10% Resistencias).</color>"; }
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
    
    

    protected override Task EsperarPreImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        return base.EsperarPreImpactoAsync(objetivos, casillaOrigenTrampas);
    }

    protected override Task EsperarPostImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        return base.EsperarPostImpactoAsync(objetivos, casillaOrigenTrampas);
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
    {
    
     if(obj is Unidad) //Acá van los efectos a Unidades.
     {
       Unidad objetivo = (Unidad)obj;
       float defensaObjetivo = objetivo.ObtenerdefensaActual();
       print("Defensa: "+ defensaObjetivo);

       float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
       int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, criticoRango, objetivo, 0); // En habilidades caballero +1 a pifia, debilidad de Caballero
       print("Resultado tirada "+resultadoTirada);
     
     
       if(resultadoTirada == -1)
       {//PIFIA 
         print("Pifia");
         CanalizadorVfx.HojaDeEnergia(scEstaUnidad, VfxKit.Pecho(objetivo), -1);
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
         //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
       scEstaUnidad.EstablecerAPActualA(0);
       }
       else if (resultadoTirada == 0)
       {//FALLO
         print("Fallo");
         CanalizadorVfx.HojaDeEnergia(scEstaUnidad, VfxKit.Pecho(objetivo), 0);
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

       }
       else if (resultadoTirada == 1)
       {//ROCE
         print("Roce");
         CanalizadorVfx.HojaDeEnergia(scEstaUnidad, VfxKit.Pecho(objetivo), 1);
         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;

         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         if(NIVEL > 1){danio += 2;}

         danio -= danio/2; //Reduce 50% por roce

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
    
         EfectoAdicional(objetivo);
       }
       else if (resultadoTirada == 2)
       {//GOLPE
         print("Golpe");
         CanalizadorVfx.HojaDeEnergia(scEstaUnidad, VfxKit.Pecho(objetivo), 2);

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         if(NIVEL > 1){danio += 2;}

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

         EfectoAdicional(objetivo);
       }
       else if (resultadoTirada == 3)
       {//CRITICO
         print("Crítico");
         CanalizadorVfx.HojaDeEnergia(scEstaUnidad, VfxKit.Pecho(objetivo), 3);

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         if(NIVEL > 1){danio += 2;}
      
         objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
         EfectoAdicional(objetivo);
       }
     
        objetivo.AplicarDebuffPorAtaquesreiterados(1);
       }   
     else if (obj is Obstaculo) //Acá van los efectos a Obstaculos
     {
       Obstaculo objetivo = (Obstaculo)obj;
       CanalizadorVfx.HojaDeEnergia(scEstaUnidad, objetivo.puntoEntrante ? objetivo.puntoEntrante.position : objetivo.transform.position + Vector3.up * (.45f * VfxKit.Cas), 2);
       //---

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
       
       objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }
    void EfectoAdicional(Unidad Objetivo)
    {
      
        if(Objetivo.TiradaSalvacion(1, 12))
        {
           int stacksSangrado = 2 + (NIVEL == 5 ? 1 : 0);
           Estados.Aplicar_Sangrado(Objetivo, stacksSangrado, scEstaUnidad);
           Objetivo.estado_ResistenciasReducidas += 3;
           if (NIVEL == 5)
           {
             Objetivo.estado_ResistenciasReducidas += 2;
          }
        }
       
    }

    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lObjetivosPosibles.Clear();
      
      //Melee - Si está en columna 3 de su lado, aumenta el rango ignorando cada columna vacia del lado opuesto
      int rangoPlus = 0;
   
      if(esMelee) 
      {
        if(Usuario.GetComponent<Unidad>().CasillaPosicion.posX == 3)
        {
           rangoPlus = AumentarRangoMelee();
        }

        if (TieneObstaculooUnidadAdelanteDeSuLado() != 0)
        {
          rangoPlus ++;
        }
      }
      List<Casilla> alCasillasafectadas = Origen.ObtenerCasillasRango(2+rangoPlus,1);
    
      foreach(Casilla c in alCasillasafectadas)
      {

      lCasillasafectadas.Add(c);
       c.ActivarCapaColorRojo();
       if(esMelee)//Si hab es melee, activa capa roja, de columna al alcance final, no de las otras también
       {
         if(c.transform.GetChild(2).gameObject.activeInHierarchy){ c.DesactivarCapaColorRojo();}
       } 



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
             if(c.Presente.GetComponent<Unidad>() != null)
           {
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());;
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

      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
       
    
        



      
         
    }

    private int AumentarRangoMelee() //aumenta el rango melee si no hay nada en frente ni filas adyacentes al origen de la habilidad
    {
     
      LadoManager scLado = Origen.ladoOpuesto.GetComponent<LadoManager>();

      int posYorigen = scEstaUnidad.CasillaPosicion.posY;
      

      List<Casilla> casillasAdyacentesyFrenteColumna1 = new List<Casilla>();
      List<Casilla> casillasAdyacentesyFrenteColumna2 = new List<Casilla>();
    
      foreach(Transform child in Origen.ladoOpuesto.transform) //Itera en cada casilla del lado opuesto
      {
          Casilla cas = child.GetComponent<Casilla>();

          if(cas.posX == 3) //Columna 1 (frente)
          {
             int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal
            
             if(calculo < 2)
             {
               casillasAdyacentesyFrenteColumna1.Add(cas);
             }
          }

          if(cas.posX == 2) //Columna 2 (medio)
          {
             int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal
            
             if(calculo < 2)
             {
               casillasAdyacentesyFrenteColumna2.Add(cas);
             }
          }

        
      }

       //Se fija si las 3 casillas de la columna 1 están vacias
       foreach(Casilla cas in casillasAdyacentesyFrenteColumna1)
       {
          if(cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //si alguna de las 3 tiene algo, no aumenta el rango melee
          {
            return 0;
          }
       }
               foreach(Casilla casOsc in casillasAdyacentesyFrenteColumna1) //si ninguna de las tres tiene algo, las oscurece
               {  casOsc.ActivarCapaColorNegro(); }



       

       foreach(Casilla cas in casillasAdyacentesyFrenteColumna2) 
       {
          if(cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //y si alguna de las 3 tiene algo, aumenta solo en 1
          {
            return 1;
          }
       }
               foreach(Casilla casOsc in casillasAdyacentesyFrenteColumna2) //si ninguna de las tres tiene algo, las oscurece
               {  casOsc.ActivarCapaColorNegro(); }




       return 2; //si ninguna de las 2 columnas tiene algo, aumenta al maximo
    }

  int TieneObstaculooUnidadAdelanteDeSuLado()
    {
      int orX = Origen.posX;
      int orY = Origen.posY;
      GameObject lado = Origen.ladoGO;

      
      if(orX != 2) //Solamente util en la columna del medio
      {
         return 0;
      }
 
       Casilla casillaRevisar = null;
       foreach(Transform child in lado.transform)
       {
         Casilla cas = child.GetComponent<Casilla>();
         if((cas.posY == orY)&&(cas.posX == orX+1))
         {
          casillaRevisar = cas;
         }

       }

      if(casillaRevisar.Presente != null)
      {
        if(casillaRevisar.Presente.GetComponent<Unidad>() != null)
        {
          return 1; //Devuelve 1 si es unidad
        }

        if(casillaRevisar.Presente.GetComponent<Obstaculo>() != null)
        {
           if(casillaRevisar.Presente.GetComponent<Obstaculo>().bPermiteAtacarDetras)
          {
            return 2; //Devuelve 2 si es obstaculo
          }
          else{ return 0;}
        }
      }
      return 0; //Devuelve 0 si no hay nada 
    }
}
