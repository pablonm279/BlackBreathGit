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
    private const float AltoFila = 74f;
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
    private TextMeshProUGUI txtVacio;
    private TextMeshProUGUI txtAyuda;
    private SequitoPanelVisual.Mejora mejora;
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

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int i = Idioma();
        return i == 1 ? TextosEquipoZh.Z(en, zh) : i == 2 ? pt : es;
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

        // Los objetos viejos de la tienda quedan apagados; el encabezado comun (nombre y separador) se conserva.
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform hijo = panel.GetChild(i);
            if (!hijo.name.StartsWith("Seq")) { hijo.gameObject.SetActive(false); }
        }

        float W = !LibroUI.TutorialClasico && panel.GetComponentInParent<MenuSequitos>(true) ? 880 : SequitoPanelVisual.TamanioPanel.x;
        float M = 30;
        float ancho = W - M * 2;
        anchoFila = ancho - AnchoBarra - 6f;

        txtRecursos = SequitoPanelVisual.Texto(panel, "MercRecursos", "", M + 12, 142, ancho - 24, 29, 17,
            SequitoPanelVisual.Marfil, TextAlignmentOptions.Center);
        if(W>800)txtRecursos.gameObject.SetActive(false);
        mejora = new SequitoPanelVisual.Mejora(panel, "MercMejorar", BitacoraTextos.T("Tamaño de tiendas", "Shop size",
            "Tamanho das lojas", "店铺规模"), SelloSequito.Tinta(3), sequito.MejorarTiendas);

        // Pestanas Comprar / Vender
        float anchoTab = ancho*.5f-4;
        float centro = W * 0.5f;
        btnComprar = InventarioBoton.Crear("MercTabComprar", panel, string.Empty, centro - anchoTab - 4f, SequitoPanelVisual.Inicio, anchoTab, 40f, 17f, fuenteTitulo, () => CambiarModo(false));
        btnVender = InventarioBoton.Crear("MercTabVender", panel, string.Empty, centro + 4f, SequitoPanelVisual.Inicio, anchoTab, 40f, 17f, fuenteTitulo, () => CambiarModo(true));
        btnComprar.ModoPestania(InventarioVentana.ColorBronce);
        btnVender.ModoPestania(InventarioVentana.ColorBronce);
        SequitoPanelVisual.AplicarArteBoton(btnComprar.GetComponent<Image>());
        SequitoPanelVisual.AplicarArteBoton(btnVender.GetComponent<Image>());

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
            InventarioBoton b = InventarioBoton.Crear("MercChip" + tipo, panel, nombres[i], M + anchoChip * i, 221f, anchoChip - 2f, 25f, 16f, fuenteTexto, () => { categoria = tipo; volverArriba = true; Refrescar(); });
            b.Datos = nombres[i];
            b.ModoTexto();
            b.AutoAjustar(12f);
            chips.Add(b);
        }

        // Herramientas
        busqueda = CrearBusqueda(panel, M, 250f, 202f, 28f);
        btnOrden = InventarioBoton.Crear("MercOrden", panel, string.Empty, M + 212f, 250f, 130f, 28f, 16f, fuenteTexto, () => { modoOrden = (modoOrden + 1) % 4; Refrescar(); });
        btnPagables = InventarioBoton.Crear("MercPagables", panel, string.Empty, M + 352f, 250f, ancho - 352f, 28f, 16f, fuenteTexto, () => { soloPagables = !soloPagables; volverArriba = true; Refrescar(); });
        btnOrden.ModoTexto();
        btnPagables.ModoTexto();
        btnOrden.AutoAjustar(11f);
        btnPagables.AutoAjustar(11f);

        // Lista
        float yLista = 284f;
        float altoLista = SequitoPanelVisual.PieMejora - yLista - 40f;
        GameObject vpGo = new GameObject("MercViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport = (RectTransform)vpGo.transform;
        viewport.SetParent(panel, false);
        InventarioVentana.Anclar(viewport, M, yLista, anchoFila, altoLista);
        vpGo.GetComponent<Image>().color = new Color(0.025f, 0.021f, 0.018f, 0.53f);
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

        txtAyuda = SequitoPanelVisual.Texto(panel, "MercAyuda", "", M, SequitoPanelVisual.PieMejora - 38, ancho,
            36, 17, SequitoPanelVisual.Suave, TextAlignmentOptions.Center);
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
        input.onValueChanged.AddListener(v => { textoBusqueda = v ?? string.Empty; volverArriba = true; Refrescar(); });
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
        if (!cacheTextos.TryGetValue(id, out t) || t.mejora != item.nivelMejora)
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
        txtRecursos.text = SequitoPanelVisual.Recursos(ultimoOro, ultimosMateriales);
        int pct = Mathf.RoundToInt(sequito.PorcentajeVenta() * 100f);
        int stock = 6 + tier * 3;
        string detalle = BitacoraTextos.T($"Oferta por renovación · {stock} objetos\nVentas · {pct}% del valor",
            $"Stock per refresh · {stock} items\nSelling · {pct}% of value",
            $"Oferta por renovação · {stock} itens\nVendas · {pct}% do valor", $"每次补货 · {stock}件物品\n出售 · 价值的{pct}%");
        if (tier < 3)
            detalle += BitacoraTextos.T($"\nPróximo nivel · {stock + 3} objetos y {pct + 10}%",
                $"\nNext tier · {stock + 3} items and {pct + 10}%", $"\nPróximo nível · {stock + 3} itens e {pct + 10}%",
                $"\n下一级 · {stock + 3}件物品，{pct + 10}%");
        mejora.Actualizar(tier, 3, sequito.CostoMejoraTiendas(), ultimosMateriales, detalle,
            cm.MejoraSequitoEncargada(CampaignManager.MejoraMercaderes));

        btnComprar.SetTexto(T3("Comprar", "Buy", "Comprar") + "  <size=90%>" + totalComprar + "</size>");
        btnVender.SetTexto(T3("Vender", "Sell", "Vender") + "  <size=90%>" + totalVender + "</size>");
        btnComprar.SetSeleccionado(!modoVender);
        btnVender.SetSeleccionado(modoVender);

        for (int i = 0; i < chips.Count; i++)
        {
            int tipo = tiposChip[i];
            chips[i].SetTexto(chips[i].Datos + " <size=90%>" + conteoCategoria[tipo] + "</size>");
            chips[i].SetSeleccionado(tipo == categoria);
        }

        btnOrden.SetTexto("<color=#c9a86a>" + NombreOrden(modoOrden) + "</color>");
        btnPagables.gameObject.SetActive(!modoVender);
        btnPagables.SetTexto(T3("Pagables", "Affordable", "Acessíveis") + "  " + (soloPagables ? "<color=#7fd6a8>[x]</color>" : "<color=#8c98a3>[ ]</color>"));
        btnPagables.SetSeleccionado(soloPagables);

        if (avisoTexto != null)
        {
            txtAyuda.text = "<color=#f07a7a>" + avisoTexto + "</color>";
            return;
        }

        txtAyuda.text = modoVender
            ? T3("Venta al " + pct + "%   ·   Confirmá los épicos o superiores",
                 "Sell for " + pct + "%   ·   Confirm Epic items and above",
                 "Venda por " + pct + "%   ·   Confirme épicos ou superiores",
                 "点击：以价值的 " + pct + "% 出售物品。史诗及以上的物品需要确认。")
            : T3("Clic: comprar   ·   Clic derecho: reservar un objeto",
                 "Click: buy   ·   Right-click: reserve one item",
                 "Clique: comprar   ·   Botão direito: reservar um item", "点击购买   ·   右键保留一件物品");
    }

    private void PintarFilas(List<Entrada> entradas)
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
                : (soloPagables
                    ? T3("Sin coincidencias. Desactivá «Pagables» para ver todos los precios.", "No matches. Turn off Affordable to see all prices.", "Sem resultados. Desative Acessíveis para ver todos os preços.", "无匹配物品。关闭价格筛选可查看全部价格。")
                    : T3("No hay ítems para mostrar.", "No items to show.", "Não há itens para mostrar."));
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

            if (item.iRareza >= 3 && (ventaPendiente != item || Time.unscaledTime > ventaPendienteHasta))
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

        int costo = Campania.ObtenerCostoCompraConPresagios(item.iPrecio);
        if (Campania.GetOroActuales() < costo)
        {
            avisoTexto = MercaderesFila.FaltaOro(costo, Campania.GetOroActuales());
            avisoHasta = Time.unscaledTime + 3f;
        }
        else sequito.IntentarComprar(item);
        Refrescar();
    }
}

// Quien recibe los clics de las filas de item (tienda de Mercaderes y Herreria).
public interface IFilaItemListener
{
    void AlHacerClic(MercaderesFila fila, bool derecho);
}

// Fila del mercader: icono con marco de rareza, nombre y precio.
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
    private TextMeshProUGUI nombre;
    private TextMeshProUGUI categoriaItem;
    private TextMeshProUGUI precio;
    private TextMeshProUGUI detallePrecio;
    private static readonly Color ColorFilaNormal = new Color(0f, 0f, 0f, 0f);
    private static readonly Color ColorFilaSobre = new Color(0.79f, 0.66f, 0.42f, 0.12f);
    private static readonly Color ColorFilaResaltada = new Color(0.91f, 0.54f, 0.24f, 0.14f);
    private bool sobre;
    private bool interactuable;

    internal static MercaderesFila Crear(Transform padre, IFilaItemListener ventana, TMP_FontAsset fuente, float ancho, float alto)
    {
        RectTransform rt = InventarioVentana.Rect("MercFila", padre, 0f, 0f, ancho, alto);
        MercaderesFila f = rt.gameObject.AddComponent<MercaderesFila>();
        f.Rect = rt;
        f.ventana = ventana;
        f.fondo = rt.gameObject.AddComponent<Image>();
        f.fondo.color = ColorFilaNormal;

        float altoCuna = Mathf.Round((alto - 8f) * 0.62f);
        f.franja = Imagen("Franja", rt, 3f, Mathf.Round((alto - altoCuna) * 0.5f), 6f, altoCuna, Color.white);
        f.franja.sprite = InventarioVentana.SpriteCunaRareza();
        Imagen("LineaInferior", rt, 6f, alto - 1f, ancho - 12f, 1f, new Color(0.49f, 0.4f, 0.25f, 0.4f));
        RectTransform marco = InventarioVentana.Rect("MarcoIcono", rt, 14f, 7f, 60f, 60f);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.color = new Color(0.03f, 0.03f, 0.035f, 1f);
        marcoImg.raycastTarget = false;
        f.icono = Imagen("Icono", marco, 0f, 0f, 60f, 60f, Color.white);
        f.icono.preserveAspect = true;

        // Reservar el ancho del detalle de precio, incluida la confirmacion de venta.
        f.nombre = InventarioVentana.Texto("Nombre", rt, string.Empty, 21f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, fuente, 84f, 2f, ancho - 84f - 164f, alto - 30f);
        f.categoriaItem = InventarioVentana.Texto("TipoRareza", rt, string.Empty, 18f, InventarioVentana.ColorApagado, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, fuente, 84f, alto - 33f, ancho - 84f - 164f, 30f);
        f.categoriaItem.textWrappingMode = TextWrappingModes.NoWrap;
        f.categoriaItem.enableAutoSizing = true;
        f.categoriaItem.fontSizeMin = 14f;
        f.categoriaItem.fontSizeMax = 18f;
        f.categoriaItem.overflowMode = TextOverflowModes.Ellipsis;
        f.categoriaItem.raycastTarget = false;
        f.nombre.textWrappingMode = TextWrappingModes.Normal;
        f.precio = InventarioVentana.Texto("Precio", rt, string.Empty, 20f, InventarioVentana.ColorBronce, TextAlignmentOptions.TopRight, FontStyles.Bold, fuente, ancho - 154f, 9f, 142f, 30f);
        f.detallePrecio = InventarioVentana.Texto("DetallePrecio", rt, string.Empty, 16f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopRight, FontStyles.Normal, fuente, ancho - 164f, 39f, 152f, 29f);
        f.pin = Imagen("Pin", rt, 55f, 3f, 22f, 22f, Color.white);
        foreach (var t in new[] { f.nombre, f.precio, f.detallePrecio })
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Max(11, t.fontSize - 4);
            t.overflowMode = TextOverflowModes.Ellipsis;
        }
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

    // Fila con textos propios (Herreria): precio, detalle y vista previa en el tooltip.
    internal void LlenarCon(Item item, ItemTooltipFormatter.TextoInventarioItem texto, string precioTexto, string detalleTexto, string vistaPreviaMejora, bool atenuado, bool resaltado, string origen = null)
    {
        Item = item;
        interactuable = !atenuado;
        hover.itemRepresentado = item;
        hover.scMenuPersonajes = MercaderesVentana.Campania != null ? MercaderesVentana.Campania.scMenuPersonajes : null;
        hover.cerrarAlEquipar = false;

        Color rareza = ItemTooltipFormatter.ObtenerColorBarraRareza(item.iRareza);
        franja.color = rareza;
        icono.sprite = item.IconoVisible;
        icono.color = atenuado ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;

        nombre.text = texto.NombreFila;
        categoriaItem.text = string.IsNullOrEmpty(origen) ? texto.meta : origen + "   ·   " + texto.meta;
        hover.detalleAdicionalTooltip = vistaPreviaMejora;
        precio.text = precioTexto;
        detallePrecio.text = detalleTexto;
        pin.gameObject.SetActive(false);
        fondoResaltado = resaltado;
        sobre = false;
        Pintar();
    }

    internal static string FaltaOro(int costo, int oro)
    {
        int falta = Mathf.Max(0, costo - oro);
        return "<color=#F29A80>" + T3($"Faltan {falta} de oro", $"Need {falta} more gold",
            $"Faltam {falta} de ouro", $"还差 {falta} 金币") + "</color>";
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
        icono.sprite = item.IconoVisible;
        icono.color = vender && !disponible ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;

        nombre.text = texto.NombreFila;
        categoriaItem.text = texto.meta;
        if (fijado) categoriaItem.text = T3("Reservado", "Reserved", "Reservado", "已保留") + "   ·   " + texto.meta;
        hover.detalleAdicionalTooltip = null;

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
                detallePrecio.text = "<color=#e89a3c>" + T3("Confirmar venta", "Confirm sale", "Confirmar venda", "确认出售") + "</color>";
            }
            else
            {
                precio.text = "<color=#7fd6a8>+" + monto + " " + T3("oro", "gold", "ouro", "金币") + "</color>";
                detallePrecio.text = TextosEquipoZh.EsChino ? item.iPrecio + " 的 " + porcentajeVenta + "%" : porcentajeVenta + "% " + T3("de", "of", "de") + " " + item.iPrecio;
            }
        }
        else
        {
            precio.text = SequitoPanelVisual.Precio(monto, disponible);
            detallePrecio.text = disponible
                ? T3("Comprar", "Buy", "Comprar", "购买")
                : FaltaOro(monto, MercaderesVentana.Campania.GetOroActuales());
        }

        fondoResaltado = false;
        pin.sprite = spritePin;
        pin.gameObject.SetActive(fijado && spritePin != null);
        sobre = false;
        Pintar();
    }

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int i = CatalogoModificadoresArma.IdiomaActual();
        return i == 1 ? TextosEquipoZh.Z(en, zh) : i == 2 ? pt : es;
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
        SonidoInterfaz.Pedir("Roce");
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
        SonidoInterfaz.Pedir("Pulso");
        ventana.AlHacerClic(this, e.button == PointerEventData.InputButton.Right);
    }
}
