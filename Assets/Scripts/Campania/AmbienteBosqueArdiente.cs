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
    readonly Dictionary<Light, bool> lucesLlamasOriginales = new Dictionary<Light, bool>();
    Bounds areaFuego, terrenoFocos;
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
    // Focos de incendio que crecen (FocosIncendioBosque): llamas en el borde, más chicas adentro y suelo quemado.
    ParticleSystem llamasFocos;
    readonly List<Vector3> ranurasFocos = new List<Vector3>(512);
    readonly List<float> escalasFocos = new List<float>(512);
    readonly List<Vector3> humoFocos = new List<Vector3>(48);
    readonly List<Vector3> halosFocos = new List<Vector3>(96);
    readonly List<Material> suelos = new List<Material>(2);
    readonly Dictionary<long, float> alturasFocos = new Dictionary<long, float>(1024);
    readonly Vector4[] datosSuelo = new Vector4[FocosIncendioBosque.MaxFocos];
    readonly Vector4[] crecimientoSuelo = new Vector4[FocosIncendioBosque.MaxFocos];
    readonly Vector4[] formaSuelo = new Vector4[FocosIncendioBosque.MaxFocos];
    float acumuladorFocos, acumuladorBrasasFocos, acumuladorHumoFocos;
    int siguienteFocoLlama, siguienteBrasaFocos, siguienteHumoFocos, versionFocos = -1;
    const float RadioNodoFoco = .95f, MargenCaminoFoco = .28f;
    // Más lenguas en el frente que avanza. El interior queda abierto para leer la ceniza.
    const float PasoBordeFoco = .32f, PasoInteriorFoco = .58f;
    static readonly int FocosQuemadosId = Shader.PropertyToID("_FocosQuemados");
    static readonly int CantidadFocosQuemadosId = Shader.PropertyToID("_CantidadFocosQuemados");
    static readonly int FocosCrecimientoId = Shader.PropertyToID("_FocosCrecimiento");
    static readonly int FocosFormaId = Shader.PropertyToID("_FocosForma");
    // Lenguas cálidas: cada ranura es una porción de la emisión; las llamas grandes ocupan más ranuras.
    readonly List<Vector3> ranurasLlama = new List<Vector3>(384);
    readonly List<float> escalasLlama = new List<float>(384);
    readonly List<float> tamanosMancha = new List<float>(48);
    readonly List<Vector3> posNodos = new List<Vector3>(64);
    readonly List<(Vector3 a, Vector3 b, float radio)> tramosFuego = new List<(Vector3, Vector3, float)>();
    readonly List<Vector3> extremosFuego = new List<Vector3>(48);
    readonly List<Vector3> frenteDelFondo = new List<Vector3>(120);
    readonly List<Vector3> lenguasMancha = new List<Vector3>(16);
    readonly List<Vector3> lenguasCandidatas = new List<Vector3>(16);
    const float MargenFuego = 1.10f; // Margen XZ del billboard, su deriva y el halo de suelo.
    const float RadioNodo = 1.05f;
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
    const float EscalaHumoIncendios = .90f;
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
        // Las alturas y el trazado de una partida anterior no se reutilizan al cargar.
        ambiente.PrepararCoro(atributos.GetComponent<MapDecorator>());
        ambiente.alturasFocos.Clear();
        ambiente.llamasPorFoco.Clear();
        ambiente.focosEnsamblados = -1;
        ambiente.proximoRearmadoFocos = 0f;
        if (ambiente.llamasFocos != null) ambiente.llamasFocos.Clear(false);
        FocosIncendioBosque.AsegurarIniciados();
        ambiente.versionFocos = -1;
        ambiente.fondo = FondoBosqueArdiente.Preparar(atributos, ambiente.transform);
        ambiente.climaListo = false;
        ambiente.LeerClimaBosque(0f);
        ambiente.ActualizarLuzAmbiente();
        ambiente.ActualizarClimaBosque(0f);
    }

    // El halo se hornea solo al cambiar la distribución de las llamas decorativas.
    // Los focos que avanzan en campaña conservan su propia máscara y su ritmo.
    Texture2D mapaCalor;
    internal bool HayLlamaCerca(Vector3 pie, float radio)
    {
        float r2 = radio * radio;
        foreach (var p in posEspectrales)
            if ((p.x-pie.x)*(p.x-pie.x) + (p.z-pie.z)*(p.z-pie.z) < r2) return true;
        foreach (var p in ranurasLlama)
            if ((p.x-pie.x)*(p.x-pie.x) + (p.z-pie.z)*(p.z-pie.z) < r2) return true;
        return false;
    }

    void ReflejarFuegoEnSuelo()
    {
        if (suelos.Count==0 || zona.TexturaTerreno==null) return;
        var b=zona.TexturaTerreno.bounds;
        const int ancho=384, alto=192;
        if (mapaCalor==null)
            mapaCalor=new Texture2D(ancho,alto,TextureFormat.R8,false,true)
                { name="Calor de las llamas", wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave };
        var datos=mapaCalor.GetRawTextureData<byte>();
        for (int k=0;k<datos.Length;k++) datos[k]=0;
        var area=new Vector4(b.min.x-5,b.min.z-5,1/(b.size.x+10),1/(b.size.z+16));
        float sx=area.z*ancho, sz=area.w*alto;
        var visitados=new HashSet<Vector3>();
        for(int k=0;k<ranurasLlama.Count;k++)
        {
            var p=ranurasLlama[k];
            if(!visitados.Add(p)) continue;
            float cx=(p.x-area.x)*sx, cz=(p.z-area.y)*sz;
            float radio=.62f+Mathf.Min(1.8f,escalasLlama[k])*1.86f;
            float rx=radio*sx, rz=radio*sz;
            for(int y=Mathf.Max(0,(int)(cz-rz));y<alto && y<cz+rz;y++)
            for(int x=Mathf.Max(0,(int)(cx-rx));x<ancho && x<cx+rx;x++)
            {
                float dx=(x+.5f-cx)/rx, dz=(y+.5f-cz)/rz;
                float l=Mathf.Max(0,1-dx*dx-dz*dz);
                int pos=y*ancho+x;
                datos[pos]=(byte)Mathf.Max(datos[pos],l*l*255);
            }
        }
        mapaCalor.Apply(false,false);
        foreach(var material in suelos)
        {
            if(material==null || !material.HasProperty("_MapaCalor")) continue;
            material.SetTexture("_MapaCalor",mapaCalor);
            material.SetVector("_AreaCalor",area);
        }
    }


    Mesh brumaMapa;
    Material materialBruma;
    Material materialNieblaClima;
    MeshRenderer velos;

    // Un solo lote ordenado desde el horizonte. La deriva se calcula en el shader.
    void DistribuirBruma(MapDecorator decorador)
    {
        if (raizParticulas == null || decorador == null || zona.TexturaTerreno == null) return;
        if (velos == null)
        {
            var shader = Resources.Load<Shader>("BosqueArdienteBruma");
            if (shader == null || !shader.isSupported) return;
            materialBruma = CrearMaterial(shader, "Bruma y contraluz", 0);
            materialNieblaClima = CrearMaterial(shader, "Niebla del bosque", 0);
            // Tras las sombras blob transparentes del suelo, sin escribir profundidad.
            materialNieblaClima.renderQueue = (int)RenderQueue.Transparent + 5;
            var go = new GameObject("Bruma entre las arboledas") { layer = zona.TexturaTerreno.gameObject.layer };
            go.transform.SetParent(raizParticulas.transform,false);
            brumaMapa = new Mesh { name = "Bancos de bruma", hideFlags = HideFlags.DontSave };
            go.AddComponent<MeshFilter>().sharedMesh = brumaMapa;
            velos = go.AddComponent<MeshRenderer>();
            velos.sharedMaterials = new[] { materialBruma, materialNieblaClima };
            velos.shadowCastingMode = ShadowCastingMode.Off;
            velos.receiveShadows = false;
        }
        var b = zona.TexturaTerreno.bounds;
        var azar = new System.Random(decorador.GetReliefSeed() ^ 0x146f);
        float Entre(float a,float c) => Mathf.Lerp(a,c,(float)azar.NextDouble());
        var bancos = new List<(Vector3 centro,float ancho,float alto,float fase,float calor)>();
        int cantidad = GraphicsQuality.PickInt(17,31,48);
        for (int i=0; i<cantidad; i++)
        {
            float x=Entre(-.08f,.51f);
            float z=Entre(.69f,1.035f);
            var punto = new Vector3(b.min.x+b.size.x*x,b.center.y,b.min.z+b.size.z*z);
            if (!decorador.TrySampleTerrainMesh(punto,out var pie)) continue;
            float altura = Entre(.38f,1.08f) * 1.10f;
            bancos.Add((pie+Vector3.up*altura,Entre(5.6f,13f),Entre(.92f,2.85f),Entre(0,1),0));
        }
        int paso = GraphicsQuality.Current.IsLow ? 7 : 4;
        for (int i=1;i<frenteDelFondo.Count;i+=paso)
        {
            var pie=frenteDelFondo[i];
            bancos.Add((pie+Vector3.up*.39f,Entre(3f,5.5f),Entre(2.2f,3.8f),Entre(0,1),1));
            if (i%3!=0) bancos.Add((pie+Vector3.up*1.68f+Vector3.right*.63f,
                Entre(2.5f,4.2f),Entre(4.8f,7.4f),Entre(0,1),2));
        }
        foreach (var pie in focos)
            bancos.Add((pie+Vector3.up*.30f,2.45f,1.84f,Entre(0,1),1));
        // Las capas bajas se activan con niebla o lluvia. El sol atraviesa los claros altos.
        int capas=GraphicsQuality.PickInt(26,46,68);
        for(int i=0;i<capas;i++)
        {
            var punto=new Vector3(Entre(b.min.x,b.max.x),b.center.y,Entre(b.min.z,b.max.z));
            if(!decorador.TrySampleTerrainMesh(punto,out var pie)) continue;
            bancos.Add((pie+Vector3.up*(Entre(.45f,1.18f)*1.10f),Entre(8,16),Entre(1.5f,3.8f),Entre(0,1),3));
            if(i%3==0) bancos.Add((pie+Vector3.up*3.2f,Entre(1.6f,3.8f),Entre(7,11),Entre(0,1),4));
        }
        // La niebla usa un velo propio, estratificado en cobertura, sin cambiar los bancos de lluvia o calor.
        int columnasNiebla = GraphicsQuality.PickInt(7,9,11);
        int filasNiebla = GraphicsQuality.PickInt(5,7,9);
        for (int z=0; z<filasNiebla; z++)
        for (int x=0; x<columnasNiebla; x++)
        {
            var punto = new Vector3(b.min.x+b.size.x*(x+Entre(.38f,.62f))/columnasNiebla,
                b.center.y,b.min.z+b.size.z*(z+Entre(.38f,.62f))/filasNiebla);
            if (!decorador.TrySampleTerrainMesh(punto,out var pie)) continue;
            float alto=Entre(9.5f,10.5f);
            bancos.Add((pie+Vector3.up*Entre(1.25f,2.05f),alto*Entre(1.28f,1.38f),alto,Entre(0,1),5));
        }
        // Dos claros anclados al relieve. Usan la misma malla y el mismo sol que el bosque.
        var salida = zona.SalidaBosque;
        if (salida.z > 0)
        {
            var ejeSol = new Vector3(.74f,1,.28f);
            for (int i=0; i<2; i++)
            {
                float dx = salida.z*(i==0 ? .225f : .408f);
                float z = ValleSalidaBosque.Eje(salida,dx)+(i==0 ? 1.35f : -2.55f);
                var punto = new Vector3(salida.x+dx,b.center.y,z);
                if (!decorador.TrySampleTerrainMesh(punto,out var pie)) continue;
                bancos.Add((pie+ejeSol*3.45f,i==0 ? 5.6f : 4.35f,8.8f,Entre(0,1),6));
            }
        }
        bancos.Sort((a,c)=>c.centro.z.CompareTo(a.centro.z));
        var vertices = new List<Vector3>(4*bancos.Count);
        var uv = new List<Vector4>(4*bancos.Count);
        var indices = new List<int>(6*bancos.Count);
        var indicesNiebla = new List<int>(6*columnasNiebla*filasNiebla);
        foreach (var banco in bancos)
        {
            int k=vertices.Count;
            for (int j=0;j<4;j++)
            {
                float u=j==0 || j==3 ? 0 : 1, v=j<2 ? 0 : 1;
                var eje = banco.calor==5 ? new Vector3(.04f,.88f,.46f) : (banco.calor==4 || banco.calor==6) ? new Vector3(.74f,1,.28f) : banco.calor==0 || banco.calor==3 ? new Vector3(.17f,.76f,.57f) :
                    banco.calor>1 ? new Vector3(.43f,1,0) : new Vector3(0,.90f,.30f);
                var p=banco.centro+Vector3.right*((u-.5f)*banco.ancho)+eje*((v-.5f)*banco.alto);
                vertices.Add(velos.transform.InverseTransformPoint(p));
                uv.Add(new Vector4(u,v,banco.fase,banco.calor));
            }
            var lote = banco.calor==5 ? indicesNiebla : indices;
            lote.Add(k); lote.Add(k+2); lote.Add(k+1);
            lote.Add(k); lote.Add(k+3); lote.Add(k+2);
        }
        brumaMapa.Clear();
        brumaMapa.SetVertices(vertices);
        brumaMapa.SetUVs(0,uv);
        brumaMapa.subMeshCount=2;
        brumaMapa.SetTriangles(indices,0);
        brumaMapa.SetTriangles(indicesNiebla,1);
        velos.enabled=isActiveAndEnabled;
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
            sistemaResplandor = CrearSistema("Resplandor del fuego sobre el suelo", resplandor, 256, 1.5f, 2.2f, 100000, 100000);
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
            EmitirHalo(posEspectrales[i], Mathf.Min(MargenFuego * 2f, 2.28f * calidad * EscalaLlama), .62f, true, azar);
        for (int i = 0; i < focos.Count; i++)
        {
            float tam = (1.43f + (float)azar.NextDouble() * .60f) * calidad * EscalaLlama;
            if (i < tamanosMancha.Count) tam *= tamanosMancha[i];
            EmitirHalo(focos[i], Mathf.Min(MargenFuego * 2f, tam),
                .52f + (float)azar.NextDouble() * .10f, false, azar);
        }
        foreach (var extremo in extremosFuego)
            EmitirHalo(extremo, 1.48f * calidad, .34f, false, azar);
        for (int i = 3; i < frenteDelFondo.Count - 3; i += 7)
            EmitirHalo(frenteDelFondo[i], 1.58f * calidad, .32f, false, azar);
        // Al final: así los halos de arriba conservan su fase cuando los focos crecen.
        foreach (var halo in halosFocos)
            EmitirHalo(halo, (1.15f + (float)azar.NextDouble() * .35f) * calidad, .26f, false, azar);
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
            anterior.SetVector("_SalidaBosque", zona.SalidaBosque);
            anterior.SetFloat("_UsarTextura", conservarTextura ? 1 : 0);
            anterior.SetVector("_OrigenTerreno", zona.TexturaTerreno.bounds.center);
            return;
        }
        var material = CrearMaterial(shader, "Suelo carbonizado", 0);
        material.SetVector("_SalidaBosque", zona.SalidaBosque);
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
        suelos.Add(material);
    }

    readonly List<ParticleSystem> emisoresLlama = new List<ParticleSystem>();
    readonly List<ParticleSystem> emisoresEspectrales = new List<ParticleSystem>();
    readonly List<Vector3> posEspectrales = new List<Vector3>(8);

    int firmaFocos, firmaEntradaFocos;
    float proximaRevisionFocos;


    void RecolectarFocos(GameObject raiz)
    {
        foreach (var ps in raiz.GetComponentsInChildren<ParticleSystem>(true))
        {
            // El VFX propio del nodo sigue bajo el control de Nodo.SincronizarVFXPersistentes.
            if (OmitirEmisor(ps.transform) || ps.GetComponentInParent<Nodo>(true) != null
                || !ps.TryGetComponent(out ParticleSystemRenderer renderer)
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
            if (llamasCalidas != null) OcultarEmisor(renderer);
            if (humoOriginal || !dentro) continue;
            // La llama del prefab queda reemplazada: sus luces duplicaban las del bosque (SeleccionarLuces).
            if (llamasCalidas != null) ApagarLucesDeLlama(ps.transform);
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
        var decorador = zona.GetComponent<MapDecorator>();
        int firma = decorador != null ? decorador.RecolectarTramosParaFuego(tramosFuego) : 0;
        posNodos.Clear();
        foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (nodo.gameObject.scene != zona.gameObject.scene) continue;
            posNodos.Add(nodo.transform.position);
            firma = MezclarPosicion(firma, nodo.transform.position);
        }
        firmaTrazado = firma; // solo caminos y nodos: lo usan las llamas de los focos de incendio
        // Si caminos, nodos y emisores encendidos no cambiaron, no se rehace nada (buscar apoyo hace raycasts).
        bool lluvia = CampaignManager.Instance != null && CampaignManager.Instance.intTipoClima == 3;
        firma = unchecked(firma * 31 + (lluvia ? 1 : 0));
        int firmaEntrada = firma;
        foreach (var emisor in emisoresLlama)
            if (EmisorActivo(emisor)) firmaEntrada = MezclarPosicion(firmaEntrada, emisor.transform.position);
        foreach (var emisor in emisoresEspectrales)
            if (EmisorActivo(emisor)) firmaEntrada = MezclarPosicion(firmaEntrada, emisor.transform.position);
        if (!forzar && firmaEntrada == firmaEntradaFocos) return;
        firmaEntradaFocos = firmaEntrada;
        UnityEngine.Profiling.Profiler.BeginSample("Bosque.RehacerLlamasAdorno");
        try { RehacerFocosAdorno(decorador, firma, forzar); }
        finally { UnityEngine.Profiling.Profiler.EndSample(); }
    }

    void RehacerFocosAdorno(MapDecorator decorador, int firma, bool forzar)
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

        ReducirIncendiosAmbientales();
        for (int i = focos.Count - 1; i >= 0; i--)
        {
            if (BuscarApoyoLibre(focos[i], decorador, out var apoyo)) focos[i] = apoyo;
            else
            {
                focos.RemoveAt(i);
                pesosFocos.RemoveAt(i);
            }
        }
        for (int i = posEspectrales.Count - 1; i >= 0; i--)
        {
            if (BuscarApoyoLibre(posEspectrales[i], decorador, out var apoyo)) posEspectrales[i] = apoyo;
            else posEspectrales.RemoveAt(i);
        }
        SembrarFuegoFrio(decorador);
        firma = unchecked(firma * 31 + focos.Count * 7 + posEspectrales.Count * 13);
        foreach (var posicion in focos) firma = MezclarPosicion(firma, posicion);
        foreach (var posicion in posEspectrales) firma = MezclarPosicion(firma, posicion);
        if (!forzar && firma == firmaFocos) return;
        firmaFocos = firma;
        // No deja partículas antiguas sobre un trazado que acaba de cambiar.
        if (llamasCalidas != null) llamasCalidas.Clear(false);
        if (llamasEspectrales != null) llamasEspectrales.Clear(false);
        siguienteBrasa = siguienteHumo = siguienteColumna = 0;
        siguienteLlama = siguienteEspectral = siguienteLuzErrante = 0;
        if (llamasCalidas != null) ActualizarLechos();
        ArmarManchas(decorador);
        ArmarFrenteDelFondo(decorador);
        EsparcirRescoldos(decorador);
        ReflejarFuegoEnSuelo();
        DistribuirBruma(decorador);
        ReponerResplandores();
        PrepararIluminacion();
    }

    internal void RevisarTrazadoFuego() => proximaRevisionFocos = 0f;

    // Pequeños restos de incendio entre los troncos. No generan peligro ni afectan el guardado.
    readonly List<Vector3> rescoldos = new List<Vector3>(112);
    void EsparcirRescoldos(MapDecorator decorador)
    {
        rescoldos.Clear();
        if (decorador == null || (CampaignManager.Instance != null && CampaignManager.Instance.intTipoClima == 3)) return;
        var azar = new System.Random(78147);
        int densidad = GraphicsQuality.PickInt(36, 64, 88);
        int columnas = Mathf.CeilToInt(Mathf.Sqrt(densidad * 2.5f));
        int filas = Mathf.CeilToInt((float)densidad / columnas);
        var b = terrenoFocos;
        for (int j = 0; j < filas; j++)
        for (int i = 0; i < columnas; i++)
        {
            var p = new Vector3(Mathf.Lerp(b.min.x+1,b.max.x-1,(i+.11f+.78f*Hash01(i+1,j+71))/columnas),
                b.center.y, Mathf.Lerp(b.min.z+1,b.max.z-2,(j+.10f+.8f*Hash01(j+14,i+3))/filas));
            if (!PasaExclusionFuego(p) || !decorador.TrySampleSurface(p,out var pie,out _)) continue;
            float escala = Mathf.Lerp(.50f,.92f,Hash01(i+29,j+15));
            rescoldos.Add(pie);
            AgregarLengua(pie, escala, azar);
            if (Hash01(i+18,j+7) < .48f) continue;
            var vecino = p + new Vector3(.24f+Hash01(i,j+8)*.28f,0,.36f*Hash01(j,i+8)-.18f);
            if (PasaExclusionFuego(vecino) && decorador.TrySampleSurface(vecino,out var apoyo,out _))
                AgregarLengua(apoyo,escala*.76f,azar);
        }
    }

    void ArmarManchas(MapDecorator decorador)
    {
        ranurasLlama.Clear();
        escalasLlama.Clear();
        tamanosMancha.Clear();
        extremosFuego.Clear();
        foreach (var foco in focos)
        {
            var azar = new System.Random(unchecked(Mathf.RoundToInt(foco.x * 12f) * 73856093
                ^ Mathf.RoundToInt(foco.z * 12f) * 19349663));
            double tipo = azar.NextDouble();
            bool larga = tipo > .73;
            float giro = (float)azar.NextDouble() * Mathf.PI;
            float fase = (float)azar.NextDouble() * Mathf.PI * 2f;
            int pasos = larga ? azar.Next(4, 7) : tipo > .25 ? 2 : 1;
            float espacio = larga ? .38f : .35f;
            lenguasMancha.Clear();
            lenguasMancha.Add(foco);

            // Prueba otros ejes si el primero cortaría la línea de fuego cerca de una ruta.
            for (int intento = 0; intento < (larga ? 4 : 2); intento++)
            {
                float angulo = giro + intento * Mathf.PI / 4f;
                var eje = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
                var lado = new Vector3(-eje.z, 0f, eje.x);
                lenguasCandidatas.Clear();
                for (int signo = -1; signo <= 1; signo += 2)
                for (int paso = 1; paso <= pasos; paso++)
                {
                    float tramo = paso * espacio + Mathf.Sin(paso * 2.3f + fase) * .055f;
                    float quiebre = Mathf.Sin(paso * .68f + fase * signo) * Mathf.Min(.32f, paso * .11f);
                    var p = foco + eje * (signo * tramo) + lado * quiebre;
                    if (!ProbarApoyo(p, decorador, out var apoyo)) break;
                    lenguasCandidatas.Add(apoyo);
                }
                if (lenguasCandidatas.Count + 1 <= lenguasMancha.Count) continue;
                lenguasMancha.RemoveRange(1, lenguasMancha.Count - 1);
                lenguasMancha.AddRange(lenguasCandidatas);
                if (lenguasCandidatas.Count == 2 * pasos) break;
            }

            AgregarLengua(foco, Mathf.Lerp(.82f, 1.08f, (float)azar.NextDouble()), azar);
            Vector3 anterior = foco;
            for (int i = 1; i < lenguasMancha.Count; i++)
            {
                Vector3 punto = lenguasMancha[i];
                float escala = Mathf.Lerp(.56f, 1.02f, (float)azar.NextDouble());
                AgregarLengua(punto, escala, azar);
                if (larga)
                {
                    // Las lenguas bajas unen las altas sin agrandar sus partículas.
                    Vector3 vecino = (punto - anterior).sqrMagnitude < .55f * .55f ? anterior : foco;
                    if (ProbarApoyo(Vector3.Lerp(vecino, punto, .54f), decorador, out var enlace))
                        AgregarLengua(enlace, Mathf.Lerp(.55f, .77f, (float)azar.NextDouble()), azar);
                }
                anterior = punto;
            }
            tamanosMancha.Add(lenguasMancha.Count > 3 ? 1.14f : .96f);
            if (larga && lenguasMancha.Count > 4)
                for (int i = 1; i < lenguasMancha.Count; i++)
                    if ((lenguasMancha[i] - foco).sqrMagnitude > 1.6f && (i % 3) == 0)
                        extremosFuego.Add(lenguasMancha[i]);
        }
    }

    void ArmarFrenteDelFondo(MapDecorator decorador)
    {
        frenteDelFondo.Clear();
        if (decorador == null || zona.TexturaTerreno == null) return;

        var terreno = zona.TexturaTerreno.bounds;
        float longitud = Mathf.Min(terreno.size.x * .40f, 23f);
        float inicio = Mathf.Lerp(terreno.min.x, terreno.max.x, .43f) - longitud * .5f;
        float pared = FondoBosqueArdiente.PosicionParedHumoZ(terreno);
        int pasos = Mathf.CeilToInt(longitud / .31f);
        if (pasos < 12) return;

        // La franja de árboles a contraluz está justo delante de la pared.
        for (int fila = 0; fila < 4; fila++)
        {
            lenguasCandidatas.Clear();
            for (int paso = 0; paso <= pasos; paso++)
            {
                float t = paso / (float)pasos;
                float irregularidad = Mathf.PerlinNoise(t * 11f, 21.65f) - .5f;
                float z = pared - (1.16f + fila * .37f)
                    + Mathf.Sin(t * Mathf.PI * 2.1f - .7f) * .30f + irregularidad * .76f;
                float x = inicio + t * longitud + (Mathf.PerlinNoise(paso * .74f, 5.41f) - .5f) * .29f;
                var posicion = new Vector3(x, terreno.center.y, Mathf.Min(z, pared - .42f));
                if (!PasaExclusionFuego(posicion) || !decorador.TrySampleSurface(posicion, out var apoyo, out _))
                {
                    lenguasCandidatas.Clear();
                    continue;
                }

                lenguasCandidatas.Add(apoyo);
                if (lenguasCandidatas.Count > frenteDelFondo.Count)
                {
                    frenteDelFondo.Clear();
                    frenteDelFondo.AddRange(lenguasCandidatas);
                }
            }
            if (frenteDelFondo.Count >= pasos * .92f) break;
        }

        if (frenteDelFondo.Count < pasos * .40f)
        {
            frenteDelFondo.Clear();
            return;
        }

        var azar = new System.Random(decorador.GetReliefSeed() ^ 0x16a93c);
        bool pausa = false;
        for (int i = 0; i < frenteDelFondo.Count; i++)
        {
            float fuerza = Mathf.PerlinNoise(i * .158f, 13.5f);
            if (!pausa && fuerza < .48f && azar.NextDouble() < .42)
            {
                pausa = true;
                continue;
            }
            pausa = false;
            float borde = Mathf.SmoothStep(0f, 1f, Mathf.Min(i, frenteDelFondo.Count - 1 - i) / 7f);
            float variacion = Mathf.Clamp01(fuerza * .69f + (float)azar.NextDouble() * .40f);
            float escala = Mathf.Lerp(.30f, Mathf.Lerp(.44f, 1.56f, variacion), borde);
            escala *= Mathf.Lerp(.64f,1.32f,Mathf.PerlinNoise(i*.092f,6.71f));
            AgregarLengua(frenteDelFondo[i], escala, azar);
        }
    }

    bool PasaExclusionFuego(Vector3 posicion)
    {
        if (zona != null && ValleSalidaBosque.Despejar(zona.SalidaBosque, posicion)) return false;
        float radioNodo = RadioNodo + MargenFuego;
        foreach (var nodo in posNodos)
        {
            float x = nodo.x - posicion.x, z = nodo.z - posicion.z;
            if (x * x + z * z < radioNodo * radioNodo) return false;
        }
        foreach (var tramo in tramosFuego)
        {
            float radio = tramo.radio + MargenFuego;
            if (MapDecorator.DistSegXZSqr(posicion, tramo.a, tramo.b) < radio * radio) return false;
        }
        return true;
    }

    bool BuscarApoyoLibre(Vector3 centro, MapDecorator decorador, out Vector3 apoyo)
    {
        if (ProbarApoyo(centro, decorador, out apoyo)) return true;
        for (int radio = 1; radio <= 3; radio++)
        for (int i = 0; i < 8; i++)
        {
            float angulo = i * Mathf.PI / 4f + radio * .31f;
            var p = centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * (.64f * radio);
            if (ProbarApoyo(p, decorador, out apoyo)) return true;
        }
        return false;
    }

    bool ProbarApoyo(Vector3 posicion, MapDecorator decorador, out Vector3 apoyo)
    {
        apoyo = posicion;
        return DentroDelBosque(posicion) && PasaExclusionFuego(posicion) &&
            (decorador == null || decorador.TrySampleSurface(posicion, out apoyo, out _));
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

    void ReducirIncendiosAmbientales()
    {
        int reduccionAnterior = Mathf.RoundToInt(focos.Count * .10f);
        int cantidadAnterior = focos.Count - reduccionAnterior + posEspectrales.Count;
        int segundaReduccion = Mathf.RoundToInt(cantidadAnterior * .10f);
        // Tercera baja del 10% (pedido 2026-12-10), sobre lo que quedaba: ya solo en calidad baja.
        int terceraReduccion = GraphicsQuality.PickInt(1, 0, 0) * Mathf.RoundToInt((focos.Count - reduccionAnterior - segundaReduccion) * .10f);
        int porRetirar = Mathf.Min(focos.Count, reduccionAnterior + segundaReduccion + terceraReduccion);
        for (int i = 0; i < porRetirar; i++)
        {
            int candidato = 0;
            float mejorPrioridad = float.PositiveInfinity;
            for (int j = 0; j < focos.Count; j++)
            {
                Vector3 foco = focos[j];
                float prioridad = pesosFocos[j] +
                    Mathf.PerlinNoise(foco.x * 3.7f + 42.4f, foco.z * 3.7f + 13.2f);
                if (prioridad >= mejorPrioridad) continue;
                candidato = j;
                mejorPrioridad = prioridad;
            }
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
        var shader = Resources.Load<Shader>("BosqueArdienteFuegoMapa");
        if (shader == null || !shader.isSupported) shader = Resources.Load<Shader>("BosqueArdienteFuego");
        if (shader == null || !shader.isSupported) return;
        llamasCalidas = CrearLlamas(shader, false);
        llamasEspectrales = CrearLlamas(shader, true);
        llamasFocos = CrearLlamas(shader, false);
        llamasFocos.gameObject.name = "Partículas de focos de incendio";
        var principalFocos = llamasFocos.main;
        principalFocos.maxParticles = 3000; // más lenguas desde 2026-12-10
    }

    const float RitmoFuegoFurioso = 1.55f * .90f;
    const float AumentoTamanoFuegoFurioso = .32f;
    const float SegundosNormalizarFuego = .55f;
    static readonly int BrilloLlamaId = Shader.PropertyToID("_BrilloLlama");
    float relojFuego;
    readonly List<Material> materialesFuego = new List<Material>();

    ParticleSystem CrearLlamas(Shader shader, bool espectral)
    {
        string nombre = espectral ? "Partículas de fuego espectral" : "Partículas de incendio";
        var material = CrearMaterial(shader, nombre, 0);
        material.SetFloat("_Espectral", espectral ? 1 : 0);
        material.SetFloat("_RitmoLlama", RitmoLlama);
        if (!espectral) materialesFuego.Add(material);
        else if (material.HasProperty(BrilloLlamaId)) material.SetFloat(BrilloLlamaId, .86f);
        // Flipbook "Flame03" de Unity Technologies (licencia CC0). Solo para las llamas cálidas.
        var flipbook = espectral ? null : Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
        if (flipbook != null)
        {
            material.SetTexture("_Flipbook", flipbook);
            material.SetFloat("_UsarFlipbook", 1);
            llamasConFlipbook = true;
        }
        var sistema = CrearSistema(nombre, material, espectral ? GraphicsQuality.PickInt(210, 340, 460) : 2900, 1, 1, .34f, .67f);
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
        float furia = espectral ? 0f : climaBosque.x;
        float ritmo = RitmoLlama * Mathf.Lerp(1f, RitmoFuegoFurioso, furia);
        float tasa = (espectral ? 27f : escalas != null ? 7.3f : 33f) * ritmo * (1f + .18f * furia) * Mathf.Lerp(.67f, 1f, factorCalidad);
        acumulador += dt * posiciones.Count * tasa;
        int cantidad = Mathf.Min(64, Mathf.FloorToInt(acumulador));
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
            if (!espectral && llamasConFlipbook) { ancho *= 1.16f; altura *= 1.40f + .28f * azar; }
            float anchoLecho = (espectral ? .18f : .29f) * EscalaLlama;
            float escalaClima = 1f + AumentoTamanoFuegoFurioso * furia;
            float salida = ((float)rng.NextDouble() - .5f) * anchoLecho * vigor * escalaClima;
            float deriva = Mathf.Lerp(.045f, .11f, (float)rng.NextDouble());
            float subida = Mathf.Lerp(.34f, .58f, (float)rng.NextDouble()) * vigor * escalaClima;
            var parametros = new ParticleSystem.EmitParams
            {
                // El flipbook sube más su centro para que las llamas grandes no queden hundidas en el suelo.
                position = foco + new Vector3(salida, (espectral ? .09f : .048f) * EscalaLlama + altura * escalaClima * (escalas != null ? .31f : .22f),
                    ((float)rng.NextDouble() - .5f) * anchoLecho * .53f),
                velocity = new Vector3(Viento.x * deriva + salida * .09f, subida, Viento.y * deriva) * (ritmo * EscalaLlama),
                startSize3D = new Vector3(ancho, altura, 1f),
                startLifetime = Mathf.Lerp(.30f,.65f,(float)rng.NextDouble()) * (espectral ? 1.17f : 1f) / ritmo,
                startColor = new Color(variacion * .82f + azar * .09f, 1, 1, Mathf.Lerp(.73f, 1f, vigor * escalaClima))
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

    void ApagarLucesDeLlama(Transform emisor)
    {
        for (int i = 0; i < emisor.childCount; i++)
        {
            if (!emisor.GetChild(i).TryGetComponent(out Light luz) || luz.type != LightType.Point) continue;
            if (!lucesLlamasOriginales.ContainsKey(luz)) lucesLlamasOriginales.Add(luz, luz.enabled);
            luz.enabled = false;
        }
    }

    void RestaurarEmisores()
    {
        foreach (var par in lucesLlamasOriginales)
            if (par.Key != null) par.Key.enabled = par.Value;
        lucesLlamasOriginales.Clear();
        nodosConFuegoOculto.Clear();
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
        // Los focos de campaña pueden nacer más allá de los nodos extremos.
        terrenoFocos = zona.TexturaTerreno.bounds;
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


    void PrepararAtmosfera()
    {
        if (raizParticulas != null || humo == null || zona.TexturaTerreno == null) return;
        raizParticulas = new GameObject("Atmosfera Bosque Ardiente (Runtime)");
        // La raiz del mapa tiene escala no uniforme; los tamaños de atmosfera son de mundo.
        raizParticulas.transform.SetParent(transform, true);
        var bounds = zona.TexturaTerreno.bounds;
        float factor = GraphicsQuality.Pick(.45f, .7f, 1f);
        var chispas = CrearSistema("Brasas de los incendios", brasa, 180, .028f, .072f, 2.4f, 4.4f);
        var humoLocal = CrearSistema("Humo que deriva entre arboles", humo, 50, .55f * EscalaHumoIncendios, 1.15f * EscalaHumoIncendios, 3.5f, 6);
        // El humo se eleva en la base y el viento lo inclina a medida que sube.
        var columnas = CrearSistema("Columnas de humo de los incendios", humoDenso, Mathf.RoundToInt(850 * factor), .55f * EscalaHumoIncendios, .97f * EscalaHumoIncendios, 5.2f, 7.5f);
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

    // Noche del bosque un 15% mas oscura (color de la luz nocturna y luz ambiente).
    const float OscuridadNocheExtra = .85f;

    void PrepararIluminacion()
    {
        if (!iluminacionPreparada)
        {
            iluminacionPreparada = true;
            solBosque = GetComponentInChildren<SunController>(true);
            if (solBosque != null)
            {
                solBosque.dawnColor = new Color(1f, .78f, .56f);
                solBosque.nightColor = Color.Lerp(solBosque.nightColor, new Color(.48f, .55f, .66f), .42f) * OscuridadNocheExtra;
                solBosque.nightAmbientColor = Color.Lerp(solBosque.nightAmbientColor, new Color(.24f, .25f, .29f), .46f) * OscuridadNocheExtra;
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
        ActualizarLuces(lucesIncendio, Mathf.Lerp(1.24f, .58f, dia) * Mathf.Lerp(1f, 1.55f * .90f, climaBosque.x), Mathf.Lerp(2.35f, 3.65f * .90f, climaBosque.x),
            new Color(1f, .33f, .09f), new Color(1f, .51f, .22f));
        ActualizarLuces(lucesEspectrales, Mathf.Lerp(1.40f, .63f, dia), 1.35f,
            new Color(.23f, .64f, 1f), new Color(.26f, .90f, 1f));
        Shader.SetGlobalFloat("_NocheAldeaBosque",1f-dia);
        if (luzErrante != null) luzErrante.SetFloat(DiaId, dia);
        if (brasa != null) brasa.SetFloat(DiaId, dia);
        if (resplandor != null) resplandor.SetFloat(DiaId, dia);
        var suelo = zona.TexturaTerreno != null ? zona.TexturaTerreno.sharedMaterial : null;
        if (suelo != null && suelo.HasProperty(DiaId)) suelo.SetFloat(DiaId, dia);
        var extension = zona.TexturaTerrenoExtension != null ? zona.TexturaTerrenoExtension.sharedMaterial : null;
        if (extension != null && extension.HasProperty(DiaId)) extension.SetFloat(DiaId, dia);
        if (materialBruma != null) materialBruma.SetFloat(DiaId, dia);
        if (materialNieblaClima != null) materialNieblaClima.SetFloat(DiaId, dia);
        if (humo != null) humo.SetColor("_Color", Color.Lerp(new Color(.72f, .67f, .65f), Color.white, dia));
        if (humoDenso != null) humoDenso.SetColor("_Color", Color.Lerp(new Color(.80f, .78f, .78f), Color.white, dia));
        if (ceniza != null) ceniza.SetColor("_Color", Color.Lerp(new Color(.63f, .61f, .60f), Color.white, dia));
        if (fondo != null) fondo.Actualizar(reloj, dia, climaBosque);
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
        LeerClimaBosque(dt);
        foreach (var material in materiales) if (material != null) material.SetFloat(RelojId,reloj);
        // Integrar la velocidad para que la animación no salte al cambiar de clima.
        relojFuego += dt * Mathf.Lerp(1f, RitmoFuegoFurioso, climaBosque.x);
        foreach (var fuego in materialesFuego)
        {
            if (fuego == null) continue;
            fuego.SetFloat(RelojId, relojFuego);
            // Conservar el dibujo del núcleo al solaparse las lenguas y el resplandor del suelo.
            fuego.SetFloat(BrilloLlamaId, Mathf.Lerp(.84f, .74f, climaBosque.x) - .065f * climaBosque.y);
        }
        // Marcas para el Profiler (Hierarchy): dicen qué parte del fuego pesa en cada pico.
        UnityEngine.Profiling.Profiler.BeginSample("Bosque.SeleccionarLuces");
        if (reloj >= proximaSeleccionLuces) SeleccionarLuces();
        ActualizarLuzAmbiente();
        UnityEngine.Profiling.Profiler.EndSample();
        proximaRevisionFocos -= dt;
        UnityEngine.Profiling.Profiler.BeginSample("Bosque.RecalcularFocosAdorno");
        if (proximaRevisionFocos <= 0) { proximaRevisionFocos = 1.5f; RecalcularFocos(false); }
        UnityEngine.Profiling.Profiler.EndSample();
        UnityEngine.Profiling.Profiler.BeginSample("Bosque.EmitirLlamasAdorno");
        EmitirFuego(dt, llamasCalidas, ranurasLlama, false, ref acumuladorLlama, ref siguienteLlama, escalasLlama);
        EmitirFuego(dt, llamasEspectrales, posEspectrales, true, ref acumuladorEspectral, ref siguienteEspectral);
        UnityEngine.Profiling.Profiler.EndSample();
        UnityEngine.Profiling.Profiler.BeginSample("Bosque.FocosIncendio");
        ActualizarFocosIncendio(dt);
        UnityEngine.Profiling.Profiler.EndSample();
        ActualizarClimaBosque(dt);
        if (coro==null || !coro.enabled) EmitirLucesErrantes(dt);
        if (focos.Count == 0) return;
        float rafaga = (.84f + .16f * Mathf.Sin(reloj * .19f)) * (1f + climaBosque.x*1.75f - climaBosque.y*.83f);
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

    // La campaña conserva la autoridad sobre el clima. Estos pesos solo interpolan la imagen.
    static readonly int ClimaId = Shader.PropertyToID("_ClimaBosque");
    static readonly int ClimaSenderoId = Shader.PropertyToID("_ClimaSenderoBosque");
    static readonly int SolId = Shader.PropertyToID("_SolBosque");
    Vector4 climaBosque; // calor, lluvia, niebla, almas
    float solBosqueVisual;
    bool climaListo;
    Mesh mallaAlmas;
    MeshRenderer coro;
    Material luzAlmas;
    Light reflejoAlma;
    int guia = -1;
    float proximaGuia;
    struct Vuelo
    {
        public Vector3 pie, cabeza;
        public float fase, rumbo, giro, rapidez, objetivo, proximoGiro, proximoRitmo, proximoSuelo, suelo;
        public System.Random azar;
        public float Entre(float min,float max) => Mathf.Lerp(min,max,(float)azar.NextDouble());
    }
    Vuelo[] vuelos;
    GeometriaAlmas geometriaAlmas;
    MapDecorator relieveAlmas;
    float velocidadBase, escalaBase;

    void SembrarFuegoFrio(MapDecorator mapa)
    {
        if (mapa == null || terrenoFocos.size.x < 1) return;
        int columnas=GraphicsQuality.PickInt(4,6,8);
        var b=terrenoFocos;
        int sal=mapa.GetReliefSeed();
        for(int fila=0;fila<3;fila++)
        for(int col=0;col<columnas;col++)
        for(int prueba=0;prueba<5;prueba++)
        {
            int k=col+fila*columnas+prueba*101;
            var p=new Vector3(b.min.x+b.size.x*(col+.19f+.62f*Hash01(k+13,sal))/columnas,
                b.center.y,b.min.z+b.size.z*(fila+.14f+.72f*Hash01(sal+83,k))/3f);
            if(!PasaExclusionFuego(p)) continue;
            bool libre=true;
            foreach(var otro in posEspectrales)
                if((otro-p).sqrMagnitude<10f) { libre=false; break; }
            if(!libre) continue;
            foreach(var otro in focos)
                if((otro-p).sqrMagnitude<5f) { libre=false; break; }
            if(!libre || !mapa.TrySampleTerrainMesh(p,out var pie)) continue;
            posEspectrales.Add(pie);
            break;
        }
    }

    // La referencia pertenece al contenedor del bosque. El Aliento Negro tiene un emisor homónimo.
    void PrepararCoro(MapDecorator mapa)
    {
        guia=-1; proximaGuia=0;
        if(reflejoAlma!=null) reflejoAlma.enabled=false;
        if(coro!=null) coro.enabled=false;
        if(mapa==null || raizParticulas==null || zona.TexturaTerreno==null) return;
        if(coro==null)
        {
            var shader=Resources.Load<Shader>("BosqueArdienteAlmas");
            if(shader==null || !shader.isSupported) return;
            var go=new GameObject("Almas del bosque") {layer=zona.TexturaTerreno.gameObject.layer};
            go.transform.SetParent(raizParticulas.transform,false);
            mallaAlmas=new Mesh {name="Almas y reflejos",hideFlags=HideFlags.DontSave};
            mallaAlmas.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mallaAlmas;
            coro=go.AddComponent<MeshRenderer>();
            coro.sharedMaterial=luzAlmas=CrearMaterial(shader,"Almas errantes",0);
            coro.shadowCastingMode=ShadowCastingMode.Off;
            coro.receiveShadows=false;
            if(!GraphicsQuality.Current.IsLow)
            {
                var luz=new GameObject("Reflejo errante");
                luz.transform.SetParent(go.transform,false);
                reflejoAlma=luz.AddComponent<Light>();
                reflejoAlma.type=LightType.Point;
                reflejoAlma.range=1.55f;
                reflejoAlma.shadows=LightShadows.None;
                reflejoAlma.color=new Color(.045f,1f,.67f);
                reflejoAlma.cullingMask=1<<go.layer;
                reflejoAlma.enabled=false;
            }
        }
        var b=terrenoFocos;
        relieveAlmas=mapa;
        int n=GraphicsQuality.PickInt(6,9,11);
        velocidadBase=.155f;
        escalaBase=.06f;
        var referencia=zona.bosqueardienteContenedorGameObjects.transform.Find("AdornoFantasmas");
        if(referencia!=null && referencia.TryGetComponent(out ParticleSystem original)
            && original.TryGetComponent(out ParticleSystemRenderer renderOriginal))
        {
            var principal=original.main;
            n=Mathf.Min(n,Mathf.Max(1,principal.maxParticles));
            velocidadBase=Mathf.Clamp((principal.startSpeed.constantMin+principal.startSpeed.constantMax)*.5f,.10f,.20f);
            escalaBase=Mathf.Clamp(principal.startSize.constantMax,.045f,.075f);
            OcultarEmisor(renderOriginal);
        }
        velocidadBase *= 1.25f;
        luzAlmas.SetFloat("_EscalaAlma",escalaBase/.06f);
        vuelos=new Vuelo[n];
        var fases = new float[n];
        int sal=mapa.GetReliefSeed();
        for(int i=0;i<n;i++)
        {
            var v=new Vuelo {azar=new System.Random(unchecked(sal ^ (i+1)*7919))};
            v.fase=v.Entre(0,6.2831853f);
            v.rumbo=v.Entre(-180,180);
            v.giro=v.rumbo;
            v.rapidez=v.objetivo=velocidadBase*v.Entre(.74f,1.8f);
            v.proximoGiro=reloj+v.Entre(1.4f,10f);
            v.proximoRitmo=reloj+v.Entre(.9f,3.8f);
            int columnas=(n+1)/2;
            var punto=new Vector3(b.min.x+b.size.x*(i%columnas+v.Entre(.16f,.84f))/columnas,
                b.center.y,b.min.z+b.size.z*((i/columnas)+v.Entre(.23f,.84f))*.5f);
            v.pie=mapa.TrySampleTerrainMesh(punto,out var pie)?pie:punto;
            v.suelo=v.pie.y;
            v.cabeza=v.pie+Vector3.up*.61f;
            vuelos[i]=v;
            fases[i] = v.fase;
        }
        geometriaAlmas = new GeometriaAlmas(mallaAlmas, fases);
        coro.enabled=isActiveAndEnabled;
    }

    void LeerClimaBosque(float dt)
    {
        int tipo=CampaignManager.Instance!=null ? CampaignManager.Instance.intTipoClima : 0;
        var destino=new Vector4(tipo==ClimaZonaCatalog.ClimaFuegoFurioso?1:0,tipo==ClimaZonaCatalog.ClimaLluvia?1:0,
            tipo==ClimaZonaCatalog.ClimaNiebla?1:0,tipo==ClimaZonaCatalog.ClimaAlmasDanzantes?1:0);
        float paso=climaListo?1-Mathf.Exp(-dt*1.65f):1;
        float furiaAnterior=climaBosque.x;
        climaBosque=Vector4.Lerp(climaBosque,destino,paso);
        // Salida breve y finita: al acabar el clima, también vuelven a la base las llamas ya emitidas.
        if(climaListo && destino.x==0f)
            climaBosque.x=Mathf.MoveTowards(furiaAnterior,0f,dt/SegundosNormalizarFuego);
        if(!climaListo || climaBosque.x!=furiaAnterior)
        {
            float escala=1f+AumentoTamanoFuegoFurioso*climaBosque.x;
            AplicarTamanoLlama(llamasCalidas,escala);
            AplicarTamanoLlama(llamasFocos,escala);
        }
        climaListo=true;
        solBosqueVisual=Mathf.Lerp(solBosqueVisual,tipo==ClimaZonaCatalog.ClimaSol?1:0,paso);
    }

    static void AplicarTamanoLlama(ParticleSystem sistema,float escala)
    {
        if(sistema==null) return;
        var tamano=sistema.sizeOverLifetime;
        tamano.sizeMultiplier=escala; // Capa visual temporal sobre el tamaño base; no toca cada partícula.
    }

    void ActualizarClimaBosque(float dt)
    {
        foreach(var suelo in suelos)
        {
            if(suelo==null) continue;
            suelo.SetVector(ClimaId,climaBosque);
            suelo.SetFloat(SolId,solBosqueVisual);
        }
        if(materialBruma!=null)
        {
            materialBruma.SetVector(ClimaId,climaBosque);
            materialBruma.SetFloat(SolId,solBosqueVisual);
        }
        if(materialNieblaClima!=null) materialNieblaClima.SetVector(ClimaId,climaBosque);
        Shader.SetGlobalVector(ClimaSenderoId, climaBosque);
        if(coro==null || !coro.enabled) return;
        luzAlmas.SetVector(ClimaId,climaBosque);
        luzAlmas.SetFloat(DiaId,dia);
        bool elegir=reflejoAlma!=null && reloj>=proximaGuia;
        float mejor=1f;
        if(elegir){ proximaGuia=reloj+.6f; guia=-1; }
        var local=coro.transform.worldToLocalMatrix;
        Vector3 elegida=default;
        for(int i=0;i<vuelos.Length;i++)
        {
            ref var v=ref vuelos[i];
            AvanzarErrante(ref v,dt);
            if(elegir && camaraLuces!=null)
            {
                var uv=camaraLuces.WorldToViewportPoint(v.cabeza);
                float dist=(uv.x-.5f)*(uv.x-.5f)+(uv.y-.5f)*(uv.y-.5f);
                if(uv.z>0 && dist<.27f && dist<mejor){ mejor=dist; guia=i; }
            }
            if(guia==i) elegida=v.cabeza;
            geometriaAlmas.Dibujar(i, local, v.pie + Vector3.up * .12f, v.cabeza, dt);
        }
        if(reflejoAlma!=null)
        {
            reflejoAlma.enabled=guia>=0 && isActiveAndEnabled;
            if(guia>=0) {
                reflejoAlma.transform.position=elegida;
                reflejoAlma.intensity=(.42f+.14f*climaBosque.w)*(1f-.48f*dia);
            }
        }
        geometriaAlmas.Actualizar();
    }

    // Cada alma conserva su rumbo y su propio azar. El clima modifica el brillo, nunca su recorrido.
    void AvanzarErrante(ref Vuelo v,float dt)
    {
        if(reloj>=v.proximoRitmo)
        {
            v.objetivo=velocidadBase*v.Entre(.42f,2.55f);
            v.proximoRitmo=reloj+v.Entre(1.7f,6.3f);
        }
        if(reloj>=v.proximoGiro)
        {
            v.giro=v.rumbo+(v.azar.Next(2)==0?-1:1)*v.Entre(38,143);
            v.proximoGiro=reloj+v.Entre(6,19);
        }
        float deriva=(Mathf.PerlinNoise(v.fase*13,reloj*.34f)-.5f)*47;
        v.rumbo=Mathf.MoveTowardsAngle(v.rumbo,v.giro+deriva,dt*117);
        v.rapidez=Mathf.Lerp(v.rapidez,v.objetivo,1-Mathf.Exp(-dt*1.2f));
        float angulo=v.rumbo*Mathf.Deg2Rad;
        v.pie+=new Vector3(Mathf.Cos(angulo),0,Mathf.Sin(angulo))*v.rapidez*dt;
        var min=terrenoFocos.min;
        var max=terrenoFocos.max;
        if(v.pie.x<min.x+.45f || v.pie.x>max.x-.45f || v.pie.z<min.z+.45f || v.pie.z>max.z-.45f)
        {
            v.pie.x=Mathf.Clamp(v.pie.x,min.x+.45f,max.x-.45f);
            v.pie.z=Mathf.Clamp(v.pie.z,min.z+.45f,max.z-.45f);
            var centro=terrenoFocos.center-v.pie;
            v.giro=v.rumbo=Mathf.Atan2(centro.z,centro.x)*Mathf.Rad2Deg+v.Entre(-17,17);
            v.proximoGiro=reloj+v.Entre(5,12);
        }
        if(reloj>=v.proximoSuelo && relieveAlmas!=null)
        {
            if(relieveAlmas.TrySampleTerrainMesh(v.pie,out var apoyo)) v.suelo=apoyo.y;
            v.proximoSuelo=reloj+.24f+.018f*v.fase;
        }
        v.pie.y=Mathf.Lerp(v.pie.y,v.suelo,1-Mathf.Exp(-dt*6));
        v.cabeza=v.pie+Vector3.up*(.42f+.40f*Mathf.PerlinNoise(reloj*.19f,21+v.fase));
    }

    void EmitirLucesErrantes(float dt)
    {
        if (lucesErrantes == null || posEspectrales.Count == 0) return;
        float tasa = Mathf.Min(16, posEspectrales.Count * 4.2f) * factorCalidad * Mathf.Lerp(1, .29f, dia)*(1f+climaBosque.w*.85f);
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

    void EmitirDesdeFocos(ParticleSystem ps, ref float acumulador, ref int siguiente, bool esBrasa, List<Vector3> origen = null)
    {
        var lista = origen ?? focos;
        if (lista.Count == 0) return;
        // Limita la recuperacion tras un frame lento; no crea rafagas al volver al mapa.
        int cantidad = Mathf.Min(6, Mathf.FloorToInt(acumulador));
        acumulador = Mathf.Min(1, acumulador-cantidad);
        for (int i=0; i<cantidad; i++)
        {
            if (siguiente >= lista.Count) siguiente = 0;
            Vector3 posicion = lista[siguiente];
            siguiente = (siguiente + 1) % lista.Count;
            posicion += new Vector3(((float)rng.NextDouble()-.5f)*.34f, esBrasa ? .14f : .29f,
                ((float)rng.NextDouble()-.5f)*.34f);
            ps.Emit(new ParticleSystem.EmitParams { position = posicion },1);
        }
    }

    // ------------------------------------------------------------------ Focos de incendio que crecen

    void ActualizarFocosIncendio(float dt)
    {
        proximaRevisionFocosIncendio -= dt;
        if (proximaRevisionFocosIncendio <= 0f)
        {
            proximaRevisionFocosIncendio = 2f;
            FocosIncendioBosque.AsegurarIniciados(); // partida nueva tras armar el mapa
        }
        proximaRevisionNodosIncendiados -= dt;
        if (proximaRevisionNodosIncendiados <= 0f)
        {
            proximaRevisionNodosIncendiados = .5f;
            RevisarNodosIncendiados();
        }
        // Rearmar cuesta: solo los focos que cambiaron, uno por cuadro, y como mucho una tanda cada 1,5 s.
        if ((FocosIncendioBosque.Version != versionFocos || firmaTrazado != firmaTrazadoArmada
            || firmaNodosIncendiados != firmaNodosIncendiadosArmada) && reloj >= proximoRearmadoFocos)
        {
            UnityEngine.Profiling.Profiler.BeginSample("Bosque.RearmarFocosIncendio");
            bool quedanPendientes = RearmarFocosIncendio();
            UnityEngine.Profiling.Profiler.EndSample();
            proximoRearmadoFocos = quedanPendientes ? reloj : reloj + 1.5f;
        }
        ActualizarSueloFocos();
        if (ranurasFocos.Count == 0) return;
        EmitirFuego(dt, llamasFocos, ranurasFocos, false, ref acumuladorFocos, ref siguienteFocoLlama, escalasFocos);
        if (humoFocos.Count == 0 || sistemasAmbiente.Count == 0) return;
        acumuladorBrasasFocos += dt * Mathf.Min(24, humoFocos.Count * 1.1f) * factorCalidad;
        EmitirDesdeFocos(sistemasAmbiente[0], ref acumuladorBrasasFocos, ref siguienteBrasaFocos, true, humoFocos);
        if (columnasHumo == null) return;
        acumuladorHumoFocos += dt * Mathf.Min(12, humoFocos.Count * .6f) * factorCalidad;
        EmitirDesdeFocos(columnasHumo, ref acumuladorHumoFocos, ref siguienteHumoFocos, false, humoFocos);
    }

    float proximaRevisionFocosIncendio, proximoRearmadoFocos;
    int firmaTrazado, firmaTrazadoArmada;

    // ------------------------------------------------------------------ Nodos incendiados: las mismas llamas del bosque

    const float RadioLlamasNodo = .68f;
    readonly LlamasDeFoco llamasNodosIncendiados = new LlamasDeFoco();
    readonly List<Vector3> nodosIncendiadosVisibles = new List<Vector3>(8);
    readonly HashSet<Nodo> nodosConFuegoOculto = new HashSet<Nodo>();
    float proximaRevisionNodosIncendiados;
    int firmaNodosIncendiados, firmaNodosIncendiadosArmada;

    // El visual que prende Nodo.SincronizarVFXPersistentes (por nombre, o el hijo 14 del prefab).
    static Transform VisualIncendioNodo(Nodo nodo)
    {
        var t = nodo.transform;
        for (int i = 0; i < t.childCount; i++)
            if (t.GetChild(i).name.IndexOf("nodoincendiado", System.StringComparison.OrdinalIgnoreCase) >= 0) return t.GetChild(i);
        return t.childCount > 14 ? t.GetChild(14) : null;
    }

    // Nodo sigue decidiendo cuándo se ve el incendio; aquí solo se cambian sus partículas por las del bosque.
    void RevisarNodosIncendiados()
    {
        nodosIncendiadosVisibles.Clear();
        int firma = unchecked(firmaTrazado * 31 + 17);
        if (llamasFocos != null)
            foreach (var nodo in Object.FindObjectsByType<Nodo>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
            {
                if (!nodo.nodoIncendiado || nodo.gameObject.scene != zona.gameObject.scene) continue;
                var visual = VisualIncendioNodo(nodo);
                if (visual == null || !visual.gameObject.activeInHierarchy) continue;
                if (nodosConFuegoOculto.Add(nodo))
                    foreach (var renderer in visual.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        OcultarEmisor(renderer);
                nodosIncendiadosVisibles.Add(nodo.transform.position);
                firma = MezclarPosicion(firma, nodo.transform.position);
            }
        firmaNodosIncendiados = firma;
    }

    // Una corona de llamas alrededor del nodo (fuera de los caminos), con humo y resplandor.
    void ArmarLlamasNodosIncendiados(MapDecorator decorador)
    {
        var cache = llamasNodosIncendiados;
        cache.ranuras.Clear(); cache.escalas.Clear(); cache.humo.Clear(); cache.halos.Clear();
        var azar = new System.Random(unchecked(firmaNodosIncendiados * 13 + 7));
        int lenguas = GraphicsQuality.PickInt(9, 13, 16);
        foreach (var centro in nodosIncendiadosVisibles)
        {
            ArmarMascaraFoco(centro, RadioLlamasNodo * 1.25f);
            cache.halos.Add(centro);
            float giro = (float)azar.NextDouble() * Mathf.PI * 2f;
            for (int i = 0; i < lenguas; i++)
            {
                float angulo = giro + (i + ((float)azar.NextDouble() - .5f) * .5f) * Mathf.PI * 2f / lenguas;
                float radio = RadioLlamasNodo * Mathf.Lerp(.80f, 1.15f, (float)azar.NextDouble());
                var punto = centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radio;
                if (!LugarLlamaFoco(punto, decorador, out var apoyo)) continue;
                AgregarLenguaFoco(cache, apoyo, Mathf.Lerp(.74f, 1.08f, (float)azar.NextDouble()), centro);
                if (i % 3 == 0) cache.humo.Add(apoyo);
                if (i % 4 == 2) cache.halos.Add(apoyo);
            }
        }
    }

    // Llamas ya armadas de cada foco: solo se rehace el foco que creció o cambió.
    sealed class LlamasDeFoco
    {
        public float semilla = float.NaN, k;
        public int paso = -1, firma;
        public readonly List<Vector3> ranuras = new List<Vector3>(256);
        public readonly List<float> escalas = new List<float>(256);
        public readonly List<Vector3> humo = new List<Vector3>(16);
        public readonly List<Vector3> halos = new List<Vector3>(24);
    }
    readonly List<LlamasDeFoco> llamasPorFoco = new List<LlamasDeFoco>(FocosIncendioBosque.MaxFocos);
    int focosEnsamblados = -1;
    // Máscara de lugares prohibidos (nodos y caminos) alrededor del foco que se arma: una consulta por llama.
    const float CeldaMascaraFoco = .125f;
    bool[] mascaraFoco = new bool[0];
    int ladoMascaraFoco;
    Vector3 origenMascaraFoco;

    // El borde del suelo quemado sigue el radio real (crece sin saltos).
    void ActualizarSueloFocos()
    {
        var lista = FocosIncendioBosque.Focos;
        int cantidad = Mathf.Min(lista.Count, datosSuelo.Length);
        for (int i = 0; i < datosSuelo.Length; i++)
        {
            if (i >= cantidad) { datosSuelo[i] = crecimientoSuelo[i] = formaSuelo[i] = Vector4.zero; continue; }
            var foco = lista[i];
            var lado = FocosIncendioBosque.LadoQuieto(foco);
            var rapido = FocosIncendioBosque.LadoRapido(foco);
            datosSuelo[i] = new Vector4(foco.centro.x, foco.centro.z, foco.radioInicial, foco.semilla);
            crecimientoSuelo[i] = new Vector4(foco.crecimiento, lado.x, lado.z, Mathf.Max(1f, foco.elongacion));
            formaSuelo[i] = new Vector4(rapido.x, rapido.z, Mathf.Cos(foco.ejeAngulo), Mathf.Sin(foco.ejeAngulo));
        }
        foreach (var suelo in suelos)
        {
            if (suelo == null) continue;
            suelo.SetVectorArray(FocosQuemadosId, datosSuelo);
            suelo.SetVectorArray(FocosCrecimientoId, crecimientoSuelo);
            suelo.SetVectorArray(FocosFormaId, formaSuelo);
            suelo.SetFloat(CantidadFocosQuemadosId, cantidad);
        }
    }

    // Devuelve true si quedaron focos por rehacer (se siguen en el próximo cuadro).
    bool RearmarFocosIncendio()
    {
        int version = FocosIncendioBosque.Version;
        var lista = FocosIncendioBosque.Focos;
        if (llamasFocos == null) { versionFocos = version; return false; }

        // El presupuesto espacia las llamas de los focos grandes sin agrandar cada lengua.
        // Calidad baja recortada; media y alta con la densidad completa.
        int presupuesto = GraphicsQuality.PickInt(72, 174, 254);
        float k = 1f;
        for (int intento = 0; intento < 24 && EstimarLenguasFocos(lista, k) > presupuesto; intento++) k *= 1.1f;

        while (llamasPorFoco.Count < lista.Count) llamasPorFoco.Add(new LlamasDeFoco());
        var decorador = zona.GetComponent<MapDecorator>();
        bool cambio = false, pendientes = false;
        for (int i = 0; i < lista.Count; i++)
        {
            var foco = lista[i];
            var cache = llamasPorFoco[i];
            int paso = Mathf.RoundToInt(foco.Radio * 8f);
            if (cache.semilla == foco.semilla && cache.paso == paso && Mathf.Approximately(cache.k, k) && cache.firma == firmaTrazado) continue;
            if (cambio) { pendientes = true; continue; } // uno por cuadro
            ArmarFocoIncendio(foco, k, decorador, cache, new System.Random(Mathf.RoundToInt(foco.semilla * 7919f) + 17));
            cache.semilla = foco.semilla; cache.paso = paso; cache.k = k; cache.firma = firmaTrazado;
            cambio = true;
        }
        if (firmaNodosIncendiados != firmaNodosIncendiadosArmada)
        {
            if (cambio) pendientes = true;
            else
            {
                ArmarLlamasNodosIncendiados(decorador);
                firmaNodosIncendiadosArmada = firmaNodosIncendiados;
                cambio = true;
            }
        }
        if (!pendientes) { versionFocos = version; firmaTrazadoArmada = firmaTrazado; }
        if (!cambio && focosEnsamblados == lista.Count) return pendientes;
        focosEnsamblados = lista.Count;

        ranurasFocos.Clear();
        escalasFocos.Clear();
        humoFocos.Clear();
        halosFocos.Clear();
        for (int i = 0; i < lista.Count; i++)
        {
            var cache = llamasPorFoco[i];
            ranurasFocos.AddRange(cache.ranuras);
            escalasFocos.AddRange(cache.escalas);
            for (int j = 0; j < cache.humo.Count && humoFocos.Count < 48; j++) humoFocos.Add(cache.humo[j]);
            for (int j = 0; j < cache.halos.Count && halosFocos.Count < 96; j++) halosFocos.Add(cache.halos[j]);
        }
        ranurasFocos.AddRange(llamasNodosIncendiados.ranuras);
        escalasFocos.AddRange(llamasNodosIncendiados.escalas);
        foreach (var p in llamasNodosIncendiados.humo) if (humoFocos.Count < 48) humoFocos.Add(p);
        foreach (var p in llamasNodosIncendiados.halos) if (halosFocos.Count < 96) halosFocos.Add(p);
        // Intercala las ranuras para que ningún foco emita en ráfagas.
        var azar = new System.Random(unchecked(version * 31 + 5));
        for (int i = ranurasFocos.Count - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            (ranurasFocos[i], ranurasFocos[j]) = (ranurasFocos[j], ranurasFocos[i]);
            (escalasFocos[i], escalasFocos[j]) = (escalasFocos[j], escalasFocos[i]);
        }
        siguienteFocoLlama = siguienteBrasaFocos = siguienteHumoFocos = 0;
        ReponerResplandores();
        return pendientes;
    }

    static float EstimarLenguasFocos(IReadOnlyList<FocosIncendioBosque.Foco> lista, float k)
    {
        float total = 0f;
        for (int i = 0; i < lista.Count; i++)
        {
            float r = lista[i].Radio;
            total += 2f * Mathf.PI * r / (PasoBordeFoco * k) + .55f * Mathf.PI * r * r / (PasoInteriorFoco * k * PasoInteriorFoco * k);
        }
        return total;
    }

    void ArmarFocoIncendio(FocosIncendioBosque.Foco foco, float k, MapDecorator decorador, LlamasDeFoco cache, System.Random azar)
    {
        cache.ranuras.Clear(); cache.escalas.Clear(); cache.humo.Clear(); cache.halos.Clear();
        float alcance = FocosIncendioBosque.Alcance(foco);
        Vector3? senal = ArmarMascaraFoco(foco.centro, alcance) ? foco.centro : (Vector3?)null;
        // Borde: el frente que avanza, con las llamas grandes.
        float perimetro = 2f * Mathf.PI * foco.Radio;
        int lenguas = Mathf.Max(5, Mathf.RoundToInt(perimetro / (PasoBordeFoco * k)));
        int pasoHalo = Mathf.Max(1, Mathf.RoundToInt(1.3f / Mathf.Max(.05f, perimetro / lenguas)));
        for (int i = 0; i < lenguas; i++)
        {
            float angulo = foco.semilla + i * Mathf.PI * 2f / lenguas;
            var direccion = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
            float borde = FocosIncendioBosque.RadioBorde(foco, direccion);
            var punto = foco.centro + direccion * (borde * Mathf.Lerp(.86f, .98f, (float)azar.NextDouble()));
            if (!LugarLlamaFoco(punto, decorador, out var apoyo)) continue;
            AgregarLenguaFoco(cache, apoyo, Mathf.Lerp(.90f, 1.21f, (float)azar.NextDouble())
                * (1f + .22f * Mathf.Max(0f, Vector3.Dot(direccion, FocosIncendioBosque.LadoRapido(foco)))), senal);
            if (i % 3 == 0) cache.humo.Add(apoyo);
            if (i % pasoHalo == 0) cache.halos.Add(apoyo);
        }
        // Adentro: llamas más chicas sobre una retícula fija del mundo, para que no salten al crecer.
        float paso = PasoInteriorFoco * k;
        int x0 = Mathf.FloorToInt((foco.centro.x - alcance) / paso), x1 = Mathf.CeilToInt((foco.centro.x + alcance) / paso);
        int z0 = Mathf.FloorToInt((foco.centro.z - alcance) / paso), z1 = Mathf.CeilToInt((foco.centro.z + alcance) / paso);
        for (int gx = x0; gx <= x1; gx++)
        for (int gz = z0; gz <= z1; gz++)
        {
            var punto = new Vector3((gx + .2f + .6f * Hash01(gx, gz)) * paso, foco.centro.y,
                (gz + .2f + .6f * Hash01(gz + 31, gx + 17)) * paso);
            float dx = punto.x - foco.centro.x, dz = punto.z - foco.centro.z;
            float distancia = Mathf.Sqrt(dx * dx + dz * dz);
            if (distancia > alcance) continue;
            var direccion = distancia < 1e-4f ? Vector3.right : new Vector3(dx / distancia, 0f, dz / distancia);
            if (distancia > FocosIncendioBosque.RadioBorde(foco, direccion) * .78f) continue;
            if (!LugarLlamaFoco(punto, decorador, out var apoyo)) continue;
            AgregarLenguaFoco(cache, apoyo, Mathf.Lerp(.48f, .68f, Hash01(gx + 7, gz - 3)), senal);
            if (Hash01(gx - 11, gz + 5) < .15f) cache.humo.Add(apoyo);
        }
    }

    // Marca una vez las celdas tapadas por caminos y nodos alrededor del foco.
    bool ArmarMascaraFoco(Vector3 centro, float alcance)
    {
        bool sobreNodo = false;
        float extension = alcance + .3f;
        ladoMascaraFoco = Mathf.CeilToInt(extension * 2f / CeldaMascaraFoco) + 1;
        int total = ladoMascaraFoco * ladoMascaraFoco;
        if (mascaraFoco.Length < total) mascaraFoco = new bool[total];
        else System.Array.Clear(mascaraFoco, 0, total);
        origenMascaraFoco = new Vector3(centro.x - extension, 0f, centro.z - extension);

        foreach (var tramo in tramosFuego)
        {
            float radio = tramo.radio + MargenCaminoFoco;
            float limite = extension + radio;
            if (MapDecorator.DistSegXZSqr(centro, tramo.a, tramo.b) > limite * limite) continue;
            MarcarMascara(Mathf.Min(tramo.a.x, tramo.b.x) - radio, Mathf.Max(tramo.a.x, tramo.b.x) + radio,
                Mathf.Min(tramo.a.z, tramo.b.z) - radio, Mathf.Max(tramo.a.z, tramo.b.z) + radio,
                tramo.a, tramo.b, radio * radio);
        }
        foreach (var nodo in posNodos)
        {
            float x = nodo.x - centro.x, z = nodo.z - centro.z, limite = extension + RadioNodoFoco;
            if (x * x + z * z > limite * limite) continue;
            if (x * x + z * z < .0025f) { sobreNodo = true; continue; }
            MarcarMascara(nodo.x - RadioNodoFoco, nodo.x + RadioNodoFoco, nodo.z - RadioNodoFoco, nodo.z + RadioNodoFoco,
                nodo, nodo, RadioNodoFoco * RadioNodoFoco);
        }
        return sobreNodo;
    }

    void MarcarMascara(float xMin, float xMax, float zMin, float zMax, Vector3 a, Vector3 b, float radioSqr)
    {
        int cx0 = Mathf.Max(0, Mathf.FloorToInt((xMin - origenMascaraFoco.x) / CeldaMascaraFoco));
        int cx1 = Mathf.Min(ladoMascaraFoco - 1, Mathf.CeilToInt((xMax - origenMascaraFoco.x) / CeldaMascaraFoco));
        int cz0 = Mathf.Max(0, Mathf.FloorToInt((zMin - origenMascaraFoco.z) / CeldaMascaraFoco));
        int cz1 = Mathf.Min(ladoMascaraFoco - 1, Mathf.CeilToInt((zMax - origenMascaraFoco.z) / CeldaMascaraFoco));
        for (int cz = cz0; cz <= cz1; cz++)
        for (int cx = cx0; cx <= cx1; cx++)
        {
            int indice = cz * ladoMascaraFoco + cx;
            if (mascaraFoco[indice]) continue;
            var p = new Vector3(origenMascaraFoco.x + (cx + .5f) * CeldaMascaraFoco, 0f,
                origenMascaraFoco.z + (cz + .5f) * CeldaMascaraFoco);
            if (MapDecorator.DistSegXZSqr(p, a, b) < radioSqr) mascaraFoco[indice] = true;
        }
    }

    // Nunca sobre nodos ni caminos; la altura del suelo queda guardada (la retícula interior se repite al crecer).
    bool LugarLlamaFoco(Vector3 punto, MapDecorator decorador, out Vector3 apoyo)
    {
        apoyo = punto;
        if (punto.x < terrenoFocos.min.x || punto.x > terrenoFocos.max.x ||
            punto.z < terrenoFocos.min.z || punto.z > terrenoFocos.max.z) return false;
        int cx = Mathf.FloorToInt((punto.x - origenMascaraFoco.x) / CeldaMascaraFoco);
        int cz = Mathf.FloorToInt((punto.z - origenMascaraFoco.z) / CeldaMascaraFoco);
        if (cx < 0 || cz < 0 || cx >= ladoMascaraFoco || cz >= ladoMascaraFoco) return false;
        if (mascaraFoco[cz * ladoMascaraFoco + cx]) return false;
        if (decorador == null) return true;
        // Altura muestreada en una retícula de 0,25: casi siempre sale del caché y no hace raycast.
        int qx = Mathf.RoundToInt(punto.x * 4f), qz = Mathf.RoundToInt(punto.z * 4f);
        long clave = ((long)qx << 32) ^ (uint)qz;
        if (!alturasFocos.TryGetValue(clave, out float altura))
        {
            var muestra = new Vector3(qx * .25f, punto.y, qz * .25f);
            altura = decorador.TrySampleSurface(muestra, out var superficie, out _) ? superficie.y : float.NaN;
            alturasFocos[clave] = altura;
        }
        if (float.IsNaN(altura)) return false;
        apoyo.y = altura;
        return true;
    }

    static void AgregarLenguaFoco(LlamasDeFoco cache, Vector3 posicion, float escala, Vector3? senal)
    {
        int ranuras = escala < .6f ? 2 : 3;
        // Conservar la cantidad y el contorno del fuego. En el eje del icono se acortan
        // tanto las llamas de la corona como las de los incendios centrados en el nodo.
        if (senal.HasValue)
        {
            Vector3 delta = posicion - senal.Value;
            float lateral = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .65f, Mathf.Abs(delta.x)));
            float distancia = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1.55f, Mathf.Abs(delta.z)));
            escala *= Mathf.Lerp(.34f, 1f, Mathf.Max(lateral, distancia));
        }
        for (int i = 0; i < ranuras; i++)
        {
            cache.ranuras.Add(posicion);
            cache.escalas.Add(escala);
        }
    }

    static float Hash01(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    void OnDisable()
    {
        if (coro!=null) coro.enabled=false;
        if (reflejoAlma!=null) reflejoAlma.enabled=false;
        if (velos != null) velos.enabled = false;
        if (raizLuces != null) raizLuces.SetActive(false);
        if (fondo != null) fondo.gameObject.SetActive(false);
        if (raizParticulas == null) return;
        foreach (var ps in sistemasAmbiente)
            if (ps != null) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        acumuladorBrasas = acumuladorHumo = acumuladorColumnas = acumuladorLlama = acumuladorEspectral = acumuladorLucesErrantes = 0;
        acumuladorFocos = acumuladorBrasasFocos = acumuladorHumoFocos = 0;
    }

    void OnEnable()
    {
        climaListo = false;
        if (coro!=null) coro.enabled=true;
        if (velos != null) velos.enabled = true;
        if (raizLuces != null) raizLuces.SetActive(true);
        if (fondo != null) fondo.gameObject.SetActive(true);
        foreach (var ps in sistemasAmbiente) if (ps != null) ps.Play(false);
        ReponerResplandores();
    }

    void OnDestroy()
    {
        RestaurarEmisores();
        if (mallaAlmas!=null) { if (Application.isPlaying) Destroy(mallaAlmas); else DestroyImmediate(mallaAlmas); }
        if (mapaCalor != null) { if (Application.isPlaying) Destroy(mapaCalor); else DestroyImmediate(mapaCalor); }
        if (brumaMapa != null) { if (Application.isPlaying) Destroy(brumaMapa); else DestroyImmediate(brumaMapa); }
        if (mallaLecho != null) { if (Application.isPlaying) Destroy(mallaLecho); else DestroyImmediate(mallaLecho); }
        if (raizParticulas != null) { if (Application.isPlaying) Destroy(raizParticulas); else DestroyImmediate(raizParticulas); }
        if (raizLuces != null) { if (Application.isPlaying) Destroy(raizLuces); else DestroyImmediate(raizLuces); }
        if (fondo != null) { if (Application.isPlaying) Destroy(fondo.gameObject); else DestroyImmediate(fondo.gameObject); }
        foreach (var material in materiales)
            if (material != null) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); }
    }
}
