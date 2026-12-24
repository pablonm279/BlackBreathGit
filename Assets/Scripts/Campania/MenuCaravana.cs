using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public partial class MenuCaravana : MonoBehaviour
{
    internal const int MaxTierMejoraCaravana = 5;
    private const int ProbabilidadBasePerderSequitoPorDerrota = 50;
    private const string ColorTextoFactoresExploracion = "#C8C8C8";
    private const string ColorIncrementoMejora = "#DFEA02";
    private enum TipoMejoraCaravana
    {
        Ninguna,
        Antorchas,
        Alforjas,
        Tiendas,
        Catalejos,
        Almacen,
        Defensas
    }

    private TipoMejoraCaravana mejoraCaravanaHover;
    private bool coloresCostoInicializados;
    private Color colorCostoAntorchasNormal;
    private Color colorCostoAlforjasNormal;
    private Color colorCostoTiendasNormal;
    private Color colorCostoCatalejosNormal;
    private Color colorCostoAlmacenNormal;
    private Color colorCostoDefensasNormal;
   
    [SerializeField] GameObject MenuMejoras;
    [SerializeField] GameObject MenuSequitos;
    [SerializeField] GameObject MenuPersonajes;
    [SerializeField] GameObject MenuBitacora;
    private bool menuPersonajesAbiertoPorHover;
    private Personaje personajeMenuPersonajesHover;

    [Header("Exploradores")]
    [SerializeField] GameObject panelResultadoExploradores;
    [SerializeField] TextMeshProUGUI txtTituloResultadoExploradores;
    [SerializeField] TextMeshProUGUI txtDescripcionResultadoExploradores;
    [SerializeField] TextMeshProUGUI txtStatsViaje;


    [Header("Botón antorchas")]
    [SerializeField] GameObject antorchaBoton;
    [SerializeField, Min(0.05f)] float duracionAnimacionBotonAntorcha = 0.45f;
    [SerializeField, Min(0f)] float margenOcultoBotonAntorcha = 40f;
    [SerializeField, Min(0f)] float delayEntreAntorchas = 0.12f;
    private RectTransform rectTransformBotonAntorcha;
    private CanvasGroup canvasGroupBotonAntorcha;
    private Image imagenBotonAntorcha;
    private Sprite spriteAntorchaApagada;
    private Sprite spriteAntorchaEncendida;
    private Vector2 posicionVisibleBotonAntorcha;
    private Vector2 posicionOcultaBotonAntorcha;
    private bool botonAntorchaInicializado;


    public bool TieneMenuAbierto =>
        (MenuMejoras != null && MenuMejoras.activeInHierarchy)
        || (MenuSequitos != null && MenuSequitos.activeInHierarchy)
        || (MenuPersonajes != null && MenuPersonajes.activeInHierarchy)
        || (MenuBitacora != null && MenuBitacora.activeInHierarchy)
        || (BitacoraPestanas.Instance != null && BitacoraPestanas.Instance.EstaAbierta)
        || (panelResultadoExploradores != null && panelResultadoExploradores.activeInHierarchy)
        || (CampaignManager.Instance != null && CampaignManager.Instance.LogEstaAbierto());

     //Antorchas de Caravana
    [SerializeField] TextMeshProUGUI txtTierMejoraAntorchas;
    [SerializeField] TextMeshProUGUI txtCostoMejoraAntorchas;
    [SerializeField] GameObject AntorchasDiamantes;

    [SerializeField] GameObject btMejoraAntorchas;
    [SerializeField] TextMeshProUGUI descAntorchas;
    int costoMejorarAntorchas = 0;

    //Alforjas
    [SerializeField] TextMeshProUGUI txtTierMejoraAlforjas;
    [SerializeField] TextMeshProUGUI txtCostoMejoraAlforjas;
    [SerializeField] GameObject AlforjasDiamantes;

    [SerializeField] TextMeshProUGUI descAlforjas;
    [SerializeField] GameObject btMejoraAlforjas;
    int costoMejorarAlforjas = 0;

    //Tiendas
    [SerializeField] TextMeshProUGUI txtTierMejoraTiendas;
    [SerializeField] TextMeshProUGUI txtCostoMejoraTiendas;
    [SerializeField] GameObject TiendasDiamantes;

    [SerializeField] TextMeshProUGUI descTiendas;

    [SerializeField] GameObject btMejoraTiendas;
    int costoMejorarTiendas = 0;

    //Catalejos
    [SerializeField] TextMeshProUGUI txtTierMejoraCatalejos;
    [SerializeField] TextMeshProUGUI txtCostoMejoraCatalejos;
    [SerializeField] TextMeshProUGUI descCatalejos;
    [SerializeField] GameObject CatalejosDiamantes;

    [SerializeField] GameObject btMejoraCatalejos;
    int costoMejorarCatalejos = 0;

    //Almacen
    [SerializeField] TextMeshProUGUI txtTierMejoraAlmacen;
    [SerializeField] TextMeshProUGUI txtCostoMejoraAlmacen;
    [SerializeField] TextMeshProUGUI descAlmacen;
    [SerializeField] GameObject AlmacenDiamantes;

    [SerializeField] GameObject btMejoraAlmacen;
    [SerializeField] TextMeshProUGUI txtExplicacionVistaLejana;
    [SerializeField] TextMeshProUGUI txtExplicacionExploracionPasiva;
    [SerializeField] TextMeshProUGUI txtExploradores;
    int costoMejorarAlmacen = 0;

     //Defensas
    [SerializeField] TextMeshProUGUI txtTierMejoraDefensas;
    [SerializeField] TextMeshProUGUI txtCostoMejoraDefensas;
    [SerializeField] TextMeshProUGUI descDefensas;
    [SerializeField] GameObject DefensasDiamantes;
    [SerializeField] GameObject btMejoraDefensas;
    int costoMejorarDefensas = 0;

     [SerializeField] GameObject contenedorSequitos;

    public bool SeApretoESC()
    {
        if (MenuPersonajesEstaAbierto() && MenuPersonajes.TryGetComponent<MenuPersonajes>(out var mp) && mp.libro && mp.libro.Volver()) return true;
        if (BloqueaCierreMenuPersonajesTutorialNuevo() && MenuPersonajesEstaAbierto())
        {
            return true;
        }

        bool habiaalgoabierto = TieneMenuAbierto;
        BitacoraPestanas.Instance?.CerrarPorMenuExterno();

        if (MenuMejoras != null)
        {
            MenuMejoras.SetActive(false);
        }

        if (MenuSequitos != null)
        {
            MenuSequitos.SetActive(false);
        }

        if (MenuPersonajes != null)
        {
            MenuPersonajes.SetActive(false);
        }
        menuPersonajesAbiertoPorHover = false;
        personajeMenuPersonajesHover = null;

        if (MenuBitacora != null)
        {
            MenuBitacora.SetActive(false);
        }

        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.ActivarLog(0);
        }

        if (panelResultadoExploradores != null)
        {
            panelResultadoExploradores.SetActive(false);
        }

        return habiaalgoabierto;
    }

    public void CerrarMenusExclusivos()
    {
        if (BloqueaCierreMenuPersonajesTutorialNuevo() && MenuPersonajesEstaAbierto())
        {
            return;
        }

        BitacoraPestanas.Instance?.CerrarPorMenuExterno();

        bool menuMejorasAbierto = MenuMejoras != null && MenuMejoras.activeInHierarchy;
        bool menuSequitosAbierto = MenuSequitos != null && MenuSequitos.activeInHierarchy;
        bool menuPersonajesAbierto = MenuPersonajes != null && MenuPersonajes.activeInHierarchy;

        MenuMejoras.SetActive(false);
        MenuSequitos.SetActive(false);
        MenuPersonajes.SetActive(false);
        MenuBitacora.SetActive(false);
        menuPersonajesAbiertoPorHover = false;
        personajeMenuPersonajesHover = null;

        if (menuMejorasAbierto)
        {
            EmitirCierreMenuMejorasTutorial(false);
        }

        if (menuSequitosAbierto)
        {
            EmitirCierreMenuSequitosTutorial(false);
        }

        if (menuPersonajesAbierto)
        {
            // Los botones de cierre son una alternativa válida a la tecla C durante el tutorial.
            EmitirCierreMenuPersonajesTutorial(true);
        }
    }

    TextMeshProUGUI balanceExploradores, tiradaExploradores;
    Image acentoInformeExploradores;
    CanvasGroup entradaInformeExploradores;
    Coroutine animacionInformeExploradores;
    internal bool InformeExploradoresAbierto => panelResultadoExploradores && panelResultadoExploradores.activeInHierarchy;

    void CrearInformeExploradores(Transform canvas)
    {
        var velo = VistaCampaniaUI.Rect(canvas, "Informe de exploración");
        panelResultadoExploradores = velo.gameObject;
        panelResultadoExploradores.SetActive(false);
        velo.anchorMin = Vector2.zero;
        velo.anchorMax = Vector2.one;
        velo.offsetMin = velo.offsetMax = Vector2.zero;
        VistaCampaniaUI.Sólido(velo, new Color32(7, 6, 5, 165), true);

        var ficha = VistaCampaniaUI.Rect(velo, "Parte de los exploradores");
        ficha.sizeDelta = new Vector2(760, 400);
        entradaInformeExploradores = ficha.gameObject.AddComponent<CanvasGroup>();
        VistaCampaniaUI.MarcoDeConsulta(ficha, raycast: true);
        LibroDocumento.Vincular(ficha, "Ruta", animarHoja: false);

        TextMeshProUGUI Linea(string nombre, float y, float alto, float tamaño, Color color)
        {
            var texto = VistaCampaniaUI.Texto(ficha, nombre, tamaño, color, TextAlignmentOptions.Center);
            VistaCampaniaUI.Ubicar(texto.rectTransform, 48, y, 664, alto);
            VistaCampaniaUI.AjustarTexto(texto, 22, tamaño);
            return texto;
        }

        txtTituloResultadoExploradores = Linea("Título", 26, 51, 40, VistaCampaniaUI.Marfil);
        txtTituloResultadoExploradores.fontStyle = FontStyles.Bold;
        txtDescripcionResultadoExploradores = Linea("Relato", 82, 67, 30, VistaCampaniaUI.Marfil);
        var separador = VistaCampaniaUI.Rect(ficha, "Filete");
        VistaCampaniaUI.Ubicar(separador, 68, 157, 624, 2);
        acentoInformeExploradores = VistaCampaniaUI.Sólido(separador, VistaCampaniaUI.Bronce);
        var banda = VistaCampaniaUI.Rect(ficha, "Banda de balance");
        VistaCampaniaUI.Ubicar(banda, 43, 172, 674, 120);
        VistaCampaniaUI.Sólido(banda, new Color32(14, 11, 8, 175));
        balanceExploradores = Linea("Regreso y recursos", 175, 82, 29, VistaCampaniaUI.Marfil);
        tiradaExploradores = Linea("Tirada", 257, 31, 24, VistaCampaniaUI.Bronce);

        var boton = VistaCampaniaUI.Rect(ficha, "Continuar");
        VistaCampaniaUI.Ubicar(boton, 244, 310, 272, 62);
        var etiqueta = VistaCampaniaUI.Texto(boton, "Continuar", 30, VistaCampaniaUI.Marfil, TextAlignmentOptions.Center);
        VistaCampaniaUI.Ubicar(etiqueta.rectTransform, 10, 0, 252, 62);
        etiqueta.text = VistaCampaniaUI.T("Continuar");
        VistaCampaniaUI.Botón(boton, etiqueta, () => panelResultadoExploradores.SetActive(false));
    }

    public void MostrarResultadoExploradores(CampaignManager.ResultadoExploradoresCampania resultado)
    {
        if (resultado == null) return;
        var cm = CampaignManager.Instance;
        if (!panelResultadoExploradores && cm && cm.goCanvas)
            CrearInformeExploradores(cm.goCanvas.transform);
        if (!panelResultadoExploradores) return;

        string regreso = VistaCampaniaUI.L("Regresaron", "Returned", "Voltaram", "归队人数") + "  " + resultado.civilesDevueltos + " / 5";
        var cambios = new List<string>();
        void Cambio(int valor, string recurso)
        {
            if (valor != 0)
                cambios.Add((valor > 0 ? "+" : "") + valor + " " + VistaCampaniaUI.T(recurso));
        }
        Cambio(resultado.materialesGanados, "Materiales");
        Cambio(resultado.oroGanado, "Oro");
        Cambio(resultado.esperanzaCambio, "Esperanza");
        Cambio(-resultado.civilesMuertos, "Civiles");
        string balance = regreso;
        if (cambios.Count > 0) balance += "\n" + string.Join("   ·   ", cambios);
        if (!string.IsNullOrEmpty(resultado.faccionReveladaNombre))
            balance += "\n" + VistaCampaniaUI.T("Enemigos: ") + resultado.faccionReveladaNombre;
        string tirada = VistaCampaniaUI.T("Tirada: ") + resultado.tirada + " / 100    ·    " +
            VistaCampaniaUI.L("Probabilidad", "Chance", "Probabilidade", "概率") + "  " + resultado.chance + "%";

        if (txtTituloResultadoExploradores)
        {
            txtTituloResultadoExploradores.text = resultado.titulo;
            txtTituloResultadoExploradores.color = resultado.exito
                ? new Color32(234, 198, 130, 255) : new Color32(237, 142, 114, 255);
            if (acentoInformeExploradores)
                acentoInformeExploradores.color = txtTituloResultadoExploradores.color;
        }
        if (balanceExploradores)
        {
            balanceExploradores.text = balance;
            tiradaExploradores.text = tirada;
        }
        else
        {
            LibroDocumento.Vincular(panelResultadoExploradores.transform, "Ruta", animarHoja: false);
        }
        if (txtDescripcionResultadoExploradores)
            txtDescripcionResultadoExploradores.text = resultado.descripcion + (balanceExploradores ? "" : "\n" + balance + "\n" + tirada);
        panelResultadoExploradores.transform.SetAsLastSibling();
        panelResultadoExploradores.SetActive(true);
        if (entradaInformeExploradores)
        {
            if (animacionInformeExploradores != null) StopCoroutine(animacionInformeExploradores);
            entradaInformeExploradores.alpha = 1f;
            if (!AccessibilitySettings.ReduceFlashes && !AccessibilitySettings.ReduceCameraSway)
                animacionInformeExploradores = StartCoroutine(MostrarEntradaInformeExploradores());
        }
    }

    IEnumerator MostrarEntradaInformeExploradores()
    {
        const float duracion = 0.14f;
        float inicio = Time.unscaledTime;
        while (panelResultadoExploradores.activeInHierarchy && Time.unscaledTime < inicio + duracion)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - inicio) / duracion);
            entradaInformeExploradores.alpha = Mathf.Lerp(0.86f, 1f, t * (2f - t));
            yield return null;
        }
        entradaInformeExploradores.alpha = 1f;
        animacionInformeExploradores = null;
    }

    void Awake()
    {
        InicializarColoresCostoSiHaceFalta();
        InicializarBotonAntorcha();
        InicializarHoverMejoras();
    }

    void Update()
    {
        ActualizarBotonAntorcha();
    }

    private void InicializarBotonAntorcha()
    {
        if (antorchaBoton == null)
        {
            return;
        }

        rectTransformBotonAntorcha = antorchaBoton.GetComponent<RectTransform>();
        imagenBotonAntorcha = antorchaBoton.GetComponent<Image>();
        canvasGroupBotonAntorcha = antorchaBoton.GetComponent<CanvasGroup>();
        if (canvasGroupBotonAntorcha == null)
        {
            canvasGroupBotonAntorcha = antorchaBoton.AddComponent<CanvasGroup>();
        }

        spriteAntorchaApagada = Resources.Load<Sprite>("uiANTORCHA");
        spriteAntorchaEncendida = Resources.Load<Sprite>("uiANTORCHA2");

        if (rectTransformBotonAntorcha != null)
        {
            posicionVisibleBotonAntorcha = rectTransformBotonAntorcha.anchoredPosition;
            float ancho = Mathf.Max(rectTransformBotonAntorcha.rect.width, rectTransformBotonAntorcha.sizeDelta.x);
            posicionOcultaBotonAntorcha = posicionVisibleBotonAntorcha + Vector2.right * (ancho + margenOcultoBotonAntorcha);
            rectTransformBotonAntorcha.anchoredPosition = posicionOcultaBotonAntorcha;
        }

        canvasGroupBotonAntorcha.alpha = 0f;
        canvasGroupBotonAntorcha.interactable = false;
        canvasGroupBotonAntorcha.blocksRaycasts = false;
        antorchaBoton.SetActive(false);
        botonAntorchaInicializado = true;
    }

    private void ActualizarBotonAntorcha()
    {
        if (!botonAntorchaInicializado || rectTransformBotonAntorcha == null)
        {
            return;
        }

        CampaignManager campaignManager = CampaignManager.Instance;
        bool menuMejorasAbierto = MenuMejoras != null && MenuMejoras.activeInHierarchy;
        bool mostrarDesdeMejoras = menuMejorasAbierto
            && campaignManager != null;
        bool debeMostrarse = campaignManager != null
            && (campaignManager.EsNocheActual() || mostrarDesdeMejoras);
        if (debeMostrarse && !antorchaBoton.activeSelf)
        {
            antorchaBoton.SetActive(true);
        }

        Vector2 posicionObjetivo = debeMostrarse ? posicionVisibleBotonAntorcha : posicionOcultaBotonAntorcha;
        float alphaObjetivo = debeMostrarse ? 1f : 0f;
        float delta = Time.unscaledDeltaTime / Mathf.Max(0.05f, duracionAnimacionBotonAntorcha);
        float distanciaAnimacion = Vector2.Distance(posicionVisibleBotonAntorcha, posicionOcultaBotonAntorcha);

        rectTransformBotonAntorcha.anchoredPosition = Vector2.MoveTowards(
            rectTransformBotonAntorcha.anchoredPosition,
            posicionObjetivo,
            distanciaAnimacion * delta);
        canvasGroupBotonAntorcha.alpha = Mathf.MoveTowards(canvasGroupBotonAntorcha.alpha, alphaObjetivo, delta);
        canvasGroupBotonAntorcha.interactable = debeMostrarse && campaignManager.PuedeCambiarAntorchas();
        canvasGroupBotonAntorcha.blocksRaycasts = debeMostrarse;

        ActualizarImagenBotonAntorcha(campaignManager);

        if (!debeMostrarse && canvasGroupBotonAntorcha.alpha <= 0f)
        {
            antorchaBoton.SetActive(false);
        }
    }

    private void ActualizarImagenBotonAntorcha(CampaignManager campaignManager)
    {
        if (imagenBotonAntorcha == null || campaignManager == null)
        {
            return;
        }

        Sprite spriteObjetivo = campaignManager.AntorchasEncendidas
            ? spriteAntorchaEncendida
            : spriteAntorchaApagada;
        if (spriteObjetivo != null && imagenBotonAntorcha.sprite != spriteObjetivo)
        {
            imagenBotonAntorcha.sprite = spriteObjetivo;
        }
    }

    public void ClickAntorcha()
    {
        CampaignManager campaignManager = CampaignManager.Instance;
        if (campaignManager == null)
        {
            return;
        }

        bool encender = !campaignManager.AntorchasEncendidas;
        if (!campaignManager.SetAntorchasEncendidas(encender))
        {
            return;
        }

        ActualizarImagenBotonAntorcha(campaignManager);

        if (campaignManager.scMapaManager == null || campaignManager.scMapaManager.goCaravana == null)
        {
            return;
        }

        CaravanTorchLight[] antorchas = campaignManager.scMapaManager.goCaravana
            .GetComponentsInChildren<CaravanTorchLight>(true);
        for (int i = 0; i < antorchas.Length; i++)
        {
            antorchas[i].ProgramarEstado(encender, i * delayEntreAntorchas);
        }
    }

    private void InicializarColoresCostoSiHaceFalta()
    {
        if (coloresCostoInicializados)
        {
            return;
        }

        colorCostoAntorchasNormal = txtCostoMejoraAntorchas != null ? txtCostoMejoraAntorchas.color : Color.white;
        colorCostoAlforjasNormal = txtCostoMejoraAlforjas != null ? txtCostoMejoraAlforjas.color : Color.white;
        colorCostoTiendasNormal = txtCostoMejoraTiendas != null ? txtCostoMejoraTiendas.color : Color.white;
        colorCostoCatalejosNormal = txtCostoMejoraCatalejos != null ? txtCostoMejoraCatalejos.color : Color.white;
        colorCostoAlmacenNormal = txtCostoMejoraAlmacen != null ? txtCostoMejoraAlmacen.color : Color.white;
        colorCostoDefensasNormal = txtCostoMejoraDefensas != null ? txtCostoMejoraDefensas.color : Color.white;
        coloresCostoInicializados = true;
    }

    private void ActualizarColorCosto(TextMeshProUGUI txtCosto, int costo, Color colorNormal)
    {
        if (txtCosto == null)
        {
            return;
        }

        bool alcanza = costo <= CampaignManager.Instance.GetMaterialesActuales();
        txtCosto.color = alcanza ? colorNormal : Color.red;
    }

    private static string ObtenerTierRomano(int tier)
    {
        return tier switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            _ => tier.ToString()
        };
    }

    private void ActualizarDiamantesMejora(GameObject diamantes, int tier)
    {
        if (diamantes == null)
        {
            return;
        }

        int diamantesActivos = Mathf.Max(0, tier - 1);
        for (int i = 0; i < diamantes.transform.childCount; i++)
        {
            diamantes.transform.GetChild(i).gameObject.SetActive(i < diamantesActivos);
        }
    }

    private void InicializarHoverMejoras()
    {
        RegistrarHoverMejora(btMejoraAntorchas, TipoMejoraCaravana.Antorchas);
        RegistrarHoverMejora(btMejoraAlforjas, TipoMejoraCaravana.Alforjas);
        RegistrarHoverMejora(btMejoraTiendas, TipoMejoraCaravana.Tiendas);
        RegistrarHoverMejora(btMejoraCatalejos, TipoMejoraCaravana.Catalejos);
        RegistrarHoverMejora(btMejoraAlmacen, TipoMejoraCaravana.Almacen);
        RegistrarHoverMejora(btMejoraDefensas, TipoMejoraCaravana.Defensas);
    }

    private void RegistrarHoverMejora(GameObject boton, TipoMejoraCaravana tipoMejora)
    {
        if (boton == null)
        {
            return;
        }

        EventTrigger trigger = boton.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = boton.AddComponent<EventTrigger>();
        }

        if (trigger.triggers == null)
        {
            trigger.triggers = new List<EventTrigger.Entry>();
        }

        EventTrigger.Entry entrada = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entrada.callback.AddListener(_ => MostrarPreviewMejora(tipoMejora));
        trigger.triggers.Add(entrada);

        EventTrigger.Entry salida = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        salida.callback.AddListener(_ => OcultarPreviewMejora(tipoMejora));
        trigger.triggers.Add(salida);
    }

    private void MostrarPreviewMejora(TipoMejoraCaravana tipoMejora)
    {
        mejoraCaravanaHover = tipoMejora;
        ActualizarDescripcionesMejoras();
    }

    private void OcultarPreviewMejora(TipoMejoraCaravana tipoMejora)
    {
        if (mejoraCaravanaHover != tipoMejora)
        {
            return;
        }

        mejoraCaravanaHover = TipoMejoraCaravana.Ninguna;
        ActualizarDescripcionesMejoras();
    }

    private int ObtenerIdiomaActual()
    {
        if (TRADU.i != null)
        {
            return TRADU.i.nIdioma;
        }

        return PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaIngles);
    }

    private int ObtenerReduccionPerdidaSequitoDefensas(int tier)
    {
        return 5 + (3 * tier);
    }

    private int ObtenerChanceFinalPerderSequitoDefensas(int tier)
    {
        return Mathf.Clamp(ProbabilidadBasePerderSequitoPorDerrota - ObtenerReduccionPerdidaSequitoDefensas(tier), 0, 100);
    }

    private int ObtenerBonusCargaPorBueyAlforjas(int tier)
    {
        return Mathf.Max(0, tier - 1);
    }

    private int ObtenerBonusItemsAlforjas(int tier)
    {
        return Equipo.CapacidadPorNivelAlforjas * Mathf.Max(0, tier - 1);
    }

    private int ObtenerCapacidadPersonajesTiendas(int tier)
    {
        return 4 + Mathf.Max(0, tier - 1);
    }

    private int ObtenerBonusVisionCatalejos(int tier)
    {
        return Mathf.Max(0, tier - 1);
    }

    // Carro Almacen (Despensa, 2026-12-15): sin carga; menos consumo diario y mas Recoleccion de Suministros.
    private int ObtenerReduccionConsumoAlmacen(int tier)
    {
        return MejorasCaravanaBalance.ReduccionConsumoAlmacen(Mathf.Clamp(tier, 1, MaxTierMejoraCaravana));
    }

    private int ObtenerBonusRecoleccionAlmacen(int tier)
    {
        return MejorasCaravanaBalance.BonusRecoleccionSuministrosAlmacen(Mathf.Clamp(tier, 1, MaxTierMejoraCaravana));
    }

    // Tiendas: % de curacion de Heridas Leves y Graves (SistemaHeridasCampania.MultiplicadorTiendas).
    private int ObtenerBonusHeridasTiendas(int tier)
    {
        int nivel = Mathf.Clamp(tier, 1, MaxTierMejoraCaravana);
        return Mathf.RoundToInt(SistemaHeridasCampania.BonusCuracionHeridaPorNivelTiendas * 100f * (nivel - 1));
    }

    private string ObtenerIncrementoPreview(bool mostrar, int tier, int valorActual, int valorSiguiente, string sufijo = "")
    {
        if (!mostrar || tier >= MaxTierMejoraCaravana || valorActual == valorSiguiente)
        {
            return string.Empty;
        }

        return " <color=" + ColorIncrementoMejora + ">(" + FormatearModificadorEntero(valorSiguiente - valorActual) + sufijo + ")</color>";
    }

    private static int CalcularCostoEscaladoDesdeSistemaViejo(int tierActual, int costoTier1Viejo, int costoTier3Viejo)
    {
        if (MaxTierMejoraCaravana <= 1)
        {
            return costoTier1Viejo;
        }

        float progreso = Mathf.Clamp01((tierActual - 1f) / (MaxTierMejoraCaravana - 1f));
        int costoBase = Mathf.RoundToInt(Mathf.Lerp(costoTier1Viejo, costoTier3Viejo, progreso));
        int tierObjetivo = tierActual + 1;
        float aumentoPorTier = tierObjetivo >= 3 ? 0.10f + ((tierObjetivo - 3) * 0.02f) : 0f;
        return Mathf.RoundToInt(costoBase * (1f + aumentoPorTier));
    }

    private void ActualizarDescripcionMejora(TextMeshProUGUI txtDescripcion, string textoEs, string textoEn, string textoPt, string textoZh = null)
    {
        if (txtDescripcion == null)
        {
            return;
        }

        txtDescripcion.text = ObtenerIdiomaActual() switch
        {
            TRADU.IdiomaPortugues => textoPt,
            TRADU.IdiomaIngles => textoEn,
            TRADU.IdiomaChinoSimplificado => string.IsNullOrEmpty(textoZh) ? textoEn : textoZh,
            _ => textoEs
        };
    }

    private void ActualizarDescripcionesMejoras()
    {
        int tierAntorchas = CampaignManager.Instance.mejoraCaravanaAntorchas;
        int tierAlforjas = CampaignManager.Instance.mejoraCaravanaAlforjas;
        int tierTiendas = CampaignManager.Instance.mejoraCaravanaTiendas;
        int tierCatalejos = CampaignManager.Instance.mejoraCaravanaCatalejos;
        int tierAlmacen = CampaignManager.Instance.mejoraCaravanaAlmacen;
        int tierDefensas = CampaignManager.Instance.mejoraCaravanaDefensas;

        ActualizarDescripcionMejora(
            descAntorchas,
            ObtenerDescripcionAntorchasEs(tierAntorchas, mejoraCaravanaHover == TipoMejoraCaravana.Antorchas),
            ObtenerDescripcionAntorchasEn(tierAntorchas, mejoraCaravanaHover == TipoMejoraCaravana.Antorchas),
            ObtenerDescripcionAntorchasPt(tierAntorchas, mejoraCaravanaHover == TipoMejoraCaravana.Antorchas),
            ObtenerDescripcionAntorchasZh(tierAntorchas, mejoraCaravanaHover == TipoMejoraCaravana.Antorchas));

        ActualizarDescripcionMejora(
            descAlforjas,
            ObtenerDescripcionAlforjasEs(tierAlforjas, mejoraCaravanaHover == TipoMejoraCaravana.Alforjas),
            ObtenerDescripcionAlforjasEn(tierAlforjas, mejoraCaravanaHover == TipoMejoraCaravana.Alforjas),
            ObtenerDescripcionAlforjasPt(tierAlforjas, mejoraCaravanaHover == TipoMejoraCaravana.Alforjas),
            ObtenerDescripcionAlforjasZh(tierAlforjas, mejoraCaravanaHover == TipoMejoraCaravana.Alforjas));

        ActualizarDescripcionMejora(
            descTiendas,
            ObtenerDescripcionTiendasEs(tierTiendas, mejoraCaravanaHover == TipoMejoraCaravana.Tiendas),
            ObtenerDescripcionTiendasEn(tierTiendas, mejoraCaravanaHover == TipoMejoraCaravana.Tiendas),
            ObtenerDescripcionTiendasPt(tierTiendas, mejoraCaravanaHover == TipoMejoraCaravana.Tiendas),
            ObtenerDescripcionTiendasZh(tierTiendas, mejoraCaravanaHover == TipoMejoraCaravana.Tiendas));

        ActualizarDescripcionMejora(
            descCatalejos,
            ObtenerDescripcionCatalejosEs(tierCatalejos, mejoraCaravanaHover == TipoMejoraCaravana.Catalejos),
            ObtenerDescripcionCatalejosEn(tierCatalejos, mejoraCaravanaHover == TipoMejoraCaravana.Catalejos),
            ObtenerDescripcionCatalejosPt(tierCatalejos, mejoraCaravanaHover == TipoMejoraCaravana.Catalejos),
            ObtenerDescripcionCatalejosZh(tierCatalejos, mejoraCaravanaHover == TipoMejoraCaravana.Catalejos));

        ActualizarDescripcionMejora(
            descAlmacen,
            ObtenerDescripcionAlmacenEs(tierAlmacen, mejoraCaravanaHover == TipoMejoraCaravana.Almacen),
            ObtenerDescripcionAlmacenEn(tierAlmacen, mejoraCaravanaHover == TipoMejoraCaravana.Almacen),
            ObtenerDescripcionAlmacenPt(tierAlmacen, mejoraCaravanaHover == TipoMejoraCaravana.Almacen),
            ObtenerDescripcionAlmacenZh(tierAlmacen, mejoraCaravanaHover == TipoMejoraCaravana.Almacen));

        ActualizarDescripcionMejora(
            descDefensas,
            ObtenerDescripcionDefensasEs(tierDefensas, mejoraCaravanaHover == TipoMejoraCaravana.Defensas),
            ObtenerDescripcionDefensasEn(tierDefensas, mejoraCaravanaHover == TipoMejoraCaravana.Defensas),
            ObtenerDescripcionDefensasPt(tierDefensas, mejoraCaravanaHover == TipoMejoraCaravana.Defensas),
            ObtenerDescripcionDefensasZh(tierDefensas, mejoraCaravanaHover == TipoMejoraCaravana.Defensas));

        ActualizarDescripcionMejora(
            txtExplicacionVistaLejana,
            ObtenerExplicacionVistaLejanaEs(tierCatalejos),
            ObtenerExplicacionVistaLejanaEn(tierCatalejos),
            ObtenerExplicacionVistaLejanaPt(tierCatalejos),
            ObtenerExplicacionVistaLejanaZh(tierCatalejos));

        ActualizarDescripcionMejora(
            txtExplicacionExploracionPasiva,
            ObtenerExplicacionExploracionPasivaEs(tierCatalejos),
            ObtenerExplicacionExploracionPasivaEn(tierCatalejos),
            ObtenerExplicacionExploracionPasivaPt(tierCatalejos),
            ObtenerExplicacionExploracionPasivaZh(tierCatalejos));
    }

    public void AbrirMenuMejoras()
    {
        AbrirMenuMejoras(false);
    }

    public void AbrirMenuMejorasDesdeHotkey()
    {
        AbrirMenuMejoras(true);
    }

    public bool MenuMejorasEstaAbierto()
    {
        return MenuMejoras != null && MenuMejoras.activeInHierarchy;
    }

    private void AbrirMenuMejoras(bool desdeHotkey)
    {
        TutorialDirector tutorialNuevo = TutorialDirector.Instance;
        bool tutorialNuevoActivo = tutorialNuevo != null && tutorialNuevo.IsRunning;
        if (tutorialNuevoActivo
            && tutorialNuevo.BlocksOptionalCampaignMenus
            && !MenuMejorasEstaAbierto()) { return; }
         TutorialEvents.Emit("ui.abrirmejoras", gameObject);
        if (desdeHotkey && MenuMejorasEstaAbierto())
        {
            MenuMejoras.SetActive(false);
            EmitirCierreMenuMejorasTutorial(true);
            return;
        }

        if (!tutorialNuevoActivo)
        {
            if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual < 15) { return; }
            if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 15)
            { CampaignManager.Instance.scTutorialManager.SiguientePaso(); }
        }

        bool abrir = !MenuMejoras.activeInHierarchy;
        if (abrir)
        {
            mejoraCaravanaHover = TipoMejoraCaravana.Ninguna;
        }
        ActualizarMejoras();
        CerrarMenusExclusivos();
        CampaignManager.Instance.ActivarLog(0);
        if (abrir) PrepararRegistro();
        MenuMejoras.SetActive(abrir);
        if (abrir) AbrirRegistro();
        if (!abrir)
        {
            EmitirCierreMenuMejorasTutorial(desdeHotkey);
            return;
        }

        if (abrir)
        {
            RuntimeAnalytics.TrackDesign("ui", "caravan", "open_upgrades");
        }

    }
    public void AbrirMenuSequitos()
    {
        AbrirMenuSequitos(false);
    }

    public void AbrirMenuSequitosDesdeHotkey()
    {
        AbrirMenuSequitos(true);
    }

    public bool MenuSequitosEstaAbierto()
    {
        return MenuSequitos != null && MenuSequitos.activeInHierarchy;
    }

    private void AbrirMenuSequitos(bool desdeHotkey)
    {
        TutorialDirector tutorialNuevo = TutorialDirector.Instance;
        bool tutorialNuevoActivo = tutorialNuevo != null && tutorialNuevo.IsRunning;
        if (tutorialNuevoActivo
            && tutorialNuevo.BlocksOptionalCampaignMenus
            && !MenuSequitosEstaAbierto()) { return; }
        TutorialEvents.Emit("ui.menusequitosab", gameObject);
        if (desdeHotkey && MenuSequitosEstaAbierto())
        {
            MenuSequitos.SetActive(false);
            EmitirCierreMenuSequitosTutorial(true);
            return;
        }

        if (!tutorialNuevoActivo)
        {
            if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual < 27) { return; }
             if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 27)
            {            CampaignManager.Instance.scTutorialManager.SiguientePaso();        }
             if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 29)
            {            CampaignManager.Instance.scTutorialManager.SiguientePaso();        }
        }

        bool abrir = !MenuSequitos.activeInHierarchy;
        CerrarMenusExclusivos();
        CampaignManager.Instance.ActivarLog(0);
        MenuSequitos.SetActive(abrir);
        if (!abrir)
        {
            EmitirCierreMenuSequitosTutorial(desdeHotkey);
            return;
        }

        if (abrir)
        {
            RuntimeAnalytics.TrackDesign("ui", "caravan", "open_followers");
        }
      
        
        
       
    }
    public void AbrirMenuPersonajes()
    {
        AbrirMenuPersonajes(null, true, false, false);
    }

    public void AbrirMenuPersonajesDesdeHotkey()
    {
        AbrirMenuPersonajes(null, true, true, false);
    }

    public void AbrirMenuPersonajesDesdeHotkey(Personaje personaje)
    {
        AbrirMenuPersonajes(personaje, false, true, false);
    }

    public bool MenuPersonajesEstaAbierto()
    {
        return MenuPersonajes != null && MenuPersonajes.activeInHierarchy;
    }
    public void AbrirBitácora()
    {
       bool abrir = MenuBitacora == null || !MenuBitacora.activeInHierarchy;
       if (abrir
           && TutorialDirector.Instance != null
           && TutorialDirector.Instance.BlocksOptionalCampaignMenus) { return; }
       if (BitacoraPestanas.Instance != null && BitacoraPestanas.Instance.CerrarSiEstaEnOtraPestana()) { return; }
       ActualizarStatsViaje();
       CerrarMenusExclusivos();
       CampaignManager.Instance.ActivarLog(abrir ? 1 : 0);
    }

    private void ActualizarStatsViaje()
    {
        if (txtStatsViaje == null || CampaignManager.Instance == null)
        {
            return;
        }

        CampaignManager campaignManager = CampaignManager.Instance;
        StringBuilder sb = new StringBuilder(160);
        sb.AppendLine(FormatearLineaStat(
            ObtenerTextoStats("Tiempo viajado", "Travel time", "Tempo viajado", "旅行时间"),
            campaignManager.FormatearDuracionHoras(campaignManager.ObtenerEstadisticaHorasViajadas())));
        sb.AppendLine(FormatearLineaStat(
            ObtenerTextoStats("Batallas libradas", "Battles fought", "Batalhas travadas", "参与的战斗"),
            campaignManager.ObtenerEstadisticaBatallasLibradas()));
        sb.AppendLine(FormatearLineaStat(
            ObtenerTextoStats("Personajes muertos", "Characters dead", "Personagens mortos", "死亡的角色"),
            campaignManager.ObtenerEstadisticaPersonajesMuertos()));
        sb.AppendLine(FormatearLineaStat(
            ObtenerTextoStats("Enemigos asesinados", "Enemies killed", "Inimigos assassinados", "击杀的敌人"),
            campaignManager.ObtenerEstadisticaEnemigosAsesinados()));
        sb.AppendLine(FormatearLineaStat(
            ObtenerTextoStats("Civiles perdidos", "Civilians lost", "Civis perdidos", "损失的平民"),
            campaignManager.ObtenerEstadisticaCivilesPerdidos()));
        sb.Append(FormatearLineaStat(
            ObtenerTextoStats("Asentamientos visitados", "Settlements visited", "Assentamentos visitados", "到访的定居点"),
            campaignManager.ObtenerEstadisticaAsentamientosVisitados()));
        txtStatsViaje.text = sb.ToString();
    }

    private string ObtenerTextoStats(string textoEs, string textoEn, string textoPt, string textoZh = null)
    {
        return ObtenerIdiomaActual() switch
        {
            TRADU.IdiomaPortugues => textoPt,
            TRADU.IdiomaIngles => textoEn,
            TRADU.IdiomaChinoSimplificado => string.IsNullOrEmpty(textoZh) ? textoEn : textoZh,
            _ => textoEs
        };
    }

    private static string FormatearLineaStat(string etiqueta, int valor)
    {
        return etiqueta + "... " + valor;
    }

    private static string FormatearLineaStat(string etiqueta, string valor)
    {
        return etiqueta + "... " + valor;
    }

    public void AbrirMenuPersonajes(Personaje personajeInicial)
    {
        AbrirMenuPersonajes(personajeInicial, false, false, false);
    }

    public void AbrirMenuPersonajesPorHover(Personaje personajeInicial)
    {
        if (personajeInicial == null || MenuPersonajes == null)
        {
            return;
        }

        if (MenuPersonajes.activeInHierarchy && !menuPersonajesAbiertoPorHover)
        {
            return;
        }

        AbrirMenuPersonajes(personajeInicial, false, false, true);
    }

    public void CerrarMenuPersonajesPorHover(Personaje personaje)
    {
        if (!menuPersonajesAbiertoPorHover || MenuPersonajes == null)
        {
            return;
        }

        if (personajeMenuPersonajesHover != null && personaje != personajeMenuPersonajesHover)
        {
            return;
        }

        if (BloqueaCierreMenuPersonajesTutorialNuevo())
        {
            return;
        }

        MenuPersonajes.SetActive(false);
        menuPersonajesAbiertoPorHover = false;
        personajeMenuPersonajesHover = null;
        EmitirCierreMenuPersonajesTutorial(false);
    }

    internal void AbrirMejoras(Personaje personaje)
    {
        var menu = MenuPersonajes.GetComponent<MenuPersonajes>();
        if (!menu || !AvisoMarcha.Pendiente(personaje)) return;
        if (!MenuPersonajes.activeInHierarchy || menuPersonajesAbiertoPorHover || menu.pSel != personaje)
            AbrirMenuPersonajes(personaje);
        if (menu.libro && menu.libro.isActiveAndEnabled && menu.pSel == personaje)
            menu.libro.MostrarMejoras(personaje);
    }

    private void AbrirMenuPersonajes(Personaje personajeInicial, bool alternarMenu, bool desdeHotkey, bool desdeHover)
    {
        bool estabaAbiertoPorHover = menuPersonajesAbiertoPorHover;
        if (desdeHotkey && MenuPersonajesEstaAbierto())
        {
            if (BloqueaCierreMenuPersonajesTutorialNuevo())
            {
                return;
            }

            MenuPersonajes.SetActive(false);
            menuPersonajesAbiertoPorHover = false;
            personajeMenuPersonajesHover = null;
            EmitirCierreMenuPersonajesTutorial(true);
            return;
        }

        if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual < 5) { return; }
        if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 5)
        {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
            CampaignManager.Instance.CrearCaballero();
            CampaignManager.Instance.CrearExplorador();
            
        }
        if (CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 10)
        {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
            
        }

        var scMenuPersonajes = MenuPersonajes.GetComponent<MenuPersonajes>();
        if (scMenuPersonajes == null) return;

        if (!alternarMenu && personajeInicial != null && MenuPersonajes.activeInHierarchy && scMenuPersonajes.pSel == personajeInicial && !estabaAbiertoPorHover)
        {
            if (BloqueaCierreMenuPersonajesTutorialNuevo())
            {
                return;
            }

            MenuPersonajes.SetActive(false);
            menuPersonajesAbiertoPorHover = false;
            personajeMenuPersonajesHover = null;
            // Volver a pulsar el retrato seleccionado también cuenta como un cierre válido del tutorial.
            EmitirCierreMenuPersonajesTutorial(true);
            return;
        }

        if (alternarMenu && MenuPersonajesEstaAbierto() && BloqueaCierreMenuPersonajesTutorialNuevo())
        {
            return;
        }

        bool cambiaPersonajeConMenuAbierto = !alternarMenu
            && personajeInicial != null
            && MenuPersonajes.activeInHierarchy;
        if (!cambiaPersonajeConMenuAbierto)
        {
            CerrarMenusExclusivos();
        }

        CampaignManager.Instance.ActivarLog(0);
        bool estabaAbierto = MenuPersonajes.activeInHierarchy;
        bool abrir = alternarMenu ? !estabaAbierto : true;
        MenuPersonajes.SetActive(abrir);
        if (!abrir)
        {
            menuPersonajesAbiertoPorHover = false;
            personajeMenuPersonajesHover = null;
            EmitirCierreMenuPersonajesTutorial(desdeHotkey);
            return;
        }

        RuntimeAnalytics.TrackDesign("ui", "caravan", "open_characters");

        if (personajeInicial == null && scMenuPersonajes.listaPersonajes != null && scMenuPersonajes.listaPersonajes.Count > 0)
        {
            personajeInicial = scMenuPersonajes.listaPersonajes.Find(p => p != null && !p.Camp_Muerto);
            if (personajeInicial == null)
            {
                personajeInicial = scMenuPersonajes.listaPersonajes[0];
            }
        }

        menuPersonajesAbiertoPorHover = desdeHover;
        personajeMenuPersonajesHover = desdeHover ? personajeInicial : null;
        scMenuPersonajes.PrepararYAbrirMenu(personajeInicial);
        scMenuPersonajes.MostrarLibro(desdeHover);
        if (scMenuPersonajes.itemDesc != null)
        {
            scMenuPersonajes.itemDesc.text = "";
        }

     
       
    }

    private void EmitirCierreMenuPersonajesTutorial(bool desdeHotkey)
    {
        TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignCharacterMenuClosed, MenuPersonajes)
            .Add("menu", "personajes")
            .Add("closedByHotkey", desdeHotkey ? 1 : 0));
    }

    private static bool BloqueaCierreMenuPersonajesTutorialNuevo()
    {
        TutorialDirector tutorial = TutorialDirector.Instance;
        return tutorial != null && tutorial.BlocksCharacterMenuClose;
    }

    private void EmitirCierreMenuMejorasTutorial(bool desdeHotkey)
    {
        TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignUpgradeMenuClosed, MenuMejoras)
            .Add("menu", "mejoras")
            .Add("closedByHotkey", desdeHotkey ? 1 : 0));

        if (desdeHotkey && CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 17)
        {
            CampaignManager.Instance.scTutorialManager.SiguientePaso();
        }
    }

    private void EmitirCierreMenuSequitosTutorial(bool desdeHotkey)
    {
        TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignFollowersMenuClosed, MenuSequitos)
            .Add("menu", "sequitos")
            .Add("closedByHotkey", desdeHotkey ? 1 : 0));
    }

    public void ActualizarMejoras()
    {
        InicializarColoresCostoSiHaceFalta();

        //Antorchas
        costoMejorarAntorchas = CostoObra(ObraAntorchas);
        txtTierMejoraAntorchas.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaAntorchas);
        txtCostoMejoraAntorchas.text = "" + costoMejorarAntorchas + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraAntorchas, costoMejorarAntorchas, colorCostoAntorchasNormal);
        ActualizarDiamantesMejora(AntorchasDiamantes, CampaignManager.Instance.mejoraCaravanaAntorchas);
        btMejoraAntorchas.SetActive(CampaignManager.Instance.mejoraCaravanaAntorchas < MaxTierMejoraCaravana);

        //Alforjas
        costoMejorarAlforjas = CostoObra(ObraAlforjas);
        txtTierMejoraAlforjas.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaAlforjas);
        txtCostoMejoraAlforjas.text = "" + costoMejorarAlforjas + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraAlforjas, costoMejorarAlforjas, colorCostoAlforjasNormal);
        ActualizarDiamantesMejora(AlforjasDiamantes, CampaignManager.Instance.mejoraCaravanaAlforjas);
        btMejoraAlforjas.SetActive(CampaignManager.Instance.mejoraCaravanaAlforjas < MaxTierMejoraCaravana);

        //Tiendas
        costoMejorarTiendas = CostoObra(ObraTiendas);
        txtTierMejoraTiendas.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaTiendas);
        txtCostoMejoraTiendas.text = "" + costoMejorarTiendas + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraTiendas, costoMejorarTiendas, colorCostoTiendasNormal);
        ActualizarDiamantesMejora(TiendasDiamantes, CampaignManager.Instance.mejoraCaravanaTiendas);
        btMejoraTiendas.SetActive(CampaignManager.Instance.mejoraCaravanaTiendas < MaxTierMejoraCaravana);

        //Catalejos
        costoMejorarCatalejos = CostoObra(ObraCatalejos);
        txtTierMejoraCatalejos.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaCatalejos);
        txtCostoMejoraCatalejos.text = "" + costoMejorarCatalejos + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraCatalejos, costoMejorarCatalejos, colorCostoCatalejosNormal);
        ActualizarDiamantesMejora(CatalejosDiamantes, CampaignManager.Instance.mejoraCaravanaCatalejos);
        btMejoraCatalejos.SetActive(CampaignManager.Instance.mejoraCaravanaCatalejos < MaxTierMejoraCaravana);

        //Almacen
        costoMejorarAlmacen = CostoObra(ObraAlmacen);
        txtTierMejoraAlmacen.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaAlmacen);
        txtCostoMejoraAlmacen.text = "" + costoMejorarAlmacen + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraAlmacen, costoMejorarAlmacen, colorCostoAlmacenNormal);
        ActualizarDiamantesMejora(AlmacenDiamantes, CampaignManager.Instance.mejoraCaravanaAlmacen);
        btMejoraAlmacen.SetActive(CampaignManager.Instance.mejoraCaravanaAlmacen < MaxTierMejoraCaravana);
        
        //Defensas
        costoMejorarDefensas = CostoObra(ObraDefensas);
        txtTierMejoraDefensas.text = ObtenerTierRomano(CampaignManager.Instance.mejoraCaravanaDefensas);
        txtCostoMejoraDefensas.text = "" + costoMejorarDefensas + TRADU.i.Traducir(" Materiales");
        ActualizarColorCosto(txtCostoMejoraDefensas, costoMejorarDefensas, colorCostoDefensasNormal);
        ActualizarDiamantesMejora(DefensasDiamantes, CampaignManager.Instance.mejoraCaravanaDefensas);
        btMejoraDefensas.SetActive(CampaignManager.Instance.mejoraCaravanaDefensas < MaxTierMejoraCaravana);

        ActualizarDescripcionesMejoras();
    }


    public void MejorarAntorchas()
    {
       if (EncargarEnLugarDeMejorar(ObraAntorchas)) return;
       if(costoMejorarAntorchas <= CampaignManager.Instance.GetMaterialesActuales() && CampaignManager.Instance.mejoraCaravanaAntorchas < MaxTierMejoraCaravana)
       {
        CampaignManager.Instance.mejoraCaravanaAntorchas += 1;
        CampaignManager.Instance.CambiarMaterialesActuales(-costoMejorarAntorchas);
        RuntimeAnalytics.TrackResourceSink("materials", costoMejorarAntorchas, "caravan_upgrade", "antorchas");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "antorchas");
       }

        ActualizarMejoras();
        CampaignManager.Instance.scAtributosZona.ActualizarLuzNedukazal();
    }
    public void MejorarAlforjas()
    {
       if (EncargarEnLugarDeMejorar(ObraAlforjas)) return;
       if(costoMejorarAlforjas <= CampaignManager.Instance.GetMaterialesActuales() && CampaignManager.Instance.mejoraCaravanaAlforjas < MaxTierMejoraCaravana)
       {
        CampaignManager.Instance.mejoraCaravanaAlforjas += 1;
        CampaignManager.Instance.CambiarMaterialesActuales(-costoMejorarAlforjas);
        RuntimeAnalytics.TrackResourceSink("materials", costoMejorarAlforjas, "caravan_upgrade", "alforjas");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "alforjas");
        TutorialEvents.Emit("ui.mejoraralforjas", gameObject);
       }
       if(CampaignManager.Instance.scTutorialManager.tutorialActivo && CampaignManager.Instance.scTutorialManager.pasoActual == 16)
       {
           CampaignManager.Instance.scTutorialManager.SiguientePaso();
       }

        ActualizarMejoras();

    }

    internal static int PrecioTiendas(CampaignManager cm) =>
        cm.AplicarCostoMejoraCaravanaTraits(CalcularCostoEscaladoDesdeSistemaViejo(cm.mejoraCaravanaTiendas, 69, 104));

    internal static bool IntentarMejorarTiendas(CampaignManager cm, int precio)
    {
        if (!cm || cm.ObraEncargada(ObraTiendas) || cm.ObraEnCurso(ObraTiendas) || cm.mejoraCaravanaTiendas >= MaxTierMejoraCaravana ||
            precio != PrecioTiendas(cm) || precio > cm.GetMaterialesActuales())
            return false;

        cm.mejoraCaravanaTiendas++;
        cm.CambiarMaterialesActuales(-precio);
        RuntimeAnalytics.TrackResourceSink("materials", precio, "caravan_upgrade", "tiendas");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "tiendas");
        return true;
    }

    // Campamento en el camino y asentamientos (pedido de Pablo 2026-12-20): ahí la mejora de tiendas es
    // inmediata, para poder reclutar en el momento. Si había una orden de tiendas sin empezar, se cancela
    // (devuelve lo pagado, si hubo) y la mejora se aplica ya. Solo cancela si después la mejora entra.
    internal static bool MejorarTiendasAlInstante(CampaignManager cm, int precio)
    {
        if (!cm || cm.ObraEnCurso(ObraTiendas) || cm.mejoraCaravanaTiendas >= MaxTierMejoraCaravana || precio != PrecioTiendas(cm))
            return false;
        int disponible = cm.GetMaterialesActuales() + (cm.ObraEncargada(ObraTiendas) ? cm.CostoPagadoObra(ObraTiendas) : 0);
        if (precio > disponible) return false;
        if (cm.ObraEncargada(ObraTiendas)) cm.AlternarObraEncargada(ObraTiendas);
        bool ok = IntentarMejorarTiendas(cm, precio);
        if (cm.scMenuCaravana) cm.scMenuCaravana.ActualizarMejoras();
        return ok;
    }

    public void MejorarTiendas()
    {
        if (EncargarEnLugarDeMejorar(ObraTiendas)) return;
        IntentarMejorarTiendas(CampaignManager.Instance, costoMejorarTiendas);
        ActualizarMejoras();
    }

    public void MejorarCatalejos()
    {
       if (EncargarEnLugarDeMejorar(ObraCatalejos)) return;
       if(costoMejorarCatalejos <= CampaignManager.Instance.GetMaterialesActuales() && CampaignManager.Instance.mejoraCaravanaCatalejos < MaxTierMejoraCaravana)
       {
        CampaignManager.Instance.mejoraCaravanaCatalejos += 1;
        CampaignManager.Instance.CambiarMaterialesActuales(-costoMejorarCatalejos);
        if (CampaignManager.Instance.scMapaManager != null)
        {
            CampaignManager.Instance.scMapaManager.RefrescarVisibilidadExploracion();
        }
        RuntimeAnalytics.TrackResourceSink("materials", costoMejorarCatalejos, "caravan_upgrade", "catalejos");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "catalejos");
       }

        ActualizarMejoras();

    }

    public void MejorarAlmacen()
    {
       if (EncargarEnLugarDeMejorar(ObraAlmacen)) return;
       if(costoMejorarAlmacen <= CampaignManager.Instance.GetMaterialesActuales() && CampaignManager.Instance.mejoraCaravanaAlmacen < MaxTierMejoraCaravana)
       {
        CampaignManager.Instance.mejoraCaravanaAlmacen += 1;
        CampaignManager.Instance.CambiarMaterialesActuales(-costoMejorarAlmacen);
        RuntimeAnalytics.TrackResourceSink("materials", costoMejorarAlmacen, "caravan_upgrade", "almacen");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "almacen");
       }

        ActualizarMejoras();

    }

    public void MejorarDefensas()
    {
       if (EncargarEnLugarDeMejorar(ObraDefensas)) return;
       if(costoMejorarDefensas <= CampaignManager.Instance.GetMaterialesActuales() && CampaignManager.Instance.mejoraCaravanaDefensas < MaxTierMejoraCaravana)
       {
        CampaignManager.Instance.mejoraCaravanaDefensas += 1;
        CampaignManager.Instance.CambiarMaterialesActuales(-costoMejorarDefensas);
        RuntimeAnalytics.TrackResourceSink("materials", costoMejorarDefensas, "caravan_upgrade", "defensas");
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", "defensas");
       }

        ActualizarMejoras();

    }

    private string ObtenerDescripcionAntorchasEs(int tier, bool mostrarIncremento)
    {
        int visionActual = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier) * 10f);
        int visionSiguiente = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier + 1) * 10f);
        return "Antorchas de Caravana:\n"
            + "De noche, si están prendidas, aumentan el rango de visión de la caravana por "
            + visionActual + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + ".\n"
            + "Además aumentan las chances de encontrar items tras una batalla.\n"
            + "Cada Material las mantiene encendidas " + FormatearHorasAntorchas(tier)
            + ObtenerIncrementoHorasAntorchas(mostrarIncremento, tier) + " de noche.";
    }

    private string ObtenerDescripcionAntorchasEn(int tier, bool mostrarIncremento)
    {
        int visionActual = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier) * 10f);
        int visionSiguiente = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier + 1) * 10f);
        return "Caravan Torches:\n"
            + "At night, when lit, they increase the caravan's Vision Range by "
            + visionActual + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + ".\n"
            + "They also increase the chance to find items after a battle.\n"
            + "Each Material keeps them lit for " + FormatearHorasAntorchas(tier)
            + ObtenerIncrementoHorasAntorchas(mostrarIncremento, tier) + " at night.";
    }

    private string ObtenerDescripcionAntorchasPt(int tier, bool mostrarIncremento)
    {
        int visionActual = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier) * 10f);
        int visionSiguiente = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier + 1) * 10f);
        return "Tochas da Caravana:\n"
            + "À noite, quando acesas, aumentam o Alcance de Visão da caravana em "
            + visionActual + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + ".\n"
            + "Além disso, aumentam as chances de encontrar itens após uma batalha.\n"
            + "Cada Material as mantém acesas por " + FormatearHorasAntorchas(tier)
            + ObtenerIncrementoHorasAntorchas(mostrarIncremento, tier) + " à noite.";
    }

    private string ObtenerDescripcionAntorchasZh(int tier, bool mostrarIncremento)
    {
        int visionActual = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier) * 10f);
        int visionSiguiente = Mathf.RoundToInt(ObtenerAlcanceVisionAntorchas(tier + 1) * 10f);
        return "车队火把：\n"
            + "夜间点燃时，可将车队的视野范围提升 "
            + visionActual + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + "。\n"
            + "此外还能提高战斗结束后获得物品的几率。\n"
            + "每份材料可让火把在夜间燃烧 " + FormatearHorasAntorchas(tier)
            + ObtenerIncrementoHorasAntorchas(mostrarIncremento, tier) + "。";
    }

    // Rinde de las Antorchas por nivel (MejorasCaravanaBalance): 2 h en el I, +0,5 h por nivel.
    private static string FormatearHorasAntorchas(int tier)
    {
        float horas = MejorasCaravanaBalance.HorasPorMaterialAntorchas(Mathf.Clamp(tier, 1, MaxTierMejoraCaravana));
        return horas.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " h";
    }

    private string ObtenerIncrementoHorasAntorchas(bool mostrar, int tier)
    {
        if (!mostrar || tier >= MaxTierMejoraCaravana) return string.Empty;
        return " <color=" + ColorIncrementoMejora + ">(+" + MejorasCaravanaBalance.HorasPorMaterialAntorchasPorNivel.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " h)</color>";
    }

    private float ObtenerAlcanceVisionAntorchas(int tier)
    {
        float[] alcances = { 1.5f, 1.9f, 2.5f, 2.9f, 3.5f };
        int indice = Mathf.Clamp(tier - 1, 0, alcances.Length - 1);
        return Mathf.Max(1.5f, alcances[indice] * 0.90f);
    }

    private string ObtenerDescripcionAlforjasEs(int tier, bool mostrarIncremento)
    {
        int bonusActual = ObtenerBonusCargaPorBueyAlforjas(tier);
        int bonusSiguiente = ObtenerBonusCargaPorBueyAlforjas(tier + 1);
        return "Alforjas:\n"
            + "Agregan +" + bonusActual + ObtenerIncrementoPreview(mostrarIncremento, tier, bonusActual, bonusSiguiente)
            + " de capacidad de carga a los bueyes que llevan los suministros de la caravana.\n"
            + "También suman +" + ObtenerBonusItemsAlforjas(tier) + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusItemsAlforjas(tier), ObtenerBonusItemsAlforjas(tier + 1))
            + " espacios de inventario (base " + Equipo.CapacidadBaseInventario + ").";
    }

    private string ObtenerDescripcionAlforjasEn(int tier, bool mostrarIncremento)
    {
        int bonusActual = ObtenerBonusCargaPorBueyAlforjas(tier);
        int bonusSiguiente = ObtenerBonusCargaPorBueyAlforjas(tier + 1);
        return "Saddlebags:\n"
            + "Add +" + bonusActual + ObtenerIncrementoPreview(mostrarIncremento, tier, bonusActual, bonusSiguiente)
            + " carrying capacity to the oxen that haul the caravan supplies.\n"
            + "They also add +" + ObtenerBonusItemsAlforjas(tier) + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusItemsAlforjas(tier), ObtenerBonusItemsAlforjas(tier + 1))
            + " inventory slots (base " + Equipo.CapacidadBaseInventario + ").";
    }

    private string ObtenerDescripcionAlforjasPt(int tier, bool mostrarIncremento)
    {
        int bonusActual = ObtenerBonusCargaPorBueyAlforjas(tier);
        int bonusSiguiente = ObtenerBonusCargaPorBueyAlforjas(tier + 1);
        return "Alforjes:\n"
            + "Adicionam +" + bonusActual + ObtenerIncrementoPreview(mostrarIncremento, tier, bonusActual, bonusSiguiente)
            + " de capacidade de carga aos bois que levam os suprimentos da caravana.\n"
            + "Também adicionam +" + ObtenerBonusItemsAlforjas(tier) + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusItemsAlforjas(tier), ObtenerBonusItemsAlforjas(tier + 1))
            + " espaços de inventário (base " + Equipo.CapacidadBaseInventario + ").";
    }

    private string ObtenerDescripcionAlforjasZh(int tier, bool mostrarIncremento)
    {
        int bonusActual = ObtenerBonusCargaPorBueyAlforjas(tier);
        int bonusSiguiente = ObtenerBonusCargaPorBueyAlforjas(tier + 1);
        return "鞍袋：\n"
            + "为运送车队补给的牛群增加 +" + bonusActual + ObtenerIncrementoPreview(mostrarIncremento, tier, bonusActual, bonusSiguiente)
            + " 负重能力。\n"
            + "同时增加 +" + ObtenerBonusItemsAlforjas(tier) + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusItemsAlforjas(tier), ObtenerBonusItemsAlforjas(tier + 1))
            + " 个物品栏格位（基础 " + Equipo.CapacidadBaseInventario + "）。";
    }

    private string ObtenerDescripcionTiendasEs(int tier, bool mostrarIncremento)
    {
        int capacidadActual = Mathf.Max(0, tier - 1);
        int capacidadSiguiente = Mathf.Max(0, tier);
        int miliciaActual = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier);
        int miliciaSiguiente = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier + 1);
        return "Tiendas:\n"
            + "Las tiendas proporcionan refugio a la caravana.\n"
            + "Aumenta en +" + capacidadActual + ObtenerIncrementoPreview(mostrarIncremento, tier, capacidadActual, capacidadSiguiente)
            + " la capacidad de Personajes.\n"
            + "Capacidad de Milicianos: " + miliciaActual + ObtenerIncrementoPreview(mostrarIncremento, tier, miliciaActual, miliciaSiguiente) + ".\n"
            + "Las Heridas Leves y Graves sanan " + ObtenerBonusHeridasTiendas(tier) + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusHeridasTiendas(tier), ObtenerBonusHeridasTiendas(tier + 1), "%") + " más rápido.";
    }

    private string ObtenerDescripcionTiendasEn(int tier, bool mostrarIncremento)
    {
        int capacidadActual = Mathf.Max(0, tier - 1);
        int capacidadSiguiente = Mathf.Max(0, tier);
        int miliciaActual = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier);
        int miliciaSiguiente = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier + 1);
        return "Tents:\n"
            + "Provide shelter for the caravan.\n"
            + "Increases character capacity by +" + capacidadActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, capacidadActual, capacidadSiguiente) + ".\n"
            + "Militia capacity: " + miliciaActual + ObtenerIncrementoPreview(mostrarIncremento, tier, miliciaActual, miliciaSiguiente) + ".\n"
            + "Light and Severe Wounds heal " + ObtenerBonusHeridasTiendas(tier) + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusHeridasTiendas(tier), ObtenerBonusHeridasTiendas(tier + 1), "%") + " faster.";
    }

    private string ObtenerDescripcionTiendasPt(int tier, bool mostrarIncremento)
    {
        int capacidadActual = Mathf.Max(0, tier - 1);
        int capacidadSiguiente = Mathf.Max(0, tier);
        int miliciaActual = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier);
        int miliciaSiguiente = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier + 1);
        return "Tendas:\n"
            + "As tendas oferecem abrigo à caravana.\n"
            + "Aumentam em +" + capacidadActual + ObtenerIncrementoPreview(mostrarIncremento, tier, capacidadActual, capacidadSiguiente)
            + " a capacidade de Personagens.\n"
            + "Capacidade de Milicianos: " + miliciaActual + ObtenerIncrementoPreview(mostrarIncremento, tier, miliciaActual, miliciaSiguiente) + ".\n"
            + "Ferimentos Leves e Graves saram " + ObtenerBonusHeridasTiendas(tier) + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusHeridasTiendas(tier), ObtenerBonusHeridasTiendas(tier + 1), "%") + " mais rápido.";
    }

    private string ObtenerDescripcionTiendasZh(int tier, bool mostrarIncremento)
    {
        int capacidadActual = Mathf.Max(0, tier - 1);
        int capacidadSiguiente = Mathf.Max(0, tier);
        int miliciaActual = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier);
        int miliciaSiguiente = MiliciaBalance.ObtenerCapacidadPorNivelTiendas(tier + 1);
        return "帐篷：\n"
            + "为车队提供庇护之所。\n"
            + "将角色容量提升 +" + capacidadActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, capacidadActual, capacidadSiguiente) + "。\n"
            + "民兵容量：" + miliciaActual + ObtenerIncrementoPreview(mostrarIncremento, tier, miliciaActual, miliciaSiguiente) + "。\n"
            + "轻伤与重伤的痊愈速度提升 " + ObtenerBonusHeridasTiendas(tier) + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, ObtenerBonusHeridasTiendas(tier), ObtenerBonusHeridasTiendas(tier + 1), "%") + "。";
    }

    private string ObtenerDescripcionCatalejosEs(int tier, bool mostrarIncremento)
    {
        int visionActual = ObtenerBonusVisionCatalejos(tier) * 10;
        int visionSiguiente = ObtenerBonusVisionCatalejos(tier + 1) * 10;
        return "Catalejos:\n"
            + "Disipan la niebla y aumentan en +" + visionActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + " el Rango de Visión de la caravana.";
    }

    private string ObtenerDescripcionCatalejosEn(int tier, bool mostrarIncremento)
    {
        int visionActual = ObtenerBonusVisionCatalejos(tier) * 10;
        int visionSiguiente = ObtenerBonusVisionCatalejos(tier + 1) * 10;
        return "Spyglasses:\n"
            + "Dispel the fog and increase the caravan's Vision Range by +" + visionActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + ".";
    }

    private string ObtenerDescripcionCatalejosPt(int tier, bool mostrarIncremento)
    {
        int visionActual = ObtenerBonusVisionCatalejos(tier) * 10;
        int visionSiguiente = ObtenerBonusVisionCatalejos(tier + 1) * 10;
        return "Lunetas:\n"
            + "Dissipam a névoa e aumentam em +" + visionActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + " o Alcance de Visão da caravana.";
    }

    private string ObtenerDescripcionCatalejosZh(int tier, bool mostrarIncremento)
    {
        int visionActual = ObtenerBonusVisionCatalejos(tier) * 10;
        int visionSiguiente = ObtenerBonusVisionCatalejos(tier + 1) * 10;
        return "望远镜：\n"
            + "驱散迷雾，将车队的视野范围提升 +" + visionActual
            + ObtenerIncrementoPreview(mostrarIncremento, tier, visionActual, visionSiguiente) + "。";
    }

    private string ObtenerDescripcionAlmacenEs(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionConsumoAlmacen(tier);
        int reduccionSiguiente = ObtenerReduccionConsumoAlmacen(tier + 1);
        int recoleccionActual = ObtenerBonusRecoleccionAlmacen(tier);
        int recoleccionSiguiente = ObtenerBonusRecoleccionAlmacen(tier + 1);
        return "Despensa:\n"
            + "La despensa de la caravana. La ración diaria consume " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%") + " menos Suministros.\n"
            + "La Recolección de Suministros del descanso rinde +" + recoleccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, recoleccionActual, recoleccionSiguiente, "%") + ".";
    }

    private string ObtenerDescripcionAlmacenEn(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionConsumoAlmacen(tier);
        int reduccionSiguiente = ObtenerReduccionConsumoAlmacen(tier + 1);
        int recoleccionActual = ObtenerBonusRecoleccionAlmacen(tier);
        int recoleccionSiguiente = ObtenerBonusRecoleccionAlmacen(tier + 1);
        return "Pantry:\n"
            + "The caravan's larder. The daily ration uses " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%") + " fewer Supplies.\n"
            + "Supply Gathering during rests yields +" + recoleccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, recoleccionActual, recoleccionSiguiente, "%") + ".";
    }

    private string ObtenerDescripcionAlmacenPt(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionConsumoAlmacen(tier);
        int reduccionSiguiente = ObtenerReduccionConsumoAlmacen(tier + 1);
        int recoleccionActual = ObtenerBonusRecoleccionAlmacen(tier);
        int recoleccionSiguiente = ObtenerBonusRecoleccionAlmacen(tier + 1);
        return "Despensa:\n"
            + "A despensa da caravana. A ração diária consome " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%") + " menos Suprimentos.\n"
            + "A Coleta de Suprimentos do descanso rende +" + recoleccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, recoleccionActual, recoleccionSiguiente, "%") + ".";
    }

    private string ObtenerDescripcionAlmacenZh(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionConsumoAlmacen(tier);
        int reduccionSiguiente = ObtenerReduccionConsumoAlmacen(tier + 1);
        int recoleccionActual = ObtenerBonusRecoleccionAlmacen(tier);
        int recoleccionSiguiente = ObtenerBonusRecoleccionAlmacen(tier + 1);
        return "储粮室：\n"
            + "车队的粮仓。每日口粮消耗的补给减少 " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%") + "。\n"
            + "休整时的补给采集收益 +" + recoleccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, recoleccionActual, recoleccionSiguiente, "%") + "。";
    }

    private string ObtenerExplicacionVistaLejanaEs(int tierCatalejos)
    {
        return "<u>Rango de Visión:</u>\n"
            + "Determina cuántos nodos y caminos hacia adelante quedan dentro del claro de la niebla. Permite planear mejor y prever cómo se va conformando el mapa."
            + ObtenerFactoresVistaLejanaEs(tierCatalejos);
    }

    private string ObtenerExplicacionVistaLejanaEn(int tierCatalejos)
    {
        return "<u>Vision Range:</u>\n"
            + "Determines how many nodes and roads ahead remain inside the clearing in the fog. It helps you plan ahead and predict how the map will unfold."
            + ObtenerFactoresVistaLejanaEn(tierCatalejos);
    }

    private string ObtenerExplicacionVistaLejanaPt(int tierCatalejos)
    {
        return "<u>Alcance de Visão:</u>\n"
            + "Determina quantos nós e caminhos à frente ficam dentro da clareira na névoa. Permite planejar melhor e prever como o mapa vai se formando."
            + ObtenerFactoresVistaLejanaPt(tierCatalejos);
    }

    private string ObtenerExplicacionVistaLejanaZh(int tierCatalejos)
    {
        return "<u>视野范围：</u>\n"
            + "决定前方有多少节点和道路处于迷雾外的可视范围内，有助于提前规划并预判地图的走向。"
            + ObtenerFactoresVistaLejanaZh(tierCatalejos);
    }

    private string ObtenerExplicacionExploracionPasivaEs(int tierCatalejos)
    {
        return "<u>Exploración Pasiva:</u>\n"
            + "Al descansar o al llegar a un nodo nuevo, la caravana realizará una tirada de Exploración que, de tener éxito, permitirá revelar los tipos de nodos adyacentes y a veces también los que estén más adelante."
            + ObtenerFactoresExploracionPasivaEs(tierCatalejos);
    }

    private string ObtenerExplicacionExploracionPasivaEn(int tierCatalejos)
    {
        return "<u>Passive Exploration:</u>\n"
            + "When resting or arriving at a new node, the caravan makes an Exploration roll. On success, it reveals the types of adjacent nodes and sometimes nodes farther ahead."
            + ObtenerFactoresExploracionPasivaEn(tierCatalejos);
    }

    private string ObtenerExplicacionExploracionPasivaPt(int tierCatalejos)
    {
        return "<u>Exploração Passiva:</u>\n"
            + "Ao descansar ou chegar a um novo nó, a caravana fará uma rolagem de Exploração. Em caso de sucesso, ela revela os tipos dos nós adjacentes e às vezes também os que estiverem mais à frente."
            + ObtenerFactoresExploracionPasivaPt(tierCatalejos);
    }

    private string ObtenerExplicacionExploracionPasivaZh(int tierCatalejos)
    {
        return "<u>被动探索：</u>\n"
            + "休整或抵达新节点时，车队会进行一次探索检定；若成功，将揭示相邻节点的类型，有时还能揭示更远处的节点。"
            + ObtenerFactoresExploracionPasivaZh(tierCatalejos);
    }

    private string ObtenerFactoresVistaLejanaEs(int tierCatalejos)
    {
        return ObtenerResumenFactoresVistaLejana(
            "Valor actual",
            "Clima",
            ObtenerNombreClimaVisionEs(),
            "Noche",
            "Antorchas encendidas",
            "Antorchas apagadas",
            tierCatalejos);
    }

    private string ObtenerFactoresVistaLejanaEn(int tierCatalejos)
    {
        return ObtenerResumenFactoresVistaLejana(
            "Current value",
            "Weather",
            ObtenerNombreClimaVisionEn(),
            "Night",
            "Torches lit",
            "Torches extinguished",
            tierCatalejos);
    }

    private string ObtenerFactoresVistaLejanaPt(int tierCatalejos)
    {
        return ObtenerResumenFactoresVistaLejana(
            "Valor atual",
            "Clima",
            ObtenerNombreClimaVisionPt(),
            "Noite",
            "Tochas acesas",
            "Tochas apagadas",
            tierCatalejos);
    }

    private string ObtenerFactoresVistaLejanaZh(int tierCatalejos)
    {
        return ObtenerResumenFactoresVistaLejana(
            "当前数值",
            "天气",
            ObtenerNombreClimaVisionZh(),
            "夜晚",
            "火把已点燃",
            "火把已熄灭",
            tierCatalejos);
    }

    private string ObtenerResumenFactoresVistaLejana(
        string etiquetaActual,
        string etiquetaClima,
        string nombreClima,
        string etiquetaNoche,
        string antorchasEncendidas,
        string antorchasApagadas,
        int tierCatalejos)
    {
        CampaignManager cm = CampaignManager.Instance;
        int baseVision = cm != null ? cm.ObtenerDistanciaVisionBase() : 2;
        int bonusVisionCatalejos = cm != null ? cm.ObtenerBonusDistanciaVisionCatalejos() : ObtenerBonusVisionCatalejos(tierCatalejos);
        int penalizacionVisionClima = cm != null ? cm.ObtenerPenalizacionClimaVision() : 0;
        int minimoVision = cm != null ? cm.ObtenerDistanciaVisionMinima() : 1;
        float visionActual = cm != null
            ? cm.ObtenerAlcanceVisionEnPasos()
            : (Mathf.Max(minimoVision, baseVision + bonusVisionCatalejos) + 0.25f) * 1.10f;

        List<string> lineas = new List<string>
        {
            etiquetaActual + ": " + (visionActual * 10f).ToString("0.###")
        };

        if (penalizacionVisionClima != 0)
        {
            lineas.Add(etiquetaClima + " (" + nombreClima + "): " + FormatearModificadorPorcentaje(-penalizacionVisionClima));
        }

        if (cm != null && cm.EsNocheActual())
        {
            lineas.Add(etiquetaNoche + " (" + (cm.AntorchasEncendidas ? antorchasEncendidas : antorchasApagadas) + ")");
        }

        return ObtenerTextoFactoresGris(lineas);
    }

    private string ObtenerFactoresExploracionPasivaEs(int tierCatalejos)
    {
        return ObtenerResumenFactoresExploracionPasiva(
            "Valor actual",
            "Región",
            "Clima",
            ObtenerNombreClimaVisionEs(),
            "Presagio",
            "Noche",
            tierCatalejos);
    }

    private string ObtenerFactoresExploracionPasivaEn(int tierCatalejos)
    {
        return ObtenerResumenFactoresExploracionPasiva(
            "Current value",
            "Region",
            "Weather",
            ObtenerNombreClimaVisionEn(),
            "Omen",
            "Night",
            tierCatalejos);
    }

    private string ObtenerFactoresExploracionPasivaPt(int tierCatalejos)
    {
        return ObtenerResumenFactoresExploracionPasiva(
            "Valor atual",
            "Região",
            "Clima",
            ObtenerNombreClimaVisionPt(),
            "Presságio",
            "Noite",
            tierCatalejos);
    }

    private string ObtenerFactoresExploracionPasivaZh(int tierCatalejos)
    {
        return ObtenerResumenFactoresExploracionPasiva(
            "当前数值",
            "地区",
            "天气",
            ObtenerNombreClimaVisionZh(),
            "预兆",
            "夜晚",
            tierCatalejos);
    }

    private string ObtenerResumenFactoresExploracionPasiva(
        string etiquetaActual,
        string etiquetaZona,
        string etiquetaClima,
        string nombreClima,
        string etiquetaPresagio,
        string etiquetaNoche,
        int tierCatalejos)
    {
        CampaignManager cm = CampaignManager.Instance;
        int chancePasiva = cm != null ? cm.ObtenerChanceExploracionPasiva() : 55;
        int modZona = cm != null && cm.scAtributosZona != null ? cm.scAtributosZona.modChanceExploracion : 0;
        int modClimaExploracion = cm != null && cm.intTipoClima == 5 ? -10 : 0;
        int modPresagio = cm != null && cm.TienePresagioActivo(PresagioCatalog.ZonaDesconocida) ? -10 : 0;
        int modNoche = cm != null && cm.EsNocheActual() ? -15 : 0;

        List<string> lineas = new List<string>
        {
            etiquetaActual + ": " + chancePasiva + "%"
        };

        if (modZona != 0)
        {
            lineas.Add(etiquetaZona + ": " + FormatearModificadorPorcentaje(modZona));
        }

        if (modClimaExploracion != 0)
        {
            lineas.Add(etiquetaClima + " (" + nombreClima + "): " + FormatearModificadorPorcentaje(modClimaExploracion));
        }

        if (modPresagio != 0)
        {
            lineas.Add(etiquetaPresagio + " (" + PresagioCatalog.ObtenerNombreLocalizado(PresagioCatalog.ZonaDesconocida) + "): "
                + FormatearModificadorPorcentaje(modPresagio));
        }

        if (modNoche != 0)
        {
            lineas.Add(etiquetaNoche + ": " + FormatearModificadorPorcentaje(modNoche));
        }

        return ObtenerTextoFactoresGris(lineas);
    }

    private string ObtenerTextoFactoresGris(List<string> lineas)
    {
        return "\n\n<color=" + ColorTextoFactoresExploracion + ">" + string.Join("\n", lineas) + "</color>";
    }

    private string FormatearModificadorEntero(int valor)
    {
        if (valor > 0)
        {
            return "+" + valor;
        }

        return valor.ToString();
    }

    private string FormatearModificadorPorcentaje(int valor)
    {
        return FormatearModificadorEntero(valor) + "%";
    }

    private string ObtenerNombreClimaVisionEs()
    {
        if (CampaignManager.Instance == null)
        {
            return "Desconocido";
        }

        switch (CampaignManager.Instance.intTipoClima)
        {
            case 1: return "Soleado";
            case 2: return "Ola de Calor";
            case 3: return "Lluvia";
            case 4: return "Nieve";
            case 5: return "Niebla";
            case 6: return "Almas Danzantes";
            case 7: return "Aurora Boreal";
            case 8: return "Nedukazal a oscuras";
            case 9: return "Masacre de Nedukazal";
            case 10: return "Tormenta de Nieve";
            default: return "Desconocido";
        }
    }

    private string ObtenerNombreClimaVisionEn()
    {
        if (CampaignManager.Instance == null)
        {
            return "Unknown";
        }

        switch (CampaignManager.Instance.intTipoClima)
        {
            case 1: return "Sunny";
            case 2: return "Heat Wave";
            case 3: return "Rain";
            case 4: return "Snow";
            case 5: return "Fog";
            case 6: return "Dancing Souls";
            case 7: return "Aurora Borealis";
            case 8: return "Nedukazal in Darkness";
            case 9: return "Nedukazal Massacre";
            case 10: return "Snowstorm";
            default: return "Unknown";
        }
    }

    private string ObtenerNombreClimaVisionPt()
    {
        if (CampaignManager.Instance == null)
        {
            return "Desconhecido";
        }

        switch (CampaignManager.Instance.intTipoClima)
        {
            case 1: return "Ensolarado";
            case 2: return "Onda de Calor";
            case 3: return "Chuva";
            case 4: return "Neve";
            case 5: return "Névoa";
            case 6: return "Almas Dançantes";
            case 7: return "Aurora Boreal";
            case 8: return "Nedukazal na escuridão";
            case 9: return "Massacre de Nedukazal";
            case 10: return "Tempestade de Neve";
            default: return "Desconhecido";
        }
    }

    private string ObtenerNombreClimaVisionZh()
    {
        if (CampaignManager.Instance == null)
        {
            return "未知";
        }

        switch (CampaignManager.Instance.intTipoClima)
        {
            case 1: return "晴天";
            case 2: return "热浪";
            case 3: return "降雨";
            case 4: return "降雪";
            case 5: return "迷雾";
            case 6: return "起舞的亡魂";
            case 7: return "极光";
            case 8: return "内杜卡赞的黑暗";
            case 9: return "内杜卡赞的屠杀";
            case 10: return "暴风雪";
            default: return "未知";
        }
    }

    // Equipo de la Milicia por nivel de Defensas (valores totales, centralizados en MiliciaBalance).
    private string ObtenerLineaEquipoMilicia(int tier, bool mostrarIncremento, string titulo, string vida, string ataque, string danio)
    {
        BonificacionMilicia actual = MiliciaBalance.ObtenerBonificacionDefensas(tier);
        BonificacionMilicia siguiente = MiliciaBalance.ObtenerBonificacionDefensas(Mathf.Min(tier + 1, MaxTierMejoraCaravana));
        return titulo
            + "+" + actual.vidaMaxima + ObtenerIncrementoPreview(mostrarIncremento, tier, actual.vidaMaxima, siguiente.vidaMaxima) + " " + vida + ", "
            + "+" + actual.ataque + ObtenerIncrementoPreview(mostrarIncremento, tier, actual.ataque, siguiente.ataque) + " " + ataque + ", "
            + "+" + actual.danioPorcentaje + "%" + ObtenerIncrementoPreview(mostrarIncremento, tier, actual.danioPorcentaje, siguiente.danioPorcentaje, "%") + " " + danio + ".";
    }

    private string ObtenerDescripcionDefensasEs(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionPerdidaSequitoDefensas(tier);
        int reduccionSiguiente = ObtenerReduccionPerdidaSequitoDefensas(tier + 1);
        return "Defensas:\n"
            + "Agrega trampas y barricadas a los combates de ataques directos a la caravana.\n"
            + "Además reduce " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%")
            + " las chances de perder un séquito tras una derrota.\n"
            + ObtenerLineaEquipoMilicia(tier, mostrarIncremento, "Equipo de la Milicia: ", "Vida", "Ataque", "Daño");
    }

    private string ObtenerDescripcionDefensasEn(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionPerdidaSequitoDefensas(tier);
        int reduccionSiguiente = ObtenerReduccionPerdidaSequitoDefensas(tier + 1);
        return "Defenses:\n"
            + "Adds traps and barricades to direct caravan defense battles.\n"
            + "Also reduces the chance to lose a Retinue after a defeat by " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%") + ".\n"
            + ObtenerLineaEquipoMilicia(tier, mostrarIncremento, "Militia gear: ", "Health", "Attack", "Damage");
    }

    private string ObtenerDescripcionDefensasPt(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionPerdidaSequitoDefensas(tier);
        int reduccionSiguiente = ObtenerReduccionPerdidaSequitoDefensas(tier + 1);
        return "Defesas:\n"
            + "Adiciona armadilhas e barricadas aos combates de ataques diretos à caravana.\n"
            + "Além disso, reduz em " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%")
            + " as chances de perder um séquito após uma derrota.\n"
            + ObtenerLineaEquipoMilicia(tier, mostrarIncremento, "Equipamento da Milícia: ", "Vida", "Ataque", "Dano");
    }

    private string ObtenerDescripcionDefensasZh(int tier, bool mostrarIncremento)
    {
        int reduccionActual = ObtenerReduccionPerdidaSequitoDefensas(tier);
        int reduccionSiguiente = ObtenerReduccionPerdidaSequitoDefensas(tier + 1);
        return "防御工事：\n"
            + "为车队遭受直接袭击的战斗添加陷阱和路障。\n"
            + "此外还能将战败后失去随行队伍的几率降低 " + reduccionActual + "%"
            + ObtenerIncrementoPreview(mostrarIncremento, tier, reduccionActual, reduccionSiguiente, "%")
            + "。\n"
            + ObtenerLineaEquipoMilicia(tier, mostrarIncremento, "民兵装备：", "生命", "攻击", "伤害");
    }
}
