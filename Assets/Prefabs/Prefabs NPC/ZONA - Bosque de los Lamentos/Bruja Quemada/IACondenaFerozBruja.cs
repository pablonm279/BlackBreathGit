using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class IACondenaFerozBruja : IAHabilidad
{
  private const int CooldownCondenaFeroz = 3;
  private const int PrioridadCondenaFeroz = 11;
  private const int DuracionCondena = 3;
  private const int DuracionBuff = 3;
  private const string NombreBuff = "Condena Feroz";

  [SerializeField] private AudioClip sfxCondenaFeroz;
  [SerializeField] private float volumenSfxCondenaFeroz = 0.85f;

  void Awake()
  {
    nombre = "Condena Feroz";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 1;
    esMelee = false;
    hAlcance = 1;
    hCooldownMax = CooldownCondenaFeroz;
    esHostil = false;
    prioridad = PrioridadCondenaFeroz;
    costoAP = 3;
    afectaObstaculos = false;
    fuerzaPoseAtaque = false;
    hActualCooldown = ObtenerCooldownInicialRandom();
  }

  private int ObtenerCooldownInicialRandom()
  {
    return hCooldownMax > 0 ? UnityEngine.Random.Range(0, hCooldownMax + 1) : 0;
  }

  public override List<object> ListaHayObjetivosAlAlcance()
  {
    return ObtenerAliadosValidos()
      .Cast<object>()
      .ToList();
  }

  public override object EstablecerObjetivoPrioritario()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    if (scEstaUnidad == null)
    {
      return null;
    }

    return ObtenerAliadosValidos()
      .OrderBy(unidad => unidad.TieneBuffNombre(NombreBuff) ? 1 : 0)
      .ThenBy(unidad => unidad.estado_Condenado >= DuracionCondena ? 1 : 0)
      .ThenByDescending(unidad => unidad.CasillaPosicion != null ? unidad.CasillaPosicion.posX : 0)
      .ThenBy(unidad => unidad.CasillaPosicion != null && scEstaUnidad.CasillaPosicion != null
        ? Mathf.Abs(unidad.CasillaPosicion.posY - scEstaUnidad.CasillaPosicion.posY)
        : 99)
      .ThenByDescending(unidad => unidad.mod_Ataque + unidad.mod_CarPoder)
      .FirstOrDefault();
  }

  public async override Task ActivarHabilidad()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    Unidad objetivo = EstablecerObjetivoPrioritario() as Unidad;
    if (scEstaUnidad == null || objetivo == null)
    {
      return;
    }

    hActualCooldown = hCooldownMax;
    scEstaUnidad.CambiarAPActual(-costoAP);
    PrepararInicioAnimacion(null, objetivo);
    scEstaUnidad.ReproducirAnimacionHabilidadNoHostil();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Condena", .525f);
    BrujaQuemadaVfx.TejerCondena(scEstaUnidad, objetivo);

    await BattleManager.DelayCombateAsync(525);

    AplicarEfectosHabilidad(objetivo);

    await BattleManager.DelayCombateAsync(180);
  }

  public override void EjecutarEfectosHabilidad(object obj)
  {
    if (!(obj is Unidad objetivo) || objetivo.HP_actual <= 0)
    {
      return;
    }

    objetivo.estado_Condenado = Mathf.Max(objetivo.estado_Condenado, DuracionCondena);
    objetivo.GenerarTextoFlotante(TRADU.i != null ? TRADU.i.Traducir("Condenado") : "Condenado", new Color(0.78f, 0.4f, 0.95f));

    objetivo.RemoverBuffNombre(NombreBuff);

    Buff buff = new Buff
    {
      buffNombre = NombreBuff,
     // buffDescr = "+15% Daño, +2 Ataque, +5 TS Mental.",
      boolfDebufftBuff = true,
      DuracionBuffRondas = DuracionBuff,
      cantDanioPorcentaje = 15f,
      cantAtaque = 2f,
      cantTsMental = 5f,
      esBuffVisibleUI = true,
      esRemovible = true,
      esStackeable = false
    };

    buff.AplicarBuff(objetivo, scEstaUnidad, true);
    ComponentCopier.CopyComponent(buff, objetivo.gameObject);

    BrujaQuemadaVfx.SellarCondena(objetivo);
    BattleManager.Instance?.scUIInfoChar?.ActualizarInfoChar(objetivo);

    if (BattleManager.Instance != null)
    {
      BattleManager.Instance.EscribirLog($"{scEstaUnidad.uNombre} {ObtenerTextoAplicacion()} {objetivo.uNombre}.");
    }
  }

  private List<Unidad> ObtenerAliadosValidos()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null || scEstaUnidad.CasillaPosicion.ladoGO == null)
    {
      return new List<Unidad>();
    }

    LadoManager ladoPropio = scEstaUnidad.CasillaPosicion.ladoGO.GetComponent<LadoManager>();
    if (ladoPropio == null)
    {
      return new List<Unidad>();
    }

    ladoPropio.ActualizarListaDeUnidadesEnLado();

    return ladoPropio.unidadesLado
      .Where(unidad => unidad != null)
      .Where(unidad => unidad != scEstaUnidad)
      .Where(unidad => unidad.HP_actual > 0)
      .Where(unidad => !unidad.TieneBuffNombre(NombreBuff) || unidad.estado_Condenado < DuracionCondena)
      .ToList();
  }

  private static Vector3 ObtenerPosicionVisual(Unidad unidad)
  {
    if (unidad == null)
    {
      return Vector3.zero;
    }

    if (unidad.puntoEntrante != null)
    {
      return unidad.puntoEntrante.position;
    }

    return unidad.transform.position + Vector3.up * 0.45f;
  }

  private void ReproducirSfxCondenaFeroz()
  {
    if (sfxCondenaFeroz == null)
    {
      return;
    }

    Vector3 posicion = scEstaUnidad != null
      ? ObtenerPosicionVisual(scEstaUnidad)
      : transform.position;
    AjustesAudio.ReproducirClipEnPunto(sfxCondenaFeroz, posicion, Mathf.Clamp01(volumenSfxCondenaFeroz));
  }

  private string ObtenerTextoAplicacion()
  {
    if (TRADU.i == null)
    {
      return "desata Condena Feroz sobre";
    }

    switch (TRADU.i.nIdioma)
    {
      case TRADU.IdiomaIngles:
        return "unleashes Fierce Condemnation on";
      case TRADU.IdiomaPortugues:
        return "libera Condenacao Feroz sobre";
      case TRADU.IdiomaChinoSimplificado:
        return "释放凶暴定罪于";
      default:
        return "desata Condena Feroz sobre";
    }
  }
}

// Solo Bruja Quemada: los estados y tiempos de combate viven en sus habilidades.
internal static class BrujaQuemadaVfx
{
  static readonly Color Ascua = new Color(.94f,.43f,.13f);
  static readonly Color Hueso = new Color(1f,.84f,.56f);
  static readonly Color Malva = new Color(.62f,.37f,.78f);
  static readonly Color Liquen = new Color(.48f,.77f,.57f);
  static readonly Color Tinta = new Color(.15f,.21f,.17f);

  internal static bool EsBruja(Unidad u) => u && u.GetComponent<IACondenaFerozBruja>();

  internal static void Preparar(Unidad u, Color tono, float duracion)
  {
    var origen = VfxKit.PuntoSalida(u);
    VfxKit.AnilloSuelo(VfxKit.Pies(u),tono,.86f,.29f,duracion,.36f);
    VfxKit.AnilloVertical(origen,tono,.44f,.075f,duracion,.50f);
    VfxKit.Destello(origen,Hueso,.05f,.25f,.22f,.44f,duracion*.38f);
  }

  static void Hebras(Vector3 a, Vector3 b, Color tono, float duracion, float curva)
  {
    VfxKit.Linea(a,b,Hueso,.026f,duracion*.68f,.75f);
    float cas = VfxKit.Cas;
    for(int i=-1;i<=1;i+=2)
    {
      var mitad=Vector3.Lerp(a,b,.5f)+Vector3.up*(i*curva*cas);
      VfxKit.Linea(a,mitad,tono,.058f,duracion,.48f);
      VfxKit.Linea(mitad,b,tono,.048f,duracion,.48f);
    }
  }

  internal static LlamaBrujaFx CargarLlamarada(Unidad origen, Unidad objetivo, float duracion)
  {
    VfxKit.AnilloSuelo(VfxKit.Pies(origen),EnemigoSoporteVfx.ColorBrasa,.86f,.29f,duracion,.36f * LlamaBrujaFx.Intensidad);
    return LlamaBrujaFx.Crear(origen, objetivo, duracion);
  }

  internal static void LanzarLlamarada(Unidad origen, Unidad objetivo, LlamaBrujaFx llama)
  {
    var b=VfxKit.PuntoEntrada(objetivo);
    if (!llama) llama = LlamaBrujaFx.Crear(origen, objetivo, .45f);
    llama.Impactar(b);
    VfxKit.AnilloVertical(b,Ascua,.11f,.72f,.34f,.55f * LlamaBrujaFx.Intensidad);
    VfxKit.Destello(b,Hueso,.10f,.53f,.22f,.67f * LlamaBrujaFx.Intensidad);
    VfxKit.Humo(b,Tinta,2,.16f,.15f,.32f,.31f * LlamaBrujaFx.Intensidad,.15f,.12f);
  }

  internal static void TejerCondena(Unidad origen, Unidad aliado)
  {
    Preparar(origen,Malva,.525f);
    Hebras(VfxKit.PuntoSalida(origen),VfxKit.PuntoEntrada(aliado),Malva,.52f,.18f);
  }

  internal static void SellarCondena(Unidad aliado)
  {
    var pies=VfxKit.Pies(aliado);
    var pecho=VfxKit.Pecho(aliado,.66f);
    VfxKit.AnilloSuelo(pies,Malva,.92f,.61f,.87f,.54f);
    VfxKit.AnilloVertical(pecho,Malva,.62f,.32f,.70f,.53f);
    VfxKit.Destello(pecho,Hueso,.13f,.44f,.24f,.65f);
    VfxKit.Columna(pies,Malva,.38f,1.08f,.58f,.23f,.10f);
  }

  internal static void Brotar(Casilla casilla)
  {
    var piso=casilla.transform.position;
    VfxKit.AnilloSuelo(piso,Liquen,.18f,1.0f,.64f,.62f);
    VfxKit.AnilloSuelo(piso,Hueso,1.0f,.48f,.54f,.31f,.11f);
    VfxKit.Columna(piso,Liquen,.37f,1.14f,.63f,.54f);
    var centro=piso+Vector3.up*(VfxKit.Cas*.29f);
    VfxKit.Destello(centro,Hueso,.10f,.53f,.23f,.58f);
    VfxKit.Humo(centro,Tinta,3,.27f,.18f,.35f,.34f,.18f,.08f);
  }

  internal static void Estertor(Vector3 origen, Unidad objetivo)
  {
    var b=VfxKit.PuntoEntrada(objetivo);
    Hebras(origen,b,Liquen,.41f,.19f);
    VfxKit.AnilloVertical(b,Liquen,.15f,.73f,.44f,.64f);
    VfxKit.Destello(b,Hueso,.10f,.41f,.19f,.59f);
    VfxKit.Humo(b,Tinta,3,.20f,.18f,.37f,.33f,.18f,.10f);
  }

  internal static void Resistencia(Unidad objetivo)
  {
    // Cierre tenue, sin impacto: no confundir un salvado con daño.
    VfxKit.AnilloVertical(VfxKit.PuntoEntrada(objetivo),Liquen,.33f,.08f,.24f,.26f);
  }
}

// Un solo dibujo dinámico para la brasa, el chorro y las chispas de contacto.
// El reloj anticipa el recorrido. Solo el golpe confirmado enciende al blanco.
internal sealed class LlamaBrujaFx : MonoBehaviour
{
  internal const float Intensidad = .85f;
  static readonly Color Rojo = new Color(1f,.15f,.025f);
  static readonly Color Oro = new Color(1f,.55f,.055f);
  static readonly Color Nucleo = new Color(1f,.95f,.67f);
  static Material material;
  readonly List<Vector3> puntos = new List<Vector3>(1800);
  readonly List<Color32> colores = new List<Color32>(1800);
  readonly List<int> indices = new List<int>(9000);
  Mesh malla;
  Unidad origen, objetivo;
  Vector3 contacto;
  float carga, edad, casilla;
  bool impacto;

  internal static LlamaBrujaFx Crear(Unidad u, Unidad blanco, float espera)
  {
    var go = new GameObject("Bruja Quemada · Llamarada");
    var fx = go.AddComponent<LlamaBrujaFx>();
    fx.origen = u;
    fx.objetivo = blanco;
    fx.carga = espera;
    fx.casilla = Mathf.Max(.001f,VfxKit.Cas);
    fx.malla = new Mesh { name="Fuego del bastón" };
    fx.malla.MarkDynamic();
    go.AddComponent<MeshFilter>().sharedMesh = fx.malla;
    if (!material) material = new Material(ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default"))
    {
      name="Ascua de la Bruja", mainTexture=Texture2D.whiteTexture, hideFlags=HideFlags.HideAndDontSave
    };
    var r = go.AddComponent<MeshRenderer>();
    r.sharedMaterial = material;
    r.sortingLayerName = "Unidades";
    r.sortingOrder = 5000;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    r.receiveShadows = false;
    return fx;
  }

  internal void Impactar(Vector3 punto)
  {
    impacto = true;
    contacto = punto;
    edad = 0;
  }

  void OnDestroy() { if (malla) Destroy(malla); }

  void Vertice(Vector3 p, Color c, float alpha)
  {
    puntos.Add(p);
    c.a = Mathf.Clamp01(alpha) * Intensidad;
    colores.Add(c);
  }

  // Halo exterior, borde rojo, cuerpo de oro y filo incandescente.
  void Corte(Vector3 p, Vector3 r, float a, bool inicio)
  {
    int n = puntos.Count;
    Vertice(p-r*2.35f,Rojo,0);
    Vertice(p-r,Rojo,a*.18f);
    Vertice(p-r*.68f,Rojo,a*.92f);
    Vertice(p-r*.41f,Oro,a);
    Vertice(p,Nucleo,a);
    Vertice(p+r*.41f,Oro,a);
    Vertice(p+r*.68f,Rojo,a*.92f);
    Vertice(p+r,Rojo,a*.18f);
    Vertice(p+r*2.35f,Rojo,0);
    if (inicio) return;
    for (int j=n; j<n+8; j++)
    {
      indices.Add(j-9); indices.Add(j); indices.Add(j+1);
      indices.Add(j-9); indices.Add(j+1); indices.Add(j-8);
    }
  }

  static Vector3 Normal(Vector3 d) => new Vector3(-d.y,d.x,0).normalized;

  void Lengua(Vector3 p, Vector3 d, float ancho, float curva, float a)
  {
    Vector3 n = Normal(d);
    for (int i=0; i<=10; i++)
    {
      float t = i*.1f;
      float lomo = Mathf.Sin(Mathf.PI*t);
      Corte(p+d*t+n*(curva*lomo*(1.9f-2.8f*t)),n*(ancho*lomo*(1.60f-1.3f*t)),a,i==0);
    }
  }

  void Fuego(Vector3 p, float fuerza, float fase)
  {
    for (int i=-1; i<=1; i++)
    {
      float balanceo = Mathf.Sin(fase*23+i*2);
      Vector3 d = new Vector3(i*.084f+.055f*balanceo,.29f-.115f*Mathf.Abs(i)+.065f*balanceo,0);
      Lengua(p-Vector3.up*(.065f*fuerza),d*fuerza,.062f*fuerza,.054f*balanceo*fuerza,Mathf.Clamp01(fuerza*2));
    }
  }

  void LateUpdate()
  {
    if (BattleManager.Instance && BattleManager.Instance.PausaCombateActiva) return;
    if (!origen || (!impacto && (!objetivo || edad>carga+.08f)) || (impacto && edad>.46f))
    {
      Destroy(gameObject);
      return;
    }
    var cam = Camera.main;
    transform.rotation = cam ? cam.transform.rotation : Quaternion.identity;
    transform.localScale = Vector3.one*casilla;
    transform.position = SecuenciaNPC.De(origen)?.PuntaBastonBruja() ?? VfxKit.PuntoSalida(origen);
    Vector3 destino = transform.InverseTransformPoint(impacto ? contacto : VfxKit.PuntoEntrada(objetivo));
    Vector3 normal = Normal(destino);
    if (normal.y<0) normal = -normal;
    float largo = new Vector2(destino.x,destino.y).magnitude;
    float fase = impacto ? carga+edad : edad;
    float fuerza = impacto ? 1-Mathf.SmoothStep(0,1,edad/.32f) : Mathf.SmoothStep(0,1,edad/carga);
    puntos.Clear(); colores.Clear(); indices.Clear();
    Fuego(Vector3.zero,.78f*fuerza,fase);

    float fin = impacto ? 1 : .95f*Mathf.Clamp01((edad-carga+.135f)/.135f);
    float inicio = impacto ? Mathf.SmoothStep(0,1,(edad-.15f)/.18f) : 0;
    if (fin>inicio && largo>.01f)
    {
      float a = impacto ? 1-Mathf.SmoothStep(0,1,(edad-.20f)/.15f) : 1;
      int baseChorro = puntos.Count;
      for (int i=0; i<=80; i++)
      {
        float t = Mathf.Lerp(inicio,fin,i/80f);
        float onda = t*largo*9-fase*39;
        float llama = Mathf.Sin(onda)+.45f*Mathf.Sin(onda*1.86f+fase*12);
        float arco = Mathf.Sin(t*Mathf.PI);
        Vector3 p = destino*t+normal*(arco*(.075f+.026f*llama));
        float cola = Mathf.SmoothStep(0,1,(t-inicio)*largo*3.5f);
        float punta = Mathf.SmoothStep(0,1,(fin-t)*largo*5f);
        float radio = (.044f+.014f*llama+.008f*t)*Mathf.Lerp(.15f,1,cola*punta);
        Corte(p,normal*radio,a*cola*punta,i==0);
      }
      // Las lenguas nacen de la curva ya dibujada y avanzan hacia el blanco.
      int cantidad = Mathf.Clamp(Mathf.RoundToInt(largo*3.4f),4,21);
      for (int j=0; j<cantidad; j++)
      {
        float semilla = Mathf.Sin(j*17.3f);
        float t = Mathf.Repeat((j+.5f+.31f*semilla)/cantidad+fase*2.6f/largo,1f);
        if (t<=inicio || t>=fin) continue;
        int seccion = Mathf.RoundToInt(Mathf.InverseLerp(inicio,fin,t)*80);
        Vector3 p = puntos[baseChorro+seccion*9+4];
        float onda = t*largo*9-fase*39;
        float lado = j%3==1 ? -.56f : 1;
        float alto = (.092f+.044f*Mathf.Sin(onda)+.022f*semilla)*lado;
        float borde = Mathf.SmoothStep(0,1,Mathf.Min(t-inicio,fin-t)*largo*6f);
        Vector3 punta = destino*Mathf.Min((.27f+.092f*semilla)/largo,(fin-t)*.92f)+normal*alto;
        Lengua(p,punta,.035f+.011f*semilla,.048f*lado,a*borde*.92f);
      }
    }
    if (impacto)
    {
      float t = edad/.46f;
      Fuego(destino,1.25f*(1-t*t),fase);
      for (int i=0; i<13; i++)
      {
        float ang = i*2.4f;
        var d = new Vector3(Mathf.Cos(ang),Mathf.Sin(ang),0);
        Vector3 p = destino+d*((.24f+.12f*Mathf.Sin(i*7))*(1-(1-t)*(1-t)))+Vector3.up*(.27f*t*t);
        Corte(p-d*.048f,Vector3.zero,0,true);
        Corte(p,Normal(d)*(.017f*(1-t)),1-t*t,false);
        Corte(p+d*.025f,Vector3.zero,0,false);
      }
    }
    malla.Clear();
    malla.SetVertices(puntos);
    malla.SetColors(colores);
    malla.SetTriangles(indices,0);
    // DelayCombateAsync espera tiempo real. Descontar la velocidad de combate
    // de la carga sin contar las pausas ni el tiempo de render de una captura.
    if (impacto) edad += Time.deltaTime;
    else if (Time.timeScale>0) edad += Time.deltaTime/Time.timeScale;
  }
}
