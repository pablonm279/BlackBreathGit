using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de las habilidades del Explorador que no tenian capa propia.
/// Paleta: ambar, madera, verde de hoja y brasa.
/// </summary>
public static class ExploradorVfx
{
  private static readonly Color Ambar = new Color(1f, 0.78f, 0.45f);
  private static readonly Color Madera = new Color(0.6f, 0.42f, 0.24f);
  private static readonly Color Hoja = new Color(0.55f, 0.82f, 0.4f);
  private static readonly Color Brasa = new Color(1f, 0.55f, 0.2f);
  private static readonly Color Fuego = new Color(1f, 0.82f, 0.45f);
  private static readonly Color Presa = new Color(1f, 0.5f, 0.32f);

  private static Sprite spriteMira;

  /// <summary>Fabricar flechas: astillas y hojas se juntan hacia el carcaj con un brillo ambar.</summary>
  public static void ImprovisarFlechas(Unidad explorador)
  {
    if (explorador == null) { return; }

    Vector3 pecho = VfxKit.Pecho(explorador, 0.55f);
    Vector3 pies = VfxKit.Pies(explorador);
    VfxKit.AnilloSuelo(pies, Ambar, 0.3f, 0.9f, 0.55f, 0.18f);
    VfxKit.Destello(pecho, Ambar, 0.2f, 0.7f, 0.5f, 0.2f, 0.1f);
    // Astillas y hojas que convergen hacia el cuerpo.
    VfxKit.Rafaga(pecho, Madera, Ambar, 6, new VfxKit.Particulas
    {
      radio = 0.45f, velMin = -0.9f, velMax = -0.5f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.5f, alphaPico = 0.8f
    });
    VfxKit.Rafaga(pecho, Hoja, Madera, 4, new VfxKit.Particulas
    {
      radio = 0.4f, velMin = -0.7f, velMax = -0.4f, tamMin = 0.025f, tamMax = 0.05f,
      vidaMin = 0.4f, vidaMax = 0.6f, alphaPico = 0.7f
    }, 0.08f);
  }

  /// <summary>Marca de presa: la mira se cierra sobre el objetivo (sin capa persistente).</summary>
  public static void MarcarPresa(Unidad explorador, Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 pies = VfxKit.Pies(objetivo);
    VfxKit.AnilloVertical(pecho, Presa, 0.9f, 0.4f, 0.35f, 0.3f);
    VfxKit.AnilloSuelo(pies, Presa, 1.1f, 0.6f, 0.4f, 0.22f);
    VfxKit.Destello(pecho, Ambar, 0.2f, 0.55f, 0.3f, 0.2f, 0.25f);
  }

  /// <summary>Encender la fogata: brasas que saltan, resplandor calido y un anillo de luz.</summary>
  public static void Fogata(Casilla casilla)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    float cas = VfxKit.Cas;
    VfxKit.AnilloSuelo(suelo, Brasa, 0.2f, 1.1f, 0.8f, 0.22f);
    VfxKit.Destello(suelo + new Vector3(0f, cas * 0.2f, 0f), Fuego, 0.3f, 1.0f, 0.7f, 0.22f);
    VfxKit.Rafaga(suelo + new Vector3(0f, cas * 0.1f, 0f), Fuego, Brasa, 9, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.12f, velMin = 0.05f, velMax = 0.25f,
      tamMin = 0.02f, tamMax = 0.05f, vidaMin = 0.7f, vidaMax = 1.2f, alphaPico = 0.85f, ascenso = 0.8f, gravedad = -0.05f
    });
    VfxKit.Humo(suelo + new Vector3(0f, cas * 0.2f, 0f), new Color(0.35f, 0.33f, 0.33f), 3, 0.08f, 0.14f, 0.26f, 0.2f, 0.15f, 0.1f);
  }

  /// <summary>Mira: anillo fino con cuatro marcas hacia afuera.</summary>
  public static Sprite ObtenerSpriteMira()
  {
    if (spriteMira != null) { return spriteMira; }

    const int size = 96;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "PresaMira",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    float c = (size - 1) * 0.5f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = (x - c) / c;
        float dy = (y - c) / c;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float anillo = Mathf.Clamp01(1f - Mathf.Abs(r - 0.6f) / 0.045f);
        // Marcas en los cuatro ejes.
        float eje = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
        float marca = (eje < 0.035f && r > 0.7f && r < 0.97f) ? Mathf.Clamp01(1f - eje / 0.035f) : 0f;
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(anillo, marca)));
      }
    }

    tex.Apply(false, false);
    spriteMira = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteMira;
  }

  public static Color ColorPresa { get { return Presa; } }
}

/// <summary>Mira tenue y giratoria sobre la presa marcada. Se apaga sola al perder la marca o morir.</summary>
public class PresaMarcaFx : MonoBehaviour
{
  private const float AlphaMaximo = 0.5f;

  private Unidad unidad;
  private GameObject raiz;
  private SpriteRenderer mira;
  private float cas;
  private float esc;
  private float alpha;
  private float tiempo;
  private float proximoChequeo;
  private bool terminando;

  public void Iniciar(Unidad objetivo)
  {
    unidad = objetivo;
    cas = VfxKit.Cas;
    esc = VfxKit.Esc(objetivo);

    raiz = new GameObject("PresaMarca_Mira");
    mira = raiz.AddComponent<SpriteRenderer>();
    mira.sprite = ExploradorVfx.ObtenerSpriteMira();
    mira.sortingLayerID = 0;
    Color c = ExploradorVfx.ColorPresa;
    mira.color = new Color(c.r, c.g, c.b, 0f);
    float tam = cas * 0.34f * esc;
    raiz.transform.localScale = new Vector3(tam, tam, 1f);
    GulekGulVfx.AlFrente(raiz);
    Colocar();
  }

  public void Reiniciar()
  {
    terminando = false;
  }

  private void Colocar()
  {
    raiz.transform.position = VfxKit.Pecho(unidad, 1.05f);
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    tiempo += Time.deltaTime;
    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (unidad.GetComponent<MarcaMarcarPresa>() == null || unidad.HP_actual <= 0f) { terminando = true; }
    }

    alpha = Mathf.MoveTowards(alpha, terminando ? 0f : 1f, Time.deltaTime * (terminando ? 1.6f : 2.5f));
    float pulso = 0.8f + 0.2f * Mathf.Sin(tiempo * 2.2f);
    Color c = ExploradorVfx.ColorPresa;
    mira.color = new Color(c.r, c.g, c.b, AlphaMaximo * pulso * alpha);
    raiz.transform.rotation = Quaternion.Euler(0f, 0f, tiempo * 28f);
    Colocar();

    if (terminando && alpha <= 0.005f) { Destroy(this); }
  }

  private void OnDestroy()
  {
    if (raiz != null) { Destroy(raiz); }
  }
}
