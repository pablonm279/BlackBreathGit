using V = System.Numerics.Vector2;
using static System.MathF;

// Coordenadas del dibujo en píxeles, Y hacia abajo. El atlas nunca cambia de escala entre poses.
internal sealed class RigExplorador
{
    internal enum Gesto { Reposo, Tiro, Potente, Rafaga, Daga, Fogata, Acechar, Marca, Vigilancia, Fabricar, Caida, Acido, Ralentizante, TiroPesado }
    internal struct Punto { internal V p, uv; }
    internal readonly Punto[] malla = new Punto[1024];
    internal readonly int[] indices = new int[5400];
    internal int puntos, cuenta;
    internal readonly bool guia;
    internal Gesto accion;
    internal float reloj, duracion, salida, fase, marcha, alerta, golpe, esquiva;
    internal bool liberada, flecha, vacio;
    internal V codoTrasero;
    internal float brazoProyectado,antebrazoProyectado;
    internal V puntaA, puntaB, mano, nock;
    private float bajar, giro, deriva, viento, caida, suelo;
    private V cadera;
    private float transicionSigilo, sigilo, erguir, reposoErguido=1f;
    internal RigExplorador(bool mayor)
    {
        guia=mayor;
        suelo=mayor?1000:994;
        // El despliegue puede dibujar antes del primer Paso. Evitar intervalos de duración cero.
        Iniciar(Gesto.Reposo);
    }
    static float S(float a,float b,float t)
    {
        float x=Min(1,Max(0,(t-a)/(b-a)));
        return x*x*(3-2*x);
    }
    static V R(V p,float a) => new V(p.X*Cos(a)-p.Y*Sin(a),p.X*Sin(a)+p.Y*Cos(a));
    static V Normal(V p) => new V(-p.Y,p.X);
    internal bool RostroEstable => accion == Gesto.Reposo && golpe <= 0 && esquiva <= 0 && marcha < .01f
        && (sigilo <= .01f || sigilo >= .99f) && (alerta <= .01f || alerta >= .99f);
    internal bool Dispara => accion==Gesto.Tiro || accion==Gesto.Potente || accion==Gesto.Rafaga || accion==Gesto.Acido || accion==Gesto.Ralentizante || accion==Gesto.TiroPesado;
    internal void Iniciar(Gesto gesto,float tiempo=.44f)
    {
        if(accion==Gesto.Caida && gesto!=Gesto.Reposo)return;
        accion=gesto; reloj=salida=0; duracion=tiempo; liberada=false;
    }
    internal void Soltar()
    {
        if(!Dispara || liberada)return;
        liberada=true; salida=0;
    }
    internal void Paso(float dt,float ritmo,bool mover,bool activo,bool oculto=false)
    {
        reloj+=dt;
        // Acechar anticipa la entrada. Después manda el estado real, incluso al cambiar de turno.
        bool reposo=accion==Gesto.Reposo || accion==Gesto.Acechar;
        bool agachar=!mover && reposo && (oculto || (accion==Gesto.Acechar && reloj<.82f));
        float velocidad=agachar?2.65f:reposo && !mover?3.6f:8f;
        transicionSigilo=Min(1,Max(0,transicionSigilo+dt*velocidad*(agachar?1:-1)));
        if(liberada) salida+=dt;
        fase=(fase+dt*ritmo*(guia?2.14f:2.62f))%(4*PI);
        marcha+=Min(1,dt*20)*((mover?1:0)-marcha);
        alerta+=Min(1,dt*9)*((activo?1:0)-alerta);
        reposoErguido=Min(1,Max(0,reposoErguido+dt*(accion==Gesto.Reposo ? 6f : -10f)));
        golpe=Max(0,golpe-dt*3.6f); esquiva=Max(0,esquiva-dt*3.2f);
        // La señal del proyectil usa tiempo real. No anticiparla al acelerar el combate.
        if(Dispara && reloj>duracion*2f+.7f) Soltar();
        if(accion!=Gesto.Caida && (salida>.36f || (!Dispara && reloj>1.2f))) accion=Gesto.Reposo;
    }
    void Vert(V p,V uv)
    {
        
        malla[puntos++]=new Punto{p=p,uv=uv};
    }
    void Quad(int a,int b,int c,int d)
    {
        indices[cuenta++]=a; indices[cuenta++]=b; indices[cuenta++]=c;
        indices[cuenta++]=a; indices[cuenta++]=c; indices[cuenta++]=d;
    }
    void Pieza(float x,float y,float w,float h,V pivote,V destino,float angulo,float escala,float ancho=0)
    {
        int n=puntos;
        for(int i=0;i<4;i++){
            V uv=new V(x+(i%2)*w,y+(i/2)*h);
            V delta=uv-pivote;
            Vert(destino+R(new V(delta.X*(ancho>0?ancho:escala),delta.Y*escala),angulo),uv);
        }
        Quad(n,n+1,n+3,n+2);
    }
    void Cuerda(V a,V b)
    {
        int n=puntos;
        V d=V.Normalize(Normal(b-a))*2.15f;
        V uv=guia?new V(1290,179):new V(1295,183);
        Vert(a+d,uv); Vert(a-d,uv); Vert(b-d,uv); Vert(b+d,uv);
        Quad(n,n+1,n+2,n+3);
    }
    V Cuerpo(V p)
    {
        float k=S(930,440,p.Y);
        // El tronco se pliega sobre la cintura. Las rodillas no heredan
        // el giro completo del torso y los dos tobillos quedan plantados.
        float flexion=S(660,365,p.Y);
        float postura=erguir*S(530,400,p.Y);
        float angulo=giro+.095f*postura+.77f*caida*(1-flexion);
        V v=V.Lerp(p,cadera+R(p-cadera,angulo)+new V(deriva+17*postura,bajar-11*postura),k);
        float tela=guia?0:S(395,606,p.X)*S(420,270,p.Y);
        v+=new V(14*Sin(fase-.004f*p.Y)+viento,-15*Cos(fase-.009f*p.X)-viento*1.24f)*tela;
        if(accion==Gesto.Fogata)
        {
            float peso=S(502,728,p.Y)*S(930,728,p.Y);
            v.X+=(p.X<cadera.X?-40:26)*peso*S(12,125,bajar);
        }
        if(sigilo>0) v=V.Lerp(v,EnAcecho(p),sigilo);
        return v;
    }

    V EnAcecho(V p)
    {
        float aire=Sin(fase);
        float peso=Sin(golpe*PI), retirada=Sin(esquiva*PI);
        bool frente=p.X<(guia?317:365);
        // La pelvis desciende entre los apoyos. El torso se inclina sin aplastar la cabeza.
        V pelvis=new V(cadera.X,520);
        V traslado=new V(-42+28*peso+50*retirada,161+4*aire);
        float inclinar=-.43f+.012f*aire+.18f*peso+.29f*retirada;
        V arriba=pelvis+traslado+R(p-pelvis,inclinar*S(596,358,p.Y));
        V cuello=new V(guia?317:287,163);
        arriba+=R(R(p-cuello,.19f)-p+cuello,inclinar)*S(218,125,p.Y)*S(414,357,p.X);
        if(!guia) arriba+=new V(13*Sin(fase-.004f*p.Y),-12*Cos(fase-.009f*p.X))*S(395,606,p.X)*S(420,270,p.Y);
        // La rodilla delantera sale hacia la punta de la bota. La otra baja y se recoge.
        V rodilla=guia?new V(frente?232:404,704):new V(frente?193:537,694);
        V tobillo=guia?new V(frente?218:437,927):new V(frente?129:589,927);
        float flexion=frente?(guia?-.72f:-.33f):(guia?-.55f:-.78f);
        V apoyo=tobillo+R(rodilla-tobillo,flexion);
        V muslo=apoyo+R(p-rodilla,frente?(guia?1.24f:.90f):.50f);
        V tibia=tobillo+R(p-tobillo,flexion);
        tibia=V.Lerp(tibia,p,S(851,952,p.Y));
        V piernas=V.Lerp(muslo,tibia,S(rodilla.Y-72,rodilla.Y+48,p.Y));
        return V.Lerp(arriba,piernas,S(490,650,p.Y));
    }
    V PasoLargo(V p,bool frente)
    {
        // En carrera cada pierna tiene un muslo y una tibia con pivotes propios.
        V raiz=guia?new V(frente?275:385,554):new V(frente?304:408,552);
        V rodilla=guia?new V(frente?243:438,736):new V(frente?201:539,719);
        V pie=guia?new V(frente?220:460,924):new V(frente?129:594,925);
        V muslo=rodilla-raiz,tibia=pie-rodilla;
        float a=(frente?-.90f:.68f)-Atan2(muslo.X,muslo.Y);
        float b=(frente?1.04f:.70f)-Atan2(tibia.X,tibia.Y);
        V basePaso=Cuerpo(raiz);
        V flex=basePaso+R(muslo,-a);
        V tobillo=flex+R(tibia,-b);
        V piernas=V.Lerp(basePaso+R(p-raiz,-a),flex+R(p-rodilla,-b),S(rodilla.Y-34,rodilla.Y+33,p.Y));
        piernas=V.Lerp(piernas,tobillo+R(p-pie,frente?-.76f:.95f),S(886,936,p.Y));
        return V.Lerp(Cuerpo(p),piernas,marcha*S(guia?544:534,guia?669:645,p.Y));
    }
    void Base()
    {
        const int nx=21,ny=32;
        // Abrir la costura entre ambas piernas sólo durante el desplazamiento.
        bool correr=marcha>.001f;
        for(int y=0;y<=ny;y++)
        for(int x=0;x<=nx;x++){
            V uv=new V(680f*x/nx,1024f*y/ny);
            // En vacío el borde sigue la abertura del carcaj, sin tocar las prendas.
            if(vacio)
            {
                if(guia && x>=14 && y<=3)
                    uv.Y=Min(uv.Y,92+Max(0,uv.X-455)*.12f);
                if(!guia && x>=13 && x<=17 && y>=11 && y<=15)
                {
                    if(x==13) uv.X=414+Max(0,y-12)*8;
                    if(y==11) uv.Y=358;
                    if(y==14) uv.Y=Max(424,474-(uv.X-430)*.67f);
                    if(y==15) uv.Y=486;
                }
            }
            if(correr && y>=16)
            {
                float corte=guia?327:366;
                uv.X=x<=11?corte*x/11:corte+(680-corte)*(x-11)/10;
            }
            Vert(correr && y>=16 ? PasoLargo(uv,x<=11) : Cuerpo(uv),uv);
            if(vacio && (guia ? x>14 && y<=3 : x>13 && x<=17 && y>=12 && y<=14))continue;
            if(x*y>0 && !(correr && x==12 && y>=17)){int n=puntos-1; Quad(n-nx-2,n-nx-1,n,n-1);}
        }
        if(correr){
            int inicio=puntos;
            for(int y=16;y<=ny;y++){
                V uv=new V(guia?327:366,32*y);
                Vert(PasoLargo(uv,false),uv);
                if(y>16)Quad(inicio+y-17,(y-1)*(nx+1)+12,y*(nx+1)+12,inicio+y-16);
            }
        }
    }
    // Dos segmentos rígidos con el extremo del puño medido en la textura.
    void Brazo(bool cerca,V hombro,V codo,V puno,bool soloMano=false)
    {
        float x=cerca?1012:854, w=cerca?193:145;
        float cx=cerca?(guia?1128:1106):(guia?920:913);
        float y=guia?500:457, sy=guia?322:314;
        V origen=new V(cx,sy), medio=new V(cx,y);
        V fin=cerca?(guia?new V(1115,708):new V(1105,686)):(guia?new V(924,702):new V(910,686));
        V a=codo-hombro,b=puno-codo;
        float t=Atan2(-b.X,b.Y)-Atan2(cx-fin.X,fin.Y-y);
        if(cerca)
        {
            // La manga corta termina en el codo. El escorzo sólo afecta al tramo
            // entre el codo y la muñeca. La mano siempre conserva su silueta.
            float ancho=guia?.84f:.76f;
            float largo=Max(1,b.Length());
            float ang=Atan2(-b.X,b.Y);
            float muneca=fin.Y-55;
            float bracal=fin.Y-112;
            for(int j=0;j<5;j++)
            {
                float fila=j==0?y-25:j==1?y:j==2?bracal:j==3?muneca:fin.Y-28;
                float eje=cx+(fin.X-cx)*Min(1,Max(0,(fila-y)/(fin.Y-y)));
                float avance=j==0?-19:j==1?0:j==2?(largo-48)*((fila-y)/(muneca-y)):largo+(fila-fin.Y)*.873f;
                int n=puntos;
                for(int i=0;i<2;i++){
                    float u=x+i*w;
                    Vert(codo+R(new V((u-eje)*.845f,avance),ang),new V(u,fila));
                }
                if(j>0)Quad(n-2,n-1,n+1,n);
            }
            Pieza(x,251,w,(guia?544:486)-251,origen,hombro,Atan2(-a.X,a.Y),Max(.60f,a.Length()/(y-sy)),ancho);
            return;
        }
        if(soloMano) {
            Palma(puno,b,false);
            return;
        }
        Pieza(x,251,w,(guia?531:481)-251,origen,hombro,Atan2(-a.X,a.Y),a.Length()/(y-sy),.91f);
        Pieza(x,y-18,w,fin.Y-29-y+18,medio,codo,t,b.Length()/(fin-medio).Length(),.91f);
    }
    void Palma(V p,V eje,bool cerca)
    {
        // El dorso se ve en la mano próxima. El otro pulgar queda arriba del arco.
        float a=Atan2(-eje.Y,-eje.X);
        if(!cerca) Pieza(1352,5,175,155,new V(1414,83),p,a,.49f);
        else if(accion==Gesto.Fogata || accion==Gesto.Marca || accion==Gesto.Caida)
            Pieza(1352,786,175,110,new V(1434,839),p,a,.56f);
        else Pieza(1352,175,175,146,new V(1418,251),p,a,.50f);
    }
    static V Codo(V a,V b,float l1,float l2)
    {
        V d=b-a;
        float l=Max(d.Length(),.01f);
        float x=(l*l+l1*l1-l2*l2)/(2*l);
        return a+(d*x-Normal(d)*Sqrt(Max(0,l1*l1-x*x)))/l;
    }
    internal void Dibujar()
    {
        puntos=cuenta=0;
        float t=reloj;
        bool potente=accion==Gesto.Potente;
        float tirando=Dispara?1-S(.065f,.35f,salida):0;
        float levantar=tirando*S(duracion*.34f,duracion*.90f,t);
        float recoger=tirando*S(0,duracion*.33f,t)*(1-S(duracion*.43f,duracion*.86f,t));
        float tensar=tirando*S(duracion*.43f,duracion*.91f,t);

        float golpeado=Sin(golpe*PI), evadir=Sin(esquiva*PI);
        float gesto=S(0,.25f,t)*(1-S(.55f,.95f,t));
        float marca=accion==Gesto.Marca?gesto:0;
        sigilo=S(0,1,transicionSigilo)*(1-marcha);
        float alerta=this.alerta*(1-sigilo);
        float fuego=accion==Gesto.Fogata?gesto:0;
        float crear=accion==Gesto.Fabricar?gesto:0;
        float vigila=accion==Gesto.Vigilancia?gesto:0;
        float daga=accion==Gesto.Daga?S(0,.17f,t)*(1-S(.47f,.73f,t)):0;
        float corte=daga*S(.17f,.34f,t);
        caida=accion==Gesto.Caida?S(.13f,.76f,t):0;
        float desplome=accion==Gesto.Caida?S(0,.34f,t):0;
        float aire=Sin(fase);
        float carga=potente?S(0,.15f,t)*(1-S(.15f,.42f,t)):0;
        float avance=1.58f*marcha+1.13f*corte;
        bajar=6*aire+36*avance+122*fuego+33*alerta+22*evadir+57*desplome+55*caida+17*crear+16*potencia()+42*carga;
        giro=-.255f*avance-.115f*alerta+.18f*golpeado+.32f*evadir-.34f*fuego-.085f*crear+.055f*tensar+.012f*aire-.77f*caida-.13f*carga;
        deriva=-45*avance+25*golpeado+38*evadir-38*fuego-25*alerta-26*corte-24*caida;
        // En espera activa, mantener el torso sobre la cadera y las manos en alerta.
        erguir=alerta*S(0,1,reposoErguido)*(1-marcha)*(1-Max(golpeado,evadir));
        // Preparación de equipo. La mano y el codo siguen resolviéndose con el mismo rig.
        float bajo=accion==Gesto.Acido ? tirando*S(0,.23f,t) : 0;
        float alto=accion==Gesto.Ralentizante ? tirando*S(0,.22f,t) : 0;
        float firme=accion==Gesto.TiroPesado ? tirando*S(0,.2f,t) : 0;
        bajar+=65*bajo+34*firme;
        giro+=-.14f*bajo+.10f*alto+.09f*firme;
        deriva+=-29*bajo+37*firme;
        viento=55*avance+18*levantar+14*golpeado;
        cadera=new V(guia?326:359,443);
        V frente=Cuerpo(guia?new V(226,247):new V(238,257));
        V atras=Cuerpo(guia?new V(400,252):new V(398,245));
        V agarre=frente+new V(guia?-209:-212,(guia?186:240)+6*aire-102*alerta);
        agarre.X-=(guia?32:48)*erguir;
        agarre+=new V(-46,-46)*marcha+new V(88,63)*daga+new V(-45,-135)*vigila;
        agarre=V.Lerp(agarre,frente+new V(guia?-217:-174,guia?163+3*aire:186+3*aire),sigilo);
        float angulo=(guia?-.096f:-.018f)+.022f*Sin(fase-.4f)-.18f*alerta-.79f*marcha-.33f*carga-.65f*fuego-1.48f*daga-1.42f*desplome;
        angulo+=(guia?.075f:.115f)*erguir;
        angulo+=((guia?-.94f:-.84f)+.014f*aire-angulo)*sigilo;
        angulo*=1-levantar;
        angulo+=.37f*bajo-.22f*alto-.18f*firme*recoger;
        angulo=angulo*(1-recoger)-.24f*recoger;
        agarre=V.Lerp(agarre,frente+new V(-112,321),desplome);
        V objetivo=frente+new V((guia?-369:-355)-9*potencia(),-43-15*potencia());
        objetivo+=new V(26*bajo+17*alto-11*firme,42*bajo-60*alto-12*firme);
        V junto=frente+new V(guia?-150:-166,133);
        junto+=new V(20*firme,-75*alto+46*bajo);
        mano=V.Lerp(V.Lerp(agarre,junto,recoger),objetivo,levantar);
        if(liberada) mano+=new V(55,21)*Sin(PI*tirando);
        float escala=guia?.955f:.88f;
        V centro=guia?new V(742,494):new V(740,492);
        V cima=guia?new V(839,33):new V(840,31);
        V baseArco=guia?new V(802,990):new V(842,958);
        puntaA=mano+R(cima-centro,angulo)*escala;
        puntaB=mano+R(baseArco-centro,angulo)*escala;
        mano.Y-=Max(0,puntaB.Y-suelo+6);
        puntaA=mano+R(cima-centro,angulo)*escala;
        puntaB=mano+R(baseArco-centro,angulo)*escala;
        V neutro=V.Lerp(puntaA,puntaB,(centro.Y-38-cima.Y)/(baseArco.Y-cima.Y));
        V ancla=new V(Cuerpo(new V(guia?295:246,150)).X,mano.Y-38);
        nock=V.Lerp(neutro,ancla,tensar*(!liberada?1:1-S(0,.044f,salida)));
        flecha=Dispara && !liberada && t>=duracion*.39f;
        float listo=alerta*(1-tirando*S(0,duracion*.16f,t));
        V libre=atras+(guia?new V(-108,51):new V(-60,171));
        libre+=new V(-66*listo,3*Sin(fase-.37f)-66*listo);
        libre=V.Lerp(libre,atras+new V(-43,318+3*aire),sigilo);
        libre=V.Lerp(libre,atras+new V(91,223),marcha);
        libre=V.Lerp(libre,atras+new V(-288,-79),marca);
        libre=V.Lerp(libre,atras+new V(guia?-176:-178,guia?-235:-206),vigila);
        libre=V.Lerp(libre,atras+new V(-182,297),fuego);
        libre=V.Lerp(libre,atras+new V(-173,135+12*Sin(25*t)),crear);
        libre=V.Lerp(libre,atras+new V(-68,163),daga);
        libre=V.Lerp(libre,atras+new V(-378,29),corte);
        libre=V.Lerp(libre,atras+new V(24,330),desplome);
        float buscar=duracion<.3f?0:tirando*S(0,duracion*.16f,t)*(1-S(duracion*.16f,duracion*.4f,t));
        libre=V.Lerp(libre,Cuerpo(guia?new V(489,78):new V(433,397)),buscar);
        float tomar=tirando*S(duracion<.3f?0:duracion*.16f,duracion*.39f,t);
        V dedos=liberada?ancla+new V(46,7)*S(0,.065f,salida):nock;
        libre=V.Lerp(libre,dedos,tomar);
        if(liberada)libre.Y+=108*tensar*(1-tensar);
        V codo=Codo(frente,mano,guia?178:147,guia?202:224);
        // Extensión progresiva: el arco se arma cerca del pecho y avanza al tensar.
        codo=V.Lerp(codo,V.Lerp(frente,mano,guia?.47f:.40f),.85f*S(.64f,1,tensar));
        // Trayectoria del codo en el espacio del hombro. Evitar que la IK
        // cambie de lado al pasar por delante del torso.
        V pliegue=guia?new V(47,147):new V(70,132);
        pliegue+=new V(8*listo,-12*listo+3*Sin(fase-.8f));
        pliegue=V.Lerp(pliegue,new V(49,146),sigilo);
        pliegue=V.Lerp(pliegue,new V(128,59),marcha);
        pliegue=V.Lerp(pliegue,new V(-122,56),marca);
        pliegue=V.Lerp(pliegue,new V(63,guia?-138:-122),vigila);
        pliegue.X+=48*Sin(PI*vigila);
        pliegue=V.Lerp(pliegue,new V(-16,154),fuego);
        pliegue=V.Lerp(pliegue,new V(16,148),crear);
        pliegue=V.Lerp(pliegue,new V(86,121),daga);
        pliegue=V.Lerp(pliegue,new V(-171,37),corte);
        pliegue=V.Lerp(pliegue,new V(48,153),desplome);
        pliegue=V.Lerp(pliegue,guia?new V(152,-18):new V(129,55),buscar);
        pliegue=V.Lerp(pliegue,new V(-26,133),tomar);
        pliegue=V.Lerp(pliegue,new V(guia?78:56,guia?-84:-85),tensar);
        if(liberada)
            pliegue+=new V(57,2)*Sin(PI*tensar);
        // El hombro pertenece al pecho incluso al cruzar la mano.
        pliegue+=new V(49,20)*Sin(PI*tensar)*(liberada?0:1);
        // Intersección del círculo del codo con el alcance del antebrazo.
        // Se elige la rama inferior mientras se acerca la cuerda al rostro.
        V alPuno=libre-atras;
        float distancia=Max(1,alPuno.Length());
        float largoMax=guia?211:218;
        float radio=Min(guia?171:153,Max(Max(95,distancia-largoMax),pliegue.Length()));
        V eje=alPuno.LengthSquared()<1?new V(-1,0):alPuno/distancia;
        float cosMin=(radio*radio+distancia*distancia-largoMax*largoMax)/(2*radio*distancia);
        float cosMax=(radio*radio+distancia*distancia-106*106)/(2*radio*distancia);
        V dir=pliegue.LengthSquared()>.01f?V.Normalize(pliegue):new V(1,0);
        float cos=V.Dot(dir,eje);
        if(cos<cosMin || cos>cosMax)
        {
            float lado=V.Dot(dir,Normal(eje))<0?-1:1;
            if(cos<cosMin && alPuno.X<-80)lado=-1;
            cos=Min(1,Max(-1,Max(cosMin,Min(cosMax,cos))));
            dir=cos*eje+lado*Sqrt(Max(0,1-cos*cos))*Normal(eje);
        }
        V otro=atras+dir*radio;
        if(vigila>0)
        {
            // Al levantar el brazo el codo sigue el arco de la manga.
            // Acortar el alcance de la mano evita invertir la articulacion.
            otro=atras+pliegue;
            V delta=libre-otro;
            libre=otro+delta*Min(1,largoMax/Max(1,delta.Length()));
        }
        if(Dispara && !liberada)
        {
            // La mano guía la apertura. El codo recorre un único arco,
            // incluso al pasar por la línea horizontal del hombro.
            float estirar=S(.04f,.40f,tensar);
            float elevar=S(.46f,1,tensar);
            V poseTiro=libre+new V((guia?208:213)+5*elevar,68*(1-elevar)+(guia?15:-5)*elevar);
            otro=V.Lerp(otro,poseTiro,estirar);

        }
        if(liberada)
            otro=V.Lerp(libre+new V(guia?213:218,guia?15:-5),otro,S(0,.11f,salida));
        codoTrasero=otro; brazoProyectado=V.Distance(atras,otro); antebrazoProyectado=V.Distance(libre,otro);
        Brazo(false,frente,codo,mano);
        Base();
        Pieza(684,7,169,1007,centro,mano,angulo,escala);
        Brazo(false,frente,codo,mano,true);
        Cuerda(puntaA,nock); Cuerda(nock,puntaB);
        if(flecha || crear>.36f){
            V pos=flecha?nock:libre+new V(140,-36);
            Pieza(1245,118,92,761,new V(guia?1289:1292,guia?135:146),pos,flecha?PI/2+angulo:1.32f,guia?.77f:.745f);
        }
        if(daga>.28f)
            Pieza(1350,360,156,390,new V(guia?1415:1440,guia?484:436),libre,.06f+1.47f*corte,.82f);
        Brazo(true,atras,otro,libre);
        Palma(libre,libre-otro,true);
        float potencia()=>potente?tensar:0;
    }
}
