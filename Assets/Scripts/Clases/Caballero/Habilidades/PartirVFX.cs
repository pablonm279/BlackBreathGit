using UnityEngine;

/// <summary>
/// VFX extra de Partir (Caballero): se suma al corte de arriba hacia abajo del prefab VFX_Partir.
/// Si conecta: impacto destructivo (fogonazo, fragmentos, brasas, polvo, onda, grietas y sacudida de camara).
/// Si falla: solo unas brasas tenues y un poco de polvo, sin impacto.
/// </summary>
public static class PartirVFX
{
  public static readonly Color Rojo = new Color(1f, 0.2f, 0.16f);
  public static readonly Color Carmesi = new Color(0.5f, 0.05f, 0.08f);
  public static readonly Color Brasa = new Color(1f, 0.5f, 0.2f);
  public static readonly Color Brillo = new Color(1f, 0.86f, 0.72f);

  // El corte del prefab cae en el primer tramo de su animacion: el impacto extra sale un instante despues.
  private const float RetrasoImpacto = 0.085f;

  // Ajustes del corte del prefab: sube un poco, arranca antes y es ~10% mas rapido.
  private const float SubidaCorteEnCasillas = 0.12f;
  private const float TramoInicialOmitido = 0.1f;
  private const float FactorDuracionCorte = 0.81f; // 0,9 (10% mas rapido) x 0,9 (se omite el 10% inicial de la curva)

  /// <summary>Reubica y acelera el corte del prefab VFX_Partir recien instanciado.</summary>
  public static void AjustarCorte(GameObject vfx)
  {
    if (vfx == null) { return; }

    vfx.transform.position += Vector3.up * GulekGulVfx.TamanoCasilla() * SubidaCorteEnCasillas;

    foreach (HabilidadIconVFX anim in vfx.GetComponentsInChildren<HabilidadIconVFX>(true))
    {
      anim.duration *= FactorDuracionCorte;

      // Reescala la curva para saltar el arranque lento: arranca en TramoInicialOmitido y termina en 1.
      if (anim.curve != null && anim.curve.length > 0)
      {
        float inicio = anim.curve.Evaluate(TramoInicialOmitido);
        float rango = Mathf.Max(0.0001f, 1f - inicio);
        AnimationCurve nueva = new AnimationCurve();
        const int muestras = 16;
        for (int i = 0; i <= muestras; i++)
        {
          float n = i / (float)muestras;
          float u = Mathf.Lerp(TramoInicialOmitido, 1f, n);
          nueva.AddKey(new Keyframe(n, Mathf.Clamp01((anim.curve.Evaluate(u) - inicio) / rango)));
        }
        for (int i = 0; i < nueva.length; i++) { nueva.SmoothTangents(i, 0f); }
        anim.curve = nueva;
      }
    }
  }

  /// <summary>Impacto destructivo. intensidad: 0,6 roce, 1 golpe, 1,3 critico.</summary>
  public static void Golpe(Unidad objetivo, float intensidad = 1f)
  {
    if (objetivo == null) { return; }

    float esc = objetivo.bGrande ? 1.5f : 1f;
    GulekGulRetardador.Ejecutar(RetrasoImpacto, () =>
    {
      if (objetivo == null) { return; }
      float cas = GulekGulVfx.TamanoCasilla();
      Vector3 pies = PosturaDefensivaVFX.PosicionPies(objetivo);
      Impacto(pies + new Vector3(0f, cas * 0.42f * esc, 0f), pies, esc, intensidad);
      if (intensidad >= 1f)
        VfxKit.AnilloSuelo(pies, Brasa, .26f*esc, 1.15f*esc, .3f, .22f, .055f);
    });
  }

  /// <summary>Restos de un tajo que no conecto.</summary>
  public static void Fallo(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    float esc = objetivo.bGrande ? 1.5f : 1f;
    GulekGulRetardador.Ejecutar(RetrasoImpacto, () =>
    {
      if (objetivo == null) { return; }
      float cas = GulekGulVfx.TamanoCasilla();
      Vector3 pies = PosturaDefensivaVFX.PosicionPies(objetivo);
      RestosFallo(pies + new Vector3(0f, cas * 0.5f * esc, 0f), pies, esc);
    });
  }

  /// <summary>Estallido destructivo en el punto de impacto.</summary>
  internal static void Impacto(Vector3 pecho, Vector3 pies, float esc, float k)
  {
    float cas = GulekGulVfx.TamanoCasilla();

    // Destello caliente.
    GameObject destello = new GameObject("Partir_Destello");
    destello.transform.position = pecho;
    GameObject d = new GameObject("Fogonazo");
    d.transform.SetParent(destello.transform, false);
    SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Brasa.r, Brasa.g, Brasa.b, 0f);
    d.AddComponent<GritoAnilloFx>().Configurar(sr, 0.35f * cas * esc, 1.5f * cas * esc * k, 1f, 0.24f, 0f, 0.6f);
    GulekGulVfx.AlFrente(destello);
    Object.Destroy(destello, 1f);

    // Fragmentos pesados y brasas.
    GameObject raiz = GulekGulVfx.CrearRaiz("Partir_Fragmentos", pecho, 2f);

    ParticleSystem fragmentos = GulekGulVfx.CrearSistema(raiz.transform, "Fragmentos", 0.3f, 30);
    var mf = fragmentos.main;
    mf.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
    mf.startSpeed = new ParticleSystem.MinMaxCurve(cas * 1.0f, cas * 2.8f);
    mf.startSize = new ParticleSystem.MinMaxCurve(cas * 0.045f * esc, cas * 0.11f * esc);
    mf.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
    mf.startColor = new ParticleSystem.MinMaxGradient(Carmesi, Rojo);
    mf.gravityModifier = 2.2f;
    var sf = fragmentos.shape;
    sf.shapeType = ParticleSystemShapeType.Sphere;
    sf.radius = cas * 0.12f * esc;
    GulekGulVfx.AplicarGradiente(fragmentos, Rojo, 1f, 0.05f);
    fragmentos.Play();
    fragmentos.Emit(Mathf.RoundToInt(14 * k));

    ParticleSystem brasas = GulekGulVfx.CrearSistema(raiz.transform, "Brasas", 0.3f, 40);
    var mb = brasas.main;
    mb.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
    mb.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.6f, cas * 2.0f);
    mb.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * esc, cas * 0.055f * esc);
    mb.startColor = new ParticleSystem.MinMaxGradient(Brillo, Brasa);
    mb.gravityModifier = 0.35f;
    var sb = brasas.shape;
    sb.shapeType = ParticleSystemShapeType.Sphere;
    sb.radius = cas * 0.1f * esc;
    GulekGulVfx.AplicarGradiente(brasas, Brasa, 1f, 0.05f);
    brasas.Play();
    brasas.Emit(Mathf.RoundToInt(18 * k));
    GulekGulVfx.AlFrente(raiz);

    // Onda, polvo y grietas en el suelo.
    GulekGulVfx.OndaDeChoque(pies, 0.55f * k * esc, new Color(Rojo.r, Rojo.g, Rojo.b, 0.7f), 0.4f, 2);
    GulekGulVfx.PolvoYEscombros(pies, 0.8f * k, 0.6f);
    if (k >= 1f) { GulekGulVfx.GrietasEnCasilla(pies, 0.8f * esc, 0f, 1.6f); }

    GulekGulVfx.SacudirCamara(0.3f * k, 0.14f);
  }

  /// <summary>Brasas tenues y un poco de polvo: lo que queda de un tajo que no conecto.</summary>
  internal static void RestosFallo(Vector3 punto, Vector3 pies, float esc)
  {
    float cas = GulekGulVfx.TamanoCasilla();
    GameObject raiz = GulekGulVfx.CrearRaiz("Partir_RestosFallo", punto, 1.6f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Brasas", 0.3f, 12);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.2f, cas * 0.7f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * esc, cas * 0.045f * esc);
    main.startColor = new ParticleSystem.MinMaxGradient(Brasa, Carmesi);
    main.gravityModifier = 0.8f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.1f * esc;
    GulekGulVfx.AplicarGradiente(ps, Brasa, 0.6f, 0.1f);
    ps.Play();
    ps.Emit(5);
    GulekGulVfx.AlFrente(raiz);

    GulekGulVfx.PolvoYEscombros(pies, 0.35f, 0.4f);
    GulekGulVfx.SacudirCamara(0.08f, 0.08f);
  }
}
