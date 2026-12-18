using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IAArcoGoblin : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "IA Arco";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 5;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 1;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = 10;
      XdDanio = 8;
      daniodX = 1; //3d5
      tipoDanio = 1; //Contundente


      

    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }

  object Objetivo;
   public async override Task ActivarHabilidad()
   {
    if (!PuedeResolverAccionIA())
    {
      return;
    }

    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
     
      ReproducirAnimacionSegunTipo();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Tiro", .90f);

      Objetivo = EstablecerObjetivoPrioritario();
    
      Invoke("CrearProyectil", 0.9f);

     
    
      await BattleManager.DelayCombateAsync(1300);

      if (!PuedeResolverAccionIA())
      {
        return;
      }

      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(Objetivo);
     
   }

   void CrearProyectil()
   {
      if (!PuedeResolverAccionIA())
      {
        return;
      }

      GameObject flechaPrefab = BattleManager.Instance.contenedorPrefabs.Flecha;
      GameObject Proyectil = AudioNPC.Proyectil(this, flechaPrefab);
      var vueloGoblin = Proyectil.GetComponent<ArrowFlight>();
      vueloGoblin.startMarker = transform;
      if(SecuenciaNPC.De(scEstaUnidad)!=null && scEstaUnidad.uImage){
          var rt=scEstaUnidad.uImage.rectTransform;
          var r=rt.rect;
          float k=SecuenciaNPC.De(scEstaUnidad).Escala(r);
          var inicio=rt.TransformPoint(new Vector3(r.center.x-94f*k*SecuenciaNPC.CorreccionX(rt),SecuenciaNPC.De(scEstaUnidad).Apoyo(r)+180f*k,0));
          vueloGoblin.salidaLancero=inicio;
          VfxKit.AnilloVertical(inicio,new Color(.87f,.74f,.44f),.22f,.04f,.16f,.28f);
      }
    
     
      if(Objetivo != null)
      {
     
      if(Objetivo is Unidad)
      {
        Unidad obj = (Unidad)Objetivo;
       Proyectil.GetComponent<ArrowFlight>().endMarker = obj.transform;
      }
      else if(Objetivo is Obstaculo)
      {
        Obstaculo obj = (Obstaculo)Objetivo;
       Proyectil.GetComponent<ArrowFlight>().endMarker = obj.transform;
      }
      }
     
   }
    public override void EjecutarEfectosHabilidad(object obj)
    {
      if(obj is Unidad)
     {
          Unidad objetivo = (Unidad)obj;
     
     float defensaObjetivo = objetivo.ObtenerdefensaActual();
//     print("Defensa: "+ defensaObjetivo);

     int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarAgilidad, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
   //  print("Resultado tirada "+resultadoTirada);
     
   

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
       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       danio -= danio/2; //Reduce 50% por roce

       objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);


     }
     else if (resultadoTirada == 2)
     {//GOLPE
       print("Golpe");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);
    

     }
     else if (resultadoTirada == 3)
     {//CRITICO
       print("Critico");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
      
       objetivo.RecibirDanio(danio, tipoDanio, true,  scEstaUnidad);
    
     }
     
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
     }
      else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
           
          objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }

   
    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
      // Obtener la unidad dueña
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null) return null;
   
    // Filtrar las unidades
     print("Sel objPosibles "+objPosibles.Count);
   
     
    var unidades = objPosibles.OfType<Unidad>().ToList();
    print("Sel obj unidades cant: "+unidades.Count);
    // Filtrar los obstáculos
    var obstaculos = objPosibles.OfType<Obstaculo>().ToList();
     print("Sel obj obstaculos cant: "+obstaculos.Count);

    // Ordenar las unidades primero por posX y luego por la diferencia en posY
   
    var unidadesOrdenadas = unidades
        .OrderBy(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDueña.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la primera
    if (unidadesOrdenadas.Any())
    {
       
        return unidadesOrdenadas.FirstOrDefault();
    }else{print("lista unidades vacia");}

    // Si no hay unidades, devolver el obstáculo
     if (obstaculos.Any())
     {
       var obstaculo = obstaculos.FirstOrDefault();
      
       return obstaculo;
     }

  
     return null;
   }



}

  
 
  


