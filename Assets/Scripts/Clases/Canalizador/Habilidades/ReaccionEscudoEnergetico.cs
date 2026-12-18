using System.Collections;
using System.Collections.Generic;
//using UnityEditor.SearchService;
using UnityEngine;
using System.Threading.Tasks;
using Unity.VisualScripting;

public class ReaccionEscudoEnergetico : Reaccion
{
   DescargaArcana descargaArcana;
   void Start()
   {

    TipoTrigger =1;
    usos = 2;
    if(NIVEL == 5){ usos++;}
    permanente = false;
    scEstaUnidad = gameObject.GetComponent<Unidad>();
    descargaArcana =  gameObject.GetComponent<DescargaArcana>();
    

    descripcion = $"Reacción: El canalizador se defiende y contraataca con Descargas Arcanas si es atacado con proyectiles sin Éxito.";
    if (TRADU.i.nIdioma == 2) // agrega la traducción a inglés
    {
      descripcion = $"Reaction: The channeler defends and counterattacks with Arcane Bursts if attacked unsuccessfully with projectiles.";
    }
    else if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      descripcion = "反应：若引导者被投射物攻击未命中，便会进行防御并以奥术冲击进行反击。";
    }
    else if (TRADU.i.nIdioma == 3)
    {
      descripcion = $"Reacao: O canalizador se defende e contra-ataca com Descargas Arcanas se for atacado sem sucesso por projeteis.";
    }

   }

     public async override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0,  float variableFlexible2 = 0)
     {
     if(melee == false) //no reacciona a ataques melee
     {
       uTriggerer.EstablecerAPActualA(0); //Cuando a una IA le reacciona un personaje, se queda sin AP, para que no haga cosas mientras el pj reacciona

        scEstaUnidad.ReproducirAnimacionHabilidadNoHostil();

        if (descargaArcana == null)
        {
          Debug.LogWarning("ReacciónEscudoEnergetico no encontró DescargaArcana en la unidad.");
          return;
        }

        List<object> objetivos = uTriggerer != null ? new List<object> { uTriggerer } : null;
        if (objetivos != null)
        {
          var imagen = scEstaUnidad.GetComponent<UnidadPoseController>()?.targetImage;
          var motor = imagen != null ? imagen.GetComponent<UnidadAnimacionIlustrada>() : null;
          motor?.canalizador?.ReplicarEscudo();
          await descargaArcana.PrepararImpactoManualAsync(objetivos, scEstaUnidad?.CasillaPosicion);
          motor?.ConfirmarImpactoHabilidad();
        }

        int tirada =  SuerteCombate.TirarD20(scEstaUnidad);
        if(NIVEL > 2){ tirada++;}

        descargaArcana.ReiniciarResistenciaMagica();
        descargaArcana.AplicarEfectosConResistenciaMagica(uTriggerer, tirada, null);

        if (objetivos != null)
        {
          await descargaArcana.FinalizarImpactoManualAsync(objetivos, scEstaUnidad?.CasillaPosicion);
        }

        string unidadNombre = TRADU.i != null ? TRADU.i.Traducir(scEstaUnidad.uNombre) : scEstaUnidad.uNombre;
        string verboReacciona = TRADU.i != null ? TRADU.i.Traducir("reacciona con ") : "reacciona con ";
        string nombreHab = TRADU.i != null ? TRADU.i.Traducir(nombre) : nombre;
        BattleManager.Instance.EscribirLog(unidadNombre + " " + verboReacciona + nombreHab + ".");

       //---Genera Residuo energetico
      List<Casilla> casillasAlrededor = scEstaUnidad.CasillaPosicion.ObtenerCasillasAlrededor(2);
      List<Casilla> casillasDesocupadas = casillasAlrededor.FindAll(c => c.Presente == null);
      if (casillasDesocupadas.Count > 0)
      {
        Casilla casillaAlAzar = casillasDesocupadas[UnityEngine.Random.Range(0, casillasDesocupadas.Count)];
        // Aquí puedes usar casillaAlAzar según lo que necesites hacer
         casillaAlAzar.AddComponent<ResiduoEnergetico>();
         casillaAlAzar.GetComponent<ResiduoEnergetico>().InicializarCreador(scEstaUnidad, NIVEL);
      }
        //--------------------------
      usos--;
        if(usos == 0)
        {
          Destroy(this);
        }
      }
    }


}




