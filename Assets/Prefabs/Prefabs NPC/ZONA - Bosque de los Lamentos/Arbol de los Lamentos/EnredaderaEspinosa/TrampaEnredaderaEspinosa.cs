using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrampaEnredaderaEspinosa : Trampa
{
  
  public GameObject VFXEstadoPrefab;
  
  public void Inicializar(GameObject vfxEstadoPrefab = null)
  {
     nombre = "Enredadera Espinoza";
     intDificultadVer = 0;   
     intUsos = 10;
     intDuracionTurnos = 5;
     esPersistente = true;
     VFXEstadoPrefab = vfxEstadoPrefab;

     ActivarVFXModeloTrampa();
     LamentosRitual2D.Brotar(transform.position + Vector3.up * .028f);

  }
 
  public override void  AplicarEfectosTrampa(Unidad objetivo)
  {
    
         int danio =UnityEngine.Random.Range(1,5)+2;
         AudioCombateVariado.Sonar("AudioNPC/Acciones/Enredar", .54f, .22f);
         objetivo.RecibirDanio(danio,2,false, null);
         LamentosRitual2D.Brotar(VfxKit.Pies(objetivo) + Vector3.up * .025f, objetivo.gameObject);

         if(objetivo.TiradaSalvacion(2, 14) && objetivo.estado_inmovil > -1 && objetivo.estado_inmovil < 1)
          {
            /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Enredado";
            buff.buffDescr = "Inmóvil, Melee solo adyacente.";
            buff.boolfDebufftBuff = false;
            buff.DuracionBuffRondas = 1;
            buff.cantAPMax -= 1;
            buff.cantDefensa -= 2;
            buff.AplicarBuff(objetivo);

            //Aplica VFX del estado
            if (VFXEstadoPrefab != null)
            {
              GameObject goVFX = Instantiate(VFXEstadoPrefab, objetivo.transform);
              goVFX.transform.localPosition = Vector3.zero;
              goVFX.transform.localRotation = Quaternion.identity;
              buff.goVFX = goVFX;

              Canvas canvasObjeto = goVFX.GetComponentInChildren<Canvas>();
              RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, objetivo.transform, 5);
            }

            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);

            Estados.Aplicar_Inmovil(objetivo, buff.DuracionBuffRondas);
          

          }
        
          ReducirUsos();
  }

  void ActivarVFXModeloTrampa()
  {
    prefabModelo = scBattleManager.contenedorPrefabs.TrampaEnredadoraEspinosa;
    GOvfx = Instantiate(prefabModelo, transform.position, transform.rotation) as GameObject;
    // Ajusta la posición en el eje Y
    Vector3 newPosition = GOvfx.transform.position;
    newPosition.y += 0.035f;
    GOvfx.transform.position = newPosition;

     Canvas canvas = GOvfx.GetComponentInChildren<Canvas>();
    if (canvas != null)
    {
      canvas.overrideSorting = true;
      float posY = gameObject.GetComponent<Casilla>().posY;
      canvas.sortingOrder = 60 - Mathf.RoundToInt(10 * posY) + 2;
    }
  }

}



