using UnityEngine;
using TMPro;

public class TooltipStats: MonoBehaviour
{
    public static TooltipStats Instance;

    public GameObject tooltipObject;
    public TextMeshProUGUI tooltipText;
    private FichaTooltip ficha;
    private Canvas capaEstadoPersonaje;
    private Component origen;

    void Awake()
    {
        Instance = this;
        if (tooltipObject != null)
            ficha = FichaTooltip.Crear(tooltipObject, 390, out tooltipText);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ShowTooltip(string content, Vector3 position)
    {
        ShowTooltipRaw(TRADU.i != null ? TRADU.i.Traducir(content) : content, position);
    }

    public void ShowTooltipRaw(string content, Vector3 position)
    {
        Mostrar(null, content, position);
    }

    internal void Mostrar(Component fuente, string contenido, Vector3 posicion, bool estadoPersonaje = false)
    {
        if (ficha == null) return;
        origen = fuente;
        ficha.MostrarTexto(contenido, posicion);
        ConfigurarPrioridadEstadoPersonaje(estadoPersonaje);
    }

    internal void OcultarDe(Component fuente)
    {
        if (fuente == origen) HideTooltip();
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
        capaEstadoPersonaje.sortingOrder = Mathf.Min(32760, canvasRaiz.sortingOrder + HoverVistaCampania.OrdenSobreRaiz + 1);

        var vista = HoverVistaCampania.CapaAbierta;
        if (vista != null)
        {
            capaEstadoPersonaje.sortingLayerID = vista.sortingLayerID;
            capaEstadoPersonaje.sortingOrder = Mathf.Min(32760, Mathf.Max(capaEstadoPersonaje.sortingOrder, vista.sortingOrder + 1));
        }
    }

    public void HideTooltip()
    {
        origen = null;
        if (ficha != null) ficha.Ocultar();
    }
}
