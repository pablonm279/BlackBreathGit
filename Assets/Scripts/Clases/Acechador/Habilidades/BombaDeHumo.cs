using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class BombaDeHumo : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    
    
     public override void  Awake()
    {
      nombre = "Bomba de Humo";
      IDenClase = 5;
      costoAP = 2;
      if(NIVEL > 2){costoAP--;}
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0;
      esforzable = 0;
      esCargable = false;
      esMelee = false;
      esHostil = false;
      cooldownMax = 5;
      if(NIVEL > 1){cooldownMax--;}
      bAfectaObstaculos = false;

      poneTrampas = true;
      


      imHab = Resources.Load<Sprite>("imHab/Acechador_BombaDeHumo");
      ActualizarDescripcion();

    }
    public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;

      int radioZona = NIVEL == 5 ? 2 : 1;
      int duracionHumo = NIVEL == 4 ? 3 : 2;
      string colorTitulo = "#5dade2";
      string colorEncabezado = "#44d3ec";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
      string costoSuperior = $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}";

      string tituloEs = "Bomba de Humo I";
      string tituloEn = "Smoke Bomb I";
      string tituloPt = "Bomba de Fumaca I";
      string tituloZh = "烟雾弹 I";
      if (NIVEL == 2) { tituloEs = "Bomba de Humo II"; tituloEn = "Smoke Bomb II"; }
      if (NIVEL == 3) { tituloEs = "Bomba de Humo III"; tituloEn = "Smoke Bomb III"; }
      if (NIVEL == 4) { tituloEs = "Bomba de Humo IV a"; tituloEn = "Smoke Bomb IV a"; }
      if (NIVEL == 5) { tituloEs = "Bomba de Humo IV b"; tituloEn = "Smoke Bomb IV b"; }
      if (NIVEL == 2) { tituloPt = "Bomba de Fumaca II"; }
      if (NIVEL == 3) { tituloPt = "Bomba de Fumaca III"; }
      if (NIVEL == 4) { tituloPt = "Bomba de Fumaca IV a"; }
      if (NIVEL == 5) { tituloPt = "Bomba de Fumaca IV b"; }
      if (NIVEL == 2) { tituloZh = "烟雾弹 II"; }
      if (NIVEL == 3) { tituloZh = "烟雾弹 III"; }
      if (NIVEL == 4) { tituloZh = "烟雾弹 IV a"; }
      if (NIVEL == 5) { tituloZh = "烟雾弹 IV b"; }

      if (esIngles)
      {
        string oculto = TerminoDescripcion(TerminoDescripcionId.Oculto, "Hidden", "Estado_oculto");
        string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, "Attack");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
        string areaHumo = radioZona == 1
          ? "the target tile and adjacent tiles"
          : $"the target tile and all tiles within {radioZona} tiles";
        string proximaMejora = null;
        if (DebeMostrarProximaMejoraDescripcion())
        {
          if (NIVEL < 2) proximaMejora = "-1 cooldown.";
          else if (NIVEL == 2) proximaMejora = "-1 AP cost.";
          else if (NIVEL == 3) proximaMejora = "Option A: +1 turn duration. Option B: radius 2 area.";
        }
        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          tituloEn,
          "Creates smoke that conceals units entering it.",
          new[]
          {
            LineaDescripcion("Target", "1 tile"),
            LineaDescripcion("Effect", $"Creates smoke on {areaHumo}."),
            LineaDescripcion("On enter", $"Units gain {oculto}, +2 {ataque} and +5% {critico}."),
            LineaDescripcion("Duration", $"{duracionHumo} turns")
          },
          proximaMejora);
        return;
      }

      if (esChino)
      {
        string ocultoZh = TerminoDescripcion(TerminoDescripcionId.Oculto, "隐匿", "Estado_oculto");
        string atkZh = TerminoDescripcion(TerminoDescripcionId.Ataque, "攻击");
        string critZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
        string areaZh = radioZona == 1 ? "目标格及其相邻格" : $"目标格及其周围 {radioZona} 格范围内的所有格子";
        string proxZh = !DebeMostrarProximaMejoraDescripcion() ? null : NIVEL < 2 ? "下一级：冷却时间 -1。" : NIVEL == 2 ? "下一级：行动点消耗 -1。" : NIVEL == 3 ? "选项A：持续时间 +1 回合。选项B：范围半径变为 2。" : null;
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloZh,
          "释放烟雾，使进入其中的单位隐匿起来。",
          new[]
          {
            LineaDescripcion("目标", "1 个格子"),
            LineaDescripcion("效果", $"在{areaZh}生成烟雾。"),
            LineaDescripcion("进入时", $"单位获得{ocultoZh}，{atkZh} +2，{critZh} +5%。"),
            LineaDescripcion("持续时间", $"{duracionHumo} 回合")
          },
          proxZh);
        return;
      }

      if (esPortugues)
      {
        string oculto=TerminoDescripcion(TerminoDescripcionId.Oculto,"Oculto","Estado_oculto"); string atk=TerminoDescripcion(TerminoDescripcionId.Ataque,"Ataque"); string crit=TerminoDescripcion(TerminoDescripcionId.Critico,"Crítico","critico"); string area=radioZona==1?"a casa alvo e as casas adjacentes":$"a casa alvo e todas as casas a até {radioZona} casas"; string prox=!DebeMostrarProximaMejoraDescripcion()?null:NIVEL<2?"Próximo nível: -1 de recarga.":NIVEL==2?"Próximo nível: -1 de custo de AP.":NIVEL==3?"Opção A: +1 turno de duração. Opção B: área de raio 2.":null;
        txtDescripcion=ConstruirDescripcionNormalizadaLocalizada(tituloPt,"Cria fumaça que oculta as unidades que entram nela.",new[]{LineaDescripcion("Alvo","1 casa"),LineaDescripcion("Efeito",$"Cria fumaça sobre {area}."),LineaDescripcion("Ao entrar",$"Unidades recebem {oculto}, +2 {atk} e +5% {crit}."),LineaDescripcion("Duração",$"{duracionHumo} turnos")},prox); return;
      }
      {
        string oculto=TerminoDescripcion(TerminoDescripcionId.Oculto,"Oculto","Estado_oculto"); string atk=TerminoDescripcion(TerminoDescripcionId.Ataque,"Ataque"); string crit=TerminoDescripcion(TerminoDescripcionId.Critico,"Crítico","critico"); string area=radioZona==1?"la casilla objetivo y las casillas adyacentes":$"la casilla objetivo y todas las casillas a un máximo de {radioZona} casillas"; string prox=!DebeMostrarProximaMejoraDescripcion()?null:NIVEL<2?"Próximo nivel: -1 de enfriamiento.":NIVEL==2?"Próximo nivel: -1 de costo de AP.":NIVEL==3?"Opción A: +1 turno de duración. Opción B: área de radio 2.":null;
        txtDescripcion=ConstruirDescripcionNormalizadaLocalizada(tituloEs,"Crea humo que oculta a las unidades que entran en él.",new[]{LineaDescripcion("Objetivo","1 casilla"),LineaDescripcion("Efecto",$"Crea humo sobre {area}."),LineaDescripcion("Al entrar",$"Las unidades obtienen {oculto}, +2 {atk} y +5% {crit}."),LineaDescripcion("Duración",$"{duracionHumo} turnos")},prox); return;
      }

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Utility\n";
        cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> 1 tile in range\n";
        cuerpo += $"<color={colorEncabezado}><b>Valour cost:</b></color> {costoPM}\n";
        cuerpo += $"<color={colorEncabezado}><b>On cast:</b></color> creates smoke in target tile and adjacent tiles.\n";
        cuerpo += $"<color={colorEncabezado}><b>Smoke:</b></color> {duracionHumo} turns duration\n";
        cuerpo += $"<color={colorEncabezado}><b>On enter (any unit):</b></color> grants Hidden.\n";
        cuerpo += $"<color={colorEncabezado}><b>Non-Stalker units:</b></color> 2 turns, +2 Attack, +5% Crit";
      }
      else if (esPortugues)
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Utilidad\n";
        cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> 1 casilla en rango\n";
        cuerpo += $"<color={colorEncabezado}><b>Costo de Valentía:</b></color> {costoPM}\n";
        cuerpo += $"<color={colorEncabezado}><b>Al lanzar:</b></color> crea humo en la casilla objetivo y en las casillas adyacentes.\n";
        cuerpo += $"<color={colorEncabezado}><b>Humo:</b></color> {duracionHumo} turnos de duración\n";
        cuerpo += $"<color={colorEncabezado}><b>Al entrar (cualquier unidad):</b></color> otorga Oculto.\n";
        cuerpo += $"<color={colorEncabezado}><b>Unidades no Acechadoras:</b></color> 2 turnos, +2 Ataque, +5% Crítico";
      }
      else
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Utilidad\n";
        cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> 1 casilla dentro del alcance\n";
        cuerpo += $"<color={colorEncabezado}><b>Costo de Valentía:</b></color> {costoPM}\n";
        cuerpo += $"<color={colorEncabezado}><b>Al lanzar:</b></color> crea humo en la casilla objetivo y en las casillas adyacentes.\n";
        cuerpo += $"<color={colorEncabezado}><b>Humo:</b></color> {duracionHumo} turnos de duración\n";
        cuerpo += $"<color={colorEncabezado}><b>Al entrar (cualquier unidad):</b></color> otorga Oculto.\n";
        cuerpo += $"<color={colorEncabezado}><b>Unidades que no sean Acechadores:</b></color> 2 turnos, +2 Ataque, +5% Crítico";
      }

      string subtitulo = esIngles
        ? "Creates smoke that hides units on it."
        : esPortugues
          ? "Cria fumaça que esconde as unidades nela."
          : "Crea humo que esconde a las unidades en él.";

      txtDescripcion = $"<size=115%><color={colorTitulo}><b>{(esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs)}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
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
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: -1 cooldown.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: -1 AP cost.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 turn smoke duration) or Option B (radius 2 area).</color>"; }
      }
      else if (esPortugues)
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: -1 recarga.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: -1 custo AP.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 turno de duracao da fumaca) ou Opcao B (area de raio 2).</color>"; }
      }
      else
      {
        if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 enfriamiento.</color>"; }
        else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: -1 costo AP.</color>"; }
        else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 turno de duración de humo) u Opción B (área radio 2).</color>"; }
      }
    }
    void Start()
    {
       

    }

    // Preview: casilla elegida + humo alrededor.
    protected override List<Casilla> ObtenerCasillasPreviewIcono(Casilla objetivo)
    {
      return lCasillasafectadas.Contains(objetivo) ? CasillasPreviewConAlrededor(objetivo, NIVEL == 5 ? 2 : 1) : null;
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
    if (cas == null)
    {
      if (obj is Unidad) //Acá van los efectos a Unidades.
      {
        Unidad objetivo = (Unidad)obj;
        
        cas = objetivo.GetComponent<Unidad>().CasillaPosicion; //Si no se pasa una casilla, se usa la del origen
      }
    }
      List<Casilla> casillasAlrededor = new List<Casilla>();
      int alre = 1;
      if(NIVEL == 5){alre = 2;} //Aumenta el alcance de las casillas alrededor a 2 si es nivel 5
      casillasAlrededor = cas.ObtenerCasillasAlrededor(alre);
      casillasAlrededor.Add(cas); //Agrega la casilla origen


      foreach (Casilla c in casillasAlrededor)
      {
        AcechadorVfx.BombaDeHumo(c, Vector3.Distance(c.transform.position, cas.transform.position) / VfxKit.Cas * 0.08f);
        TrampaBombaHumo trampa = c.AddComponent<TrampaBombaHumo>();
        trampa.Inicializar(NIVEL);
        trampa.AsignarCreador(scEstaUnidad);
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
      
      lObjetivosPosibles.Clear();
      lCasillasafectadas.Clear();
     
      
      //Casillas Alrededor al origen
      lCasillasafectadas = Origen.ObtenerCasillasAlrededor(4); //alcance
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
    

      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);

      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
       
    
        



      
         
    }

   
    

 
}




