using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// VFX de Caricia del Bosque.
/// Complementa los prefabs existentes sin modificar sus recursos compartidos.
/// </summary>
public static class DriadaQuemadaVFX
{
  public static void CrearCuracion(Unidad objetivo)
  {
    if (objetivo == null)
    {
      return;
    }

    CrearMotor("VFX_DriadaQuemada_Curacion").IniciarCuracion(
      ObtenerPuntoSuelo(objetivo),
      objetivo.bGrande ? 1.25f : 1f);
  }

  private static MotorVFXDriadaQuemada CrearMotor(string nombre)
  {
    GameObject go = new GameObject(nombre);
    if (BattleManager.Instance != null)
    {
      go.transform.SetParent(BattleManager.Instance.transform, true);
    }
    return go.AddComponent<MotorVFXDriadaQuemada>();
  }

  private static Vector3 ObtenerPuntoSuelo(Unidad objetivo)
  {
    return objetivo.transform.position + Vector3.up * 0.04f;
  }
}

public sealed class MotorVFXDriadaQuemada : MonoBehaviour
{
  private const int OrdenVFX = 380;
  private const int SegmentosAnillo = 36;

  public void IniciarCuracion(Vector3 centro, float escala)
  {
    StartCoroutine(AnimarCuracion(centro, escala));
  }

  private IEnumerator AnimarCuracion(Vector3 centro, float escala)
  {
    Color verde = new Color(0.24f, 0.52f, 0.12f, 1f);
    Color dorado = new Color(0.72f, 0.78f, 0.24f, 1f);
    LineRenderer anilloInterior = CrearLinea("AnilloCuracionInterior", SegmentosAnillo, true, 0.009f);
    LineRenderer anilloExterior = CrearLinea("AnilloCuracionExterior", SegmentosAnillo, true, 0.012f);
    LineRenderer[] brotes = new LineRenderer[6];
    for (int i = 0; i < brotes.Length; i++)
    {
      brotes[i] = CrearLinea("BroteCuracion_" + i, 4, false, 0.008f);
    }
    CrearMotas(centro, verde, dorado, 13, 0.28f * escala, 0.014f, 0.038f, 0.34f);

    float tiempo = 0f;
    const float duracion = 1.18f;
    while (tiempo < duracion)
    {
      tiempo += Time.deltaTime;
      float t = Mathf.Clamp01(tiempo / duracion);
      float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.30f));
      float salida = 1f - Mathf.SmoothStep(0.62f, 1f, t);
      float pulso = 0.92f + Mathf.Sin(t * Mathf.PI) * 0.08f;

      ActualizarAnillo(anilloInterior, centro, 0.20f * escala * entrada * pulso, -tiempo, 0.003f);
      ActualizarAnillo(anilloExterior, centro, 0.34f * escala * entrada * pulso, tiempo * 0.65f, 0.006f);
      AplicarColor(anilloInterior, dorado, salida * 0.26f);
      AplicarColor(anilloExterior, verde, salida * 0.20f);

      for (int i = 0; i < brotes.Length; i++)
      {
        float angulo = i / (float)brotes.Length * Mathf.PI * 2f + tiempo * 0.22f;
        Vector3 radial = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
        Vector3 tangente = Vector3.Cross(Vector3.up, radial);
        Vector3 baseBrote = centro + radial * (0.11f + (i % 2) * 0.05f) * escala;
        for (int p = 0; p < brotes[i].positionCount; p++)
        {
          float tramo = p / (float)(brotes[i].positionCount - 1);
          brotes[i].SetPosition(
            p,
            baseBrote
              + tangente * Mathf.Sin(tramo * Mathf.PI) * 0.035f * entrada
              + radial * tramo * 0.025f
              + Vector3.up * tramo * (0.16f + (i % 3) * 0.035f) * entrada);
        }
        AplicarColor(brotes[i], Color.Lerp(verde, dorado, 0.55f), salida * 0.32f);
      }
      yield return null;
    }

    Destroy(gameObject);
  }

  private LineRenderer CrearLinea(string nombre, int puntos, bool cerrada, float ancho)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(transform, false);
    LineRenderer linea = go.AddComponent<LineRenderer>();
    linea.useWorldSpace = true;
    linea.alignment = LineAlignment.View;
    linea.material = ArbolLamentosVFX.ObtenerMaterialLinea();
    linea.positionCount = puntos;
    linea.loop = cerrada;
    linea.widthMultiplier = ancho;
    linea.numCapVertices = 3;
    linea.numCornerVertices = 3;
    linea.shadowCastingMode = ShadowCastingMode.Off;
    linea.receiveShadows = false;
    linea.sortingLayerID = SortingLayer.NameToID("UI3D");
    linea.sortingOrder = OrdenVFX;
    return linea;
  }

  private static void ActualizarAnillo(LineRenderer anillo, Vector3 centro, float radio, float fase, float ondulacion)
  {
    for (int i = 0; i < anillo.positionCount; i++)
    {
      float angulo = i / (float)anillo.positionCount * Mathf.PI * 2f;
      float variacion = Mathf.Sin(angulo * 5f + fase * 4f) * ondulacion;
      anillo.SetPosition(
        i,
        centro + new Vector3(Mathf.Cos(angulo) * (radio + variacion), variacion * 0.35f, Mathf.Sin(angulo) * (radio + variacion)));
    }
  }

  private static void AplicarColor(LineRenderer linea, Color color, float alpha)
  {
    linea.startColor = new Color(color.r, color.g, color.b, alpha);
    linea.endColor = new Color(color.r * 0.64f, color.g * 0.64f, color.b * 0.64f, alpha * 0.55f);
  }

  private void CrearMotas(
    Vector3 centro,
    Color principal,
    Color brillo,
    int cantidad,
    float radio,
    float tamanoMin,
    float tamanoMax,
    float ascenso)
  {
    GameObject go = new GameObject("Motas");
    go.transform.SetParent(transform, false);
    go.transform.position = centro;
    ParticleSystem particulas = go.AddComponent<ParticleSystem>();
    particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

    ParticleSystem.MainModule main = particulas.main;
    main.duration = 0.55f;
    main.loop = false;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.52f, 0.92f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.06f);
    main.startSize = new ParticleSystem.MinMaxCurve(tamanoMin, tamanoMax);
    main.startColor = new ParticleSystem.MinMaxGradient(principal, brillo);
    main.simulationSpace = ParticleSystemSimulationSpace.World;

    ParticleSystem.EmissionModule emision = particulas.emission;
    emision.rateOverTime = 0f;
    emision.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });

    ParticleSystem.ShapeModule forma = particulas.shape;
    forma.shapeType = ParticleSystemShapeType.Circle;
    forma.radius = radio;
    forma.rotation = new Vector3(90f, 0f, 0f);

    ParticleSystem.VelocityOverLifetimeModule velocidad = particulas.velocityOverLifetime;
    velocidad.enabled = true;
    velocidad.space = ParticleSystemSimulationSpace.World;
    velocidad.y = new ParticleSystem.MinMaxCurve(ascenso * 0.65f, ascenso);

    ParticleSystem.ColorOverLifetimeModule colorVida = particulas.colorOverLifetime;
    colorVida.enabled = true;
    Gradient gradiente = new Gradient();
    gradiente.SetKeys(
      new[] { new GradientColorKey(brillo, 0f), new GradientColorKey(principal, 1f) },
      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.52f, 0.18f), new GradientAlphaKey(0f, 1f) });
    colorVida.color = new ParticleSystem.MinMaxGradient(gradiente);

    ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
    renderer.renderMode = ParticleSystemRenderMode.Billboard;
    renderer.alignment = ParticleSystemRenderSpace.View;
    renderer.material = ArbolLamentosVFX.ObtenerMaterialParticula();
    renderer.sortingLayerID = SortingLayer.NameToID("UI3D");
    renderer.sortingOrder = OrdenVFX + 2;
    particulas.Play();
  }
}

// La Dríada y el Treant comparten el agarre. Ardiendo conserva su propio efecto.
public sealed class EnredaderaBosqueFx : GraficoBosqueFx
{
  bool maderaLamentos;

  public static GameObject Crear(Unidad unidad, GameObject prefab, bool maderaLamentos = false)
  {
    // La resistencia al estado se resuelve después de la tirada de salvación.
    if (!unidad || !unidad.gameObject.activeInHierarchy || unidad.estado_inmovil <= 0) return null;
    var fx = SobreUnidad<EnredaderaBosqueFx>(unidad.transform, unidad, 5);
    fx.maderaLamentos = maderaLamentos;
    CopiarSonido(prefab, fx.canvas.gameObject);
    return fx.canvas.gameObject;
  }

  protected override void Update()
  {
    if (!objetivo || objetivo.estado_inmovil <= 0)
    {
      Destroy(canvas.gameObject);
      return;
    }
    base.Update();
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    float pulso = AccessibilitySettings.ReduceFlashes ? .5f : .5f + .5f * Mathf.Sin(tiempo * 2.75f);
    float brote = Mathf.SmoothStep(0f, 1f, tiempo / .18f);
    Vector2 suelo = Vector2.down * .48f;
    Estampa(vh, Humo, suelo, Vector2.right * (.83f * brote), .18f, new Color(.38f,.30f,.22f,.85f));
    // Terrones expulsados por las dos raíces al abrirse paso.
    if (tiempo < .52f)
    {
      for (int i = 0; i < 14; i++)
      {
        float u = Mathf.Clamp01(tiempo / (.32f + .047f * (i % 5)));
        float lado = (i % 2 == 0 ? 1 : -1);
        Vector2 p = suelo + new Vector2(lado * (.19f + u * (.09f + .16f * Mathf.Abs(Mathf.Sin(i)))),
          u * (1f - u) * (.38f + .37f * Mathf.Abs(Mathf.Cos(i * 3.7f))));
        Vector2 d = new Vector2(Mathf.Sin(i + u * 8f), Mathf.Cos(i + u * 8f)) * .027f;
        Astilla(vh, p, d * 1.46f, .015f, new Color(.68f,.60f,.51f,1f-u));
      }
    }

    for (int lado = -1; lado <= 1; lado += 2)
    {
      float avance = Mathf.SmoothStep(0, 1, (tiempo - (lado < 0 ? 0f : .085f)) / .54f);
      if (avance <= 0f) continue;
      float cierre = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.37f, .71f, tiempo));
      float radio = .315f - .068f * cierre - .009f * pulso;
      Vector2 Posicion(float u)
      {
        float giro = u * 8.35f + lado * .19f;
        float x = radio * Mathf.Cos(giro) * (1f - .28f * u) + .016f * Mathf.Sin(u * 23f + lado);
        x += (.064f - .024f * lado) * (1f - Mathf.SmoothStep(0, 1, u * 6f));
        float y = -.486f + (.526f + lado * .014f) * u - .015f * Mathf.Sin(giro) + .011f * Mathf.Sin(u * 18f);
        return new Vector2(x * lado, y);
      }

      // Recorrer el tallo por su longitud para que las espinas no patinen al crecer.
      const int tramos = 80;
      Vector2 anterior = Posicion(0);
      float longitud = 0f;
      for (int j = 0; j <= tramos; j++)
      {
        float u = Mathf.Min(avance, j / (float)tramos);
        Vector2 p = Posicion(u);
        longitud += Vector2.Distance(anterior, p);
        anterior = p;
        Vector2 tangente = (Posicion(u + .015f) - Posicion(u - .015f)).normalized;
        Vector2 normal = new Vector2(-tangente.y, tangente.x);
        float curva = Vector2.Distance(tangente, (Posicion(u + .03f) - p).normalized);
        float radioTallo = (.108f - .036f * u) * (1f + .048f * pulso) / (1f + curva * .84f);
        Vector2 d = normal * radioTallo * Mathf.SmoothStep(0, 1, (avance - u) * 10f);
        float s = Mathf.Clamp01(longitud / 1.33f);
        float x = Mathf.Lerp(24f, 1230f, lado < 0 ? s : 1f - s);
        float luz = .79f + .15f * pulso + .06f * Mathf.Cos(u * 13f - tiempo * 2f);
        Color tono = maderaLamentos
          ? new Color(luz, luz * .87f, luz * .69f, 1f)
          : new Color(luz, luz, luz * .9f, 1f);
        int n = vh.currentVertCount;
        vh.AddVert(p - d, tono, UV(x, 1068));
        vh.AddVert(p + d, tono, UV(x, 858));
        if (j > 0)
        {
          vh.AddTriangle(n-2, n-1, n);
          vh.AddTriangle(n, n-1, n+1);
        }
        if (u >= avance) break;
      }
    }
  }
}

// ArrowFlight sigue resolviendo el viaje, el contacto y la continuación de los fallos.
public sealed class EspinasDriadaFx : GraficoBosqueFx
{
  ArrowFlight vuelo;
  Vector2 rumbo;
  float progreso, potencia;
  Quaternion vista;

  public static void Lanzar(ArrowFlight vuelo)
  {
    var fx = CrearMalla<EspinasDriadaFx>(vuelo.transform, VfxKit.Cas);
    fx.vuelo = vuelo;
    fx.vista = Camera.main ? Camera.main.transform.rotation : Quaternion.identity;
    fx.Orientar();
    RenderOrderHelper.ForzarProyectilAlFrente(vuelo.gameObject);
  }

  void LateUpdate()
  {
    if (vuelo) Orientar();
  }

  void Orientar()
  {
    canvas.transform.rotation = vista;
    rumbo = ((Vector2)(Quaternion.Inverse(vista) * vuelo.transform.forward)).normalized;
    if (!vuelo.startMarker || !vuelo.endMarker) return;
    Vector3 origen = vuelo.startMarker.position;
    Vector3 viaje = vuelo.endMarker.position - origen;
    progreso = Mathf.Clamp01(Vector3.Dot(vuelo.transform.position - origen, viaje) / Mathf.Max(.0001f, viaje.sqrMagnitude));
    SetVerticesDirty();
  }

  public static void Impacto(Unidad atacante, Vector3 punto, int resultado)
  {
    if (resultado <= 0) return;
    var fx = CrearMalla<EspinasDriadaFx>(null, VfxKit.Cas);
    fx.canvas.transform.position = punto;
    fx.vista = Camera.main ? Camera.main.transform.rotation : Quaternion.identity;
    fx.canvas.transform.rotation = fx.vista;
    fx.rumbo = ((Vector2)(Quaternion.Inverse(fx.vista) * (punto - VfxKit.PuntoSalida(atacante)))).normalized;
    fx.potencia = resultado == 3 ? 1.25f : resultado == 1 ? .67f : 1f;
    RenderOrderHelper.ForzarProyectilAlFrente(fx.canvas.gameObject);
  }

  protected override void Update()
  {
    base.Update();
    if (!vuelo && tiempo > .52f) Destroy(canvas.gameObject);
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    Vector2 normal = new Vector2(-rumbo.y, rumbo.x);
    float t = Mathf.Clamp01(tiempo / .52f);
    float alpha = vuelo ? 1f : 1f - Mathf.SmoothStep(0, 1, t);
    float abanico = vuelo ? Mathf.Sin(Mathf.PI * progreso) : 0f;
    if (!vuelo)
    {
      float salida = 1f - (1f - t) * (1f - t);
      Estampa(vh, Humo, Vector2.zero, Vector2.right * (.38f + t * .46f), .54f, new Color(.83f,.62f,.45f,alpha * .63f));
      for (int i = 0; i < 19; i++)
      {
        float a = i * 2.39996f;
        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        Vector2 p = (dir * (.07f + salida * (.17f + (i % 5) * .07f)) + rumbo * (.13f * salida)
          - Vector2.up * (.47f * t * t)) * potencia;
        Astilla(vh, p, dir * (.093f * alpha), .021f * alpha, new Color(1f,.92f,.81f,alpha));
      }
    }
    // Tres espinas de espino seco, abiertas en vuelo y clavadas en ángulos distintos.
    for (int i = -1; i <= 1; i++)
    {
      float angulo = vuelo ? .33f - progreso * .69f : -.36f;
      Vector2 dir = (rumbo + normal * (i * angulo)).normalized;
      Vector2 punta = normal * (i * (.095f + abanico * .155f));
      punta += rumbo * (vuelo ? -Mathf.Abs(i) * abanico * (.16f + .06f * i) : .074f + .15f * t);
      float largo = (i == 0 ? .61f : .50f + .032f * i) * (vuelo ? 1f : .82f * potencia);
      Vector2 eje = dir * largo;
      Vector2 centro = punta - eje * .5f;
      float alto = largo * (i == 1 ? -.205f : .205f);
      Estampa(vh, Pua, centro - normal * .012f, eje, alto * 1.15f, new Color(.15f,.095f,.06f,alpha * .83f));
      Estampa(vh, Pua, centro, eje, alto, new Color(1f,.98f,.90f,alpha));
    }
  }
}
