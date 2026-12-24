using UnityEngine;
using static UnityEngine.Mathf;

// El frente y la tirada de cada columna usan la misma distancia desde la boca.
public sealed class AullidoFuegoVfx : MonoBehaviour
{
    const float Viaje = .43f;
    const float Pulso = .34f;
    const float Corte = .60f;
    const int Plumas = 14;
    const int Capas = 4;
    const int Pasos = 80;
    static Material material;
    static readonly Color Brasa = new Color(1f, .14f, .005f);
    static readonly Color Oro = new Color(1f, .78f, .18f);
    Vector3[] vertices;
    Color[] colores;
    int pasos, lenguas;
    bool enBlanco, pleno, estallido;
    float sentido;
    float duracion;
    Vector3 origen, extremo;
    float edad, cas;
    Unidad emisor;
    Mesh malla;

    static Material materialSoplo;
    MeshRenderer chorro;
    MaterialPropertyBlock parametros;
    static readonly int EdadId = Shader.PropertyToID("_Edad");

    void PrepararSoplo(MeshRenderer render)
    {
        if (!materialSoplo)
        {
            var shader = Resources.Load<Shader>("AlientoLoboIgneo");
            var fuego = Resources.Load<Texture2D>("BosqueArdienteFlipbookLlama");
            if (!shader || !shader.isSupported || !fuego) return;
            materialSoplo = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            materialSoplo.SetTexture("_Llama", fuego);
        }
        chorro = render;
        parametros = new MaterialPropertyBlock();
        chorro.sharedMaterial = materialSoplo;
        var uv = new Vector2[vertices.Length];
        var capas = new Vector2[vertices.Length];
        for (int j = 0; j < lenguas; j++)
        for (int i = 0; i <= pasos; i++)
        {
            int k = 2 * (j * (pasos + 1) + i);
            uv[k] = new Vector2(i / (float)pasos, -1);
            uv[k + 1] = new Vector2(uv[k].x, 1);
            capas[k] = capas[k + 1] = new Vector2(enBlanco ? 32 + j : j, 0);
        }
        malla.uv = uv;
        malla.uv2 = capas;
    }

    public static AullidoFuegoVfx Emitir(Unidad lobo, Vector3 boca, Vector3 fin)
    {
        var fx = Crear(lobo, boca, Pasos, Capas + Plumas * 2, false);
        fx.extremo = fin + Vector3.right * (Sign(fin.x - boca.x) * fx.cas * .26f);
        fx.duracion = Viaje + Pulso;
        return fx;
    }

    static AullidoFuegoVfx Crear(Unidad unidad, Vector3 punto, int pasos, int lenguas, bool enBlanco)
    {
        var go = new GameObject(enBlanco ? "Llamas de impacto" : "Aullido de fuego");
        go.transform.position = punto;
        var fx = go.AddComponent<AullidoFuegoVfx>();
        fx.emisor = unidad;
        fx.origen = punto;
        fx.enBlanco = enBlanco;
        fx.pasos = pasos;
        fx.lenguas = lenguas;
        fx.vertices = new Vector3[2 * (pasos + 1) * lenguas];
        fx.colores = new Color[fx.vertices.Length];
        fx.cas = VfxKit.Cas;
        fx.malla = new Mesh { name = "Lenguas de fuego" };
        fx.malla.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.malla;
        var render = go.AddComponent<MeshRenderer>();
        if (!material)
            material = new Material(ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default"))
                { hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };
        render.sharedMaterial = material;
        render.sortingOrder = enBlanco ? 5001 : 5000;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        render.receiveShadows = false;
        var indices = new int[pasos * lenguas * 6];
        for (int i = 0; i < pasos * lenguas; i++)
        {
            int n = 2 * (i + i / pasos), k = i * 6;
            indices[k] = n; indices[k + 1] = n + 1; indices[k + 2] = n + 2;
            indices[k + 3] = n + 2; indices[k + 4] = n + 1; indices[k + 5] = n + 3;
        }
        fx.malla.vertices = fx.vertices;
        fx.malla.triangles = indices;
        if (!enBlanco) fx.PrepararSoplo(render);
        return fx;
    }

    public int LlegadaMs(Vector3 posicion) =>
        RoundToInt(1000 * Viaje * InverseLerp(origen.x, extremo.x, posicion.x));

    public static void Impacto(Unidad u, bool pleno)
    {
        Vector3 centro = VfxKit.Pecho(u, .64f);
        var fx = Crear(u, centro, 18, pleno ? 15 : 9, true);
        fx.PrepararSoplo(fx.GetComponent<MeshRenderer>());
        fx.pleno = pleno;
        fx.duracion = pleno ? 1.02f : .76f;
        if (pleno) VfxKit.Destello(centro, Brasa, .2f, .72f, .24f, .77f, 0, 1.8f);
        VfxKit.Destello(centro, Oro, .09f, pleno ? .55f : .32f, .15f, pleno ? .55f : .32f);
        VfxKit.Rafaga(centro, Oro, Brasa, pleno ? 23 : 4, new VfxKit.Particulas {
            radio = .09f, vidaMin = .14f, vidaMax = .4f, velMin = .38f, velMax = .98f,
            tamMin = .016f, tamMax = .053f, ascenso = pleno ? 1.45f : .38f, gravedad = .07f, alphaPico = 1f
        });
    }

    public static void Estallido(Unidad lobo, Unidad atacante)
    {
        var lomo = VfxKit.Pecho(lobo, .58f);
        var fx = Crear(lobo, lomo, 25, 18, true);
        fx.estallido = true;
        fx.duracion = .52f;
        fx.sentido = Sign(lobo.transform.position.x - atacante.transform.position.x);
        VfxKit.Destello(lomo, Brasa, .14f, .72f, .21f, .64f);
        VfxKit.Rafaga(lomo + Vector3.up * (.13f * fx.cas), Oro, Brasa, 24, new VfxKit.Particulas {
            radio = .17f, vidaMin = .16f, vidaMax = .48f, velMin = .7f, velMax = 1.55f,
            tamMin = .015f, tamMax = .046f, ascenso = .97f, gravedad = .18f
        });
    }

    void DibujarEstallido()
    {
        transform.position = VfxKit.Pecho(emisor, .58f);
        // Tres focos sobre las grietas del lomo. Cada uno se abre en dos puntas.
        float golpe = SmoothStep(0, 1, edad / .09f) * SmoothStep(0, 1, (duracion - edad) / .43f);
        for (int j = 0; j < lenguas; j++)
        {
            int foco = j / 6, capa = j % 3;
            bool ramal = j % 6 >= 3;
            float fase = edad * 23 + foco * 2.3f;
            float baseX = .025f + foco * .105f + .028f * Sin(edad * 14);
            float alto = (.18f + golpe * (foco == 1 ? .34f : .26f)) * (ramal ? .76f : 1f);
            Color tono = capa == 0 ? new Color(.75f,.019f,.001f) : capa == 1 ? Brasa : Oro;
            for (int i = 0; i <= pasos; i++)
            {
                float v = i / (float)pasos;
                float t = v * (1 - capa * .15f);
                float arco = t * (.04f * Sin(fase - 8 * t) + .017f * Sin(15 * t - fase));
                float abanico = .155f + golpe * ((foco - 1) * .118f - (ramal ? .28f : .025f));
                float x = baseX + arco + t * abanico;
                float y = alto * t + .026f * foco - .05f;
                float ancho = (.07f - .018f * capa) * (ramal ? .63f : 1f) * (.4f + .6f * golpe)
                    * (1 - v * v) * (1 + .24f * Sin(fase - t * 11));
                tono.a = golpe * SmoothStep(0, 1, v * 6) * (capa == 0 ? .82f : 1f);
                Seccion(j, i, new Vector3(sentido * x, y, 0) * cas, Vector3.right * (ancho * cas), tono);
            }
        }
    }

    void LateUpdate()
    {
        if (BattleManager.Instance && BattleManager.Instance.PausaCombateActiva) return;
        edad += Time.unscaledDeltaTime;
        if (!emisor || !emisor.gameObject.activeInHierarchy || emisor.HP_actual <= 0 || edad >= duracion)
        {
            Destroy(gameObject);
            return;
        }

        if (chorro)
        {
            parametros.SetFloat(EdadId, edad);
            chorro.SetPropertyBlock(parametros);
        }
        if (estallido) DibujarEstallido();
        else if (enBlanco) DibujarImpacto();
        else DibujarSoplo();
        malla.vertices = vertices;
        malla.colors = colores;
        malla.RecalculateBounds();
    }

    void Seccion(int j, int i, Vector3 centro, Vector3 radio, Color color)
    {
        int k = 2 * (j * (pasos + 1) + i);
        vertices[k] = centro - radio;
        vertices[k + 1] = centro + radio;
        colores[k] = colores[k + 1] = color;
    }

    void DibujarSoplo()
    {
        // El avance de la punta conserva las marcas de llegada. La base queda
        // pegada al belfo hasta que termina de exhalar y baja la cabeza.
        var boca = SecuenciaNPC.De(emisor)?.BocaIgnea() ?? origen;
        transform.position = boca;
        Vector3 eje = extremo - boca;
        float frente = Clamp01(edad / Viaje);
        float retirada = InverseLerp(Corte, duracion, edad);
        float cola = retirada * retirada;
        float fuerza = 1 - SmoothStep(0, 1, retirada);
        for (int j = 0; j < lenguas; j++)
        {
            bool central = j < Capas;
            int pluma = (j - Capas) / 2;
            bool interior = j % 2 != 0;
            float lado = pluma % 3 == 1 ? -1f : 1f;
            // Desfasar la salida de los mechones para abrir huecos entre puntas.
            float semilla = pluma * 2.4f;
            float ciclo = Repeat(edad * 1.67f + pluma * .618f, 1f);
            float punta = central ? frente : Min(frente * (.92f + .08f * Cos(semilla)), ciclo * 1.28f);
            float largo = .14f + .14f * (.5f + .5f * Sin(semilla));
            float baseT = central ? cola : Max(cola, punta - largo);
            float impulso = SmoothStep(0, 1, ciclo * 7) * SmoothStep(0, 1, (1 - ciclo) * 5);
            float penacho = (.195f + .102f * Sin(semilla + edad * 17)) * lado;
            Color tono = central ? (j == 0 ? new Color(.60f,.012f,.002f) : j == 1 ? Brasa :
                j == 2 ? new Color(1f,.44f,.018f) : Oro) : interior ? new Color(1f,.36f,.008f) : new Color(.86f,.038f,.003f);
            for (int i = 0; i <= pasos; i++)
            {
                float v = i / (float)pasos;
                float t = Lerp(baseT, Max(baseT, punta), v);
                float fase = 34 * t - edad * 56;
                float onda = Sin(fase) + .5f * Sin(fase * 2.42f + .65f);
                float abrir = SmoothStep(0, 1, t * 2.5f);
                float altura = .24f * SmoothStep(0, 1, t * 2) + abrir * (.026f * onda + .031f * Sin(t * 18 - edad * 31));
                float radio;
                if (central)
                {
                    float ancho = (.033f + .137f * Sqrt(t)) * (.92f + .21f * onda);
                    float escala = j == 0 ? 1.36f : j == 1 ? 1f : j == 2 ? .72f : .36f;
                    float borde = SmoothStep(0, 1, (1 - v) * 6);
                    radio = ancho * escala * (1 + abrir * .24f * Sin(fase * 1.82f + j)) * borde;
                    altura += abrir * .013f * j * Sin(fase * 1.31f + .42f * j);
                    tono.a = fuerza * (j == 0 ? .42f : j == 1 ? .73f : j == 2 ? .88f : .97f);
                }
                else
                {
                    float borde = Max(0, Sin(PI * v));
                    float curva = .065f * Sin(8 * v + semilla - edad * 18) * borde;
                    altura += abrir * (lado * .075f + penacho * v + curva);
                    radio = abrir * borde * (1 - .49f * v) * (interior ? .072f : .125f);
                    tono.a = fuerza * impulso * (interior ? .89f : .67f);
                }
                // Al soltar el soplo, adelgazar primero la raíz y terminar en punta.
                if (chorro) radio *= j == 0 ? 2.18f : central ? 1.40f : 1.56f;
                float cierre = Lerp(1, SmoothStep(0, 1, (t - cola) * 8), Clamp01(retirada * 4));
                tono.a *= cierre;
                Seccion(j, i, eje * t + Vector3.up * (altura * cas), Vector3.up * (radio * cas * cierre), tono);
            }
        }
    }

    void DibujarImpacto()
    {
        // Solo es la estela del impacto. La salvación se lee por altura y duración.
        transform.position = VfxKit.Pecho(emisor, .44f);
        float fase = edad * 16 + origen.x * 4;
        float vida = SmoothStep(0, 1, edad * 12) * SmoothStep(0, 1, (duracion - edad) / .38f);
        for (int j = 0; j < lenguas; j++)
        {
            int llama = j / 3, capa = j % 3;
            float a = fase + llama * 2.41f;
            float x = (llama - (pleno ? 2 : 1)) * .076f;
            float alto = (pleno ? .38f : .24f) * (.94f + .21f * Sin(a) - Abs(x) * 1.42f) * vida;
            Color tono = capa == 0 ? new Color(.77f,.025f,.003f) : capa == 1 ? Brasa : Oro;
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos * (1f - capa * .21f);
                float curva = t * (.047f * Sin(a - t * 6) + .024f * Sin(a * 1.42f - t * 9) + .041f * Sin(fase - t * 7));
                float ancho = (.069f - capa * .017f) * vida * (1 - t) * (.87f + .23f * Sin(a - t * 11));
                if (chorro) ancho *= capa == 0 ? 2.48f : 1.95f;
                Vector3 p = new Vector3(x + curva, alto * t + .049f * Sin(llama * 4 + origen.x * 2), 0);
                tono.a = (capa == 0 ? .64f : .9f) * vida * SmoothStep(0, 1, t * 6) * SmoothStep(0,1,(1 - i / (float)pasos) * 4);
                Seccion(j, i, p * cas, Vector3.right * (ancho * cas), tono);
            }
        }
    }

    void OnDestroy() { if (malla) Destroy(malla); }
}
