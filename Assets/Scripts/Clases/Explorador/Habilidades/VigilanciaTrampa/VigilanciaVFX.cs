using UnityEngine;

/// <summary>
/// VFX procedurales de Vigilancia (Explorador): marca sutil y animada en cada casilla vigilada,
/// destello de revelado al colocarla y pose de ataque sostenida mientras la vigilancia siga disponible.
/// </summary>
public static class VigilanciaVFX
{
  public static readonly Color Ambar = new Color(1f, 0.78f, 0.45f);
  public static readonly Color Carmesi = new Color(0.78f, 0.26f, 0.2f);
  public static readonly Color Brillo = new Color(1f, 0.93f, 0.8f);

  private static Sprite spritePlaca;

  /// <summary>
  /// Placa de casilla: rectangulo redondeado con relleno suave que se intensifica hacia el borde
  /// y una linea fina interior. Se usa tendida sobre el suelo y escalada a la huella de la casilla.
  /// </summary>
  public static Sprite ObtenerSpritePlaca()
  {
    if (spritePlaca != null) { return spritePlaca; }

    const int size = 128;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "Vigilancia_Placa",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    const float radio = 0.24f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float px = x / (size - 1f) * 2f - 1f;
        float py = y / (size - 1f) * 2f - 1f;
        float qx = Mathf.Abs(px) - (1f - radio);
        float qy = Mathf.Abs(py) - (1f - radio);
        float distancia = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
          + Mathf.Min(Mathf.Max(qx, qy), 0f) - radio;

        float dentro = Mathf.Clamp01(-distancia / 0.025f);
        float relleno = Mathf.Lerp(0.10f, 0.26f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distancia + 0.5f) / 0.5f)));
        float linea = Mathf.Exp(-Mathf.Pow(distancia + 0.085f, 2f) / 0.0011f) * 0.8f;
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(relleno + linea) * dentro));
      }
    }

    tex.Apply(false, false);
    spritePlaca = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spritePlaca;
  }

  /// <summary>Reemplaza la losa del prefab por una placa mas fina con glow suave en el ojo.</summary>
  public static void AplicarMarca(GameObject modelo, Casilla casilla, float retardoAparicion)
  {
    if (modelo == null) { return; }
    modelo.AddComponent<VigilanciaMarcaFx>().Iniciar(casilla, retardoAparicion);
  }

  /// <summary>Huella de una casilla sobre el suelo: ancho entre columnas y largo entre filas.</summary>
  public static Vector2 ObtenerHuella(Casilla casilla)
  {
    float cas = GulekGulVfx.TamanoCasilla();
    Vector2 huella = new Vector2(cas, cas * 0.88f);

    BattleManager bm = BattleManager.Instance;
    if (casilla == null || bm == null || bm.lCasillasTotal == null) { return huella; }

    foreach (Casilla c in bm.lCasillasTotal)
    {
      if (c == null || c == casilla || c.lado != casilla.lado) { continue; }
      if (c.posX == casilla.posX && Mathf.Abs(c.posY - casilla.posY) == 1)
      {
        float d = Vector3.Distance(c.transform.position, casilla.transform.position);
        if (d > 0.05f) { huella.y = d; }
      }
    }

    return huella;
  }

  /// <summary>Revelado leve: un anillo plano se expande sobre la casilla y unas motas suben.</summary>
  public static void Revelar(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    float cas = GulekGulVfx.TamanoCasilla();
    Vector3 pos = casilla.transform.position + new Vector3(0f, cas * 0.02f, 0f);

    GameObject plano = new GameObject("Vigilancia_Revelado");
    plano.transform.position = pos;
    plano.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // tendido sobre el suelo
    SpriteRenderer sr = new GameObject("Anillo").AddComponent<SpriteRenderer>();
    sr.transform.SetParent(plano.transform, false);
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteAnillo();
    sr.sortingLayerID = 0;
    sr.sortingOrder = 4;
    sr.color = new Color(Ambar.r, Ambar.g, Ambar.b, 0f);
    sr.gameObject.AddComponent<GritoAnilloFx>().Configurar(sr, 0.35f * cas, 0.95f * cas, 1f, 0.55f, retraso, 0.28f);
    Object.Destroy(plano, retraso + 1.2f);

    GulekGulRetardador.Ejecutar(retraso, () =>
    {
      GameObject raiz = GulekGulVfx.CrearRaiz("Vigilancia_Motas", pos, 1.6f);
      ParticleSystem ps = GulekGulVfx.CrearSistema(raiz.transform, "Motas", 0.3f, 8);
      var main = ps.main;
      main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
      main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.1f, cas * 0.3f);
      main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.04f);
      main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Ambar);
      main.gravityModifier = -0.1f;
      var forma = ps.shape;
      forma.shapeType = ParticleSystemShapeType.Circle;
      forma.radius = cas * 0.25f;
      forma.rotation = new Vector3(90f, 0f, 0f);
      GulekGulVfx.AplicarGradiente(ps, Ambar, 0.55f, 0.2f);
      ps.Play();
      ps.Emit(3);
      GulekGulVfx.AlFrente(raiz);
    });
  }
}

/// <summary>
/// Marca visual de una casilla vigilada: placa fina y translucida con borde interior, y un glow suave
/// que respira detras del ojo. Vive en el modelo de la trampa y se limpia sola cuando la trampa se destruye.
/// </summary>
public class VigilanciaMarcaFx : MonoBehaviour
{
  private const float AlphaPlaca = 0.42f;
  private const float AlphaGlow = 0.34f;
  private const float DuracionAparicion = 0.45f;

  private GameObject raiz;
  private SpriteRenderer placa;
  private SpriteRenderer glow;
  private UnityEngine.UI.Image icono;
  private float retardo;
  private float tiempo;
  private float fase;

  public void Iniciar(Casilla casilla, float retardoAparicion)
  {
    retardo = Mathf.Max(0f, retardoAparicion);
    fase = Random.Range(0f, Mathf.PI * 2f);

    // La losa solida del prefab se reemplaza por la placa procedural.
    MeshRenderer losa = GetComponent<MeshRenderer>();
    if (losa != null) { losa.enabled = false; }

    // El ojo trae un pulso fuerte propio: lo reemplaza el glow suave de aqui.
    icono = GetComponentInChildren<UnityEngine.UI.Image>(true);
    if (icono != null)
    {
      UIGlowPulse pulsoViejo = icono.GetComponent<UIGlowPulse>();
      if (pulsoViejo != null) { pulsoViejo.enabled = false; }
      icono.color = new Color(1f, 1f, 1f, 0f);
    }

    Vector2 huella = VigilanciaVFX.ObtenerHuella(casilla);
    raiz = new GameObject("Vigilancia_Casilla");
    raiz.transform.position = transform.position + new Vector3(0f, 0.01f, 0f);
    raiz.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // tendida sobre el suelo

    placa = CrearSprite("Placa", VigilanciaVFX.ObtenerSpritePlaca(), VigilanciaVFX.Carmesi, 2);
    // Un poco mas chica que la casilla para que las placas contiguas no se pisen.
    placa.transform.localScale = new Vector3(huella.x * 0.84f, huella.y * 0.84f, 1f);

    glow = CrearSprite("GlowOjo", PosturaDefensivaVFX.ObtenerSpriteSuave(), VigilanciaVFX.Ambar, 3);
    glow.transform.localScale = new Vector3(huella.x * 0.62f, huella.y * 0.52f, 1f);
  }

  private SpriteRenderer CrearSprite(string nombre, Sprite sprite, Color color, int orden)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(raiz.transform, false);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.sortingLayerID = 0;
    sr.sortingOrder = orden;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    return sr;
  }

  private void Update()
  {
    if (raiz == null) { return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    tiempo += Time.deltaTime;
    float aparicion = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tiempo - retardo) / DuracionAparicion));

    // Respiracion lenta (unos 4 s por ciclo): la placa casi no cambia, el glow del ojo late un poco mas.
    float latido = 0.5f + 0.5f * Mathf.Sin(tiempo * 1.55f + fase);

    Color cp = VigilanciaVFX.Carmesi;
    placa.color = new Color(cp.r, cp.g, cp.b, AlphaPlaca * Mathf.Lerp(0.85f, 1f, latido) * aparicion);

    Color cg = VigilanciaVFX.Ambar;
    glow.color = new Color(cg.r, cg.g, cg.b, AlphaGlow * Mathf.Lerp(0.35f, 1f, latido) * aparicion);

    if (icono != null)
    {
      // El ojo se aviva apenas junto con el glow.
      Color tinte = Color.Lerp(Color.white, VigilanciaVFX.Brillo, 0.5f * latido);
      icono.color = new Color(tinte.r, tinte.g, tinte.b, Mathf.Lerp(0.5f, 0.74f, latido) * aparicion);
    }
  }

  private void OnDestroy()
  {
    if (raiz != null) { Destroy(raiz); }
  }
}

/// <summary>
/// Mantiene la pose de habilidad del Explorador mientras Vigilancia siga disponible
/// (con disparos restantes y alguna casilla vigilada) y la libera al dejar de estarlo.
/// </summary>
public class VigilanciaPoseFx : MonoBehaviour
{
  private const float GraciaLiberacion = 0.8f;

  private Unidad unidad;
  private Vigilancia vigilancia;
  private float proximoChequeo;
  private UnidadPoseController pose;
  private float sinDisponibilidad;

  public static void Mantener(Unidad explorador)
  {
    if (explorador == null) { return; }

    VigilanciaPoseFx existente = explorador.GetComponent<VigilanciaPoseFx>();
    if (existente == null)
    {
      existente = explorador.gameObject.AddComponent<VigilanciaPoseFx>();
    }
    existente.Iniciar(explorador);
  }

  private void Iniciar(Unidad explorador)
  {
    unidad = explorador;
    vigilancia = explorador.GetComponent<Vigilancia>();
    pose = explorador.GetComponent<UnidadPoseController>();
    sinDisponibilidad = 0f;
    if (pose != null) { pose.EnterSkillPoseHold(); }
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }
    if (Time.time < proximoChequeo) { return; }
    proximoChequeo = Time.time + 0.2f;

    if (Disponible())
    {
      sinDisponibilidad = 0f;
      return;
    }

    // Pequena gracia para no cortar la pose en pleno ultimo disparo.
    sinDisponibilidad += 0.2f;
    if (sinDisponibilidad >= GraciaLiberacion)
    {
      if (pose != null) { pose.ExitPoseHold(); }
      Destroy(this);
    }
  }

  private bool Disponible()
  {
    if (unidad.HP_actual <= 0f || vigilancia == null || vigilancia.disparosEsteTurno <= 0) { return false; }

    BattleManager bm = BattleManager.Instance;
    if (bm == null || bm.lCasillasTotal == null) { return false; }

    foreach (Casilla c in bm.lCasillasTotal)
    {
      if (c == null) { continue; }
      VigilanciaTrampa trampa = c.GetComponent<VigilanciaTrampa>();
      if (trampa != null && trampa.unidadCreadora == unidad) { return true; }
    }

    return false;
  }
}
