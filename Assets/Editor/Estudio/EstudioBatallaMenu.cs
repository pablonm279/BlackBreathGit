using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menú Tools > Estudio de Batalla: abre el Estudio en Play y construye el build para agentes.</summary>
public static class EstudioBatallaMenu
{
  const string Menu = "Tools/Estudio de Batalla/";
  const string EscenaCampania = "Assets/Scenes/ES-Campaña.unity";

  static string CarpetaPedido => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "EstudioBatalla"));
  static string CarpetaEjemplos => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "tools", "estudio-batalla", "escenas"));

  static string RaizDocumentos
  {
    get
    {
      string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
      return Path.Combine(docs, "Black Breath Estudio");
    }
  }

  /// <summary>Documentos/Black Breath Estudio/Build, salvo que build.txt indique otra carpeta (por espacio en disco).</summary>
  public static string CarpetaBuild
  {
    get
    {
      string puntero = Path.Combine(RaizDocumentos, "build.txt");
      if (File.Exists(puntero))
      {
        string carpeta = File.ReadAllText(puntero).Trim();
        if (carpeta.Length > 0)
        {
          return carpeta;
        }
      }

      return Path.Combine(RaizDocumentos, "Build");
    }
  }
  public static string ExeBuild => Path.Combine(CarpetaBuild, "BlackBreathEstudio.exe");

  [MenuItem(Menu + "Abrir Estudio (montaje)", false, 0)]
  static void Abrir()
  {
    Arrancar(null, false, false);
  }

  [MenuItem(Menu + "Abrir escena guardada...", false, 1)]
  static void AbrirEscena()
  {
    CopiarEjemplos();
    string ruta = EditorUtility.OpenFilePanel("Escena del Estudio", Path.Combine(RaizDocumentos, "Escenas"), "json");
    if (!string.IsNullOrEmpty(ruta))
    {
      Arrancar(ruta, false, false);
    }
  }

  [MenuItem(Menu + "Lanzar escena y grabar...", false, 2)]
  static void LanzarYGrabar()
  {
    CopiarEjemplos();
    string ruta = EditorUtility.OpenFilePanel("Escena del Estudio", Path.Combine(RaizDocumentos, "Escenas"), "json");
    if (!string.IsNullOrEmpty(ruta))
    {
      Arrancar(ruta, true, true);
    }
  }

  [MenuItem(Menu + "Abrir carpeta del Estudio", false, 20)]
  static void AbrirCarpeta()
  {
    CopiarEjemplos();
    EditorUtility.RevealInFinder(Path.Combine(RaizDocumentos, "Escenas"));
  }

  [MenuItem(Menu + "Construir build del Estudio (Windows)", false, 40)]
  static void ConstruirMenu()
  {
    if (!EditorUtility.DisplayDialog("Build del Estudio",
      "Se construye una copia del juego con el Estudio incluido en:\n" + CarpetaBuild +
      "\n\nNo cambia la plataforma activa ni los ajustes del proyecto. Puede tardar varios minutos.", "Construir", "Cancelar"))
    {
      return;
    }

    Construir(CarpetaBuild);
  }

  /// <summary>Para agentes: Unity.exe -batchmode -quit -projectPath ... -executeMethod EstudioBatallaMenu.ConstruirDesdeLineaDeComandos [-estudioBuild carpeta]</summary>
  public static void ConstruirDesdeLineaDeComandos()
  {
    string carpeta = CarpetaBuild;
    string[] args = Environment.GetCommandLineArgs();
    for (int i = 0; i < args.Length - 1; i++)
    {
      if (args[i] == "-estudioBuild")
      {
        carpeta = args[i + 1];
      }
    }

    bool ok = Construir(carpeta);
    if (Application.isBatchMode)
    {
      EditorApplication.Exit(ok ? 0 : 1);
    }
  }

  static bool Construir(string carpeta)
  {
    CopiarEjemplos();
    string[] escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
    if (!escenas.Contains(EscenaCampania))
    {
      Debug.LogError("[Estudio] La escena de campaña no está habilitada en Build Settings.");
      return false;
    }

    Directory.CreateDirectory(carpeta);
    BuildPlayerOptions opciones = new BuildPlayerOptions
    {
      scenes = escenas,
      locationPathName = Path.Combine(carpeta, "BlackBreathEstudio.exe"),
      target = BuildTarget.StandaloneWindows64,
      targetGroup = BuildTargetGroup.Standalone,
      options = BuildOptions.None,
      extraScriptingDefines = new[] { "ESTUDIO_BATALLA" }
    };

    BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
    bool ok = reporte.summary.result == BuildResult.Succeeded;
    Debug.Log("[Estudio] Build " + (ok ? "listo: " + opciones.locationPathName : "falló: " + reporte.summary.result)
      + " (" + reporte.summary.totalTime + ")");
    return ok;
  }

  static void Arrancar(string escena, bool auto, bool grabar)
  {
    if (EditorApplication.isPlaying)
    {
      EditorUtility.DisplayDialog("Estudio de Batalla", "Salí de Play antes de abrir el Estudio.", "Entendido");
      return;
    }

    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
    {
      return;
    }

    CopiarEjemplos();
    Directory.CreateDirectory(CarpetaPedido);
    string contenido = "estudio=1\n";
    if (!string.IsNullOrEmpty(escena)) contenido += "escena=" + escena + "\n";
    if (auto) contenido += "auto=1\n";
    if (grabar) contenido += "grabar=1\n";
    File.WriteAllText(Path.Combine(CarpetaPedido, "pendiente.txt"), contenido);

    EditorSceneManager.OpenScene(EscenaCampania, OpenSceneMode.Single);
    EditorApplication.EnterPlaymode();
  }

  /// <summary>Copia las escenas de ejemplo del repo a Documentos la primera vez (no pisa las existentes).</summary>
  static void CopiarEjemplos()
  {
    try
    {
      string destino = Path.Combine(RaizDocumentos, "Escenas");
      Directory.CreateDirectory(destino);
      Directory.CreateDirectory(Path.Combine(RaizDocumentos, "Videos"));
      if (!Directory.Exists(CarpetaEjemplos))
      {
        return;
      }

      foreach (string archivo in Directory.GetFiles(CarpetaEjemplos, "*.json"))
      {
        string d = Path.Combine(destino, Path.GetFileName(archivo));
        if (!File.Exists(d))
        {
          File.Copy(archivo, d);
        }
      }
    }
    catch (Exception ex)
    {
      Debug.LogWarning("[Estudio] No se pudieron copiar las escenas de ejemplo: " + ex.Message);
    }
  }
}
