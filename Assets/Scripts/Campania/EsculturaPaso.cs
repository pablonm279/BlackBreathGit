using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Piezas de escenario en metros. Una sola malla por conjunto, sin primitivas ni colliders.
internal sealed partial class EsculturaPaso
{
    readonly List<Vector3> puntos = new List<Vector3>();
    readonly List<Color32> colores = new List<Color32>();
    readonly List<Vector4> datos = new List<Vector4>();
    readonly List<int> indices = new List<int>();
    readonly System.Random azar;
    Vector3 origen;
    Quaternion giro = Quaternion.identity;
    float escala = 1;

    public EsculturaPaso(int semilla) => azar = new System.Random(semilla);
    float R(float a, float b) => Lerp(a,b,(float)azar.NextDouble());
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static readonly Vector3 Y = Vector3.up, X = Vector3.right, Z = Vector3.forward;
    const int pino = 0x503830, sombra = 0x251e21, cuero = 0x714734, nieve = 0xa8b8d0,
        pizarra = 0x48505e, hueso = 0xdac399, tira = 0x897456;
    const int tela = 1, hielo = 3, ladera = 4, brasa = 5, pellejo = 6, ventisquero = 7;

    void Situar(Vector3 baseLocal, float grados = 0, float tam = 1)
    {
        origen = baseLocal;
        giro = Quaternion.Euler(0,grados,0);
        escala = tam;
    }

    public Mesh Malla(string nombre)
    {
        var m = new Mesh { name = nombre, hideFlags = HideFlags.DontSave };
        if (puntos.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(puntos);
        m.SetColors(colores);
        m.SetUVs(0,datos);
        m.SetTriangles(indices,0);
        var caja = m.bounds;
        caja.Expand(.55f);
        m.bounds = caja;
        return m;
    }

    int Punto(Vector3 v, int color, int tipo = 0, float peso = 0)
    {
        puntos.Add(origen + giro * (v * escala));
        colores.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
        datos.Add(new Vector4(tipo,peso*escala,1,0));
        return puntos.Count-1;
    }

    void Cara(int a,int b,int c)
    {
        indices.Add(a); indices.Add(b); indices.Add(c);
    }

    void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,int tipo=0,float inicio=0,float fin=0)
    {
        int i = Punto(a,color,tipo,inicio);
        Punto(b,color,tipo,inicio); Punto(c,color,tipo,fin); Punto(d,color,tipo,fin);
        Cara(i,i+1,i+2); Cara(i,i+2,i+3);
    }

    void Vara(Vector3 a,Vector3 b,float r,float s,int color,int lados=6,int tipo=0)
    {
        var eje = (b-a).normalized;
        var u = Vector3.Cross(eje,Abs(eje.y)>.92f ? Z : Y).normalized;
        var v = Vector3.Cross(eje,u);
        int n = puntos.Count;
        for (int i=0;i<lados;i++)
        {
            float t = 2*PI*i/lados;
            var d = Cos(t)*u + Sin(t)*v;
            Punto(a+r*d,color,tipo);
            Punto(b+s*d,color,tipo);
            int j = n+2*i, k=n+2*((i+1)%lados);
            Cara(j,k,k+1); Cara(j,k+1,j+1);
            if (i>0 && i<lados-1) { Cara(n,j,k); Cara(n+1,k+1,j+1); }
        }
    }

    // Dos coronas desfasadas evitan la silueta esférica en lajas, ventisqueros y huesos.
    void Bloque(Vector3 p, Vector3 radio, int color, float sesgo=0, int tipo=0, int lados=7)
    {
        int baseInf=Punto(p-Y*radio.y,color,tipo), cima=Punto(p+Y*radio.y+X*sesgo,color,tipo);
        for(int i=0;i<lados;i++)
        {
            float t=(i+R(-.12f,.12f))*2*PI/lados;
            var d=V(Cos(t)*radio.x,0,Sin(t)*radio.z);
            Punto(p+d*R(.8f,1.08f)-Y*radio.y*R(.18f,.6f),color,tipo);
            Punto(p+d*R(.62f,.98f)+Y*radio.y*R(.27f,.78f)+X*sesgo*.68f,color,tipo);
            int j=cima+1+2*i,k=cima+1+2*((i+1)%lados);
            Cara(baseInf,k,j); Cara(j,k,j+1); Cara(j+1,k,k+1); Cara(j+1,k+1,cima);
        }
    }

    void Cinta(Vector3 p,float largo,float ancho,float caida)
    {
        Vector3 Borde(float t) => p+V(-largo*t,-caida*t+ancho*Sin(8*t)*.5f,ancho*Sin(t*10+1));
        for(int i=0;i<10;i++)
        {
            float a=i*.1f,b=a+.1f;
            Panel(Borde(a),Borde(a)-Y*ancho*(1-a*.65f),Borde(b)-Y*ancho*(1-b*.65f),
                Borde(b),tira,tela,a*largo,b*largo);
        }
    }

    public void Efigie(Vector3 pie, float tam, float angulo, bool piedra)
    {
        Situar(pie,angulo,tam);
        for(int i=0;i<7;i++)
        {
            var p=V(R(-.19f,.19f),0,R(-.1f,.1f));
            Bloque(p,V(.084f,.072f,.075f),pizarra);
            if(i%2==0) Bloque(p+Y*.052f,V(.062f,.024f,.052f),nieve);
        }
        if(piedra)
        {
            Bloque(V(.02f,.39f,0),V(.143f,.6f,.145f),0x3d4149,.115f);
            Bloque(V(-.12f,.2f,0),V(.095f,.38f,.11f),pizarra,.05f);
            Bloque(V(.116f,.88f,0),V(.085f,.07f,.09f),nieve,.032f);
            Vara(V(.066f,.64f,0),V(.079f,.71f,0),.142f,.135f,0x4b3f32);
            Cinta(V(.012f,.7f,-.102f),.52f,.1f,.21f);
            Cinta(V(0,.65f,-.103f),.37f,.045f,.27f);
            return;
        }
        Vara(-Y*.13f,Y*.91f,.059f,.042f,pino,8);
        Vara(V(-.22f,.81f,0),V(.21f,.78f,0),.024f,.021f,pino);
        for(int j=0;j<3;j++)
        {
            float a=j*2*PI/3;
            var pata=V(.204f*Cos(a),-.075f,.18f*Sin(a));
            Vara(pata,Y*.48f,.027f,.018f,cuero);
            Vara(Vector3.Lerp(pata,Y*.48f,.37f),Vector3.Lerp(pata,Y*.48f,.41f),.029f,.029f,0xb5946a);
        }
        for(int j=0;j<9;j++)
        {
            float h=.39f+j/3*.15f+j%3*.013f;
            Vara(Y*h,Y*(h+.009f),.06f,.06f,0xa4865f,9);
            if(j<5) Vara(V((j-2)*.023f,.67f,-.048f),V((j-2)*.027f,R(.54f,.6f),-.069f),.011f,.002f,hueso);
        }
        Cinta(V(0,.821f,-.06f),.61f,.083f,.172f);
        Cinta(V(-.028f,.8f,-.061f),.53f,.061f,.34f);
        Bloque(V(0,.88f,-.08f),V(.072f,.085f,.062f),hueso);
        Vara(V(0,.882f,-.113f),V(0,.766f,-.151f),.044f,.014f,0xead8b3);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Bloque(V(lado*.036f,.867f,-.135f),V(.018f,.022f,.013f),0x211b18);
            Vara(V(lado*.009f,.802f,-.155f),V(lado*.006f,.768f,-.165f),.007f,.002f,sombra);
            Vector3 Cuerno(float t) => V(lado*(.139f+.102f*Cos(2.89f-5.22f*t)),
                .891f+.077f*Sin(2.89f-5.22f*t),-.068f-.122f*t*t);
            for(int i=0;i<15;i++)
            {
                float t=i/15f;
                Vara(Cuerno(t),Cuerno(t+1/15f),.044f*(1-t),.04f*(1-t),i%3==0 ? 0x82664e : 0xa2896d);
            }
        }
    }

    // Emisores en coordenadas de la ladera. Un respiradero sólo existe sobre una entrada tibia.
    internal readonly List<Vector4> respiraderos = new List<Vector4>();
    internal readonly List<Vector4> fogatas = new List<Vector4>();

    static float RadioCarpa(int estilo) => estilo==3 ? 1.09f : estilo==1 ? .92f : .81f;

    public void Carpa(Vector3 pie, float tam, float angulo, int estilo, bool habitada=false)
    {
        Situar(pie,angulo,tam);
        bool mayor=estilo==3;
        float alto=mayor ? 1.93f : estilo==1 ? 1.18f : R(1.37f,1.59f);
        float radio=RadioCarpa(estilo);
        float boca=mayor ? .22f : .145f;
        float alero=alto*(estilo==1 ? .39f : estilo==0 ? .135f : .265f);
        // Ocho pieles cosidas. La luz cae sobre el pliegue junto a cada vara y
        // el peso de la piel hunde la parte central entre dos ataduras.
        const int lados=32;
        int piel=estilo==0 ? 0x746552 : estilo==1 ? 0x83755e : estilo==2 ? 0x615548 : 0x524c43;
        int costado=estilo==1 ? 0x524b40 : 0x413b34;
        Vector3 Direccion(int i) => V(Sin(i*2*PI/lados),0,-Cos(i*2*PI/lados));
        Vector3 Lona(int i,float t,float extra=0)
        {
            float seno=Sin(PI*t), centro=Sin((i%4)*PI*.25f);
            float caida=centro*(.085f+.032f*Sin(i*.7854f))*(1-t);
            float vuelo=Lerp(radio,boca,t)-.096f*seno-centro*(.067f+.026f*seno)*(1-t);
            return Y*(Lerp(alero,alto,t)-caida)+Direccion(i)*(vuelo+extra)+X*(.062f*seno);
        }
        // Coordenadas continuas sobre el cuero para orientar el pelo, las puntadas y el pigmento.
        void VerticePiel(int i,float t,int tono)
        {
            int k=Punto(Lona(i,t),tono,pellejo);
            datos[k]=new Vector4(pellejo,i*.25f,estilo,t);
        }
        for(int i=0;i<lados;i++)
        {
            var d=Direccion(i);
            var bajo=Lona(i,0);
            var vecino=Lona(i+1,0);
            var otro=Direccion(i+1);
            int paño=i/4;
            int panel=(paño+estilo)%5==1 ? 0x685b4a : (paño+estilo)%4==2 ? 0x574d42 : piel;
            Panel(d*(radio-.047f)-Y*.59f,otro*(radio-.047f)-Y*.59f,vecino,bajo,costado);
            int inicio=puntos.Count;
            for(int j=0;j<=5;j++)
            {
                VerticePiel(i,j*.2f,panel);
                VerticePiel(i+1,j*.2f,panel);
                if(j==0) continue;
                int b=inicio+j*2;
                Cara(b-2,b-1,b); Cara(b,b-1,b+1);
            }
            // Faldón de pelo que cae por delante de la pared. El dobladillo se rompe en mechones.
            float largo=Min(.22f,alero*.57f);
            Vector3 Borde(int k) => Lona(k,0,.019f)-Y*largo*(.71f+.24f*Sin(k*1.37445f));
            var a=Borde(i);
            var fin=Borde(i+1);
            Panel(bajo+d*.013f,vecino+otro*.013f,fin,a,0x615647);
            var mechon=(a+fin)*.5f-Y*R(.028f,.105f)+d*.016f;
            Panel(a,fin,mechon+otro*.029f,mechon,0x50483c);
            if(i%4!=0) continue;
            var baseVara=bajo+d*.04f-Y*.081f;
            var codo=Lona(i,.4f,.015f);
            Vara(baseVara,codo,.027f,.019f,0x483a2d);
            Vara(codo,Y*alto+d*boca,.019f,.015f,0x332c24);
            Vara(Vector3.Lerp(baseVara,codo,.16f),Vector3.Lerp(baseVara,codo,.25f),.032f,.031f,0x9c8966);
            if(i%8==4)
            {
                var estaca=d*(radio+.23f);
                Vara(estaca-Y*.38f,estaca+Y*.25f,.034f,.021f,pino);
                Vara(estaca+Y*.17f,codo,.011f,.013f,0x9b8061,4);
                Vara(estaca+Y*.14f,estaca+Y*.19f,.03f,.03f,0xaf9b77);
            }
        }
        // Haces de postes que sobresalen del respiradero, atados con cuero crudo.
        var cima=Y*alto;
        for(int i=0;i<5;i++)
        {
            var d=Direccion(6*i);
            Vara(cima-d*boca-Y*.08f,cima+d*R(.14f,.28f)+Y*R(.21f,.52f),.036f,.009f,pino);
        }
        Vara(cima-Y*.087f,cima+Y*.025f,boca+.073f,boca+.024f,0x28251f,10);
        Vara(cima-Y*.041f,cima-Y*.018f,boca+.071f,boca+.056f,0x987a5c,10);
        if(estilo!=1) Cinta(cima+Y*.14f,.68f,.081f,.16f);
        if(mayor)
        {
            Cinta(cima+Y*.07f,.92f,.056f,.34f);
            for(int lado=-1;lado<=1;lado+=2)
            {
                var baseAsta=cima+V(lado*.17f,-.28f,-.23f);
                var nudo=baseAsta+V(lado*.32f,.36f,0);
                var curva=nudo+V(lado*.15f,.25f,.02f);
                Vara(baseAsta,nudo,.107f,.088f,0x413831);
                Vara(nudo,curva,.09f,.056f,0xa99472);
                Vara(curva,curva+V(lado*.04f,.34f,-.04f),.057f,.004f,hueso);
                Vara(nudo,nudo+V(lado*.27f,.18f,.06f),.052f,.004f,hueso);
                Cinta(nudo,.39f,.087f,.29f);
            }
        }

        var umbral=-Z*(radio+.035f);
        var dintel=umbral+Y*Max(.67f,alero+.31f)+Z*.06f;
        Panel(umbral-X*.29f-Y*.21f,umbral+X*.29f-Y*.21f,dintel+X*.13f,dintel-X*.13f,0x151515);
        if(habitada)
        {
            // Luz tras la juntura de los faldones, sin una puerta emisiva completa.
            var p=umbral-Z*.046f;
            Panel(p-X*.079f,p+X*.092f,p+Y*.46f+X*.015f,p+Y*.43f-X*.024f,0xa65121,brasa);
            var salida=pie+Y*alto*tam;
            respiraderos.Add(new Vector4(salida.x,salida.y,salida.z,tam));
        }
        for(int signo=-1;signo<=1;signo+=2)
        {
            var lado=X*signo;
            var a=umbral+lado*.32f-Z*.046f;
            var b=dintel-lado*.027f-Z*.074f;
            Panel(a-Y*.15f,umbral+lado*.117f-Z*.058f,b,dintel+lado*.115f-Z*.059f,signo<0 ? 0x7c6952 : 0x554a3c);
            // La solapa vuelve hasta el lomo de la carpa y queda sujeta al poste.
            var union=Lona(signo<0 ? lados-2 : 2,.4f,.01f);
            Panel(a-Y*.15f,dintel+lado*.115f-Z*.059f,union,Lona(signo<0 ? lados-3 : 3,0,.009f),piel);
            Vara(a-Y*.36f,b+Y*.15f-lado*.056f,.043f,.026f,0x473d30);
            Vara(Vector3.Lerp(a,b,.82f),Vector3.Lerp(a,b,.89f),.036f,.033f,0xb19974);
            if(estilo==1 || estilo==0) continue;
            // Defensas curvas a los lados de la entrada.
            var raiz=umbral+lado*.42f-Z*.056f;
            var codo=raiz+lado*.048f+Y*.54f-Z*.09f;
            var punta=codo+lado*.157f+Y*(mayor ? .58f : .32f);
            Vara(raiz-Y*.27f,codo,.071f,.052f,sombra);
            Vara(codo,punta,.065f,.038f,hueso);
            Vara(codo-Y*.075f,codo+Y*.036f,.071f,.068f,0x806c51);
            Vara(codo+Y*.047f,codo+Y*.074f,.07f,.066f,0x4d4033);
            Vara(punta,punta+lado*.21f+Y*.19f+Z*.07f,.042f,.003f,hueso);
            Cinta(codo+Y*.062f,.32f,.054f,.24f);
        }
        if(estilo==1 || mayor)
        {
            Vector3 Tiento(int j) => dintel+X*(j*.072f)-Z*.093f-Y*(j*j*.012f);
            for(int j=-3;j<=3;j++)
            {
                var p=Tiento(j);
                if(j<3) Vara(p,Tiento(j+1),.018f,.018f,0x554832,4);
                Vara(p,p-Y*R(.076f,.16f),.021f,.003f,hueso,5);
            }
        }
        if(mayor || estilo==2)
        {
            var p=dintel+Y*.065f-Z*.134f;
            Bloque(p,V(.122f,.103f,.085f),hueso);
            Vara(p,p-Y*.173f-Z*.038f,.093f,.023f,hueso);
            for(int i=-1;i<=1;i+=2)
            {
                Bloque(p+V(i*.058f,-.012f,-.074f),V(.029f,.035f,.022f),sombra);
                Vara(p+X*i*.07f,p+V(i*.25f,.19f,0),.05f,.006f,hueso);
            }
        }
        // La nieve se recoge detrás de las estacas a sotavento.
        for(int i=18;i<lados-2;i+=3)
        {
            var d=Direccion(i);
            float profundidad=.073f+.03f*Sin(i*3.3f);
            Bloque(d*(radio-.04f)-Y*profundidad,V(.29f,.148f,.28f),nieve,.048f,ventisquero,6);
        }
    }

    void Hoguera(Vector3 pie,float tam)
    {
        fogatas.Add(new Vector4(pie.x,pie.y,pie.z,tam));
        Situar(pie,0,tam);
        Bloque(-Y*.08f,V(.49f,.17f,.43f),sombra);
        for(int i=0;i<9;i++)
        {
            var p=V(Cos(i*.7f),0,Sin(i*.7f));
            Bloque(p*.46f,V(.11f,.11f,.118f),pizarra);
            Vara(p*.4f,Y*.24f-p*.17f,.054f,.034f,pino);
        }
    }

    public void Aldea()
    {
        // El caserío ocupa el collado entre dos crestas. Los extremos se
        // hunden en el fondo del valle fuera del perímetro de las tiendas.
        Vector3 Suelo(float x,float z)
        {
            float r=Sqrt(x*x*.0121f+z*z*.046f);
            float borde=SmoothStep(0,1,(r-.89f)*1.83f);
            float ruido=PerlinNoise(14+x*.22f,7+z*.26f)-.5f;
            float cresta=x*.39f-z+1.6f+ruido*2.4f;
            float oeste=x*.52f+z+2.4f;
            float dorsal=Exp(-cresta*cresta*.052f)*3.65f+Exp(-oeste*oeste*.104f)*2.78f;
            float altura=.29f*z-.091f*x+.19f*Sin(x*1.02f+z*.55f)+ruido*.32f;
            altura+=borde*(dorsal+ruido*2.66f-1.13f)-Max(0,r-1.2f)*3.9f;
            altura+=SmoothStep(0,1,(Abs(x)-13)*.11f)*(2.7f+ruido*4.6f);
            altura-=Max(0,Abs(x)-21)*.74f+Max(0,Abs(x)-34)*2.15f+Max(0,z-9)*2.84f+Max(0,-z-9)*1.86f;
            return V(x,altura,z);
        }
        const int columnas=112, filas=60;
        for(int j=0;j<=filas;j++)
        for(int i=0;i<=columnas;i++)
        {
            float x=(i-columnas/2)*.55f+R(-.12f,.12f),z=(j-filas/2)*.5f+R(-.11f,.11f);
            x+=Sign(x)*Max(0,Abs(x)-14)*.81f;
            var p=Suelo(x,z);
            float exterior=SmoothStep(0,1,(Abs(x)+Abs(z)*1.67f-9)*.18f);
            int k=Punto(p+Y*R(-1,1)*(.041f+exterior*.155f),nieve,ventisquero);
            if(i==0 || j==0) continue;
            Cara(k,k-1,k-columnas-1); Cara(k-1,k-columnas-2,k-columnas-1);
        }
        int suelo=puntos.Count;
        // Estratos inclinados que asoman por encima de la nieve a ambos lados.
        void Afloramiento(float x,float z,float tam,float alto)
        {
            var pie=Suelo(x,z);
            for(int i=0;i<21;i++)
            {
                float t=i/20f;
                float h=alto*(.68f+.28f*Sin(t*PI)+R(-.09f,.09f));
                var p=pie+V((t-.5f)*tam*2.3f,-h*(.59f+Abs(t-.5f)*.81f),R(-.42f,.4f)*tam);
                float ancho=tam*R(.23f,.56f);
                Bloque(p,V(ancho,h,tam*.57f),pizarra,tam*.28f,ladera);
                Bloque(p+V(tam*.24f,h*.82f,0),V(ancho*.82f,h*.2f,tam*.5f),pizarra,.12f,ladera);
            }
        }
        Afloramiento(-12.8f,4.1f,2.6f,3.2f);
        Afloramiento(-17.9f,6.6f,2.6f,2.6f);
        Afloramiento(10.8f,5.6f,2.1f,2.7f);
        Afloramiento(15.4f,6.2f,2.7f,2.7f);
        Afloramiento(12.5f,-2.1f,2.5f,1.65f);
        for(int i=0;i<136;i++)
        {
            float x=R(-17,18),z=Abs(x)>8.7f ? R(-6,7) : R(-9,-5.2f);
            float s=R(.14f,1.09f);
            Bloque(Suelo(x,z)-Y*s*.48f,V(s,s*.88f,s*.72f),pizarra,.43f*s,ladera);
        }
        // Los flancos del collado se pierden gradualmente en la bruma del valle.
        for(int i=0;i<puntos.Count;i++)
        {
            var v=datos[i];
            v.y=SmoothStep(0,1,(Abs(puntos[i].x)+Max(0,puntos[i].z-4)*.79f-8)*.055f);
            datos[i]=v;
        }
        // La luz de las fogatas se limita a la nieve, sin iluminar las pieles desde fuera.
        void Sombra(Vector3 pie,float radio,float intensidad)
        {
            for(int i=0;i<suelo;i++)
            {
                float d=(puntos[i]-pie).sqrMagnitude;
                if(d>10*radio*radio) continue;
                var v=datos[i];
                v.z*=1-intensidad*Exp(-d/(radio*radio));
                datos[i]=v;
            }
        }
        void Tienda(float x,float z,float s,int estilo,bool habitada=false)
        {
            var pie=Suelo(x,z);
            // Pequeña explanada bajo cada tienda. La nieve se acumula a sotavento.
            float radio=s*RadioCarpa(estilo);
            for(int i=0;i<suelo;i++)
            {
                var delta=puntos[i]-pie;
                float d=(delta.x*delta.x+delta.z*delta.z)/(radio*radio);
                if(d>=2.56f) continue;
                float ajuste=1-SmoothStep(0,1,(d-.31f)/2.25f);
                float banco=Exp(-8*(d-1)*(d-1))*Clamp01(-delta.x/radio)*.16f;
                puntos[i]+=Y*(banco-delta.y*ajuste*.84f);
            }
            Carpa(pie,s,R(-29,29),estilo,habitada);
            Sombra(pie,radio*1.19f,.97f);
            Sombra(pie-Y*.08f-Z*.44f*radio,radio*.91f,.88f);
            Sombra(pie+V(-.63f,0,-.39f)*s,radio*.96f,.76f);
        }
        // Nieve pisada entre las entradas y los hogares, sin dibujar nuevas rutas de campaña.
        void Huella(float x,float z,float dx,float dz)
        {
            var a=new Vector2(x,z);
            var tramo=new Vector2(dx-x,dz-z);
            for(int i=0;i<suelo;i++)
            {
                var q=new Vector2(puntos[i].x,puntos[i].z)-a;
                float t=Clamp01(Vector2.Dot(q,tramo)/tramo.sqrMagnitude);
                float d=(q-tramo*t).sqrMagnitude;
                if(d>.97f) continue;
                var v=datos[i];
                v.z*=1-.31f*Exp(-d*3.7f);
                datos[i]=v;
            }
        }
        Huella(-1.32f,1.3f,-.44f,-.52f);
        Huella(-.44f,-.52f,-.91f,-3.87f);
        Huella(-4.82f,-1.69f,-.44f,-.52f);
        Huella(-4.82f,-1.69f,-4.4f,2.75f);
        Huella(-.44f,-.52f,5.7f,1.37f);
        Huella(3.53f,.5f,3.09f,-3.64f);
        Tienda(-7.22f,2.72f,.89f,1); Tienda(-4.42f,3,1.17f,0,true); Tienda(-1.3f,2.85f,1.62f,3);
        Tienda(2.16f,2.55f,1.13f,1); Tienda(4.6f,3.08f,1.17f,2); Tienda(6.9f,2.33f,.84f,0);
        Tienda(-7.45f,-.1f,1.04f,2); Tienda(-5.03f,.05f,.76f,1); Tienda(-2.98f,-.29f,.93f,0);
        Tienda(1.88f,-.28f,1.21f,2,true); Tienda(4.51f,.19f,.85f,0); Tienda(7.07f,-.76f,1.05f,1);
        Tienda(-5.96f,-2.64f,1.02f,0); Tienda(-1.98f,-2.94f,.87f,1,true);
        Tienda(.48f,-2.7f,.93f,2); Tienda(5.07f,-2.35f,.87f,1);
        Situar(Vector3.zero);
        for(int i=0;i<84;i++)
        {
            float x=R(-8,8);
            if(Abs(x+3.6f)<.93f || Abs(x-2.5f)<.95f) continue;
            var p=Suelo(x,-3.93f+Sin(x)*.19f);
            Vara(p-Y*.48f,p+V(R(-.2f,.2f),R(.38f,.89f),-.14f),.084f,.01f,pino,5);
        }
        Sombra(Suelo(-3.74f,-2.61f),.64f,.93f);
        Sombra(Suelo(3.35f,-2.44f),.56f,.93f);
        Sombra(Suelo(-6.62f,1.18f),.73f,.93f);
        Efigie(Suelo(-3.74f,-2.61f),1.94f,-11,false);
        Efigie(Suelo(3.35f,-2.44f),1.72f,10,false);
        Efigie(Suelo(-6.62f,1.18f),2.72f,3,true);
        void Fuego(Vector3 pie,float radio)
        {
            Sombra(pie,radio,.78f);
            for(int i=0;i<suelo;i++)
            {
                float d=(puntos[i]-pie-Y*.43f).sqrMagnitude;
                if (d>16) continue;
                var v=datos[i];
                v.w+=Exp(-d/(radio*radio*.58f));
                datos[i]=v;
            }
            Hoguera(pie,radio);
        }
        Fuego(Suelo(-.41f,-.55f),1.22f);
        Fuego(Suelo(-4.82f,-1.69f),.87f);
        Fuego(Suelo(5.74f,1.37f),.9f);

        // El color de la nieve lleva la normal interpolada del terreno. La roca
        // conserva sus aristas y el resto de piezas no necesita otro canal.
        for(int i=0;i<suelo;i++)
        {
            int x=i%(columnas+1);
            var dx=puntos[x<columnas ? i+1 : i]-puntos[x>0 ? i-1 : i];
            var dz=puntos[i<suelo-columnas-1 ? i+columnas+1 : i]-puntos[i>columnas ? i-columnas-1 : i];
            var n=Vector3.Cross(dz,dx).normalized;
            colores[i]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,0);
        }
    }
}
