using UnityEngine;

/// <summary>
/// VFX del Tótem Ritual Kale'Tav. Capa procedural provisoria (paleta roja/brasa de la Bruja) hasta que Codex
/// entregue el arte definitivo. La intensidad crece con la etapa del ritual (1..6):
/// circulo runico en el suelo mas grande y opaco, brasas mas densas, columna de luz y latido.
/// </summary>
public class TotemRitualVfx : MonoBehaviour
{
    private static readonly Color Rojo = BrujaMaldicionVfx.Rojo;
    private static readonly Color Brasa = BrujaMaldicionVfx.Brasa;
    private static readonly Color Brillo = BrujaMaldicionVfx.Brillo;

    private Unidad unidad;
    private GameObject contenedorRuna;
    private Transform giroRuna;
    private SpriteRenderer runa;
    private GameObject columnaGO;
    private SpriteRenderer columna;
    private GameObject brasasGO;
    private ParticleSystem brasas;
    private float cas;
    private float tiempo;
    private int etapa;
    private float intensidad;          // 0..1 actual (suavizado)
    private float intensidadObjetivo;  // 0..1 segun etapa
    private bool apagando;

    public static TotemRitualVfx Adjuntar(Unidad totem)
    {
        if (totem == null) { return null; }
        TotemRitualVfx fx = totem.GetComponent<TotemRitualVfx>();
        if (fx == null)
        {
            fx = totem.gameObject.AddComponent<TotemRitualVfx>();
            fx.Iniciar(totem);
        }

        return fx;
    }

    void Iniciar(Unidad totem)
    {
        unidad = totem;
        cas = GulekGulVfx.TamanoCasilla();

        contenedorRuna = new GameObject("TotemRitual_Runa");
        GameObject g = new GameObject("Giro");
        g.transform.SetParent(contenedorRuna.transform, false);
        giroRuna = g.transform;
        runa = g.AddComponent<SpriteRenderer>();
        runa.sprite = BrujaMaldicionVfx.ObtenerSpriteRuna();
        runa.sortingLayerID = 0;
        runa.sortingOrder = 4;
        runa.color = new Color(1f, 1f, 1f, 0f);

        columnaGO = new GameObject("TotemRitual_Columna");
        columna = columnaGO.AddComponent<SpriteRenderer>();
        columna.sprite = BrujaMaldicionVfx.ObtenerCirculoSuave();
        columna.sortingLayerID = 0;
        columna.sortingOrder = 5;
        columna.color = new Color(Rojo.r, Rojo.g, Rojo.b, 0f);
        GulekGulVfx.AlFrente(columnaGO);

        brasasGO = new GameObject("TotemRitual_Brasas");
        brasas = brasasGO.AddComponent<ParticleSystem>();
        brasas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer rend = brasasGO.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = ObtenerMaterial();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        var main = brasas.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(cas * 0.05f, cas * 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.02f, cas * 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(Brillo, Brasa);
        main.gravityModifier = -0.15f;
        main.maxParticles = 80;
        var emision = brasas.emission;
        emision.enabled = true;
        emision.rateOverTime = 0f;
        var shape = brasas.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = cas * 0.3f;
        GulekGulVfx.AplicarGradiente(brasas, Brasa, 0.75f, 0.2f);
        brasas.Play();
        RenderOrderHelper.ForzarProyectilAlFrente(brasasGO);

        // Brillo leve aun en etapa 0: el tótem ya "respira".
        intensidadObjetivo = 0.08f;
        Colocar();
    }

    public void FijarEtapa(int nuevaEtapa)
    {
        etapa = Mathf.Clamp(nuevaEtapa, 0, KaleTavTotemRitual.EtapaFinal);
        intensidadObjetivo = Mathf.Lerp(0.08f, 1f, etapa / (float)KaleTavTotemRitual.EtapaFinal);
        PulsoEtapa(VfxKit.Pies(unidad), etapa);
    }

    public void Apagar()
    {
        apagando = true;
    }

    Vector3 PiesTotem()
    {
        if (unidad == null) { return transform.position; }
        if (unidad.bGrande || unidad.CasillaPosicion == null) { return unidad.transform.position; }
        return unidad.CasillaPosicion.transform.position;
    }

    void Colocar()
    {
        Vector3 pies = PiesTotem() + new Vector3(0f, cas * 0.02f, 0f);
        if (contenedorRuna != null) { contenedorRuna.transform.position = pies; }
        if (brasasGO != null) { brasasGO.transform.position = pies; }
        if (columnaGO != null) { columnaGO.transform.position = pies + new Vector3(0f, cas * 0.55f, 0f); }
    }

    void Update()
    {
        if (unidad == null) { Destroy(this); return; }
        tiempo += Time.deltaTime;

        float objetivo = apagando ? 0f : intensidadObjetivo;
        intensidad = Mathf.MoveTowards(intensidad, objetivo, Time.deltaTime * (apagando ? 1.5f : 0.6f));
        bool completo = etapa >= KaleTavTotemRitual.EtapaFinal;

        // Latido: mas rapido y marcado en etapas altas.
        float velocidad = 1.6f + intensidad * 3.2f;
        float latido = 0.8f + 0.2f * Mathf.Sin(tiempo * velocidad);

        if (runa != null)
        {
            float escala = cas * (0.9f + 0.7f * intensidad);
            Transform planoRuna = contenedorRuna.transform;
            planoRuna.localScale = new Vector3(escala, escala, 1f);
            // Mantener el círculo en pantalla pese a la inclinación de la cámara.
            GameObject camaraBatalla = BattleManager.Instance?.goCamara;
            if (camaraBatalla != null) { planoRuna.rotation = camaraBatalla.transform.rotation; }
            runa.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.12f + 0.55f * intensidad) * latido * (intensidad > 0.001f ? 1f : 0f));
            giroRuna.localRotation = Quaternion.Euler(0f, 0f, -tiempo * (10f + 30f * intensidad));
        }

        if (columna != null)
        {
            float alphaColumna = Mathf.Clamp01((intensidad - 0.25f) / 0.75f) * 0.32f * latido;
            columnaGO.transform.localScale = new Vector3(cas * (0.35f + 0.25f * intensidad), cas * (0.9f + 1.1f * intensidad), 1f);
            Color c = completo ? Color.Lerp(Rojo, Brillo, 0.35f) : Rojo;
            columna.color = new Color(c.r, c.g, c.b, alphaColumna);
        }

        if (brasas != null)
        {
            var emision = brasas.emission;
            emision.rateOverTime = apagando ? 0f : 2f + 22f * intensidad;
        }

        Colocar();

        if (apagando && intensidad <= 0.005f)
        {
            Destroy(this);
        }
    }

    void OnDestroy()
    {
        if (contenedorRuna != null) { Destroy(contenedorRuna); }
        if (columnaGO != null) { Destroy(columnaGO); }
        if (brasasGO != null) { Destroy(brasasGO, 1.6f); }
    }

    // ------------------------------------------------------------------ efectos puntuales

    /// <summary>Pulso al subir de etapa: onda y rafaga que crecen con la etapa.</summary>
    public static void PulsoEtapa(Vector3 pies, int etapa)
    {
        float k = Mathf.Lerp(0.6f, 1.4f, etapa / (float)KaleTavTotemRitual.EtapaFinal);
        float cas = GulekGulVfx.TamanoCasilla();
        VfxKit.AnilloSuelo(pies, Rojo, 0.3f, 1.4f * k, 0.6f, 0.55f);
        VfxKit.Columna(pies, Brasa, 0.35f * k, 1.6f * k, 0.7f, 0.35f);
        VfxKit.Rafaga(pies + new Vector3(0f, cas * 0.4f, 0f), Brillo, Rojo, Mathf.RoundToInt(8 + 4 * etapa),
            new VfxKit.Particulas { radio = 0.25f, velMin = 0.3f, velMax = 0.9f * k, ascenso = 0.4f, alphaPico = 0.75f });
        if (etapa >= KaleTavTotemRitual.EtapaFinal)
        {
            GulekGulVfx.OndaDeChoque(pies + new Vector3(0f, cas * 0.3f, 0f), 1.6f, new Color(Rojo.r, Rojo.g, Rojo.b, 0.9f), 0.7f, 3);
            GulekGulVfx.SacudirCamara(0.4f, 0.25f);
        }
        else
        {
            GulekGulVfx.SacudirCamara(0.08f + 0.03f * etapa, 0.12f);
        }
    }

    /// <summary>Impacto arcano sobre un personaje que fallo la TS.</summary>
    public static void ImpactoArcano(Unidad objetivo)
    {
        if (objetivo == null) { return; }
        Vector3 pos = objetivo.uImage != null ? objetivo.uImage.transform.position : objetivo.transform.position;
        BrujaMaldicionVfx.ImpactoMaldicion(pos, VfxKit.Pies(objetivo), false);
    }

    /// <summary>Curacion ritual sobre un Kale'Tav: brasas que suben.</summary>
    public static void CuracionRitual(Unidad objetivo)
    {
        if (objetivo == null) { return; }
        Vector3 pies = VfxKit.Pies(objetivo);
        VfxKit.Columna(pies, Brasa, 0.4f, 1.2f, 0.6f, 0.28f);
        VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.2f, 0f), Brillo, Brasa, 7,
            new VfxKit.Particulas { radio = 0.22f, horizontal = true, velMin = 0.05f, velMax = 0.15f, ascenso = 0.5f, alphaPico = 0.6f });
    }

    /// <summary>Sanacion de la Bruja al tótem: hilo rojo y destello en la base.</summary>
    public static void SanacionBruja(Unidad bruja, Unidad totem)
    {
        if (bruja == null || totem == null) { return; }
        VfxKit.Linea(VfxKit.Pecho(bruja, 0.6f), VfxKit.Pecho(totem, 0.6f), Rojo, 0.05f, 0.5f, 0.55f);
        CuracionRitual(totem);
    }

    /// <summary>El tótem se derrumba.</summary>
    public static void Derrumbe(Unidad totem)
    {
        if (totem == null) { return; }
        Vector3 pies = VfxKit.Pies(totem);
        float cas = GulekGulVfx.TamanoCasilla();
        GulekGulVfx.OndaDeChoque(pies + new Vector3(0f, cas * 0.2f, 0f), 1.2f, new Color(Brasa.r, Brasa.g, Brasa.b, 0.8f), 0.6f, 2);
        VfxKit.Humo(pies + new Vector3(0f, cas * 0.3f, 0f), new Color(0.25f, 0.08f, 0.06f), 10, 0.35f, 0.18f, 0.35f, 0.4f);
        VfxKit.Rafaga(pies + new Vector3(0f, cas * 0.5f, 0f), Brillo, Rojo, 16,
            new VfxKit.Particulas { radio = 0.3f, velMin = 0.6f, velMax = 1.6f, gravedad = 0.8f, alphaPico = 0.85f });
        GulekGulVfx.SacudirCamara(0.3f, 0.2f);
    }

    private static Material material;

    static Material ObtenerMaterial()
    {
        if (material != null) { return material; }
        Shader shader = ShaderCache.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null) { shader = ShaderCache.Find("Sprites/Default"); }
        if (shader == null) { return null; }
        material = new Material(shader) { name = "TotemRitual_Brasas" };
        if (material.HasProperty("_MainTex")) { material.mainTexture = BrujaMaldicionVfx.ObtenerCirculoSuave().texture; }
        if (material.HasProperty("_Color")) { material.color = Color.white; }
        return material;
    }
}
