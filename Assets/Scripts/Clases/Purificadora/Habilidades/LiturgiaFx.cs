using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Los trazos se expresan en casillas y se proyectan en el plano de la cámara.
// El reloj visual no interviene en las tiradas ni en la resolución de la habilidad.
public sealed class LiturgiaFx : MonoBehaviour
{
    enum Forma { Preparacion, Liberacion, Enmendar, Salmo, Coro, Limpieza, Custodia,
        Refugio, Eco, EcoEnVuelo, Bendicion, Báculo, Fuego, Llama, Destello, Velo, Sentencia, Castigo, Aura }
    static readonly Color Marfil = new Color(1,.985f,.82f);
    static readonly Color Miel = new Color(1,.72f,.24f);
    static readonly Color Coral = new Color(1,.33f,.12f);
    static readonly Color Jade = new Color(.36f,.98f,.72f);
    static readonly Color Nacar = new Color(.7f,.88f,1);
    static readonly Vector3 X = Vector3.right, Y = Vector3.up;
    static Material material;
    readonly List<Vector3> puntos = new List<Vector3>(768);
    readonly List<Color32> colores = new List<Color32>(768);
    readonly List<int> indices = new List<int>(3072);
    Mesh malla;
    Forma forma;
    Color tono;
    float edad, vida, intensidad = 1, frente = 1, fervor;
    int resultado = 2;
    Vector3 direccion = Vector3.right;
    Transform ancla;
    Unidad unidad;
    Buff ceguera;
    Vector3 previo, desfase;
    float casilla;

    static LiturgiaFx Crear(Forma forma, Vector3 lugar, float vida, Color tono, float demora = 0, int orden = 5000)
    {
        var go = new GameObject("Purificadora · " + forma);
        var fx = go.AddComponent<LiturgiaFx>();
        fx.forma = forma;
        fx.tono = tono;
        fx.vida = vida;
        fx.edad = -demora;
        fx.casilla = Max(.001f,VfxKit.Cas);
        go.transform.position = lugar;
        go.transform.localScale = Vector3.one * fx.casilla;
        if (!material) material = new Material(ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default"))
        {
            name="Pan de oro", hideFlags=HideFlags.HideAndDontSave, mainTexture=Texture2D.whiteTexture
        };
        fx.malla = new Mesh { name="Filigranas" };
        fx.malla.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.malla;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = orden;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return fx;
    }

    static float Calor(Unidad u)
    {
        int n = u is ClasePurificadora p ? Max(0,p.ObtenerFervor()) : 0;
        return n/(n+3f);
    }

    internal static LiturgiaFx Preparar(Unidad u, Habilidad h, Transform imagen)
    {
        var fx = Crear(Forma.Preparacion,VfxKit.PuntoSalida(u),0,
            h is Enmendar ? Jade : h is Purificacion ? Nacar : h is LlamaDivina ? Coral : Miel);
        fx.ancla = imagen;
        fx.fervor = h is LlamaDivina ? Calor(u) : 0;
        fx.intensidad = 0;
        return fx;
    }

    internal void Colocar(Vector3 p, float avance)
    {
        transform.position = p;
        intensidad = Clamp01(avance);
    }

    internal void Soltar()
    {
        forma = Forma.Liberacion;
        vida = .24f;
        edad = 0;
    }

    internal static void Enmendar(Unidad u) => Crear(Forma.Enmendar,VfxKit.Pecho(u),.81f,Jade);
    internal static void Purificar(Unidad u) => Crear(Forma.Limpieza,VfxKit.Pecho(u),.76f,Nacar);
    internal static void Salmo(Unidad u) => Crear(Forma.Salmo,VfxKit.Pecho(u),.93f,Miel);
    internal static void SalmoAliado(Unidad u, float demora) =>
        Crear(Forma.Coro,VfxKit.Pecho(u),.66f,Jade,demora);
    internal static void Proteger(Unidad u) => Crear(Forma.Custodia,VfxKit.Pecho(u),.63f,Miel).intensidad = VfxKit.Esc(u);
    internal static void Aura(Unidad u) => Crear(Forma.Aura,VfxKit.Pecho(u),.52f,Miel);
    internal static void Barrera(Casilla c, bool centro) =>
        Crear(Forma.Bendicion,c.transform.position,.51f,Miel,centro ? 0 : .1f).intensidad = centro ? 1 : .65f;

    internal static GameObject Suelo(Casilla c, bool eco)
    {
        return Crear(eco ? Forma.Eco : Forma.Refugio,c.transform.position+Y*(VfxKit.Cas*.035f),
            0,eco ? Jade : Miel,0,62-10*c.posY).gameObject;
    }

    // Los NPC ilustrados ya devuelven el pecho en movimiento. Para las demás
    // unidades seguimos el cuerpo aunque la casilla aún sea la del paso anterior.
    static Vector3 BlancoEco(Unidad u) =>
        SecuenciaNPC.De(u)?.PuntoIlustrado(.5f) ?? u.transform.position+Y*(VfxKit.Cas*.5f*VfxKit.Esc(u));

    internal static void ImpactoEco(Unidad u, bool cura)
    {
        var fx = cura ? Crear(Forma.Coro,BlancoEco(u),.66f,Jade) : Crear(Forma.Castigo,BlancoEco(u),.46f,Coral);
        fx.unidad = u;
    }

    internal void DespegarEco(Unidad objetivo, bool cura, float duracion)
    {
        forma = Forma.EcoEnVuelo;
        unidad = objetivo;
        tono = cura ? Jade : Coral;
        previo = Y*(.147f+.013f*Sin(edad*3.4f));
        edad = 0;
        vida = duracion;
        GetComponent<MeshRenderer>().sortingOrder = 5000;
    }

    internal static void Golpe(Unidad actor, Vector3 p, int resultado, bool sagrado = false)
    {
        var fx = Crear(Forma.Báculo,p,.31f,sagrado ? Coral : Miel);
        fx.frente = VfxKit.Frente(actor);
        fx.resultado = resultado;
        fx.intensidad = sagrado ? 1.18f : 1;
    }

    internal static Vector3 Centro(Obstaculo o) =>
        o.puntoEntrante ? o.puntoEntrante.position : o.transform.position + Y*(VfxKit.Cas*.47f);

    internal static void Vuelo(Unidad u, Transform proyectil)
    {
        var fx = Crear(Forma.Fuego,proyectil.position,0,Coral);
        fx.ancla = proyectil;
        if (proyectil.TryGetComponent(out ArrowFlight vuelo)) vuelo.visualMagico = fx.gameObject;
        fx.fervor = Calor(u);
        fx.direccion = X*VfxKit.Frente(u);
        var sec = SecuenciaPurificadora.Motor(u)?.purificadora;
        var origen = sec?.OrigenLlama() ?? proyectil.position;
        fx.desfase = origen-proyectil.position;
        fx.previo = origen;
    }

    internal static void LlamaDivina(Unidad actor, Vector3 p, int resultado)
    {
        if (resultado<=0) return; // ArrowFlight continúa de largo al fallar.
        var fx = Crear(Forma.Llama,p,.53f,Coral);
        fx.fervor = Calor(actor);
        fx.intensidad = resultado==3 ? 1.15f : resultado==1 ? .66f : 1;
        fx.resultado = resultado;
    }

    internal static void LuzCegadoraImpacto(Unidad u) =>
        Crear(Forma.Destello,VfxKit.Pecho(u,.76f),.43f,Marfil);
    internal static void Ceguera(Unidad u, Buff buff)
    {
        var fx = Crear(Forma.Velo,VfxKit.Pecho(u,.78f),0,Miel,.18f);
        fx.unidad = u;
        fx.ceguera = buff;
    }
    internal static void Castigar(Unidad u) => Crear(Forma.Sentencia,VfxKit.Pecho(u),.78f,Miel);
    internal static void Juicio(Unidad u) => Crear(Forma.Castigo,VfxKit.Pecho(u),.46f,Coral);

    void OnDestroy() { if (malla) Destroy(malla); }

    void LateUpdate()
    {
        if (BattleManager.Instance && BattleManager.Instance.PausaCombateActiva) return;
        if (edad<0) { edad+=Time.deltaTime; return; }
        if ((vida>0 && edad>=vida) || (forma==Forma.Preparacion && (!ancla || !ancla.gameObject.activeInHierarchy || edad>5)) ||
            (forma==Forma.EcoEnVuelo && (!unidad || !unidad.gameObject.activeInHierarchy || unidad.HP_actual<=0)) ||
            (forma==Forma.Fuego && !ancla) || (forma==Forma.Velo && (!unidad || !ceguera || unidad.HP_actual<=0)))
        {
            Destroy(gameObject);
            return;
        }
        var cam = Camera.main;
        if (cam) transform.rotation = cam.transform.rotation;
        if ((forma==Forma.Coro || forma==Forma.Castigo) && unidad) transform.position=BlancoEco(unidad);
        if (forma==Forma.Velo) transform.position=VfxKit.Pecho(unidad,.78f);
        if (forma==Forma.Fuego)
        {
            // Ajuste únicamente visual al báculo sin mover los marcadores de ArrowFlight.
            Vector3 p = ancla.position + desfase*(1-SmoothStep(0,1,edad/.16f));
            Vector3 d = transform.InverseTransformDirection(p-previo);
            d.z = 0;
            if (d.sqrMagnitude>.000001f) direccion=d.normalized;
            transform.position=previo=p;
        }
        Dibujar(vida>0 ? Clamp01(edad/vida) : 0);
        edad+=Time.deltaTime;
    }

    static float Campana(float u) => Max(0,Sin(PI*Clamp01(u)));
    static float Abrir(float u) => 1-Pow(1-Clamp01(u),3);
    static Vector3 Polar(float a) => new Vector3(Cos(a),Sin(a),0);
    static Vector3 Perp(Vector3 d) => new Vector3(-d.y,d.x,0);

    void Vertice(Vector3 p, Color c, float a)
    {
        puntos.Add(p);
        c.a=Clamp01(a);
        colores.Add(c);
    }

    // Borde suave, hombro de color y centro claro en una única tira.
    void Seccion(Vector3 p, Vector3 r, Color color, float a, bool primera)
    {
        int n=puntos.Count;
        Vertice(p-r,color,0);
        Vertice(p-r*.32f,color,a*.62f);
        Vertice(p,Color.Lerp(color,Marfil,.58f),a);
        Vertice(p+r*.32f,color,a*.62f);
        Vertice(p+r,color,0);
        if (primera) return;
        for(int j=n;j<n+4;j++)
        {
            indices.Add(j-5); indices.Add(j); indices.Add(j+1);
            indices.Add(j-5); indices.Add(j+1); indices.Add(j-4);
        }
    }

    void Rayo(Vector3 p, Vector3 eje, float ancho, Color c, float a)
    {
        Vector3 r=Perp(eje.normalized)*ancho;
        Seccion(p-eje,Vector3.zero,c,0,true);
        Seccion(p,r,c,a,false);
        Seccion(p+eje,Vector3.zero,c,0,false);
    }

    void Gema(Vector3 p, float r, Color c, float a)
    {
        for(int i=0;i<=12;i++) Seccion(p,Polar(PI*i/12)*r,c,.42f*a,i==0);
        Rayo(p,Y*r*.91f,r*.115f,Marfil,a);
        Rayo(p,X*r*.58f,r*.093f,Marfil,a);
    }

    // Bézier cuadrática de ancho variable, desde la raíz hasta la punta.
    void Pluma(Vector3 p, Vector3 q, Vector3 fin, float ancho, Color c, float a, float tramo=1)
    {
        for(int i=0;i<=14;i++)
        {
            float u=i/14f, x=u*tramo;
            Vector3 b=Vector3.Lerp(p,q,x), d=Vector3.Lerp(q,fin,x);
            float g=Campana(u)*(.45f+1.3f*(1-u));
            Seccion(Vector3.Lerp(b,d,x),Perp((d-b).normalized)*ancho*g,c,a,i==0);
        }
    }

    void Arco(Vector3 p, float rx, float ry, float ang, float largo, float ancho, Color c, float a)
    {
        int pasos=Max(8,CeilToInt(Abs(largo)*8));
        for(int i=0;i<=pasos;i++)
        {
            float x=(float)i/pasos;
            Vector3 d=Polar(ang+x*largo);
            Vector3 normal=new Vector3(ry*d.x,rx*d.y,0).normalized;
            Seccion(p+new Vector3(rx*d.x,ry*d.y,0),normal*ancho*(.18f+.82f*Campana(x)),c,a,i==0);
        }
    }

    void Motas(float t, int cantidad, float radio, Color c, bool suben)
    {
        for(int i=0;i<cantidad;i++)
        {
            float u=Clamp01(t*1.35f-.035f*(i%10));
            Vector3 d=Polar(i*2.4f+.45f);
            Vector3 p=suben ? new Vector3(radio*Sin(7*i+u*1.7f),u-.46f,0) :
                d*(radio*(.72f+.28f*Cos(7*i))*Abrir(u))-Y*.12f*u*u;
            float r=.021f+.021f*Sin(5*i)*Sin(5*i);
            Rayo(p,(suben ? Y : d)*r*(suben ? 1 : 2),.012f,i%3==0 ? Marfil : c,Campana(u));
        }
    }

    void Alas(Vector3 p, float r, float k, float a, Color c)
    {
        for(int lado=-1;lado<=1;lado+=2)
        {
            Vector3 x=X*(r*lado), y=Y*r;
            for(int i=0;i<5;i++)
            {
                float f=i/4f, u=Abrir(k*1.35f-.32f*f);
                Vector3 raiz=p+x*.05f-y*(.18f*f);
                Vector3 punta=p+x*(1-.42f*f)+y*(.87f-f*1.21f);
                Vector3 codo=p+x*(.76f-.13f*f)-y*(.05f+.52f*f);
                Pluma(raiz,codo,punta,r*(.092f-.03f*f),c,a,u);
                Pluma(raiz,codo+y*.045f,punta,r*.022f,Marfil,a,u);
            }
        }
    }

    void Roseton(Vector3 p, float r, float k, float a, int hojas)
    {
        for(int i=0;i<hojas;i++)
        {
            Vector3 d=Polar(PI*.5f+2*PI*i/hojas);
            Vector3 q=p+d*r*.52f;
            for(int lado=-1;lado<=1;lado+=2)
                Pluma(p+d*r*.16f,q+Perp(d)*(lado*r*.44f),p+d*r,.013f,tono,a,k);
            Rayo(p+d*r*.86f,d*r*.18f,.018f,Marfil,a*k);
        }
    }

    void Escudo(float t)
    {
        float a=Campana(t), k=Abrir(t*2.3f);
        float r=intensidad*(.28f+.21f*k);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Vector3 x=X*(r*lado), y=Y*r;
            for(int j=0;j<2;j++)
            {
                float b=1-j*.14f;
                Vector3 baseEscudo=-y*b, borde=(x*.78f+y*.54f)*b;
                Pluma(baseEscudo,(x*.9f-y*.57f)*b,borde,.034f-j*.019f,Miel,a,k);
                Pluma(borde,(x*.31f+y*.62f)*b,y*.93f*b,.027f-j*.013f,Marfil,a,k);
            }
        }
        Rayo(-Y*.045f,Y*r*.7f,.032f,Miel,a);
        Rayo(Y*.066f,X*r*.46f,.026f,Marfil,a);
        Gema(Y*.066f,.13f,Miel,a);
        Motas(t,9,.37f,Miel,true);
    }

    void Lenguas(Vector3 p, Vector3 eje, float largo, float a, int cantidad)
    {
        Vector3 n=Perp(eje);
        for(int j=0;j<cantidad;j++)
        {
            float f=(float)j/(cantidad-1)*2-1;
            float fase=edad*19+j*1.93f;
            float h=largo*(1-.32f*Abs(f)+.12f*Sin(fase));
            for(int i=0;i<=19;i++)
            {
                float u=i/19f;
                float delta=(f*(.08f+.21f*u)+Sin(7*u-fase)*(.024f+.043f*u))*Abrir(u*4);
                Vector3 b=p+eje*(u*h)+n*(delta*largo);
                Color c=Color.Lerp(Miel,Coral,Clamp01(1.47f*u+Abs(f)*.32f));
                Seccion(b,n*(.12f*largo*(1-u)*Abrir(u*6)*(.84f+.16f*Cos(9*u+fase))),c,a*(1-u*u),i==0);
            }
        }
        Gema(p,largo*.35f,Miel,a);
    }

    void BuscarObjetivo(float t)
    {
        // La gema sale vertical del sello. Al volar entre filas, curvarla hacia
        // un costado evita que el descenso tape el propio despegue.
        Vector3 fin=transform.InverseTransformPoint(BlancoEco(unidad));
        float lateral=.31f*(1-Clamp01(Abs(fin.x)*2));
        Vector3 arco=Y*.43f+X*lateral*(unidad.CasillaPosicion && unidad.CasillaPosicion.lado==1 ? -1 : 1);
        Vector3 Punto(float u) => Vector3.Lerp(previo,fin,u*u)+arco*Campana(u);

        float impulso=Campana(t);
        float sello=1-SmoothStep(0,1,t*2.7f);
        if (sello>0)
            for (int j=0;j<4;j++)
                Arco(Vector3.zero,.19f*sello,.063f*sello,j*PI*.5f+t,1.35f,.018f,Jade,sello);

        Color luz=Color.Lerp(Jade,tono,SmoothStep(0,1,t*2));
        Vector3 p=Punto(t);
        for (int i=0;i<=16;i++)
        {
            float f=i/16f, u=Lerp(Max(0,t-.42f),t,f);
            Vector3 normal=Perp(Punto(u+.005f)-Punto(u-.005f)).normalized;
            Seccion(Punto(u),normal*(.044f*f),luz,.93f*f,i==0);
        }
        for (int i=1;i<=6;i++)
        {
            float u=t-i*.058f;
            if (u>0) Rayo(Punto(u)+X*(.042f*Sin(i*4)),Y*.032f,.012f,Miel,(1-i/7f)*impulso);
        }
        float batir=1+.34f*Sin(3*PI*t)*impulso;
        Alas(p,.136f*batir,1,.8f*(1-t*t),Miel);
        Gema(p,.105f+.047f*impulso,luz,1);
        Rayo(p,Y*.135f,.018f,Marfil,impulso);
    }

    void Dibujar(float t)
    {
        puntos.Clear(); colores.Clear(); indices.Clear();
        Vector3 o=Vector3.zero;
        float a=Campana(t), k=Abrir(t), resto=1-t;
        float latido=.5f+.5f*Sin(edad*3.4f);
        switch(forma)
        {
            case Forma.Preparacion:
            case Forma.Liberacion:
            {
                float luz=SmoothStep(0,1,intensidad)*resto;
                float r=(.042f+.084f*intensidad+.045f*fervor)*(1+.9f*k);
                Gema(o,r,tono,luz);
                for(int j=0;j<4;j++)
                {
                    Vector3 d=Polar(PI*(.25f+.5f*j)+edad*1.44f);
                    Rayo(d*(r*1.14f),d*r*.39f,.013f,tono,luz);
                }
                if(forma==Forma.Liberacion) Motas(t,7,.3f,tono,false);
                break;
            }
            case Forma.Enmendar:
            {
                Vector3 p=Y*(-.2f+.27f*k);
                Alas(p,.48f,Abrir(t*1.7f),a,Jade);
                Gema(p,.17f,Jade,a);
                Rayo(p,Y*.21f,.024f,Marfil,a);
                Rayo(p+Y*.035f,X*.118f,.019f,Marfil,a);
                Motas(t,13,.32f,Jade,true);
                break;
            }
            case Forma.Limpieza:
            {
                float y=SmoothStep(-.46f,.53f,t);
                for(int i=0;i<3;i++)
                {
                    float r=.23f+.13f*Sin(PI*t)+.035f*i;
                    Arco(Y*(y-.056f*i),r,.098f,5*t+2*i,4.7f,.024f,i==0 ? Marfil : Nacar,a);
                }
                for(int j=-1;j<=1;j+=2)
                    Pluma(new Vector3(.09f*j,-.47f,0),new Vector3(.62f*j,y,0),new Vector3(.17f*j,.56f,0),.037f,Nacar,a,k);
                Motas(t,17,.39f,Nacar,true);
                break;
            }
            case Forma.Coro:
            case Forma.Salmo:
            {
                bool solo=forma==Forma.Salmo;
                float r=solo ? .48f : .29f;
                Roseton(Y*.08f,r,Abrir(2*t),a*(solo ? .94f : .68f),solo ? 8 : 5);
                Gema(Y*.08f,.18f,tono,a);
                for(int j=0;j<2;j++)
                    Arco(-Y*.43f,r*(.45f+k),.08f+.038f*k,j*PI+2*t,2.96f,.02f,tono,a);
                Motas(t,solo ? 12 : 6,r,tono,true);
                break;
            }
            case Forma.Custodia:
                Escudo(t);
                break;
            case Forma.EcoEnVuelo:
                BuscarObjetivo(t);
                break;
            case Forma.Refugio:
            case Forma.Eco:
            case Forma.Bendicion:
            {
                bool eco=forma==Forma.Eco, creando=forma==Forma.Bendicion;
                float r=eco ? .19f : creando ? .42f*k : .393f;
                float luz=creando ? intensidad*a : .56f+.19f*latido;
                for(int j=0;j<4;j++)
                {
                    float ang=j*PI*.5f;
                    Arco(o,r,r*.33f,ang+.11f,1.35f,.014f,tono,luz);
                    Vector3 p=new Vector3(r*Cos(ang),r*.33f*Sin(ang),0);
                    Rayo(p,Y*(creando ? .33f*k : .051f),.017f,tono,luz);
                    Rayo(p,X*.035f,.01f,Marfil,luz);
                }
                if(eco)
                {
                    Vector3 p=Y*(.134f+.026f*latido);
                    Gema(p,.105f,Jade,.95f);
                    Alas(p,.136f,1,.78f,Miel);
                }
                else if(!creando)
                    Arco(o,r*.87f,r*.284f,0,2*PI,.009f,Miel,luz);
                break;
            }
            case Forma.Aura:
                Alas(Y*.19f,.27f,k,a*.72f,Miel);
                break;
            case Forma.Báculo:
            {
                float potencia=intensidad*(resultado==3 ? 1.16f : resultado==1 ? .69f : 1);
                Vector3 p=resultado<=0 ? Y*.32f-X*.16f*frente : o;
                Vector3 d=new Vector3(.74f*frente,-.67f,0);
                for(int i=0;i<2;i++)
                    Pluma(p-d*.58f,p+Perp(d)*(.19f-i*.11f)*frente,p+d*.36f,
                        i==0 ? .037f : .016f,i==0 ? tono : Marfil,resto,Abrir(t*5));
                if(resultado>0)
                {
                    Gema(o,.23f*potencia,tono,resto);
                    Motas(t,resultado==3 ? 14 : 8,.45f*potencia,tono,false);
                }
                break;
            }
            case Forma.Fuego:
            {
                float largo=(.46f+.28f*fervor)*(.38f+.62f*Abrir(edad/.14f));
                Lenguas(o,-direccion,largo,1,5);
                Rayo(o,direccion*.21f,.032f,Marfil,.98f);
                for(int j=0;j<7;j++)
                {
                    float u=Repeat(edad*2.7f+.618f*j,1);
                    Vector3 p=-direccion*largo*u+Perp(direccion)*(.17f*u*Sin(j*4));
                    Rayo(p,direccion*.042f,.012f,Miel,1-u);
                }
                break;
            }
            case Forma.Llama:
            {
                float r=intensidad*(.42f+.23f*fervor);
                Lenguas(Y*(-.18f+.35f*t),Y,r*(.63f+.57f*Campana(t)),1-t*t,7);
                Motas(t,resultado==3 ? 18 : 12,r*1.14f,Coral,false);
                for(int lado=-1;lado<=1;lado+=2)
                    Arco(o,r*k*.76f,r*k*.84f,lado*PI*.5f+.26f,2.45f,.027f,Miel,resto);
                break;
            }
            case Forma.Destello:
                Gema(o,.35f*resto,Marfil,resto);
                Rayo(o,X*(.28f+.36f*k),.038f,Miel,resto);
                for(int i=0;i<12;i++)
                {
                    Vector3 d=Polar(i*PI/6+.19f);
                    Rayo(d*.21f*k,d*(.12f+.08f*(i%2))*k,.018f,Miel,resto);
                }
                break;
            case Forma.Velo:
                for(int i=-1;i<=1;i+=2)
                {
                    Pluma(o,Y*-.065f+X*.087f*i,X*.178f*i,.021f,Miel,.77f);
                    Rayo(X*.084f*i-Y*.052f,Polar(i*.46f+PI*.5f)*.031f,.01f,Marfil,.7f);
                }
                Gema(-Y*.053f,.026f+.014f*latido,Miel,.85f);
                break;
            case Forma.Sentencia:
            {
                float cierre=SmoothStep(0,1,(t-.14f)*2.3f);
                Vector3 p=Y*(.53f-.38f*cierre);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 lado=X*j*(1.24f-.54f*cierre);
                    Pluma(p+lado*.28f+Y*.17f,p+lado*.27f-Y*.19f,p-Y*.24f,.04f,Miel,a,Abrir(t*2));
                    Rayo(p+lado*.145f,Polar(PI*.5f+.47f*j)*.17f,.024f,Coral,a);
                    Rayo(p+lado*.13f+Y*.08f,new Vector3(.15f*j,.11f,0),.016f,Miel,cierre*a);
                }
                Rayo(p,Y*.285f,.037f,Miel,a);
                Gema(p,.107f+.074f*Campana(cierre),Coral,a);
                break;
            }
            case Forma.Castigo:
            {
                Vector3 p=Y*(.51f-.74f*Abrir(t*2));
                Rayo(p+Y*.36f,Y*.56f,.087f,Coral,resto);
                Rayo(p+Y*.36f,Y*.58f,.028f,Marfil,resto);
                Rayo(p+Y*.47f,X*.23f,.036f,Miel,resto);
                Gema(p,.22f,Miel,resto);
                Motas(t,11,.52f,Coral,false);
                break;
            }
        }
        malla.Clear();
        malla.SetVertices(puntos);
        malla.SetColors(colores);
        malla.SetTriangles(indices,0);
    }
}
