using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// En Steam Deck, abre solo el teclado en pantalla de Steam cuando el jugador entra a un campo de texto (por
// ejemplo, el epitafio de "Últimas palabras") y lo cierra al salir. Usa los enlaces steam://open/keyboard y
// steam://close/keyboard, los mismos que usa SDL en el Deck; no requiere el SDK de Steamworks. Los parametros
// corresponden a ISteamUtils::ShowFloatingGamepadTextInput: el rectangulo del campo (para que el teclado no lo
// tape) y el modo (0 = una linea, 1 = varias lineas). En cualquier otra plataforma no hace nada.
internal static class TecladoPantallaSteamDeck
{
  private const int ModoUnaLinea = 0;
  private const int ModoVariasLineas = 1;

  private static readonly Vector3[] esquinas = new Vector3[4];
  private static Selectable campoAbierto;

  public static void Actualizar()
  {
    if (!PlataformaRuntime.EsSteamDeck) { return; }

    Selectable campo = CampoEnfocado(out bool variasLineas);
    if (campo == campoAbierto) { return; }

    if (campoAbierto != null && campo == null)
    {
      AbrirEnlace("steam://close/keyboard");
    }

    campoAbierto = campo;
    if (campo != null)
    {
      Abrir((RectTransform)campo.transform, variasLineas);
    }
  }

  private static Selectable CampoEnfocado(out bool variasLineas)
  {
    variasLineas = false;
    EventSystem sistema = EventSystem.current;
    GameObject seleccionado = sistema != null ? sistema.currentSelectedGameObject : null;
    if (seleccionado == null) { return null; }

    TMP_InputField campoTmp = seleccionado.GetComponent<TMP_InputField>();
    if (campoTmp != null && campoTmp.isFocused && campoTmp.interactable && !campoTmp.readOnly)
    {
      variasLineas = campoTmp.lineType != TMP_InputField.LineType.SingleLine;
      return campoTmp;
    }

    InputField campo = seleccionado.GetComponent<InputField>();
    if (campo != null && campo.isFocused && campo.interactable && !campo.readOnly)
    {
      variasLineas = campo.lineType != InputField.LineType.SingleLine;
      return campo;
    }

    return null;
  }

  private static void Abrir(RectTransform rect, bool variasLineas)
  {
    // Rectangulo del campo en pixeles de la ventana, con el origen arriba a la izquierda.
    rect.GetWorldCorners(esquinas);
    Canvas canvas = rect.GetComponentInParent<Canvas>();
    Camera camara = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
    Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
    Vector2 max = new Vector2(float.MinValue, float.MinValue);
    for (int i = 0; i < 4; i++)
    {
      Vector2 punto = RectTransformUtility.WorldToScreenPoint(camara, esquinas[i]);
      min = Vector2.Min(min, punto);
      max = Vector2.Max(max, punto);
    }

    int x = Mathf.Clamp(Mathf.RoundToInt(min.x), 0, Screen.width);
    int y = Mathf.Clamp(Mathf.RoundToInt(Screen.height - max.y), 0, Screen.height);
    int ancho = Mathf.Clamp(Mathf.RoundToInt(max.x - min.x), 0, Screen.width);
    int alto = Mathf.Clamp(Mathf.RoundToInt(max.y - min.y), 0, Screen.height);
    int modo = variasLineas ? ModoVariasLineas : ModoUnaLinea;

    AbrirEnlace(string.Format(CultureInfo.InvariantCulture,
      "steam://open/keyboard?XPosition={0}&YPosition={1}&Width={2}&Height={3}&Mode={4}", x, y, ancho, alto, modo));
  }

  private static void AbrirEnlace(string enlace)
  {
    try
    {
      Application.OpenURL(enlace);
    }
    catch (System.Exception excepcion)
    {
      Debug.LogWarning("[TecladoPantallaSteamDeck] No se pudo abrir " + enlace + ": " + excepcion.Message);
    }
  }
}
