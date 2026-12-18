using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class IALanzaTribalproy : IAHabilidad
{

    [SerializeField] public int pPrioridad;

    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano


    
  void Awake()
   {
      nombre = "Arrojar Lanza";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = false;
      hAlcance = 3;
      hCooldownMax = 2;
      esHostil = true;
      prioridad = 5;
      costoAP = 3;
      afectaObstaculos = true;
      


      hActualCooldown = 0;

      bonusAtaque = -1;
      XdDanio = 3;
      daniodX = 6; //2d8
      tipoDanio = 2; //Perforante


      

    
   }

    void Start()
    {
      prioridad = 5;
    }

    [SerializeField] private Sprite posePrepararLanzamiento;

    private const int AnticipacionMs = 420;
    private const int RecuperacionMs = 180;

    public override async Task ActivarHabilidad()
    {
        object objetivo = EstablecerObjetivoPrioritario();
        if ((objetivo as Component) == null)
        {
            return;
        }

        scEstaUnidad.CambiarAPActual(-costoAP);
        hActualCooldown = hCooldownMax;
        await PrepararInicioAnimacionConImpactoAsync(null, objetivo, () => LanzarAsync(objetivo));
    }

    private async Task LanzarAsync(object objetivo)
    {
        Component componenteObjetivo = objetivo as Component;
        UnidadPoseController poses = GetComponent<UnidadPoseController>();
        Task impacto = Task.CompletedTask;

        try
        {
            if (posePrepararLanzamiento != null)
            {
                poses?.EnterSkillPoseHold(posePrepararLanzamiento);
            }

            SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Arrojar",AnticipacionMs*.001f);
            await BattleManager.DelayCombateAsync(AnticipacionMs);
            if (!PuedeResolverAccionIA() || componenteObjetivo == null)
            {
                return;
            }

            poses?.EnterSkillPoseHold();
            GameObject prefab = BattleManager.Instance.contenedorPrefabs.LanzaTribal;
            if (prefab != null && prefab.TryGetComponent<ArrowFlight>(out var proyectil))
            {
                ArrowFlight vuelo = AudioNPC.Proyectil(this, proyectil.gameObject).GetComponent<ArrowFlight>();
                if(SecuenciaNPC.De(scEstaUnidad)!=null && scEstaUnidad.uImage!=null){
                    var rt=scEstaUnidad.uImage.rectTransform;
                    var r=rt.rect;
                    float escala=SecuenciaNPC.De(scEstaUnidad).Escala(r);
                    vuelo.salidaLancero=rt.TransformPoint(new Vector3(r.center.x-104f*escala*SecuenciaNPC.CorreccionX(rt),SecuenciaNPC.De(scEstaUnidad).Apoyo(r)+241f*escala,0));
                    VfxKit.Destello(vuelo.salidaLancero.Value,new Color(.8f,.74f,.6f),.03f,.16f,.12f,.18f,.27f);
                }
                vuelo.Configure(transform, componenteObjetivo.transform, 0.35f, 4.5f);
                impacto = vuelo.EsperarImpactoAsync();
            }

            await BattleManager.DelayCombateAsync(RecuperacionMs);
        }
        finally
        {
            if (poses != null)
            {
                bool restaurarPose = poses.gameObject.activeInHierarchy && scEstaUnidad != null && scEstaUnidad.HP_actual > 0f;
                poses.ExitPoseHold(restaurarPose);
            }
        }

        await impacto;

        if (PuedeResolverAccionIA() && componenteObjetivo != null)
        {
            AplicarEfectosHabilidad(objetivo);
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
     EnemigoVfx.Golpe(EnemigoVfx.Estilo.Lanza, scEstaUnidad, objetivo, resultadoTirada);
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
          
          float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX);
           danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
           
          objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }

   
    public override object EstablecerObjetivoPrioritario() //Cuando hay 1 solo objetivo posible para la habilidad, determinar a cual prioritiza segun lógica
   {
    
      // Obtener la unidad dueña
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null) return null;
   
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
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDueña.CasillaPosicion.posY))
        .ToList();

    // Si hay unidades disponibles, devolver la primera
    if (unidadesOrdenadas.Any())
    {
       
        return unidadesOrdenadas.FirstOrDefault();
    }else{print("lista unidades vacia");}

    // Si no hay unidades, devolver el obstáculo
     if (obstaculos.Any())
     {
       var obstaculo = obstaculos.FirstOrDefault();
      
       return obstaculo;
     }

  
     return null;
   }



}

  
 
  

