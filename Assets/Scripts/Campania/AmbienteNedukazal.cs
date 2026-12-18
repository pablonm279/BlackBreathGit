using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed partial class AmbienteNedukazal : MonoBehaviour
{
    const string Ruta = "Boveda/";
    readonly List<Object> recursos = new();
    readonly List<Material> materiales = new();
    readonly List<Vector3> sitios = new(); // x, z y radio de exclusión
    readonly List<Vector3> vertices = new();
    readonly List<Vector2> uv = new();
    readonly List<Vector4> datos = new();
    readonly List<int> indices = new();
    readonly List<(Vector3 sitio, int desde, int hasta)> grupos = new();
    readonly HashSet<int> retirados = new();
    Mesh lote;
    GameObject ciudad;
    MapDecorator mapa;
    Bounds area;
    System.Random azar;
    float ataque, tiempo;
    public float IntensidadMasacre => ataque;
    AudioSource ambienteMasacre;
    const float EscalaLampara = .6f;
    int capa;
    float R(float a, float b) => Mathf.Lerp(a,b,(float)azar.NextDouble());

    public static void EvaluarHora(float hora, out float intensidad, out Color color, out Color ambiente)
    {
        // Oscuridad (pedido de Pablo 2026-12-13): en Nedukazal siempre es de noche; se ignora la hora.
        float luz = 0f;
        intensidad = .24f + luz*.32f;
        color = Color.Lerp(new Color(.54f,.65f,.84f),new Color(.85f,.84f,.8f),luz);
        ambiente = Color.Lerp(new Color(.17f,.19f,.24f),new Color(.31f,.33f,.36f),luz);
    }

    public static void PrepararContenedor(GameObject raiz)
    {
        // Mantener el audio y la activación de clima del menú. Sustituir solamente su parte visual.
        foreach(Transform hijo in raiz.transform)
        {
            if(hijo.GetComponent<SunController>()) continue;
            if(hijo.name=="ClimaMasacre")
            {
                foreach(Transform efecto in hijo) efecto.gameObject.SetActive(false);
            }
            else hijo.gameObject.SetActive(false);
        }
    }

    public static void Preparar(AtributosZona z)
    {
        var raiz = z.nedukazalContenedorGameObjects;
        var a = raiz.GetComponent<AmbienteNedukazal>() ?? raiz.AddComponent<AmbienteNedukazal>();
        a.Limpiar();
        var sol = raiz.GetComponentInChildren<SunController>();
        RenderSettings.ambientMode = AmbientMode.Flat;
        if (sol)
        {
            sol.ConfigurarNedukazal();
            sol.SetCampaignHour(CampaignManager.Instance.ObtenerHoraActual());
        }
        var clima = raiz.transform.Find("ClimaMasacre");
        a.ambienteMasacre = clima ? clima.GetComponent<AudioSource>() : null;
        if (a.ambienteMasacre)
        {
            a.ambienteMasacre.priority = 32;
            a.ambienteMasacre.spatialBlend = 0f;
            a.ambienteMasacre.volume = .92f;
        }
        a.Construir(z);
    }

    Material Crear(string shader, string textura, int tipo)
    {
        var m = new Material(Resources.Load<Shader>(Ruta+shader));
        m.mainTexture = Resources.Load<Texture2D>(Ruta+textura);
        m.SetFloat("_Tipo",tipo);
        m.SetFloat("_Norte",area.max.z);
        m.SetVector("_Centro",area.center);
        materiales.Add(m);
        recursos.Add(m);
        return m;
    }

    void Construir(AtributosZona z)
    {
        mapa = z.GetComponent<MapDecorator>();
        azar = new System.Random(mapa.GetReliefSeed() ^ 30981);
        // Semilla aparte: encender o apagar faroles no cambia las ruinas ni los caminos.
        azarFaroles = new System.Random(mapa.GetReliefSeed() ^ 60606);
        area = z.TexturaTerreno.bounds;
        capa = z.TexturaTerreno.gameObject.layer;
        ciudad = new GameObject("Nedukazal • Reino sitiado");
        ciudad.transform.SetParent(transform,true);
        z.TexturaTerreno.sharedMaterial = Crear("Camara","Losas",0);
        z.TexturaTerrenoExtension.sharedMaterial = Crear("Camara","Losas",1);
                var piedra=Crear("Camara","Losas",2);
        var aire=Crear("Velo","Losas",3);
        Vector3? entrada=null;
        foreach(var n in FindObjectsByType<Nodo>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            Reservar(n.transform.position,1.22f);
            if(n.posXNodo==0 && n.posYNodo==0) entrada=n.transform.position;
        }
        int cantidadNodos=sitios.Count;
        foreach(var l in FindObjectsByType<LineRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(l.GetComponent<CaminoMesh>()) Camino(l,.7f,true);

        maciza=piedra;
        humo=aire;
        ConstruirFalla();

        // Galerías monumentales recortadas contra el polvo de la bóveda.
        for(int fila=0;fila<3;fila++)
        {
            float zeta=area.max.z+2+fila*8;
            for(int i=-9;i<=9;i++)
            {
                var p=new Vector3(area.center.x+i*8.6f+fila*3,area.center.y-4,zeta);
                float h=R(15,30);
                if(fila==0 && i%3==1) h=R(4.3f,6);
                Pilar(p,2.9f,h,h<8);
                if(h>8)
                {
                    Bloque(p+Vector3.up*10,8.64f,2.4f,3.4f,0);
                    for(int j=-1;j<=1;j+=2)
                        for(int k=0;k<3;k++)
                            Bloque(p+new Vector3(j*(1.3f+k*.47f),7.3f+k*.9f,0),1.4f,1.04f,2.78f,0,1.35f);
                }
                if(fila==0 && i%3==0) Guardian(p+new Vector3(0,3.79f,-2),1.65f);
            }
        }
        Bloque(area.center+new Vector3(0,-6,44),200,80,3,0);
        Publicar("Bóveda y garganta",piedra);
        Galerias(piedra,entrada);
        int finReservas=sitios.Count;
        // Los guardianes protegen la calzada.
        for(int i=-2;i<=2;i++)
        {
            for(int j=0;j<8;j++)
            {
                var p=Suelo(area.center+new Vector3(i*16+R(-2,2),0,R(8,12)));
                if(!Libre(p,1.86f)) continue;
                int inicio=vertices.Count;
                Guardian(p,1.18f);
                grupos.Add((new Vector3(p.x,p.z,1.7f),inicio,vertices.Count));
                tipos.Add(1);
                Reservar(p,3.75f);
                break;
            }
        }
        for(int i=0;i<210;i++)
        {
            bool borde=i<60;
            float x=R(area.min.x,area.max.x);
            float zeta=borde ? (i%2==0 ? area.max.z-R(1,4) : area.min.z+R(.4f,3)) : R(area.min.z,area.max.z);
            var p=Suelo(new Vector3(x,area.center.y,zeta));
            float radio=borde ? 1.58f : .63f;
            if(!Libre(p,radio) || grupos.Count>=52) continue;
            if(!borde && grupos.Count>34 && !Libre(p,1.6f)) continue;
            int desde=vertices.Count;
            int tipo=borde ? (i%7==0 ? 1:0) : (i%5==0 ? 2:3);
            float w=R(.74f,1.14f);
            if(tipo==1) Guardian(p,w);
            if(tipo==0) Pilar(p-Vector3.up*.18f,w,R(1.2f,3.8f),true);
            if(tipo==2)
            {
                bool farolVivo=azarFaroles.NextDouble()<ChanceFarolEncendido;
                if(!farolVivo) farolesApagados.Add(desde);
                Lampara(p,farolVivo);
            }
            if(tipo!=2)
            {
                for(int k=0;k<(borde?15:7);k++)
                {
                    var q=Suelo(p+new Vector3(R(-radio,radio),0,R(-radio,radio)*.66f));
                    float r=R(.06f,borde?.48f:.32f);
                    Bloque(q-Vector3.up*.045f,r*1.44f,r*R(.5f,1.1f),r,0,.64f,R(-.1f,.1f),R(-80,80));
                }
            }
            Reservar(p,borde?3.6f:2.6f);
            grupos.Add((new Vector3(p.x,p.z,radio),desde,vertices.Count));
            tipos.Add(tipo);
        }
        DistribuirRuinas(cantidadNodos,finReservas,entrada);
        verticesLote=vertices.ToArray();
        lote=Publicar("Vigías, fustes y faroles",piedra);
        SuspenderLamparas();
        mapaLuz=new Texture2D(1024,512,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp};
        recursos.Add(mapaLuz);
        Pintar();
        foreach(var m in materiales) m.SetTexture("_Huellas",mapaLuz);
        for(int i=0;i<920;i++)
        {
            var p=Suelo(new Vector3(R(area.min.x,area.max.x),area.center.y,R(area.min.z,area.max.z)));
            Velo(p+Vector3.up*R(.2f,4),R(.018f,.054f),.05f,0);
        }
        for(int i=0;i<85;i++)
            Velo(area.center+new Vector3(R(-55,55),R(-.5f,1.6f),R(-17,21)),R(7,18),R(1,3),3);

        Publicar("Masacre • exhalación del abismo",aire);
        AplicarClima(CampaignManager.Instance.intTipoClima==9 ? 1 : 0,0);
    }

    // Cada eje protege el labio, las ramas y los escombros de una grieta.
    readonly List<(Vector2 a,Vector2 b,int desde,int pasos)> grietas=new();
    int inicioReserva, cantidadReserva;
    // El mismo margen cubre las bifurcaciones al generar y al revelar rutas.
    const float MargenRamas=1.55f;
    readonly List<Vector4> ramas=new();
    bool revisarFalla;
    Mesh garganta, exhalacion;
    Material humo;
    readonly List<(Vector2 a,Vector2 b,float margen)> rutas = new();
    static Vector2 Plano(Vector3 p) => new Vector2(p.x,p.z);
    static float Distancia2(Vector2 p,Vector2 a,Vector2 b)
    {
        var ab=b-a;
        return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.000001f,ab.sqrMagnitude))).sqrMagnitude;
    }
    static float Cruz(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
    static bool Invade(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float margen)
    {
        if(Mathf.Max(a.x,b.x)+margen<Mathf.Min(c.x,d.x) || Mathf.Max(c.x,d.x)+margen<Mathf.Min(a.x,b.x)
            || Mathf.Max(a.y,b.y)+margen<Mathf.Min(c.y,d.y) || Mathf.Max(c.y,d.y)+margen<Mathf.Min(a.y,b.y)) return false;
        float r=margen*margen;
        if(Distancia2(a,c,d)<r || Distancia2(b,c,d)<r || Distancia2(c,a,b)<r || Distancia2(d,a,b)<r) return true;
        return Cruz(b-a,c-a)*Cruz(b-a,d-a)<0 && Cruz(d-c,a-c)*Cruz(d-c,b-c)<0;
    }
    static Vector2 PuntoRuta(LineRenderer l,int i)
    {
        var p=l.GetPosition(i);
        return Plano(l.useWorldSpace?p:l.transform.TransformPoint(p));
    }
    static float Margen(float ancho) => 1.78f+Mathf.Max(.64f,ancho*1.5f);
    public void ComprobarRuta(LineRenderer l,float ancho)
    {
        if(!isActiveAndEnabled || revisarFalla || l.positionCount<2) return;
        if(falla.Count==0) { revisarFalla=true; return; }
        var p=PuntoRuta(l,0);
        for(int k=1;k<l.positionCount;k++)
        {
            var q=PuntoRuta(l,k);
            foreach(var g in grietas)
                if(Invade(g.a,g.b,p,q,Margen(ancho)+(g.desde==0?MargenRamas:0))) { revisarFalla=true; return; }
            p=q;
        }
    }
    bool CabeGrieta(Vector2 a,Vector2 b)
    {
        float extra=grietas.Count==0?MargenRamas:0;
        if(Mathf.Min(a.y,b.y)<area.min.z+1.8f+extra || Mathf.Max(a.y,b.y)>area.max.z-1.8f-extra ||
           a.x<area.min.x+2 || b.x>area.max.x-2) return false;
        foreach(var r in rutas)
            if(Invade(a,b,r.a,r.b,r.margen+extra)) return false;
        foreach(var g in grietas)
            if(Invade(a,b,g.a,g.b,3.9f+(g.desde==0?MargenRamas:0))) return false;
        return true;
    }

    void UbicarGrietas()
    {
        rutas.Clear();
        float oeste=area.center.x-12,este=area.center.x+12;
        float sur=area.center.z-5, norte=area.center.z+5;
        foreach(var n in FindObjectsByType<Nodo>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var p=Plano(n.transform.position);
            rutas.Add((p,p,2.97f));
            // Incluye nodos inactivos, aunque todavía no se hayan trazado sus conexiones.
            oeste=Mathf.Min(oeste,p.x);
            este=Mathf.Max(este,p.x);
            sur=Mathf.Min(sur,p.y);
            norte=Mathf.Max(norte,p.y);
            if(n.posXNodo==0 && n.posYNodo==0) rutas.Add((new Vector2(area.min.x,p.y),p,2.55f));
        }
        foreach(var camino in FindObjectsByType<CaminoMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var l=camino.GetComponent<LineRenderer>();
            if(!l || l.positionCount<2) continue;
            var a=PuntoRuta(l,0);
            for(int i=1;i<l.positionCount;i++)
            {
                var b=PuntoRuta(l,i);
                rutas.Add((a,b,Margen(camino.GetWidth())));
                a=b;
            }
        }
        // Al descubrir una ruta, conservar las grietas ajenas al cruce en su sitio.
        // Si cruza la principal, volver a buscar un corredor para el conjunto.
        if(grietas.Count>0){
            var anteriores=grietas.ToArray();
            grietas.Clear();
            int desde=0;
            foreach(var g in anteriores){
                if(!CabeGrieta(g.a,g.b)){
                    if(g.desde==0) break;
                    continue;
                }
                grietas.Add((g.a,g.b,desde,g.pasos));
                desde+=g.pasos+1;
            }
            if(grietas.Count>0) return;
        }
        for(int k=0;k<grupos.Count;k++)
        {
            var g=grupos[k];
            if(retirados.Contains(g.desde) || tipos[k]==3) continue;
            var punto=new Vector2(g.sitio.x,g.sitio.y);
            rutas.Add((punto,punto,g.sitio.z+1.55f));
        }
        foreach(var s in soportes)
            if(!s.retirado) rutas.Add((Plano(s.pie),Plano(s.pie),s.radio+1.8f));

        // Garganta longitudinal al fondo de la red. Priorizar el 45 % del terreno.
        for(int recorte=0;recorte<6 && grietas.Count==0;recorte++)
        for(int fila=0;fila<6 && grietas.Count==0;fila++)
        for(int giro=0;giro<3;giro++){
            float largo=area.size.x*.45f*Mathf.Pow(.81f,recorte);
            var radio=new Vector2(largo*.5f,giro==0?.46f:giro==1?-.68f:0);
            var centro=new Vector2((oeste+este)*.5f,norte+5.08f+fila*.94f);
            if(!CabeGrieta(centro-radio,centro+radio)) continue;
            grietas.Add((centro-radio,centro+radio,0,Mathf.CeilToInt(largo*10)));
            break;
        }
        if(grietas.Count==0) return;

        // Los extremos completos de cada fisura quedan fuera del rectángulo
        // de posiciones posibles, sin depender de los caminos ya explorados.
        void Borde(float x,float z,float grados,float largo)
        {
            float giro=grados*Mathf.Deg2Rad;
            for(int i=0;i<25;i++){
                float dx=(i%5-2)*1.04f, dz=(i/5-2)*.68f;
                var centro=new Vector2(x+dx,z+dz);
                var radio=new Vector2(Mathf.Cos(giro),Mathf.Sin(giro))*largo*.5f;
                if(centro.x+radio.x>oeste-2.55f && centro.x-radio.x<este+2.55f &&
                   centro.y+Mathf.Abs(radio.y)>sur-2.55f && centro.y-Mathf.Abs(radio.y)<norte+2.55f) continue;
                if(!CabeGrieta(centro-radio,centro+radio)) continue;
                var anterior=grietas[grietas.Count-1];
                grietas.Add((centro-radio,centro+radio,anterior.desde+anterior.pasos+1,Mathf.CeilToInt(largo*10)));
                return;
            }
        }
        float mitad=area.center.x;
        Borde(mitad-16,sur-4.2f,16,7.3f);
        Borde(mitad-6,sur-4.6f,-76,3.35f);
        Borde(mitad+4,sur-3.4f,-23,2.1f);
        Borde(mitad+14,sur-4.7f,-11,8.1f);
        Borde(oeste-5.6f,norte+1.4f,69,7.9f);
        Borde(este+5.3f,sur+6.6f,-65,9.3f);
        Borde(este+3.9f,norte+4.3f,27,4.1f);
    }

    void ConstruirFalla()
    {
        if(cantidadReserva>0) sitios.RemoveRange(inicioReserva,cantidadReserva);
        cantidadReserva=0;
        falla.Clear(); ramas.Clear();
        revisarFalla=false;
        UbicarGrietas();
        if(grietas.Count==0)
        {
            if(garganta) garganta.Clear();
            if(exhalacion) exhalacion.Clear();
            return;
        }
        var anteriorAzar=azar;
        azar=new System.Random(mapa.GetReliefSeed() ^ 19856);
        foreach(var g in grietas)
            TrazarGrieta(g.a,g.b,g.pasos,g.desde==0?1f:Mathf.Lerp(.46f,.77f,g.pasos/90f));

        for(int i=0;i<bocasZarkil.Length;i++)
        {
            // Salir por las tres bocas anchas, sin cambiar la escala de los trepadores.
            float t=bocasZarkil[i];
            var boca=falla[Mathf.RoundToInt(grietas[0].pasos*t)];
            int sentido=i==1?-1:1;
            // El borde visible es la unión de las manchas de suelo, incluso si
            // el radio del punto justo debajo del Zarkil resulta más chico.
            float Borde(float x)
            {
                float z=boca.z;
                for(int k=0;k<=grietas[0].pasos;k++)
                {
                    var f=falla[k];
                    float dx=f.x-x;
                    float r=f.w*1.10f;
                    if(dx*dx<r*r) z=Mathf.Min(z,f.z-Mathf.Sqrt(r*r-dx*dx));
                }
                return z;
            }
            float centro=boca.x+sentido*.12f*EscalaBrecha*1.13f;
            float brazo=sentido*.48f*EscalaBrecha*1.13f;
            float izq=Borde(centro-brazo),der=Borde(centro+brazo);
            var apoyo=Suelo(new Vector3(boca.x,boca.y,(izq+der)*.5f));
            float sesgo=Mathf.Clamp((der-izq)/(2*EscalaBrecha*1.13f),-.33f,.33f);
            Trepador(apoyo+Vector3.forward*.46f,0,sentido,Postura.Brecha,(i+2)%3/3f,sesgo);
        }

        RamificarGarganta();
        garganta=ActualizarMalla(garganta,"Garganta Zarkil",maciza);
        foreach(var g in grietas){
            bool principal=g.desde==0;
            int cantidad=principal?410:Mathf.Max(18,g.pasos/2);
            for(int i=0;i<cantidad;i++){
                var boca=falla[g.desde+azar.Next(2,g.pasos-1)];
                // Las bocas anchas reúnen el humo. Las motas nacen bajo el borde.
                bool nube=i<cantidad/4;
                if(nube && boca.w<.22f) continue;
                float tam=nube?R(1.12f,2.01f):R(.078f,.154f);
                var p=(Vector3)boca+new Vector3(0,-.055f,boca.w*R(-.43f,.43f));
                Velo(p,tam,tam*(nube?1.38f:R(1.04f,1.96f)),nube?1:2);
            }
        }
        for(int i=0;i<ramas.Count;i+=8)
            Velo((Vector3)ramas[i]-Vector3.up*.04f,.113f,.177f,2);
        // Renovar la reserva también cuando se dibuja una ruta tras generar el mapa.
        inicioReserva=sitios.Count;
        for(int i=0;i<falla.Count;i+=4) Reservar(falla[i],falla[i].w+1.1f);
        for(int i=0;i<ramas.Count;i+=6) Reservar(ramas[i],ramas[i].w+.62f);
        cantidadReserva=sitios.Count-inicioReserva;

        exhalacion=ActualizarMalla(exhalacion,"Ascuas de la garganta",humo);
        azar=anteriorAzar;
    }

    // Progreso sobre el eje, desplazamiento lateral y semiancho en metros.
    // Los quiebres grandes se leen desde la cámara. La semilla rompe los cantos.
    static readonly Vector3[] perfilGarganta={
        new(0,0,.04f),new(.065f,1.33f,.41f),new(.111f,1.67f,.94f),
        new(.154f,.27f,.18f),new(.19f,.51f,.28f),new(.24f,-1.42f,.78f),
        new(.29f,-.94f,.37f),new(.328f,.55f,.19f),new(.36f,.38f,.61f),
        new(.412f,1.99f,.46f),new(.46f,1.07f,1.12f),new(.5f,1.22f,.68f),
        new(.554f,-.67f,.17f),new(.612f,-1.36f,.39f),new(.64f,-.85f,.94f),
        new(.705f,.79f,.31f),new(.74f,.65f,.15f),new(.784f,1.9f,.57f),
        new(.835f,.43f,1.05f),new(.877f,-.76f,.26f),new(.945f,.25f,.58f),
        new(1,1.27f,.04f)
    };

    void RamificarGarganta()
    {
        var g=grietas[0];
        Vector3 eje=new Vector3(g.b.x-g.a.x,0,g.b.y-g.a.y).normalized;
        Vector3 lado=Vector3.Cross(Vector3.up,eje);
        void Rama(float t,float avance,float salida,bool bifurcar)
        {
            Vector3 pie=falla[Mathf.RoundToInt(g.pasos*t)];
            Vector3 inicio=falla[0];
            float baseLateral=Vector3.Dot(pie-inicio,lado);
            float longitud=Mathf.Min(1,(g.b-g.a).magnitude/25);
            Vector3 fin=pie+eje*(avance*longitud)+lado*(salida-baseLateral);
            Vector3 codo=Vector3.Lerp(pie,fin,.48f)+eje*(Mathf.Sign(avance)*.56f);
            void Tramo(Vector3 a,Vector3 b,float ancho,float punta){
                int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.062f);
                for(int j=0;j<n;j++){
                    float u=j/(float)n;
                    float delta=.072f*Mathf.Sin(u*13)+.037f*Mathf.Sin(u*31);
                    Vector3 p=Suelo(Vector3.Lerp(a,b,u)+lado*delta);
                    ramas.Add(new Vector4(p.x,p.y,p.z,Mathf.Lerp(ancho,punta,u)));
                }
            }
            Tramo(pie,codo,.39f,.225f);
            Tramo(codo,fin,.225f,.052f);
            if(bifurcar)Tramo(codo,fin-eje*(Mathf.Sign(avance)*1.5f),.18f,.04f);
        }
        Rama(.111f,2.68f,3.02f,true);
        Rama(.24f,-2.45f,-2.95f,false);
        Rama(.36f,-3.11f,2.71f,true);
        Rama(.46f,-1.47f,-2.22f,false);
        Rama(.5f,3.35f,3.04f,true);
        Rama(.64f,2.84f,-2.9f,true);
        Rama(.784f,-1.96f,2.99f,false);
        Rama(.835f,3.17f,2.85f,true);
        Rama(.945f,1.21f,-1.92f,false);
    }

    static readonly float[] bocasZarkil={.24f,.46f,.835f};

    void TrazarGrieta(Vector2 a,Vector2 b,int pasos,float escala)
    {
        var eje=new Vector3(b.x-a.x,0,b.y-a.y);
        float largo=eje.magnitude;
        var origen=new Vector3(a.x,area.center.y,a.y)+eje*.5f;
        eje.Normalize();

        var lado=Vector3.Cross(Vector3.up,eje);
        // El contorno no depende de cuántos escombros u otras grietas hayan quedado.
        var perfil=new System.Random(mapa.GetReliefSeed() ^ Mathf.RoundToInt(a.x*100) ^ pasos);
        int tramo=1;
        for(int i=0;i<=pasos;i++)
        {
            float t=i/(float)pasos;
            float u=t*largo;
            float curva,ancho;
            if(escala==1){
                while(t>perfilGarganta[tramo].x) tramo++;
                Vector3 izq=perfilGarganta[tramo-1],der=perfilGarganta[tramo];
                var punto=Vector3.Lerp(izq,der,Mathf.InverseLerp(izq.x,der.x,t));
                curva=punto.y+.14f*Mathf.Sin(3.7f*u)+.058f*Mathf.Sin(8.9f*u);
                ancho=punto.z*(1+.14f*Mathf.Sin(4.1f*u));
            }else{
                curva=.34f*Mathf.Sin(u*.83f)+.16f*Mathf.Sin(u*2.1f)+.071f*Mathf.Sin(u*6.4f);
                float punta=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*Mathf.Max(3,largo*.39f));
                ancho=.055f+punta*(.47f+.16f*Mathf.Sin(u*1.34f)+.11f*Mathf.Cos(u*2.17f));
            }
            var p=Suelo(origen+eje*(u-largo*.5f)+lado*(escala*(curva+((float)perfil.NextDouble()-.5f)*.104f)));
            float radio=escala*ancho*(.79f+.36f*(float)perfil.NextDouble());
            if(escala==1 && t>.015f && t<.985f) radio=Mathf.Max(.155f,radio);
            falla.Add(new Vector4(p.x,p.y,p.z,radio));
            if(i%(escala<1?7:5)==0)
            {
                if(escala==1){
                    bool salida=false;
                    foreach(float boca in bocasZarkil)
                        if(Mathf.Abs(t-boca)*largo<.68f) salida=true;
                    if(salida) continue;
                }
                float signo=i%2==0 ? 1:-1;
                var q=Suelo(p+lado*radio*signo);
                float w=escala*R(.13f,.58f)*Mathf.Sqrt(radio);
                if(Libre(q,w*.4f))
                    Bloque(q-Vector3.up*.12f,w*1.4f,w*R(.52f,1.29f),w,0,.56f,R(-.15f,.15f),R(-50,50),w*.43f);
                for(int k=0;k<(escala<1?1:3);k++)
                {
                    var astilla=Suelo(q+lado*signo*R(.09f,.43f)+eje*R(-.3f,.3f));
                    if(!Libre(astilla,.11f)) continue;
                    float tam=R(.05f,.23f);
                    Bloque(astilla-Vector3.up*.032f,tam*1.3f,tam*.69f,tam,0,.56f,0,R(-75,75),tam*.37f);
                }
            }
        }
    }

    Mesh ActualizarMalla(Mesh mesh,string nombre,Material material)
    {
        if(!mesh) return Publicar(nombre,material);
        mesh.Clear();
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,datos);mesh.SetTriangles(indices,0);
        vertices.Clear();uv.Clear();datos.Clear();indices.Clear();
        return mesh;
    }

    readonly List<Vector4> falla=new();
    readonly List<int> tipos=new();
    Texture2D mapaLuz;
    float fase;
    Vector3 Suelo(Vector3 punto) => mapa.TrySampleSurface(punto,out var p,out _) ? p : punto;
    void Reservar(Vector3 p,float radio) => sitios.Add(new Vector3(p.x,p.z,radio));
    bool Libre(Vector3 p,float r)
    {
        foreach(var s in sitios)
            if((p.x-s.x)*(p.x-s.x)+(p.z-s.y)*(p.z-s.y)<(s.z+r)*(s.z+r)) return false;
        return true;
    }

    // R oclusión, G luz cálida, B fractura, A reflejo de la garganta.
    void Pintar()
    {
        Color32[] huellas=new Color32[1024*512];
        void Mancha(float x,float z,float r,int canal,float fuerza)
        {
            float u=(x-area.center.x)*10+512,v=(z-area.center.z)*10+256;
            r*=10;
            for(int y=Mathf.Max(0,(int)(v-r));y<=v+r && y<512;y++)
            for(int j=Mathf.Max(0,(int)(u-r));j<=u+r && j<1024;j++)
            {
                float f=1-((j-u)*(j-u)+(y-v)*(y-v))/(r*r);
                if(f<=0) continue;
                int k=y*1024+j;
                huellas[k][canal]=(byte)Mathf.Max(huellas[k][canal],Mathf.Min(255,f*f*fuerza*255));
            }
        }
        foreach(var f in falla)
        {
            Mancha(f.x,f.z,f.w*1.34f,2,1.45f);
            Mancha(f.x,f.z,f.w*3.6f,3,.85f);
        }
        foreach(var f in ramas){
            Mancha(f.x,f.z,f.w*1.38f,2,1.35f);
            Mancha(f.x,f.z,f.w*2.5f,3,.65f);
        }
        // Ramificaciones finas que siguen las juntas abiertas alrededor de la brecha.
        foreach(var g in grietas)
        for(int i=g.desde+10;i+4<=g.desde+g.pasos;i+=17)
        {
            Vector3 a=falla[i];
            Vector3 lateral=Vector3.Cross(Vector3.up,((Vector3)falla[i+4]-a).normalized)*((i-g.desde)%2==0?1:-1);
            for(int j=0;j<17;j++)
            {
                var q=a+lateral*(j*.055f)+Vector3.forward*(Mathf.Sin(j*.37f+i-g.desde)*.12f+j*.009f);
                Mancha(q.x,q.z,.17f-j*.006f,2,.72f);
                Mancha(q.x,q.z,.54f-j*.009f,3,.32f);
            }
        }
        for(int i=0;i<grupos.Count;i++)
        {
            var g=grupos[i];
            if(retirados.Contains(g.desde)) continue;
            var s=g.sitio;
            Mancha(s.x,s.y,s.z*1.65f,0,.9f);
            if(tipos[i]==2 && !farolesApagados.Contains(g.desde)) Mancha(s.x,s.y,1.91f,1,.55f);
        }
        foreach(var columna in soportes)
        {
            if(columna.retirado) continue;
            var p=columna.pie;
            Mancha(p.x,p.z,2.45f,0,1.22f);
            for(int i=1;i<=8;i++) Mancha(p.x+i*.34f,p.z+i*.17f,1.57f,0,.74f-i*.072f);
        }
        // Las arañas del techo son decoración: no tiñen el suelo.
        mapaLuz.SetPixels32(huellas);
        mapaLuz.Apply(false);
    }

    // Los faroles encendidos son sólo decoración: la oscuridad la abre únicamente la caravana.
    const double ChanceFarolEncendido=.6;
    readonly HashSet<int> farolesApagados=new();
    System.Random azarFaroles;

    sealed class Soporte
    {
        public Vector3 pie;
        public float radio, fundido;
        public MeshRenderer modelo;
        public bool retirado, encendida;
        public Vector4 suspension;
        public MeshRenderer halo;
    }
    readonly List<Soporte> soportes = new();
    MaterialPropertyBlock propiedades;
    Material maciza, difusa;
    Camera camara;
    static readonly int Fundido = Shader.PropertyToID("_Fundido");

    void Galerias(Material piedra,Vector3? entrada)
    {
        propiedades ??= new MaterialPropertyBlock();
        maciza=piedra;
        difusa=Crear("Camara","Losas",2);
        difusa.renderQueue=2980;
        difusa.SetInt("_Escribir",0);
        difusa.SetInt("_Recorte",2);

        // Tres crujías transversales. Corregir el emplazamiento antes que invadir una ruta.
        for(int fila=0;fila<3;fila++)
        for(int tramo=-3;tramo<=3;tramo++)
        {
            float x=area.center.x+tramo*13.1f+(fila==1 ? 5.4f : -1.5f);
            float z=area.center.z+(fila-1)*11.8f;
            float w=fila==0 ? 1.26f : 1.53f;
            for(int intento=0;intento<18;intento++)
            {
                var p=new Vector3(x+R(-1,1)*(intento==0?.4f:3.5f),area.center.y,
                    z+R(-1,1)*(intento==0?.6f:3.6f));
                // La línea de intro se crea después. Dejar libre desde el borde izquierdo
                // hasta el nodo inicial, contando el zócalo y el ancho de los carros.
                float margen=w*.835f+1.15f;
                if(entrada is Vector3 origen && p.x<=origen.x+margen && Mathf.Abs(p.z-origen.z)<margen)
                    p.z=origen.z-margen;
                p=Suelo(p);
                if(!area.Contains(p) || p.x<area.min.x+1.7f || p.x>area.max.x-1.7f || !Libre(p,w*.91f)) continue;
                bool intruso=(soportes.Count%4)==1;
                Fuste(p,w);
                // Estandartes en una minoría de pilares, fuera de los que ocupan los Zarkil.
                if(!intruso && soportes.Count%5==2)
                {
                    var ancla=p+Vector3.up*3.77f+Vector3.back*w*.63f;
                    Bloque(ancla,.98f,.053f,.08f,1);
                    Velo(ancla-Vector3.up*1.04f,.74f,2.08f,12);
                }
                if(intruso) Trepador(p,w,tramo%2==0?1:-1,(Postura)((soportes.Count/4)%3));
                // Perfil de desenfoque de la columna, sin escribir profundidad durante la transición.
                Velo(p+Vector3.up*10,w*2.75f,22,11);
                Publicar(intruso?"Pilar • Zarkil":"Pilar • galería",piedra);
                var r=ciudad.transform.GetChild(ciudad.transform.childCount-1).GetComponent<MeshRenderer>();
                soportes.Add(new Soporte{pie=p,radio=w*.88f,modelo=r});
                Reservar(p,3.1f);
                break;
            }
        }
        // Nervios por debajo de la roca de la bóveda.
        foreach(var s in soportes)
        {
            var p=s.pie+Vector3.up*16;
            Bloque(p,15.2f,1.55f,1.9f,0);
            Bloque(p,1.9f,1.55f,14.8f,0);
        }
        Bloque(area.center+Vector3.up*17,142,4,64,4);
        Publicar("Nervios de la bóveda",piedra);
    }

    void Fuste(Vector3 p,float w)
    {
        void Anillo(float y,float ancho,float alto,int mat=0,float fin=1)
            => Bloque(p+Vector3.up*y,w*ancho,alto,w*ancho,mat,fin);
        Anillo(-.46f,1.67f,.66f,0,.97f);
        Anillo(.2f,1.54f,.095f,1,.94f);
        Anillo(.295f,1.46f,.21f,0,.85f);
        Anillo(.505f,1.25f,.55f,0,.96f);
        Anillo(1.055f,1.32f,.11f,0,.97f);
        Anillo(1.165f,1.19f,.065f,1);
        Anillo(1.23f,1.19f,.19f,0,.83f);
        for(int k=0;k<10;k++)
        {
            float y=1.42f+1.29f*k;
            Anillo(y,.98f,1.264f,0,.994f);
            Anillo(y+1.264f,.949f,.026f,4);
            if(k==2 || k==6)
            {
                Anillo(y-.16f,1.07f,.32f,0);
                Anillo(y-.042f,1.087f,.084f,1);
            }
        }
        for(int j=0;j<8;j++)
        {
            var rot=Quaternion.Euler(0,j*45,0);
            var radial=rot*Vector3.back;
            var centro=p+radial*w*.505f;
            for(int lado=-1;lado<=1;lado+=2)
            {
                var flauta=centro+rot*Vector3.right*(lado*w*.103f);
                Bloque(flauta+Vector3.up*1.33f,.112f*w,12.97f,.092f*w,0,.98f,0,j*45);
                Bloque(flauta+Vector3.up*1.33f,.13f*w,.42f,.12f*w,1,.36f,0,j*45);
                var punta=centro+radial*.038f+Vector3.up*2.35f;
                var codo=punta+rot*Vector3.right*(lado*w*.088f)+Vector3.up*.33f;
                Tramo(punta,codo,.022f,.032f,1);
                Tramo(codo,punta+Vector3.up*.66f,.032f,.018f,1);
            }
            Bloque(centro+Vector3.up*13.7f,.26f*w,2.36f,.25f*w,0,3.15f,0,j*45);
        }
        Anillo(14.31f,1.14f,.4f,1,1.12f);
        Anillo(14.71f,1.35f,1.38f,0,2.44f);
    }

    // Secciones orientadas entre articulaciones. El último atributo pondera la respiración
    // para mantener las garras en contacto con la piedra.
    void Tramo(Vector3 a,Vector3 b,float r0,float r1,int mat,float movimiento=0,float fondo=1,float? apoyoFinal=null)
    {
        int inicio=vertices.Count;
        var eje=(b-a).normalized;
        var u=Vector3.Cross(eje,Mathf.Abs(eje.z)<.95f?Vector3.forward:Vector3.up).normalized;
        var v=Vector3.Cross(eje,u);
        for(int k=0;k<2;k++)
        for(int j=0;j<10;j++)
        {
            float angulo=j*Mathf.PI*.2f;
            var n=u*Mathf.Cos(angulo)+v*(Mathf.Sin(angulo)*fondo);
            vertices.Add((k==0?a:b)+n*(k==0?r0:r1));
            datos.Add(new Vector4(mat,1,fase,k==0?movimiento:apoyoFinal??movimiento));
            uv.Add(Vector2.zero);
        }
        for(int j=0;j<10;j++)
        {
            int x=inicio+j, y=inicio+(j+1)%10;
            Tri(x,y,x+10);Tri(y,y+10,x+10);
            if(j>0 && j<9){Tri(inicio,y,x);Tri(inicio+10,x+10,y+10);}
        }
    }

    const float EscalaZarkil=.20f;
    const float EscalaBrecha=.49f;
    enum Postura { Ascenso, Lateral, Descenso, Suspendido, Invertido, Brecha }
    readonly List<Soporte> lamparas=new();
    static readonly int Suspension=Shader.PropertyToID("_Suspension");

    // Los dos discos se expanden en pantalla sólo lo indispensable para que no se fundan.
    void Ojo(Vector3 centro,int lado,int tipo)
    {
        int k=vertices.Count;
        for(int j=0;j<4;j++)
        {
            vertices.Add(centro);
            uv.Add(new Vector2(j%2,j/2));
            datos.Add(new Vector4(tipo,lado,fase,1));
        }
        Tri(k,k+2,k+1);Tri(k+1,k+2,k+3);
    }

    void SuspenderLamparas()
    {
        // Semilla independiente para conservar las ruinas y caminos de las partidas existentes.
        var anterior=azar;
        azar=new System.Random(mapa.GetReliefSeed()^7043);
        for(int i=0;i<5;i++)
        {
            var baseLuz=area.center+new Vector3((i-2)*16.8f-4,0,i%2==0 ? -2.15f:1.3f);
            float mejor=-1;
            Vector3 lugar=baseLuz;
            for(int j=0;j<13;j++)
            {
                var q=baseLuz+new Vector3((j%2==0?1:-1)*((j+1)/2)*.68f,0,0);
                float margen=10;
                foreach(var columna in soportes)
                {
                    var delta=q-columna.pie;
                    // Las columnas próximas a la cámara también pueden ocultar la linterna.
                    margen=Mathf.Min(margen,Mathf.Abs(delta.x)+.38f*Mathf.Abs(delta.z)-columna.radio);
                }
                margen-=.21f*Mathf.Abs(q.x-baseLuz.x);
                if(margen>mejor) { lugar=q; mejor=margen; }
            }
            var centro=Suelo(lugar)+Vector3.up*(i%2==0?3.85f:4.55f);
            bool viva=true; // Arañas: siempre encendidas, sólo decoración (2026-12-13). Antes i%2==0.
            bool acecho=i==1 || i==2 || i==4;
            float cota=area.center.y+17.42f;
            var anilla=centro+Vector3.up*(1.63f*EscalaLampara);
            Cadena(anilla,new Vector3(centro.x,cota,centro.z),.105f*EscalaLampara);
            int inicioFarol=vertices.Count;
            Farol(centro,viva);
            for(int v=inicioFarol;v<vertices.Count;v++)
                vertices[v]=centro+(vertices[v]-centro)*EscalaLampara;
            if(acecho)
            {
                bool invertido=i==1;
                int lado=i==4?-1:1;
                var enganche=centro+new Vector3(.56f*lado,-.28f,-.56f)*EscalaLampara;
                Trepador(enganche,0,lado,invertido?Postura.Invertido:Postura.Suspendido);
            }
            string nombre="Lámpara • "+(viva?"encendida":"apagada")+(acecho?" • Zarkil":"");
            var m=Publicar(nombre,maciza);
            var r=ciudad.transform.GetChild(ciudad.transform.childCount-1).GetComponent<MeshRenderer>();
            var limites=m.bounds; limites.Expand(.65f); m.bounds=limites;
            var s=new Soporte{pie=centro-Vector3.up*(1.25f*EscalaLampara), radio=1.26f*EscalaLampara, modelo=r,
                suspension=new Vector4(centro.x,cota,centro.z,1+i*2.31f), encendida=viva};
            if(viva)
            {
                Velo(centro+(Vector3.back*.78f+Vector3.up*.19f)*EscalaLampara,2.6f,2.6f,4);
                Publicar("Resplandor suspendido",humo);
                s.halo=ciudad.transform.GetChild(ciudad.transform.childCount-1).GetComponent<MeshRenderer>();
            }
            lamparas.Add(s);
            AplicarFundido(s);
        }
        azar=anterior;
    }

    // Eslabones ovalados intercalados. Cada aro comparte los vértices de su sección.
    void Cadena(Vector3 a,Vector3 b,float radio)
    {
        var eje=(b-a).normalized;
        var u=Vector3.Cross(eje,Mathf.Abs(eje.z)<.95f?Vector3.forward:Vector3.right).normalized;
        var v=Vector3.Cross(eje,u);
        int cantidad=Mathf.Max(1,Mathf.RoundToInt(Vector3.Distance(a,b)/(radio*2.36f)));
        const int lados=10,perfil=4;
        for(int k=0;k<=cantidad;k++)
        {
            var centro=Vector3.Lerp(a,b,k/(float)cantidad);
            float giro=.44f+k*Mathf.PI*.5f;
            var lateral=u*Mathf.Cos(giro)+v*Mathf.Sin(giro);
            var cara=Vector3.Cross(eje,lateral);
            int inicio=vertices.Count;
            for(int j=0;j<lados;j++)
            {
                float t=j*2*Mathf.PI/lados;
                var p=centro+radio*(eje*(1.51f*Mathf.Cos(t))+lateral*(.86f*Mathf.Sin(t)));
                var n=(eje*Mathf.Cos(t)+lateral*(1.75f*Mathf.Sin(t))).normalized;
                for(int h=0;h<perfil;h++)
                {
                    float f=h*2*Mathf.PI/perfil;
                    vertices.Add(p+radio*.315f*(n*Mathf.Cos(f)+cara*Mathf.Sin(f)));
                    datos.Add(new Vector4(13,1,0,0));
                    uv.Add(Vector2.zero);
                    int x=inicio+j*perfil, y=inicio+((j+1)%lados)*perfil, sig=(h+1)%perfil;
                    Tri(x+h,y+h,x+sig); Tri(x+sig,y+h,y+sig);
                }
            }
        }
    }

    void Farol(Vector3 p,bool viva)
    {
        void Aro(float y,float w,float h,int mat,float fin=1)
            => Bloque(p+Vector3.up*y,w,h,w,mat,fin);
        // Linterna octogonal de hierro ennegrecido con doble cornisa de bronce.
        Aro(-.96f,.055f,.34f,1,5);
        Aro(-.63f,.29f,.32f,13,4.7f);
        Aro(-.32f,1.53f,.085f,1);
        Aro(-.235f,1.47f,.11f,13,.81f);
        Aro(-.125f,1.12f,.64f,viva?14:4,1.1f);
        Aro(.51f,1.51f,.08f,1);
        Aro(.59f,1.6f,.15f,13,.85f);
        Aro(.74f,1.33f,.22f,13,.52f);
        Aro(.952f,.65f,.057f,1);
        Aro(1,.33f,.41f,13,.42f);
        Aro(1.39f,.27f,.24f,1,.61f);
        for(int j=0;j<8;j++)
        {
            var dir=Quaternion.Euler(0,45*j,0)*Vector3.forward;
            var lado=Vector3.Cross(Vector3.up,dir);
            var borde=p+dir*.77f;
            var inicio=borde-Vector3.up*.28f;
            var alto=borde+Vector3.up*.6f;
            Tramo(inicio,alto,.047f,.064f,13);
            Tramo(alto,alto+Vector3.up*.36f+dir*.1f,.085f,.003f,1);
            Tramo(inicio,inicio-Vector3.up*.26f,.057f,.003f,1);
            var joya=borde+Vector3.up*.16f;
            for(int k=-1;k<=1;k+=2)
            {
                var medio=joya+lado*k*.134f;
                Tramo(joya-Vector3.up*.28f,medio,.023f,.019f,1);
                Tramo(medio,joya+Vector3.up*.28f,.019f,.023f,1);
            }
            if(j%2==1) Cadena(alto, p+Vector3.up*1.59f,.045f);
            if(j%2==0)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    var nervio=p+dir*.635f+lado*(k*.248f);
                    Tramo(nervio-Vector3.up*.15f,nervio+Vector3.up*.51f,.018f,.014f,13);
                    Tramo(nervio+Vector3.up*.32f,nervio+Vector3.up*.54f-lado*(k*.158f),.021f,.014f,1);
                }
            }
        }
    }

    void AplicarFundido(Soporte s)
    {
        propiedades.SetFloat(Fundido,s.fundido);
        propiedades.SetVector(Suspension,s.suspension);
        s.modelo.SetPropertyBlock(propiedades);
        if(s.halo) s.halo.SetPropertyBlock(propiedades);
    }


    void Trepador(Vector3 p,float w,int sentido,Postura pose,float desfase=0,float sesgoManos=0)
    {
        bool brecha=pose==Postura.Brecha;
        fase=brecha?desfase:R(0,6.28f);
        int inicio=vertices.Count;
        bool colgado=pose==Postura.Suspendido || pose==Postura.Invertido;
        float giro=pose==Postura.Lateral?76*sentido:pose==Postura.Descenso?152*sentido:
            pose==Postura.Invertido?173:pose==Postura.Suspendido?-22*sentido:0;
        var rot=Quaternion.AngleAxis(giro,Vector3.forward);
        float flexion=Mathf.Sin(fase)*.15f;
        var origen=colgado||brecha?p:p+new Vector3(sentido*w*.19f,R(2.45f,3.62f),-w*.55f);
        Vector3 anclaje=origen;
        Vector3 P(float x,float y,float z)=>origen+new Vector3(x*sentido,y,z)*1.13f;
        Vector3 Apoyo(float x,float y)=>P(x,y,-.03f);
        void Parte(Vector3 a,Vector3 b,float r,float s,float respiracion=0)
            => Tramo(a,b,r,s,brecha?6:8,respiracion);
        var cadera=P(-.13f,-.34f,-.16f);
        var pecho=P(.09f,.24f,-.34f);
        Parte(cadera,P(-.06f,-.12f,-.24f),.18f,.13f,.14f);
        Parte(P(-.06f,-.12f,-.24f),pecho,.13f,.31f,.35f);
        Parte(pecho,P(.15f,.36f,-.48f),.24f,.14f,.62f);
        // Cráneo inclinado hacia la ruta, mandíbula, arcos superciliares y cuernos curvos.
        Parte(P(.16f,.09f,-.64f),P(.16f,.31f,-.57f),.09f,.193f,1);
        Parte(P(.16f,.31f,-.57f),P(.16f,.47f,-.51f),.193f,.123f,1);
        for(int j=-1;j<=1;j+=2)
        {
            // Pómulos, maxilar y placas que se solapan sobre las costillas.
            Parte(P(.16f+.13f*j,.26f,-.678f),P(.16f+.061f*j,.134f,-.711f),.04f,.024f,1);
            Parte(P(.16f+.064f*j,.153f,-.72f),P(.16f+.046f*j,.086f,-.73f),.017f,.001f,1);
            Parte(P(.16f+.09f*j,.433f,-.604f),P(.16f+.018f*j,.295f,-.747f),.046f,.023f,1);
            for(int k=0;k<4;k++)
            {
                var centro=P(.07f-k*.026f,.215f-k*.076f,-.535f+k*.052f);
                var extremo=P(.07f-k*.026f+(.23f-k*.032f)*j,.14f-k*.074f,-.398f+k*.032f);
                Parte(centro,extremo,.045f,.024f,.36f);
            }
            var sien=P(.16f+.121f*j,.39f,-.51f);
            var cuerno=P(.16f+.21f*j,.58f,-.48f);
            Parte(sien,cuerno,.079f,.04f,1);
            Parte(cuerno,P(.16f+.19f*j,.77f,-.42f),.04f,.003f,1);
            Parte(sien,P(.16f+.31f*j,.45f,-.38f),.067f,.002f,1);
            Ojo(P(.16f+.077f*j,brecha?.305f:.281f,brecha?-.823f:-.761f),j*sentido,brecha?7:9);
            Parte(P(.16f+.015f*j,.301f,-.737f),P(.16f+.145f*j,.36f,-.665f),.038f,.022f,1);
            var hombro=P(.09f+.32f*j,.21f,-.29f);
            var codo=j<0 ? P(-.54f,.39f+flexion,-.32f):P(.64f,-.17f-flexion,-.43f);
            var mano=j<0 ? Apoyo(-.16f,.84f+flexion):Apoyo(.34f,-.51f-flexion);
            if(brecha)
            {
                // Peso de apoyo por articulación. La mano llega al labio antes
                // de que el cuerpo se incorpore y queda plantada mientras mira.
                codo=P(.05f+j*.64f,.22f+j*.13f,-.49f);
                mano=P(.12f+j*.48f,-.31f,-.93f+j*sesgoManos);
                Parte(pecho,hombro,.19f,.146f,.37f);
                Tramo(hombro,codo,.137f,.085f,6,0,apoyoFinal:-.46f);
                Tramo(codo,mano,.112f,.063f,6,-.46f,apoyoFinal:-1);
                Parte(hombro,hombro+new Vector3(j*sentido*.09f,.24f,0),.073f,.002f);
                Parte(codo,codo+new Vector3(.084f*j*sentido,.16f,-.045f),.056f,.003f,-.46f);
                Parte(mano,mano+Vector3.back*.066f,.078f,.062f,-1);
                for(int k=-1;k<=1;k++){
                    var garra=mano+new Vector3(k*.087f,-.016f,-.126f);
                    Parte(mano,garra,.035f,.021f,-1);
                    Parte(garra,garra+new Vector3(0,-.067f,-.05f),.021f,.002f,-1);
                }
                var muslo=P(-.14f+j*.35f,-.17f,-.24f);
                Parte(cadera,muslo,.14f,.079f);
                Parte(muslo,P(-.19f+j*.39f,-.63f,-.12f),.082f,.048f);
                Parte(muslo,muslo+Vector3.back*.09f,.078f,.035f);
                continue;
            }
            if(pose==Postura.Lateral)
            {
                codo=P(j*.54f,.31f+j*.18f,-.34f);
                mano=P(j*.48f,j<0?.72f:.58f,-.03f);
            }
            if(pose==Postura.Suspendido)
            {
                codo=j<0?P(-.44f,.55f,-.26f):P(.64f,-.19f,-.51f);
                mano=j<0?P(-.29f,.99f,-.12f):P(.66f,-.62f,-.6f);
                if(j<0) anclaje=mano;
            }
            if(pose==Postura.Invertido)
            {
                codo=P(.12f+j*.53f,.37f,-.41f);
                mano=P(.24f+j*.52f,.81f,-.54f);
            }
            Parte(pecho,hombro,.19f,.146f,.37f);
            Parte(hombro,codo,.133f,.075f,.18f);
            var musculo=Vector3.Lerp(hombro,codo,.56f)+Vector3.back*.045f;
            Parte(hombro,musculo,.082f,.119f,.18f);
            Parte(musculo,codo,.119f,.065f,.11f);
            var antebrazo=Vector3.Lerp(codo,mano,.34f);
            Parte(codo,antebrazo,.075f,.112f);
            Parte(antebrazo,mano,.112f,.045f);
            Parte(mano,mano+Vector3.up*(-j*.055f),.052f,.073f);
            Parte(codo, codo+new Vector3(.084f*j*sentido,.16f,-.045f),.056f,.003f);
            Parte(hombro,hombro+new Vector3(j*sentido*.09f,.24f,0),.073f,.002f,.32f);
            var rodilla=j<0 ? P(-.51f,-.21f-flexion,-.41f):P(.32f,-.59f+flexion,-.34f);
            var pie=j<0 ? Apoyo(-.28f,-.72f-flexion):Apoyo(.19f,-.99f+flexion);
            if(pose==Postura.Invertido)
            {
                pie=j<0?P(-.17f,-1.1f,-.12f):P(-.04f,-1.1f,-.12f);
                rodilla=P(-.05f+j*.39f,-.71f,-.42f);
                if(j<0) anclaje=pie;
            }
            if(pose==Postura.Suspendido)
            {
                rodilla=P(-.12f+j*.34f,j<0?-.68f:-.41f,-.49f);
                pie=P(j<0?-.67f:.06f,j<0?-1.02f:-.86f,-.16f);
            }
            Parte(cadera,rodilla,.142f,.085f);
            var talon=Vector3.Lerp(rodilla,pie,.7f)+Vector3.back*.12f;
            Parte(rodilla,talon,.098f,.057f);
            Parte(talon,pie,.057f,.078f);
            Parte(rodilla,rodilla+Vector3.back*.102f,.082f,.04f);
            for(int k=-1;k<=1;k++)
            {
                var garra=mano+new Vector3(k*.075f,-j*.18f,-.028f);
                Parte(mano,garra,.033f,.018f);
                Parte(garra,garra+new Vector3(0,-j*.045f,.113f),.018f,.002f);
                Parte(pie,pie+new Vector3(k*.06f,-.155f,.056f),.029f,.003f);
            }
        }
        for(int v=inicio;v<vertices.Count;v++)
            vertices[v]=origen+rot*((vertices[v]-anclaje)*(brecha?EscalaBrecha:EscalaZarkil));
    }

    void LateUpdate()
    {
        var campania=CampaignManager.Instance;
        if(!campania || !campania.scMapaManager) return;
        var carro=campania.scMapaManager.goCaravana;
        if(!carro) return;
        if(!camara || !camara.isActiveAndEnabled) camara=Camera.main;
        if(camara && ciudad && (derrumbe != null || campania.intTipoClima == CampaignManager.ClimaDerrumbe))
            ActualizarDerrumbe(camara, campania, Time.deltaTime);
        if(camara) Visibilidad(camara,carro.transform.position+Vector3.up*.65f,Time.unscaledDeltaTime);
    }

    void Visibilidad(Camera vista,Vector3 objetivo,float dt)
    {
        var rayo=vista.ScreenPointToRay(vista.WorldToScreenPoint(objetivo));
        var origen=rayo.origin;
        var v=objetivo-origen;
        float largo=Mathf.Max(.001f,v.x*v.x+v.z*v.z);
        for(int i=0;i<soportes.Count+lamparas.Count;i++)
        {
            var s=i<soportes.Count ? soportes[i] : lamparas[i-soportes.Count];
            if(s.retirado) continue;
            var a=s.pie-origen;
            float t=(a.x*v.x+a.z*v.z)/largo;
            float distancia=new Vector2(a.x-t*v.x,a.z-t*v.z).magnitude;
            float y=t*v.y-a.y;
            float cruce=t>0 && t<1 && y>-.6f && y<17 ?
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(s.radio+.44f,s.radio+1.63f,distancia)):0;
            float cerca=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,4.6f,new Vector2(a.x,a.z).magnitude));
            float meta=Mathf.Max(cruce,cerca);
            float f=Mathf.MoveTowards(s.fundido,meta,dt*(meta>s.fundido?8:3.8f));
            if(f==s.fundido) continue;
            if(f==0 || s.fundido==0) s.modelo.sharedMaterial=f==0 ? maciza:difusa;
            s.fundido=f;
            AplicarFundido(s);
        }
    }


    void Pilar(Vector3 p,float w,float h,bool roto)
    {
        Bloque(p,w*1.68f,.37f,w*1.68f,0,.9f);
        Bloque(p+Vector3.up*.37f,w*1.32f,.16f,w*1.32f,1,.92f);
        Bloque(p+Vector3.up*.53f,w*1.2f,.22f,w*1.2f,0,.85f);
        float alto=(h-.75f)/4;
        for(int k=0;k<4;k++)
            Bloque(p+Vector3.up*(.75f+alto*k),w,alto*.995f,w,0,.97f,0,0,roto && k==3?.28f:0);
        for(int j=-1;j<=1;j+=2)
            Bloque(p+new Vector3(j*w*.33f,.74f,-.47f*w),w*.11f,(h-.76f)*.82f,w*.13f,0);
        if(h>2) Bloque(p+Vector3.up*1.06f,w*1.05f,.047f,w*1.05f,1);
    }
    void Guardian(Vector3 p,float w)
    {
        void Pieza(float x,float y,float z,float a,float h,float b,int c=0,float final=1,float sesgo=0)
            => Bloque(p+new Vector3(x,y,z)*w,a*w,h*w,b*w,c,final,sesgo*w);
        Pieza(0,-.2f,0,2,.54f,1.6f,0,.87f);
        Pieza(0,.32f,0,1.65f,.11f,1.3f,1);
        Pieza(0,.42f,0,1.46f,.51f,1.15f,0,.85f);
        Pieza(0,.93f,0,1.18f,1.6f,.95f,0,.62f);
        Pieza(0,2.4f,0,.74f,.8f,.65f,0,1.43f);
        Pieza(0,3.19f,-.08f,.59f,.64f,.64f,0,.76f);
        Pieza(0,3.31f,-.4f,.35f,.31f,.09f,4,.82f);
        Pieza(0,3.63f,-.09f,.58f,.084f,.65f,1);
        // Visera, pliegues de la túnica y eslabones del collar ceremonial.
        Pieza(0,3.61f,-.408f,.46f,.07f,.135f,1);
        Pieza(0,3.33f,-.449f,.064f,.3f,.063f,1);
        for(int k=-3;k<=3;k++)
        {
            Pieza(k*.133f,.948f,-.46f,.074f,1.27f,.098f,0,.52f,-k*.036f);
            Pieza(k*.101f,2.91f+Mathf.Abs(k)*.058f,-.459f,.095f,.09f,.067f,1,.84f);
        }
        Pieza(0,3.05f,-.43f,.27f,.23f,.16f,1,.58f);
        for(int j=-1;j<=1;j+=2)
        {
            Pieza(.43f*j,2.77f,0,.57f,.43f,.91f,0,.73f);
            Pieza(.46f*j,2.17f,-.21f,.33f,.71f,.57f,0,1.3f,.12f*j);
            Pieza(.14f*j,2.16f,-.47f,.27f,.32f,.36f,0,1.08f,.3f*j);
            Pieza(.18f*j,3.7f,-.11f,.1f,.23f,.33f,1,.43f);
            Pieza(.33f*j,.95f,-.43f,.15f,1.29f,.14f,0,.61f,-j*.14f);
        }
    }
    void Lampara(Vector3 p,bool encendida)
    {
        Bloque(p-Vector3.up*.13f,.44f,.33f,.44f,0,.73f);
        Bloque(p+Vector3.up*.19f,.23f,.47f,.23f,0,.75f);
        Bloque(p+Vector3.up*.23f,.28f,.055f,.28f,1,.95f);
        Bloque(p+Vector3.up*.58f,.228f,.06f,.228f,1,1.24f);
        Bloque(p+Vector3.up*1.24f,.09f,.16f,.09f,1,.12f);
        Bloque(p+Vector3.up*.93f,.275f,.025f,.275f,4);
        Bloque(p+Vector3.up*.65f,.32f,.12f,.32f,1,1.32f);
        Bloque(p+Vector3.up*.76f,.226f,.31f,.226f,encendida?3:4,.92f);
        Bloque(p+Vector3.up*1.06f,.42f,.22f,.42f,1,.18f);
        for(int j=-1;j<=1;j+=2)
            Bloque(p+new Vector3(.105f*j,.75f,-.096f),.04f,.33f,.04f,4);
    }
    static readonly Vector2[] Perfil={new(-.32f,-.5f),new(.32f,-.5f),new(.5f,-.32f),new(.5f,.32f),
        new(.32f,.5f),new(-.32f,.5f),new(-.5f,.32f),new(-.5f,-.32f)};
    void Bloque(Vector3 p,float w,float h,float fondo,int material,float escala=1,float sesgo=0,float giro=0,float rotura=0)
    {
        int k=vertices.Count;
        var rot=Quaternion.Euler(0,giro,0);
        float tono=R(.78f,1.16f);
        for(int j=0;j<16;j++)
        {
            var v=Perfil[j%8];
            float e=j<8?1:escala;
            vertices.Add(p+rot*new Vector3(v.x*w*e+(j<8?0:sesgo),j<8?0:h+rotura*(v.x+R(-.4f,.4f)),v.y*fondo*e));
            datos.Add(new Vector4(material,tono,fase,j/8));
            uv.Add(v);
        }
        for(int j=0;j<8;j++)
        {
            int a=k+j,b=k+(j+1)%8;
            Tri(a,a+8,b); Tri(b,a+8,b+8);
            if(j>0 && j<7) Tri(k+8,b+8,a+8);
        }
    }
    void Tri(int a,int b,int c){ indices.Add(a);indices.Add(b);indices.Add(c); }
    void Velo(Vector3 p,float w,float h,int tipo)
    {
        int k=vertices.Count;
        float f=R(0,100);
        for(int j=0;j<4;j++)
        {
            vertices.Add(p+new Vector3((j%2-.5f)*w,(j/2-.5f)*h,0));
            uv.Add(new Vector2(j%2,j/2));
            datos.Add(new Vector4(tipo,f,0,0));
        }
        Tri(k,k+2,k+1);Tri(k+1,k+2,k+3);
    }
    Mesh Publicar(string nombre,Material m)
    {
        var go=new GameObject(nombre){layer=capa};
        go.transform.SetParent(ciudad.transform,true);
        var mesh=new Mesh {name=nombre,indexFormat=IndexFormat.UInt32};
        recursos.Add(mesh);
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,datos);mesh.SetTriangles(indices,0);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=m;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        vertices.Clear(); uv.Clear(); datos.Clear(); indices.Clear();
        return mesh;
    }

    public void RetirarSobreCamino(LineRenderer linea,float radio)
    {
        if(lote && linea.positionCount>1) Camino(linea,radio,false);
    }

    void Camino(LineRenderer l,float radio,bool inicial)
    {
        bool cambios=false;
        Vector3 Punto(int i) => l.useWorldSpace ? l.GetPosition(i) : l.transform.TransformPoint(l.GetPosition(i));
        for(int i=1;i<l.positionCount;i++)
        {
            var a=Punto(i-1); var b=Punto(i);
            int pasos=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.42f));
            for(int j=0;j<=pasos;j++)
            {
                var p=Vector3.Lerp(a,b,j/(float)pasos);
                if(inicial) { Reservar(p,radio); continue; }
                foreach(var columna in soportes)
                {
                    if(columna.retirado) continue;
                    var delta=columna.pie-p;
                    if(delta.x*delta.x+delta.z*delta.z>(radio+columna.radio)*(radio+columna.radio)) continue;
                    columna.retirado=true;
                    columna.modelo.enabled=false;
                    cambios=true;
                }
                foreach(var g in grupos)
                {
                    var s=g.sitio;
                    if((p.x-s.x)*(p.x-s.x)+(p.z-s.y)*(p.z-s.y)>(radio+s.z)*(radio+s.z) || !retirados.Add(g.desde)) continue;
                    for(int v=g.desde;v<g.hasta;v++) verticesLote[v]=area.center-Vector3.up*30;
                    cambios=true;
                }
            }
        }
        if(cambios) pendiente=true;
    }
    bool pendiente;
    Vector3[] verticesLote;
    public void AplicarClima(float valor,float reloj)
    {
        ataque=valor;
        tiempo=reloj;
        foreach(var m in materiales)
        {
            m.SetFloat("_Masacre",ataque);
            m.SetFloat("_Hora",tiempo);
        }
    }
    void Update()
    {
        if(revisarFalla && mapaLuz)
        {
            ConstruirFalla();
            pendiente=true;
        }
        if(pendiente && lote)
        {
            lote.SetVertices(verticesLote);
            Pintar();
            pendiente=false;
        }
        if(!CampaignManager.Instance) return;
        bool masacre=CampaignManager.Instance.intTipoClima==9;
        if(ambienteMasacre && ambienteMasacre.gameObject.activeSelf!=masacre)
            ambienteMasacre.gameObject.SetActive(masacre);
        AplicarClima(Mathf.MoveTowards(ataque,masacre?1:0,Time.deltaTime*.55f),tiempo+Time.deltaTime);
    }
    void OnDestroy() => Limpiar();
    void Limpiar()
    {
        derrumbe = null;
        grietas.Clear(); ramas.Clear(); cantidadReserva=0;
        if(ciudad) { ciudad.SetActive(false); Destroy(ciudad); }
        foreach(var r in recursos) if(r) Destroy(r);
        farolesApagados.Clear();
        lamparas.Clear(); soportes.Clear(); sitios.Clear(); falla.Clear(); tipos.Clear(); recursos.Clear(); materiales.Clear(); grupos.Clear(); retirados.Clear();
        pendiente=false; revisarFalla=false; garganta=null; exhalacion=null; lote=null;
    }
}
