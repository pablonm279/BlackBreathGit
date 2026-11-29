using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de las habilidades del Acechador. Paleta: sombra violeta, veneno verde y acero frio.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class AcechadorVfx
{
  private static readonly Color Verde = new Color(0.5f, 0.9f, 0.3f);
  private static readonly Color VerdeOscuro = new Color(0.14f, 0.4f, 0.16f);
  private static readonly Color Violeta = new Color(0.55f, 0.28f, 0.75f);
  private static readonly Color Sombra = new Color(0.08f, 0.05f, 0.12f);
  private static readonly Color Carmesi = new Color(0.85f, 0.16f, 0.2f);
  private static readonly Color Acero = new Color(0.84f, 0.88f, 0.95f);
  private static readonly Color Humo = new Color(0.44f, 0.44f, 0.52f);
  private static readonly Color Paja = new Color(1f, 0.92f, 0.55f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  // ------------------------------------------------------------------ Disparo Envenenado

  /// <summary>Brillo toxico y goteo en el virote mientras vuela.</summary>
  public static void AdornarVirote(GameObject proyectil)
  {
    if (proyectil == null) { return; }

    float cas = VfxKit.Cas;
    float escala = Mathf.Max(0.01f, proyectil.transform.lossyScale.x);

    GameObject brillo = new GameObject("Veneno_Brillo");
    brillo.transform.SetParent(proyectil.transform, false);
    brillo.transform.localPosition = Vector3.zero;
    SpriteRenderer sr = brillo.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Verde.r, Verde.g, Verde.b, 0.3f);
    brillo.AddComponent<MantenerRotacionMundo>();
    brillo.transform.localScale = new Vector3(cas * 0.4f / escala, cas * 0.14f / escala, 1f);

    GameObject gotasGo = new GameObject("Veneno_Gotas");
    gotasGo.transform.SetParent(proyectil.transform, false);
    gotasGo.transform.localPosition = Vector3.zero;
    ParticleSystem ps = GulekGulVfx.CrearSistema(gotasGo.transform, "Gotas", 2f, 30);
    var main = ps.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0f, cas * 0.1f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.015f, cas * 0.035f);
    main.startColor = new ParticleSystem.MinMaxGradient(Verde, VerdeOscuro);
    main.gravityModifier = 1.2f;
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 28f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.03f;
    GulekGulVfx.AplicarGradiente(ps, Verde, 0.7f, 0.15f);
    ps.Play();
    GulekGulVfx.AlFrente(proyectil);
  }

  public static void DisparoEnvenenado(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 punto = VfxKit.PuntoEntrada(objetivo);
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      // El virote falla: unas gotas caen al suelo detras del objetivo.
      Vector3 atras = pies + new Vector3(VfxKit.Frente(atacante) * cas * 0.3f, cas * 0.1f, 0f);
      VfxKit.Rafaga(atras, Verde, VerdeOscuro, 3, new VfxKit.Particulas
      {
        radio = 0.08f, velMin = 0.1f, velMax = 0.4f, tamMin = 0.02f, tamMax = 0.04f,
        vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 1.6f, alphaPico = 0.5f
      });
      return;
    }

    float k = Fuerza(resultado);
    VfxKit.Destello(punto, Verde, 0.15f, 0.55f * k, 0.25f, 0.26f);
    VfxKit.AnilloSuelo(pies, Verde, 0.2f, 0.75f * k, 0.5f, 0.2f);
    VfxKit.Humo(punto, VerdeOscuro, Mathf.RoundToInt(4 * k), 0.12f, 0.16f, 0.3f, 0.3f, 0.1f);
    VfxKit.Rafaga(punto, Verde, VerdeOscuro, Mathf.RoundToInt(5 * k), new VfxKit.Particulas
    {
      radio = 0.07f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.3f, alphaPico = 0.75f
    });
  }

  // ------------------------------------------------------------------ Corte Incapacitante

  public static void CorteIncapacitante(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    Vector3 piernas = VfxKit.Pecho(objetivo, 0.28f);
    float frente = VfxKit.Frente(atacante);

    if (resultado <= 0)
    {
      // Tajo corto que pasa de largo y chispas de acero.
      VfxKit.Linea(piernas + new Vector3(-frente * cas * 0.15f, 0f, 0f), piernas + new Vector3(frente * cas * 0.3f, 0f, 0f), Acero, 0.025f, 0.16f, 0.28f);
      VfxKit.Rafaga(piernas, Acero, Humo, 2, new VfxKit.Particulas { radio = 0.05f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.6f });
      return;
    }

    float k = Fuerza(resultado);
    float mitad = cas * 0.45f * esc * k;
    // Tajo bajo (a las piernas): linea clara con halo carmesi.
    VfxKit.Linea(piernas + new Vector3(-mitad * frente, 0f, 0f), piernas + new Vector3(mitad * frente, 0f, 0f), Carmesi, 0.085f, 0.28f, 0.3f);
    VfxKit.Linea(piernas + new Vector3(-mitad * frente, 0f, 0f), piernas + new Vector3(mitad * frente, 0f, 0f), Acero, 0.036f, 0.22f, 0.95f);
    VfxKit.Rafaga(piernas, Carmesi, Sombra, Mathf.RoundToInt(4 * k), new VfxKit.Particulas
    {
      radio = 0.07f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.02f, tamMax = 0.04f,
      vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.5f, alphaPico = 0.7f
    });
  }

  // ------------------------------------------------------------------ Distraer

  public static void Distraer(Unidad objetivo)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.95f);
    VfxKit.AnilloVertical(cabeza, Paja, 0.12f, 0.5f, 0.45f, 0.3f);
    VfxKit.AnilloVertical(cabeza, Paja, 0.1f, 0.38f, 0.45f, 0.22f, 0.12f);
    VfxKit.Rafaga(cabeza, Paja, Humo, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, radio = 0.16f, velMin = 0.05f, velMax = 0.2f, tamMin = 0.018f, tamMax = 0.035f,
      vidaMin = 0.6f, vidaMax = 0.9f, alphaPico = 0.6f, ascenso = 0.1f
    });
  }

  // ------------------------------------------------------------------ Bomba de Humo y Abrojos (por casilla)

  public static void BombaDeHumo(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Humo, 0.2f, 1.0f, 0.7f, 0.2f, retraso);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.2f, 0f), Humo, 6, 0.22f, 0.3f, 0.55f, 0.32f, 0.12f, retraso);
  }

  public static void ArrojarAbrojos(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Acero, 0.15f, 0.65f, 0.4f, 0.18f, retraso);
    VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.35f, 0f), Acero, Humo, 4, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.2f, velMax = 0.7f, tamMin = 0.015f, tamMax = 0.03f,
      vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 2.2f, alphaPico = 0.8f
    }, retraso);
  }
}
