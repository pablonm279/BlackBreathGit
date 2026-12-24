using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Soporte nativo de mando (enfoque hibrido).
// - Stick izquierdo: cursor virtual. A = clic izquierdo, X = clic derecho, gatillos = rueda del mouse.
// - B / Start = Escape (cancelar, cerrar, opciones). Stick derecho = paneo de camara.
// - Atajos directos para las acciones frecuentes (ver AccionDown/AccionHeld).
// Sin mando, o mientras se usa el mouse, todo devuelve exactamente lo mismo que la entrada clasica.
// El estado se calcula una sola vez por frame, la primera vez que alguien lo consulta.
public static class EntradaMando
{
  // Umbrales de actividad: entrar en modo mando solo con entradas de puntero (stick izquierdo, A, X).
  private const float UmbralStickCursor = 0.2f;
  private const float UmbralStickCamara = 0.4f;
  private const float UmbralMandoTocado = 0.15f;
  private const float UmbralGatillo = 0.5f;
  // Un mouse quieto sobre la mesa puede moverse 1-3 px por vibracion: no debe sacar del modo mando.
  private const float UmbralMovimientoMouse = 6f;

  // Cursor: velocidad en px/s a 1080p (se escala con la altura de pantalla).
  private const float VelocidadBaseCursor = 900f;
  private const float MultiplicadorAceleracionMax = 2f;
  private const float RetardoAceleracion = 0.35f;
  private const float DuracionAceleracion = 0.45f;
  private const float FriccionSobreInteractuable = 0.55f;
  private const float DeltaMaximo = 0.05f;

  // Rueda virtual: una muesca al apretar el gatillo y luego repeticion.
  private const float RetardoPrimeraRepeticionScroll = 0.3f;
  private const float IntervaloRepeticionScroll = 0.11f;

  private static int frameActualizado = -1;
  private static bool modoMando;
  private static bool hayMando;
  private static bool mandoTocado;
  private static Vector2 cursor;
  private static bool izquierdoHeld, izquierdoDown, izquierdoUp;
  private static bool derechoHeld, derechoDown, derechoUp;
  private static float scrollFrame;
  private static int direccionScrollSostenido;
  private static float proximoScroll;
  private static float tiempoStickPleno;
  private static Vector3 ultimaPosicionMouse;
  private static bool ultimaPosicionMouseValida;
  private static bool modoCambioEsteFrame;
  private static bool glifosActivos;

  // Lo actualiza CursorVisualManager: con el cursor sobre algo interactuable el cursor virtual frena.
  public static bool CursorSobreInteractuable;

  // Lo actualiza CursorVisualManager: lo que esta bajo el cursor tambien responde al clic derecho (X).
  public static bool CursorSobreClicDerecho;

  // Vibracion breve al usar algo con A (se puede apagar en Opciones > Accesos rapidos > Mando).
  private const string PrefVibracion = "mando_vibracion";
  private static int vibracion = -1;
  private static float finVibracion = -1f;
  private static bool clicPendiente;
  private static Transform destinoClicUI;
  private static bool clicEnControl;
  // Frame en que se reservo cada glifo (ver ReservarGlifo). -10: nunca.
  private static readonly int[] frameReservaGlifo = CrearReservas();
  private static int frameClicPendiente;

  public static bool Vibracion
  {
    get
    {
      if (vibracion < 0) { vibracion = PlayerPrefs.GetInt(PrefVibracion, 1) != 0 ? 1 : 0; }
      return vibracion == 1;
    }
    set
    {
      vibracion = value ? 1 : 0;
      PlayerPrefs.SetInt(PrefVibracion, vibracion);
      PlayerPrefs.Save();
      if (!value) { DetenerVibracion(); }
    }
  }

  // Velocidad del cursor virtual elegida por el jugador (Opciones > Accesos rapidos > Mando).
  private const string PrefVelocidadCursor = "mando_velocidad_cursor";
  public const float VelocidadCursorMinima = 0.5f;
  public const float VelocidadCursorMaxima = 2f;
  private static float velocidadCursor = -1f;

  internal static float? PruebaVelocidadCursor;
  public static float VelocidadCursor
  {
    get
    {
      if (velocidadCursor < 0f)
      {
        velocidadCursor = Mathf.Clamp(PlayerPrefs.GetFloat(PrefVelocidadCursor, 1f), VelocidadCursorMinima, VelocidadCursorMaxima);
      }

      return velocidadCursor;
    }
    set
    {
      velocidadCursor = Mathf.Clamp(value, VelocidadCursorMinima, VelocidadCursorMaxima);
      PlayerPrefs.SetFloat(PrefVelocidadCursor, velocidadCursor);
      PlayerPrefs.Save();
    }
  }

  public static bool ModoMandoActivo { get { Actualizar(); return modoMando; } }
  public static bool HayMando { get { Actualizar(); return hayMando; } }
  public static bool ModoCambioEsteFrame { get { Actualizar(); return modoCambioEsteFrame; } }
  public static Vector2 PosicionCursor { get { Actualizar(); return cursor; } }

  // Si la UI debe mostrar glifos del mando en lugar de teclas: sigue al ultimo dispositivo usado.
  // Cualquier entrada del mando los activa; una tecla o el mouse los apaga. En Steam Deck quedan siempre
  // activos (el trackpad llega como mouse, pero sigue siendo el mando del jugador).
  public static bool MostrarGlifos { get { Actualizar(); return glifosActivos; } }

  // Mientras se usa el mando, la navegacion clasica de la UI (ejes "Horizontal"/"Submit" del Input Manager,
  // que tambien leen el joystick) queda anulada para que A no vuelva a "presionar" el ultimo boton seleccionado.
  public static bool SuprimirNavegacionUI { get { Actualizar(); return modoMando || mandoTocado; } }

  public static bool BotonVirtualHeld(int boton)
  {
    Actualizar();
    return !TecladoPantallaSteamDeck.OcupaEntrada && (boton == 0 ? izquierdoHeld : boton == 1 && derechoHeld);
  }

  public static bool BotonVirtualDown(int boton)
  {
    Actualizar();
    return !TecladoPantallaSteamDeck.OcupaEntrada && (boton == 0 ? izquierdoDown : boton == 1 && derechoDown);
  }

  private static bool seleccionConsumida;

  internal static bool ConsumirSeleccionDeMando()
  {
#if ENABLE_INPUT_SYSTEM
    if (BotonVirtualDown(0) && Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
    {
      seleccionConsumida = true;
      izquierdoDown = izquierdoHeld = false;
      return true;
    }
#endif
    return false;
  }

  public static bool BotonVirtualUp(int boton)
  {
    Actualizar();
    return !TecladoPantallaSteamDeck.OcupaEntrada && (boton == 0 ? izquierdoUp : boton == 1 && derechoUp);
  }

  public static float ScrollVirtual
  {
    get
    {
      Actualizar();
      if (scrollFrame == 0f) return 0f;
      var gatillo = scrollFrame > 0f ? GlifoMando.GatilloDer : GlifoMando.GatilloIzq;
      return GlifoReservado(gatillo) || AtajoBotonMando.UsaGatillo(gatillo) ? 0f : scrollFrame;
    }
  }

  // Escape del teclado o B / Start del mando.
  private static int escapeAtendido = -1;
  internal static void ConsumirEscape() => escapeAtendido = Time.frameCount;

  public static bool EscapeDown()
  {
    if (MargenAscua.ReservoEscape || escapeAtendido == Time.frameCount) return false;
    if (Input.GetKeyDown(KeyCode.Escape)) { return true; }
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && ((g.buttonEast.wasPressedThisFrame && !GlifoReservado(GlifoMando.Este))
      || (g.startButton.wasPressedThisFrame && !GlifoReservado(GlifoMando.Menu)));
#else
    return false;
#endif
  }

  // ---------------------------------------------------------------- reservas
  // Una ventana que usa un boton del mando para otra cosa (opciones de un evento, objetivos, cerrar una ventana
  // con B...) lo reserva: ese frame y el siguiente, el boton no dispara su atajo normal. Durar dos frames hace
  // que no importe el orden de los Update.

  private static int[] CrearReservas()
  {
    int[] reservas = new int[System.Enum.GetValues(typeof(GlifoMando)).Length];
    for (int i = 0; i < reservas.Length; i++) { reservas[i] = -10; }
    return reservas;
  }

  public static void ReservarGlifo(GlifoMando glifo)
  {
    int indice = (int)glifo;
    if (indice >= 0 && indice < frameReservaGlifo.Length) { frameReservaGlifo[indice] = Time.frameCount; }
  }

  public static bool GlifoReservado(GlifoMando glifo)
  {
    int indice = (int)glifo;
    return indice >= 0 && indice < frameReservaGlifo.Length && Time.frameCount - frameReservaGlifo[indice] <= 1;
  }

  // Si el boton del glifo se apreto en este frame (lectura directa: no mira reservas). A y X no cuentan: son el
  // clic del cursor. La cruceta sola exige RB suelto, y "RB + cruceta", RB apretado.
  public static bool GlifoPresionado(GlifoMando glifo)
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    if (g == null) { return false; }
    bool rb = g.rightShoulder.isPressed;
    switch (glifo)
    {
      case GlifoMando.Norte: return g.buttonNorth.wasPressedThisFrame;
      case GlifoMando.Este: return g.buttonEast.wasPressedThisFrame;
      case GlifoMando.GatilloIzq: return g.leftTrigger.wasPressedThisFrame;
      case GlifoMando.GatilloDer: return g.rightTrigger.wasPressedThisFrame;
      case GlifoMando.HombroIzq: return g.leftShoulder.wasPressedThisFrame;
      case GlifoMando.HombroDer: return g.rightShoulder.wasPressedThisFrame;
      case GlifoMando.StickIzqClic: return g.leftStickButton.wasPressedThisFrame;
      case GlifoMando.StickDerClic: return g.rightStickButton.wasPressedThisFrame;
      case GlifoMando.Vista: return g.selectButton.wasPressedThisFrame;
      case GlifoMando.Menu: return g.startButton.wasPressedThisFrame;
      case GlifoMando.CrucetaArriba: return !rb && g.dpad.up.wasPressedThisFrame;
      case GlifoMando.CrucetaDerecha: return !rb && g.dpad.right.wasPressedThisFrame;
      case GlifoMando.CrucetaAbajo: return !rb && g.dpad.down.wasPressedThisFrame;
      case GlifoMando.CrucetaIzquierda: return !rb && g.dpad.left.wasPressedThisFrame;
      case GlifoMando.HombroDerCrucetaArriba: return rb && g.dpad.up.wasPressedThisFrame;
      case GlifoMando.HombroDerCrucetaDerecha: return rb && g.dpad.right.wasPressedThisFrame;
      case GlifoMando.HombroDerCrucetaAbajo: return rb && g.dpad.down.wasPressedThisFrame;
      case GlifoMando.HombroDerCrucetaIzquierda: return rb && g.dpad.left.wasPressedThisFrame;
    }
#endif
    return false;
  }

  // LB / RB equivalen a RePag / AvPag en las vistas paginadas (bitacora, registro de campania).
  public static bool PaginaAnteriorDown()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && g.leftShoulder.wasPressedThisFrame && !GlifoReservado(GlifoMando.HombroIzq);
#else
    return false;
#endif
  }

  public static bool PaginaSiguienteDown()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && g.rightShoulder.wasPressedThisFrame && !GlifoReservado(GlifoMando.HombroDer);
#else
    return false;
#endif
  }

  // Boton Vista / Select / Create: en campania abre la Bitacora (en batalla es la vista tactica, via Hotkeys).
  public static bool BotonVistaDown()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && g.selectButton.wasPressedThisFrame && !GlifoReservado(GlifoMando.Vista);
#else
    return false;
#endif
  }

  // Cruceta: 0 = arriba, 1 = derecha, 2 = abajo, 3 = izquierda.
  public static bool CrucetaDown(int direccion)
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    if (g == null) { return false; }
    switch (direccion)
    {
      case 0: return g.dpad.up.wasPressedThisFrame;
      case 1: return g.dpad.right.wasPressedThisFrame;
      case 2: return g.dpad.down.wasPressedThisFrame;
      case 3: return g.dpad.left.wasPressedThisFrame;
    }
#endif
    return false;
  }

  public static bool HombroDerechoHeld()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && g.rightShoulder.isPressed;
#else
    return false;
#endif
  }

  // Lleva el cursor virtual a un punto de la pantalla (entra en modo mando si hacia falta).
  public static void MoverCursorA(Vector2 posicion)
  {
    Actualizar();
    if (!hayMando) { return; }
    if (!modoMando) { CambiarModo(true, new Vector3(posicion.x, posicion.y, 0f)); }
    cursor = posicion;
    ClampCursor();
  }

  public static bool ClicProgramado => clicPendiente;

  // Lleva el cursor a un punto y hace clic con A dos frames despues (para que el juego vea el hover antes del clic).
  public static void ProgramarClic(Vector2 posicion)
  {
    MoverCursorA(posicion);
    if (!modoMando) { return; }
    clicPendiente = true;
    clicEnControl = false;
    destinoClicUI = null;
    frameClicPendiente = Time.frameCount + 2;
  }

  private static AtajoBotonMando atajoClicUI;

  internal static void ProgramarClicUI(Transform objetivo, AtajoBotonMando atajo = null)
  {
    ProgramarClic(AtajoBotonMando.CentroEnPantalla(objetivo));
    destinoClicUI = objetivo;
    atajoClicUI = atajo;
    clicEnControl = true;
  }

  // Pulso corto de vibracion (si el jugador no la apago). Intensidades de 0 a 1.
  public static void Vibrar(float bajo, float alto, float duracion)
  {
#if ENABLE_INPUT_SYSTEM
    if (!Vibracion) { return; }
    Gamepad g = Gamepad.current;
    if (g == null) { return; }
    g.SetMotorSpeeds(Mathf.Clamp01(bajo), Mathf.Clamp01(alto));
    finVibracion = Time.unscaledTime + Mathf.Max(0.02f, duracion);
#endif
  }

  public static void DetenerVibracion()
  {
#if ENABLE_INPUT_SYSTEM
    finVibracion = -1f;
    Gamepad g = Gamepad.current;
    if (g != null) { g.ResetHaptics(); }
#endif
  }

  // Y salta la intro de batalla (equivale a Espacio).
  public static bool SaltarIntroDown()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && g.buttonNorth.wasPressedThisFrame && !GlifoReservado(GlifoMando.Norte);
#else
    return false;
#endif
  }

  // Saltar los logos del arranque: A, B o Start (como Escape en el teclado).
  public static bool SaltarLogoDown()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame);
#else
    return false;
#endif
  }

  // ---------------------------------------------------------------- atajos

  // Bindings fijos de mando. Se suman a las teclas (no las reemplazan) y respetan los mismos bloqueos
  // que Hotkeys (tutorial, escritura, captura de teclas), porque solo se consultan desde Hotkeys.Down/Held.
  internal static bool AccionDown(HotkeyAction accion)
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    if (g == null) { return false; }
    // Un boton que una ventana esta usando para otra cosa no dispara su atajo normal (ver ReservarGlifo).
    if (GlifoReservado(GlifoDeAccion(accion))) { return false; }

    switch (accion)
    {
      case HotkeyAction.BattleEndTurn: return g.buttonNorth.wasPressedThisFrame;
      case HotkeyAction.BattleUnitDisplay: return g.selectButton.wasPressedThisFrame;
      case HotkeyAction.BattleEnemyInfo: return g.rightStickButton.wasPressedThisFrame;
      case HotkeyAction.BattleFastMode: return g.leftStickButton.wasPressedThisFrame;
      case HotkeyAction.BattlePreviewHostile: return g.leftShoulder.wasPressedThisFrame;
      case HotkeyAction.BattleSkill1: return DpadHabilidad(g, g.dpad.up, false);
      case HotkeyAction.BattleSkill2: return DpadHabilidad(g, g.dpad.right, false);
      case HotkeyAction.BattleSkill3: return DpadHabilidad(g, g.dpad.down, false);
      case HotkeyAction.BattleSkill4: return DpadHabilidad(g, g.dpad.left, false);
      case HotkeyAction.BattleSkill5: return DpadHabilidad(g, g.dpad.up, true);
      case HotkeyAction.BattleSkill6: return DpadHabilidad(g, g.dpad.right, true);
      case HotkeyAction.BattleSkill7: return DpadHabilidad(g, g.dpad.down, true);
      case HotkeyAction.BattleSkill8: return DpadHabilidad(g, g.dpad.left, true);

      case HotkeyAction.CampCharacters: return g.buttonNorth.wasPressedThisFrame;
      case HotkeyAction.CampUpgrades: return g.dpad.up.wasPressedThisFrame;
      case HotkeyAction.CampFollowers: return g.dpad.right.wasPressedThisFrame;
      case HotkeyAction.CampRest: return g.dpad.down.wasPressedThisFrame;

      // El manual va en la cruceta izquierda solo fuera de combate (en combate es la habilidad 4).
      case HotkeyAction.Handbook: return g.dpad.left.wasPressedThisFrame && !EnBatalla();
    }
#endif
    return false;
  }

  // Una orden puntual (p. ej. terminar turno o elegir habilidad) tiene prioridad sobre un paso simultáneo.
  internal static bool BotonPulsadoConPaso()
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    return g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame
      || g.buttonWest.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame
      || g.dpad.up.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame
      || g.dpad.down.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame
      || g.leftStickButton.wasPressedThisFrame || g.rightStickButton.wasPressedThisFrame
      || g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame
      || g.leftTrigger.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame
      || g.startButton.wasPressedThisFrame || g.selectButton.wasPressedThisFrame);
#else
    return false;
#endif
  }

  internal static Vector2 EjeStickDerecho
  {
    get
    {
#if ENABLE_INPUT_SYSTEM
      if (Gamepad.current != null) { return Gamepad.current.rightStick.ReadValue(); }
#endif
      return Vector2.zero;
    }
  }

  internal static bool AccionHeld(HotkeyAction accion)
  {
#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    if (g == null || (GlifoDeAccion(accion) == GlifoMando.StickDer && GlifoReservado(GlifoMando.StickDer))) { return false; }

    switch (accion)
    {
      case HotkeyAction.BattlePreviewHostile: return g.leftShoulder.isPressed;
      case HotkeyAction.CameraLeft: return g.rightStick.ReadValue().x < -UmbralStickCamara;
      case HotkeyAction.CameraRight: return g.rightStick.ReadValue().x > UmbralStickCamara;
      case HotkeyAction.CameraDown: return g.rightStick.ReadValue().y < -UmbralStickCamara;
      case HotkeyAction.CameraUp: return g.rightStick.ReadValue().y > UmbralStickCamara;
    }
#endif
    return false;
  }

#if ENABLE_INPUT_SYSTEM
  private static bool DpadHabilidad(Gamepad g, UnityEngine.InputSystem.Controls.ButtonControl direccion, bool conRB)
  {
    return direccion.wasPressedThisFrame && g.rightShoulder.isPressed == conRB;
  }
#endif

  // Glifo del boton del mando asignado a una accion (el mismo mapeo que AccionDown/AccionHeld).
  public static GlifoMando GlifoDeAccion(HotkeyAction accion)
  {
    switch (accion)
    {
      case HotkeyAction.BattleEndTurn: return GlifoMando.Norte;
      case HotkeyAction.BattleUnitDisplay: return GlifoMando.Vista;
      case HotkeyAction.BattleEnemyInfo: return GlifoMando.StickDerClic;
      case HotkeyAction.BattleFastMode: return GlifoMando.StickIzqClic;
      case HotkeyAction.BattlePreviewHostile: return GlifoMando.HombroIzq;
      case HotkeyAction.BattleSkill1: return GlifoMando.CrucetaArriba;
      case HotkeyAction.BattleSkill2: return GlifoMando.CrucetaDerecha;
      case HotkeyAction.BattleSkill3: return GlifoMando.CrucetaAbajo;
      case HotkeyAction.BattleSkill4: return GlifoMando.CrucetaIzquierda;
      case HotkeyAction.BattleSkill5: return GlifoMando.HombroDerCrucetaArriba;
      case HotkeyAction.BattleSkill6: return GlifoMando.HombroDerCrucetaDerecha;
      case HotkeyAction.BattleSkill7: return GlifoMando.HombroDerCrucetaAbajo;
      case HotkeyAction.BattleSkill8: return GlifoMando.HombroDerCrucetaIzquierda;
      case HotkeyAction.CampCharacters: return GlifoMando.Norte;
      case HotkeyAction.CampUpgrades: return GlifoMando.CrucetaArriba;
      case HotkeyAction.CampFollowers: return GlifoMando.CrucetaDerecha;
      case HotkeyAction.CampRest: return GlifoMando.CrucetaAbajo;
      case HotkeyAction.Handbook: return GlifoMando.CrucetaIzquierda;
      case HotkeyAction.CameraLeft:
      case HotkeyAction.CameraRight:
      case HotkeyAction.CameraUp:
      case HotkeyAction.CameraDown:
        return GlifoMando.StickDer;
    }

    return GlifoMando.Ninguno;
  }

  private static bool EnBatalla()
  {
    CampaignManager campania = CampaignManager.Instance;
    if (campania != null && campania.scAdministradorEscenas != null)
    {
      return campania.scAdministradorEscenas.escenaActual == 1;
    }

    return BattleManager.Instance != null;
  }

  // Tras recuperar el foco, la posicion del mouse del sistema puede saltar sin que el jugador lo mueva.
  internal static void OlvidarPosicionMouse()
  {
    ultimaPosicionMouseValida = false;
  }

  // ---------------------------------------------------------------- estado por frame

  internal static void Actualizar()
  {
    int frame = Time.frameCount;
    if (frame == frameActualizado) { return; }
    frameActualizado = frame;

    modoCambioEsteFrame = false;
    izquierdoDown = izquierdoUp = derechoDown = derechoUp = false;
    scrollFrame = 0f;

    Vector3 posicionMouse = Input.mousePosition;
    bool mouseUsado = ultimaPosicionMouseValida
      && (posicionMouse - ultimaPosicionMouse).sqrMagnitude > UmbralMovimientoMouse * UmbralMovimientoMouse;
    mouseUsado |= Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)
      || Input.mouseScrollDelta.sqrMagnitude > 0.0001f;
    ultimaPosicionMouse = posicionMouse;
    ultimaPosicionMouseValida = true;

#if ENABLE_INPUT_SYSTEM
    Gamepad g = Gamepad.current;
    hayMando = g != null;
    if (g == null)
    {
      mandoTocado = false;
      glifosActivos = false;
      if (modoMando) { CambiarModo(false, posicionMouse); }
      clicPendiente = false;
      LiberarBotones();
      return;
    }

    Vector2 stick = g.leftStick.ReadValue();
    bool entradaPuntero = stick.sqrMagnitude > UmbralStickCursor * UmbralStickCursor
      || g.buttonSouth.wasPressedThisFrame
      || g.buttonWest.wasPressedThisFrame;

    mandoTocado = entradaPuntero
      || stick.sqrMagnitude > UmbralMandoTocado * UmbralMandoTocado
      || g.rightStick.ReadValue().sqrMagnitude > UmbralMandoTocado * UmbralMandoTocado
      || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed
      || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed
      || g.leftStickButton.isPressed || g.rightStickButton.isPressed
      || g.dpad.ReadValue().sqrMagnitude > 0.01f
      || g.leftTrigger.ReadValue() > UmbralMandoTocado || g.rightTrigger.ReadValue() > UmbralMandoTocado;

    ActualizarGlifos(mandoTocado, mouseUsado);

    if (modoMando && mouseUsado)
    {
      CambiarModo(false, posicionMouse);
    }
    else if (!modoMando && entradaPuntero)
    {
      CambiarModo(true, posicionMouse);
    }

    ActualizarScroll(g);

    if (finVibracion > 0f && Time.unscaledTime >= finVibracion)
    {
      DetenerVibracion();
    }

    if (!modoMando)
    {
      clicPendiente = false;
      LiberarBotones();
      tiempoStickPleno = 0f;
      return;
    }

    MoverCursor(stick);
    bool clicForzado = clicPendiente && frame >= frameClicPendiente;
    if (clicForzado)
    {
      clicPendiente = false;
      if (clicEnControl)
      {
        // La animación puede haber movido el botón o un modal puede cubrirlo desde el atajo.
        clicForzado = destinoClicUI && destinoClicUI.gameObject.activeInHierarchy
          && (ReferenceEquals(atajoClicUI, null) || (atajoClicUI && atajoClicUI.EsUsable()))
          && (!destinoClicUI.TryGetComponent<UnityEngine.UI.Selectable>(out var control) || control.IsInteractable())
          && AtajoBotonMando.RecibiriaClic(destinoClicUI);
        if (clicForzado) { cursor = AtajoBotonMando.CentroEnPantalla(destinoClicUI); }
        destinoClicUI = null;
        atajoClicUI = null;
        clicEnControl = false;
      }
    }
    if (!g.buttonSouth.isPressed || g.buttonSouth.wasPressedThisFrame) seleccionConsumida = false;
    ActualizarBoton(ref izquierdoHeld, ref izquierdoDown, ref izquierdoUp, (g.buttonSouth.isPressed && !seleccionConsumida) || clicForzado);
    ActualizarBoton(ref derechoHeld, ref derechoDown, ref derechoUp, g.buttonWest.isPressed);

    // Confirmacion tactil al usar algo con A o X.
    if ((izquierdoDown || derechoDown) && CursorSobreInteractuable)
    {
      Vibrar(0.08f, 0.22f, 0.045f);
    }
#else
    hayMando = false;
    mandoTocado = false;
    glifosActivos = false;
#endif
  }

  private static void ActualizarGlifos(bool entradaMando, bool mouseUsado)
  {
    // En Steam Deck los controles integrados son el mando del jugador: el trackpad llega como mouse y los
    // botones traseros pueden llegar como teclas (Steam Input), asi que los glifos quedan siempre activos.
    if (PlataformaRuntime.EsSteamDeck)
    {
      glifosActivos = true;
      return;
    }

    if (entradaMando)
    {
      glifosActivos = true;
      return;
    }

    // Input.anyKeyDown tambien cuenta botones del mouse y del joystick: los del joystick ya se descartaron
    // (entradaMando seria true) y los del mouse se excluyen aca.
    bool tecladoUsado = Input.anyKeyDown
      && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);
    if (tecladoUsado || mouseUsado)
    {
      glifosActivos = false;
    }
  }

  private static void CambiarModo(bool activar, Vector3 posicionMouse)
  {
    modoMando = activar;
    modoCambioEsteFrame = true;
    tiempoStickPleno = 0f;

    if (activar)
    {
      bool mouseEnPantalla = posicionMouse.x >= 0f && posicionMouse.y >= 0f
        && posicionMouse.x < Screen.width && posicionMouse.y < Screen.height;
      cursor = mouseEnPantalla
        ? new Vector2(posicionMouse.x, posicionMouse.y)
        : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }
    else
    {
      // Al volver al mouse, un boton virtual que quedo apretado se suelta en este frame.
      izquierdoUp = izquierdoHeld;
      derechoUp = derechoHeld;
      izquierdoHeld = derechoHeld = false;
    }
  }

  private static void LiberarBotones()
  {
    if (izquierdoHeld) { izquierdoUp = true; }
    if (derechoHeld) { derechoUp = true; }
    izquierdoHeld = derechoHeld = false;
  }

  private static void ActualizarBoton(ref bool held, ref bool down, ref bool up, bool presionado)
  {
    down = presionado && !held;
    up = !presionado && held;
    held = presionado;
  }

  private static void MoverCursor(Vector2 stick)
  {
    float dt = Mathf.Min(Time.unscaledDeltaTime, DeltaMaximo);
    float magnitud = Mathf.Clamp01(stick.magnitude);
    if (magnitud <= 0.0001f)
    {
      tiempoStickPleno = 0f;
      ClampCursor();
      return;
    }

    // Respuesta cuadratica: precision con poca inclinacion, velocidad con el stick a fondo.
    float respuesta = magnitud * magnitud;
    if (magnitud > 0.9f)
    {
      tiempoStickPleno += dt;
    }
    else
    {
      tiempoStickPleno = 0f;
    }

    float aceleracion = 1f + (MultiplicadorAceleracionMax - 1f)
      * Mathf.Clamp01((tiempoStickPleno - RetardoAceleracion) / DuracionAceleracion);
    float friccion = CursorSobreInteractuable && tiempoStickPleno <= RetardoAceleracion ? FriccionSobreInteractuable : 1f;
    float velocidad = VelocidadBaseCursor * (Screen.height / 1080f) * respuesta * aceleracion * friccion * (PruebaVelocidadCursor ?? VelocidadCursor);

    cursor += stick.normalized * velocidad * dt;
    ClampCursor();
  }

  private static void ClampCursor()
  {
    cursor.x = Mathf.Clamp(cursor.x, 0f, Mathf.Max(0f, Screen.width - 1f));
    cursor.y = Mathf.Clamp(cursor.y, 0f, Mathf.Max(0f, Screen.height - 1f));
  }

#if ENABLE_INPUT_SYSTEM
  private static void ActualizarScroll(Gamepad g)
  {
    // RT = rueda hacia arriba (acercar / subir), LT = rueda hacia abajo.
    bool arriba = g.rightTrigger.ReadValue() > UmbralGatillo;
    bool abajo = g.leftTrigger.ReadValue() > UmbralGatillo;
    int direccion = arriba == abajo ? 0 : (arriba ? 1 : -1);

    if (direccion == 0)
    {
      direccionScrollSostenido = 0;
      return;
    }

    float ahora = Time.unscaledTime;
    if (direccion != direccionScrollSostenido)
    {
      direccionScrollSostenido = direccion;
      proximoScroll = ahora + RetardoPrimeraRepeticionScroll;
      scrollFrame = direccion;
      return;
    }

    if (ahora >= proximoScroll)
    {
      proximoScroll = ahora + IntervaloRepeticionScroll;
      scrollFrame = direccion;
    }
  }
#endif
}
