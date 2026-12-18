using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class FloatingTextBackground : MonoBehaviour
{
    private const int TextureWidth = 64;
    private const int TextureHeight = 16;
    private const float DefaultAlpha = 0.92f;
    private static readonly Vector2 DefaultHorizontalPadding = new Vector2(2f, 4f);
    private const float DefaultVerticalPadding = 6f;
    private const float LeftFadeFraction = 0.03f;
    private const float ExtraLeftMargin = 10f;

    private static Sprite sharedSprite;
    private static Sprite sharedSpriteFromRight;

    private TextMeshProUGUI targetText;
    private RectTransform targetRect;
    private RectTransform canvasRect;
    private RectTransform backgroundRect;
    private Image backgroundImage;
    private Vector2 horizontalPadding = DefaultHorizontalPadding;
    private float verticalPadding = DefaultVerticalPadding;
    private float alpha = DefaultAlpha;
    private float externalAlpha = 1f;
    private bool extendFromRight;
    private bool marcha;
    private CanvasGroup grupoMarcha;
    internal void VestirMarcha(){
        Sprite papel=LibroUI.Arte("Consejo");
        if(!papel || !backgroundImage)return;
        marcha=true;
        // Fondo y señal cuelgan del canvas raíz, fuera del grupo del texto.
        if(!backgroundRect.TryGetComponent(out grupoMarcha))
            grupoMarcha=backgroundRect.gameObject.AddComponent<CanvasGroup>();
        grupoMarcha.blocksRaycasts=false;
        grupoMarcha.alpha=externalAlpha;
        backgroundImage.sprite=papel;
        backgroundImage.type=Image.Type.Sliced;
        backgroundImage.pixelsPerUnitMultiplier=4f;
        horizontalPadding=new Vector2(28,19);verticalPadding=12;
        bool alerta=targetText && targetText.color==LibroUI.Rojo;
        var marca=LibroUI.Imagen(backgroundRect,"Señal",9,10,alerta?4:2,14,null,alerta?LibroUI.Rojo:LibroUI.Oro);
        marca.rectTransform.anchorMin=new Vector2(0,0);
        marca.rectTransform.anchorMax=new Vector2(0,1);
        marca.rectTransform.anchoredPosition=new Vector2(11,0);
        marca.rectTransform.sizeDelta=new Vector2(alerta?4:2,-20);
    }

    public static FloatingTextBackground Attach(TextMeshProUGUI target)
    {
        return Attach(target, false);
    }

    public static FloatingTextBackground Attach(TextMeshProUGUI target, bool extendFromRight)
    {
        if (target == null)
        {
            return null;
        }

        FloatingTextBackground background = target.GetComponent<FloatingTextBackground>();
        if (background == null)
        {
            background = target.gameObject.AddComponent<FloatingTextBackground>();
        }

        background.Initialize(target, DefaultHorizontalPadding, DefaultVerticalPadding, DefaultAlpha, extendFromRight);
        return background;
    }

    private void Initialize(TextMeshProUGUI target, Vector2 horizontalPaddingValue, float verticalPaddingValue, float alphaValue, bool extendFromRightValue)
    {
        targetText = target;
        targetRect = target.GetComponent<RectTransform>();
        Canvas canvas = target.GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        horizontalPadding = horizontalPaddingValue;
        verticalPadding = verticalPaddingValue;
        alpha = Mathf.Clamp01(alphaValue);
        externalAlpha = 1f;
        extendFromRight = extendFromRightValue;

        RectTransform parentRect = canvasRect != null ? canvasRect : targetRect != null ? targetRect.parent as RectTransform : null;
        if (targetRect == null || parentRect == null)
        {
            return;
        }

        if (backgroundRect == null)
        {
            GameObject backgroundGo = new GameObject("FondoTextoFlotanteCampania", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backgroundRect = backgroundGo.GetComponent<RectTransform>();
            backgroundImage = backgroundGo.GetComponent<Image>();
            backgroundRect.SetParent(parentRect, false);
        }

        ColocarFondoDetrasDelTexto(parentRect);

        if (backgroundImage == null)
        {
            backgroundImage = backgroundRect.GetComponent<Image>();
        }

        backgroundImage.color = Color.clear;
        backgroundImage.sprite = GetSharedSprite(extendFromRight);
        backgroundImage.type = Image.Type.Simple;
        backgroundImage.raycastTarget = false;
    }

    // La sombra va justo debajo del texto pero por encima de los paneles de la UI.
    private void ColocarFondoDetrasDelTexto(RectTransform parentRect)
    {
        if (backgroundRect == null || targetRect == null || parentRect == null)
        {
            return;
        }

        Transform ancestro = targetRect;
        while (ancestro != null && ancestro.parent != parentRect)
        {
            ancestro = ancestro.parent;
        }

        if (ancestro == null)
        {
            backgroundRect.SetAsFirstSibling();
            return;
        }

        int indiceObjetivo = ancestro.GetSiblingIndex();
        if (backgroundRect.GetSiblingIndex() < indiceObjetivo)
        {
            indiceObjetivo--;
        }

        if (backgroundRect.GetSiblingIndex() != indiceObjetivo)
        {
            backgroundRect.SetSiblingIndex(indiceObjetivo);
        }
    }

    private void OnDisable()
    {
        if (backgroundImage != null)
        {
            backgroundImage.enabled = false;
        }
    }

    public void SetExternalAlpha(float value)
    {
        externalAlpha = Mathf.Clamp01(value);
        if (grupoMarcha) grupoMarcha.alpha = externalAlpha;
    }

    // Para detectar el mouse sobre la franja visible del texto sin bloquear clics (raycastTarget sigue apagado).
    public bool ContienePuntoPantalla(Vector2 puntoPantalla)
    {
        if (backgroundRect == null || backgroundImage == null || !backgroundImage.enabled)
        {
            return false;
        }

        Canvas canvas = backgroundRect.GetComponentInParent<Canvas>();
        Camera camara = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(backgroundRect, puntoPantalla, camara);
    }

    private void LateUpdate()
    {
        RectTransform parentRect = canvasRect != null ? canvasRect : backgroundRect != null ? backgroundRect.parent as RectTransform : null;
        if (targetText == null || targetRect == null || parentRect == null || backgroundRect == null || backgroundImage == null)
        {
            return;
        }

        ColocarFondoDetrasDelTexto(parentRect);
        targetText.ForceMeshUpdate();
        Bounds textBounds = targetText.textBounds;
        float leftPadding = horizontalPadding.x;
        if (extendFromRight && !marcha)
        {
            // El degradado izquierdo ocupa un % del ancho total (hasta el borde de pantalla):
            // el relleno crece para que el texto empiece ya dentro de la zona opaca de la sombra.
            Vector3 textLeftWorld = targetRect.TransformPoint(new Vector3(textBounds.min.x, textBounds.center.y, 0f));
            float anchoHastaBorde = Mathf.Max(0f, parentRect.rect.xMax - parentRect.InverseTransformPoint(textLeftWorld).x);
            leftPadding = (LeftFadeFraction * anchoHastaBorde + ExtraLeftMargin) / (1f - LeftFadeFraction);
        }

        Vector3 leftWorld = targetRect.TransformPoint(new Vector3(textBounds.min.x - leftPadding, textBounds.center.y, 0f));
        Vector3 rightWorld = targetRect.TransformPoint(new Vector3(textBounds.max.x + horizontalPadding.y, textBounds.center.y, 0f));
        Vector3 bottomWorld = targetRect.TransformPoint(new Vector3(textBounds.center.x, textBounds.min.y - verticalPadding, 0f));
        Vector3 topWorld = targetRect.TransformPoint(new Vector3(textBounds.center.x, textBounds.max.y + verticalPadding, 0f));

        Vector2 leftLocal = parentRect.InverseTransformPoint(leftWorld);
        Vector2 rightLocal = parentRect.InverseTransformPoint(rightWorld);
        Vector2 bottomLocal = parentRect.InverseTransformPoint(bottomWorld);
        Vector2 topLocal = parentRect.InverseTransformPoint(topWorld);
        float leftX = extendFromRight ? leftLocal.x : parentRect.rect.xMin;
        float rightX = extendFromRight && !marcha ? parentRect.rect.xMax : rightLocal.x;
        float centerY = (bottomLocal.y + topLocal.y) * 0.5f;
        float width = Mathf.Max(1f, rightX - leftX);
        float height = Mathf.Max(1f, Mathf.Abs(topLocal.y - bottomLocal.y));

        backgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
        backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
        backgroundRect.pivot = new Vector2(extendFromRight ? 1f : 0f, 0.5f);
        backgroundRect.anchoredPosition = new Vector2(extendFromRight ? rightX : leftX, centerY);
        backgroundRect.localRotation = Quaternion.identity;
        backgroundRect.localScale = Vector3.one;
        backgroundRect.sizeDelta = new Vector2(width, height);

        Color backgroundColor = marcha ? new Color(.96f,.90f,.79f) : Color.black;
        backgroundColor.a = marcha ? .96f*targetText.color.a : alpha * targetText.color.a * externalAlpha;
        backgroundImage.color = backgroundColor;
        backgroundImage.enabled = true;
    }

    private void OnDestroy()
    {
        if (backgroundRect != null)
        {
            Destroy(backgroundRect.gameObject);
        }
    }

    private static Sprite GetSharedSprite(bool fromRight)
    {
        Sprite cachedSprite = fromRight ? sharedSpriteFromRight : sharedSprite;
        if (cachedSprite != null)
        {
            return cachedSprite;
        }

        Texture2D texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
        {
            name = "FloatingTextBackgroundGradient",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < TextureHeight; y++)
        {
            float vertical = Mathf.Clamp01(Mathf.Min(y + 1, TextureHeight - y) / 4f);
            vertical = Mathf.SmoothStep(0f, 1f, vertical);

            for (int x = 0; x < TextureWidth; x++)
            {
                float normalizedX = x / (float)(TextureWidth - 1);
                float edgeFade = fromRight
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(normalizedX / LeftFadeFraction))
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((normalizedX - 0.97f) / 0.03f));
                float alphaValue = vertical * edgeFade;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alphaValue));
            }
        }

        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureWidth, TextureHeight), new Vector2(0.5f, 0.5f), 100f);
        if (fromRight)
        {
            sharedSpriteFromRight = sprite;
        }
        else
        {
            sharedSprite = sprite;
        }
        return sprite;
    }
}
