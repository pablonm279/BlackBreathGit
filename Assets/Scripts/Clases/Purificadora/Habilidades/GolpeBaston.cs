using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class GolpeBaston : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano
  public override void Awake()
  {
    nombre = "Golpe de Bastón";
    costoAP = 3;
    costoPM = 0;
    Usuario = this.gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    esforzable = 1;
    esCargable = false;
    esMelee = true;
    esHostil = true;
    cooldownMax = 0;
    bAfectaObstaculos = true;

    bonusAtaque = 0;
    XdDanio = 1;
    daniodX = 8; //1d6
    tipoDanio = 3; //Contundente
    criticoRangoHab = 0;




      tipoPorcentaje = 1;




    imHab = Resources.Load<Sprite>("imHab/Purificadora_GolpeBaston");
    ActualizarDescripcion();
       
    }

   
     public override void ActualizarDescripcion()
     {
        bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
        bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
        var statsUI = ObtenerStatsDescripcionUI();

        int fuerzaActual = statsUI.Fuerza;
        int ataqueActual = statsUI.Ataque;
        int criticoMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
        int pifiaPorcentaje = 5;
        int criticoPorcentaje = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
        string ataqueTxt = ataqueActual == 0 ? string.Empty : ataqueActual > 0 ? $" + {ataqueActual}" : $" - {Mathf.Abs(ataqueActual)}";
        string bonusAtaqueTxt = bonusAtaque == 0 ? string.Empty : bonusAtaque > 0 ? $" + {bonusAtaque}" : $" - {Mathf.Abs(bonusAtaque)}";
        string rangoDanio = FormatearRangoDados(XdDanio, daniodX);
        string colorEncabezado = "#44d3ec";
        string colorValor = "#ffffff";
        string colorFuerza = "#d9822b";
        string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
        string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
        string costoSuperior = cooldownMax > 0
          ? $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}"
          : $"{costoAP} {iconoAP}";
        bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
        string titulo = esIngles ? "Staff Strike" : esChino ? "法杖打击" : esPortugues ? "Golpe de Cajado" : "Golpe de Bastón";
        nombre = titulo;
        string subtitulo = esIngles
          ? "Basic melee staff attack."
          : esChino
            ? "基础的法杖近战攻击。"
            : esPortugues
              ? "Ataque corpo a corpo básico com cajado."
              : "Ataque cuerpo a cuerpo básico con bastón.";

        if (esChino)
        {
          string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"力量（{fuerzaActual}）");
          string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
          string danoZh = TerminoDescripcion(TerminoDescripcionId.DanioContundente, "钝击伤害", "dano_contundente");
          txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
            titulo,
            subtitulo,
            new[]
            {
              LineaDescripcion("目标", "1 名近战范围内的敌人"),
              LineaDescripcion("效果", $"命中时，造成 {rangoDanio} + {fuerzaZh} 点{danoZh}。"),
              LineaDescripcion("攻击检定", $"1d20 + {fuerzaZh}{ataqueTxt}{bonusAtaqueTxt} 对抗{defensaZh}。大失败：{pifiaPorcentaje}%。暴击：{criticoPorcentaje}%。", 1)
            },
            mostrarIconoMelee: true);
          return;
        }

        if (esIngles)
        {
          string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Strength ({fuerzaActual})");
          string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
          string danioContundente = TerminoDescripcion(TerminoDescripcionId.DanioContundente, "Bludgeoning damage", "dano_contundente");
          txtDescripcion = ConstruirDescripcionNormalizadaIngles(
            titulo,
            subtitulo,
            new[]
            {
              LineaDescripcion("Target", ObjetivoMeleeUnitarioIngles),
              LineaDescripcion("Effect", $"Deals {rangoDanio} + {fuerza} as {danioContundente} on hit."),
              LineaDescripcion("Attack Roll", $"1d20 + {fuerza}{ataqueTxt}{bonusAtaqueTxt} vs {defensa}. Fumble: {pifiaPorcentaje}%. Crit: {criticoPorcentaje}%.", 1)
            },
            mostrarIconoMelee: true);
          return;
        }

        if (esPortugues)
        {
          string forca = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Força ({fuerzaActual})");
          string defesa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
          string danoContundente = TerminoDescripcion(TerminoDescripcionId.DanioContundente, "dano Contundente", "dano_contundente");
          txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
            titulo,
            subtitulo,
            new[]
            {
              LineaDescripcion("Alvo", "1 alvo em alcance corpo a corpo"),
              LineaDescripcion("Efeito", $"Causa {rangoDanio} + {forca} como {danoContundente} ao acertar."),
              LineaDescripcion("Rolagem de ataque", $"1d20 + {forca}{ataqueTxt}{bonusAtaqueTxt} vs {defesa}. Falha crítica: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%.", 1)
            },
            mostrarIconoMelee: true);
          return;
        }

        {
          string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Fuerza ({fuerzaActual})");
          string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
          string danioContundente = TerminoDescripcion(TerminoDescripcionId.DanioContundente, "daño Contundente", "dano_contundente");
          txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
            titulo,
            subtitulo,
            new[]
            {
              LineaDescripcion("Objetivo", "1 objetivo en alcance cuerpo a cuerpo"),
              LineaDescripcion("Efecto", $"Causa {rangoDanio} + {fuerza} como {danioContundente} al impactar."),
              LineaDescripcion("Tirada de ataque", $"1d20 + {fuerza}{ataqueTxt}{bonusAtaqueTxt} vs {defensa}. Pifia: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%.", 1)
            },
            mostrarIconoMelee: true);
          return;
        }

        string cuerpo = "";
        if (esIngles)
        {
          cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Melee attack</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>1 enemy in melee range</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Attack Roll:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Strength ({fuerzaActual})</color>{ataqueTxt}{bonusAtaqueTxt} vs Defense. Fumble: {pifiaPorcentaje}%. Crit: {criticoPorcentaje}%</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Strength ({fuerzaActual})</color>. Type: Bludgeoning</color>";
        }
        else if (esPortugues)
        {
          cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque corpo a corpo</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>1 inimigo em alcance corpo a corpo</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Rolagem:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Forca ({fuerzaActual})</color>{ataqueTxt}{bonusAtaqueTxt} vs Defesa. Falha critica: {pifiaPorcentaje}%. Critico: {criticoPorcentaje}%</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Forca ({fuerzaActual})</color>. Tipo: Contundente</color>";
        }
        else
        {
          cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque melee</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>1 enemigo en alcance melee</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Tirada:</b></color> <color={colorValor}>1d20 + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>{ataqueTxt}{bonusAtaqueTxt} vs Defensa. Pifia: {pifiaPorcentaje}%. Crítico: {criticoPorcentaje}%</color>\n";
          cuerpo += $"<color={colorEncabezado}><b>Daño:</b></color> <color={colorValor}>{rangoDanio} + <color={colorFuerza}>Fuerza ({fuerzaActual})</color>. Tipo: Contundente</color>";
        }

        txtDescripcion =
          $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
          $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n" +
          "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
          cuerpo;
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
       float defensaObjetivo = objetivo.ObtenerdefensaActual();
       print("Defensa: "+ defensaObjetivo);
       
       int danioMarca = 0;


       float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
             int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, criticoRango, objetivo, 1); // En habilidades caballero +1 a pifia, debilidad de Caballero
       print("Resultado tirada "+resultadoTirada);
     
     
       LiturgiaFx.Golpe(scEstaUnidad, VfxKit.Pecho(objetivo), resultadoTirada);
       if(resultadoTirada == -1)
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
         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza+danioMarca;

         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

         danio -= danio/2; //Reduce 50% por roce

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);


       }
       else if (resultadoTirada == 2)
       {//GOLPE
         print("Golpe");

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza+danioMarca;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

         objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

       }
       else if (resultadoTirada == 3)
       {//CRITICO
         print("Crítico");

         float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza+danioMarca;
         danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
      
         objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
       }
     
        objetivo.AplicarDebuffPorAtaquesreiterados(1);
       }   
     else if (obj is Obstaculo) //Acá van los efectos a Obstaculos
     {
       Obstaculo objetivo = (Obstaculo)obj;
       LiturgiaFx.Golpe(scEstaUnidad, LiturgiaFx.Centro(objetivo), 2);
       //---


       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
       
        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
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
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasRango(1+rangoPlus,1);
    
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
