using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Interfaz del Sequito de Mercaderes: pestanas Comprar / Vender, lista de items con precio, filtros y mejora de tiendas.
// Se construye en tiempo de ejecucion dentro del panel "Contenido" del sequito y deja los objetos viejos apagados.
// Vender: el mercader paga la mitad del valor del item, +10% por cada nivel de tiendas (50% / 60% / 70% / 80%).
public class MercaderesVentana : MonoBehaviour, IFilaItemListener
{
    private const float Margen = 18f;
    private const float AltoFila = 62f;
    private const float SeparacionFila = 4f;
    private const float AnchoBarra = 8f;
    private const float SegundosConfirmacion = 3.5f;
    private static readonly Color ColorOro = new Color(0.9f, 0.71f, 0.06f, 1f);
    private static readonly Color ColorSinFondos = new Color(0.9f, 0.18f, 0.18f, 1f);
    private static readonly Color ColorGanancia = new Color(0.5f, 0.84f, 0.66f, 1f);

    private sealed class Entrada
    {
        public Item item;
        public ItemTooltipFormatter.TextoInventarioItem texto;
        public int precio;
        public bool disponible;   // comprar: alcanza el oro. vender: tiene valor
        public int orden;
    }

    // Punto de acceso a la campana; las pruebas del editor pueden reemplazarlo porque CampaignManager.Instance solo existe en juego.
    public static Func<CampaignManager> ProveedorCampania;
    internal static CampaignManager Campania { get { return ProveedorCampania != null ? ProveedorCampania() : CampaignManager.Instance; } }

    private SequitoMercaderes sequito;
    private Equipo equipo;
    private RectTransform panel;
    private RectTransform viewport;
    private RectTransform contenido;
    private ScrollRect scroll;
    private bool construida;

    private TextMeshProUGUI txtRecursos;
    private TextMeshProUGUI txtNivel;
    private TextMeshProUGUI txtOferta;
    private TextMeshProUGUI txtVenta;
    private TextMeshProUGUI txtVacio;
    private TextMeshProUGUI txtEfectoMejora;
    private TextMeshProUGUI txtAyuda;
    private readonly List<Image> pips = new List<Image>();
    private InventarioBoton btnMejorar;
    private InventarioBoton btnComprar;
    private InventarioBoton btnVender;
    private readonly List<InventarioBoton> chips = new List<InventarioBoton>();
    private readonly int[] tiposChip = { 5, 1, 2, 3, 4 };
    private InventarioBoton btnOrden;
    private InventarioBoton btnPagables;
    private TMP_InputField busqueda;
    private readonly List<MercaderesFila> filas = new List<MercaderesFila>();
    private readonly Dictionary<int, ItemTooltipFormatter.TextoInventarioItem> cacheTextos = new Dictionary<int, ItemTooltipFormatter.TextoInventarioItem>();
    private int idiomaCache = -1;

    private TMP_FontAsset fuenteTitulo;
    private TMP_FontAsset fuenteTexto;
    private TMP_SpriteAsset iconos;
    private Sprite spriteSeparador;
    private Sprite spriteBoton;

    private bool modoVender;
    private int categoria = 5;
    private int modoOrden;
    private bool soloPagables;
    private string textoBusqueda = string.Empty;
    private float anchoFila;
    private bool tecladoCapturado;
    private bool volverArriba = true;
    private string avisoTexto;
    private float avisoHasta;

    private Item ventaPendiente;
    private float ventaPendienteHasta;
    private int ultimoOro = int.MinValue;
    private int ultimosMateriales = int.MinValue;
    private int ultimoInventario = -1;
    private int ultimoTier = -1;
    private float proximaRevision;

    // ------------------------------------------------------------------ Apertura

    public static MercaderesVentana Asegurar(SequitoMercaderes sequito, RectTransform contenedor)
    {
        if (sequito == null || contenedor == null) { return null; }

        MercaderesVentana v = contenedor.GetComponent<MercaderesVentana>();
        if (v == null) { v = contenedor.gameObject.AddComponent<MercaderesVentana>(); }
        v.sequito = sequito;
        v.panel = contenedor;
        if (!v.construida) { v.Construir(); }
        return v;
    }

    private static int Idioma() { return CatalogoModificadoresArma.IdiomaActual(); }

    private static string T3(string es, string en, string pt)
    {
        int i = Idioma();
        return i == 1 ? en : i == 2 ? pt : es;
    }

    private void OnEnable()
    {
        volverArriba = true;
        if (construida) { Refrescar(); }
    }

    private void OnDisable()
    {
        TooltipItems.Instance?.HideTooltip();
        LiberarTeclado();
        ventaPendiente = null;
    }

    private void CapturarTeclado()
    {
        if (tecladoCapturado) { return; }
        tecladoCapturado = true;
        Hotkeys.BeginCapture();
    }

    private void LiberarTeclado()
    {
        if (!tecladoCapturado) { return; }
        tecladoCapturado = false;
        Hotkeys.EndCapture();
    }

    // ------------------------------------------------------------------ Construccion

    private void Construir()
    {
        construida = true;

        MenuPersonajes menu = Campania != null ? Campania.scMenuPersonajes : null;
        equipo = menu != null ? menu.scEquipo : null;
        Sequito sc = sequito.GetComponent<Sequito>();
        TooltipItems tt = TooltipItems.Instance;
        fuenteTitulo = sc != null && sc.txtNombre != null ? sc.txtNombre.font : TMP_Settings.defaultFontAsset;
        fuenteTexto = sc != null && sc.txtdesc != null ? sc.txtdesc.font : (tt != null && tt.tooltipText != null ? tt.tooltipText.font : TMP_Settings.defaultFontAsset);
        iconos = Resources.Load<TMP_SpriteAsset>("Imagenes/RecursosSprites/IconosTextoCombate/ICONOS_COMBATE");
        TextoIconosCombate.NormalizarSpriteAsset(iconos);
        spriteSeparador = Resources.Load<Sprite>("Imagenes/separador sequitos");
        spriteBoton = Resources.Load<Sprite>("Botonopciones");

        // Los objetos viejos de la tienda quedan apagados; el encabezado comun (nombre y separador) se conserva.
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform hijo = panel.GetChild(i);
            if (!hijo.name.StartsWith("Seq")) { hijo.gameObject.SetActive(false); }
        }

        float W = SequitoPanelVisual.TamanioPanel.x;
        float H = SequitoPanelVisual.TamanioPanel.y;
        float M = (W - SequitoPanelVisual.AnchoCuerpo) * 0.5f;
        float ancho = SequitoPanelVisual.AnchoCuerpo;
        anchoFila = ancho - AnchoBarra - 6f;

        // Recursos
        txtRecursos = InventarioVentana.Texto("MercRecursos", panel, string.Empty, 19f, InventarioVentana.ColorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTitulo, M, 64f, ancho, 28f);

        // Tamano de tiendas (sin caja: texto directo sobre el marco)
        txtNivel = InventarioVentana.Texto("MercNivel", panel, string.Empty, 17f, InventarioVentana.ColorBronce, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuenteTitulo, M, 98f, 300f, 24f);
        for (int i = 0; i < 3; i++)
        {
            RectTransform pip = InventarioVentana.Rect("MercPip" + i, panel, M + i * 24f, 126f, 20f, 7f);
            Image pipImg = pip.gameObject.AddComponent<Image>();
            pipImg.raycastTarget = false;
            pips.Add(pipImg);
        }
        txtOferta = InventarioVentana.Texto("MercOferta", panel, string.Empty, 14f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuenteTexto, M, 140f, 300f, 20f);
        txtVenta = InventarioVentana.Texto("MercVenta", panel, string.Empty, 14f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuenteTexto, M, 158f, 300f, 20f);
        btnMejorar = InventarioBoton.Crear("MercMejorar", panel, string.Empty, W - M - 214f, 98f, 214f, 62f, 14f, fuenteTitulo, () => { sequito.MejorarTiendas(); Refrescar(); });
        EstiloBotonConSprite(btnMejorar);
        txtEfectoMejora = InventarioVentana.Texto("MercEfectoMejora", panel, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, W - M - 214f, 162f, 214f, 18f);
        SeparadorDeSeccion("MercSeparador1", 184f);

        // Pestanas Comprar / Vender
        float anchoTab = (ancho - 6f) / 2f;
        btnComprar = InventarioBoton.Crear("MercTabComprar", panel, string.Empty, M, 194f, anchoTab, 34f, 21f, fuenteTitulo, () => CambiarModo(false));
        btnVender = InventarioBoton.Crear("MercTabVender", panel, string.Empty, M + anchoTab + 6f, 194f, anchoTab, 34f, 21f, fuenteTitulo, () => CambiarModo(true));
        btnComprar.ModoTexto();
        btnVender.ModoTexto();

        // Categorias
        string[] nombres =
        {
            T3("Todo", "All", "Tudo"), T3("Armas", "Weapons", "Armas"), T3("Armaduras", "Armor", "Armaduras"),
            T3("Accesorios", "Accessories", "Acessórios"), T3("Consumibles", "Consumables", "Consumíveis")
        };
        float anchoChip = ancho / tiposChip.Length;
        for (int i = 0; i < tiposChip.Length; i++)
        {
            int tipo = tiposChip[i];
            InventarioBoton b = InventarioBoton.Crear("MercChip" + tipo, panel, nombres[i], M + anchoChip * i, 234f, anchoChip - 2f, 24f, 14f, fuenteTexto, () => { categoria = tipo; volverArriba = true; Refrescar(); });
            b.Datos = nombres[i];
            b.ModoTexto();
            chips.Add(b);
        }

        // Herramientas
        busqueda = CrearBusqueda(panel, M, 266f, 230f, 28f);
        btnOrden = InventarioBoton.Crear("MercOrden", panel, string.Empty, M + 240f, 266f, 130f, 28f, 14f, fuenteTexto, () => { modoOrden = (modoOrden + 1) % 4; Refrescar(); });
        btnPagables = InventarioBoton.Crear("MercPagables", panel, string.Empty, M + 380f, 266f, ancho - 380f, 28f, 14f, fuenteTexto, () => { soloPagables = !soloPagables; Refrescar(); });
        btnOrden.ModoTexto();
        btnPagables.ModoTexto();

        // Lista
        float yLista = 302f;
        float altoLista = H - yLista - 44f;
        GameObject vpGo = new GameObject("MercViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport = (RectTransform)vpGo.transform;
        viewport.SetParent(panel, false);
        InventarioVentana.Anclar(viewport, M, yLista, anchoFila, altoLista);
        vpGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        GameObject contGo = new GameObject("MercContenido", typeof(RectTransform));
        contenido = (RectTransform)contGo.transform;
        contenido.SetParent(viewport, false);
        contenido.anchorMin = new Vector2(0f, 1f); contenido.anchorMax = new Vector2(1f, 1f); contenido.pivot = new Vector2(0.5f, 1f);
        contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = new Vector2(0f, 100f);

        GameObject sbGo = new GameObject("MercBarra", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        RectTransform sbRect = (RectTransform)sbGo.transform;
        sbRect.SetParent(panel, false);
        InventarioVentana.Anclar(sbRect, M + anchoFila + 4f, yLista, AnchoBarra, altoLista);
        sbGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        GameObject asa = new GameObject("Asa", typeof(RectTransform), typeof(Image));
        RectTransform asaRect = (RectTransform)asa.transform;
        asaRect.SetParent(sbRect, false);
        InventarioVentana.Estirar(asaRect);
        Image asaImg = asa.GetComponent<Image>();
        asaImg.color = InventarioVentana.ColorBronceApagado;
        Scrollbar barra = sbGo.GetComponent<Scrollbar>();
        barra.handleRect = asaRect; barra.targetGraphic = asaImg; barra.direction = Scrollbar.Direction.BottomToTop;

        scroll = vpGo.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = contenido; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = barra; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        txtVacio = InventarioVentana.Texto("MercVacio", viewport, string.Empty, 17f, InventarioVentana.ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, 0f, 70f, anchoFila, 60f);
        txtVacio.textWrappingMode = TextWrappingModes.Normal;

        // Pie
        SeparadorDeSeccion("MercSeparador2", H - 42f);
        txtAyuda = InventarioVentana.Texto("MercAyuda", panel, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopLeft, FontStyles.Italic, fuenteTexto, M + 4f, H - 34f, ancho - 8f, 30f);
        txtAyuda.textWrappingMode = TextWrappingModes.Normal;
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

    private void SeparadorDeSeccion(string nombre, float y)
    {
        RectTransform sep = InventarioVentana.Rect(nombre, panel, (panel.rect.width - 440f) * 0.5f, y, 440f, 18f);
        Image img = sep.gameObject.AddComponent<Image>();
        img.sprite = spriteSeparador;
        img.raycastTarget = false;
    }

    private TMP_InputField CrearBusqueda(Transform padre, float x, float y, float w, float h)
    {
        GameObject go = new GameObject("MercBusqueda", typeof(RectTransform), typeof(Image));
        go.SetActive(false);
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        InventarioVentana.Anclar(rt, x, y, w, h);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);

        // Solo una linea bronce debajo, como un campo de pergamino.
        RectTransform linea = InventarioVentana.Rect("Linea", rt, 0f, h - 1f, w, 1f);
        Image lineaImg = linea.gameObject.AddComponent<Image>();
        lineaImg.color = InventarioVentana.ColorBronceApagado;
        lineaImg.raycastTarget = false;

        GameObject areaGo = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D));
        RectTransform area = (RectTransform)areaGo.transform;
        area.SetParent(rt, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(4f, 2f); area.offsetMax = new Vector2(-4f, -2f);
        TextMeshProUGUI texto = InventarioVentana.Texto("Texto", area, string.Empty, 14f, InventarioVentana.ColorTexto, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, fuenteTexto, 0f, 0f, 10f, 10f);
        InventarioVentana.Estirar(texto.rectTransform);
        TextMeshProUGUI ph = InventarioVentana.Texto("Placeholder", area, T3("Buscar…", "Search…", "Buscar…"), 14f, InventarioVentana.ColorApagado, TextAlignmentOptions.MidlineLeft, FontStyles.Italic, fuenteTexto, 0f, 0f, 10f, 10f);
        InventarioVentana.Estirar(ph.rectTransform);

        TMP_InputField input = go.AddComponent<TMP_InputField>();
        input.textViewport = area; input.textComponent = texto; input.placeholder = ph; input.fontAsset = fuenteTexto;
        input.lineType = TMP_InputField.LineType.SingleLine; input.pointSize = 14f;
        input.caretColor = InventarioVentana.ColorBronce;
        input.selectionColor = new Color(0.79f, 0.66f, 0.42f, 0.35f);
        input.onValueChanged.AddListener(v => { textoBusqueda = v ?? string.Empty; Refrescar(); });
        input.onSelect.AddListener(_ => CapturarTeclado());
        input.onDeselect.AddListener(_ => LiberarTeclado());
        input.onEndEdit.AddListener(_ => LiberarTeclado());
        go.SetActive(true);
        return input;
    }

    private static void Linea(Transform padre, float x, float y, float w)
    {
        RectTransform rt = InventarioVentana.Rect("MercLinea", padre, x, y, w, 1f);
        Image img = rt.gameObject.AddComponent<Image>();
        Color c = InventarioVentana.ColorBronceApagado;
        img.color = new Color(c.r, c.g, c.b, 0.55f);
        img.raycastTarget = false;
    }

    // ------------------------------------------------------------------ Estado

    private void CambiarModo(bool vender)
    {
        if (modoVender == vender) { return; }
        modoVender = vender;
        ventaPendiente = null;
        TooltipItems.Instance?.HideTooltip();
        volverArriba = true;
        Refrescar();
    }

    private static int TipoDe(Item item)
    {
        if (item is Arma) { return 1; }
        if (item is Armadura) { return 2; }
        if (item is Accesorio) { return 3; }
        if (item is Consumible) { return 4; }
        return 5;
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
        if (!construida || Time.unscaledTime < proximaRevision) { return; }
        proximaRevision = Time.unscaledTime + 0.25f;

        if (ventaPendiente != null && Time.unscaledTime > ventaPendienteHasta)
        {
            ventaPendiente = null;
            Refrescar();
            return;
        }

        if (avisoTexto != null && Time.unscaledTime > avisoHasta)
        {
            avisoTexto = null;
            Refrescar();
            return;
        }

        CampaignManager cm = Campania;
        if (cm == null) { return; }
        int oro = cm.GetOroActuales();
        int mat = cm.GetMaterialesActuales();
        int inv = equipo != null && equipo.listInventario != null ? equipo.listInventario.Count : 0;
        if (oro != ultimoOro || mat != ultimosMateriales || inv != ultimoInventario || cm.sequitoMercaderesTier != ultimoTier) { Refrescar(); }
    }

    // ------------------------------------------------------------------ Refresco

    public void Refrescar()
    {
        if (!construida || sequito == null || Campania == null) { return; }

        CampaignManager cm = Campania;
        MenuPersonajes menu = cm.scMenuPersonajes;
        if (equipo == null && menu != null) { equipo = menu.scEquipo; }

        int oro = cm.GetOroActuales();
        ultimoOro = oro;
        ultimosMateriales = cm.GetMaterialesActuales();
        ultimoTier = cm.sequitoMercaderesTier;
        ultimoInventario = equipo != null && equipo.listInventario != null ? equipo.listInventario.Count : 0;

        List<Item> fuente = new List<Item>();
        int[] conteoCategoria = new int[6];
        int totalComprar = 0, totalVender = 0;

        if (sequito.ItemsVendidos != null)
        {
            foreach (Item it in sequito.ItemsVendidos) { if (it != null) { totalComprar++; } }
        }

        if (equipo != null && equipo.listInventario != null)
        {
            foreach (GameObject go in equipo.listInventario)
            {
                Item it = go != null ? go.GetComponent<Item>() : null;
                if (it != null) { totalVender++; }
            }
        }

        if (modoVender)
        {
            if (equipo != null && equipo.listInventario != null)
            {
                foreach (GameObject go in equipo.listInventario)
                {
                    Item it = go != null ? go.GetComponent<Item>() : null;
                    if (it != null) { fuente.Add(it); }
                }
            }
        }
        else if (sequito.ItemsVendidos != null)
        {
            foreach (Item it in sequito.ItemsVendidos) { if (it != null) { fuente.Add(it); } }
        }

        string consulta = textoBusqueda.Trim().ToLowerInvariant();
        List<Entrada> entradas = new List<Entrada>();
        int orden = 0;
        foreach (Item it in fuente)
        {
            int tipo = TipoDe(it);
            conteoCategoria[5]++;
            conteoCategoria[tipo]++;
            if (categoria != 5 && tipo != categoria) { continue; }

            Entrada e = new Entrada { item = it, texto = TextoDe(it), orden = orden++ };
            if (modoVender)
            {
                e.precio = sequito.PrecioVenta(it);
                e.disponible = e.precio > 0;
            }
            else
            {
                e.precio = cm.ObtenerCostoCompraConPresagios(it.iPrecio);
                e.disponible = oro >= e.precio;
                if (soloPagables && !e.disponible) { continue; }
            }

            if (consulta.Length > 0 && e.texto.buscable.IndexOf(consulta, StringComparison.Ordinal) < 0) { continue; }
            entradas.Add(e);
        }

        entradas.Sort(Comparar);
        ActualizarCabecera(cm, totalComprar, totalVender, conteoCategoria);
        PintarFilas(entradas);
    }

    private int Comparar(Entrada a, Entrada b)
    {
        // Lo fijado siempre arriba al comprar.
        if (!modoVender)
        {
            bool fa = sequito.EsItemPineado(a.item), fb = sequito.EsItemPineado(b.item);
            if (fa != fb) { return fa ? -1 : 1; }
        }

        int r;
        switch (modoOrden)
        {
            case 1:
                r = TipoDe(a.item).CompareTo(TipoDe(b.item));
                if (r == 0) { r = b.item.iRareza.CompareTo(a.item.iRareza); }
                break;
            case 2:
                r = string.Compare(a.item.sNombreItem, b.item.sNombreItem, StringComparison.CurrentCultureIgnoreCase);
                break;
            case 3:
                r = b.precio.CompareTo(a.precio);
                break;
            default:
                r = b.item.iRareza.CompareTo(a.item.iRareza);
                if (r == 0) { r = string.Compare(a.item.sNombreItem, b.item.sNombreItem, StringComparison.CurrentCultureIgnoreCase); }
                break;
        }

        return r != 0 ? r : a.orden.CompareTo(b.orden);
    }

    private static string NombreOrden(int modo)
    {
        switch (modo)
        {
            case 1: return T3("Tipo", "Type", "Tipo");
            case 2: return T3("Nombre", "Name", "Nome");
            case 3: return T3("Precio", "Price", "Preço");
            default: return T3("Rareza", "Rarity", "Raridade");
        }
    }

    private void ActualizarCabecera(CampaignManager cm, int totalComprar, int totalVender, int[] conteoCategoria)
    {
        int tier = Mathf.Clamp(cm.sequitoMercaderesTier, 0, 3);
        txtRecursos.text = "<color=#e6b50f>" + T3("Oro", "Gold", "Ouro") + " " + ultimoOro + "</color>   <color=#b9c4d2>" + T3("Mat.", "Mat.", "Mat.") + " " + ultimosMateriales + "</color>";

        txtNivel.text = T3("Tamaño de tiendas", "Shop size", "Tamanho das lojas") + "  <color=#c9a86a>" + tier + "/3</color>";
        for (int i = 0; i < pips.Count; i++) { pips[i].color = i < tier ? InventarioVentana.ColorBronce : new Color(0.2f, 0.19f, 0.17f, 1f); }
        txtOferta.text = T3("Oferta por renovación: ", "Stock per refresh: ", "Oferta por renovação: ") + "<b>" + (6 + 3 * tier) + "</b> " + T3("ítems", "items", "itens");
        int pct = Mathf.RoundToInt(sequito.PorcentajeVenta() * 100f);
        txtVenta.text = T3("Venta: ", "Selling: ", "Venda: ") + "<color=#7fd6a8><b>" + pct + "%</b></color> " + T3("del valor", "of value", "do valor");

        bool puedeMejorar = tier < 3;
        btnMejorar.gameObject.SetActive(puedeMejorar);
        if (puedeMejorar)
        {
            int costo = sequito.CostoMejoraTiendas();
            bool alcanza = ultimosMateriales >= costo;
            btnMejorar.SetTexto(T3("Mejorar tiendas", "Upgrade shops", "Melhorar lojas") + "\n<size=90%>"
                + (alcanza ? "<color=#e6b50f>" : "<color=#e60f0f>") + costo + " " + T3("Materiales", "Materials", "Materiais") + "</color></size>");
            txtEfectoMejora.text = "+3 " + T3("ítems por renovación", "items per refresh", "itens por renovação") + "  ·  +10% " + T3("de venta", "selling", "de venda");
        }
        txtEfectoMejora.gameObject.SetActive(puedeMejorar);

        btnComprar.SetTexto(T3("Comprar", "Buy", "Comprar") + "  <size=80%>" + totalComprar + "</size>");
        btnVender.SetTexto(T3("Vender", "Sell", "Vender") + "  <size=80%>" + totalVender + "</size>");
        btnComprar.SetSeleccionado(!modoVender);
        btnVender.SetSeleccionado(modoVender);

        for (int i = 0; i < chips.Count; i++)
        {
            int tipo = tiposChip[i];
            chips[i].SetTexto(chips[i].Datos + " <size=80%>" + conteoCategoria[tipo] + "</size>");
            chips[i].SetSeleccionado(tipo == categoria);
        }

        btnOrden.SetTexto(T3("Orden: ", "Sort: ", "Ordem: ") + "<color=#c9a86a>" + NombreOrden(modoOrden) + "</color>");
        btnPagables.gameObject.SetActive(!modoVender);
        btnPagables.SetTexto(T3("Pagables", "Affordable", "Acessíveis") + "  " + (soloPagables ? "<color=#7fd6a8>[x]</color>" : "<color=#8c98a3>[ ]</color>"));
        btnPagables.SetSeleccionado(soloPagables);

        if (avisoTexto != null)
        {
            txtAyuda.text = "<color=#f07a7a>" + avisoTexto + "</color>";
            return;
        }

        txtAyuda.text = modoVender
            ? T3("Clic: vender el ítem por " + pct + "% de su valor. Los Épicos o superiores piden confirmación.",
                 "Click: sell the item for " + pct + "% of its value. Epic or better items ask for confirmation.",
                 "Clique: vender o item por " + pct + "% do valor. Itens Épicos ou superiores pedem confirmação.")
            : T3("Clic: comprar  ·  Clic derecho: fijar ítem (1).",
                 "Click: buy  ·  Right click: pin item (1).",
                 "Clique: comprar  ·  Clique direito: fixar item (1).");
    }

    private void PintarFilas(List<Entrada> entradas)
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
            bool pendiente = modoVender && ventaPendiente == e.item;
            bool fijado = !modoVender && sequito.EsItemPineado(e.item);
            fila.Llenar(e.item, e.texto, modoVender, e.precio, e.disponible, pendiente, fijado, sequito.Pin, Mathf.RoundToInt(sequito.PorcentajeVenta() * 100f));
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

        bool vacio = entradas.Count == 0;
        txtVacio.gameObject.SetActive(vacio);
        if (vacio)
        {
            txtVacio.text = modoVender
                ? T3("No tenés ítems para vender.", "You have no items to sell.", "Você não tem itens para vender.")
                : T3("No hay ítems para mostrar.", "No items to show.", "Não há itens para mostrar.");
        }
    }

    // ------------------------------------------------------------------ Acciones de fila

    public void AlHacerClic(MercaderesFila fila, bool derecho)
    {
        if (fila == null || fila.Item == null) { return; }
        Item item = fila.Item;

        if (modoVender)
        {
            if (derecho || sequito.PrecioVenta(item) <= 0) { return; }

            if (item.iRareza >= 3 && ventaPendiente != item)
            {
                ventaPendiente = item;
                ventaPendienteHasta = Time.unscaledTime + SegundosConfirmacion;
                Refrescar();
                return;
            }

            ventaPendiente = null;
            TooltipItems.Instance?.HideTooltip();
            sequito.IntentarVender(item);
            Refrescar();
            return;
        }

        if (derecho)
        {
            TooltipItems.Instance?.HideTooltip();
            sequito.IntentarPinearItem(item);
            return;
        }

        TooltipItems.Instance?.HideTooltip();
        if (equipo != null && !equipo.HayEspacioInventario())
        {
            avisoTexto = T3("Sin espacio en el inventario. Vendé o equipá algo antes de comprar.", "Inventory full. Sell or equip something before buying.", "Inventário cheio. Venda ou equipe algo antes de comprar.");
            avisoHasta = Time.unscaledTime + 3f;
            Refrescar();
            return;
        }

        if (sequito.IntentarComprar(item)) { Refrescar(); }
    }
}

// Quien recibe los clics de las filas de item (tienda de Mercaderes y Herreria).
public interface IFilaItemListener
{
    void AlHacerClic(MercaderesFila fila, bool derecho);
}

// Fila del mercader: icono con marco de rareza, nombre, tipo, estadisticas clave y precio.
public class MercaderesFila : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RectTransform Rect;
    public Item Item;

    private IFilaItemListener ventana;
    private btnItemInventario hover;
    private Image fondo;
    private Image franja;
    private Image icono;
    private Image pin;
    private Outline marcoIcono;
    private TextMeshProUGUI nombre;
    private TextMeshProUGUI tipo;
    private TextMeshProUGUI resumen;
    private TextMeshProUGUI precio;
    private TextMeshProUGUI detallePrecio;
    private static readonly Color ColorFilaNormal = new Color(0f, 0f, 0f, 0f);
    private static readonly Color ColorFilaSobre = new Color(0.79f, 0.66f, 0.42f, 0.12f);
    private static readonly Color ColorFilaResaltada = new Color(0.91f, 0.54f, 0.24f, 0.14f);
    private bool sobre;
    private bool interactuable;

    internal static MercaderesFila Crear(Transform padre, IFilaItemListener ventana, TMP_FontAsset fuente, TMP_SpriteAsset iconos, float ancho, float alto)
    {
        RectTransform rt = InventarioVentana.Rect("MercFila", padre, 0f, 0f, ancho, alto);
        MercaderesFila f = rt.gameObject.AddComponent<MercaderesFila>();
        f.Rect = rt;
        f.ventana = ventana;
        f.fondo = rt.gameObject.AddComponent<Image>();
        f.fondo.color = ColorFilaNormal;

        f.franja = Imagen("Franja", rt, 0f, 4f, 3f, alto - 8f, Color.white);
        Imagen("LineaInferior", rt, 6f, alto - 1f, ancho - 12f, 1f, new Color(0.49f, 0.4f, 0.25f, 0.4f));
        RectTransform marco = InventarioVentana.Rect("MarcoIcono", rt, 12f, 7f, 48f, 48f);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.color = new Color(0.03f, 0.03f, 0.035f, 1f);
        marcoImg.raycastTarget = false;
        f.marcoIcono = marco.gameObject.AddComponent<Outline>();
        f.marcoIcono.effectDistance = new Vector2(1.5f, -1.5f);
        f.marcoIcono.useGraphicAlpha = false;
        f.icono = Imagen("Icono", marco, 3f, 3f, 42f, 42f, Color.white);
        f.icono.preserveAspect = true;

        float anchoTexto = ancho - 72f - 150f;
        f.nombre = InventarioVentana.Texto("Nombre", rt, string.Empty, 16.5f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Bold, fuente, 72f, 3f, anchoTexto, 26f);
        f.nombre.overflowMode = TextOverflowModes.Ellipsis;
        f.tipo = InventarioVentana.Texto("Tipo", rt, string.Empty, 12f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuente, 72f, 27f, anchoTexto, 18f);
        f.resumen = InventarioVentana.Texto("Resumen", rt, string.Empty, 12.5f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuente, 72f, 43f, anchoTexto - 40f, 20f);
        f.resumen.overflowMode = TextOverflowModes.Ellipsis;
        if (iconos != null) { f.resumen.spriteAsset = iconos; }
        f.precio = InventarioVentana.Texto("Precio", rt, string.Empty, 20f, InventarioVentana.ColorBronce, TextAlignmentOptions.TopRight, FontStyles.Bold, fuente, ancho - 150f, 8f, 138f, 26f);
        f.detallePrecio = InventarioVentana.Texto("DetallePrecio", rt, string.Empty, 12f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopRight, FontStyles.Normal, fuente, ancho - 190f, 36f, 178f, 20f);
        f.pin = Imagen("Pin", rt, ancho - 30f, 4f, 22f, 22f, Color.white);
        f.pin.gameObject.SetActive(false);

        f.hover = rt.gameObject.AddComponent<btnItemInventario>();
        f.hover.imageMuestraItem = f.icono;
        f.hover.mostrarComparacionAlPasarMouse = true;
        return f;
    }

    private static Image Imagen(string nombre, Transform padre, float x, float y, float w, float h, Color color)
    {
        RectTransform rt = InventarioVentana.Rect(nombre, padre, x, y, w, h);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Fila con textos propios (Herreria): precio, detalle y, opcionalmente, tipo y resumen.
    internal void LlenarCon(Item item, ItemTooltipFormatter.TextoInventarioItem texto, string precioTexto, string detalleTexto, string tipoTexto, string resumenTexto, bool atenuado, bool resaltado)
    {
        Item = item;
        interactuable = !atenuado;
        hover.itemRepresentado = item;
        hover.scMenuPersonajes = MercaderesVentana.Campania != null ? MercaderesVentana.Campania.scMenuPersonajes : null;
        hover.cerrarAlEquipar = false;

        Color rareza = ItemTooltipFormatter.ObtenerColorBarraRareza(item.iRareza);
        franja.color = rareza;
        marcoIcono.effectColor = rareza;
        icono.sprite = item.imItem;
        icono.color = atenuado ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;

        string colorRareza = ItemTooltipFormatter.ColorRarezaHex(item.iRareza);
        nombre.text = "<color=" + colorRareza + ">" + texto.titulo + "</color>"
            + (string.IsNullOrEmpty(texto.epiteto) ? string.Empty : "  <size=82%><i><color=" + colorRareza + ">" + texto.epiteto + "</color></i></size>");
        tipo.text = tipoTexto ?? texto.meta;
        resumen.text = resumenTexto ?? texto.resumen;
        precio.text = precioTexto;
        detallePrecio.text = detalleTexto;
        pin.gameObject.SetActive(false);
        fondoResaltado = resaltado;
        sobre = false;
        Pintar();
    }

    private bool fondoResaltado;

    internal void Llenar(Item item, ItemTooltipFormatter.TextoInventarioItem texto, bool vender, int monto, bool disponible, bool pendiente, bool fijado, Sprite spritePin, int porcentajeVenta)
    {
        Item = item;
        interactuable = disponible || !vender;
        hover.itemRepresentado = item;
        hover.scMenuPersonajes = MercaderesVentana.Campania != null ? MercaderesVentana.Campania.scMenuPersonajes : null;
        hover.cerrarAlEquipar = false;

        Color rareza = ItemTooltipFormatter.ObtenerColorBarraRareza(item.iRareza);
        franja.color = rareza;
        marcoIcono.effectColor = rareza;
        icono.sprite = item.imItem;
        icono.color = vender && !disponible ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;

        string colorRareza = ItemTooltipFormatter.ColorRarezaHex(item.iRareza);
        nombre.text = "<color=" + colorRareza + ">" + texto.titulo + "</color>"
            + (string.IsNullOrEmpty(texto.epiteto) ? string.Empty : "  <size=82%><i><color=" + colorRareza + ">" + texto.epiteto + "</color></i></size>");
        tipo.text = texto.meta;
        resumen.text = texto.resumen;

        if (vender)
        {
            if (!disponible)
            {
                precio.text = "<color=#7d858c>—</color>";
                detallePrecio.text = "<color=#7d858c>" + T3("Sin valor", "No value", "Sem valor") + "</color>";
            }
            else if (pendiente)
            {
                precio.text = "<color=#e89a3c>+" + monto + "</color>";
                detallePrecio.text = "<color=#e89a3c>" + T3("¿Vender? Clic para confirmar", "Sell? Click to confirm", "Vender? Clique para confirmar") + "</color>";
            }
            else
            {
                precio.text = "<color=#7fd6a8>+" + monto + "</color>";
                detallePrecio.text = porcentajeVenta + "% " + T3("de", "of", "de") + " " + item.iPrecio;
            }
        }
        else
        {
            precio.text = "<color=" + (disponible ? "#e6b50f" : "#e60f0f") + ">" + monto + "</color>";
            detallePrecio.text = disponible ? T3("de oro", "gold", "de ouro") : "<color=#e60f0f>" + T3("Oro insuficiente", "Not enough gold", "Ouro insuficiente") + "</color>";
        }

        fondoResaltado = false;
        pin.sprite = spritePin;
        pin.gameObject.SetActive(fijado && spritePin != null);
        sobre = false;
        Pintar();
    }

    private static string T3(string es, string en, string pt)
    {
        int i = CatalogoModificadoresArma.IdiomaActual();
        return i == 1 ? en : i == 2 ? pt : es;
    }

    private void Pintar()
    {
        fondo.color = sobre ? ColorFilaSobre : (fondoResaltado ? ColorFilaResaltada : ColorFilaNormal);
    }

    private void OnDisable()
    {
        if (sobre)
        {
            sobre = false;
            TooltipItems.Instance?.HideTooltip();
        }
    }

    public void OnPointerEnter(PointerEventData e)
    {
        sobre = true;
        Pintar();
        if (hover != null && hover.itemRepresentado != null) { hover.HoverItem(1); }
    }

    public void OnPointerExit(PointerEventData e)
    {
        sobre = false;
        Pintar();
        if (hover != null) { hover.HoverItem(0); }
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Middle) { return; }
        sobre = false;
        ventana.AlHacerClic(this, e.button == PointerEventData.InputButton.Right);
    }
}
