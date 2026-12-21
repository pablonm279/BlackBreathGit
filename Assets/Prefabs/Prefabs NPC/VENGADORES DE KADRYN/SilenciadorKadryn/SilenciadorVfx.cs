using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Una malla por gesto, en el plano de la cámara. No consume las tiradas del combate.
public sealed class SilenciadorVfx : MonoBehaviour
{
    enum Gesto { Filo, Susurro, Sello, Retirada }
    static readonly Color Tinta = new(.045f, .055f, .065f);
    static readonly Color Jade = new(.28f, .74f, .60f);
    static readonly Color Plata = new(.88f, .98f, .87f);
    static readonly Color Oro = new(1f, .77f, .40f);
    static Material material;
    readonly List<Vector3> vertices = new(512);
    readonly List<Color32> colores = new(512);
    readonly List<int> indices = new(768);
    Mesh malla;
    Gesto gesto;
    float edad, vida, frente;
    bool tenue, sombra, cerrado;
    double relojHilo;
    int resultado;
    Unidad actor, objetivo;

    static SilenciadorVfx Crear(Gesto gesto, Vector3 centro, float vida)
    {
        var go = new GameObject("Silenciador · " + gesto);
        var fx = go.AddComponent<SilenciadorVfx>();
        fx.gesto = gesto;
        fx.vida = vida;
        fx.tenue = AccessibilitySettings.ReduceFlashes || AccessibilitySettings.ReduceShake ||
            AccessibilitySettings.ReduceCameraSway;
        go.transform.position = centro;
        go.transform.localScale = Vector3.one * Max(.01f, VfxKit.Cas);
        if (!material)
            material = new Material(ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default"))
            {
                name = "Tinta de Kadryn", hideFlags = HideFlags.HideAndDontSave,
                mainTexture = Texture2D.whiteTexture
            };
        fx.malla = new Mesh { name = "Trazos de Kadryn" };
        fx.malla.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.malla;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = 5000;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return fx;
    }

    // Al reaparecer, OnEnable del lienzo restablece el reposo. Recuperar solo
    // el contacto y la salida, sin repetir preparación ni resolver la habilidad.
    internal static void MostrarContactoOculto(Unidad u, string clip, float preparacion)
    {
        var sec = SecuenciaNPC.De(u);
        if (sec == null || sec.Muriendo) return;
        int marca = sec.PrepararContacto(clip, preparacion);
        sec.ResolverContacto(marca, true);
    }

    internal static void Espada(Unidad u, Vector3 blanco, int tirada, bool oculto)
    {
        if (oculto) MostrarContactoOculto(u, "Golpe", .35f);
        float frente = Sign(blanco.x - u.transform.position.x);
        // En fallo el arco termina en el aire, antes de tocar al defensor.
        if (tirada <= 0)
            blanco = VfxKit.Pecho(u, .59f) + Vector3.right * (frente * .39f *
                Vector3.Distance(VfxKit.Pecho(u, 0), VfxKit.Pecho(u, 1)));
        var fx = Crear(Gesto.Filo, blanco, tirada <= 0 ? .17f : .32f);
        fx.frente = frente;
        fx.resultado = tirada;
        fx.sombra = oculto;
    }

    internal static SilenciadorVfx Preparar(Unidad u, Unidad blanco, float segundos)
    {
        if (!u || !blanco || u.EstaOcultoVisualmenteParaJugador()) return null;
        var fx = Crear(Gesto.Susurro, VfxKit.Pecho(u, .82f), segundos);
        fx.actor = u;
        fx.objetivo = blanco;
        fx.relojHilo = Time.unscaledTimeAsDouble;
        return fx;
    }

    internal void Terminar(bool contacto)
    {
        // Mostrar el último tramo junto al sello aunque haya caído un cuadro.
        if (!contacto || !actor || !objetivo || objetivo.HP_actual <= 0)
        {
            Destroy(gameObject);
            return;
        }
        cerrado = true;
        edad = 0;
        vida = .105f;
    }

    internal static void Sello(Unidad blanco, bool aplicado)
    {
        var fx = Crear(Gesto.Sello, VfxKit.Pecho(blanco, .88f), aplicado ? .61f : .38f);
        fx.cerrado = aplicado;
    }

    internal static void Retirada(Casilla origen)
    {
        if (origen) Crear(Gesto.Retirada, origen.transform.position, .51f);
    }

    void OnDestroy() { if (malla) Destroy(malla); }

    void LateUpdate()
    {
        bool hilo = gesto == Gesto.Susurro;
        bool carga = hilo && !cerrado;
        if (BattleManager.Instance && BattleManager.Instance.PausaCombateActiva)
        {
            relojHilo = Time.unscaledTimeAsDouble;
            return;
        }
        // El lanzamiento espera tiempo real. Solo la resolución o cancelación corta el hilo.
        if (carga)
        {
            edad += (float)(Time.unscaledTimeAsDouble - relojHilo);
            relojHilo = Time.unscaledTimeAsDouble;
        }
        if ((!carga && edad >= vida) || (carga && (!BattleManager.Instance || BattleManager.Instance.unidadActiva != actor)) || (hilo && (!actor || !objetivo || actor.HP_actual <= 0 || objetivo.HP_actual <= 0 ||
            !actor.isActiveAndEnabled || actor.EstaOcultoVisualmenteParaJugador() || actor.TurnoInterrumpidoPorDerribo)))
        {
            Destroy(gameObject);
            return;
        }
        if (Camera.main) transform.rotation = Camera.main.transform.rotation;
        float t = Clamp01(edad / vida);
        vertices.Clear();
        colores.Clear();
        indices.Clear();
        switch (gesto)
        {
            case Gesto.Filo: Corte(t); break;
            case Gesto.Susurro: Hilo(t); break;
            case Gesto.Sello: Runa(t); break;
            case Gesto.Retirada: Velo(t); break;
        }
        malla.Clear();
        malla.SetVertices(vertices);
        malla.SetColors(colores);
        malla.SetTriangles(indices, 0);
        if (!carga) edad += Time.deltaTime;
    }

    static Vector2 V(float x, float y) => new(x, y);
    static float Suave(float a, float b, float t) => SmoothStep(0, 1, InverseLerp(a, b, t));

    void Trazo(Vector2 a, Vector2 b, float anchoA, float anchoB, Color color, float alfa)
    {
        if (alfa <= 0 || (b-a).sqrMagnitude < .000001f) return;
        var normal = Vector2.Perpendicular(b-a).normalized * .5f;
        int i = vertices.Count;
        vertices.Add(a - normal * anchoA);
        vertices.Add(a + normal * anchoA);
        vertices.Add(b + normal * anchoB);
        vertices.Add(b - normal * anchoB);
        color.a = Clamp01(alfa) * (tenue ? .67f : 1);
        for (int n = 0; n < 4; n++) colores.Add(color);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        indices.Add(i+2); indices.Add(i+3); indices.Add(i);
    }

    void Corte(float t)
    {
        if (resultado <= 0)
        {
            // Dos rastros de aire del lado del atacante, sin marca en el blanco.
            float y = .12f - .26f * t;
            for (int i = 0; i < 2; i++)
            {
                float x = -frente * .047f * i;
                Trazo(V(x,y), V(x - frente*.035f,y-.16f+i*.055f), .016f, 0,
                    new Color(.50f,.58f,.63f), .58f*(1-t));
            }
            return;
        }
        float fuerza = resultado == 3 ? 1.2f : resultado == 2 ? 1 : .76f;
        float escala = fuerza * (tenue ? .78f : 1);
        float arco = 1 - Suave(.08f, .74f, t);
        // La hoja cruza la horizontal en el cuadro 18 y sale por abajo.
        for (int capa = 0; capa < 3; capa++)
        {
            Vector2 anterior = default;
            float ancho = 0;
            for (int i = 0; i <= 16; i++)
            {
                float u = i / 16f, v = u - .66f + .46f * Suave(0, .43f, t);
                var p = V(-frente * (.65f*v*v + capa*.014f), -v*.93f) * escala;
                float w = Sin(PI*u) * (capa == 0 ? .082f : capa == 1 ? .044f : .015f);
                if (i > 0) Trazo(anterior, p, ancho, w, capa == 0 ? Tinta : capa == 1 ?
                    (sombra ? Jade : new Color(.6f,.66f,.69f)) : Plata, arco * .88f);
                anterior = p;
                ancho = w;
            }
        }
        float queda = 1 - Suave(.12f, 1, t);
        for (int i = 0; i < (tenue ? 3 : resultado == 3 ? 10 : resultado == 1 ? 3 : 6); i++)
        {
            float a = i * 2.4f + .3f;
            var d = V(frente * Cos(a), Sin(a)) * escala * (.16f + .055f * (i%4));
            var p = d * (1 - queda*.88f) + V(0,-t*t*.13f);
            Trazo(p, p + d * .64f * queda, .025f*escala, 0, i%2 == 0 ? Oro : Plata, queda);
        }
    }

    void Hilo(float t)
    {
        transform.position = VfxKit.Pecho(actor, .82f);
        Vector3 punto = VfxKit.Pecho(objetivo, .88f);
        var cam = Camera.main;
        if (cam)
        {
            // El objetivo puede estar en otra fila y a otra profundidad.
            Vector3 proyectado = cam.WorldToViewportPoint(punto);
            proyectado.z = cam.WorldToViewportPoint(transform.position).z;
            punto = cam.ViewportToWorldPoint(proyectado);
        }
        Vector2 destino = transform.InverseTransformPoint(punto);
        float alfa = cerrado ? 1-Suave(0,1,t) : 1;
        if (cerrado) t = 1;
        float signo = Sign(destino.x);
        Vector2 palma = V(-signo * Lerp(.31f,.15f,Suave(0,.8f,t)), Lerp(-.21f,0,t));
        for (int i = 0; i < 4; i++)
        {
            float a = i*PI*.5f + t*1.5f;
            var d = V(Cos(a),Sin(a));
            Trazo(palma + d*.12f, palma + d*.034f, 0,.023f,Jade,alfa*Suave(0,.24f,t));
        }
        float avance = Suave(.27f,.84f,t);
        if (avance <= 0) return;
        var inicio = V(signo*.09f,.012f);
        for (int j = 0; j < 2; j++)
        {
            Vector2 anterior = inicio;
            for (int i = 1; i <= 24; i++)
            {
                float u = avance*i/24;
                var p = Vector2.Lerp(inicio,destino,u) + V(0,Sin(PI*u)*(.10f + .06f*Cos(u*8-t*7+j*PI)));
                float w = .011f+.015f*i/24;
                Trazo(anterior,p,w*2,w*2,Tinta,.76f*alfa);
                Trazo(anterior,p,w,w,j == 0 ? Jade : Plata,alfa*(.38f+.48f*i/24));
                anterior = p;
            }
        }
    }

    void Runa(float t)
    {
        float cierre = Suave(0,.26f,t);
        float rotura = cerrado ? 0 : Suave(.1f,1,t);
        float alfa = 1-Suave(cerrado ? .56f : .14f,1,t);
        float radio = (.26f - .063f*cierre) * (tenue ? .84f : 1);
        for (int lado = -1; lado <= 1; lado+=2)
        {
            var centro = V(lado*((1-cierre)*.11f + rotura*.28f), -rotura*rotura*.21f);
            Vector2 a = centro + V(0,radio), b = centro + V(lado*radio*.84f,0);
            Vector2 c = centro + V(lado*radio*.13f,-radio*.87f);
            for (int j = 0; j < 2; j++)
            {
                float w = j == 0 ? .064f : .026f;
                Color color = j == 0 ? Tinta : cerrado ? Jade : Plata;
                Trazo(a,b,w*.64f,w,color,alfa);
                Trazo(b,c,w,.2f*w,color,alfa);
                Trazo(centro+V(lado*.14f,0),centro+V(0,.004f),w*.35f,w,color,alfa*cierre);
            }
            if (!tenue)
                for (int i = 0; i < 4; i++)
                {
                    var p = centro + V(lado*(.12f+.07f*i)*(1-cierre+.65f), (.22f-.13f*i)+t*.14f);
                    Trazo(p,p+V(.025f*lado,.044f),.024f,0,Jade,alfa*.83f);
                }
        }
        if (cerrado) Trazo(V(0,.14f),V(0,-.12f),.033f,.012f,Plata,cierre*alfa);
    }

    void Velo(float t)
    {
        float alfa = 1-Suave(.14f,1,t);
        for (int i = 0; i < (tenue ? 5 : 10); i++)
        {
            float x = Cos(i*2.4f)*.29f;
            float h = .48f + .15f*(i%4);
            var p = V(x*(1-t),.04f+t*.43f);
            for (int n=1; n<=10; n++)
            {
                float f = n*.1f;
                var q = V(x*(1-f-t*.65f)+.12f*Sin(f*5+t*3+i),.04f+t*.43f+h*f);
                Trazo(p,q,.128f*(1-f+.1f),.128f*(1-f),Tinta,.69f*alfa);
                if (i%3==0) Trazo(p,q,.018f*(1-f+.1f),.018f*(1-f),Jade,.65f*alfa);
                p=q;
            }
        }
    }
}
