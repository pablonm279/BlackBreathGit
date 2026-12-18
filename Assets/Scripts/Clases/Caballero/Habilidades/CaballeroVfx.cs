using UnityEngine;

/// <summary>VFX procedurales sutiles de habilidades del Caballero sin capa propia. Paleta: verde claro y blanco calido.</summary>
public static class CaballeroVfx
{
  private static readonly Color Verde = new Color(0.62f, 1f, 0.72f);
  private static readonly Color Blanco = new Color(0.97f, 1f, 0.95f);
  private static readonly Color Oro = new Color(1f, 0.9f, 0.6f);

  public static void Hombro(Unidad unidad)
  {
    if (unidad == null) return;
    Vector3 p = VfxKit.Pecho(unidad, .58f);
    float c = GulekGulVfx.TamanoCasilla();
    for (int lado = -1; lado <= 1; lado += 2)
    {
      Vector3 exterior = p + Vector3.right * (c * .27f * lado);
      VfxKit.Linea(exterior + Vector3.up * (.16f*c), p - Vector3.up * (.09f*c), Oro, .085f, .34f, .64f);
      VfxKit.Linea(exterior + Vector3.up * (.04f*c), p - Vector3.up * (.21f*c), Blanco, .045f, .29f, .46f, .09f);
    }
    VfxKit.Destello(p, Oro, .08f, .48f, .31f, .35f, .13f);
  }

  public static void Replica(Unidad objetivo)
  {
    if (objetivo == null) return;
    Vector3 p = VfxKit.Pecho(objetivo, .55f);
    Vector3 eje = new Vector3(.23f,.32f,0) * GulekGulVfx.TamanoCasilla();
    VfxKit.Linea(p-eje,p+eje,PosturaDefensivaVFX.Cian,.11f,.19f,.82f);
    VfxKit.AnilloVertical(p,Blanco,.06f,.48f,.24f,.38f,.035f);
  }

  /// <summary>Curacion: luz verde suave que sube desde los pies, con motas y un aro tenue en el pecho.</summary>
  public static void PrimerosAuxilios(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    VfxKit.AnilloSuelo(pies, Verde, 0.3f, 1.0f, 0.7f, 0.22f);
    VfxKit.Columna(pies, Verde, 0.4f, 1.05f, 0.72f, 0.12f);
    float c = GulekGulVfx.TamanoCasilla();
    VfxKit.Linea(pecho - Vector3.right*.13f*c, pecho + Vector3.right*.13f*c, Blanco,.1f,.38f,.75f,.13f);
    VfxKit.Linea(pecho - Vector3.up*.13f*c, pecho + Vector3.up*.13f*c, Verde,.12f,.42f,.88f,.17f);
    VfxKit.AnilloVertical(pecho, Blanco, 0.2f, 0.6f, 0.5f, 0.16f, 0.15f);
    VfxKit.Rafaga(pies, Blanco, Verde, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.28f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.8f, vidaMax = 1.3f, alphaPico = 0.7f, ascenso = 0.5f
    });
    VfxKit.Destello(pecho, Oro, 0.25f, 0.8f, 0.6f, 0.14f, 0.1f);
  }
}
