#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EstudioBatalla
{
  public enum FaseEstudio
  {
    Esperando,
    Montaje,
    Cargando,
    Batalla,
    Campania,
    Terminada
  }

  /// <summary>
  /// Orquesta el Estudio: arranca una campaña descartable, arma la batalla pedida, la sigue y la reinicia.
  /// Vive en un objeto DontDestroyOnLoad creado solo cuando el Estudio está activo.
  /// </summary>
  public class EstudioDirector : MonoBehaviour
  {
    public const string RutaEscenaCampania = "Assets/Scenes/ES-Campaña.unity";

    public static EstudioDirector Instancia { get; private set; }

    public FaseEstudio Fase { get; private set; } = FaseEstudio.Esperando;
    public EstudioEscena Escena { get; private set; } = EstudioEscena.Ejemplo();
    public string RutaEscena { get; private set; } = "";
    public bool Automatico { get; private set; }
    public int ResultadoUltimo { get; private set; } = -1;
    public string Mensaje { get; set; } = "";

    bool lanzarAlCargar;
    bool finProcesado;
    bool cargaPedida;
    bool preparando;
    float inicioBatallaRealtime;
    readonly List<Unidad> heroesUnidades = new List<Unidad>();

    public IReadOnlyList<Unidad> Heroes => heroesUnidades;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Inicializar()
    {
      ModoEstudio.Activo = false;
      Instancia = null;

      bool activar = false;
      bool auto = false;
      bool grabar = false;
      bool salir = false;
      string ruta = null;

#if UNITY_EDITOR
      try
      {
        string pendiente = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "EstudioBatalla", "pendiente.txt"));
        if (File.Exists(pendiente))
        {
          activar = true;
          foreach (string linea in File.ReadAllLines(pendiente))
          {
            int i = linea.IndexOf('=');
            if (i <= 0)
            {
              continue;
            }

            string clave = linea.Substring(0, i).Trim();
            string valor = linea.Substring(i + 1).Trim();
            if (clave == "escena") ruta = valor;
            else if (clave == "auto") auto = valor == "1";
            else if (clave == "grabar") grabar = valor == "1";
          }

          File.Delete(pendiente);
        }
      }
      catch (Exception ex)
      {
        Debug.LogWarning("[Estudio] No se pudo leer el pedido del editor: " + ex.Message);
      }
#endif

      string[] args = Environment.GetCommandLineArgs();
      for (int i = 0; i < args.Length; i++)
      {
        string a = args[i].ToLowerInvariant();
        if (a == "-estudio")
        {
          activar = true;
          if (i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal))
          {
            ruta = args[i + 1];
          }
        }
        else if (a == "-estudio-auto") auto = true;
        else if (a == "-estudio-grabar") grabar = true;
        else if (a == "-estudio-salir") salir = true;
      }

      if (!activar)
      {
        return;
      }

      ModoEstudio.Activo = true;
      GameObject go = new GameObject("[Estudio de Batalla]");
      DontDestroyOnLoad(go);
      EstudioDirector director = go.AddComponent<EstudioDirector>();
      go.AddComponent<EstudioGrabador>();
      go.AddComponent<EstudioTiempo>();
      go.AddComponent<EstudioHud>();
      go.AddComponent<EstudioCamara>();
      go.AddComponent<EstudioAutopiloto>();
      go.AddComponent<EstudioCampania>();
      go.AddComponent<EstudioPanel>();

      if (!string.IsNullOrEmpty(ruta))
      {
        EstudioEscena escena = EstudioArchivos.Cargar(ruta);
        if (escena != null)
        {
          director.Escena = escena;
          director.RutaEscena = ruta;
        }
        else
        {
          director.Mensaje = "No se pudo leer " + ruta;
        }
      }

      if (grabar)
      {
        director.Escena.grabacion.grabar = true;
      }

      if (salir)
      {
        director.Escena.grabacion.salirAlTerminar = true;
      }

      director.Automatico = auto;
      director.lanzarAlCargar = auto;
      if (auto && director.Escena.EsCampania)
      {
        // La campaña se genera directamente en la zona pedida (la escena abierta en el editor también).
        PrePartidaManager.EstablecerZonaInicialPendiente(Mathf.Clamp(director.Escena.zona, 1, 3));
      }
      Debug.Log("[Estudio] Modo Estudio activo" + (auto ? " (automático)" : "") + (ruta != null ? ": " + ruta : ""));
    }

    void Awake()
    {
      Instancia = this;
      Application.runInBackground = true;
      SceneManager.sceneLoaded += AlCargarEscena;
      Habilidad.OnUsarHabilidad += AlUsarHabilidad;
    }

    static void AlUsarHabilidad(object emisor, EventArgs e)
    {
      EstudioMarcadores.RegistrarHabilidad(emisor as Habilidad);
    }

    void OnDestroy()
    {
      SceneManager.sceneLoaded -= AlCargarEscena;
      Habilidad.OnUsarHabilidad -= AlUsarHabilidad;
      if (Instancia == this)
      {
        Instancia = null;
        ModoEstudio.Activo = false;
      }
    }

    void Start()
    {
      StartCoroutine(VerificarInicio());
    }

    // Si ninguna carga de escena disparó la preparación (caso del editor con la campaña ya abierta), se hace acá.
    IEnumerator VerificarInicio()
    {
      yield return null;
      if (preparando || cargaPedida)
      {
        yield break;
      }

      if (CampaignManager.Instance != null)
      {
        StartCoroutine(PrepararCampania());
      }
      else
      {
        CargarEscenaCampania();
      }
    }

    static bool EsEscenaCampania(Scene escena)
    {
      return escena.path == RutaEscenaCampania || escena.name.StartsWith("ES-Camp", StringComparison.Ordinal);
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
      if (EsEscenaCampania(escena))
      {
        cargaPedida = false;
        StartCoroutine(PrepararCampania());
      }
      else if (modo == LoadSceneMode.Single && !cargaPedida)
      {
        // El build arranca en el menú principal: el Estudio salta directo a la campaña.
        CargarEscenaCampania();
      }
    }

    void CargarEscenaCampania()
    {
      if (cargaPedida)
      {
        return;
      }

      cargaPedida = true;
      if (lanzarAlCargar && Escena != null && Escena.EsCampania)
      {
        PrePartidaManager.EstablecerZonaInicialPendiente(Mathf.Clamp(Escena.zona, 1, 3));
      }

      int indice = SceneUtility.GetBuildIndexByScenePath(RutaEscenaCampania);
      Fase = FaseEstudio.Esperando;
      if (indice >= 0)
      {
        SceneManager.LoadScene(indice);
      }
      else
      {
        SceneManager.LoadScene("ES-Campaña");
      }
    }

    IEnumerator PrepararCampania()
    {
      if (preparando)
      {
        yield break;
      }

      preparando = true;
      try
      {
        yield return PrepararCampaniaInterno();
      }
      finally
      {
        preparando = false;
      }
    }

    IEnumerator PrepararCampaniaInterno()
    {
      Fase = FaseEstudio.Esperando;
      finProcesado = false;
      heroesUnidades.Clear();
      EstudioCampania.Instancia?.Detener();
      EstudioMarcadores.Reiniciar();
      EstudioTiempo.Instancia?.Restablecer();
      EstudioHud.Instancia?.Restaurar();

      CampaignManager cm = null;
      float limite = Time.realtimeSinceStartup + 30f;
      while ((cm = CampaignManager.Instance) == null && Time.realtimeSinceStartup < limite)
      {
        yield return null;
      }

      if (cm == null)
      {
        Mensaje = "No apareció el CampaignManager.";
        yield break;
      }

      // Nada de cinemática de inicio ni tutorial.
      if (cm.scTutorialManager != null)
      {
        cm.scTutorialManager.tutorialActivo = false;
      }

      cm.FinalizarIntroCampania();
      yield return null;
      yield return null;
      yield return new WaitForSecondsRealtime(1.2f);
      cm.FinalizarIntroCampania();
      cm.TerminarLore();
      LiberarPantalla();
      EstudioCatalogo.Invalidar();
      _ = EstudioCatalogo.Enemigos.Count;

      if (lanzarAlCargar)
      {
        lanzarAlCargar = false;
        if (Escena.EsCampania)
        {
          StartCoroutine(IniciarCampania(Escena));
        }
        else
        {
          Lanzar(Escena);
        }
      }
      else
      {
        Fase = FaseEstudio.Montaje;
      }
    }

    public void CambiarEscena(EstudioEscena escena, string ruta)
    {
      if (escena == null)
      {
        return;
      }

      Escena = escena;
      RutaEscena = ruta ?? "";
    }

    /// <summary>Recarga la campaña y vuelve a armar la misma batalla desde cero.</summary>
    public void Repetir()
    {
      if (EstudioGrabador.Instancia != null && EstudioGrabador.Instancia.Grabando)
      {
        EstudioGrabador.Instancia.Detener();
      }

      lanzarAlCargar = true;
      Fase = FaseEstudio.Cargando;
      Time.timeScale = 1f;
      CargarEscenaCampania();
    }

    /// <summary>Vuelve al panel de montaje con una campaña limpia.</summary>
    public void VolverAlMontaje()
    {
      if (EstudioGrabador.Instancia != null && EstudioGrabador.Instancia.Grabando)
      {
        EstudioGrabador.Instancia.Detener();
      }

      lanzarAlCargar = false;
      Fase = FaseEstudio.Cargando;
      Time.timeScale = 1f;
      CargarEscenaCampania();
    }

    public void Lanzar(EstudioEscena escena)
    {
      if (escena != null && escena.EsCampania)
      {
        // Cada situación de campaña arranca de una campaña nueva, generada en la zona pedida.
        Escena = escena;
        Repetir();
        return;
      }

      if (Fase == FaseEstudio.Cargando || Fase == FaseEstudio.Batalla)
      {
        // Una batalla ya armada no se pisa: se recarga la campaña y se lanza limpia.
        Escena = escena ?? Escena;
        Repetir();
        return;
      }

      StartCoroutine(LanzarRutina(escena ?? Escena));
    }

    IEnumerator LanzarRutina(EstudioEscena escena)
    {
      CampaignManager cm = CampaignManager.Instance;
      AdministradorEscenas adm = cm != null ? cm.scAdministradorEscenas : null;
      if (cm == null || adm == null)
      {
        Mensaje = "La campaña no está lista.";
        yield break;
      }

      Escena = escena;
      Fase = FaseEstudio.Cargando;
      finProcesado = false;
      ResultadoUltimo = -1;
      Mensaje = "Armando batalla...";

      if (escena.semilla != 0)
      {
        UnityEngine.Random.InitState(escena.semilla);
      }

      EstudioDados.Configurar(escena);

      int zona = Mathf.Clamp(escena.zona, 1, 3);
      if (cm.scAtributosZona != null && cm.scAtributosZona.ID != zona)
      {
        cm.scAtributosZona.GenerarZona(zona);
        yield return null;
      }

      cm.intTipoClima = Mathf.Clamp(escena.clima, 1, EstudioCatalogo.ClimaMaximo);
      cm.milicia?.LimpiarFormacion();

      List<Personaje> personajes = new List<Personaje>();
      foreach (EstudioHeroe h in escena.heroes)
      {
        if (personajes.Count >= 4)
        {
          break;
        }

        Personaje p = EstudioSpawner.CrearPersonaje(h);
        if (p != null)
        {
          personajes.Add(p);
        }
      }

      adm.Personaje1 = personajes.Count > 0 ? personajes[0] : null;
      adm.Personaje2 = personajes.Count > 1 ? personajes[1] : null;
      adm.Personaje3 = personajes.Count > 2 ? personajes[2] : null;
      adm.Personaje4 = personajes.Count > 3 ? personajes[3] : null;

      EncounterDefinition def = new EncounterDefinition
      {
        zoneType = escena.subterraneo ? EncounterZoneType.Subterraneo : ZonaEncuentro(zona),
        battleType = escena.subterraneo ? BattleEncounterType.Subterraneo : BattleEncounterType.Normal,
        factionId = "estudio",
        factionName = escena.titulo,
        fase = 1,
        reinforcementDelay = Mathf.Max(1, escena.rondasRefuerzo)
      };

      foreach (EstudioEnemigo e in escena.enemigos)
      {
        EntradaEnemigo entrada = EstudioCatalogo.BuscarEnemigo(e.prefab);
        if (entrada == null)
        {
          Debug.LogWarning("[Estudio] Enemigo desconocido: " + e.prefab);
          continue;
        }

        def.units.Add(new EncounterUnitSlot { prefab = entrada.prefab, tierCost = entrada.tier, spawnAsReinforcement = e.refuerzo });
      }

      yield return null;
      EstudioMarcadores.Reiniciar();
      bool grabarDesdeInicio = escena.grabacion.grabar && !escena.grabacion.empezarEnPrimerTurno;
      if (grabarDesdeInicio)
      {
        EmpezarGrabacion();
      }

      adm.CargarBatalla(0, Mathf.Clamp(escena.emboscada, 0, 3), def, false, null);
      StartCoroutine(SeguirCarga(escena, adm));
    }

    IEnumerator IniciarCampania(EstudioEscena escena)
    {
      EstudioCampania campania = EstudioCampania.Instancia;
      if (campania == null)
      {
        Mensaje = "Falta el componente de campaña.";
        Fase = FaseEstudio.Montaje;
        yield break;
      }

      Escena = escena;
      Fase = FaseEstudio.Cargando;
      finProcesado = false;
      ResultadoUltimo = -1;
      Mensaje = "Preparando la caravana...";
      EstudioDados.Configurar(escena);
      yield return campania.Preparar(escena);
      LiberarPantalla();
      EstudioMarcadores.Reiniciar();
      Fase = FaseEstudio.Campania;
      inicioBatallaRealtime = Time.realtimeSinceStartup;
      Mensaje = "";
      EstudioTiempo.Instancia?.Fijar(escena.velocidad);
      EstudioAutopiloto.Instancia?.Configurar(escena);
      EstudioDiagnostico.ListarCoberturas("inicio de campaña");

      if (escena.grabacion.grabar)
      {
        EstudioHud.Instancia?.Aplicar(escena.grabacion.ocultarHud);
        EstudioPanel.Instancia?.Ocultar();
        EmpezarGrabacion();
      }
      else
      {
        EstudioPanel.Instancia?.Ocultar();
      }
    }

    /// <summary>Cierra una situación de campaña (tiempo máximo, pasos terminados o sin caminos).</summary>
    public void TerminarCampania(string motivo)
    {
      if (Fase != FaseEstudio.Campania)
      {
        return;
      }

      Mensaje = motivo ?? "";
      FinalizarSesion(-1);
    }

    /// <summary>Después de terminar, vuelve a dejar la caravana en manos del Estudio.</summary>
    public void ReanudarCampania()
    {
      if (Fase == FaseEstudio.Terminada && Escena != null && Escena.EsCampania)
      {
        finProcesado = false;
        Fase = FaseEstudio.Campania;
      }
    }

    static EncounterZoneType ZonaEncuentro(int zona)
    {
      switch (zona)
      {
        case 2: return EncounterZoneType.PasoVientoHelado;
        case 3: return EncounterZoneType.Nedukazal;
        default: return EncounterZoneType.BosqueAngustiante;
      }
    }

    IEnumerator SeguirCarga(EstudioEscena escena, AdministradorEscenas adm)
    {
      float limite = Time.realtimeSinceStartup + 40f;
      BattleManager bm = null;
      while (Time.realtimeSinceStartup < limite)
      {
        bm = BattleManager.Instance;
        if (bm != null && adm.escenaActual == 1 && (bm.IntroBatallaActiva || (bm.RondaNro >= 1 && bm.unidadActiva != null)))
        {
          break;
        }

        yield return null;
      }

      if (bm == null)
      {
        Mensaje = "La batalla no arrancó.";
        Fase = FaseEstudio.Montaje;
        yield break;
      }

      heroesUnidades.Clear();
      foreach (Unidad u in new[] { adm.unidadPers1, adm.unidadPers2, adm.unidadPers3, adm.unidadPers4 })
      {
        if (u != null)
        {
          heroesUnidades.Add(u);
        }
      }

      Acomodar(escena, adm, bm);

      if (escena.saltarIntro && escena.emboscada != 2)
      {
        while (bm.IntroBatallaActiva)
        {
          EstudioReflexion.Escribir(bm.ControladorIntroBatalla, "saltoSolicitado", true);
          yield return null;
        }
      }

      limite = Time.realtimeSinceStartup + 120f;
      while ((bm.IntroBatallaActiva || bm.unidadActiva == null) && Time.realtimeSinceStartup < limite)
      {
        yield return null;
      }

      LiberarPantalla();
      Fase = FaseEstudio.Batalla;
      inicioBatallaRealtime = Time.realtimeSinceStartup;
      EstudioDiagnostico.ListarCoberturas("inicio de batalla");
      Mensaje = "";
      EstudioTiempo.Instancia?.Fijar(escena.velocidad);
      EstudioAutopiloto.Instancia?.Configurar(escena);
      EstudioMarcadores.Registrar("ronda", null, null, "1");

      if (escena.grabacion.grabar)
      {
        EstudioHud.Instancia?.Aplicar(escena.grabacion.ocultarHud);
        EstudioPanel.Instancia?.Ocultar();
        if (EstudioGrabador.Instancia != null && !EstudioGrabador.Instancia.Grabando)
        {
          EmpezarGrabacion();
        }
      }

      StartCoroutine(Vigilar(escena, bm));
    }

    void Acomodar(EstudioEscena escena, AdministradorEscenas adm, BattleManager bm)
    {
      if (escena.quitarObstaculos && escena.emboscada != 3)
      {
        EstudioSpawner.QuitarObstaculos();
      }

      EstudioSpawner.RestablecerSeleccionFondo();
      if (escena.fondo >= 0)
      {
        EstudioSpawner.AplicarFondo(escena.fondo);
      }

      if (!escena.recargasIniciales)
      {
        // Sin sorteo de recargas al empezar: InicializarRecargasDeUnidad no hace nada si no hay generador.
        EstudioReflexion.Escribir(bm, "azarRecargasIniciales", null);
      }

      // Héroes en el orden del montaje (Personaje1..4).
      for (int i = 0; i < escena.heroes.Count && i < heroesUnidades.Count; i++)
      {
        EstudioHeroe h = escena.heroes[i];
        Unidad u = heroesUnidades[i];
        if (h.fila > 0)
        {
          EstudioSpawner.Mover(u, bm.ladoB, Mathf.Clamp(h.columna, 1, 3), h.fila);
        }

        EstudioSpawner.FijarVida(u, h.vida);
        if (h.actuaPrimero)
        {
          u.mod_iniciativa += 100f; // la iniciativa de la primera ronda se tira después de esto
        }
      }

      // Enemigos iniciales: se emparejan por nombre de prefab en el orden del montaje.
      HashSet<Unidad> usados = new HashSet<Unidad>();
      foreach (EstudioEnemigo e in escena.enemigos)
      {
        if (e.refuerzo)
        {
          continue;
        }

        Unidad u = null;
        foreach (Unidad candidato in bm.ladoA.unidadesLado)
        {
          if (candidato != null && !usados.Contains(candidato)
            && candidato.gameObject.name.StartsWith(e.prefab, StringComparison.OrdinalIgnoreCase))
          {
            u = candidato;
            break;
          }
        }

        if (u == null)
        {
          continue;
        }

        usados.Add(u);
        if (e.fila > 0 || e.columna > 0)
        {
          int col = e.columna > 0 ? e.columna : (u.CasillaPosicion != null ? u.CasillaPosicion.posX : 2);
          int fila = e.fila > 0 ? e.fila : (u.CasillaPosicion != null ? u.CasillaPosicion.posY : 3);
          EstudioSpawner.Mover(u, bm.ladoA, col, fila);
        }

        EstudioSpawner.FijarVida(u, e.vida);
      }

      foreach (EstudioMiliciano m in escena.milicianos)
      {
        EstudioSpawner.SpawnMiliciano(m.tipo, m.columna, m.fila, false);
      }

      bm.ladoA.ActualizarListaDeUnidadesEnLado();
      bm.ladoB.ActualizarListaDeUnidadesEnLado();
      bm.ActualizarCasillasMelee();
    }

    IEnumerator Vigilar(EstudioEscena escena, BattleManager bm)
    {
      int rondaAnterior = bm.RondaNro;
      Unidad activaAnterior = null;
      HashSet<Unidad> caidos = new HashSet<Unidad>();
      while (Fase == FaseEstudio.Batalla && bm != null)
      {
        if (bm.RondaNro != rondaAnterior)
        {
          rondaAnterior = bm.RondaNro;
          EstudioMarcadores.Registrar("ronda", null, null, rondaAnterior.ToString());
        }

        if (bm.unidadActiva != activaAnterior)
        {
          activaAnterior = bm.unidadActiva;
          if (activaAnterior != null)
          {
            EstudioMarcadores.Registrar("turno", activaAnterior, null);
          }
        }

        foreach (Unidad u in bm.lUnidadesTotal)
        {
          if (u != null && u.HP_actual <= 0f && caidos.Add(u))
          {
            EstudioMarcadores.Registrar("caido", u, null);
          }
        }

        EstudioGrabador g = EstudioGrabador.Instancia;
        if (g != null && g.Grabando && escena.grabacion.segundosMax > 0f && g.SegundosGrabados >= escena.grabacion.segundosMax)
        {
          Mensaje = "Se alcanzó el tiempo máximo de grabación.";
          FinalizarSesion(-1);
          yield break;
        }

        yield return null;
      }
    }

    public void EmpezarGrabacion()
    {
      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g == null || g.Grabando || g.Procesando)
      {
        return;
      }

      g.Empezar(Escena != null ? Escena.titulo : "estudio", Escena != null ? Escena.grabacion : new EstudioGrabacion());
    }

    public void DetenerGrabacion()
    {
      EstudioGrabador.Instancia?.Detener();
    }

    /// <summary>Lo llama ModoEstudio en lugar de AdministradorEscenas.FinDeBatalla.</summary>
    public void AlTerminarBatalla(int resultado)
    {
      if (finProcesado)
      {
        return;
      }

      EstudioMarcadores.Registrar(resultado == 1 ? "victoria" : "derrota", null, null, "", 2);
      FinalizarSesion(resultado);
    }

    void FinalizarSesion(int resultado)
    {
      if (finProcesado)
      {
        return;
      }

      finProcesado = true;
      ResultadoUltimo = resultado;
      Fase = FaseEstudio.Terminada;
      EstudioAutopiloto.Instancia?.Detener();
      StartCoroutine(FinalizarRutina());
    }

    IEnumerator FinalizarRutina()
    {
      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g != null && g.Grabando)
      {
        float extra = Escena != null ? Mathf.Max(0f, Escena.grabacion.segundosExtraAlFinal) : 2f;
        yield return new WaitForSecondsRealtime(extra);
        g.Detener();
      }

      BattleManager bm = BattleManager.Instance;
      if (bm != null && (Escena == null || !Escena.EsCampania))
      {
        bm.bOcupado = true;
      }

      Mensaje = ResultadoUltimo == 1 ? "Victoria." : ResultadoUltimo == 0 ? "Derrota."
        : string.IsNullOrEmpty(Mensaje) ? "Sesión terminada." : Mensaje;
      EstudioHud.Instancia?.Restaurar();

      if (Escena != null && Escena.grabacion.salirAlTerminar)
      {
        while (g != null && (g.Grabando || g.Procesando))
        {
          yield return null;
        }

        yield return new WaitForSecondsRealtime(0.5f);
        Salir();
      }
      else
      {
        EstudioPanel.Instancia?.Mostrar();
      }
    }

    /// <summary>
    /// Sin la intro de campaña nadie suelta el fundido negro ni el texto "Cargando": se liberan a mano.
    /// </summary>
    static void LiberarPantalla()
    {
      CampaignManager cm = CampaignManager.Instance;
      AdministradorEscenas adm = cm != null ? cm.scAdministradorEscenas : null;
      if (adm != null && adm.fader != null)
      {
        adm.SetFaderHold(false);
        adm.fader.alpha = 0f;
        adm.fader.blocksRaycasts = false;
        adm.fader.interactable = false;
      }

      foreach (TMPro.TextMeshProUGUI t in FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      {
        if (t != null && t.gameObject.name == "Cargando")
        {
          t.gameObject.SetActive(false);
        }
      }
    }

    public float SegundosDeBatalla => Fase == FaseEstudio.Batalla ? Time.realtimeSinceStartup - inicioBatallaRealtime : 0f;

    public static void Salir()
    {
#if UNITY_EDITOR
      UnityEditor.EditorApplication.ExitPlaymode();
#else
      Application.Quit();
#endif
    }
  }
}
#endif
