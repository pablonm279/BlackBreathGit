using UnityEngine;
using UnityEngine.UI;

// Pequeño glifo del mando en la esquina de un boton de la UI (terminar turno, mejoras, opciones, cerrar...)
// que indica que boton del mando hace lo mismo. Solo se ve mientras el jugador usa el mando; no toca el boton
// ni su layout (la imagen ignora los LayoutGroup y no recibe clics). Un boton puede tener una insignia por esquina.
public sealed class InsigniaGlifoMando : MonoBehaviour
{
  private const float FactorTamano = 0.42f;
  private const float TamanoMinimo = 18f;
  private const float TamanoMaximo = 34f;

  private static readonly System.Collections.Generic.List<InsigniaGlifoMando> existentes = new();
  private GlifoMando glifo = GlifoMando.Ninguno;
  private Vector2 esquina = new Vector2(1f, 1f);
  private GlifoMando glifoAplicado = GlifoMando.Ninguno;
  private FamiliaGlifosMando familiaAplicada;
  private Image imagen;
  private Canvas lienzo;
  private float ladoAplicado = -1f;

  public GlifoMando Glifo
  {
    get => glifo;
    set => glifo = value;
  }

  // esquina: (1,1) arriba a la derecha (por defecto), (0,1) arriba a la izquierda, (0,0) abajo a la izquierda...
  public static InsigniaGlifoMando Asegurar(GameObject objetivo, GlifoMando glifo)
  {
    return Asegurar(objetivo, glifo, new Vector2(1f, 1f));
  }

  public static InsigniaGlifoMando Asegurar(GameObject objetivo, GlifoMando glifo, Vector2 esquina)
  {
    if (objetivo == null || glifo == GlifoMando.Ninguno || !(objetivo.transform is RectTransform)) { return null; }

    InsigniaGlifoMando insignia = Buscar(objetivo, esquina);
    if (insignia == null)
    {
      insignia = objetivo.AddComponent<InsigniaGlifoMando>();
      insignia.esquina = esquina;
    }

    insignia.glifo = glifo;
    return insignia;
  }

  internal static InsigniaGlifoMando Buscar(GameObject objetivo, Vector2 esquina)
  {
    objetivo.GetComponents(existentes);
    for (int i = 0; i < existentes.Count; i++)
    {
      if (existentes[i].esquina == esquina) { return existentes[i]; }
    }
    return null;
  }

  private void LateUpdate()
  {
    bool mostrar = glifo != GlifoMando.Ninguno && EntradaMando.MostrarGlifos;
    if (!mostrar)
    {
      if (imagen != null && imagen.enabled) { imagen.enabled = false; }
      return;
    }

    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (imagen == null || glifoAplicado != glifo || familiaAplicada != familia)
    {
      Sprite sprite = GlifosMando.Obtener(glifo, familia);
      if (sprite == null) { return; }
      AsegurarImagen();
      imagen.sprite = sprite;
      glifoAplicado = glifo;
      familiaAplicada = familia;
    }

    AjustarTamano();
    if (!imagen.enabled) { imagen.enabled = true; }
  }

  private void AsegurarImagen()
  {
    if (imagen != null) { return; }

    GameObject objeto = new GameObject("InsigniaGlifoMando", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
    objeto.layer = gameObject.layer;
    RectTransform rect = (RectTransform)objeto.transform;
    rect.SetParent(transform, false);
    rect.SetAsLastSibling();
    rect.anchorMin = rect.anchorMax = esquina;
    rect.pivot = new Vector2(0.5f, 0.5f);
    objeto.GetComponent<LayoutElement>().ignoreLayout = true;
    lienzo = GetComponentInParent<Canvas>();
    imagen = objeto.GetComponent<Image>();
    imagen.raycastTarget = false;
    imagen.preserveAspect = true;
    imagen.enabled = false;
  }

  private void AjustarTamano()
  {
    Rect rectBoton = ((RectTransform)transform).rect;
    float lado = Mathf.Clamp(Mathf.Min(rectBoton.width, rectBoton.height) * FactorTamano, TamanoMinimo, TamanoMaximo);
    if (lienzo && lienzo.rootCanvas.renderMode != RenderMode.WorldSpace)
    {
      Canvas raiz = lienzo.rootCanvas;
      float escala = Mathf.Abs(transform.lossyScale.y / raiz.transform.lossyScale.y) * raiz.scaleFactor;
      float minimoPx = PlataformaRuntime.EsSteamDeck ? 25f : 20f;
      if (escala > 0.001f) { lado = Mathf.Max(lado, minimoPx / escala); }
    }
    if (Mathf.Approximately(lado, ladoAplicado)) { return; }
    ladoAplicado = lado;

    RectTransform rect = imagen.rectTransform;
    rect.sizeDelta = new Vector2(lado, lado);
    // En una esquina: centro un poco hacia adentro, sobresale apenas del boton.
    // En el medio de un lado ((0,0.5), (1,0.5)...): afuera del boton, al lado, sin tapar el texto.
    bool alLado = Mathf.Approximately(esquina.x, 0.5f) || Mathf.Approximately(esquina.y, 0.5f);
    float adentro = alLado ? -lado * 0.65f : lado * 0.3f;
    float x = Mathf.Approximately(esquina.x, 0.5f) ? 0f : (esquina.x > 0.5f ? -adentro : adentro);
    float y = Mathf.Approximately(esquina.y, 0.5f) ? 0f : (esquina.y > 0.5f ? -adentro : adentro);
    rect.anchoredPosition = new Vector2(x, y);
  }

  private void OnDestroy()
  {
    if (imagen != null)
    {
      Destroy(imagen.gameObject);
    }
  }
}
