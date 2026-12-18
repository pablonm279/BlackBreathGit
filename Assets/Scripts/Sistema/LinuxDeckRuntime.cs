using System;
using System.IO;
using UnityEngine;

public sealed class LinuxDeckRuntime : MonoBehaviour
{
  private const string PrefVsync = "gfx_vsync";
  private const string PrefFpsLimit = "gfx_fps_limit";
  private const string PrefCalidad = "graficos_index";
  private const string PrefSonidoSegundoPlano = "Background_Sound";

  // Guardado de seguridad en Steam Deck. El sistema congela el juego al suspender sin avisarle, y si la
  // bateria se agota suspendido se pierde lo jugado desde el ultimo autosave. Por eso, solo en el Deck:
  // - autosave periodico si paso este tiempo desde el ultimo (cuenta tambien los autosaves propios del juego),
  // - autosave al bajar la bateria (15 % y 5 %, descargando),
  // - autosave al perder el foco, si el sistema lo informa (con enfriamiento).
  // Siempre al slot automatico y solo cuando el juego permite guardar (nunca en batalla, tutorial, viaje,
  // combate pendiente ni con menus abiertos). Los slots manuales no se tocan.
  private const float IntervaloAutosaveSeguridadSegundos = 300f;
  private const float EnfriamientoAutosaveFocoSegundos = 60f;
  private const float IntervaloChequeoSegundos = 30f;
  // De menor a mayor: si al detectar ya esta muy baja, se guarda una sola vez por el umbral mas bajo.
  private static readonly int[] UmbralesBateria = { 5, 15 };
  private const string CarpetaFuentesEnergia = "/sys/class/power_supply";

  private static LinuxDeckRuntime instancia;

  private float proximoChequeo;
  private float ultimoAutosaveSeguridad = -1000f;
  private int ultimoUmbralBateriaGuardado = int.MaxValue;
  private bool bateriaBuscada;
  private string carpetaBateria;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  private static void CrearAntesDeCargarEscena()
  {
    if (!PlataformaRuntime.EsLinuxPlayer && !PlataformaRuntime.EsSteamDeck)
    {
      return;
    }

    AplicarPerfilInicialSteamDeck();

    if (instancia != null)
    {
      return;
    }

    GameObject go = new GameObject("LinuxDeckRuntime");
    instancia = go.AddComponent<LinuxDeckRuntime>();
    DontDestroyOnLoad(go);
  }

  public static int ResolverVSyncCount(bool vsyncHabilitado)
  {
    if (!vsyncHabilitado)
    {
      return 0;
    }

    return PlataformaRuntime.UsaPantallaDeckDeAltaFrecuencia ? 2 : 1;
  }

  private static void AplicarPerfilInicialSteamDeck()
  {
    if (!PlataformaRuntime.EsSteamDeck)
    {
      return;
    }

    bool huboCambios = false;
    if (!PlayerPrefs.HasKey(PrefVsync))
    {
      PlayerPrefs.SetInt(PrefVsync, 1);
      huboCambios = true;
    }

    if (!PlayerPrefs.HasKey(PrefFpsLimit))
    {
      PlayerPrefs.SetInt(PrefFpsLimit, 60);
      huboCambios = true;
    }

    if (!PlayerPrefs.HasKey(PrefCalidad) && QualitySettings.names.Length > 1)
    {
      const int calidadMedia = 1;
      QualitySettings.SetQualityLevel(calidadMedia, true);
      PlayerPrefs.SetInt(PrefCalidad, calidadMedia);
      huboCambios = true;
    }

    if (!PlayerPrefs.HasKey(PrefSonidoSegundoPlano))
    {
      PlayerPrefs.SetInt(PrefSonidoSegundoPlano, 0);
      huboCambios = true;
    }

    Application.runInBackground = PlayerPrefs.GetInt(PrefSonidoSegundoPlano, 0) == 1;

    if (huboCambios)
    {
      PlayerPrefs.Save();
    }
  }

  private void Awake()
  {
    if (instancia != null && instancia != this)
    {
      Destroy(gameObject);
      return;
    }

    instancia = this;
    DontDestroyOnLoad(gameObject);
  }

  private void Start()
  {
    Resolution resolucion = Screen.currentResolution;
    Debug.Log(
      $"[Plataforma] plataforma={Application.platform}; SO={SystemInfo.operatingSystem}; "
      + $"modelo={SystemInfo.deviceModel}; SteamDeck={PlataformaRuntime.EsSteamDeck}; "
      + $"GPU={SystemInfo.graphicsDeviceName}; API={SystemInfo.graphicsDeviceType}; "
      + $"pantalla={Screen.width}x{Screen.height}@{PlataformaRuntime.FrecuenciaPantallaHz:0.##}Hz "
      + $"(nativa {resolucion.width}x{resolucion.height}); calidad={QualitySettings.GetQualityLevel()}; "
      + $"vSync={QualitySettings.vSyncCount}; FPSObjetivo={Application.targetFrameRate}; "
      + $"segundoPlano={Application.runInBackground}; texturas={GraphicsQuality.GetTextures()}; "
      + $"particulas={GraphicsQuality.GetParticles()}; sombras={GraphicsQuality.GetShadows()}; "
      + $"bloom={GraphicsQuality.Current.bloom}; ajusteAuto={(PlataformaRuntime.EsSteamDeck && AjusteRendimientoSteamDeck.Activo)}.");
  }

  private void Update()
  {
    if (!PlataformaRuntime.EsSteamDeck)
    {
      return;
    }

    float ahora = Time.unscaledTime;
    if (ahora < proximoChequeo)
    {
      return;
    }
    proximoChequeo = ahora + IntervaloChequeoSegundos;

    if (RevisarBateriaBaja())
    {
      return;
    }

    if (SegundosDesdeUltimoAutosave() >= IntervaloAutosaveSeguridadSegundos)
    {
      IntentarAutosaveSeguridad("seguridad periodica Steam Deck");
    }
  }

  private void OnApplicationFocus(bool tieneFoco)
  {
    if (tieneFoco)
    {
      return;
    }

    PlayerPrefs.Save();

    if (PlataformaRuntime.EsSteamDeck
      && SegundosDesdeUltimoAutosave() >= EnfriamientoAutosaveFocoSegundos)
    {
      IntentarAutosaveSeguridad("perdida de foco Steam Deck");
    }
  }

  private void OnApplicationPause(bool pausada)
  {
    if (!pausada)
    {
      return;
    }

    PlayerPrefs.Save();
    IntentarAutosaveSeguridad("suspension Linux/Steam Deck");
  }

  private bool IntentarAutosaveSeguridad(string origen)
  {
    CampaignManager campaignManager = CampaignManager.Instance;
    if (campaignManager == null)
    {
      return false;
    }

    // Igual que el autosave pre-batalla: en viaje o con un combate pendiente no se guarda,
    // porque al cargar se reanudaria a mitad de camino.
    if (campaignManager.MoviendoCaravana || campaignManager.HayBatallaPendiente())
    {
      return false;
    }

    if (!campaignManager.PuedeGuardarCampania(out _))
    {
      return false;
    }

    ultimoAutosaveSeguridad = Time.unscaledTime;
    return campaignManager.TryAutosaveCampania(origen, out _);
  }

  // Toma el autosave mas reciente: el de este componente o cualquiera que el juego haya escrito
  // (pre-batalla, post-batalla, descanso...), mirando la fecha del archivo del slot automatico.
  private float SegundosDesdeUltimoAutosave()
  {
    float desdeSeguridad = Time.unscaledTime - ultimoAutosaveSeguridad;
    try
    {
      string ruta = SaveSlots.GetSlotPath(SaveSlots.AutoSlot);
      if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
      {
        double desdeArchivo = (DateTime.UtcNow - File.GetLastWriteTimeUtc(ruta)).TotalSeconds;
        if (desdeArchivo >= 0d && desdeArchivo < desdeSeguridad)
        {
          return (float)desdeArchivo;
        }
      }
    }
    catch (Exception)
    {
      // Sin acceso a la fecha del archivo: alcanza con el registro propio.
    }

    return desdeSeguridad;
  }

  // Devuelve true si en este chequeo se guardo por bateria baja.
  private bool RevisarBateriaBaja()
  {
    if (!LeerBateria(out int porcentaje, out bool descargando))
    {
      return false;
    }

    if (!descargando)
    {
      // Enchufado: se rearman los avisos para la proxima descarga.
      ultimoUmbralBateriaGuardado = int.MaxValue;
      return false;
    }

    for (int i = 0; i < UmbralesBateria.Length; i++)
    {
      int umbral = UmbralesBateria[i];
      if (porcentaje > umbral || umbral >= ultimoUmbralBateriaGuardado)
      {
        continue;
      }

      // Si ahora no se puede guardar (por ejemplo en batalla), se reintenta en el proximo chequeo.
      if (IntentarAutosaveSeguridad("bateria baja " + porcentaje + "% Steam Deck"))
      {
        ultimoUmbralBateriaGuardado = umbral;
        return true;
      }
      return false;
    }

    return false;
  }

  private bool LeerBateria(out int porcentaje, out bool descargando)
  {
    porcentaje = -1;
    descargando = false;

    // Build de Windows por Proton: Unity informa la bateria del sistema.
    if (SystemInfo.batteryStatus != BatteryStatus.Unknown && SystemInfo.batteryLevel >= 0f)
    {
      porcentaje = Mathf.RoundToInt(SystemInfo.batteryLevel * 100f);
      descargando = SystemInfo.batteryStatus == BatteryStatus.Discharging;
      return true;
    }

    // Linux nativo: se lee la bateria del kernel (en el Deck es /sys/class/power_supply/BAT1).
    if (Application.platform != RuntimePlatform.LinuxPlayer)
    {
      return false;
    }

    try
    {
      if (!bateriaBuscada)
      {
        bateriaBuscada = true;
        carpetaBateria = BuscarCarpetaBateria();
      }

      if (string.IsNullOrEmpty(carpetaBateria))
      {
        return false;
      }

      string capacidad = File.ReadAllText(Path.Combine(carpetaBateria, "capacity")).Trim();
      string estado = File.ReadAllText(Path.Combine(carpetaBateria, "status")).Trim();
      if (!int.TryParse(capacidad, System.Globalization.NumberStyles.Integer,
        System.Globalization.CultureInfo.InvariantCulture, out porcentaje))
      {
        return false;
      }

      descargando = string.Equals(estado, "Discharging", StringComparison.OrdinalIgnoreCase);
      return true;
    }
    catch (Exception)
    {
      // Si el sistema no expone la bateria, se deja de intentar.
      carpetaBateria = null;
      return false;
    }
  }

  private static string BuscarCarpetaBateria()
  {
    if (!Directory.Exists(CarpetaFuentesEnergia))
    {
      return null;
    }

    foreach (string carpeta in Directory.GetDirectories(CarpetaFuentesEnergia))
    {
      string rutaTipo = Path.Combine(carpeta, "type");
      if (File.Exists(rutaTipo)
        && string.Equals(File.ReadAllText(rutaTipo).Trim(), "Battery", StringComparison.OrdinalIgnoreCase)
        && File.Exists(Path.Combine(carpeta, "capacity")))
      {
        return carpeta;
      }
    }

    return null;
  }

  private void OnApplicationQuit()
  {
    PlayerPrefs.Save();
  }
}
