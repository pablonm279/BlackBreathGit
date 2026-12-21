// Simulador de balance - El Aliento Negro
// Corre muchas batallas de un mismo escenario y junta métricas.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Globalization;
  using System.Linq;
  using System.Text;

  /// <summary>Un escenario: qué héroes contra qué enemigos (ids del export), con opciones de batalla.</summary>
  public class Escenario
  {
    public string Nombre = "";
    public readonly List<string> Heroes = new List<string>();
    public readonly List<string> Enemigos = new List<string>();
    public readonly List<string> Refuerzos = new List<string>();
    public OpcionesBatalla Opciones = new OpcionesBatalla();

    /// <summary>"Rufián con Mazo x3, Rufián con Ballesta" -> lista de ids.</summary>
    public static List<string> Expandir(string lista)
    {
      var r = new List<string>();
      if (string.IsNullOrWhiteSpace(lista)) return r;
      foreach (string parte in lista.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
      {
        string p = parte.Trim();
        int n = 1;
        int i = p.LastIndexOf(" x", StringComparison.OrdinalIgnoreCase);
        if (i > 0 && int.TryParse(p.Substring(i + 2), out int k)) { n = k; p = p.Substring(0, i).Trim(); }
        for (int j = 0; j < n; j++) r.Add(p);
      }

      return r;
    }
  }

  public class EstadisticaUnidad
  {
    public string Nombre;
    public int Lado;
    public int Apariciones;
    public int Caidas;
    public double Danio, DanioRecibido, Curacion, Bajas;
    public readonly Dictionary<string, double> DanioHab = new Dictionary<string, double>();
    public readonly Dictionary<string, double> UsosHab = new Dictionary<string, double>();
  }

  public class ResultadoLote
  {
    public Escenario Escenario;
    public int Batallas, Victorias, Derrotas, Cortes;
    public double Rondas, VidaPerdidaHeroesPct, HeroesCaidos;
    public readonly List<int> RondasPorBatalla = new List<int>();
    public readonly Dictionary<string, EstadisticaUnidad> Unidades = new Dictionary<string, EstadisticaUnidad>();
    public readonly HashSet<string> Avisos = new HashSet<string>();
    public string LogEjemplo;

    public double PctVictoria => Batallas == 0 ? 0 : 100.0 * Victorias / Batallas;
  }

  public static class SimLote
  {
    /// <summary>Corre n batallas. semilla fija = resultados repetibles.</summary>
    public static ResultadoLote Correr(DatosJuego datos, Escenario esc, int n, ulong semilla = 12345, bool guardarLogPrimera = false)
    {
      var res = new ResultadoLote { Escenario = esc };
      var cache = new Dictionary<string, List<DatosUnidad>>(StringComparer.OrdinalIgnoreCase);
      var elegir = new SimRng(semilla ^ 0x5DEECE66DUL);
      for (int i = 0; i < n; i++)
      {
        var op = esc.Opciones;
        bool log = guardarLogPrimera && i == 0;
        var opi = Clonar(op);
        opi.Registro = log;
        var b = new SimBatalla(semilla + (ulong)i * 7919UL, opi, datos);
        var heroes = new List<SimUnidad>();
        foreach (string id in esc.Heroes)
        {
          DatosUnidad d = Elegir(datos, id, res, cache, elegir);
          if (d == null) continue;
          SimUnidad u = b.Agregar(d, 2);
          if (u != null) heroes.Add(u);
        }

        foreach (string id in esc.Enemigos)
        {
          DatosUnidad d = Elegir(datos, id, res, cache, elegir);
          if (d != null) b.Agregar(d, 1);
        }

        foreach (string id in esc.Refuerzos)
        {
          DatosUnidad d = Elegir(datos, id, res, cache, elegir);
          if (d != null) b.Agregar(d, 1, 0, 0, true);
        }

        int r = b.Jugar();
        res.Batallas++;
        if (r == 1) res.Victorias++;
        else if (r == 0) res.Derrotas++;
        else res.Cortes++;
        res.Rondas += b.Ronda;
        res.RondasPorBatalla.Add(b.Ronda);
        double perdida = 0;
        foreach (SimUnidad h in heroes)
        {
          perdida += 1 - Math.Max(0, h.HP) / Math.Max(1, h.Datos.S("mod_maxHP", h.HPMax));
          if (!h.Viva) res.HeroesCaidos++;
        }

        if (heroes.Count > 0) res.VidaPerdidaHeroesPct += 100 * perdida / heroes.Count;
        foreach (SimUnidad u in b.Unidades) Acumular(res, u);
        foreach (string a in b.Avisos) res.Avisos.Add(a);
        if (log) res.LogEjemplo = b.Log?.ToString();
      }

      return res;
    }

    static DatosUnidad Elegir(DatosJuego datos, string id, ResultadoLote res, Dictionary<string, List<DatosUnidad>> cache, SimRng rng)
    {
      if (!cache.TryGetValue(id, out var l)) cache[id] = l = Candidatos(datos, id);
      if (l.Count == 0)
      {
        res.Avisos.Add("No existe en los datos: " + id);
        return null;
      }

      return l.Count == 1 ? l[0] : l[rng.Rango(0, l.Count)];
    }

    static OpcionesBatalla Clonar(OpcionesBatalla o)
    {
      return new OpcionesBatalla
      {
        MaxRondas = o.MaxRondas, Clima = o.Clima, Noche = o.Noche, TormentaNieve = o.TormentaNieve, RecargasInicialesIA = o.RecargasInicialesIA,
        RondaRefuerzos = o.RondaRefuerzos, ValentiaGlobal = o.ValentiaGlobal, Registro = o.Registro, TipoEmboscada = o.TipoEmboscada, Esperanza = o.Esperanza, TierAlientoNegro = o.TierAlientoNegro
      };
    }

    /// <summary>
    /// Busca por id o nombre. Los héroes se exportan en varias muestras (Clase1_N3_s1, _s2...): pedir "Clase1_N3"
    /// elige una muestra al azar en cada batalla, así la variación de atributos del juego entra en los resultados.
    /// </summary>
    public static List<DatosUnidad> Candidatos(DatosJuego datos, string id)
    {
      var r = new List<DatosUnidad>();
      if (datos.PorId.TryGetValue(id.Trim(), out DatosUnidad exacto)) { r.Add(exacto); return r; }
      string pref = id.Trim() + "_";
      foreach (DatosUnidad u in datos.Unidades)
      {
        if (u.Id.StartsWith(pref, StringComparison.OrdinalIgnoreCase))
        {
          string resto = u.Id.Substring(pref.Length);
          if (resto.StartsWith("s", StringComparison.OrdinalIgnoreCase) && int.TryParse(resto.Substring(1), out _)) r.Add(u);
        }
      }

      if (r.Count == 0)
      {
        DatosUnidad d = datos.Buscar(id);
        if (d != null) r.Add(d);
      }

      return r;
    }

    static void Acumular(ResultadoLote res, SimUnidad u)
    {
      string clave = (u.Lado == 2 ? "H: " : "E: ") + u.Nombre;
      if (!res.Unidades.TryGetValue(clave, out var e)) res.Unidades[clave] = e = new EstadisticaUnidad { Nombre = u.Nombre, Lado = u.Lado };
      e.Apariciones++;
      if (!u.Viva) e.Caidas++;
      e.Danio += u.DanioHecho;
      e.DanioRecibido += u.DanioRecibido;
      e.Curacion += u.CuracionHecha;
      e.Bajas += u.Bajas;
      foreach (var kv in u.DanioPorHabilidad) { e.DanioHab.TryGetValue(kv.Key, out double x); e.DanioHab[kv.Key] = x + kv.Value; }
      foreach (var kv in u.UsosHabilidad) { e.UsosHab.TryGetValue(kv.Key, out double x); e.UsosHab[kv.Key] = x + kv.Value; }
    }

    // ---------- Reportes ----------
    static string F(double x, int dec = 1)
    {
      return x.ToString("F" + dec, CultureInfo.InvariantCulture);
    }

    public static string Reporte(ResultadoLote r)
    {
      var sb = new StringBuilder();
      int n = Math.Max(1, r.Batallas);
      sb.AppendLine("## " + (r.Escenario.Nombre.Length > 0 ? r.Escenario.Nombre : "Escenario"));
      sb.AppendLine("Héroes: " + string.Join(", ", r.Escenario.Heroes));
      sb.AppendLine("Enemigos: " + string.Join(", ", r.Escenario.Enemigos) + (r.Escenario.Refuerzos.Count > 0 ? " + refuerzos: " + string.Join(", ", r.Escenario.Refuerzos) : ""));
      sb.AppendLine();
      sb.AppendLine("Batallas: " + r.Batallas + " | Victoria: " + F(r.PctVictoria) + "% | Derrota: " + F(100.0 * r.Derrotas / n) + "% | Corte por rondas: " + F(100.0 * r.Cortes / n) + "%");
      var orden = r.RondasPorBatalla.OrderBy(x => x).ToList();
      double mediana = orden.Count > 0 ? orden[orden.Count / 2] : 0;
      sb.AppendLine("Rondas: media " + F(r.Rondas / n) + ", mediana " + F(mediana, 0) + " | Vida perdida por héroe: " + F(r.VidaPerdidaHeroesPct / n) + "% | Héroes caídos por batalla: " + F(r.HeroesCaidos / n, 2));
      sb.AppendLine();
      sb.AppendLine("| Unidad | Daño/batalla | Recibido/batalla | Curación | Bajas | Cae % | Habilidades (usos/batalla, daño/uso) |");
      sb.AppendLine("|---|---|---|---|---|---|---|");
      foreach (var e in r.Unidades.Values.OrderByDescending(x => x.Lado).ThenByDescending(x => x.Danio))
      {
        double ap = Math.Max(1, e.Apariciones);
        var habs = e.UsosHab.OrderByDescending(x => x.Value).Select(kv =>
        {
          e.DanioHab.TryGetValue(kv.Key, out double d);
          return kv.Key + " " + F(kv.Value / ap) + (d > 0 ? " (" + F(d / Math.Max(1, kv.Value)) + ")" : "");
        });
        sb.AppendLine("| " + (e.Lado == 2 ? "🛡 " : "") + e.Nombre + (e.Apariciones > r.Batallas ? " (x" + F(e.Apariciones / (double)n, 0) + ")" : "") +
          " | " + F(e.Danio / ap) + " | " + F(e.DanioRecibido / ap) + " | " + F(e.Curacion / ap) + " | " + F(e.Bajas / ap, 2) +
          " | " + F(100 * e.Caidas / ap, 0) + " | " + string.Join(", ", habs) + " |");
      }

      if (r.Avisos.Count > 0)
      {
        sb.AppendLine();
        sb.AppendLine("Avisos: " + string.Join("; ", r.Avisos.OrderBy(x => x)));
      }

      return sb.ToString();
    }

    /// <summary>
    /// Barrido de enemigos: el mismo grupo de héroes contra "cantidad" copias de cada enemigo.
    /// Sirve para ver qué enemigos pegan más (o menos) de lo que su tier sugiere.
    /// </summary>
    public static string BarridoEnemigos(DatosJuego datos, IList<string> heroes, int cantidad, int n, ulong semilla = 777, Action<float> progreso = null)
    {
      var filas = new List<(DatosUnidad u, ResultadoLote r, bool completo)>();
      var enemigos = datos.Unidades.Where(x => x.Tipo == "enemigo").ToList();
      for (int i = 0; i < enemigos.Count; i++)
      {
        DatosUnidad e = enemigos[i];
        progreso?.Invoke(i / (float)Math.Max(1, enemigos.Count));
        var esc = new Escenario { Nombre = e.Nombre };
        esc.Heroes.AddRange(heroes);
        for (int k = 0; k < cantidad; k++) esc.Enemigos.Add(e.Id.Length > 0 ? e.Id : e.Nombre);
        ResultadoLote r = Correr(datos, esc, n, semilla);
        bool completo = e.Habilidades.All(h => SimFabrica.EstaModelado(h.Tipo) || SimFabrica.EsIgnorable(h.Tipo));
        filas.Add((e, r, completo));
      }

      progreso?.Invoke(1);
      var sb = new StringBuilder();
      sb.AppendLine("## Barrido de enemigos: " + string.Join(", ", heroes) + " contra " + cantidad + " copias de cada uno (" + n + " batallas c/u)");
      sb.AppendLine();
      sb.AppendLine("Dificultad = vida perdida por héroe (%) + 100 x héroes caídos por batalla. ⚠ = tiene habilidades sin modelo (resultado poco fiable).");
      sb.AppendLine();
      sb.AppendLine("| Enemigo | Tier | Origen | Victoria % | Vida perdida % | Caídos | Rondas | Dificultad | vs media del tier |");
      sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
      double Dif((DatosUnidad u, ResultadoLote r, bool completo) f)
      {
        int nb = Math.Max(1, f.r.Batallas);
        return f.r.VidaPerdidaHeroesPct / nb + 100.0 * f.r.HeroesCaidos / nb;
      }

      var mediaTier = filas.Where(f => f.completo).GroupBy(f => f.u.Tier).ToDictionary(g => g.Key, g => g.Average(Dif));
      foreach (var f in filas.OrderBy(f => f.u.Tier).ThenByDescending(Dif))
      {
        int nb = Math.Max(1, f.r.Batallas);
        double d = Dif(f);
        string rel = mediaTier.TryGetValue(f.u.Tier, out double m) && m > 0 ? (d / m * 100 - 100).ToString("+0;-0", CultureInfo.InvariantCulture) + "%" : "";
        sb.AppendLine("| " + (f.completo ? "" : "⚠ ") + f.u.Nombre + " | " + f.u.Tier + " | " + f.u.Origen + " | " + F(f.r.PctVictoria) + " | " +
          F(f.r.VidaPerdidaHeroesPct / nb) + " | " + F(f.r.HeroesCaidos / nb, 2) + " | " + F(f.r.Rondas / nb) + " | " + F(d) + " | " + rel + " |");
      }

      return sb.ToString();
    }

    public static string ReporteCobertura(DatosJuego datos)
    {
      var filas = SimFabrica.Cobertura(datos);
      var sb = new StringBuilder();
      sb.AppendLine("| Estado | Habilidad | Usada por |");
      sb.AppendLine("|---|---|---|");
      foreach (var f in filas) sb.AppendLine("| " + f.Estado + " | " + f.Tipo + " | " + f.Usuarios + " |");
      int mod = filas.Count(f => f.Estado == "modelada"), des = filas.Count(f => f.Estado == "desactualizada"), sin = filas.Count(f => f.Estado == "sin modelo");
      if (datos.Scripts.Count > 0)
      {
        sb.AppendLine();
        sb.AppendLine("Núcleo de reglas:");
        foreach (var a in SimReglas.Archivos)
        {
          datos.Scripts.TryGetValue(a.Ruta, out string h);
          string estado = string.IsNullOrEmpty(h) ? "sin dato" : h == a.Hash ? "al día" : "CAMBIÓ: revisar " + a.Cubre;
          sb.AppendLine("- " + a.Ruta + ": " + estado);
        }
      }

      var clases = SimFabrica.CoberturaClases(datos);
      if (clases.Count > 0)
      {
        sb.AppendLine();
        sb.AppendLine("Pasivas de clase:");
        foreach (string l in clases) sb.AppendLine(l);
      }

      sb.Insert(0, "Modeladas: " + mod + " | Desactualizadas: " + des + " | Sin modelo: " + sin + " | Ignoradas: " + filas.Count(f => f.Estado == "ignorada") + "\n\n");
      return sb.ToString();
    }

    public static string CsvLinea(ResultadoLote r)
    {
      int n = Math.Max(1, r.Batallas);
      return string.Join(",", Q(r.Escenario.Nombre), Q(string.Join(" + ", r.Escenario.Heroes)), Q(string.Join(" + ", r.Escenario.Enemigos)), r.Batallas,
        F(r.PctVictoria), F(100.0 * r.Derrotas / n), F(100.0 * r.Cortes / n), F(r.Rondas / n, 2), F(r.VidaPerdidaHeroesPct / n), F(r.HeroesCaidos / n, 2));
    }

    public const string CsvCabecera = "escenario,heroes,enemigos,batallas,victoria_pct,derrota_pct,corte_pct,rondas,vida_perdida_heroe_pct,heroes_caidos";

    static string Q(string s)
    {
      return "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
    }
  }
}
