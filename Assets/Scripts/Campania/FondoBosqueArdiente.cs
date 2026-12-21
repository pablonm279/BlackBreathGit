using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Fondo cubierto por humo de incendio.
[DisallowMultipleComponent]
public sealed class FondoBosqueArdiente : MonoBehaviour
{
    readonly List<Mesh> mallas = new List<Mesh>();
    readonly List<Material> materiales = new List<Material>();
    readonly Dictionary<Light, (float alcance, float intensidad, Vector3 posicion)> lucesDelBorde =
        new Dictionary<Light, (float, float, Vector3)>();
    const float AlturaLuzBorde = .3f, MargenLuzBorde = 4f, RetrocesoMinimoLuz = 1.1f, RetrocesoMaximoLuz = 2.1f,
        RefuerzoAlcance = 1.6f, RefuerzoIntensidad = 1.14f, VelocidadParpadeo = .5f, AmplitudParpadeo = .06f;
    // Cuanto se corren la pared de humo y las luces mas alla del borde del terreno jugable.
    const float AvanceFondo = 4f, CorrimientoCopia = 17.3f;
    MeshRenderer terreno, extension;
    Bounds limitesTerreno;
    static readonly int IdPerfilCorteBosque = Shader.PropertyToID("_PerfilCorteBosque");
    ParticleSystemRenderer humoProvisional;
    static readonly int IdLimiteHumoZ = Shader.PropertyToID("_LimiteHumoZ");
    bool humoProvisionalVisible, humoProvisionalEmitia, humoProvisionalSilenciado;

    internal static float PosicionParedHumoZ(Bounds terreno) => terreno.max.z + AvanceFondo - .6f;

    const float FinCrestasIzquierdas = .29f;
    const float InicioTransicionHumo = .10f;
    const float RetrocesoHumoIzquierdo = 10f;

    static float RetrocesoIzquierdo(float x)
        => Mathf.SmoothStep(RetrocesoHumoIzquierdo, 0f, Mathf.InverseLerp(InicioTransicionHumo, FinCrestasIzquierdas, x));

    internal static float ElevacionCrestasIzquierdas(Bounds terreno, Vector3 punto)
    {
        if (terreno.size.x <= 0f) return 0f;
        float x = (punto.x - terreno.min.x) / terreno.size.x;
        float z = punto.z - terreno.max.z;
        if (x <= -.27f || x >= FinCrestasIzquierdas || z <= 0f || z >= AvanceFondo + RetrocesoHumoIzquierdo) return 0f;

        float borde = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.27f, -.16f, x))
            * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.21f, FinCrestasIzquierdas, x));
        float ondulacion = Mathf.PerlinNoise(punto.x * .17f, 12.81f);
        float primera = Cresta(z, 1.7f + .6f * ondulacion, 2.7f);
        float segunda = Cresta(z, 2.4f + RetrocesoIzquierdo(x) * .72f + ondulacion, 3.25f);
        float frente = Mathf.Lerp(.45f, 1.6f, Mathf.PerlinNoise(punto.x * .19f, 37.61f));
        float fondo = Mathf.Lerp(.65f, 3.3f, Mathf.PerlinNoise(punto.x * .23f, 29.43f));
        return borde * (primera * frente + segunda * fondo)
            * Mathf.SmoothStep(0f, 1f, z / 1.25f);
    }

    static float Cresta(float profundidad, float centro, float ancho)
        => Mathf.SmoothStep(1f, 0f, Mathf.Abs(profundidad - centro) / ancho);

    public static FondoBosqueArdiente Preparar(AtributosZona zona, Transform padre)
    {
        if (zona == null || zona.ID != 1 || zona.TexturaTerreno == null) return null;
        var humo = Resources.Load<Shader>("BosqueArdienteFondo");
        if (humo == null) return null;
        var fondo = padre.GetComponentInChildren<FondoBosqueArdiente>(true);
        if (fondo == null)
        {
            var go = new GameObject("Muro de humo e incendio del bosque (Runtime)") { layer = zona.TexturaTerreno.gameObject.layer };
            go.transform.SetParent(padre, true);
            fondo = go.AddComponent<FondoBosqueArdiente>();
        }
        fondo.Construir(zona, humo);
        return fondo;
    }

    void Construir(AtributosZona zona, Shader shaderHumo)
    {
        Limpiar();
        if (humoProvisional == null)
        {
            foreach (var renderer in zona.bosqueardienteContenedorGameObjects.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (renderer.name == "NieblaFondo")
                {
                    humoProvisional = renderer; humoProvisionalVisible = renderer.enabled;
                    foreach (var luz in renderer.GetComponentsInChildren<Light>(true))
                        if (luz.type == LightType.Point && luz.name == "LlamaLuz")
                            lucesDelBorde[luz] = (luz.range, luz.intensity, luz.transform.localPosition);
                    break;
                }
        }
        if (humoProvisional != null)
        {
            humoProvisional.enabled = false;
            // Oculto el humo, tampoco hace falta seguir simulandolo (sus luces hijas no cambian).
            if (humoProvisional.TryGetComponent(out ParticleSystem sistemaHumo))
            {
                if (!humoProvisionalSilenciado) humoProvisionalEmitia = sistemaHumo.emission.enabled;
                humoProvisionalSilenciado = true;
                var emision = sistemaHumo.emission; emision.enabled = false;
                sistemaHumo.Clear(false);
            }
        }
        terreno = zona.TexturaTerreno;
        extension = zona.TexturaTerrenoExtension;
        var bounds = terreno.bounds;
        limitesTerreno = bounds;
        // Altura real del suelo junto a la pared: el relieve cambia en cada mapa y el brillo se mide desde ahi.
        float alturaSuelo = bounds.min.y + 1.4f;
        var decorador = zona.GetComponent<MapDecorator>();
        if (decorador != null)
        {
            float suma = 0; int muestras = 0;
            for (int k = 0; k < 7; k++)
            {
                var punto = new Vector3(Mathf.Lerp(bounds.min.x + 6f, bounds.max.x - 6f, k / 6f), bounds.center.y,
                    bounds.max.z + AvanceFondo - 2.5f);
                if (decorador.TrySampleSurface(punto, out var suelo, out _)) { suma += suelo.y; muestras++; }
            }
            if (muestras > 0) alturaSuelo = suma / muestras;
        }
        RepartirLucesDelBorde(decorador, bounds, alturaSuelo);
        transform.position = new Vector3(bounds.center.x, bounds.min.y, PosicionParedHumoZ(bounds));
        var material = new Material(shaderHumo) { name = "Pared de humo negro a contraluz", hideFlags = HideFlags.DontSave };
        material.SetFloat("_Deriva", AmbienteBosqueArdiente.Viento.x);
        material.SetFloat("_BaseY", alturaSuelo - .2f);
        material.SetVector("_SalidaBosque", zona.SalidaBosque);
        // Flipbook "Cloud01" de Unity Technologies (CC0): masas de humo sobre la pared.
        // En calidad Baja la pared queda sin las masas: son lo mas caro de su shader.
        var nube = GraphicsQuality.Current.IsLow ? null : Resources.Load<Texture2D>("BosqueArdienteFlipbookNube");
        if (nube != null)
        {
            material.SetTexture("_Nube", nube);
            material.SetFloat("_UsarNube", 1);
        }
        var horizonte=Resources.Load<Texture2D>("BosqueArdienteHorizonte");
        if(horizonte!=null)
        {
            material.SetTexture("_Horizonte",horizonte);
            material.SetTexture("_Copas",Resources.Load<Texture2D>("BosqueArdienteArbolesCarbonizados"));
            material.SetFloat("_Panorama",1f);
        }
        materiales.Add(material);

        float semiancho = Mathf.Max(bounds.size.x * 3f, 180f);
        const float pie = -16f, techo = 160f;
        var mesh = new Mesh { name = "Pared de humo negro", hideFlags = HideFlags.DontSave };
        // La pared y el corte del suelo siguen el mismo perfil. El centro conserva la posición del incendio.
        const int segmentosIzquierda = 24;
        var vertices = new Vector3[(segmentosIzquierda + 3) * 2];
        var triangulos = new int[(segmentosIzquierda + 2) * 6];
        for (int i = 0; i <= segmentosIzquierda + 2; i++)
        {
            float xNormalizado = Mathf.Lerp(InicioTransicionHumo, FinCrestasIzquierdas, (i - 1f) / segmentosIzquierda);
            float x = (xNormalizado - .5f) * bounds.size.x;
            if (i == 0) x = -semiancho;
            if (i == segmentosIzquierda + 2) x = semiancho;
            float z = RetrocesoIzquierdo(xNormalizado);
            int v = i * 2;
            vertices[v] = new Vector3(x, pie, z);
            vertices[v + 1] = new Vector3(x, techo, z);
            if (i == 0) continue;
            int t = (i - 1) * 6;
            triangulos[t] = v - 2; triangulos[t + 1] = v - 1; triangulos[t + 2] = v;
            triangulos[t + 3] = v; triangulos[t + 4] = v - 1; triangulos[t + 5] = v + 1;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangulos;
        mesh.RecalculateBounds();
        mallas.Add(mesh);

        var go = new GameObject("Pared de humo negro") { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rendererPared = go.AddComponent<MeshRenderer>();
        rendererPared.sharedMaterial = material;
        rendererPared.shadowCastingMode = ShadowCastingMode.Off;
        rendererPared.receiveShadows = false;
        AplicarLimiteFondo(isActiveAndEnabled);
    }

    // Reparte las luces a lo largo de todo el borde, por detras de los ultimos arboles. La altura se
    // mide en cada mapa porque el relieve cambia y a ras del suelo algunas dejaban de iluminar.
    void RepartirLucesDelBorde(MapDecorator decorador, Bounds bounds, float alturaSuelo)
    {
        var luces = new List<Transform>();
        foreach (var entrada in lucesDelBorde)
        {
            if (entrada.Key == null) continue;
            entrada.Key.transform.localPosition = entrada.Value.posicion;
            luces.Add(entrada.Key.transform);
        }
        luces.Sort((a, b) => a.position.x.CompareTo(b.position.x));

        float Altura(float x, float z) => decorador != null
            && decorador.TrySampleSurface(new Vector3(x, alturaSuelo, z), out var suelo, out _) ? suelo.y : alturaSuelo;

        for (int i = 0; i < luces.Count; i++)
        {
            // Desorden fijo para que no se lea como una fila de faroles.
            float x = Mathf.Lerp(bounds.min.x + MargenLuzBorde, bounds.max.x - MargenLuzBorde, (i + .5f) / luces.Count)
                + (Mathf.Repeat(i * .618f, 1f) - .5f) * 1.4f;
            float z = bounds.max.z + AvanceFondo
                + Mathf.Lerp(RetrocesoMinimoLuz, RetrocesoMaximoLuz, Mathf.Repeat(i * .755f, 1f));
            float y = Mathf.Max(Altura(x, z), Altura(x, bounds.max.z + AvanceFondo - 1f)) + AlturaLuzBorde;
            luces[i].position = new Vector3(x, y, z);
        }
    }

    // Rellena el terreno que gana la pared al retroceder. Va despues de decorar la zona.
    public static void ProlongarBosque(AtributosZona zona)
    {
        if (zona == null || zona.ID != 1 || zona.bosqueardienteContenedorGameObjects == null) return;
        var fondo = zona.bosqueardienteContenedorGameObjects.GetComponentInChildren<FondoBosqueArdiente>(true);
        if (fondo != null) fondo.CopiarFranjaDeBosque(zona);
    }

    // Copia solo lo visible (sin scripts ni colisiones) de la ultima franja de arboles, suelo y piedras,
    // corrida hacia atras y de costado para que no se lea repetida.
    void CopiarFranjaDeBosque(AtributosZona zona)
    {
        const string nombre = "Bosque prolongado hacia el horizonte (Runtime)";
        var anterior = transform.Find(nombre);
        if (anterior != null) { anterior.gameObject.SetActive(false); Liberar(anterior.gameObject); }
        var decorador = zona.GetComponent<MapDecorator>();
        if (decorador == null || zona.TexturaTerreno == null) return;
        var bounds = zona.TexturaTerreno.bounds;

        var originales = new List<MeshRenderer>();
        float borde = float.NegativeInfinity;
        foreach (Transform hijo in decorador.transform)
        {
            if (!hijo.gameObject.activeInHierarchy || !hijo.name.EndsWith("(Clone)")
                || hijo.GetComponentInChildren<Nodo>(true) != null
                || hijo.GetComponentInChildren<ParticleSystem>(true) != null) continue;
            foreach (var renderer in hijo.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled) continue;
                originales.Add(renderer);
                if (renderer.bounds.center.z <= bounds.max.z) borde = Mathf.Max(borde, renderer.bounds.center.z);
            }
        }

        var franja = new GameObject(nombre) { layer = gameObject.layer };
        franja.transform.SetParent(transform, false);
        foreach (var original in originales)
        {
            var centro = original.bounds.center;
            if (centro.z <= borde - AvanceFondo || centro.z > borde
                || !original.TryGetComponent(out MeshFilter filtro) || filtro.sharedMesh == null) continue;
            var destino = centro + Vector3.forward * AvanceFondo;
            destino.x = bounds.min.x + Mathf.Repeat(centro.x - bounds.min.x + CorrimientoCopia, bounds.size.x);
            if (destino.z >= transform.position.z - .12f
                || !decorador.TrySampleTerrainMesh(centro, out var sueloOrigen)
                || !decorador.TrySampleTerrainMesh(destino, out var sueloDestino)) continue;
            destino.y += sueloDestino.y - sueloOrigen.y;
            var copia = CopiarVisual(original, filtro.sharedMesh, destino - centro, franja.transform);
            if (EsArbol(original)) copia.enabled = AdornosBosqueArdiente.ApoyarSiluetaEnSuelo(copia, decorador, .065f);
        }
        PoblarUnionConElHumo(zona, decorador, originales, franja.transform);
    }

    static bool EsArbol(MeshRenderer renderer) => renderer.sharedMaterial != null
        && renderer.sharedMaterial.shader.name.EndsWith("Sprites carbonizados");

    static MeshRenderer CopiarVisual(MeshRenderer original, Mesh malla, Vector3 desplazamiento, Transform padre)
    {
        var copia = new GameObject(original.name) { layer = original.gameObject.layer };
        copia.transform.SetPositionAndRotation(original.transform.position + desplazamiento, original.transform.rotation);
        copia.transform.localScale = original.transform.lossyScale;
        copia.transform.SetParent(padre, true);
        copia.AddComponent<MeshFilter>().sharedMesh = malla;
        var nuevo = copia.AddComponent<MeshRenderer>();
        nuevo.sharedMaterials = original.sharedMaterials;
        nuevo.shadowCastingMode = original.shadowCastingMode;
        nuevo.receiveShadows = original.receiveShadows;
        nuevo.sortingOrder = original.sortingOrder;
        return nuevo;
    }

    // Grupos apretados de arboles donde el suelo se junta con el humo, a lo ancho del recorrido
    // (del primer al ultimo nodo).
    void PoblarUnionConElHumo(AtributosZona zona, MapDecorator decorador, List<MeshRenderer> originales, Transform padre)
    {
        var bounds = zona.TexturaTerreno.bounds;
        float izquierda = float.PositiveInfinity, derecha = float.NegativeInfinity;
        foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var p = nodo.transform.position;
            if (nodo.gameObject.scene != zona.gameObject.scene || p.x < bounds.min.x || p.x > bounds.max.x
                || p.z < bounds.min.z || p.z > bounds.max.z) continue;
            izquierda = Mathf.Min(izquierda, p.x); derecha = Mathf.Max(derecha, p.x);
        }
        if (derecha - izquierda < 1f) { izquierda = bounds.min.x; derecha = bounds.max.x; }

        var arboles = originales.FindAll(r => EsArbol(r) && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null);
        if (arboles.Count == 0) return;
        var azar = new System.Random(decorador.GetReliefSeed() ^ 0x5a17);
        float Entre(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
        float pared = transform.position.z;
        float finCrestas = Mathf.Lerp(bounds.min.x, bounds.max.x, FinCrestasIzquierdas);
        for (float x = izquierda - 1f; x <= derecha + 1f; x += Entre(.8f, 1.3f))
        {
            float fondoGrupo = pared - Entre(.5f, 1.9f);
            for (int i = azar.Next(4, 8); i > 0; i--)
            {
                var original = arboles[azar.Next(arboles.Count)];
                var centro = original.bounds.center;
                var punto = new Vector3(x + Entre(-.65f, .65f), centro.y,
                    Mathf.Min(fondoGrupo + Entre(-.55f, .55f), pared - .1f));
                if (punto.x < finCrestas || ValleSalidaBosque.Despejar(zona.SalidaBosque, punto)) continue;
                // Alternar ejemplares adultos y restos bajos sin aumentar la cantidad del fondo.
                float claro = Mathf.PerlinNoise(x*.41f, 8.765f);
                float alto = i == 1 ? Mathf.Lerp(.58f, 2.52f, claro)
                    : i == 2 ? Mathf.Lerp(.42f, 1.68f, claro) : original.bounds.size.y;
                if (original.sharedMaterial.mainTextureOffset.y < .1f && original.sharedMaterial.mainTextureScale.y < .44f)
                    alto = Mathf.Min(alto,.73f);
                PlantarSilueta(original, punto, decorador, padre, alto / Mathf.Max(.24f, original.bounds.size.y));
            }
        }

        // Dos líneas de arboledas fuera del recorrido. Los claros de la primera
        // dejan ver los troncos más altos a contraluz en la segunda.
        var altos = arboles.FindAll(a => a.bounds.size.y > .65f);
        if (altos.Count == 0) altos = arboles;
        for (int fila = 0; fila < 2; fila++)
        {
            for (float eje = bounds.min.x - bounds.size.x * .13f; eje < finCrestas; eje += Entre(3.1f, 5.6f))
            {
                float altura = .82f * (fila == 0 ? Entre(1.25f, 2.6f) : Entre(2.1f, 3.5f));
                float radio = Entre(1.1f, 2.4f);
                int cantidad = fila == 0 ? azar.Next(4, 8) : azar.Next(9, 14);
                if (GraphicsQuality.Current.IsLow) cantidad = (cantidad + 1) / 2;
                for (int i = 0; i < cantidad; i++)
                {
                    float lateral = i == 0 ? 0f : Entre(-1f, 1f);
                    float x = eje + lateral * radio;
                    if (x >= finCrestas) continue;
                    float retiro = RetrocesoIzquierdo((x - bounds.min.x) / bounds.size.x);
                    float z = fila == 0 ? Entre(.55f, 2.35f) : 2.4f + retiro * .72f + Entre(-.6f, .65f);
                    float alto = altura * (i == 0 ? 1f : Entre(.32f, .87f) * (1f - .36f * Mathf.Abs(lateral)));
                    var origen = altos[azar.Next(altos.Count)];
                    var punto = new Vector3(x, origen.bounds.center.y, bounds.max.z + z);
                    PlantarSilueta(origen, punto, decorador, padre, alto / Mathf.Max(.4f, origen.bounds.size.y));
                }
            }
        }
    }

    static void PlantarSilueta(MeshRenderer original, Vector3 punto, MapDecorator decorador, Transform padre, float escala)
    {
        if (!decorador.TrySampleTerrainMesh(punto, out var suelo)) return;
        var centro = original.bounds.center;
        punto.y = suelo.y + centro.y - original.bounds.min.y;
        var copia = CopiarVisual(original, original.GetComponent<MeshFilter>().sharedMesh, punto - centro, padre);
        copia.transform.localScale *= escala;
        copia.enabled = AdornosBosqueArdiente.ApoyarSiluetaEnSuelo(copia, decorador, .065f);
    }

    public static Gradient GradienteFuego()
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.75f, .12f), new GradientAlphaKey(.48f, .58f), new GradientAlphaKey(0, 1) });
        return g;
    }

    public void Actualizar(float reloj, float dia, Vector4 clima = default)
    {
        foreach (var material in materiales)
        {
            material.SetFloat("_Reloj", reloj);
            if (material.HasProperty("_Panorama")) material.SetVector("_ClimaBosque",clima);
            if (material.HasProperty("_Dia")) material.SetFloat("_Dia", dia);
        }
        if (isActiveAndEnabled) ParpadearLucesDelBorde(reloj);
    }

    // Parpadeo leve y desfasado: cada luz late segun su posicion.
    void ParpadearLucesDelBorde(float reloj)
    {
        foreach (var entrada in lucesDelBorde)
        {
            if (entrada.Key == null) continue;
            var posicion = entrada.Key.transform.position;
            float fase = posicion.x * 1.73f + posicion.z * .91f;
            float pulso = Mathf.PerlinNoise(fase, reloj * VelocidadParpadeo);
            entrada.Key.intensity = entrada.Value.intensidad * RefuerzoIntensidad * Mathf.Lerp(1f - AmplitudParpadeo, 1f + AmplitudParpadeo, pulso);
        }
    }
    void Limpiar()
    {
        var recursos = new HashSet<Object>();
        foreach (var mesh in mallas) recursos.Add(mesh);
        foreach (var material in materiales) recursos.Add(material);
        // También recoge los recursos de la versión anterior después de una recarga de scripts.
        var hijos = new List<Transform>();
        foreach (Transform hijo in transform) hijos.Add(hijo);
        foreach (var hijo in hijos)
        {
            var filtro = hijo.GetComponent<MeshFilter>();
            if (filtro != null && filtro.sharedMesh != null && (filtro.sharedMesh.hideFlags & HideFlags.DontSave) != 0) recursos.Add(filtro.sharedMesh);
            var renderer = hijo.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null && (renderer.sharedMaterial.hideFlags & HideFlags.DontSave) != 0) recursos.Add(renderer.sharedMaterial);
            hijo.gameObject.SetActive(false); Liberar(hijo.gameObject);
        }
        foreach (var recurso in recursos) Liberar(recurso);
        mallas.Clear(); materiales.Clear();
    }
    static readonly int IdNieblaFondoActivo = Shader.PropertyToID("_NieblaFondoActivo");
    static readonly int IdNieblaFondoZ = Shader.PropertyToID("_NieblaFondoZ");

    // La niebla de exploración termina delante de la pared de humo del horizonte.
    void AvisarNiebla(bool activo)
    {
        Shader.SetGlobalFloat(IdNieblaFondoActivo, activo && mallas.Count > 0 ? 1f : 0f);
        if (activo) Shader.SetGlobalFloat(IdNieblaFondoZ, transform.position.z - .2f);
    }

    void AplicarLimiteFondo(bool activo)
    {
        activo &= mallas.Count > 0;
        float limite = activo ? transform.position.z : 100000f;
        FijarLimiteTerreno(terreno, limite);
        FijarLimiteTerreno(extension, limite);
        foreach (var entrada in lucesDelBorde)
        {
            if (entrada.Key == null) continue;
            entrada.Key.range = entrada.Value.alcance * (activo ? RefuerzoAlcance : 1f);
            entrada.Key.intensity = entrada.Value.intensidad * (activo ? RefuerzoIntensidad : 1f);
        }
        AplicarResplandorArboles(activo);
        AvisarNiebla(activo);
    }

    static readonly int IdResplandorBordeArbol = Shader.PropertyToID("_ResplandorBordeArbol");
    const float FuerzaResplandorArbol = .8f;

    // En Media los arboles van en diferido y las luces del borde no los alcanzan por la espalda:
    // el shader liviano repone ese tinte rojo como una sola franja a la altura de las luces.
    // En Baja queda apagado: ahi el tinte tampoco se veia.
    void AplicarResplandorArboles(bool activo)
    {
        Vector3 centro = Vector3.zero; float alcance = 0f; int cantidad = 0;
        if (activo && GraphicsQuality.Current.level == GraphicsQuality.Medium)
            foreach (var luz in lucesDelBorde.Keys)
            {
                if (luz == null) continue;
                centro += luz.transform.position; alcance += luz.range; cantidad++;
            }
        Shader.SetGlobalVector(IdResplandorBordeArbol, cantidad == 0 ? Vector4.zero
            : new Vector4(centro.y / cantidad, centro.z / cantidad, alcance / cantidad, FuerzaResplandorArbol));
    }

    void FijarLimiteTerreno(MeshRenderer renderer, float limite)
    {
        var material = renderer != null ? renderer.sharedMaterial : null;
        if (material == null || !material.HasProperty(IdLimiteHumoZ)) return;
        material.SetFloat(IdLimiteHumoZ, limite);
        float inicio = Mathf.Lerp(limitesTerreno.min.x, limitesTerreno.max.x, InicioTransicionHumo);
        float fin = Mathf.Lerp(limitesTerreno.min.x, limitesTerreno.max.x, FinCrestasIzquierdas);
        material.SetVector(IdPerfilCorteBosque, new Vector4(inicio, Mathf.Max(fin - inicio, .01f), RetrocesoHumoIzquierdo, 0f));
    }

    void OnEnable() { AplicarLimiteFondo(true); }
    void OnDisable() { AplicarLimiteFondo(false); }
    void OnDestroy()
    {
        AplicarLimiteFondo(false);
        if (humoProvisional != null)
        {
            humoProvisional.enabled = humoProvisionalVisible;
            if (humoProvisionalSilenciado && humoProvisional.TryGetComponent(out ParticleSystem sistemaHumo))
            { var emision = sistemaHumo.emission; emision.enabled = humoProvisionalEmitia; }
        }
        Limpiar();
    }
    static void Liberar(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
}
