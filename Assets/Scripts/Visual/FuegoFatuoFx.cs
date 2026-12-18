using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Sigue el cuadro ya colocado por UnidadAnimacionIlustrada, sin modificar la malla.
public sealed class FuegoFatuoFx : BaseMeshEffect
{
    static Material material;
    static readonly int Reloj = Shader.PropertyToID("_Reloj");
    ParticleSystem fuego;
    ParticleSystemRenderer dibujo;
    Unidad unidad;
    Image imagen;

    // Centro del penacho en milésimas del rectángulo original de cada cuadro.
    // Los rectángulos aún incluyen el espacio vacío de las antiguas llamas.
    static readonly Dictionary<RectInt, Vector2> anclas = new Dictionary<RectInt, Vector2>();
    static void CargarAnclas()
    {
        if (anclas.Count > 0) return;
        var datos = Resources.Load<TextAsset>("Enemigos48/FuegoFatuo/A/Anclas");
        if (!datos) return;
        foreach (var linea in datos.text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(linea)) continue;
            var a = System.Array.ConvertAll(linea.Split(','), int.Parse);
            anclas[new RectInt(a[0], a[1], a[2], a[3])] = new Vector2(a[4], a[5]) * .001f;
        }
    }

    internal static void Encender(Unidad unidad)
    {
        var secuencia = SecuenciaNPC.De(unidad);
        if (secuencia == null) return;
        Image imagen = unidad.GetComponent<UnidadPoseController>().targetImage;
        var emisor = imagen.transform.Find("Particle System");
        if (!emisor || !emisor.TryGetComponent(out ParticleSystem ps)) return;

        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (!material)
        {
            var shader = Resources.Load<Shader>("BosqueArdienteFuego");
            var atlas = Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
            if (!shader || !shader.isSupported || !atlas) return;
            material = new Material(shader) { hideFlags = HideFlags.DontSave, renderQueue = 3000 };
            material.SetTexture("_Flipbook", atlas);
            material.SetFloat("_UsarFlipbook", 1);
        }

        var fx = imagen.gameObject.AddComponent<FuegoFatuoFx>();
        CargarAnclas();
        fx.imagen = imagen;
        fx.unidad = unidad;
        fx.fuego = ps;
        fx.dibujo = ps.GetComponent<ParticleSystemRenderer>();
        fx.dibujo.sharedMaterial = material;
        // El cuadro de reposo mide 175 px. La escala local del sistema evita heredar
        // la escala desigual del Canvas (sobre todo la profundidad).
        float alto = imagen.transform.TransformVector(Vector3.up * secuencia.Escala(imagen.rectTransform.rect) * 175f).magnitude;
        emisor.localRotation = Quaternion.identity;
        emisor.localScale = Vector3.one * alto;

        var main = ps.main;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 24;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.36f, .62f);
        main.startSpeed = 0;
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(.21f, .34f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(.46f, .72f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-.23f, .23f);
        // El shader usa el rojo para elegir el cuadro inicial y el espejo de cada llama.
        main.startColor = new ParticleSystem.MinMaxGradient(Color.black, Color.red);
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(.23f, .04f, .01f);
        var velocidad = ps.velocityOverLifetime;
        velocidad.enabled = true;
        velocidad.space = ParticleSystemSimulationSpace.Local;
        velocidad.x = new ParticleSystem.MinMaxCurve(-.09f, .09f);
        velocidad.y = new ParticleSystem.MinMaxCurve(.43f, .72f);
        velocidad.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var tamano = ps.sizeOverLifetime;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0, .68f), new Keyframe(.22f, 1), new Keyframe(1, .18f)));
        var color = ps.colorOverLifetime;
        var gradiente = new Gradient();
        gradiente.alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.62f, .14f),
            new GradientAlphaKey(.38f, .54f), new GradientAlphaKey(0, 1) };
        color.color = gradiente;
        var emision = ps.emission;
        emision.rateOverTime = 26;
        ps.Simulate(.62f, false);
        ps.Play(false);
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!fuego || !imagen.sprite || vh.currentVertCount < 3) return;
        // El último triángulo pertenece al dibujo, incluso si Shadow añadió copias.
        UIVertex v = default;
        vh.PopulateUIVertex(ref v, vh.currentVertCount - 1);
        var limites = new Bounds(v.position, Vector3.zero);
        for (int i = 2; i <= 3; i++)
        {
            vh.PopulateUIVertex(ref v, vh.currentVertCount - i);
            limites.Encapsulate(v.position);
        }
        var r = imagen.sprite.rect;
        float k = 100f / imagen.sprite.pixelsPerUnit;
        var clave = new RectInt(Vector2Int.RoundToInt(r.position * k), Vector2Int.RoundToInt(r.size * k));
        if (!anclas.TryGetValue(clave, out var uv)) uv = Vector2.one * .5f;
        fuego.transform.localPosition = limites.min + Vector3.Scale(limites.size, uv);
    }

    void LateUpdate()
    {
        if (!fuego) return;
        material.SetFloat(Reloj, Mathf.Repeat(Time.time, 6400f / 19f));
        var lienzo = graphic.canvas;
        dibujo.enabled = graphic.isActiveAndEnabled && lienzo && lienzo.isActiveAndEnabled;
        if (!dibujo.enabled) return;
        dibujo.sortingLayerID = lienzo.sortingLayerID;
        dibujo.sortingOrder = lienzo.sortingOrder - 1;
        if (unidad.HP_actual <= 0)
        {
            if (fuego.isEmitting) fuego.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
        else if (!fuego.isPlaying) fuego.Play(false);
    }
}
