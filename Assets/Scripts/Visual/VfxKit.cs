using UnityEngine;

/// <summary>
/// Herramientas comunes para los VFX procedurales de habilidades: anillos, destellos, columnas de luz,
/// particulas y lineas. Todo escala con el tamano de casilla, respeta la pausa de combate y se limpia solo.
/// </summary>
public static class VfxKit
{
  public static float Cas { get { return GulekGulVfx.TamanoCasilla(); } }

  // ------------------------------------------------------------------ posiciones

  public static Vector3 Pies(Unidad u)
  {
    return u != null ? PosturaDefensivaVFX.PosicionPies(u) : Vector3.zero;
  }

  public static float Esc(Unidad u)
  {
    return u != null && u.bGrande ? 1.5f : 1f;
  }

  /// <summary>Punto a una fraccion de casilla sobre los pies (0,5 = pecho).</summary>
  public static Vector3 Pecho(Unidad u, float fraccion = 0.5f)
  {
    var secuencia = SecuenciaNPC.De(u);
    if (secuencia != null) return secuencia.PuntoIlustrado(fraccion);
    return Pies(u) + new Vector3(0f, Cas * fraccion * Esc(u), 0f);
  }

  public static Vector3 PuntoSalida(Unidad u)
  {
    if (u != null && u.puntoSaliente != null) { return u.puntoSaliente.position; }
    return Pecho(u, 0.55f);
  }

  public static Vector3 PuntoEntrada(Unidad u)
  {
    if (u != null && u.puntoEntrante != null) { return u.puntoEntrante.position; }
    return Pecho(u, 0.5f);
  }

  /// <summary>+1 si los enemigos de la unidad estan a su derecha, -1 si a su izquierda.</summary>
  public static float Frente(Unidad u)
  {
    return PosturaDefensivaVFX.DireccionFrente(u);
  }

  // ------------------------------------------------------------------ sprites animados

  private static Sprite spriteLinea;

  /// <summary>Trazo de corte: nucleo nitido que se afina hacia las puntas, con borde suave.</summary>
  public static Sprite ObtenerSpriteLinea()
  {
    if (spriteLinea != null) { return spriteLinea; }

    const int ancho = 128;
    const int alto = 16;
    Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false, true)
    {
      name = "Vfx_Linea",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    for (int y = 0; y < alto; y++)
    {
      for (int x = 0; x < ancho; x++)
      {
        float u = x / (ancho - 1f) * 2f - 1f;
        float v = y / (alto - 1f) * 2f - 1f;
        float punta = Mathf.Pow(Mathf.Clamp01(1f - u * u), 0.7f);
        float cuerpo = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 2.2f);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, punta * cuerpo));
      }
    }

    tex.Apply(false, false);
    spriteLinea = Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), ancho);
    return spriteLinea;
  }

  private static SpriteRenderer CrearSprite(Transform padre, string nombre, Sprite sprite, Color color, int orden)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(padre, false);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.sortingLayerID = 0;
    sr.sortingOrder = orden;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    return sr;
  }

  /// <summary>Anillo plano sobre el suelo que se expande (o se contrae si d1 menor que d0). Diametros en casillas.</summary>
  public static void AnilloSuelo(Vector3 pies, Color color, float d0, float d1, float duracion, float alpha, float retraso = 0f)
  {
    float cas = Cas;
    GameObject raiz = new GameObject("Vfx_AnilloSuelo");
    raiz.transform.position = pies + new Vector3(0f, cas * 0.02f, 0f);
    raiz.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    SpriteRenderer sr = CrearSprite(raiz.transform, "Anillo", PosturaDefensivaVFX.ObtenerSpriteAnillo(), color, 4);
    // Elipse achatada: se ve como circulo sobre el suelo por la perspectiva.
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, d0 * cas, d1 * cas, 1f, duracion, retraso, alpha);
    Object.Destroy(raiz, retraso + duracion + 0.6f);
  }

  /// <summary>Anillo de cara a la camara (onda de aire, pulso).</summary>
  public static void AnilloVertical(Vector3 centro, Color color, float d0, float d1, float duracion, float alpha, float retraso = 0f)
  {
    float cas = Cas;
    GameObject raiz = new GameObject("Vfx_AnilloVertical");
    raiz.transform.position = centro;
    SpriteRenderer sr = CrearSprite(raiz.transform, "Anillo", PosturaDefensivaVFX.ObtenerSpriteAnillo(), color, 0);
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, d0 * cas, d1 * cas, 1f, duracion, retraso, alpha);
    GulekGulVfx.AlFrente(raiz);
    Object.Destroy(raiz, retraso + duracion + 0.6f);
  }

  /// <summary>Destello suave (luz) que crece y se apaga.</summary>
  public static void Destello(Vector3 centro, Color color, float d0, float d1, float duracion, float alpha, float retraso = 0f, float alargado = 1f)
  {
    float cas = Cas;
    GameObject raiz = new GameObject("Vfx_Destello");
    raiz.transform.position = centro;
    SpriteRenderer sr = CrearSprite(raiz.transform, "Luz", PosturaDefensivaVFX.ObtenerSpriteSuave(), color, 0);
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, d0 * cas, d1 * cas, alargado, duracion, retraso, alpha);
    GulekGulVfx.AlFrente(raiz);
    Object.Destroy(raiz, retraso + duracion + 0.6f);
  }

  /// <summary>Columna suave de luz o sombra desde los pies hacia arriba.</summary>
  public static void Columna(Vector3 pies, Color color, float ancho, float alto, float duracion, float alpha, float retraso = 0f)
  {
    float cas = Cas;
    GameObject raiz = new GameObject("Vfx_Columna");
    raiz.transform.position = pies + new Vector3(0f, cas * alto * 0.5f, 0f);
    SpriteRenderer sr = CrearSprite(raiz.transform, "Columna", PosturaDefensivaVFX.ObtenerSpriteSuave(), color, 0);
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, ancho * cas, ancho * cas * 1.15f, alto / Mathf.Max(0.01f, ancho), duracion, retraso, alpha);
    GulekGulVfx.AlFrente(raiz);
    Object.Destroy(raiz, retraso + duracion + 0.6f);
  }

  /// <summary>Linea suave estirada entre dos puntos (rayo, estela, corte).</summary>
  public static void Linea(Vector3 desde, Vector3 hasta, Color color, float grosor, float duracion, float alpha, float retraso = 0f)
  {
    float cas = Cas;
    Vector3 delta = hasta - desde;
    if (delta.sqrMagnitude < 0.0001f) { return; }

    GameObject raiz = new GameObject("Vfx_Linea");
    raiz.transform.position = (desde + hasta) * 0.5f;
    float angulo = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
    raiz.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
    SpriteRenderer sr = CrearSprite(raiz.transform, "Linea", ObtenerSpriteLinea(), color, 0);
    float largo = delta.magnitude;
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, largo * 0.4f, largo, grosor * cas / Mathf.Max(0.01f, largo), duracion, retraso, alpha);
    GulekGulVfx.AlFrente(raiz);
    Object.Destroy(raiz, retraso + duracion + 0.6f);
  }

  // ------------------------------------------------------------------ particulas

  public class Particulas
  {
    public ParticleSystemShapeType forma = ParticleSystemShapeType.Sphere;
    public float radio = 0.2f;            // casillas
    public bool horizontal;               // circulo tendido en el suelo
    public float velMin = 0.2f;           // casillas/seg (negativo = converge)
    public float velMax = 0.6f;
    public float tamMin = 0.02f;          // casillas
    public float tamMax = 0.05f;
    public float vidaMin = 0.4f;
    public float vidaMax = 0.8f;
    public float gravedad;                // positivo cae, negativo sube
    public float alphaPico = 0.7f;
    public float picoEn = 0.2f;
    public float ascenso;                 // velocidad vertical extra (casillas/seg)
    public bool alFrente = true;
  }

  /// <summary>Rafaga de particulas en un punto. Se limpia sola.</summary>
  public static void Rafaga(Vector3 centro, Color a, Color b, int cantidad, Particulas o, float retraso = 0f)
  {
    if (o == null) { o = new Particulas(); }
    GulekGulRetardador.Ejecutar(Mathf.Max(0.001f, retraso), () => EmitirRafaga(centro, a, b, cantidad, o));
  }

  private static void EmitirRafaga(Vector3 centro, Color a, Color b, int cantidad, Particulas o)
  {
    float cas = Cas;
    GameObject raiz = GulekGulVfx.CrearRaiz("Vfx_Rafaga", centro, 2.4f);
    ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Particulas", 0.3f, Mathf.Max(8, cantidad + 4));
    var main = ps.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(o.vidaMin, o.vidaMax);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * o.velMin, cas * o.velMax);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * o.tamMin, cas * o.tamMax);
    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
    main.startColor = new ParticleSystem.MinMaxGradient(a, b);
    main.gravityModifier = o.gravedad;
    var forma = ps.shape;
    forma.shapeType = o.forma;
    forma.radius = cas * o.radio;
    if (o.horizontal) { forma.rotation = new Vector3(90f, 0f, 0f); }
    if (Mathf.Abs(o.ascenso) > 0.0001f)
    {
      var vel = ps.velocityOverLifetime;
      vel.enabled = true;
      vel.space = ParticleSystemSimulationSpace.World;
      vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
      vel.y = new ParticleSystem.MinMaxCurve(cas * o.ascenso * 0.6f, cas * o.ascenso);
      vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }
    GulekGulVfx.AplicarGradiente(ps, a, o.alphaPico, o.picoEn);
    ps.Play();
    ps.Emit(cantidad);
    if (o.alFrente) { GulekGulVfx.AlFrente(raiz); }
  }

  /// <summary>Humo o niebla suave: particulas grandes y tenues.</summary>
  public static void Humo(Vector3 centro, Color color, int cantidad, float radio, float tamMin, float tamMax, float alpha, float ascenso = 0.12f, float retraso = 0f)
  {
    Particulas o = new Particulas
    {
      radio = radio,
      velMin = 0.03f,
      velMax = 0.12f,
      tamMin = tamMin,
      tamMax = tamMax,
      vidaMin = 0.8f,
      vidaMax = 1.4f,
      alphaPico = alpha,
      picoEn = 0.25f,
      ascenso = ascenso
    };
    Rafaga(centro, color, Color.Lerp(color, Color.black, 0.3f), cantidad, o, retraso);
  }
}

/// <summary>Mantiene un objeto con rotacion fija en el mundo aunque su padre gire (brillos que no deben girar con el proyectil).</summary>
public class MantenerRotacionMundo : MonoBehaviour
{
  private void LateUpdate()
  {
    transform.rotation = Quaternion.identity;
  }
}
