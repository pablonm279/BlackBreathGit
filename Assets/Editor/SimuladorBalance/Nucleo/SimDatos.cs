// Simulador de balance - El Aliento Negro
// Datos exportados desde Unity (Herramientas > Simulador de balance > Exportar datos).
// Todo lo numérico viene del juego: stats de cada prefab y los campos de cada habilidad leídos por reflexión.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.IO;

  /// <summary>Números de una habilidad tal como los dejó su Awake (campos públicos, privados y constantes).</summary>
  public class DatosHabilidad
  {
    public string Tipo = "";          // nombre de la clase C# (p. ej. "IAGolpeMazoRufian")
    public string Base = "";          // "IAHabilidad" o "Habilidad"
    public string Hash = "";          // huella del script, para detectar cambios de lógica
    public int Nivel = 1;
    public readonly Dictionary<string, double> Num = new Dictionary<string, double>(StringComparer.Ordinal);
    public readonly Dictionary<string, string> Txt = new Dictionary<string, string>(StringComparer.Ordinal);

    public double N(string campo, double porDefecto)
    {
      return Num.TryGetValue(campo, out double v) ? v : porDefecto;
    }

    public int I(string campo, int porDefecto)
    {
      return Num.TryGetValue(campo, out double v) ? (int)Math.Round(v) : porDefecto;
    }

    public bool B(string campo, bool porDefecto)
    {
      return Num.TryGetValue(campo, out double v) ? v != 0 : porDefecto;
    }

    public string T(string campo, string porDefecto)
    {
      return Txt.TryGetValue(campo, out string v) ? v : porDefecto;
    }
  }

  public class DatosUnidad
  {
    public string Id = "";            // clave única: nombre del prefab o "Clase<id>_N<nivel>"
    public string Nombre = "";
    public string Tipo = "enemigo";   // "heroe" | "enemigo" | "aliado"
    public string Origen = "";        // zona / facción
    public int Clase;                 // héroes: 1..7
    public int Nivel = 1;
    public int Tier;                  // enemigos: costo de tier
    public bool Grande;
    public readonly Dictionary<string, double> Stats = new Dictionary<string, double>(StringComparer.Ordinal);
    public readonly List<string> Tags = new List<string>();
    public readonly List<DatosHabilidad> Habilidades = new List<DatosHabilidad>();
    public string ScriptUnidad = "";  // subclase de Unidad (EnemigoUnidadX, ClaseCaballero...)
    public string HashUnidad = "";

    public bool TieneHabilidad(string tipo)
    {
      foreach (DatosHabilidad h in Habilidades) if (h.Tipo == tipo) return true;
      return false;
    }

    public double S(string campo, double porDefecto = 0)
    {
      return Stats.TryGetValue(campo, out double v) ? v : porDefecto;
    }
  }

  public class DatosJuego
  {
    public string Fecha = "";
    public string VersionExportador = "";
    public readonly List<DatosUnidad> Unidades = new List<DatosUnidad>();
    public readonly Dictionary<string, DatosUnidad> PorId = new Dictionary<string, DatosUnidad>(StringComparer.OrdinalIgnoreCase);
    // Encuentros por zona (opcional): facciones y tiers que usa el generador del juego.
    public readonly List<Dictionary<string, object>> Zonas = new List<Dictionary<string, object>>();
    // Huella de los scripts de reglas del juego al exportar (ruta -> hash), para avisar si el núcleo quedó viejo.
    public readonly Dictionary<string, string> Scripts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public static DatosJuego CargarArchivo(string ruta)
    {
      return Cargar(File.ReadAllText(ruta));
    }

    public static DatosJuego Cargar(string json)
    {
      var raiz = SimJson.Parsear(json) as Dictionary<string, object>;
      if (raiz == null) throw new FormatException("El archivo de datos no es un objeto JSON.");
      var d = new DatosJuego
      {
        Fecha = SimJson.Txt(raiz, "fecha"),
        VersionExportador = SimJson.Txt(raiz, "version")
      };

      var scripts = SimJson.Obj(raiz, "scripts");
      if (scripts != null) foreach (var kv in scripts) d.Scripts[kv.Key] = kv.Value as string ?? "";

      foreach (object o in SimJson.Lst(raiz, "unidades"))
      {
        if (!(o is Dictionary<string, object> u)) continue;
        var du = new DatosUnidad
        {
          Id = SimJson.Txt(u, "id"),
          Nombre = SimJson.Txt(u, "nombre"),
          Tipo = SimJson.Txt(u, "tipo", "enemigo"),
          Origen = SimJson.Txt(u, "origen"),
          Clase = (int)SimJson.Num(u, "clase"),
          Nivel = (int)SimJson.Num(u, "nivel", 1),
          Tier = (int)SimJson.Num(u, "tier"),
          Grande = SimJson.Num(u, "grande") != 0,
          ScriptUnidad = SimJson.Txt(u, "script"),
          HashUnidad = SimJson.Txt(u, "hash")
        };
        var stats = SimJson.Obj(u, "stats");
        if (stats != null)
        {
          foreach (var kv in stats)
          {
            if (kv.Value is double x) du.Stats[kv.Key] = x;
            else if (kv.Value is bool b) du.Stats[kv.Key] = b ? 1 : 0;
          }
        }

        foreach (object t in SimJson.Lst(u, "tags"))
        {
          if (t is string s && s.Length > 0) du.Tags.Add(s);
        }

        foreach (object ho in SimJson.Lst(u, "habilidades"))
        {
          if (!(ho is Dictionary<string, object> h)) continue;
          var dh = new DatosHabilidad
          {
            Tipo = SimJson.Txt(h, "tipo"),
            Base = SimJson.Txt(h, "base"),
            Hash = SimJson.Txt(h, "hash"),
            Nivel = (int)SimJson.Num(h, "nivel", 1)
          };
          var campos = SimJson.Obj(h, "campos");
          if (campos != null)
          {
            foreach (var kv in campos)
            {
              if (kv.Value is double x) dh.Num[kv.Key] = x;
              else if (kv.Value is bool b) dh.Num[kv.Key] = b ? 1 : 0;
              else if (kv.Value is string s) dh.Txt[kv.Key] = s;
            }
          }

          du.Habilidades.Add(dh);
        }

        if (du.Id.Length == 0) du.Id = du.Nombre;
        d.Unidades.Add(du);
        d.PorId[du.Id] = du;
      }

      foreach (object z in SimJson.Lst(raiz, "zonas"))
      {
        if (z is Dictionary<string, object> zd) d.Zonas.Add(zd);
      }

      return d;
    }

    public DatosUnidad Buscar(string idONombre)
    {
      if (string.IsNullOrWhiteSpace(idONombre)) return null;
      if (PorId.TryGetValue(idONombre.Trim(), out DatosUnidad u)) return u;
      foreach (DatosUnidad x in Unidades)
      {
        if (string.Equals(x.Nombre, idONombre.Trim(), StringComparison.OrdinalIgnoreCase)) return x;
      }

      foreach (DatosUnidad x in Unidades)
      {
        if (x.Id.IndexOf(idONombre.Trim(), StringComparison.OrdinalIgnoreCase) >= 0
            || x.Nombre.IndexOf(idONombre.Trim(), StringComparison.OrdinalIgnoreCase) >= 0) return x;
      }

      return null;
    }

    /// <summary>El héroe exportado de esa clase con el nivel más cercano.</summary>
    public DatosUnidad Heroe(int clase, int nivel)
    {
      DatosUnidad mejor = null;
      int dist = int.MaxValue;
      foreach (DatosUnidad x in Unidades)
      {
        if (x.Tipo != "heroe" || x.Clase != clase) continue;
        int dd = Math.Abs(x.Nivel - nivel);
        if (dd < dist)
        {
          dist = dd;
          mejor = x;
        }
      }

      return mejor;
    }
  }

  /// <summary>Generador pseudoaleatorio con semilla (xorshift128+): la misma semilla repite la batalla.</summary>
  public sealed class SimRng
  {
    ulong a, b;

    public SimRng(ulong semilla)
    {
      a = semilla ^ 0x9E3779B97F4A7C15UL;
      b = (semilla * 0xBF58476D1CE4E5B9UL) ^ 0x94D049BB133111EBUL;
      if (a == 0 && b == 0) b = 1;
      for (int i = 0; i < 8; i++) Siguiente();
    }

    ulong Siguiente()
    {
      ulong x = a, y = b;
      a = y;
      x ^= x << 23;
      b = x ^ y ^ (x >> 17) ^ (y >> 26);
      return b + y;
    }

    /// <summary>Entero en [min, maxExclusivo), como UnityEngine.Random.Range(int,int).</summary>
    public int Rango(int min, int maxExclusivo)
    {
      if (maxExclusivo <= min) return min;
      return min + (int)(Siguiente() % (ulong)(maxExclusivo - min));
    }

    public double Valor()
    {
      return (Siguiente() >> 11) * (1.0 / 9007199254740992.0);
    }

    public int D20()
    {
      return Rango(1, 21);
    }

    public int Dados(int cantidad, int caras)
    {
      int r = 0;
      for (int i = 0; i < cantidad; i++) r += Rango(1, caras + 1);
      return r;
    }

    /// <summary>true con probabilidad pct/100 (tirada 1..100 &lt;= pct).</summary>
    public bool Pct(double pct)
    {
      return Rango(1, 101) <= pct;
    }
  }
}
