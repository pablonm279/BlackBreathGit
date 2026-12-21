// Simulador de balance - El Aliento Negro
// Pasivas que el juego implementa en la subclase de Unidad de cada clase (ClaseCaballero, ...),
// no como componente Habilidad. Se agregan acá como habilidades pasivas.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;

  /// <summary>Pasiva que el juego implementa en la subclase de Unidad de la clase (no es un componente Habilidad).</summary>
  [AttributeUsage(AttributeTargets.Class)]
  public sealed class PasivaDeClaseAttribute : Attribute
  {
    public readonly int Clase;
    public string Hash { get; set; } = "";
    public string Script { get; set; } = "";
    public PasivaDeClaseAttribute(int clase)
    {
      Clase = clase;
    }
  }

  public static class SimClases
  {
    /// <summary>Fábricas de pasivas por IDClase. Cada archivo de clase se registra en su constructor estático.</summary>
    public static readonly Dictionary<int, List<Func<SimHabilidad>>> Pasivas = new Dictionary<int, List<Func<SimHabilidad>>>();

    public static void Registrar(int clase, Func<SimHabilidad> fabrica)
    {
      if (!Pasivas.TryGetValue(clase, out var l)) Pasivas[clase] = l = new List<Func<SimHabilidad>>();
      l.Add(fabrica);
    }

    public static void AgregarPasivasDeClase(SimBatalla b, SimUnidad u)
    {
      if (!u.EsHeroe) return;
      SimFabrica.AsegurarRegistroClases();
      if (!Pasivas.TryGetValue(u.Datos.Clase, out var l)) return;
      foreach (var f in l)
      {
        SimHabilidad h = f();
        h.Duenio = u;
        h.Batalla = b;
        h.D = new DatosHabilidad { Tipo = h.GetType().Name, Base = "Clase" };
        h.Tipo = h.D.Tipo;
        h.Configurar();
        u.Habilidades.Add(h);
      }
    }
  }
}
