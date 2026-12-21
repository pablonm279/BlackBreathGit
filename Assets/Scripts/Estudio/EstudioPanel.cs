#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Interfaz del Estudio (IMGUI, no toca la UI del juego). F8 la muestra y oculta. F7 graba.
  /// Mayúsculas+F7 marca un momento. Pausa congela el tiempo.
  /// </summary>
  public partial class EstudioPanel : MonoBehaviour
  {
    public static EstudioPanel Instancia { get; private set; }

    public const KeyCode TeclaPanel = KeyCode.F8;
    public const KeyCode TeclaGrabar = KeyCode.F7;

    bool visible = true;
    float escala = 1f;
    Rect rectPanel;
    bool punteroDentro;

    GUIStyle estTitulo, estNormal, estChico, estBoton, estBotonChico, estCaja, estCampo, estToggle, estAviso;
    Texture2D texFondo, texOscuro;
    int tamFuenteCache = -1;

    // Montaje
    int pestana;
    Vector2 scroll, scrollCatalogo, scrollLista;
    string busqueda = "";
    string nombreGuardar = "";

    // En vivo
    int pestanaVivo;
    Vector2 scrollVivo, scrollUnidades, scrollSpawn;
    Unidad seleccionada;
    int modoSpawn;           // 0 enemigo, 1 héroe, 2 miliciano
    EntradaEnemigo spawnEnemigo;
    EstudioHeroe spawnHeroe = new EstudioHeroe { clase = 6, nivel = 6 };
    int spawnMiliciano = 1;
    bool modoMover;

    static readonly string[] PestanasMontaje = { "Escenario", "Héroes", "Enemigos", "Milicia", "Control", "Grabación", "Escenas" };
    static readonly string[] PestanasVivo = { "General", "Unidades", "Aparecer", "Cámara" };
    static readonly string[] Hud = { "Todo", "Sin paneles", "Nada" };
    static readonly string[] Filas = { "Azar", "1", "2", "3", "4", "5" };
    static readonly string[] Columnas = { "1 atrás", "2", "3 frente" };
    static readonly string[] ColumnasConJuego = { "Juego", "1 atrás", "2", "3 frente" };
    static readonly string[] TiposMilicia = { "Lancero", "Ballestero" };

    void Awake()
    {
      Instancia = this;
    }

    void OnDestroy()
    {
      EstudioBloqueoEntrada.Fijar(false);
    }

    public void Mostrar() => visible = true;

    public void Ocultar()
    {
      visible = false;
      EstudioBloqueoEntrada.Fijar(false);
    }

    void Update()
    {
      if (Input.GetKeyDown(TeclaPanel))
      {
        visible = !visible;
      }

      if (Input.GetKeyDown(TeclaGrabar))
      {
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
          EstudioMarcadores.Registrar("manual", BattleManager.Instance != null ? BattleManager.Instance.unidadActiva : null, null, "", 3);
        }
        else
        {
          AlternarGrabacion();
        }
      }

      if (Input.GetKeyDown(KeyCode.Pause))
      {
        EstudioTiempo.Instancia?.AlternarPausa();
      }

      EstudioDirector d = EstudioDirector.Instancia;
      bool bloquear = visible && punteroDentro && d != null && (d.Fase == FaseEstudio.Batalla || d.Fase == FaseEstudio.Campania);
      EstudioBloqueoEntrada.Fijar(bloquear);
    }

    static void AlternarGrabacion()
    {
      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g == null)
      {
        return;
      }

      if (g.Grabando)
      {
        g.Detener();
      }
      else
      {
        EstudioDirector.Instancia?.EmpezarGrabacion();
      }
    }

    // ------------------------------------------------------------------ estilos

    void PrepararEstilos()
    {
      int fuente = 15;
      if (tamFuenteCache == fuente && estNormal != null)
      {
        return;
      }

      tamFuenteCache = fuente;
      texFondo = Color1(new Color(0.07f, 0.065f, 0.06f, 0.94f));
      texOscuro = Color1(new Color(0f, 0f, 0f, 0.72f));
      estCaja = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
      estCaja.normal.background = texFondo;
      estTitulo = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, wordWrap = true };
      estTitulo.normal.textColor = new Color(0.93f, 0.78f, 0.5f);
      estNormal = new GUIStyle(GUI.skin.label) { fontSize = fuente, wordWrap = true };
      estNormal.normal.textColor = new Color(0.92f, 0.9f, 0.86f);
      estChico = new GUIStyle(estNormal) { fontSize = fuente - 3 };
      estChico.normal.textColor = new Color(0.75f, 0.72f, 0.66f);
      estAviso = new GUIStyle(estNormal);
      estAviso.normal.textColor = new Color(1f, 0.65f, 0.4f);
      estBoton = new GUIStyle(GUI.skin.button) { fontSize = fuente, padding = new RectOffset(8, 8, 5, 5) };
      estBotonChico = new GUIStyle(GUI.skin.button) { fontSize = fuente - 2, padding = new RectOffset(4, 4, 2, 2) };
      estCampo = new GUIStyle(GUI.skin.textField) { fontSize = fuente };
      estToggle = new GUIStyle(GUI.skin.toggle) { fontSize = fuente };
      estToggle.normal.textColor = estNormal.normal.textColor;
      estToggle.onNormal.textColor = new Color(0.95f, 0.82f, 0.55f);
    }

    static Texture2D Color1(Color c)
    {
      Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
      t.SetPixel(0, 0, c);
      t.Apply();
      t.hideFlags = HideFlags.HideAndDontSave;
      return t;
    }

    // ------------------------------------------------------------------ OnGUI

    void OnGUI()
    {
      EstudioDirector d = EstudioDirector.Instancia;
      if (d == null)
      {
        return;
      }

      PrepararEstilos();
      escala = Mathf.Max(0.6f, Screen.height / 1080f);
      GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(escala, escala, 1f));
      float ancho = Screen.width / escala;
      float alto = Screen.height / escala;

      DibujarIndicadorGrabacion(ancho);

      if (!visible)
      {
        punteroDentro = false;
        if ((d.Fase != FaseEstudio.Batalla && d.Fase != FaseEstudio.Campania) || EstudioGrabador.Instancia == null || !EstudioGrabador.Instancia.Grabando)
        {
          GUI.Label(new Rect(10, alto - 28, 420, 24), "Estudio de Batalla · F8 panel · F7 grabar", estChico);
        }

        return;
      }

      switch (d.Fase)
      {
        case FaseEstudio.Esperando:
        case FaseEstudio.Cargando:
          rectPanel = new Rect(ancho / 2 - 220, alto / 2 - 50, 440, 100);
          GUILayout.BeginArea(rectPanel, estCaja);
          GUILayout.Label("Estudio de Batalla", estTitulo);
          GUILayout.Label(string.IsNullOrEmpty(d.Mensaje) ? "Preparando..." : d.Mensaje, estNormal);
          GUILayout.EndArea();
          break;
        case FaseEstudio.Montaje:
          GUI.DrawTexture(new Rect(0, 0, ancho, alto), texOscuro);
          rectPanel = new Rect(Mathf.Max(10, ancho / 2 - 560), 20, Mathf.Min(1120, ancho - 20), alto - 40);
          GUILayout.BeginArea(rectPanel, estCaja);
          DibujarMontaje(d);
          GUILayout.EndArea();
          break;
        case FaseEstudio.Batalla:
          rectPanel = new Rect(ancho - 470, 10, 460, Mathf.Min(alto - 20, 1000));
          GUILayout.BeginArea(rectPanel, estCaja);
          DibujarVivo(d);
          GUILayout.EndArea();
          break;
        case FaseEstudio.Campania:
          rectPanel = new Rect(ancho - 490, 10, 480, Mathf.Min(alto - 20, 1000));
          GUILayout.BeginArea(rectPanel, estCaja);
          if (EstudioCampania.EnBatalla)
          {
            DibujarVivo(d); // una batalla de la campaña se controla igual que las del Estudio
          }
          else
          {
            DibujarCampaniaVivo(d);
          }

          GUILayout.EndArea();
          break;
        case FaseEstudio.Terminada:
          rectPanel = new Rect(ancho / 2 - 300, alto / 2 - 200, 600, 400);
          GUILayout.BeginArea(rectPanel, estCaja);
          DibujarFin(d);
          GUILayout.EndArea();
          break;
      }

      if (Event.current.type == EventType.Repaint)
      {
        punteroDentro = rectPanel.Contains(Event.current.mousePosition);
      }
    }

    void DibujarIndicadorGrabacion(float ancho)
    {
      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g == null)
      {
        return;
      }

      // Mientras se graba no se dibuja nada encima del juego salvo con el panel abierto.
      if (g.Procesando)
      {
        GUI.Label(new Rect(ancho - 520, 10, 510, 24), g.Estado, estChico);
      }
      else if (g.Grabando && visible)
      {
        GUI.Label(new Rect(10, 10, 300, 24), "● REC " + g.SegundosGrabados.ToString("0.0") + " s", estAviso);
      }
    }

    // ------------------------------------------------------------------ Montaje

    void DibujarMontaje(EstudioDirector d)
    {
      EstudioEscena e = d.Escena;
      GUILayout.BeginHorizontal();
      GUILayout.Label("Estudio de Batalla — montaje", estTitulo, GUILayout.Width(360));
      int modo = GUILayout.Toolbar(e.EsCampania ? 1 : 0, new[] { "Batalla", "Campaña" }, estBoton, GUILayout.Width(240), GUILayout.Height(36));
      if (modo != (e.EsCampania ? 1 : 0))
      {
        e.modo = modo == 1 ? "campania" : "batalla";
        pestana = 0;
      }

      GUILayout.FlexibleSpace();
      if (GUILayout.Button(e.EsCampania ? "▶ Lanzar campaña" : "▶ Lanzar batalla", estBoton, GUILayout.Width(200), GUILayout.Height(36)))
      {
        d.Lanzar(e);
      }

      if (GUILayout.Button("Salir", estBoton, GUILayout.Width(90), GUILayout.Height(36)))
      {
        EstudioDirector.Salir();
      }

      GUILayout.EndHorizontal();
      if (!string.IsNullOrEmpty(d.Mensaje))
      {
        GUILayout.Label(d.Mensaje, estAviso);
      }

      if (e.EsCampania)
      {
        DibujarMontajeCampania(d, e);
        return;
      }

      pestana = Mathf.Clamp(pestana, 0, PestanasMontaje.Length - 1);
      pestana = GUILayout.Toolbar(pestana, PestanasMontaje, estBoton, GUILayout.Height(32));
      GUILayout.Space(6);
      scroll = GUILayout.BeginScrollView(scroll);
      switch (pestana)
      {
        case 0: MontajeEscenario(e); break;
        case 1: MontajeHeroes(e); break;
        case 2: MontajeEnemigos(e); break;
        case 3: MontajeMilicia(e); break;
        case 4: MontajeControl(e); break;
        case 5: MontajeGrabacion(e); break;
        case 6: MontajeEscenas(d); break;
      }

      GUILayout.EndScrollView();
      GUILayout.Label(Resumen(e), estChico);
    }

    static string Resumen(EstudioEscena e)
    {
      return e.heroes.Count + " héroes · " + e.enemigos.Count + " enemigos · " + e.milicianos.Count + " milicianos · "
        + EstudioCatalogo.Zonas[Mathf.Clamp(e.zona, 0, 3)] + (e.subterraneo ? " (subterráneo)" : "") + " · "
        + EstudioCatalogo.NombreClima(e.clima) + (e.autopiloto ? " · autopiloto" : "") + (e.grabacion.grabar ? " · graba" : "");
    }

    void MontajeEscenario(EstudioEscena e)
    {
      Fila("Título", () => e.titulo = GUILayout.TextField(e.titulo ?? "", estCampo, GUILayout.Width(500)));
      Fila("Descripción", () => e.descripcion = GUILayout.TextField(e.descripcion ?? "", estCampo, GUILayout.Width(700)));
      Fila("Zona", () => e.zona = 1 + GUILayout.Toolbar(Mathf.Clamp(e.zona, 1, 3) - 1, new[] { "Bosque", "Paso", "Nedukazal" }, estBoton, GUILayout.Width(420)));
      Fila("", () => e.subterraneo = GUILayout.Toggle(e.subterraneo, " Combate subterráneo", estToggle));
      GUILayout.Label("Clima", estNormal);
      string[] climas = new string[EstudioCatalogo.ClimaMaximo];
      for (int i = 0; i < climas.Length; i++)
      {
        climas[i] = (i + 1) + ". " + EstudioCatalogo.NombreClima(i + 1);
      }

      e.clima = 1 + GUILayout.SelectionGrid(Mathf.Clamp(e.clima, 1, climas.Length) - 1, climas, 4, estBotonChico);
      GUILayout.Space(6);
      Fila("Inicio", () => e.emboscada = GUILayout.Toolbar(Mathf.Clamp(e.emboscada, 0, 3), EstudioCatalogo.Emboscadas, estBotonChico, GUILayout.Width(700)));
      bool fondoLamentos = e.zona == 1 && !e.subterraneo && e.fondo == EstudioSpawner.IndiceLamentosBosque;
      Fila("Fondo", () => e.fondo = Stepper(e.fondo, -1, 30, e.fondo < 0 ? "al azar" : fondoLamentos
        ? EstudioSpawner.NombreLamentos : "nº " + (e.fondo + 1), anchoTexto: fondoLamentos ? 220 : 90));
      Fila("", () => e.quitarObstaculos = GUILayout.Toggle(e.quitarObstaculos, " Quitar obstáculos al azar", estToggle));
      Fila("", () => e.saltarIntro = GUILayout.Toggle(e.saltarIntro, " Saltar la intro de batalla", estToggle));
      Fila("Semilla", () =>
      {
        string s = GUILayout.TextField(e.semilla.ToString(), estCampo, GUILayout.Width(140));
        if (int.TryParse(s, out int v)) e.semilla = v;
        GUILayout.Label("0 = al azar; otro número repite la misma batalla", estChico);
      });
      Fila("Refuerzos desde ronda", () => e.rondasRefuerzo = Stepper(e.rondasRefuerzo, 1, 10, e.rondasRefuerzo.ToString()));
      Fila("", () => e.recargasIniciales = GUILayout.Toggle(e.recargasIniciales, " Recargas iniciales al azar (como en el juego)", estToggle));
      Fila("Velocidad inicial", () =>
      {
        e.velocidad = GUILayout.HorizontalSlider(e.velocidad, 0.25f, 2f, GUILayout.Width(300));
        GUILayout.Label(e.velocidad.ToString("0.00") + "x", estNormal, GUILayout.Width(60));
      });
    }

    void MontajeHeroes(EstudioEscena e)
    {
      for (int i = 0; i < e.heroes.Count; i++)
      {
        EstudioHeroe h = e.heroes[i];
        GUILayout.BeginVertical(estCaja);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Héroe " + (i + 1) + " — " + EstudioCatalogo.NombreClase(h.clase), estTitulo);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Quitar", estBotonChico, GUILayout.Width(80)))
        {
          e.heroes.RemoveAt(i);
          GUILayout.EndHorizontal();
          GUILayout.EndVertical();
          break;
        }

        GUILayout.EndHorizontal();
        HeroeEditor(h);
        GUILayout.EndVertical();
      }

      if (e.heroes.Count < 4 && GUILayout.Button("+ Agregar héroe", estBoton, GUILayout.Width(220)))
      {
        e.heroes.Add(new EstudioHeroe { clase = 1 + e.heroes.Count % 7, nivel = 6, columna = 2 });
      }

      GUILayout.Label("Hasta 4 héroes desde el inicio; durante la batalla se pueden sumar más desde el panel en vivo.", estChico);
    }

    void HeroeEditor(EstudioHeroe h)
    {
      h.clase = 1 + GUILayout.Toolbar(Mathf.Clamp(h.clase, 1, 7) - 1, EstudioCatalogo.Clases.Skip(1).ToArray(), estBotonChico);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Nivel", estNormal, GUILayout.Width(50));
      h.nivel = Stepper(h.nivel, 1, 11, h.nivel.ToString());
      GUILayout.Space(20);
      GUILayout.Label("Apariencia", estNormal, GUILayout.Width(90));
      h.apariencia = Stepper(h.apariencia, -1, 9, h.apariencia < 0 ? "azar" : h.apariencia.ToString());
      GUILayout.Space(20);
      GUILayout.Label("Nombre", estNormal, GUILayout.Width(65));
      h.nombre = GUILayout.TextField(h.nombre ?? "", estCampo, GUILayout.Width(180));
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Columna", estNormal, GUILayout.Width(70));
      h.columna = 1 + GUILayout.Toolbar(Mathf.Clamp(h.columna, 1, 3) - 1, Columnas, estBotonChico, GUILayout.Width(260));
      GUILayout.Space(14);
      GUILayout.Label("Fila", estNormal, GUILayout.Width(40));
      h.fila = GUILayout.Toolbar(Mathf.Clamp(h.fila, 0, 5), Filas, estBotonChico, GUILayout.Width(300));
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Vida", estNormal, GUILayout.Width(50));
      h.vida = GUILayout.HorizontalSlider(h.vida <= 0f ? 1f : h.vida, 0.05f, 1f, GUILayout.Width(200));
      GUILayout.Label(Mathf.RoundToInt(h.vida * 100) + "%", estNormal, GUILayout.Width(50));
      h.sinCooldown = GUILayout.Toggle(h.sinCooldown, " Sin recarga", estToggle, GUILayout.Width(130));
      h.actuaPrimero = GUILayout.Toggle(h.actuaPrimero, " Actúa primero", estToggle, GUILayout.Width(140));
      h.todasLasHabilidades = GUILayout.Toggle(h.todasLasHabilidades, " Todas las habilidades", estToggle, GUILayout.Width(210));
      if (h.todasLasHabilidades)
      {
        GUILayout.Label("nivel", estChico, GUILayout.Width(40));
        h.nivelHabilidades = Stepper(h.nivelHabilidades, 1, 5, h.nivelHabilidades.ToString());
      }

      GUILayout.EndHorizontal();
      if (!h.todasLasHabilidades)
      {
        List<Type> tipos = EstudioCatalogo.HabilidadesDeClase(h.clase);
        GUILayout.Label("Habilidades (las no marcadas se quitan):", estChico);
        GUILayout.BeginHorizontal();
        int columnas = 0;
        for (int slot = 1; slot <= tipos.Count; slot++)
        {
          if (tipos[slot - 1] == null)
          {
            continue;
          }

          EstudioHabilidad existente = h.habilidades.FirstOrDefault(x => x.slot == slot);
          bool marcada = GUILayout.Toggle(existente != null, " " + EstudioCatalogo.NombreLegible(tipos[slot - 1]), estToggle, GUILayout.Width(260));
          if (marcada && existente == null) h.habilidades.Add(new EstudioHabilidad { slot = slot, nivel = 1 });
          if (!marcada && existente != null) h.habilidades.Remove(existente);
          if (++columnas % 3 == 0)
          {
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
          }
        }

        GUILayout.EndHorizontal();
      }
    }

    void MontajeEnemigos(EstudioEscena e)
    {
      GUILayout.BeginHorizontal();
      GUILayout.BeginVertical(GUILayout.Width(520));
      GUILayout.Label("Catálogo", estTitulo);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Buscar", estNormal, GUILayout.Width(60));
      busqueda = GUILayout.TextField(busqueda ?? "", estCampo, GUILayout.Width(300));
      GUILayout.EndHorizontal();
      scrollCatalogo = GUILayout.BeginScrollView(scrollCatalogo, GUILayout.Height(560));
      foreach (EntradaEnemigo en in FiltrarCatalogo())
      {
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("+", estBotonChico, GUILayout.Width(32)))
        {
          e.enemigos.Add(new EstudioEnemigo { prefab = en.nombre });
        }

        GUILayout.Label(en.visible + (en.grande ? " (grande)" : ""), estNormal, GUILayout.Width(230));
        GUILayout.Label(en.origen + " · T" + en.tier, estChico);
        GUILayout.EndHorizontal();
      }

      GUILayout.EndScrollView();
      GUILayout.EndVertical();

      GUILayout.BeginVertical();
      GUILayout.Label("En la batalla (" + e.enemigos.Count + ")", estTitulo);
      scrollLista = GUILayout.BeginScrollView(scrollLista, GUILayout.Height(600));
      for (int i = 0; i < e.enemigos.Count; i++)
      {
        EstudioEnemigo en = e.enemigos[i];
        EntradaEnemigo cat = EstudioCatalogo.BuscarEnemigo(en.prefab);
        GUILayout.BeginVertical(estCaja);
        GUILayout.BeginHorizontal();
        GUILayout.Label((cat != null ? cat.visible : en.prefab + " (?)"), estNormal, GUILayout.Width(260));
        en.refuerzo = GUILayout.Toggle(en.refuerzo, " refuerzo", estToggle, GUILayout.Width(110));
        if (GUILayout.Button("x", estBotonChico, GUILayout.Width(30)))
        {
          e.enemigos.RemoveAt(i);
          GUILayout.EndHorizontal();
          GUILayout.EndVertical();
          break;
        }

        GUILayout.EndHorizontal();
        if (!en.refuerzo)
        {
          GUILayout.BeginHorizontal();
          en.columna = GUILayout.Toolbar(Mathf.Clamp(en.columna, 0, 3), ColumnasConJuego, estBotonChico, GUILayout.Width(300));
          en.fila = GUILayout.Toolbar(Mathf.Clamp(en.fila, 0, 5), Filas, estBotonChico, GUILayout.Width(240));
          GUILayout.EndHorizontal();
          GUILayout.BeginHorizontal();
          GUILayout.Label("Vida", estChico, GUILayout.Width(40));
          en.vida = GUILayout.HorizontalSlider(en.vida <= 0f ? 1f : en.vida, 0.05f, 1f, GUILayout.Width(180));
          GUILayout.Label(Mathf.RoundToInt(en.vida * 100) + "%", estChico);
          GUILayout.EndHorizontal();
        }

        GUILayout.EndVertical();
      }

      GUILayout.EndScrollView();
      GUILayout.EndVertical();
      GUILayout.EndHorizontal();
    }

    IEnumerable<EntradaEnemigo> FiltrarCatalogo()
    {
      string b = (busqueda ?? "").Trim();
      foreach (EntradaEnemigo en in EstudioCatalogo.Enemigos)
      {
        if (b.Length == 0 || en.visible.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0
          || en.nombre.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0
          || en.origen.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0)
        {
          yield return en;
        }
      }
    }

    void MontajeMilicia(EstudioEscena e)
    {
      for (int i = 0; i < e.milicianos.Count; i++)
      {
        EstudioMiliciano m = e.milicianos[i];
        GUILayout.BeginHorizontal(estCaja);
        GUILayout.Label("Miliciano " + (i + 1), estNormal, GUILayout.Width(110));
        m.tipo = 1 + GUILayout.Toolbar(Mathf.Clamp(m.tipo, 1, 2) - 1, TiposMilicia, estBotonChico, GUILayout.Width(220));
        m.columna = GUILayout.Toolbar(Mathf.Clamp(m.columna, 0, 3), ColumnasConJuego, estBotonChico, GUILayout.Width(300));
        m.fila = GUILayout.Toolbar(Mathf.Clamp(m.fila, 0, 5), Filas, estBotonChico, GUILayout.Width(240));
        if (GUILayout.Button("x", estBotonChico, GUILayout.Width(30)))
        {
          e.milicianos.RemoveAt(i);
          GUILayout.EndHorizontal();
          break;
        }

        GUILayout.EndHorizontal();
      }

      if (GUILayout.Button("+ Agregar miliciano", estBoton, GUILayout.Width(240)))
      {
        e.milicianos.Add(new EstudioMiliciano { tipo = 1 });
      }

      GUILayout.Label("Los milicianos los maneja la IA aliada del juego. No usan la milicia de la caravana.", estChico);
    }

    void MontajeControl(EstudioEscena e)
    {
      e.autopiloto = GUILayout.Toggle(e.autopiloto, " Autopiloto: los héroes juegan solos", estToggle);
      GUILayout.Label("Sin autopiloto, los turnos de los héroes los jugás vos (salvo los pasos de guion).", estChico);
      GUILayout.Space(8);
      Fila("Suerte de héroes", () => e.suerteHeroes = EstudioCatalogo.Suertes[GUILayout.Toolbar(EstudioCatalogo.IndiceSuerte(e.suerteHeroes), new[] { "Normal", "Siempre 20", "Siempre 1" }, estBotonChico, GUILayout.Width(380))]);
      Fila("Suerte de enemigos", () => e.suerteEnemigos = EstudioCatalogo.Suertes[GUILayout.Toolbar(EstudioCatalogo.IndiceSuerte(e.suerteEnemigos), new[] { "Normal", "Siempre 20", "Siempre 1" }, estBotonChico, GUILayout.Width(380))]);
      GUILayout.Space(10);
      GUILayout.Label("Guion (se ejecuta en orden, cuando le toca a cada actor)", estTitulo);
      GUILayout.Label("Actor: heroe1..heroe4 o parte del nombre. Habilidad: parte del nombre (p. ej. Partir, Riposte). Objetivo: auto, enemigo:col,fila, aliado:col,fila o un nombre. Dado: critico, fallo o 1-20. Mover: col,fila antes de actuar.", estChico);
      for (int i = 0; i < e.guion.Count; i++)
      {
        EstudioAccion a = e.guion[i];
        GUILayout.BeginHorizontal();
        GUILayout.Label((i + 1) + ".", estNormal, GUILayout.Width(28));
        a.actor = GUILayout.TextField(a.actor ?? "", estCampo, GUILayout.Width(120));
        a.habilidad = GUILayout.TextField(a.habilidad ?? "", estCampo, GUILayout.Width(200));
        a.objetivo = GUILayout.TextField(a.objetivo ?? "", estCampo, GUILayout.Width(170));
        a.dado = GUILayout.TextField(a.dado ?? "", estCampo, GUILayout.Width(90));
        a.mover = GUILayout.TextField(a.mover ?? "", estCampo, GUILayout.Width(80));
        if (GUILayout.Button("x", estBotonChico, GUILayout.Width(30)))
        {
          e.guion.RemoveAt(i);
          GUILayout.EndHorizontal();
          break;
        }

        GUILayout.EndHorizontal();
      }

      if (GUILayout.Button("+ Paso de guion", estBoton, GUILayout.Width(200)))
      {
        e.guion.Add(new EstudioAccion { actor = "heroe1", objetivo = "auto" });
      }
    }

    void MontajeGrabacion(EstudioEscena e)
    {
      EstudioGrabacion g = e.grabacion;
      g.grabar = GUILayout.Toggle(g.grabar, " Grabar automáticamente esta batalla", estToggle);
      Fila("Empieza", () => g.empezarEnPrimerTurno = GUILayout.Toolbar(g.empezarEnPrimerTurno ? 1 : 0, new[] { "Con la intro", "En el primer turno" }, estBotonChico, GUILayout.Width(360)) == 1);
      Fila("Cuadros por segundo", () => g.fps = new[] { 24, 30, 60 }[GUILayout.Toolbar(g.fps >= 60 ? 2 : g.fps <= 24 ? 0 : 1, new[] { "24", "30", "60" }, estBotonChico, GUILayout.Width(220))]);
      Fila("Interfaz al grabar", () => g.ocultarHud = GUILayout.Toolbar(Mathf.Clamp(g.ocultarHud, 0, 2), Hud, estBotonChico, GUILayout.Width(360)));
      Fila("Máximo (segundos)", () => g.segundosMax = Stepper(Mathf.RoundToInt(g.segundosMax), 10, 600, Mathf.RoundToInt(g.segundosMax) + " s", 10));
      Fila("Extra al final", () => g.segundosExtraAlFinal = Stepper(Mathf.RoundToInt(g.segundosExtraAlFinal), 0, 10, Mathf.RoundToInt(g.segundosExtraAlFinal) + " s"));
      Fila("", () => g.salirAlTerminar = GUILayout.Toggle(g.salirAlTerminar, " Cerrar al terminar (para agentes)", estToggle));
      Fila("Carpeta", () => g.carpeta = GUILayout.TextField(g.carpeta ?? "", estCampo, GUILayout.Width(600)));
      GUILayout.Label("Vacía = " + EstudioArchivos.CarpetaVideos, estChico);
      string ff = EstudioFfmpeg.Ruta;
      GUILayout.Label(ff != null ? "ffmpeg: " + ff : "No se encontró ffmpeg: se guardarán los cuadros sueltos. Instalar ffmpeg o escribir su ruta en " + Path.Combine(EstudioArchivos.Raiz, "ffmpeg.txt"), ff != null ? estChico : estAviso);
    }

    void MontajeEscenas(EstudioDirector d)
    {
      GUILayout.Label("Carpeta: " + EstudioArchivos.CarpetaEscenas, estChico);
      GUILayout.BeginHorizontal();
      if (string.IsNullOrEmpty(nombreGuardar))
      {
        nombreGuardar = EstudioArchivos.NombreArchivoSeguro(d.Escena.titulo);
      }

      nombreGuardar = GUILayout.TextField(nombreGuardar, estCampo, GUILayout.Width(360));
      if (GUILayout.Button("Guardar", estBoton, GUILayout.Width(120)))
      {
        string ruta = Path.Combine(EstudioArchivos.CarpetaEscenas, EstudioArchivos.NombreArchivoSeguro(nombreGuardar) + ".json");
        d.Mensaje = EstudioArchivos.Guardar(d.Escena, ruta) ? "Guardada: " + ruta : "No se pudo guardar.";
        d.CambiarEscena(d.Escena, ruta);
      }

      if (GUILayout.Button("Nueva", estBoton, GUILayout.Width(100)))
      {
        d.CambiarEscena(d.Escena.EsCampania ? EstudioEscena.EjemploCampania() : EstudioEscena.Ejemplo(), "");
        nombreGuardar = "";
      }

      if (GUILayout.Button("Abrir carpeta", estBoton, GUILayout.Width(150)))
      {
        Application.OpenURL("file:///" + EstudioArchivos.CarpetaEscenas.Replace('\\', '/'));
      }

      GUILayout.EndHorizontal();
      GUILayout.Space(8);
      foreach (string ruta in EstudioArchivos.ListarEscenas())
      {
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Cargar", estBotonChico, GUILayout.Width(80)))
        {
          EstudioEscena cargada = EstudioArchivos.Cargar(ruta);
          if (cargada != null)
          {
            d.CambiarEscena(cargada, ruta);
            nombreGuardar = Path.GetFileNameWithoutExtension(ruta);
            d.Mensaje = "Cargada: " + Path.GetFileName(ruta);
          }
        }

        if (GUILayout.Button("Lanzar", estBotonChico, GUILayout.Width(80)))
        {
          EstudioEscena cargada = EstudioArchivos.Cargar(ruta);
          if (cargada != null)
          {
            d.CambiarEscena(cargada, ruta);
            d.Lanzar(cargada);
          }
        }

        GUILayout.Label(Path.GetFileName(ruta) + (EsArchivoCampania(ruta) ? "  · campaña" : ""), estNormal);
        GUILayout.EndHorizontal();
      }
    }

    // ------------------------------------------------------------------ En vivo

    void DibujarVivo(EstudioDirector d)
    {
      BattleManager bm = BattleManager.Instance;
      GUILayout.BeginHorizontal();
      GUILayout.Label("Estudio · Ronda " + (bm != null ? bm.RondaNro : 0), estTitulo);
      GUILayout.FlexibleSpace();
      if (GUILayout.Button("Ocultar (F8)", estBotonChico, GUILayout.Width(110)))
      {
        Ocultar();
      }

      GUILayout.EndHorizontal();
      if (bm != null && bm.unidadActiva != null)
      {
        GUILayout.Label("Turno: " + EstudioMarcadores.Nombre(bm.unidadActiva) + (EstudioDados.EsHeroe(bm.unidadActiva) ? " (héroe)" : ""), estNormal);
      }

      if (!string.IsNullOrEmpty(EstudioAutopiloto.Instancia?.Estado))
      {
        GUILayout.Label(EstudioAutopiloto.Instancia.Estado, estChico);
      }

      pestanaVivo = GUILayout.Toolbar(pestanaVivo, PestanasVivo, estBotonChico, GUILayout.Height(28));
      scrollVivo = GUILayout.BeginScrollView(scrollVivo);
      switch (pestanaVivo)
      {
        case 0: VivoGeneral(d); break;
        case 1: VivoUnidades(bm); break;
        case 2: VivoAparecer(bm); break;
        case 3: VivoCamara(); break;
      }

      GUILayout.EndScrollView();
    }

    void VivoGeneral(EstudioDirector d)
    {
      EstudioGrabador g = EstudioGrabador.Instancia;
      GUILayout.BeginHorizontal();
      string textoGrabar = g != null && g.Grabando ? "■ Detener (" + g.SegundosGrabados.ToString("0") + " s)" : "● Grabar (F7)";
      if (GUILayout.Button(textoGrabar, estBoton, GUILayout.Height(34)))
      {
        AlternarGrabacion();
      }

      if (GUILayout.Button("Marcar momento", estBoton, GUILayout.Height(34)))
      {
        EstudioMarcadores.Registrar("manual", BattleManager.Instance != null ? BattleManager.Instance.unidadActiva : null, null, "", 3);
      }

      GUILayout.EndHorizontal();
      if (g != null && !string.IsNullOrEmpty(g.Estado))
      {
        GUILayout.Label(g.Estado, estChico);
      }

      GUILayout.Label("Tiempo", estNormal);
      EstudioTiempo t = EstudioTiempo.Instancia;
      GUILayout.BeginHorizontal();
      if (GUILayout.Button(t != null && t.Pausado ? "▶ Seguir" : "❚❚ Pausa", estBotonChico)) t?.AlternarPausa();
      foreach (float f in new[] { 0.25f, 0.5f, 1f, 1.5f, 2f })
      {
        if (GUILayout.Button(f + "x", estBotonChico)) t?.Fijar(f);
      }

      GUILayout.EndHorizontal();
      GUILayout.Label("Interfaz", estNormal);
      int hudActual = EstudioHud.Instancia != null ? EstudioHud.Instancia.Modo : 0;
      int hudNuevo = GUILayout.Toolbar(hudActual, Hud, estBotonChico);
      if (hudNuevo != hudActual) EstudioHud.Instancia?.Aplicar(hudNuevo);

      GUILayout.Label("Suerte (todas las tiradas d20)", estNormal);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Héroes", estChico, GUILayout.Width(70));
      EstudioDados.ModoHeroes = GUILayout.Toolbar(EstudioDados.ModoHeroes, new[] { "Normal", "20", "1" }, estBotonChico);
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Enemigos", estChico, GUILayout.Width(70));
      EstudioDados.ModoEnemigos = GUILayout.Toolbar(EstudioDados.ModoEnemigos, new[] { "Normal", "20", "1" }, estBotonChico);
      GUILayout.EndHorizontal();
      BattleManager bm = BattleManager.Instance;
      if (bm != null && bm.unidadActiva != null)
      {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Próxima tirada de quien juega:", estChico);
        if (GUILayout.Button("Crítico", estBotonChico)) EstudioDados.ForzarProxima(bm.unidadActiva, 20);
        if (GUILayout.Button("Fallo", estBotonChico)) EstudioDados.ForzarProxima(bm.unidadActiva, 1);
        GUILayout.EndHorizontal();
      }

      EstudioAutopiloto ap = EstudioAutopiloto.Instancia;
      if (ap != null)
      {
        bool libre = GUILayout.Toggle(ap.Libre, " Autopiloto de héroes", estToggle);
        if (libre != ap.Libre)
        {
          ap.Libre = libre;
          ap.Reanudar();
        }
      }

      GUILayout.Label("Fondo", estNormal);
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("◀", estBotonChico, GUILayout.Width(40))) EstudioSpawner.CambiarFondo(-1);
      bool fondoLamentos = EstudioSpawner.FondoLamentosActivo;
      string fondoActual = fondoLamentos ? EstudioSpawner.NombreLamentos : EstudioSpawner.IndiceFondo < 0
        ? "elegido por el juego" : (EstudioSpawner.IndiceFondo + 1) + " / " + EstudioSpawner.CantidadFondos;
      GUILayout.Label(fondoActual, estChico, GUILayout.Width(fondoLamentos ? 200 : 160));
      if (GUILayout.Button("▶", estBotonChico, GUILayout.Width(40))) EstudioSpawner.CambiarFondo(1);
      GUILayout.EndHorizontal();
      if (bm != null && GUILayout.Button("Quitar obstáculos", estBotonChico)) EstudioSpawner.QuitarObstaculos();

      GUILayout.Space(8);
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Repetir", estBoton)) d.Repetir();
      if (GUILayout.Button("Montaje", estBoton)) d.VolverAlMontaje();
      if (GUILayout.Button("Salir", estBoton)) EstudioDirector.Salir();
      GUILayout.EndHorizontal();
    }

    void VivoUnidades(BattleManager bm)
    {
      if (bm == null)
      {
        return;
      }

      GUILayout.Label("Elegí una unidad para editarla. Con «Mover» activo, clic en una casilla de la grilla.", estChico);
      scrollUnidades = GUILayout.BeginScrollView(scrollUnidades, GUILayout.Height(230));
      foreach (Unidad u in bm.ladoB.unidadesLado.Concat(bm.ladoA.unidadesLado).ToList())
      {
        if (u == null)
        {
          continue;
        }

        string etiqueta = (EstudioDados.EsHeroe(u) ? "◆ " : "✖ ") + EstudioMarcadores.Nombre(u) + "  " + Mathf.CeilToInt(u.HP_actual) + "/" + Mathf.CeilToInt(u.mod_maxHP);
        if (GUILayout.Toggle(seleccionada == u, etiqueta, estToggle))
        {
          seleccionada = u;
        }
      }

      GUILayout.EndScrollView();
      if (seleccionada == null || seleccionada.HP_actual <= 0f)
      {
        modoMover = false;
        return;
      }

      Unidad s = seleccionada;
      GUILayout.Label(EstudioMarcadores.Nombre(s), estTitulo);
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Curar", estBotonChico)) EstudioSpawner.Curar(s);
      if (GUILayout.Button("Matar", estBotonChico)) EstudioSpawner.Matar(s);
      if (GUILayout.Button("Quitar", estBotonChico)) { EstudioSpawner.Quitar(s); seleccionada = null; return; }
      modoMover = GUILayout.Toggle(modoMover, " Mover", estToggle);
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Vida", estChico, GUILayout.Width(40));
      float frac = s.HP_actual / Mathf.Max(1f, s.mod_maxHP);
      float nueva = GUILayout.HorizontalSlider(frac, 0.01f, 1f);
      if (Mathf.Abs(nueva - frac) > 0.005f) EstudioSpawner.FijarVida(s, nueva);
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("+1 AP", estBotonChico)) s.CambiarAPActual(1);
      if (GUILayout.Button("-1 AP", estBotonChico)) s.CambiarAPActual(-1);
      if (GUILayout.Button("Recargas a 0", estBotonChico))
      {
        foreach (Habilidad h in s.GetComponents<Habilidad>())
        {
          if (h != null) h.cooldownActual = 0;
        }
      }

      if (GUILayout.Button("Valentía máx.", estBotonChico)) s.ValentiaP_actual = s.mod_maxValentiaP;
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Próx. crítico", estBotonChico)) EstudioDados.ForzarProxima(s, 20);
      if (GUILayout.Button("Próx. fallo", estBotonChico)) EstudioDados.ForzarProxima(s, 1);
      GUILayout.EndHorizontal();

      GUILayout.Label("Estados", estNormal);
      EstadoFila("Sangrado", () => s.estado_sangrado, v => s.estado_sangrado = v);
      EstadoFila("Veneno", () => s.estado_veneno, v => s.estado_veneno = v);
      EstadoFila("Ardiendo", () => s.estado_ardiendo, v => s.estado_ardiendo = v);
      EstadoFila("Aturdido", () => s.estado_aturdido, v => s.estado_aturdido = v);
      EstadoFila("Congelado", () => s.estado_congelado, v => s.estado_congelado = v);
      EstadoFila("Evasión", () => s.estado_evasion, v => s.estado_evasion = v);
      EstadoFila("Escudado", () => s.estado_Escudado, v => s.estado_Escudado = v);
      EstadoFila("Invulnerable", () => s.estado_invulnerable, v => s.estado_invulnerable = v);

      if (modoMover)
      {
        bool esHeroe = EstudioDados.EsHeroe(s);
        LadoManager lado = esHeroe ? bm.ladoB : bm.ladoA;
        Grilla(lado, esHeroe, (c, f) =>
        {
          EstudioSpawner.Mover(s, lado, c, f);
          modoMover = false;
        });
      }
    }

    void EstadoFila(string nombre, Func<int> leer, Action<int> escribir)
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label(nombre, estChico, GUILayout.Width(110));
      int v = leer();
      if (GUILayout.Button("-", estBotonChico, GUILayout.Width(28))) escribir(Mathf.Max(0, v - 1));
      GUILayout.Label(v.ToString(), estChico, GUILayout.Width(30));
      if (GUILayout.Button("+", estBotonChico, GUILayout.Width(28))) escribir(v + 1);
      GUILayout.EndHorizontal();
    }

    void VivoAparecer(BattleManager bm)
    {
      if (bm == null)
      {
        return;
      }

      modoSpawn = GUILayout.Toolbar(modoSpawn, new[] { "Enemigo", "Héroe", "Miliciano" }, estBotonChico);
      switch (modoSpawn)
      {
        case 0:
          GUILayout.BeginHorizontal();
          GUILayout.Label("Buscar", estChico, GUILayout.Width(50));
          busqueda = GUILayout.TextField(busqueda ?? "", estCampo);
          GUILayout.EndHorizontal();
          scrollSpawn = GUILayout.BeginScrollView(scrollSpawn, GUILayout.Height(260));
          foreach (EntradaEnemigo en in FiltrarCatalogo())
          {
            if (GUILayout.Toggle(spawnEnemigo == en, en.visible + "  ·  " + en.origen, estToggle))
            {
              spawnEnemigo = en;
            }
          }

          GUILayout.EndScrollView();
          GUILayout.Label(spawnEnemigo != null ? "Clic en una casilla enemiga para que aparezca " + spawnEnemigo.visible : "Elegí un enemigo.", estChico);
          if (spawnEnemigo != null)
          {
            Grilla(bm.ladoA, false, (c, f) => EstudioSpawner.SpawnEnemigo(spawnEnemigo, c, f));
          }

          break;
        case 1:
          HeroeEditor(spawnHeroe);
          GUILayout.Label("Clic en una casilla aliada para que aparezca.", estChico);
          Grilla(bm.ladoB, true, (c, f) => EstudioSpawner.SpawnHeroe(spawnHeroe, c, f));
          break;
        case 2:
          spawnMiliciano = 1 + GUILayout.Toolbar(Mathf.Clamp(spawnMiliciano, 1, 2) - 1, TiposMilicia, estBotonChico);
          GUILayout.Label("Clic en una casilla aliada para que aparezca.", estChico);
          Grilla(bm.ladoB, true, (c, f) => EstudioSpawner.SpawnMiliciano(spawnMiliciano, c, f, true));
          break;
      }

      GUILayout.Label("Lo que aparece en plena batalla actúa al final de la ronda en curso.", estChico);
    }

    /// <summary>Grilla 3x5 de un lado. Los héroes miran a la derecha (frente = columna 3 a la derecha).</summary>
    void Grilla(LadoManager lado, bool frenteDerecha, Action<int, int> alClic)
    {
      if (lado == null)
      {
        return;
      }

      GUILayout.Label(frenteDerecha ? "Lado héroes (frente →)" : "Lado enemigos (← frente)", estChico);
      for (int fila = 1; fila <= 5; fila++)
      {
        GUILayout.BeginHorizontal();
        for (int i = 0; i < 3; i++)
        {
          int col = frenteDerecha ? i + 1 : 3 - i;
          Casilla c = lado.ObtenerCasillaPorIndex(col, fila);
          string texto = "·";
          if (c != null && c.Presente != null)
          {
            Unidad u = c.Presente.GetComponent<Unidad>();
            texto = u != null ? Corto(EstudioMarcadores.Nombre(u)) : "▲";
          }

          if (GUILayout.Button(texto, estBotonChico, GUILayout.Width(128), GUILayout.Height(30)))
          {
            alClic(col, fila);
          }
        }

        GUILayout.EndHorizontal();
      }
    }

    static string Corto(string s)
    {
      return string.IsNullOrEmpty(s) ? "?" : s.Length > 13 ? s.Substring(0, 12) + "…" : s;
    }

    void VivoCamara()
    {
      EstudioCamara c = EstudioCamara.Instancia;
      if (c == null)
      {
        return;
      }

      GUILayout.Label("La cámara del juego sigue funcionando; esto se suma encima.", estChico);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Zoom", estNormal, GUILayout.Width(80));
      c.Zoom = GUILayout.HorizontalSlider(c.Zoom, 0.7f, 2.5f);
      GUILayout.Label(c.Zoom.ToString("0.00"), estChico, GUILayout.Width(40));
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Horizontal", estNormal, GUILayout.Width(80));
      c.Desplazamiento.x = GUILayout.HorizontalSlider(c.Desplazamiento.x, -6f, 6f);
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      GUILayout.Label("Vertical", estNormal, GUILayout.Width(80));
      c.Desplazamiento.y = GUILayout.HorizontalSlider(c.Desplazamiento.y, -4f, 4f);
      GUILayout.EndHorizontal();
      c.SeguirAccion = GUILayout.Toggle(c.SeguirAccion, " Seguir a quien juega", estToggle);
      if (GUILayout.Button("Restablecer cámara", estBotonChico))
      {
        c.Restablecer();
      }
    }

    // ------------------------------------------------------------------ Fin

    void DibujarFin(EstudioDirector d)
    {
      bool campania = d.Escena != null && d.Escena.EsCampania;
      GUILayout.Label(campania ? "Situación de campaña terminada" : "Batalla terminada", estTitulo);
      GUILayout.Label(d.Mensaje, estNormal);
      EstudioGrabador g = EstudioGrabador.Instancia;
      if (g != null)
      {
        if (g.Procesando)
        {
          GUILayout.Label(g.Estado, estAviso);
        }
        else if (!string.IsNullOrEmpty(g.UltimoVideo))
        {
          GUILayout.Label("Video: " + g.UltimoVideo, estChico);
        }
      }

      GUILayout.Label(EstudioMarcadores.Lista.Count + " marcadores registrados.", estChico);
      GUILayout.FlexibleSpace();
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Repetir", estBoton, GUILayout.Height(40))) d.Repetir();
      if (GUILayout.Button("Montaje", estBoton, GUILayout.Height(40))) d.VolverAlMontaje();
      if (campania)
      {
        if (GUILayout.Button("Seguir en el mapa", estBoton, GUILayout.Height(40))) d.ReanudarCampania();
      }
      else if (GUILayout.Button("Seguir mirando", estBoton, GUILayout.Height(40)))
      {
        Ocultar();
      }
      GUILayout.EndHorizontal();
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Abrir carpeta de videos", estBoton)) Application.OpenURL("file:///" + EstudioArchivos.CarpetaVideos.Replace('\\', '/'));
      if (GUILayout.Button("Salir", estBoton)) EstudioDirector.Salir();
      GUILayout.EndHorizontal();
    }

    // ------------------------------------------------------------------ utilidades

    void Fila(string etiqueta, Action contenido)
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label(etiqueta, estNormal, GUILayout.Width(190));
      contenido();
      GUILayout.FlexibleSpace();
      GUILayout.EndHorizontal();
    }

    int Stepper(int valor, int min, int max, string texto, int paso = 1, int anchoTexto = 90)
    {
      if (GUILayout.Button("-", estBotonChico, GUILayout.Width(30))) valor = Mathf.Max(min, valor - paso);
      GUILayout.Label(texto, estNormal, GUILayout.Width(anchoTexto));
      if (GUILayout.Button("+", estBotonChico, GUILayout.Width(30))) valor = Mathf.Min(max, valor + paso);
      return valor;
    }
  }
}
#endif
