using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class Manifestacion_Descargaarcana : IAHabilidad
{
    private const int PreparacionVisualMs = 250;

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


  void Awake()
   {
      nombre = "Descarga Arcana";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 6;
      hCooldownMax = 3;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 2;
      afectaObstaculos = true;



      hActualCooldown = hCooldownMax;

      bonusAtaque = 0;
      XdDanio = 2;
      daniodX = 4; //2d4
      tipoDanio = 8; //Arcano
   }

    void Start()
    {
      prioridad = pPrioridad;
    }

  object Objetivo;
   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

      Objetivo = EstablecerObjetivoPrioritario();
      PrepararInicioAnimacion(null,Objetivo);
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Descarga", PreparacionVisualMs / 1000f);//Despues de establecer objetivo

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
        await BattleManager.DelayCombateAsync(PreparacionVisualMs);

        GameObject proyectilPrefab = BattleManager.Instance.contenedorPrefabs.DescargaArcana;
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
            flight.Configure(transform, destino, 0.65f, 4.8f);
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

        int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarPoder, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
          ImpactoDescarga(objetivo, resultadoTirada);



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


    private void ImpactoDescarga(Unidad objetivo, int resultado)
    {
      if (objetivo == null) return;
      Vector3 punto = VfxKit.Pecho(objetivo, .53f);
      Color azul = new Color(.37f, .61f, .78f);
      Color nucleo = new Color(.63f, .75f, .82f);
      if (resultado <= 0)
      {
        Vector3 fuga = punto + Vector3.right * (VfxKit.Frente(scEstaUnidad) * VfxKit.Cas * .34f);
        VfxKit.Rafaga(fuga, azul, nucleo, 2,
          new VfxKit.Particulas { radio = .025f, velMin = .16f, velMax = .38f, tamMin = .012f,
            tamMax = .020f, vidaMin = .10f, vidaMax = .18f, alphaPico = .35f });
        return;
      }
      float intensidad = resultado == 1 ? .62f : resultado == 3 ? 1.24f : 1f;
      VfxKit.Destello(punto, nucleo, .075f, .33f * intensidad, .15f, .42f);
      VfxKit.Rafaga(punto, nucleo, azul, resultado == 3 ? 5 : resultado == 2 ? 3 : 2,
        new VfxKit.Particulas { radio = .04f, velMin = .26f, velMax = .63f, tamMin = .012f,
          tamMax = .025f, vidaMin = .12f, vidaMax = .23f, alphaPico = .54f });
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

  
 
  


