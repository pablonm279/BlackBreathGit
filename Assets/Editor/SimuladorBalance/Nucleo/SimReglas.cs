// Simulador de balance - El Aliento Negro
// Scripts del juego cuyas reglas están copiadas en el núcleo (SimBatalla, SimUnidad, SimHabilidad, SimIA).
// Si el hash del export no coincide, el reporte de cobertura avisa qué parte del núcleo revisar.
namespace SimBalance
{
  using System.Collections.Generic;

  public static class SimReglas
  {
    public class Archivo
    {
      public string Ruta;
      public string Hash;
      public string Cubre;
    }

    public static readonly List<Archivo> Archivos = new List<Archivo>
    {
      new Archivo { Ruta = "Assets/Scripts/Unidad.cs", Hash = "ca63395476fb", Cubre = "daño, armadura, resistencias, estados al iniciar turno, Valentía, defensa" },
      new Archivo { Ruta = "Assets/Scripts/BattleManager.cs", Hash = "9339754d405a", Cubre = "rondas, iniciativa, refuerzos, Valentía Global, fin de batalla" },
      new Archivo { Ruta = "Assets/Scripts/IAUnidad.cs", Hash = "c237d1c79e51", Cubre = "IA enemiga: elección de habilidad y movimiento" },
      new Archivo { Ruta = "Assets/Scripts/Habilidades/Habilidad.cs", Hash = "efcc59515cb7", Cubre = "tirada de ataque de héroes, esfuerzo, pifia" },
      new Archivo { Ruta = "Assets/Scripts/Habilidades/Habilidades IA/IAHabilidad.cs", Hash = "ec10f1c2bf11", Cubre = "tirada de ataque IA, objetivos y alcance" },
      new Archivo { Ruta = "Assets/Scripts/Estados.cs", Hash = "0710f50a779a", Cubre = "aplicación de estados" },
      new Archivo { Ruta = "Assets/Scripts/Buff.cs", Hash = "86fd943b5876", Cubre = "buffs y duraciones" },
      new Archivo { Ruta = "Assets/Scripts/TiradaDeDados.cs", Hash = "739230f10b0d", Cubre = "dados de daño" },
      new Archivo { Ruta = "Assets/Scripts/Habilidades/SuerteCombate.cs", Hash = "93e741f658ed", Cubre = "Buena/Mala Suerte" },
    };
  }
}
