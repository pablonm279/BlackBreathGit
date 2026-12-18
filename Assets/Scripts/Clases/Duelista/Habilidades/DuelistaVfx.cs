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

  private static readonly Color Oro = new Color(1f, .72f, .37f);
  private static readonly Color Carmesi = new Color(.95f, .22f, .27f);

  // Dos trazos de distinta longitud: el segundo aparece al apagarse el primero.
  private static void Brillo(Vector3 p, Color tono, float escala, float alpha, float demora = 0f)
  {
    Vector3 eje = new Vector3(.036f, .135f, 0f) * (escala * VfxKit.Cas);
    Vector3 cruz = new Vector3(eje.y, -eje.x, 0f) * .62f;
    VfxKit.Linea(p-eje, p+eje, tono, .022f*escala, .17f, alpha, demora);
    VfxKit.Linea(p-cruz, p+cruz, Blanco, .012f*escala, .12f, alpha, demora+.028f);
    VfxKit.Destello(p, tono, .025f, .21f*escala, .2f, .36f*alpha, demora);
  }

  public static void Respuesta(Unidad objetivo, bool critico)
  {
    if (objetivo == null) return;
    Vector3 p = VfxKit.Pecho(objetivo,.56f);
    float k = critico ? 1.35f : 1f;
    Vector3 diagonal = new Vector3(.19f, .14f, 0f) * (k * VfxKit.Cas);
    VfxKit.Linea(p-diagonal, p+diagonal, Oro, .035f, .18f, .78f);
    diagonal.x *= -1f;
    VfxKit.Linea(p-diagonal, p+diagonal, Blanco, .02f, .16f, .9f, .045f);
    Brillo(p, Oro, k, .92f, .045f);
  }

  private static float EscalaVisual(Unidad duelista)
  {
    var motor = SecuenciaDuelista.Motor(duelista);
    return motor != null && motor.UsaSecuenciaDuelista ? SecuenciaDuelista.Escala : 1f;
  }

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
    if (resultado >= 3) Brillo(pecho, Oro, 1.35f, .95f);
    if (gotas == 5)
    {
      // Punta Hiriente deja un rastro fino, bajo y carmesí.
      Vector3 fin = pecho + new Vector3(frente*.19f, -.14f, 0f) * cas;
      VfxKit.Linea(desde, fin, Carmesi, .021f, .27f, .66f*k, .025f);
      VfxKit.Destello(pecho, Carmesi, .04f, .32f*k, .32f, .42f, .055f);
    }
    else if (gotas == 3)
    {
      // A Fondo concentra dos líneas de presión en el punto de contacto.
      Vector3 borde = Vector3.up * (.085f * cas);
      VfxKit.Linea(desde+borde, pecho, Acero, .018f, .14f, .55f*k);
      VfxKit.Linea(desde-borde, pecho, Acero, .014f, .18f, .42f*k, .018f);
      VfxKit.AnilloVertical(pecho, Acero, .09f, .53f*k, .23f, .27f);
    }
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

  public static void ContactoEstocada(Vector3 punto, bool critico, float opacidad = 1f)
  {
    Color ambar = Oro;
    Brillo(punto, critico ? Oro : Acero, critico ? 1.3f : .74f, .84f * opacidad);
    VfxKit.Destello(punto, Blanco, 0.06f, critico ? 0.36f : 0.23f, 0.13f, 0.75f * opacidad);
    VfxKit.Rafaga(punto, Blanco, ambar, critico ? 5 : 3, new VfxKit.Particulas
    {
      radio = 0.035f, velMin = 0.55f, velMax = 1.45f, tamMin = 0.012f, tamMax = 0.024f,
      vidaMin = 0.12f, vidaMax = 0.24f, gravedad = 1.1f, alphaPico = 0.9f * opacidad
    });
  }

  /// <summary>Carga de Estoque: pulso de acero leve en los pies al arrancar el recorrido. intensidad 0..1.</summary>
  public static void ArranqueCargaDeEstoque(Unidad duelista, float intensidad)
  {
    if (duelista == null) { return; }
    intensidad = Mathf.Clamp01(intensidad);
    Vector3 talon = VfxKit.Pies(duelista) + Vector3.up * (.045f * VfxKit.Cas);
    Vector3 cola = Vector3.left * (VfxKit.Frente(duelista) * VfxKit.Cas * (.24f + .32f*intensidad));
    VfxKit.Linea(talon, talon+cola, Acero, .026f, .18f, .29f);
    VfxKit.AnilloSuelo(VfxKit.Pies(duelista), Acero, 0.15f, 0.55f + 0.2f * intensidad, 0.3f, 0.1f + 0.08f * intensidad);
  }

  /// <summary>
  /// Carga de Estoque: linea de corte que sigue a la Duelista por la fila (Seguir) y se enciende al final (Cortar).
  /// intensidad 0..1 (casillas avanzadas / 3): mas recorrido, linea mas gruesa y brillante.
  /// </summary>
  public static CorteFilaEstoqueFx IniciarCorteFila(Vector3 desde, float intensidad)
  {
    GameObject raiz = new GameObject("Vfx_CorteFilaEstoque");
    raiz.transform.position = desde;
    CorteFilaEstoqueFx fx = raiz.AddComponent<CorteFilaEstoqueFx>();
    fx.Configurar(desde, Mathf.Clamp01(intensidad), Acero, Blanco);
    return fx;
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

    float cas = VfxKit.Cas * EscalaVisual(duelista);
    float frente = VfxKit.Frente(duelista);
    Vector3 pecho = VfxKit.Pecho(duelista, 0.55f * EscalaVisual(duelista));
    Vector3 a = pecho + new Vector3(frente * cas * 0.1f, cas * 0.35f, 0f);
    Vector3 b = pecho + new Vector3(frente * cas * 0.42f, -cas * 0.1f, 0f);
    Vector3 medio = (a+b)*.5f + Vector3.right * (frente * cas * .1f);
    Vector3 previo = a;
    for (int i=1;i<=6;i++)
    {
      float t = i/6f;
      Vector3 p = Vector3.Lerp(Vector3.Lerp(a,medio,t),Vector3.Lerp(medio,b,t),t);
      VfxKit.Linea(previo,p,Oro,.042f,.23f,.64f,i*.018f);
      previo = p;
    }
    Brillo(b,Oro,.85f,.9f,.11f);
    VfxKit.Linea(a, b, Blanco, .013f, .2f, .46f, .08f);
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
    var motor = SecuenciaDuelista.Motor(duelista);
    if (motor != null && motor.UsaSecuenciaDuelista)
      Brillo(motor.PuntaPasadaEstocada(), Acero, 1.05f, .94f);
    VfxKit.Columna(pies, Acero, .36f, .9f, .46f, .095f);
    VfxKit.Rafaga(VfxKit.Pecho(duelista, 0.2f * EscalaVisual(duelista)), Blanco, Acero, 5, new VfxKit.Particulas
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
    Vector3 pecho = VfxKit.Pecho(duelista, 0.55f * EscalaVisual(duelista));
    VfxKit.AnilloSuelo(pies, Aire, 0.3f, 1.0f, 0.8f, 0.18f);
    VfxKit.AnilloVertical(pecho, Aire, .53f, .12f, .25f, .22f);
    VfxKit.AnilloVertical(pecho, Blanco, .1f, .68f, .55f, .17f, .24f);
    VfxKit.Destello(pecho, Aire, .08f, .55f, .52f, .21f, .19f);
    VfxKit.Rafaga(pies, Blanco, Aire, 7, new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.3f, velMin = 0.02f, velMax = 0.08f,
      tamMin = 0.018f, tamMax = 0.04f, vidaMin = 0.8f, vidaMax = 1.3f, alphaPico = 0.6f, ascenso = 0.35f
    });
  }
}

/// <summary>
/// Linea de corte de la Carga de Estoque: un trazo tenue que acompaña a la Duelista mientras recorre la fila
/// y, al terminar, se enciende un instante (con un brillo que corre por la linea) y se apaga.
/// Respeta la pausa del combate y se destruye sola.
/// </summary>
public class CorteFilaEstoqueFx : MonoBehaviour
{
  private const float VidaMaximaSinCortar = 6f;

  private SpriteRenderer halo;
  private SpriteRenderer nucleo;
  private SpriteRenderer brillo;
  private Color colorHalo;
  private Color colorNucleo;
  private Vector3 desde;
  private Vector3 hasta;
  private float largo;
  private float intensidad;
  private float cas;
  private bool cortando;
  private float t;
  private float duracionCorte;

  private float AlphaHaloTrazo { get { return 0.05f + 0.05f * intensidad; } }
  private float AlphaNucleoTrazo { get { return 0.1f + 0.12f * intensidad; } }
  private float AlphaHaloCorte { get { return 0.06f + 0.11f * intensidad; } }
  private float AlphaNucleoCorte { get { return 0.24f + 0.3f * intensidad; } }
  private float GrosorHalo { get { return cas * (0.07f + 0.07f * intensidad); } }
  private float GrosorNucleo { get { return cas * (0.01f + 0.01f * intensidad); } }

  public void Configurar(Vector3 inicio, float intensidad01, Color acero, Color blanco)
  {
    desde = inicio;
    hasta = inicio;
    intensidad = Mathf.Clamp01(intensidad01);
    cas = VfxKit.Cas;
    colorHalo = acero;
    colorNucleo = blanco;

    halo = CrearSprite("Halo", VfxKit.ObtenerSpriteLinea(), acero);
    nucleo = CrearSprite("Nucleo", VfxKit.ObtenerSpriteLinea(), blanco);
    brillo = CrearSprite("Brillo", PosturaDefensivaVFX.ObtenerSpriteSuave(), blanco);
    GulekGulVfx.AlFrente(gameObject);
    nucleo.sortingOrder = halo.sortingOrder + 1;
    brillo.sortingOrder = halo.sortingOrder + 2;
    brillo.enabled = false;

    Colocar(1f);
  }

  /// <summary>Estira el trazo hasta la punta (posicion actual de la Duelista).</summary>
  public void Seguir(Vector3 punta)
  {
    if (cortando) { return; }
    hasta = punta;
    Colocar(1f);
    PonerAlpha(halo, colorHalo, AlphaHaloTrazo);
    PonerAlpha(nucleo, colorNucleo, AlphaNucleoTrazo);
  }

  public void Seguir(Vector3 cola, Vector3 punta)
  {
    desde = cola;
    Seguir(punta);
  }

  /// <summary>Enciende el corte en toda la fila y lo deja apagarse solo.</summary>
  public void Cortar(Vector3 punta)
  {
    if (cortando) { return; }
    hasta = punta;
    cortando = true;
    t = 0f;
    duracionCorte = .35f + .17f * intensidad;
    Vector3 eco = Vector3.up * (.048f * cas);
    VfxKit.Linea(desde+eco, hasta, colorHalo, .014f, .19f, .22f + .2f*intensidad, .04f);
    Colocar(1f);
    brillo.enabled = true;
    PonerAlpha(brillo, colorNucleo, 0f);

    // Motas finas de acero a lo largo del corte: mas cuanto mas recorrido.
    int puntos = 1 + Mathf.RoundToInt(2f * intensidad);
    for (int i = 0; i < puntos; i++)
    {
      Vector3 p = Vector3.Lerp(desde, hasta, (i + 1f) / (puntos + 1f));
      VfxKit.Rafaga(p, colorNucleo, colorHalo, 2, new VfxKit.Particulas
      {
        radio = 0.05f, velMin = 0.15f, velMax = 0.45f, tamMin = 0.01f, tamMax = 0.022f,
        vidaMin = 0.25f, vidaMax = 0.45f, gravedad = 0.4f, alphaPico = 0.45f + 0.3f * intensidad
      }, 0.03f * i);
    }

    VfxKit.Destello(hasta, colorNucleo, 0.08f, 0.3f + 0.25f * intensidad, 0.22f, 0.18f + 0.3f * intensidad, 0f, 1.6f);
  }

  private void Update()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    t += Time.deltaTime;
    if (!cortando)
    {
      // Seguridad: si nadie enciende el corte, el trazo no queda colgado.
      if (t > VidaMaximaSinCortar) { Destroy(gameObject); }
      return;
    }

    float k = Mathf.Clamp01(t / Mathf.Max(0.05f, duracionCorte));
    float sube = Mathf.Clamp01(k / 0.1f);
    float baja = k <= 0.1f ? 1f : Mathf.Pow(1f - (k - 0.1f) / 0.9f, 2f);

    Colocar(Mathf.Lerp(1f, 1.5f, sube) * Mathf.Lerp(0.35f, 1f, baja));
    PonerAlpha(halo, colorHalo, Mathf.Lerp(AlphaHaloTrazo, AlphaHaloCorte, sube) * baja);
    PonerAlpha(nucleo, colorNucleo, Mathf.Lerp(AlphaNucleoTrazo, AlphaNucleoCorte, sube) * baja);

    // Brillo que corre por la linea, del inicio al final, en la primera parte del corte.
    const float tramoBrillo = 0.45f;
    if (k < tramoBrillo && largo > 0.0001f)
    {
      float kb = k / tramoBrillo;
      float avance = 1f - Mathf.Pow(1f - kb, 2f);
      brillo.transform.localPosition = new Vector3(Mathf.Lerp(-0.5f, 0.5f, avance) * largo, 0f, 0f);
      float tamBrillo = cas * (0.45f + 0.3f * intensidad);
      brillo.transform.localScale = new Vector3(tamBrillo, tamBrillo * 0.22f, 1f);
      PonerAlpha(brillo, colorNucleo, (0.14f + 0.23f * intensidad) * Mathf.Sin(Mathf.PI * kb));
    }
    else if (brillo.enabled)
    {
      brillo.enabled = false;
    }

    if (k >= 1f) { Destroy(gameObject); }
  }

  private void Colocar(float factorGrosor)
  {
    Vector3 delta = hasta - desde;
    largo = delta.magnitude;
    transform.position = (desde + hasta) * 0.5f;
    if (largo > 0.0001f)
    {
      transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    Escalar(halo, largo * 1.04f, GrosorHalo * factorGrosor);
    Escalar(nucleo, largo, GrosorNucleo * factorGrosor);
  }

  private static void Escalar(SpriteRenderer sr, float ancho, float alto)
  {
    if (sr == null || sr.sprite == null) { return; }
    Vector3 tam = sr.sprite.bounds.size;
    sr.transform.localScale = new Vector3(
      Mathf.Max(0.0001f, ancho) / Mathf.Max(0.0001f, tam.x),
      Mathf.Max(0.0001f, alto) / Mathf.Max(0.0001f, tam.y),
      1f);
  }

  private static void PonerAlpha(SpriteRenderer sr, Color color, float alpha)
  {
    if (sr == null) { return; }
    sr.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
  }

  private SpriteRenderer CrearSprite(string nombre, Sprite sprite, Color color)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(transform, false);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.sortingLayerID = 0;
    sr.color = new Color(color.r, color.g, color.b, 0f);
    return sr;
  }
}
