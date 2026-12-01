using UnityEngine;

/// <summary>
/// Aspecto de una Trampa de Hielo (solo VFX, sin sprite): charco de hielo con brillo celeste que late, anillo
/// helado, grietas en estrella y motas de escarcha que suben. Discreto: se ve de cerca pero no llama la atencion.
/// Vive en Trampa.GOvfx, asi que desaparece con la trampa.
/// </summary>
public class TrampaHieloVisual : MonoBehaviour
{
    private const int Grietas = 7;

    private SpriteRenderer charco;
    private SpriteRenderer anillo;
    private SpriteRenderer halo;
    private SpriteRenderer[] grietas;
    private float[] largoGrieta;
    private ParticleSystem motas;
    private float cas;
    private float fase;
    private float aparicion; // 0..1
    private static Material material;

    public static TrampaHieloVisual Crear(Vector3 suelo, int ordenBase)
    {
        GameObject raiz = new GameObject("Vfx_TrampaHielo");
        raiz.transform.position = suelo + new Vector3(0f, GulekGulVfx.TamanoCasilla() * 0.02f, 0f);
        raiz.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // plano sobre el suelo
        TrampaHieloVisual v = raiz.AddComponent<TrampaHieloVisual>();
        v.Construir(ordenBase);
        return v;
    }

    SpriteRenderer NuevoSprite(string nombre, Sprite sprite, Color color, int orden)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = 0;
        sr.sortingOrder = orden;
        sr.color = new Color(color.r, color.g, color.b, 0f);
        return sr;
    }

    void Construir(int ordenBase)
    {
        cas = GulekGulVfx.TamanoCasilla();
        fase = Random.value * 6.28f;
        transform.localScale = Vector3.one * 0.8f; // todo el efecto de la trampa, 20% mas chico

        Sprite suave = PosturaDefensivaVFX.ObtenerSpriteSuave();
        halo = NuevoSprite("Halo", suave, EscarchaVfx.Celeste, ordenBase);
        charco = NuevoSprite("Charco", suave, EscarchaVfx.Hielo, ordenBase + 1);
        anillo = NuevoSprite("Anillo", PosturaDefensivaVFX.ObtenerSpriteAnillo(), EscarchaVfx.Hielo, ordenBase + 2);

        grietas = new SpriteRenderer[Grietas];
        largoGrieta = new float[Grietas];
        for (int i = 0; i < Grietas; i++)
        {
            float ang = (i / (float)Grietas) * 360f + Random.Range(-14f, 14f);
            largoGrieta[i] = cas * Random.Range(0.24f, 0.42f);
            SpriteRenderer sr = NuevoSprite("Grieta" + i, VfxKit.ObtenerSpriteLinea(), Color.white, ordenBase + 3);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            sr.transform.localPosition = sr.transform.localRotation * new Vector3(largoGrieta[i] * 0.5f, 0f, 0f);
            grietas[i] = sr;
        }

        // Motas de escarcha que suben (mundo) sobre la casilla.
        GameObject goMotas = new GameObject("Motas");
        goMotas.transform.SetParent(transform, false);
        goMotas.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // el sistema ve hacia arriba pese a la rotacion de la raiz
        motas = goMotas.AddComponent<ParticleSystem>();
        motas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer rend = goMotas.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = ObtenerMaterial();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sortingLayerID = 0;
        rend.sortingOrder = ordenBase + 4;
        var main = motas.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.06f, cas * 0.18f);
        main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(EscarchaVfx.Hielo, EscarchaVfx.Celeste);
        main.gravityModifier = -0.12f;
        main.maxParticles = 14;
        var emision = motas.emission;
        emision.enabled = true;
        emision.rateOverTime = 2f;
        var shape = motas.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = cas * 0.3f;
        GulekGulVfx.AplicarGradiente(motas, EscarchaVfx.Hielo, 0.9f, 0.25f);
        motas.Play();
    }

    void Update()
    {
        aparicion = Mathf.MoveTowards(aparicion, 1f, Time.deltaTime * 3f);
        float t = Time.time + fase;
        float latido = 0.75f + 0.25f * Mathf.Sin(t * 2.4f);
        float brillo = 0.94f + 0.06f * Mathf.Sin(t * 5f + fase); // centelleo leve

        float entra = Mathf.SmoothStep(0f, 1f, aparicion);
        float escala = Mathf.Lerp(0.4f, 1f, entra);

        if (halo != null)
        {
            float d = cas * 0.84f * escala * (0.97f + 0.04f * latido);
            halo.transform.localScale = new Vector3(d, d, 1f);
            halo.color = new Color(EscarchaVfx.Celeste.r, EscarchaVfx.Celeste.g, EscarchaVfx.Celeste.b, 0.054f * latido * entra);
        }
        if (charco != null)
        {
            float d = cas * 0.78f * escala;
            charco.transform.localScale = new Vector3(d, d, 1f);
            charco.color = new Color(0.78f, 0.95f, 1f, 0.10f * entra);
        }
        if (anillo != null)
        {
            float d = cas * 0.72f * escala * (1f + 0.04f * Mathf.Sin(t * 2.4f));
            anillo.transform.localScale = new Vector3(d, d, 1f);
            anillo.color = new Color(0.9f, 0.98f, 1f, 0.18f * brillo * entra);
        }
        for (int i = 0; i < grietas.Length; i++)
        {
            float k = escala * (0.9f + 0.1f * Mathf.Sin(t * 3f + i));
            grietas[i].transform.localScale = new Vector3(largoGrieta[i] * k, cas * 0.035f, 1f);
            grietas[i].color = new Color(0.9f, 0.97f, 1f, 0.32f * brillo * entra);
        }
    }

    void OnDestroy()
    {
        if (motas != null) { motas.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
    }

    static Material ObtenerMaterial()
    {
        if (material != null) { return material; }
        Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
        if (shader == null) { return null; }
        material = new Material(shader) { name = "TrampaHielo_Motas" };
        if (material.HasProperty("_MainTex")) { material.mainTexture = BrujaMaldicionVfx.ObtenerCirculoSuave().texture; }
        if (material.HasProperty("_Color")) { material.color = Color.white; }
        return material;
    }
}
