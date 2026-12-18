using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

internal sealed class PanelTutorialCombate : MonoBehaviour
{
    private const float Margen = 46f;
    private const float InicioCuerpo = 105f;
    private const string ColorEnfasis = "#EFCCA0";
    private const string ColorOrden = "#F2CC65";
    private static readonly Color Marfil = new Color32(235, 224, 208, 255);
    private static readonly Color Bronce = new Color32(150, 117, 72, 255);
    private static readonly Color Costura = new Color32(97, 76, 55, 255);
    private static readonly Color Amarillo = new Color32(242, 204, 101, 255);
    private static readonly Color DoradoTitulo = new Color32(240, 208, 125, 255);
    private static Material materialFlechas;

    internal float AltoOriginal { get; private set; }

    private RectTransform panel;
    private float recortePorBorde;
    private RectTransform contenido;
    private RectTransform separador;
    private RectTransform marcaOrden;
    private TextMeshProUGUI titulo;
    private TextMeshProUGUI cuerpo;
    private TextMeshProUGUI orden;
    private TextMeshProUGUI tituloOriginal;
    private TextMeshProUGUI cuerpoOriginal;
    private Transform anterior;
    private Transform siguiente;
    private Transform omitir;
    private Button botonSiguiente;
    private Button botonOmitir;
    private RawImage brilloSiguiente;
    private Material materialBrilloSiguiente;
    private int parrafosDeOrden;
    private int ordenDentroDelCuerpo;
    private string textoPersonalizado;
    private string ultimoTitulo;
    private string ultimoCuerpo;
    private string explicacion;
    private Vector2 ultimoTamano;
    private float ultimaFuenteOrden;
    private bool ultimaNavegacion;
    private bool tieneOrden;

    internal static void Mostrar(GameObject paso, Transform textoDelIdioma, int parrafosDeOrden, int ordenDentroDelCuerpo,
        string textoPersonalizado = null)
    {
        if (textoDelIdioma == null ||
            !textoDelIdioma.TryGetComponent<TextMeshProUGUI>(out var cuerpoFuente) ||
            !(textoDelIdioma.Find("Encabezado") is Transform encabezado) ||
            !encabezado.TryGetComponent<TextMeshProUGUI>(out var tituloFuente) ||
            !paso.TryGetComponent<Image>(out var fondo))
            return;

        if (!paso.TryGetComponent<PanelTutorialCombate>(out var vista))
        {
            vista = paso.AddComponent<PanelTutorialCombate>();
            vista.Construir(fondo, cuerpoFuente.font, tituloFuente.font);
        }

        // Los textos de escena siguen siendo las claves de traducción, incluidos los del chino.
        cuerpoFuente.enabled = false;
        tituloFuente.enabled = false;
        vista.cuerpoOriginal = cuerpoFuente;
        vista.tituloOriginal = tituloFuente;
        vista.parrafosDeOrden = parrafosDeOrden;
        vista.ordenDentroDelCuerpo = ordenDentroDelCuerpo;
        vista.textoPersonalizado = textoPersonalizado;
        vista.Actualizar();
    }

    private void Construir(Image fondo, TMP_FontAsset fuenteCuerpo, TMP_FontAsset fuenteTitulo)
    {
        panel = fondo.rectTransform;
        AltoOriginal = panel.rect.height;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, AltoOriginal * 0.95f);
        recortePorBorde = (AltoOriginal - panel.rect.height) * 0.5f;
        fondo.sprite = null;
        fondo.overrideSprite = null;
        fondo.material = null;
        fondo.type = Image.Type.Simple;
        fondo.preserveAspect = false;
        fondo.color = Bronce;

        anterior = transform.Find("Anterior");
        siguiente = transform.Find("Siguiente");
        omitir = transform.Find("Omitir");
        DorarFlecha(anterior);
        DorarFlecha(siguiente);
        if (anterior is RectTransform rectAnterior && siguiente != null)
            rectAnterior.anchoredPosition += Vector2.left * 10f;
        botonSiguiente = siguiente != null ? siguiente.GetComponent<Button>() : null;
        botonOmitir = omitir != null ? omitir.GetComponent<Button>() : null;
        CrearBrilloSiguiente();

        contenido = NuevoRect(panel, "Bitácora de cuero");
        Estirar(contenido, 0f);
        contenido.SetAsFirstSibling();
        Estirar(CrearImagen(contenido, "Borde interior", new Color32(25, 20, 20, 255)), 1.5f);
        Estirar(CrearImagen(contenido, "Costura", Costura), 7f);
        Estirar(CrearImagen(contenido, "Fondo", new Color32(31, 25, 24, 255)), 8.5f);
        var cuero = Resources.Load<Texture2D>("Imagenes/cuero");
        if (cuero != null)
        {
            var textura = NuevoRect(contenido, "Grano del cuero").gameObject.AddComponent<RawImage>();
            textura.texture = cuero;
            textura.uvRect = new Rect(.12f, .14f, .76f, .72f);
            textura.color = new Color32(179, 174, 165, 165);
            textura.raycastTarget = false;
            Estirar(textura.rectTransform, 8.5f);
        }
        Estirar(CrearImagen(contenido, "Oscurecimiento del fondo", new Color(0f, 0f, 0f, 0.1f)), 8.5f);

        for (int esquina = 0; esquina < 4; esquina++)
        {
            var ancla = new Vector2(esquina & 1, esquina >> 1);
            var remate = CrearImagen(contenido, "Remate del marco", Bronce);
            remate.anchorMin = remate.anchorMax = ancla;
            remate.anchoredPosition = (Vector2.one - ancla * 2f) * 16f;
            remate.sizeDelta = Vector2.one * 6f;
            remate.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        var adorno = CrearImagen(contenido, "Rombo de bronce", Bronce);
        CentrarAdorno(adorno, 0f, 9f, 9f);
        adorno.localRotation = Quaternion.Euler(0f, 0f, 45f);
        CentrarAdorno(CrearImagen(contenido, "Línea izquierda", Costura), -58f, 79f, 1.4f);
        CentrarAdorno(CrearImagen(contenido, "Línea derecha", Costura), 58f, 79f, 1.4f);

        var detalle = TipografiaInterfaz.Detalle ?? fuenteCuerpo;
        var encabezado = TipografiaInterfaz.Nombre ?? fuenteTitulo;
        titulo = CrearTexto("Título de combate", encabezado, 36f, 27f, DoradoTitulo, TextAlignmentOptions.Midline);
        cuerpo = CrearTexto("Explicación de combate", detalle, 29f, 17.5f, Marfil, TextAlignmentOptions.TopLeft);
        orden = CrearTexto("Instrucción de combate", TipografiaInterfaz.Datos ?? detalle, 29f, 21f, Amarillo, TextAlignmentOptions.TopLeft);
        separador = CrearImagen(contenido, "Separador de la instrucción", Costura);
        marcaOrden = CrearImagen(contenido, "Rombo de la instrucción", Amarillo);
        marcaOrden.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    private static void DorarFlecha(Transform control)
    {
        if (control == null || !control.TryGetComponent<Image>(out var imagen))
            return;

        if (materialFlechas == null)
        {
            var shader = Resources.Load<Shader>("Tutoriales/FlechaDorada");
            if (shader == null)
                return;

            materialFlechas = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        imagen.material = materialFlechas;
        imagen.color = Color.white;
    }

    private void CrearBrilloSiguiente()
    {
        if (botonSiguiente == null || !(botonSiguiente.targetGraphic is Image flecha) || flecha.sprite == null)
            return;

        var shader = Resources.Load<Shader>("Tutoriales/HaloObjetivo");
        if (shader == null)
            return;

        const float difusion = 2.8f;
        var rect = flecha.rectTransform;
        Vector2 tamano = rect.rect.size;
        Sprite sprite = flecha.sprite;
        materialBrilloSiguiente = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        materialBrilloSiguiente.SetTexture("_Silueta", sprite.texture);
        materialBrilloSiguiente.SetVector("_UvsSilueta", DataUtility.GetOuterUV(sprite));
        materialBrilloSiguiente.SetVector("_Zona", new Vector4(tamano.x, tamano.y, difusion, 0f));
        materialBrilloSiguiente.SetFloat("_UsarSilueta", 1f);

        brilloSiguiente = NuevoRect(rect, "Brillo de avance").gameObject.AddComponent<RawImage>();
        brilloSiguiente.material = materialBrilloSiguiente;
        brilloSiguiente.raycastTarget = false;
        Estirar(brilloSiguiente.rectTransform, -difusion);
    }

    private void ActualizarBrilloSiguiente()
    {
        if (brilloSiguiente == null)
            return;

        bool disponible = BotonDisponible(botonSiguiente);
        brilloSiguiente.enabled = disponible;
        if (!disponible)
            return;

        float pulso = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.8f);
        float alpha = (BotonDisponible(botonOmitir) ? .21f : .32f) + .16f * pulso;
        brilloSiguiente.color = new Color(1f, .79f, .33f, alpha);
    }

    private static bool BotonDisponible(Button boton) => boton != null && boton.isActiveAndEnabled && boton.IsInteractable();

    private void OnDestroy()
    {
        if (materialBrilloSiguiente != null)
            Destroy(materialBrilloSiguiente);
    }

    private void LateUpdate() => Actualizar();

    private void Actualizar()
    {
        ActualizarBrilloSiguiente();
        if (cuerpoOriginal == null || tituloOriginal == null)
            return;

        string textoCuerpo = textoPersonalizado ?? cuerpoOriginal.text;
        bool cambioTexto = textoCuerpo != ultimoCuerpo || tituloOriginal.text != ultimoTitulo;
        if (cambioTexto)
        {
            ultimoTitulo = tituloOriginal.text;
            ultimoCuerpo = textoCuerpo;
            titulo.text = ultimoTitulo;
            var texto = SepararTexto(ultimoCuerpo, parrafosDeOrden, ordenDentroDelCuerpo);
            explicacion = texto.explicacion;
            string instruccion = texto.instruccion;
            orden.text = instruccion;
            tieneOrden = instruccion.Length > 0;
            orden.gameObject.SetActive(tieneOrden);
            separador.gameObject.SetActive(tieneOrden);
            marcaOrden.gameObject.SetActive(tieneOrden);
        }

        bool navegacion = HayBotonVisible(anterior) || HayBotonVisible(siguiente) || HayBotonVisible(omitir);
        Vector2 tamano = panel.rect.size;
        if (!cambioTexto && tamano == ultimoTamano && navegacion == ultimaNavegacion &&
            Mathf.Approximately(ultimaFuenteOrden, orden.fontSizeMax))
            return;

        cuerpo.text = navegacion ? explicacion.Replace("\n\n", "\n") : explicacion;
        ultimoTamano = tamano;
        ultimaNavegacion = navegacion;
        ultimaFuenteOrden = orden.fontSizeMax;
        float ancho = Mathf.Max(1f, tamano.x - 2f * Margen);
        // Repartir el recorte entre ambos márgenes para que el texto conserve su espacio.
        float inicioCuerpo = InicioCuerpo - recortePorBorde;
        float fondo = tamano.y - (navegacion ? 105f : 33f) + recortePorBorde;
        Colocar(titulo.rectTransform, Margen, 38f - recortePorBorde, ancho, 53f);
        float altoCuerpo = Mathf.Max(1f, fondo - inicioCuerpo);
        if (tieneOrden)
        {
            const float sangria = 24f;
            float altoOrden = orden.GetPreferredValues(orden.text, ancho - sangria, Mathf.Infinity).y + 5f;
            altoOrden = Mathf.Clamp(altoOrden, 37f, Mathf.Max(37f, altoCuerpo * .46f));
            float yOrden = fondo - altoOrden;
            Colocar(separador, Margen, yOrden - 13f, ancho, 1f);
            Colocar(marcaOrden, Margen + 2f, yOrden + 15f, 6f, 6f);
            Colocar(orden.rectTransform, Margen + sangria, yOrden, ancho - sangria, altoOrden);
            altoCuerpo = Mathf.Max(1f, yOrden - inicioCuerpo - 22f);
        }
        Colocar(cuerpo.rectTransform, Margen, inicioCuerpo, ancho, altoCuerpo);
    }

    private static bool HayBotonVisible(Transform boton) => boton != null && boton.gameObject.activeSelf;

    internal static (string explicacion, string instruccion) SepararTexto(string texto, int parrafosDeOrden, int ordenDentroDelCuerpo)
    {
        texto = Regex.Replace((texto ?? string.Empty).Replace("\r\n", "\n"), @"[ \t]{2,}", " ").Trim();
        var parrafos = Regex.Split(texto, @"\n(?:[ \t]*\n)+");
        for (int i = 0; i < parrafos.Length; i++)
            parrafos[i] = parrafos[i].Trim();

        int inicioOrden = parrafos.Length - Mathf.Min(parrafosDeOrden, Mathf.Max(0, parrafos.Length - 1));
        for (int i = 0; i < inicioOrden; i++)
        {
            parrafos[i] = i == ordenDentroDelCuerpo
                ? $"<color={ColorOrden}>{parrafos[i]}</color>"
                : parrafos[i].Replace("<b>", $"<color={ColorEnfasis}><b>")
                    .Replace("</b>", "</b></color>").Replace("</B>", "</b></color>");
        }

        string explicacion = string.Join("\n\n", parrafos, 0, inicioOrden);
        string instruccion = string.Join("\n", parrafos, inicioOrden, parrafos.Length - inicioOrden);
        return (explicacion, instruccion);
    }

    private TextMeshProUGUI CrearTexto(string nombre, TMP_FontAsset fuente, float tamano, float minimo, Color color,
        TextAlignmentOptions alineacion)
    {
        var texto = NuevoRect(contenido, nombre).gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = fuente ?? TMP_Settings.defaultFontAsset;
        texto.color = color;
        texto.fontSize = tamano;
        texto.fontSizeMin = minimo;
        texto.fontSizeMax = tamano;
        texto.enableAutoSizing = true;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.alignment = alineacion;
        texto.lineSpacing = -7f;
        texto.paragraphSpacing = -4f;
        texto.raycastTarget = false;
        return texto;
    }

    private static RectTransform CrearImagen(RectTransform padre, string nombre, Color color)
    {
        var imagen = NuevoRect(padre, nombre).gameObject.AddComponent<Image>();
        imagen.raycastTarget = false;
        imagen.color = color;
        return imagen.rectTransform;
    }

    private static RectTransform NuevoRect(RectTransform padre, string nombre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform)) { layer = padre.gameObject.layer };
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        return rect;
    }

    private static void Estirar(RectTransform rect, float margen)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margen;
        rect.offsetMax = Vector2.one * -margen;
    }

    private void CentrarAdorno(RectTransform rect, float x, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -24f + recortePorBorde);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private static void Colocar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }
}
