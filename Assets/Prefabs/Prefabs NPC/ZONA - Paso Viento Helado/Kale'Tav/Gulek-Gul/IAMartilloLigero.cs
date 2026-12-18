using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Data.Common;

public class IAMartilloLigero : IAHabilidad
{

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano - 9: Necro

   
  // Leve avance visual hacia el objetivo (mas cuanto mas lejos), luego vuelve. Solo visual.
  protected override float AproximacionLeveFraccion => 0.4f;
  protected override float AproximacionLeveMaxima => GulekGulVfx.TamanoCasilla() * 1.1f;

  void Awake()
   {
      nombre = "Martillo Pequeño";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 2; // unidad grande 2x2: alcanza toda la zona frontal (+-2 filas desde su ancla)
      esMelee = true;
      hAlcance = 1;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = 3;
      costoAP = 2;
      afectaObstaculos = true;
      


      hActualCooldown = 0;

      bonusAtaque = 1;
      XdDanio = 2;
      daniodX = 10; 
      tipoDanio = 3; //Perforante


   
    
   }

    void Start()
    {
      prioridad = 3;
    }


   public async override Task ActivarHabilidad()
   {

    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;

            object Objetivo = EstablecerObjetivoPrioritario(); //Esto es cuando el objetivo es uno solo,
    await GolpearAlLlegarAsync(Objetivo, "Ligero", () => VfxKit.AnilloSuelo(scEstaUnidad.transform.position,new Color(.91f,.68f,.34f),.48f,.08f,.42f,.35f));
      await BattleManager.DelayCombateAsync(600);
     
   }
   
   

  public override void EjecutarEfectosHabilidad(object obj)
  {
    if (obj is Unidad)
    {
      Unidad objetivo = (Unidad)obj;
      float defensaObjetivo = objetivo.ObtenerdefensaActual();

      int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo);
      EnemigoVfx.Golpe(EnemigoVfx.Estilo.Mazo, scEstaUnidad, objetivo, resultadoTirada);



      if (resultadoTirada == -1)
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
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio + 2, tipoDanio, false, scEstaUnidad);


      }
      else if (resultadoTirada == 2)
      {//GOLPE
       //   print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);


        objetivo.RecibirDanio(danio + 2, tipoDanio, false, scEstaUnidad);

       


      }
      else if (resultadoTirada == 3)
      {//CRITICO
       //  print("Critico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);




        objetivo.RecibirDanio(danio + 4, tipoDanio, true, scEstaUnidad);

      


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
    // Obtener la unidad dueña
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

    // Si no hay unidades, devolver el obstáculo
    var obstaculo = obstaculos.FirstOrDefault();
    return obstaculo;
  }


 public GameObject VFXEstadoPrefab;


}

  
 
  

