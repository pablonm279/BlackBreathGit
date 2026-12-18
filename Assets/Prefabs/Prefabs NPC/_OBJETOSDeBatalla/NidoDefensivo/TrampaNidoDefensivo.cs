using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrampaNidoDefensivo : Trampa
{
  // El ballestero usa +8 y la fila más cercana a la cámara empieza en +10.
  private const int OffsetOrdenVisualFrenteUnidad = 9;
  
  public void Inicializar()
  {
     nombre = "Trampa Nido Defensivo";
     intDificultadVer = 0;   
     intUsos = 100;
     intDuracionTurnos = 500;
     esPersistente = true;

     ActivarVFXModeloTrampa();

  }

  public override void AplicarEfectosTrampa(Unidad objetivo)
  {

    if (!objetivo.TieneBuffNombre("Nido Defensivo"))
    {

      /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
      AudioCombateVariado.Sonar("AudioNPC/Madera/Marcha", .54f, .22f);
      Buff buff = new Buff();
      buff.buffNombre = "Nido Defensivo";
      buff.boolfDebufftBuff = true;
      buff.DuracionBuffRondas = 1;
      buff.cantAtaque += 1 ;
      buff.cantDefensa += 1;
      buff.AplicarBuff(objetivo);
      // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
      Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
     
    }

    
  }

  void ActivarVFXModeloTrampa()
  {
    prefabModelo = scBattleManager.contenedorPrefabs.TrampaNidoDefensivo;
    // Mantener los postes sobre la base de la casilla, sin inclinarlos hacia la de al lado.
    GameObject camara = scBattleManager.goCamara;
    Quaternion orientacion = camara != null ? camara.transform.rotation : transform.rotation;
    Vector3 posicion = transform.position + orientacion * (Vector3.up * 0.08f);
    GOvfx = Instantiate(prefabModelo, posicion, orientacion);

    Casilla casilla = gameObject.GetComponent<Casilla>();
    float posY = casilla != null ? casilla.posY : transform.position.y;
    int ordenVisual = RenderOrderHelper.CalcularOrdenPorY(posY) + OffsetOrdenVisualFrenteUnidad;
    RenderOrderHelper.AplicarOrdenBase(GOvfx, ordenVisual, "UI3D");
  }

}



