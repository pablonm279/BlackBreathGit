using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class EscaladoFuentesGlobal : MonoBehaviour
{
    public const string PrefEscalaTexto = "ui_escala_texto";
    public const float EscalaMinima = 0.8f;
    public const float EscalaMaxima = 1.15f;
    public const float EscalaPorDefecto = 1f;
    // Mantener el valor elegido y los extremos del control en unidades de usuario.
    // La nueva base se aplica una sola vez a las medidas de diseño.
    internal const float FactorLectura = 1.15f;
    internal static float EscalaDeDibujo => EscalaTextoActual * FactorLectura;
    // Pantalla de 7" a 1280x800: el texto arranca mas grande para que se lea comodo en la mano.
    // Solo es el valor inicial; si el jugador ya eligio una escala, se respeta la suya.
    public const float EscalaPorDefectoSteamDeck = 1.10f;

    public static float EscalaPorDefectoPlataforma
    {
        get { return PlataformaRuntime.EsSteamDeck ? EscalaPorDefectoSteamDeck : EscalaPorDefecto; }
    }

    private static EscaladoFuentesGlobal instance;

    private readonly Dictionary<int, EstadoFuente> fuentes = new Dictionary<int, EstadoFuente>();
    private readonly Dictionary<int, EstadoTextoLegacy> textosLegacy = new Dictionary<int, EstadoTextoLegacy>();
    private bool aplicandoEscala;
    private readonly HashSet<TextMeshProUGUI> pendientes = new();
    private readonly List<TextMeshProUGUI> procesando = new();

    private sealed class EstadoFuente
    {
        public TextMeshProUGUI texto;
        public float fontSize;
        public float fontSizeMin;
        public float fontSizeMax;
        // Caché de ejecución. Se reconstruye al registrar cada texto.
        [System.NonSerialized] public bool ajustePorDesborde;
    }

    private sealed class EstadoTextoLegacy
    {
        public Text texto;
        public int fontSize;
        public int resizeTextMinSize;
        public int resizeTextMaxSize;
    }

    public static float EscalaTextoActual
    {
        get
        {
            return Mathf.Clamp(
                PlayerPrefs.GetFloat(PrefEscalaTexto, EscalaPorDefectoPlataforma),
                EscalaMinima,
                EscalaMaxima);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstadoEstatico()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Inicializar()
    {
        if (instance != null) { return; }

        GameObject go = new GameObject("EscaladoFuentesGlobal");
        instance = go.AddComponent<EscaladoFuentesGlobal>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        TRADU.IdiomaActualizado += ActualizarEtiquetasLegacy;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextoCambiado);
    }

    private void OnDestroy()
    {
        if (instance != this) { return; }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        TRADU.IdiomaActualizado -= ActualizarEtiquetasLegacy;
        Canvas.preWillRenderCanvases -= ProcesarPendientes;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextoCambiado);
        instance = null;
    }

    public static void EstablecerEscalaTexto(float escala)
    {
        float escalaValida = Mathf.Clamp(escala, EscalaMinima, EscalaMaxima);
        PlayerPrefs.SetFloat(PrefEscalaTexto, escalaValida);

        AsegurarInstancia();
        instance.AplicarEscalaRegistrada();
    }

    public static void RegistrarClon(TextMeshProUGUI textoOriginal, TextMeshProUGUI textoClonado)
    {
        if (textoOriginal == null || textoClonado == null) { return; }

        AsegurarInstancia();
        instance.RegistrarClonInterno(textoOriginal, textoClonado);
    }

    // Los constructores dinámicos aún modifican mínimos, máximos y estilo después de crear TMP.
    // Resolverlos antes del primer layout, sin esperar al aviso de malla ya dibujada.
    internal static void PrepararAntesDeDibujar(TextMeshProUGUI texto)
    {
        if (instance && texto && instance.pendientes.Add(texto) && instance.pendientes.Count == 1)
            Canvas.preWillRenderCanvases += instance.ProcesarPendientes;
    }

    internal static void RegistrarTamanoBase(TextMeshProUGUI texto)
    {
        if (instance == null || !DebeEscalar(texto)) { return; }

        EstadoFuente estado = CrearEstado(texto);
        instance.fuentes[texto.GetInstanceID()] = estado;
        instance.AplicarEstado(estado);
    }

    private static void AsegurarInstancia()
    {
        if (instance == null)
        {
            Inicializar();
        }
    }

    private void OnSceneLoaded(Scene escena, LoadSceneMode modo)
    {
        // Aplicar la preferencia antes del primer dibujo, sólo en la escena nueva.
        LimpiarReferenciasDestruidas();
        var textos = new List<TextMeshProUGUI>();
        var etiquetas = new List<Text>();
        foreach (var raiz in escena.GetRootGameObjects())
        {
            raiz.GetComponentsInChildren(true, textos);
            foreach (var texto in textos) RegistrarYAplicar(texto);
            raiz.GetComponentsInChildren(true, etiquetas);
            foreach (var etiqueta in etiquetas) RegistrarYAplicar(etiqueta);
        }
        ActualizarEtiquetasLegacy(TRADU.i != null ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaIngles));
    }

    private void ActualizarEtiquetasLegacy(int idioma)
    {
        // Los Toggle de opciones usan UI.Text, que no participa del fallback de TMP.
        Font fuente = Resources.Load<Font>(idioma == TRADU.IdiomaChinoSimplificado
            ? ChineseFontFallback.FontResourcePath : TipografiaInterfaz.RutaDetalle);
        if (fuente == null) return;
        foreach (var estado in textosLegacy.Values)
            if (estado.texto != null && estado.texto.font != fuente && estado.texto.GetComponentInParent<Toggle>(true) != null)
                estado.texto.font = fuente;
    }

    private void AplicarEscalaRegistrada()
    {
        LimpiarReferenciasDestruidas();

        aplicandoEscala = true;
        foreach (KeyValuePair<int, EstadoFuente> entrada in fuentes)
        {
            AplicarEstado(entrada.Value);
        }

        foreach (KeyValuePair<int, EstadoTextoLegacy> entrada in textosLegacy)
        {
            AplicarEstado(entrada.Value);
        }
        aplicandoEscala = false;
    }

    private void OnTextoCambiado(Object objeto)
    {
        if (aplicandoEscala) { return; }

        TextMeshProUGUI texto = objeto as TextMeshProUGUI;
        if (texto == null) return;
        // TMP avisa al terminar la malla. Posponer sólo el escalado y los desbordes.
        if (fuentes.TryGetValue(texto.GetInstanceID(), out var estado) &&
            (estado.ajustePorDesborde || !TipografiaInterfaz.Desborda(texto))) return;

        if (pendientes.Add(texto) && pendientes.Count == 1)
            Canvas.preWillRenderCanvases += ProcesarPendientes;
    }

    private void ProcesarPendientes()
    {
        if (aplicandoEscala) return;
        Canvas.preWillRenderCanvases -= ProcesarPendientes;
        procesando.AddRange(pendientes);
        pendientes.Clear();
        foreach (var texto in procesando)
        {
            if (texto == null) continue;
            if (!fuentes.TryGetValue(texto.GetInstanceID(), out var estado))
            {
                RegistrarYAplicar(texto);
                if (!fuentes.TryGetValue(texto.GetInstanceID(), out estado)) continue;
            }
            if (!estado.ajustePorDesborde && TipografiaInterfaz.Desborda(texto) &&
                TipografiaInterfaz.AjustarCaja(texto))
            {
                estado.ajustePorDesborde = true;
                float escala = EscalaDeDibujo;
                estado.fontSizeMin = texto.fontSizeMin / escala;
                estado.fontSizeMax = texto.fontSizeMax / escala;
            }
        }
        procesando.Clear();
    }

    private void RegistrarYAplicar(TextMeshProUGUI texto)
    {
        if (!DebeEscalar(texto)) { return; }

        int id = texto.GetInstanceID();
        if (!fuentes.TryGetValue(id, out EstadoFuente estado))
        {
            estado = CrearEstado(texto);
            fuentes.Add(id, estado);
        }

        AplicarEstado(estado);
    }

    private void RegistrarYAplicar(Text texto)
    {
        if (!DebeEscalar(texto)) { return; }

        int id = texto.GetInstanceID();
        if (!textosLegacy.TryGetValue(id, out EstadoTextoLegacy estado))
        {
            estado = new EstadoTextoLegacy
            {
                texto = texto,
                fontSize = texto.fontSize,
                resizeTextMinSize = texto.resizeTextMinSize,
                resizeTextMaxSize = texto.resizeTextMaxSize
            };
            textosLegacy.Add(id, estado);
        }

        AplicarEstado(estado);
    }

    private void RegistrarClonInterno(TextMeshProUGUI textoOriginal, TextMeshProUGUI textoClonado)
    {
        if (!DebeEscalar(textoClonado)) { return; }

        int idOriginal = textoOriginal.GetInstanceID();
        if (!fuentes.TryGetValue(idOriginal, out EstadoFuente estadoOriginal))
        {
            estadoOriginal = CrearEstado(textoOriginal);
            fuentes[idOriginal] = estadoOriginal;
            AplicarEstado(estadoOriginal);
        }

        EstadoFuente estadoClonado = new EstadoFuente
        {
            texto = textoClonado,
            fontSize = estadoOriginal.fontSize,
            fontSizeMin = estadoOriginal.fontSizeMin,
            fontSizeMax = estadoOriginal.fontSizeMax
        };

        fuentes[textoClonado.GetInstanceID()] = estadoClonado;
        AplicarEstado(estadoClonado);
    }

    private static EstadoFuente CrearEstado(TextMeshProUGUI texto)
    {
        return new EstadoFuente
        {
            texto = texto,
            fontSize = texto.fontSize,
            fontSizeMin = texto.fontSizeMin,
            fontSizeMax = texto.fontSizeMax
        };
    }

    private void AplicarEstado(EstadoFuente estado)
    {
        if (estado == null || estado.texto == null) { return; }

        float escala = EscalaDeDibujo;
        bool estabaAplicando = aplicandoEscala;
        aplicandoEscala = true;
        if (estado.texto.enableAutoSizing && estado.fontSizeMax <= 0f)
        {
            estado.fontSizeMax = Mathf.Max(estado.fontSize, estado.texto.fontSizeMax);
            estado.fontSizeMin = estado.fontSizeMax * .7f;
        }
        // Si el mínimo aumenta junto al máximo, TMP puede ocultar incluso el
        // primer carácter de una cifra en una fila baja. Dejar margen de ajuste
        // sólo en las etiquetas automáticas. TMP elige el mayor tamaño que entra.
        estado.texto.fontSizeMin = estado.texto.enableAutoSizing
            ? Mathf.Min(estado.fontSizeMin * Mathf.Min(1f, escala), estado.fontSizeMax * .54f)
            : estado.fontSizeMin * escala;
        estado.texto.fontSizeMax = estado.fontSizeMax * escala;
        estado.texto.fontSize = estado.fontSize * escala;
        aplicandoEscala = estabaAplicando;
    }

    private static void AplicarEstado(EstadoTextoLegacy estado)
    {
        if (estado == null || estado.texto == null) { return; }

        float escala = EscalaDeDibujo;
        estado.texto.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(estado.resizeTextMinSize * Mathf.Min(1f, escala)));
        estado.texto.resizeTextMaxSize = Mathf.Max(1, Mathf.RoundToInt(estado.resizeTextMaxSize * escala));
        estado.texto.fontSize = Mathf.Max(1, Mathf.RoundToInt(estado.fontSize * escala));
    }

    private static bool DebeEscalar(TextMeshProUGUI texto)
    {
        if (texto == null || !texto.gameObject.scene.IsValid()) { return false; }

        Canvas canvas = texto.GetComponentInParent<Canvas>(true);
        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace) { return false; }

        // La guía mide y escala sus líneas al cambiar la preferencia.
        if (texto.GetComponentInParent<PanelSendero>(true) != null) return false;
        if (texto.GetComponentInParent<FloatingTextAnimator>(true) != null) { return false; }
        if (texto.GetComponentInParent<TextoFlotanteManager>(true) != null) { return false; }
        if (texto.GetComponentInParent<AutodestruirDelay>(true) != null) { return false; }
        if (texto.GetComponentInParent<UnidadCanvas>(true) != null) { return false; }

        string ruta = ObtenerRutaJerarquia(texto.transform);
        return !ruta.Contains("floating")
            && !ruta.Contains("flotante")
            && !ruta.Contains("puntoorigenalertas");
    }

    private static bool DebeEscalar(Text texto)
    {
        if (texto == null || !texto.gameObject.scene.IsValid()) { return false; }

        Canvas canvas = texto.GetComponentInParent<Canvas>(true);
        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace) { return false; }

        if (texto.GetComponentInParent<FloatingTextAnimator>(true) != null) { return false; }
        if (texto.GetComponentInParent<TextoFlotanteManager>(true) != null) { return false; }
        if (texto.GetComponentInParent<AutodestruirDelay>(true) != null) { return false; }
        if (texto.GetComponentInParent<UnidadCanvas>(true) != null) { return false; }

        string ruta = ObtenerRutaJerarquia(texto.transform);
        return !ruta.Contains("floating")
            && !ruta.Contains("flotante")
            && !ruta.Contains("puntoorigenalertas");
    }

    private static string ObtenerRutaJerarquia(Transform transformActual)
    {
        System.Text.StringBuilder ruta = new System.Text.StringBuilder(96);
        while (transformActual != null)
        {
            if (ruta.Length > 0) { ruta.Insert(0, '/'); }
            ruta.Insert(0, transformActual.name);
            transformActual = transformActual.parent;
        }

        return ruta.ToString().ToLowerInvariant();
    }

    private void LimpiarReferenciasDestruidas()
    {
        List<int> idsDestruidos = new List<int>();
        foreach (KeyValuePair<int, EstadoFuente> entrada in fuentes)
        {
            if (entrada.Value != null && entrada.Value.texto != null) { continue; }
            idsDestruidos.Add(entrada.Key);
        }

        for (int i = 0; i < idsDestruidos.Count; i++)
        {
            fuentes.Remove(idsDestruidos[i]);
        }

        idsDestruidos.Clear();
        foreach (KeyValuePair<int, EstadoTextoLegacy> entrada in textosLegacy)
        {
            if (entrada.Value != null && entrada.Value.texto != null) { continue; }
            idsDestruidos.Add(entrada.Key);
        }

        for (int i = 0; i < idsDestruidos.Count; i++)
        {
            textosLegacy.Remove(idsDestruidos[i]);
        }
    }
}
