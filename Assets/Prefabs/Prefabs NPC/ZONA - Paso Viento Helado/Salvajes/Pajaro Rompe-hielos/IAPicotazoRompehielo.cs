using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Data.Common;

public class IAPicotazoRompehielo : IAHabilidad
{
    private bool bajarVueloTrasRetorno;

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano - 9: Necro


  void Awake()
  {
    nombre = "Picotazo Rompehielo";
    Usuario = this.gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 1;
    esMelee = true;
    hAlcance = 1;
    hCooldownMax = 0;
    esHostil = true;
    prioridad = 0;
    costoAP = 3;
    afectaObstaculos = true;



    hActualCooldown = 0;

    bonusAtaque = 0;
    XdDanio = 2;
    daniodX = 8; //
    tipoDanio = 2; //Perf
    


   
    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }


   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;
      bajarVueloTrasRetorno = false;

            object Objetivo = EstablecerObjetivoPrioritario(); //Esto es cuando el objetivo es uno solo,
    await GolpearAlLlegarAsync(Objetivo, "Picotazo");

      if (bajarVueloTrasRetorno)
      {
        await EsperarSecuenciaVisualAsync();
        if (PuedeResolverAccionIA())
        {
          await ForzarRetornoMeleeVisualAsync();
          if (PuedeResolverAccionIA()) scEstaUnidad.BajarVuelo();
        }
      }
     
   }
   
    
    public override void EjecutarEfectosHabilidad(object obj)
  {
    if (obj is Unidad)
    {
      Unidad objetivo = (Unidad)obj;
      float defensaObjetivo = objetivo.ObtenerdefensaActual();

      int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo);
      VfxKit.AnilloVertical(VfxKit.Pecho(objetivo.GetComponent<Unidad>(),.6f),new Color(.6f,.92f,1f),.31f,.06f,.19f,.33f);
      EnemigoVfx.Golpe(EnemigoVfx.Estilo.Picotazo, scEstaUnidad, objetivo, resultadoTirada);



      if (resultadoTirada == -1)
      {//PIFIA 
       //    print("Pifia");
        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
        //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
        scEstaUnidad.EstablecerAPActualA(0);
        bajarVueloTrasRetorno = true;

      }
      else if (resultadoTirada == 0)
      {//FALLO
       // print("Fallo");

        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
        bajarVueloTrasRetorno = true;

      }
      else if (resultadoTirada == 1)
      {//ROCE
       //   print("Roce");
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);


      }
      else if (resultadoTirada == 2)
      {//GOLPE
       //   print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);


        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
        AplicarEfecto(objetivo, 2);



      }
      else if (resultadoTirada == 3)
      {//CRITICO
       //  print("Critico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);




        objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
        AplicarEfecto(objetivo, 2);


      }

      objetivo.AplicarDebuffPorAtaquesreiterados(1);
    
    }
    else if (obj is Obstaculo)
    {
      Obstaculo objetivo = (Obstaculo)obj;

      float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
      danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
      objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
    }
  }

public override object EstablecerObjetivoPrioritario() 
{
    // Obtener la unidad duea
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null) return null;

    // Filtrar las unidades
    var unidades = objPosibles.OfType<Unidad>().ToList();
    // Filtrar los obstáculos
    var obstaculos = objPosibles.OfType<Obstaculo>().ToList();

    // Ordenar las unidades primero por posX y luego por la diferencia en posY
    var unidadesOrdenadas = unidades
        .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDueña.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la primera
    if (unidadesOrdenadas.Any())
    {
        return unidadesOrdenadas.FirstOrDefault();
    }

    // Si no hay unidades, devolver el obstculo
    var obstaculo = obstaculos.FirstOrDefault();
    return obstaculo;
}

 void AplicarEfecto(Unidad objetivo, int intensidad)
    {
      if (objetivo.TiradaSalvacion(2, 8+intensidad))
      {
        
        // BUFF ---- As se aplica un buff/debuff
        Buff buff = new Buff();
        buff.buffNombre = "Defensa vencida";
        buff.boolfDebufftBuff = false;
        buff.DuracionBuffRondas = 2;
        buff.cantDefensa -= 2;
        buff.esStackeable = false;
        buff.AplicarBuff(objetivo);
        // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
        Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
      }
    }

  public GameObject VFXEstadoPrefab;


}

  
 
  


