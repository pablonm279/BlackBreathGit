using UnityEngine;

/// <summary>
/// VFX procedurales sutiles del Canalizador que no tenian capa propia. Paleta: azul y violeta arcano.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class CanalizadorVfx
{
  private static readonly Color Azul = new Color(0.4f, 0.62f, 1f);
  private static readonly Color Violeta = new Color(0.62f, 0.42f, 1f);
  private static readonly Color Blanco = new Color(0.9f, 0.95f, 1f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  /// <summary>Tajo diagonal de energia con chispas arcanas sobre cada afectado.</summary>
  public static void HojaDeEnergia(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);

    // Diagonal que cae hacia el lado del atacante.
    Vector3 arriba = pecho + new Vector3(-frente * cas * 0.3f * esc, cas * 0.4f * esc, 0f);
    Vector3 abajo = pecho + new Vector3(frente * cas * 0.3f * esc, -cas * 0.4f * esc, 0f);

    if (resultado <= 0)
    {
      // La hoja pasa de largo: tajo corto y tenue.
      VfxKit.Linea(arriba, Vector3.Lerp(arriba, abajo, 0.5f), Azul, 0.04f, 0.18f, 0.28f);
      VfxKit.Rafaga(pecho, Azul, Violeta, 2, new VfxKit.Particulas { radio = 0.06f, velMin = 0.3f, velMax = 0.7f, tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.25f, vidaMax = 0.4f, alphaPico = 0.6f });
      return;
    }

    float k = Fuerza(resultado);
    VfxKit.Linea(arriba, abajo, Violeta, 0.105f, 0.3f, 0.32f);
    VfxKit.Linea(arriba, abajo, Blanco, 0.038f, 0.24f, 1f);
    VfxKit.Destello(pecho, Azul, 0.15f, 0.55f * k, 0.25f, 0.26f);
    VfxKit.AnilloVertical(pecho, Violeta, 0.15f, 0.65f * k, 0.3f, 0.22f);
    VfxKit.Rafaga(pecho, Blanco, Azul, Mathf.RoundToInt(6 * k), new VfxKit.Particulas
    {
      radio = 0.07f, velMin = 0.4f, velMax = 1.2f, tamMin = 0.018f, tamMax = 0.04f,
      vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 0.3f, alphaPico = 0.8f
    });
  }
  // ------------------------------------------------------------------ Sifon Arcano

  /// <summary>Lanzamiento: un hilo de energia une al Canalizador con el objetivo y se instala el lazo persistente.</summary>
  public static void SifonCast(Unidad canalizador, Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 origen = VfxKit.PuntoSalida(canalizador);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 pies = VfxKit.Pies(objetivo);

    // Descarga inicial y carga en la mano.
    VfxKit.Destello(origen, Azul, 0.15f, 0.55f, 0.3f, 0.3f);
    VfxKit.Linea(origen, pecho, Violeta, 0.08f, 0.35f, 0.3f);
    VfxKit.Linea(origen, pecho, Blanco, 0.026f, 0.26f, 0.95f);

    // El objetivo "se cierra": anillos que se contraen y motas que se hunden hacia su pecho.
    VfxKit.AnilloVertical(pecho, Azul, 1.0f, 0.3f, 0.45f, 0.3f, 0.1f);
    VfxKit.AnilloSuelo(pies, Violeta, 1.2f, 0.5f, 0.55f, 0.24f, 0.1f);
    VfxKit.Rafaga(pecho, Azul, Violeta, 7, new VfxKit.Particulas
    {
      radio = 0.5f, velMin = -1.1f, velMax = -0.6f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.5f, alphaPico = 0.8f
    }, 0.1f);

    SifonHiloFx.Crear(objetivo, canalizador);
  }

  /// <summary>El objetivo resiste el sifon: el lazo rebota en un destello violeta.</summary>
  public static void SifonResistido(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    VfxKit.AnilloVertical(pecho, Violeta, 0.3f, 1.0f, 0.35f, 0.26f);
    VfxKit.Rafaga(pecho, Blanco, Violeta, 5, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.5f, velMax = 1.2f, tamMin = 0.018f, tamMax = 0.04f,
      vidaMin = 0.25f, vidaMax = 0.45f, alphaPico = 0.7f
    });
  }

  /// <summary>Cada tic: la energia sube por el hilo hacia el Canalizador y este la absorbe.</summary>
  public static void SifonTick(Unidad objetivo, Unidad canalizador)
  {
    if (objetivo == null) { return; }

    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    VfxKit.Destello(pecho, Violeta, 0.2f, 0.8f, 0.3f, 0.3f);
    VfxKit.Rafaga(pecho, Azul, Blanco, 5, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f,
      vidaMin = 0.3f, vidaMax = 0.5f, alphaPico = 0.8f
    });

    SifonHiloFx hilo = objetivo.GetComponent<SifonHiloFx>();
    if (hilo != null) { hilo.Pulso(); }

    if (canalizador != null)
    {
      Vector3 destino = VfxKit.Pecho(canalizador, 0.55f);
      VfxKit.Destello(destino, Azul, 0.2f, 0.7f, 0.35f, 0.26f, 0.35f);
      VfxKit.AnilloSuelo(VfxKit.Pies(canalizador), Azul, 0.3f, 0.9f, 0.5f, 0.18f, 0.35f);
    }
  }

  /// <summary>El objetivo cae y el Canalizador se carga de la energia absorbida.</summary>
  public static void SifonAbsorcion(Unidad canalizador)
  {
    if (canalizador == null) { return; }

    Vector3 pies = VfxKit.Pies(canalizador);
    Vector3 pecho = VfxKit.Pecho(canalizador, 0.55f);
    VfxKit.AnilloSuelo(pies, Azul, 0.3f, 1.3f, 0.7f, 0.26f);
    VfxKit.Columna(pies, Azul, 0.6f, 1.3f, 0.8f, 0.2f);
    VfxKit.Destello(pecho, Blanco, 0.25f, 0.9f, 0.5f, 0.28f);
    VfxKit.Rafaga(pies, Blanco, Azul, 9, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.3f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.8f, vidaMax = 1.3f, alphaPico = 0.8f, ascenso = 0.6f
    });
  }
}

/// <summary>
/// Hilo de energia persistente entre el objetivo sifonado y el Canalizador: cinta tenue que ondula con pulsos
/// que viajan hacia el Canalizador. Dura mientras el objetivo tenga la reaccion Sifon Arcano.
/// </summary>
public class SifonHiloFx : MonoBehaviour
{
  private const int Puntos = 16;
  private const int CantidadPulsos = 3;

  private Unidad objetivo;
  private Unidad canalizador;
  private GameObject raiz;
  private LineRenderer linea;
  private SpriteRenderer[] pulsos;
  private float alpha;
  private float tiempo;
  private float refuerzo;
  private float proximoChequeo;
  private bool terminando;

  public static SifonHiloFx Crear(Unidad objetivo, Unidad canalizador)
  {
    if (objetivo == null) { return null; }

    SifonHiloFx existente = objetivo.GetComponent<SifonHiloFx>();
    if (existente != null) { existente.terminando = false; return existente; }

    SifonHiloFx fx = objetivo.gameObject.AddComponent<SifonHiloFx>();
    fx.Iniciar(objetivo, canalizador);
    return fx;
  }

  private void Iniciar(Unidad unidadObjetivo, Unidad unidadCanalizador)
  {
    objetivo = unidadObjetivo;
    canalizador = unidadCanalizador;
    float cas = VfxKit.Cas;

    raiz = new GameObject("SifonHilo");
    linea = raiz.AddComponent<LineRenderer>();
    Shader shader = ShaderCache.Find("Sprites/Default");
    if (shader != null) { linea.sharedMaterial = new Material(shader); }
    linea.useWorldSpace = true;
    linea.positionCount = Puntos;
    linea.numCapVertices = 3;
    linea.alignment = LineAlignment.View;
    linea.widthMultiplier = cas * 0.03f;
    linea.sortingLayerID = 0;

    pulsos = new SpriteRenderer[CantidadPulsos];
    for (int i = 0; i < CantidadPulsos; i++)
    {
      GameObject go = new GameObject("Pulso" + i);
      go.transform.SetParent(raiz.transform, false);
      SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
      sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
      sr.sortingLayerID = 0;
      sr.color = new Color(0.7f, 0.85f, 1f, 0f);
      go.transform.localScale = new Vector3(cas * 0.11f, cas * 0.11f, 1f);
      pulsos[i] = sr;
    }

    GulekGulVfx.AlFrente(raiz);
    Actualizar();
  }

  public void Pulso()
  {
    refuerzo = 1f;
  }

  private Vector3 PuntoEnCurva(Vector3 a, Vector3 b, float s, float cas)
  {
    Vector3 p = Vector3.Lerp(a, b, s);
    float arco = Mathf.Sin(s * Mathf.PI);
    p.y += arco * cas * 0.35f;
    p.y += Mathf.Sin(s * 11f - tiempo * 5f) * cas * 0.015f * arco;
    return p;
  }

  private void Actualizar()
  {
    if (objetivo == null || canalizador == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 a = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 b = VfxKit.PuntoSalida(canalizador);

    for (int i = 0; i < Puntos; i++)
    {
      linea.SetPosition(i, PuntoEnCurva(a, b, i / (Puntos - 1f), cas));
    }

    float intensidad = alpha * (0.2f + 0.35f * refuerzo);
    linea.startColor = new Color(0.55f, 0.45f, 1f, intensidad);
    linea.endColor = new Color(0.4f, 0.7f, 1f, intensidad * 1.3f);
    linea.widthMultiplier = cas * (0.026f + 0.02f * refuerzo);

    for (int i = 0; i < pulsos.Length; i++)
    {
      float velocidad = 0.45f + refuerzo * 1.1f;
      float s = Mathf.Repeat(tiempo * velocidad + i / (float)pulsos.Length, 1f);
      pulsos[i].transform.position = PuntoEnCurva(a, b, s, cas);
      pulsos[i].color = new Color(0.72f, 0.86f, 1f, Mathf.Sin(s * Mathf.PI) * (0.35f + 0.4f * refuerzo) * alpha);
    }
  }

  private void Update()
  {
    if (objetivo == null || canalizador == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    tiempo += Time.deltaTime;
    refuerzo = Mathf.MoveTowards(refuerzo, 0f, Time.deltaTime * 1.2f);

    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (objetivo.GetComponent<ReaccionSifonArcano>() == null || objetivo.HP_actual <= 0f || canalizador.HP_actual <= 0f)
      {
        terminando = true;
      }
    }

    alpha = Mathf.MoveTowards(alpha, terminando ? 0f : 1f, Time.deltaTime * (terminando ? 1.4f : 2.5f));
    Actualizar();

    if (terminando && alpha <= 0.005f) { Destroy(this); }
  }

  private void OnDestroy()
  {
    if (raiz != null) { Destroy(raiz); }
  }
}

