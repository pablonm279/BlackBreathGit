using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;
using UnityEngine.SceneManagement;

public class Distraer : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano
     ClaseAcechador claseAcechador;
      public override void  Awake()
    {


      nombre = "Distraer";
      costoAP = 1; 
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      claseAcechador = scEstaUnidad as ClaseAcechador;
      IDenClase = 7;
      esZonal = false;
      enArea = 0;
      esforzable = 0;
      esCargable = false;
      esMelee = false;
      esHostil = true;
      cooldownMax = 2;  
      bAfectaObstaculos = false;

      esDiscreta = true; //No quita sigilo

      bonusAtaque = 0;
    
      XdDanio = 0;
      daniodX = 0; 
      tipoDanio = 0; 
      criticoRangoHab = 0;


      imHab = Resources.Load<Sprite>("imHab/Acechador_Distraer");
      ActualizarDescripcion();
    }
    
   void Start()
   {
  
   }

   public override void ActualizarDescripcion()
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
    bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;

    int dcBase = NIVEL > 1 ? 15 : 14;
    int apPenalty = -1;
    int defPenalty = -2;
    if (NIVEL > 2) { apPenalty -= 1; }
    if (NIVEL == 4) { apPenalty -= 1; defPenalty -= 1; }
    int escondidoGanado = NIVEL == 5 ? 2 : 1;
    string colorTitulo = "#5dade2";
    string colorEncabezado = "#44d3ec";
    string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
    string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
    string costoSuperior = $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}";

    string tituloEs = "Distraer I";
    string tituloEn = "Distract I";
    string tituloPt = "Distrair I";
    string tituloZh = "分散注意 I";
    if (NIVEL == 2) { tituloEs = "Distraer II"; tituloEn = "Distract II"; }
    if (NIVEL == 3) { tituloEs = "Distraer III"; tituloEn = "Distract III"; }
    if (NIVEL == 4) { tituloEs = "Distraer IV a"; tituloEn = "Distract IV a"; }
    if (NIVEL == 5) { tituloEs = "Distraer IV b"; tituloEn = "Distract IV b"; }
    if (NIVEL == 2) { tituloPt = "Distrair II"; }
    if (NIVEL == 3) { tituloPt = "Distrair III"; }
    if (NIVEL == 4) { tituloPt = "Distrair IV a"; }
    if (NIVEL == 5) { tituloPt = "Distrair IV b"; }
    if (NIVEL == 2) { tituloZh = "分散注意 II"; }
    if (NIVEL == 3) { tituloZh = "分散注意 III"; }
    if (NIVEL == 4) { tituloZh = "分散注意 IV a"; }
    if (NIVEL == 5) { tituloZh = "分散注意 IV b"; }

    if (esIngles)
    {
      string mental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "Mental", "ic_mental");
      string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
      string oculto = TerminoDescripcion(TerminoDescripcionId.Oculto, $"Hidden ({escondidoGanado})", "Estado_oculto");
      string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "max AP", "ap");
      string proximaMejora = null;
      if (DebeMostrarProximaMejoraDescripcion())
      {
        if (NIVEL < 2) proximaMejora = "+1 save DC.";
        else if (NIVEL == 2) proximaMejora = "-1 max AP from Distracted.";
        else if (NIVEL == 3) proximaMejora = "Option A: -1 max AP and -1 Defense. Option B: gains Hidden II if isolated.";
      }
      txtDescripcion = ConstruirDescripcionNormalizadaIngles(
        tituloEn,
        "Distracts one enemy without revealing the Stalker.",
        new[]
        {
          LineaDescripcion("Target", "1 enemy"),
          LineaDescripcion("Effect", "The target makes a save."),
          LineaDescripcion("Save", $"Target's {mental} vs DC {dcBase}.", 1),
          LineaDescripcion("Failed save", $"Distracted (2 turns): {apPenalty} {ap}, {defPenalty} {defensa}.", 1),
          LineaDescripcion("Isolated target", $"No units in adjacent tiles; the Stalker gains {oculto}."),
          LineaDescripcion("Stealth", "Discreet; does not reveal the Stalker.")
        },
        proximaMejora);
      return;
    }

    if (esChino)
    {
      string mentalZh = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "心智", "ic_mental");
      string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
      string ocultoZh = TerminoDescripcion(TerminoDescripcionId.Oculto, $"隐匿（{escondidoGanado}）", "Estado_oculto");
      string apZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "最大行动点", "ap");
      string proxZh = !DebeMostrarProximaMejoraDescripcion() ? null : NIVEL < 2 ? "下一级：豁免难度 +1。" : NIVEL == 2 ? "下一级：分心效果的最大行动点 -1。" : NIVEL == 3 ? "选项A：最大行动点 -1，防御 -1。选项B：若处于孤立状态则获得隐匿 II。" : null;
      txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
        tituloZh,
        "分散一名敌人的注意力，且不会暴露潜猎者。",
        new[]
        {
          LineaDescripcion("目标", "1 名敌人"),
          LineaDescripcion("效果", "目标进行一次豁免检定。"),
          LineaDescripcion("豁免", $"目标进行 {mentalZh} 豁免，对抗难度 {dcBase}。", 1),
          LineaDescripcion("豁免失败", $"分心（持续 2 回合）：{apPenalty} {apZh}，{defPenalty} {defensaZh}。", 1),
          LineaDescripcion("孤立目标", $"相邻格子内没有单位时，潜猎者获得{ocultoZh}。"),
          LineaDescripcion("潜行", "隐蔽行动；不会暴露潜猎者。")
        },
        proxZh);
      return;
    }

    if (esPortugues)
    {
      string mental=TerminoDescripcion(TerminoDescripcionId.SalvacionMental,"Mental","ic_mental"); string defesa=TerminoDescripcion(TerminoDescripcionId.Defensa,"Defesa","IconoDefensa"); string oculto=TerminoDescripcion(TerminoDescripcionId.Oculto,$"Oculto ({escondidoGanado})","Estado_oculto"); string ap=TerminoDescripcion(TerminoDescripcionId.PuntosAccion,"AP máximo","ap"); string prox=!DebeMostrarProximaMejoraDescripcion()?null:NIVEL<2?"Próximo nível: +1 CD da salvaguarda.":NIVEL==2?"Próximo nível: -1 AP máximo de Distraído.":NIVEL==3?"Opção A: -1 AP máximo e -1 Defesa. Opção B: recebe Oculto II se estiver isolado.":null;
      txtDescripcion=ConstruirDescripcionNormalizadaLocalizada(tituloPt,"Distrai um inimigo sem revelar o Espreitador.",new[]{LineaDescripcion("Alvo","1 inimigo"),LineaDescripcion("Efeito","O alvo faz uma salvaguarda."),LineaDescripcion("Salvaguarda",$"{mental} do alvo vs CD {dcBase}.",1),LineaDescripcion("Falha",$"Distraído (2 turnos): {apPenalty} {ap}, {defPenalty} {defesa}.",1),LineaDescripcion("Alvo isolado",$"Sem unidades nas casas adjacentes; o Espreitador recebe {oculto}."),LineaDescripcion("Furtividade","Discreto; não revela o Espreitador.")},prox); return;
    }
    {
      string mental=TerminoDescripcion(TerminoDescripcionId.SalvacionMental,"Mental","ic_mental"); string defensa=TerminoDescripcion(TerminoDescripcionId.Defensa,"Defensa","IconoDefensa"); string oculto=TerminoDescripcion(TerminoDescripcionId.Oculto,$"Oculto ({escondidoGanado})","Estado_oculto"); string ap=TerminoDescripcion(TerminoDescripcionId.PuntosAccion,"AP máximo","ap"); string prox=!DebeMostrarProximaMejoraDescripcion()?null:NIVEL<2?"Próximo nivel: +1 CD de salvación.":NIVEL==2?"Próximo nivel: -1 AP máximo de Distraído.":NIVEL==3?"Opción A: -1 AP máximo y -1 Defensa. Opción B: obtiene Oculto II si está aislado.":null;
      txtDescripcion=ConstruirDescripcionNormalizadaLocalizada(tituloEs,"Distrae a un enemigo sin revelar al Acechador.",new[]{LineaDescripcion("Objetivo","1 enemigo"),LineaDescripcion("Efecto","El objetivo hace una salvación."),LineaDescripcion("Salvación",$"{mental} del objetivo vs CD {dcBase}.",1),LineaDescripcion("Salvación fallida",$"Distraído (2 turnos): {apPenalty} {ap}, {defPenalty} {defensa}.",1),LineaDescripcion("Objetivo aislado",$"Sin unidades en casillas adyacentes; el Acechador obtiene {oculto}."),LineaDescripcion("Sigilo","Discreto; no revela al Acechador.")},prox); return;
    }

    string cuerpo = "";
    if (esIngles)
    {
      cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Ranged control \n";
      cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> 1 enemy\n";
      cuerpo += $"<color={colorEncabezado}><b>Save:</b></color> Mental vs DC {dcBase}\n";
      cuerpo += $"<color={colorEncabezado}><b>On failed save:</b></color> Distracted (2 turns): {apPenalty} max AP, {defPenalty} Defense\n";
      cuerpo += $"<color={colorEncabezado}><b>If enemy isolated (no allies nearby):</b></color> Stalker gain Hidden ({escondidoGanado})\n";
      cuerpo += $"<color={colorEncabezado}><b>Stealth:</b></color> Discreet; does not reveal the caster";
    }
    else if (esPortugues)
    {
      cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Controle a distancia\n";
      cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> 1 inimigo\n";
      cuerpo += $"<color={colorEncabezado}><b>Resistencia:</b></color> Mental vs CD {dcBase}\n";
      cuerpo += $"<color={colorEncabezado}><b>Se falhar:</b></color> Distraido (2 turnos): {apPenalty} AP max, {defPenalty} Defesa\n";
      cuerpo += $"<color={colorEncabezado}><b>Se o inimigo estiver isolado (sem aliados por perto):</b></color> Acechador ganha Escondido ({escondidoGanado})\n";
      cuerpo += $"<color={colorEncabezado}><b>Furtividade:</b></color> Discreta; nao revela o lancador";
    }
    else
    {
      cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Control a distancia\n";
      cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> 1 enemigo\n";
      cuerpo += $"<color={colorEncabezado}><b>TS:</b></color> Mental vs DC {dcBase}\n";
      cuerpo += $"<color={colorEncabezado}><b>Si falla TS:</b></color> Distraido (2 turnos): {apPenalty} AP max, {defPenalty} Defensa\n";
      cuerpo += $"<color={colorEncabezado}><b>Si el enemigo esta aislado (sin aliados cerca):</b></color> Acechador ganas Escondido ({escondidoGanado})\n";
      cuerpo += $"<color={colorEncabezado}><b>Sigilo:</b></color> Discreta; no revela al lanzador";
    }

    string subtitulo = esIngles
      ? "Distracts one enemy and can restore Hidden."
      : esPortugues
        ? "Distrai um inimigo e pode recuperar Escondido."
        : "Distrae a un enemigo y puede recuperar Escondido.";
    string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
    txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
    txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
    txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
    txtDescripcion += cuerpo;

    bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
    if (!mostrarProximoNivel)
    {
      return;
    }

    if (esIngles)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 save DC base.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: -1 max AP in Distracted debuff.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 max AP reduction and +1 Defense reduction) or Option B (gain Hidden II if isolated).</color>"; }
    }
    else if (esPortugues)
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 na CD base da resistencia.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 AP max no debuff Distraido.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 reducao de AP max e +1 reducao de Defesa) ou Opcao B (ganhar Escondido II se estiver isolado).</color>"; }
    }
    else
    {
      if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 al DC base de TS.</color>"; }
      else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 AP max en el debuff Distraido.</color>"; }
      else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 reducción de AP max y +1 reducción de Defensa) u Opción B (ganar Escondido II si esta aislado).</color>"; }
    }
  }

  int damExtra;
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

    if (obj is Unidad) //Acá van los efectos a Unidades.
    {
      int DC = 14;
      if (NIVEL > 1) { DC++; }
      Unidad objetivo = (Unidad)obj;
      VFXAplicar(objetivo.gameObject);
      AcechadorVfx.Distraer(objetivo);
      if (objetivo.TiradaSalvacion(3, DC))
      {

        /////////////////////////////////////////////
        //BUFF ---- Así se aplica un buff/debuff
        Buff buff = new Buff();
        buff.buffNombre = "Distraído";
        buff.boolfDebufftBuff = false;
        buff.DuracionBuffRondas = 2;
        buff.cantAPMax -= 1;
        buff.cantDefensa -= 2;
        if (NIVEL > 2) { buff.cantAPMax--; }
        if (NIVEL == 4) { buff.cantAPMax--; buff.cantDefensa--; }
        

        buff.AplicarBuff(objetivo);
        // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
        Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);

        if (objetivo.ChequearEstaAislado(2))
        {
          if (NIVEL < 5) { scEstaUnidad.GanarEscondido(1); }
          if (NIVEL == 5) {  scEstaUnidad.GanarEscondido(2);}
         
        }


      }


    }
  }

  protected override float? CalcularProbabilidadEspecialSobreObjetivo(Unidad objetivo)
  {
    if (objetivo == null)
    {
      return null;
    }

    int dc = 14;
    if (NIVEL > 1)
    {
      dc++;
    }

    return CalcularProbabilidadFallarTS(objetivo.mod_TSMental, dc);
  }

  protected override string ObtenerTextoProbabilidadSobreObjetivo(Unidad objetivo, float probabilidad)
  {
    return FormatearTextoProbabilidadExito(probabilidad);
  }
    
    void VFXAplicar(GameObject objetivo)
    {
      VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_Distraer");

    GameObject vfx = Instantiate(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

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
   
      
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasRango(5,1);
    
      foreach(Casilla c in lCasillasafectadas)
      {
       
       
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

   
 
}





