using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Realce del marco y presión visual sobre los controles de la Pizarra táctica.</summary>
public sealed class UIPizarraRespuestaBoton : MonoBehaviour, IPointerEnterHandler,
    IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Image superficie;
    private RectTransform visual;
    private Selectable control;
    private Color colorReposo;
    private bool punteroEncima;
    private bool presionado;

    internal static void Instalar(GameObject boton, Image superficie, RectTransform visual = null)
    {
        UIPizarraRespuestaBoton respuesta = boton.AddComponent<UIPizarraRespuestaBoton>();
        respuesta.superficie = superficie;
        respuesta.visual = visual;
        respuesta.colorReposo = superficie.color;
        respuesta.control = boton.GetComponent<Selectable>();
    }

    private void Update()
    {
        ActualizarRespuesta(Time.unscaledDeltaTime);
    }

    private void ActualizarRespuesta(float delta)
    {
        if (superficie == null)
        {
            return;
        }

        bool interactivo = control == null || (control.isActiveAndEnabled && control.IsInteractable());
        bool tocar = interactivo && punteroEncima;
        bool hundir = tocar && presionado;
        Color colorObjetivo = hundir
            ? Color.Lerp(colorReposo, new Color(0.6f, 0.52f, 0.46f, colorReposo.a), 0.52f)
            : Color.Lerp(colorReposo, new Color(1f, 0.96f, 0.87f, colorReposo.a), tocar ? 0.65f : 0f);
        if (!interactivo)
        {
            colorObjetivo = new Color(colorReposo.r * 0.7f, colorReposo.g * 0.7f, colorReposo.b * 0.7f, colorReposo.a);
        }

        float avance = 1f - Mathf.Exp(-(hundir ? 26f : 16f) * delta);
        Color color = Color.Lerp(superficie.color, colorObjetivo, avance);
        if (superficie.color != color)
        {
            superficie.color = color;
        }

        if (visual != null)
        {
            float escala = Mathf.Lerp(visual.localScale.x, hundir ? 0.976f : tocar ? 1.015f : 1f, avance);
            if (!Mathf.Approximately(visual.localScale.x, escala))
            {
                visual.localScale = new Vector3(escala, escala, 1f);
            }
        }
    }

    private void OnDisable()
    {
        punteroEncima = false;
        presionado = false;
        if (superficie != null)
        {
            superficie.color = colorReposo;
        }
        if (visual != null)
        {
            visual.localScale = Vector3.one;
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => punteroEncima = true;
    public void OnPointerExit(PointerEventData eventData) => punteroEncima = false;
    public void OnPointerDown(PointerEventData eventData) => presionado = eventData.button == PointerEventData.InputButton.Left;
    public void OnPointerUp(PointerEventData eventData) => presionado = false;
}
