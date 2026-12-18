using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class Instatransporte : Habilidad
{


  [SerializeField] private GameObject VFXenObjetivo;

    public override void  Awake()
    {
    nombre = "Instatransporte";
    IDenClase = 3;
    costoAP = 1;
    costoPM = 1;
    Usuario = this.gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    esHostil = false;
    cooldownMax = 5;
    if (NIVEL > 1) { cooldownMax--; }
    bAfectaObstaculos = false;
    poneTrampas = true;

    imHab = Resources.Load<Sprite>("imHab/Canalizador_Instatransporte");




  }

  public override void ActualizarDescripcion()
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
    bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;

    string tituloEs = "Instatransporte I";
    string tituloEn = "Instatransport I";
    string tituloPt = "Instatransporte I";
    string tituloZh = "瞬间传送 I";
    if (NIVEL == 2) { tituloEs = "Instatransporte II"; tituloEn = "Instatransport II"; }
    if (NIVEL == 3) { tituloEs = "Instatransporte III"; tituloEn = "Instatransport III"; }
    if (NIVEL == 4) { tituloEs = "Instatransporte IV a"; tituloEn = "Instatransport IV a"; }
    if (NIVEL == 5) { tituloEs = "Instatransporte IV b"; tituloEn = "Instatransport IV b"; }
    if (NIVEL == 2) { tituloPt = "Instatransporte II"; }
    if (NIVEL == 3) { tituloPt = "Instatransporte III"; }
    if (NIVEL == 4) { tituloPt = "Instatransporte IV a"; }
    if (NIVEL == 5) { tituloPt = "Instatransporte IV b"; }
    if (NIVEL == 2) { tituloZh = "瞬间传送 II"; }
    if (NIVEL == 3) { tituloZh = "瞬间传送 III"; }
    if (NIVEL == 4) { tituloZh = "瞬间传送 IV a"; }
    if (NIVEL == 5) { tituloZh = "瞬间传送 IV b"; }

    int alcance = NIVEL > 2 ? 4 : 3;
    int bonusEvasion = NIVEL == 5 ? 2 : 1;
    int duracionResiduo = NIVEL == 4 ? 3 : 2;
    int bonusDanioArcano = NIVEL > 1 ? 4 : 3;
    int apRestaurado = NIVEL > 2 ? 2 : 1;
    if (esIngles)
    {
      string residuo = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, "Energy Residues", "Estado_acumularenergia");
      string danioArcano = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "Arcane damage", "dano_arcano");
      string danioArcanoSinIcono = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "Arcane damage");
      string evasion = TerminoDescripcion(TerminoDescripcionId.Evasion, "Evasion", "Estado_evasion");
      string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
      string patronResiduos = NIVEL == 4
        ? "on all adjacent tiles"
        : "on adjacent tiles in a + shape";
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "-1 cooldown."; }
        else if (NIVEL == 2) { proximaMejora = "+1 targeting range."; }
        else if (NIVEL == 3) { proximaMejora = "Option A: creates residues on all adjacent tiles.\nOption B: +1 Evasion."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaIngles(
        tituloEn,
        "Teleports to an empty tile and leaves volatile Energy Residues at the destination.",
        new[]
        {
          LineaDescripcion("Target", "1 empty tile"),
          LineaDescripcion("Effect", "Teleports to the target tile and destroys traps on it."),
          LineaDescripcion("Residues", $"Creates {residuo} {patronResiduos}; they last {duracionResiduo} turns."),
          LineaDescripcion("On contact", $"Gains +1 Attack and +{bonusDanioArcano} {danioArcano} ({duracionResiduo} turns); restores {apRestaurado} {ap}.", 1),
          LineaDescripcion("Channeler", "Also restores 1-8 HP.", 2),
          LineaDescripcion("Other units", $"Also suffer 1-8 {danioArcanoSinIcono}.", 2),
          LineaDescripcion("Self", $"Gains +{bonusEvasion} {evasion}.")
        },
        proximaMejora);
      return;
    }
    if (esChino)
    {
      string residuoZh = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, "能量残留", "Estado_acumularenergia");
      string danioArcanoZh = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "奥术伤害", "dano_arcano");
      string danioArcanoSinIconoZh = TerminoDescripcion(TerminoDescripcionId.DanioArcano, "奥术伤害");
      string evasionZh = TerminoDescripcion(TerminoDescripcionId.Evasion, "闪避", "Estado_evasion");
      string apZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "行动点", "ap");
      string patronResiduosZh = NIVEL == 4 ? "在所有相邻格子上" : "在呈十字形的相邻格子上";
      string proximaMejoraZh = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejoraZh = "冷却时间 -1。"; }
        else if (NIVEL == 2) { proximaMejoraZh = "可选目标距离 +1。"; }
        else if (NIVEL == 3) { proximaMejoraZh = "选项A：在所有相邻格子上生成残留。\n选项B：闪避 +1。"; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloZh,
        "传送到一个空格子，并在目的地留下不稳定的能量残留。",
        new[]
        {
          LineaDescripcion("目标", "1 个空格子"),
          LineaDescripcion("效果", "传送到目标格子，并摧毁其上的陷阱。"),
          LineaDescripcion("残留", $"{patronResiduosZh}生成{residuoZh}；持续 {duracionResiduo} 回合。"),
          LineaDescripcion("接触时", $"获得 +1 攻击，{danioArcanoZh} +{bonusDanioArcano}（持续 {duracionResiduo} 回合）；恢复 {apRestaurado} 点{apZh}。", 1),
          LineaDescripcion("引导者", "同时恢复 1-8 点生命值。", 2),
          LineaDescripcion("其他单位", $"同时受到 1-8 点{danioArcanoSinIconoZh}。", 2),
          LineaDescripcion("自身", $"获得 +{bonusEvasion} {evasionZh}。")
        },
        proximaMejoraZh);
      return;
    }
    {
      bool pt = esPortugues;
      string residuo = TerminoDescripcion(TerminoDescripcionId.ResiduoEnergetico, pt ? "Resíduos Energéticos" : "Residuos Energéticos", "Estado_acumularenergia");
      string danioArcano = TerminoDescripcion(TerminoDescripcionId.DanioArcano, pt ? "dano Arcano" : "daño Arcano", "dano_arcano");
      string danioArcanoSinIcono = TerminoDescripcion(TerminoDescripcionId.DanioArcano, pt ? "dano Arcano" : "daño Arcano");
      string evasion = TerminoDescripcion(TerminoDescripcionId.Evasion, pt ? "Evasão" : "Evasión", "Estado_evasion");
      string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
      string patronResiduosLocalizado = NIVEL == 4 ? (pt ? "em todas as casas adjacentes" : "en todas las casillas adyacentes") : (pt ? "nas casas adjacentes em forma de +" : "en las casillas adyacentes en forma de +");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "-1 de recarga."; }
        else if (NIVEL == 2) { proximaMejora = pt ? "+1 de alcance de seleção." : "+1 de alcance de selección."; }
        else if (NIVEL == 3) { proximaMejora = pt ? "Opção A: cria resíduos em todas as casas adjacentes.\nOpção B: +1 Evasão." : "Opción A: crea residuos en todas las casillas adyacentes.\nOpción B: +1 Evasión."; }
      }
      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        pt ? tituloPt : tituloEs,
        pt ? "Teletransporta-se para uma casa vazia e deixa Resíduos Energéticos voláteis no destino." : "Se teletransporta a una casilla vacía y deja Residuos Energéticos volátiles en el destino.",
        new[]
        {
          LineaDescripcion(pt ? "Alvo" : "Objetivo", pt ? "1 casa vazia" : "1 casilla vacía"),
          LineaDescripcion(pt ? "Efeito" : "Efecto", pt ? "Teletransporta-se para a casa escolhida e destrói as armadilhas nela." : "Se teletransporta a la casilla elegida y destruye las trampas que contiene."),
          LineaDescripcion(pt ? "Resíduos" : "Residuos", $"{(pt ? "Cria" : "Crea")} {residuo} {patronResiduosLocalizado}; {(pt ? "duram" : "duran")} {duracionResiduo} turnos."),
          LineaDescripcion(pt ? "Ao entrar em contato" : "Al entrar en contacto", $"{(pt ? "Recebe" : "Obtiene")} +1 Ataque {(pt ? "e" : "y")} +{bonusDanioArcano} {danioArcano} ({duracionResiduo} turnos); recupera {apRestaurado} {ap}.", 1),
          LineaDescripcion(pt ? "Canalizador" : "Canalizador", pt ? "Também recupera 1-8 PV." : "También recupera 1-8 PV.", 2),
          LineaDescripcion(pt ? "Outras unidades" : "Otras unidades", $"{(pt ? "Também sofrem" : "También sufren")} 1-8 {danioArcanoSinIcono}.", 2),
          LineaDescripcion(pt ? "Próprio" : "Propio", $"{(pt ? "Recebe" : "Obtiene")} +{bonusEvasion} {evasion}.")
        },
        proximaMejora);
      return;
    }
    string residuosEs = NIVEL == 4
      ? "Genera Residuos Energeticos en todo alrededor del destino."
      : "Genera Residuos Energeticos en cruz adyacente al destino.";
    string residuosEn = NIVEL == 4
      ? "Generates Energy Residues all around the destination."
      : "Generates Energy Residues in an adjacent cross at destination.";
    string residuosPt = NIVEL == 4
      ? "Gera Residuos Energeticos em volta de todo o destino."
      : "Gera Residuos Energeticos em cruz adjacente ao destino.";
    string colorEncabezado = "#44d3ec";
    string colorValor = "#ffffff";
    string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
    string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
    string iconoEvasion = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_evasion\"></voffset></size><space=-0.35em>";
    string iconoEnergia = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_acumularenergia\"></voffset></size><space=-0.35em>";
    string costoSuperior = cooldownMax > 0
      ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
      : $"{costoAP} {iconoAP}";

    string cuerpo = "";
    if (esIngles)
    {
      cuerpo += $"<b>Type:</b> Ranged ({alcance} range)\n";
      cuerpo += "<b>Target:</b> 1 empty tile in range\n";
      cuerpo += "<b>Effect:</b> Instant teleport to target tile\n";
      cuerpo += "<b>On arrival:</b> Destroys traps on destination tile\n";
      cuerpo += $"<b>Extra:</b> {residuosEn}\n";
      cuerpo += $"<b>Self buff:</b> +{bonusEvasion} Evasion";
    }
    else if (esPortugues)
    {
      cuerpo += $"<b>Tipo:</b> Distancia ({alcance} alcance)\n";
      cuerpo += "<b>Alvo:</b> 1 casa vazia em alcance\n";
      cuerpo += "<b>Efeito:</b> Teletransporte instantaneo para a casa alvo\n";
      cuerpo += "<b>Ao chegar:</b> Destroi armadilhas na casa de destino\n";
      cuerpo += $"<b>Extra:</b> {residuosPt}\n";
      cuerpo += $"<b>Buff proprio:</b> +{bonusEvasion} Evasao";
    }
    else
    {
      cuerpo += $"<b>Tipo:</b> Rango ({alcance} alcance)\n";
      cuerpo += "<b>Objetivo:</b> 1 casilla vacia en rango\n";
      cuerpo += "<b>Efecto:</b> Teletransporte instantaneo a la casilla objetivo\n";
      cuerpo += "<b>Al llegar:</b> Destruye trampas en la casilla destino\n";
      cuerpo += $"<b>Extra:</b> {residuosEs}\n";
      cuerpo += $"<b>Buff propio:</b> +{bonusEvasion} Evasion";
    }

    string costos = esIngles
      ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM}"
      : esPortugues
        ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM}"
        : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM}";

    txtDescripcion = ConstruirDescripcionEstandar(
      esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs,
      esIngles
        ? "The Channeler blinks through arcane space and leaves unstable residue behind."
        : esPortugues
          ? "O Canalizador se desloca pelo espaco arcano e deixa residuos instaveis para tras."
        : "El Canalizador se desplaza por el espacio arcano y deja residuo inestable atras.",
      cuerpo,
      costos,
      "#5dade2");

    string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
    string subtitulo = esIngles
      ? $"Teleport to an empty tile and leave {iconoEnergia} Energy Residues."
      : esPortugues
        ? $"Teletransporta para uma casa vazia e deixa {iconoEnergia} Resíduos Energéticos."
        : $"Teletransporta a una casilla vacía y deja {iconoEnergia} Residuos Energéticos.";
    string residuosFormato = esIngles
      ? (NIVEL == 4 ? "All around the destination" : "Adjacent cross at destination")
      : esPortugues
        ? (NIVEL == 4 ? "Ao redor de todo o destino" : "Em cruz adjacente ao destino")
        : (NIVEL == 4 ? "Alrededor de todo el destino" : "En cruz adyacente al destino");

    string cuerpoFormato = "";
    if (esIngles)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Mobility ({alcance} range)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>1 empty tile in range</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Effect:</b></color> <color={colorValor}>Teleport to target tile</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>On arrival:</b></color> <color={colorValor}>Destroys traps on destination tile</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Residues:</b></color> <color={colorValor}>{iconoEnergia} {residuosFormato}</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Self buff:</b></color> <color={colorValor}>{iconoEvasion} +{bonusEvasion} Evasion</color>";
    }
    else if (esPortugues)
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Mobilidade ({alcance} alcance)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>1 casa vazia em alcance</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Efeito:</b></color> <color={colorValor}>Teletransporte para a casa alvo</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Ao chegar:</b></color> <color={colorValor}>Destrói armadilhas na casa de destino</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Resíduos:</b></color> <color={colorValor}>{iconoEnergia} {residuosFormato}</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Buff próprio:</b></color> <color={colorValor}>{iconoEvasion} +{bonusEvasion} Evasão</color>";
    }
    else
    {
      cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Movilidad ({alcance} alcance)</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>1 casilla vacía en rango</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Efecto:</b></color> <color={colorValor}>Teletransporte a la casilla objetivo</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Al llegar:</b></color> <color={colorValor}>Destruye trampas en la casilla destino</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Residuos:</b></color> <color={colorValor}>{iconoEnergia} {residuosFormato}</color>\n";
      cuerpoFormato += $"<color={colorEncabezado}><b>Buff propio:</b></color> <color={colorValor}>{iconoEvasion} +{bonusEvasion} Evasión</color>";
    }

    txtDescripcion =
      $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
      $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
      "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
      cuerpoFormato;

    bool mostrarProximoNivel = EsEscenaCampaña() && CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
    if (!mostrarProximoNivel)
    {
      return;
    }

    if (esIngles)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: -1 cooldown.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 range.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (residues all around) or Option B (+1 Evasion).</color>"; }
    }
    else if (esPortugues)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: -1 recarga.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 alcance.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (residuos em toda volta) ou Opcao B (+1 Evasao).</color>"; }
    }
    else
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 enfriamiento.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 alcance.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (residuos en todo alrededor) u Opción B (+1 Evasion).</color>"; }
    }

  }



  // Preview: casilla de destino + Residuo Energético alrededor (no sobre obstáculos).
  protected override List<Casilla> ObtenerCasillasPreviewIcono(Casilla objetivo)
  {
    return lCasillasafectadas.Contains(objetivo) ? CasillasPreviewConAlrededor(objetivo, NIVEL == 4 ? 2 : 1, true) : null;
  }

  Casilla Origen;
  public override void Activar()
  {
    Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
    ObtenerObjetivos();


    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;

    BattleManager.Instance.scUIContadorAP.MarcarCirculos((int)scEstaUnidad.ObtenerAPActual());



  }



  public async override void AplicarEfectosHabilidad(object obj, int tirada, Casilla cas)
  {
    scEstaUnidad.estado_evasion = 1;
    if (NIVEL == 5) { scEstaUnidad.estado_evasion += 1; }

    float alphaOriginal = scEstaUnidad.ObtenerMultiplicadorAlphaVisual();
    ReproducirVfxSonidoOculto(scEstaUnidad.gameObject);
    CanalizadorVfx.Traslado(scEstaUnidad, true);
    scEstaUnidad.EstablecerMultiplicadorAlphaVisual(Mathf.Min(alphaOriginal, 0.18f));
    

    Trampa[] trampas = cas.transform.GetComponentsInChildren<Trampa>();
    foreach (Trampa trmp in trampas)
    {
      trmp.DestruirTrampa();

    }

    scEstaUnidad.TeletransportarACasilla(cas);
    CanalizadorVfx.Traslado(scEstaUnidad, false);
    
    int alre = 1;
    if (NIVEL == 4) { alre = 2; }
    foreach (Casilla ady in cas.ObtenerCasillasAlrededor(alre))
    {
      if (ady.Presente != null && ady.Presente.GetComponent<Obstaculo>() != null)
      {
        continue;
      }

      ady.AddComponent<ResiduoEnergetico>();
      ady.GetComponent<ResiduoEnergetico>().InicializarCreador(scEstaUnidad, NIVEL);

    }



    await Task.Delay(140);
    if (scEstaUnidad != null)
    {
      scEstaUnidad.EstablecerMultiplicadorAlphaVisual(alphaOriginal);
    }


  }
      void ReproducirVfxSonidoOculto(GameObject objetivo)
    {
      VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_Instatransporte");
      if (VFXenObjetivo == null || objetivo == null) { return; }

    GameObject vfx = AudioClases.Visual(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
    VFXSoloSonido.OcultarVisuales(vfx);
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }

  //Provisorio
  private List<Unidad> lObjetivosPosibles = new List<Unidad>();
  private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();


  private void ObtenerObjetivos()
  {

    lObjetivosPosibles.Clear();
    lCasillasafectadas.Clear();

    List<Casilla> alCasillasafectadas = new List<Casilla>();
    //Casillas Alrededor al origen
    int alre = 3;
    if (NIVEL > 2) { alre++; }
    alCasillasafectadas = Origen.ObtenerCasillasAlrededor(alre);
    alCasillasafectadas.Add(Origen); //Agrega la casilla del caster, para que se pueda targetear

    foreach (Casilla c in alCasillasafectadas)
    {
      c.ActivarCapaColorAzul();
      if (c.Presente != null)
      {
        continue;
      }

      lCasillasafectadas.Add(c);


    }


  }

}
