using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class Enredar : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Enredar";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 4;
      hCooldownMax = 2;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      prioridad = pPrioridad;
      costoAP = 2;
      afectaObstaculos = true;
      


      hActualCooldown = 0;

      bonusAtaque = 0;
      XdDanio = 0;
      daniodX = 0; 
      tipoDanio = 0; 


      

    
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
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Enredar", 1.3f);
      VfxKit.AnilloSuelo(VfxKit.Pies(scEstaUnidad),EnemigoSoporteVfx.ColorEspectro,.12f,.84f,.41f,.32f,.86f);//Despues de establecer objetivo

    
     hActualCooldown = hCooldownMax;

     
    
      await BattleManager.DelayCombateAsync(1300);
      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(Objetivo);
     
   }

  public GameObject VFXEstadoPrefab;
    public override void EjecutarEfectosHabilidad(object obj)
    {
   
     if(obj is Unidad)
     {

     
        Unidad objetivo = (Unidad)obj;
        VfxKit.AnilloSuelo(VfxKit.Pies(objetivo), new Color(.52f, .68f, .16f), .15f, .84f, .31f, .5f);
     
         if(objetivo.TiradaSalvacion(2, 12) && objetivo.estado_inmovil > -1 && objetivo.estado_inmovil < 1)
          {
            /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Enredadera Ardiente";
            buff.buffDescr = "Inmóvil, Melee solo adyacente.";
            buff.boolfDebufftBuff = false;
            buff.DuracionBuffRondas = 2;
            buff.cantAPMax -= 1;
            buff.cantDefensa -= 2;
            buff.AplicarBuff(objetivo);

            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);

            Estados.Aplicar_Inmovil(objetivo, buff.DuracionBuffRondas + 1, scEstaUnidad);
            buffComponent.goVFX = EnredaderaBosqueFx.Crear(objetivo, VFXEstadoPrefab);
            Estados.Aplicar_Ardiendo(objetivo, buff.DuracionBuffRondas * 2, scEstaUnidad);

          }
         

            
   

   
     
   
      
     }
         
    }

   
    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
    // Obtener la unidad duea
    Unidad unidadDuea = gameObject.GetComponent<Unidad>();
    if (unidadDuea == null) return null;
  
    var unidades = objPosibles.OfType<Unidad>().ToList();
  
  // Remover las unidades inmviles recorriendo de atrs hacia adelante
    for (int i = unidades.Count - 1; i >= 0; i--)
    {
      if (unidades[i].estado_inmovil > 0)
      {
          unidades.RemoveAt(i);
      }
    }
    // Ordenar las unidades primero por posX y luego por la diferencia en posY
    var unidadesOrdenadas = unidades
        .OrderBy(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDuea.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la ultima (la mas cercana)
    if (unidadesOrdenadas.Any())
    {
      return unidadesOrdenadas.LastOrDefault();
    }

   
     return null;
   }



}

  
 
  



