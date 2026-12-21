using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Una malla por conjuro. Las medidas locales son fracciones de casilla.
public sealed class CanalizadorVfx : MonoBehaviour
{
    enum Forma { Carga, Salida, Descarga, Filo, Fractura, Escudo, Apertura, Pliegue,
                 Acopio, Inestable, Frente, Poder, Marca, Pulso, Retorno, Residuo }

    static readonly Color Hielo = new Color(.88f,1,.98f);
    static readonly Color Turquesa = new Color(.19f,.94f,.94f);
    static readonly Color Indigo = new Color(.26f,.37f,1);
    static readonly Color Lila = new Color(.77f,.49f,1);
    static readonly Color Ambar = new Color(1,.69f,.33f);
    static readonly Vector3 X = Vector3.right, Y = Vector3.up;
    static Material tinta;
    readonly List<Vector3> puntos = new List<Vector3>(512);
    readonly List<Color32> colores = new List<Color32>(512);
    readonly List<int> indices = new List<int>(1536);
    Mesh malla;
    Forma forma;
    Color tono;
    float edad, vida, escala, fuerza = 1;
    int nivel, resultado = 2;
    Vector3 destino;
    Unidad seguir;
    bool cargaPoder;
    Vector3 entradaFila;
    float frente;

    static CanalizadorVfx Nuevo(Forma forma, Vector3 origen, float vida, Color tono)
    {
        var go = new GameObject("Canalizador · " + forma);
        var fx = go.AddComponent<CanalizadorVfx>();
        fx.forma = forma;
        fx.vida = vida;
        fx.tono = tono;
        fx.escala = Max(.001f, VfxKit.Cas);
        go.transform.position = origen;
        go.transform.localScale = Vector3.one * fx.escala;
        if (!tinta) tinta = new Material(ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default")) {
            name = "Tinta espectral", hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };
        fx.malla = new Mesh { name = "Trazos arcanos" };
        fx.malla.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.malla;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = tinta;
        renderer.sortingOrder = forma == Forma.Residuo ? 62 : 5000;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return fx;
    }

    internal static CanalizadorVfx Preparar(Vector3 p, Habilidad h, int energia)
    {
        Color color = h is AcumulacionInestable ? Ambar :
            h is SifonArcano || h is Instatransporte || h is DescargaDesintegradora ? Lila : Turquesa;
        var fx = Nuevo(Forma.Carga,p,0,color);
        fx.cargaPoder = h is DescargaDePoder;
        fx.nivel = h is DescargaArcana ? energia : 1;
        return fx;
    }

    internal void Soltar(Vector3 p)
    {
        transform.position = p;
        forma = Forma.Salida;
        edad = 0;
        vida = .18f;
    }

    internal static int DuracionDescargaMs(int nivel) => 420 + 25 * nivel;
    internal const float Llegada = .38f;

    internal static void Disparar(Unidad actor, Vector3 fin, int energia, int resultado)
    {
        var fx = Nuevo(Forma.Descarga,SelloCanalizador.Salida(actor),DuracionDescargaMs(energia)*.001f,Turquesa);
        AudioClases.Magia(nameof(DescargaArcana), .72f, .085f);
        fx.destino = fin;
        fx.nivel = Clamp(energia,0,3);
        fx.resultado = resultado;
        fx.fuerza = resultado == 3 ? 1.18f : resultado == 1 ? .74f : 1;
    }

    internal static void HojaDeEnergia(Unidad actor, Vector3 fin, int resultado)
    {
        var fx = Nuevo(Forma.Filo,fin,.32f,Turquesa);
        fx.frente = VfxKit.Frente(actor);
        fx.resultado = resultado;
    }

    internal static void Ruptura(Unidad actor, Vector3 fin, int resultado)
    {
        var fx = Nuevo(Forma.Fractura,fin,.49f,Lila);
        fx.destino = SelloCanalizador.Salida(actor);
        fx.resultado = resultado;
    }

    internal static void Escudo(Unidad u) => Nuevo(Forma.Escudo,VfxKit.Pecho(u),.62f,Turquesa).fuerza = VfxKit.Esc(u);
    internal static void Umbral(Unidad u) => Nuevo(Forma.Apertura,VfxKit.Pecho(u),.69f,Lila);
    internal static void Traslado(Unidad u, bool sale) =>
        Nuevo(Forma.Pliegue,VfxKit.Pecho(u),.34f,sale ? Lila : Turquesa).frente = sale ? -1 : 1;
    internal static void Acumular(Unidad u, bool inestable) =>
        Nuevo(inestable ? Forma.Inestable : Forma.Acopio,VfxKit.Pecho(u),.64f,inestable ? Ambar : Turquesa);
    internal const int BarridoMs = 400;
    internal static void Barrido(Vector3 palma, Vector3 entrada, Vector3 fin)
    {
        var fx = Nuevo(Forma.Frente,palma,BarridoMs*.001f+.14f,Turquesa);
        Vector3 altura = Y*(.52f*fx.escala);
        fx.entradaFila = entrada+altura;
        fx.destino = fin+altura;
    }
    internal static void Poder(Vector3 fin, bool pleno) =>
        Nuevo(Forma.Poder,fin,.36f,Indigo).fuerza = pleno ? 1 : .62f;
    internal static GameObject Residuo(Vector3 p) => Nuevo(Forma.Residuo,p,0,Turquesa).gameObject;
    internal static CanalizadorVfx Marcar(Unidad u)
    {
        var fx = Nuevo(Forma.Marca,VfxKit.Pecho(u),0,Lila);
        fx.seguir = u;
        return fx;
    }
    internal void LiberarMarca() => Destroy(gameObject);
    internal static void Pulso(Unidad u, float fuerza = 1, bool resistido = false)
    {
        var fx = Nuevo(Forma.Pulso,VfxKit.Pecho(u),.4f,Lila);
        fx.fuerza = fuerza;
        fx.resultado = resistido ? 0 : 2;
    }
    internal static void Absorber(Vector3 origen, Unidad u) =>
        Nuevo(Forma.Retorno,origen,.48f,Lila).destino = VfxKit.Pecho(u);

    void OnDestroy() { if (malla) Destroy(malla); }

    void LateUpdate()
    {
        // La muerte puede desactivar al objetivo sin destruirlo ni descargar la escena.
        if (forma == Forma.Marca && (!seguir || seguir.HP_actual < 1f || !seguir.isActiveAndEnabled))
        {
            Destroy(gameObject);
            return;
        }
        if (BattleManager.Instance && BattleManager.Instance.PausaCombateActiva) return;
        if (forma == Forma.Marca)
        {
            transform.position = VfxKit.Pecho(seguir,.84f);
        }
        var cam = Camera.main;
        if (cam) transform.rotation = cam.transform.rotation;
        Dibujar(vida > 0 ? Clamp01(edad/vida) : 0,transform.InverseTransformPoint(destino));
        edad += Time.deltaTime;
        if (vida > 0 && edad >= vida) Destroy(gameObject);
    }

    // Cada sección tiene bordes transparentes y una cresta de color central.
    void Vertice(Vector3 p, Color color, float alfa)
    {
        puntos.Add(p);
        color.a = Clamp01(alfa);
        colores.Add(color);
    }

    void Seccion(Vector3 p, Vector3 radio, Color color, float alfa, bool inicio)
    {
        int n = puntos.Count;
        Vertice(p-radio,color,0);
        Vertice(p,color,alfa);
        Vertice(p+radio,color,0);
        if (inicio) return;
        for (int i=n; i<n+2; i++)
        {
            indices.Add(i-3); indices.Add(i); indices.Add(i+1);
            indices.Add(i-3); indices.Add(i+1); indices.Add(i-2);
        }
    }

    static Vector3 Polar(float a) => new Vector3(Cos(a),Sin(a),0);
    static Vector3 Normal(Vector3 d) => new Vector3(-d.y,d.x,0).normalized;
    static float Arco(float t) => Sin(PI*Clamp01(t));
    static float Suave(float t) => 1-Pow(1-Clamp01(t),3);

    void Punta(Vector3 p, Vector3 eje, float ancho, Color color, float alfa)
    {
        Vector3 r = Normal(eje)*ancho;
        Seccion(p-eje,Vector3.zero,color,0,true);
        Seccion(p,r,color,alfa,false);
        Seccion(p+eje,Vector3.zero,color,0,false);
    }

    void Luz(Vector3 p, float r, Color color, float alfa)
    {
        // Media vuelta basta porque la sección cubre los dos radios.
        for (int i=0;i<=10;i++)
        {
            float a = i*PI/10;
            Seccion(p,Polar(a)*r,color,alfa,i==0);
        }
        Punta(p,Y*r*.58f,.13f*r,Hielo,alfa);
        Punta(p,X*r*.85f,.08f*r,Hielo,alfa);
    }

    void Curva(Vector3 p, float rx, float ry, float a, float largo, float ancho, Color c, float alfa)
    {
        int pasos = Max(8,CeilToInt(8*Abs(largo)));
        for (int i=0;i<=pasos;i++)
        {
            float u = (float)i/pasos;
            Vector3 d = Polar(a+largo*u);
            Seccion(p+new Vector3(d.x*rx,d.y*ry,0),d*(ancho*Arco(u)),c,alfa,i==0);
        }
    }

    void Astillas(Vector3 p, float t, int cantidad, float radio, Color color, float alfa)
    {
        for (int i=0;i<cantidad;i++)
        {
            Vector3 d = Polar(2.4f*i+.34f);
            float u = Clamp01(t*(1+.13f*(i%4)));
            float r = radio*(.7f+.3f*Cos(i*7));
            Punta(p+d*(r*Suave(u))-Y*(.09f*u*u),d*(.012f+.072f*Arco(u)),.014f,
                i%3==0 ? Hielo : color,alfa*(1-u));
        }
    }

    // La punta llega en los primeros milisegundos. La cola se recoge hacia
    // el objetivo mientras las hebras exteriores se abren y pierden luz.
    void Descarga(Vector3 fin, float t)
    {
        if (resultado <= 0) fin += Y*.43f;
        Vector3 n = Normal(fin);
        float cabeza = Suave(t/Llegada);
        float cola = SmoothStep(0,1,(t-.21f)/.73f);
        float ancho = .035f+.016f*nivel;
        float brillo = 1-SmoothStep(0,1,(t-Llegada)/.52f);
        if (resultado <= 0)
        {
            // Cruzar a la hora de la esquiva sin frenar en seco. La estela usa el trayecto completo.
            const float salida = Llegada;
            float distancia = fin.magnitude;
            float extra = Min(.78f, distancia*.5f);
            float cruce = distancia / Max(.001f, distancia+extra);
            fin += fin.normalized*extra;
            float vuelo = Clamp01(t/Llegada);
            float paso = Clamp01((t-Llegada)/salida);
            float impulso = (1-cruce)*Llegada/salida;
            cabeza = cruce*cabeza + impulso*(vuelo-cabeza) + (1-cruce)*paso;
            cola = cabeza*SmoothStep(0,1,(t-.21f)/(Llegada+salida-.21f));
            brillo = 1-SmoothStep(0,1,paso);
        }
        for (int j=nivel+1;j>=-1;j--)
        {
            float fase = j*2.4f-9*t;
            float radio = j<0 ? ancho*.51f : j==0 ? ancho*2.5f : .014f+.003f*nivel;
            Color c = j<0 ? Hielo : j==0 ? Turquesa : j%2==1 ? Indigo : Turquesa;
            for (int i=0;i<=48;i++)
            {
                float u = i/48f, x = Lerp(cola,cabeza,u);
                float onda = Sin(9*x-5*t)*.029f;
                if (j>0) onda += Sin(13*x+fase)*(.052f+.026f*nivel+.08f*t);
                Vector3 p = x*fin+n*(onda*Arco(x));
                float grosor = Sqrt(Max(0,Arco(u)))*(1-.55f*t);
                float opacidad = brillo*Suave(u*4)*(j==0 ? .76f : 1);
                Seccion(p,n*(radio*grosor),c,opacidad,i==0);
            }
        }
        Vector3 punta = fin*cabeza;
        Luz(punta,ancho*3.5f,Turquesa,brillo*.8f);
        if (resultado<=0 || t<Llegada) return;
        float golpe = (t-Llegada)/(1-Llegada);
        float r = (.23f+.078f*nivel)*fuerza;
        Luz(fin,r*(1-.55f*golpe),Turquesa,1-golpe);
        Punta(fin,Polar(1.24f)*r*(1.1f-golpe),.029f,Hielo,1-golpe);
        Astillas(fin,golpe,6+nivel*3,r*1.3f,Turquesa,1);
        for (int i=0;i<2;i++)
            Curva(fin,r*Suave(golpe),r*.72f*Suave(golpe),i*PI+golpe,2.5f,.025f,Hielo,1-golpe);
        if (resultado==3) Punta(fin,Polar(1.15f)*r*1.36f,.04f,Hielo,1-golpe);
    }

    // El mismo núcleo de Descarga Arcana, rodeado por dos cintas de índigo.
    void SelloPoder(float radio, float giro, float alfa)
    {
        Vector3 p = Vector3.zero;
        for (int i=0;i<2;i++)
        {
            float ang = giro+i*PI;
            Curva(p,radio,radio*.86f,ang,2.85f,.064f,Indigo,alfa);
            Curva(p,radio,radio*.86f,ang+.27f,2.2f,.021f,Turquesa,alfa);
        }
        float r = radio*.67f;
        for (int i=0;i<4;i++)
        {
            float ang = i*PI/2-giro*.45f;
            Curva(p,r,r,ang,PI/2,.012f,Turquesa,alfa);
            Punta(Polar(ang)*r,Y*.039f,.023f,Hielo,alfa);
        }
        Luz(p,.18f,Indigo,alfa);
        Punta(p,Y*.093f,.064f,Turquesa,alfa);
        Punta(p,Y*.072f,.045f,Hielo,alfa);
    }

    // La primera parte se curva desde la palma. A partir de la primera
    // casilla el pulso atraviesa la fila y se recoge al resolver el daño.
    void BarridoPoder(Vector3 entrada, Vector3 fin, float t)
    {
        float tramo = entrada.magnitude;
        float union = Clamp(tramo/Max(.001f,tramo+(fin-entrada).magnitude),.05f,.95f);
        Vector3 Trayecto(float x)
        {
            if (x>=union) return Vector3.Lerp(entrada,fin,(x-union)/(1-union));
            float u = x/union;
            return new Vector3(entrada.x*u,entrada.y*Suave(u),entrada.z*u);
        }

        float avance = Clamp01(edad/(BarridoMs*.001f));
        float cabeza = 1-Pow(1-avance,1.45f);
        float cola = SmoothStep(0,1,(t-.31f)/.69f);
        float alfa = 1-SmoothStep(0,1,(t-.72f)/.28f);
        Vector3 punta = Trayecto(cabeza);
        for (int capa=0;capa<6;capa++)
        {
            bool cinta = capa>=2;
            bool filo = capa%2==1;
            float ancho = cinta ? (filo ? .021f : .084f) : (filo ? .036f : .135f);
            Color color = cinta ? (filo ? Turquesa : Indigo) : (filo ? Hielo : Turquesa);
            for (int i=0;i<=56;i++)
            {
                float u = i/56f, x = Lerp(cola,cabeza,u);
                float k = Sqrt(Max(0,Arco(u)));
                float onda = cinta ? Sin(10*x-6*t)*.155f*(capa<4 ? 1 : -1) : Sin(9*x-5*t)*.029f;
                Vector3 p = Trayecto(x)+Y*(onda*k);
                Seccion(p,Y*(ancho*k),color,alfa*Suave(u*5)*(capa==0 ? .72f : 1),i==0);
            }
        }
        float radio = .27f*Suave(avance*4);
        for (int i=0;i<2;i++)
            Curva(punta,radio*.38f,radio,PI*i+edad*6,2.83f,.024f,Turquesa,alfa);
        Luz(punta,.21f,Turquesa,alfa);
    }

    void Dibujar(float t, Vector3 fin)
    {
        puntos.Clear(); colores.Clear(); indices.Clear();
        float s = Suave(t), a = 1-t, pulso = Arco(t);
        Vector3 centro = Vector3.zero;
        switch (forma)
        {
            case Forma.Descarga:
                Descarga(fin,t);
                break;
            case Forma.Carga:
            case Forma.Salida:
            {
                if (cargaPoder)
                {
                    float carga = forma==Forma.Carga ? Suave(edad/.26f) : 1;
                    SelloPoder(.29f*(.48f+.52f*carga+.55f*s),2.2f*carga+t,carga*a);
                    break;
                }
                float k = forma==Forma.Carga ? Suave(edad/.42f) : 1;
                float r = (.078f+.032f*nivel)*(.42f+.58f*k);
                Luz(centro,r*1.45f,tono,k*a);
                for (int i=0;i<3+nivel;i++)
                {
                    float ang = i*2*PI/(3+nivel)+edad*5;
                    float dist = r*(2.1f-k+s);
                    Curva(centro,dist,dist,ang,.94f,.015f,tono,a);
                    Punta(Polar(ang)*dist,Polar(ang)*.032f,.014f,Hielo,a);
                }
                break;
            }
            case Forma.Filo:
            {
                Vector3 p = X*frente*(resultado<=0 ? -.62f : -.32f);
                for (int i=0;i<3;i++)
                {
                    float r = .61f-.058f*i;
                    Curva(p,r*frente,r,-1.1f+1.8f*t*t,2.22f*Suave(t*3),i==0?.072f:.029f,
                        i==0 ? Hielo : tono,a);
                }
                if (resultado>0) Astillas(centro,t,resultado==3 ? 14 : 8,.47f,tono,1);
                break;
            }
            case Forma.Fractura:
            {
                Vector3 p = resultado<=0 ? Y*.6f : centro;
                Punta((fin+p)/2,(fin-p)/2,.095f,Indigo,Clamp01(1-3*t));
                Punta((fin+p)/2,(fin-p)/2,.029f,Hielo,Clamp01(1-3*t));
                if (resultado<=0) break;
                for (int i=0;i<8;i++)
                {
                    Vector3 d = Polar(i*PI/4+.19f);
                    Vector3 q = d*(.04f+.38f*s)+Y*(t*t*.26f);
                    Punta(q,d*(.19f*a),.058f,tono,a);
                    Punta(q,d*(.14f*a),.016f,Hielo,a);
                }
                Luz(centro,.43f*a,Indigo,a);
                Astillas(centro,t,16,.68f,Lila,1);
                break;
            }
            case Forma.Escudo:
                for (int i=0;i<6;i++)
                {
                    float ang = PI*i/3+PI/6;
                    float r = fuerza*(.24f+.3f*Suave(t*2));
                    Vector3 p = Polar(ang)*r, q = Polar(ang+PI/3)*r;
                    Punta((p+q)/2,(p-q)*.56f,.055f,tono,pulso);
                    Punta((p+q)/2,(p-q)*.53f,.014f,Hielo,pulso);
                    Punta(p,Polar(ang)*.076f,.03f,Hielo,pulso);
                }
                Curva(centro,.49f*fuerza,.51f*fuerza,7*t,2.7f,.044f,tono,a);
                break;
            case Forma.Apertura:
            case Forma.Pliegue:
            {
                bool portal = forma==Forma.Apertura;
                float k = portal ? pulso : frente<0 ? 1-s : s;
                float luz = portal ? pulso : frente<0 ? 1-t*t : a;
                for (int i=-1;i<=1;i+=2)
                {
                    Curva(centro,.42f*k,.61f,i*PI/2,PI,.052f,tono,luz);
                    for (int j=1;j<=5;j++)
                    {
                        float x = j*.073f*k;
                        Punta(X*(i*x)+Y*(.15f*Sin(j*4+6*t)),Y*(.64f-x),.023f,
                            j%2==0 ? Hielo : tono,luz);
                    }
                }
                if (portal) Astillas(centro,t,13,.62f,tono,1);
                break;
            }
            case Forma.Acopio:
            case Forma.Inestable:
            {
                bool inestable = forma==Forma.Inestable;
                for (int i=0;i<6;i++)
                {
                    float ang = i*PI/3+5*t;
                    float r = .05f+.52f*(1-t*t);
                    if (inestable) r *= .87f+.19f*Sin(26*t+i*3);
                    Curva(centro,r,r*.83f,ang,-1.4f,.026f,i%2==0 ? tono : Indigo,pulso);
                    Punta(new Vector3(Cos(ang),.83f*Sin(ang),0)*r,Polar(ang+1.57f)*.062f,.024f,Hielo,pulso);
                }
                Luz(centro,.32f*s,tono,Arco(t*t));
                if (inestable) Astillas(centro,Clamp01((t-.52f)*2.08f),11,.52f,Ambar,pulso);
                break;
            }
            case Forma.Frente:
                BarridoPoder(transform.InverseTransformPoint(entradaFila),fin,t);
                break;
            case Forma.Poder:
                SelloPoder((.09f+.44f*s)*fuerza,2.2f+2.4f*t,a*fuerza);
                Luz(centro,.31f*a,Turquesa,a*a*fuerza);
                break;
            case Forma.Pulso:
            case Forma.Marca:
            case Forma.Residuo:
            {
                bool fijo = forma!=Forma.Pulso;
                float r = fijo ? .105f+.014f*Sin(4*edad) : fuerza*(resultado==0 ? .32f*s : .39f*(1-s));
                float h = forma==Forma.Residuo ? .37f : 1;
                for (int i=0;i<3;i++)
                    Curva(centro,r*1.5f,r*h,2*PI*i/3+edad*2,1.72f,.019f,tono,.86f*a);
                if (resultado>0) Luz(Y*(1-h)*.14f,r*.88f,tono,.84f*a);
                break;
            }
            case Forma.Retorno:
                for (int i=0;i<3;i++)
                {
                    float u = Clamp01(t*1.3f-.14f*i);
                    Vector3 p = fin*u+Y*(Arco(u)*(.21f+.13f*i));
                    Luz(p,.116f,tono,Arco(u));
                    Punta(p,fin.normalized*.19f,.021f,Hielo,Arco(u));
                }
                break;
        }
        malla.Clear();
        malla.SetVertices(puntos);
        malla.SetColors(colores);
        malla.SetTriangles(indices,0);
    }
}
