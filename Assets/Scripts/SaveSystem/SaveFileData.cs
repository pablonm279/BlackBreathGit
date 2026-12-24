using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Serialization;

[Serializable]
public class SaveFileData
{
  public const int MinimumCompatibleVersion = 26;
  public const int CurrentVersion = 26;

  public int version = CurrentVersion;
  public string savedAtUtc;
  public string displayName;
  public CampaignSaveData campaign = new CampaignSaveData();
  public MapSaveData map = new MapSaveData();
  public PartySaveData party = new PartySaveData();
  public SequitosSaveData sequitos = new SequitosSaveData();
  public MetaprogresionSaveData metaprogresion = new MetaprogresionSaveData();

  public void MarcarGuardadoAhora()
  {
    version = CurrentVersion;
    DateTime utcNow = DateTime.UtcNow;
    savedAtUtc = utcNow.ToString("o");
    displayName = ConstruirDisplayName(utcNow.ToLocalTime());
  }

  public void AsegurarDisplayName()
  {
    // Se recalcula siempre (no solo si está vacío) para que el nombre de la partida guardada
    // refleje el idioma actualmente elegido por el jugador, incluso si la partida se guardó en
    // otro idioma. La fecha original se conserva porque ObtenerFechaLocalGuardado() la lee de
    // savedAtUtc, no de la hora actual.
    displayName = ConstruirDisplayName(ObtenerFechaLocalGuardado());
  }

  private string ConstruirDisplayName(DateTime fechaLocal)
  {
    int fase = campaign != null ? Math.Max(1, campaign.zonaFase) : 1;
    int idioma = ObtenerIdiomaActual();
    string etapa = ObtenerEtiquetaEtapa(idioma);
    string region = ObtenerNombreRegion(campaign != null ? campaign.zonaId : 0, idioma);
    string fecha = fechaLocal.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    return etapa + " " + ConvertirARomano(fase) + " - " + region + " - " + fecha;
  }

  private DateTime ObtenerFechaLocalGuardado()
  {
    if (DateTime.TryParse(savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime fechaGuardada))
    {
      return fechaGuardada.Kind == DateTimeKind.Utc ? fechaGuardada.ToLocalTime() : fechaGuardada;
    }

    return DateTime.Now;
  }

  private static int ObtenerIdiomaActual()
  {
    return TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
  }

  private static string ObtenerEtiquetaEtapa(int idioma)
  {
    if (idioma == TRADU.IdiomaIngles) { return "Stage"; }
    if (idioma == TRADU.IdiomaChinoSimplificado) { return "阶段"; }
    return "Etapa";
  }

  private static string ObtenerNombreRegion(int zonaId, int idioma)
  {
    if (idioma == TRADU.IdiomaIngles)
    {
      return zonaId switch
      {
        IdsZonaCampania.BosqueAngustiante => "Burning Forest",
        IdsZonaCampania.PasoVientoHelado => "Frozenwind Passage",
        IdsZonaCampania.Nedukazal => "Nedukazal",
        _ => "Unknown Region"
      };
    }

    if (idioma == TRADU.IdiomaPortugues)
    {
      return zonaId switch
      {
        IdsZonaCampania.BosqueAngustiante => "Floresta Ardente",
        IdsZonaCampania.PasoVientoHelado => "Passagem do Vento Gelado",
        IdsZonaCampania.Nedukazal => "Nedukazal",
        _ => "Regiao desconhecida"
      };
    }

    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
      return zonaId switch
      {
        IdsZonaCampania.BosqueAngustiante => "燃烧之森",
        IdsZonaCampania.PasoVientoHelado => "冻风隘口",
        IdsZonaCampania.Nedukazal => "内杜卡赞",
        _ => "未知地区"
      };
    }

    return zonaId switch
    {
      IdsZonaCampania.BosqueAngustiante => "Bosque Ardiente",
      IdsZonaCampania.PasoVientoHelado => "Paso Vientohelado",
      IdsZonaCampania.Nedukazal => "Nedukazal",
      _ => "Region desconocida"
    };
  }

  private static string ConvertirARomano(int numero)
  {
    if (numero <= 0 || numero > 3999)
    {
      return numero.ToString(CultureInfo.InvariantCulture);
    }

    int[] valores = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
    string[] simbolos = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
    string resultado = string.Empty;

    for (int i = 0; i < valores.Length; i++)
    {
      while (numero >= valores[i])
      {
        resultado += simbolos[i];
        numero -= valores[i];
      }
    }

    return resultado;
  }
}

[Serializable]
public class CampaignSaveData
{
    public IdentidadCaravana identidadCaravana;
  public double finFuegoFurioso;
  public int zonaId;
  public int zonaFase;
  public int reliefSeed;
  public int pasoVientoHeladoFuerzaKaleTav;
  public int pasoVientoHeladoRachaSinRitual;
  public int pasoVientoHeladoRitualesAparecidos;
  public double horasTotales;
  public int posicionCaravana;
  public int tipoClima;
  public bool focosIncendioBosqueIniciados;
  public int focosIncendioBosqueSemillaMapa;
  public List<float> focosIncendioBosque = new List<float>(); // x, y, z, radio, semilla por foco
  public int presagiosRegionId;
  public List<int> presagiosActivos = new List<int>();
  public bool primeraBatallaPresagioEnemigosConsumida;
  public int zonaPrimeraFaccionCombate;
  public string primeraFaccionCombate;
  public int combatesRegistradosZona;

  public EstadoReliquia reliquia;
  public float alientoNegroHoras;
  public bool antorchasEncendidas = true;
  public float acumuladorHorasAntorchas; // horas hacia el proximo Material gastado; 0 en guardados anteriores
  public float acumuladorHorasOscuridad;
  public float progresoFatigaHoras;
  public float creditoPrevencionAlientoHoras;
  public float horasViajadas;
  public bool viajeEnCurso;
  public float viajeProgresoNormalizado;
  public float viajeHorasTranscurridas;
  public bool viajeActualIncluyoNoche;
  public int viajeClimaInicial;
  public float viajeMultiplicadorVelocidad = 1f;
  public bool emboscadaViajeCalculada;
  public string logEmboscadaViajePendiente;
  public float acumuladorEfectosSequitosHoras;
  public bool combateHoraCapturada;
  public bool combateNocturno;
  public bool descansoInterrumpidoPendiente;
  public bool descansoResultadosPendientes;
  public bool descansoTuvoEmboscada;
  public bool descansoRitualElegible;
  public string descansoRitualPersonajeId;
  public int descansoClimaInicial;
  public float descansoValorTarea;
  public int descansoChanceExploracion;
  public int descansoChanceEmboscada;
  public bool descansoEmboscadaPendiente;
  public float descansoHorasHastaEmboscada;
  public int descansoTiradaEmboscada;
  public float descansoHorasRestantes;
  public int descansoTareaCivil;
  public bool descansoEnClaro;
  public float descansoHoraCombate;
  public int fatiga;
  public int esperanza;
  public int civiles;
  public int bueyes;
  public int suministros;
  public int materiales;
  public int oro;

  public int mejoraCaravanaAntorchas;
  public int mejoraCaravanaAlforjas;
  public int mejoraCaravanaTiendas;
  public int mejoraCaravanaCatalejos;
  public int mejoraCaravanaAlmacen;
  public int mejoraCaravanaDefensas;
  public List<string> libroObras = new List<string>();
  // El coste se guarda por encargo y en el mismo orden para devolver el importe original.
  public List<int> obrasCaravanaEncargadas = new List<int>();
  public List<int> mejorasSequitosEncargadas = new List<int>();
  public List<int> obrasCaravanaPagadas = new List<int>();
  public List<int> obrasCaravanaEnCurso = new List<int>();
  public List<int> obrasCaravanaCostoEnCurso = new List<int>();
  public bool bajasRaciones;

  public float sequitoHerrerosMantArmasHoras;
  public float sequitoHerrerosMantArmadurasHoras;
  public int sequitoMercaderesTier;
  public float sequitoCuranderosMejoraCuracion;
  public int curanderosProduccionModo;
  public float curanderosProduccionHoras;

  // Milicia persistente. En saves anteriores al sistema queda con inicializada = false y se migra una vez.
  public MiliciaSaveData milicia = new MiliciaSaveData();
  public int peligroZonaAnterior;

  public int puestoComercialSuministrosDisp;
  public int puestoComercialMaterialesDisp;
  public int puestoComercialBueyesDisp;

  public bool tutorialActivo;
  public int tutorialPasoActual;
  public bool tutorialNuevoActivo;
  public string tutorialNuevoId;
  public string tutorialNuevoPasoId;
  public bool tutorialNuevoPendienteTrasDescripcionZona;
  public EstadoGuiaBosque guiaBosque;
  public bool tutorialTooltipsSilenciados;
  public List<string> tutorialTooltipsVistos = new List<string>();
  public int estadisticaBatallasLibradas;
  public int primeraNormalBosqueEstado; // migración de la versión de encuentros propia de Bosque
  public bool registroPrimeraNormalProceduralPresente;
  public List<int> regionesPrimeraNormalProcedural;
  public int estadisticaCivilesPerdidos;
  public int estadisticaAsentamientosVisitados;
  public List<int> zonasEstado = new List<int>();

  public NodeReferenceSaveData nodoActual = new NodeReferenceSaveData();
  public NodeReferenceSaveData nodoDestinoActual = new NodeReferenceSaveData();
  public int batallaEnCurso;
  public int emboscadaEnCurso;
  public List<int> eventosAleatoriosUsadosMapa = new List<int>();
  public EstadosCaravanaSaveData estadosCaravana = new EstadosCaravanaSaveData();
  public BitacoraSaveData bitacora = new BitacoraSaveData();
  public List<UltimaAparienciaClaseSaveData> ultimasAparienciasPorClase = new List<UltimaAparienciaClaseSaveData>();
  public bool settlementOpen;
  public int settlementActionsRemaining = 3;
  public int victoriasRegion, derrotasRegion;
  public VisitaVilla visita;
}

[Serializable]
public class UltimaAparienciaClaseSaveData
{
  public int idClase;
  public int indiceAparienciaAlternativa = -1;
}

[Serializable]
public class BitacoraSaveData
{
  public int ultimoDiaRegistrado;
  public BitacoraDecisionBatallaSaveData decisionEventoEnBatalla;
  public List<BitacoraEntradaSaveData> entradasCampania = new List<BitacoraEntradaSaveData>();
  public List<BitacoraDiaSaveData> dias = new List<BitacoraDiaSaveData>();
  public List<BestiarioRegistroSaveData> bestiario = new List<BestiarioRegistroSaveData>();
  public List<ObituarioRegistroSaveData> obituario = new List<ObituarioRegistroSaveData>();
}

[Serializable]
public class BitacoraDecisionBatallaSaveData
{
  public string texto;
  public int region, x, y, batalla, emboscada;
}

[Serializable]
public class BitacoraDiaSaveData
{
  public int dia;
  public int tipoClima;
  public bool tieneSnapshotRecursos;
  public int esperanzaInicial;
  public int oroInicial;
  public int materialesIniciales;
  public int suministrosIniciales;
  public List<BitacoraEntradaSaveData> entradas = new List<BitacoraEntradaSaveData>();
}

[Serializable]
public class BitacoraEntradaSaveData
{
  public string texto;
  public TipoEntradaViaje tipo;
  public int dia;
  // Cero significa que el guardado no tiene una hora verificable. 1 = 00:00.
  public int minutoCodificado;
}

[Serializable]
public class MapSaveData
{
  public List<NodeSaveData> nodes = new List<NodeSaveData>();
  public List<NodeReferenceSaveData> settlementsForzados = new List<NodeReferenceSaveData>();
  public int emboscadasSubterraneasZona;
  public int viajesDesdeUltimaEmboscadaSubterranea = 99;
}

[Serializable]
public class NodeSaveData
{
  public int x;
  public int y;
  public bool activo;
  public int tipoNodo;
  public bool nodoDespejado;
  public bool revelado;
  public bool yatiroConexiones;
  public bool nodoIncendiado;
  public int servicioAsentamientoQuemado;
  public bool nodoRitual;
  public bool marcaRitualKaleTav;
  public int tipoNodoOriginalRitual;
  public int visualCode;
  public bool esMisterioso;
  public bool atajoSubterraneoPendiente;
  public string faccionScoutReveladaId;
  public string faccionScoutReveladaNombre;
  public bool visibilidadForzadaEspecial;
  public bool reveladoPorZonaCartografiada;
  public bool descubiertoPorMecanicaEspecial;
  public List<CaminoConexionSaveData> conexiones = new List<CaminoConexionSaveData>();
}

[Serializable]
public class CaminoConexionSaveData
{
  public int destinoX;
  public int destinoY;
  public TipoCaminoCampania tipo;
  public int costoMovimiento = 1;
  public bool rutaHaciaAldea;
  public bool recorridoPorCaravana;
  public bool reveladoPorVision;
}

[Serializable]
public class NodeReferenceSaveData
{
  public int x = -1;
  public int y = -1;
}

[Serializable]
public class PartySaveData
{
  public List<CharacterSaveData> characters = new List<CharacterSaveData>();
  public List<string> inventoryItemIds = new List<string>();
  public List<string> selectedBattleCharacterIds = new List<string>();
}

[Serializable]
public class CharacterSaveData
{
  public string id;
  public string nombre;
  public int idClase;
  public int idRetrato;
  public int indiceAparienciaAlternativa = -1;
  public bool aparienciaAlternativaResuelta;
  public int puestoDeseado;

  public float vidaActual;
  public float vidaMaxima;
  public float experienciaActual;
  public float nivelActual;

  public int fuerza;
  public int agi;
  public int poder;
  public int iniciativa;
  public int apMax;
  public int valMax;
  public int armadura;
  public int defensa;
  public bool escaladoAtributosGuardado; // false en guardados anteriores: las referencias se recalculan al cargar
  public int defensaBaseSinAgilidad;
  public int agiReferenciaDefensa;
  public int poderReferenciaResElemental;
  public int tsReflejo;
  public int tsFortaleza;
  public int tsMental;
  public int resFuego;
  public int resRayo;
  public int resHielo;
  public int resArcano;
  public int resAcido;
  public int resNecro;
  public int resDivino;
  public float critRango;
  public float critDanio;
  public float bonusAtaque;
  public bool sinCooldownDebug;

  public int[] habilidades = new int[10];
  public int[] actividades = new int[3];
  public int actividadSeleccionada;
  public bool actividadFijada;
  public List<string> libroMejoras = new List<string>();
  public bool diarioOrigenAmpliado;

  public int nivelPuntoAtributo;
  public int nivelPuntoTS;
  public int nivelPuntoHabilidad;
  public int nivelNuevaHabilidadBase;

  public bool campFatigado;
  public float campBendecidoHoras;
  public bool campHerido;
  public int campHeridaGravedad;
  public float campHeridaHoras;
  public float campMoribundoHoras;
  public float campMoribundoHorasInicial;
  public float campCamillaHorasTotales;
  public bool campEnCamilla;
  public float campCamillaEventoHoras = -1f;
  public int campCicatrices;
  public string campHeridaCausa;
  public string campHeridaFaccionId;
  public float campEnfermoHoras;
  public int campMoralEstado;
  public float campMoralHoras, horasResaca;
  public bool campAvergonzado;
  public bool campMalditoKaleTav;
  public bool campMuerto;
  public bool campCorrupto;
  public bool traitHeroeLocalCivilesOtorgados;
  public bool traitHeroeLocalPenalidadMuerteAplicada;
  public bool traitLiderCaravanaPenalidadMuerteAplicada;
  public bool traitEjemploASeguirAplicado;
  public bool traitHerenciaItemOtorgado;
  public float horasViajadas;
  public List<ActividadProgresoSaveData> progresoActividades = new List<ActividadProgresoSaveData>();
  public bool presuncionValentiaPendiente; // Alabardero: +2 Valentia pendiente para el proximo combate
  public int enemigosEliminados;
  public int danioHecho;
  public int danioRecibido;
  public int vecesDerribado;

  public int[] rasgos = Array.Empty<int>();
  public EquipmentSaveData equipment = new EquipmentSaveData();
}

[Serializable]
public class ActividadProgresoSaveData
{
  public int actividadId;
  public float horas;
}

[Serializable]
public class EquipmentSaveData
{
  public string armaItemId;
  public string armaduraItemId;
  public string accesorio1ItemId;
  public string accesorio2ItemId;
  public string consumible1ItemId;
  public string consumible2ItemId;
}

[Serializable]
public class SequitosSaveData
{
  public List<int> sequitosActivos = new List<int>();

  public int herboristasVecesEnClaro;
  public int herboristasCantBalsamoFort;
  public int herboristasCantBalsamoReflej;
  public int herboristasCantBalsamoMental;

  public int cronistasValorCambios;
  public bool cronistasYaVendio;

  public int clerigosZonaIdUltimaPlegaria = -1;

  public List<string> mercaderesItemsVendidosIds = new List<string>();
  public int mercaderesItemPineado = -1; // indice en la lista anterior

  public bool herreriaStockGenerado;
  public List<string> herreriaStockIds = new List<string>();
}

[Serializable]
public class MetaprogresionSaveData
{
  public int corrupcionGlobal;
  public int cantidadCiviles;
  public int valorTrabajoDisponible;
  public List<PresagioRegionPendienteSaveData> presagiosRegionesPendientes = new List<PresagioRegionPendienteSaveData>();
  public List<int> zonasVisitadas = new List<int>();
  public List<int> climasExclusivosDescubiertos = new List<int>();

  public int misionesSalvamento = -1;
  [FormerlySerializedAs("nivelPeligroBosqueArdiente")]
  public int nivelAlertaBosqueArdiente = -1;
  [FormerlySerializedAs("nivelPeligroPasoVientohelado")]
  public int nivelAlertaPasoVientohelado = -1;
  [FormerlySerializedAs("nivelPeligroNedukazal")]
  public int nivelAlertaNedukazal = -1;

  public int serriaTierBarcos = -1;
  public int serriaTierAlmenaras = -1;
  public int serriaTierPalacio = -1;
  public int serriaTierCuartel = -1;
  public int serriaTierGranjas = -1;
  public int serriaTierBarricadas = -1;
  public int serriaTierTemplo = -1;

  public int serriaPuntosAlmacenadosBarcos;
  public int serriaPuntosAlmacenadosAlmenaras;
  public int serriaPuntosAlmacenadosPalacio;
  public int serriaPuntosAlmacenadosCuartel;
  public int serriaPuntosAlmacenadosGranjas;
  public int serriaPuntosAlmacenadosBarricadas;
  public int serriaPuntosAlmacenadosTemplo;
}
