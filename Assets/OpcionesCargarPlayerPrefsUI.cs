using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class OpcionesCargarPlayerPrefsUI : MonoBehaviour
{
    private const string PrefPostFx = "gfx_postfx_enabled";
    private const string PrefAA = "gfx_aa_enabled";
    private const string PrefBloom = "gfx_bloom_enabled";
    private const string PrefDoF = "gfx_dof_enabled";
    private const string PrefVsync = "gfx_vsync";
    private const string PrefFpsLimit = "gfx_fps_limit";
    private const string PrefBrightness = "gfx_brightness";
    private const string EscenaMenuPrincipal = "ES-MenuPrincipal";
    private const float DefaultBrightness = 0.65f;
    private const float AudioSfxOffsetY = -60.7f;
    private const float AudioDesplazamientoMaestro = 30f; // cuanto bajan musica y efectos al agregar el volumen general arriba
    private const float FpsLimitOffsetY = -85f;
    private const float EscalaTextoSliderOffsetY = -80f;
    private const float EscalaTextoSeparacionEtiquetaY = -19f;
    private const float BanterEtiquetaOffsetY = -85f;
    private const float BanterToggleOffsetY = 20f;

    public Slider volMusicaSlider;
    [NonSerialized] private Slider volSfxSlider;
    [NonSerialized] private Slider volMaestroSlider;
    private TextMeshProUGUI etiquetaVolMaestro;
    public AudioSource musicaFondo;
    private TextMeshProUGUI etiquetaVolMusica;
    private TextMeshProUGUI etiquetaVolSfx;

    public int nIdioma;
    public Toggle EspaniolToggle;

    public Toggle EnglishToggle;
    public Toggle PortuguesToggle;
    public Toggle chinoSimplificadoToggle;
    public TextMeshProUGUI restartRequiredText;

    bool musicInBackground = true;
    public Toggle musicInBackgroundToggle;

    public GameObject PanelAudio;
    public GameObject PanelGraficos;
    public GameObject PanelControles;
    public GameObject PanelGameplay;
    public GameObject PanelIdioma;

    public TMP_Dropdown resolucionDropdown;
    public TMP_Dropdown graficosDropdown;
    public TMP_Dropdown dificultadDropdown;

    private List<Resolution> resolucionesSoportadas = new List<Resolution>();
    private int resolucionActualIndex = 0;
    // Lo que muestran los controles de resolucion / pantalla completa. La pantalla solo se toca si el jugador los cambia.
    private int resolucionIndiceMostrado = -1;
    private bool pantallaCompletaMostrada;

    public Toggle fullscreenToggle;
    public Toggle modorapidoToggle;
    public Toggle tipsToggle;
    [NonSerialized] private Slider escalaTextoSlider;
    private TextMeshProUGUI etiquetaEscalaTexto;
    [NonSerialized] private Toggle banterToggle;
    private TextMeshProUGUI etiquetaBanter;

    [Header("Visual Quality")]
    public Toggle postFxToggle;
    public Toggle aaToggle;
    public Toggle bloomToggle;
    public Toggle dofToggle;
    public Toggle vSyncToggle;
    public TMP_Dropdown fpsLimitDropdown;
    private TextMeshProUGUI fpsLimitLabel;

    [Header("Brillo")]
    public Slider brilloSlider;
    public TextMeshProUGUI brilloLabel;

    [NonSerialized] private GraphicsOptionsPanel panelGraficosAvanzado;
    [NonSerialized] private HotkeysPanelUI panelTeclas;
    [NonSerialized] private AccessibilityPanelUI panelAccesibilidad;
    [NonSerialized] private Button botonAccesibilidad;
    private TextMeshProUGUI textoBotonAccesibilidad;
    [NonSerialized] private GameplayOptionsPanel panelJuego;
    [NonSerialized] private SaveSlotsPanelUI panelPartidas;
    [NonSerialized] private Button botonPartidas;
    private TextMeshProUGUI textoBotonPartidas;
    private MargenAscua margen;
    internal SaveSlotsPanelUI PartidasMargen => panelPartidas;


    internal static int SonidoSegundoPlanoPorDefecto => PlataformaRuntime.EsSteamDeck ? 0 : 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AplicarSonidoSegundoPlanoAlIniciar()
    {
        Application.runInBackground = PlayerPrefs.GetInt("Background_Sound", SonidoSegundoPlanoPorDefecto) == 1;
    }

    void Start()
    {
        InicializarCalibracionVisualPorDefecto();
        AsegurarControlesAudioSfx();
        AsegurarDropdownLimitadorFPS();
        ConfigurarToggleAyudas();
        AsegurarSliderEscalaTexto();
        AsegurarToggleBanter();
        AsegurarPanelGraficos();
        AsegurarPanelTeclas();
        AsegurarPanelPartidas();
        AsegurarPanelAccesibilidad();
        AsegurarPanelJuego();

        LlenarDropdownResoluciones();
        AplicarEfectosEnUI();

    }
    // Cuantas ventanas de Opciones hay abiertas: con alguna abierta, LB / RB cambian de pestaña y no hacen otra cosa.
    private static int opcionesAbiertas;
    public static bool HayAbierta => opcionesAbiertas > 0;
    private bool insigniasPestanas;

    void OnDisable()
    {
        opcionesAbiertas = Mathf.Max(0, opcionesAbiertas - 1);
    }

    // Con mando: LB / RB recorren las pestañas en el orden en que se ven.
    private void Update()
    {
        if (margen != null && margen.isActiveAndEnabled) return;
        if (!EntradaMando.HayMando) { return; }

        if (!insigniasPestanas) { ColocarInsigniasPestanas(); }

        int delta = EntradaMando.PaginaAnteriorDown() ? -1 : (EntradaMando.PaginaSiguienteDown() ? 1 : 0);
        if (delta == 0) { return; }

        List<Button> pestanas = ObtenerPestanasVisibles();
        if (pestanas.Count < 2) { return; }

        int actual = pestanas.FindIndex(EsPestanaActiva);
        int siguiente = actual < 0 ? 0 : (actual + delta + pestanas.Count) % pestanas.Count;
        pestanas[siguiente].onClick.Invoke();
    }

    private List<Button> ObtenerPestanasVisibles()
    {
        List<Button> pestanas = new List<Button>();
        Button botonBase = BuscarBotonPestana("bt_Gameplay");
        if (botonBase == null || botonBase.transform.parent == null) { return pestanas; }

        foreach (Transform hijo in botonBase.transform.parent)
        {
            Button boton = hijo.GetComponent<Button>();
            if (boton != null && boton.gameObject.activeInHierarchy && boton.interactable) { pestanas.Add(boton); }
        }

        if (pestanas.Count < 2) { return pestanas; }

        // Orden visual: de arriba hacia abajo si la botonera es vertical, de izquierda a derecha si es horizontal.
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (Button boton in pestanas)
        {
            Vector3 p = boton.transform.position;
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
        }

        bool vertical = (maxY - minY) >= (maxX - minX);
        pestanas.Sort((a, b) => vertical
            ? b.transform.position.y.CompareTo(a.transform.position.y)
            : a.transform.position.x.CompareTo(b.transform.position.x));
        return pestanas;
    }

    private bool EsPestanaActiva(Button boton)
    {
        string nombre = boton.name;
        if (nombre == "bt_Partidas") { return panelPartidas != null && panelPartidas.gameObject.activeSelf; }
        if (nombre == "bt_Accesibilidad") { return panelAccesibilidad != null && panelAccesibilidad.gameObject.activeSelf; }
        if (nombre == "bt_Gameplay") { return PanelGameplay != null && PanelGameplay.activeSelf; }
        if (nombre == "bt_Audio") { return PanelAudio != null && PanelAudio.activeSelf; }
        if (nombre == "bt_Controles") { return PanelControles != null && PanelControles.activeSelf; }
        if (nombre.IndexOf("Graf", StringComparison.OrdinalIgnoreCase) >= 0) { return PanelGraficos != null && PanelGraficos.activeSelf; }
        if (nombre.IndexOf("Idioma", StringComparison.OrdinalIgnoreCase) >= 0 || nombre.IndexOf("Leng", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return PanelIdioma != null && PanelIdioma.activeSelf;
        }

        return false;
    }

    // LB en la primera pestaña y RB en la ultima (solo se ven con el mando en uso).
    private void ColocarInsigniasPestanas()
    {
        List<Button> pestanas = ObtenerPestanasVisibles();
        if (pestanas.Count < 2) { return; }

        insigniasPestanas = true;
        InsigniaGlifoMando.Asegurar(pestanas[0].gameObject, GlifoMando.HombroIzq, new Vector2(0f, 1f));
        InsigniaGlifoMando.Asegurar(pestanas[pestanas.Count - 1].gameObject, GlifoMando.HombroDer, new Vector2(0f, 0f));
    }

    void OnEnable()
    {
        opcionesAbiertas++;
        AsegurarBloqueoClicsFondo();
        InicializarCalibracionVisualPorDefecto();
        AsegurarControlesAudioSfx();
        AsegurarDropdownLimitadorFPS();
        ConfigurarToggleAyudas();
        AsegurarSliderEscalaTexto();
        AsegurarToggleBanter();
        AsegurarPanelGraficos();
        AsegurarPanelTeclas();
        AsegurarPanelPartidas();
        AsegurarPanelAccesibilidad();
        AsegurarPanelJuego();

        AplicarEfectosEnUI();
        if (!margen) margen = gameObject.AddComponent<MargenAscua>();
        margen.Abrir(this);
    }

    // Margen sólo confirma campos editados. Abrir y cerrar Opciones no escribe
    // valores antiguos de los controles ocultos ni reaplica el modo de vídeo.
    internal void ConfirmarMargen(MargenAscua m)
    {
        if (m.Cambio("dif"))
        {
            dificultadDropdown.SetValueWithoutNotify(m.Valor("dif"));
            AplicarDificultad();
        }
        if (m.Cambio("sync")) PlayerPrefs.SetInt(PrefVsync, m.Valor("sync"));
        if (m.Cambio("fps")) PlayerPrefs.SetInt(PrefFpsLimit, MapearIndiceAFPS(m.Valor("fps")));
        if (m.Cambio("brillo")) PlayerPrefs.SetFloat(PrefBrightness, m.Valor("brillo") / 100f);
        if (m.Cambio("fondo"))
        {
            PlayerPrefs.SetInt("Background_Sound", m.Valor("fondo"));
            Application.runInBackground = m.Valor("fondo") != 0;
        }
        if (m.Cambio("music"))
        {
            float volumen = m.Valor("music") / 100f;
            AjustesAudio.EstablecerVolumenMusica(volumen);
            AplicarVolumenMusica(volumen);
        }
        if (m.Cambio("fx")) AplicarVolumenSfx(m.Valor("fx") / 100f);
        if (m.Cambio("master")) AjustesAudio.EstablecerVolumenMaestro(m.Valor("master") / 100f);
        if (m.Cambio("modo") || m.Cambio("res"))
        {
            if (resolucionDropdown) resolucionDropdown.SetValueWithoutNotify(m.Valor("res"));
            AplicarModoPantalla(m.Valor("modo"));
        }
        if (m.Cambio("idioma")) CambiarIdioma(m.Valor("idioma") + 1);
        AplicarPreferenciasSyncYFPS();
        PlayerPrefs.Save();
    }

    internal int IndiceFPSMargen => MapearFPSAIndice(PlayerPrefs.GetInt(PrefFpsLimit, 60));
    internal bool SincronizacionMargen => PlayerPrefs.GetInt(PrefVsync, 1) == 1;
    internal float BrilloMargen => PlayerPrefs.GetFloat(PrefBrightness, DefaultBrightness);

    // Fondo invisible que cubre toda la pantalla detras de las Opciones: los clics fuera de la ventana no llegan
    // a la interfaz de atras (y las casillas / nodos lo ven como "puntero sobre UI"). Va primero para quedar detras.
    private RectTransform bloqueoClicsFondo;

    private void AsegurarBloqueoClicsFondo()
    {
        if (bloqueoClicsFondo == null)
        {
            GameObject objeto = new GameObject("BloqueoClicsFondo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            objeto.layer = gameObject.layer;
            bloqueoClicsFondo = (RectTransform)objeto.transform;
            bloqueoClicsFondo.SetParent(transform, false);
            bloqueoClicsFondo.anchorMin = bloqueoClicsFondo.anchorMax = bloqueoClicsFondo.pivot = new Vector2(0.5f, 0.5f);
            bloqueoClicsFondo.anchoredPosition = Vector2.zero;
            bloqueoClicsFondo.sizeDelta = new Vector2(20000f, 20000f); // de sobra para cualquier resolucion y escala
            objeto.GetComponent<LayoutElement>().ignoreLayout = true;
            Image imagen = objeto.GetComponent<Image>();
            imagen.color = new Color(0f, 0f, 0f, 0f);
            imagen.raycastTarget = true;
        }

        bloqueoClicsFondo.SetAsFirstSibling();
    }

    // Panel de graficos: ordena los controles existentes y agrega las opciones de detalle (ver GraphicsOptionsPanel).
    private void AsegurarPanelGraficos()
    {
        if (panelGraficosAvanzado == null)
        {
            panelGraficosAvanzado = GraphicsOptionsPanel.Asegurar(this);
        }
    }

    // Panel de teclas reasignables (ver HotkeysPanelUI): reemplaza al texto estatico de "Accesos rapidos".
    private void AsegurarPanelTeclas()
    {
        if (panelTeclas != null || PanelControles == null)
        {
            return;
        }

        Button botonBase = BuscarBotonPestana("bt_Gameplay");
        if (botonBase == null)
        {
            return;
        }

        panelTeclas = HotkeysPanelUI.Asegurar(this, botonBase);
    }

    // Pestaña "Partidas": slots de guardado con vista previa. Se crea por codigo (ver SaveSlotsPanelUI).
    private void AsegurarPanelPartidas()
    {
        if (PanelGameplay == null)
        {
            return;
        }

        if (panelPartidas == null && PanelGameplay.transform.parent != null)
        {
            Transform existente = PanelGameplay.transform.parent.Find("ContenidoPartidas");
            if (existente != null)
            {
                panelPartidas = existente.GetComponent<SaveSlotsPanelUI>();
            }
        }

        Button botonBase = BuscarBotonPestana("bt_Gameplay");
        if (botonBase == null)
        {
            return;
        }

        if (panelPartidas == null)
        {
            panelPartidas = SaveSlotsPanelUI.Crear(PanelGameplay.transform as RectTransform, this, botonBase);
        }

        if (botonPartidas == null && botonBase.transform.parent != null)
        {
            Transform existente = botonBase.transform.parent.Find("bt_Partidas");
            if (existente != null)
            {
                botonPartidas = existente.GetComponent<Button>();
            }
            else
            {
                botonPartidas = CrearBotonPestana("bt_Partidas", botonBase, AbrirPanelPartidas, false);
            }
        }

        if (botonPartidas != null)
        {
            if (textoBotonPartidas == null)
            {
                textoBotonPartidas = botonPartidas.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (textoBotonPartidas != null)
            {
                textoBotonPartidas.text = SaveSlotsLoc.T("Partidas", "Saves", "Partidas");
            }
        }
    }

    private Button BuscarBotonPestana(string nombre)
    {
        Button[] botones = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < botones.Length; i++)
        {
            if (botones[i] != null && botones[i].name == nombre)
            {
                return botones[i];
            }
        }
        return null;
    }

    private Button CrearBotonPestana(string nombre, Button plantilla, UnityEngine.Events.UnityAction accion, bool crecerHaciaArriba)
    {
        RectTransform rectPlantilla = plantilla.transform as RectTransform;
        Transform padre = plantilla.transform.parent;
        if (rectPlantilla == null || padre == null)
        {
            return null;
        }

        // Se arma desde cero (no se clona la plantilla) para no heredar sus eventos persistentes.
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        objeto.layer = plantilla.gameObject.layer;
        RectTransform rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = rectPlantilla.anchorMin;
        rect.anchorMax = rectPlantilla.anchorMax;
        rect.pivot = rectPlantilla.pivot;
        rect.sizeDelta = rectPlantilla.sizeDelta;
        rect.localScale = rectPlantilla.localScale;
        rect.SetSiblingIndex(plantilla.transform.GetSiblingIndex() + 1);

        Image imagenPlantilla = plantilla.GetComponent<Image>();
        Image imagen = objeto.GetComponent<Image>();
        if (imagenPlantilla != null)
        {
            imagen.sprite = imagenPlantilla.sprite;
            imagen.type = imagenPlantilla.type;
            imagen.color = imagenPlantilla.color;
            imagen.material = imagenPlantilla.material;
        }

        Button boton = objeto.GetComponent<Button>();
        boton.targetGraphic = imagen;
        boton.transition = plantilla.transition;
        boton.colors = plantilla.colors;
        boton.onClick.AddListener(accion);

        AudioSource audioPlantilla = plantilla.GetComponent<AudioSource>();
        if (audioPlantilla != null && audioPlantilla.clip != null)
        {
            AudioSource audio = objeto.AddComponent<AudioSource>();
            audio.clip = audioPlantilla.clip;
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = audioPlantilla.volume;
            audio.outputAudioMixerGroup = audioPlantilla.outputAudioMixerGroup;
            boton.onClick.AddListener(audio.Play);
        }

        // El texto si se clona (no tiene eventos): hereda fuente, tamaño y contraescala del original.
        TextMeshProUGUI textoPlantilla = plantilla.GetComponentInChildren<TextMeshProUGUI>(true);
        if (textoPlantilla != null)
        {
            GameObject textoClon = Instantiate(textoPlantilla.gameObject, rect);
            textoClon.name = textoPlantilla.gameObject.name;
        }

        // La botonera se centra por su pivote: al sumar una pestaña se compensa para que las existentes no se muevan.
        RectTransform rectPadre = padre as RectTransform;
        VerticalLayoutGroup layout = padre.GetComponent<VerticalLayoutGroup>();
        if (rectPadre != null && layout != null)
        {
            float extra = (rectPlantilla.sizeDelta.y + layout.spacing) * 0.5f;
            if (Mathf.Approximately(rectPadre.pivot.y, 0.5f))
            {
                // false: la botonera crece hacia abajo (las pestañas de arriba no se mueven);
                // true: crece hacia arriba (usa el hueco decorativo sobre la primera pestaña y deja fijas las de abajo).
                rectPadre.anchoredPosition += new Vector2(0f, crecerHaciaArriba ? extra : -extra);
            }
        }

        return boton;
    }

    public void AbrirPanelPartidas()
    {
        if (margen && margen.isActiveAndEnabled)
        {
            margen.AbrirPartidas();
            return;
        }
        ActivarPanelPartidas();
    }

    internal void ActivarPanelPartidas()
    {
        AsegurarPanelPartidas();
        if (panelPartidas == null)
        {
            return;
        }

        RuntimeAnalytics.TrackDesign("ui", "options", "saves_panel");
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(false);
        if (panelAccesibilidad != null) { panelAccesibilidad.gameObject.SetActive(false); }
        panelPartidas.gameObject.SetActive(true);
    }

    private void OcultarPanelPartidas()
    {
        if (panelPartidas != null)
        {
            panelPartidas.gameObject.SetActive(false);
        }

        if (panelAccesibilidad != null)
        {
            panelAccesibilidad.gameObject.SetActive(false);
        }
    }

    // Panel de Gameplay: ordena los controles existentes en filas y agrega velocidad de combate y de caravana (ver GameplayOptionsPanel).
    private void AsegurarPanelJuego()
    {
        if (panelJuego == null)
        {
            panelJuego = GameplayOptionsPanel.Asegurar(this);
        }
    }

    // Accesos para GameplayOptionsPanel (que reubica estos controles dentro de sus filas).
    public Slider EscalaTextoSliderActual { get { return escalaTextoSlider; } }
    public Toggle BanterToggleActual { get { return banterToggle; } }
    public string TextoEtiquetaEscalaTexto { get { return etiquetaEscalaTexto != null ? etiquetaEscalaTexto.text : string.Empty; } }
    public string TextoEtiquetaBanter { get { return etiquetaBanter != null ? etiquetaBanter.text : string.Empty; } }

    // Pestaña "Accesibilidad" (ver AccessibilityPanelUI): se crea por codigo igual que "Partidas".
    private void AsegurarPanelAccesibilidad()
    {
        if (PanelGameplay == null)
        {
            return;
        }

        if (panelAccesibilidad == null && PanelGameplay.transform.parent != null)
        {
            Transform existente = PanelGameplay.transform.parent.Find("ContenidoAccesibilidad");
            if (existente != null)
            {
                panelAccesibilidad = existente.GetComponent<AccessibilityPanelUI>();
            }
        }

        Button botonBase = BuscarBotonPestana("bt_Gameplay");
        if (botonBase == null)
        {
            return;
        }

        if (panelAccesibilidad == null)
        {
            panelAccesibilidad = AccessibilityPanelUI.Crear(PanelGameplay.transform as RectTransform, this, botonBase);
        }

        if (botonAccesibilidad == null && botonBase.transform.parent != null)
        {
            Transform existente = botonBase.transform.parent.Find("bt_Accesibilidad");
            botonAccesibilidad = existente != null
                ? existente.GetComponent<Button>()
                : CrearBotonPestana("bt_Accesibilidad", botonBase, AbrirPanelAccesibilidad, true);
        }

        if (botonAccesibilidad != null)
        {
            if (textoBotonAccesibilidad == null)
            {
                textoBotonAccesibilidad = botonAccesibilidad.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (textoBotonAccesibilidad != null)
            {
                textoBotonAccesibilidad.text = SaveSlotsLoc.T("Accesibilidad", "Accessibility", "Acessibilidade");
            }
        }
    }

    public void AbrirPanelAccesibilidad()
    {
        AsegurarPanelAccesibilidad();
        if (panelAccesibilidad == null)
        {
            return;
        }

        RuntimeAnalytics.TrackDesign("ui", "options", "accessibility_panel");
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(false);
        if (panelPartidas != null) { panelPartidas.gameObject.SetActive(false); }
        panelAccesibilidad.gameObject.SetActive(true);
    }

    private void InicializarCalibracionVisualPorDefecto()
    {
        if (PlayerPrefs.HasKey(PrefBrightness)) { return; }

        float brilloGuardado = PlayerPrefs.GetFloat("brillo", DefaultBrightness);
        PlayerPrefs.SetFloat(PrefBrightness, brilloGuardado);
        if (PlayerPrefs.HasKey("brillo"))
        {
            PlayerPrefs.DeleteKey("brillo");
        }
        PlayerPrefs.Save();
    }


    public void AplicarEfectosEnUI()
    {
        VincularSelectorChinoExistente();
        AsegurarControlesAudioSfx();
        AsegurarDropdownLimitadorFPS();
        AsegurarSliderEscalaTexto();
        AsegurarToggleBanter();

        // Volumen de la másica
        float volumenMusica = AjustesAudio.ObtenerVolumenMusica();
        if (volMusicaSlider != null)
        {
            volMusicaSlider.SetValueWithoutNotify(volumenMusica);
        }
        AplicarVolumenMusica(volumenMusica);

        float volumenSfx = AjustesAudio.ObtenerVolumenSfx();
        if (volSfxSlider != null)
        {
            volSfxSlider.SetValueWithoutNotify(volumenSfx);
        }
        AplicarVolumenSfx(volumenSfx);

        float volumenMaestro = AjustesAudio.ObtenerVolumenMaestro();
        if (volMaestroSlider != null)
        {
            volMaestroSlider.SetValueWithoutNotify(volumenMaestro);
        }
        AudioListener.volume = volumenMaestro;

        // Sonido en segundo plano
        musicInBackground = PlayerPrefs.GetInt("Background_Sound", SonidoSegundoPlanoPorDefecto) == 1;
        if (musicInBackgroundToggle != null)
        {
            musicInBackgroundToggle.SetIsOnWithoutNotify(musicInBackground);
        }


        //Idioma
        nIdioma = PlayerPrefs.GetInt("nIdioma", 2);


        EspaniolToggle.SetIsOnWithoutNotify(false);
        EnglishToggle.SetIsOnWithoutNotify(false);
        PortuguesToggle.SetIsOnWithoutNotify(false); 
        if (chinoSimplificadoToggle != null) chinoSimplificadoToggle.SetIsOnWithoutNotify(false);

        if (nIdioma == TRADU.IdiomaEspanol)
        { EspaniolToggle.SetIsOnWithoutNotify(true); }
        else if (nIdioma == TRADU.IdiomaIngles)
        { EnglishToggle.SetIsOnWithoutNotify(true); }
        else if (nIdioma == TRADU.IdiomaPortugues )
        { PortuguesToggle.SetIsOnWithoutNotify(true); }
        else if (nIdioma == TRADU.IdiomaChinoSimplificado && chinoSimplificadoToggle != null)
        { chinoSimplificadoToggle.SetIsOnWithoutNotify(true); }
        else
        { EspaniolToggle.SetIsOnWithoutNotify(true);}
        ActualizarEtiquetasAudio();
        ActualizarEtiquetaBrillo();

        if (PanelControles != null && PanelControles.activeInHierarchy)
        {
            AplicarIdiomaPanelControles();
        }

        //Pantalla y resolución: solo se muestran como estan ahora. Antes se reaplicaban cada vez que se abria
        // Opciones (por ejemplo con Escape en batalla) y la resolucion cambiaba sin tocar nada.
        SincronizarControlesPantalla();

        // Brillo
        float brillo = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBrightness, DefaultBrightness));
        if (brilloSlider != null)
        {
            brilloSlider.SetValueWithoutNotify(brillo);
        }
        // Calidad grafica: la calidad guardada y sus overrides se aplican desde GraphicsQuality.
        VisualPolishRuntime.ApplyPostProcessingPrefsNow();
        AsegurarPanelGraficos();
        TraducirDropdownGraficos();
        TraducirDropdownDificultad();

        int difGuardada = PlayerPrefs.GetInt("dificultad_index", 2); // 2 = Normal por defecto (índice dropdown)
        difGuardada = Mathf.Clamp(difGuardada, 0, Mathf.Max(0, dificultadDropdown.options.Count - 1));
        dificultadDropdown.SetValueWithoutNotify(difGuardada);

        // Modo rapido
        bool modorapido = PlayerPrefs.GetInt("modoRapido", 0) == 1;
        if (modorapidoToggle != null)
            modorapidoToggle.SetIsOnWithoutNotify(modorapido);

        if (tipsToggle != null)
            tipsToggle.SetIsOnWithoutNotify(TutorialTooltipProgress.MostrarAyudas);

        if (escalaTextoSlider != null)
            escalaTextoSlider.SetValueWithoutNotify(EscaladoFuentesGlobal.EscalaTextoActual * 100f);

        if (banterToggle != null)
            banterToggle.SetIsOnWithoutNotify(BanterBattleUI.BantersHabilitados);

        ActualizarEtiquetaEscalaTexto();
        ActualizarEtiquetaBanter();

        CargarOpcionesVisuales();
        AplicarPreferenciasSyncYFPS();
    }

    public void CambiarEfectos()
    {
        // Volumen de la másica
        if (volMusicaSlider != null)
        {
            AjustesAudio.EstablecerVolumenMusica(volMusicaSlider.value);
            AplicarVolumenMusica(volMusicaSlider.value);
        }

        if (volSfxSlider != null)
        {
            AjustesAudio.EstablecerVolumenSfx(volSfxSlider.value);
            AplicarVolumenSfx(volSfxSlider.value);
        }

        // Brillo
        if (brilloSlider != null)
        {
            PlayerPrefs.SetFloat(PrefBrightness, Mathf.Clamp01(brilloSlider.value));
            VisualPolishRuntime.ApplyPostProcessingPrefsNow();
        }
      
        // Sonido en segundo plano
        PlayerPrefs.SetInt("Background_Sound", musicInBackgroundToggle.isOn ? 1 : 0);
        Application.runInBackground = musicInBackgroundToggle.isOn;


        // Idioma
       /* nIdioma = ObtenerIdiomaSeleccionado();
        print("Obtener Idioma seleccionado: " + nIdioma);
        PlayerPrefs.SetInt("nIdioma", nIdioma);
        if (TRADU.i != null) TRADU.i.nIdioma = nIdioma;*/
        SetRestartRequiredText(string.Empty);

        // Resolución y pantalla completa: solo si el jugador las cambio. CambiarEfectos tambien se llama en cada
        // cuadro mientras se arrastra un slider (musica, brillo...) y reaplicar ahi hacia parpadear y desaparecer el menu.
        AplicarResolucionSiCambio();


        GuardarOpcionesVisuales();
        AplicarPreferenciasSyncYFPS();
        AplicarMostrarAyudas();
        AplicarBanters();

        //---
        PlayerPrefs.Save();
    }

    internal void PrevisualizarSfx(float? volumen)
    {
        AjustesAudio.PrevisualizarSfx(volumen);
        AjustesAudio.AplicarVolumenSfxEnEscena(musicaFondo);
    }

    internal void AplicarVolumenMusica(float volumenMusica)
    {
        MusicManager managerMusica = null;
        if (musicaFondo != null)
        {
            managerMusica = musicaFondo.GetComponent<MusicManager>();
        }

        if (managerMusica == null)
        {
            managerMusica = MusicManager.Instance;
        }

        if (managerMusica != null)
        {
            managerMusica.SetVolumen(volumenMusica);
            return;
        }

        if (musicaFondo != null)
        {
            musicaFondo.volume = AjustesAudio.EscalarVolumenMusica(volumenMusica);
        }
    }

    private void AplicarVolumenSfx(float volumenSfx)
    {
        AjustesAudio.EstablecerVolumenSfx(volumenSfx);
        AjustesAudio.AplicarVolumenSfxEnEscena(musicaFondo);
    }



    public void AbrirPanelAudio()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "audio_panel");
        OcultarPanelPartidas();
        PanelAudio.SetActive(true);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(false);
    }

    public void AbrirPanelGraficos()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "graphics_panel");
        OcultarPanelPartidas();
        AsegurarDropdownLimitadorFPS();
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(true);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(false);
       
    }

    public void AbrirPanelControles()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "controls_panel");
        OcultarPanelPartidas();
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(true);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(false);
        AplicarIdiomaPanelControles();
    }

    public void AbrirPanelGameplay()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "gameplay_panel");
        OcultarPanelPartidas();
        AsegurarSliderEscalaTexto();
        ActualizarEtiquetaEscalaTexto();
        AsegurarToggleBanter();
        ActualizarEtiquetaBanter();
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(true);
        PanelIdioma.SetActive(false);
    }
    public void AbrirPanelIdioma()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "language_panel");
        OcultarPanelPartidas();
        PanelAudio.SetActive(false);
        PanelGraficos.SetActive(false);
        PanelControles.SetActive(false);
        PanelGameplay.SetActive(false);
        PanelIdioma.SetActive(true);
    }


    public void OnSalir()
    {
        RuntimeAnalytics.TrackBattleAbandoned("quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void cerrarOpciones()
    {
        if (!margen) CambiarEfectos();
        this.gameObject.SetActive(false);

    }

    public void VolverAlMenuPrincipal()
    {
        RuntimeAnalytics.TrackBattleAbandoned("return_to_menu");
        if (!margen) CambiarEfectos();
        Time.timeScale = 1f;
        SceneManager.LoadScene(EscenaMenuPrincipal, LoadSceneMode.Single);
    }

    // Resoluciones típicas que queremos mostrar (si el monitor las admite): 16:9, 16:10, ultrawide 21:9 y 32:9, y
    // las de notebooks comunes (1366x768, 1536x864 = 1920x1080 con escala de Windows al 125 %, 2880x1800).
    private static readonly Vector2Int[] ResolucionesDeseadas =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1280, 800),
        new Vector2Int(1280, 1024),
        new Vector2Int(1366, 768),
        new Vector2Int(1440, 900),
        new Vector2Int(1536, 864),
        new Vector2Int(1600, 900),
        new Vector2Int(1600, 1200),
        new Vector2Int(1680, 1050),
        new Vector2Int(1920, 1080),
        new Vector2Int(1920, 1200),
        new Vector2Int(2560, 1080),
        new Vector2Int(2560, 1440),
        new Vector2Int(2560, 1600),
        new Vector2Int(2880, 1800),
        new Vector2Int(3440, 1440),
        new Vector2Int(3840, 1080),
        new Vector2Int(3840, 1600),
        new Vector2Int(3840, 2160),
        new Vector2Int(5120, 1440),
        new Vector2Int(5120, 2160)
    };

    // La lista anterior, solo para interpretar el "res_index" que guardaban las versiones viejas (ahora se guarda la
    // resolucion misma en "res_ancho" / "res_alto", y agregar resoluciones a la lista ya no cambia la elegida).
    private static readonly Vector2Int[] ResolucionesDeseadasAnteriores =
    {
        new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1440, 900), new Vector2Int(1600, 900),
        new Vector2Int(1680, 1050), new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), new Vector2Int(2560, 1080),
        new Vector2Int(2560, 1440), new Vector2Int(2560, 1600), new Vector2Int(3440, 1440), new Vector2Int(3840, 1080),
        new Vector2Int(3840, 1600), new Vector2Int(3840, 2160), new Vector2Int(5120, 1440), new Vector2Int(5120, 2160)
    };

    private const string PrefResAncho = "res_ancho";
    private const string PrefResAlto = "res_alto";

    // Mac: las pantallas Retina tienen muchisimos pixeles. Si el jugador nunca eligio resolucion, el juego arranca
    // cerca de 1080p en Baja, intermedio (cerca de 1440p) en Media y nativo de Alta para arriba, con la misma
    // proporcion de la pantalla. En cuanto elige una en Opciones, manda la suya. No corre en otras plataformas.
    private const string PrefMacNativaAncho = "mac_res_nativa_ancho";
    private const string PrefMacNativaAlto = "mac_res_nativa_alto";
    private static Vector2Int resolucionInicialMac, resolucionNativaMac;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AjustarResolucionInicialMac()
    {
        if (Application.platform != RuntimePlatform.OSXPlayer) { return; }

        // Primer arranque: Media, igual que en Steam Deck. Si el jugador ya eligio una calidad, no se toca.
        if (!PlayerPrefs.HasKey(GraphicsQuality.PrefIndex)) { GraphicsQuality.SetLevel(GraphicsQuality.Medium, false); }

        Vector2Int actual = new Vector2Int(Screen.width, Screen.height);
        Vector2Int nativa = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
        // La nativa anotada al achicar solo hace falta si el sistema no informa una mayor que la actual.
        Vector2Int anotada = new Vector2Int(PlayerPrefs.GetInt(PrefMacNativaAncho, 0), PlayerPrefs.GetInt(PrefMacNativaAlto, 0));
        bool achicadaAntes = anotada.x > 0 && anotada.y > 0;
        if (Pixeles(nativa) <= Pixeles(actual)) { nativa = achicadaAntes ? anotada : actual; }
        if (nativa.x <= 0 || nativa.y <= 0) { return; }
        resolucionNativaMac = nativa;

        bool elegidaPorJugador = PlayerPrefs.HasKey(PrefResAncho) || PlayerPrefs.HasKey("res_index");
        if (elegidaPorJugador)
        {
            // Si se quedo con la inicial (por ejemplo al pasar a ventana), sigue figurando en la lista.
            resolucionInicialMac = new Vector2Int(PlayerPrefs.GetInt(PrefResAncho, 0), PlayerPrefs.GetInt(PrefResAlto, 0));
            return;
        }
        if (Screen.fullScreenMode == FullScreenMode.Windowed) { return; }

        int nivel = GraphicsQuality.Level;
        float maximo = nivel <= GraphicsQuality.Low ? 1920f * 1080f
            : nivel == GraphicsQuality.Medium ? 2560f * 1440f : float.MaxValue;
        float escala = Mathf.Min(1f, Mathf.Sqrt(maximo / Pixeles(nativa)));
        bool achicar = escala < .95f;
        if (!achicar && !achicadaAntes) { return; }

        Vector2Int destino = achicar
            ? new Vector2Int(Mathf.RoundToInt(nativa.x * escala * .5f) * 2, Mathf.RoundToInt(nativa.y * escala * .5f) * 2)
            : nativa;
        if (achicar)
        {
            resolucionInicialMac = destino;
            PlayerPrefs.SetInt(PrefMacNativaAncho, nativa.x);
            PlayerPrefs.SetInt(PrefMacNativaAlto, nativa.y);
        }
        else
        {
            PlayerPrefs.DeleteKey(PrefMacNativaAncho);
            PlayerPrefs.DeleteKey(PrefMacNativaAlto);
        }
        PlayerPrefs.Save();
        if (destino != actual) { Screen.SetResolution(destino.x, destino.y, FullScreenMode.FullScreenWindow); }
    }

    private static float Pixeles(Vector2Int r) { return (float)r.x * r.y; }

    // La inicial y la nativa tienen que estar en la lista: asi se ve cual esta puesta y se puede volver a la completa.
    private void AgregarResolucionMac(Vector2Int valor, List<string> opciones)
    {
        string texto = $"{valor.x} x {valor.y}";
        if (valor.x <= 0 || valor.y <= 0 || opciones.Contains(texto)) { return; }
        Resolution r = Screen.currentResolution;
        r.width = valor.x;
        r.height = valor.y;
        opciones.Add(texto);
        resolucionesSoportadas.Add(r);
    }

    // Indice de la lista actual para la resolucion guardada; si no hay ninguna guardada, porDefecto.
    private int IndiceResolucionGuardada(int porDefecto)
    {
        int ancho = PlayerPrefs.GetInt(PrefResAncho, 0);
        int alto = PlayerPrefs.GetInt(PrefResAlto, 0);
        if ((ancho <= 0 || alto <= 0) && PlayerPrefs.HasKey("res_index"))
        {
            Vector2Int anterior = ResolucionDeIndiceAnterior(PlayerPrefs.GetInt("res_index"));
            ancho = anterior.x;
            alto = anterior.y;
        }

        if (ancho > 0 && alto > 0)
        {
            for (int i = 0; i < resolucionesSoportadas.Count; i++)
            {
                if (resolucionesSoportadas[i].width == ancho && resolucionesSoportadas[i].height == alto) { return i; }
            }
        }

        return Mathf.Clamp(porDefecto, 0, Mathf.Max(0, resolucionesSoportadas.Count - 1));
    }

    // Reconstruye la lista como la armaban las versiones anteriores para saber que resolucion era su indice.
    private static Vector2Int ResolucionDeIndiceAnterior(int indice)
    {
        List<Vector2Int> lista = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int valor = new Vector2Int(r.width, r.height);
            if (System.Array.IndexOf(ResolucionesDeseadasAnteriores, valor) >= 0 && !lista.Contains(valor)) { lista.Add(valor); }
        }

        Resolution nativa = Screen.currentResolution;
        Vector2Int valorNativa = new Vector2Int(nativa.width, nativa.height);
        if (lista.Count > 0 && nativa.width > 0 && nativa.height > 0 && !lista.Contains(valorNativa)) { lista.Add(valorNativa); }
        if (lista.Count == 0) { lista.Add(valorNativa); }

        return lista[Mathf.Clamp(indice, 0, lista.Count - 1)];
    }

    void LlenarDropdownResoluciones()
    {
        if (resolucionDropdown == null)
            return;

        resolucionesSoportadas.Clear();
        resolucionDropdown.ClearOptions();

        Resolution[] todas = Screen.resolutions;
        List<string> opciones = new List<string>();

        int indiceActualPorDefecto = 0;

        // Filtrar: solo agregar resoluciones deseadas que existan en el monitor
        foreach (var r in todas)
        {
            foreach (var deseada in ResolucionesDeseadas)
            {
                if (r.width == deseada.x && r.height == deseada.y)
                {
                    string texto = $"{r.width} x {r.height}";

                    if (!opciones.Contains(texto))
                    {
                        opciones.Add(texto);
                        resolucionesSoportadas.Add(r);

                        // Detectar resolución actual
                        if (r.width == Screen.currentResolution.width &&
                            r.height == Screen.currentResolution.height)
                        {
                            indiceActualPorDefecto = resolucionesSoportadas.Count - 1;
                        }
                    }
                }
            }
        }

        // Pantallas con resolucion nativa fuera de la lista (comunes en Linux: 1366x768, 2256x1504,
        // 2880x1800...): se agrega al final, sin correr los indices ya guardados en "res_index", y pasa a
        // ser la opcion por defecto para que el primer arranque no baje a 1280x720.
        if (opciones.Count > 0)
        {
            Resolution nativa = Screen.currentResolution;
            string textoNativa = $"{nativa.width} x {nativa.height}";
            if (nativa.width > 0 && nativa.height > 0 && !opciones.Contains(textoNativa))
            {
                opciones.Add(textoNativa);
                resolucionesSoportadas.Add(nativa);
                indiceActualPorDefecto = resolucionesSoportadas.Count - 1;
            }
        }

        // Si no se encontró ninguna deseada, fallback: agregar la actual
        if (opciones.Count == 0)
        {
            string actual = $"{Screen.currentResolution.width} x {Screen.currentResolution.height}";
            opciones.Add(actual);
            resolucionesSoportadas.Add(Screen.currentResolution);
            indiceActualPorDefecto = 0;
        }

        // Solo tienen valor en Mac.
        AgregarResolucionMac(resolucionInicialMac, opciones);
        AgregarResolucionMac(resolucionNativaMac, opciones);

        resolucionDropdown.AddOptions(opciones);

        // Mostrar la resolucion actual (sin aplicarla: Unity ya arranca con la ultima que se eligio).
        resolucionActualIndex = indiceActualPorDefecto;
        SincronizarControlesPantalla();
    }

    // Pone el desplegable de resolucion y el toggle de pantalla completa como esta corriendo el juego ahora, sin tocar la pantalla.
    private void SincronizarControlesPantalla()
    {
        bool pantallaCompleta = Screen.fullScreenMode != FullScreenMode.Windowed;
        if (fullscreenToggle != null) { fullscreenToggle.SetIsOnWithoutNotify(pantallaCompleta); }
        pantallaCompletaMostrada = pantallaCompleta;
        // Que "Modo de pantalla" muestre el modo real (Linux y Mac no tienen exclusivo: siempre es sin bordes).
        if (pantallaCompleta) { PlayerPrefs.SetInt(PrefSinBordes, Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 0 : 1); }

        if (resolucionDropdown == null || resolucionesSoportadas.Count == 0) { return; }

        int indice = -1;
        for (int i = 0; i < resolucionesSoportadas.Count; i++)
        {
            if (resolucionesSoportadas[i].width == Screen.width && resolucionesSoportadas[i].height == Screen.height) { indice = i; break; }
        }

        resolucionActualIndex = indice >= 0 ? indice : IndiceResolucionGuardada(resolucionActualIndex);
        resolucionDropdown.SetValueWithoutNotify(resolucionActualIndex);
        resolucionIndiceMostrado = resolucionActualIndex;
    }

    private void AplicarResolucionSiCambio()
    {
        if (resolucionDropdown == null || fullscreenToggle == null) { return; }
        if (resolucionDropdown.value == resolucionIndiceMostrado && fullscreenToggle.isOn == pantallaCompletaMostrada) { return; }
        AplicarResolucion();
    }

    void AplicarResolucion()
    {
        if (resolucionesSoportadas.Count == 0 || resolucionDropdown == null || fullscreenToggle == null)
            return;

        int index = resolucionDropdown.value;
        index = Mathf.Clamp(index, 0, resolucionesSoportadas.Count - 1);

        Resolution r = resolucionesSoportadas[index];

        bool full = fullscreenToggle.isOn;

        // print($"Aplicando resolución {r.width}x{r.height} | Fullscreen = {full}");

        // Aplicar TODO junto: resolución + fullscreen (si ya esta asi, no se toca: cambiar el modo de video parpadea)
        FullScreenMode modo = ModoVentana(full);
        if (Screen.width != r.width || Screen.height != r.height || Screen.fullScreenMode != modo)
        {
            Screen.SetResolution(r.width, r.height, modo);
        }
        resolucionIndiceMostrado = index;
        pantallaCompletaMostrada = full;

        // Guardamos
        PlayerPrefs.SetInt("res_index", index);
        PlayerPrefs.SetInt(PrefResAncho, r.width);
        PlayerPrefs.SetInt(PrefResAlto, r.height);
        PlayerPrefs.SetInt("fullscreen", full ? 1 : 0);
        PlayerPrefs.Save();
    }

    // "Sin bordes" (borderless): pantalla completa como ventana sin bordes, a la resolucion del escritorio.
    public const string PrefSinBordes = "fullscreen_borderless";
    public static bool SinBordesActivo { get { return PlayerPrefs.GetInt(PrefSinBordes, 0) == 1; } }

    private static FullScreenMode ModoVentana(bool pantallaCompleta)
    {
        if (!pantallaCompleta) { return FullScreenMode.Windowed; }
        return SinBordesActivo ? FullScreenMode.FullScreenWindow : FullScreenMode.ExclusiveFullScreen;
    }

    // Modo de pantalla: 0 = ventana, 1 = pantalla completa, 2 = pantalla completa sin bordes.
    public int ModoPantallaIndice
    {
        get
        {
            bool full = fullscreenToggle != null ? fullscreenToggle.isOn : PlayerPrefs.GetInt("fullscreen", 1) == 1;
            return !full ? 0 : (SinBordesActivo ? 2 : 1);
        }
    }

    public void AplicarModoPantalla(int indice)
    {
        if (fullscreenToggle == null) { return; }
        fullscreenToggle.SetIsOnWithoutNotify(indice > 0);
        PlayerPrefs.SetInt(PrefSinBordes, indice == 2 ? 1 : 0);
        AplicarResolucion();
        PlayerPrefs.Save();
    }

    public void AplicarGraficos()
    {
        AsegurarPanelGraficos();
        if (panelGraficosAvanzado != null)
        {
            // Elegir una calidad reinicia los detalles al preset (ver GraphicsOptionsPanel).
            panelGraficosAvanzado.AlElegirPreset(graficosDropdown.value);
            AplicarPreferenciasSyncYFPS();
            return;
        }

        GraphicsQuality.SetLevel(Mathf.Clamp(graficosDropdown.value, 0, GraphicsQuality.LevelCount - 1), true);
        VisualPolishRuntime.ApplyPostProcessingPrefsNow();
        AplicarPreferenciasSyncYFPS();
    }

    public void AplicarDificultad()
    {
        int index = dificultadDropdown.value;
        PlayerPrefs.SetInt("dificultad_index", index);
        PlayerPrefs.Save();
        RuntimeAnalytics.TrackDesign("ui", "options", "difficulty_" + index);

        if (CampaignManager.Instance != null) { CampaignManager.Instance.AjustarDificultad(); }
    }

    void TraducirDropdownGraficos()
    {
        // Los nombres de las calidades y de los detalles los arma GraphicsOptionsPanel segun el idioma.
        if (panelGraficosAvanzado != null)
        {
            panelGraficosAvanzado.Refrescar();
        }
    }

    void TraducirDropdownDificultad()
    {
        if (dificultadDropdown == null || dificultadDropdown.options.Count < 5)
            return;

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;

        if (idioma == 1)
        {
            dificultadDropdown.options[0].text = "Muy Facil";
            dificultadDropdown.options[1].text = "Facil";
            dificultadDropdown.options[2].text = "Normal";
            dificultadDropdown.options[3].text = "Dificil";
            dificultadDropdown.options[4].text = "Muy Dificil";
        }
        else if (idioma == 2)
        {
            dificultadDropdown.options[0].text = "Very Easy";
            dificultadDropdown.options[1].text = "Easy";
            dificultadDropdown.options[2].text = "Normal";
            dificultadDropdown.options[3].text = "Hard";
            dificultadDropdown.options[4].text = "Very Hard";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            dificultadDropdown.options[0].text = "Muito Facil";
            dificultadDropdown.options[1].text = "Facil";
            dificultadDropdown.options[2].text = "Normal";
            dificultadDropdown.options[3].text = "Dificil";
            dificultadDropdown.options[4].text = "Muito Dificil";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            dificultadDropdown.options[0].text = ChineseLocalization.Get("Muy Facil", "Very Easy");
            dificultadDropdown.options[1].text = ChineseLocalization.Get("Facil", "Easy");
            dificultadDropdown.options[2].text = ChineseLocalization.Get("Normal", "Normal");
            dificultadDropdown.options[3].text = ChineseLocalization.Get("Dificil", "Hard");
            dificultadDropdown.options[4].text = ChineseLocalization.Get("Muy Dificil", "Very Hard");
        }

        dificultadDropdown.RefreshShownValue();
    }

    public void AplicarModoRapido()
    {
        bool modorapido = modorapidoToggle.isOn;
        PlayerPrefs.SetInt("modoRapido", modorapido ? 1 : 0);
        PlayerPrefs.Save();
        RuntimeAnalytics.TrackDesign("ui", "options", "fast_mode_" + RuntimeAnalytics.BoolToken(modorapido));

    }

    public void AplicarMostrarAyudas()
    {
        // Sin cambios no se toca nada: CambiarEfectos corre en cada cuadro al arrastrar un slider y esto
        // autoguardaba la campaña entera cada vez.
        if (tipsToggle == null || tipsToggle.isOn == TutorialTooltipProgress.MostrarAyudas)
        {
            return;
        }

        TutorialTooltipProgress.SetMostrarAyudas(tipsToggle.isOn);
        PersistirEstadoAyudasEnCampania();
    }

    private void ConfigurarToggleAyudas()
    {
        if (tipsToggle == null)
        {
            return;
        }

        tipsToggle.onValueChanged.RemoveListener(OnTipsToggleChanged);
        tipsToggle.onValueChanged.AddListener(OnTipsToggleChanged);
    }

    private void OnTipsToggleChanged(bool activo)
    {
        TutorialTooltipProgress.SetMostrarAyudas(activo);
        PersistirEstadoAyudasEnCampania();
        RuntimeAnalytics.TrackDesign("ui", "options", "tutorial_tips_" + RuntimeAnalytics.BoolToken(activo));
    }

    private void PersistirEstadoAyudasEnCampania()
    {
        if (CampaignManager.Instance == null)
        {
            return;
        }

        if (!CampaignManager.Instance.PuedeGuardarCampania(out _))
        {
            return;
        }

        CampaignManager.Instance.TryAutosaveCampania("opciones ayudas tutorial", out _);
    }

    public void AplicarPostFXToggle() { GuardarOpcionesVisuales(); PlayerPrefs.Save(); }
    public void AplicarAAToggle() { GuardarOpcionesVisuales(); PlayerPrefs.Save(); }
    public void AplicarBloomToggle() { GuardarOpcionesVisuales(); PlayerPrefs.Save(); }
    public void AplicarDoFToggle() { GuardarOpcionesVisuales(); PlayerPrefs.Save(); }
    public void AplicarVSyncToggle() { GuardarOpcionesVisuales(); AplicarPreferenciasSyncYFPS(); PlayerPrefs.Save(); }
    public void AplicarFPSLimit()
    {
        if (fpsLimitDropdown != null && MapearIndiceAFPS(fpsLimitDropdown.value) > 0)
        {
            if (vSyncToggle != null)
            {
                vSyncToggle.SetIsOnWithoutNotify(false);
            }

            PlayerPrefs.SetInt(PrefVsync, 0);
        }

        GuardarOpcionesVisuales();
        AplicarPreferenciasSyncYFPS();
        PlayerPrefs.Save();
    }

    private void AsegurarSliderEscalaTexto()
    {
        if (PanelGameplay == null)
        {
            return;
        }

        if (escalaTextoSlider == null)
        {
            Slider[] sliders = PanelGameplay.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                Slider slider = sliders[i];
                if (slider != null && slider.name == "EscalaTextoSlider")
                {
                    escalaTextoSlider = slider;
                    break;
                }
            }
        }

        if (etiquetaEscalaTexto == null)
        {
            Transform etiquetaExistente = PanelGameplay.transform.Find("txtEscalaTexto");
            if (etiquetaExistente != null)
            {
                etiquetaEscalaTexto = etiquetaExistente.GetComponent<TextMeshProUGUI>();
            }
        }

        if (escalaTextoSlider == null)
        {
            Slider sliderBase = brilloSlider != null ? brilloSlider : volMusicaSlider;
            TextMeshProUGUI etiquetaBase = brilloLabel != null ? brilloLabel : etiquetaVolMusica;
            if (sliderBase == null || etiquetaBase == null)
            {
                return;
            }

            Transform parent = PanelGameplay.transform;

            GameObject clonEtiqueta = Instantiate(etiquetaBase.gameObject, parent);
            clonEtiqueta.name = "txtEscalaTexto";
            etiquetaEscalaTexto = clonEtiqueta.GetComponent<TextMeshProUGUI>();

            GameObject clonSlider = Instantiate(sliderBase.gameObject, parent);
            clonSlider.name = "EscalaTextoSlider";
            escalaTextoSlider = clonSlider.GetComponent<Slider>();
            if (escalaTextoSlider == null)
            {
                Destroy(clonEtiqueta);
                Destroy(clonSlider);
                etiquetaEscalaTexto = null;
                return;
            }

            escalaTextoSlider.onValueChanged = new Slider.SliderEvent();

            EscaladoFuentesGlobal.RegistrarClon(etiquetaBase, etiquetaEscalaTexto);
        }

        PosicionarControlEscalaTexto();
        escalaTextoSlider.minValue = EscaladoFuentesGlobal.EscalaMinima * 100f;
        escalaTextoSlider.maxValue = EscaladoFuentesGlobal.EscalaMaxima * 100f;
        escalaTextoSlider.wholeNumbers = true;
        escalaTextoSlider.onValueChanged.RemoveListener(OnEscalaTextoChanged);
        escalaTextoSlider.onValueChanged.AddListener(OnEscalaTextoChanged);
        escalaTextoSlider.SetValueWithoutNotify(EscaladoFuentesGlobal.EscalaTextoActual * 100f);
        ActualizarEtiquetaEscalaTexto();
    }

    private void PosicionarControlEscalaTexto()
    {
        if (PanelGameplay == null || escalaTextoSlider == null || etiquetaEscalaTexto == null) { return; }
        if (escalaTextoSlider.transform.parent != PanelGameplay.transform) { return; } // ya esta dentro de una fila de GameplayOptionsPanel

        Transform parent = PanelGameplay.transform;
        float minY = ObtenerPosicionYControlMasBajo(parent, escalaTextoSlider);
        RectTransform sliderRect = escalaTextoSlider.transform as RectTransform;
        RectTransform etiquetaRect = etiquetaEscalaTexto.transform as RectTransform;
        if (sliderRect == null || etiquetaRect == null) { return; }

        Vector2 posicionSlider = sliderRect.anchoredPosition;
        posicionSlider.y = minY + EscalaTextoSliderOffsetY;
        sliderRect.anchoredPosition = posicionSlider;

        etiquetaRect.anchorMin = sliderRect.anchorMin;
        etiquetaRect.anchorMax = sliderRect.anchorMax;
        etiquetaRect.pivot = sliderRect.pivot;
        etiquetaRect.anchoredPosition = new Vector2(
            posicionSlider.x,
            posicionSlider.y + EscalaTextoSeparacionEtiquetaY);
    }

    private static float ObtenerPosicionYControlMasBajo(Transform parent, Slider sliderIgnorado)
    {
        float minY = 0f;
        bool encontroControl = false;

        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform rect = parent.GetChild(i) as RectTransform;
            if (rect == null) { continue; }
            if (sliderIgnorado != null && rect.gameObject == sliderIgnorado.gameObject) { continue; }
            if (rect.name == "BanterToggle") { continue; }

            bool esControl = rect.GetComponent<Toggle>() != null
                || rect.GetComponent<Slider>() != null
                || rect.GetComponent<TMP_Dropdown>() != null;
            if (!esControl) { continue; }

            minY = encontroControl ? Mathf.Min(minY, rect.anchoredPosition.y) : rect.anchoredPosition.y;
            encontroControl = true;
        }

        return minY;
    }

    private void OnEscalaTextoChanged(float porcentaje)
    {
        float escala = porcentaje / 100f;
        EscaladoFuentesGlobal.EstablecerEscalaTexto(escala);
        ActualizarEtiquetaEscalaTexto();
    }

    private void ActualizarEtiquetaEscalaTexto()
    {
        if (etiquetaEscalaTexto == null) { return; }

        int porcentaje = Mathf.RoundToInt(
            escalaTextoSlider != null
                ? escalaTextoSlider.value
                : EscaladoFuentesGlobal.EscalaTextoActual * 100f) - 5;
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;

        if (idioma == TRADU.IdiomaIngles)
        {
            etiquetaEscalaTexto.text = "Text size: " + porcentaje + "%";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            etiquetaEscalaTexto.text = "Tamanho do texto: " + porcentaje + "%";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            etiquetaEscalaTexto.text = string.Format(ChineseLocalization.Get("Tamaño de texto: {0}%", "Text size: {0}%"), porcentaje);
        }
        else
        {
            etiquetaEscalaTexto.text = "Tamaño de texto: " + porcentaje + "%";
        }
    }

    private void AsegurarToggleBanter()
    {
        if (PanelGameplay == null)
        {
            return;
        }

        if (banterToggle == null)
        {
            Toggle[] toggles = PanelGameplay.GetComponentsInChildren<Toggle>(true);
            for (int i = 0; i < toggles.Length; i++)
            {
                if (toggles[i] != null && toggles[i].name == "BanterToggle")
                {
                    banterToggle = toggles[i];
                    break;
                }
            }
        }

        Toggle toggleBase = tipsToggle != null ? tipsToggle : modorapidoToggle;
        if (banterToggle == null && toggleBase != null)
        {
            GameObject clonToggle = Instantiate(toggleBase.gameObject, PanelGameplay.transform);
            clonToggle.name = "BanterToggle";
            banterToggle = clonToggle.GetComponent<Toggle>();
            if (banterToggle == null)
            {
                Destroy(clonToggle);
                return;
            }

            banterToggle.onValueChanged = new Toggle.ToggleEvent();
            TextMeshProUGUI[] textosInternos = clonToggle.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < textosInternos.Length; i++)
            {
                textosInternos[i].gameObject.SetActive(false);
            }
        }

        if (banterToggle == null)
        {
            return;
        }

        if (etiquetaBanter == null)
        {
            Transform etiquetaExistente = PanelGameplay.transform.Find("txtBanter");
            if (etiquetaExistente != null)
            {
                etiquetaBanter = etiquetaExistente.GetComponent<TextMeshProUGUI>();
            }
        }

        if (etiquetaBanter == null)
        {
            TextMeshProUGUI etiquetaBase = etiquetaEscalaTexto;
            if (etiquetaBase == null && toggleBase != null)
            {
                etiquetaBase = toggleBase.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            etiquetaBanter = CrearEtiquetaGameplay("txtBanter", etiquetaBase);
        }

        PosicionarControlBanter();
        banterToggle.onValueChanged.RemoveListener(OnBanterToggleChanged);
        banterToggle.onValueChanged.AddListener(OnBanterToggleChanged);
        banterToggle.SetIsOnWithoutNotify(BanterBattleUI.BantersHabilitados);
        ActualizarEtiquetaBanter();
    }

    private TextMeshProUGUI CrearEtiquetaGameplay(string nombre, TextMeshProUGUI etiquetaBase)
    {
        if (PanelGameplay == null || etiquetaBase == null)
        {
            return null;
        }

        GameObject objetoEtiqueta = new GameObject(
            nombre,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        objetoEtiqueta.layer = PanelGameplay.layer;
        objetoEtiqueta.transform.SetParent(PanelGameplay.transform, false);

        TextMeshProUGUI etiqueta = objetoEtiqueta.GetComponent<TextMeshProUGUI>();
        etiqueta.font = etiquetaBase.font;
        etiqueta.fontSharedMaterial = etiquetaBase.fontSharedMaterial;
        etiqueta.fontSize = etiquetaBase.fontSize;
        etiqueta.fontStyle = etiquetaBase.fontStyle;
        etiqueta.alignment = etiquetaBase.alignment;
        etiqueta.color = etiquetaBase.color;
        etiqueta.textWrappingMode = etiquetaBase.textWrappingMode;
        etiqueta.overflowMode = etiquetaBase.overflowMode;
        etiqueta.raycastTarget = false;

        RectTransform rectBase = etiquetaBase.transform as RectTransform;
        RectTransform rect = objetoEtiqueta.transform as RectTransform;
        if (rectBase != null && rect != null)
        {
            rect.anchorMin = rectBase.anchorMin;
            rect.anchorMax = rectBase.anchorMax;
            rect.pivot = rectBase.pivot;
            rect.sizeDelta = rectBase.sizeDelta;
            rect.localScale = rectBase.localScale;
        }

        EscaladoFuentesGlobal.RegistrarClon(etiquetaBase, etiqueta);
        return etiqueta;
    }

    private void PosicionarControlBanter()
    {
        if (PanelGameplay == null || banterToggle == null || etiquetaBanter == null)
        {
            return;
        }

        if (banterToggle.transform.parent != PanelGameplay.transform)
        {
            return; // ya esta dentro de una fila de GameplayOptionsPanel
        }

        RectTransform toggleRect = banterToggle.transform as RectTransform;
        RectTransform etiquetaRect = etiquetaBanter.transform as RectTransform;
        RectTransform sliderRect = escalaTextoSlider != null
            ? escalaTextoSlider.transform as RectTransform
            : null;
        RectTransform etiquetaEscalaRect = etiquetaEscalaTexto != null
            ? etiquetaEscalaTexto.transform as RectTransform
            : null;
        if (toggleRect == null || etiquetaRect == null)
        {
            return;
        }

        float referenciaY;
        if (sliderRect != null)
        {
            referenciaY = sliderRect.anchoredPosition.y;
            if (etiquetaEscalaRect != null)
            {
                referenciaY = Mathf.Min(referenciaY, etiquetaEscalaRect.anchoredPosition.y);
            }
        }
        else
        {
            referenciaY = ObtenerPosicionYControlMasBajo(PanelGameplay.transform, null);
        }

        float etiquetaY = referenciaY + BanterEtiquetaOffsetY;
        float etiquetaX = etiquetaEscalaRect != null
            ? etiquetaEscalaRect.anchoredPosition.x
            : toggleRect.anchoredPosition.x;
        etiquetaRect.anchorMin = toggleRect.anchorMin;
        etiquetaRect.anchorMax = toggleRect.anchorMax;
        etiquetaRect.pivot = toggleRect.pivot;
        etiquetaRect.anchoredPosition = new Vector2(etiquetaX, etiquetaY);

        Vector2 posicionToggle = toggleRect.anchoredPosition;
        posicionToggle.y = etiquetaY + BanterToggleOffsetY;
        toggleRect.anchoredPosition = posicionToggle;
    }

    private void OnBanterToggleChanged(bool activo)
    {
        BanterBattleUI.EstablecerBantersHabilitados(activo);
        RuntimeAnalytics.TrackDesign("ui", "options", "banters_" + RuntimeAnalytics.BoolToken(activo));
    }

    private void AplicarBanters()
    {
        if (banterToggle != null && banterToggle.isOn != BanterBattleUI.BantersHabilitados)
        {
            BanterBattleUI.EstablecerBantersHabilitados(banterToggle.isOn);
        }
    }

    private void ActualizarEtiquetaBanter()
    {
        if (etiquetaBanter == null)
        {
            return;
        }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;
        if (idioma == TRADU.IdiomaIngles)
        {
            etiquetaBanter.text = "Character banter";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            etiquetaBanter.text = "Conversas dos personagens";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            etiquetaBanter.text = ChineseLocalization.Get("Diálogos de personajes", "Character banter");
        }
        else
        {
            etiquetaBanter.text = "Diálogos de personajes";
        }
    }


    private void CargarOpcionesVisuales()
    {
        AsegurarDropdownLimitadorFPS();

        bool postFx = PlayerPrefs.GetInt(PrefPostFx, 1) == 1;
        bool aa = PlayerPrefs.GetInt(PrefAA, 1) == 1;
        bool bloom = PlayerPrefs.GetInt(PrefBloom, 1) == 1;
        bool dof = PlayerPrefs.GetInt(PrefDoF, 0) == 1; // default: no blur de movimiento
        bool vsync = PlayerPrefs.GetInt(PrefVsync, 1) == 1;
        int fpsLimit = PlayerPrefs.GetInt(PrefFpsLimit, 60);

        if (postFxToggle != null) { postFxToggle.SetIsOnWithoutNotify(postFx); }
        if (aaToggle != null) { aaToggle.SetIsOnWithoutNotify(aa); }
        if (bloomToggle != null) { bloomToggle.SetIsOnWithoutNotify(bloom); }
        if (dofToggle != null) { dofToggle.SetIsOnWithoutNotify(dof); }
        if (vSyncToggle != null) { vSyncToggle.SetIsOnWithoutNotify(vsync); }

        if (fpsLimitDropdown != null)
        {
            fpsLimitDropdown.SetValueWithoutNotify(MapearFPSAIndice(fpsLimit));
        }

       
    }

    private void GuardarOpcionesVisuales()
    {
        if (postFxToggle != null) { PlayerPrefs.SetInt(PrefPostFx, postFxToggle.isOn ? 1 : 0); }
        if (aaToggle != null) { PlayerPrefs.SetInt(PrefAA, aaToggle.isOn ? 1 : 0); }
        if (bloomToggle != null) { PlayerPrefs.SetInt(PrefBloom, bloomToggle.isOn ? 1 : 0); }
        if (dofToggle != null) { PlayerPrefs.SetInt(PrefDoF, dofToggle.isOn ? 1 : 0); }
        if (vSyncToggle != null) { PlayerPrefs.SetInt(PrefVsync, vSyncToggle.isOn ? 1 : 0); }

        if (fpsLimitDropdown != null)
        {
            int fps = MapearIndiceAFPS(fpsLimitDropdown.value);
            PlayerPrefs.SetInt(PrefFpsLimit, fps);
        }

      
    }

    private void AplicarPreferenciasSyncYFPS()
    {
        bool vsync = PlayerPrefs.GetInt(PrefVsync, 1) == 1;
        QualitySettings.vSyncCount = LinuxDeckRuntime.ResolverVSyncCount(vsync);

        int fps = PlayerPrefs.GetInt(PrefFpsLimit, 60);
        Application.targetFrameRate = VisualPolishRuntime.ResolveTargetFrameRate(vsync, fps, SceneManager.GetActiveScene());
    }

    private void InicializarDropdownFPS()
    {
        if (fpsLimitDropdown == null) { return; }

        if (fpsLimitDropdown.options == null || fpsLimitDropdown.options.Count != 6)
        {
            fpsLimitDropdown.ClearOptions();
            fpsLimitDropdown.AddOptions(new List<string>
            {
                "30 FPS",
                "60 FPS",
                "120 FPS",
                "144 FPS",
                "240 FPS",
                "Sin limite"
            });
        }

        ActualizarTextosLimitadorFPS();
    }

    private void AsegurarDropdownLimitadorFPS()
    {
        if (fpsLimitDropdown == null)
        {
            fpsLimitDropdown = BuscarDropdownLimitadorFPSExistente();
        }

        if (fpsLimitDropdown == null)
        {
            CrearDropdownLimitadorFPS();
        }

        if (fpsLimitDropdown == null) { return; }

        InicializarDropdownFPS();
        fpsLimitDropdown.onValueChanged.RemoveListener(OnFPSLimitDropdownChanged);
        fpsLimitDropdown.onValueChanged.AddListener(OnFPSLimitDropdownChanged);
    }

    private TMP_Dropdown BuscarDropdownLimitadorFPSExistente()
    {
        if (PanelGraficos == null) { return null; }

        TMP_Dropdown[] dropdowns = PanelGraficos.GetComponentsInChildren<TMP_Dropdown>(true);
        for (int i = 0; i < dropdowns.Length; i++)
        {
            TMP_Dropdown dropdown = dropdowns[i];
            if (dropdown == null) { continue; }

            string nombre = dropdown.name.ToLowerInvariant();
            if (nombre.Contains("fps") || nombre.Contains("framerate"))
            {
                return dropdown;
            }
        }

        return null;
    }

    private void CrearDropdownLimitadorFPS()
    {
        if (PanelGraficos == null || graficosDropdown == null) { return; }

        Transform parent = graficosDropdown.transform.parent;
        if (parent == null) { parent = PanelGraficos.transform; }

        RectTransform dropdownBaseRect = graficosDropdown.transform as RectTransform;
        float baseY = dropdownBaseRect != null ? dropdownBaseRect.anchoredPosition.y : 0f;
        float fpsY = CalcularPosicionYLimitadorFPS(parent, baseY);

        GameObject clonDropdown = Instantiate(graficosDropdown.gameObject, parent);
        clonDropdown.name = "FPSLimitDropdown";
        fpsLimitDropdown = clonDropdown.GetComponent<TMP_Dropdown>();
        if (fpsLimitDropdown == null) { return; }

        RectTransform fpsRect = fpsLimitDropdown.transform as RectTransform;
        if (fpsRect != null && dropdownBaseRect != null)
        {
            fpsRect.anchorMin = dropdownBaseRect.anchorMin;
            fpsRect.anchorMax = dropdownBaseRect.anchorMax;
            fpsRect.pivot = dropdownBaseRect.pivot;
            fpsRect.sizeDelta = dropdownBaseRect.sizeDelta;
            fpsRect.anchoredPosition = new Vector2(dropdownBaseRect.anchoredPosition.x, fpsY);
        }

        fpsLimitDropdown.onValueChanged.RemoveAllListeners();
        CrearEtiquetaLimitadorFPS(parent, baseY, fpsY);
    }

    private float CalcularPosicionYLimitadorFPS(Transform parent, float fallbackY)
    {
        float minY = fallbackY;
        bool encontroControl = false;

        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform child = parent.GetChild(i) as RectTransform;
            if (child == null) { continue; }

            if (child.GetComponent<TMP_Dropdown>() == null
                && child.GetComponent<Toggle>() == null
                && child.GetComponent<Slider>() == null)
            {
                continue;
            }

            minY = encontroControl ? Mathf.Min(minY, child.anchoredPosition.y) : child.anchoredPosition.y;
            encontroControl = true;
        }

        return minY + FpsLimitOffsetY;
    }

    private void CrearEtiquetaLimitadorFPS(Transform parent, float baseY, float fpsY)
    {
        TextMeshProUGUI etiquetaBase = BuscarEtiquetaGraficos();
        if (etiquetaBase == null) { return; }

        GameObject clonEtiqueta = Instantiate(etiquetaBase.gameObject, parent);
        clonEtiqueta.name = "txtLimitadorFPS";
        fpsLimitLabel = clonEtiqueta.GetComponent<TextMeshProUGUI>();

        RectTransform etiquetaRect = clonEtiqueta.transform as RectTransform;
        RectTransform etiquetaBaseRect = etiquetaBase.transform as RectTransform;
        if (etiquetaRect != null && etiquetaBaseRect != null)
        {
            etiquetaRect.anchorMin = etiquetaBaseRect.anchorMin;
            etiquetaRect.anchorMax = etiquetaBaseRect.anchorMax;
            etiquetaRect.pivot = etiquetaBaseRect.pivot;
            etiquetaRect.sizeDelta = etiquetaBaseRect.sizeDelta;

            Vector2 posicion = etiquetaBaseRect.parent == parent
                ? etiquetaBaseRect.anchoredPosition
                : new Vector2(etiquetaBaseRect.anchoredPosition.x, baseY);
            posicion.y += fpsY - baseY;
            etiquetaRect.anchoredPosition = posicion;
        }

        ActualizarTextosLimitadorFPS();
    }

    private TextMeshProUGUI BuscarEtiquetaGraficos()
    {
        if (PanelGraficos == null) { return null; }

        TextMeshProUGUI[] textos = PanelGraficos.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < textos.Length; i++)
        {
            TextMeshProUGUI texto = textos[i];
            if (texto == null) { continue; }

            string nombre = texto.name.ToLowerInvariant();
            string contenido = texto.text.ToLowerInvariant();
            if (nombre.Contains("calidad") || contenido.Contains("calidad") || contenido.Contains("quality"))
            {
                return texto;
            }
        }

        return textos.Length > 0 ? textos[0] : null;
    }

    private void OnFPSLimitDropdownChanged(int _)
    {
        AplicarFPSLimit();
    }

    private void ActualizarTextosLimitadorFPS()
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;

        if (fpsLimitLabel == null && PanelGraficos != null)
        {
            Transform existente = PanelGraficos.transform.Find("txtLimitadorFPS");
            if (existente != null)
            {
                fpsLimitLabel = existente.GetComponent<TextMeshProUGUI>();
            }
        }

        if (fpsLimitLabel != null)
        {
            if (idioma == TRADU.IdiomaIngles)
            {
                fpsLimitLabel.text = "FPS Limit";
            }
            else if (idioma == TRADU.IdiomaPortugues)
            {
                fpsLimitLabel.text = "Limite de FPS";
            }
            else if (idioma == TRADU.IdiomaChinoSimplificado)
            {
                fpsLimitLabel.text = ChineseLocalization.Get("Limitador de FPS", "FPS Limit");
            }
            else
            {
                fpsLimitLabel.text = "Limitador de FPS";
            }
        }

        if (fpsLimitDropdown == null || fpsLimitDropdown.options == null || fpsLimitDropdown.options.Count < 6)
        {
            return;
        }

        if (idioma == TRADU.IdiomaIngles)
        {
            fpsLimitDropdown.options[5].text = "Unlimited";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            fpsLimitDropdown.options[5].text = "Sem limite";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            fpsLimitDropdown.options[5].text = ChineseLocalization.Get("Sin limite", "Unlimited");
        }
        else
        {
            fpsLimitDropdown.options[5].text = "Sin limite";
        }

        fpsLimitDropdown.RefreshShownValue();
    }

    private static int MapearIndiceAFPS(int idx)
    {
        switch (idx)
        {
            case 0: return 30;
            case 1: return 60;
            case 2: return 120;
            case 3: return 144;
            case 4: return 240;
            default: return 0; // sin limite
        }
    }

    private static int MapearFPSAIndice(int fps)
    {
        if (fps <= 0) { return 5; }
        if (fps <= 30) { return 0; }
        if (fps <= 60) { return 1; }
        if (fps <= 120) { return 2; }
        if (fps <= 144) { return 3; }
        return 4;
    }

    private void AplicarIdiomaPanelControles()
    {
        if (PanelControles == null) return;
        int childCount = PanelControles.transform.childCount;
        if (childCount <= 0) return;

        AsegurarPanelTeclas();
        if (panelTeclas != null)
        {
            // Los textos estaticos por idioma quedaron reemplazados por la lista de teclas reasignables.
            for (int i = 0; i < childCount; i++)
            {
                Transform hijo = PanelControles.transform.GetChild(i);
                if (hijo != panelTeclas.transform) { hijo.gameObject.SetActive(false); }
            }
            panelTeclas.gameObject.SetActive(true);
            panelTeclas.Refrescar();
            return;
        }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;
        int childIdioma = ObtenerIndicePanelIdioma(idioma, childCount);
        int panelesIdioma = Mathf.Min(3, childCount);

        for (int i = 0; i < panelesIdioma; i++)
        {
            PanelControles.transform.GetChild(i).gameObject.SetActive(i == childIdioma);
        }

        if (childIdioma >= panelesIdioma && panelesIdioma > 0)
        {
            PanelControles.transform.GetChild(0).gameObject.SetActive(true);
        }
    }

    private int ObtenerIdiomaSeleccionado()
    {
        Debug.Log("PT: " + (PortuguesToggle != null && PortuguesToggle.isOn));
        Debug.Log("EN: " + (EnglishToggle != null && EnglishToggle.isOn));
        Debug.Log("ES: " + (EspaniolToggle != null && EspaniolToggle.isOn));

        if (chinoSimplificadoToggle != null && chinoSimplificadoToggle.isOn)
            return TRADU.IdiomaChinoSimplificado;

        if (PortuguesToggle != null && PortuguesToggle.isOn)
            return TRADU.IdiomaPortugues;

        if (EnglishToggle != null && EnglishToggle.isOn)
            return TRADU.IdiomaIngles;

        return TRADU.IdiomaEspanol;
    }

public void OnEspanolToggle(bool isOn)
{
    if (!isOn) return;
    CambiarIdioma(TRADU.IdiomaEspanol);
}

public void OnEnglishToggle(bool isOn)
{
    if (!isOn) return;
    CambiarIdioma(TRADU.IdiomaIngles);
}

    public void OnPortuguesToggle(bool isOn)
    {
        if (!isOn) return;
        CambiarIdioma(TRADU.IdiomaPortugues);
    }

public void CambiarIdioma(int idioma)
{
    nIdioma = TRADU.NormalizarIdioma(idioma);
    PlayerPrefs.SetInt("nIdioma", nIdioma);
    PlayerPrefs.Save();

    if (TRADU.i != null)
    {
        TRADU.i.nIdioma = nIdioma;
        TRADU.i.TraducirTodosTextosSegunIdioma();
    }

    ActualizarEtiquetasAudio();
    ActualizarEtiquetaBrillo();
    TraducirDropdownGraficos();
    TraducirDropdownDificultad();
    ActualizarTextosLimitadorFPS();
    ActualizarEtiquetaBanter();
    ActualizarEtiquetaEscalaTexto();
    AplicarIdiomaPanelControles();
    RefrescarObjetosMenuDependientesIdioma();
    SetRestartRequiredText(string.Empty);
}

    public void OnChinoSimplificadoToggle(bool isOn)
    {
        if (!isOn) return;
        ChineseFontFallback.EnsureRegistered();
        CambiarIdioma(TRADU.IdiomaChinoSimplificado);
    }

    private void VincularSelectorChinoExistente()
    {
        if (chinoSimplificadoToggle != null || PanelIdioma == null) return;
        foreach (Toggle toggle in PanelIdioma.GetComponentsInChildren<Toggle>(true))
        {
            for (int i = 0; i < toggle.onValueChanged.GetPersistentEventCount(); i++)
            {
                if (toggle.onValueChanged.GetPersistentTarget(i) == this
                    && toggle.onValueChanged.GetPersistentMethodName(i) == nameof(OnChinoSimplificadoToggle))
                {
                    chinoSimplificadoToggle = toggle;
                    return;
                }
            }
        }
    }

    private void RefrescarObjetosMenuDependientesIdioma()
    {
        MenuController menu = FindFirstObjectByType<MenuController>(FindObjectsInactive.Include);
        if (menu != null)
        {
            menu.AplicarVersionesIdioma();
        }
    }

    private static int ObtenerIndicePanelIdioma(int idioma, int childCount)
    {
        if (idioma == TRADU.IdiomaIngles && childCount > 1)
        {
            return 1;
        }

        if (idioma == TRADU.IdiomaPortugues && childCount > 2)
        {
            return 2;
        }

    

        return 0;
    }

    private static string ObtenerTextoReinicio(int idioma)
    {
        if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            return ChineseLocalization.Get("Se requiere reiniciar para aplicar los cambios.", "Restart required to apply changes.");
        }
        if (idioma == TRADU.IdiomaIngles)
        {
            return "Restart required to apply changes.";
        }

        if (idioma == TRADU.IdiomaPortugues)
        {
            return "É preciso reiniciar para aplicar as alterações.";
        }

        return "Se requiere reiniciar para aplicar los cambios.";
    }

    private void SetRestartRequiredText(string text)
    {
        if (restartRequiredText != null)
        {
            restartRequiredText.text = text;
        }
    }

    private void AsegurarControlesAudioSfx()
    {
        if (PanelAudio == null || volMusicaSlider == null)
        {
            return;
        }

        if (etiquetaVolMusica == null)
        {
            etiquetaVolMusica = BuscarEtiquetaEnPanelAudio("txtMusicVolume", "music", "musica");
        }

        if (volSfxSlider == null)
        {
            Transform sliderExistente = PanelAudio.transform.Find("SliderSFX");
            if (sliderExistente != null)
            {
                volSfxSlider = sliderExistente.GetComponent<Slider>();
            }
        }

        if (etiquetaVolSfx == null)
        {
            Transform etiquetaExistente = PanelAudio.transform.Find("txtSfxVolume");
            if (etiquetaExistente != null)
            {
                etiquetaVolSfx = etiquetaExistente.GetComponent<TextMeshProUGUI>();
            }
        }

        if (etiquetaVolMusica == null)
        {
            return;
        }

        if (etiquetaVolSfx == null)
        {
            etiquetaVolSfx = CrearEtiquetaSfx();
        }

        if (volSfxSlider == null)
        {
            volSfxSlider = CrearSliderSfx();
        }

        RectTransform rectEtiquetaMusica = etiquetaVolMusica.transform as RectTransform;
        RectTransform rectSliderMusica = volMusicaSlider.transform as RectTransform;

        if (etiquetaVolSfx != null && rectEtiquetaMusica != null)
        {
            RectTransform rectEtiquetaSfx = etiquetaVolSfx.transform as RectTransform;
            if (rectEtiquetaSfx != null)
            {
                Vector2 posEtiqueta = rectEtiquetaSfx.anchoredPosition;
                posEtiqueta.y = rectEtiquetaMusica.anchoredPosition.y + AudioSfxOffsetY;
                rectEtiquetaSfx.anchoredPosition = posEtiqueta;
            }
        }

        if (volSfxSlider != null && rectSliderMusica != null)
        {
            RectTransform rectSliderSfx = volSfxSlider.transform as RectTransform;
            if (rectSliderSfx != null)
            {
                Vector2 posSlider = rectSliderSfx.anchoredPosition;
                posSlider.y = rectSliderMusica.anchoredPosition.y + AudioSfxOffsetY;
                rectSliderSfx.anchoredPosition = posSlider;
            }
        }

        AsegurarControlVolumenMaestro();

        // Las etiquetas de volumen son mucho mas altas que los sliders (rect escalado) y las clonadas (general y
        // efectos) quedan dibujadas despues: si reciben clics tapan al slider de musica y no se puede arrastrar.
        TextMeshProUGUI[] etiquetasAudio = { etiquetaVolMusica, etiquetaVolSfx, etiquetaVolMaestro };
        for (int i = 0; i < etiquetasAudio.Length; i++)
        {
            if (etiquetasAudio[i] != null) { etiquetasAudio[i].raycastTarget = false; }
        }
    }

    // Slider de volumen general: clon del de musica, ubicado debajo del control mas bajo del panel de audio.
    private void AsegurarControlVolumenMaestro()
    {
        if (volMaestroSlider == null)
        {
            Transform existente = PanelAudio.transform.Find("SliderMaster");
            if (existente != null) { volMaestroSlider = existente.GetComponent<Slider>(); }
        }
        if (etiquetaVolMaestro == null)
        {
            Transform existente = PanelAudio.transform.Find("txtMasterVolume");
            if (existente != null) { etiquetaVolMaestro = existente.GetComponent<TextMeshProUGUI>(); }
        }
        if (volMaestroSlider != null && etiquetaVolMaestro != null) { return; }

        // Los tres volumenes quedan juntos: general arriba, luego musica y efectos.
        // Musica y efectos bajan un poco para dejar lugar al general sin tocar el resto del panel.
        RectTransform rectSliderMusica = volMusicaSlider.transform as RectTransform;
        RectTransform rectEtiquetaMusica = etiquetaVolMusica.transform as RectTransform;
        RectTransform[] bajar =
        {
            rectSliderMusica, rectEtiquetaMusica,
            volSfxSlider != null ? volSfxSlider.transform as RectTransform : null,
            etiquetaVolSfx != null ? etiquetaVolSfx.transform as RectTransform : null
        };
        for (int i = 0; i < bajar.Length; i++)
        {
            if (bajar[i] == null) { continue; }
            Vector2 p = bajar[i].anchoredPosition;
            p.y -= AudioDesplazamientoMaestro;
            bajar[i].anchoredPosition = p;
        }
        float ySlider = rectSliderMusica.anchoredPosition.y - AudioSfxOffsetY;

        if (etiquetaVolMaestro == null)
        {
            GameObject clon = Instantiate(etiquetaVolMusica.gameObject, etiquetaVolMusica.transform.parent);
            clon.name = "txtMasterVolume";
            etiquetaVolMaestro = clon.GetComponent<TextMeshProUGUI>();
            RectTransform rect = clon.transform as RectTransform;
            Vector2 pos = rect.anchoredPosition;
            pos.y = ySlider + (rectEtiquetaMusica.anchoredPosition.y - rectSliderMusica.anchoredPosition.y);
            rect.anchoredPosition = pos;
        }

        if (volMaestroSlider == null)
        {
            GameObject clon = Instantiate(volMusicaSlider.gameObject, volMusicaSlider.transform.parent);
            clon.name = "SliderMaster";
            volMaestroSlider = clon.GetComponent<Slider>();
            RectTransform rect = clon.transform as RectTransform;
            Vector2 pos = rect.anchoredPosition;
            pos.y = ySlider;
            rect.anchoredPosition = pos;
            volMaestroSlider.minValue = 0f;
            volMaestroSlider.maxValue = 1f;
            volMaestroSlider.onValueChanged.AddListener(AjustesAudio.EstablecerVolumenMaestro);
        }
    }

    private TextMeshProUGUI CrearEtiquetaSfx()
    {
        if (etiquetaVolMusica == null)
        {
            return null;
        }

        GameObject clon = Instantiate(etiquetaVolMusica.gameObject, etiquetaVolMusica.transform.parent);
        clon.name = "txtSfxVolume";
        return clon.GetComponent<TextMeshProUGUI>();
    }

    private Slider CrearSliderSfx()
    {
        if (volMusicaSlider == null)
        {
            return null;
        }

        GameObject clon = Instantiate(volMusicaSlider.gameObject, volMusicaSlider.transform.parent);
        clon.name = "SliderSFX";
        return clon.GetComponent<Slider>();
    }

    private TextMeshProUGUI BuscarEtiquetaEnPanelAudio(string nombrePreferido, params string[] patrones)
    {
        if (PanelAudio == null)
        {
            return null;
        }

        Transform hijoDirecto = PanelAudio.transform.Find(nombrePreferido);
        if (hijoDirecto != null)
        {
            TextMeshProUGUI textoDirecto = hijoDirecto.GetComponent<TextMeshProUGUI>();
            if (textoDirecto != null)
            {
                return textoDirecto;
            }
        }

        TextMeshProUGUI[] textos = PanelAudio.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < textos.Length; i++)
        {
            TextMeshProUGUI texto = textos[i];
            if (texto == null)
            {
                continue;
            }

            string nombre = texto.name.ToLowerInvariant();
            string contenido = texto.text.ToLowerInvariant();
            for (int j = 0; j < patrones.Length; j++)
            {
                string patron = patrones[j];
                if (nombre.Contains(patron) || contenido.Contains(patron))
                {
                    return texto;
                }
            }
        }

        return null;
    }

    private void ActualizarEtiquetasAudio()
    {
        if (etiquetaVolMusica == null)
        {
            etiquetaVolMusica = BuscarEtiquetaEnPanelAudio("txtMusicVolume", "music", "musica");
        }

        if (etiquetaVolSfx == null)
        {
            etiquetaVolSfx = BuscarEtiquetaEnPanelAudio("txtSfxVolume", "sfx", "efect");
        }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;
        string textoMusica = "Volumen de la Musica";
        string textoSfx = "Volumen de Efectos";
        string textoMaestro = "Volumen General";

        if (idioma == TRADU.IdiomaIngles)
        {
            textoMusica = "Music Volume";
            textoSfx = "SFX Volume";
            textoMaestro = "Master Volume";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            textoMusica = "Volume da Musica";
            textoSfx = "Volume de Efeitos";
            textoMaestro = "Volume Geral";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            textoMusica = ChineseLocalization.Get("Volumen de la Musica", "Music Volume");
            textoSfx = ChineseLocalization.Get("Volumen de Efectos", "SFX Volume");
            textoMaestro = ChineseLocalization.Get("Volumen General", "Master Volume");
        }

        if (etiquetaVolMaestro != null)
        {
            etiquetaVolMaestro.text = textoMaestro;
        }

        if (etiquetaVolMusica != null)
        {
            etiquetaVolMusica.text = textoMusica;
        }

        if (etiquetaVolSfx != null)
        {
            etiquetaVolSfx.text = textoSfx;
        }
    }

    private static void ReposicionarSliderDebajo(RectTransform sliderRect)
    {
        if (sliderRect == null) { return; }
        RectTransform parent = sliderRect.parent as RectTransform;
        if (parent == null) { return; }

        float minY = float.MaxValue;
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform child = parent.GetChild(i) as RectTransform;
            if (child == null || child == sliderRect) { continue; }
            minY = Mathf.Min(minY, child.anchoredPosition.y);
        }

        if (minY == float.MaxValue) { minY = -140f; }

        Vector2 nuevaPos = sliderRect.anchoredPosition;
        nuevaPos.y = minY - 95f;
        sliderRect.anchoredPosition = nuevaPos;
    }

    private static TextMeshProUGUI ResolverEtiquetaSlider(Transform root)
    {
        if (root == null) { return null; }

        TextMeshProUGUI[] textos = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (textos == null || textos.Length == 0) { return null; }

        for (int i = 0; i < textos.Length; i++)
        {
            TextMeshProUGUI t = textos[i];
            if (t == null) { continue; }

            string n = t.name.ToLowerInvariant();
            string contenido = t.text.ToLowerInvariant();
            if (n.Contains("music") || n.Contains("vol") || contenido.Contains("volumen") || contenido.Contains("volume"))
            {
                return t;
            }
        }

        return textos[0];
    }

    

    private void ActualizarEtiquetaBrillo()
    {
        if (brilloLabel == null && brilloSlider != null)
        {
            brilloLabel = ResolverEtiquetaSlider(brilloSlider.transform);
        }

        if (brilloLabel == null) { return; }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : nIdioma;
        if (idioma == TRADU.IdiomaIngles)
        {
            brilloLabel.text = "Brightness";
        }
        else if (idioma == TRADU.IdiomaPortugues)
        {
            brilloLabel.text = "Brilho";
        }
        else if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            brilloLabel.text = ChineseLocalization.Get("Brillo", "Brightness");
        }
        else
        {
            brilloLabel.text = "Brillo";
        }
    }


    public GameObject confirmarSalir;


    public void btnSalir()
    {
        RuntimeAnalytics.TrackDesign("ui", "options", "quit_button");
        if (confirmarSalir != null)
        {
            confirmarSalir.SetActive(true);
        }
        else
        {
            OnSalir();
        }
    }

    public void noSalir()
    {

        confirmarSalir.SetActive(false);
    }    
       


}

public static class AjustesAudio
{
    public const string PrefVolMusica = "Vol_Musica";
    public const string PrefVolSfx = "Vol_SFX";
    public const string PrefVolMaestro = "Vol_Maestro";
    public const float VolumenMaestroPorDefecto = 1f;
    public const float VolumenMusicaPorDefecto = 0.6f;
    // Atenuacion general de la musica (-15%) aplicada sobre el valor del slider.
    public const float AtenuacionMusica = 0.85f;
    public const float VolumenSfxPorDefecto = 0.8f;
    private const float AumentoVolumenSfx = 0.15f;

    static readonly Dictionary<int, float> volumenesBaseAudioSource = new Dictionary<int, float>();
    static float? volumenSfxCache;

    public static event Action<float> VolumenSfxCambiado;

    // Volumen general: escala todo el audio del juego (musica, efectos, ambiente y narrador).
    public static float ObtenerVolumenMaestro()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolMaestro, VolumenMaestroPorDefecto));
    }

    public static void EstablecerVolumenMaestro(float volumen)
    {
        float v = Mathf.Clamp01(volumen);
        PlayerPrefs.SetFloat(PrefVolMaestro, v);
        AudioListener.volume = v;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AplicarVolumenMaestroAlIniciar()
    {
        AudioListener.volume = ObtenerVolumenMaestro();
    }

    public static float ObtenerVolumenMusica()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolMusica, VolumenMusicaPorDefecto));
    }

    public static void EstablecerVolumenMusica(float volumen)
    {
        PlayerPrefs.SetFloat(PrefVolMusica, Mathf.Clamp01(volumen));
    }

    public static float EscalarVolumenMusica(float volumen)
    {
        return Mathf.Clamp01(volumen) * AtenuacionMusica;
    }

    private static float? pruebaSfx;

    internal static void PrevisualizarSfx(float? volumen)
    {
        float anterior = ObtenerVolumenSfx();
        pruebaSfx = volumen;
        float actual = ObtenerVolumenSfx();
        if (anterior != actual) VolumenSfxCambiado?.Invoke(actual);
    }

    public static float ObtenerVolumenSfx()
    {
        if (pruebaSfx.HasValue) return pruebaSfx.Value;
        if (!volumenSfxCache.HasValue)
        {
            volumenSfxCache = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolSfx, VolumenSfxPorDefecto));
        }

        return volumenSfxCache.Value;
    }

    public static void EstablecerVolumenSfx(float volumen)
    {
        float volumenClamped = Mathf.Clamp01(volumen);
        bool cambio = !volumenSfxCache.HasValue || !Mathf.Approximately(volumenSfxCache.Value, volumenClamped);
        volumenSfxCache = volumenClamped;
        PlayerPrefs.SetFloat(PrefVolSfx, volumenClamped);

        if (cambio)
        {
            VolumenSfxCambiado?.Invoke(volumenClamped);
        }
    }

    public static float EscalarVolumenSfx(float volumenBase = 1f)
    {
        float volumen = ObtenerVolumenSfx();
        float volumenSfxEfectivo = volumen <= 0f ? 0f : Mathf.Clamp01(volumen + AumentoVolumenSfx);
        return Mathf.Max(0f, volumenBase) * volumenSfxEfectivo;
    }

    public static void RegistrarAudioSource(AudioSource audioSource)
    {
        if (audioSource == null)
        {
            return;
        }

        int id = audioSource.GetInstanceID();
        if (!volumenesBaseAudioSource.ContainsKey(id))
        {
            volumenesBaseAudioSource[id] = Mathf.Max(0f, audioSource.volume);
        }
    }

    public static void EstablecerVolumenBase(AudioSource audioSource, float volumenBase)
    {
        if (audioSource == null)
        {
            return;
        }

        volumenesBaseAudioSource[audioSource.GetInstanceID()] = Mathf.Max(0f, volumenBase);
    }

    public static float ObtenerVolumenBase(AudioSource audioSource)
    {
        if (audioSource == null)
        {
            return 1f;
        }

        RegistrarAudioSource(audioSource);
        return volumenesBaseAudioSource[audioSource.GetInstanceID()];
    }

    public static void AplicarVolumenSfx(AudioSource audioSource)
    {
        if (audioSource == null)
        {
            return;
        }

        float volumenBase = ObtenerVolumenBase(audioSource);
        audioSource.volume = Mathf.Clamp01(EscalarVolumenSfx(volumenBase));
    }

    public static void AplicarVolumenSfx(AudioSource audioSource, float volumenBase)
    {
        if (audioSource == null)
        {
            return;
        }

        EstablecerVolumenBase(audioSource, volumenBase);
        audioSource.volume = Mathf.Clamp01(EscalarVolumenSfx(volumenBase));
    }

    public static AudioSource ObtenerOAgregarAudioSource(GameObject owner, ref AudioSource audioSource)
    {
        if (audioSource == null && owner != null)
        {
            audioSource = owner.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = owner.AddComponent<AudioSource>();
            }
        }

        RegistrarAudioSource(audioSource);
        return audioSource;
    }

    public static void ReproducirClipEnPunto(AudioClip clip, Vector3 posicion, float volumenBase = 1f)
    {
        if (clip == null)
        {
            return;
        }

        GameObject tempAudio = new GameObject("TempSFX");
        tempAudio.transform.position = posicion;

        AudioSource audioSource = tempAudio.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.clip = clip;
        AplicarVolumenSfx(audioSource, volumenBase);
        audioSource.Play();

        UnityEngine.Object.Destroy(tempAudio, clip.length + 0.1f);
    }

    public static void AplicarVolumenSfxEnEscena(params AudioSource[] audiosExcluidos)
    {
        HashSet<int> idsExcluidos = new HashSet<int>();
        if (audiosExcluidos != null)
        {
            for (int i = 0; i < audiosExcluidos.Length; i++)
            {
                AudioSource audioExcluido = audiosExcluidos[i];
                if (audioExcluido != null)
                {
                    idsExcluidos.Add(audioExcluido.GetInstanceID());
                }
            }
        }

        if (MusicManager.Instance != null)
        {
            AudioSource[] audioSourcesMusica = MusicManager.Instance.GetComponents<AudioSource>();
            for (int i = 0; i < audioSourcesMusica.Length; i++)
            {
                AudioSource audioMusica = audioSourcesMusica[i];
                if (audioMusica != null)
                {
                    idsExcluidos.Add(audioMusica.GetInstanceID());
                }
            }
        }

        AudioSource[] audioSources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < audioSources.Length; i++)
        {
            AudioSource audioSource = audioSources[i];
            if (audioSource == null || idsExcluidos.Contains(audioSource.GetInstanceID()))
            {
                continue;
            }

            AplicarVolumenSfx(audioSource);
        }
    }

    
}






