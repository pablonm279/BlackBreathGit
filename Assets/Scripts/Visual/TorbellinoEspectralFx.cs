using UnityEngine;

/// <summary>
/// Torbellino espectral de la Llamada Espectral (Arbol Maldito): jirones de luz fria con estela que giran
/// alrededor del invocador, subiendo en espiral y abriendose como un embudo, sobre un vaho oscuro en el suelo.
/// Pensado sutil: pocos jirones, alpha bajo y la mitad trasera del giro mas apagada para dar profundidad.
/// Procedural, escala con la casilla, respeta la pausa de combate y se destruye solo.
/// </summary>
public class TorbellinoEspectralFx : MonoBehaviour
{
  private static readonly Color Frio = new Color(0.72f, 0.9f, 1f);
  private static readonly Color Profundo = new Color(0.35f, 0.55f, 1f);
  private static readonly Color Sombra = new Color(0.04f, 0.06f, 0.14f);

  private const int CantidadJirones = 7;
  private const float Duracion = 1.9f;

  private static Material materialEstela;

  private class Jiron
  {
    public Transform tr;
    public SpriteRenderer cabeza;
    public TrailRenderer estela;
    public float fase;        // angulo inicial (rad)
    public float vueltas;     // vueltas completas durante la vida
    public float radio;       // radio base (mundo)
    public float retraso;     // segundos
    public float vida;        // segundos
    public float alturaMax;   // mundo
    public float alpha;
  }

  private Jiron[] jirones;
  private Vector3 centro;
  private float t;

  /// <summary>Lanza el torbellino sobre la unidad. No bloquea.</summary>
  public static void Lanzar(Unidad emisor)
  {
    if (emisor == null) { return; }

    GameObject raiz = new GameObject("Vfx_TorbellinoEspectral");
    raiz.transform.position = VfxKit.Pies(emisor);
    raiz.AddComponent<TorbellinoEspectralFx>().Iniciar(VfxKit.Esc(emisor));
  }

  private void Iniciar(float esc)
  {
    float cas = VfxKit.Cas;
    centro = transform.position;
    jirones = new Jiron[CantidadJirones];

    for (int i = 0; i < CantidadJirones; i++)
    {
      Jiron j = new Jiron
      {
        fase = (i / (float)CantidadJirones) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f),
        vueltas = Random.Range(1.3f, 1.8f),
        radio = cas * Random.Range(0.42f, 0.58f) * esc,
        retraso = i * 0.07f + Random.Range(0f, 0.05f),
        vida = Random.Range(1.2f, 1.45f),
        alturaMax = cas * Random.Range(1.05f, 1.45f) * esc,
        alpha = Random.Range(0.4f, 0.6f)
      };

      GameObject go = new GameObject("Jiron");
      go.transform.SetParent(transform, false);
      j.tr = go.transform;
      j.tr.position = Posicion(j, 0f);

      SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
      sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
      sr.color = new Color(Frio.r, Frio.g, Frio.b, 0f);
      j.tr.localScale = Vector3.one * cas * 0.09f * esc;
      j.cabeza = sr;

      TrailRenderer tr = go.AddComponent<TrailRenderer>();
      tr.sharedMaterial = ObtenerMaterialEstela();
      tr.time = 0.32f;
      tr.minVertexDistance = cas * 0.015f;
      tr.widthMultiplier = cas * 0.045f * esc;
      tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
      tr.numCapVertices = 2;
      tr.alignment = LineAlignment.View;
      tr.autodestruct = false;
      tr.emitting = false;
      tr.startColor = new Color(Frio.r, Frio.g, Frio.b, 0f);
      tr.endColor = new Color(Profundo.r, Profundo.g, Profundo.b, 0f);
      j.estela = tr;

      jirones[i] = j;
    }

    // Capa de fondo: vaho oscuro que se arremolina en el suelo y un aro frio que se cierra.
    Vector3 suelo = centro + new Vector3(0f, cas * 0.08f, 0f);
    VfxKit.Humo(suelo, Sombra, 4, 0.35f * esc, 0.3f * esc, 0.5f * esc, 0.3f, 0.06f);
    VfxKit.AnilloSuelo(centro, Profundo, 1.7f * esc, 0.6f * esc, 1.1f, 0.18f);
    VfxKit.AnilloSuelo(centro, Frio, 1.2f * esc, 0.45f * esc, 0.9f, 0.12f, 0.35f);

    // Motas que el torbellino arrastra hacia adentro y arriba.
    VfxKit.Rafaga(suelo, Frio, Profundo, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.6f * esc, velMin = -0.35f, velMax = -0.15f,
      tamMin = 0.014f, tamMax = 0.03f, vidaMin = 0.8f, vidaMax = 1.2f, alphaPico = 0.6f, ascenso = 0.6f
    }, 0.15f);

    // Al cerrarse el giro: una exhalacion fria y tenue en la copa.
    float cima = cas * 1.15f * esc;
    VfxKit.Destello(centro + new Vector3(0f, cima, 0f), Frio, 0.2f, 0.8f * esc, 0.6f, 0.14f, 1.15f);
    VfxKit.Humo(centro + new Vector3(0f, cima, 0f), Sombra, 3, 0.2f * esc, 0.25f * esc, 0.4f * esc, 0.22f, 0.1f, 1.1f);

    GulekGulVfx.AlFrente(gameObject);
  }

  private void Update()
  {
    if (jirones == null) { return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    t += Time.deltaTime;

    for (int i = 0; i < jirones.Length; i++)
    {
      Jiron j = jirones[i];
      if (j == null || j.tr == null) { continue; }

      float local = t - j.retraso;
      if (local < 0f) { continue; }

      float k = Mathf.Clamp01(local / j.vida);
      j.tr.position = Posicion(j, k);
      j.estela.emitting = k < 1f;

      // Entrada rapida, salida lenta: el jiron se disuelve al llegar arriba.
      float entrada = Mathf.Clamp01(k / 0.15f);
      float salida = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, k));
      // La mitad trasera del giro (parte alta de la elipse) se ve mas apagada.
      float angulo = j.fase + k * j.vueltas * Mathf.PI * 2f;
      float frente = Mathf.Lerp(0.3f, 1f, (1f - Mathf.Sin(angulo)) * 0.5f);
      float a = j.alpha * entrada * salida * frente;

      j.cabeza.color = new Color(Frio.r, Frio.g, Frio.b, a);
      j.estela.startColor = new Color(Frio.r, Frio.g, Frio.b, a * 0.85f);
      j.estela.endColor = new Color(Profundo.r, Profundo.g, Profundo.b, 0f);
    }

    if (t >= Duracion) { Destroy(gameObject); }
  }

  /// <summary>Espiral ascendente: elipse achatada de cara a la camara que se abre al subir (embudo).</summary>
  private Vector3 Posicion(Jiron j, float k)
  {
    float subida = 1f - Mathf.Pow(1f - k, 1.6f);
    float angulo = j.fase + k * j.vueltas * Mathf.PI * 2f;
    float r = j.radio * Mathf.Lerp(0.75f, 1.25f, subida);
    float h = Mathf.Lerp(VfxKit.Cas * 0.05f, j.alturaMax, subida);
    return centro + new Vector3(Mathf.Cos(angulo) * r, h + Mathf.Sin(angulo) * r * 0.28f, 0f);
  }

  private static Material ObtenerMaterialEstela()
  {
    if (materialEstela != null) { return materialEstela; }

    Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
    if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
    if (shader == null) { return null; }

    materialEstela = new Material(shader) { name = "Vfx_EstelaEspectral" };
    if (materialEstela.HasProperty("_MainTex")) { materialEstela.mainTexture = PosturaDefensivaVFX.ObtenerSpriteSuave().texture; }
    if (materialEstela.HasProperty("_Color")) { materialEstela.color = Color.white; }
    return materialEstela;
  }
}
