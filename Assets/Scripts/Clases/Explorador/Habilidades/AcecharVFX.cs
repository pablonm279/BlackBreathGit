using UnityEngine;

/// <summary>
/// VFX procedural de Acechar (Explorador): un velo oscuro de sombra y hojas que cubre al Explorador al ocultarse.
/// Complementa el VFX existente del prefab. Sombra de humo oscuro, charco de sombra en el suelo y hojas
/// que giran en torno al cuerpo mientras ascienden.
/// </summary>
public static class AcecharVFX
{
  public static readonly Color Sombra = new Color(0.04f, 0.08f, 0.07f);
  public static readonly Color SombraVerde = new Color(0.1f, 0.16f, 0.11f);
  public static readonly Color HojaOscura = new Color(0.14f, 0.3f, 0.12f);
  public static readonly Color HojaClara = new Color(0.4f, 0.52f, 0.2f);

  private static Sprite spriteHoja;
  private static Material materialHojas;

  public static void Velo(Unidad unidad)
  {
    if (unidad == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    float esc = unidad.bGrande ? 1.5f : 1f;
    Vector3 pies = PosturaDefensivaVFX.PosicionPies(unidad);
    Vector3 pecho = pies + new Vector3(0f, cas * 0.5f * esc, 0f);

    // Charco de sombra en el suelo.
    GameObject suelo = new GameObject("Acechar_CharcoSombra");
    suelo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    GameObject charco = new GameObject("Charco");
    charco.transform.SetParent(suelo.transform, false);
    SpriteRenderer sr = charco.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.sortingOrder = 4;
    sr.color = new Color(Sombra.r, Sombra.g, Sombra.b, 0f);
    charco.AddComponent<GritoAnilloFx>().Configurar(sr, 0.5f * cas * esc, 1.5f * cas * esc, 0.46f, 1.4f, 0f, 0.55f);
    Object.Destroy(suelo, 2f);

    // Velo vertical: una columna suave de sombra que envuelve el cuerpo.
    GameObject columna = new GameObject("Acechar_Columna");
    columna.transform.position = pecho;
    GameObject cuerpo = new GameObject("Velo");
    cuerpo.transform.SetParent(columna.transform, false);
    SpriteRenderer sv = cuerpo.AddComponent<SpriteRenderer>();
    sv.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sv.sortingLayerID = 0;
    sv.color = new Color(Sombra.r, Sombra.g, Sombra.b, 0f);
    cuerpo.AddComponent<GritoAnilloFx>().Configurar(sv, 0.9f * cas * esc, 1.1f * cas * esc, 1.7f, 1.3f, 0f, 0.38f);
    GulekGulVfx.AlFrente(columna);
    Object.Destroy(columna, 2f);

    GameObject raiz = GulekGulVfx.CrearRaiz("Acechar_Velo", pecho, 3f);
    CrearHumoOscuro(raiz.transform, cas, esc);
    CrearHojas(raiz.transform, cas, esc);
    GulekGulVfx.AlFrente(raiz);
  }

  /// <summary>Volutas de sombra que brotan por todo el cuerpo y se disipan lentas.</summary>
  private static void CrearHumoOscuro(Transform padre, float cas, float esc)
  {
    ParticleSystem ps = GulekGulVfx.CrearSistema(padre, "Sombra", 0.6f, 40);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.03f, cas * 0.12f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.45f * esc, cas * 0.8f * esc);
    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
    main.startColor = new ParticleSystem.MinMaxGradient(new Color(Sombra.r, Sombra.g, Sombra.b, 0.5f), new Color(SombraVerde.r, SombraVerde.g, SombraVerde.b, 0.5f));
    main.gravityModifier = -0.03f;

    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 14f;
    emision.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });

    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Box;
    forma.scale = new Vector3(cas * 0.55f * esc, cas * 1.0f * esc, 0.05f);

    GulekGulVfx.AplicarGradiente(ps, SombraVerde, 0.42f, 0.2f);
    ps.Play();
  }

  /// <summary>Hojas que suben girando en torno al Explorador.</summary>
  private static void CrearHojas(Transform padre, float cas, float esc)
  {
    ParticleSystem ps = GulekGulVfx.CrearSistema(padre, "Hojas", 0.6f, 30);
    ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
    Material material = ObtenerMaterialHojas();
    if (material != null) { renderer.sharedMaterial = material; }

    var main = ps.main;
    main.simulationSpace = ParticleSystemSimulationSpace.Local;
    main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
    main.startSpeed = 0f;
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.07f * esc, cas * 0.13f * esc);
    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
    main.startColor = new ParticleSystem.MinMaxGradient(HojaOscura, HojaClara);
    main.gravityModifier = 0f;

    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 14f;
    emision.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });

    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.35f * esc;
    forma.rotation = new Vector3(90f, 0f, 0f); // circulo horizontal
    forma.position = new Vector3(0f, -cas * 0.45f * esc, 0f); // nace en los pies

    // Ascenso con giro orbital alrededor del cuerpo (todos los ejes en el mismo modo).
    var vel = ps.velocityOverLifetime;
    vel.enabled = true;
    vel.space = ParticleSystemSimulationSpace.Local;
    vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.y = new ParticleSystem.MinMaxCurve(cas * 0.35f * esc, cas * 0.9f * esc);
    vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.orbitalY = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
    vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

    var giro = ps.rotationOverLifetime;
    giro.enabled = true;
    giro.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

    var tam = ps.sizeOverLifetime;
    tam.enabled = true;
    tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.6f)));

    var col = ps.colorOverLifetime;
    col.enabled = true;
    Gradient g = new Gradient();
    g.SetKeys(
      new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.85f, 0.65f), new GradientAlphaKey(0f, 1f) });
    col.color = new ParticleSystem.MinMaxGradient(g);

    ps.Play();
  }

  private static Material ObtenerMaterialHojas()
  {
    if (materialHojas != null) { return materialHojas; }

    Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
    if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
    if (shader == null) { return null; }

    materialHojas = new Material(shader) { name = "Acechar_Hojas" };
    if (materialHojas.HasProperty("_MainTex")) { materialHojas.mainTexture = ObtenerSpriteHoja().texture; }
    if (materialHojas.HasProperty("_Color")) { materialHojas.color = Color.white; }
    return materialHojas;
  }

  /// <summary>Hoja apuntada de dos lados con nervadura central ligeramente mas oscura.</summary>
  private static Sprite ObtenerSpriteHoja()
  {
    if (spriteHoja != null) { return spriteHoja; }

    const int size = 48;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "Acechar_Hoja",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float u = x / (size - 1f) * 2f - 1f;
        float v = y / (size - 1f) * 2f - 1f;
        float ancho = 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.8f);
        float borde = Mathf.Clamp01((ancho - Mathf.Abs(v)) / 0.06f);
        float nervadura = Mathf.Abs(v) < 0.05f ? 0.72f : 1f;
        tex.SetPixel(x, y, new Color(nervadura, nervadura, nervadura, borde));
      }
    }

    tex.Apply(false, false);
    spriteHoja = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteHoja;
  }
}
