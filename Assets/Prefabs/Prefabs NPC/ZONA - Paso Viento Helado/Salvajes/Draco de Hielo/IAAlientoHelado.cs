using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class IAAlientoHelado : IAHabilidad
{
  [SerializeField] public int pPrioridad = 30;
  [SerializeField] private GameObject prefabAliento; // en desuso: el aliento ahora es un VFX procedural (DracoHieloVfx)
  [SerializeField] private Vector3 prefabOffset = new Vector3(0.0f, 0.0f, 0f);
  [SerializeField] private int dificultadReflejos = 13;

  private const int TipoDanioHielo = 5;
  private const int DadosDanio = 3;
  private const int CarasDado = 8;
  private const int TipoSalvacionReflejos = 2;
  private const int IntervaloEntreColumnasMs = 170;
  protected override int PausaAntesVolverMs => 0;

  private void Awake()
  {
    nombre = "Aliento Helado";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 0;
    esMelee = false;
    hAlcance = 0;
    hCooldownMax = 3;
    hActualCooldown = 0;
    esHostil = true;
    prioridad = pPrioridad;
    costoAP = 3;
    afectaObstaculos = false;
    omitirAnimacionDeUso = true;
  }

  private void Start()
  {
    prioridad = pPrioridad;
  }

  public override async Task ActivarHabilidad()
  {
    List<Casilla> casillas = ObtenerCasillasPiramide().Where(c => c != null).ToList();
    List<Unidad> objetivos = ObtenerUnidadesEnPiramide().Where(PuedeVerObjetivo).ToList();
    if (objetivos.Count == 0)
    {
      hActualCooldown = 1; // nadie en la zona: no gasta AP ni el cooldown completo
      return;
    }

    scEstaUnidad.CambiarAPActual(-costoAP);
    hActualCooldown = hCooldownMax;

    await PrepararInicioAnimacionConImpactoAsync(objetivos.Cast<object>().ToList(), null,
      () => AnimarAlientoAsync(casillas, objetivos));
  }

  private async Task AnimarAlientoAsync(List<Casilla> casillas, List<Unidad> objetivos)
  {
    float f = DracoHieloVfx.FactorTiempo();
    SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Aliento",.45f*f);
    UnidadPoseController pose = scEstaUnidad.GetComponent<UnidadPoseController>();
    var imagen = scEstaUnidad.uImage;
    UnidadAnimacionIlustrada animacion = imagen != null ? imagen.GetComponent<UnidadAnimacionIlustrada>() : null;
    scEstaUnidad.SetBloquearAnimacionVuelo(true);
    pose?.EnterSkillPoseHold();
    Transform carga = null;
    try
    {
      Vector3 boca = ObtenerPuntoBoca();
      Vector3 retroceso = new Vector3(-VfxKit.Frente(scEstaUnidad) * 0.13f, 0.11f, 0f) * VfxKit.Cas;
      carga = DracoHieloVfx.CargaAliento(boca, 0.45f * f);
      if (!await DracoHieloVfx.MoverPoseAsync(animacion, Vector3.zero, retroceso, 0.30f * f,
          PuedeResolverAccionIA, efecto: carga)
          || !await DracoHieloVfx.MoverPoseAsync(animacion, retroceso, Vector3.zero, 0.15f * f,
          PuedeResolverAccionIA, efecto: carga))
      {
        return;
      }

      Vector3 centro = CentroDeCasillas(casillas, objetivos);
      VfxKit.AnilloVertical(boca,new Color(.45f,.82f,1f),.28f,.08f,.23f*f,.45f);
      DracoHieloVfx.AlientoCono(boca, centro, 0.76f * f);
      GulekGulVfx.SacudirCamara(0.22f, 0.34f);

      // El frente de escarcha y el daño llegan juntos a cada columna.
      int intervalo = Mathf.RoundToInt(IntervaloEntreColumnasMs * f);
      for (int columna = 3; columna >= 1; columna--)
      {
        await BattleManager.DelayCombateAsync(intervalo);
        if (!PuedeResolverAccionIA()) { return; }

        foreach (Casilla cas in casillas.Where(c => c != null && c.posX == columna))
        {
          DracoHieloVfx.EscarchaEnCasilla(cas.transform.position, 0.95f, duracion: 3.3f);
        }
        foreach (Unidad objetivo in objetivos.Where(u => u != null && u.CasillaPosicion != null && u.CasillaPosicion.posX == columna))
        {
          AplicarEfectosHabilidad(objetivo);
        }
      }

      await BattleManager.DelayCombateAsync(Mathf.RoundToInt(250f * f));
    }
    finally
    {
      if (carga != null && !PuedeResolverAccionIA()) { Destroy(carga.gameObject); }
      if (animacion != null) { animacion.DesplazarPose(Vector3.zero); }
      if (scEstaUnidad != null)
      {
        if (pose != null) { pose.ExitPoseHold(scEstaUnidad.HP_actual > 0f); }
        scEstaUnidad.SetBloquearAnimacionVuelo(false);
      }
    }
  }

  public override void EjecutarEfectosHabilidad(object objetivo)
  {
    if (objetivo is Unidad unidadObjetivo && unidadObjetivo.HP_actual > 0f)
    {
      float danio = TiradaDeDados.TirarDanio(scEstaUnidad, DadosDanio, CarasDado);
      danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

      bool fallaSalvacion = unidadObjetivo.TiradaSalvacion(TipoSalvacionReflejos, dificultadReflejos);
      if (!fallaSalvacion)
      {
        danio *= 0.5f;
      }

      Vector3 posicion = VfxKit.PuntoEntrada(unidadObjetivo);
      unidadObjetivo.RecibirDanio(danio, TipoDanioHielo, false, scEstaUnidad);
      DracoHieloVfx.ImpactoHielo(posicion, fallaSalvacion ? 1.1f : 0.7f, fallaSalvacion);

      // Quien no resiste el aliento queda congelado (1 acumulacion: -1 AP al empezar su turno, -2 defensa).
      if (fallaSalvacion && unidadObjetivo.HP_actual > 0f)
      {
        Estados.Aplicar_Congelado(unidadObjetivo, 1, scEstaUnidad);
      }
    }
  }

  public override object EstablecerObjetivoPrioritario()
  {
    return objPosibles.OfType<Unidad>()
      .OrderByDescending(u => u.CasillaPosicion.posX)
      .ThenBy(u => Mathf.Abs(u.CasillaPosicion.posY - scEstaUnidad.CasillaPosicion.posY))
      .FirstOrDefault();
  }

  public override List<object> ListaHayObjetivosAlAlcance()
  {
    objPosibles.Clear();

    if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
    {
      return objPosibles;
    }

    IAUnidad ia = Usuario.GetComponent<IAUnidad>();

    if (scEstaUnidad.CasillaPosicion.posX != 3)
    {
      if (ia != null)
      {
        ia.tendenciaMovX = 3 - scEstaUnidad.CasillaPosicion.posX;
        ia.tendenciaMovY = 0;
      }
      return objPosibles;
    }

    foreach (Unidad unidad in ObtenerUnidadesEnPiramide())
    {
      if (PuedeVerObjetivo(unidad))
      {
        objPosibles.Add(unidad);
      }
    }

    // Nadie en la zona del aliento (filas +-1): se alinea con la fila que mas enemigos cubre.
    if (objPosibles.Count == 0 && ia != null)
    {
      int direccion = DireccionHaciaMejorFila();
      if (direccion != 0)
      {
        ia.tendenciaMovX = 0;
        ia.tendenciaMovY = direccion;
      }
    }

    return objPosibles;
  }

  private bool PuedeVerObjetivo(Unidad unidad)
  {
    if (unidad == null || unidad.HP_actual <= 0f)
    {
      return false;
    }

    IAUnidad ia = Usuario != null ? Usuario.GetComponent<IAUnidad>() : null;
    return unidad.ObtenerEstaEscondido() <= 0 || (ia != null && ia.bPuedeVerEscondidos);
  }

  // Fila (1-5) centrada en la que el aliento alcanzaria mas enemigos; devuelve -1, 0 o +1 respecto de la fila actual.
  private int DireccionHaciaMejorFila()
  {
    if (BattleManager.Instance == null || scEstaUnidad.CasillaPosicion == null)
    {
      return 0;
    }

    int filaActual = scEstaUnidad.CasillaPosicion.posY;
    int ladoPropio = scEstaUnidad.CasillaPosicion.lado;

    List<Unidad> enemigos = BattleManager.Instance.lUnidadesTotal
      .Where(u => u != null && u.HP_actual > 0f && u.CasillaPosicion != null && u.CasillaPosicion.lado != ladoPropio && PuedeVerObjetivo(u))
      .ToList();
    if (enemigos.Count == 0)
    {
      return 0;
    }

    int mejorFila = filaActual;
    int mejorCantidad = -1;
    for (int centro = 1; centro <= 5; centro++)
    {
      int cantidad = enemigos.Count(u => Mathf.Abs(u.CasillaPosicion.posY - centro) <= 1);
      bool mejor = cantidad > mejorCantidad
        || (cantidad == mejorCantidad && Mathf.Abs(centro - filaActual) < Mathf.Abs(mejorFila - filaActual));
      if (mejor)
      {
        mejorCantidad = cantidad;
        mejorFila = centro;
      }
    }

    return (int)Mathf.Sign(mejorFila - filaActual) * (mejorFila == filaActual ? 0 : 1);
  }

  private Vector3 ObtenerPuntoBoca()
  {
    if (scEstaUnidad.uImage == null) { return VfxKit.PuntoSalida(scEstaUnidad); }

    // El giro de bando de la ilustración también orienta el punto de emisión.
    RectTransform ilustracion = scEstaUnidad.uImage.rectTransform;
    Rect rect = ilustracion.rect;
      if(SecuenciaNPC.De(scEstaUnidad)!=null){
        float escala=SecuenciaNPC.De(scEstaUnidad).Escala(rect);
        return ilustracion.TransformPoint(new Vector3(rect.center.x-91f*escala*SecuenciaNPC.CorreccionX(ilustracion),SecuenciaNPC.De(scEstaUnidad).Apoyo(rect)+170f*escala,0));
      }
    Vector3 bocaLocal = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, 0.21f),
      Mathf.Lerp(rect.yMin, rect.yMax, 0.52f), 0f);
    Vector3 offset = prefabOffset;
    offset.x *= VfxKit.Frente(scEstaUnidad);
    return ilustracion.TransformPoint(bocaLocal) + offset;
  }

  private static Vector3 CentroDeCasillas(List<Casilla> casillas, List<Unidad> respaldo)
  {
    Vector3 suma = Vector3.zero;
    int n = 0;
    foreach (Casilla c in casillas) { suma += c.transform.position; n++; }
    if (n == 0)
    {
      foreach (Unidad u in respaldo) { suma += u.transform.position; n++; }
    }

    return n > 0 ? suma / n : Vector3.zero;
  }

  private List<Unidad> ObtenerUnidadesEnPiramide()
  {
    List<Unidad> unidades = new List<Unidad>();
    foreach (Casilla cas in ObtenerCasillasPiramide())
    {
      if (cas == null || cas.Presente == null)
      {
        continue;
      }

      Unidad unidad = cas.Presente.GetComponent<Unidad>();
      if (unidad != null && !unidades.Contains(unidad))
      {
        unidades.Add(unidad);
      }
    }

    return unidades;
  }

  private IEnumerable<Casilla> ObtenerCasillasPiramide()
  {
    Casilla casillaOrigen = scEstaUnidad != null ? scEstaUnidad.CasillaPosicion : null;
    if (casillaOrigen == null || casillaOrigen.ladoOpuesto == null)
    {
      yield break;
    }

    LadoManager ladoObjetivo = casillaOrigen.ladoOpuesto.GetComponent<LadoManager>();
    if (ladoObjetivo == null)
    {
      yield break;
    }

    int filaCentro = Mathf.Clamp(casillaOrigen.posY, 1, 5);
    int filaMin = Mathf.Max(1, filaCentro - 1);
    int filaMax = Mathf.Min(5, filaCentro + 1);

    for (int x = 3; x >= 1; x--)
    {
      for (int y = filaMin; y <= filaMax; y++)
      {
        yield return ladoObjetivo.ObtenerCasillaPorIndex(x, y);
      }
    }
  }
}
