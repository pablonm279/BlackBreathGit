#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>Pestañas del panel para las situaciones de campaña (montaje y en vivo).</summary>
  public partial class EstudioPanel
  {
    static readonly string[] PestanasMontajeCampania = { "Situación", "Caravana", "Viaje", "Grabación", "Escenas" };
    static readonly string[] PestanasCampaniaVivo = { "General", "Viaje", "Eventos", "Cámara" };
    static readonly string[] AccionesPaso = { "viajar", "evento", "clima", "hora", "esperar" };
    static readonly string[] OpcionesEvento = { "", "A", "B", "azar" };
    static readonly string[] NombresOpcionesEvento = { "Decido yo", "Siempre A", "Siempre B", "Al azar" };

    int pestanaCampaniaVivo;
    int tipoDestinoVivo;
    string busquedaEvento = "";
    Vector2 scrollEventos, scrollVecinos;

    // ------------------------------------------------------------------ montaje

    void DibujarMontajeCampania(EstudioDirector d, EstudioEscena e)
    {
      e.campania ??= new EstudioViaje();
      pestana = Mathf.Clamp(pestana, 0, PestanasMontajeCampania.Length - 1);
      pestana = GUILayout.Toolbar(pestana, PestanasMontajeCampania, estBoton, GUILayout.Height(32));
      GUILayout.Space(6);
      scroll = GUILayout.BeginScrollView(scroll);
      switch (pestana)
      {
        case 0: MontajeSituacion(e); break;
        case 1: MontajeCaravana(e); break;
        case 2: MontajeViaje(e); break;
        case 3: MontajeGrabacion(e); break;
        case 4: MontajeEscenas(d); break;
      }

      GUILayout.EndScrollView();
      GUILayout.Label(ResumenCampania(e), estChico);
    }

    static string ResumenCampania(EstudioEscena e)
    {
      EstudioViaje v = e.campania;
      return "Campaña · " + EstudioCatalogo.Zonas[Mathf.Clamp(e.zona, 0, 3)] + " · " + EstudioCatalogo.NombreClima(e.clima)
        + (v.climaFijo ? " (fijo)" : "") + " · " + (v.hora < 0f ? "hora del juego" : HoraTexto(v.hora))
        + (v.peleas ? " · con peleas" : " · sin peleas") + " · " + v.pasos.Count + " pasos"
        + (v.viajeAutomatico ? " · viaje automático" : "") + (e.grabacion.grabar ? " · graba" : "");
    }

    static string HoraTexto(float hora)
    {
      int h = Mathf.FloorToInt(Mathf.Repeat(hora, 24f));
      int m = Mathf.FloorToInt((Mathf.Repeat(hora, 24f) - h) * 60f);
      return h.ToString("00") + ":" + m.ToString("00");
    }

    void MontajeSituacion(EstudioEscena e)
    {
      EstudioViaje v = e.campania;
      Fila("Título", () => e.titulo = GUILayout.TextField(e.titulo ?? "", estCampo, GUILayout.Width(500)));
      Fila("Descripción", () => e.descripcion = GUILayout.TextField(e.descripcion ?? "", estCampo, GUILayout.Width(700)));
      Fila("Zona", () => e.zona = 1 + GUILayout.Toolbar(Mathf.Clamp(e.zona, 1, 3) - 1, new[] { "Bosque", "Paso", "Nedukazal" }, estBoton, GUILayout.Width(420)));
      GUILayout.Label("Clima", estNormal);
      e.clima = 1 + GUILayout.SelectionGrid(Mathf.Clamp(e.clima, 1, EstudioCatalogo.ClimaMaximo) - 1, NombresClimas(), 4, estBotonChico);
      Fila("", () => v.climaFijo = GUILayout.Toggle(v.climaFijo, " Clima fijo (no cambia con las tiradas del juego)", estToggle));
      GUILayout.Space(6);
      Fila("Hora", () =>
      {
        v.hora = SelectorHora(v.hora, true);
      });
      GUILayout.Label("Nedukazal es siempre de noche.", estChico);
      GUILayout.Space(6);
      Fila("", () => v.peleas = GUILayout.Toggle(v.peleas, " Permitir peleas", estToggle));
      GUILayout.Label(v.peleas
        ? "Las batallas y emboscadas ocurren como en el juego; al terminar, la caravana vuelve al mapa."
        : "Sin peleas: la caravana pasa de largo las batallas y emboscadas, y tampoco pierde esperanza ni suministros (modo de prueba del juego).", estChico);
      Fila("", () => v.revelarMapa = GUILayout.Toggle(v.revelarMapa, " Mostrar todos los caminos del mapa", estToggle));
      Fila("Semilla", () =>
      {
        string s = GUILayout.TextField(e.semilla.ToString(), estCampo, GUILayout.Width(140));
        if (int.TryParse(s, out int n)) e.semilla = n;
        GUILayout.Label("0 = al azar; otro número repite el mismo mapa", estChico);
      });
      Fila("Velocidad inicial", () =>
      {
        e.velocidad = GUILayout.HorizontalSlider(e.velocidad, 0.25f, 3f, GUILayout.Width(300));
        GUILayout.Label(e.velocidad.ToString("0.00") + "x", estNormal, GUILayout.Width(60));
      });
    }

    float SelectorHora(float hora, bool permitirJuego)
    {
      List<string> nombres = new List<string>();
      List<float> valores = new List<float>();
      if (permitirJuego)
      {
        nombres.Add("Del juego");
        valores.Add(-1f);
      }

      nombres.AddRange(new[] { "Amanecer", "Mañana", "Mediodía", "Atardecer", "Noche", "Madrugada" });
      valores.AddRange(new[] { 6f, 9f, 12f, 18.5f, 22f, 3f });
      int actual = valores.FindIndex(x => Mathf.Abs(x - hora) < 0.01f);
      int elegido = GUILayout.Toolbar(actual, nombres.ToArray(), estBotonChico, GUILayout.Width(permitirJuego ? 640 : 560));
      if (elegido != actual && elegido >= 0)
      {
        hora = valores[elegido];
      }

      if (hora >= 0f)
      {
        GUILayout.Label(HoraTexto(hora), estNormal, GUILayout.Width(50));
        hora = Mathf.Round(GUILayout.HorizontalSlider(hora, 0f, 23.5f, GUILayout.Width(140)) * 2f) / 2f;
      }

      return hora;
    }

    static string[] NombresClimas()
    {
      string[] climas = new string[EstudioCatalogo.ClimaMaximo];
      for (int i = 0; i < climas.Length; i++)
      {
        climas[i] = (i + 1) + ". " + EstudioCatalogo.NombreClima(i + 1);
      }

      return climas;
    }

    void MontajeCaravana(EstudioEscena e)
    {
      EstudioViaje v = e.campania;
      v.caravanaPropia = GUILayout.Toggle(v.caravanaPropia, " Usar mis héroes (si no, la caravana al azar del juego)", estToggle);
      if (v.caravanaPropia)
      {
        GUILayout.Label("Columna y fila solo importan si hay una batalla.", estChico);
        MontajeHeroes(e);
      }

      GUILayout.Space(10);
      GUILayout.Label("Recursos (-1 = lo que dé el juego)", estTitulo);
      v.civiles = CampoEntero("Civiles", v.civiles);
      v.esperanza = CampoEntero("Esperanza", v.esperanza);
      v.suministros = CampoEntero("Suministros", v.suministros);
      v.materiales = CampoEntero("Materiales", v.materiales);
      v.bueyes = CampoEntero("Bueyes", v.bueyes);
      v.oro = CampoEntero("Oro", v.oro);
    }

    int CampoEntero(string etiqueta, int valor)
    {
      int r = valor;
      Fila(etiqueta, () =>
      {
        string s = GUILayout.TextField(r.ToString(), estCampo, GUILayout.Width(120));
        if (int.TryParse(s, out int n)) r = Mathf.Max(-1, n);
      });
      return r;
    }

    void MontajeViaje(EstudioEscena e)
    {
      EstudioViaje v = e.campania;
      v.viajeAutomatico = GUILayout.Toggle(v.viajeAutomatico, " Viaje automático: sin pasos pendientes, la caravana elige caminos y viaja sola", estToggle);
      Fila("Decisiones en eventos", () =>
      {
        int i = Mathf.Max(0, Array.IndexOf(OpcionesEvento, (v.opcionEventos ?? "").ToUpperInvariant() == "AZAR" ? "azar" : (v.opcionEventos ?? "").ToUpperInvariant()));
        v.opcionEventos = OpcionesEvento[GUILayout.Toolbar(i, NombresOpcionesEvento, estBotonChico, GUILayout.Width(460))];
      });
      Fila("Tiempo para leer", () => v.segundosLectura = Stepper(Mathf.RoundToInt(v.segundosLectura), 1, 20, Mathf.RoundToInt(v.segundosLectura) + " s"));
      Fila("Pausa entre viajes", () => v.segundosEntreViajes = Stepper(Mathf.RoundToInt(v.segundosEntreViajes), 0, 15, Mathf.RoundToInt(v.segundosEntreViajes) + " s"));
      GUILayout.Space(8);
      GUILayout.Label("Pasos (en orden, cuando la caravana está quieta)", estTitulo);
      GUILayout.Label("Destino: auto, columna,fila del mapa (un vecino) o tipo:N. Tipo de nodo: el destino se convierte en ese nodo antes de salir. Evento: sale al llegar (si hace falta, el destino pasa a ser un nodo de evento).", estChico);
      for (int i = 0; i < v.pasos.Count; i++)
      {
        EstudioPasoViaje p = v.pasos[i];
        GUILayout.BeginVertical(estCaja);
        GUILayout.BeginHorizontal();
        GUILayout.Label((i + 1) + ".", estNormal, GUILayout.Width(28));
        int a = Mathf.Max(0, Array.IndexOf(AccionesPaso, (p.accion ?? "viajar").ToLowerInvariant()));
        p.accion = AccionesPaso[GUILayout.Toolbar(a, new[] { "Viajar", "Evento", "Clima", "Hora", "Esperar" }, estBotonChico, GUILayout.Width(400))];
        GUILayout.FlexibleSpace();
        if (i > 0 && GUILayout.Button("↑", estBotonChico, GUILayout.Width(30)))
        {
          v.pasos.RemoveAt(i);
          v.pasos.Insert(i - 1, p);
        }

        if (GUILayout.Button("x", estBotonChico, GUILayout.Width(30)))
        {
          v.pasos.RemoveAt(i);
          GUILayout.EndHorizontal();
          GUILayout.EndVertical();
          break;
        }

        GUILayout.EndHorizontal();
        EditorPaso(p);
        GUILayout.EndVertical();
      }

      GUILayout.BeginHorizontal();
      if (GUILayout.Button("+ Viajar", estBotonChico, GUILayout.Width(110))) v.pasos.Add(new EstudioPasoViaje { accion = "viajar", destino = "auto" });
      if (GUILayout.Button("+ Evento", estBotonChico, GUILayout.Width(110))) v.pasos.Add(new EstudioPasoViaje { accion = "evento", evento = 1 });
      if (GUILayout.Button("+ Clima", estBotonChico, GUILayout.Width(110))) v.pasos.Add(new EstudioPasoViaje { accion = "clima", valor = 4 });
      if (GUILayout.Button("+ Hora", estBotonChico, GUILayout.Width(110))) v.pasos.Add(new EstudioPasoViaje { accion = "hora", valor = 22 });
      if (GUILayout.Button("+ Esperar", estBotonChico, GUILayout.Width(110))) v.pasos.Add(new EstudioPasoViaje { accion = "esperar", valor = 3 });
      GUILayout.EndHorizontal();

      GUILayout.Space(10);
      GUILayout.Label("Eventos del juego (para copiar el número)", estTitulo);
      ListaEventos(240f, null);
    }

    void EditorPaso(EstudioPasoViaje p)
    {
      switch ((p.accion ?? "viajar").ToLowerInvariant())
      {
        case "viajar":
          GUILayout.BeginHorizontal();
          GUILayout.Label("Destino", estNormal, GUILayout.Width(70));
          p.destino = GUILayout.TextField(p.destino ?? "auto", estCampo, GUILayout.Width(110));
          GUILayout.Label("Nodo", estNormal, GUILayout.Width(50));
          p.tipoNodo = SelectorTipoNodo(p.tipoNodo);
          GUILayout.EndHorizontal();
          GUILayout.BeginHorizontal();
          CampoEvento(p);
          GUILayout.EndHorizontal();
          break;
        case "evento":
          GUILayout.BeginHorizontal();
          CampoEvento(p);
          GUILayout.EndHorizontal();
          break;
        case "clima":
          p.valor = 1 + GUILayout.SelectionGrid(Mathf.Clamp(Mathf.RoundToInt(p.valor), 1, EstudioCatalogo.ClimaMaximo) - 1, NombresClimas(), 6, estBotonChico);
          break;
        case "hora":
          GUILayout.BeginHorizontal();
          p.valor = SelectorHora(Mathf.Max(0f, p.valor), false);
          GUILayout.EndHorizontal();
          break;
        case "esperar":
          GUILayout.BeginHorizontal();
          GUILayout.Label("Segundos", estNormal, GUILayout.Width(80));
          p.valor = Stepper(Mathf.RoundToInt(p.valor), 0, 120, Mathf.RoundToInt(p.valor) + " s");
          GUILayout.EndHorizontal();
          break;
      }
    }

    void CampoEvento(EstudioPasoViaje p)
    {
      GUILayout.Label("Evento", estNormal, GUILayout.Width(70));
      string s = GUILayout.TextField(p.evento > 0 ? p.evento.ToString() : "", estCampo, GUILayout.Width(60));
      p.evento = int.TryParse(s, out int n) ? Mathf.Max(0, n) : 0;
      EntradaEvento ev = p.evento > 0 ? EstudioCatalogo.BuscarEvento(p.evento) : null;
      GUILayout.Label(p.evento <= 0 ? "(ninguno)" : ev != null ? ev.nombre : "(no existe)", estChico, GUILayout.Width(220));
      GUILayout.Label("Opción", estNormal, GUILayout.Width(60));
      int i = Mathf.Max(0, Array.IndexOf(OpcionesEvento, (p.opcion ?? "").ToUpperInvariant() == "AZAR" ? "azar" : (p.opcion ?? "").ToUpperInvariant()));
      p.opcion = OpcionesEvento[GUILayout.Toolbar(i, new[] { "General", "A", "B", "Azar" }, estBotonChico, GUILayout.Width(260))];
    }

    int SelectorTipoNodo(int tipo, float anchoNombre = 210f)
    {
      List<int> tipos = new List<int> { 0 };
      tipos.AddRange(EstudioCatalogo.TiposNodo);
      int i = Mathf.Max(0, tipos.IndexOf(tipo));
      if (GUILayout.Button("◀", estBotonChico, GUILayout.Width(30))) i = (i - 1 + tipos.Count) % tipos.Count;
      GUILayout.Label(EstudioCatalogo.NombreTipoNodo(tipos[i]), estNormal, GUILayout.Width(anchoNombre));
      if (GUILayout.Button("▶", estBotonChico, GUILayout.Width(30))) i = (i + 1) % tipos.Count;
      return tipos[i];
    }

    /// <summary>Lista buscable de eventos. Con acciones, muestra los botones para abrirlos.</summary>
    void ListaEventos(float alto, Action<EntradaEvento> dibujarAcciones)
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label("Buscar", estNormal, GUILayout.Width(60));
      busquedaEvento = GUILayout.TextField(busquedaEvento ?? "", estCampo, GUILayout.Width(220));
      GUILayout.EndHorizontal();
      string filtro = (busquedaEvento ?? "").Trim().ToLowerInvariant();
      scrollEventos = GUILayout.BeginScrollView(scrollEventos, GUILayout.Height(alto));
      foreach (EntradaEvento ev in EstudioCatalogo.Eventos)
      {
        if (filtro.Length > 0 && !ev.nombre.ToLowerInvariant().Contains(filtro) && !ev.grupo.ToLowerInvariant().Contains(filtro) && ev.id.ToString() != filtro)
        {
          continue;
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label(ev.id.ToString(), estChico, GUILayout.Width(40));
        GUILayout.Label(ev.nombre, estNormal, GUILayout.Width(dibujarAcciones != null ? 190 : 300));
        if (dibujarAcciones != null)
        {
          dibujarAcciones(ev);
        }
        else
        {
          GUILayout.Label(ev.grupo, estChico);
        }

        GUILayout.EndHorizontal();
      }

      GUILayout.EndScrollView();
    }

    static bool EsArchivoCampania(string ruta)
    {
      try
      {
        string texto = File.ReadAllText(ruta);
        return texto.Contains("\"modo\": \"campania\"") || texto.Contains("\"modo\":\"campania\"");
      }
      catch
      {
        return false;
      }
    }

    // ------------------------------------------------------------------ en vivo

    void DibujarCampaniaVivo(EstudioDirector d)
    {
      CampaignManager cm = CampaignManager.Instance;
      EstudioCampania c = EstudioCampania.Instancia;
      GUILayout.BeginHorizontal();
      GUILayout.Label("Estudio · Campaña", estTitulo);
      GUILayout.FlexibleSpace();
      if (GUILayout.Button("Ocultar (F8)", estBotonChico, GUILayout.Width(110)))
      {
        Ocultar();
      }

      GUILayout.EndHorizontal();
      if (cm != null)
      {
        string zona = cm.scAtributosZona != null ? EstudioCatalogo.Zonas[Mathf.Clamp(cm.scAtributosZona.ID, 0, 3)] : "";
        GUILayout.Label(zona + " · día " + cm.ObtenerDiaCalendario() + ", " + HoraTexto(cm.ObtenerHoraActual()) + " · " + EstudioCatalogo.NombreClima(cm.intTipoClima), estNormal);
      }

      if (c != null && !string.IsNullOrEmpty(c.Estado))
      {
        GUILayout.Label(c.Estado + (EstudioCampania.EventoForzadoPendiente > 0 ? " · próximo evento: " + NombreEvento(EstudioCampania.EventoForzadoPendiente) : ""), estChico);
      }

      pestanaCampaniaVivo = GUILayout.Toolbar(pestanaCampaniaVivo, PestanasCampaniaVivo, estBotonChico, GUILayout.Height(28));
      scrollVivo = GUILayout.BeginScrollView(scrollVivo);
      switch (pestanaCampaniaVivo)
      {
        case 0: CampaniaGeneral(d, cm, c); break;
        case 1: CampaniaViaje(cm, c); break;
        case 2: CampaniaEventos(cm); break;
        case 3: VivoCamara(); break;
      }

      GUILayout.EndScrollView();
    }

    static string NombreEvento(int id)
    {
      EntradaEvento ev = EstudioCatalogo.BuscarEvento(id);
      return ev != null ? ev.nombre : id.ToString();
    }

    void CampaniaGeneral(EstudioDirector d, CampaignManager cm, EstudioCampania c)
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
        EstudioMarcadores.RegistrarEnMundo("manual", EstudioMarcadores.FocoCampania != null ? EstudioMarcadores.FocoCampania.position : (Vector3?)null, "", 3);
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
      foreach (float f in new[] { 0.5f, 1f, 2f, 3f })
      {
        if (GUILayout.Button(f + "x", estBotonChico)) t?.Fijar(f);
      }

      GUILayout.EndHorizontal();
      GUILayout.Label("Interfaz", estNormal);
      int hudActual = EstudioHud.Instancia != null ? EstudioHud.Instancia.Modo : 0;
      int hudNuevo = GUILayout.Toolbar(hudActual, new[] { "Todo", "Solo eventos", "Nada" }, estBotonChico);
      if (hudNuevo != hudActual) EstudioHud.Instancia?.Aplicar(hudNuevo);

      if (cm == null || c == null)
      {
        return;
      }

      GUILayout.Label("Clima", estNormal);
      int clima = 1 + GUILayout.SelectionGrid(Mathf.Clamp(cm.intTipoClima, 1, EstudioCatalogo.ClimaMaximo) - 1, NombresClimas(), 3, estBotonChico);
      if (clima != cm.intTipoClima)
      {
        c.AplicarClima(clima);
      }

      bool fijo = GUILayout.Toggle(c.ClimaFijo > 0, " Clima fijo", estToggle);
      if (fijo != c.ClimaFijo > 0)
      {
        c.ClimaFijo = fijo ? cm.intTipoClima : 0;
      }

      GUILayout.Label("Hora (adelanta el reloj sin consumir raciones)", estNormal);
      GUILayout.BeginHorizontal();
      foreach ((string nombre, float hora) in new[] { ("Amanecer", 6f), ("Mediodía", 12f), ("Atardecer", 18.5f), ("Noche", 22f) })
      {
        if (GUILayout.Button(nombre, estBotonChico)) EstudioCampania.FijarHora(hora);
      }

      GUILayout.EndHorizontal();
      SliderAliento(cm);
      bool peleas = !cm.DebugIgnorarCombatesActivo;
      bool peleasNuevo = GUILayout.Toggle(peleas, " Permitir peleas", estToggle);
      if (peleasNuevo != peleas)
      {
        EstudioReflexion.Escribir(cm, "debugIgnorarCombates", !peleasNuevo);
      }

      bool revelar = cm.DebeMostrarTodosLosCaminosMapaDebug();
      bool revelarNuevo = GUILayout.Toggle(revelar, " Mostrar todos los caminos", estToggle);
      if (revelarNuevo != revelar)
      {
        EstudioReflexion.Escribir(cm, "debugMostrarTodosLosCaminosMapa", revelarNuevo);
      }

      GUILayout.Space(8);
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("Repetir", estBoton)) d.Repetir();
      if (GUILayout.Button("Montaje", estBoton)) d.VolverAlMontaje();
      if (GUILayout.Button("Terminar", estBoton)) d.TerminarCampania("Terminada a mano.");
      if (GUILayout.Button("Salir", estBoton)) EstudioDirector.Salir();
      GUILayout.EndHorizontal();
    }

    /// <summary>Mueve el Aliento Negro a mano: el slider es la cercanía a la caravana (horas del Aliento menos el avance de la caravana).</summary>
    void SliderAliento(CampaignManager cm)
    {
      if (cm.scAtributosZona != null && cm.scAtributosZona.ID == 3)
      {
        GUILayout.Label("Aliento Negro: no aplica en Nedukazal.", estChico);
        return;
      }

      float base0 = cm.GetPosicionCaravana() * CampaignManager.HorasPorPasoMapa;
      float cercania = cm.GetValorAlientoNegro() - base0;
      GUILayout.Label("Aliento Negro · tier " + cm.GetTierAlientoNegro().ToString("0") + " · distancia " + Mathf.RoundToInt(cm.GetDistanciaAlientoACaravana())
        + " (tiers: 20 / 35 / 50)", estNormal);
      GUILayout.BeginHorizontal();
      float nueva = Mathf.Round(GUILayout.HorizontalSlider(Mathf.Clamp(cercania, 0f, 70f), 0f, 70f, GUILayout.Width(300)));
      GUILayout.Label(cercania.ToString("0"), estNormal, GUILayout.Width(40));
      GUILayout.EndHorizontal();
      if (!Mathf.Approximately(nueva, Mathf.Clamp(cercania, 0f, 70f)))
      {
        EstudioReflexion.Escribir(cm, "EstadoAlientoNegro", Mathf.Max(0f, base0 + nueva));
        EstudioReflexion.Llamar(cm, "ActualizarUIAlientoNegroDesdeEstadoActual");
        EstudioReflexion.Llamar(cm, "RefrescarTextoDistanciaAliento", true);
      }
    }

    void CampaniaViaje(CampaignManager cm, EstudioCampania c)
    {
      if (cm == null || c == null)
      {
        return;
      }

      c.Piloto = GUILayout.Toggle(c.Piloto, " Viaje automático", estToggle);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Eventos", estChico, GUILayout.Width(60));
      int i = Mathf.Max(0, Array.IndexOf(OpcionesEvento, (c.OpcionEventos ?? "").ToUpperInvariant() == "AZAR" ? "azar" : (c.OpcionEventos ?? "").ToUpperInvariant()));
      c.OpcionEventos = OpcionesEvento[GUILayout.Toolbar(i, NombresOpcionesEvento, estBotonChico)];
      GUILayout.EndHorizontal();
      if (c.PasosPendientes > 0)
      {
        GUILayout.Label(c.PasosPendientes + " pasos de viaje pendientes.", estChico);
      }

      GUILayout.Space(6);
      GUILayout.BeginHorizontal();
      GUILayout.Label("Destino como", estNormal, GUILayout.Width(110));
      tipoDestinoVivo = SelectorTipoNodo(tipoDestinoVivo, 200f);
      GUILayout.EndHorizontal();
      if (EstudioCampania.EventoForzadoPendiente > 0)
      {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Próximo evento: " + NombreEvento(EstudioCampania.EventoForzadoPendiente), estAviso);
        if (GUILayout.Button("Quitar", estBotonChico, GUILayout.Width(70))) EstudioCampania.ForzarProximoEvento(0);
        GUILayout.EndHorizontal();
      }

      Nodo actual = EstudioCampania.NodoActual;
      GUILayout.Label("La caravana está en " + (actual != null ? actual.posXNodo + "," + actual.posYNodo + " (" + EstudioCatalogo.NombreTipoNodo(actual.tipoNodo) + ")" : "?"), estNormal);
      if (cm.MoviendoCaravana)
      {
        GUILayout.Label("Viajando...", estChico);
        return;
      }

      List<Nodo> vecinos = EstudioCampania.Vecinos();
      if (vecinos.Count == 0)
      {
        GUILayout.Label("No hay caminos desde acá.", estChico);
        return;
      }

      scrollVecinos = GUILayout.BeginScrollView(scrollVecinos, GUILayout.Height(Mathf.Min(320f, 40f * vecinos.Count + 10f)));
      foreach (Nodo n in vecinos)
      {
        GUILayout.BeginHorizontal();
        string tipo = n.revelado ? EstudioCatalogo.NombreTipoNodo(n.tipoNodo) : "sin revelar";
        GUILayout.Label(n.posXNodo + "," + n.posYNodo + " · " + tipo, estNormal, GUILayout.Width(220));
        if (tipoDestinoVivo > 0 && GUILayout.Button("Convertir", estBotonChico, GUILayout.Width(80)))
        {
          EstudioCampania.ConvertirNodo(n, tipoDestinoVivo);
        }

        if (GUILayout.Button("Viajar", estBotonChico, GUILayout.Width(70)))
        {
          c.ViajarA(n, tipoDestinoVivo, 0, "");
        }

        GUILayout.EndHorizontal();
      }

      GUILayout.EndScrollView();
    }

    void CampaniaEventos(CampaignManager cm)
    {
      if (cm == null)
      {
        return;
      }

      GUILayout.Label("Ahora: abre el evento en el acto. Al llegar: sale en el próximo nodo de evento (con Viajar, el destino se vuelve nodo de evento si elegís ese tipo).", estChico);
      ListaEventos(Mathf.Max(200f, Screen.height / escala - 330f), ev =>
      {
        if (GUILayout.Button("Ahora", estBotonChico, GUILayout.Width(60)) && !EstudioCampania.EventoAbierto(cm))
        {
          cm.EmpezarEvento(ev.id);
        }

        if (GUILayout.Button("Al llegar", estBotonChico, GUILayout.Width(75)))
        {
          EstudioCampania.ForzarProximoEvento(ev.id);
          if (tipoDestinoVivo == 0)
          {
            tipoDestinoVivo = 2;
          }
        }
      });
    }
  }
}
#endif
