using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Medidor de rendimiento opcional, pensado para medir en Steam Deck sin conectar el Profiler.
// Solo existe si el juego se lanza con "-medir-rendimiento" (en Steam: propiedades del juego >
// opciones de lanzamiento: %command% -medir-rendimiento). Sin esa opcion no se crea en ninguna plataforma.
//
// Cada 30 segundos escribe en el Player.log una linea "[Rendimiento]" con: contexto (campania/batalla),
// FPS promedio, frametime promedio, p95 y maximo, cantidad de tirones (>33 ms y >50 ms), memoria y GC.
// Si "Frame Timing Stats" esta activo en Player Settings, agrega CPU (hilo principal / render) y GPU,
// que dicen si el cuello de botella es el procesador o la grafica.
//
// Player.log en Linux / Steam Deck: ~/.config/unity3d/Silverland Games/The Black Breath/Player.log
public sealed class MedidorRendimiento : MonoBehaviour
{
  private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
  private const string ArgumentoActivacion = "-medir-rendimiento";
  private const float IntervaloReporteSegundos = 30f;
  private const int CapacidadMuestras = 8192;
  private const float UmbralTironMs = 33.4f;
  private const float UmbralTironFuerteMs = 50f;

  private readonly float[] muestras = new float[CapacidadMuestras];
  private float[] ordenadas;
  private int cantidadMuestras;
  private float acumuladoMs;
  private float maximoMs;
  private int tirones;
  private int tironesFuertes;
  private float proximoReporte;
  private int gcInicial;

  private readonly FrameTiming[] timings = new FrameTiming[1];
  private double acumuladoCpuPrincipal;
  private double acumuladoCpuRender;
  private double acumuladoGpu;
  private int cantidadTimings;
  private bool timingsDisponibles;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  private static void CrearSiCorresponde()
  {
    if (!ArgumentoPresente())
    {
      return;
    }

    GameObject go = new GameObject("MedidorRendimiento");
    go.AddComponent<MedidorRendimiento>();
    DontDestroyOnLoad(go);
  }

  private static bool ArgumentoPresente()
  {
    try
    {
      string[] argumentos = Environment.GetCommandLineArgs();
      for (int i = 0; i < argumentos.Length; i++)
      {
        if (string.Equals(argumentos[i], ArgumentoActivacion, StringComparison.OrdinalIgnoreCase))
        {
          return true;
        }
      }
    }
    catch (Exception)
    {
      // Sin acceso a los argumentos: el medidor queda apagado.
    }

    return false;
  }

  private void Start()
  {
    ordenadas = new float[CapacidadMuestras];
    timingsDisponibles = FrameTimingManager.IsFeatureEnabled();
    Reiniciar();
    Debug.Log("[Rendimiento] Medidor activo. Reporte cada " + IntervaloReporteSegundos + " s. "
      + "Frame Timing Stats (CPU/GPU): " + (timingsDisponibles ? "si" : "no (activarlo en Player Settings para separar CPU y GPU)") + ".");
  }

  private void Update()
  {
    float ms = Time.unscaledDeltaTime * 1000f;
    if (cantidadMuestras < CapacidadMuestras)
    {
      muestras[cantidadMuestras++] = ms;
    }

    acumuladoMs += ms;
    if (ms > maximoMs) { maximoMs = ms; }
    if (ms > UmbralTironMs) { tirones++; }
    if (ms > UmbralTironFuerteMs) { tironesFuertes++; }

    if (timingsDisponibles)
    {
      FrameTimingManager.CaptureFrameTimings();
      if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
      {
        acumuladoCpuPrincipal += timings[0].cpuMainThreadFrameTime;
        acumuladoCpuRender += timings[0].cpuRenderThreadFrameTime;
        acumuladoGpu += timings[0].gpuFrameTime;
        cantidadTimings++;
      }
    }

    if (Time.unscaledTime >= proximoReporte)
    {
      Reportar();
      Reiniciar();
    }
  }

  private void Reiniciar()
  {
    cantidadMuestras = 0;
    acumuladoMs = 0f;
    maximoMs = 0f;
    tirones = 0;
    tironesFuertes = 0;
    acumuladoCpuPrincipal = 0d;
    acumuladoCpuRender = 0d;
    acumuladoGpu = 0d;
    cantidadTimings = 0;
    gcInicial = GC.CollectionCount(0);
    proximoReporte = Time.unscaledTime + IntervaloReporteSegundos;
  }

  private void Reportar()
  {
    if (cantidadMuestras == 0)
    {
      return;
    }

    float promedioMs = acumuladoMs / cantidadMuestras;
    Array.Copy(muestras, ordenadas, cantidadMuestras);
    Array.Sort(ordenadas, 0, cantidadMuestras);
    float p95 = ordenadas[Mathf.Clamp(Mathf.CeilToInt(cantidadMuestras * 0.95f) - 1, 0, cantidadMuestras - 1)];

    StringBuilder sb = new StringBuilder(256);
    sb.Append("[Rendimiento] contexto=").Append(Contexto());
    sb.Append("; escena=").Append(SceneManager.GetActiveScene().name);
    sb.Append("; FPS=").Append((1000f / Mathf.Max(0.01f, promedioMs)).ToString("0.0", Inv));
    sb.Append("; ms prom=").Append(promedioMs.ToString("0.0", Inv));
    sb.Append(" p95=").Append(p95.ToString("0.0", Inv));
    sb.Append(" max=").Append(maximoMs.ToString("0.0", Inv));
    sb.Append("; tirones>33ms=").Append(tirones);
    sb.Append(" >50ms=").Append(tironesFuertes);

    if (cantidadTimings > 0)
    {
      sb.Append("; CPU principal=").Append((acumuladoCpuPrincipal / cantidadTimings).ToString("0.0", Inv));
      sb.Append(" render=").Append((acumuladoCpuRender / cantidadTimings).ToString("0.0", Inv));
      sb.Append(" GPU=").Append((acumuladoGpu / cantidadTimings).ToString("0.0", Inv)).Append(" ms");
    }

    sb.Append("; memoria Unity=").Append((Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f)).ToString("0", Inv));
    sb.Append(" MB mono=").Append((GC.GetTotalMemory(false) / (1024f * 1024f)).ToString("0", Inv));
    sb.Append(" MB GC=").Append(GC.CollectionCount(0) - gcInicial);
    sb.Append("; calidad=").Append(QualitySettings.GetQualityLevel());
    sb.Append(" vSync=").Append(QualitySettings.vSyncCount);
    sb.Append(" ").Append(Screen.width).Append('x').Append(Screen.height);

    Debug.Log(sb.ToString());
  }

  private static string Contexto()
  {
    CampaignManager campaignManager = CampaignManager.Instance;
    if (campaignManager == null || campaignManager.scAdministradorEscenas == null)
    {
      return "menu";
    }

    return campaignManager.scAdministradorEscenas.escenaActual == 0 ? "campania" : "batalla";
  }
}
