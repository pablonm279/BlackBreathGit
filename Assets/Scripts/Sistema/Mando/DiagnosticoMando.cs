using System.Text;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
#endif

// Deja en el Player.log (lineas "[Mando]") que mandos ve el juego, para diagnosticar un mando que anda en el
// editor y no en el build. Escribe al arrancar, al conectar o desconectar un dispositivo, al ganar o perder el
// foco y la primera vez que llega entrada de un mando. No cambia nada del juego: solo registra.
public static class DiagnosticoMando
{
#if ENABLE_INPUT_SYSTEM
  private static bool primeraEntradaRegistrada;
  private static bool focoAnterior = true;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  private static void Iniciar()
  {
    InputSystem.onDeviceChange -= AlCambiarDispositivo;
    InputSystem.onDeviceChange += AlCambiarDispositivo;
    InputSystem.onAfterUpdate -= AlActualizarEntrada;
    InputSystem.onAfterUpdate += AlActualizarEntrada;
    Application.focusChanged -= AlCambiarFoco;
    Application.focusChanged += AlCambiarFoco;
    focoAnterior = Application.isFocused;

    StringBuilder texto = new StringBuilder(512);
    texto.Append("[Mando] Inicio. Plataforma ").Append(Application.platform)
      .Append(", Input System ").Append(InputSystem.version)
      .Append(", comportamiento en segundo plano ").Append(InputSystem.settings.backgroundBehavior)
      .Append(", foco ").Append(Application.isFocused ? "si" : "no")
      .Append(", Steam Deck ").Append(PlataformaRuntime.EsSteamDeck ? "si" : "no")
      .Append(". Dispositivos (").Append(InputSystem.devices.Count).Append("):");
    foreach (InputDevice dispositivo in InputSystem.devices)
    {
      texto.Append("\n[Mando]   ").Append(Describir(dispositivo));
    }

    texto.Append("\n[Mando] Gamepads: ").Append(Gamepad.all.Count)
      .Append(", actual: ").Append(Gamepad.current != null ? Gamepad.current.displayName : "ninguno");
    string[] joysticks = Input.GetJoystickNames();
    texto.Append(". Joysticks del Input Manager viejo: ").Append(joysticks.Length);
    for (int i = 0; i < joysticks.Length; i++)
    {
      texto.Append(i == 0 ? " (" : ", ").Append(string.IsNullOrEmpty(joysticks[i]) ? "(vacio)" : joysticks[i]);
      if (i == joysticks.Length - 1) { texto.Append(')'); }
    }

    Debug.Log(texto.ToString());
  }

  private static string Describir(InputDevice dispositivo)
  {
    InputDeviceDescription d = dispositivo.description;
    return dispositivo.displayName + " | layout " + dispositivo.layout
      + " | interfaz " + (string.IsNullOrEmpty(d.interfaceName) ? "-" : d.interfaceName)
      + " | producto " + (string.IsNullOrEmpty(d.product) ? "-" : d.product)
      + " | fabricante " + (string.IsNullOrEmpty(d.manufacturer) ? "-" : d.manufacturer)
      + (dispositivo.enabled ? "" : " | DESHABILITADO");
  }

  private static void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
  {
    if (cambio == InputDeviceChange.Added || cambio == InputDeviceChange.Removed
      || cambio == InputDeviceChange.Reconnected || cambio == InputDeviceChange.Disconnected
      || cambio == InputDeviceChange.Disabled || cambio == InputDeviceChange.Enabled)
    {
      Debug.Log("[Mando] " + cambio + ": " + Describir(dispositivo));
    }
  }

  private static void AlCambiarFoco(bool foco)
  {
    if (foco == focoAnterior) { return; }
    focoAnterior = foco;
    Debug.Log("[Mando] Foco de la ventana: " + (foco ? "ganado" : "perdido")
      + ". Gamepad actual: " + (Gamepad.current != null ? Gamepad.current.displayName : "ninguno"));
  }

  private static void AlActualizarEntrada()
  {
    if (primeraEntradaRegistrada) { return; }
    Gamepad mando = Gamepad.current;
    if (mando == null || !mando.wasUpdatedThisFrame) { return; }

    bool hayEntrada = mando.buttonSouth.isPressed || mando.buttonEast.isPressed || mando.buttonWest.isPressed
      || mando.buttonNorth.isPressed || mando.startButton.isPressed || mando.leftStick.ReadValue().sqrMagnitude > 0.2f;
    if (!hayEntrada) { return; }

    primeraEntradaRegistrada = true;
    InputSystem.onAfterUpdate -= AlActualizarEntrada;
    Debug.Log("[Mando] Primera entrada recibida de " + Describir(mando));
  }
#endif
}
