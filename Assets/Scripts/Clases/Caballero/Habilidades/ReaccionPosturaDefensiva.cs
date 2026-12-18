using System.Collections;
using System.Collections.Generic;
//using UnityEditor.SearchService;
using UnityEngine;
using System.Threading.Tasks;

public class ReaccionPosturaDefensiva : Reaccion
{
   Cortevertical corteVertical;
   void Start()
   {

    TipoTrigger =1;
    usos = 1;
    if(NIVEL == 5){ usos++;}
    permanente = false;
    scEstaUnidad = gameObject.GetComponent<Unidad>();
    corteVertical =  gameObject.GetComponent<Cortevertical>();
    

    if (TRADU.i.nIdioma == 1)
    {
      descripcion = $"Reacción: El caballero atacará a cualquier enemigo que falle un ataque cuerpo a cuerpo contra él.";
    }
    if (TRADU.i.nIdioma == 2)
    {
      descripcion = $"Reaction: The knight will attack any enemy that misses a melee attack against him.";
    }
    if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      descripcion = "反应：骑士会攻击任何对他发起近战攻击但未命中的敌人。";
    }
    if (TRADU.i.nIdioma == 3)
    {
      descripcion = $"Reacao: O cavaleiro atacara qualquer inimigo que errar um ataque corpo a corpo contra ele.";
    }

   }

     public async override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0,  float variableFlexible2 = 0)
     {
      if(melee == true) //solamente reacciona a ataques melee
      {
       uTriggerer.EstablecerAPActualA(0); //Cuando a una IA le reacciona un personaje, se queda sin AP, para que no haga cosas mientras el pj reacciona

        scEstaUnidad.ReproducirAnimacionAtaque();
        var motorCaballero = SecuenciaCaballero.Motor(scEstaUnidad);
        motorCaballero?.AccionCaballero(SecuenciaCaballero.Clip.Respuesta, true);
        PosturaDefensivaVFX.Contraataque(scEstaUnidad);

        float delay = 0.6f;
        var pose = scEstaUnidad.GetComponent<UnidadPoseController>();
        if (pose != null)
        {
            delay = pose.duracionPoseAtacar;
        }

        int ms = Mathf.RoundToInt(Mathf.Max(0.1f, delay * 0.5f) * 1000f);
        await BattleManager.DelayCombateAsync(ms);
        if (motorCaballero != null && motorCaballero.UsaSecuenciaCaballero)
        {
            motorCaballero.ConfirmarImpactoHabilidad();
            CaballeroVfx.Replica(uTriggerer);
        }

        int tirada =  SuerteCombate.TirarD20(scEstaUnidad);
        // Contraataque: sesion de ataque marcada como tal (armas procedurales).
        bool sesionContraataque = scEstaUnidad.modsArma != null && scEstaUnidad.modsArma.IniciarAtaque(true, false, true);
        try
        {
          corteVertical.ReiniciarResistenciaMagica();
          corteVertical.AplicarEfectosConResistenciaMagica(uTriggerer, tirada, null);
        }
        finally
        {
          if (sesionContraataque && scEstaUnidad.modsArma != null) { scEstaUnidad.modsArma.FinalizarAtaque(); }
        }

        string unidadNombre = TRADU.i != null ? TRADU.i.Traducir(scEstaUnidad.uNombre) : scEstaUnidad.uNombre;
        string verboReacciona = TRADU.i != null ? TRADU.i.Traducir("reacciona con ") : "reacciona con ";
        string nombreHab = TRADU.i != null ? TRADU.i.Traducir(nombre) : nombre;
        BattleManager.Instance.EscribirLog(unidadNombre + " " + verboReacciona + nombreHab + ".");
        //--------------------------
        usos--;
        if(usos == 0)
        {
          if (scEstaUnidad is ClaseCaballero caballero)
          {
            caballero.NotificarFinPosturaDefensiva();
          }
          Destroy(this);
        }
      }
    }

    private void OnDestroy()
    {
      ClaseCaballero caballero = gameObject != null ? gameObject.GetComponent<ClaseCaballero>() : null;
      if (caballero != null)
      {
        caballero.NotificarFinPosturaDefensiva();
      }
    }


}



