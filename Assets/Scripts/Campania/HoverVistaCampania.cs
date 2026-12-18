using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class HoverVistaCampania : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler
{
    internal const int OrdenSobreRaiz = 60;

    static HoverVistaCampania propietario;
    static RectTransform ventana;
    internal static Canvas CapaAbierta => ventana != null ? ventana.GetComponent<Canvas>() : null;
    Action<HoverVistaCampania> abrir;

    Action<bool> resaltar;
    internal bool Suspendido { get; set; }

    internal void Configurar(Action<HoverVistaCampania> vista, Action<bool> resaltarAncla = null)
    {
        abrir = vista;
        resaltar = resaltarAncla;
    }

    public void OnPointerEnter(PointerEventData datos)
    {
        if (datos.dragging || Suspendido)
            return;
        CerrarActual();
        abrir?.Invoke(this);
        resaltar?.Invoke(propietario == this);
    }

    public void OnPointerExit(PointerEventData datos) => Ocultar();
    public void OnBeginDrag(PointerEventData datos) => Ocultar();
    void OnDisable() => Ocultar();

    internal void Ocultar()
    {
        resaltar?.Invoke(false);
        if (propietario == this)
            CerrarActual();
    }

    static void CerrarActual()
    {
        if (propietario != null)
            propietario.resaltar?.Invoke(false);
        if (ventana != null)
        {
            ventana.gameObject.SetActive(false);
            Destroy(ventana.gameObject);
        }
        ventana = null;
        propietario = null;
    }

    internal void Mostrar(RectTransform ancla, Vector2 tamaño, float escala, bool lateral, Action<RectTransform> contenido,
        Func<RectTransform, float> medirAlto = null, bool juntoAlRetrato = false)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || ancla == null)
            return;

        Canvas raiz = canvas.rootCanvas;
        var lienzo = (RectTransform)raiz.transform;
        Camera cámara = raiz.renderMode == RenderMode.ScreenSpaceOverlay ? null : raiz.worldCamera;
        var esquinas = new Vector3[4];
        ancla.GetWorldCorners(esquinas);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo,
            RectTransformUtility.WorldToScreenPoint(cámara, esquinas[0]), cámara, out Vector2 abajo);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo,
            RectTransformUtility.WorldToScreenPoint(cámara, esquinas[2]), cámara, out Vector2 arriba);

        ventana = VistaCampaniaUI.Rect(lienzo, "Vista de consulta de campaña");
        ventana.gameObject.SetActive(false);
        ventana.anchorMin = ventana.anchorMax = lienzo.pivot;
        ventana.pivot = new Vector2(0, 1);
        ventana.sizeDelta = tamaño;
        var capa = ventana.gameObject.AddComponent<Canvas>();
        capa.overrideSorting = true;
        capa.sortingLayerID = canvas.sortingLayerID;
        capa.sortingOrder = Mathf.Min(32767, Mathf.Max(canvas.sortingOrder, raiz.sortingOrder) + OrdenSobreRaiz);
        var interacción = ventana.gameObject.AddComponent<CanvasGroup>();
        interacción.interactable = false;
        interacción.blocksRaycasts = false;
        propietario = this;
        contenido(ventana);
        ventana.gameObject.SetActive(true);
        if (medirAlto != null)
        {
            tamaño.y = medirAlto(ventana);
            ventana.sizeDelta = tamaño;
        }

        const float margen = 12;
        Rect área = lienzo.rect;
        escala = Mathf.Min(escala, (área.width - 2 * margen) / tamaño.x, (área.height - 2 * margen) / tamaño.y);
        Vector2 tamañoReal = tamaño * escala;
        float x = (abajo.x + arriba.x) * 0.5f - tamañoReal.x * 0.5f;
        float y = arriba.y + margen + tamañoReal.y;
        float espacioIzquierdo = abajo.x - área.xMin;
        float espacioDerecho = área.xMax - arriba.x;
        if (juntoAlRetrato && Mathf.Max(espacioIzquierdo, espacioDerecho) >= tamañoReal.x + 2 * margen)
        {
            x = espacioDerecho > espacioIzquierdo ? arriba.x + margen : abajo.x - margen - tamañoReal.x;
            y = (arriba.y + abajo.y + tamañoReal.y) * .5f;
        }
        else if (lateral)
        {
            x = arriba.x + margen;
            y = área.center.y + área.height * 0.06f + tamañoReal.y * 0.5f;
        }
        else if (y > área.yMax - margen)
        {
            y = abajo.y - margen;
        }

        x = Mathf.Clamp(x, área.xMin + margen, área.xMax - margen - tamañoReal.x);
        y = Mathf.Clamp(y, área.yMin + margen + tamañoReal.y, área.yMax - margen);
        ventana.anchoredPosition = new Vector2(x, y);
        ventana.localScale = Vector3.one * escala;
    }
}


