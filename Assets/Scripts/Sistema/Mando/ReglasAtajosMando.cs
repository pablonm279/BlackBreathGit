using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Que boton del mando le corresponde a cada control de la interfaz (ver AtajoBotonMando). Convenciones:
//   Y  -> accion principal de la ventana (Continuar, Comenzar, Confirmar descanso, Aceptar...)
//   B  -> cerrar la ventana de arriba (su X / Volver / Salir), en lugar de cerrar todo
//   cruceta ↑ → ↓ -> opciones de una decision (Si / No, ofrendas, personaje para un nodo...)
//   LB / RB -> pestaña o pagina anterior / siguiente
// Los controles se reconocen por nombre (y por el nombre del padre, o por estar dentro de cierta ventana). Muchas
// ventanas se arman por codigo al abrirse, asi que la escena se revisa cada poco mientras hay un mando conectado.
// Si un control cambia de nombre, simplemente se queda sin atajo: nunca se rompe nada del juego.
public static class ReglasAtajosMando
{
  private const float SegundosEntreBusquedas = 0.25f;

  private sealed class Regla
  {
    public string padre;          // nombre del padre directo; "Prefijo*" para un prefijo; null: cualquiera
    public string ancestro;       // nombre de algun ancestro (exacto); null: no se exige
    public System.Type ventana;   // componente en algun ancestro; null: no se exige
    public GlifoMando glifo;
    public Vector2 esquina;
  }

  private static readonly Vector2 ArribaDerecha = new Vector2(1f, 1f);
  private static readonly Vector2 ArribaIzquierda = new Vector2(0f, 1f);
  private static readonly Vector2 AlaIzquierda = new Vector2(0f, 0.5f);
  private static readonly Vector2 AlaDerecha = new Vector2(1f, 0.5f);

  private static readonly Dictionary<string, List<Regla>> reglasPorNombre = new Dictionary<string, List<Regla>>();
  private static readonly HashSet<int> revisados = new HashSet<int>();
  private static float proximaBusqueda;
  private static bool busquedaCompleta = true;

  static ReglasAtajosMando()
  {
    // ---- Serria
    Y("OmitirSerria", "EntradaSerria");
    Y("MejorasSerria", "CiudadSerria");
    B("CerrarMejorasSerria", "MejorasPuerto");
    Y("VerMejorasSerria", "PanelSerria");
    B("CerrarResumenSerria", "PanelSerria");
    Y("InvertirSerria", "PanelSerria");
    B("CerrarFichaSerria", "PanelSerria");

    // ---- Menu principal
    Y("bt_Continuar", "Botonera");
    Y("bt_CargarPartida", "Botonera");
    Opcion("DataSi", "FondoDisclaimer", GlifoMando.CrucetaArriba);
    Opcion("DataNo", "FondoDisclaimer", GlifoMando.CrucetaDerecha);
    // Eleccion de zona para una partida nueva: flechas con la cruceta, Y comienza, B vuelve.
    R("FlechaZonaIizq", "Panelfondo", null, null, GlifoMando.CrucetaIzquierda, AlaIzquierda);
    R("FlechaZonaDer", "Panelfondo", null, null, GlifoMando.CrucetaDerecha, AlaDerecha);
    Y("btnNuevazona", "Panelfondo");
    R("VerCinematicaZona", "Panelfondo", null, null, GlifoMando.CrucetaArriba, AlaIzquierda);
    B("Cerrar", "Panelfondo");
    B("Cerrar", "Crónica Ascua");

    // ---- Confirmaciones Si / No (sobrescribir partida, salir del juego)
    foreach (string confirmacion in new[] { "ConfirmarSobreescribir", "Confirmar" })
    {
      Opcion("bt_si", confirmacion, GlifoMando.CrucetaArriba);
      Opcion("bt_no", confirmacion, GlifoMando.CrucetaDerecha);
      // El "No" tambien con B (en la otra punta, para no pisar el glifo de la cruceta).
      R("bt_no", confirmacion, null, null, GlifoMando.Este, ArribaDerecha);
    }

    // ---- Opciones (menu principal, campania y la copia del Manual)
    foreach (string opciones in new[] { "Opciones", "OpcionesIGNORAR" })
    {
      B("bt_Volver", opciones);
    }

    // ---- Campania: ventanas de una sola accion
    Y("Continuar", "Descripci*");          // presentacion de cada zona
    Y("Continuar", "Derrota");
    Y("Continuar", "VictoriaZona");
    Y("Continuar", "PanelLore");
    Y("btComenzar", "EmpezarBatalla");
    Y("btComenzar", "EmpezarBatallaCaravana");
    Y("btComenzar", "TerminarBatalla");
    R("AbrirMilicia", null, null, typeof(LibroCaravana), GlifoMando.CrucetaArriba, AlaIzquierda);
    R("ReclutarLancero", null, null, typeof(LibroCaravana), GlifoMando.CrucetaIzquierda, ArribaIzquierda);
    R("ReclutarBallestero", null, null, typeof(LibroCaravana), GlifoMando.CrucetaDerecha, ArribaDerecha);
    Y("Marcharse", "UIAsentamientoDestruido");
    Y("ContinuarAsentamientoArrasado", "VistaAsentamiento");
    Y("BtnVisitarAsentamiento", "Contenido");
    Y("AceptarVilla", "DialogoVilla");
    B("VolverVilla", "DialogoVilla");
    B("CerrarVilla", "DetalleDestino");
    Opcion("RespuestaVilla0", "Contenido", GlifoMando.CrucetaIzquierda);
    Opcion("RespuestaVilla1", "Contenido", GlifoMando.CrucetaDerecha);

    // ---- Nodo con personajes: elegir a quien mandar y aceptar
    Opcion("Opción 1 Personaje", "UIMenuNodoPersonaje*", GlifoMando.CrucetaArriba);
    Opcion("Opción 2 Personaje", "UIMenuNodoPersonaje*", GlifoMando.CrucetaDerecha);
    Opcion("Opción 3 Personaje", "UIMenuNodoPersonaje*", GlifoMando.CrucetaAbajo);
    Y("AceptarSequito", "UIMenuNodoPersonaje*");

    // ---- Santuario y puesto comercial
    Opcion("btnOfrendaOro", "UISantuario", GlifoMando.CrucetaArriba);
    Opcion("btnOfrendaBueyes", "UISantuario", GlifoMando.CrucetaDerecha);
    B("btnSalir", "UISantuario");
    // El primer barrido incluye el botón inactivo antes de moverlo a la cabecera.
    B("btnSalir", "UIPuestoComercial");
    B("btnSalir", "PuestoCabecera");
    Y("ConfirmarTaller", "Tasación");
    R("PuestoRecursos", "PuestoCabecera", null, null, GlifoMando.HombroIzq, ArribaIzquierda);
    R("PuestoHerreria", "PuestoCabecera", null, null, GlifoMando.HombroDer, ArribaDerecha);

    // ---- Asentamiento: los cuatro lugares con la cruceta (Marcharse queda sin atajo: es irreversible)
    // El primer barrido también puede encontrar la botonera inactiva antes de construir la vista.
    R("Mercado", null, "UIAsentamiento", null, GlifoMando.CrucetaArriba, AlaIzquierda);
    R("Taverna", null, "UIAsentamiento", null, GlifoMando.CrucetaDerecha, AlaIzquierda);
    R("Plaza", null, "UIAsentamiento", null, GlifoMando.CrucetaAbajo, AlaIzquierda);
    R("Posada", null, "UIAsentamiento", null, GlifoMando.CrucetaIzquierda, AlaIzquierda);
    Opcion("BtnPuestoComercial", null, GlifoMando.CrucetaArriba);
    Opcion("BtnTaverna", null, GlifoMando.CrucetaDerecha);
    Opcion("BtnPlazaPrincipal", null, GlifoMando.CrucetaAbajo);
    Opcion("BtnPosada", null, GlifoMando.CrucetaIzquierda);

    // ---- Descanso (la ventana vieja de la escena y la que se arma por codigo)
    Y("Descansar", "V2-MenuDescanso");
    Y("Confirmar descanso", null);
    B("Cerrar", "Descanso - Panel");
    B("Cerrar ayuda", null);

    // ---- Menus de la caravana: su X
    B("Cerrar", "V2Bitacora");
    B("Cerrar", "V2-Sequitos");
    B("Cerrar", "V2-Caravana");
    B("Cerrar", "V2-PersonajesInfo");
    B("Cerrar (1)", "Panel");               // vista previa de la clase, dentro de Personajes
    B("Salir", "ContInventario");
    R("Cerrar", null, null, typeof(BitacoraPestanas), GlifoMando.Este, AlaIzquierda);
    R("Cerrar", null, null, typeof(InventarioVentana), GlifoMando.Este, AlaIzquierda);
    B("HerrCerrar", null);

    // ---- Pestañas con LB / RB
    R("MercTabComprar", null, null, null, GlifoMando.HombroIzq, ArribaIzquierda);
    R("MercTabVender", null, null, null, GlifoMando.HombroDer, ArribaDerecha);
    R("Pociones", "Producción", "Sala de Curanderos", null, GlifoMando.HombroIzq, ArribaIzquierda);
    R("Ungüentos", "Producción", "Sala de Curanderos", null, GlifoMando.HombroDer, ArribaDerecha);
    // Paginas de la Bitacora vieja (LB / RB ya las pasan: aca solo se agrega el glifo y el clic en la flecha).
    R("rePag", "V2Bitacora", null, null, GlifoMando.HombroIzq, ArribaIzquierda);
    R("avPag", "V2Bitacora", null, null, GlifoMando.HombroDer, ArribaDerecha);
    // Presentacion de region (Bosque / Paso): pestañas Historia y Mecanica (cada boton se llama como su texto en español).
    R("Historia", null, null, typeof(PanelInformacionRegion), GlifoMando.HombroIzq, ArribaIzquierda);
    R("Mecánica", null, null, typeof(PanelInformacionRegion), GlifoMando.HombroDer, ArribaDerecha);

    // ---- Ultimas palabras: Y graba el epitafio (el boton se llama como su texto, en cada idioma)
    foreach (string grabar in new[] { "Grabar epitafio", "Engrave epitaph", "Gravar epitáfio", "刻下墓志铭" })
    {
      R(grabar, null, "AvisoMuerte", null, GlifoMando.Norte, ArribaDerecha);
    }

    // ---- Tutorial: Y = Siguiente (solo se ve en los pasos que avanzan a mano)
    Y("AscuaContinuar", "PanelTutorial");
    Y("AscuaContinuar", "PanelCombate");
    Y("AscuaContinuar", "Paso*");
    Y("AscuaContinuar", "TooltipChico");
    Y("AscuaContinuar", "TooltipGrande");
    Y("btnSiguiente", "PanelTutorial");
    Y("Siguiente", "Paso*");
    Y("ButtonContinuar", "TooltipChico");
    Y("ButtonContinuar", "TooltipGrande");
  }

  private static void Y(string nombre, string padre) => R(nombre, padre, null, null, GlifoMando.Norte, ArribaDerecha);

  // B va al costado izquierdo: los botones de cerrar suelen ser una X chica que el glifo taparia.
  private static void B(string nombre, string padre) => R(nombre, padre, null, null, GlifoMando.Este, AlaIzquierda);

  private static void Opcion(string nombre, string padre, GlifoMando glifo) => R(nombre, padre, null, null, glifo, AlaIzquierda);

  private static void R(string nombre, string padre, string ancestro, System.Type ventana, GlifoMando glifo, Vector2 esquina)
  {
    if (!reglasPorNombre.TryGetValue(nombre, out List<Regla> lista))
    {
      lista = new List<Regla>();
      reglasPorNombre[nombre] = lista;
    }

    lista.Add(new Regla { padre = padre, ancestro = ancestro, ventana = ventana, glifo = glifo, esquina = esquina });
  }

  // Al cargar una escena: los controles de antes ya no existen.
  public static void OlvidarEscena()
  {
    revisados.Clear();
    proximaBusqueda = 0f;
    busquedaCompleta = true;
  }

  // Cada frame desde ControladorEntradaMando; busca controles nuevos cada 0,25 s mientras hay un mando conectado.
  // La primera busqueda de cada escena incluye lo apagado; despues alcanza con lo que esta a la vista (un control
  // recien abierto o creado aparece ahi), que es mucho menos para recorrer.
  public static void Actualizar()
  {
    if (!EntradaMando.HayMando || Time.unscaledTime < proximaBusqueda) { return; }
    proximaBusqueda = Time.unscaledTime + SegundosEntreBusquedas;
    FindObjectsInactive inactivos = busquedaCompleta ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
    busquedaCompleta = false;

    foreach (Button boton in Object.FindObjectsByType<Button>(inactivos, FindObjectsSortMode.None))
    {
      Revisar(boton);
    }

    foreach (InventarioBoton boton in Object.FindObjectsByType<InventarioBoton>(inactivos, FindObjectsSortMode.None))
    {
      Revisar(boton);
    }

    // Campamento en el camino: sus cuatro decisiones, con la cruceta como las opciones de un evento.
    foreach (PanelCampamentoCamino panel in Object.FindObjectsByType<PanelCampamentoCamino>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
    {
      AtajosOpcionesMando.ConfigurarDinamico(panel.gameObject, typeof(BotonEventoCampania));
    }
  }

  private static void Revisar(Component control)
  {
    if (control == null || !revisados.Add(control.GetInstanceID())) { return; }
    if (!reglasPorNombre.TryGetValue(control.gameObject.name, out List<Regla> lista)) { return; }

    Transform padre = control.transform.parent;
    for (int i = 0; i < lista.Count; i++)
    {
      Regla regla = lista[i];
      if (regla.padre != null && !CoincidePadre(padre, regla.padre)) { continue; }
      if (regla.ancestro != null && !TieneAncestro(control.transform, regla.ancestro)) { continue; }
      if (regla.ventana != null && control.GetComponentInParent(regla.ventana, true) == null) { continue; }

      AtajoBotonMando.Asignar(control.gameObject, regla.glifo, regla.esquina);
    }
  }

  private static bool CoincidePadre(Transform padre, string patron)
  {
    if (padre == null) { return false; }
    string nombre = padre.name;
    return patron.EndsWith("*")
      ? nombre.StartsWith(patron.Substring(0, patron.Length - 1), System.StringComparison.Ordinal)
      : nombre == patron;
  }

  private static bool TieneAncestro(Transform t, string nombre)
  {
    for (Transform p = t.parent; p != null; p = p.parent)
    {
      if (p.name == nombre) { return true; }
    }

    return false;
  }
}
