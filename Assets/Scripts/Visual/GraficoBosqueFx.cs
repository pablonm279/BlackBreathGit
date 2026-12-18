using UnityEngine;
using UnityEngine.UI;

/// <summary>Una malla con atlas compartido por efecto. Las medidas se expresan en alturas del objetivo.</summary>
public abstract class GraficoBosqueFx : Graphic
{
  protected Unidad objetivo;
  protected float tiempo;

  protected static T SobreUnidad<T>(Transform padre, Unidad unidad, int orden) where T : GraficoBosqueFx
  {
    // Una unidad de dibujo equivale a una altura de personaje, incluso con el prefab volteado.
    float altura = VfxKit.Cas * VfxKit.Esc(unidad);
    Vector3 pies = unidad.transform.position;
    var npc = SecuenciaNPC.De(unidad);
    if (npc != null)
    {
      pies = npc.PuntoIlustrado(0f);
      altura = Vector3.Distance(pies, npc.PuntoIlustrado(1f));
    }
    else if (unidad.uImage != null)
    {
      RectTransform imagen = unidad.uImage.rectTransform;
      float altoImagen = imagen.TransformVector(Vector3.up * imagen.rect.height).magnitude;
      altura = Mathf.Clamp(altoImagen * .92f, altura * .78f, altura * 1.55f);
    }
    var fx = CrearMalla<T>(padre, altura);
    fx.canvas.transform.position = pies + Vector3.up * (.5f * altura);
    RenderOrderHelper.OrdenarCanvasEncima(fx.canvas, unidad.transform, orden);
    fx.objetivo = unidad;
    return fx;
  }

  protected static T CrearMalla<T>(Transform padre, float altura) where T : GraficoBosqueFx
  {
    var go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(Canvas));
    var rect = (RectTransform)go.transform;
    if (padre != null) rect.SetParent(padre, false);
    var lienzo = go.GetComponent<Canvas>();
    lienzo.renderMode = RenderMode.WorldSpace;
    lienzo.overrideSorting = true;
    rect.localScale = new Vector3(altura / Mathf.Max(.001f, Mathf.Abs(rect.lossyScale.x)),
      altura / Mathf.Max(.001f, Mathf.Abs(rect.lossyScale.y)), 1f);
    rect.sizeDelta = Vector2.one * 2f;
    var malla = new GameObject("Trazos", typeof(RectTransform), typeof(CanvasRenderer));
    malla.transform.SetParent(rect, false);
    var fx = malla.AddComponent<T>();
    fx.rectTransform.sizeDelta = rect.sizeDelta;
    fx.raycastTarget = false;
    return fx;
  }

  // Conservar la toma adjunta sin instanciar los emisores ni las imágenes del prefab anterior.
  internal static void CopiarSonido(GameObject prefab, GameObject destino)
  {
    if (!prefab) return;
    var sonido = prefab.GetComponentInChildren<ReproducirSonidoAdjunto>(true);
    if (sonido && sonido.clip) ComponentCopier.CopyComponent(sonido, destino);
  }

  protected virtual void Update()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
    tiempo += Time.deltaTime;
    SetVerticesDirty();
  }

  static Texture2D atlas;
  public override Texture mainTexture => atlas ? atlas : (atlas = Resources.Load<Texture2D>("VFX/EspinoYPerdicion"));

  // Recortes en píxeles desde la esquina superior izquierda de la lámina.
  protected static readonly Rect Craneo = new Rect(1, 2, 665, 847);
  protected static readonly Rect Humo = new Rect(680, 2, 572, 852);
  protected static readonly Rect Pua = new Rect(32, 1075, 1194, 178);
  protected static Vector2 UV(float x, float y) => new Vector2(x / 1254f, 1f - y / 1254f);

  protected static void Estampa(VertexHelper vh, Rect zona, Vector2 centro, Vector2 eje, float alto, Color tinte)
  {
    Vector2 d = eje * .5f;
    Vector2 n = new Vector2(-eje.y, eje.x).normalized * (alto * .5f);
    int i = vh.currentVertCount;
    vh.AddVert(centro - d - n, tinte, UV(zona.xMin, zona.yMax));
    vh.AddVert(centro - d + n, tinte, UV(zona.xMin, zona.yMin));
    vh.AddVert(centro + d + n, tinte, UV(zona.xMax, zona.yMin));
    vh.AddVert(centro + d - n, tinte, UV(zona.xMax, zona.yMax));
    vh.AddTriangle(i, i + 1, i + 2);
    vh.AddTriangle(i, i + 2, i + 3);
  }

  protected static void Astilla(VertexHelper vh, Vector2 p, Vector2 d, float ancho, Color c)
  {
    Vector2 n = new Vector2(-d.y, d.x).normalized * ancho;
    int i = vh.currentVertCount;
    vh.AddVert(p - n, c, UV(182, 1125));
    vh.AddVert(p + n, c, UV(227, 1150));
    vh.AddVert(p + d, c, UV(370, 1112));
    vh.AddTriangle(i, i + 1, i + 2);
  }
}
