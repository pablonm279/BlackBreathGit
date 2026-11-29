using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;

public class GolpeFuegoFatuo : IAHabilidad
{

    [SerializeField] public int pPrioridad;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano - 9: Necro
   
  void Awake()
   {
      nombre = "Encarnar";
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      hAncho = 1;
      esMelee = true;
      hAlcance = 1;
      hCooldownMax = 0;
      esHostil = true;
      origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
      prioridad = 1;
      costoAP = 2;
      afectaObstaculos = true;
      


      hActualCooldown = hCooldownMax;

      bonusAtaque = 0;
      XdDanio = 1;
      daniodX = 10; //1d6+1
      tipoDanio = 4; //Fuego


   
    
   }

    void Start()
    {
      prioridad = pPrioridad;
    }


   public async override Task ActivarHabilidad()
   {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);
      hActualCooldown = hCooldownMax;
      
      //scEstaUnidad.ReproducirAnimacionAtaque();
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
          EnemigoVfx.Golpe(EnemigoVfx.Estilo.Fatuo, scEstaUnidad, objetivo, resultadoTirada);
          
       

          if(resultadoTirada == -1)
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
            float danio = TiradaDeDados.TirarDados(XdDanio,daniodX);
             danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

            danio -= danio/2; //Reduce 50% por roce
            VFXAplicar(objetivo.gameObject);
            objetivo.RecibirDanio(danio, tipoDanio, false,  scEstaUnidad);
           
          }
          else if (resultadoTirada == 2)
          {//GOLPE
         //   print("Golpe");

            float danio = TiradaDeDados.TirarDados(XdDanio,daniodX);
            danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);


              
            AplicarPosesion(objetivo);
            VFXAplicar(objetivo.gameObject);

            objetivo.RecibirDanio(danio+1, tipoDanio, false,  scEstaUnidad);

          }
          else if (resultadoTirada == 3)
          {//CRITICO
          //  print("Crítico");

            float danio = TiradaDeDados.TirarDados(XdDanio,daniodX);
            danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);

          
            AplicarPosesion(objetivo);
          
            VFXAplicar(objetivo.gameObject);
            objetivo.RecibirDanio(danio+2, tipoDanio, true, scEstaUnidad);
          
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

  public GameObject VFXEstadoPrefab;

        void VFXAplicar(GameObject objetivo)
    {
      GameObject VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_GarraEspectro");

    GameObject vfx = Instantiate(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }
  public void AplicarPosesion(Unidad objetivo)
  {
    if (objetivo.TiradaSalvacion(3, 10))
    {

      objetivo.estado_Condenado = Mathf.Min(3, objetivo.estado_Condenado + 2);
    //Mecanica encarnarse rota- abajo. Por ahora, condena
    /*  bool yaposeido = false;
          Buff[] buffs = objetivo.GetComponents<Buff>();
          foreach (Buff buff in buffs)
          {
            if (buff.buffNombre == "Encarnado")
            {
              yaposeido = true;
            }

          }

          if (!yaposeido)
          {
            //!!!!!!!!!!
            /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Encarnado";
            buff.buffDescr = "Poseído por Fuego Fatuo. No puede actuar y recibe daño desde adentro cada turno.";
            buff.boolfDebufftBuff = false;
            buff.DuracionBuffRondas = 2;
            buff.CustomEffectInicioTurnoID = 1; //Efecto posesión
            buff.unidadOrigen = scEstaUnidad;

            //Aplica VFX del estado
            GameObject goVFX = Instantiate(VFXEstadoPrefab, objetivo.transform.position, objetivo.transform.rotation);
            goVFX.transform.parent = objetivo.transform;
            buff.goVFX = goVFX;

            buff.AplicarBuff(objetivo);
            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);


            //esconder grafico
            scEstaUnidad.gameObject.transform.GetChild(3).GetChild(1).gameObject.SetActive(false);
            scEstaUnidad.estado_invulnerable = 2;
            scEstaUnidad.estado_aturdido = 2;

             // BUFF ---- Así se aplica un buff/debuff
            Buff buff2 = new Buff();
          buff.buffNombre = "Encarnado en Enemigo";
          buff.buffDescr = "Actualmente encarnado en un enemigo, invulnerable.";
          buff.boolfDebufftBuff = true;
          buff.DuracionBuffRondas = 2;
          buff.AplicarBuff(objetivo);
          // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
          Buff buffComponent2 = ComponentCopier.CopyComponent(buff, scEstaUnidad.gameObject);



            BattleManager.Instance.EscribirLog(objetivo.uNombre + TRADU.i.Traducir(" fue Encarnado por Fuego Fatuo"));

    

    }*/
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



}

  
 
  


