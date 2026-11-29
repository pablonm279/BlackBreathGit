using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class VistaCampaniaUI
{
    internal static readonly Color Marfil = new Color32(236, 220, 192, 255);
    internal static readonly Color Bronce = new Color32(185, 153, 107, 255);
    static TMP_FontAsset fuente;
    static Material material;
    static Texture2D placa;
    static Sprite marcoConsulta;
    static Sprite marcoDesenlace;

    internal static void MarcoDeConsulta(RectTransform rect, bool sobrio = false, bool raycast = false)
    {
        Sprite marco = sobrio ? marcoDesenlace : marcoConsulta;
        if (marco == null)
        {
            string recurso = sobrio ? "tooltiptopbar" : "PanelEventosCampania/FondoNodoRecursos";
            var textura = Resources.Load<Texture2D>(recurso);
            if (textura != null)
            {
                float esquina = sobrio ? 106f : 154f;
                marco = Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f),
                    100f, 0, SpriteMeshType.FullRect, new Vector4(esquina, esquina, esquina, esquina));
                marco.hideFlags = HideFlags.HideAndDontSave;
                if (sobrio)
                    marcoDesenlace = marco;
                else
                    marcoConsulta = marco;
            }
        }
        var imagen = Sólido(rect, marco != null ? Color.white : new Color32(18, 17, 16, 255), raycast);
        imagen.sprite = marco;
        imagen.type = Image.Type.Sliced;
        imagen.pixelsPerUnitMultiplier = sobrio ? 4f : 4.75f;
    }

    internal static RectTransform Rect(Transform padre, string nombre)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        return rect;
    }

    internal static void Ubicar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    internal static Image Sólido(RectTransform rect, Color color, bool raycast = false)
    {
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = raycast;
        return imagen;
    }

    internal static RawImage Textura(RectTransform rect, Texture2D textura, bool raycast = false)
    {
        var fondo = rect.gameObject.AddComponent<RawImage>();
        fondo.texture = textura;
        fondo.raycastTarget = raycast;
        return fondo;
    }

    internal static TextMeshProUGUI Texto(Transform padre, string nombre, float tamaño, Color color,
        TextAlignmentOptions alineación = TextAlignmentOptions.TopLeft, FontStyles estilo = FontStyles.Normal)
    {
        if (fuente == null)
            fuente = Resources.Load<TMP_FontAsset>("Fuentes/Cardo/Cardo-Regular SDF");
        if (material == null && fuente != null && fuente.material != null)
        {
            material = new Material(fuente.material) { name = "Cardo - Inspección de campaña" };
            material.SetFloat("_WeightNormal", 0);
            material.SetFloat("_WeightBold", 0.28f);
            material.SetFloat("_FaceDilate", 0.01f);
        }

        var texto = Rect(padre, nombre).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            texto.font = fuente;
        if (material != null)
            texto.fontSharedMaterial = material;
        texto.fontSize = tamaño;
        texto.fontStyle = estilo;
        texto.alignment = alineación;
        texto.color = color;
        texto.lineSpacing = -12;
        texto.raycastTarget = false;
        return texto;
    }

    internal static void AjustarTexto(TextMeshProUGUI texto, float mínimo, float máximo)
    {
        texto.enableAutoSizing = true;
        texto.fontSizeMin = mínimo;
        texto.fontSizeMax = máximo;
    }

    internal static BotonEventoCampania Botón(RectTransform rect, TextMeshProUGUI etiqueta, UnityEngine.Events.UnityAction acción)
    {
        if (placa == null)
            placa = Resources.Load<Texture2D>("PanelEventosCampania/PlacaDecision");
        var superficie = Textura(rect, placa, true);
        superficie.uvRect = new Rect(0, 0.243f, 1, 0.521f);

        var botón = rect.gameObject.AddComponent<BotonEventoCampania>();
        botón.Configurar(superficie, etiqueta, acción);
        return botón;
    }

    internal static string T(string texto) => TRADU.i != null ? TRADU.i.Traducir(texto) : texto;

    internal static string L(string es, string en, string pt, string zh)
    {
        return (TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol) switch
        {
            TRADU.IdiomaIngles => en,
            TRADU.IdiomaPortugues => pt,
            TRADU.IdiomaChinoSimplificado => zh,
            _ => es
        };
    }
}


