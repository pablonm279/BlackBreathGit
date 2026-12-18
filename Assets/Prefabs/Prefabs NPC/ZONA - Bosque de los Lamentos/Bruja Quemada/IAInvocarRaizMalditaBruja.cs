using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class IAInvocarRaizMalditaBruja : IAHabilidad
{
  private const string RutaSfxInvocarRaizMaldita = "Sonidos/Efectos/Hurt/ArbolLamentos_dolor1";
  private const int CooldownInvocacion = 5;
  private const int PrioridadInvocacion = 12;
  private static readonly int[] ColumnasPrioridad = { 3, 2, 1 };
  private static readonly int[] DesplazamientosFila = { 0, -1, 1 };
  [SerializeField] private AudioClip sfxInvocarRaizMaldita;
  [SerializeField] private float volumenSfxInvocarRaizMaldita = 0.85f;

  void Awake()
  {
    nombre = "Invocar Raíz Maldita";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 1;
    esMelee = false;
    hAlcance = 1;
    hCooldownMax = CooldownInvocacion;
    esHostil = false;
    prioridad = PrioridadInvocacion;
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
    return ObtenerCasillaInvocacion() != null
      ? new List<object> { scEstaUnidad }
      : new List<object>();
  }

  public override object EstablecerObjetivoPrioritario()
  {
    return scEstaUnidad;
  }

  public async override Task ActivarHabilidad()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = Usuario.GetComponent<Unidad>();
    }

    if (scEstaUnidad == null || ObtenerCasillaInvocacion() == null)
    {
      return;
    }

    hActualCooldown = hCooldownMax;
    scEstaUnidad.CambiarAPActual(-costoAP);
    PrepararInicioAnimacion(null, scEstaUnidad);
    SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Invocar",.5f);
    BrujaQuemadaVfx.Preparar(scEstaUnidad, EnemigoSoporteVfx.ColorNecro, .50f);

    await BattleManager.DelayCombateAsync(500);

    AplicarEfectosHabilidad(scEstaUnidad);

    scEstaUnidad.EstablecerAPActualA(0);

    await BattleManager.DelayCombateAsync(250);
  }

  public override void EjecutarEfectosHabilidad(object objetivo)
  {
    BattleManager battleManager = BattleManager.Instance;
    if (battleManager == null || battleManager.contenedorPrefabs == null || scEstaUnidad == null)
    {
      return;
    }

    Casilla casillaInvocacion = ObtenerCasillaInvocacion();
    if (casillaInvocacion == null)
    {
      return;
    }

    GameObject prefabRaizMaldita = battleManager.contenedorPrefabs.Raizmaldita;
    if (prefabRaizMaldita == null)
    {
      Debug.LogWarning("[IAInvocarRaizMalditaBruja] Falta la referencia a Raizmaldita en ContenedorPrefabs.");
      return;
    }

    GameObject raizMaldita = Instantiate(prefabRaizMaldita);
    if (!casillaInvocacion.PonerObjetoEnCasilla(raizMaldita))
    {
      Destroy(raizMaldita);
      return;
    }

    Unidad unidadInvocada = raizMaldita.GetComponent<Unidad>();
    if (unidadInvocada != null)
    {
      unidadInvocada.EstablecerAPActualA(0);
    }

    BrujaQuemadaVfx.Brotar(casillaInvocacion);
    RegistrarUnidadInvocada(unidadInvocada);
    battleManager.scUIBarraOrdenTurno?.ActualizarBarraOrdenTurno();
    battleManager.scUIInfoChar?.ActualizarInfoChar(scEstaUnidad);
    battleManager.CalcularCasillasAMovimiento();

    string nombreInvocacion = TRADU.i != null ? TRADU.i.Traducir("Raiz Maldita") : "Raiz Maldita";
    battleManager.EscribirLog($"{scEstaUnidad.uNombre} {ObtenerTextoInvocacion()} {nombreInvocacion}.");
  }

  private Casilla ObtenerCasillaInvocacion()
  {
    if (BattleManager.Instance == null || scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
    {
      return null;
    }

    LadoManager ladoPropio = scEstaUnidad.CasillaPosicion.ladoGO != null
      ? scEstaUnidad.CasillaPosicion.ladoGO.GetComponent<LadoManager>()
      : null;

    if (ladoPropio == null)
    {
      return null;
    }

    int filaBase = scEstaUnidad.CasillaPosicion.posY;
    for (int i = 0; i < DesplazamientosFila.Length; i++)
    {
      int filaObjetivo = filaBase + DesplazamientosFila[i];
      if (filaObjetivo < 1 || filaObjetivo > 5)
      {
        continue;
      }

      for (int j = 0; j < ColumnasPrioridad.Length; j++)
      {
        Casilla casilla = ladoPropio.ObtenerCasillaPorIndex(ColumnasPrioridad[j], filaObjetivo);
        if (EsCasillaValidaParaInvocacion(casilla))
        {
          return casilla;
        }
      }
    }

    return null;
  }

  private static bool EsCasillaValidaParaInvocacion(Casilla casilla)
  {
    return casilla != null && casilla.Presente == null && casilla.GetComponent<Trampa>() == null;
  }

  private void ReproducirSfxInvocacion()
  {
    if (sfxInvocarRaizMaldita == null)
    {
      sfxInvocarRaizMaldita = Resources.Load<AudioClip>(RutaSfxInvocarRaizMaldita);
    }

    if (sfxInvocarRaizMaldita == null)
    {
      return;
    }

    Vector3 posicion = scEstaUnidad != null && scEstaUnidad.puntoEntrante != null
      ? scEstaUnidad.puntoEntrante.position
      : transform.position;
    AjustesAudio.ReproducirClipEnPunto(sfxInvocarRaizMaldita, posicion, Mathf.Clamp01(volumenSfxInvocarRaizMaldita));
  }

  private void RegistrarUnidadInvocada(Unidad unidadInvocada)
  {
    if (BattleManager.Instance == null || unidadInvocada == null)
    {
      return;
    }

    LadoManager ladoPropio = unidadInvocada.CasillaPosicion != null && unidadInvocada.CasillaPosicion.ladoGO != null
      ? unidadInvocada.CasillaPosicion.ladoGO.GetComponent<LadoManager>()
      : null;

    ladoPropio?.ActualizarListaDeUnidadesEnLado();

    if (!BattleManager.Instance.lUnidadesTotal.Contains(unidadInvocada))
    {
      BattleManager.Instance.lUnidadesTotal.Add(unidadInvocada);
    }
  }

  private string ObtenerTextoInvocacion()
  {
    if (TRADU.i == null)
    {
      return "invoca una";
    }

    switch (TRADU.i.nIdioma)
    {
      case TRADU.IdiomaIngles:
        return "summons a";
      case TRADU.IdiomaPortugues:
        return "invoca uma";
      case TRADU.IdiomaChinoSimplificado:
        return "召唤出一株";
      default:
        return "invoca una";
    }
  }
}
