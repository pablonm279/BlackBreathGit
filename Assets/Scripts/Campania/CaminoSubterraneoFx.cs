using UnityEngine;

// Visuales del atajo subterraneo en el mapa de campaña:
// - MarcaCaminoSubterraneo: grietas tenues sobre el recorrido (siempre visibles dentro de la vision)
//   que se vuelven una cicatriz oscura cuando la caravana ya paso por ahi.
// - Las bocas y sus senderos se construyen en BarricadaBosque.Cueva.
// - CaminoSubterraneoFx: polvo al entrar/salir y sacudida corta de la camara de campaña.
// Todo se arma por codigo; el unico asset es el shader Resources/CaminoSubterraneoMarca.shader.

[DisallowMultipleComponent]
public class MarcaCaminoSubterraneo : MonoBehaviour
{
  const string NombreObjeto = "MarcaSubterranea";
  const string RutaShader = "CaminoSubterraneoMarca";
  const float AnchoRelativo = 1.8f;        // ancho de la marca respecto del ancho base del camino
  const float AlturaSobreCamino = 0.03f;   // evita z-fighting con el relieve
  const float FundidoExtremos = 0.08f;     // fraccion del largo que se funde junto a cada nodo

  static Shader shader;
  static readonly int IdRecorrido = Shader.PropertyToID("_Recorrido");
  static readonly int IdResaltado = Shader.PropertyToID("_Resaltado");

  LineRenderer linea;
  MeshFilter filtro;
  MeshRenderer render;
  Mesh malla;
  Material material;
  float anchoBase = 0.3f;
  bool recorrido;
  CaminoConexion preview;
  bool necesitaReconstruir = true;
  int conteoCache = -1;
  Vector3 inicioCache;
  Vector3 medioCache;
  Vector3 finCache;

  public static MarcaCaminoSubterraneo Obtener(Transform lineaCamino)
  {
    if (lineaCamino == null) return null;
    Transform hijo = lineaCamino.Find(NombreObjeto);
    return hijo != null ? hijo.GetComponent<MarcaCaminoSubterraneo>() : null;
  }

  public static MarcaCaminoSubterraneo Asegurar(Transform lineaCamino, float anchoCamino)
  {
    if (lineaCamino == null || !Application.isPlaying) return null;

    MarcaCaminoSubterraneo marca = Obtener(lineaCamino);
    if (marca == null)
    {
      GameObject go = new GameObject(NombreObjeto);
      go.layer = lineaCamino.gameObject.layer;
      go.transform.SetParent(lineaCamino, false);
      marca = go.AddComponent<MarcaCaminoSubterraneo>();
    }

    marca.linea = lineaCamino.GetComponent<LineRenderer>();
    if (anchoCamino > 0.0001f && Mathf.Abs(anchoCamino - marca.anchoBase) > 0.0001f)
    {
      marca.anchoBase = anchoCamino;
      marca.necesitaReconstruir = true;
    }
    marca.ReconstruirSiHaceFalta();
    return marca;
  }

  public void SetRecorrido(bool valor)
  {
    recorrido = valor;
    if (material != null) material.SetFloat(IdRecorrido, recorrido ? 1f : 0f);
  }

  internal void DibujarPreview(UnityEngine.Rendering.CommandBuffer comandos, Material mascara)
  {
    if (preview != null && render && render.enabled && gameObject.activeInHierarchy)
      comandos.DrawRenderer(render,mascara,0,2);
  }

  public void Previsualizar(CaminoConexion conexion)
  {
    preview = conexion;
    necesitaReconstruir = true;
    if (material != null) material.SetFloat(IdResaltado, preview != null ? 1f : 0f);
    ReconstruirSiHaceFalta();
  }

  void Awake()
  {
    filtro = gameObject.AddComponent<MeshFilter>();
    render = gameObject.AddComponent<MeshRenderer>();
    render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    render.receiveShadows = false;
    render.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
    render.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

    malla = new Mesh { name = "MarcaCaminoSubterraneo" };
    malla.MarkDynamic();
    filtro.sharedMesh = malla;

    if (shader == null) shader = Resources.Load<Shader>(RutaShader);
    if (shader == null)
    {
      Debug.LogWarning("[MarcaCaminoSubterraneo] No se encontro Resources/" + RutaShader + ".shader.");
      render.enabled = false;
      return;
    }

    material = new Material(shader)
    {
      name = "Marca camino subterraneo (Runtime)",
      hideFlags = HideFlags.DontSave
    };
    material.SetFloat(IdRecorrido, recorrido ? 1f : 0f);
    material.SetFloat(IdResaltado, preview != null ? 1f : 0f);
    render.sharedMaterial = material;
  }

  void LateUpdate()
  {
    ReconstruirSiHaceFalta();
  }

  void OnDestroy()
  {
    if (material != null) Destroy(material);
    if (malla != null) Destroy(malla);
  }

  void ReconstruirSiHaceFalta()
  {
    if (linea == null) linea = GetComponentInParent<LineRenderer>();
    if (linea == null || malla == null) return;

    if (preview != null)
    {
      // La curva del LineRenderer sigue reservada para la simulación y la cicatriz.
      if (!NodoVisualRework.ObtenerBoca(preview.origen,out var desde)
          || !NodoVisualRework.ObtenerBoca(preview.destino,out var hasta))
      {
        render.enabled = false;
        necesitaReconstruir = true;
        return;
      }
      if (!necesitaReconstruir && desde == inicioCache && hasta == finCache) return;
      inicioCache = desde;
      finCache = hasta;
      necesitaReconstruir = false;
      int pasos = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(desde,hasta)/.14f),2,256);
      var puntos = new Vector3[pasos+1];
      var zona = CampaignManager.Instance.scAtributosZona;
      var suelo = zona ? zona.GetComponent<MapDecorator>() : null;
      for (int i=0; i<=pasos; i++)
      {
        var p = Vector3.Lerp(desde,hasta,i/(float)pasos);
        if (i>0 && i<pasos && suelo && suelo.TrySampleSurface(p,out var superficie,out _))
          p.y = superficie.y+.08f;
        puntos[i] = p;
      }
      Reconstruir(puntos);
      return;
    }

    int n = linea.positionCount;
    if (n < 2)
    {
      if (render != null) render.enabled = false;
      conteoCache = n;
      return;
    }

    // La geometria del camino puede rehacerse (relieve, guardado): se compara una muestra barata.
    Vector3 inicio = linea.GetPosition(0);
    Vector3 medio = linea.GetPosition(n / 2);
    Vector3 fin = linea.GetPosition(n - 1);
    if (!necesitaReconstruir && n == conteoCache && inicio == inicioCache && medio == medioCache && fin == finCache)
    {
      return;
    }

    conteoCache = n;
    inicioCache = inicio;
    medioCache = medio;
    finCache = fin;
    necesitaReconstruir = false;
    Vector3[] pts = new Vector3[n];
    for (int i = 0; i < n; i++)
    {
      Vector3 p = linea.GetPosition(i);
      pts[i] = linea.useWorldSpace ? p : linea.transform.TransformPoint(p);
    }

    Reconstruir(pts);
  }

  void Reconstruir(Vector3[] pts)
  {
    int n = pts.Length;
    float[] acumulado = new float[n];
    for (int i = 1; i < n; i++)
    {
      acumulado[i] = acumulado[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
    }
    float total = Mathf.Max(0.0001f, acumulado[n - 1]);
    float semiAncho = preview != null ? .115f : Mathf.Max(0.02f, anchoBase * AnchoRelativo * 0.5f);

    Vector3[] vertices = new Vector3[n * 2];
    Vector2[] uvs = new Vector2[n * 2];
    Color[] colores = new Color[n * 2];
    int[] triangulos = new int[(n - 1) * 6];

    for (int i = 0; i < n; i++)
    {
      Vector3 dir = pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)];
      dir.y = 0f;
      if (dir.sqrMagnitude < 0.000001f) dir = Vector3.forward;
      dir.Normalize();
      Vector3 perp = Vector3.Cross(Vector3.up, dir);

      Vector3 centro = pts[i] + Vector3.up * AlturaSobreCamino;
      vertices[i * 2] = transform.InverseTransformPoint(centro - perp * semiAncho);
      vertices[i * 2 + 1] = transform.InverseTransformPoint(centro + perp * semiAncho);

      // uv.x en unidades de mundo: el patron de grietas no se estira con el largo del camino.
      // Para el punteado, ambos shaders reciben la distancia en períodos del punteado.
      float s = preview != null ? acumulado[i] / .305f : acumulado[i];
      uvs[i * 2] = new Vector2(s, 0f);
      uvs[i * 2 + 1] = new Vector2(s, 1f);

      float t = acumulado[i] / total;
      float fundido = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(t, 1f - t) / FundidoExtremos));
      colores[i * 2] = new Color(1f, 1f, 1f, fundido);
      colores[i * 2 + 1] = new Color(1f, 1f, 1f, fundido);
    }

    for (int i = 0; i < n - 1; i++)
    {
      int v = i * 2;
      int k = i * 6;
      triangulos[k] = v;
      triangulos[k + 1] = v + 2;
      triangulos[k + 2] = v + 1;
      triangulos[k + 3] = v + 1;
      triangulos[k + 4] = v + 2;
      triangulos[k + 5] = v + 3;
    }

    malla.Clear();
    malla.vertices = vertices;
    malla.uv = uvs;
    malla.colors = colores;
    malla.triangles = triangulos;
    malla.RecalculateBounds();
    if (render != null) render.enabled = material != null;
  }
}

public static class CaminoSubterraneoFx
{

  // Disco con borde irregular: alpha 1 hasta "interior", 0 en "exterior" (radio normalizado),
  // con el borde movido por ruido para que no se lea como un circulo perfecto.
  internal static Texture2D CrearTexturaRadial(int tam, float interior, float exterior, float irregularidad, float semilla)
  {
    Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false)
    {
      name = "BocaTunelRadial (Runtime)",
      wrapMode = TextureWrapMode.Clamp,
      hideFlags = HideFlags.DontSave
    };
    Color32[] px = new Color32[tam * tam];
    for (int y = 0; y < tam; y++)
    {
      for (int x = 0; x < tam; x++)
      {
        float u = (x + 0.5f) / tam * 2f - 1f;
        float v = (y + 0.5f) / tam * 2f - 1f;
        float r = Mathf.Sqrt(u * u + v * v);
        float ang = Mathf.Atan2(v, u);
        float ruido = Mathf.PerlinNoise(semilla + Mathf.Cos(ang) * 1.7f, semilla + Mathf.Sin(ang) * 1.7f) - 0.5f;
        float rDeformado = r * (1f + ruido * irregularidad);
        float a = 1f - Mathf.SmoothStep(interior, exterior, rDeformado);
        px[y * tam + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
      }
    }
    tex.SetPixels32(px);
    tex.Apply(false, true);
    return tex;
  }
  static Material materialPolvo;

  // Nube de polvo y piedritas en la boca del tunel. "escala" = tamaño del carro.
  public static void Polvo(Vector3 posicion, float escala, int cantidad, int capa)
  {
    if (!Application.isPlaying || cantidad <= 0) return;
    AsegurarMaterial();
    if (materialPolvo == null) return;

    GameObject raiz = new GameObject("PolvoTunel");
    raiz.layer = capa;
    raiz.transform.position = posicion + Vector3.up * 0.03f;

    // Polvo: bocanadas grandes que se abren y se frenan.
    ParticleSystem polvo = CrearSistema(raiz.transform, "Polvo", cantidad + 4, capa);
    var main = polvo.main;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f * escala, 0.8f * escala);
    main.startSize = new ParticleSystem.MinMaxCurve(0.18f * escala, 0.42f * escala);
    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.33f, 0.24f, 1f), new Color(0.30f, 0.24f, 0.18f, 1f));
    main.gravityModifier = 0.03f;
    var forma = polvo.shape;
    forma.shapeType = ParticleSystemShapeType.Hemisphere;
    forma.radius = 0.35f * escala;
    forma.rotation = new Vector3(-90f, 0f, 0f);
    var limite = polvo.limitVelocityOverLifetime;
    limite.enabled = true;
    limite.limit = new ParticleSystem.MinMaxCurve(0.05f * escala);
    limite.dampen = 0.12f;
    var tamVida = polvo.sizeOverLifetime;
    tamVida.enabled = true;
    tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.5f));
    AplicarFundido(polvo, 0.7f, 0.15f);
    polvo.Play();
    polvo.Emit(cantidad);

    // Piedritas que saltan y caen.
    int cantidadPiedras = Mathf.Max(3, cantidad / 2);
    ParticleSystem piedras = CrearSistema(raiz.transform, "Piedritas", cantidadPiedras + 2, capa);
    var mainP = piedras.main;
    mainP.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
    mainP.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * escala, 1.6f * escala);
    mainP.startSize = new ParticleSystem.MinMaxCurve(0.03f * escala, 0.07f * escala);
    mainP.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.13f, 0.1f, 1f), new Color(0.26f, 0.21f, 0.17f, 1f));
    mainP.gravityModifier = 1.2f;
    var formaP = piedras.shape;
    formaP.shapeType = ParticleSystemShapeType.Cone;
    formaP.angle = 35f;
    formaP.radius = 0.2f * escala;
    formaP.rotation = new Vector3(-90f, 0f, 0f);
    AplicarFundido(piedras, 1f, 0.05f);
    piedras.Play();
    piedras.Emit(cantidadPiedras);

    Object.Destroy(raiz, 2.2f);
  }

  public static void Sacudir(float intensidad, float duracion)
  {
    SacudidaCamaraCampania.Sacudir(intensidad, duracion);
  }

  static ParticleSystem CrearSistema(Transform padre, string nombre, int maximo, int capa)
  {
    GameObject go = new GameObject(nombre);
    go.layer = capa;
    go.transform.SetParent(padre, false);
    ParticleSystem ps = go.AddComponent<ParticleSystem>();
    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = ps.main;
    main.playOnAwake = false;
    main.loop = false;
    main.duration = 0.5f;
    main.maxParticles = Mathf.Max(4, maximo);
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    var emision = ps.emission;
    emision.rateOverTime = 0f;
    ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
    r.sharedMaterial = materialPolvo;
    r.renderMode = ParticleSystemRenderMode.Billboard;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    r.receiveShadows = false;
    return ps;
  }

  static void AplicarFundido(ParticleSystem ps, float alphaPico, float picoEn)
  {
    var color = ps.colorOverLifetime;
    color.enabled = true;
    Gradient g = new Gradient();
    g.SetKeys(
      new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alphaPico, picoEn), new GradientAlphaKey(0f, 1f) });
    color.color = new ParticleSystem.MinMaxGradient(g);
  }

  static void AsegurarMaterial()
  {
    if (materialPolvo != null) return;
    Shader sprite = ShaderCache.Find("Sprites/Default");
    if (sprite == null) return;
    materialPolvo = new Material(sprite)
    {
      name = "Polvo tunel (Runtime)",
      hideFlags = HideFlags.DontSave,
      mainTexture = CrearTexturaRadial(32, 0f, 1f, 0.25f, 4.4f)
    };
  }
}

// Sacudida corta de la camara de campaña. EdgePanCameraZ fija la posicion local en su Update;
// aca se suma el desplazamiento al final del cuadro y se quita al siguiente si nadie lo piso.
[DefaultExecutionOrder(32000)]
public class SacudidaCamaraCampania : MonoBehaviour
{
  float intensidad;
  float duracion;
  float tiempo;
  Vector3 offsetAplicado;
  Vector3 posicionConOffset;
  bool hayOffset;
  float semilla;

  public static void Sacudir(float intensidad, float duracion)
  {
    if (!Application.isPlaying || intensidad <= 0f || duracion <= 0f) return;
    if (AccessibilitySettings.ReduceCameraSway) return;

    EdgePanCameraZ camara = Object.FindFirstObjectByType<EdgePanCameraZ>();
    if (camara == null) return;

    SacudidaCamaraCampania sacudida = camara.GetComponent<SacudidaCamaraCampania>();
    if (sacudida == null) sacudida = camara.gameObject.AddComponent<SacudidaCamaraCampania>();
    sacudida.Iniciar(intensidad, duracion);
  }

  void Iniciar(float nuevaIntensidad, float nuevaDuracion)
  {
    bool activa = tiempo < duracion;
    intensidad = activa ? Mathf.Max(intensidad * (1f - tiempo / Mathf.Max(0.001f, duracion)), nuevaIntensidad) : nuevaIntensidad;
    duracion = nuevaDuracion;
    tiempo = 0f;
    semilla = Random.Range(0f, 100f);
  }

  void LateUpdate()
  {
    if (hayOffset && transform.localPosition == posicionConOffset)
    {
      transform.localPosition -= offsetAplicado;
    }
    hayOffset = false;

    if (tiempo >= duracion) return;

    tiempo += Time.deltaTime;
    float caida = 1f - Mathf.Clamp01(tiempo / duracion);
    caida *= caida;
    float t = Time.time * 28f;
    offsetAplicado = new Vector3(
      (Mathf.PerlinNoise(semilla, t) - 0.5f) * 2f,
      (Mathf.PerlinNoise(semilla + 37f, t) - 0.5f) * 2f,
      0f) * (intensidad * caida);

    transform.localPosition += offsetAplicado;
    posicionConOffset = transform.localPosition;
    hayOffset = true;
  }

  void OnDisable()
  {
    if (hayOffset && transform.localPosition == posicionConOffset)
    {
      transform.localPosition -= offsetAplicado;
    }
    hayOffset = false;
  }
}
