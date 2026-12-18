using UnityEngine;

/// <summary>
/// Capa procedural de vida para Grito Motivador (Caballero). Complementa los iconos de los prefabs existentes.
/// Origen: ondas de grito en dorado que salen del Caballero. Aliado: pulso y chispas ascendentes.
/// Enemigo: anillo que se contrae y motas oscuras que caen.
/// </summary>
public static class GritoMotivadorVFX
{
  public static readonly Color Dorado = new Color(1f, 0.8f, 0.38f);
  public static readonly Color Brillo = new Color(1f, 0.95f, 0.8f);
  public static readonly Color Vino = new Color(0.72f, 0.2f, 0.3f);
  public static readonly Color VinoOscuro = new Color(0.32f, 0.07f, 0.14f);

  /// <summary>Ondas de grito desde el Caballero: anillos en el suelo, anillos verticales y chispas.</summary>
  public static void Origen(Unidad unidad)
  {
    if (unidad == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    float esc = unidad.bGrande ? 1.5f : 1f;
    Vector3 pies = PosturaDefensivaVFX.PosicionPies(unidad);
    Vector3 pecho = pies + new Vector3(0f, cas * 0.5f * esc, 0f);

    // Ondas en el suelo (achatadas).
    GameObject suelo = new GameObject("Grito_OndasSuelo");
    suelo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    for (int i = 0; i < 2; i++)
    {
      CrearAnillo(suelo.transform, "Onda" + i, Dorado, 0.3f * cas * esc, 2.4f * cas * esc, 0.46f, 0.7f, i * 0.12f, 0.16f - i * 0.05f, 4);
    }
    Object.Destroy(suelo, 1.6f);

    // Ondas verticales de voz desde el pecho, sin achatar.
    GameObject voz = new GameObject("Grito_OndasVoz");
    voz.transform.position = pecho + Vector3.up * (.21f * cas * esc);
    for (int i = 0; i < 2; i++)
    {
      CrearAnillo(voz.transform, "Voz" + i, Brillo, 0.4f * cas * esc, (1.9f - .34f*i) * cas * esc, 1f, .47f, .025f + .135f*i, .14f - .055f*i, 0);
    }
    GulekGulVfx.AlFrente(voz);
    Object.Destroy(voz, 1.4f);

    // Chispas que salen despedidas.
    GameObject raiz = GulekGulVfx.CrearRaiz("Grito_Chispas", pecho, 1.6f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Chispas", 0.4f, 24);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.5f, cas * 1.3f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * esc, cas * 0.045f * esc);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Dorado);
    main.gravityModifier = -0.15f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.12f * esc;
    GulekGulVfx.AplicarGradiente(ps, Dorado, 0.55f, 0.1f);
    ps.Play();
    ps.Emit(5);
    GulekGulVfx.AlFrente(raiz);

    GulekGulVfx.SacudirCamara(0.06f, 0.08f);
  }

  /// <summary>Pulso dorado en los pies y chispas ascendentes sobre el aliado.</summary>
  public static void Aliado(Unidad unidad)
  {
    if (unidad == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    float esc = unidad.bGrande ? 1.5f : 1f;
    Vector3 pies = PosturaDefensivaVFX.PosicionPies(unidad);
    Vector3 pecho = pies + new Vector3(0f, cas * 0.45f * esc, 0f);

    GameObject suelo = new GameObject("Grito_PulsoAliado");
    suelo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    CrearAnillo(suelo.transform, "Pulso", Dorado, 0.35f * cas * esc, 1.3f * cas * esc, 0.46f, 0.6f, 0f, 0.2f, 4);
    Object.Destroy(suelo, 1.4f);

    GameObject raiz = GulekGulVfx.CrearRaiz("Grito_ChispasAliado", pies, 2f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Chispas", 0.4f, 24);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.45f, cas * 1.0f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.025f * esc, cas * 0.06f * esc);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Dorado);
    main.gravityModifier = -0.12f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.3f * esc;
    forma.rotation = new Vector3(0f, 0f, 0f);
    var vel = ps.velocityOverLifetime;
    vel.enabled = true;
    vel.space = ParticleSystemSimulationSpace.World;
    vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
    vel.y = new ParticleSystem.MinMaxCurve(cas * 0.5f, cas * 1.0f);
    vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    GulekGulVfx.AplicarGradiente(ps, Dorado, 0.5f, 0.2f);
    ps.Play();
    ps.Emit(4);
    GulekGulVfx.AlFrente(raiz);

    GameObject brillo = new GameObject("Grito_FulgorAliado");
    brillo.transform.position = pecho;
    CrearAnillo(brillo.transform, "Fulgor", Brillo, 0.4f * cas * esc, 1.1f * cas * esc, 1f, 0.45f, 0f, 0.09f, 0, PosturaDefensivaVFX.ObtenerSpriteSuave());
    GulekGulVfx.AlFrente(brillo);
    Object.Destroy(brillo, 1.2f);
  }

  /// <summary>Anillo que se contrae sobre el enemigo y motas oscuras que caen: pierde empuje.</summary>
  public static void Enemigo(Unidad unidad)
  {
    if (unidad == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    float esc = unidad.bGrande ? 1.5f : 1f;
    Vector3 pies = PosturaDefensivaVFX.PosicionPies(unidad);
    Vector3 cabeza = pies + new Vector3(0f, cas * 0.8f * esc, 0f);

    GameObject suelo = new GameObject("Grito_AnilloEnemigo");
    suelo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    CrearAnillo(suelo.transform, "Contraccion", Vino, 1.5f * cas * esc, 0.4f * cas * esc, 0.46f, 0.6f, 0f, 0.17f, 4);
    Object.Destroy(suelo, 1.4f);

    GameObject raiz = GulekGulVfx.CrearRaiz("Grito_MotasEnemigo", cabeza, 2f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Motas", 0.4f, 20);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.03f, cas * 0.12f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.03f * esc, cas * 0.07f * esc);
    main.startColor = new ParticleSystem.MinMaxGradient(Vino, VinoOscuro);
    main.gravityModifier = 0.55f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.3f * esc;
    GulekGulVfx.AplicarGradiente(ps, Vino, 0.45f, 0.15f);
    ps.Play();
    ps.Emit(4);
    GulekGulVfx.AlFrente(raiz);
  }

  private static void CrearAnillo(Transform padre, string nombre, Color color, float diametroInicial, float diametroFinal,
    float achatado, float duracion, float retraso, float alpha, int orden, Sprite sprite = null)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(padre, false);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite != null ? sprite : PosturaDefensivaVFX.ObtenerSpriteAnillo();
    sr.sortingLayerID = 0;
    sr.sortingOrder = orden;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    go.AddComponent<GritoAnilloFx>().Configurar(sr, diametroInicial, diametroFinal, achatado, duracion, retraso, alpha);
  }
}

/// <summary>Anillo de un solo uso: crece (o se contrae) y se desvanece. Respeta la pausa del combate.</summary>
public class GritoAnilloFx : MonoBehaviour
{
  private SpriteRenderer sr;
  private float d0;
  private float d1;
  private float achatado;
  private float duracion;
  private float retraso;
  private float alphaMax;
  private float t;
  private Color color;

  public void Configurar(SpriteRenderer renderer, float diametroInicial, float diametroFinal, float achatadoY,
    float duracionTotal, float retrasoInicial, float alpha)
  {
    sr = renderer;
    d0 = diametroInicial;
    d1 = diametroFinal;
    achatado = achatadoY;
    duracion = Mathf.Max(0.05f, duracionTotal);
    retraso = retrasoInicial;
    alphaMax = alpha;
    color = renderer.color;
    transform.localScale = Vector3.zero;
  }

  private void Update()
  {
    if (sr == null) { return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    t += Time.deltaTime;
    if (t < retraso) { return; }

    float k = Mathf.Clamp01((t - retraso) / duracion);
    float ease = 1f - Mathf.Pow(1f - k, 3f);
    float d = Mathf.Lerp(d0, d1, ease);
    transform.localScale = new Vector3(d, d * achatado, 1f);

    float entrada = Mathf.Clamp01(k / 0.15f);
    float a = entrada * (1f - k) * (1f - k);
    sr.color = new Color(color.r, color.g, color.b, a * alphaMax);

    if (k >= 1f) { Destroy(gameObject); }
  }
}
