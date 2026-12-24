using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

// Tormenta de Nieve (clima 10) en batalla: se monta sobre la nieve de batalla (VFXNieve) y le suma
// ventisca densa, cortinas de nieve, nieve barrida a ras del suelo, velos blancos, rafagas con ritmo propio,
// luz fria y apagada, niebla palida y vineta escarchada. Todo se restaura al desactivarse.
[DisallowMultipleComponent]
public sealed class TormentaNieveBatalla : MonoBehaviour
{
    static readonly Color ColorLuzFria = new Color(.70f, .80f, .97f, 1f);
    static readonly Color ColorNiebla = new Color(.60f, .67f, .76f, 1f);
    const float EscalaVisual = .9f; // intensidad visual general (aprobado: -10% respecto del primer pase)

    ParticleSystem coposBase;
    GameObject raiz;
    ParticleSystem ventisca, cortinas, rasante, velos;
    Material matCopo, matNiebla;
    Texture2D texNiebla;
    float factorCalidad = 1f;
    float factorLaminas = 1f; // cortinas y velos: pocos pero enormes, cuestan pixeles. Solo se recortan en Baja.
    Vector3 centro;

    // Estado original a restaurar
    bool capturadoCopos;
    float tasaBaseCopos;
    int maxBaseCopos;
    bool velBaseActiva;
    ParticleSystem.MinMaxCurve velBaseX, velBaseY, velBaseZ;
    ParticleSystemSimulationSpace velBaseEspacio;
    float rendVelBase, rendLongBase;
    bool nieblaBaseActiva;
    Color nieblaBaseColor;
    float nieblaBaseDensidad;
    FogMode nieblaBaseModo;
    readonly List<Light> luces = new List<Light>();
    readonly List<float> lucesIntensidad = new List<float>();
    readonly List<Color> lucesColor = new List<Color>();
    PostProcessVolume volumen;
    PostProcessProfile perfil;
    Vignette vineta;
    ColorGrading color;
    PostProcessVolume volumenBase;

    // Rafagas
    float rafaga, intensidad;
    float proximaRafaga, inicioRafaga, duracionRafaga = 1f, amplitudRafaga;
    float semilla;

    void OnEnable()
    {
        coposBase = GetComponent<ParticleSystem>();
        if (raiz == null) Construir();
        if (raiz == null) return;

        UbicarSobreTablero();
        CapturarAmbiente();
        raiz.SetActive(true);
        foreach (var ps in Sistemas()) ps.Play(false);

        intensidad = 0f;
        rafaga = .3f;
        semilla = Random.Range(0f, 100f);
        proximaRafaga = Time.time + Random.Range(.6f, 1.6f);
        capturadoCopos = false; // la densidad de nieve de batalla se aplica despues de activar: se captura en el primer Update
    }

    void OnDisable()
    {
        RestaurarCopos();
        RestaurarAmbiente();
        if (raiz != null)
        {
            foreach (var ps in Sistemas()) ps.Clear(true);
            raiz.SetActive(false);
        }
        var audio = GetComponent<AudioVientoTormentaNieve>();
        if (audio != null) audio.VolumenObjetivo = 0f;
    }

    void OnDestroy()
    {
        if (raiz != null) Destroy(raiz);
        if (matCopo != null) Destroy(matCopo);
        if (matNiebla != null) Destroy(matNiebla);
        if (texNiebla != null) Destroy(texNiebla);
        if (volumen != null) Destroy(volumen.gameObject);
        if (perfil != null) Destroy(perfil);
    }

    IEnumerable<ParticleSystem> Sistemas()
    {
        if (ventisca != null) yield return ventisca;
        if (cortinas != null) yield return cortinas;
        if (rasante != null) yield return rasante;
        if (velos != null) yield return velos;
    }

    void Update()
    {
        if (raiz == null) return;
        float dt = Time.deltaTime;
        intensidad = Mathf.MoveTowards(intensidad, 1f, dt / 1.4f);
        ActualizarRafaga(dt);

        float k = intensidad * EscalaVisual;
        float r = rafaga;
        float r15 = Mathf.Pow(r, 1.5f);

        // Nieve base del prefab: mas densa, mas rapida, barrida por el viento.
        if (coposBase != null)
        {
            if (!capturadoCopos) CapturarCopos();
            var em = coposBase.emission;
            em.rateOverTime = tasaBaseCopos * Mathf.Lerp(1f, 1.7f + 1.3f * r, k);
            var vel = coposBase.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-(1.0f + 4.6f * r) * k, -(.5f + 3.0f * r) * k);
            vel.y = new ParticleSystem.MinMaxCurve(-(.7f + 1.3f * r) * k, -(.3f + .7f * r) * k);
            vel.z = new ParticleSystem.MinMaxCurve(-.15f * k, .15f * k);
        }

        // Ventisca: cristales rapidos y estirados que cruzan el tablero en diagonal.
        var emV = ventisca.emission; emV.rateOverTime = (650f + 1650f * r15) * k * factorCalidad;
        var velV = ventisca.velocityOverLifetime;
        velV.x = new ParticleSystem.MinMaxCurve(-(4.5f + 7.5f * r), -(2.5f + 4.5f * r));
        velV.y = new ParticleSystem.MinMaxCurve(-(3.4f + 1.4f * r), -(2.0f + .8f * r));

        // Cortinas: sabanas de nieve que barren el campo en cada rafaga.
        var emC = cortinas.emission; emC.rateOverTime = (1.5f + 15f * r15) * k * factorLaminas;
        var velC = cortinas.velocityOverLifetime;
        velC.x = new ParticleSystem.MinMaxCurve(-(6f + 9f * r), -(4f + 6f * r));

        // Nieve rasante: arrastrada a ras del suelo entre las unidades.
        var emR = rasante.emission; emR.rateOverTime = (35f + 190f * r15) * k * factorCalidad;
        var velR = rasante.velocityOverLifetime;
        velR.x = new ParticleSystem.MinMaxCurve(-(5f + 8f * r), -(3f + 4f * r));

        // Velos: blanqueo general cuando la rafaga aprieta.
        var emW = velos.emission; emW.rateOverTime = (.5f + 5f * r * r) * k * factorLaminas;
        var velW = velos.velocityOverLifetime;
        velW.x = new ParticleSystem.MinMaxCurve(-(2.5f + 4f * r), -(1.5f + 2f * r));

        // Luz fria y apagada, que cae un poco mas en cada rafaga.
        for (int i = 0; i < luces.Count; i++)
        {
            var luz = luces[i];
            if (luz == null) continue;
            luz.intensity = lucesIntensidad[i] * (1f - k * (.36f + .14f * r));
            luz.color = Color.Lerp(lucesColor[i], ColorLuzFria, .5f * k);
        }

        // Niebla palida: la distancia se borra con el viento.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = Color.Lerp(nieblaBaseColor, ColorNiebla, k);
        RenderSettings.fogDensity = Mathf.Lerp(nieblaBaseDensidad, .028f + .026f * r, k);

        if (volumen != null)
        {
            float pesoBase = volumenBase != null ? volumenBase.weight : 1f;
            volumen.weight = k * pesoBase;
            vineta.intensity.value = .30f + .14f * r;
            vineta.smoothness.value = .48f + .1f * r;
        }

        var audio = GetComponent<AudioVientoTormentaNieve>();
        if (audio != null) audio.VolumenObjetivo = Mathf.Lerp(.46f, .72f, r) * intensidad; // mismo rango que el viento del mapa
    }

    void ActualizarRafaga(float dt)
    {
        float t = Time.time;
        if (t >= proximaRafaga)
        {
            inicioRafaga = t;
            duracionRafaga = Random.Range(1.8f, 3.4f);
            amplitudRafaga = Random.Range(.55f, 1f);
            proximaRafaga = t + duracionRafaga + Random.Range(2.2f, 5.5f);
        }

        float u = duracionRafaga > 0f ? (t - inicioRafaga) / duracionRafaga : 1f;
        float pulso = 0f;
        if (u >= 0f && u <= 1f)
            pulso = u < .22f ? Mathf.SmoothStep(0f, 1f, u / .22f) : 1f - Mathf.SmoothStep(0f, 1f, (u - .22f) / .78f);

        float fondo = .22f + .22f * Mathf.PerlinNoise(t * .33f, semilla) + .08f * Mathf.PerlinNoise(t * 1.7f, semilla + 9f);
        float objetivo = Mathf.Clamp01(fondo + pulso * amplitudRafaga * .78f);
        rafaga = Mathf.Lerp(rafaga, objetivo, 1f - Mathf.Exp(-dt * 4f));
    }

    void Construir()
    {
        if (coposBase == null) return;
        var rendBase = coposBase.GetComponent<ParticleSystemRenderer>();
        if (rendBase == null || rendBase.sharedMaterial == null) return;

        factorCalidad = GraphicsQuality.Pick(.5f, .75f, 1f);
        factorLaminas = GraphicsQuality.IsLow ? .55f : 1f;
        matCopo = new Material(rendBase.sharedMaterial) { name = "Tormenta de Nieve - copos (Runtime)", hideFlags = HideFlags.DontSave };
        texNiebla = CrearTexturaNiebla();
        matNiebla = new Material(rendBase.sharedMaterial) { name = "Tormenta de Nieve - niebla (Runtime)", hideFlags = HideFlags.DontSave };
        matNiebla.mainTexture = texNiebla;

        raiz = new GameObject("Tormenta de Nieve - batalla (Runtime)") { hideFlags = HideFlags.DontSave };
        raiz.SetActive(false);
        raiz.transform.SetParent(transform.parent != null ? transform.parent : transform, false);

        int capa = gameObject.layer;
        ventisca = CrearSistema("Ventisca", matCopo, capa, Mathf.CeilToInt(4200 * factorCalidad), .018f, .045f, 2.3f,
            new Color(.90f, .95f, 1f, .62f), 30010, 1001);
        var rv = ventisca.GetComponent<ParticleSystemRenderer>();
        rv.renderMode = ParticleSystemRenderMode.Stretch; rv.velocityScale = .028f; rv.lengthScale = 1.2f;
        var ruidoV = ventisca.noise; ruidoV.enabled = true; ruidoV.strength = .55f; ruidoV.frequency = .5f; ruidoV.scrollSpeed = .6f;
        ruidoV.quality = ParticleSystemNoiseQuality.Low;

        cortinas = CrearSistema("Cortinas de nieve", matNiebla, capa, 70, 2.6f, 5.4f, 2.8f,
            new Color(.86f, .91f, .98f, .20f), 30005, 1003);
        cortinas.GetComponent<ParticleSystemRenderer>().maxParticleSize = 2f;
        var rotC = cortinas.rotationOverLifetime; rotC.enabled = true; rotC.z = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        var tamC = cortinas.sizeOverLifetime; tamC.enabled = true;
        tamC.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .75f, 1f, 1.35f));

        rasante = CrearSistema("Nieve rasante", matNiebla, capa, Mathf.CeilToInt(520 * factorCalidad), .22f, .55f, 1.7f,
            new Color(.90f, .94f, 1f, .30f), 30004, 1005);
        var rr = rasante.GetComponent<ParticleSystemRenderer>();
        rr.renderMode = ParticleSystemRenderMode.Stretch; rr.velocityScale = .06f; rr.lengthScale = 2.4f;
        var ruidoR = rasante.noise; ruidoR.enabled = true; ruidoR.strength = .3f; ruidoR.frequency = .7f; ruidoR.scrollSpeed = .5f;
        ruidoR.quality = ParticleSystemNoiseQuality.Low;

        velos = CrearSistema("Velos blancos", matNiebla, capa, 24, 5.5f, 9.5f, 4.2f,
            new Color(.84f, .89f, .96f, .11f), 30012, 1007);
        velos.GetComponent<ParticleSystemRenderer>().maxParticleSize = 3f;
        var rotW = velos.rotationOverLifetime; rotW.enabled = true; rotW.z = new ParticleSystem.MinMaxCurve(-.2f, .2f);

        CrearVolumen();
    }

    ParticleSystem CrearSistema(string nombre, Material material, int capa, int maximo, float min, float max, float vida,
        Color colorInicial, int orden, uint semillaPs)
    {
        var go = new GameObject(nombre) { layer = capa, hideFlags = HideFlags.DontSave };
        go.SetActive(false);
        go.transform.SetParent(raiz.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.useAutoRandomSeed = false; ps.randomSeed = semillaPs;
        var main = ps.main;
        main.playOnAwake = false; main.loop = true; main.prewarm = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maximo;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(min, max);
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida * .8f, vida * 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        main.startColor = colorInicial;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(-.25f, .25f); // los tres ejes en el mismo modo (dos constantes)
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .18f), new GradientAlphaKey(.75f, .7f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = material;
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = ShadowCastingMode.Off; rend.receiveShadows = false;
        rend.sortingOrder = orden;
        go.SetActive(true);
        return ps;
    }

    void UbicarSobreTablero()
    {
        var contenedor = transform.parent != null ? transform.parent.parent : null;
        float alturaSuelo = transform.position.y - 12.7f;
        if (contenedor != null)
        {
            foreach (Transform hijo in contenedor)
                if (hijo.name.Trim() == "Grilla") { alturaSuelo = hijo.position.y; break; }
        }

        Camera cam = contenedor != null ? contenedor.GetComponentInChildren<Camera>(true) : null;
        centro = new Vector3(transform.position.x, alturaSuelo, transform.position.z);
        if (cam != null)
        {
            var osc = cam.GetComponent<Oscilacioncamara>();
            Vector3 origen = osc != null ? osc.PosicionBase : cam.transform.position;
            Vector3 dir = cam.transform.forward;
            if (dir.y < -.05f)
            {
                float d = (alturaSuelo - origen.y) / dir.y;
                centro = origen + dir * d;
            }
        }

        // El viento sopla de derecha a izquierda (-X): los emisores quedan a barlovento.
        Ubicar(ventisca, centro + new Vector3(4.5f, 5.2f, -1f), new Vector3(22f, .6f, 13f));
        Ubicar(cortinas, centro + new Vector3(9.5f, 1.5f, -.8f), new Vector3(2.5f, 2.6f, 9f));
        Ubicar(rasante, centro + new Vector3(8f, .14f, -.4f), new Vector3(4f, .22f, 8f));
        Ubicar(velos, centro + new Vector3(3f, 2.3f, -3.6f), new Vector3(14f, 2.2f, 3.5f));
    }

    static void Ubicar(ParticleSystem ps, Vector3 posicion, Vector3 volumen)
    {
        if (ps == null) return;
        ps.transform.position = posicion;
        ps.transform.rotation = Quaternion.identity;
        var shape = ps.shape; shape.scale = volumen;
    }

    void CapturarCopos()
    {
        if (coposBase == null) return;
        var em = coposBase.emission;
        tasaBaseCopos = em.rateOverTime.constant;
        if (tasaBaseCopos <= 0f) tasaBaseCopos = em.rateOverTime.constantMax;
        var main = coposBase.main;
        maxBaseCopos = main.maxParticles;
        main.maxParticles = Mathf.Max(maxBaseCopos, Mathf.CeilToInt(maxBaseCopos * 2.6f));
        var vel = coposBase.velocityOverLifetime;
        velBaseActiva = vel.enabled; velBaseX = vel.x; velBaseY = vel.y; velBaseZ = vel.z; velBaseEspacio = vel.space;
        var rend = coposBase.GetComponent<ParticleSystemRenderer>();
        rendVelBase = rend.velocityScale; rendLongBase = rend.lengthScale;
        rend.velocityScale = Mathf.Max(rendVelBase, .03f);
        capturadoCopos = true;
    }

    void RestaurarCopos()
    {
        if (!capturadoCopos || coposBase == null) return;
        var em = coposBase.emission; em.rateOverTime = tasaBaseCopos;
        var main = coposBase.main; main.maxParticles = maxBaseCopos;
        var vel = coposBase.velocityOverLifetime;
        vel.x = velBaseX; vel.y = velBaseY; vel.z = velBaseZ; vel.space = velBaseEspacio; vel.enabled = velBaseActiva;
        var rend = coposBase.GetComponent<ParticleSystemRenderer>();
        rend.velocityScale = rendVelBase; rend.lengthScale = rendLongBase;
        capturadoCopos = false;
    }

    void CapturarAmbiente()
    {
        nieblaBaseActiva = RenderSettings.fog;
        nieblaBaseColor = RenderSettings.fogColor;
        nieblaBaseDensidad = RenderSettings.fogDensity;
        nieblaBaseModo = RenderSettings.fogMode;

        luces.Clear(); lucesIntensidad.Clear(); lucesColor.Clear();
        var contenedor = transform.parent != null ? transform.parent.parent : null;
        if (contenedor != null)
        {
            foreach (Transform hijo in contenedor)
            {
                var luz = hijo.GetComponent<Light>();
                if (luz == null || luz.type != LightType.Directional) continue;
                luces.Add(luz); lucesIntensidad.Add(luz.intensity); lucesColor.Add(luz.color);
            }
        }

        if (volumen != null)
        {
            volumenBase = null;
            foreach (var v in FindObjectsByType<PostProcessVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (v != volumen && v.isGlobal && v.gameObject.name == "PostFX Runtime Global") { volumenBase = v; break; }
            volumen.weight = 0f;
            volumen.gameObject.SetActive(true);
        }
    }

    void RestaurarAmbiente()
    {
        RenderSettings.fog = nieblaBaseActiva;
        RenderSettings.fogColor = nieblaBaseColor;
        RenderSettings.fogDensity = nieblaBaseDensidad;
        RenderSettings.fogMode = nieblaBaseModo;

        for (int i = 0; i < luces.Count; i++)
        {
            if (luces[i] == null) continue;
            luces[i].intensity = lucesIntensidad[i];
            luces[i].color = lucesColor[i];
        }
        luces.Clear(); lucesIntensidad.Clear(); lucesColor.Clear();

        if (volumen != null)
        {
            volumen.weight = 0f;
            volumen.gameObject.SetActive(false);
        }
    }

    void CrearVolumen()
    {
        var contenedor = transform.parent != null ? transform.parent.parent : null;
        Camera cam = contenedor != null ? contenedor.GetComponentInChildren<Camera>(true) : null;
        var capaPost = cam != null ? cam.GetComponent<PostProcessLayer>() : null;
        if (capaPost == null) return;

        int capa = -1;
        int mascara = capaPost.volumeLayer.value;
        for (int i = 0; i < 32; i++) if ((mascara & (1 << i)) != 0) { capa = i; break; }
        if (capa < 0) return;

        var go = new GameObject("Tormenta de Nieve - PostFX (Runtime)") { layer = capa, hideFlags = HideFlags.DontSave };
        go.SetActive(false);
        go.transform.SetParent(raiz.transform.parent, false);
        volumen = go.AddComponent<PostProcessVolume>();
        volumen.isGlobal = true;
        volumen.priority = 150f;
        volumen.weight = 0f;
        perfil = ScriptableObject.CreateInstance<PostProcessProfile>();
        perfil.name = "Tormenta de Nieve (Runtime)";
        perfil.hideFlags = HideFlags.DontSave;

        vineta = perfil.AddSettings<Vignette>();
        vineta.enabled.Override(true);
        vineta.color.Override(new Color(.74f, .82f, .92f, 1f)); // bordes frios
        vineta.intensity.Override(.32f);
        vineta.smoothness.Override(.5f);

        color = perfil.AddSettings<ColorGrading>();
        color.enabled.Override(true);
        color.temperature.Override(-22f);
        color.saturation.Override(-26f);
        color.colorFilter.Override(new Color(.86f, .91f, 1f, 1f));
        volumen.sharedProfile = perfil;
    }

    static Texture2D CrearTexturaNiebla()
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false, false)
        { name = "Niebla de tormenta (Runtime)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2f - 1f, v = (y + .5f) / n * 2f - 1f;
                float radio = Mathf.Sqrt(u * u + v * v);
                float borde = Mathf.Clamp01(1f - radio);
                borde = borde * borde * (3f - 2f * borde);
                float ruido = Mathf.PerlinNoise(x * .045f + 3.1f, y * .045f + 7.7f) * .65f
                    + Mathf.PerlinNoise(x * .11f + 11f, y * .11f + 2f) * .35f;
                float a = borde * Mathf.SmoothStep(.18f, .82f, ruido);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
        }
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }
}
