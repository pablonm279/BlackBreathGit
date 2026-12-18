using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IALevantarVuelo : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Vuelo Alto";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 1;
      hCooldownMax = 3;
      esHostil = false;
      prioridad = 15;
      costoAP = 4;
      afectaObstaculos = false;
      


      hActualCooldown = UnityEngine.Random.Range(0, 3);

      bonusAtaque = 0;
      XdDanio = 0;
      daniodX = 0; 
      tipoDanio = 0; 


      

    
   }

    void Start()
    {
      prioridad = 15;
    }

  object Objetivo;
  public async override Task ActivarHabilidad()
  {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

    scEstaUnidad.ReproducirAnimacionAtaque();

    Objetivo = scEstaUnidad;
    PrepararInicioAnimacion(null, Objetivo);
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("VueloAlto", 1.3f);//Despues de establecer objetivo


    hActualCooldown = hCooldownMax;



    await BattleManager.DelayCombateAsync(1300);
    //Esto es cuando el objetivo es uno solo,
    AplicarEfectosHabilidad(Objetivo);
      
    await BattleManager.DelayCombateAsync(1300);
     
   }

      void VFXAplicar(GameObject objetivo)
    {
      GameObject VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_EnvenenarArmaAI");

    GameObject vfx = AudioClases.Visual(VFXenObjetivo, objetivo.transform.position, objetivo.transform.rotation);
    vfx.transform.parent = objetivo.transform;
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }

  public GameObject VFXEstadoPrefab;
    public override void EjecutarEfectosHabilidad(object obj)
    {
   
     if(obj is Unidad)
     {

     
        Unidad objetivo = (Unidad)obj;
        EnemigoVfx.Vuelo(objetivo);
        VfxKit.AnilloVertical(VfxKit.Pecho(scEstaUnidad,.33f),new Color(.67f,.86f,1f),.71f,.09f,.38f,.31f);
        
       // VFXAplicar(objetivo.gameObject);
     
       /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
      Buff buff = new Buff();
       buff.buffNombre = "Vuelo Alto"; 
       buff.boolfDebufftBuff = true;
       buff.DuracionBuffRondas = 2;
       buff.cantAtaque += 2;
       buff.cantDefensa += 2;
       buff.AplicarBuff(objetivo);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
      
     }
         
    }




public override object EstablecerObjetivoPrioritario()
{
   
    return scEstaUnidad;
}

  public override List<object> ListaHayObjetivosAlAlcance() //necesario para self buffearse
  {
    return new List<object> { scEstaUnidad };

  }

}

  
 
  


