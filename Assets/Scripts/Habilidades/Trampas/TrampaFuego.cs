using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrampaFuego : Trampa
{
  
   public void Inicializar()
  {
     nombre = "Llama";
     intDificultadVer = 0;   
     intUsos = 3;
     intDuracionTurnos = 500;
     esPersistente = true;

     ActivarVFXModeloTrampa();

  }
 
  public override void  AplicarEfectosTrampa(Unidad objetivo)
  {
    
         int danio =UnityEngine.Random.Range(2,9)+2;


    if (objetivo.TiradaSalvacion(2, 12))
    {
      Estados.Aplicar_Ardiendo(objetivo, 2);
              objetivo.RecibirDanio(danio, 4, false, null, 0, true);
    }
        
        
     
          ReducirUsos();
  }

  void ActivarVFXModeloTrampa()
  {
    prefabModelo = scBattleManager.contenedorPrefabs.TrampaFuego;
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

    UsarLlamasBosqueArdiente();
  }

  // Reemplaza las partículas "Fuego" del prefab por las llamas animadas del Bosque Ardiente de campaña.
  // El humo y el resto del prefab quedan igual. Si el asset no carga, se conserva el fuego original.
  void UsarLlamasBosqueArdiente()
  {
    Casilla casilla = GetComponent<Casilla>();
    float tamCasilla = 1f;
    Collider col = GetComponent<Collider>();
    Renderer rend = GetComponent<Renderer>();
    if (col != null) tamCasilla = Mathf.Max(col.bounds.size.x, col.bounds.size.z);
    else if (rend != null) tamCasilla = Mathf.Max(rend.bounds.size.x, rend.bounds.size.z);
    if (tamCasilla < 0.05f) tamCasilla = 1f;

    int ordenBase = RenderOrderHelper.CalcularOrdenPorY(casilla != null ? casilla.posY : 0);
    if (LlamaCasillaBosque.Crear(GOvfx.transform, GOvfx.transform.position, tamCasilla, ordenBase) == null) return;

    foreach (ParticleSystem ps in GOvfx.GetComponentsInChildren<ParticleSystem>(true))
    {
      if (ps.gameObject.name != "Fuego") continue;
      ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
      var emision = ps.emission;
      emision.enabled = false;
      ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
      if (psr != null) psr.enabled = false;
    }
  }

}


