using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// Build nativo de Linux x86_64. El mismo binario corre en Linux de escritorio y en Steam Deck (SteamOS).
// No cambia la plataforma activa del editor ni toca Player Settings: usa las escenas habilitadas de
// Build Settings y deja el resultado en Builds/Linux (carpeta ignorada por git).
//
// Desde linea de comandos (por ejemplo en una maquina de builds):
//   Unity.exe -batchmode -quit -projectPath "<proyecto>" -executeMethod LinuxSteamDeckBuild.BuildReleaseCli
public static class LinuxSteamDeckBuild
{
  private const string CarpetaSalida = "Builds/Linux";
  private const string NombreEjecutable = "TheBlackBreath.x86_64";
  private const string RutaCursorSteamDeck = "Assets/Resources/CursorVisualConfigSteamDeck.asset";

  [MenuItem("Tools/Linux - Steam Deck/Verificar preparacion")]
  public static void VerificarDesdeMenu()
  {
    List<string> errores = new List<string>();
    List<string> avisos = new List<string>();
    Verificar(errores, avisos);

    string resumen = ArmarResumen(errores, avisos);
    if (errores.Count > 0)
    {
      Debug.LogError(resumen);
    }
    else if (avisos.Count > 0)
    {
      Debug.LogWarning(resumen);
    }
    else
    {
      Debug.Log(resumen);
    }

    EditorUtility.DisplayDialog("Linux / Steam Deck", resumen, "OK");
  }

  [MenuItem("Tools/Linux - Steam Deck/Build Linux x86_64 (release)")]
  public static void BuildReleaseDesdeMenu()
  {
    Construir(false, true);
  }

  [MenuItem("Tools/Linux - Steam Deck/Build Linux x86_64 (development)")]
  public static void BuildDevelopmentDesdeMenu()
  {
    Construir(true, true);
  }

  public static void BuildReleaseCli()
  {
    bool ok = Construir(false, false);
    EditorApplication.Exit(ok ? 0 : 1);
  }

  public static void BuildDevelopmentCli()
  {
    bool ok = Construir(true, false);
    EditorApplication.Exit(ok ? 0 : 1);
  }

  private static bool Construir(bool development, bool interactivo)
  {
    List<string> errores = new List<string>();
    List<string> avisos = new List<string>();
    Verificar(errores, avisos);

    if (errores.Count > 0)
    {
      string resumen = ArmarResumen(errores, avisos);
      Debug.LogError(resumen);
      if (interactivo)
      {
        EditorUtility.DisplayDialog("Linux / Steam Deck", resumen, "OK");
      }
      return false;
    }

    if (avisos.Count > 0)
    {
      Debug.LogWarning(ArmarResumen(errores, avisos));
    }

    string carpeta = Path.Combine(CarpetaSalida, development ? "Development" : "Release");
    Directory.CreateDirectory(carpeta);

    BuildPlayerOptions opciones = new BuildPlayerOptions
    {
      scenes = EscenasHabilitadas(),
      locationPathName = Path.Combine(carpeta, NombreEjecutable),
      target = BuildTarget.StandaloneLinux64,
      targetGroup = BuildTargetGroup.Standalone,
      options = development
        ? BuildOptions.Development | BuildOptions.AllowDebugging
        : BuildOptions.None
    };

    BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
    BuildSummary resumenBuild = reporte.summary;
    bool exito = resumenBuild.result == BuildResult.Succeeded;

    string mensaje = exito
      ? $"[Linux] Build OK en {Path.GetFullPath(carpeta)} ({resumenBuild.totalSize / (1024f * 1024f):0.0} MB, {resumenBuild.totalTime.TotalMinutes:0.0} min)."
      : $"[Linux] El build fallo: {resumenBuild.result} ({resumenBuild.totalErrors} errores). Revisar la consola.";

    if (exito)
    {
      Debug.Log(mensaje);
      if (interactivo)
      {
        EditorUtility.RevealInFinder(Path.Combine(carpeta, NombreEjecutable));
      }
    }
    else
    {
      Debug.LogError(mensaje);
      if (interactivo)
      {
        EditorUtility.DisplayDialog("Linux / Steam Deck", mensaje, "OK");
      }
    }

    return exito;
  }

  private static void Verificar(List<string> errores, List<string> avisos)
  {
    if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
    {
      errores.Add("Falta el modulo \"Linux Build Support (Mono)\" de Unity "
        + Application.unityVersion + ". Instalarlo desde Unity Hub > Installs > Add modules.");
    }

    string[] escenas = EscenasHabilitadas();
    if (escenas.Length == 0)
    {
      errores.Add("No hay escenas habilitadas en Build Settings.");
    }
    foreach (string escena in escenas)
    {
      if (!File.Exists(escena))
      {
        errores.Add("No existe la escena de Build Settings: " + escena);
      }
    }

    ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
    if (backend == ScriptingImplementation.IL2CPP)
    {
      avisos.Add("El backend de Standalone es IL2CPP: para compilar Linux desde Windows hace falta el modulo "
        + "\"Linux Build Support (IL2CPP)\" y el toolchain de Linux. Con Mono no hace falta nada extra.");
    }

    if (!PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64))
    {
      GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneLinux64);
      bool tieneVulkan = false;
      for (int i = 0; i < apis.Length; i++)
      {
        if (apis[i] == GraphicsDeviceType.Vulkan) { tieneVulkan = true; }
      }

      if (!tieneVulkan)
      {
        avisos.Add("Las Graphics APIs de Linux no incluyen Vulkan. En Steam Deck se recomienda Vulkan primero "
          + "y OpenGLCore como respaldo (o dejar \"Auto Graphics API\").");
      }
    }

    if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(RutaCursorSteamDeck) == null)
    {
      avisos.Add("No se encontro " + RutaCursorSteamDeck + ": en Steam Deck se usara el cursor comun.");
    }

    if (PlayerSettings.defaultIsNativeResolution == false
      && PlayerSettings.fullScreenMode != FullScreenMode.Windowed)
    {
      avisos.Add("\"Default Is Native Resolution\" esta apagado: el primer arranque usara "
        + PlayerSettings.defaultScreenWidth + "x" + PlayerSettings.defaultScreenHeight
        + " en vez de la resolucion de la pantalla (1280x800 en Steam Deck).");
    }
  }

  private static string[] EscenasHabilitadas()
  {
    List<string> escenas = new List<string>();
    foreach (EditorBuildSettingsScene escena in EditorBuildSettings.scenes)
    {
      if (escena.enabled && !string.IsNullOrEmpty(escena.path))
      {
        escenas.Add(escena.path);
      }
    }
    return escenas.ToArray();
  }

  private static string ArmarResumen(List<string> errores, List<string> avisos)
  {
    StringBuilder sb = new StringBuilder();
    if (errores.Count == 0 && avisos.Count == 0)
    {
      sb.Append("Todo listo para compilar Linux x86_64 / Steam Deck.");
      return sb.ToString();
    }

    if (errores.Count > 0)
    {
      sb.AppendLine("Errores:");
      foreach (string error in errores) { sb.AppendLine("- " + error); }
    }

    if (avisos.Count > 0)
    {
      if (sb.Length > 0) { sb.AppendLine(); }
      sb.AppendLine("Avisos:");
      foreach (string aviso in avisos) { sb.AppendLine("- " + aviso); }
    }

    return sb.ToString().TrimEnd();
  }
}
