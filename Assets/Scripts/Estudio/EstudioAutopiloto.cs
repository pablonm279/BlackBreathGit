#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Juega los turnos de los héroes como lo haría una persona: aprieta el botón de la habilidad y hace clic en
  /// el objetivo. Si hay guion, cada paso se ejecuta cuando le toca al actor indicado.
  /// La IA enemiga es la del juego.
  /// </summary>
  public class EstudioAutopiloto : MonoBehaviour
  {
    public static EstudioAutopiloto Instancia { get; private set; }

    public bool Libre;               // juega todos los héroes sin guion
    public float PausaEntreAcciones = 0.55f;
    public string Estado { get; private set; } = "";
    public int PasosPendientes => guion.Count;

    readonly List<EstudioAccion> guion = new List<EstudioAccion>();
    readonly List<string> motivos = new List<string>();
    Coroutine rutina;
    Unidad turnoUnidad;
    int turnoRonda = -1;
    int turnoIndice = -1;
    bool detenido = true;

    BattleManager BM => BattleManager.Instance;

    void Awake()
    {
      Instancia = this;
    }

    public void Configurar(EstudioEscena escena)
    {
      Detener();
      guion.Clear();
      if (escena == null)
      {
        return;
      }

      Libre = escena.autopiloto;
      if (escena.guion != null)
      {
        guion.AddRange(escena.guion.Where(a => a != null));
      }

      detenido = false;
      turnoUnidad = null;
      Estado = Libre ? "Autopiloto" : guion.Count > 0 ? "Guion" : "";
    }

    public void Detener()
    {
      detenido = true;
      if (rutina != null)
      {
        StopCoroutine(rutina);
        rutina = null;
      }

      EstudioBloqueoEntradaSuspension.Liberar();
    }

    public void Reanudar()
    {
      detenido = false;
    }

    void Update()
    {
      if (detenido || rutina != null || (!Libre && guion.Count == 0))
      {
        return;
      }

      BattleManager bm = BM;
      if (bm == null || !EstudioSpawner.BatallaEnCurso || EstudioDirector.Instancia == null
        || (EstudioDirector.Instancia.Fase != FaseEstudio.Batalla && EstudioDirector.Instancia.Fase != FaseEstudio.Campania))
      {
        return;
      }

      Unidad u = bm.unidadActiva;
      if (u == null || u.GetComponent<IAUnidad>() != null || !EstudioDados.EsHeroe(u) || u.HP_actual <= 0f)
      {
        return;
      }

      if (u == turnoUnidad && bm.RondaNro == turnoRonda && bm.indexTurno == turnoIndice)
      {
        return; // este turno ya se jugó (o se dejó a la persona)
      }

      EstudioAccion paso = BuscarPaso(u);
      if (paso == null && !Libre)
      {
        return; // turno para la persona
      }

      turnoUnidad = u;
      turnoRonda = bm.RondaNro;
      turnoIndice = bm.indexTurno;
      rutina = StartCoroutine(JugarTurno(u, paso));
    }

    EstudioAccion BuscarPaso(Unidad u)
    {
      foreach (EstudioAccion a in guion)
      {
        if (EsActor(u, a.actor))
        {
          return a;
        }
      }

      return null;
    }

    bool EsActor(Unidad u, string actor)
    {
      if (string.IsNullOrWhiteSpace(actor))
      {
        return false;
      }

      string a = actor.Trim().ToLowerInvariant();
      if (a.StartsWith("heroe", StringComparison.Ordinal) && int.TryParse(a.Substring(5), out int n))
      {
        IReadOnlyList<Unidad> heroes = EstudioDirector.Instancia != null ? EstudioDirector.Instancia.Heroes : null;
        return heroes != null && n >= 1 && n <= heroes.Count && heroes[n - 1] == u;
      }

      return EstudioMarcadores.Nombre(u).ToLowerInvariant().Contains(a)
        || (u.uNombre ?? "").ToLowerInvariant().Contains(a);
    }

    IEnumerator JugarTurno(Unidad u, EstudioAccion paso)
    {
      BattleManager bm = BM;
      Estado = "Turno de " + EstudioMarcadores.Nombre(u);
      yield return EsperarLibre(u, 6f);
      yield return new WaitForSecondsRealtime(PausaEntreAcciones);

      if (paso != null)
      {
        guion.Remove(paso);
        yield return EjecutarPaso(u, paso);
        yield return EsperarLibre(u, 15f);
        if (!Libre)
        {
          Terminar(u);
          rutina = null;
          yield break;
        }
      }

      HashSet<Habilidad> fallidas = new HashSet<Habilidad>();
      motivos.Clear();
      int acciones = 0;
      while (!detenido && acciones < 5 && bm.unidadActiva == u && u.HP_actual > 0f && EstudioSpawner.BatallaEnCurso)
      {
        bool hizo = false;
        yield return IntentarHabilidad(u, null, null, fallidas, r => hizo = r);
        if (!hizo)
        {
          yield return IntentarAvanzar(u, r => hizo = r);
        }

        if (!hizo)
        {
          break;
        }

        acciones++;
        yield return EsperarLibre(u, 15f);
        yield return new WaitForSecondsRealtime(PausaEntreAcciones);
      }

      if (acciones == 0)
      {
        string disponibles = string.Join(", ", u.GetComponents<Habilidad>().Where(h => h != null && !h.GetType().Name.StartsWith("REPRESENTACION", StringComparison.Ordinal))
          .Select(h => h.GetType().Name + "(AP" + h.costoAP + " CD" + h.cooldownActual + " V" + h.costoPM + ")"));
        Debug.Log("[Estudio] Autopiloto: " + EstudioMarcadores.Nombre(u) + " pasa sin actuar. AP " + u.ObtenerAPActual()
          + ", valentía " + u.ValentiaP_actual + ". Intentos: " + (motivos.Count > 0 ? string.Join("; ", motivos) : "ninguno")
          + ". Habilidades: " + disponibles);
      }

      Terminar(u);
      rutina = null;
    }

    void Terminar(Unidad u)
    {
      BattleManager bm = BM;
      if (!detenido && bm != null && bm.unidadActiva == u && EstudioSpawner.BatallaEnCurso)
      {
        bm.TerminarTurnoManual();
      }

      Estado = Libre ? "Autopiloto" : guion.Count > 0 ? "Guion (" + guion.Count + ")" : "";
    }

    IEnumerator EjecutarPaso(Unidad u, EstudioAccion paso)
    {
      BattleManager bm = BM;
      if (!string.IsNullOrWhiteSpace(paso.mover) && TryParsePos(paso.mover, out int mc, out int mf))
      {
        Casilla destino = bm.ladoB.ObtenerCasillaPorIndex(mc, mf);
        if (destino != null && destino.Presente == null)
        {
          Clic(destino);
          yield return EsperarLibre(u, 6f);
        }
      }

      Habilidad hab = BuscarHabilidad(u, paso.habilidad);
      if (hab == null)
      {
        Debug.LogWarning("[Estudio] Guion: " + EstudioMarcadores.Nombre(u) + " no tiene una habilidad que coincida con '" + paso.habilidad + "'.");
        yield break;
      }

      // El guion es para que la jugada salga: sin recarga y con el AP que haga falta.
      hab.cooldownActual = 0;
      if (!hab.tieneAPSuficientes(out _))
      {
        u.EstablecerAPActualA(Mathf.Max(Mathf.CeilToInt(u.ObtenerAPActual()), hab.costoAP));
      }

      if (hab.costoPM > 0 && u.ValentiaP_actual < hab.costoPM)
      {
        u.ValentiaP_actual = Mathf.Min(u.mod_maxValentiaP, hab.costoPM);
      }

      object objetivo = ResolverObjetivo(paso.objetivo);
      if (!string.IsNullOrWhiteSpace(paso.objetivo) && paso.objetivo.Trim().ToLowerInvariant() != "auto" && objetivo == null)
      {
        Debug.LogWarning("[Estudio] Guion: no hay nadie en '" + paso.objetivo + "'; se elige objetivo automático.");
      }

      int dado = ParsearDado(paso.dado);
      float inicio = EstudioMarcadores.Tiempo;
      yield return IntentarHabilidad(u, hab, objetivo, new HashSet<Habilidad>(), r =>
      {
        if (r)
        {
          // La jugada de guion es el momento elegido: el editor automático siempre la incluye.
          Marcador m = EstudioMarcadores.Registrar("guion", u, objetivo as Unidad, hab.nombre, 3);
          m.t = inicio + 0.8f;
        }
        else
        {
          Debug.LogWarning("[Estudio] Guion: no se pudo usar " + hab.GetType().Name + " de " + EstudioMarcadores.Nombre(u) + ".");
        }
      }, dado);
    }

    static int ParsearDado(string dado)
    {
      if (string.IsNullOrWhiteSpace(dado))
      {
        return 0;
      }

      string d = dado.Trim().ToLowerInvariant();
      if (d.StartsWith("crit", StringComparison.Ordinal)) return 20;
      if (d.StartsWith("fall", StringComparison.Ordinal) || d.StartsWith("pif", StringComparison.Ordinal)) return 1;
      return int.TryParse(d, out int n) ? Mathf.Clamp(n, 1, 20) : 0;
    }

    static bool TryParsePos(string texto, out int col, out int fila)
    {
      col = fila = 0;
      string[] partes = texto.Split(',');
      return partes.Length == 2 && int.TryParse(partes[0].Trim(), out col) && int.TryParse(partes[1].Trim(), out fila);
    }

    object ResolverObjetivo(string objetivo)
    {
      BattleManager bm = BM;
      if (string.IsNullOrWhiteSpace(objetivo) || objetivo.Trim().ToLowerInvariant() == "auto")
      {
        return null;
      }

      string o = objetivo.Trim().ToLowerInvariant();
      int dosPuntos = o.IndexOf(':');
      if (dosPuntos > 0 && TryParsePos(o.Substring(dosPuntos + 1), out int c, out int f))
      {
        LadoManager lado = o.StartsWith("enem", StringComparison.Ordinal) ? bm.ladoA : bm.ladoB;
        Casilla cas = lado.ObtenerCasillaPorIndex(c, f);
        if (cas == null)
        {
          return null;
        }

        Unidad enCasilla = cas.Presente != null ? cas.Presente.GetComponent<Unidad>() : null;
        return enCasilla != null ? (object)enCasilla : cas;
      }

      foreach (Unidad u in bm.lUnidadesTotal)
      {
        if (u != null && u.HP_actual > 0f && EstudioMarcadores.Nombre(u).ToLowerInvariant().Contains(o))
        {
          return u;
        }
      }

      return null;
    }

    static Habilidad BuscarHabilidad(Unidad u, string texto)
    {
      if (string.IsNullOrWhiteSpace(texto))
      {
        return null;
      }

      string t = texto.Trim().ToLowerInvariant();
      foreach (Habilidad h in u.GetComponents<Habilidad>())
      {
        if (h == null)
        {
          continue;
        }

        string visible = TRADU.i != null && !string.IsNullOrEmpty(h.nombre) ? TRADU.i.Traducir(h.nombre) : h.nombre ?? "";
        if (h.GetType().Name.ToLowerInvariant().Contains(t) || (h.nombre ?? "").ToLowerInvariant().Contains(t)
          || visible.ToLowerInvariant().Contains(t))
        {
          return h;
        }
      }

      return null;
    }

    static bool EsUsable(Unidad u, Habilidad h)
    {
      if (h == null || !h.enabled || h.GetType().Name.StartsWith("REPRESENTACION", StringComparison.Ordinal)
        || h.GetType().Name == "RetrasarTurno")
      {
        return false;
      }

      if (h.cooldownActual > 0)
      {
        return false;
      }

      if (h.costoPM > 0 && u.ValentiaP_actual < h.costoPM)
      {
        return false;
      }

      return h.tieneAPSuficientes(out _);
    }

    IEnumerator IntentarHabilidad(Unidad u, Habilidad forzada, object objetivoPedido, HashSet<Habilidad> fallidas, Action<bool> resultado, int dado = 0)
    {
      BattleManager bm = BM;
      List<Habilidad> candidatas = new List<Habilidad>();
      if (forzada != null)
      {
        candidatas.Add(forzada);
      }
      else
      {
        bool aliadoHerido = bm.ladoB.unidadesLado.Any(a => a != null && a.HP_actual > 0f && a.HP_actual < a.mod_maxHP * 0.45f);
        candidatas.AddRange(u.GetComponents<Habilidad>()
          .Where(h => !fallidas.Contains(h) && EsUsable(u, h))
          .OrderByDescending(h => (!h.esHostil && aliadoHerido ? 30 : 0) + (h.esHostil ? 10 : 0) + h.costoAP * 2 + (h.esZonal || h.enArea > 0 ? 3 : 0))
          .ThenBy(_ => UnityEngine.Random.value));
      }

      foreach (Habilidad hab in candidatas)
      {
        if (detenido || bm.unidadActiva != u)
        {
          break;
        }

        float apAntes = u.ObtenerAPActual();
        int cdAntes = hab.cooldownActual;
        Activar(hab);
        yield return null;
        yield return null;

        if (forzada != null && !(bm.HabilidadActiva == hab && bm.SeleccionandoObjetivo)
          && Mathf.Approximately(u.ObtenerAPActual(), apAntes) && hab.cooldownActual == cdAntes)
        {
          // El botón del juego la rechazó (provocación, posición, etc.): el guion la activa igual.
          Debug.Log("[Estudio] Guion: el juego rechazó " + hab.GetType().Name + (u.ObtenerFuenteProvocacionEnCurso() != null ? " (provocado)" : "")
            + "; se activa directamente.");
          bm.LimpiarSeleccionHabilidadActual();
          bm.bOcupado = false;
          hab.Activar();
          yield return null;
          yield return null;
        }

        bool usada = false;
        if (bm.HabilidadActiva == hab && bm.SeleccionandoObjetivo)
        {
          object objetivo = objetivoPedido;
          if (objetivo is Unidad pedido && !bm.lUnidadesPosiblesHabilidadActiva.Contains(pedido))
          {
            Debug.LogWarning("[Estudio] " + EstudioMarcadores.Nombre(pedido) + " no es un objetivo válido de " + hab.GetType().Name
              + " (válidos: " + string.Join(", ", bm.lUnidadesPosiblesHabilidadActiva.Where(x => x != null).Select(EstudioMarcadores.Nombre)) + "). Se elige otro.");
            objetivo = null;
          }

          objetivo ??= ElegirObjetivo(u, hab);
          if (objetivo != null)
          {
            if (dado > 0)
            {
              EstudioDados.ForzarProxima(u, dado);
            }

            Clic(objetivo);
            yield return new WaitForSecondsRealtime(0.25f);
            yield return EsperarLibre(u, 15f);
            usada = !Mathf.Approximately(u.ObtenerAPActual(), apAntes) || hab.cooldownActual != cdAntes;
          }

          if (!usada && bm.HabilidadActiva == hab)
          {
            bm.LimpiarSeleccionHabilidadActual();
          }

          if (!usada)
          {
            motivos.Add(hab.GetType().Name + (objetivo == null ? ": sin objetivo" : ": el clic no tuvo efecto"));
          }
        }
        else
        {
          yield return EsperarLibre(u, 10f);
          usada = !Mathf.Approximately(u.ObtenerAPActual(), apAntes) || hab.cooldownActual != cdAntes;
          if (!usada)
          {
            motivos.Add(hab.GetType().Name + ": no entró en selección");
          }
        }

        if (usada)
        {
          resultado?.Invoke(true);
          yield break;
        }

        if (dado > 0)
        {
          EstudioDados.Quitar(u); // la tirada pedida era para esta jugada, no para la siguiente
        }

        if (forzada != null)
        {
          Debug.LogWarning("[Estudio] " + hab.GetType().Name + " no se usó: AP " + u.ObtenerAPActual() + "/" + hab.costoAP
            + ", recarga " + hab.cooldownActual + ", seleccionando=" + bm.SeleccionandoObjetivo
            + ", valentía " + u.ValentiaP_actual + "/" + hab.costoPM
            + ", objetivos posibles " + bm.lUnidadesPosiblesHabilidadActiva.Count + ".");
        }

        fallidas.Add(hab);
      }

      resultado?.Invoke(false);
    }

    static void Activar(Habilidad hab)
    {
      BattleManager bm = BattleManager.Instance;
      foreach (BotonHabilidad b in FindObjectsByType<BotonHabilidad>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      {
        if (b != null && b.HabilidadRepresentada == hab)
        {
          using (new EstudioBloqueoEntradaSuspension())
          {
            b.ActivarHabilidad(false);
          }

          return;
        }
      }

      // Sin botón visible (HUD oculto o habilidad sin botón): se activa directo.
      bm.LimpiarSeleccionHabilidadActual();
      bm.bOcupado = false;
      hab.Activar();
    }

    object ElegirObjetivo(Unidad u, Habilidad hab)
    {
      BattleManager bm = BM;
      if (hab.poneTrampas || hab.poneObstaculo)
      {
        List<Casilla> casillas = hab.lCasillasafectadas.Where(c => c != null && (!hab.poneObstaculo || c.Presente == null)).ToList();
        if (casillas.Count == 0)
        {
          return null;
        }

        // Preferir casillas con enemigos cerca (frente enemigo).
        return casillas.OrderByDescending(c => c.Presente != null ? 2 : 0).ThenBy(_ => UnityEngine.Random.value).First();
      }

      List<Unidad> posibles = bm.lUnidadesPosiblesHabilidadActiva
        .Where(x => x != null && x.HP_actual > 0f && x.gameObject.activeInHierarchy)
        .Where(x => !hab.esHostil || x.ObtenerEstaEscondido() <= 0)
        .Where(x => !(hab.esMelee && x.estado_Volando))
        .ToList();
      if (posibles.Count == 0)
      {
        return null;
      }

      if (hab.esHostil)
      {
        return posibles.OrderBy(x => x.HP_actual).First();
      }

      return posibles.OrderBy(x => x.HP_actual / Mathf.Max(1f, x.mod_maxHP)).First();
    }

    IEnumerator IntentarAvanzar(Unidad u, Action<bool> resultado)
    {
      BattleManager bm = BM;
      Casilla actual = u.CasillaPosicion;
      if (actual == null || u.ObtenerAPActual() < 1f || actual.posX >= 3)
      {
        resultado(false);
        yield break;
      }

      // Solo casillas que el juego ya marcó como alcanzables este turno, más adelante y lo más derecho posible.
      List<Casilla> destinos = bm.lCasillasMovimiento
        .Where(c => c != null && c.Presente == null && c.posX > actual.posX && bm.ladoB.ObtenerCasillaPorIndex(c.posX, c.posY) == c)
        .OrderByDescending(c => c.posX).ThenBy(c => Mathf.Abs(c.posY - actual.posY))
        .Take(3).ToList();
      foreach (Casilla destino in destinos)
      {
        Clic(destino);
        yield return new WaitForSecondsRealtime(0.2f);
        yield return EsperarLibre(u, 6f);
        if (u.CasillaPosicion != actual)
        {
          resultado(true);
          yield break;
        }
      }

      resultado(false);
    }

    static void Clic(object objetivo)
    {
      using (new EstudioBloqueoEntradaSuspension())
      {
        if (objetivo is Unidad u)
        {
          // Fuera de la selección de objetivo, un clic en una unidad fija su ficha en pantalla: se evita.
          BattleManager bm = BattleManager.Instance;
          if (bm != null && bm.SeleccionandoObjetivo && bm.lUnidadesPosiblesHabilidadActiva.Contains(u))
          {
            u.OnMouseDown();
          }
        }
        else if (objetivo is Casilla c)
        {
          c.OnMouseDown();
        }
      }
    }

    IEnumerator EsperarLibre(Unidad u, float maximo)
    {
      BattleManager bm = BM;
      float limite = Time.realtimeSinceStartup + maximo;
      float libreDesde = -1f;
      while (Time.realtimeSinceStartup < limite && !detenido)
      {
        bool libre = bm != null && !bm.bOcupado && (u == null || !u.movimientoEnCurso) && !bm.HayContraataquesPendientes;
        if (libre)
        {
          if (libreDesde < 0f)
          {
            libreDesde = Time.realtimeSinceStartup;
          }
          else if (Time.realtimeSinceStartup - libreDesde > 0.3f)
          {
            yield break;
          }
        }
        else
        {
          libreDesde = -1f;
        }

        yield return null;
      }
    }
  }

  /// <summary>Levanta un momento el bloqueo de clics del panel para que el autopiloto pueda "hacer clic".</summary>
  public sealed class EstudioBloqueoEntradaSuspension : IDisposable
  {
    readonly bool estaba;

    public EstudioBloqueoEntradaSuspension()
    {
      estaba = EstudioBloqueoEntrada.Bloqueado;
      if (estaba)
      {
        EstudioBloqueoEntrada.Fijar(false);
      }
    }

    public void Dispose()
    {
      if (estaba)
      {
        EstudioBloqueoEntrada.Fijar(true);
      }
    }

    public static void Liberar()
    {
      EstudioBloqueoEntrada.Fijar(false);
    }
  }
}
#endif
