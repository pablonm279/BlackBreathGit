using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class Fogata : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] int usosBatalla;
  
    
      public override void  Awake()
    {
      nombre = "Fogata";
      IDenClase = 8;
      costoAP = 5;
      if(NIVEL > 2){costoAP--;}
      if(NIVEL == 5){costoAP--;}
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0; 
      esforzable = 2;
      esCargable = false;
      esMelee = false;
      esHostil = false;
      cooldownMax = 7;
      bAfectaObstaculos = false;
      poneTrampas = true;
      
     
      
      imHab = Resources.Load<Sprite>("imHab/Explorador_Fogata");
      ActualizarDescripcion();
    }
  public override void ActualizarDescripcion()
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;

    int trampaUsos = NIVEL > 1 ? 4 : 3;
    string danoTrampa = FormatearRangoDados(1, 3);
    int duracionTrampaTurnos = NIVEL > 1 ? 5 : 4;
    string danoFuego = NIVEL == 4 ? FormatearRangoDados(1, 9) : FormatearRangoDados(1, 6);

    string tituloEs = "Fogata I";
    string tituloEn = "Campfire I";
    string tituloPt = "Fogueira I";
    if (NIVEL == 2) { tituloEs = "Fogata II"; tituloEn = "Campfire II"; }
    if (NIVEL == 3) { tituloEs = "Fogata III"; tituloEn = "Campfire III"; }
    if (NIVEL == 4) { tituloEs = "Fogata IV a"; tituloEn = "Campfire IV a"; }
    if (NIVEL == 5) { tituloEs = "Fogata IV b"; tituloEn = "Campfire IV b"; }
    if (NIVEL == 2) { tituloPt = "Fogueira II"; }
    if (NIVEL == 3) { tituloPt = "Fogueira III"; }
    if (NIVEL == 4) { tituloPt = "Fogueira IV a"; }
    if (NIVEL == 5) { tituloPt = "Fogueira IV b"; }

    string tituloZh = "篝火 I";
    if (NIVEL == 2) { tituloZh = "篝火 II"; }
    if (NIVEL == 3) { tituloZh = "篝火 III"; }
    if (NIVEL == 4) { tituloZh = "篝火 IV a"; }
    if (NIVEL == 5) { tituloZh = "篝火 IV b"; }

    string colorTitulo = "#5dade2";
    string colorEncabezado = "#44d3ec";
    string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
    string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
    string costoSuperior = $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}";

    if (esIngles)
    {
      string danioFuegoConIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "Fire damage", "dano_fuego");
      string danioFuegoSinIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "Fire damage");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "+1 turn duration."; }
        else if (NIVEL == 2) { proximaMejora = "-1 AP cost."; }
        else if (NIVEL == 3) { proximaMejora = "Option A: +1-3 Fire damage to adjacent Explorers' attacks.\nOption B: -1 AP cost."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaIngles(
        tituloEn,
        "Lights a campfire that empowers nearby Explorers' attacks.",
        new[]
        {
          LineaDescripcion("Target", "1 Tile"),
          LineaDescripcion("Effect", "Places a Campfire."),
          LineaDescripcion("On contact", $"Suffers {danoTrampa} {danioFuegoConIcono}.", 1),
          LineaDescripcion("Adjacent Explorers", $"Attacks gain +{danoFuego} {danioFuegoSinIcono}.", 1),
          LineaDescripcion("Duration", $"{duracionTrampaTurnos} turns"),
          LineaDescripcion("Effort", $"Up to {esforzable} AP")
        },
        proximaMejora);
      return;
    }

    if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      string danioFuegoConIconoZh = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "火焰伤害", "dano_fuego");
      string danioFuegoSinIconoZh = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "火焰伤害");
      string proximaMejoraZh = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejoraZh = "持续时间 +1 回合。"; }
        else if (NIVEL == 2) { proximaMejoraZh = "行动点消耗 -1。"; }
        else if (NIVEL == 3) { proximaMejoraZh = "选项A：相邻探索者的攻击额外获得 1-3 点火焰伤害。\n选项B：行动点消耗 -1。"; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloZh,
        "点燃一堆篝火，强化附近探索者的攻击。",
        new[]
        {
          LineaDescripcion("目标", "1 个格子"),
          LineaDescripcion("效果", "放置一堆篝火。"),
          LineaDescripcion("接触时", $"受到 {danoTrampa} 点{danioFuegoConIconoZh}。", 1),
          LineaDescripcion("相邻探索者", $"攻击获得 +{danoFuego} {danioFuegoSinIconoZh}。", 1),
          LineaDescripcion("持续时间", $"{duracionTrampaTurnos} 回合"),
          LineaDescripcion("耗力", $"最多 {esforzable} 点行动点")
        },
        proximaMejoraZh);
      return;
    }

    if (esPortugues)
    {
      string danoFogoComIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "dano de Fogo", "dano_fuego");
      string danoFogoSemIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "dano de Fogo");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "Próximo nível: +1 turno de duração."; }
        else if (NIVEL == 2) { proximaMejora = "Próximo nível: -1 de custo de AP."; }
        else if (NIVEL == 3) { proximaMejora = "Opção A: +1-3 de dano de Fogo aos ataques de Exploradores adjacentes.\nOpção B: -1 de custo de AP."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloPt,
        "Acende uma fogueira que fortalece ataques de Exploradores proximos.",
        new[]
        {
          LineaDescripcion("Alvo", "1 celula"),
          LineaDescripcion("Efeito", "Coloca uma Fogueira."),
          LineaDescripcion("Ao contato", $"Sofre {danoTrampa} {danoFogoComIcono}.", 1),
          LineaDescripcion("Exploradores adjacentes", $"Ataques ganham +{danoFuego} {danoFogoSemIcono}.", 1),
          LineaDescripcion("Duracao", $"{duracionTrampaTurnos} turnos"),
          LineaDescripcion("Esforco", $"Ate {esforzable} AP")
        },
        proximaMejora);
      return;
    }

    {
      string danioFuegoConIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "dano de Fuego", "dano_fuego");
      string danioFuegoSinIcono = TerminoDescripcion(TerminoDescripcionId.DanioFuego, "dano de Fuego");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) { proximaMejora = "Próximo nivel: +1 turno de duración."; }
        else if (NIVEL == 2) { proximaMejora = "Próximo nivel: -1 de costo de AP."; }
        else if (NIVEL == 3) { proximaMejora = "Opción A: +1-3 de daño de Fuego a los ataques de Exploradores adyacentes.\nOpción B: -1 de costo de AP."; }
      }

      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloEs,
        "Enciende una fogata que potencia ataques de Exploradores cercanos.",
        new[]
        {
          LineaDescripcion("Objetivo", "1 casilla"),
          LineaDescripcion("Efecto", "Coloca una Fogata."),
          LineaDescripcion("Al contacto", $"Sufre {danoTrampa} {danioFuegoConIcono}.", 1),
          LineaDescripcion("Exploradores adyacentes", $"Los ataques ganan +{danoFuego} {danioFuegoSinIcono}.", 1),
          LineaDescripcion("Duracion", $"{duracionTrampaTurnos} turnos"),
          LineaDescripcion("Esfuerzo", $"Hasta {esforzable} AP")
        },
        proximaMejora);
      return;
    }

    string cuerpo = "";
    if (esIngles)
    {
      cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Utility\n";
      cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> Adjacent tile\n";
      cuerpo += $"<color={colorEncabezado}><b>Duration:</b></color> {duracionTrampaTurnos} turns\n";
      cuerpo += $"<color={colorEncabezado}><b>On step on:</b></color> {danoTrampa} fire damage\n";
      cuerpo += $"<color={colorEncabezado}><b>Adjacent Explorers:</b></color> attacks gain +{danoFuego} fire damage\n";
      cuerpo += $"<color={colorEncabezado}><b>Effortable:</b></color> yes ({esforzable})";
    }
    else if (esPortugues)
    {
      cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Utilidade\n";
      cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> Casa adjacente\n";
      cuerpo += $"<color={colorEncabezado}><b>Duración:</b></color> {duracionTrampaTurnos} turnos\n";
      cuerpo += $"<color={colorEncabezado}><b>Ao pisar:</b></color> {danoTrampa} dano de fogo\n";
      cuerpo += $"<color={colorEncabezado}><b>Exploradores adjacentes:</b></color> ataques ganham +{danoFuego} dano de fogo\n";
      cuerpo += $"<color={colorEncabezado}><b>Esforcavel:</b></color> sim ({esforzable})";
    }
    else
    {
      cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Utilidad\n";
      cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> Casilla adyacente\n";
      cuerpo += $"<color={colorEncabezado}><b>Duración:</b></color> {duracionTrampaTurnos} turnos\n";
      cuerpo += $"<color={colorEncabezado}><b>Al pisar:</b></color> {danoTrampa} daño de fuego\n";
      cuerpo += $"<color={colorEncabezado}><b>Exploradores adyacentes:</b></color> ataques ganan +{danoFuego} daño de fuego\n";
      cuerpo += $"<color={colorEncabezado}><b>Esforzable:</b></color> si ({esforzable})";
    }

    string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
    string subtitulo = esIngles
      ? "Lights an improvsed fire to use burning arrows."
      : esPortugues
        ? "Acende um fogo improvisado para usar flechas flamejantes."
        : "Enciende un fuego improvisado para usar flechas incendiarias.";

    txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
    txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
    txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
    txtDescripcion += cuerpo;

    bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
    if (!mostrarProximoNivel) { return; }

    if (esIngles)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 trap duration turn.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: -1 AP cost.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1-3 fire damage bonus) or Option B (-1 AP cost).</color>"; }
    }
    else if (esPortugues)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel:+1 turno de duracao.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: -1 custo AP.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1-3 dano de fogo bonus) ou Opcao B (-1 custo AP).</color>"; }
    }
    else
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 turno de duración.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 costo AP.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1-3 daño de fuego bonus) u Opción B (-1 costo AP).</color>"; }
    }
  }
    void Start()
    {
      
    }

    // Preview: la fogata se enciende en la casilla elegida.
    protected override List<Casilla> ObtenerCasillasPreviewIcono(Casilla objetivo)
    {
      return lCasillasafectadas.Contains(objetivo) ? new List<Casilla> { objetivo } : null;
    }

    Casilla Origen;
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

    BattleManager.Instance.scUIContadorAP.MarcarCirculos((int)scEstaUnidad.ObtenerAPActual());
        ClaseExplorador clas = (ClaseExplorador)scEstaUnidad;
        clas.ChequeartieneFogataCerca();
        
    }
    
    

    public async override void AplicarEfectosHabilidad(object obj, int tirada, Casilla cas)
    {
       ExploradorVfx.Fogata(cas);
       TrampaFogata trampa = cas.AddComponent<TrampaFogata>();
       trampa.Inicializar(NIVEL);
       trampa.AsignarCreador(scEstaUnidad);
     
   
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
      
      lObjetivosPosibles.Clear();
      lCasillasafectadas.Clear();
     
      
      //Casillas Alrededor al origen
      lCasillasafectadas = Origen.ObtenerCasillasAlrededor(1);
      lCasillasafectadas.Add(Origen); //Agrega la casilla del caster, para que se pueda targetear
    
      foreach(Casilla c in lCasillasafectadas)
      {
         c.ActivarCapaColorAzul();
        if(c.Presente == null)
        {
            continue;
        }
        
      
        if(c.Presente.GetComponent<Unidad>() == null)
        {
        continue;
        }
          if(c.Presente.GetComponent<Unidad>() != null)
        {
          lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());
        }

      }
    
         
    }

   
    

 
}




