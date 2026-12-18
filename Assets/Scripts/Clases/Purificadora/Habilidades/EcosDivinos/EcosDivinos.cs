using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;

public class EcosDivinos : Trampa
{
  
  public int NIVEL;
  public void InicializarCreador(Unidad creadora)
  {
    AsignarCreador(creadora);
    Inicializar();
  }
  
  public void Inicializar()
  {
     nombre = "Eco Divino";
     intDificultadVer = 0;   
     esTrampaFavorable = true;
     intUsos = 1;
     intDuracionTurnos = 2;
     esPersistente = true;
     ActivarVFXModeloTrampa();

  }
 
 
  
  public override void  AplicarEfectosTrampa(Unidad objetivo)
  {
    if (unidadCreadora != null && objetivo != null)
    {
      if (objetivo.CasillaPosicion.lado == unidadCreadora.CasillaPosicion.lado) //Aliados
      {

        int rand = UnityEngine.Random.Range(1, 11)+3;
        if (NIVEL > 1) { rand += 2; }
        if (NIVEL > 2) { rand += 2; }
        if (NIVEL == 4) { rand += 5; }

        LiturgiaFx.SalmoAliado(objetivo, 0);
        objetivo.RecibirCuracion(rand, true);
        objetivo.SumarValentia(1);

        if (objetivo == unidadCreadora) { unidadCreadora.GetComponent<ClasePurificadora>().CambiarFervor(1); }
      }
      else //Enemigos
      {
        int rand = UnityEngine.Random.Range(1, 11)+3;
        if (NIVEL > 1) { rand += 2; }
        if (NIVEL > 2) { rand += 2; }
        if (NIVEL == 5) { rand += 5; }

        LiturgiaFx.Juicio(objetivo);
        objetivo.RecibirDanio(rand, 11, false, unidadCreadora, 0, true);

      }

      ReducirUsos();
    }
  }

  void ActivarVFXModeloTrampa()
  {
    GOvfx = LiturgiaFx.Suelo(GetComponent<Casilla>(), true);
  }
}
