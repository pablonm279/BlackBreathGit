using UnityEngine;
using UnityEngine.UI;
using Pose = UnidadPoseController.TipoPoseActual;

// Coordenadas del atlas, Y hacia abajo. El cuerpo usa pesos de
// articulación. El asta completa tiene una única transformación rígida.
internal sealed class SecuenciaAlabardero
{
    internal enum Clip { Reposo, Ataque, Gancho, Asta, Ruptura, Zona, Coordinar, Fanfarron, Caida, Interceptar }
    readonly ClaseAlabardero unidad;
    readonly Transform imagen;
    readonly bool veterano;
    readonly Sprite atlas;
    readonly PerfilAnimacionIlustrada perfil;
    readonly float anticipacion;
    Clip clip;
    Pose pose;
    float reloj, fase, reaccion, espera, guardia, firme, carrera, activo;
    bool esquiva;
    internal bool RostroEstable => clip == Clip.Reposo && reaccion <= 0 && firme == 0 && guardia == 0 && activo == (turno ? 1f : 0f);
    internal bool Muriendo => clip == Clip.Caida;
    internal static UnidadAnimacionIlustrada Motor(Unidad u)
    {
        if (!(u is ClaseAlabardero) || !u.TryGetComponent(out UnidadPoseController c) || c.targetImage == null) return null;
        return c.targetImage.GetComponent<UnidadAnimacionIlustrada>();
    }

    internal static SecuenciaAlabardero Crear(UnidadPoseController c, PerfilAnimacionIlustrada p)
    {
        if (p == null || !p.Coincide(c) || (p.name != "Alabardero1" && p.name != "Alabardero2")) return null;
        var tex = Resources.Load<Texture2D>("AlabarderoV1/Atlas");
        if (!tex) return null;
        return new SecuenciaAlabardero(c,p,tex);
    }

    SecuenciaAlabardero(UnidadPoseController c, PerfilAnimacionIlustrada p, Texture2D tex)
    {
        imagen=c.targetImage.transform;
        unidad=c.GetComponent<ClaseAlabardero>();
        perfil=p;
        veterano=p.name=="Alabardero2";
        atlas=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        fase=Mathf.Abs(c.GetInstanceID()%997)*.017f;
        anticipacion=Mathf.Clamp(MeleeTimingUtility.CalcularPreImpactoMs(c)*.001f,.09f,.48f);
    }
    internal void Liberar() { if (atlas) Object.Destroy(atlas); }
    internal void Reiniciar() { clip=Clip.Reposo; reloj=reaccion=espera=carrera=guardia=firme=activo=0; }
    internal void Cambiar(Pose p)
    {
        pose=p;
        if(p==Pose.Atacar && clip==Clip.Reposo) Lanzar(Clip.Ataque,false);
    }
    internal void Lanzar(Clip c,bool esperar)
    {
        if(Muriendo) return;
        clip=c;
        // Reacción inmediata desde la postura de zona ya sostenida.
        reloj=c==Clip.Interceptar ? anticipacion : 0;
        espera=esperar ? 1.5f : 0;
    }
    internal void Impactar()
    {
        if(espera<=0) return;
        espera=0;
        reloj=anticipacion;
    }
    internal void Reaccion(bool evade) { esquiva=evade; reaccion=.31f; }
    internal Sprite Evaluar(Pose p,Sprite origen)
    {
        pose=p;
        turno=origen!=null && origen==perfil.origenTurnoActivo;
        return atlas;
    }
    bool turno;
    internal void Paso(float dt,float respiracion)
    {
        fase+=dt*respiracion*(veterano?2.06f:2.36f);
        reloj+=dt;
        if(espera>0)
        {
            espera=Mathf.Max(0,espera-dt);
            reloj=Mathf.Min(reloj,anticipacion*.97f);
        }
        reaccion=Mathf.Max(0,reaccion-dt);
        carrera=Mathf.MoveTowards(carrera,pose==Pose.Mover?1:0,dt*10);
        guardia=Mathf.MoveTowards(guardia,unidad.ZonaControlActiva?1:0,dt*5);
        firme=Mathf.MoveTowards(firme,unidad.PosicionFirmeActiva?1:0,dt*5);
        activo=Mathf.MoveTowards(activo,turno?1:0,dt*6);
        if(!Muriendo && reloj>Duracion) clip=Clip.Reposo;
    }
    float Duracion => clip==Clip.Fanfarron ? .95f : clip==Clip.Coordinar || clip==Clip.Zona ? .72f : anticipacion+(clip==Clip.Ruptura || clip==Clip.Gancho ? .59f:.47f);

    struct Postura
    {
        internal Vector2 mano, libre;
        internal float angulo, agarre, giro, bajar, avance, dos;
        internal Postura(float x,float y,float a,float g,float b,float av,float d=1,float l=426,float lx=34,float ly=380)
        {
            mano=new Vector2(x,y); libre=new Vector2(lx,ly);
            angulo=a; giro=g; bajar=b; avance=av; dos=d; agarre=l;
        }
        internal void Mezclar(Postura p,float t)
        {
            mano=Vector2.Lerp(mano,p.mano,t);
            libre=Vector2.Lerp(libre,p.libre,t);
            angulo=Mathf.Lerp(angulo,p.angulo,t);
            giro=Mathf.Lerp(giro,p.giro,t);
            bajar=Mathf.Lerp(bajar,p.bajar,t);
            avance=Mathf.Lerp(avance,p.avance,t);
            dos=Mathf.Lerp(dos,p.dos,t);
            agarre=Mathf.Lerp(agarre,p.agarre,t);
        }
    }
    static float Curva(float t) => Mathf.SmoothStep(0,1,t);
    // Pies, pelvis y mirada tienen tiempos distintos de los de las manos.
    float frente, fondo, pieArriba, talon, mirar, vuelo, torsion, pliegue;
    Postura Animar()
    {
        float aire=Mathf.Sin(fase), pulso=Mathf.Cos(fase);
        float peso=Mathf.Sin(fase*.5f);
        Postura p=new Postura(-225+5*pulso,285+7*aire,2+1.2f*pulso,1+1.3f*pulso,
            5+5*aire,4+6*peso,0,258+7*aire,veterano?156+6*peso:17,veterano?501+6*aire:374+6*aire);
        p.Mezclar(new Postura(-245,318+6*aire,26+2*pulso,6,23+6*aire,13,0,317,22,381),activo);
        p.Mezclar(new Postura(-245,324+5*aire,46+2*pulso,7,32+5*aire,22,1,357),firme);
        p.Mezclar(new Postura(-296,367+4*aire,74+pulso,12,49+4*aire,40),guardia);
        if(veterano)
        {
            p.giro+=2.8f;
            p.bajar+=7;
            p.mano.y+=12;
            p.angulo+=4;
        }
        float marcha=Curva(carrera);
        p.Mezclar(unidad.PasoEnCurso ? new Postura(-157,354,39,-8,49,-40,1,372)
            : new Postura(-355,396,64,29,73,70,1,386),marcha);
        frente=11+18*activo+42*firme+39*guardia;
        fondo=12+18*firme+21*guardia;
        pieArriba=talon=0;
        mirar=1.7f*pulso;
        vuelo=9*Mathf.Sin(fase-.7f);
        torsion=3*peso;
        pliegue=0;
        if(clip!=Clip.Reposo && !Muriendo)
        {
            Postura previa, golpe, salida;
            float zancada, arco, retardo=.52f;
            switch(clip)
            {
                case Clip.Interceptar:
                    previa=new Postura(-278,372,69,11,47,37);
                    golpe=new Postura(-362,405,80,9,56,62,1,414);
                    salida=new Postura(-314,316,52,2,34,16,1,390);
                    zancada=54; arco=18; break;
                case Clip.Gancho:
                    previa=new Postura(-202,300,51,-2,28,-13,1,402);
                    golpe=new Postura(-368,263,71,12,39,58,1,459);
                    salida=new Postura(-168,443,109,-8,65,-44,1,414);
                    zancada=125; arco=54; break;
                case Clip.Asta:
                    previa=new Postura(-152,333,13,-8,41,-38,1,332);
                    golpe=new Postura(-365,326,21,16,50,69,1,338);
                    salida=new Postura(-313,303,34,11,39,47,1,317);
                    zancada=95; arco=-23; retardo=.45f; break;
                case Clip.Ruptura:
                    previa=new Postura(-193,162,22,-9,-5,-28,1,466);
                    golpe=new Postura(-389,458,112,26,84,90,1,461);
                    salida=new Postura(-374,498,128,31,97,91,1,444);
                    zancada=162; arco=114; retardo=.57f; break;
                case Clip.Fanfarron:
                    previa=new Postura(-226,354,12,10,36,7,0,360,3,355);
                    golpe=new Postura(-264,239,15,-8,0,-23,0,298,29,241);
                    salida=new Postura(-278,285,18,-4,11,-10,0,306,108,274);
                    zancada=46; arco=13; break;
                case Clip.Coordinar:
                    previa=new Postura(-245,346,16,3,23,-9,0,326,39,349);
                    golpe=new Postura(-291,374,27,10,37,39,0,365,-222,251);
                    salida=new Postura(-271,352,21,7,27,24,0,349,-171,289);
                    zancada=83; arco=28; break;
                case Clip.Zona:
                    previa=new Postura(-192,211,8,-4,3,-15,0,332,29,397);
                    golpe=new Postura(-304,399,76,13,61,44);
                    salida=new Postura(-278,372,69,11,47,37);
                    zancada=106; arco=36; break;
                default:
                    previa=new Postura(-144,380,65,-6,41,-43);
                    golpe=new Postura(-423,360,91,20,71,96,1,482);
                    salida=new Postura(-404,381,94,22,78,99,1,479);
                    zancada=172; arco=14; break;
            }
            bool apoyo=clip==Clip.Fanfarron || clip==Clip.Coordinar || clip==Clip.Zona;
            float contacto=apoyo ? .34f:anticipacion;
            float t=reloj/contacto, fin=reloj-contacto;
            float carga=Curva(t/.53f), golpeT=Curva((t-retardo)/(1-retardo));
            float cadera=Curva((t-retardo+.145f)/(1-retardo+.075f));
            float volver=Curva((Duracion-reloj)/(apoyo ? .29f:.31f));
            float sigue=Curva((fin-(clip==Clip.Gancho ? .038f:0))/(clip==Clip.Gancho ? .198f:apoyo ? .25f:.125f));
            float paso=Curva((t-.23f)/.61f), recoge=Curva((Duracion-reloj)/.23f);
            frente=Mathf.Lerp(frente,zancada,paso*recoge);
            pieArriba=27*Mathf.Sin(Mathf.PI*paso)+17*Mathf.Sin(Mathf.PI*recoge);
            fondo+=18*carga*volver;
            talon=(clip==Clip.Gancho?1-sigue:1)*cadera*volver*(apoyo?5:19);
            var accion=previa;
            accion.Mezclar(golpe,golpeT);
            accion.mano.y-=arco*Mathf.Sin(Mathf.PI*golpeT);
            accion.avance=Mathf.Lerp(previa.avance,golpe.avance,cadera);
            accion.bajar=Mathf.Lerp(previa.bajar,golpe.bajar,cadera);
            accion.Mezclar(salida,sigue);
            p.Mezclar(accion,carga*volver);
            torsion+=(-20*carga+49*cadera-24*sigue)*volver;
            vuelo+=(22*carga+56*Curva((t-.74f)/.46f)-62*sigue)*Curva((Duracion-reloj)/.36f);
            mirar+=(clip==Clip.Ruptura?-13:5)*carga*volver;
            pliegue=paso*recoge;
        }
        if(reaccion>0 && !Muriendo)
        {
            float k=Mathf.Sin(Mathf.PI*Curva(reaccion/.31f));
            p.Mezclar(esquiva?new Postura(-121,373,27,-17,62,-69,0,362,143,417)
                :new Postura(-156,332,23,-13,34,-37,0,329,10,317),k);
            mirar+=k*9;
            fondo+=k*(esquiva?89:28);
        }
        frente=Mathf.Lerp(frente,unidad.PasoEnCurso?59:124,marcha);
        fondo=Mathf.Lerp(fondo,unidad.PasoEnCurso?112:190,marcha);
        pieArriba+=marcha*13;
        talon+=marcha*(unidad.PasoEnCurso?16:76);
        vuelo+=marcha*72;
        if(Muriendo)
        {
            float flaquea=Curva(reloj/.32f);
            p.Mezclar(new Postura(-236,398,25,15,80,31,0,386,1,322),flaquea);
            p.Mezclar(new Postura(-377,687,69,35,195,48,0,485,-137,565),caida);
            frente=Mathf.Lerp(frente,202,flaquea);
            fondo=Mathf.Lerp(fondo,143,caida);
            mirar=-23*Curva((reloj-.31f)/.44f);
            vuelo=18*(1-caida);
        }
        return p;
    }


    static Vector2 Girar(Vector2 p,float grados)
    {
        float r=grados*Mathf.Deg2Rad;
        float c=Mathf.Cos(r),s=Mathf.Sin(r);
        return new Vector2(c*p.x-s*p.y,s*p.x+c*p.y);
    }
    Postura actual;
    float caida, escalaX, escalaY;
    Vector3 centro;
    UIVertex vert;
    UIVertex[] capas=new UIVertex[5];
    VertexHelper malla;

    Vector2 Torso(Vector2 local)
    {
        var eje=new Vector2(0,414);
        float cabeza=Curva((193-local.y)/57);
        var cuello=new Vector2(-4,166);
        local=cuello+Girar(local-cuello,(actual.giro*.63f+mirar)*cabeza);
        local.x+=torsion*Curva((389-local.y)/152)*.45f;
        float peso=Curva((510-local.y)/260);
        return eje+Girar(local-eje,-actual.giro*peso)+new Vector2(-actual.avance,actual.bajar);
    }
    void Punto(float x,float y,Vector2 p)
    {
        vert.position=centro+new Vector3(p.x*escalaX,(868-p.y)*escalaY,0);
        vert.uv0=new Vector2(x/1774f,1-y/2048f);
        malla.AddVert(vert);
    }
    void Cuadro(int i,int salto)
    {
        malla.AddTriangle(i,i+1,i+salto);
        malla.AddTriangle(i+1,i+salto+1,i+salto);
    }

    // El mismo centro de rodilla une las dos piezas. El tobillo sigue
    // el apoyo elegido para cada fase, independientemente de la coraza.
    Vector2 Pierna(bool atras)
    {
        float lado=atras?1:-1;
        float centroX=veterano?745:344;
        float xBotin=veterano?(atras?841:650):(atras?430:261);
        float xRodilla=veterano?(atras?843:657):(atras?408:275);
        float yRodilla=veterano?628:607;
        float yBotin=795;
        var pelvis=new Vector2(lado*55-actual.avance,417+actual.bajar);
        var tobillo=new Vector2(xBotin-centroX+(atras?fondo:-frente),yBotin-(atras?talon:pieArriba));
        var d=tobillo-pelvis;
        float dist=Mathf.Max(1,d.magnitude);
        float muslo=yRodilla-417, canilla=yBotin-yRodilla;
        float a=(dist*dist+muslo*muslo-canilla*canilla)/(2*dist);
        float flexion=Mathf.Sqrt(Mathf.Max(0,muslo*muslo-a*a));
        var normal=new Vector2(-d.y,d.x)/dist;
        // La rodilla lejana se proyecta parcialmente hacia cámara.
        var rodilla=pelvis+d*(a/dist)+normal*(flexion*(atras?.29f:.87f));
        if(atras)
        {
            rodilla=Vector2.Lerp(rodilla,new Vector2(28,838),caida);
            tobillo=Vector2.Lerp(tobillo,new Vector2(198,800),caida);
        }
        var eje=(tobillo-rodilla).normalized;
        var lateral=new Vector2(eje.y,-eje.x);
        // Compartir un eje en la rodilla y distribuir la flexión
        // hacia el muslo y la pantorrilla sin invertir la cara interna.
        var dir=(rodilla-pelvis).normalized;
        var musloLateral=new Vector2(dir.y,-dir.x);
        var union=Vector2.Lerp(musloLateral,lateral,.5f);
        union*=1f/Mathf.Max(.82f,Mathf.Sqrt(union.x*union.x+union.y*union.y));
        float anguloPie=atras?Mathf.Lerp(Mathf.Min(13,talon*.65f)-19*Curva(carrera),-18,caida):pieArriba*.16f;
        float limite=atras?(veterano?787:349):(veterano?710:333);
        float izq=atras?limite:centroX-172, der=atras?centroX+188:limite;
        // El pantalón queda detrás del faldón. Se conserva el contorno
        // de la greba hasta el tobillo y se libera la puntera.
        int inicio=malla.currentVertCount;
        const int cols=12;
        for(int j=0;j<=18;j++)
        {
            float fila=j<5?Mathf.Lerp(yRodilla-34,yRodilla,j/5f):Mathf.Lerp(yRodilla,882,(j-5)/13f);
            for(int i=0;i<=cols;i++)
            {
                float y=fila;
                float x=Mathf.Lerp(izq,der,i/(float)cols);
                float t=Curva((y-yRodilla)/canilla);
                float u=x-Mathf.Lerp(xRodilla,xBotin,t);
                float tramoBajo=(y-yRodilla)/canilla;
                var pos=rodilla+(tobillo-rodilla)*tramoBajo+
                    Vector2.Lerp(union,lateral,Curva(tramoBajo*1.6f))*u;
                if(j<5)
                {
                    float tramo=(5-j)/5f;
                    float radio=49+8*Mathf.Sin(tramo*Mathf.PI);
                    u=Mathf.Clamp(u,-radio,radio);
                    pos=Vector2.Lerp(rodilla,pelvis,tramo)+
                        Vector2.Lerp(union,musloLateral,Curva(tramo*1.6f))*u;
                    x=xRodilla+u*.94f;
                    y=yRodilla-(veterano?15:28)*tramo;
                }
                // Redondear la parte exterior cuando la rodilla queda apoyada.
                if(atras && j==5)
                {
                    float radio=Mathf.Clamp(-u/47,0,1);
                    pos+=new Vector2(10,-6)*(radio*radio*caida);
                }
                var bota=tobillo+Girar(new Vector2(x-xBotin,y-yBotin),anguloPie);
                pos=Vector2.Lerp(pos,bota,Curva((y-724)/88));
                Punto(x,y,pos);
                if(i>0 && j>0) Cuadro(inicio+(j-1)*(cols+1)+i-1,cols+1);
            }
        }
        return rodilla;
    }

    // Límite de cada faldón en el atlas. La tela cubre la parte alta del muslo.
    static readonly float[] Claro={538,539,541,547,554,561,567,573,500,495,494,566,559,550,542,541,563,582,583,572,556,540,535};
    static readonly float[] Verde={672,673,660,626,623,619,615,608,631,657,680,666,732,715,632,618,606,611,622,626,667,667,662};
    void Cuerpo()
    {
        var posterior=Pierna(true);
        var anterior=Pierna(false);
        float medio=veterano?745:344;
        float[] borde=veterano?Verde:Claro;
        int inicio=malla.currentVertCount;
        int cols=borde.Length;
        for(int j=0;j<=27;j++)
        for(int i=0;i<cols;i++)
        {
            float local=Mathf.Lerp(-176,187,i/(float)(cols-1));
            float x=medio+local;
            float y=j<=18?j*23:Mathf.Lerp(414,borde[i],(j-18)/9f);
            var p=Torso(new Vector2(local,y));
            float falda=Curva((y-351)/(veterano?263:198));
            float ala=Curva((local-62)/100)*Curva((y-230)/258);
            float frenteTela=Curva((-local+6)/84);
            float atrasTela=Curva((local-12)/83);
            float izq=anterior.x+actual.avance+74;
            float der=posterior.x+actual.avance-77;
            p.x+=falda*(izq*frenteTela*.96f+der*atrasTela*.69f+pliegue*9);
            p.y-=falda*(frenteTela*Mathf.Max(0,-izq)*.30f+atrasTela*Mathf.Max(0,der)*.21f);
            p.y-=caida*falda*(veterano?48:19);
            p.x+=ala*vuelo;
            p.y-=ala*vuelo*.24f;
            Punto(x,y,p);
            if(i>0 && j>0) Cuadro(inicio+(j-1)*cols+i-1,cols);
        }
    }



    // Los dos segmentos se solapan en el codo. El puño se vuelve a
    // dibujar por delante del asta para conservar los dedos en el agarre.
    void Pieza(float x,float y,float ancho,float alto,Vector2 pivote,Vector2 lugar,Vector2 eje,float largo)
    {
        var lateral=new Vector2(eje.y,-eje.x);
        int inicio=malla.currentVertCount;
        for(int j=0;j<4;j++)
        {
            float u=x+(j%2)*ancho,v=y+(j/2)*alto;
            Punto(u,v,lugar+lateral*(u-pivote.x)+eje*((v-pivote.y)*largo));
        }
        Cuadro(inicio,2);
    }
    void Brazo(bool cerca,Vector2 mano,bool dedos)
    {
        var hombro=Torso(new Vector2(cerca?86:veterano?-72:-88,veterano?252:cerca?246:249));
        hombro.x-=torsion*(cerca?1:veterano?.4f:0);
        var d=mano-hombro;
        float dist=Mathf.Max(1,d.magnitude);
        var normal=new Vector2(d.y,-d.x)/dist;
        float largo=veterano?139:132;
        if(!cerca) largo=Mathf.Max(dist*.5f,largo-9);
        float arco=Mathf.Sqrt(Mathf.Max(0,largo*largo-dist*dist*.25f));
        var codo=hombro+d*.5f+normal*arco;
        if(cerca)
        {
            // Al soltar la mano el codo sigue bajo el hombro.
            var reposo=hombro+new Vector2(70,106);
            codo=Vector2.Lerp(reposo,codo,Curva((dist-64)/91));
        }
        float x=cerca?1269:1074, y=veterano?528:160;
        float corte=veterano?634:263, fin=veterano?779:404;
        var ante=mano-codo;
        var dir=ante.normalized;
        if(dedos)
        {
            // Un guante rígido anclado en la palma. El antebrazo acaba debajo del puño.
            bool doble=actual.dos>.6f;
            if(cerca && !doble)
                Guante(700,40,490,540,913,318,.146f,mano,new Vector2(dir.y,-dir.x));
            else if(cerca)
                Guante(645,733,582,421,916,957,.153f,mano,Girar(Vector2.up,90-actual.angulo));
            else if(doble)
                Guante(12,752,560,397,273,937,.155f,mano,Girar(Vector2.up,90-actual.angulo));
            else
                Guante(61,77,487,500,241,327,.162f,mano,Girar(Vector2.up,-actual.angulo));
            return;
        }
        var sup=codo-hombro;
        Manga(x,y,corte,fin,hombro,codo,sup.normalized,sup.magnitude/(corte-y),false);
        Manga(x,y,corte,fin,mano,codo,dir,ante.magnitude/(fin-corte),true);
    }

    // El pliegue redondo de la manga tapa el corte al flexionar el brazo.
    void Manga(float x,float y,float corte,float fin,Vector2 extremo,Vector2 codo,
               Vector2 dir,float escala,bool antebrazo)
    {
        var normal=new Vector2(dir.y,-dir.x);
        int baseVertice=malla.currentVertCount;
        const int segmentos=12;
        float centroMano=x+(x>1200?-11:10);
        for(int i=0;i<=segmentos;i++)
        {
            float u=x+10*(i-6);
            float arco=Mathf.Sqrt(Mathf.Max(0,45*45-(u-x)*(u-x)));
            float solape=arco*(antebrazo?-.72f:.72f);
            Vector2 borde=codo+normal*(u-x)+dir*solape;
            if(antebrazo)
            {
                Punto(u,corte+solape,borde);
                Punto(u,fin-24,extremo+normal*(u-centroMano)*.91f-dir*12);
            }
            else
            {
                Punto(u,y-60,extremo+normal*(u-x)-dir*60*escala);
                Punto(u,corte+solape,borde);
            }
            if(i>0)
            {
                int b=baseVertice+(i-1)*2;
                malla.AddTriangle(b,b+2,b+1);
                malla.AddTriangle(b+1,b+2,b+3);
            }
        }
    }
    void Guante(float x,float y,float w,float h,float cx,float cy,float escala,Vector2 palma,Vector2 eje)
    {
        var lado=new Vector2(eje.y,-eje.x);
        int inicio=malla.currentVertCount;
        for(int j=0;j<4;j++)
        {
            float u=x+j%2*w,v=y+j/2*h;
            Punto(u,v+870,palma+(lado*(u-cx)+eje*(v-cy))*escala);
        }
        Cuadro(inicio,2);
    }
    void Dibujar()
    {
        var eje=Girar(Vector2.up,-actual.angulo);
        var mano=actual.mano;
        float grip=Mathf.Max(actual.agarre,857-(867-mano.y)/Mathf.Max(.001f,eje.y));
        var otra=Vector2.Lerp(actual.libre,mano+eje*218,actual.dos);
        Brazo(false,mano,false);
        Cuerpo();
        if(!veterano)
        {
            // Continuidad del peto en el costado. Tomar el metal de la zona
            // vecina y mantener el contorno entintado de la sisa.
            int inicio=malla.currentVertCount;
            for(int j=0;j<=8;j++)
            for(int i=0;i<=4;i++)
            {
                float v=j/8f, u=i/4f;
                float x=259+9*v+(u-.5f)*(11+26*Mathf.Sin(Mathf.PI*v));
                float y=219+62*v;
                Punto(283+u*30,y, Torso(new Vector2(x-344,y)));
                if(i*j>0) Cuadro(inicio+5*(j-1)+i-1,5);
            }
        }
        Brazo(true,otra,false);

        Pieza(1484,2,146,863,new Vector2(1574,grip),mano,eje,1);
        Brazo(false,mano,true);
        Brazo(true,otra,true);
    }
    internal void Ajustar(VertexHelper vh,Rect rect,Vector3 offset)
    {
        int n=vh.currentVertCount%6==0?vh.currentVertCount/6:1;
        if(capas.Length<n) capas=new UIVertex[n];
        for(int i=0;i<n;i++) vh.PopulateUIVertex(ref capas[i],6*i);
        var origen=capas[n-1].position;
        var tr=imagen.lossyScale;
        escalaY=rect.height*.784f/850;
        escalaX=escalaY*Mathf.Abs(tr.y)/Mathf.Max(.00001f,Mathf.Abs(tr.x));
        caida=Muriendo?Curva((reloj-.19f)/.48f):0;
        actual=Animar();
        malla=vh;
        vh.Clear();
        for(int i=0;i<n;i++)
        {
            vert=capas[i];
            centro=new Vector3(rect.center.x,rect.yMin+rect.height*.094f,0)+offset+(vert.position-origen);
            Dibujar();
        }
        malla=null;
    }
}

