using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Picado Gelido: el draco se lanza en picada sobre un enemigo (prefiere la retaguardia y a los mas heridos),
/// lo golpea con las garras y vuelve a su sitio. A cambio queda en tierra hasta su proximo turno
/// (derribado: -1 AP, -3 defensa y alcanzable por ataques cuerpo a cuerpo).
/// </summary>
public class IAPicadoGelido : IAHabilidad
{
  [SerializeField] private int bonusAtaque;
  [SerializeField] private int XdDanio;
  [SerializeField] private int daniodX;
  [SerializeField] private int tipoDanio; //1: Cortante
  protected override int PausaAntesVolverMs => 0;

  void Awake()
  {
    nombre = "Picado Gélido";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 1;
    esMelee = false;
    hAlcance = 4;
    hCooldownMax = 4;
    esHostil = true;
    prioridad = 20; // por debajo del Aliento (30) y por encima de la Garra (0)
    costoAP = 3;
    afectaObstaculos = false;
    omitirAnimacionDeUso = true;

    hActualCooldown = 1; // no abre el combate con un picado

    bonusAtaque = 2;
    XdDanio = 3;
    daniodX = 10;
    tipoDanio = 1;
  }

  void Start()
  {
    prioridad = 20;
  }

  public override List<object> ListaHayObjetivosAlAlcance()
  {
    objPosibles.Clear();

    if (BattleManager.Instance == null || scEstaUnidad == null || !scEstaUnidad.estado_Volando || scEstaUnidad.CasillaPosicion == null)
    {
      return objPosibles;
    }

    IAUnidad ia = GetComponent<IAUnidad>();
    foreach (Unidad u in BattleManager.Instance.lUnidadesTotal)
    {
      if (u == null || u.HP_actual <= 0f || u.CasillaPosicion == null || u.CasillaPosicion.lado == scEstaUnidad.CasillaPosicion.lado)
      {
        continue;
      }

      if (u.ObtenerEstaEscondido() > 0 && (ia == null || !ia.bPuedeVerEscondidos))
      {
        continue;
      }

      objPosibles.Add(u);
    }

    return objPosibles;
  }

  public override object EstablecerObjetivoPrioritario()
  {
    List<Unidad> unidades = objPosibles.OfType<Unidad>().Where(u => u != null && u.HP_actual > 0f).ToList();
    if (unidades.Count == 0)
    {
      return null;
    }

    // Prefiere la retaguardia (donde sus garras normales no llegan) y, dentro de ella, al mas herido.
    List<Unidad> retaguardia = unidades.Where(u => u.CasillaPosicion.posX <= 2).ToList();
    return (retaguardia.Count > 0 ? retaguardia : unidades).OrderBy(u => u.HP_actual).First();
  }

  public override async Task ActivarHabilidad()
  {
    ListaHayObjetivosAlAlcance();
    Unidad objetivo = EstablecerObjetivoPrioritario() as Unidad;
    if (objetivo == null)
    {
      hActualCooldown = 1;
      return;
    }

    scEstaUnidad.CambiarAPActual(-costoAP);
    hActualCooldown = hCooldownMax;

    await PrepararInicioAnimacionConImpactoAsync(null, objetivo, () => AnimarPicadoAsync(objetivo));
  }

  private async Task AnimarPicadoAsync(Unidad objetivo)
  {
    var imagen = scEstaUnidad.uImage;
    UnidadPoseController pose = scEstaUnidad.GetComponent<UnidadPoseController>();
    UnidadAnimacionIlustrada animacion = imagen != null ? imagen.GetComponent<UnidadAnimacionIlustrada>() : null;
    Vector3 origen = imagen != null ? imagen.transform.position : VfxKit.PuntoSalida(scEstaUnidad);
    float f = DracoHieloVfx.FactorTiempo();
    SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Picado",.53f*f);
    float cas = VfxKit.Cas;
    Vector3 frente = Vector3.right * VfxKit.Frente(scEstaUnidad);
    Vector3 impulso = (0.34f * Vector3.up - 0.15f * frente) * cas;

    try
    {
      pose?.OnStartMove();
      if (!await DracoHieloVfx.MoverPoseAsync(animacion, Vector3.zero, impulso, 0.25f * f, PuedeResolverAccionIA)
          || objetivo == null || objetivo.HP_actual <= 0f)
      {
        return;
      }

      Vector3 impacto = VfxKit.PuntoEntrada(objetivo) - origen - frente * (0.32f * cas);
      impacto.z = 0f;
      pose?.EnterAttackPoseHold();
      Transform estela = DracoHieloVfx.EstelaPicado(origen + impulso, 0.28f * f);
      if (!await DracoHieloVfx.MoverPoseAsync(animacion, impulso, impacto, 0.28f * f, PuedeResolverAccionIA,
          arco: 0.12f * cas, efecto: estela))
      {
        return;
      }

      if (objetivo != null && objetivo.HP_actual > 0f)
      {
        AplicarEfectosHabilidad(objetivo);
      }

      await BattleManager.DelayCombateAsync(Mathf.RoundToInt(120f * f));
      if (!PuedeResolverAccionIA()) { return; }

      pose?.ExitAttackPoseHold(false);
      pose?.OnStartMove();
      await DracoHieloVfx.MoverPoseAsync(animacion, impacto, Vector3.zero, 0.4f * f, PuedeResolverAccionIA,
        arco: 0.45f * cas);
    }
    finally
    {
      if (animacion != null) { animacion.DesplazarPose(Vector3.zero); }
      if (pose != null && scEstaUnidad != null) { pose.ExitAttackPoseHold(scEstaUnidad.HP_actual > 0f); }
    }

    if (PuedeResolverAccionIA() && scEstaUnidad.estado_Volando)
    {
      scEstaUnidad.BajarVuelo();
    }
  }

  public override void EjecutarEfectosHabilidad(object obj)
  {
    Unidad objetivo = obj as Unidad;
    if (objetivo == null)
    {
      return;
    }

    float defensaObjetivo = objetivo.ObtenerdefensaActual();
    int resultado = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarAgilidad, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo);
    Vector3 posicion = VfxKit.PuntoEntrada(objetivo);
    EnemigoVfx.Golpe(EnemigoVfx.Estilo.GarraHielo, scEstaUnidad, objetivo, resultado);

    if (resultado == -1)
    {
      objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
      scEstaUnidad.EstablecerAPActualA(0);
      return;
    }

    if (resultado == 0)
    {
      objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
      return;
    }

    float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX);
    danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
    bool critico = resultado == 3;
    if (resultado == 1)
    {
      danio -= danio / 2; //Roce
    }

    objetivo.RecibirDanio(danio + (critico ? 4 : 2), tipoDanio, critico, scEstaUnidad);
    DracoHieloVfx.ImpactoHielo(posicion, critico ? 1.5f : resultado == 1 ? 0.65f : 1f, critico);
    GulekGulVfx.SacudirCamara(critico ? 0.22f : 0.12f, 0.2f);

    // Las garras heladas congelan solo en critico.
    if (critico && objetivo.HP_actual > 0f)
    {
      Estados.Aplicar_Congelado(objetivo, 1, scEstaUnidad);
    }

    objetivo.AplicarDebuffPorAtaquesreiterados(1);
  }
}
