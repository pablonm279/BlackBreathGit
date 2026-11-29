using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TooltipStats: MonoBehaviour
{
    public static TooltipStats Instance;

    public GameObject tooltipObject;
    public TextMeshProUGUI tooltipText;
    private UIFadeSlide tooltipAnim;
    private Canvas capaEstadoPersonaje;

    void Awake()
    {
        Instance = this;
        if (tooltipObject == null) { return; }

        tooltipAnim = UIFadeSlideUtility.Ensure(tooltipObject);
        if (tooltipAnim != null)
        {
            tooltipAnim.SetDurations(0.14f, 0.14f);
            tooltipAnim.SetOffsets(new Vector2(0f, -10f), new Vector2(0f, -8f));
            tooltipAnim.SetFollowMouse(true, new Vector2(14f, -18f));
            tooltipAnim.HideImmediate();
        }
        else
        {
            tooltipObject.SetActive(false);
        }
    }

    public void ShowTooltip(string content, Vector3 position)
    {
        if (tooltipObject == null) { return; }

        ConfigurarPrioridadEstadoPersonaje(false);
        tooltipText.text = TRADU.i.Traducir(content);
        UIFadeSlideUtility.ShowAt(tooltipObject, position);
    }

    public void ShowTooltipRaw(string content, Vector3 position)
    {
        MostrarSinTraduccion(content, position, false);
    }

    internal void MostrarEstadoPersonaje(string content, Vector3 position)
    {
        MostrarSinTraduccion(content, position, true);
    }

    private void MostrarSinTraduccion(string content, Vector3 position, bool estadoPersonaje)
    {
        if (tooltipObject == null) { return; }

        ConfigurarPrioridadEstadoPersonaje(estadoPersonaje);
        tooltipText.text = content;
        UIFadeSlideUtility.ShowAt(tooltipObject, position);
        // overrideSorting no se aplica si se setea con el objeto inactivo: reaplicar ya activo.
        if (estadoPersonaje)
            ConfigurarPrioridadEstadoPersonaje(true);
    }

    private void ConfigurarPrioridadEstadoPersonaje(bool priorizar)
    {
        if (!priorizar)
        {
            if (capaEstadoPersonaje != null)
                capaEstadoPersonaje.overrideSorting = false;
            return;
        }

        var padre = tooltipObject.transform.parent;
        var canvasRaiz = padre != null ? padre.GetComponentInParent<Canvas>()?.rootCanvas : null;
        if (canvasRaiz == null)
            return;

        if (capaEstadoPersonaje == null)
            capaEstadoPersonaje = tooltipObject.AddComponent<Canvas>();
        capaEstadoPersonaje.overrideSorting = true;
        capaEstadoPersonaje.sortingLayerID = canvasRaiz.sortingLayerID;
        capaEstadoPersonaje.sortingOrder = canvasRaiz.sortingOrder + HoverVistaCampania.OrdenSobreRaiz + 1;

        var vista = HoverVistaCampania.CapaAbierta;
        if (vista != null)
        {
            capaEstadoPersonaje.sortingLayerID = vista.sortingLayerID;
            capaEstadoPersonaje.sortingOrder = Mathf.Max(capaEstadoPersonaje.sortingOrder, vista.sortingOrder + 1);
        }
    }

    public void HideTooltip()
    {
        UIFadeSlideUtility.Hide(tooltipObject);
    }
    
    void Update()
    {
        if (tooltipObject != null && tooltipObject.activeSelf && tooltipAnim == null)
        {
            tooltipObject.transform.position = Input.mousePosition;
        }
    }
 }

