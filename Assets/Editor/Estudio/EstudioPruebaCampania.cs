using System;
using System.Collections.Generic;
using System.IO;
using EstudioBatalla;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Prueba de humo de las situaciones de campaña: recorre el montaje en modo campaña, lanza la campaña, convierte un
/// nodo, viaja con un evento forzado, abre eventos al instante, cambia clima y hora, y guarda capturas. Cierra Unity.
/// Unity.exe -projectPath ... -executeMethod EstudioPruebaCampania.Ejecutar -estudioEscena "campania.json" -estudioCapturas "carpeta"
/// </summary>
[InitializeOnLoad]
public static class EstudioPruebaCampania
{
  const string ClaveActiva = "EstudioPruebaCampania.Activa";
  const string ClaveCarpeta = "EstudioPruebaCampania.Carpeta";

  static int paso;
  static double espera;
  static double limitePaso;
  static readonly List<string> informe = new List<string>();

  static EstudioPruebaCampania()
  {
    if (!SessionState.GetBool(ClaveActiva, false))
    {
      return;
    }

    EditorApplication.update += Avanzar;
    EditorApplication.playModeStateChanged += estado =>
    {
      if (estado == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ClaveActiva, false))
      {
        SessionState.SetBool(ClaveActiva, false);
        EditorApplication.Exit(0);
      }
    };
  }

  public static void Ejecutar()
  {
    string escena = null;
    string carpeta = null;
    string[] args = Environment.GetCommandLineArgs();
    for (int i = 0; i < args.Length - 1; i++)
    {
      if (args[i] == "-estudioEscena") escena = args[i + 1];
      if (args[i] == "-estudioCapturas") carpeta = args[i + 1];
    }

    carpeta ??= Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "EstudioCapturas"));
    Directory.CreateDirectory(carpeta);
    string pedido = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "EstudioBatalla"));
    Directory.CreateDirectory(pedido);
    File.WriteAllText(Path.Combine(pedido, "pendiente.txt"), "estudio=1\n" + (escena != null ? "escena=" + escena + "\n" : ""));
    SessionState.SetBool(ClaveActiva, true);
    SessionState.SetString(ClaveCarpeta, carpeta);
    EditorSceneManager.OpenScene(EstudioDirector.RutaEscenaCampania, OpenSceneMode.Single);
    EditorApplication.EnterPlaymode();
  }

  static void Capturar(string nombre)
  {
    string ruta = Path.Combine(SessionState.GetString(ClaveCarpeta, "."), nombre + ".png");
    ScreenCapture.CaptureScreenshot(ruta);
    informe.Add("captura " + nombre);
  }

  static void Campo(string campo, object valor)
  {
    var f = typeof(EstudioPanel).GetField(campo, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    f?.SetValue(EstudioPanel.Instancia, valor);
  }

  static bool Esperar(double segundos)
  {
    if (espera <= 0)
    {
      espera = EditorApplication.timeSinceStartup + segundos;
      return true;
    }

    if (EditorApplication.timeSinceStartup < espera)
    {
      return true;
    }

    espera = 0;
    return false;
  }

  /// <summary>Espera una condición con tope: si no llega, anota el fallo y sigue.</summary>
  static bool EsperarQue(bool condicion, double tope, string descripcion)
  {
    if (condicion)
    {
      limitePaso = 0;
      return false;
    }

    if (limitePaso <= 0)
    {
      limitePaso = EditorApplication.timeSinceStartup + tope;
    }

    if (EditorApplication.timeSinceStartup > limitePaso)
    {
      informe.Add("FALLO: no pasó " + descripcion);
      limitePaso = 0;
      return false;
    }

    return true;
  }

  static void Avanzar()
  {
    if (!EditorApplication.isPlaying)
    {
      return;
    }

    EstudioDirector d = EstudioDirector.Instancia;
    CampaignManager cm = CampaignManager.Instance;
    EstudioCampania c = EstudioCampania.Instancia;
    if (d == null || c == null)
    {
      return;
    }

    try
    {
      switch (paso)
      {
        case 0:
          if (d.Fase != FaseEstudio.Montaje || Esperar(1.5)) return;
          Capturar("c01_montaje_situacion");
          paso++;
          break;
        case 1: if (Esperar(0.6)) return; Campo("pestana", 1); paso++; break;
        case 2: if (Esperar(0.8)) return; Capturar("c02_montaje_caravana"); Campo("pestana", 2); paso++; break;
        case 3: if (Esperar(0.8)) return; Capturar("c03_montaje_viaje"); Campo("pestana", 0); d.Lanzar(d.Escena); paso++; break;
        case 4:
          if (EsperarQue(d.Fase == FaseEstudio.Campania, 90, "la fase de campaña")) return;
          if (Esperar(3)) return;
          informe.Add("zona " + cm.scAtributosZona.ID + " (pedida " + d.Escena.zona + "), clima " + cm.intTipoClima + " (pedido " + d.Escena.clima
            + "), hora " + cm.ObtenerHoraActual().ToString("0.0") + ", sin peleas " + cm.DebugIgnorarCombatesActivo
            + ", héroes " + cm.scMenuPersonajes.listaPersonajes.Count);
          EstudioPanel.Instancia.Mostrar();
          Capturar("c04_vivo_general");
          paso++;
          break;
        case 5: if (Esperar(0.8)) return; Campo("pestanaCampaniaVivo", 1); paso++; break;
        case 6:
        {
          if (Esperar(0.8)) return;
          List<Nodo> vecinos = EstudioCampania.Vecinos();
          informe.Add("vecinos " + vecinos.Count);
          if (vecinos.Count > 0)
          {
            EstudioCampania.ConvertirNodo(vecinos[0], 3);
            informe.Add("convertido " + vecinos[0].posXNodo + "," + vecinos[0].posYNodo + " -> tipo " + vecinos[0].tipoNodo + " revelado " + vecinos[0].revelado);
          }

          Capturar("c05_vivo_viaje");
          paso++;
          break;
        }
        case 7:
        {
          if (Esperar(1)) return;
          List<Nodo> vecinos = EstudioCampania.Vecinos();
          c.OpcionEventos = "A";
          bool ok = vecinos.Count > 1 && c.ViajarA(vecinos[vecinos.Count - 1], 0, IdsEventoCampania.CivilesEnApuros, "A");
          informe.Add("viajar con evento forzado: " + ok);
          EstudioPanel.Instancia.Ocultar();
          paso++;
          break;
        }
        case 8:
          if (EsperarQue(EstudioCampania.EventoAbierto(cm), 60, "el evento forzado al llegar")) return;
          if (Esperar(1.5)) return;
          informe.Add("evento abierto: " + EventoActual(cm));
          Capturar("c06_evento_forzado");
          paso++;
          break;
        case 9:
          if (EsperarQue(!EstudioCampania.EventoAbierto(cm), 40, "el cierre del evento por el piloto")) return;
          informe.Add("evento cerrado por el piloto");
          paso++;
          break;
        case 10:
          if (Esperar(1.5)) return;
          c.AplicarClima(3);
          EstudioCampania.FijarHora(12f);
          informe.Add("clima ahora " + cm.intTipoClima + ", hora " + cm.ObtenerHoraActual().ToString("0.0"));
          paso++;
          break;
        case 11:
          if (Esperar(3)) return;
          Capturar("c07_lluvia_mediodia");
          EstudioHud.Instancia.Aplicar(1);
          cm.EmpezarEvento(IdsEventoCampania.PeajeCriminal);
          paso++;
          break;
        case 12:
          if (Esperar(2)) return;
          informe.Add("evento al instante: " + EventoActual(cm));
          Capturar("c08_hud_solo_eventos");
          paso++;
          break;
        case 13:
          if (EsperarQue(!EstudioCampania.EventoAbierto(cm), 40, "el cierre del segundo evento")) return;
          EstudioHud.Instancia.Restaurar();
          informe.Add("después del peaje: en batalla " + EstudioCampania.EnBatalla);
          EstudioPanel.Instancia.Mostrar();
          Campo("pestanaCampaniaVivo", 2);
          paso++;
          break;
        case 14:
          if (Esperar(1.5)) return;
          Capturar("c09_vivo_eventos");
          paso++;
          break;
        case 15:
          if (Esperar(1)) return;
          File.WriteAllLines(Path.Combine(SessionState.GetString(ClaveCarpeta, "."), "informe_campania.txt"), informe);
          Debug.Log("[Estudio] Prueba de campaña:\n" + string.Join("\n", informe));
          paso++;
          EditorApplication.ExitPlaymode();
          break;
      }
    }
    catch (Exception ex)
    {
      informe.Add("EXCEPCION en paso " + paso + ": " + ex);
      Debug.LogException(ex);
      File.WriteAllLines(Path.Combine(SessionState.GetString(ClaveCarpeta, "."), "informe_campania.txt"), informe);
      paso = 15;
    }
  }

  static string EventoActual(CampaignManager cm)
  {
    EventosAdmin ea = cm.UIEvetos != null ? cm.UIEvetos.GetComponent<EventosAdmin>() : null;
    var f = typeof(EventosAdmin).GetField("txtTitulo", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    var t = ea != null && f != null ? f.GetValue(ea) as TMPro.TextMeshProUGUI : null;
    return t != null ? t.text : "?";
  }
}
