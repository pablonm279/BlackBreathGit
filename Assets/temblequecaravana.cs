using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

public class temblequecaravana : MonoBehaviour
{
    static readonly int Marcha = Animator.StringToHash("IsWalking");
    static readonly int Paso = Animator.StringToHash("Base Layer.Horse_Rig|Horse_Walk");
    static readonly int Quieto = Animator.StringToHash("Base Layer.Horse_Rig_Idle");
    static readonly int[] Telas = { 0x783c39, 0x505849, 0x665443, 0x454d51, 0x574445, 0x55523f, 0x51433c };
    static readonly int[] Pelajes = { 0xad8369, 0xbcb5a6, 0x766e68, 0xb0825f, 0x9c9b94, 0x8f6959, 0xc9c1ac };
    const int Bronce = 0xa18b65, Cuero = 0x44372f, Hierro = 0x373736, Lino = 0xb6a789, Madera = 0x795c43;

    Animator anim;
    Transform chasis, cuello, cola, conductor, llama;
    Light luzMapa;
    readonly Transform[] ruedas = new Transform[4];
    readonly Quaternion[] origenRuedas = new Quaternion[4];
    readonly List<Mesh> mallas = new();
    Material adornos, superficies;

    Mesh bandera, riendas, guarniciones;
    Renderer pañoRender;
    IdentidadCaravana identidadPaño;
    int[] carasPañoPlano, carasPañoOriginal;
    Texture2D texturaPaño;
    Material materialPañoPersonalizado;
    MaterialPropertyBlock bloquePaño;
    int primerVerticeAsta, finVerticeAsta;
    V pieEstandarte, puntoSuperiorPaño;
    bool destacarLiderMapa;
    const float EscalaCarroPrincipal = 1.03f;
    const float EscalaLocalEstandarte = 1.10f / EscalaCarroPrincipal;
    const float EscalaVisualPaño = 1.15f;
    static V EscalarVisualPaño(V vertice, V ancla) => ancla + (vertice - ancla) * EscalaVisualPaño;
    Transform cabeza;
    V anclajeBocado, baseChasis;
    readonly V[] cinta = new V[36];
    V[] patron, ondeo;
    int indice, tela;
    float avance, ritmo, fase;
    V anterior;
    bool andando;
    internal Transform Bastidor { get; private set; }
    // Extremo de las varas junto al caballo y distancia hasta el eje trasero, en el modelo.
    static readonly V EngancheTiro = new(0, 2.29f, .96f);
    const float LargoHastaEjeTrasero = .96f + 10.05f;
    V ejeTraseroAnterior, engancheAnterior;
    bool tiroInicializado;

    static Color ColorDe(int rgb)
    {
        Color c = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
    }

    void Awake()
    {
        anim = GetComponent<Animator>();
        Transform raiz = transform.Find("Horse/Horse_Rig/Horse_Rig_ROOT");
        if (!raiz || !anim) { enabled = false; return; }
        // La luz de relleno del prefab se solapa con las de los demás carros a escala de mapa.
        Transform relleno = transform.Find("Point Light");
        if (relleno && relleno.TryGetComponent<Light>(out var luzFija))
            luzFija.enabled = false;

        chasis = raiz.Find("Caravan_Rig_ROOT");
        cola = raiz.Find("Horse_Rig_Tail_01");
        cuello = raiz.Find("Horse_Rig_Spine_01/Horse_Rig_Spine_02/Horse_Rig_Spine_Top/Horse_Rig_Neck_01SHJnt");
        string[] ejes = { "FL", "FR", "RL", "RR" };
        for (int i = 0; i < 4; i++)
        {
            ruedas[i] = chasis.Find("Caravan_Rig_" + ejes[i]);
            origenRuedas[i] = ruedas[i].localRotation;
        }

        // El orden de hermanos cambia al activar seguidores. Su contenedor conserva el número.
        if (transform.parent)
        {
            string nombre = transform.parent.name;
            for (int i = 1; i <= 6; i++)
                if (nombre.StartsWith("CaravanaFollower" + i)) indice = i;
            foreach (Transform hijo in transform.parent)
                if (hijo.TryGetComponent<CaravanTorchLight>(out var antorcha))
                    luzMapa = antorcha.GetComponent<Light>();
        }
        fase = indice * 2.382f;
        tela = Telas[indice];
        adornos = new Material(Resources.Load<Shader>("Caravana/Adornos"));
        adornos.SetFloat("_Convoy", 1);
        superficies = new Material(adornos);
        superficies.SetFloat("_Piel", 1);
        var todos = raiz.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < 4; i++)
        {
            patas[i] = new Pata(transform, todos, i);
            var rueda = transform.Find("Caravan_01.00" + (i + 1)).GetComponent<Renderer>();
            Tenir(rueda, 0x93816d);
        }
        var carro = transform.Find("Caravan_01").GetComponent<SkinnedMeshRenderer>();
        var piezas = new Piezas();
        if (indice % 2 == 0)
        {
            Tenir(carro, indice == 0 ? 0xc2b094 : indice == 2 ? 0xa08c72 : indice == 4 ? 0x918a80 : 0x89745c);
            Cubierta(piezas);
        }
        else
        {
            carro.gameObject.SetActive(false);
            Carga(piezas);
        }
        if (indice == 0) Estandarte(piezas);
        if (luzMapa) Antorcha(piezas);
        Bastidor = Montar("Guarniciones", piezas, chasis);
        guarniciones = Bastidor.GetComponent<MeshFilter>().sharedMesh;
        Cochero();
        Caballo(raiz);
    }

    void Tenir(Renderer r, int tono, bool cochero = false, bool caballo = false)
    {
        var bloque = new MaterialPropertyBlock();
        Material anterior = r.sharedMaterial;
        if (!anterior) return;
        r.sharedMaterial = superficies;
        r.GetPropertyBlock(bloque);
        if (anterior.mainTexture) bloque.SetTexture("_MainTex", anterior.mainTexture);
        V escala = anterior.mainTextureScale, offset = anterior.mainTextureOffset;
        bloque.SetVector("_MainTex_ST", new Vector4(escala.x, escala.y, offset.x, offset.y));
        if (caballo) bloque.SetFloat("_Pelaje", 1);
        if (cochero) bloque.SetFloat("_Cochero", 1);
        bloque.SetColor("_Color", (Color)new Color32((byte)(tono >> 16), (byte)(tono >> 8), (byte)tono, 255));
        r.SetPropertyBlock(bloque);
    }

    Transform Crear(string nombre, Mesh m, Material mat, Transform padre)
    {
        var obj = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        obj.layer = gameObject.layer;
        obj.GetComponent<MeshFilter>().sharedMesh = m;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        obj.transform.SetParent(transform, false);
        obj.transform.SetParent(padre, true);
        mallas.Add(m);
        return obj.transform;
    }

    Transform Montar(string nombre, Piezas p, Transform padre)
        => Crear(nombre, p.Malla(), adornos, padre);

    void Cubierta(Piezas p)
    {
        // Costillas de cuero y paño deshilachado sobre los arcos de la lona.
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { -5.51f, -7.08f, -9.19f, -11.2f })
            {
                V a = new(s * 1.91f, 2.84f, z), b = new(s * 1.89f, 5.57f, z);
                V c = new(s * 1.34f, 5.86f, z), d = new(0, 6.15f, z);
                p.Palo(a, b, .085f, Cuero); p.Palo(b, c, .085f, Cuero); p.Palo(c, d, .085f, Cuero);
                p.Caja(new(s * 1.94f, 3.5f, z), new(.1f, .27f, .24f), Bronce);
            }
            float x = s * 1.98f;
            for (int j = 0; j < 24; j++)
            {
                float z = -5.32f - j * .253f;
                float Caida(int n) => 5.34f - .28f * Mathf.PerlinNoise(n * .64f, indice + 1.2f);
                float corte = (j + indice) % 7 == 1 ? .19f : .013f;
                p.Quad(new(x, 5.56f, z), new(x, 5.56f, z - .253f),
                    new(x, Caida(j + 1) + corte, z - .253f), new(x, Caida(j), z), tela);
            }
            if (indice == 0 || indice == 4)
            {
                // Paño sobre el lomo de la cubierta, visible desde la cámara alta.
                V a = new(s * 1.86f, 5.65f, -7.2f), b = new(s * 1.28f, 5.94f, -7.2f), c = new(0, 6.21f, -7.2f);
                V largo = V.back * 1.87f;
                p.Quad(a, b, b + largo, a + largo, tela);
                p.Quad(b, c, c + largo, b + largo, tela);
                foreach (V d in new[] { V.zero, largo })
                {
                    p.Palo(a + d, b + d, .045f, Bronce);
                    p.Palo(b + d, c + d, .045f, Bronce);
                }
                p.Quad(a, a + largo, new(x, 5.48f, -9.07f), new(x, 5.48f, -7.2f), tela);
            }
            p.Caja(new(x, 5.54f, -8.36f), new(.09f, .12f, 6.12f), tela);
            p.Caja(new(x, 3.04f, -8.36f), new(.12f, .14f, 6.12f), Madera);
            if (indice != 0) continue;
            V escudo = new(s * 2.05f, 4.16f, -8.12f);
            p.Rombo(escudo, .67f, .93f, Cuero);
            p.Rombo(escudo + V.right * s * .03f, .62f, .88f, tela);
            p.Rombo(escudo + V.right * s * .06f, .16f, .51f, Bronce);
        }
    }

    void Carga(Piezas p)
    {
        // Caja de tablones, dos ejes, banco y varas del tiro.
        foreach (float z in new[] { -4.33f, -10.05f })
            p.Palo(new(-2.48f, z < -8 ? 1.45f : 1.23f, z), new(2.48f, z < -8 ? 1.45f : 1.23f, z), .19f, Hierro);
        p.Caja(new(0, 1.75f, -7.23f), new(3.62f, .56f, 8.1f), Cuero);
        p.Caja(new(0, 3.23f, -4.84f), new(3.5f, .92f, .83f), Cuero);
        p.Caja(new(0, 3.69f, -4.84f), new(3.66f, .16f, .93f), Madera);
        p.Caja(new(0, 3.96f, -5.26f), new(3.66f, .67f, .14f), Madera);
        foreach (int s in new[] { -1, 1 })
        {
            p.Palo(new(s * 1.16f, 1.57f, -3.42f), new(s * .84f, 2.29f, .96f), .1f, Cuero);
            p.Palo(new(s * .84f, 2.29f, .96f), new(s * .49f, 2.34f, .96f), .11f, Hierro);
            for (int j = 0; j < 3; j++)
                p.Caja(new(s * 1.84f, 1.88f + j * .38f, -7.21f), new(.12f, .35f, 8.14f), j == 1 ? 0x584537 : 0x654c37);
            for (int j = 0; j < 5; j++)
                p.Caja(new(s * 1.92f, 2.26f, -3.29f - j * 1.94f), new(.15f, 1.23f, .16f), Cuero);
        }
        p.Caja(new(0, 2.43f, -7.23f), new(3.64f, .72f, 8.1f), Cuero);
        p.Caja(new(0, 2.73f, -8.29f), new(3.75f, .24f, 5.91f), Cuero);
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { -5.62f, -8.22f, -11.02f })
                p.Caja(new(s * 1.92f, 3.28f, z), new(.16f, 1.42f, .16f), Cuero);
            for (int i = 0; i < 2; i++)
                p.Caja(new(s * 1.97f, 3.14f + i * .46f, -8.32f), new(.12f, .32f, 5.88f), i == 0 ? Madera : tela);
        }
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 2; i++)
            {
                V a = new(i * 1.76f - .88f, 2.85f, -6.44f - j * 1.85f);
                if (indice == 1 || (indice == 5 && j == 2))
                {
                    p.Tubo(a, a + V.up * 1.15f, .65f, .84f, Madera, 12);
                    p.Tubo(a + V.up * 1.15f, a + V.up * 2.3f, .84f, .65f, Madera, 12);
                    foreach (float h in new[] { .18f, .85f, 1.45f, 2.04f })
                    {
                        float r = h < .3f || h > 2 ? .73f : .85f;
                        p.Tubo(a + V.up * h, a + V.up * (h + .12f), r, r, Hierro, 12);
                    }
                }
                else
                {
                    int niveles = indice == 3 && (j == 1 || i == 0 && j == 2) ? 2 : 1;
                    for (int k = 0; k < niveles; k++)
                    {
                        V c = a + V.up * (.77f + 1.54f * k);
                        p.Caja(c, new(1.69f, 1.53f, 1.76f), k == 0 ? Madera : Cuero);
                        foreach (float z in new[] { -.7f, .7f })
                            p.Caja(c + V.forward * z, new(1.76f, 1.58f, .13f), k == 0 ? Cuero : Madera);
                        p.Palo(c + new V(i == 0 ? -.86f : .86f, -.68f, -.71f), c + new V(i == 0 ? -.86f : .86f, .68f, .71f), .09f, Cuero);
                    }
                }
            }
        if (indice == 5)
        {
            for (int i = 0; i < 3; i++)
            {
                V a = new(-1.89f, i == 2 ? 5.85f : 4.94f, i == 2 ? -7.44f : -6.73f - i * 1.4f);
                p.Tubo(a, a + V.right * 3.78f, .64f, .64f, i == 1 ? tela : 0x907d63);
                foreach (float x in new[] { .54f, 3.19f })
                    p.Tubo(a + V.right * x, a + V.right * (x + .14f), .67f, .67f, Cuero);
            }
        }
    }

    void Estandarte(Piezas p)
    {
        V pie = pieEstandarte = new(-1.43f, 2.54f, -3.86f);
        primerVerticeAsta = p.puntos.Count;
        p.Palo(pie, pie + V.up * 6.73f, .085f, Cuero);
        p.Tubo(pie + V.up * 6.59f, pie + V.up * 6.94f, .19f, 0, Bronce);
        finVerticeAsta = p.puntos.Count;
        var f = new Piezas();
        V B(float u, float h) => new(-1.43f, 9.02f - h, -3.86f - u);
        puntoSuperiorPaño = B(0, 0);
        for (int i = 0; i < 16; i++)
        {
            float u = i * .23f, v = u + .23f;
            float Corte(float z) => Mathf.Max(0, z - 2.74f) * .91f;
            void Banda(float a, float b, float c, float d, int color)
                => f.Quad(B(u, a), B(v, b), B(v, d), B(u, c), color);
            Banda(0, 0, .1f, .1f, Cuero);
            Banda(1.66f, 1.66f, 1.73f + .06f * Mathf.Sin(i * 4), 1.74f, Cuero);
            Banda(.1f, .1f, .88f - Corte(u), .88f - Corte(v), tela);
            Banda(.88f + Corte(u), .88f + Corte(v), 1.66f, 1.66f, tela);
        }
        carasPañoPlano = f.caras.ToArray();
        foreach (int s in new[] { -1, 1 })
        {
            V c = B(1.32f, .88f) + V.right * s * .035f;
            f.Rombo(c, .64f, .67f, Bronce);
            f.Rombo(c + V.right * s * .015f, .38f, .49f, tela);
            f.Rombo(c + V.right * s * .03f, .14f, .31f, Lino);
        }
        bandera = f.Malla();
        bandera.MarkDynamic();
        patron = bandera.vertices;
        ondeo = new V[patron.Length];
        carasPañoOriginal = bandera.triangles;
        var uv = new Vector2[patron.Length];
        for (int i = 0; i < uv.Length; i++)
            uv[i] = new Vector2((-3.86f - patron[i].z) / 3.68f, 1 - (9.02f - patron[i].y) / 1.76f);
        bandera.uv = uv;
        // Solo la tela partiendo de su unión superior existente. Mantener UV y patrón de viento.
        for (int i = 0; i < patron.Length; i++)
            ondeo[i] = EscalarVisualPaño(patron[i], puntoSuperiorPaño);
        bandera.vertices = ondeo;
        bandera.RecalculateBounds();
        pañoRender = Crear("Estandarte de la avanzada", bandera, adornos, chasis).GetComponent<Renderer>();
    }

    internal void DistinguirCabezaDeCaravana()
    {
        if (destacarLiderMapa || !bandera || !guarniciones || !chasis) return;
        destacarLiderMapa = true;
        V Escalar(V v) => pieEstandarte + (v - pieEstandarte) * EscalaLocalEstandarte;
        V[] soporte = guarniciones.vertices;
        for (int i = primerVerticeAsta; i < finVerticeAsta; i++) soporte[i] = Escalar(soporte[i]);
        guarniciones.vertices = soporte;
        guarniciones.RecalculateBounds();
        for (int i = 0; i < patron.Length; i++) patron[i] = Escalar(patron[i]);
        puntoSuperiorPaño = Escalar(puntoSuperiorPaño);

        var p = new Piezas();
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (float z in new[] { -5.57f, -11.12f })
            {
                V c = new(s * 1.99f, 3.63f, z);
                p.Caja(c, new(.24f, .88f, .42f), 0x84653e);
                p.Rombo(c + V.right * s * .128f, .14f, .30f, Bronce);
            }
            V medallon = new(s * 2.15f, 4.16f, -8.12f);
            foreach (float z in new[] { -.42f, .42f })
                p.Rombo(medallon + V.forward * z, .086f, .215f, Bronce);
        }
        Montar("Herrajes del carro principal", p, chasis);
    }

    void Antorcha(Piezas p)
    {
        V a = new(-1.85f, 2.74f, -3.48f), b = new(-2.16f, 5.36f, -3.31f);
        p.Palo(a, b, .105f, Cuero);
        p.Tubo(b - V.up * .38f, b, .17f, .31f, Hierro);
        p.Tubo(b - V.up * .12f, b + V.up * .025f, .32f, .32f, Bronce);
        p.Tubo(b + V.up * .026f, b + V.up * .05f, .245f, .24f, Hierro);
        var fuego = new Piezas();
        fuego.Tubo(V.zero, V.up * .39f, .24f, .31f, 0xff7115, 7, true);
        fuego.Tubo(V.up * .39f, new(.14f, 1.09f, -.22f), .31f, 0, 0xff5710, 7, true);
        fuego.Tubo(new(-.17f, 0, 0), new(-.22f, .73f, .06f), .2f, 0, 0xffda62, 6, true);
        llama = Montar("Llama", fuego, chasis);
        llama.position = transform.TransformPoint(b);
        llama.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // La luz del mapa ya ilumina el camino. La llama solo aporta el efecto visual.
        llama.gameObject.SetActive(false);
    }

    void Cochero()
    {
        const string ruta = "ObjetosMapa/CocheroCaravana/Cochero";
        var m = Resources.Load<Mesh>(ruta);
        var mat = Resources.Load<Material>(ruta);
        if (!m || !mat) return;
        conductor = new GameObject("Cochero").transform;
        conductor.gameObject.layer = gameObject.layer;
        conductor.SetParent(transform, false);
        conductor.localPosition = new(.16f, 3.765f, -4.72f);
        conductor.SetParent(chasis, true);
        conductor.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
        var r = conductor.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        Tenir(r, indice % 2 == 0 ? 0xc8bba8 : 0xb7b6af, cochero: true);
        var ropa = new Piezas();
        ropa.Tubo(new(0, .74f, 0), new(0, 1.14f, .04f), .58f, .32f, tela);
        ropa.Tubo(new(0, 1.08f, .04f), new(0, 1.17f, .04f), .39f, .39f, indice % 2 == 0 ? Bronce : Lino);
        if (indice % 3 == 0)
        {
            ropa.Tubo(new(0, 1.49f, .04f), new(0, 1.55f, .04f), .6f, .59f, Cuero);
            ropa.Tubo(new(0, 1.54f, .04f), new(0, 1.83f, .04f), .39f, .3f, Cuero);
            ropa.Tubo(new(0, 1.55f, .04f), new(0, 1.63f, .04f), .4f, .37f, Bronce);
        }
        else if (indice % 3 == 1)
        {
            ropa.Tubo(new(0, 1.4f, .02f), new(0, 1.66f, .02f), .37f, .35f, tela);
            ropa.Tubo(new(0, 1.66f, .02f), new(0, 1.84f, -.34f), .35f, .07f, tela);
        }
        else ropa.Tubo(new(0, 1.46f, .02f), new(0, 1.69f, .02f), .38f, .28f, Lino);
        var traje = Montar("Manto", ropa, conductor);
        traje.localPosition = V.zero;
        traje.localRotation = Quaternion.identity;
        traje.localScale = V.one;
        conductor.localScale *= 1f + (indice % 3 - 1) * .055f;
    }

    void Caballo(Transform raiz)
    {
        var caballo = transform.Find("horse_model");
        if (caballo) Tenir(caballo.GetComponent<Renderer>(), Pelajes[indice], caballo: true);
        cabeza = cuello.Find("Horse_Rig_Neck_02SHJnt/Horse_Rig_Neck_03SHJnt/Horse_Rig_Neck_Top/Horse_Rig_Head_Top");
        if (cabeza && conductor)
        {
            anclajeBocado = cabeza.InverseTransformPoint(transform.TransformPoint(new V(0, 3.83f, 2.63f)));
            var tiras = new Piezas();
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 8; j++)
                {
                    int k = i * 18 + j * 2;
                    tiras.caras.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
            for (int i = 0; i < cinta.Length; i++)
            {
                tiras.puntos.Add(V.zero);
                tiras.colores.Add(ColorDe(0x43281b));
            }
            riendas = tiras.Malla();
            riendas.MarkDynamic();
            Crear("Riendas", riendas, adornos, transform);
            TensarRiendas(0);
        }
        var crin = new Piezas();
        int pelo = indice == 3 || indice == 6 ? 0x897963 : 0x272322;
        float largo = .27f + .07f * (indice % 3);
        V Borde(float u) => new(0, 3.12f + u * 1.16f, .58f + u * 1.18f);
        for (int i = 0; i < 12; i++)
        {
            V a = Borde(i / 12f), b = Borde((i + 1) / 12f);
            V cresta = new(0, .11f, -.12f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                V lomo = new(lado * .19f, -.13f, .03f);
                V punta = new(lado * .26f, -.22f, -largo * (.82f + .18f * Mathf.Sin(i * 4 + fase)));
                crin.Quad(a + cresta, b + cresta, b + lomo, a + lomo, pelo);
                crin.Tri(a + lomo, b + lomo, a + punta, pelo);
                crin.Tri(a + cresta, b + lomo, a + punta, pelo);
            }
        }
        Montar("Crin", crin, cuello);
        var manta = new Piezas();
        foreach (int s in new[] { -1, 1 })
        {
            V u = new(s * .705f, 2.72f, -.62f);
            manta.Quad(u + V.forward * .65f, u - V.forward * .65f, new(0, 3.29f, -1.27f), new(0, 3.29f, .03f), tela);
            V a = u + V.forward * .65f, b = u - V.forward * .65f, c = u - V.up * .78f;
            manta.Tri(a, b, c, tela);
            manta.Palo(a, c, .032f, Cuero); manta.Palo(b, c, .032f, Cuero);
        }
        Montar("Gualdrapa", manta, raiz.Find("Horse_Rig_Spine_01"));
    }

    void TensarRiendas(float paso)
    {
        V boca = transform.InverseTransformPoint(cabeza.TransformPoint(anclajeBocado));
        for (int i = 0; i < 2; i++)
        {
            float lado = i * 2 - 1;
            V mano = transform.InverseTransformPoint(conductor.TransformPoint(new V(lado * .25f, .56f, .79f)));
            for (int j = 0; j <= 8; j++)
            {
                float u = j * .125f;
                V p = V.Lerp(mano, boca + V.right * lado * .18f, u);
                p.x += lado * .46f * Mathf.Sin(u * Mathf.PI);
                p.y -= (.54f + .06f * Mathf.Sin(paso)) * 4 * u * (1 - u);
                int k = i * 18 + j * 2;
                cinta[k] = p;
                cinta[k + 1] = p + V.up * .045f + V.right * lado * .023f;
            }
        }
        riendas.vertices = cinta;
        riendas.RecalculateNormals();
        riendas.RecalculateBounds();
    }

    // Los cuatro apoyos se calculan en el espacio del caballo, antes de la escala del mapa.
    const float Zancada = 4.2f;
    const float CiclosPorSegundoMax = .85f;
    float cicloPaso;
    readonly Pata[] patas = new Pata[4];
    float mezclaPaso;

    sealed class Pata
    {
        readonly Transform modelo;
        readonly Transform[] huesos = new Transform[5];
        readonly Quaternion[] rotaciones = new Quaternion[4];
        readonly V[] posiciones = new V[5];
        readonly V[] reposo = new V[5];
        readonly V[] meta = new V[5];
        readonly float[] largo = new float[4];
        readonly V apoyo;
        readonly bool delante;
        readonly float desfase;

        public Pata(Transform modelo, Transform[] todos, int numero)
        {
            this.modelo = modelo;
            delante = numero % 2 == 1;
            desfase = numero * .25f;
            string prefijo = "Horse_Rig_" + (numero < 2 ? "l_" : "r_") + (delante ? "FrontLeg_" : "HindLeg_");
            string[] nombres = { "Hip", "Knee1", "Knee2", "Ankle", "Ball" };
            for (int j = 0; j < 5; j++)
            {
                string id = prefijo + nombres[j] + (delante && j >= 2 ? "SHJnt" : "");
                huesos[j] = System.Array.Find(todos, h => h.name == id);
                reposo[j] = huesos[j].localPosition;
                if (j > 0) largo[j - 1] = V.Distance(Local(j - 1), Local(j));
            }
            apoyo = Local(4);
        }

        internal V Casco => huesos[4].position;
        V Local(int j) => modelo.InverseTransformPoint(huesos[j].position);

        public void Restaurar()
        {
            for (int j = 0; j < 5; j++)
            {
                huesos[j].localPosition = posiciones[j];
                if (j < 4) huesos[j].localRotation = rotaciones[j];
            }
        }

        // Intersección de los arcos de dos huesos en el plano de la marcha.
        static V Articulacion(V a, V b, float l1, float l2, float sentido)
        {
            V eje = b - a;
            float d = Mathf.Max(.001f, eje.magnitude);
            eje /= d;
            float x = (d * d + l1 * l1 - l2 * l2) / (2 * d);
            float y = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            return a + eje * x + V.Cross(eje, V.right).normalized * (sentido * y);
        }

        public void Posar(float ciclo, float peso)
        {
            for (int j = 0; j < 5; j++)
            {
                posiciones[j] = huesos[j].localPosition;
                if (j < 4) rotaciones[j] = huesos[j].localRotation;
            }
            if (peso <= 0) return;

            // El clip estira las cañas en algunos fotogramas. Mantener su longitud al resolver.
            for (int j = 1; j < 5; j++)
                huesos[j].localPosition = V.Lerp(posiciones[j], reposo[j], peso);

            // Durante el apoyo el casco retrocede a velocidad constante.
            // Al despegar recupera la zancada con velocidad y aceleración continuas.
            const float contacto = .54f;
            float u = Mathf.Repeat(ciclo - desfase, 1);
            float v = Mathf.Clamp01((u - contacto) / (1 - contacto));
            float recuperar = v * v * v * (10 + v * (-15 + 6 * v));
            float arco = 16 * v * v * (1 - v) * (1 - v);
            float giro = arco * (1.3f - .9f * v);
            meta[4] = apoyo + V.forward * (Zancada * (contacto * .5f - u + recuperar));
            meta[4].y = -.035f + arco * (delante ? .35f : .30f);
            float angulo = delante ? .28f - 1.14f * giro : .45f - .64f * giro;
            meta[3] = meta[4] + new V(0, Mathf.Cos(angulo), -Mathf.Sin(angulo)) * largo[3];
            meta[0] = Local(0);
            float superior = largo[0] + largo[1] - (delante ? .004f : .024f) - arco * .029f;
            float alcance = superior + largo[2] - .005f;
            V hacia = meta[0] - meta[3];
            if (hacia.magnitude > alcance) meta[0] = meta[3] + hacia.normalized * alcance;
            meta[2] = Articulacion(meta[0], meta[3], superior, largo[2], delante ? 1 : -1);
            meta[1] = Articulacion(meta[0], meta[2], largo[0], largo[1], delante ? -1 : 1);


            for (int j = 0; j < 4; j++)
            {
                Transform h = huesos[j];
                if (j == 0) h.position = V.Lerp(h.position, modelo.TransformPoint(meta[0]), peso);
                V objetivo = h.parent.InverseTransformVector(modelo.TransformVector(meta[j + 1] - meta[j]));
                V actual = h.localRotation * huesos[j + 1].localPosition;
                Quaternion correccion = Quaternion.FromToRotation(actual, objetivo);
                h.localRotation = Quaternion.Slerp(Quaternion.identity, correccion, peso) * rotaciones[j];
            }
        }
    }


    Quaternion baseCuello, baseCola, rotacionChasis;
    V escalaChasis;
    float inercia, relieve, ladeo, cabeceo;
    bool conPose;

    void OnEnable()
    {
        anterior = transform.position;
        tiroInicializado = false;
        andando = false;
        ritmo = mezclaPaso = inercia = relieve = ladeo = cabeceo = 0;
    }

    void RestaurarPose()
    {
        if (!conPose) return;
        foreach (var pata in patas) pata.Restaurar();
        chasis.localPosition = baseChasis;
        chasis.localRotation = rotacionChasis;
        if (destacarLiderMapa) chasis.localScale = escalaChasis;
        cuello.localRotation = baseCuello;
        cola.localRotation = baseCola;
        conPose = false;
    }

    void OnDisable() => RestaurarPose();

    void Update() => Avanzar(Time.deltaTime);

    void Avanzar(float dt)
    {
        RestaurarPose();
        bool marcha = anim.GetBool(Marcha);
        if (marcha != andando)
        {
            andando = marcha;
            // El clip de paso dura 55 fotogramas a 24 Hz, con unos 2,6 unidades locales por ciclo.
            anim.CrossFadeInFixedTime(marcha ? Paso : Quieto, .18f, 0, marcha ? Mathf.Repeat(cicloPaso + fase, 1) * 2.29f : fase % 10);
        }
        V delta = transform.position - anterior;
        anterior = transform.position;
        float desnivel = delta.y / Mathf.Max(.001f, transform.TransformVector(V.up).magnitude);
        delta.y = 0;
        float tramo = delta.magnitude / Mathf.Max(.001f, transform.TransformVector(V.forward).magnitude);
        if (tramo > 5 || !andando) tramo = 0;
        avance += tramo;
        // Las ruedas siguen la distancia real. Limitar el paso del caballo en tramos rápidos.
        float incremento = Mathf.Min(tramo / Zancada, dt * CiclosPorSegundoMax);
        cicloPaso = Mathf.Repeat(cicloPaso + incremento, 2);
        mezclaPaso = Mathf.MoveTowards(mezclaPaso, andando ? 1 : 0, dt * 5);
        float velocidad = tramo / Mathf.Max(.001f, dt);
        float respuesta = 1 - Mathf.Exp(-10 * dt);
        inercia = Mathf.Lerp(inercia, Mathf.Clamp((velocidad - ritmo) * .45f, -1, 1), respuesta);
        ritmo = Mathf.Lerp(ritmo, velocidad, respuesta);
        float pendiente = tramo > .001f ? Mathf.Clamp(desnivel / tramo, -.3f, .3f) : 0;
        // Cada rueda encuentra el mismo perfil irregular al llegar a la misma distancia.
        float Suelo(float z, float lado) => Mathf.PerlinNoise(z * .69f + 90, 7 + lado) - .5f;
        float izq = Suelo(avance, 0), der = Suelo(avance, 1);
        float frente = (izq + der) * .5f;
        float atras = (Suelo(avance - 5.72f, 0) + Suelo(avance - 5.72f, 1)) * .5f;
        float filtro = 1 - Mathf.Exp(-19 * dt);
        relieve = Mathf.Lerp(relieve, (frente + atras) * .11f, filtro);
        ladeo = Mathf.Lerp(ladeo, (izq - der) * 2.6f, filtro);
        cabeceo = Mathf.Lerp(cabeceo, (atras - frente) * 1.7f - pendiente * 2, filtro);
        if (dt > 0) anim.speed = andando ? Mathf.Max(.2f, incremento / dt * (2.29f / 2.9f)) : 1;
    }

    void LateUpdate() => Posar(Time.time);

    void ArticularTiro()
    {
        V enganche = transform.TransformPoint(EngancheTiro);
        V ejeLocal = V.forward;
        if (tiroInicializado && transform.InverseTransformVector(enganche - engancheAnterior).sqrMagnitude
            < LargoHastaEjeTrasero * LargoHastaEjeTrasero)
        {
            // El enganche tira desde la posición que ocupaban las ruedas el cuadro anterior.
            V haciaTiro = EngancheTiro - transform.InverseTransformPoint(ejeTraseroAnterior);
            float angulo = Mathf.Clamp(Mathf.Atan2(haciaTiro.x, haciaTiro.z) * Mathf.Rad2Deg, -32f, 32f);
            ejeLocal = Quaternion.AngleAxis(angulo, V.up) * V.forward;
            var padre = chasis.parent;
            V pivote = padre.InverseTransformPoint(enganche);
            Quaternion giro = Quaternion.AngleAxis(angulo, padre.InverseTransformDirection(transform.up));
            chasis.localPosition = pivote + giro * (chasis.localPosition - pivote);
            chasis.localRotation = giro * chasis.localRotation;
        }
        ejeTraseroAnterior = transform.TransformPoint(EngancheTiro - ejeLocal * LargoHastaEjeTrasero);
        engancheAnterior = enganche;
        tiroInicializado = true;
    }

    void Posar(float t)
    {
        Vector4 altura = transform.worldToLocalMatrix.GetRow(1);
        adornos.SetVector("_Altura", altura);
        superficies.SetVector("_Altura", altura);
        float ciclo = cicloPaso + fase;
        float paso = ciclo * (2 * Mathf.PI);
        float mezcla = Mathf.SmoothStep(0, 1, mezclaPaso);
        foreach (var pata in patas) pata.Posar(ciclo, mezcla);
        float peso = Mathf.Clamp01(ritmo * .32f);
        for (int i = 0; i < 4; i++)
            ruedas[i].localRotation = Quaternion.AngleAxis(avance * Mathf.Rad2Deg / (i < 2 ? 1.26f : 1.48f), V.right) * origenRuedas[i];

        // El Animator escribe la pose base antes de LateUpdate.
        baseChasis = chasis.localPosition;
        rotacionChasis = chasis.localRotation;
        if (destacarLiderMapa)
        {
            // Escalar solo el conjunto del carro (no caballo, conductor, camara
            // ni raiz logica). El enganche trasero conserva su punto y la base
            // de las ruedas conserva su altura respecto al suelo.
            escalaChasis = chasis.localScale;
            V ancla = chasis.parent.InverseTransformPoint(transform.TransformPoint(new V(0, 0, -11.32f)));
            chasis.localPosition += (baseChasis - ancla) * (EscalaCarroPrincipal - 1f);
            chasis.localScale = escalaChasis * EscalaCarroPrincipal;
        }
        chasis.localPosition += V.up * (peso * (.026f * Mathf.Sin(2 * paso) + relieve));
        chasis.localRotation = rotacionChasis * Quaternion.Euler(peso * cabeceo - .48f * inercia, 0, peso * ladeo);
        ArticularTiro();
        baseCuello = cuello.localRotation;
        baseCola = cola.localRotation;
        conPose = true;
        float reposo = 1 - mezcla;
        float mirada = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, .95f, Mathf.Sin(t * .78f + fase)));
        cuello.Rotate(transform.up, reposo * mirada * 6 * Mathf.Sin(t * .93f + fase), Space.World);
        cuello.Rotate(transform.right, Mathf.Sin(1.6f * t + fase) * 1.8f + reposo * mirada * 4f + peso * 2.7f * Mathf.Sin(2 * paso - .6f), Space.World);
        cola.Rotate(transform.forward, Mathf.Sin(t * 2.6f + fase) * (5 + 12 * mirada) + 5 * peso * Mathf.Sin(paso * .5f), Space.World);
        if (conductor) conductor.localRotation = Quaternion.Euler(
            1.6f * Mathf.Sin(t * 1.9f + fase) + peso * (3 * Mathf.Sin(2 * paso - .6f) - cabeceo) - 3 * inercia,
            reposo * 4 * Mathf.Sin(t * .63f + fase), peso * (2 * Mathf.Sin(paso) - .45f * ladeo));
        if (riendas) TensarRiendas(paso);
        if (bandera)
        {
            ActualizarIdentidadPaño();
            for (int i = 0; i < patron.Length; i++)
            {
                V v = patron[i];
                float u = (-3.86f - v.z) / 3.68f;
                float onda = u * 8 - t * (3 + 2 * peso);
                v.x += u * (.41f * Mathf.Sin(onda) + .12f * Mathf.Sin(onda * 2 + v.y));
                v.y += u * (.16f * Mathf.Cos(onda) - .42f + .29f * peso);
                ondeo[i] = EscalarVisualPaño(v, puntoSuperiorPaño);
            }
            bandera.vertices = ondeo;
            bandera.RecalculateNormals();
            bandera.RecalculateBounds();
        }
        if (llama)
        {
            bool encendida = luzMapa && luzMapa.isActiveAndEnabled && luzMapa.intensity > .005f;
            if (llama.gameObject.activeSelf != encendida) llama.gameObject.SetActive(encendida);
            if (!encendida) return;
            float f = .87f + .16f * Mathf.Sin(t * 17 + fase) + .12f * Mathf.Sin(t * 27 + fase);
            llama.localScale = new(1, f, 1);
            llama.localRotation = Quaternion.Euler(-10 * peso + 6 * Mathf.Sin(9 * t + fase), 0, 9 * Mathf.Sin(13 * t + fase));
        }
    }

    internal V CentroRueda(int i) => ruedas[i].position;
    internal V PosicionCasco(int i) => patas[i].Casco;
    internal Mesh Paño => bandera;
    internal Texture2D TexturaPaño { get { if (bandera) ActualizarIdentidadPaño(); return texturaPaño; } }

    void ActualizarIdentidadPaño()
    {
        var campaña = CampaignManager.Instance;
        var identidad = campaña ? campaña.IdentidadVisualCaravana : null;
        if (identidad == identidadPaño) return;
        identidadPaño = identidad;
        if (texturaPaño) Destroy(texturaPaño);
        texturaPaño = string.IsNullOrEmpty(identidad?.fondo) ? null : EstandartesCaravana.Componer(identidad, false);
        if (texturaPaño && !materialPañoPersonalizado)
            materialPañoPersonalizado = CrearMaterialPañoPersonalizado();
        pañoRender.sharedMaterial = texturaPaño && materialPañoPersonalizado ? materialPañoPersonalizado : adornos;
        if (materialPañoPersonalizado)
            materialPañoPersonalizado.SetFloat("_Visibilidad", adornos.GetFloat("_Visibilidad"));
        bandera.SetTriangles(texturaPaño ? carasPañoPlano : carasPañoOriginal, 0, false);
        bloquePaño ??= new MaterialPropertyBlock();
        bloquePaño.Clear();
        AplicarTexturaPaño(bloquePaño, texturaPaño);
        pañoRender.SetPropertyBlock(bloquePaño);
    }

    internal static Material CrearMaterialPañoPersonalizado()
    {
        var shader = Resources.Load<Shader>("Caravana/Estampado");
        return shader && shader.isSupported ? new Material(shader) { name = "Paño estampado" } : null;
    }

    internal static void AplicarTexturaPaño(MaterialPropertyBlock bloque, Texture2D textura)
    {
        if (!textura) return;
        bloque.SetFloat("_Piel", 1);
        bloque.SetTexture("_MainTex", textura);
    }

    internal void VisibilidadEnCampamento(float valor)
    {
        if (adornos) adornos.SetFloat("_Visibilidad", valor);
        if (superficies) superficies.SetFloat("_Visibilidad", valor);
        if (materialPañoPersonalizado) materialPañoPersonalizado.SetFloat("_Visibilidad", valor);
    }

    void OnDestroy()
    {
        if (texturaPaño) Destroy(texturaPaño);
        if (materialPañoPersonalizado) Destroy(materialPañoPersonalizado);
        foreach (var m in mallas) Destroy(m);
        if (adornos) Destroy(adornos);
        if (superficies) Destroy(superficies);
    }

    // Una sola malla por conjunto rígido, sin colliders ni materiales por pieza.
    internal sealed class Piezas
    {
        public readonly List<V> puntos = new();
        public readonly List<Color> colores = new();
        public readonly List<int> caras = new();

        public Mesh Malla()
        {
            var m = new Mesh();
            m.SetVertices(puntos);
            m.SetColors(colores);
            m.SetTriangles(caras, 0);
            m.RecalculateNormals();
            return m;
        }

        public void Tri(V a, V b, V c, int tono, bool emite = false)
        {
            Color color = ColorDe(tono);
            if (emite) color.a = 0;
            int n = puntos.Count;
            puntos.Add(a); puntos.Add(b); puntos.Add(c);
            colores.Add(color); colores.Add(color); colores.Add(color);
            caras.Add(n); caras.Add(n + 1); caras.Add(n + 2);
        }

        public void Quad(V a, V b, V c, V d, int tono, bool emite = false)
        {
            Tri(a, b, c, tono, emite);
            Tri(a, c, d, tono, emite);
        }

        public void Rombo(V c, float ancho, float alto, int tono)
            => Quad(c + V.up * alto, c + V.forward * ancho, c - V.up * alto, c - V.forward * ancho, tono);

        public void Caja(V c, V tam, int tono)
        {
            V x = V.right * tam.x * .5f, y = V.up * tam.y * .5f, z = V.forward * tam.z * .5f;
            void Cara(V a, V b, V d) => Quad(a - b - d, a + b - d, a + b + d, a - b + d, tono);
            Cara(c + x, y, z); Cara(c - x, z, y); Cara(c + y, z, x);
            Cara(c - y, x, z); Cara(c + z, x, y); Cara(c - z, y, x);
        }

        public void Palo(V a, V b, float radio, int tono) => Tubo(a, b, radio, radio, tono, 6);

        public void Tubo(V a, V b, float radioA, float radioB, int tono, int lados = 9, bool emite = false)
        {
            V eje = (b - a).normalized;
            V x = V.Cross(eje, Mathf.Abs(eje.y) > .95f ? V.forward : V.up).normalized;
            V y = V.Cross(eje, x);
            V anterior = x;
            for (int i = 1; i <= lados; i++)
            {
                float angulo = i * 2 * Mathf.PI / lados;
                V u = x * Mathf.Cos(angulo) + y * Mathf.Sin(angulo);
                V p = a + radioA * anterior, q = a + radioA * u, r = b + radioB * u, s = b + radioB * anterior;
                if (radioA > 0) { Tri(a, q, p, tono, emite); Tri(p, q, r, tono, emite); }
                if (radioB > 0) { Tri(b, s, r, tono, emite); Tri(p, r, s, tono, emite); }
                anterior = u;
            }
        }
    }
}
