using UnityEngine;

// Mantiene un tooltip "colgado" del borde inferior de la barra superior.
// La animacion (anim_uizona) solo aporta el deslizamiento: el reposo final lo calcula este script
// a partir de la barra real, asi que no depende de la resolucion, del tamano del texto ni del pivot.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class TooltipColgadoDeBarra : MonoBehaviour
{
  [Tooltip("Barra de la que cuelga. Si queda vacio se usa el padre del padre (V2-BarraSuperior).")]
  [SerializeField] private RectTransform barra;

  [Tooltip("Cuanto sube el borde superior del cartel por detras de la barra (unidades de canvas).")]
  [SerializeField] private float solapeConBarra = 46f;

  [Tooltip("Valor final de anchoredPosition.y que escribe la animacion (anim_uizona).")]
  [SerializeField] private float yFinalAnimacion = -206f;

  private RectTransform rt;
  private readonly Vector3[] esquinasBarra = new Vector3[4];
  private float ultimaYEscrita = float.NaN;
  private float ultimoDesplazamiento;

  private void Awake()
  {
    rt = (RectTransform)transform;
  }

  private void OnEnable()
  {
    ultimaYEscrita = float.NaN;
    ultimoDesplazamiento = 0f;
  }

  private void LateUpdate()
  {
    RectTransform padre = rt.parent as RectTransform;
    if (barra == null && padre != null)
    {
      barra = padre.parent as RectTransform;
    }

    if (padre == null || barra == null)
    {
      return;
    }

    // Desplazamiento de la animacion respecto a su reposo (0 cuando termino).
    // Si el Animator no reescribio la posicion este frame, se conserva el anterior.
    float yActual = rt.anchoredPosition.y;
    if (float.IsNaN(ultimaYEscrita) || !Mathf.Approximately(yActual, ultimaYEscrita))
    {
      ultimoDesplazamiento = Mathf.Max(0f, yActual - yFinalAnimacion);
    }

    // Borde inferior de la barra, en el espacio local del padre.
    barra.GetWorldCorners(esquinasBarra);
    float bordeBarraY = padre.InverseTransformPoint(esquinasBarra[0]).y;
    float bordeSuperiorY = bordeBarraY + solapeConBarra;

    float alto = rt.rect.height * rt.localScale.y;
    float pivoteY = bordeSuperiorY - (1f - rt.pivot.y) * alto;
    float anclaY = padre.rect.yMin + padre.rect.height * rt.anchorMin.y;

    float yNueva = pivoteY - anclaY + ultimoDesplazamiento;
    Vector2 pos = rt.anchoredPosition;
    pos.y = yNueva;
    rt.anchoredPosition = pos;
    ultimaYEscrita = yNueva;
  }
}
