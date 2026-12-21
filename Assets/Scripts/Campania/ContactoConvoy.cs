using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

// Una sola malla para todo el tren. Se construye después de colocar los remolques.
// Las manchas se proyectan sobre el plano tangente del terreno, no sobre el chasis.
internal sealed class ContactoConvoy
{
    readonly Mesh malla = new() { name = "Apoyos de la caravana" };
    readonly Material material;
    readonly MeshRenderer soporte;
    readonly List<V> puntos = new(1024);
    readonly List<Vector2> uv = new(1024);
    readonly List<Color32> tintes = new(1024);
    readonly List<int> caras = new(1536);
    MapDecorator mapa;
    V origen, normal, lateral, frente;
    float opacidad;

    struct Marca
    {
        public V centro, ancho, largo;
        public float tiempo;
    }
    const int Capacidad = 16;
    readonly Marca[,] marcas = new Marca[7, Capacidad];
    readonly int[] cursor = new int[7];
    readonly int[] cantidad = new int[7];

    internal ContactoConvoy(GameObject convoy)
    {
        malla.MarkDynamic();
        var shader = Resources.Load<Shader>("Caravana/Contacto");
        if (!shader || !shader.isSupported) return;
        material = new Material(shader);
        // Coordenadas de mundo. Evitar heredar la escala no uniforme del líder.
        var objeto = new GameObject(malla.name, typeof(MeshFilter), typeof(MeshRenderer));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(objeto, convoy.scene);
        objeto.layer = convoy.layer;
        objeto.GetComponent<MeshFilter>().sharedMesh = malla;
        soporte = objeto.GetComponent<MeshRenderer>();
        soporte.sharedMaterial = material;
        soporte.shadowCastingMode = ShadowCastingMode.Off;
        soporte.receiveShadows = false;
        soporte.lightProbeUsage = LightProbeUsage.Off;
        soporte.reflectionProbeUsage = ReflectionProbeUsage.Off;
        soporte.enabled = false;
    }

    internal void Iniciar(MapDecorator terreno)
    {
        mapa = terreno;
        puntos.Clear();
        caras.Clear();
        tintes.Clear();
        uv.Clear();
    }

    void Piso(Transform raiz, V centro)
    {
        origen = centro;
        normal = V.up;
        if (mapa && mapa.TrySampleSurface(centro, out var p, out var n, .012f) && n.y > .45f)
        {
            origen = p;
            normal = n;
        }
        lateral = Proyectar(raiz.TransformVector(V.right));
        frente = Proyectar(raiz.TransformVector(V.forward));
    }

    V Proyectar(V v) => v - V.up * (V.Dot(v, normal) / normal.y);
    V Apoyo(V p) => origen + Proyectar(p - origen);

    void Mancha(V c, V x, V z, float alfa, bool polvo = false)
    {
        int k = puntos.Count;
        Color32 tinta = polvo ? new Color32(67, 51, 36, 0) : new Color32(1, 1, 1, 0);
        tinta.a = (byte)(255 * Mathf.Clamp01(alfa * opacidad));
        puntos.Add(c-x-z); puntos.Add(c+x-z); puntos.Add(c+x+z); puntos.Add(c-x+z);
        uv.Add(new(-1,-1)); uv.Add(new(1,-1)); uv.Add(new(1,1)); uv.Add(new(-1,1));
        for (int i = 0; i < 4; i++) tintes.Add(tinta);
        caras.Add(k); caras.Add(k+1); caras.Add(k+2);
        caras.Add(k); caras.Add(k+2); caras.Add(k+3);
    }

    internal void Civil(temblequecaravana modelo, int id, float visible, bool marcha)
    {
        opacidad = visible;
        if (visible <= 0) { cantidad[id] = 0; return; }
        var t = modelo.transform;
        var carro = modelo.Bastidor;
        Piso(carro, carro.TransformPoint(new V(0, 0, -7.2f)));
        Mancha(origen, lateral*4.6f, frente*6.8f, .83f);
        for (int i = 0; i < 4; i++)
            Mancha(Apoyo(modelo.CentroRueda(i)), lateral*.91f, frente*1.55f, .88f);
        Rastro(id, marcha, Apoyo(modelo.CentroRueda(2)), Apoyo(modelo.CentroRueda(3)));
        Piso(t, t.position);
        Mancha(origen, lateral*2.1f, frente*3.85f, .71f);
        for (int i = 0; i < 4; i++)
        {
            V casco = modelo.PosicionCasco(i);
            float peso = 1 - Mathf.Clamp01(t.InverseTransformPoint(casco).y * 1.6f);
            Mancha(Apoyo(casco), lateral*.63f, frente*.82f, .82f*peso);
        }
    }

    internal void Remolque(Transform t, float visible)
    {
        opacidad = visible;
        Piso(t, t.position);
        Mancha(origen, lateral*4.55f, frente*4.9f, .86f);
        for (int i = -1; i <= 1; i += 2)
        for (int j = -1; j <= 1; j += 2)
            Mancha(origen + lateral*(2.25f*i) + frente*(ModeloCarroSequito.SeparacionEjes*j),
                lateral*.9f, frente*1.42f, .88f);
    }

    // Huellas breves en espacio mundo. No unir saltos entre nodos ni emitir en reposo.
    void Rastro(int id, bool marcha, V izq, V der)
    {
        V centro = (izq+der)*.5f;
        float ahora = Time.time;
        int ultimo = (cursor[id]+Capacidad-1)%Capacidad;
        Marca previa = marcas[id,ultimo];
        float distancia = (centro-previa.centro).sqrMagnitude;
        if (distancia > 36*frente.sqrMagnitude || ahora-previa.tiempo > 1.25f) cantidad[id] = 0;
        if (marcha && (cantidad[id] == 0 || distancia > .8f*frente.sqrMagnitude))
        {
            marcas[id,cursor[id]] = new Marca { centro=centro, ancho=(der-izq)*.5f, largo=frente, tiempo=ahora };
            cursor[id] = (cursor[id]+1)%Capacidad;
            cantidad[id] = Mathf.Min(Capacidad,cantidad[id]+1);
        }
        for (int i = 0; i < cantidad[id]; i++)
        {
            Marca m = marcas[id,(cursor[id]+Capacidad-1-i)%Capacidad];
            float edad = ahora-m.tiempo;
            if (edad >= 1.25f) { cantidad[id] = i; break; }
            for (int lado = -1; lado <= 1; lado += 2)
            {
                V pie = m.centro + m.ancho*lado;
                Mancha(pie, m.ancho*.15f, m.largo*1.28f, .26f*(1-edad*.8f));
                if (edad < .45f && ((cursor[id]+i) % 2 == 0))
                {
                    float vida = edad/.45f;
                    V nube = pie + V.up*(vida*m.largo.magnitude) + m.ancho*(lado*.22f*vida);
                    Mancha(nube, m.ancho*(.29f+.34f*vida), m.largo, .14f*(1-vida), true);
                }
            }
        }
    }

    internal void Ocultar()
    {
        if (soporte) soporte.enabled = false;
        System.Array.Clear(cantidad, 0, cantidad.Length);
    }

    internal void Dibujar()
    {
        if (!soporte) return;
        if (puntos.Count == 0) { Ocultar(); return; }
        malla.Clear();
        malla.SetVertices(puntos);
        malla.SetUVs(0, uv);
        malla.SetColors(tintes);
        malla.SetTriangles(caras, 0);
        soporte.enabled = true;
    }

    internal void Liberar()
    {
        if (soporte) Object.Destroy(soporte.gameObject);
        Object.Destroy(malla);
        if (material) Object.Destroy(material);
    }
}
