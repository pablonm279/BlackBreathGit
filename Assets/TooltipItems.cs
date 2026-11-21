using System.Collections;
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
    private GameObject tooltipEquipadoObject;
    private TextMeshProUGUI tooltipEquipadoText;
    private readonly List<Transform> elementosVisualesBase = new List<Transform>();
    private readonly List<GameObject> tooltipsHabilidad = new List<GameObject>();
    private readonly List<Vector2> tamanosFondosHabilidad = new List<Vector2>();
    private readonly List<Vector2> tamanosTextosHabilidad = new List<Vector2>();
    private readonly List<GameObject> tooltipsHabilidadFlotantes = new List<GameObject>();
    private readonly List<Vector2> tamanosFondosHabilidadFlotantes = new List<Vector2>();
    private readonly List<Vector2> tamanosTextosHabilidadFlotantes = new List<Vector2>();
    private GameObject contenedorTooltipsHabilidadFlotantes;
    private Bounds boundsVisualesBase;
    private TMP_SpriteAsset iconosCombateSpriteAsset;
    private const float EscalaTooltipHabilidad = 0.8f;
    private const float EscalaTooltipHabilidadFlotante = EscalaTooltipHabilidad * 0.85f;
    private const float MultiplicadorAnchoTooltipHabilidadFlotante = 1.12f;
    private const float SeparacionTooltips = 12f;
    private const float PaddingVerticalTooltipHabilidad = 56f;
    private const float AltoMinimoTooltipHabilidad = 220f;

    // Tooltip de items: el fondo crece hacia arriba segun el texto (el borde inferior queda fijo) y lleva una barra de color de rareza.
    private const float PaddingSuperiorItem = 30f;
    private const float PaddingInferiorItem = 41f;
    private const float AltoMaximoItem = 900f;
    private const float AltoBarraRareza = 5f;
    private const float InsetBarraRareza = 46f;
    private const float OffsetBarraRareza = 17f;

    private sealed class PanelItem
    {
        public RectTransform raiz;
        public RectTransform fondo;
        public TextMeshProUGUI texto;
        public Image barra;
    }

    private PanelItem panelPrincipal;
    private PanelItem panelEquipado;
    private Vector2 fondoBaseSize, textoBaseSize, fondoBasePos, textoBasePos;
    private float bordeInferiorBaseY, bordeSuperiorBaseY;
    private Bounds boundsVisualesBaseInicial;
    private TMP_SpriteAsset spriteAssetOriginalTexto;
    private static readonly Vector2 OffsetSeguimientoBase = new Vector2(14f, -18f);
    private const float MargenPantalla = 6f;
    private bool ajustePantallaActivo;
    private readonly Vector3[] esquinasTmp = new Vector3[4];
    private bool autoAjusteFuenteBase;
    private float fuenteMinBase, fuenteMaxBase;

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

        // El tooltip no debe interceptar el mouse: si cubre el item que se esta mirando, el item pierde el hover y el tooltip parpadea.
        CanvasGroup grupoTooltip = tooltipObject.GetComponent<CanvasGroup>();
        if (grupoTooltip == null) { grupoTooltip = tooltipObject.AddComponent<CanvasGroup>(); }
        grupoTooltip.blocksRaycasts = false;
        grupoTooltip.interactable = false;

        RegistrarElementosVisualesBase();
        CrearTooltipEquipado();
        CrearPanelesItem();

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

    public void ShowTooltip(string content, Vector3 position, Item item = null, float escalaTooltipHabilidad = EscalaTooltipHabilidad)
    {
        if (tooltipObject == null) { return; }

        OcultarComparacion();
        string texto = TRADU.i != null ? TRADU.i.Traducir(content) : content;
        ajustePantallaActivo = item != null;
        if (item != null)
        {
            ActualizarLimiteSuperior(AjustarPanelItem(panelPrincipal, texto, item));
        }
        else
        {
            RestaurarPanelBase(panelPrincipal, texto);
            ActualizarLimiteSuperior(bordeSuperiorBaseY);
            if (tooltipAnim != null) { tooltipAnim.SetFollowMouse(true, OffsetSeguimientoBase); }
        }

        MostrarTooltipsHabilidades(item, null, escalaTooltipHabilidad);
        UIFadeSlideUtility.ShowAt(tooltipObject, position);
    }

    public void ShowTooltipComparado(
        string content,
        string contentEquipado,
        Vector3 position,
        Item item = null,
        Item itemEquipado = null)
    {
        if (tooltipObject == null) { return; }

        ajustePantallaActivo = true;
        float limiteSuperior = bordeSuperiorBaseY;
        string texto = TRADU.i != null ? TRADU.i.Traducir(content) : content;
        if (item != null)
        {
            limiteSuperior = Mathf.Max(limiteSuperior, AjustarPanelItem(panelPrincipal, texto, item));
        }
        else
        {
            RestaurarPanelBase(panelPrincipal, texto);
        }

        if (tooltipEquipadoObject != null && tooltipEquipadoText != null)
        {
            string textoEquipado = TRADU.i != null ? TRADU.i.Traducir(contentEquipado) : contentEquipado;
            if (itemEquipado != null)
            {
                limiteSuperior = Mathf.Max(limiteSuperior, AjustarPanelItem(panelEquipado, textoEquipado, itemEquipado));
            }
            else
            {
                RestaurarPanelBase(panelEquipado, textoEquipado);
            }

            tooltipEquipadoObject.SetActive(true);
        }

        ActualizarLimiteSuperior(limiteSuperior);
        MostrarTooltipsHabilidades(item, itemEquipado);
        UIFadeSlideUtility.ShowAt(tooltipObject, position);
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

    private void RegistrarElementosVisualesBase()
    {
        elementosVisualesBase.Clear();
        for (int i = 0; i < tooltipObject.transform.childCount; i++)
        {
            elementosVisualesBase.Add(tooltipObject.transform.GetChild(i));
        }

        boundsVisualesBase = RectTransformUtility.CalculateRelativeRectTransformBounds(tooltipObject.transform);
        boundsVisualesBaseInicial = boundsVisualesBase;

        // Medidas de reposo del fondo y del texto: el tooltip de items las cambia en vivo y las copias de habilidades parten de estas.
        Image fondo = null;
        for (int i = 0; i < elementosVisualesBase.Count && fondo == null; i++)
        {
            fondo = elementosVisualesBase[i].GetComponent<Image>();
        }

        if (fondo != null && tooltipText != null)
        {
            fondoBaseSize = fondo.rectTransform.sizeDelta;
            fondoBasePos = fondo.rectTransform.anchoredPosition;
            textoBaseSize = tooltipText.rectTransform.sizeDelta;
            textoBasePos = tooltipText.rectTransform.anchoredPosition;
            bordeInferiorBaseY = fondoBasePos.y - fondoBaseSize.y * 0.5f;
            bordeSuperiorBaseY = fondoBasePos.y + fondoBaseSize.y * 0.5f;
        }

        spriteAssetOriginalTexto = tooltipText != null ? tooltipText.spriteAsset : null;
        if (tooltipText != null)
        {
            autoAjusteFuenteBase = tooltipText.enableAutoSizing;
            fuenteMinBase = tooltipText.fontSizeMin;
            fuenteMaxBase = tooltipText.fontSizeMax;
        }
    }

    // Enlaza el fondo/texto del tooltip principal y del equipado, les agrega la barra de rareza y deja el autoajuste de fuente listo para textos largos.
    private void CrearPanelesItem()
    {
        if (tooltipText == null || fondoBaseSize == Vector2.zero)
        {
            return;
        }

        panelPrincipal = CrearPanelItem(tooltipObject.transform as RectTransform, tooltipText);
        if (tooltipEquipadoObject != null)
        {
            panelEquipado = CrearPanelItem(tooltipEquipadoObject.transform as RectTransform, tooltipEquipadoText);
        }
    }

    private PanelItem CrearPanelItem(RectTransform raiz, TextMeshProUGUI texto)
    {
        if (raiz == null || texto == null)
        {
            return null;
        }

        Image fondoImg = null;
        for (int i = 0; i < raiz.childCount && fondoImg == null; i++)
        {
            fondoImg = raiz.GetChild(i).GetComponent<Image>();
        }

        if (fondoImg == null)
        {
            return null;
        }

        GameObject barraObj = new GameObject("BarraRareza", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform barraRect = barraObj.GetComponent<RectTransform>();
        barraRect.SetParent(raiz, false);
        barraRect.anchorMin = new Vector2(0.5f, 0.5f);
        barraRect.anchorMax = new Vector2(0.5f, 0.5f);
        barraRect.pivot = new Vector2(0.5f, 0.5f);
        Image barra = barraObj.GetComponent<Image>();
        barra.raycastTarget = false;
        barraObj.SetActive(false);

        return new PanelItem { raiz = raiz, fondo = fondoImg.rectTransform, texto = texto, barra = barra };
    }

    // Deja el panel con sus medidas originales y sin barra (textos que no son items, p. ej. horarios de actividades).
    private void RestaurarPanelBase(PanelItem panel, string contenido)
    {
        if (panel == null)
        {
            if (tooltipText != null) { tooltipText.text = contenido; }
            return;
        }

        RestaurarAjusteFuente(panel.texto);
        panel.texto.spriteAsset = spriteAssetOriginalTexto;
        panel.texto.text = contenido;
        panel.fondo.sizeDelta = fondoBaseSize;
        panel.fondo.anchoredPosition = fondoBasePos;
        panel.texto.rectTransform.sizeDelta = textoBaseSize;
        panel.texto.rectTransform.anchoredPosition = textoBasePos;
        if (panel.barra != null) { panel.barra.gameObject.SetActive(false); }
    }

    // Texto de item: el fondo se estira para que entre todo (borde inferior fijo). Devuelve el borde superior resultante.
    private float AjustarPanelItem(PanelItem panel, string contenido, Item item)
    {
        if (panel == null)
        {
            if (tooltipText != null) { tooltipText.text = contenido; }
            return bordeSuperiorBaseY;
        }

        // TMP solo mide bien si el texto esta activo en la jerarquia (el tooltip puede estar oculto, con alfa 0).
        if (!tooltipObject.activeSelf) { tooltipObject.SetActive(true); }
        if (!panel.raiz.gameObject.activeSelf) { panel.raiz.gameObject.SetActive(true); }

        TextMeshProUGUI texto = panel.texto;
        RectTransform textoRect = texto.rectTransform;
        texto.spriteAsset = iconosCombateSpriteAsset != null ? iconosCombateSpriteAsset : spriteAssetOriginalTexto;
        texto.text = contenido;

        // Se mide a tamano de fuente fijo y con un alto enorme para leer el alto real del texto acomodado al ancho del panel.
        float escalaY = Mathf.Max(0.01f, Mathf.Abs(textoRect.localScale.y));
        texto.enableAutoSizing = false;
        texto.fontSize = fuenteMaxBase;
        textoRect.sizeDelta = new Vector2(textoBaseSize.x, 4000f);
        texto.ForceMeshUpdate();
        float altoTexto = texto.textBounds.size.y + 6f;

        float altoNecesario = altoTexto * escalaY + PaddingSuperiorItem + PaddingInferiorItem;
        float altoFondo = Mathf.Clamp(altoNecesario, fondoBaseSize.y, AltoMaximoItem);
        float altoTextoVisual = altoFondo - PaddingSuperiorItem - PaddingInferiorItem;
        float superior = bordeInferiorBaseY + altoFondo;

        panel.fondo.sizeDelta = new Vector2(fondoBaseSize.x, altoFondo);
        panel.fondo.anchoredPosition = new Vector2(fondoBasePos.x, bordeInferiorBaseY + altoFondo * 0.5f);
        textoRect.sizeDelta = new Vector2(textoBaseSize.x, altoTextoVisual / escalaY);
        textoRect.anchoredPosition = new Vector2(textoBasePos.x, superior - PaddingSuperiorItem - altoTextoVisual * 0.5f);

        if (altoNecesario > AltoMaximoItem)
        {
            // Item con muchisimo texto: se reduce la fuente para que entre en el alto maximo.
            texto.fontSizeMin = 8f;
            texto.fontSizeMax = fuenteMaxBase;
            texto.enableAutoSizing = true;
            texto.ForceMeshUpdate();
        }

        if (panel.barra != null)
        {
            panel.barra.color = ItemTooltipFormatter.ObtenerColorBarraRareza(item != null ? item.iRareza : 0);
            RectTransform barraRect = panel.barra.rectTransform;
            barraRect.sizeDelta = new Vector2(fondoBaseSize.x - InsetBarraRareza * 2f, AltoBarraRareza);
            barraRect.anchoredPosition = new Vector2(fondoBasePos.x, superior - OffsetBarraRareza);
            panel.barra.gameObject.SetActive(true);
        }

        return superior;
    }

    private void RestaurarAjusteFuente(TextMeshProUGUI texto)
    {
        texto.fontSizeMin = fuenteMinBase;
        texto.fontSizeMax = fuenteMaxBase;
        texto.enableAutoSizing = autoAjusteFuenteBase;
    }

    // Las habilidades que se muestran sobre el item se apilan encima del panel mas alto.
    private void ActualizarLimiteSuperior(float superior)
    {
        Vector3 min = boundsVisualesBaseInicial.min;
        Vector3 max = boundsVisualesBaseInicial.max;
        max.y += superior - bordeSuperiorBaseY;
        Bounds nuevo = new Bounds();
        nuevo.SetMinMax(min, max);
        boundsVisualesBase = nuevo;
    }

    // Las copias de habilidades parten siempre de las medidas de reposo, no de las que dejo el ultimo tooltip de item.
    private void RestaurarMedidasBaseEnCopia(GameObject copia)
    {
        Image img = copia.GetComponent<Image>();
        if (img != null && fondoBaseSize != Vector2.zero) { img.rectTransform.sizeDelta = fondoBaseSize; }
        TextMeshProUGUI t = copia.GetComponent<TextMeshProUGUI>();
        if (t != null && textoBaseSize != Vector2.zero) { t.rectTransform.sizeDelta = textoBaseSize; RestaurarAjusteFuente(t); }
    }

    private void CrearTooltipEquipado()
    {
        if (tooltipText == null || tooltipObject.transform.childCount == 0)
        {
            return;
        }

        RectTransform tooltipRect = tooltipObject.GetComponent<RectTransform>();
        if (tooltipRect == null)
        {
            return;
        }

        Bounds boundsVisuales = RectTransformUtility.CalculateRelativeRectTransformBounds(tooltipObject.transform);
        GameObject comparacion = new GameObject("TooltipEquipped", typeof(RectTransform));
        RectTransform comparacionRect = comparacion.GetComponent<RectTransform>();
        comparacionRect.SetParent(tooltipObject.transform, false);
        comparacionRect.anchorMin = tooltipRect.pivot;
        comparacionRect.anchorMax = tooltipRect.pivot;
        comparacionRect.pivot = tooltipRect.pivot;
        comparacionRect.sizeDelta = tooltipRect.rect.size;
        comparacionRect.anchoredPosition = new Vector2(boundsVisuales.size.x + 12f, 0f);

        for (int i = 0; i < elementosVisualesBase.Count; i++)
        {
            Transform original = elementosVisualesBase[i];
            GameObject copia = Instantiate(original.gameObject, comparacionRect);
            if (original == tooltipText.transform)
            {
                tooltipEquipadoText = copia.GetComponent<TextMeshProUGUI>();
            }
        }

        tooltipEquipadoObject = comparacion;
        tooltipEquipadoObject.SetActive(false);
    }

    private void MostrarTooltipsHabilidades(Item item, Item itemSecundario = null, float escala = EscalaTooltipHabilidad)
    {
        OcultarTooltipsHabilidades();
        int indicePanel = 0;
        MostrarTooltipsHabilidadesDeItem(item, boundsVisualesBase.center.x, ref indicePanel, escala);
        if (itemSecundario != null)
        {
            float centroSecundario = boundsVisualesBase.center.x + boundsVisualesBase.size.x + SeparacionTooltips;
            MostrarTooltipsHabilidadesDeItem(itemSecundario, centroSecundario, ref indicePanel, escala);
        }
    }

    private void MostrarTooltipsHabilidadesDeItem(Item item, float centroX, ref int indicePanel, float escala)
    {
        if (item == null)
        {
            return;
        }

        List<string> contenidos = ItemTooltipFormatter.ConstruirTooltipsHabilidades(item);
        float bordeInferior = boundsVisualesBase.max.y + SeparacionTooltips;
        for (int i = 0; i < contenidos.Count; i++)
        {
            GameObject panel = indicePanel < tooltipsHabilidad.Count
                ? tooltipsHabilidad[indicePanel]
                : CrearTooltipHabilidad();
            if (panel == null)
            {
                continue;
            }

            AjustarTooltipHabilidad(panel, contenidos[i], tamanosFondosHabilidad[indicePanel], tamanosTextosHabilidad[indicePanel]);

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.localScale = Vector3.one * escala;
            float altoEscalado = panelRect.sizeDelta.y * escala;
            panelRect.anchoredPosition = new Vector2(
                centroX,
                bordeInferior + (altoEscalado * 0.5f));
            bordeInferior += altoEscalado + SeparacionTooltips;
            panel.SetActive(true);
            indicePanel++;
        }
    }

    private GameObject CrearTooltipHabilidad()
    {
        RectTransform tooltipRect = tooltipObject.GetComponent<RectTransform>();
        if (tooltipRect == null)
        {
            return null;
        }

        GameObject panel = new GameObject("TooltipAbility", typeof(RectTransform));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.SetParent(tooltipObject.transform, false);
        panelRect.anchorMin = tooltipRect.pivot;
        panelRect.anchorMax = tooltipRect.pivot;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.localScale = Vector3.one * EscalaTooltipHabilidad;

        for (int i = 0; i < elementosVisualesBase.Count; i++)
        {
            GameObject copia = Instantiate(elementosVisualesBase[i].gameObject, panelRect);
            RectTransform copiaRect = copia.GetComponent<RectTransform>();
            if (copiaRect == null)
            {
                continue;
            }

            RestaurarMedidasBaseEnCopia(copia);
            copiaRect.anchorMin = new Vector2(0.5f, 0.5f);
            copiaRect.anchorMax = new Vector2(0.5f, 0.5f);
            copiaRect.pivot = new Vector2(0.5f, 0.5f);
            copiaRect.anchoredPosition = Vector2.zero;
        }

        tooltipsHabilidad.Add(panel);
        Image fondo = panel.GetComponentInChildren<Image>(true);
        TextMeshProUGUI texto = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto != null && iconosCombateSpriteAsset != null)
        {
            texto.spriteAsset = iconosCombateSpriteAsset;
        }
        tamanosFondosHabilidad.Add(fondo != null ? fondo.rectTransform.sizeDelta : Vector2.zero);
        tamanosTextosHabilidad.Add(texto != null ? texto.rectTransform.sizeDelta : Vector2.zero);
        panel.SetActive(false);
        return panel;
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

            RestaurarMedidasBaseEnCopia(copia);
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

    private void OcultarTooltipsHabilidades()
    {
        for (int i = 0; i < tooltipsHabilidad.Count; i++)
        {
            tooltipsHabilidad[i].SetActive(false);
        }
    }

    private void OcultarComparacion()
    {
        if (tooltipEquipadoObject != null)
        {
            tooltipEquipadoObject.SetActive(false);
        }
    }
    
    void Update()
    {
        if (tooltipObject != null && tooltipObject.activeSelf && tooltipAnim == null)
        {
            tooltipObject.transform.position = Input.mousePosition;
        }

        AjustarPosicionAPantalla();
    }

    // Los tooltips de items pueden ser altos (y a veces dobles): se corre el desplazamiento respecto del mouse para que no se salgan de la pantalla.
    private void AjustarPosicionAPantalla()
    {
        if (!ajustePantallaActivo || tooltipAnim == null || panelPrincipal == null || tooltipObject == null || !tooltipObject.activeSelf)
        {
            return;
        }

        Canvas canvas = tooltipObject.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            return;
        }

        Vector3 pivote = tooltipObject.transform.position;
        float minX = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        AcumularEsquinas(panelPrincipal.fondo, ref minX, ref maxX, ref maxY);
        if (tooltipEquipadoObject != null && tooltipEquipadoObject.activeSelf && panelEquipado != null)
        {
            AcumularEsquinas(panelEquipado.fondo, ref minX, ref maxX, ref maxY);
        }

        for (int i = 0; i < tooltipsHabilidad.Count; i++)
        {
            if (tooltipsHabilidad[i].activeSelf)
            {
                AcumularEsquinas(tooltipsHabilidad[i].GetComponent<RectTransform>(), ref minX, ref maxX, ref maxY);
            }
        }

        if (minX > maxX)
        {
            return;
        }

        Vector2 mouse = Input.mousePosition;
        Vector2 offset = OffsetSeguimientoBase;
        float arriba = mouse.y + offset.y + (maxY - pivote.y);
        offset.y -= Mathf.Max(0f, arriba - (Screen.height - MargenPantalla));
        float derecha = mouse.x + offset.x + (maxX - pivote.x);
        offset.x -= Mathf.Max(0f, derecha - (Screen.width - MargenPantalla));
        float izquierda = mouse.x + offset.x - (pivote.x - minX);
        offset.x += Mathf.Max(0f, MargenPantalla - izquierda);
        tooltipAnim.SetFollowMouse(true, offset);
    }

    private void AcumularEsquinas(RectTransform rect, ref float minX, ref float maxX, ref float maxY)
    {
        if (rect == null)
        {
            return;
        }

        rect.GetWorldCorners(esquinasTmp);
        for (int i = 0; i < 4; i++)
        {
            minX = Mathf.Min(minX, esquinasTmp[i].x);
            maxX = Mathf.Max(maxX, esquinasTmp[i].x);
            maxY = Mathf.Max(maxY, esquinasTmp[i].y);
        }
    }
 }

