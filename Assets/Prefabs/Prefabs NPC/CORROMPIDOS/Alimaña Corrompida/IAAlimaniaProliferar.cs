using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using Unity.VisualScripting;
using System.Threading.Tasks;

public class IAAlimaniaProliferar : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Proliferar Corrupción";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 2;
      esMelee = false;
      hAlcance = 6;
      hCooldownMax = 3;
      esHostil = false;
      prioridad = 4;
      costoAP = 4;
      afectaObstaculos = false;
      


      hActualCooldown = UnityEngine.Random.Range(0, 4); //Cooldown aleatorio entre 0 y 2

      


      

    
   }

    void Start()
    {
      prioridad = 4;
    }
  void VFXAplicar(GameObject objetivo)
    {
      GameObject VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_AlimaniaProliferar");

    GameObject vfx = AudioClases.Visual(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }
   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
     
      scEstaUnidad.ReproducirAnimacionAtaque();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Proliferar", .8f);
            PrepararInicioAnimacion(null,scEstaUnidad);//Despues de establecer objetivo


      hActualCooldown = hCooldownMax;
       
    
      await BattleManager.DelayCombateAsync(800);
      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(scEstaUnidad);
     
   }


  public override void EjecutarEfectosHabilidad(object obj)
  {
    CrearCorrsionAlrededor(obj as Unidad);
     VFXAplicar(scEstaUnidad.gameObject);
    }

  void CrearCorrsionAlrededor(Unidad obj)
  {
    Casilla pos = obj.CasillaPosicion;
    List<Casilla> casillas = pos.ObtenerCasillasAlrededor(3);

    if (casillas != null && casillas.Count > 0)
    {
      // Filtrar casillas que no tengan ningún componente de tipo Trampa
      var casillasLibres = casillas
        .Where(c => c != null && c.Presente == null && c.GetComponent<Trampa>() == null)
        .OrderBy(x => UnityEngine.Random.value)
        .Take(3)
        .ToList();

      foreach (var c in casillasLibres)
      {
        EnemigoVfx.Corrupcion(c, UnityEngine.Random.Range(0f, 0.25f));
        var trampa = c.AddComponent<TrampaMasaContaminada>();
        trampa.Inicializar();
        trampa.AsignarCreador(scEstaUnidad);
      }
    }
  }
  public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
  {
    return this; 

  } 


}

  
 
  



