using UnityEngine;
using UnityEngine.Rendering;

// Llamas de una casilla en batalla con el mismo asset del Bosque Ardiente de campaña:
// shader "BosqueArdienteFuego" + flipbook "BosqueArdienteFlipbookLlama" (Flame03, CC0).
// Se crea como hijo del VFX de la trampa, así se destruye junto con ella.
public class LlamaCasillaBosque : MonoBehaviour
{
  // Medidas en fracción del ancho de la casilla: ajustar acá si se ven grandes o chicas.
  const float AnchoMin = .20f, AnchoMax = .36f;
  const float AltoMin = .34f, AltoMax = .62f;
  const float DispersionX = .17f, DispersionZ = .10f;
  const float ParticulasPorSegundoPorFoco = 8f;
  const int Focos = 3;
  // Mismo ritmo que las llamas del mapa (AmbienteBosqueArdiente.RitmoLlama).
  const float RitmoLlama = .8f * .70f * (.80f * .80f * .80f);

  static readonly int RelojId = Shader.PropertyToID("_Reloj");
  static Material materialCompartido;
  static int ultimoCuadroReloj = -1;

  ParticleSystem sistema;
  Vector3 centro;
  float tamCasilla;
  float acumulador;
  int siguienteFoco;
  readonly Vector3[] focos = new Vector3[Focos];
  readonly float[] vigorFoco = new float[Focos];

  // Devuelve null si el shader o el flipbook no están disponibles (se conserva el fuego viejo).
  public static LlamaCasillaBosque Crear(Transform padre, Vector3 centroCasilla, float tamanoCasilla, int ordenBase)
  {
    Material material = ObtenerMaterial();
    if (material == null || padre == null) return null;

    var go = new GameObject("Llamas Bosque Ardiente") { layer = padre.gameObject.layer };
    go.transform.SetParent(padre, false);
    go.transform.position = centroCasilla;

    var ps = go.AddComponent<ParticleSystem>();
    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = ps.main;
    main.loop = true;
    main.playOnAwake = false;
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.scalingMode = ParticleSystemScalingMode.Shape;
    main.maxParticles = 160;
    main.startSpeed = 0;
    main.startSize3D = true;
    main.startRotation = new ParticleSystem.MinMaxCurve(-.15f, .12f);
    var emision = ps.emission; emision.enabled = false;
    var forma = ps.shape; forma.enabled = false;

    var tamano = ps.sizeOverLifetime;
    tamano.enabled = true;
    tamano.size = new ParticleSystem.MinMaxCurve(1f,
      new AnimationCurve(new Keyframe(0, .62f), new Keyframe(.19f, 1f),
        new Keyframe(.68f, .77f), new Keyframe(1, .24f)));
    var color = ps.colorOverLifetime;
    color.enabled = true;
    // Igual que en campaña: rojo = fase individual, verde = edad normalizada.
    var gradiente = new Gradient();
    gradiente.SetKeys(
      new[] { new GradientColorKey(new Color(1, 0, 1), 0), new GradientColorKey(new Color(1, 1, 1), 1) },
      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.93f, .11f),
        new GradientAlphaKey(.79f, .39f), new GradientAlphaKey(.41f, .72f), new GradientAlphaKey(0, 1) });
    color.color = gradiente;
    var ruido = ps.noise;
    ruido.enabled = true;
    ruido.strength = .018f * tamanoCasilla;
    ruido.frequency = .93f;
    ruido.scrollSpeed = .21f * (.80f * .80f * .80f);
    ruido.quality = ParticleSystemNoiseQuality.Low;

    var r = ps.GetComponent<ParticleSystemRenderer>();
    r.sharedMaterial = material;
    r.renderMode = ParticleSystemRenderMode.Billboard;
    r.alignment = ParticleSystemRenderSpace.View;
    r.sortMode = ParticleSystemSortMode.Distance;
    r.shadowCastingMode = ShadowCastingMode.Off;
    r.receiveShadows = false;
    // Por detrás de la unidad parada en la casilla, por delante de las filas de atrás.
    r.sortingOrder = ordenBase - 1;

    var llama = go.AddComponent<LlamaCasillaBosque>();
    llama.sistema = ps;
    llama.centro = centroCasilla;
    llama.tamCasilla = Mathf.Max(.05f, tamanoCasilla);
    llama.PrepararFocos();
    // Arranca ya encendida, sin el segundo de "prendido" vacío.
    for (int i = 0; i < 12; i++) { llama.Emitir(.12f); ps.Simulate(.12f, false, false, false); }
    ps.Play(false);
    return llama;
  }

  static Material ObtenerMaterial()
  {
    if (materialCompartido != null) return materialCompartido;
    var shader = Resources.Load<Shader>("BosqueArdienteFuego");
    var flipbook = Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
    if (shader == null || !shader.isSupported || flipbook == null) return null;
    materialCompartido = new Material(shader) { name = "Llamas de casilla (batalla runtime)", hideFlags = HideFlags.DontSave };
    materialCompartido.SetFloat("_Espectral", 0);
    materialCompartido.SetFloat("_RitmoLlama", RitmoLlama);
    materialCompartido.SetTexture("_Flipbook", flipbook);
    materialCompartido.SetFloat("_UsarFlipbook", 1);
    // Misma cola que los sprites para que el sortingOrder la ordene con las unidades.
    materialCompartido.renderQueue = 3000;
    return materialCompartido;
  }

  void PrepararFocos()
  {
    for (int i = 0; i < Focos; i++)
    {
      float t = Focos == 1 ? .5f : i / (float)(Focos - 1);
      float x = Mathf.Lerp(-DispersionX, DispersionX, t) + Random.Range(-.04f, .04f);
      float z = Random.Range(-DispersionZ, DispersionZ);
      focos[i] = new Vector3(x, 0, z) * tamCasilla;
      // El del medio un poco más alto, como un foco central.
      vigorFoco[i] = (i == Focos / 2 ? 1f : .78f) * Random.Range(.88f, 1.08f);
    }
  }

  void Update()
  {
    if (materialCompartido != null && ultimoCuadroReloj != Time.frameCount)
    {
      ultimoCuadroReloj = Time.frameCount;
      // 19 cuadros/s sobre 64: el período 6400/19 s vuelve el ciclo sin saltos.
      materialCompartido.SetFloat(RelojId, Mathf.Repeat(Time.time, 6400f / 19f));
    }
    Emitir(Time.deltaTime);
  }

  void Emitir(float dt)
  {
    if (sistema == null || dt <= 0) return;
    acumulador += dt * Focos * ParticulasPorSegundoPorFoco;
    int cantidad = Mathf.Min(24, Mathf.FloorToInt(acumulador));
    acumulador -= cantidad;
    for (int i = 0; i < cantidad; i++)
    {
      int f = siguienteFoco;
      siguienteFoco = (siguienteFoco + 1) % Focos;
      float vigor = vigorFoco[f];
      float azar = Random.value;
      float ancho = Mathf.Lerp(AnchoMin, AnchoMax, azar) * vigor * tamCasilla;
      float alto = Mathf.Lerp(AltoMin, AltoMax, azar) * vigor * tamCasilla;
      float salida = (Random.value - .5f) * .10f * tamCasilla;
      var parametros = new ParticleSystem.EmitParams
      {
        position = centro + focos[f] + new Vector3(salida, alto * .36f, (Random.value - .5f) * .05f * tamCasilla),
        velocity = new Vector3(salida * .25f, alto * Mathf.Lerp(.16f, .26f, Random.value), 0),
        startSize3D = new Vector3(ancho, alto, 1f),
        startLifetime = Mathf.Lerp(.30f, .65f, Random.value) / RitmoLlama * .62f,
        startColor = new Color(Random.value, 1, 1, Mathf.Lerp(.80f, 1f, vigor))
      };
      sistema.Emit(parametros, 1);
    }
  }
}
