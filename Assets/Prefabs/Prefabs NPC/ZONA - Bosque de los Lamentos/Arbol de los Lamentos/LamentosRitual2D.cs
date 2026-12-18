using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Fajas de tinta y motas del Árbol de los Lamentos. Un mesh por efecto, sin luces ni Random del combate.</summary>
[DisallowMultipleComponent]
internal sealed class LamentosRitual2D : MonoBehaviour
{
    enum Gesto { CargaVaina, CargaBrote, CargaLamento, MarcaLamento, OndaLamento, EcoLamento, HeridaVaina, Brote }
    const float Ta = 2 * Mathf.PI;
    static readonly Color Sombra = new Color(.014f, .063f, .054f);
    static readonly Color Turquesa = new Color(.24f, .68f, .57f);
    static readonly Color Hueso = new Color(.63f, .87f, .72f);
    static readonly Color Hiedra = new Color(.33f, .49f, .18f);
    static readonly Color Polen = new Color(.67f, .72f, .36f);

    Gesto gesto;
    Transform seguimiento;
    Unidad unidad;
    Vector3 punto, origen, derecha, arriba;
    float tiempo, duracion, cas;
    int pasos;
    bool reducido, inicializado;
    Mesh malla;
    MeshRenderer visor;
    Material tinta;
    readonly List<Vector3> vertices = new List<Vector3>(512);
    readonly List<Color32> colores = new List<Color32>(512);
    readonly List<int> indices = new List<int>(768);

    internal static void Carga(LamentosAspecto2D arbol, TipoVFXArbolLamentos tipo, float duracion)
    {
        Gesto g = tipo == TipoVFXArbolLamentos.Lamento ? Gesto.CargaLamento :
                  tipo == TipoVFXArbolLamentos.Crecimiento ? Gesto.CargaBrote : Gesto.CargaVaina;
        Crear(g, arbol.PuntoCalavera, arbol.PuntoCalavera.position, duracion, arbol.gameObject);
    }

    internal static void MarcarLamento(GameObject objetivo, float duracion) =>
        Crear(Gesto.MarcaLamento, null, Centro(objetivo), duracion, objetivo);

    internal static void SoltarLamento(LamentosAspecto2D arbol) =>
        Crear(Gesto.OndaLamento, null, arbol.PuntoCalavera.position, .76f, arbol.gameObject);

    internal static void AlcanzadoPorLamento(Vector3 origen, GameObject objetivo) =>
        Crear(Gesto.EcoLamento, null, Centro(objetivo), .82f, objetivo, origen);

    internal static void HeridaVaina(GameObject objetivo) =>
        Crear(Gesto.HeridaVaina, null, Centro(objetivo), .46f, objetivo);

    internal static void Brotar(Vector3 piso, GameObject objetivo = null) =>
        Crear(Gesto.Brote, null, piso, .66f, objetivo);

    internal static Vector3 Centro(GameObject objetivo)
    {
        if (!objetivo) return Vector3.zero;
        if (objetivo.TryGetComponent(out Unidad u)) return VfxKit.Pecho(u, .49f);
        if (objetivo.TryGetComponent(out Obstaculo o) && o.CasillaPosicion)
            return o.CasillaPosicion.transform.position + Vector3.up * (VfxKit.Cas * .29f);
        return objetivo.transform.position + Vector3.up * (VfxKit.Cas * .22f);
    }

    static void Crear(Gesto g, Transform seguimiento, Vector3 centro, float duracion, GameObject quien, Vector3 desde = default)
    {
        Shader shader = ShaderCache.Find("Sprites/Default");
        if (!shader) return;
        var go = new GameObject("Lamentos2D - " + g) { hideFlags = HideFlags.DontSave };
        if (BattleManager.Instance) go.transform.SetParent(BattleManager.Instance.transform, false);
        var efecto = go.AddComponent<LamentosRitual2D>();
        efecto.gesto = g;
        efecto.seguimiento = seguimiento;
        efecto.punto = centro;
        efecto.origen = desde;
        efecto.duracion = duracion;
        efecto.cas = Mathf.Max(.03f, VfxKit.Cas);
        efecto.pasos = GraphicsQuality.Current.particleSteps >= 1f ? 9 : 16;
        efecto.reducido = AccessibilitySettings.ReduceFlashes;
        // La marca sigue a la víctima; los impactos se fijan a la posición de resolución.
        efecto.unidad = g == Gesto.MarcaLamento && quien ? quien.GetComponent<Unidad>() : null;
        efecto.malla = new Mesh { name = "Trazo espectral " + g, hideFlags = HideFlags.DontSave };
        efecto.malla.MarkDynamic();
        efecto.tinta = new Material(shader) { name = "Tinta Lamentos2D", hideFlags = HideFlags.DontSave };
        go.AddComponent<MeshFilter>().sharedMesh = efecto.malla;
        efecto.visor = go.AddComponent<MeshRenderer>();
        efecto.visor.sharedMaterial = efecto.tinta;
        efecto.visor.shadowCastingMode = ShadowCastingMode.Off;
        efecto.visor.receiveShadows = false;
        efecto.visor.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        efecto.visor.lightProbeUsage = LightProbeUsage.Off;
        efecto.visor.reflectionProbeUsage = ReflectionProbeUsage.Off;
        efecto.visor.sortingLayerID = SortingLayer.NameToID("Unidades");
        // Nunca sobre el HUD ni sobre overlays de orden/giro; solo encima de la ilustración.
        var canvas = quien ? quien.GetComponentInChildren<Canvas>() : null;
        efecto.visor.sortingOrder = canvas ? Mathf.Max(1, canvas.sortingOrder + 3) : 67;
        efecto.inicializado = true;
    }

    void LateUpdate()
    {
        if (!inicializado) return;
        if (!BattleManager.Instance || !BattleManager.Instance.PausaCombateActiva)
            tiempo += Time.unscaledDeltaTime;
        if (tiempo >= duracion || (unidad && unidad.HP_actual <= 0))
        {
            Destroy(gameObject);
            return;
        }
        if (seguimiento) punto = seguimiento.position;
        if (unidad) punto = VfxKit.Pecho(unidad, .49f);
        var cam = Camera.main;
        derecha = cam ? cam.transform.right : Vector3.right;
        arriba = cam ? cam.transform.up : Vector3.up;
        float t = Mathf.Clamp01(tiempo / duracion);
        float alpha = (reducido ? .61f : .89f) * Rampa(t, 0, .14f) * (1 - Rampa(t, .66f, 1));
        vertices.Clear(); colores.Clear(); indices.Clear();
        switch (gesto)
        {
            case Gesto.CargaVaina:
                // Pequeña torsión alrededor del nudo; la madera que alcanza al héroe es la ilustración.
                Arco(punto, .26f - .09f*t, .54f, -.55f, 1.80f, .045f, Hiedra, alpha*.72f, .028f);
                if (!reducido) Motas(punto, 3, t, 2.1f, .27f, .15f, Polen, alpha*.70f);
                break;
            case Gesto.CargaBrote:
                // Semillas en suspensión, no un telegráfico que invente las casillas aleatorias.
                Arco(punto, .38f - .12f*t, .92f, 3.2f, 2.7f, .063f, Hiedra, alpha*.76f, .048f);
                Motas(punto, pasos > 10 ? 8 : 4, 1-t, 3.4f, .47f, .28f, Polen, alpha*.74f);
                break;
            case Gesto.CargaLamento:
                // Dos tiras se enrollan hacia los ojos antes de que la calavera suelte el grito.
                Arco(punto, Mathf.Lerp(.54f, .24f, t), 1.12f, .3f + t*1.1f, 3.42f, .12f, Turquesa, alpha, .043f);
                Arco(punto, Mathf.Lerp(.42f, .18f, t), 1.06f, 3.37f + t*.8f, 2.9f, .072f, Hueso, alpha*.68f, .036f);
                if (!reducido) Motas(punto, pasos > 10 ? 7 : 3, 1-t, 1.9f, .55f, .23f, Turquesa, alpha*.88f);
                break;
            case Gesto.MarcaLamento:
                // Dos medias lunas finas bajo el objetivo, sin bloquear su lectura ni el puntero.
                Vector3 low = punto - arriba * (cas*.31f);
                Arco(low, .25f + t*.08f, .44f, 3.35f, 2.25f, .047f, Turquesa, alpha*.61f, .018f);
                Arco(low, .25f + t*.08f, .44f, .18f, 2.34f, .047f, Hueso, alpha*.49f, .013f);
                break;
            case Gesto.OndaLamento:
                Arco(punto + derecha * (cas*.19f*t), .16f + t*.95f, .80f, .17f, 3.4f, .16f, Turquesa, alpha*.85f, .08f);
                Arco(punto, .09f + t*.72f, .77f, 3.02f, 2.55f, .102f, Hueso, alpha*.66f, .03f);
                if (!reducido) Motas(punto, pasos > 10 ? 12 : 5, t, .33f, .91f, .25f, Turquesa, alpha*.72f);
                break;
            case Gesto.EcoLamento:
                // El eco conserva su origen en la calavera y termina en el blanco al resolver el golpe.
                Corriente(t, alpha);
                Arco(punto - arriba*cas*.1f, .16f + t*.34f, .6f, 1.55f + t*1.1f, 4.12f, .100f, Hueso, alpha*.75f, .051f);
                if (!reducido) Motas(punto, pasos > 10 ? 7 : 3, t, 1.6f, .32f, .34f, Turquesa, alpha*.73f);
                break;
            case Gesto.HeridaVaina:
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 nucleo = punto + derecha * ((i-1)*cas*.097f);
                    Arco(nucleo, .20f + t*.21f, 1.02f, -.96f+i*.23f, 1.84f, .051f, i == 1 ? Polen : Hiedra, alpha, .018f);
                }
                if (!reducido) Motas(punto, pasos > 10 ? 8 : 4, t, .71f, .36f, .37f, Polen, alpha*.86f);
                break;
            case Gesto.Brote:
                Arco(punto, .10f + t*.31f, .29f, 3.1f, 3.3f, .068f, Hiedra, alpha*.82f, .035f);
                for (int i = 0; i < (pasos > 10 ? 7 : 4); ++i)
                {
                    float x = (i%2==0 ? 1f : -1f) * (.07f + .038f*i);
                    Vector3 baseHoja = punto + derecha*(x*cas);
                    Vector3 punta = baseHoja + derecha*(x*.51f*cas) + arriba*(cas*(.25f+(i%3)*.08f)*Rampa(t,0,.5f));
                    Rombo(baseHoja, punta, derecha, .043f*cas, i%3==0 ? Polen : Hiedra, alpha);
                }
                if (!reducido) Motas(punto, pasos > 10 ? 8 : 4, t, 4.1f, .29f, .31f, Polen, alpha*.69f);
                break;
        }
        malla.Clear(false);
        if (vertices.Count == 0) return;
        malla.SetVertices(vertices);
        malla.SetColors(colores);
        malla.SetTriangles(indices, 0, true);
    }

    void Corriente(float t, float alpha)
    {
        // La cola abandona lentamente el origen; la punta nunca sobrepasa el impacto.
        float fuerza = alpha * (1f - Rampa(t, .08f, .65f));
        Vector3 a = Vector3.Lerp(origen, punto, .82f * Rampa(t, 0, .73f));
        Vector3 dir = punto - a;
        if (dir.sqrMagnitude < .00001f) return;
        int n = pasos > 10 ? 11 : 6;
        for (int l = 0; l < (pasos > 10 && !reducido ? 2 : 1); l++)
        {
            Vector3 c = a;
            for (int i = 1; i <= n; i++)
            {
                float q = i/(float)n;
                float envolvente = Mathf.Sin(q * Mathf.PI);
                Vector3 d = Vector3.Lerp(a,punto,q) + arriba*(envolvente * cas *
                    (.27f + (l==0 ? .13f : -.21f)*Mathf.Sin(q*5.6f + t*3f)));
                Franja(c,d,cas*(.033f+.045f*envolvente)/(l+1),l==0?Turquesa:Hueso,fuerza/(l+1));
                c = d;
            }
        }
    }

    void Arco(Vector3 centro,float radio,float elipse,float start,float tramo,float ancho,Color pigmento,float alpha,float ondula)
    {
        Vector3 a = Curva(centro, radio, elipse, start, ondula);
        for (int i=1; i<=pasos; ++i)
        {
            float t=i/(float)pasos;
            Vector3 b=Curva(centro,radio,elipse,start+tramo*t,ondula);
            float cinta = Mathf.Sin(Mathf.PI*((i-.5f)/pasos));
            Franja(a,b,cas*ancho*(.18f+.82f*cinta),pigmento,alpha*(.25f+.75f*cinta));
            a=b;
        }
    }

    Vector3 Curva(Vector3 c, float r, float elipse, float a, float onda)
    {
        float w = r + onda*Mathf.Sin(a*4.1f);
        return c + (derecha*Mathf.Cos(a) + arriba*(Mathf.Sin(a)*elipse))*(w*cas);
    }

    void Franja(Vector3 a, Vector3 b, float medio, Color color, float alpha)
    {
        Vector3 delta = b-a;
        Vector3 normal = derecha * -Vector3.Dot(delta,arriba) + arriba * Vector3.Dot(delta,derecha);
        if (normal.sqrMagnitude < .00000001f) return;
        normal = normal.normalized * medio;
        Quad(a-normal,a+normal,b+normal,b-normal,ConAlpha(Sombra,alpha*.85f));
        Vector3 luz = normal*.48f;
        Quad(a-luz,a+luz,b+luz,b-luz,ConAlpha(color,alpha*.94f));
    }

    void Motas(Vector3 basePos, int cantidad, float t, float fase, float radio, float ascenso, Color pigmento, float alpha)
    {
        for (int i=0; i<cantidad; ++i)
        {
            float angulo=Ta*(i*.618034f)+fase;
            float alcance=cas*t*radio*(.58f+.11f*(i%5));
            Vector3 c=basePos+derecha*(Mathf.Cos(angulo)*alcance)
                + arriba*(Mathf.Sin(angulo)*alcance*.60f+ascenso*t*cas);
            float tam=cas*(.020f + (i%3)*.009f)*(1-.37f*t);
            Rombo(c-arriba*tam*.8f,c+arriba*tam*1.4f,derecha,tam*.55f,pigmento,alpha);
        }
    }

    void Rombo(Vector3 a,Vector3 b,Vector3 eje,float ancho,Color color,float alpha)
    {
        Vector3 c=Vector3.Lerp(a,b,.44f);
        Quad(a,c+eje*ancho,b,c-eje*ancho,ConAlpha(color,alpha));
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
    {
        int i=vertices.Count;
        vertices.Add(transform.InverseTransformPoint(a)); vertices.Add(transform.InverseTransformPoint(b));
        vertices.Add(transform.InverseTransformPoint(c)); vertices.Add(transform.InverseTransformPoint(d));
        colores.Add(color); colores.Add(color); colores.Add(color); colores.Add(color);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        indices.Add(i); indices.Add(i+2); indices.Add(i+3);
    }

    static Color32 ConAlpha(Color c,float a) { c.a = Mathf.Clamp01(a); return c; }
    static float Rampa(float t,float a,float b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

    void OnDestroy()
    {
        if (malla) Destroy(malla);
        if (tinta) Destroy(tinta);
    }
}
