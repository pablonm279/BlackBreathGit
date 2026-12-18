using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Corre una escena del Estudio en el editor y cierra Unity al terminar. Sirve para agentes cuando no hay build:
/// Unity.exe -projectPath ... -executeMethod EstudioEjecucionEditor.Ejecutar -estudioEscena "ruta.json" [-estudioMinutos 15]
/// (sin -batchmode: el juego necesita dibujar).
/// </summary>
[InitializeOnLoad]
public static class EstudioEjecucionEditor
{
  const string ClaveActiva = "EstudioEjecucionEditor.Activa";
  const string ClaveLimite = "EstudioEjecucionEditor.Limite";

  static EstudioEjecucionEditor()
  {
    if (!SessionState.GetBool(ClaveActiva, false))
    {
      return;
    }

    EditorApplication.playModeStateChanged += AlCambiarModo;
    EditorApplication.update += Vigilar;
  }

  public static void Ejecutar()
  {
    string escena = null;
    int minutos = 15;
    string[] args = Environment.GetCommandLineArgs();
    for (int i = 0; i < args.Length - 1; i++)
    {
      if (args[i] == "-estudioEscena") escena = args[i + 1];
      if (args[i] == "-estudioMinutos" && int.TryParse(args[i + 1], out int m)) minutos = m;
    }

    if (string.IsNullOrEmpty(escena) || !File.Exists(escena))
    {
      Debug.LogError("[Estudio] Falta -estudioEscena con una ruta válida.");
      EditorApplication.Exit(1);
      return;
    }

    string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "EstudioBatalla"));
    Directory.CreateDirectory(carpeta);
    File.WriteAllText(Path.Combine(carpeta, "pendiente.txt"), "estudio=1\nescena=" + escena + "\nauto=1\ngrabar=1\n");

    SessionState.SetBool(ClaveActiva, true);
    SessionState.SetString(ClaveLimite, DateTime.UtcNow.AddMinutes(minutos).ToString("o"));
    EditorApplication.playModeStateChanged += AlCambiarModo;
    EditorApplication.update += Vigilar;
    EditorSceneManager.OpenScene("Assets/Scenes/ES-Campaña.unity", OpenSceneMode.Single);
    EditorApplication.EnterPlaymode();
  }

  static void AlCambiarModo(PlayModeStateChange estado)
  {
    if (estado == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ClaveActiva, false))
    {
      SessionState.SetBool(ClaveActiva, false);
      Debug.Log("[Estudio] Ejecución en editor terminada.");
      EditorApplication.Exit(0);
    }
  }

  static void Vigilar()
  {
    if (!SessionState.GetBool(ClaveActiva, false))
    {
      return;
    }

    if (DateTime.TryParse(SessionState.GetString(ClaveLimite, ""), null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime limite)
      && DateTime.UtcNow > limite)
    {
      SessionState.SetBool(ClaveActiva, false);
      Debug.LogError("[Estudio] La ejecución en editor superó el tiempo límite.");
      EditorApplication.Exit(2);
    }
  }
}
