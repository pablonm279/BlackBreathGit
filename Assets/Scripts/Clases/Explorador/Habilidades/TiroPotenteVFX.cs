using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de Tiro Potente (Explorador): carga en el arco, flecha con brillo ambar,
/// perforacion de cada unidad de la fila y polvo al salir del campo.
/// </summary>
public static class TiroPotenteVFX
{
  public static readonly Color Ambar = new Color(1f, 0.78f, 0.45f);
  public static readonly Color Brillo = new Color(1f, 0.94f, 0.82f);
  public static readonly Color Madera = new Color(0.52f, 0.36f, 0.2f);
  public static readonly Color Viento = new Color(0.72f, 0.88f, 0.64f);

  /// <summary>Chispas que se comprimen hacia el arco antes de soltar.</summary>
  public static void Carga(Vector3 origen)
  {
    float cas = GulekGulVfx.TamanoCasilla();

    GameObject raiz = GulekGulVfx.CrearRaiz("TiroPotente_Carga", origen, 1.2f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Chispas", 0.2f, 14);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.25f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(-cas * 0.9f, -cas * 0.4f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.04f);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Ambar);
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 40f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.3f;
    GulekGulVfx.AplicarGradiente(ps, Ambar, 0.6f, 0.2f);
    ps.Play();
    GulekGulVfx.AlFrente(raiz);

    // Destello breve en la punta de la flecha al soltarse.
    GameObject destello = new GameObject("TiroPotente_Destello");
    destello.transform.position = origen;
    SpriteRenderer sr = new GameObject("Brillo").AddComponent<SpriteRenderer>();
    sr.transform.SetParent(destello.transform, false);
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Brillo.r, Brillo.g, Brillo.b, 0f);
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, 0.12f * cas, 0.5f * cas, 1f, 0.22f, 0.05f, 0.35f);
    GulekGulVfx.AlFrente(destello);
    Object.Destroy(destello, 1f);
  }

  /// <summary>Brillo ambar en la punta y motas finas que acompanan a la flecha.</summary>
  public static void AdornarFlecha(GameObject flecha)
  {
    if (flecha == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    Transform visual = flecha.transform.childCount > 0 ? flecha.transform.GetChild(0) : flecha.transform;
    float escalaRaiz = Mathf.Max(0.01f, flecha.transform.lossyScale.x);

    GameObject brillo = new GameObject("TiroPotente_Brillo");
    brillo.transform.SetParent(flecha.transform, false);
    brillo.transform.position = visual.position;
    brillo.transform.rotation = Quaternion.identity;
    SpriteRenderer sr = brillo.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Ambar.r, Ambar.g, Ambar.b, 0.32f);
    // Elipse alargada en el sentido del vuelo.
    brillo.transform.localScale = new Vector3(cas * 0.55f / escalaRaiz, cas * 0.14f / escalaRaiz, 1f);

    GameObject motasGo = new GameObject("TiroPotente_Motas");
    motasGo.transform.SetParent(flecha.transform, false);
    motasGo.transform.position = visual.position;
    ParticleSystem ps = GulekGulVfx.CrearSistema(motasGo.transform, "Motas", 2f, 40);
    var main = ps.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.05f, cas * 0.2f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.015f, cas * 0.035f);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Viento);
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 45f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.04f;
    GulekGulVfx.AplicarGradiente(ps, Ambar, 0.55f, 0.15f);
    ps.Play();

    CrearViento(flecha, visual, cas, escalaRaiz);

    GulekGulVfx.AlFrente(flecha);
  }

  /// <summary>Estelas de viento verde palido que se arrastran hacia atras, y una rafaga suave detras de la punta.</summary>
  private static void CrearViento(GameObject flecha, Transform visual, float cas, float escalaRaiz)
  {
    // Rafaga: elipse larga y tenue detras de la flecha.
    GameObject rafaga = new GameObject("TiroPotente_Rafaga");
    rafaga.transform.SetParent(flecha.transform, false);
    rafaga.transform.position = visual.position - new Vector3(0f, 0f, 0f);
    rafaga.transform.rotation = Quaternion.identity;
    SpriteRenderer sr = rafaga.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Viento.r, Viento.g, Viento.b, 0.2f);
    rafaga.transform.localScale = new Vector3(cas * 1.3f / escalaRaiz, cas * 0.22f / escalaRaiz, 1f);
    rafaga.transform.localPosition += new Vector3(-cas * 0.45f / escalaRaiz, 0f, 0f);

    // Lineas de viento: particulas estiradas que corren hacia atras a lo largo del vuelo.
    GameObject vientoGo = new GameObject("TiroPotente_Viento");
    vientoGo.transform.SetParent(flecha.transform, false);
    vientoGo.transform.position = visual.position;
    ParticleSystem ps = GulekGulVfx.CrearSistema(vientoGo.transform, "Lineas", 2f, 80);
    var render = ps.GetComponent<ParticleSystemRenderer>();
    render.renderMode = ParticleSystemRenderMode.Stretch;
    render.lengthScale = 6f;
    render.velocityScale = 0.04f;

    var main = ps.main;
    main.loop = true;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
    main.startSpeed = 0f;
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.012f, cas * 0.026f);
    main.startColor = new ParticleSystem.MinMaxGradient(Viento, Brillo);
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 70f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.16f;
    forma.rotation = new Vector3(0f, 90f, 0f); // anillo alrededor del eje de la flecha

    // Corren hacia atras (eje local -X de la flecha) para que el viento "pase" a su lado.
    var vel = ps.velocityOverLifetime;
    vel.enabled = true;
    vel.space = ParticleSystemSimulationSpace.Local;
    vel.x = new ParticleSystem.MinMaxCurve(-cas * 5f, -cas * 3f);
    vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

    GulekGulVfx.AplicarGradiente(ps, Viento, 0.6f, 0.15f);
    ps.Play();
  }

  /// <summary>Puntura al cruzar una unidad: destello, anillo corto y unas astillas.</summary>
  public static void Perforar(Vector3 pecho, int indice)
  {
    float cas = GulekGulVfx.TamanoCasilla();

    GameObject raiz = GulekGulVfx.CrearRaiz("TiroPotente_Perforacion", pecho, 1.4f);

    SpriteRenderer destello = new GameObject("Destello").AddComponent<SpriteRenderer>();
    destello.transform.SetParent(raiz.transform, false);
    destello.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    destello.sortingLayerID = 0;
    destello.color = new Color(Brillo.r, Brillo.g, Brillo.b, 0f);
    destello.gameObject.AddComponent<GritoAnilloFx>().Configurar(destello, 0.15f * cas, 0.7f * cas, 1f, 0.2f, 0f, 0.4f);

    SpriteRenderer anillo = new GameObject("Anillo").AddComponent<SpriteRenderer>();
    anillo.transform.SetParent(raiz.transform, false);
    anillo.sprite = PosturaDefensivaVFX.ObtenerSpriteAnillo();
    anillo.sortingLayerID = 0;
    anillo.color = new Color(Ambar.r, Ambar.g, Ambar.b, 0f);
    anillo.gameObject.AddComponent<GritoAnilloFx>().Configurar(anillo, 0.2f * cas, 0.85f * cas, 1f, 0.3f, 0f, 0.25f);

    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Astillas", 0.2f, 10);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.5f, cas * 1.3f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.045f);
    main.startColor = new ParticleSystem.MinMaxGradient(Madera, Ambar);
    main.gravityModifier = 1.4f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.08f;
    GulekGulVfx.AplicarGradiente(ps, Ambar, 0.8f, 0.1f);
    ps.Play();
    ps.Emit(5);

    GulekGulVfx.AlFrente(raiz);
    GulekGulVfx.SacudirCamara(0.06f + 0.025f * indice, 0.07f);
  }

  /// <summary>Polvo leve donde la flecha sale del campo.</summary>
  public static void Salida(Vector3 punto)
  {
    GulekGulVfx.PolvoYEscombros(punto, 0.35f, 0.5f);
  }
}
