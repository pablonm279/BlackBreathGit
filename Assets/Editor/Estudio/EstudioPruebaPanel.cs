using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EstudioBatalla;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Prueba de humo del Estudio: recorre el panel de montaje, lanza la batalla, hace aparecer y mover unidades,
/// juega unos turnos con autopiloto y guarda capturas de cada pantalla. Cierra Unity al terminar.
/// Unity.exe -projectPath ... -executeMethod EstudioPruebaPanel.Ejecutar -estudioEscena "x.json" -estudioCapturas "carpeta"
/// </summary>
[InitializeOnLoad]
public static class EstudioPruebaPanel
{
  const string ClaveActiva = "EstudioPruebaPanel.Activa";
  const string ClaveCarpeta = "EstudioPruebaPanel.Carpeta";

  static int paso;
  static double espera;
  static readonly List<string> informe = new List<string>();

  static EstudioPruebaPanel()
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

  static void Pestana(string campo, int valor)
  {
    var f = typeof(EstudioPanel).GetField(campo, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    f?.SetValue(EstudioPanel.Instancia, valor);
  }

  static void Seleccionar(Unidad u)
  {
    var f = typeof(EstudioPanel).GetField("seleccionada", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    f?.SetValue(EstudioPanel.Instancia, u);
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

  static void Avanzar()
  {
    if (!EditorApplication.isPlaying)
    {
      return;
    }

    EstudioDirector d = EstudioDirector.Instancia;
    if (d == null)
    {
      return;
    }

    try
    {
      switch (paso)
      {
        case 0:
          if (d.Fase != FaseEstudio.Montaje || Esperar(1.5)) return;
          Capturar("01_montaje_escenario");
          paso++;
          break;
        case 1: if (Esperar(0.6)) return; Pestana("pestana", 1); paso++; break;
        case 2: if (Esperar(0.8)) return; Capturar("02_montaje_heroes"); Pestana("pestana", 2); paso++; break;
        case 3: if (Esperar(0.8)) return; Capturar("03_montaje_enemigos"); Pestana("pestana", 4); paso++; break;
        case 4: if (Esperar(0.8)) return; Capturar("04_montaje_control"); Pestana("pestana", 5); paso++; break;
        case 5: if (Esperar(0.8)) return; Capturar("05_montaje_grabacion"); Pestana("pestana", 0); d.Lanzar(d.Escena); paso++; break;
        case 6:
          if (d.Fase != FaseEstudio.Batalla || Esperar(2.5)) return;
          EstudioPanel.Instancia.Mostrar();
          Capturar("06_vivo_general");
          paso++;
          break;
        case 7:
        {
          if (Esperar(0.8)) return;
          BattleManager bm = BattleManager.Instance;
          int antesA = bm.ladoA.unidadesLado.Count, antesB = bm.ladoB.unidadesLado.Count, antesT = bm.lUnidadesTotal.Count;
          EntradaEnemigo alfa = EstudioCatalogo.BuscarEnemigo("LoboAlfaEspectral") ?? EstudioCatalogo.Enemigos.FirstOrDefault();
          Unidad e1 = EstudioSpawner.SpawnEnemigo(alfa, 2, 1);
          Unidad m1 = EstudioSpawner.SpawnMiliciano(2, 1, 5, true);
          Unidad h1 = EstudioSpawner.SpawnHeroe(new EstudioHeroe { clase = 5, nivel = 6 }, 1, 1);
          informe.Add("spawn enemigo=" + (e1 != null) + " miliciano=" + (m1 != null) + " heroe=" + (h1 != null));
          informe.Add("lados A " + antesA + "->" + bm.ladoA.unidadesLado.Count + ", B " + antesB + "->" + bm.ladoB.unidadesLado.Count
            + ", orden " + antesT + "->" + bm.lUnidadesTotal.Count);
          Unidad mover = bm.ladoA.unidadesLado.FirstOrDefault(u => u != null && u != e1);
          if (mover != null)
          {
            bool ok = EstudioSpawner.Mover(mover, bm.ladoA, 1, 5);
            informe.Add("mover " + EstudioMarcadores.Nombre(mover) + " a 1,5: " + ok + " -> " + mover.CasillaPosicion?.posX + "," + mover.CasillaPosicion?.posY);
          }

          Seleccionar(h1 != null ? h1 : bm.ladoB.unidadesLado.FirstOrDefault());
          Pestana("pestanaVivo", 1);
          paso++;
          break;
        }
        case 8: if (Esperar(1.2)) return; Capturar("07_vivo_unidades"); Pestana("pestanaVivo", 2); paso++; break;
        case 9: if (Esperar(0.8)) return; Capturar("08_vivo_aparecer"); Pestana("pestanaVivo", 3); paso++; break;
        case 10:
          if (Esperar(0.8)) return;
          Capturar("09_vivo_camara");
          EstudioCamara.Instancia.Zoom = 1.3f;
          EstudioHud.Instancia.Aplicar(1);
          EstudioPanel.Instancia.Ocultar();
          EstudioAutopiloto.Instancia.Libre = true;
          EstudioAutopiloto.Instancia.Reanudar();
          paso++;
          break;
        case 11: if (Esperar(2.0)) return; Capturar("10_zoom_sin_hud"); EstudioCamara.Instancia.Restablecer(); paso++; break;
        case 12:
          if (d.Fase == FaseEstudio.Batalla && Esperar(70)) return;
          espera = 0;
          var turnos = EstudioMarcadores.Lista.Where(m => m.tipo == "turno").Select(m => m.actor).Distinct().ToList();
          informe.Add("fase " + d.Fase + "; unidades que jugaron turno: " + string.Join(", ", turnos));
          EstudioPanel.Instancia.Mostrar();
          paso++;
          break;
        case 13:
          if (Esperar(1.0)) return;
          Capturar("11_final");
          paso++;
          break;
        case 14:
          if (Esperar(1.0)) return;
          Debug.Log("[Estudio] Prueba de panel:\n  " + string.Join("\n  ", informe));
          paso++;
          EditorApplication.ExitPlaymode();
          break;
      }
    }
    catch (Exception ex)
    {
      Debug.LogException(ex);
      Debug.Log("[Estudio] Prueba de panel (con error en paso " + paso + "):\n  " + string.Join("\n  ", informe));
      paso = 99;
      EditorApplication.ExitPlaymode();
    }
  }
}
