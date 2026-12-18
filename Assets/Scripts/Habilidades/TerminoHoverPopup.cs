using UnityEngine;
using UnityEngine.UI;

// Popup flotante que muestra la descripcion de un termino de juego al hacer hover.
// Se construye por codigo (no depende de un prefab) y vive como singleton persistente.
public class TerminoHoverPopup : MonoBehaviour
{
  private const int OrdenRenderizado = 5000;

  private static TerminoHoverPopup _instancia;

  public static TerminoHoverPopup Instancia
  {
    get
    {
      if (_instancia == null)
      {
        _instancia = Crear();
      }

      return _instancia;
    }
  }

  private FichaTooltip ficha;

  private static TerminoHoverPopup Crear()
  {
    GameObject raiz = new GameObject("TerminoHoverPopup(Auto)");
    Object.DontDestroyOnLoad(raiz);

    Canvas canvas = raiz.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = OrdenRenderizado;

    // Misma escala que el resto de la interfaz: en 1080p igual que antes; en 1440p / 4K ya no se ve diminuto.
    CanvasScaler scaler = raiz.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    EscalaInterfazCanvas.Registrar(scaler, new Vector2(1920f, 1080f));
    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

    var panel = VistaCampaniaUI.Rect(raiz.transform, "Glosario");
    var componente = raiz.AddComponent<TerminoHoverPopup>();
    componente.ficha = FichaTooltip.Crear(panel.gameObject, 340, out _);
    return componente;
  }

  public void Mostrar(string textoDescripcion, Vector2 posicionPantalla)
  {
    ficha.MostrarTexto(textoDescripcion, posicionPantalla);
  }

  public void Ocultar()
  {
    if (ficha != null) ficha.Ocultar(true);
  }
}
