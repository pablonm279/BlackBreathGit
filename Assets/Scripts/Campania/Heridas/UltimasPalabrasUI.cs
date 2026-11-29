using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Boton "Últimas palabras" bajo el retrato grande del menu de personaje y su ventana para escribirlas.
// Todo se arma por codigo para no tocar el prefab del menu.
public static class UltimasPalabrasUI
{
    private static readonly Color ColorPanel = new Color(0.09f, 0.075f, 0.065f, 0.97f);
    private static readonly Color ColorBorde = new Color(0.55f, 0.42f, 0.25f, 1f);
    private static readonly Color ColorTexto = new Color(0.9f, 0.84f, 0.72f, 1f);
    private static readonly Color ColorTenue = new Color(0.7f, 0.64f, 0.55f, 1f);
    private static readonly Color ColorBoton = new Color(0.22f, 0.16f, 0.11f, 1f);

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    private static GameObject ventana;

    public static bool VentanaAbierta => ventana != null;

    public static void Asegurar(Image retrato, TMP_FontAsset fuente, Personaje personaje)
    {
        if (retrato == null)
        {
            return;
        }

        Transform existente = retrato.transform.Find("BtnUltimasPalabras");
        GameObject boton = existente != null ? existente.gameObject : CrearBoton(retrato.transform, fuente);
        bool visible = personaje != null && !personaje.Camp_Muerto;
        boton.SetActive(visible);
        if (!visible)
        {
            return;
        }

        boton.transform.SetAsLastSibling();
        TextMeshProUGUI texto = boton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto != null)
        {
            bool escritas = !string.IsNullOrEmpty(personaje.UltimasPalabras);
            string etiqueta = T("Últimas palabras", "Last words", "Últimas palavras", "遗言");
            texto.text = escritas ? "<color=#E2BE62>" + etiqueta + "</color>" : etiqueta; // dorado = ya escritas
        }

        Button componente = boton.GetComponent<Button>();
        componente.onClick.RemoveAllListeners();
        componente.onClick.AddListener(() => AbrirVentana(retrato, fuente, personaje));
    }

    private static GameObject CrearBoton(Transform padre, TMP_FontAsset fuente)
    {
        GameObject boton = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        boton.name = "BtnUltimasPalabras";
        RectTransform rect = boton.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 6f);
        rect.sizeDelta = new Vector2(190f, 30f);
        boton.GetComponent<Image>().color = new Color(ColorBoton.r, ColorBoton.g, ColorBoton.b, 0.85f);
        EstilarTexto(boton.GetComponentInChildren<TextMeshProUGUI>(true), fuente, 17f, ColorTexto);
        return boton;
    }

    private static void AbrirVentana(Image retrato, TMP_FontAsset fuente, Personaje personaje)
    {
        if (personaje == null || retrato == null || retrato.canvas == null)
        {
            return;
        }

        CerrarVentana();
        Transform raiz = retrato.canvas.rootCanvas.transform;

        ventana = new GameObject("VentanaUltimasPalabras", typeof(RectTransform), typeof(Image));
        RectTransform fondo = ventana.GetComponent<RectTransform>();
        fondo.SetParent(raiz, false);
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = Vector2.zero;
        fondo.offsetMax = Vector2.zero;
        ventana.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        fondo.SetAsLastSibling();

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rectPanel = panel.GetComponent<RectTransform>();
        rectPanel.SetParent(fondo, false);
        rectPanel.sizeDelta = new Vector2(680f, 340f);
        panel.GetComponent<Image>().color = ColorPanel;
        Outline borde = panel.GetComponent<Outline>();
        borde.effectColor = ColorBorde;
        borde.effectDistance = new Vector2(2f, -2f);

        TextMeshProUGUI titulo = CrearTexto(rectPanel, T("Últimas palabras de ", "Last words of ", "Últimas palavras de ", "遗言：") + personaje.sNombre,
            fuente, 28f, ColorTexto, new Vector2(0f, 128f), new Vector2(620f, 44f));
        titulo.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
        CrearTexto(rectPanel, T(
            "Si cae para siempre, la Bitácora y el Obituario recordarán estas palabras. Si las dejas vacías, dirá algo propio de su clase.",
            "If they fall for good, the Journal and the Obituary will remember these words. Leave them empty and they will say something of their own class.",
            "Se cair para sempre, o Diário e o Obituário lembrarão estas palavras. Se ficarem vazias, dirá algo próprio da sua classe.",
            "若其永远倒下，日志与悼词将铭记这些话。若留空，他会说出符合其职业的话。"),
            fuente, 18f, ColorTenue, new Vector2(0f, 78f), new Vector2(620f, 56f)).fontStyle = FontStyles.Italic;

        GameObject campo = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        RectTransform rectCampo = campo.GetComponent<RectTransform>();
        rectCampo.SetParent(rectPanel, false);
        rectCampo.anchoredPosition = new Vector2(0f, -8f);
        rectCampo.sizeDelta = new Vector2(620f, 100f);
        campo.GetComponent<Image>().color = new Color(0.16f, 0.13f, 0.1f, 1f);
        TMP_InputField input = campo.GetComponent<TMP_InputField>();
        input.characterLimit = UltimasPalabras.MaxCaracteres;
        input.lineType = TMP_InputField.LineType.MultiLineSubmit;
        input.richText = false;
        EstilarTexto(input.textComponent as TextMeshProUGUI, fuente, 20f, ColorTexto);
        input.textComponent.alignment = TextAlignmentOptions.TopLeft;
        input.textComponent.textWrappingMode = TextWrappingModes.Normal;
        if (input.placeholder is TextMeshProUGUI placeholder)
        {
            EstilarTexto(placeholder, fuente, 20f, new Color(ColorTenue.r, ColorTenue.g, ColorTenue.b, 0.55f));
            placeholder.text = UltimasPalabras.DeClase(personaje.IDClase, 0);
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.alignment = TextAlignmentOptions.TopLeft;
            placeholder.textWrappingMode = TextWrappingModes.Normal;
        }
        input.text = personaje.UltimasPalabras ?? string.Empty;

        UnityEngine.Events.UnityAction guardar = () =>
        {
            personaje.UltimasPalabras = UltimasPalabras.Limpiar(input.text);
            CerrarVentana();
            Asegurar(retrato, fuente, personaje);
        };
        input.onSubmit.AddListener(_ => guardar()); // Enter guarda
        CrearBotonVentana(rectPanel, fuente, T("Guardar", "Save", "Salvar", "保存"), new Vector2(-120f, -124f), guardar);
        CrearBotonVentana(rectPanel, fuente, T("Cancelar", "Cancel", "Cancelar", "取消"), new Vector2(120f, -124f), CerrarVentana);

        input.ActivateInputField();
    }

    public static void CerrarVentana()
    {
        if (ventana != null)
        {
            Object.Destroy(ventana);
            ventana = null;
        }
    }

    private static void CrearBotonVentana(RectTransform padre, TMP_FontAsset fuente, string texto, Vector2 posicion, UnityEngine.Events.UnityAction accion)
    {
        GameObject boton = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        RectTransform rect = boton.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(200f, 44f);
        boton.GetComponent<Image>().color = ColorBoton;
        TextMeshProUGUI etiqueta = boton.GetComponentInChildren<TextMeshProUGUI>(true);
        EstilarTexto(etiqueta, fuente, 22f, ColorTexto);
        etiqueta.text = texto;
        boton.GetComponent<Button>().onClick.AddListener(accion);
    }

    private static TextMeshProUGUI CrearTexto(RectTransform padre, string texto, TMP_FontAsset fuente, float tamano, Color color, Vector2 posicion, Vector2 tamanoCaja)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamanoCaja;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        EstilarTexto(tmp, fuente, tamano, color);
        tmp.text = texto;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void EstilarTexto(TextMeshProUGUI tmp, TMP_FontAsset fuente, float tamano, Color color)
    {
        if (tmp == null)
        {
            return;
        }

        if (fuente != null)
        {
            tmp.font = fuente;
        }

        tmp.fontSize = tamano;
        tmp.color = color;
    }
}
