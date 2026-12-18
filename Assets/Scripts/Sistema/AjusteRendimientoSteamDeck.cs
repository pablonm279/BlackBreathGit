using UnityEngine;
using UnityEngine.SceneManagement;

// Solo en Steam Deck: si el juego no llega a sus FPS de forma sostenida, baja un detalle grafico por vez hasta
// que llegue. Orden (de lo que mas cuesta y menos se nota a lo que mas se nota):
//   1. particulas en Baja   2. sombras en Baja   3. sin bloom   4. sin sombras
//
// - Mide solo jugando (campania o batalla), con el juego en foco, y descarta las cargas (cuadros de mas de 250 ms)
//   y los 10 s posteriores a cargar una escena o a cambiar un detalle.
// - Un cuadro es "lento" si tarda mas de 1,35 veces lo que permite el objetivo (16,7 ms a 60 FPS, 22,2 ms a 45).
//   Si en dos ventanas seguidas de 20 s mas del 15 % de los cuadros son lentos, baja el siguiente detalle.
// - Nunca sube nada solo. Los cambios se guardan como cualquier ajuste del jugador (Opciones > Graficos los muestra
//   y el preset pasa a "Personalizado"), asi que se pueden revertir eligiendo una calidad.
// - Si el jugador toca cualquier opcion grafica, el ajuste automatico se apaga para siempre en ese Deck: manda el.
// - Cada cambio queda en el Player.log con la linea "[Rendimiento] ajuste automatico".
public sealed class AjusteRendimientoSteamDeck : MonoBehaviour
{
  private const string PrefActivo = "deck_ajuste_auto";
  private const float SegundosVentana = 20f;
  private const float SegundosEspera = 10f;
  private const float FactorCuadroLento = 1.35f;
  private const float ProporcionLentosMaxima = 0.15f;
  private const float CuadroDeCarga = 0.25f;
  private const int VentanasMalasParaBajar = 2;

  private static AjusteRendimientoSteamDeck instancia;

  private bool aplicando;
  private float esperarHasta;
  private float inicioVentana = -1f;
  private int cuadros;
  private int lentos;
  private int ventanasMalas;

  public static bool Activo
  {
    get { return PlayerPrefs.GetInt(PrefActivo, 1) == 1; }
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  private static void Crear()
  {
    if (!PlataformaRuntime.EsSteamDeck || instancia != null || !Activo)
    {
      return;
    }

    GameObject go = new GameObject("AjusteRendimientoSteamDeck");
    DontDestroyOnLoad(go);
    instancia = go.AddComponent<AjusteRendimientoSteamDeck>();
  }

  private void OnEnable()
  {
    GraphicsQuality.Changed += AlCambiarGraficos;
    SceneManager.sceneLoaded += AlCargarEscena;
    Esperar();
  }

  private void OnDisable()
  {
    GraphicsQuality.Changed -= AlCambiarGraficos;
    SceneManager.sceneLoaded -= AlCargarEscena;
  }

  private void AlCambiarGraficos()
  {
    if (aplicando) { return; }

    // El jugador eligio algo en Opciones: a partir de ahora decide el.
    PlayerPrefs.SetInt(PrefActivo, 0);
    PlayerPrefs.Save();
    Debug.Log("[Rendimiento] ajuste automatico apagado: el jugador cambio las opciones graficas.");
    Destroy(gameObject);
  }

  private void AlCargarEscena(Scene escena, LoadSceneMode modo)
  {
    Esperar();
  }

  private void Esperar()
  {
    esperarHasta = Time.unscaledTime + SegundosEspera;
    inicioVentana = -1f;
    cuadros = 0;
    lentos = 0;
  }

  private void Update()
  {
    float dt = Time.unscaledDeltaTime;
    float ahora = Time.unscaledTime;
    if (!Application.isFocused || !Jugando() || dt > CuadroDeCarga)
    {
      return;
    }

    if (ahora < esperarHasta)
    {
      return;
    }

    if (inicioVentana < 0f)
    {
      inicioVentana = ahora;
    }

    cuadros++;
    if (dt > PresupuestoCuadro() * FactorCuadroLento)
    {
      lentos++;
    }

    if (ahora - inicioVentana < SegundosVentana)
    {
      return;
    }

    float proporcion = cuadros > 0 ? lentos / (float)cuadros : 0f;
    ventanasMalas = proporcion > ProporcionLentosMaxima ? ventanasMalas + 1 : 0;
    inicioVentana = ahora;
    cuadros = 0;
    lentos = 0;

    if (ventanasMalas >= VentanasMalasParaBajar)
    {
      ventanasMalas = 0;
      if (!BajarUnDetalle(proporcion))
      {
        // Ya no queda nada para bajar.
        enabled = false;
      }
    }
  }

  private static bool Jugando()
  {
    CampaignManager campania = CampaignManager.Instance;
    return campania != null && campania.isActiveAndEnabled && Time.timeScale > 0f;
  }

  // Tiempo por cuadro que permite el objetivo: refresco / intervalo de vSync, o el limite de FPS sin vSync.
  private static float PresupuestoCuadro()
  {
    float hz = Mathf.Max(30f, PlataformaRuntime.FrecuenciaPantallaHz);
    float objetivo = QualitySettings.vSyncCount > 0
      ? hz / QualitySettings.vSyncCount
      : (Application.targetFrameRate > 0 ? Mathf.Min(Application.targetFrameRate, hz) : hz);
    return 1f / Mathf.Max(20f, objetivo);
  }

  private bool BajarUnDetalle(float proporcion)
  {
    string cambio = null;
    aplicando = true;
    try
    {
      if (GraphicsQuality.GetParticles() > GraphicsQuality.ParticleOption.Low)
      {
        GraphicsQuality.SetParticles(GraphicsQuality.ParticleOption.Low);
        cambio = "particulas en Baja";
      }
      else if (GraphicsQuality.GetShadows() > GraphicsQuality.ShadowOption.Low)
      {
        GraphicsQuality.SetShadows(GraphicsQuality.ShadowOption.Low);
        cambio = "sombras en Baja";
      }
      else if (GraphicsQuality.Current.bloom)
      {
        GraphicsQuality.SetBloom(false);
        cambio = "sin bloom";
      }
      else if (GraphicsQuality.GetShadows() > GraphicsQuality.ShadowOption.Off)
      {
        GraphicsQuality.SetShadows(GraphicsQuality.ShadowOption.Off);
        cambio = "sin sombras";
      }

      if (cambio != null)
      {
        VisualPolishRuntime.ApplyPostProcessingPrefsNow();
      }
    }
    finally
    {
      aplicando = false;
    }

    if (cambio == null)
    {
      Debug.Log("[Rendimiento] ajuste automatico: no queda ningun detalle para bajar.");
      return false;
    }

    Debug.Log($"[Rendimiento] ajuste automatico: {cambio} ({proporcion:P0} de cuadros lentos, objetivo {1f / PresupuestoCuadro():0} FPS).");
    Esperar();
    return true;
  }
}
