using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IABallestaRufian : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Tiro de Ballesta";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 4;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = 0;
      costoAP = 3;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = 0;
      XdDanio = 2;
      daniodX = 8; //2d8+3
      tipoDanio = 2; //Perforante


      

    
   }

    void Start()
    {
      prioridad = 0;
    }

  object Objetivo;
  ArrowFlight vueloBallesta;
  float segundosAccionSinPausa;
  bool midiendoDisparo;

  void Update()
  {
      if (midiendoDisparo && BattleManager.Instance != null && !BattleManager.Instance.PausaCombateActiva)
      {
          segundosAccionSinPausa += Time.unscaledDeltaTime;
      }
  }
   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
     
      ReproducirAnimacionSegunTipo();

      Objetivo = EstablecerObjetivoPrioritario();
                  PrepararInicioAnimacion(null,Objetivo);//Despues de establecer objetivo

    
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Tiro",.9f);
      segundosAccionSinPausa = 0f;
      midiendoDisparo = true;
      vueloBallesta = null;
      Invoke("CrearProyectil", 0.9f);

     
    
      await BattleManager.DelayCombateAsync(1100);
      midiendoDisparo = false;
      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(Objetivo);

      // Cancelación/objetivo inválido: no dejar que el proyectil espere un resultado que no va a llegar.
      if (vueloBallesta) vueloBallesta.CerrarSiNoHayContactoProgramado();
     
   }

    void CrearProyectil()
   {
      var batalla = BattleManager.Instance;
      if (!batalla || !this) return;
      Transform destino = Objetivo is Unidad unidad && unidad ? unidad.transform
        : Objetivo is Obstaculo obstaculo && obstaculo ? obstaculo.transform : null;
      GameObject flechaPrefab = batalla.contenedorPrefabs.Flecha;
      GameObject proyectil = AudioNPC.Proyectil(this, flechaPrefab);
      if (!proyectil || !destino) return;
      var vuelo = proyectil.GetComponent<ArrowFlight>();
      if (!vuelo) return;
      vuelo.Configure(transform, destino, 0.3f, 5.9f);
      // Si el frame del Invoke cae tarde, queda el vuelo original y el mismo sonido.
      if (midiendoDisparo)
      {
          vuelo.AjustarVentanaContactoReal(1.1f - segundosAccionSinPausa);
          vueloBallesta = vuelo;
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
     EnemigoVfx.Golpe(EnemigoVfx.Estilo.Saeta, scEstaUnidad, objetivo, resultadoTirada);
   //  print("Resultado tirada "+resultadoTirada);
     
   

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

       objetivo.RecibirDanio(danio+1, tipoDanio, false,  scEstaUnidad);


     }
     else if (resultadoTirada == 2)
     {//GOLPE
       print("Golpe");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       objetivo.RecibirDanio(danio+3, tipoDanio, false,  scEstaUnidad);
    

     }
     else if (resultadoTirada == 3)
     {//CRITICO
       print("Critico");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
        danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
      
       objetivo.RecibirDanio(danio+6, tipoDanio, true,  scEstaUnidad);
    
     }
     
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
     }
      else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          if (vueloBallesta) vueloBallesta.ConfirmarContactoVisual();
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
           
          objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }

   
    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
      // Obtener la unidad duea
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null) return null;
   
    // Filtrar las unidades
     print("Sel objPosibles "+objPosibles.Count);
   
     
    var unidades = objPosibles.OfType<Unidad>().ToList();
    print("Sel obj unidades cant: "+unidades.Count);
    // Filtrar los obstculos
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

    // Si no hay unidades, devolver el obstculo
     if (obstaculos.Any())
     {
       var obstaculo = obstaculos.FirstOrDefault();
      
       return obstaculo;
     }

  
     return null;
   }



}

  
 
  


