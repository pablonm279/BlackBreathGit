using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Disposicion visual comun de los paneles de contenido de los sequitos (se aplica una vez al montarlos en el menu).
// Todos comparten la misma estructura: encabezado (nombre + separador), arte, descripcion, cuerpo y acciones abajo.
// Solo se mueven y se estilizan los objetos existentes de cada prefab: las referencias de los scripts y los eventos
// de los botones no cambian. El Sequito de Mercaderes arma su cuerpo por codigo (MercaderesVentana).
public static class SequitoPanelVisual
{
    // Debe entrar en el marco de contenido del menu (MenuSequitos).
    public static readonly Vector2 TamanioPanel = new Vector2(580f, 800f);

    // Posiciones verticales (desde arriba del panel).
    public const float YTitulo = 14f;
    public const float YSeparadorTitulo = 56f;
    public const float YDescripcion = 74f;
    public const float AltoDescripcion = 104f;
    public const float YCiviles = 180f;
    public const float YSeparadorCuerpo = 204f;
    public const float YCuerpo = 220f;
    public const float AnchoCuerpo = 520f;
    public const float MargenAcciones = 18f;
    public const float AltoAcciones = 48f;

    static readonly Color ColorBronce = new Color(0.79f, 0.66f, 0.42f, 1f);
    static readonly Color ColorDescripcion = new Color(0.74f, 0.72f, 0.67f, 1f);
    static readonly Color ColorCuerpo = new Color(0.84f, 0.82f, 0.77f, 1f);
    static readonly Color ColorTextoBoton = new Color(0.94f, 0.89f, 0.78f, 1f);

    static Sprite spriteSeparador;
    static TMP_FontAsset fuenteCuerpo;
    static Sprite spriteBoton;

    public static void Aplicar(Sequito sequito, RectTransform panel)
    {
        if (sequito == null || panel == null)
        {
            return;
        }

        bool usaLayoutComun = sequito.ID >= 1;
        ConfigurarPanel(panel, usaLayoutComun);

        if (!usaLayoutComun)
        {
            return;
        }

        OcultarFondosPropios(panel);
        OcultarArte(sequito.imSplashart);
        foreach (Image imagen in panel.GetComponentsInChildren<Image>(true))
        {
            if (imagen.name.StartsWith("Separador", System.StringComparison.OrdinalIgnoreCase)) { AplicarSeparador(imagen); }
        }
        CrearEncabezado(sequito, panel);

        // El Sequito de Mercaderes construye el resto en MercaderesVentana.
        if (sequito.ID == 3)
        {
            return;
        }

        // El Sequito de Herreros arma su cuerpo en HerreriaVentana: solo conserva el encabezado y el boton de echar.
        if (sequito.ID == 1)
        {
            CrearBotonEchar(panel);
            ConfigurarAcciones(sequito.ID, panel, ObtenerFuenteTitulo(sequito));
            HerreriaVentana.AsegurarEnSequito(sequito, panel);
            return;
        }

        TMP_FontAsset fuenteTitulo = ObtenerFuenteTitulo(sequito);
        fuenteCuerpo = sequito.txtdesc != null ? sequito.txtdesc.font : null;
        float altoDescripcion = sequito.ID == 2 ? 73f : AltoDescripcion;
        if (sequito.txtdesc != null) { CrearFondoDescripcion(panel, altoDescripcion); }
        ConfigurarDescripcion(sequito.txtdesc, altoDescripcion);
        if (sequito.ID == 2)
        {
            CrearSeparador(panel, "SeqSeparadorCuerpo", 0f, 151f);
            sequito.GetComponent<SequitoCuranderos>()?.PrepararVista(panel);
            return;
        }
        ConfigurarCiviles(panel);
        CrearSeparador(panel, "SeqSeparadorCuerpo", 0f, YSeparadorCuerpo);

        switch (sequito.ID)
        {
            case 1:
                ConfigurarHerreros(panel);
                break;
            case 5:
                ConfigurarMecanicas(sequito.txtmecanicas, panel, YCuerpo, 360f);
                ConfigurarHerboristas(panel);
                break;
            case 10:
                ConfigurarMecanicas(sequito.txtmecanicas, panel, YCuerpo, 320f);
                ConfigurarClerigos(panel);
                break;
            case 11:
                ConfigurarMecanicas(sequito.txtmecanicas, panel, YCuerpo, 380f);
                ConfigurarEsclavos(panel);
                break;
            default:
                ConfigurarMecanicas(sequito.txtmecanicas, panel, YCuerpo, 500f);
                break;
        }

        ConfigurarAcciones(sequito.ID, panel, fuenteTitulo);
    }

    // El prefab de Herreros no trae boton de echar: se crea aca y despues recibe el mismo estilo y lugar que los demas.
    static void CrearBotonEchar(RectTransform panel)
    {
        if (BuscarHijoDirecto(panel, "BtnEchar") != null)
        {
            return;
        }

        GameObject go = new GameObject("BtnEchar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(panel, false);
        go.GetComponent<Button>().targetGraphic = go.GetComponent<Image>();

        GameObject textoGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textoGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI texto = textoGo.GetComponent<TextMeshProUGUI>();
        texto.text = TRADU.i != null ? TRADU.i.Traducir("Echar") : "Echar";
        texto.raycastTarget = false;

        go.GetComponent<Button>().onClick.AddListener(EcharHerreros);
    }

    static void EcharHerreros()
    {
        CampaignManager cm = CampaignManager.Instance;
        if (cm == null || cm.scMenuSequito == null)
        {
            return;
        }

        int idioma = CatalogoModificadoresArma.IdiomaActual();
        cm.EscribirLog(idioma == 1
            ? "-The Blacksmith Retinue has left the caravan. -10 Civilians"
            : idioma == 2
                ? "-O Séquito de Ferreiros abandonou a caravana. -10 Civis"
                : "-El Séquito de Herreros ha abandonado la caravana. -10 Civiles");
        cm.scMenuSequito.RemoverSequito(1);
    }

    // Refresca el nombre del encabezado (el menu lo traduce despues de instanciar el prefab).
    public static void ActualizarEncabezado(Sequito sequito, RectTransform panel)
    {
        if (sequito == null || panel == null)
        {
            return;
        }

        RectTransform titulo = BuscarHijoDirecto(panel, "SeqTitulo");
        TextMeshProUGUI texto = titulo != null ? titulo.GetComponent<TextMeshProUGUI>() : null;
        if (texto != null && sequito.txtNombre != null)
        {
            texto.text = sequito.txtNombre.text;
        }
    }

    public static void ReiniciarScroll(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        ScrollRect[] scrolls = panel.GetComponentsInChildren<ScrollRect>(true);
        for (int i = 0; i < scrolls.Length; i++)
        {
            ScrollRect scroll = scrolls[i];
            if (scroll != null && scroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.verticalNormalizedPosition = 1f;
            }
        }
    }

    // ------------------------------------------------------------------ Estructura comun

    static TMP_FontAsset ObtenerFuenteTitulo(Sequito sequito)
    {
        return sequito.txtNombre != null ? sequito.txtNombre.font : TMP_Settings.defaultFontAsset;
    }

    static void ConfigurarPanel(RectTransform panel, bool normalizarTamanio)
    {
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        if (normalizarTamanio)
        {
            panel.sizeDelta = TamanioPanel;
        }
        panel.localScale = Vector3.one;
        panel.localRotation = Quaternion.identity;
    }

    // El marco del menu ya es el fondo: las imagenes de fondo propias de cada prefab no se dibujan.
    static void OcultarFondosPropios(RectTransform panel)
    {
        Image fondo = panel.GetComponent<Image>();
        if (fondo != null)
        {
            fondo.enabled = false;
            fondo.raycastTarget = false;
        }
    }

    static void CrearFondoDescripcion(RectTransform panel, float alto)
    {
        if (BuscarHijoDirecto(panel, "SeqFondoDescripcion") != null) { return; }

        float margen = (panel.sizeDelta.x - AnchoCuerpo) * 0.5f;
        RectTransform fondo = InventarioVentana.Rect("SeqFondoDescripcion", panel, margen - 8f, YDescripcion - 6f, AnchoCuerpo + 16f, alto + 6f);
        Image imagen = fondo.gameObject.AddComponent<Image>();
        imagen.color = new Color(0.025f, 0.022f, 0.018f, 0.58f);
        imagen.raycastTarget = false;
        fondo.SetAsFirstSibling();
    }

    static void CrearEncabezado(Sequito sequito, RectTransform panel)
    {
        RectTransform titulo = BuscarHijoDirecto(panel, "SeqTitulo");
        if (titulo == null)
        {
            GameObject go = new GameObject("SeqTitulo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            titulo = go.GetComponent<RectTransform>();
            titulo.SetParent(panel, false);
            TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
            t.font = ObtenerFuenteTitulo(sequito);
            t.fontSize = 30f;
            t.color = ColorBronce;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 19f;
            t.fontSizeMax = 30f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
        }

        Colocar(titulo, 0f, YTitulo, AnchoCuerpo, 40f);
        ActualizarEncabezado(sequito, panel);
        CrearSeparador(panel, "SeqSeparadorTitulo", 0f, YSeparadorTitulo);
    }

    internal static void CrearSeparador(RectTransform panel, string nombre, float x, float y, float ancho = 480f, float alto = 14f)
    {
        RectTransform sep = BuscarHijoDirecto(panel, nombre);
        if (sep == null)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sep = go.GetComponent<RectTransform>();
            sep.SetParent(panel, false);
        }

        AplicarSeparador(sep.GetComponent<Image>());
        Colocar(sep, x, y, ancho, alto);
    }

    static void AplicarSeparador(Image imagen)
    {
        if (spriteSeparador == null) { spriteSeparador = Resources.Load<Sprite>("SeparadorMenuSequitos"); }
        imagen.sprite = spriteSeparador;
        imagen.type = Image.Type.Simple;
        imagen.preserveAspect = false;
        imagen.color = Color.white;
        imagen.raycastTarget = false;
    }

    internal static void AplicarArteBoton(Image imagen)
    {
        if (imagen == null) { return; }
        if (spriteBoton == null) { spriteBoton = Resources.Load<Sprite>("BotonMenuSequitos"); }
        if (spriteBoton == null) { return; }
        imagen.sprite = spriteBoton;
        imagen.type = Image.Type.Sliced;
        imagen.pixelsPerUnitMultiplier = 4.5f;
        imagen.preserveAspect = false;
    }

    // El arte propio de cada sequito no se usa: el panel es solo texto y acciones sobre el marco.
    static void OcultarArte(Image arte)
    {
        if (arte != null)
        {
            arte.gameObject.SetActive(false);
        }
    }

    static void ConfigurarDescripcion(TextMeshProUGUI descripcion, float alto)
    {
        if (descripcion == null)
        {
            return;
        }

        Colocar(descripcion.rectTransform, 0f, YDescripcion, AnchoCuerpo, alto);
        descripcion.color = ColorDescripcion;
        descripcion.alignment = TextAlignmentOptions.TopLeft;
        descripcion.enableAutoSizing = true;
        descripcion.fontSizeMin = 13f;
        descripcion.fontSizeMax = 18f;
        descripcion.fontSize = 18f;
        descripcion.lineSpacing = 3f;
        descripcion.paragraphSpacing = 0f;
        descripcion.margin = new Vector4(4f, 2f, 4f, 2f);
        descripcion.textWrappingMode = TextWrappingModes.Normal;
        descripcion.overflowMode = TextOverflowModes.Ellipsis;
        descripcion.raycastTarget = false;
    }

    // "Cantidad de Civiles": solo en los prefabs que la dejaron visible.
    static void ConfigurarCiviles(RectTransform panel)
    {
        RectTransform civiles = BuscarHijoDirecto(panel, "txtRepresentaciónCivil");
        if (civiles == null || !civiles.gameObject.activeSelf)
        {
            return;
        }

        Colocar(civiles, 0f, YCiviles, AnchoCuerpo, 20f);
        TextMeshProUGUI t = civiles.GetComponent<TextMeshProUGUI>();
        if (t != null)
        {
            t.alignment = TextAlignmentOptions.Center;
            t.fontSize = 15f;
            t.enableAutoSizing = false;
            t.color = ColorBronce;
            t.raycastTarget = false;
        }
    }

    // Texto de mecanicas: sin caja oscura ni borde, directo sobre el marco, con scroll si es largo.
    static void ConfigurarMecanicas(TextMeshProUGUI mecanicas, RectTransform panel, float y, float alto)
    {
        if (mecanicas == null)
        {
            return;
        }

        RectTransform fondo = mecanicas.transform.parent as RectTransform;
        if (fondo == null || !fondo.IsChildOf(panel))
        {
            return;
        }

        Colocar(fondo, 0f, y, AnchoCuerpo, alto);
        fondo.localScale = Vector3.one;

        Image fondoImagen = fondo.GetComponent<Image>();
        if (fondoImagen != null)
        {
            fondoImagen.sprite = null;
            fondoImagen.color = new Color(0.008f, 0.011f, 0.010f, 0.24f);
            fondoImagen.enabled = true;
            fondoImagen.raycastTarget = true;
        }

        Outline borde = fondo.GetComponent<Outline>();
        if (borde != null)
        {
            borde.enabled = false;
        }

        if (fondo.GetComponent<RectMask2D>() == null)
        {
            fondo.gameObject.AddComponent<RectMask2D>();
        }

        RectTransform textoRect = mecanicas.rectTransform;
        textoRect.anchorMin = new Vector2(0f, 1f);
        textoRect.anchorMax = new Vector2(1f, 1f);
        textoRect.pivot = new Vector2(0.5f, 1f);
        textoRect.anchoredPosition = new Vector2(0f, -6f);
        textoRect.sizeDelta = new Vector2(-24f, 0f);
        textoRect.localScale = Vector3.one;

        mecanicas.color = ColorCuerpo;
        mecanicas.alignment = TextAlignmentOptions.TopLeft;
        mecanicas.enableAutoSizing = false;
        mecanicas.fontSize = 16f;
        mecanicas.lineSpacing = 3f;
        mecanicas.paragraphSpacing = 0f;
        mecanicas.margin = Vector4.zero;
        mecanicas.textWrappingMode = TextWrappingModes.Normal;
        mecanicas.overflowMode = TextOverflowModes.Overflow;
        mecanicas.raycastTarget = false;

        ContentSizeFitter fitter = mecanicas.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = mecanicas.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = fondo.GetComponent<ScrollRect>();
        if (scroll == null)
        {
            scroll = fondo.gameObject.AddComponent<ScrollRect>();
        }

        scroll.content = textoRect;
        scroll.viewport = fondo;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 24f;
    }

    // ------------------------------------------------------------------ Acciones (Echar, Vender cronica, Plegaria)

    static void ConfigurarAcciones(int idSequito, RectTransform panel, TMP_FontAsset fuenteTitulo)
    {
        RectTransform botonEchar = BuscarHijoDirecto(panel, "BtnEchar");
        RectTransform botonVender = BuscarHijoDirecto(panel, "VenderCronica");
        if (botonEchar != null || botonVender != null)
        {
            CrearSeparador(panel, "SeqSeparadorAcciones", 0f, TamanioPanel.y - MargenAcciones - AltoAcciones - 14f);
        }

        if (botonVender != null)
        {
            ColocarAbajo(botonVender, -100f, MargenAcciones, 244f, AltoAcciones);
            EstiloBoton(botonVender, fuenteTitulo, 15f, false);
        }

        if (botonEchar != null)
        {
            ColocarAbajo(botonEchar, botonVender != null ? 131f : 0f, MargenAcciones, 196f, AltoAcciones);
            EstiloBoton(botonEchar, fuenteTitulo, 15f, idSequito != 11);
        }
    }

    static void EstiloBoton(RectTransform rect, TMP_FontAsset fuente, float tamanioTexto, bool destructivo)
    {
        rect.localScale = Vector3.one;

        Image imagen = rect.GetComponent<Image>();
        if (imagen != null)
        {
            AplicarArteBoton(imagen);
            imagen.color = Color.white;
        }

        Button boton = rect.GetComponent<Button>();
        if (boton != null)
        {
            ColorBlock colores = boton.colors;
            colores.normalColor = destructivo ? new Color(0.95f, 0.72f, 0.68f, 1f) : new Color(0.92f, 0.9f, 0.86f, 1f);
            colores.highlightedColor = destructivo ? new Color(1f, 0.84f, 0.78f, 1f) : Color.white;
            colores.pressedColor = new Color(0.65f, 0.6f, 0.55f, 1f);
            colores.selectedColor = colores.highlightedColor;
            colores.disabledColor = new Color(0.45f, 0.45f, 0.42f, 0.6f);
            colores.colorMultiplier = 1f;
            colores.fadeDuration = 0.12f;
            boton.colors = colores;
        }

        TextMeshProUGUI texto = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto != null)
        {
            if (fuente != null) { texto.font = fuente; }
            // El texto se achica solo si no entra en el arte del boton.
            texto.enableAutoSizing = true;
            texto.fontSizeMax = tamanioTexto;
            texto.fontSizeMin = 11f;
            texto.fontSize = tamanioTexto;
            texto.color = ColorTextoBoton;
            texto.alignment = TextAlignmentOptions.Center;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.overflowMode = TextOverflowModes.Ellipsis;
            texto.margin = Vector4.zero;
            texto.rectTransform.anchorMin = Vector2.zero;
            texto.rectTransform.anchorMax = Vector2.one;
            texto.rectTransform.offsetMin = new Vector2(20f, 4f);
            texto.rectTransform.offsetMax = new Vector2(-20f, -4f);
            texto.raycastTarget = false;
        }
    }

    // ------------------------------------------------------------------ Particulares de cada sequito

    // Herreros: tres bloques apilados (mejora de milicias y los dos mantenimientos), cada uno con su texto y su boton.
    static void ConfigurarHerreros(RectTransform panel)
    {
        RectTransform extras = BuscarHijoDirecto(panel, "Extras");
        if (extras == null)
        {
            return;
        }

        PrepararContenedorExtras(extras, YCuerpo, 500f);
        float[] filaY = { 0f, 172f, 316f };
        float[] filaAlto = { 164f, 140f, 140f };

        RectTransform iconoMejora = BuscarDescendiente(extras, "Mejoras");
        RectTransform descMejora = BuscarDescendiente(extras, "DescMejora");
        RectTransform botonMejora = BuscarDescendiente(extras, "btnMejorar");
        RectTransform descArmas = BuscarDescendiente(extras, "DescMantenimientoArmas");
        RectTransform botonArmas = BuscarDescendiente(extras, "btnMantArmas");
        RectTransform descArmaduras = BuscarDescendiente(extras, "DescMantenimientoArmaduras");
        RectTransform botonArmaduras = BuscarDescendiente(extras, "btnMantArmaduras");
        RectTransform[] separadores = { BuscarDescendiente(extras, "Separador"), BuscarDescendiente(extras, "Separador (1)") };

        if (iconoMejora != null)
        {
            iconoMejora.SetParent(extras, false);
            Colocar(iconoMejora, -244f, 30f, 56f, 60f);
        }

        BloqueTextoYBoton(extras, descMejora, filaY[0] + 4f, filaAlto[0] - 8f);
        ColocarSelloMejora(extras, botonMejora, 232f, filaY[0] + 80f);
        BloqueTextoYBoton(extras, descArmas, filaY[1] + 4f, filaAlto[1] - 8f);
        ColocarBotonAccion(extras, botonArmas, 215f, filaY[1] + filaAlto[1] * 0.5f);
        BloqueTextoYBoton(extras, descArmaduras, filaY[2] + 4f, filaAlto[2] - 8f);
        ColocarBotonAccion(extras, botonArmaduras, 215f, filaY[2] + filaAlto[2] * 0.5f);

        ReposicionarSeparadores(extras, separadores, new[] { filaY[1] - 3f, filaY[2] - 3f });
    }

    // Curanderos: bloque de mejora arriba y, debajo, la lista de personajes a tratar.

    // Herboristas: franja con los tres balsamos bajo las mecanicas.
    static void ConfigurarHerboristas(RectTransform panel)
    {
        const float yFranja = 580f;
        const float altoFranja = 128f;

        RectTransform franja = BuscarHijoDirecto(panel, "FondoVentaBálsamos");
        if (franja != null)
        {
            Colocar(franja, 0f, yFranja, AnchoCuerpo, altoFranja);
            Image fondo = franja.GetComponent<Image>();
            if (fondo != null)
            {
                AplicarArteBoton(fondo);
                fondo.color = new Color(0.65f, 0.65f, 0.65f, 0.78f);
                fondo.raycastTarget = false;
            }
        }

        string[] balsamos = { "BalsamoFortaleza", "BalsamoEnergizante", "BalsamoClaridad" };
        float[] xs = { -214f, -50f, 114f };
        for (int i = 0; i < balsamos.Length; i++)
        {
            RectTransform b = BuscarHijoDirecto(panel, balsamos[i]);
            if (b == null)
            {
                continue;
            }

            b.anchorMin = new Vector2(0.5f, 1f);
            b.anchorMax = new Vector2(0.5f, 1f);
            b.anchoredPosition = new Vector2(xs[i], -(yFranja + altoFranja * 0.5f));
            b.localScale = Vector3.one;

            // Los textos del balsamo usaban una fuente de sistema: se pasan a la del juego.
            TextMeshProUGUI[] textos = b.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int k = 0; k < textos.Length; k++)
            {
                if (fuenteCuerpo != null) { textos[k].font = fuenteCuerpo; }
                textos[k].color = ColorCuerpo;
                textos[k].raycastTarget = false;
            }
        }
    }

    // Clerigos: descripcion de la plegaria, boton y monto a donar.
    static void ConfigurarClerigos(RectTransform panel)
    {
        RectTransform desc = BuscarHijoDirecto(panel, "desc");
        if (desc != null)
        {
            Colocar(desc, 0f, 552f, AnchoCuerpo, 56f);
            TextMeshProUGUI t = desc.GetComponent<TextMeshProUGUI>();
            if (t != null) { EstiloTextoCuerpo(t, 15f, TextAlignmentOptions.Center); }
        }

        RectTransform plegaria = BuscarHijoDirecto(panel, "Plegaria");
        if (plegaria != null)
        {
            Colocar(plegaria, 0f, 612f, 190f, 50f);
            EstiloBoton(plegaria, ObtenerFuenteDe(plegaria), 17f, false);
        }

        RectTransform oro = BuscarHijoDirecto(panel, "Oronecesario");
        if (oro != null)
        {
            Colocar(oro, 0f, 668f, 320f, 22f);
            TextMeshProUGUI t = oro.GetComponent<TextMeshProUGUI>();
            if (t != null) { EstiloTextoCuerpo(t, 14f, TextAlignmentOptions.Center); t.color = ColorBronce; }
        }
    }

    // Esclavos: el aviso de consecuencias va encima del boton "Liberar".
    static void ConfigurarEsclavos(RectTransform panel)
    {
        RectTransform boton = BuscarHijoDirecto(panel, "BtnEchar");
        if (boton == null)
        {
            return;
        }

        RectTransform consec = BuscarDescendiente(boton, "consec");
        if (consec == null)
        {
            return;
        }

        consec.anchorMin = new Vector2(0.5f, 0.5f);
        consec.anchorMax = new Vector2(0.5f, 0.5f);
        consec.pivot = new Vector2(0.5f, 0.5f);
        consec.sizeDelta = new Vector2(480f, 64f);
        consec.anchoredPosition = new Vector2(0f, 72f);
        consec.localScale = Vector3.one;
        TextMeshProUGUI t = consec.GetComponent<TextMeshProUGUI>();
        if (t != null) { EstiloTextoCuerpo(t, 15f, TextAlignmentOptions.Center); }
    }

    // ------------------------------------------------------------------ Bloques de las mejoras

    static void PrepararContenedorExtras(RectTransform extras, float y, float alto)
    {
        Colocar(extras, 0f, y, AnchoCuerpo + 20f, alto);
        extras.localScale = Vector3.one;
        Image img = extras.GetComponent<Image>();
        if (img != null)
        {
            img.enabled = false;
            img.raycastTarget = false;
        }
    }

    // Descripcion de un bloque, a la izquierda; el boton va a la derecha (ver ColocarSelloMejora / ColocarBotonAccion).
    static void BloqueTextoYBoton(RectTransform extras, RectTransform descripcion, float y, float alto)
    {
        if (descripcion == null)
        {
            return;
        }

        descripcion.SetParent(extras, false);
        Colocar(descripcion, -30f, y, 390f, alto);
        TextMeshProUGUI t = descripcion.GetComponent<TextMeshProUGUI>();
        if (t != null)
        {
            t.enableAutoSizing = true;
            if (fuenteCuerpo != null) { t.font = fuenteCuerpo; }
            t.fontSizeMin = 12f;
            t.fontSizeMax = 16f;
            t.fontSize = 16f;
            t.lineSpacing = 2f;
            t.color = ColorCuerpo;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.margin = Vector4.zero;
            t.raycastTarget = false;
        }
    }

    // Boton "+" (sello) con el nivel arriba y el costo abajo.
    static void ColocarSelloMejora(RectTransform extras, RectTransform boton, float x, float yCentro)
    {
        if (boton == null)
        {
            return;
        }

        boton.SetParent(extras, false);
        boton.anchorMin = new Vector2(0.5f, 1f);
        boton.anchorMax = new Vector2(0.5f, 1f);
        boton.pivot = new Vector2(0.5f, 0.5f);
        boton.sizeDelta = new Vector2(34f, 34f);
        boton.anchoredPosition = new Vector2(x, -yCentro);
        boton.localScale = Vector3.one;

        RectTransform nivel = BuscarDescendiente(boton, "nvMejoraMilicia");
        RectTransform costo = BuscarDescendiente(boton, "costoMejora");
        PosicionarTextoDeBoton(nivel, 0f, 32f);
        PosicionarTextoDeBoton(costo, 0f, -30f);
    }

    static void PosicionarTextoDeBoton(RectTransform rect, float x, float y)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(120f, 20f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localScale = Vector3.one;
        TextMeshProUGUI t = rect.GetComponent<TextMeshProUGUI>();
        if (t != null)
        {
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = false;
            t.fontSize = 14f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
        }
    }

    static void ColocarBotonAccion(RectTransform extras, RectTransform boton, float x, float yCentro)
    {
        if (boton == null)
        {
            return;
        }

        boton.SetParent(extras, false);
        boton.anchorMin = new Vector2(0.5f, 1f);
        boton.anchorMax = new Vector2(0.5f, 1f);
        boton.pivot = new Vector2(0.5f, 0.5f);
        boton.sizeDelta = new Vector2(140f, 38f);
        boton.anchoredPosition = new Vector2(x, -yCentro);
        boton.localScale = Vector3.one;

        TextMeshProUGUI texto = boton.GetComponentInChildren<TextMeshProUGUI>(true);
        Image imagen = boton.GetComponent<Image>();
        if (imagen != null)
        {
            AplicarArteBoton(imagen);
            imagen.color = Color.white;
        }

        if (texto != null)
        {
            texto.fontSize = 16f;
            texto.enableAutoSizing = false;
            texto.color = ColorTextoBoton;
            texto.alignment = TextAlignmentOptions.Center;
            texto.rectTransform.anchorMin = Vector2.zero;
            texto.rectTransform.anchorMax = Vector2.one;
            texto.rectTransform.offsetMin = Vector2.zero;
            texto.rectTransform.offsetMax = Vector2.zero;
            texto.raycastTarget = false;
        }
    }

    // Los separadores originales pueden colgar de otros objetos: se pasan al contenedor y se ubican entre bloques.
    static void ReposicionarSeparadores(RectTransform extras, RectTransform[] separadores, float[] ys)
    {
        for (int i = 0; i < separadores.Length && i < ys.Length; i++)
        {
            RectTransform sep = separadores[i];
            if (sep == null)
            {
                continue;
            }

            sep.SetParent(extras, false);
            Colocar(sep, 0f, ys[i], 460f, 14f);
        }
    }

    // ------------------------------------------------------------------ Utilidades

    static void EstiloTextoCuerpo(TextMeshProUGUI t, float tamanio, TextAlignmentOptions alineacion)
    {
        if (fuenteCuerpo != null) { t.font = fuenteCuerpo; }
        t.fontSize = tamanio;
        t.enableAutoSizing = false;
        t.color = ColorCuerpo;
        t.alignment = alineacion;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.margin = Vector4.zero;
        t.raycastTarget = false;
    }

    static TMP_FontAsset ObtenerFuenteDe(RectTransform rect)
    {
        TextMeshProUGUI t = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        return t != null ? t.font : null;
    }

    // Posicion con origen arriba al centro del padre (y hacia abajo).
    public static void Colocar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.localScale = Vector3.one;
    }

    // Posicion con origen abajo al centro del padre (y hacia arriba).
    public static void ColocarAbajo(RectTransform rect, float x, float yDesdeAbajo, float ancho, float alto)
    {
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, yDesdeAbajo);
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.localScale = Vector3.one;
    }

    static RectTransform BuscarHijoDirecto(RectTransform padre, string nombre)
    {
        for (int i = 0; i < padre.childCount; i++)
        {
            Transform hijo = padre.GetChild(i);
            if (hijo.name == nombre)
            {
                return hijo as RectTransform;
            }
        }

        return null;
    }

    static RectTransform BuscarDescendiente(RectTransform padre, string nombre)
    {
        Transform encontrado = padre.Find(nombre);
        if (encontrado != null)
        {
            return encontrado as RectTransform;
        }

        RectTransform[] descendientes = padre.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < descendientes.Length; i++)
        {
            if (descendientes[i].name == nombre)
            {
                return descendientes[i];
            }
        }

        return null;
    }
}
