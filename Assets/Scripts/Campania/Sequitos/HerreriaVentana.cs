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
        if (item == null || equipo == null || !cm.herreriaStock.Contains(item) || equipo.listInventario == null || equipo.listInventario.Contains(item.gameObject)) { return ResultadoHerreria.NoDisponible; }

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

    // Validar la posesión al confirmar: la fila puede haber quedado obsoleta.
    private static bool PerteneceAlGrupo(CampaignManager cm, Item item)
    {
        MenuPersonajes menu = cm.scMenuPersonajes;
        if (menu == null) return false;
        if (menu.scEquipo != null && menu.scEquipo.listInventario != null &&
            menu.scEquipo.listInventario.Contains(item.gameObject)) return true;
        if (menu.listaPersonajes == null) return false;
        foreach (Personaje p in menu.listaPersonajes)
            if (p != null && (p.itemArma == item || p.itemArmadura == item)) return true;
        return false;
    }

    public static ResultadoHerreria Mejorar(Item item)
    {
        CampaignManager cm = Cm;
        if (item == null || cm == null || !HerreriaMejoras.PuedeMejorar(item) || !PerteneceAlGrupo(cm, item)) { return ResultadoHerreria.NoDisponible; }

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
            ? TextosEquipoZh.Z("-The Blacksmith upgraded " + nombre + " to +" + item.nivelMejora + " for " + costo + " gold.", "-铁匠将" + nombre + "强化至 +" + item.nivelMejora + "，花费 " + costo + " 金币。")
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
// Se construye en tiempo de ejecucion: dentro del panel del sequito (los objetos viejos quedan apagados) o en la pestaña
// de herrería del puesto comercial y los asentamientos. Misma base visual que la tienda de Mercaderes, con acento de brasa.
public class HerreriaVentana : MonoBehaviour, IFilaItemListener
{
    private enum Pestania { Comprar, Mejorar, Mantenimiento }

    private const float AltoFila = 74f;
    private const float SeparacionFila = 4f;
    private const float AnchoBarra = 8f;
    private const float Margen = 30f;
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
    private float yPestanias;
    private Equipo equipo;

    // ---- Widgets
    private TextMeshProUGUI txtRecursos;
    private TextMeshProUGUI txtNota;
    private TextMeshProUGUI txtVacio;
    private TextMeshProUGUI txtAyuda;
    private InventarioBoton btnComprar;
    private InventarioBoton btnMejorar;
    private InventarioBoton btnMantenimiento;
    private InventarioBoton[] pestanias;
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

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int i = Idioma();
        return i == 1 ? TextosEquipoZh.Z(en, zh) : i == 2 ? pt : es;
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

    // El puesto crea el contenido inactivo y comparte marco y navegación con Recursos.
    internal static HerreriaVentana CrearEnPuesto(RectTransform raiz, TMP_FontAsset titulo)
    {
        var vista = raiz.gameObject.AddComponent<HerreriaVentana>();
        vista.panel = raiz;
        LibroDocumento.Base(raiz, "Taller");
        vista.fuenteTitulo = titulo;
        vista.fuenteTexto = Resources.Load<TMP_FontAsset>("Fuentes/SpectralSC/SpectralSC-Regular SDF") ?? TMP_Settings.defaultFontAsset;
        return vista;
    }

    internal void AbrirEnPuesto()
    {
        avisoTexto = null;
        pestania = Pestania.Comprar;
        gameObject.SetActive(true);
    }

    // ------------------------------------------------------------------ Construccion

    private void Construir()
    {
        construida = true;

        MenuPersonajes menu = Campania != null ? Campania.scMenuPersonajes : null;
        equipo = menu != null ? menu.scEquipo : null;

        W = panel.sizeDelta.x;
        H = panel.sizeDelta.y;
        anchoCuerpo = W - Margen * 2f;
        anchoFila = anchoCuerpo - AnchoBarra - 6f;

        if (esSequito)
        {
            reservaInferior = 88;
            yPestanias = SequitoPanelVisual.Inicio;
        }
        else
        {
            // El marco del puesto ocupa más espacio arriba y abajo que la ficha del séquito.
            reservaInferior = 34f;
            yPestanias = 190f;
            SequitoPanelVisual.Banda(panel, "HerrFranja", Margen, yPestanias - 37, anchoCuerpo, 31, SelloSequito.Tinta(1));
        }

        // Recursos
        txtRecursos = SequitoPanelVisual.Texto(panel, "HerrRecursos", "", Margen + 12, yPestanias - 36,
            anchoCuerpo - 24, 29, 17, SequitoPanelVisual.Marfil, TextAlignmentOptions.Center);

        // Pestanas
        int cantidadPestanias = esSequito ? 3 : 2;
        float anchoTab = (anchoCuerpo - 8 * (cantidadPestanias - 1)) / cantidadPestanias;
        float inicioPestanias = Margen;
        btnComprar = CrearPestania("HerrTabComprar", inicioPestanias, anchoTab, () => CambiarPestania(Pestania.Comprar));
        btnMejorar = CrearPestania("HerrTabMejorar", inicioPestanias + anchoTab + 8f, anchoTab, () => CambiarPestania(Pestania.Mejorar));
        if (esSequito) { btnMantenimiento = CrearPestania("HerrTabMant", inicioPestanias + 2f * (anchoTab + 8f), anchoTab, () => CambiarPestania(Pestania.Mantenimiento)); }

        pestanias = esSequito ? new[] { btnComprar, btnMejorar, btnMantenimiento } : new[] { btnComprar, btnMejorar };
        txtNota = SequitoPanelVisual.Texto(panel, "HerrNota", "", Margen, yPestanias + 42, anchoCuerpo, 38,
            15, ColorBrasa, TextAlignmentOptions.Center);

        float yLista = yPestanias + 84;
        float yPie = H - reservaInferior - 34f;
        // Dejar filas enteras en la posición inicial del scroll.
        float paso = AltoFila + SeparacionFila;
        float altoLista = Mathf.Floor((yPie - yLista - 2) / paso) * paso - SeparacionFila;

        // Lista con scroll
        GameObject vpGo = new GameObject("HerrViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport = (RectTransform)vpGo.transform;
        viewport.SetParent(panel, false);
        InventarioVentana.Anclar(viewport, Margen, yLista, anchoFila, altoLista);
        vpGo.GetComponent<Image>().color = new Color(0.025f, 0.021f, 0.018f, 0.53f);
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
        if (!esSequito) SequitoPanelVisual.CrearSeparador(panel, "HerrSeparadorPie", 0, yPie - 17, anchoCuerpo, 12);
        txtAyuda = SequitoPanelVisual.Texto(panel, "HerrAyuda", "", Margen, yPie, anchoCuerpo, 36, 15,
            SequitoPanelVisual.Suave, TextAlignmentOptions.Center);
    }

    private InventarioBoton CrearPestania(string nombre, float x, float anchoTab, Action alClic)
    {
        InventarioBoton b = InventarioBoton.Crear(nombre, panel, string.Empty, x, yPestanias, anchoTab, 40f, 17f, fuenteTitulo, alClic);
        b.ModoPestania(ColorBrasa);
        b.GetComponentInChildren<TextMeshProUGUI>(true).margin = new Vector4(16, 0, 16, 0);
        SequitoPanelVisual.AplicarArteBoton(b.GetComponent<Image>());
        b.AutoAjustar(11f);
        return b;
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
        var fondo = SequitoPanelVisual.Banda(padre, "FondoMantenimiento", 0, y, anchoCuerpo, 176, SelloSequito.Tinta(1));
        t.titulo = SequitoPanelVisual.Texto(fondo, "Titulo", "", 16, 10, anchoCuerpo - 32, 32, 22, SelloSequito.Tinta(1));
        t.descripcion = SequitoPanelVisual.Texto(fondo, "Descripcion", "", 16, 44, anchoCuerpo - 32, 66, 17,
            SequitoPanelVisual.Marfil, TextAlignmentOptions.TopLeft);
        t.estado = SequitoPanelVisual.Texto(fondo, "Estado", "", 16, 118, 226, 46, 16, SequitoPanelVisual.Suave);
        t.boton = InventarioBoton.Crear("Boton", fondo, string.Empty, anchoCuerpo - 260, 118, 244, 46, 17f, fuenteTitulo, alClic);
        t.boton.AutoAjustar(12);
        EstiloBotonConSprite(t.boton);
        return t;
    }

    private void EstiloBotonConSprite(InventarioBoton b)
    {
        SequitoPanelVisual.AplicarArteBoton(b.GetComponent<Image>());

        Outline borde = b.GetComponent<Outline>();
        if (borde != null) { borde.enabled = false; }
        b.SetColores(new Color(0.92f, 0.9f, 0.86f, 1f), Color.white, new Color(0.94f, 0.89f, 0.78f, 1f));
    }

    // ------------------------------------------------------------------ Estado

    private void ElegirPestania(int indice) => CambiarPestania((Pestania)indice);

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
        if (!cacheTextos.TryGetValue(id, out t) || t.mejora != item.nivelMejora)
        {
            t = ItemTooltipFormatter.ConstruirTextoInventario(item);
            cacheTextos[id] = t;
        }

        return t;
    }

    private void Update()
    {
        if (!construida) { return; }

        CicloPestanasMando.Procesar(pestanias, (int)pestania, ElegirPestania);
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

        txtRecursos.text = SequitoPanelVisual.Recursos(oro, ultimosMateriales);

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
            string detalle = e.disponible
                ? T3("Comprar · +10%", "Buy · +10%", "Comprar · +10%", "购买 · 加价10%")
                : MercaderesFila.FaltaOro(e.costo, oro);
            return new FilaTextos { precio = SequitoPanelVisual.Precio(e.costo, e.disponible), detalle = detalle, atenuado = false, resaltado = false };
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
            t.precio = SequitoPanelVisual.Precio(e.costo, e.disponible);
            t.detalle = pendiente
                ? "<color=#e89a3c>" + T3("Confirmar mejora", "Confirm upgrade", "Confirmar melhoria", "确认强化") + "</color>"
                : e.disponible
                    ? "+" + nivel + " → +" + HerreriaMejoras.NivelDestino(e.item) + "   ·   " + e.item.mejorasHerrero + "/" + HerreriaMejoras.MaxMejorasPorItem
                    : MercaderesFila.FaltaOro(e.costo, oro);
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
                fila = MercaderesFila.Crear(contenido, this, fuenteTexto, anchoFila, AltoFila);
                filas.Add(fila);
            }

            Entrada e = entradas[i];
            FilaTextos t = textos(e);
            string vistaPreviaMejora = null;
            if (pestania == Pestania.Mejorar)
            {
                if (!string.IsNullOrEmpty(e.equipadoPor))
                {
                    vistaPreviaMejora = "<color=#e89a3c>" + T3("Equipado: ", "Equipped: ", "Equipado: ") + e.equipadoPor + "</color>";
                }

                if (e.mejorable)
                {
                    if (vistaPreviaMejora != null) { vistaPreviaMejora += "\n"; }
                    vistaPreviaMejora += "<color=#e89a3c>+" + e.item.nivelMejora + " → +" + (e.item.nivelMejora + 1)
                        + "</color>   " + HerreriaMejoras.TextoVistaPrevia(e.item);
                }
            }

            fila.LlenarCon(e.item, e.texto, t.precio, t.detalle, vistaPreviaMejora, t.atenuado, t.resaltado, e.equipadoPor);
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
            // La barra del puesto se crea con la ventana activa. Sincronizar su valor
            // antes del primer layout evita que desplace la lista al último artículo.
            scroll.verticalScrollbar.SetValueWithoutNotify(1f);
            scroll.verticalNormalizedPosition = 1f;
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
            t.boton.SetTexto(T3("Realizar", "Perform", "Realizar") + "  <size=88%>" + SequitoPanelVisual.Precio(HerreriaServicio.CostoMantenimiento, alcanza) + " " + T3("Oro", "Gold", "Ouro") + "</size>");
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
                MostrarAviso(MercaderesFila.FaltaOro(HerreriaServicio.PrecioCompra(item), MercaderesVentana.Campania.GetOroActuales()));
            }

            Refrescar();
            return;
        }

        if (pestania != Pestania.Mejorar || !HerreriaMejoras.PuedeMejorar(item)) { return; }

        int costo = HerreriaMejoras.Costo(item);
        int oro = MercaderesVentana.Campania.GetOroActuales();
        if (oro < costo)
        {
            mejoraPendiente = null;
            MostrarAviso(MercaderesFila.FaltaOro(costo, oro));
            Refrescar();
            return;
        }

        if (mejoraPendiente != item || Time.unscaledTime > mejoraPendienteHasta)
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
