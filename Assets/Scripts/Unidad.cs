using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
//using Unity.Android.Types;
using System.Diagnostics;
using TMPro;
using System.Threading.Tasks;
using System.Transactions;
using System.Linq;
using System.Reflection;

public class Unidad : MonoBehaviour
{

  private static readonly Color ColorDanioFuego = new Color(1f, 0.65f, 0.25f, 1f);
  private static readonly Color ColorValentiaGanada = new Color(0.27f, 0.94f, 0.58f, 1f);
  private static readonly Color ColorValentiaPerdida = new Color(1f, 0.36f, 0.36f, 1f);
  private const int DelayResolucionEfectoDaninoInicioTurnoMs = 450;
  private const int DelayResolucionTrampaPersistenteInicioTurnoMs = 180;
  private const float DistanciaRetiradaPorMoralX = 3f;
  private const float DuracionRetiradaPorMoral = 0.805f;
  private const float VentanaAnticipacionMissSegundos = 0.35f;
  private const int TipoSalvacionDesconocida = 0;
  internal const int TipoSalvacionFortaleza = 1;
  internal const int TipoSalvacionReflejos = 2;
  internal const int TipoSalvacionMental = 3;
  public const string BuffNombreProvocado = "Provocado";
  private static Unidad redireccionAtaqueAtacante;
  private static Unidad redireccionAtaqueObjetivoOriginal;
  private static Unidad redireccionAtaqueObjetivoReal;
  private bool omitirSiguienteVisualMiss;
  private float omitirVisualMissHasta;
  private int tiradaSalvacionMentalForzada;

   [Header ("Lógica")]
   public Casilla CasillaPosicion;
   public Casilla CasillaDeseadaMov;

  [Tooltip("Ocupa una huella de 2x2. CasillaPosicion es la casilla delantera inferior de la huella.")]
  public bool bGrande;
  [Tooltip("Evita el cambio de color del sprite al recibir dano; conserva el resto del feedback de impacto.")]
  public bool omitirFlashAnimacionRecibirDanio;
  private readonly List<Casilla> casillasOcupadas = new List<Casilla>();
  private readonly List<Casilla> casillasAntesDelMovimiento = new List<Casilla>();
  private readonly List<Casilla> casillasRecienOcupadas = new List<Casilla>();

  public Casilla CasillaForzadoaMover;
  // Marca si hay un desplazamiento forzado en curso para evitar reordenarlo cada frame
  private bool movimientoForzadoPendiente;
  private bool forzarSiguienteMovimientoForzadoInmediato;

  public List<Casilla> ObtenerCasillasHuella(Casilla casillaAncla = null)
  {
    Casilla ancla = casillaAncla != null ? casillaAncla : CasillaPosicion;
    List<Casilla> resultado = new List<Casilla>();
    if (ancla == null)
    {
      return resultado;
    }

    if (!bGrande)
    {
      resultado.Add(ancla);
      return resultado;
    }

    LadoManager lado = ancla.ladoGO != null ? ancla.ladoGO.GetComponent<LadoManager>() : null;
    if (lado == null)
    {
      return resultado;
    }

    for (int deltaX = 0; deltaX >= -1; deltaX--)
    {
      for (int deltaY = 0; deltaY <= 1; deltaY++)
      {
        Casilla casilla = lado.ObtenerCasillaPorIndex(ancla.posX + deltaX, ancla.posY + deltaY);
        if (casilla == null)
        {
          resultado.Clear();
          return resultado;
        }
        resultado.Add(casilla);
      }
    }

    return resultado;
  }

  public bool PuedeOcuparCasilla(Casilla casillaAncla)
  {
    List<Casilla> huella = ObtenerCasillasHuella(casillaAncla);
    int cantidadEsperada = bGrande ? 4 : 1;
    if (huella.Count != cantidadEsperada)
    {
      return false;
    }

    foreach (Casilla casilla in huella)
    {
      if (casilla.Presente != null && casilla.Presente != gameObject)
      {
        return false;
      }
    }
    return true;
  }

  public bool EsUnaDeSusCasillas(Casilla casilla)
  {
    return casilla != null && casilla.Presente == gameObject;
  }

  public bool OcuparCasillas(Casilla casillaAncla)
  {
    if (!PuedeOcuparCasilla(casillaAncla))
    {
      return false;
    }

    List<Casilla> nuevaHuella = ObtenerCasillasHuella(casillaAncla);
    List<Casilla> huellaAnterior = casillasAntesDelMovimiento.Count > 0
      ? new List<Casilla>(casillasAntesDelMovimiento)
      : new List<Casilla>(casillasOcupadas);

    foreach (Casilla casilla in casillasOcupadas)
    {
      if (casilla != null && casilla.Presente == gameObject && !nuevaHuella.Contains(casilla))
      {
        casilla.Presente = null;
      }
    }

    casillasOcupadas.Clear();
    casillasOcupadas.AddRange(nuevaHuella);
    casillasRecienOcupadas.Clear();
    foreach (Casilla casilla in nuevaHuella)
    {
      casilla.Presente = gameObject;
      if (!huellaAnterior.Contains(casilla))
      {
        casillasRecienOcupadas.Add(casilla);
      }
    }

    casillasAntesDelMovimiento.Clear();
    CasillaPosicion = casillaAncla;
    BattleManager.Instance?.InicializarRecargasDeUnidad(this);
    EquipoEfectos.ActualizarAurasPersistentes(this); // las auras dependen de las posiciones
    return true;
  }

  public void LiberarCasillasOcupadas(bool conservarParaMovimiento = false)
  {
    List<Casilla> conocidas = new List<Casilla>(casillasOcupadas);
    if (conocidas.Count == 0)
    {
      conocidas.AddRange(ObtenerCasillasHuella());
    }

    if (conservarParaMovimiento)
    {
      casillasAntesDelMovimiento.Clear();
      casillasAntesDelMovimiento.AddRange(conocidas);
    }

    foreach (Casilla casilla in conocidas)
    {
      if (casilla != null && casilla.Presente == gameObject)
      {
        casilla.Presente = null;
      }
    }
    casillasOcupadas.Clear();
  }

  public List<Casilla> ConsumirCasillasRecienOcupadas()
  {
    List<Casilla> resultado = new List<Casilla>(casillasRecienOcupadas);
    casillasRecienOcupadas.Clear();
    return resultado;
  }

  public Vector3 ObtenerPosicionVisual(Casilla casillaAncla)
  {
    List<Casilla> huella = ObtenerCasillasHuella(casillaAncla);
    if (huella.Count == 0)
    {
      return casillaAncla != null ? casillaAncla.transform.position : transform.position;
    }

    Vector3 posicion = Vector3.zero;
    foreach (Casilla casilla in huella)
    {
      posicion += casilla.transform.position;
    }
    return posicion / huella.Count;
  }
  

   public Habilidad estaCargando; //la habilidad que está cargando el personaje para lanzar en un turno próximo
   public int valorCargando; //la cantidad de AP que le falta para terminar la habilidad


   [Header ("Info base")]

   public Sprite uRetrato;
   public Image uImage;
   public String uNombre;
   public List<string> tags = new List<string>();
   public bool TieneTag(string tag)
   {
        return tags.Contains(tag);
   }

  #region //------- ATRIBUTOS -------
  //Atributo - Iniciativa --------
  
  [Header ("Atributos")]
  [SerializeField] private float at_iniciativa; //Atributo base de Iniciativa
  public float mod_iniciativa; //Atributo variable de iniciativa
  public float iniciativa_actual; //Resultado de iniciativa para la ronda
  public bool esEtereo;
  //Atributo - HP --------  Vida
  [SerializeField] private float at_maxHP; 
  public float mod_maxHP; 
  public float HP_actual; 
  [System.NonSerialized] public float maxHPPerdidoPorSangrado;
  private const float PorcentajeVidaPorPuntoFuerza = 0.10f;
  private float fuerzaReferenciaVidaPorFuerza;
  private float bonusVidaPorFuerzaAplicado;
  private bool referenciaVidaPorFuerzaInicializada;
  private float agilidadReferenciaDefensa;
  private float bonusDefensaPorAgilidadAplicado;
  private float poderReferenciaResElemental;
  private float bonusResElementalPorPoderAplicado;
  private bool statsInicializados;
  private float ultimaFuerzaSincronizada;
  private float ultimaAgilidadSincronizada;
  private float ultimoPoderSincronizado;

  //Atributo - AP -------- Puntos de Acción
  [SerializeField] private float at_maxAccionP; 
  public bool esInmobil;
  public float mod_maxAccionP; 
  
 [SerializeField] float AccionP_actual;
  private int ignorarSetAPCeroPorPifiaFrame = -1;
  public float ObtenerAPActual()
  {
    return TurnoInterrumpidoPorDerribo ? 0f : AccionP_actual;
  }
  public void CambiarAPActual(int n)
  {
    AccionP_actual += n;
    if (n < 0 && AccionP_actual <= 0f && modsArmadura != null && modsArmadura.PuedeRelojRoto()) { AccionP_actual = 1f; } // Reloj roto
    RefrescarUIAPSiUnidadActiva();

  }
   public void EstablecerAPActualA(int n)
  {
    if (n == 0 && ignorarSetAPCeroPorPifiaFrame == Time.frameCount)
    {
      ignorarSetAPCeroPorPifiaFrame = -1;
      RefrescarUIAPSiUnidadActiva();
      return;
    }

    AccionP_actual = n;
    RefrescarUIAPSiUnidadActiva();

  }

  public void IgnorarProximoSetAPCeroPorPifia()
  {
    ignorarSetAPCeroPorPifiaFrame = Time.frameCount;
  }
  void RefrescarUIAPSiUnidadActiva()
  {
    if (BattleManager.Instance == null || BattleManager.Instance.unidadActiva != this)
    {
      return;
    }

    if (BattleManager.Instance.scUIContadorAP != null)
    {
      BattleManager.Instance.scUIContadorAP.ActualizarAPCirculos();
    }
  }
  public Alcambiarvalorflash scTextoArmaduraFlash;

  //Atributo - PM -------- Puntos de Mérito
  [SerializeField] private float at_maxMeritoP; 
  public float mod_maxValentiaP; 
  public float ValentiaP_actual; 

  //Atributo - Car_Fuerza --------- Característica: Fuerza
  [SerializeField] private float at_CarFuerza; 
  public float mod_CarFuerza; 

  //Atributo - Car_Agilidad --------- Característica: Agilidad
  [SerializeField] private float at_CarAgilidad; 
  public float mod_CarAgilidad; 
  
  //Atributo - Car_Fuerza --------- Característica: Poder
  [SerializeField] private float at_CarPoder; 
  public float mod_CarPoder; 

  //Atributo - ARM --------- Armadura
  [SerializeField] private float at_Armadura; 
  public float mod_Armadura; 
 
  //Atributo - ResFuego --------- Res: Fuego
  [SerializeField] private float at_ResFuego; 
  public float mod_ResFuego; 

  //Atributo - ResHielo --------- Res: Hielo
  [SerializeField] private float at_ResHielo; 
  public float mod_ResHielo; 

  //Atributo - ResRayo --------- Res: Rayo
  [SerializeField] private float at_ResRayo; 
  public float mod_ResRayo; 

  //Atributo - ResArcano--------- Res: Ácido
  [SerializeField] private float at_ResAcido; 
  public float mod_ResAcido; 
  //Atributo - ResArcano--------- Res: Arcano
  [SerializeField] private float at_ResArcano; 
  public float mod_ResArcano; 

  //Atributo - ResNecro --------- Res: Necro
  [SerializeField] private float at_ResNecro; 
  public float mod_ResNecro; 

  //Atributo - ResDivino --------- Res: Divino
  [SerializeField] private float at_ResDivino; 
  public float mod_ResDivino; 

  //Atributo - Defensa
  [SerializeField] private float at_Defensa; 
  public float mod_Defensa; 
  public int Defensa_AtaquesRepetidosRonda; //Cada vez que ataquen a un mismo objetivo en el mismo turno, su defensa baja -1, (máximo -3).
  public int Defensa_BonusPASinUsar; //Si se terminó el turno con PA sin usar, se suman a la defensa hasta el próximo turno (Máximo 2).
  //Atributo - Ataque
  [SerializeField] private float at_Ataque;
  public float mod_Ataque;
  // Ataque con el que nace la unidad: las habilidades IA ya traen su bono propio,
  // asi que en sus tiradas solo cuenta lo que mod_Ataque haya cambiado desde aca.
  [System.NonSerialized] private float ataqueInicial;
  [SerializeField] private bool sumarAtaqueBaseEnIA;
  public const int AtaqueBaseHadaCeniza = 4;
  public float ObtenerModificadorAtaqueIA() => sumarAtaqueBaseEnIA ? mod_Ataque : mod_Ataque - ataqueInicial;

  public float mod_DanioPorcentaje; 

  //Atributo - Critico Dado Tirada
  [SerializeField] private float at_CriticoRangoDado; 
  public float mod_CriticoRangoDado; 
  public float bonusCritDadoRecibido;

  //Atributo - Critico daño bonus
  [SerializeField] private float at_CriticoDañoBonus; 
  public float mod_CriticoDañoBonus; 

  //Atributo - Suministrosación: Reflejos
  [SerializeField] private float at_TSReflejos; 
  public float mod_TSReflejos; 

  //Atributo - Tirada salvación: Fortaleza
  [SerializeField] private float at_TSFortaleza; 
  public float mod_TSFortaleza; 

  //Atributo - Tirada salvación: Mental
  [SerializeField] private float at_TSMental; 
  public float mod_TSMental; 




  #endregion
  #region //------- ESTADOS ---------
   
  [Header ("Consumibles")]
  public Consumible ConsumibleA;
  public Consumible ConsumibleB;

 [Header ("Estados")]
 public int estado_ardiendo;
 public int estado_congelado;
 public int estado_aturdido;
  public int estado_silenciado;
 public int estado_evasion; //Cada uno aumenta en 1 la Defensa, se va al recibir daño.
 public int estado_inmovil;
 public int estado_armaduraModificador; //Es lo que le resta a la armadura por golpes que va recibiendo, debe ser psoitivo
 public int estado_acido;
 public int estado_sangrado;
 public int estado_veneno;
 public int estado_invulnerable;
 public int estado_regeneravida;
 public int estado_regeneraarmadura;
 public int estado_APModificador;
 public int estado_ResistenciasReducidas;
 public int estado_Condenado; //En (stacks) turnos. Al llegar a 0 inflige 10% de HP max por cada turno consecutivo que estuvo activo.
 [HideInInspector] public int estado_CondenadoTurnosSeguidos; //Cuenta turnos seguidos con la condena activa para el danio acumulado.
 [HideInInspector] public Unidad ultimaUnidadQueLeHizoDanio;
 public int estado_Escudado; //10% por stack de prevenir un ataque de daño fisico. Pierde 1 stack.
 public int estado_MovimientoAbaratado; //Ligereza -El próximo movimiento a casilla o intercambio cuesta 1 PA menos y consume 1 stack.
 public bool estado_Corrupto;
 public bool unidadVoladora;
 public bool estado_Volando;
 public bool TurnoInterrumpidoPorDerribo { get; private set; }
 internal bool DescensoPorDerriboEnCurso => isActiveAndEnabled && !estado_Volando && animacionVueloCoroutine != null;


 [Header("Inmunidades Extras")]
 public bool inmunidad_Fuego = false;
 public bool inmunidad_Ceguera = false;
 public bool inmunidad_Oscuridad = false;
 public bool inmunidad_Trampas = false; //Flotadoras



 public int bonusdam_fuego; //Esto funciona como 1dX 
 public int bonusdam_hielo;
 public int bonusdam_rayo;
 public int bonusdam_acido;
 public int bonusdam_arcano;
 public int bonusdam_necro;
 public int bonusdam_divino;
  [HideInInspector] public List<DebuffImpactoArmaData> debuffsImpactoArma = new List<DebuffImpactoArmaData>();
  [HideInInspector] public ModificadoresArmaUnidad modsArma; // null si el arma no tiene modificadores procedurales
  [System.NonSerialized] public List<ReduccionContraTagFx> reduccionesContraTag; // armadura: % de reduccion segun tag del atacante (null = ninguna)
  [HideInInspector] public ModificadoresArmaduraUnidad modsArmadura; // null si la armadura no tiene modificadores procedurales de combate
  [System.NonSerialized] public float bonusVidaArmaduraAplicado; // Vida maxima extra de "Vitalidad reforzada" (no se vuelve permanente al terminar el combate)
  public int PenetracionTotalEquipo()
  {
    return Mathf.Max(0, penetracionArmaduraPlano) + EquipoEfectos.PenetracionExtra(this);
  }
  [System.NonSerialized] public float bonusVidaAuraAplicada; // Vida maxima fija de un aura de equipo (se actualiza al moverse el portador o los aliados)
  [System.NonSerialized] public int rondaCeleridad;          // ultima ronda en que se uso el aura de Celeridad
  [System.NonSerialized] public int rondaRedencion;          // ultima ronda en que se uso el aura de Redencion
  [System.NonSerialized] public bool equipoPrimerAtaqueUsado;          // para los efectos "primer ataque del combate"
  [System.NonSerialized] public bool equipoPrimerAtaqueRecibidoUsado;  // para los efectos "primer ataque recibido del combate"
  [System.NonSerialized] public ContextoHabilidadAtacante contextoHabilidadActual; // habilidad hostil que esta resolviendo esta unidad (la fija Habilidad)

 [Header("Defensa de equipo")]
 public int reduccionDanioRecibidoPorcentaje;
 public int reduccionDanioCriticoRecibidoPorcentaje;
 public int aumentoDanioCriticoRecibidoPorcentaje;
 public int resistenciaEstadosPorcentaje;
 [Range(0, 100)]
 [Tooltip("Resistencia Magica (%): chance de ignorar por completo una aplicacion de habilidad hostil con origenMagico = true. No depende del tipo de dano ni de las resistencias elementales.")]
 public int resistenciaMagicaPorcentaje;
 public int espinasDanioPlano;
 public int espinasDanioPorcentaje;

 [Header("Ataque de equipo")]
 public int penetracionArmaduraPlano;
 [HideInInspector] public int penetracionArmaduraHabilidadActual;

 public float barreraDeDanio;
 public int tejidoCuracMagica;
 public bool loMatoCorrompido = false; //Si la unidad fue muerta por un enemigo corrupto, queda registrado aca
 public float danioSobranteAlCaer = 0f; //Daño que excedió la Vida restante en el golpe que la dejó fuera de combate (tirada de Gravedad, ver SistemaHeridasCampania)

//Escondido
  int estaEscondido; //0 no, 1 si y sale al recibir daño o atacar, 2 si y no sale al recibir daño ni atacar
  public bool entroComoAliado = false;
  
 #endregion


  //Animaciones
  private Animator animator;
  private UnidadPoseController poseController;
  private static readonly int TriggerAtaqueHash = Animator.StringToHash("Trigger_Ataque");
  private static readonly int EstadoAnimacionAtaqueHash = Animator.StringToHash("Animacion_Ataque");
  private static readonly int EstadoAnimacionAtaqueFullPathHash = Animator.StringToHash("Base Layer.Animacion_Ataque");
  private static readonly int TriggerMissHash = Animator.StringToHash("Trigger_Miss");
  private static readonly int EstadoAnimacionMissHash = Animator.StringToHash("Animacion_esquivar-Miss");
  private static readonly int EstadoAnimacionMissFullPathHash = Animator.StringToHash("Base Layer.Animacion_esquivar-Miss");
  private Coroutine retiradaPorMoralCoroutine;
  public bool RetiradaPorMoralEnCurso => retiradaPorMoralCoroutine != null;
  private bool suprimirAnimacionIA;
  private float ultimoAtaqueAnimTime = -999f;
  private float ultimoHabilidadAnimTime = -999f;
  private Vector2 uImagePosVuelo;
  private Vector2 uImagePosSuelo;
  private Coroutine animacionVueloCoroutine;
  private Coroutine animacionTurnoNuevoCoroutine;
  private Coroutine flashPifiaCoroutine;
  private bool uImagePosInicializada;
  // El atlas recompone su apoyo desde la raíz. Conservar el progreso real del
  // descenso, incluido el retardo de daño y una inversión a mitad del vuelo.
  // La respiración y los eventos de turno también escriben en el RectTransform.
  // El atlas usa la fase del vuelo para no confundir esas oscilaciones con un derribo.
  internal float AlturaVueloVisual { get; private set; } = 1f;

  private float AlturaDestino(Vector2 destino)
  {
    return Mathf.InverseLerp(uImagePosSuelo.y, uImagePosVuelo.y, destino.y);
  }
  private bool bloquearAnimacionVuelo;
  [SerializeField] private float offsetVueloY = 13f;
  [SerializeField] private float duracionAnimacionVuelo = 0.4f;
  [SerializeField] private float desplazamientoAnimacionTurnoNuevoY = 1.7f;
  [SerializeField] private float duracionSubidaAnimacionTurnoNuevo = 0.12f;
  [SerializeField] private float duracionBajadaAnimacionTurnoNuevo = 0.12f;
  

  UnidadCanvas scUnidadCanvas;
  [SerializeField] private bool apilarTextosFlotantes = false;
  [SerializeField] private float floatingTextSlotSpacing = 9f;
  [SerializeField] private float floatingTextSlotLifetimeFallback = 1.1f;
  [SerializeField] private int floatingTextMaxSlots = 4;
  [SerializeField] private float floatingTextMinInterval = 0.05f;
  [SerializeField] private int floatingTextCrowdThreshold = 3;
  [SerializeField] private float floatingTextCrowdIntervalStep = 0.01f;
  [SerializeField] private float floatingTextCrowdExtraIntervalMax = 0.03f;
  private float nextFloatingTextTime = -999f;
  private readonly List<float> floatingTextSlotExpiries = new List<float>();
  // Antisolape de textos flotantes: cada texto activo recuerda donde esta para que los nuevos nazcan por encima sin pisarlo.
  private struct TextoFlotanteActivo { public float fin; public float inicio; public float yBase; public float velocidad; public float altura; }
  private readonly List<TextoFlotanteActivo> textosFlotantesActivos = new List<TextoFlotanteActivo>();
  private const float FactorAlturaTextoFlotante = 1.5f;
  private const float MargenTextoFlotante = 0.2f;
  private const float VentanaAntisolapeTextoFlotante = 0.9f;
  private const float EsperaMaximaApiladoTextoFlotante = 0.4f;
  private readonly List<Renderer> renderersOcultosPorEscondido = new List<Renderer>();
  private bool unidadCanvasOcultadoPorEscondido;
  private bool imagenOcultadaPorEscondido;
  private int ultimoEstadoVisualEscondido = int.MinValue;
  private bool ultimoOcultamientoTotalPorEscondido;
  private readonly List<Renderer> renderersOcultosPorVistaTactica = new List<Renderer>();
  private readonly List<Collider> collidersOcultosPorVistaTactica = new List<Collider>();
  private readonly List<Collider2D> colliders2DOcultosPorVistaTactica = new List<Collider2D>();
  private bool unidadCanvasOcultadoPorVistaTactica;
  private bool imagenOcultadaPorVistaTactica;
  private bool ocultamientoVistaTacticaActivo;
  private float multiplicadorAlphaVisual = 1f;
  private Color colorBaseImagenUnidad = Color.white;
  private bool colorBaseImagenUnidadInicializado;
  private CanvasGroup canvasGroupFadeImagenUnidad;
  private UnidadHiddenVisualController visualSilueta;
  public



 BattleManager scBattleManager;
  public Transform puntoSaliente;
  public Transform puntoEntrante;
  private void Awake()
  {
    ataqueInicial = mod_Ataque;
    scBattleManager = BattleManager.Instance;
    InicializarReferenciaVidaPorFuerzaActual();
    InicializarReferenciaDefensaPorAgilidadActual();
    InicializarReferenciaResElementalPorPoderActual();

    scUnidadCanvas = GetComponentInChildren<UnidadCanvas>();

    scBattleManager.OnRondaNueva += BattleManager_OnRondaNueva;

    animator = GetComponent<Animator>();
    poseController = GetComponent<UnidadPoseController>();
    if (poseController == null && uImage != null && GetComponent<IAUnidad>() != null && SecuenciaNPC.Identificador(this) != null)
      poseController = gameObject.AddComponent<UnidadPoseController>();
    if (GetComponent<UnidadAmbientMotionFx>() == null)
    {
      gameObject.AddComponent<UnidadAmbientMotionFx>();
    }
    if (GetComponent<UnidadStatusVfxController>() == null)
    {
      gameObject.AddComponent<UnidadStatusVfxController>();
    }
    if (!TryGetComponent(out visualSilueta))
    {
      visualSilueta = gameObject.AddComponent<UnidadHiddenVisualController>();
    }
    if (GetComponent<UnidadTurnStartLightFx>() == null)
    {
      gameObject.AddComponent<UnidadTurnStartLightFx>();
    }
    if (GetComponent<UnidadGroundShadowFx>() == null)
    {
      gameObject.AddComponent<UnidadGroundShadowFx>();
    }
    if (GetComponent<ClaseCanalizador>() != null && GetComponent<UnidadCanalizadorAuraFx>() == null)
    {
      gameObject.AddComponent<UnidadCanalizadorAuraFx>();
    }
    if (GetComponent<ClasePurificadora>() != null && GetComponent<UnidadPurificadoraFervorAuraFx>() == null)
    {
      gameObject.AddComponent<UnidadPurificadoraFervorAuraFx>();
    }
    if (GetComponent<UnidadCombatFeedbackFx>() == null)
    {
      gameObject.AddComponent<UnidadCombatFeedbackFx>();
    }
    if (GetComponent<UnidadLowHealthFx>() == null)
    {
      gameObject.AddComponent<UnidadLowHealthFx>();
    }
    InicializarVueloVisual();

    ValentiaP_actual = 0;
   
  
  Transform child4 = transform.childCount > 4 ? transform.GetChild(4) : null;

  if (child4 != null && child4.childCount >= 2)
  {
    puntoSaliente = child4.GetChild(0);
    puntoEntrante = child4.GetChild(1);
  }
  SincronizarVisualEscondido();
}

  public void SombrearPorHabilidad(bool sombrear)
  {
    if (visualSilueta != null) visualSilueta.Sombrear(sombrear);
  }

  public GameObject ObtenerBarraVidaGO()
  {
    if (scUnidadCanvas == null)
    {
      scUnidadCanvas = GetComponentInChildren<UnidadCanvas>();
    }

    return scUnidadCanvas != null && scUnidadCanvas.barraVida != null
      ? scUnidadCanvas.barraVida.gameObject
      : null;
  }

  public void ActualizarVisibilidadBarraVida()
  {
    ObtenerUnidadCanvas()?.ActualizarVisibilidadBarraVida();
  }

  public void EstablecerMouseEncimaBarraVida(bool valor)
  {
    ObtenerUnidadCanvas()?.EstablecerMouseEncima(valor);
  }

  public void EstablecerObjetivoValidoBarraVida(bool valor)
  {
    ObtenerUnidadCanvas()?.EstablecerObjetivoValido(valor);
  }

  public void EstablecerObjetivoSeleccionadoBarraVida(bool valor)
  {
    ObtenerUnidadCanvas()?.EstablecerObjetivoSeleccionado(valor);
  }

  private void MostrarBarraVidaTemporalmente()
  {
    ObtenerUnidadCanvas()?.MostrarBarraVidaTemporalmente();
  }

  internal UnidadCanvas ObtenerUnidadCanvas()
  {
    if (scUnidadCanvas == null)
    {
      scUnidadCanvas = GetComponentInChildren<UnidadCanvas>(true);
    }
    return scUnidadCanvas;
  }

  public GameObject ObtenerImagenUnidadGO()
  {
    return uImage != null ? uImage.gameObject : null;
  }

  public void AplicarVistaTactica(bool activa)
  {
    if (activa)
    {
      if (!ocultamientoVistaTacticaActivo)
      {
        BattleManager.Instance?.scUIInfoChar?.LimpiarHover(this);
        LimpiarVisualObjetivoHover();
      }

      ocultamientoVistaTacticaActivo = true;
      OcultarVisualesPorVistaTactica();
      return;
    }

    RestaurarVisualesPorVistaTactica();
  }

  private void OcultarVisualesPorVistaTactica()
  {
    if (scUnidadCanvas == null)
    {
      scUnidadCanvas = GetComponentInChildren<UnidadCanvas>(true);
    }

    if (scUnidadCanvas != null
      && scUnidadCanvas.unidadCanvas != null
      && scUnidadCanvas.unidadCanvas.activeSelf)
    {
      scUnidadCanvas.unidadCanvas.SetActive(false);
      unidadCanvasOcultadoPorVistaTactica = true;
    }

    if ((scUnidadCanvas == null || scUnidadCanvas.unidadCanvas == null) && uImage != null && uImage.enabled)
    {
      uImage.enabled = false;
      imagenOcultadaPorVistaTactica = true;
    }

    foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
    {
      if (renderer == null || !renderer.enabled || renderersOcultosPorVistaTactica.Contains(renderer))
      {
        continue;
      }

      renderer.enabled = false;
      renderersOcultosPorVistaTactica.Add(renderer);
    }

    foreach (Collider colliderUnidad in GetComponentsInChildren<Collider>(true))
    {
      if (colliderUnidad == null || !colliderUnidad.enabled || collidersOcultosPorVistaTactica.Contains(colliderUnidad))
      {
        continue;
      }

      colliderUnidad.enabled = false;
      collidersOcultosPorVistaTactica.Add(colliderUnidad);
    }

    foreach (Collider2D colliderUnidad in GetComponentsInChildren<Collider2D>(true))
    {
      if (colliderUnidad == null || !colliderUnidad.enabled || colliders2DOcultosPorVistaTactica.Contains(colliderUnidad))
      {
        continue;
      }

      colliderUnidad.enabled = false;
      colliders2DOcultosPorVistaTactica.Add(colliderUnidad);
    }
  }

  private void RestaurarVisualesPorVistaTactica()
  {
    if (!ocultamientoVistaTacticaActivo
      && !unidadCanvasOcultadoPorVistaTactica
      && !imagenOcultadaPorVistaTactica
      && renderersOcultosPorVistaTactica.Count == 0
      && collidersOcultosPorVistaTactica.Count == 0
      && colliders2DOcultosPorVistaTactica.Count == 0)
    {
      return;
    }

    if (unidadCanvasOcultadoPorVistaTactica && scUnidadCanvas != null && scUnidadCanvas.unidadCanvas != null)
    {
      scUnidadCanvas.unidadCanvas.SetActive(true);
    }
    unidadCanvasOcultadoPorVistaTactica = false;

    if (imagenOcultadaPorVistaTactica && uImage != null)
    {
      uImage.enabled = true;
    }
    imagenOcultadaPorVistaTactica = false;

    foreach (Renderer renderer in renderersOcultosPorVistaTactica)
    {
      if (renderer != null)
      {
        renderer.enabled = true;
      }
    }
    renderersOcultosPorVistaTactica.Clear();

    foreach (Collider colliderUnidad in collidersOcultosPorVistaTactica)
    {
      if (colliderUnidad != null)
      {
        colliderUnidad.enabled = true;
      }
    }
    collidersOcultosPorVistaTactica.Clear();

    foreach (Collider2D colliderUnidad in colliders2DOcultosPorVistaTactica)
    {
      if (colliderUnidad != null)
      {
        colliderUnidad.enabled = true;
      }
    }
    colliders2DOcultosPorVistaTactica.Clear();
    ocultamientoVistaTacticaActivo = false;

    ultimoEstadoVisualEscondido = int.MinValue;
    ultimoOcultamientoTotalPorEscondido = !EstaOcultoVisualmenteParaJugador();
    SincronizarVisualEscondido();
  }

  void AsegurarColorBaseImagenUnidad()
  {
    if (uImage == null)
    {
      colorBaseImagenUnidadInicializado = false;
      colorBaseImagenUnidad = Color.white;
      return;
    }

    if (colorBaseImagenUnidadInicializado)
    {
      return;
    }

    colorBaseImagenUnidad = uImage.color;
    colorBaseImagenUnidadInicializado = true;
  }

  void AplicarColorImagenUnidad()
  {
    if (uImage == null)
    {
      return;
    }

    AsegurarColorBaseImagenUnidad();
    Color colorFinal = colorBaseImagenUnidad;
    uImage.color = colorFinal;
    AplicarAlphaCanvasGroupImagenUnidad();
  }

  CanvasGroup ObtenerCanvasGroupFadeImagenUnidad()
  {
    if (uImage == null)
    {
      canvasGroupFadeImagenUnidad = null;
      return null;
    }

    if (canvasGroupFadeImagenUnidad == null || canvasGroupFadeImagenUnidad.gameObject != uImage.gameObject)
    {
      canvasGroupFadeImagenUnidad = uImage.GetComponent<CanvasGroup>();
      if (canvasGroupFadeImagenUnidad == null)
      {
        canvasGroupFadeImagenUnidad = uImage.gameObject.AddComponent<CanvasGroup>();
      }
    }

    return canvasGroupFadeImagenUnidad;
  }

  void AplicarAlphaCanvasGroupImagenUnidad()
  {
    CanvasGroup canvasGroup = ObtenerCanvasGroupFadeImagenUnidad();
    if (canvasGroup != null)
    {
      canvasGroup.alpha = multiplicadorAlphaVisual;
    }
  }

  public void EstablecerColorBaseImagenUnidad(Color color)
  {
    colorBaseImagenUnidad = color;
    colorBaseImagenUnidadInicializado = true;
    AplicarColorImagenUnidad();
  }

  public Color ObtenerColorBaseImagenUnidad()
  {
    AsegurarColorBaseImagenUnidad();
    return colorBaseImagenUnidad;
  }

  public float ObtenerMultiplicadorAlphaVisual()
  {
    return multiplicadorAlphaVisual;
  }

  public void EstablecerMultiplicadorAlphaVisual(float alpha)
  {
    multiplicadorAlphaVisual = Mathf.Clamp01(alpha);
    AplicarColorImagenUnidad();
  }

  public void AplicarFadeImagenUnidad(float porcentajeTransparencia)
  {
    float alphaObjetivo = 1f - Mathf.Clamp01(porcentajeTransparencia / 100f);
    EstablecerMultiplicadorAlphaVisual(alphaObjetivo);
  }

  void InicializarVueloVisual()
  {
    if (uImagePosInicializada || uImage == null) { return; }

    RectTransform rectTransform = uImage.rectTransform;
    uImagePosVuelo = rectTransform.anchoredPosition;
    uImagePosSuelo = uImagePosVuelo + Vector2.down * offsetVueloY;
    uImagePosInicializada = true;
  }

  private const float VentanaBloqueoAnimacionAtaqueDuplicada = 0.18f;
  bool evitarRepeticion = false;
  public void ReproducirAnimacionAtaque(bool forzar = false)
  {
    if (suprimirAnimacionIA && !forzar)
    {
      return;
    }

    // Llamada manual desde una habilidad de IA en curso: la reproduce PrepararInicioAnimacion una sola vez.
    if (!forzar)
    {
      IAUnidad iaUnidadAnim = GetComponent<IAUnidad>();
      IAHabilidad habilidadEnCurso = iaUnidadAnim != null ? iaUnidadAnim.HabilidadIAEnEjecucion : null;
      if (habilidadEnCurso != null && habilidadEnCurso.InterceptarAnimacionAtaqueManual())
      {
        return;
      }
    }

    ultimoAtaqueAnimTime = Time.time;
    if (poseController != null) { poseController.PlayAttackPose(); }

    
    if (evitarRepeticion)
    {
      return;

    }
    if (animator != null)
    {
      ReproducirEstadoAtaqueAnimator();

    }
    

    evitarRepeticion = true;
    Invoke("ResetearEvitarRepeticionAnimacion", VentanaBloqueoAnimacionAtaqueDuplicada);
  }

  public void ReproducirAnimacionMiss(bool forzar = false)
  {
    if (suprimirAnimacionIA && !forzar)
    {
      return;
    }
    if (!gameObject.activeInHierarchy || HP_actual <= 0)
    {
      return;
    }

    AudioNPC.Evento(this, "Esquiva", .56f, .16f);
    AudioClases.Evento(this, "Esquiva", .56f, .16f);
    SecuenciaNPC.De(this)?.Lanzar("Esquiva");
    if (bGrande && TryGetComponent(out LamentosAspecto2D arbol)) arbol.Esquivar();
    if (this is ClaseDuelista) SecuenciaDuelista.Motor(this)?.AccionDuelista("Esquiva", .45f);
    if (this is ClaseCaballero) SecuenciaCaballero.Motor(this)?.ReaccionCaballero(true);
    if (SecuenciaExplorador.De(this) is SecuenciaExplorador arquero) arquero.rig.esquiva=1f;
    if (this is ClasePurificadora) SecuenciaPurificadora.Motor(this)?.purificadora?.Reaccion(true);
    if (this is ClaseAlabardero) SecuenciaAlabardero.Motor(this)?.ReaccionAlabardero(true);
    if (this is ClaseAcechador) SecuenciaAcechador.Motor(this)?.ReaccionAcechador(true);
    if (this is ClaseCanalizador && poseController != null && poseController.targetImage != null)
      poseController.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.EsquivaCanalizador();
    if (animator != null)
    {
      ReproducirEstadoMissAnimator();

    }
  
  }

  public virtual void AnticiparFalloAtaqueRecibido(Unidad uOrigen, bool melee)
  {
    Unidad unidadRedirigida = ObtenerObjetivoRedirigidoSiCorresponde(uOrigen, this);
    if (unidadRedirigida != null && unidadRedirigida != this)
    {
      unidadRedirigida.AnticiparFalloAtaqueRecibido(uOrigen, melee);
      return;
    }

    omitirSiguienteVisualMiss = true;
    omitirVisualMissHasta = Time.unscaledTime + VentanaAnticipacionMissSegundos;
    GetComponent<UnidadCombatFeedbackFx>()?.PlayMissGlint();
    ReproducirAnimacionMiss();
  }

  private bool ConsumirVisualMissAnticipada()
  {
    if (!omitirSiguienteVisualMiss)
    {
      return false;
    }

    bool vigente = Time.unscaledTime <= omitirVisualMissHasta;
    omitirSiguienteVisualMiss = false;
    omitirVisualMissHasta = 0f;
    return vigente;
  }

  public void ReproducirFlashPifiaLeveRapido()
  {
    if (!gameObject.activeInHierarchy || uImage == null)
    {
      return;
    }

    if (flashPifiaCoroutine != null)
    {
      StopCoroutine(flashPifiaCoroutine);
      flashPifiaCoroutine = null;
    }

    flashPifiaCoroutine = StartCoroutine(CorutinaFlashPifiaLeveRapido());
  }

  IEnumerator CorutinaFlashPifiaLeveRapido()
  {
    if (uImage == null)
    {
      flashPifiaCoroutine = null;
      yield break;
    }

    Color colorBase = ObtenerColorBaseImagenUnidad();
    Color colorFlash = Color.Lerp(colorBase, new Color(1f, 0.35f, 0.35f, colorBase.a), 0.35f);
    EstablecerColorBaseImagenUnidad(colorFlash);

    yield return new WaitForSeconds(0.08f);

    if (uImage != null)
    {
      EstablecerColorBaseImagenUnidad(colorBase);
    }

    flashPifiaCoroutine = null;
  }
  
  void ResetearEvitarRepeticionAnimacion()
  {
    evitarRepeticion = false;
  }
  public void ReproducirAnimacionTurnoNuevo()
  {
    if (uImage == null || animacionVueloCoroutine != null)
    {
      return;
    }

    UnidadTurnStartLightFx turnStartLightFx = GetComponent<UnidadTurnStartLightFx>();
    if (turnStartLightFx != null)
    {
      turnStartLightFx.Reproducir();
    }

    UnidadAmbientMotionFx idleMotion = GetComponent<UnidadAmbientMotionFx>();
    if (idleMotion != null)
    {
      idleMotion.ReproducirReboteTurnoNuevo();
    }

    if (animacionTurnoNuevoCoroutine != null)
    {
      StopCoroutine(animacionTurnoNuevoCoroutine);
      animacionTurnoNuevoCoroutine = null;
    }

    if (animator != null)
    {
      animator.ResetTrigger("Trigger_TurnoNuevo");
    }

    animacionTurnoNuevoCoroutine = StartCoroutine(AnimarTurnoNuevoRelativo());
  }
  
  public GameObject goSANGRE;


  public void ReproducirAnimacionRecibirDanio(bool usarPoseRecibirDanio = false)
  {
    if (usarPoseRecibirDanio && poseController != null && !omitirFlashAnimacionRecibirDanio)
    {
      poseController.PlayDamagePose();
    }

    if (HP_actual > 0f && (!omitirFlashAnimacionRecibirDanio || esInmobil)) SecuenciaNPC.De(this)?.Lanzar("Danio");
    if (!omitirFlashAnimacionRecibirDanio && HP_actual > 0f) AudioClases.Evento(this, "Herida", .47f, .16f);
    if (this is ClaseDuelista && !omitirFlashAnimacionRecibirDanio && HP_actual > 0f)
      SecuenciaDuelista.Motor(this)?.AccionDuelista("Danio", .4f);
    if (this is ClaseCaballero && !omitirFlashAnimacionRecibirDanio && HP_actual > 0f)
      SecuenciaCaballero.Motor(this)?.ReaccionCaballero(false);
    if (!omitirFlashAnimacionRecibirDanio && HP_actual > 0f && SecuenciaExplorador.De(this) is SecuenciaExplorador arquero) arquero.rig.golpe=1f;
    if (this is ClasePurificadora && !omitirFlashAnimacionRecibirDanio && HP_actual > 0f)
      SecuenciaPurificadora.Motor(this)?.purificadora?.Reaccion(false);
    if (this is ClaseAlabardero && !omitirFlashAnimacionRecibirDanio && HP_actual > 0f)
      SecuenciaAlabardero.Motor(this)?.ReaccionAlabardero(false);
    if (this is ClaseAcechador && !omitirFlashAnimacionRecibirDanio && HP_actual > 0f)
      SecuenciaAcechador.Motor(this)?.ReaccionAcechador(false);

    if (animator != null && !omitirFlashAnimacionRecibirDanio)
    {
      animator.SetTrigger("Trigger_Recibedanio");
      if (unidadVoladora && estado_Volando) { animatorVueloHastaTiempo = Time.time + retardoBajadaPorDanio; }

    }

    if (goSANGRE != null)
    {
      var sangre = Instantiate(goSANGRE, puntoEntrante.position, Quaternion.identity);
      CampoVivoBatalla.AjustarSangre(sangre);
    }
  }

  public void IniciarPoseAtaqueSostenida(bool forzar = false)
  {
    if (suprimirAnimacionIA && !forzar)
    {
      return;
    }

    ultimoAtaqueAnimTime = Time.time;
    if (poseController != null)
    {
      poseController.EnterAttackPoseHold();
    }

    if (evitarRepeticion)
    {
      return;
    }

    if (animator != null)
    {
      ReproducirEstadoAtaqueAnimator();
    }

    evitarRepeticion = true;
    Invoke("ResetearEvitarRepeticionAnimacion", VentanaBloqueoAnimacionAtaqueDuplicada);
  }

  public void FinalizarPoseAtaqueSostenida(bool restaurarIdle = true)
  {
    if (poseController != null)
    {
      poseController.ExitAttackPoseHold(restaurarIdle);
    }
  }

  private void ReproducirEstadoAtaqueAnimator()
  {
    if (animator == null)
    {
      return;
    }

    animator.ResetTrigger(TriggerAtaqueHash);

    if (animator.HasState(0, EstadoAnimacionAtaqueFullPathHash))
    {
      animator.Play(EstadoAnimacionAtaqueFullPathHash, 0, 0f);
      animator.Update(0f);
      return;
    }

    if (animator.HasState(0, EstadoAnimacionAtaqueHash))
    {
      animator.Play(EstadoAnimacionAtaqueHash, 0, 0f);
      animator.Update(0f);
      return;
    }

    animator.SetTrigger(TriggerAtaqueHash);
  }

  private void ReproducirEstadoMissAnimator()
  {
    if (animator == null)
    {
      return;
    }

    animator.ResetTrigger(TriggerMissHash);

    if (animator.HasState(0, EstadoAnimacionMissFullPathHash))
    {
      animator.Play(EstadoAnimacionMissFullPathHash, 0, 0f);
      animator.Update(0f);
      return;
    }

    if (animator.HasState(0, EstadoAnimacionMissHash))
    {
      animator.Play(EstadoAnimacionMissHash, 0, 0f);
      animator.Update(0f);
      return;
    }

    animator.SetTrigger(TriggerMissHash);
  }

  public void ReproducirAnimacionHabilidadNoHostil(bool forzar = false)
  {
    if (suprimirAnimacionIA && !forzar)
    {
      return;
    }

    ultimoHabilidadAnimTime = Time.time;
    if(poseController != null){ poseController.PlaySkillPose(); }
  }

  public void SetBloquearAnimacionVuelo(bool bloquear)
  {
    bloquearAnimacionVuelo = bloquear;
    if (animator != null && unidadVoladora)
    {
      animator.enabled = estado_Volando && !bloquearAnimacionVuelo;
    }
  }

  public void SetSuprimirAnimacionIA(bool estado)
  {
    suprimirAnimacionIA = estado;
  }

  public bool ConsumirAnimacionAtaqueReciente(float ventanaSeg)
  {
    if (Time.time - ultimoAtaqueAnimTime <= ventanaSeg)
    {
      ultimoAtaqueAnimTime = -999f;
      return true;
    }
    return false;
  }

  public bool ConsumirAnimacionHabilidadReciente(float ventanaSeg)
  {
    if (Time.time - ultimoHabilidadAnimTime <= ventanaSeg)
    {
      ultimoHabilidadAnimTime = -999f;
      return true;
    }
    return false;
  }

  public bool EsAnimacionAtaqueRecienteDesde(float desdeTiempo, float ventanaSeg)
  {
    return ultimoAtaqueAnimTime >= desdeTiempo && (Time.time - ultimoAtaqueAnimTime) <= ventanaSeg;
  }

  public bool EsAnimacionHabilidadRecienteDesde(float desdeTiempo, float ventanaSeg)
  {
    return ultimoHabilidadAnimTime >= desdeTiempo && (Time.time - ultimoHabilidadAnimTime) <= ventanaSeg;
  }

  public void ReproducirAnimacionMorir()
  {
    AudioNPC.Evento(this, "Caida", .7f, .55f);
    AudioClases.Evento(this, "Caida", .7f, .55f);
    if (poseController != null) poseController.DetenerAnimacionIlustrada();
    if(animator != null)
    {
        animator.SetTrigger( "Trigger_Morir");
       
    }
  }


private bool? indicadorTurnoActivoMostrado;
private bool? animatorVueloHabilitadoMostrado;
private float animatorVueloHastaTiempo = -1f;
private const float retardoBajadaPorDanio = 0.45f;

private void Update()
{
  SincronizarEscaladosPorAtributos();
  estado_Condenado = Mathf.Clamp(estado_Condenado, 0, 3);

  bool esUnidadActiva = BattleManager.Instance.unidadActiva == this;
  if (indicadorTurnoActivoMostrado != esUnidadActiva)
  {
    indicadorTurnoActivoMostrado = esUnidadActiva;
    transform.GetChild(1).gameObject.SetActive(esUnidadActiva);
    ObtenerUnidadCanvas()?.EstablecerTurnoActivo(esUnidadActiva);
  }

  if (animator != null && unidadVoladora)
  {
    bool debeAnimarVuelo = (estado_Volando || Time.time < animatorVueloHastaTiempo) && !bloquearAnimacionVuelo;
    if (animatorVueloHabilitadoMostrado != debeAnimarVuelo)
    {
      animatorVueloHabilitadoMostrado = debeAnimarVuelo;
      animator.enabled = debeAnimarVuelo;
    }
  }
}

  void ActualizarAnimacionVuelo(Vector2 destino, bool instantaneo)
  {
    if (!uImagePosInicializada || uImage == null) { return; }

    if (animacionVueloCoroutine != null)
    {
      StopCoroutine(animacionVueloCoroutine);
    }

    RectTransform rectTransform = uImage.rectTransform;
    if (instantaneo || duracionAnimacionVuelo <= 0f)
    {
      AlturaVueloVisual = AlturaDestino(destino);
      rectTransform.anchoredPosition = destino;
      animacionVueloCoroutine = null;
      return;
    }

    animacionVueloCoroutine = StartCoroutine(AnimarVuelo(destino));
  }

  IEnumerator AnimarVuelo(Vector2 destino)
  {
    if (uImage == null) { animacionVueloCoroutine = null; yield break; }

    RectTransform rectTransform = uImage.rectTransform;
    Vector2 origen = rectTransform.anchoredPosition;
    float alturaOrigen = AlturaVueloVisual;
    float alturaFinal = AlturaDestino(destino);
    float tiempo = 0f;

    // Si baja por recibir daño, primero deja ver la animación de daño.
    while (Time.time < animatorVueloHastaTiempo && !estado_Volando)
    {
      yield return null;
    }
    origen = rectTransform.anchoredPosition;

    while (tiempo < duracionAnimacionVuelo)
    {
      tiempo += Time.deltaTime;
      float t = Mathf.Clamp01(tiempo / duracionAnimacionVuelo);
      AlturaVueloVisual = Mathf.Lerp(alturaOrigen, alturaFinal, t);
      rectTransform.anchoredPosition = Vector2.Lerp(origen, destino, t);
      yield return null;
    }

    AlturaVueloVisual = alturaFinal;
    rectTransform.anchoredPosition = destino;
    animacionVueloCoroutine = null;
  }

  IEnumerator AnimarTurnoNuevoRelativo()
  {
    if (uImage == null)
    {
      animacionTurnoNuevoCoroutine = null;
      yield break;
    }

    RectTransform rectTransform = uImage.rectTransform;
    Vector2 origen = rectTransform.anchoredPosition;
    Vector2 pico = origen + Vector2.up * desplazamientoAnimacionTurnoNuevoY;

    yield return InterpolarPosicionRect(rectTransform, origen, pico, duracionSubidaAnimacionTurnoNuevo);
    yield return InterpolarPosicionRect(rectTransform, pico, origen, duracionBajadaAnimacionTurnoNuevo);

    if (rectTransform != null)
    {
      rectTransform.anchoredPosition = origen;
    }

    animacionTurnoNuevoCoroutine = null;
  }

  IEnumerator InterpolarPosicionRect(RectTransform rectTransform, Vector2 origen, Vector2 destino, float duracion)
  {
    if (rectTransform == null)
    {
      yield break;
    }

    if (duracion <= 0f)
    {
      rectTransform.anchoredPosition = destino;
      yield break;
    }

    float tiempo = 0f;
    while (tiempo < duracion)
    {
      if (rectTransform == null)
      {
        yield break;
      }

      tiempo += Time.deltaTime;
      float t = Mathf.Clamp01(tiempo / duracion);
      t = t * t * (3f - (2f * t));
      rectTransform.anchoredPosition = Vector2.LerpUnclamped(origen, destino, t);
      yield return null;
    }

    if (rectTransform != null)
    {
      rectTransform.anchoredPosition = destino;
    }
  }

  public void LevantarVuelo(bool instantaneo = false)
  {
    if (!unidadVoladora) { return; }

    estado_Volando = true;
    InicializarVueloVisual();
    ActualizarAnimacionVuelo(uImagePosVuelo, instantaneo);
  }

  public void BajarVuelo(bool instantaneo = false, int dur = 1)
  {
    estado_Volando = false;
    InicializarVueloVisual();
    if (!unidadVoladora) { return; }

    bool derriboEnTurnoPropio = BattleManager.Instance != null && BattleManager.Instance.unidadActiva == this;
    if (derriboEnTurnoPropio)
    {
      TurnoInterrumpidoPorDerribo = true;
      AccionP_actual = 0f;
    }

    Buff buff = new Buff();
    buff.buffNombre = "Derribado";
    buff.boolfDebufftBuff = false;
    // Al cerrar el turno del derribo se descuenta una ronda del estado.
    buff.DuracionBuffRondas = derriboEnTurnoPropio ? Mathf.Max(2, dur) : dur;
    buff.cantAPMax -= 1;
    buff.cantDefensa -= 3;
    buff.AplicarBuff(this);
    // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
    Buff buffComponent = ComponentCopier.CopyComponent(buff, this.gameObject);

    if (animacionTurnoNuevoCoroutine != null)
    {
      StopCoroutine(animacionTurnoNuevoCoroutine);
      animacionTurnoNuevoCoroutine = null;
    }
    ActualizarAnimacionVuelo(uImagePosSuelo, instantaneo);
    if (derriboEnTurnoPropio) { RefrescarUIAPSiUnidadActiva(); }
  }


public void CrearUnidad(
int indexRetrato, string Nombre, float HP, float Iniciativa, float AP, float Merito, 
float cFuerza, float cAgilidad, float cPoder, float Arm, float ResNecro, 
float ResArcano, float ResFuego, float ResHielo, float ResRayo, float Defensa, 
float critRangoDado, float critDañoBonus, float Ataque, float TSReflejos, float TSFortaleza, float TSMental, float ResDivino
)

{

    //Pone Retratos
    switch (indexRetrato)
    {
      case 1: uRetrato = scBattleManager.contenedorPrefabs.char1; break;
      case 2: uRetrato = scBattleManager.contenedorPrefabs.char2; break;
      case 3: uRetrato = scBattleManager.contenedorPrefabs.char3; break;
      case 4: uRetrato = scBattleManager.contenedorPrefabs.char4; break;
      case 5: uRetrato = scBattleManager.contenedorPrefabs.explorador1; break;
      case 6: uRetrato = scBattleManager.contenedorPrefabs.purificadora1; break;
      case 7: uRetrato = scBattleManager.contenedorPrefabs.acechador1; break;
      case 8: uRetrato = scBattleManager.contenedorPrefabs.canalizador1; break;
      case 9: uRetrato = scBattleManager.contenedorPrefabs.duelista1; break;
  }
 
  //Pone Atributos
  gameObject.name = "Unidad: "+Nombre;
  uNombre = Nombre;
  at_maxHP = HP;
  mod_maxHP = HP;
  HP_actual = at_maxHP; 

  at_iniciativa = Iniciativa;
  mod_iniciativa = Iniciativa;
  iniciativa_actual = Iniciativa;

  at_maxAccionP = AP;
  mod_maxAccionP = AP;
  AccionP_actual = AP;

  at_maxMeritoP = Merito;
  mod_maxValentiaP = Merito;
  ValentiaP_actual = 0; 


  at_CarFuerza = cFuerza;
  mod_CarFuerza = cFuerza;
  InicializarReferenciaVidaPorFuerzaActual();

  at_CarAgilidad = cAgilidad;
  mod_CarAgilidad = cAgilidad;

   at_CarPoder = cPoder;
  mod_CarPoder = cPoder;

   at_Armadura = Arm;
  mod_Armadura = Arm;

  at_ResArcano = ResArcano;
  mod_ResArcano = ResArcano;
  at_ResFuego = ResFuego;
  mod_ResFuego = ResFuego;
  at_ResHielo = ResHielo;
  mod_ResHielo = ResHielo;
  at_ResRayo = ResRayo;
  mod_ResRayo= ResRayo;
  at_ResNecro = ResNecro;
  mod_ResNecro = ResNecro;
  at_ResDivino = ResDivino;
  mod_ResDivino = ResDivino;

  at_CriticoRangoDado = critRangoDado;
  mod_CriticoRangoDado = critRangoDado;
  at_CriticoDañoBonus = critDañoBonus;
  mod_CriticoDañoBonus = critDañoBonus;

  at_Defensa = Defensa;
  mod_Defensa = Defensa;
  agilidadReferenciaDefensa = mod_CarAgilidad;
  bonusDefensaPorAgilidadAplicado = 0f;
  at_Ataque = Ataque;
  mod_Ataque = Ataque;
  ataqueInicial = Ataque;

  at_TSFortaleza = TSFortaleza;
  mod_TSFortaleza = TSFortaleza;
  at_TSReflejos = TSReflejos;
  mod_TSReflejos = TSReflejos;
  at_TSMental = TSMental;
  mod_TSMental = TSMental;

  // Los cambios de Fuerza escalan vida maxima; la Fuerza base de IA no infla el HP del prefab.
  RecalcularVidaPorFuerza(true);
  // La Agilidad escala defensa sobre una referencia inicial para mantener el valor de arranque.
  RecalcularDefensaPorAgilidad();
  // El Poder escala resistencias elementales sobre una referencia inicial para mantener el valor de arranque.
  poderReferenciaResElemental = mod_CarPoder;
  bonusResElementalPorPoderAplicado = 0f;
  RecalcularResElementalesPorPoder();

  statsInicializados = true;
  ultimaFuerzaSincronizada = mod_CarFuerza;
  ultimaAgilidadSincronizada = mod_CarAgilidad;
  ultimoPoderSincronizado = mod_CarPoder;
 
   
}

  private void SincronizarEscaladosPorAtributos()
  {
    if (!statsInicializados)
    {
      SincronizarDefensaPorAgilidad();
      SincronizarResElementalesPorPoder();
      return;
    }

    if (!Mathf.Approximately(ultimaFuerzaSincronizada, mod_CarFuerza))
    {
      RecalcularVidaPorFuerza(true);
      ultimaFuerzaSincronizada = mod_CarFuerza;
    }

    SincronizarDefensaPorAgilidad();

    SincronizarResElementalesPorPoder();
  }

  private void SincronizarDefensaPorAgilidad()
  {
    if (!Mathf.Approximately(ultimaAgilidadSincronizada, mod_CarAgilidad))
    {
      RecalcularDefensaPorAgilidad();
    }
  }

  private void SincronizarResElementalesPorPoder()
  {
    if (!Mathf.Approximately(ultimoPoderSincronizado, mod_CarPoder))
    {
      RecalcularResElementalesPorPoder();
    }
  }

  public void RecalcularVidaPorFuerza(bool ajustarHPActual)
  {
    if (!referenciaVidaPorFuerzaInicializada)
    {
      InicializarReferenciaVidaPorFuerzaActual();
    }

    float fuerzaDiferencial = mod_CarFuerza - fuerzaReferenciaVidaPorFuerza;
    float bonusNuevo = at_maxHP * PorcentajeVidaPorPuntoFuerza * fuerzaDiferencial;
    float delta = bonusNuevo - bonusVidaPorFuerzaAplicado;
    if (Mathf.Approximately(delta, 0f))
    {
      return;
    }

    mod_maxHP = Mathf.Max(1f, mod_maxHP + delta);
    if (ajustarHPActual)
    {
      HP_actual = Mathf.Clamp(HP_actual + delta, 0f, mod_maxHP);
    }
    else
    {
      HP_actual = Mathf.Clamp(HP_actual, 0f, mod_maxHP);
    }

    bonusVidaPorFuerzaAplicado = bonusNuevo;
    ActualizarBarraVidaPropia();

    // Si el ajuste de fuerza deja a la unidad sin vida durante combate, muere.
    if (HP_actual < 1f && BattleManager.Instance != null)
    {
      UnidadMuere();
    }
  }

  public float ObtenerBonusVidaPorFuerzaActual()
  {
    return bonusVidaPorFuerzaAplicado;
  }

  private void InicializarReferenciaVidaPorFuerzaActual()
  {
    fuerzaReferenciaVidaPorFuerza = GetComponent<IAUnidad>() != null ? at_CarFuerza : 0f;
    bonusVidaPorFuerzaAplicado = 0f;
    referenciaVidaPorFuerzaInicializada = true;
    ultimaFuerzaSincronizada = mod_CarFuerza;
  }

  public void RecalcularDefensaPorAgilidad()
  {
    float bonusNuevo = mod_CarAgilidad - agilidadReferenciaDefensa;
    float delta = bonusNuevo - bonusDefensaPorAgilidadAplicado;
    if (Mathf.Approximately(delta, 0f))
    {
      return;
    }

    mod_Defensa += delta;
    bonusDefensaPorAgilidadAplicado = bonusNuevo;
    ultimaAgilidadSincronizada = mod_CarAgilidad;
  }

  private void InicializarReferenciaDefensaPorAgilidadActual()
  {
    agilidadReferenciaDefensa = mod_CarAgilidad;
    bonusDefensaPorAgilidadAplicado = 0f;
    ultimaAgilidadSincronizada = mod_CarAgilidad;
  }

  public void RecalcularResElementalesPorPoder()
  {
    float bonusNuevo = mod_CarPoder - poderReferenciaResElemental;
    float delta = bonusNuevo - bonusResElementalPorPoderAplicado;
    if (Mathf.Approximately(delta, 0f))
    {
      return;
    }

    mod_ResFuego += delta;
    mod_ResRayo += delta;
    mod_ResHielo += delta;
    mod_ResAcido += delta;
    mod_ResArcano += delta;

    bonusResElementalPorPoderAplicado = bonusNuevo;
    ultimoPoderSincronizado = mod_CarPoder;
  }

  private void InicializarReferenciaResElementalPorPoderActual()
  {
    poderReferenciaResElemental = mod_CarPoder;
    bonusResElementalPorPoderAplicado = 0f;
    ultimoPoderSincronizado = mod_CarPoder;
  }

  public void EstablecerResistenciaAcidoBase(float resistenciaAcido)
  {
    at_ResAcido = resistenciaAcido;
    mod_ResAcido = resistenciaAcido;
  }

public void ConfigurarDebuffsImpactoArma(Arma arma)
{
  debuffsImpactoArma = new List<DebuffImpactoArmaData>();
  if (arma == null || arma.debuffsImpactoArma == null)
  {
    return;
  }

  for (int i = 0; i < arma.debuffsImpactoArma.Count; i++)
  {
    DebuffImpactoArmaData origen = arma.debuffsImpactoArma[i];
    if (origen == null)
    {
      continue;
    }

    DebuffImpactoArmaData copia = new DebuffImpactoArmaData();
    copia.activo = origen.activo;
    copia.nombreDebuff = origen.nombreDebuff;
    copia.probabilidadAplicar = origen.probabilidadAplicar;
    copia.duracionRondas = origen.duracionRondas;
    copia.requiereTiradaSalvacion = origen.requiereTiradaSalvacion;
    copia.tipoTiradaSalvacion = origen.tipoTiradaSalvacion;
    copia.dificultadSalvacion = origen.dificultadSalvacion;
    copia.modFuerza = origen.modFuerza;
    copia.modAgilidad = origen.modAgilidad;
    copia.modPoder = origen.modPoder;
    copia.modIniciativa = origen.modIniciativa;
    copia.modAtaque = origen.modAtaque;
    copia.modDefensa = origen.modDefensa;
    copia.modArmadura = origen.modArmadura;
    copia.modDanioPorcentaje = origen.modDanioPorcentaje;
    copia.modTSReflejos = origen.modTSReflejos;
    copia.modTSFortaleza = origen.modTSFortaleza;
    copia.modTSMental = origen.modTSMental;
    copia.modResFuego = origen.modResFuego;
    copia.modResHielo = origen.modResHielo;
    copia.modResRayo = origen.modResRayo;
    copia.modResAcido = origen.modResAcido;
    copia.modResArcano = origen.modResArcano;
    copia.modResNecro = origen.modResNecro;
    copia.modResDivino = origen.modResDivino;
    copia.modCritDado = origen.modCritDado;
    copia.modCritDanioPorcentaje = origen.modCritDanioPorcentaje;
    copia.stacksSangrado = origen.stacksSangrado;
    copia.stacksArdiendo = origen.stacksArdiendo;
    copia.stacksCongelado = origen.stacksCongelado;
    copia.stacksAcido = origen.stacksAcido;
    copia.stacksAturdido = origen.stacksAturdido;
    copia.reduccionAPPorTurno = origen.reduccionAPPorTurno;
    copia.reduccionResistencias = origen.reduccionResistencias;
    copia.stacksCondenado = origen.stacksCondenado;
    copia.ignorarArmaduraPlano = origen.ignorarArmaduraPlano;
    copia.roboVidaPorcentaje = origen.roboVidaPorcentaje;
    copia.empujeCasillas = origen.empujeCasillas;
    copia.jalonCasillas = origen.jalonCasillas;
    debuffsImpactoArma.Add(copia);
  }
}


public float velocidadMovimiento = 2.8f; 
public bool movimientoEnCurso = false;
  // Casilla origen al comenzar el movimiento; se limpia Presente solo una vez
  private Casilla casillaOrigenEnMovimiento;
  private bool bonusAcercamientoValentiaAplicadoTurno;

  void OnEnable()
  {
    ConfigurarSombraImagenUnidad();
    AjustesAudio.VolumenSfxCambiado += OnVolumenSfxCambiado;
  }

  private void ConfigurarSombraImagenUnidad()
  {
    if (uImage == null)
    {
      return;
    }

    Shadow sombraImagen = null;
    Shadow[] efectosSombra = uImage.GetComponents<Shadow>();
    foreach (Shadow efecto in efectosSombra)
    {
      if (efecto != null && efecto.GetType() == typeof(Shadow))
      {
        sombraImagen = efecto;
        break;
      }
    }

    if (sombraImagen == null)
    {
      sombraImagen = uImage.gameObject.AddComponent<Shadow>();
    }

    sombraImagen.effectColor = new Color(0f, 0f, 0f, 0.85882354f);
    sombraImagen.effectDistance = new Vector2(0.157f, 0.33f);
    sombraImagen.useGraphicAlpha = true;
  }

  void OnDisable()
  {
    if (visualSilueta != null) visualSilueta.Marcar(MarcadorSiluetaUnidad.Seleccion.Ninguna);
    AjustesAudio.VolumenSfxCambiado -= OnVolumenSfxCambiado;
  }

  void Start()
  {
    if (bGrande && CasillaPosicion != null)
    {
      if (OcuparCasillas(CasillaPosicion))
      {
        transform.position = ObtenerPosicionVisual(CasillaPosicion);
      }
      else
      {
        UnityEngine.Debug.LogError("La unidad grande " + uNombre + " no tiene una huella 2x2 valida desde " + CasillaPosicion.name + ".");
      }
    }

    audioSource = GetComponent<AudioSource>();
    if (audioSource != null)
    {
      AjustesAudio.RegistrarAudioSource(audioSource);
      AjustesAudio.AplicarVolumenSfx(audioSource);
    }

    Invoke("AcomodarSortingLayer", 1.15f); //Para que el sprite quede bien en el orden de sorting layer
    if (unidadVoladora)
    {
      LevantarVuelo(true);
    }
       
    if(goSANGRE == null && !esEtereo && (TieneTag("Humanoide")|| TieneTag("Bestia") || TieneTag("Criatura")|| TieneTag("Animal")))
    {
      goSANGRE = BattleManager.Instance.contenedorPrefabs.SangrePrefab;
    }
      scTextoArmaduraFlash = scUnidadCanvas.barraVida.GetChild(4).GetChild(0).gameObject.GetComponent<Alcambiarvalorflash>();
  } 

  private void OnVolumenSfxCambiado(float _)
  {
    audioSource = GetComponent<AudioSource>();
    if (audioSource != null)
    {
      AjustesAudio.AplicarVolumenSfx(audioSource);
    }
  }

  public bool NoSonidoAlMover;
  public void ReproducirSonidoMovimiento()
  {
    if (NoSonidoAlMover
      || BattleManager.Instance == null
      || BattleManager.Instance.contenedorPrefabs == null)
    {
      return;
    }

    AjustesAudio.ReproducirClipEnPunto(
      BattleManager.Instance.contenedorPrefabs.sonidoMovimientoLigero,
      transform.position);
  }

  private bool EstaFueraDeCombate()
  {
    return yaMurio || yaSeRetiro || HP_actual <= 0f || !gameObject.activeInHierarchy;
  }

  private bool PuedeResolverMovimientoPendiente()
  {
    return !EstaFueraDeCombate() && CasillaPosicion != null;
  }

  protected bool MovimientoForzadoEnCurso => movimientoForzadoPendiente; //Lo usa ClaseAlabardero para distinguir movimiento voluntario

  private Casilla ObtenerCasillaReferenciaMovimientoForzado()
  {
    return movimientoForzadoPendiente && CasillaForzadoaMover != null
      ? CasillaForzadoaMover
      : CasillaPosicion;
  }

  private void CancelarMovimientoPendiente()
  {
    movimientoEnCurso = false;
    movimientoForzadoPendiente = false;
    forzarSiguienteMovimientoForzadoInmediato = false;
    CasillaDeseadaMov = null;
    CasillaForzadoaMover = null;
    casillaOrigenEnMovimiento = null;

    // La casilla de origen queda con Presente = null apenas arranca el movimiento (ver FixedUpdate).
    // Si el movimiento se cancela antes de llegar a destino, hay que revincular la unidad a la
    // casilla que sigue ocupando; si no, queda viva y visible pero fuera del roster/cola de turnos
    // y sin poder ser targeteada, porque todo eso se deriva de Casilla.Presente.
    if (CasillaPosicion != null)
    {
      if (OcuparCasillas(CasillaPosicion) && !EstaFueraDeCombate())
      {
        transform.position = ObtenerPosicionVisual(CasillaPosicion);
      }
    }

    if (poseController != null)
    {
      poseController.OnStopMove();
    }
  }

  public bool IntentarProgramarMovimientoForzado(Casilla destino)
  {
    Casilla casillaOrigen = ObtenerCasillaReferenciaMovimientoForzado();
    if (EstaFueraDeCombate() || casillaOrigen == null || casillaOrigen.ladoGO == null || destino == null)
    {
      return false;
    }

    if (!PuedeOcuparCasilla(destino))
    {
      return false;
    }

    if (destino == casillaOrigen || destino == CasillaPosicion || destino == CasillaForzadoaMover)
    {
      return false;
    }

    CasillaForzadoaMover = destino;
    CasillaDeseadaMov = null;
    movimientoForzadoPendiente = true;
    return true;
  }

    private void FixedUpdate()
  {
    if (!PuedeResolverMovimientoPendiente())
    {
      if (movimientoEnCurso || movimientoForzadoPendiente || CasillaDeseadaMov != null || CasillaForzadoaMover != null || forzarSiguienteMovimientoForzadoInmediato)
      {
        CancelarMovimientoPendiente();
      }
      return;
    }

    if (CasillaDeseadaMov != null)
    {
      if (estado_inmovil > 0)
      {
        CancelarMovimientoPendiente();
        return;
      }

      if ((CasillaPosicion != CasillaDeseadaMov) && (scBattleManager.unidadActiva == this))
      {
        if (!PuedeOcuparCasilla(CasillaDeseadaMov))
        {
          CancelarMovimientoPendiente();
          return;
        }

        if (!movimientoEnCurso)
        {
          if (poseController != null) { poseController.OnStartMove(); }

          ReproducirSonidoMovimiento();

          // Guardar casilla origen y limpiar Presente una sola vez
          casillaOrigenEnMovimiento = CasillaPosicion;
          LiberarCasillasOcupadas(true);
        }
        movimientoEnCurso = true;
        // Avanza sin sobrepasar la casilla para evitar oscilaciones alrededor del destino
        Vector3 posicionDestino = ObtenerPosicionVisual(CasillaDeseadaMov);
        Vector3 nuevaPosicion = Vector3.MoveTowards(transform.position, posicionDestino, velocidadMovimiento * Time.fixedDeltaTime);

        // Establece la nueva posición
        transform.position = nuevaPosicion;

        // Comprueba si el objeto ha llegado a la casilla deseada
        if (Vector3.Distance(transform.position, posicionDestino) < 0.045f)
        {
          Casilla destinoMovimiento = CasillaDeseadaMov;
          if (destinoMovimiento == null || EstaFueraDeCombate())
          {
            CancelarMovimientoPendiente();
            return;
          }

          LlegoACasilla(destinoMovimiento);
          if (EstaFueraDeCombate())
          {
            CancelarMovimientoPendiente();
            return;
          }

          CasillaPosicion = destinoMovimiento;
          if (CasillaDeseadaMov == destinoMovimiento) CasillaDeseadaMov = null;
          scBattleManager?.SincronizarHabilidadEscapar(this);
          CasillaPosicion.NuevoObjetoPresenteEnCasilla(gameObject);
          scBattleManager?.AplicarTamanioUnidadBatalla(this);
          if (EstaFueraDeCombate() || CasillaPosicion == null)
          {
            CancelarMovimientoPendiente();
            return;
          }
          scBattleManager?.ActualizarCasillasMelee();
          scBattleManager.CalcularCasillasAMovimiento();
          ChequearSeMovio();
          movimientoEnCurso = false;
          casillaOrigenEnMovimiento = null;
          if (poseController != null) { poseController.OnStopMove(); }

        }
      }
    }

    if (CasillaForzadoaMover != null)
    {
      bool puedeMoverForzadoAhora = (scBattleManager.unidadActiva != this) || forzarSiguienteMovimientoForzadoInmediato;
      if ((CasillaPosicion != CasillaForzadoaMover) && puedeMoverForzadoAhora)
      {
        if (!PuedeOcuparCasilla(CasillaForzadoaMover))
        {
          CancelarMovimientoPendiente();
          return;
        }

        movimientoForzadoPendiente = true;
        if (!movimientoEnCurso)
        {
          if (poseController != null) { poseController.OnStartMove(); }
          // Guardar casilla origen y limpiar Presente una sola vez
          casillaOrigenEnMovimiento = CasillaPosicion;
          LiberarCasillasOcupadas(true);
        }
        movimientoEnCurso = true;
        // Avanza sin sobrepasar la casilla para evitar oscilaciones alrededor del destino
        Vector3 posicionDestinoForzada = ObtenerPosicionVisual(CasillaForzadoaMover);
        Vector3 nuevaPosicion = Vector3.MoveTowards(transform.position, posicionDestinoForzada, velocidadMovimiento * Time.fixedDeltaTime);

        // Establece la nueva posición
        transform.position = nuevaPosicion;

        // Comprueba si el objeto ha llegado a la casilla deseada
        if (Vector3.Distance(transform.position, posicionDestinoForzada) < 0.035f)
        {
          // Llegó a casilla forzada
          Casilla destinoMovimientoForzado = CasillaForzadoaMover;
          if (destinoMovimientoForzado == null || EstaFueraDeCombate())
          {
            CancelarMovimientoPendiente();
            return;
          }

          LlegoACasilla(destinoMovimientoForzado);
          if (EstaFueraDeCombate())
          {
            CancelarMovimientoPendiente();
            return;
          }

          CasillaPosicion = destinoMovimientoForzado;
          scBattleManager?.SincronizarHabilidadEscapar(this);
          CasillaPosicion.NuevoObjetoPresenteEnCasilla(gameObject);
          scBattleManager?.AplicarTamanioUnidadBatalla(this);
          if (EstaFueraDeCombate() || CasillaPosicion == null)
          {
            CancelarMovimientoPendiente();
            return;
          }
          scBattleManager?.ActualizarCasillasMelee();
          scBattleManager.CalcularCasillasAMovimiento();
          ChequearSeMovio();
          CasillaForzadoaMover = null;
          CasillaDeseadaMov = null;
          movimientoForzadoPendiente = false;
          forzarSiguienteMovimientoForzadoInmediato = false;
          movimientoEnCurso = false;
          casillaOrigenEnMovimiento = null;
          if (poseController != null) { poseController.OnStopMove(); }
        }
      }

    }
    else if (movimientoForzadoPendiente)
    {
      // Antes solo apagaba estas dos banderas, dejando casillaOrigenEnMovimiento (y su
      // Presente ya en null) colgado. Pasa por la limpieza completa para no dejar la
      // unidad desincronizada de su casilla.
      CancelarMovimientoPendiente();
    }


  }

public void TirarIniciativa()
{
  iniciativa_actual = UnityEngine.Random.Range(1,21) + mod_iniciativa + EquipoEfectos.BonusIniciativa(this);

}
private void BattleManager_OnRondaNueva(object sender, EventArgs empty)
{
 
   if(gameObject.GetComponent<RetrasarTurno>() != null)
   {
      gameObject.GetComponent<RetrasarTurno>().yaRetraso = false;
   }
   
}
  public virtual void ComienzoBatallaEnemigo()
  {
   


    //--Cada enemigo que lo necesite deberá heredar de Unidad

  }
  void LlegoACasilla(Casilla cas) //Método que se llama cada vez que una unidad llega a una casilla, se puede sobreescribir en las subclases
  {
    if (cas != null)
    {

      //Si tiene el buff Escudo de Fe y se mueve a casilla sin la "trampa" escudo de fe, remueve el buff
      if (cas.GetComponent<TrampaEscudoFe>() == null)
      {
        foreach (Buff buff in gameObject.GetComponents<Buff>())
        {
          if (buff.buffNombre == "Escudado por Fe")
          {
            buff.RemoverBuff(this);
          }
        }
      }

      transform.position = ObtenerPosicionVisual(cas);
    }

    BattleManager.Instance.ActualizarCasillasMelee();
    cas.ActualizarSenialadores();
}

  public async void ArrancaTurnoEstaUnidad()
  {
    if (TurnoInterrumpidoPorDerribo) { return; }

    Invoke("AcomodarSortingLayer", 1.15f); //Para que el sprite quede bien en el orden de sorting layer
    bonusAcercamientoValentiaAplicadoTurno = false;

    if (gameObject.GetComponent<RetrasarTurno>() != null)
    {
      EscribirCabeceraTurnoEnLog();

      bool unidadEncarnadaEnTurno = TieneBuffNombre("Encarnado");

      if (gameObject.GetComponent<RetrasarTurno>().yaRetraso == false)
      {//Aplica los efectos de turno nuevo solo cuando no retrasí el turno, ya que si retrasa su turno y le vuelve a tocar despues, se aplicaria todo 2 veces.

        if (GetComponent<IAUnidad>() == null) { ReproducirAnimacionTurnoNuevo(); } //Las unidades no IA, tienen esa pequeña animación

        BattleManager.Instance.ReducirDuracionTrampasDeUnidad(this);

        //-------------------------------Defensa_AtaquesRepetidosRonda
        Defensa_AtaquesRepetidosRonda = 0;
        //---
        //-------------------------------Restaura AP segun maximo actual y modificadores temporales
        AccionP_actual = mod_maxAccionP;
        AccionP_actual += estado_APModificador;

        BattleManager.Instance.scUIContadorAP.ActualizarAPCirculos();


        //Estados -----------------
        estado_APModificador = 0;


        //Ardiendo
        if (estado_ardiendo > 0 && !TieneTag("Etereo"))
        {
          Estados.Efecto_Ardiendo(this);
          if (await EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(DelayResolucionEfectoDaninoInicioTurnoMs)) { return; }
        }

        //Congelado
        if (estado_congelado > 0) { Estados.Efecto_Congelado(this); }

        //Aturdido
        if (estado_aturdido > 0) { Estados.Efecto_Aturdido(this); }

        //Inmovil
        if (estado_inmovil > 0) { Estados.Efecto_Inmovil(this); }

        //Sangrado
        if (estado_sangrado > 0 && !TieneTag("Etereo") && !TieneTag("Nomuerto"))
        {
          Estados.Efecto_Sangrado(this);
          if (await EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(DelayResolucionEfectoDaninoInicioTurnoMs)) { return; }
        }

        //Veneno
        if (estado_veneno > 0 && !TieneTag("Etereo") && !TieneTag("Nomuerto"))
        {
          Estados.Efecto_Veneno(this);
          if (await EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(DelayResolucionEfectoDaninoInicioTurnoMs)) { return; }
        }

        if (TurnoInterrumpidoPorDerribo) { return; }

        //Volando
        if (unidadVoladora)
        {
          LevantarVuelo();
        }

        //Invulnerable
        if (estado_invulnerable > 0)
        {
          estado_invulnerable--;
        }

        //Regenera vida
        if (estado_regeneravida > 0) { Estados.Efecto_RegeneraVida(this); }

        //Condenado
        if (estado_Condenado > 0)
        {
          Estados.Efecto_Condenado(this);
          if (await EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(DelayResolucionEfectoDaninoInicioTurnoMs)) { return; }
        }
        else
        {
          estado_CondenadoTurnosSeguidos = 0;
        }

        //Regenera Armadura
        if (estado_regeneraarmadura > 0) { Estados.Efecto_RegeneraArmadura(this); }
        EquipoEfectos.AlInicioTurno(this); //Equipo procedural: regeneraciones, auras y efectos de inicio de turno

        //Ejecuta efectos custom de Buffs al inicio del turno
        ActivarEfectosCustomBuffsInicioTurno();
        if (AbortarArranqueSiUnidadNoPuedeActuar()) { return; }
        unidadEncarnadaEnTurno = TieneBuffNombre("Encarnado");
        if (unidadEncarnadaEnTurno)
        {
          NotificarUnidadEncarnadaEnTurno();
        }

        //Exclusivo Clase
        ActualizarClaseComienzoTurno();//va antes
        if (AbortarArranqueSiUnidadNoPuedeActuar()) { return; }

        //Buff / Debuff
        //ReducirDuracionBuffs();


        //Consumibles
        ChequearTieneConsumibles();

        //Cooldowns
        ReducirCooldowns();

        //Cargar habilidades
        ResolverCargarHabilidades();
        if (AbortarArranqueSiUnidadNoPuedeActuar()) { return; }

        //Remover Reacciones no permanentes
        RemoverReacciones();

        //Reduce duracion marcas
        ReducirDuracionMarcas();

        //Chequear Trampas Persistentes en su casilla
        Invoke("ChequearTrampaPersistenteenCasilla", 0.1f); //Se invoca con un delay para que se aplique después de los efectos de inicio de turno
        if (TieneTrampaPersistenteActivaEnCasilla())
        {
          if (await EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(DelayResolucionTrampaPersistenteInicioTurnoMs)) { return; }
        }

        //Activar resaltar lado
        Invoke("ResaltarLado", 0.1f);

        //Señaladores direcciones
        CasillaPosicion.ActualizarSenialadores();

      }
      else if (unidadEncarnadaEnTurno)
      {
        NotificarUnidadEncarnadaEnTurno();
      }

      //Si es IA, se manda a comenzar su turno.
      if (GetComponent<IAUnidad>() != null)
      {
        if (AbortarArranqueSiUnidadNoPuedeActuar()) { return; }
        GetComponent<IAUnidad>().RealizarTurnoIA();

      
      }
      else 
      {
        
      }
    }

  }

  private async Task<bool> EsperarYAbortarSiUnidadNoPuedeActuarPorInicioTurnoAsync(int delayMs)
  {
    await BattleManager.DelayCombateAsync(delayMs);
    return AbortarArranqueSiUnidadNoPuedeActuar();
  }

  private bool AbortarArranqueSiUnidadNoPuedeActuar()
  {
    BattleManager battleManager = BattleManager.Instance;
    if (battleManager == null)
    {
      return true;
    }

    if (battleManager.unidadActiva != this)
    {
      return true;
    }

    if (TurnoInterrumpidoPorDerribo) { return true; }

    if (gameObject.activeInHierarchy && HP_actual > 0)
    {
      return false;
    }

    battleManager.TerminarTurno();
    return true;
  }

  private bool TieneTrampaPersistenteActivaEnCasilla()
  {
    if (CasillaPosicion == null)
    {
      return false;
    }

    Trampa[] trampas = CasillaPosicion.transform.GetComponentsInChildren<Trampa>();
    foreach (Trampa trampa in trampas)
    {
      if (trampa == null || !trampa.esPersistente)
      {
        continue;
      }

      if (inmunidad_Trampas && !trampa.esTrampaFavorable)
      {
        continue;
      }

      return true;
    }

    return false;
  }

  private void EscribirCabeceraTurnoEnLog()
  {
    if (scBattleManager == null || CasillaPosicion == null)
    {
      return;
    }

    string nombreTurno = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
    bool esEnemigo = CasillaPosicion.lado == 1;
    string etiquetaTurno = TRADU.i != null
      ? TRADU.i.Traducir(esEnemigo ? "Turno Enemigo" : "Turno Aliado")
      : (esEnemigo ? "Turno Enemigo" : "Turno Aliado");
    string color = esEnemigo ? "#db3315" : "#3b75e0";

    scBattleManager.EscribirLog($"<size=130%><color={color}>=== {etiquetaTurno}: {nombreTurno} ===</color></size>");
  }

  private void NotificarUnidadEncarnadaEnTurno()
  {
    string estadoEncarnado = TRADU.i != null ? TRADU.i.Traducir("Encarnado") : "Encarnado";
    GenerarTextoFlotante(estadoEncarnado, new Color(0.85f, 0.45f, 1f));

    if (scBattleManager == null)
    {
      return;
    }

    string nombreUnidad = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
    string mensaje = TRADU.i != null
      ? TRADU.i.Traducir(" está encarnado y no puede actuar este turno.")
      : " está encarnado y no puede actuar este turno.";
    scBattleManager.EscribirLog(CombatLogFormatter.EventoEstado(nombreUnidad + mensaje));
  }

  void ResaltarLado()
  {
        CasillaPosicion.ladoGO.GetComponent<LadoManager>().ResaltarLadoActivo();
  }

  void ChequearTrampaPersistenteenCasilla()  //0 referencias porque se Invoka--Chequear si hay trampas persistentes en la casilla, y aplicar sus efectos al arrancar el turno de la unidad
  {
       // Obtener todos los componentes Trampa en la casilla actual 
        Trampa[] trampas = CasillaPosicion.transform.GetComponentsInChildren<Trampa>();
        foreach (Trampa trmp in trampas)
        {
            // Si la trampa es persistente, aplicar sus efectos
            if (trmp.esPersistente)
            {
              if (!(inmunidad_Trampas && !trmp.esTrampaFavorable))
              {
                trmp.AplicarEfectosTrampa(this);
              }
            }

        }

  }

 void RemoverReacciones()
{
  foreach(Reaccion reaccion in gameObject.GetComponents<Reaccion>())
  {
    if(!reaccion.permanente)
    {
      Destroy(reaccion);
    }

  }
}
void ReducirDuracionMarcas()
{
   Marca[] marcas = gameObject.GetComponents<Marca>();

        foreach (Marca marca in marcas)
        {
            marca.duracion--;

            if (marca.duracion == 0) // no se chequea < 1, porque los buffs eternos arrancan en -1 duracion
            {
               Destroy(marca);
            }
        }

}
void ReducirDuracionBuffs()
{
  Buff[] buffs = gameObject.GetComponents<Buff>();

        foreach (Buff buff in buffs)
        { 
            if (buff.omitirSiguienteReduccionDuracion)
            {
                buff.omitirSiguienteReduccionDuracion = false;
                continue;
            }
            buff.DuracionBuffRondas--;

            if (buff.DuracionBuffRondas == 0) // no se chequea < 1, porque los buffs eternos arrancan en -1 duracion
            {
                buff.RemoverBuff(this); 
            }
        }

     ChequearHayBarricadaAdelante();
}

// Llama los efectos custom de buffs al inicio del turno
void ActivarEfectosCustomBuffsInicioTurno()
{
  Buff[] buffs = gameObject.GetComponents<Buff>();
  foreach (Buff buff in buffs)
  {
    buff.activarCustomEffectInicioTurno();
  }
}
  void ReducirCooldowns()
  {
    BattleManager batalla = BattleManager.Instance;
    // Covers summons or late activation even when they did not enter via the current roster scan.
    batalla?.InicializarRecargasDeUnidad(this);
    foreach (Habilidad hab in gameObject.GetComponents<Habilidad>())
    {
      if (batalla?.ConservarRecargaEnPrimerTurno(hab, hab.cooldownActual) != true
          && hab.cooldownActual > 0) { hab.cooldownActual--; }


    }
    foreach (IAHabilidad hab in gameObject.GetComponents<IAHabilidad>())
    {
      if (batalla?.ConservarRecargaEnPrimerTurno(hab, hab.hActualCooldown) != true
          && hab.hActualCooldown > 0) { hab.hActualCooldown--; }


    }

  }

  public List<Unidad> ObtenerTodosEnemigos()
  { 
    List<Unidad> lEnemigos = new List<Unidad>();
    foreach (Unidad u in scBattleManager.lUnidadesTotal)
    {
      if (u.CasillaPosicion.lado != CasillaPosicion.lado)
      {
        lEnemigos.Add(u);
      }
    }
    return lEnemigos;

  }
 void ChequearTieneConsumibles()
{
 
  if(ConsumibleA != null)
  {
    BattleManager.Instance.botonConsumibleA.SetActive(true);
    BattleManager.Instance.botonConsumibleA.transform.GetChild(0).gameObject.GetComponent<TextMeshProUGUI>().text = TRADU.i != null ? TRADU.i.Traducir(ConsumibleA.sNombreItem) : ConsumibleA.sNombreItem;
    BattleManager.Instance.botonConsumibleA.GetComponent<Image>().sprite = ConsumibleA.IconoVisible;
  }
  else
  {
    BattleManager.Instance.botonConsumibleA.SetActive(false);
  }

   if(ConsumibleB != null)
  {
    BattleManager.Instance.botonConsumibleB.SetActive(true);
    BattleManager.Instance.botonConsumibleB.transform.GetChild(0).gameObject.GetComponent<TextMeshProUGUI>().text = TRADU.i != null ? TRADU.i.Traducir(ConsumibleB.sNombreItem) : ConsumibleB.sNombreItem;
    BattleManager.Instance.botonConsumibleB.GetComponent<Image>().sprite = ConsumibleB.IconoVisible;
  }
  else
  {
    BattleManager.Instance.botonConsumibleB.SetActive(false);
  }

}
  public void TerminaTurnoEstaUnidad(bool fueManualConBotonTerminarTurno = false)
  {
    LlamarReacciones(5, this, false); //Reacciones al terminar turno

    ReducirDuracionBuffs(); //Se reduce duracion de buffs/debuffs al terminar el turno
    Estados.ConsumirTurnoSilenciado(this);

    AlTerminarTurnoClase(fueManualConBotonTerminarTurno); //Hook de clase (Alabardero: Posicion Firme, enfriamiento de Paso al Costado)

    if (!TurnoInterrumpidoPorDerribo) { ControlarSiEsDescanso(); }
    TurnoInterrumpidoPorDerribo = false;

    CasillaPosicion.DesactivarSenialadores();

}

void ControlarSiEsDescanso()
{
  //Controlar si es descanso
  //Descanso: si termina el turno con todos los AP, el próximo turno gana el buff Descansado (+1AP +3 Iniciativa)
  if(AccionP_actual >= mod_maxAccionP && gameObject.GetComponent<RetrasarTurno>().yaRetraso == false && estaCargando == null && !ChequearTieneReaccionesTipo(-1))
  {
    /////////////////////////////////////////////
    //BUFF ---- Así se aplica un buff/debuff
     Buff Descansado = new Buff();
     Descansado.buffNombre = "Descansado";
     Descansado.boolfDebufftBuff = true;
     Descansado.DuracionBuffRondas = 1;
     Descansado.suprimeTextoFlotante = true;
     Descansado.cantIniciativa += 3;
     Descansado.cantAPMax += 1;
     Descansado.AplicarBuff(this);
     // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
     Buff buffComponent = ComponentCopier.CopyComponent(Descansado, gameObject);

     string nombreUnidad = NombreUnidadParaLog(this);
     bool enIngles = IdiomaInglesActivo();
     bool enChino = IdiomaChinoActivo();
     string motivoDescanso = enIngles
       ? nombreUnidad + " ends turn without spending AP"
       : enChino
         ? nombreUnidad + "结束回合时未消耗行动点"
         : IdiomaPortuguesActivo() ? nombreUnidad + " termina o turno sem gastar PA" : nombreUnidad + " termina el turno sin gastar PA";
     SumarValentia(2, motivoDescanso);
  }

}

private void ResolverCargarHabilidades()
{
  if(estaCargando != null)
  {
   
    if( AccionP_actual < valorCargando) //Si todavía no le alcanzan los AP carga 1 turno mas
    {
       valorCargando -= (int)AccionP_actual;


       scBattleManager.EscribirLog(CombatLogFormatter.EventoEstado(uNombre+TRADU.i.Traducir(" sigue canalizando.")));

       BattleManager.Instance.TerminarTurno();

       
       
    }
    else //Si le alcanzan los AP
    {
      ActivarHabilidadCargada();
      
      //estaCargando = null;
    
       
     

    }


  }
  else
  {
  

  }


}
private void ActivarHabilidadCargada()
{
  Transform BotoneraHabilidades = BattleManager.Instance.scUIBotonesHab.transform;

 
  foreach (Transform botonHab in BotoneraHabilidades)
  {
   
      if(botonHab.GetComponent<BotonHabilidad>().HabilidadRepresentada == estaCargando)
      {
        botonHab.GetComponent<BotonHabilidad>().HabilidadRepresentada.cooldownActual = 0;
        botonHab.GetComponent<BotonHabilidad>().ActivarHabilidad(true);
        
      }   
  }

 


}


private void OnDestroy() 
{
    if (scBattleManager != null)
    {
      scBattleManager.OnRondaNueva -= BattleManager_OnRondaNueva;
      scBattleManager.RemoverUnidadDeOrdenTurno(this);
    }
}
public virtual void PerderEscondido()
{
  estaEscondido = 0;
  scBattleManager.EscribirLog(CombatLogFormatter.EventoEstado(uNombre + TRADU.i.Traducir(" ya no está escondido.")));
  SincronizarVisualEscondido();
}
public virtual void GanarEscondido(int n) // n es Tier de Escondido, 1 se va al recibir daño u atacar, 2 no se va al recibir daño ni atacar
{
  estaEscondido = n;
  scBattleManager.EscribirLog(CombatLogFormatter.EventoEstado(uNombre + TRADU.i.Traducir(" está escondido.")));
  SincronizarVisualEscondido();
}
public int ObtenerEstaEscondido() // nes Tier de Escondido, 1 se va al recibir daño u atacar, 2 no se va al recibir daño ni atacar
{
  return estaEscondido;
  //aca agregar tratamientos de vfx de esconderse etc.
}

public bool EsEnemigoParaJugador()
{
  return CasillaPosicion != null && CasillaPosicion.lado == 1;
}

public bool EstaOcultoVisualmenteParaJugador()
{
  return estaEscondido > 0 && EsEnemigoParaJugador();
}

private bool DebeSuprimirTextoFlotantePorEscondidoIA()
{
  return ObtenerEstaEscondido() > 0 && GetComponent<IAUnidad>() != null;
}

public void SincronizarVisualEscondido()
{
  bool debeOcultarTotal = EstaOcultoVisualmenteParaJugador();
  if (ultimoEstadoVisualEscondido == estaEscondido
    && ultimoOcultamientoTotalPorEscondido == debeOcultarTotal)
  {
    return;
  }

  ultimoEstadoVisualEscondido = estaEscondido;
  ultimoOcultamientoTotalPorEscondido = debeOcultarTotal;
  if (visualSilueta != null) visualSilueta.Refrescar();

  if (debeOcultarTotal)
  {
    AplicarOcultamientoVisualTotalPorEscondido();
  }
  else
  {
    RestaurarOcultamientoVisualTotalPorEscondido();
  }

  RefrescarVistaTacticaCasillasPorEscondido();
}

// Si la vista táctica está abierta, sus retratos deben aparecer/desaparecer al esconderse o revelarse.
private void RefrescarVistaTacticaCasillasPorEscondido()
{
  BattleManager battleManager = BattleManager.Instance;
  if (battleManager == null || !battleManager.VistaTacticaActiva || battleManager.lCasillasTotal == null)
  {
    return;
  }

  foreach (Casilla casilla in battleManager.lCasillasTotal)
  {
    if (casilla != null && casilla.Presente == gameObject)
    {
      casilla.ActualizarVistaTactica(true);
    }
  }
}

private void AplicarOcultamientoVisualTotalPorEscondido()
{
  if (scUnidadCanvas != null && scUnidadCanvas.unidadCanvas != null && scUnidadCanvas.unidadCanvas.activeSelf)
  {
    scUnidadCanvas.unidadCanvas.SetActive(false);
    unidadCanvasOcultadoPorEscondido = true;
  }

  if ((scUnidadCanvas == null || scUnidadCanvas.unidadCanvas == null) && uImage != null && uImage.enabled)
  {
    uImage.enabled = false;
    imagenOcultadaPorEscondido = true;
  }

  if (renderersOcultosPorEscondido.Count == 0)
  {
    foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
    {
      if (renderer == null || !renderer.enabled)
      {
        continue;
      }

      renderer.enabled = false;
      renderersOcultosPorEscondido.Add(renderer);
    }
  }

  Marcar(0);

  BattleManager battleManager = BattleManager.Instance;
  if (battleManager != null
    && battleManager.scUIInfoChar != null
    && battleManager.scUIInfoChar.unidadMostrada == this)
  {
    battleManager.scUIInfoChar.RefrescarSegunEstadoActual();
  }
}

private void RestaurarOcultamientoVisualTotalPorEscondido()
{
  if (unidadCanvasOcultadoPorEscondido && scUnidadCanvas != null && scUnidadCanvas.unidadCanvas != null)
  {
    scUnidadCanvas.unidadCanvas.SetActive(true);
  }
  unidadCanvasOcultadoPorEscondido = false;

  if (imagenOcultadaPorEscondido && uImage != null)
  {
    uImage.enabled = true;
  }
  imagenOcultadaPorEscondido = false;

  if (renderersOcultosPorEscondido.Count > 0)
  {
    foreach (Renderer renderer in renderersOcultosPorEscondido)
    {
      if (renderer != null)
      {
        renderer.enabled = true;
      }
    }

    renderersOcultosPorEscondido.Clear();
  }
}

public virtual void OcasionoDanioaEnemigo(Unidad victima, int tipoDanio, bool esCritico, float danio)
{
  //---
  LlamarReacciones(4, victima, false, tipoDanio, danio);

  if (esCritico && danio > 0f)
  {
    string nombreAtacante = NombreUnidadParaLog(this);
    string nombreVictima = NombreUnidadParaLog(victima);
    bool enIngles = IdiomaInglesActivo();
    bool enChino = IdiomaChinoActivo();
    string motivoCritico = enIngles
      ? nombreAtacante + " lands a critical hit on " + nombreVictima
      : enChino
        ? nombreAtacante + "对" + nombreVictima + "打出了一次暴击"
        : IdiomaPortuguesActivo() ? nombreAtacante + " acerta um golpe crítico em " + nombreVictima : nombreAtacante + " asesta un golpe crítico a " + nombreVictima;
    SumarValentia(1, motivoCritico);
  }

  
}

  public virtual void RemoverBuffNombre(string nombreBuff)
  {
    Buff[] buffs = this.GetComponents<Buff>();
    // Recorre cada buff y realiza una acción
    foreach (Buff buff in buffs)
    {
      if (buff != null && !buff.RemocionAplicada && buff.buffNombre == nombreBuff)
      {
        buff.RemoverBuff(this);
      }
    }

  }

  public void NotificarAtaqueRecibido()
  {
    Unidad unidadRedirigida = ObtenerObjetivoRedirigidoSiCorresponde(null, this);
    if (unidadRedirigida != null && unidadRedirigida != this)
    {
      unidadRedirigida.NotificarAtaqueRecibido();
      return;
    }

    MostrarBarraVidaTemporalmente();
    equipoPrimerAtaqueRecibidoUsado = true; // efectos de equipo "primer ataque recibido del combate"

    Buff[] buffs = this.GetComponents<Buff>();
    foreach (Buff buff in buffs)
    {
      buff.activarCustomEffectAlRecibirAtaque();
    }
  }

  public int CantidadBuffNombre(string nombreBuff)
  {
    int cantidad = 0;
    Buff[] buffs = this.GetComponents<Buff>();
    foreach (Buff buff in buffs)
    {
      if (buff != null && !buff.RemocionAplicada && buff.buffNombre == nombreBuff)
      {
        cantidad++;
      }
    }
    return cantidad;
  }

  public void ForzarTopeBuffNombre(string nombreBuff, int maxStacks)
  {
    if (maxStacks < 0)
    {
      return;
    }

    List<Buff> encontrados = new List<Buff>();
    Buff[] buffs = this.GetComponents<Buff>();
    foreach (Buff buff in buffs)
    {
      if (buff != null && !buff.RemocionAplicada && buff.buffNombre == nombreBuff)
      {
        encontrados.Add(buff);
      }
    }

    for (int i = encontrados.Count - 1; i >= maxStacks; i--)
    {
      Buff exceso = encontrados[i];
      if (exceso == null)
      {
        continue;
      }

      exceso.suprimeTextoFlotante = true;
      exceso.suprimeLogCombate = true;
      exceso.RemoverBuff(this);
    }
  }

  public bool TieneBuffNombre(string nombreBuff)
  {
    Buff[] buffs = this.GetComponents<Buff>();
    // Recorre cada buff y realiza una acción
    foreach (Buff buff in buffs)
    {
      if (buff != null && !buff.RemocionAplicada && buff.buffNombre == nombreBuff)
      {
        return true;
      }
    }
    return false;
  }

  public Buff ObtenerBuffPorNombre(string nombreBuff)
  {
    Buff[] buffs = this.GetComponents<Buff>();
    for (int i = 0; i < buffs.Length; i++)
    {
      if (buffs[i] != null && !buffs[i].RemocionAplicada && buffs[i].buffNombre == nombreBuff)
      {
        return buffs[i];
      }
    }
    return null;
  }

  // Contrato de solo lectura para presentación: excluye la provocación histórica
  // que solo filtra los blancos hostiles sin imponer su centro de selección.
  private List<Buff> bufferProvocacionEstricta;
  public Unidad ObtenerFuenteProvocacionEnCurso() => ProvocacionObjetivo.BuscarCausante(this,
    bufferProvocacionEstricta ??= new List<Buff>());

  public Unidad ObtenerProvocadorVigente()
  {
    Unidad fuenteEstricta = ObtenerFuenteProvocacionEnCurso();
    if (fuenteEstricta != null) return fuenteEstricta;
    if (CasillaPosicion == null)
    {
      return null;
    }

    Buff[] buffs = GetComponents<Buff>();
    foreach (Buff buff in buffs)
    {
      if (buff == null || buff.RemocionAplicada || buff.exigeObjetivoProvocador || buff.buffNombre != BuffNombreProvocado)
      {
        continue;
      }

      Unidad provocador = buff.unidadOrigen;
      if (!EsProvocadorValido(provocador))
      {
        continue;
      }

      return provocador;
    }

    return null;
  }

  private bool EsProvocadorValido(Unidad provocador)
  {
    if (provocador == null || provocador == this || provocador.HP_actual <= 0)
    {
      return false;
    }

    if (provocador.CasillaPosicion == null || CasillaPosicion == null)
    {
      return false;
    }

    return provocador.CasillaPosicion.lado != CasillaPosicion.lado;
  }

  [Header("Sonidos")]
  public List<AudioClip> sonidosRecibirDanio = new List<AudioClip>();
  private const float MultiplicadorVolumenSonidoArmadura = 0.75f;
  private AudioSource audioSource;

  /// <summary>
  /// Reproduce un sonido aleatorio de la lista de sonidos de recibir daño.
  /// </summary>
  private int ultimoSonidoDanioIndex = -1;
  public async Task ReproducirSonidoRecibirDanio(int tipodanio)
  {
   
  // Reproduce un sonido específico según el tipo de daño antes del await
  if (BattleManager.Instance != null && BattleManager.Instance.contenedorPrefabs != null)
  {
     await BattleManager.DelayCombateAsync(20);
    AudioClip clip = null;
    switch (tipodanio)
    {
      case 1: // Cortante
        clip = BattleManager.Instance.contenedorPrefabs.sonidoCortante;
        break;
      case 2: // Perforante
        clip = BattleManager.Instance.contenedorPrefabs.sonidoPerforante;
        break;
      case 3: // Contundente
        clip = BattleManager.Instance.contenedorPrefabs.sonidoContundente;
        break;
      case 4: // Fuego
        clip = BattleManager.Instance.contenedorPrefabs.sonidoFuego;
        break;
      case 5: // Hielo
        clip = BattleManager.Instance.contenedorPrefabs.sonidoHielo;
        break;
      case 6: // Rayo
        clip = BattleManager.Instance.contenedorPrefabs.sonidoElectrico;
        break;
      case 7: // Ácido
        clip = BattleManager.Instance.contenedorPrefabs.sonidoAcido;
        break;
      case 8: // Arcano
        clip = BattleManager.Instance.contenedorPrefabs.sonidoArcano;
        break;
      case 9: // Necro
        clip = BattleManager.Instance.contenedorPrefabs.sonidoNecro;
        break;
      case 10: // Verdadero
        clip = BattleManager.Instance.contenedorPrefabs.sonidoVerdadero;
        break;
      case 11: // Divino
        clip = BattleManager.Instance.contenedorPrefabs.sonidoDivino;
        break;
    }
    if (clip != null)
    {
      AjustesAudio.ObtenerOAgregarAudioSource(gameObject, ref audioSource);
      AjustesAudio.AplicarVolumenSfx(audioSource);
      audioSource.PlayOneShot(clip);
    }
  }

    await BattleManager.DelayCombateAsync(450);
    bool vozNPC = AudioNPC.Dolor(this);
    if (sonidosRecibirDanio != null && sonidosRecibirDanio.Count > 0)
    {
      AjustesAudio.ObtenerOAgregarAudioSource(gameObject, ref audioSource);
      AjustesAudio.AplicarVolumenSfx(audioSource);
      int index;
      do
      {
        index = UnityEngine.Random.Range(0, sonidosRecibirDanio.Count);
      } while (sonidosRecibirDanio.Count > 1 && index == ultimoSonidoDanioIndex);

      ultimoSonidoDanioIndex = index;
      if (vozNPC) return;
      if (index < 3 && HP_actual > 0f && AudioClases.Evento(this, "Voz", .67f, .16f, index + 1)) return;
      if (this is ClaseCaballero && index < 3)
      {
        if (HP_actual > 0f) AudioCaballero.Voz(index);
      }
      else if (this is ClaseDuelista && index < 3 && HP_actual > 0f)
        AudioDuelista.Voz(index);
      else if (!(this is ClaseDuelista) || HP_actual > 0f)
        audioSource.PlayOneShot(sonidosRecibirDanio[index]);
    }
  }

  private void ReproducirSonidoArmadura()
  {
    if (BattleManager.Instance == null || BattleManager.Instance.contenedorPrefabs == null)
    {
      return;
    }

    AudioClip clip = BattleManager.Instance.contenedorPrefabs.sonidoArmadura;
    if (clip == null)
    {
      return;
    }

    if (audioSource == null)
    {
      AjustesAudio.ObtenerOAgregarAudioSource(gameObject, ref audioSource);
    }

    AjustesAudio.AplicarVolumenSfx(audioSource);
    audioSource.PlayOneShot(clip, MultiplicadorVolumenSonidoArmadura);
  }

  // Resistencia elemental general de la armadura (% sobre el daño ya reducido por la resistencia directa). Solo elementos 4-9 y 11.
  private float AplicarResistenciaElementalGeneral(float danio, int tipoDanio)
  {
    if (tipoDanio < 4 || tipoDanio > 11 || tipoDanio == 10)
    {
      return danio;
    }

    int pct = Mathf.Clamp((modsArmadura != null ? modsArmadura.fx.resElementalGeneralPct : 0) + EquipoEfectos.ResistenciaElementalPct(this, tipoDanio), 0, 100);
    if (pct <= 0)
    {
      return danio;
    }

    return Mathf.Max(0f, danio) * (1f - pct / 100f);
  }

  private int CalcularDanioBonusElemental(float Xddanio, int tipoDanio, out Color color, Unidad uCausante)
  {
    color = Color.white;
    if (Xddanio <= 0)
    {
      return 0;
    }

    int danio = SuerteCombate.TirarDanioUnity(uCausante, 1, (int)Xddanio);
    float danioFinal = 0f;

    switch (tipoDanio)
    {
      case 1: danioFinal = danio - mod_Armadura; color = Color.red; break; //Cortante
      case 2: danioFinal = danio - mod_Armadura; color = Color.red; break; //Perforante
      case 3: danioFinal = danio - mod_Armadura; color = Color.red; break; //Contundente
      case 4: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(1)); color = ColorDanioFuego; break; //Fuego
      case 5: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(2)); color = Color.cyan; break;//Hielo
      case 6: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(3)); color = Color.yellow; break; //Rayo
      case 7: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(4)); color = Color.green; break; //Acido
      case 8: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(5)); color = Color.blue; break; //Arcano
      case 9: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(6)); color = new Color(0.8f, 1f, 0.6f); break; //Necro
      case 10: danioFinal = danio; color = Color.white; break; //Verdadero
      case 11: danioFinal = AplicarResistenciaElementalDirecta(danio, ObtenerResistenciaA(7)); color = Color.yellow; break; //Divino
    }

    if (esEtereo && tipoDanio < 4)
    {
      danioFinal = danioFinal / 2;
    }

    danioFinal = AplicarResistenciaElementalGeneral(danioFinal, tipoDanio);

    if (danioFinal < 0) { danioFinal = 0; }
    return (int)danioFinal;
  }

  private string ObtenerTextoTipoDanioLog(int tipoDanio)
  {
    string colorHex;
    string tipoDanioBase;

    switch (tipoDanio)
    {
      case 1: colorHex = "#c5c5c5"; tipoDanioBase = "cortante"; break;
      case 2: colorHex = "#8a5b32"; tipoDanioBase = "perforante"; break;
      case 3: colorHex = "#c67f60"; tipoDanioBase = "contundente"; break;
      case 4: colorHex = "#FFA64D"; tipoDanioBase = "fuego"; break;
      case 5: colorHex = "#63c4b7"; tipoDanioBase = "hielo"; break;
      case 6: colorHex = "#7758df"; tipoDanioBase = "rayo"; break;
      case 7: colorHex = "#28b717"; tipoDanioBase = "\u00E1cido"; break;
      case 8: colorHex = "#1760b7"; tipoDanioBase = "arcano"; break;
      case 9: colorHex = "#8038b2"; tipoDanioBase = "necr\u00F3tico"; break;
      case 10: colorHex = "#d6c304"; tipoDanioBase = "verdadero"; break;
      case 11: colorHex = "#d6c304"; tipoDanioBase = "divino"; break;
      default: colorHex = "#ffffff"; tipoDanioBase = "da\u00F1o"; break;
    }

    string etiquetaBase = $"<color={colorHex}>{tipoDanioBase}</color>";
    if (TRADU.i == null)
    {
      return etiquetaBase;
    }

    // 1) Traduccion exacta de la etiqueta (incluye color), que es como estan varias claves en TRADU.
    string etiquetaTraducida = TRADU.i.Traducir(etiquetaBase);
    if (!string.Equals(etiquetaTraducida, etiquetaBase, StringComparison.Ordinal))
    {
      return etiquetaTraducida;
    }

    // 2) Fallback: traducir solo la palabra.
    string tipoDanioTraducido = TRADU.i.Traducir(tipoDanioBase);
    if (!string.Equals(tipoDanioTraducido, tipoDanioBase, StringComparison.Ordinal))
    {
      return $"<color={colorHex}>{tipoDanioTraducido}</color>";
    }

    // 3) Fallback final para EN si faltan claves de TRADU.
    if (TRADU.i.nIdioma == 2)
    {
      switch (tipoDanio)
      {
        case 1: tipoDanioTraducido = "slashing"; break;
        case 2: tipoDanioTraducido = "piercing"; break;
        case 3: tipoDanioTraducido = "bludgeoning"; break;
        case 4: tipoDanioTraducido = "fire"; break;
        case 5: tipoDanioTraducido = "ice"; break;
        case 6: tipoDanioTraducido = "lightning"; break;
        case 7: tipoDanioTraducido = "acid"; break;
        case 8: tipoDanioTraducido = "arcane"; break;
        case 9: tipoDanioTraducido = "necrotic"; break;
        case 10: tipoDanioTraducido = "true"; break;
        case 11: tipoDanioTraducido = "divine"; break;
        default: tipoDanioTraducido = "damage"; break;
      }

      return $"<color={colorHex}>{tipoDanioTraducido}</color>";
    }

    return etiquetaBase;
  }
  private static string FormatearNumeroLogDanio(float valor)
  {
    return Mathf.RoundToInt(valor).ToString();
  }

  private string ConstruirDetalleCalculoDanio(
    float danioBase,
    bool esCritico,
    bool usoArmadura,
    float armaduraEfectiva,
    int penetracionTotal,
    bool usoResistencia,
    float resistenciaAplicada,
    bool aplicoMitadEtereo,
    float danioBloqueadoPorBarrera,
    int bonusElemental,
    int reduccionCritAplicada,
    int reduccionGlobalAplicada,
    int danioFinal)
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    List<string> partes = new List<string>(10)
    {
      (esIngles ? "base " : "base ") + FormatearNumeroLogDanio(danioBase)
    };

    if (esCritico)
    {
      partes.Add(esIngles ? "crit" : "crit");
    }

    if (usoArmadura && (armaduraEfectiva > 0f || penetracionTotal > 0))
    {
      if (penetracionTotal > 0)
      {
        partes.Add("arm " + FormatearNumeroLogDanio(-armaduraEfectiva) + " (pen " + penetracionTotal + ")");
      }
      else
      {
        partes.Add("arm " + FormatearNumeroLogDanio(-armaduraEfectiva));
      }
    }

    if (usoResistencia && Mathf.Abs(resistenciaAplicada) > 0.01f)
    {
      partes.Add("res " + TextoPorcentajeResistenciaElemental(resistenciaAplicada, false));
    }

    if (aplicoMitadEtereo)
    {
      partes.Add(BitacoraTextos.T("etéreo x0.5", "ethereal x0.5", "etéreo x0.5", "虚体 x0.5"));
    }

    if (danioBloqueadoPorBarrera > 0.01f)
    {
      partes.Add((esIngles ? "bar " : "bar ") + FormatearNumeroLogDanio(danioBloqueadoPorBarrera));
    }

    if (reduccionCritAplicada > 0)
    {
      partes.Add("redCrit " + reduccionCritAplicada);
    }

    if (reduccionGlobalAplicada > 0)
    {
      partes.Add("red " + reduccionGlobalAplicada);
    }

    if (bonusElemental > 0)
    {
      partes.Add("+elem " + bonusElemental);
    }

    partes.Add((esIngles ? "final " : "final ") + danioFinal);
    return "[" + string.Join(" | ", partes) + "]";
  }

  private void EscribirLogDanioRecibido(string nombreLog, int danio, int tipoDanio, int bonusElemental = 0, bool esDanioElementalExtra = false, string detalleCalculo = null)
  {
    if (scBattleManager == null || danio <= 0)
    {
      return;
    }

    string tipoDanioTexto = ObtenerTextoTipoDanioLog(tipoDanio);
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esChino = IdiomaChinoActivo();
    string mensaje;

    if (esDanioElementalExtra)
    {
      mensaje = esIngles
        ? $"<color=#d92b08>{nombreLog} takes {danio} {tipoDanioTexto} extra damage.</color>"
        : esChino
          ? $"<color=#d92b08>{nombreLog} 受到 {danio} 点额外{tipoDanioTexto}伤害。</color>"
          : IdiomaPortuguesActivo() ? $"<color=#d92b08>{nombreLog} recebe {danio} de dano elemental extra {tipoDanioTexto}.</color>" : $"<color=#d92b08>{nombreLog} recibe {danio} de daño elemental extra {tipoDanioTexto}.</color>";
    }
    else if (esIngles)
    {
      string bonusLogEn = bonusElemental > 0 ? $" (+{bonusElemental} elemental bonus)" : string.Empty;
      mensaje = $"<color=#d92b08>{nombreLog} takes {danio} {tipoDanioTexto} damage{bonusLogEn}.</color>";
    }
    else if (esChino)
    {
      string bonusLogZh = bonusElemental > 0 ? $"（+{bonusElemental} 元素加成）" : string.Empty;
      mensaje = $"<color=#d92b08>{nombreLog} 受到 {danio} 点{tipoDanioTexto}伤害{bonusLogZh}。</color>";
    }
    else if (IdiomaPortuguesActivo())
    {
      string bonusLogPt = bonusElemental > 0 ? $" (+{bonusElemental} de bônus elemental)" : string.Empty;
      mensaje = $"<color=#d92b08>{nombreLog} recebe {danio} de dano {tipoDanioTexto}{bonusLogPt}.</color>";
    }
    else
    {
      string bonusLogEs = bonusElemental > 0 ? $" (+{bonusElemental} bonus elemental)" : string.Empty;
      mensaje = $"<color=#d92b08>{nombreLog} recibe {danio} de daño {tipoDanioTexto}{bonusLogEs}.</color>";
    }

    if (!string.IsNullOrWhiteSpace(detalleCalculo))
    {
      mensaje += $" <size=82%><color=#c9c9c9>{detalleCalculo}</color></size>";
    }

    scBattleManager.EscribirLog(CombatLogFormatter.EventoDanio(mensaje));
  }

  private static bool HaySpriteAssetCombateDisponible()
  {
    return BattleManager.Instance != null && BattleManager.Instance.SpriteAssetCombate != null;
  }

  private static string IconoDanioFlotante(int tipoDanio)
  {
    return TextoIconosCombate.FormatearIconoDanioInline(tipoDanio, HaySpriteAssetCombateDisponible());
  }

  private static string ConstruirBonusDanioFlotante(int bonus, int tipoDanio, Color color)
  {
    if (bonus <= 0)
    {
      return string.Empty;
    }

    string bonusHex = ColorUtility.ToHtmlStringRGB(color);
    return "<size=80%><color=#" + bonusHex + ">(" + bonus + IconoDanioFlotante(tipoDanio) + ")</color></size>";
  }

  private int daniosPendientesSinBonusElemental;
  public bool TieneBonusDanioElemental => bonusdam_acido > 0 || bonusdam_arcano > 0 || bonusdam_fuego > 0
    || bonusdam_hielo > 0 || bonusdam_necro > 0 || bonusdam_rayo > 0 || bonusdam_divino > 0;
  private int daniosPendientesSinFlashPantalla;
  private int daniosPendientesCondena;
  private int daniosPendientesReflejados;

  // Daño devuelto por una represalia de armadura. No dispara bonus de arma, nuevas represalias ni protección adaptativa (sin bucles).
  public void RecibirDanioReflejado(float danio, int tipoDanio, Unidad origen)
  {
    daniosPendientesReflejados++;
    RecibirDanioSinBonusElemental(danio, tipoDanio, false, origen);
  }

  public void RecibirDanioSinBonusElemental(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayEfectos = 0, bool ignoraArmadura = false)
  {
    daniosPendientesSinBonusElemental++;
    RecibirDanio(danio, tipoDanio, esCritico, uCausante, delayEfectos, ignoraArmadura);
  }

  public void RecibirDanioSinFlashPantalla(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayEfectos = 0, bool ignoraArmadura = false)
  {
    daniosPendientesSinFlashPantalla++;
    RecibirDanio(danio, tipoDanio, esCritico, uCausante, delayEfectos, ignoraArmadura);
  }

  public void RecibirDanioCondena(float danio, int delayEfectos = 0)
  {
    daniosPendientesCondena++;
    RecibirDanioSinFlashPantalla(danio, 10, false, null, delayEfectos);
  }

  private static string NombreCondenaTextoFlotante()
  {
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    return idioma switch
    {
      TRADU.IdiomaIngles => "Condemnation",
      TRADU.IdiomaPortugues => "Condenação",
      TRADU.IdiomaChinoSimplificado => "定罪",
      _ => "Condena"
    };
  }

  public async virtual void RecibirDanio(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayEfectos = 0, bool ignoraArmadura = false)
  {
    if (EstadoReliquia.DanioJuramentada(uCausante, this)) danio *= 1.15f;
    bool esDanioCondena = daniosPendientesCondena > 0;
    if (esDanioCondena)
    {
      daniosPendientesCondena--;
    }

    bool omitirFlashPantalla = daniosPendientesSinFlashPantalla > 0;
    if (omitirFlashPantalla)
    {
      daniosPendientesSinFlashPantalla--;
    }

    bool aplicarBonusElemental = daniosPendientesSinBonusElemental <= 0;
    if (!aplicarBonusElemental)
    {
      daniosPendientesSinBonusElemental--;
    }

    bool esDanioReflejado = daniosPendientesReflejados > 0; // represalia de armadura: no genera bonus de arma ni nuevas represalias
    if (esDanioReflejado)
    {
      daniosPendientesReflejados--;
    }

    ContextoGolpeArma ctxArma = ModificadoresArmaUnidad.CapturarContexto(uCausante); // antes de cualquier await
    ContextoHabilidadAtacante ctxHabilidad = ModificadoresArmaduraUnidad.CapturarContexto(uCausante); // tambien antes de cualquier await
    Task impactoProyectilPendiente = ArrowFlight.ObtenerImpactoPendienteAsync(uCausante, this);
    if (impactoProyectilPendiente != null)
    {
      await impactoProyectilPendiente;
      delayEfectos = 0;
    }
    else if (delayEfectos > 0)
    {
      await BattleManager.DelayCombateAsync(delayEfectos);
    }

    Unidad unidadRedirigida = ObtenerObjetivoRedirigidoSiCorresponde(uCausante, this);
    if (unidadRedirigida != null && unidadRedirigida != this)
    {
      if (esDanioCondena)
      {
        unidadRedirigida.RecibirDanioCondena(danio);
      }
      else if (aplicarBonusElemental)
      {
        if (omitirFlashPantalla)
        {
          unidadRedirigida.RecibirDanioSinFlashPantalla(danio, tipoDanio, esCritico, uCausante, 0, ignoraArmadura);
        }
        else
        {
          unidadRedirigida.RecibirDanio(danio, tipoDanio, esCritico, uCausante, 0, ignoraArmadura);
        }
      }
      else
      {
        unidadRedirigida.RecibirDanioSinBonusElemental(danio, tipoDanio, esCritico, uCausante, 0, ignoraArmadura);
      }
      return;
    }

    // Protección contra críticos (armadura): el crítico recibido pasa a ser un impacto normal (sin bonus ni efectos de crítico).
    bool soloBonusElemental = (inmunidad_Fuego && tipoDanio == 4) ||
        (this is IAUnidadEspectroBosque espectro && espectro.EsInvulnerableAFisico(tipoDanio));
    if (soloBonusElemental && estado_invulnerable == 0 &&
        (!aplicarBonusElemental || uCausante == null || !uCausante.TieneBonusDanioElemental))
    {
      if (HP_actual > 0) GenerarTextoFlotante(TRADU.i.Traducir("Invulnerable"), Color.gray, FloatingTextContext.Resist);
      return;
    }
    if (esCritico && modsArmadura != null && modsArmadura.IntentarAnularCritico())
    {
      esCritico = false;
    }

    if (!esDanioReflejado && !soloBonusElemental)
    {
      danio = ModificadoresArmaUnidad.AjustarDanioEntrante(ctxArma, uCausante, this, danio, tipoDanio, esCritico);
    }

    float danioFinal = 0;
    bool textoDanioMostrado = false;
    bool absorbioPorArmadura = false;
    bool usarPoseRecibirDanio = DebeUsarPoseRecibirDanioPorHabilidadEnemiga(uCausante);
    UnidadCombatFeedbackFx combatFeedbackFx = GetComponent<UnidadCombatFeedbackFx>();
    string nombreLog = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
    if (estado_invulnerable == 0)
    {
      if (estaEscondido == 1) //Si esta escondido "1" (el escondido 2 perdura igual) y recibe daño, pierde el "escondido"
      { PerderEscondido(); }

      if (!soloBonusElemental && estado_congelado > 0 && tipoDanio != 5) //Reduce estado congelado cada vez que es golpeado por daño no frío
      {
        estado_congelado--;
        if (tipoDanio == 4) { estado_congelado = 0; } //Si recibe daño fuego, remueve congelado.
      }

      if (estado_ardiendo > 0 && tipoDanio == 5) { estado_ardiendo = 0; } //Si recibe daño hielo y está ardiendo, remueve fuego.


      Color colorDanio = Color.white;
      float armaduraBaseContraAtaque = ObtenerArmaduraActual();
      int penetracionTotalContraAtaque = 0;
      if (uCausante != null)
      {
        int penetracionEquipo = Mathf.Max(0, uCausante.PenetracionTotalEquipo());
        int penetracionHabilidad = Mathf.Max(0, uCausante.penetracionArmaduraHabilidadActual);
        penetracionTotalContraAtaque = penetracionEquipo + penetracionHabilidad;
      }
      float armaduraEfectivaContraAtaque = armaduraBaseContraAtaque - penetracionTotalContraAtaque;
      if (armaduraEfectivaContraAtaque < 0f || ignoraArmadura)
      {
        armaduraEfectivaContraAtaque = 0f;
      }

      bool usoArmaduraMitigacion = false;
      bool usoResistenciaMitigacion = false;
      float resistenciaAplicada = 0f;
      bool aplicoMitadEtereo = false;
      int reduccionCritAplicada = 0;
      int reduccionGlobalAplicada = 0;

      int stacksSangradoCrit = 0;
      int stacksArdiendoCrit = 0;
      int stacksCongeladoCrit = 0;
      int stacksAcidoCrit = 0;
      bool aplicarAturdidoCrit = false;
      bool aplicarResReducidasCrit = false;
      bool aplicarAPModCrit = false;
      bool intentarCondenadoCrit = false;

      if (esCritico && !soloBonusElemental) //Al ser crítico el daño se aplican los efectos segun tipo de daño
      {

        switch (tipoDanio)
        {
          case 1:
            usoArmaduraMitigacion = true;
            danioFinal = danio - armaduraEfectivaContraAtaque;
            colorDanio = Color.red;
            stacksSangradoCrit = (int)(danio / 4);
            ReducirArmaduraPorGolpeProtegido(danioFinal);
            break; //Cortante
          case 2:
            danioFinal = danio;
            colorDanio = Color.red;
            ReducirArmaduraPorGolpeProtegido(danioFinal);
            break; //Perforante
          case 3:
            usoArmaduraMitigacion = true;
            danioFinal = danio - armaduraEfectivaContraAtaque;
            colorDanio = Color.red;
            aplicarAPModCrit = true;
            ReducirArmaduraPorGolpeProtegido(danioFinal);
            break; //Contundente
          case 4:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(1);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = ColorDanioFuego;
            stacksArdiendoCrit = (int)(danioFinal / 3);
            break; //Fuego
          case 5:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(2);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = Color.cyan;
            stacksCongeladoCrit = (int)(danioFinal / 4);
            break; //Hielo
          case 6:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(3);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = Color.yellow;
            aplicarAturdidoCrit = true;
            break; //Rayo
          case 7:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(4);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = Color.green;
            stacksAcidoCrit = (int)(danioFinal / 5);
            break; //Acido
          case 8:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(5);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = Color.blue;
            aplicarResReducidasCrit = true;
            break; //Arcano
          case 9:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(6);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = new Color(0.8f, 1f, 0.6f);
            if (UnityEngine.Random.Range(0, 100) < (danioFinal / 2))
            {
              danioFinal = mod_maxHP + 1;
            }
            break; //Necro
          case 10: danioFinal = danio; colorDanio = Color.white; break; //Verdadero
          case 11:
            usoResistenciaMitigacion = true;
            resistenciaAplicada = ObtenerResistenciaA(7);
            danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada);
            colorDanio = Color.yellow;
            intentarCondenadoCrit = true;
            break; //Divino
        }

      }
      else if (!soloBonusElemental)
      {
        switch (tipoDanio)
        {
          case 1: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanio = Color.red; ReducirArmaduraPorGolpeProtegido(danioFinal);  break; //Cortante
          case 2: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanio = Color.red; ReducirArmaduraPorGolpeProtegido(danioFinal);  break; //Perforante
          case 3: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanio = Color.red; ReducirArmaduraPorGolpeProtegido(danioFinal);  break; //Contundente
                                                                                                      //Los 3 primeros tipos de daño (físico) al ser golpeado y dañado, reduce en 1 la armadura.
          case 4: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(1); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = ColorDanioFuego; break; //Fuego
          case 5: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(2); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = Color.cyan; break;//Hielo
          case 6: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(3); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = Color.yellow; break; //Rayo
          case 7: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(4); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = Color.green; break; //Acido
          case 8: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(5); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = Color.blue; break; //Arcano
          case 9: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(6); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = new Color(0.8f, 1f, 0.6f); break; //Necro
          case 10: danioFinal = danio; colorDanio = Color.white; break; //Verdadero
          case 11: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(7); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanio = Color.yellow; break; //Divino
        }


      }

      // Resistencia elemental general (armadura): se aplica DESPUES de la resistencia elemental directa.
      // La muerte instantanea del critico necrotico (danio > Vida maxima) no se reduce.
      if (usoResistenciaMitigacion && !(tipoDanio == 9 && esCritico && danioFinal > mod_maxHP))
      {
        danioFinal = AplicarResistenciaElementalGeneral(danioFinal, tipoDanio);
      }

      if (!soloBonusElemental && esEtereo && tipoDanio < 4)
      {
        danioFinal = danioFinal / 2;
        aplicoMitadEtereo = true;
      }

      float barreraAntes = barreraDeDanio;
      float danioBloqueado = Mathf.Min(danioFinal, barreraDeDanio); // Daño que la barrera absorbe
      if (danioBloqueado > 0)
      {
        barreraDeDanio -= danioBloqueado; // Reducimos la barrera
        danioFinal -= danioBloqueado; // Reducimos el daño que pasará a la unidad

        // Aseguramos que la barrera no quede en valores negativos
        if (barreraDeDanio < 0) barreraDeDanio = 0;

        if (danioBloqueado > 0)
        {
          BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(TRADU.i.Traducir("La Barrera de ") + uNombre + TRADU.i.Traducir(" absorbió ") + danioBloqueado + TRADU.i.Traducir(" de daño.")));

          int barreraMostrada = Mathf.RoundToInt(danioBloqueado);
          if (barreraMostrada > 0)
          {
            if (barreraAntes > 0 && barreraDeDanio <= 0)
            {
              // No mostrar texto flotante cuando la barrera se rompe.
            }
            else
            {
              GenerarTextoFlotante("(-" + barreraMostrada + " " + TRADU.i.Traducir("Barrera") + ")", Color.cyan, FloatingTextContext.Damage);
            }
          }
        }
      }




      if (danioFinal < 0) { danioFinal = 0; }

      //ESTADO ESCUDADO: 10% de bloquear todo el daño por cada stack de escudo
      if (!soloBonusElemental && estado_Escudado > 0 && uCausante != null)
      {
        int chances = 10 * estado_Escudado;
        int random = UnityEngine.Random.Range(1, 101);
        if (random <= chances)
        {
          danioFinal = 0;
          scBattleManager.EscribirLog(CombatLogFormatter.EventoEstado(uNombre + TRADU.i.Traducir(" bloquea el daño con su escudo.")));
          GenerarTextoFlotante(TRADU.i.Traducir("Bloqueado"), Color.cyan, FloatingTextContext.Block);
          combatFeedbackFx?.PlayGuardImpact(Color.cyan, omitirFlashPantalla);
        SecuenciaNPC.De(this)?.Lanzar("Bloqueo");
          estado_Escudado--;
          textoDanioMostrado = true;
        }
      }

      if (!soloBonusElemental && !textoDanioMostrado && danioFinal <= 0 && danioBloqueado <= 0 && tipoDanio <= 3)
      {
        absorbioPorArmadura = true;
      }

      if (esDanioCondena)
      {
        colorDanio = new Color(0.72f, 0.24f, 1f, 1f);
      }

      //----
      if (danioFinal > 0)
      {
        ReproducirAnimacionRecibirDanio(usarPoseRecibirDanio);
        combatFeedbackFx?.PlayDamageImpact(colorDanio, esCritico, tipoDanio, omitirFlashPantalla);
        ChequearCorrompidoVsCorrupto(uCausante, danioFinal);
        BajarVuelo();
        estado_evasion = 0;
        if (uCausante != null)
        {
          uCausante.OcasionoDanioaEnemigo(this, tipoDanio, esCritico, danioFinal); //se le avisa al causante que le hizo daño a la unidad, para lo que sea.
          LlamarReacciones(2, uCausante, !esDanioReflejado && ctxHabilidad.valido && ctxHabilidad.melee, danio, tipoDanio); //Llama a las reacciones de la unidad que recibe el daño.
        }
        if (danioFinal > 2)
        {
          await ReproducirSonidoRecibirDanio(tipoDanio);
        }
      }

      int bonusTotal = 0;
      string bonusTexto = "";
      int tipoPrimerBonus = 0;
      Color bonusColorPrimario = colorDanio;
      bool bonusAcidoAplicado = false;
      bool bonusArcanoAplicado = false;
      bool bonusFuegoAplicado = false;
      bool bonusHieloAplicado = false;
      bool bonusNecroAplicado = false;
      bool bonusRayoAplicado = false;
      bool bonusDivinoAplicado = false;
      int[] bonusPorElemento = (uCausante != null && uCausante.modsArma != null) ? new int[12] : null; // daño elemental adicional por tipo (armas procedurales)

      if (uCausante != null && aplicarBonusElemental)
      {
        if (uCausante.bonusdam_acido > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_acido, 7, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusAcidoAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[7] = bonus; }
            bool bonusMismoTipo = tipoDanio == 7;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 7, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 7; }
            }
          }
        }
        if (uCausante.bonusdam_arcano > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_arcano, 8, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusArcanoAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[8] = bonus; }
            bool bonusMismoTipo = tipoDanio == 8;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 8, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 8; }
            }
          }
        }
        if (!inmunidad_Fuego && uCausante.bonusdam_fuego > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_fuego, 4, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusFuegoAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[4] = bonus; }
            bool bonusMismoTipo = tipoDanio == 4;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 4, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 4; }
            }
          }
        }
        if (uCausante.bonusdam_hielo > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_hielo, 5, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusHieloAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[5] = bonus; }
            bool bonusMismoTipo = tipoDanio == 5;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 5, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 5; }
            }
          }
        }
        if (uCausante.bonusdam_necro > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_necro, 9, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusNecroAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[9] = bonus; }
            bool bonusMismoTipo = tipoDanio == 9;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 9, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 9; }
            }
          }
        }
        if (uCausante.bonusdam_rayo > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_rayo, 6, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusRayoAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[6] = bonus; }
            bool bonusMismoTipo = tipoDanio == 6;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 6, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 6; }
            }
          }
        }
        if (uCausante.bonusdam_divino > 0)
        {
          int bonus = CalcularDanioBonusElemental(uCausante.bonusdam_divino, 11, out Color col, uCausante);
          if (bonus > 0)
          {
            bonusDivinoAplicado = true;
            if (bonusPorElemento != null) { bonusPorElemento[11] = bonus; }
            bool bonusMismoTipo = tipoDanio == 11;
            bonusTotal += bonus;
            if (!bonusMismoTipo)
            {
              bonusTexto += ConstruirBonusDanioFlotante(bonus, 11, col);
              if (tipoPrimerBonus == 0) { bonusColorPrimario = col; tipoPrimerBonus = 11; }
            }
          }
        }
      }

      int danioTotal = (int)danioFinal + bonusTotal;
      Color colorDanioFinal = (danioFinal <= 0 && bonusTotal > 0 && tipoPrimerBonus != 0) ? bonusColorPrimario : colorDanio;
      int tipoDelGolpe = tipoDanio;
      if (soloBonusElemental)
      {
        if (bonusTotal == 0)
        {
          GenerarTextoFlotante(TRADU.i.Traducir("Invulnerable"), Color.gray, FloatingTextContext.Resist);
          return;
        }
        // El impacto se contabiliza una vez, con el primer elemento que atravesó las resistencias.
        tipoDanio = tipoPrimerBonus;
        danio = 0f;
      }
      else
      {
        IntentarAplicarDebuffsImpactoArma(uCausante, tipoDanio, ref danioTotal);
      }
      AplicarMitigacionDefensivaAlDanioRecibido(tipoDanio, esCritico, ref danioTotal, out reduccionCritAplicada, out reduccionGlobalAplicada, uCausante, ctxHabilidad);

      if (danioTotal > 0)
      {
        if (bonusAcidoAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(7); }
        if (bonusArcanoAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(8); }
        if (bonusFuegoAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(4); }
        if (bonusHieloAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(5); }
        if (bonusNecroAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(9); }
        if (bonusRayoAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(6); }
        if (bonusDivinoAplicado) { combatFeedbackFx?.PlayElementalBonusImpact(11); }
      }

      if (danioTotal > 0 && scUnidadCanvas.unidadCanvas != null)
      {
        GameObject goDanioRecibido = Instantiate(scUnidadCanvas.PrefabtxtDaño, scUnidadCanvas.unidadCanvas.transform);
        scUnidadCanvas.txtDaño = goDanioRecibido.GetComponent<TextMeshProUGUI>();
        if (scUnidadCanvas.txtDaño != null)
        {
          scUnidadCanvas.txtDaño.color = colorDanioFinal;
          scUnidadCanvas.txtDaño.text = "";
        }
      }
   
      if (absorbioPorArmadura)
      {
        combatFeedbackFx?.PlayGuardImpact(new Color(1f, 0.9f, 0.2f, 1f), omitirFlashPantalla);
        if (scTextoArmaduraFlash != null)
        {
          scTextoArmaduraFlash.Flash(new Color(1f, 0.9f, 0.2f, 1f));
        }
        ReproducirSonidoArmadura();
        if (danioTotal <= 0)
        {
          IAUnidadEspectroBosque espectroBosque = GetComponent<IAUnidadEspectroBosque>();
          bool espectroEtereo = espectroBosque != null && espectroBosque.EstaEnPlanoEtereo();
          string textoResiste = espectroEtereo
            ? TRADU.i.Traducir("Invulnerable")
            : TRADU.i.Traducir("Armadura");
          Color colorResiste = espectroEtereo ? Color.gray : Color.yellow;
          FloatingTextContext contextoTexto = espectroEtereo ? FloatingTextContext.Resist : FloatingTextContext.ArmorAbsorb;
          GenerarTextoFlotante(textoResiste, colorResiste, contextoTexto);
        }
      }

      bool muereConDanio = HP_actual - danioTotal < 1;
      CampaignManager campTraitVida = CampaignManager.Instance;
      AdministradorEscenas adminTraitVida = campTraitVida != null ? campTraitVida.scAdministradorEscenas : null;
      danioTotal = adminTraitVida != null ? adminTraitVida.AjustarDanioRecibidoPorTraits(this, danioTotal) : danioTotal;
      muereConDanio = HP_actual - danioTotal < 1;
      // Segunda oportunidad (armadura): una vez por combate, un daño letal deja a la unidad con 1 de Vida.
      bool segundaOportunidadActivada = false;
      if (muereConDanio && modsArmadura != null && modsArmadura.IntentarSegundaOportunidad(ref danioTotal))
      {
        segundaOportunidadActivada = true;
        muereConDanio = false;
      }
      if (muereConDanio && modsArmadura != null) { modsArmadura.IntentarUltimaChispa(uCausante); } // Última chispa (accesorio)
      float hpAntesArma = HP_actual;
      HP_actual -= danioTotal;
      if (segundaOportunidadActivada) { HP_actual = 1f; }
      RegistrarVidaMinimaDeCombate();
      if (hpAntesArma >= 1f && HP_actual < 1f) { danioSobranteAlCaer = Mathf.Max(0f, danioTotal - hpAntesArma); }
      MostrarBarraVidaTemporalmente();
      RuntimeAnalytics.TrackCombatDamage(danioTotal, tipoDanio, esCritico, uCausante, this);
      RegistrarDanioCampania(uCausante, danioTotal);
      if (danioTotal > 0)
      {
        AlRecibirDanioReal(danioTotal, tipoDanio, esCritico, uCausante);
        if (modsArma != null) { modsArma.AlRecibirDanio(); }
        if (!esDanioReflejado)
        {
          ModificadoresArmaUnidad.AlInfligirDanio(uCausante, this, danioTotal, hpAntesArma);
          EquipoEfectos.AlInfligirDanio(uCausante, this, danioTotal, tipoDanio);
        }
      }
      bool muertePrevenida = adminTraitVida != null && adminTraitVida.ProcesarTraitPuertasDeLaMuerteSiCorresponde(this);
      if (muertePrevenida)
      {
        muereConDanio = false;
      }
      if (danioTotal > 0)
      {
        BanterBattleDirector.NotificarDanio(uCausante, this, esCritico, muereConDanio);
        BattleManager.Instance?.ReforzarFocoCamaraImpacto(uCausante, this, esCritico, muereConDanio);
        BattleVisualJuice.ReproducirImpacto(uCausante, this, esCritico, muereConDanio, danioTotal, tipoDanio);
      }
      adminTraitVida?.ProcesarTraitDuroDeMatarSiCorresponde(this);
      AplicarEspinasAlAtacanteSiCorresponde(uCausante, tipoDanio, danioTotal);
      if (danioTotal > 0)
      {
        // Represalias, protección adaptativa y demas efectos de equipo (el daño efectivo no cuenta el exceso sobre la Vida restante).
        int danioEfectivoEquipo = Mathf.RoundToInt(Mathf.Min(danioTotal, hpAntesArma));
        if (modsArmadura != null) { modsArmadura.AlRecibirDanioReal(uCausante, danioEfectivoEquipo, esDanioReflejado, tipoDanio); }
        EquipoEfectos.AlRecibirDanio(this, uCausante, danioEfectivoEquipo, ctxHabilidad, esDanioReflejado);
      }
      if (esCritico && !muereConDanio && !soloBonusElemental)
      {
        switch (tipoDanio)
        {
          case 1:
            Estados.Aplicar_Sangrado(this, stacksSangradoCrit, uCausante);
            break;
          case 3:
            if (aplicarAPModCrit && !IntentarResistenciaEstado("Reduccion AP", uCausante)) { estado_APModificador -= 1; }
            break;
          case 4:
            Estados.Aplicar_Ardiendo(this, stacksArdiendoCrit, uCausante);
            break;
          case 5:
            Estados.Aplicar_Congelado(this, stacksCongeladoCrit, uCausante);
            break;
          case 6:
            if (aplicarAturdidoCrit) { Estados.Aplicar_Aturdido(this, 1, uCausante); }
            break;
          case 7:
            Estados.Aplicar_Acido(this, stacksAcidoCrit, uCausante);
            break;
          case 8:
            if (aplicarResReducidasCrit && !IntentarResistenciaEstado("Resistencias reducidas", uCausante)) { estado_ResistenciasReducidas += 1; }
            break;
          case 11:
            if (intentarCondenadoCrit && danioFinal > 0 && TiradaSalvacion(TipoSalvacionMental, 17) && !IntentarResistenciaEstado("Condenado", uCausante))
            {
              Buff buff = new Buff();
              buff.buffNombre = "Condenado";
              buff.boolfDebufftBuff = false;
              buff.DuracionBuffRondas = -1;
              buff.cantAtaque -= 1;
              buff.cantResDiv -= 5;
              buff.AplicarBuff(this);
              Buff buffComponent = ComponentCopier.CopyComponent(buff, gameObject);
            }
            break;
        }
      }
      if (esCritico && !muereConDanio && bonusPorElemento != null)
      {
        ModificadoresArmaUnidad.AplicarCriticosElementales(uCausante, this, bonusPorElemento, tipoDelGolpe);
      }
      string textoDanio = esDanioCondena
        ? NombreCondenaTextoFlotante() + " -" + danioTotal
        : "-" + danioTotal + IconoDanioFlotante(tipoDanio);
      if (!(danioFinal <= 0 && bonusTotal > 0))
      {
        textoDanio += bonusTexto;
      }
      if (esCritico) { textoDanio += "!"; }

      if (danioTotal > 0)
      {
        if (uCausante != null && uCausante != this)
        {
          ultimaUnidadQueLeHizoDanio = uCausante;
        }
        await GenerarTextoFlotante(textoDanio, colorDanioFinal, esCritico ? FloatingTextContext.CriticalDamage : FloatingTextContext.Damage, scUnidadCanvas.txtDaño);
      }
      else if (scUnidadCanvas.txtDaño != null)
      {
        // No mostrar texto si el daño es 0
        scUnidadCanvas.txtDaño.text = "";
      }

      if (esCritico && danioTotal > 0)
      {
        string nombreUnidad = NombreUnidadParaLog(this);
        bool enIngles = IdiomaInglesActivo();
        bool enChino = IdiomaChinoActivo();
        string motivoCritRecibido = enIngles
          ? nombreUnidad + " receives a critical hit"
          : enChino
            ? nombreUnidad + "受到了一次暴击"
            : IdiomaPortuguesActivo() ? nombreUnidad + " recebe um golpe crítico" : nombreUnidad + " recibe un golpe crítico";
        SumarValentia(-1, motivoCritRecibido);
      }
      
      await BattleManager.DelayCombateAsync(100);
      if (danioTotal > 0)
      {
        string detalleCalculoDanio = ConstruirDetalleCalculoDanio(
          danio,
          esCritico,
          usoArmaduraMitigacion,
          armaduraEfectivaContraAtaque,
          penetracionTotalContraAtaque,
          usoResistenciaMitigacion,
          resistenciaAplicada,
          aplicoMitadEtereo,
          danioBloqueado,
          bonusTotal,
          reduccionCritAplicada,
          reduccionGlobalAplicada,
          danioTotal);
        EscribirLogDanioRecibido(nombreLog, danioTotal, tipoDanio, bonusTotal, false, detalleCalculoDanio);
      }


      
    


   
      ActualizarBarraVidaPropia();
      

      //Chequear si queda Herido (30% menos de vida, recibe herida)
      if (HP_actual < (mod_maxHP * 0.3))
      {
        RecibirHerida();

      }
      if (uCausante != null)
      {


        uCausante.AcabaDeHacerDañoA(this);
      }
      //Chequear si muere
      if (HP_actual < 1)
      {
        if (uCausante != null)
        {

          uCausante.AcabaDeMatarUnidad(this);
          ModificadoresArmaUnidad.AlMatar(uCausante, this);
          EquipoEfectos.AlMatar(uCausante, this);

          if (uCausante.TieneTag("Corrupto"))
          {

            loMatoCorrompido = true; //Si el causante es corrupto, se marca que la unidad fue muerta por un corrupto.
          }

        }


        UnidadMuerePorDanio(uCausante);

      }

      BattleManager.Instance.scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();

    }
    else
    {
      if (TieneBuffNombre("Invulnerable"))
      { GenerarTextoFlotante( TRADU.i.Traducir("Invulnerable"), Color.gray, FloatingTextContext.Resist); }

    }
  }

  bool DebeUsarPoseRecibirDanioPorHabilidadEnemiga(Unidad uCausante)
  {
    BattleManager battleManager = BattleManager.Instance;
    if (poseController == null || uCausante == null || battleManager == null)
    {
      return false;
    }

    if (battleManager.unidadActiva != uCausante || uCausante.GetComponent<IAUnidad>() == null || GetComponent<IAUnidad>() != null)
    {
      return false;
    }

    if (CasillaPosicion == null || uCausante.CasillaPosicion == null)
    {
      return false;
    }

    return CasillaPosicion.lado != uCausante.CasillaPosicion.lado;
  }

  void IntentarAplicarDebuffsImpactoArma(Unidad uCausante, int tipoDanio, ref int danioTotal)
  {
    if (uCausante == null || uCausante == this)
    {
      return;
    }

    // Por defecto se aplica solo por impactos de arma fisicos para evitar procs por dano residual
    // (las armas procedurales marcan aplicaATodosLosTiposDanio).
    bool impactoFisico = tipoDanio >= 1 && tipoDanio <= 3;

    if (uCausante.debuffsImpactoArma == null || uCausante.debuffsImpactoArma.Count == 0)
    {
      return;
    }

    for (int i = 0; i < uCausante.debuffsImpactoArma.Count; i++)
    {
      DebuffImpactoArmaData efecto = uCausante.debuffsImpactoArma[i];
      if (efecto == null || !efecto.activo || !efecto.TieneEfectos())
      {
        continue;
      }

      if (!impactoFisico && !efecto.aplicaATodosLosTiposDanio)
      {
        continue;
      }

      // Si el golpe quedo en 0, solo permitimos intentar efectos que puedan abrir dano
      // (hoy: ignorar armadura en ataques fisicos).
      if (danioTotal <= 0)
      {
        bool puedeAbrirDanio = efecto.ignorarArmaduraPlano > 0 && impactoFisico;
        if (!puedeAbrirDanio)
        {
          continue;
        }
      }

      int chance = Mathf.Clamp(efecto.probabilidadAplicar, 0, 100);
      if (chance <= 0)
      {
        continue;
      }

      int rollChance = UnityEngine.Random.Range(1, 101);
      if (rollChance > chance)
      {
        continue;
      }

      if (efecto.requiereTiradaSalvacion && efecto.tipoTiradaSalvacion > 0)
      {
        EquipoEfectos.salvacionPorPerdidaPA = efecto.reduccionAPPorTurno != 0; // Aplomo (accesorio)
        bool noSeSalva = TiradaSalvacion(efecto.tipoTiradaSalvacion, efecto.dificultadSalvacion);
        EquipoEfectos.salvacionPorPerdidaPA = false;
        if (!noSeSalva)
        {
          continue;
        }
      }

      AplicarEfectosDirectosDebuffImpactoArma(efecto, uCausante, tipoDanio, ref danioTotal);
      if (danioTotal <= 0)
      {
        continue;
      }

      if (efecto.TieneModificadores())
      {
        string nombreDebuff = string.IsNullOrWhiteSpace(efecto.nombreDebuff) ? "Debuff de impacto" : efecto.nombreDebuff;
        Buff buffExistente = efecto.renovarDuracionNoAcumulable ? ObtenerBuffPorNombre(nombreDebuff) : null;
        if (buffExistente != null)
        {
          // No acumulable consigo mismo: una nueva aplicacion solo renueva la duracion.
          buffExistente.DuracionBuffRondas = Mathf.Max(buffExistente.DuracionBuffRondas, Mathf.Max(1, efecto.duracionRondas));
        }
        else if (!IntentarResistenciaEstado(nombreDebuff, uCausante))
        {
          Buff buff = new Buff();
          buff.buffNombre = nombreDebuff;
          buff.boolfDebufftBuff = false;
          buff.DuracionBuffRondas = Mathf.Max(1, efecto.duracionRondas);
          buff.cantAtFue += efecto.modFuerza;
          buff.cantAtAgi += efecto.modAgilidad;
          buff.cantAtPod += efecto.modPoder;
          buff.cantIniciativa += efecto.modIniciativa;
          buff.cantAtaque += efecto.modAtaque;
          buff.cantDefensa += efecto.modDefensa;
          buff.cantArmadura += efecto.modArmadura;
          buff.cantDanioPorcentaje += efecto.modDanioPorcentaje;
          buff.cantTsReflejos += efecto.modTSReflejos;
          buff.cantTsFortaleza += efecto.modTSFortaleza;
          buff.cantTsMental += efecto.modTSMental;
          buff.cantResFue += efecto.modResFuego;
          buff.cantResHie += efecto.modResHielo;
          buff.cantResRay += efecto.modResRayo;
          buff.cantResAci += efecto.modResAcido;
          buff.cantResArc += efecto.modResArcano;
          buff.cantResNec += efecto.modResNecro;
          buff.cantResDiv += efecto.modResDivino;
          buff.cantCritDado += efecto.modCritDado;
          buff.cantCritDaño += efecto.modCritDanioPorcentaje;
          buff.AplicarBuff(this, uCausante);
          Buff buffComponent = ComponentCopier.CopyComponent(buff, gameObject);
        }
      }

      AplicarEstadosDebuffImpactoArma(efecto, uCausante, danioTotal);
    }
  }

  void AplicarEfectosDirectosDebuffImpactoArma(
    DebuffImpactoArmaData efecto,
    Unidad uCausante,
    int tipoDanio,
    ref int danioTotal)
  {
    if (efecto == null)
    {
      return;
    }

    if (efecto.ignorarArmaduraPlano > 0 && tipoDanio >= 1 && tipoDanio <= 3)
    {
      // Respeta penetracion previa (equipo/habilidad) del atacante.
      int armaduraActual = Mathf.RoundToInt(ObtenerArmaduraEfectivaContraAtaque(uCausante));
      if (armaduraActual > 0)
      {
        int danioExtra = Mathf.Min(efecto.ignorarArmaduraPlano, armaduraActual);
        if (danioExtra > 0)
        {
          danioTotal += danioExtra;

          if (BattleManager.Instance != null)
          {
            bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
            bool esChino = IdiomaChinoActivo();
            string nombreAtacanteLog = uCausante != null
              ? (TRADU.i != null ? TRADU.i.Traducir(uCausante.uNombre) : uCausante.uNombre)
              : (TRADU.i != null ? TRADU.i.Traducir("Atacante") : "Atacante");
            string nombreObjetivoLog = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
            string mensaje = esIngles
              ? $"{nombreAtacanteLog} ignores {danioExtra} armor from {nombreObjetivoLog}."
              : esChino
                ? $"{nombreAtacanteLog}无视了{nombreObjetivoLog}的 {danioExtra} 点护甲。"
                : IdiomaPortuguesActivo() ? $"{nombreAtacanteLog} ignora {danioExtra} de armadura de {nombreObjetivoLog}." : $"{nombreAtacanteLog} ignora {danioExtra} de armadura de {nombreObjetivoLog}.";
            BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(mensaje));
          }
        }
      }
    }

    if (efecto.roboVidaPorcentaje > 0 && uCausante != null && danioTotal > 0)
    {
      float curacion = danioTotal * (efecto.roboVidaPorcentaje / 100f);
      if (curacion > 0)
      {
        uCausante.RecibirCuracion(curacion, false);
      }
    }
  }

  void AplicarEstadosDebuffImpactoArma(DebuffImpactoArmaData efecto, Unidad uCausante, int danioTotal)
  {
    if (efecto == null)
    {
      return;
    }

    if (efecto.stacksSangrado != 0)
    {
      Estados.Aplicar_Sangrado(this, efecto.stacksSangrado, uCausante);
    }

    if (efecto.stacksVeneno != 0)
    {
      Estados.Aplicar_Veneno(this, efecto.stacksVeneno, uCausante);
    }

    if (efecto.stacksArdiendo != 0)
    {
      Estados.Aplicar_Ardiendo(this, efecto.stacksArdiendo, uCausante);
    }

    if (efecto.stacksCongelado != 0)
    {
      Estados.Aplicar_Congelado(this, efecto.stacksCongelado, uCausante);
    }

    if (efecto.stacksAcido != 0)
    {
      Estados.Aplicar_Acido(this, efecto.stacksAcido, uCausante);
    }

    if (efecto.stacksAturdido != 0)
    {
      Estados.Aplicar_Aturdido(this, efecto.stacksAturdido, uCausante);
    }

    if (efecto.reduccionAPPorTurno != 0)
    {
      if (!IntentarResistenciaEstado("Reduccion AP", uCausante))
      {
        estado_APModificador -= efecto.reduccionAPPorTurno;
      }
    }

    if (efecto.reduccionResistencias != 0)
    {
      if (!IntentarResistenciaEstado("Resistencias reducidas", uCausante))
      {
        estado_ResistenciasReducidas += efecto.reduccionResistencias;
      }
    }

    if (efecto.stacksCondenado != 0)
    {
      if (!IntentarResistenciaEstado("Condenado", uCausante))
      {
        for (int i = 0; i < efecto.stacksCondenado; i++)
        {
          Buff buff = new Buff();
          buff.buffNombre = "Condenado";
          buff.boolfDebufftBuff = false;
          buff.DuracionBuffRondas = -1;
          buff.cantAtaque -= 1;
          buff.cantResDiv -= 5;
          buff.AplicarBuff(this);
          Buff buffComponent = ComponentCopier.CopyComponent(buff, gameObject);
        }
      }
    }

    if (danioTotal > 0)
    {
      if (efecto.empujeCasillas > 0)
      {
        EmpujarUnidad(efecto.empujeCasillas);
      }
      else if (efecto.jalonCasillas > 0)
      {
        JalarUnidad(efecto.jalonCasillas);
      }
    }
  }

  void AplicarMitigacionDefensivaAlDanioRecibido(
    int tipoDanio,
    bool esCritico,
    ref int danioTotal,
    out int reduccionCritAplicada,
    out int reduccionGlobalAplicada,
    Unidad causante = null,
    ContextoHabilidadAtacante ctxHabilidad = default(ContextoHabilidadAtacante))
  {
    reduccionCritAplicada = 0;
    reduccionGlobalAplicada = 0;

    if (danioTotal <= 0)
    {
      return;
    }

    if (tipoDanio == 10)
    {
      return;
    }

    int aumentoCrit = Mathf.Max(0, aumentoDanioCriticoRecibidoPorcentaje);
    if (esCritico && aumentoCrit > 0)
    {
      int danioAumentadoCrit = Mathf.RoundToInt(danioTotal * (aumentoCrit / 100f));
      if (danioAumentadoCrit > 0)
      {
        danioTotal += danioAumentadoCrit;
      }
    }

    int reduccionCrit = Mathf.Clamp(reduccionDanioCriticoRecibidoPorcentaje, 0, 95);
    if (esCritico && reduccionCrit > 0)
    {
      int danioReducidoCrit = Mathf.RoundToInt(danioTotal * (reduccionCrit / 100f));
      if (danioReducidoCrit > 0)
      {
        danioTotal -= danioReducidoCrit;
        reduccionCritAplicada = danioReducidoCrit;
      }
    }

    if (danioTotal <= 0)
    {
      danioTotal = 0;
      return;
    }

    // La reduccion de armadura "contra tag" se suma a la global (un solo clamp y un solo redondeo).
    // Tambien se suman aqui las reducciones condicionales de la armadura procedural (fisica, distancia/cuerpo a cuerpo, area, ultimo bastion, adaptativa).
    int reduccionArmadura = (modsArmadura != null ? modsArmadura.ReduccionPorcentual(tipoDanio, ctxHabilidad) : 0) + EquipoEfectos.ReduccionPorcentual(this, tipoDanio, ctxHabilidad);
    int reduccionGlobal = Mathf.Clamp(reduccionDanioRecibidoPorcentaje + ModificadoresArmaUnidad.ReduccionContraTagAtacante(this, causante) + reduccionArmadura, 0, 95);
    if (reduccionGlobal > 0)
    {
      int danioReducido = Mathf.RoundToInt(danioTotal * (reduccionGlobal / 100f));
      if (danioReducido > 0)
      {
        danioTotal -= danioReducido;
        reduccionGlobalAplicada = danioReducido;
      }
    }

    if (danioTotal < 0)
    {
      danioTotal = 0;
    }
  }

  void AplicarEspinasAlAtacanteSiCorresponde(Unidad uCausante, int tipoDanio, int danioRecibidoFinal)
  {
    if (uCausante == null || uCausante == this || danioRecibidoFinal <= 0)
    {
      return;
    }

    if (tipoDanio < 1 || tipoDanio > 3)
    {
      return;
    }

    int danioEspinas = 0;
    if (espinasDanioPlano > 0)
    {
      danioEspinas += espinasDanioPlano;
    }

    int porcentajeEspinas = Mathf.Max(0, espinasDanioPorcentaje);
    if (porcentajeEspinas > 0)
    {
      danioEspinas += Mathf.RoundToInt(danioRecibidoFinal * (porcentajeEspinas / 100f));
    }

    if (danioEspinas <= 0)
    {
      return;
    }

    if (BattleManager.Instance != null)
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esChino = IdiomaChinoActivo();
      string nombreDefensor = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
      string nombreAtacante = TRADU.i != null ? TRADU.i.Traducir(uCausante.uNombre) : uCausante.uNombre;
      string mensaje = esIngles
        ? $"{nombreDefensor} reflects {danioEspinas} damage to {nombreAtacante}."
        : esChino
          ? $"{nombreDefensor}向{nombreAtacante}反弹了 {danioEspinas} 点伤害。"
          : IdiomaPortuguesActivo() ? $"{nombreDefensor} reflete {danioEspinas} de dano em {nombreAtacante}." : $"{nombreDefensor} refleja {danioEspinas} de daño a {nombreAtacante}.";
      BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(mensaje));
    }

    uCausante.RecibirDanio(danioEspinas, 10, false, this);
  }

  public bool IntentarResistenciaEstado(string nombreEstado, Unidad origen = null)
  {
    // Protección específica de la armadura (Sangrado / Veneno); si no salta, se tira la resistencia general a estados.
    bool protegidoPorArmadura = (modsArmadura != null && modsArmadura.IntentarProteccionEstado(nombreEstado))
      || EquipoEfectos.ProtegeContraEstado(this, nombreEstado);
    if (!protegidoPorArmadura)
    {
      int chance = Mathf.Clamp(resistenciaEstadosPorcentaje + EquipoEfectos.Aura(this, Ef.ResEstadosPct), 0, 100);
      if (chance <= 0)
      {
        return false;
      }

      int roll = UnityEngine.Random.Range(1, 101);
      if (roll > chance)
      {
        return false;
      }
    }

    Color colorResist = (CasillaPosicion != null && CasillaPosicion.lado == 1)
      ? new Color(0.75f, 0f, 0f)
      : new Color(0f, 0.75f, 0f);
    string textoResiste = TRADU.i != null ? TRADU.i.Traducir("Resiste") : "Resiste";
    GenerarTextoFlotante(textoResiste, colorResist, FloatingTextContext.Resist);

    if (BattleManager.Instance != null)
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esChino = IdiomaChinoActivo();
      string nombreObjetivo = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
      string estado = string.IsNullOrWhiteSpace(nombreEstado) ? (TRADU.i != null ? TRADU.i.Traducir("estado") : "estado") : (TRADU.i != null ? TRADU.i.Traducir(nombreEstado) : nombreEstado);

      string mensaje;
      if (origen != null)
      {
        string nombreOrigen = TRADU.i != null ? TRADU.i.Traducir(origen.uNombre) : origen.uNombre;
        mensaje = esIngles
          ? $"{nombreObjetivo} resists {estado} from {nombreOrigen}."
          : esChino
            ? $"{nombreObjetivo}抵抗了来自{nombreOrigen}的{estado}。"
            : IdiomaPortuguesActivo() ? $"{nombreObjetivo} resiste a {estado} de {nombreOrigen}." : $"{nombreObjetivo} resiste {estado} de {nombreOrigen}.";
      }
      else
      {
        mensaje = esIngles
          ? $"{nombreObjetivo} resists {estado}."
          : esChino
            ? $"{nombreObjetivo}抵抗了{estado}。"
            : IdiomaPortuguesActivo() ? $"{nombreObjetivo} resiste a {estado}." : $"{nombreObjetivo} resiste {estado}.";
      }

      BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(mensaje));
    }

    RuntimeAnalytics.TrackCombatStateResisted(nombreEstado, this);
    return true;
  }

  public int ObtenerResistenciaMagica(Unidad atacante = null)
  {
    return Mathf.Clamp(resistenciaMagicaPorcentaje + EquipoEfectos.BonusRM(this, atacante), 0, 100);
  }

  // Resultado de la tirada de Resistencia Magica contra una habilidad de origen magico (ver ResistenciaMagica.cs).
  public void NotificarResultadoResistenciaMagica(Unidad atacante, string nombreHabilidad, bool resiste, int tirada, int rm)
  {
    if (BattleManager.Instance != null)
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = IdiomaChinoActivo();
      string nombreObjetivo = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
      string habilidad = string.IsNullOrWhiteSpace(nombreHabilidad) ? "-" : (TRADU.i != null ? TRADU.i.Traducir(nombreHabilidad) : nombreHabilidad);

      string mensaje;
      if (resiste)
      {
        mensaje = esIngles
          ? $"{nombreObjetivo} resists the magic of {habilidad} (MR {rm}%, roll {tirada})."
          : esPortugues
            ? $"{nombreObjetivo} resiste à magia de {habilidad} (RM {rm}%, rolagem {tirada})."
            : esChino
              ? $"{nombreObjetivo}抵抗了{habilidad}的魔法（魔抗 {rm}%，检定 {tirada}）。"
              : $"{nombreObjetivo} resiste la magia de {habilidad} (RM {rm}%, tirada {tirada}).";
      }
      else
      {
        mensaje = esIngles
          ? $"{nombreObjetivo} fails to resist the magic of {habilidad} (MR {rm}%, roll {tirada})."
          : esPortugues
            ? $"{nombreObjetivo} não resiste à magia de {habilidad} (RM {rm}%, rolagem {tirada})."
            : esChino
              ? $"{nombreObjetivo}未能抵抗{habilidad}的魔法（魔抗 {rm}%，检定 {tirada}）。"
              : $"{nombreObjetivo} no resiste la magia de {habilidad} (RM {rm}%, tirada {tirada}).";
      }

      BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoEstado(mensaje));
    }

    if (!resiste)
    {
      return;
    }

    Color colorResist = (CasillaPosicion != null && CasillaPosicion.lado == 1)
      ? new Color(0.75f, 0f, 0f)
      : new Color(0f, 0.75f, 0f);
    GenerarTextoFlotante(BitacoraTextos.ResMagica, colorResist, FloatingTextContext.Resist);

    ArrowFlight.DisiparMagia(atacante, this);
    GetComponent<UnidadCombatFeedbackFx>()?.PlayMagicResist();
  }

  float ObtenerAtributoTS(int tipoSalvacion)
  {
    float bonusEquipo = EquipoEfectos.BonusTS(this, tipoSalvacion); // auras y efectos de accesorios
    switch (tipoSalvacion)
    {
      case TipoSalvacionFortaleza: return mod_TSFortaleza + bonusEquipo;
      case TipoSalvacionReflejos: return mod_TSReflejos + bonusEquipo;
      case TipoSalvacionMental: return mod_TSMental + bonusEquipo;
      default: return 0f;
    }
  }

  void ChequearCorrompidoVsCorrupto(Unidad causante, float danio)
  { 
    if (causante != null && causante.TieneTag("Corrupto"))
    {
      if (estado_Corrupto)
      {
        // Aplicar efectos de corrupción
        float danioCorrupto = danio * 0.15f; // Ejemplo: 15% de daño adicional

        RecibirDanioBonusElemental(danioCorrupto, 9, this);
        causante.RecibirCuracion(danioCorrupto, false);
      }
      
    }
  }
  public async virtual void RecibirDanioBonusElemental(float Xddanio, int tipoDanio, Unidad uCausante)
  {
    if (inmunidad_Fuego && tipoDanio == 4) return;
    if (EstadoReliquia.DanioJuramentada(uCausante, this)) Xddanio *= 1.15f;
    float danioFinal = 0;
    int danio = SuerteCombate.TirarDanioUnity(uCausante, 1, (int)Xddanio);
    //el daño del buff elemental es 1d(buff elemental), o sea si tiene 3 de buff, el daño es 1d3.
    string nombreLog = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;

    if (estado_invulnerable == 0 && HP_actual > 0)
    {
      if (estaEscondido == 1) //Si esta escondido "1" (el escondido 2 perdura igual) y recibe daño, pierde el "escondido"
      { PerderEscondido(); }

      if (estado_congelado > 0 && tipoDanio != 5) //Reduce estado congelado cada vez que es golpeado por daño no frío
      {
        estado_congelado--;
        if (tipoDanio == 4) { estado_congelado = 0; } //Si recibe daño fuego, remueve congelado.
      }

      if (estado_ardiendo > 0 && tipoDanio == 5) { estado_ardiendo = 0; } //Si recibe daño hielo y está ardiendo, remueve fuego.


      Color colorDanioElemental = Color.white;
      float armaduraBaseContraAtaque = ObtenerArmaduraActual();
      int penetracionTotalContraAtaque = 0;
      if (uCausante != null)
      {
        int penetracionEquipo = Mathf.Max(0, uCausante.PenetracionTotalEquipo());
        int penetracionHabilidad = Mathf.Max(0, uCausante.penetracionArmaduraHabilidadActual);
        penetracionTotalContraAtaque = penetracionEquipo + penetracionHabilidad;
      }
      float armaduraEfectivaContraAtaque = armaduraBaseContraAtaque - penetracionTotalContraAtaque;
      if (armaduraEfectivaContraAtaque < 0f)
      {
        armaduraEfectivaContraAtaque = 0f;
      }
      bool usoArmaduraMitigacion = false;
      bool usoResistenciaMitigacion = false;
      float resistenciaAplicada = 0f;
      bool aplicoMitadEtereo = false;
      int reduccionCritAplicada = 0;
      int reduccionGlobalAplicada = 0;




      switch (tipoDanio)
      {
        case 1: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanioElemental = Color.red; break; //Cortante
        case 2: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanioElemental = Color.red; break; //Perforante
        case 3: usoArmaduraMitigacion = true; danioFinal = danio - armaduraEfectivaContraAtaque; colorDanioElemental = Color.red; break; //Contundente
        //Los 3 primeros tipos de daño (físico) al ser golpeado y dañado, reduce en 1 la armadura.
        case 4: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(1); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = ColorDanioFuego; break; //Fuego
        case 5: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(2); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = Color.cyan; break;//Hielo
        case 6: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(3); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = Color.yellow; break; //Rayo
        case 7: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(4); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = Color.green; break; //Acido
        case 8: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(5); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = Color.blue; break; //Arcano
        case 9: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(6); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental =  new Color(0.8f, 1f, 0.6f); break; //Necro
        case 10: danioFinal = danio; colorDanioElemental = Color.white; break; //Verdadero
        case 11: usoResistenciaMitigacion = true; resistenciaAplicada = ObtenerResistenciaA(7); danioFinal = AplicarResistenciaElementalDirecta(danio, resistenciaAplicada); colorDanioElemental = Color.yellow; break; //Divino
      }




      if (esEtereo && tipoDanio < 4)
      {
        danioFinal = danioFinal / 2;
        aplicoMitadEtereo = true;
      }








      danioFinal = AplicarResistenciaElementalGeneral(danioFinal, tipoDanio);
      if (danioFinal < 0) { danioFinal = 0; }
      int danioFinalInt = Mathf.RoundToInt(danioFinal);
      AplicarMitigacionDefensivaAlDanioRecibido(tipoDanio, false, ref danioFinalInt, out reduccionCritAplicada, out reduccionGlobalAplicada, uCausante);
      CampaignManager campTraitVida = CampaignManager.Instance;
      AdministradorEscenas adminTraitVida = campTraitVida != null ? campTraitVida.scAdministradorEscenas : null;
      danioFinalInt = adminTraitVida != null ? adminTraitVida.AjustarDanioRecibidoPorTraits(this, danioFinalInt) : danioFinalInt;
      danioFinal = danioFinalInt;
      if (danioFinalInt > 0)
      {
       estado_evasion = 0;
      }

      if (danioFinalInt > 0 && scUnidadCanvas.unidadCanvas != null)
      {
        GameObject goDanioRecibido = Instantiate(scUnidadCanvas.PrefabtxtDaño, scUnidadCanvas.unidadCanvas.transform);
        scUnidadCanvas.txtDaño = goDanioRecibido.GetComponent<TextMeshProUGUI>();
        if (scUnidadCanvas.txtDaño != null)
        {
          scUnidadCanvas.txtDaño.color = colorDanioElemental;
          scUnidadCanvas.txtDaño.text = "";
        }
      }
      await BattleManager.DelayCombateAsync(150);
      float hpAntesElemental = HP_actual;
      HP_actual -= danioFinalInt;
      RegistrarVidaMinimaDeCombate();
      if (hpAntesElemental >= 1f && HP_actual < 1f) { danioSobranteAlCaer = Mathf.Max(0f, danioFinalInt - hpAntesElemental); }
      MostrarBarraVidaTemporalmente();
      RuntimeAnalytics.TrackCombatDamage(danioFinalInt, tipoDanio, false, uCausante, this);
      RegistrarDanioCampania(uCausante, danioFinalInt);
      adminTraitVida?.ProcesarTraitPuertasDeLaMuerteSiCorresponde(this);
      adminTraitVida?.ProcesarTraitDuroDeMatarSiCorresponde(this);
      string textoDanioElemental = "-" + danioFinalInt + IconoDanioFlotante(tipoDanio);
      Color colorDanioElementalFinal = colorDanioElemental;

      if (danioFinalInt > 0)
      {
        await GenerarTextoFlotante(textoDanioElemental, colorDanioElementalFinal, FloatingTextContext.Damage, scUnidadCanvas.txtDaño);
      }
      else if (scUnidadCanvas.txtDaño != null)
      {
        // No mostrar texto si el daño es 0
        scUnidadCanvas.txtDaño.text = "";
      }
      if (danioFinalInt > 0)
      {
        string detalleCalculoDanio = ConstruirDetalleCalculoDanio(
          danio,
          false,
          usoArmaduraMitigacion,
          armaduraEfectivaContraAtaque,
          penetracionTotalContraAtaque,
          usoResistenciaMitigacion,
          resistenciaAplicada,
          aplicoMitadEtereo,
          0f,
          0,
          reduccionCritAplicada,
          reduccionGlobalAplicada,
          danioFinalInt);
        EscribirLogDanioRecibido(nombreLog, danioFinalInt, tipoDanio, 0, true, detalleCalculoDanio);
      }



      ActualizarBarraVidaPropia();

      //Chequear si queda Herido (25% menos de vida, recibe herida)
      if (HP_actual < (mod_maxHP * 0.25))
      {
        RecibirHerida();
      }

      uCausante.AcabaDeHacerDañoA(this);
      //Chequear si muere
      if (HP_actual < 1)
      {
        if (uCausante != null)
        {

          uCausante.AcabaDeMatarUnidad(this);

        }


        UnidadMuerePorDanio(uCausante);

      }

    }
    else
    {
       if (TieneBuffNombre("Invulnerable"))
      { GenerarTextoFlotante( TRADU.i.Traducir("Invulnerable"), Color.gray, FloatingTextContext.Resist); }


    }






  }

  protected virtual void AlRecibirDanioReal(float danioReal, int tipoDanio, bool esCritico, Unidad uCausante)
  {
  }

  // Punto de entrada del deterioro de Armadura por golpe: la armadura con "Resistencia al deterioro" puede evitarlo
  // (cubre tambien a las clases que sobrescriben ReducirArmaduraPorGolpe, como el Caballero).
  public void ReducirArmaduraPorGolpeProtegido(float danioFinal)
  {
    if (danioFinal > 0 && modsArmadura != null && modsArmadura.EvitaDeterioro())
    {
      return;
    }

    ReducirArmaduraPorGolpe(danioFinal);
  }

  public virtual void ReducirArmaduraPorGolpe(float danioFinal)
  {
   if (scTextoArmaduraFlash == null)
    {
      return;
    }

    if (danioFinal > 0) { estado_armaduraModificador++; scTextoArmaduraFlash.Flash(); }
     
}
 public virtual void  RecibirHerida()
{
   bool yaEstaHerido = false;
   Buff[] buffs = gameObject.GetComponents<Buff>();
   foreach(Buff buff in buffs)
   {
      if(buff.buffNombre == "Herida"){ yaEstaHerido = true; }
   
   }

   if(!yaEstaHerido && !TieneTag("Etereo") && !TieneTag("Nomuerto"))
    {
    
      //BUFF ---- Así se aplica un buff/debuff
       Buff Herida = new Buff();
       Herida.buffNombre = "Herida";
       Herida.boolfDebufftBuff = false;
       Herida.DuracionBuffRondas = -1;
       Herida.ocultarEnBarraVida = true;
       Herida.cantAtAgi -= 1;
       Herida.cantAtPod -= 1;
       Herida.AplicarBuff(this);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(Herida, gameObject);
       //--------------------------------------

    }

}
public virtual void AcabaDeMatarUnidad(Unidad uVictima)
{
  if (uVictima == null)
  {
    SumarValentia(2);
    return;
  }

  bool sonEnemigos = CasillaPosicion != null && uVictima.CasillaPosicion != null && CasillaPosicion.lado != uVictima.CasillaPosicion.lado;
  if (!sonEnemigos)
  {
    return;
  }

  string nombreAsesino = NombreUnidadParaLog(this);
  string nombreVictima = NombreUnidadParaLog(uVictima);
  bool enIngles = IdiomaInglesActivo();
  bool enChino = IdiomaChinoActivo();

  string motivoAsesino = enIngles
    ? nombreAsesino + " defeats " + nombreVictima
    : enChino
      ? nombreAsesino + "击败了" + nombreVictima
      : IdiomaPortuguesActivo() ? nombreAsesino + " derrota " + nombreVictima : nombreAsesino + " derrota a " + nombreVictima;
  SumarValentia(2, motivoAsesino);
  OtorgarExperienciaPorBajaSiCorresponde(uVictima, nombreAsesino, nombreVictima, enIngles, enChino);
  ObtenerPersonajeCampania(this)?.SumarEnemigosEliminados();

  LadoManager ladoAliado = null;
  if (BattleManager.Instance != null && CasillaPosicion != null)
  {
    ladoAliado = CasillaPosicion.lado == 1 ? BattleManager.Instance.ladoA : BattleManager.Instance.ladoB;
  }

  if (ladoAliado == null && CasillaPosicion != null && CasillaPosicion.ladoGO != null)
  {
    ladoAliado = CasillaPosicion.ladoGO.GetComponent<LadoManager>();
  }

  if (ladoAliado == null)
  {
    return;
  }

  ladoAliado.ActualizarListaDeUnidadesEnLado();
  List<Unidad> aliadosInspirados = new List<Unidad>(ladoAliado.unidadesLado);
  foreach (Unidad aliado in aliadosInspirados)
  {
    if (aliado == null || aliado == this || aliado.HP_actual <= 0 || !aliado.gameObject.activeInHierarchy)
    {
      continue;
    }

    string nombreAliado = NombreUnidadParaLog(aliado);
    string motivoAliado = enIngles
      ? nombreAliado + " is inspired by " + nombreAsesino + "'s kill"
      : enChino
        ? nombreAliado + "因" + nombreVictima + "被击败而士气大振"
        : IdiomaPortuguesActivo()
          ? nombreAliado + " se inspira com a queda de " + nombreVictima
          : nombreAliado + " se inspira con la baja de " + nombreVictima;
    aliado.SumarValentia(1, motivoAliado, mostrarTextoFlotante: false);
  }
}

private void OtorgarExperienciaPorBajaSiCorresponde(Unidad victima, string nombreAsesino, string nombreVictima, bool enIngles, bool enChino = false)
{
  if (victima == null || CasillaPosicion == null || CasillaPosicion.lado != 2)
  {
    return;
  }

  CampaignManager camp = CampaignManager.Instance;
  AdministradorEscenas admin = camp != null ? camp.scAdministradorEscenas : null;
  if (admin == null)
  {
    return;
  }

  Personaje personajeAsesino = admin.ObtenerPersonajeDesdeUnidad(this);
  if (personajeAsesino == null)
  {
    return;
  }

  int tierVictima = ObtenerTierUnidadEnemiga(victima);
  int expGanada = Mathf.Max(0, tierVictima * 12);
  if (expGanada <= 0)
  {
    return;
  }

  personajeAsesino.RecibirExperiencia(expGanada, combate: true);

  if (BattleManager.Instance != null)
  {
    string logExp = enIngles
      ? $"{nombreAsesino} gains {expGanada} EXP for defeating {nombreVictima} (Tier {tierVictima})."
      : enChino
        ? $"{nombreAsesino}击败{nombreVictima}（{tierVictima} 级），获得 {expGanada} 点经验。"
        : IdiomaPortuguesActivo() ? $"{nombreAsesino} ganha {expGanada} EXP por derrotar {nombreVictima} (Tier {tierVictima})." : $"{nombreAsesino} gana {expGanada} EXP por derrotar a {nombreVictima} (Tier {tierVictima}).";
    BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoCuracion(logExp));
  }
}

private int ObtenerTierUnidadEnemiga(Unidad victima)
{
  if (victima == null)
  {
    return 1;
  }

  IAUnidad ia = victima.GetComponent<IAUnidad>();
  if (ia == null)
  {
    return 1;
  }

  // Compatibilidad: usa "tierunidad" si existe y esta cargado.
  FieldInfo campoTierUnidad = ia.GetType().GetField("tierunidad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
  if (campoTierUnidad != null)
  {
    object valor = campoTierUnidad.GetValue(ia);
    if (valor is int tierUnidad && tierUnidad > 0)
    {
      return tierUnidad;
    }
  }

  return Mathf.Max(1, ia.tierEnemigo);
}

private Personaje ObtenerPersonajeCampania(Unidad unidad)
{
  if (unidad == null)
  {
    return null;
  }

  CampaignManager camp = CampaignManager.Instance;
  AdministradorEscenas admin = camp != null ? camp.scAdministradorEscenas : null;
  return admin != null ? admin.ObtenerPersonajeDesdeUnidad(unidad) : null;
}

private void RegistrarDanioCampania(Unidad uCausante, int danioAplicado)
{
  if (danioAplicado <= 0)
  {
    return;
  }

  ObtenerPersonajeCampania(this)?.SumarDanioRecibido(danioAplicado);

  bool sonEnemigos = uCausante != null
    && uCausante != this
    && uCausante.CasillaPosicion != null
    && CasillaPosicion != null
    && uCausante.CasillaPosicion.lado != CasillaPosicion.lado;

  if (!sonEnemigos)
  {
    return;
  }

  ObtenerPersonajeCampania(uCausante)?.SumarDanioHecho(danioAplicado);
}

  public virtual void AcabaDeHacerDañoA(Unidad uVictima)
  {
     RemoverBuffNombre("Escondido Por Humo");
 
  }

public virtual void FalloAtaqueRecibido(Unidad uOrigen, bool melee)
{
 Unidad unidadRedirigida = ObtenerObjetivoRedirigidoSiCorresponde(uOrigen, this);
 if (unidadRedirigida != null && unidadRedirigida != this)
 {
   unidadRedirigida.FalloAtaqueRecibido(uOrigen, melee);
   return;
 }

 if (modsArmadura != null) { modsArmadura.AlEsquivar(); } // La sombra que sigue
 if (!ConsumirVisualMissAnticipada())
 {
   GetComponent<UnidadCombatFeedbackFx>()?.PlayMissGlint();
   ReproducirAnimacionMiss();
 }
 LlamarReacciones(1, uOrigen, melee);
}
private bool IdiomaInglesActivo()
{
  return TRADU.i != null && TRADU.i.nIdioma == 2;
}

private bool IdiomaChinoActivo()
{
  return TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
}

private bool IdiomaPortuguesActivo()
{
  return TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaPortugues;
}

private string NombreUnidadParaLog(Unidad unidad)
{
  if (unidad == null)
  {
    return string.Empty;
  }

  return TRADU.i != null ? TRADU.i.Traducir(unidad.uNombre) : unidad.uNombre;
}

public virtual void SumarValentia(int cant, string motivo = null, bool mostrarTextoFlotante = true)
{
  if (GetComponent<IAUnidad>() != null || cant == 0)
  {
    return;
  }

  if (cant < 0 && EquipoEfectos.IgnoraPerdidaValentia(this)) { return; } // Temple (accesorio)

  float valentiaInicial = ValentiaP_actual;
  float valentiaFinal = valentiaInicial + cant;
  if (valentiaFinal > mod_maxValentiaP)
  {
    valentiaFinal = mod_maxValentiaP;
  }

  int cambioReal = Mathf.RoundToInt(valentiaFinal - valentiaInicial);
  if (cambioReal == 0)
  {
    return;
  }

  ChequearBuffsDeValentia(valentiaInicial, cambioReal);
  ValentiaP_actual = valentiaFinal;

  bool esGanancia = cambioReal > 0;
  int cambioAbs = Mathf.Abs(cambioReal);
  string etiquetaValentia = IdiomaChinoActivo() ? " 勇气" : " VAL";
  string textoCambioValentia = (esGanancia ? "+" : "-") + cambioAbs + etiquetaValentia;
  Color colorTextoValentia = esGanancia ? ColorValentiaGanada : ColorValentiaPerdida;
  FloatingTextContext contextoTextoValentia = esGanancia ? FloatingTextContext.ValourGain : FloatingTextContext.ValourLoss;

  if (mostrarTextoFlotante)
  {
    _ = GenerarTextoFlotante("<b>" + textoCambioValentia + "</b>", colorTextoValentia, contextoTextoValentia);
  }

  if (scBattleManager != null)
  {
    if (!string.IsNullOrWhiteSpace(motivo))
    {
      string motivoLimpio = motivo.Trim();
      if (motivoLimpio.EndsWith("."))
      {
        motivoLimpio = motivoLimpio.Substring(0, motivoLimpio.Length - 1);
      }

      scBattleManager.EscribirLog(
        CombatLogFormatter.EventoValour(
          motivoLimpio + " (" + (esGanancia ? "+" : "-") + cambioAbs + " VAL)."));
    }
    else
    {
      string nombreUnidad = NombreUnidadParaLog(this);
      string verbo = TRADU.i != null
        ? TRADU.i.Traducir(esGanancia ? " gana " : " pierde ")
        : (esGanancia ? " gana " : " pierde ");
      string sufijoValentia = TRADU.i != null ? TRADU.i.Traducir(" de Valentía.") : " de Valentía.";
      scBattleManager.EscribirLog(
        CombatLogFormatter.EventoValour(nombreUnidad + verbo + cambioAbs + sufijoValentia));
    }
  }

  if (BattleManager.Instance != null)
  {
    UIInfoChar infoChar = BattleManager.Instance.scUIInfoChar;
    if (infoChar != null)
    {
      infoChar.RefrescarSiVisible(this);
    }

    BattleManager.Instance.NotificarCambioValourGlobal();
  }
}

public virtual void AjustarValentiaInicialSinLog(int cant, bool notificarValourGlobal = true)
{
  if (GetComponent<IAUnidad>() != null || cant == 0)
  {
    return;
  }

  float valentiaInicial = ValentiaP_actual;
  float valentiaFinal = valentiaInicial + cant;
  if (valentiaFinal > mod_maxValentiaP)
  {
    valentiaFinal = mod_maxValentiaP;
  }

  int cambioReal = Mathf.RoundToInt(valentiaFinal - valentiaInicial);
  if (cambioReal == 0)
  {
    return;
  }

  ChequearBuffsDeValentia(valentiaInicial, cambioReal);
  ValentiaP_actual = valentiaFinal;

  if (BattleManager.Instance != null)
  {
    if (notificarValourGlobal)
    {
      BattleManager.Instance.NotificarCambioValourGlobal();
    }
  }
}
public virtual void ChequearBuffsDeValentia(float inicial, float cambio)
{ 
  float valorInicial = inicial;
  float valorFinal = inicial + cambio;

     if(valorFinal > mod_maxValentiaP)
      {
        valorFinal = mod_maxValentiaP;
      }
  //Positivos
  #region
  //Motivado--------
  if(valorInicial < 3 && valorFinal >= 3) //Chequea si tiene 3 o mas valentia al haber tenido menos antes
  {
     AplicarMotivado();
  }
  if(valorInicial >= 3 && valorFinal < 3) 
  {
      
       Buff[] buffs = gameObject.GetComponents<Buff>();
       foreach(Buff buff in buffs)
       {
        if(buff.buffNombre == "Motivado"){ buff.RemoverBuff(this); }
   
       }
  }
  //Motivado fin--------

  //Eufórico--------
  if(valorInicial < 5 && valorFinal >= 5) //Chequea si tiene 5 o mas valentia al haber tenido menos antes
  {
    AplicarEuforico();
  }
  if(valorInicial >= 5 && valorFinal < 5) 
  {
      
       Buff[] buffs = gameObject.GetComponents<Buff>();
       foreach(Buff buff in buffs)
       {
        if(buff.buffNombre == "Euforia"){ buff.RemoverBuff(this); }
   
       }
  }
  //Euforia fin--------
  #endregion

  //Negativos
   #region
  //Desmotivado--------
  if(valorInicial > -3 && valorFinal <= -3) 
  {
    AplicarDesmotivado();
  }
  if(valorInicial <= -3 && valorFinal > -3) 
  {
      
       Buff[] buffs = gameObject.GetComponents<Buff>();
       foreach(Buff buff in buffs)
       {
        if(buff.buffNombre == "Desmotivado"){ buff.RemoverBuff(this); }
   
       }
  }
  //Motivado fin--------

  //Desesperanzado--------
  if(valorInicial > -5 && valorFinal <= -5) //Chequea si tiene 5 o mas valentia al haber tenido menos antes
  {
     AplicarDesesperanzado();
  }
  if(valorInicial <= -5 && valorFinal > -5) 
  {
      
       Buff[] buffs = gameObject.GetComponents<Buff>();
       foreach(Buff buff in buffs)
       {
        if(buff.buffNombre == "Desesperanzado"){ buff.RemoverBuff(this); }
   
       }
  }
  //Euforia fin--------
  #endregion

}


public virtual void AplicarMotivado()
{
 /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
       Buff motivado = new Buff();
       motivado.buffNombre = "Motivado";
       motivado.suprimeTextoFlotante = true;
       motivado.ocultarEnBarraVida = true;
       motivado.boolfDebufftBuff = true;
       motivado.DuracionBuffRondas = -1;
       motivado.cantTsMental += 2;
       motivado.cantTsFortaleza += 1;
       motivado.cantTsReflejos += 1;
       motivado.AplicarBuff(this);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(motivado, gameObject);
}
public virtual void AplicarDesmotivado()
{
   /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
       Buff motivado = new Buff();
       motivado.buffNombre = "Desmotivado";
       motivado.suprimeTextoFlotante = true;
       motivado.ocultarEnBarraVida = true;
       motivado.boolfDebufftBuff = false;
       motivado.DuracionBuffRondas = -1;
       motivado.cantTsMental -= 2;
       motivado.cantTsFortaleza -= 1;
       motivado.cantTsReflejos -= 1;
       motivado.AplicarBuff(this);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(motivado, gameObject);
}
public virtual void AplicarEuforico()
{
   /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
       Buff motivado = new Buff();
       motivado.buffNombre = "Euforia";
       motivado.suprimeTextoFlotante = true;
       motivado.ocultarEnBarraVida = true;
       motivado.boolfDebufftBuff = true;
       motivado.DuracionBuffRondas = -1;
       motivado.cantAtFue += 1;
       motivado.cantAtPod += 1;
       motivado.cantAtAgi += 1;
       motivado.AplicarBuff(this);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(motivado, gameObject);
}
public virtual void AplicarDesesperanzado()
{
      /////////////////////////////////////////////
      //BUFF ---- Así se aplica un buff/debuff
       Buff motivado = new Buff();
       motivado.buffNombre = "Desesperanzado";
       motivado.suprimeTextoFlotante = true;
       motivado.ocultarEnBarraVida = true;
       motivado.boolfDebufftBuff = false;
       motivado.DuracionBuffRondas = -1;
       motivado.cantAtFue -= 1;
       motivado.cantAtPod -= 1;
       motivado.cantAtAgi -= 1;
       motivado.AplicarBuff(this);
      // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
      Buff buffComponent = ComponentCopier.CopyComponent(motivado, gameObject);
}

 
  private int ReservarSlotTextoFlotante(float lifetime)
  {
    float now = Time.time;
    for (int i = 0; i < floatingTextSlotExpiries.Count; i++)
    {
      if (floatingTextSlotExpiries[i] <= now)
      {
        floatingTextSlotExpiries[i] = now + lifetime;
        return i;
      }
    }

    int maxSlots = Mathf.Max(1, floatingTextMaxSlots);
    if (floatingTextSlotExpiries.Count < maxSlots)
    {
      floatingTextSlotExpiries.Add(now + lifetime);
      return floatingTextSlotExpiries.Count - 1;
    }

    int reuseIndex = 0;
    float earliestExpiry = floatingTextSlotExpiries[0];
    for (int i = 1; i < floatingTextSlotExpiries.Count; i++)
    {
      if (floatingTextSlotExpiries[i] < earliestExpiry)
      {
        earliestExpiry = floatingTextSlotExpiries[i];
        reuseIndex = i;
      }
    }

    floatingTextSlotExpiries[reuseIndex] = now + lifetime;
    return reuseIndex;
  }

  private float ObtenerDuracionTextoFlotante(FloatingTextAnimator animator, FloatingTextContext contexto)
  {
    if (animator != null)
    {
      float lifetime = animator.GetLifetime(contexto);
      if (lifetime > 0f)
      {
        return lifetime;
      }
    }

    return floatingTextSlotLifetimeFallback;
  }
  private float CalcularIntervaloTextoFlotante(float now)
  {
    float baseInterval = Mathf.Max(0f, floatingTextMinInterval);
    if (baseInterval <= 0f)
    {
      return 0f;
    }

    float tiempoPendiente = Mathf.Max(0f, nextFloatingTextTime - now);
    int textosPendientes = Mathf.CeilToInt(tiempoPendiente / baseInterval);
    if (textosPendientes < Mathf.Max(1, floatingTextCrowdThreshold))
    {
      return baseInterval;
    }

    float extra = (textosPendientes - floatingTextCrowdThreshold + 1) * Mathf.Max(0f, floatingTextCrowdIntervalStep);
    extra = Mathf.Clamp(extra, 0f, Mathf.Max(0f, floatingTextCrowdExtraIntervalMax));
    return baseInterval + extra;
  }

  // Y (en unidades del canvas de la unidad) donde un texto nuevo no pisa a ninguno de los activos, ni ahora ni mientras ambos suben.
  private float CalcularYLibreTextoFlotante(float yBase, float altura, float velocidad, float duracion, float now)
  {
    textosFlotantesActivos.RemoveAll(e => e.fin <= now);
    float y = yBase;
    for (int pasada = 0; pasada <= textosFlotantesActivos.Count; pasada++)
    {
      bool movido = false;
      for (int i = 0; i < textosFlotantesActivos.Count; i++)
      {
        TextoFlotanteActivo e = textosFlotantesActivos[i];
        float restante = Mathf.Min(e.fin - now, duracion, VentanaAntisolapeTextoFlotante);
        float sep = (e.altura + altura) * 0.5f * (1f + MargenTextoFlotante);
        float yEnAhora = e.yBase + e.velocidad * (now - e.inicio);
        float minimoSobre = yEnAhora + sep + Mathf.Max(0f, (e.velocidad - velocidad) * restante);
        float maximoBajo = yEnAhora - sep - Mathf.Max(0f, (velocidad - e.velocidad) * restante);
        if (y < minimoSobre && y > maximoBajo)
        {
          y = minimoSobre;
          movido = true;
        }
      }

      if (!movido) { break; }
    }

    return y;
  }

  public async Task GenerarTextoFlotante(string txString, Color color, FloatingTextContext contexto = FloatingTextContext.Generic, TextMeshProUGUI overrideText = null)
  {
    if (DebeSuprimirTextoFlotantePorEscondidoIA() || string.IsNullOrWhiteSpace(txString))
    {
      return;
    }

    // Pequena espera para escalonar textos y evitar solapamientos
    float delaySeconds = 0f;
    if (floatingTextMinInterval > 0f)
    {
      float now = Time.time;
      float intervaloActual = CalcularIntervaloTextoFlotante(now);
      if (now < nextFloatingTextTime)
      {
        delaySeconds = nextFloatingTextTime - now;
      }
      nextFloatingTextTime = Mathf.Max(nextFloatingTextTime, now) + intervaloActual;
    }

    if (delaySeconds > 0f)
    {
      int delayMs = Mathf.CeilToInt(delaySeconds * 1000f);
      await BattleManager.DelayCombateAsync(delayMs);
    }

    // Estimaciones del texto (prefab) para ubicarlo sin solaparse con los que ya estan en el aire.
    bool antisolape = !apilarTextosFlotantes && overrideText == null && scUnidadCanvas != null && scUnidadCanvas.PrefabtxtDaño != null;
    float alturaAntisolape = 0f;
    float velocidadAntisolape = 0f;
    float duracionAntisolape = 0f;
    float yBasePrefabAntisolape = 0f;
    if (antisolape)
    {
      GameObject prefabTexto = scUnidadCanvas.PrefabtxtDaño;
      TextMeshProUGUI tmpPrefab = prefabTexto.GetComponent<TextMeshProUGUI>();
      FloatingTextAnimator animPrefab = prefabTexto.GetComponent<FloatingTextAnimator>();
      RectTransform rectPrefab = prefabTexto.GetComponent<RectTransform>();
      antisolape = tmpPrefab != null && animPrefab != null && rectPrefab != null;
      if (antisolape)
      {
        alturaAntisolape = tmpPrefab.fontSize * FactorAlturaTextoFlotante;
        velocidadAntisolape = animPrefab.GetVerticalSpeed(contexto);
        duracionAntisolape = ObtenerDuracionTextoFlotante(animPrefab, contexto);
        yBasePrefabAntisolape = rectPrefab.anchoredPosition.y;

        // Si la pila ya esta llena, espera un instante a que suban los anteriores en vez de apilar sin limite.
        float alturaMaximaPila = alturaAntisolape * Mathf.Max(1, floatingTextMaxSlots);
        float esperado = 0f;
        while (esperado < EsperaMaximaApiladoTextoFlotante
          && CalcularYLibreTextoFlotante(yBasePrefabAntisolape, alturaAntisolape, velocidadAntisolape, duracionAntisolape, Time.time) - yBasePrefabAntisolape > alturaMaximaPila)
        {
          await BattleManager.DelayCombateAsync(50);
          esperado += 0.05f;
          if (this == null) { return; }
        }
      }
    }

    // Instancia el nuevo objeto
    TextMeshProUGUI txtMesh = overrideText;
    GameObject goTextoFlotante = null;

    if (txtMesh == null || txtMesh.gameObject == null)
    {
      if (scUnidadCanvas != null && scUnidadCanvas.PrefabtxtDaño != null && scUnidadCanvas.unidadCanvas != null)
      {
        goTextoFlotante = Instantiate(scUnidadCanvas.PrefabtxtDaño, scUnidadCanvas.unidadCanvas.transform, false);
        txtMesh = goTextoFlotante.GetComponent<TextMeshProUGUI>();
      }
    }
    else
    {
      goTextoFlotante = txtMesh.gameObject;
      if (!goTextoFlotante.activeSelf)
      {
        goTextoFlotante.SetActive(true);
      }
    }

    if (txtMesh != null)
    {
      txtMesh.richText = true;
      if (txString.Contains("<sprite") && BattleManager.Instance != null && BattleManager.Instance.SpriteAssetCombate != null)
      {
        TextoIconosCombate.NormalizarSpriteAsset(BattleManager.Instance.SpriteAssetCombate);
        txtMesh.spriteAsset = BattleManager.Instance.SpriteAssetCombate;
      }

      txtMesh.text = txString;
      txtMesh.color = color;
    }

    FloatingTextAnimator animator = goTextoFlotante != null ? goTextoFlotante.GetComponent<FloatingTextAnimator>() : null;
    RectTransform rectTransform = goTextoFlotante != null ? goTextoFlotante.GetComponent<RectTransform>() : null;
    if (rectTransform != null)
    {
      Vector2 basePosition = rectTransform.anchoredPosition;
      if (animator != null)
      {
        basePosition = animator.GetInitialBasePosition();
      }

      if (bGrande && TryGetComponent(out LamentosAspecto2D dosel) && dosel.Visible && rectTransform.parent)
      {
        Vector2 destino = rectTransform.parent.InverseTransformPoint(dosel.CentroTexto);
        basePosition = rectTransform.anchoredPosition + destino - (Vector2)rectTransform.localPosition;
      }

      if (apilarTextosFlotantes)
      {
        float lifetime = ObtenerDuracionTextoFlotante(animator, contexto);
        int slotIndex = ReservarSlotTextoFlotante(lifetime);
        basePosition += Vector2.up * (floatingTextSlotSpacing * slotIndex);
      }
      else if (antisolape && animator != null)
      {
        float ahora = Time.time;
        float yLibre = CalcularYLibreTextoFlotante(basePosition.y, alturaAntisolape, velocidadAntisolape, duracionAntisolape, ahora);
        textosFlotantesActivos.Add(new TextoFlotanteActivo
        {
          inicio = ahora,
          fin = ahora + duracionAntisolape,
          yBase = yLibre,
          velocidad = velocidadAntisolape,
          altura = alturaAntisolape
        });
        basePosition.y = yLibre;
      }

      if (animator != null)
      {
        animator.SetBasePosition(basePosition);
      }
      else
      {
        rectTransform.anchoredPosition = basePosition;
      }
    }

    if (animator != null)
    {
      animator.Play(txString, color, contexto);
    }
    else if (TextoFlotanteManager.Instance != null && overrideText == null)
    {
      TextoFlotanteManager.Instance.GenerarTextoFlotante(txString, color, contexto);
    }
  }

  public void MostrarRotuloHabilidadIA(string txString, Color color, float duracion = 1.8f)
  {
    if (string.IsNullOrWhiteSpace(txString) || DebeSuprimirTextoFlotantePorEscondidoIA())
    {
      return;
    }

    string textoFormateado = txString.Trim().ToUpperInvariant();

    RectTransform anclajeRotulo = scUnidadCanvas != null ? scUnidadCanvas.barraVida : null;
    if (RotuloHabilidadEnemigaUI.Mostrar(this, anclajeRotulo, textoFormateado, color, duracion))
    {
      return;
    }

    if (scUnidadCanvas != null)
    {
      scUnidadCanvas.MostrarRotuloHabilidadIA(textoFormateado, color, duracion);
      return;
    }

    _ = GenerarTextoFlotante("<b>" + textoFormateado + "</b>", color, FloatingTextContext.Generic);
  }


public void RecibirCuracion(float curacion, bool magica)
{
  
 //Cada stack de sangrado previene 2 de curación y se elimina
 float curaFinal = curacion;
  curaFinal -= Mathf.Max(estado_sangrado, 0)*2;
 curaFinal -= tejidoCuracMagica; //Resta el tejido curativo mágico
 if(curaFinal > 0){ curaFinal *= EquipoEfectos.FactorCuracionRecibida(this); } //Curacion recibida de equipo
 if(curaFinal < 0 ){ curaFinal = 0;}

  if (estado_sangrado > 0)
  {
    estado_sangrado -= (int)(curacion/2);
    if (estado_sangrado < 0) { estado_sangrado = 0; }
  }

 
 if(curaFinal > 0 && HP_actual < mod_maxHP)
 { 
  float vidaAntes = HP_actual;
  RegistrarVidaMinimaDeCombate();
  HP_actual += (int)curaFinal;
 if(HP_actual > mod_maxHP){HP_actual = mod_maxHP; }
  if (HP_actual > vidaAntes)
  {
    MostrarBarraVidaTemporalmente();
  }
  RuntimeAnalytics.TrackCombatHealing(HP_actual - vidaAntes, this);
  GenerarTextoFlotante(TRADU.i.Traducir("Cura ")+(int)curaFinal, Color.green, FloatingTextContext.Heal);
  scBattleManager.EscribirLog(CombatLogFormatter.EventoCuracion(uNombre+TRADU.i.Traducir(" recibe <color=#11c66b>") +curaFinal+TRADU.i.Traducir("</color> de curación.")));

  if(magica){ tejidoCuracMagica += (int)curaFinal/5;} //Cada 5 curación mágica se suma 1 de residuo tejido curativo que previene 1 de futuras curaciones.
 }

 ActualizarBarraVidaPropia();
 
 

}

  private float vidaMinimaPersistente = float.PositiveInfinity;

  public void IniciarRegistroVidaCampania(float vidaDeEntrada)
  {
    vidaMinimaPersistente = Mathf.Min(vidaDeEntrada, VidaActualSinBonosDeCombate());
  }

  private float VidaActualSinBonosDeCombate()
  {
    return HP_actual - ObtenerBonusVidaPorFuerzaActual() - bonusVidaArmaduraAplicado;
  }

  private void RegistrarVidaMinimaDeCombate()
  {
    if (!float.IsPositiveInfinity(vidaMinimaPersistente))
      vidaMinimaPersistente = Mathf.Min(vidaMinimaPersistente, VidaActualSinBonosDeCombate());
  }

  public float ObtenerVidaMinimaParaCampania()
  {
    return Mathf.Min(vidaMinimaPersistente, VidaActualSinBonosDeCombate());
  }

  public float ObtenerVidaPrestadaPorCuracion()
  {
    if (float.IsPositiveInfinity(vidaMinimaPersistente) || HP_actual < 1f) return 0f;
    return Mathf.Clamp(VidaActualSinBonosDeCombate() - Mathf.Max(1f, vidaMinimaPersistente), 0f, HP_actual);
  }

  public void ActualizarBarraVidaPropia()
  {
    RegistrarVidaMinimaDeCombate();
    if (scUnidadCanvas != null && scUnidadCanvas.barraVida != null && mod_maxHP > 0f)
    {
      // float ratio = Mathf.Clamp01(HP_actual / mod_maxHP);
      //scUnidadCanvas.barraVida.value = ratio;
    }

    if (BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
    {
      BattleManager.Instance.scUIInfoChar.RefrescarSiVisible(this);
    }
  
    
}

private bool yaMurio = false;
private bool yaSeRetiro = false;
private void UnidadMuerePorDanio(Unidad causante)
{
  if (!yaMurio)
  {
    GetComponent<ReaccionEfigieAnimada>()?.RegistrarCausanteMortal(causante);
    GetComponent<SuerteAlMorir>()?.NotificarMuerteAcreditada(this, causante);
  }
  UnidadMuere();
}

public void UnidadMuere()
{  
  if(!yaMurio)
  {
   Casilla casillaMuerte = CasillaPosicion;
   yaMurio = true;
   EquipoEfectos.RegistrarMuerte(this, casillaMuerte);
   BitacoraArchivo.RegistrarMuerteEnemigo(this); // Bestiario
   RuntimeAnalytics.TrackUnitDown(this);
   MilicianoEnCombate.NotificarMuerte(this); // baja permanente si es un miliciano propio (idempotente)
   ObtenerPersonajeCampania(this)?.SumarVecesDerribado();
   CancelarMovimientoPendiente();
   GenerarTextoFlotante(TRADU.i.Traducir("Muerto"), new Color(0.35f, 0.35f, 0.35f), FloatingTextContext.Resist);

   if (scBattleManager != null)
   {
     scBattleManager.OnRondaNueva  -= BattleManager_OnRondaNueva;
     scBattleManager.RemoverUnidadDeOrdenTurno(this);
   }
   if (casillaMuerte != null && casillaMuerte.ladoGO != null)
   {
     casillaMuerte.ladoGO.GetComponent<LadoManager>().unidadesLado.Remove(this);
   }
   AccionP_actual = 0;
   
   LlamarReacciones(3,this, false); //Reacciones al morir
   

   if (BattleManager.Instance != null && BattleManager.Instance.scUIBarraOrdenTurno != null)
   {
     BattleManager.Instance.scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();
   }
  
   if(BattleManager.Instance != null && BattleManager.Instance.unidadActiva == this && gameObject.GetComponent<IAUnidad>() == null)
   {
    BattleManager.Instance.TerminarTurno(); //termina el turno del personaje no IA que muera
   }
   
   ReproducirAnimacionMorir();
   
   if (casillaMuerte != null && casillaMuerte.lado == 2) // Penaliza valentía de aliados del jugador al caer un aliado.
   {
     bool caidoEraIAAliada = GetComponent<IAUnidad>() != null;
     int perdidaValentia = caidoEraIAAliada ? -1 : -3;
     bool enIngles = IdiomaInglesActivo();
     bool enChino = IdiomaChinoActivo();
     string nombreCaido = NombreUnidadParaLog(this);

     foreach (Unidad aliado in BattleManager.Instance.ladoB.GetComponent<LadoManager>().unidadesLado)
     {
       if (aliado == null || aliado.gameObject == gameObject || aliado.HP_actual <= 0)
       {
         continue;
       }

       string nombreAliado = NombreUnidadParaLog(aliado);
       string motivo = enIngles
         ? nombreAliado + " loses morale after " + nombreCaido + " falls"
         : enChino
           ? nombreAliado + "目睹" + nombreCaido + "倒下而士气低落"
           : IdiomaPortuguesActivo() ? nombreAliado + " perde o ânimo com a queda de " + nombreCaido : nombreAliado + " pierde ánimo al caer " + nombreCaido;
       aliado.SumarValentia(perdidaValentia, motivo, mostrarTextoFlotante: false);
     }

     CampaignManager campTraits = CampaignManager.Instance;
     AdministradorEscenas adminTraits = campTraits != null ? campTraits.scAdministradorEscenas : null;
     Personaje personajeCaido = adminTraits != null ? adminTraits.ObtenerPersonajeAliadoSeleccionadoPorUnidad(this) : null;
     if (campTraits != null && !caidoEraIAAliada && personajeCaido != null && personajeCaido.TieneRasgo(PersonajeTraitCatalog.TraitAdmirado))
     {
       campTraits.CambiarEsperanzaActual(-15);
       int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
       string mensajeAdmirado = idiomaTrait switch
       {
         TRADU.IdiomaIngles => personajeCaido.sNombre + " falls in battle. -15 Hope.",
         TRADU.IdiomaPortugues => personajeCaido.sNombre + " cai em batalha. -15 de Esperança.",
         _ => personajeCaido.sNombre + " cae en combate. -15 Esperanza."
       };
       campTraits.EscribirLog("-" + mensajeAdmirado);
     }
     adminTraits?.ProcesarTraitVengativoPorAliadoCaido(this);
     adminTraits?.RefrescarTraitsComposicionAliada();
   }
   
   LiberarCasillasOcupadas();
   Invoke("DesactivarGOconDelay", 1.4f); 


    string nombreUnidadLog = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
    if(casillaMuerte != null && casillaMuerte.lado == 1)
    {
          scBattleManager.EscribirLog(CombatLogFormatter.EventoMuerte($"<color=#d92b08>{nombreUnidadLog}{TRADU.i.Traducir(" muere.")}</color>"));

    }
    else
    {
          scBattleManager.EscribirLog(CombatLogFormatter.EventoMuerte($"{nombreUnidadLog}{TRADU.i.Traducir(" muere.")}"));
    }

    if (casillaMuerte != null && casillaMuerte.lado == 1)
    {
      // Sin el Árbol, sus raíces y todo lo que invocó caen con él: el combate termina.
      if (uNombre == "Árbol de los Lamentos") scBattleManager.DerrumbarBandoEnemigo(this);
      scBattleManager.EnviarSiguienteRefuerzoEnemigoSiCampoVacio();
    }


    ChequearEsteror();

  }
}

void ChequearEsteror()
{






}

public bool RetirarseDeBatallaPorMoral()
{
  if (yaMurio || yaSeRetiro)
  {
    return false;
  }

  Casilla casillaRetirada = CasillaPosicion;
  yaSeRetiro = true;
  CancelarMovimientoPendiente();

  if (scBattleManager != null)
  {
    scBattleManager.OnRondaNueva -= BattleManager_OnRondaNueva;
    scBattleManager.RemoverUnidadDeOrdenTurno(this);
  }

  if (casillaRetirada != null && casillaRetirada.ladoGO != null)
  {
    LadoManager lado = casillaRetirada.ladoGO.GetComponent<LadoManager>();
    if (lado != null)
    {
      lado.unidadesLado.Remove(this);
    }

    LiberarCasillasOcupadas();
  }

  CasillaPosicion = null;
  casillaOrigenEnMovimiento = null;

  AccionP_actual = 0;

  if (BattleManager.Instance != null)
  {
    if (BattleManager.Instance.scUIBarraOrdenTurno != null)
    {
      BattleManager.Instance.scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();
    }
  }

  if (retiradaPorMoralCoroutine != null)
  {
    StopCoroutine(retiradaPorMoralCoroutine);
  }

  retiradaPorMoralCoroutine = StartCoroutine(AnimarRetiradaPorMoral(casillaRetirada));

  return true;
}

IEnumerator AnimarRetiradaPorMoral(Casilla casillaRetirada)
{
  Vector3 posicionInicial = transform.position;
  int ladoRetirada = casillaRetirada != null ? casillaRetirada.lado : 0;
  float direccionX = ladoRetirada == 1 ? DistanciaRetiradaPorMoralX : -DistanciaRetiradaPorMoralX;
  Vector3 posicionFinal = posicionInicial + new Vector3(direccionX, 0f, 0f);

  RectTransform rectTransformImagen = uImage != null ? uImage.rectTransform : null;
  Vector3 escalaOriginalImagen = rectTransformImagen != null ? rectTransformImagen.localScale : Vector3.one;
  Color colorOriginalImagen = ObtenerColorBaseImagenUnidad();
  LookAtCamera lookAtCamera = uImage != null ? uImage.GetComponentInParent<LookAtCamera>() : null;
  LookAtCameraNOX lookAtCameraNOX = uImage != null ? uImage.GetComponentInParent<LookAtCameraNOX>() : null;
  bool usaBillboard = lookAtCamera != null || lookAtCameraNOX != null;
  bool invertOriginalLookAt = lookAtCamera != null && lookAtCamera.invert;
  bool invertOriginalLookAtNOX = lookAtCameraNOX != null && lookAtCameraNOX.invert;

  if (poseController != null)
  {
    poseController.OnStartMove();
  }

  if (lookAtCamera != null)
  {
    lookAtCamera.invert = !invertOriginalLookAt;
  }

  if (lookAtCameraNOX != null)
  {
    lookAtCameraNOX.invert = !invertOriginalLookAtNOX;
  }

  if (rectTransformImagen != null)
  {
    rectTransformImagen.localScale = new Vector3(
      usaBillboard ? escalaOriginalImagen.x : Mathf.Abs(escalaOriginalImagen.x) * (direccionX < 0f ? -1f : 1f),
      escalaOriginalImagen.y,
      escalaOriginalImagen.z);
  }

  float tiempo = 0f;
  while (tiempo < DuracionRetiradaPorMoral)
  {
    tiempo += Time.deltaTime;
    float progreso = Mathf.Clamp01(tiempo / DuracionRetiradaPorMoral);
    float suavizado = Mathf.SmoothStep(0f, 1f, progreso);

    transform.position = Vector3.Lerp(posicionInicial, posicionFinal, suavizado);

    if (uImage != null)
    {
      Color color = colorOriginalImagen;
      color.a = Mathf.Lerp(colorOriginalImagen.a, 0f, Mathf.Clamp01((progreso - 0.35f) / 0.65f));
      EstablecerColorBaseImagenUnidad(color);
    }

    yield return null;
  }

  transform.position = posicionFinal;

  if (poseController != null)
  {
    poseController.OnStopMove();
  }

  if (rectTransformImagen != null)
  {
    rectTransformImagen.localScale = escalaOriginalImagen;
  }

  if (lookAtCamera != null)
  {
    lookAtCamera.invert = invertOriginalLookAt;
  }

  if (lookAtCameraNOX != null)
  {
    lookAtCameraNOX.invert = invertOriginalLookAtNOX;
  }

  if (uImage != null)
  {
    EstablecerColorBaseImagenUnidad(colorOriginalImagen);
  }

  retiradaPorMoralCoroutine = null;
  gameObject.SetActive(false);

  if (BattleManager.Instance != null)
  {
    BattleManager.Instance.ChequearFinBatalla();
  }
}

void DesactivarGOconDelay()
{
  if (scBattleManager != null)
  {
    scBattleManager.RemoverUnidadDeOrdenTurno(this);
  }

  LiberarCasillasOcupadas();

  if (BattleManager.Instance != null && BattleManager.Instance.scUIBarraOrdenTurno != null)
  {
    BattleManager.Instance.scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();
  }
  gameObject.SetActive(false);

  if (BattleManager.Instance != null)
  {
    BattleManager.Instance.ChequearFinBatalla();
  }
}

// Deterioro adicional de Defensa (armas procedurales). Respeta el mismo tope por ronda (-3) que el deterioro normal.
public void AplicarDeterioroDefensaExtra(int cant)
{
     if (cant <= 0 || Defensa_AtaquesRepetidosRonda >= 3) { return; }
     Defensa_AtaquesRepetidosRonda = Mathf.Min(3, Defensa_AtaquesRepetidosRonda + cant);
}

public void AplicarDebuffPorAtaquesreiterados(int cant)
{
     Unidad unidadRedirigida = ObtenerObjetivoRedirigidoSiCorresponde(null, this);
     if (unidadRedirigida != null && unidadRedirigida != this)
     {
       unidadRedirigida.AplicarDebuffPorAtaquesreiterados(cant);
       return;
     }

     if(Defensa_AtaquesRepetidosRonda < 3) //Aplica el debuff al objetivo, que al ser atacado pierde 1 defensa por la ronda 
     {
       Defensa_AtaquesRepetidosRonda += cant;
     }
}

public static void RegistrarRedireccionAtaque(Unidad atacante, Unidad objetivoOriginal, Unidad objetivoReal)
{
  redireccionAtaqueAtacante = atacante;
  redireccionAtaqueObjetivoOriginal = objetivoOriginal;
  redireccionAtaqueObjetivoReal = objetivoReal;
}

public static void LimpiarRedireccionAtaque()
{
  redireccionAtaqueAtacante = null;
  redireccionAtaqueObjetivoOriginal = null;
  redireccionAtaqueObjetivoReal = null;
}

public static Unidad ObtenerObjetivoRedirigidoSiCorresponde(Unidad atacante, Unidad objetivoInvocado)
{
  if (objetivoInvocado == null || redireccionAtaqueObjetivoOriginal == null || redireccionAtaqueObjetivoReal == null)
  {
    return null;
  }

  if (objetivoInvocado != redireccionAtaqueObjetivoOriginal)
  {
    return null;
  }

  if (atacante != null && redireccionAtaqueAtacante != null && atacante != redireccionAtaqueAtacante)
  {
    return null;
  }

  return redireccionAtaqueObjetivoReal;
}

public float ObtenerdefensaActual()
{
  SincronizarEscaladosPorAtributos();
  float defensa = mod_Defensa - Defensa_AtaquesRepetidosRonda + estado_evasion;
  if (modsArmadura != null) { defensa += modsArmadura.BonusDefensaDesesperada(); } // Defensa desesperada (Vida < 50%)
  defensa += EquipoEfectos.BonusDefensa(this); // auras y efectos de accesorios

  if(estado_aturdido  > 0){ defensa -=5; defensa -= estado_evasion;}
  if(estado_congelado > 0){ defensa -=2; defensa -= estado_evasion;}


  return defensa;
}
public float ObtenerArmaduraActual()
{
   
    float res = mod_Armadura - estado_armaduraModificador - estado_acido + estado_congelado*2 + EquipoEfectos.BonusArmadura(this);
    
    if(res < 0){res = 0;}

    return res;
}

public float ObtenerArmaduraEfectivaContraAtaque(Unidad uCausante)
{
    float armaduraBase = ObtenerArmaduraActual();
    if (uCausante == null)
    {
      return armaduraBase;
    }

    int penetracionEquipo = Mathf.Max(0, uCausante.PenetracionTotalEquipo());
    int penetracionHabilidad = Mathf.Max(0, uCausante.penetracionArmaduraHabilidadActual);
    int penetracionTotal = penetracionEquipo + penetracionHabilidad;
    if (penetracionTotal <= 0)
    {
      return armaduraBase;
    }

    float armaduraEfectiva = armaduraBase - penetracionTotal;
    if (armaduraEfectiva < 0)
    {
      armaduraEfectiva = 0;
    }

    return armaduraEfectiva;
}

// Resistencia elemental directa en porcentaje (pedido de Pablo, 2026-12-12): cada punto vale 5% menos de daño;
// en negativo (debilidad) cada punto es 5% mas de daño. Tope +/-75%. Si el golpe hace daño, la resistencia deja
// al menos 1 y la debilidad suma al menos 1 de daño extra. Despues se aplica la resistencia elemental general (%) de armadura.
public const int PorcentajePorPuntoResistenciaElementalInt = 5;
public const float PorcentajePorPuntoResistenciaElemental = PorcentajePorPuntoResistenciaElementalInt;
public const float TopePorcentajeResistenciaElemental = 75f;

public static float PorcentajeResistenciaElemental(float puntos)
{
  return Mathf.Clamp(puntos * PorcentajePorPuntoResistenciaElemental, -TopePorcentajeResistenciaElemental, TopePorcentajeResistenciaElemental);
}

public static float AplicarResistenciaElementalDirecta(float danio, float puntos)
{
  if (danio <= 0f)
  {
    return danio;
  }

  float pct = PorcentajeResistenciaElemental(puntos);
  if (Mathf.Approximately(pct, 0f))
  {
    return danio;
  }

  float resultado = Mathf.Floor(danio * (1f - pct / 100f) + 0.5f);
  return pct > 0f ? Mathf.Max(1f, resultado) : Mathf.Max(danio + 1f, resultado);
}

// Texto de una resistencia total de unidad (con tope), p. ej. "15%", "-10%" (o "+15%" con signo).
public static string TextoPorcentajeResistenciaElemental(float puntos, bool conSigno)
{
  int pct = Mathf.RoundToInt(PorcentajeResistenciaElemental(puntos));
  return (conSigno && pct > 0 ? "+" : string.Empty) + pct + "%";
}

// Texto de un bonus o penalizador de resistencia (sin tope), p. ej. "+10%" para +2 puntos.
public static string TextoBonusResistenciaElemental(float puntos)
{
  int pct = Mathf.RoundToInt(puntos * PorcentajePorPuntoResistenciaElemental);
  return (pct > 0 ? "+" : string.Empty) + pct + "%";
}

public float ObtenerResistenciaA(int tipo)
{
   SincronizarEscaladosPorAtributos();
   float res = 0;
   switch(tipo)
   {
     case 1: res = mod_ResFuego; break; //Fuego
     case 2: res = mod_ResHielo; break; //Hielo
     case 3: res = mod_ResRayo; break; //Rayo
     case 4: res = mod_ResAcido; break; //Ácido
     case 5: res = mod_ResArcano; break; //Arcano
     case 6: res = mod_ResNecro; break; //Necro
     case 7: res = mod_ResDivino; break; //Divino
   }
     
    res += EquipoEfectos.BonusResistenciaDirecta(this, tipo);
    res -= estado_ResistenciasReducidas;
    

    return res ;
}

public int CalcularDanioFinalPreview(float danio, int tipoDanio, Unidad uCausante, int penetracionHabilidad, bool usarMaximoBonusElemental)
{
    if (EstadoReliquia.DanioJuramentada(uCausante, this)) danio *= 1.15f;
  if (estado_invulnerable > 0 || danio <= 0f)
  {
    return 0;
  }

  float mitigacion = 0f;
  if (tipoDanio >= 1 && tipoDanio <= 3)
  {
    int penetracionTotal = Mathf.Max(0, penetracionHabilidad)
      + (uCausante != null ? Mathf.Max(0, uCausante.PenetracionTotalEquipo()) : 0);
    mitigacion = Mathf.Max(0f, ObtenerArmaduraActual() - penetracionTotal);
  }
  else if (tipoDanio >= 4 && tipoDanio <= 9)
  {
    mitigacion = ObtenerResistenciaA(tipoDanio - 3);
  }
  else if (tipoDanio == 11)
  {
    mitigacion = ObtenerResistenciaA(7);
  }

  float danioPrincipal = tipoDanio >= 4
    ? AplicarResistenciaElementalDirecta(danio, mitigacion)
    : Mathf.Max(0f, danio - mitigacion);
  danioPrincipal = AplicarResistenciaElementalGeneral(danioPrincipal, tipoDanio);
  if (esEtereo && tipoDanio < 4)
  {
    danioPrincipal *= 0.5f;
  }
  danioPrincipal = Mathf.Max(0f, danioPrincipal - barreraDeDanio);

  int danioTotal = (int)danioPrincipal;
  bool soloBonus = (inmunidad_Fuego && tipoDanio == 4) ||
      (this is IAUnidadEspectroBosque espectro && espectro.EsInvulnerableAFisico(tipoDanio));
  int primerElemento = 0;
  if (soloBonus)
    danioTotal = 0;
  if (uCausante != null)
  {
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_acido, 7, usarMaximoBonusElemental, ref primerElemento);
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_arcano, 8, usarMaximoBonusElemental, ref primerElemento);
    if (!inmunidad_Fuego) danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_fuego, 4, usarMaximoBonusElemental, ref primerElemento);
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_hielo, 5, usarMaximoBonusElemental, ref primerElemento);
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_necro, 9, usarMaximoBonusElemental, ref primerElemento);
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_rayo, 6, usarMaximoBonusElemental, ref primerElemento);
    danioTotal += CalcularBonusElementalPreview(uCausante.bonusdam_divino, 11, usarMaximoBonusElemental, ref primerElemento);
  }

  AplicarMitigacionDefensivaAlDanioRecibido(soloBonus ? primerElemento : tipoDanio, false, ref danioTotal, out _, out _);
  CampaignManager campaignManager = CampaignManager.Instance;
  AdministradorEscenas administrador = campaignManager != null ? campaignManager.scAdministradorEscenas : null;
  return administrador != null ? administrador.AjustarDanioRecibidoPorTraits(this, danioTotal) : danioTotal;
}

private int CalcularBonusElementalPreview(float dadoMaximo, int tipoDanio, bool usarMaximo, ref int primerElemento)
{
  if (dadoMaximo <= 0f)
  {
    return 0;
  }

  float tirada = usarMaximo ? dadoMaximo : 1f;
  float resistencia = tipoDanio == 11 ? ObtenerResistenciaA(7) : ObtenerResistenciaA(tipoDanio - 3);
  float resultado = AplicarResistenciaElementalDirecta(tirada, resistencia);
  int bonus = (int)AplicarResistenciaElementalGeneral(resultado, tipoDanio);
  if (primerElemento == 0 && bonus > 0) primerElemento = tipoDanio;
  return bonus;
}

public void MostrarPreviewDanio(int danioMinimo, int danioMaximo)
{
  if (scUnidadCanvas == null)
  {
    scUnidadCanvas = GetComponentInChildren<UnidadCanvas>(true);
  }
  scUnidadCanvas?.MostrarPreviewDanio(danioMinimo, danioMaximo);
}

public void LimpiarPreviewDanio()
{
  scUnidadCanvas?.LimpiarPreviewDanio();
}




  internal bool TieneMarcaHostilVisible => visualSilueta != null && visualSilueta.MarcaHostilVisible;

  public void Marcar(int n)
  {
    if (visualSilueta == null) return;
    if (n != 1 || uImage == null || !isActiveAndEnabled || EstaOcultoVisualmenteParaJugador())
    {
      visualSilueta.Marcar(MarcadorSiluetaUnidad.Seleccion.Ninguna);
      return;
    }

    Habilidad habilidad = scBattleManager != null && scBattleManager.SeleccionandoObjetivo
      ? scBattleManager.HabilidadActiva : null;
    bool hostil = habilidad != null ? habilidad.esHostil : EsEnemigoParaJugador();
    visualSilueta.Marcar(hostil ? MarcadorSiluetaUnidad.Seleccion.Hostil : MarcadorSiluetaUnidad.Seleccion.Aliada);
  }

  private bool EsObjetivoHoverValidoSeleccion()
  {
    return scBattleManager != null
      && scBattleManager.SeleccionandoObjetivo
      && scBattleManager.EsUnidadObjetivoVisualHabilidadActiva(this);
  }

  private void ActualizarVisualObjetivoHover()
  {
    if (scBattleManager == null || !scBattleManager.SeleccionandoObjetivo)
    {
      return;
    }

    if (scBattleManager.HoverUnidadesCentralizadoActivo && !scBattleManager.VistaTacticaActiva)
    {
      return;
    }

    if (!EsObjetivoHoverValidoSeleccion())
    {
      Marcar(0);
      return;
    }

    Marcar(1);
  }

  private void LimpiarVisualObjetivoHover()
  {
    if (scBattleManager == null || !scBattleManager.SeleccionandoObjetivo)
    {
      return;
    }

    if (scBattleManager.HoverUnidadesCentralizadoActivo && !scBattleManager.VistaTacticaActiva)
    {
      return;
    }

    Marcar(0);
  }

  public void MostrarProbabilidad(float? probabilidad, string textoPersonalizado = null)
  {
    if (scUnidadCanvas == null)
    {
      return;
    }

    if (!probabilidad.HasValue)
    {
      OcultarProbabilidad();
      return;
    }

    if (scUnidadCanvas.txtProbabilidad == null)
    {
      scUnidadCanvas.CrearTextoProbabilidad();
    }

    if (scUnidadCanvas.txtProbabilidad != null)
    {
      float valor = Mathf.Clamp01(probabilidad.Value);
      bool textoInvulnerable = !string.IsNullOrEmpty(textoPersonalizado) && textoPersonalizado == TRADU.i.Traducir("Invulnerable");
      string texto = string.IsNullOrEmpty(textoPersonalizado)
        ? Mathf.RoundToInt(valor * 100f) + TRADU.i.Traducir(" % Chances")
        : textoPersonalizado;
      if (scUnidadCanvas.txtProbabilidad.text != texto)
      {
        scUnidadCanvas.txtProbabilidad.text = texto;
      }
      // Color: rojo (<50%), amarillo (~50%) a verde (>=75%)
      Color col;
      if (textoInvulnerable)
      {
        col = Color.gray;
      }
      else if (valor < 0.6f)
      {
        col = Color.Lerp(new Color(0.8f, 0f, 0f), new Color(1f, 0.9f, 0f), valor / 0.6f);
      }
      else
      {
        col = Color.Lerp(new Color(1f, 0.9f, 0f), new Color(0.1f, 0.8f, 0.2f), (valor - 0.6f) / 0.4f);
      }
      if (scUnidadCanvas.txtProbabilidad.color != col)
      {
        scUnidadCanvas.txtProbabilidad.color = col;
      }
      if (!scUnidadCanvas.txtProbabilidad.gameObject.activeSelf)
      {
        scUnidadCanvas.txtProbabilidad.gameObject.SetActive(true);
      }
    }
  }

  public void OcultarProbabilidad()
  {
    if (scUnidadCanvas != null && scUnidadCanvas.txtProbabilidad != null)
    {
      scUnidadCanvas.txtProbabilidad.gameObject.SetActive(false);
    }
  }

public void OnMouseEnter() 
{
    if (BattleManager.Instance != null && BattleManager.Instance.EntradaBatallaBloqueadaPorUI)
    {
      return;
    }

    if (EstaOcultoVisualmenteParaJugador())
    {
      return;
    }

    if (DebeIgnorarMousePorVistaTactica())
    {
      return;
    }

    if (scBattleManager == null || !scBattleManager.HoverUnidadesCentralizadoActivo)
    {
      EstablecerMouseEncimaBarraVida(true);
    }

    if (!scBattleManager.HoverUnidadesCentralizadoActivo && !scBattleManager.SeleccionandoObjetivo)
    {
      TooltipBatalla.Instance?.HideTooltipSinAnim();
    }

    if (!scBattleManager.HoverUnidadesCentralizadoActivo && BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
    {
      BattleManager.Instance.scUIInfoChar.MostrarHover(this);
    }

     if(scBattleManager.SeleccionandoObjetivo && !scBattleManager.SeleccionHabilidadSoloCasillaActiva)
     {
        CasillaPosicion.OnMouseOver();
        ActualizarVisualObjetivoHover();

     }

}
public void OnMouseOver()
{
    if (BattleManager.Instance != null && BattleManager.Instance.EntradaBatallaBloqueadaPorUI)
    {
      return;
    }

    if (EstaOcultoVisualmenteParaJugador())
    {
      return;
    }

    if (DebeIgnorarMousePorVistaTactica())
    {
      return;
    }

    ActualizarVisualObjetivoHover();

    if(scBattleManager.SeleccionandoObjetivo && !scBattleManager.SeleccionHabilidadSoloCasillaActiva)
    {
       CasillaPosicion.OnMouseOver();
    }
    else if (!scBattleManager.HoverUnidadesCentralizadoActivo && BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
    {
      BattleManager.Instance.scUIInfoChar.ReaplicarMarcadoPrioritario();
    }
}

public void OnMouseExit() 
{
    if (scBattleManager == null || !scBattleManager.HoverUnidadesCentralizadoActivo)
    {
      EstablecerMouseEncimaBarraVida(false);
    }

    if (EstaOcultoVisualmenteParaJugador())
    {
      return;
    }

    if (DebeIgnorarMousePorVistaTactica())
    {
      return;
    }

    if (!scBattleManager.HoverUnidadesCentralizadoActivo && BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
    {
      BattleManager.Instance.scUIInfoChar.LimpiarHover(this);
    }

      if(scBattleManager.SeleccionandoObjetivo && !scBattleManager.SeleccionHabilidadSoloCasillaActiva)
      {
        CasillaPosicion.OnMouseExit();
      }

      LimpiarVisualObjetivoHover();
}
public async void OnMouseDown() 
{
    if (BattleManager.Instance != null && BattleManager.Instance.EntradaBatallaBloqueadaPorUI)
    {
      return;
    }

    if (scBattleManager != null && scBattleManager.TryRedirigirClickUnidadCentralizado(this))
    {
      return;
    }

    if (EstaOcultoVisualmenteParaJugador())
    {
      return;
    }

    if (DebeIgnorarMousePorVistaTactica())
    {
      return;
    }

    if (scBattleManager.lUnidadesPosiblesHabilidadActiva.Contains(this) && scBattleManager.SeleccionandoObjetivo)
    {
      LimpiarVisualObjetivoHover();

      if (scBattleManager.HabilidadActiva.esMelee && estado_Volando)
      {
        //Si se quiere hacer una habilidad melee a una unidad voladora, no hace nada.
        GenerarTextoFlotante(TRADU.i.Traducir("Inalcanzable: unidad volando"), Color.gray, FloatingTextContext.Resist);
      }
      else if (scBattleManager.HabilidadActiva.esHostil && ObtenerEstaEscondido() > 0)
      {
        //Si se quiere hacer una habilidad hostil a una unidad escondida, no hace nada.
        GenerarTextoFlotante(TRADU.i.Traducir("Inalcanzable: unidad escondida"), Color.gray, FloatingTextContext.Resist);
      }
      else
      {


        string sss = "Se resuelve la habilidad " + scBattleManager.HabilidadActiva.nombre + " hecha por " + scBattleManager.HabilidadActiva.gameObject + " a " + this;




        if (scBattleManager.HabilidadActiva.esZonal && !BattleManager.Instance.bOcupado)
        { /* print(scBattleManager.HabilidadActiva+"");
      List<object> listResolver = new List<object>();
      listResolver.AddRange(scBattleManager.lObstaculosPosiblesHabilidadActiva);
      listResolver.AddRange(scBattleManager.lUnidadesPosiblesHabilidadActiva);

      await scBattleManager.HabilidadActiva.Resolver(listResolver);
      BattleManager.Instance.scUIInfoChar.ActualizarInfoChar(anterior);*///  VIEJO
          print(000);
          CasillaPosicion.OnMouseDown();
        }
        else if (scBattleManager.HabilidadActiva.targetEspecial > 0 && !BattleManager.Instance.bOcupado)
        {
          CasillaPosicion.OnMouseDown();

        }
        else if (!BattleManager.Instance.bOcupado)
        {
          await ResolverObjetivoDirecto(scBattleManager.HabilidadActiva);
        }
      }
    }
    else if (BattleManager.Instance != null && BattleManager.Instance.scUIInfoChar != null)
    {
      BattleManager.Instance.scUIInfoChar.ToggleFijado(this);
    }
}

internal async Task ResolverObjetivoDirecto(Habilidad habilidad)
{
  await habilidad.Resolver(new List<object> { this });
  if (scBattleManager && scBattleManager.scUIInfoChar) scBattleManager.scUIInfoChar.RefrescarSegunEstadoActual();
}

private bool DebeIgnorarMousePorVistaTactica()
{
  BattleManager battleManager = BattleManager.Instance;
  return battleManager != null
    && battleManager.VistaTacticaActiva
    && CasillaPosicion != null;
}

  public virtual bool TiradaSalvacion(int tipoSalvacion, float dificultadHabilidada, bool porValourGlobal = false) //TRUE no se salva FALSE se salva (xd)
  {
    tipoSalvacion = NormalizarTipoSalvacionIndice(tipoSalvacion);
    float atributoDefiende = ObtenerAtributoTS(tipoSalvacion);
    float iTiradaDefensa = tipoSalvacion == TipoSalvacionMental && tiradaSalvacionMentalForzada > 0
      ? tiradaSalvacionMentalForzada
      : SuerteCombate.TirarD20(this);
    float iResultadoAtaque =  dificultadHabilidada;
    float iResultadoDefensa = iTiradaDefensa + atributoDefiende;

    bool noSeSalva = iResultadoAtaque > iResultadoDefensa;

    string tipoTS = ObtenerNombreTipoSalvacionLog(tipoSalvacion);
    string textoResultado = noSeSalva ? TRADU.i.Traducir("No se salva") : TRADU.i.Traducir("Se salva");
    CombatLogFormatter.CombatOutcome outcome = noSeSalva ? CombatLogFormatter.CombatOutcome.Fallo : CombatLogFormatter.CombatOutcome.Exito;

    BattleManager.Instance.EscribirLog(
      CombatLogFormatter.FormatearSalvacion(
        uNombre,
        tipoTS,
        (int)iTiradaDefensa,
        atributoDefiende,
        iResultadoAtaque,
        textoResultado,
        outcome,
        !porValourGlobal));

    UnidadCombatFeedbackFx feedbackFx = GetComponent<UnidadCombatFeedbackFx>();
    if (!noSeSalva) //NegativoSeSalva
    {
      Color colorResist = (CasillaPosicion != null && CasillaPosicion.lado == 1) ? new Color(0.75f, 0f, 0f) : new Color(0f, 0.75f, 0f);
      string textoResiste = TRADU.i.Traducir("Resiste") + " " + ObtenerNombreTipoSalvacionTextoFlotante(tipoSalvacion);
      GenerarTextoFlotante(textoResiste, colorResist, FloatingTextContext.Resist);
      feedbackFx?.PlaySaveSuccess(tipoSalvacion);
      if (BattleManager.Instance.unidadActiva != this && tipoSalvacion != TipoSalvacionDesconocida
          && poseController != null && poseController.targetImage != null)
        poseController.targetImage.GetComponent<UnidadAnimacionIlustrada>()?.SalvacionExitosa(tipoSalvacion);
    }
    else
    {
      feedbackFx?.PlaySaveFailureImpact();
      if (modsArmadura != null) { modsArmadura.AlFallarSalvacion(tipoSalvacion); } // Rezo sin dioses
    }

    return noSeSalva;
  }

  public void ForzarResultadoTiradasSalvacionMental(int tirada)
  {
    tiradaSalvacionMentalForzada = Mathf.Clamp(tirada, 1, 20);
  }

  private int NormalizarTipoSalvacionIndice(int tipoSalvacion)
  {
    switch (tipoSalvacion)
    {
      case TipoSalvacionFortaleza:
      case TipoSalvacionReflejos:
      case TipoSalvacionMental:
        return tipoSalvacion;
      default:
        return TipoSalvacionDesconocida;
    }
  }

  private string ObtenerNombreTipoSalvacionLog(int tipoSalvacion)
  {
    switch (tipoSalvacion)
    {
      case TipoSalvacionFortaleza: return TRADU.i.Traducir("Fortaleza");
      case TipoSalvacionReflejos: return TRADU.i.Traducir("Reflejos");
      case TipoSalvacionMental: return TRADU.i.Traducir("Mental");
      default: return TRADU.i.Traducir("TS");
    }
  }

  private string ObtenerNombreTipoSalvacionTextoFlotante(int tipoSalvacion)
  {
    switch (tipoSalvacion)
    {
      case TipoSalvacionFortaleza: return TRADU.i.Traducir("Fortitud");
      case TipoSalvacionReflejos: return TRADU.i.Traducir("Reflejos");
      case TipoSalvacionMental: return TRADU.i.Traducir("Mental");
      default: return TRADU.i.Traducir("TS");
    }
  }

  
  public void ForzarMoverAPrimeraFila()
  {
    Casilla casillaOrigen = ObtenerCasillaReferenciaMovimientoForzado();

    if (EstaFueraDeCombate() || casillaOrigen == null || casillaOrigen.ladoGO == null)
    {
      return;
    }

    if (casillaOrigen.posX >= 3)
    {
      return;
    }

    LadoManager lado = casillaOrigen.ladoGO.GetComponent<LadoManager>();
    if (lado == null)
    {
      return;
    }

    Casilla destino = null;
    for (int targetX = 3; targetX > casillaOrigen.posX; targetX--)
    {
      Casilla candidata = lado.ObtenerCasillaPorIndex(targetX, casillaOrigen.posY);
      if (candidata != null && candidata.Presente == null)
      {
        destino = candidata;
        break;
      }
    }

    IntentarProgramarMovimientoForzado(destino);
  }

  public void EmpujarUnidad(int cantidad)
  {
    if (cantidad <= 0 || EstaFueraDeCombate())
    {
      return;
    }

    if (EquipoEfectos.ResisteDesplazamiento(this)) // Aura de Ancla
    {
      GenerarTextoFlotante(TRADU.i != null ? TRADU.i.Traducir("Resiste") : "Resiste", new Color(0.75f, 0.75f, 0.75f), FloatingTextContext.Resist);
      return;
    }

    Casilla casillaOrigen = ObtenerCasillaReferenciaMovimientoForzado();

    if (casillaOrigen == null || casillaOrigen.ladoGO == null)
    {
      return;
    }

    LadoManager lado = casillaOrigen.ladoGO.GetComponent<LadoManager>();
    if (lado == null)
    {
      return;
    }

    int posXBase = casillaOrigen.posX;
    int posY = casillaOrigen.posY;
    Casilla destino = null;

    for (int paso = 1; paso <= cantidad; paso++)
    {
      Casilla casillaAtras = lado.ObtenerCasillaPorIndex(posXBase - paso, posY);
      if (casillaAtras == null)
      {
        break;
      }

      if (casillaAtras.Presente != null && casillaAtras.Presente != gameObject)
      {
        destino = null;
        break;
      }

      destino = casillaAtras;
    }

    IntentarProgramarMovimientoForzado(destino);
  }

  public void ForzarSiguienteMovimientoForzadoInmediato()
  {
    if (EstaFueraDeCombate())
    {
      return;
    }

    forzarSiguienteMovimientoForzadoInmediato = true;
  }

  public void JalarUnidad(int cantidad)
  {
    if (cantidad <= 0 || EstaFueraDeCombate())
    {
      return;
    }

    if (EquipoEfectos.ResisteDesplazamiento(this)) // Aura de Ancla
    {
      GenerarTextoFlotante(TRADU.i != null ? TRADU.i.Traducir("Resiste") : "Resiste", new Color(0.75f, 0.75f, 0.75f), FloatingTextContext.Resist);
      return;
    }

    Casilla casillaOrigen = ObtenerCasillaReferenciaMovimientoForzado();

    if (casillaOrigen == null || casillaOrigen.ladoGO == null)
    {
      return;
    }

    LadoManager lado = casillaOrigen.ladoGO.GetComponent<LadoManager>();
    if (lado == null)
    {
      return;
    }

    int posXBase = casillaOrigen.posX;
    int posY = casillaOrigen.posY;
    Casilla destino = null;

    for (int paso = 1; paso <= cantidad; paso++)
    {
      int destinoX = posXBase + paso;
      if (destinoX > 3)
      {
        break;
      }

      Casilla casillaAdelante = lado.ObtenerCasillaPorIndex(destinoX, posY);
      if (casillaAdelante == null)
      {
        break;
      }

      if (casillaAdelante.Presente != null && casillaAdelante.Presente != gameObject)
      {
        destino = null;
        break;
      }

      destino = casillaAdelante;
    }

    IntentarProgramarMovimientoForzado(destino);
  }

  public virtual void ActualizarClaseComienzoTurno() //Método vacío que se llama cada vez que arranca turno de la unidad
  {
    //---
    //VACIO
    //Cada clase lo usará para determinar ciertos efectos en cada turno
  }

  public virtual void AplicarAparienciaAlternativaAleatoria()
  {
    // Cada clase decide si tiene apariencias configuradas.
  }

  public virtual void AplicarAparienciaAlternativaPorIndice(int indiceApariencia)
  {
    // Cada clase decide si tiene apariencias configuradas.
  }

  public virtual int ObtenerCantidadAparienciasAlternativas()
  {
    return 1;
  }

  public virtual bool EsIndiceAparienciaAlternativaValido(int indiceApariencia)
  {
    return indiceApariencia == Personaje.IndiceAparienciaBase;
  }

  public virtual Sprite ObtenerRetratoAparienciaAlternativa(int indiceApariencia)
  {
    return null;
  }

  public virtual List<int> ObtenerIndicesAparienciasAlternativasDisponibles()
  {
    return new List<int> { Personaje.IndiceAparienciaBase };
  }

  public virtual int ElegirIndiceAparienciaAlternativaAleatoria()
  {
    return Personaje.IndiceAparienciaBase;
  }

  protected void AplicarAparienciaAlternativaAleatoriaDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas)
  {
    AplicarAparienciaAlternativaDesdeLista(aparienciasAlternativas, ElegirIndiceAparienciaAlternativaAleatoriaDesdeLista(aparienciasAlternativas));
  }

  protected void AplicarAparienciaAlternativaDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas, int indiceApariencia)
  {
    UnidadPoseController poseCtrl = GetComponent<UnidadPoseController>();
    if (poseCtrl == null)
    {
      return;
    }

    AparienciaAlternativaUnidad aparienciaElegida = ObtenerAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);
    if (aparienciaElegida == null)
    {
      poseCtrl.RestaurarPosesBase();
      return;
    }

    Sprite poseIdleBase = poseCtrl.ObtenerPoseIdleBase() != null ? poseCtrl.ObtenerPoseIdleBase() : (uImage != null ? uImage.sprite : null);
    Sprite poseMoverBase = poseCtrl.ObtenerPoseMoverBase() != null ? poseCtrl.ObtenerPoseMoverBase() : poseIdleBase;
    Sprite poseAtacarBase = poseCtrl.ObtenerPoseAtacarBase() != null ? poseCtrl.ObtenerPoseAtacarBase() : poseIdleBase;
    Sprite poseHabilidadBase = poseCtrl.ObtenerPoseHabilidadBase() != null ? poseCtrl.ObtenerPoseHabilidadBase() : poseIdleBase;
    Sprite poseRecibirDanioBase = poseCtrl.ObtenerPoseRecibirDanioBase();
    Sprite poseTurnoActivoBase = poseCtrl.ObtenerPoseTurnoActivoBase();

    Sprite poseIdle = aparienciaElegida.poseIdle != null ? aparienciaElegida.poseIdle : poseIdleBase;
    Sprite poseMover = aparienciaElegida.poseMover != null ? aparienciaElegida.poseMover : poseMoverBase;
    Sprite poseAtacar = aparienciaElegida.poseAtacar != null ? aparienciaElegida.poseAtacar : poseAtacarBase;
    Sprite poseHabilidad = aparienciaElegida.poseHabilidad != null ? aparienciaElegida.poseHabilidad : poseHabilidadBase;
    Sprite poseRecibirDanio = aparienciaElegida.poseRecibirDanio != null ? aparienciaElegida.poseRecibirDanio : poseRecibirDanioBase;
    Sprite poseTurnoActivo = aparienciaElegida.poseTurnoActivo != null ? aparienciaElegida.poseTurnoActivo : poseTurnoActivoBase;

    poseCtrl.ConfigurarPoses(poseIdle, poseMover, poseAtacar, poseHabilidad, poseRecibirDanio, poseTurnoActivo);
  }

  protected int ObtenerCantidadAparienciasAlternativasDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas)
  {
    return 1 + ObtenerAparienciasAlternativasValidas(aparienciasAlternativas).Count;
  }

  protected bool EsIndiceAparienciaAlternativaValidoDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas, int indiceApariencia)
  {
    return indiceApariencia == Personaje.IndiceAparienciaBase || ObtenerAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia) != null;
  }

  protected int ElegirIndiceAparienciaAlternativaAleatoriaDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas)
  {
    List<AparienciaAlternativaUnidad> aparienciasValidas = ObtenerAparienciasAlternativasValidas(aparienciasAlternativas);
    if (aparienciasValidas.Count == 0)
    {
      return Personaje.IndiceAparienciaBase;
    }

    int opcionElegida = UnityEngine.Random.Range(0, aparienciasValidas.Count + 1);
    if (opcionElegida == 0)
    {
      return Personaje.IndiceAparienciaBase;
    }

    AparienciaAlternativaUnidad aparienciaElegida = aparienciasValidas[opcionElegida - 1];
    return aparienciasAlternativas.IndexOf(aparienciaElegida);
  }

  protected Sprite ObtenerRetratoAparienciaAlternativaDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas, int indiceApariencia)
  {
    AparienciaAlternativaUnidad apariencia = ObtenerAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);
    return apariencia != null ? apariencia.retrato : null;
  }

  protected List<int> ObtenerIndicesAparienciasAlternativasDisponiblesDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas)
  {
    List<int> indicesDisponibles = new List<int> { Personaje.IndiceAparienciaBase };
    if (aparienciasAlternativas == null || aparienciasAlternativas.Count == 0)
    {
      return indicesDisponibles;
    }

    for (int i = 0; i < aparienciasAlternativas.Count; i++)
    {
      AparienciaAlternativaUnidad apariencia = aparienciasAlternativas[i];
      if (apariencia != null && apariencia.TieneContenido())
      {
        indicesDisponibles.Add(i);
      }
    }

    return indicesDisponibles;
  }

  AparienciaAlternativaUnidad ObtenerAparienciaAlternativaDesdeLista(List<AparienciaAlternativaUnidad> aparienciasAlternativas, int indiceApariencia)
  {
    if (aparienciasAlternativas == null || indiceApariencia < 0 || indiceApariencia >= aparienciasAlternativas.Count)
    {
      return null;
    }

    AparienciaAlternativaUnidad apariencia = aparienciasAlternativas[indiceApariencia];
    return apariencia != null && apariencia.TieneContenido() ? apariencia : null;
  }

  List<AparienciaAlternativaUnidad> ObtenerAparienciasAlternativasValidas(List<AparienciaAlternativaUnidad> aparienciasAlternativas)
  {
    List<AparienciaAlternativaUnidad> aparienciasValidas = new List<AparienciaAlternativaUnidad>();
    if (aparienciasAlternativas == null || aparienciasAlternativas.Count == 0)
    {
      return aparienciasValidas;
    }

    for (int i = 0; i < aparienciasAlternativas.Count; i++)
    {
      AparienciaAlternativaUnidad apariencia = aparienciasAlternativas[i];
      if (apariencia != null && apariencia.TieneContenido())
      {
        aparienciasValidas.Add(apariencia);
      }
    }

    return aparienciasValidas;
  }

  public virtual void AlTerminarTurnoClase(bool fueManualConBoton) //Método vacío que se llama al terminar el turno de la unidad, después de reducir buffs
  {
  }

  public virtual void ComienzoBatallaClase() //Método vacío que se llama al comenzar la batalla
  {
    // Seguridad: recalcula por si la unidad llega con stats seteados por otra via.
    RecalcularVidaPorFuerza(true);
    RecalcularDefensaPorAgilidad();
    RecalcularResElementalesPorPoder();

    TirarIniciativa();
   
  }

  public void AcomodarSortingLayerDelay()
  { 
     Invoke("AcomodarSortingLayer", 2.0f);

  }
void AcomodarSortingLayer()
{
    
    // 1) Encontrar el/los canvas aunque están desactivados
    var canvases = GetComponentsInChildren<Canvas>(true);
    if (canvases == null || canvases.Length == 0)
    {
        print($"{name}: no encontró Canvas en hijos");
    }

    // 2) Orden por Y de la casilla (fallback por posición mundial)
    int y = (CasillaPosicion != null) ? CasillaPosicion.posY
                                      : 0;
    int orden = RenderOrderHelper.CalcularOrdenPorY(y);

    if (canvases != null)
    {
      foreach (var c in canvases)
      {
          // Recomendado: World Space (o Screen Space - Camera con tu cámara de batalla)
          if (c.renderMode == RenderMode.ScreenSpaceOverlay)
              c.renderMode = RenderMode.WorldSpace;

          // (Opcional) si usas ScreenSpace-Camera:
          // c.worldCamera = Camera.main; // o tu cámara de batalla
      }
    }

    RenderOrderHelper.AplicarOrdenBase(gameObject, orden, "UI3D");

    Canvas.ForceUpdateCanvases();

}
  public void LlamarReacciones(int tipo, Unidad unidadtercero, bool melee, float variableFlexible1 = 0,  float variableFlexible2 = 0)  //tipo de Trigger de la reaccion en cuestión
  {
    foreach(Reaccion reaccion in gameObject.GetComponents<Reaccion>())
    {
      if(reaccion.TipoTrigger == tipo)
      {
        reaccion.AplicarEfectos(unidadtercero, melee, variableFlexible1, variableFlexible2);
      }
    }
  }

  public bool ChequearTieneReaccionesTipo(int tipo)  //Para la IA - Si tipo -1, chequea simplemente si tiene reaciiones
  {
    foreach(Reaccion reaccion in gameObject.GetComponents<Reaccion>())
    {
      if(tipo == -1){return true;} //Si encuentra alguna reacción y el tipo buscado es -1 (cualquiera) devuelve true
      if(reaccion.TipoTrigger == tipo)
      {
        return true;
      }
    }
    return false;
  }
  
  public List<Unidad> ObtenerListaAliados(bool incluirEsta)
  { 
    CasillaPosicion.ladoGO.GetComponent<LadoManager>().ActualizarListaDeUnidadesEnLado();
    List<Unidad> aliados = new List<Unidad>();

    List<Unidad> unidadesLado = CasillaPosicion.ladoGO.GetComponent<LadoManager>().unidadesLado;
   

    foreach(Unidad unidad in unidadesLado)
    { 
      if(unidad == this && incluirEsta)
      {
        aliados.Add(unidad);
      }


      if(unidad != this)
      {
        aliados.Add(unidad);
      }
      
    }
    return aliados;
  }
 
   public List<Unidad> ObtenerListaEnemigos()
  {  CasillaPosicion.ladoOpuesto.GetComponent<LadoManager>().ActualizarListaDeUnidadesEnLado();
    List<Unidad> enemigos = new List<Unidad>();
    foreach(Unidad unidad in CasillaPosicion.ladoOpuesto.GetComponent<LadoManager>().unidadesLado)
    {
      enemigos.Add(unidad);
    }
    return enemigos;
  }

  public virtual void ChequearSeMovio()
  {

    if (TieneBuffNombre("Escondido Por Humo") && !(this is ClaseAcechador)) //Si no es Acechador, pierde el escondido por salir del humo
    {
      PerderEscondido();
      RemoverBuffNombre("Escondido Por Humo");
      
    }
    

    if (TieneBuffNombre("Nido Defensivo") && !CasillaPosicion.GetComponent<TrampaNidoDefensivo>())
    {

      RemoverBuffNombre("Nido Defensivo");
    }


   ChequearHayBarricadaAdelante();
   ChequearHombroConHombroSePierde(); //Habilidad clase caballero
   IntentarValentiaPorAcercarseAliado();

  }

  private void IntentarValentiaPorAcercarseAliado()
  {
    if (bonusAcercamientoValentiaAplicadoTurno)
    {
      return;
    }

    if (GetComponent<IAUnidad>() != null || scBattleManager == null || scBattleManager.unidadActiva != this)
    {
      return;
    }

    if (casillaOrigenEnMovimiento == null || CasillaPosicion == null || casillaOrigenEnMovimiento == CasillaPosicion)
    {
      return;
    }

    List<Unidad> aliadosAntes = ObtenerAliadosAdyacentesNoDiagonal(casillaOrigenEnMovimiento);
    List<Unidad> aliadosAhora = ObtenerAliadosAdyacentesNoDiagonal(CasillaPosicion);
    if (aliadosAhora.Count == 0)
    {
      return;
    }

    List<Unidad> aliadosNuevos = new List<Unidad>();
    foreach (Unidad aliado in aliadosAhora)
    {
      if (aliado == null || aliadosAntes.Contains(aliado))
      {
        continue;
      }

      aliadosNuevos.Add(aliado);
    }

    if (aliadosNuevos.Count == 0)
    {
      return;
    }

    bool enIngles = IdiomaInglesActivo();
    bool enChino = IdiomaChinoActivo();
    Unidad aliadoBajaVal = aliadosNuevos.FirstOrDefault(a => a.ValentiaP_actual < -1f);
    if (aliadoBajaVal != null)
    {
      string nombreUnidad = NombreUnidadParaLog(this);
      string nombreAliado = NombreUnidadParaLog(aliadoBajaVal);
      string motivo = enIngles
        ? nombreUnidad + " moves next to low-valour ally " + nombreAliado
        : enChino
          ? nombreUnidad + "移动到了低勇气友军" + nombreAliado + "旁边"
          : IdiomaPortuguesActivo() ? nombreUnidad + " se aproxima do aliado de valentia baixa " + nombreAliado : nombreUnidad + " se acerca al aliado de valentía baja " + nombreAliado;
      SumarValentia(-1, motivo);
      bonusAcercamientoValentiaAplicadoTurno = true;
      return;
    }

    Unidad aliadoAltaVal = aliadosNuevos.FirstOrDefault(a => a.ValentiaP_actual > 1f);
    if (aliadoAltaVal != null)
    {
      string nombreUnidad = NombreUnidadParaLog(this);
      string nombreAliado = NombreUnidadParaLog(aliadoAltaVal);
      string motivo = enIngles
        ? nombreUnidad + " moves next to high-valour ally " + nombreAliado
        : enChino
          ? nombreUnidad + "移动到了高勇气友军" + nombreAliado + "旁边"
          : IdiomaPortuguesActivo() ? nombreUnidad + " se aproxima do aliado de valentia alta " + nombreAliado : nombreUnidad + " se acerca al aliado de valentía alta " + nombreAliado;
      SumarValentia(1, motivo);
      bonusAcercamientoValentiaAplicadoTurno = true;
    }
  }

  private List<Unidad> ObtenerAliadosAdyacentesNoDiagonal(Casilla centro)
  {
    List<Unidad> aliados = new List<Unidad>();
    if (centro == null || centro.ladoGO == null)
    {
      return aliados;
    }

    LadoManager lado = centro.ladoGO.GetComponent<LadoManager>();
    if (lado == null)
    {
      return aliados;
    }

    int[,] offsets = new int[,] { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
    for (int i = 0; i < offsets.GetLength(0); i++)
    {
      Casilla casilla = lado.ObtenerCasillaPorIndex(centro.posX + offsets[i, 0], centro.posY + offsets[i, 1]);
      if (casilla == null || casilla.Presente == null)
      {
        continue;
      }

      Unidad aliado = casilla.Presente.GetComponent<Unidad>();
      if (aliado == null || aliado == this || aliado.CasillaPosicion == null)
      {
        continue;
      }

      if (CasillaPosicion == null || aliado.CasillaPosicion.lado != CasillaPosicion.lado)
      {
        continue;
      }

      aliados.Add(aliado);
    }

    return aliados;
  }

  void ChequearHayBarricadaAdelante()
  { 
     // Si la casilla de adelante en el eje X tiene un obstáculo llamado "Barricada", gana un buff
    if (CasillaPosicion != null)
    {
      // Obtener la casilla de adelante (eje X +1)
      Casilla casillaAdelante = CasillaPosicion.ladoGO.GetComponent<LadoManager>().ObtenerCasillaPorIndex(CasillaPosicion.posX + 1, CasillaPosicion.posY);
      if (casillaAdelante != null && casillaAdelante.Presente != null)
      {
        GameObject obstaculo = casillaAdelante.Presente;
        if (obstaculo.GetComponent<Obstaculo>() == null) { return; } // Si no es un obstáculo, no hacemos nada
        if (obstaculo.GetComponent<Obstaculo>().oName.Contains("Barricada"))
        {
          // Aplica el buff "Cobertura de Barricada" si no lo tiene
          if (!TieneBuffNombre("Cobertura de Barricada"))
          {
            Buff cobertura = new Buff();
            cobertura.buffNombre = "Cobertura de Barricada";
            cobertura.boolfDebufftBuff = true;
            cobertura.DuracionBuffRondas = -1;
            cobertura.cantDefensa += 1;
            cobertura.AplicarBuff(this);
            Buff buffComponent = ComponentCopier.CopyComponent(cobertura, gameObject);
          }
        }
        else
        {
          // Si ya no hay barricada, remueve el buff si lo tiene
          RemoverBuffNombre("Cobertura de Barricada");
        }
      }
      else
      {
        // Si no hay casilla adelante o no hay obstáculo, remueve el buff si lo tiene
        RemoverBuffNombre("Cobertura de Barricada");
      }
    }
  }

  public bool ChequearEstaAislado(int xAlre) //Si no tiene aliados en xAlre ver "ObtenerCasillasAlrededor"
  {
    bool estaAislado = true;

    List<Casilla> casillasAlrededor = CasillaPosicion.ObtenerCasillasAlrededor(xAlre);

    foreach (Casilla casilla in casillasAlrededor)
    {
      if (casilla.Presente != null && casilla.Presente.GetComponent<Unidad>() != null)
      {
        estaAislado = false;
        break;
      }
    }
    return estaAislado;
  }

  public void RemoverfDebuffstBuffs(bool n) //Remueve false = Debuffs, true = Buffs
  { 
    Buff[] buffs = gameObject.GetComponents<Buff>();

    foreach(Buff buff in buffs)
    {
      if(buff.boolfDebufftBuff == n && buff.esRemovible) 
      {
        buff.RemoverBuff(this);
        
      }
    }

  }

  public void TeletransportarACasilla(Casilla cas)
  {

    LiberarCasillasOcupadas(true); //En habilidades teletransporte importante liberar toda la huella origen
    CasillaForzadoaMover = null;
    movimientoForzadoPendiente = false;
    CasillaDeseadaMov = null;
    cas.PonerObjetoEnCasilla(gameObject);/**/
    LlegoACasilla(cas);
    scBattleManager.CalcularCasillasAMovimiento();
    ChequearSeMovio();
              

  }



  public int PorcentajeVidaActual()
  { 
    if(HP_actual <= 0){ return 0; }
    int porcentaje = (int)(HP_actual * 100 / mod_maxHP);
    return porcentaje;


  }

  void ChequearHombroConHombroSePierde()
  {
       Buff[] buffs = gameObject.GetComponents<Buff>();
       List<Casilla> casillasLado = BattleManager.Instance.ladoB.casillasLado;

       foreach(Buff buff in buffs)
       {
        if(buff.buffNombre == "Hombro Con Hombro")
        { 
          //buff.RemoverBuff(this);
          
          //----
           foreach(Casilla cas in casillasLado)
           {
             if(cas.Presente != null)
            {
             if(cas.Presente.GetComponent<Unidad>() != null)
             {
              Unidad presente = cas.Presente.GetComponent<Unidad>();
              Buff[] bbuffs = presente.GetComponents<Buff>();
              foreach(Buff abuff in bbuffs)
              {
                if(abuff.buffNombre == "Hombro Con Hombro"){ abuff.RemoverBuff(presente); }
          
              }

              }
            }

           }
        }
   
       }

      

       
  }
}
