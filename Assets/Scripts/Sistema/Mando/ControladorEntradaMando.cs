using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Objeto persistente que aplica el modo mando cada frame: instala la entrada del cursor virtual en el
// EventSystem de cada escena, emula los OnMouse* sobre colliders, oculta el cursor del sistema y muestra
// el cursor por software. Se crea solo; sin mando conectado no cambia nada del juego.
[DefaultExecutionOrder(-10000)]
public sealed class ControladorEntradaMando : MonoBehaviour
{
  private static ControladorEntradaMando instancia;

  // Etiquetas fijas de las escenas que nombran una tecla, como '(Hotkey: "C")' en la campania.
  private static readonly Regex PatronEtiquetaAtajo = new Regex("^\\s*\\(Hotkey:\\s*\"?([A-Za-z])\"?\\)\\s*$");
  private static readonly Dictionary<char, HotkeyAction> AccionPorTecla = new Dictionary<char, HotkeyAction>
  {
    { 'C', HotkeyAction.CampCharacters },
    { 'R', HotkeyAction.CampRest },
    { 'I', HotkeyAction.CampUpgrades },
    { 'M', HotkeyAction.CampFollowers },
    { 'H', HotkeyAction.Handbook }
  };
  // Botones de las escenas que reciben una insignia con el boton del mando equivalente ("Padre/Nombre").
  // Solo botones cuyo atajo de mando hace exactamente lo mismo que el clic.
  private static readonly (string padre, string nombre, GlifoMando glifo, Vector2 esquina)[] InsigniasEscena =
  {
    ("V2-BarraSubmenus", "BotonMejoras", GlifoMando.CrucetaArriba, new Vector2(1f, 1f)),
    ("V2-BarraSubmenus", "BotonSequitos", GlifoMando.CrucetaDerecha, new Vector2(1f, 1f)),
    ("V2-BarraSubmenus", "BotonDiario", GlifoMando.Vista, new Vector2(1f, 1f)),
    ("Canvas", "Descansar", GlifoMando.CrucetaAbajo, new Vector2(1f, 1f)),
    ("Canvas", "btnOpciones", GlifoMando.Menu, new Vector2(1f, 1f)),
    // Menú clásico de personajes: los gatillos recorren el plantel.
    ("V2-BarraPersonajes", "V2MENUPERSONAJES", GlifoMando.GatilloIzq, new Vector2(0f, 1f)),
    ("V2-BarraPersonajes", "V2MENUPERSONAJES", GlifoMando.GatilloDer, new Vector2(1f, 1f))
    // Los botones que el mando aprieta (B en las X de cerrar, Y en Continuar...) estan en ReglasAtajosMando.
  };

  private readonly List<TMP_Text> textosEscena = new List<TMP_Text>(256);
  private readonly List<Transform> transformsEscena = new List<Transform>(1024);
  private BattleManager batallaDecorada;
  private InsigniaGlifoMando finTurno, modoRapido, infoEnemigo;
  private readonly List<TMP_Text> textosPorRedibujar = new List<TMP_Text>();
  private bool estadoGlifosAplicado;
  private bool glifosAplicados;
  private FamiliaGlifosMando familiaAplicada;

  private readonly EmuladorOnMouseMando emulador = new EmuladorOnMouseMando();
  private EntradaPunteroBaseInput entradaUI;
  private ObjetivosMandoBatalla selectorObjetivos;
  private CursorVirtualMando cursorVirtual;
  private bool modoAplicado;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  private static void Crear()
  {
    if (instancia != null) { return; }

    GameObject go = new GameObject("ControladorEntradaMando");
    DontDestroyOnLoad(go);
    instancia = go.AddComponent<ControladorEntradaMando>();
  }

  private void Awake()
  {
    if (instancia != null && instancia != this)
    {
      Destroy(gameObject);
      return;
    }

    instancia = this;
    entradaUI = gameObject.AddComponent<EntradaPunteroBaseInput>();
    cursorVirtual = CursorVirtualMando.Crear(transform);
    selectorObjetivos = ObjetivosMandoBatalla.Crear(transform);
  }

  private void OnEnable()
  {
    SceneManager.sceneLoaded += AlCargarEscena;
    TMPro_EventManager.TEXT_CHANGED_EVENT.Add(AlCambiarTexto);
  }

  private void OnDisable()
  {
    SceneManager.sceneLoaded -= AlCargarEscena;
    TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(AlCambiarTexto);
  }

  private void OnApplicationQuit()
  {
    EntradaMando.DetenerVibracion();
    // En el editor, los sprite assets del proyecto no deben quedar con los glifos como respaldo.
    GlifosTMP.QuitarDeSpriteAssets();
  }

  // Textos creados en ejecucion (tooltips, botones, paneles): reciben el preprocesador la primera vez que se dibujan.
  private void AlCambiarTexto(Object objeto)
  {
    TMP_Text texto = objeto as TMP_Text;
    if (texto == null || texto.textPreprocessor != null) { return; }

    if (!AsignarPreprocesador(texto)) { return; }
    if (TextoMando.TieneDisparadores(texto.text))
    {
      TextoMando.Registrar(texto);
      if (EntradaMando.MostrarGlifos)
      {
        // Ya se dibujo sin el preprocesador: se redibuja al final del frame (no dentro del evento de TMP).
        textosPorRedibujar.Add(texto);
      }
    }
  }

  private void AgregarInsigniasEscena(GameObject[] raices)
  {
    for (int r = 0; r < raices.Length; r++)
    {
      transformsEscena.Clear();
      raices[r].GetComponentsInChildren(true, transformsEscena);
      for (int i = 0; i < transformsEscena.Count; i++)
      {
        Transform t = transformsEscena[i];
        for (int k = 0; k < InsigniasEscena.Length; k++)
        {
          (string padre, string nombre, GlifoMando glifo, Vector2 esquina) = InsigniasEscena[k];
          if (t.name != nombre) { continue; }
          if (t.parent == null || t.parent.name != padre) { continue; }
          InsigniaGlifoMando.Asegurar(t.gameObject, glifo, esquina);
        }
      }
    }

    transformsEscena.Clear();
  }

  // Eventos de campania (y sus paneles de nodo de recursos y claro): la cruceta elige la opcion (ver
  // AtajosOpcionesMando). Los botones se crean en ejecucion, asi que se buscan por tipo bajo el EventosAdmin,
  // que solo esta activo mientras hay un evento en pantalla.
  private void ConfigurarOpcionesEventos(GameObject[] raices)
  {
    for (int r = 0; r < raices.Length; r++)
    {
      EventosAdmin[] eventos = raices[r].GetComponentsInChildren<EventosAdmin>(true);
      for (int i = 0; i < eventos.Length; i++)
      {
        AtajosOpcionesMando.ConfigurarDinamico(eventos[i].gameObject, typeof(BotonEventoCampania));
      }
    }
  }

  // Los botones de batalla se conocen por el BattleManager (terminar turno y modo rapido).
  private void DecorarBatalla()
  {

    BattleManager batalla = BattleManager.Instance;
    if (!batalla) return;
    if (batalla != batallaDecorada)
    {
      batallaDecorada = batalla;
      finTurno = InsigniaGlifoMando.Asegurar(batalla.UIGOPasarTurno, GlifoMando.Norte);
      modoRapido = InsigniaGlifoMando.Asegurar(batalla.btnModoRapido, GlifoMando.StickIzqClic);
      infoEnemigo = InsigniaGlifoMando.Asegurar(batalla.scUIInfoChar ? batalla.scUIInfoChar.btninfoEnemigos : null, GlifoMando.StickDerClic);
    }
    bool campo = EntradaMando.MostrarGlifos && batalla.AdmiteOrdenesMando;
    if (finTurno) finTurno.Glifo = campo && batalla.MuestraFinTurnoMando ? GlifoMando.Norte : GlifoMando.Ninguno;
    if (modoRapido) modoRapido.Glifo = campo ? GlifoMando.StickIzqClic : GlifoMando.Ninguno;
    if (infoEnemigo) infoEnemigo.Glifo = campo && !batalla.PanelDescripcionHabilidadActual ? GlifoMando.StickDerClic : GlifoMando.Ninguno;
  }

  // Lo que escribe el jugador en un campo de texto nunca se adapta (escribir "clic" no debe mostrar un glifo).
  private static bool AsignarPreprocesador(TMP_Text texto)
  {
    TMP_InputField campo = texto.GetComponentInParent<TMP_InputField>(true);
    if (campo != null && campo.textComponent == texto)
    {
      texto.textPreprocessor = PreprocesadorSinCambios.Instancia;
      return false;
    }

    texto.textPreprocessor = new PreprocesadorTextoMando(texto);
    return true;
  }

  private sealed class PreprocesadorSinCambios : ITextPreprocessor
  {
    public static readonly PreprocesadorSinCambios Instancia = new PreprocesadorSinCambios();

    public string PreprocessText(string text)
    {
      return text;
    }
  }

  // Una sola pasada por escena: a cada etiqueta de atajo le agrega el glifo del mando equivalente.
  private void AlCargarEscena(Scene escena, LoadSceneMode modo)
  {
    ReglasAtajosMando.OlvidarEscena();
    GameObject[] raices = escena.GetRootGameObjects();
    for (int r = 0; r < raices.Length; r++)
    {
      textosEscena.Clear();
      raices[r].GetComponentsInChildren(true, textosEscena);
      for (int i = 0; i < textosEscena.Count; i++)
      {
        TMP_Text texto = textosEscena[i];
        bool adaptable = texto.textPreprocessor is PreprocesadorTextoMando
          || (texto.textPreprocessor == null && AsignarPreprocesador(texto));

        string contenido = texto.text;
        if (adaptable && TextoMando.TieneDisparadores(contenido))
        {
          TextoMando.Registrar(texto);
        }

        if (string.IsNullOrEmpty(contenido) || contenido.Length > 20 || contenido.IndexOf("Hotkey", System.StringComparison.Ordinal) < 0)
        {
          continue;
        }

        Match coincidencia = PatronEtiquetaAtajo.Match(contenido);
        if (!coincidencia.Success) { continue; }

        char tecla = char.ToUpperInvariant(coincidencia.Groups[1].Value[0]);
        if (AccionPorTecla.TryGetValue(tecla, out HotkeyAction accion))
        {
          IconoGlifoMando.Asignar(texto, EntradaMando.GlifoDeAccion(accion));
        }
      }
    }

    textosEscena.Clear();
    AgregarInsigniasEscena(raices);
    ConfigurarOpcionesEventos(raices);
    GlifosTMP.RegistrarEnSpriteAssetsCargados();
    if (EntradaMando.MostrarGlifos)
    {
      TextoMando.RefrescarTodo();
    }
  }

  private void Update()
  {
    EntradaMando.Actualizar();
    InstalarEntradaEnEventSystem();
    TecladoPantallaSteamDeck.Actualizar();
    DecorarBatalla();
    ReglasAtajosMando.Actualizar();
    AtajoBotonMando.ProcesarTodos();

    bool modoMando = EntradaMando.ModoMandoActivo;
    if (modoMando != modoAplicado)
    {
      AplicarModo(modoMando);
    }

    // Textos con referencias a mouse o teclas: se redibujan al cambiar entre mando y teclado o de familia.
    bool glifos = EntradaMando.MostrarGlifos;
    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (!estadoGlifosAplicado || glifos != glifosAplicados || (glifos && familia != familiaAplicada))
    {
      bool habiaCambio = estadoGlifosAplicado || glifos;
      estadoGlifosAplicado = true;
      glifosAplicados = glifos;
      familiaAplicada = familia;
      if (habiaCambio) { TextoMando.RefrescarTodo(); }
    }

    if (!modoMando) { return; }

    // MenuController (y cualquier otro) puede volver a mostrar el cursor del sistema.
    if (Cursor.visible) { Cursor.visible = false; }

    selectorObjetivos.ConfirmarConA();
    emulador.Procesar(EntradaMando.PosicionCursor, EntradaMando.BotonVirtualDown(0), EntradaMando.BotonVirtualHeld(0));
  }

  private void LateUpdate()
  {
    TecladoPantallaSteamDeck.DespuesDeEscribir();
    if (textosPorRedibujar.Count == 0) { return; }

    for (int i = 0; i < textosPorRedibujar.Count; i++)
    {
      TMP_Text texto = textosPorRedibujar[i];
      if (texto != null) { texto.ForceMeshUpdate(true, true); }
    }

    textosPorRedibujar.Clear();
  }

  private void AplicarModo(bool modoMando)
  {
    modoAplicado = modoMando;
    if (modoMando)
    {
      emulador.Activar();
      Cursor.visible = false;
    }
    else
    {
      emulador.Desactivar();
      Cursor.visible = true;
    }

    if (cursorVirtual != null)
    {
      cursorVirtual.Mostrar(modoMando);
    }
  }

  private void InstalarEntradaEnEventSystem()
  {
    EventSystem eventSystem = EventSystem.current;
    if (eventSystem == null || entradaUI == null) { return; }

    BaseInputModule modulo = eventSystem.currentInputModule;
    if (modulo == null)
    {
      modulo = eventSystem.GetComponent<BaseInputModule>();
    }

    if (modulo != null && modulo.inputOverride != entradaUI)
    {
      modulo.inputOverride = entradaUI;
    }
  }

  private void OnApplicationFocus(bool foco)
  {
    // Al recuperar el foco, la posicion del mouse del sistema puede saltar: no debe sacar del modo mando
    // por si sola, pero si el jugador mueve el mouse, el cambio ocurre normalmente.
    if (!foco)
    {
      // Un pulso a medias no debe quedar vibrando mientras el juego esta en segundo plano.
      EntradaMando.DetenerVibracion();
      return;
    }

    EntradaMando.OlvidarPosicionMouse();
    if (modoAplicado)
    {
      Cursor.visible = false;
    }
  }

  private void OnDestroy()
  {
    if (instancia == this)
    {
      TecladoPantallaSteamDeck.Apagar();
      emulador.Desactivar();
      instancia = null;
    }
  }
}
