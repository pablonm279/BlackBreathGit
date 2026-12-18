using UnityEngine;

/// <summary>
/// Capa sutil sobre el enemigo marcado por "Sigues Tu" (Caballero). Complementa el VFX de la mano del prefab.
/// Al marcar: un anillo se cierra sobre sus pies y salen unas pocas motas.
/// Mientras dure la marca: anillo tenue en el suelo y un pequeno chevron que flota sobre la cabeza.
/// </summary>
public static class SiguesTuVFX
{
  public static readonly Color Coral = new Color(0.95f, 0.36f, 0.3f);
  public static readonly Color Brillo = new Color(1f, 0.8f, 0.66f);

  private static Sprite spriteChevron;

  public static void Marcar(Unidad unidad)
  {
    if (unidad == null) { return; }

    SiguesTuMarcaFx fx = unidad.GetComponent<SiguesTuMarcaFx>();
    if (fx != null)
    {
      fx.Reiniciar();
      return;
    }

    unidad.gameObject.AddComponent<SiguesTuMarcaFx>().Iniciar(unidad);
  }

  /// <summary>Chevron apuntando hacia abajo, trazo fino con bordes suaves.</summary>
  public static Sprite ObtenerSpriteChevron()
  {
    if (spriteChevron != null) { return spriteChevron; }

    const int size = 48;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "SiguesTu_Chevron",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    Vector2 a = new Vector2(8f, 32f);
    Vector2 b = new Vector2(24f, 12f);
    Vector2 c = new Vector2(40f, 32f);
    const float grosor = 3.2f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        Vector2 p = new Vector2(x, y);
        float d = Mathf.Min(DistanciaSegmento(p, a, b), DistanciaSegmento(p, b, c));
        float alpha = Mathf.Clamp01(1f - (d - grosor * 0.5f) / 1.4f);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
      }
    }

    tex.Apply(false, false);
    spriteChevron = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteChevron;
  }

  private static float DistanciaSegmento(Vector2 p, Vector2 a, Vector2 b)
  {
    Vector2 ab = b - a;
    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
    return Vector2.Distance(p, a + ab * t);
  }
}

/// <summary>Marca visual persistente: se apaga sola cuando el enemigo pierde MarcaSiguesTu o muere.</summary>
public class SiguesTuMarcaFx : MonoBehaviour
{
  private const float AlphaAnillo = 0.22f;
  private const float DuracionCierre = 0.29f;

  private Unidad unidad;
  private float cas;
  private float escalaUnidad;

  private GameObject suelo;
  private SpriteRenderer anillo;
  private ParticleSystem motas;

  private float alpha;
  private float tiempo;
  private float cierre;
  private float proximoChequeo;
  private bool terminando;

  public void Iniciar(Unidad objetivo)
  {
    unidad = objetivo;
    cas = GulekGulVfx.TamanoCasilla();
    escalaUnidad = unidad.bGrande ? 1.5f : 1f;

    suelo = new GameObject("SiguesTu_Suelo");
    anillo = suelo.AddComponent<SpriteRenderer>();
    anillo.sprite = PosturaDefensivaVFX.ObtenerSpriteAnillo();
    anillo.sortingLayerID = 0;
    anillo.sortingOrder = 4;
    anillo.color = new Color(SiguesTuVFX.Coral.r, SiguesTuVFX.Coral.g, SiguesTuVFX.Coral.b, 0f);

    GameObject raizMotas = GulekGulVfx.CrearRaiz("SiguesTu_Motas", PosicionPies(), 2f);
    motas = GulekGulVfx.CrearSistema(raizMotas.transform, "Motas", 0.4f, 8);
    var main = motas.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.05f, cas * 0.18f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * escalaUnidad, cas * 0.04f * escalaUnidad);
    main.startColor = new ParticleSystem.MinMaxGradient(SiguesTuVFX.Brillo, SiguesTuVFX.Coral);
    main.gravityModifier = -0.12f;
    var forma = motas.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.3f * escalaUnidad;
    GulekGulVfx.AplicarGradiente(motas, SiguesTuVFX.Coral, 0.5f, 0.2f);
    motas.Play();
    GulekGulVfx.AlFrente(raizMotas);
    Destroy(raizMotas, 2f);

    Reiniciar();
    Colocar();
  }

  public void Reiniciar()
  {
    terminando = false;
    cierre = 0f;
    if (motas != null) { motas.Emit(4); }
  }

  private Vector3 PosicionPies()
  {
    return PosturaDefensivaVFX.PosicionPies(unidad);
  }

  private void Colocar()
  {
    Vector3 pies = PosicionPies();
    suelo.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    float dt = Time.deltaTime;
    tiempo += dt;
    cierre = Mathf.Min(1f, cierre + dt / DuracionCierre);

    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (unidad.GetComponent<MarcaSiguesTu>() == null || unidad.HP_actual <= 0f)
      {
        terminando = true;
      }
    }

    alpha = Mathf.MoveTowards(alpha, terminando ? 0f : 1f, dt * (terminando ? 1.6f : 3f));

    float entrada = Mathf.SmoothStep(0f, 1f, cierre);
    float pulso = 0.85f + 0.15f * Mathf.Sin(tiempo * 2.4f);

    // El anillo se cierra desde afuera sobre los pies del enemigo.
    float diametro = cas * 0.8f * escalaUnidad * Mathf.Lerp(1.7f, 1f, entrada);
    suelo.transform.localScale = new Vector3(diametro, diametro * 0.46f, 1f);
    anillo.color = new Color(SiguesTuVFX.Coral.r, SiguesTuVFX.Coral.g, SiguesTuVFX.Coral.b, (AlphaAnillo * pulso + .18f * Mathf.Sin(entrada * Mathf.PI)) * entrada * alpha);

    Colocar();

    if (terminando && alpha <= 0.005f)
    {
      Destroy(this);
    }
  }

  private void OnDestroy()
  {
    if (suelo != null) { Destroy(suelo); }
  }
}
