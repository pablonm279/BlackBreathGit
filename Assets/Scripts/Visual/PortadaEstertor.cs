using UnityEngine;
using UnityEngine.UI;

// A short lap of green light follows the existing seams; title pixels never move.
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class PortadaEstertor : MonoBehaviour
{
    static readonly int Rastro = Shader.PropertyToID("_Rastro");
    public const float Delay = .32f;
    public const float Duration = 2.65f;
    public const float StaticPosition = -1f;
    Material material;
    Sprite sprite, previousSprite;
    Image logo;
    Material previous;
    float start;
    bool done, started;

    public static PortadaEstertor Install(Image image, string key)
    {
        if (image.TryGetComponent<PortadaEstertor>(out var existing)) return existing;
        var texture = Resources.Load<Texture2D>("PortadaEstertor/" + key);
        var shader = Resources.Load<Shader>("PortadaEstertor/Estertor");
        if (!texture || !shader || !shader.isSupported) return null;
        var effect = image.gameObject.AddComponent<PortadaEstertor>();
        effect.logo = image;
        effect.previous = image.material;
        effect.previousSprite = image.sprite;
        effect.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        effect.material = new Material(shader);
        effect.material.SetFloat(Rastro, StaticPosition);
        image.sprite = effect.sprite;
        image.material = effect.material;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return effect;
    }

    public static float Position(float age, bool reduced)
    {
        float u = (age - Delay) / Duration;
        return reduced || u <= 0f || u >= 1f ? StaticPosition
            : Mathf.Lerp(-.11f, 1.18f, u * u * (3f - 2f * u));
    }

    void OnEnable() { started = done = false; if (material) material.SetFloat(Rastro, StaticPosition); }

    public void Present(bool visible)
    {
        if (!isActiveAndEnabled || !material || done || !visible) return;
        if (!started) { start = Time.unscaledTime; started = true; }
        float age = Time.unscaledTime - start;
        bool reduced = AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes;
        material.SetFloat(Rastro, Position(age, reduced));
        if (reduced || age >= Delay + Duration) done = true;
    }

    void OnDestroy()
    {
        if (logo && logo.material == material) { logo.material = previous; logo.sprite = previousSprite; }
        if (material) Destroy(material);
        if (sprite) Destroy(sprite);
    }
}

