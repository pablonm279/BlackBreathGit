using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using System;

public class LuzCegadora : Habilidad
{
    private const int PorcentajeDanio = 80;
    private static string FormulaDanioAjustada(string formula) => $"({formula}) × {PorcentajeDanio}%";
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano

   
     public override void  Awake()
    {
      nombre = "Luz Cegadora";
      IDenClase = 4;
      costoAP = 4;
      costoPM = 1;
      if(NIVEL == 4){costoPM--;}
      
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = true;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = false;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      cooldownMax = 3; 
      bAfectaObstaculos = false;

      targetEspecial = 6; 

      bonusAtaque +=0; //0
      XdDanio = 0;
      daniodX = 0; 
      tipoDanio = 11; //Divino
     

      imHab = Resources.Load<Sprite>("imHab/Purificadora_LuzCegadora");
      
     

      
    }

    public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      var statsUI = ObtenerStatsDescripcionUI();

      int poderActual = statsUI.Poder;
      int dcBase = NIVEL > 1 ? 10 : 9;
      bool agregaD6Divino = NIVEL > 2;
      bool afectaOtrosEnemigos = NIVEL == 5;
      string rangoDanioBaseEs = FormatearRangoDados(1, 10, 1);
      string rangoDanioExtraEs = FormatearRangoDados(1, 6);

      string tituloEs = "Luz Cegadora I";
      string tituloEn = "Blinding Light I";
      string tituloPt = "Luz Cegante I";
      if (NIVEL == 2) { tituloEs = "Luz Cegadora II"; tituloEn = "Blinding Light II"; }
      if (NIVEL == 3) { tituloEs = "Luz Cegadora III"; tituloEn = "Blinding Light III"; }
      if (NIVEL == 4) { tituloEs = "Luz Cegadora IV a"; tituloEn = "Blinding Light IV a"; }
      if (NIVEL == 5) { tituloEs = "Luz Cegadora IV b"; tituloEn = "Blinding Light IV b"; }
      if (NIVEL == 2) { tituloPt = "Luz Cegante II"; }
      if (NIVEL == 3) { tituloPt = "Luz Cegante III"; }
      if (NIVEL == 4) { tituloPt = "Luz Cegante IV a"; }
      if (NIVEL == 5) { tituloPt = "Luz Cegante IV b"; }

      if (esIngles)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Power ({poderActual})");
        string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Reflex save", "ic_Reflejos");
        string reflejosSinIcono = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Reflex");
        string cegado = TerminoDescripcion(TerminoDescripcionId.Debuff, "Blinded", "Estado_debuff");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "Divine damage", "dano_divino");
        string valentia = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valour");
        string formulaDanio = FormulaDanioAjustada(agregaD6Divino
          ? $"1d10 + 1 + 1d6 + {poder}"
          : $"1d10 + 1 + {poder}");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "+1 save DC."; }
          else if (NIVEL == 2) { proximaMejora = "Adds 1d6 to the Divine damage roll against Undead/Ethereal, before the 80% multiplier."; }
          else if (NIVEL == 3) { proximaMejora = $"Option A (-1 {valentia} cost) or Option B (one third of the adjusted damage to other enemies)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Target", "All enemies in a 3-wide area, front and back"),
          LineaDescripcion("Effect", $"Each target makes a {reflejos}."),
          LineaDescripcion("Save", $"{reflejosSinIcono} vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("Failed save", $"Applies {cegado} for 2 turns: -3 Attack, -2 Defense, -1 {reflejosSinIcono}.", 1),
          LineaDescripcion("Undead/Ethereal", $"Suffer {formulaDanio} as {danioDivino}.", 1)
        };
        if (afectaOtrosEnemigos)
        {
          lineas.Add(LineaDescripcion("Other enemies", "Suffer one third of the adjusted Divine damage.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          tituloEn,
          "Unleashes a magical flash that blinds enemies and harms impure targets.",
          lineas,
          proximaMejora);
        return;
      }

      if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        string tituloZh = "致盲之光 I";
        if (NIVEL == 2) { tituloZh = "致盲之光 II"; }
        if (NIVEL == 3) { tituloZh = "致盲之光 III"; }
        if (NIVEL == 4) { tituloZh = "致盲之光 IV a"; }
        if (NIVEL == 5) { tituloZh = "致盲之光 IV b"; }

        string poderZh = TerminoDescripcion(TerminoDescripcionId.Poder, $"威力（{poderActual}）");
        string reflejosZh = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "反射豁免", "ic_Reflejos");
        string reflejosSinIconoZh = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "反射");
        string cegadoZh = TerminoDescripcion(TerminoDescripcionId.Debuff, "致盲", "Estado_debuff");
        string danioDivinoZh = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "神圣伤害", "dano_divino");
        string valentiaZh = TerminoDescripcion(TerminoDescripcionId.Valentia, "勇气");
        string formulaDanioZh = FormulaDanioAjustada(agregaD6Divino
          ? $"1d10 + 1 + 1d6 + {poderZh}"
          : $"1d10 + 1 + {poderZh}");
        string proximaMejoraZh = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejoraZh = "豁免难度 +1。"; }
          else if (NIVEL == 2) { proximaMejoraZh = "对不死族和虚体的神圣伤害掷骰增加 1d6，再乘以 80%。"; }
          else if (NIVEL == 3) { proximaMejoraZh = $"分支A：{valentiaZh}消耗 -1。分支B：对其他敌人造成调整后神圣伤害的三分之一。"; }
        }

        var lineasZh = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("目标", "前后 3 格宽区域内的所有敌人"),
          LineaDescripcion("效果", $"每个目标进行一次{reflejosZh}。"),
          LineaDescripcion("豁免", $"{reflejosSinIconoZh}，对抗难度 {dcBase} + {poderZh}。", 1),
          LineaDescripcion("豁免失败", $"施加{cegadoZh}，持续 2 回合：攻击 -3，防御 -2，{reflejosSinIconoZh} -1。", 1),
          LineaDescripcion("不死者/虚灵", $"受到 {formulaDanioZh} 点{danioDivinoZh}。", 1)
        };
        if (afectaOtrosEnemigos)
        {
          lineasZh.Add(LineaDescripcion("其他敌人", "受到调整后神圣伤害的三分之一。", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloZh,
          "释放一道魔法闪光，致盲敌人并伤害不洁的目标。",
          lineasZh,
          proximaMejoraZh);
        return;
      }

      if (esPortugues)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string reflexos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Resistência de Reflexos", "ic_Reflejos");
        string reflexosSinIcono = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Reflexos");
        string cego = TerminoDescripcion(TerminoDescripcionId.Debuff, "Cego", "Estado_debuff");
        string danoDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "dano Divino", "dano_divino");
        string valentia = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valentia");
        string formulaDanio = FormulaDanioAjustada(agregaD6Divino
          ? $"1d10 + 1 + 1d6 + {poder}"
          : $"1d10 + 1 + {poder}");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nível: +1 na DC da resistência."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nível: +1d6 na rolagem de dano Divino contra Mortos-vivos/Etéreos, antes do multiplicador de 80%."; }
          else if (NIVEL == 3) { proximaMejora = $"Próximo nível: Opção A (-1 de custo de {valentia}) ou Opção B (um terço do dano ajustado a outros inimigos)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Alvo", "Todos os inimigos em uma área de 3 casas de largura, na frente e atrás"),
          LineaDescripcion("Efeito", $"Cada alvo faz uma {reflexos}."),
          LineaDescripcion("Resistência", $"{reflexosSinIcono} vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("Falha", $"Aplica {cego} por 2 turnos: -3 Ataque, -2 Defesa, -1 {reflexosSinIcono}.", 1),
          LineaDescripcion("Mortos-vivos/Etéreos", $"Sofrem {formulaDanio} como {danoDivino}.", 1)
        };
        if (afectaOtrosEnemigos)
        {
          lineas.Add(LineaDescripcion("Outros inimigos", "Sofrem um terço do dano Divino ajustado.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloPt,
          "Libera um clarão mágico que cega inimigos e fere alvos impuros.",
          lineas,
          proximaMejora);
        return;
      }

      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "TS Reflejos", "ic_Reflejos");
        string reflejosSinIcono = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Reflejos");
        string ciego = TerminoDescripcion(TerminoDescripcionId.Debuff, "Ciego", "Estado_debuff");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "daño Divino", "dano_divino");
        string valentia = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valentía");
        string formulaDanio = FormulaDanioAjustada(agregaD6Divino
          ? $"1d10 + 1 + 1d6 + {poder}"
          : $"1d10 + 1 + {poder}");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nivel: +1 a la DC de la salvación."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nivel: +1d6 a la tirada de daño Divino contra No muertos/Etéreos, antes del multiplicador del 80%."; }
          else if (NIVEL == 3) { proximaMejora = $"Próximo nivel: Opción A (-1 de costo de {valentia}) u Opción B (un tercio del daño ajustado a otros enemigos)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Objetivo", "Todos los enemigos en un área de 3 casillas de ancho, adelante y atrás"),
          LineaDescripcion("Efecto", $"Cada objetivo realiza un {reflejos}."),
          LineaDescripcion("TS", $"{reflejosSinIcono} vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("Si falla", $"Aplica {ciego} por 2 turnos: -3 Ataque, -2 Defensa, -1 {reflejosSinIcono}.", 1),
          LineaDescripcion("No muertos/Etéreos", $"Sufren {formulaDanio} como {danioDivino}.", 1)
        };
        if (afectaOtrosEnemigos)
        {
          lineas.Add(LineaDescripcion("Otros enemigos", "Sufren un tercio del daño Divino ajustado.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloEs,
          "Desata un destello mágico que ciega a los enemigos y daña a objetivos impuros.",
          lineas,
          proximaMejora);
        return;
      }

      string lineaSalvacionEs = ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Reflejos, dcBase, "Pod", "Power", poderActual, "Poder");
      string lineaSalvacionEn = ConstruirLineaSalvacion(true, TipoSalvacionDescripcion.Reflejos, dcBase, "Poder", "Power", poderActual);

      string danioPrincipalEs = agregaD6Divino
        ? FormulaDanioAjustada($"{rangoDanioBaseEs} + {rangoDanioExtraEs} + <color=#ea0606>Pod ({poderActual})</color>") + " | <b>Tipo:</b> Divino"
        : FormulaDanioAjustada($"{rangoDanioBaseEs} + <color=#ea0606>Pod ({poderActual})</color>") + " | <b>Tipo:</b> Divino";
      string danioPrincipalEn = agregaD6Divino
        ? FormulaDanioAjustada($"1d10 + 1 + 1d6 + <color=#ea0606>Power ({poderActual})</color>") + " | <b>Type:</b> Divine"
        : FormulaDanioAjustada($"1d10 + 1 + <color=#ea0606>Power ({poderActual})</color>") + " | <b>Type:</b> Divine";
      string danioPrincipalPt = agregaD6Divino
        ? FormulaDanioAjustada($"1d10 + 1 + 1d6 + <color=#ea0606>Poder ({poderActual})</color>") + " | <b>Tipo:</b> Divino"
        : FormulaDanioAjustada($"1d10 + 1 + <color=#ea0606>Poder ({poderActual})</color>") + " | <b>Tipo:</b> Divino";

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += "<b>Type:</b> Ranged\n";
        cuerpo += "<b>Target:</b> Frontal area (3 width)\n";
        cuerpo += lineaSalvacionEn + "\n";
        cuerpo += "<b>On failed save:</b> Blinded for 2 turns (-3 Attack, -2 Defense, -1 Reflex)\n";
        cuerpo += $"<b>Damage vs Undead/Ethereal:</b> {danioPrincipalEn}";
        if (afectaOtrosEnemigos)
        {
          cuerpo += "\n<b>Other enemies:</b> receive one third of the adjusted Divine damage";
        }
      }
      else if (esPortugues)
      {
        cuerpo += "<b>Tipo:</b> Alcance\n";
        cuerpo += "<b>Alvo:</b> Area frontal (3 de largura)\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += "<b>Se falhar na resistencia:</b> Cego por 2 turnos (-3 Ataque, -2 Defesa, -1 Reflexos)\n";
        cuerpo += $"<b>Dano vs Morto-vivo/Etereo:</b> {danioPrincipalPt}";
        if (afectaOtrosEnemigos)
        {
          cuerpo += "\n<b>Outros inimigos:</b> recebem um terço do dano Divino ajustado";
        }
      }
      else
      {
        cuerpo += "<b>Tipo:</b> Rango\n";
        cuerpo += "<b>Objetivo:</b> Área frontal (3 ancho)\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += "<b>Si falla TS:</b> Ciego por 2 turnos (-3 Ataque, -2 Defensa, -1 Reflejos)\n";
        cuerpo += $"<b>Daño vs Nomuerto/Etéreo:</b> {danioPrincipalEs}";
        if (afectaOtrosEnemigos)
        {
          cuerpo += "\n<b>Otros enemigos:</b> reciben un tercio del daño Divino ajustado";
        }
      }

      string costos = esIngles
        ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM}\n- Effortable: Yes ({esforzable})"
        : esPortugues
          ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM}\n- Esforcavel: Sim ({esforzable})"
        : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM}\n- Esforzable: Si ({esforzable})";

      txtDescripcion = ConstruirDescripcionEstandar(
        esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs,
        esIngles
          ? "The Purifier unleashes divine radiance that hinders enemies and burns impure targets."
          : esPortugues
            ? "A Purificadora libera uma radiancia divina que enfraquece inimigos e queima alvos impuros."
          : "La Purificadora desata una radiancia divina que debilita enemigos y quema objetivos impuros.",
        cuerpo,
        costos,
        "#5dade2");

      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string colorPoder = "#2aa6c8";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
      string iconoDebuff = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_debuff\"></voffset></size><space=-0.35em>";
      string costoSuperior = cooldownMax > 0
        ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
        : $"{costoAP} {iconoAP}";
      string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
      string subtitulo = esIngles
        ? "Frontal flash that blinds enemies and damages impure targets."
        : esPortugues
          ? "Clarão frontal que cega inimigos e causa dano a alvos impuros."
          : "Destello frontal que ciega enemigos y dania objetivos impuros.";
      string danioVsImpuro = FormulaDanioAjustada(agregaD6Divino
        ? $"{rangoDanioBaseEs} + {rangoDanioExtraEs} + <color={colorPoder}>{(esIngles ? "Power" : esPortugues ? "Poder" : "Poder")} ({poderActual})</color>"
        : $"{rangoDanioBaseEs} + <color={colorPoder}>{(esIngles ? "Power" : esPortugues ? "Poder" : "Poder")} ({poderActual})</color>");
      string cuerpoNuevo = "";
      if (esIngles)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Frontal area (3 width)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>Enemies in area</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Reflex vs DC {dcBase} + <color={colorPoder}>Power ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Failed save:</b></color> <color={colorValor}>{iconoDebuff} Blinded 2 turns: -3 Attack, -2 Defense, -1 Reflex</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Undead/Ethereal:</b></color> <color={colorValor}>{danioVsImpuro}. Type: Divine</color>";
        if (afectaOtrosEnemigos) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>Other enemies:</b></color> <color={colorValor}>One third of adjusted Divine damage.</color>"; }
      }
      else if (esPortugues)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Area frontal (3 de largura)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>Inimigos na area</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Resistencia:</b></color> <color={colorValor}>Reflexos vs DC {dcBase} + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Se falhar:</b></color> <color={colorValor}>{iconoDebuff} Cego 2 turnos: -3 Ataque, -2 Defesa, -1 Reflexos</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Morto-vivo/Etereo:</b></color> <color={colorValor}>{danioVsImpuro}. Tipo: Divino</color>";
        if (afectaOtrosEnemigos) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>Outros inimigos:</b></color> <color={colorValor}>Um terço do dano Divino ajustado.</color>"; }
      }
      else
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Area frontal (3 ancho)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>Enemigos en el área</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Reflejos vs DC {dcBase} + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Si falla:</b></color> <color={colorValor}>{iconoDebuff} Ciego 2 turnos: -3 Ataque, -2 Defensa, -1 Reflejos</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Nomuerto/Etéreo:</b></color> <color={colorValor}>{danioVsImpuro}. Tipo: Divino</color>";
        if (afectaOtrosEnemigos) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>Otros enemigos:</b></color> <color={colorValor}>Un tercio del daño Divino ajustado.</color>"; }
      }

      txtDescripcion =
        $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
        $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
        "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
        cuerpoNuevo;

      bool mostrarProximoNivel = EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
      if (!mostrarProximoNivel)
      {
        return;
      }

      if (esIngles)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 save DC.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Adds 1d6 to the Divine damage roll against Undead/Ethereal, before the 80% multiplier.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (-1 Valour Cost) or Option B (1/3 damage to other enemies).</color>"; }
      }
      else if (esPortugues)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 CD de resistencia.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +1d6 na rolagem de dano Divino, antes do multiplicador de 80%.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (-1 custo de Valentia) ou Opcao B (1/3 de dano para outros inimigos).</color>"; }
      }
      else
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 DC de salvación.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1d6 a la tirada de daño Divino, antes del multiplicador del 80%.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (-1 costo de Valentía) u Opción B (1/3 de daño a otros enemigos).</color>"; }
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
    
     if(obj is Unidad) //Acá van los efectos a Unidades.
     { 
      
        Unidad objetivo = (Unidad)obj;
        float dificultadAtributo = 9+scEstaUnidad.mod_CarPoder;
        if(NIVEL > 1){dificultadAtributo++;}
        LiturgiaFx.LuzCegadoraImpacto(objetivo);
      if (objetivo.inmunidad_Ceguera)
      {
        objetivo.GenerarTextoFlotante(TRADU.i.Traducir("Inmune"), Color.red);
      }
      else if (objetivo.TiradaSalvacion(2, dificultadAtributo)) //Si la tirada de salvacion es mayor a la tirada del usuario, no se aplica el efecto
      {

        /////////////////////////////////////////////
        //BUFF ---- Así se aplica un buff/debuff
        Buff buff = new Buff();
        buff.buffNombre = "Ciego";
        buff.boolfDebufftBuff = false;
        buff.DuracionBuffRondas = 2;
        buff.cantAtaque -= 3;
        buff.cantDefensa -= 2;
        buff.cantTsReflejos -= 1;
        buff.AplicarBuff(objetivo);
        // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
        Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
        LiturgiaFx.Ceguera(objetivo, buffComponent);


      }

         float damDivino = UnityEngine.Random.Range(2, 12)+scEstaUnidad.mod_CarPoder;
         if(NIVEL > 2){damDivino += UnityEngine.Random.Range(1, 7);}
         damDivino *= PorcentajeDanio / 100f;

        if(objetivo.TieneTag("Nomuerto") || objetivo.TieneTag("Etereo"))
        {
           
            objetivo.RecibirDanio(damDivino,11, false,scEstaUnidad); 

        }
        else
        {
           if(NIVEL == 5)
           {
             objetivo.RecibirDanio(damDivino/3, tipoDanio, false,scEstaUnidad); 
           }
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
      lCasillasafectadas.Clear();
      
      lCasillasafectadas = Origen.ObtenerCasillasRango(3,2);
    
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

           if(c.Presente.GetComponent<Unidad>() != null)
           {
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());
           }
          

        }
        else
        {
           if(c.Presente.GetComponent<Unidad>() == null && c.Presente.GetComponent<Obstaculo>())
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

    
    
}

public static class VFXSoloSonido
{
  public static void OcultarVisuales(GameObject vfx)
  {
    if (vfx == null)
    {
      return;
    }

    foreach (Canvas canvas in vfx.GetComponentsInChildren<Canvas>(true))
    {
      canvas.enabled = false;
    }

    foreach (Graphic graphic in vfx.GetComponentsInChildren<Graphic>(true))
    {
      graphic.enabled = false;
    }

    foreach (Renderer renderer in vfx.GetComponentsInChildren<Renderer>(true))
    {
      renderer.enabled = false;
    }

    foreach (Light luz in vfx.GetComponentsInChildren<Light>(true))
    {
      luz.enabled = false;
    }
  }
}
