using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class BattleAmbientLife : MonoBehaviour
{
  // Usar material existente en Resources evita diferencias Editor/Build por shader stripping.
  private const string RutaMaterialMotas = "Imagenes/polvilloruina";
  private const string RutaMaterialBruma = "Imagenes/polvilloruina";
  private const int OrdenRenderParticulasFrente = 4500;

  [Header("Fondo")]
  [SerializeField] private MeshRenderer fondoRenderer;
  [SerializeField] private bool animarUVFondo = true;
  [SerializeField] private float amplitudUVx = 0.00125f;
  [SerializeField] private float amplitudUVy = 0.00000f;
  [SerializeField] private float frecuenciaUV = 0.105f;
  [SerializeField] private float amplitudPulsoColor = 0.045f;
  [SerializeField] private float velocidadPulsoColor = 0.22f;

  [Header("Particulas Ambiente")]
  [SerializeField] private bool habilitarParticulas = true;
  [SerializeField] private int maxParticulasMotas = 81;
  [SerializeField] private int maxParticulasBruma = 20;
  [Header("Luces")]
  [SerializeField] private bool animarLucesPuntuales = true;
  [SerializeField] private float variacionIntensidadLuces = 0.075f;
  [SerializeField] private float velocidadLuces = 1.15f;

  // Sin copia del material: el fondo usa el material compartido (editable en vivo) y el tinte, la pulsacion y el
  // desplazamiento de UV se aplican por renderer con un MaterialPropertyBlock. colorBaseFondo es un multiplicador.
  private MaterialPropertyBlock bloqueFondo;
  private bool nieveOriginal;
  // VFXNieve cubre la nevada comun y TormentaNieveBatalla refuerza la tormenta.
  internal static bool UsarNieveOriginal(EncounterZoneType zona, bool subterraneo) =>
    !subterraneo && zona == EncounterZoneType.PasoVientoHelado && CampaignManager.Instance != null
    && EscarchaUtil.EsClimaEscarcha(CampaignManager.Instance.intTipoClima);
  // Adorno de primer plano (hijo "FondoFrente" del fondo): recibe el mismo tinte de hora/noche que el fondo.
  private MeshRenderer frenteRenderer;
  private MaterialPropertyBlock bloqueFrente;
  private Color colorBaseFondo = Color.white;
  private Color colorDiurnoFondo = Color.white;
  private bool modoNocturno;
  // Hora del dia en que ocurre la batalla (0-24). Negativa: sin hora (cuevas), se usa el modo noche clasico.
  private float horaBatalla = -1f;
  private Vector2 uvBaseFondo;
  private float fasePulso;

  private GameObject goAmbientRoot;
  private ParticleSystem psMotas;
  private ParticleSystem psBruma;
  private Material materialFallbackParticulas;
  private Texture2D texturaCirculoSuave;

  private EncounterZoneType zonaActual = EncounterZoneType.BosqueAngustiante;
  private bool subterraneoActual;
  private Bounds boundsCampo;
  private bool boundsValido;
  private readonly Dictionary<Light, float> intensidadBaseLuces = new Dictionary<Light, float>();
  private readonly Dictionary<Light, float> faseLuces = new Dictionary<Light, float>();

  public void Configurar(MeshRenderer fondo, EncounterZoneType zona, bool subterraneo)
  {
    fondoRenderer = fondo;
    zonaActual = zona;
    nieveOriginal = UsarNieveOriginal(zona, subterraneo);
    subterraneoActual = subterraneo;
    horaBatalla = -1f;
    fasePulso = Random.Range(0f, Mathf.PI * 2f);

    InicializarFondo();
    RecalcularBoundsCampo();
    InicializarParticulas();
    InicializarLuces();
    AplicarPresetVisual();
    colorDiurnoFondo = colorBaseFondo;
    AplicarModoNocturnoAlFondo();
    CampoVivoBatalla.ConfigurarEn(this, fondo, zona, subterraneo);
    TableroIntegradoBatalla.ConfigurarEn(this, fondo, zona, subterraneo);
  }

  // Tinte leve del albedo del fondo segun la hora: mas claro de dia, amarillento y luego rojizo al atardecer,
  // apenas oscuro y frio de noche. Es un multiplicador sobre el color del material (que queda intacto).
  public void EstablecerHora(float hora)
  {
    horaBatalla = hora;
    AplicarModoNocturnoAlFondo();
  }

  private static readonly (float hora, Color tinte)[] TintesHorarios =
  {
    (0f,    new Color(0.77f, 0.81f, 0.93f)),
    (5f,    new Color(0.80f, 0.84f, 0.94f)),
    (6.5f,  new Color(0.94f, 0.91f, 0.98f)),   // amanecer: frio y palido
    (8f,    new Color(1.03f, 1.02f, 1.00f)),
    (10f,   new Color(1.08f, 1.08f, 1.05f)),   // dia: mas claro
    (15f,   new Color(1.08f, 1.07f, 1.03f)),
    (17f,   new Color(1.08f, 1.03f, 0.92f)),   // tarde: amarillento
    (19f,   new Color(1.06f, 0.93f, 0.80f)),
    (20.5f, new Color(0.96f, 0.82f, 0.79f)),   // atardecer: rojizo
    (22f,   new Color(0.79f, 0.82f, 0.93f)),   // noche
    (24f,   new Color(0.77f, 0.81f, 0.93f)),
  };

  public static Color TinteHorario(float hora)
  {
    float h = Mathf.Repeat(hora, 24f);
    for (int i = 1; i < TintesHorarios.Length; i++)
    {
      if (h > TintesHorarios[i].hora) continue;
      var a = TintesHorarios[i - 1]; var b = TintesHorarios[i];
      float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.hora, b.hora, h));
      return Color.Lerp(a.tinte, b.tinte, t);
    }
    return TintesHorarios[TintesHorarios.Length - 1].tinte;
  }

  public void EstablecerModoNocturno(bool activo)
  {
    modoNocturno = activo;
    AplicarModoNocturnoAlFondo();
    GetComponent<CampoVivoBatalla>()?.EstablecerNoche(activo);
  }

  void Update()
  {
    if (!EstaBatallaActiva())
    {
      RestaurarLuces();
      if (goAmbientRoot != null && goAmbientRoot.activeSelf)
      {
        goAmbientRoot.SetActive(false);
      }

      return;
    }

    bool ambienteAnterior = !nieveOriginal && !(GetComponent<CampoVivoBatalla>()?.SustituyeParticulas ?? false);
    if (goAmbientRoot != null && goAmbientRoot.activeSelf != ambienteAnterior)
    {
      goAmbientRoot.SetActive(ambienteAnterior);
    }


    AnimarLuces();
    SincronizarAreaParticulas();
  }

  void OnDestroy()
  {
    RestaurarLuces();

    if (materialFallbackParticulas != null)
    {
      Destroy(materialFallbackParticulas);
      materialFallbackParticulas = null;
    }

    if (texturaCirculoSuave != null)
    {
      Destroy(texturaCirculoSuave);
      texturaCirculoSuave = null;
    }
  }

  private void InicializarLuces()
  {
    RestaurarLuces();
    intensidadBaseLuces.Clear();
    faseLuces.Clear();

    Light[] luces = GetComponentsInChildren<Light>(true);
    for (int i = 0; i < luces.Length; i++)
    {
      Light luz = luces[i];
      if (luz == null || luz.type != LightType.Point || luz.intensity <= 0f)
      {
        continue;
      }

      intensidadBaseLuces[luz] = luz.intensity;
      faseLuces[luz] = Random.Range(0f, Mathf.PI * 2f);
    }
  }

  private void AnimarLuces()
  {
    if (!animarLucesPuntuales || !BattleVisualJuice.Enabled)
    {
      RestaurarLuces();
      return;
    }

    float tiempo = Time.unscaledTime * Mathf.Max(0.01f, velocidadLuces);
    foreach (KeyValuePair<Light, float> par in intensidadBaseLuces)
    {
      Light luz = par.Key;
      if (luz == null)
      {
        continue;
      }

      float faseLuz = faseLuces.TryGetValue(luz, out float faseGuardada) ? faseGuardada : 0f;
      float ruidoLento = Mathf.Sin(tiempo + faseLuz);
      float ruidoRapido = Mathf.Sin(tiempo * 2.37f + faseLuz * 0.61f) * 0.32f;
      float variacion = (ruidoLento + ruidoRapido) * variacionIntensidadLuces;
      luz.intensity = par.Value * Mathf.Max(0.72f, 1f + variacion);
    }
  }

  private void RestaurarLuces()
  {
    foreach (KeyValuePair<Light, float> par in intensidadBaseLuces)
    {
      if (par.Key != null)
      {
        par.Key.intensity = par.Value;
      }
    }
  }

  private bool EstaBatallaActiva()
  {
    if (BattleManager.Instance == null)
    {
      return false;
    }

    if (CampaignManager.Instance == null || CampaignManager.Instance.scAdministradorEscenas == null)
    {
      return true;
    }

    return CampaignManager.Instance.scAdministradorEscenas.escenaActual == 1;
  }

  private void InicializarFondo()
  {
    bloqueFondo = bloqueFondo ?? new MaterialPropertyBlock();
    colorBaseFondo = Color.white;
    uvBaseFondo = Vector2.zero;

    if (fondoRenderer == null)
    {
      return;
    }

    fondoRenderer.SetPropertyBlock(null);

    if (frenteRenderer != null) frenteRenderer.SetPropertyBlock(null);
    Transform frente = fondoRenderer.transform.Find("FondoFrente");
    frenteRenderer = frente != null ? frente.GetComponent<MeshRenderer>() : null;
    bloqueFrente = bloqueFrente ?? new MaterialPropertyBlock();
  }

  // Despues de mover la camara y antes de dibujar las capas de CampoVivo (orden 720).
  void LateUpdate()
  {
    if (EstaBatallaActiva()) AnimarFondo();
  }

  private float limiteSuelo;
  private Material arteActual;

  private float BordeTablero()
  {
    var batalla = BattleManager.Instance;
    float borde = .37f; // Encuadre de reposo mientras se construye el tablero.
    if (batalla == null || batalla.goCamara == null || batalla.lCasillasTotal == null) return borde;
    var local = fondoRenderer.transform.worldToLocalMatrix;
    Vector3 ojo = local.MultiplyPoint3x4(batalla.goCamara.transform.position);
    foreach (var casilla in batalla.lCasillasTotal)
    {
      if (casilla == null) continue;
      // Misma huella que TableroIntegradoBatalla, incluidas las casillas vacias.
      var m = local * casilla.transform.localToWorldMatrix;
      for (int i = 0; i < 4; i++)
      {
        var p = m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? -1 : 1, 0, i < 2 ? -.76f : .76f));
        borde = Mathf.Max(borde, ProyectarBorde(ojo, p));
      }
    }
    return borde;
  }

  // El quad del paisaje ocupa [-.5,.5] en su plano local Z=0.
  static float ProyectarBorde(Vector3 ojo, Vector3 p)
  {
    float dz = p.z - ojo.z;
    if (Mathf.Abs(dz) < .0001f || dz * ojo.z >= 0) return 0;
    return .5f + ojo.y - ojo.z * (p.y - ojo.y) / dz;
  }

  // Coordenada V inferior de las siluetas, incluida la orilla irregular y el paralaje.
  static float LimiteSuelo(string nombre)
  {
    switch (nombre)
    {
      case "Camino": return .51f;
      case "Santuario": return .593f;
      case "Frente": return .596f;
      case "Lamentos": return .59f;
      case "Ciervo": return .585f;
      case "Corazon": return .609f;
      case "Puente": return .60f;
      case "KaleTav": return .664f;
      case "Glaciar": return .611f;
      case "Caravana": return .6f;
      case "Aurora": return .604f;
      case "FondoSubterráneo1": return .590f;
      case "FondoSubterráneo2": return .572f;
      case "FondoSubterráneo3": return .585f;
      default: return .61f; // Galerias de Nedukazal y fondos de reserva.
    }
  }

  static void Encuadrar(float limite, float borde, ref Vector2 escala, ref Vector2 uv)
  {
    // Dejar suelo libre detras de la grilla. Agotar primero el margen de la
    // ilustracion antes de variar la escala para evitar repetir el cielo abajo.
    float objetivo = borde + .014f;
    uv.y = Mathf.Max(0, Mathf.Min(uv.y, limite - objetivo * escala.y));
    escala.y = Mathf.Min(escala.y, (limite - uv.y) / objetivo);
  }

  private void AnimarFondo()
  {
    Material material = fondoRenderer != null ? fondoRenderer.sharedMaterial : null;
    if (material == null || bloqueFondo == null)
    {
      return;
    }

    float t = Time.time;
    bloqueFondo.Clear();
    if (nieveOriginal) bloqueFondo.SetFloat("_NieveOriginal", 1f);

    if (material.HasProperty("_MainTex"))
    {
      // Oscilacion minima y acotada para evitar desplazamiento visible hacia margenes.
      float fx = Mathf.Max(0.01f, frecuenciaUV);
      uvBaseFondo.x = Mathf.Sin(t * fx + fasePulso) * amplitudUVx;
      uvBaseFondo.y = Mathf.Sin(t * fx * 0.79f + fasePulso * 0.73f) * amplitudUVy;
      Vector2 escala = material.mainTextureScale;
      Vector2 desplazamiento = material.mainTextureOffset + uvBaseFondo;
      if (!animarUVFondo) desplazamiento = material.mainTextureOffset;
      if (arteActual != material)
      {
        arteActual = material;
        limiteSuelo = LimiteSuelo(material.name);
      }
      Encuadrar(limiteSuelo, BordeTablero(), ref escala, ref desplazamiento);
      bloqueFondo.SetVector("_MainTex_ST", new Vector4(escala.x, escala.y, desplazamiento.x, desplazamiento.y));
    }

    if (material.HasProperty("_Color"))
    {
      float pulso = 1f + Mathf.Sin(t * velocidadPulsoColor + fasePulso) * amplitudPulsoColor;
      Color baseMaterial = material.color;
      Color c = baseMaterial * (colorBaseFondo * pulso);
      c.a = baseMaterial.a;
      bloqueFondo.SetColor("_Color", c);
    }

    fondoRenderer.SetPropertyBlock(bloqueFondo);
    TenirFrente(t);
  }

  // Solo color (sin mover UV): el frente usa su propio _Color de material como base.
  private void TenirFrente(float t)
  {
    Material material = frenteRenderer != null && frenteRenderer.enabled ? frenteRenderer.sharedMaterial : null;
    if (material == null || bloqueFrente == null || !material.HasProperty("_Color"))
    {
      return;
    }

    float pulso = 1f + Mathf.Sin(t * velocidadPulsoColor + fasePulso) * amplitudPulsoColor;
    Color baseMaterial = material.color;
    Color c = baseMaterial * (colorBaseFondo * pulso);
    c.a = baseMaterial.a;
    bloqueFrente.Clear();
    bloqueFrente.SetColor("_Color", c);
    frenteRenderer.SetPropertyBlock(bloqueFrente);
  }

  private void OnDisable()
  {
    if (fondoRenderer != null) fondoRenderer.SetPropertyBlock(null);
    if (frenteRenderer != null) frenteRenderer.SetPropertyBlock(null);
  }

  private void RecalcularBoundsCampo()
  {
    boundsValido = false;
    List<Casilla> casillas = BattleManager.Instance != null ? BattleManager.Instance.lCasillasTotal : null;
    if (casillas == null || casillas.Count < 1)
    {
      return;
    }

    bool inicio = false;
    Bounds b = new Bounds(Vector3.zero, Vector3.zero);
    for (int i = 0; i < casillas.Count; i++)
    {
      Casilla c = casillas[i];
      if (c == null) { continue; }

      if (!inicio)
      {
        b = new Bounds(c.transform.position, Vector3.zero);
        inicio = true;
      }
      else
      {
        b.Encapsulate(c.transform.position);
      }
    }

    if (!inicio)
    {
      return;
    }

    b.Expand(new Vector3(1.8f, 1.4f, 1.8f));
    boundsCampo = b;
    boundsValido = true;
  }

  private void InicializarParticulas()
  {
    if (!habilitarParticulas)
    {
      return;
    }

    if (goAmbientRoot == null)
    {
      goAmbientRoot = new GameObject("BattleAmbientLifeRoot");
      goAmbientRoot.transform.SetParent(transform, false);
    }

    if (psMotas == null)
    {
      psMotas = CrearSistemaParticulas("AmbientMotas", RutaMaterialMotas);
    }
    if (psBruma == null)
    {
      psBruma = CrearSistemaParticulas("AmbientBruma", RutaMaterialBruma);
    }

    if (psMotas == null || psBruma == null)
    {
      return;
    }

    Color colorPrincipal = ObtenerColorZona();
    ConfigurarSistemaMotas(psMotas, colorPrincipal);
    ConfigurarSistemaBruma(psBruma, colorPrincipal);
    SincronizarAreaParticulas();
  }

  private ParticleSystem CrearSistemaParticulas(string nombre, string rutaMaterialPreferida)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(goAmbientRoot.transform, false);
    ParticleSystem ps = go.AddComponent<ParticleSystem>();
    var renderer = go.GetComponent<ParticleSystemRenderer>();
    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    renderer.receiveShadows = false;
    renderer.sortMode = ParticleSystemSortMode.Distance;
    renderer.renderMode = ParticleSystemRenderMode.Billboard;
    renderer.alignment = ParticleSystemRenderSpace.View;
    renderer.minParticleSize = 0.000765f;
    renderer.maxParticleSize = 0.026775f;
    renderer.sortingLayerName = "Default";
    renderer.sortingOrder = OrdenRenderParticulasFrente;
    renderer.sortingFudge = -80f;
    Material materialParticulas = ObtenerMaterialParticulas(rutaMaterialPreferida);
    if (materialParticulas != null)
    {
      renderer.sharedMaterial = materialParticulas;
    }
    return ps;
  }

  private Material ObtenerMaterialParticulas(string rutaMaterialPreferida)
  {
    if (!string.IsNullOrWhiteSpace(rutaMaterialPreferida))
    {
      Material matDesdeResources = Resources.Load<Material>(rutaMaterialPreferida);
      if (matDesdeResources != null)
      {
        if (materialFallbackParticulas == null
          || materialFallbackParticulas.shader != matDesdeResources.shader
          || materialFallbackParticulas.mainTexture != matDesdeResources.mainTexture)
        {
          if (materialFallbackParticulas != null)
          {
            Destroy(materialFallbackParticulas);
          }

          materialFallbackParticulas = new Material(matDesdeResources);
          materialFallbackParticulas.name = "BattleAmbientLife_RuntimeParticles";
        }

        if (materialFallbackParticulas.HasProperty("_Color"))
        {
          materialFallbackParticulas.color = Color.white;
        }
        if (materialFallbackParticulas.HasProperty("_ZWrite"))
        {
          materialFallbackParticulas.SetInt("_ZWrite", 0);
        }
        if (materialFallbackParticulas.HasProperty("_ZTest"))
        {
          materialFallbackParticulas.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        }
        materialFallbackParticulas.renderQueue = 3900;
        return materialFallbackParticulas;
      }
    }

    Shader shaderFallback = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
    if (shaderFallback == null)
    {
      shaderFallback = ShaderCache.Find("Particles/Standard Unlit");
    }
    if (shaderFallback == null)
    {
      shaderFallback = ShaderCache.Find("Sprites/Default");
    }
    if (shaderFallback == null)
    {
      return null;
    }

    if (materialFallbackParticulas == null || materialFallbackParticulas.shader != shaderFallback)
    {
      if (materialFallbackParticulas != null)
      {
        Destroy(materialFallbackParticulas);
      }

      materialFallbackParticulas = new Material(shaderFallback);
      materialFallbackParticulas.name = "BattleAmbientLife_FallbackParticles";

      if (materialFallbackParticulas.HasProperty("_MainTex"))
      {
        materialFallbackParticulas.mainTexture = ObtenerTexturaCirculoSuave();
      }

      if (materialFallbackParticulas.HasProperty("_Color"))
      {
        materialFallbackParticulas.color = Color.white;
      }
      if (materialFallbackParticulas.HasProperty("_ZWrite"))
      {
        materialFallbackParticulas.SetInt("_ZWrite", 0);
      }
      if (materialFallbackParticulas.HasProperty("_ZTest"))
      {
        materialFallbackParticulas.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
      }
      materialFallbackParticulas.renderQueue = 3900;
    }

    return materialFallbackParticulas;
  }

  private Texture2D ObtenerTexturaCirculoSuave()
  {
    if (texturaCirculoSuave != null)
    {
      return texturaCirculoSuave;
    }

    const int size = 64;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
    tex.name = "BattleAmbientLife_SoftCircle";
    tex.wrapMode = TextureWrapMode.Clamp;
    tex.filterMode = FilterMode.Bilinear;

    float half = (size - 1) * 0.5f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float nx = (x - half) / half;
        float ny = (y - half) / half;
        float r = Mathf.Sqrt(nx * nx + ny * ny);
        float alpha = Mathf.Clamp01(1f - r);
        alpha = alpha * alpha * (3f - 2f * alpha); // smoothstep
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
      }
    }

    tex.Apply(false, false);
    texturaCirculoSuave = tex;
    return texturaCirculoSuave;
  }

  private void ConfigurarSistemaMotas(ParticleSystem ps, Color color)
  {
    var main = ps.main;
    main.loop = true;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.maxParticles = Mathf.Max(8, maxParticulasMotas);
    main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0.008f, 0.03f);
    main.startSize = new ParticleSystem.MinMaxCurve(0.01008f, 0.028575f);
    main.startColor = new Color(color.r, color.g, color.b, 0.047f);
    main.gravityModifier = 0f;

    var emission = ps.emission;
    emission.rateOverTime = subterraneoActual ? 4.86f : 3.42f;

    var shape = ps.shape;
    shape.enabled = true;
    shape.shapeType = ParticleSystemShapeType.Box;

    var noise = ps.noise;
    noise.enabled = true;
    noise.strength = 0.045f;
    noise.frequency = 0.08f;
    noise.scrollSpeed = 0.03f;

    var velocity = ps.velocityOverLifetime;
    velocity.enabled = true;
    velocity.space = ParticleSystemSimulationSpace.World;
    velocity.x = new ParticleSystem.MinMaxCurve(-0.006f, 0.006f);
    velocity.y = new ParticleSystem.MinMaxCurve(0.004f, 0.012f);
    velocity.z = new ParticleSystem.MinMaxCurve(-0.006f, 0.006f);

    ReiniciarSistema(ps);
  }

  private void ConfigurarSistemaBruma(ParticleSystem ps, Color color)
  {
    var main = ps.main;
    main.loop = true;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.maxParticles = Mathf.Max(6, maxParticulasBruma);
    main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.018f);
    main.startSize = new ParticleSystem.MinMaxCurve(0.027675f, 0.075375f);
    main.startColor = new Color(color.r, color.g, color.b, 0.025f);
    main.gravityModifier = 0f;

    var emission = ps.emission;
    emission.rateOverTime = subterraneoActual ? 2.16f : 1.35f;

    var shape = ps.shape;
    shape.enabled = true;
    shape.shapeType = ParticleSystemShapeType.Box;

    var noise = ps.noise;
    noise.enabled = true;
    noise.strength = 0.08f;
    noise.frequency = 0.04f;
    noise.scrollSpeed = 0.02f;

    var velocity = ps.velocityOverLifetime;
    velocity.enabled = true;
    velocity.space = ParticleSystemSimulationSpace.World;
    velocity.x = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);
    velocity.y = new ParticleSystem.MinMaxCurve(0.002f, 0.007f);
    velocity.z = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);

    ReiniciarSistema(ps);
  }

  private void ReiniciarSistema(ParticleSystem ps)
  {
    if (ps == null)
    {
      return;
    }

    ps.Clear(true);
    ps.Play(true);
  }

  private void SincronizarAreaParticulas()
  {
    if (!habilitarParticulas || psMotas == null || psBruma == null)
    {
      return;
    }

    if (!boundsValido)
    {
      RecalcularBoundsCampo();
      if (!boundsValido)
      {
        return;
      }
    }

    Vector3 centro = boundsCampo.center + new Vector3(0f, 0.2f, 0f);
    Vector3 tam = new Vector3(
      Mathf.Max(3f, boundsCampo.size.x + 1.5f),
      Mathf.Max(1.2f, boundsCampo.size.y + 0.8f),
      Mathf.Max(3f, boundsCampo.size.z + 1.5f));

    if (goAmbientRoot != null)
    {
      goAmbientRoot.transform.position = centro;
    }

    var shapeMotas = psMotas.shape;
    shapeMotas.scale = tam;

    var shapeBruma = psBruma.shape;
    shapeBruma.scale = Vector3.Scale(tam, new Vector3(1f, 0.8f, 1f));
  }

  private Color ObtenerColorZona()
  {
    switch (zonaActual)
    {
      case EncounterZoneType.PasoVientoHelado:
        return new Color(0.78f, 0.9f, 1f, 1f);
      case EncounterZoneType.Nedukazal:
        return new Color(0.78f, 0.86f, 0.94f, 1f);
      case EncounterZoneType.Subterraneo:
        return new Color(0.72f, 0.88f, 0.9f, 1f);
      case EncounterZoneType.BosqueAngustiante:
      case EncounterZoneType.Generico:
      default:
        return new Color(0.79f, 0.93f, 0.78f, 1f);
    }
  }

  private void AplicarPresetVisual()
  {
    Color colorZona = ObtenerColorZona();
    if (subterraneoActual)
    {
      colorZona = Color.Lerp(colorZona, new Color(0.72f, 0.86f, 0.9f, 1f), 0.6f);
      amplitudUVx = 0.00018f;
      amplitudUVy = 0.00012f;
      frecuenciaUV = 0.075f;
      amplitudPulsoColor = 0.004f;
      velocidadPulsoColor = 0.16f;
    }
    else
    {
      amplitudUVx = 0.00022f;
      amplitudUVy = 0.00014f;
      frecuenciaUV = 0.085f;
      amplitudPulsoColor = 0.006f;
      velocidadPulsoColor = 0.18f;
    }

    if (fondoRenderer != null)
    {
      colorBaseFondo = Color.Lerp(Color.white, colorZona, 0.08f);
      colorBaseFondo.a = 1f;
    }
  }

  private void AplicarModoNocturnoAlFondo()
  {
    if (fondoRenderer == null)
    {
      return;
    }

    if (horaBatalla >= 0f)
    {
      colorBaseFondo = colorDiurnoFondo * TinteHorario(horaBatalla);
      colorBaseFondo.a = 1f;
      return;
    }

    if (!modoNocturno)
    {
      colorBaseFondo = colorDiurnoFondo;
      return;
    }

    // Mantiene los detalles del arte del fondo, pero lo lleva a una paleta lunar legible.
    Color tonoNocturno = colorDiurnoFondo * new Color(0.42f, 0.54f, 0.78f, 1f);
    tonoNocturno.a = 1f;
    colorBaseFondo = Color.Lerp(colorDiurnoFondo, tonoNocturno, 0.72f);
  }
}
