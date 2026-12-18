using UnityEngine;
using UnityEngine.UI;

// Agranda un fondo de tamaño fijo para que cubra la pantalla en proporciones distintas de 16:9, conservando el
// margen que le sobra en 16:9. Solo se pone en imagenes sin hijos (fondos, no paneles con botones adentro).
public sealed class CubrirPantallaFondo : MonoBehaviour
{
  private const float AnchoReferencia = 1920f;
  private const float AltoReferencia = 1080f;
  private const float CoberturaMinima = 0.97f;

  private RectTransform rect;
  private RectTransform lienzo;
  private Vector3 escalaOriginal;
  private Vector2 tamanoOriginal;
  private Vector2 lienzoAplicado;

  internal static void Evaluar(Graphic grafico)
  {
    if (grafico == null || grafico.transform.childCount > 0 || grafico.GetComponent<CubrirPantallaFondo>() != null) { return; }

    Canvas canvas = grafico.canvas;
    if (canvas == null) { canvas = grafico.GetComponentInParent<Canvas>(true); }
    if (canvas == null) { return; }
    canvas = canvas.rootCanvas;
    if (canvas.renderMode == RenderMode.WorldSpace) { return; }

    // Contenido de una lista con scroll, de un layout o recortado por una mascara: no es un fondo de pantalla.
    if (grafico.GetComponentInParent<ScrollRect>(true) != null || grafico.GetComponentInParent<RectMask2D>(true) != null
      || grafico.GetComponentInParent<Mask>(true) != null)
    {
      return;
    }

    Transform padre = grafico.transform.parent;
    if (padre != null && padre.GetComponent<LayoutGroup>() != null) { return; }

    RectTransform rt = grafico.rectTransform;
    // Estirado a su padre en los dos ejes: ya se adapta solo.
    if (rt.anchorMin.x <= 0f && rt.anchorMax.x >= 1f && rt.anchorMin.y <= 0f && rt.anchorMax.y >= 1f) { return; }

    RectTransform lienzo = (RectTransform)canvas.transform;
    Vector2 tamano = TamanoEnLienzo(rt, lienzo);
    if (tamano.x < AnchoReferencia * CoberturaMinima || tamano.y < AltoReferencia * CoberturaMinima) { return; }

    CubrirPantallaFondo cubrir = grafico.gameObject.AddComponent<CubrirPantallaFondo>();
    cubrir.rect = rt;
    cubrir.lienzo = lienzo;
    cubrir.escalaOriginal = rt.localScale;
    cubrir.tamanoOriginal = tamano;
    cubrir.Aplicar();
  }

  private static Vector2 TamanoEnLienzo(RectTransform rt, RectTransform lienzo)
  {
    Vector3 escala = rt.lossyScale;
    Vector3 escalaLienzo = lienzo.lossyScale;
    float ex = Mathf.Abs(escalaLienzo.x) > 0.00001f ? Mathf.Abs(escala.x / escalaLienzo.x) : 1f;
    float ey = Mathf.Abs(escalaLienzo.y) > 0.00001f ? Mathf.Abs(escala.y / escalaLienzo.y) : 1f;
    return new Vector2(rt.rect.width * ex, rt.rect.height * ey);
  }

  private void LateUpdate()
  {
    if (lienzo == null) { return; }
    Vector2 actual = lienzo.rect.size;
    if (actual != lienzoAplicado) { Aplicar(); }
  }

  private void Aplicar()
  {
    if (rect == null || lienzo == null) { return; }
    Vector2 l = lienzo.rect.size;
    lienzoAplicado = l;
    float factor = Mathf.Max(1f,
      (l.x + tamanoOriginal.x - AnchoReferencia) / Mathf.Max(1f, tamanoOriginal.x),
      (l.y + tamanoOriginal.y - AltoReferencia) / Mathf.Max(1f, tamanoOriginal.y));
    rect.localScale = escalaOriginal * factor;
  }
}
