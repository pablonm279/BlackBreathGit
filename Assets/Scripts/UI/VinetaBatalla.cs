using UnityEngine;
using UnityEngine.UI;

// Viñeta sutil y permanente de la batalla: oscurece cada margen (9% del ancho/alto)
// con un gradiente que nace oscuro en el borde y se vuelve transparente hacia adentro.
// Se dibuja como primer hijo del Canvas raíz del HUD: queda sobre el mundo y debajo de la UI.
public class VinetaBatalla : MonoBehaviour
{
  private const float AnchoMargen = 0.09f;
  private const float AlphaBorde = 0.3f;
  private const int Tamanio = 512;

  private Image imagen;
  private Texture2D textura;
  private Sprite sprite;
  private TinteProvocacionHeroe tinteProvocacion;
  private static BattleManager batallaProvocacion;
  private static Unidad heroeProvocado, fuenteProvocacion;

  internal static void ActualizarProvocacion(BattleManager batalla, bool bloqueoUI)
  {
    var hero = batalla.unidadActiva;
    // El Canvas de turno también se apaga al salir de la escena de combate.
    bool turnoJugador = batalla.isActiveAndEnabled && !bloqueoUI
        && !batalla.PausaCombateActiva && !batalla.EsperaPorLecturaLogActiva
        && batalla.UICanvasTurnoJugador && batalla.UICanvasTurnoJugador.activeInHierarchy
        && hero && hero.isActiveAndEnabled && hero.HP_actual > 0
        && !hero.TurnoInterrumpidoPorDerribo && !hero.TryGetComponent<IAUnidad>(out _);
    var fuente = turnoJugador ? hero.ObtenerFuenteProvocacionEnCurso() : null;
    if (!fuente || fuente.EstaOcultoVisualmenteParaJugador())
    {
      LimpiarProvocacion(batalla);
      return;
    }

    batallaProvocacion = batalla;
    heroeProvocado = hero;
    fuenteProvocacion = fuente;
    if (batalla.TryGetComponent<VinetaBatalla>(out var visual)) visual.MostrarProvocacion(true);
  }

  internal static void LimpiarProvocacion(BattleManager batalla)
  {
    if (batallaProvocacion != batalla) return;
    batallaProvocacion = null;
    heroeProvocado = null;
    fuenteProvocacion = null;
    if (batalla && batalla.TryGetComponent<VinetaBatalla>(out var visual)) visual.MostrarProvocacion(false);
  }

  internal static MarcadorSiluetaUnidad.Provocacion MarcaProvocacion(Unidad unidad)
  {
    if (!unidad || !unidad.CasillaPosicion || unidad.HP_actual <= 0 || !batallaProvocacion || !batallaProvocacion.isActiveAndEnabled
        || !heroeProvocado || batallaProvocacion.unidadActiva != heroeProvocado || heroeProvocado.HP_actual <= 0
        || !fuenteProvocacion || !fuenteProvocacion.isActiveAndEnabled || fuenteProvocacion.HP_actual <= 0)
      return MarcadorSiluetaUnidad.Provocacion.Ninguna;

    return unidad == fuenteProvocacion ? MarcadorSiluetaUnidad.Provocacion.Fuente
        : unidad == heroeProvocado ? MarcadorSiluetaUnidad.Provocacion.Propia
        : MarcadorSiluetaUnidad.Provocacion.Atenuada;
  }

  private void MostrarProvocacion(bool mostrar)
  {
    if (!imagen) return;
    if (!tinteProvocacion && mostrar)
    {
      var hijo = new GameObject("Borde de provocación", typeof(RectTransform), typeof(CanvasRenderer));
      RectTransform rt = (RectTransform)hijo.transform;
      rt.SetParent(imagen.transform.parent, false);
      rt.SetSiblingIndex(imagen.transform.GetSiblingIndex() + 1);
      rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
      rt.offsetMin = rt.offsetMax = Vector2.zero;
      tinteProvocacion = hijo.AddComponent<TinteProvocacionHeroe>();
      tinteProvocacion.raycastTarget = false;
    }
    if (tinteProvocacion && tinteProvocacion.gameObject.activeSelf != mostrar)
      tinteProvocacion.gameObject.SetActive(mostrar);
    if (mostrar && tinteProvocacion)
    {
      Color color = new Color32(150, 30, 26, AccessibilitySettings.ReduceFlashes ? (byte)19 : (byte)32);
      if (tinteProvocacion.color != color) tinteProvocacion.color = color;
    }
  }

  public static void Instalar(BattleManager batalla)
  {
    if (batalla == null || batalla.TryGetComponent<VinetaBatalla>(out _))
    {
      return;
    }

    GameObject referencia = batalla.txtSeleccionaobj != null ? batalla.txtSeleccionaobj : batalla.UICanvasTurnoJugador;
    Canvas canvas = referencia != null ? referencia.GetComponentInParent<Canvas>(true) : null;
    if (canvas == null)
    {
      return;
    }

    VinetaBatalla vineta = batalla.gameObject.AddComponent<VinetaBatalla>();
    vineta.Crear(canvas.rootCanvas != null ? canvas.rootCanvas : canvas);
  }

  private void Crear(Canvas canvas)
  {
    textura = new Texture2D(Tamanio, Tamanio, TextureFormat.RGBA32, false)
    {
      name = "VinetaBatallaTexture",
      filterMode = FilterMode.Bilinear,
      wrapMode = TextureWrapMode.Clamp
    };

    float[] perfil = new float[Tamanio];
    for (int i = 0; i < Tamanio; i++)
    {
      float u = (i + 0.5f) / Tamanio;
      float distanciaBorde = Mathf.Min(u, 1f - u);
      float t = 1f - Mathf.Clamp01(distanciaBorde / AnchoMargen);
      perfil[i] = t * t * (3f - 2f * t);
    }

    Color32[] pixeles = new Color32[Tamanio * Tamanio];
    for (int y = 0; y < Tamanio; y++)
    {
      for (int x = 0; x < Tamanio; x++)
      {
        float a = 1f - (1f - perfil[x]) * (1f - perfil[y]);
        pixeles[y * Tamanio + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * AlphaBorde * 255f));
      }
    }
    textura.SetPixels32(pixeles);
    textura.Apply(false, true);

    sprite = Sprite.Create(textura, new Rect(0f, 0f, Tamanio, Tamanio), new Vector2(0.5f, 0.5f), 100f);
    sprite.name = "VinetaBatallaSprite";

    GameObject go = new GameObject("VinetaBatalla", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    RectTransform rect = go.GetComponent<RectTransform>();
    rect.SetParent(canvas.transform, false);
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = Vector2.zero;
    rect.offsetMax = Vector2.zero;
    rect.SetAsFirstSibling();

    imagen = go.GetComponent<Image>();
    imagen.sprite = sprite;
    imagen.color = Color.white;
    imagen.raycastTarget = false;
    imagen.preserveAspect = false;
    go.SetActive(isActiveAndEnabled);
  }

  private void OnEnable()
  {
    if (imagen != null)
    {
      imagen.gameObject.SetActive(true);
    }
  }

  private void OnDisable()
  {
    MostrarProvocacion(false);
    if (imagen != null)
    {
      imagen.gameObject.SetActive(false);
    }
  }

  private void OnDestroy()
  {
    if (tinteProvocacion) Destroy(tinteProvocacion.gameObject);
    if (imagen != null) { Destroy(imagen.gameObject); }
    if (sprite != null) { Destroy(sprite); }
    if (textura != null) { Destroy(textura); }
  }
}

// El centro queda transparente; el HUD, sus raycasts y el movimiento no cambian.
internal sealed class TinteProvocacionHeroe : MaskableGraphic
{
  static readonly float[] Ejes = {0f, .036f, .09f, .15f, .85f, .91f, .964f, 1f};
  static readonly float[] Tinta = {1f, .70f, .27f, 0f, 0f, .27f, .70f, 1f};

  protected override void OnPopulateMesh(VertexHelper m)
  {
    m.Clear();
    Rect r = rectTransform.rect;
    for (int y = 0; y < Ejes.Length; y++)
    for (int x = 0; x < Ejes.Length; x++)
    {
      Color c = color;
      c.a *= 1f - (1f - Tinta[x]) * (1f - Tinta[y]);
      m.AddVert(new Vector3(r.xMin + Ejes[x] * r.width,r.yMin + Ejes[y] * r.height,0f), c, Vector2.zero);
      if (x == 0 || y == 0) continue;
      int i = m.currentVertCount - 1;
      int j = i - Ejes.Length;
      m.AddTriangle(j - 1,i - 1,i);
      m.AddTriangle(j - 1,i,j);
    }
  }
}
