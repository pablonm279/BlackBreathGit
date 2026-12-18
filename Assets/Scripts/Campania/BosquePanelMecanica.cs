using TMPro;
using UnityEngine;
using static KaleTavPanelMecanica;

internal sealed class BosquePanelMecanica : MonoBehaviour
{
    private readonly TMP_Text[] parrafos = new TMP_Text[3];
    private readonly RectTransform[] separadores = new RectTransform[3];
    private RectTransform panel;
    private RectTransform canvas;
    private RectTransform ancla;
    private AtributosZona zona;
    private TMP_Text titulo;
    private TMP_Text llegada;
    private TMP_FontAsset cardo;
    private TMP_FontAsset fuenteLocal;

    internal static BosquePanelMecanica Crear(AtributosZona zona, TMP_FontAsset fuenteLocal)
    {
        var letrero = zona != null ? zona.txtNombreZona : null;
        if (letrero == null || letrero.canvas == null
            || !(letrero.canvas.transform is RectTransform lienzo)
            || !(letrero.transform.parent is RectTransform anclaZona))
            return null;

        var raiz = NuevoRect("Panel de incendios", lienzo);
        raiz.gameObject.SetActive(false);

        var vista = raiz.gameObject.AddComponent<BosquePanelMecanica>();
        vista.panel = raiz;
        vista.canvas = lienzo;
        vista.ancla = anclaZona;
        vista.zona = zona;
        vista.fuenteLocal = fuenteLocal;
        vista.Construir();
        return vista;
    }

    private void Construir()
    {
        cardo = TipografiaInterfaz.Detalle;
        var fuente = cardo ?? fuenteLocal ?? TMP_Settings.defaultFontAsset;
        ConstruirMarco(panel);

        var sello = Imagen("Sello del Bosque Ardiente", panel, Color.white);
        sello.sprite = Resources.Load<Sprite>("PanelRegion/SelloBosque");
        sello.preserveAspect = true;
        sello.enabled = sello.sprite != null;
        Colocar(sello.rectTransform, Margen, 18f, 48f, 54f);

        titulo = CrearTexto(panel, "Título", fuente, 29f, Tinta, FontStyles.Bold);
        titulo.alignment = TextAlignmentOptions.MidlineLeft;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 23f;
        titulo.fontSizeMax = 29f;
        Colocar(titulo.rectTransform, 86f, 18f, Ancho - 86f - Margen, 54f);

        parrafos[0] = CrearTexto(panel, "Propagación", fuente, 20f, Tinta);
        llegada = CrearTexto(panel, "Llegada", fuente, 19f, Brasa, FontStyles.Bold);
        parrafos[1] = CrearTexto(panel, "Consecuencias", fuente, 20f, Tinta);
        parrafos[2] = CrearTexto(panel, "Lluvia", fuente, 20f, Laton);

        for (int i = 0; i < separadores.Length; i++)
            separadores[i] = Imagen("Separador de sección", panel, new Color32(80, 65, 54, 255)).rectTransform;
    }

    internal void Mostrar()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        AplicarIdioma(ZonaMecanicaTextos.ObtenerIdiomaActual());
        PosicionarBajoLaBarra(panel, canvas, ancla);
    }

    private void OnEnable()
    {
        TRADU.IdiomaActualizado += AplicarIdioma;
    }

    private void OnDisable() => TRADU.IdiomaActualizado -= AplicarIdioma;

    private void LateUpdate()
    {
        if (zona == null || zona.ID != FocosIncendioBosque.IdZona || ancla == null || !ancla.gameObject.activeInHierarchy)
        {
            gameObject.SetActive(false);
            return;
        }

        PosicionarBajoLaBarra(panel, canvas, ancla);
    }

    private void AplicarIdioma(int idioma)
    {
        var fuente = (idioma == TRADU.IdiomaChinoSimplificado ? fuenteLocal : cardo)
            ?? fuenteLocal ?? TMP_Settings.defaultFontAsset;
        var texto = FichaIncendiosBosque.Localizar(idioma);
        var brasa = ColorUtility.ToHtmlStringRGB(Brasa);
        titulo.font = TipografiaInterfaz.Nombre;
        llegada.font = fuente;
        titulo.text = texto[0];
        llegada.text = texto[2];
        parrafos[0].text = texto[1];
        parrafos[1].text = texto[3].Replace("<b>", $"<color=#{brasa}><b>").Replace("</b>", "</b></color>")
            + "\n\n" + texto[4] + "\n" + texto[5];
        parrafos[2].text = texto[6];

        const float anchoTexto = Ancho - Margen * 2f;
        float y = 80f;
        for (int i = 0; i < parrafos.Length; i++)
        {
            Colocar(separadores[i], Margen, y, anchoTexto, 1f);
            y += 10f;
            if (i == 1)
                y += ColocarTexto(llegada, anchoTexto, y) + 3f;

            parrafos[i].font = fuente;
            y += ColocarTexto(parrafos[i], anchoTexto, y) + 10f;
        }
        panel.sizeDelta = new Vector2(Ancho, y + 12f);
    }

    private static float ColocarTexto(TMP_Text texto, float ancho, float y)
    {
        float alto = texto.GetPreferredValues(texto.text, ancho, Mathf.Infinity).y + 5f;
        Colocar(texto.rectTransform, Margen, y, ancho, alto);
        return alto;
    }
}
