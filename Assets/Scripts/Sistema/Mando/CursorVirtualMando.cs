using UnityEngine;
using UnityEngine.UI;

// Cursor por software del modo mando. Usa la misma textura y hotspot que CursorVisualManager aplica al
// cursor del sistema (normal, interactivo, presionado, alerta), al mismo tamano en pixeles de pantalla.
// Si el juego usa el cursor del sistema operativo (sin textura), dibuja una flecha simple de alto contraste.
[DefaultExecutionOrder(10000)]
public sealed class CursorVirtualMando : MonoBehaviour
{
  // Las texturas del cursor pueden ser grandes (el sistema operativo las achica al tamano de su cursor).
  // El cursor virtual se dibuja a un tamano parecido: ~40 px a 1080p, un poco mas grande en Steam Deck.
  private const float LadoReferencia1080p = 40f;
  private const float FactorSteamDeck = 1.25f;
  private const float LadoMinimo = 24f;
  private const float LadoMaximo = 72f;

  private Canvas canvas;
  private RectTransform rect;
  private RawImage imagen;
  // Ayudas junto al cursor: A (usar), X (clic derecho) y B (cancelar la habilidad que se esta apuntando).
  private static readonly GlifoMando[] GlifosPista = { GlifoMando.Sur, GlifoMando.Oeste, GlifoMando.Este };
  private readonly Image[] pistas = new Image[3];
  private FamiliaGlifosMando familiaPista;
  private bool pistaCargada;
  private Texture2D flechaPredeterminada;
  private Texture texturaMostrada;
  private Vector2 hotspotMostrado = new Vector2(-1f, -1f);
  private int altoPantallaMostrado = -1;
  private bool visible;

  public static CursorVirtualMando Crear(Transform padre)
  {
    GameObject canvasGo = new GameObject("CursorVirtualMando");
    canvasGo.transform.SetParent(padre, false);

    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = short.MaxValue;
    canvas.pixelPerfect = true;

    GameObject imagenGo = new GameObject("Cursor");
    imagenGo.transform.SetParent(canvasGo.transform, false);
    RawImage imagen = imagenGo.AddComponent<RawImage>();
    imagen.raycastTarget = false;

    CursorVirtualMando cursor = canvasGo.AddComponent<CursorVirtualMando>();
    for (int i = 0; i < cursor.pistas.Length; i++)
    {
      GameObject pistaGo = new GameObject("PistaBoton" + GlifosPista[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
      pistaGo.transform.SetParent(canvasGo.transform, false);
      Image pista = pistaGo.GetComponent<Image>();
      pista.raycastTarget = false;
      pista.preserveAspect = true;
      pista.enabled = false;
      RectTransform rectPista = pista.rectTransform;
      rectPista.anchorMin = rectPista.anchorMax = Vector2.zero;
      rectPista.pivot = new Vector2(0f, 1f);
      cursor.pistas[i] = pista;
    }
    cursor.canvas = canvas;
    cursor.rect = imagen.rectTransform;
    cursor.rect.anchorMin = Vector2.zero;
    cursor.rect.anchorMax = Vector2.zero;
    cursor.imagen = imagen;
    cursor.Mostrar(false);
    return cursor;
  }

  public void Mostrar(bool mostrar)
  {
    visible = mostrar;
    if (imagen != null)
    {
      imagen.enabled = mostrar;
    }

    if (!mostrar)
    {
      for (int i = 0; i < pistas.Length; i++)
      {
        if (pistas[i] != null) { pistas[i].enabled = false; }
      }
    }

    // Oculto, el Canvas queda apagado: hay codigo del juego que busca el mayor sortingOrder entre los Canvas
    // activos para poner algo encima, y no debe tomar en cuenta este.
    if (canvas != null)
    {
      canvas.enabled = mostrar;
    }
  }

  private void LateUpdate()
  {
    if (!visible || imagen == null) { return; }

    // Otro script (o el sistema operativo al recuperar el foco) puede volver a mostrar el cursor del mouse.
    if (Cursor.visible) { Cursor.visible = false; }

    Texture2D textura = CursorVisualManager.TexturaActual;
    Vector2 hotspot = CursorVisualManager.HotspotActual;
    if (textura == null)
    {
      textura = ObtenerFlechaPredeterminada();
      hotspot = new Vector2(1f, 1f);
    }

    if (textura != texturaMostrada || hotspot != hotspotMostrado || Screen.height != altoPantallaMostrado)
    {
      texturaMostrada = textura;
      hotspotMostrado = hotspot;
      altoPantallaMostrado = Screen.height;
      imagen.texture = textura;
      float ancho = Mathf.Max(1f, textura.width);
      float alto = Mathf.Max(1f, textura.height);
      float ladoObjetivo = Mathf.Clamp(
        Mathf.Round(LadoReferencia1080p * (Screen.height / 1080f) * (PlataformaRuntime.EsSteamDeck ? FactorSteamDeck : 1f)),
        LadoMinimo, LadoMaximo);
      // Nunca mas grande que la textura original; el lado mas largo manda y se respeta la proporcion.
      float escala = Mathf.Min(1f, ladoObjetivo / Mathf.Max(ancho, alto));
      rect.sizeDelta = new Vector2(Mathf.Round(ancho * escala), Mathf.Round(alto * escala));
      // El hotspot de Cursor.SetCursor se mide desde la esquina superior izquierda.
      rect.pivot = new Vector2(Mathf.Clamp01(hotspot.x / ancho), 1f - Mathf.Clamp01(hotspot.y / alto));
    }

    Vector2 posicion = EntradaMando.PosicionCursor;
    rect.anchoredPosition = new Vector2(Mathf.Round(posicion.x), Mathf.Round(posicion.y));
    ActualizarPista(posicion);
  }

  private void ActualizarPista(Vector2 posicion)
  {
    if (pistas[0] == null) { return; }

    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (!pistaCargada || familia != familiaPista)
    {
      for (int i = 0; i < pistas.Length; i++)
      {
        pistas[i].sprite = GlifosMando.Obtener(GlifosPista[i], familia);
      }

      familiaPista = familia;
      pistaCargada = true;
    }

    BattleManager batalla = BattleManager.Instance;
    bool apuntando = batalla != null && batalla.isActiveAndEnabled && batalla.PuedeCancelarObjetivoConMando;
    bool sobreUsable = EntradaMando.CursorSobreInteractuable;
    bool mostrarX = sobreUsable && EntradaMando.CursorSobreClicDerecho;

    // En fila, abajo a la derecha de la punta del cursor, a un tamano proporcional al cursor.
    float ladoCursor = Mathf.Max(rect.sizeDelta.x, rect.sizeDelta.y);
    float lado = Mathf.Max(PlataformaRuntime.EsSteamDeck ? 23f : 18f, Mathf.Round(ladoCursor * 0.6f));
    int cantidad = (sobreUsable ? 1 : 0) + (mostrarX ? 1 : 0) + (apuntando ? 1 : 0);
    float ancho = cantidad * (lado + 2f) - 2f;
    float x = posicion.x + ladoCursor * 0.55f;
    float y = posicion.y - ladoCursor * 0.6f;
    if (x + ancho > Screen.width - 2f) { x = posicion.x - ancho - 4f; }
    if (y - lado < 2f) { y = posicion.y + lado + 4f; }
    x = Mathf.Clamp(x, 2f, Screen.width - ancho - 2f);
    y = Mathf.Clamp(y, lado + 2f, Screen.height - 2f);
    for (int i = 0; i < pistas.Length; i++)
    {
      Image pista = pistas[i];
      bool pedida = i == 0 ? sobreUsable : (i == 1 ? mostrarX : apuntando);
      bool visiblePista = pedida && pista.sprite != null;
      if (pista.enabled != visiblePista) { pista.enabled = visiblePista; }
      if (!visiblePista) { continue; }

      RectTransform rectPista = pista.rectTransform;
      rectPista.sizeDelta = new Vector2(lado, lado);
      rectPista.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
      x += lado + 2f;
    }
  }

  private Texture2D ObtenerFlechaPredeterminada()
  {
    if (flechaPredeterminada != null) { return flechaPredeterminada; }

    const int Tamano = 32;
    // Flecha clasica en coordenadas con origen arriba a la izquierda.
    Vector2[] poligono =
    {
      new Vector2(1f, 1f), new Vector2(1f, 23f), new Vector2(7f, 18f), new Vector2(11f, 27f),
      new Vector2(15f, 25f), new Vector2(11f, 16f), new Vector2(18f, 16f)
    };

    bool[,] relleno = new bool[Tamano, Tamano];
    for (int y = 0; y < Tamano; y++)
    {
      for (int x = 0; x < Tamano; x++)
      {
        relleno[x, y] = DentroPoligono(new Vector2(x + 0.5f, y + 0.5f), poligono);
      }
    }

    Color32[] pixeles = new Color32[Tamano * Tamano];
    Color32 blanco = new Color32(255, 255, 255, 255);
    Color32 negro = new Color32(0, 0, 0, 255);
    Color32 transparente = new Color32(0, 0, 0, 0);
    for (int y = 0; y < Tamano; y++)
    {
      for (int x = 0; x < Tamano; x++)
      {
        Color32 color = transparente;
        if (relleno[x, y])
        {
          color = blanco;
        }
        else if (TieneVecinoRelleno(relleno, x, y, Tamano))
        {
          color = negro;
        }

        // Texture2D empieza abajo: se invierte la fila.
        pixeles[(Tamano - 1 - y) * Tamano + x] = color;
      }
    }

    flechaPredeterminada = new Texture2D(Tamano, Tamano, TextureFormat.RGBA32, false);
    flechaPredeterminada.filterMode = FilterMode.Point;
    flechaPredeterminada.wrapMode = TextureWrapMode.Clamp;
    flechaPredeterminada.SetPixels32(pixeles);
    flechaPredeterminada.Apply(false, true);
    return flechaPredeterminada;
  }

  private static bool TieneVecinoRelleno(bool[,] relleno, int x, int y, int tamano)
  {
    for (int dy = -1; dy <= 1; dy++)
    {
      for (int dx = -1; dx <= 1; dx++)
      {
        int nx = x + dx;
        int ny = y + dy;
        if (nx >= 0 && ny >= 0 && nx < tamano && ny < tamano && relleno[nx, ny])
        {
          return true;
        }
      }
    }

    return false;
  }

  private static bool DentroPoligono(Vector2 punto, Vector2[] poligono)
  {
    bool dentro = false;
    for (int i = 0, j = poligono.Length - 1; i < poligono.Length; j = i++)
    {
      Vector2 a = poligono[i];
      Vector2 b = poligono[j];
      if ((a.y > punto.y) != (b.y > punto.y)
        && punto.x < (b.x - a.x) * (punto.y - a.y) / (b.y - a.y) + a.x)
      {
        dentro = !dentro;
      }
    }

    return dentro;
  }

  private void OnDestroy()
  {
    if (flechaPredeterminada != null)
    {
      Destroy(flechaPredeterminada);
    }
  }
}
