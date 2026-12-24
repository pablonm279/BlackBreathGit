using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class CorteHorizontal : Habilidad
{
    // Mantener el gesto hasta que termine de caer el peso antes del regreso.
    protected override int DelayPostImpactoMeleeMs =>
        SecuenciaCaballero.Motor(scEstaUnidad)?.UsaSecuenciaCaballero == true
            ? Mathf.Max(345, base.DelayPostImpactoMeleeMs) : base.DelayPostImpactoMeleeMs;

   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    private int BonusAtaqueTotal => bonusAtaque + (NIVEL > 2 ? 1 : 0);
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


  public override void Awake()
  {
    nombre = "Corte Horizontal";
    IDenClase = 3;
    costoAP = 4;
    costoPM = 0;
    Usuario = this.gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = true;
    enArea = 0;
    esforzable = 1;
    esCargable = false;
    esMelee = true;
    esHostil = true;
    cooldownMax = 2;
    bAfectaObstaculos = true;

    targetEspecial = 4;

    bonusAtaque = 0; // El +1 de nivel 3 se suma en BonusAtaqueTotal (en Awake NIVEL todavía no está asignado).
    XdDanio = 2;
    daniodX = 6; //2d6
    tipoDanio = 2; //Cortante
    criticoRangoHab = 0;

    imHab = Resources.Load<Sprite>("imHab/Caballero_CorteHorizontal");

    ActualizarDescripcion();
      
     tipoPorcentaje = 1;
      
    }

    public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
      var statsUI = ObtenerStatsDescripcionUI();

      int fuerzaActual = statsUI.Fuerza;
      int ataqueActual = statsUI.Ataque;
      int criticoMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
      int danioFijo = NIVEL > 1 ? 2 : 0;
      int dcSangrado = NIVEL == 5 ? 13 : 12;
      int sangradoAplicado = NIVEL == 5 ? 4 : 3;
      string rangoDanio = FormatearRangoDados(XdDanio, daniodX, danioFijo);
      int pifiaPorcentaje = 10;
      int criticoPorcentaje = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
      int modificadorAtaqueExtra = ataqueActual + BonusAtaqueTotal;
      string ataqueTxt = modificadorAtaqueExtra == 0
        ? string.Empty
        : modificadorAtaqueExtra > 0 ? $" + {modificadorAtaqueExtra}" : $" - {Mathf.Abs(modificadorAtaqueExtra)}";
      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string colorFuerza = "#d9822b";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
      string iconoSangrado = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_sangrano\"></voffset></size><space=-0.35em>";
      string costoSuperior = cooldownMax > 0
        ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
        : $"{costoAP} {iconoAP}";

      string bonusAtaqueTxt = BonusAtaqueTotal >= 0 ? $" + {BonusAtaqueTotal}" : $" - {Mathf.Abs(BonusAtaqueTotal)}";
      string lineaSalvacionEs = ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Fortaleza, dcSangrado);
      string lineaSalvacionEn = ConstruirLineaSalvacion(true, TipoSalvacionDescripcion.Fortaleza, dcSangrado);

      string tituloEs = "Corte Horizontal I";
      string tituloEn = "Horizontal Slash I";
      string tituloPt = "Corte Horizontal I";
      string tituloZh = "横斩 I";
      if (NIVEL == 2) { tituloEs = "Corte Horizontal II"; tituloEn = "Horizontal Slash II"; }
      if (NIVEL == 3) { tituloEs = "Corte Horizontal III"; tituloEn = "Horizontal Slash III"; }
      if (NIVEL == 4) { tituloEs = "Corte Horizontal IV a"; tituloEn = "Horizontal Slash IV a"; }
      if (NIVEL == 5) { tituloEs = "Corte Horizontal IV b"; tituloEn = "Horizontal Slash IV b"; }
      if (NIVEL == 2) { tituloPt = "Corte Horizontal II"; }
      if (NIVEL == 3) { tituloPt = "Corte Horizontal III"; }
      if (NIVEL == 4) { tituloPt = "Corte Horizontal IV a"; }
      if (NIVEL == 5) { tituloPt = "Corte Horizontal IV b"; }
      if (NIVEL == 2) { tituloZh = "横斩 II"; }
      if (NIVEL == 3) { tituloZh = "横斩 III"; }
      if (NIVEL == 4) { tituloZh = "横斩 IV a"; }
      if (NIVEL == 5) { tituloZh = "横斩 IV b"; }

      if (esIngles)
      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Strength ({fuerzaActual})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
        string danioCortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "Slashing damage", "dano_cortante");
        string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortitude", "ic_fortaleza");
        string sangrado = TerminoDescripcion(TerminoDescripcionId.Sangrado, "Bleed", "Estado_sangrano");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "+2 damage."; }
          else if (NIVEL == 2) { proximaMejora = "+1 Attack Roll bonus."; }
          else if (NIVEL == 3) { proximaMejora = "Option A: removes the former Valour cost.\nOption B: +1 Save DC and +1 Bleed."; }
        }

        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          tituloEn,
          "Sweeps the greatsword across the frontal line and may inflict Bleed.",
          new[]
          {
            LineaDescripcion("Target", "All units and obstacles in the 3-wide frontal area"),
            LineaDescripcion("Effect", $"On hit, deals {rangoDanio} + {fuerza} as {danioCortante}."),
            LineaDescripcion("Attack Roll", $"1d20 + {fuerza}{ataqueTxt} vs {defensa}. Fumble: {pifiaPorcentaje}%. {critico}: {criticoPorcentaje}%.", 1),
            LineaDescripcion("Save", $"{fortaleza} vs DC {dcSangrado}", 1),
            LineaDescripcion("Failed save", $"Gains +{sangradoAplicado} {sangrado}.", 1)
          },
          proximaMejora,
          mostrarIconoMelee: true);
        return;
      }

      if (esChino)
      {
        string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"力量（{fuerzaActual}）");
        string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
        string danoCortanteZh = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "斩击伤害", "dano_cortante");
        string fortalezaZh = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "坚韧", "ic_fortaleza");
        string sangradoZh = TerminoDescripcion(TerminoDescripcionId.Sangrado, "流血", "Estado_sangrano");
        string criticoZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
        string proxZh = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proxZh = "伤害 +2。"; }
          else if (NIVEL == 2) { proxZh = "攻击检定加成 +1。"; }
          else if (NIVEL == 3) { proxZh = "选项A：移除原有的勇气消耗。\n选项B：豁免难度 +1，流血 +1。"; }
        }

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(tituloZh, "挥动巨剑横扫正面区域，可能造成流血。", new[]
        {
          LineaDescripcion("目标", "正面 3 格宽区域内的所有单位和障碍物"),
          LineaDescripcion("效果", $"命中时造成 {rangoDanio} + {fuerzaZh} 点{danoCortanteZh}。"),
          LineaDescripcion("攻击检定", $"1d20 + {fuerzaZh}{ataqueTxt}，对抗{defensaZh}。大失败：{pifiaPorcentaje}%。{criticoZh}：{criticoPorcentaje}%。", 1),
          LineaDescripcion("豁免", $"{fortalezaZh} 豁免，对抗难度 {dcSangrado}", 1),
          LineaDescripcion("豁免失败", $"叠加 +{sangradoAplicado} 层{sangradoZh}。", 1)
        }, proxZh, mostrarIconoMelee: true);
        return;
      }

      if (esPortugues)
      {
        string forca = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Força ({fuerzaActual})");
        string defesa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
        string danoCortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "dano Cortante", "dano_cortante");
        string fortitude = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortitude", "ic_fortaleza");
        string sangramento = TerminoDescripcion(TerminoDescripcionId.Sangrado, "Sangramento", "sangrado");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nível: +2 de dano."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nível: +1 na Rolagem de Ataque."; }
          else if (NIVEL == 3) { proximaMejora = "Opção A: remove o antigo custo de Valentia.\nOpção B: +1 CD da salvaguarda e +1 Sangramento."; }
        }
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(tituloPt, "Executa um amplo corte frontal com a espada grande.", new[]
        {
          LineaDescripcion("Alvo", "Todas as unidades e obstáculos na área frontal de 3 casas de largura"),
          LineaDescripcion("Efeito", $"Ao acertar, causa {rangoDanio} + {forca} como {danoCortante}."),
          LineaDescripcion("Rolagem de Ataque", $"1d20 + {forca}{ataqueTxt} vs {defesa}. Falha crítica: {pifiaPorcentaje}%. {critico}: {criticoPorcentaje}%.", 1),
          LineaDescripcion("Salvaguarda", $"{fortitude} vs CD {dcSangrado}", 1),
          LineaDescripcion("Falha", $"Recebe +{sangradoAplicado} {sangramento}.", 1)
        }, proximaMejora, mostrarIconoMelee: true);
        return;
      }

      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Fuerza ({fuerzaActual})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
        string danoCortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "daño Cortante", "dano_cortante");
        string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, "Fortaleza", "ic_fortaleza");
        string sangrado = TerminoDescripcion(TerminoDescripcionId.Sangrado, "Sangrado", "sangrado");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) { proximaMejora = "Próximo nivel: +2 de daño."; }
          else if (NIVEL == 2) { proximaMejora = "Próximo nivel: +1 a la Tirada de Ataque."; }
          else if (NIVEL == 3) { proximaMejora = "Opción A: elimina el antiguo costo de Valentía.\nOpción B: +1 CD de salvación y +1 Sangrado."; }
        }
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(tituloEs, "Ejecuta un amplio corte frontal con el mandoble.", new[]
        {
          LineaDescripcion("Objetivo", "Todas las unidades y obstáculos en el área frontal de 3 casillas de ancho"),
          LineaDescripcion("Efecto", $"Al impactar, inflige {rangoDanio} + {fuerza} como {danoCortante}."),
          LineaDescripcion("Tirada de Ataque", $"1d20 + {fuerza}{ataqueTxt} vs {defensa}. Pifia: {pifiaPorcentaje}%. {critico}: {criticoPorcentaje}%.", 1),
          LineaDescripcion("Salvación", $"{fortaleza} vs CD {dcSangrado}", 1),
          LineaDescripcion("Salvación fallida", $"Obtiene +{sangradoAplicado} {sangrado}.", 1)
        }, proximaMejora, mostrarIconoMelee: true);
        return;
      }

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += "<b>Type:</b> Melee\n";
        cuerpo += "<b>Target:</b> Front area (3 width)\n";
        cuerpo += $"<b>Roll:</b> 1d20 + <color=#ea0606>Strength ({fuerzaActual})</color>  {bonusAtaqueTxt} vs Defense. Fumble: 1-2. Crit: {criticoMin}-20\n";
        cuerpo += danioFijo > 0
          ? $"<b>Damage:</b> 2d6 + {danioFijo} + <color=#ea0606>Strength ({fuerzaActual})</color> | <b>Type:</b> Slashing\n"
          : $"<b>Damage:</b> 2d6 + <color=#ea0606>Strength ({fuerzaActual})</color> | <b>Type:</b> Slashing\n";
        cuerpo += $"{lineaSalvacionEn}\n";
        cuerpo += $"<b>On failed save:</b> +{sangradoAplicado} Bleed";
      }
      else if (esPortugues)
      {
        cuerpo += "<b>Tipo:</b> Corpo a corpo\n";
        cuerpo += "<b>Alvo:</b> Area frontal (3 de largura)\n";
        cuerpo += $"<b>Rolagem:</b> 1d20 + <color=#ea0606>Forca ({fuerzaActual})</color> + Ataque ({ataqueActual}){bonusAtaqueTxt} vs Defesa. Falha critica: 1-2. Critico: {criticoMin}-20\n";
        cuerpo += danioFijo > 0
          ? $"<b>Dano:</b> 2d6 + {danioFijo} + <color=#ea0606>Forca ({fuerzaActual})</color> | <b>Tipo:</b> Cortante\n"
          : $"<b>Dano:</b> 2d6 + <color=#ea0606>Forca ({fuerzaActual})</color> | <b>Tipo:</b> Cortante\n";
        cuerpo += $"{lineaSalvacionEs}\n";
        cuerpo += $"<b>Se falhar na resistencia:</b> +{sangradoAplicado} Sangramento";
      }
      else
      {
        cuerpo += "<b>Tipo:</b> Melee\n";
        cuerpo += "<b>Objetivo:</b> Área frontal (3 de ancho)\n";
        cuerpo += $"<b>Tirada:</b> 1d20 + <color=#ea0606>Fue ({fuerzaActual})</color> + Ataque ({ataqueActual}){bonusAtaqueTxt} vs Defensa. Pifia: 1-2. Crítico: {criticoMin}-20\n";
        cuerpo += $"<b>Daño:</b> {rangoDanio} + <color=#ea0606>Fue ({fuerzaActual})</color> | <b>Tipo:</b> Cortante\n";
        cuerpo += $"{lineaSalvacionEs}\n";
        cuerpo += $"<b>Si falla TS:</b> +{sangradoAplicado} Sangrado";
      }

      string costos = esIngles
        ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM}\n- Effortable: Yes ({esforzable})"
        : esPortugues
          ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM}\n- Esforcavel: Sim ({esforzable})"
        : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM}\n- Esforzable: Si ({esforzable})";

      txtDescripcion = ConstruirDescripcionEstandar(
        esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs,
        esIngles
          ? "The Knight sweeps the greatsword through the front line."
          : esPortugues
            ? "O Cavaleiro varre a linha frontal com a espada montante."
          : "El Caballero barre la linea frontal con el mandoble.",
        cuerpo,
        costos,
        "#5dade2");

      string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
      string subtitulo = esIngles
        ? "Melee sweep that hits the front area and can apply bleed."
        : esPortugues
          ? "Varredura corpo a corpo que atinge a área frontal e pode aplicar sangramento."
          : "Barrido melee que golpea el área frontal y puede aplicar sangrado.";

      string cuerpoFormato = "";
      if (esIngles)
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Melee area attack</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>Front area, 3 tiles wide</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Roll:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Strength ({fuerzaActual})</color>{ataqueTxt} vs Defense. Fumble: {pifiaPorcentaje}%. Crit: {criticoPorcentaje}%</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Strength ({fuerzaActual})</color>. Type: Slashing</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Fortitude vs DC {dcSangrado}</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>On failed save:</b></color> <color={colorValor}>{iconoSangrado} +{sangradoAplicado} Bleed</color>";
      }
      else if (esPortugues)
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque corpo a corpo em área</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>Área frontal, 3 casas de largura</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Rolagem:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Força ({fuerzaActual})</color>{ataqueTxt} vs Defesa. Falha crítica: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Força ({fuerzaActual})</color>. Tipo: Cortante</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Resistência:</b></color> <color={colorValor}>Fortaleza vs CD {dcSangrado}</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Se falhar:</b></color> <color={colorValor}>{iconoSangrado} +{sangradoAplicado} Sangramento</color>";
      }
      else
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque melee en área</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>Área frontal, 3 casillas de ancho</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Tirada:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>{ataqueTxt} vs Defensa. Pifia: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>. Tipo: Cortante</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Fortaleza vs DC {dcSangrado}</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Si falla:</b></color> <color={colorValor}>{iconoSangrado} +{sangradoAplicado} Sangrado</color>";
      }

      txtDescripcion =
        $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
        $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
        "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
        cuerpoFormato;

      bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
      if (!mostrarProximoNivel)
      {
        return;
      }

      if (esIngles)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +2 damage.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 attack roll bonus.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (-1 Valour Cost) or Option B (+1 Save DC and +1 Bleed).</color>"; }
      }
      else if (esPortugues)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nível: +2 de dano.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nível: +1 no bônus de ataque.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nível: Opção A (-1 custo de Valentia) ou Opção B (+1 CD e +1 Sangramento).</color>"; }
      }
      else
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +2 de daño.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 al bono de ataque.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (-1 costo de Valentía) u Opción B (+1 DC y +1 Sangrado).</color>"; }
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
    
    
    protected override async Task ResolverInterno(List<object> Objetivos, Casilla cas)
    {
        BattleManager batalla = BattleManager.Instance;
        Casilla seleccion = cas != null ? cas : batalla.casillaClickHabilidad;
        Casilla centro = seleccion != null ? seleccion : ObtenerCentroSinSeleccion(Objetivos);
        if (seleccion != null)
        {
            Objetivos = new List<object>(3);
            AgregarObjetivo(Objetivos, ObtenerCasillaDelTajo(centro, -1));
            AgregarObjetivo(Objetivos, centro);
            AgregarObjetivo(Objetivos, ObtenerCasillaDelTajo(centro, 1));
        }

        Casilla llegada = ObtenerCasillaAnterior(centro, scEstaUnidad.CasillaPosicion);
        bool puedeAproximarse = llegada != null && !batalla.DebeRestringirMeleePorInmovilizacion(scEstaUnidad, esMelee)
            && batalla.TryFiltrarObjetivosHostilesPorProvocacion(scEstaUnidad, esHostil, Objetivos, out _);
        if (!puedeAproximarse)
        {
            await base.ResolverInterno(Objetivos, centro);
            return;
        }

        MeleeApproachMover acercamiento = MeleeApproachMover.ObtenerOCrear(scEstaUnidad);
        bool hizoAproximacion = false;
        batalla.bOcupado = true;
        try
        {
            hizoAproximacion = await acercamiento.PrepararAproximacionAlCentroAsync(llegada, centro);
            await base.ResolverInterno(Objetivos, centro);
        }
        finally
        {
            try
            {
                if (hizoAproximacion)
                {
                    batalla.bOcupado = true;
                    await acercamiento.VolverAPosicionInicialAsync();
                }
            }
            finally
            {
                batalla.bOcupado = false;
            }
        }
    }

    internal static Casilla ObtenerCasillaAnterior(Casilla centro, Casilla origen)
    {
        if (centro == null || origen == null) return null;

        const int primeraColumna = 3;
        bool cruzaLineaCentral = centro.posX == primeraColumna;
        GameObject ladoObj = cruzaLineaCentral ? origen.ladoGO : centro.ladoGO;
        LadoManager lado = ladoObj != null ? ladoObj.GetComponent<LadoManager>() : null;
        int columna = cruzaLineaCentral ? primeraColumna : centro.posX + 1;
        return lado != null ? lado.ObtenerCasillaPorIndex(columna, centro.posY) : null;
    }

    internal static Casilla ObtenerCasillaDelTajo(Casilla centro, int desplazamiento)
    {
        LadoManager lado = centro.ladoGO != null ? centro.ladoGO.GetComponent<LadoManager>() : null;
        return lado != null ? lado.ObtenerCasillaPorIndex(centro.posX, centro.posY + desplazamiento) : null;
    }

    private Casilla ObtenerCentroSinSeleccion(List<object> objetivos)
    {
        Casilla origen = scEstaUnidad.CasillaPosicion;
        if (origen == null || origen.ladoOpuesto == null) return null;
        LadoManager lado = origen.ladoOpuesto.GetComponent<LadoManager>();
        if (lado == null) return null;

        if (objetivos != null)
        {
            foreach (object objetivo in objetivos)
            {
                Casilla casilla = objetivo is Unidad unidad ? unidad.CasillaPosicion : (objetivo as Obstaculo)?.CasillaPosicion;
                if (casilla != null && casilla.lado != origen.lado)
                {
                    int fila = Mathf.Abs(casilla.posY - origen.posY) <= 1 ? origen.posY : casilla.posY;
                    return lado.ObtenerCasillaPorIndex(casilla.posX, fila);
                }
            }
        }

        return lado.ObtenerCasillaPorIndex(2, origen.posY);
    }

    private static void AgregarObjetivo(List<object> objetivos, Casilla casilla)
    {
        if (casilla == null || casilla.Presente == null) return;
        if (casilla.Presente.TryGetComponent(out Unidad unidad))
            objetivos.Add(unidad);
        else if (casilla.Presente.TryGetComponent(out Obstaculo obstaculo))
            objetivos.Add(obstaculo);
    }

    protected override async Task EsperarPreImpactoAsync(List<object> objetivos, Casilla centro)
    {
        await base.EsperarPreImpactoAsync(objetivos, centro);
        CorteHorizontalVFX.Tajo(scEstaUnidad, centro);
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
       int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, BonusAtaqueTotal, criticoRango, objetivo, 1/*!!1 solo en caballero*/); // En habilidades caballero +1 a pifia, debilidad de Caballero
       AudioCaballero.Impacto("Barrido", resultadoTirada);
       print("Resultado tirada "+resultadoTirada);


      if (resultadoTirada == -1)
      {//PIFIA 
        print("Pifia");
        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
        //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
        scEstaUnidad.EstablecerAPActualA(0);
      }
      else if (resultadoTirada == 0)
      {//FALLO
        print("Fallo");
        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

      }
      else if (resultadoTirada == 1)
      {//ROCE
        print("Roce");
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza;

        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
        if (NIVEL > 1) { danio += 2; }

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

        EfectoAdicional(objetivo);
        VFXAplicar(objetivo.gameObject);

      }
      else if (resultadoTirada == 2)
      {//GOLPE
        print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
        if (NIVEL > 1) { danio += 2; }

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

        EfectoAdicional(objetivo);
        VFXAplicar(objetivo.gameObject);

      }
      else if (resultadoTirada == 3)
      {//CRITICO
        print("Crítico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
        if (NIVEL > 1) { danio += 2; }

        objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);

        EfectoAdicional(objetivo);
        VFXAplicar(objetivo.gameObject, true);
      }
     
        objetivo.AplicarDebuffPorAtaquesreiterados(1);
       }   
     else if (obj is Obstaculo) //Acá van los efectos a Obstaculos
     {
       Obstaculo objetivo = (Obstaculo)obj;
       //---


       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
       
       objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }
    void EfectoAdicional(Unidad Objetivo)
    {
       if(NIVEL !=5)
       {
        if(Objetivo.TiradaSalvacion(1, 12))
        {
           Estados.Aplicar_Sangrado(Objetivo, 3, scEstaUnidad);
            
        }
       }else //Si es nivel 4b, +1DC sangrado +1 stack
       {
         if(Objetivo.TiradaSalvacion(1, 13))
        {
          Estados.Aplicar_Sangrado(Objetivo, 4, scEstaUnidad);
            
        }
       }
    }
    void VFXAplicar(GameObject objetivo, bool critico = false)
  {
    // Impacto leve procedural sobre cada afectado (reemplaza al prefab VFX_CorteHorizontalImpacto).
    CorteHorizontalVFX.Impacto(objetivo.GetComponent<Unidad>(), critico);
  }
    //Provisorio
  private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lCasillasafectadas.Clear();
      lObjetivosPosibles.Clear();
      lObstaculosPosibles.Clear();
      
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
      List<Casilla> alCasillasafectadas = Origen.ObtenerCasillasRango(2+rangoPlus,0);
    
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
            
             if(calculo == 0)
             {
               casillasAdyacentesyFrenteColumna1.Add(cas);
             }
          }

          if(cas.posX == 2) //Columna 2 (medio)
          {
             int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal
            
             if(calculo == 0)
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






