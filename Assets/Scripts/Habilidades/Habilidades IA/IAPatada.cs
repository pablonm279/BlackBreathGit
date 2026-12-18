using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IAPatada : IAHabilidad
{

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Acido - 8: Arcano
   
  void Awake()
   {
      nombre = "IA Patada";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = true;
      hAlcance = 1;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 1;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = 10;
      XdDanio = 2;
      daniodX = 8; //3d8
      tipoDanio = 3; //Contundente


   
    
   }

   void Start()
    {
      prioridad = pPrioridad;
    }


   public async override Task ActivarHabilidad()
   {
    if (!PuedeResolverAccionIA())
    {
      return;
    }

    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      object Objetivo = EstablecerObjetivoPrioritario(); //Esto es cuando el objetivo es uno solo,
      bool hayOtraMeleePendiente = false; // Fuerza retorno antes de otro ataque
      AudioNPC.Accion(this);
      await EjecutarMeleeConAproximacionAsync(Objetivo, async () =>
      {
        if (Objetivo == null)
        {
          Objetivo = EstablecerObjetivoPrioritario();
        }

        if (Objetivo != null)
        {
          AplicarEfectosHabilidad(Objetivo);
        }
        await Task.CompletedTask;
      }, hayOtraMeleePendiente, !hayOtraMeleePendiente);
     
   }

    
    public override void EjecutarEfectosHabilidad(object obj)
    {
     if(obj is Unidad)
     {
          Unidad objetivo = (Unidad)obj;
          float defensaObjetivo = objetivo.ObtenerdefensaActual();
        //  print("Defensa: "+ defensaObjetivo);

          int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
        //  print("Resultado tirada "+resultadoTirada);
          
        

          if(resultadoTirada == -1)
          {//PIFIA 
        //    print("Pifia");
            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
            //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
       scEstaUnidad.EstablecerAPActualA(0);
            
          }
          else if (resultadoTirada == 0)
          {//FALLO
           // print("Fallo");

            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

          }
          else if (resultadoTirada == 1)
          {//ROCE
         //   print("Roce");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
             danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            danio -= danio/2; //Reduce 50% por roce

            objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);


          }
          else if (resultadoTirada == 2)
          {//GOLPE
         //   print("Golpe");

            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
             danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            

            objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);

          }
          else if (resultadoTirada == 3)
          {//CRITICO
          //  print("Crítico");

            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
             danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            
            
            
            objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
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

public override object EstablecerObjetivoPrioritario() 
{
    // Obtener la unidad duena
    Unidad unidadDuena = gameObject.GetComponent<Unidad>();
    if (unidadDuena == null) return null;

    // Filtrar las unidades
    var unidades = objPosibles.OfType<Unidad>().ToList();
    // Filtrar los obstaculos
    var obstaculos = objPosibles.OfType<Obstaculo>().ToList();

    // Ordenar las unidades primero por posX y luego por la diferencia en posY
    var unidadesOrdenadas = unidades
        .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDuena.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la primera
    if (unidadesOrdenadas.Any())
    {
        return unidadesOrdenadas.FirstOrDefault();
    }

    // Si no hay unidades, devolver el obstaculo
    var obstaculo = obstaculos.FirstOrDefault();
    return obstaculo;
}



}

  
 
  


