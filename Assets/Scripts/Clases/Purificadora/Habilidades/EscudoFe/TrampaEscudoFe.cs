using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrampaEscudoFe : Trampa
{
  
  public int NIVEL;
  public int Fervor;
  public void Inicializar(int Nivel, int fervor)
  {
    nombre = "Escudo de Fe";
    NIVEL = Nivel;
    intDificultadVer = 0;
    intUsos = 30;
    intDuracionTurnos = 3;
    if (Nivel == 4) { intDuracionTurnos += 1; }
    esPersistente = true;
    Fervor = fervor;

    ActivarVFXModeloTrampa();

  }

  public override void AplicarEfectosTrampa(Unidad objetivo)
  {
     
    bool yaTieneBuff = false;
    foreach (Buff buff in objetivo.GetComponents<Buff>())
    {
      if (buff.buffNombre == "Escudado por Fe")
      {
        yaTieneBuff = true;
        break;
      }
    }

    if (!yaTieneBuff)
    {
      LiturgiaFx.Proteger(objetivo);

      /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
      Buff buff = new Buff();
      buff.buffNombre = "Escudado por Fe";
      buff.boolfDebufftBuff = true;
      buff.DuracionBuffRondas = 1;
      buff.cantTsReflejos += 1 * Fervor;
      buff.cantTsMental += 1 * Fervor;
      buff.cantTsFortaleza += 1 * Fervor;
      if (NIVEL > 2) { buff.cantDefensa += 1; }
      buff.cantBarrera += 3 * Fervor;

      buff.AplicarBuff(objetivo);
      // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
      Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
      int randomNum = UnityEngine.Random.Range(2, 13);
      
      if (NIVEL == 5)
      {
        objetivo.RecibirCuracion(randomNum, true);
      }
      



    }

   ReducirUsos();
  }

  void ActivarVFXModeloTrampa()
  {
    GOvfx = LiturgiaFx.Suelo(GetComponent<Casilla>(), false);
  }
}
