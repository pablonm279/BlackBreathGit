using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;


public class LlamaDivina : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano

    private int hAlcance = 5;
    private int hAncho = 1; //1 - Adyacentes

    private int danioFijo;
     public override void  Awake()
    {
      nombre = "Llama Divina";
      costoAP = 3; 
      costoPM = 0;
      IDenClase = 7;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = false;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      cooldownMax = 3; 
      bAfectaObstaculos = true;

      bonusAtaque = 0; //0
      XdDanio = 3;
      daniodX = 6; 
      danioFijo = 4;
      if(NIVEL > 2){danioFijo += 3;}
      tipoDanio = 11; //Divino

      criticoRangoHab = 0;

      requiereRecurso = 0; //esto es para que el boton no se active al apretar si no tiene X recursos (ej Flecha). Ver en BotonHabilidad.

      
        tipoPorcentaje = 3;



     imHab = Resources.Load<Sprite>("imHab/Purificadora_LlamaDivina");
      
  


        
    }

   
          public override void ActualizarDescripcion()
     {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      var statsUI = ObtenerStatsDescripcionUI();
      int poderActual = statsUI.Poder;
      int ataqueActual = statsUI.Ataque;
      int criticoMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
      int dcBase = NIVEL > 1 ? 9 : 8;
      int quemadura = NIVEL == 5 ? 5 : 3;
      int danioFijoActual = NIVEL > 2 ? 7 : 4;
      bool ganaFervorAlMatar = NIVEL == 4;
      string rangoDanioEs = FormatearRangoDados(3, 6, danioFijoActual);
      string tituloEs = "Llama Divina I";
      string tituloEn = "Divine Flame I";
      string tituloPt = "Chama Divina I";
      if (NIVEL == 2) { tituloEs = "Llama Divina II"; tituloEn = "Divine Flame II"; tituloPt = "Chama Divina II"; }
      if (NIVEL == 3) { tituloEs = "Llama Divina III"; tituloEn = "Divine Flame III"; tituloPt = "Chama Divina III"; }
      if (NIVEL == 4) { tituloEs = "Llama Divina IV a"; tituloEn = "Divine Flame IV a"; tituloPt = "Chama Divina IV a"; }
      if (NIVEL == 5) { tituloEs = "Llama Divina IV b"; tituloEn = "Divine Flame IV b"; tituloPt = "Chama Divina IV b"; }

      if (esIngles)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Power ({poderActual})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
        string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortitude save", "ic_fortaleza");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "Divine damage", "dano_divino");
        string ardiendo = TerminoDescripcion(TerminoDescripcionId.Ardiendo, $"Burning {quemadura}", "Estado_ardiendo");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string rangoDanioBase = $"{3 + danioFijoActual}-{18 + danioFijoActual}";
        string ataque = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + Attack ({ataqueActual})" : $" - Attack ({Mathf.Abs(ataqueActual)})";
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "+1 save DC."; }
          else if (NIVEL == 2) { proximaMejora = "+3 base damage."; }
          else if (NIVEL == 3) { proximaMejora = $"Option A (+1 {fervor} on kill) or Option B (+2 Burning)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Target", "1 unit"),
          LineaDescripcion("Effect", $"On hit, deals {rangoDanioBase} + {poder} as {danioDivino}."),
          LineaDescripcion("Roll", $"1d20 + {poder}{ataque} vs {defensa}. Fumble: 5%. Crit: {Mathf.Clamp(21 - criticoMin, 0, 20) * 5}%.", 1),
          LineaDescripcion("Save", $"Target's {fortaleza} vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("Failed save", $"Applies {ardiendo}; Undead and Ethereal targets die instantly.", 1)
        };
        if (ganaFervorAlMatar)
        {
          lineas.Add(LineaDescripcion("On kill", $"Gain +1 {fervor}.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          tituloEn,
          "A failed save sets the target on fire. Undead and Ethereal targets die instantly if they fail.",
          lineas,
          proximaMejora);
        return;
      }

      if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        string tituloZh = "神圣之焰 I";
        if (NIVEL == 2) { tituloZh = "神圣之焰 II"; }
        if (NIVEL == 3) { tituloZh = "神圣之焰 III"; }
        if (NIVEL == 4) { tituloZh = "神圣之焰 IV a"; }
        if (NIVEL == 5) { tituloZh = "神圣之焰 IV b"; }

        string poderZh = TerminoDescripcion(TerminoDescripcionId.Poder, $"威力（{poderActual}）");
        string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
        string fortalezaZh = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "坚韧豁免", "ic_fortaleza");
        string danioDivinoZh = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "神圣伤害", "dano_divino");
        string ardiendoZh = TerminoDescripcion(TerminoDescripcionId.Ardiendo, $"燃烧（{quemadura}）", "Estado_ardiendo");
        string fervorZh = TerminoDescripcion(TerminoDescripcionId.Fervor, "狂热");
        string rangoDanioBaseZh = $"{3 + danioFijoActual}-{18 + danioFijoActual}";
        string ataqueZh = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + 攻击（{ataqueActual}）" : $" - 攻击（{Mathf.Abs(ataqueActual)}）";
        string proximaMejoraZh = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejoraZh = "豁免难度 +1。"; }
          else if (NIVEL == 2) { proximaMejoraZh = "基础伤害 +3。"; }
          else if (NIVEL == 3) { proximaMejoraZh = $"选项A（击杀时 +1 {fervorZh}）或选项B（燃烧 +2）。"; }
        }

        var lineasZh = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("目标", "1 个单位"),
          LineaDescripcion("效果", $"命中时，造成 {rangoDanioBaseZh} + {poderZh} 点{danioDivinoZh}。"),
          LineaDescripcion("检定", $"1d20 + {poderZh}{ataqueZh} 对抗{defensaZh}。大失败：5%。暴击：{Mathf.Clamp(21 - criticoMin, 0, 20) * 5}%。", 1),
          LineaDescripcion("豁免", $"目标的{fortalezaZh}，对抗难度 {dcBase} + {poderZh}。", 1),
          LineaDescripcion("豁免失败", $"施加{ardiendoZh}；不死者和虚灵目标会立即死亡。", 1)
        };
        if (ganaFervorAlMatar)
        {
          lineasZh.Add(LineaDescripcion("击杀时", $"获得 +1 {fervorZh}。", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloZh,
          "目标豁免失败会燃烧。不死者和虚体目标若豁免失败，则立即死亡。",
          lineasZh,
          proximaMejoraZh);
        return;
      }

      if (esPortugues)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string defesa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
        string fortitude = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortitude", "ic_fortaleza");
        string danoDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "dano Divino", "dano_divino");
        string queimando = TerminoDescripcion(TerminoDescripcionId.Ardiendo, $"Em Chamas {quemadura}", "Estado_ardiendo");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string rangoDanioBase = $"{3 + danioFijoActual}-{18 + danioFijoActual}";
        string ataque = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + Ataque ({ataqueActual})" : $" - Ataque ({Mathf.Abs(ataqueActual)})";
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nível: +1 na DC da resistência."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nível: +3 de dano base."; }
          else if (NIVEL == 3) { proximaMejora = $"Próximo nível: Opção A (+1 {fervor} ao matar) ou Opção B (+2 Em Chamas)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Alvo", "1 unidade"),
          LineaDescripcion("Efeito", $"Ao acertar, causa {rangoDanioBase} + {poder} como {danoDivino}."),
          LineaDescripcion("Rolagem", $"1d20 + {poder}{ataque} vs {defesa}. Falha crítica: 5%. Crítico: {Mathf.Clamp(21 - criticoMin, 0, 20) * 5}%.", 1),
          LineaDescripcion("Resistência", $"{fortitude} do alvo vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("Falha", $"Aplica {queimando}; alvos Mortos-vivos e Etéreos morrem instantaneamente.", 1)
        };
        if (ganaFervorAlMatar)
        {
          lineas.Add(LineaDescripcion("Ao matar", $"Ganha +1 {fervor}.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloPt,
          "Se falhar na salvaguarda, o alvo pega fogo. Mortos-vivos e Etéreos que falharem morrem na hora.",
          lineas,
          proximaMejora);
        return;
      }

      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
        string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "TS Fortaleza", "ic_fortaleza");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "daño Divino", "dano_divino");
        string ardiendo = TerminoDescripcion(TerminoDescripcionId.Ardiendo, $"Ardiendo {quemadura}", "Estado_ardiendo");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string rangoDanioBase = $"{3 + danioFijoActual}-{18 + danioFijoActual}";
        string ataque = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + Ataque ({ataqueActual})" : $" - Ataque ({Mathf.Abs(ataqueActual)})";
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nivel: +1 a la DC de la salvación."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nivel: +3 de daño base."; }
          else if (NIVEL == 3) { proximaMejora = $"Próximo nivel: Opción A (+1 {fervor} al matar) u Opción B (+2 Ardiendo)."; }
        }

        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Objetivo", "1 unidad"),
          LineaDescripcion("Efecto", $"Al impactar, causa {rangoDanioBase} + {poder} como {danioDivino}."),
          LineaDescripcion("Tirada", $"1d20 + {poder}{ataque} vs {defensa}. Pifia: 5%. Crítico: {Mathf.Clamp(21 - criticoMin, 0, 20) * 5}%.", 1),
          LineaDescripcion("TS", $"{fortaleza} del objetivo vs DC {dcBase} + {poder}.", 1),
          LineaDescripcion("TS fallida", $"Aplica {ardiendo}; los objetivos No muertos y Etéreos mueren instantáneamente.", 1)
        };
        if (ganaFervorAlMatar)
        {
          lineas.Add(LineaDescripcion("Al matar", $"Gana +1 {fervor}.", 1));
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloEs,
          "Si el objetivo falla la salvación, empieza a arder. Los No Muertos y Etéreos que la fallan mueren al instante.",
          lineas,
          proximaMejora);
        return;
      }

      string lineaSalvacionEs = ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Fortaleza, dcBase, "Pod", "Power", poderActual, "Poder");
      string lineaSalvacionEn = ConstruirLineaSalvacion(true, TipoSalvacionDescripcion.Fortaleza, dcBase, "Poder", "Power", poderActual);
      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += "<b>Type:</b> Ranged (5 range)\n";
        cuerpo += "<b>Target:</b> 1 unit in range\n";
        cuerpo += $"<b>Attack Roll:</b> 1d20 + <color=#ea0606>Power ({poderActual})</color> + Attack ({ataqueActual}) vs Defense. Fumble: 1. Crit: {criticoMin}-20\n";
        cuerpo += $"<b>Damage:</b> 3d6 + {danioFijoActual} + <color=#ea0606>Power ({poderActual})</color> | <b>Type:</b> Divine\n";
        cuerpo += lineaSalvacionEn + "\n";
        cuerpo += $"<b>On failed save:</b> Burning {quemadura}. Undead and Ethereal are instantly killed";
        if (ganaFervorAlMatar)
        {
          cuerpo += "\n<b>IV a Extra:</b> On kill, gain +1 Fervor";
        }
      }
      else if (esPortugues)
      {
        cuerpo += "<b>Tipo:</b> Alcance (5 de alcance)\n";
        cuerpo += "<b>Alvo:</b> 1 unidade no alcance\n";
        cuerpo += $"<b>Rolagem:</b> 1d20 + <color=#ea0606>Poder ({poderActual})</color> + Ataque ({ataqueActual}) vs Defesa. Falha critica: 1. Critico: {criticoMin}-20\n";
        cuerpo += $"<b>Dano:</b> 3d6 + {danioFijoActual} + <color=#ea0606>Poder ({poderActual})</color> | <b>Tipo:</b> Divino\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += $"<b>Se falhar na resistencia:</b> Queimando {quemadura}. Morto-vivo e Etereo morrem instantaneamente";
        if (ganaFervorAlMatar)
        {
          cuerpo += "\n<b>Extra IV a:</b> Ao matar, ganha +1 Fervor";
        }
      }
      else
      {
        cuerpo += "<b>Tipo:</b> Rango (5 alcance)\n";
        cuerpo += "<b>Objetivo:</b> 1 unidad en rango\n";
        cuerpo += $"<b>Tirada:</b> 1d20 + <color=#ea0606>Pod ({poderActual})</color> + Ataque ({ataqueActual}) vs Defensa. Pifia: 1. Crítico: {criticoMin}-20\n";
        cuerpo += $"<b>Daño:</b> {rangoDanioEs} + <color=#ea0606>Pod ({poderActual})</color> | <b>Tipo:</b> Divino\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += $"<b>Si falla TS:</b> Ardiendo {quemadura}. Nomuerto y Etéreo mueren instantáneamente";
        if (ganaFervorAlMatar)
        {
          cuerpo += "\n<b>Extra IV a:</b> Al matar, gana +1 Fervor";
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
          ? "A divine projectile that tests endurance and burns impure targets."
          : esPortugues
            ? "Um projetil divino que testa a resistencia e queima alvos impuros."
            : "Un proyectil divino que pone a prueba la resistencia y quema objetivos impuros.",
        cuerpo,
        costos,
        "#5dade2");

      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string colorPoder = "#2aa6c8";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
      string iconoArdiendo = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_ardiendo\"></voffset></size><space=-0.35em>";
      string iconoBuff = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_buff\"></voffset></size><space=-0.35em>";
      string costoSuperior = cooldownMax > 0
        ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
        : $"{costoAP} {iconoAP}";
      int pifiaPorcentaje = 5;
      int criticoPorcentaje = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
      string ataqueTxt = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + {ataqueActual}" : $" - {Mathf.Abs(ataqueActual)}";
      string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
      string subtitulo = esIngles
        ? "Ranged Divine attack that can burn or destroy impure targets."
        : esPortugues
          ? "Ataque Divino a distancia que pode queimar ou destruir alvos impuros."
          : "Ataque Divino a distancia que puede quemar o destruir objetivos impuros.";
      string dano = $"{rangoDanioEs} + <color={colorPoder}>{(esIngles ? "Power" : esPortugues ? "Poder" : "Poder")} ({poderActual})</color>";
      string cuerpoNuevo = "";
      if (esIngles)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Ranged attack (5 range)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>1 unit in range</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Attack Roll:</b></color> <color={colorValor}>1d20 + <color={colorPoder}>Power ({poderActual})</color>{ataqueTxt} vs Defense. Fumble: {pifiaPorcentaje}%. Crit: {criticoPorcentaje}%</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{dano}. Type: Divine</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Fortitude vs DC {dcBase} + <color={colorPoder}>Power ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Failed save:</b></color> <color={colorValor}>{iconoArdiendo} Burning {quemadura}; Undead/Ethereal die instantly.</color>";
        if (ganaFervorAlMatar) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>On kill:</b></color> <color={colorValor}>{iconoBuff} +1 Fervor.</color>"; }
      }
      else if (esPortugues)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque a distancia (5 de alcance)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>1 unidade no alcance</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Rolagem:</b></color> <color={colorValor}>1d20 + <color={colorPoder}>Poder ({poderActual})</color>{ataqueTxt} vs Defesa. Falha critica: {pifiaPorcentaje}%. Critico: {criticoPorcentaje}%</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{dano}. Tipo: Divino</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Resistencia:</b></color> <color={colorValor}>Fortitude vs DC {dcBase} + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Se falhar:</b></color> <color={colorValor}>{iconoArdiendo} Queimando {quemadura}; Morto-vivo/Etereo morrem instantaneamente.</color>";
        if (ganaFervorAlMatar) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>Ao matar:</b></color> <color={colorValor}>{iconoBuff} +1 Fervor.</color>"; }
      }
      else
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque a distancia (5 alcance)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>1 unidad en rango</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tirada:</b></color> <color={colorValor}>1d20 + <color={colorPoder}>Poder ({poderActual})</color>{ataqueTxt} vs Defensa. Pifia: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{dano}. Tipo: Divino</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Fortaleza vs DC {dcBase} + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Si falla:</b></color> <color={colorValor}>{iconoArdiendo} Ardiendo {quemadura}; Nomuerto/Etéreo mueren instantáneamente.</color>";
        if (ganaFervorAlMatar) { cuerpoNuevo += $"\n<color={colorEncabezado}><b>Al matar:</b></color> <color={colorValor}>{iconoBuff} +1 Fervor.</color>"; }
      }

      txtDescripcion =
        $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
        $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
        "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
        cuerpoNuevo;
      bool mostrarProximoNivel = EsEscenaCampaña()
        && CampaignManager.Instance != null
        && CampaignManager.Instance.scMenuPersonajes != null
        && CampaignManager.Instance.scMenuPersonajes.pSel != null
        && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
      if (!mostrarProximoNivel)
      {
        return;
      }
      if (esIngles)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 save DC.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +3 base damage.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 Fervor on kill) or Option B (+2 Burning).</color>"; }
      }
      else if (esPortugues)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 CD de resistencia.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +3 de dano base.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 Fervor ao matar) ou Opcao B (+2 Queimando).</color>"; }
      }
      else
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 DC de salvación.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +3 de daño base.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 Fervor al matar) u Opción B (+2 Ardiendo).</color>"; }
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
        if (objetivos == null || objetivos.Count == 0)
        {
            return base.EsperarPreImpactoAsync(objetivos, casillaOrigenTrampas);
        }

        List<Task> impactos = new List<Task>();
        foreach (var objetivo in objetivos)
        {
            var impacto = CrearProyectil(objetivo);
            if (impacto != null)
            {
                impactos.Add(impacto);
            }
        }

        if (impactos.Count == 0)
        {
            return base.EsperarPreImpactoAsync(objetivos, casillaOrigenTrampas);
        }

        return Task.WhenAll(impactos);
    }

    protected override Task EsperarPostImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        return Task.CompletedTask;
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaOrigenTrampas = null)
    { 
    
     if(obj is Unidad) //Acá van los efectos a Unidades.
     {
       Unidad objetivo = (Unidad)obj;
       float defensaObjetivo = objetivo.ObtenerdefensaActual();float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
       
      
       int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarPoder, bonusAtaque, criticoRango, objetivo, 0); 
            
     
       if(resultadoTirada == -1)
       {//PIFIA 
         print("Pifia");
         LiturgiaFx.LlamaDivina(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), -1);
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
         //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
       scEstaUnidad.EstablecerAPActualA(0);
       }
       else if (resultadoTirada == 0)
       {//FALLO
         print("Fallo");
         LiturgiaFx.LlamaDivina(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), 0);
         objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

       }
       else if (resultadoTirada == 1)
       {//ROCE
         print("Roce");
         LiturgiaFx.LlamaDivina(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), 1);
         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+danioFijo+scEstaUnidad.mod_CarPoder;

         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         EfectoAdicional(objetivo);

         danio -= danio/2; //Reduce 50% por roce

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);


       }
       else if (resultadoTirada == 2)
       {//GOLPE
         print("Golpe");
         LiturgiaFx.LlamaDivina(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), 2);

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+danioFijo+scEstaUnidad.mod_CarPoder;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         EfectoAdicional(objetivo);
         

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

       }
       else if (resultadoTirada == 3)
       {//CRITICO
         print("Crítico");
         LiturgiaFx.LlamaDivina(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), 3);

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+danioFijo+scEstaUnidad.mod_CarPoder;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
         EfectoAdicional(objetivo);
      
         objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
       }
     
        objetivo.AplicarDebuffPorAtaquesreiterados(1);

       
        objVerMurio = objetivo;

        if(NIVEL == 4)
        {Invoke("ChequearMurio", 1.5f);}



       }   
     else if (obj is Obstaculo) //Acá van los efectos a Obstaculos
     {
       Obstaculo objetivo = (Obstaculo)obj;
       LiturgiaFx.LlamaDivina(scEstaUnidad, LiturgiaFx.Centro(objetivo), 2);
       //---


       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+danioFijo+scEstaUnidad.mod_CarPoder;
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
       
       objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }

    Unidad objVerMurio;
    void ChequearMurio()
    {
        if(objVerMurio == null)
        {
          scEstaUnidad.gameObject.GetComponent<ClasePurificadora>().CambiarFervor(1);
          BattleManager.Instance.EscribirLog(
            TRADU.i.Traducir(scEstaUnidad.uNombre) + " " +
            TRADU.i.Traducir("gana 1 Fervor por matar con ") +
            TRADU.i.Traducir(nombre) + ".");
        }
        else if(objVerMurio.HP_actual < 1)
        {
          scEstaUnidad.gameObject.GetComponent<ClasePurificadora>().CambiarFervor(1);
          BattleManager.Instance.EscribirLog(
            TRADU.i.Traducir(scEstaUnidad.uNombre) + " " +
            TRADU.i.Traducir("gana 1 Fervor por matar con ") +
            TRADU.i.Traducir(nombre) + ".");
        }
    }
    
    private Task CrearProyectil(object objetivo)
    {
        if (objetivo == null)
        {
            return Task.CompletedTask;
        }

        return LanzarProyectilAsync(objetivo);
    }

    private async Task LanzarProyectilAsync(object objetivo)
    {
        await BattleManager.DelayCombateAsync(200);

        GameObject flechaPrefab = BattleManager.Instance.contenedorPrefabs.LlamaDivina;
        if (flechaPrefab == null)
        {
            await BattleManager.DelayCombateAsync(200);
            return;
        }

        GameObject proyectil = AudioClases.Proyectil(scEstaUnidad, nameof(LlamaDivina), flechaPrefab);
        SecuenciaPurificadora.Motor(scEstaUnidad)?.purificadora?.SoltarLlama();
        VFXSoloSonido.OcultarVisuales(proyectil);
        ArrowFlight flight = proyectil.GetComponent<ArrowFlight>();

        Transform destino = null;
        if (objetivo is Unidad unidad)
        {
            destino = unidad.transform;
        }
        else if (objetivo is Obstaculo obstaculo)
        {
            destino = obstaculo.transform;
        }

        if (flight != null && destino != null)
        {
            flight.Configure(transform, destino, 0.22f, 5.7f);
            LiturgiaFx.Vuelo(scEstaUnidad, proyectil.transform);
            await flight.EsperarImpactoAsync();
        }
        else
        {
            await BattleManager.DelayCombateAsync(200);
        }
    }
    void EfectoAdicional(Unidad objetivo)
    { 

      int DC = (int)(8+scEstaUnidad.mod_CarPoder);

      if(NIVEL > 1){DC++;}
      if(objetivo.TiradaSalvacion(1, DC))
     {
       if(objetivo.TieneTag("Nomuerto") || objetivo.TieneTag("Etereo")) // Si los nomuertos no se salvan los mata.
       {
          if(objetivo.HP_actual > 0)
          {
           objetivo.RecibirDanio(objetivo.mod_maxHP+1,10, false, scEstaUnidad); //Muerte instantanea
          }
       }
       else
       {
         int stacksArdiendo = 3 + (NIVEL == 5 ? 2 : 0);
         Estados.Aplicar_Ardiendo(objetivo, stacksArdiendo, scEstaUnidad);
       }


     }



      
    }

    void VFXAplicar(GameObject objetivo)
    {
       //GameObject vfx = Instantiate(VFXenObjetivo, objetivo.transform.position, objetivo.transform.rotation); 

    }
   
    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lObjetivosPosibles.Clear();
      
      
      
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasRango(hAlcance,hAncho);
    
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

   
}
