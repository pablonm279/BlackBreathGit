using UnityEngine;

/// <summary>Barrido horizontal y destello local de Corte Horizontal.</summary>
public static class CorteHorizontalVFX
{
  private static Sprite arcoGrueso;
  private static Sprite arcoFino;

  public static void Tajo(Unidad atacante, Casilla centro)
  {
    if (atacante == null || atacante.CasillaPosicion == null || centro == null) return;

    Casilla anterior = CorteHorizontal.ObtenerCasillaDelTajo(centro, -1);
    Casilla siguiente = CorteHorizontal.ObtenerCasillaDelTajo(centro, 1);
    if (anterior == null && siguiente == null) return;

    Vector3 posicion = centro.transform.position;
    Vector3 haciaAnterior = anterior != null
      ? Vector3.ProjectOnPlane(anterior.transform.position - posicion, Vector3.up) : Vector3.zero;
    Vector3 haciaSiguiente = siguiente != null
      ? Vector3.ProjectOnPlane(siguiente.transform.position - posicion, Vector3.up) : Vector3.zero;
    Vector3 ejeLateral = (haciaSiguiente - haciaAnterior).normalized;
    Vector3 frente = Vector3.ProjectOnPlane(posicion - atacante.CasillaPosicion.transform.position, Vector3.up);
    frente = Vector3.ProjectOnPlane(frente, ejeLateral).normalized;

    Vector3 inicio = anterior != null ? haciaAnterior * 1.38f : -haciaSiguiente * 0.38f;
    Vector3 fin = siguiente != null ? haciaSiguiente * 1.38f : -haciaAnterior * 0.38f;
    if (Vector3.Dot(ejeLateral, Vector3.Cross(Vector3.up, frente)) < 0f)
    {
      (inicio, fin) = (fin, inicio);
    }

    float casilla = GulekGulVfx.TamanoCasilla();
    GameObject raiz = new GameObject("VFX_CorteHorizontalTajo");
    raiz.transform.position = posicion + Vector3.up * casilla * 0.36f;
    raiz.AddComponent<CorteHorizontalTajoFx>().Iniciar(inicio, fin, frente, casilla);
    LevantarPolvo(posicion, inicio, fin, casilla);
    GulekGulVfx.SacudirCamara(0.19f, 0.11f);
  }

  private static void LevantarPolvo(Vector3 centro, Vector3 inicio, Vector3 fin, float casilla)
  {
    Vector3 recorrido = fin - inicio;
    if (recorrido.sqrMagnitude <= 0.0001f) return;

    Vector3 posicion = centro + (inicio + fin) * 0.5f + Vector3.up * (casilla * 0.04f);
    GameObject raiz = GulekGulVfx.CrearRaiz("CorteHorizontal_Polvo", posicion, 0.9f);
    raiz.transform.rotation = Quaternion.LookRotation(recorrido, Vector3.up);
    ParticleSystem polvo = GulekGulVfx.CrearSistema(raiz.transform, "PolvoRaso", 0.35f, 16);

    var main = polvo.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.27f, 0.46f);
    main.startSpeed = 0f;
    main.startSize = new ParticleSystem.MinMaxCurve(casilla * 0.12f, casilla * 0.26f);
    main.startColor = Color.white;

    var forma = polvo.shape;
    forma.shapeType = ParticleSystemShapeType.Box;
    forma.scale = new Vector3(casilla * 0.27f, casilla * 0.025f, recorrido.magnitude * 0.83f);

    var deriva = polvo.velocityOverLifetime;
    deriva.enabled = true;
    deriva.space = ParticleSystemSimulationSpace.Local;
    deriva.x = new ParticleSystem.MinMaxCurve(-casilla * 0.18f, casilla * 0.18f);
    deriva.y = new ParticleSystem.MinMaxCurve(casilla * 0.06f, casilla * 0.22f);
    deriva.z = new ParticleSystem.MinMaxCurve(casilla * 0.18f, casilla * 0.48f);
    GulekGulVfx.AplicarGradiente(polvo, new Color(0.72f, 0.69f, 0.63f), 0.38f, 0.14f);
    polvo.Play();
    polvo.Emit(13);
  }

  /// <summary>Destello de corte corto y chispas sobre un afectado.</summary>
  public static void Impacto(Unidad unidad, bool critico = false)
  {
    if (unidad == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    float esc = unidad.bGrande ? 1.5f : 1f;
    float k = critico ? 1.3f : 1f;
    Vector3 pecho = PosturaDefensivaVFX.PosicionPies(unidad) + new Vector3(0f, cas * 0.45f * esc, 0f);

    GameObject raiz = GulekGulVfx.CrearRaiz("CorteHorizontal_Impacto", pecho, 1.4f);
    float angulo = 10f * PosturaDefensivaVFX.DireccionFrente(unidad);
    CrearLinea(raiz.transform, "Tajo", PosturaDefensivaVFX.Blanco, 0.2f * cas * esc, 0.85f * cas * esc * k, 0.07f, 0.2f, 0f, 0.7f, angulo);
    CrearLinea(raiz.transform, "Estela", PosturaDefensivaVFX.Cian, 0.2f * cas * esc, 1.0f * cas * esc * k, 0.10f, 0.28f, 0.025f, 0.32f, angulo);
    if (critico)
      CrearLinea(raiz.transform, "Reflejo", GritoMotivadorVFX.Dorado, .08f*cas*esc, .63f*cas*esc, .044f, .15f, .065f, .72f, angulo-18f);

    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Chispas", 0.3f, 12);
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.4f, cas * 1.1f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f * esc, cas * 0.045f * esc);
    main.startColor = new ParticleSystem.MinMaxGradient(PosturaDefensivaVFX.Blanco, PosturaDefensivaVFX.Cian);
    main.gravityModifier = 0.6f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = cas * 0.08f * esc;
    GulekGulVfx.AplicarGradiente(ps, PosturaDefensivaVFX.Cian, 0.8f, 0.1f);
    ps.Play();
    ps.Emit(Mathf.RoundToInt(4 * k));

    GulekGulVfx.AlFrente(raiz);
  }

  /// <summary>Linea suave estirada (reutiliza el animador de anillo con un sprite suave achatado).</summary>
  internal static void CrearLinea(Transform padre, string nombre, Color color, float largoInicial, float largoFinal,
    float grosor, float duracion, float retraso, float alpha, float rotacion)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(padre, false);
    go.transform.localEulerAngles = new Vector3(0f, 0f, rotacion);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    go.AddComponent<GritoAnilloFx>().Configurar(sr, largoInicial, largoFinal, grosor, duracion, retraso, alpha);
  }

  /// <summary>Media luna que abulta hacia +X; la punta se afina en ambos extremos.</summary>
  public static Sprite ObtenerArco(bool fino)
  {
    if (fino && arcoFino != null) { return arcoFino; }
    if (!fino && arcoGrueso != null) { return arcoGrueso; }

    const int ancho = 96;
    const int alto = 192;
    float espesor = fino ? 0.2f : 0.5f;
    Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false, true)
    {
      name = fino ? "CorteHorizontal_ArcoFino" : "CorteHorizontal_ArcoGrueso",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    const float centroX = -0.6f;
    const float radioX = 1.6f;
    for (int y = 0; y < alto; y++)
    {
      for (int x = 0; x < ancho; x++)
      {
        float nx = x / (ancho - 1f) * 2f - 1f;
        float ny = y / (alto - 1f) * 2f - 1f;
        float rExt = Mathf.Sqrt(Mathf.Pow((nx - centroX) / radioX, 2f) + ny * ny);
        float rInt = Mathf.Sqrt(Mathf.Pow((nx - (centroX - espesor)) / radioX, 2f) + ny * ny);
        float exterior = Mathf.Clamp01((1f - rExt) / 0.05f);
        float interior = Mathf.Clamp01((rInt - 1f) / 0.05f);
        float a = exterior * interior;
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
      }
    }

    tex.Apply(false, false);
    Sprite sprite = Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), alto);
    if (fino) { arcoFino = sprite; } else { arcoGrueso = sprite; }
    return sprite;
  }
}

public class CorteHorizontalTajoFx : MonoBehaviour
{
  private const int Segmentos = 36;
  private const float Duracion = 0.34f;
  private static readonly float[] Seccion = { -1.12f, -0.67f, -0.23f, 0.10f, 0.28f, 0.46f };
  private static readonly Color[] Tonos =
  {
    new Color(0.25f, 0.57f, 0.78f, 0f),
    new Color(0.35f, 0.72f, 0.92f, 0.28f),
    new Color(0.64f, 0.89f, 1f, 0.73f),
    new Color(1f, 1f, 1f, 1f),
    new Color(0.80f, 0.95f, 1f, 0.70f),
    new Color(0.55f, 0.82f, 1f, 0f)
  };

  private static Material material;
  private Mesh malla;
  private Color[] colores;
  private float tiempo;

  public void Iniciar(Vector3 inicio, Vector3 fin, Vector3 frente, float casilla)
  {
    if (material == null)
    {
      Shader shader = ShaderCache.Find("Sprites/Default");
      if (shader == null)
      {
        Destroy(gameObject);
        return;
      }

      material = new Material(shader) { name = "CorteHorizontal_Filo" };
    }

    int ancho = Seccion.Length;
    Vector3[] vertices = new Vector3[(Segmentos + 1) * ancho];
    int[] indices = new int[Segmentos * (ancho - 1) * 6];
    colores = new Color[vertices.Length];
    int indice = 0;
    for (int i = 0; i <= Segmentos; i++)
    {
      float t = i / (float)Segmentos;
      float distanciaAlCentro = 2f * t - 1f;
      Vector3 punto = distanciaAlCentro < 0f ? -distanciaAlCentro * inicio : distanciaAlCentro * fin;
      punto -= frente * (casilla * 0.48f * distanciaAlCentro * distanciaAlCentro);
      float grosor = casilla * 0.41f * Mathf.Sin(t * Mathf.PI);
      for (int j = 0; j < ancho; j++)
      {
        int vertice = i * ancho + j;
        vertices[vertice] = punto + frente * (Seccion[j] * grosor);
        if (i == Segmentos || j == ancho - 1) continue;
        indices[indice++] = vertice;
        indices[indice++] = vertice + ancho;
        indices[indice++] = vertice + 1;
        indices[indice++] = vertice + 1;
        indices[indice++] = vertice + ancho;
        indices[indice++] = vertice + ancho + 1;
      }
    }

    malla = new Mesh { name = "CorteHorizontal_Barrido" };
    malla.MarkDynamic();
    malla.vertices = vertices;
    malla.triangles = indices;
    gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
    gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    GulekGulVfx.AlFrente(gameObject);
    Dibujar(0f);
  }

  private void Update()
  {
    if (malla == null || (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva)) return;

    tiempo += Time.deltaTime;
    if (tiempo >= Duracion)
    {
      Destroy(gameObject);
      return;
    }

    Dibujar(tiempo / Duracion);
  }

  private void Dibujar(float progreso)
  {
    float punta = Mathf.Lerp(0.24f, 1.14f, Mathf.Sin(Mathf.Clamp01(progreso / 0.58f) * Mathf.PI * 0.5f));
    float desvanecido = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 1f, progreso));
    for (int i = 0; i <= Segmentos; i++)
    {
      float t = i / (float)Segmentos;
      float distancia = punta - t;
      float entrada = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.12f, distancia));
      float estela = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 1.13f, distancia));
      float alpha = entrada * estela * desvanecido;
      float destello = Mathf.Clamp01(1f - Mathf.Abs(distancia - 0.14f) * 4f);
      for (int j = 0; j < Tonos.Length; j++)
      {
        Color color = Color.Lerp(Tonos[j], Color.white, destello * 0.45f);
        color.a = Tonos[j].a * alpha;
        colores[i * Tonos.Length + j] = color;
      }
    }
    malla.colors = colores;
  }

  private void OnDestroy()
  {
    if (malla != null) Destroy(malla);
  }
}
