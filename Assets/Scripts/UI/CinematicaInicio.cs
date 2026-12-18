using System;
using System.Collections;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class CinematicaInicio : MonoBehaviour
{
    int zona;
    const float SegundosOmitir = 1f;
    public static bool EnCurso { get; private set; }

    static string Carpeta(int id) => id switch
    {
        PrePartidaManager.ZonaBosqueArdiente => "Glein",
        PrePartidaManager.ZonaPasoVientoHelado => "Frozenwind",
        PrePartidaManager.ZonaNedukazal => "Nedukazal",
        _ => null
    };

    static string Clave(int id) => "IntroRegional.Visitada." + id;
    public static bool PuedeRepetir(int id) => Carpeta(id) != null && PlayerPrefs.GetInt(Clave(id)) == 1;

    // Conservar las visitas incluso si se sustituye la campaña antes del autoguardado.
    public static bool RegistrarVisita(int id)
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(SaveGameService.DirectorioEnsayo)) return false;
#endif
        if (Carpeta(id) == null || PuedeRepetir(id)) return false;
        PlayerPrefs.SetInt(Clave(id), 1);
        PlayerPrefs.Save();
        return true;
    }

    VideoPlayer video;
    AudioSource sonido;
    RawImage pantalla;
    TMP_Text subtitulo;
    CanvasGroup tituloRegion;
    CanvasGroup contenido, aviso;
    readonly RectTransform[] bordes = new RectTransform[4];
    const float AnchoAviso = 360f, AltoAviso = 62f, Grosor = 3f;
    bool fin, pausaPrevia, audioActivo;
    EventSystem eventos;
    bool navegacionPrevia;
    float ocultar, inicio = -1;
    int pulsador;

    public static IEnumerator Reproducir(int zona = 0)
    {
        if (EnCurso || (zona != 0 && Carpeta(zona) == null)) yield break;
        int idioma = TRADU.NormalizarIdioma(TRADU.i != null ? TRADU.i.nIdioma :
            PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaIngles));
        var (pista, ayuda) = idioma switch
        {
            TRADU.IdiomaEspanol => ("es", "Mantén para omitir"),
            TRADU.IdiomaPortugues => ("pt-BR", "Segure para pular"),
            TRADU.IdiomaChinoSimplificado => ("zh-Hans", "长按跳过"),
            _ => ("en", "Hold to skip")
        };
        string ruta = Path.Combine(Application.streamingAssetsPath, "Intro");
        if (zona != 0) ruta = Path.Combine(ruta, Carpeta(zona));
        string archivo = Path.Combine(ruta, pista == "es" ? "es.webm" : "en.webm");
        var raiz = new GameObject("CinematicaInicio", typeof(RectTransform), typeof(Canvas));
        var cine = raiz.AddComponent<CinematicaInicio>();
        cine.zona = zona;
        EnCurso = true;
        try
        {
            yield return cine.Proyectar(archivo, Path.Combine(ruta, pista + ".srt"), ayuda, zona != 0 ? pista : null);
        }
        finally
        {
            EnCurso = false;
            if (raiz != null)
            {
                raiz.SetActive(false);
                Destroy(raiz);
            }
        }
    }

    IEnumerator Proyectar(string archivo, string pista, string ayuda, string idiomaRegion)
    {
        (double desde, double hasta, string texto)[] frases;
        try
        {
            if (!File.Exists(archivo)) throw new FileNotFoundException(archivo);
            frases = LeerSubtitulos(pista);
            CrearInterfaz(ayuda);
            if (idiomaRegion != null)
            {
                // Por encima del fader de campaña y por debajo de la carga.
                GetComponent<Canvas>().sortingOrder = 32762;
                CrearTituloRegion(idiomaRegion);
            }
            eventos = EventSystem.current;
            if (eventos != null)
            {
                navegacionPrevia = eventos.sendNavigationEvents;
                eventos.sendNavigationEvents = false;
            }
            pausaPrevia = AudioListener.pause;
            audioActivo = true;
            AudioListener.pause = true;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            sonido.ignoreListenerPause = true;
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.renderMode = VideoRenderMode.APIOnly;
            video.source = VideoSource.Url;
            video.url = archivo;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.controlledAudioTrackCount = 1;
            video.EnableAudioTrack(0, true);
            video.SetTargetAudioSource(0, sonido);
            video.loopPointReached += _ => fin = true;
            video.errorReceived += (_, error) => { Debug.LogWarning("[Intro] " + error); fin = true; };
            video.Prepare();
        }
        catch (Exception error)
        {
            Debug.LogWarning("[Intro] " + error.Message);
            yield break;
        }

        float limite = Time.realtimeSinceStartup + 12f;
        while (!fin && !video.isPrepared && Time.realtimeSinceStartup < limite)
            yield return null;
        if (fin || !video.isPrepared)
        {
            if (!fin) Debug.LogWarning("[Intro] Tiempo de preparación agotado.");
            yield break;
        }

        video.Play();
        int indice = 0;
        long frame = -1;
        limite = Time.realtimeSinceStartup + 10f;
        while (!fin && !Omitir())
        {
            if (frame != video.frame || !Application.isFocused)
            {
                frame = video.frame;
                limite = Time.realtimeSinceStartup + 10f;
            }
            else if (Time.realtimeSinceStartup > limite)
            {
                Debug.LogWarning("[Intro] Reproducción detenida.");
                break;
            }
            if (video.texture != null && pantalla.texture != video.texture)
                pantalla.texture = video.texture;
            pantalla.enabled = pantalla.texture != null;
            double t = video.time;
            if (tituloRegion != null)
            {
                bool nedu = zona == PrePartidaManager.ZonaNedukazal;
                tituloRegion.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(
                    ((float)t - (nedu ? 42.35f : 38.83f)) / 1.02f,
                    ((nedu ? 45.95f : 42.82f) - (float)t) / 1.2f));
            }
            while (indice < frases.Length && t >= frases[indice].hasta) indice++;
            subtitulo.text = indice < frases.Length && t >= frases[indice].desde
                ? frases[indice].texto : string.Empty;
            yield return null;
        }
        while (contenido.alpha > 0)
        {
            contenido.alpha = Mathf.MoveTowards(contenido.alpha, 0, Time.unscaledDeltaTime / 0.75f);
            sonido.volume = contenido.alpha;
            yield return null;
        }
    }

    void OnDisable()
    {
        if (video != null) video.Stop();
        if (eventos != null) eventos.sendNavigationEvents = navegacionPrevia;
        if (audioActivo) AudioListener.pause = pausaPrevia;
        audioActivo = false;
    }

    void OnApplicationFocus(bool foco)
    {
        if (!foco) pulsador = 0;
    }

    bool Omitir()
    {
        float ahora = Time.unscaledTime;
        bool tecla = Input.GetKey(KeyCode.Escape);
        bool boton = false;
#if ENABLE_INPUT_SYSTEM
        boton = Gamepad.current != null && Gamepad.current.buttonNorth.isPressed;
#endif
        // Solo cuenta una pulsación nueva, nunca la que cerró el aviso de guardado.
        if (!Application.isFocused || (pulsador == 1 && !tecla) || (pulsador == 2 && !boton))
            pulsador = 0;
        if (Application.isFocused && pulsador == 0)
        {
            if (EntradaMando.EscapeDown() && Input.GetKeyDown(KeyCode.Escape)) { pulsador = 1; inicio = ahora; }
            else if (EntradaMando.SaltarIntroDown()) { pulsador = 2; inicio = ahora; }
        }
        if (Input.anyKeyDown || pulsador != 0) ocultar = ahora + 2.6f;
        aviso.alpha = Mathf.MoveTowards(aviso.alpha, ahora < ocultar ? 0.76f : 0, Time.unscaledDeltaTime * 3f);
        float fraccion = pulsador == 0 ? 0 : (ahora - inicio) / SegundosOmitir;
        DibujarContorno(Mathf.Clamp01(fraccion));
        return fraccion >= 1;
    }

    void DibujarContorno(float fraccion)
    {
        // Recorrer el perímetro en sentido horario a velocidad constante.
        float restante = fraccion * 2f * (AnchoAviso + AltoAviso);
        for (int i = 0; i < bordes.Length; i++)
        {
            bool horizontal = i % 2 == 0;
            float largo = horizontal ? AnchoAviso : AltoAviso;
            float tramo = Mathf.Clamp(restante, 0, largo);
            bordes[i].sizeDelta = horizontal ? new Vector2(tramo, Grosor) : new Vector2(Grosor, tramo);
            restante -= largo;
        }
    }

    static (double, double, string)[] LeerSubtitulos(string ruta)
    {
        double Segundos(string valor) => TimeSpan.ParseExact(valor, @"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture).TotalSeconds;
        string[] bloques = File.ReadAllText(ruta).Replace("\r", "").Trim().Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        return Array.ConvertAll(bloques, bloque =>
        {
            string[] lineas = bloque.Split(new[] { '\n' }, 3);
            string[] marcas = lineas[1].Split(new[] { " --> " }, StringSplitOptions.None);
            return (Segundos(marcas[0]), Segundos(marcas[1]), lineas[2]);
        });
    }

    static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 tam, Vector2 pos)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = ancla;
        rect.sizeDelta = tam;
        rect.anchoredPosition = pos;
        return rect;
    }

    static TMP_Text Texto(RectTransform rect, string valor, float tam, TMP_FontAsset fuente)
    {
        var texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(texto, fuente);
        texto.fontSize = tam;
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        TipografiaInterfaz.Contorno(texto, Color.black, 0.22f);
        texto.text = valor;
        return texto;
    }

    void CrearTituloRegion(string idioma)
    {
        var (articulo, nombre) = idioma switch
        {
            "es" => ("EL", "BOSQUE ARDIENTE"),
            "pt-BR" => ("A", "FLORESTA ARDENTE"),
            "zh-Hans" => ("", "燃烧之森"),
            _ => ("THE", "BURNING FOREST")
        };
        bool nedu = zona == PrePartidaManager.ZonaNedukazal;
        if (nedu)
            (articulo, nombre) = ("", idioma == "zh-Hans" ? "内杜卡赞" : "NEDUKAZAL");
        else if (zona == PrePartidaManager.ZonaPasoVientoHelado)
            (articulo, nombre) = idioma switch
            {
                "es" => ("PASO", "VIENTOHELADO"),
                "pt-BR" => ("PASSAGEM DO", "VENTO GELADO"),
                "zh-Hans" => ("", "冰风隘口"),
                _ => ("", "FROZENWIND PASSAGE")
            };
        var centro = new Vector2(.5f, .5f);
        var caja = Panel(contenido.transform, "TituloRegion", centro, new Vector2(1050, 220),
            nedu ? Vector2.zero : new Vector2(-362, 70));
        tituloRegion = caja.gameObject.AddComponent<CanvasGroup>();
        tituloRegion.alpha = 0f;
        Color oro = new Color32(244, 218, 174, 255);
        if (articulo.Length > 0)
        {
            var arriba = Texto(Panel(caja, "Articulo", centro, new Vector2(articulo.Length > 5 ? 390 : 160, 60), new Vector2(0, 55)), articulo, 32, TipografiaInterfaz.Rotulo);
            arriba.color = oro;
            arriba.characterSpacing = 10;
            foreach (int lado in new[] { -1, 1 })
                Panel(caja, "Linea", centro, new Vector2(155, 2), new Vector2((articulo.Length > 5 ? 287 : 172) * lado, 55))
                    .gameObject.AddComponent<Image>().color = oro;
        }
        var titulo = Texto(Panel(caja, "Region", centro, new Vector2(1040, 130),
            new Vector2(0, articulo.Length == 0 ? 0 : -34)), nombre, 76, TipografiaInterfaz.Rotulo);
        titulo.color = oro;
        titulo.characterSpacing = 4;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 48;
        titulo.fontSizeMax = 76;
    }

    void CrearInterfaz(string ayuda)
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        gameObject.AddComponent<Image>().color = Color.black;
        var centro = Vector2.one * 0.5f;
        var area = Panel(transform, "Encuadre", centro, new Vector2(1920, 1080), Vector2.zero);
        contenido = area.gameObject.AddComponent<CanvasGroup>();
        pantalla = area.gameObject.AddComponent<RawImage>();
        pantalla.enabled = false;
        subtitulo = Texto(Panel(area, "Subtitulos", new Vector2(.5f, 0), new Vector2(1640, 140), new Vector2(0, 116)), "", 47, TipografiaInterfaz.Relato);
        subtitulo.enableAutoSizing = true;
        subtitulo.fontSizeMax = 47;
        subtitulo.fontSizeMin = 32;
        subtitulo.textWrappingMode = TextWrappingModes.Normal;
        var caja = Panel(area, "Omitir", Vector2.one, new Vector2(AnchoAviso, AltoAviso), new Vector2(-215, -66));
        aviso = caja.gameObject.AddComponent<CanvasGroup>();
        aviso.alpha = 0;
        caja.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .52f);
        var tecla = Texto(Panel(caja, "Tecla", centro, new Vector2(82, 54), new Vector2(-128, 0)), "ESC", 29, TipografiaInterfaz.Datos);
        IconoGlifoMando.Asignar(tecla, GlifoMando.Norte);
        Texto(Panel(caja, "Ayuda", centro, new Vector2(270, 58), new Vector2(37, 0)), ayuda, 26, TipografiaInterfaz.Detalle);
        Vector2[] esquinas = { Vector2.up, Vector2.one, Vector2.right, Vector2.zero };
        for (int i = 0; i < bordes.Length; i++)
        {
            bordes[i] = Panel(caja, "Contorno", esquinas[i], Vector2.zero, Vector2.zero);
            bordes[i].pivot = esquinas[i];
            bordes[i].gameObject.AddComponent<Image>().color = new Color(1, .87f, .6f);
        }
    }
}
