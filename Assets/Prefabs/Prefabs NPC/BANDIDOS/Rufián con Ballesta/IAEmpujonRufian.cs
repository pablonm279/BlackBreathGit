using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Data.Common;

public class IAEmpujonRufian : IAHabilidad
{

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano - 9: Necro

   
  void Awake()
   {
      nombre = "Empujón Rufián";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = true;
      hAlcance = 1;
      hCooldownMax = 3;
      esHostil = true;
      prioridad = 3;
      costoAP = 1;
      afectaObstaculos = true;
      


      hActualCooldown = 0;

      bonusAtaque = 0;
      XdDanio = 3;
      daniodX = 6; //3d6+3
      tipoDanio = 3; //Contundente


   
    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }


   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;
      
      scEstaUnidad.ReproducirAnimacionAtaque();
            object Objetivo = EstablecerObjetivoPrioritario(); //Esto es cuando el objetivo es uno solo,
                  PrepararInicioAnimacion(null,Objetivo);//Despues de establecer objetivo


      await BattleManager.DelayCombateAsync(450);
      AplicarEfectosHabilidad(Objetivo);
     
   }

    
    public override void EjecutarEfectosHabilidad(object obj)
    {
     if(obj is Unidad)
     {
          Unidad objetivo = (Unidad)obj;
          float defensaObjetivo = objetivo.ObtenerdefensaActual();

          int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
          EnemigoVfx.Golpe(EnemigoVfx.Estilo.Empujon, scEstaUnidad, objetivo, resultadoTirada);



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
        float danio = TiradaDeDados.TirarDados(XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio + 1, tipoDanio, false, scEstaUnidad);
         VFXAplicar(objetivo.gameObject);

      }
      else if (resultadoTirada == 2)
      {//GOLPE
       //   print("Golpe");

        float danio = TiradaDeDados.TirarDados(XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
        VFXAplicar(objetivo.gameObject);

        objetivo.RecibirDanio(danio + 4, tipoDanio, false, scEstaUnidad);
        if (objetivo.TiradaSalvacion(1, 14))
        {
          IntentarEmpujarObjetivo(objetivo, 2);
          /////////////////////////////////////////////
          //BUFF ---- Así se aplica un buff/debuff
          Buff buff = new Buff();
          buff.buffNombre = "Desestabilizado";
          buff.boolfDebufftBuff = false;
          buff.DuracionBuffRondas = 1;
          buff.cantAPMax -= 1;
          buff.AplicarBuff(objetivo);
          // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
          Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);

        }



      }
      else if (resultadoTirada == 3)
      {//CRITICO
       //  print("Critico");

        float danio = TiradaDeDados.TirarDados(XdDanio, daniodX);
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);


        VFXAplicar(objetivo.gameObject);

        objetivo.RecibirDanio(danio + 6, tipoDanio, true, scEstaUnidad);
         if (objetivo.TiradaSalvacion(1, 15))
        {
          IntentarEmpujarObjetivo(objetivo, 2);
          /////////////////////////////////////////////
          //BUFF ---- As se aplica un buff/debuff
          Buff buff = new Buff();
          buff.buffNombre = "Desestabilizado";
          buff.boolfDebufftBuff = false;
          buff.DuracionBuffRondas = 1;
          buff.cantAPMax -= 1;
          buff.AplicarBuff(objetivo);
          // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
          Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
           
       }


      }
          
            objetivo.AplicarDebuffPorAtaquesreiterados(1);
     }
     else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          
          float danio = TiradaDeDados.TirarDados(XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
          objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }
  void IntentarEmpujarObjetivo(Unidad objetivo, int cantidad)
   {
     if (objetivo == null || objetivo.HP_actual <= 0f || !objetivo.gameObject.activeInHierarchy)
     {
       return;
     }
     objetivo.EmpujarUnidad(cantidad);
   }
   void VFXAplicar(GameObject objetivo)
    {
      GameObject VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_HombroRufian");

    GameObject vfx = Instantiate(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }
public override object EstablecerObjetivoPrioritario() 
{
    // Obtener la unidad duea
    Unidad unidadDuea = gameObject.GetComponent<Unidad>();
    if (unidadDuea == null) return null;

    // Filtrar las unidades
    var unidades = objPosibles.OfType<Unidad>().ToList();
    // Filtrar los obstculos
    var obstaculos = objPosibles.OfType<Obstaculo>().ToList();

    // Ordenar las unidades primero por posX y luego por la diferencia en posY
    var unidadesOrdenadas = unidades
        .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDuea.CasillaPosicion.posY))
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


 public GameObject VFXEstadoPrefab;


}

  
 
  


