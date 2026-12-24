using System.Collections;
using UnityEngine;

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
     esPersistente = false;
     ActivarVFXModeloTrampa();

  }

  // Solo reacciona a una entrada. Un aliado sano puede quedarse encima sin gastarlo.
  protected override bool AplicarAlCrear => false;

  internal bool PuedeBuscar(Unidad objetivo)
  {
    if (intUsos <= 0 || !unidadCreadora || !unidadCreadora.CasillaPosicion ||
        !objetivo || !objetivo.CasillaPosicion || objetivo.HP_actual <= 0f ||
        !objetivo.gameObject.activeInHierarchy) return false;

    return objetivo.CasillaPosicion.lado != unidadCreadora.CasillaPosicion.lado ||
           objetivo.HP_actual < objetivo.mod_maxHP;
  }

  public override void AplicarEfectosTrampa(Unidad objetivo)
  {
    if (!PuedeBuscar(objetivo)) return;

    bool cura = objetivo.CasillaPosicion.lado == unidadCreadora.CasillaPosicion.lado;
    int cantidad = Random.Range(1, 11) + 3;
    if (NIVEL > 1) cantidad += 2;
    if (NIVEL > 2) cantidad += 2;
    if (NIVEL == (cura ? 4 : 5)) cantidad += 5;

    // Reservar el único uso antes de procesar el resto de una huella de 2x2.
    Casilla origen = GetComponent<Casilla>();
    const float vuelo = .38f;
    if (GOvfx && GOvfx.TryGetComponent(out LiturgiaFx fx))
    {
      fx.DespegarEco(objetivo, cura, vuelo);
      GOvfx = null; // La gema se apaga sola al llegar.
    }
    origen.StartCoroutine(ResolverEco(unidadCreadora, objetivo, cura, cantidad, vuelo));
    ReducirUsos();
  }

  static IEnumerator ResolverEco(Unidad creadora, Unidad objetivo, bool cura, int cantidad, float vuelo)
  {
    yield return new WaitForSeconds(vuelo);
    if (!objetivo || !objetivo.CasillaPosicion || !objetivo.gameObject.activeInHierarchy ||
        objetivo.HP_actual <= 0f || !creadora) yield break;

    LiturgiaFx.ImpactoEco(objetivo, cura);
    if (cura)
    {
      objetivo.RecibirCuracion(cantidad, true);
      objetivo.SumarValentia(1);
      if (objetivo == creadora && creadora is ClasePurificadora purificadora)
        purificadora.CambiarFervor(1);
    }
    else
    {
      objetivo.RecibirDanio(cantidad, 11, false, creadora, 0, true);
    }
  }

  void ActivarVFXModeloTrampa()
  {
    GOvfx = LiturgiaFx.Suelo(GetComponent<Casilla>(), true);
  }
}
