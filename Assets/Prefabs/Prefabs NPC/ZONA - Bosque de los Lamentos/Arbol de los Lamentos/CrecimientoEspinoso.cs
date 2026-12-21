using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class CrecimientoEspinoso : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Crecimiento Espinoso";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 5;
      esMelee = false;
      hAlcance = 6;
      hCooldownMax = 3;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 3;
      afectaObstaculos = false;
      


      hActualCooldown = 0;


    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }

  public override List<object> ListaHayObjetivosAlAlcance()
  {
    if (ObtenerFilasDisponibles().Count >= 2)
      return base.ListaHayObjetivosAlAlcance();

    objPosibles.Clear();
    return objPosibles;
  }

  public async override Task ActivarHabilidad()
  {
    if (ObtenerFilasDisponibles().Count < 2)
      return;

      AudioNPC.Accion(this);
      scEstaUnidad.ReproducirAnimacionAtaque();
      var aspecto = scEstaUnidad.GetComponent<LamentosAspecto2D>();
      bool cuerpo2D = aspecto && aspecto.Casteo(TipoVFXArbolLamentos.Crecimiento);
      if (!cuerpo2D)
      {
        SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Crecimiento", 1.3f);
        ArbolLamentosVFX.CrearCasteo(scEstaUnidad, TipoVFXArbolLamentos.Crecimiento);
      }

     
    
      await BattleManager.DelayCombateAsync(1300);
      if (cuerpo2D && aspecto) aspecto.ResolvioCrecimiento();
      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(scEstaUnidad);
     
   }

  public GameObject VFXEstadoPrefab;
  public override void EjecutarEfectosHabilidad(object obj)
  {
    // Recalcular al resolver: el tablero puede cambiar durante la animacion.
    var filas = ObtenerFilasDisponibles();
    if (filas.Count < 2)
      return;

    int primera = UnityEngine.Random.Range(0, filas.Count);
    var filaPrimera = filas[primera];
    filas.RemoveAt(primera);
    var filaSegunda = filas[UnityEngine.Random.Range(0, filas.Count)];

    scEstaUnidad.CambiarAPActual(-costoAP);
    hActualCooldown = hCooldownMax;
    PlantarFila(filaPrimera);
    PlantarFila(filaSegunda);
  }

  private List<List<Casilla>> ObtenerFilasDisponibles()
  {
    var filas = new List<List<Casilla>>(5);
    if (!scEstaUnidad || !scEstaUnidad.CasillaPosicion || !scEstaUnidad.CasillaPosicion.ladoOpuesto)
      return filas;

    var lado = scEstaUnidad.CasillaPosicion.ladoOpuesto.GetComponent<LadoManager>();
    if (!lado)
      return filas;

    AgregarFila(lado.c1x1, lado.c2x1, lado.c3x1);
    AgregarFila(lado.c1x2, lado.c2x2, lado.c3x2);
    AgregarFila(lado.c1x3, lado.c2x3, lado.c3x3);
    AgregarFila(lado.c1x4, lado.c2x4, lado.c3x4);
    AgregarFila(lado.c1x5, lado.c2x5, lado.c3x5);
    return filas;

    void AgregarFila(Casilla a, Casilla b, Casilla c)
    {
      var fila = new List<Casilla>(3);
      AgregarCasilla(a);
      AgregarCasilla(b);
      AgregarCasilla(c);
      if (fila.Count > 0)
        filas.Add(fila);

      void AgregarCasilla(Casilla casilla)
      {
        // Las raices pueden crecer bajo unidades; las trampas no sobreviven bajo obstaculos.
        if (casilla && casilla.gameObject.activeInHierarchy
            && !casilla.bTieneObstaculo() && !casilla.GetComponent<TrampaEnredaderaEspinosa>())
          fila.Add(casilla);
      }
    }
  }

  private void PlantarFila(List<Casilla> fila)
  {
    foreach (var casilla in fila)
    {
      var trampa = casilla.gameObject.AddComponent<TrampaEnredaderaEspinosa>();
      trampa.Inicializar(VFXEstadoPrefab);
      trampa.AsignarCreador(scEstaUnidad);
    }
  }

    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
     return null;
   }



}

  
 
  


