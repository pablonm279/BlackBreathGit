using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de las habilidades del Duelista. Paleta: acero claro, destello blanco y rojo de sangre.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class DuelistaVfx
{
  private static readonly Color Acero = new Color(0.8f, 0.87f, 0.97f);
  private static readonly Color Blanco = new Color(0.97f, 0.98f, 1f);
  private static readonly Color Sangre = new Color(0.82f, 0.14f, 0.16f);
  private static readonly Color Oscuro = new Color(0.25f, 0.05f, 0.07f);
  private static readonly Color Aire = new Color(0.72f, 0.92f, 0.95f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  /// <summary>Estocada: linea de acero que cruza al objetivo desde el lado del atacante.</summary>
  private static void Estocada(Unidad atacante, Unidad objetivo, int resultado, float largo, float grosor, int gotas)
  {
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 pecho = VfxKit.Pecho(objetivo, 0.55f);
    Vector3 desde = pecho + new Vector3(-frente * cas * largo, -cas * 0.02f, 0f);
    Vector3 hasta = pecho + new Vector3(frente * cas * 0.18f, 0f, 0f);

    if (resultado <= 0)
    {
      // La punta pasa rozando: linea corta y un destello de acero.
      Vector3 corta = Vector3.Lerp(desde, hasta, 0.65f) + new Vector3(0f, cas * 0.12f, 0f);
      VfxKit.Linea(desde + new Vector3(0f, cas * 0.12f, 0f), corta, Acero, 0.02f, 0.14f, 0.5f);
      VfxKit.Rafaga(corta, Blanco, Acero, 2, new VfxKit.Particulas { radio = 0.04f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.012f, tamMax = 0.026f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.7f });
      return;
    }

    float k = Fuerza(resultado);
    VfxKit.Linea(desde, hasta, Acero, grosor * 3.2f, 0.22f, 0.28f);
    VfxKit.Linea(desde, hasta, Blanco, grosor * 1.5f, 0.18f, 1f);
    VfxKit.Destello(hasta, Blanco, 0.1f, 0.42f * k, 0.18f, 0.4f);
    VfxKit.AnilloVertical(hasta, Acero, 0.12f, 0.5f * k, 0.25f, 0.22f);
    VfxKit.Rafaga(hasta, Blanco, Acero, Mathf.RoundToInt(4 * k), new VfxKit.Particulas
    {
      radio = 0.05f, velMin = 0.5f, velMax = 1.3f, tamMin = 0.014f, tamMax = 0.03f,
      vidaMin = 0.2f, vidaMax = 0.4f, gravedad = 1.2f, alphaPico = 0.85f
    });
    if (gotas > 0)
    {
      VfxKit.Rafaga(hasta, Sangre, Oscuro, Mathf.RoundToInt(gotas * k), new VfxKit.Particulas
      {
        radio = 0.06f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.04f,
        vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.6f, alphaPico = 0.75f
      });
    }
  }

  public static void CargaDeEstoque(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }
    Estocada(atacante, objetivo, resultado, 0.75f, 0.03f, 0);
    if (resultado > 0) { VfxKit.AnilloSuelo(VfxKit.Pies(objetivo), Acero, 0.2f, 0.8f, 0.4f, 0.18f); }
  }

  public static void AFondo(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }
    Estocada(atacante, objetivo, resultado, 0.95f, 0.036f, 3);
    if (resultado > 0) { GulekGulVfx.SacudirCamara(0.07f * Fuerza(resultado), 0.07f); }
  }

  public static void PuntaHiriente(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }
    // Estocada fina y precisa: mas gotas, menos fuerza.
    Estocada(atacante, objetivo, resultado, 0.6f, 0.022f, 5);
  }

  // ------------------------------------------------------------------ Riposte, En Garde, Recuperar Aire

  /// <summary>Guardia de respuesta: un arco de acero cruza frente al Duelista y brilla un instante.</summary>
  public static void Riposte(Unidad duelista)
  {
    if (duelista == null) { return; }

    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(duelista);
    Vector3 pecho = VfxKit.Pecho(duelista, 0.55f);
    Vector3 a = pecho + new Vector3(frente * cas * 0.1f, cas * 0.35f, 0f);
    Vector3 b = pecho + new Vector3(frente * cas * 0.42f, -cas * 0.1f, 0f);
    VfxKit.Linea(a, b, Acero, 0.085f, 0.35f, 0.28f);
    VfxKit.Linea(a, b, Blanco, 0.032f, 0.28f, 1f);
    VfxKit.Destello(b, Blanco, 0.1f, 0.4f, 0.3f, 0.35f, 0.08f);
    VfxKit.AnilloSuelo(VfxKit.Pies(duelista), Acero, 0.25f, 0.85f, 0.5f, 0.18f);
  }

  /// <summary>Postura lista: pulso de acero en el suelo y destellos finos que suben.</summary>
  public static void EnGarde(Unidad duelista)
  {
    if (duelista == null) { return; }

    Vector3 pies = VfxKit.Pies(duelista);
    VfxKit.AnilloSuelo(pies, Acero, 0.25f, 0.95f, 0.55f, 0.22f);
    VfxKit.AnilloSuelo(pies, Blanco, 0.2f, 0.7f, 0.5f, 0.14f, 0.1f);
    VfxKit.Columna(pies, Acero, 0.5f, 1.0f, 0.5f, 0.16f);
    VfxKit.Rafaga(VfxKit.Pecho(duelista, 0.2f), Blanco, Acero, 5, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.28f, velMin = 0.02f, velMax = 0.1f,
      tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.6f, vidaMax = 0.95f, alphaPico = 0.7f, ascenso = 0.55f
    });
  }

  /// <summary>Respiro: motas claras que suben suave y un aro tenue en el pecho.</summary>
  public static void RecuperarAire(Unidad duelista)
  {
    if (duelista == null) { return; }

    Vector3 pies = VfxKit.Pies(duelista);
    Vector3 pecho = VfxKit.Pecho(duelista, 0.55f);
    VfxKit.AnilloSuelo(pies, Aire, 0.3f, 1.0f, 0.8f, 0.18f);
    VfxKit.AnilloVertical(pecho, Aire, 0.2f, 0.7f, 0.7f, 0.14f, 0.1f);
    VfxKit.Destello(pecho, Aire, 0.25f, 0.8f, 0.8f, 0.14f);
    VfxKit.Rafaga(pies, Blanco, Aire, 7, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.3f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.8f, vidaMax = 1.3f, alphaPico = 0.6f, ascenso = 0.35f
    });
  }
}
