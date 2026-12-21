using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class AtaqueVaina : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano
    [SerializeField] private AudioClip sonidoAtaqueVaina;


    
  void Awake()
   {
      nombre = "Ataque Vaina";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 3;
      esMelee = false;
      // Mantener en el mismo plano el rostro del jefe y el objetivo al otro lado del tablero.
      omitirFocoCamara = true;
      hAlcance = 5;
      hCooldownMax = 0;
      esHostil = true;
      prioridad = pPrioridad;
      costoAP = 2;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = 6;
      XdDanio = 2;
      daniodX = 11; //2d8
      tipoDanio = 1; //Cortante


      

    
   }


    void Start()
    {
      prioridad = pPrioridad;
      LamentosAspecto2D.Instalar(scEstaUnidad);
    }

  object Objetivo;
  LamentosAspecto2D aspectoVaina;
   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
     
      scEstaUnidad.ReproducirAnimacionAtaque();

      Objetivo = EstablecerObjetivoPrioritario();
      aspectoVaina = scEstaUnidad.GetComponent<LamentosAspecto2D>();
      if (aspectoVaina && aspectoVaina.Casteo(TipoVFXArbolLamentos.Vaina))
      {
        var objetivoVfx = Objetivo is Component componente ? componente.gameObject : Objetivo as GameObject;
        aspectoVaina.Latigazo(objetivoVfx);
      }
      else
      {
        aspectoVaina = null;
        SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Vaina", 1.3f);
        ArbolLamentosVFX.CrearCasteo(scEstaUnidad, TipoVFXArbolLamentos.Vaina);
        ArbolLamentosVFX.CrearLatigazo(scEstaUnidad, Objetivo);
      }
                PrepararInicioAnimacion(null,Objetivo);//Despues de establecer objetivo

          
    
      await BattleManager.DelayCombateAsync(1300);
      //Esto es cuando el objetivo es uno solo,
      AplicarEfectosHabilidad(Objetivo);
      if (aspectoVaina) aspectoVaina.ResolvioVaina();
     
   }
       void VFXAplicar(GameObject objetivo)
    {
      if (aspectoVaina)
      {
        LamentosRitual2D.HeridaVaina(objetivo);
        return;
      }
      GameObject VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_GolpeRaiz");

    GameObject vfx = AudioClases.Visual(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;

    Color colorVaina = new Color(0.18f, 0.055f, 0.012f, 1f);
    foreach (UnityEngine.UI.Graphic grafico in vfx.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
    {
      grafico.color = colorVaina;
    }

    HabilidadIconVFX animacionVfx = vfx.GetComponentInChildren<HabilidadIconVFX>(true);
    if (animacionVfx != null)
    {
      Gradient gradienteVaina = new Gradient();
      gradienteVaina.SetKeys(
        new[] { new GradientColorKey(colorVaina, 0f), new GradientColorKey(colorVaina, 1f) },
        new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
      animacionVfx.extraPulseGlow = false;
      animacionVfx.colorOverTime = true;
      animacionVfx.colorGradient = gradienteVaina;
      animacionVfx.extraAlphaCurve = false;
      animacionVfx.sizeOverTime = true;
      animacionVfx.sizeXCurve = AnimationCurve.Constant(0f, 1f, 1f);
      animacionVfx.sizeXMultiplier = 0.28f;
      animacionVfx.sizeYMultiplier = 0f;
      animacionVfx.playSfx = false;
    }
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);
   RenderOrderHelper.ForzarProyectilAlFrente(vfx);
   ArbolLamentosVFX.CrearImpacto(objetivo, TipoVFXArbolLamentos.Vaina);

    }
      public override void EjecutarEfectosHabilidad(object obj)
    {
   
     if(obj is Unidad)
     {

     
        Unidad objetivo = (Unidad)obj;
     
        float defensaObjetivo = objetivo.ObtenerdefensaActual();

        int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarAgilidad, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo) ;
     
   

     if (aspectoVaina) aspectoVaina.ResultadoVaina(resultadoTirada);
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

        VFXAplicar(objetivo.gameObject);
     }
     else if (resultadoTirada == 2)
     {//GOLPE
       print("Golpe");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

       objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);
      
       AplicaAtraerVaina(objetivo);

        VFXAplicar(objetivo.gameObject);
     }
     else if (resultadoTirada == 3)
     {//CRITICO
       print("Critico");

       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
      
       objetivo.RecibirDanio(danio, tipoDanio, true,  scEstaUnidad);
       AplicaAtraerVaina(objetivo);
        VFXAplicar(objetivo.gameObject);
     }
     
      objetivo.AplicarDebuffPorAtaquesreiterados(1);
      
     }
      else if(obj is Obstaculo)
     {
          Obstaculo objetivo = (Obstaculo)obj;
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
           
           objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
           VFXAplicar(objetivo.gameObject);
     }
     
    }

   
    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
      // Obtener la unidad duea
    Unidad unidadDuea = gameObject.GetComponent<Unidad>();
    if (unidadDuea == null) return null;
   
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
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDuea.CasillaPosicion.posY))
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

   void AplicaAtraerVaina(Unidad unidad)
   {
    if (unidad == null || unidad.HP_actual <= 0f || !unidad.gameObject.activeInHierarchy)
    {
      return;
    }

    if(unidad.TiradaSalvacion(1, 14))
    {
      unidad.ForzarMoverAPrimeraFila();
    }

   }

}

  
 
  

