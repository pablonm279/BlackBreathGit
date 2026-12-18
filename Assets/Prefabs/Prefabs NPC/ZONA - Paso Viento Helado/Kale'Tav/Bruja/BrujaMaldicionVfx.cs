using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// VFX procedurales de la Descarga Maldita de la Bruja Kale'Tav: estilo ritual pagano en rojo.
/// Circulo runico, orbe sangriento con estela de brasas, impacto y marca persistente sobre el maldito.
/// </summary>
public static class BrujaMaldicionVfx
{
  // Todos los tamaños de esta habilidad se multiplican por E (30% mas chicos).
  public const float E = 0.63f; // 0,7 anterior, otro 10% mas chico

  // Orbe del proyectil: 50% de su tamaño anterior, y particulas de toda la habilidad 30% mas chicas/escasas.
  public const float O = 0.5f;
  public const float P = 0.7f;

  public static readonly Color Rojo = new Color(1f, 0.16f, 0.16f);
  public static readonly Color RojoOscuro = new Color(0.42f, 0.04f, 0.07f);
  public static readonly Color Brasa = new Color(1f, 0.52f, 0.2f);
  public static readonly Color Brillo = new Color(1f, 0.78f, 0.55f);

  private static Sprite spriteRuna;
  private static Sprite spriteCirculoSuave;

  // ------------------------------------------------------------------ sprites procedurales

  public static Sprite ObtenerCirculoSuave()
  {
    if (spriteCirculoSuave != null) { return spriteCirculoSuave; }

    const int size = 64;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "BrujaMaldicion_CirculoSuave",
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
        a = a * a * (3f - 2f * a);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
      }
    }

    tex.Apply(false, false);
    spriteCirculoSuave = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteCirculoSuave;
  }

  /// <summary>Circulo ritual: doble anillo, runas en la banda, y tres circulos entrelazados al centro.</summary>
  public static Sprite ObtenerSpriteRuna()
  {
    if (spriteRuna != null) { return spriteRuna; }

    const int size = 192;
    Color32[] px = new Color32[size * size];
    float c = (size - 1) * 0.5f;
    System.Random rng = new System.Random(666);
    Color32 trazo = new Color32(255, 62, 58, 255);

    // Velo rojo muy tenue dentro del circulo.
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / 88f;
        if (r > 1f) { continue; }
        float a = (1f - r) * 0.24f;
        px[y * size + x] = new Color32(220, 24, 28, (byte)Mathf.RoundToInt(a * 255f));
      }
    }

    Circulo(px, size, c, c, 90f, 2.4f, trazo);
    Circulo(px, size, c, c, 72f, 1.6f, trazo);

    // 12 runas en la banda entre los anillos: trazo radial con ramas cortas.
    for (int i = 0; i < 12; i++)
    {
      float ang = i * Mathf.PI * 2f / 12f;
      Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
      Vector2 perp = new Vector2(-dir.y, dir.x);
      Vector2 a0 = new Vector2(c, c) + dir * 76f;
      Vector2 a1 = new Vector2(c, c) + dir * 87f;
      Segmento(px, size, a0.x, a0.y, a1.x, a1.y, 1.8f, trazo);

      int ramas = 1 + rng.Next(0, 2);
      for (int r = 0; r < ramas; r++)
      {
        float t = 0.25f + (float)rng.NextDouble() * 0.5f;
        Vector2 baseP = Vector2.Lerp(a0, a1, t);
        float lado = rng.NextDouble() < 0.5 ? -1f : 1f;
        Vector2 fin = baseP + perp * lado * (4f + (float)rng.NextDouble() * 3f) + dir * (3f + (float)rng.NextDouble() * 3f);
        Segmento(px, size, baseP.x, baseP.y, fin.x, fin.y, 1.5f, trazo);
      }
    }

    // Tres circulos entrelazados (triquetra) al centro.
    for (int i = 0; i < 3; i++)
    {
      float ang = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 3f;
      float cx = c + Mathf.Cos(ang) * 17f;
      float cy = c + Mathf.Sin(ang) * 17f;
      Circulo(px, size, cx, cy, 30f, 1.8f, trazo);
    }

    // Punto central.
    Circulo(px, size, c, c, 2.5f, 3f, trazo);

    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "BrujaMaldicion_Runa",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };
    tex.SetPixels32(px);
    tex.Apply(false, false);

    spriteRuna = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteRuna;
  }

  private static void Circulo(Color32[] px, int size, float cx, float cy, float radio, float grosor, Color32 color)
  {
    int pasos = Mathf.Max(24, Mathf.RoundToInt(radio * 1.2f));
    float prevX = cx + radio;
    float prevY = cy;
    for (int i = 1; i <= pasos; i++)
    {
      float a = i * Mathf.PI * 2f / pasos;
      float x = cx + Mathf.Cos(a) * radio;
      float y = cy + Mathf.Sin(a) * radio;
      Segmento(px, size, prevX, prevY, x, y, grosor, color);
      prevX = x;
      prevY = y;
    }
  }

  private static void Segmento(Color32[] px, int size, float ax, float ay, float bx, float by, float grosor, Color32 color)
  {
    int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, bx) - grosor - 1f));
    int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(ax, bx) + grosor + 1f));
    int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, by) - grosor - 1f));
    int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(ay, by) + grosor + 1f));

    float dx = bx - ax;
    float dy = by - ay;
    float largo2 = Mathf.Max(0.0001f, dx * dx + dy * dy);

    for (int y = minY; y <= maxY; y++)
    {
      for (int x = minX; x <= maxX; x++)
      {
        float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / largo2);
        float qx = ax + dx * t;
        float qy = ay + dy * t;
        float d = Mathf.Sqrt((x - qx) * (x - qx) + (y - qy) * (y - qy));
        float alpha = Mathf.Clamp01(1f - (d - grosor * 0.5f) / 1.1f);
        if (alpha <= 0f) { continue; }

        byte a8 = (byte)Mathf.RoundToInt(alpha * 255f);
        Color32 actual = px[y * size + x];
        if (a8 >= actual.a)
        {
          px[y * size + x] = new Color32(color.r, color.g, color.b, a8);
        }
      }
    }
  }

  // ------------------------------------------------------------------ ritual de lanzamiento

  /// <summary>Circulo runico bajo la bruja y brasas que se concentran en sus manos mientras canaliza.</summary>
  public static void ConvocarRitual(Vector3 piesBruja, Vector3 manos, float duracion = 0.45f)
  {
    float cas = GulekGulVfx.TamanoCasilla();

    // Circulo runico en el suelo (aparece de golpe, se mantiene y se desvanece).
    GameObject go = new GameObject("Bruja_CirculoRitual");
    go.transform.position = piesBruja + new Vector3(0f, cas * 0.02f, 0f);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = ObtenerSpriteRuna();
    sr.sortingLayerID = 0;
    sr.sortingOrder = 5;
    sr.color = new Color(1f, 1f, 1f, 0f);
    GulekGulAnimadorGrietas anim = go.AddComponent<GulekGulAnimadorGrietas>();
    anim.Configurar(sr, cas * 1.5f * E, 0.46f, 0f, 1.4f);

    // Brasas rojas que convergen en las manos.
    RitualKaleTavFx.Cargar(manos, duracion * (0.5f / 0.45f));
    GameObject raiz = GulekGulVfx.CrearRaiz("Bruja_CargaRitual", manos, duracion + 1f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Carga", duracion, 40);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(-cas * 1.4f * E * P, -cas * 0.7f * E * P);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.035f * E * P, cas * 0.09f * E * P);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Brasa);
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 90f * P;
    var shape = ps.shape;
    shape.shapeType = ParticleSystemShapeType.Sphere;
    shape.radius = cas * 0.5f * E * P;
    GulekGulVfx.AplicarGradiente(ps, Brasa, 1f, 0.3f);
    ps.Play();
    GulekGulVfx.AlFrente(raiz);
  }

  // ------------------------------------------------------------------ orbe

  /// <summary>Orbe sangriento con estela de brasas. Completa al llegar (true).</summary>
  public static Task<bool> LanzarOrbe(Vector3 origen, Vector3 destino, float duracion)
  {
    float cas = GulekGulVfx.TamanoCasilla();
    GameObject go = new GameObject("Bruja_OrbeMaldito");
    go.transform.position = origen;

    RitualKaleTavFx.Volar(go.transform);

    // Brasas.
    ParticleSystem brasas = GulekGulVfx.CrearSistema(go.transform, "Brasas", 3f, 90);
    var mb = brasas.main;
    mb.loop = true;
    mb.startLifetime = new ParticleSystem.MinMaxCurve(0.09f, 0.19f);
    mb.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.1f * E * P, cas * 0.5f * E * P);
    mb.startSize = new ParticleSystem.MinMaxCurve(cas * 0.03f * E * P, cas * 0.08f * E * P);
    mb.startColor = new ParticleSystem.MinMaxGradient(Brillo, Brasa);
    var eb = brasas.emission;
    eb.enabled = true;
    eb.rateOverTime = 80f * P;
    var sb = brasas.shape;
    sb.radius = cas * 0.12f * E * O;
    GulekGulVfx.AplicarGradiente(brasas, Brasa, 1f, 0.1f);
    brasas.Play();


    GulekGulVfx.AlFrente(go);

    BrujaOrbeMaldito vuelo = go.AddComponent<BrujaOrbeMaldito>();
    return vuelo.Iniciar(origen, destino, duracion, cas * E);
  }

  // ------------------------------------------------------------------ impacto

  public static void ImpactoDescarga(Vector3 pos, Vector3 pies, bool critico)
  {
    RitualKaleTavFx.Estallar(pos, critico);
    ImpactoMaldicion(pos, pies, critico);
  }

  /// <summary>Estallido rojo: brasas, onda y un sello runico que destella en los pies del objetivo.</summary>
  public static void ImpactoMaldicion(Vector3 pos, Vector3 pies, bool critico)
  {
    float cas = GulekGulVfx.TamanoCasilla();
    float k = critico ? 1.4f : 1f;

    GameObject raiz = GulekGulVfx.CrearRaiz("Bruja_ImpactoMaldicion", pos, 1.6f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Brasas", 0.4f, 40);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.8f * E * P, cas * 2.2f * E * P);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.03f * E * P, cas * 0.085f * E * P);
    main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Brasa);
    main.gravityModifier = 0.9f;
    var shape = ps.shape;
    shape.shapeType = ParticleSystemShapeType.Sphere;
    shape.radius = cas * 0.12f * E * P;
    GulekGulVfx.AplicarGradiente(ps, Brasa, 1f, 0.05f);
    ps.Play();
    ps.Emit(Mathf.RoundToInt(18 * k * P));
    GulekGulVfx.AlFrente(raiz);

    GulekGulVfx.OndaDeChoque(pos, 0.6f * k * E, new Color(Rojo.r, Rojo.g, Rojo.b, 0.85f), 0.4f, 2);

    // Sello runico que destella en el suelo.
    GameObject go = new GameObject("Bruja_SelloImpacto");
    go.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = ObtenerSpriteRuna();
    sr.sortingLayerID = 0;
    sr.sortingOrder = 6;
    sr.color = new Color(1f, 1f, 1f, 0f);
    GulekGulAnimadorGrietas anim = go.AddComponent<GulekGulAnimadorGrietas>();
    anim.Configurar(sr, cas * 1.2f * k * E, 0.46f, 0f, 1.1f);

    GulekGulVfx.SacudirCamara(critico ? 0.35f : 0.2f, 0.12f);
  }

  /// <summary>Marca persistente: circulo runico tenue + brasas lentas mientras dure el buff.</summary>
  public static void AdjuntarMaldicion(Unidad unidad, string nombreBuff)
  {
    if (unidad == null) { return; }

    MaldicionRitualFx fx = unidad.GetComponent<MaldicionRitualFx>();
    if (fx != null)
    {
      fx.Reiniciar(nombreBuff);
      return;
    }

    unidad.gameObject.AddComponent<MaldicionRitualFx>().Iniciar(unidad, nombreBuff);
  }
}

/// <summary>Orbe maldito con vuelo ondulante. Completa al llegar.</summary>
public class BrujaOrbeMaldito : MonoBehaviour
{
  private readonly TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
  private Vector3 origen;
  private Vector3 destino;
  private float duracion;
  private float cas;
  private float t;

  public Task<bool> Iniciar(Vector3 desde, Vector3 hasta, float duracionVuelo, float tamanoCasilla)
  {
    origen = desde;
    destino = hasta;
    duracion = Mathf.Max(0.1f, duracionVuelo);
    cas = tamanoCasilla;
    Orientar(destino - origen);
    return tcs.Task;
  }

  private void Orientar(Vector3 avance)
  {
    if (avance.x * avance.x + avance.y * avance.y > .000001f)
      transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(avance.y, avance.x) * Mathf.Rad2Deg);
  }

  private void Update()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    t += Time.deltaTime;
    float k = Mathf.Clamp01(t / duracion);
    float suave = k * k * 0.4f + k * 0.6f;

    Vector3 eje = destino - origen;
    Vector3 perp = new Vector3(-eje.y, eje.x, 0f).normalized;
    Vector3 pos = Vector3.Lerp(origen, destino, suave);
    // Ondulacion serpenteante que se apaga al llegar.
    pos += perp * Mathf.Sin(k * Mathf.PI * 4f) * cas * 0.12f * (1f - k);
    pos.y += Mathf.Sin(k * Mathf.PI) * cas * 0.25f;
    Orientar(pos - transform.position);
    transform.position = pos;


    if (k >= 1f)
    {
      tcs.TrySetResult(true);
      Destroy(gameObject);
    }
  }

  private void OnDestroy()
  {
    tcs.TrySetResult(true);
  }
}

/// <summary>Trazos de tinta del ritual. Frenesí sigue al aliado y el orbe sigue al proyectil.</summary>
public sealed class RitualKaleTavFx : GraficoBosqueFx
{
  enum Fase { Frenesi, Carga, Vuelo, Impacto }
  Fase fase;
  float duracion;
  static readonly Color Tinta = new Color(.085f, .012f, .037f);
  static readonly Color Sangre = new Color(.51f, .015f, .052f);
  static readonly Color Rojo = new Color(.93f, .055f, .05f);
  static readonly Color Fuego = new Color(1f, .34f, .09f);
  static readonly Color Luz = new Color(1f, .95f, .7f);
  static readonly Color Frambuesa = new Color(.96f, .12f, .38f);
  static readonly Color NucleoRitual = new Color(1f, .88f, .94f);
  public override Texture mainTexture => Texture2D.whiteTexture;

  public static void Frenesi(Unidad aliado)
  {
    if (!aliado || !aliado.gameObject.activeInHierarchy) return;
    var fx = SobreUnidad<RitualKaleTavFx>(aliado.transform, aliado, 5);
    fx.fase = Fase.Frenesi;
    fx.duracion = 1.4f;
  }

  static void Crear(Fase fase, Vector3 posicion, Transform padre, float escala, float duracion)
  {
    var fx = CrearMalla<RitualKaleTavFx>(padre, VfxKit.Cas * escala);
    fx.fase = fase;
    fx.duracion = duracion;
    fx.canvas.transform.position = posicion;
    RenderOrderHelper.ForzarProyectilAlFrente(fx.canvas.gameObject);
    LuzArcanaKaleTav.Crear(posicion, padre, escala, duracion, fase == Fase.Impacto);
  }

  public static void Cargar(Vector3 manos, float duracion) => Crear(Fase.Carga, manos, null, 1f, duracion);
  public static void Volar(Transform orbe) => Crear(Fase.Vuelo, orbe.position, orbe, 1f, float.PositiveInfinity);
  public static void Estallar(Vector3 centro, bool critico) =>
    Crear(Fase.Impacto, centro, null, critico ? 1.24f : 1f, .48f);

  protected override void Update()
  {
    base.Update();
    if (tiempo >= duracion) Destroy(canvas.gameObject);
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    float t = Mathf.Clamp01(tiempo / duracion);
    switch (fase)
    {
      case Fase.Frenesi: DibujarFrenesi(vh, t); break;
      case Fase.Carga: DibujarOrbe(vh, Mathf.SmoothStep(0f, 1f, t), false); break;
      case Fase.Vuelo: DibujarOrbe(vh, 1f, true); break;
      case Fase.Impacto: DibujarImpacto(vh, t); break;
    }
  }

  static Vector2 Polar(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
  static Color Alfa(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

  // Trazo afilado que quiebra en el punto de mayor anchura.
  static void Trazo(VertexHelper vh, Vector2 a, Vector2 medio, Vector2 b, float ancho, Color baseTinta, Color punta)
  {
    Vector2 eje = b - a;
    Vector2 n = new Vector2(-eje.y, eje.x).normalized * ancho;
    int i = vh.currentVertCount;
    vh.AddVert(a, baseTinta, Vector2.zero);
    vh.AddVert(medio + n, baseTinta, Vector2.zero);
    vh.AddVert(b, punta, Vector2.zero);
    vh.AddVert(medio - n, punta, Vector2.zero);
    vh.AddTriangle(i, i+1, i+2);
    vh.AddTriangle(i, i+2, i+3);
  }

  static void Disco(VertexHelper vh, Vector2 p, float r, Color centro, Color borde)
  {
    int i = vh.currentVertCount;
    vh.AddVert(p, centro, Vector2.zero);
    for (int j = 0; j <= 24; j++)
    {
      vh.AddVert(p + Polar(j * Mathf.PI / 12f) * r, borde, Vector2.zero);
      if (j > 0) vh.AddTriangle(i, i+j, i+j+1);
    }
  }

  // Borde desgarrado, con muescas a distinta altura en cada pincelada.
  static void Pluma(VertexHelper vh, Vector2 pie, Vector2 punta, float ancho, float curva, float a, int semilla)
  {
    Vector2 eje = punta - pie;
    Vector2 n = new Vector2(-eje.y, eje.x).normalized;
    int v = vh.currentVertCount;
    for (int j = 0; j <= 16; j++)
    {
      float t = j / 16f;
      float corte = (j + semilla) % 5 == 1 ? .36f : 1f;
      float w = ancho * Mathf.Sin(t * Mathf.PI) * (1.46f - t);
      Vector2 p = pie + eje * t + n * (curva * 4f * t * (1f - t));
      Color fondo = Alfa(Tinta, a);
      vh.AddVert(p - n * (w * 1.36f), fondo, Vector2.zero);
      vh.AddVert(p - n * (w * .64f), Alfa(Sangre, a), Vector2.zero);
      vh.AddVert(p + n * (w * .42f * corte), Alfa(Rojo, a), Vector2.zero);
      vh.AddVert(p + n * (w * .67f * corte), Alfa(Fuego, a), Vector2.zero);
      vh.AddVert(p + n * (w * 1.12f * corte), fondo, Vector2.zero);
      if (j == 0) continue;
      for (int k = v; k < v+4; k++)
      {
        vh.AddTriangle(k,k+1,k+5);
        vh.AddTriangle(k+1,k+6,k+5);
      }
      v += 5;
    }
  }

  // Pincelada curva con entrada y salida en punta.
  static void Arco(VertexHelper vh, Vector2 p, float radio, float angulo, float giro, float ancho, Color c, Color fin)
  {
    int i = vh.currentVertCount;
    for (int j = 0; j <= 16; j++)
    {
      float u = j / 16f;
      Vector2 dir = Polar(angulo + giro * u);
      float w = ancho * Mathf.Sin(u * Mathf.PI) * (1.35f - .7f * u);
      vh.AddVert(p + dir * (radio + w), c, Vector2.zero);
      vh.AddVert(p + dir * (radio - w), fin, Vector2.zero);
      if (j > 0)
      {
        vh.AddTriangle(i, i+1, i+2);
        vh.AddTriangle(i+1, i+3, i+2);
        i += 2;
      }
    }
  }

  // Las púas ascienden por los costados y la mirada se abre sobre la frente.
  static void DibujarFrenesi(VertexHelper vh, float t)
  {
    float entrada = Mathf.SmoothStep(0f, 1f, t / .14f);
    float salida = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.66f, 1f, t));
    float a = entrada * (1f - salida);
    float alza = Mathf.SmoothStep(0f, 1f, t / .47f);
    float escala = (.76f + .24f * entrada) * (1f - .23f * alza);
    Vector2 centro = Vector2.up * (.11f + alza * .34f + salida * .09f);
    Color negro = Alfa(Tinta, a), rojo = Alfa(Rojo, a), oro = Alfa(Fuego, a);
    Disco(vh, centro, .24f * escala, Alfa(Tinta, a * .87f), Alfa(Tinta, 0f));
    for (int lado = -1; lado <= 1; lado += 2)
    {
      for (int j = 0; j < 3; j++)
      {
        float u = Mathf.Clamp01((t - j * .054f) / .58f);
        float alto = Mathf.SmoothStep(0f, 1f, u);
        float opacidad = Mathf.Sin(u * Mathf.PI);
        Vector2 raiz = new Vector2(lado * (.065f + j * .077f), -.41f + alto * .64f);
        Vector2 pico = raiz + new Vector2(lado * (.20f - .013f * j), .49f - j * .085f);
        Pluma(vh, raiz, pico, .028f - .004f*j, -lado * .069f, opacidad, j);
        for (int k = 0; k < 3; k++)
        {
          Vector2 p = Vector2.Lerp(raiz, pico, .19f + k * .26f);
          p.x += lado * (.09f + .042f * Mathf.Sin(j * 3f + k * 2f + alto * 4f));
          Vector2 d = new Vector2(lado * .028f, .047f + .03f * Mathf.Sin(k + j));
          Trazo(vh, p, p + .28f*d, p+d, .007f, Alfa(Rojo, opacidad), Alfa(Fuego, opacidad));
        }
      }

      Vector2 x = Vector2.right * (lado * escala);
      Vector2 y = Vector2.up * escala;
      for (int j = 0; j < 3; j++)
      {
        Vector2 raiz = centro + x * (.025f + .043f*j) - y * (.067f + .028f*j);
        Vector2 pliegue = centro + x * (.15f + .044f*j) + y * (.055f - .061f*j);
        Vector2 punta = centro + x * (.25f + .047f*j) + y * (.25f - .103f*j);
        Pluma(vh, raiz, punta, .066f * escala, -lado * .044f * escala, a, j);
        Trazo(vh, pliegue, pliegue + x * .07f + y * .02f, punta, .008f * escala, rojo, oro);
      }

      Vector2 interior = centro + x * .021f - y * .035f;
      Vector2 iris = centro + x * .105f;
      Vector2 extremo = centro + x * .23f + y * .087f;
      Trazo(vh, interior - y * .047f, iris, extremo + x * .028f, .07f * escala, negro, negro);
      Trazo(vh, interior, iris, extremo, .034f * escala * entrada, oro, rojo);
      Trazo(vh, interior, iris, extremo - x * .04f, .018f * escala * entrada, Alfa(Luz, a), oro);
      Trazo(vh, iris - y * .027f, iris, iris + y * .032f, .01f * escala, negro, negro);
    }
    Trazo(vh, centro + Vector2.up * (.14f * escala), centro, centro - Vector2.up * (.19f * escala),
      .036f * escala, negro, rojo);
    Trazo(vh, centro + Vector2.up * (.08f * escala), centro, centro - Vector2.up * (.13f * escala),
      .014f * escala, oro, rojo);
  }

  void DibujarOrbe(VertexHelper vh, float carga, bool vuelo)
  {
    float r = .103f * (.18f + .82f * carga);
    Vector2 centro = Vector2.zero;
    float giro = tiempo * 8f;
    float luz = AccessibilitySettings.ReduceFlashes ? .54f : 1f;
    if (vuelo)
    {
      // Filamentos eléctricos, con centro corto y puntas que se estiran y se apagan.
      for (int i = -2; i <= 2; i++)
      {
        float onda = Mathf.Sin(tiempo * 21f + i * 1.8f);
        float largo = .41f - .085f * Mathf.Abs(i) + .027f * onda;
        Vector2 punta = new Vector2(-largo, .051f * i + onda * .024f);
        Vector2 lomo = new Vector2(-.13f, .038f * i + .019f * onda);
        Trazo(vh, centro, lomo, punta, .024f, Alfa(Frambuesa, .47f), Alfa(Sangre, .04f));
        Trazo(vh, centro, lomo, punta * .84f, .008f,
          Alfa(i == 0 ? NucleoRitual : Frambuesa, luz * .86f), Alfa(Rojo, .08f));
        Vector2 chispa = punta * Mathf.Lerp(.31f, .93f, Mathf.Repeat(tiempo * 4.2f + (i+2)*.21f, 1f));
        Trazo(vh, chispa, chispa + Vector2.left * .011f, chispa + Vector2.left * .028f,
          .006f, Alfa(NucleoRitual, luz * .56f), Alfa(Frambuesa, 0f));
      }
    }

    // Un núcleo compacto deja leer las tres runas rotas sin una placa oscura tapando la luz.
    Disco(vh, centro, r * 1.38f, Alfa(Frambuesa, .35f * luz), Alfa(Sangre, 0f));
    for (int i = 0; i < 3; i++)
    {
      float angulo = giro + i * Mathf.PI * 2f / 3f;
      Vector2 d = Polar(angulo);
      float radio = r * 1.34f + .24f * (1f - carga);
      Arco(vh, centro, radio, angulo, 1.48f, .018f, Alfa(Sangre,.8f), Alfa(Tinta,.24f));
      Arco(vh, centro, radio, angulo, 1.32f, .007f, Alfa(Frambuesa,.91f), Alfa(Rojo,.22f));
      Trazo(vh, d * (radio * .88f), d * radio, d * (radio + .033f), .008f,
        Alfa(NucleoRitual, .77f*luz), Alfa(Frambuesa, .4f));
    }
    Disco(vh, centro, r * .64f, Alfa(NucleoRitual,.91f*luz), Alfa(Frambuesa, .04f));
    Disco(vh, centro, r * .26f, Alfa(NucleoRitual,luz), Alfa(NucleoRitual,.72f*luz));
  }

  static void DibujarImpacto(VertexHelper vh, float t)
  {
    float avance = 1f - Mathf.Pow(1f - t, 4f);
    float a = 1f - Mathf.SmoothStep(0f, 1f, t);
    float brillo = AccessibilitySettings.ReduceFlashes ? .36f : 1f;
    float radio = .105f + .295f * avance;
    Vector2 centro = Vector2.zero;
    Disco(vh, centro, radio * 1.30f, Alfa(Frambuesa, a * brillo * .34f), Alfa(Sangre, 0f));
    for (int i = 0; i < 11; i++)
    {
      float angulo = i * 2.4f + .17f * Mathf.Cos(i * 7.8f);
      Vector2 dir = Polar(angulo);
      Vector2 lateral = Polar(angulo + 1.57f);
      float largo = .36f + .12f * Mathf.Sin(i * 4.6f) + (i % 3 == 0 ? .16f : 0f);
      Vector2 punta = dir * largo * (.26f + .74f * avance);
      Vector2 raiz = punta * (t * t);
      Vector2 lomo = Vector2.Lerp(raiz, punta, .29f) + lateral * (.026f * a * Mathf.Sin(i));
      Trazo(vh, raiz, lomo, punta, .019f * a, Alfa(Frambuesa, .62f*a), Alfa(Sangre,.10f*a));
      Trazo(vh, raiz, lomo, punta * .86f, .007f * a, Alfa(NucleoRitual, a * brillo), Alfa(Frambuesa, .26f*a));
      Vector2 chispa = punta + dir * t * (.17f + .09f * Mathf.Cos(i)) - Vector2.up * (.15f * t * t);
      Trazo(vh, chispa, chispa + dir * .018f, chispa + dir * .036f, .008f * a,
        Alfa(Frambuesa, a), Alfa(Rojo, 0f));
    }
    for (int i = 0; i < 3; i++)
    {
      float inicio = i * Mathf.PI * 2f / 3f + avance * .74f;
      Arco(vh, centro, radio, inicio, 1.34f, .016f * a, Alfa(Sangre, a), Alfa(Frambuesa, a * .55f));
      Arco(vh, centro, radio * .95f, inicio, 1.21f, .007f * a, Alfa(Frambuesa, a), Alfa(Rojo, 0f));
    }
    float golpe = Mathf.Clamp01(1f - t * 2.50f);
    Disco(vh, centro, .19f * golpe, Alfa(NucleoRitual, golpe * brillo), Alfa(Frambuesa, 0f));
    Vector2 eje = new Vector2(.26f, .10f) * golpe;
    Trazo(vh, -eje, centro, eje, .024f * golpe, Alfa(Frambuesa, golpe * brillo), Alfa(NucleoRitual, golpe * brillo));
  }
}

// Dos capas aditivas cortas; no luces de escena ni cambios a la trayectoria del proyectil.
internal sealed class LuzArcanaKaleTav : MonoBehaviour
{
  static Material aditiva;
  static readonly Color ColorHalo = new Color(.93f, .12f, .38f);
  static readonly Color ColorNucleo = new Color(1f, .87f, .94f);
  SpriteRenderer halo, nucleo;
  float tiempo, duracion, escala;
  bool impacto, vuelo;

  internal static void Crear(Vector3 posicion, Transform padre, float fuerza, float duracion, bool impacto)
  {
    var raiz=new GameObject("Descarga maldita - luz arcana");
    if(padre) raiz.transform.SetParent(padre,false);
    raiz.transform.position=posicion;
    var fx=raiz.AddComponent<LuzArcanaKaleTav>();
    fx.duracion=duracion;
    fx.impacto=impacto;
    fx.vuelo=padre!=null;
    fx.escala=VfxKit.Cas*fuerza;
    fx.halo=fx.Capa("Halo frambuesa");
    fx.nucleo=fx.Capa("Núcleo pálido");
    GulekGulVfx.AlFrente(raiz);
    fx.nucleo.sortingOrder=fx.halo.sortingOrder+1;
    fx.Pintar();
  }

  SpriteRenderer Capa(string nombre)
  {
    var hijo=new GameObject(nombre);
    hijo.transform.SetParent(transform,false);
    var sr=hijo.AddComponent<SpriteRenderer>();
    sr.sprite=BrujaMaldicionVfx.ObtenerCirculoSuave();
    if(!aditiva)
    {
      var shader=ShaderCache.Find("Legacy Shaders/Particles/Additive");
      if(shader)aditiva=new Material(shader){name="Luz aditiva Descarga Maldita"};
    }
    if(aditiva)sr.sharedMaterial=aditiva;
    return sr;
  }

  void Update()
  {
    if(BattleManager.Instance && BattleManager.Instance.PausaCombateActiva)return;
    tiempo+=Time.deltaTime;
    if(tiempo>=duracion){Destroy(gameObject);return;}
    Pintar();
  }

  void Pintar()
  {
    bool reducir=AccessibilitySettings.ReduceFlashes;
    float t=vuelo?0f:Mathf.Clamp01(tiempo/Mathf.Max(.001f,duracion));
    float intensidad=impacto?Mathf.Pow(1f-t,3f):vuelo?1f:Mathf.SmoothStep(.10f,.79f,t);
    float variacion=reducir?1f:.96f+.04f*Mathf.Sin(tiempo*24f);
    float alfa=intensidad*variacion*(reducir?.38f:1f);
    float dilatacion=(impacto?Mathf.Lerp(.72f,1.26f,t):vuelo?1f:Mathf.Lerp(.58f,1f,t))*escala;
    halo.transform.localScale=new Vector3(.43f*dilatacion,.36f*dilatacion,1f);
    nucleo.transform.localScale=new Vector3(.19f*dilatacion,.16f*dilatacion,1f);
    halo.color=new Color(ColorHalo.r,ColorHalo.g,ColorHalo.b,alfa*.55f);
    nucleo.color=new Color(ColorNucleo.r,ColorNucleo.g,ColorNucleo.b,alfa*.93f);
  }
}

/// <summary>
/// Marca visual persistente sobre una unidad maldita: circulo runico rojo tenue que gira despacio y brasas lentas.
/// Se apaga sola cuando el buff desaparece (o la unidad muere).
/// </summary>
public class MaldicionRitualFx : MonoBehaviour
{
  private const float AlphaMaximo = 0.48f;

  private Unidad unidad;
  private string nombreBuff;
  private GameObject contenedor;     // escala achatada (suelo)
  private Transform giro;            // rota dentro del contenedor
  private SpriteRenderer runa;
  private GameObject brasasGO;
  private ParticleSystem brasas;
  private float alpha;
  private float proximoChequeo;
  private bool terminando;
  private float tiempo;
  private float cas;

  public void Iniciar(Unidad objetivo, string buff)
  {
    unidad = objetivo;
    nombreBuff = buff;
    cas = GulekGulVfx.TamanoCasilla();

    contenedor = new GameObject("Maldicion_Runa");
    contenedor.transform.localScale = new Vector3(cas * 1.1f * BrujaMaldicionVfx.E, cas * 1.1f * BrujaMaldicionVfx.E * 0.46f, 1f);

    GameObject g = new GameObject("Giro");
    g.transform.SetParent(contenedor.transform, false);
    giro = g.transform;
    runa = g.AddComponent<SpriteRenderer>();
    runa.sprite = BrujaMaldicionVfx.ObtenerSpriteRuna();
    runa.sortingLayerID = 0;
    runa.sortingOrder = 4;
    runa.color = new Color(1f, 1f, 1f, 0f);

    brasasGO = new GameObject("Maldicion_Brasas");
    brasas = brasasGO.AddComponent<ParticleSystem>();
    brasas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    ParticleSystemRenderer rend = brasasGO.GetComponent<ParticleSystemRenderer>();
    rend.sharedMaterial = ObtenerMaterialBrasas();
    rend.renderMode = ParticleSystemRenderMode.Billboard;

    var main = brasas.main;
    main.playOnAwake = false;
    main.loop = true;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.05f * BrujaMaldicionVfx.E * BrujaMaldicionVfx.P, cas * 0.18f * BrujaMaldicionVfx.E * BrujaMaldicionVfx.P);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.025f * BrujaMaldicionVfx.E * BrujaMaldicionVfx.P, cas * 0.06f * BrujaMaldicionVfx.E * BrujaMaldicionVfx.P);
    main.startColor = new ParticleSystem.MinMaxGradient(BrujaMaldicionVfx.Brillo, BrujaMaldicionVfx.Brasa);
    main.gravityModifier = -0.12f;
    main.maxParticles = 30;

    var emision = brasas.emission;
    emision.enabled = true;
    emision.rateOverTime = 5f * BrujaMaldicionVfx.P;

    var shape = brasas.shape;
    shape.enabled = true;
    shape.shapeType = ParticleSystemShapeType.Circle;
    shape.radius = cas * 0.3f * BrujaMaldicionVfx.E;

    GulekGulVfx.AplicarGradiente(brasas, BrujaMaldicionVfx.Brasa, 0.7f, 0.2f);
    brasas.Play();

    RenderOrderHelper.ForzarProyectilAlFrente(brasasGO);
    Colocar();
  }

  public void Reiniciar(string buff)
  {
    nombreBuff = buff;
    terminando = false;
  }

  private Vector3 PosicionPies()
  {
    if (unidad == null) { return transform.position; }
    if (unidad.bGrande || unidad.CasillaPosicion == null) { return unidad.transform.position; }
    return unidad.CasillaPosicion.transform.position;
  }

  private void Colocar()
  {
    Vector3 pies = PosicionPies() + new Vector3(0f, cas * 0.02f, 0f);
    if (contenedor != null) { contenedor.transform.position = pies; }
    if (brasasGO != null) { brasasGO.transform.position = pies; }
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }

    tiempo += Time.deltaTime;

    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (!unidad.TieneBuffNombre(nombreBuff) || unidad.HP_actual <= 0f)
      {
        terminando = true;
      }
    }

    float objetivoAlpha = terminando ? 0f : AlphaMaximo;
    alpha = Mathf.MoveTowards(alpha, objetivoAlpha, Time.deltaTime * 1.2f);

    float pulso = 0.85f + 0.15f * Mathf.Sin(tiempo * 2.2f);
    if (runa != null) { runa.color = new Color(1f, 1f, 1f, alpha * pulso); }
    if (giro != null) { giro.localRotation = Quaternion.Euler(0f, 0f, -tiempo * 14f); }

    if (brasas != null)
    {
      var emision = brasas.emission;
      emision.rateOverTime = terminando ? 0f : 5f * BrujaMaldicionVfx.P;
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
    if (brasasGO != null) { Destroy(brasasGO, 1.5f); }
  }

  private static Material materialBrasas;

  private static Material ObtenerMaterialBrasas()
  {
    if (materialBrasas != null) { return materialBrasas; }

    Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
    if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
    if (shader == null) { return null; }

    materialBrasas = new Material(shader) { name = "BrujaMaldicion_Brasas" };
    if (materialBrasas.HasProperty("_MainTex")) { materialBrasas.mainTexture = BrujaMaldicionVfx.ObtenerCirculoSuave().texture; }
    if (materialBrasas.HasProperty("_Color")) { materialBrasas.color = Color.white; }
    return materialBrasas;
  }
}
