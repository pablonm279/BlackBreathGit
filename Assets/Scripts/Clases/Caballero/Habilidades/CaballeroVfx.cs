using UnityEngine;

/// <summary>VFX procedurales sutiles de habilidades del Caballero sin capa propia. Paleta: verde claro y blanco calido.</summary>
public static class CaballeroVfx
{
  private static readonly Color Verde = new Color(0.62f, 1f, 0.72f);
  private static readonly Color Blanco = new Color(0.97f, 1f, 0.95f);
  private static readonly Color Oro = new Color(1f, 0.9f, 0.6f);

  /// <summary>Curacion: luz verde suave que sube desde los pies, con motas y un aro tenue en el pecho.</summary>
  public static void PrimerosAuxilios(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    VfxKit.AnilloSuelo(pies, Verde, 0.3f, 1.0f, 0.7f, 0.22f);
    VfxKit.Columna(pies, Verde, 0.55f, 1.15f, 0.8f, 0.16f);
    VfxKit.AnilloVertical(pecho, Blanco, 0.2f, 0.6f, 0.5f, 0.16f, 0.15f);
    VfxKit.Rafaga(pies, Blanco, Verde, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.28f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.8f, vidaMax = 1.3f, alphaPico = 0.7f, ascenso = 0.5f
    });
    VfxKit.Destello(pecho, Oro, 0.25f, 0.8f, 0.6f, 0.14f, 0.1f);
  }
}
