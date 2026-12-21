using UnityEngine;

/// <summary>Exhalacion de la calavera, almas en vuelo e implosion de condena. Sin azar de combate.</summary>
public sealed class CondenaBosqueFx : MonoBehaviour
{
  static readonly Color Ectoplasma = new Color(.41f, .81f, .86f);
  static readonly Color Luz = new Color(.83f, .89f, .98f);
  static readonly Color Velo = new Color(.25f, .12f, .43f);
  const int Tramos = 32;
  const float VidaImpacto = 1.05f;
  static Material materialVaho;

  sealed class Jiron
  {
    public LineRenderer halo, hilo;
    public readonly Vector3[] puntos = new Vector3[Tramos];
    public float fase;
  }

  Unidad emisor, objetivo;
  Vector3 origen, destino, derecha, arriba, profundidad;
  Quaternion caraCamara;
  Jiron[] jirones;
  SpriteRenderer aura, alma, onda, ojoIzq, ojoDer, boca;
  SpriteRenderer[] motas;
  LineRenderer sello;
  readonly Vector3[] puntosSello = new Vector3[Tramos];
  float cas, escala, reloj, llegada, inicioVuelo, postImpacto;
  bool esCarga, salio, resuelto, condenado;

  public static CondenaBosqueFx Preparar(Unidad emisor, Unidad victima, float demora)
  {
    if (emisor == null || victima == null) return null;
    var fx = CrearEfecto(emisor, victima);
    fx.llegada = Mathf.Max(.05f, demora);
    fx.inicioVuelo = Mathf.Max(0f, fx.llegada - .29f);
    fx.CrearElementos();
    fx.Dibujar();
    return fx;
  }

  public static void Cargar(Unidad emisor)
  {
    if (emisor == null) return;
    var fx = CrearEfecto(emisor, emisor);
    fx.esCarga = true;
    fx.CrearElementos();
    fx.Dibujar();
  }

  static CondenaBosqueFx CrearEfecto(Unidad emisor, Unidad victima)
  {
    var go = new GameObject("Vfx_CondenaEspectral");
    if (BattleManager.Instance != null) go.transform.SetParent(BattleManager.Instance.transform, false);
    var fx = go.AddComponent<CondenaBosqueFx>();
    fx.emisor = emisor;
    fx.objetivo = victima;
    fx.cas = VfxKit.Cas;
    fx.escala = VfxKit.Esc(victima);
    Camera cam = Camera.main;
    fx.derecha = cam != null ? cam.transform.right : Vector3.right;
    fx.arriba = cam != null ? cam.transform.up : Vector3.up;
    fx.profundidad = cam != null ? -cam.transform.forward : Vector3.back;
    fx.caraCamara = Quaternion.LookRotation(-fx.profundidad, fx.arriba);
    fx.origen = BocaCalavera(emisor);
    fx.destino = VfxKit.Pecho(victima, .52f);
    return fx;
  }

  // El clip del ArbolMaldito mide 159x233, offset (-69,12). La boca esta al 32%,66%.
  // Apoyo y escala son los mismos del dibujo animado, incluidos el giro y la perspectiva.
  static Vector3 BocaCalavera(Unidad u)
  {
    var secuencia = SecuenciaNPC.De(u);
    var pc = u.GetComponent<UnidadPoseController>();
    if (secuencia != null && pc != null && pc.targetImage != null)
    {
      var rt = pc.targetImage.rectTransform;
      Rect r = rt.rect;
      float s = secuencia.Escala(r);
      float ancho = rt.TransformVector(Vector3.right).magnitude;
      float alto = rt.TransformVector(Vector3.up).magnitude;
      float correccion = ancho > .000001f ? alto / ancho : 1f;
      return rt.TransformPoint(new Vector3(r.center.x + (-69f + 159f * .32f) * s * correccion,
        secuencia.Apoyo(r) + (12f + 233f * .66f) * s, 0f));
    }
    return u.puntoSaliente != null ? u.puntoSaliente.position : VfxKit.Pecho(u, .7f);
  }

  void CrearElementos()
  {
    aura = Sprite("VahoVioleta", PosturaDefensivaVFX.ObtenerSpriteSuave());
    alma = Sprite("Alma", PosturaDefensivaVFX.ObtenerSpriteSuave());
    ojoIzq = Sprite("OjoIzquierdo", PosturaDefensivaVFX.ObtenerSpriteSuave());
    ojoDer = Sprite("OjoDerecho", PosturaDefensivaVFX.ObtenerSpriteSuave());
    boca = Sprite("BocaEspectral", PosturaDefensivaVFX.ObtenerSpriteSuave());
    onda = Sprite("LatidoEspectral", PosturaDefensivaVFX.ObtenerSpriteAnillo());
    motas = new SpriteRenderer[esCarga ? 8 : 12];
    for (int i = 0; i < motas.Length; i++) motas[i] = Sprite("MotaEspectral", VfxKit.ObtenerSpriteLinea());
    if (!esCarga)
    {
      jirones = new Jiron[3];
      for (int i = 0; i < jirones.Length; i++) jirones[i] = new Jiron {
        fase = i * 2.0944f, halo = Linea("Velo", .18f), hilo = Linea("Jiron", .045f) };
      sello = Linea("SelloDeCondena", .025f);
    }
    GulekGulVfx.AlFrente(gameObject);
    int orden = alma.sortingOrder;
    aura.sortingOrder = orden - 2;
    onda.sortingOrder = orden - 1;
    ojoIzq.sortingOrder = ojoDer.sortingOrder = boca.sortingOrder = orden + 2;
    if (jirones != null) foreach (var j in jirones) { j.halo.sortingOrder = orden - 1; j.hilo.sortingOrder = orden; }
  }

  SpriteRenderer Sprite(string nombre, Sprite sprite)
  {
    var go = new GameObject(nombre);
    go.transform.SetParent(transform, false);
    var sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.color = Color.clear;
    sr.transform.rotation = caraCamara;
    return sr;
  }

  LineRenderer Linea(string nombre, float ancho)
  {
    var go = new GameObject(nombre);
    go.transform.SetParent(transform, false);
    var l = go.AddComponent<LineRenderer>();
    if (materialVaho == null)
    {
      Shader shader = ShaderCache.Find("Sprites/Default");
      if (shader != null)
      {
        var tex = new Texture2D(64, 32, TextureFormat.RGBA32, false, true) {
          name = "Condena_Vaho", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < tex.height; y++) for (int x = 0; x < tex.width; x++)
        {
          float u = x / 63f;
          float v = Mathf.Abs(y / 31f * 2f - 1f);
          float a = Mathf.Pow(Mathf.Clamp01(1f - v), 2f) * Mathf.Sin(u * Mathf.PI);
          tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, true);
        materialVaho = new Material(shader) { name = "Condena_VahoEspectral", mainTexture = tex };
      }
    }
    l.sharedMaterial = materialVaho;
    l.useWorldSpace = true;
    l.alignment = LineAlignment.View;
    l.textureMode = LineTextureMode.Stretch;
    l.positionCount = Tramos;
    l.widthMultiplier = ancho * cas * escala;
    l.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.7f, 1), new Keyframe(1, .25f));
    l.startColor = l.endColor = Color.clear;
    l.numCornerVertices = 2;
    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    l.receiveShadows = false;
    return l;
  }

  /// <summary>El combate decide si prende la maldicion o se disipa al resistir.</summary>
  public void Resolver(bool aplicarCondena)
  {
    if (resuelto) return;
    resuelto = true;
    condenado = aplicarCondena;
    salio = true;
    postImpacto = 0f;
    if (objetivo != null) destino = VfxKit.Pecho(objetivo, .52f);
    if (condenado) GulekGulVfx.SacudirCamara(.13f, .10f);
    Dibujar();
  }

  void Update()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
    if (objetivo == null || !objetivo.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
    reloj += Time.deltaTime;
    if (resuelto) postImpacto += Time.deltaTime;
    if ((esCarga && reloj > .45f) || (!esCarga && !resuelto && reloj > llegada + .8f) ||
        (resuelto && postImpacto > VidaImpacto)) { Destroy(gameObject); return; }
    if (!salio && emisor != null)
    {
      origen = BocaCalavera(emisor);
      if (!esCarga && reloj >= inicioVuelo) salio = true;
    }
    if (!resuelto) destino = VfxKit.Pecho(objetivo, .52f);
    Dibujar();
  }

  Vector3 Vuelo(float u, float fase)
  {
    float curva = Mathf.Sin(u * Mathf.PI);
    Vector3 perpendicular = Vector3.Cross(profundidad, destino - origen).normalized;
    return Vector3.Lerp(origen, destino, u) + arriba * (cas * .22f * curva) +
      perpendicular * (Mathf.Sin(u * 14f + fase - reloj * 9f) * .055f * cas * curva);
  }

  void Dibujar()
  {
    float tam = cas * escala;
    if (esCarga)
    {
      float k = Mathf.Clamp01(reloj / .45f);
      float a = Mathf.Sin(k * Mathf.PI);
      Colocar(aura, origen, Velo, a * .42f, cas * .45f, cas * .5f);
      Colocar(alma, origen, Ectoplasma, a * .72f, cas * (.1f + k * .13f), cas * (.18f + k * .1f));
      for (int i = 0; i < motas.Length; i++)
      {
        float fase = i * 2.399963f + k * 3f;
        float r = cas * .29f * (1f - k);
        Vector3 p = origen + (derecha * Mathf.Cos(fase) + arriba * Mathf.Sin(fase)) * r;
        Colocar(motas[i], p, Luz, a * .55f, cas * .06f, cas * .012f);
        motas[i].transform.rotation = caraCamara * Quaternion.Euler(0, 0, fase * Mathf.Rad2Deg);
      }
      return;
    }

    float u = resuelto ? 1f : Mathf.Clamp01((reloj - inicioVuelo) / Mathf.Max(.01f, llegada - inicioVuelo));
    float t = postImpacto;
    float fuerza = condenado ? 1f : .35f;
    float estela = Mathf.SmoothStep(0, 1, u * 5f) * (resuelto ? Mathf.Clamp01(1f - t / .18f) : 1f);
    foreach (var j in jirones)
    {
      for (int n = 0; n < Tramos; n++)
      {
        float s = n / (Tramos - 1f);
        float desde = Mathf.Max(0f, u - .38f + (resuelto ? t * 2f : 0f));
        j.puntos[n] = Vuelo(Mathf.Lerp(Mathf.Min(desde, u), u, s), j.fase);
      }
      j.halo.SetPositions(j.puntos);
      j.hilo.SetPositions(j.puntos);
      Pintar(j.halo, Velo, estela * .36f);
      Pintar(j.hilo, Ectoplasma, estela * .8f);
    }

    Vector3 cabeza = resuelto ? destino : Vuelo(u, 0f);
    float vueloAlpha = resuelto ? Mathf.Clamp01(1f - t / .16f) * fuerza : Mathf.SmoothStep(0, 1, u * 8f);
    float marca = resuelto && condenado ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .08f)) *
      (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, VidaImpacto, t))) : 0f;
    float latido = resuelto ? Mathf.Exp(-t * 16f) * fuerza : 0f;
    float rostro = Mathf.Max(vueloAlpha, marca * .65f);
    Colocar(aura, cabeza, Velo, (vueloAlpha * .32f + latido * .4f), tam * (.38f + t), tam * (.46f + t));
    Colocar(alma, cabeza, Ectoplasma, vueloAlpha * .8f + marca * .16f, tam * .22f, tam * .34f);
    Colocar(ojoIzq, cabeza - derecha * .042f * tam + arriba * .047f * tam, Luz, rostro, tam * .057f, tam * .033f);
    Colocar(ojoDer, cabeza + derecha * .042f * tam + arriba * .04f * tam, Luz, rostro, tam * .044f, tam * .028f);
    Colocar(boca, cabeza - arriba * .055f * tam, Velo, rostro * .9f, tam * .06f, tam * .105f);
    Colocar(onda, destino, Luz, latido * .7f, tam * (.08f + t * 3.3f), tam * (.12f + t * 2.6f));

    // Un arco incompleto se contrae sobre el alma, luego queda suspendido y se evapora.
    float selloAlpha = resuelto && condenado ? Mathf.Clamp01(t / .04f) *
      (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, VidaImpacto, t))) : 0f;
    float radio = tam * Mathf.Lerp(.38f, .15f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .18f)));
    for (int i = 0; i < Tramos; i++)
    {
      float angulo = i / (Tramos - 1f) * Mathf.PI * 1.65f + t * 1.6f;
      puntosSello[i] = destino + (derecha * Mathf.Cos(angulo) + arriba * Mathf.Sin(angulo) * 1.2f) * radio;
    }
    sello.SetPositions(puntosSello);
    Pintar(sello, Ectoplasma, selloAlpha * .72f);
    for (int i = 0; i < motas.Length; i++)
    {
      float fase = i * 2.399963f;
      float radioMota = tam * (.12f + .32f * Mathf.Sin(Mathf.Clamp01(t / .7f) * Mathf.PI));
      Vector3 p = destino + derecha * Mathf.Cos(fase + t * 3f) * radioMota +
        arriba * (Mathf.Sin(fase + t * 3f) * radioMota * .65f + t * tam * .42f);
      float alpha = resuelto ? Mathf.Sin(Mathf.Clamp01(t / (.5f + (i % 3) * .12f)) * Mathf.PI) * fuerza : 0f;
      Colocar(motas[i], p, i % 3 == 0 ? Luz : Ectoplasma, alpha * .6f, tam * .075f, tam * .018f);
      motas[i].transform.rotation = caraCamara * Quaternion.Euler(0, 0, (fase + t * 3f) * Mathf.Rad2Deg);
    }
  }

  static void Pintar(LineRenderer l, Color c, float a)
  {
    l.startColor = new Color(c.r, c.g, c.b, a * .15f);
    l.endColor = new Color(c.r, c.g, c.b, a);
  }

  void Colocar(SpriteRenderer sr, Vector3 p, Color c, float alpha, float ancho, float alto)
  {
    sr.transform.position = p + profundidad * .025f * cas;
    sr.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
    Vector3 bounds = sr.sprite.bounds.size;
    sr.transform.localScale = new Vector3(ancho / Mathf.Max(.001f, bounds.x), alto / Mathf.Max(.001f, bounds.y), 1);
  }
}
