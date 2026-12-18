#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace EstudioBatalla
{
  /// <summary>Busca ffmpeg en la PC y arma el MP4 a partir de los cuadros y el audio grabados.</summary>
  public static class EstudioFfmpeg
  {
    static string rutaCache;
    static string codecCache;

    public static string Ruta
    {
      get
      {
        if (rutaCache != null)
        {
          return rutaCache.Length > 0 ? rutaCache : null;
        }

        rutaCache = Buscar() ?? "";
        return rutaCache.Length > 0 ? rutaCache : null;
      }
    }

    static string Buscar()
    {
      string env = Environment.GetEnvironmentVariable("ESTUDIO_FFMPEG");
      if (!string.IsNullOrEmpty(env) && File.Exists(env))
      {
        return env;
      }

      try
      {
        string archivo = Path.Combine(EstudioArchivos.Raiz, "ffmpeg.txt");
        if (File.Exists(archivo))
        {
          string r = File.ReadAllText(archivo).Trim().Trim('"');
          if (File.Exists(r))
          {
            return r;
          }
        }
      }
      catch
      {
        // sin archivo de configuración
      }

      string path = Environment.GetEnvironmentVariable("PATH") ?? "";
      foreach (string dir in path.Split(Path.PathSeparator))
      {
        try
        {
          string c = Path.Combine(dir.Trim(), "ffmpeg.exe");
          if (File.Exists(c))
          {
            return c;
          }
        }
        catch
        {
          // entrada de PATH inválida
        }
      }

      string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      string[] conocidas =
      {
        Path.Combine(local, "Microsoft", "WinGet", "Links", "ffmpeg.exe"),
        @"C:\ffmpeg\bin\ffmpeg.exe",
        @"C:\Program Files\ffmpeg\bin\ffmpeg.exe",
        @"C:\Program Files\Krita (x64)\bin\ffmpeg.exe"
      };
      foreach (string c in conocidas)
      {
        if (File.Exists(c))
        {
          return c;
        }
      }

      return null;
    }

    /// <summary>libx264 si está; si no, OpenH264 (el ffmpeg de Krita) o Quick Sync.</summary>
    public static string CodecVideo
    {
      get
      {
        if (codecCache != null)
        {
          return codecCache;
        }

        codecCache = "mpeg4";
        string encoders = Ejecutar("-hide_banner -encoders", 15000, out _);
        if (encoders != null)
        {
          if (encoders.Contains(" libx264 "))
          {
            codecCache = "libx264";
          }
          else if (encoders.Contains(" libopenh264 "))
          {
            codecCache = "libopenh264";
          }
          else if (encoders.Contains(" h264_qsv "))
          {
            codecCache = "h264_qsv";
          }
        }

        return codecCache;
      }
    }

    public static string ArgsCalidad(string codec)
    {
      switch (codec)
      {
        case "libx264": return "-c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p";
        case "libopenh264": return "-c:v libopenh264 -b:v 16M -maxrate 20M -pix_fmt yuv420p";
        case "h264_qsv": return "-c:v h264_qsv -global_quality 18 -pix_fmt nv12";
        default: return "-c:v mpeg4 -q:v 2 -pix_fmt yuv420p";
      }
    }

    public static string Ejecutar(string argumentos, int timeoutMs, out int codigo)
    {
      codigo = -1;
      string ruta = Ruta;
      if (ruta == null)
      {
        return null;
      }

      try
      {
        ProcessStartInfo psi = new ProcessStartInfo(ruta, argumentos)
        {
          UseShellExecute = false,
          RedirectStandardOutput = true,
          RedirectStandardError = true,
          CreateNoWindow = true
        };
        using Process p = Process.Start(psi);
        if (p == null)
        {
          return null;
        }

        Task<string> salida = p.StandardOutput.ReadToEndAsync();
        Task<string> errores = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(timeoutMs))
        {
          try { p.Kill(); } catch { /* ya terminó */ }
          return null;
        }

        codigo = p.ExitCode;
        return salida.Result + "\n" + errores.Result;
      }
      catch (Exception ex)
      {
        Debug.LogWarning("[Estudio] No se pudo ejecutar ffmpeg: " + ex.Message);
        return null;
      }
    }

    /// <summary>Arma el MP4 en segundo plano. Devuelve la tarea con la ruta del video o null si falló.</summary>
    public static Task<string> ArmarVideoAsync(string carpetaCuadros, string wav, int fps, bool voltear, string salida)
    {
      return Task.Run(() =>
      {
        if (Ruta == null)
        {
          return null;
        }

        string codec = CodecVideo;
        string audio = !string.IsNullOrEmpty(wav) && File.Exists(wav) ? " -i \"" + wav + "\"" : "";
        string filtro = voltear ? " -vf vflip" : "";
        string audioCodec = audio.Length > 0 ? " -c:a aac -b:a 192k -shortest" : "";
        string args = "-y -hide_banner -loglevel error -framerate " + fps
          + " -i \"" + Path.Combine(carpetaCuadros, "%06d.jpg") + "\"" + audio
          + filtro + " " + ArgsCalidad(codec) + " -r " + fps + audioCodec
          + " -movflags +faststart \"" + salida + "\"";
        string log = Ejecutar(args, 30 * 60 * 1000, out int codigo);
        if (codigo != 0 || !File.Exists(salida))
        {
          Debug.LogError("[Estudio] ffmpeg no pudo armar el video (" + codigo + "): " + log);
          return null;
        }

        return salida;
      });
    }
  }
}
#endif
