using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Detalles exclusivamente visuales. Usa su propia semilla y respeta incluso las rutas ocultas.
[DisallowMultipleComponent]
public sealed partial class AdornosBosqueArdiente : MonoBehaviour
{
    struct Tramo { public Vector3 a, b; public float margen; }
    struct Adorno { public GameObject objeto; public Vector3 centro; public float radio; public Bounds? huella; }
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
            material.SetVector("_PieCorteza", new Vector4(region.yMin, 1f / region.height, 0, 0));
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
            // Extender la sombra ya incluida en el árbol a ambos lados del corte del tronco.
            var sombra = arbol.GetComponentInChildren<Canvas>();
            if (sombra != null)
            {
                var t = sombra.transform;
                t.localScale = Vector3.Scale(t.localScale, new Vector3(1.13f, 1f, 1.48f));
            }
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
        if (sueloHorizonte != null)
        {
            silueta.enabled = ApoyarSiluetaEnSuelo(silueta, sueloHorizonte, .065f);
            return;
        }
        silueta.transform.position += Vector3.up * (pie - silueta.bounds.min.y);
    }

    // Mide el pie visible del tronco y sus dos costados sobre el Quad ya escalado y girado.
    internal static bool ApoyarSiluetaEnSuelo(MeshRenderer silueta, MapDecorator suelo, float hundimiento)
    {
        if (silueta == null || suelo == null || !silueta.TryGetComponent(out MeshFilter filtro) || filtro.sharedMesh == null)
            return false;
        var limites = filtro.sharedMesh.bounds;
        var t = silueta.transform;
        Vector3 pie = t.TransformPoint(new Vector3(limites.center.x, limites.min.y + limites.size.y * .035f, limites.center.z));
        if (!suelo.TrySampleTerrainMesh(pie, out var centro)) return false;
        float ajuste = centro.y - pie.y;
        Vector3 costado = t.TransformVector(new Vector3(limites.size.x * .20f, 0f, 0f));
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector3 punto = pie + costado * lado;
            if (suelo.TrySampleTerrainMesh(punto, out var apoyo))
                ajuste = Mathf.Min(ajuste, apoyo.y - punto.y);
        }
        t.position += Vector3.up * (ajuste - hundimiento);
        return true;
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
        CrearSendaSalida();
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
        // El lindero ocupa el extremo noroeste. Las rutas se reservan incluso si siguen ocultas.
        int grupos = GraphicsQuality.PickInt(18, 29, 40);
        for (int i = 0; i < grupos; i++)
        {
            if (zona == null || zona.ID != 1) yield break;
            float radio = i < 10 ? Rango(1.48f, 2.28f) : Rango(.58f, 1.17f);
            for (int intento = 0; intento < 16; intento++)
            {
                var punto = new Vector3(terreno.min.x + Rango(radio, terreno.size.x * .32f),
                    terreno.center.y, terreno.max.z - Rango(radio, terreno.size.z * .42f));
                if (grieta.w > 0 && Mathf.Abs(punto.x-grieta.x) < grieta.z+radio
                    && Mathf.Abs(punto.z-grieta.y) < 2.4f+radio) continue;
                if (!LugarLibre(punto, radio, out var centro)) continue;
                CrearDetalle(centro, radio, 5);
                break;
            }
            if (i % 3 == 2) yield return null;
        }

        yield return PlantarLindero();
        yield return PlantarTroncosAncestrales();
        PintarContacto();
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
            bool ilustrada = FijarGrieta(grieta);
            foreach (Transform objeto in decorador.transform)
            {
                if (!objeto.name.StartsWith("BosqueArdiente - Arbol", System.StringComparison.Ordinal)) continue;
                var p = objeto.position - centro;
                if (Mathf.Abs(p.x) < semilargo && Mathf.Abs(p.z) < 1f)
                    objeto.gameObject.SetActive(false);
            }

            if (ilustrada) return;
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

    bool FijarGrieta(Vector4 valor)
    {
        var suelo = zona != null && zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
        if (suelo == null || !suelo.HasProperty(IdGrietaBosque)) return false;
        suelo.SetVector(IdGrietaBosque, valor);
        if (!suelo.HasProperty("_FisuraBosque")) return false;
        var textura = valor.w > 0 ? Resources.Load<Texture2D>("BosqueArdienteFisura") : null;
        suelo.SetTexture("_FisuraBosque", textura);
        suelo.SetFloat("_UsarFisura", textura != null ? 1f : 0f);
        return textura != null;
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
        if (ValleSalidaBosque.Despejar(zona.SalidaBosque,p)) return false;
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

    // Las rocas comparten una malla por grupo para poder retirarlas al revelar un sendero.
    void CrearLindero(List<Vector3> v, List<Color> c, List<int> t, Vector3 centro,
        float radio, Quaternion giro)
    {
        var carbon = new Color(.017f,.014f,.014f);
        var piedra = new Color(.024f,.028f,.034f);
        var polvo = new Color(.051f,.050f,.046f);
        Vector3 Base(Vector3 p) => Apoyo(centro+p) - centro - Vector3.up*.04f;
        void Cara(Vector3 a, Vector3 b, Vector3 d, Color color)
        {
            int inicio = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            c.Add(color*.66f); c.Add(color); c.Add(color);
            Triangulo(t,inicio,inicio+1,inicio+2);
        }
        for (int j = 0; j < 8; j++)
        {
            float ancho = radio * (j == 0 ? .42f : Rango(.07f,.23f));
            var offset = j == 0 ? Vector3.zero : giro * new Vector3(Rango(-.57f,.57f),0,Rango(-.35f,.35f))*radio;
            var pie = Base(offset);
            float alto = ancho * Rango(.64f,1.54f);
            var cima = pie + Vector3.up*alto + giro*Vector3.right*ancho*.24f;
            var borde = new Vector3[6];
            var cresta = new Vector3[6];
            for(int k=0;k<6;k++)
            {
                float angulo = k*Mathf.PI/3;
                var eje = giro * new Vector3(Mathf.Cos(angulo),0,Mathf.Sin(angulo)*.64f)*ancho*Rango(.78f,1.07f);
                borde[k] = Base(offset+eje)-Vector3.up*ancho*.17f;
                cresta[k] = cima + eje*Rango(.36f,.7f) - Vector3.up*alto*Rango(.07f,.44f);
            }
            for(int k=0;k<6;k++)
            {
                int n=(k+1)%6;
                var tono = Color.Lerp(carbon,piedra,Rango(.26f,.96f));
                Cara(borde[k],cresta[k],cresta[n],tono);
                Cara(borde[k],cresta[n],borde[n],tono*.73f);
                Cara(cresta[k],cima,cresta[n],Color.Lerp(piedra,polvo,Rango(.12f,.69f)));
            }
        }
    }

    // Una malla plana por atlas. Retirar un árbol solo cambia los índices de su atlas.
    sealed class Arboleda
    {
        public bool baja;
        public int inicioFlores = int.MaxValue;
        public Mesh malla;
        public Material material;
        public readonly List<Vector3> pies = new List<Vector3>();
        public readonly List<int> indices = new List<int>();

        public void Actualizar()
        {
            indices.Clear();
            for (int i = 0; i < pies.Count; i++)
            {
                if (float.IsNaN(pies[i].x)) continue;
                int k = i*4;
                Triangulo(indices,k,k+2,k+1);
                Triangulo(indices,k,k+3,k+2);
            }
            malla.SetTriangles(indices,0);
        }
    }
    readonly List<Arboleda> arboledas = new List<Arboleda>();
    static readonly Rect[] LinderoUV = {
        new Rect(.05f,.533f,.39f,.457f), new Rect(.50f,.534f,.412f,.428f),
        new Rect(.071f,.025f,.36f,.468f), new Rect(.503f,.025f,.456f,.465f)
    };

    static readonly Rect[] RoblesUV = {
        new Rect(.003f,.585f,.498f,.338f), new Rect(.54f,.59f,.45f,.37f),
        new Rect(.006f,.054f,.488f,.365f), new Rect(.535f,.048f,.444f,.404f)
    };

    IEnumerator PlantarLindero()
    {
        var shader = Resources.Load<Shader>(GraphicsQuality.Current.level <= GraphicsQuality.Medium
            ? "BosqueArdienteArbolesLigero" : "BosqueArdienteArboles");
        if (shader == null || !shader.isSupported) yield break;
        var plantados = new List<Vector3>();
        var hojas = Resources.Load<Texture2D>("BosqueArdienteRobles");
        var robles = new Arboleda();
        var copas = new List<Vector3>();
        var hojasUV = new List<Vector2>();
        int intentos = GraphicsQuality.PickInt(390,700,1070);
        for (int atlas=0; atlas<2; atlas++)
        {
            bool nuevo = atlas == 1;
            var textura = Resources.Load<Texture2D>(nuevo ? "BosqueArdienteLindero" : "BosqueArdienteArbolesCarbonizados");
            if (textura == null) continue;
            var grupo = new Arboleda();
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int i=0; i<intentos; i++)
            {
                if (i%80 == 79) yield return null;
                if (zona == null || zona.ID != 1) yield break;
                var p = new Vector3(terreno.min.x + Rango(-terreno.size.x*.103f, terreno.size.x*.523f), terreno.center.y,
                    terreno.max.z - Rango(-.55f, terreno.size.z*.47f));
                float densidad = Mathf.PerlinNoise(p.x*.23f,p.z*.23f);
                if (p.x > terreno.min.x+terreno.size.x*.32f && p.z < terreno.max.z-terreno.size.z*.30f) continue;
                if (densidad < .32f || (densidad < .44f && Rango(0,1)<.65f)) continue;
                if (!FueraDeRuta(p,.51f)) continue;
                bool libre=true;
                foreach(var pie in plantados)
                    if (DistanciaXZ(pie,p)<.57f) { libre=false; break; }
                if (!libre) continue;
                foreach(var adorno in adornos)
                    if (DistanciaXZ(adorno.centro,p)<adorno.radio*.64f) { libre=false; break; }
                if (!libre || !decorador.TrySampleTerrainMesh(p,out var suelo)) continue;
                int variante=rng.Next(4);
                // La tercera celda del segundo atlas contiene la conífera descartada.
                if (nuevo && variante==2) variante=(int)(MuestraPorPosicion(p)%2u)*3;
                Rect r = nuevo ? LinderoUV[variante] : RegionesSprites[variante];
                float h = Rango(1.03f,2.15f) * Mathf.Lerp(.84f,1.29f,densidad);
                if (!nuevo && variante==2) h=Rango(.43f,.78f);
                h *= .82f;
                float ancho = h*r.width/r.height * Rango(.72f,.99f);
                bool espejo=rng.Next(2)==1;
                // La vegetación se conserva al suroeste, en manchas que se interrumpen hacia el fuego.
                float x=(p.x-terreno.min.x)/terreno.size.x;
                float z=(p.z-terreno.min.z)/terreno.size.z;
                float humedad=.82f - 2.15f*x - 1.45f*(z-.61f) + (densidad-.5f)*.84f;
                uint muestra=MuestraPorPosicion(p);
                bool vivo=hojas!=null && (muestra%1000u)*.001f < Mathf.Clamp01(humedad);
                float ancla = nuevo && variante==1 ? .69f : .5f;
                if (vivo)
                {
                    variante = humedad < .22f ? 3 : (int)((muestra/1000u)%4u);
                    r=RoblesUV[variante];
                    ancla=variante==0 ? .42f : variante==1 ? .43f : variante==2 ? .46f : .44f;
                    h=Mathf.Clamp(h*.91f,.78f,1.66f);
                    ancho=h*r.width/r.height*.89f;
                }
                var puntos=vivo ? copas : v;
                var coords=vivo ? hojasUV : uv;
                if (espejo) ancla=1-ancla;
                var origen = raiz.transform.InverseTransformPoint(suelo)-Vector3.up*(.035f+h*.046f);
                var izq=origen-Vector3.right*ancho*ancla;
                var der=izq+Vector3.right*ancho;
                var copa = new Vector3(Rango(-.085f,.085f),1,0)*h;
                puntos.Add(izq); puntos.Add(der); puntos.Add(der+copa); puntos.Add(izq+copa);
                float u=espejo?r.xMax:r.xMin, w=espejo?r.xMin:r.xMax;
                coords.Add(new Vector2(u,r.yMin)); coords.Add(new Vector2(w,r.yMin));
                coords.Add(new Vector2(w,r.yMax)); coords.Add(new Vector2(u,r.yMax));
                (vivo ? robles : grupo).pies.Add(suelo);
                plantados.Add(suelo);
            }
            CrearLote(atlas, grupo, textura, v, uv);
        }
        if (hojas) PlantarSalida(robles,copas,hojasUV);
        CrearLote(2, robles, hojas, copas, hojasUV);

        // Un lote de matas bajas. La ceniza sustituye a las hojas a medida que avanza el incendio.
        var hierba=Resources.Load<Texture2D>("BosqueArdienteMatas");
        if (hierba != null)
        {
            var matas = new Arboleda { baja=true };
            var vertices = new List<Vector3>();
            var tex = new List<Vector2>();
            int manchas=GraphicsQuality.PickInt(135,260,385);
            for (int i=0;i<manchas;i++)
            {
                if (i%36==35) yield return null;
                if (zona == null || zona.ID != 1) yield break;
                float x=Rango(-.095f,.52f), z=Rango(.31f,1.01f);
                var centro=new Vector3(terreno.min.x+x*terreno.size.x,terreno.center.y,terreno.min.z+z*terreno.size.z);
                float vitalidad=1.08f-x*2.2f-z*.56f;
                int cantidad=rng.Next(2,6);
                for(int j=0;j<cantidad;j++)
                {
                    var p=centro+new Vector3(Rango(-1,1),0,Rango(-.46f,.46f));
                    if(!FueraDeRuta(p,.24f) || !decorador.TrySampleTerrainMesh(p,out var suelo)) continue;
                    bool verde=Rango(0,1)<vitalidad;
                    bool espejo=rng.Next(2)==0;
                    float u=rng.Next(2)*.5f;
                    float v=verde ? .61f : .18f;
                    float ancho=Rango(.36f,1.16f);
                    float alto=ancho*Rango(.31f,.48f);
                    var pie=raiz.transform.InverseTransformPoint(suelo)-Vector3.up*alto*.075f;
                    var izq=pie-Vector3.right*ancho*.5f;
                    var der=pie+Vector3.right*ancho*.5f;
                    var punta=new Vector3(.13f,.93f,.32f)*alto;
                    vertices.Add(izq); vertices.Add(der); vertices.Add(der+punta); vertices.Add(izq+punta);
                    float l=u+(espejo?.485f:.005f), r=u+(espejo?.005f:.485f);
                    tex.Add(new Vector2(l,v)); tex.Add(new Vector2(r,v));
                    tex.Add(new Vector2(r,v+.223f)); tex.Add(new Vector2(l,v+.223f));
                    matas.pies.Add(suelo);
                }
            }
            PlantarSalida(matas,vertices,tex);
            CrearLote(3,matas,hierba,vertices,tex);
        }

        bool FueraDeRuta(Vector3 p,float margen)
        {
            if (grieta.w>0 && Mathf.Abs(p.x-grieta.x)<grieta.z+.65f && Mathf.Abs(p.z-grieta.y)<2.6f) return false;
            foreach(var nodo in nodos)
                if (DistanciaXZ(nodo,p) < Mathf.Max(1.7f,paso*.34f)) return false;
            foreach(var tramo in caminos)
                if (DistanciaSegmento(p,tramo.a,tramo.b)<tramo.margen+margen) return false;
            return true;
        }

        void CrearLote(int atlas, Arboleda grupo, Texture2D textura, List<Vector3> v, List<Vector2> uv)
        {
            if (v.Count==0) return;
            var go = new GameObject(grupo.baja ? "Matas del bosque" : "Arboleda 2D " + atlas) { layer=raiz.layer };
            go.transform.SetParent(raiz.transform,false);
            grupo.malla = new Mesh { name=go.name, hideFlags=HideFlags.DontSave };
            grupo.malla.SetVertices(v);
            grupo.malla.SetUVs(0,uv);
            if (atlas >= 2 && zona.SalidaBosque.z > 0)
            {
                var viento = new List<Vector3>(v.Count);
                for (int i=0; i<grupo.pies.Count; i++)
                {
                    var pie = grupo.pies[i];
                    float fuerza = Mathf.InverseLerp(2,8,pie.x-zona.SalidaBosque.x);
                    bool flor = i >= grupo.inicioFlores;
                    var punta = new Vector3(fuerza,fuerza*(grupo.baja ? .043f : .021f),flor ? 1 : 0);
                    var baseTallo = flor ? punta : new Vector3(fuerza,0,0);
                    viento.Add(baseTallo); viento.Add(baseTallo); viento.Add(punta); viento.Add(punta);
                }
                grupo.malla.SetUVs(1,viento);
            }
            grupo.Actualizar();
            grupo.malla.RecalculateNormals();
            grupo.material = new Material(shader) { mainTexture=textura, hideFlags=HideFlags.DontSave };
            if (atlas >= 2 && zona.SalidaBosque.z > 0) grupo.material.SetFloat("_VegetacionViva",1);
            go.AddComponent<MeshFilter>().sharedMesh=grupo.malla;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=grupo.material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            mallas.Add(grupo.malla);
            arboledas.Add(grupo);
        }
    }

    void CrearDetalle(Vector3 centro, float radio, int tipo)
    {
        var vertices = new List<Vector3>(); var colores = new List<Color>(); var indices = new List<int>();
        var giro = Quaternion.Euler(0, Rango(0, 360), 0);
        Color carbon = new Color(.012f, .010f, .010f), corte = new Color(.045f, .027f, .018f);
        if (tipo >= 5) CrearLindero(vertices, colores, indices, centro, radio*.65f, giro);
        else if (tipo == 0)
        {
            Vector3 a = Apoyo(centro + giro * Vector3.left * radio * .74f) - centro;
            Vector3 b = Apoyo(centro + giro * Vector3.right * radio * .74f) - centro;
            float grueso = radio * .135f;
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
        var go = new GameObject(tipo >= 5 ? "Lindero de pizarra" : tipo == 0 ? "Tronco caído carbonizado" : tipo == 1 ? "Tocón quemado con raíces" : "Ramas y astillas carbonizadas") { layer = raiz.layer };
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
        if (linea.positionCount < 2) return;
        // Evitar el recorrido completo de la polilínea para cada planta distante.
        var inicio=Punto(linea,0);
        var min=inicio;
        var max=inicio;
        for (int j=1;j<linea.positionCount;j++)
        {
            var punto=Punto(linea,j);
            min=Vector3.Min(min,punto);
            max=Vector3.Max(max,punto);
        }
        foreach (var grupo in arboledas)
        {
            float radio=margen+(grupo.baja ? .24f : .51f);
            bool cambio = false;
            for (int k=0;k<grupo.pies.Count;k++)
            {
                var pie = grupo.pies[k];
                if (float.IsNaN(pie.x) || pie.x < min.x-radio || pie.x > max.x+radio
                    || pie.z < min.z-radio || pie.z > max.z+radio) continue;
                for (int j=1;j<linea.positionCount;j++)
                {
                    if (DistanciaSegmento(pie,Punto(linea,j-1),Punto(linea,j)) >= radio) continue;
                    grupo.pies[k] = new Vector3(float.NaN,0,0);
                    cambio = contactoPendiente = true;
                    break;
                }
            }
            if (cambio) grupo.Actualizar();
        }
        foreach (var adorno in adornos)
        {
            if (adorno.objeto == null || !adorno.objeto.activeSelf) continue;
            for (int i = 1; i < linea.positionCount; i++)
                if (DistanciaSegmento(adorno.centro, Punto(linea, i - 1), Punto(linea, i)) < adorno.radio + margen)
                { adorno.objeto.SetActive(false); contactoPendiente = true; break; }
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
    Texture2D contacto;
    bool contactoPendiente;
    static readonly int IdContacto = Shader.PropertyToID("_ContactoBosque");
    static readonly int IdArea = Shader.PropertyToID("_AreaContactoBosque");

    void LateUpdate()
    {
        if (contactoPendiente) PintarContacto();
    }

    // Una máscara compartida de oclusión. Solo cambia al construir o despejar rutas.
    void PintarContacto()
    {
        contactoPendiente = false;
        var suelo = zona != null && zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
        if (suelo == null || !suelo.HasProperty(IdContacto)) return;
        const int ancho = 512, alto = 256;
        if (contacto == null)
            contacto = new Texture2D(ancho, alto, TextureFormat.R8, false, true)
                { name = "Contacto de restos y lajas", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        float sx = ancho / (terreno.size.x*1.15f), sz = alto / (terreno.size.z*1.10f);
        var datos = contacto.GetRawTextureData<byte>();
        for (int k = 0; k < datos.Length; k++) datos[k] = 0;
        foreach (var grupo in arboledas)
            for (int i = 0; i < grupo.pies.Count && i < grupo.inicioFlores; i++)
                if (!float.IsNaN(grupo.pies[i].x))
                {
                    var pie = grupo.pies[i];
                    if (grupo.baja) { Sombra(pie,.35f,.18f,116); continue; }
                    Sombra(pie,.59f,.34f);
                    Sombra(pie + new Vector3(-.24f,0,-.14f),.64f,.34f,120);
                    Sombra(pie + new Vector3(-.54f,0,-.29f),.59f,.31f,71);
                }
        foreach (var adorno in adornos)
        {
            if (adorno.objeto == null || !adorno.objeto.activeSelf) continue;
            // Los troncos altos apoyan sobre las raíces. La copa sólo interviene en la reserva de paso.
            var limites = adorno.huella ?? adorno.objeto.GetComponent<MeshRenderer>().bounds;
            Sombra(limites.center,limites.extents.x+.18f,limites.extents.z+.14f);
        }
        void Sombra(Vector3 punto,float radioX,float radioZ,float fuerza=225)
        {
            float cx = (punto.x - terreno.min.x + terreno.size.x*.125f)*sx;
            float cz = (punto.z - terreno.min.z + terreno.size.z*.05f)*sz;
            float rx = radioX*sx, rz = radioZ*sz;
            for (int y = Mathf.Max(0,(int)(cz-rz)); y < alto && y < cz+rz; y++)
            for (int x = Mathf.Max(0,(int)(cx-rx)); x < ancho && x < cx+rx; x++)
            {
                float dx = (x+.5f-cx)/rx, dz = (y+.5f-cz)/rz;
                float intensidad = Mathf.Clamp01(1 - dx*dx - dz*dz);
                int pos = y*ancho+x;
                datos[pos] = (byte)Mathf.Max(datos[pos], fuerza*intensidad*intensidad);
            }
        }
        contacto.Apply(false, false);
        VincularContacto(suelo);
        if (zona.TexturaTerrenoExtension != null) VincularContacto(zona.TexturaTerrenoExtension.sharedMaterial);
    }

    void VincularContacto(Material suelo)
    {
        if (suelo == null || !suelo.HasProperty(IdContacto)) return;
        suelo.SetTexture(IdContacto, contacto);
        suelo.SetVector(IdArea, new Vector4(terreno.min.x, terreno.min.z, 1/terreno.size.x, 1/terreno.size.z));
    }

    void Limpiar()
    {
        contactoPendiente = false;
        if (contacto != null)
        {
            var suelo = zona != null && zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
            if (suelo != null && suelo.HasProperty(IdContacto) && suelo.GetTexture(IdContacto) == contacto)
            {
                suelo.SetTexture(IdContacto, null);
                suelo.SetVector(IdArea, Vector4.zero);
            }
            var extra = zona != null && zona.TexturaTerrenoExtension != null ? zona.TexturaTerrenoExtension.sharedMaterial : null;
            if (extra != null && extra.HasProperty(IdContacto) && extra.GetTexture(IdContacto) == contacto)
            {
                extra.SetTexture(IdContacto, null);
                extra.SetVector(IdArea, Vector4.zero);
            }
            Liberar(contacto);
            contacto = null;
        }
        foreach (var grupo in arboledas) Liberar(grupo.material);
        arboledas.Clear();
        if (grieta.w > 0f) FijarGrieta(Vector4.zero);
        grieta = Vector4.zero;
        if (raiz != null) { raiz.SetActive(false); Liberar(raiz); }
        foreach (var mesh in mallas) Liberar(mesh);
        Liberar(gravaSalida);
        gravaSalida = null;
        Liberar(cortezaAncestral);
        Liberar(material); adornos.Clear(); mallas.Clear();
    }
    static void Liberar(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    void OnDestroy() => Limpiar();
}
