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
    private const float AnchoBarra = 6f;
    private const float YPestanias = 73f;
    private const float YHerramientas = 116f;
    private const float YLista = 156f;
    private const float AltoPie = 82f;

    internal static readonly Color ColorBronce = new Color(0.79f, 0.66f, 0.42f, 1f);
    internal static readonly Color ColorBronceApagado = new Color(0.49f, 0.40f, 0.25f, 1f);
    internal static readonly Color ColorTexto = new Color(0.88f, 0.86f, 0.82f, 1f);
    internal static readonly Color ColorApagado = new Color(0.56f, 0.58f, 0.61f, 1f);
    internal static readonly Color ColorFondoControl = new Color(0.075f, 0.07f, 0.066f, 0.96f);
    internal static readonly Color ColorFondoFila = new Color(0.15f, 0.098f, 0.062f, 0.85f);
    internal static readonly Color ColorFondoFilaSobre = new Color(0.31f, 0.20f, 0.11f, 0.95f);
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
    private LibroFicha libro;
    private RectTransform alforjas, pagina, zonaDetalle;
    private TMP_InputField consultaLibro;
    private Item elegido;
    private Image marca;
    private ScrollRect listaLibro;
    private readonly List<Transform> ventanaNormal = new List<Transform>();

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

        var ficha = GetComponentInParent<LibroFicha>(true);
        bool integrada = ficha && ficha.Acomodar((RectTransform)transform);
        if (integrada && !libro)
        {
            ventanaNormal.Clear();
            foreach (Transform hijo in transform)
                if (hijo.gameObject.activeSelf && hijo != alforjas) ventanaNormal.Add(hijo);
            foreach (var hijo in ventanaNormal) hijo.gameObject.SetActive(false);
            if (!alforjas)
            {
                alforjas=LibroUI.Caja(transform,"Alforjas",0,0,738,707);
                pagina=LibroUI.Caja(alforjas,"Contenido de la bolsa",0,0,738,707);
                consultaLibro=CrearBusqueda(alforjas,0,118,222,38);
                consultaLibro.fontAsset=TipografiaInterfaz.Detalle;
                consultaLibro.pointSize=19;
            }
            alforjas.gameObject.SetActive(true);
            consultaLibro.SetTextWithoutNotify(textoBusqueda);
        }
        else if (!integrada && libro)
        {
            alforjas.gameObject.SetActive(false);
            foreach (var hijo in ventanaNormal) if(hijo) hijo.gameObject.SetActive(true);
            ((RectTransform)transform).sizeDelta=new Vector2(Ancho,Alto);
            busqueda.SetTextWithoutNotify(textoBusqueda);
        }
        libro=integrada?ficha:null;
        int nueva = tipo >= 1 && tipo <= 5 ? tipo : 5;
        // Al refrescar por haber equipado algo la lista conserva su posicion; solo vuelve arriba al abrir o al cambiar de pestana.
        bool volverArriba = !gameObject.activeSelf || nueva != pestaniaActual;
        pestaniaActual = nueva;
        if (libro) { libro.ElegirEspacio(nueva); elegido=null; }
        if (!gameObject.activeSelf) { gameObject.SetActive(true); }
        transform.SetAsLastSibling();
        if (scroll != null && volverArriba) { scroll.verticalNormalizedPosition = 1f; }
        Refrescar();
        PosicionarAlLadoDelPanel();
    }

    // La ventana se abre pegada al borde derecho del panel de personajes (no encima), centrada con el.
    private void PosicionarAlLadoDelPanel()
    {
        var ficha = GetComponentInParent<LibroFicha>();
        if (ficha && ficha.Acomodar((RectTransform)transform)) return;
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

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int i = Idioma();
        return i == 1 ? TextosEquipoZh.Z(en, zh) : i == 2 ? pt : es;
    }

    private void Construir()
    {
        construida = true;

        fuenteTitulo = equipo != null && equipo.FuenteTitulo != null ? equipo.FuenteTitulo : TMP_Settings.defaultFontAsset;
        TooltipItems tt = TooltipItems.Instance;
        fuenteTexto = tt != null && tt.tooltipText != null ? tt.tooltipText.font : TMP_Settings.defaultFontAsset;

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

        Sprite arteMarco = LibroUI.Arte("Archivo");
        RectTransform marco = Rect("Marco", raiz, 0f, 0f, Ancho, Alto);
        Estirar(marco);
        Image marcoImg = marco.gameObject.AddComponent<Image>();
        marcoImg.sprite = arteMarco;
        marcoImg.type = arteMarco != null ? Image.Type.Sliced : Image.Type.Simple;
        marcoImg.pixelsPerUnitMultiplier = 2f;
        marcoImg.color = arteMarco != null ? Color.white : new Color(0.02f, 0.02f, 0.025f, 1f);
        marcoImg.raycastTarget = true;
        LibroUI.Papel(raiz,"Firma",190,12,220,12);
        LibroUI.Papel(raiz,"Firma",190,Alto-22,220,12);

        Texto("Titulo", raiz, T3("INVENTARIO", "INVENTORY", "INVENTÁRIO"), 27f, ColorBronce, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTitulo, Margen, 26f, Ancho - Margen * 2f, 33f);
        txtResumen = Texto("Resumen", raiz, string.Empty, 15f, ColorTexto, TextAlignmentOptions.Center, FontStyles.Normal, fuenteTexto, Margen, Alto - 64f, Ancho - Margen * 2f, 22f);
        InventarioBoton cerrar = Boton("Cerrar", raiz, "×", Ancho - Margen - 30f, 28f, 30f, 28f, 21f, () => equipo.CerrarInventario());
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
            b.ModoTexto();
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
        asaImg.color = new Color(ColorBronceApagado.r, ColorBronceApagado.g, ColorBronceApagado.b, 0.7f);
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
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        txtVacio = Texto("Vacio", viewport, string.Empty, 17f, ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, 0f, 60f, anchoFila, 40f);

        // Pie
        RectTransform separadorPie = Rect("SeparadorPie", raiz, Margen, Alto - AltoPie, Ancho - Margen * 2f, 1f);
        Image lineaPie = separadorPie.gameObject.AddComponent<Image>();
        lineaPie.color = new Color(ColorBronceApagado.r, ColorBronceApagado.g, ColorBronceApagado.b, 0.5f);
        lineaPie.raycastTarget = false;
        Texto("Ayuda", raiz,
            T3("Clic: equipar   ·   Mouse encima: comparar",
               "Click: equip   ·   Hover: compare",
               "Clique: equipar   ·   Mouse em cima: comparar"),
            13f, ColorApagado, TextAlignmentOptions.Center, FontStyles.Italic, fuenteTexto, Margen, Alto - 39f, Ancho - Margen * 2f, 22f);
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
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(4f, 0f); area.offsetMax = new Vector2(-4f, 0f);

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
        if(libro){ libro.ElegirEspacio(tipo); elegido=null; if(listaLibro)listaLibro.verticalNormalizedPosition=1; }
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
        LibroUI.Sonar("Pulso");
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
                    if (id < 1 || id > 7) { continue; }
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

        if(libro){
            PintarBolsa(entradas,menu,conteos[5]);
            return;
        }
        ActualizarControles(conteos, pers, entradas.Count);
        PintarFilas(entradas, menu);
    }

    void PintarBolsa(List<Entrada> filasBolsa, MenuPersonajes menu, int total)
    {
        float y=listaLibro?listaLibro.content.anchoredPosition.y:0;
        LibroUI.Vaciar(pagina);
        LibroUI.Papel(pagina,"Alforjas",0,7,42,42);
        LibroUI.Texto(pagina,T3("Inventario","Inventory","Inventário","背包"),55,0,230,58,37,LibroUI.Marfil,TextAlignmentOptions.MidlineLeft,true);
        int limite=Equipo.CapacidadInventario;
        string espacios=T3("Espacios usados","Slots used","Espaços usados","已用格数");
        LibroUI.Texto(pagina,espacios+"  "+total+" / "+limite,295,6,319,43,28,total>limite?LibroUI.Rojo:LibroUI.Marfil,TextAlignmentOptions.MidlineRight);
        for(int i=0;i<Mathf.Min(limite,8);i++){
            float paso=102f/Mathf.Max(1,Mathf.Min(limite,8));
            var rombo=LibroUI.Imagen(pagina,"Capacidad",633+i*paso,23,8,8,null,i<total?LibroUI.Oro:Color.black);
            rombo.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        string[] grupos={T3("Todo","All","Tudo","全部"),T3("Armas","Weapons","Armas","武器"),T3("Armaduras","Armor","Armaduras","护甲"),
            T3("Accesorios","Accessories","Acessórios","饰品"),T3("Consumibles","Consumables","Consumíveis","消耗品")};
        float[] xx={0,102,229,396,557,738};
        for(int i=0;i<5;i++){
            int tipo=tiposPestania[i];
            var tab=LibroUI.Boton(pagina,grupos[i],xx[i],65,xx[i+1]-xx[i]-4,44,()=>CambiarPestania(tipo),null,tipo==pestaniaActual);
            var t=tab.GetComponentInChildren<TMP_Text>();TipografiaInterfaz.Asignar(t,TipografiaInterfaz.Nombre);
            t.fontStyle=FontStyles.Bold;
            t.color=tipo==pestaniaActual?LibroUI.Activo:LibroUI.Marfil;
            var fondo=tab.GetComponent<Image>();
            fondo.color=Color.clear;tab.GetComponent<LibroToque>().baseColor=Color.clear;
            if(tipo==pestaniaActual)LibroUI.Imagen(tab,"Línea activa",9,42,tab.rect.width-18,2,null,LibroUI.Oro);
        }
        LibroUI.Raya(pagina,0,110,734);
        LibroUI.Boton(pagina,T3("Orden","Sort","Ordem","排序")+" · "+NombreOrden(),236,121,242,34,CambiarOrden);
        LibroUI.Boton(pagina,(soloEquipables?"✓  ":"")+T3("Solo equipables","Equippable only","Só equipáveis","仅可装备"),493,121,245,34,()=>{soloEquipables=!soloEquipables;Refrescar();},null,soloEquipables);
        var cuerpo=LibroUI.Desplegar(pagina,0,167,738,323,filasBolsa.Count*80);
        listaLibro=cuerpo.parent.GetComponent<ScrollRect>();
        cuerpo.anchoredPosition=Vector2.up*Mathf.Clamp(y,0,Mathf.Max(0,filasBolsa.Count*80-323));
        zonaDetalle=LibroUI.Caja(pagina,"Elección",0,501,738,206);
        marca=null;
        Entrada inicial=filasBolsa.Find(e=>e.item==elegido)??filasBolsa.Find(e=>e.equipable&&TipoDe(e.item)==TipoEspacio());
        for(int i=0;i<filasBolsa.Count;i++){
            var e=filasBolsa[i];
            btnItemInventario accion=null;
            RectTransform fila=null;
            fila=LibroUI.Boton(cuerpo,"",0,i*80,725,77,()=>SeleccionarObjeto(e,accion,fila,menu));
            var tipo=TipoDe(e.item);
            var foto=LibroUI.Imagen(fila,"Objeto",10,10,56,56,e.item.IconoVisible,Color.white);
            foto.preserveAspect=true;
            LibroUI.Texto(fila,e.texto.NombreFila+(e.cantidad>1?" ×"+e.cantidad:""),83,3,378,42,23,LibroUI.Marfil);
            LibroUI.Texto(fila,grupos[tipo==5?0:tipo].ToUpperInvariant(),84,44,369,24,16,LibroUI.Suave).characterSpacing=2;
            LibroUI.Texto(fila,e.equipable?e.texto.resumen:LibroUI.Limpiar(e.motivo),470,6,229,65,19,LibroUI.Oro,TextAlignmentOptions.MidlineRight,false,true);
            LibroUI.Raya(fila,0,76,724);
            accion=fila.gameObject.AddComponent<btnItemInventario>();
            accion.itemRepresentado=e.item;accion.imageMuestraItem=foto;accion.scMenuPersonajes=menu;accion.cerrarAlEquipar=false;
            accion.detalleAdicionalTooltip=e.motivo+"\n"+SugerirPersonajes(e.item,menu);
            var interaccion = fila.gameObject.AddComponent<ComparacionAlforjas>();
            interaccion.boton = accion;
            // El ungüento se usa inmediatamente: no dispararlo desde un atajo para equipar.
            if (e.equipable && !(e.item is Cons_UnguentoCicatrices))
                interaccion.equipar = () => EquiparSeleccion(accion);
            if(!e.equipable)fila.gameObject.AddComponent<CanvasGroup>().alpha=.59f;
            if(e==inicial)SeleccionarObjeto(e,accion,fila,menu);
        }
        if(filasBolsa.Count==0)LibroUI.Texto(cuerpo,T3("Sin objetos para mostrar.","No items to show.","Nenhum item disponível.","没有物品"),10,90,699,64,23,LibroUI.Suave,TextAlignmentOptions.Center);
        if(inicial==null)SeleccionarObjeto(null,null,null,menu);
    }
    int TipoEspacio()=>libro.Espacio<2?libro.Espacio+1:libro.Espacio<4?3:4;

    private void EquiparSeleccion(btnItemInventario accion)
    {
        if (accion && accion.isActiveAndEnabled && accion.itemRepresentado
            && equipo && equipo.listInventario.Contains(accion.itemRepresentado.gameObject))
            accion.ClickearItem();
    }
    void SeleccionarObjeto(Entrada e,btnItemInventario accion,RectTransform fila,MenuPersonajes menu){
        if(marca)marca.gameObject.SetActive(false);
        elegido=e?.item;
        if(fila){
            int tipo=TipoDe(e.item);
            libro.ElegirEspacio(tipo==5?5:tipo);
            var resaltado=fila.Find("Elegido");
            marca=resaltado?resaltado.GetComponent<Image>():LibroUI.Imagen(fila,"Elegido",0,0,724,77,LibroUI.Arte("ConsejoFicha"),Color.white);
            marca.gameObject.SetActive(true);marca.transform.SetAsFirstSibling();
        }
        LibroUI.Vaciar(zonaDetalle);
        LibroUI.Raya(zonaDetalle,0,0,735);
        var actual=e!=null && menu?menu.ObtenerItemEquipadoQueReemplazaria(e.item):null;
        string nota=e==null?T3("No hay reemplazos para este espacio.","No replacements for this slot.","Sem substituições para este espaço.","此栏位没有替换物品。"):
          !e.equipable?e.motivo:actual?ItemTooltipFormatter.ConstruirTextoInventario(actual).NombreFila+"  →  "+e.texto.NombreFila:e.texto.NombreFila;
        LibroUI.Texto(zonaDetalle,nota,12,10,711,62,21,LibroUI.Marfil,TextAlignmentOptions.Center,false,true);
        if(e!=null&&e.equipable)LibroUI.Texto(zonaDetalle,e.texto.resumen,20,71,695,39,19,LibroUI.Oro,TextAlignmentOptions.Center);
        LibroUI.Raya(zonaDetalle,0,123,735);
        string[] etiquetas={T3("Arma","Weapon","Arma","武器"),T3("Armadura","Armor","Armadura","护甲"),T3("Accesorio","Accessory","Acessório","饰品"),T3("Consumible","Consumable","Consumível","消耗品")};
        LibroUI.Texto(zonaDetalle,etiquetas[TipoEspacio()-1].ToUpperInvariant()+(libro.Espacio>=2?(libro.Espacio%2==0?" I":" II"):""),0,144,325,49,18,LibroUI.Suave).characterSpacing=2;
        bool listo=e!=null&&e.equipable;
        var cambiar=LibroUI.Boton(zonaDetalle,actual||!listo?T3("Intercambiar","Swap","Trocar","交换"):T3("Equipar","Equip","Equipar","装备"),426,136,309,62,
            () => EquiparSeleccion(accion),null,false,"Asentar");
        cambiar.GetComponent<Button>().interactable=listo;
        if(!listo)cambiar.gameObject.AddComponent<CanvasGroup>().alpha=.56f;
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
                fila = InventarioFila.Crear(contenido, this, fuenteTexto, anchoFila, AltoFila);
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
        fondoBoton.sprite = LibroUI.Arte("Asentar");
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
        t.font = nombre switch
        {
            "Nombre" => TipografiaInterfaz.Nombre,
            "Cantidad" or "Precio" or "Importe" or "Saldo" => TipografiaInterfaz.Datos,
            "Texto" when padre.TryGetComponent<InventarioBoton>(out _) || padre.TryGetComponent<Button>(out _) => TipografiaInterfaz.Rotulo,
            "Titulo" => fuente ?? TipografiaInterfaz.Nombre,
            _ => TipografiaInterfaz.Detalle
        };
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
        if (spritePestania == null) { spritePestania = LibroUI.Arte("Solapa"); }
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
    public void OnPointerEnter(PointerEventData e) { sobre = true; LibroUI.Sonar("Roce"); Pintar(); }
    public void OnPointerExit(PointerEventData e) { sobre = false; Pintar(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && alClic != null) { LibroUI.Sonar("Pulso"); alClic(); }
    }
}

// Fila de la lista: icono con marco de rareza, nombre, tipo y el motivo si no se puede equipar.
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
    private TextMeshProUGUI derecha;
    private TextMeshProUGUI cantidad;
    private static readonly Color ColorFilaNormal = new Color(0f, 0f, 0f, 0f);
    private static readonly Color ColorFilaSobre = new Color(0.79f, 0.66f, 0.42f, 0.12f);
    private bool sobre;

    internal static InventarioFila Crear(Transform padre, InventarioVentana ventana, TMP_FontAsset fuente, float ancho, float alto)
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

        f.nombre = InventarioVentana.Texto("Nombre", rt, string.Empty, 17f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, fuente, 72f, 11f, ancho - 72f - 200f, 22f);
        f.tipo = InventarioVentana.Texto("Tipo", rt, string.Empty, 12.5f, InventarioVentana.ColorApagado, TextAlignmentOptions.TopLeft, FontStyles.Normal, fuente, 72f, 33f, ancho - 72f - 200f, 18f);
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
        icono.sprite = item.IconoVisible;
        Boton.SetOscurecido(!equipable);

        nombre.text = texto.NombreFila;
        tipo.text = texto.meta;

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
        if(Equipable)SonidoInterfaz.Pedir("Roce");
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
        SonidoInterfaz.Pedir("Pulso");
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
        string nombre = idioma == 1 ? TextosEquipoZh.Z("INVENTORY") : idioma == 2 ? "INVENTÁRIO" : "INVENTARIO";
        texto.text = nombre + "  <size=75%><color=" + (cantidad > capacidad ? "#f07a7a" : "#c9a86a") + ">" + cantidad + "/" + capacidad + "</color></size>";
    }
}


internal sealed class ComparacionAlforjas:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerClickHandler
{
    internal btnItemInventario boton;
    internal System.Action equipar;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && e.clickCount == 2
            && TryGetComponent<Button>(out var fila) && fila.IsActive() && fila.IsInteractable())
            equipar?.Invoke();
    }
    public void OnPointerEnter(PointerEventData e){if(boton)boton.HoverItem(1);}
    public void OnPointerExit(PointerEventData e){if(boton)boton.HoverItem(0);}
    void OnDisable(){if(TooltipItems.Instance)TooltipItems.Instance.HideTooltip();}
}
