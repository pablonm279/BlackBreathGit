using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de ataques enemigos genericos (tiradas de ataque). Cada estilo define color y forma
/// del golpe; los fallos muestran una version tenue y parcial.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class EnemigoVfx
{
  public enum Estilo
  {
    Mordida, MordidaArdiente, Garra, GarraCorrupta, GarraEspectral, GarraPesada,
    Mazo, Empujon, Alabarda, Hoz, Hacha, Espada, Lanza, Baston, Picotazo, Saeta, Acido, RaizFuego, Sangre,
    Daga, GarraHielo, GarraZarkil, GarraBestia, Espectral, Fatuo, Latigo, Vaina, Lengua, Espinas
  }

  private static readonly Color Hueso = new Color(0.95f, 0.92f, 0.85f);
  private static readonly Color Sangre = new Color(0.82f, 0.14f, 0.16f);
  private static readonly Color SangreOscura = new Color(0.3f, 0.05f, 0.07f);
  private static readonly Color Acero = new Color(0.84f, 0.88f, 0.95f);
  private static readonly Color Polvo = new Color(0.62f, 0.58f, 0.52f);
  private static readonly Color Brasa = new Color(1f, 0.55f, 0.2f);
  private static readonly Color Corrupto = new Color(0.58f, 0.85f, 0.38f);
  private static readonly Color CorruptoOscuro = new Color(0.3f, 0.12f, 0.4f);
  private static readonly Color Espectro = new Color(0.72f, 0.9f, 1f);
  private static readonly Color EspectroProfundo = new Color(0.35f, 0.55f, 1f);
  private static readonly Color Arcano = new Color(0.65f, 0.45f, 1f);
  private static readonly Color Madera = new Color(0.58f, 0.42f, 0.26f);
  private static readonly Color AcidoVerde = new Color(0.55f, 0.95f, 0.3f);
  private static readonly Color Hielo = new Color(0.7f, 0.9f, 1f);
  private static readonly Color Hoja = new Color(0.45f, 0.75f, 0.3f);
  private static readonly Color Rosado = new Color(0.9f, 0.45f, 0.5f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  public static void Golpe(Estilo estilo, Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      Fallo(estilo, pecho, frente, cas);
      return;
    }

    float k = Fuerza(resultado);
    switch (estilo)
    {
      case Estilo.Mordida:
        Mordida(pecho, frente, cas, esc, k, Hueso, Sangre, SangreOscura, 4);
        break;
      case Estilo.MordidaArdiente:
        Mordida(pecho, frente, cas, esc, k, Brasa, Brasa, SangreOscura, 2);
        VfxKit.Rafaga(pecho, Brasa, Hueso, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.4f, vidaMax = 0.7f, alphaPico = 0.8f, ascenso = 0.4f, gravedad = -0.05f });
        break;
      case Estilo.Garra:
        Garras(pecho, frente, cas, esc, k, 3, Hueso, Sangre, 4, Sangre, SangreOscura);
        break;
      case Estilo.GarraCorrupta:
        Garras(pecho, frente, cas, esc, k, 3, Corrupto, CorruptoOscuro, 5, Corrupto, CorruptoOscuro);
        break;
      case Estilo.GarraEspectral:
        Garras(pecho, frente, cas, esc, k, 3, Espectro, EspectroProfundo, 4, Espectro, EspectroProfundo);
        break;
      case Estilo.GarraPesada:
        Garras(pecho, frente, cas, esc, k * 1.25f, 3, Espectro, EspectroProfundo, 5, Espectro, EspectroProfundo);
        GulekGulVfx.SacudirCamara(0.06f * k, 0.07f);
        break;
      case Estilo.Mazo:
        Contundente(pies, pecho, k, 1f);
        break;
      case Estilo.Empujon:
        VfxKit.Linea(pecho + new Vector3(-frente * cas * 0.5f, cas * 0.08f, 0f), pecho + new Vector3(frente * cas * 0.1f, cas * 0.08f, 0f), Polvo, 0.05f, 0.25f, 0.3f);
        VfxKit.Linea(pecho + new Vector3(-frente * cas * 0.45f, -cas * 0.1f, 0f), pecho + new Vector3(frente * cas * 0.1f, -cas * 0.1f, 0f), Polvo, 0.05f, 0.25f, 0.3f);
        VfxKit.AnilloSuelo(pies, Polvo, 0.2f, 0.8f * k, 0.4f, 0.2f);
        GulekGulVfx.PolvoYEscombros(pies, 0.35f * k, 0.5f);
        break;
      case Estilo.Alabarda:
        Tajo(pecho, frente, cas, esc, k, Acero, Acero, 0.75f, 0.034f);
        break;
      case Estilo.Hoz:
        Tajo(pecho, frente, cas, esc, k, Espectro, Hueso, 0.95f, 0.04f);
        break;
      case Estilo.Hacha:
        Tajo(pecho, frente, cas, esc, k, Acero, Hueso, 0.7f, 0.044f);
        Contundente(pies, pecho, k * 0.7f, 0.6f);
        break;
      case Estilo.Espada:
        Tajo(pecho, frente, cas, esc, k, Acero, Acero, 0.65f, 0.03f);
        break;
      case Estilo.Lanza:
        Estocada(pecho, frente, cas, k, Madera, Acero);
        break;
      case Estilo.Baston:
        VfxKit.Destello(pecho, Arcano, 0.15f, 0.55f * k, 0.25f, 0.3f);
        VfxKit.Rafaga(pecho, Arcano, Hueso, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.07f, velMin = 0.4f, velMax = 1.0f, tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.3f, vidaMax = 0.5f, alphaPico = 0.8f });
        break;
      case Estilo.Picotazo:
        VfxKit.Linea(pecho + new Vector3(-frente * cas * 0.1f, cas * 0.3f, 0f), pecho + new Vector3(frente * cas * 0.05f, -cas * 0.05f, 0f), Hueso, 0.04f, 0.18f, 0.7f);
        VfxKit.Rafaga(pecho, Hueso, Sangre, 3, new VfxKit.Particulas { radio = 0.05f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
        break;
      case Estilo.Saeta:
        VfxKit.Destello(pecho, Hueso, 0.1f, 0.4f * k, 0.18f, 0.3f);
        VfxKit.Rafaga(pecho, Madera, Hueso, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.05f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.015f, tamMax = 0.035f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.4f, alphaPico = 0.8f });
        break;
      case Estilo.Acido:
        VfxKit.Destello(pecho, AcidoVerde, 0.15f, 0.6f * k, 0.3f, 0.3f);
        VfxKit.AnilloSuelo(pies, AcidoVerde, 0.2f, 0.8f * k, 0.5f, 0.2f);
        VfxKit.Rafaga(pecho, AcidoVerde, CorruptoOscuro, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f, vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.4f, alphaPico = 0.8f });
        break;
      case Estilo.RaizFuego:
        VfxKit.Destello(pecho, Brasa, 0.2f, 0.7f * k, 0.3f, 0.3f);
        VfxKit.AnilloSuelo(pies, Brasa, 0.2f, 0.9f * k, 0.5f, 0.22f);
        VfxKit.Rafaga(pies + new Vector3(0f, cas * 0.1f, 0f), Brasa, Hueso, Mathf.RoundToInt(7 * k), new VfxKit.Particulas { forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.15f, velMin = 0.05f, velMax = 0.2f, tamMin = 0.02f, tamMax = 0.05f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.85f, ascenso = 0.9f, gravedad = -0.05f });
        break;
      case Estilo.Sangre:
        Sangrado(atacante, pecho, k);
        break;
      case Estilo.Espinas:
        // Un abanico de puas que se clavan y astillas de corteza.
        for (int i = 0; i < 5; i++)
        {
          float ang = (i - 2f) * 0.45f;
          Vector3 dir = new Vector3(Mathf.Cos(ang) * frente, Mathf.Sin(ang), 0f);
          VfxKit.Linea(pecho - dir * cas * 0.3f * k, pecho + dir * cas * 0.06f, Madera, 0.03f, 0.22f, 0.85f, i * 0.015f);
        }
        VfxKit.Destello(pecho, Hoja, 0.1f, 0.4f * k, 0.2f, 0.22f);
        VfxKit.Rafaga(pecho, Sangre, Madera, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.06f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.014f, tamMax = 0.03f, vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 1.3f, alphaPico = 0.8f });
        break;
      case Estilo.Daga:
        // Dos cortes cortos y rapidos, en cruz.
        Tajo(pecho, frente, cas, esc, k * 0.7f, Acero, Acero, 0.5f, 0.026f);
        VfxKit.Linea(pecho + new Vector3(-frente * cas * 0.12f, -cas * 0.12f, 0f), pecho + new Vector3(frente * cas * 0.14f, cas * 0.1f, 0f), Acero, 0.02f, 0.16f, 0.85f, 0.06f);
        break;
      case Estilo.GarraHielo:
        Garras(pecho, frente, cas, esc, k * 1.15f, 3, Hielo, Hielo, 0, Hielo, Hielo);
        VfxKit.Rafaga(pecho, Hielo, Hueso, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.09f, velMin = 0.3f, velMax = 1.0f, tamMin = 0.014f, tamMax = 0.032f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 0.8f, alphaPico = 0.85f });
        break;
      case Estilo.GarraZarkil:
        Garras(pecho, frente, cas, esc, k, 2, Hueso, RojoOminoso, 4, RojoOminoso, SangreOscura);
        break;
      case Estilo.GarraBestia:
        Garras(pecho, frente, cas, esc, k * 1.2f, 3, Hueso, Polvo, 3, Sangre, SangreOscura);
        VfxKit.Humo(pies + new Vector3(0f, cas * 0.1f, 0f), Polvo, 2, 0.2f, 0.18f, 0.3f, 0.22f, 0.08f);
        GulekGulVfx.SacudirCamara(0.04f * k, 0.06f);
        break;
      case Estilo.Espectral:
        // Un lamento etereo: velo que se abre y motas azules que ascienden.
        VfxKit.Destello(pecho, Espectro, 0.2f, 0.75f * k, 0.38f, 0.28f);
        VfxKit.Linea(pecho + new Vector3(-frente * cas * 0.3f, cas * 0.12f, 0f), pecho + new Vector3(frente * cas * 0.2f, -cas * 0.1f, 0f), Espectro, 0.05f, 0.32f, 0.55f);
        VfxKit.Rafaga(pecho, Espectro, EspectroProfundo, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.1f, velMin = 0.1f, velMax = 0.4f, tamMin = 0.016f, tamMax = 0.036f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.75f, ascenso = 0.35f, gravedad = -0.05f });
        break;
      case Estilo.Fatuo:
        // Una llamarada fria que se desvanece.
        VfxKit.Destello(pecho, new Color(0.55f, 1f, 0.85f), 0.15f, 0.65f * k, 0.3f, 0.32f);
        VfxKit.Destello(pecho + new Vector3(0f, cas * 0.15f, 0f), Espectro, 0.1f, 0.35f * k, 0.4f, 0.28f, 0.05f, 1.5f);
        VfxKit.Rafaga(pecho, new Color(0.55f, 1f, 0.85f), Espectro, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.05f, velMax = 0.25f, tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.5f, gravedad = -0.05f });
        break;
      case Estilo.Latigo:
        // Latigazo de liana: dos tramos que se doblan y hojas que saltan.
        {
          Vector3 a = pecho + new Vector3(-frente * cas * 0.55f, cas * 0.3f, 0f);
          Vector3 m = pecho + new Vector3(-frente * cas * 0.1f, cas * 0.18f, 0f);
          Vector3 b = pecho + new Vector3(frente * cas * 0.2f, -cas * 0.08f, 0f);
          VfxKit.Linea(a, m, Hoja, 0.055f, 0.26f, 0.7f);
          VfxKit.Linea(m, b, Hoja, 0.04f, 0.24f, 0.85f, 0.05f);
          VfxKit.Destello(b, Hoja, 0.1f, 0.4f * k, 0.22f, 0.25f, 0.06f);
          VfxKit.Rafaga(b, Hoja, Madera, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.4f, vidaMax = 0.7f, gravedad = 0.6f, alphaPico = 0.8f }, 0.06f);
        }
        break;
      case Estilo.Vaina:
        // Vaina que revienta: nube de esporas verdes.
        VfxKit.Destello(pecho, AcidoVerde, 0.15f, 0.6f * k, 0.3f, 0.28f);
        VfxKit.Humo(pecho, Hoja, 3, 0.12f, 0.16f, 0.28f, 0.3f, 0.12f);
        VfxKit.Rafaga(pecho, AcidoVerde, Hoja, Mathf.RoundToInt(8 * k), new VfxKit.Particulas { radio = 0.1f, velMin = 0.1f, velMax = 0.5f, tamMin = 0.012f, tamMax = 0.028f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.8f, ascenso = 0.15f });
        break;
      case Estilo.Lengua:
        // Un latigazo viscoso desde la boca del atacante.
        if (atacante != null)
        {
          Vector3 boca = VfxKit.PuntoSalida(atacante);
          VfxKit.Linea(boca, pecho, Rosado, 0.07f, 0.22f, 0.75f);
          VfxKit.Linea(boca, pecho, Hueso, 0.02f, 0.18f, 0.7f);
        }
        VfxKit.Destello(pecho, Rosado, 0.12f, 0.45f * k, 0.25f, 0.25f, 0.08f);
        VfxKit.Rafaga(pecho, AcidoVerde, Rosado, Mathf.RoundToInt(5 * k), new VfxKit.Particulas { radio = 0.07f, velMin = 0.2f, velMax = 0.7f, tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.4f, vidaMax = 0.7f, gravedad = 1.2f, alphaPico = 0.8f }, 0.08f);
        break;
    }
  }

  // ------------------------------------------------------------------ piezas reutilizables

  private static void Fallo(Estilo estilo, Vector3 pecho, float frente, float cas)
  {
    Color c = estilo == Estilo.GarraEspectral || estilo == Estilo.GarraPesada || estilo == Estilo.Espectral || estilo == Estilo.Fatuo ? Espectro
      : estilo == Estilo.GarraHielo ? Hielo
      : estilo == Estilo.GarraCorrupta || estilo == Estilo.Acido || estilo == Estilo.Vaina || estilo == Estilo.Latigo ? Corrupto
      : estilo == Estilo.MordidaArdiente || estilo == Estilo.RaizFuego ? Brasa
      : estilo == Estilo.GarraZarkil ? RojoOminoso
      : Acero;
    // Un tajo corto que pasa de largo y dos chispas.
    Vector3 a = pecho + new Vector3(-frente * cas * 0.3f, cas * 0.2f, 0f);
    Vector3 b = pecho + new Vector3(frente * cas * 0.05f, cas * 0.05f, 0f);
    VfxKit.Linea(a, b, c, 0.025f, 0.15f, 0.38f);
    VfxKit.Rafaga(b, c, Hueso, 2, new VfxKit.Particulas { radio = 0.04f, velMin = 0.3f, velMax = 0.7f, tamMin = 0.012f, tamMax = 0.026f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.6f });
  }

  /// <summary>Dientes que se cierran sobre el objetivo.</summary>
  private static void Mordida(Vector3 pecho, float frente, float cas, float esc, float k, Color colorDiente, Color gota, Color gotaOscura, int gotas)
  {
    float lado = cas * 0.3f * esc * k;
    Vector3 centro = pecho + new Vector3(frente * cas * 0.02f, 0f, 0f);
    VfxKit.Linea(centro + new Vector3(-frente * lado * 0.4f, lado, 0f), centro + new Vector3(frente * lado * 0.2f, lado * 0.1f, 0f), colorDiente, 0.04f, 0.2f, 0.8f);
    VfxKit.Linea(centro + new Vector3(-frente * lado * 0.4f, -lado, 0f), centro + new Vector3(frente * lado * 0.2f, -lado * 0.1f, 0f), colorDiente, 0.04f, 0.2f, 0.8f);
    VfxKit.Destello(centro, colorDiente, 0.1f, 0.4f * k, 0.18f, 0.25f);
    VfxKit.Rafaga(centro, gota, gotaOscura, Mathf.RoundToInt(gotas * k), new VfxKit.Particulas { radio = 0.06f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.5f, alphaPico = 0.75f });
  }

  /// <summary>Tres zarpazos paralelos en diagonal.</summary>
  private static void Garras(Vector3 pecho, float frente, float cas, float esc, float k, int cantidad, Color nucleo, Color halo, int gotas, Color gota, Color gotaOscura)
  {
    float largo = cas * 0.5f * esc * k;
    for (int i = 0; i < cantidad; i++)
    {
      float d = (i - (cantidad - 1) * 0.5f) * cas * 0.11f;
      Vector3 a = pecho + new Vector3(-frente * largo * 0.55f + d * 0.5f, largo * 0.55f + d, 0f);
      Vector3 b = pecho + new Vector3(frente * largo * 0.55f + d * 0.5f, -largo * 0.55f + d, 0f);
      float retraso = i * 0.035f;
      VfxKit.Linea(a, b, halo, 0.07f, 0.28f, 0.3f, retraso);
      VfxKit.Linea(a, b, nucleo, 0.028f, 0.22f, 0.95f, retraso);
    }
    VfxKit.Destello(pecho, nucleo, 0.15f, 0.5f * k, 0.22f, 0.2f);
    VfxKit.Rafaga(pecho, gota, gotaOscura, Mathf.RoundToInt(gotas * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 1.0f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.4f, alphaPico = 0.75f });
  }

  /// <summary>Un tajo diagonal con halo, para armas de filo.</summary>
  private static void Tajo(Vector3 pecho, float frente, float cas, float esc, float k, Color halo, Color nucleo, float largoCas, float grosor)
  {
    float l = cas * largoCas * esc * k * 0.5f;
    Vector3 a = pecho + new Vector3(-frente * l * 0.7f, l, 0f);
    Vector3 b = pecho + new Vector3(frente * l * 0.7f, -l, 0f);
    VfxKit.Linea(a, b, halo, grosor * 2.6f, 0.28f, 0.3f);
    VfxKit.Linea(a, b, nucleo, grosor, 0.2f, 1f);
    VfxKit.Destello(pecho, nucleo, 0.12f, 0.45f * k, 0.2f, 0.25f);
    VfxKit.Rafaga(pecho, Hueso, halo, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.06f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.015f, tamMax = 0.035f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
  }

  /// <summary>Golpe pesado: onda en el suelo, polvo y un temblor leve.</summary>
  private static void Contundente(Vector3 pies, Vector3 pecho, float k, float fuerzaTemblor)
  {
    VfxKit.AnilloSuelo(pies, Polvo, 0.2f, 0.95f * k, 0.45f, 0.24f);
    VfxKit.Destello(pecho, Hueso, 0.12f, 0.5f * k, 0.2f, 0.25f);
    GulekGulVfx.PolvoYEscombros(pies, 0.45f * k, 0.55f);
    GulekGulVfx.SacudirCamara(0.07f * k * fuerzaTemblor, 0.08f);
  }

  /// <summary>Estocada horizontal que cruza al objetivo.</summary>
  private static void Estocada(Vector3 pecho, float frente, float cas, float k, Color asta, Color punta)
  {
    Vector3 desde = pecho + new Vector3(-frente * cas * 0.8f * k, -cas * 0.02f, 0f);
    Vector3 hasta = pecho + new Vector3(frente * cas * 0.15f, 0f, 0f);
    VfxKit.Linea(desde, hasta, asta, 0.09f, 0.24f, 0.3f);
    VfxKit.Linea(desde, hasta, punta, 0.036f, 0.18f, 1f);
    VfxKit.Destello(hasta, punta, 0.1f, 0.4f * k, 0.18f, 0.3f);
    VfxKit.Rafaga(hasta, Hueso, asta, Mathf.RoundToInt(4 * k), new VfxKit.Particulas { radio = 0.05f, velMin = 0.4f, velMax = 1.1f, tamMin = 0.014f, tamMax = 0.032f, vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 1.2f, alphaPico = 0.8f });
  }

  /// <summary>Drenaje: gotas rojas suben desde la victima y el atacante brilla al recibirlas.</summary>
  private static void Sangrado(Unidad atacante, Vector3 pecho, float k)
  {
    VfxKit.Destello(pecho, Sangre, 0.15f, 0.55f * k, 0.3f, 0.28f);
    VfxKit.Rafaga(pecho, Sangre, SangreOscura, Mathf.RoundToInt(6 * k), new VfxKit.Particulas { radio = 0.08f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.042f, vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.3f, alphaPico = 0.8f });

    if (atacante != null)
    {
      Vector3 boca = VfxKit.Pecho(atacante, 0.5f);
      VfxKit.Linea(pecho, boca, Sangre, 0.04f, 0.4f, 0.4f, 0.1f);
      VfxKit.Destello(boca, Sangre, 0.15f, 0.55f, 0.4f, 0.26f, 0.3f);
      VfxKit.Rafaga(boca, Sangre, SangreOscura, 4, new VfxKit.Particulas { radio = 0.35f, velMin = -0.8f, velMax = -0.4f, tamMin = 0.018f, tamMax = 0.036f, vidaMin = 0.3f, vidaMax = 0.5f, alphaPico = 0.7f }, 0.15f);
    }
  }
  // ------------------------------------------------------------------ habilidades sin tirada de ataque

  private static readonly Color Chirrido_ = new Color(0.9f, 0.88f, 0.62f);
  private static readonly Color Tierra = new Color(0.55f, 0.42f, 0.3f);
  private static readonly Color Plumas = new Color(0.88f, 0.94f, 1f);
  private static readonly Color RojoOminoso = new Color(0.9f, 0.18f, 0.2f);

  /// <summary>Carga del chirrido: ondas que se contraen hacia la boca durante la preparacion.</summary>
  public static void ChirridoCarga(Unidad emisor)
  {
    if (emisor == null) { return; }

    Vector3 boca = VfxKit.PuntoSalida(emisor);
    VfxKit.AnilloVertical(boca, Chirrido_, 0.9f, 0.15f, 0.5f, 0.22f);
    VfxKit.AnilloVertical(boca, Chirrido_, 0.9f, 0.15f, 0.5f, 0.16f, 0.22f);
  }

  /// <summary>Chirrido: ondas salen de la criatura y el objetivo aturdido queda con un aro tenue sobre la cabeza.</summary>
  public static void Chirrido(Unidad emisor, Unidad objetivo)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 boca = emisor != null ? VfxKit.PuntoSalida(emisor) : VfxKit.Pecho(objetivo, 0.5f);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.9f);

    for (int i = 0; i < 3; i++)
    {
      VfxKit.AnilloVertical(boca, Chirrido_, 0.2f, 0.9f + 0.2f * i, 0.45f, 0.24f - 0.05f * i, i * 0.1f);
    }

    VfxKit.AnilloVertical(cabeza, Chirrido_, 0.15f, 0.7f, 0.4f, 0.26f, 0.25f);
    VfxKit.Rafaga(cabeza, Chirrido_, Hueso, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, radio = 0.18f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.016f, tamMax = 0.032f, vidaMin = 0.6f, vidaMax = 0.9f, alphaPico = 0.6f, ascenso = 0.1f
    }, 0.25f);
  }

  /// <summary>Casilla contaminada: charco oscuro violeta-verdoso que burbujea.</summary>
  public static void Corrupcion(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, CorruptoOscuro, 0.2f, 1.0f, 0.7f, 0.3f, retraso);
    VfxKit.AnilloSuelo(suelo, Corrupto, 0.15f, 0.7f, 0.6f, 0.16f, retraso + 0.1f);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.15f, 0f), CorruptoOscuro, 4, 0.2f, 0.25f, 0.45f, 0.3f, 0.1f, retraso);
    VfxKit.Rafaga(suelo, Corrupto, CorruptoOscuro, 4, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.25f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.02f, tamMax = 0.04f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.4f
    }, retraso);
  }

  /// <summary>Casilla vigilada por la Mirada: un aro rojo ominoso se abre en el suelo.</summary>
  public static void MiradaMasacre(Casilla casilla)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, RojoOminoso, 1.1f, 0.5f, 0.5f, 0.28f);
    VfxKit.AnilloSuelo(suelo, SangreOscura, 0.2f, 0.9f, 0.7f, 0.3f, 0.15f);
    VfxKit.Rafaga(suelo, RojoOminoso, SangreOscura, 3, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.2f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.016f, tamMax = 0.032f, vidaMin = 0.6f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.4f
    });
  }

  /// <summary>Trampa armada con restos: polvo y astillas, sin brillo magico.</summary>
  public static void TrampaImprovisada(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Tierra, 0.15f, 0.75f, 0.4f, 0.2f, retraso);
    VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Madera, Tierra, 5, new VfxKit.Particulas
    {
      radio = 0.15f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.6f, alphaPico = 0.8f
    }, retraso);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Tierra, 3, 0.15f, 0.18f, 0.32f, 0.25f, 0.1f, retraso);
  }

  /// <summary>Marca de Primer Golpe: aro de acero en la casilla con un destello de filo.</summary>
  public static void PrimerGolpeMarca(Casilla casilla)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Acero, 1.0f, 0.55f, 0.45f, 0.26f);
    VfxKit.Destello(suelo + new Vector3(0f, VfxKit.Cas * 0.25f, 0f), Hueso, 0.1f, 0.5f, 0.3f, 0.2f, 0.15f);
  }

  /// <summary>Enterrarse: la tierra salta y brasas se apagan al hundirse la unidad.</summary>
  public static void Enterrar(Unidad unidad)
  {
    if (unidad == null) { return; }

    Vector3 pies = VfxKit.Pies(unidad);
    VfxKit.AnilloSuelo(pies, Tierra, 0.2f, 1.1f, 0.6f, 0.26f);
    GulekGulVfx.PolvoYEscombros(pies, 0.7f, 0.7f);
    VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Brasa, Tierra, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.2f, velMin = 0.05f, velMax = 0.2f,
      tamMin = 0.02f, tamMax = 0.045f, vidaMin = 0.5f, vidaMax = 0.9f, alphaPico = 0.8f, ascenso = 0.6f
    });
  }

  /// <summary>Alzar vuelo: plumas y polvo que salen despedidos hacia abajo y a los lados.</summary>
  public static void Vuelo(Unidad unidad)
  {
    if (unidad == null) { return; }

    Vector3 pies = VfxKit.Pies(unidad);
    VfxKit.AnilloSuelo(pies, Plumas, 0.2f, 1.2f, 0.6f, 0.2f);
    GulekGulVfx.PolvoYEscombros(pies, 0.4f, 0.8f);
    VfxKit.Rafaga(VfxKit.Pecho(unidad, 0.6f), Plumas, Hueso, 7, new VfxKit.Particulas
    {
      radio = 0.3f, velMin = 0.2f, velMax = 0.7f, tamMin = 0.025f, tamMax = 0.05f,
      vidaMin = 0.7f, vidaMax = 1.2f, gravedad = 0.15f, alphaPico = 0.8f
    });
  }
}

