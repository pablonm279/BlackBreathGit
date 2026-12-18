using System.Collections.Generic;
using UnityEngine;

// El grafo sigue siendo dueño de destinos, costes y revelado. La línea recorrida
// por convoy y exploradores es la misma que viste el terreno, incluso en las Y.
internal sealed class CaminoRegional
{
    internal static readonly bool Activo = true;
    static readonly Dictionary<int, Material> acabados = new Dictionary<int, Material>();
    static Shader shader;
    static int vivos;
    readonly CaminoConexion c;
    readonly CaminoMesh malla;
    readonly LineRenderer linea;
    readonly int zona;
    readonly MapDecorator suelo;
    readonly float elevacion;
    readonly int semilla;
    CaminoRegional pareja;
    int finCompartido;
    Matrix4x4 marcoAnterior;
    internal int ResolucionBase { get; }
    const int Nudo = 15;
    internal float LongitudLogica { get; private set; }

    internal static void Vincular(CaminoConexion c, CaminoMesh malla, LineRenderer linea,
        int zona, MapDecorator suelo, float elevacion, bool soloVisual = false)
    {
        if (!Activo || zona < 1 || zona > 3 || !malla.AdmiteCaminoRegional ||
            c.EsAtajoSubterraneo || c.EsAtajoSuperficie || !linea.useWorldSpace || linea.positionCount < 2)
            return;
        if (!shader) shader = Resources.Load<Shader>("CaminoRegional");
        if (!shader || !shader.isSupported) return;
        var tramo = new CaminoRegional(c, malla, linea, zona, suelo, elevacion);
        malla.Regional = tramo;
        // En tutorial el LineRenderer original sigue siendo la autoridad de viaje
        // y de interacción. Sólo se viste la malla: no hay curvas, Ys, pivotes ni
        // un conexion.regional que active reglas reservadas a la campaña libre.
        if (soloVisual)
        {
            malla.RebuildFromLine();
            tramo.ActualizarAcabado();
            return;
        }
        // Las posiciones del LR son de mundo. No heredar el pivote remoto del
        // prefab al cambiar la escala de su nodo de origen en el mapa.
        linea.transform.localPosition = Vector3.zero;
        c.regional = tramo;
        tramo.TrasGenerarLineaBase();
    }

    CaminoRegional(CaminoConexion c, CaminoMesh malla, LineRenderer linea, int zona,
        MapDecorator suelo, float elevacion)
    {
        this.c = c;
        this.malla = malla;
        this.linea = linea;
        this.zona = zona;
        ResolucionBase = linea.positionCount;
        this.suelo = suelo;
        this.elevacion = elevacion;
        semilla = zona * 10000 + c.origen.posXNodo * 1000 + c.origen.posYNodo * 100
            + c.destino.posXNodo * 10 + c.destino.posYNodo;
        ++vivos;
    }

    internal void Soltar()
    {
        if (c.regional == this) c.regional = null;
        if (pareja != null) pareja.pareja = null;
        pareja = null;
        if (--vivos != 0) return;
        foreach (var mat in acabados.Values)
        {
            if (Application.isPlaying) Object.Destroy(mat);
            else Object.DestroyImmediate(mat);
        }
        acabados.Clear();
    }

    static float Azar(int n)
    {
        unchecked
        {
            uint x = (uint)n * 747796405u + 2891336453u;
            x = ((x >> ((int)(x >> 28) + 4)) ^ x) * 277803737u;
            return ((x >> 22) ^ x) / 4294967296f;
        }
    }

    static Vector3 Plano(Vector3 p) { p.y = 0; return p; }

    // Se mide una sola vez el recorrido que habría generado la simulación. Una
    // aldea puede recalcularlo más adelante cuando se descubre y cambia el coste.
    internal void TrasGenerarLineaBase()
    {
        LongitudLogica = 0;
        for (int i = 1; i < linea.positionCount; ++i)
            LongitudLogica += Vector3.Distance(linea.GetPosition(i-1), linea.GetPosition(i));
        if (c.longitudSinSeparacion > .001f) LongitudLogica = c.longitudSinSeparacion;

        if (pareja == null && c.tipo == TipoCaminoCampania.Normal && c.origen.posXNodo > 0)
        {
            foreach (var otra in c.origen.ConexionesSalientes)
            {
                var r = otra.regional;
                if (r == null || r == this || r.pareja != null || otra.tipo != TipoCaminoCampania.Normal
                    || otra.destino.posXNodo != c.destino.posXNodo ||
                    Mathf.Abs(otra.destino.posYNodo - c.destino.posYNodo) != 1) continue;
                var a = Plano(c.destino.transform.position - c.origen.transform.position);
                var b = Plano(otra.destino.transform.position - c.origen.transform.position);
                float angulo = Vector3.Dot(a.normalized, b.normalized);
                if (angulo < .36f || angulo > .94f || Mathf.Min(a.magnitude, b.magnitude) < 3.4f ||
                    Azar(semilla + r.semilla + 41) > .46f) continue;
                pareja = r;
                r.pareja = this;
                break;
            }
        }
        Trazar();
        if (pareja != null) pareja.Trazar();
        ActualizarAcabado();
    }

    void Trazar()
    {
        Vector3 origen = c.origen.transform.position, fin = c.destino.transform.position;
        Vector3 recta = Plano(fin - origen);
        float largo = recta.magnitude;
        if (largo < .01f) { malla.RebuildFromLine(); return; }
        bool dificil = c.tipo == TipoCaminoCampania.Dificil;
        int n = pareja != null ? 41 : dificil ? 43 : 31;
        var puntos = new Vector3[n];
        Vector3 lateral = Vector3.Cross(Vector3.up, recta.normalized);
        float signo = Azar(semilla + 27) < .5f ? -1 : 1;
        float arco = Mathf.Min(.64f, largo * .085f) * signo;
        float variante = Azar(semilla + 9);
        if (variante < .30f) arco *= .09f;
        if (c.rutaHaciaAldea || zona == 3) arco *= .55f;

        // Sólo hay dos líneas con un destino cada una. El cruce no es un nodo.
        Vector3 bif = origen, tangente = Vector3.zero;
        finCompartido = 0;
        if (pareja != null)
        {
            Vector3 b = pareja.c.destino.transform.position;
            Vector3 medio = (b + fin) * .5f;
            float fraccion = .415f + .066f * Azar(semilla + pareja.semilla + 8);
            bif = Vector3.Lerp(origen, medio, fraccion);
            tangente = (medio - origen) * .18f;
            finCompartido = Nudo;
        }
        for (int i = 0; i < n; ++i)
        {
            float t = i / (float)(n-1);
            Vector3 p = Vector3.Lerp(origen, fin, t);
            if (pareja != null)
            {
                if (i <= Nudo) p = Vector3.Lerp(origen, bif, i / (float)Nudo);
                else
                {
                    float u = (i-Nudo) / (float)(n-1-Nudo);
                    p = BezierCurve.GetPoint(bif, bif+tangente, fin-(fin-bif)*.22f, fin, u);
                }
            }
            else if (dificil)
            {
                // Dos quiebres anchos, nunca ruido diente de sierra sobre las ruedas.
                float z = Mathf.SmoothStep(0f, 1f, t/.24f) - 2f*Mathf.SmoothStep(0f, 1f, (t-.24f)/.45f)
                    + Mathf.SmoothStep(0f, 1f, (t-.69f)/.31f);
                p += lateral * (signo * z * Mathf.Min(.63f, largo*.087f));
            }
            else
            {
                float vaiven = variante > .75f ? Mathf.Sin(2f*Mathf.PI*t) : Mathf.Sin(Mathf.PI*t);
                p += lateral * (vaiven * arco);
            }
            if (suelo && suelo.TrySampleSurface(p, out var superficie, out _, elevacion))
                p.y = superficie.y;
            puntos[i] = p;
        }
        linea.positionCount = n;
        linea.SetPositions(puntos);
        c.boundsCullingInicializados = false;
        malla.RebuildFromLine();
    }

    // Neutral: se puede alcanzar más adelante. Inactivo: quedó fuera del recorrido.
    // El tramo compartido se pinta una sola vez. Tiene prioridad la rama usada,
    // después el foco del usuario y por último el orden estable del destino.
    int Jerarquia => c.recorridoPorCaravana ? 5 : c.estadoVisual == EstadoVisualCamino.Disponible
        ? (c.hoverActivo ? 4 : 3) : c.estadoVisual == EstadoVisualCamino.Neutral ? 2 : 1;

    internal void ActualizarAcabado()
    {
        Pintar();
        pareja?.Pintar();
    }

    void Pintar()
    {
        if (!malla || !linea) return;
        // El mapa achica columnas anteriores. Mantener la malla sobre la línea
        // original y no sobre el nodo escalado, sin trabajo por frame.
        if (marcoAnterior != linea.transform.localToWorldMatrix) malla.RebuildFromLine();
        int prioridad = Jerarquia;
        bool secundario = pareja != null && pareja.linea && pareja.c.destino &&
            pareja.c.destino.gameObject.activeSelf &&
            (pareja.Jerarquia > prioridad || (pareja.Jerarquia == prioridad && pareja.semilla < semilla));
        bool piedraComun = pareja != null && pareja.c.rutaHaciaAldea;
        int tipo = c.rutaHaciaAldea ? 2 : c.tipo == TipoCaminoCampania.Dificil ? 1 : 0;
        int clave = zona*1000 + prioridad*100 + tipo*10 + (secundario ? 1 : 0) + (piedraComun ? 2 : 0);
        if (!acabados.TryGetValue(clave, out var mat) || !mat)
        {
            mat = new Material(shader) { name = "Sendero regional " + clave, hideFlags = HideFlags.DontSave };
            mat.SetVector("_Tramo",new Vector4(zona, prioridad, tipo, secundario ? 1 : 0));
            mat.SetFloat("_TroncoPiedra", piedraComun ? 1 : 0);
            var sueloLocal = Resources.Load<Texture2D>(zona == 1 ? "BosqueArdienteSenderoGrava"
                : zona == 2 ? "PasoVientoHeladoSenderoNieve" : "Boveda/Losas");
            if (sueloLocal) mat.SetTexture("_MainTex", sueloLocal);
            var costra = Resources.Load<Texture2D>("BosqueArdienteSueloQuemado");
            if (costra) mat.SetTexture("_Costra", costra);
            var piedra = Resources.Load<Texture2D>("CaminoAsentamientoPiedra");
            if (piedra) mat.SetTexture("_Piedra", piedra);
            acabados[clave] = mat;
        }
        var renderer = malla.GetMeshRenderer();
        if (renderer && renderer.sharedMaterial != mat) renderer.sharedMaterial = mat;
    }

    internal void Construir(Mesh mesh, IList<Vector3> puntos, float ancho, Transform espacio, bool bajo)
    {
        // Relieve, ancho, UV y fragmentos se miden en metros de mapa, nunca
        // en el espacio local del nodo (escala no uniforme, sobre todo en Y).
        marcoAnterior = espacio.localToWorldMatrix;
        Matrix4x4 aLocal = espacio.worldToLocalMatrix;
        int n = puntos.Count;
        if (n < 2) { mesh.Clear(); return; }
        int piedras = bajo || zona == 3 || n < 23 ? 0 : 2;
        const int bandas = 7;
        int total = n * bandas + piedras * 5;
        var vertices = new Vector3[total];
        var uv = new Vector2[total];
        var uv2 = new Vector2[total];
        var color = new Color32[total];
        var indices = new int[6*(n-1)*(bandas-1) + piedras*12];
        int k = 0;
        float distancia = 0;
        float semiancho = ancho * (zona == 1 ? 1.07f : zona == 2 ? 1.01f : .98f);
        // Al alternar hover, el tronco nunca cambia de ancho, erosión ni relieve.
        int semillaComun = pareja == null ? semilla : Mathf.Min(semilla, pareja.semilla);
        float anchoComun = pareja == null || !pareja.malla ? ancho : Mathf.Max(ancho, pareja.malla.GetWidth());
        float fase = Azar(semilla + 10)*8f;
        for (int i = 0; i < n; ++i)
        {
            if (i > 0) distancia += (puntos[i]-puntos[i-1]).magnitude;
            float t = i/(float)(n-1);
            var centro = puntos[i];
            int siguiente = i == finCompartido && i > 0 ? i : Mathf.Min(i+1,n-1);
            var dir = Plano(puntos[siguiente]-puntos[Mathf.Max(i-1,0)]).normalized;
            Vector3 lado = Vector3.Cross(Vector3.up, dir);
            float mezcla = finCompartido == 0 ? 1 : Mathf.SmoothStep(0, 1, (i-finCompartido)/6f);
            float faseLocal = Mathf.Lerp(Azar(semillaComun+10)*8f, fase, mezcla);
            int semillaLocal = mezcla < .5f ? semillaComun : semilla;
            float desgaste = Mathf.Sin(distancia*2.18f+faseLocal)*.065f + Mathf.Sin(distancia*4.73f+faseLocal)*.024f;
            float extremo = Mathf.Clamp01(Mathf.Min(t,1-t)*9f);
            float radio = semiancho * Mathf.Lerp(anchoComun/Mathf.Max(.001f,ancho),1,mezcla) * (1 + desgaste) * Mathf.Lerp(.63f,1,extremo);
            float Altura(int s)
            {
                if (!suelo || zona == 3) return 0f;
                Vector3 p = centro + lado*(s*radio);
                if (!suelo.TrySampleTerrainMesh(p, out var baseSuelo) || Mathf.Abs(baseSuelo.y-p.y) > .55f)
                    return 0f;
                baseSuelo.y += elevacion + .009f;
                return Mathf.Clamp(baseSuelo.y-centro.y,-.3f,.37f);
            }
            float izq = Altura(-1), der = Altura(1);
            float separacion = finCompartido == 0 ? 2 : (i-finCompartido)*.25f;
            for (int j = 0; j < bandas; ++j)
            {
                int v = i*bandas+j;
                float s = (j-3)/3f;
                float borde = Mathf.Abs(s);
                float erosion = (Azar(i*117+j*7+semillaLocal)-.5f)*(zona==3 ? .052f : .19f);
                var p = centro + lado*(radio*(s + s*borde*borde*erosion));
                p.y += borde*(s<0 ? izq:der) + (1-borde)*.012f;
                if (zona == 3 && j != 3)
                    p.y -= Mathf.Max(0,Azar(semillaLocal + i/3*57 + (s>0 ? 11 : 9))-.63f)*.075f;
                vertices[v] = p;
                uv[v] = new Vector2(distancia,s);
                uv2[v] = new Vector2(separacion, 0);
                color[v] = new Color(1,1,1,Mathf.SmoothStep(0,1,extremo*1.6f));
                if (j == 0 || i == 0) continue;
                int a = v-bandas-1;
                indices[k++] = a; indices[k++] = v-1; indices[k++] = a+1;
                indices[k++] = a+1; indices[k++] = v-1; indices[k++] = v;
            }
        }

        // Pequeños fragmentos agrupados en una malla, sin colliders ni otra llamada de dibujo.
        for (int s = 0; s < piedras; ++s)
        {
            int fila = Mathf.RoundToInt((n-1)*(.61f+s*.17f+Azar(semilla+11*s)*.07f));
            int lateral = Azar(semilla+17*s) < .5f ? -1 : 1;
            int ancla = fila*bandas + 3 + 2*lateral;
            int v = n*bandas + s*5;
            float radio = Mathf.Min(.081f, semiancho*(.086f+.049f*Azar(semilla+620+s)));
            Vector3 centro = Vector3.Lerp(vertices[ancla], vertices[ancla+lateral], .31f);
            centro.y -= radio*.17f;
            vertices[v] = centro + Vector3.right*radio;
            vertices[v+1] = centro + Vector3.forward*(radio*.76f);
            vertices[v+2] = centro - Vector3.right*radio;
            vertices[v+3] = centro - Vector3.forward*radio;
            vertices[v+4] = centro + Vector3.up*(radio*1.14f);
            for (int j=0; j<5; ++j)
            {
                color[v+j] = new Color(.55f+j*.105f,1,1,1);
                uv[v+j] = uv[ancla];
                uv2[v+j] = new Vector2(2f,1f);
                if(j==4) break;
                indices[k++] = v+j; indices[k++] = v+4; indices[k++] = v+(j+1)%4;
            }
        }
        for (int i=0; i<total; ++i)
            vertices[i] = aLocal.MultiplyPoint3x4(vertices[i]);
        mesh.Clear();
        mesh.vertices = vertices; mesh.uv = uv; mesh.uv2 = uv2;
        mesh.colors32 = color; mesh.triangles = indices;
        mesh.RecalculateBounds();
    }
}
