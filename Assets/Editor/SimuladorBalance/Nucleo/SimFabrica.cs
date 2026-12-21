// Simulador de balance - El Aliento Negro
// Crea las habilidades simuladas a partir del export y lleva la cobertura (qué está modelado y qué cambió).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Reflection;

  public static class SimFabrica
  {
    static readonly object gateRegistro = new object();
    static Dictionary<string, Type> modelos;
    static Dictionary<string, string> hashes;

    // Componentes auxiliares de UI. RetrasarTurno se desactiva en UIBotonesHabilidades.
    static readonly string[] IgnorarPrefijos = { "REPRESENTACION" };
    static readonly HashSet<string> Ignorar = new HashSet<string>
    {
      "DestruirObstaculo", "Escapar", "RetrasarTurno", "HabilidadRefPopup", "MarcaSiguesTuSim"
    };

    static void Construir()
    {
      lock (gateRegistro)
      {
        if (modelos != null) return;
      modelos = new Dictionary<string, Type>(StringComparer.Ordinal);
      hashes = new Dictionary<string, string>(StringComparer.Ordinal);
      foreach (Type t in TiposDelEnsamblado())
      {
        if (!typeof(SimHabilidad).IsAssignableFrom(t) || t.IsAbstract) continue;
        foreach (ModeloDeAttribute a in t.GetCustomAttributes(typeof(ModeloDeAttribute), false))
        {
          modelos[a.TipoJuego] = t;
          hashes[a.TipoJuego] = a.Hash ?? "";
        }
      }
    }

    }

    static bool clasesRegistradas;

    /// <summary>Tipos de este ensamblado (en Unity es el de Editor: si algún tipo no carga, se usan los que sí).</summary>
    static IEnumerable<Type> TiposDelEnsamblado()
    {
      try
      {
        return typeof(SimFabrica).Assembly.GetTypes();
      }
      catch (ReflectionTypeLoadException e)
      {
        return e.Types.Where(t => t != null);
      }
    }

    /// <summary>Registra las clases marcadas con [PasivaDeClase(id)].</summary>
    public static void AsegurarRegistroClases()
    {
      lock (gateRegistro)
      {
        if (clasesRegistradas) return;
      clasesRegistradas = true;
      foreach (Type t in TiposDelEnsamblado())
      {
        if (!typeof(SimHabilidad).IsAssignableFrom(t) || t.IsAbstract) continue;
        foreach (PasivaDeClaseAttribute a in t.GetCustomAttributes(typeof(PasivaDeClaseAttribute), false))
        {
          Type tipo = t;
          SimClases.Registrar(a.Clase, () => (SimHabilidad)Activator.CreateInstance(tipo));
        }
      }
    }

    }

    /// <summary>Pasivas de clase: compara el hash del script de la clase (ClaseCaballero...) con el del modelo.</summary>
    public static List<string> CoberturaClases(DatosJuego datos)
    {
      var r = new List<string>();
      var vistos = new HashSet<string>();
      foreach (Type t in TiposDelEnsamblado())
      {
        foreach (PasivaDeClaseAttribute a in t.GetCustomAttributes(typeof(PasivaDeClaseAttribute), false))
        {
          string clave = a.Script + "|" + a.Hash;
          if (!vistos.Add(clave)) continue;
          DatosUnidad u = datos.Unidades.FirstOrDefault(x => x.Tipo == "heroe" && x.ScriptUnidad == a.Script);
          string estado = u == null || u.HashUnidad.Length == 0 ? "sin dato" : u.HashUnidad == a.Hash ? "al día" : "CAMBIÓ: revisar pasivas de " + a.Script;
          r.Add("- " + a.Script + " (clase " + a.Clase + "): " + estado);
        }
      }

      // Clases jugables exportadas sin pasivas modeladas.
      foreach (var g in datos.Unidades.Where(x => x.Tipo == "heroe").GroupBy(x => x.Clase))
      {
        AsegurarRegistroClases();
        if (!SimClases.Pasivas.ContainsKey(g.Key)) r.Add("- " + g.First().ScriptUnidad + " (clase " + g.Key + "): pasivas de clase sin modelo");
      }

      return r;
    }

    public static bool EstaModelado(string tipoJuego)
    {
      Construir();
      return modelos.ContainsKey(tipoJuego);
    }

    public static bool EsIgnorable(string tipoJuego)
    {
      if (Ignorar.Contains(tipoJuego)) return true;
      foreach (string p in IgnorarPrefijos)
      {
        if (tipoJuego.StartsWith(p, StringComparison.Ordinal)) return true;
      }

      return false;
    }

    /// <summary>Hash del script con el que se escribió el modelo ("" si no se registró).</summary>
    public static string HashModelo(string tipoJuego)
    {
      Construir();
      return hashes.TryGetValue(tipoJuego, out string h) ? h : "";
    }

    public static void CrearHabilidades(SimBatalla b, SimUnidad u)
    {
      Construir();
      foreach (DatosHabilidad d in u.Datos.Habilidades)
      {
        SimHabilidad h;
        if (modelos.TryGetValue(d.Tipo, out Type t))
        {
          h = (SimHabilidad)Activator.CreateInstance(t);
        }
        else
        {
          if (!EsIgnorable(d.Tipo)) b.Avisos.Add("Sin modelo: " + d.Tipo + " (" + u.Nombre + ")");
          h = new SimHabilidadSinModelo();
        }

        h.Duenio = u;
        h.Batalla = b;
        h.D = d;
        h.Tipo = d.Tipo;
        h.Nivel = Math.Max(1, d.Nivel);
        h.Configurar();
        u.Habilidades.Add(h);
      }

      // Pasivas de clase que el juego implementa en la subclase de Unidad.
      SimClases.AgregarPasivasDeClase(b, u);
    }

    /// <summary>Caballero (Coraje Inquebrantable): su Valentía no baja de 0.</summary>
    public static bool ValentiaNoNegativa(SimUnidad u)
    {
      return u.EsHeroe && u.Datos.Clase == 1;
    }

    public class FilaCobertura
    {
      public string Tipo;
      public string Usuarios;
      public string Estado;        // "modelada", "desactualizada", "sin modelo", "ignorada"
      public string HashJuego;
      public string HashModelo;
    }

    /// <summary>Lista cada habilidad exportada con su estado de modelado.</summary>
    public static List<FilaCobertura> Cobertura(DatosJuego datos)
    {
      Construir();
      var porTipo = new Dictionary<string, FilaCobertura>();
      var usuarios = new Dictionary<string, SortedSet<string>>();
      foreach (DatosUnidad u in datos.Unidades)
      {
        foreach (DatosHabilidad h in u.Habilidades)
        {
          if (!usuarios.TryGetValue(h.Tipo, out var set)) usuarios[h.Tipo] = set = new SortedSet<string>();
          set.Add(u.Tipo == "heroe" ? "Clase " + u.Clase : u.Nombre);
          if (porTipo.ContainsKey(h.Tipo)) continue;
          string estado;
          string hm = HashModelo(h.Tipo);
          if (EstaModelado(h.Tipo)) estado = hm.Length > 0 && h.Hash.Length > 0 && hm != h.Hash ? "desactualizada" : "modelada";
          else if (EsIgnorable(h.Tipo)) estado = "ignorada";
          else estado = "sin modelo";
          porTipo[h.Tipo] = new FilaCobertura { Tipo = h.Tipo, Estado = estado, HashJuego = h.Hash, HashModelo = hm };
        }
      }

      foreach (var kv in porTipo) kv.Value.Usuarios = string.Join(", ", usuarios[kv.Key]);
      return porTipo.Values.OrderBy(f => f.Estado == "modelada" ? 2 : f.Estado == "ignorada" ? 3 : f.Estado == "desactualizada" ? 0 : 1)
        .ThenBy(f => f.Tipo).ToList();
    }
  }
}
