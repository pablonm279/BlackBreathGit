using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// El rectángulo del texto se ajusta al idioma. Las dos lanzas nacen en sus bordes.
public sealed class RotuloInicioBatalla : MaskableGraphic
{
    private const float Largo = 128f;
    private const float Margen = 20f;
    private static readonly Color32 BronceClaro = new Color32(227, 199, 144, 255);
    private static readonly Color32 BronceOscuro = new Color32(131, 96, 52, 255);
    private TextMeshProUGUI titulo;
    private CanvasGroup grupo;
    private float apertura;

    internal static RotuloInicioBatalla Preparar(TextMeshProUGUI texto)
    {
        var existente = texto.GetComponentInChildren<RotuloInicioBatalla>(true);
        if (existente != null) return existente;
        // El clip anterior escribía el tamaño y el color rojo en cada cuadro.
        if (texto.TryGetComponent(out Animator anterior)) anterior.enabled = false;
        RectTransform rect = texto.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0f, -185f);
        rect.sizeDelta = new Vector2(600f, 105f);
        texto.margin = Vector4.zero;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.enableAutoSizing = false;
        texto.fontSize = 52f;
        texto.fontStyle = FontStyles.Normal;
        texto.characterSpacing = 5f;
        texto.color = new Color32(250, 233, 197, 255);
        texto.raycastTarget = false;
        TipografiaInterfaz.Asignar(texto, TipografiaInterfaz.Rotulo);
        Material tinta = TipografiaInterfaz.Contorno(texto, new Color32(37, 25, 21, 255), .13f);
        tinta.EnableKeyword("UNDERLAY_ON");
        tinta.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(20, 12, 10, 215));
        tinta.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.55f);
        tinta.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .24f);
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
        var ajuste = texto.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        var go = new GameObject("Lanzas laterales", typeof(RectTransform), typeof(RotuloInicioBatalla));
        var lanzas = go.GetComponent<RotuloInicioBatalla>();
        lanzas.raycastTarget = false;
        lanzas.titulo = texto;
        lanzas.grupo = texto.gameObject.AddComponent<CanvasGroup>();
        lanzas.grupo.blocksRaycasts = false;
        lanzas.grupo.interactable = false;
        RectTransform adornos = lanzas.rectTransform;
        adornos.SetParent(rect, false);
        adornos.anchorMin = Vector2.zero;
        adornos.anchorMax = Vector2.one;
        adornos.offsetMin = new Vector2(-Largo - Margen, 0f);
        adornos.offsetMax = new Vector2(Largo + Margen, 0f);
        return lanzas;
    }

    internal void Mostrar(string orden, float duracion)
    {
        titulo.text = orden;
        grupo.alpha = 0f;
        titulo.transform.SetAsLastSibling();
        titulo.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Animar(duracion));
    }

    private IEnumerator Animar(float duracion)
    {
        float inicio = Time.unscaledTime;
        for (float t = 0f; t < duracion; t = Time.unscaledTime - inicio)
        {
            float entrada = Mathf.SmoothStep(0f, 1f, t / .15f);
            if (apertura != entrada)
            {
                apertura = entrada;
                SetVerticesDirty();
            }
            grupo.alpha = entrada * Mathf.SmoothStep(0f, 1f, (duracion - t) / .22f);
            yield return null;
        }
        titulo.gameObject.SetActive(false);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        DibujarLanza(vh, r.xMin + Largo, r.center.y, -1f);
        DibujarLanza(vh, r.xMax - Largo, r.center.y, 1f);
    }

    private void DibujarLanza(VertexHelper vh, float punta, float y, float sentido)
    {
        int primero = vh.currentVertCount;
        void Vertice(float distancia, float alto, Color32 tono)
        {
            vh.AddVert(new Vector3(punta + sentido * distancia * apertura, y + alto), tono, Vector2.zero);
        }
        Vertice(0f, 0f, BronceClaro);
        Vertice(18f, 4.5f, BronceClaro);
        Vertice(15f, 0f, BronceOscuro);
        Vertice(18f, -4.5f, BronceOscuro);
        Vertice(16f, 1.8f, BronceClaro);
        Vertice(Largo, 0f, BronceOscuro);
        Vertice(16f, -1.8f, BronceOscuro);
        vh.AddTriangle(primero, primero + 1, primero + 2);
        vh.AddTriangle(primero, primero + 2, primero + 3);
        vh.AddTriangle(primero + 2, primero + 4, primero + 5);
        vh.AddTriangle(primero + 2, primero + 5, primero + 6);
    }
}
