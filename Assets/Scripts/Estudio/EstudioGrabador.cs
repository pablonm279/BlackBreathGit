#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace EstudioBatalla
{
  /// <summary>
  /// Graba la pantalla a fps constantes y el audio del juego, en tiempo real. Los cuadros salen como JPG
  /// numerados (se duplican si el juego va más lento que el video) y al terminar ffmpeg arma el MP4.
  /// </summary>
  public class EstudioGrabador : MonoBehaviour
  {
    public static EstudioGrabador Instancia { get; private set; }

    public bool Grabando { get; private set; }
    public bool Procesando { get; private set; }
    public float SegundosGrabados => Grabando ? Time.realtimeSinceStartup - inicio : duracionFinal;
    public string UltimoVideo { get; private set; }
    public string Estado { get; private set; } = "";

    int fps = 30;
    int ancho;
    int alto;
    float inicio;
    float duracionFinal;
    float proximaMuestraFoco;
    int cuadrosEscritos;
    int pendientes;
    int fallas;
    string carpetaCuadros;
    string rutaBase;
    string nombreEscena = "";
    RenderTexture rt;
    EstudioCapturaAudio capturaAudio;
    SemaphoreSlim cupo;
    Coroutine rutina;

    public event Action<string> AlTerminarVideo;

    void Awake()
    {
      Instancia = this;
      cupo = new SemaphoreSlim(Mathf.Clamp(SystemInfo.processorCount / 3, 1, 3)); // deja CPU libre para el juego
    }

    public void Empezar(string nombre, EstudioGrabacion config)
    {
      if (Grabando || Procesando)
      {
        return;
      }

      fps = Mathf.Clamp(config != null && config.fps > 0 ? config.fps : 30, 10, 60);
      ancho = Screen.width;
      alto = Screen.height;
      nombreEscena = nombre ?? "";
      string carpeta = config != null && !string.IsNullOrEmpty(config.carpeta) ? EstudioArchivos.Asegurar(config.carpeta) : EstudioArchivos.CarpetaVideos;
      string sello = DateTime.Now.ToString("yyyyMMdd_HHmmss");
      rutaBase = Path.Combine(carpeta, EstudioArchivos.NombreArchivoSeguro(nombre) + "_" + sello);
      carpetaCuadros = rutaBase + "_cuadros";
      Directory.CreateDirectory(carpetaCuadros);

      rt = new RenderTexture(ancho, alto, 0, RenderTextureFormat.ARGB32);
      rt.Create();
      cuadrosEscritos = 0;
      pendientes = 0;
      fallas = 0;
      EstudioMarcadores.Reiniciar();

      AudioListener oyente = FindFirstObjectByType<AudioListener>();
      if (oyente != null)
      {
        capturaAudio = oyente.GetComponent<EstudioCapturaAudio>() ?? oyente.gameObject.AddComponent<EstudioCapturaAudio>();
        capturaAudio.Empezar();
      }
      else
      {
        Debug.LogWarning("[Estudio] No hay AudioListener: el video saldrá sin sonido.");
      }

      inicio = Time.realtimeSinceStartup;
      proximaMuestraFoco = 0f;
      Grabando = true;
      Estado = "Grabando";
      rutina = StartCoroutine(Capturar());
      EstudioMarcadores.Registrar("inicio_grabacion", null, null, nombreEscena);
      Debug.Log("[Estudio] Grabando " + ancho + "x" + alto + " a " + fps + " fps en " + carpetaCuadros);
    }

    public void Detener()
    {
      if (!Grabando)
      {
        return;
      }

      EstudioMarcadores.Registrar("fin_grabacion", null, null);
      duracionFinal = Time.realtimeSinceStartup - inicio;
      Grabando = false;
      if (rutina != null)
      {
        StopCoroutine(rutina);
        rutina = null;
      }

      StartCoroutine(Finalizar());
    }

    IEnumerator Capturar()
    {
      WaitForEndOfFrame fin = new WaitForEndOfFrame();
      while (Grabando)
      {
        yield return fin;
        if (!Grabando)
        {
          break;
        }

        float t = Time.realtimeSinceStartup - inicio;
        if (t >= proximaMuestraFoco)
        {
          EstudioMarcadores.MuestrearFoco();
          proximaMuestraFoco = t + 0.1f;
        }

        int objetivo = Mathf.FloorToInt(t * fps) + 1;
        if (objetivo <= cuadrosEscritos)
        {
          continue;
        }

        if (Screen.width != ancho || Screen.height != alto)
        {
          Debug.LogWarning("[Estudio] Cambió el tamaño de la ventana: se corta la grabación.");
          Detener();
          yield break;
        }

        if (Volatile.Read(ref pendientes) > fps * 3)
        {
          continue; // el disco no da abasto: el próximo cuadro cubre el hueco
        }

        int desde = cuadrosEscritos + 1;
        int hasta = objetivo;
        cuadrosEscritos = objetivo;
        ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);
        Interlocked.Increment(ref pendientes);
        AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, req => AlLeer(req, desde, hasta));
      }
    }

    void AlLeer(AsyncGPUReadbackRequest req, int desde, int hasta)
    {
      if (req.hasError)
      {
        Interlocked.Increment(ref fallas);
        Interlocked.Decrement(ref pendientes);
        return;
      }

      NativeArray<byte> datos = req.GetData<byte>();
      byte[] copia = datos.ToArray();
      int w = ancho;
      int h = alto;
      string carpeta = carpetaCuadros;
      Task.Run(async () =>
      {
        await cupo.WaitAsync();
        try
        {
          byte[] jpg = ImageConversion.EncodeArrayToJPG(copia, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h, 0, 92);
          for (int i = desde; i <= hasta; i++)
          {
            File.WriteAllBytes(Path.Combine(carpeta, i.ToString("D6") + ".jpg"), jpg);
          }
        }
        catch (Exception ex)
        {
          Interlocked.Increment(ref fallas);
          Debug.LogWarning("[Estudio] Falló un cuadro: " + ex.Message);
        }
        finally
        {
          cupo.Release();
          Interlocked.Decrement(ref pendientes);
        }
      });
    }

    IEnumerator Finalizar()
    {
      Procesando = true;
      Estado = "Guardando cuadros";
      float limite = Time.realtimeSinceStartup + 60f;
      while (Volatile.Read(ref pendientes) > 0 && Time.realtimeSinceStartup < limite)
      {
        yield return null;
      }

      string wav = null;
      if (capturaAudio != null)
      {
        wav = rutaBase + ".wav";
        capturaAudio.DetenerYGuardar(wav);
      }

      RegistroMarcadores registro = EstudioMarcadores.Exportar();
      registro.escena = nombreEscena;
      registro.ancho = ancho;
      registro.alto = alto;
      registro.fps = fps;
      registro.duracion = duracionFinal;
      registro.video = Path.GetFileName(rutaBase + ".mp4");
      registro.volteadoVertical = false;
      File.WriteAllText(rutaBase + "_marcadores.json", JsonUtility.ToJson(registro, true));

      if (rt != null)
      {
        rt.Release();
        Destroy(rt);
        rt = null;
      }

      if (fallas > 0)
      {
        Debug.LogWarning("[Estudio] Cuadros con error: " + fallas);
      }

      if (EstudioFfmpeg.Ruta == null)
      {
        Estado = "Sin ffmpeg: quedaron los cuadros en " + carpetaCuadros;
        Debug.LogWarning("[Estudio] No se encontró ffmpeg. Los cuadros quedaron en " + carpetaCuadros + ". Ver ESTUDIO_DE_BATALLA.md.");
        Procesando = false;
        AlTerminarVideo?.Invoke(null);
        yield break;
      }

      Estado = "Armando MP4";
      bool voltear = SystemInfo.graphicsUVStartsAtTop;
      Task<string> tarea = EstudioFfmpeg.ArmarVideoAsync(carpetaCuadros, wav, fps, voltear, rutaBase + ".mp4");
      while (!tarea.IsCompleted)
      {
        yield return null;
      }

      UltimoVideo = tarea.Result;
      if (UltimoVideo != null)
      {
        Estado = "Video listo: " + Path.GetFileName(UltimoVideo);
        Debug.Log("[Estudio] Video listo: " + UltimoVideo);
        try
        {
          Directory.Delete(carpetaCuadros, true);
        }
        catch (Exception ex)
        {
          Debug.LogWarning("[Estudio] No se pudieron borrar los cuadros temporales: " + ex.Message);
        }
      }
      else
      {
        Estado = "Falló ffmpeg; los cuadros quedaron en " + carpetaCuadros;
      }

      Procesando = false;
      AlTerminarVideo?.Invoke(UltimoVideo);
    }

    void OnDestroy()
    {
      if (Instancia == this)
      {
        Instancia = null;
      }
    }
  }

  /// <summary>Copia la mezcla final de audio mientras se graba y la guarda como WAV de 16 bits.</summary>
  public class EstudioCapturaAudio : MonoBehaviour
  {
    readonly List<float[]> bloques = new List<float[]>();
    readonly object cerrojo = new object();
    volatile bool activa;
    int canales = 2;
    int frecuencia;

    public void Empezar()
    {
      frecuencia = AudioSettings.outputSampleRate;
      lock (cerrojo)
      {
        bloques.Clear();
      }

      activa = true;
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
      if (!activa)
      {
        return;
      }

      canales = channels;
      float[] copia = new float[data.Length];
      Array.Copy(data, copia, data.Length);
      lock (cerrojo)
      {
        bloques.Add(copia);
      }
    }

    public void DetenerYGuardar(string ruta)
    {
      activa = false;
      List<float[]> datos;
      lock (cerrojo)
      {
        datos = new List<float[]>(bloques);
        bloques.Clear();
      }

      long muestras = 0;
      foreach (float[] b in datos)
      {
        muestras += b.Length;
      }

      try
      {
        using FileStream fs = new FileStream(ruta, FileMode.Create, FileAccess.Write);
        using BinaryWriter w = new BinaryWriter(fs);
        int bytesDatos = (int)(muestras * 2);
        w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
        w.Write(36 + bytesDatos);
        w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
        w.Write(16);
        w.Write((short)1);
        w.Write((short)canales);
        w.Write(frecuencia);
        w.Write(frecuencia * canales * 2);
        w.Write((short)(canales * 2));
        w.Write((short)16);
        w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
        w.Write(bytesDatos);
        foreach (float[] b in datos)
        {
          for (int i = 0; i < b.Length; i++)
          {
            w.Write((short)(Mathf.Clamp(b[i], -1f, 1f) * short.MaxValue));
          }
        }
      }
      catch (Exception ex)
      {
        Debug.LogWarning("[Estudio] No se pudo guardar el audio: " + ex.Message);
      }
    }
  }
}
#endif
