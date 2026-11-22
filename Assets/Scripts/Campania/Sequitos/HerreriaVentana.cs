using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ResultadoHerreria { Ok, SinOro, SinEspacio, NoDisponible }

// Operaciones de la Herreria (compra de la oferta, mejora de items y mantenimiento). La oferta vive en CampaignManager.herreriaStock.
public static class HerreriaServicio
{
    public const float RecargoPrecio = 1.10f;
    public const int CostoMantenimiento = 200;
    public const float HorasMantenimiento = 72f;

    private static CampaignManager Cm { get { return MercaderesVentana.Campania; } }

    private static int Idioma() { return CatalogoModificadoresArma.IdiomaActual(); }

    // Precio de la oferta: el valor del item +10%, con los presagios de comercio de la campana.
    public static int PrecioCompra(Item item)
    {
        CampaignManager cm = Cm;
        if (item == null || cm == null) { return 0; }
        return cm.ObtenerCostoCompraConPresagios(Mathf.RoundToInt(item.iPrecio * RecargoPrecio));
    }

    public static ResultadoHerreria Comprar(Item item)
    {
        CampaignManager cm = Cm;
        Equipo equipo = cm != null && cm.scMenuPersonajes != null ? cm.scMenuPersonajes.scEquipo : null;
        if (item == null || equipo == null || !cm.herreriaStock.Contains(item)) { return ResultadoHerreria.NoDisponible; }

        int costo = PrecioCompra(item);
        if (cm.GetOroActuales() < costo) { return ResultadoHerreria.SinOro; }
        if (!equipo.HayEspacioInventario()) { return ResultadoHerreria.SinEspacio; }

        cm.herreriaStock.Remove(item);
        equipo.listInventario.Add(item.gameObject);
        cm.CambiarOroActual(-costo);
        string token = RuntimeAnalytics.ItemToken(item);
        RuntimeAnalytics.TrackResourceSink("gold", costo, "smith_item", token);
        RuntimeAnalytics.TrackDesign("smith", "buy", token);
        RuntimeAnalytics.TrackItemAcquired(item, "smith");
        equipo.RefrescarInventarioSiAbierto();
        return ResultadoHerreria.Ok;
    }

    public static ResultadoHerreria Mejorar(Item item)
    {
        CampaignManager cm = Cm;
        if (item == null || cm == null || !HerreriaMejoras.PuedeMejorar(item)) { return ResultadoHerreria.NoDisponible; }

        int costo = HerreriaMejoras.Costo(item);
        if (cm.GetOroActuales() < costo) { return ResultadoHerreria.SinOro; }

        string nombre = HerreriaMejoras.NombreSinMejora(item);
        if (!HerreriaMejoras.Aplicar(item, ItemSaveCatalog.GetRuntimeItemDatabase(cm))) { return ResultadoHerreria.NoDisponible; }

        cm.CambiarOroActual(-costo);
        string token = RuntimeAnalytics.ItemToken(item);
        RuntimeAnalytics.TrackResourceSink("gold", costo, "smith_upgrade", token);
        RuntimeAnalytics.TrackDesign("smith", "upgrade", token);

        int idioma = Idioma();
        cm.EscribirLog(idioma == 1
            ? "-The Blacksmith upgraded " + nombre + " to +" + item.nivelMejora + " for " + costo + " gold."
            : idioma == 2
                ? "-O Ferreiro melhorou " + nombre + " para +" + item.nivelMejora + " por " + costo + " de ouro."
                : "-El Herrero mejoró " + nombre + " a +" + item.nivelMejora + " por " + costo + " de oro.");

        if (cm.scMenuPersonajes != null)
        {
            cm.scMenuPersonajes.ActualizarInfo();
            if (cm.scMenuPersonajes.scEquipo != null) { cm.scMenuPersonajes.scEquipo.RefrescarInventarioSiAbierto(); }
        }

        return ResultadoHerreria.Ok;
    }

    public static bool MantenerArmas()
    {
        CampaignManager cm = Cm;
        if (cm == null || cm.sequitoHerrerosMantArmasHoras > 0f || cm.GetOroActuales() < CostoMantenimiento) { return false; }
        cm.sequitoHerrerosMantArmasHoras = HorasMantenimiento;
        cm.CambiarOroActual(-CostoMantenimiento);
        return true;
    }

    public static bool MantenerArmaduras()
    {
        CampaignManager cm = Cm;
        if (cm == null || cm.sequitoHerrerosMantArmadurasHoras > 0f || cm.GetOroActuales() < CostoMantenimiento) { return false; }
        cm.sequitoHerrerosMantArmadurasHoras = HorasMantenimiento;
        cm.CambiarOroActual(-CostoMantenimiento);
        return true;
    }
}

// Interfaz de la Herreria: pestanas Comprar / Mejorar (y Mantenimiento en el Sequito de Herreros).
// Se construye en tiempo de ejecucion: dentro del panel del sequito (los objetos viejos quedan apagados) o como ventana
// emergente del Puesto Comercial y los Asentamientos. Misma base visual que la tienda de Mercaderes, con acento de brasa.
public class HerreriaVentana : MonoBehaviour, IFilaItemListener
{
    private enum Pestania { Comprar, Mejorar, Mantenimiento }

    private const float AltoFila = 60f;
    private const float SeparacionFila = 4f;
    private const float AnchoBarra = 8f;
    private const float Margen = 30f;
    private const float AnchoPopup = 620f;
    private const float AltoPopup = 756f;
    private const float DesplazamientoPopup = 20f; // lugar extra arriba: el marco del juego ocupa el borde superior
    private const float SegundosConfirmacion = 3.5f;
    private const float SegundosAviso = 3f;

    private static readonly Color ColorBrasa = new Color(0.91f, 0.54f, 0.24f, 1f);
    private static readonly Color ColorBrasaApagada = new Color(0.55f, 0.32f, 0.17f, 1f);

    private sealed class Entrada
    {
        public Item item;
        public ItemTooltipFormatter.TextoInventarioItem texto;
        public int costo;
        public bool disponible;
        public bool mejorable;
        public string equipadoPor;
        public int orden;
    }

    // ---- Estado
    private bool esSequito;
    private bool construida;
    private Pestania pestania = Pestania.Comprar;
    private RectTransform panel;
    private float W, H;
    private float anchoCuerpo;
    private float anchoFila;
    private float reservaInferior;
    private float oy;   // desplazamiento vertical del cuerpo (solo en la ventana emergente)
    private Equipo equipo;

    // ---- Widgets
    private TextMeshProUGUI txtRecursos;
    private TextMeshProUGUI txtNota;
    private TextMeshProUGUI txtVacio;
    private TextMeshProUGUI txtAyuda;
    private InventarioBoton btnComprar;
    private InventarioBoton btnMejorar;
    private InventarioBoton btnMantenimiento;
    private RectTransform viewport;
    private RectTransform contenido;
    private RectTransform barraRect;
    private ScrollRect scroll;
    private RectTransform panelMantenimiento;
    private readonly List<MercaderesFila> filas = new List<MercaderesFila>();
    private readonly Dictionary<int, ItemTooltipFormatter.TextoInventarioItem> cacheTextos = new Dictionary<int, ItemTooltipFormatter.TextoInventarioItem>();
    private int idiomaCache = -1;

    private sealed class TarjetaMantenimiento
    {
        public TextMeshProUGUI titulo;
        public TextMeshProUGUI descripcion;
        public TextMeshProUGUI estado;
        public InventarioBoton boton;
    }

    private TarjetaMantenimiento tarjetaArmas;
    private TarjetaMantenimiento tarjetaArmaduras;

    private TMP_FontAsset fuenteTitulo;
    private TMP_FontAsset fuenteTexto;
    private TMP_SpriteAsset iconos;
    private Sprite spriteSeparador;
    private Sprite spriteBoton;

    private Item mejoraPendiente;
    private float mejoraPendienteHasta;
    private string avisoTexto;
    private float avisoHasta;
    private bool volverArriba = true;
    private int ultimoOro = int.MinValue;
    private int ultimosMateriales = int.MinValue;
    private int ultimoInventario = -1;
    private int ultimoStock = -1;
    private float ultimasHorasArmas = -1f;
    private float ultimasHorasArmaduras = -1f;
    private float proximaRevision;

    private static CampaignManager Campania { get { return MercaderesVentana.Campania; } }
    private static int Idioma() { return CatalogoModificadoresArma.IdiomaActual(); }

    private static string T3(string es, string en, string pt)
    {
        int i = Idioma();
        return i == 1 ? en : i == 2 ? pt : es;
    }

    // ------------------------------------------------------------------ Apertura

    public static HerreriaVentana AsegurarEnSequito(Sequito sequito, RectTransform contenedor)
    {
        if (sequito == null || contenedor == null) { return null; }

        HerreriaVentana v = contenedor.GetComponent<HerreriaVentana>();
        if (v == null)
        {
            v = contenedor.gameObject.AddComponent<HerreriaVentana>();
            v.esSequito = true;
            v.panel = contenedor;
            v.fuenteTitulo = sequito.txtNombre != null ? sequito.txtNombre.font : TMP_Settings.defaultFontAsset;
            v.fuenteTexto = sequito.txtdesc != null ? sequito.txtdesc.font : TMP_Settings.defaultFontAsset;
        }

        return v;
    }

    private void OnEnable()
    {
        volverArriba = true;
        if (!construida) { Construir(); }
        Refrescar();
    }

    private void OnDisable()
    {
        TooltipItems.Instance?.HideTooltip();
        mejoraPendiente = null;
    }

    // ------------------------------------------------------------------ Puesto Comercial / Asentamiento

    private static HerreriaVentana popupPuesto;

    // Agrega (una vez) el boton "Herreria" junto a "Salir" en la interfaz del Puesto Comercial.
    public static void AsegurarBotonEnPuesto(GameObject ui)
    {
        if (ui == null || ui.transform.Find("BotonHerreria") != null) { return; }

        RectTransform salir = ui.transform.Find("btnSalir") as RectTransform;
        TextMeshProUGUI textoSalir = salir != null ? salir.GetComponentInChildren<TextMeshProUGUI>(true) : null;

        GameObject go = new GameObject("BotonHerreria", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(Button));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(ui.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = salir != null ? salir.sizeDelta : new Vector2(160f, 30f);
        rt.localScale = salir != null ? salir.localScale : Vector3.one;
        rt.anchoredPosition = salir != null ? salir.anchoredPosition + new Vector2(-(rt.sizeDelta.x * rt.localScale.x + 24f), 0f) : new Vector2(-184f, -364f);

        UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
        UnityEngine.UI.Image imgSalir = salir != null ? salir.GetComponent<UnityEngine.UI.Image>() : null;
        img.sprite = imgSalir != null && imgSalir.sprite != null ? imgSalir.sprite : Resources.Load<Sprite>("Botonopciones");
        img.color = imgSalir != null ? imgSalir.color : Color.white;
        Button boton = go.GetComponent<Button>();
        boton.targetGraphic = img;
        Button botonSalir = salir != null ? salir.GetComponent<Button>() : null;
        if (botonSalir != null) { boton.colors = botonSalir.colors; boton.transition = botonSalir.transition; }
        boton.onClick.AddListener(() => AbrirDesdePuesto(ui));

        TMP_FontAsset fuente = textoSalir != null ? textoSalir.font : TMP_Settings.defaultFontAsset;
        float tamano = textoSalir != null ? textoSalir.fontSize : 20f;
        Color colorTexto = textoSalir != null ? textoSalir.color : Color.white;
        TextMeshProUGUI texto = InventarioVentana.Texto("Text (TMP)", rt, T3("Herrería", "Blacksmith", "Ferraria"), tamano, colorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuente, 0f, 0f, rt.sizeDelta.x, rt.sizeDelta.y);
        InventarioVentana.Estirar(texto.rectTransform);
        texto.enableAutoSizing = textoSalir != null && textoSalir.enableAutoSizing;
        if (texto.enableAutoSizing) { texto.fontSizeMax = textoSalir.fontSizeMax; texto.fontSizeMin = textoSalir.fontSizeMin; }
        texto.raycastTarget = false;
    }

    public static void CerrarPopupPuesto()
    {
        if (popupPuesto != null) { popupPuesto.gameObject.SetActive(false); }
    }

    private static void AbrirDesdePuesto(GameObject ui)
    {
        if (ui == null) { return; }

        if (popupPuesto == null)
        {
            RectTransform raiz = InventarioVentana.Rect("HerreriaPopup", ui.transform, 0f, 0f, AnchoPopup, AltoPopup);
            raiz.anchorMin = raiz.anchorMax = new Vector2(0.5f, 0.5f);
            raiz.pivot = new Vector2(0.5f, 0.5f);
            raiz.anchoredPosition = Vector2.zero;
            raiz.sizeDelta = new Vector2(AnchoPopup, AltoPopup);
            // La interfaz del puesto esta escalada de forma no uniforme: se compensa para que la ventana no se deforme.
            Vector3 escala = ui.transform.localScale;
            raiz.localScale = new Vector3(escala.x != 0f ? 1f / escala.x : 1f, escala.y != 0f ? 1f / escala.y : 1f, 1f);
            raiz.gameObject.SetActive(false);

            Canvas canvas = raiz.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 15;
            raiz.gameObject.AddComponent<GraphicRaycaster>();

            HerreriaVentana v = raiz.gameObject.AddComponent<HerreriaVentana>();
            v.esSequito = false;
            v.panel = raiz;
            MenuPersonajes menu = Campania != null ? Campania.scMenuPersonajes : null;
            Equipo eq = menu != null ? menu.scEquipo : null;
            v.fuenteTitulo = eq != null && eq.FuenteTitulo != null ? eq.FuenteTitulo : TMP_Settings.defaultFontAsset;
            TooltipItems tt = TooltipItems.Instance;
            v.fuenteTexto = tt != null && tt.tooltipText != null ? tt.tooltipText.font : TMP_Settings.defaultFontAsset;
            popupPuesto = v;
        }

        popupPuesto.pestania = Pestania.Comprar;
        popupPuesto.transform.SetAsLastSibling();
        popupPuesto.gameObject.SetActive(true);
    }

    // ------------------------------------------------------------------ Construccion

    private void Construir()
    {
        construida = true;

        MenuPersonajes menu = Campania != null ? Campania.scMenuPersonajes : null;
        equipo = menu != null ? menu.scEquipo : null;
        iconos = Resources.Load<TMP_SpriteAsset>("Imagenes/RecursosSprites/IconosTextoCombate/ICONOS_COMBATE");
        TextoIconosCombate.NormalizarSpriteAsset(iconos);
        spriteSeparador = Resources.Load<Sprite>("Imagenes/separador sequitos");
        spriteBoton = Resources.Load<Sprite>("Botonopciones");

        W = panel.sizeDelta.x;
        H = panel.sizeDelta.y;
        anchoCuerpo = W - Margen * 2f;
        anchoFila = anchoCuerpo - AnchoBarra - 6f;

        if (esSequito)
        {
            // Los objetos viejos del sequito quedan apagados; se conservan el encabezado y el boton de echar.
            for (int i = 0; i < panel.childCount; i++)
            {
                Transform hijo = panel.GetChild(i);
                if (!hijo.name.StartsWith("Seq") && hijo.name != "BtnEchar") { hijo.gameObject.SetActive(false); }
            }

            // Solo se reserva lugar abajo si el prefab trae boton de echar (el de Herreros no lo trae).
            bool hayEchar = panel.Find("BtnEchar") != null;
            reservaInferior = hayEchar ? SequitoPanelVisual.MargenAcciones + SequitoPanelVisual.AltoAcciones + 8f : 10f;
        }
        else
        {
            ConstruirMarcoEmergente();
            reservaInferior = 22f; // el marco del juego ocupa el borde de la ventana
            oy = DesplazamientoPopup;
        }

        // Recursos
        txtRecursos = InventarioVentana.Texto("HerrRecursos", panel, string.Empty, 19f, InventarioVentana.ColorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTitulo, Margen, 64f + oy, anchoCuerpo, 28f);

        // Pestanas
        int cantidadPestanias = esSequito ? 3 : 2;
        float anchoTab = (anchoCuerpo - 6f * (cantidadPestanias - 1)) / cantidadPestanias;
        btnComprar = CrearPestania("HerrTabComprar", 0, anchoTab, () => CambiarPestania(Pestania.Comprar));
        btnMejorar = CrearPestania("HerrTabMejorar", 1, anchoTab, () => CambiarPestania(Pestania.Mejorar));
        if (esSequito) { btnMantenimiento = CrearPestania("HerrTabMant", 2, anchoTab, () => CambiarPestania(Pestania.Mantenimiento)); }

        // Linea de brasa bajo las pestanas y nota de la pestana
        RectTransform brasa = InventarioVentana.Rect("HerrLineaBrasa", panel, Margen + 12f, 136f + oy, anchoCuerpo - 24f, 1f);
        Image brasaImg = brasa.gameObject.AddComponent<Image>();
        brasaImg.color = new Color(ColorBrasaApagada.r, ColorBrasaApagada.g, ColorBrasaApagada.b, 0.7f);
        brasaImg.raycastTarget = false;
        txtNota = InventarioVentana.Texto("HerrNota", panel, string.Empty, 13.5f, ColorBrasa, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, Margen, 142f + oy, anchoCuerpo, 20f);

        float yLista = 168f + oy;
        float yPie = H - reservaInferior - 34f;
        float altoLista = yPie - 6f - yLista;

        // Lista con scroll
        GameObject vpGo = new GameObject("HerrViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport = (RectTransform)vpGo.transform;
        viewport.SetParent(panel, false);
        InventarioVentana.Anclar(viewport, Margen, yLista, anchoFila, altoLista);
        vpGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        GameObject contGo = new GameObject("HerrContenido", typeof(RectTransform));
        contenido = (RectTransform)contGo.transform;
        contenido.SetParent(viewport, false);
        contenido.anchorMin = new Vector2(0f, 1f); contenido.anchorMax = new Vector2(1f, 1f); contenido.pivot = new Vector2(0.5f, 1f);
        contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = new Vector2(0f, 100f);

        GameObject sbGo = new GameObject("HerrBarra", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        barraRect = (RectTransform)sbGo.transform;
        barraRect.SetParent(panel, false);
        InventarioVentana.Anclar(barraRect, Margen + anchoFila + 4f, yLista, AnchoBarra, altoLista);
        sbGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        GameObject asa = new GameObject("Asa", typeof(RectTransform), typeof(Image));
        RectTransform asaRect = (RectTransform)asa.transform;
        asaRect.SetParent(barraRect, false);
        InventarioVentana.Estirar(asaRect);
        Image asaImg = asa.GetComponent<Image>();
        asaImg.color = ColorBrasaApagada;
        Scrollbar barra = sbGo.GetComponent<Scrollbar>();
        barra.handleRect = asaRect; barra.targetGraphic = asaImg; barra.direction = Scrollbar.Direction.BottomToTop;

        scroll = vpGo.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = contenido; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = barra; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        txtVacio = InventarioVentana.Texto("HerrVacio", viewport, string.Empty, 16f, InventarioVentana.ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, 20f, 70f, anchoFila - 40f, 90f);
        txtVacio.textWrappingMode = TextWrappingModes.Normal;

        if (esSequito) { ConstruirMantenimiento(yLista, altoLista); }

        // Pie
        RectTransform sep = InventarioVentana.Rect("HerrSeparadorPie", panel, (W - 440f) * 0.5f, yPie - 14f, 440f, 18f);
        Image sepImg = sep.gameObject.AddComponent<Image>();
        sepImg.sprite = spriteSeparador;
        sepImg.raycastTarget = false;
        txtAyuda = InventarioVentana.Texto("HerrAyuda", panel, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopLeft, FontStyles.Italic, fuenteTexto, Margen + 4f, yPie + 2f, anchoCuerpo - 8f, 30f);
        txtAyuda.textWrappingMode = TextWrappingModes.Normal;
    }

    private InventarioBoton CrearPestania(string nombre, int indice, float anchoTab, Action alClic)
    {
        InventarioBoton b = InventarioBoton.Crear(nombre, panel, string.Empty, Margen + indice * (anchoTab + 6f), 98f + oy, anchoTab, 34f, 19f, fuenteTitulo, alClic);
        b.ModoTexto();
        b.SetAcento(ColorBrasa);
        return b;
    }

    // Ventana emergente (puesto / asentamiento): fondo con el marco del juego, titulo y boton de cerrar.
    private void ConstruirMarcoEmergente()
    {
        RectTransform relleno = InventarioVentana.Rect("HerrRelleno", panel, 0f, 0f, W, H);
        InventarioVentana.Estirar(relleno);
        Image rellenoImg = relleno.gameObject.AddComponent<Image>();
        rellenoImg.color = new Color(0.02f, 0.02f, 0.025f, 1f);
        rellenoImg.raycastTarget = true;
        relleno.SetAsFirstSibling();

        RectTransform marco = InventarioVentana.Rect("HerrMarco", panel, 0f, 0f, W, H);
        InventarioVentana.Estirar(marco);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.sprite = Resources.Load<Sprite>("tooltiptopbar");
        marcoImg.raycastTarget = false;

        InventarioVentana.Texto("HerrTitulo", panel, T3("HERRERÍA", "BLACKSMITH", "FERRARIA"), 26f, InventarioVentana.ColorBronce, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTitulo, Margen, 32f, anchoCuerpo, 36f);
        RectTransform sep = InventarioVentana.Rect("HerrSeparadorTitulo", panel, (W - 440f) * 0.5f, 68f, 440f, 18f);
        Image sepImg = sep.gameObject.AddComponent<Image>();
        sepImg.sprite = spriteSeparador;
        sepImg.raycastTarget = false;

        InventarioBoton cerrar = InventarioBoton.Crear("HerrCerrar", panel, "X", W - 60f, 34f, 32f, 30f, 18f, fuenteTitulo, () => gameObject.SetActive(false));
        cerrar.ModoTexto();
    }

    private void ConstruirMantenimiento(float yLista, float altoLista)
    {
        panelMantenimiento = InventarioVentana.Rect("HerrMantenimiento", panel, Margen, yLista, anchoCuerpo, altoLista);
        tarjetaArmas = CrearTarjeta(panelMantenimiento, 0f, () => { HerreriaServicio.MantenerArmas(); Refrescar(); });
        tarjetaArmaduras = CrearTarjeta(panelMantenimiento, 190f, () => { HerreriaServicio.MantenerArmaduras(); Refrescar(); });
        panelMantenimiento.gameObject.SetActive(false);
    }

    private TarjetaMantenimiento CrearTarjeta(RectTransform padre, float y, Action alClic)
    {
        TarjetaMantenimiento t = new TarjetaMantenimiento();
        t.titulo = InventarioVentana.Texto("Titulo", padre, string.Empty, 21f, ColorBrasa, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuenteTitulo, 6f, y + 6f, anchoCuerpo - 12f, 30f);
        t.descripcion = InventarioVentana.Texto("Descripcion", padre, string.Empty, 15f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuenteTexto, 6f, y + 40f, anchoCuerpo - 12f, 72f);
        t.descripcion.textWrappingMode = TextWrappingModes.Normal;
        t.estado = InventarioVentana.Texto("Estado", padre, string.Empty, 15f, InventarioVentana.ColorTexto, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, fuenteTexto, 6f, y + 122f, 250f, 40f);
        t.boton = InventarioBoton.Crear("Boton", padre, string.Empty, anchoCuerpo - 6f - 250f, y + 118f, 250f, 46f, 17f, fuenteTitulo, alClic);
        EstiloBotonConSprite(t.boton);
        RectTransform linea = InventarioVentana.Rect("Linea", padre, 6f, y + 176f, anchoCuerpo - 12f, 1f);
        Image lineaImg = linea.gameObject.AddComponent<Image>();
        lineaImg.color = new Color(ColorBrasaApagada.r, ColorBrasaApagada.g, ColorBrasaApagada.b, 0.45f);
        lineaImg.raycastTarget = false;
        return t;
    }

    // Boton con el arte de boton del juego (Botonopciones) en lugar de una caja plana.
    private void EstiloBotonConSprite(InventarioBoton b)
    {
        Image img = b.GetComponent<Image>();
        if (img != null)
        {
            if (spriteBoton != null) { img.sprite = spriteBoton; }
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
        }

        Outline borde = b.GetComponent<Outline>();
        if (borde != null) { borde.enabled = false; }
        b.SetColores(new Color(0.92f, 0.9f, 0.86f, 1f), Color.white, new Color(0.94f, 0.89f, 0.78f, 1f));
    }

    // ------------------------------------------------------------------ Estado

    private void CambiarPestania(Pestania nueva)
    {
        if (pestania == nueva) { return; }
        pestania = nueva;
        mejoraPendiente = null;
        TooltipItems.Instance?.HideTooltip();
        volverArriba = true;
        Refrescar();
    }

    private ItemTooltipFormatter.TextoInventarioItem TextoDe(Item item)
    {
        int idioma = Idioma();
        if (idioma != idiomaCache) { cacheTextos.Clear(); idiomaCache = idioma; }

        int id = item.GetInstanceID();
        ItemTooltipFormatter.TextoInventarioItem t;
        if (!cacheTextos.TryGetValue(id, out t))
        {
            t = ItemTooltipFormatter.ConstruirTextoInventario(item);
            cacheTextos[id] = t;
        }

        return t;
    }

    private void Update()
    {
        if (!construida) { return; }

        if (avisoTexto != null && Time.unscaledTime > avisoHasta)
        {
            avisoTexto = null;
            Refrescar();
        }

        if (Time.unscaledTime < proximaRevision) { return; }
        proximaRevision = Time.unscaledTime + 0.25f;

        if (mejoraPendiente != null && Time.unscaledTime > mejoraPendienteHasta)
        {
            mejoraPendiente = null;
            Refrescar();
            return;
        }

        CampaignManager cm = Campania;
        if (cm == null) { return; }
        int inv = equipo != null && equipo.listInventario != null ? equipo.listInventario.Count : 0;
        if (cm.GetOroActuales() != ultimoOro || cm.GetMaterialesActuales() != ultimosMateriales || inv != ultimoInventario
            || cm.herreriaStock.Count != ultimoStock
            || !Mathf.Approximately(cm.sequitoHerrerosMantArmasHoras, ultimasHorasArmas)
            || !Mathf.Approximately(cm.sequitoHerrerosMantArmadurasHoras, ultimasHorasArmaduras))
        {
            Refrescar();
        }
    }

    // ------------------------------------------------------------------ Refresco

    public void Refrescar()
    {
        CampaignManager cm = Campania;
        if (!construida || cm == null) { return; }

        MenuPersonajes menu = cm.scMenuPersonajes;
        if (equipo == null && menu != null) { equipo = menu.scEquipo; }
        cm.AsegurarStockHerreria();

        int oro = cm.GetOroActuales();
        ultimoOro = oro;
        ultimosMateriales = cm.GetMaterialesActuales();
        ultimoStock = cm.herreriaStock.Count;
        ultimoInventario = equipo != null && equipo.listInventario != null ? equipo.listInventario.Count : 0;
        ultimasHorasArmas = cm.sequitoHerrerosMantArmasHoras;
        ultimasHorasArmaduras = cm.sequitoHerrerosMantArmadurasHoras;

        txtRecursos.text = "<color=#e6b50f>" + T3("Oro", "Gold", "Ouro") + " " + oro + "</color>   <color=#b9c4d2>" + T3("Mat.", "Mat.", "Mat.") + " " + ultimosMateriales + "</color>";

        btnComprar.SetTexto(T3("Comprar", "Buy", "Comprar") + "  <size=80%>" + cm.herreriaStock.Count + "</size>");
        btnMejorar.SetTexto(T3("Mejorar", "Upgrade", "Melhorar"));
        btnComprar.SetSeleccionado(pestania == Pestania.Comprar);
        btnMejorar.SetSeleccionado(pestania == Pestania.Mejorar);
        if (btnMantenimiento != null)
        {
            btnMantenimiento.SetTexto(T3("Mantenimiento", "Maintenance", "Manutenção"));
            btnMantenimiento.SetSeleccionado(pestania == Pestania.Mantenimiento);
        }

        bool mostrarLista = pestania != Pestania.Mantenimiento;
        viewport.gameObject.SetActive(mostrarLista);
        barraRect.gameObject.SetActive(mostrarLista);
        if (panelMantenimiento != null) { panelMantenimiento.gameObject.SetActive(!mostrarLista); }

        ActualizarNotaYAyuda();

        if (pestania == Pestania.Comprar) { PintarComprar(cm, oro); }
        else if (pestania == Pestania.Mejorar) { PintarMejorar(cm, oro); }
        else { PintarMantenimiento(cm); }
    }

    private void ActualizarNotaYAyuda()
    {
        if (avisoTexto != null)
        {
            txtNota.color = InventarioVentana.ColorRechazo;
            txtNota.text = avisoTexto;
        }
        else
        {
            txtNota.color = ColorBrasa;
            switch (pestania)
            {
                case Pestania.Comprar:
                    txtNota.text = T3("Oferta renovada al llegar a un puesto o asentamiento  ·  precios +10%", "Stock renewed on reaching a post or settlement  ·  prices +10%", "Oferta renovada ao chegar a um posto ou assentamento  ·  preços +10%");
                    break;
                case Pestania.Mejorar:
                    txtNota.text = T3("Solo sube el nivel de Mejora, nunca la rareza  ·  hasta 2 veces por ítem (máx. +3)", "Raises the Upgrade level only, never rarity  ·  up to 2 times per item (max +3)", "Só sobe o nível de Melhoria, nunca a raridade  ·  até 2 vezes por item (máx. +3)");
                    break;
                default:
                    txtNota.text = T3("Efectos temporales para las armas y armaduras de todo el grupo", "Temporary effects for the whole party's weapons and armor", "Efeitos temporários para as armas e armaduras de todo o grupo");
                    break;
            }
        }

        switch (pestania)
        {
            case Pestania.Comprar:
                txtAyuda.text = T3("Clic: comprar. Pasá el mouse para comparar con lo equipado.", "Click: buy. Hover to compare with what is equipped.", "Clique: comprar. Passe o mouse para comparar com o equipado.");
                break;
            case Pestania.Mejorar:
                txtAyuda.text = T3("Clic: elegir la mejora y clic de nuevo para confirmar. También se pueden mejorar los ítems equipados.", "Click: pick the upgrade, click again to confirm. Equipped items can be upgraded too.", "Clique: escolher a melhoria e clique de novo para confirmar. Itens equipados também podem ser melhorados.");
                break;
            default:
                txtAyuda.text = T3("Cada mantenimiento dura 72 h y se paga con oro.", "Each maintenance lasts 72 h and is paid in gold.", "Cada manutenção dura 72 h e é paga com ouro.");
                break;
        }
    }

    private void MostrarAviso(string texto)
    {
        avisoTexto = texto;
        avisoHasta = Time.unscaledTime + SegundosAviso;
        ActualizarNotaYAyuda();
    }

    // ---- Comprar

    private void PintarComprar(CampaignManager cm, int oro)
    {
        List<Entrada> entradas = new List<Entrada>();
        for (int i = 0; i < cm.herreriaStock.Count; i++)
        {
            Item it = cm.herreriaStock[i];
            if (it == null) { continue; }
            Entrada e = new Entrada { item = it, texto = TextoDe(it), orden = i };
            e.costo = HerreriaServicio.PrecioCompra(it);
            e.disponible = oro >= e.costo;
            entradas.Add(e);
        }

        PintarFilas(entradas, e =>
        {
            string color = e.disponible ? "#e6b50f" : "#e60f0f";
            string detalle = e.disponible
                ? T3("de oro  ·  +10%", "gold  ·  +10%", "de ouro  ·  +10%")
                : "<color=#e60f0f>" + T3("Oro insuficiente", "Not enough gold", "Ouro insuficiente") + "</color>";
            return new FilaTextos { precio = "<color=" + color + ">" + e.costo + "</color>", detalle = detalle, atenuado = false, resaltado = false };
        });

        MostrarVacio(entradas.Count == 0,
            T3("No quedan existencias.\nLa herrería renueva su oferta al llegar a un puesto comercial o a un asentamiento.",
               "Nothing left in stock.\nThe smithy renews its stock on reaching a trading post or settlement.",
               "Não restam mercadorias.\nA ferraria renova a oferta ao chegar a um posto comercial ou assentamento."));
    }

    // ---- Mejorar

    private void PintarMejorar(CampaignManager cm, int oro)
    {
        List<Entrada> entradas = new List<Entrada>();
        int orden = 0;

        if (equipo != null && equipo.listInventario != null)
        {
            foreach (GameObject go in equipo.listInventario)
            {
                Item it = go != null ? go.GetComponent<Item>() : null;
                if (it == null || !HerreriaMejoras.Admite(it)) { continue; }
                entradas.Add(CrearEntradaMejora(it, null, oro, orden++));
            }
        }

        MenuPersonajes menu = cm.scMenuPersonajes;
        if (menu != null && menu.listaPersonajes != null)
        {
            foreach (Personaje p in menu.listaPersonajes)
            {
                if (p == null) { continue; }
                if (p.itemArma != null) { entradas.Add(CrearEntradaMejora(p.itemArma, p.sNombre, oro, orden++)); }
                if (p.itemArmadura != null) { entradas.Add(CrearEntradaMejora(p.itemArmadura, p.sNombre, oro, orden++)); }
            }
        }

        entradas.Sort((a, b) =>
        {
            if (a.mejorable != b.mejorable) { return a.mejorable ? -1 : 1; }
            int r = b.item.iRareza.CompareTo(a.item.iRareza);
            return r != 0 ? r : a.orden.CompareTo(b.orden);
        });

        PintarFilas(entradas, e =>
        {
            FilaTextos t = new FilaTextos();
            int nivel = e.item.nivelMejora;
            if (!e.mejorable)
            {
                t.precio = "<color=#7d858c>—</color>";
                t.detalle = "<color=#7d858c>" + (nivel >= HerreriaMejoras.NivelMaximo
                    ? T3("Nivel máximo", "Max level", "Nível máximo")
                    : T3("Mejoras 2/2", "Upgrades 2/2", "Melhorias 2/2")) + "</color>";
                t.atenuado = true;
                return t;
            }

            bool pendiente = mejoraPendiente == e.item;
            t.precio = "<color=" + (e.disponible ? "#e89a3c" : "#e60f0f") + ">" + e.costo + "</color>";
            t.detalle = pendiente
                ? "<color=#e89a3c>" + T3("¿Mejorar? Clic para confirmar", "Upgrade? Click to confirm", "Melhorar? Clique para confirmar") + "</color>"
                : e.disponible
                    ? T3("de oro  ·  mejoras " + e.item.mejorasHerrero + "/2", "gold  ·  upgrades " + e.item.mejorasHerrero + "/2", "de ouro  ·  melhorias " + e.item.mejorasHerrero + "/2")
                    : "<color=#e60f0f>" + T3("Oro insuficiente", "Not enough gold", "Ouro insuficiente") + "</color>";
            t.resaltado = pendiente;
            return t;
        });

        MostrarVacio(entradas.Count == 0,
            T3("No tenés armas ni armaduras para mejorar.", "You have no weapons or armor to upgrade.", "Você não tem armas nem armaduras para melhorar."));
    }

    private Entrada CrearEntradaMejora(Item item, string equipadoPor, int oro, int orden)
    {
        Entrada e = new Entrada { item = item, texto = TextoDe(item), equipadoPor = equipadoPor, orden = orden };
        e.mejorable = HerreriaMejoras.PuedeMejorar(item);
        e.costo = HerreriaMejoras.Costo(item);
        e.disponible = e.mejorable && oro >= e.costo;
        return e;
    }

    // ---- Filas

    private struct FilaTextos
    {
        public string precio;
        public string detalle;
        public bool atenuado;
        public bool resaltado;
    }

    private void PintarFilas(List<Entrada> entradas, Func<Entrada, FilaTextos> textos)
    {
        for (int i = 0; i < entradas.Count; i++)
        {
            MercaderesFila fila;
            if (i < filas.Count) { fila = filas[i]; }
            else
            {
                fila = MercaderesFila.Crear(contenido, this, fuenteTexto, iconos, anchoFila, AltoFila);
                filas.Add(fila);
            }

            Entrada e = entradas[i];
            FilaTextos t = textos(e);
            string tipo = e.texto.meta;
            string resumen = null;
            if (pestania == Pestania.Mejorar)
            {
                if (!string.IsNullOrEmpty(e.equipadoPor))
                {
                    tipo += "  ·  <color=#e89a3c>" + T3("Equipado: ", "Equipped: ", "Equipado: ") + e.equipadoPor + "</color>";
                }

                resumen = e.mejorable
                    ? "<color=#e89a3c>+" + e.item.nivelMejora + " → +" + (e.item.nivelMejora + 1) + "</color>   " + HerreriaMejoras.TextoVistaPrevia(e.item)
                    : "<color=#7d858c>" + e.texto.resumen + "</color>";
            }

            fila.LlenarCon(e.item, e.texto, t.precio, t.detalle, tipo, resumen, t.atenuado, t.resaltado);
            fila.Rect.anchoredPosition = new Vector2(0f, -(i * (AltoFila + SeparacionFila)));
            fila.gameObject.SetActive(true);
        }

        for (int i = entradas.Count; i < filas.Count; i++) { filas[i].gameObject.SetActive(false); }

        contenido.sizeDelta = new Vector2(0f, Mathf.Max(0f, entradas.Count * (AltoFila + SeparacionFila) - SeparacionFila));
        if (volverArriba)
        {
            volverArriba = false;
            scroll.StopMovement();
            contenido.anchoredPosition = Vector2.zero;
        }
    }

    private void MostrarVacio(bool vacio, string texto)
    {
        txtVacio.gameObject.SetActive(vacio);
        if (vacio) { txtVacio.text = texto; }
    }

    // ---- Mantenimiento

    private void PintarMantenimiento(CampaignManager cm)
    {
        PintarTarjeta(tarjetaArmas, cm, true);
        PintarTarjeta(tarjetaArmaduras, cm, false);
        txtVacio.gameObject.SetActive(false);
    }

    private void PintarTarjeta(TarjetaMantenimiento t, CampaignManager cm, bool armas)
    {
        float horas = armas ? cm.sequitoHerrerosMantArmasHoras : cm.sequitoHerrerosMantArmadurasHoras;
        t.titulo.text = armas ? T3("Mantenimiento de armas", "Weapon maintenance", "Manutenção de armas") : T3("Mantenimiento de armaduras", "Armor maintenance", "Manutenção de armaduras");
        string clave = armas
            ? "Mantenimiento Armas: El Herrero realizará un mantenimiento general de las armas de los personajes. Aumenta su Ataque en 1 y su daño en 2 durante 72 h."
            : "Mantenimiento Armaduras: El Herrero realizará un mantenimiento general de las armaduras de los personajes. Aumenta su Defensa en 1 y su Armadura en 2 durante 72 h.";
        t.descripcion.text = TextoDespuesDeDosPuntos(TRADU.i != null ? TRADU.i.Traducir(clave) : clave);

        if (horas > 0f)
        {
            t.estado.text = "<color=#7fd6a8>" + T3("Activo por ", "Active for ", "Ativo por ") + cm.FormatearDuracionHoras(horas) + "</color>";
            t.boton.gameObject.SetActive(false);
        }
        else
        {
            bool alcanza = cm.GetOroActuales() >= HerreriaServicio.CostoMantenimiento;
            t.estado.text = T3("Sin mantenimiento", "Not maintained", "Sem manutenção");
            t.boton.gameObject.SetActive(true);
            t.boton.SetTexto(T3("Realizar", "Perform", "Realizar") + "  <size=88%>" + (alcanza ? "<color=#e6b50f>" : "<color=#e60f0f>") + HerreriaServicio.CostoMantenimiento + " " + T3("Oro", "Gold", "Ouro") + "</color></size>");
        }
    }

    // Los textos de mantenimiento ya existentes traen un prefijo "Titulo: descripcion"; aca el titulo se muestra aparte.
    private static string TextoDespuesDeDosPuntos(string texto)
    {
        if (string.IsNullOrEmpty(texto)) { return string.Empty; }
        int i = texto.IndexOf(':');
        int j = texto.IndexOf('：');
        if (i < 0 || (j >= 0 && j < i)) { i = j; }
        return i >= 0 && i < texto.Length - 1 ? texto.Substring(i + 1).Trim() : texto;
    }

    // ------------------------------------------------------------------ Acciones de fila

    public void AlHacerClic(MercaderesFila fila, bool derecho)
    {
        if (fila == null || fila.Item == null || derecho) { return; }
        Item item = fila.Item;

        if (pestania == Pestania.Comprar)
        {
            TooltipItems.Instance?.HideTooltip();
            ResultadoHerreria r = HerreriaServicio.Comprar(item);
            if (r == ResultadoHerreria.SinEspacio)
            {
                MostrarAviso(T3("Sin espacio en el inventario. Vendé o equipá algo antes de comprar.", "Inventory full. Sell or equip something before buying.", "Inventário cheio. Venda ou equipe algo antes de comprar."));
            }
            else if (r == ResultadoHerreria.SinOro)
            {
                MostrarAviso(T3("No alcanza el oro.", "Not enough gold.", "Ouro insuficiente."));
            }

            Refrescar();
            return;
        }

        if (pestania != Pestania.Mejorar || !HerreriaMejoras.PuedeMejorar(item)) { return; }

        if (mejoraPendiente != item)
        {
            mejoraPendiente = item;
            mejoraPendienteHasta = Time.unscaledTime + SegundosConfirmacion;
            Refrescar();
            return;
        }

        mejoraPendiente = null;
        TooltipItems.Instance?.HideTooltip();
        cacheTextos.Remove(item.GetInstanceID());
        ResultadoHerreria res = HerreriaServicio.Mejorar(item);
        if (res == ResultadoHerreria.SinOro) { MostrarAviso(T3("No alcanza el oro.", "Not enough gold.", "Ouro insuficiente.")); }
        Refrescar();
    }
}
