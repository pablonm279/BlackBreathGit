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

  internal static void LanzarLlamarada(Unidad origen, Unidad objetivo)
  {
    var a=VfxKit.PuntoSalida(origen);
    var b=VfxKit.PuntoEntrada(objetivo);
    Hebras(a,b,Ascua,.34f,.16f);
    VfxKit.AnilloVertical(b,Ascua,.11f,.72f,.34f,.55f);
    VfxKit.Destello(b,Hueso,.10f,.53f,.22f,.67f);
    VfxKit.Humo(b,Tinta,2,.16f,.15f,.32f,.31f,.15f,.12f);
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
