using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de la Purificadora. Paleta: oro suave, blanco calido y brasa sagrada.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class PurificadoraVfx
{
  private static readonly Color Oro = new Color(1f, 0.86f, 0.48f);
  private static readonly Color Blanco = new Color(1f, 0.97f, 0.88f);
  private static readonly Color Brasa = new Color(1f, 0.6f, 0.25f);
  private static readonly Color Cielo = new Color(0.78f, 0.9f, 1f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  /// <summary>Pilar: una columna de luz asciende desde la casilla y el suelo se ilumina un instante.</summary>
  public static void PilarDeLuz(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    float cas = VfxKit.Cas;
    VfxKit.AnilloSuelo(suelo, Oro, 0.25f, 1.1f, 0.7f, 0.24f, retraso);
    VfxKit.Columna(suelo, Blanco, 0.6f, 1.6f, 0.9f, 0.22f, retraso);
    VfxKit.Destello(suelo + new Vector3(0f, cas * 0.3f, 0f), Oro, 0.3f, 0.9f, 0.5f, 0.2f, retraso);
    VfxKit.Rafaga(suelo, Blanco, Oro, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.9f, vidaMax = 1.4f, alphaPico = 0.75f, ascenso = 0.7f
    }, retraso);
  }

  /// <summary>Salmo sobre el objetivo central: pulso amplio en el suelo, luz que sube y motas calidas.</summary>
  public static void Salmo(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    Vector3 pies = VfxKit.Pies(objetivo);
    VfxKit.AnilloSuelo(pies, Oro, 0.4f, 2.0f, 1.0f, 0.2f);
    VfxKit.AnilloSuelo(pies, Blanco, 0.3f, 1.4f, 0.9f, 0.14f, 0.15f);
    SalmoAliado(objetivo, 0f);
  }

  /// <summary>Luz suave y motas ascendentes sobre cada aliado alcanzado por el salmo.</summary>
  public static void SalmoAliado(Unidad aliado, float retraso)
  {
    if (aliado == null) { return; }

    Vector3 pies = VfxKit.Pies(aliado);
    VfxKit.Columna(pies, Oro, 0.5f, 1.1f, 0.8f, 0.14f, retraso);
    VfxKit.Rafaga(pies, Blanco, Oro, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.016f, tamMax = 0.036f, vidaMin = 0.8f, vidaMax = 1.2f, alphaPico = 0.7f, ascenso = 0.5f
    }, retraso);
  }

  /// <summary>Castigo preparado: un sello dorado desciende sobre la unidad con rayos finos de luz.</summary>
  public static void Castigar(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    Vector3 pies = VfxKit.Pies(objetivo);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    VfxKit.AnilloSuelo(pies, Oro, 1.1f, 0.55f, 0.5f, 0.26f);
    VfxKit.AnilloVertical(pecho, Oro, 0.8f, 0.4f, 0.45f, 0.22f);
    // Dos rayos finos de luz que caen sobre la unidad.
    for (int i = -1; i <= 1; i += 2)
    {
      Vector3 arriba = pies + new Vector3(i * cas * 0.12f, cas * 1.3f * esc, 0f);
      Vector3 abajo = pies + new Vector3(i * cas * 0.08f, cas * 0.15f, 0f);
      VfxKit.Linea(arriba, abajo, Blanco, 0.034f, 0.4f, 0.6f, i > 0 ? 0.05f : 0f);
    }
    VfxKit.Destello(pecho, Blanco, 0.2f, 0.6f, 0.4f, 0.2f, 0.15f);
  }

  // ------------------------------------------------------------------ Llama Divina

  /// <summary>Llama dorada con brasas que se desprenden de la bola mientras vuela.</summary>
  public static void AdornarLlama(GameObject proyectil)
  {
    if (proyectil == null) { return; }

    float cas = VfxKit.Cas;
    float escala = Mathf.Max(0.01f, proyectil.transform.lossyScale.x);

    GameObject brillo = new GameObject("Llama_Brillo");
    brillo.transform.SetParent(proyectil.transform, false);
    brillo.transform.localPosition = Vector3.zero;
    SpriteRenderer sr = brillo.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Oro.r, Oro.g, Oro.b, 0.3f);
    brillo.AddComponent<MantenerRotacionMundo>();
    brillo.transform.localScale = new Vector3(cas * 0.5f / escala, cas * 0.5f / escala, 1f);

    GameObject brasasGo = new GameObject("Llama_Brasas");
    brasasGo.transform.SetParent(proyectil.transform, false);
    brasasGo.transform.localPosition = Vector3.zero;
    ParticleSystem ps = GulekGulVfx.CrearSistema(brasasGo.transform, "Brasas", 2f, 40);
    var main = ps.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.05f, cas * 0.25f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.05f);
    main.startColor = new ParticleSystem.MinMaxGradient(Blanco, Brasa);
    main.gravityModifier = -0.15f;
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 30f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.06f;
    GulekGulVfx.AplicarGradiente(ps, Oro, 0.7f, 0.15f);
    ps.Play();
    GulekGulVfx.AlFrente(proyectil);
  }

  public static void LlamaDivina(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      // La llama se apaga contra el suelo detras del objetivo.
      Vector3 atras = pies + new Vector3(VfxKit.Frente(atacante) * cas * 0.3f, cas * 0.08f, 0f);
      VfxKit.AnilloSuelo(atras, Brasa, 0.15f, 0.55f, 0.35f, 0.18f);
      VfxKit.Rafaga(atras, Oro, Brasa, 3, new VfxKit.Particulas { radio = 0.06f, velMin = 0.2f, velMax = 0.6f, tamMin = 0.018f, tamMax = 0.036f, vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 0.4f, alphaPico = 0.6f });
      return;
    }

    float k = Fuerza(resultado);
    VfxKit.Destello(pecho, Oro, 0.2f, 0.75f * k, 0.3f, 0.3f);
    VfxKit.AnilloSuelo(pies, Oro, 0.2f, 0.9f * k, 0.5f, 0.22f);
    VfxKit.AnilloVertical(pecho, Blanco, 0.15f, 0.6f * k, 0.3f, 0.2f);
    // Lenguas de fuego: brasas que suben.
    VfxKit.Rafaga(pies + new Vector3(0f, cas * 0.1f, 0f), Oro, Brasa, Mathf.RoundToInt(8 * k), new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.18f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.025f, tamMax = 0.055f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.85f, ascenso = 0.9f, gravedad = -0.05f
    });
    GulekGulVfx.SacudirCamara(0.05f * k, 0.07f);
  }
  // ------------------------------------------------------------------ Luz Cegadora

  /// <summary>Estallido de luz en las manos de la Purificadora al lanzar (una vez por uso).</summary>
  public static void LuzCegadoraCast(Unidad purificadora)
  {
    if (purificadora == null) { return; }

    Vector3 origen = VfxKit.PuntoSalida(purificadora);
    VfxKit.Destello(origen, Blanco, 0.2f, 1.1f, 0.4f, 0.6f);
    VfxKit.Destello(origen, Oro, 0.3f, 1.7f, 0.6f, 0.26f, 0.05f);
    VfxKit.AnilloVertical(origen, Oro, 0.2f, 1.1f, 0.45f, 0.26f);
    VfxKit.Rafaga(origen, Blanco, Oro, 6, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.4f, velMax = 1.2f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.4f, vidaMax = 0.7f, alphaPico = 0.8f
    });
    GulekGulVfx.SacudirCamara(0.06f, 0.1f);
  }

  /// <summary>Rayo de luz hasta el objetivo y un destello cegador con rayos finos sobre su cabeza.</summary>
  public static void LuzCegadoraImpacto(Unidad purificadora, Unidad objetivo)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.85f);
    Vector3 origen = purificadora != null ? VfxKit.PuntoSalida(purificadora) : cabeza - new Vector3(cas, 0f, 0f);

    // Rayo desde la Purificadora.
    VfxKit.Linea(origen, cabeza, Oro, 0.15f, 0.32f, 0.4f);
    VfxKit.Linea(origen, cabeza, Blanco, 0.05f, 0.26f, 1f);

    // Destello cegador.
    VfxKit.Destello(cabeza, Blanco, 0.2f, 0.6f * esc, 0.4f, 0.85f, 0.12f);
    VfxKit.Destello(cabeza, Oro, 0.3f, 1.4f * esc, 0.55f, 0.4f, 0.12f);
    VfxKit.AnilloVertical(cabeza, Oro, 0.2f, 1.2f * esc, 0.4f, 0.16f, 0.12f);

    // Estrella de rayos finos.
    for (int i = 0; i < 6; i++)
    {
      float ang = (i / 6f) * Mathf.PI * 2f + 0.3f;
      Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
      VfxKit.Linea(cabeza + dir * cas * 0.12f, cabeza + dir * cas * 0.75f * esc, Blanco, 0.03f, 0.34f, 0.85f, 0.12f);
    }

    VfxKit.Rafaga(cabeza, Blanco, Oro, 7, new VfxKit.Particulas
    {
      radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.018f, tamMax = 0.04f,
      vidaMin = 0.45f, vidaMax = 0.8f, gravedad = -0.1f, alphaPico = 0.75f
    }, 0.12f);
  }

  /// <summary>Marca de ceguera: resplandor suave sobre los ojos mientras dure el estado Ciego.</summary>
  public static void Ceguera(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    CegueraFx fx = objetivo.GetComponent<CegueraFx>();
    if (fx != null) { fx.Reiniciar(); return; }
    objetivo.gameObject.AddComponent<CegueraFx>().Iniciar(objetivo);
  }
}

/// <summary>Resplandor tenue de luz sobre la cabeza de una unidad cegada. Se apaga sola al perder el estado Ciego.</summary>
public class CegueraFx : MonoBehaviour
{
  private Unidad unidad;
  private GameObject raiz;
  private SpriteRenderer glow;
  private ParticleSystem chispas;
  private float alpha;
  private float tiempo;
  private float fase;
  private float proximoChequeo;
  private bool terminando;

  public void Iniciar(Unidad objetivo)
  {
    unidad = objetivo;
    fase = Random.Range(0f, Mathf.PI * 2f);
    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);

    raiz = new GameObject("Ceguera_Resplandor");
    glow = raiz.AddComponent<SpriteRenderer>();
    glow.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    glow.sortingLayerID = 0;
    glow.color = new Color(1f, 0.94f, 0.75f, 0f);
    float tam = cas * 0.5f * esc;
    raiz.transform.localScale = new Vector3(tam, tam, 1f);

    GameObject ch = new GameObject("Chispas");
    ch.transform.SetParent(raiz.transform, false);
    chispas = GulekGulVfx.CrearSistema(ch.transform, "Chispas", 2f, 12);
    var main = chispas.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.03f, cas * 0.1f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.015f, cas * 0.03f);
    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.97f, 0.85f), new Color(1f, 0.86f, 0.5f));
    main.gravityModifier = -0.05f;
    var emision = chispas.emission;
    emision.enabled = true;
    emision.rateOverTime = 2.5f;
    var forma = chispas.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.14f * esc;
    GulekGulVfx.AplicarGradiente(chispas, new Color(1f, 0.92f, 0.65f), 0.6f, 0.2f);
    chispas.Play();

    GulekGulVfx.AlFrente(raiz);
    Colocar();
  }

  public void Reiniciar()
  {
    terminando = false;
  }

  private void Colocar()
  {
    raiz.transform.position = VfxKit.Pecho(unidad, 0.88f);
  }

  private void Update()
  {
    if (unidad == null) { Destroy(this); return; }
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    tiempo += Time.deltaTime;
    if (Time.time >= proximoChequeo)
    {
      proximoChequeo = Time.time + 0.2f;
      if (!unidad.TieneBuffNombre("Ciego") || unidad.HP_actual <= 0f) { terminando = true; }
    }

    alpha = Mathf.MoveTowards(alpha, terminando ? 0f : 1f, Time.deltaTime * (terminando ? 1.5f : 2.5f));
    float latido = 0.5f + 0.5f * Mathf.Sin(tiempo * 2.1f + fase);
    glow.color = new Color(1f, 0.94f, 0.75f, Mathf.Lerp(0.14f, 0.3f, latido) * alpha);
    if (chispas != null)
    {
      var emision = chispas.emission;
      emision.rateOverTime = terminando ? 0f : 2.5f;
    }
    Colocar();

    if (terminando && alpha <= 0.005f) { Destroy(this); }
  }

  private void OnDestroy()
  {
    if (raiz != null) { Destroy(raiz, 1f); }
  }
}

