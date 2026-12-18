using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Que el juego se vea bien en cualquier proporcion de pantalla, sin cambiar nada en 16:9:
//
// 1. Camaras: con la configuracion de Unity por defecto el alto visible es fijo, asi que en pantallas mas angostas
//    que 16:9 (16:10 como el Steam Deck o 1920x1200, 4:3) se recortaban los costados: en batalla podian quedar
//    afuera las casillas de los bordes. Ahora cada camara del juego usa un "sensor" 16:9 con ajuste Overscan:
//    en 16:9 se ve exactamente igual; en pantallas mas anchas (ultrawide) se ve mas a los costados, como antes; y
//    en pantallas mas angostas se ve el mismo ancho que en 16:9 y un poco mas arriba y abajo.
//    Las cuentas que dependen del campo visual deben usar FovVerticalEfectivo (no camera.fieldOfView).
//
// 2. Fondos de pantalla completa con tamaño fijo (los del menu principal miden 2200x1200 sobre una pantalla de
//    referencia de 1920x1080): en ultrawide dejaban bandas vacias a los costados. Se agrandan lo justo para cubrir
//    la pantalla con el mismo margen sobrante que tienen en 16:9 (que usa el parallax). En 16:9 no cambian.
public sealed class AjusteAspectoPantalla : MonoBehaviour
{
  private const float AnchoSensor = 36f;
  private const float AltoSensor = 20.25f;     // 36 x 20,25 mm = 16:9
  private const float SegundosEntreRevisiones = 0.5f;

  private static AjusteAspectoPantalla instancia;
  private static readonly HashSet<int> camarasAjustadas = new HashSet<int>();
  private static readonly List<Image> imagenes = new List<Image>();
  private static readonly List<RawImage> imagenesCrudas = new List<RawImage>();
  private static Camera[] camaras = new Camera[8];

  private float proximaRevision;
  private int framesParaFondos = -1;

  // Campo visual vertical que realmente se ve (en grados). En pantallas mas angostas que 16:9 es mayor que
  // camera.fieldOfView, porque se conserva el ancho de 16:9.
  public static float FovVerticalEfectivo(Camera camara)
  {
    if (camara == null) { return 60f; }
    float fov = camara.fieldOfView;
    if (!camara.usePhysicalProperties || camara.gateFit != Camera.GateFitMode.Overscan) { return fov; }

    float aspectoSensor = camara.sensorSize.x / Mathf.Max(0.0001f, camara.sensorSize.y);
    float aspecto = camara.aspect;
    if (aspecto >= aspectoSensor) { return fov; }

    float tangente = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspectoSensor / Mathf.Max(0.0001f, aspecto);
    return 2f * Mathf.Atan(tangente) * Mathf.Rad2Deg;
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  private static void Crear()
  {
    if (instancia != null) { return; }
    GameObject go = new GameObject("AjusteAspectoPantalla");
    DontDestroyOnLoad(go);
    instancia = go.AddComponent<AjusteAspectoPantalla>();
  }

  private void OnEnable()
  {
    SceneManager.sceneLoaded += AlCargarEscena;
    framesParaFondos = 1;
  }

  private void OnDisable()
  {
    SceneManager.sceneLoaded -= AlCargarEscena;
  }

  private void AlCargarEscena(Scene escena, LoadSceneMode modo)
  {
    proximaRevision = 0f;
    // Un frame despues: el escalado de los Canvas (VisualPolishRuntime) ya se aplico.
    framesParaFondos = 1;
  }

  private void Update()
  {
    if (framesParaFondos >= 0 && framesParaFondos-- == 0)
    {
      AjustarFondosDeEscenas();
      // Tambien las camaras apagadas (la de batalla se prende recien al entrar en combate).
      foreach (Camera camara in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
      {
        if (camarasAjustadas.Add(camara.GetInstanceID())) { AjustarCamara(camara); }
      }
    }

    if (Time.unscaledTime < proximaRevision) { return; }
    proximaRevision = Time.unscaledTime + SegundosEntreRevisiones;
    AjustarCamaras();
  }

  // ---------------------------------------------------------------- camaras

  private static void AjustarCamaras()
  {
    int cantidad = Camera.allCamerasCount;
    if (camaras.Length < cantidad) { camaras = new Camera[cantidad * 2]; }
    Camera.GetAllCameras(camaras);
    for (int i = 0; i < cantidad; i++)
    {
      Camera camara = camaras[i];
      camaras[i] = null;
      if (camara == null || !camarasAjustadas.Add(camara.GetInstanceID())) { continue; }
      AjustarCamara(camara);
    }
  }

  private static void AjustarCamara(Camera camara)
  {
    // Solo camaras en perspectiva que dibujan en pantalla y no tienen ya una configuracion fisica propia.
    if (camara.orthographic || camara.targetTexture != null || camara.usePhysicalProperties) { return; }

    float fov = camara.fieldOfView;
    camara.usePhysicalProperties = true;
    camara.sensorSize = new Vector2(AnchoSensor, AltoSensor);
    camara.lensShift = Vector2.zero;
    camara.gateFit = Camera.GateFitMode.Overscan;
    camara.fieldOfView = fov;
  }

  // ---------------------------------------------------------------- fondos

  private static void AjustarFondosDeEscenas()
  {
    for (int s = 0; s < SceneManager.sceneCount; s++)
    {
      Scene escena = SceneManager.GetSceneAt(s);
      if (!escena.isLoaded) { continue; }
      foreach (GameObject raiz in escena.GetRootGameObjects())
      {
        imagenes.Clear();
        raiz.GetComponentsInChildren(true, imagenes);
        for (int i = 0; i < imagenes.Count; i++) { CubrirPantallaFondo.Evaluar(imagenes[i]); }

        imagenesCrudas.Clear();
        raiz.GetComponentsInChildren(true, imagenesCrudas);
        for (int i = 0; i < imagenesCrudas.Count; i++) { CubrirPantallaFondo.Evaluar(imagenesCrudas[i]); }
      }
    }

    imagenes.Clear();
    imagenesCrudas.Clear();
  }
}
