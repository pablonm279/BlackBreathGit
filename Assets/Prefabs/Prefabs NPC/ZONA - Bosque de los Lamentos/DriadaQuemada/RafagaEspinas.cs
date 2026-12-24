using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class RafagaEspinas : IAHabilidad
{
    internal const int DanioBasePlano = 2;

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


  void Awake()
   {
      nombre = "Ráfaga de Espinas";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 4;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 3;
      afectaObstaculos = true;



      hActualCooldown = hCooldownMax;

      bonusAtaque = 0;
      XdDanio = 4;
      daniodX = 4; //4d4+2
      tipoDanio = 2; //Perforante
   }

    void Start()
    {
      prioridad = pPrioridad;
    }

  object Objetivo;
   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

     // scEstaUnidad.ReproducirAnimacionAtaque();

      Objetivo = EstablecerObjetivoPrioritario();
      PrepararInicioAnimacion(null,Objetivo);
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Espinas", .05f);

      Task impactoPendiente = Objetivo != null ? CrearProyectil(Objetivo) : Task.CompletedTask;
      await impactoPendiente;

      if (Objetivo != null)
      {
          AplicarEfectosHabilidad(Objetivo);
      }
   }

   internal Task CrearProyectil(object objetivo)
    {
        if (objetivo == null)
        {
            return Task.CompletedTask;
        }

        return LanzarProyectilAsync(objetivo);
    }

    private async Task LanzarProyectilAsync(object objetivo)
    {
        await BattleManager.DelayCombateAsync(50);

        Transform destino = null;
        if (objetivo is Unidad unidad)
        {
            destino = unidad.transform;
        }
        else if (objetivo is Obstaculo obstaculo)
        {
            destino = obstaculo.transform;
        }

        if (destino == null) return;

        AudioNPC.Accion(this);
        var proyectil = new GameObject("Ráfaga de espinas");
        GraficoBosqueFx.CopiarSonido(BattleManager.Instance.contenedorPrefabs.DriadaQuemada_Espina, proyectil);
        ArrowFlight flight = proyectil.AddComponent<ArrowFlight>();
        flight.Configure(transform, destino, 0.35f, 4.9f);
        EspinasDriadaFx.Lanzar(flight);
        await flight.EsperarImpactoAsync();
    }
    public override void EjecutarEfectosHabilidad(object obj)
    {

     if(obj is Unidad)
     {


        Unidad objetivo = (Unidad)obj;

        float defensaObjetivo = objetivo.ObtenerdefensaActual();

        int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarAgilidad, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
        EspinasDriadaFx.Impacto(scEstaUnidad, VfxKit.PuntoEntrada(objetivo), resultadoTirada);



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
       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX) + DanioBasePlano;
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       danio -= danio/2; //Reduce 50% por roce

       objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);


     }
     else if (resultadoTirada == 2)
     {//GOLPE
       print("Golpe");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX) + DanioBasePlano;
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);


     }
     else if (resultadoTirada == 3)
     {//CRITICO
       print("Critico");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX) + DanioBasePlano;
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       objetivo.RecibirDanio(danio, tipoDanio, true,  scEstaUnidad);

     }

      objetivo.AplicarDebuffPorAtaquesreiterados(1);

     }
      else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          EspinasDriadaFx.Impacto(scEstaUnidad, objetivo.puntoEntrante ? objetivo.puntoEntrante.position : objetivo.transform.position, 2);

          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX) + DanioBasePlano;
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

  
 
  

