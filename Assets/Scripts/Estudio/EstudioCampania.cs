#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EstudioBatalla
{
  /// <summary>
  /// Situaciones de campaña: la caravana en el mapa de la zona pedida, con el clima, la hora y los recursos
  /// elegidos, sin combates forzados. Ejecuta los pasos de viaje (destino, tipo de nodo, evento) y, si se pide,
  /// pilotea los viajes y las decisiones de los eventos. Usa solo lo que el juego ya expone, más el gancho del
  /// evento forzado en CatalogoEventosCampania.
  /// </summary>
  public class EstudioCampania : MonoBehaviour
  {
    public static EstudioCampania Instancia { get; private set; }

    // Tipos de nodo que abren pantallas que el piloto no sabe cerrar: el viaje automático los evita.
    static readonly int[] TiposConPantalla = { 4, 6, 7, 14 };

    static int eventoForzado;

    public int ClimaFijo;                 // 0 = el clima cambia como en el juego
    public bool Piloto;                   // viaja solo cuando no hay pasos
    public string OpcionEventos = "";     // "" decide la persona; "A", "B" o "azar"
    public float SegundosLectura = 4f;
    public float SegundosEntreViajes = 2f;
    public string Estado { get; private set; } = "";
    public int PasosPendientes => pasos.Count;
    public bool Activa => activa;

    readonly List<EstudioPasoViaje> pasos = new List<EstudioPasoViaje>();
    EstudioEscena escena;
    bool activa;
    bool tuvoPasos;
    bool pasosTerminados;
    int fallosPaso;

    // Observación
    bool viajandoAntes;
    bool eventoAntes;
    bool batallaAntes;
    int climaAntes;
    float quietoDesde;
    float esperarHasta;
    float eventoDesde;
    int eleccionesEvento;
    string opcionPendiente = "";
    float trabadoDesde = -1f;
    float resultadoDesde = -1f;
    float menuBatallaDesde = -1f;

    public static int EventoForzadoPendiente => eventoForzado;

    public static void ForzarProximoEvento(int id)
    {
      eventoForzado = Mathf.Max(0, id);
    }

    /// <summary>Lo consume el gancho de CatalogoEventosCampania: el próximo evento al azar es este.</summary>
    public static bool ConsumirEventoForzado(out int id)
    {
      id = eventoForzado;
      if (id <= 0)
      {
        return false;
      }

      eventoForzado = 0;
      return true;
    }

    void Awake()
    {
      Instancia = this;
    }

    void OnDestroy()
    {
      if (Instancia == this)
      {
        Instancia = null;
      }

      eventoForzado = 0;
      EstudioMarcadores.FocoCampania = null;
      EstudioHud.RamaConservadaEnModo1 = null;
    }

    public void Detener()
    {
      activa = false;
      pasos.Clear();
      eventoForzado = 0;
      Estado = "";
      EstudioMarcadores.FocoCampania = null;
      EstudioHud.RamaConservadaEnModo1 = null;
    }

    // ------------------------------------------------------------------ preparación

    public IEnumerator Preparar(EstudioEscena e)
    {
      Detener();
      escena = e;
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null)
      {
        Estado = "No hay campaña cargada.";
        yield break;
      }

      EstudioViaje v = e.campania ?? new EstudioViaje();
      if (e.semilla != 0)
      {
        UnityEngine.Random.InitState(e.semilla);
      }

      CerrarDescripcionZona();
      yield return null;

      if (cm.scAtributosZona != null && cm.scAtributosZona.ID != Mathf.Clamp(e.zona, 1, 3))
      {
        Debug.LogWarning("[Estudio] La campaña arrancó en la zona " + cm.scAtributosZona.ID + " y no en la " + e.zona + ".");
      }

      // Los recursos van antes que "sin peleas": ese modo del juego también bloquea las pérdidas.
      FijarRecursos(cm, v);
      EstudioReflexion.Escribir(cm, "debugIgnorarCombates", !v.peleas);
      EstudioReflexion.Escribir(cm, "debugMostrarTodosLosCaminosMapa", v.revelarMapa);
      if (v.caravanaPropia && e.heroes != null && e.heroes.Count > 0)
      {
        ReemplazarCaravana(cm, e.heroes);
      }

      AplicarClima(Mathf.Clamp(e.clima, 1, EstudioCatalogo.ClimaMaximo));
      ClimaFijo = v.climaFijo ? cm.intTipoClima : 0;
      if (v.hora >= 0f)
      {
        FijarHora(v.hora);
      }

      if (v.pasos != null)
      {
        pasos.AddRange(v.pasos.Where(p => p != null));
      }

      tuvoPasos = pasos.Count > 0;
      pasosTerminados = false;
      fallosPaso = 0;
      Piloto = v.viajeAutomatico;
      OpcionEventos = v.opcionEventos ?? "";
      SegundosLectura = Mathf.Max(0.5f, v.segundosLectura);
      SegundosEntreViajes = Mathf.Max(0f, v.segundosEntreViajes);
      opcionPendiente = "";

      MapaManager mapa = cm.scMapaManager;
      EstudioMarcadores.FocoCampania = mapa != null && mapa.goCaravana != null ? mapa.goCaravana.transform : null;
      EstudioHud.RamaConservadaEnModo1 = () => CampaignManager.Instance != null && CampaignManager.Instance.UIEvetos != null
        ? CampaignManager.Instance.UIEvetos.transform
        : null;
      viajandoAntes = cm.MoviendoCaravana;
      eventoAntes = EventoAbierto(cm);
      batallaAntes = EnBatalla;
      climaAntes = cm.intTipoClima;
      quietoDesde = Time.realtimeSinceStartup;
      esperarHasta = 0f;
      trabadoDesde = -1f;
      activa = true;
      Estado = pasos.Count > 0 ? pasos.Count + " pasos de viaje" : Piloto ? "Viaje automático" : "Campaña libre";
      yield return null;
    }

    static void CerrarDescripcionZona()
    {
      foreach (TextoInicialManager t in FindObjectsByType<TextoInicialManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      {
        if (t != null && t.gameObject.activeInHierarchy)
        {
          try
          {
            t.Continuar();
          }
          catch (Exception ex)
          {
            Debug.LogWarning("[Estudio] No se pudo cerrar la descripción de zona: " + ex.Message);
            t.gameObject.SetActive(false);
          }
        }
      }
    }

    static void FijarRecursos(CampaignManager cm, EstudioViaje v)
    {
      if (v.civiles >= 0) cm.CambiarCivilesActuales(v.civiles - Mathf.RoundToInt(cm.GetCivilesActual()));
      if (v.esperanza >= 0) cm.CambiarEsperanzaActualFija(v.esperanza - cm.GetEsperanzaActual());
      if (v.suministros >= 0) cm.CambiarSuministrosActuales(v.suministros - cm.GetSuministrosActuales());
      if (v.materiales >= 0) cm.CambiarMaterialesActuales(v.materiales - cm.GetMaterialesActuales());
      if (v.bueyes >= 0) cm.CambiarBueyesActuales(v.bueyes - cm.GetBueyesActual());
      if (v.oro >= 0) cm.CambiarOroActual(v.oro - cm.GetOroActuales());
    }

    static void ReemplazarCaravana(CampaignManager cm, List<EstudioHeroe> heroes)
    {
      List<Personaje> lista = cm.scMenuPersonajes != null ? cm.scMenuPersonajes.listaPersonajes : null;
      if (lista == null)
      {
        return;
      }

      List<Personaje> nuevos = new List<Personaje>();
      foreach (EstudioHeroe h in heroes)
      {
        if (nuevos.Count >= 7)
        {
          break;
        }

        Personaje p = EstudioSpawner.CrearPersonaje(h);
        if (p != null)
        {
          nuevos.Add(p);
        }
      }

      if (nuevos.Count == 0)
      {
        return;
      }

      Personaje[] viejos = lista.ToArray();
      lista.Clear();
      foreach (Personaje p in viejos)
      {
        if (p != null)
        {
          cm.DescartarPersonajeCandidato(p);
        }
      }

      lista.AddRange(nuevos);
      EstudioReflexion.Llamar(cm, "RefrescarRetratosPersonajesCampania", true);
      cm.RefrescarBarraPersonajesCampania();
    }

    // ------------------------------------------------------------------ clima y hora

    public void AplicarClima(int clima)
    {
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null || clima <= 0)
      {
        return;
      }

      cm.intTipoClima = clima;
      EstudioReflexion.Llamar(cm, "AplicarSpriteClimaDesdeEstadoActual");
      cm.RefrescarVfxClimaCalor();
      if (cm.scMapaManager != null)
      {
        cm.scMapaManager.RefrescarVisibilidadExploracion();
      }

      EstudioReflexion.Llamar(cm, "SincronizarVisualesMenuDescansoClima");
      if (ClimaFijo > 0)
      {
        ClimaFijo = clima;
      }
    }

    /// <summary>Lleva el reloj a esa hora (siempre hacia adelante, sin consumir raciones ni mover el Aliento).</summary>
    public static void FijarHora(float hora)
    {
      CampaignManager cm = CampaignManager.Instance;
      if (cm == null)
      {
        return;
      }

      double actual = cm.ObtenerHorasTotales();
      double dia = Math.Floor(actual / 24d);
      double nueva = dia * 24d + Mathf.Repeat(hora, 24f);
      if (nueva < actual - 0.01d)
      {
        nueva += 24d;
      }

      EstudioReflexion.Escribir(cm, "horasTotales", nueva);
      cm.RefrescarRelojCampania();
      cm.RefrescarVfxClimaCalor();
    }

    // ------------------------------------------------------------------ nodos y viaje

    public static Nodo NodoActual => CampaignManager.Instance != null && CampaignManager.Instance.scMapaManager != null
      ? CampaignManager.Instance.scMapaManager.nodoActual
      : null;

    /// <summary>Vecinos a los que se puede viajar ahora (sin túneles, que piden su acceso propio).</summary>
    public static List<Nodo> Vecinos()
    {
      List<Nodo> r = new List<Nodo>();
      Nodo origen = NodoActual;
      if (origen == null)
      {
        return r;
      }

      foreach (Nodo n in origen.DestinosPosibles)
      {
        CaminoConexion c = n != null ? origen.ObtenerConexionHacia(n) : null;
        if (c != null && !c.EsAtajoSubterraneo && c.linea != null && !r.Contains(n))
        {
          r.Add(n);
        }
      }

      r.Sort((a, b) => a.posYNodo.CompareTo(b.posYNodo));
      return r;
    }

    /// <summary>Convierte el nodo en el tipo pedido y lo muestra revelado, para que en el mapa ya se vea lo que es.</summary>
    public static void ConvertirNodo(Nodo n, int tipo)
    {
      if (n == null || tipo <= 0)
      {
        return;
      }

      if (tipo == 4)
      {
        n.ForzarSettlement(true);
      }
      else
      {
        n.tipoNodo = tipo;
      }

      n.revelado = true;
      n.nodoDespejado = false;
      n.AplicarVisualGuardado(tipo, false);
    }

    public bool ViajarA(Nodo destino, int tipoNodo = 0, int evento = 0, string opcion = "")
    {
      CampaignManager cm = CampaignManager.Instance;
      Nodo origen = NodoActual;
      if (cm == null || origen == null || destino == null || cm.MoviendoCaravana)
      {
        return false;
      }

      if (evento > 0 && tipoNodo <= 0 && destino.tipoNodo != 2)
      {
        tipoNodo = 2; // el evento pedido sale en un nodo de evento
      }

      if (tipoNodo > 0)
      {
        ConvertirNodo(destino, tipoNodo);
      }

      if (evento > 0)
      {
        ForzarProximoEvento(evento);
      }

      if (!cm.IntentarIniciarViajeDesdeNodoActual())
      {
        return false;
      }

      cm.MoviendoCaravana = true;
      destino.MoverJugadorANodo(origen, destino);
      opcionPendiente = opcion ?? "";
      quietoDesde = Time.realtimeSinceStartup;
      return true;
    }

    Nodo ElegirDestino(string spec, int tipoPedido)
    {
      List<Nodo> vecinos = Vecinos();
      if (vecinos.Count == 0)
      {
        return null;
      }

      spec = (spec ?? "").Trim().ToLowerInvariant();
      if (spec.StartsWith("tipo:", StringComparison.Ordinal))
      {
        if (int.TryParse(spec.Substring(5), out int t))
        {
          Nodo conTipo = vecinos.FirstOrDefault(n => n.tipoNodo == t);
          return conTipo != null ? conTipo : vecinos[UnityEngine.Random.Range(0, vecinos.Count)];
        }
      }
      else if (spec.Contains(","))
      {
        string[] partes = spec.Split(',');
        if (partes.Length == 2 && int.TryParse(partes[0], out int x) && int.TryParse(partes[1], out int y))
        {
          return vecinos.FirstOrDefault(n => n.posXNodo == x && n.posYNodo == y);
        }
      }

      if (tipoPedido > 0)
      {
        return vecinos[UnityEngine.Random.Range(0, vecinos.Count)];
      }

      List<Nodo> tranquilos = vecinos.Where(n => Array.IndexOf(TiposConPantalla, n.tipoNodo) < 0).ToList();
      List<Nodo> pool = tranquilos.Count > 0 ? tranquilos : vecinos;
      return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    // ------------------------------------------------------------------ estado del juego

    public static bool EnBatalla
    {
      get
      {
        BattleManager bm = BattleManager.Instance;
        return bm != null && bm.isActiveAndEnabled;
      }
    }

    static bool MenuBatallaAbierto(CampaignManager cm)
    {
      return cm.scMenuBatallas != null && cm.scMenuBatallas.gameObject.activeInHierarchy;
    }

    public static bool EventoAbierto(CampaignManager cm)
    {
      return cm != null && cm.UIEvetos != null && cm.UIEvetos.activeInHierarchy;
    }

    static string TituloEvento(CampaignManager cm)
    {
      EventosAdmin ea = cm != null && cm.UIEvetos != null ? cm.UIEvetos.GetComponent<EventosAdmin>() : null;
      TMPro.TextMeshProUGUI t = ea != null ? EstudioReflexion.Leer<TMPro.TextMeshProUGUI>(ea, "txtTitulo") : null;
      return t != null ? t.text : "";
    }

    Vector3? PosicionCaravana()
    {
      return EstudioMarcadores.FocoCampania != null ? EstudioMarcadores.FocoCampania.position : (Vector3?)null;
    }

    void Marcar(string tipo, string detalle, int peso)
    {
      // Los eventos se muestran en el centro de la pantalla; lo demás, donde está la caravana.
      bool centro = tipo == "evento" || tipo == "eleccion";
      EstudioMarcadores.RegistrarEnMundo(tipo, centro ? null : PosicionCaravana(), detalle, peso);
    }

    // ------------------------------------------------------------------ ciclo

    void Update()
    {
      EstudioDirector d = EstudioDirector.Instancia;
      CampaignManager cm = CampaignManager.Instance;
      if (!activa || d == null || cm == null || d.Fase != FaseEstudio.Campania)
      {
        return;
      }

      if (ClimaFijo > 0 && cm.intTipoClima != ClimaFijo)
      {
        AplicarClima(ClimaFijo);
      }

      Observar(cm);

      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g != null && g.Grabando && escena != null && escena.grabacion.segundosMax > 0f && g.SegundosGrabados >= escena.grabacion.segundosMax)
      {
        d.TerminarCampania("Se alcanzó el tiempo máximo de grabación.");
        return;
      }

      if (EnBatalla)
      {
        Estado = "Batalla en curso";
        return;
      }

      // Sin peleas: las batallas que abre un evento (p. ej. "Defender") se descartan como las de los nodos.
      if (cm.DebugIgnorarCombatesActivo && MenuBatallaAbierto(cm))
      {
        if (menuBatallaDesde < 0f)
        {
          menuBatallaDesde = Time.realtimeSinceStartup;
        }
        else if (Time.realtimeSinceStartup - menuBatallaDesde > 0.6f)
        {
          menuBatallaDesde = -1f;
          cm.scMenuBatallas.gameObject.SetActive(false);
          Marcar("batalla_omitida", "", 0);
          Debug.Log("[Estudio] Batalla de evento omitida: las peleas están apagadas.");
        }

        return;
      }

      menuBatallaDesde = -1f;

      if (EventoAbierto(cm))
      {
        PilotearEvento(cm, d);
        return;
      }

      if (cm.MoviendoCaravana)
      {
        quietoDesde = Time.realtimeSinceStartup;
        trabadoDesde = -1f;
        Estado = "Viajando";
        return;
      }

      EjecutarPasos(cm, d);
    }

    void Observar(CampaignManager cm)
    {
      bool viajando = cm.MoviendoCaravana;
      if (viajando && !viajandoAntes)
      {
        Nodo destino = EstudioReflexion.Leer<Nodo>(cm, "nodoDestinoActual");
        Marcar("viaje", destino != null && destino.revelado && destino.tipoNodo > 0 ? EstudioCatalogo.NombreTipoNodo(destino.tipoNodo) : "", 1);
      }
      else if (!viajando && viajandoAntes)
      {
        Nodo n = NodoActual;
        Marcar("llegada", n != null ? EstudioCatalogo.NombreTipoNodo(n.tipoNodo) : "", 1);
      }

      viajandoAntes = viajando;

      bool evento = EventoAbierto(cm);
      if (evento && !eventoAntes)
      {
        eventoDesde = Time.realtimeSinceStartup;
        resultadoDesde = -1f;
        eleccionesEvento = 0;
        Marcar("evento", TituloEvento(cm), 2);
      }

      eventoAntes = evento;

      bool batalla = EnBatalla;
      if (batalla != batallaAntes)
      {
        Marcar(batalla ? "batalla" : "fin_batalla", "", 1);
        batallaAntes = batalla;
      }

      if (cm.intTipoClima != climaAntes)
      {
        climaAntes = cm.intTipoClima;
        Marcar("clima", EstudioCatalogo.NombreClima(climaAntes), 1);
      }
    }

    void PilotearEvento(CampaignManager cm, EstudioDirector d)
    {
      string opcion = !string.IsNullOrEmpty(opcionPendiente) ? opcionPendiente : OpcionEventos;
      if (string.IsNullOrEmpty(opcion) && d.Automatico)
      {
        opcion = "A"; // nadie mira: algo hay que elegir
      }

      if (string.IsNullOrEmpty(opcion))
      {
        Estado = "Evento abierto: elegí una opción";
        return;
      }

      if (eleccionesEvento >= 8)
      {
        Estado = "El evento no se cierra: resolvelo a mano";
        return;
      }

      float ahora = Time.realtimeSinceStartup;
      PanelEventosCampania panel = BuscarPanelEventos(cm);
      if (panel != null)
      {
        if (panel.MostrandoResultado)
        {
          // Resultado a la vista (tirada incluida): se deja leer y se aprieta Continuar.
          BotonEventoCampania continuar = BotonContinuar(panel);
          if (continuar == null)
          {
            Estado = "Evento: resolviendo...";
            resultadoDesde = -1f;
            return;
          }

          if (resultadoDesde < 0f)
          {
            resultadoDesde = ahora;
          }

          float falta = Mathf.Max(2f, SegundosLectura * 0.8f) - (ahora - resultadoDesde);
          if (falta > 0f)
          {
            Estado = "Evento: continúa en " + falta.ToString("0.0") + " s";
            return;
          }

          eleccionesEvento++;
          resultadoDesde = -1f;
          continuar.onClick.Invoke();
          opcionPendiente = "";
          return;
        }

        if (EstudioReflexion.Leer(panel, "ocupado", false))
        {
          return;
        }

        float espera = SegundosLectura - (ahora - eventoDesde);
        if (espera > 0f)
        {
          Estado = "Evento: elige " + opcion + " en " + espera.ToString("0.0") + " s";
          return;
        }

        string[] acciones = EstudioReflexion.Leer<string[]>(panel, "acciones");
        int indice = ElegirIndice(opcion, acciones);
        eleccionesEvento++;
        eventoDesde = ahora;
        if (indice < 0)
        {
          Estado = "El evento no tiene opciones disponibles";
          return;
        }

        Marcar("eleccion", acciones[indice], 2);
        EstudioReflexion.Llamar(panel, "Elegir", indice);
        return;
      }

      // Sin el panel nuevo: botones clásicos A / B.
      if (SegundosLectura - (ahora - eventoDesde) > 0f)
      {
        return;
      }

      EventosAdmin ea = cm.UIEvetos.GetComponent<EventosAdmin>();
      GameObject a = ea != null ? EstudioReflexion.Leer<GameObject>(ea, "botonA") : null;
      GameObject b = ea != null ? EstudioReflexion.Leer<GameObject>(ea, "botonB") : null;
      bool hayA = BotonUsable(a);
      bool hayB = BotonUsable(b);
      GameObject elegido;
      switch (opcion.Trim().ToUpperInvariant())
      {
        case "A": elegido = hayA ? a : hayB ? b : null; break;
        case "B": elegido = hayB ? b : hayA ? a : null; break;
        default: elegido = hayA && hayB ? (UnityEngine.Random.value < 0.5f ? a : b) : hayA ? a : hayB ? b : null; break;
      }

      eleccionesEvento++;
      eventoDesde = ahora;
      if (elegido != null)
      {
        Marcar("eleccion", elegido.name, 2);
        elegido.GetComponent<Button>().onClick.Invoke();
      }
    }

    static int ElegirIndice(string opcion, string[] acciones)
    {
      if (acciones == null)
      {
        return -1;
      }

      List<int> disponibles = new List<int>();
      for (int i = 0; i < acciones.Length; i++)
      {
        if (!string.IsNullOrEmpty(acciones[i]))
        {
          disponibles.Add(i);
        }
      }

      if (disponibles.Count == 0)
      {
        return -1;
      }

      switch (opcion.Trim().ToUpperInvariant())
      {
        case "A": return disponibles.Contains(0) ? 0 : disponibles[0];
        case "B": return disponibles.Contains(1) ? 1 : disponibles[disponibles.Count - 1];
        default: return disponibles[UnityEngine.Random.Range(0, disponibles.Count)];
      }
    }

    static PanelEventosCampania BuscarPanelEventos(CampaignManager cm)
    {
      PanelEventosCampania panel = cm.UIEvetos != null ? cm.UIEvetos.GetComponentInChildren<PanelEventosCampania>(false) : null;
      if (panel == null)
      {
        foreach (PanelEventosCampania p in FindObjectsByType<PanelEventosCampania>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
          if (p != null && p.isActiveAndEnabled)
          {
            return p;
          }
        }
      }

      return panel != null && panel.isActiveAndEnabled ? panel : null;
    }

    static BotonEventoCampania BotonContinuar(PanelEventosCampania panel)
    {
      List<BotonEventoCampania> botones = EstudioReflexion.Leer<List<BotonEventoCampania>>(panel, "botones");
      if (botones == null)
      {
        return null;
      }

      for (int i = botones.Count - 1; i >= 0; i--)
      {
        BotonEventoCampania b = botones[i];
        if (b != null && b.gameObject.name == "Continuar" && b.isActiveAndEnabled && b.IsInteractable())
        {
          return b;
        }
      }

      return null;
    }

    static bool BotonUsable(GameObject go)
    {
      if (go == null || !go.activeInHierarchy)
      {
        return false;
      }

      Button b = go.GetComponent<Button>();
      return b != null && b.interactable;
    }

    void EjecutarPasos(CampaignManager cm, EstudioDirector d)
    {
      float ahora = Time.realtimeSinceStartup;
      if (ahora < esperarHasta)
      {
        Estado = "Esperando " + (esperarHasta - ahora).ToString("0.0") + " s";
        return;
      }

      if (ahora - quietoDesde < SegundosEntreViajes)
      {
        return;
      }

      if (pasos.Count == 0)
      {
        if (Piloto)
        {
          Nodo destino = ElegirDestino("auto", 0);
          if (destino != null && ViajarA(destino, 0, 0, OpcionEventos))
          {
            Estado = "Viaje automático";
            trabadoDesde = -1f;
          }
          else
          {
            Trabado(cm, d, "No hay a dónde viajar");
          }
        }
        else if (tuvoPasos && !pasosTerminados)
        {
          pasosTerminados = true;
          Estado = "Pasos terminados";
          if (escena != null && escena.grabacion.grabar)
          {
            d.TerminarCampania("Pasos de viaje terminados.");
          }
        }

        return;
      }

      EstudioPasoViaje p = pasos[0];
      string accion = (p.accion ?? "viajar").Trim().ToLowerInvariant();
      bool hecho = true;
      switch (accion)
      {
        case "viajar":
        {
          Nodo destino = ElegirDestino(p.destino, p.tipoNodo);
          hecho = destino != null && ViajarA(destino, p.tipoNodo, p.evento, p.opcion);
          if (!hecho)
          {
            fallosPaso++;
            Trabado(cm, d, destino == null ? "Destino no encontrado: " + p.destino : "La caravana no puede salir todavía");
            if (fallosPaso < 4)
            {
              quietoDesde = ahora; // reintenta en un rato
              return;
            }

            Debug.LogWarning("[Estudio] Se salta el paso de viaje a " + p.destino + ".");
            hecho = true;
          }

          break;
        }
        case "evento":
          if (p.evento > 0)
          {
            opcionPendiente = p.opcion ?? "";
            cm.EmpezarEvento(p.evento);
          }

          break;
        case "clima":
          AplicarClima(Mathf.Clamp(Mathf.RoundToInt(p.valor), 1, EstudioCatalogo.ClimaMaximo));
          break;
        case "hora":
          FijarHora(p.valor);
          break;
        case "esperar":
          esperarHasta = ahora + Mathf.Max(0f, p.valor);
          break;
        default:
          Debug.LogWarning("[Estudio] Paso de viaje desconocido: " + p.accion);
          break;
      }

      if (hecho)
      {
        pasos.RemoveAt(0);
        fallosPaso = 0;
        trabadoDesde = -1f;
        quietoDesde = ahora;
        Estado = pasos.Count > 0 ? pasos.Count + " pasos pendientes" : "Último paso en curso";
      }
    }

    /// <summary>Si una pantalla del juego frena el viaje mucho tiempo, se intenta cerrarla.</summary>
    void Trabado(CampaignManager cm, EstudioDirector d, string motivo)
    {
      Estado = motivo;
      float ahora = Time.realtimeSinceStartup;
      if (trabadoDesde < 0f)
      {
        trabadoDesde = ahora;
        return;
      }

      if (ahora - trabadoDesde < 10f)
      {
        return;
      }

      trabadoDesde = ahora;
      Debug.LogWarning("[Estudio] Viaje trabado (" + motivo + "): se intentan cerrar las pantallas del nodo.");
      try { cm.cerrarPuestoComercial(); } catch (Exception) { }
      try { cm.abandonarsantuario(); } catch (Exception) { }
      if (d.Automatico && Piloto && pasos.Count == 0 && Vecinos().Count == 0)
      {
        d.TerminarCampania("La caravana no tiene más caminos.");
      }
    }
  }
}
#endif
