using UnityEngine;
using UnityEngine.UI;

// Efectos de mundo. El vuelo y las casillas siguen siendo propiedad del combate.
internal sealed class AlimaniaVfx : MonoBehaviour
{
    enum Fase { Vuelo, Estallido, Carga, Siembra, Masa }
    static readonly Color Bilis = new Color32(193, 228, 58, 255);
    static readonly Color Savia = new Color32(103, 164, 40, 255);
    static readonly Color Morado = new Color32(116, 48, 90, 255);
    static readonly Color Marfil = new Color32(254, 255, 172, 255);
    static Sprite gota, costra;
    Fase fase;
    SpriteRenderer[] partes;
    Transform proyectil;
    Vector3 destino;
    Vector3[] rastro;
    float cas, edad, duracion, fuerza, semilla;

    // Cutícula oscura, líquido a contraluz y reflejo duro. La costra tiene
    // un contorno lobulado y canales de savia quebrados entre las ampollas.
    static Sprite Pincel(bool suelo)
    {
        Sprite s = suelo ? costra : gota;
        if (s) return s;
        int n = suelo ? 192 : 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n*n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (2*x+1f)/n-1, v = (2*y+1f)/n-1;
            float r = Mathf.Sqrt(u*u+v*v);
            Color c;
            if (suelo)
            {
                float a = Mathf.Atan2(v,u);
                r += .09f*Mathf.Sin(5*a)+.065f*Mathf.Cos(9*a)+.04f*Mathf.Sin(17*a+2)+.022f*Mathf.Cos(31*a);
                float vena = Mathf.Sin(9*a+3*r+1.3f*Mathf.Sin(12*r+4*a));
                c = r > .72f ? new Color32(19,12,26,255) :
                    r > .66f && v < .1f ? Morado :
                    vena > .88f && r < .59f ? Savia :
                    vena > .32f ? new Color32(71,87,25,255) : new Color32(44,24,43,255);
                c.a = Mathf.Clamp01((.79f-r)*n*.5f);
            }
            else
            {
                float luz = u*.36f-v*.75f;
                c = r > .79f ? new Color(.09f,.055f,.11f) :
                    luz > .21f ? Color.white : luz > -.13f ? new Color(.55f,.72f,.43f) : new Color(.21f,.29f,.26f);
                if ((u+.31f)*(u+.31f)+(v-.4f)*(v-.4f) < .039f || (r > .63f && r < .72f && v > .16f))
                    c = Color.white;
                c.a = Mathf.Clamp01((.96f-r)*n*.5f);
            }
            pixels[y*n+x] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        s = Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        if (suelo) costra = s; else gota = s;
        return s;
    }

    static AlimaniaVfx Crear(Fase tipo, Vector3 origen, int cantidad, float segundos, int orden = 5000)
    {
        var fx = new GameObject("Alimaña " + tipo).AddComponent<AlimaniaVfx>();
        fx.transform.position = origen;
        fx.cas = VfxKit.Cas;
        fx.fase = tipo;
        fx.duracion = segundos;
        fx.partes = new SpriteRenderer[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            var sr = new GameObject("Bilis").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(fx.transform,false);
            sr.sprite = Pincel(tipo == Fase.Masa && i == 0);
            sr.sortingOrder = orden + i;
            sr.color = Color.clear;
            fx.partes[i] = sr;
        }
        return fx;
    }

    void Pintar(int i, Vector3 p, float ancho, float alto, Color color, float grados = 0, float alfa = 1)
    {
        var sr = partes[i];
        sr.transform.localPosition = p*cas;
        sr.transform.localRotation = Quaternion.Euler(0,0,grados);
        sr.transform.localScale = new Vector3(ancho*cas,alto*cas,1);
        color.a = Mathf.Clamp01(alfa);
        sr.color = color;
    }

    public static void Lanzar(GameObject misil)
    {
        foreach (var r in misil.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        var fx = Crear(Fase.Vuelo,misil.transform.position,10,float.PositiveInfinity);
        fx.proyectil = misil.transform;
        fx.rastro = new Vector3[fx.partes.Length];
        for (int i=0; i<fx.rastro.Length; i++) fx.rastro[i] = misil.transform.position;
        fx.Volar();
    }

    void Volar()
    {
        if (!proyectil) { Destroy(gameObject); return; }
        transform.position = proyectil.position;
        int fin = rastro.Length-1;
        rastro[fin] = transform.position;
        // Cadena de gotas limitada por distancia, incluso si baja la tasa de cuadros.
        for (int i=fin-1; i>=0; i--)
            rastro[i] = rastro[i+1] + Vector3.ClampMagnitude(rastro[i]-rastro[i+1],cas*(i<4 ? .088f : .055f));
        for (int i=0; i<=fin; i++)
        {
            float k = (float)i/fin;
            Vector3 d = rastro[Mathf.Min(fin,i+1)]-rastro[Mathf.Max(0,i-1)];
            float angulo = Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
            float radio = .032f+.114f*k*k;
            Vector3 p = (rastro[i]-transform.position)/cas;
            p.y -= Mathf.Clamp01(edad*12)*(1-k)*(1-k)*(.09f+.04f*Mathf.Sin(edad*21+i));
            Pintar(i,p,radio*1.55f,radio,Color.Lerp(Savia,Bilis,k),angulo,.45f+.55f*k);
        }
    }

    public static void Romper(Vector3 punto, int resultado, float frente, bool absorber = false)
    {
        if (resultado <= 0) return; // ArrowFlight prolonga el vuelo al fallar.
        float k = resultado == 1 ? .56f : resultado == 3 ? 1.25f : 1;
        var fx = Crear(Fase.Estallido,punto,resultado == 3 ? 15 : resultado == 1 ? 6 : 11,.39f);
        fx.fuerza = k*frente;
        fx.semilla = absorber ? 1 : 0;
        VfxKit.Destello(punto,absorber ? Morado : Marfil,.055f,.42f*k,.14f,.62f);
        fx.Salpicar(0);
    }

    void Salpicar(float t)
    {
        for (int i=0; i<partes.Length; i++)
        {
            float a = i*2.4f;
            float k = Mathf.Abs(fuerza);
            float alcance = k*(.78f+.33f*Mathf.Sin(13.7f*i+2));
            Vector3 v = new Vector3(.28f*fuerza+.51f*alcance*Mathf.Cos(a),.28f+.55f*alcance*Mathf.Sin(a),0);
            float u = semilla > 0 ? 1-t : t;
            Vector3 p = v*u-Vector3.up*(.84f*u*u);
            if (semilla > 0) p.y = Mathf.Abs(p.y)*.5f;
            Vector3 tangente = v-Vector3.up*(1.68f*u);
            float ancho = (.047f+.013f*(i%3))*k*(1-t*t);
            Pintar(i,p,ancho*(1+2*(1-t)),ancho,semilla > 0 ? Morado : i%3 == 0 ? Marfil : Bilis,
                Mathf.Atan2(tangente.y,tangente.x)*Mathf.Rad2Deg, (1-t)*4);
        }
    }

    public static void Cargar(Unidad u)
    {
        Crear(Fase.Carga,VfxKit.Pecho(u,.35f),9,.8f);
    }

    public static float Sembrar(Vector3 desde, Vector3 hasta, float demora)
    {
        var fx = Crear(Fase.Siembra,desde,5,.14f+demora*.3f);
        fx.destino = (hasta-desde)/fx.cas;
        return fx.duracion;
    }

    public static void Masa(GameObject modelo, int orden, float demora)
    {
        // Conservar el Image interactivo para TooltipTrampa.
        var pulso = modelo.GetComponentInChildren<UIGlowPulse>();
        if (pulso) pulso.enabled = false;
        var imagen = modelo.GetComponentInChildren<Image>();
        if (imagen) imagen.color = Color.clear;
        foreach (var ps in modelo.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var fx = Crear(Fase.Masa,modelo.transform.position,12,float.PositiveInfinity,orden);
        fx.transform.SetParent(modelo.transform,true);
        fx.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = orden;
        fx.semilla = Mathf.Repeat(modelo.transform.position.x*13+modelo.transform.position.z*17,6.28f);
        fx.edad = -demora;
        fx.DibujarMasa();
    }

    void DibujarMasa()
    {
        if (edad < 0) return;
        float crecer = Mathf.SmoothStep(.35f,1,edad/.14f);
        float pulso = Mathf.Sin(edad*3+semilla);
        Pintar(0,Vector3.zero,1.04f*crecer,(.34f+.018f*pulso)*crecer,Color.white,3*Mathf.Sin(semilla));
        for (int i=1; i<partes.Length; i++)
        {
            float a = i*2.4f+semilla;
            float ciclo = Mathf.Repeat(edad*.54f+i*.39f+semilla,1);
            float burbuja = i>7 ? Mathf.SmoothStep(0,1,(ciclo-.72f)/.28f) : 0;
            float r = i>7 ? .078f : .13f+.055f*Mathf.Sin(a*3);
            r *= crecer*(.94f+.12f*Mathf.Sin(edad*4+a))*(1-burbuja);
            Vector3 p = new Vector3(.292f*Mathf.Cos(a),.052f*Mathf.Sin(a)+.24f*r+.18f*burbuja,0);
            Pintar(i,p*crecer,r*1.13f,r,i%4==0 ? Morado : i%2==0 ? Savia : Bilis);
        }
    }

    void LateUpdate()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
        edad += fase == Fase.Carga ? Time.unscaledDeltaTime : Time.deltaTime;
        if (edad >= duracion) { Destroy(gameObject); return; }
        Dibujar(edad/duracion);
    }

    void Dibujar(float t)
    {
        switch (fase)
        {
            case Fase.Vuelo: Volar(); break;
            case Fase.Masa: DibujarMasa(); break;
            case Fase.Estallido: Salpicar(t); break;
            case Fase.Carga:
                for (int i=0; i<partes.Length; i++)
                {
                    float a = i*2.4f+t*(1.6f+.55f*Mathf.Cos(i));
                    float r = (.33f+.085f*Mathf.Sin(i*5+t*4))*(1-t)+.045f;
                    Pintar(i,new Vector3(Mathf.Cos(a),.72f*Mathf.Sin(a),0)*r,.085f+.08f*Mathf.Abs(Mathf.Sin(i*4+t*6)),.054f,
                        i%3==0 ? Morado : Bilis,a*Mathf.Rad2Deg+39f*(1-t),t*3);
                }
                break;
            case Fase.Siembra:
                for (int i=0; i<partes.Length; i++)
                {
                    float u = Mathf.Clamp01(t*1.23f-(4-i)*.058f);
                    Vector3 p = destino*u+Vector3.up*(.85f*u*(1-u));
                    float angulo = Mathf.Atan2(destino.y+.85f*(1-2*u),destino.x)*Mathf.Rad2Deg;
                    Pintar(i,p,.08f+.022f*i,.032f+.012f*i,i<2 ? Morado : Bilis,angulo);
                }
                break;
        }
    }
}
