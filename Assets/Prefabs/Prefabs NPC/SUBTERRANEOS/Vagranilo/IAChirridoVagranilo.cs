using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IAChirridoVagranilo : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Chirrido de Vagranilo";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 4;
      hCooldownMax = 3;
      esHostil = true;
      prioridad = 5;
      costoAP = 1;
      afectaObstaculos = false;
      


      hActualCooldown = UnityEngine.Random.Range(0, 3);

      bonusAtaque = 0;
      XdDanio = 0;
      daniodX = 0; 
      tipoDanio = 0; 


      

    
   }

    void Start()
    {
      prioridad = 5;
    }

  protected override int PausaAntesVolverMs => 440;

  public override List<object> ListaHayObjetivosAlAlcance()
  {
    // La IA debe descartar la habilidad antes de gastar PA si no hay blanco válido.
    var posibles = base.ListaHayObjetivosAlAlcance();
    posibles.RemoveAll(o => !(o is Unidad u) || !u || u.HP_actual <= 0 || u.estado_inmovil > 0);
    return posibles;
  }

  public override async Task ActivarHabilidad()
  {
    if (!(EstablecerObjetivoPrioritario() is Unidad objetivo) || !objetivo) return;
    scEstaUnidad.CambiarAPActual(-costoAP);
    hActualCooldown = hCooldownMax;
    await PrepararInicioAnimacionConImpactoAsync(null, objetivo, async () =>
    {
      await VagraniloVfx.ChirridoAsync(scEstaUnidad, new[] { objetivo }, 1300, PuedeResolverAccionIA);
      if (PuedeResolverAccionIA() && objetivo && objetivo.HP_actual > 0)
        AplicarEfectosHabilidad(objetivo);
    });
  }

  public GameObject VFXEstadoPrefab;
    public override void EjecutarEfectosHabilidad(object obj)
    {
   
     if(obj is Unidad)
     {
        Unidad objetivo = (Unidad)obj;
        bool afectado = objetivo.TiradaSalvacion(3, 11);
        VagraniloVfx.Resonancia(objetivo, afectado);
        if (afectado)
          {
            //Si falla, se aturde y hace 2d4 daño verdadero
            Estados.Aplicar_Aturdido(objetivo, 1, scEstaUnidad);
            objetivo.RecibirDanio(TiradaDeDados.TirarDanio(scEstaUnidad, 2,4), 10, false,scEstaUnidad);

          }
     }
         
    }

    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
    // Obtener la unidad dueña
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

  
 
  

