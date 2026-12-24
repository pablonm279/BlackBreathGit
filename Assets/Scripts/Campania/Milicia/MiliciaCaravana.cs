using System;
using System.Collections.Generic;
using UnityEngine;
using static BitacoraTextos;

// Un miliciano persistente de la caravana. Estructura minima: sin experiencia, niveles, inventario ni heridas.
// La vida no se guarda: los supervivientes vuelven siempre con la vida completa.
[Serializable]
public sealed class Miliciano
{
  [SerializeField] private string id;
  [SerializeField] private TipoMiliciano tipo;

  public string Id => id;
  public TipoMiliciano Tipo => tipo;

  public Miliciano(string id, TipoMiliciano tipo)
  {
    this.id = id;
    this.tipo = tipo;
  }
}

[Serializable]
public sealed class MilicianoSaveData
{
  public string id;
  public int tipo;
}

// "inicializada" distingue una partida anterior al sistema (false: migracion unica con los milicianos iniciales)
// de una partida nueva que se quedo sin milicianos (true con lista vacia).
[Serializable]
public sealed class MiliciaSaveData
{
  public bool inicializada;
  public int siguienteNumero;
  public List<MilicianoSaveData> milicianos = new List<MilicianoSaveData>();
}

public enum MotivoRechazoReclutamiento
{
  Ninguno,
  SinCampania,
  NoDisponibleAhora,       // durante un combate o con la preparacion de batalla abierta
  TipoInvalido,
  CapacidadCompleta,
  CivilesInsuficientes,
  OroInsuficiente,
  EsperanzaInsuficiente,
  ProvocariaDerrotaCiviles,
  ProvocariaDerrotaEsperanza
}

public readonly struct CostoReclutamientoMilicia
{
  public readonly int civiles;
  public readonly int oro;
  public readonly int esperanza;

  public CostoReclutamientoMilicia(int civiles, int oro, int esperanza)
  {
    this.civiles = civiles;
    this.oro = oro;
    this.esperanza = esperanza;
  }
}

// Estadisticas finales de un miliciano (prefab base + bonificaciones colectivas vigentes).
public readonly struct EstadisticasMiliciano
{
  public readonly TipoMiliciano tipo;
  public readonly float vidaMaxima;
  public readonly float ataque;
  public readonly float danioPorcentaje;
  public readonly BonificacionMilicia bonificacion;

  public EstadisticasMiliciano(TipoMiliciano tipo, float vidaMaxima, float ataque, float danioPorcentaje, BonificacionMilicia bonificacion)
  {
    this.tipo = tipo;
    this.vidaMaxima = vidaMaxima;
    this.ataque = ataque;
    this.danioPorcentaje = danioPorcentaje;
    this.bonificacion = bonificacion;
  }
}

// Sistema de Milicia de la caravana: plantel persistente, reclutamiento, capacidad, bonificaciones,
// formacion de combate, refuerzos, bajas y guardado. Vive en CampaignManager.milicia.
// Guia de uso para la interfaz: SISTEMA_MILICIA.md.
[Serializable]
public sealed class MiliciaCaravana
{
  public const int PosicionesFormacion = 4;
  const string PrefijoId = "mil-";

  // Se dispara ante cualquier cambio de plantel, formacion, capacidad o bonificaciones consultables.
  public static event Action<MiliciaCaravana> AlCambiar;
  // (miliciano reclutado)
  public static event Action<Miliciano> AlReclutar;
  // (miliciano caido en combate; ya fue quitado del plantel)
  public static event Action<Miliciano> AlMorir;

  [SerializeField] private List<Miliciano> milicianos = new List<Miliciano>();
  [SerializeField] private int siguienteNumero = 1;
  [SerializeField] private bool inicializada;

  // Formacion del proximo combate: id de miliciano por posicion (null = sin miliciano). No se guarda.
  [NonSerialized] private string[] formacion = new string[PosicionesFormacion];

  // Sesion del combate en curso: milicianos propios desplegados (al inicio o como refuerzo) y bajas ya registradas.
  [NonSerialized] private readonly Dictionary<string, Unidad> desplegadosCombate = new Dictionary<string, Unidad>();
  [NonSerialized] private readonly HashSet<string> bajasCombate = new HashSet<string>(StringComparer.Ordinal);
  [NonSerialized] private int cantidadInicioCombate = -1;

  static CampaignManager CM => CampaignManager.Instance;

  string[] Formacion => formacion ??= new string[PosicionesFormacion];

  #region Consultas del plantel

  public bool Inicializada => inicializada;

  public IReadOnlyList<Miliciano> ObtenerTodos() => milicianos;

  // Disponibles fuera de combate: todos los vivos (los muertos se quitan del plantel al instante).
  public List<Miliciano> ObtenerDisponibles() => new List<Miliciano>(milicianos);

  public int Cantidad => milicianos.Count;

  public int ObtenerCantidadPorTipo(TipoMiliciano tipo)
  {
    int total = 0;
    foreach (Miliciano m in milicianos)
    {
      if (m != null && m.Tipo == tipo) total++;
    }
    return total;
  }

  public Miliciano ObtenerPorId(string id)
  {
    if (string.IsNullOrEmpty(id)) return null;
    foreach (Miliciano m in milicianos)
    {
      if (m != null && m.Id == id) return m;
    }
    return null;
  }

  public bool Existe(string id) => ObtenerPorId(id) != null;

  public int ObtenerCapacidadMaxima()
  {
    return MiliciaBalance.ObtenerCapacidadPorNivelTiendas(CM != null ? CM.mejoraCaravanaTiendas : 1);
  }

  public int ObtenerPlazasLibres() => Mathf.Max(0, ObtenerCapacidadMaxima() - Cantidad);

  // Comida: cada miliciano consume lo mismo que un civil.
  public int ObtenerConsumoComida() => Cantidad * MiliciaBalance.ConsumoComidaPorMiliciano;

  #endregion

  #region Bonificaciones y estadisticas

  public static bool TieneDesertores()
  {
    CampaignManager cm = CM;
    return cm != null && cm.scMenuSequito != null && cm.scMenuSequito.TieneSequito(MiliciaBalance.IdSequitoDesertores);
  }

  public BonificacionMilicia ObtenerBonificacionDefensas() => MiliciaBalance.ObtenerBonificacionDefensas(CM != null ? CM.mejoraCaravanaDefensas : 1);

  public static BonificacionMilicia ObtenerBonificacionPorNivelDefensas(int nivel) => MiliciaBalance.ObtenerBonificacionDefensas(nivel);

  public BonificacionMilicia ObtenerBonificacionDesertores() => TieneDesertores() ? MiliciaBalance.BonificacionDesertores : BonificacionMilicia.Ninguna;

  // Relatos de Batalla (Caballero) activa en al menos un personaje.
  public BonificacionMilicia ObtenerBonificacionRelatosDeBatalla()
  {
    CampaignManager cm = CM;
    return cm != null && cm.CuantosPersonajesHacenTalActividad(MiliciaBalance.IdActividadRelatosDeBatalla) > 0
      ? MiliciaBalance.BonificacionRelatosDeBatalla
      : BonificacionMilicia.Ninguna;
  }

  // Total vigente (Defensas + Desertores + Relatos de Batalla). Se calcula siempre: nunca se guarda ni se acumula.
  public BonificacionMilicia ObtenerBonificacionActual() => ObtenerBonificacionDefensas() + ObtenerBonificacionDesertores() + ObtenerBonificacionRelatosDeBatalla();

  public static GameObject ObtenerPrefab(TipoMiliciano tipo, ContenedorPrefabs prefabs)
  {
    if (prefabs == null) return null;
    return tipo == TipoMiliciano.Ballestero ? prefabs.Miliciano2 : prefabs.Miliciano1;
  }

  static ContenedorPrefabs PrefabsBatalla()
  {
    CampaignManager cm = CM;
    return cm != null && cm.scAdministradorEscenas != null ? cm.scAdministradorEscenas.ContenedorPrefabsBatalla : null;
  }

  // Estadisticas finales leidas del prefab original (sin modificarlo) mas la bonificacion vigente.
  public EstadisticasMiliciano ObtenerEstadisticasFinales(TipoMiliciano tipo)
  {
    BonificacionMilicia bono = ObtenerBonificacionActual();
    GameObject prefab = ObtenerPrefab(tipo, PrefabsBatalla());
    Unidad baseUnidad = prefab != null ? prefab.GetComponent<Unidad>() : null;
    float vida = baseUnidad != null ? baseUnidad.mod_maxHP : 0f;
    float ataque = baseUnidad != null ? baseUnidad.mod_Ataque : 0f;
    float danio = baseUnidad != null ? baseUnidad.mod_DanioPorcentaje : 0f;
    return new EstadisticasMiliciano(tipo, vida + bono.vidaMaxima, ataque + bono.ataque, danio + bono.danioPorcentaje, bono);
  }

  #endregion

  #region Reclutamiento

  public CostoReclutamientoMilicia ObtenerCostoReclutamiento()
  {
    int oro = TieneDesertores() ? MiliciaBalance.CostoOroConDesertores : MiliciaBalance.CostoOro;
    return new CostoReclutamientoMilicia(MiliciaBalance.CostoCiviles, oro, MiliciaBalance.CostoEsperanza);
  }

  public MotivoRechazoReclutamiento ObtenerMotivoRechazoReclutamiento(TipoMiliciano tipo)
  {
    CampaignManager cm = CM;
    if (cm == null) return MotivoRechazoReclutamiento.SinCampania;
    if (!PuedeReclutarEnContextoActual(cm)) return MotivoRechazoReclutamiento.NoDisponibleAhora;
    if (!MiliciaBalance.EsTipoValido(tipo)) return MotivoRechazoReclutamiento.TipoInvalido;
    if (ObtenerPlazasLibres() <= 0) return MotivoRechazoReclutamiento.CapacidadCompleta;

    CostoReclutamientoMilicia costo = ObtenerCostoReclutamiento();
    int civiles = Mathf.RoundToInt(cm.GetCivilesActual());
    int esperanza = cm.GetEsperanzaActual();
    if (civiles < costo.civiles) return MotivoRechazoReclutamiento.CivilesInsuficientes;
    if (cm.GetOroActuales() < costo.oro) return MotivoRechazoReclutamiento.OroInsuficiente;
    if (esperanza < costo.esperanza) return MotivoRechazoReclutamiento.EsperanzaInsuficiente;
    if (civiles - costo.civiles < MiliciaBalance.CivilesMinimosTrasReclutar) return MotivoRechazoReclutamiento.ProvocariaDerrotaCiviles;
    if (esperanza - costo.esperanza < MiliciaBalance.EsperanzaMinimaTrasReclutar) return MotivoRechazoReclutamiento.ProvocariaDerrotaEsperanza;
    return MotivoRechazoReclutamiento.Ninguno;
  }

  public bool PuedeReclutar(TipoMiliciano tipo) => ObtenerMotivoRechazoReclutamiento(tipo) == MotivoRechazoReclutamiento.Ninguno;

  // Unico punto que decide en que contexto se permite reclutar (ajustar aca si la interfaz lo restringe).
  static bool PuedeReclutarEnContextoActual(CampaignManager cm)
  {
    if (cm.scAdministradorEscenas != null && cm.scAdministradorEscenas.escenaActual == 1) return false; // en combate
    if (cm.goMenuBatallas != null && cm.goMenuBatallas.activeInHierarchy) return false;              // preparando o cerrando batalla
    return true;
  }

  public static string ObtenerTextoMotivo(MotivoRechazoReclutamiento motivo)
  {
    switch (motivo)
    {
      case MotivoRechazoReclutamiento.Ninguno: return string.Empty;
      case MotivoRechazoReclutamiento.NoDisponibleAhora:
        return T("No se puede reclutar durante una batalla.", "You can't recruit during a battle.", "Não é possível recrutar durante uma batalha.", "战斗期间无法招募。");
      case MotivoRechazoReclutamiento.TipoInvalido:
        return T("Tipo de miliciano no válido.", "Invalid militia type.", "Tipo de miliciano inválido.", "无效的民兵类型。");
      case MotivoRechazoReclutamiento.CapacidadCompleta:
        return T("La milicia está completa. Mejora las Tiendas para tener más plazas.", "The militia is full. Upgrade the Tents for more room.", "A milícia está completa. Melhore as Tendas para ter mais vagas.", "民兵已满。升级帐篷以获得更多名额。");
      case MotivoRechazoReclutamiento.CivilesInsuficientes:
        return T("No hay civiles para reclutar.", "There are no civilians to recruit.", "Não há civis para recrutar.", "没有可招募的平民。");
      case MotivoRechazoReclutamiento.OroInsuficiente:
        return T("No hay Oro suficiente.", "Not enough Gold.", "Ouro insuficiente.", "金币不足。");
      case MotivoRechazoReclutamiento.EsperanzaInsuficiente:
        return T("No hay Esperanza suficiente.", "Not enough Hope.", "Esperança insuficiente.", "希望不足。");
      case MotivoRechazoReclutamiento.ProvocariaDerrotaCiviles:
        return T("La caravana se quedaría sin civiles.", "The caravan would be left without civilians.", "A caravana ficaria sem civis.", "车队将失去所有平民。");
      case MotivoRechazoReclutamiento.ProvocariaDerrotaEsperanza:
        return T("La caravana perdería toda su Esperanza.", "The caravan would lose all its Hope.", "A caravana perderia toda a Esperança.", "车队将失去全部希望。");
      default:
        return T("No se puede reclutar ahora.", "You can't recruit right now.", "Não é possível recrutar agora.", "现在无法招募。");
    }
  }

  // Operacion atomica: valida todo antes de descontar. Devuelve el miliciano creado o null (motivo en "motivo").
  public Miliciano Reclutar(TipoMiliciano tipo, out MotivoRechazoReclutamiento motivo)
  {
    motivo = ObtenerMotivoRechazoReclutamiento(tipo);
    if (motivo != MotivoRechazoReclutamiento.Ninguno)
    {
      return null;
    }

    CampaignManager cm = CM;
    CostoReclutamientoMilicia costo = ObtenerCostoReclutamiento();
    // El civil pasa a la milicia: no es una perdida de civiles ni cambia el consumo total de comida.
    cm.TransformarCivilesEnMilicia(costo.civiles);
    cm.CambiarOroActual(-costo.oro);
    cm.CambiarEsperanzaActualFija(-costo.esperanza);

    return IncorporarMiliciano(tipo, cm);
  }

  internal bool PuedeIncorporarLanceroPorInstruccion()
  {
    CampaignManager cm = CM;
    return cm != null && PuedeReclutarEnContextoActual(cm)
      && ObtenerPlazasLibres() > 0
      && Mathf.RoundToInt(cm.GetCivilesActual()) > MiliciaBalance.CivilesMinimosTrasReclutar;
  }

  internal Miliciano IncorporarLanceroPorInstruccion()
  {
    if (!PuedeIncorporarLanceroPorInstruccion()) return null;
    CampaignManager cm = CM;
    cm.TransformarCivilesEnMilicia(1);
    return IncorporarMiliciano(TipoMiliciano.Lancero, cm);
  }

  Miliciano IncorporarMiliciano(TipoMiliciano tipo, CampaignManager cm)
  {
    Miliciano nuevo = CrearMiliciano(tipo);
    milicianos.Add(nuevo);
    cm.EscribirLog(T("-Un civil se une a la Milicia como ", "-A civilian joins the Militia as a ", "-Um civil se junta à Milícia como ", "-一名平民加入民兵，成为") + NombreTipo(tipo) + ".");
    AlReclutar?.Invoke(nuevo);
    NotificarCambio();
    return nuevo;
  }

  public Miliciano Reclutar(TipoMiliciano tipo) => Reclutar(tipo, out _);

  public static string NombreTipo(TipoMiliciano tipo)
  {
    return tipo == TipoMiliciano.Ballestero
      ? T("Ballestero", "Crossbowman", "Besteiro", "弩手")
      : T("Lancero", "Spearman", "Lanceiro", "长矛兵");
  }

  #endregion

  #region Campaña nueva, guardado y migracion

  public void InicializarNuevaCampania()
  {
    milicianos.Clear();
    siguienteNumero = 1;
    LimpiarFormacion();
    ReiniciarSesionCombate();
    OtorgarIniciales();
    inicializada = true;
    NotificarCambio();
  }

  void OtorgarIniciales()
  {
    foreach (TipoMiliciano tipo in MiliciaBalance.MilicianosIniciales)
    {
      milicianos.Add(CrearMiliciano(tipo));
    }
  }

  Miliciano CrearMiliciano(TipoMiliciano tipo)
  {
    string id;
    do
    {
      id = PrefijoId + siguienteNumero++;
    }
    while (Existe(id));
    return new Miliciano(id, tipo);
  }

  public MiliciaSaveData CrearSaveData()
  {
    var data = new MiliciaSaveData { inicializada = true, siguienteNumero = siguienteNumero };
    foreach (Miliciano m in milicianos)
    {
      if (m != null) data.milicianos.Add(new MilicianoSaveData { id = m.Id, tipo = (int)m.Tipo });
    }
    return data;
  }

  // Restaura el plantel exacto del save. Un save sin datos de milicia (anterior al sistema) recibe una unica vez
  // los milicianos iniciales gratis; desde ese momento el save queda marcado como inicializado.
  public void RestaurarDesdeSave(MiliciaSaveData data)
  {
    milicianos.Clear();
    LimpiarFormacion();
    ReiniciarSesionCombate();
    siguienteNumero = 1;

    if (data == null || !data.inicializada)
    {
      OtorgarIniciales();
      inicializada = true;
      Debug.Log("[Milicia] Partida sin datos de milicia: migracion unica con los milicianos iniciales.");
      NotificarCambio();
      return;
    }

    siguienteNumero = Mathf.Max(1, data.siguienteNumero);
    if (data.milicianos != null)
    {
      foreach (MilicianoSaveData m in data.milicianos)
      {
        if (m == null || string.IsNullOrWhiteSpace(m.id) || Existe(m.id)) continue; // sin duplicados
        TipoMiliciano tipo = (TipoMiliciano)m.tipo;
        if (!MiliciaBalance.EsTipoValido(tipo)) continue;
        milicianos.Add(new Miliciano(m.id, tipo));
        // Garantiza que un id nuevo nunca reutilice uno guardado.
        if (m.id.StartsWith(PrefijoId, StringComparison.Ordinal)
          && int.TryParse(m.id.Substring(PrefijoId.Length), out int numero)
          && numero >= siguienteNumero)
        {
          siguienteNumero = numero + 1;
        }
      }
    }

    inicializada = true;
    NotificarCambio();
  }

  #endregion

  #region Formacion de combate (posiciones 0-3)

  public string ObtenerIdEnPosicion(int posicion)
  {
    return posicion >= 0 && posicion < PosicionesFormacion ? Formacion[posicion] : null;
  }

  public Miliciano ObtenerEnPosicion(int posicion) => ObtenerPorId(ObtenerIdEnPosicion(posicion));

  public bool EstaSeleccionado(string id) => ObtenerPosicionDe(id) >= 0;

  public int ObtenerPosicionDe(string id)
  {
    if (string.IsNullOrEmpty(id)) return -1;
    for (int i = 0; i < PosicionesFormacion; i++)
    {
      if (Formacion[i] == id) return i;
    }
    return -1;
  }

  public int ContarSeleccionados(int maxPosiciones = PosicionesFormacion)
  {
    int total = 0;
    for (int i = 0; i < Mathf.Min(maxPosiciones, PosicionesFormacion); i++)
    {
      if (!string.IsNullOrEmpty(Formacion[i])) total++;
    }
    return total;
  }

  public List<Miliciano> ObtenerSeleccionados()
  {
    var lista = new List<Miliciano>();
    for (int i = 0; i < PosicionesFormacion; i++)
    {
      Miliciano m = ObtenerPorId(Formacion[i]);
      if (m != null) lista.Add(m);
    }
    return lista;
  }

  // Coloca al miliciano en la posicion (si ya estaba en otra, se mueve: nunca ocupa dos posiciones).
  // No toca personajes: desde la interfaz usar MenuBatallas.AsignarMilicianoEnPosicion, que libera la posicion de ambos tipos.
  public bool AsignarPosicion(int posicion, string id)
  {
    if (posicion < 0 || posicion >= PosicionesFormacion || !Existe(id)) return false;
    int anterior = ObtenerPosicionDe(id);
    if (anterior >= 0) Formacion[anterior] = null;
    Formacion[posicion] = id;
    NotificarCambio();
    return true;
  }

  public void VaciarPosicion(int posicion)
  {
    if (posicion < 0 || posicion >= PosicionesFormacion || Formacion[posicion] == null) return;
    Formacion[posicion] = null;
    NotificarCambio();
  }

  public bool Deseleccionar(string id)
  {
    int posicion = ObtenerPosicionDe(id);
    if (posicion < 0) return false;
    VaciarPosicion(posicion);
    return true;
  }

  public void EstablecerFormacion(string[] ids)
  {
    for (int i = 0; i < PosicionesFormacion; i++)
    {
      string id = ids != null && i < ids.Length ? ids[i] : null;
      Formacion[i] = Existe(id) && Array.IndexOf(Formacion, id, 0, i) < 0 ? id : null;
    }
    NotificarCambio();
  }

  public void LimpiarFormacion()
  {
    bool habia = false;
    for (int i = 0; i < PosicionesFormacion; i++)
    {
      habia |= Formacion[i] != null;
      Formacion[i] = null;
    }
    if (habia) NotificarCambio();
  }

  // Milicianos que no estan en la formacion: reservas para la lista de refuerzos (defensa de caravana,
  // batalla final y ritual Kale'Tav). En combates normales no acuden.
  public List<Miliciano> ObtenerReservasParaRefuerzos()
  {
    var lista = new List<Miliciano>();
    foreach (Miliciano m in milicianos)
    {
      if (m != null && !EstaSeleccionado(m.Id)) lista.Add(m);
    }
    return lista;
  }

  #endregion

  #region Combate: despliegue, bajas y regreso

  // Llamar una vez al comenzar a cargar la batalla.
  public void IniciarSesionCombate()
  {
    ReiniciarSesionCombate();
    cantidadInicioCombate = Cantidad;
  }

  void ReiniciarSesionCombate()
  {
    desplegadosCombate.Clear();
    bajasCombate.Clear();
    cantidadInicioCombate = -1;
  }

  // Instancia la unidad de combate de un miliciano propio con sus bonificaciones colectivas.
  // El prefab original no se modifica: la bonificacion se aplica una sola vez sobre la instancia.
  public GameObject InstanciarUnidad(Miliciano miliciano, ContenedorPrefabs prefabs)
  {
    if (miliciano == null || !Existe(miliciano.Id) || desplegadosCombate.ContainsKey(miliciano.Id)) return null;
    GameObject prefab = ObtenerPrefab(miliciano.Tipo, prefabs);
    if (prefab == null)
    {
      Debug.LogError("[Milicia] Falta el prefab de " + miliciano.Tipo + " en ContenedorPrefabs.");
      return null;
    }

    GameObject go = UnityEngine.Object.Instantiate(prefab);
    Unidad unidad = go.GetComponent<Unidad>();
    MilicianoEnCombate marca = go.AddComponent<MilicianoEnCombate>();
    marca.Configurar(miliciano.Id, miliciano.Tipo);
    marca.AplicarBonificacion(unidad, ObtenerBonificacionActual());
    desplegadosCombate[miliciano.Id] = unidad;
    return go;
  }

  // Idempotente: una misma muerte nunca se procesa dos veces.
  public void RegistrarBaja(string id)
  {
    if (string.IsNullOrEmpty(id) || !Existe(id)) return;
    bajasCombate.Add(id);
  }

  public IReadOnlyCollection<string> ObtenerBajasCombateActual() => bajasCombate;

  // Al terminar cualquier combate (victoria, derrota, retirada): los caidos se eliminan para siempre
  // (sin tiradas, rescates, heridas ni enfermeria; no vuelven a ser civiles) y los supervivientes vuelven
  // con la vida completa. Los que no se desplegaron no cambian. Devuelve los ids caidos.
  public List<string> ProcesarFinCombate()
  {
    // Respaldo: una unidad propia desplegada que termino sin vida cuenta como baja.
    foreach (KeyValuePair<string, Unidad> par in desplegadosCombate)
    {
      Unidad unidad = par.Value;
      if (unidad != null && unidad.HP_actual <= 0f)
      {
        RegistrarBaja(par.Key);
      }
    }

    var caidos = new List<string>();
    foreach (string id in new List<string>(bajasCombate))
    {
      Miliciano m = ObtenerPorId(id);
      if (m == null) continue;
      milicianos.Remove(m);
      Deseleccionar(id);
      caidos.Add(id);
      AlMorir?.Invoke(m);
    }

    caidos.Sort(StringComparer.Ordinal);
    ReiniciarSesionCombate();
    LimpiarFormacion();
    NotificarCambio();
    return caidos;
  }

  public int CantidadAlIniciarCombate => cantidadInicioCombate >= 0 ? cantidadInicioCombate : Cantidad;

  #endregion

  public static void NotificarCambioGlobal()
  {
    CM?.milicia?.NotificarCambio();
  }

  void NotificarCambio()
  {
    CM?.ActualizarUIMilicia();
    AlCambiar?.Invoke(this);
  }
}
