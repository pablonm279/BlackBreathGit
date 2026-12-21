using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class Purificacion : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano

   
     public override void  Awake()
    {
      nombre = "Purificación";
      IDenClase = 9;
      costoAP = 6;
      costoPM = 0;
      
      
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = true;
      enArea = 10;
      esforzable = 3;
      esCargable = false;
      esMelee = false;
      esHostil = true;
      cooldownMax = 5; 
      bAfectaObstaculos = false;

      targetEspecial = 0; 

      bonusAtaque +=0; //0
      XdDanio = 1;
      daniodX = 5; 
      tipoDanio = 11; //Divino
     

      imHab = Resources.Load<Sprite>("imHab/Purificadora_Purificacion");
      
     

      
    }

    public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      var statsUI = ObtenerStatsDescripcionUI();

      int poderActual = statsUI.Poder;
      ClasePurificadora scPurificadora = Usuario != null ? Usuario.GetComponent<ClasePurificadora>() : null;
      int fervorActual = scPurificadora != null ? scPurificadora.ObtenerFervor() : 0;
      int multiplicadorFervor = 1 + fervorActual;
      int baseMin = 3 + Mathf.FloorToInt(poderActual / 2f);
      int baseMax = 7 + Mathf.FloorToInt(poderActual / 2f);
      int danioMinConFervor = baseMin * multiplicadorFervor;
      int danioMaxConFervor = baseMax * multiplicadorFervor;
      // El comportamiento actual termina siempre con Fervor en cero y no hay delta para IV a.
      string notaRamas = NIVEL == 3 && DebeMostrarProximaMejoraDescripcion()
        ? (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado
          ? "IV a: \u76ee\u524d\u6ca1\u6709\u989d\u5916\u6548\u679c\u3002\nIV b: \u76ee\u524d\u6ca1\u6709\u989d\u5916\u6548\u679c\u3002"
          : esIngles ? "IV a: No additional effect.\nIV b: No additional effect."
          : esPortugues ? "IV a: Sem efeito adicional.\nIV b: Sem efeito adicional."
          : "IV a: Sin efecto adicional.\nIV b: Sin efecto adicional.")
        : null;

      string tituloEs = "Purificacion I";
      string tituloEn = "Purification I";
      string tituloPt = "Purificacao I";
      if (NIVEL == 2) { tituloEs = "Purificacion II"; tituloEn = "Purification II"; }
      if (NIVEL == 3) { tituloEs = "Purificacion III"; tituloEn = "Purification III"; }
      if (NIVEL == 4) { tituloEs = "Purificacion IV a"; tituloEn = "Purification IV a"; }
      if (NIVEL == 5) { tituloEs = "Purificacion IV b"; tituloEn = "Purification IV b"; }
      if (NIVEL == 2) { tituloPt = "Purificacao II"; }
      if (NIVEL == 3) { tituloPt = "Purificacao III"; }
      if (NIVEL == 4) { tituloPt = "Purificacao IV a"; }
      if (NIVEL == 5) { tituloPt = "Purificacao IV b"; }

      if (esIngles)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Power ({poderActual})");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, $"your Fervor ({fervorActual})");
        string fervorSinValor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Reflex save", "ic_Reflejos");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "Divine damage", "dano_divino");
        string ardiendo = TerminoDescripcion(TerminoDescripcionId.Ardiendo, "Burning 2", "Estado_ardiendo");
        string formulaNormalizada = $"(3-7 + {poder} / 2) x (1 + {fervor})";

        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          tituloEn,
          $"Consumes current {fervorSinValor} to unleash a large Divine purge.",
          new[]
          {
            LineaDescripcion("Target", "All enemies in the selected large area"),
            LineaDescripcion("Effect", $"Deals {formulaNormalizada} as {danioDivino}; each target makes a {reflejos}."),
            LineaDescripcion("Save", $"Reflex vs DC 9 + {poder}.", 1),
            LineaDescripcion("Successful save", $"Suffers {danioMinConFervor}-{danioMaxConFervor} damage.", 1),
            LineaDescripcion("Failed save", $"Suffers {danioMinConFervor * 2}-{danioMaxConFervor * 2} damage and gains {ardiendo}.", 1),
            LineaDescripcion("On cast", $"{fervorSinValor} becomes 0.")
          }, proximaMejora: notaRamas);
        return;
      }

      if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        string tituloZh = "净化 I";
        if (NIVEL == 2) { tituloZh = "净化 II"; }
        if (NIVEL == 3) { tituloZh = "净化 III"; }
        if (NIVEL == 4) { tituloZh = "净化 IV a"; }
        if (NIVEL == 5) { tituloZh = "净化 IV b"; }

        string poderZh = TerminoDescripcion(TerminoDescripcionId.Poder, $"威力（{poderActual}）");
        string fervorZh = TerminoDescripcion(TerminoDescripcionId.Fervor, $"你的当前狂热（{fervorActual}）");
        string fervorSinValorZh = TerminoDescripcion(TerminoDescripcionId.Fervor, "狂热");
        string reflejosZh = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "反射豁免", "ic_Reflejos");
        string danioDivinoZh = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "神圣伤害", "dano_divino");
        string ardiendoZh = TerminoDescripcion(TerminoDescripcionId.Ardiendo, "燃烧（2）", "Estado_ardiendo");
        string formulaNormalizadaZh = $"（3-7 + {poderZh} / 2）× （1 + {fervorZh}）";

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloZh,
          $"消耗当前{fervorSinValorZh}，释放一场大范围的神圣涤荡。",
          new[]
          {
            LineaDescripcion("目标", "所选大范围区域内的所有敌人"),
            LineaDescripcion("效果", $"造成 {formulaNormalizadaZh} 点{danioDivinoZh}；每个目标进行一次{reflejosZh}。"),
            LineaDescripcion("豁免", $"反射豁免，对抗难度 9 + {poderZh}。", 1),
            LineaDescripcion("豁免成功", $"受到 {danioMinConFervor}-{danioMaxConFervor} 点伤害。", 1),
            LineaDescripcion("豁免失败", $"受到 {danioMinConFervor * 2}-{danioMaxConFervor * 2} 点伤害，并获得{ardiendoZh}。", 1),
            LineaDescripcion("使用时", $"{fervorSinValorZh}归零。")
          }, proximaMejora: notaRamas);
        return;
      }

      if (esPortugues)
      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, $"Fervor atual ({fervorActual})");
        string fervorSinValor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string reflexos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "Resistência de Reflexos", "ic_Reflejos");
        string danoDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "dano Divino", "dano_divino");
        string queimando = TerminoDescripcion(TerminoDescripcionId.Ardiendo, "Em Chamas 2", "Estado_ardiendo");
        string formulaNormalizada = $"(3-7 + {poder} / 2) x (1 + {fervor})";

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloPt,
          $"Consome {fervorSinValor} atual para liberar uma grande purga Divina.",
          new[]
          {
            LineaDescripcion("Alvo", "Todos os inimigos na grande área selecionada"),
            LineaDescripcion("Efeito", $"Causa {formulaNormalizada} como {danoDivino}; cada alvo faz uma {reflexos}."),
            LineaDescripcion("Resistência", $"Reflexos vs DC 9 + {poder}.", 1),
            LineaDescripcion("Resistência bem-sucedida", $"Sofre {danioMinConFervor}-{danioMaxConFervor} de dano.", 1),
            LineaDescripcion("Resistência falha", $"Sofre {danioMinConFervor * 2}-{danioMaxConFervor * 2} de dano e recebe {queimando}.", 1),
            LineaDescripcion("Ao usar", $"{fervorSinValor} vai para 0.")
          }, proximaMejora: notaRamas);
        return;
      }

      {
        string poder = TerminoDescripcion(TerminoDescripcionId.Poder, $"Poder ({poderActual})");
        string fervor = TerminoDescripcion(TerminoDescripcionId.Fervor, $"Fervor actual ({fervorActual})");
        string fervorSinValor = TerminoDescripcion(TerminoDescripcionId.Fervor, "Fervor");
        string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, "TS Reflejos", "ic_Reflejos");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "daño Divino", "dano_divino");
        string ardiendo = TerminoDescripcion(TerminoDescripcionId.Ardiendo, "Ardiendo 2", "Estado_ardiendo");
        string formulaNormalizada = $"(3-7 + {poder} / 2) x (1 + {fervor})";

        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          tituloEs,
          $"Consume el {fervorSinValor} actual para desatar una gran purga Divina.",
          new[]
          {
            LineaDescripcion("Objetivo", "Todos los enemigos en el área grande seleccionada"),
            LineaDescripcion("Efecto", $"Causa {formulaNormalizada} como {danioDivino}; cada objetivo realiza un {reflejos}."),
            LineaDescripcion("TS", $"Reflejos vs DC 9 + {poder}.", 1),
            LineaDescripcion("TS superada", $"Sufre {danioMinConFervor}-{danioMaxConFervor} de daño.", 1),
            LineaDescripcion("TS fallida", $"Sufre {danioMinConFervor * 2}-{danioMaxConFervor * 2} de daño y obtiene {ardiendo}.", 1),
            LineaDescripcion("Al lanzar", $"{fervorSinValor} queda en 0.")
          }, proximaMejora: notaRamas);
        return;
      }

      string lineaSalvacionEs = ConstruirLineaSalvacion(false, TipoSalvacionDescripcion.Reflejos, 9, "Pod", "Power", poderActual, "Poder");
      string lineaSalvacionEn = ConstruirLineaSalvacion(true, TipoSalvacionDescripcion.Reflejos, 9, "Poder", "Power", poderActual);

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += "<b>Type:</b> Area (10 range)\n";
        cuerpo += "<b>Target:</b> All enemies in the selected large area\n";
        cuerpo += lineaSalvacionEn + "\n";
        cuerpo += $"<b>Damage:</b> (2 + 1d5 + Power ({poderActual}) / 2) x (1 + Fervor ({fervorActual})) | <b>Type:</b> Divine\n";
        cuerpo += $"<b>Current range with Fervor:</b> {danioMinConFervor}-{danioMaxConFervor} (save success), {danioMinConFervor * 2}-{danioMaxConFervor * 2} (failed save)\n";
        cuerpo += "<b>On failed save:</b> Burning 2 and double damage\n";
        cuerpo += "<b>On cast:</b> Fervor is set to 0";
      }
      else if (esPortugues)
      {
        cuerpo += "<b>Tipo:</b> Area (10 de alcance)\n";
        cuerpo += "<b>Alvo:</b> Todos os inimigos da area selecionada\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += $"<b>Dano:</b> (2 + 1d5 + Poder ({poderActual}) / 2) x (1 + Fervor ({fervorActual})) | <b>Tipo:</b> Divino\n";
        cuerpo += $"<b>Faixa atual com Fervor:</b> {danioMinConFervor}-{danioMaxConFervor} (se passar na resistencia), {danioMinConFervor * 2}-{danioMaxConFervor * 2} (se falhar na resistencia)\n";
        cuerpo += "<b>Se falhar na resistencia:</b> Queimando 2 e dano dobrado\n";
        cuerpo += "<b>Ao usar:</b> Fervor vai para 0";
      }
      else
      {
        cuerpo += "<b>Tipo:</b> Area (10 alcance)\n";
        cuerpo += "<b>Objetivo:</b> Todos los enemigos del área seleccionada\n";
        cuerpo += lineaSalvacionEs + "\n";
        cuerpo += $"<b>Daño:</b> (2 + 1-5 + Pod ({poderActual}) / 2) x (1 + Fervor ({fervorActual})) | <b>Tipo:</b> Divino\n";
        cuerpo += $"<b>Rango actual con Fervor:</b> {danioMinConFervor}-{danioMaxConFervor} (si supera TS), {danioMinConFervor * 2}-{danioMaxConFervor * 2} (si falla TS)\n";
        cuerpo += "<b>Si falla TS:</b> Ardiendo 2 y daño duplicado\n";
        cuerpo += "<b>Al lanzar:</b> Fervor queda en 0";
      }

      string costos = esIngles
        ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP}\n- Valour Cost: {costoPM}\n- Effortable: Yes ({esforzable})"
        : esPortugues
          ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP}\n- Custo Valentia: {costoPM}\n- Esforcavel: Sim ({esforzable})"
        : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP}\n- Costo Valentía: {costoPM}\n- Esforzable: Si ({esforzable})";

      txtDescripcion = ConstruirDescripcionEstandar(
        esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs,
        esIngles
          ? "A wide divine purge fueled by current Fervor."
          : esPortugues
            ? "Uma purga divina ampla alimentada pelo Fervor atual."
          : "Una purga divina masiva alimentada por el Fervor actual.",
        cuerpo,
        costos,
        "#5dade2");

      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string colorPoder = "#2aa6c8";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
      string iconoArdiendo = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_ardiendo\"></voffset></size><space=-0.35em>";
      string costoSuperior = cooldownMax > 0
        ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
        : $"{costoAP} {iconoAP}";
      string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
      string subtitulo = esIngles
        ? "Area Divine purge powered by current Fervor."
        : esPortugues
          ? "Purga Divina em area alimentada pelo Fervor atual."
          : "Purga Divina en area alimentada por el Fervor actual.";
      string formula = $"3-7 + <color={colorPoder}>{(esIngles ? "Power" : esPortugues ? "Poder" : "Poder")} ({poderActual})</color> / 2, x (1 + Fervor {fervorActual})";
      string rangoActual = $"{danioMinConFervor}-{danioMaxConFervor}";
      string rangoFalla = $"{danioMinConFervor * 2}-{danioMaxConFervor * 2}";
      string cuerpoNuevo = "";
      if (esIngles)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Area attack (10 range)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>All enemies in selected area</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Save:</b></color> <color={colorValor}>Reflex vs DC 9 + <color={colorPoder}>Power ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{formula}. Type: Divine</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Current range:</b></color> <color={colorValor}>{rangoActual}; failed save: {rangoFalla}</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Failed save:</b></color> <color={colorValor}>{iconoArdiendo} Burning 2 and double damage.</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>On cast:</b></color> <color={colorValor}>Fervor becomes 0.</color>";
      }
      else if (esPortugues)
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque em area (10 de alcance)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>Todos os inimigos da area selecionada</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Resistencia:</b></color> <color={colorValor}>Reflexos vs DC 9 + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{formula}. Tipo: Divino</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Faixa atual:</b></color> <color={colorValor}>{rangoActual}; se falhar: {rangoFalla}</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Se falhar:</b></color> <color={colorValor}>{iconoArdiendo} Queimando 2 e dano dobrado.</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Ao usar:</b></color> <color={colorValor}>Fervor vai para 0.</color>";
      }
      else
      {
        cuerpoNuevo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque en area (10 alcance)</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>Todos los enemigos del área seleccionada</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>TS:</b></color> <color={colorValor}>Reflejos vs DC 9 + <color={colorPoder}>Poder ({poderActual})</color></color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{formula}. Tipo: Divino</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Rango actual:</b></color> <color={colorValor}>{rangoActual}; si falla TS: {rangoFalla}</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Si falla TS:</b></color> <color={colorValor}>{iconoArdiendo} Ardiendo 2 y daño duplicado.</color>\n";
        cuerpoNuevo += $"<color={colorEncabezado}><b>Al lanzar:</b></color> <color={colorValor}>Fervor queda en 0.</color>";
      }

      txtDescripcion =
        $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
        $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
        "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
        cuerpoNuevo;
    }

    Casilla Origen;
    public override void Activar()
    { 
        seTiroFlechaVFX = false;
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();
        
      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

        
    }
    
    
    bool seTiroFlechaVFX = false;
  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
  {

    if (obj is Unidad) //Acá van los efectos a Unidades.
    {

      Unidad objetivo = (Unidad)obj;
      float dificultadAtributo = 9 + scEstaUnidad.mod_CarPoder;

       LiturgiaFx.Purificar(objetivo);


      float damDivino =  2 + UnityEngine.Random.Range(1, 6) + (scEstaUnidad.mod_CarPoder / 2); //Se pone la mitad, si no se salva, se duplica el daño
      ClasePurificadora pur = (ClasePurificadora)scEstaUnidad;
      int fervor = pur.ObtenerFervor();
      print("Se uso fervor: " + pur.ObtenerFervor());
      damDivino = damDivino* (1 + fervor);


      if (objetivo.TiradaSalvacion(2, dificultadAtributo))
      {
        //Si falla la tirada de salvación, se aplica el daño completo (en vez de la mitad) y arde
        Estados.Aplicar_Ardiendo(objetivo, 2, scEstaUnidad);
        damDivino = damDivino*2;


      }

      objetivo.RecibirDanio(damDivino, 11, false, scEstaUnidad);

      Invoke("BorrarFervor", 1.5f);

    }
     
  }
  void BorrarFervor()
  {
    ClasePurificadora pur = (ClasePurificadora)scEstaUnidad;
    if(NIVEL == 5)
    {
      pur.CambiarFervor(1);
    }
    else
    {
      pur.CambiarFervor(-100);
    }
    pur.CambiarFervor(-100);

  }

  protected override Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {



    return base.ResolverInterno(Objetivos, casillaOrigenTrampas);

  }
  
  

    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

   private void ObtenerObjetivos()
    {
      //Cualquier objetivo
      lObjetivosPosibles.Clear();
      lCasillasafectadas.Clear();
      
      lCasillasafectadas = Origen.ObtenerCasillasRango(10,10);
    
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
