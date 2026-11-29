using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ventana de inventario: lista de todos los items con pestanas por tipo, busqueda, orden y filtro de equipables.
// Se construye por completo en tiempo de ejecucion sobre el objeto "ContInventario" de Equipo (sin tocar escenas ni prefabs).
// Equipar y comparar reutilizan btnItemInventario: el mouse encima muestra el tooltip comparado con lo equipado y el clic equipa.
public class InventarioVentana : MonoBehaviour
{
    private const float Ancho = 600f;
    private const float Alto = 656f;
    private const float Margen = 30f;
    private const float AltoFila = 62f;
    private const float SeparacionFila = 4f;
    private const float AnchoBarra = 8f;
    private const float YPestanias = 107f;
    private const float YHerramientas = 153f;
    private const float YLista = 195f;
    private const float AltoPie = 115f;

    internal static readonly Color ColorBronce = new Color(0.79f, 0.66f, 0.42f, 1f);
    internal static readonly Color ColorBronceApagado = new Color(0.49f, 0.40f, 0.25f, 1f);
    internal static readonly Color ColorTexto = new Color(0.88f, 0.86f, 0.82f, 1f);
    internal static readonly Color ColorApagado = new Color(0.56f, 0.58f, 0.61f, 1f);
    internal static readonly Color ColorFondoControl = new Color(0.075f, 0.07f, 0.066f, 0.96f);
    internal static readonly Color ColorFondoFila = new Color(0.085f, 0.08f, 0.075f, 0.95f);
    internal static readonly Color ColorFondoFilaSobre = new Color(0.17f, 0.15f, 0.11f, 0.98f);
    internal static readonly Color ColorRechazo = new Color(0.94f, 0.48f, 0.48f, 1f);

    private sealed class Entrada
    {
        public Item item;
        public int cantidad = 1;
        public bool equipable;
        public string motivo;
        public ItemTooltipFormatter.TextoInventarioItem texto;
        public int orden;
    }

    private Equipo equipo;
    private bool construida;

    private RectTransform viewport;
    private RectTransform contenido;
    private ScrollRect scroll;
    private TextMeshProUGUI txtResumen;
    private TextMeshProUGUI txtVacio;
    private TMP_InputField busqueda;
    private readonly List<InventarioBoton> pestanias = new List<InventarioBoton>();
    private readonly int[] tiposPestania = { 5, 1, 2, 3, 4 };
    private InventarioBoton btnOrden;
    private InventarioBoton btnEquipables;
    private GameObject selectorSlot;
    private InventarioBoton btnSlot1;
    private InventarioBoton btnSlot2;
    private TextMeshProUGUI txtSlot;
    private readonly List<InventarioFila> filas = new List<InventarioFila>();
    private readonly Dictionary<int, ItemTooltipFormatter.TextoInventarioItem> cacheTextos = new Dictionary<int, ItemTooltipFormatter.TextoInventarioItem>();
    private int idiomaCache = -1;

    private TMP_FontAsset fuenteTitulo;
    private TMP_FontAsset fuenteTexto;
    private TMP_SpriteAsset iconos;

    private static int pestaniaActual = 5;
    private static int modoOrden;
    private static bool soloEquipables;
    private string textoBusqueda = string.Empty;
    private float anchoFila;

    public void Configurar(Equipo e)
    {
        equipo = e;
    }

    // ------------------------------------------------------------------ Apertura

    public void Mostrar(int tipo)
    {
        if (!construida) { Construir(); }

        int nueva = tipo >= 1 && tipo <= 5 ? tipo : 5;
        // Al refrescar por haber equipado algo la lista conserva su posicion; solo vuelve arriba al abrir o al cambiar de pestana.
        bool volverArriba = !gameObject.activeSelf || nueva != pestaniaActual;
        pestaniaActual = nueva;
        if (!gameObject.activeSelf) { gameObject.SetActive(true); }
        transform.SetAsLastSibling();
        if (scroll != null && volverArriba) { scroll.verticalNormalizedPosition = 1f; }
        Refrescar();
        PosicionarAlLadoDelPanel();
    }

    // La ventana se abre pegada al borde derecho del panel de personajes (no encima), centrada con el.
    private void PosicionarAlLadoDelPanel()
    {
        Transform padre = equipo != null ? equipo.transform.parent : null;
        RectTransform panel = padre != null ? padre.Find("ImageFondo") as RectTransform : null;
        if (panel == null && padre != null) { panel = padre as RectTransform; }
        if (panel == null) { return; }

        RectTransform yo = (RectTransform)transform;
        Vector3[] pc = new Vector3[4];
        Vector3[] mc = new Vector3[4];
        panel.GetWorldCorners(pc);
        yo.GetWorldCorners(mc);

        float ancho = mc[2].x - mc[0].x;
        float separacion = 6f * yo.lossyScale.x;
        float izquierda = pc[2].x + separacion;
        if (izquierda + ancho > Screen.width) { izquierda = Screen.width - ancho; }

        float centroPanelY = (pc[0].y + pc[2].y) * 0.5f;
        float centroPropioY = (mc[0].y + mc[2].y) * 0.5f;
        yo.position += new Vector3(izquierda - mc[0].x, centroPanelY - centroPropioY, 0f);
    }

    private void OnDisable()
    {
        TooltipItems.Instance?.HideTooltip();
        LiberarTeclado();
    }

    // Mientras se escribe en la busqueda las teclas rapidas del juego (por ejemplo "C") no deben dispararse.
    private bool tecladoCapturado;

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

    private static int Idioma() { return CatalogoModificadoresArma.IdiomaActual(); }

    private static string T3(string es, string en, string pt)
    {
        int i = Idioma();
        return i == 1 ? en : i == 2 ? pt : es;
    }

    private void Construir()
    {
        construida = true;

        fuenteTitulo = equipo != null && equipo.FuenteTitulo != null ? equipo.FuenteTitulo : TMP_Settings.defaultFontAsset;
        TooltipItems tt = TooltipItems.Instance;
        fuenteTexto = tt != null && tt.tooltipText != null ? tt.tooltipText.font : TMP_Settings.defaultFontAsset;
        iconos = Resources.Load<TMP_SpriteAsset>("Imagenes/RecursosSprites/IconosTextoCombate/ICONOS_COMBATE");
        TextoIconosCombate.NormalizarSpriteAsset(iconos);

        // El contenedor viejo (grilla, titulo, boton de salir) queda apagado y esta ventana ocupa su lugar.
        RectTransform raiz = (RectTransform)transform;
        for (int i = 0; i < raiz.childCount; i++) { raiz.GetChild(i).gameObject.SetActive(false); }
        Image fondoViejo = GetComponent<Image>();
        if (fondoViejo != null) { fondoViejo.enabled = false; }
        raiz.sizeDelta = new Vector2(Ancho, Alto);

        // Canvas propio: la ventana se dibuja por encima de los textos del menu de personajes.
        Canvas canvasPropio = GetComponent<Canvas>();
        if (canvasPropio == null) { canvasPropio = gameObject.AddComponent<Canvas>(); }
        canvasPropio.overrideSorting = true;
        canvasPropio.sortingOrder = 10;
        if (GetComponent<GraphicRaycaster>() == null) { gameObject.AddComponent<GraphicRaycaster>(); }

        Sprite arteMarco = Resources.Load<Sprite>("panelmenu");
        RectTransform relleno = Rect("Relleno", raiz, 0f, 0f, Ancho, Alto);
        Estirar(relleno);
        Image rellenoImg = relleno.gameObject.AddComponent<Image>();
        rellenoImg.color = arteMarco != null ? Color.clear : new Color(0.02f, 0.02f, 0.025f, 1f);
        rellenoImg.raycastTarget = true;
        RectTransform marco = Rect("Marco", raiz, 0f, 0f, Ancho, Alto);
        Estirar(marco);
        // El sprite incluye espacio transparente a ambos lados del marco.
        marco.offsetMin = new Vector2(-64f, 0f);
        marco.offsetMax = new Vector2(64f, 0f);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.sprite = arteMarco;
        marcoImg.enabled = arteMarco != null;
        marcoImg.color = Color.white;
        marcoImg.raycastTarget = false;

        Texto("Titulo", raiz, T3("INVENTARIO", "INVENTORY", "INVENTÁRIO"), 27f, ColorBronce, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTitulo, Margen, 65f, Ancho - Margen * 2f, 33f);
        txtResumen = Texto("Resumen", raiz, string.Empty, 15f, ColorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTexto, Margen, Alto - 101f, Ancho - Margen * 2f, 22f);
        InventarioBoton cerrar = Boton("Cerrar", raiz, "×", Ancho - 84f, 66f, 30f, 28f, 21f, () => equipo.CerrarInventario());
        cerrar.ModoTexto();

        // Pestanas
        string[] nombres =
        {
            T3("Todo", "All", "Tudo"), T3("Armas", "Weapons", "Armas"), T3("Armaduras", "Armor", "Armaduras"),
            T3("Accesorios", "Accessories", "Acessórios"), T3("Consumibles", "Consumables", "Consumíveis")
        };
        float anchoPestania = (Ancho - Margen * 2f) / tiposPestania.Length;
        for (int i = 0; i < tiposPestania.Length; i++)
        {
            int tipo = tiposPestania[i];
            InventarioBoton b = InventarioBoton.Crear("Pestania" + tipo, raiz, nombres[i], Margen + anchoPestania * i, YPestanias, anchoPestania - 4f, 34f, 13.5f, fuenteTitulo, () => CambiarPestania(tipo));
            b.Datos = nombres[i];
            b.ModoPestania(ColorBronce);
            b.AutoAjustar(10f); // "ACCESSORIES" / "CONSUMABLES" son largos en ingles
            pestanias.Add(b);
        }

        // Herramientas: busqueda, orden, solo equipables, slot que se reemplaza
        busqueda = CrearBusqueda(raiz, Margen + 4f, YHerramientas, 154f, 32f);
        btnOrden = Boton("Orden", raiz, string.Empty, Margen + 166f, YHerramientas, 122f, 32f, 14f, CambiarOrden);
        btnEquipables = Boton("Equipables", raiz, string.Empty, Margen + 292f, YHerramientas, 142f, 32f, 14f, () => { soloEquipables = !soloEquipables; Refrescar(); });
        btnOrden.ModoTexto();
        btnEquipables.ModoTexto();
        btnOrden.AutoAjustar(11f);
        btnEquipables.AutoAjustar(11f);

        selectorSlot = new GameObject("SelectorSlot", typeof(RectTransform));
        RectTransform selRect = (RectTransform)selectorSlot.transform;
        selRect.SetParent(raiz, false);
        Anclar(selRect, Margen + 442f, YHerramientas, 98f, 32f);
        txtSlot = Texto("TxtSlot", selRect, T3("Slot:", "Slot:", "Slot:"), 13f, ColorApagado, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, fuenteTexto, 0f, 0f, 36f, 32f);
        btnSlot1 = Boton("Slot1", selRect, "1", 38f, 2f, 28f, 28f, 14f, () => ElegirSlot(1));
        btnSlot2 = Boton("Slot2", selRect, "2", 70f, 2f, 28f, 28f, 14f, () => ElegirSlot(2));
        btnSlot1.ModoTexto();
        btnSlot2.ModoTexto();

        // Lista con scroll
        float altoLista = Alto - YLista - AltoPie - 6f;
        float margenLista = Margen + 8f;
        anchoFila = Ancho - margenLista * 2f - AnchoBarra - 6f;
        GameObject vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        viewport = (RectTransform)vpGo.transform;
        viewport.SetParent(raiz, false);
        Anclar(viewport, margenLista, YLista, anchoFila, altoLista);
        Image vpImg = vpGo.GetComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);

        GameObject contGo = new GameObject("Contenido", typeof(RectTransform));
        contenido = (RectTransform)contGo.transform;
        contenido.SetParent(viewport, false);
        contenido.anchorMin = new Vector2(0f, 1f); contenido.anchorMax = new Vector2(1f, 1f); contenido.pivot = new Vector2(0.5f, 1f);
        contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = new Vector2(0f, 100f);

        GameObject sbGo = new GameObject("Barra", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        RectTransform sbRect = (RectTransform)sbGo.transform;
        sbRect.SetParent(raiz, false);
        Anclar(sbRect, margenLista + anchoFila + 4f, YLista, AnchoBarra, altoLista);
        sbGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        GameObject asa = new GameObject("Asa", typeof(RectTransform), typeof(Image));
        RectTransform asaRect = (RectTransform)asa.transform;
        asaRect.SetParent(sbRect, false);
        asaRect.anchorMin = Vector2.zero; asaRect.anchorMax = Vector2.one; asaRect.offsetMin = Vector2.zero; asaRect.offsetMax = Vector2.zero;
        Image asaImg = asa.GetComponent<Image>();
        asaImg.color = ColorBronceApagado;
        Scrollbar barra = sbGo.GetComponent<Scrollbar>();
        barra.handleRect = asaRect;
        barra.targetGraphic = asaImg;
        barra.direction = Scrollbar.Direction.BottomToTop;

        scroll = raiz.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = contenido;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = barra;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        txtVacio = Texto("Vacio", viewport, string.Empty, 17f, ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, 0f, 60f, anchoFila, 40f);

        // Pie
        Texto("Ayuda", raiz,
            T3("Clic: equipar   ·   Mouse encima: comparar",
               "Click: equip   ·   Hover: compare",
               "Clique: equipar   ·   Mouse em cima: comparar"),
            13f, ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, Margen, Alto - 75f, Ancho - Margen * 2f, 22f);
    }

    private TMP_InputField CrearBusqueda(Transform padre, float x, float y, float w, float h)
    {
        GameObject go = new GameObject("Busqueda", typeof(RectTransform), typeof(Image));
        go.SetActive(false);
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        Anclar(rt, x, y, w, h);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
        RectTransform lineaCampo = Rect("Linea", rt, 0f, h - 1f, w, 1f);
        Image lineaCampoImg = lineaCampo.gameObject.AddComponent<Image>();
        lineaCampoImg.color = ColorBronceApagado;
        lineaCampoImg.raycastTarget = false;

        GameObject areaGo = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D));
        RectTransform area = (RectTransform)areaGo.transform;
        area.SetParent(rt, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(4f, 2f); area.offsetMax = new Vector2(-4f, -2f);

        TextMeshProUGUI texto = Texto("Texto", area, string.Empty, 15f, ColorTexto, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, fuenteTexto, 0f, 0f, 10f, 10f);
        Estirar(texto.rectTransform);
        texto.overflowMode = TextOverflowModes.Overflow;
        TextMeshProUGUI ph = Texto("Placeholder", area, T3("Buscar…", "Search…", "Buscar…"), 15f, ColorApagado, TextAlignmentOptions.MidlineLeft, FontStyles.Italic, fuenteTexto, 0f, 0f, 10f, 10f);
        Estirar(ph.rectTransform);

        TMP_InputField input = go.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = texto;
        input.placeholder = ph;
        input.fontAsset = fuenteTexto;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.pointSize = 15f;
        input.caretColor = ColorBronce;
        input.selectionColor = new Color(0.79f, 0.66f, 0.42f, 0.35f);
        input.onValueChanged.AddListener(valor => { textoBusqueda = valor ?? string.Empty; Refrescar(); });
        input.onSelect.AddListener(_ => CapturarTeclado());
        input.onDeselect.AddListener(_ => LiberarTeclado());
        input.onEndEdit.AddListener(_ => LiberarTeclado());
        go.SetActive(true);
        return input;
    }

    // ------------------------------------------------------------------ Estado y acciones

    private void CambiarPestania(int tipo)
    {
        pestaniaActual = tipo;
        if (equipo != null) { equipo.EstablecerTipoInventario(tipo); }
        if (scroll != null) { scroll.verticalNormalizedPosition = 1f; }
        TooltipItems.Instance?.HideTooltip();
        Refrescar();
    }

    private void CambiarOrden()
    {
        modoOrden = (modoOrden + 1) % 4;
        Refrescar();
    }

    private void ElegirSlot(int slot)
    {
        if (equipo == null) { return; }
        if (pestaniaActual == 4) { equipo.consumibleACambiar = slot; }
        else { equipo.accesorioACambiar = slot; }
        TooltipItems.Instance?.HideTooltip();
        Refrescar();
    }

    internal void AlHacerClic(InventarioFila fila)
    {
        if (fila == null || fila.Boton == null || !fila.Equipable) { return; }
        fila.Boton.cerrarAlEquipar = false;
        fila.Boton.ClickearItem();
    }

    // ------------------------------------------------------------------ Datos

    private static string NombreOrden()
    {
        switch (modoOrden)
        {
            case 1: return T3("Tipo", "Type", "Tipo");
            case 2: return T3("Nombre", "Name", "Nome");
            case 3: return T3("Precio", "Price", "Preço");
            default: return T3("Rareza", "Rarity", "Raridade");
        }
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

    // Misma regla que usa MenuPersonajes para permitir equipar, mas el motivo para mostrarlo.
    private static bool EsEquipable(Item item, Personaje p, out string motivo)
    {
        motivo = string.Empty;
        if (p == null) { return true; }

        if (!item.PuedeUsarClase(p.IDClase))
        {
            List<string> clases = new List<string>();
            if (item.IDClasesQuePuedenUsarEsteItem != null)
            {
                foreach (int id in item.IDClasesQuePuedenUsarEsteItem)
                {
                    if (id < 1 || id > 6) { continue; }
                    string nombre = Equipo.ObtenerTextoClase(id);
                    clases.Add(TRADU.i != null ? TRADU.i.Traducir(nombre) : nombre);
                }
            }

            motivo = T3("Solo ", "Only ", "Só ") + string.Join(", ", clases.ToArray());
            return false;
        }

        int fue = 0, agi = 0, poder = 0;
        if (item is Arma a) { fue = a.requisitoFue; agi = a.requisitoAgi; poder = a.requisitoPoder; }
        else if (item is Armadura r) { fue = r.requisitoFue; agi = r.requisitoAgi; poder = r.requisitoPoder; }
        else if (item is Accesorio c) { fue = c.requisitoFue; agi = c.requisitoAgi; poder = c.requisitoPoder; }

        List<string> faltan = new List<string>();
        if (fue > p.iFuerza) { faltan.Add(T3("Fuerza ", "Strength ", "Força ") + fue); }
        if (agi > p.iAgi) { faltan.Add(T3("Agilidad ", "Agility ", "Agilidade ") + agi); }
        if (poder > p.iPoder) { faltan.Add(T3("Poder ", "Power ", "Poder ") + poder); }
        if (faltan.Count > 0)
        {
            motivo = T3("Requiere ", "Requires ", "Requer ") + string.Join(", ", faltan.ToArray());
            return false;
        }

        return true;
    }

    // "Sugerido: Ana, Luis": companeros (distintos del elegido) que pueden usar el arma o armadura y la mejoran respecto de lo que llevan.
    // Heuristica simple de poder: rareza, luego nivel de mejora y luego precio.
    private static string SugerirPersonajes(Item item, MenuPersonajes menu)
    {
        if (menu == null || menu.listaPersonajes == null || !(item is Arma || item is Armadura)) { return string.Empty; }

        List<string> nombres = new List<string>();
        foreach (Personaje p in menu.listaPersonajes)
        {
            if (p == null || p == menu.pSel) { continue; }
            string motivo;
            if (!EsEquipable(item, p, out motivo)) { continue; }

            Item puesto = item is Arma ? (Item)p.itemArma : p.itemArmadura;
            if (puesto != null && PuntajePoder(item) <= PuntajePoder(puesto)) { continue; }
            nombres.Add(p.sNombre);
        }

        if (nombres.Count == 0) { return string.Empty; }
        string lista = nombres.Count > 2 ? nombres[0] + ", " + nombres[1] + "…" : string.Join(", ", nombres.ToArray());
        return "<color=#7fd6a8>" + T3("Sugerido: ", "Suggested: ", "Sugerido: ") + lista + "</color>";
    }

    private static long PuntajePoder(Item item)
    {
        return item.iRareza * 1000000L + item.nivelMejora * 10000L + item.iPrecio;
    }

    // ------------------------------------------------------------------ Refresco

    public void Refrescar()
    {
        if (!construida || equipo == null) { return; }

        MenuPersonajes menu = CampaignManager.Instance != null ? CampaignManager.Instance.scMenuPersonajes : null;
        Personaje pers = menu != null ? menu.pSel : null;

        int[] conteos = new int[6];
        List<Entrada> entradas = new List<Entrada>();
        Dictionary<string, Entrada> grupos = new Dictionary<string, Entrada>();
        string consulta = textoBusqueda.Trim().ToLowerInvariant();
        int orden = 0;

        foreach (GameObject go in equipo.listInventario)
        {
            Item item = go != null ? go.GetComponent<Item>() : null;
            if (item == null) { continue; }

            int tipo = TipoDe(item);
            conteos[5]++;
            conteos[tipo]++;
            if (pestaniaActual != 5 && tipo != pestaniaActual) { continue; }

            Entrada e = new Entrada { item = item, texto = TextoDe(item), orden = orden++ };
            e.equipable = EsEquipable(item, pers, out e.motivo);
            if (soloEquipables && !e.equipable) { continue; }
            if (consulta.Length > 0 && e.texto.buscable.IndexOf(consulta, StringComparison.Ordinal) < 0) { continue; }

            // Los consumibles iguales se agrupan en una sola fila con cantidad.
            if (tipo == 4)
            {
                string clave = item.sNombreItem + "|" + item.iRareza;
                Entrada previa;
                if (grupos.TryGetValue(clave, out previa)) { previa.cantidad++; continue; }
                grupos[clave] = e;
            }

            entradas.Add(e);
        }

        entradas.Sort(Comparar);

        ActualizarControles(conteos, pers, entradas.Count);
        PintarFilas(entradas, menu);
    }

    private int Comparar(Entrada a, Entrada b)
    {
        if (a.equipable != b.equipable) { return a.equipable ? -1 : 1; }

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
                r = b.item.iPrecio.CompareTo(a.item.iPrecio);
                break;
            default:
                r = b.item.iRareza.CompareTo(a.item.iRareza);
                if (r == 0) { r = string.Compare(a.item.sNombreItem, b.item.sNombreItem, StringComparison.CurrentCultureIgnoreCase); }
                break;
        }

        return r != 0 ? r : a.orden.CompareTo(b.orden);
    }

    private void ActualizarControles(int[] conteos, Personaje pers, int visibles)
    {
        for (int i = 0; i < pestanias.Count; i++)
        {
            int tipo = tiposPestania[i];
            bool activa = tipo == pestaniaActual;
            pestanias[i].SetTexto(pestanias[i].Datos + "  <size=80%>" + conteos[tipo] + "</size>");
            pestanias[i].SetSeleccionado(activa);
        }

        string clase = pers != null ? Equipo.ObtenerTextoClase(pers.IDClase) : string.Empty;
        if (!string.IsNullOrEmpty(clase) && TRADU.i != null) { clase = TRADU.i.Traducir(clase); }
        txtResumen.text = (string.IsNullOrEmpty(clase) ? string.Empty : T3("Equipando a ", "Equipping ", "Equipando ") + "<color=#c9a86a>" + clase + "</color>   ·   ")
            + T3("Carga ", "Load ", "Carga ") + "<color=" + (conteos[5] > Equipo.CapacidadInventario ? "#f07a7a" : "#c9a86a") + ">" + conteos[5] + "/" + Equipo.CapacidadInventario + "</color>";

        btnOrden.SetTexto(T3("Orden: ", "Sort: ", "Ordem: ") + "<color=#c9a86a>" + NombreOrden() + "</color>");
        btnEquipables.SetTexto(T3("Solo equipables", "Equippable only", "Só equipáveis") + "  " + (soloEquipables ? "<color=#7fd6a8>[x]</color>" : "<color=#8c98a3>[ ]</color>"));
        btnEquipables.SetSeleccionado(soloEquipables);

        bool mostrarSlot = pestaniaActual == 3 || pestaniaActual == 4;
        selectorSlot.SetActive(mostrarSlot);
        if (mostrarSlot)
        {
            int actual = pestaniaActual == 4 ? equipo.consumibleACambiar : equipo.accesorioACambiar;
            btnSlot1.SetSeleccionado(actual != 2);
            btnSlot2.SetSeleccionado(actual == 2);
        }
    }

    private void PintarFilas(List<Entrada> entradas, MenuPersonajes menu)
    {
        for (int i = 0; i < entradas.Count; i++)
        {
            InventarioFila fila;
            if (i < filas.Count) { fila = filas[i]; }
            else
            {
                fila = InventarioFila.Crear(contenido, this, fuenteTexto, iconos, anchoFila, AltoFila);
                filas.Add(fila);
            }

            Entrada e = entradas[i];
            string reemplaza = string.Empty;
            if (e.equipable && menu != null)
            {
                Item equipado = menu.ObtenerItemEquipadoQueReemplazaria(e.item);
                if (equipado != null && !string.IsNullOrWhiteSpace(equipado.sNombreItem))
                {
                    reemplaza = T3("Reemplaza a ", "Replaces ", "Substitui ") + (TRADU.i != null ? TRADU.i.Traducir(equipado.sNombreItem.Trim()) : equipado.sNombreItem.Trim());
                }
            }

            fila.Llenar(e.item, e.texto, e.equipable, e.motivo, reemplaza, SugerirPersonajes(e.item, menu), e.cantidad, menu);
            fila.Rect.anchoredPosition = new Vector2(0f, -(i * (AltoFila + SeparacionFila)));
            fila.gameObject.SetActive(true);
        }

        for (int i = entradas.Count; i < filas.Count; i++) { filas[i].gameObject.SetActive(false); }

        float alto = Mathf.Max(0f, entradas.Count * (AltoFila + SeparacionFila) - SeparacionFila);
        contenido.sizeDelta = new Vector2(0f, alto);

        bool vacio = entradas.Count == 0;
        txtVacio.gameObject.SetActive(vacio);
        if (vacio)
        {
            txtVacio.text = T3("No hay ítems para mostrar.", "No items to show.", "Não há itens para mostrar.");
        }
    }


    // ------------------------------------------------------------------ Boton de apertura

    // Agrega el boton "Inventario" debajo de los slots de accesorios y consumibles (no cambia nada del resto del panel).
    public static void CrearBotonApertura(Equipo equipo, Image[] slots)
    {
        if (equipo == null || slots == null || equipo.transform.Find("BotonInventario") != null) { return; }

        float sumaX = 0f;
        float minY = float.MaxValue;
        int n = 0;
        foreach (Image im in slots)
        {
            if (im == null) { continue; }
            RectTransform r = im.rectTransform;
            Vector3 centro = equipo.transform.InverseTransformPoint(r.TransformPoint(new Vector3(r.rect.center.x, r.rect.yMin, 0f)));
            sumaX += centro.x;
            minY = Mathf.Min(minY, centro.y);
            n++;
        }

        if (n == 0) { return; }

        GameObject go = new GameObject("BotonInventario", typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(equipo.transform, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(150f, 30f);
        rt.localPosition = new Vector3(sumaX / n, minY - 24f, 0f);

        Image fondoBoton = go.AddComponent<Image>();
        fondoBoton.sprite = Resources.Load<Sprite>("Botonopciones");
        fondoBoton.color = Color.white;
        rt.sizeDelta = new Vector2(170f, 38f);
        Button boton = go.AddComponent<Button>();
        boton.targetGraphic = fondoBoton;
        ColorBlock colores = boton.colors;
        colores.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colores.highlightedColor = Color.white;
        colores.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        colores.selectedColor = colores.normalColor;
        boton.colors = colores;
        boton.onClick.AddListener(() =>
        {
            MenuPersonajes menu = CampaignManager.Instance != null ? CampaignManager.Instance.scMenuPersonajes : null;
            if (menu != null) { menu.OnClickCofre(); }
        });

        TMP_FontAsset fuente = equipo.FuenteTitulo != null ? equipo.FuenteTitulo : TMP_Settings.defaultFontAsset;
        TextMeshProUGUI texto = Texto("Texto", rt, string.Empty, 15f, new Color(0.94f, 0.89f, 0.78f, 1f), TextAlignmentOptions.Center, FontStyles.Normal, fuente, 0f, 0f, 170f, 38f);
        Estirar(texto.rectTransform);
        go.AddComponent<InventarioBotonApertura>().Configurar(equipo, texto);
    }

    // ------------------------------------------------------------------ Utilidades de construccion

    internal static RectTransform Rect(string nombre, Transform padre, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        Anclar(rt, x, y, w, h);
        return rt;
    }

    // Posicion con origen arriba a la izquierda del padre.
    internal static void Anclar(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    internal static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    internal static TextMeshProUGUI Texto(string nombre, Transform padre, string texto, float tamano, Color color, TextAlignmentOptions alineacion, FontStyles estilo, TMP_FontAsset fuente, float x, float y, float w, float h)
    {
        RectTransform rt = Rect(nombre, padre, x, y, w, h);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null) { t.font = fuente; }
        t.text = texto;
        t.fontSize = tamano;
        t.color = color;
        t.alignment = alineacion;
        t.fontStyle = estilo;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    // Cuña de rareza para las filas de items: fina en las puntas, gruesa en el centro y levemente curva.
    private static Sprite spriteCunaRareza;

    internal static Sprite SpriteCunaRareza()
    {
        if (spriteCunaRareza != null) { return spriteCunaRareza; }
        const int ancho = 16;
        const int alto = 96;
        const int muestras = 4;
        Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[ancho * alto];
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < muestras; sy++)
                {
                    float t = ((y + (sy + 0.5f) / muestras) / alto) * 2f - 1f;
                    float t2 = t * t;
                    float grosor = 10f * Mathf.Pow(Mathf.Max(0f, 1f - t2), 1.3f);
                    float izquierda = 4f * t2;
                    for (int sx = 0; sx < muestras; sx++)
                    {
                        float px01 = x + (sx + 0.5f) / muestras;
                        if (px01 >= izquierda && px01 <= izquierda + grosor) { dentro++; }
                    }
                }
                byte a = (byte)Mathf.RoundToInt(255f * dentro / (muestras * muestras));
                px[y * ancho + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        spriteCunaRareza = Sprite.Create(tex, new UnityEngine.Rect(0f, 0f, ancho, alto), new Vector2(0.5f, 0.5f), 100f);
        spriteCunaRareza.name = "CunaRareza";
        return spriteCunaRareza;
    }

    internal static void AgregarBorde(GameObject go, Color color)
    {
        Outline borde = go.AddComponent<Outline>();
        borde.effectColor = color;
        borde.effectDistance = new Vector2(1f, -1f);
        borde.useGraphicAlpha = false;
    }

    private InventarioBoton Boton(string nombre, Transform padre, string texto, float x, float y, float w, float h, float tamano, Action alClic)
    {
        return InventarioBoton.Crear(nombre, padre, texto, x, y, w, h, tamano, fuenteTexto, alClic);
    }
}

// Boton simple con fondo oscuro, borde bronce y resaltado al pasar el mouse.
public class InventarioBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public string Datos;
    private Image fondo;
    private TextMeshProUGUI texto;
    private Action alClic;
    private bool sobre;
    private bool seleccionado;
    private Color colorNormal = InventarioVentana.ColorFondoControl;
    private Color colorSobre = new Color(0.17f, 0.15f, 0.11f, 1f);
    private Color colorSeleccion = new Color(0.30f, 0.24f, 0.13f, 1f);
    private Color colorTexto = InventarioVentana.ColorTexto;
    private Color colorTextoSeleccion = InventarioVentana.ColorBronce;
    private Image subrayado;
    private static Sprite spritePestania;

    public void ModoPestania(Color acento)
    {
        ModoTexto();
        if (spritePestania == null) { spritePestania = Resources.Load<Sprite>("Botonopciones"); }
        fondo.sprite = spritePestania;
        colorNormal = new Color(0.52f, 0.47f, 0.39f, 1f);
        colorSobre = new Color(0.89f, 0.81f, 0.67f, 1f);
        colorSeleccion = new Color(1f, 0.91f, 0.73f, 1f);
        colorTextoSeleccion = acento;
        texto.margin = new Vector4(7f, 0f, 7f, 0f);
        subrayado.color = acento;
        RectTransform linea = subrayado.rectTransform;
        linea.anchorMin = new Vector2(0.22f, 0f);
        linea.anchorMax = new Vector2(0.78f, 0f);
        linea.pivot = new Vector2(0.5f, 0f);
        linea.anchoredPosition = new Vector2(0f, 3f);
        linea.sizeDelta = new Vector2(0f, 2f);
        Pintar();
    }

    // Estilo "solo texto": sin caja ni borde; el elegido se marca con una linea bronce debajo (sequito de mercaderes).
    public void ModoTexto()
    {
        Outline borde = GetComponent<Outline>();
        if (borde != null) { borde.enabled = false; }

        colorNormal = new Color(0f, 0f, 0f, 0f);
        colorSeleccion = new Color(0f, 0f, 0f, 0f);
        colorSobre = new Color(InventarioVentana.ColorBronce.r, InventarioVentana.ColorBronce.g, InventarioVentana.ColorBronce.b, 0.12f);

        if (subrayado == null)
        {
            RectTransform r = (RectTransform)transform;
            RectTransform linea = InventarioVentana.Rect("Subrayado", r, 8f, r.rect.height - 2f, r.rect.width - 16f, 2f);
            subrayado = linea.gameObject.AddComponent<Image>();
            subrayado.color = InventarioVentana.ColorBronce;
            subrayado.raycastTarget = false;
        }

        Pintar();
    }

    internal static InventarioBoton Crear(string nombre, Transform padre, string textoInicial, float x, float y, float w, float h, float tamano, TMP_FontAsset fuente, Action alClic)
    {
        RectTransform rt = InventarioVentana.Rect(nombre, padre, x, y, w, h);
        Image img = rt.gameObject.AddComponent<Image>();
        InventarioVentana.AgregarBorde(rt.gameObject, InventarioVentana.ColorBronceApagado);
        InventarioBoton b = rt.gameObject.AddComponent<InventarioBoton>();
        b.fondo = img;
        b.alClic = alClic;
        b.texto = InventarioVentana.Texto("Texto", rt, textoInicial, tamano, InventarioVentana.ColorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuente, 0f, 0f, w, h);
        InventarioVentana.Estirar(b.texto.rectTransform);
        b.Pintar();
        return b;
    }

    public void SetTexto(string valor) { texto.text = valor; }

    // El texto se achica solo si no entra en el ancho del boton.
    public void AutoAjustar(float tamanoMinimo)
    {
        texto.enableAutoSizing = true;
        texto.fontSizeMax = texto.fontSize;
        texto.fontSizeMin = tamanoMinimo;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
    }

    public void SetSeleccionado(bool valor)
    {
        seleccionado = valor;
        Pintar();
    }

    public void SetColores(Color normal, Color alPasar, Color colorDelTexto)
    {
        colorNormal = normal;
        colorSobre = alPasar;
        colorTexto = colorDelTexto;
        colorTextoSeleccion = colorDelTexto;
        Pintar();
    }

    private void Pintar()
    {
        if (fondo == null) { return; }
        fondo.color = sobre ? colorSobre : (seleccionado ? colorSeleccion : colorNormal);
        texto.color = seleccionado ? colorTextoSeleccion : colorTexto;
        if (subrayado != null) { subrayado.enabled = seleccionado; }
    }

    private void OnDisable() { sobre = false; Pintar(); }
    public void OnPointerEnter(PointerEventData e) { sobre = true; Pintar(); }
    public void OnPointerExit(PointerEventData e) { sobre = false; Pintar(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && alClic != null) { alClic(); }
    }
}

// Fila de la lista: icono con marco de rareza, nombre, tipo, estadisticas clave y el motivo si no se puede equipar.
public class InventarioFila : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RectTransform Rect;
    public btnItemInventario Boton;
    public bool Equipable;

    private InventarioVentana ventana;
    private Image fondo;
    private Image franja;
    private Image icono;
    private TextMeshProUGUI nombre;
    private TextMeshProUGUI tipo;
    private TextMeshProUGUI resumen;
    private TextMeshProUGUI derecha;
    private TextMeshProUGUI cantidad;
    private static readonly Color ColorFilaNormal = new Color(0f, 0f, 0f, 0f);
    private static readonly Color ColorFilaSobre = new Color(0.79f, 0.66f, 0.42f, 0.12f);
    private bool sobre;

    internal static InventarioFila Crear(Transform padre, InventarioVentana ventana, TMP_FontAsset fuente, TMP_SpriteAsset iconos, float ancho, float alto)
    {
        RectTransform rt = InventarioVentana.Rect("Fila", padre, 0f, 0f, ancho, alto);
        InventarioFila f = rt.gameObject.AddComponent<InventarioFila>();
        f.Rect = rt;
        f.ventana = ventana;
        f.fondo = rt.gameObject.AddComponent<Image>();
        f.fondo.color = ColorFilaNormal;

        float altoCuna = Mathf.Round((alto - 8f) * 0.62f);
        f.franja = Imagen("Franja", rt, 3f, Mathf.Round((alto - altoCuna) * 0.5f), 6f, altoCuna, Color.white);
        f.franja.sprite = InventarioVentana.SpriteCunaRareza();
        Imagen("LineaInferior", rt, 6f, alto - 1f, ancho - 12f, 1f, new Color(0.49f, 0.4f, 0.25f, 0.4f));

        RectTransform marco = InventarioVentana.Rect("MarcoIcono", rt, 14f, 7f, 48f, 48f);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.color = new Color(0.03f, 0.03f, 0.035f, 1f);
        marcoImg.raycastTarget = false;
        f.icono = Imagen("Icono", marco, 0f, 0f, 48f, 48f, Color.white);
        f.icono.preserveAspect = true;

        f.nombre = InventarioVentana.Texto("Nombre", rt, string.Empty, 17f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Bold, fuente, 72f, 5f, ancho - 72f - 200f, 22f);
        f.tipo = InventarioVentana.Texto("Tipo", rt, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuente, 72f, 27f, ancho - 72f - 200f, 18f);
        f.resumen = InventarioVentana.Texto("Resumen", rt, string.Empty, 13f, InventarioVentana.ColorTexto, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuente, 72f, 43f, ancho - 72f - 20f, 18f);
        if (iconos != null) { f.resumen.spriteAsset = iconos; }
        f.derecha = InventarioVentana.Texto("Derecha", rt, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopRight, FontStyles.Italic, fuente, ancho - 210f, 8f, 198f, 34f);
        f.derecha.textWrappingMode = TextWrappingModes.Normal;
        f.derecha.overflowMode = TextOverflowModes.Overflow;
        f.cantidad = InventarioVentana.Texto("Cantidad", rt, string.Empty, 20f, InventarioVentana.ColorBronce, TextAlignmentOptions.BottomRight, FontStyles.Bold, fuente, ancho - 90f, 4f, 78f, 54f);

        f.Boton = rt.gameObject.AddComponent<btnItemInventario>();
        f.Boton.imageMuestraItem = f.icono;
        f.Boton.mostrarComparacionAlPasarMouse = true;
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

    internal void Llenar(Item item, ItemTooltipFormatter.TextoInventarioItem texto, bool equipable, string motivo, string reemplaza, string sugerencia, int cant, MenuPersonajes menu)
    {
        Equipable = equipable;
        Boton.itemRepresentado = item;
        Boton.scMenuPersonajes = menu;
        Boton.cerrarAlEquipar = false;

        Color rareza = ItemTooltipFormatter.ObtenerColorBarraRareza(item.iRareza);
        franja.color = equipable ? rareza : new Color(rareza.r, rareza.g, rareza.b, 0.35f);
        icono.sprite = item.imItem;
        Boton.SetOscurecido(!equipable);

        string colorTexto = ColorUtility.ToHtmlStringRGB(equipable ? InventarioVentana.ColorTexto : InventarioVentana.ColorApagado);
        string colorRareza = ItemTooltipFormatter.ColorRarezaHex(item.iRareza);
        nombre.text = "<color=" + (equipable ? colorRareza : "#7d858c") + ">" + texto.titulo + "</color>"
            + (string.IsNullOrEmpty(texto.epiteto) ? string.Empty : "  <size=82%><i><color=" + (equipable ? colorRareza : "#7d858c") + ">" + texto.epiteto + "</color></i></size>");
        tipo.text = texto.meta;
        resumen.text = texto.resumen;
        resumen.color = equipable ? InventarioVentana.ColorTexto : InventarioVentana.ColorApagado;

        if (!equipable)
        {
            derecha.text = "<color=#" + ColorUtility.ToHtmlStringRGB(InventarioVentana.ColorRechazo) + ">" + motivo + "</color>";
        }
        else
        {
            derecha.text = reemplaza;
        }

        if (!string.IsNullOrEmpty(sugerencia)) { derecha.text += (derecha.text.Length > 0 ? "\n" : string.Empty) + sugerencia; }

        cantidad.text = cant > 1 ? "×" + cant : string.Empty;
        sobre = false;
        Pintar();
    }

    private void Pintar()
    {
        fondo.color = sobre && Equipable ? ColorFilaSobre : ColorFilaNormal;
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
        if (Boton != null && Boton.itemRepresentado != null) { Boton.HoverItem(1); }
    }

    public void OnPointerExit(PointerEventData e)
    {
        sobre = false;
        Pintar();
        if (Boton != null) { Boton.HoverItem(0); }
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) { return; }
        if (!Equipable)
        {
            return;
        }

        sobre = false;
        ventana.AlHacerClic(this);
    }
}

// Boton "Inventario" que se agrega junto a los slots de equipo; muestra la cantidad de items guardados.
public class InventarioBotonApertura : MonoBehaviour
{
    private Equipo equipo;
    private TextMeshProUGUI texto;
    private int ultimaCantidad = -1;
    private int ultimaCapacidad = -1;
    private int ultimoIdioma = -1;

    internal void Configurar(Equipo e, TextMeshProUGUI t)
    {
        equipo = e;
        texto = t;
    }

    private void Update()
    {
        if (equipo == null || texto == null) { return; }
        int cantidad = equipo.listInventario != null ? equipo.listInventario.Count : 0;
        int idioma = CatalogoModificadoresArma.IdiomaActual();
        int capacidad = Equipo.CapacidadInventario;
        if (cantidad == ultimaCantidad && idioma == ultimoIdioma && capacidad == ultimaCapacidad) { return; }

        ultimaCantidad = cantidad;
        ultimaCapacidad = capacidad;
        ultimoIdioma = idioma;
        string nombre = idioma == 1 ? "INVENTORY" : idioma == 2 ? "INVENTÁRIO" : "INVENTARIO";
        texto.text = nombre + "  <size=75%><color=" + (cantidad > capacidad ? "#f07a7a" : "#c9a86a") + ">" + cantidad + "/" + capacidad + "</color></size>";
    }
}
