using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class IARayoNecrotico : IAHabilidad
{
  [SerializeField] Transform puntoDisparo;

  const int TipoDanioNecrotico = 9;
  const int DadosCantidad = 2;
  const int DadosCaras = 10;
 
  const float DuracionLinea = 0.42f;
  const float AnchoLinea = 0.15f; // Incluye el resplandor de ambos bordes.
  const int SegmentosLinea = 9;
  const float DesvioMaximo = 0.095f;

  static Material materialRayo;
  static AnimationCurve curvaAncho;

  void Awake()
  {
    nombre = "Rayo Necrótico";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 2;
    esMelee = false;
    hAlcance = 5;
    hCooldownMax = 0;
    esHostil = true;
    origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
    prioridad = 0;
    costoAP = 3;
    afectaObstaculos = false;

    hActualCooldown = 0;
  }

  void Start()
  {
    prioridad = 0;
  }

  public async override Task ActivarHabilidad()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = Usuario.GetComponent<Unidad>();
    }

    object objetivo = EstablecerObjetivoPrioritario();
    if (objetivo == null)
    {
      return;
    }

    scEstaUnidad.CambiarAPActual(-costoAP);
    scEstaUnidad.ReproducirAnimacionAtaque();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Rayo", .45f);

    PrepararInicioAnimacion(null, objetivo);

    await BattleManager.DelayCombateAsync(450);

    AplicarEfectosHabilidad(objetivo);

    await BattleManager.DelayCombateAsync(250);
  }

  public override void EjecutarEfectosHabilidad(object obj)
  {
    if (!(obj is Unidad unidadObjetivo))
    {
      return;
    }

    DibujarRayo(unidadObjetivo);

    float danio = TiradaDeDados.TirarDanio(scEstaUnidad, DadosCantidad, DadosCaras);
    danio = danio / 100f * (100 + scEstaUnidad.mod_DanioPorcentaje);

    unidadObjetivo.RecibirDanio(danio, TipoDanioNecrotico, false, scEstaUnidad);
    unidadObjetivo.AplicarDebuffPorAtaquesreiterados(1);

    BattleManager.Instance?.EscribirLog(
      $"{scEstaUnidad.uNombre} {TRADU.i.Traducir("desata un rayo necrótico sobre")} {unidadObjetivo.uNombre}.");
  }

  public override object EstablecerObjetivoPrioritario()
  {
    Unidad unidadPropia = scEstaUnidad ?? gameObject.GetComponent<Unidad>();
    if (unidadPropia == null)
    {
      return null;
    }

    List<Unidad> unidades = objPosibles.OfType<Unidad>()
      .OrderBy(u => u.CasillaPosicion.posX)
      .ThenBy(u => Mathf.Abs(u.CasillaPosicion.posY - unidadPropia.CasillaPosicion.posY))
      .ToList();

    return unidades.FirstOrDefault();
  }

  void DibujarRayo(Unidad objetivo)
  {
    Vector3 origen = VfxKit.PuntoSalida(scEstaUnidad);
    Vector3 destino = VfxKit.PuntoEntrada(objetivo);

    GameObject lineaGO = new GameObject("VFX_RayoNecrotico");
    EnemigoSoporteVfx.RayoNecrotico(scEstaUnidad, objetivo);
    if (BattleManager.Instance != null)
    {
      lineaGO.transform.SetParent(BattleManager.Instance.transform, true);
    }

    LineRenderer lineRenderer = lineaGO.AddComponent<LineRenderer>();
    lineRenderer.useWorldSpace = true;
    lineRenderer.alignment = LineAlignment.View;
    lineRenderer.sharedMaterial = ObtenerMaterial();
    lineRenderer.widthCurve = ObtenerCurvaAncho();
    lineRenderer.widthMultiplier = AnchoLinea;
    lineRenderer.positionCount = SegmentosLinea;
    lineRenderer.textureMode = LineTextureMode.Stretch;
    lineRenderer.numCapVertices = 0;
    lineRenderer.numCornerVertices = 4;
    lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    lineRenderer.receiveShadows = false;

    StartCoroutine(AnimarLinea(lineRenderer, origen, destino));
  }

  IEnumerator AnimarLinea(LineRenderer lineRenderer, Vector3 origen, Vector3 destino)
  {
    float tiempo = 0f;
    Vector3[] puntos = new Vector3[SegmentosLinea];

    while (lineRenderer != null && tiempo < DuracionLinea)
    {
      if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva)
      {
        yield return null;
        continue;
      }
      tiempo += Time.deltaTime;
      float progreso = Mathf.Clamp01(tiempo / DuracionLinea);
      float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, 1f, progreso));

      GenerarPuntos(puntos, origen, destino, tiempo);
      lineRenderer.SetPositions(puntos);
      lineRenderer.widthMultiplier = AnchoLinea * Mathf.Lerp(.68f, 1f, alpha);

      Color inicio = new Color(.8f, 1f, .94f, alpha);
      Color fin = new Color(1f, 1f, .86f, alpha);
      lineRenderer.startColor = inicio;
      lineRenderer.endColor = fin;

      yield return null;
    }

    if (lineRenderer != null)
    {
      Destroy(lineRenderer.gameObject);
    }
  }

  static Material ObtenerMaterial()
  {
    if (materialRayo == null)
    {
      Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Additive");
      if (shader == null)
      {
        shader = ShaderCache.Find("Sprites/Default");
      }

      materialRayo = new Material(shader);
      materialRayo.name = "Mat_RayoNecrotico";

      // Un solo trazo con filamento claro y bordes verdes que se apagan hacia afuera.
      const int alto = 64;
      Texture2D perfil = new Texture2D(1, alto, TextureFormat.RGBA32, false, true)
      {
        name = "Perfil_RayoNecrotico",
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear
      };
      for (int y = 0; y < alto; y++)
      {
        float d = Mathf.Abs(2f * y / (alto - 1f) - 1f);
        float nucleo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.13f, .36f, d));
        Color color = Color.Lerp(new Color(.015f, .8f, .28f), new Color(.56f, 1f, .76f), nucleo);
        color.a = Mathf.Lerp(.62f * (1f - d) * (1f - d), 1f, nucleo);
        perfil.SetPixel(0, y, color);
      }
      perfil.Apply(false, true);
      materialRayo.mainTexture = perfil;

      if (materialRayo.HasProperty("_TintColor"))
      {
        materialRayo.SetColor("_TintColor", new Color(.78f, 1f, .8f, .9f));
      }

      if (materialRayo.HasProperty("_EmissionColor"))
      {
        materialRayo.EnableKeyword("_EMISSION");
        materialRayo.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 0.6f) * 3f);
      }
    }
    return materialRayo;
  }

  static AnimationCurve ObtenerCurvaAncho()
  {
    if (curvaAncho == null)
    {
      curvaAncho = new AnimationCurve(
        new Keyframe(0f, 1f, 0f, 0f),
        new Keyframe(0.2f, 1.1f, 0f, 0f),
        new Keyframe(0.7f, 0.92f, 0f, 0f),
        new Keyframe(1f, 0.72f, 0f, 0f));
    }

    return curvaAncho;
  }

  static void GenerarPuntos(Vector3[] puntos, Vector3 origen, Vector3 destino, float tiempo)
  {
    Vector3 direccion = destino - origen;
    Vector3 normal = Vector3.Cross(direccion.normalized, Vector3.up);
    if (normal.sqrMagnitude < 0.001f)
    {
      normal = Vector3.Cross(direccion.normalized, Vector3.right);
    }
    normal.Normalize();
    Vector3 binormal = Vector3.Cross(direccion.normalized, normal).normalized;

    puntos[0] = origen;
    puntos[SegmentosLinea - 1] = destino;
    for (int i = 1; i < SegmentosLinea - 1; i++)
    {
      float t = i / (float)(SegmentosLinea - 1);
      Vector3 basePoint = Vector3.Lerp(origen, destino, t);
      float intensidad = Mathf.Sin(t * Mathf.PI) * DesvioMaximo;

      float fase = i * 2.4f + .85f * Mathf.Sin(i * 4f);
      Vector3 offset = normal * (.55f * Mathf.Sin(fase + tiempo * 39f))
        + binormal * (.72f * Mathf.Sin(fase - tiempo * 52f));
      puntos[i] = basePoint + offset * intensidad;
    }
  }
}



