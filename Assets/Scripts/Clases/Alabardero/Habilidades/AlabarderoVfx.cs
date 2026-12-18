using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// VFX procedurales de las habilidades del Alabardero (mismo kit que Duelista, Caballero y Explorador).
/// Paleta: acero, marfil de la capa y oro viejo del noble. resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class AlabarderoVfx
{
  private static readonly Color Acero = new Color(0.78f, 0.84f, 0.92f);
  private static readonly Color Blanco = new Color(0.98f, 0.97f, 0.94f);
  private static readonly Color Marfil = new Color(0.95f, 0.9f, 0.78f);
  private static readonly Color Oro = new Color(0.85f, 0.63f, 0.4f);   // #D9A066, color del Alabardero
  private static readonly Color OroClaro = new Color(1f, 0.86f, 0.55f);
  private static readonly Color Sangre = new Color(0.8f, 0.13f, 0.15f);
  private static readonly Color Oscuro = new Color(0.25f, 0.05f, 0.07f);
  private static readonly Color Polvo = new Color(0.68f, 0.63f, 0.55f);
  private static readonly Color Hierro = new Color(0.55f, 0.57f, 0.62f);
  private static readonly Color Apagado = new Color(0.62f, 0.4f, 0.36f);

  // Trazos segmentados con caída de grosor y recorrido temporal.
  private static void Trazo(Vector3 a, Vector3 control, Vector3 b, Color tinta,
                            float ancho, float demora, float recorrido, float intensidad)
  {
    Vector3 previo = a;
    const int pasos = 7;
    for (int i = 1; i <= pasos; i++)
    {
      float t = i / (float)pasos;
      Vector3 punto = Vector3.Lerp(Vector3.Lerp(a, control, t), Vector3.Lerp(control, b, t), t);
      float peso = 0.26f + 0.74f * Mathf.Sin(Mathf.PI * (t - 0.07f));
      float tiempo = demora + recorrido * (i - 1) / pasos;
      VfxKit.Linea(previo, punto, tinta, ancho * peso, 0.15f, intensidad, tiempo);
      previo = punto;
    }
  }

  private static void Rayos(Vector3 centro, Color color, float inicio, float apertura,
                            int cantidad, float radio, float demora)
  {
    for (int i = 0; i < cantidad; i++)
    {
      float angulo = (inicio + apertura * i / (cantidad - 1f)) * Mathf.Deg2Rad;
      var dir = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0) * VfxKit.Cas * radio;
      VfxKit.Linea(centro + dir * .32f, centro + dir * (i % 2 == 0 ? 1 : .73f),
                   color, i % 2 == 0 ? .023f : .013f, .19f, .78f, demora + .012f * (i % 3));
    }
  }

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  private static void Chispas(Vector3 punto, int cantidad, float k)
  {
    VfxKit.Rafaga(punto, Blanco, Acero, Mathf.RoundToInt(cantidad * k), new VfxKit.Particulas
    {
      radio = 0.05f, velMin = 0.5f, velMax = 1.3f, tamMin = 0.014f, tamMax = 0.03f,
      vidaMin = 0.2f, vidaMax = 0.4f, gravedad = 1.2f, alphaPico = 0.85f
    });
  }

  private static void Gotas(Vector3 punto, int cantidad, float k)
  {
    if (cantidad <= 0) { return; }
    VfxKit.Rafaga(punto, Sangre, Oscuro, Mathf.RoundToInt(cantidad * k), new VfxKit.Particulas
    {
      radio = 0.06f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f,
      vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.6f, alphaPico = 0.75f
    });
  }

  private static void PolvoPies(Vector3 pies, int cantidad, float radio, float alpha)
  {
    VfxKit.Rafaga(pies, Polvo, Color.Lerp(Polvo, Color.black, 0.25f), cantidad, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = radio, velMin = 0.1f, velMax = 0.35f,
      tamMin = 0.05f, tamMax = 0.11f, vidaMin = 0.45f, vidaMax = 0.8f, alphaPico = alpha, picoEn = 0.15f, ascenso = 0.08f
    });
  }

  private static void Fallo(Vector3 desde, Vector3 hasta)
  {
    float cas = VfxKit.Cas;
    Vector3 corta = Vector3.Lerp(desde, hasta, 0.65f) + new Vector3(0f, cas * 0.14f, 0f);
    VfxKit.Linea(desde + new Vector3(0f, cas * 0.14f, 0f), corta, Acero, 0.022f, 0.16f, 0.5f);
    VfxKit.Rafaga(corta, Blanco, Acero, 2, new VfxKit.Particulas { radio = 0.04f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.012f, tamMax = 0.026f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.7f });
  }

  // ------------------------------------------------------------------ Ataques

  /// <summary>Alabardazo: estocada larga (el asta llega desde lejos) con el destello de la hoja de hacha.</summary>
  public static void Alabardazo(Unidad atacante, Unidad objetivo, int resultado, bool esSecundario)
  {
    if (objetivo == null) { return; }
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 desde = pecho + new Vector3(-frente * cas * 1.15f, cas * 0.04f, 0f);
    Vector3 hasta = pecho + new Vector3(frente * cas * 0.2f, -cas * 0.02f, 0f);

    if (resultado <= 0) { Fallo(desde, hasta); return; }

    float k = Fuerza(resultado) * (esSecundario ? 0.75f : 1f);
    float grosor = esSecundario ? 0.024f : 0.032f;
    if (!esSecundario)
      Trazo(desde, pecho + Vector3.up * cas * .13f, hasta, OroClaro, .024f, 0, .065f, .75f);
    VfxKit.Linea(desde, hasta, Acero, grosor * 3.4f, 0.24f, 0.26f);
    VfxKit.Linea(desde, hasta, Blanco, grosor * 1.5f, 0.2f, 1f);
    // Filo de la hoja: tajo corto y oblicuo que acompaña la punta.
    Vector3 hojaA = pecho + new Vector3(-frente * cas * 0.12f, cas * 0.2f, 0f);
    Vector3 hojaB = pecho + new Vector3(frente * cas * 0.1f, -cas * 0.12f, 0f);
    VfxKit.Linea(hojaA, hojaB, Marfil, 0.026f, 0.16f, 0.6f * k, 0.05f);
    VfxKit.Destello(hasta, Blanco, 0.1f, 0.45f * k, 0.18f, 0.4f);
    VfxKit.AnilloVertical(hasta, Acero, 0.12f, 0.55f * k, 0.25f, 0.22f);
    Chispas(hasta, 4, k);
    if (resultado >= 3)
    {
      Gotas(hasta, 5, k);
      if (!esSecundario) { GulekGulVfx.SacudirCamara(0.06f, 0.07f); }
    }
  }

  /// <summary>Ataques en linea: el mismo golpe atraviesa al primer enemigo y sigue hasta el segundo.</summary>
  public static void LineaEntreObjetivos(Unidad primario, Unidad secundario)
  {
    if (primario == null || secundario == null) { return; }
    Vector3 a = VfxKit.Pecho(primario, 0.55f);
    Vector3 b = VfxKit.Pecho(secundario, 0.55f);
    VfxKit.Linea(a, b, Acero, 0.07f, 0.26f, 0.2f, 0.04f);
    VfxKit.Linea(a, b, Marfil, 0.024f, 0.22f, 0.7f, 0.04f);
  }

  /// <summary>Gancho: la cuchilla trasera describe un garfio sobre el objetivo y tira hacia el frente.</summary>
  public static void Gancho(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 desde = pecho + new Vector3(-frente * cas * 1.1f, cas * 0.3f, 0f);
    Vector3 codo = pecho + new Vector3(frente * cas * 0.22f, cas * 0.12f, 0f);
    Vector3 punta = pecho + new Vector3(frente * cas * 0.05f, -cas * 0.12f, 0f);

    if (resultado <= 0) { Fallo(desde, codo); return; }

    float k = Fuerza(resultado);
    Trazo(desde, codo + Vector3.up * cas * .21f, punta, Acero, .087f, 0, .09f, .52f);
    Trazo(desde, codo + Vector3.up * cas * .21f, punta, Blanco, .031f, 0, .09f, .97f);
    VfxKit.Destello(punta, Blanco, 0.1f, 0.38f * k, 0.18f, 0.38f, 0.06f);
    Chispas(punta, 3, k);
    Gotas(punta, 3, k);
    // Tiron: estela que vuelve hacia el atacante.
    Vector3 tiron = pecho + new Vector3(-frente * cas * 0.55f, 0f, 0f);
    Trazo(punta, punta - Vector3.up * cas * .18f, tiron, OroClaro, .041f, .09f, .08f, .74f);
  }

  /// <summary>Arrastre del Gancho: polvo en la casilla que deja y una estela hacia el frente.</summary>
  public static void Arrastre(Unidad objetivo, float frente)
  {
    if (objetivo == null) { return; }
    float cas = VfxKit.Cas;
    Vector3 pies = VfxKit.Pies(objetivo);
    PolvoPies(pies, 6, 0.2f, 0.4f);
    VfxKit.Linea(pies + new Vector3(0f, cas * 0.06f, 0f), pies + new Vector3(-frente * cas * 0.9f, cas * 0.06f, 0f), Polvo, 0.06f, 0.35f, 0.3f);
  }

  /// <summary>Golpe de Asta: golpe seco con el regaton. Onda de choque, polvo y sacudida corta.</summary>
  public static void GolpeDeAsta(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 cabeza = VfxKit.Pecho(objetivo, 0.68f);
    Vector3 desde = cabeza + new Vector3(-frente * cas * 0.55f, -cas * 0.1f, 0f);

    if (resultado <= 0) { Fallo(desde, cabeza); return; }

    float k = Fuerza(resultado);
    VfxKit.Linea(desde, cabeza, Marfil, 0.07f, 0.14f, 0.35f);
    Rayos(cabeza, Marfil, frente > 0 ? -65 : 115, 130, 7, .42f * k, .015f);
    VfxKit.Destello(cabeza, Blanco, 0.15f, 0.6f * k, 0.16f, 0.55f);
    VfxKit.AnilloVertical(cabeza, Marfil, 0.15f, 0.75f * k, 0.28f, 0.35f);
    VfxKit.AnilloVertical(cabeza, Acero, 0.1f, 0.5f * k, 0.22f, 0.25f, 0.05f);
    VfxKit.AnilloSuelo(VfxKit.Pies(objetivo), Polvo, 0.2f, 0.85f * k, 0.4f, 0.22f);
    PolvoPies(VfxKit.Pies(objetivo), Mathf.RoundToInt(5 * k), 0.18f, 0.35f);
    GulekGulVfx.SacudirCamara(0.08f * k, 0.08f);
  }

  /// <summary>Aturdido por Golpe de Asta: chispas doradas que giran sobre la cabeza.</summary>
  public static void Aturdido(Unidad objetivo)
  {
    if (objetivo == null) { return; }
    Vector3 sobreCabeza = VfxKit.Pecho(objetivo, 1.0f);
    VfxKit.Rafaga(sobreCabeza, OroClaro, Blanco, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.18f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.02f, tamMax = 0.035f, vidaMin = 0.7f, vidaMax = 1.0f, alphaPico = 0.85f, ascenso = 0.05f
    }, 0.1f);
    VfxKit.AnilloSuelo(sobreCabeza, OroClaro, 0.25f, 0.45f, 0.7f, 0.3f, 0.1f);
  }

  /// <summary>Ruptura: tajo vertical que parte la armadura. Esquirlas de metal y sacudida.</summary>
  public static void Ruptura(Unidad atacante, Unidad objetivo, int resultado, bool esSecundario)
  {
    if (objetivo == null) { return; }
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    Vector3 arriba = pecho + new Vector3(-frente * cas * 0.12f, cas * 0.62f, 0f);
    Vector3 abajo = pecho + new Vector3(frente * cas * 0.1f, -cas * 0.42f, 0f);

    if (resultado <= 0) { Fallo(arriba, abajo); return; }

    float k = Fuerza(resultado) * (esSecundario ? 0.75f : 1f);
    VfxKit.Linea(arriba, abajo, Acero, 0.13f, 0.28f, 0.28f);
    VfxKit.Linea(arriba, abajo, Blanco, 0.045f, 0.22f, 1f);
    if (!esSecundario)
    {
      for (int lado = -1; lado <= 1; lado += 2)
      {
        Vector3 quiebre = pecho + new Vector3(lado * .21f, .025f, 0) * cas;
        VfxKit.Linea(pecho, quiebre, OroClaro, .032f, .18f, .9f, .035f);
        VfxKit.Linea(quiebre, quiebre + new Vector3(lado * .17f, -.23f, 0) * cas,
                     Marfil, .017f, .21f, .7f, .075f);
      }
    }
    VfxKit.Destello(pecho, Blanco, 0.12f, 0.5f * k, 0.2f, 0.45f);
    VfxKit.Rafaga(pecho, Hierro, Acero, Mathf.RoundToInt(6 * k), new VfxKit.Particulas
    {
      radio = 0.08f, velMin = 0.5f, velMax = 1.2f, tamMin = 0.025f, tamMax = 0.05f,
      vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.8f, alphaPico = 0.9f
    });
    Chispas(pecho, 4, k);
    if (resultado >= 3) { Gotas(pecho, 4, k); }
    if (!esSecundario) { GulekGulVfx.SacudirCamara(0.09f * k, 0.09f); }
  }

  /// <summary>Armadura rota por Ruptura: fragmentos que caen y un aro gris apagado.</summary>
  public static void ArmaduraRota(Unidad objetivo)
  {
    if (objetivo == null) { return; }
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
    VfxKit.AnilloVertical(pecho, Hierro, 0.2f, 0.7f, 0.35f, 0.3f, 0.08f);
    VfxKit.Rafaga(pecho, Hierro, Polvo, 6, new VfxKit.Particulas
    {
      radio = 0.15f, velMin = 0.15f, velMax = 0.45f, tamMin = 0.03f, tamMax = 0.055f,
      vidaMin = 0.5f, vidaMax = 0.8f, gravedad = 2.2f, alphaPico = 0.85f
    }, 0.08f);
  }

  // ------------------------------------------------------------------ Posturas

  /// <summary>Posicion Firme: planta la alabarda. Aro de acero que se cierra, polvo y un brillo frio.</summary>
  public static void PosicionFirme(Unidad alabardero)
  {
    if (alabardero == null) { return; }
    Vector3 pies = VfxKit.Pies(alabardero);
    VfxKit.AnilloSuelo(pies, Acero, 1.0f, 0.45f, 0.45f, 0.26f);
    Rayos(pies, Acero, 25, 130, 5, .31f, .26f);
    VfxKit.AnilloSuelo(pies, Blanco, 0.35f, 0.75f, 0.4f, 0.16f, 0.35f);
    VfxKit.Columna(pies, Acero, 0.45f, 1.0f, 0.5f, 0.14f, 0.3f);
    PolvoPies(pies, 5, 0.22f, 0.35f);
  }

  /// <summary>Zona de control: aro dorado a sus pies y una chispa sobre cada casilla marcada.</summary>
  public static void ZonaDeControl(Unidad alabardero, List<Casilla> casillas)
  {
    if (alabardero == null) { return; }
    float cas = VfxKit.Cas;
    Vector3 pies = VfxKit.Pies(alabardero);
    VfxKit.AnilloSuelo(pies, Oro, 0.3f, 1.05f, 0.55f, 0.28f);
    VfxKit.AnilloSuelo(pies, Marfil, 0.2f, 0.75f, 0.5f, 0.16f, 0.1f);
    VfxKit.Destello(VfxKit.Pecho(alabardero, 0.55f), OroClaro, 0.2f, 0.6f, 0.4f, 0.18f);

    if (casillas == null || casillas.Count == 0) { return; }
    Casilla central = casillas.Count > 1 ? casillas[1] : casillas[0];
    foreach (Casilla c in casillas)
    {
      if (c == null) { continue; }
      float retraso = 0.1f + Mathf.Min(0.4f, Vector3.Distance(c.transform.position, central.transform.position) / Mathf.Max(0.01f, cas) * 0.12f);
      Vector3 centro = c.transform.position + new Vector3(0f, cas * 0.05f, 0f);
      VfxKit.AnilloSuelo(centro, Oro, 0.2f, 0.7f, 0.45f, 0.22f, retraso);
      Vector3 punta = centro + Vector3.right * (VfxKit.Frente(alabardero) * cas * .31f);
      for (int lado = -1; lado <= 1; lado += 2)
        VfxKit.Linea(centro + Vector3.up * (lado * cas * .105f), punta, OroClaro, .023f, .36f, .75f, retraso);
      VfxKit.Destello(centro + new Vector3(0f, cas * 0.1f, 0f), OroClaro, 0.08f, 0.32f, 0.3f, 0.25f, retraso);
    }
  }

  /// <summary>Reaccion de la Zona: destello dorado en el Alabardero y aro en los pies del enemigo.</summary>
  public static void ReaccionZona(Unidad alabardero, Unidad enemigo)
  {
    if (alabardero != null)
    {
      VfxKit.Destello(VfxKit.Pecho(alabardero, 0.6f), OroClaro, 0.15f, 0.55f, 0.25f, 0.4f);
    }
    if (enemigo != null)
    {
      VfxKit.AnilloSuelo(VfxKit.Pies(enemigo), Oro, 0.9f, 0.35f, 0.3f, 0.3f);
    }
  }

  /// <summary>Zona cancelada: aro apagado que se disipa.</summary>
  public static void ZonaCancelada(Unidad alabardero)
  {
    if (alabardero == null) { return; }
    VfxKit.AnilloSuelo(VfxKit.Pies(alabardero), Apagado, 0.9f, 1.2f, 0.5f, 0.18f);
  }

  // ------------------------------------------------------------------ Fanfarronear y Coordinar

  /// <summary>Fanfarronear: onda dorada de voz, motas que suben y un destello vanidoso.</summary>
  public static void Fanfarronear(Unidad alabardero)
  {
    if (alabardero == null) { return; }
    Vector3 pies = VfxKit.Pies(alabardero);
    Vector3 cabeza = VfxKit.Pecho(alabardero, 0.8f);
    VfxKit.AnilloVertical(cabeza, OroClaro, 0.2f, 1.1f, 0.5f, 0.3f);
    Rayos(cabeza, OroClaro, 22, 136, 7, .51f, .065f);
    VfxKit.AnilloVertical(cabeza, Oro, 0.15f, 0.8f, 0.45f, 0.22f, 0.1f);
    VfxKit.AnilloSuelo(pies, Oro, 0.3f, 1.2f, 0.6f, 0.22f);
    VfxKit.Destello(cabeza, OroClaro, 0.2f, 0.7f, 0.4f, 0.24f);
    VfxKit.Rafaga(pies, OroClaro, Marfil, 8, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.3f, velMin = 0.02f, velMax = 0.1f,
      tamMin = 0.016f, tamMax = 0.034f, vidaMin = 0.7f, vidaMax = 1.1f, alphaPico = 0.75f, ascenso = 0.6f
    });
  }

  /// <summary>Aliado Desafiado: brillo dorado en el pecho y motas que suben.</summary>
  public static void Desafiado(Unidad aliado)
  {
    if (aliado == null) { return; }
    Vector3 pecho = VfxKit.Pecho(aliado, 0.55f);
    VfxKit.AnilloVertical(pecho, OroClaro, 0.15f, 0.55f, 0.4f, 0.22f, 0.15f);
    VfxKit.Rafaga(VfxKit.Pies(aliado), OroClaro, Oro, 5, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.22f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.6f, vidaMax = 0.9f, alphaPico = 0.7f, ascenso = 0.5f
    }, 0.15f);
  }

  /// <summary>Aliado Molesto: bocanada apagada sobre la cabeza.</summary>
  public static void Molesto(Unidad aliado)
  {
    if (aliado == null) { return; }
    VfxKit.Humo(VfxKit.Pecho(aliado, 0.85f), Apagado, 4, 0.1f, 0.06f, 0.1f, 0.3f, 0.1f, 0.15f);
  }

  /// <summary>Coordinar: la alabarda señala al aliado. Linea dorada y luz que lo envuelve.</summary>
  public static void Coordinar(Unidad alabardero, Unidad aliado)
  {
    if (alabardero == null || aliado == null) { return; }
    Vector3 desde = VfxKit.Pecho(alabardero, 0.6f);
    Vector3 hasta = VfxKit.Pecho(aliado, 0.55f);
    VfxKit.Linea(desde, hasta, Oro, 0.07f, 0.35f, 0.22f);
    Trazo(desde, (desde + hasta) * .5f + Vector3.up * VfxKit.Cas * .32f, hasta, OroClaro, .042f, 0, .15f, .9f);
    VfxKit.Destello(hasta, Marfil, .08f, .42f, .23f, .42f, .14f);
    Vector3 pies = VfxKit.Pies(aliado);
    VfxKit.AnilloSuelo(pies, Oro, 0.3f, 1.0f, 0.6f, 0.26f, 0.12f);
    VfxKit.Columna(pies, OroClaro, 0.5f, 1.1f, 0.6f, 0.16f, 0.12f);
    VfxKit.Rafaga(pies, OroClaro, Marfil, 6, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.26f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.016f, tamMax = 0.032f, vidaMin = 0.7f, vidaMax = 1.0f, alphaPico = 0.7f, ascenso = 0.55f
    }, 0.12f);
  }

  // ------------------------------------------------------------------ Paso al Costado

  /// <summary>Inicio del paso: polvo en la casilla que deja y un amago de capa marfil.</summary>
  public static void PasoInicio(Unidad alabardero)
  {
    if (alabardero == null) { return; }
    Vector3 pies = VfxKit.Pies(alabardero);
    PolvoPies(pies, 5, 0.18f, 0.35f);
    VfxKit.Destello(VfxKit.Pecho(alabardero, 0.5f), Marfil, 0.3f, 0.55f, 0.3f, 0.14f);
    float lado = VfxKit.Frente(alabardero) * VfxKit.Cas;
    for (int i = 0; i < 3; i++)
    {
      var punto = pies + Vector3.up * VfxKit.Cas * (.09f + .09f * i);
      VfxKit.Linea(punto - Vector3.right * lado * (.46f - i * .08f), punto,
                   Marfil, .019f, .14f, .51f, i * .018f);
    }
  }

  /// <summary>Fin del paso: aro breve de evasion a sus pies.</summary>
  public static void PasoFin(Unidad alabardero)
  {
    if (alabardero == null) { return; }
    Vector3 pies = VfxKit.Pies(alabardero);
    VfxKit.AnilloSuelo(pies, Marfil, 0.25f, 0.85f, 0.4f, 0.2f);
    VfxKit.AnilloSuelo(pies, Acero, 0.2f, 0.6f, 0.35f, 0.14f, 0.08f);
  }
}
