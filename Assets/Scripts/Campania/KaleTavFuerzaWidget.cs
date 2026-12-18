using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class KaleTavFuerzaWidget : MonoBehaviour
{
    const float AltoInteriorBarra = 48f;
    const float MargenMedallonClima = 103f;
    const float MargenPresagios = 9f;
    // Regiones del atlas de brasas, en píxeles desde la esquina inferior izquierda.
    static readonly Rect[] Ranuras =
    {
        new Rect(177, 20, 143, 35),
        new Rect(355, 20, 143, 35),
        new Rect(536, 20, 144, 35),
        new Rect(716, 20, 144, 35),
    };
    static Sprite[] spritesRanuras;
    readonly Image[] segmentos = new Image[Ranuras.Length];
    AtributosZona zona;
    CampaignManager campaña;
    RectTransform titulo;
    RectTransform contenedor;
    RectTransform fondoBarra;
    RectTransform iconoPresagios;
    RectTransform placa;
    Vector2 posicionTituloOriginal;
    Vector2 tamañoTituloOriginal;
    Vector4 margenTituloOriginal;
    Color colorTituloOriginal;
    TextAlignmentOptions alineacionTituloOriginal;
    float fuenteTituloOriginal;
    bool autoTamañoTituloOriginal;
    TMP_Text numero;
    CanvasGroup grupo;
    int fuerza;
    float llenado;
    float destello;
    bool mostrar;

    internal static KaleTavFuerzaWidget Crear(AtributosZona zona, CampaignManager campaña)
    {
        if (zona.txtNombreZona == null || !(zona.txtNombreZona.transform.parent is RectTransform contenedor)) return null;

        var marco = Resources.Load<Sprite>("Imagenes/kaletav_grabados_barra");
        if (marco == null) return null;

        var objeto = new GameObject("Fuerza Kale'Tav", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)) { layer = contenedor.gameObject.layer };
        objeto.transform.SetParent(contenedor, false);
        objeto.transform.SetAsFirstSibling();
        // Canvas propio: las ranuras laten cada cuadro y asi no obligan a rearmar toda la barra superior.
        objeto.AddComponent<Canvas>();
        var widget = objeto.AddComponent<KaleTavFuerzaWidget>();
        widget.Construir(zona, campaña, marco);
        return widget;
    }

    void Construir(AtributosZona atributos, CampaignManager manager, Sprite arte)
    {
        zona = atributos;
        campaña = manager;
        var textoZona = zona.txtNombreZona;
        titulo = textoZona.rectTransform;
        posicionTituloOriginal = titulo.anchoredPosition;
        tamañoTituloOriginal = titulo.sizeDelta;
        margenTituloOriginal = textoZona.margin;
        alineacionTituloOriginal = textoZona.alignment;
        colorTituloOriginal = textoZona.color;
        fuenteTituloOriginal = textoZona.fontSize;
        autoTamañoTituloOriginal = textoZona.enableAutoSizing;

        placa = (RectTransform)transform;
        contenedor = (RectTransform)placa.parent;
        var barra = contenedor.parent;
        fondoBarra = barra != null ? barra.Find("TopBarImagen") as RectTransform : null;
        iconoPresagios = barra != null ? barra.Find("CPresagios/Oro") as RectTransform : null;
        GetComponent<Image>().sprite = arte;
        grupo = GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;

        var atlas = Resources.Load<Texture2D>("Imagenes/kaletav_encabezado_b_brasas");
        if (atlas != null)
        {
            if (spritesRanuras == null)
            {
                spritesRanuras = new Sprite[Ranuras.Length];
                for (int i = 0; i < Ranuras.Length; i++)
                    spritesRanuras[i] = Sprite.Create(atlas, Ranuras[i], new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            }
            var escala = new Vector2(1f / atlas.width, 1f / atlas.height);
            for (int i = 0; i < Ranuras.Length; i++)
            {
                var ranura = Ranuras[i];
                var segmento = Dibujar("Ranura " + (i + 1), transform);
                segmento.rectTransform.anchorMin = Vector2.Scale(ranura.min, escala);
                segmento.rectTransform.anchorMax = Vector2.Scale(ranura.max, escala);
                segmento.rectTransform.offsetMin = Vector2.zero;
                segmento.rectTransform.offsetMax = Vector2.zero;
                segmento.sprite = spritesRanuras[i];
                segmento.type = Image.Type.Filled;
                segmento.fillMethod = Image.FillMethod.Horizontal;
                segmento.fillOrigin = (int)Image.OriginHorizontal.Left;
                segmentos[i] = segmento;
            }
        }

        var etiqueta = new GameObject("Valor", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = gameObject.layer };
        etiqueta.transform.SetParent(transform, false);
        var rect = (RectTransform)etiqueta.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.91f, .31f);
        rect.sizeDelta = new Vector2(34f, 20f);
        numero = etiqueta.GetComponent<TextMeshProUGUI>();
        numero.font = TipografiaInterfaz.Datos;
        numero.fontSize = 18f;
        numero.enableAutoSizing = true;
        numero.fontSizeMin = 12f;
        numero.fontSizeMax = 18f;
        numero.alignment = TextAlignmentOptions.Center;
        numero.raycastTarget = false;
        numero.color = new Color(.88f, .73f, .66f);
        numero.text = "0";

        fuerza = KaleTavRituales.FuerzaActual;
        llenado = fuerza;
        numero.text = fuerza.ToString();
        LateUpdate();
    }

    static Image Dibujar(string nombre, Transform padre)
    {
        var hijo = new GameObject(nombre, typeof(RectTransform), typeof(Image)) { layer = padre.gameObject.layer };
        hijo.transform.SetParent(padre, false);
        var imagen = hijo.GetComponent<Image>();
        imagen.color = Color.clear;
        imagen.raycastTarget = false;
        return imagen;
    }

    void OnEnable()
    {
        KaleTavRituales.AlCambiarFuerza += AlCambiarFuerza;
        if (numero == null) return;
        fuerza = KaleTavRituales.FuerzaActual;
        llenado = fuerza;
        numero.text = fuerza.ToString();
        LateUpdate();
    }

    void OnDisable()
    {
        KaleTavRituales.AlCambiarFuerza -= AlCambiarFuerza;
        MostrarEncabezado(false);
    }

    void MostrarEncabezado(bool visible)
    {
        if (mostrar == visible || titulo == null || grupo == null) return;
        mostrar = visible;
        grupo.alpha = visible ? 1f : 0f;
        // El disparador del contenedor del título también recibe el hover de este panel hijo.
        grupo.blocksRaycasts = visible;
        if (!visible)
        {
            titulo.anchoredPosition = posicionTituloOriginal;
            titulo.sizeDelta = tamañoTituloOriginal;
        }
        var texto = zona.txtNombreZona;
        texto.margin = visible ? Vector4.zero : margenTituloOriginal;
        texto.alignment = visible ? TextAlignmentOptions.Center : alineacionTituloOriginal;
        texto.color = visible ? new Color(.83f, .78f, .68f) : colorTituloOriginal;
        texto.enableAutoSizing = !visible && autoTamañoTituloOriginal;
        texto.fontSize = visible ? 21f : fuenteTituloOriginal;
    }

    void AlinearConBarra()
    {
        // La textura nativa conserva ambos bordes. Los grabados ocupan el tramo entre clima y presagios.
        Rect espacio = contenedor.rect;
        if (fondoBarra != null && iconoPresagios != null)
        {
            Vector2 izquierda = contenedor.InverseTransformPoint(
                fondoBarra.TransformPoint(fondoBarra.rect.xMin, 0f, 0f));
            Vector2 derecha = contenedor.InverseTransformPoint(
                iconoPresagios.TransformPoint(iconoPresagios.rect.xMin, iconoPresagios.rect.center.y, 0f));
            float inicio = izquierda.x + MargenMedallonClima;
            float fin = derecha.x - MargenPresagios;
            if (fin - inicio >= 240f)
                espacio = Rect.MinMaxRect(inicio, derecha.y - 2f - AltoInteriorBarra * .5f,
                    fin, derecha.y - 2f + AltoInteriorBarra * .5f);
        }

        Vector2 centro = espacio.center - contenedor.rect.center;
        Vector2 tamaño = new Vector2(espacio.width, AltoInteriorBarra);
        if (placa.anchoredPosition != centro) placa.anchoredPosition = centro;
        if (placa.sizeDelta != tamaño) placa.sizeDelta = tamaño;
        Vector2 centroTitulo = centro + new Vector2(0f, 12f);
        Vector2 tamañoTitulo = new Vector2(espacio.width * .74f, 24f);
        if (titulo.anchoredPosition != centroTitulo) titulo.anchoredPosition = centroTitulo;
        if (titulo.sizeDelta != tamañoTitulo) titulo.sizeDelta = tamañoTitulo;
    }

    void AlCambiarFuerza(int anterior, int nueva)
    {
        if (nueva > anterior) MarcarPulso();
    }

    internal void MarcarPulso() => destello = 1f;

    void LateUpdate()
    {
        if (titulo == null || campaña == null) return;

        bool visible = KaleTavRituales.EstaEnPasoVientoHelado() && titulo.gameObject.activeSelf;
        MostrarEncabezado(visible);
        if (!visible) return;
        AlinearConBarra();

        int actual = KaleTavRituales.FuerzaActual;
        if (fuerza != actual)
        {
            // Las partidas restauradas no emiten el evento; al leer la partida, se muestra el valor guardado.
            if (destello <= 0f) llenado = actual;
            fuerza = actual;
            numero.text = fuerza.ToString();
        }

        llenado = Mathf.MoveTowards(llenado, actual, Time.unscaledDeltaTime * 4.6f);
        destello = Mathf.MoveTowards(destello, 0f, Time.unscaledDeltaTime * 1.4f);
        AnimarRanuras();
    }

    void AnimarRanuras()
    {
        float intensidad = llenado / KaleTavRituales.FuerzaMaxima;
        float tiempo = Time.unscaledTime;
        for (int i = 0; i < segmentos.Length; i++)
        {
            var segmento = segmentos[i];
            if (segmento == null) continue;
            float nivel = Mathf.Clamp01(llenado - i);
            float calor = i / (float)(segmentos.Length - 1);
            float respiracion = .95f + .045f * Mathf.Sin(tiempo * 5.7f + i * 2.1f);
            float luz = Mathf.Clamp01((.70f + calor * .26f + intensidad * .11f) * respiracion + destello * .18f);
            segmento.fillAmount = nivel;
            segmento.color = new Color(luz, luz, luz, Mathf.Clamp01(.45f + calor * .28f + intensidad * .28f + destello * .17f));
        }

        numero.color = Color.Lerp(new Color(.76f, .70f, .57f), new Color(1f, .85f, .63f), intensidad);
    }
}
