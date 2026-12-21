using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public partial class BitacoraPestanas : MonoBehaviour
{
    public enum Pestana { Viaje, Bestiario, Obituario, Manual }

    public static BitacoraPestanas Instance { get; private set; }
    public bool EstaAbierta => raiz != null && raiz.gameObject.activeSelf;

    private float EscalaLibro => EnBatalla ? .65f : .735f * .88f;
    private RawImage cubierta;
    private LibroDocumento pasoDeHoja;
    private bool? colorAnterior;
    private void PrepararEncuadernacion()
    {
        if (!cubierta || colorAnterior == EnBatalla) return;
        colorAnterior = EnBatalla;
        if (raiz.Find("Fondo") is RectTransform fondo && fondo.TryGetComponent<Image>(out var velo))
            velo.color = EnBatalla ? new Color32(14,12,11,182) : new Color32(12,9,7,242);
        cubierta.color = EnBatalla ? Color.white : new Color32(65, 51, 42, 255);
        // Elementos que persisten al mover la bitácora al lienzo compartido.
        foreach (var g in libro.GetComponentsInChildren<Graphic>(true))
        {
            if (g.color == TintaClara || g.color == LibroUI.Marfil) g.color = Tinta;
            else if (g.color == TenueClara || g.color == LibroUI.Suave) g.color = Tenue;
            else if (g.color == BordoClara || g.color == LibroUI.Oro) g.color = Bordo;
            else if (g.color == RayaClara || g.color == RayaOscura) g.color = Raya;
        }
        if (EnBatalla) { if (pasoDeHoja) pasoDeHoja.enabled = false; }
        else if (!pasoDeHoja) pasoDeHoja = LibroDocumento.Vincular(libro, "Historia", true);
        else pasoDeHoja.enabled = true;
    }
    private static readonly Color RayaOscura = new Color32(186, 139, 92, 114);
    private static bool ViajeOscuro => Instance && !Instance.EnBatalla;
    private const float AnchoSolapa = 222f;
    private const float PasoSolapa = 232f;
    private const float BaseSolapas = 68f;
    private static readonly Vector2 Tamano = new Vector2(1600, 900);
    private static Color Tinta => ViajeOscuro ? LibroUI.Marfil : TintaClara;
    private static readonly Color TintaClara = new Color32(38, 27, 21, 255);
    private static Color Tenue => ViajeOscuro ? LibroUI.Suave : TenueClara;
    private static readonly Color TenueClara = new Color32(91, 67, 53, 255);
    private static Color Bordo => ViajeOscuro ? LibroUI.Oro : BordoClara;
    private static readonly Color BordoClara = new Color32(113, 38, 41, 255);
    private static readonly Color Papel = new Color32(246, 229, 200, 255);
    private static Color Raya => ViajeOscuro ? RayaOscura : RayaClara;
    private static readonly Color RayaClara = new Color32(102, 75, 54, 102);
    private static Color Seleccion => ViajeOscuro ? new Color32(220, 161, 86, 50) : SeleccionClara;
    private static readonly Color SeleccionClara = new Color32(129, 48, 53, 36);

    private LogDeCampania log;
    private CampaignManager campania;
    private AdministradorEscenas administrador;
    private CanvasGroup logOculto;
    private float alphaAnterior;
    private bool bloqueosAnteriores;
    private bool interactivoAnterior;
    private RectTransform raiz, libro, lista, detalle, filtros;
    private ScrollRect scrollLista, scrollDetalle;
    private TMP_FontAsset fuente;
    private AudioSource sonidoPapel;
    private Material grafito, grafitoBestiario;
    private Material bordeLibro;
    private Sprite solapaActiva;
    private Sprite solapaInactiva;
    private TextMeshProUGUI titulo, subtitulo, tituloDetalle;
    private readonly Image[] fondosPestana = new Image[4];
    private readonly TextMeshProUGUI[] textosPestana = new TextMeshProUGUI[4];
    private readonly TextMeshProUGUI[] textosFiltro = new TextMeshProUGUI[4];
    private readonly Image[] rayasFiltro = new Image[4];
    private readonly List<(Image fondo, Image marca)> filas = new List<(Image, Image)>();
    private Pestana actual;
    private MenuDescanso descansoDeTributos;
    private Transform focoAlVolver;
    private Func<Transform> buscarAccesoBestiario;
    private bool cambiando;
    private int version, idioma = -1;
    private int escenaAbierta;
    private Canvas canvasRaiz;
    private Transform padreCampania;

    private bool EnBatalla => administrador != null && administrador.escenaActual != 0;

    // La raíz vive en el Canvas de campaña; en batalla se muda al canvas compartido (activo en ambas escenas).
    private void UbicarSegunEscena()
    {
        escenaAbierta = administrador != null ? administrador.escenaActual : 0;
        Transform padre = EnBatalla && administrador.CanvasCompartidoTransform != null
            ? administrador.CanvasCompartidoTransform
            : padreCampania;
        if (padre != null && raiz.parent != padre)
            raiz.SetParent(padre, false);
        if (canvasRaiz != null)
        {
            canvasRaiz.overrideSorting = true;
            canvasRaiz.sortingOrder = EnBatalla ? 60 : 6;
        }
        raiz.SetAsLastSibling();
    }

    public static void Asegurar(LogDeCampania logCampania)
    {
        if (Instance != null || logCampania == null)
            return;
        var objeto = new GameObject(nameof(BitacoraPestanas));
        // Bajo AdministradorEscenas (siempre activo) para que la Bitácora también funcione en batalla.
        var adminEscenas = FindFirstObjectByType<AdministradorEscenas>(FindObjectsInactive.Include);
        objeto.transform.SetParent(adminEscenas != null ? adminEscenas.transform : logCampania.transform, false);
        Instance = objeto.AddComponent<BitacoraPestanas>();
        Instance.log = logCampania;
    }

    private void OnDestroy()
    {
        RestaurarLog();
        if (grafito != null)
            Destroy(grafito);
        if (grafitoBestiario != null) Destroy(grafitoBestiario);
        if (bordeLibro != null)
            Destroy(bordeLibro);
        if (raiz != null)
            Destroy(raiz.gameObject);
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (AvisoMuerteUI.Abierto || !Preparar())
            return;
        int escena = administrador != null ? administrador.escenaActual : 0;
        if (EstaAbierta && escena != escenaAbierta)
        {
            Cerrar();
            return;
        }
        if (EnBatalla)
        {
            if (!EstaAbierta)
                return;
            if (OpcionesCargarPlayerPrefsUI.HayAbierta) return;
            if (EntradaMando.EscapeDown())
            {
                SonidoInterfaz.Pedir("Cierre");
                CerrarDesdeLibro();
                return;
            }
            CambiarPestanaConMando();
            AjustarEscala();
            if (ayuda != null && ayuda.gameObject.activeSelf)
                PosicionarAyuda();
            if (idioma != BitacoraTextos.Idioma || version != VersionActual())
                Refrescar();
            return;
        }
        bool logAbierto = campania.LogEstaAbierto();
        if (logAbierto && (!EstaAbierta || actual != Pestana.Viaje))
            Mostrar(Pestana.Viaje);
        else if (EstaAbierta && actual == Pestana.Viaje && !logAbierto)
            Cerrar();

        if (!EstaAbierta)
            return;
        CambiarPestanaConMando();
        AjustarEscala();
        if (ayuda != null && ayuda.gameObject.activeSelf)
            PosicionarAyuda();
        if (idioma != BitacoraTextos.Idioma || version != VersionActual())
            Refrescar();
        if (actual == Pestana.Viaje)
            NavegarDias();
    }

    // Mando: la cruceta ← / → pasa a la pestaña anterior / siguiente, como el clic en la solapa (LB / RB siguen
    // pasando los días del Viaje).
    private void CambiarPestanaConMando()
    {
        if (EntradaTextoUI.BloquearAtajos)
            return;
        CicloPestanasMando.Procesar(fondosPestana, (int)actual, indice => Mostrar((Pestana)indice));
    }

    private bool Preparar()
    {
        if (campania == null)
            campania = CampaignManager.Instance;
        if (administrador == null)
            administrador = FindFirstObjectByType<AdministradorEscenas>(FindObjectsInactive.Include);
        return log != null && campania != null && campania.GoLog != null;
    }

    public bool AlternarManual()
    {
        if (!Preparar())
            return false;
        if (EstaAbierta && actual == Pestana.Manual)
            Cerrar();
        else
            Mostrar(Pestana.Manual);
        return true;
    }

    public bool CerrarSiEstaEnOtraPestana()
    {
        if (!EstaAbierta || actual == Pestana.Viaje)
            return false;
        Cerrar();
        return true;
    }

    public void CerrarPorMenuExterno() => Cerrar();

    private static int frameCierreCombate = -1;
    internal static bool CerradaEnCombateEsteFrame => frameCierreCombate == Time.frameCount;

    private void CerrarDesdeLibro()
    {
        var buscar = buscarAccesoBestiario;
        var destino = focoAlVolver;
        Cerrar();
        if (buscar != null) destino = buscar() ?? destino;
        if (!EstaAbierta && !AvisoMuerteUI.Abierto && destino)
            AtajoBotonMando.Enfocar(destino);
    }

    public void Cerrar()
    {
        if (!EstaAbierta || cambiando)
            return;
        cambiando = true;
        if (EnBatalla) frameCierreCombate = Time.frameCount;
        OcultarAyuda();
        if (!EnBatalla && actual == Pestana.Viaje && campania != null && campania.GoLog != null)
            campania.GoLog.SetActive(false);
        RestaurarLog();
        descansoDeTributos = null;
        focoAlVolver = null;
        buscarAccesoBestiario = null;
        raiz.gameObject.SetActive(false);
        if (administrador == null || administrador.escenaActual == 0)
            ReproducirPapel(0.58f, 0.82f);
        cambiando = false;
        AvisoMuerteUI.ReanudarTrasObituario(administrador == null || administrador.escenaActual == 0);
    }

    Button accesoEpitafio;
    internal void EnfocarEpitafio(ObituarioRegistroSaveData registro)
    {
        if (!EstaAbierta || actual != Pestana.Obituario || caidoSeleccionado != registro) return;
        if (version != VersionActual() || idioma != BitacoraTextos.Idioma) Refrescar();
        if (accesoEpitafio) AtajoBotonMando.Enfocar(accesoEpitafio.transform);
    }

    internal bool MostrarCaido(ObituarioRegistroSaveData registro)
    {
        if (registro == null || cambiando || !Preparar())
            return false;

        caidoSeleccionado = registro;
        if (EstaAbierta && actual == Pestana.Obituario && descansoDeTributos == null)
            Refrescar();
        else
            Mostrar(Pestana.Obituario);
        return true;
    }

    public void Mostrar(Pestana pestana) => Mostrar(pestana, null);

    // Abre el Bestiario en la página de ese enemigo (botón del InfoChar en batalla).
    public bool MostrarEnemigo(string idEnemigo) => MostrarEnemigo(idEnemigo, null);

    internal bool MostrarEnemigo(string idEnemigo, Func<Transform> acceso)
    {
        if (string.IsNullOrEmpty(idEnemigo) || cambiando || !Preparar())
            return false;
        enemigoSeleccionado = idEnemigo;
        if (EstaAbierta && actual == Pestana.Bestiario)
            Refrescar();
        else
        {
            bool abriendo = !EstaAbierta;
            Mostrar(Pestana.Bestiario, null, acceso?.Invoke());
            if (abriendo && EstaAbierta) buscarAccesoBestiario = acceso;
        }
        return true;
    }

    private void Mostrar(Pestana pestana, MenuDescanso origen, Transform acceso = null)
    {
        if (cambiando || !Preparar())
            return;
        if (EstaAbierta && actual == pestana)
        {
            if (descansoDeTributos != origen || origen != null)
            {
                descansoDeTributos = origen;
                Refrescar();
            }
            return;
        }
        descansoDeTributos = origen;
        cambiando = true;
        bool abriendo = !EstaAbierta;
        if (abriendo)
        {
            diaSeleccionado = 0;
            if (EntradaMando.SuprimirNavegacionUI && EntradaMando.MostrarGlifos)
            {
                var sistema = UnityEngine.EventSystems.EventSystem.current;
                var seleccionado = sistema ? sistema.currentSelectedGameObject : null;
                focoAlVolver = origen ? origen.AccesoHomenajes : acceso;
                if (!focoAlVolver && EnBatalla && pestana == Pestana.Manual)
                    focoAlVolver = administrador.CanvasCompartidoTransform?.Find("btnManual");
                if (!focoAlVolver && seleccionado && seleccionado.transform is RectTransform rect
                    && (AtajoBotonMando.CentroEnPantalla(rect) - EntradaMando.PosicionCursor).sqrMagnitude < 36f)
                    focoAlVolver = rect;
                if (!focoAlVolver && !EnBatalla)
                    focoAlVolver = FindFirstObjectByType<HudAscuaCampania>()?.AccesoBitacora;
            }
        }
        if (raiz == null)
            Construir();
        if (abriendo)
            UbicarSegunEscena();
        bool haciaAtras=(int)pestana<(int)actual;
        actual = pestana;
        PrepararEncuadernacion();
        raiz.gameObject.SetActive(true);
        if (EnBatalla)
        {
            // En batalla la primera pestaña es el registro del combate: no se toca el libro de viaje.
        }
        else if (pestana == Pestana.Viaje)
        {
            OcultarLog();
            campania.GoLog.SetActive(true);
        }
        else
        {
            campania.GoLog.SetActive(false);
            RestaurarLog();
        }
        administrador?.CerrarHandbookCampania();
        AjustarEscala();
        if(!abriendo&&!EnBatalla)LibroDocumento.Cambio(libro,haciaAtras);
        Refrescar();
        if (abriendo)
        {
            AtajoBotonMando.Enfocar(fondosPestana[(int)pestana].transform);
            ReproducirPapel(0.68f, 0.95f);
        }
        else
            ReproducirPapel(0.48f, 1.12f);
        cambiando = false;
    }

    private void PrepararSonidoPapel()
    {
        AudioSource plantilla = GameObject.Find("Clickpapel")?.GetComponent<AudioSource>();
        AudioClip clip = plantilla != null ? plantilla.clip : null;
        if (clip == null)
            clip = Resources.Load<AudioClip>("Sonidos/Efectos/papel");
        if (clip == null)
            return;

        // La fuente vive en el controlador para que el cierre suene después de ocultar el libro.
        sonidoPapel = gameObject.AddComponent<AudioSource>();
        sonidoPapel.playOnAwake = false;
        sonidoPapel.spatialBlend = 0f;
        sonidoPapel.clip = clip;
        if (plantilla != null)
            sonidoPapel.outputAudioMixerGroup = plantilla.outputAudioMixerGroup;
    }

    private void ReproducirPapel(float volumen, float tono)
    {
        if (sonidoPapel == null || !sonidoPapel.isActiveAndEnabled)
            return;

        // Una sola voz evita superponer hojas al navegar rápido.
        sonidoPapel.Stop();
        sonidoPapel.pitch = tono;
        AjustesAudio.AplicarVolumenSfx(sonidoPapel, volumen);
        sonidoPapel.Play();
    }

    private void PasarPagina()
    {
        if (!EnBatalla) LibroDocumento.Cambio(libro);
        ReproducirPapel(0.30f, 1.24f);
    }

    private void OcultarLog()
    {
        logOculto = campania.GoLog.GetComponent<CanvasGroup>();
        if (logOculto == null)
            logOculto = campania.GoLog.AddComponent<CanvasGroup>();
        alphaAnterior = logOculto.alpha;
        bloqueosAnteriores = logOculto.blocksRaycasts;
        interactivoAnterior = logOculto.interactable;
        logOculto.alpha = 0;
        logOculto.blocksRaycasts = false;
        logOculto.interactable = false;
    }

    private void RestaurarLog()
    {
        if (logOculto == null)
            return;
        logOculto.alpha = alphaAnterior;
        logOculto.blocksRaycasts = bloqueosAnteriores;
        logOculto.interactable = interactivoAnterior;
        logOculto = null;
    }

    private void Construir()
    {
        PrepararSonidoPapel();
        padreCampania = campania.GoLog.transform.parent;
        raiz = Rect("CanvasLog_Bitacora", padreCampania);
        Interior(raiz);
        var canvas = raiz.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 6;
        canvasRaiz = canvas;
        raiz.gameObject.AddComponent<GraphicRaycaster>();
        var fondo = Imagen("Fondo", raiz, new Color32(14, 12, 11, 182));
        fondo.raycastTarget = true;
        Interior(fondo.rectTransform);

        fuente = TipografiaInterfaz.Relato;
        Shader shader = Resources.Load<Shader>("Bitacora/Grafito");
        if (shader != null)
        {
            grafito = new Material(shader);
            grafitoBestiario = new Material(shader);
            grafitoBestiario.SetFloat("_TintaDesdeVertice", 1f);
        }

        libro = Rect("Libro", raiz);
        libro.sizeDelta = Tamano;
        var papel = Rect("Encuadernacion", libro).gameObject.AddComponent<RawImage>();
        cubierta = papel;
        papel.texture = Resources.Load<Texture2D>("Bitacora/Libro");
        papel.color = papel.texture != null ? Color.white : Papel;
        papel.raycastTarget = false;
        Shader shaderBorde = Resources.Load<Shader>("Bitacora/BordeLibro");
        if (papel.texture != null && shaderBorde != null)
        {
            bordeLibro = new Material(shaderBorde);
            papel.material = bordeLibro;
        }
        Interior(papel.rectTransform);

        solapaActiva = Resources.Load<Sprite>("Bitacora/SolapaActiva");
        solapaInactiva = Resources.Load<Sprite>("Bitacora/Solapa");
        for (int i = 0; i < fondosPestana.Length; i++)
        {
            Pestana pestana = (Pestana)i;
            var tab = Imagen("Pestana_" + pestana, libro, Color.white);
            Button boton = Boton(tab, () => {
                if (!EnBatalla) LibroUI.Sonar("Pulso");
                Mostrar(pestana);
            });
            ColorBlock colores = boton.colors;
            colores.highlightedColor = new Color32(242, 212, 166, 46);
            colores.pressedColor = new Color32(99, 62, 40, 65);
            boton.colors = colores;
            fondosPestana[i] = tab;
            textosPestana[i] = Texto(tab.rectTransform, "", 30, FontStyles.Bold, HorizontalAlignmentOptions.Center);
            Interior(textosPestana[i].rectTransform, 9, 5, 9, 6);
        }

        var izquierda = Rect("HojaIzquierda", libro);
        var derecha = Rect("HojaDerecha", libro);
        Caja(izquierda, 188, 101, 557, 735);
        Caja(derecha, 860, 101, 550, 735);
        titulo = Texto(izquierda, "", 55, FontStyles.Bold);
        Caja(titulo.rectTransform, 0, 0, 557, 60);
        subtitulo = Texto(izquierda, "", 27, FontStyles.Italic, color: Tenue);
        Caja(subtitulo.rectTransform, 0, 61, 557, 36);
        Linea(izquierda, 103);
        tituloDetalle = Texto(derecha, "", 49, FontStyles.Bold);
        tituloDetalle.enableAutoSizing = true;
        tituloDetalle.fontSizeMin = 30;
        tituloDetalle.fontSizeMax = 49;
        Caja(tituloDetalle.rectTransform, 0, 0, 550, 78);
        Linea(derecha, 84);

        filtros = Rect("Filtros", izquierda);
        Caja(filtros, 0, 59, 557, 43);
        for (int i = 0; i < textosFiltro.Length; i++)
        {
            FiltroBitacora filtro = (FiltroBitacora)i;
            var control = Imagen("Filtro_" + filtro, filtros, Color.clear);
            Caja(control.rectTransform, 139 * i, 0, 133, 42);
            Boton(control, () =>
            {
                if (log.FiltroActual != filtro)
                    PasarPagina();
                log.EstablecerFiltro(filtro);
                Refrescar();
            });
            textosFiltro[i] = Texto(control.rectTransform, "", 24, FontStyles.Italic, HorizontalAlignmentOptions.Center);
            Interior(textosFiltro[i].rectTransform);
            rayasFiltro[i] = Imagen("Seleccion", control.rectTransform, Bordo);
            Caja(rayasFiltro[i].rectTransform, 10, 38, 113, 3);
        }

        scrollLista = CrearScroll(izquierda, 117, out lista);
        scrollDetalle = CrearScroll(derecha, 98, out detalle);
        var cerrar = Imagen("Cerrar", libro, Color.clear);
        Caja(cerrar.rectTransform, 1398, 75, 54, 47);
        AtajoBotonMando.Volver(Boton(cerrar, CerrarDesdeLibro));
        var cruz = Texto(cerrar.rectTransform, "×", 37, FontStyles.Normal, HorizontalAlignmentOptions.Center, Bordo);
        Interior(cruz.rectTransform);
    }

    private void AjustarEscala()
    {
        Vector2 espacio = raiz.rect.size;
        float escala = EscalaLibro * Mathf.Min(espacio.x / Tamano.x, espacio.y / Tamano.y);
        libro.localScale = new Vector3(escala, escala, 1);
    }

    private int VersionActual() => actual != Pestana.Viaje ? BitacoraArchivo.Version
        : EnBatalla ? log.VersionRegistroBatalla : log.VersionRegistroCampania;

    private void Refrescar()
    {
        OcultarAyuda();
        idioma = BitacoraTextos.Idioma;
        version = VersionActual();
        string[] titulos = { EnBatalla ? BitacoraTextos.PestanaBatalla : BitacoraTextos.PestanaViaje, BitacoraTextos.PestanaBestiario,
            BitacoraTextos.PestanaObituario, BitacoraTextos.PestanaHandbook };
        for (int i = 0; i < titulos.Length; i++)
        {
            bool activa = (int)actual == i;
            Image tab = fondosPestana[i];
            if (EnBatalla){
                tab.sprite = activa ? solapaActiva : solapaInactiva;
                tab.type=Image.Type.Simple;
                tab.color = tab.sprite != null ? Color.white : (activa ? Bordo : new Color32(174, 140, 100, 255));
            }else{
                LibroDocumento.Vestir(tab,activa?"Solapa":"Consejo",4);
                tab.color=activa?new Color(1f,.82f,.68f):new Color(.86f,.81f,.76f);
            }
            if (tab.GetComponent<Button>().targetGraphic is Image hover){
                hover.sprite = tab.sprite;
                hover.type=tab.type;
                hover.pixelsPerUnitMultiplier=tab.pixelsPerUnitMultiplier;
            }

            float alto = activa ? 61f : 51f;
            float inicio = (Tamano.x - (fondosPestana.Length - 1) * PasoSolapa - AnchoSolapa) * 0.5f;
            Caja(tab.rectTransform, inicio + i * PasoSolapa, BaseSolapas - alto, AnchoSolapa, alto);
            textosPestana[i].color = EnBatalla ? (activa ? Papel : new Color32(43,28,22,255)) :
                (activa ? LibroUI.Activo : LibroUI.Suave);
            textosPestana[i].fontSize=EnBatalla?30:24;
            textosPestana[i].font = TipografiaInterfaz.Rotulo;
            textosPestana[i].text = titulos[i];
        }
        titulo.font = tituloDetalle.font = TipografiaInterfaz.Nombre;
        subtitulo.font = Fuente();
        titulo.text = titulos[(int)actual];
        tituloDetalle.text = string.Empty;
        subtitulo.gameObject.SetActive(actual != Pestana.Viaje || EnBatalla);
        filtros.gameObject.SetActive(actual == Pestana.Viaje && !EnBatalla);
        Limpiar(lista);
        Limpiar(detalle);
        filas.Clear();
        Reiniciar(scrollLista);
        switch (actual)
        {
            case Pestana.Viaje:
                if (EnBatalla) RefrescarBatalla(); else RefrescarViaje();
                break;
            case Pestana.Bestiario: RefrescarBestiario(); break;
            case Pestana.Obituario: RefrescarObituario(); break;
            case Pestana.Manual: RefrescarManual(); break;
        }
    }
}
