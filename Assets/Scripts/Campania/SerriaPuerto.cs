using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Sector costero de la campaña. Coordenadas locales en metros, suelo en XZ.
// El sector se genera después de la última batalla sin añadir nodos ni tirar clima.
public sealed partial class SerriaPuerto : MonoBehaviour
{
    const float X=-2.5f, Mar=-.68f, Velocidad=1.93f;
    enum Franja { Tarde=0, Dia=1, Noche=2 }
    Franja franja;

    // En Serria manda el reloj, incluso si la última zona era de noche permanente.
    // Las seis horas de viaje no disparan eventos ni consumos de la campaña cerrada.
    static Franja FranjaLlegada(float horaFinZona)
    {
        float hora=Repeat(horaFinZona+6f,24f);
        if(hora<6f || hora>=21f)return Franja.Noche;
        return hora<17f?Franja.Dia:Franja.Tarde;
    }
    const int Suelo=1, Agua=2, Horizonte=3, Contorno=4, Calzada=5, Sombra=6, Muro=7, Teja=8, Emision=9, Rayos=10;
    System.Random azar;
    float semillaX,semillaZ;
    float R(float a,float b)=>Lerp(a,b,(float)azar.NextDouble());
    static readonly V U=V.up, D=V.right, F=V.forward;
    static Color Gris(float a)=>new Color(a,a,a);
    static Color Tono(int rgb)=>((Color)new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255)).linear;
    readonly List<Object> recursos=new();
    readonly Material[] materiales=new Material[Rayos+1];
    readonly Grupo[] lotes=new Grupo[Rayos+1];
    readonly List<V> ruta=new();
    readonly List<float> distancias=new();
    readonly List<Vagon> tren=new();
    readonly List<(Transform pieza,V origen,float giro)> naves=new();
    readonly List<(Transform pieza,V origen)> humo=new();
    readonly Transform[] refuerzosFlota=new Transform[3],huertos=new Transform[3];
    readonly V[] hitos=new V[7];
    readonly List<Behaviour> controles=new();
    Camera camara;
    V posCamara;
    Quaternion rotCamara;
    float fov,cerca,lejos,largo;
    bool ortografica;
    Transform molino;
    Mesh suelo;
    Color[] sueloColor;
    const int NX=336,NZ=300;
    public float Duracion => (largo+cola)/Velocidad+.59f;
    float cola;
    public Vector3 Indicador(int i)=>camara.WorldToViewportPoint(transform.position+hitos[i]);

    sealed class Grupo
    {
        readonly List<V> v=new();
        readonly List<int> caras=new();
        readonly List<Color> colores=new();
        readonly List<Vector2> uv=new();
        public int Total=>v.Count;
        public void Vaciar(){v.Clear();caras.Clear();colores.Clear();uv.Clear();}
        public void Cara(V a,V b,V c,V d,Color color,float w=1,float h=1,float x=0,float y=0)
        {
            int k=v.Count;
            v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            for(int j=0;j<4;j++)colores.Add(color);
            uv.Add(new Vector2(x,y));uv.Add(new Vector2(x+w,y));
            uv.Add(new Vector2(x+w,y+h));uv.Add(new Vector2(x,y+h));
            caras.Add(k);caras.Add(k+1);caras.Add(k+2);caras.Add(k);caras.Add(k+2);caras.Add(k+3);
        }
        public Mesh Crear()
        {
            var m=new Mesh();
            Volcar(m);
            return m;
        }
        public void Volcar(Mesh m)
        {
            m.Clear();
            if(v.Count>65000)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(v);m.SetTriangles(caras,0);m.SetUVs(0,uv);m.SetColors(colores);
            m.RecalculateNormals();
        }
    }
    Transform Montar(string nombre,Mesh m,int id,bool proyecta=true)
    {
        var go=new GameObject(nombre,typeof(MeshFilter),typeof(MeshRenderer));
        go.layer=id==Suelo?9:id==Calzada?10:11;
        go.transform.SetParent(transform,false);
        m.name=nombre; recursos.Add(m);
        go.GetComponent<MeshFilter>().sharedMesh=m;
        var r=go.GetComponent<MeshRenderer>();
        r.sharedMaterial=materiales[id];r.shadowCastingMode=ShadowCastingMode.Off;
        if(proyecta && (id==0 || id==Muro || id==Teja))proyectores.Add((go.transform,m));
        return go.transform;
    }

    public void Crear(MapaManager mapa)
    {
        franja=FranjaLlegada(CampaignManager.Instance.ObtenerHoraActual());
        var zona=CampaignManager.Instance.scAtributosZona;
        var relieve=zona?zona.GetComponent<MapDecorator>():null;
        int semilla=relieve?relieve.GetReliefSeed():0;
        // El puerto conserva sus hitos. Las lomas y el arbolado heredan la semilla guardada.
        semillaX=12.8f+(semilla&1023)*.03125f;
        semillaZ=7.1f+((semilla>>10)&1023)*.03125f;
        azar=new System.Random(937^semilla);
        var lider=mapa.goCaravana;
        camara=lider.GetComponentInChildren<Camera>();
        if(!camara)camara=Camera.main;
        if(!camara)throw new System.InvalidOperationException("Cámara de campaña ausente");
        transform.position=lider.transform.position+new V(512,0,512);
        var shader=Resources.Load<Shader>("Serria/Puerto");
        if(!shader||!shader.isSupported)throw new System.InvalidOperationException("Shader del puerto ausente");
        string[] texturas={null,"PasoVientoHeladoTundra",null,"Serria/Costa",null,
            "CaminoAsentamientoPiedra",null,"Serria/Ciudad","Serria/Ciudad",null,null};
        var roca=Resources.Load<Texture2D>("PasoVientoHeladoPizarra");
        for(int i=0;i<materiales.Length;i++){
            var m=new Material(shader);
            materiales[i]=m; recursos.Add(m); lotes[i]=new Grupo();
            m.SetFloat("_Modo",i);m.SetVector("_Centro",transform.position);
            m.SetFloat("_Franja",(float)franja);
            if(texturas[i]!=null)m.mainTexture=Resources.Load<Texture2D>(texturas[i]);
            m.SetTexture("_Roca",roca);
            if(i==Sombra||i==Calzada||i==Rayos){m.renderQueue=i==Calzada?2990:i==Rayos?3006:3000;m.SetFloat("_Z",0);m.SetFloat("_Escritura",0);}
        }
        PrepararSol();
        PrepararContornos();
        Paisaje();
        Caminos();
        Ciudad();
        Puerto();
        if(franja==Franja.Noche)AlumbradoNocturno();
        Decoracion();
        Ribera();
        PrepararBrisa();
        PrepararGaviotas();
        suelo.colors=sueloColor;
        for(int i=0;i<lotes.Length;i++)
            if(lotes[i].Total>0)Montar(new[]{"Vigas y rocas","","","","Adornos","","Sombras","Sillería","Cubiertas","Faroles","Luz del ocaso"}[i],lotes[i].Crear(),i);
        PrepararConvoy(mapa);
        if(mapa.TryGetComponent<NieblaGuerraCaravana>(out var niebla) && niebla.enabled){
            controles.Add(niebla);niebla.enabled=false;
        }
        var luz=new GameObject("Luz de la caravana").AddComponent<Light>();
        luz.transform.SetParent(transform,false);
        luz.transform.localPosition=new V(-4,5,-5);
        luz.type=LightType.Point;luz.range=15;luz.intensity=2.85f;
        luz.color=new Color(1,.83f,.63f);
        if(franja==Franja.Dia){luz.color=new Color(1,.96f,.88f);luz.intensity=4.4f;}
        if(franja==Franja.Noche){luz.color=new Color(1,.65f,.32f);luz.intensity=2.12f;}
        PrepararCamara();
        Pintar(0);
    }

    static float Costa(float z)
    {
        float cabo=(z-20)*.27f;
        return 6.68f-.124f*z+.58f*Sin(z*.73f)+.24f*Sin(z*1.73f)+.12f*Cos(z*4.4f)
             +Max(0,-z-3.1f)*.46f-1.17f*Exp(-Pow((z+5.56f)*.57f,2))+14.7f*Exp(-cabo*cabo);
    }
    float Cota(float x,float z)
    {
        float ruido=MapDecorator.RelieveBase(new V(x,0,z),semillaX,semillaZ,.092f,2,.14f,.47f);
        float borde=Max(Abs(x-X)-7.2f,Abs(z-4.55f)-5.35f);
        float exterior=SmoothStep(0,1,Clamp01((borde+.2f)*.65f));
        float cota=.045f+Clamp(z,0,9)*.153f;
        float loma=Min(1,Max(0,(-x-8)*.21f))+SmoothStep(0,1,InverseLerp(9,20,z));
        float cerro=(.56f+ruido*.76f)*loma*1.21f;
        cerro*=1-SmoothStep(0,1,InverseLerp(18,38,z));
        float baseZona=Lerp(cota,ruido*.39f+cerro+Max(0,z)*.038f,exterior);
        baseZona=Lerp(baseZona,.10f+ruido*.09f,1-SmoothStep(0,1,InverseLerp(.6f,1.9f,
            Max(Abs(z+2.81f),Abs(x-5.24f)))));
        // Reducir el quiebre de la loma en la curva de acceso sin alterar la ruta.
        float acceso=SmoothStep(0,1,InverseLerp(-10,-15,x))*(1-SmoothStep(0,1,InverseLerp(.61f,3.25f,Abs(z+2.5f))));
        baseZona=Lerp(baseZona,.42f+.18f*ruido,acceso);
        float cresta=SmoothStep(0,1,InverseLerp(20,37,z))*SmoothStep(0,1,InverseLerp(3,-19,x));
        baseZona+=cresta*(1.8f+ruido*.63f);
        // El remate del cabo conserva una terraza estable para todas las semillas.
        baseZona=Lerp(1.79f,baseZona,SmoothStep(0,1,InverseLerp(.92f,6.25f,DistanciaFaro(x,z))));
        // La terraza de la muralla descansa sobre el espolón de roca.
        float orilla=Costa(z)-x;
        float playa=Mar+Clamp(orilla,-1,1.5f)*.22f;
        float ancho=SmoothStep(0,1,InverseLerp(-3.26f,-5.51f,z));
        float banco=SmoothStep(0,1,InverseLerp(.42f+ancho,1.79f+ancho,orilla));
        float apoyo=(1-SmoothStep(0,1,InverseLerp(4.73f,5.66f,x+.131f*(z-1.55f))))*
            SmoothStep(0,1,InverseLerp(.44f,1.5f,z))*(1-SmoothStep(0,1,InverseLerp(6.2f,8.5f,z)));
        float terreno=Lerp(playa,baseZona,Max(banco,apoyo));
        return Lerp(terreno,Mar-.24f,SmoothStep(0,1,InverseLerp(29,39,z)));
    }
    V Piso(float x,float z)=>new V(x,Cota(x,z),z);

    void Paisaje()
    {
        void Rejilla(int modo,int nx,int nz,float x0,float x1,float z0,float z1)
        {
            int paso=nx+1;
            V[] v=new V[paso*(nz+1)];
            var color=new Color[v.Length];var idx=new int[nx*nz*6];
            for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
                int k=i+paso*j;
                float x=Lerp(x0,x1,i/(float)nx),z=Lerp(z0,z1,j/(float)nz);
                if(modo==Agua){
                    v[k]=new V(x,Mar,z);
                    color[k]=new Color(x-Costa(z),0,0,1);
                }else{
                    v[k]=Piso(x,z);
                    float manchas=PerlinNoise(17+x*.29f,9+z*.32f);
                    color[k]=Color.Lerp(Tono(0x303d32),Tono(0x847343),manchas);
                }
                if(i==nx||j==nz)continue;
                int h=(i+nx*j)*6;
                idx[h]=k;idx[h+1]=k+paso;idx[h+2]=k+1;
                idx[h+3]=k+1;idx[h+4]=k+paso;idx[h+5]=k+paso+1;
            }
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,vertices=v,triangles=idx,colors=color};mesh.RecalculateNormals();
            if(modo==Suelo&&nx==NX&&nz==NZ){suelo=mesh;sueloColor=color;}
            Montar(modo==Agua?"Bahía":"Relieve",mesh,modo);
        }
        Rejilla(Suelo,NX,NZ,-34,23,-11,39);
        Rejilla(Suelo,74,NZ,-112,-34,-11,39);
        Rejilla(Suelo,NX,20,-34,23,-16,-11);
        Rejilla(Agua,310,206,-110,110,-12,63);
        // Extender el cielo por fuera del encuadre base para 16:10 y ultrawide.
        lotes[Horizonte].Cara(new V(-128,7.15f,54),new V(128,7.15f,54),new V(128,56,54),new V(-128,56,54),
                               Color.white,2.09f,-.47f,-.507f,1);
        // La panorámica se limita a las montañas y al cielo detrás de las mallas.
        lotes[Horizonte].Cara(new V(-128,-1.27f,54),new V(128,-1.27f,54),new V(128,7.2f,54),new V(-128,7.2f,54),
                               Color.white,2.09f,.208f,-.507f,.792f);
    }

    void Caminos()
    {
        void Via(float ancho,bool principal,params Vector2[] puntos)
        {
            var linea=new List<V>();
            for(int j=0;j<puntos.Length-1;j++){
                Vector2 a=puntos[Max(0,j-1)],b=puntos[j],c=puntos[j+1],d=puntos[Min(j+2,puntos.Length-1)];
                int n=Max(10,CeilToInt(Vector2.Distance(b,c)*9));
                for(int i=0;i<n;i++){
                    float t=i/(float)n;
                    Vector2 q=b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(-a+3*b-3*c+d)));
                    V pos=Piso(q.x,q.y);
                    linea.Add(pos);
                    if(principal){
                        if(ruta.Count>0)largo+=V.Distance(pos,ruta[ruta.Count-1]);
                        ruta.Add(pos);distancias.Add(largo);
                    }
                }
            }
            var m=new Mesh();
            CaminoMesh.ConstruirFranja(linea,m,ancho);
            var v=m.vertices;
            for(int j=0;j<v.Length;j++)v[j].y=Cota(v[j].x,v[j].z)+.036f;
            m.vertices=v;m.RecalculateBounds();
            Montar("Calzada",m,Calzada);
        }
        Via(.515f,false,new(-32,1),new(-26,-.91f),new(-21,-3.02f),new(-15.94f,-2.39f));
        Via(.515f,true,new(-16,-2.4f),new(-11,-1.75f),new(-6,-2.65f),new(-3.39f,-2.04f),
            new(X,-1),new(X,.6f),new(X,2.3f));
        Via(.36f,false,new(-3.42f,-2.02f),new(-.8f,-2.12f),new(2.4f,-1.94f),new(4.48f,-2.9f),new(6.16f,-2.92f));
        Via(.26f,false,new(-9,-2.15f),new(-9.88f,-1),new(-11.48f,-.35f));
        Via(.25f,false,new(2.8f,-2.08f),new(1.42f,-2.7f),new(1.95f,-4.6f));
        Via(.36f,false,new(X,1.8f),new(X,3.1f),new(X,6.5f));
        Via(.31f,false,new(-8.6f,3.7f),new(X,3.15f),new(3.65f,4.2f));
    }

    void Caja(V p,float w,float h,float d,Color c,int id=0,float giro=0)
    {
        Quaternion g=Quaternion.Euler(0,giro,0);
        V x=g*D*w*.5f,z=g*F*d*.5f, y=U*h;
        Grupo m=lotes[id];
        V a=p-x-z,b=p+x-z,e=p+x+z,f=p-x+z;
        m.Cara(b,a,a+y,b+y,c,w/.98f,h/.48f);
        m.Cara(e,b,b+y,e+y,c,d/.98f,h/.48f);
        m.Cara(f,e,e+y,f+y,c,w/.98f,h/.48f);
        m.Cara(a,f,f+y,a+y,c,d/.98f,h/.48f);
        m.Cara(a+y,f+y,e+y,b+y,c,w,d);
    }
    static readonly Color madera=Tono(0x493228), carbon=Tono(0x302420), oro=Tono(0xffac48);
    void Mancha(V centro,float w,float d,float intensidad=.8f)
    {
        // Contacto horneado en los vértices de la misma superficie, incluidas las pendientes.
        int x0=Max(0,FloorToInt((centro.x-w*.5f+34)*NX/57));
        int x1=Min(NX,CeilToInt((centro.x+w*.5f+34)*NX/57));
        int z0=Max(0,FloorToInt((centro.z-d*.5f+11)*NZ/50));
        int z1=Min(NZ,CeilToInt((centro.z+d*.5f+11)*NZ/50));
        if(!reformando)for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++){
            float dx=(i*57f/NX-34-centro.x)*2/w,dz=(j*50f/NZ-11-centro.z)*2/d;
            ref Color vertice=ref sueloColor[j*(NX+1)+i];
            vertice.a=Max(.135f,vertice.a*(1-intensidad*Clamp01(1-dx*dx-dz*dz)));
        }
        V x=D*w*.5f,z=F*d*.5f;
        V S(V p)=>Piso(p.x,p.z)+U*.048f;
        lotes[Sombra].Cara(S(centro-x-z),S(centro+x-z),S(centro+x+z),S(centro-x+z),new Color(.005f,.003f,.003f,intensidad));
    }
    void Luz(V p,float r)
    {
        Caja(p,.054f,.105f,.055f,oro,Emision);
        V x=D*r,y=U*r;
        lotes[Sombra].Cara(p-x-y,p+x-y,p+x+y,p-x+y,new Color(1,.36f,.042f,.46f));
    }
    // Hastial de madera y cubierta a dos aguas, también para las buhardillas.
    void Hastial(V frente,V eje,V fondo,float ancho,float alto,Color revoque,Color tejas)
    {
        V u=eje*ancho, cima=frente+U*alto;
        var g=lotes[0];
        g.Cara(frente+u,frente-u,cima,cima,revoque);
        g.Cara(frente-u+fondo,frente+u+fondo,cima+fondo,cima+fondo,revoque);
        float grosor=ancho>.3f?.027f:.016f;
        V vuelo=fondo.normalized*grosor*1.8f;
        for(int lado=-1;lado<=1;lado+=2){
            V pie=frente+u*lado-vuelo,pico=cima-vuelo;
            V hasta=fondo+vuelo*2;
            V inicio=lado==1?pie+hasta:pie,fin=lado==1?pie:pie+hasta;
            lotes[Teja].Cara(inicio,fin,fin+cima-frente-u*lado,inicio+cima-frente-u*lado,
                             tejas,hasta.magnitude,(alto+ancho)*1.12f);
            Tramo(g,pie,pico,grosor,grosor,madera,4);
            Tramo(g,pie,pie+hasta,grosor,grosor,madera,4);
        }
        Tramo(g,cima-vuelo,cima+fondo+vuelo,grosor,grosor,madera,5);
        Tramo(g,frente-u,frente+u,grosor,grosor,madera,4);
        if(ancho>.3f){
            Tramo(g,frente+U*alto*.49f,cima,.021f,.021f,madera,4);
            for(int s=-1;s<=1;s+=2)
                Tramo(g,frente+u*s*.28f,frente+u*s*.56f+U*alto*.43f,.021f,.021f,madera,4);
        }
        V medio=frente-vuelo*.6f+U*(alto*.125f),x=eje*Min(.064f,ancho*.26f),y=U*alto*.368f;
        g.Cara(medio+x,medio-x,medio-x+y,medio+x+y,carbon);
        Tramo(g,medio-x,medio+x,.013f,.013f,laton,4);
        if(ancho>.3f){
            Tramo(g,medio-x+y,medio+x+y,.018f,.018f,madera,4);
            Tramo(g,medio+y*.6f-x,medio+y*.6f+x,.012f,.012f,madera,4);
        }
    }

    void Casa(float x,float z,float w,float d,float h,float angulo,bool palacio=false)
    {
        V p=Piso(x,z);
        var g=Quaternion.Euler(0,angulo,0);
        V a=g*D,b=g*F;
        Mancha(p-D*.22f,w*2.15f,d*2.2f);
        float baseTono=R(.62f,1.2f);
        int pisos=Max(1,RoundToInt(h/.55f));
        int ventanas=Max(2,RoundToInt(w/.35f));
        int variante=Abs(RoundToInt(x*23+z*47))%7;
        bool dosAguas=!palacio && variante<3;
        if(!palacio)w*=.83f+.015f*variante;
        float planta=h/pisos;
        Color cal=Tono(variante%3==0?0xbb926c:variante%3==1?0xcab494:0x968b79)*Gris(.66f+.38f*baseTono);
        Caja(p-U*.32f,w,planta+.32f,d,Gris(baseTono),Muro,angulo);
        Caja(p-U*.13f,w+.06f,.29f,d+.07f,Gris(.53f),Muro,angulo);
        if(pisos>1)Caja(p+U*planta,w+.048f,h-planta,d+.067f,palacio?Gris(baseTono):cal,palacio?Muro:0,angulo);
        for(int nivel=0;nivel<pisos;nivel++){
            float ancho=w+(nivel>0?.048f:0), fondo=d+(nivel>0?.067f:0);
            V f=p-b*(fondo*.5f+.012f)+U*(planta*nivel);
            Caja(f+U*(planta-.048f),ancho+.066f,.049f,.073f,madera,0,angulo);
            for(int s=-1;s<=1;s+=2){
                V borde=f+a*(s*ancho*.5f);
                Caja(borde,.053f,planta,.051f,madera,0,angulo);
                Caja(borde+b*(fondo*.5f)+U*(planta-.048f),.047f,.049f,fondo+.03f,madera,0,angulo);
                for(int j=0;j<2;j++)
                    Caja(borde+b*fondo*(.26f+j*.46f)+U*.14f,.032f,.198f,.092f,carbon,0,angulo);
                if(!palacio&&nivel>0){
                    V fin=borde-a*s*(ancho/ventanas)+U*(planta-.049f);
                    Tramo(lotes[0],borde+U*(planta*.53f),V.Lerp(borde+U*(planta-.049f),fin,.39f),.022f,.022f,madera,4);
                    Caja(fin-U*(planta-.049f),.036f,planta,.038f,madera,0,angulo);
                }
            }
            for(int j=0;j<ventanas;j++){
                bool puerta=nivel==0 && (j==ventanas/2 || palacio);
                V centro=f+a*((j+.5f)/ventanas-.5f)*ancho+U*(puerta?-.06f:.124f);
                float vano=puerta?.192f:.104f,alto=puerta?.436f:Min(.252f,planta-.217f);
                Caja(centro,vano,alto,.039f,carbon,0,angulo);
                Caja(centro+U*alto,vano+.049f,.031f,.078f,madera,0,angulo);
                if(puerta){
                    Caja(centro-b*.019f,.147f,.406f,.024f,Tono(0x865233),0,angulo);
                    continue;
                }
                Caja(centro-U*.029f,vano+.051f,.029f,.089f,palacio?Gris(1.19f):madera,palacio?Muro:0,angulo);
                // Consumir la misma tirada en los tres horarios para conservar la ciudad.
                if(R(0,1)<(franja==Franja.Noche?.69f:franja==Franja.Dia?0:.36f)){
                    Caja(centro-b*.025f+U*.019f,.065f,alto-.054f,.016f,new Color(1,.45f,.105f),Emision,angulo);
                    Resplandor(centro-b*.064f+U*(alto*.47f),a*.249f,U*.304f,.234f);
                }
                if(!palacio && (variante+j)%3==1){
                    for(int s=-1;s<=1;s+=2)
                        Caja(centro+a*(s*.084f)-b*.008f,.048f,alto,.031f,variante<3?Tono(0x44605a):Tono(0x803c2b),0,angulo);
                }
                if(palacio || variante%2==0)
                    Caja(centro-b*.035f+U*(alto*.64f),vano,.018f,.017f,madera,0,angulo);
            }
        }
        V c=p+U*h, u=a*(w*.5f+.086f),v=b*(d*.5f+.097f);
        float alza=dosAguas?w*.63f:d*(palacio?.46f:.52f+variante*.022f);
        Color t=Color.Lerp(new Color(.94f,.47f,.34f),new Color(.37f,.55f,.74f),R(0,1));
        if(dosAguas){
            Hastial(c-v,a,2*v,u.magnitude,alza,cal,t);
        }else{
            V l=c-u*.79f+U*alza,r=c+u*.79f+U*alza;
            var techo=lotes[Teja];
            techo.Cara(c+u-v,c-u-v,l,r,t,w,d*1.54f);
            techo.Cara(c-u+v,c+u+v,r,l,t,w,d*1.54f);
            techo.Cara(c+u+v,c+u-v,r,r,t,d,d);
            techo.Cara(c-u-v,c-u+v,l,l,t,d,d);
            Tramo(lotes[0],l,r,.037f,.037f,madera,5);
            for(int s=-1;s<=1;s+=2){
                Tramo(lotes[0],c-u+v*s,c+u+v*s,.031f,.031f,madera,4);
                Tramo(lotes[0],c-u+v*s,l,.019f,.019f,madera,4);
                Tramo(lotes[0],c+u+v*s,r,.019f,.019f,madera,4);
            }
            int lucarnas=palacio?RoundToInt(w/.79f):variante==6?0:1;
            for(int i=0;i<lucarnas;i++){
                V baseVano=c-v*.81f+U*alza*.17f+a*((i+.5f)/lucarnas-.5f)*w*.73f;
                float escala=palacio && i*2==lucarnas-1?1.28f:1;
                Hastial(baseVano,a,v*.62f,.153f*escala,.258f*escala,cal,t);
            }
        }
        if(!palacio){
            V chimenea=c-u*.57f+v*.39f;
            float tiro=alza*(dosAguas?.83f:1.03f)+.055f;
            Caja(chimenea,.108f,tiro,.127f,Gris(.79f),Muro,angulo);
            Caja(chimenea+U*tiro,.14f,.052f,.16f,carbon,0,angulo);
        }
    }

    void Torre(V p,float radio,float h,bool cubierta=true,bool cupula=false)
    {
        Mancha(p,radio*4,radio*4);
        int n=cupula?28:radio>.34f?24:16;
        var muro=lotes[Muro];
        V cima=p+U*h;
        for(int i=0;i<n;i++){
            float paso=2*PI/n;
            V a=new V(Sin(paso*i),0,Cos(paso*i));
            V b=new V(Sin(paso*(i+1)),0,Cos(paso*(i+1)));
            V eje=(a+b).normalized;
            float giro=(i+.5f)*360/n;
            void Faja(float y0,float y1,float r0,float r1,float tono)
            {
                V pie=p+U*y0,alto=p+U*y1;
                muro.Cara(pie+a*r0,pie+b*r0,alto+b*r1,alto+a*r1,Gris(tono),radio*paso,(y1-y0)*2);
            }
            float borde=radio*1.157f;
            Faja(-.34f,.22f,radio*1.24f,radio*1.108f,.6f);
            Faja(.22f,.294f,radio*1.108f,radio,1.09f);
            Faja(.294f,h-.31f,radio,radio*.969f,.96f);
            Faja(h-.31f,h-.293f,radio*.969f,radio*1.025f,1.14f);
            Faja(h-.293f,h-.155f,radio*1.025f,radio*1.025f,.55f);
            Faja(h-.155f,h-.115f,radio*1.025f,borde,.8f);
            Faja(h-.115f,h-.065f,borde,borde,1.21f);
            Faja(h-.065f,h-.065f,borde,borde*.975f,1.15f);
            Faja(h-.065f,h,borde*.975f,borde*.975f,.93f);
            Faja(h,h,borde*.975f,0,.61f);
            if(i%2==0){
                V apoyo=cima+eje*radio-U*.32f;
                Tramo(muro,apoyo,apoyo+U*.197f+eje*(radio*.105f),.024f,.051f,Gris(1.1f),5);
                if(!cubierta){
                    V pie=cima+eje*(borde-.059f);
                    float w=radio*paso*1.17f;
                    Caja(pie,w,.169f,.122f,Gris(1.01f),Muro,giro);
                    Caja(pie+U*.169f,w+.021f,.03f,.14f,Gris(1.28f),Muro,giro);
                }
            }
            if(i%4==0){
                V vano=cima+eje*(radio*.979f)-U*.64f;
                Caja(vano,.054f,.246f,.029f,carbon,0,giro);
                Caja(vano-U*.029f,.112f,.031f,.077f,Gris(1.2f),Muro,giro);
                Caja(vano+U*.242f,.104f,.037f,.07f,Gris(1.13f),Muro,giro);
            }
            if(!cubierta)continue;
            if(cupula){
                V Corona(V punto,int piso){
                    float f=piso*PI/16;
                    return cima+(punto*Cos(f)+U*Sin(f))*radio*1.22f;
                }
                for(int j=0;j<8;j++)
                    lotes[0].Cara(Corona(a,j),Corona(b,j),Corona(b,j+1),Corona(a,j+1),Tono(0x48645b));
            }else{
                V pie=cima+radio*a*1.27f,fin=cima+radio*b*1.27f;
                V quiebre=cima+U*(radio*.27f);
                V l=quiebre+a*radio*.91f,r=quiebre+b*radio*.91f;
                V punta=cima+U*radio*1.89f;
                lotes[0].Cara(pie-U*.047f,fin-U*.047f,fin,pie,madera);
                lotes[Teja].Cara(pie,fin,r,l,Gris(.72f),radio*paso,radio*.59f);
                lotes[Teja].Cara(l,r,punta,punta,Gris(.65f),radio*paso,radio*2.89f);
                if(i%4==0)Tramo(lotes[0],l,punta,.013f,.006f,madera,4);
            }
        }
        if(cupula)Remate(cima,radio);
        else if(cubierta){
            V punta=cima+U*radio*1.89f;
            Tramo(lotes[0],punta-U*.09f,punta+U*.17f,.047f,.004f,laton);
            Cuerpo(lotes[0],punta+U*.03f,V.one*.045f,laton,0,7,4,0);
        }
    }

    // Perfil exterior continuo. El adarve queda por detrás del parapeto.
    void Muralla(V ini,V fin,float altura,V esquinaIni,V esquinaFin,bool contrafuerteInicial,bool contrafuerteFinal)
    {
        V eje=fin-ini;
        eje.y=0;
        float largoPaño=eje.magnitude;
        eje.Normalize();
        V fuera=V.Cross(U,eje);
        float giro=-Atan2(eje.z,eje.x)*Rad2Deg;
        int n=RoundToInt(largoPaño/.283f);
        float paso=largoPaño/n;
        // Ambas caras comparten la bisectriz en los quiebres sin torre.
        V Punto(float t,float y,float vuelo){
            V normal=t==0?esquinaIni:t==1?esquinaFin:fuera;
            return V.LerpUnclamped(ini,fin,t)+U*y+normal*vuelo;
        }
        void Hilada(float bajo,float alto,float pie,float cima,float tono)
        {
            lotes[Muro].Cara(Punto(1,bajo,pie),Punto(0,bajo,pie),Punto(0,alto,cima),Punto(1,alto,cima),
                             Gris(tono),largoPaño,(alto-bajo)*2);
        }
        Hilada(-1.15f,-.32f,.393f,.276f,.54f);
        Hilada(-.32f,.19f,.276f,.21f,.59f);
        Hilada(.19f,.24f,.21f,.15f,1.08f);
        Hilada(.24f,altura-.28f,.15f,.13f,.93f);
        Hilada(altura-.28f,altura-.18f,.13f,.13f,.54f);
        Hilada(altura-.18f,altura-.14f,.13f,.207f,.64f);
        Hilada(altura-.14f,altura-.095f,.207f,.207f,1.23f);
        Hilada(altura-.095f,altura-.095f,.207f,.194f,1.08f);
        Hilada(altura-.095f,altura,.194f,.194f,.85f);
        Hilada(altura,altura,.194f,.065f,1.14f);
        Hilada(altura,altura-.14f,.065f,.065f,.67f);
        Hilada(altura-.14f,altura-.14f,.065f,-.17f,.63f);
        Hilada(altura-.14f,-.32f,-.17f,-.17f,.62f);
        for(int i=0;i<n;i++){
            float t=(i+.5f)/n;
            V p=Punto(t,0,0);
            if(i%2==0)Mancha(p+fuera*.1f,1.44f,1.52f,.8f);
            V punta=Punto(t,altura,.131f);
            Caja(punta-U*.016f,paso*.53f,.154f,.117f,Gris(.96f),Muro,giro);
            Caja(punta+U*.138f,paso*.59f,.029f,.139f,Gris(1.24f),Muro,giro);
            V apoyo=Punto(t,altura-.29f,.133f);
            Tramo(lotes[Muro],apoyo,apoyo+U*.144f+fuera*.044f,.027f,.056f,Gris(.98f),4);
        }
        // Contrafuertes con talud y albardilla inclinada.
        int tramos=RoundToInt(largoPaño/1.22f);
        for(int i=0;i<=tramos;i++){
            if((i==0 && !contrafuerteInicial)||(i==tramos && !contrafuerteFinal))continue;
            float t=i/(float)tramos;
            V p=Punto(t,0,.115f);
            V u=eje*.088f;
            V a=p+fuera*.218f-U*.26f,b=p+fuera*.132f+U*(altura-.36f),c=p+U*(altura-.253f);
            var muro=lotes[Muro];
            muro.Cara(a+u,a-u,b-u,b+u,Gris(1.06f));
            muro.Cara(b+u,b-u,c-u,c+u,Gris(1.26f));
            for(int s=-1;s<=1;s+=2){
                V v=u*s;
                muro.Cara(p+v-U*.26f,a+v,b+v,c+v,Gris(.77f));
            }
            Caja(b-U*.048f-fuera*.052f,.205f,.048f,.149f,Gris(1.2f),Muro,giro);
            Caja(p+U*.122f+fuera*.091f,.223f,.087f,.204f,Gris(.88f),Muro,giro);
        }
        for(int i=1;i<tramos;i++){
            V hueco=Punto(i/(float)tramos-Sign(eje.x)*.27f/largoPaño,.389f,.151f);
            Caja(hueco,.039f,.186f,.024f,carbon,0,giro);
            Caja(hueco-U*.024f,.106f,.026f,.058f,Gris(1.1f),Muro,giro);
        }
    }

    void FarolMuralla(V p,float radio)
    {
        Tramo(lotes[0],p+F*.18f-U*.06f,p,.022f,.018f,carbon);
        Caja(p-U*.018f,.088f,.028f,.09f,carbon);
        Tramo(lotes[0],p+U*.103f,p+U*.168f,.074f,.012f,laton,4);
        for(int s=-1;s<=1;s+=2)Caja(p+D*(.033f*s)-F*.023f,.012f,.108f,.015f,carbon);
        Luz(p,radio);
    }

    void Portal(V p)
    {
        // El intradós sigue el mismo radio que las dos hojas móviles.
        const int piezasArco=17;
        float radio=Sqrt(.43f);
        var piedra=lotes[Muro];
        V Frente(float i,float r,float z)=>p+U*.64f-F*z+r*(D*Cos(i*PI/piezasArco)+U*Sin(i*PI/piezasArco));
        for(int i=0;i<piezasArco;i++){
            V a=Frente(i,radio,.379f),b=Frente(i+1,radio,.379f);
            V c=b+U*(p.y+1.59f-b.y),d=a+U*(p.y+1.59f-a.y),f=F*.758f;
            piedra.Cara(a,b,c,d,Gris(.83f));
            piedra.Cara(b,a,a+f,b+f,Gris(.42f));
            piedra.Cara(b+f,a+f,d+f,c+f,Gris(.66f));
            bool clave=i==piezasArco/2;
            float r=radio+(clave?.208f:.134f), vuelo=clave?.52f:.469f;
            a=Frente(i+.018f,radio,vuelo);
            b=Frente(i+.982f,radio,vuelo);
            c=Frente(i+.982f,r,vuelo);
            d=Frente(i+.018f,r,vuelo);
            f=F*(vuelo-.37f);
            piedra.Cara(a,b,c,d,Gris(clave?1.62f:1.23f+.12f*Cos(i*5)));
            piedra.Cara(d,c,c+f,d+f,Gris(1.14f));
            piedra.Cara(b,a,a+f,b+f,Gris(.53f));
            piedra.Cara(a,d,d+f,a+f,Gris(.76f));
            piedra.Cara(c,b,b+f,c+f,Gris(.76f));
        }
        for(int lado=-1;lado<=1;lado+=2){
            V basePie=p+D*(lado*(radio+.067f));
            Caja(basePie-U*.18f,.134f,.84f,.91f,Gris(1.07f),Muro);
            Caja(basePie+D*(lado*.033f)+U*.64f,.201f,.932f,.757f,Gris(.88f),Muro);
            Caja(basePie+U*.58f,.19f,.082f,.978f,Gris(1.27f),Muro);
            Caja(basePie-U*.06f,.173f,.225f,.963f,Gris(.91f),Muro);
            FarolMuralla(basePie-F*.56f+U*.7f,.57f);
        }
        Caja(p+U*1.57f,1.62f,.068f,.855f,Gris(1.24f),Muro);
        Caja(p+U*1.638f-F*.34f,1.6f,.092f,.15f,Gris(.96f),Muro);
        for(int i=-2;i<=2;i++){
            V pie=p+D*(i*.287f)+U*1.73f-F*.34f;
            Caja(pie,.16f,.144f,.137f,Gris(.97f),Muro);
            Caja(pie+U*.144f,.18f,.031f,.159f,Gris(1.27f),Muro);
        }
    }

    void Ciudad()
    {
        V puerta=Piso(X,.04f);
        PrepararEntrada(puerta);
        Portal(puerta);
        for(int lado=-1;lado<=1;lado+=2){
            V a=puerta+D*(lado*1.07f),b=Piso(X+lado*4.9f,.52f),c=Piso(X+lado*7.05f,1.55f);
            V d=Piso(X+lado*6.47f,6.19f),e=Piso(X+lado*4.27f,9.35f);
            V fondo=Piso(X,9.8f);
            V Normal(V inicio,V fin)=>V.Cross(U,fin-inicio).normalized*lado;
            V bisectriz=(Normal(a,b)+Normal(b,c)).normalized;
            V esquina=bisectriz/V.Dot(bisectriz,Normal(a,b));
            void Paño(V inicio,V fin,float alto){
                V normal=Normal(inicio,fin);
                V salida=inicio==b?esquina:normal;
                V llegada=fin==b?esquina:fin==fondo?F/normal.z:normal;
                if(lado>0)Muralla(inicio,fin,alto,salida,llegada,false,fin==b);
                else Muralla(fin,inicio,alto,llegada,salida,fin==b,false);
            }
            Paño(a,b,1);Paño(b,c,1);Paño(c,d,.98f);Paño(d,e,.96f);Paño(e,fondo,.96f);
            Torre(a,.425f,2.03f,false);Torre(c,.385f,1.66f);Torre(d,.36f,1.53f);Torre(e,.35f,1.46f);
            V asta=a-F*.451f+U*1.72f;
            Tramo(lotes[0],asta-D*.232f,asta+D*.232f,.023f,.023f,laton);
            Estandarte(lotes[0],asta,true,.97f);
            Tramo(lotes[0],a+U*2.02f,a+U*2.97f,.029f,.014f,madera);
            Estandarte(lotes[0],a+U*2.78f,false,1.03f);
            for(int j=0;j<3;j++)
                FarolMuralla(V.Lerp(a,b,(j+.58f)/3)-F*.252f+U*.596f,.393f);
        }

        for(int j=0;j<3;j++)
            for(int i=-3;i<=3;i++){
                if(i==0 || (j==2&&Abs(i)<=1) || (j==1&&Abs(i)==2))continue;
                Casa(X+i*1.53f+R(-.14f,.14f),1.73f+j*2.18f+R(-.13f,.16f),
                    R(1.12f,1.45f),R(.85f,1.29f),R(.83f,1.59f),R(-16,16));
            }
        for(int l=-1;l<=1;l+=2){
            for(int j=0;j<3;j++)Casa(X+l*5.43f,2.25f+j*1.61f,1.12f,1.03f,R(1,1.65f),l*16);
            for(int j=0;j<3;j++)Casa(X+l*(1.67f+j*1.41f),7.93f,1.27f,1.07f,R(1.4f,2.14f),l*9);
        }
        Distrito(1,"Palacio",Palacio);
        Distrito(2,"Cuartel",Cuartel);
        Distrito(3,"Templo",Templo);
    }

    void Puerto()
    {
        FaroDelCabo();
        for(int l=-1;l<=1;l+=2){
            V origen=new V(6.3f,-.13f,-2.98f)+F*l*.46f;
            Tramo(lotes[0],origen,origen+D*5.18f+F*1.05f,.084f,.084f,madera,6);
        }
        for(int i=-9;i<49;i++){
            V p=new V(6.44f+i*.103f,.069f,-2.95f+.021f*i);
            Caja(p,.099f,.103f,1.04f,Tono(0x665443)*Gris(R(.82f,1.15f)),0,-11);
            if(i%6==0)for(int l=-1;l<=1;l+=2){
                V b=p+l*F*.46f;
                Tramo(lotes[0],b-U*.96f,b+U*.28f,.077f,.068f,madera,8);
                Tramo(lotes[0],b+U*.28f,b+U*.287f,.068f,.001f,roble,8);
                Tramo(lotes[0],b+U*.19f,b+U*.23f,.084f,.084f,laton,8);
                if(i>=6){
                    Tramo(lotes[0],b-U*.67f,b-U*.16f-D*.618f-F*.126f,.045f,.045f,madera,5);
                    V pie=b-U*.68f,x=D*.26f,y=F*.155f;
                    lotes[Sombra].Cara(pie-x-y,pie+x-y,pie+x+y,pie-x+y,new Color(.001f,.005f,.008f,.92f));
                }
            }
        }
        Darsena();
        Casa(4.89f,-1.44f,1.52f,.93f,.9f,4,true);
        Barco(new V(9.96f,Mar,-.95f),3.63f,-12,true);
        Barco(new V(15.69f,Mar,6.19f),2.61f,23,false);
        Barco(new V(10.65f,Mar,11.38f),2.34f,-27,false);
        hitos[0]=new V(9.96f,2.35f,-.95f);
        for(int i=0;i<3;i++){
            refuerzosFlota[i]=Barco(new V(8.38f+i*6.66f,Mar,3.84f+i*3.43f),2.27f,-16+i*23,false,false);
            var cultivo=new Grupo();
            Arbol(V.zero,.88f,0,cultivo);
            huertos[i]=Registrar(Montar("Huerto",cultivo.Crear(),0),4,0);
            huertos[i].localPosition=Piso(-5.9f+i*.84f,-4.1f);
        }
    }
    void Decoracion()
    {
        Granja();
        Distrito(5,"Empalizadas",Barricadas);
        Casa(1.15f,-4.1f,1.42f,1.07f,.81f,8);
        Casa(2.64f,-3.91f,1.13f,.86f,1,-18);
        for(int i=0;i<6;i++)Casa(-11.15f-(i%2)*1.74f,2.61f+1.93f*(i/2),1.26f,.88f,R(.74f,1.19f),R(-22,22));
        CerrarManzanas();
        for(int i=0;i<12;i++){
            float z=R(1.6f,8.55f);
            Arbol(Piso(X+(i%2==0?1:-1)*R(5.94f,6.43f),z),R(.98f,2.23f),1,lotes[0]);
        }
        for(int i=0;i<430;i++){
            float x=R(-26,18),z=R(-10.6f,30);
            if(DistanciaFaro(x,z)<4.84f||x>Costa(z)-2.48f || (z<-3.9f&&z>-6.86f&&x>-.35f) || (z>10&&i%4==1) || (x>-14.1f&&z>-1.59f&&z<10.24f) ||
                (z<0&&z>-3.94f) || (z<0&&z>-5.45f&&x>-7&&x<4.36f))continue;
            Arbol(Piso(x,z),R(.55f,z>10?1.44f:(z<0?(z>-5.67f?1.06f:1.74f):2.15f)),azar.Next(5),lotes[0],z>11||x<-17);
        }
        for(int i=0;i<26;i++){
            float x=R(-10,4.3f);
            if(Abs(x-X)<3.37f)continue;
            Arbol(Piso(x,R(-.17f,.35f)),R(.25f,.68f),azar.Next(5),lotes[0],true);
        }
        // Viñedo fuera de la muralla, dejando libre la curva de la caravana.
        for(int fila=0;fila<5;fila++){
            V ultimo=V.zero;
            for(int i=0;i<11;i++){
                var p=Piso(-10.3f+.311f*i+fila*.17f,-4.53f-.53f*fila+.056f*i);
                if(i%5==0)Tramo(lotes[0],p-U*.07f,p+U*.43f,.029f,.026f,madera,5);
                if(i>0)Tramo(lotes[0],ultimo+U*.31f,p+U*.31f,.012f,.012f,carbon,4);
                var hojas=Tono(0x636137)*Gris(R(.61f,1));
                hojas.a=.5f;
                Cuerpo(lotes[0],p+U*.22f,new V(.185f,.148f,.129f),hojas,i+fila,6,4,.38f);
                Cuerpo(lotes[0],p+U*(.31f+.045f*Cos(i+fila))+D*.105f,new V(.124f,.115f,.105f),
                       hojas*Gris(1.24f),i*3-fila,5,3,.33f);
                ultimo=p;
            }
        }
        for(int i=0;i<260;i++){
            float z=R(-10,26), x=Costa(z)+R(-.69f,1.12f);
            if(Abs(z+2.86f)<1.19f || (z<0&&z>-7&&i%5!=0))continue;
            V p=Piso(x,z);p.y=Max(p.y-.075f,Mar-.22f);
            float r=R(.093f,.39f)*(z>14?1.65f:1);
            Cuerpo(lotes[0],p,new V(1.35f,.93f,1)*r,Tono(0x746655)*Gris(R(.68f,1.12f)),i,6,4,.27f);
        }
        for(int i=0;i<148;i++){
            float x=R(-15,6),z=R(-8.84f,-3.39f);
            if((x>-10.8f&&x<-6&&z>-7.49f)||x>Costa(z)-2.5f||Abs(x-1.96f)<1.96f)continue;
            V p=Piso(x,z);
            for(int j=-2;j<=2;j++)Tramo(lotes[0],p,p+D*j*.037f+U*R(.052f,.179f),.018f,0,Tono(0x8a7347),3);
        }
        for(int j=1;j<4;j++){
            V p=Piso(X-4.92f+3.49f*(j-1),2.1f)+U*1.85f;
            for(int i=0;i<7;i++){
                var g=new Grupo();
                g.Cara(-D-U,D-U,D+U,-D+U,new Color(.29f,.265f,.235f,.21f));
                humo.Add((Montar("Humo",g.Crear(),Sombra),p));
            }
        }
    }

    sealed class Vagon
    {
        public temblequecaravana carro;
        public V posicion;
        public Quaternion rotacion;
        public float separacion;
        public Animator anim;
        public AnimatorUpdateMode modo;
        public bool caminaba;
        public float ritmo;
        public Transform sombra;
        public bool entro;
    }
    void PrepararConvoy(MapaManager mapa)
    {
        // Los modelos de la partida conservan materiales, caballos, carga, cochero y estandarte.
        // Las raíces de gameplay, el nodo final y la lógica de seguidores quedan en su sitio.
        foreach(GameObject raiz in new[]{mapa.goCaravana,mapa.goCaravanafollower1,mapa.goCaravanafollower2,
            mapa.goCaravanafollower3,mapa.goCaravanafollower4,mapa.goCaravanafollower5,mapa.goCaravanafollower6})
        {
            if(!raiz || !raiz.activeInHierarchy)continue;
            foreach(Transform t in raiz.transform)
            {
                if(!t.gameObject.activeInHierarchy || !t.TryGetComponent<temblequecaravana>(out var carro))continue;
                var anim=t.GetComponent<Animator>();
                var g=new Grupo();
                V x=D*.44f,z=F*.79f;
                g.Cara(-x-z,x-z,x+z,-x+z,new Color(.001f,.001f,.001f,.94f));
                if(tren.Count>0){
                    var previo=tren[tren.Count-1];
                    cola+=Max(.66f,V.Distance(previo.carro.transform.position,t.position));
                }
                var v=new Vagon{carro=carro,posicion=t.localPosition,rotacion=t.localRotation,
                    separacion=cola,anim=anim,modo=anim.updateMode,ritmo=anim.speed,caminaba=anim.GetBool("IsWalking"),
                    sombra=Montar("Contacto del carro",g.Crear(),Sombra)};
                tren.Add(v);
                anim.updateMode=AnimatorUpdateMode.UnscaledTime;
                anim.SetBool("IsWalking",true);
            }
        }
        if(tren.Count==0) throw new System.InvalidOperationException("Serria requiere el convoy activo de campaña.");
    }

    void Avanzar(Vagon v,float distancia)
    {
        if(!v.carro||v.entro)return;
        float d=distancia-v.separacion;
        int j=distancias.BinarySearch(d);
        j=Clamp(j<0?~j:j,1,distancias.Count-1);
        V posicion=d<0?Piso(ruta[0].x+d,ruta[0].z):V.Lerp(ruta[j-1],ruta[j],
            InverseLerp(distancias[j-1],distancias[j],d));
        V eje=ruta[Min(j+2,ruta.Count-1)]-ruta[Max(j-3,0)];
        var rot=Quaternion.LookRotation(eje);
        v.carro.transform.SetPositionAndRotation(transform.position+posicion+U*.036f,rot);
        v.sombra.localPosition=posicion+U*.071f;
        v.sombra.localRotation=rot;
        // El fundido sucede bajo la bóveda. Nunca desactivar los objetos del viaje.
        float visible=1-InverseLerp(.06f,.84f,posicion.z);
        v.carro.VisibilidadEnCampamento(visible);
        v.sombra.localScale=V.one*visible;
        if(visible<=0){
            v.entro=true;
            v.anim.SetBool("IsWalking",false);
        }
    }

    bool tieneCamara;
    void PrepararCamara()
    {
        posCamara=camara.transform.localPosition; rotCamara=camara.transform.localRotation;
        fov=camara.fieldOfView;ortografica=camara.orthographic;
        cerca=camara.nearClipPlane;lejos=camara.farClipPlane;
        tieneCamara=true;
        foreach(var control in camara.GetComponents<MonoBehaviour>()){
            if(!control || !control.enabled)continue;
            string nombre=control.GetType().Name;
            if(nombre!="EdgePanCameraZ" && nombre!="CameraObstaculosFader" &&
               nombre!="NieblaGuerraCaravanaRender" && nombre!="PostProcessLayer")continue;
            controles.Add(control);control.enabled=false;
        }
        camara.orthographic=false;camara.fieldOfView=51;
        camara.nearClipPlane=.3f;camara.farClipPlane=170;
    }

    public void Pintar(float tiempo)
    {
        float entrada=1-SmoothStep(0,1,Clamp01(tiempo/Max(.1f,Duracion-.8f)));
        camara.transform.SetPositionAndRotation(transform.position+new V(-5*entrada,11.93f-2.55f*entrada,-21.26f+4.18f*entrada),
            Quaternion.Euler(26+3*entrada,4*entrada,0));
        foreach(var v in tren)Avanzar(v,tiempo*Velocidad);
        AnimarEntrada(tiempo);
        AnimarBrisa(tiempo);
        AnimarDarsena(tiempo);
        AnimarObra(tiempo);
        materiales[0].SetFloat("_Reloj",tiempo);
        if(marcados[0])marcados[0].SetFloat("_Reloj",tiempo);
        foreach(var borde in orlas)foreach(var m in borde)m.SetFloat("_Reloj",tiempo);
        materiales[Agua].SetFloat("_Reloj",tiempo);
        materiales[Horizonte].SetFloat("_Reloj",tiempo);
        materiales[Horizonte].SetFloat("_Entrada",entrada);
        materiales[Sombra].SetFloat("_Reloj",tiempo);
        molino.localRotation=Quaternion.Euler(0,0,-21*tiempo);
        for(int i=0;i<naves.Count;i++){
            var (t,p,giro)=naves[i];
            t.localPosition=p+U*(.043f*Sin(tiempo*1.42f+i))+(i==2?D*1.42f*Sin(tiempo*.089f):V.zero);
            t.localRotation=Quaternion.Euler(0,giro,1.36f*Sin(tiempo*1.8f+i));
            var estela=estelas[i];
            estela.gameObject.SetActive(t.gameObject.activeSelf);
            var posicion=t.localPosition;
            posicion.y=Mar+.071f;
            estela.localPosition=posicion;
        }
        ProyectarSombras();
        for(int i=0;i<humo.Count;i++){
            float f=Repeat(tiempo*.26f+i/7f,1);
            var (t,p)=humo[i];
            t.localPosition=p+U*(1.29f*f)+D*((1.11f+.91f*Brisa(tiempo))*f*f+Sin(i+tiempo)*f*.14f);
            t.localScale=V.one*(Sin(PI*f)*(.28f+.51f*f));
        }
    }

    public void Restaurar()
    {
        if(tieneCamara && camara){
            camara.transform.SetLocalPositionAndRotation(posCamara,rotCamara);
            camara.orthographic=ortografica;camara.fieldOfView=fov;
            camara.nearClipPlane=cerca;camara.farClipPlane=lejos;
            foreach(var b in controles)if(b)b.enabled=true;
        }
        tieneCamara=false;
        foreach(var v in tren){
            if(!v.carro)continue;
            v.carro.transform.SetLocalPositionAndRotation(v.posicion,v.rotacion);
            v.carro.VisibilidadEnCampamento(1);
            if(v.anim){
                v.anim.updateMode=v.modo;
                v.anim.speed=v.ritmo;
                v.anim.SetBool("IsWalking",v.caminaba);
            }
        }
        tren.Clear();
    }
    void OnDestroy()
    {
        Restaurar();
        foreach(var o in recursos)if(o){
            if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
        }
    }
}
