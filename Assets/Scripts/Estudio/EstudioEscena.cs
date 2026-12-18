#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Montaje completo de una batalla del Estudio. Se guarda como JSON (JsonUtility) y es el mismo
  /// formato que usan los agentes para pedir videos.
  /// </summary>
  [Serializable]
  public class EstudioEscena
  {
    public string titulo = "Escena nueva";
    public string descripcion = "";

    // Escenario
    public int zona = 1;              // 1 Bosque Angustiante, 2 Paso Vientohelado, 3 Nedukazal
    public bool subterraneo;          // fondo y reglas de combate subterráneo
    public int clima = 1;             // CampaignManager.intTipoClima (1 despejado ... 12)
    public int emboscada;             // 0 normal, 1 emboscada enemiga, 2 despliegue manual, 3 defensa de caravana
    public int fondo = -1;            // -1 al azar; si no, índice dentro de los fondos de la zona
    public bool quitarObstaculos = true;
    public bool saltarIntro = true;
    public int semilla;               // 0 = al azar; otro valor repite la batalla
    public int rondasRefuerzo = 2;    // ronda en la que empiezan a entrar los refuerzos enemigos
    public bool recargasIniciales;    // false = todas las habilidades listas desde el primer turno (el juego sortea recargas)
    public float velocidad = 1f;      // escala de tiempo inicial

    public List<EstudioHeroe> heroes = new List<EstudioHeroe>();
    public List<EstudioEnemigo> enemigos = new List<EstudioEnemigo>();
    public List<EstudioMiliciano> milicianos = new List<EstudioMiliciano>();

    // Control
    public bool autopiloto;           // los héroes juegan solos (la IA enemiga ya es la del juego)
    public string suerteHeroes = "normal";   // normal | maxima | minima
    public string suerteEnemigos = "normal"; // normal | maxima | minima
    public List<EstudioAccion> guion = new List<EstudioAccion>();

    public EstudioGrabacion grabacion = new EstudioGrabacion();

    // Modo: "batalla" arma un combate; "campania" deja la caravana en el mapa con la situación pedida.
    public string modo = "batalla";
    public EstudioViaje campania = new EstudioViaje();

    public bool EsCampania => string.Equals(modo, "campania", StringComparison.OrdinalIgnoreCase)
      || string.Equals(modo, "campaña", StringComparison.OrdinalIgnoreCase);

    public static EstudioEscena EjemploCampania()
    {
      EstudioEscena e = new EstudioEscena
      {
        titulo = "Caravana bajo la nieve",
        descripcion = "La caravana cruza el Paso de noche, con nieve, y encuentra un evento.",
        modo = "campania",
        zona = 2,
        clima = 4
      };
      e.campania.hora = 21f;
      e.campania.pasos.Add(new EstudioPasoViaje { accion = "viajar", destino = "auto", tipoNodo = 2 });
      return e;
    }

    public static EstudioEscena Ejemplo()
    {
      EstudioEscena e = new EstudioEscena
      {
        titulo = "Ejemplo: Duelista contra lobos",
        zona = 1,
        clima = 3
      };
      e.heroes.Add(new EstudioHeroe { clase = 6, nivel = 6, columna = 3, fila = 3 });
      e.heroes.Add(new EstudioHeroe { clase = 1, nivel = 6, columna = 3, fila = 2 });
      e.heroes.Add(new EstudioHeroe { clase = 3, nivel = 6, columna = 1, fila = 3 });
      return e;
    }

    public EstudioEscena Clonar()
    {
      return JsonUtility.FromJson<EstudioEscena>(JsonUtility.ToJson(this));
    }
  }

  [Serializable]
  public class EstudioHeroe
  {
    public int clase = 1;             // 1 Caballero, 2 Explorador, 3 Purificadora, 4 Acechador, 5 Canalizador, 6 Duelista, 7 Alabardero
    public int nivel = 5;
    public int apariencia = -1;       // -1 base; 0..n apariencias alternativas de la clase
    public string nombre = "";        // vacío = nombre al azar del juego
    public int columna = 2;           // 1 retaguardia .. 3 frente
    public int fila;                  // 0 = al azar; 1..5
    public float vida = 1f;           // fracción de la vida máxima
    public bool todasLasHabilidades = true;
    public int nivelHabilidades = 1;  // nivel con el que se otorgan si todasLasHabilidades
    public List<EstudioHabilidad> habilidades = new List<EstudioHabilidad>();
    public bool sinCooldown;
    public bool actuaPrimero;         // juega antes que todos en la primera ronda (útil para jugadas de guion)
  }

  [Serializable]
  public class EstudioHabilidad
  {
    public int slot = 1;              // 1..10, el orden de la clase
    public int nivel = 1;
  }

  [Serializable]
  public class EstudioEnemigo
  {
    public string prefab = "";        // nombre del prefab (ver catálogo del Estudio)
    public int columna;               // 0 = la que elija el juego; 1 retaguardia .. 3 frente
    public int fila;                  // 0 = al azar; 1..5
    public bool refuerzo;             // entra como refuerzo
    public float vida = 1f;
  }

  [Serializable]
  public class EstudioMiliciano
  {
    public int tipo = 1;              // 1 Lancero, 2 Ballestero
    public int columna;               // 0 = la del juego
    public int fila;                  // 0 = al azar
  }

  /// <summary>Paso de guion: cuando le toca al actor, usa esa habilidad sobre ese objetivo.</summary>
  [Serializable]
  public class EstudioAccion
  {
    public string actor = "";         // "heroe1".."heroe4" o parte del nombre
    public string habilidad = "";     // parte del nombre de la clase C# o del nombre visible
    public string objetivo = "auto";  // "auto", "enemigo:columna,fila", "aliado:columna,fila" o parte del nombre
    public string dado = "";          // "" normal, "critico", "fallo" o un número 1..20
    public string mover = "";         // opcional antes de actuar: "columna,fila" en su lado
  }

  /// <summary>Situación de campaña: la caravana en el mapa, sin combate forzado.</summary>
  [Serializable]
  public class EstudioViaje
  {
    public bool climaFijo = true;     // el clima elegido no cambia con las tiradas del juego
    public float hora = -1f;          // -1 la del juego; 0..24 (Nedukazal siempre es de noche)
    public bool peleas;               // false = la caravana no combate nunca (pasa los nodos de batalla y las emboscadas)
    public bool revelarMapa;          // muestra todos los caminos del mapa
    public bool caravanaPropia;       // reemplaza la caravana al azar por los héroes de la pestaña Héroes
    public int civiles = -1;          // -1 = lo que dé el juego
    public int esperanza = -1;
    public int suministros = -1;
    public int materiales = -1;
    public int bueyes = -1;
    public int oro = -1;
    public bool viajeAutomatico;      // la caravana elige destinos y viaja sola cuando no hay pasos pendientes
    public string opcionEventos = ""; // "" decidís vos; "A", "B" o "azar": el piloto elige en los eventos
    public float segundosLectura = 4f;   // cuánto se deja leer un evento antes de que el piloto elija
    public float segundosEntreViajes = 2f;
    public List<EstudioPasoViaje> pasos = new List<EstudioPasoViaje>();
  }

  /// <summary>Paso de un guion de campaña. Se ejecutan en orden, cuando la caravana está quieta.</summary>
  [Serializable]
  public class EstudioPasoViaje
  {
    public string accion = "viajar";  // viajar | evento | clima | hora | esperar
    public string destino = "auto";   // viajar: "auto", "columna,fila" del mapa o "tipo:N" (un vecino de ese tipo)
    public int tipoNodo;              // viajar: convierte el destino en ese tipo de nodo antes de salir (0 = el suyo)
    public int evento;                // viajar: evento que sale al llegar; evento: lo abre en el acto
    public string opcion = "";        // "A", "B", "azar" o "" (usa opcionEventos)
    public float valor;               // clima: 1..12; hora: 0..24; esperar: segundos
  }

  [Serializable]
  public class EstudioGrabacion
  {
    public bool grabar;
    public int fps = 30;
    public int ocultarHud = 1;        // 0 todo visible, 1 sin paneles (deja barras), 2 nada
    public float segundosMax = 90f;
    public bool empezarEnPrimerTurno = true;
    public bool salirAlTerminar;      // build automático: cierra el juego al terminar
    public float segundosExtraAlFinal = 2.5f;
    public string carpeta = "";       // vacío = Documentos/Black Breath Estudio/Videos
  }

  public static class EstudioArchivos
  {
    public static string Raiz
    {
      get
      {
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrEmpty(docs))
        {
          docs = Application.persistentDataPath;
        }

        return Path.Combine(docs, "Black Breath Estudio");
      }
    }

    public static string CarpetaEscenas => Asegurar(Path.Combine(Raiz, "Escenas"));
    public static string CarpetaVideos => Asegurar(Path.Combine(Raiz, "Videos"));

    public static string Asegurar(string carpeta)
    {
      try
      {
        Directory.CreateDirectory(carpeta);
      }
      catch (Exception ex)
      {
        Debug.LogWarning("[Estudio] No se pudo crear " + carpeta + ": " + ex.Message);
      }

      return carpeta;
    }

    public static EstudioEscena Cargar(string ruta)
    {
      try
      {
        if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta))
        {
          return null;
        }

        EstudioEscena escena = JsonUtility.FromJson<EstudioEscena>(File.ReadAllText(ruta));
        if (escena != null)
        {
          escena.heroes ??= new List<EstudioHeroe>();
          escena.enemigos ??= new List<EstudioEnemigo>();
          escena.milicianos ??= new List<EstudioMiliciano>();
          escena.guion ??= new List<EstudioAccion>();
          escena.grabacion ??= new EstudioGrabacion();
          escena.campania ??= new EstudioViaje();
          escena.campania.pasos ??= new List<EstudioPasoViaje>();
          if (string.IsNullOrEmpty(escena.modo))
          {
            escena.modo = "batalla";
          }
        }

        return escena;
      }
      catch (Exception ex)
      {
        Debug.LogError("[Estudio] No se pudo leer la escena " + ruta + ": " + ex.Message);
        return null;
      }
    }

    public static bool Guardar(EstudioEscena escena, string ruta)
    {
      try
      {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        File.WriteAllText(ruta, JsonUtility.ToJson(escena, true));
        return true;
      }
      catch (Exception ex)
      {
        Debug.LogError("[Estudio] No se pudo guardar la escena " + ruta + ": " + ex.Message);
        return false;
      }
    }

    public static string[] ListarEscenas()
    {
      try
      {
        return Directory.GetFiles(CarpetaEscenas, "*.json");
      }
      catch
      {
        return Array.Empty<string>();
      }
    }

    /// <summary>Nombre de archivo en ASCII: ffmpeg y algunas herramientas no aceptan tildes en las rutas.</summary>
    public static string NombreArchivoSeguro(string texto)
    {
      if (string.IsNullOrWhiteSpace(texto))
      {
        return "escena";
      }

      string normalizado = texto.Trim().Normalize(System.Text.NormalizationForm.FormD);
      System.Text.StringBuilder sb = new System.Text.StringBuilder();
      foreach (char c in normalizado)
      {
        if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
        {
          continue;
        }

        if (c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_'))
        {
          sb.Append(c);
        }
        else if (c == ' ' || c == '.' || c == '\'' || c == ',')
        {
          sb.Append('_');
        }
      }

      string r = sb.ToString().Trim('_');
      return r.Length == 0 ? "escena" : r;
    }
  }
}
#endif
