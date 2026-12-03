using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Solo decoracion de campaña. Todos los recursos son propios de esta instancia.
[DisallowMultipleComponent]
public sealed class AmbienteBosqueArdiente : MonoBehaviour
{
    readonly List<Material> materiales = new List<Material>(7);
    readonly List<Vector3> focos = new List<Vector3>();
    readonly List<ParticleSystem> sistemasAmbiente = new List<ParticleSystem>(3);
    readonly Dictionary<ParticleSystemRenderer, (bool oculto, bool emitia)> visibilidadFuego =
        new Dictionary<ParticleSystemRenderer, (bool, bool)>();
    Bounds areaFuego;
    AtributosZona zona;
    Material humo, brasa, ceniza, resplandor, humoDenso, luzErrante;
    ParticleSystem columnasHumo, lucesErrantes;
    readonly System.Random azarEspectral = new System.Random(4721);
    float acumuladorLucesErrantes, dia;
    int siguienteLuzErrante;
    float acumuladorColumnas, acumuladorLlama, acumuladorEspectral;
    int siguienteLlama, siguienteEspectral;
    ParticleSystem sistemaResplandor, llamasCalidas, llamasEspectrales;
    bool llamasConFlipbook;
    // Lenguas cálidas: cada ranura es una porción de la emisión; las llamas grandes ocupan más ranuras.
    readonly List<Vector3> ranurasLlama = new List<Vector3>(384);
    readonly List<float> escalasLlama = new List<float>(384);
    readonly List<float> tamanosMancha = new List<float>(48);
    readonly List<Vector3> posNodos = new List<Vector3>(64);
    MeshFilter lechoFuego;
    Mesh mallaLecho;
    GameObject raizParticulas;
    readonly List<Light> lucesIncendio = new List<Light>(4);
    readonly List<Light> lucesEspectrales = new List<Light>(3);
    internal static readonly Vector2 Viento = new Vector2(1f, -.10f);
    readonly List<(Vector3 posicion, float prioridad)> candidatosLuces = new List<(Vector3, float)>();
    Camera camaraLuces;
    float proximaSeleccionLuces;
    const float AlturaLuzFuego = .40f;
    static readonly int DiaId = Shader.PropertyToID("_Dia");
    static readonly int CompresionSolArbolId = Shader.PropertyToID("_CompresionSolArbol");
    GameObject raizLuces;
    FondoBosqueArdiente fondo;
    SunController solBosque;
    bool iluminacionPreparada;
    float reloj;
    static readonly int RelojId = Shader.PropertyToID("_Reloj");
    const float EscalaLlama = .85f;
    const float VelocidadAnimacionLlama = .80f * .80f * .80f;
    const float VigorMaximoLlama = 1.65f;
    const float RitmoLlama = .8f * .70f * VelocidadAnimacionLlama;

    public static void Preparar(AtributosZona atributos, bool conservarTextura)
    {
        if (atributos == null || atributos.ID != 1 || atributos.bosqueardienteContenedorGameObjects == null) return;
        var raiz = atributos.bosqueardienteContenedorGameObjects;
        var ambiente = raiz.GetComponent<AmbienteBosqueArdiente>();
        if (ambiente == null) ambiente = raiz.AddComponent<AmbienteBosqueArdiente>();
        ambiente.zona = atributos;
        ambiente.DelimitarFuego();
        var camara = Camera.main;
        if (camara != null) camara.depthTextureMode |= DepthTextureMode.Depth;
        ambiente.PrepararMateriales();
        ambiente.PrepararTerreno(atributos.TexturaTerreno, conservarTextura);
        ambiente.PrepararTerreno(atributos.TexturaTerrenoExtension, conservarTextura);
        ambiente.focos.Clear();
        ambiente.emisoresLlama.Clear();
        ambiente.emisoresEspectrales.Clear();
        ambiente.RestaurarEmisores();
        ambiente.PrepararAtmosfera();
        ambiente.PrepararLlamas();
        ambiente.RecolectarFocos(raiz);
        ambiente.RecolectarFocos(atributos.gameObject);
        ambiente.PrepararResplandores();
        // Solo cuentan los fuegos realmente encendidos (los de nodo incendiado estan apagados hasta que arde el nodo).
        ambiente.RecalcularFocos(true);
        ambiente.fondo = FondoBosqueArdiente.Preparar(atributos, ambiente.transform);
        ambiente.ActualizarLuzAmbiente();
    }

    void PrepararMateriales()
    {
        if (humo != null) return;
        var shader = Resources.Load<Shader>("BosqueArdienteAmbiente");
        if (shader == null) return;
        humo = CrearMaterial(shader, "Humo de incendio", 1);
        brasa = CrearMaterial(shader, "Brasas al viento", 2);
        ceniza = CrearMaterial(shader, "Ceniza suspendida", 3);
        resplandor = CrearMaterial(shader, "Resplandor de incendios", 4);
        humoDenso = CrearMaterial(shader, "Columnas de humo", 5);
        luzErrante = CrearMaterial(shader, "Luces errantes del bosque", 6);
    }

    // Un halo aditivo tendido sobre el suelo por cada foco: el fuego "pinta" la tierra y las cenizas que lo rodean.
    void PrepararResplandores()
    {
        if (resplandor == null || raizParticulas == null || zona == null || zona.TexturaTerreno == null) return;
        if (sistemaResplandor == null)
        {
            sistemaResplandor = CrearSistema("Resplandor del fuego sobre el suelo", resplandor, 128, 1.5f, 2.2f, 100000, 100000);
            var tam = sistemaResplandor.sizeOverLifetime; tam.enabled = false;
            var color = sistemaResplandor.colorOverLifetime; color.enabled = false;
            var r = sistemaResplandor.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sortingFudge = 2;
            sistemaResplandor.Play(false);
        }
        ReponerResplandores();
    }

    void ReponerResplandores()
    {
        if (sistemaResplandor == null) return;
        sistemaResplandor.Clear(true);
        var azar = new System.Random(4421);
        float calidad = Mathf.Lerp(.55f, 1f, factorCalidad);
        for (int i = 0; i < posEspectrales.Count; i++)
            EmitirHalo(posEspectrales[i], 2.64f * calidad * EscalaLlama, .73f, true, azar);
        for (int i = 0; i < focos.Count; i++)
        {
            float tam = (1.43f + (float)azar.NextDouble() * .60f) * calidad * EscalaLlama;
            if (i < tamanosMancha.Count) tam *= tamanosMancha[i];
            EmitirHalo(focos[i], tam, .46f + (float)azar.NextDouble() * .13f, false, azar);
        }
    }

    void EmitirHalo(Vector3 posicion, float tam, float fuerza, bool espectral, System.Random azar)
    {
        var emision = new ParticleSystem.EmitParams
        {
            position = posicion + Vector3.up * .065f,
            startSize = tam,
            startLifetime = 100000f,
            // Rojo: fase del pulso. Verde: paleta cálida o espectral.
            startColor = new Color((float)azar.NextDouble(), espectral ? 0 : 1, 1, fuerza)
        };
        sistemaResplandor.Emit(emision, 1);
    }

    Material CrearMaterial(Shader shader, string nombre, float modo)
    {
        var material = new Material(shader) { name = nombre + " (campaña runtime)", hideFlags = HideFlags.DontSave };
        if (material.HasProperty("_Modo")) material.SetFloat("_Modo", modo);
        materiales.Add(material);
        return material;
    }

    void PrepararTerreno(MeshRenderer renderer, bool conservarTextura)
    {
        if (renderer == null || renderer.sharedMaterial == null) return;
        var shader = Resources.Load<Shader>("BosqueArdienteSuelo");
        if (shader == null) return;
        var anterior = renderer.sharedMaterial;
        if (materiales.Contains(anterior))
        {
            anterior.SetFloat("_UsarTextura", conservarTextura ? 1 : 0);
            anterior.SetVector("_OrigenTerreno", zona.TexturaTerreno.bounds.center);
            return;
        }
        var material = CrearMaterial(shader, "Suelo carbonizado", 0);
        var textura = Resources.Load<Texture2D>("BosqueArdienteAlbedoReal");
        if (textura != null) material.SetTexture("_SueloQuemado", textura);
        material.mainTexture = anterior.mainTexture;
        material.mainTextureScale = anterior.mainTextureScale;
        material.mainTextureOffset = anterior.mainTextureOffset;
        if (anterior.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", anterior.GetTexture("_BumpMap"));
        // A prueba: "Burned Ground 01" de Poly Haven (CC0), con las agujas secas carbonizadas.
        var quemado = Resources.Load<Texture2D>("BosqueArdienteSueloQuemado");
        var relieve = Resources.Load<Texture2D>("BosqueArdienteSueloQuemadoNormal");
        if (quemado != null && relieve != null)
        {
            material.SetTexture("_SueloQuemado", quemado);
            material.SetTexture("_BumpMap", relieve);
        }
        if (anterior.HasProperty("_Color")) material.color = anterior.color;
        material.SetFloat("_UsarTextura", conservarTextura ? 1 : 0);
        material.SetVector("_OrigenTerreno", zona.TexturaTerreno.bounds.center);
        renderer.sharedMaterial = material;
    }

    readonly List<ParticleSystem> emisoresLlama = new List<ParticleSystem>();
    readonly List<ParticleSystem> emisoresEspectrales = new List<ParticleSystem>();
    readonly List<Vector3> posEspectrales = new List<Vector3>(8);

    int firmaFocos;
    float proximaRevisionFocos;


    void RecolectarFocos(GameObject raiz)
    {
        foreach (var ps in raiz.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (OmitirEmisor(ps.transform) || !ps.TryGetComponent(out ParticleSystemRenderer renderer)
                || renderer.sharedMaterial == null) continue;
            bool humoOriginal = ps.name.Equals("Humo", System.StringComparison.OrdinalIgnoreCase);
            var padre = ps.transform.parent;
            var origen = humoOriginal && padre != null ? padre.GetComponent<ParticleSystemRenderer>() : renderer;
            if (origen == null || origen.sharedMaterial == null) continue;
            string nombre = origen.sharedMaterial.name;
            if (!nombre.StartsWith("Llama", System.StringComparison.OrdinalIgnoreCase)) continue;
            // Las llamas del borde del fondo quedan apagadas: de ahi solo se conservan sus luces.
            if (EsLlamaDelFondo(ps.transform)) { OcultarEmisor(renderer); continue; }
            bool espectral = nombre.StartsWith("LlamaEspectral", System.StringComparison.OrdinalIgnoreCase);
            bool dentro = DentroDelBosque(origen.transform.position);
            if (llamasCalidas != null && (dentro || !espectral)) OcultarEmisor(renderer);
            if (humoOriginal || !dentro) continue;
            var emisores = espectral ? emisoresEspectrales : emisoresLlama;
            if (!emisores.Contains(ps)) emisores.Add(ps);
        }
    }

    static bool EsLlamaDelFondo(Transform objeto)
    {
        for (var t = objeto; t != null; t = t.parent)
            if (t.name == "NieblaFondo") return true;
        return false;
    }

    readonly List<int> pesosFocos = new List<int>();

    void RecalcularFocos(bool forzar)
    {
        focos.Clear();
        pesosFocos.Clear();
        posEspectrales.Clear();
        foreach (var emisor in emisoresLlama)
            if (EmisorActivo(emisor)) AgregarFoco(emisor.transform.position);
        foreach (var emisor in emisoresEspectrales)
        {
            if (!EmisorActivo(emisor)) continue;
            var posicion = emisor.transform.position;
            if (!posEspectrales.Exists(p => (p - posicion).sqrMagnitude < 1.05f * 1.05f))
                posEspectrales.Add(posicion);
        }

        var decorador = zona.GetComponent<MapDecorator>();
        ReducirIncendiosAmbientales();
        AjustarAlSuelo(decorador, focos);
        AjustarAlSuelo(decorador, posEspectrales);
        int firma = focos.Count * 7 + posEspectrales.Count * 13;
        foreach (var posicion in focos) firma = MezclarPosicion(firma, posicion);
        foreach (var posicion in posEspectrales) firma = MezclarPosicion(firma, posicion);
        if (!forzar && firma == firmaFocos) return;
        firmaFocos = firma;
        siguienteBrasa = siguienteHumo = siguienteColumna = 0;
        siguienteLlama = siguienteEspectral = siguienteLuzErrante = 0;
        if (llamasCalidas != null) ActualizarLechos();
        ArmarManchas(decorador);
        ReponerResplandores();
        PrepararIluminacion();
    }

    // Reparte cada foco en una llama suelta, un grupito o una mancha alargada de varias lenguas.
    // La forma depende solo de la posición, así que un fuego no cambia al revisar los focos.
    void ArmarManchas(MapDecorator decorador)
    {
        ranurasLlama.Clear();
        escalasLlama.Clear();
        tamanosMancha.Clear();
        foreach (var foco in focos)
        {
            var azar = new System.Random(unchecked(Mathf.RoundToInt(foco.x * 12f) * 73856093
                ^ Mathf.RoundToInt(foco.z * 12f) * 19349663));
            float Entre(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
            bool juntoANodo = DistanciaANodo(foco) < 1.7f;
            double tipo = azar.NextDouble();
            float principal, radio;
            int satelites;
            if (tipo < .30) { principal = Entre(.55f, 1f); radio = 0f; satelites = 0; tamanosMancha.Add(.82f); }
            else if (tipo < .70 || juntoANodo)
            { principal = Entre(.85f, 1.15f); radio = .62f; satelites = azar.Next(2, 4); tamanosMancha.Add(1.08f); }
            else { principal = Entre(1.25f, 1.55f); radio = 1.25f; satelites = azar.Next(5, 9); tamanosMancha.Add(1.42f); }
            AgregarLengua(foco, principal, azar);
            satelites = Mathf.RoundToInt(satelites * factorCalidad);
            float giro = Entre(0f, Mathf.PI * 2f);
            var eje = new Vector3(Mathf.Cos(giro), 0f, Mathf.Sin(giro));
            var lado = new Vector3(-eje.z, 0f, eje.x);
            for (int i = 0; i < satelites; i++)
            {
                float angulo = Entre(0f, Mathf.PI * 2f);
                float distancia = radio * Entre(.3f, 1f);
                Vector3 posicion = foco + eje * (Mathf.Cos(angulo) * distancia)
                    + lado * (Mathf.Sin(angulo) * distancia * .52f);
                if (DistanciaANodo(posicion) < .85f) continue;
                if (decorador != null && decorador.TrySampleSurface(posicion, out var suelo, out _)) posicion = suelo;
                // Mayoría de lenguas bajas, alguna casi tan alta como la principal.
                float escala = Mathf.Lerp(.34f, 1.08f, Mathf.Pow((float)azar.NextDouble(), 1.7f));
                AgregarLengua(posicion, escala, azar);
            }
        }
    }

    // Intercala las ranuras para que ningún fuego emita en ráfagas.
    void AgregarLengua(Vector3 posicion, float escala, System.Random azar)
    {
        int ranuras = escala < .6f ? 2 : escala < 1.15f ? 3 : 4;
        for (int i = 0; i < ranuras; i++)
        {
            int indice = azar.Next(ranurasLlama.Count + 1);
            ranurasLlama.Insert(indice, posicion);
            escalasLlama.Insert(indice, escala);
        }
    }

    float DistanciaANodo(Vector3 p)
    {
        float menor = float.PositiveInfinity;
        foreach (var nodo in posNodos)
        {
            float x = nodo.x - p.x, z = nodo.z - p.z;
            menor = Mathf.Min(menor, x * x + z * z);
        }
        return Mathf.Sqrt(menor);
    }

    void ReducirIncendiosAmbientales()
    {
        int porRetirar = Mathf.RoundToInt(focos.Count * .10f);
        for (int i = 0; i < porRetirar; i++)
        {
            int candidato = -1;
            float mejorPrioridad = float.PositiveInfinity;
            for (int j = 0; j < focos.Count; j++)
            {
                Vector3 foco = focos[j];
                // Los incendios de nodos activos se conservan para que su estado siga siendo visible.
                // La distancia va primero: descarta casi todo sin buscar componentes.
                if (emisoresLlama.Exists(emisor => emisor != null
                    && (emisor.transform.position - foco).sqrMagnitude < 2.85f
                    && EmisorActivo(emisor)
                    && emisor.GetComponentInParent<Nodo>() != null)) continue;
                float prioridad = pesosFocos[j] +
                    Mathf.PerlinNoise(foco.x * 3.7f + 42.4f, foco.z * 3.7f + 13.2f);
                if (prioridad >= mejorPrioridad) continue;
                candidato = j;
                mejorPrioridad = prioridad;
            }
            if (candidato < 0) break;
            focos.RemoveAt(candidato);
            pesosFocos.RemoveAt(candidato);
        }
    }

    static bool EmisorActivo(ParticleSystem emisor) => emisor != null && emisor.gameObject.activeInHierarchy
        && emisor.TryGetComponent(out ParticleSystemRenderer renderer) && renderer.enabled;

    static int MezclarPosicion(int firma, Vector3 posicion) =>
        unchecked(firma * 31 + Mathf.RoundToInt(posicion.x * 12f) * 7
            + Mathf.RoundToInt(posicion.y * 12f) * 3 + Mathf.RoundToInt(posicion.z * 12f));

    void PrepararLlamas()
    {
        if (llamasCalidas != null || raizParticulas == null) return;
        var shader = Resources.Load<Shader>("BosqueArdienteFuego");
        if (shader == null || !shader.isSupported) return;
        llamasCalidas = CrearLlamas(shader, false);
        llamasEspectrales = CrearLlamas(shader, true);
    }

    ParticleSystem CrearLlamas(Shader shader, bool espectral)
    {
        string nombre = espectral ? "Partículas de fuego espectral" : "Partículas de incendio";
        var material = CrearMaterial(shader, nombre, 0);
        material.SetFloat("_Espectral", espectral ? 1 : 0);
        material.SetFloat("_RitmoLlama", RitmoLlama);
        // Flipbook "Flame03" de Unity Technologies (licencia CC0). Solo para las llamas cálidas.
        var flipbook = espectral ? null : Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
        if (flipbook != null)
        {
            material.SetTexture("_Flipbook", flipbook);
            material.SetFloat("_UsarFlipbook", 1);
            llamasConFlipbook = true;
        }
        var sistema = CrearSistema(nombre, material, espectral ? 172 : 2200, 1, 1, .34f, .67f);
        var emision = sistema.emission;
        emision.enabled = false;
        var tamano = sistema.sizeOverLifetime;
        tamano.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0, .62f), new Keyframe(.19f, 1f),
                new Keyframe(.68f, .77f), new Keyframe(1, .24f)));
        var inicio = sistema.main;
        inicio.startSize3D = true;
        inicio.startRotation = new ParticleSystem.MinMaxCurve(-.15f, .12f);
        var color = sistema.colorOverLifetime;
        color.enabled = true;
        // Conserva la fase individual en rojo y pasa la edad normalizada en verde.
        var gradiente = new Gradient();
        gradiente.SetKeys(
            new[] { new GradientColorKey(new Color(1,0,1), 0), new GradientColorKey(new Color(1,1,1), 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.93f, .11f),
                new GradientAlphaKey(.79f, .39f), new GradientAlphaKey(.41f, .72f), new GradientAlphaKey(0, 1) });
        color.color = gradiente;
        var ruido = sistema.noise;
        ruido.enabled = true;
        ruido.strength = espectral ? .025f : .018f;
        ruido.frequency = .93f;
        ruido.scrollSpeed = .21f * VelocidadAnimacionLlama;
        ruido.quality = ParticleSystemNoiseQuality.Low;
        var renderer = sistema.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        sistema.Play(false);
        return sistema;
    }

    void EmitirFuego(float dt, ParticleSystem sistema, List<Vector3> posiciones, bool espectral,
        ref float acumulador, ref int siguiente, List<float> escalas = null)
    {
        if (sistema == null || posiciones.Count == 0) return;
        // Escala el tiempo de las partículas manteniendo la densidad visual del foco.
        // Con escalas, cada posición es una ranura: tres equivalen a unas dos terceras partes de un foco anterior.
        float tasa = (espectral ? 27f : escalas != null ? 7.3f : 33f) * RitmoLlama * Mathf.Lerp(.67f, 1f, factorCalidad);
        acumulador += dt * posiciones.Count * tasa;
        int cantidad = Mathf.Min(48, Mathf.FloorToInt(acumulador));
        acumulador = Mathf.Min(1, acumulador - cantidad);
        for (int i = 0; i < cantidad; i++)
        {
            if (siguiente >= posiciones.Count) siguiente = 0;
            Vector3 foco = posiciones[siguiente];
            float escala = escalas != null ? escalas[siguiente] : 1f;
            siguiente = (siguiente + 1) % posiciones.Count;
            // Tamaño muy variable entre fuegos: una octava lenta y otra por foco.
            float variacion = Mathf.Clamp01(Mathf.PerlinNoise(foco.x * 1.72f + 1.9f, foco.z * 1.72f + 14.2f) * .55f
                + Mathf.PerlinNoise(foco.x * 6.3f + 27.4f, foco.z * 6.3f + 8.1f) * .45f);
            float vigor = Mathf.Lerp(.50f, VigorMaximoLlama, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, .8f, variacion)));
            // Conserva las llamas chicas y comprime los focos grandes hasta el nuevo máximo.
            const float inicioReduccion = .90f;
            if (vigor > inicioReduccion)
                vigor = Mathf.Lerp(inicioReduccion, VigorMaximoLlama * .70f,
                    Mathf.InverseLerp(inicioReduccion, VigorMaximoLlama, vigor));
            vigor *= escala;
            float azar = (float)rng.NextDouble();
            float ancho = Mathf.Lerp(.18f, .42f, azar) * vigor * (espectral ? .74f : 1f) * EscalaLlama;
            float altura = Mathf.Lerp(.28f, .63f, azar) * vigor * (espectral ? 1.09f : 1f) * EscalaLlama;
            // La lengua dibujada en el flipbook no llena su cuadro: se agranda para conservar la presencia.
            if (!espectral && llamasConFlipbook) { ancho *= 1.22f; altura *= 1.30f; }
            float anchoLecho = (espectral ? .18f : .29f) * EscalaLlama;
            float salida = ((float)rng.NextDouble() - .5f) * anchoLecho * vigor;
            float deriva = Mathf.Lerp(.045f, .11f, (float)rng.NextDouble());
            float subida = Mathf.Lerp(.34f, .58f, (float)rng.NextDouble()) * vigor;
            var parametros = new ParticleSystem.EmitParams
            {
                // El flipbook sube más su centro para que las llamas grandes no queden hundidas en el suelo.
                position = foco + new Vector3(salida, .09f * EscalaLlama + altura * (escalas != null ? .31f : .22f),
                    ((float)rng.NextDouble() - .5f) * anchoLecho * .53f),
                velocity = new Vector3(Viento.x * deriva + salida * .09f, subida, Viento.y * deriva) * (RitmoLlama * EscalaLlama),
                startSize3D = new Vector3(ancho, altura, 1f),
                startLifetime = Mathf.Lerp(.30f,.65f,(float)rng.NextDouble()) * (espectral ? 1.17f : 1f) / RitmoLlama,
                startColor = new Color(variacion * .82f + azar * .09f, 1, 1, Mathf.Lerp(.73f, 1f, vigor))
            };
            sistema.Emit(parametros, 1);
        }
    }


    void ActualizarLechos()
    {
        if (lechoFuego == null)
        {
            var shader = Resources.Load<Shader>("BosqueArdienteMadera");
            if (shader == null) return;
            var go = new GameObject("Madera y raíces bajo los fuegos") { layer = raizParticulas.layer };
            go.transform.SetParent(raizParticulas.transform, false);
            lechoFuego = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CrearMaterial(shader, "Carbón de los focos", 0);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mallaLecho = new Mesh { name = "Lechos de fuego agrupados", hideFlags = HideFlags.DontSave };
            mallaLecho.MarkDynamic();
            lechoFuego.sharedMesh = mallaLecho;
        }
        AdornosBosqueArdiente.ConstruirLechos(mallaLecho, lechoFuego.transform.worldToLocalMatrix, focos, posEspectrales);
    }

    // Los emisores reemplazados no se dibujan ni se simulan: sin emision no cuestan CPU.
    void OcultarEmisor(ParticleSystemRenderer renderer)
    {
        if (!renderer.TryGetComponent(out ParticleSystem sistema)) return;
        var emision = sistema.emission;
        if (!visibilidadFuego.ContainsKey(renderer))
            visibilidadFuego.Add(renderer, (renderer.forceRenderingOff, emision.enabled));
        renderer.forceRenderingOff = true;
        emision.enabled = false;
        sistema.Clear(false);
    }

    void RestaurarEmisores()
    {
        foreach (var par in visibilidadFuego)
        {
            if (par.Key == null) continue;
            par.Key.forceRenderingOff = par.Value.oculto;
            if (par.Key.TryGetComponent(out ParticleSystem sistema))
            { var emision = sistema.emission; emision.enabled = par.Value.emitia; }
        }
        visibilidadFuego.Clear();
    }

    void DelimitarFuego()
    {
        if (zona.TexturaTerreno == null) return;
        var min = zona.TexturaTerreno.bounds.min; var max = zona.TexturaTerreno.bounds.max;
        min.x += .8f; max.x -= .8f; min.z += .8f; max.z -= .8f;
        float izquierda = float.PositiveInfinity, derecha = float.NegativeInfinity;
        foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (nodo.gameObject.scene != zona.gameObject.scene) continue;
            var p = nodo.transform.position;
            if (p.x < min.x || p.x > max.x || p.z < min.z || p.z > max.z) continue;
            izquierda = Mathf.Min(izquierda, p.x); derecha = Mathf.Max(derecha, p.x);
        }
        if (derecha - izquierda > 1)
        { min.x = Mathf.Max(min.x, izquierda - .5f); max.x = Mathf.Min(max.x, derecha + .5f); }
        areaFuego.SetMinMax(min, max);
        posNodos.Clear();
        foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (nodo.gameObject.scene == zona.gameObject.scene) posNodos.Add(nodo.transform.position);
    }

    bool DentroDelBosque(Vector3 p) => p.x >= areaFuego.min.x && p.x <= areaFuego.max.x
        && p.z >= areaFuego.min.z && p.z <= areaFuego.max.z;

    bool OmitirEmisor(Transform objeto)
    {
        return (raizParticulas != null && objeto.IsChildOf(raizParticulas.transform))
            || objeto.GetComponentInParent<FondoBosqueArdiente>() != null
            || zona.pasovientoheladoContenedorGameObjects != null && objeto.IsChildOf(zona.pasovientoheladoContenedorGameObjects.transform)
            || zona.nedukazalContenedorGameObjects != null && objeto.IsChildOf(zona.nedukazalContenedorGameObjects.transform);
    }

    void AgregarFoco(Vector3 posicion)
    {
        // Un foco por grupo (para brasas y humo): queda en el centro del grupo, no en su primera llama.
        for (int i = 0; i < focos.Count; i++)
            if ((focos[i] - posicion).sqrMagnitude < 2.85f)
            {
                int peso = i < pesosFocos.Count ? pesosFocos[i] : 1;
                focos[i] = (focos[i] * peso + posicion) / (peso + 1);
                if (i < pesosFocos.Count) pesosFocos[i] = peso + 1;
                return;
            }
        if (focos.Count < 48) { focos.Add(posicion); pesosFocos.Add(1); }
    }


    static void AjustarAlSuelo(MapDecorator decorador, List<Vector3> posiciones)
    {
        if (decorador == null) return;
        for (int i = 0; i < posiciones.Count; i++)
            if (decorador.TrySampleSurface(posiciones[i], out var suelo, out _)) posiciones[i] = suelo;
    }

    void PrepararAtmosfera()
    {
        if (raizParticulas != null || humo == null || zona.TexturaTerreno == null) return;
        raizParticulas = new GameObject("Atmosfera Bosque Ardiente (Runtime)");
        // La raiz del mapa tiene escala no uniforme; los tamaños de atmosfera son de mundo.
        raizParticulas.transform.SetParent(transform, true);
        var bounds = zona.TexturaTerreno.bounds;
        float factor = GraphicsQuality.Pick(.45f, .7f, 1f);
        var chispas = CrearSistema("Brasas de los incendios", brasa, 180, .028f, .072f, 2.4f, 4.4f);
        var humoLocal = CrearSistema("Humo que deriva entre arboles", humo, 50, .55f, 1.15f, 3.5f, 6);
        // El humo se eleva en la base y el viento lo inclina a medida que sube.
        var columnas = CrearSistema("Columnas de humo de los incendios", humoDenso, Mathf.RoundToInt(850 * factor), .55f, .97f, 5.2f, 7.5f);
        var tamColumna = columnas.sizeOverLifetime;
        tamColumna.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.42f, 1.34f), new Keyframe(1, 2.2f)));
        var movColumna = columnas.velocityOverLifetime;
        movColumna.enabled = true; movColumna.space = ParticleSystemSimulationSpace.World;
        // Las tres curvas en el mismo modo (dos curvas): Unity descarta la velocidad si se mezclan modos.
        var derivaMinima = new AnimationCurve(new Keyframe(0, .08f), new Keyframe(.42f, .54f), new Keyframe(1, .92f));
        var derivaMaxima = new AnimationCurve(new Keyframe(0, .20f), new Keyframe(.42f, .91f), new Keyframe(1, 1.4f));
        movColumna.x = new ParticleSystem.MinMaxCurve(Viento.x, derivaMinima, derivaMaxima);
        movColumna.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0, 1, .49f), AnimationCurve.Constant(0, 1, .78f));
        movColumna.z = new ParticleSystem.MinMaxCurve(Viento.y, derivaMinima, derivaMaxima);
        var ruidoColumna = columnas.noise;
        ruidoColumna.enabled = true; ruidoColumna.strength = .14f; ruidoColumna.frequency = .3f; ruidoColumna.scrollSpeed = .07f;
        ruidoColumna.quality = ParticleSystemNoiseQuality.Low;
        var colorColumna = columnas.colorOverLifetime; colorColumna.enabled = true;
        var gradienteColumna = new Gradient();
        gradienteColumna.SetKeys(
            new[] { new GradientColorKey(new Color(.064f,.046f,.037f), 0),
                    new GradientColorKey(new Color(.019f,.017f,.017f), .29f),
                    new GradientColorKey(new Color(.058f,.055f,.053f), 1) },
            new[] { new GradientAlphaKey(.06f, 0), new GradientAlphaKey(.73f, .16f),
                    new GradientAlphaKey(.50f, .60f), new GradientAlphaKey(0, 1) });
        colorColumna.color = gradienteColumna;
        var emisionColumnas = columnas.emission; emisionColumnas.enabled = false;
        columnasHumo = columnas;
        // Flipbook "WispySmoke01" de Unity Technologies (CC0): el shader anima cada bocanada con su edad y azar.
        var flipbookHumo = Resources.Load<Texture2D>("BosqueArdienteFlipbookHumo");
        if (flipbookHumo != null)
        {
            humoDenso.SetTexture("_Flipbook", flipbookHumo);
            humoDenso.SetFloat("_UsarFlipbook", 1);
            columnas.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX
            });
        }
        var cenizas = CrearSistema("Ceniza tenue del bosque", ceniza, 95, .025f, .055f, 9, 15);
        lucesErrantes = CrearSistema("Luces errantes espectrales", luzErrante, Mathf.RoundToInt(76 * factor),
            .085f, .17f, 3.6f, 5.4f);
        var emisionErrantes = lucesErrantes.emission;
        emisionErrantes.enabled = false;
        var tamanoErrantes = lucesErrantes.sizeOverLifetime;
        tamanoErrantes.size = new ParticleSystem.MinMaxCurve(1,
            new AnimationCurve(new Keyframe(0, .48f), new Keyframe(.38f, 1), new Keyframe(1, .52f)));
        ConfigurarMovimiento(lucesErrantes, new Vector3(-.08f, .025f, -.10f), new Vector3(.12f, .12f, .08f), .17f);
        ConfigurarColor(lucesErrantes, Color.white, Color.white, .82f);
        ConfigurarMovimiento(chispas, new Vector3(.11f,.27f,-.09f), new Vector3(.33f,.64f,-.02f), .14f);
        ConfigurarMovimiento(humoLocal, new Vector3(.14f,.07f,-.10f), new Vector3(.34f,.19f,-.025f), .085f);
        ConfigurarMovimiento(cenizas, new Vector3(.08f,-.045f,-.065f), new Vector3(.20f,-.015f,-.02f), .075f);
        ConfigurarColor(chispas, new Color(1,.56f,.10f), new Color(.8f,.11f,.01f), .8f);
        ConfigurarColor(humoLocal, new Color(.069f,.058f,.052f), new Color(.095f,.090f,.087f), .18f);
        ConfigurarColor(cenizas, new Color(.62f,.58f,.51f), new Color(.38f,.35f,.30f), .30f);
        // Emision explicita distribuida sobre focos reales; semilla propia para no alterar encuentros.
        var aleatorio = new System.Random(9317);
        ConfigurarCaja(cenizas, bounds.center + Vector3.up * 1.8f, new Vector3(bounds.size.x*.88f, 2.5f, bounds.size.z*.88f), 5*factor);
        // Dos sistemas compartidos bastan para todo el mapa, sin luces adicionales por particula.
        var emision = chispas.emission; emision.enabled = false;
        emision = humoLocal.emission; emision.enabled = false;
        rng = aleatorio;
        factorCalidad = factor;
        foreach (var ps in sistemasAmbiente) ps.Play(false);
    }

    void PrepararIluminacion()
    {
        if (!iluminacionPreparada)
        {
            iluminacionPreparada = true;
            solBosque = GetComponentInChildren<SunController>(true);
            if (solBosque != null)
            {
                solBosque.dawnColor = new Color(1f, .78f, .56f);
                solBosque.nightColor = Color.Lerp(solBosque.nightColor, new Color(.48f, .55f, .66f), .42f);
                solBosque.nightAmbientColor = Color.Lerp(solBosque.nightAmbientColor, new Color(.24f, .25f, .29f), .46f);
                solBosque.intensidadLuzNocturna = Mathf.Max(.085f, solBosque.intensidadLuzNocturna);
                var luz = solBosque.sun != null ? solBosque.sun : solBosque.GetComponent<Light>();
                if (luz != null) luz.shadowStrength = Mathf.Min(luz.shadowStrength, .65f);
                solBosque.SetCampaignHour(CampaignManager.Instance != null ? CampaignManager.Instance.ObtenerHoraActual() : 8);
            }
        }
        SeleccionarLuces();
    }

    void SeleccionarLuces()
    {
        if (camaraLuces == null || !camaraLuces.isActiveAndEnabled) camaraLuces = Camera.main;
        // En Baja cada luz repinta el suelo: queda una sola calida (los halos siguen en todos los fuegos).
        PrepararLuces(lucesIncendio, focos, GraphicsQuality.PickInt(1, 3, 4), false);
        PrepararLuces(lucesEspectrales, posEspectrales, GraphicsQuality.PickInt(0, 2, 3), true);
        proximaSeleccionLuces = reloj + .35f;
    }

    void PrepararLuces(List<Light> luces, List<Vector3> posiciones, int limite, bool espectral)
    {
        candidatosLuces.Clear();
        foreach (var foco in posiciones)
        {
            var posicion = foco + Vector3.up * AlturaLuzFuego;
            float prioridad = 0f;
            if (camaraLuces != null)
            {
                var pantalla = camaraLuces.WorldToViewportPoint(posicion);
                if (pantalla.z <= 0f || pantalla.x < -.12f || pantalla.x > 1.12f
                    || pantalla.y < -.12f || pantalla.y > 1.12f) continue;
                var distancia = new Vector2(pantalla.x - .5f, pantalla.y - .5f);
                prioridad = distancia.sqrMagnitude;
            }

            // Da preferencia a los focos ya iluminados para evitar saltos al mover la cámara.
            foreach (var luz in luces)
                if (luz.enabled && (luz.transform.position - posicion).sqrMagnitude < .0025f)
                    prioridad -= .065f;
            candidatosLuces.Add((posicion, prioridad));
        }
        candidatosLuces.Sort((a, b) => a.prioridad.CompareTo(b.prioridad));

        int cantidad = Mathf.Min(candidatosLuces.Count, limite);
        int capas = (1 << zona.TexturaTerreno.gameObject.layer) | LayerMask.GetMask("MapaObjeto");
        if (zona.TexturaTerrenoExtension != null)
            capas |= 1 << zona.TexturaTerrenoExtension.gameObject.layer;
        for (int i = 0; i < cantidad; i++)
        {
            if (i == luces.Count)
            {
                if (raizLuces == null)
                {
                    raizLuces = new GameObject("Iluminación de las llamas (Runtime)");
                    raizLuces.transform.SetParent(transform, true);
                }
                var go = new GameObject((espectral ? "Luz espectral " : "Luz cálida de incendio ") + (i + 1))
                    { layer = zona.TexturaTerreno.gameObject.layer };
                go.transform.SetParent(raizLuces.transform, true);
                var luz = go.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.range = (espectral ? 2.92f : 2.83f) * EscalaLlama;
                luz.shadows = LightShadows.None;
                // El terreno usa mallas grandes. La luz por vértice puede borrar un foco pequeño.
                luz.renderMode = LightRenderMode.ForcePixel;
                luces.Add(luz);
            }
            luces[i].cullingMask = capas;
            luces[i].transform.position = candidatosLuces[i].posicion;
        }
        for (int i = 0; i < luces.Count; i++) luces[i].enabled = i < cantidad;
    }

    void ActualizarLuzAmbiente()
    {
        float hora = CampaignManager.Instance != null ? CampaignManager.Instance.ObtenerHoraActual() : 13;
        dia = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(solBosque != null ? solBosque.horaAmanecer : 6f,
                solBosque != null ? solBosque.horaManana : 9f, hora))
            * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(solBosque != null ? solBosque.horaAtardecer : 17f,
                solBosque != null ? solBosque.horaNoche : 21f, hora)));
        ActualizarLuces(lucesIncendio, Mathf.Lerp(1.24f, .58f, dia), 2.35f,
            new Color(1f, .33f, .09f), new Color(1f, .51f, .22f));
        ActualizarLuces(lucesEspectrales, Mathf.Lerp(1.40f, .63f, dia), 1.35f,
            new Color(.23f, .64f, 1f), new Color(.26f, .90f, 1f));
        if (luzErrante != null) luzErrante.SetFloat(DiaId, dia);
        if (brasa != null) brasa.SetFloat(DiaId, dia);
        if (resplandor != null) resplandor.SetFloat(DiaId, dia);
        var suelo = zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
        if (suelo != null && suelo.HasProperty(DiaId)) suelo.SetFloat(DiaId, dia);
        var extension = zona.TexturaTerrenoExtension != null ? zona.TexturaTerrenoExtension.sharedMaterial : null;
        if (extension != null && extension.HasProperty(DiaId)) extension.SetFloat(DiaId, dia);
        if (humo != null) humo.SetColor("_Color", Color.Lerp(new Color(.72f, .67f, .65f), Color.white, dia));
        if (humoDenso != null) humoDenso.SetColor("_Color", Color.Lerp(new Color(.80f, .78f, .78f), Color.white, dia));
        if (ceniza != null) ceniza.SetColor("_Color", Color.Lerp(new Color(.63f, .61f, .60f), Color.white, dia));
        if (fondo != null) fondo.Actualizar(reloj, dia);
        ActualizarCompresionSolArboles();
    }

    // La misma compresion que aplica "Sprites carbonizados" por luz, para su version diferida de Baja y Media.
    void ActualizarCompresionSolArboles()
    {
        var sol = solBosque == null ? null : solBosque.sun != null ? solBosque.sun : solBosque.GetComponent<Light>();
        float pico = sol != null ? (sol.color * sol.intensity).linear.maxColorComponent : 1f;
        Shader.SetGlobalFloat(CompresionSolArbolId, .91f / (1f + .19f * Mathf.Max(0f, pico - 1f)));
    }

    void ActualizarLuces(List<Light> luces, float intensidad, float frecuencia, Color colorBajo, Color colorAlto)
    {
        foreach (var luz in luces)
        {
            if (!luz.enabled) continue;
            Vector3 posicion = luz.transform.position;
            float fase = posicion.x * .71f + posicion.z * .39f;
            float pulso = Mathf.PerlinNoise(fase, reloj * frecuencia * VelocidadAnimacionLlama);
            luz.intensity = intensidad * Mathf.Lerp(.78f, 1.16f, pulso);
            luz.color = Color.Lerp(colorBajo, colorAlto, pulso);
        }
    }

    System.Random rng;
    float factorCalidad = 1, acumuladorBrasas, acumuladorHumo;
    int siguienteBrasa, siguienteHumo, siguienteColumna;

    ParticleSystem CrearSistema(string nombre, Material material, int maximo, float minTam, float maxTam, float minVida, float maxVida)
    {
        var go = new GameObject(nombre) { layer = zona.TexturaTerreno.gameObject.layer };
        go.transform.SetParent(raizParticulas.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.useAutoRandomSeed = false;
        ps.randomSeed = (uint)(317 + sistemasAmbiente.Count * 83);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = maximo;
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(minTam, maxTam);
        main.startLifetime = new ParticleSystem.MinMaxCurve(minVida, maxVida);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI*2);
        var shape = ps.shape; shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, material == humo ? 2.2f : .3f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortMode = ParticleSystemSortMode.Distance;
        sistemasAmbiente.Add(ps);
        return ps;
    }

    static void ConfigurarCaja(ParticleSystem ps, Vector3 centro, Vector3 escala, float cantidad)
    {
        ps.transform.position = centro;
        var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = escala;
        var emission = ps.emission; emission.rateOverTime = cantidad;
    }

    static void ConfigurarMovimiento(ParticleSystem ps, Vector3 minimo, Vector3 maximo, float turbulencia)
    {
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(minimo.x,maximo.x);
        velocity.y = new ParticleSystem.MinMaxCurve(minimo.y,maximo.y);
        velocity.z = new ParticleSystem.MinMaxCurve(minimo.z,maximo.z);
        var noise = ps.noise;
        noise.enabled = true; noise.strength = turbulencia; noise.frequency = .28f; noise.scrollSpeed = .065f;
        noise.quality = ParticleSystemNoiseQuality.Low;
    }

    static Gradient Gradiente(Color inicio, Color fin, float alpha)
    {
        var gradiente = new Gradient();
        gradiente.SetKeys(new[] { new GradientColorKey(inicio,0), new GradientColorKey(fin,1) },
            new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(alpha,.16f), new GradientAlphaKey(alpha*.7f,.55f), new GradientAlphaKey(0,1) });
        return gradiente;
    }

    static void ConfigurarColor(ParticleSystem ps, Color inicio, Color fin, float alpha)
    {
        var color = ps.colorOverLifetime; color.enabled = true; color.color = Gradiente(inicio,fin,alpha);
    }

    void Update()
    {
        if (zona == null || zona.ID != 1) return;
        Avanzar(Time.deltaTime);
    }

    public void Avanzar(float dt)
    {
        if (dt <= 0 || raizParticulas == null) return;
        reloj += dt;
        foreach (var material in materiales) if (material != null) material.SetFloat(RelojId,reloj);
        if (reloj >= proximaSeleccionLuces) SeleccionarLuces();
        ActualizarLuzAmbiente();
        proximaRevisionFocos -= dt;
        if (proximaRevisionFocos <= 0) { proximaRevisionFocos = 1.5f; RecalcularFocos(false); }
        EmitirFuego(dt, llamasCalidas, ranurasLlama, false, ref acumuladorLlama, ref siguienteLlama, escalasLlama);
        EmitirFuego(dt, llamasEspectrales, posEspectrales, true, ref acumuladorEspectral, ref siguienteEspectral);
        EmitirLucesErrantes(dt);
        if (focos.Count == 0) return;
        float rafaga = .84f + .16f * Mathf.Sin(reloj * .19f);
        acumuladorBrasas += dt * Mathf.Min(40, focos.Count*2.4f) * factorCalidad * rafaga;
        acumuladorHumo += dt * Mathf.Min(8, focos.Count*.34f) * factorCalidad * (.9f + .1f * Mathf.Sin(reloj * .11f));
        EmitirDesdeFocos(sistemasAmbiente[0], ref acumuladorBrasas, ref siguienteBrasa, true);
        EmitirDesdeFocos(sistemasAmbiente[1], ref acumuladorHumo, ref siguienteHumo, false);
        if (columnasHumo != null)
        {
            acumuladorColumnas += dt * Mathf.Min(108, focos.Count * 2.85f) * factorCalidad;
            EmitirDesdeFocos(columnasHumo, ref acumuladorColumnas, ref siguienteColumna, false);
        }
    }

    void EmitirLucesErrantes(float dt)
    {
        if (lucesErrantes == null || posEspectrales.Count == 0) return;
        float tasa = Mathf.Min(16, posEspectrales.Count * 4.2f) * factorCalidad * Mathf.Lerp(1, .17f, dia);
        acumuladorLucesErrantes += dt * tasa;
        int cantidad = Mathf.Min(3, Mathf.FloorToInt(acumuladorLucesErrantes));
        acumuladorLucesErrantes = Mathf.Min(1, acumuladorLucesErrantes - cantidad);
        for (int i = 0; i < cantidad; i++)
        {
            var foco = posEspectrales[siguienteLuzErrante];
            siguienteLuzErrante = (siguienteLuzErrante + 1) % posEspectrales.Count;
            float angulo = (float)azarEspectral.NextDouble() * Mathf.PI * 2;
            float radio = Mathf.Lerp(.33f, 2.25f, (float)azarEspectral.NextDouble());
            var posicion = foco + new Vector3(Mathf.Cos(angulo) * radio,
                Mathf.Lerp(.24f, 1.15f, (float)azarEspectral.NextDouble()), Mathf.Sin(angulo) * radio);
            var emision = new ParticleSystem.EmitParams
            {
                position = posicion,
                startColor = new Color((float)azarEspectral.NextDouble(), (float)azarEspectral.NextDouble(), 1f, 1f),
            };
            lucesErrantes.Emit(emision, 1);
        }
    }

    void EmitirDesdeFocos(ParticleSystem ps, ref float acumulador, ref int siguiente, bool esBrasa)
    {
        // Limita la recuperacion tras un frame lento; no crea rafagas al volver al mapa.
        int cantidad = Mathf.Min(6, Mathf.FloorToInt(acumulador));
        acumulador = Mathf.Min(1, acumulador-cantidad);
        for (int i=0; i<cantidad; i++)
        {
            Vector3 posicion = focos[siguiente];
            siguiente = (siguiente + 1) % focos.Count;
            posicion += new Vector3(((float)rng.NextDouble()-.5f)*.34f, esBrasa ? .14f : .29f,
                ((float)rng.NextDouble()-.5f)*.34f);
            ps.Emit(new ParticleSystem.EmitParams { position = posicion },1);
        }
    }

    void OnDisable()
    {
        if (raizLuces != null) raizLuces.SetActive(false);
        if (fondo != null) fondo.gameObject.SetActive(false);
        if (raizParticulas == null) return;
        foreach (var ps in sistemasAmbiente)
            if (ps != null) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        acumuladorBrasas = acumuladorHumo = acumuladorColumnas = acumuladorLlama = acumuladorEspectral = acumuladorLucesErrantes = 0;
    }

    void OnEnable()
    {
        if (raizLuces != null) raizLuces.SetActive(true);
        if (fondo != null) fondo.gameObject.SetActive(true);
        foreach (var ps in sistemasAmbiente) if (ps != null) ps.Play(false);
        ReponerResplandores();
    }

    void OnDestroy()
    {
        RestaurarEmisores();
        if (mallaLecho != null) { if (Application.isPlaying) Destroy(mallaLecho); else DestroyImmediate(mallaLecho); }
        if (raizParticulas != null) { if (Application.isPlaying) Destroy(raizParticulas); else DestroyImmediate(raizParticulas); }
        if (raizLuces != null) { if (Application.isPlaying) Destroy(raizLuces); else DestroyImmediate(raizLuces); }
        if (fondo != null) { if (Application.isPlaying) Destroy(fondo.gameObject); else DestroyImmediate(fondo.gameObject); }
        foreach (var material in materiales)
            if (material != null) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); }
    }
}
