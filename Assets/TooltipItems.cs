using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TooltipItems: MonoBehaviour
{
    public static TooltipItems Instance;

    public GameObject tooltipObject;
    public TextMeshProUGUI tooltipText;
    private UIFadeSlide tooltipAnim;
    private readonly List<Transform> elementosVisualesBase = new List<Transform>();
    private readonly List<GameObject> tooltipsHabilidad = new List<GameObject>();
    private readonly List<Vector2> tamanosFondosHabilidad = new List<Vector2>();
    private readonly List<Vector2> tamanosTextosHabilidad = new List<Vector2>();
    private readonly List<GameObject> tooltipsHabilidadFlotantes = new List<GameObject>();
    private readonly List<Vector2> tamanosFondosHabilidadFlotantes = new List<Vector2>();
    private readonly List<Vector2> tamanosTextosHabilidadFlotantes = new List<Vector2>();
    private GameObject contenedorTooltipsHabilidadFlotantes;
    private TMP_SpriteAsset iconosCombateSpriteAsset;
    private const float EscalaTooltipHabilidad = 0.8f;
    private const float EscalaTooltipHabilidadFlotante = EscalaTooltipHabilidad * 0.85f;
    private const float MultiplicadorAnchoTooltipHabilidadFlotante = 1.12f;
    private const float SeparacionTooltips = 12f;
    private const float PaddingVerticalTooltipHabilidad = 56f;
    private const float AltoMinimoTooltipHabilidad = 220f;

    private const float AnchoColumna = 316f;
    private const float MargenFicha = 32f;
    private const float SeparacionColumnas = 24f;
    private const float InicioColumnasComparadas = 80f;
    private static readonly Color Bronce = new Color(0.79f, 0.66f, 0.42f);
    private static readonly Color Tinta = new Color(0.90f, 0.87f, 0.81f);
    private static readonly Color MetalOscuro = new Color(0.23f, 0.19f, 0.13f);
    private static readonly Color FondoFicha = new Color(0.018f, 0.016f, 0.016f);
    private static readonly Color FondoSeccion = new Color(0.057f, 0.044f, 0.032f, 0.88f);

    private RectTransform ficha;
    private RectTransform fondoHabilidades;
    private RectTransform divisor;
    private RectTransform divisorCompartidas;
    private RectTransform bandaComparacion;
    private RectTransform divisorCabecera;
    private TextMeshProUGUI tituloComparacion;
    private TextMeshProUGUI tituloCompartidas;
    private Image velo;
    private Canvas canvasFicha;
    private CanvasGroup grupoTooltip;
    private RectTransform origenFicha;
    private Vector2 puntoFicha;
    private Vector2 tamanoPantalla;
    private float proporcionBase = 1f;

    private sealed class ColumnaItem
    {
        public RectTransform raiz;
        public Image rareza;
        public Image icono;
        public Image retrato;
        public TextMeshProUGUI etiqueta;
        public TextMeshProUGUI propietario;
        public TextMeshProUGUI texto;
        public TextMeshProUGUI tituloHabilidades;
    }

    private ColumnaItem columnaPrincipal;
    private ColumnaItem columnaEquipada;
    private static readonly Vector2 OffsetSeguimientoBase = new Vector2(14f, -18f);
    private const float MargenPantalla = 16f;
    private const float MargenOrigen = 32f;
    private readonly Vector3[] esquinasTmp = new Vector3[4];

    void Awake()
    {
        Instance = this;
        if (tooltipObject == null) { return; }

        iconosCombateSpriteAsset = Resources.Load<TMP_SpriteAsset>(
            "Imagenes/RecursosSprites/IconosTextoCombate/ICONOS_COMBATE");
        // Los iconos de estadisticas del tooltip usan el mismo asset que las habilidades: se normalizan sus metricas (una sola vez).
        TextoIconosCombate.NormalizarSpriteAsset(iconosCombateSpriteAsset);
        // Canvas propio: el tooltip de un item se dibuja siempre por encima de las ventanas (inventario, tienda).
        Canvas canvasTooltip = tooltipObject.GetComponent<Canvas>();
        if (canvasTooltip == null) { canvasTooltip = tooltipObject.AddComponent<Canvas>(); }
        canvasTooltip.overrideSorting = true;
        canvasTooltip.sortingOrder = 30;
        canvasFicha = canvasTooltip;

        // El tooltip no debe interceptar el mouse: si cubre el item que se esta mirando, el item pierde el hover y el tooltip parpadea.
        grupoTooltip = tooltipObject.GetComponent<CanvasGroup>();
        if (grupoTooltip == null) { grupoTooltip = tooltipObject.AddComponent<CanvasGroup>(); }
        grupoTooltip.blocksRaycasts = false;
        grupoTooltip.interactable = false;

        foreach (Transform hijo in tooltipObject.transform) { elementosVisualesBase.Add(hijo); }

        tooltipAnim = UIFadeSlideUtility.Ensure(tooltipObject);
        if (tooltipAnim != null)
        {
            tooltipAnim.SetDurations(0.14f, 0.14f);
            tooltipAnim.SetOffsets(new Vector2(0f, -10f), new Vector2(0f, -8f));
            tooltipAnim.SetFollowMouse(true, new Vector2(14f, -18f));
            tooltipAnim.HideImmediate();
        }
        else
        {
            tooltipObject.SetActive(false);
        }
    }

    public void ShowTooltip(string content, Vector3 position, Item item = null,
        float escalaTooltipHabilidad = EscalaTooltipHabilidad, RectTransform origen = null)
    {
        if (tooltipObject == null || tooltipText == null) { return; }
        if (item != null)
        {
            MostrarFicha(content, position, item, null, null, null, escalaTooltipHabilidad, origen);
            return;
        }

        if (ficha != null) { ficha.gameObject.SetActive(false); }
        foreach (Transform visual in elementosVisualesBase) { visual.gameObject.SetActive(true); }
        tooltipText.text = Traducir(content);
        if (tooltipAnim != null) { tooltipAnim.SetFollowMouse(true, OffsetSeguimientoBase); }
        ActualizarVelo();
        UIFadeSlideUtility.ShowAt(tooltipObject, position);
    }


    // Resultados usa la ficha de objeto (con atlas), no el tooltip genérico de estadísticas.
    public bool MostrarRecompensa(Item item, Vector3 posicion, RectTransform origen)
    {
        if (item == null || tooltipObject == null || tooltipText == null) return false;
        string contenido = ItemTooltipFormatter.ConstruirTooltip(item, iconos: iconosCombateSpriteAsset != null);
        if (iconosCombateSpriteAsset != null)
        {
            contenido = System.Text.RegularExpressions.Regex.Replace(contenido,
                @"(?:<size=[^>]+>)?<sprite\s+name=""([^""]+)"">(?:</size>)? *", coincidencia =>
                {
                    int hash = TMP_TextUtilities.GetHashCode(coincidencia.Groups[1].Value);
                    var atlas = TMP_SpriteAsset.SearchForSpriteByHashCode(iconosCombateSpriteAsset, hash, true, out int indice);
                    return atlas != null && indice >= 0 ? coincidencia.Value : string.Empty;
                });
        }
        ShowTooltip(contenido, posicion, item, origen: origen);
        return true;
    }

    public void ShowTooltipComparado(string content, string contentEquipado, Vector3 position,
        Item item = null, Item itemEquipado = null, Personaje duenoEquipado = null, RectTransform origen = null)
    {
        if (tooltipObject == null || tooltipText == null) { return; }
        MostrarFicha(content, position, item, contentEquipado, itemEquipado, duenoEquipado, EscalaTooltipHabilidad, origen);
    }

    public void HideTooltip()
    {
        UIFadeSlideUtility.Hide(tooltipObject);
    }

    public void MostrarTooltipsHabilidadesFlotantesSobre(RectTransform referencia, Item item)
    {
        OcultarTooltipsHabilidadesFlotantes();
        if (referencia == null || item == null || tooltipObject == null)
        {
            return;
        }

        List<string> contenidos = ItemTooltipFormatter.ConstruirTooltipsHabilidades(item);
        if (contenidos.Count == 0)
        {
            return;
        }

        RectTransform contenedorRect = ObtenerContenedorTooltipsHabilidadFlotantes(referencia);
        if (contenedorRect == null)
        {
            return;
        }

        PosicionarContenedorADerechaDeReferencia(contenedorRect, referencia);
        float bordeInferior = 0f;
        for (int i = 0; i < contenidos.Count; i++)
        {
            GameObject panel = i < tooltipsHabilidadFlotantes.Count
                ? tooltipsHabilidadFlotantes[i]
                : CrearTooltipHabilidadFlotante(contenedorRect);
            if (panel == null)
            {
                continue;
            }

            Vector2 tamanoFondo = tamanosFondosHabilidadFlotantes[i];
            Vector2 tamanoTexto = tamanosTextosHabilidadFlotantes[i];
            tamanoFondo.x *= MultiplicadorAnchoTooltipHabilidadFlotante;
            tamanoTexto.x *= MultiplicadorAnchoTooltipHabilidadFlotante;
            AjustarTooltipHabilidad(panel, contenidos[i], tamanoFondo, tamanoTexto);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            float anchoEscalado = panelRect.sizeDelta.x * EscalaTooltipHabilidadFlotante;
            float altoEscalado = panelRect.sizeDelta.y * EscalaTooltipHabilidadFlotante;
            panelRect.anchoredPosition = new Vector2(anchoEscalado * 0.5f, bordeInferior);
            bordeInferior += altoEscalado + SeparacionTooltips;
            panel.SetActive(true);
        }

        contenedorRect.gameObject.SetActive(true);
        contenedorRect.SetAsLastSibling();
    }

    public void OcultarTooltipsHabilidadesFlotantes()
    {
        for (int i = 0; i < tooltipsHabilidadFlotantes.Count; i++)
        {
            tooltipsHabilidadFlotantes[i].SetActive(false);
        }

        if (contenedorTooltipsHabilidadFlotantes != null)
        {
            contenedorTooltipsHabilidadFlotantes.SetActive(false);
        }
    }

    private static string Traducir(string texto)
    {
        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }

    private static string TextoFicha(string es, string en, string pt)
    {
        int idioma = CatalogoModificadoresArma.IdiomaActual();
        return idioma == 1 ? TextosEquipoZh.Z(en) : idioma == 2 ? pt : es;
    }

    private void CrearFicha()
    {
        RectTransform raiz = (RectTransform)tooltipObject.transform;
        ficha = InventarioVentana.Rect("FichaItem", raiz, 0f, 0f, 1f, 1f);
        ficha.anchorMin = ficha.anchorMax = raiz.pivot;
        ficha.anchoredPosition = Vector2.zero;
        proporcionBase = Mathf.Abs(raiz.localScale.y) / Mathf.Max(0.01f, Mathf.Abs(raiz.localScale.x));

        Image arte = CrearRecuadro("Marco", ficha, FondoFicha).GetComponent<Image>();
        arte.sprite = Resources.Load<Sprite>("MarcoFichaItem");
        if (arte.sprite != null)
        {
            arte.color = Color.white;
            arte.type = Image.Type.Sliced;
            arte.pixelsPerUnitMultiplier = 4f;
        }
        InventarioVentana.Estirar(arte.rectTransform);

        fondoHabilidades = CrearRecuadro("SeccionHabilidades", ficha, FondoSeccion);
        bandaComparacion = CrearRecuadro("CabeceraComparacion", ficha, FondoSeccion);
        divisorCabecera = CrearRecuadro("DivisorCabecera", ficha, MetalOscuro);
        divisor = CrearRecuadro("DivisorComparacion", ficha, MetalOscuro);
        divisorCompartidas = CrearRecuadro("DivisorCompartidas", ficha, MetalOscuro);
        tituloComparacion = CrearTexto("Comparacion", ficha, 19f, Bronce, TextAlignmentOptions.Center);
        tituloComparacion.characterSpacing = 1f;
        columnaPrincipal = CrearColumna("Item", ficha);
        columnaEquipada = CrearColumna("Equipado", ficha);
        tituloCompartidas = CrearTexto("HabilidadesCompartidas", ficha, 14f, Bronce, TextAlignmentOptions.Center);

        Canvas raizCanvas = canvasFicha.rootCanvas;
        RectTransform rectVelo = CrearRecuadro("VeloTooltipItems", raizCanvas.transform, Color.clear);
        InventarioVentana.Estirar(rectVelo);
        Canvas canvasVelo = rectVelo.gameObject.AddComponent<Canvas>();
        canvasVelo.overrideSorting = true;
        canvasVelo.sortingLayerID = canvasFicha.sortingLayerID;
        canvasVelo.sortingOrder = canvasFicha.sortingOrder - 1;
        velo = rectVelo.GetComponent<Image>();
        velo.gameObject.SetActive(false);
    }

    private ColumnaItem CrearColumna(string nombre, RectTransform padre)
    {
        RectTransform raiz = InventarioVentana.Rect(nombre, padre, 0f, 0f, AnchoColumna, 0f);
        Image icono = CrearRecuadro("Icono", raiz, Color.white).GetComponent<Image>();
        icono.preserveAspect = true;
        Image retrato = CrearRecuadro("Retrato", raiz, Color.white).GetComponent<Image>();
        FichaPersonajeCampania.AplicarFiltro(retrato);
        retrato.preserveAspect = true;
        return new ColumnaItem
        {
            raiz = raiz,
            rareza = CrearRecuadro("Rareza", raiz, Color.white).GetComponent<Image>(),
            icono = icono,
            retrato = retrato,
            etiqueta = CrearTexto("Etiqueta", raiz, 13f, Bronce, TextAlignmentOptions.MidlineLeft),
            propietario = CrearTexto("Propietario", raiz, 12f, Tinta, TextAlignmentOptions.MidlineLeft),
            texto = CrearTexto("Descripcion", raiz, 16f, Tinta, TextAlignmentOptions.TopLeft),
            tituloHabilidades = CrearTexto("TituloHabilidades", raiz, 14f, Bronce, TextAlignmentOptions.Center)
        };
    }

    private static RectTransform CrearRecuadro(string nombre, Transform padre, Color color)
    {
        RectTransform rect = InventarioVentana.Rect(nombre, padre, 0f, 0f, 0f, 0f);
        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return rect;
    }

    private TextMeshProUGUI CrearTexto(string nombre, Transform padre, float tamano, Color color, TextAlignmentOptions alineacion)
    {
        TextMeshProUGUI texto = InventarioVentana.Texto(nombre, padre, string.Empty, tamano, color,
            alineacion, FontStyles.Normal, tooltipText.font, 0f, 0f, 0f, 0f);
        texto.spriteAsset = iconosCombateSpriteAsset;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.overflowMode = TextOverflowModes.Overflow;
        return texto;
    }

    private void MostrarFicha(string contenido, Vector3 posicion, Item item, string contenidoEquipado,
        Item equipado, Personaje dueno, float escalaHabilidad, RectTransform origen)
    {
        if (!tooltipObject.activeSelf) { tooltipObject.SetActive(true); }
        if (ficha == null) { CrearFicha(); }
        ficha.gameObject.SetActive(true);

        bool compara = !string.IsNullOrEmpty(contenidoEquipado);
        float ancho = MargenFicha * 2f + AnchoColumna * (compara ? 2f : 1f) + (compara ? SeparacionColumnas : 0f);
        float cabecera = compara ? InicioColumnasComparadas : MargenFicha;
        tituloComparacion.gameObject.SetActive(compara);
        bandaComparacion.gameObject.SetActive(compara);
        divisorCabecera.gameObject.SetActive(compara);
        tituloComparacion.text = TextoFicha("COMPARACIÓN DE EQUIPO", "EQUIPMENT COMPARISON", "COMPARAÇÃO DE EQUIPAMENTO");
        InventarioVentana.Anclar(tituloComparacion.rectTransform, MargenFicha, 25f, ancho - MargenFicha * 2f, 30f);
        InventarioVentana.Anclar(bandaComparacion, MargenFicha, 20f, ancho - MargenFicha * 2f, 44f);
        InventarioVentana.Anclar(divisorCabecera, MargenFicha, 65f, ancho - MargenFicha * 2f, 1f);

        float xDerecha = MargenFicha + AnchoColumna + SeparacionColumnas;
        float altoIzquierda = LlenarColumna(columnaPrincipal, contenido, item, null, MargenFicha, cabecera,
            compara ? TextoFicha("ÍTEM SEÑALADO", "HOVERED ITEM", "ITEM EM DESTAQUE") : string.Empty);
        columnaEquipada.raiz.gameObject.SetActive(compara);
        float altoDerecha = compara ? LlenarColumna(columnaEquipada, contenidoEquipado, equipado, dueno,
            xDerecha, cabecera, TextoFicha("EQUIPADO", "EQUIPPED", "EQUIPADO")) : 0f;
        float inicioHabilidades = cabecera + Mathf.Max(altoIzquierda, altoDerecha) + 10f;

        List<string> propias = ItemTooltipFormatter.ConstruirTooltipsHabilidades(item);
        List<string> otras = ItemTooltipFormatter.ConstruirTooltipsHabilidades(equipado);
        List<string> compartidas = new List<string>();
        for (int i = 0; i < propias.Count;)
        {
            int coincidencia = otras.IndexOf(propias[i]);
            if (coincidencia < 0) { i++; continue; }
            compartidas.Add(propias[i]);
            propias.RemoveAt(i);
            otras.RemoveAt(coincidencia);
        }

        int indice = 0;
        float izquierda = ColocarHabilidades(propias, columnaPrincipal.tituloHabilidades, MargenFicha,
            AnchoColumna, inicioHabilidades, escalaHabilidad, ref indice);
        float derecha = ColocarHabilidades(otras, columnaEquipada.tituloHabilidades, xDerecha,
            AnchoColumna, inicioHabilidades, escalaHabilidad, ref indice);
        float finColumnas = Mathf.Max(izquierda, derecha);
        float final = ColocarHabilidades(compartidas, tituloCompartidas, MargenFicha,
            ancho - MargenFicha * 2f, finColumnas, escalaHabilidad, ref indice);
        for (int i = indice; i < tooltipsHabilidad.Count; i++) { tooltipsHabilidad[i].SetActive(false); }

        fondoHabilidades.gameObject.SetActive(indice > 0);
        float margenHabilidades = MargenFicha - 8f;
        InventarioVentana.Anclar(fondoHabilidades, margenHabilidades, inicioHabilidades,
            ancho - margenHabilidades * 2f, final - inicioHabilidades);
        divisorCompartidas.gameObject.SetActive(compartidas.Count > 0 && finColumnas > inicioHabilidades);
        InventarioVentana.Anclar(divisorCompartidas, MargenFicha, finColumnas, ancho - MargenFicha * 2f, 1f);
        divisor.gameObject.SetActive(compara);
        InventarioVentana.Anclar(divisor, xDerecha - SeparacionColumnas * 0.5f, cabecera, 1f, finColumnas - cabecera);
        ficha.sizeDelta = new Vector2(ancho, final + MargenFicha);
        foreach (Transform visual in elementosVisualesBase) { visual.gameObject.SetActive(false); }

        origenFicha = origen;
        puntoFicha = posicion;
        if (tooltipAnim != null) { tooltipAnim.SetFollowMouse(false, Vector2.zero); }
        UIFadeSlideUtility.ShowAt(tooltipObject, PosicionarFicha());
        ActualizarVelo();
    }

    private float LlenarColumna(ColumnaItem columna, string contenido, Item item, Personaje dueno,
        float x, float y, string etiqueta)
    {
        bool cabeceraVisible = !string.IsNullOrEmpty(etiqueta);
        float yDescripcion = cabeceraVisible ? 42f : 5f;
        InventarioVentana.Anclar(columna.raiz, x, y, AnchoColumna, 0f);
        columna.etiqueta.text = etiqueta;
        columna.etiqueta.gameObject.SetActive(cabeceraVisible);
        InventarioVentana.Anclar(columna.etiqueta.rectTransform, 0f, 0f, 144f, 30f);

        // El retrato y su nombre se mantienen dentro de la cabecera de la columna equipada.
        columna.retrato.sprite = dueno != null ? dueno.spRetrato : null;
        columna.retrato.enabled = columna.retrato.sprite != null;
        InventarioVentana.Anclar(columna.retrato.rectTransform, AnchoColumna - 161f, 0f, 30f, 30f);
        columna.propietario.gameObject.SetActive(dueno != null);
        if (dueno != null)
        {
            string clase = Traducir(Equipo.ObtenerTextoClase(dueno.IDClase));
            columna.propietario.text = "<b>" + dueno.sNombre + "</b>\n"
                + TextoFicha("Nivel ", "Level ", "Nível ") + Mathf.Max(1, (int)dueno.fNivelActual) + " · " + clase;
            columna.propietario.overflowMode = TextOverflowModes.Ellipsis;
            InventarioVentana.Anclar(columna.propietario.rectTransform, AnchoColumna - 124f, 0f, 124f, 32f);
        }

        columna.rareza.color = item != null ? ItemTooltipFormatter.ObtenerColorBarraRareza(item.iRareza) : MetalOscuro;
        InventarioVentana.Anclar(columna.rareza.rectTransform, 0f, yDescripcion - 4f, AnchoColumna, 2f);
        columna.icono.sprite = item != null ? item.IconoVisible : null;
        columna.icono.enabled = columna.icono.sprite != null;
        InventarioVentana.Anclar(columna.icono.rectTransform, 0f, yDescripcion + 4f, 36f, 36f);

        float inicioTexto = columna.icono.enabled ? 45f : 0f;
        float anchoTexto = AnchoColumna - inicioTexto;
        columna.texto.text = Traducir(contenido);
        float alto = Mathf.Max(42f, columna.texto.GetPreferredValues(columna.texto.text, anchoTexto, Mathf.Infinity).y + 5f);
        InventarioVentana.Anclar(columna.texto.rectTransform, inicioTexto, yDescripcion + 3f, anchoTexto, alto);
        return yDescripcion + alto + 3f;
    }

    private float ColocarHabilidades(List<string> descripciones, TextMeshProUGUI titulo, float x,
        float ancho, float y, float escala, ref int indice)
    {
        titulo.gameObject.SetActive(descripciones.Count > 0);
        if (descripciones.Count == 0) { return y; }

        bool compartida = titulo == tituloCompartidas;
        titulo.text = compartida
            ? TextoFicha("HABILIDAD COMPARTIDA", "SHARED GRANTED ABILITY", "HABILIDADE COMPARTILHADA")
            : TextoFicha("HABILIDAD OTORGADA", "GRANTED ABILITY", "HABILIDADE CONCEDIDA");
        if (descripciones.Count > 1)
        {
            titulo.text = compartida
                ? TextoFicha("HABILIDADES COMPARTIDAS", "SHARED GRANTED ABILITIES", "HABILIDADES COMPARTILHADAS")
                : TextoFicha("HABILIDADES OTORGADAS", "GRANTED ABILITIES", "HABILIDADES CONCEDIDAS");
        }
        Vector2 origenTitulo = compartida ? Vector2.zero : ((RectTransform)titulo.transform.parent).anchoredPosition;
        InventarioVentana.Anclar(titulo.rectTransform, x - origenTitulo.x, y + origenTitulo.y + 3f, ancho, 25f);

        int porFila = compartida && descripciones.Count > 1 ? 2 : 1;
        float celda = ancho / porFila;
        float altoFila = 0f;
        y += 30f;
        for (int i = 0; i < descripciones.Count; i++, indice++)
        {
            GameObject panel = indice < tooltipsHabilidad.Count ? tooltipsHabilidad[indice] : CrearHabilidadIntegrada();
            panel.SetActive(true);
            RectTransform rect = (RectTransform)panel.transform;
            AjustarTooltipHabilidad(panel, descripciones[i], tamanosFondosHabilidad[indice], tamanosTextosHabilidad[indice]);

            float escalaFinal = Mathf.Min(escala, (celda - 10f) / Mathf.Max(1f, rect.rect.width));
            rect.localScale = new Vector3(escalaFinal, escalaFinal * proporcionBase, 1f);
            Vector2 tamano = rect.sizeDelta;
            int columna = i % porFila;
            float centro = columna == 0 && i == descripciones.Count - 1 ? ancho * 0.5f : celda * (columna + 0.5f);
            InventarioVentana.Anclar(rect, x + centro - tamano.x * escalaFinal * 0.5f,
                y, tamano.x, tamano.y);
            altoFila = Mathf.Max(altoFila, tamano.y * rect.localScale.y);
            if ((i + 1) % porFila == 0 || i == descripciones.Count - 1)
            {
                y += altoFila + 9f;
                altoFila = 0f;
            }
        }
        return y;
    }

    private GameObject CrearHabilidadIntegrada()
    {
        GameObject panel = CrearPanelHabilidad(ficha, "HabilidadOtorgada");
        Image fondo = panel.GetComponentInChildren<Image>(true);
        TextMeshProUGUI texto = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        tamanosFondosHabilidad.Add(fondo != null ? fondo.rectTransform.sizeDelta : Vector2.zero);
        tamanosTextosHabilidad.Add(texto != null ? texto.rectTransform.sizeDelta : Vector2.zero);
        tooltipsHabilidad.Add(panel);
        return panel;
    }

    private Vector2 PosicionarFicha()
    {
        Canvas raiz = canvasFicha.rootCanvas;
        Camera camara = raiz.renderMode == RenderMode.ScreenSpaceOverlay ? null : raiz.worldCamera;
        Rect pantalla = raiz.pixelRect;
        tamanoPantalla = pantalla.size;
        ficha.localScale = new Vector3(1f, 1f / Mathf.Max(0.01f, proporcionBase), 1f);
        Rect limitesFicha = LimitesPantalla(ficha, camara);
        Vector2 espacio = pantalla.size - Vector2.one * (MargenPantalla * 2f);
        float escala = Mathf.Min(1f, espacio.x / Mathf.Max(1f, limitesFicha.width), espacio.y / Mathf.Max(1f, limitesFicha.height));

        Rect origen = origenFicha != null ? LimitesPantalla(origenFicha, camara) : new Rect(puntoFicha, Vector2.zero);
        float libreDerecha = pantalla.xMax - MargenPantalla - origen.xMax - MargenOrigen;
        float libreIzquierda = origen.xMin - MargenOrigen - pantalla.xMin - MargenPantalla;
        float libreLateral = Mathf.Max(libreDerecha, libreIzquierda);
        float ancho = limitesFicha.width * escala;
        if (origenFicha != null && libreLateral < ancho && libreLateral >= ancho * 0.84f)
        {
            escala *= libreLateral / ancho;
        }
        ficha.localScale *= Mathf.Max(0.01f, escala);

        Vector2 tamano = limitesFicha.size * escala;
        float x = libreDerecha >= tamano.x ? origen.xMax + MargenOrigen : origen.xMin - MargenOrigen - tamano.x;
        float arriba = puntoFicha.y + tamano.y * 0.38f;
        if (libreDerecha < tamano.x && libreIzquierda < tamano.x)
        {
            float sobre = pantalla.yMax - MargenPantalla - origen.yMax - MargenOrigen;
            float debajo = origen.yMin - MargenOrigen - pantalla.yMin - MargenPantalla;
            if (sobre >= tamano.y || debajo >= tamano.y)
            {
                x = origen.center.x - tamano.x * 0.5f;
                arriba = sobre >= tamano.y ? origen.yMax + MargenOrigen + tamano.y : origen.yMin - MargenOrigen;
            }
            else
            {
                x = libreDerecha >= libreIzquierda ? pantalla.xMax - MargenPantalla - tamano.x : pantalla.xMin + MargenPantalla;
            }
        }
        return new Vector2(
            Mathf.Clamp(x, pantalla.xMin + MargenPantalla, pantalla.xMax - MargenPantalla - tamano.x),
            Mathf.Clamp(arriba, pantalla.yMin + MargenPantalla + tamano.y, pantalla.yMax - MargenPantalla));
    }

    private Rect LimitesPantalla(RectTransform rect, Camera camara)
    {
        rect.GetWorldCorners(esquinasTmp);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(camara, esquinasTmp[0]);
        Vector2 max = min;
        for (int i = 1; i < esquinasTmp.Length; i++)
        {
            Vector2 punto = RectTransformUtility.WorldToScreenPoint(camara, esquinasTmp[i]);
            min = Vector2.Min(min, punto);
            max = Vector2.Max(max, punto);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void ActualizarVelo()
    {
        if (velo == null) { return; }
        bool visible = ficha.gameObject.activeInHierarchy;
        velo.gameObject.SetActive(visible);
        if (visible) { velo.color = new Color(0f, 0f, 0f, grupoTooltip.alpha * 0.44f); }
    }

    private RectTransform ObtenerContenedorTooltipsHabilidadFlotantes(RectTransform referencia)
    {
        Canvas canvas = referencia.GetComponentInParent<Canvas>();
        RectTransform padre = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (padre == null)
        {
            return null;
        }

        if (contenedorTooltipsHabilidadFlotantes == null)
        {
            contenedorTooltipsHabilidadFlotantes = new GameObject("TooltipsHabilidadMercader", typeof(RectTransform));
            RectTransform rect = contenedorTooltipsHabilidadFlotantes.GetComponent<RectTransform>();
            rect.SetParent(padre, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = Vector2.zero;
            contenedorTooltipsHabilidadFlotantes.SetActive(false);
        }
        else if (contenedorTooltipsHabilidadFlotantes.transform.parent != padre)
        {
            contenedorTooltipsHabilidadFlotantes.transform.SetParent(padre, false);
        }

        return contenedorTooltipsHabilidadFlotantes.GetComponent<RectTransform>();
    }

    private void PosicionarContenedorADerechaDeReferencia(RectTransform contenedor, RectTransform referencia)
    {
        Vector3[] esquinas = new Vector3[4];
        referencia.GetWorldCorners(esquinas);
        Vector3 centroDerecha = (esquinas[2] + esquinas[3]) * 0.5f;
        Canvas canvas = referencia.GetComponentInParent<Canvas>();
        Camera camara = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 puntoPantalla = RectTransformUtility.WorldToScreenPoint(camara, centroDerecha);
        RectTransform padre = contenedor.parent as RectTransform;
        if (padre != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, puntoPantalla, camara, out Vector2 posicionLocal))
        {
            contenedor.anchoredPosition = posicionLocal + new Vector2(SeparacionTooltips, 0f);
        }
    }

    private GameObject CrearTooltipHabilidadFlotante(RectTransform contenedor)
    {
        GameObject panel = CrearPanelHabilidad(contenedor, "TooltipAbilityMerchant");
        if (panel == null)
        {
            return null;
        }

        Image fondo = panel.GetComponentInChildren<Image>(true);
        TextMeshProUGUI texto = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        tooltipsHabilidadFlotantes.Add(panel);
        tamanosFondosHabilidadFlotantes.Add(fondo != null ? fondo.rectTransform.sizeDelta : Vector2.zero);
        tamanosTextosHabilidadFlotantes.Add(texto != null ? texto.rectTransform.sizeDelta : Vector2.zero);
        panel.SetActive(false);
        return panel;
    }

    private GameObject CrearPanelHabilidad(Transform padre, string nombre)
    {
        if (padre == null)
        {
            return null;
        }

        GameObject panel = new GameObject(nombre, typeof(RectTransform));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.SetParent(padre, false);
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.localScale = Vector3.one * EscalaTooltipHabilidadFlotante;

        for (int i = 0; i < elementosVisualesBase.Count; i++)
        {
            GameObject copia = Instantiate(elementosVisualesBase[i].gameObject, panelRect);
            RectTransform copiaRect = copia.GetComponent<RectTransform>();
            if (copiaRect == null)
            {
                continue;
            }

            copia.SetActive(true);
            copiaRect.anchorMin = new Vector2(0.5f, 0.5f);
            copiaRect.anchorMax = new Vector2(0.5f, 0.5f);
            copiaRect.pivot = new Vector2(0.5f, 0.5f);
            copiaRect.anchoredPosition = Vector2.zero;
        }

        TextMeshProUGUI texto = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto != null && iconosCombateSpriteAsset != null)
        {
            texto.spriteAsset = iconosCombateSpriteAsset;
        }

        return panel;
    }

    private void AjustarTooltipHabilidad(GameObject panel, string contenido, Vector2 tamanoFondoBase, Vector2 tamanoTextoBase)
    {
        TextMeshProUGUI texto = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        Image fondo = panel.GetComponentInChildren<Image>(true);
        if (texto == null || fondo == null)
        {
            return;
        }

        texto.text = TRADU.i != null ? TRADU.i.Traducir(contenido) : contenido;
        RectTransform textoRect = texto.rectTransform;
        RectTransform fondoRect = fondo.rectTransform;
        fondoRect.sizeDelta = tamanoFondoBase;
        textoRect.sizeDelta = tamanoTextoBase;
        texto.lineSpacing = -15f;
        texto.paragraphSpacing = 0f;
        texto.ForceMeshUpdate();
        float anchoTexto = Mathf.Max(1f, textoRect.rect.width);
        float altoPreferido = texto.GetPreferredValues(texto.text, anchoTexto, Mathf.Infinity).y;
        float altoTextoVisual = altoPreferido * Mathf.Abs(textoRect.localScale.y);
        float altoPanel = Mathf.Max(AltoMinimoTooltipHabilidad, altoTextoVisual + PaddingVerticalTooltipHabilidad);

        fondoRect.sizeDelta = new Vector2(tamanoFondoBase.x, altoPanel);
        textoRect.sizeDelta = new Vector2(tamanoTextoBase.x, altoPreferido);
        panel.GetComponent<RectTransform>().sizeDelta = new Vector2(fondoRect.rect.width, altoPanel);
    }

    void LateUpdate()
    {
        ActualizarVelo();
        if (ficha != null && ficha.gameObject.activeInHierarchy && canvasFicha.rootCanvas.pixelRect.size != tamanoPantalla)
        {
            UIFadeSlideUtility.ShowAt(tooltipObject, PosicionarFicha());
        }
    }

    private void OnDisable()
    {
        if (velo != null) { velo.gameObject.SetActive(false); }
    }

    private void OnDestroy()
    {
        if (velo != null) { Destroy(velo.gameObject); }
    }

 }

