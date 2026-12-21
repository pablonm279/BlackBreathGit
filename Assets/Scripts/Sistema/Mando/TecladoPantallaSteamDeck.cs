#if (UNITY_STANDALONE_LINUX || UNITY_STANDALONE_WIN) && !DISABLESTEAMWORKS
#define BB_TECLADO_STEAM
#endif
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if BB_TECLADO_STEAM
using Steamworks;
#endif

// Mantiene una única sesión. El teclado flotante escribe directamente en el campo.
internal static class TecladoPantallaSteamDeck
{
  private static readonly Vector3[] esquinas = new Vector3[4];
  private static Selectable campoAbierto;
  private static bool terminarEdicion, cerradoEnSteam, esperandoCierre, flotante, aperturaPendiente, abiertoPorEnlace;
  private static int frameCierre = -1;
#if BB_TECLADO_STEAM
  private static Callback<FloatingGamepadTextInputDismissed_t> avisoCierre;
  private static bool intentoInicializar;
#endif

  // En una ejecución sin callbacks el jugador conserva el clic del mando para salir del campo.
  internal static bool OcupaEntrada => flotante || terminarEdicion || frameCierre == Time.frameCount;

  internal static void AlTerminar(Selectable campo, Action accion)
  {
    campo.gameObject.AddComponent<RetornoTecladoDeck>().alTerminar = accion;
  }

  public static void Actualizar()
  {
    if (!PlataformaRuntime.EsSteamDeck) return;
#if BB_TECLADO_STEAM
    if (avisoCierre != null) SteamAPI.RunCallbacks();
#endif
    Selectable campo = CampoEnfocado(out bool variasLineas);
    if (!ReferenceEquals(campoAbierto, null) && !SigueSeleccionado())
    {
      if (cerradoEnSteam) ConsumirVuelta();
      CerrarSesion();
    }

    if (!campoAbierto && campo)
    {
      campoAbierto = campo;
      aperturaPendiente = true;
      if (campo is TMP_InputField tmp) tmp.restoreOriginalTextOnEscape = false;
    }
    if (campo && aperturaPendiente && !esperandoCierre)
    {
      aperturaPendiente = false;
      Abrir((RectTransform)campo.transform, variasLineas);
    }

    if (!campoAbierto) return;
    if (cerradoEnSteam || EntradaMando.EscapeDown())
    {
      terminarEdicion = true;
      ConsumirVuelta();
      // InputField clásico revierte a su texto inicial si llega a procesar Escape.
      if (campoAbierto is InputField && Input.GetKeyDown(KeyCode.Escape)) DespuesDeEscribir();
    }
  }

  private static bool SigueSeleccionado() => campoAbierto && campoAbierto.isActiveAndEnabled &&
    EventSystem.current && EventSystem.current.currentSelectedGameObject == campoAbierto.gameObject;

  // Después de EventSystem.Update: incluye los últimos caracteres enviados junto con el cierre.
  internal static void DespuesDeEscribir()
  {
    if (!campoAbierto || !SigueSeleccionado() || !EventSystem.current.isFocused) return;
    bool escribiendo = campoAbierto is TMP_InputField tmp ? tmp.isFocused : ((InputField)campoAbierto).isFocused;
    if (!terminarEdicion && escribiendo) return;

    Selectable campo = campoAbierto;
    CerrarSesion();
    ConsumirVuelta();
    if (campo is TMP_InputField input) input.DeactivateInputField();
    else ((InputField)campo).DeactivateInputField();
    // Un listener de fin de edición puede haber reconstruido su ventana.
    if (!campo || !campo.isActiveAndEnabled || !EventSystem.current ||
        EventSystem.current.currentSelectedGameObject != campo.gameObject) return;
    if (campo.TryGetComponent<RetornoTecladoDeck>(out var retorno))
    {
      // Steam puede consumir B mientras el trackpad estaba activo. Sincronizar también el cursor.
      if (EntradaMando.HayMando && !EntradaMando.ModoMandoActivo) EntradaMando.MoverCursorA(Input.mousePosition);
      retorno.alTerminar?.Invoke();
    }
  }

  private static void ConsumirVuelta()
  {
    frameCierre = Time.frameCount;
    EntradaMando.ConsumirEscape();
    EntradaMando.ReservarGlifo(GlifoMando.Este);
  }

  private static void CerrarSesion()
  {
    campoAbierto = null;
#if BB_TECLADO_STEAM
    if ((flotante || abiertoPorEnlace) && avisoCierre != null && !cerradoEnSteam)
    {
      // La notificación no identifica el campo. No reutilizar el callback hasta recibir el anterior.
      esperandoCierre = true;
    }
    if (flotante && !cerradoEnSteam && !SteamUtils.DismissFloatingGamepadTextInput())
      AbrirEnlace("steam://close/keyboard");
#endif
    if (abiertoPorEnlace && !cerradoEnSteam) AbrirEnlace("steam://close/keyboard");

    terminarEdicion = cerradoEnSteam = flotante = aperturaPendiente = abiertoPorEnlace = false;
  }

  internal static void Apagar()
  {
    if (!ReferenceEquals(campoAbierto, null)) CerrarSesion();
#if BB_TECLADO_STEAM
    if (avisoCierre != null)
    {
      avisoCierre.Dispose();
      avisoCierre = null;
      SteamAPI.Shutdown();
    }
    intentoInicializar = false;
#endif
    esperandoCierre = false;
    frameCierre = -1;
  }

#if BB_TECLADO_STEAM
  private static bool PrepararSteam()
  {
    if (!intentoInicializar)
    {
      intentoInicializar = true;
      try
      {
        if (SteamAPI.Init())
          avisoCierre = Callback<FloatingGamepadTextInputDismissed_t>.Create(_ => {
            if (esperandoCierre) esperandoCierre = false;
            else if (flotante || abiertoPorEnlace) cerradoEnSteam = true;
          });
      }
      catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
      {
        Debug.LogWarning("[TecladoPantallaSteamDeck] Steamworks no disponible: " + e.Message);
      }
    }
    return avisoCierre != null;
  }
#endif

  private static Selectable CampoEnfocado(out bool variasLineas)
  {
    variasLineas = false;
    EventSystem sistema = EventSystem.current;
    GameObject seleccionado = sistema != null ? sistema.currentSelectedGameObject : null;
    if (seleccionado == null) { return null; }

    TMP_InputField campoTmp = seleccionado.GetComponent<TMP_InputField>();
    if (campoTmp != null && campoTmp.isFocused && campoTmp.isActiveAndEnabled && campoTmp.IsInteractable() && !campoTmp.readOnly)
    {
      variasLineas = campoTmp.lineType != TMP_InputField.LineType.SingleLine;
      return campoTmp;
    }

    InputField campo = seleccionado.GetComponent<InputField>();
    if (campo != null && campo.isFocused && campo.isActiveAndEnabled && campo.IsInteractable() && !campo.readOnly)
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
    int modo = variasLineas ? 1 : 0;
#if BB_TECLADO_STEAM
    if (PrepararSteam())
    {
      flotante = SteamUtils.ShowFloatingGamepadTextInput((EFloatingGamepadTextInputMode)modo, x, y, ancho, alto);
      if (flotante) return;
    }
#endif

    abiertoPorEnlace = AbrirEnlace(string.Format(CultureInfo.InvariantCulture,
      "steam://open/keyboard?XPosition={0}&YPosition={1}&Width={2}&Height={3}&Mode={4}", x, y, ancho, alto, modo));
  }

  private static bool AbrirEnlace(string enlace)
  {
    try
    {
      Application.OpenURL(enlace);
      return true;
    }
    catch (System.Exception excepcion)
    {
      Debug.LogWarning("[TecladoPantallaSteamDeck] No se pudo abrir " + enlace + ": " + excepcion.Message);
      return false;
    }
  }
}

internal sealed class RetornoTecladoDeck : MonoBehaviour
{
  internal Action alTerminar;
}
