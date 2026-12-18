#if UNITY_EDITOR || ESTUDIO_BATALLA
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EstudioBatalla
{
  /// <summary>Lista en el log lo que tapa la pantalla (gráficos opacos que cubren casi todo). Para depurar el Estudio.</summary>
  public static class EstudioDiagnostico
  {
    public static void ListarCoberturas(string momento)
    {
      StringBuilder sb = new StringBuilder("[Estudio] Coberturas de pantalla (" + momento + "):");
      int n = 0;
      foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      {
        if (g == null || !g.enabled || g.canvas == null || g.canvas.renderMode == RenderMode.WorldSpace)
        {
          continue;
        }

        float alfa = g.color.a;
        CanvasGroup[] grupos = g.GetComponentsInParent<CanvasGroup>();
        foreach (CanvasGroup cg in grupos)
        {
          alfa *= cg.alpha;
        }

        if (alfa < 0.6f)
        {
          continue;
        }

        Rect r = RectTransformUtility.PixelAdjustRect(g.rectTransform, g.canvas);
        Vector3[] esquinas = new Vector3[4];
        g.rectTransform.GetWorldCorners(esquinas);
        Camera cam = g.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : g.canvas.worldCamera;
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, esquinas[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, esquinas[2]);
        float cobertura = Mathf.Abs((b.x - a.x) * (b.y - a.y)) / Mathf.Max(1f, Screen.width * Screen.height);
        if (cobertura < 0.8f && !(g is TMPro.TMP_Text t && t.text.StartsWith("Load")))
        {
          continue;
        }

        sb.Append("\n  ").Append(Ruta(g.transform)).Append(" alfa=").Append(alfa.ToString("0.00"))
          .Append(" cobertura=").Append(cobertura.ToString("0.00")).Append(" canvas=").Append(g.canvas.rootCanvas.name)
          .Append(" orden=").Append(g.canvas.rootCanvas.sortingOrder).Append(" tipo=").Append(g.GetType().Name);
        n++;
      }

      Debug.Log(n == 0 ? "[Estudio] Nada tapa la pantalla (" + momento + ")." : sb.ToString());
    }

    static string Ruta(Transform t)
    {
      string r = t.name;
      while (t.parent != null)
      {
        t = t.parent;
        r = t.name + "/" + r;
      }

      return r;
    }
  }
}
#endif
