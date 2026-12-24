using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class TooltipEstadoBatalla : MonoBehaviour
{
    private const float Margen = 9f;
    private const float AnchoMinimo = 225f;
    private const float AnchoMaximo = 360f;
    private static readonly Color Pizarra = new Color32(17, 16, 18, 255);
    private static readonly Color TextoDetalle = new Color32(208, 195, 174, 255);
    private readonly Vector3[] esquinas = new Vector3[4];
    private RectTransform superficie;
    private RectTransform punta;
    private TextMeshProUGUI texto;
    private Canvas canvas;
    private Behaviour origen;
    private float alto;
    private float ancho;

    internal static TooltipEstadoBatalla Mostrar(Canvas destino, UIEstadoCuadro estado, string descripcion)
    {
        var tooltip = Obtener(destino);
        if (tooltip != null)
            tooltip.MostrarEstado(estado, descripcion);
        return tooltip;
    }

    internal static TooltipEstadoBatalla MostrarEtiqueta(Canvas destino, Behaviour ancla, string nombre)
    {
        var tooltip = Obtener(destino);
        if (tooltip != null)
            tooltip.MostrarAnclado(ancla, nombre, 70f);
        return tooltip;
    }

    private static TooltipEstadoBatalla Obtener(Canvas destino)
    {
        if (destino == null)
            return null;

        destino = destino.rootCanvas;
        var tooltip = destino.GetComponent<TooltipEstadoBatalla>();
        if (tooltip == null)
        {
            tooltip = destino.gameObject.AddComponent<TooltipEstadoBatalla>();
            tooltip.Construir(destino);
        }
        return tooltip;
    }

    internal bool MuestraA(UIEstadoCuadro estado)
    {
        return origen == estado && superficie != null && superficie.gameObject.activeSelf;
    }

    internal void Ocultar(Behaviour ancla)
    {
        if (origen == ancla)
            Ocultar();
    }

    internal void Ocultar()
    {
        origen = null;
        superficie.gameObject.SetActive(false);
    }

    private void Construir(Canvas destino)
    {
        canvas = destino;
        superficie = Rect("Tooltip de estado", destino.transform);
        superficie.anchorMin = superficie.anchorMax = superficie.pivot = new Vector2(0.5f, 0.5f);
        var capa = superficie.gameObject.AddComponent<Canvas>();
        capa.overrideSorting = true;
        capa.sortingLayerID = destino.sortingLayerID;
        capa.sortingOrder = Mathf.Min(short.MaxValue, destino.sortingOrder + 60);

        var puntaFondo = Imagen("Punta", superficie, ArteInfoBatalla.Bronce);
        punta = puntaFondo.rectTransform;
        punta.sizeDelta = new Vector2(13, 13);
        punta.localRotation = Quaternion.Euler(0, 0, 45);
        Estirar(Imagen("Interior", punta, Pizarra).rectTransform, 1);

        var fondo = Imagen("Marco", superficie, Pizarra);
        Estirar(fondo.rectTransform, 0);
        ArteInfoBatalla.Marco(fondo, "tooltip", 13, Pizarra);

        texto = Rect("Descripción", superficie).gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset fuente = TipografiaInterfaz.Detalle;
        if (fuente != null)
            texto.font = fuente;
        texto.color = TextoDetalle;
        texto.fontSize = 16;
        texto.fontSizeMin = 12;
        texto.fontSizeMax = 16;
        texto.enableAutoSizing = true;
        texto.alignment = TextAlignmentOptions.MidlineLeft;
        texto.raycastTarget = false;
    }

    private void MostrarEstado(UIEstadoCuadro estado, string descripcion)
    {
        if (estado.indexEstadoRepresentado == 18)
        {
            descripcion = BitacoraTextos.T(
                "<b>Necrótico</b>\nBonus de daño elemental",
                "<b>Necrotic</b>\nElemental Damage Bonus",
                "<b>Necrótico</b>\nBônus de dano elemental",
                "<b>死灵</b>\n元素伤害加成");
        }
        else
        {
            int corte = descripcion.IndexOfAny(new[] { ':', '：' });
            if (corte > 0 && corte <= 48 && descripcion.IndexOf('<', 0, corte) < 0 && descripcion.IndexOf('\n', 0, corte) < 0)
                descripcion = "<b>" + descripcion.Substring(0, corte) + "</b>\n" + descripcion.Substring(corte + 1).TrimStart();
        }

        MostrarAnclado(estado, descripcion, AnchoMinimo);
    }

    private void MostrarAnclado(Behaviour ancla, string descripcion, float anchoMinimo)
    {
        origen = ancla;
        const float margenTexto = 13f;
        var area = texto.rectTransform;
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(margenTexto, 8);
        area.offsetMax = new Vector2(-margenTexto, -8);
        texto.text = descripcion;
        float anchoTexto = texto.GetPreferredValues(descripcion).x;
        Rect limites = ((RectTransform)canvas.transform).rect;
        float anchoDisponible = Mathf.Max(1, Mathf.Min(AnchoMaximo, limites.width - Margen * 2));
        ancho = Mathf.Min(Mathf.Max(anchoMinimo, Mathf.Ceil(anchoTexto) + margenTexto * 2), anchoDisponible);
        float anchoInterior = Mathf.Max(1, ancho - margenTexto * 2);
        float altoNecesario = Mathf.Ceil(texto.GetPreferredValues(descripcion, anchoInterior, Mathf.Infinity).y) + 16;
        alto = Mathf.Min(Mathf.Max(37, altoNecesario), Mathf.Max(1, limites.height - Margen * 2));
        superficie.sizeDelta = new Vector2(ancho, alto);
        superficie.SetAsLastSibling();
        superficie.gameObject.SetActive(true);
        Ubicar();
    }

    private void LateUpdate()
    {
        if (!superficie.gameObject.activeSelf)
            return;
        if (origen == null || !origen.isActiveAndEnabled)
        {
            Ocultar();
            return;
        }
        Ubicar();
    }

    private void Ubicar()
    {
        var destino = (RectTransform)canvas.transform;
        ((RectTransform)origen.transform).GetWorldCorners(esquinas);
        Canvas fuente = origen.GetComponentInParent<Canvas>();
        Camera camaraFuente = Camara(fuente);
        Camera camaraDestino = Camara(canvas);
        Vector2 pantallaA = RectTransformUtility.WorldToScreenPoint(camaraFuente, esquinas[0]);
        Vector2 pantallaB = RectTransformUtility.WorldToScreenPoint(camaraFuente, esquinas[2]);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(destino, pantallaA, camaraDestino, out Vector2 a)
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(destino, pantallaB, camaraDestino, out Vector2 b))
            return;

        Rect limites = destino.rect;
        float izquierda = Mathf.Min(a.x, b.x);
        float derecha = Mathf.Max(a.x, b.x);
        float medioY = (a.y + b.y) * 0.5f;
        bool aLaIzquierda = izquierda - limites.xMin >= limites.xMax - derecha;
        float x = aLaIzquierda ? izquierda - Margen - ancho * 0.5f : derecha + Margen + ancho * 0.5f;
        float y = Mathf.Clamp(medioY, limites.yMin + Margen + alto * 0.5f, limites.yMax - Margen - alto * 0.5f);
        float xAjustado = Mathf.Clamp(x, limites.xMin + Margen + ancho * 0.5f, limites.xMax - Margen - ancho * 0.5f);
        if (!Mathf.Approximately(x, xAjustado))
        {
            float abajo = Mathf.Min(a.y, b.y) - Margen - alto * 0.5f;
            float arriba = Mathf.Max(a.y, b.y) + Margen + alto * 0.5f;
            y = abajo >= limites.yMin + alto * 0.5f ? abajo : arriba;
            y = Mathf.Clamp(y, limites.yMin + Margen + alto * 0.5f, limites.yMax - Margen - alto * 0.5f);
            xAjustado = Mathf.Clamp((a.x + b.x) * 0.5f,
                limites.xMin + Margen + ancho * 0.5f, limites.xMax - Margen - ancho * 0.5f);
        }
        superficie.anchoredPosition = new Vector2(xAjustado, y) - limites.center;

        bool alCostado = Mathf.Approximately(x, xAjustado) &&
            (aLaIzquierda ? xAjustado < izquierda : xAjustado > derecha);
        punta.anchoredPosition = alCostado
            ? new Vector2((aLaIzquierda ? 1 : -1) * (ancho * 0.5f - 4),
                Mathf.Clamp(medioY - y, -alto * 0.5f + 13, alto * 0.5f - 13))
            : new Vector2(0, (y < medioY ? 1 : -1) * (alto * 0.5f - 4));
    }

    private static Camera Camara(Canvas c)
    {
        if (c == null || c.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;
        return c.worldCamera != null ? c.worldCamera : (c.rootCanvas.worldCamera != null ? c.rootCanvas.worldCamera : Camera.main);
    }

    private static RectTransform Rect(string nombre, Transform padre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform));
        objeto.transform.SetParent(padre, false);
        return (RectTransform)objeto.transform;
    }

    private static Image Imagen(string nombre, Transform padre, Color color)
    {
        var imagen = Rect(nombre, padre).gameObject.AddComponent<Image>();
        imagen.raycastTarget = false;
        imagen.color = color;
        return imagen;
    }

    private static void Estirar(RectTransform rect, float margen)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margen;
        rect.offsetMax = -rect.offsetMin;
    }
}
