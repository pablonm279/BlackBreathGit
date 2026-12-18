using UnityEngine;

/// <summary>
/// VFX procedurales de Postura Defensiva (Caballero): estilo sutil en cian y azul acero.
/// Activacion: una barrera de luz se cierra frente a la unidad con un pulso en el suelo.
/// Estado: aura tenue (arco al frente, anillo en los pies, motas) mientras la reaccion siga armada.
/// Contraataque: la barrera destella y suelta esquirlas.
/// </summary>
public static class PosturaDefensivaVFX
{
  public static readonly Color Cian = new Color(0.46f, 0.88f, 1f);
  public static readonly Color Azul = new Color(0.12f, 0.55f, 0.8f);
  public static readonly Color Blanco = new Color(0.96f, 1f, 1f);

  private static Sprite spriteEscudo;
  private static Sprite spriteAnillo;
  private static Sprite spriteSuave;

  /// <summary>Barrera que se cierra + aura persistente. Reinicia el aura si ya existia.</summary>
  public static void Activar(Unidad unidad)
  {
    if (unidad == null) { return; }

    PosturaDefensivaAuraFx aura = unidad.GetComponent<PosturaDefensivaAuraFx>();
    if (aura != null)
    {
      aura.Reiniciar();
      return;
    }

    unidad.gameObject.AddComponent<PosturaDefensivaAuraFx>().Iniciar(unidad);
  }

  /// <summary>Destello de la barrera cuando la reaccion contraataca.</summary>
  public static void Contraataque(Unidad unidad)
  {
    if (unidad == null) { return; }

    PosturaDefensivaAuraFx aura = unidad.GetComponent<PosturaDefensivaAuraFx>();
    if (aura != null) { aura.Destellar(); }
  }

  public static Vector3 PosicionPies(Unidad unidad)
  {
    if (unidad == null) { return Vector3.zero; }
    if (unidad.bGrande || unidad.CasillaPosicion == null) { return unidad.transform.position; }
    return unidad.CasillaPosicion.transform.position;
  }

  /// <summary>+1 si el enemigo esta a la derecha de la unidad, -1 si esta a la izquierda.</summary>
  public static float DireccionFrente(Unidad unidad)
  {
    BattleManager bm = BattleManager.Instance;
    if (unidad == null || unidad.CasillaPosicion == null || bm == null || bm.lCasillasTotal == null) { return 1f; }

    int lado = unidad.CasillaPosicion.lado;
    float suma = 0f;
    int cantidad = 0;
    foreach (Casilla c in bm.lCasillasTotal)
    {
      if (c == null || c.lado == lado) { continue; }
      suma += c.transform.position.x;
      cantidad++;
    }

    if (cantidad == 0) { return 1f; }
    return suma / cantidad >= unidad.transform.position.x ? 1f : -1f;
  }

  // ------------------------------------------------------------------ sprites procedurales

  /// <summary>Arco vertical abombado hacia +X: borde luminoso fino y velo muy tenue en el interior.</summary>
  public static Sprite ObtenerSpriteEscudo()
  {
    if (spriteEscudo != null) { return spriteEscudo; }

    const int ancho = 96;
    const int alto = 128;
    Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false, true)
    {
      name = "PosturaDefensiva_Escudo",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    for (int y = 0; y < alto; y++)
    {
      for (int x = 0; x < ancho; x++)
      {
        float nx = x / (ancho - 1f) * 2f - 1f;
        float ny = y / (alto - 1f) * 2f - 1f;
        float r = Mathf.Sqrt(Mathf.Pow((nx + 0.55f) / 1.55f, 2f) + ny * ny);
        float borde = Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) / 0.07f);
        float velo = r < 0.93f ? 0.10f * Mathf.Pow(Mathf.Clamp01(r / 0.93f), 2.2f) : 0f;
        float puntas = 1f - Mathf.Pow(Mathf.Abs(ny), 3.5f);
        float a = Mathf.Clamp01(borde * borde * (3f - 2f * borde) + velo) * puntas;
        if (nx < -0.1f) { a = 0f; } // solo el frente del arco
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
      }
    }

    tex.Apply(false, false);
    spriteEscudo = Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), alto);
    return spriteEscudo;
  }

  /// <summary>Anillo fino con caida suave hacia adentro (se achata como marca en el suelo).</summary>
  public static Sprite ObtenerSpriteAnillo()
  {
    if (spriteAnillo != null) { return spriteAnillo; }

    const int size = 128;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "PosturaDefensiva_Anillo",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    float half = (size - 1) * 0.5f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float r = Mathf.Sqrt(Mathf.Pow((x - half) / half, 2f) + Mathf.Pow((y - half) / half, 2f));
        float interior = Mathf.Clamp01((r - 0.70f) / 0.22f);
        float exterior = 1f - Mathf.Clamp01((r - 0.94f) / 0.05f);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, interior * interior * exterior));
      }
    }

    tex.Apply(false, false);
    spriteAnillo = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteAnillo;
  }

  public static Sprite ObtenerSpriteSuave()
  {
    if (spriteSuave != null) { return spriteSuave; }

    const int size = 64;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "PosturaDefensiva_Suave",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    float half = (size - 1) * 0.5f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float r = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
        float a = Mathf.Clamp01(1f - r);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
      }
    }

    tex.Apply(false, false);
    spriteSuave = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteSuave;
  }
}

/// <summary>
/// Aura de Postura Defensiva sobre la unidad: se mantiene mientras exista ReaccionPosturaDefensiva
/// y se apaga sola al consumirse la reaccion o morir la unidad.
/// </summary>
public class PosturaDefensivaAuraFx : MonoBehaviour
{
  private const float AlphaArco = 0.24f;
  private const float AlphaAnillo = 0.22f;
  private const float DuracionIntro = 0.33f;
  private const float DuracionDestello = 0.28f;

  private Unidad unidad;
  private float cas;
  private float escalaUnidad;
  private float frente = 1f;

  private GameObject contenedor;
  private SpriteRenderer arco;
  private SpriteRenderer anillo;
  private SpriteRenderer fulgor;
  private ParticleSystem motas;
  private ParticleSystem esquirlas;
  private GameObject raizParticulas;

  private float alpha;
  private float tiempo;
  private float intro;
  private float destello = -1f;
  private float proximoChequeo;
  private bool terminando;

  public void Iniciar(Unidad objetivo)
  {
    unidad = objetivo;
    cas = GulekGulVfx.TamanoCasilla();
    escalaUnidad = unidad.bGrande ? 1.5f : 1f;
    frente = PosturaDefensivaVFX.DireccionFrente(unidad);

    contenedor = new GameObject("PosturaDefensiva_Aura");
    arco = CrearSprite("Arco", PosturaDefensivaVFX.ObtenerSpriteEscudo(), PosturaDefensivaVFX.Cian, 0);
    arco.flipX = frente < 0f;
    fulgor = CrearSprite("Fulgor", PosturaDefensivaVFX.ObtenerSpriteSuave(), PosturaDefensivaVFX.Blanco, 1);
    anillo = CrearSprite("Anillo", PosturaDefensivaVFX.ObtenerSpriteAnillo(), PosturaDefensivaVFX.Azul, 0);

    raizParticulas = new GameObject("PosturaDefensiva_Particulas");
    motas = CrearMotas();
    esquirlas = CrearEsquirlas();
    GulekGulVfx.AlFrente(contenedor);
    GulekGulVfx.AlFrente(raizParticulas);
    anillo.sortingOrder = 4; // el anillo queda en el suelo, bajo las unidades

    Colocar();
    Reiniciar();

    GulekGulVfx.OndaDeChoque(PosturaDefensivaVFX.PosicionPies(unidad) + new Vector3(0f, cas * 0.02f, 0f), 0.55f * escalaUnidad,
      new Color(PosturaDefensivaVFX.Cian.r, PosturaDefensivaVFX.Cian.g, PosturaDefensivaVFX.Cian.b, 0.55f), 0.4f, 1);
  }

  public void Reiniciar()
  {
    terminando = false;
    intro = 0f;
    if (esquirlas != null) { esquirlas.Emit(8); }
  }

  public void Destellar()
  {
    if (terminando) { return; }
    destello = 0f;
    if (esquirlas != null) { esquirlas.Emit(10); }
    GulekGulVfx.SacudirCamara(0.1f, 0.08f);
  }

  private SpriteRenderer CrearSprite(string nombre, Sprite sprite, Color color, int orden)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(contenedor.transform, false);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.sortingLayerID = 0;
    sr.sortingOrder = orden;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    return sr;
  }

  private ParticleSystem CrearMotas()
  {
    ParticleSystem ps = GulekGulVfx.CrearSistema(raizParticulas.transform, "Motas", 3f, 24);
    var main = ps.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.03f, cas * 0.12f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * escalaUnidad, cas * 0.045f * escalaUnidad);
    main.startColor = new ParticleSystem.MinMaxGradient(PosturaDefensivaVFX.Blanco, PosturaDefensivaVFX.Cian);
    main.gravityModifier = -0.1f;
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 4f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.3f * escalaUnidad;
    GulekGulVfx.AplicarGradiente(ps, PosturaDefensivaVFX.Cian, 0.7f, 0.25f);
    ps.Play();
    return ps;
  }

  private ParticleSystem CrearEsquirlas()
  {
    ParticleSystem ps = GulekGulVfx.CrearSistema(raizParticulas.transform, "Esquirlas", 1f, 30);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.35f, cas * 0.9f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * escalaUnidad, cas * 0.05f * escalaUnidad);
    main.startColor = new ParticleSystem.MinMaxGradient(PosturaDefensivaVFX.Cian, PosturaDefensivaVFX.Blanco);
    main.gravityModifier = 0.5f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.35f * escalaUnidad;
    GulekGulVfx.AplicarGradiente(ps, PosturaDefensivaVFX.Cian, 0.8f, 0.1f);
    ps.Play();
    return ps;
  }

  private void Colocar()
  {
    Vector3 pies = PosturaDefensivaVFX.PosicionPies(unidad);
    float altura = cas * 0.62f * escalaUnidad;
    Vector3 centro = pies + new Vector3(frente * cas * 0.22f * escalaUnidad, altura, 0f);

    contenedor.transform.position = pies;
    arco.transform.position = centro;
    fulgor.transform.position = centro + new Vector3(frente * cas * 0.12f, 0f, 0f);
    anillo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    raizParticulas.transform.position = pies;
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    float dt = Time.deltaTime;
    tiempo += dt;
    intro = Mathf.Min(1f, intro + dt / DuracionIntro);

    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (unidad.GetComponent<ReaccionPosturaDefensiva>() == null || unidad.HP_actual <= 0f)
      {
        terminando = true;
      }
    }

    alpha = Mathf.MoveTowards(alpha, terminando ? 0f : 1f, dt * (terminando ? 1.6f : 3f));

    float entrada = Mathf.SmoothStep(0f, 1f, intro);
    float pulso = 0.88f + 0.12f * Mathf.Sin(tiempo * 2.2f);

    // Destello del contraataque: pico rapido y caida suave.
    float golpe = 0f;
    if (destello >= 0f)
    {
      destello += dt;
      float k = Mathf.Clamp01(destello / DuracionDestello);
      golpe = Mathf.Sin(Mathf.Min(1f, k * 3f) * Mathf.PI * 0.5f) * (1f - Mathf.SmoothStep(0.25f, 1f, k));
      if (k >= 1f) { destello = -1f; }
    }

    float altoArco = cas * 1.25f * escalaUnidad;
    float cierre = Mathf.Lerp(1.45f, 1f, entrada) - .06f * Mathf.Sin(entrada * Mathf.PI); // la barrera se cierra desde afuera
    float escalaArco = altoArco * cierre * (1f + golpe * 0.1f);
    arco.transform.localScale = new Vector3(escalaArco, escalaArco, 1f);
    arco.color = new Color(PosturaDefensivaVFX.Cian.r, PosturaDefensivaVFX.Cian.g, PosturaDefensivaVFX.Cian.b,
      Mathf.Clamp01((AlphaArco * pulso * entrada + golpe * 0.5f) * alpha));

    // Fulgor breve al cerrarse la barrera y en cada destello.
    float fogonazo = Mathf.Max(golpe, Mathf.Sin(Mathf.Clamp01((intro - 0.55f) / 0.45f) * Mathf.PI) * 0.6f);
    float tamFulgor = cas * 0.7f * escalaUnidad;
    fulgor.transform.localScale = new Vector3(tamFulgor, tamFulgor, 1f);
    fulgor.color = new Color(PosturaDefensivaVFX.Blanco.r, PosturaDefensivaVFX.Blanco.g, PosturaDefensivaVFX.Blanco.b,
      Mathf.Clamp01(fogonazo * 0.45f * alpha));

    float diametro = cas * 0.95f * escalaUnidad * (0.96f + 0.04f * pulso);
    anillo.transform.localScale = new Vector3(diametro, diametro * 0.46f, 1f);
    anillo.color = new Color(PosturaDefensivaVFX.Azul.r, PosturaDefensivaVFX.Azul.g, PosturaDefensivaVFX.Azul.b,
      AlphaAnillo * pulso * entrada * alpha);

    if (motas != null)
    {
      var emision = motas.emission;
      emision.rateOverTime = terminando ? 0f : 4f;
    }

    Colocar();

    if (terminando && alpha <= 0.005f)
    {
      Destroy(this);
    }
  }

  private void OnDestroy()
  {
    if (contenedor != null) { Destroy(contenedor); }
    if (raizParticulas != null) { Destroy(raizParticulas, 1.5f); }
  }
}
