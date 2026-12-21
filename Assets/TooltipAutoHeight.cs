using System.Collections;
using TMPro;
using UnityEngine;

public class TooltipAutoHeight : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private RectTransform background;   // Background
    [SerializeField] private RectTransform paddingRect;  // Padding (si no usas, asigna Background)
    [SerializeField] private TextMeshProUGUI text;

    [Header("Size")]
    [SerializeField] private float fixedWidth = 420f;
    [SerializeField] private float minHeight = 60f;
    [SerializeField] private float maxHeight = 600f; // opcional: evita tooltips infinitos
    [Header("Fade")]
    [SerializeField] private bool fadeInOnEnable = true;
    [SerializeField] private float fadeInDuration = 0.12f;
    [SerializeField] private float fadeInDelay = 0f;
    private bool needsRefresh = true;
    private string lastText = null;
    private CanvasGroup canvasGroup;
    private Coroutine fadeRoutine;

    private bool anchoAdaptable;
    private bool ajustarComoFolio;

    internal void ActivarAjusteFolio(){ajustarComoFolio=true;needsRefresh=true;}
    private float anchoMaximoAdaptable;

    public RectTransform Fondo => background;
    public float AnchoBase => fixedWidth;

    public void EscalarAnchoFijo(float factor)
    {
        fixedWidth *= factor;
        needsRefresh = true;
    }

    // El ancho crece (hasta fixedWidth * factorMaximo) mientras el alto no entre en el espacio libre sobre el tooltip.
    public void ActivarAnchoAdaptable(float factorMaximo)
    {
        anchoAdaptable = true;
        anchoMaximoAdaptable = fixedWidth * Mathf.Max(1f, factorMaximo);
        needsRefresh = true;
    }

    private float ElegirAnchoAdaptable()
    {
        Canvas canvas = background.GetComponentInParent<Canvas>();
        canvas = canvas != null ? canvas.rootCanvas : null;
        if (canvas == null || canvas.scaleFactor <= 0f) return fixedWidth;

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var esquinas = new Vector3[4];
        background.GetWorldCorners(esquinas);
        float yBase = RectTransformUtility.WorldToScreenPoint(cam, esquinas[0]).y;
        // Se reserva un 12% arriba (barra superior de la HUD tapa el borde del cuadro) y se limita al 55% de la pantalla.
        float alturaPantalla = Screen.height / canvas.scaleFactor;
        float alturaLibre = Mathf.Min((Screen.height - yBase) / canvas.scaleFactor - alturaPantalla * 0.12f, alturaPantalla * 0.55f);
        float anchoMaximo = Mathf.Min(anchoMaximoAdaptable, Screen.width / canvas.scaleFactor - 40f);
        if (alturaLibre <= minHeight) return Mathf.Max(fixedWidth, anchoMaximo);

        var folio = background.GetComponent<TooltipFolioCombate>();
        float horizontal = GetHorizontalPadding();
        float vertical = GetVerticalPadding();
        text.ForceMeshUpdate();
        for (float ancho = fixedWidth; ancho < anchoMaximo; ancho += 20f)
        {
            float alto = folio != null
                ? folio.Medir(ancho, Mathf.Infinity, false).y
                : text.GetPreferredValues(text.text, ancho - horizontal, 0).y + vertical;
            if (alto <= alturaLibre) return ancho;
        }
        return Mathf.Max(fixedWidth, anchoMaximo);
    }

    public void SetText(string value)
    {
        text.text = value;
        needsRefresh = true;
        RefreshSizeIfNeeded();
    }

    private void OnEnable()
    {
        needsRefresh = true;
        RefreshSizeIfNeeded();
        StartFadeIn();
    }

    private void OnDisable()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    public void Update()
    {
        if (!background || !paddingRect || !text) return;
        if (!string.Equals(text.text, lastText))
        {
            needsRefresh = true;
        }
        RefreshSizeIfNeeded();
    }

    private void RefreshSizeIfNeeded()
    {
        if (!needsRefresh) return;
        RefreshSize();
        needsRefresh = false;
    }

    private void RefreshSize()
    {
        if (!background || !paddingRect || !text) return;

        // El Folio estructurado conserva el anclaje y el fade de este cuadro.
        float anchoActual = anchoAdaptable ? ElegirAnchoAdaptable() : fixedWidth;
        if (background.TryGetComponent(out TooltipFolioCombate folio))
        {
            var canvas = background.GetComponentInParent<Canvas>();
            var raiz = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            float altoLibre = raiz ? Mathf.Max(minHeight, raiz.rect.height - 30f) : maxHeight;
            background.sizeDelta = folio.Medir(anchoActual, altoLibre, true);
            Canvas.ForceUpdateCanvases();
            lastText = text.text;
            return;
        }
        var bgSize = background.sizeDelta;
        bgSize.x = anchoActual;
        background.sizeDelta = bgSize;

        // Calcula el ancho real disponible para el texto (restando padding)
        float availableWidth = anchoActual - GetHorizontalPadding();
        if (availableWidth <= 1f) availableWidth = paddingRect.rect.width > 1f ? paddingRect.rect.width : anchoActual;

        // Forzar TMP a recalcular
        text.ForceMeshUpdate();

        // preferred height del texto con wrapping para ese ancho
        Vector2 pref = text.GetPreferredValues(text.text, availableWidth, 0);

        float natural = Mathf.Max(minHeight, pref.y + GetVerticalPadding());
        float targetHeight = Mathf.Clamp(natural, minHeight, maxHeight);

        // Aplicar altura (Pivot abajo => crece hacia arriba)
        Vector2 tamano = new Vector2(anchoActual, targetHeight);
        if (ajustarComoFolio)
        {
            var canvas = background.GetComponentInParent<Canvas>();
            var raiz = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            float altoLibre = raiz ? Mathf.Max(minHeight, raiz.rect.height - 30f) : maxHeight;
            // No recortar una descripción larga al máximo fijo de un tooltip normal.
            if (natural <= altoLibre)
            {
                text.rectTransform.localScale = Vector3.one;
                text.rectTransform.sizeDelta = Vector2.zero;
                background.sizeDelta = new Vector2(anchoActual, natural);
            }
            else
                background.sizeDelta = TooltipFolioHabilidad.EncajarTexto(text.rectTransform,
                    new Vector2(anchoActual,natural),new Vector2(anchoActual,altoLibre),Vector2.zero);
        }
        else
            background.sizeDelta = anchoAdaptable
                ? BotonHabilidad.ReducirCuadroDescripcion(text.rectTransform, tamano, new Vector2(fixedWidth, minHeight), Vector2.zero)
                : tamano;

        // Forzar rebuild por si hay layouts arriba
        Canvas.ForceUpdateCanvases();

        lastText = text.text;
    }

    private void StartFadeIn()
    {
        if (!fadeInOnEnable) return;
        EnsureCanvasGroup();
        if (canvasGroup == null) return;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (fadeInDuration <= 0f)
        {
            canvasGroup.alpha = 1f;
            return;
        }

        canvasGroup.alpha = 0f;
        fadeRoutine = StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        if (fadeInDelay > 0f)
        {
            yield return new WaitForSeconds(fadeInDelay);
        }

        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        fadeRoutine = null;
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup != null) return;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    float GetAvailableTextWidth()
    {
        // Usar fixedWidth y padding para evitar depender del layout en el primer frame
        float widthByPadding = fixedWidth - GetHorizontalPadding();
        if (widthByPadding > 1f) return widthByPadding;

        float rectWidth = paddingRect.rect.width;
        if (rectWidth > 1f) return rectWidth;

        return fixedWidth;
    }
    float GetHorizontalPadding()
    {
        float left = paddingRect.offsetMin.x;
        float right = paddingRect.offsetMax.x;
        return Mathf.Abs(left) + Mathf.Abs(right);
    }

    float GetVerticalPadding()
    {
        // Si usas Padding como rect que "encierra" al texto, el padding real está en Background - Padding
        // Calculamos diferencia de alturas por offsets:
        float top = paddingRect.offsetMax.y;      // negativo
        float bottom = paddingRect.offsetMin.y;   // positivo
        // offsetMax.y suele ser negativo (ej -15), offsetMin.y positivo (ej 15)
        return Mathf.Abs(top) + Mathf.Abs(bottom);
    }
}


