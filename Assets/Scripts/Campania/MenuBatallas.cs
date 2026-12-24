using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class BattleRewardTuning
{
   public float expPerPoint = 25f;
   public float goldPerPoint = 18f;
   public float materialsPerPoint = 2f;
   public float defeatHopeLossPerPoint = 2f;
   public float defeatCivilLossPerPoint = 1f;
   public int defeatOxLoss = 0;
   public float victoryHopeBonus = 3f;
   public float itemChancePerPoint = 0f;
}

[System.Serializable]
public class BattleRewardProfile
{
   public BattleEncounterType battleType;
   public BattleRewardTuning tuning = new BattleRewardTuning();
}

public enum TipoRefuerzoAliadoCaravana
{
   Personaje,
   UnidadPrefab
}

public class RefuerzoAliadoCaravanaOrdenItem
{
   public string id;
   public TipoRefuerzoAliadoCaravana tipo;
   public Personaje personaje;
   public GameObject prefabRefuerzo;
   public string nombreVisible;
   public Sprite retrato;
   public bool esIconoMilicia;
   // Id del miliciano propio (MiliciaCaravana). Vacio para refuerzos que no son de la milicia de la caravana.
   public string idMiliciano;

   public bool EsPersonaje => tipo == TipoRefuerzoAliadoCaravana.Personaje && personaje != null;
   public bool EsMiliciano => !string.IsNullOrEmpty(idMiliciano);
   public bool EsUnidadPrefab => tipo == TipoRefuerzoAliadoCaravana.UnidadPrefab && prefabRefuerzo != null;
}

public partial class MenuBatallas : MonoBehaviour
{
 ResultadoCampamentoEnCamino resultadoCampamentoPendiente;
 bool premioEstadoVictoriaPendiente;
 const string TooltipPersonajeHeridoId = "campania_personaje_herido";
 const string TooltipPersonajeCorruptoId = "campania_personaje_corrupto";
 const string TooltipPersonajeFatigadoBatallaLargaId = "campania_personaje_fatigado_batalla_larga";
 const string ItemRewardNombre = "ItemRecomp";
 const int BonusExperienciaPrimeraBatallaRun = 60;
 const int ModificadorPoolEnemigoPrimeraBatallaRun = -3;

 GameObject itemReward;
 static readonly TipoEstadoCaravana[] EstadosNegativosDerrotaBatalla =
 {
    TipoEstadoCaravana.Acobardados,
    TipoEstadoCaravana.Aletargados,
    TipoEstadoCaravana.Desmotivacion,
    TipoEstadoCaravana.Descuidados
 };
 public GameObject prefabBtnPersonaje; 
 public GameObject contenedorUIPersonajes; 
 public GameObject contenedorUIPersonajesFuera; 

 public AdministradorEscenas scAdministradorEscenas;
 List<RefuerzoAliadoCaravanaOrdenItem> ordenRefuerzosCaravana = new List<RefuerzoAliadoCaravanaOrdenItem>();

 [Header("Generador de encuentros")]
 [SerializeField] List<string> corruptFactionIds = new List<string>() { "Corruptos" };
 [SerializeField] List<string> banditFactionIds = new List<string>() { "Bandidos" };
 [SerializeField] float corruptChancePerAliento = 4f;
 [Header("Debug de encuentros")]
 [SerializeField] bool debugRestringirEncuentrosProcedurales = false;
 [SerializeField] List<string> debugEncounterFactionIds = new List<string>() { "Corruptos", "Bandidos", "Vengadores de Kadryn" };
 [SerializeField] List<BattleRewardProfile> rewardProfiles = new List<BattleRewardProfile>();
 [SerializeField] BattleRewardTuning defaultRewardTuning = new BattleRewardTuning();
 const string KaleTavFactionId = "Kale'Tav";
 const string VengadoresKadrynFactionId = "Vengadores de Kadryn";
 const int EventoEspecialDefenderCivilesBandidos = -206;

  EncounterDefinition encuentroGeneradoActual;
  EncounterZoneType encuentroZonaActual;
  BattleEncounterType encuentroTipoActual;
  bool esBatallaFinal = false;
  bool esBatallaRitualKaleTav = false; // Ritual Kale'Tav: formato con refuerzos de ambos lados, perderla no termina la partida
  bool transicionJefeZonaPendiente = false;
  bool tutorialFinalPostBatallaPendiente = false;
  bool tooltipPersonajeHeridoPendiente = false;
  bool tooltipPersonajeCorruptoPendiente = false;
  bool tooltipPersonajeFatigadoBatallaLargaPendiente = false;

 public GameObject UIEmpezarBatalla;
 public GameObject UIEmpezarBatallaACaravana;
 public GameObject UITerminarBatalla;
 public GameObject txtVictoria;
 public GameObject txtDerrota;
 public TextMeshProUGUI txtRecompensa;
 public TextMeshProUGUI faccionBatalla;
 public TextMeshProUGUI txtPoderenemigo;
 public TextMeshProUGUI txtPoderaliado;
 ClimaPreparacionBatalla climaBatallaNormal;
 ClimaPreparacionBatalla climaDefensaCaravana;

 public TextMeshProUGUI txtMilicianosDisponibles;

 [SerializeField] GameObject btnComenzar;
 bool bloqueoComenzarBatalla = false;
 int idiomaUIBatallaCache = int.MinValue;

 static readonly Dictionary<string, string> TraduccionesFaccionEn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
 {
    { "Bandidos", "Bandits" },
    { "Corruptos", "Corrupted" },
    { "Criaturas del Bosque", "Forest Creatures" },
    { "Criaturas del Paso", "Pass Creatures" },
    { "Espectros de Escarcha", "Frost Specters" },
    { "Etereos", "Ethereals" },
    { "Kale'Tav", "Kale'Tav" },
    { "Lobos del Bosque", "Forest Wolves" },
    { "Vagranilo", "Vagranilo" },
    { "Vagranilos", "Vagranilos" },
    { "Vengadores de Kadryn", "Kadryn Avengers" },
    { "Zarkil", "Zarkil" }
 };

 static readonly Dictionary<string, string> TraduccionesFaccionPtBr = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
 {
    { "Bandidos", "Bandidos" },
    { "Corruptos", "Corrompidos" },
    { "Criaturas del Bosque", "Criaturas da Floresta" },
    { "Criaturas del Paso", "Criaturas do Paso" },
    { "Espectros de Escarcha", "Espectros de Geada" },
    { "Etereos", "Etéreos" },
    { "Kale'Tav", "Kale'Tav" },
    { "Lobos del Bosque", "Lobos da Floresta" },
    { "Vagranilo", "Vagranilo" },
    { "Vagranilos", "Vagranilos" },
    { "Vengadores de Kadryn", "Vingadores de Kadryn" },
    { "Zarkil", "Zarkil" }
 };

 void OnEnable()
 {
    CampaignManager.Instance?.CapturarHoraCombatePendiente();
    bloqueoComenzarBatalla = false;
    SetBotonComenzarInteractable(true);
    RefrescarTextosUIBatallaSegunIdioma();
 }

 void Update()
 {
    RefrescarTextosUIBatallaSegunIdioma();
 }

  void SetBotonComenzarInteractable(bool interactable)
  {
    if (btnComenzar == null)
    {
      return;
    }

    Button btn = btnComenzar.GetComponent<Button>();
    if (btn != null)
    {
      btn.interactable = interactable;
    }
  }

  static bool EsGuardiaParaCaravana(Personaje personaje)
  {
    if (personaje == null || !personaje.PuedeRealizarActividades())
    {
      return false;
    }

    return personaje.ActividadSeleccionada == 3
      || personaje.ActividadSeleccionada == 6
      || personaje.ActividadSeleccionada == 14;
  }

  void AplicarTraitsVictoriaParticipantes()
  {
    if (CampaignManager.Instance == null)
    {
      return;
    }

    int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
    HashSet<Personaje> participantes = new HashSet<Personaje>()
    {
      scAdministradorEscenas != null ? scAdministradorEscenas.Personaje1 : null,
      scAdministradorEscenas != null ? scAdministradorEscenas.Personaje2 : null,
      scAdministradorEscenas != null ? scAdministradorEscenas.Personaje3 : null,
      scAdministradorEscenas != null ? scAdministradorEscenas.Personaje4 : null
    };

    foreach (Personaje pers in participantes)
    {
      if (pers == null || pers.Camp_Muerto || !pers.TieneRasgo(PersonajeTraitCatalog.TraitAdmirado))
      {
        continue;
      }

      CampaignManager.Instance.CambiarEsperanzaActual(5);
      string mensajeAdmirado = idiomaTrait switch
      {
        TRADU.IdiomaIngles => pers.sNombre + " turns victory into a rallying cry. +5 Hope.",
        TRADU.IdiomaPortugues => pers.sNombre + " transforma a vitória em inspiração. +5 de Esperança.",
        TRADU.IdiomaChinoSimplificado => pers.sNombre + "将胜利化为激励。+5 希望。",
        _ => pers.sNombre + " convierte la victoria en inspiración. +5 Esperanza."
      };
      CampaignManager.Instance.EscribirLog("-" + mensajeAdmirado);
    }
  }

  void Awake()
  {
    EnsureRewardProfiles();
 }

 void OnValidate()
 {
    EnsureRewardProfiles();
 }

 void EnsureRewardProfiles()
 {
    if (defaultRewardTuning == null)
    {
       defaultRewardTuning = new BattleRewardTuning();
    }

    if (rewardProfiles == null)
    {
       rewardProfiles = new List<BattleRewardProfile>();
    }

    foreach (BattleEncounterType tipo in Enum.GetValues(typeof(BattleEncounterType)))
    {
       var profile = rewardProfiles.Find(p => p != null && p.battleType == tipo);
       if (profile == null)
       {
          profile = new BattleRewardProfile { battleType = tipo, tuning = new BattleRewardTuning() };
          rewardProfiles.Add(profile);
       }
       else if (profile.tuning == null)
       {
          profile.tuning = new BattleRewardTuning();
       }

       switch (tipo)
       {
          case BattleEncounterType.Elite:
             profile.tuning.expPerPoint = defaultRewardTuning.expPerPoint * 1.35f;
             profile.tuning.goldPerPoint = defaultRewardTuning.goldPerPoint * 1.2f;
             profile.tuning.materialsPerPoint = defaultRewardTuning.materialsPerPoint * 1.6f;
             profile.tuning.defeatHopeLossPerPoint = defaultRewardTuning.defeatHopeLossPerPoint * 1.1f;
             profile.tuning.defeatCivilLossPerPoint = Mathf.Max(defaultRewardTuning.defeatCivilLossPerPoint, 1.2f);
             profile.tuning.victoryHopeBonus = Mathf.Max(defaultRewardTuning.victoryHopeBonus, 6f);
             profile.tuning.itemChancePerPoint = Mathf.Max(defaultRewardTuning.itemChancePerPoint, 6f);
             break;
          case BattleEncounterType.AtaqueCaravana:
             profile.tuning.expPerPoint = defaultRewardTuning.expPerPoint * 1.1f;
             profile.tuning.goldPerPoint = defaultRewardTuning.goldPerPoint * 1.6f;
             profile.tuning.materialsPerPoint = defaultRewardTuning.materialsPerPoint * 1.4f;
             profile.tuning.defeatHopeLossPerPoint = defaultRewardTuning.defeatHopeLossPerPoint * 1.5f;
             profile.tuning.defeatCivilLossPerPoint = Mathf.Max(defaultRewardTuning.defeatCivilLossPerPoint, 2f);
             profile.tuning.defeatOxLoss = Mathf.Max(profile.tuning.defeatOxLoss, 1);
             profile.tuning.victoryHopeBonus = Mathf.Max(defaultRewardTuning.victoryHopeBonus, 8f);
             profile.tuning.itemChancePerPoint = Mathf.Max(defaultRewardTuning.itemChancePerPoint, 6f);
             break;
          case BattleEncounterType.Subterraneo:
             profile.tuning.expPerPoint = defaultRewardTuning.expPerPoint * 1.2f;
             profile.tuning.goldPerPoint = defaultRewardTuning.goldPerPoint * 0.9f;
             profile.tuning.materialsPerPoint = defaultRewardTuning.materialsPerPoint * 2.0f;
             profile.tuning.defeatHopeLossPerPoint = defaultRewardTuning.defeatHopeLossPerPoint * 1.2f;
             profile.tuning.defeatCivilLossPerPoint = defaultRewardTuning.defeatCivilLossPerPoint * 0.5f;
             profile.tuning.victoryHopeBonus = Mathf.Max(defaultRewardTuning.victoryHopeBonus * 0.8f, 4f);
             profile.tuning.itemChancePerPoint = Mathf.Max(defaultRewardTuning.itemChancePerPoint, 4f);
             break;
          case BattleEncounterType.Normal:
          default:
             profile.tuning.expPerPoint = defaultRewardTuning.expPerPoint;
             profile.tuning.goldPerPoint = defaultRewardTuning.goldPerPoint;
             profile.tuning.materialsPerPoint = defaultRewardTuning.materialsPerPoint;
             profile.tuning.defeatHopeLossPerPoint = defaultRewardTuning.defeatHopeLossPerPoint;
             profile.tuning.defeatCivilLossPerPoint = defaultRewardTuning.defeatCivilLossPerPoint;
             profile.tuning.defeatOxLoss = defaultRewardTuning.defeatOxLoss;
             profile.tuning.victoryHopeBonus = defaultRewardTuning.victoryHopeBonus;
             profile.tuning.itemChancePerPoint = defaultRewardTuning.itemChancePerPoint;
             break;
       }
    }
 }

bool TryGenerarEncuentro(
   BattleEncounterType tipo,
   EncounterZoneType zona,
   Predicate<EnemyFactionConfig> factionFilter,
   out EncounterDefinition definition,
   int faseOverride = 0,
   bool aplicarAjustePrimeraBatallaRun = false,
   bool permitirRepetirFaccion = false,
   int presupuestoExtra = 0,
   BattleEncounterType? fuentePool = null,
   bool excluirComposicionVariada = false)
{
   definition = null;
   var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
   if (atributosZona == null)
    {
       return false;
    }

   int fase = faseOverride > 0 ? faseOverride : Mathf.Max(1, atributosZona.FASE);
   Predicate<EnemyFactionConfig> filtroEfectivo = CombinarFiltroFacciones(
      AgregarFiltroFaccionPrimeraPelea(tipo, factionFilter, permitirRepetirFaccion));
   CampaignManager campaignManager = CampaignManager.Instance;
   // La ruta de respaldo de un ritual sigue siendo parte de su batalla guionada.
   bool reglasVariadas = !excluirComposicionVariada && UsaComposicionVariadaCampania(campaignManager)
      && EncounterGenerator.UsaComposicionVariada(atributosZona, zona, tipo)
      && (tipo != BattleEncounterType.Elite || !EsNodoActualRitualKaleTav());
   bool primeraNormalRegion = reglasVariadas && tipo == BattleEncounterType.Normal
      && aplicarAjustePrimeraBatallaRun && campaignManager.EsPrimeraNormalProceduralDeRegion();
   int budgetModifier = presupuestoExtra;
   if ((!reglasVariadas || tipo != BattleEncounterType.Normal) && aplicarAjustePrimeraBatallaRun)
   {
      budgetModifier += ObtenerModificadorPoolEnemigoPrimeraBatallaRun();
   }
   if (campaignManager != null
       && campaignManager.EsCombatePendienteNocturno()
       && !campaignManager.DebeUsarConfiguracionTutorial())
   {
      // De noche las normales con banda suben un escalón (+2, como una fase);
      // el resto conserva el +5 de presupuesto (pedido de Pablo 2026-12-19).
      budgetModifier += reglasVariadas && tipo == BattleEncounterType.Normal ? 2 : 5;
   }

   if (EstaActivoDebugFaccionesCombate() && tipo == BattleEncounterType.Subterraneo)
   {
      if (EncounterGenerator.TryGenerateEncounter(atributosZona, EncounterZoneType.Generico, BattleEncounterType.Normal, fase, out definition, filtroEfectivo, budgetModifier, excluirComposicionVariada: true))
      {
         definition.zoneType = EncounterZoneType.Subterraneo;
         definition.battleType = BattleEncounterType.Subterraneo;
         return true;
      }
   }

   return EncounterGenerator.TryGenerateEncounter(atributosZona, zona, tipo, fase, out definition,
      filtroEfectivo, budgetModifier, excluirComposicionVariada: !reglasVariadas, primeraNormalRegion: primeraNormalRegion,
      fuentePool: fuentePool);
}

static bool UsaComposicionVariadaCampania(CampaignManager campaignManager)
{
   return campaignManager != null && campaignManager.scAtributosZona != null
      && campaignManager.scAtributosZona.ID > 0 && !campaignManager.DebeUsarConfiguracionTutorial();
}

bool LiberarEncuentroProceduralSinPool()
{
   CampaignManager campania = CampaignManager.Instance;
   if (esBatallaFinal || EventoBatallaID != 0 || encuentroGeneradoActual != null || !UsaComposicionVariadaCampania(campania))
   {
      return false;
   }

   // Última salida ante un pool vacío o un filtro sin ningún prefab. No crear una
   // batalla vacía, otorgar premios ni inventar una facción que incumpla el filtro.
   Debug.LogError($"[Encuentro variado] No hay enemigos elegibles para {encuentroTipoActual} en región {campania.scAtributosZona.ID}, fase {campania.scAtributosZona.FASE}.");
   gameObject.SetActive(false);
   campania.LiberarEncuentroProceduralMalConfigurado();
   return true;
}

Predicate<EnemyFactionConfig> AgregarFiltroFaccionPrimeraPelea(
   BattleEncounterType tipo,
   Predicate<EnemyFactionConfig> factionFilter,
   bool permitirRepetirFaccion)
{
   CampaignManager campaignManager = CampaignManager.Instance;
   if (permitirRepetirFaccion
      || tipo == BattleEncounterType.Subterraneo
      || EstaActivoDebugFaccionesCombate()
      || campaignManager == null
      || campaignManager.DebeUsarConfiguracionTutorial())
   {
      return factionFilter;
   }

   return faction => faction != null
      && (factionFilter == null || factionFilter(faction))
      && !campaignManager.DebeExcluirFaccionDePrimeraPelea(faction.factionId);
}

int ObtenerModificadorPoolEnemigoPrimeraBatallaRun()
{
   CampaignManager campaignManager = CampaignManager.Instance;
   if (campaignManager == null)
   {
      return 0;
   }

   return campaignManager.ObtenerEstadisticaBatallasLibradas() == 0
      ? ModificadorPoolEnemigoPrimeraBatallaRun
      : 0;
}

public bool TryGenerarFaccionScout(Nodo nodo, out string factionId, out string factionName)
{
   factionId = "";
   factionName = "";
   if (nodo == null)
   {
      return false;
   }

   var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
   EncounterZoneType zonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
   BattleEncounterType tipo = ObtenerTipoEncuentroScout(nodo);

   Predicate<EnemyFactionConfig> filtro = null;
   if (nodo.tipoNodo == 15 && nodo.nodoRitual)
   {
      filtro = faction =>
         faction != null &&
         !string.IsNullOrWhiteSpace(faction.factionId) &&
         string.Equals(faction.factionId, KaleTavFactionId, StringComparison.OrdinalIgnoreCase);
   }

   bool faccionForzada = filtro != null;
   if (!TryGenerarEncuentro(tipo, zonaActual, filtro, out EncounterDefinition definition, permitirRepetirFaccion: faccionForzada) &&
       !TryGenerarEncuentro(tipo, EncounterZoneType.Generico, filtro, out definition, permitirRepetirFaccion: faccionForzada))
   {
      return false;
   }

   factionId = definition != null ? definition.factionId : "";
   factionName = definition != null ? ObtenerNombreFaccionTraducido(definition.factionId, definition.factionName) : "";
   return !string.IsNullOrWhiteSpace(factionId);
}

BattleEncounterType ObtenerTipoEncuentroScout(Nodo nodo)
{
   if (nodo == null)
   {
      return BattleEncounterType.Normal;
   }

   switch (nodo.tipoNodo)
   {
      case 8:
      case 15:
         return BattleEncounterType.Elite;
      case 11:
         return BattleEncounterType.AtaqueCaravana;
      default:
         return BattleEncounterType.Normal;
   }
}

Predicate<EnemyFactionConfig> ObtenerFiltroFaccionScoutNodoActual()
{
   Nodo nodoActual = CampaignManager.Instance != null && CampaignManager.Instance.scMapaManager != null
      ? CampaignManager.Instance.scMapaManager.nodoActual
      : null;
   string factionId = nodoActual != null ? nodoActual.ObtenerFaccionScoutReveladaId() : "";

   if (string.IsNullOrWhiteSpace(factionId))
   {
      return null;
   }

   return faction =>
      faction != null &&
      !string.IsNullOrWhiteSpace(faction.factionId) &&
      string.Equals(faction.factionId, factionId, StringComparison.OrdinalIgnoreCase);
}

bool TryGenerarEncuentroScoutForzado(BattleEncounterType tipo, EncounterZoneType zonaActual,
   out EncounterDefinition definition, bool excluirComposicionVariada = false)
{
   definition = null;
   Predicate<EnemyFactionConfig> filtroScout = ObtenerFiltroFaccionScoutNodoActual();
   if (filtroScout == null)
   {
      return false;
   }

   if (TryGenerarEncuentro(tipo, zonaActual, filtroScout, out definition, 0, true, excluirComposicionVariada: excluirComposicionVariada))
   {
      encuentroZonaActual = zonaActual;
      return true;
   }

   if (TryGenerarEncuentro(tipo, EncounterZoneType.Generico, filtroScout, out definition, 0, true, excluirComposicionVariada: excluirComposicionVariada))
   {
      encuentroZonaActual = EncounterZoneType.Generico;
      return true;
   }

   return false;
}

// Campamento en el Camino: sortea la faccion atacante entre las que pueden aparecer en un combate normal de la zona.
public bool TryElegirFaccionDefensaCampamento(out string factionId, out string factionName)
{
   factionId = "";
   factionName = "";
   var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
   if (atributosZona == null)
   {
      return false;
   }

   EncounterZoneType zonaActual = atributosZona.GetZoneTypeById(atributosZona.ID);
   if (!TryGenerarEncuentro(BattleEncounterType.Normal, zonaActual, null, out EncounterDefinition sorteo) &&
       !TryGenerarEncuentro(BattleEncounterType.Normal, EncounterZoneType.Generico, null, out sorteo))
   {
      return false;
   }

   factionId = sorteo != null ? sorteo.factionId : "";
   factionName = sorteo != null ? ObtenerNombreFaccionTraducido(sorteo.factionId, sorteo.factionName) : "";
   return !string.IsNullOrWhiteSpace(factionId);
}

// Genera la defensa de caravana del campamento con la faccion ya sorteada. Devuelve false si no hay defensa de campamento en curso.
bool TryGenerarEncuentroDefensaCampamento(EncounterZoneType zonaActual)
{
   CampamentoEnCamino campamento = CampaignManager.Instance != null ? CampaignManager.Instance.campamentoEnCamino : null;
   if (campamento == null || !campamento.DefensaEnCurso || string.IsNullOrWhiteSpace(campamento.FaccionAtacanteId))
   {
      return false;
   }

   string factionId = campamento.FaccionAtacanteId;
   Predicate<EnemyFactionConfig> filtro = faction =>
      faction != null
      && !string.IsNullOrWhiteSpace(faction.factionId)
      && string.Equals(faction.factionId, factionId, StringComparison.OrdinalIgnoreCase);

   if (TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, zonaActual, filtro, out encuentroGeneradoActual, 0, true, true))
   {
      encuentroZonaActual = zonaActual;
      return true;
   }

   if (TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, EncounterZoneType.Generico, filtro, out encuentroGeneradoActual, 0, true, true))
   {
      encuentroZonaActual = EncounterZoneType.Generico;
      return true;
   }

   // La facción anunciada se conserva. Si falta su pool de asalto, se
   // reutilizan las unidades del Normal, no el presupuesto ni las reglas de ese tipo.
   if (UsaComposicionVariadaCampania(CampaignManager.Instance))
   {
      bool armado = TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, zonaActual, filtro,
         out encuentroGeneradoActual, 0, true, true, fuentePool: BattleEncounterType.Normal)
         || TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, EncounterZoneType.Generico, filtro,
            out encuentroGeneradoActual, 0, true, true, fuentePool: BattleEncounterType.Normal);
      if (armado) encuentroZonaActual = encuentroGeneradoActual.zoneType;
      return armado;
   }

   // La faccion sorteada no tiene pool de ataque a caravana: se arma con su pool de combate normal y se marca como defensa de caravana.
   if (TryGenerarEncuentro(BattleEncounterType.Normal, zonaActual, filtro, out encuentroGeneradoActual, 0, true, true)
      || TryGenerarEncuentro(BattleEncounterType.Normal, EncounterZoneType.Generico, filtro, out encuentroGeneradoActual, 0, true, true))
   {
      encuentroGeneradoActual.battleType = BattleEncounterType.AtaqueCaravana;
      encuentroZonaActual = encuentroGeneradoActual.zoneType;
      return true;
   }

   encuentroGeneradoActual = null;
   return false;
}

bool TryGenerarEncuentroPresagioEnemigos(BattleEncounterType tipo, EncounterZoneType zonaActual, out EncounterDefinition definition)
{
   definition = null;
   CampaignManager campaignManager = CampaignManager.Instance;
   if (campaignManager == null || campaignManager.DebeUsarConfiguracionTutorial())
   {
      return false;
   }

   int presagioId = 0;
   if (campaignManager.TienePresagioActivo(PresagioCatalog.LeyDelMasFuerte))
   {
      presagioId = PresagioCatalog.LeyDelMasFuerte;
   }
   else if (campaignManager.TienePresagioActivo(PresagioCatalog.CorrompidosAlAcecho))
   {
      presagioId = PresagioCatalog.CorrompidosAlAcecho;
   }
   else if (campaignManager.TienePresagioActivo(PresagioCatalog.VenganadoresCazando))
   {
      presagioId = PresagioCatalog.VenganadoresCazando;
   }
   else if (campaignManager.TienePresagioActivo(PresagioCatalog.CentinelasLocales))
   {
      presagioId = PresagioCatalog.CentinelasLocales;
   }

   if (presagioId == 0)
   {
      return false;
   }

   bool garantizarPrimera = campaignManager.DebeGarantizarPrimeraBatallaPresagioEnemigos();
   if (presagioId == PresagioCatalog.CentinelasLocales && !garantizarPrimera)
   {
      return false;
   }

   if (!garantizarPrimera && UnityEngine.Random.Range(0f, 100f) >= 25f)
   {
      return false;
   }

   bool generado;
   if (presagioId == PresagioCatalog.CentinelasLocales)
   {
      generado = TryGenerarEncuentro(tipo, zonaActual, null, out definition, 0, true);
      if (generado)
      {
         encuentroZonaActual = zonaActual;
      }
   }
   else
   {
      string factionId = presagioId == PresagioCatalog.LeyDelMasFuerte
         ? "Bandidos"
         : presagioId == PresagioCatalog.CorrompidosAlAcecho
            ? "Corruptos"
            : VengadoresKadrynFactionId;
      Predicate<EnemyFactionConfig> filtro = faction =>
         faction != null
         && !string.IsNullOrWhiteSpace(faction.factionId)
         && string.Equals(faction.factionId, factionId, StringComparison.OrdinalIgnoreCase);

      generado = TryGenerarEncuentro(tipo, EncounterZoneType.Generico, filtro, out definition, 0, true, true);
      if (generado)
      {
         encuentroZonaActual = EncounterZoneType.Generico;
      }
   }

   if (generado)
   {
      Nodo nodoActual = campaignManager.scMapaManager != null ? campaignManager.scMapaManager.nodoActual : null;
      if (nodoActual != null && nodoActual.TieneFaccionScoutRevelada())
      {
         nodoActual.RegistrarFaccionScoutRevelada(
            definition.factionId,
            ObtenerNombreFaccionTraducido(definition.factionId, definition.factionName));
      }
   }

   return generado;
}

float AjustarChanceEncuentroPropioPresagioEnemigos(float chanceBase)
{
   CampaignManager campaignManager = CampaignManager.Instance;
   if (campaignManager == null
      || campaignManager.DebeUsarConfiguracionTutorial()
      || !campaignManager.TienePresagioActivo(PresagioCatalog.CentinelasLocales))
   {
      return chanceBase;
   }

   return Mathf.Clamp(chanceBase + 25f, 0f, 100f);
}

 bool EsNodoActualRitualKaleTav()
 {
    var manager = CampaignManager.Instance;
    if (manager == null || manager.scMapaManager == null || manager.scMapaManager.nodoActual == null)
    {
       return false;
    }

    return manager.scMapaManager.nodoActual.tipoNodo == 15 &&
           manager.scMapaManager.nodoActual.nodoRitual;
 }

 bool EsFaccionCorrupta(string factionId)
 {
    if (string.IsNullOrWhiteSpace(factionId) || corruptFactionIds == null || corruptFactionIds.Count == 0)
    {
       return false;
    }

    foreach (var id in corruptFactionIds)
    {
       if (!string.IsNullOrWhiteSpace(id) && string.Equals(id, factionId, StringComparison.OrdinalIgnoreCase))
       {
          return true;
       }
    }
    return false;
 }

 bool EsFaccionDeLista(EnemyFactionConfig faction, List<string> ids)
 {
    if (faction == null || ids == null || ids.Count == 0)
    {
       return false;
    }

    foreach (var id in ids)
    {
       if (!string.IsNullOrWhiteSpace(id) && string.Equals(id, faction.factionId, StringComparison.OrdinalIgnoreCase))
       {
          return true;
       }
    }
    return false;
 }

 bool EstaActivoDebugFaccionesCombate()
 {
    return debugRestringirEncuentrosProcedurales
       && debugEncounterFactionIds != null
       && debugEncounterFactionIds.Count > 0;
 }

 Predicate<EnemyFactionConfig> CombinarFiltroFacciones(Predicate<EnemyFactionConfig> factionFilter)
 {
    if (!EstaActivoDebugFaccionesCombate())
    {
       return factionFilter;
    }

    return faction =>
    {
       if (!EsFaccionDeLista(faction, debugEncounterFactionIds))
       {
          return false;
       }

       return factionFilter == null || factionFilter(faction);
    };
 }

 bool DeberiaGenerarBatallaCorrupta()
 {
    if (corruptFactionIds == null || corruptFactionIds.Count == 0)
    {
       return false;
    }

    float aliento = CampaignManager.Instance != null
      ? CampaignManager.Instance.GetValorAlientoNegro() / CampaignManager.HorasPorPasoMapa
      : 0f;
    float chance = Mathf.Clamp(aliento * corruptChancePerAliento, 0f, 100f);
    return UnityEngine.Random.Range(0f, 100f) < chance;
 }

 int ObtenerEncuentroBandidoFallback()
 {
    int[] encountersBandidos = { 500, 501, 502, 503 };
    return encountersBandidos[UnityEngine.Random.Range(0, encountersBandidos.Length)];
 }

 int ObtenerJefeIdAleatorio(EncounterZoneType zona, int fase)
 {
    List<int> ids = ObtenerIdsJefePorZonaYFase(zona, fase);
    if ((ids == null || ids.Count == 0) && fase != 1)
    {
        // Fallback: si la fase actual no tiene jefe configurado, usar el de fase 1 de la zona.
        ids = ObtenerIdsJefePorZonaYFase(zona, 1);
    }

    if (ids != null && ids.Count > 0)
    {
       return ids[UnityEngine.Random.Range(0, ids.Count)];
    }

    return 0;
 }

 List<int> ObtenerIdsJefePorZonaYFase(EncounterZoneType zona, int fase)
 {
    switch (zona)
    {
        case EncounterZoneType.PasoVientoHelado:
            if (fase == 1) return new List<int> { 60 };
            break;
        case EncounterZoneType.Nedukazal:
            if (fase == 1) return new List<int> { 100 };
            break;
        case EncounterZoneType.BosqueAngustiante:
        default:
            if (fase == 1) return new List<int> { 11 };
            break;
    }

    return null;
 }

 BattleRewardTuning GetRewardTuning(BattleEncounterType tipo)
 {
    if (rewardProfiles != null)
    {
       foreach (var profile in rewardProfiles)
       {
          if (profile != null && profile.battleType == tipo && profile.tuning != null)
          {
             return profile.tuning;
          }
       }
    }

    return defaultRewardTuning ?? new BattleRewardTuning();
 }

 int ObtenerMaxAliadosPermitidos()
 {
    // Si no se configuró aún, por defecto permitir todos los slots disponibles (máx. 4).
    int max = cantidadAliadosComienzo > 0 ? cantidadAliadosComienzo : 4;
    return Mathf.Clamp(max, 1, 4);
 }

 int ContarAliadosSeleccionados()
 {
    int count = 0;
    if (scAdministradorEscenas.Personaje1 != null) count++;
    if (scAdministradorEscenas.Personaje2 != null) count++;
    if (scAdministradorEscenas.Personaje3 != null) count++;
    if (scAdministradorEscenas.Personaje4 != null) count++;
    return count + ContarMilicianosEnFormacion();
 }

 void AgregarSiNoEsta(List<Personaje> lista, Personaje pers)
 {
    if (pers != null && !lista.Contains(pers))
    {
       lista.Add(pers);
    }
 }

 int ObtenerLimiteAliadosVisual()
 {
    var tutorial = CampaignManager.Instance != null ? CampaignManager.Instance.scTutorialManager : null;
    int limiteVisual = ObtenerMaxAliadosPermitidos();
    if (tutorial != null && tutorial.tutorialActivo)
    {
       if (tutorial.pasoActual < 4)
       {
          limiteVisual = Mathf.Min(limiteVisual, 1);
       }
       else if (tutorial.pasoActual < 40)
       {
          limiteVisual = Mathf.Min(limiteVisual, 3);
       }
    }

    return limiteVisual;
 }

 void AsegurarReferenciasTextoSeleccionados()
 {
    if (txtSeleccionadosPersonajes == null && UIEmpezarBatalla != null)
    {
       txtSeleccionadosPersonajes = BuscarTextoSeleccionadosEnPanel(UIEmpezarBatalla);
    }

    if (txtSeleccionadosPersonajesCaravana == null && UIEmpezarBatallaACaravana != null)
    {
       txtSeleccionadosPersonajesCaravana = BuscarTextoSeleccionadosEnPanel(UIEmpezarBatallaACaravana);
    }
 }

 TextMeshProUGUI BuscarTextoSeleccionadosEnPanel(GameObject panel)
 {
    if (panel == null)
    {
       return null;
    }

    foreach (TextMeshProUGUI texto in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
    {
       if (texto != null && texto.gameObject.name == "Cantidadtxt")
       {
          return texto;
       }
    }

    return null;
 }

 void ActualizarTextoSeleccionadosPersonajes(string texto)
 {
    AsegurarReferenciasTextoSeleccionados();

    if (txtSeleccionadosPersonajes != null)
    {
       txtSeleccionadosPersonajes.text = texto;
    }

    if (txtSeleccionadosPersonajesCaravana != null)
    {
       txtSeleccionadosPersonajesCaravana.text = texto;
    }
 }

 bool EstaSeleccionado(Personaje pers)
 {
    return pers != null
      && (scAdministradorEscenas.Personaje1 == pers
      || scAdministradorEscenas.Personaje2 == pers
      || scAdministradorEscenas.Personaje3 == pers
      || scAdministradorEscenas.Personaje4 == pers);
 }

 Personaje ObtenerPersonajeEnSlot(int indice)
 {
    switch (indice)
    {
       case 0: return scAdministradorEscenas.Personaje1;
       case 1: return scAdministradorEscenas.Personaje2;
       case 2: return scAdministradorEscenas.Personaje3;
       case 3: return scAdministradorEscenas.Personaje4;
       default: return null;
    }
 }

 void AsignarPersonajeEnSlot(int indice, Personaje pers)
 {
    if (pers != null)
    {
       Milicia?.VaciarPosicion(indice); // una posicion tiene personaje o miliciano, nunca ambos
    }

    switch (indice)
    {
       case 0:
          scAdministradorEscenas.Personaje1 = pers;
          break;
       case 1:
          scAdministradorEscenas.Personaje2 = pers;
          break;
       case 2:
          scAdministradorEscenas.Personaje3 = pers;
          break;
       case 3:
          scAdministradorEscenas.Personaje4 = pers;
          break;
    }
 }

 static int CompararPersonajesPorMenorHerida(Personaje a, Personaje b)
 {
    if (ReferenceEquals(a, b))
    {
       return 0;
    }

    if (a == null)
    {
       return 1;
    }

    if (b == null)
    {
       return -1;
    }

    bool aEsGuardia = EsGuardiaParaCaravana(a);
    bool bEsGuardia = EsGuardiaParaCaravana(b);
    int comparacion = bEsGuardia.CompareTo(aEsGuardia);
    if (comparacion != 0)
    {
       return comparacion;
    }

    float vidaMaximaA = Mathf.Max(1f, a.fVidaMaxima);
    float vidaMaximaB = Mathf.Max(1f, b.fVidaMaxima);
    float porcentajeVidaA = Mathf.Clamp01(a.fVidaActual / vidaMaximaA);
    float porcentajeVidaB = Mathf.Clamp01(b.fVidaActual / vidaMaximaB);

    comparacion = porcentajeVidaB.CompareTo(porcentajeVidaA);
    if (comparacion != 0)
    {
       return comparacion;
    }

    comparacion = b.fVidaActual.CompareTo(a.fVidaActual);
    if (comparacion != 0)
    {
       return comparacion;
    }

    comparacion = b.fVidaMaxima.CompareTo(a.fVidaMaxima);
    if (comparacion != 0)
    {
       return comparacion;
    }

    return string.Compare(a.sNombre, b.sNombre, StringComparison.Ordinal);
 }

 void PreseleccionarHeroesMenosHeridosParaBatallaConRefuerzos()
 {
    if (scAdministradorEscenas == null || CampaignManager.Instance == null || CampaignManager.Instance.scMenuPersonajes == null)
    {
       return;
    }

    scAdministradorEscenas.Personaje1 = null;
    scAdministradorEscenas.Personaje2 = null;
    scAdministradorEscenas.Personaje3 = null;
    scAdministradorEscenas.Personaje4 = null;
    Milicia?.LimpiarFormacion(); // sin milicianos en la formacion: todos quedan como refuerzos

    List<Personaje> candidatos = new List<Personaje>();
    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
       if (pers == null || pers.Camp_Muerto || pers.EstaIncapacitadoPorHeridas())
       {
          continue;
       }

       if (!EsGuardiaParaCaravana(pers) && pers.fVidaActual <= 1f)
       {
          continue;
       }

       candidatos.Add(pers);
    }

    candidatos.Sort(CompararPersonajesPorMenorHerida);

    int maxAliados = Mathf.Clamp(ObtenerMaxAliadosPermitidos(), 1, 4);
    for (int i = 0; i < maxAliados && i < candidatos.Count; i++)
    {
       AsignarPersonajeEnSlot(i, candidatos[i]);
    }
 }

 int ObtenerIndicePrimerSlotLibre(int maxAliados)
 {
    for (int i = 0; i < maxAliados; i++)
    {
       if (PosicionLibre(i))
       {
          return i;
       }
    }

    return -1;
 }

 int ObtenerIndiceUltimoSlotOcupado(int maxAliados)
 {
    for (int i = maxAliados - 1; i >= 0; i--)
    {
       if (!PosicionLibre(i))
       {
          return i;
       }
    }

    return -1;
 }

 bool QuitarPersonajeSeleccionado(Personaje pers)
 {
    for (int i = 0; i < 4; i++)
    {
       if (ObtenerPersonajeEnSlot(i) == pers)
       {
          AsignarPersonajeEnSlot(i, null);
          return true;
       }
    }

    return false;
 }

 List<Personaje> ObtenerSeleccionadosEnOrden()
 {
    var seleccionados = new List<Personaje>(4);
    AgregarSiNoEsta(seleccionados, scAdministradorEscenas.Personaje1);
    AgregarSiNoEsta(seleccionados, scAdministradorEscenas.Personaje2);
    AgregarSiNoEsta(seleccionados, scAdministradorEscenas.Personaje3);
    AgregarSiNoEsta(seleccionados, scAdministradorEscenas.Personaje4);
    return seleccionados;
 }

 void LimpiarContenedor(GameObject contenedor)
 {
    if (contenedor == null)
    {
       return;
    }

    foreach (Transform child in contenedor.transform)
    {
       Destroy(child.gameObject);
    }
 }

 void ActualizarVisibilidadListasBatalla()
 {
    bool mostrarListaSecundaria = UITerminarBatalla == null || !UITerminarBatalla.activeInHierarchy;
    if (contenedorUIPersonajesFuera != null)
    {
       contenedorUIPersonajesFuera.SetActive(mostrarListaSecundaria);
    }

    RefrescarBotonesPersonaje(contenedorUIPersonajes, mostrarListaSecundaria);
    RefrescarBotonesPersonaje(contenedorUIPersonajesFuera, mostrarListaSecundaria);
 }

 void RefrescarBotonesPersonaje(GameObject contenedor, bool mostrarPreviewPersonaje)
 {
    if (contenedor == null)
    {
       return;
    }

    foreach (Transform child in contenedor.transform)
    {
       btnPersonaje btn = child.GetComponent<btnPersonaje>();
       if (btn != null)
       {
          if (child.TryGetComponent<HoverVistaCampania>(out var preview))
          {
             preview.enabled = mostrarPreviewPersonaje;
          }
          btn.RepresentarTodo();
       }
    }
 }

 RefuerzoAliadoCaravanaOrdenItem CrearRefuerzoCaravanaDesdePersonaje(Personaje pers)
 {
    if (pers == null)
    {
       return null;
    }

    if (CampaignManager.Instance != null)
    {
       CampaignManager.Instance.SincronizarAparienciaVisualPersonaje(pers);
    }

    return new RefuerzoAliadoCaravanaOrdenItem
    {
       id = "personaje:" + pers.GetInstanceID(),
       tipo = TipoRefuerzoAliadoCaravana.Personaje,
       personaje = pers,
       nombreVisible = pers.sNombre,
       retrato = pers.spRetrato
    };
 }

 RefuerzoAliadoCaravanaOrdenItem CrearRefuerzoCaravanaDesdePrefab(GameObject prefabRefuerzo, int indice)
 {
    if (prefabRefuerzo == null)
    {
       return null;
    }

    Unidad unidad = prefabRefuerzo.GetComponent<Unidad>();
    string nombreVisible = unidad != null && !string.IsNullOrWhiteSpace(unidad.uNombre)
      ? unidad.uNombre
      : prefabRefuerzo.name;
    ContenedorPrefabs prefabs = scAdministradorEscenas.ContenedorPrefabsBatalla;
    Sprite retrato;
    if (prefabRefuerzo == prefabs.Miliciano2)
       retrato = Resources.Load<Sprite>("Imagenes/RefuerzoBallesta");
    else if (prefabRefuerzo == prefabs.Miliciano1)
       retrato = Resources.Load<Sprite>("Imagenes/RefuerzoLanza");
    else
       retrato = unidad != null ? unidad.uRetrato : null;

    return new RefuerzoAliadoCaravanaOrdenItem
    {
       id = "unidad:" + indice + ":" + prefabRefuerzo.name,
       tipo = TipoRefuerzoAliadoCaravana.UnidadPrefab,
       prefabRefuerzo = prefabRefuerzo,
       esIconoMilicia = prefabRefuerzo == prefabs.Miliciano1 || prefabRefuerzo == prefabs.Miliciano2,
       nombreVisible = nombreVisible,
       retrato = retrato
    };
 }

 List<RefuerzoAliadoCaravanaOrdenItem> ObtenerCandidatosRefuerzosCaravana()
 {
    var candidatos = new List<RefuerzoAliadoCaravanaOrdenItem>();
    if (CampaignManager.Instance == null || CampaignManager.Instance.scMenuPersonajes == null)
    {
       return candidatos;
    }

    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
       if (pers == null || pers.Camp_Muerto || pers.fVidaActual <= 1 || pers.EstaIncapacitadoPorHeridas() || EstaSeleccionado(pers))
       {
          continue;
       }

       RefuerzoAliadoCaravanaOrdenItem refuerzoPersonaje = CrearRefuerzoCaravanaDesdePersonaje(pers);
       if (refuerzoPersonaje != null)
       {
          candidatos.Add(refuerzoPersonaje);
       }
    }

    if (scAdministradorEscenas == null || scAdministradorEscenas.ContenedorPrefabsBatalla == null)
    {
       return candidatos;
    }

    // Cada miliciano propio fuera de la formacion inicial es un refuerzo.
    candidatos.AddRange(ObtenerRefuerzosMilicia());
    return candidatos;
 }

 void SincronizarOrdenRefuerzosCaravana()
 {
    List<RefuerzoAliadoCaravanaOrdenItem> candidatos = ObtenerCandidatosRefuerzosCaravana();
    Dictionary<string, RefuerzoAliadoCaravanaOrdenItem> candidatosPorId = new Dictionary<string, RefuerzoAliadoCaravanaOrdenItem>();
    foreach (RefuerzoAliadoCaravanaOrdenItem candidato in candidatos)
    {
       if (candidato == null || string.IsNullOrWhiteSpace(candidato.id) || candidatosPorId.ContainsKey(candidato.id))
       {
          continue;
       }

       candidatosPorId.Add(candidato.id, candidato);
    }

    ordenRefuerzosCaravana.RemoveAll(refuerzo =>
      refuerzo == null
      || string.IsNullOrWhiteSpace(refuerzo.id)
      || !candidatosPorId.ContainsKey(refuerzo.id));

    for (int i = 0; i < ordenRefuerzosCaravana.Count; i++)
    {
       RefuerzoAliadoCaravanaOrdenItem refuerzo = ordenRefuerzosCaravana[i];
       ordenRefuerzosCaravana[i] = candidatosPorId[refuerzo.id];
    }

    foreach (RefuerzoAliadoCaravanaOrdenItem candidato in candidatos)
    {
       bool yaExiste = false;
       foreach (RefuerzoAliadoCaravanaOrdenItem existente in ordenRefuerzosCaravana)
       {
          if (existente != null && existente.id == candidato.id)
          {
             yaExiste = true;
             break;
          }
       }

       if (!yaExiste)
       {
          ordenRefuerzosCaravana.Add(candidato);
       }
    }
 }

 void ReiniciarOrdenRefuerzosCaravana()
 {
    ordenRefuerzosCaravana.Clear();
    SincronizarOrdenRefuerzosCaravana();
 }

 bool DebeUsarListaRefuerzosAliados()
 {
    return esBatallaFinal
      || esBatallaRitualKaleTav
      || (UIEmpezarBatallaACaravana != null && UIEmpezarBatallaACaravana.activeInHierarchy);
 }

 public bool PuedeReordenarRefuerzoCaravana(btnPersonaje btn)
 {
    return btn != null
      && DebeUsarListaRefuerzosAliados()
      && contenedorUIPersonajesFuera != null
      && btn.transform.parent == contenedorUIPersonajesFuera.transform;
 }

 public void ReordenarRefuerzoCaravana(btnPersonaje btn, Vector2 posicionPantalla, Camera uiCamera)
 {
    if (!PuedeReordenarRefuerzoCaravana(btn))
    {
       return;
    }

    RectTransform padre = contenedorUIPersonajesFuera.transform as RectTransform;
    if (padre == null)
    {
       return;
    }

    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, posicionPantalla, uiCamera, out Vector2 puntoLocal))
    {
       return;
    }

    LayoutRebuilder.ForceRebuildLayoutImmediate(padre);
    bool usarEjeVertical = DebeReordenarRefuerzoCaravanaEnVertical(padre);
    float posicionComparacion = usarEjeVertical ? -puntoLocal.y : puntoLocal.x;
    int nuevoIndice = 0;
    for (int i = 0; i < padre.childCount; i++)
    {
       Transform child = padre.GetChild(i);
       if (child == btn.transform)
       {
          continue;
       }

       RectTransform childRect = child as RectTransform;
       if (childRect == null)
       {
          continue;
       }

       Vector3 centroMundo = childRect.TransformPoint(childRect.rect.center);
       Vector3 centroLocal = padre.InverseTransformPoint(centroMundo);
       float centroComparacion = usarEjeVertical ? -centroLocal.y : centroLocal.x;
       if (posicionComparacion > centroComparacion)
       {
          nuevoIndice++;
       }
    }

    int indiceClampeado = Mathf.Clamp(nuevoIndice, 0, padre.childCount - 1);
    if (btn.transform.GetSiblingIndex() != indiceClampeado)
    {
       btn.transform.SetSiblingIndex(indiceClampeado);
    }
 }

 bool DebeReordenarRefuerzoCaravanaEnVertical(RectTransform contenedor)
 {
    if (contenedor == null)
    {
       return false;
    }

    VerticalLayoutGroup verticalLayout = contenedor.GetComponent<VerticalLayoutGroup>();
    if (verticalLayout != null)
    {
       return true;
    }

    GridLayoutGroup gridLayout = contenedor.GetComponent<GridLayoutGroup>();
    return gridLayout != null && gridLayout.startAxis == GridLayoutGroup.Axis.Vertical;
 }

 public void ConfirmarOrdenRefuerzosCaravanaDesdeUI()
 {
    // La formación E ya mantiene el orden del modelo, incluso con varias páginas.
    if (formacion != null && formacion.Visible)
    {
       SincronizarOrdenRefuerzosCaravana();
       return;
    }
    if (contenedorUIPersonajesFuera == null)
    {
       return;
    }

    ordenRefuerzosCaravana.Clear();
    foreach (Transform child in contenedorUIPersonajesFuera.transform)
    {
       btnPersonaje btn = child.GetComponent<btnPersonaje>();
       RefuerzoAliadoCaravanaOrdenItem refuerzo = btn != null ? btn.ObtenerRefuerzoCaravanaRepresentado() : null;
       if (refuerzo != null)
       {
          ordenRefuerzosCaravana.Add(refuerzo);
       }
    }

    SincronizarOrdenRefuerzosCaravana();
 }

 public List<RefuerzoAliadoCaravanaOrdenItem> ObtenerOrdenRefuerzosAliadosCaravana()
 {
    SincronizarOrdenRefuerzosCaravana();
    return new List<RefuerzoAliadoCaravanaOrdenItem>(ordenRefuerzosCaravana);
 }

 void CrearBotonPersonajeEnContenedor(GameObject contenedor, Personaje pers, bool seleccionado, float escala)
 {
    if (contenedor == null || prefabBtnPersonaje == null || pers == null)
    {
       return;
    }

    GameObject btnPers = Instantiate(prefabBtnPersonaje, contenedor.transform);
    btnPersonaje btn = btnPers.GetComponent<btnPersonaje>();
    if (btn == null)
    {
       return;
    }

    btn.personajeRepresentado = pers;
    btn.RepresentarTodo();
    btn.SetSeleccionado(seleccionado);
    btnPers.transform.localScale = Vector3.one * escala;
    FichaPersonajeCampania.AñadirHover(btnPers, pers);
 }

 void CrearBotonRefuerzoCaravanaEnContenedor(GameObject contenedor, RefuerzoAliadoCaravanaOrdenItem refuerzo, float escala)
 {
    if (contenedor == null || prefabBtnPersonaje == null || refuerzo == null)
    {
       return;
    }

    GameObject btnPers = Instantiate(prefabBtnPersonaje, contenedor.transform);
    btnPersonaje btn = btnPers.GetComponent<btnPersonaje>();
    if (btn == null)
    {
       return;
    }

    btn.ConfigurarRefuerzoCaravana(refuerzo);
    btn.SetSeleccionado(false);
    btnPers.transform.localScale = Vector3.one * escala;
    FichaPersonajeCampania.AñadirHover(btnPers, refuerzo.personaje);
 }

 void PoblarListaBatallaNormal()
 {
    List<Personaje> seleccionados = ObtenerSeleccionadosEnOrden();
    HashSet<Personaje> seleccionadosSet = new HashSet<Personaje>(seleccionados);

    foreach (Personaje pers in seleccionados)
    {
       CrearBotonPersonajeEnContenedor(contenedorUIPersonajes, pers, true, 1.2f);
    }

    if (UITerminarBatalla != null && UITerminarBatalla.activeInHierarchy)
    {
       return;
    }

    if (CampaignManager.Instance == null
      || CampaignManager.Instance.scMenuPersonajes == null
      || contenedorUIPersonajesFuera == null)
    {
       return;
    }

    foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
    {
       if (pers == null || pers.Camp_Muerto || seleccionadosSet.Contains(pers))
       {
          continue;
       }

       CrearBotonPersonajeEnContenedor(contenedorUIPersonajesFuera, pers, false, 1f);
    }
 }

 void PoblarListaAtaqueCaravana()
 {
    List<Personaje> seleccionados = ObtenerSeleccionadosEnOrden();
    foreach (Personaje pers in seleccionados)
    {
       CrearBotonPersonajeEnContenedor(contenedorUIPersonajes, pers, true, 1f);
    }

    if (UITerminarBatalla != null && UITerminarBatalla.activeInHierarchy)
    {
      return;
    }

    if (contenedorUIPersonajesFuera == null)
    {
       return;
    }

    SincronizarOrdenRefuerzosCaravana();
    foreach (RefuerzoAliadoCaravanaOrdenItem refuerzo in ordenRefuerzosCaravana)
    {
       CrearBotonRefuerzoCaravanaEnContenedor(contenedorUIPersonajesFuera, refuerzo, 1f);
    }
 }

 void AjustarSeleccionAlMaximo()
 {
    AjustarSeleccionAlMaximo(ObtenerMaxAliadosPermitidos());
 }

 void AjustarSeleccionAlMaximo(int maxPermitidos)
 {
    // Personajes y milicianos comparten las posiciones: se compactan juntos respetando el orden.
    CompactarFormacion(Mathf.Clamp(maxPermitidos, 1, 4));
 }


 public void ActualizarLista()
{
   var tutorial = CampaignManager.Instance != null ? CampaignManager.Instance.scTutorialManager : null;
   int limiteVisual = ObtenerLimiteAliadosVisual();

   AjustarSeleccionAlMaximo(limiteVisual);

   int seleccionados = ContarAliadosSeleccionados();

        string textoSeleccionados;
        if (tutorial != null && tutorial.tutorialActivo && tutorial.pasoActual < 4)
        {
            textoSeleccionados = $"{seleccionados}/1"; // Forzar a 1 durante el tutorial
        }
        else if (tutorial != null && tutorial.tutorialActivo && tutorial.pasoActual < 40)
        {
            textoSeleccionados = $"{seleccionados}/3";
        }
        else
        {
            textoSeleccionados = $"{seleccionados}/" + limiteVisual;
        }

        ActualizarTextoSeleccionadosPersonajes(textoSeleccionados);
    // Verifica si todos los personajes son null
    bool todosVacios = scAdministradorEscenas.Personaje1 == null &&
                       scAdministradorEscenas.Personaje2 == null &&
                       scAdministradorEscenas.Personaje3 == null &&
                       scAdministradorEscenas.Personaje4 == null &&
                       ContarMilicianosEnFormacion() == 0;

        if (DebeExigirTresParticipantesBatallaFinalTutorial()
            || (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 50))
        {
            btnComenzar.SetActive(seleccionados > 2);

        }
        else
        {
            // Configura el estado del botón basíndose en si hay personajes seleccionados o no
            btnComenzar.SetActive(!todosVacios);
        }

    LimpiarContenedor(contenedorUIPersonajes);
    LimpiarContenedor(contenedorUIPersonajesFuera);

        if (DebeUsarListaRefuerzosAliados())
        {
            PoblarListaAtaqueCaravana();
        }
        else
        {
            PoblarListaBatallaNormal();
        }

    ActualizarTextoFaccionBatalla();
    ActualizarClimaPreparacion();
    ActualizarVisibilidadListasBatalla();
    MostrarFormacion();
    return;


    foreach (Transform transform in contenedorUIPersonajes.transform)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
            {
                Destroy(transform.gameObject);
            }

        if (!UIEmpezarBatallaACaravana.activeInHierarchy)
        {
            foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
            {
                if (!pers.Camp_Muerto)
                {
                    GameObject btnPers = Instantiate(prefabBtnPersonaje, contenedorUIPersonajes.transform);
                    btnPersonaje btn = btnPers.GetComponent<btnPersonaje>();
                    if (btn != null)
                    {
                        btn.personajeRepresentado = pers;
                    }
                }

            }
        }
        else //Si es ataque a la caravana, solo muestra los personajes haciendo guardia
        {
            foreach (Personaje pers in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
            {
                if (!pers.Camp_Muerto && pers.fVidaActual > 1) //Si no está muerto y tiene vida
                {
                    if (EsGuardiaParaCaravana(pers))
                    {
                        GameObject btnPers = Instantiate(prefabBtnPersonaje, contenedorUIPersonajes.transform);
                        btnPersonaje btn = btnPers.GetComponent<btnPersonaje>();
                        if (btn != null)
                        {
                            btn.personajeRepresentado = pers;
                        }
                    }

                }
            }
        }

        foreach (Transform child in contenedorUIPersonajes.transform)
        {
            // Intenta obtener el componente btnPersonaje del hijo
            btnPersonaje btn = child.GetComponent<btnPersonaje>();

            if (btn != null) // Asegúrate de que el componente btnPersonaje exista
            {
                btn.RepresentarTodo();

                bool estaSeleccionado =
                    scAdministradorEscenas.Personaje1 == btn.personajeRepresentado ||
                    scAdministradorEscenas.Personaje2 == btn.personajeRepresentado ||
                    scAdministradorEscenas.Personaje3 == btn.personajeRepresentado ||
                    scAdministradorEscenas.Personaje4 == btn.personajeRepresentado;

                btn.SetSeleccionado(estaSeleccionado);

            }
        }


    ActualizarTextoFaccionBatalla();

 }

 void ActualizarClimaPreparacion()
 {
    if (txtPoderaliado != null) txtPoderaliado.gameObject.SetActive(false);
    if (txtPoderenemigo != null) txtPoderenemigo.gameObject.SetActive(false);
    if (UITerminarBatalla != null && UITerminarBatalla.activeInHierarchy) return;

    bool defensa = UIEmpezarBatallaACaravana != null && UIEmpezarBatallaACaravana.activeInHierarchy;
    GameObject panel = defensa ? UIEmpezarBatallaACaravana : UIEmpezarBatalla;
    if (panel == null || !panel.activeInHierarchy) return;
    ClimaPreparacionBatalla widget = defensa ? climaDefensaCaravana : climaBatallaNormal;
    if (widget == null)
    {
       Transform aliado = panel.transform.Find("txtPodAliado");
       Transform enemigo = panel.transform.Find("txtPodEnemigo");
       if (aliado != null) aliado.gameObject.SetActive(false);
       if (enemigo != null) enemigo.gameObject.SetActive(false);
       widget = new ClimaPreparacionBatalla(panel.transform);
       if (defensa) climaDefensaCaravana = widget;
       else climaBatallaNormal = widget;
    }
    widget.Actualizar(EventoBatallaID, encuentroGeneradoActual, CampaignManager.Instance);
 }

 void RefrescarTextosUIBatallaSegunIdioma()
 {
    int idiomaActual = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    if (idiomaUIBatallaCache == idiomaActual)
    {
       return;
    }

    idiomaUIBatallaCache = idiomaActual;
    ActualizarTextoFaccionBatalla();
    ActualizarClimaPreparacion();
 }

 void ActualizarTextoFaccionBatalla()
 {
    if (faccionBatalla == null)
    {
       return;
    }

    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;

    if (esEmboscadaEnemiga == 1)
    {
       faccionBatalla.text = ObtenerTextoEmboscadaEnemigaPorIdioma(idioma);
       faccionBatalla.gameObject.SetActive(true);
       return;
    }

    if (encuentroGeneradoActual == null)
    {
       faccionBatalla.text = string.Empty;
       faccionBatalla.gameObject.SetActive(false);
       return;
    }

    string nombreFaccion = ObtenerNombreFaccionTraducido(encuentroGeneradoActual.factionId, encuentroGeneradoActual.factionName);
    if (string.IsNullOrWhiteSpace(nombreFaccion))
    {
       faccionBatalla.text = string.Empty;
       faccionBatalla.gameObject.SetActive(false);
       return;
    }

    if (esEmboscadaEnemiga == 2)
    {
       faccionBatalla.text = ObtenerPrefijoEmboscadaAliadaPorIdioma(idioma) + nombreFaccion;
       faccionBatalla.gameObject.SetActive(true);
       return;
    }

    faccionBatalla.text = ObtenerPrefijoFaccionPorIdioma(idioma) + nombreFaccion;
    faccionBatalla.gameObject.SetActive(true);
 }

 public string ObtenerNombreFaccionTraducido(string factionId, string factionName)
 {
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
    string nombreBase = !string.IsNullOrWhiteSpace(factionName) ? factionName : factionId;
    if (string.IsNullOrWhiteSpace(nombreBase))
    {
       return string.Empty;
    }

    string traducido = TraducirFaccionPorIdioma(nombreBase, idioma);
    if (!string.Equals(traducido, nombreBase, StringComparison.OrdinalIgnoreCase))
    {
       return traducido;
    }

    if (!string.IsNullOrWhiteSpace(factionId) && !string.Equals(factionId, nombreBase, StringComparison.OrdinalIgnoreCase))
    {
       string traducidoPorId = TraducirFaccionPorIdioma(factionId, idioma);
       if (!string.Equals(traducidoPorId, factionId, StringComparison.OrdinalIgnoreCase))
       {
          return traducidoPorId;
       }
    }

    return nombreBase;
 }

 string TraducirFaccionPorIdioma(string nombreBase, int idioma)
 {
    if (string.IsNullOrWhiteSpace(nombreBase))
    {
       return nombreBase;
    }

    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
       return ChineseLocalization.Get(nombreBase,
          TraduccionesFaccionEn.TryGetValue(nombreBase, out string ingles) ? ingles : nombreBase);
    }

    if (idioma == TRADU.IdiomaIngles && TraduccionesFaccionEn.TryGetValue(nombreBase, out string traduccionEn))
    {
       return traduccionEn;
    }

    if (idioma == TRADU.IdiomaPortugues && TraduccionesFaccionPtBr.TryGetValue(nombreBase, out string traduccionPt))
    {
       return traduccionPt;
    }

    return nombreBase;
 }

 string ObtenerPrefijoFaccionPorIdioma(int idioma)
 {
    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
       return ChineseLocalization.Get("Facción enemiga: ", "Enemy faction: ");
    }
    if (idioma == TRADU.IdiomaIngles)
   {
       return "Enemy faction: ";
    }

    if (idioma == TRADU.IdiomaPortugues)
    {
       return "Facção inimiga: ";
    }

    return "Facción enemiga: ";
 }

 string ObtenerTextoEmboscadaEnemigaPorIdioma(int idioma)
 {
    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
       return ChineseLocalization.Get("La caravana ha sido emboscada!", "The caravan has been ambushed!");
    }
    if (idioma == TRADU.IdiomaIngles)
    {
       return "The caravan has been ambushed!";
    }

    if (idioma == TRADU.IdiomaPortugues)
    {
       return "A caravana foi emboscada!";
    }

    return "La caravana ha sido emboscada!";
 }

 string ObtenerPrefijoEmboscadaAliadaPorIdioma(int idioma)
 {
    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
       return ChineseLocalization.Get("Has emboscado a los enemigos: ", "You ambushed the enemies: ");
    }
    if (idioma == TRADU.IdiomaIngles)
    {
       return "You ambushed the enemies: ";
    }

    if (idioma == TRADU.IdiomaPortugues)
    {
       return "Você emboscou os inimigos: ";
    }

    return "Has emboscado a los enemigos: ";
 }
 
public void DejanEnListaParticipantesSolo()
 {
  LimpiarContenedor(contenedorUIPersonajesFuera);

  if (UITerminarBatalla != null && UITerminarBatalla.activeInHierarchy)
  {
    ActualizarVisibilidadListasBatalla();
  }

  
  foreach (Transform boton in contenedorUIPersonajes.transform)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
   {
           btnPersonaje btn = boton.gameObject.GetComponent<btnPersonaje>();
           
            bool participo = false;

            if(btn.personajeRepresentado == scAdministradorEscenas.Personaje1)
            {participo = true;}
            if(btn.personajeRepresentado == scAdministradorEscenas.Personaje2)
            {participo = true;}
             if(btn.personajeRepresentado == scAdministradorEscenas.Personaje3)
            {participo = true;}
             if(btn.personajeRepresentado == scAdministradorEscenas.Personaje4)
            {participo = true;}
            
            if(!participo)
            {
             Destroy(boton.gameObject);
            }
            else
            {
             btn.representarVida();
             // Pantalla de resultados: sin ficha de preview del personaje, para que no tape el hover de la insignia de heridas.
             HoverVistaCampania fichaPreview = boton.GetComponent<HoverVistaCampania>();
             if (fichaPreview != null)
             {
                fichaPreview.Ocultar();
                Destroy(fichaPreview);
             }
            }
    }

  ColocarInsigniasCaidas(); // resultado de la tirada de Gravedad sobre el retrato de cada caido
  }

 internal int ParticipantesTutorial => scAdministradorEscenas ? ContarAliadosSeleccionados() : 0;

 public void Seleccionar(Personaje pers)
 {
     // Verificar si el personaje ya está seleccionado en alguna posición
    if (pers == null || scAdministradorEscenas == null)
    {
       return;
    }

    if (UIEmpezarBatallaACaravana == null || !UIEmpezarBatallaACaravana.activeInHierarchy)
    {
       if (QuitarPersonajeSeleccionado(pers))
       {
          RuntimeAnalytics.TrackDesign("battle", "party_deselect", RuntimeAnalytics.ClassToken(pers));
          ActualizarLista();
          return;
       }

       if (pers.EstaIncapacitadoPorHeridas()) // Moribundo o en camilla: no combate
       {
          return;
       }

       int maxAliadosNormales = ObtenerLimiteAliadosVisual();
       int indiceLibre = ObtenerIndicePrimerSlotLibre(maxAliadosNormales);
       if (indiceLibre >= 0)
       {
          AsignarPersonajeEnSlot(indiceLibre, pers);
       }
       else
       {
          int indiceReemplazo = ObtenerIndiceUltimoSlotOcupado(maxAliadosNormales);
          if (indiceReemplazo >= 0)
          {
             AsignarPersonajeEnSlot(indiceReemplazo, pers);
          }
       }

       ActualizarLista();
       RuntimeAnalytics.TrackDesign("battle", "party_select", RuntimeAnalytics.ClassToken(pers));
       return;
    }

    if (scAdministradorEscenas.Personaje1 == pers)
    {
        scAdministradorEscenas.Personaje1 = null;
        RuntimeAnalytics.TrackDesign("battle", "party_deselect", RuntimeAnalytics.ClassToken(pers));
        ActualizarLista();
        return;
    }
    if (scAdministradorEscenas.Personaje2 == pers)
    {
        scAdministradorEscenas.Personaje2 = null;
        RuntimeAnalytics.TrackDesign("battle", "party_deselect", RuntimeAnalytics.ClassToken(pers));
        ActualizarLista();
        return;
    }
    if (scAdministradorEscenas.Personaje3 == pers)
    {
        scAdministradorEscenas.Personaje3 = null;
        RuntimeAnalytics.TrackDesign("battle", "party_deselect", RuntimeAnalytics.ClassToken(pers));
        ActualizarLista();
        return;
    }
    if (scAdministradorEscenas.Personaje4 == pers)
    {
        scAdministradorEscenas.Personaje4 = null;
        RuntimeAnalytics.TrackDesign("battle", "party_deselect", RuntimeAnalytics.ClassToken(pers));
        ActualizarLista();
        return;
    }
    int maxAliados = ObtenerMaxAliadosPermitidos();
    int seleccionadosActuales = ContarAliadosSeleccionados();
    if (seleccionadosActuales >= maxAliados)
    {
        return;
    }
    // Primera posicion libre (sin personaje ni miliciano); si no hay, reemplaza la cuarta.
    int indiceLibreCaravana = ObtenerIndicePrimerSlotLibre(4);
    AsignarPersonajeEnSlot(indiceLibreCaravana >= 0 ? indiceLibreCaravana : 3, pers);

    ActualizarLista();
    RuntimeAnalytics.TrackDesign("battle", "party_select", RuntimeAnalytics.ClassToken(pers));

   

    
 }
 [SerializeField] TextMeshProUGUI txtSeleccionadosPersonajes;
 [SerializeField] TextMeshProUGUI txtSeleccionadosPersonajesCaravana;
 public int esEmboscadaEnemiga;
  public int EventoBatallaID = 0;
    public int cantidadAliadosComienzo;
  private bool EsNodoActualBatallaFinalTutorial()
  {
      CampaignManager campaignManager = CampaignManager.Instance;
      var tutorialManager = campaignManager != null ? campaignManager.scTutorialManager : null;
      return tutorialManager != null
          && campaignManager.DebeUsarConfiguracionTutorial()
          && campaignManager.scMapaManager != null
          && tutorialManager.EsBatallaFinalTutorial(campaignManager.scMapaManager.nodoActual);
  }

  private bool DebeExigirTresParticipantesBatallaFinalTutorial()
  {
      CampaignManager campaignManager = CampaignManager.Instance;
      return EventoBatallaID == 701
          && campaignManager != null
          && campaignManager.DebeUsarConfiguracionTutorial();
  }

  public void EventoBatallaNormal(int n, int esEmboscada = 0)
    {
        esBatallaFinal = false;
        esBatallaRitualKaleTav = false;
        esEmboscadaEnemiga = esEmboscada;

        gameObject.SetActive(true);
        UIEmpezarBatalla.SetActive(true);
        UIEmpezarBatallaACaravana.SetActive(false);
        UITerminarBatalla.SetActive(false);

        cantidadAliadosComienzo = 3;
        AjustarSeleccionAlMaximo();

        encuentroGeneradoActual = null;
        encuentroTipoActual = BattleEncounterType.Normal;
        EventoBatallaID = n;

        var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
        EncounterZoneType zonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
        encuentroZonaActual = zonaActual;

        if (EsNodoActualBatallaFinalTutorial())
        {
            EventoBatallaID = 701;
            encuentroGeneradoActual = null;
            ActualizarLista();
            return;
        }

        bool forzarBandidos = n == EventoEspecialDefenderCivilesBandidos;
        if (n == 0 || forzarBandidos)
        {
            bool generado = false;
            float chanceEncuentroPropio = atributosZona != null ? atributosZona.GetChanceEncuentroPropio(zonaActual) : 70f;
            chanceEncuentroPropio = AjustarChanceEncuentroPropioPresagioEnemigos(chanceEncuentroPropio);
            Predicate<EnemyFactionConfig> filtroBandidos = forzarBandidos ? (f => EsFaccionDeLista(f, banditFactionIds)) : null;

            if (forzarBandidos)
            {
                // Las emboscadas guionadas por evento conservan su vía anterior fuera del Bosque.
                bool eventoGuionado = atributosZona != null && atributosZona.ID != 1;
                generado = TryGenerarEncuentro(BattleEncounterType.Normal, zonaActual, filtroBandidos,
                   out encuentroGeneradoActual, 0, true, true, excluirComposicionVariada: eventoGuionado);
                if (generado)
                {
                    encuentroZonaActual = zonaActual;
                }
                else if (TryGenerarEncuentro(BattleEncounterType.Normal, EncounterZoneType.Generico, filtroBandidos,
                   out encuentroGeneradoActual, 0, true, true, excluirComposicionVariada: eventoGuionado))
                {
                    encuentroZonaActual = EncounterZoneType.Generico;
                    generado = true;
                }

                if (!generado)
                {
                    if (!UsaComposicionVariadaCampania(CampaignManager.Instance) || atributosZona.ID != 1)
                    {
                        EventoBatallaID = ObtenerEncuentroBandidoFallback();
                    }
                    else
                    {
                        EventoBatallaID = 0;
                    }
                    encuentroGeneradoActual = null;
                }
            }
            else if (TryGenerarEncuentroPresagioEnemigos(BattleEncounterType.Normal, zonaActual, out encuentroGeneradoActual))
            {
                generado = true;
            }
            else if (TryGenerarEncuentroScoutForzado(BattleEncounterType.Normal, zonaActual, out encuentroGeneradoActual))
            {
                generado = true;
            }
            else if (!EstaActivoDebugFaccionesCombate() && DeberiaGenerarBatallaCorrupta())
            {
                generado = TryGenerarEncuentro(BattleEncounterType.Normal, EncounterZoneType.Generico, f => EsFaccionDeLista(f, corruptFactionIds), out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = EncounterZoneType.Generico;
                }
            }

            if (!forzarBandidos && !generado && UnityEngine.Random.Range(0f, 100f) < chanceEncuentroPropio)
            {
                generado = TryGenerarEncuentro(BattleEncounterType.Normal, zonaActual, null, out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = zonaActual;
                }
            }

            if (!forzarBandidos && !generado)
            {
                generado = TryGenerarEncuentro(BattleEncounterType.Normal, EncounterZoneType.Generico, null, out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = EncounterZoneType.Generico;
                }
            }

            if (!forzarBandidos && !generado)
            {
                TryGenerarEncuentro(BattleEncounterType.Normal, zonaActual, null, out encuentroGeneradoActual, 0, true);
                encuentroZonaActual = zonaActual;
            }

            EventoBatallaID = encuentroGeneradoActual != null ? 0 : EventoBatallaID;

            CampaignManager campaignManager = CampaignManager.Instance;
            var tutorialManager = campaignManager != null ? campaignManager.scTutorialManager : null;
            bool forzarPrimerCombateTutorialNuevo = campaignManager != null && campaignManager.DebeForzarPrimerCombateTutorial();
            if ((tutorialManager != null && tutorialManager.tutorialActivo && tutorialManager.pasoActual == 3)
                || forzarPrimerCombateTutorialNuevo)
            {
                EventoBatallaID = 700; //Fuerza el encuentro del tutorial
                encuentroGeneradoActual = null; // No usar el encuentro procedural durante el tutorial
            }

        }
        else
        {
            encuentroGeneradoActual = null;
        }

        if (LiberarEncuentroProceduralSinPool()) return;
        ActualizarLista();
    }
    public void EventoBatallaElite(int n, int esEmboscada = 0, bool forzarRitualKaleTav = false)
    {
        esBatallaFinal = false;
        esBatallaRitualKaleTav = false;
        esEmboscadaEnemiga = esEmboscada;
        cantidadAliadosComienzo = 3;
        AjustarSeleccionAlMaximo();
        gameObject.SetActive(true); 
        UIEmpezarBatalla.SetActive(true);
        UIEmpezarBatallaACaravana.SetActive(false);
        UITerminarBatalla.SetActive(false);

        encuentroGeneradoActual = null;
    encuentroTipoActual = BattleEncounterType.Elite;
    EventoBatallaID = n;

    var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
    EncounterZoneType zonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
    encuentroZonaActual = zonaActual;

    if (EsNodoActualBatallaFinalTutorial())
    {
        EventoBatallaID = 701; // Fuerza el encuentro final del tutorial
        encuentroGeneradoActual = null;
        ActualizarLista();
        return;
    }

    if (n == 0)
    {
        bool generado = false;
        float chanceEncuentroPropio = atributosZona != null ? atributosZona.GetChanceEncuentroPropio(zonaActual) : 70f;
        chanceEncuentroPropio = AjustarChanceEncuentroPropioPresagioEnemigos(chanceEncuentroPropio);
        bool esRitualKaleTav = forzarRitualKaleTav || EsNodoActualRitualKaleTav();

            if (esRitualKaleTav)
            {
                Predicate<EnemyFactionConfig> kaleFilter = faction =>
                    faction != null &&
                    !string.IsNullOrWhiteSpace(faction.factionId) &&
                    string.Equals(faction.factionId, KaleTavFactionId, StringComparison.OrdinalIgnoreCase);

                // Mas enemigos que una elite normal (presupuesto de defensa de caravana); el excedente entra como refuerzo.
                int presupuestoExtraRitual = ObtenerPresupuestoExtraRitualKaleTav(atributosZona);
                EncounterGenerator.ForzarTiersNeutrales = true; // ritual: tiers al azar sin favorecer ninguno
                try
                {
                    generado = TryGenerarEncuentro(BattleEncounterType.Elite, zonaActual, kaleFilter, out encuentroGeneradoActual, 0, true, true, presupuestoExtraRitual);
                    if (!generado && TryGenerarEncuentro(BattleEncounterType.Elite, EncounterZoneType.Generico, kaleFilter, out encuentroGeneradoActual, 0, true, true, presupuestoExtraRitual))
                    {
                        encuentroZonaActual = EncounterZoneType.Generico;
                        generado = true;
                    }
                }
                finally
                {
                    EncounterGenerator.ForzarTiersNeutrales = false;
                }

                if (generado)
                {
                    GarantizarBrujaEnRitualKaleTav(encuentroGeneradoActual, atributosZona);
                    LimitarBrujasEnRitualKaleTav(encuentroGeneradoActual, atributosZona);
                    PrepararFormatoBatallaRitualKaleTav();
                }
            }

            if (!generado && !esRitualKaleTav
                && TryGenerarEncuentroPresagioEnemigos(BattleEncounterType.Elite, zonaActual, out encuentroGeneradoActual))
            {
                generado = true;
            }

            if (!generado && TryGenerarEncuentroScoutForzado(BattleEncounterType.Elite, zonaActual, out encuentroGeneradoActual, esRitualKaleTav))
            {
                generado = true;
            }

            if (!generado)
            {
                bool intentarZonaPrimero = UnityEngine.Random.Range(0f, 100f) < chanceEncuentroPropio;
                if (intentarZonaPrimero)
                {
                    generado = TryGenerarEncuentro(BattleEncounterType.Elite, zonaActual, null, out encuentroGeneradoActual, 0, true, excluirComposicionVariada: esRitualKaleTav);
                    if (generado)
                    {
                        encuentroZonaActual = zonaActual;
                    }
                    else if (TryGenerarEncuentro(BattleEncounterType.Elite, EncounterZoneType.Generico, null, out encuentroGeneradoActual, 0, true, excluirComposicionVariada: esRitualKaleTav))
                    {
                        encuentroZonaActual = EncounterZoneType.Generico;
                        generado = true;
                    }
                }
                else
                {
                    generado = TryGenerarEncuentro(BattleEncounterType.Elite, EncounterZoneType.Generico, null, out encuentroGeneradoActual, 0, true, excluirComposicionVariada: esRitualKaleTav);
                    if (generado)
                    {
                        encuentroZonaActual = EncounterZoneType.Generico;
                    }
                    else if (TryGenerarEncuentro(BattleEncounterType.Elite, zonaActual, null, out encuentroGeneradoActual, 0, true, excluirComposicionVariada: esRitualKaleTav))
                    {
                        encuentroZonaActual = zonaActual;
                        generado = true;
                    }
                }
            }

            EventoBatallaID = generado && encuentroGeneradoActual != null ? 0 : EventoBatallaID;
        }
        else
        {
            encuentroGeneradoActual = null;
        }

        if (!forzarRitualKaleTav && !EsNodoActualRitualKaleTav() && LiberarEncuentroProceduralSinPool()) return;
        ActualizarLista();
    }

    public void EventoBatallaEliteCorruptos(int esEmboscada = 0)
    {
        esBatallaFinal = false;
        esBatallaRitualKaleTav = false;
        esEmboscadaEnemiga = esEmboscada;
        cantidadAliadosComienzo = 3;
        AjustarSeleccionAlMaximo();
        gameObject.SetActive(true);
        UIEmpezarBatalla.SetActive(true);
        UIEmpezarBatallaACaravana.SetActive(false);
        UITerminarBatalla.SetActive(false);

        encuentroGeneradoActual = null;
        encuentroTipoActual = BattleEncounterType.Elite;
        EventoBatallaID = 0;

        var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
        EncounterZoneType zonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
        encuentroZonaActual = zonaActual;

        Predicate<EnemyFactionConfig> corruptosFilter = faction => EsFaccionDeLista(faction, corruptFactionIds);
        bool generado = TryGenerarEncuentro(BattleEncounterType.Elite, zonaActual, corruptosFilter, out encuentroGeneradoActual, 0, true, true);
        if (!generado && TryGenerarEncuentro(BattleEncounterType.Elite, EncounterZoneType.Generico, corruptosFilter, out encuentroGeneradoActual, 0, true, true))
        {
            encuentroZonaActual = EncounterZoneType.Generico;
            generado = true;
        }

        if (!generado)
        {
            Debug.LogWarning("[MenuBatallas] No se pudo generar una batalla elite de Corruptos.");
        }

        if (LiberarEncuentroProceduralSinPool()) return;
        ActualizarLista();
    }

    public void EventoBatallaFinal(int n, int esEmboscada = 0)
    {
        if (EsNodoActualBatallaFinalTutorial())
        {
            EventoBatallaNormal(701, esEmboscada);
            return;
        }

        esBatallaFinal = true;
        esBatallaRitualKaleTav = false;
        esEmboscadaEnemiga = esEmboscada;
        cantidadAliadosComienzo = 4;
        AjustarSeleccionAlMaximo();
        gameObject.SetActive(true);
        UIEmpezarBatalla.SetActive(true);
        UIEmpezarBatallaACaravana.SetActive(false);
        UITerminarBatalla.SetActive(false);
        if (txtMilicianosDisponibles != null)
        {
            txtMilicianosDisponibles.text = TRADU.i.Traducir("Milicianos disponibles: ") + (Milicia != null ? Milicia.Cantidad : 0);
        }

        encuentroGeneradoActual = null;
        encuentroTipoActual = BattleEncounterType.Normal;
        var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
        encuentroZonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;

        if (n == 0)
        {
            int faseActual = atributosZona != null ? Mathf.Max(1, atributosZona.FASE) : 1;
            int jefeId = ObtenerJefeIdAleatorio(encuentroZonaActual, faseActual);
            if (jefeId != 0)
            {
                EventoBatallaID = jefeId;
            }
        }
        else
        {
            EventoBatallaID = n;
        }

        PreseleccionarHeroesMenosHeridosParaBatallaConRefuerzos();
        ReiniciarOrdenRefuerzosCaravana();
        ActualizarLista();
    }
    public void EventoBatallaCaravana(int n, int esEmboscada = 3/*3 es Ataque a Caravana*/)
    {
        esBatallaFinal = false;
        esBatallaRitualKaleTav = false;
        esEmboscadaEnemiga = esEmboscada;
        cantidadAliadosComienzo = 4;
        AjustarSeleccionAlMaximo();

        gameObject.SetActive(true);
        UIEmpezarBatallaACaravana.SetActive(true);
        ActualizarAvisoDefensaCaravana();
        UIEmpezarBatalla.SetActive(false);
        UITerminarBatalla.SetActive(false);

        if (txtMilicianosDisponibles != null)
        {
            txtMilicianosDisponibles.text = TRADU.i.Traducir("Milicianos disponibles: ") + (Milicia != null ? Milicia.Cantidad : 0);
        }

        PreseleccionarHeroesMenosHeridosParaBatallaConRefuerzos();

        encuentroGeneradoActual = null;
        encuentroTipoActual = BattleEncounterType.AtaqueCaravana;
        EventoBatallaID = n;

        var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
        EncounterZoneType zonaActual = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
        encuentroZonaActual = zonaActual;

        if (n == 0)
        {
            bool generado = false;
            float chanceEncuentroPropio = atributosZona != null ? atributosZona.GetChanceEncuentroPropio(zonaActual) : 70f;
            chanceEncuentroPropio = AjustarChanceEncuentroPropioPresagioEnemigos(chanceEncuentroPropio);

            // Campamento en el Camino: la faccion atacante ya fue sorteada y se mantiene aunque la defensa se reabra.
            generado = TryGenerarEncuentroDefensaCampamento(zonaActual);

            if (!generado && TryGenerarEncuentroPresagioEnemigos(BattleEncounterType.AtaqueCaravana, zonaActual, out encuentroGeneradoActual))
            {
                generado = true;
            }
            else if (!generado && TryGenerarEncuentroScoutForzado(BattleEncounterType.AtaqueCaravana, zonaActual, out encuentroGeneradoActual))
            {
                generado = true;
            }

            if (!generado && !EstaActivoDebugFaccionesCombate() && DeberiaGenerarBatallaCorrupta())
            {
                generado = TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, EncounterZoneType.Generico, f => EsFaccionDeLista(f, corruptFactionIds), out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = EncounterZoneType.Generico;
                }
            }

            if (!generado && UnityEngine.Random.Range(0f, 100f) < chanceEncuentroPropio)
            {
                generado = TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, zonaActual, null, out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = zonaActual;
                }
            }

            if (!generado)
            {
                generado = TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, EncounterZoneType.Generico, null, out encuentroGeneradoActual, 0, true);
                if (generado)
                {
                    encuentroZonaActual = EncounterZoneType.Generico;
                }
            }

            if (!generado)
            {
                TryGenerarEncuentro(BattleEncounterType.AtaqueCaravana, zonaActual, null, out encuentroGeneradoActual, 0, true);
                encuentroZonaActual = zonaActual;
            }

            EventoBatallaID = encuentroGeneradoActual != null ? 0 : EventoBatallaID;
        }
        else
        {
            encuentroGeneradoActual = null;
        }

        if (LiberarEncuentroProceduralSinPool()) return;
        ReiniciarOrdenRefuerzosCaravana();
        ActualizarLista();
    }

    void ActualizarAvisoDefensaCaravana()
    {
        var aviso = UIEmpezarBatallaACaravana.transform.Find("txtBatalla (1)")?.GetComponent<TextMeshProUGUI>();
        if (aviso == null)
            return;

        bool esCampamento = CampaignManager.Instance.campamentoEnCamino.DefensaEnCurso;
        var titulo = UIEmpezarBatallaACaravana.transform.Find("txtBatalla")?.GetComponent<TextMeshProUGUI>();
        if (titulo != null)
            titulo.text = esCampamento
                ? VistaCampaniaUI.L("¡El campamento está bajo ataque!", "The camp is under attack!",
                    "O acampamento está sob ataque!", "营地遭到袭击！")
                : VistaCampaniaUI.T("¡Ataque a la Caravana!");

        aviso.text = esCampamento
            ? VistaCampaniaUI.L("Si perdés la defensa, el campamento se pierde.", "If you lose the defense, the camp is lost.",
                "Se perder a defesa, o acampamento será perdido.", "防守失败将失去营地。")
            : VistaCampaniaUI.T("Si la defensa es derrotada, la caravana será destruída.");
    }

    public void EventoBatallaSubterranea(int fase)
  {
    esBatallaFinal = false; // batalla especial pero no es la final de jefe
    esBatallaRitualKaleTav = false;
    esEmboscadaEnemiga = 1; // Ataque subterraneo siempre emboscada enemiga
    cantidadAliadosComienzo = 4;
    AjustarSeleccionAlMaximo();
    gameObject.SetActive(true);
    UIEmpezarBatalla.SetActive(true);
    UIEmpezarBatallaACaravana.SetActive(false);
    UITerminarBatalla.SetActive(false);

    if (txtMilicianosDisponibles != null)
    {
        txtMilicianosDisponibles.text = TRADU.i.Traducir("Milicianos disponibles: ") + (Milicia != null ? Milicia.Cantidad : 0);
    }

    encuentroGeneradoActual = null;
    encuentroTipoActual = BattleEncounterType.Subterraneo;
    encuentroZonaActual = EncounterZoneType.Subterraneo;
    EventoBatallaID = 0;

    int faseClamped = Mathf.Max(1, fase);
    if (!TryGenerarEncuentro(BattleEncounterType.Subterraneo, EncounterZoneType.Subterraneo, null, out encuentroGeneradoActual, faseClamped, true))
    {
        var atributosZona = CampaignManager.Instance != null ? CampaignManager.Instance.scAtributosZona : null;
        EncounterZoneType zonaFallback = atributosZona != null ? atributosZona.GetZoneTypeById(atributosZona.ID) : EncounterZoneType.BosqueAngustiante;
        encuentroZonaActual = zonaFallback;
        TryGenerarEncuentro(BattleEncounterType.Subterraneo, zonaFallback, null, out encuentroGeneradoActual, faseClamped, true);
    }

    ActualizarLista();
}

bool EsResultadoVictoria(int resultado)
{
   return resultado == 1;
}

string ObtenerAnalyticsEncounterToken()
{
   if (encuentroGeneradoActual != null)
   {
      if (!string.IsNullOrWhiteSpace(encuentroGeneradoActual.factionId))
      {
         return "gen_" + RuntimeAnalytics.SanitizeToken(encuentroGeneradoActual.factionId);
      }

      return "generated";
   }

   if (EventoBatallaID > 0)
   {
      return "legacy_" + EventoBatallaID;
   }

   return "procedural";
}

bool EsResultadoDerrota(int resultado)
{
   return !EsResultadoVictoria(resultado);
}

void PrepararContextoBitacoraBatalla()
{
   if (CampaignManager.Instance == null || CampaignManager.Instance.logDeCampania == null)
   {
      return;
   }

   List<Personaje> participantes = new List<Personaje>(4);
   AgregarParticipanteBitacora(participantes, scAdministradorEscenas != null ? scAdministradorEscenas.Personaje1 : null);
   AgregarParticipanteBitacora(participantes, scAdministradorEscenas != null ? scAdministradorEscenas.Personaje2 : null);
   AgregarParticipanteBitacora(participantes, scAdministradorEscenas != null ? scAdministradorEscenas.Personaje3 : null);
   AgregarParticipanteBitacora(participantes, scAdministradorEscenas != null ? scAdministradorEscenas.Personaje4 : null);

   string factionId = ObtenerFaccionIdBitacoraActual();
   string factionName = ObtenerNombreFaccionBitacoraActual();

   CampaignManager.Instance.logDeCampania.PrepararContextoBatalla(
      factionId,
      factionName,
      EventoBatallaID,
      esEmboscadaEnemiga,
      participantes);
}

void AgregarParticipanteBitacora(List<Personaje> participantes, Personaje personaje)
{
   if (participantes == null || personaje == null || participantes.Contains(personaje))
   {
      return;
   }

   participantes.Add(personaje);
}

string ObtenerNombreFaccionBitacoraActual()
{
   if (encuentroGeneradoActual != null)
   {
      return ObtenerNombreFaccionTraducido(encuentroGeneradoActual.factionId, encuentroGeneradoActual.factionName);
   }

   if (EventoBatallaID >= 500 && EventoBatallaID <= 599)
   {
      return ObtenerNombreFaccionTraducido("Bandidos", "Bandidos");
   }

   if (EventoBatallaID >= 600 && EventoBatallaID <= 699)
   {
      return ObtenerNombreFaccionTraducido("Corruptos", "Corruptos");
   }

   if (EventoBatallaID == 700)
   {
      return ObtenerNombreFaccionTraducido("Bandidos", "Bandidos");
   }

   if (EventoBatallaID == 701)
   {
      return ObtenerNombreFaccionTraducido("Criaturas del Bosque", "Criaturas del Bosque");
   }

   if (EventoBatallaID == 100)
   {
      return ObtenerNombreFaccionTraducido("Zarkil", "Zarkil");
   }

   if (encuentroTipoActual == BattleEncounterType.Subterraneo)
   {
      return ObtenerNombreAmenazaSubterraneaPorIdioma();
   }

   if (EsNodoActualRitualKaleTav())
   {
      return ObtenerNombreFaccionTraducido(KaleTavFactionId, KaleTavFactionId);
   }

   return string.Empty;
}

// Id estable de la faccion de la batalla actual (mismas reglas que ObtenerNombreFaccionBitacoraActual).
// Lo usan el Obituario (quien mato al caido) y los rasgos "Odia a <faccion>".
public string ObtenerFaccionIdBitacoraActual()
{
   if (encuentroGeneradoActual != null)
   {
      return ObituarioHomenajes.NormalizarFaccion(encuentroGeneradoActual.factionId);
   }

   if ((EventoBatallaID >= 500 && EventoBatallaID <= 599) || EventoBatallaID == 700)
   {
      return "Bandidos";
   }

   if (EventoBatallaID >= 600 && EventoBatallaID <= 699)
   {
      return "Corruptos";
   }

   if (EventoBatallaID == 701)
   {
      return "Criaturas del Bosque";
   }

   if (EventoBatallaID == 100)
   {
      return "Zarkil";
   }

   if (encuentroTipoActual == BattleEncounterType.Subterraneo)
   {
      return ObituarioHomenajes.FaccionSubterraneos;
   }

   if (EsNodoActualRitualKaleTav())
   {
      return KaleTavFactionId;
   }

   return string.Empty;
}

string ObtenerNombreAmenazaSubterraneaPorIdioma()
{
   return Bitacora.ObtenerNombreAmenazaSubterraneaBitacora();
}

bool DebeOtorgarEstadoNegativoPorDerrota()
{
   return encuentroTipoActual == BattleEncounterType.Normal || encuentroTipoActual == BattleEncounterType.Elite;
}

void OtorgarEstadoNegativoPorDerrota()
{
   if (CampaignManager.Instance == null)
   {
      return;
   }

   TipoEstadoCaravana estado = EstadosNegativosDerrotaBatalla[UnityEngine.Random.Range(0, EstadosNegativosDerrotaBatalla.Length)];
   CampaignManager.Instance.AgregarEstadoCaravana(estado, 1);

   string log = estado switch
   {
      TipoEstadoCaravana.Acobardados => "-La derrota dejó a la Caravana con Acobardados.",
      TipoEstadoCaravana.Aletargados => "-La derrota dejó a la Caravana con Aletargados.",
      TipoEstadoCaravana.Desmotivacion => "-La derrota dejó a la Caravana con Desmotivación.",
      TipoEstadoCaravana.Descuidados => "-La derrota dejó a la Caravana con Descuidados.",
      _ => string.Empty
   };

   if (!string.IsNullOrEmpty(log))
   {
      CampaignManager.Instance.EscribirLog(TRADU.i.Traducir(log));
   }
}

public void EfectosDeBatallaEnCampaña(int resultado)
{
   CerrarFormacion();
   resultadoBatallaParaHeridas = resultado;
   UIEmpezarBatalla.SetActive(false);
   UITerminarBatalla.SetActive(true);
   climaBatallaNormal?.Ocultar();
   climaDefensaCaravana?.Ocultar();
   LimpiarItemReward();
   ActualizarVisibilidadListasBatalla();
   transicionJefeZonaPendiente = false;
   tooltipPersonajeHeridoPendiente = false;
   tooltipPersonajeCorruptoPendiente = false;
   tooltipPersonajeFatigadoBatallaLargaPendiente = false;
   bool fueBatallaFinalActual = esBatallaFinal;
   // La defensa del Campamento en el Camino usa las reglas de defensa de caravana, pero perderla no es fin de partida.
   bool fueDefensaCampamento = CampaignManager.Instance != null && CampaignManager.Instance.campamentoEnCamino.DefensaEnCurso;
   bool fueDefensaCaravana = (encuentroTipoActual == BattleEncounterType.AtaqueCaravana || esEmboscadaEnemiga == 3) && !fueDefensaCampamento;
   string battleTypeToken = RuntimeAnalytics.SanitizeToken(encuentroTipoActual.ToString());
   string encounterToken = ObtenerAnalyticsEncounterToken();
   bool fueVictoria = EsResultadoVictoria(resultado);
   bool otorgarEstadoVictoria = premioEstadoVictoriaPendiente && fueVictoria
       && (fueDefensaCaravana || encuentroTipoActual == BattleEncounterType.Elite);
   premioEstadoVictoriaPendiente = false;

    RuntimeAnalytics.EndBattle(
      fueVictoria,
      BattleManager.Instance != null ? BattleManager.Instance.RondaNro : 0);

    if (fueVictoria)
    {
        RuntimeAnalytics.TrackProgressionComplete("battle", battleTypeToken, encounterToken);
    }
    else
    {
        RuntimeAnalytics.TrackProgressionFail("battle", battleTypeToken, encounterToken);
    }

    if (fueBatallaFinalActual && CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null)
    {
        string zoneToken = RuntimeAnalytics.ZoneToken(CampaignManager.Instance.scAtributosZona.ID);
        string phaseToken = RuntimeAnalytics.PhaseToken(CampaignManager.Instance.scAtributosZona.FASE);
        if (fueVictoria)
        {
            RuntimeAnalytics.TrackProgressionComplete("boss", zoneToken, phaseToken);
        }
        else
        {
            RuntimeAnalytics.TrackProgressionFail("boss", zoneToken, phaseToken);
        }
    }

    if (fueVictoria)
    {
        txtVictoria.SetActive(true);
        txtDerrota.SetActive(false);
    }
    else
    {
        txtVictoria.SetActive(false);
        txtDerrota.SetActive(true);
    }

    if (CampaignManager.Instance != null)
    {
        CampaignManager.Instance.RegistrarBatallaLibrada();
        if (EsResultadoVictoria(resultado)) CampaignManager.Instance.victoriasRegion++;
        else if (EsResultadoDerrota(resultado)) CampaignManager.Instance.derrotasRegion++;
    }

    int aumentochancesitem = 0;

   if (encuentroGeneradoActual != null)
   {
        ProcesarEncuentroGenerado(resultado, ref aumentochancesitem);
   }
   else
    {
        ProcesarEncuentroLegacy(resultado, ref aumentochancesitem);
    }

   if (EsResultadoVictoria(resultado))
   {
      AplicarTraitsVictoriaParticipantes();
      if (!KaleTavTotemRitual.RitualCompletadoEnBatalla)
      {
         AplicarVictoriaRitualKaleTav();
      }
      if (esBatallaFinal && CampaignManager.Instance != null)
      {
         transicionJefeZonaPendiente = true;
      }
      else if (CampaignManager.Instance.scTutorialManager.tutorialActivo && EventoBatallaID == 701)
      {
         RuntimeAnalytics.TrackProgressionComplete("tutorial", "campaign", "intro");
         tutorialFinalPostBatallaPendiente = true;
      }
   }
    else if (EsResultadoDerrota(resultado) && CampaignManager.Instance != null)
    {
        CampaignManager.Instance.EvaluarDerrotaPorResultadoBatalla(fueDefensaCaravana && !esBatallaRitualKaleTav, fueBatallaFinalActual);
        if (DebeOtorgarEstadoNegativoPorDerrota())
        {
            OtorgarEstadoNegativoPorDerrota();
        }
    }
    //Al perder se tiran chances de eliminar sequito. 50% - (5% + 3% por tier) mejora Defensa
    if (EsResultadoDerrota(resultado)) //Al perder se tiran chances de eliminar sequito. 50% - (5% + 3% por tier) mejora Defensa
    {
        int rand =UnityEngine.Random.Range(1, 101);
        int prob = Mathf.Clamp(50 - (5 + CampaignManager.Instance.mejoraCaravanaDefensas * 3), 0, 100);
        if (rand < prob) // chances de perder un sequito al perder una pelea
            {
                if (CampaignManager.Instance.scMenuSequito.SequitoAlAzarPerdido(out string nombre))
                {
                    if (parte != null) parte.sequito = nombre;
                    txtRecompensa.text += TRADU.i.Traducir("\n\n-Los enemigos han eliminado al ") + nombre + TRADU.i.Traducir(" luego de la Batalla.");
                }
            }
        
    }
    
    //Al ganar puede tocar un item de la lista total del sequito de mercaderes al azar
        if (EsResultadoVictoria(resultado) && EventoBatallaID != 700) //Al ganar puede tocar un item de la lista total del sequito de mercaderes al azar
        {
            int rand =UnityEngine.Random.Range(1, 101);
            aumentochancesitem += CampaignManager.Instance.ObtenerBonusObjetosPostBatallaAntorchas();
            int prob = 30+aumentochancesitem; //!! 30%
            if (rand < prob) // chances de perder un sequito al perder una pelea
            {
                Item recompensa = CampaignManager.Instance.scMenuSequito.Sequito003Mercaderes.GetComponent<SequitoMercaderes>().ObtenerItemAlAzar();
                if (recompensa != null)
                {
                    CampaignManager.Instance.scMenuPersonajes.scEquipo.listInventario.Add(recompensa.gameObject);
                    RuntimeAnalytics.TrackItemAcquired(recompensa, "battle_reward");
                    MostrarItemReward(recompensa);
                    if (parte != null) parte.objeto = recompensa;
                    txtRecompensa.text += TRADU.i.Traducir("\n\n- Has encontrado un objeto de recompensa: ") + TraducirNombreVisibleRecompensa(recompensa) + ".";
                }

            }

        }

    AdministrarHeridas(scAdministradorEscenas.Personaje1, scAdministradorEscenas.unidadPers1);
    AdministrarHeridas(scAdministradorEscenas.Personaje2, scAdministradorEscenas.unidadPers2);
    AdministrarHeridas(scAdministradorEscenas.Personaje3, scAdministradorEscenas.unidadPers3);
    AdministrarHeridas(scAdministradorEscenas.Personaje4, scAdministradorEscenas.unidadPers4);

    //Campamento en el Camino: recien aca, con heridas y bajas ya aplicadas, se valida la capacidad y se resuelve el reclutamiento.
    if (fueDefensaCampamento)
    {
        var campamento = CampaignManager.Instance.campamentoEnCamino;
        campamento.RegistrarResultadoDefensa(fueVictoria);
        resultadoCampamentoPendiente = campamento.UltimoResultado;
    }

    //Cronistas
    if (CampaignManager.Instance.scMenuSequito.TieneSequito(7)) //Cronistas -- Diferenciar cuando esten todas las batallas elite etc. para que de mas.
    {
        if (!CampaignManager.Instance.scSequitoCronistas.yaVendioCronica)
        {
            if (resultado == 1) //Victoria
            {
                CampaignManager.Instance.scSequitoCronistas.valorCambiosCronicas += 50;
                CampaignManager.Instance.CambiarEsperanzaActual(+5);
                CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Cronistas han registrado la victoria, +50 Valor Crónica, +5 Esperanza."));
            }
            else //Derrota
            {
                CampaignManager.Instance.scSequitoCronistas.valorCambiosCronicas -= 50;
                CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Cronistas han registrado la derrota, -50 Valor Crónica. -3 Esperanza."));
                CampaignManager.Instance.CambiarEsperanzaActual(-3);

            }
        }
    }
         

   // Ritual Kale'Tav: perder o dejar llegar el tótem a la etapa 5 completa el ritual (la partida sigue).
   if (esBatallaRitualKaleTav && (!fueVictoria || KaleTavTotemRitual.RitualCompletadoEnBatalla))
   {
      AplicarRitualCompletadoEnBatallaKaleTav(fueVictoria);
   }
   KaleTavTotemRitual.Reiniciar();

   if (otorgarEstadoVictoria && CampaignManager.Instance != null)
   {
       var campania = CampaignManager.Instance;
       const TipoEstadoCaravana estado = TipoEstadoCaravana.Inspiracion;
       campania.AgregarEstadoCaravana(estado, 1);
       string nombre = ManagerListaEstadosCaravana.NombreTraducido(estado);
       bool quedoActivo = campania.estadosCaravana.ObtenerStacks(estado) > 0;
       campania.EscribirLog(quedoActivo
           ? BitacoraTextos.T("-La victoria otorga 1 carga de ", "-The victory grants 1 stack of ",
               "-A vitória concede 1 acúmulo de ", "-战斗胜利，获得1层") + nombre + "."
           : BitacoraTextos.T("-La victoria otorga una carga que reduce el estado opuesto a ",
               "-The victory grants a stack that reduces the condition opposed to ",
               "-A vitória concede um acúmulo que reduz o estado oposto a ", "-战斗胜利，获得1层抵消对立状态：") + nombre + ".");
   }

   //Resetear
            EventoBatallaID = 0;
            esBatallaFinal = false;
            esBatallaRitualKaleTav = false;
}

 void LimpiarItemReward()
 {
    GameObject itemRewardGO = ObtenerItemReward();
    if (itemRewardGO == null)
    {
       return;
    }

    foreach (Transform hijo in itemRewardGO.transform)
    {
       Destroy(hijo.gameObject);
    }

    itemRewardGO.SetActive(false);
 }

 void MostrarItemReward(Item item)
 {
    GameObject itemRewardGO = ObtenerItemReward();
    if (item == null || itemRewardGO == null)
    {
       return;
    }

    MenuPersonajes menuPersonajes = CampaignManager.Instance != null ? CampaignManager.Instance.scMenuPersonajes : null;
    Equipo equipo = menuPersonajes != null ? menuPersonajes.scEquipo : null;
    if (equipo == null || equipo.prefabNtnInventario == null)
    {
       return;
    }

    itemRewardGO.SetActive(true);
    GameObject btnItem = Instantiate(equipo.prefabNtnInventario, itemRewardGO.transform);
    btnItemInventario scBtnItem = btnItem.GetComponent<btnItemInventario>();
    if (scBtnItem == null)
    {
       return;
    }

    scBtnItem.imageMuestraItem.sprite = item.IconoVisible;
    scBtnItem.itemRepresentado = item;
    scBtnItem.scMenuPersonajes = menuPersonajes;
    scBtnItem.mostrarComparacionAlPasarMouse = false;
    scBtnItem.escalaTooltipHabilidad = 0.9f;
    scBtnItem.SetOscurecido(false);
 }

 string ObtenerNombreVisibleRecompensa(Item item)
 {
    if (item == null || string.IsNullOrWhiteSpace(item.sNombreItem))
    {
       return string.Empty;
    }

    string nombre = item.sNombreItem.Trim();
    if (item.nivelMejora <= 0)
    {
       return nombre;
    }

    string sufijo = " +" + item.nivelMejora;
    if (nombre.EndsWith(sufijo))
    {
       return nombre;
    }

    return nombre + sufijo;
 }

 string TraducirNombreVisibleRecompensa(Item item)
 {
    string nombreVisible = ObtenerNombreVisibleRecompensa(item);
    if (string.IsNullOrEmpty(nombreVisible) || TRADU.i == null)
    {
       return nombreVisible;
    }

    if (item != null && item.nivelMejora > 0)
    {
       string sufijo = " +" + item.nivelMejora;
       if (nombreVisible.EndsWith(sufijo))
       {
          string nombreBase = nombreVisible.Substring(0, nombreVisible.Length - sufijo.Length);
          return TRADU.i.Traducir(nombreBase) + sufijo;
       }
    }

    return TRADU.i.Traducir(nombreVisible);
 }

 GameObject ObtenerItemReward()
 {
    if (itemReward != null)
    {
       return itemReward;
    }

    if (UITerminarBatalla == null)
    {
       return null;
    }

    Transform itemRewardTransform = BuscarHijoPorNombre(UITerminarBatalla.transform, ItemRewardNombre);
    itemReward = itemRewardTransform != null ? itemRewardTransform.gameObject : null;
    return itemReward;
 }

 Transform BuscarHijoPorNombre(Transform raiz, string nombre)
 {
    foreach (Transform hijo in raiz)
    {
       if (hijo.name == nombre)
       {
          return hijo;
       }

       Transform encontrado = BuscarHijoPorNombre(hijo, nombre);
       if (encontrado != null)
       {
          return encontrado;
       }
    }

    return null;
 }

 void DarExperiencia(int cant)
 {
    if( scAdministradorEscenas.Personaje1 != null)
   { scAdministradorEscenas.Personaje1.RecibirExperiencia(cant, combate: true);}
    if( scAdministradorEscenas.Personaje2 != null)
   { scAdministradorEscenas.Personaje2.RecibirExperiencia(cant, combate: true);}
    if( scAdministradorEscenas.Personaje3 != null)
   { scAdministradorEscenas.Personaje3.RecibirExperiencia(cant, combate: true);}
    if( scAdministradorEscenas.Personaje4 != null)
   { scAdministradorEscenas.Personaje4.RecibirExperiencia(cant, combate: true);}
 }

 int AplicarBonusExperienciaPrimeraBatallaRun(int experienciaBase)
 {
    CampaignManager campaignManager = CampaignManager.Instance;
    if (campaignManager == null)
    {
       return experienciaBase;
    }

    if (campaignManager.ObtenerEstadisticaBatallasLibradas() != 1)
    {
       return experienciaBase;
    }

    return experienciaBase + BonusExperienciaPrimeraBatallaRun;
 }

    // Resultado de la batalla en curso para la tirada de Gravedad (los refuerzos se procesan antes de EfectosDeBatallaEnCampaña).
    public int resultadoBatallaParaHeridas = 1;

    // Tiradas de Gravedad de la ultima batalla, para las insignias sobre los retratos de la pantalla de resultados.
    readonly Dictionary<Personaje, DetalleCaidaCampania> caidasUltimaBatalla = new Dictionary<Personaje, DetalleCaidaCampania>();

    // Se llama al terminar la batalla, antes de procesar a los participantes (refuerzos incluidos).
    public void PrepararHeridasBatalla(int resultado)
    {
        resultadoBatallaParaHeridas = resultado;
        caidasUltimaBatalla.Clear();
        parte = new Parte(this, EsResultadoVictoria(resultado));
    }

    void ColocarInsigniasCaidas()
    {
        if (contenedorUIPersonajes == null)
        {
            return;
        }

        foreach (Transform boton in contenedorUIPersonajes.transform)
        {
            btnPersonaje btn = boton.GetComponent<btnPersonaje>();
            if (btn != null && btn.personajeRepresentado != null
                && caidasUltimaBatalla.TryGetValue(btn.personajeRepresentado, out DetalleCaidaCampania detalle))
            {
                InsigniaCaidaUI.Colocar(btn.transform, btn.personajeRepresentado, detalle);
                if (AnunciaHeridaEnResultados(btn))
                    btn.RepresentarIconos();
            }
        }
    }

    internal bool AnunciaHeridaEnResultados(btnPersonaje btn)
    {
        var personaje = btn.personajeRepresentado;
        return UITerminarBatalla != null && UITerminarBatalla.activeInHierarchy
            && contenedorUIPersonajes != null && btn.transform.parent == contenedorUIPersonajes.transform
            && personaje != null && personaje.GravedadHerida != GravedadHeridaCampania.Ninguna
            && caidasUltimaBatalla.TryGetValue(personaje, out DetalleCaidaCampania detalle)
            && (int)detalle.resultado == (int)personaje.GravedadHerida
            && btn.transform.Find("Marco/" + InsigniaCaidaUI.NombreObjeto) != null;
    }

    bool EsTutorialParaHeridas()
    {
        CampaignManager cm = CampaignManager.Instance;
        // Sólo se protege al personaje imprescindible para los pasos guiados posteriores.
        return EventoBatallaID == 700 && cm != null
            && ((cm.scTutorialManager != null && cm.scTutorialManager.tutorialActivo)
                || cm.DebeUsarConfiguracionTutorial()
                || (TutorialDirector.Instance != null && TutorialDirector.Instance.IsRunning));
    }

    public void AdministrarHeridas(Personaje pers, Unidad uni)
    {
       
        if (pers != null)
        {
            parte?.Incluir(pers);
            bool estabaMuerto = pers.Camp_Muerto;
            bool estabaHerido = pers.Camp_Herido;
            bool estabaCorrupto = pers.Camp_Corrupto;
            bool seHirioEnEstaBatalla = false;
            bool seCorrompioEnEstaBatalla = false;
            bool cayoEnCombate = uni != null ? uni.HP_actual < 1f : pers.fVidaActual < 1f;
            if (cayoEnCombate)
            {
                // Tirada de Gravedad (ver SistemaHeridasCampania): Nada / Leve / Grave / Moribundo / Muerte, y +1 Cicatriz.
                bool estabaHeridoAntes = pers.GravedadHerida != GravedadHeridaCampania.Ninguna;
                ResultadoCaidaCampania resultadoCaida = SistemaHeridasCampania.ResolverCaida(
                    pers, uni, EsResultadoDerrota(resultadoBatallaParaHeridas), EsTutorialParaHeridas(),
                    out string resumenCaida, out DetalleCaidaCampania detalleCaida);
                seHirioEnEstaBatalla = !estabaHeridoAntes
                    && (resultadoCaida == ResultadoCaidaCampania.Leve || resultadoCaida == ResultadoCaidaCampania.Grave);
                if (detalleCaida != null)
                {
                    caidasUltimaBatalla[pers] = detalleCaida; // insignia sobre su retrato en la pantalla de resultados
                }
                if (!string.IsNullOrEmpty(resumenCaida))
                {
                    CampaignManager.Instance.EscribirLog("-" + resumenCaida);
                }

                if (!pers.Camp_Muerto && uni != null)
                {
                if (uni.loMatoCorrompido) //Si lo mató un corrupto, se marca como corrupto
                {

                    if (pers.Camp_Corrupto)
                    {
                         //muere
                         pers.Camp_Muerto = true;
                         CampaignManager.Instance.AplicarTraitHeroeLocalMuerteSiCorresponde(pers);

                    }
                    else
                    {
                        pers.Camp_Corrupto = true;
                        seCorrompioEnEstaBatalla = true;
                        CampaignManager.Instance.EscribirLog("-" + uni.uNombre + TRADU.i.Traducir(" ha sido corrompido."));


                    }
                   
                    
                }
                }

            }
            else if (!pers.Camp_Muerto)
            {
                // No cayo, pero termino muy golpeado: tirada de Fortaleza por desgaste (<=40% Vida DC 10 Leve; <=20% DC 12 Grave).
                bool estabaHeridoAntes = pers.GravedadHerida != GravedadHeridaCampania.Ninguna;
                if (SistemaHeridasCampania.ResolverDesgaste(pers, EsTutorialParaHeridas(), out string resumenDesgaste, out DetalleCaidaCampania detalleDesgaste))
                {
                    caidasUltimaBatalla[pers] = detalleDesgaste;
                    CampaignManager.Instance.EscribirLog("-" + resumenDesgaste);
                    seHirioEnEstaBatalla = !estabaHeridoAntes && detalleDesgaste.resultado != ResultadoCaidaCampania.Nada;
                }
            }

            if (!pers.Camp_Muerto && pers.Camp_Herido && !pers.EstaMoribundo && pers.TieneRasgo(PersonajeTraitCatalog.TraitResistente))
            {
                bool fallaFortitud = uni != null
                    ? uni.TiradaSalvacion(1, 13f)
                    : pers.FalloTiradaSalvacionFortalezaCampania(13);

                if (!fallaFortitud && SistemaHeridasCampania.BajarNivelHerida(pers))
                {
                    int idiomaTrait = PersonajeTraitCatalog.ObtenerIdiomaActual();
                    string mensajeResistente = idiomaTrait switch
                    {
                        TRADU.IdiomaIngles => pers.sNombre + " withstands the aftermath of battle: their Wound drops one level.",
                        TRADU.IdiomaPortugues => pers.sNombre + " aguenta as sequelas da batalha: sua Ferida cai um nível.",
                        TRADU.IdiomaChinoSimplificado => pers.sNombre + " 挺过了战斗的余波：伤势降低一级。",
                        _ => pers.sNombre + " resiste las secuelas de la pelea: su Herida baja un nivel."
                    };
                    CampaignManager.Instance.EscribirLog("-" + mensajeResistente);
                }
            }

            if (seHirioEnEstaBatalla && pers.Camp_Herido && !pers.Camp_Muerto)
            {
                tooltipPersonajeHeridoPendiente = true;
            }

            if (seCorrompioEnEstaBatalla && pers.Camp_Corrupto && !pers.Camp_Muerto)
            {
                tooltipPersonajeCorruptoPendiente = true;
            }

            if (!estabaMuerto && pers.Camp_Muerto)
            {
                RuntimeAnalytics.TrackCharacterState(pers, "dead", "post_battle");
            }
            if (!estabaHerido && pers.Camp_Herido)
            {
                RuntimeAnalytics.TrackCharacterState(pers, "injured", "post_battle");
            }
            else if (estabaHerido && !pers.Camp_Herido)
            {
                RuntimeAnalytics.TrackCharacterState(pers, "recovered", "post_battle");
            }
            if (!estabaCorrupto && pers.Camp_Corrupto)
            {
                RuntimeAnalytics.TrackCharacterState(pers, "corrupted", "post_battle");
            }

        
           

            //Actualiza estados visuales herida y muerte
            foreach (Transform boton in contenedorUIPersonajes.transform)
            {
                btnPersonaje btn = boton.gameObject.GetComponent<btnPersonaje>();
                if (btn != null)
                {
                    btn.RepresentarTodo();
                }

            }

        }
    }

 public void CerrarMenuBatalla()
    {
      bool debeMostrarPostBatallaFinalTutorial = tutorialFinalPostBatallaPendiente;
      TutorialEvents.Emit("ui.batsalir1_presionado", gameObject);
      if (!debeMostrarPostBatallaFinalTutorial
          && CampaignManager.Instance.scTutorialManager.tutorialActivo
          && CampaignManager.Instance.scTutorialManager.pasoActual == 4)
      {
         CampaignManager.Instance.scTutorialManager.SiguientePaso();
      }
        bool debeResolverTransicionJefeZona = transicionJefeZonaPendiente;
        transicionJefeZonaPendiente = false;
        tutorialFinalPostBatallaPendiente = false;
        gameObject.SetActive(false);

        if (debeMostrarPostBatallaFinalTutorial && CampaignManager.Instance != null)
        {
          if (CampaignManager.Instance.scTutorialManager != null
              && CampaignManager.Instance.scTutorialManager.tutorialActivo)
          {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
          }

          TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.BattleFinalTutorialPostBattleContinued, gameObject)
            .Add("encounterId", 701));
          CampaignManager.Instance.AbrirCiudadPuerto(); // fin tutorial
        }

        if (!debeResolverTransicionJefeZona && CampaignManager.Instance != null)
        {
          CampaignManager.Instance.TryAutosaveCampania("post-batalla", out _);
        }

    if (debeResolverTransicionJefeZona && CampaignManager.Instance != null)
    {
      CampaignManager.Instance.OnDerrotadoJefeZona();
    }

    if (CampaignManager.Instance != null && CampaignManager.Instance.estadosCaravana != null)
    {
      CampaignManager.Instance.estadosCaravana.FinalizarCombateActual();
    }

    if (CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null)
    {
      CampaignManager.Instance.scMenuPersonajes.RefrescarListaVisual();
    }

    MostrarTooltipsPostBatallaSiCorresponde();
    AvisoMuerteUI.MostrarPendientes(); // caidos en combate: pantalla de muerte con epitafio
    if (resultadoCampamentoPendiente != null)
    {
      ResultadoCampamentoEnCamino desenlace = resultadoCampamentoPendiente;
      resultadoCampamentoPendiente = null;
      GameObject anfitrion = CampaignManager.Instance != null ? CampaignManager.Instance.goUIPersonajeSequito : null;
      if (anfitrion != null && anfitrion.TryGetComponent<MenuNodoPersonaje>(out var menuCampamento))
        menuCampamento.MostrarDesenlace(desenlace);
    }
 }

 public void RegistrarTooltipFatigadoPorBatallaLarga()
 {
    tooltipPersonajeFatigadoBatallaLargaPendiente = true;
 }

 void MostrarTooltipsPostBatallaSiCorresponde()
 {
    if (tooltipPersonajeCorruptoPendiente)
    {
      tooltipPersonajeCorruptoPendiente = false;
      TutorialTooltipManager.TryShow(TooltipPersonajeCorruptoId);
    }

    if (tooltipPersonajeHeridoPendiente)
    {
      tooltipPersonajeHeridoPendiente = false;
      TutorialTooltipManager.TryShow(TooltipPersonajeHeridoId);
    }

    if (tooltipPersonajeFatigadoBatallaLargaPendiente)
    {
      tooltipPersonajeFatigadoBatallaLargaPendiente = false;
      TutorialTooltipManager.TryShow(TooltipPersonajeFatigadoBatallaLargaId);
    }
 }

 public void ComenzarBatalla()
 {
    if (bloqueoComenzarBatalla)
    {
      return;
    }

    bloqueoComenzarBatalla = true;
    SetBotonComenzarInteractable(false);

    if (scAdministradorEscenas == null)
    {
      bloqueoComenzarBatalla = false;
      SetBotonComenzarInteractable(true);
      return;
    }

    AjustarSeleccionAlMaximo();
    if (!PermiteMilicianosEnFormacion())
    {
      Milicia?.LimpiarFormacion();
    }
    bool esDefensaCaravanaInicio = UIEmpezarBatallaACaravana != null && UIEmpezarBatallaACaravana.activeInHierarchy;
    if (!esDefensaCaravanaInicio && ContarAliadosSeleccionados() < 1)
    {
      bloqueoComenzarBatalla = false;
      SetBotonComenzarInteractable(true);
      ActualizarLista();
      return;
    }
    if (DebeExigirTresParticipantesBatallaFinalTutorial() && ContarAliadosSeleccionados() < 3)
    {
      bloqueoComenzarBatalla = false;
      SetBotonComenzarInteractable(true);
      ActualizarLista();
      return;
    }

    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.TryAutosavePreBatalla();
    }

    if (CampaignManager.Instance != null && CampaignManager.Instance.estadosCaravana != null)
    {
      CampaignManager.Instance.estadosCaravana.IniciarCombateActual();
    }
    // Autorelleno para Ataque a Caravana: prioriza personajes con m1s vida
    if (UIEmpezarBatallaACaravana != null && UIEmpezarBatallaACaravana.activeInHierarchy)
    {
        esEmboscadaEnemiga = 3; // Marcar tipo Ataque a Caravana
        if (scAdministradorEscenas.PersonajesSorprendidosInicioCaravana == null)
        {
            scAdministradorEscenas.PersonajesSorprendidosInicioCaravana = new List<Personaje>();
        }
        else
        {
            scAdministradorEscenas.PersonajesSorprendidosInicioCaravana.Clear();
        }

        // Reunir seleccionados actuales
        HashSet<Personaje> seleccionados = new HashSet<Personaje>();
        if (scAdministradorEscenas.Personaje1 != null) seleccionados.Add(scAdministradorEscenas.Personaje1);
        if (scAdministradorEscenas.Personaje2 != null) seleccionados.Add(scAdministradorEscenas.Personaje2);
        if (scAdministradorEscenas.Personaje3 != null) seleccionados.Add(scAdministradorEscenas.Personaje3);
        if (scAdministradorEscenas.Personaje4 != null) seleccionados.Add(scAdministradorEscenas.Personaje4);

        int maxAliadosPermitidos = ObtenerMaxAliadosPermitidos();
        int countSel = seleccionados.Count + ContarMilicianosEnFormacion();
        if (countSel < maxAliadosPermitidos)
        {
            // Candidatos: vivos, con vida > 1, no repetidos
            List<Personaje> candidatos = new List<Personaje>();
            foreach (Personaje p in CampaignManager.Instance.scMenuPersonajes.listaPersonajes)
            {
                if (p == null) continue;
                if (p.Camp_Muerto) continue;
                if (p.fVidaActual <= 1) continue;
                if (p.EstaIncapacitadoPorHeridas()) continue;
                if (seleccionados.Contains(p)) continue;
                candidatos.Add(p);
            }
            // Ordenar por vida actual desc, luego vida mbxima desc
            candidatos.Sort((a, b) => {
                int cmp = b.fVidaActual.CompareTo(a.fVidaActual);
                if (cmp == 0) cmp = b.fVidaMaxima.CompareTo(a.fVidaMaxima);
                return cmp;
            });

            void AgregarSorprendidoSiCorresponde(Personaje personaje)
            {
                if (personaje == null) return;
                if (EsGuardiaParaCaravana(personaje)) return;
                if (!scAdministradorEscenas.PersonajesSorprendidosInicioCaravana.Contains(personaje))
                {
                    scAdministradorEscenas.PersonajesSorprendidosInicioCaravana.Add(personaje);
                }
            }

            // Rellenar huecos en orden 1..4 respetando el límite
            if (maxAliadosPermitidos >= 1 && PosicionLibre(0) && candidatos.Count > 0)
            {
                var p = candidatos[0]; candidatos.RemoveAt(0);
                scAdministradorEscenas.Personaje1 = p;
                AgregarSorprendidoSiCorresponde(p);
            }
            if (maxAliadosPermitidos >= 2 && PosicionLibre(1) && candidatos.Count > 0)
            {
                var p = candidatos[0]; candidatos.RemoveAt(0);
                scAdministradorEscenas.Personaje2 = p;
                AgregarSorprendidoSiCorresponde(p);
            }
            if (maxAliadosPermitidos >= 3 && PosicionLibre(2) && candidatos.Count > 0)
            {
                var p = candidatos[0]; candidatos.RemoveAt(0);
                scAdministradorEscenas.Personaje3 = p;
                AgregarSorprendidoSiCorresponde(p);
            }
            if (maxAliadosPermitidos >= 4 && PosicionLibre(3) && candidatos.Count > 0)
            {
                var p = candidatos[0]; candidatos.RemoveAt(0);
                scAdministradorEscenas.Personaje4 = p;
                AgregarSorprendidoSiCorresponde(p);
            }
        }

        ConfirmarOrdenRefuerzosCaravanaDesdeUI();
        scAdministradorEscenas.OrdenRefuerzosAliadosCaravana = ObtenerOrdenRefuerzosAliadosCaravana();
    }
    else if (esBatallaFinal || esBatallaRitualKaleTav)
    {
        ConfirmarOrdenRefuerzosCaravanaDesdeUI();
        scAdministradorEscenas.OrdenRefuerzosAliadosCaravana = ObtenerOrdenRefuerzosAliadosCaravana();
    }

    bool usarRefuerzosAliadosCaravana = esBatallaFinal || esBatallaRitualKaleTav;
    KaleTavTotemRitual.IniciarBatalla(esBatallaRitualKaleTav);
    CampaignManager.Instance?.RegistrarInicioBatallaPresagioEnemigos();
    if (encuentroGeneradoActual != null)
    {
      CampaignManager campaignManager = CampaignManager.Instance;
      Nodo nodoActual = campaignManager != null && campaignManager.scMapaManager != null
         ? campaignManager.scMapaManager.nodoActual
         : null;
      if (nodoActual != null && nodoActual.TieneFaccionScoutRevelada())
      {
         nodoActual.RegistrarFaccionScoutRevelada(
            encuentroGeneradoActual.factionId,
            ObtenerNombreFaccionTraducido(encuentroGeneradoActual.factionId, encuentroGeneradoActual.factionName));
      }

      campaignManager?.RegistrarFaccionCombatidaEnZonaActual(encuentroGeneradoActual.factionId);
      if (encuentroGeneradoActual.primeraNormalRegionId > 0)
      {
         // Después del autosave precombate: si se carga para repetir la pelea,
         // el mismo encuentro sigue siendo el primero. El postcombate persiste la marca.
         campaignManager?.RegistrarPrimeraNormalProceduralDeRegion(encuentroGeneradoActual.primeraNormalRegionId);
      }
    }
    string battleTypeToken = RuntimeAnalytics.SanitizeToken(encuentroTipoActual.ToString());
    string encounterToken = ObtenerAnalyticsEncounterToken();
    RuntimeAnalytics.BeginBattle(battleTypeToken, encounterToken);
    RuntimeAnalytics.TrackProgressionStart(
      "battle",
      battleTypeToken,
      encounterToken);
    if (esBatallaFinal && CampaignManager.Instance != null && CampaignManager.Instance.scAtributosZona != null)
    {
        RuntimeAnalytics.TrackProgressionStart(
          "boss",
          RuntimeAnalytics.ZoneToken(CampaignManager.Instance.scAtributosZona.ID),
          RuntimeAnalytics.PhaseToken(CampaignManager.Instance.scAtributosZona.FASE));
    }
    PrepararContextoBitacoraBatalla();
    premioEstadoVictoriaPendiente = true;
    scAdministradorEscenas.CargarBatalla(EventoBatallaID, esEmboscadaEnemiga, encuentroGeneradoActual,
        usarRefuerzosAliadosCaravana, formacion?.CopiarColumnas());
    
 }


 void ProcesarEncuentroGenerado(int resultado, ref int aumentochancesitem)
 {
    if (encuentroGeneradoActual == null)
    {
        return;
    }

    var tuning = GetRewardTuning(encuentroTipoActual);
    int totalPoints = Mathf.Max(1, encuentroGeneradoActual.totalBudget);

    if (resultado == 1)
    {
        int exp = AplicarBonusExperienciaPrimeraBatallaRun(Mathf.RoundToInt(totalPoints * tuning.expPerPoint));
        int oro = Mathf.RoundToInt(totalPoints * tuning.goldPerPoint);
        int materiales = Mathf.RoundToInt(totalPoints * tuning.materialsPerPoint);
        int hopeBonus = Mathf.RoundToInt(tuning.victoryHopeBonus);

        if (oro != 0) CampaignManager.Instance.CambiarOroActual(oro);
        if (materiales != 0) CampaignManager.Instance.CambiarMaterialesActuales(materiales);
        if (exp > 0) DarExperiencia(exp);
        if (hopeBonus != 0) CampaignManager.Instance.CambiarEsperanzaActual(hopeBonus);
        if (oro > 0) RuntimeAnalytics.TrackResourceSource("gold", oro, "battle_reward", RuntimeAnalytics.SanitizeToken(encuentroTipoActual.ToString()));
        if (materiales > 0) RuntimeAnalytics.TrackResourceSource("materials", materiales, "battle_reward", RuntimeAnalytics.SanitizeToken(encuentroTipoActual.ToString()));

        if (txtRecompensa != null)
        {
            txtRecompensa.text = FormatearTextoVictoria(exp, oro, materiales, hopeBonus);
        }

        aumentochancesitem += Mathf.RoundToInt(totalPoints * tuning.itemChancePerPoint);
        RegistrarLogEncuentro(resultado, exp, oro, materiales);
    }
    else
    {
        int hopeLoss = Mathf.RoundToInt(totalPoints * tuning.defeatHopeLossPerPoint);
        int civiliansLoss = Mathf.RoundToInt(totalPoints * tuning.defeatCivilLossPerPoint);
        int oxLoss = encuentroTipoActual == BattleEncounterType.AtaqueCaravana ? tuning.defeatOxLoss : 0;

        if (hopeLoss > 0) CampaignManager.Instance.CambiarEsperanzaActual(-hopeLoss);
        if (civiliansLoss > 0) CampaignManager.Instance.CambiarCivilesActuales(-civiliansLoss);
        if (oxLoss > 0) CampaignManager.Instance.CambiarBueyesActuales(-oxLoss);

        if (txtRecompensa != null)
        {
            txtRecompensa.text = FormatearTextoDerrota(hopeLoss, civiliansLoss, oxLoss);
        }

        RegistrarLogEncuentro(resultado, 0, 0, 0);

        if (EsFaccionCorrupta(encuentroGeneradoActual.factionId))
        {
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(10f);
        }
    }
 }

void ProcesarEncuentroLegacy(int resultado, ref int aumentochancesitem)
{
   if (EventoBatallaID == 700 || EventoBatallaID == 701)
   {
       int deltaEsperanzaTutorial = resultado == 1 ? +5 : -5;

       if (resultado == 1)
       {
            int exp = AplicarBonusExperienciaPrimeraBatallaRun(180);
            const int oro = 150;

            CampaignManager.Instance.CambiarOroActual(oro);
            DarExperiencia(exp);

            if (txtRecompensa != null)
            {
                txtRecompensa.text = FormatearTextoVictoria(exp, oro, 0, deltaEsperanzaTutorial);
            }
        }
        else
        {
            if (txtRecompensa != null)
            {
                txtRecompensa.text = FormatearTextoDerrota(-deltaEsperanzaTutorial, 0, 0);
            }
        }

        CampaignManager.Instance.CambiarEsperanzaActual(deltaEsperanzaTutorial);
        return;
    }

    int deltaEsperanza = resultado == 1 ? +3 : -5;
    int expVictoria = resultado == 1 ? AplicarBonusExperienciaPrimeraBatallaRun(0) : 0;

    if (expVictoria > 0)
    {
        DarExperiencia(expVictoria);
    }

    if (txtRecompensa != null)
    {
        if (resultado == 1)
        {
            if (expVictoria > 0)
            {
                txtRecompensa.text = FormatearTextoVictoria(expVictoria, 0, 0, deltaEsperanza);
            }
            else
            {
                txtRecompensa.text = TRADU.i.Traducir("Victoria sin recompensas definidas para este encuentro clásico.");
            }
        }
        else
        {
            txtRecompensa.text = TRADU.i.Traducir("Derrota en un encuentro clásico. Los efectos específicos aún no están configurados.");
        }
    }

    CampaignManager.Instance.CambiarEsperanzaActual(deltaEsperanza);
 }

 public BattleEncounterType ObtenerTipoEncuentroActual()
 {
    return encuentroTipoActual;
 }

 string FormatearTextoVictoria(int exp, int oro, int materiales, int hopeBonus)
 {
    if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
        return ChineseBattleText.Victory(exp, oro, materiales, hopeBonus);
    }
    List<string> partes = new List<string>();

    if (exp > 0) partes.Add(exp + (TRADU.i.nIdioma == 2 ? " Exp" : " Exp"));
    if (oro > 0) partes.Add(oro + BitacoraTextos.T(" Oro", " Gold", " de Ouro", " 金币"));
    if (materiales > 0) partes.Add(materiales + BitacoraTextos.T(" Materiales", " Materials", " Materiais", " 材料"));

    string contenido = partes.Count > 0 ? string.Join(", ", partes) : BitacoraTextos.T("sin botín", "no loot", "sem saque", "无战利品");
    string texto = TRADU.i.nIdioma == 2
        ? contenido + " obtained."
        : TRADU.i.Traducir("Se han obtenido ") + contenido + ".";

    if (hopeBonus > 0)
    {
        texto += TRADU.i.nIdioma == 2 ? $" +{hopeBonus} Hope." : $" +{hopeBonus} " + TRADU.i.Traducir("Esperanza.");
    }

    return texto;
 }

 string FormatearTextoDerrota(int hopeLoss, int civilLoss, int oxLoss)
 {
    if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
        return ChineseBattleText.Defeat(hopeLoss, civilLoss, oxLoss);
    }
    List<string> partesEs = new List<string>();
    List<string> partesEn = new List<string>();

    if (civilLoss > 0)
    {
        partesEs.Add("-" + civilLoss + BitacoraTextos.T(" Civiles", " Civilians", " Civis", " 平民"));
        partesEn.Add("-" + civilLoss + " Civilians");
    }
    if (hopeLoss > 0)
    {
        partesEs.Add("-" + hopeLoss + BitacoraTextos.T(" Esperanza", " Hope", " Esperança", " 希望"));
        partesEn.Add("-" + hopeLoss + " Hope");
    }
    if (oxLoss > 0)
    {
        partesEs.Add(oxLoss + BitacoraTextos.T(" Bueyes", " Oxen", " Bois", " 驮牛"));
        partesEn.Add(oxLoss + " Oxen");
    }

    if (partesEs.Count == 0)
    {
        partesEs.Add(TRADU.i.Traducir("Sin consecuencias graves."));
        partesEn.Add("No major consequences.");
    }

    string textoEs = TRADU.i.Traducir("Derrota: ") + string.Join(", ", partesEs) + ".";
    string textoEn = "Defeat: " + string.Join(", ", partesEn) + ".";

    return TRADU.i.nIdioma == 2 ? textoEn : textoEs;
 }

 void RegistrarLogEncuentro(int resultado, int exp, int oro, int materiales)
 {
    if (CampaignManager.Instance == null || encuentroGeneradoActual == null)
    {
        return;
    }

    string faccion = !string.IsNullOrWhiteSpace(encuentroGeneradoActual.factionName)
        ? encuentroGeneradoActual.factionName
        : encuentroGeneradoActual.factionId;
    string tipo = encuentroTipoActual.ToString();

    if (resultado == 1)
    {
       // CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Victoria contra ") + faccion + $" ({tipo})");
    }
    else
    {
        //CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Derrota frente a ") + faccion + $" ({tipo})");
    }
 }

 // En los combates de ritual siempre hay al menos una Bruja Kale'Tav: si el generador no la eligio,
 // reemplaza la unidad inicial mas barata (mantiene la cantidad de enemigos).
 void GarantizarBrujaEnRitualKaleTav(EncounterDefinition encuentro, AtributosZona atributosZona)
 {
    if (encuentro == null || encuentro.units == null)
    {
        return;
    }

    foreach (EncounterUnitSlot slot in encuentro.units)
    {
        if (slot != null && EsPrefabBrujaKaleTav(slot.prefab))
        {
            return;
        }
    }

    GameObject prefabBruja = null;
    int tierBruja = 2;
    if (atributosZona != null)
    {
        EncounterZoneType[] zonas = { atributosZona.GetZoneTypeById(atributosZona.ID), EncounterZoneType.Generico };
        foreach (EncounterZoneType zona in zonas)
        {
            BattleFactionPool pool = atributosZona.GetEncounterConfig(zona)?.GetPool(BattleEncounterType.Elite);
            EnemyFactionConfig faccion = pool?.factions?.Find(f => f != null
                && string.Equals(f.factionId, KaleTavFactionId, StringComparison.OrdinalIgnoreCase));
            if (faccion == null || faccion.tiers == null)
            {
                continue;
            }

            List<GameObject>[] tiers = { faccion.tiers.tier1, faccion.tiers.tier2, faccion.tiers.tier3, faccion.tiers.tier4, faccion.tiers.tier5 };
            for (int i = 0; i < tiers.Length && prefabBruja == null; i++)
            {
                GameObject encontrado = tiers[i]?.Find(EsPrefabBrujaKaleTav);
                if (encontrado != null)
                {
                    prefabBruja = encontrado;
                    tierBruja = i + 1;
                }
            }

            if (prefabBruja != null)
            {
                break;
            }
        }
    }

    if (prefabBruja == null)
    {
        AdministradorEscenas admin = FindFirstObjectByType<AdministradorEscenas>(FindObjectsInactive.Include);
        prefabBruja = admin != null && admin.ContenedorPrefabsBatalla != null ? admin.ContenedorPrefabsBatalla.BrujaKaleTav : null;
    }

    if (prefabBruja == null)
    {
        return;
    }

    EncounterUnitSlot reemplazo = null;
    foreach (EncounterUnitSlot slot in encuentro.units)
    {
        if (slot == null || slot.spawnAsReinforcement)
        {
            continue;
        }

        if (reemplazo == null || slot.tierCost < reemplazo.tierCost)
        {
            reemplazo = slot;
        }
    }

    if (reemplazo != null)
    {
        reemplazo.prefab = prefabBruja;
        reemplazo.tierCost = tierBruja;
    }
    else
    {
        encuentro.units.Add(new EncounterUnitSlot { prefab = prefabBruja, tierCost = tierBruja, spawnAsReinforcement = false });
    }
 }

 // Combates de ritual: como mucho KaleTavTotemRitual.MaxBrujas Brujas (iniciales + refuerzos).
 // Las que sobran se reemplazan por otro Kale'Tav no unico del mismo tier (o el mas cercano).
 void LimitarBrujasEnRitualKaleTav(EncounterDefinition encuentro, AtributosZona atributosZona)
 {
    if (encuentro == null || encuentro.units == null)
    {
        return;
    }

    int brujas = 0;
    List<EncounterUnitSlot> sobrantes = new List<EncounterUnitSlot>();
    // Primero las iniciales, despues los refuerzos: se conservan las Brujas que arrancan en el campo.
    for (int pasada = 0; pasada < 2; pasada++)
    {
        foreach (EncounterUnitSlot slot in encuentro.units)
        {
            if (slot == null || slot.spawnAsReinforcement != (pasada == 1) || !EsPrefabBrujaKaleTav(slot.prefab))
            {
                continue;
            }

            brujas++;
            if (brujas > KaleTavTotemRitual.MaxBrujas)
            {
                sobrantes.Add(slot);
            }
        }
    }

    if (sobrantes.Count == 0)
    {
        return;
    }

    List<GameObject>[] tiers = null;
    if (atributosZona != null)
    {
        EncounterZoneType[] zonas = { atributosZona.GetZoneTypeById(atributosZona.ID), EncounterZoneType.Generico };
        foreach (EncounterZoneType zona in zonas)
        {
            BattleFactionPool pool = atributosZona.GetEncounterConfig(zona)?.GetPool(BattleEncounterType.Elite);
            EnemyFactionConfig faccion = pool?.factions?.Find(f => f != null
                && string.Equals(f.factionId, KaleTavFactionId, StringComparison.OrdinalIgnoreCase));
            if (faccion != null && faccion.tiers != null)
            {
                tiers = new List<GameObject>[] { faccion.tiers.tier1, faccion.tiers.tier2, faccion.tiers.tier3, faccion.tiers.tier4, faccion.tiers.tier5 };
                break;
            }
        }
    }

    AdministradorEscenas admin = null;
    foreach (EncounterUnitSlot slot in sobrantes)
    {
        int tierReemplazo = slot.tierCost;
        GameObject reemplazo = ElegirReemplazoBrujaKaleTav(tiers, slot.tierCost, out tierReemplazo);
        if (reemplazo == null)
        {
            if (admin == null)
            {
                admin = FindFirstObjectByType<AdministradorEscenas>(FindObjectsInactive.Include);
            }

            if (admin != null && admin.ContenedorPrefabsBatalla != null)
            {
                GameObject[] basicos = { admin.ContenedorPrefabsBatalla.GuerreroKaleTav, admin.ContenedorPrefabsBatalla.LanceroKaleTav, admin.ContenedorPrefabsBatalla.CanibalKaleTav };
                reemplazo = basicos[UnityEngine.Random.Range(0, basicos.Length)];
            }
            tierReemplazo = slot.tierCost;
        }

        if (reemplazo != null)
        {
            slot.prefab = reemplazo;
            slot.tierCost = tierReemplazo;
        }
        else
        {
            encuentro.units.Remove(slot);
        }
    }
 }

 // Kale'Tav no Bruja, no unico y no Totem, del tier pedido; si no hay, el tier mas cercano (primero hacia abajo).
 static GameObject ElegirReemplazoBrujaKaleTav(List<GameObject>[] tiers, int tierPreferido, out int tierElegido)
 {
    tierElegido = tierPreferido;
    if (tiers == null)
    {
        return null;
    }

    int indicePreferido = Mathf.Clamp(tierPreferido, 1, tiers.Length) - 1;
    for (int distancia = 0; distancia < tiers.Length; distancia++)
    {
        int[] indices = { indicePreferido - distancia, indicePreferido + distancia };
        foreach (int i in indices)
        {
            if (i < 0 || i >= tiers.Length || tiers[i] == null || (distancia == 0 && i != indicePreferido))
            {
                continue;
            }

            List<GameObject> candidatos = tiers[i].FindAll(p => p != null
                && !EsPrefabBrujaKaleTav(p)
                && p.name.IndexOf("Totem", StringComparison.OrdinalIgnoreCase) < 0
                && p.name.IndexOf("Tótem", StringComparison.OrdinalIgnoreCase) < 0
                && (p.GetComponent<IAUnidad>() == null || !p.GetComponent<IAUnidad>().unicoEnCombate));
            if (candidatos.Count > 0)
            {
                tierElegido = i + 1;
                return candidatos[UnityEngine.Random.Range(0, candidatos.Count)];
            }

            if (distancia == 0)
            {
                break;
            }
        }
    }

    return null;
 }

 static bool EsPrefabBrujaKaleTav(GameObject prefab)
 {
    return prefab != null && prefab.name.IndexOf("Bruja", StringComparison.OrdinalIgnoreCase) >= 0;
 }

 // Combate de ritual: 4 heroes al inicio, lista de refuerzos aliados (como el jefe) y mas enemigos.
 void PrepararFormatoBatallaRitualKaleTav()
 {
    esBatallaRitualKaleTav = true;
    cantidadAliadosComienzo = 4;
    AjustarSeleccionAlMaximo();
    PreseleccionarHeroesMenosHeridosParaBatallaConRefuerzos();
    ReiniciarOrdenRefuerzosCaravana();
 }

 // Diferencia de presupuesto entre defensa de caravana (12/fase) y elite (7/fase).
 int ObtenerPresupuestoExtraRitualKaleTav(AtributosZona atributosZona)
 {
    int fase = atributosZona != null ? Mathf.Max(1, atributosZona.FASE) : 1;
    return 5 * fase;
 }

 void AplicarRitualCompletadoEnBatallaKaleTav(bool fueVictoria)
 {
    var manager = CampaignManager.Instance;
    Nodo nodoActual = manager != null && manager.scMapaManager != null ? manager.scMapaManager.nodoActual : null;
    if (nodoActual == null || !nodoActual.nodoRitual)
    {
        return;
    }

    nodoActual.DesactivarRitual();
    if (fueVictoria)
    {
        nodoActual.nodoDespejado = true;
        nodoActual.revelado = true;
        nodoActual.AplicarVisualGuardado(8, false);
    }

    KaleTavRituales.CompletarRitual(nodoActual);
 }

 void AplicarVictoriaRitualKaleTav()
 {
    var manager = CampaignManager.Instance;
    if (manager == null || manager.scMapaManager == null)
    {
        return;
    }

    var nodoActual = manager.scMapaManager.nodoActual;
    if (nodoActual == null || nodoActual.tipoNodo != 15 || !nodoActual.nodoRitual)
    {
        return;
    }

    nodoActual.DesactivarRitual();
    nodoActual.nodoDespejado = true;
    nodoActual.revelado = true;
    nodoActual.AplicarVisualGuardado(8, false); // Visual de combate de élite.

    manager.CambiarEsperanzaActual(10);
    manager.EscribirLog(TRADU.i.Traducir("-El ritual Kale'Tav ha sido detenido. +10 Esperanza."));
    KaleTavRituales.InterrumpirRitual(nodoActual);
 }
}



