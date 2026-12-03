using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Detalles exclusivamente visuales. Usa su propia semilla y respeta incluso las rutas ocultas.
[DisallowMultipleComponent]
public sealed class AdornosBosqueArdiente : MonoBehaviour
{
    struct Tramo { public Vector3 a, b; public float margen; }
    struct Adorno { public GameObject objeto; public Vector3 centro; public float radio; }
    readonly List<Tramo> caminos = new List<Tramo>();
    readonly List<Vector3> nodos = new List<Vector3>();
    readonly List<Vector4> ocupados = new List<Vector4>();
    readonly List<Adorno> adornos = new List<Adorno>();
    readonly List<Mesh> mallas = new List<Mesh>();
    AtributosZona zona;
    MapDecorator decorador;
    GameObject raiz;
    Material material;
    System.Random rng;
    Bounds terreno;
    float paso;
    Vector4 grieta;
    static readonly int IdGrietaBosque = Shader.PropertyToID("_GrietaBosque");

    public int CantidadAdornos => adornos.Count;

    // Fraccion de arboles que se conserva (el resto no se crea).
    const float FraccionArbolesBosque = .527f;
    const float DensidadArbolesBosque = .90f * .90f;
    const float EscalaArbolNuevo = .85f * .93f * .90f * .90f;
    const float HundimientoPieArbol = .045f;
    const float EscalaFinalSilueta = .90f;
    const float DescensoFinalPieArbol = .03f;
    const float AnchoArbolNuevo = .82f;

    public static float EscalaArbol(string nombre, Vector3 posicion)
    {
        if (!nombre.StartsWith("BosqueArdiente - Arbol", System.StringComparison.Ordinal)) return 1f;

        // Umbral estable por posición para ralear árboles sanos y quemados.
        bool sano = nombre.StartsWith("BosqueArdiente - ArbolSano", System.StringComparison.Ordinal);
        float fraccion = (sano ? 1f : FraccionArbolesBosque) * DensidadArbolesBosque;
        float azar = Mathf.Sin(posicion.x * 91.7f + posicion.z * 47.3f) * 43758.5453f;
        if (azar - Mathf.Floor(azar) > fraccion) return 0f;

        // Los claros comparten posición entre tandas, con bordes irregulares y algunos restos bajos.
        float grupo = Mathf.PerlinNoise(posicion.x * .12f + 43.1f, posicion.z * .12f + 16.3f);
        float variacion = Mathf.PerlinNoise(posicion.x * 2.63f + 4.3f, posicion.z * 2.63f + 31.7f);
        switch (nombre)
        {
            case "BosqueArdiente - Arbol1":
                if (grupo < .36f && variacion < .48f) return 0f;
                return grupo < .40f ? Mathf.Lerp(.51f, .79f, variacion) : Mathf.Lerp(.70f, 1.02f, variacion);
            case "BosqueArdiente - Arbol2":
                return Mathf.Lerp(.53f, .94f, variacion);
            case "BosqueArdiente - Arbol3":
                return grupo < .37f ? .70f : Mathf.Lerp(.98f, 1.22f, variacion);
            case "BosqueArdiente - ArbolSano1":
                return Mathf.Lerp(.70f, .99f, variacion);
            default:
                return 1f;
        }
    }

    static readonly Rect[] RegionesSprites =
    {
        new Rect(0.032695f, 0.539075f, 0.431419f, 0.358852f),
        new Rect(0.547049f, 0.529506f, 0.378788f, 0.453748f),
        new Rect(0.079745f, 0.023923f, 0.309410f, 0.413876f),
        new Rect(0.591707f, 0.020734f, 0.347687f, 0.475279f),
    };
    static readonly float[] AlturasSprites = { .78f, .94f, .56f, 1.06f };
    static readonly float[] AnchosSprites = { .94f, .82f, .67f, .73f };

    static Material[] CrearMaterialesArbol(Material referencia)
    {
        var textura = Resources.Load<Texture2D>("BosqueArdienteArbolesCarbonizados");
        // Baja y Media usan la version diferida: sin ella cada arbol cercano a una luz se dibuja por separado.
        var shader = Resources.Load<Shader>(GraphicsQuality.Current.level <= GraphicsQuality.Medium
            ? "BosqueArdienteArbolesLigero" : "BosqueArdienteArboles");
        if (referencia == null || textura == null || shader == null || !shader.isSupported)
            return System.Array.Empty<Material>();
        var materiales = new Material[RegionesSprites.Length * 2];
        for (int i = 0; i < materiales.Length; i++)
        {
            int variante = i % RegionesSprites.Length;
            bool espejo = i >= RegionesSprites.Length;
            var region = RegionesSprites[variante];
            var material = new Material(shader)
                { name = "Sprite de árbol carbonizado " + (variante + 1) + (espejo ? " invertido" : ""),
                hideFlags = HideFlags.DontSave, enableInstancing = true };
            material.mainTexture = textura;
            material.mainTextureScale = new Vector2(espejo ? -region.width : region.width, region.height);
            material.mainTextureOffset = new Vector2(espejo ? region.xMax : region.xMin, region.yMin);
            materiales[i] = material;
        }
        return materiales;
    }

    static uint MuestraPorPosicion(Vector3 posicion)
    {
        return unchecked((uint)(Mathf.RoundToInt(posicion.x * 100f) * 73856093
            ^ Mathf.RoundToInt(posicion.z * 100f) * 19349663));
    }

    static bool UsarSiluetaRecta(Vector3 posicion) => MuestraPorPosicion(posicion) % 100u < 15u;

    public static void OrientarPiedra(GameObject piedra, Vector3 posicion)
    {
        // Antes de convertir la sombra, el único SpriteRenderer es el cuerpo de la piedra.
        var sprite = piedra.GetComponentInChildren<SpriteRenderer>();
        if (sprite != null)
            sprite.flipX ^= MuestraPorPosicion(posicion) % 100u < 40u;
    }

    public static void AjustarAlturaArbol(GameObject arbol, float factor, ref Material[] sprites, MapDecorator sueloHorizonte = null)
    {
        // Ajusta la silueta desde el pie original del prefab.
        var silueta = arbol.GetComponentInChildren<MeshRenderer>();
        if (silueta == null) return;
        float pie = silueta.bounds.min.y - HundimientoPieArbol;
        var escala = silueta.transform.localScale;
        if (sprites == null) sprites = CrearMaterialesArbol(silueta.sharedMaterial);
        if (sprites.Length != 0)
        {
            var posicion = arbol.transform.position;
            int indice = Mathf.Clamp(Mathf.FloorToInt(Mathf.PerlinNoise(posicion.x * 12.13f + 40.8f,
                posicion.z * 12.13f + 5.1f) * 5f - .48f), 0, RegionesSprites.Length - 1);
            if (indice < 2 && UsarSiluetaRecta(posicion)) indice = 3;
            bool espejo = Mathf.PerlinNoise(posicion.x * 15.21f + 32.7f, posicion.z * 15.21f + 12.8f) > .5f;
            silueta.sharedMaterial = sprites[indice + (espejo ? RegionesSprites.Length : 0)];
            // Las dos siluetas más anchas se achican en altura y anchura.
            float escalaSilueta = indice < 2 ? .90f : 1f;
            escala.x *= AnchosSprites[indice] * escalaSilueta;
            factor *= AlturasSprites[indice] * escalaSilueta;
        }
        factor *= EscalaArbolNuevo;
        escala.x *= EscalaArbolNuevo * AnchoArbolNuevo;
        float inclinacion = Mathf.PerlinNoise(arbol.transform.position.x * 3.5f + 102.3f,
            arbol.transform.position.z * 3.5f + 40.1f);
        escala.y *= factor;
        escala.x *= Mathf.Lerp(.94f, 1.29f, inclinacion);
        silueta.transform.localScale = escala;
        silueta.transform.Rotate(0f, 0f, Mathf.Lerp(-9f, 9f, inclinacion), Space.Self);
        silueta.transform.position += Vector3.up * (pie - silueta.bounds.min.y);
        // El ajuste final va después de la escala aleatoria y solo afecta al Quad.
        var escalaAleatoria = silueta.GetComponent<RandomizeScaleAnchorBottom>()
            ?? arbol.GetComponent<RandomizeScaleAnchorBottom>();
        if (escalaAleatoria != null && escalaAleatoria.enabled)
            escalaAleatoria.AjustarSiluetaBosqueAlIniciar(silueta, sueloHorizonte);
        else
            AjustarApoyoFinal(silueta, sueloHorizonte);
    }

    internal static void AjustarApoyoFinal(MeshRenderer silueta, MapDecorator sueloHorizonte)
    {
        float pie = silueta.bounds.min.y - DescensoFinalPieArbol;
        var escala = silueta.transform.localScale;
        escala.x *= EscalaFinalSilueta;
        escala.y *= EscalaFinalSilueta;
        silueta.transform.localScale = escala;
        // En el borde muestrea debajo de la silueta, que puede estar descentrada respecto al prefab.
        if (sueloHorizonte != null && sueloHorizonte.TrySampleSurface(silueta.bounds.center, out var suelo, out _))
            pie = suelo.y - .065f;
        silueta.transform.position += Vector3.up * (pie - silueta.bounds.min.y);
    }

    public static IEnumerator Generar(AtributosZona atributos)
    {
        if (atributos == null || atributos.ID != 1 || atributos.TexturaTerreno == null
            || atributos.bosqueardienteContenedorGameObjects == null) yield break;
        var contenedor = atributos.bosqueardienteContenedorGameObjects;
        var generador = contenedor.GetComponent<AdornosBosqueArdiente>();
        if (generador == null) generador = contenedor.AddComponent<AdornosBosqueArdiente>();
        yield return generador.Construir(atributos);
    }

    IEnumerator Construir(AtributosZona atributos)
    {
        Limpiar();
        zona = atributos;
        decorador = zona.GetComponent<MapDecorator>();
        var shader = Resources.Load<Shader>("BosqueArdienteMadera");
        if (decorador == null || shader == null) yield break;
        material = new Material(shader) { name = "Madera carbonizada del bosque (Runtime)", hideFlags = HideFlags.DontSave };
        raiz = new GameObject("Troncos, tocones y ramas quemadas (Runtime)") { layer = zona.TexturaTerreno.gameObject.layer };
        raiz.transform.SetParent(transform, true); // Tamaños de mundo, sin heredar escala no uniforme.
        terreno = zona.TexturaTerreno.bounds;
        paso = CampaignManager.Instance != null && CampaignManager.Instance.scMapaManager != null
            ? Mathf.Clamp(CampaignManager.Instance.scMapaManager.ObtenerPasoMapa(), 3, 12) : 5;
        rng = new System.Random(unchecked(decorador.GetReliefSeed() ^ (zona.FASE * 19349663) ^ 0x4b057e));
        RecolectarExclusiones();
        ConstruirGrieta();
        int cantidad = Mathf.Clamp(Mathf.RoundToInt(terreno.size.x * terreno.size.z / (paso * paso * 3.5f)), 24, 72);
        cantidad = Mathf.RoundToInt(cantidad * GraphicsQuality.Pick(.55f, .8f, 1f));
        for (int i = 0; i < cantidad; i++)
        {
            if (zona == null || zona.ID != 1) yield break;
            int tipo = i % 5;
            float radio = paso * (tipo == 0 ? Rango(.20f, .28f) : Rango(.10f, .18f));
            for (int intento = 0; intento < 24; intento++)
            {
                var p = new Vector3(Rango(terreno.min.x + radio, terreno.max.x - radio), terreno.center.y,
                    Rango(terreno.min.z + radio, terreno.max.z - radio));
                if (!LugarLibre(p, radio, out var centro)) continue;
                CrearDetalle(centro, radio, tipo);
                break;
            }
            if (i % 4 == 3) yield return null;
        }
    }

    void ConstruirGrieta()
    {
        const float semilargo = 5.1f;
        foreach (float fraccion in new[] { .59f, .45f, .73f, .32f })
        {
            Vector3 centro = new Vector3(Mathf.Lerp(terreno.min.x, terreno.max.x, fraccion),
                terreno.center.y, terreno.max.z - 4.2f);
            bool libre = true;
            for (int i = -3; i <= 3 && libre; i++)
            {
                var punto = centro + Vector3.right * (i * semilargo / 3f);
                foreach (var nodo in nodos)
                    if (DistanciaXZ(punto, nodo) < 3.5f) { libre = false; break; }
                foreach (var tramo in caminos)
                    if (DistanciaSegmento(punto, tramo.a, tramo.b) < tramo.margen + 2.5f) { libre = false; break; }
            }
            if (!libre || !decorador.TrySampleSurface(centro, out _, out _)) continue;
            grieta = new Vector4(centro.x, centro.z, semilargo, 1f);
            FijarGrieta(grieta);
            foreach (Transform objeto in decorador.transform)
            {
                if (!objeto.name.StartsWith("BosqueArdiente - Arbol", System.StringComparison.Ordinal)) continue;
                var p = objeto.position - centro;
                if (Mathf.Abs(p.x) < semilargo && Mathf.Abs(p.z) < 1f)
                    objeto.gameObject.SetActive(false);
            }

            // Lajas partidas ancladas en el suelo a cada lado del corte.
            var vertices = new List<Vector3>();
            var colores = new List<Color>();
            var indices = new List<int>();
            var azar = new System.Random(unchecked(decorador.GetReliefSeed() ^ 0x7139));
            for (int i = 0; i < 7; i++)
            {
                float lado = i % 2 == 0 ? -1f : 1f;
                float x = (i - 3) * 1.35f + Mathf.Lerp(-.51f, .54f, (float)azar.NextDouble());
                var p = centro + new Vector3(x, 0, lado * (.40f + (float)azar.NextDouble() * .63f));
                if (!decorador.TrySampleSurface(p, out var baseLaja, out _)) continue;
                float alto = Mathf.Lerp(.16f, .81f, (float)azar.NextDouble());
                int inicio = vertices.Count;
                for (int j = 0; j < 5; j++)
                {
                    float angulo = j * Mathf.PI * .4f + i;
                    float radio = Mathf.Lerp(.37f, .68f, (float)azar.NextDouble());
                    var borde = baseLaja + new Vector3(Mathf.Cos(angulo) * radio, -.06f, Mathf.Sin(angulo) * radio * .52f);
                    vertices.Add(raiz.transform.InverseTransformPoint(borde));
                    colores.Add(new Color(.084f, .092f, .105f));
                }
                vertices.Add(raiz.transform.InverseTransformPoint(baseLaja + new Vector3(.25f, alto, lado * .10f)));
                colores.Add(new Color(.15f, .163f, .18f));
                for (int j = 0; j < 5; j++) Triangulo(indices, inicio + j, inicio + 5, inicio + (j + 1) % 5);
            }
            var malla = new Mesh { name = "Lajas de la grieta", hideFlags = HideFlags.DontSave };
            malla.SetVertices(vertices); malla.SetColors(colores); malla.SetTriangles(indices, 0);
            malla.RecalculateNormals(); malla.RecalculateBounds();
            var lajas = new GameObject("Lajas de la grieta espectral") { layer = raiz.layer };
            lajas.transform.SetParent(raiz.transform, false);
            lajas.AddComponent<MeshFilter>().sharedMesh = malla;
            var renderer = lajas.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mallas.Add(malla);
            return;
        }
    }

    void FijarGrieta(Vector4 valor)
    {
        var suelo = zona != null && zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
        if (suelo != null && suelo.HasProperty(IdGrietaBosque)) suelo.SetVector(IdGrietaBosque, valor);
    }

    void RecolectarExclusiones()
    {
        caminos.Clear(); nodos.Clear(); ocupados.Clear();
        foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (nodo.gameObject.scene == zona.gameObject.scene) nodos.Add(nodo.transform.position);
        foreach (var camino in Object.FindObjectsByType<CaminoMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (camino.gameObject.scene != zona.gameObject.scene) continue;
            var linea = camino.GetComponent<LineRenderer>();
            if (linea == null) continue;
            float escala = Mathf.Max(Mathf.Abs(linea.transform.lossyScale.x), Mathf.Abs(linea.transform.lossyScale.z));
            float margen = camino.GetWidth() * escala * 1.1f + paso * .14f;
            for (int i = 1; i < linea.positionCount; i++)
                caminos.Add(new Tramo { a = Punto(linea, i - 1), b = Punto(linea, i), margen = margen });
        }
        foreach (Transform hijo in decorador.transform)
        {
            if (!hijo.name.EndsWith("(Clone)")) continue;
            var renderer = hijo.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer is ParticleSystemRenderer) continue;
            float radio = Mathf.Clamp(Mathf.Min(renderer.bounds.size.x, renderer.bounds.size.z) * .3f, .15f, paso * .35f);
            ocupados.Add(new Vector4(hijo.position.x, 0, hijo.position.z, radio));
        }
    }

    bool LugarLibre(Vector3 p, float radio, out Vector3 centro)
    {
        centro = p;
        if (!decorador.PasaMargenCornisaFrontal(p, radio)
            || !decorador.TrySampleSurface(p, out centro, out var normal) || normal.y < .92f) return false;
        foreach (var nodo in nodos)
            if (DistanciaXZ(centro, nodo) < radio + paso * .32f) return false;
        foreach (var tramo in caminos)
            if (DistanciaSegmento(centro, tramo.a, tramo.b) < radio + tramo.margen) return false;
        foreach (var objeto in ocupados)
            if (DistanciaXZ(centro, objeto) < radio + objeto.w) return false;
        foreach (var adorno in adornos)
            if (DistanciaXZ(centro, adorno.centro) < radio + adorno.radio + paso * .2f) return false;
        foreach (var eje in Ejes)
            if (!decorador.TrySampleSurface(centro + eje * radio, out var borde, out _)
                || Mathf.Abs(borde.y - centro.y) > radio * .4f) return false;
        return true;
    }

    static readonly Vector3[] Ejes = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

    void CrearDetalle(Vector3 centro, float radio, int tipo)
    {
        var vertices = new List<Vector3>(); var colores = new List<Color>(); var indices = new List<int>();
        var giro = Quaternion.Euler(0, Rango(0, 360), 0);
        Color carbon = new Color(.047f, .039f, .033f), corte = new Color(.105f, .077f, .052f);
        if (tipo == 0)
        {
            Vector3 a = Apoyo(centro + giro * Vector3.left * radio * .74f) - centro;
            Vector3 b = Apoyo(centro + giro * Vector3.right * radio * .74f) - centro;
            float grueso = radio * .16f;
            AgregarRama(vertices, colores, indices, a + Vector3.up * grueso * .5f, b + Vector3.up * grueso * .6f, grueso, carbon, corte);
            AgregarRama(vertices, colores, indices, Vector3.up * grueso, giro * new Vector3(radio * .17f, grueso * 1.5f, radio * .5f), grueso * .38f, carbon, carbon);
        }
        else if (tipo == 1)
        {
            AgregarRama(vertices, colores, indices, Vector3.down * .04f, Vector3.up * radio * Rango(.6f, .9f), radio * .35f, carbon, corte);
            for (int j = 0; j < 4; j++)
            {
                var fin = Quaternion.Euler(0, j * 91 + Rango(-15, 15), 0) * Vector3.right * radio * .8f;
                fin = Apoyo(centro + fin) - centro;
                AgregarRama(vertices, colores, indices, Vector3.up * radio * .2f, fin, radio * .12f, carbon, carbon);
            }
        }
        else
        {
            for (int j = 0; j < (tipo == 2 ? 5 : 3); j++)
            {
                var a = giro * new Vector3(Rango(-.65f, .1f), 0, Rango(-.55f, .55f)) * radio;
                var b = a + giro * new Vector3(Rango(.35f, .75f), 0, Rango(-.35f, .35f)) * radio;
                AgregarRama(vertices, colores, indices, Apoyo(centro + a) - centro, Apoyo(centro + b) - centro,
                    radio * Rango(.035f, .065f), Color.Lerp(carbon, corte, .2f), corte);
            }
        }
        var mesh = new Mesh { name = "Restos de madera quemada (Runtime)", hideFlags = HideFlags.DontSave };
        mesh.SetVertices(vertices); mesh.SetColors(colores); mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(tipo == 0 ? "Tronco caído carbonizado" : tipo == 1 ? "Tocón quemado con raíces" : "Ramas y astillas carbonizadas") { layer = raiz.layer };
        go.transform.SetParent(raiz.transform, false); go.transform.position = centro;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = true;
        mallas.Add(mesh); adornos.Add(new Adorno { objeto = go, centro = centro, radio = radio });
    }

    public static void ConstruirLechos(Mesh malla, Matrix4x4 mundoALocal, List<Vector3> calidos, List<Vector3> espectrales)
    {
        var vertices = new List<Vector3>();
        var colores = new List<Color>();
        var indices = new List<int>();
        var azar = new System.Random(1031);
        const float escalaLecho = .70f;
        Color carbon = new Color(.043f, .032f, .026f);
        Color corte = new Color(.087f, .057f, .039f);
        for (int i = 0; i < calidos.Count + espectrales.Count; i++)
        {
            bool espectral = i >= calidos.Count;
            Vector3 baseMundo = espectral ? espectrales[i - calidos.Count] : calidos[i];
            float angulo = (float)azar.NextDouble() * 360f;
            for (int j = 0; j < 3; j++)
            {
                var giro = Quaternion.Euler(0, angulo + j * 59f, 0);
                float largo = Mathf.Lerp(.26f, .56f, (float)azar.NextDouble());
                Vector3 a = baseMundo + giro * new Vector3(-largo, .035f, .11f * (j - 1)) * escalaLecho;
                Vector3 b = baseMundo + giro * new Vector3(largo * .8f, .08f, .13f * (j - 1)) * escalaLecho;
                AgregarRama(azar, vertices, colores, indices, mundoALocal.MultiplyPoint3x4(a),
                    mundoALocal.MultiplyPoint3x4(b), (espectral ? .069f : .052f) * escalaLecho, carbon, corte);
            }
        }
        malla.Clear();
        malla.SetVertices(vertices);
        malla.SetColors(colores);
        malla.SetTriangles(indices, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
    }

    void AgregarRama(List<Vector3> v, List<Color> c, List<int> t, Vector3 a, Vector3 b, float radio, Color carbon, Color corte)
        => AgregarRama(rng, v, c, t, a, b, radio, carbon, corte);

    static void AgregarRama(System.Random azar, List<Vector3> v, List<Color> c, List<int> t,
        Vector3 a, Vector3 b, float radio, Color carbon, Color corte)
    {
        float Rango(float min, float max) => Mathf.Lerp(min, max, (float)azar.NextDouble());
        const int lados = 7, anillos = 4;
        int inicio = v.Count;
        var eje = (b - a).normalized;
        var u = Vector3.Cross(eje, Mathf.Abs(eje.y) > .9f ? Vector3.forward : Vector3.up).normalized;
        var w = Vector3.Cross(eje, u);
        float fase = Rango(0, 6.28f);
        for (int anillo = 0; anillo < anillos; anillo++)
        for (int j = 0; j < lados; j++)
        {
            float f = anillo / (float)(anillos - 1), angulo = j * Mathf.PI * 2 / lados;
            float r = radio * Mathf.Lerp(1, .57f, f) * (1 + Mathf.Sin(j * 13.7f + fase) * .17f);
            var punto = Vector3.Lerp(a, b, f) + (u * Mathf.Cos(angulo) + w * Mathf.Sin(angulo)) * r;
            punto += eje * (anillo == anillos - 1 ? Rango(-radio * .4f, radio * .35f) : 0);
            v.Add(punto); c.Add(Color.Lerp(carbon * Rango(.72f, 1.12f), corte, anillo == anillos - 1 ? .27f : .06f));
            if (anillo == 0) continue;
            int actual = inicio + anillo * lados + j, siguiente = inicio + anillo * lados + (j + 1) % lados;
            Triangulo(t, actual - lados, siguiente, actual); Triangulo(t, actual - lados, siguiente - lados, siguiente);
        }
        int tapa = v.Count; v.Add(b); c.Add(corte);
        for (int j = 0; j < lados; j++) Triangulo(t, tapa, inicio + (anillos - 1) * lados + j, inicio + (anillos - 1) * lados + (j + 1) % lados);
    }

    public void RetirarSobreCamino(LineRenderer linea, float margen)
    {
        if (zona == null || zona.ID != 1 || linea == null) return;
        foreach (var adorno in adornos)
        {
            if (adorno.objeto == null || !adorno.objeto.activeSelf) continue;
            for (int i = 1; i < linea.positionCount; i++)
                if (DistanciaSegmento(adorno.centro, Punto(linea, i - 1), Punto(linea, i)) < adorno.radio + margen)
                { adorno.objeto.SetActive(false); break; }
        }
    }

    Vector3 Apoyo(Vector3 p) => decorador.TrySampleSurface(p, out var suelo, out _) ? suelo + Vector3.up * .025f : p;
    float Rango(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
    static float DistanciaXZ(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    static Vector3 Punto(LineRenderer l, int i) => l.useWorldSpace ? l.GetPosition(i) : l.transform.TransformPoint(l.GetPosition(i));
    static void Triangulo(List<int> t, int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
    static float DistanciaSegmento(Vector3 p, Vector3 a, Vector3 b)
    {
        var inicio = new Vector2(a.x, a.z); var eje = new Vector2(b.x - a.x, b.z - a.z);
        float f = eje.sqrMagnitude > .0001f ? Mathf.Clamp01(Vector2.Dot(new Vector2(p.x, p.z) - inicio, eje) / eje.sqrMagnitude) : 0;
        return Vector2.Distance(new Vector2(p.x, p.z), inicio + eje * f);
    }
    void Limpiar()
    {
        if (grieta.w > 0f) FijarGrieta(Vector4.zero);
        grieta = Vector4.zero;
        if (raiz != null) { raiz.SetActive(false); Liberar(raiz); }
        foreach (var mesh in mallas) Liberar(mesh);
        Liberar(material); adornos.Clear(); mallas.Clear();
    }
    static void Liberar(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    void OnDestroy() => Limpiar();
}
