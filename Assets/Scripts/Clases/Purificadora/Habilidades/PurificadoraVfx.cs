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

  public static void Golpe(Unidad u,int resultado)
  {
    if (u==null || resultado<=0) return;
    float k=Fuerza(resultado);
    Vector3 p=VfxKit.PuntoEntrada(u);
    LazoPurificadoraFx.Crear(p,LazoPurificadoraFx.Forma.Golpe,Oro,.25f,k);
    VfxKit.Destello(p,Blanco,.08f,.49f*k,.19f,.83f);
    VfxKit.Rafaga(p,Blanco,Oro,resultado==3?11:5,new VfxKit.Particulas {
      radio=.04f,velMin=.32f,velMax=1.2f,vidaMin=.12f,vidaMax=.34f,tamMin=.018f,tamMax=.045f,gravedad=.28f });
  }

  public static void Enmendar(Unidad u)
  {
    if (u==null) return;
    var menta=new Color(.49f,1f,.78f);
    LazoPurificadoraFx.Crear(VfxKit.Pies(u),LazoPurificadoraFx.Forma.Coser,menta,.89f,VfxKit.Esc(u));
    VfxKit.Destello(VfxKit.Pecho(u),menta,.13f,.86f,.54f,.47f,.22f);
  }

  public static void Purificar(Unidad u)
  {
    if (u==null) return;
    var p=VfxKit.Pies(u);
    LazoPurificadoraFx.Crear(p,LazoPurificadoraFx.Forma.Limpiar,Cielo,.68f,VfxKit.Esc(u));
    VfxKit.AnilloSuelo(p,Cielo,.12f,1.07f,.46f,.43f,.23f);
    VfxKit.Columna(p,Blanco,.24f,1.22f,.32f,.49f,.2f);
  }

  public static void Barrera(Casilla c,bool centro)
  {
    if (c==null) return;
    var p=c.transform.position;
    VfxKit.AnilloSuelo(p,Cielo,.18f,.93f,.63f,centro?.46f:.27f,centro?0:.13f);
    if (centro) LazoPurificadoraFx.Crear(p,LazoPurificadoraFx.Forma.Barrera,Oro,.76f);
  }

  public static void Proteger(Unidad u)
  {
    if (u==null) return;
    LazoPurificadoraFx.Crear(VfxKit.Pies(u),LazoPurificadoraFx.Forma.Barrera,Cielo,.72f,VfxKit.Esc(u));
    VfxKit.Destello(VfxKit.Pecho(u),Cielo,.89f,.24f,.43f,.24f);
  }

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  /// <summary>Pilar: una columna de luz asciende desde la casilla y el suelo se ilumina un instante.</summary>
  public static void PilarDeLuz(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    LazoPurificadoraFx.Crear(suelo,LazoPurificadoraFx.Forma.Pilar,Oro,.91f,1f,retraso);
    VfxKit.Columna(suelo,Blanco,.18f,1.72f,.4f,.57f,retraso+.09f);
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
    LazoPurificadoraFx.Crear(pies,LazoPurificadoraFx.Forma.Salmo,Oro,.81f,VfxKit.Esc(aliado),retraso);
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
    LazoPurificadoraFx.Crear(pecho,LazoPurificadoraFx.Forma.Sello,Brasa,.56f,esc);
    VfxKit.Columna(pies,Oro,.26f,1.2f*esc,.35f,.29f,.14f);
    VfxKit.Destello(pecho, Blanco, 0.2f, 0.6f, 0.4f, 0.2f, 0.15f);
  }

  // ------------------------------------------------------------------ Llama Divina

  /// <summary>Llama dorada nitida: nucleo blanco caliente, halo chico que titila, cola de fuego y chispas.
  /// Va en una raiz aparte que sigue al proyectil (sin heredar su escala ni rotacion) y se apaga sola al impactar.</summary>
  public static void AdornarLlama(GameObject proyectil)
  {
    if (proyectil == null) { return; }

    GameObject raiz = new GameObject("LlamaDivina_Fx");
    raiz.transform.position = proyectil.transform.position;
    raiz.AddComponent<LlamaDivinaProyectilFx>().Iniciar(proyectil.transform, Blanco, Oro, Brasa);
  }

  private static Sprite spriteNucleo;

  /// <summary>Punto de luz con caida pronunciada: centro denso y borde corto (sin velo grande alrededor).</summary>
  internal static Sprite ObtenerSpriteNucleo()
  {
    if (spriteNucleo != null) { return spriteNucleo; }

    const int size = 64;
    Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
    {
      name = "Purificadora_Nucleo",
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear
    };

    float half = (size - 1) * 0.5f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float r = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
        float a = Mathf.Clamp01(1f - r);
        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(a, 2.4f)));
      }
    }

    tex.Apply(false, false);
    spriteNucleo = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    return spriteNucleo;
  }

  public static void LlamaDivina(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      // La llama se apaga contra el suelo detras del objetivo.
      Vector3 atras = pies + new Vector3(VfxKit.Frente(atacante) * cas * 0.3f, cas * 0.08f, 0f);
      VfxKit.AnilloSuelo(atras, Brasa, 0.15f, 0.55f, 0.35f, 0.18f);
      VfxKit.Rafaga(atras, Oro, Brasa, 3, new VfxKit.Particulas { radio = 0.06f, velMin = 0.2f, velMax = 0.6f, tamMin = 0.018f, tamMax = 0.036f, vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 0.4f, alphaPico = 0.6f });
      return;
    }

    // Impacto con dano: estallido de llama sagrada donde llega el proyectil.
    float k = Fuerza(resultado);
    float esc = VfxKit.Esc(objetivo);
    Vector3 centro = VfxKit.PuntoEntrada(objetivo);

    // Fogonazo: nucleo blanco corto y halo dorado contenido.
    VfxKit.Destello(centro, Blanco, 0.12f, 0.45f * k * esc, 0.2f, 0.9f);
    VfxKit.Destello(centro, Oro, 0.2f, 0.85f * k * esc, 0.35f, 0.38f);
    VfxKit.AnilloVertical(centro, Oro, 0.15f, 0.9f * k * esc, 0.32f, 0.5f);

    LazoPurificadoraFx.Crear(centro,LazoPurificadoraFx.Forma.Fuego,Brasa,.42f,k*esc);

    // Estallido de fuego: brasas que salen disparadas y suben.
    VfxKit.Rafaga(centro, Blanco, Brasa, Mathf.RoundToInt(12 * k), new VfxKit.Particulas
    {
      radio = 0.05f, velMin = 0.5f, velMax = 1.3f, tamMin = 0.03f, tamMax = 0.065f,
      vidaMin = 0.3f, vidaMax = 0.55f, gravedad = -0.25f, alphaPico = 0.95f, picoEn = 0.08f
    });
    // Lenguas de fuego que trepan por la unidad.
    VfxKit.Rafaga(centro - new Vector3(0f, cas * 0.15f * esc, 0f), Oro, Brasa, Mathf.RoundToInt(7 * k), new VfxKit.Particulas
    {
      forma = ParticleSystemShapeType.Circle, horizontal = true, radio = 0.16f * esc, velMin = 0.03f, velMax = 0.12f,
      tamMin = 0.035f, tamMax = 0.07f, vidaMin = 0.45f, vidaMax = 0.8f, alphaPico = 0.8f, ascenso = 1.1f, gravedad = -0.05f
    }, 0.04f);
    VfxKit.AnilloSuelo(pies, Oro, 0.2f, 0.8f * k * esc, 0.45f, 0.2f, 0.03f);

    if (resultado >= 3)
    {
      // Critico: segunda onda y una columna breve de luz.
      VfxKit.AnilloVertical(centro, Blanco, 0.3f, 1.3f * esc, 0.42f, 0.32f, 0.07f);
      VfxKit.Columna(pies, Oro, 0.45f * esc, 1.4f * esc, 0.45f, 0.22f, 0.03f);
    }

    GulekGulVfx.SacudirCamara(0.06f * k, 0.08f);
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

    LazoPurificadoraFx.Crear(cabeza,LazoPurificadoraFx.Forma.Destello,Blanco,.35f,esc,.09f);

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
    fase = Mathf.Abs(GetInstanceID()%997)*.017f;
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

/// <summary>
/// Llama del proyectil de Llama Divina. Sigue al proyectil desde una raiz propia (asi no hereda la escala
/// deformada ni el giro del prefab), titila suave y, cuando el proyectil desaparece, deja de emitir y se apaga.
/// </summary>
public class LlamaDivinaProyectilFx : MonoBehaviour
{
  private Transform proyectil;
  private SpriteRenderer halo;
  private SpriteRenderer nucleo;
  private ParticleSystem cola;
  private ParticleSystem chispas;
  private Color colorHalo;
  private Color colorNucleo;
  private float tamHalo;
  private float tamNucleo;
  private float tiempo;
  private float fase;
  private float apagado = 1f;
  private bool apagando;

  public void Iniciar(Transform objetivo, Color blanco, Color oro, Color brasa)
  {
    proyectil = objetivo;
    fase = Mathf.Abs(GetInstanceID()%997)*.017f;
    float cas = VfxKit.Cas;
    Sprite sprite = PurificadoraVfx.ObtenerSpriteNucleo();

    colorHalo = new Color(oro.r, oro.g, oro.b, 0.45f);
    colorNucleo = new Color(blanco.r, blanco.g, blanco.b, 0.95f);
    tamHalo = cas * 0.37f;
    tamNucleo = cas * 0.15f;
    halo = CrearSprite("Halo", sprite, colorHalo, tamHalo);
    nucleo = CrearSprite("Nucleo", sprite, colorNucleo, tamNucleo);

    // Cola de fuego: particulas casi quietas en el mundo que se achican y pasan de blanco a oro y brasa.
    GameObject goCola = new GameObject("Cola");
    goCola.transform.SetParent(transform, false);
    cola = GulekGulVfx.CrearSistema(goCola.transform, "Cola", 1f, 60);
    var main = cola.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0f, cas * 0.06f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.08f, cas * 0.12f);
    main.startColor = Color.white;
    main.gravityModifier = -0.05f;
    var emision = cola.emission;
    emision.enabled = true;
    emision.rateOverTime = 70f;
    var forma = cola.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.036f;
    var tam = cola.sizeOverLifetime;
    tam.enabled = true;
    tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));
    var col = cola.colorOverLifetime;
    col.enabled = true;
    Gradient g = new Gradient();
    g.SetKeys(
      new[] { new GradientColorKey(blanco, 0f), new GradientColorKey(oro, 0.35f), new GradientColorKey(brasa, 1f) },
      new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
    col.color = new ParticleSystem.MinMaxGradient(g);
    cola.Play();

    // Chispas sueltas que se desprenden y suben.
    GameObject goChispas = new GameObject("Chispas");
    goChispas.transform.SetParent(transform, false);
    chispas = GulekGulVfx.CrearSistema(goChispas.transform, "Chispas", 1f, 30);
    var mainCh = chispas.main;
    mainCh.loop = true;
    mainCh.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
    mainCh.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.08f, cas * 0.3f);
    mainCh.startSize = new ParticleSystem.MinMaxCurve(cas * 0.014f, cas * 0.028f);
    mainCh.startColor = new ParticleSystem.MinMaxGradient(blanco, brasa);
    mainCh.gravityModifier = -0.12f;
    var emisionCh = chispas.emission;
    emisionCh.enabled = true;
    emisionCh.rateOverTime = 16f;
    var formaCh = chispas.shape;
    formaCh.shapeType = ParticleSystemShapeType.Sphere;
    formaCh.radius = cas * 0.04f;
    GulekGulVfx.AplicarGradiente(chispas, oro, 0.85f, 0.1f);
    chispas.Play();

    GulekGulVfx.AlFrente(gameObject);
    // Orden interno: halo detras, luego cola y chispas, nucleo encima de todo (y del prefab).
    cola.GetComponent<ParticleSystemRenderer>().sortingOrder = halo.sortingOrder + 1;
    chispas.GetComponent<ParticleSystemRenderer>().sortingOrder = halo.sortingOrder + 2;
    nucleo.sortingOrder = halo.sortingOrder + 3;

    Seguir();
  }

  private SpriteRenderer CrearSprite(string nombre, Sprite sprite, Color color, float tam)
  {
    GameObject go = new GameObject(nombre);
    go.transform.SetParent(transform, false);
    go.transform.localScale = new Vector3(tam, tam, 1f);
    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
    sr.sprite = sprite;
    sr.sortingLayerID = 0;
    sr.color = color;
    return sr;
  }

  private void Seguir()
  {
    if (proyectil != null) { transform.position = proyectil.position; }
  }

  private void LateUpdate()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { return; }

    tiempo += Time.deltaTime;

    if (!apagando && proyectil == null)
    {
      apagando = true;
      var emision = cola.emission;
      emision.rateOverTime = 0f;
      var emisionCh = chispas.emission;
      emisionCh.rateOverTime = 0f;
      Destroy(gameObject, 0.7f);
    }

    Seguir();

    if (apagando) { apagado = Mathf.MoveTowards(apagado, 0f, Time.deltaTime * 9f); }

    // Titileo de llama: dos senos desfasados para que no se vea mecanico.
    float titileo = 1f + 0.08f * Mathf.Sin(tiempo * 21f + fase) + 0.05f * Mathf.Sin(tiempo * 33f + fase * 1.7f);
    halo.transform.localScale = new Vector3(tamHalo * titileo, tamHalo * titileo, 1f);
    nucleo.transform.localScale = new Vector3(tamNucleo * (2f - titileo), tamNucleo * (2f - titileo), 1f);
    halo.color = new Color(colorHalo.r, colorHalo.g, colorHalo.b, colorHalo.a * apagado * Mathf.Lerp(0.8f, 1f, (titileo - 0.87f) / 0.26f));
    nucleo.color = new Color(colorNucleo.r, colorNucleo.g, colorNucleo.b, colorNucleo.a * apagado);
  }
}


// Dos trazos afilados recorren el motivo del báculo. Coordenadas en casillas.
// Se crean sólo en el impacto, sin usar el generador aleatorio del combate.
internal sealed class LazoPurificadoraFx : MonoBehaviour
{
  internal enum Forma { Coser, Barrera, Salmo, Pilar, Sello, Fuego, Destello, Limpiar, Golpe }
  const int Muestras = 29;
  readonly LineRenderer[] trazos = new LineRenderer[2];
  Forma forma;
  Color tono;
  float reloj, duracion, ancho;
  static readonly AnimationCurve perfil = new AnimationCurve(
    new Keyframe(0,0), new Keyframe(.42f,1), new Keyframe(.84f,.52f), new Keyframe(1,0));

  internal static void Crear(Vector3 punto, Forma tipo, Color color, float segundos, float escala=1, float demora=0)
  {
    var go = new GameObject("Purificadora_" + tipo);
    go.transform.position = punto;
    go.transform.localScale = Vector3.one * (VfxKit.Cas * escala);
    var fx = go.AddComponent<LazoPurificadoraFx>();
    fx.forma=tipo;
    fx.tono=color;
    fx.reloj=-demora;
    fx.duracion=segundos;
    fx.ancho=go.transform.localScale.x*(tipo==Forma.Golpe ? .052f : .024f);
    // Material compartido de sprites, también disponible en las builds sin el editor.
    var luz=go.AddComponent<SpriteRenderer>();
    luz.enabled=false;
    for(int i=0;i<2;i++)
    {
      var hijo=new GameObject("Hebra");
      hijo.transform.SetParent(go.transform,false);
      var lr=hijo.AddComponent<LineRenderer>();
      lr.enabled=false;
      lr.sharedMaterial=luz.sharedMaterial;
      lr.useWorldSpace=false;
      lr.positionCount=Muestras;
      lr.widthCurve=perfil;
      lr.numCornerVertices=2;
      lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
      lr.receiveShadows=false;
      fx.trazos[i]=lr;
    }
    GulekGulVfx.AlFrente(go);
  }

  Vector3 Ruta(float u,float t,float lado)
  {
    float arco=Mathf.Sin(Mathf.PI*u);
    float rombo=1-Mathf.Abs(2*u-1);
    float onda=Mathf.Sin(2*Mathf.PI*u);
    switch(forma)
    {
      case Forma.Coser: return new Vector3(lado*.21f*onda*(1-.45f*t),.12f+.88f*u,0);
      case Forma.Barrera: return new Vector3(lado*.46f*rombo*(.64f+.36f*t),.04f+.97f*u,0);
      case Forma.Salmo: return new Vector3(lado*arco*.46f,.09f+.69f*u+.12f*t,0);
      case Forma.Pilar: return new Vector3(lado*(.21f-.14f*u)*Mathf.Sin(u*8+t*3),1.65f*u,0);
      case Forma.Sello: return new Vector3(lado*.26f*rombo,.55f-.59f*u-.24f*t,0);
      case Forma.Fuego: return new Vector3(lado*arco*.19f+.09f*onda,-.18f+u*.72f,0);
      case Forma.Destello: return new Vector3(.96f*(u-.5f),lado*.12f*rombo*(1-t),0);
      case Forma.Limpiar: return new Vector3(lado*.33f*onda*(1-u),1.15f-1.1f*u,0);
      default: return new Vector3(.74f*(u-.5f),lado*(.16f*arco+.04f)-.31f*u+.18f,0);
    }
  }

  void Update()
  {
    if (BattleManager.Instance!=null && BattleManager.Instance.PausaCombateActiva) return;
    reloj+=Time.deltaTime;
    if (reloj<0) return;
    if (reloj>=duracion) { Destroy(gameObject); return; }
    float t=reloj/duracion;
    float inicio=Mathf.SmoothStep(0,1,(t-.51f)/.49f);
    float fin=Mathf.SmoothStep(0,1,t/.44f);
    for(int i=0;i<2;i++)
    {
      var lr=trazos[i];
      lr.enabled=true;
      lr.widthMultiplier=ancho*(1-.42f*t);
      var color=Color.Lerp(tono,Color.white,i*.44f);
      color.a=.86f*(1-t*t);
      lr.startColor=color;
      lr.endColor=Color.Lerp(color,new Color(1,1,1,color.a),.72f);
      for(int j=0;j<Muestras;j++)
        lr.SetPosition(j,Ruta(Mathf.Lerp(inicio,fin,j/(Muestras-1f)),t,i==0?-1:1));
    }
  }
}
