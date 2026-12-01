using UnityEngine;

/// <summary>
/// Aura etérea de los Espectros de Escarcha (solo visual): halo celeste que late detrás del cuerpo y motas de
/// escarcha que ascienden. La translucidez va en el color del Image del prefab (como el Espectro del Bosque).
/// intensidad: 1 = Grito de Escarcha, ~0.45 = Suspiro de Escarcha.
/// </summary>
public class AuraEtereaEscarcha : MonoBehaviour
{
    [Range(0.1f, 1.5f)] public float intensidad = 1f;
    [Range(0.4f, 2f)] public float escalaVisual = 1f; // tamano relativo de la unidad (Grito 1.3, Suspiro 0.9)

    private Unidad unidad;
    private GameObject glowGO;
    private SpriteRenderer glow;
    private GameObject motasGO;
    private ParticleSystem motas;
    private float cas;
    private float fase;
    private float visible; // 0..1 suavizado
    private static Material material;

    void Start()
    {
        unidad = GetComponent<Unidad>();
        if (unidad == null) { enabled = false; return; }

        cas = GulekGulVfx.TamanoCasilla();
        fase = Random.value * 6.28f; // desfasa a cada espectro

        glowGO = new GameObject("Escarcha_Glow");
        glow = glowGO.AddComponent<SpriteRenderer>();
        glow.sprite = BrujaMaldicionVfx.ObtenerCirculoSuave();
        glow.sortingLayerID = 0;
        glow.sortingOrder = 4;
        glow.color = new Color(EscarchaVfx.Celeste.r, EscarchaVfx.Celeste.g, EscarchaVfx.Celeste.b, 0f);
        GulekGulVfx.AlFrente(glowGO);

        motasGO = new GameObject("Escarcha_Motas");
        motas = motasGO.AddComponent<ParticleSystem>();
        motas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer rend = motasGO.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = ObtenerMaterial();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        var main = motas.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.03f, cas * 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.015f, cas * 0.04f);
        main.startColor = new ParticleSystem.MinMaxGradient(EscarchaVfx.Hielo, EscarchaVfx.Celeste);
        main.gravityModifier = -0.08f;
        main.maxParticles = 60;
        var emision = motas.emission;
        emision.enabled = true;
        emision.rateOverTime = 0f;
        var shape = motas.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = cas * 0.38f * escalaVisual * Mathf.Lerp(0.7f, 1.1f, Mathf.Clamp01(intensidad));
        GulekGulVfx.AplicarGradiente(motas, EscarchaVfx.Hielo, 0.8f, 0.25f);
        motas.Play();
        RenderOrderHelper.ForzarProyectilAlFrente(motasGO);
        Colocar();
    }

    bool DebeVerse()
    {
        if (unidad == null || unidad.HP_actual <= 0f || !unidad.gameObject.activeInHierarchy) { return false; }
        if (unidad.CasillaPosicion == null) { return false; }
        return unidad.ObtenerEstaEscondido() == 0;
    }

    void Colocar()
    {
        if (unidad == null) { return; }
        Vector3 pecho = VfxKit.Pecho(unidad, 0.5f);
        if (glowGO != null) { glowGO.transform.position = pecho; }
        if (motasGO != null) { motasGO.transform.position = pecho; }
    }

    void Update()
    {
        if (unidad == null) { Destroy(this); return; }

        bool ver = DebeVerse();
        visible = Mathf.MoveTowards(visible, ver ? 1f : 0f, Time.deltaTime * (ver ? 1.2f : 2.5f));
        Colocar();

        float t = Time.time + fase;
        float latido = 0.75f + 0.25f * Mathf.Sin(t * 1.7f) + 0.08f * Mathf.Sin(t * 4.1f);
        if (glow != null)
        {
            float tam = cas * 1.15f * escalaVisual * Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(intensidad)) * (0.96f + 0.06f * Mathf.Sin(t * 1.3f));
            glowGO.transform.localScale = new Vector3(tam, tam * 1.2f, 1f);
            Color c = Color.Lerp(EscarchaVfx.Celeste, EscarchaVfx.Hielo, 0.25f);
            glow.color = new Color(c.r, c.g, c.b, 0.1445f * intensidad * latido * visible);
        }

        if (motas != null)
        {
            var emision = motas.emission;
            emision.rateOverTime = (1.5f + 7f * intensidad) * visible;
        }
    }

    void OnDestroy()
    {
        if (glowGO != null) { Destroy(glowGO); }
        if (motasGO != null) { Destroy(motasGO, 2f); }
    }

    static Material ObtenerMaterial()
    {
        if (material != null) { return material; }
        Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
        if (shader == null) { return null; }
        material = new Material(shader) { name = "Escarcha_Motas" };
        if (material.HasProperty("_MainTex")) { material.mainTexture = BrujaMaldicionVfx.ObtenerCirculoSuave().texture; }
        if (material.HasProperty("_Color")) { material.color = Color.white; }
        return material;
    }
}
