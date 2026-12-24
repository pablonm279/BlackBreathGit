using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using Unity.VisualScripting;
using System.Threading.Tasks;

public class IAAlimaniaAcido : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


  void Awake()
   {
      nombre = "Arrojar Corrosión";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 2;
      esMelee = false;
      hAlcance = 6;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = 0;
      costoAP = 4;
      afectaObstaculos = true;



      hActualCooldown = hCooldownMax;

      bonusAtaque = 0;
      XdDanio = 2;
      daniodX = 6; //2d8+4
      tipoDanio = 7; //Ácido
   }

    void Start()
    {
      prioridad = 0;
    }

  object Objetivo;
  public async override Task ActivarHabilidad()
  {
    Objetivo = EstablecerObjetivoPrioritario();

    PrepararInicioAnimacion(null,Objetivo);//Despues de establecer objetivo

    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

    scEstaUnidad.ReproducirAnimacionAtaque();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Acido", .05f);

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

        GameObject proyectilPrefab = BattleManager.Instance.contenedorPrefabs.ArrojarCorrosion;
        if (proyectilPrefab == null)
        {
            return;
        }

        GameObject proyectil = AudioNPC.Proyectil(this, proyectilPrefab);
        ArrowFlight flight = proyectil.GetComponent<ArrowFlight>();

        Transform destino = null;
        if (objetivo is Unidad unidad)
        {
            destino = unidad.transform;
        }
        else if (objetivo is Obstaculo obstaculo)
        {
            destino = obstaculo.transform;
        }

        if (flight != null && destino != null)
        {
            flight.Configure(transform, destino, 1.1f, 3.6f);
            AlimaniaVfx.Lanzar(proyectil);
            await flight.EsperarImpactoAsync();
        }
        else
        {
            await BattleManager.DelayCombateAsync(200);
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
     AlimaniaVfx.Romper(VfxKit.PuntoEntrada(objetivo), resultadoTirada, VfxKit.Frente(scEstaUnidad));
      //  print("Resultado tirada "+resultadoTirada);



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
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio + 2, tipoDanio, false, scEstaUnidad);


      }
      else if (resultadoTirada == 2)
      {//GOLPE
        print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        objetivo.RecibirDanio(danio + 4, tipoDanio, false, scEstaUnidad);

        CrearCorrsionAlrededor(objetivo);

      }
      else if (resultadoTirada == 3)
      {//CRITICO
        print("Critico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        objetivo.RecibirDanio(danio + 8, tipoDanio, true, scEstaUnidad);
        
        CrearCorrsionAlrededor(objetivo);


      }
     
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
     }
      else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          AlimaniaVfx.Romper(objetivo.puntoEntrante ? objetivo.puntoEntrante.position : objetivo.transform.position,
              2, VfxKit.Frente(scEstaUnidad));
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
           
          objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }

  void CrearCorrsionAlrededor(Unidad obj)
  {
    Casilla pos = obj.CasillaPosicion;
    List<Casilla> casillas = pos.ObtenerCasillasAlrededor(2);

    if (casillas != null && casillas.Count > 0)
    {
      var seleccionadas = casillas.OrderBy(x => UnityEngine.Random.value).Take(2).ToList();
      foreach (var c in seleccionadas)
      {
        var trampa = c.AddComponent<TrampaMasaContaminada>();
        trampa.InicializarAlimania(VfxKit.PuntoEntrada(obj), 0f);
        trampa.AsignarCreador(scEstaUnidad);
      }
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

  
 
  



