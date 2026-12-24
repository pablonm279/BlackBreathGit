using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class AsentamientoManager : MonoBehaviour
{
    private enum AccionAsentamiento
    {
        Ninguna = 0,
        PuestoComercial = 1,
        Taverna = 2,
        PlazaPrincipal = 3,
        Posada = 4,
        Marcharse = 5
    }

    internal static int SortearServicioQuemado(int semilla, int x, int y)
    {
        // Mezcla estable por mapa y nodo, sin adelantar el azar de la campania.
        uint mezcla = unchecked((uint)(semilla ^ (x * 73856093) ^ (y * 19349663)));
        mezcla ^= mezcla >> 16;
        mezcla = unchecked(mezcla * 0x7feb352du);
        mezcla ^= mezcla >> 15;
        return (mezcla % 3u) switch
        {
            0u => (int)AccionAsentamiento.PuestoComercial,
            1u => (int)AccionAsentamiento.Taverna,
            _ => (int)AccionAsentamiento.Posada
        };
    }

    private int ServicioQuemado => CampaignManager.Instance?.scMapaManager?.nodoActual?.ServicioAsentamientoQuemado ?? 0;
    private bool CerradoPorIncendio(AccionAsentamiento accion) =>
        ServicioQuemado != 0 && ServicioQuemado == (int)accion;
    private string TextoCierreIncendio => Loc("Cerrado por incendio", "Closed by fire", "Fechado por incêndio", "因火灾关闭");
    private string DetalleCierreIncendio => Loc("El fuego dañó este lugar. No puede usarse.", "Fire damaged this place. It cannot be used.", "O fogo danificou este local, que não pode ser usado.", "这里被大火烧毁，无法使用。");

    private const int MaxAccionesBase = 3;
    private const int CostoTavernaBase = 50;
    private const int CostoPosadaBase = 100;
    private const float DuracionAccionHoras = 5f;
    private const float DuracionPosadaHoras = 8f;
    private const float MultiplicadorCuracionViajeAsentamiento = 1.1f;
    private const float DuracionFadePanelSegundos = 0.2f;
    private const string ColorSinAcciones = "#ff4d4d";
    private static readonly TipoEstadoCaravana[] EstadosCaravanaPosada =
    {
        TipoEstadoCaravana.Inspiracion,
        TipoEstadoCaravana.Presteza,
        TipoEstadoCaravana.Compromiso,
        TipoEstadoCaravana.Vigilante
    };

    [Header("UI Opcional")]
    [SerializeField] private GameObject uiRoot;
    [SerializeField] private RectTransform panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject panelContenido;
    [SerializeField] private Image fondoPanel;
    [SerializeField] private Image inputBlocker;
    [SerializeField] private GameObject panelAsentamientoArrasado;

    [Header("Textos Opcionales")]
    [SerializeField] private TextMeshProUGUI txtTitulo;
    [SerializeField] private TextMeshProUGUI txtIntro;
    [SerializeField] private TextMeshProUGUI txtSubtitulo;
    [SerializeField] private TextMeshProUGUI txtDescripcionAccion;
    [SerializeField] public TextMeshProUGUI txtAccionesDisponibles;
    [SerializeField] private TextMeshProUGUI txtAsentamientoArrasado;

    [Header("Botones Opcionales")]
    [SerializeField] public Button btnPuestoComercial;
    [SerializeField] public Button btnTaverna;
    [SerializeField] public Button btnPlazaPrincipal;
    [SerializeField] public Button btnPosada;
    [SerializeField] public Button btnMarcharse;
    [SerializeField] private Button btnContinuarAsentamientoArrasado;

    private bool uiInicializada;
    private bool accionEnCurso;
    private bool asentamientoAbierto;
    private bool asentamientoArrasadoPorAliento;
    private bool volverAlAsentamientoTrasPuesto;
    private bool persistirAbiertoEnProximoSave;
    private int accionesRestantes = MaxAccionesBase;
    private AccionAsentamiento destino = AccionAsentamiento.PuestoComercial;
    private readonly System.Collections.Generic.Dictionary<GameObject, bool> estadosVisibilidadDirecta = new System.Collections.Generic.Dictionary<GameObject, bool>();
    private readonly System.Collections.Generic.Dictionary<GameObject, bool> estadosCanvasCampaniaDuranteTransicion = new System.Collections.Generic.Dictionary<GameObject, bool>();
    private bool fondoPanelVisibleAntesDeTransicion = true;
    private Coroutine panelFadeCoroutine;

    public bool TieneInteraccionActiva => asentamientoAbierto || accionEnCurso || volverAlAsentamientoTrasPuesto;
    internal bool PuedeGuardarVisita => asentamientoAbierto && visita != null && !bloqueado && !accionEnCurso && !volverAlAsentamientoTrasPuesto;
    public bool EstaAbierto => asentamientoAbierto;
    public bool DebeGuardarseComoAbierto => asentamientoAbierto || volverAlAsentamientoTrasPuesto || persistirAbiertoEnProximoSave;
    public int AccionesRestantes => accionesRestantes;

    private string MarcarSinAcciones(string texto)
    {
        return $"<color={ColorSinAcciones}>{texto}</color>";
    }

    public void AbrirAlLlegar()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            return;
        }

        AsegurarUi();
        if (!uiInicializada)
        {
            if (campaign.scMapaManager != null && campaign.scMapaManager.nodoActual != null)
            {
                campaign.scMapaManager.nodoActual.nodoDespejado = true;
            }

            campaign.EmpezarEvento(402);
            return;
        }
        CerrarSilencioso();

        accionesRestantes = ObtenerMaxAcciones();
        destino = AccionAsentamiento.PuestoComercial;
        asentamientoArrasadoPorAliento = campaign.EstaDentroOpeorDelAlientoNegro();

        if (campaign.scMapaManager != null && campaign.scMapaManager.nodoActual != null)
        {
            FocosIncendioBosque.RevisarIncendioAsentamiento(campaign.scMapaManager.nodoActual);
            campaign.scMapaManager.nodoActual.nodoDespejado = true;
        }

        campaign.ResetearPuestoComercial();
        if (campaign.scSequitoMercaderes != null)
        {
            campaign.scSequitoMercaderes.GenerarItemsVendidos(false);
        }

        campaign.CambiarEsperanzaActual(5);
        campaign.EscribirLog(Loc(
            "-La caravana llega a un asentamiento aislado. +5 Esperanza.",
            "-The caravan reaches an isolated settlement. +5 Hope.",
            "-A caravana chega a um assentamento isolado. +5 Esperança.",
            "-车队抵达了一处偏僻的定居点。+5 希望。"));
        campaign.AplicarTraitsLlegadaAsentamiento();
       /* campaign.EscribirLog(Loc(
            "-El sequito de mercaderes actualiza su oferta en el asentamiento.",
            "-The merchants entourage refreshes its stock in the settlement.",
            "-A comitiva de mercadores atualiza sua oferta no assentamento."));*/
        NuevaVisita(null);
        persistirAbiertoEnProximoSave = true;
        campaign.TryAutosaveCampania("asentamiento-llegada", out _);
        persistirAbiertoEnProximoSave = false;

        if (asentamientoArrasadoPorAliento)
        {
           
            MostrarPanelAsentamientoArrasado();
            return;
        }

        PrepararDescripcionPuestoComercial();
        MostrarPanelAsentamiento();
        ActualizarInterfaz();
    }

    public void RestaurarEstadoDesdeSave(CampaignSaveData data)
    {
        CerrarSilencioso();

        if (data == null || !data.settlementOpen)
        {
            return;
        }

        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.scMapaManager == null || campaign.scMapaManager.nodoActual == null)
        {
            return;
        }

        if (campaign.scMapaManager.nodoActual.tipoNodo != 4)
        {
            return;
        }

        AsegurarUi();
        if (!uiInicializada)
        {
            return;
        }
        FocosIncendioBosque.RevisarIncendioAsentamiento(campaign.scMapaManager.nodoActual);
        accionesRestantes = Mathf.Clamp(data.settlementActionsRemaining, 0, ObtenerMaxAcciones());
        destino = AccionAsentamiento.PuestoComercial;
        var previa = data.visita;
        if (previa?.mesa == null || previa.mesa.Length != 2 || previa.versiones?.Length != 7 || previa.a == previa.b)
            previa = null;
        asentamientoArrasadoPorAliento = campaign.EstaDentroOpeorDelAlientoNegro() && previa == null;
        NuevaVisita(previa);

        if (asentamientoArrasadoPorAliento)
        {
           
            MostrarPanelAsentamientoArrasado();
            return;
        }

        PrepararDescripcionPuestoComercial();
        MostrarPanelAsentamiento();
        ActualizarInterfaz();
    }

    public void OnPuestoComercialCerrado()
    {
        if (!volverAlAsentamientoTrasPuesto)
        {
            return;
        }

        volverAlAsentamientoTrasPuesto = false;
        MostrarPanelAsentamiento();
        ActualizarInterfaz();
        GuardarDecision();
    }

    public void SeleccionarPuestoComercial() => ElegirDestino(AccionAsentamiento.PuestoComercial);
    public void SeleccionarTaverna() => ElegirDestino(AccionAsentamiento.Taverna);
    public void SeleccionarPlazaPrincipal() => ElegirDestino(AccionAsentamiento.PlazaPrincipal);
    public void SeleccionarPosada() => ElegirDestino(AccionAsentamiento.Posada);
    public void SeleccionarMarcharse() => IntentarEjecutarAccion(AccionAsentamiento.Marcharse);

    private void ElegirDestino(AccionAsentamiento accion)
    {
        if (!asentamientoAbierto || accionEnCurso || asentamientoArrasadoPorAliento) return;
        if (visita.fase != 0 || bloqueado || CerradoPorIncendio(accion)) return;
        visita.resultado = 0;
        aviso = "";
        destino = accion;
        ActualizarInterfaz();
    }

    private void IntentarEjecutarAccion(AccionAsentamiento accion)
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || !asentamientoAbierto || accionEnCurso)
        {
            return;
        }

        if (asentamientoArrasadoPorAliento)
        {
            return;
        }

        if (accion == AccionAsentamiento.Marcharse)
        {
            PreguntarSalida();
            return;
        }

        if (CerradoPorIncendio(accion))
        {
            aviso = DetalleCierreIncendio;
            ActualizarInterfaz();
            return;
        }

        bool incluida = accion == AccionAsentamiento.Taverna && visita.rondas % 2 == 1;
        if (accionesRestantes <= 0 && !incluida)
        {
            campaign.EscribirAdvertenciaLog(MarcarSinAcciones(Loc(
                "-No quedan acciones disponibles en este asentamiento.",
                "-No actions remain in this settlement.",
                "-Nao restam acoes disponiveis neste assentamento.",
                "-这处定居点已没有可用的行动。")));
            ActualizarInterfaz();
            return;
        }

        if (accion == AccionAsentamiento.Taverna && !PuedeUsarTaverna(out string motivoTaverna))
        {
            campaign.EscribirAdvertenciaLog("<color=#ff8f8f>" + motivoTaverna + "</color>", true);
            ActualizarInterfaz();
            return;
        }

        if (accion == AccionAsentamiento.Posada && !PuedeUsarPosada(out string motivoPosada))
        {
            campaign.EscribirAdvertenciaLog("<color=#ff8f8f>" + motivoPosada + "</color>", true);
            ActualizarInterfaz();
            return;
        }

        if (accion == AccionAsentamiento.PlazaPrincipal && visita.fase != 2) return;
        if (!incluida) accionesRestantes = Mathf.Max(0, accionesRestantes - 1);
        StartCoroutine(EjecutarAccionCoroutine(accion));
    }

    private IEnumerator EjecutarAccionCoroutine(AccionAsentamiento accion)
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            yield break;
        }

        accionEnCurso = true;
        asentamientoAbierto = false;
        visita.resultado = 0;
        aviso = "";
        int salud = SaludGrupo();
        campaign.ComenzarBufferTextosFlotantesCampania();
        yield return RelojVisita(accion);

        switch (accion)
        {
            case AccionAsentamiento.PuestoComercial:
                EjecutarResultadoPuestoComercial();
                break;
            case AccionAsentamiento.Taverna:
                EjecutarResultadoTaverna();
                break;
            case AccionAsentamiento.PlazaPrincipal:
                EjecutarResultadoPlazaPrincipal();
                break;
            case AccionAsentamiento.Posada:
                EjecutarResultadoPosada();
                visita.salud = Mathf.Max(0, SaludGrupo() - salud);
                visita.resultado = 1;
                Descubrir();
                break;
        }
        campaign.FinalizarAccionTemporal();

        campaign.FinalizarBufferTextosFlotantesCampania();
        RestaurarInterfazCampaniaTrasTransicion();
        // El resultado del destino tiene su propio panel. Mantener los avisos de viaje en la bitácora.
        campaign.LiberarTextosRecursosSuspendidos();
        accionEnCurso = false;
        if (accion == AccionAsentamiento.PuestoComercial && volverAlAsentamientoTrasPuesto) yield break;
        MostrarPanelAsentamiento();
        ActualizarInterfaz();
        Sonar("Pulso");
        if (accion == AccionAsentamiento.PlazaPrincipal)
            yield return Tirada(visita.objetivo, visita.dado, d => { visita.resultado = 2; ActualizarInterfaz(); });
        campaign.TryAutosaveCampania("asentamiento-accion", out _);
    }

    private void EjecutarResultadoPuestoComercial()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            return;
        }

        RestaurarInterfazCampaniaTrasTransicion();
        volverAlAsentamientoTrasPuesto = campaign.goUIComercioNodo != null;
        PrepararDescripcionPuestoComercial();
        campaign.AplicarTraitsVisitaPuestoComercial();

        if (campaign.goUIComercioNodo != null)
        {
            campaign.goUIComercioNodo.SetActive(true);
            campaign.ActualizarPuestoComercial();
        }
    }

    private void EjecutarResultadoPlazaPrincipal()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            return;
        }

        int civiles = ResolverDiscurso();
        civiles = Mathf.Max(0, civiles + campaign.ObtenerModificadorCivilesPlazaAsentamiento());
        visita.civiles = civiles;
        int suministros = civiles * 2;
        int materiales = civiles;

        campaign.CambiarCivilesActuales(civiles);
        campaign.CambiarSuministrosActuales(suministros);
        campaign.CambiarMaterialesActuales(materiales);
        campaign.EscribirLog(Loc(
            $"-El discurso en la plaza convence a {civiles} civiles. Se unen con {suministros} suministros y {materiales} materiales.",
            $"-The speech in the square convinces {civiles} civilians. They join with {suministros} supplies and {materiales} materials.",
            $"-O discurso na praca convence {civiles} civis. Eles se juntam com {suministros} suprimentos e {materiales} materiais.",
            $"-广场上的演讲说服了 {civiles} 名平民。他们带来了 {suministros} 补给和 {materiales} 材料，一同加入。"));
    }

    private void EjecutarResultadoPosada()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.scMenuPersonajes == null || campaign.scMenuPersonajes.listaPersonajes == null)
        {
            return;
        }

        if (!PuedeUsarPosada(out _))
        {
            return;
        }

        int costoPosada = ObtenerCostoServicio(CostoPosadaBase);
        campaign.CambiarOroActual(-costoPosada);
        visita.obrasPosadaCompletadas = campaign.ResolverEncargosAlTerminarPosada();
        visita.obrasPosadaPendientes = campaign.CantidadEncargosPendientes;

        foreach (Personaje pers in campaign.scMenuPersonajes.listaPersonajes)
        {
            if (pers == null || pers.Camp_Muerto)
            {
                continue;
            }

            pers.SetCampFatigado(false);
            pers.RecibirCuracion(5);

        }

        int fatigaActual = campaign.GetFatigaActual();
        if (fatigaActual != 0)
        {
            campaign.CambiarFatigaActual(-fatigaActual);
        }

        campaign.CambiarEsperanzaActual(5);
        const TipoEstadoCaravana estadoGanado = TipoEstadoCaravana.Presteza;
        // Conservar el índice persistido para mostrar también visitas anteriores.
        visita.bendicion = System.Array.IndexOf(EstadosCaravanaPosada, estadoGanado);
        campaign.AgregarEstadoCaravana(estadoGanado, 1);
        visita.prestezaRedujoAletargados = campaign.estadosCaravana.ObtenerStacks(estadoGanado) == 0;
        campaign.EscribirLog(Loc(
            $"-La caravana descansa en la posada. -{costoPosada} Oro, Fatiga a 0, +5 Esperanza.",
            $"-The caravan rests at the inn. -{costoPosada} Gold, Fatigue reset to 0, +5 Hope.",
            $"-A caravana descansa na hospedaria. -{costoPosada} Ouro, Fadiga zerada, +5 Esperança.",
            $"-车队在旅店休整。-{costoPosada} 金币，疲劳归零，+5 希望。"));
        campaign.EscribirLog(visita.prestezaRedujoAletargados
            ? Loc("-La posada otorga 1 carga de Presteza que reduce Aletargados.",
                "-The inn grants 1 stack of Swiftness that reduces Lethargy.",
                "-A hospedaria concede 1 acúmulo de Presteza que reduz Letargia.", "-旅店休整获得的1层迅捷抵消了1层迟滞。")
            : Loc("-La posada otorga 1 carga de Presteza.",
                "-The inn grants 1 stack of Swiftness.",
                "-A hospedaria concede 1 acúmulo de Presteza.", "-在旅店休整，获得1层迅捷。"));
        campaign.AplicarPresagiosDescanso();

    }

    private bool PuedeUsarTaverna(out string motivo)
    {
        motivo = BloqueoRonda();
        return motivo.Length == 0;
    }

    private bool PuedeUsarPosada(out string motivo)
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            motivo = Loc(
                "La campaña no está disponible.",
                "The campaign is not available.",
                "A campanha nao esta disponivel.",
                "战役当前不可用。");
            return false;
        }

        if (campaign.GetOroActuales() < ObtenerCostoServicio(CostoPosadaBase))
        {
            motivo = Loc(
                "No hay suficiente oro para pagar la posada.",
                "There is not enough Gold to pay for the inn.",
                "Não há ouro suficiente para pagar a hospedaria.",
                "金币不足，无法支付旅店的费用。");
            return false;
        }

        motivo = string.Empty;
        return true;
    }

    private void MostrarPanelAsentamiento()
    {
        AsegurarUi();
        RestaurarInterfazCampaniaTrasTransicion();

        if (uiRoot != null)
        {
            uiRoot.SetActive(true);
        }

        RestaurarContenidoPrincipal();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (inputBlocker != null)
        {
            inputBlocker.gameObject.SetActive(false);
            inputBlocker.raycastTarget = false;
        }

        asentamientoAbierto = true;
        IniciarFadePanelAsentamiento();
    }

    private void MostrarPanelAsentamientoArrasado()
    {
        AsegurarUi();
        RestaurarInterfazCampaniaTrasTransicion();
        OcultarContenidoPrincipal();
        PrepararPaisaje();
        ActualizarRuinas();

        if (uiRoot != null && panelAsentamientoArrasado != uiRoot && (panelAsentamientoArrasado == null || !panelAsentamientoArrasado.transform.IsChildOf(uiRoot.transform)))
        {
            uiRoot.SetActive(false);
        }

        if (panelAsentamientoArrasado != null)
        {
            panelAsentamientoArrasado.SetActive(true);
        }

        asentamientoAbierto = true;
    }

    private void CerrarSilencioso()
    {
        LiberarVisita();
        asentamientoAbierto = false;
        accionEnCurso = false;
        volverAlAsentamientoTrasPuesto = false;
        persistirAbiertoEnProximoSave = false;
        destino = AccionAsentamiento.PuestoComercial;
        asentamientoArrasadoPorAliento = false;
        RestaurarContenidoPrincipal();
        RestaurarInterfazCampaniaTrasTransicion();

        if (uiRoot != null)
        {
            uiRoot.SetActive(false);
        }

        if (inputBlocker != null)
        {
            inputBlocker.gameObject.SetActive(false);
            inputBlocker.raycastTarget = false;
        }
    }

    private void PrepararDescripcionPuestoComercial()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.txtDescripcionPuestoComercial == null)
        {
            return;
        }

        campaign.txtDescripcionPuestoComercial.text = Loc(
            "Los mercaderes abrieron su puesto en el asentamiento.\nAl cerrar el puesto volverás a las opciones del asentamiento.",
            "The merchants have set up shop in the settlement.\nClose the trading post to return to the settlement menu.",
            "Os mercadores abriram uma banca no assentamento.\nFeche o posto para voltar às opções do assentamento.",
            "商队的商人们在定居点内摆开了摊位。关闭商店后你将返回这些选项。");
    }

    private string Loc(string es, string en, string pt, string zh = null)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        switch (idioma)
        {
            case TRADU.IdiomaChinoSimplificado:
                return !string.IsNullOrEmpty(zh) ? zh : en;
            case TRADU.IdiomaIngles:
                return en;
            case TRADU.IdiomaPortugues:
                return pt;
            default:
                return es;
        }
    }

    private int ObtenerMaxAcciones()
    {
        return CampaignManager.Instance != null
            ? CampaignManager.Instance.ObtenerMaxAccionesAsentamiento()
            : MaxAccionesBase;
    }

    private int ObtenerCostoServicio(int costoBase)
    {
        return CampaignManager.Instance != null
            ? CampaignManager.Instance.ObtenerCostoServicioAsentamientoConPresagios(costoBase)
            : costoBase;
    }

    private void AsegurarUi()
    {
        if (uiInicializada)
        {
            return;
        }

        AutovincularUiExistente();

        if (uiRoot == null)
        {
            ConstruirUiRuntime();
        }

        if (panelRoot == null && uiRoot != null)
        {
            panelRoot = uiRoot.GetComponent<RectTransform>();
        }

        if (panelContenido == null && uiRoot != null)
        {
            panelContenido = uiRoot;
        }

        if (panelContenido == null && panelRoot != null)
        {
            panelContenido = panelRoot.gameObject;
        }

        if (canvasGroup == null && uiRoot != null)
        {
            canvasGroup = uiRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = uiRoot.AddComponent<CanvasGroup>();
            }
        }

        if (inputBlocker == null && uiRoot != null)
        {
            inputBlocker = ObtenerOCrearInputBlocker();
        }

        if (panelAsentamientoArrasado == null)
        {
            panelAsentamientoArrasado = BuscarGameObjectEnJerarquia(
                uiRoot != null ? uiRoot.transform : null,
                "UIAsentamientoDestruido",
                "SettlementCorruptionOverlay",
                "PanelAsentamientoArrasado");

            if (panelAsentamientoArrasado == null)
            {
                panelAsentamientoArrasado = BuscarGameObjectEnEscenaPorNombre("UIAsentamientoDestruido");
            }
        }

        if (uiRoot == null || panelRoot == null) return;
        uiRoot.SetActive(false);
        ConstruirVista();

        uiInicializada = uiRoot != null;
    }

    private void AutovincularUiExistente()
    {
        if (uiRoot == null)
        {
            if (string.Equals(gameObject.name, "UIAsentamiento", StringComparison.OrdinalIgnoreCase))
            {
                uiRoot = gameObject;
            }
            else
            {
                uiRoot = BuscarGameObjectEnEscenaPorNombre("UIAsentamiento");
            }
        }

        if (uiRoot == null)
        {
            return;
        }

        if (panelRoot == null)
        {
            panelRoot = uiRoot.GetComponent<RectTransform>();
        }

        if (panelContenido == null)
        {
            panelContenido = uiRoot;
        }

        if (canvasGroup == null)
        {
            canvasGroup = uiRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = uiRoot.AddComponent<CanvasGroup>();
            }
        }

        if (fondoPanel == null)
        {
            fondoPanel = uiRoot.GetComponent<Image>();
        }

        if (btnPuestoComercial == null)
        {
            btnPuestoComercial = BuscarComponenteEnJerarquia<Button>(uiRoot.transform, "Mercado", "PuestoComercial", "BtnPuestoComercial");
        }

        if (btnTaverna == null)
        {
            btnTaverna = BuscarComponenteEnJerarquia<Button>(uiRoot.transform, "Taverna", "BtnTaverna");
        }

        if (btnPlazaPrincipal == null)
        {
            btnPlazaPrincipal = BuscarComponenteEnJerarquia<Button>(uiRoot.transform, "Plaza", "PlazaPrincipal", "BtnPlazaPrincipal");
        }

        if (btnPosada == null)
        {
            btnPosada = BuscarComponenteEnJerarquia<Button>(uiRoot.transform, "Posada", "BtnPosada");
        }

        if (btnMarcharse == null)
        {
            btnMarcharse = BuscarComponenteEnJerarquia<Button>(uiRoot.transform, "Marcharse", "BtnMarcharse");
        }

    }

    private GameObject BuscarGameObjectEnEscenaPorNombre(string nombre)
    {
        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidato = transforms[i];
            if (candidato == null || !candidato.gameObject.scene.IsValid())
            {
                continue;
            }

            if (string.Equals(candidato.name, nombre, StringComparison.OrdinalIgnoreCase))
            {
                return candidato.gameObject;
            }
        }

        return null;
    }

    private GameObject BuscarGameObjectEnJerarquia(Transform raiz, params string[] nombres)
    {
        if (raiz == null || nombres == null)
        {
            return null;
        }

        for (int i = 0; i < nombres.Length; i++)
        {
            Transform encontrado = BuscarHijoProfundoPorNombre(raiz, nombres[i]);
            if (encontrado != null)
            {
                return encontrado.gameObject;
            }
        }

        return null;
    }

    private T BuscarComponenteEnJerarquia<T>(Transform raiz, params string[] nombres) where T : Component
    {
        if (raiz == null || nombres == null)
        {
            return null;
        }

        for (int i = 0; i < nombres.Length; i++)
        {
            Transform encontrado = BuscarHijoProfundoPorNombre(raiz, nombres[i]);
            if (encontrado == null)
            {
                continue;
            }

            T componente = encontrado.GetComponent<T>();
            if (componente == null)
            {
                componente = encontrado.GetComponentInChildren<T>(true);
            }

            if (componente != null)
            {
                return componente;
            }
        }

        return null;
    }

    private Transform BuscarHijoProfundoPorNombre(Transform raiz, string nombre)
    {
        if (raiz == null || string.IsNullOrEmpty(nombre))
        {
            return null;
        }

        if (string.Equals(raiz.name, nombre, StringComparison.OrdinalIgnoreCase))
        {
            return raiz;
        }

        for (int i = 0; i < raiz.childCount; i++)
        {
            Transform encontrado = BuscarHijoProfundoPorNombre(raiz.GetChild(i), nombre);
            if (encontrado != null)
            {
                return encontrado;
            }
        }

        return null;
    }

    private Image ObtenerOCrearInputBlocker()
    {
        if (uiRoot == null)
        {
            return null;
        }

        Image blocker = BuscarComponenteEnJerarquia<Image>(uiRoot.transform, "SettlementBlocker", "InputBlocker");
        if (blocker == null)
        {
            Transform padre = panelRoot != null ? (Transform)panelRoot : uiRoot.transform;
            blocker = CrearPanelSimple("SettlementBlocker", padre, new Color(0f, 0f, 0f, 0.22f));
            RectTransform blockerRect = blocker.rectTransform;
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
        }

        blocker.transform.SetAsLastSibling();
        blocker.color = new Color(0f, 0f, 0f, 0.22f);
        blocker.raycastTarget = false;
        blocker.gameObject.SetActive(false);
        return blocker;
    }

    private void OcultarContenidoPrincipal()
    {
        if (panelContenido != null && panelContenido != uiRoot)
        {
            panelContenido.SetActive(false);
            return;
        }

        if (uiRoot == null)
        {
            return;
        }

        estadosVisibilidadDirecta.Clear();
        for (int i = 0; i < uiRoot.transform.childCount; i++)
        {
            Transform hijo = uiRoot.transform.GetChild(i);
            if (hijo == null || hijo.gameObject == inputBlocker?.gameObject)
            {
                continue;
            }

            estadosVisibilidadDirecta[hijo.gameObject] = hijo.gameObject.activeSelf;
            hijo.gameObject.SetActive(false);
        }

        if (fondoPanel != null)
        {
            fondoPanelVisibleAntesDeTransicion = fondoPanel.enabled;
            fondoPanel.enabled = false;
        }
    }

    private void RestaurarContenidoPrincipal()
    {
        if (panelContenido != null && panelContenido != uiRoot)
        {
            panelContenido.SetActive(true);
        }

        if (panelAsentamientoArrasado != null)
        {
            panelAsentamientoArrasado.SetActive(false);
        }

        if (fondoPanel != null)
        {
            fondoPanel.enabled = fondoPanelVisibleAntesDeTransicion;
        }

        if (estadosVisibilidadDirecta.Count == 0)
        {
            return;
        }

        foreach (System.Collections.Generic.KeyValuePair<GameObject, bool> estado in estadosVisibilidadDirecta)
        {
            if (estado.Key != null)
            {
                estado.Key.SetActive(estado.Value);
            }
        }

        estadosVisibilidadDirecta.Clear();
    }

    private void OcultarInterfazCampaniaParaTransicion()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null)
        {
            return;
        }

        OcultarElementosCanvasCampaniaParaTransicion(campaign);
    }

    private void RestaurarInterfazCampaniaTrasTransicion()
    {
        CampaignManager campaign = CampaignManager.Instance;
        RestaurarElementosCanvasCampaniaTrasTransicion(campaign);
    }

    private void OcultarElementosCanvasCampaniaParaTransicion(CampaignManager campaign)
    {
        if (campaign == null || campaign.goCanvas == null)
        {
            return;
        }

        estadosCanvasCampaniaDuranteTransicion.Clear();
        Transform canvasTransform = campaign.goCanvas.transform;
        for (int i = 0; i < canvasTransform.childCount; i++)
        {
            Transform hijo = canvasTransform.GetChild(i);
            if (hijo == null || DebeMantenerseActivoDuranteTransicion(hijo))
            {
                continue;
            }

            estadosCanvasCampaniaDuranteTransicion[hijo.gameObject] = hijo.gameObject.activeSelf;
            hijo.gameObject.SetActive(false);
        }
    }

    private void RestaurarElementosCanvasCampaniaTrasTransicion(CampaignManager campaign)
    {
        if (campaign == null || campaign.goCanvas == null || estadosCanvasCampaniaDuranteTransicion.Count == 0)
        {
            return;
        }

        foreach (System.Collections.Generic.KeyValuePair<GameObject, bool> estado in estadosCanvasCampaniaDuranteTransicion)
        {
            if (estado.Key != null)
            {
                estado.Key.SetActive(estado.Value);
            }
        }

        estadosCanvasCampaniaDuranteTransicion.Clear();
    }

    private bool DebeMantenerseActivoDuranteTransicion(Transform candidato)
    {
        if (candidato == null || uiRoot == null)
        {
            return false;
        }

        Transform uiTransform = uiRoot.transform;
        return candidato == uiTransform || uiTransform.IsChildOf(candidato);
    }

    private void IniciarFadePanelAsentamiento()
    {
        if (canvasGroup == null)
        {
            return;
        }

        if (panelFadeCoroutine != null)
        {
            StopCoroutine(panelFadeCoroutine);
        }

        panelFadeCoroutine = StartCoroutine(FadePanelAsentamiento());
    }

    private IEnumerator FadePanelAsentamiento()
    {
        if (canvasGroup == null)
        {
            yield break;
        }

        float alphaInicial = canvasGroup.alpha;
        float tiempo = 0f;

        while (tiempo < DuracionFadePanelSegundos)
        {
            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / DuracionFadePanelSegundos);
            canvasGroup.alpha = Mathf.Lerp(alphaInicial, 1f, t);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        panelFadeCoroutine = null;
    }

    public void ContinuarAsentamientoArrasado()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.scMenuBatallas == null || campaign.goMenuBatallas == null)
        {
            return;
        }

        CerrarSilencioso();
        campaign.goMenuBatallas.SetActive(true);
        campaign.scMenuBatallas.EventoBatallaEliteCorruptos();
    }

    private void ConstruirUiRuntime()
    {
        Canvas canvas = ObtenerCanvasRaiz();
        if (canvas == null)
        {
            return;
        }

        uiRoot = new GameObject("UIAsentamiento", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        uiRoot.transform.SetParent(canvas.transform, false);

        RectTransform rootRect = uiRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image oscurecedor = uiRoot.GetComponent<Image>();
        oscurecedor.color = new Color(0f, 0f, 0f, 0.72f);
        oscurecedor.raycastTarget = true;
        canvasGroup = uiRoot.GetComponent<CanvasGroup>();

        inputBlocker = CrearPanelSimple("SettlementBlocker", rootRect, new Color(0f, 0f, 0f, 0.22f));
        RectTransform blockerRect = inputBlocker.rectTransform;
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        inputBlocker.raycastTarget = false;
        inputBlocker.gameObject.SetActive(false);

        panelRoot = new GameObject("PanelAsentamiento", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        panelRoot.SetParent(rootRect, false);
        panelRoot.anchorMin = new Vector2(0.5f, 0.5f);
        panelRoot.anchorMax = new Vector2(0.5f, 0.5f);
        panelRoot.pivot = new Vector2(0.5f, 0.5f);
        panelRoot.sizeDelta = new Vector2(1220f, 760f);
        panelRoot.anchoredPosition = Vector2.zero;
        panelContenido = panelRoot.gameObject;

        fondoPanel = panelRoot.GetComponent<Image>();
    }

    private Canvas ObtenerCanvasRaiz()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign != null && campaign.goCanvas != null)
        {
            Canvas canvasEnGoCanvas = campaign.goCanvas.GetComponentInChildren<Canvas>(true);
            if (canvasEnGoCanvas != null)
            {
                return canvasEnGoCanvas;
            }
        }

        return FindFirstObjectByType<Canvas>();
    }

    private Image CrearPanelSimple(string nombre, Transform padre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(padre, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }
}
