using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentación de región montada en el canvas y el flujo de la descripción de campaña.</summary>
public sealed partial class PanelInformacionRegion : MonoBehaviour
{
    private const string Recursos = "PanelRegion/";
    private const float Ancho = 644f;
    private const float Alto = 716f;
    private const float MargenDerecho = 79f;
    private const float DesplazamientoVertical = 36f;
    private const float EscalaPanelRegion = .9f;
    private const float EscalaPreviaPaso = .85f;

    private static readonly Color Marfil = new Color32(241, 226, 203, 255);
    private static readonly Color Bronce = new Color32(189, 164, 124, 255);
    private static readonly Color Tenue = new Color32(187, 170, 144, 255);
    private static readonly Color Tinta = new Color32(242, 222, 191, 255);
    private static readonly Color Oxido = new Color32(233, 180, 110, 255);
    private static readonly Color RayaPapel = new Color32(161, 131, 102, 255);

    private const string HistoriaBosqueEs =
        "La caravana llega a los límites de lo que fue el <b>Bosque de Glain</b>.\n\nCuando corrió la " +
        "noticia de que se acercaba el <b>Aliento Negro</b>, varios grupos huyeron a través del bosque. " +
        "En la confusión, prendieron fuego a los árboles sin querer. Las llamas arrasaron casi toda la " +
        "región. Murieron la mayoría de los animales y de los guardianes del bosque.\n\nEntre las cenizas " +
        "aún rondan los espíritus de los muertos. El Aliento les ha dado nuevas fuerzas. Las criaturas " +
        "del bosque buscan venganza contra cualquiera que se interne entre los árboles.";

    private const string HistoriaBosqueEn =
        "The caravan reaches the edge of what was once the <b>Forest of Glain</b>.\n\nWhen word spread " +
        "that the <b>Black Breath</b> was approaching, several groups fled through the woods. In the " +
        "confusion, they accidentally set the forest alight. The fire swept across nearly the entire " +
        "region, killing most of the animals and the guardians of the forest.\n\nThe spirits of the dead " +
        "still roam the ashes. The Breath has made them stronger. The creatures of the forest seek " +
        "revenge on anyone who ventures among the trees.";

    private const string HistoriaBosquePt =
        "A caravana chega à orla do que um dia foi a <b>Floresta de Glain</b>.\n\nQuando se espalhou a " +
        "notícia de que o <b>Respiro Negro</b> se aproximava, vários grupos fugiram pela mata. Na " +
        "confusão, acabaram ateando fogo à floresta sem querer. As chamas devastaram quase toda a região. " +
        "A maioria dos animais e dos guardiões da floresta morreu no incêndio.\n\nOs espíritos dos mortos " +
        "ainda vagam pelas cinzas. O Respiro lhes deu novas forças. As criaturas da floresta buscam " +
        "vingança contra qualquer um que se aventure entre as árvores.";

    private readonly List<(TextMeshProUGUI texto, string[] idiomas)> textos = new();
    private readonly Button[] pestanas = new Button[2];
    private readonly TextMeshProUGUI[] rotulos = new TextMeshProUGUI[2];
    private readonly RectTransform[] paginas = new RectTransform[2];

    private ScrollRect scrollHistoria;
    private ScrollRect scrollMecanica;
    private string historiaEs;
    private string historiaEn;
    private float escala;
    private TextMeshProUGUI cuerpoHistoria;
    private Sprite pestanaInactiva;
    private Sprite pestanaActiva;
    private int actual;
    private bool preparada;

    public static void PrepararBosque(GameObject raiz) => Preparar(raiz, false);

    public static void PrepararPaso(GameObject raiz) => Preparar(raiz, true);

    private static void Preparar(GameObject raiz, bool paso)
    {
        if (raiz.TryGetComponent<PanelInformacionRegion>(out _))
            return;

        if (!raiz.TryGetComponent<TextoInicialManager>(out var descripcion) ||
            !raiz.TryGetComponent<RectTransform>(out var rect) ||
            !(rect.Find("Continuar") is RectTransform botonRect) ||
            !botonRect.TryGetComponent<Button>(out var continuar) ||
            !botonRect.TryGetComponent<Image>(out var fondoContinuar))
            return;

        var marco = Cargar("Marco");
        var borde = Cargar(paso ? "BordePaso" : "BordeBosque");
        var pergamino = Cargar("Pergamino");
        var inactiva = Cargar("Pestana");
        var activa = Cargar("PestanaActiva");
        var boton = Cargar("BotonContinuar");
        var sello = Cargar(paso ? "SelloPaso" : "SelloBosque");
        var ritual = paso ? Resources.Load<Sprite>("Imagenes/Estado_fuerza_kaletav") : null;

        // Si faltan los recursos, el objeto de escena conserva su presentación original.
        if (marco == null || borde == null || pergamino == null || inactiva == null || activa == null ||
            boton == null || sello == null || (paso && ritual == null))
            return;

        var vista = raiz.AddComponent<PanelInformacionRegion>();
        vista.pestanaInactiva = inactiva;
        vista.pestanaActiva = activa;
        vista.escala = EscalaPanelRegion * (paso ? EscalaPreviaPaso : 1f);
        vista.PrepararRaiz(rect, descripcion);

        var panel = Rect("Panel de región", rect);
        vista.AnclarAlBorde(panel, 0f, 0f, Ancho, Alto);
        SpriteEn(panel, "Marco", marco, 0f, 0f, Ancho, Alto);
        SpriteEn(panel, "Ornamento de región", borde, -30f, -30f, Ancho + 60f, Alto + 60f);
        SpriteEn(panel, "Sello de región", sello, 43f, 34f, 36f, 36f);

        var region = vista.Texto(panel, "Región", 91f, 38f, 300f, 27f, 16f, Bronce, FontStyles.Bold,
            "REGIÓN", "REGION", "REGIÃO", "区域");
        region.characterSpacing = 3f;
        vista.Texto(panel, "Nombre de región", 46f, 66f, 548f, 65f, 54f, Marfil, FontStyles.Normal,
            paso ? new[] { "Paso Viento Helado", "Frozenwind Passage", "Passo do Vento Gelado", "寒风隘口" }
                 : new[] { "El Bosque Ardiente", "The Burning Forest", "A Floresta Ardente", "燃烧森林" });

        vista.CrearPestana(panel, 0, 46f, 153f, "Historia", "History", "História", "历史");
        vista.CrearPestana(panel, 1, 202f, 164f, "Mecánica", "Mechanics", "Mecânica", "机制");
        LibroDocumento.Vestir(SpriteEn(panel, "Pergamino", pergamino, 46f, 210f, 552f, 384f), "Historia");
        LibroDocumento.Vincular(panel, "Historia");
        vista.CrearHistoria(panel, paso);
        if (paso)
            vista.CrearMecanicaPaso(panel, ritual);
        else
            vista.CrearMecanicaBosque(panel);
        vista.ConfigurarContinuar(continuar, fondoContinuar, boton);

        vista.preparada = true;
        if (vista.isActiveAndEnabled)
            vista.Mostrar();
    }

    private void OnEnable()
    {
        if (preparada)
            Mostrar();
    }

    private void OnDisable()
    {
        TRADU.IdiomaActualizado -= AplicarIdioma;
    }

    private void Mostrar()
    {
        AplicarIdioma(BitacoraTextos.Idioma);
        ElegirPestana(1);
        TRADU.IdiomaActualizado += AplicarIdioma;
    }

    private void Update()
    {
        if (preparada)
            CicloPestanasMando.Procesar(pestanas, actual, ElegirPestana);
    }

    private void PrepararRaiz(RectTransform rect, TextoInicialManager descripcion)
    {
        // La animación anterior habilitaba la imagen de madera y controlaba el botón por ruta.
        if (TryGetComponent<Animator>(out var animador))
            animador.enabled = false;
        if (TryGetComponent<Image>(out var imagen))
            imagen.enabled = false;

        OcultarTextoHeredado(descripcion.versionEspañol);
        OcultarTextoHeredado(descripcion.versionIngles);
        OcultarTextoHeredado(descripcion.versionPortugues);

        rect.localScale = Vector3.one;
        Estirar(rect);
        if (rect.Find("Bloqueador") is RectTransform bloqueador)
            Estirar(bloqueador);
    }

    private static void OcultarTextoHeredado(GameObject texto)
    {
        if (texto == null)
            return;

        // TextoInicialManager conserva el control del idioma y del cierre de la presentación.
        if (!texto.TryGetComponent<CanvasGroup>(out var grupo))
            grupo = texto.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
    }

    private void CrearPestana(RectTransform panel, int indice, float x, float ancho, params string[] idiomas)
    {
        var imagen = SpriteEn(panel, idiomas[0], pestanaInactiva, x, 165f, ancho, 45f);
        imagen.raycastTarget = true;
        var boton = imagen.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        EstiloBoton(boton);
        boton.onClick.AddListener(() => ElegirPestana(indice));
        pestanas[indice] = boton;
        var texto = Texto(imagen.rectTransform, "Rótulo", 8f, 1f, ancho - 16f, 43f, 24f,
            Tenue, FontStyles.Bold, idiomas);
        texto.alignment = TextAlignmentOptions.Center;
        rotulos[indice] = texto;
    }

    private void ElegirPestana(int indice)
    {
        actual = indice;
        for (int i = 0; i < pestanas.Length; i++)
        {
            bool activa = i == actual;
            var fondo = (Image)pestanas[i].targetGraphic;
            fondo.sprite = activa ? pestanaActiva : pestanaInactiva;
            rotulos[i].color = activa ? Marfil : Tenue;
            paginas[i].gameObject.SetActive(activa);
        }
    }

    private void CrearHistoria(RectTransform panel, bool paso)
    {
        var pagina = Rect("Página de historia", panel);
        Posicionar(pagina, 46f, 210f, 552f, 384f);
        paginas[0] = pagina;

        Texto(pagina, "Título", 23f, 12f, 506f, 49f, 38f, Tinta, FontStyles.Normal,
            paso ? new[] { "El paso de montaña", "The mountain pass", "O passo de montanha", "山口" }
                 : new[] { "El bosque de Glain", "The Forest of Glain", "A Floresta de Glain", "格莱恩森林" });

        var area = AreaLectura(pagina, 65f, 296f);
        historiaEs = paso ? HistoriaPasoEs : HistoriaBosqueEs;
        historiaEn = paso ? HistoriaPasoEn : HistoriaBosqueEn;

        cuerpoHistoria = Texto(area, "Historia original", 0f, 0f, 0f, 0f, 25f,
            Tinta, FontStyles.Normal, historiaEs, historiaEn, paso ? HistoriaPasoPt : HistoriaBosquePt);
        cuerpoHistoria.enableAutoSizing = false;
        cuerpoHistoria.textWrappingMode = TextWrappingModes.Normal;
        var contenido = cuerpoHistoria.rectTransform;
        contenido.anchorMax = Vector2.one;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollHistoria = CrearScroll(pagina, area, contenido, 65f, 296f);
    }

    private static RectTransform AreaLectura(RectTransform pagina, float y, float alto)
    {
        var area = SpriteEn(pagina, "Área de lectura", null, 23f, y, 487f, alto);
        area.color = Color.clear;
        area.raycastTarget = true;
        area.gameObject.AddComponent<RectMask2D>();
        return area.rectTransform;
    }

    private static ScrollRect CrearScroll(RectTransform pagina, RectTransform area, RectTransform contenido,
        float y, float alto)
    {
        var pista = SpriteEn(pagina, "Barra de lectura", null, 516f, y, 10f, alto);
        pista.color = new Color32(92, 67, 50, 34);
        pista.raycastTarget = true;
        var carril = Rect("Carril", pista.rectTransform);
        Estirar(carril);
        var tirador = SpriteEn(carril, "Tirador", null, 0f, 0f, 0f, 0f);
        Estirar(tirador.rectTransform);
        tirador.color = new Color32(222, 180, 125, 220);
        tirador.raycastTarget = true;

        var barra = pista.gameObject.AddComponent<Scrollbar>();
        barra.handleRect = tirador.rectTransform;
        barra.targetGraphic = tirador;
        barra.direction = Scrollbar.Direction.BottomToTop;

        var scroll = pagina.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = area;
        scroll.content = contenido;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 47f;
        scroll.verticalScrollbar = barra;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private void CrearMecanicaBosque(RectTransform panel)
    {
        var pagina = Rect("Página de mecánica", panel);
        Posicionar(pagina, 46f, 210f, 552f, 384f);
        paginas[1] = pagina;

        FichaIncendiosBosque.Crear(pagina);
    }

    private void ConfigurarContinuar(Button boton, Image fondo, Sprite sprite)
    {
        // Mismo objeto y mismos eventos de escena, incluido el atajo de mando por nombre.
        var rect = (RectTransform)boton.transform;
        rect.SetAsLastSibling();
        AnclarAlBorde(rect, 216f, 639f, 213f, 52f);
        fondo.sprite = sprite;
        fondo.type = Image.Type.Simple;
        fondo.color = Color.white;
        EstiloBoton(boton);

        var rotuloAnterior = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (rotuloAnterior != null)
            rotuloAnterior.gameObject.SetActive(false);

        var rotulo = Texto(rect, "Rótulo", 15f, 0f, 169f, 50f, 27f, Marfil, FontStyles.Bold,
            "Continuar", "Continue", "Continuar", "继续");
        rotulo.alignment = TextAlignmentOptions.Center;
        boton.gameObject.SetActive(true);
    }

    private void AplicarIdioma(int idioma)
    {
        foreach (var (texto, idiomas) in textos)
        {
            int indice = idioma - TRADU.IdiomaEspanol;
            TipografiaInterfaz.Asignar(texto, texto.name switch
            {
                "Región" or "Rótulo" => TipografiaInterfaz.Rotulo,
                "Nombre de región" or "Título" => TipografiaInterfaz.Nombre,
                "Historia original" => TipografiaInterfaz.Relato,
                _ => TipografiaInterfaz.Detalle
            });
            texto.text = indice >= 0 && indice < idiomas.Length ? idiomas[indice] : idiomas[0];
        }

        if (idioma == TRADU.IdiomaChinoSimplificado)
            cuerpoHistoria.text = ChineseLocalization.GetDisplayText(historiaEs, historiaEn);

        ReiniciarScroll(scrollHistoria);
        if (scrollMecanica != null)
            ReiniciarScroll(scrollMecanica);
    }

    private static void ReiniciarScroll(ScrollRect scroll)
    {
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    private TextMeshProUGUI Texto(Transform padre, string nombre, float x, float y, float ancho, float alto,
        float tamano, Color color, FontStyles estilo, params string[] idiomas)
    {
        var rect = Rect(nombre, padre);
        Posicionar(rect, x, y, ancho, alto);
        var texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.color = color;
        texto.fontStyle = nombre == "Rótulo" ? FontStyles.UpperCase : estilo;
        texto.fontSize = tamano;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamano * .82f;
        texto.fontSizeMax = tamano;
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.overflowMode = TextOverflowModes.Overflow;
        texto.raycastTarget = false;
        textos.Add((texto, idiomas));
        return texto;
    }

    private static void EstiloBoton(Button boton)
    {
        var colores = ColorBlock.defaultColorBlock;
        colores.highlightedColor = new Color32(255, 229, 202, 255);
        colores.selectedColor = colores.highlightedColor;
        colores.pressedColor = new Color32(212, 188, 168, 255);
        boton.transition = Selectable.Transition.ColorTint;
        boton.colors = colores;
    }

    private static Sprite Cargar(string nombre) => Resources.Load<Sprite>(Recursos + nombre);

    private static Image SpriteEn(Transform padre, string nombre, Sprite sprite, float x, float y, float ancho, float alto)
    {
        var rect = Rect(nombre, padre);
        Posicionar(rect, x, y, ancho, alto);
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.raycastTarget = false;
        return imagen;
    }

    private static RectTransform Rect(string nombre, Transform padre)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.SetParent(padre, false);
        return rect;
    }

    private static void Posicionar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private void AnclarAlBorde(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(1f, .5f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(-MargenDerecho + (x - Ancho) * escala,
            DesplazamientoVertical + (Alto / 2f - y) * escala);
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.localScale = new Vector3(escala, escala, 1f);
    }

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
