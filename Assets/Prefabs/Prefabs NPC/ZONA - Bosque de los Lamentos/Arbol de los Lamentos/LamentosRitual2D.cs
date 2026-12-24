using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Fajas de tinta y motas del Árbol de los Lamentos. Un mesh por efecto, sin luces ni Random del combate.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
internal sealed class LamentosRitual2D : MonoBehaviour
{
    enum Gesto { CargaVaina, CargaBrote, CargaLamento, MarcaLamento, OndaLamento, EcoLamento, HeridaVaina, Brote, Enredadera }
    const float Ta = 2 * Mathf.PI;
    static readonly Color Sombra = new Color(.014f, .063f, .054f);
    static readonly Color Turquesa = new Color(.24f, .68f, .57f);
    static readonly Color Hueso = new Color(.63f, .87f, .72f);
    static readonly Color Hiedra = new Color(.33f, .49f, .18f);
    static readonly Color Polen = new Color(.67f, .72f, .36f);

    Gesto gesto;
    Transform seguimiento;
    LamentosAspecto2D emisor;
    Unidad unidad;
    Vector3 punto, derecha, arriba;
    bool miedo;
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
        var ancla = tipo == TipoVFXArbolLamentos.Lamento ? arbol.PuntoCalavera : arbol.PuntoGarra;
        Crear(g, ancla, ancla.position, duracion, arbol.gameObject);
    }

    internal static void MarcarLamento(GameObject objetivo, float duracion) =>
        Crear(Gesto.MarcaLamento, null, Centro(objetivo), duracion, objetivo);

    internal static void SoltarLamento(LamentosAspecto2D arbol)
    {
        Crear(Gesto.OndaLamento, arbol.PuntoCalavera, arbol.PuntoCalavera.position, 2.36f, arbol.gameObject);
    }

    internal static void AlcanzadoPorLamento(GameObject objetivo, bool miedo)
    {
        var eco = Crear(Gesto.EcoLamento, null, Centro(objetivo), miedo ? .98f : .48f, objetivo);
        if (eco) eco.miedo = miedo;
    }

    internal static void HeridaVaina(GameObject objetivo) =>
        Crear(Gesto.HeridaVaina, null, Centro(objetivo), .46f, objetivo);

    internal static void Brotar(Vector3 piso, GameObject objetivo = null) =>
        Crear(Gesto.Brote, null, piso, .66f, objetivo);

    internal static Vector3 Centro(GameObject objetivo)
    {
        if (!objetivo) return Vector3.zero;
        if (objetivo.TryGetComponent(out Unidad u))
        {
            // Durante el arrastre, la casilla cambia solo al llegar. Seguir el cuerpo desde el primer paso.
            if (!u.bGrande && u.CasillaForzadoaMover)
                return u.transform.position + Vector3.up * (VfxKit.Cas * .49f);
            return VfxKit.Pecho(u, .49f);
        }
        if (objetivo.TryGetComponent(out Obstaculo o) && o.CasillaPosicion)
            return o.CasillaPosicion.transform.position + Vector3.up * (VfxKit.Cas * .29f);
        return objetivo.transform.position + Vector3.up * (VfxKit.Cas * .22f);
    }

    static LamentosRitual2D Crear(Gesto g, Transform seguimiento, Vector3 centro, float duracion, GameObject quien)
    {
        Shader shader = ShaderCache.Find("Sprites/Default");
        if (!shader) return null;
        var go = new GameObject("Lamentos2D - " + g) { hideFlags = HideFlags.DontSave };
        if (BattleManager.Instance) go.transform.SetParent(BattleManager.Instance.transform, false);
        var efecto = go.AddComponent<LamentosRitual2D>();
        efecto.gesto = g;
        efecto.seguimiento = seguimiento;
        if (seguimiento && quien) efecto.emisor = quien.GetComponent<LamentosAspecto2D>();
        efecto.punto = centro;
        efecto.duracion = duracion;
        efecto.cas = Mathf.Max(.03f, VfxKit.Cas);
        efecto.pasos = GraphicsQuality.Current.particleSteps >= 1f ? 9 : 16;
        efecto.reducido = AccessibilitySettings.ReduceFlashes;
        // Las marcas y los surcos de Vaina acompañan el movimiento de la víctima.
        efecto.unidad = (g == Gesto.MarcaLamento || g == Gesto.EcoLamento || g == Gesto.HeridaVaina) && quien ? quien.GetComponent<Unidad>() : null;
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
        return efecto;
    }

    void LateUpdate()
    {
        if (!inicializado) return;
        if (!BattleManager.Instance || !BattleManager.Instance.PausaCombateActiva)
            tiempo += gesto == Gesto.Enredadera ? Time.deltaTime : Time.unscaledDeltaTime;
        if (tiempo >= duracion || (unidad && unidad.HP_actual <= 0))
        {
            Destroy(gameObject);
            return;
        }
        if (gesto == Gesto.CargaVaina || gesto == Gesto.CargaBrote || gesto == Gesto.CargaLamento)
        {
            if (!emisor || !emisor.Cargando || !seguimiento || !seguimiento.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            punto = seguimiento.position;
        }
        if (gesto == Gesto.OndaLamento)
        {
            if (!emisor || !emisor.Exhalando || !seguimiento || !seguimiento.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
            punto = seguimiento.position;
        }
        if (unidad) punto = Centro(unidad.gameObject);
        var bm = BattleManager.Instance;
        var cam = bm && bm.goCamara ? bm.goCamara.transform : null;
        derecha = cam ? cam.right : Vector3.right;
        arriba = cam ? cam.up : Vector3.up;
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
                Inspirar(t);
                break;
            case Gesto.MarcaLamento:
                // Dos medias lunas finas bajo el objetivo, sin bloquear su lectura ni el puntero.
                Vector3 low = punto - arriba * (cas*.31f);
                Arco(low, .25f + t*.08f, .44f, 3.35f, 2.25f, .047f, Turquesa, alpha*.61f, .018f);
                Arco(low, .25f + t*.08f, .44f, .18f, 2.34f, .047f, Hueso, alpha*.49f, .013f);
                break;
            case Gesto.OndaLamento:
                Exhalar();
                Vendaval();
                Bramido();
                Hojarasca();
                break;
            case Gesto.EcoLamento:
                // La reacción visual sigue a la onda sin retrasar la tirada ni el texto.
                float eco = Rampa(tiempo,.14f,.32f)*alpha;
                for (int lado=-1; lado<=1; lado+=2)
                {
                    float distancia = miedo ? .39f-.17f*t : .23f+.29f*t;
                    Vector3 centro = punto + (derecha*(lado*distancia)+arriba*(t*.25f-.07f))*cas;
                    Arco(centro,.092f+.028f*t,1.32f,lado<0 ? 1.5f : -1.6f,2.88f,
                        miedo ? .032f : .022f, miedo ? Turquesa : Hueso,eco*.47f,.027f);
                }
                break;
            case Gesto.HeridaVaina:
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 nucleo = punto + derecha * ((i-1)*cas*.097f);
                    Arco(nucleo, .128f + t*.085f, 1.25f, -1.1f+i*.27f+t*.52f, 1.96f-i*.17f, .034f, i == 1 ? Polen : Hiedra, alpha, .018f);
                }
                if (!reducido) Motas(punto, pasos > 10 ? 8 : 4, t, .71f, .36f, .37f, Polen, alpha*.86f);
                break;
            case Gesto.Enredadera:
                Enredadera();
                break;
            case Gesto.Brote:
                // Respaldo breve para trampas sin Canvas.
                Rotura(tiempo);
                Raigon(Mathf.Min(tiempo,duracion-tiempo),0);
                break;
        }
        malla.Clear(false);
        if (vertices.Count == 0) return;
        malla.SetVertices(vertices);
        malla.SetColors(colores);
        malla.SetTriangles(indices, 0, true);
    }

    // Tiras continuas con un único borde por sección. Evita los huecos y los
    // cuadrados de los segmentos solapados al doblar una espina o una voluta.
    void Pincel(Vector3 a, Vector3 b, Vector3 na, Vector3 nb, Color luz, float opacidad)
    {
        Quad(a-na,a+na,b+nb,b-nb,ConAlpha(Sombra,opacidad*.86f));
        Quad(a-na*.29f,a+na*.60f,b+nb*.60f,b-nb*.29f,ConAlpha(luz,opacidad));
    }

    // Durante la toma de aire, las hebras van hacia la garganta y dejan libres los ojos.
    void Inspirar(float t)
    {
        float pulso = Rampa(t,0,.42f) * (1-Rampa(t,.93f,1));
        int cantidad = pasos > 10 ? 7 : 4;
        for (int j=0; j<cantidad; ++j)
        {
            float fase = Mathf.Repeat(t*1.7f+j*.38197f,1);
            float opacidad = Mathf.Sin(fase*Mathf.PI)*pulso*(reducido ? .48f:.74f);
            float angulo = Mathf.Lerp(-.81f,1.02f,j/(cantidad-1f));
            Vector3 lateral = arriba*Mathf.Sin(angulo)-derecha*Mathf.Cos(angulo);
            Vector3 previo = punto, normal = Vector3.zero;
            for (int i=0; i<=pasos; i++)
            {
                float u = i/(float)pasos;
                float r = (.06f+1.30f*(1-fase)*(1-fase)+u*.72f);
                Vector3 v = punto + (lateral*r + arriba*(.115f*Mathf.Sin(5*r+7*t+j)*r))*cas;
                Vector3 n = arriba*(cas*(.018f+.025f*t)*Mathf.Sin(u*Mathf.PI));
                if (i>0) Pincel(previo,v,normal,n,j%3==0?Hueso:Turquesa,opacidad);
                previo=v;
                normal=n;
            }
        }
        // Pequeñas bocanadas rotas en la garganta, sin una marca que tape los dientes.
        float aliento = Rampa(t,.34f,.97f);
        for (int j=0; j<3; j++)
        {
            float fase = Mathf.Repeat(3*t+.351f*j,1);
            Vector3 centro = punto + cas*(arriba*(.115f*fase-.08f)+derecha*(j-1)*.037f);
            Arco(centro,.038f,.91f,1.1f+j+fase*2,2.35f,.019f,Turquesa,
                aliento*Mathf.Sin(fase*Mathf.PI)*(reducido ? .24f : .53f),.007f);
        }
    }

    // Frente de presión común a toda la fila. No se añaden rayos por cada personaje.
    void Bramido()
    {
        for (int j=0;j<3;j++)
        {
            float u = Mathf.Clamp01((tiempo-.116f*j)/(.54f+.12f*j));
            if (u<=0 || u>=1) continue;
            float salida = 1-(1-u)*(1-u);
            float intensidad = (1-Rampa(u,.27f,1))*(reducido ? .34f:.63f)*(1-j*.19f);
            // Al entrar en las filas de los héroes, la cresta pierde intensidad.
            intensidad *= Rampa(u,0,.10f)*(1-Rampa(salida,.56f,.90f)*(j==0 ? .97f : .57f));
            float radio = .24f + salida*(5.4f-j*1.37f);
            float alto = .21f + salida*(1.68f-j*.29f);
            Vector3 previo = punto, borde = Vector3.zero;
            int n = pasos*3;
            for(int i=0;i<=n;i++)
            {
                float a = i/(float)n, h = a*2-1;
                float cresta = salida*(Mathf.Sin(a*19+12*u+j)*.034f + Mathf.Sin(38*a-11*u)*.014f);
                Vector3 v = punto + cas*(derecha*(-radio*(1-.31f*h*h)+cresta) +
                    arriba*(alto*h - salida*.78f + .63f*cresta));
                float peso = Mathf.Sin(a*Mathf.PI);
                Vector3 filo = (derecha - arriba*(1.32f*h)) * (cas*peso*(.059f-.033f*u));
                if(i>0)
                {
                    Quad(previo-borde,previo+borde*2.4f,v+filo*2.4f,v-filo,
                        ConAlpha(new Color(.004f,.029f,.028f),intensidad*.78f));
                    Pincel(previo,v,borde,filo,Turquesa,intensidad);
                    if (i%9!=0) Quad(previo-borde*.77f,previo-borde*.46f,v-filo*.46f,v-filo*.77f,ConAlpha(Hueso,intensidad*.57f));
                }
                previo=v;
                borde=filo;
            }
        }
    }

    // El aire arrastra hojas de la copa. Cada hoja gira sobre su nervadura
    // y cae al perder impulso. No se emplean sellos ni figuras de otro hechizo.
    void Hojarasca()
    {
        int cantidad = pasos>10 ? 26 : 16;
        for (int i=0; i<cantidad; i++)
        {
            float semilla = i*2.39996f;
            float azimut = Mathf.Sin(semilla);
            float t = (tiempo-.018f*i)/(.62f+.12f*Mathf.Cos(semilla));
            if (t<=0 || t>=1) continue;
            float avance = t*(2-t);
            float x = avance*(3.43f+.77f*Mathf.Cos(semilla*3));
            float y = x*(.28f*azimut-.099f) - .68f*t*t +
                .18f*Mathf.Sin(t*10+semilla)*avance;
            Vector3 centro = Plano(new Vector2(-.09f-x,y));
            float giro = semilla+t*(5+azimut*4);
            float tam = cas*(.064f+.041f*Mathf.Sin(2*semilla))*Rampa(t,0,.15f);
            Vector3 largo = (derecha*Mathf.Cos(giro)+arriba*Mathf.Sin(giro))*tam;
            Vector3 ancho = (arriba*Mathf.Cos(giro)-derecha*Mathf.Sin(giro))*(tam*Mathf.Cos(11*t+semilla));
            float opacidad = (1-Rampa(t,.52f,1))*(reducido ? .61f : .96f);
            if (i%3==0)
            {
                // Astillas estrechas con la cara partida expuesta.
                Quad(centro-largo,centro+ancho*.16f,centro+largo*1.37f,centro-ancho*.22f,ConAlpha(Seno,opacidad));
                Quad(centro-largo,centro+ancho*.13f,centro+largo,centro,ConAlpha(Marfil,opacidad));
                continue;
            }
            Vector3 raiz = centro-largo*.75f;
            Vector3 pico = centro+largo;
            Color calido = i%3==1 ? new Color(.48f,.112f,.021f) : new Color(.65f,.34f,.056f);
            for (int lado=-1;lado<=1;lado+=2)
            {
                Vector3 ala = ancho*lado;
                Vector3 lobulo = centro+.30f*largo+.57f*ala;
                Vector3 corte = centro+.32f*ala;
                Vector3 baseHoja = centro-.44f*largo+.36f*ala;
                Quad(raiz,baseHoja,corte,centro,ConAlpha(Negro,opacidad));
                Quad(centro,corte,lobulo,pico,ConAlpha(Negro,opacidad));
                Color32 cara = ConAlpha(lado==1 ? calido : calido*.39f,opacidad);
                Quad(raiz,baseHoja-.11f*ala,corte-.09f*ala,centro,cara);
                Quad(centro,corte-.09f*ala,lobulo-.16f*ala,pico,cara);
            }
            Quad(centro-largo,centro+.055f*ancho,pico,centro-.04f*ancho,ConAlpha(Marfil,opacidad));
        }
    }

    // El primer frente se desprende. El resto del aire sigue naciendo en la boca
    // mientras se sostiene la voz, sin repetir el impacto sobre las víctimas.
    void Exhalar()
    {
        float fuerza = Rampa(tiempo, 0, .09f) * (1 - Rampa(tiempo, 1.49f, 2.31f));
        var camara = BattleVisualJuiceRuntime.Instance;
        if (camara)
        {
            float volumen = fuerza * (1 - .45f * Rampa(tiempo, .42f, 1.76f));
            float x = Mathf.Sin(Ta*8.4f*tiempo) + .28f*Mathf.Sin(Ta*12.1f*tiempo);
            float y = .54f*Mathf.Sin(Ta*10.3f*tiempo);
            camara.VibracionDeCuadro(punto, new Vector2(x,y) * (1.52f*volumen));
        }
        int cantidad = pasos > 10 ? 7 : 4;
        for (int j=0; j<cantidad; ++j)
        {
            float fase = j * 2.4f;
            float viaje = Mathf.Repeat(tiempo * 1.28f + .382f*j, 1);
            float borde = Mathf.Sin(viaje*Mathf.PI);
            float alpha = fuerza * Rampa(tiempo,.18f,.61f) * borde * (reducido ? .42f : .76f);
            if (alpha < .002f) continue;
            float largo = (.23f + 3.26f*viaje) * (.85f + .14f*Mathf.Cos(fase));
            float inicio = .05f + largo*viaje*viaje;
            float pendiente = -.16f + .32f*Mathf.Sin(fase);
            Vector3 ultimo = punto, normal = Vector3.zero;
            for (int i=0; i<=pasos; ++i)
            {
                float u = i/(float)pasos;
                float d = Mathf.Lerp(inicio,largo,u);
                float altura = d*(pendiente + .055f*Mathf.Sin(4*d-12*tiempo+fase));
                Vector3 v = Plano(new Vector2(-d,altura));
                Vector3 n = (arriba+derecha*pendiente)*(cas*(.018f+.045f*borde)*Mathf.Sin(Mathf.PI*u));
                if (i>0) Pincel(ultimo,v,normal,n,j%3==0 ? Hueso : Turquesa,alpha);
                ultimo=v;
                normal=n;
            }
        }
    }

    void Vendaval()
    {
        // Las franjas se desgarran desde la garganta, primero estrechas y luego
        // abiertas en abanico. Las de atrás se extinguen antes de tapar al grupo.
        for (int j=0;j<(pasos>10 ? 9 : 6);j++)
        {
            float t = (tiempo-j*.043f)/.68f;
            if (t<=0 || t>=1) continue;
            float semilla = j*2.40f;
            float pendiente = .31f*Mathf.Sin(semilla)-.15f;
            float fuerza = Mathf.Sin(Mathf.PI*t);
            float frente = (.08f+4.43f*t*(2-t))*(.90f+.086f*Mathf.Cos(semilla));
            float cola = .035f+frente*t*t;
            float grosor = (.039f+.117f*fuerza)*(1-.048f*j);
            float alpha = (reducido ? .40f : .68f)*Rampa(t,0,.12f)*(1-Rampa(t,.38f,.94f));
            Vector3 previo = default, normal = default;
            int n = pasos*2;
            for (int i=0;i<=n;i++)
            {
                float u=i/(float)n;
                float x=Mathf.Lerp(cola,frente,u);
                float y=x*(pendiente+.051f*Mathf.Sin(3.2f*x-10*t+semilla)+.018f*Mathf.Sin(6*x-13*t));
                Vector3 v = Plano(new Vector2(-x,y));
                float peso = Mathf.Sin(u*Mathf.PI)*(.24f+u)*(1+.23f*Mathf.Sin(33*u+semilla));
                Vector3 filo = (arriba+derecha*pendiente)*(cas*grosor*peso);
                if (i>0)
                {
                    float a=alpha*(1-Rampa(x,3.22f,4.41f));
                    Quad(previo-normal*1.67f,previo+normal*1.48f,v+filo*1.48f,v-filo*1.67f,
                        ConAlpha(new Color(.001f,.013f,.014f),a*.66f));
                    Quad(previo-normal,previo+normal,v+filo,v-filo,ConAlpha(Sombra,a));
                    Quad(previo+normal*.21f,previo+normal*.89f,v+filo*.89f,v+filo*.21f,
                        ConAlpha(Turquesa,a*(j%2==0 ? .56f : .31f)));
                    if (j%3==0 || u>.64f)
                        Quad(previo+normal*.72f,previo+normal*.91f,v+filo*.91f,v+filo*.72f,
                            ConAlpha(Hueso,a*.83f));
                }
                previo=v;
                normal=filo;
            }
        }
    }

    void Arco(Vector3 centro,float radio,float elipse,float start,float tramo,float ancho,Color pigmento,float alpha,float ondula)
    {
        Vector3 a=centro, na=Vector3.zero;
        int n=pasos+6;
        for (int i=0;i<=n;++i)
        {
            float u=i/(float)n, angulo=start+tramo*u;
            float r=radio+ondula*Mathf.Sin(angulo*3.1f);
            float x=Mathf.Cos(angulo), y=Mathf.Sin(angulo);
            Vector3 b=centro+(derecha*x+arriba*(y*elipse))*(r*cas);
            float perfil=Mathf.Sin(Mathf.PI*u)*(.48f+.45f*u);
            Vector3 nb=(derecha*(x*elipse)+arriba*y).normalized*(cas*ancho*perfil);
            if (i>0) Pincel(a,b,na,nb,pigmento,alpha);
            a=b;
            na=nb;
        }
    }

    // Cada trampa conserva su Canvas para la ayuda. Las coincidentes comparten una sola zarza.
    float faseRaiz, demora, mordida = -1;
    bool sujeta;
    int trampas;
    internal static LamentosRitual2D Plantar(Casilla casilla, Canvas lienzo)
    {
        if (!casilla || !lienzo) return null;
        var imagen = lienzo.GetComponentInChildren<UnityEngine.UI.Image>();
        if (!imagen) return null;
        var anterior = casilla.GetComponentInChildren<LamentosRitual2D>();
        if (anterior && anterior.gesto == Gesto.Enredadera && anterior.trampas > 0)
        {
            imagen.canvasRenderer.SetAlpha(0);
            anterior.trampas++;
            anterior.Atrapar(false);
            return anterior;
        }
        var raiz = Crear(Gesto.Enredadera, null, casilla.transform.position + Vector3.up * .022f,
            float.PositiveInfinity, null);
        if (!raiz) return null;
        raiz.transform.SetParent(casilla.transform, true);
        raiz.trampas = 1;
        raiz.forma = (casilla.posX+casilla.posY*2)%3;
        raiz.visor.sortingLayerID = lienzo.sortingLayerID;
        raiz.visor.sortingOrder = lienzo.sortingOrder;
        raiz.faseRaiz = casilla.posX * 2.31f + casilla.posY * 3.67f;
        raiz.demora = (3 - casilla.posX) * .043f;
        imagen.canvasRenderer.SetAlpha(0);
        return raiz;
    }

    internal void RetirarTrampa()
    {
        if (--trampas == 0) Destroy(gameObject);
    }

    internal void Atrapar(bool inmoviliza)
    {
        mordida = tiempo;
        sujeta = inmoviliza;
    }

    // Los cortes se expresan en el plano de la cámara, en unidades de casilla.
    // Cada bifurcación nace en un punto del nervio principal, incluso al morder.
    static readonly Color32 Negro = new Color32(0, 0, 0, 255);
    static readonly Color32 Seno = new Color32(7, 4, 3, 255);
    static readonly Color32 Pardo = new Color32(22, 14, 9, 255);
    static readonly Color32 Albura = new Color32(40, 26, 15, 255);
    static readonly Color32 Marfil = new Color32(92, 66, 41, 255);

    Vector3 Plano(Vector2 p) => punto + (derecha*p.x + arriba*p.y)*cas;

    struct Nervio
    {
        readonly Vector2 pie, a, b, fin;
        public Nervio(Vector2 pie, Vector2 a, Vector2 b, Vector2 fin)
        {
            this.pie = pie;
            this.a = a;
            this.b = b;
            this.fin = fin;
        }

        public Vector2 En(float t)
        {
            float s = 1f-t;
            return pie*(s*s*s) + a*(3*s*s*t) + b*(3*s*t*t) + fin*(t*t*t);
        }
    }

    // Cuatro planos de tinta. La luz se interrumpe en los nudos y la veta gira
    // de un lado a otro de la cresta. La punta crece siguiendo el recorrido.
    void Tallar(Nervio rama, float radio, float avance, float fase, bool gruesa = false)
    {
        if (avance <= 0) return;
        int n = gruesa ? pasos+2 : pasos/2+1;
        Vector3 previo = default, borde = default;
        float vetaAnterior = 0;
        for (int i=0; i<=n; i++)
        {
            float u = i/(float)n;
            float t = u*avance;
            Vector2 centro = rama.En(t);
            Vector2 eje = (rama.En(t+.006f)-rama.En(t-.006f)).normalized;
            Vector2 normal = new Vector2(-eje.y,eje.x);
            float relieve = Mathf.Sin(19*t+fase);
            float ancho = radio*avance*(1-u*u)*(.94f + .14f*relieve + .07f*Mathf.Sin(37*t+fase));
            Vector3 v = Plano(centro+normal*(.085f*relieve*ancho));
            Vector3 filo = (derecha*normal.x+arriba*normal.y)*(cas*ancho);
            float veta = .29f+.29f*Mathf.Sin(9*t+fase);
            if (i>0)
            {
                Quad(previo-borde,previo+borde,v+filo,v-filo,Negro);
                Quad(previo-borde*.73f,previo+borde*.79f,v+filo*.79f,v-filo*.73f,Seno);
                Quad(previo+borde*(vetaAnterior-.25f),previo+borde*.75f,v+filo*.75f,v+filo*(veta-.25f),Pardo);
                Quad(previo+borde*vetaAnterior,previo+borde*.63f,v+filo*.63f,v+filo*veta,Albura);
                if (relieve>-.54f || u>.7f)
                    Quad(previo+borde*.44f,previo+borde*.68f,v+filo*.61f,v+filo*.54f,Marfil);
                if (gruesa)
                {
                    float surco = .24f*Mathf.Sin(10*t+fase);
                    float cola = .24f*Mathf.Sin(10*(t-avance/n)+fase);
                    Quad(previo+borde*(cola-.19f),previo+borde*(cola+.033f),
                        v+filo*(surco+.033f),v+filo*(surco-.19f),Seno);
                    Quad(previo-borde*.64f,previo-borde*.34f,v-filo*.22f,v-filo*.62f,Pardo);
                    Quad(previo-borde*.36f,previo-borde*.17f,v-filo*.23f,v-filo*.39f,Negro);
                    if (relieve<0)
                        Quad(previo+borde*.42f,previo+borde*.74f,v+filo*.28f,v+filo*.28f,Seno);
                }
            }
            previo = v;
            borde = filo;
            vetaAnterior = veta;
        }
    }

    int forma;

    void Raigon(float edad, float cierre)
    {
        float giro = Mathf.Sin(faseRaiz);
        float lado = giro<0 ? -1f : 1f;
        float aire = Mathf.Sin(2.9f*tiempo+faseRaiz);
        // Las hileras alternan una raíz rasante, un arpón alto y un nudo de costado.
        bool baja = forma==0, alta = forma==1;
        float alto = (baja ? .286f : alta ? .49f : .375f)+.028f*Mathf.Cos(faseRaiz*2.3f);
        float empuje = Rampa(edad,.04f,.19f)*(1-Rampa(edad,.19f,.42f));
        float salir = Rampa(edad,0,.26f);
        float h = alto+.058f*empuje+.088f*cierre+.032f*aire;
        float flexion = lado*(.035f*aire+.109f*cierre);
        float pulso = .026f*Mathf.Sin(tiempo*3.7f+faseRaiz);
        Vector2 pie = new Vector2(-lado*(alta ? .128f : .235f),-.005f);
        var eje = new Nervio(pie, new Vector2(lado*(alta ? -.24f : -.035f),baja ? .10f : .235f),
            new Vector2(lado*(baja ? .31f : alta ? .13f : .27f),baja ? .025f : .12f),
            new Vector2(lado*(alta ? .026f : baja ? .395f : .23f)-flexion,h));
        float raizA = baja ? .41f : alta ? .62f : .51f;
        float raizB = baja ? .18f : alta ? .31f : .265f;
        Vector2 nudo = eje.En(raizA);
        Vector2 axila = eje.En(raizB);
        Vector2 corona = eje.En(alta ? .68f : .78f);
        var horquilla = new Nervio(nudo,nudo+new Vector2(-lado*.086f,.052f),
            new Vector2(lado*(alta ? -.11f : .091f),h*.74f),
            new Vector2(lado*(alta ? -.23f : baja ? .02f : -.095f)-flexion*.63f,h*(alta ? .77f : baja ? 1.08f : .91f)+pulso));
        var retroceso = new Nervio(axila, new Vector2(-lado*(baja ? .29f : .21f),.09f),
            new Vector2(-lado*(alta ? .216f : .17f),alta ? .108f : .18f),
            new Vector2(-lado*(alta ? .35f : baja ? .204f : .413f)+flexion,(alta ? .17f : baja ? .20f : .312f)-pulso));
        var espuela = new Nervio(corona,corona+new Vector2(lado*.074f,.015f),
            new Vector2(lado*(alta ? .19f : .30f),h*.57f),
            new Vector2(lado*(alta ? .238f : .404f)-flexion*.35f,h*(alta ? .84f : .62f)+pulso));
        var diente = new Nervio(retroceso.En(.46f),new Vector2(-lado*.24f,.185f),
            new Vector2(-lado*.32f,.211f),new Vector2(-lado*.244f+flexion*.51f,.382f+.029f*aire));
        if (forma==2) Tallar(diente,.041f,Rampa(edad,.19f,.385f),2.6f);
        Tallar(retroceso,alta ? .047f : .065f,Rampa(edad,.085f,.27f),4.1f);
        if (!baja) Tallar(espuela,.039f,Rampa(edad,.18f,.393f),3.3f);
        Tallar(eje,baja ? .072f : .094f,salir,faseRaiz,true);
        Tallar(horquilla,alta ? .051f : .042f,Rampa(edad,alta ? .16f : .12f,baja ? .28f : .35f),5.1f);
        Vector2 talon = new Vector2(lado*.32f,-.013f);
        var contrafuerte = new Nervio(talon,new Vector2(lado*.15f,.018f),
            new Vector2(lado*.20f,alta ? .29f : .115f),eje.En(alta ? .58f : .73f));
        Tallar(contrafuerte,.053f,Rampa(edad,.04f,.25f),1.15f);
        // Astilla de corteza en espiral sobre el muñón, con una punta desgajada.
        Vector2 baseVeta = eje.En(.19f);
        var tira = new Nervio(baseVeta,baseVeta+new Vector2(.11f*lado,-.104f),
            eje.En(.53f)+new Vector2(-.061f*lado,.113f),eje.En(.82f)+new Vector2(.043f*lado,pulso));
        Tallar(tira,.032f,Rampa(edad,.08f,.32f),2.71f);
        // Raíces rasantes a ambos lados del surco.
        for (int j=-1; j<=1; j+=2)
        {
            var rasante = new Nervio(new Vector2(.052f*j,.032f),new Vector2(.17f*j,.079f+.035f*giro*j),
                new Vector2(.24f*j,-.067f), new Vector2(j*(.406f+.028f*giro),.034f*j));
            Tallar(rasante,.038f,Rampa(edad,0,.19f),j*1.3f);
        }
    }

    void Rotura(float edad)
    {
        float radio = .092f+.31f*Rampa(edad,-.02f,.13f);
        Vector3 a = Plano(new Vector2(-radio,0));
        Vector3 borde = Vector3.zero;
        for (int j=0;j<7;j++)
        {
            float u = (j+1)*(2f/7)-1;
            float altura = (.048f+.018f*Mathf.Sin(j*2.31f+faseRaiz))*(1-u*u);
            Vector3 b = Plano(new Vector2(u*radio,.015f*Mathf.Sin(faseRaiz+j)-.015f));
            Vector3 y = arriba*cas*altura;
            Quad(a-borde,a+borde,b+y,b-y,ConAlpha(Negro,j==0 || j==6 ? .55f : .87f));
            a=b;
            borde=y;
            if (reducido || edad<=0 || edad>.50f) continue;
            float t = Mathf.Clamp01(edad/(.29f+.028f*j));
            float x = (.51f*t+.17f)*u;
            float alto = t*(1-t)*(.81f+.55f*Mathf.Sin(j*4.6f+faseRaiz));
            Vector3 terron = Plano(new Vector2(x,alto));
            Vector3 filo = derecha*(cas*(.019f+.012f*(j%3))*(1-t));
            Vector3 normal = arriba*(cas*.044f*(1-t));
            Quad(terron-filo,terron+normal,terron+filo,terron-normal*.74f,Negro);
            Quad(terron-filo*.8f,terron+normal*.92f,terron+filo*.7f,terron,Albura);
        }
    }

    void Enredadera()
    {
        float edad = tiempo-demora;
        float golpe = tiempo-mordida;
        float cierre = Rampa(golpe,0,.115f)*(1-Rampa(golpe,sujeta ? .36f : .13f,sujeta ? .74f : .40f));
        Rotura(edad);
        if (edad>0) Raigon(edad,cierre);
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
