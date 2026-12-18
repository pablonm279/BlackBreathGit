using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoSantuario = 14;
    static Material altar;

    internal static bool PrepararAltar()
    {
        if (altar != null) return true;
        var shader = Resources.Load<Shader>("AltarBosque");
        if (!shader || !shader.isSupported) return false;
        altar = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    sealed partial class Modelo
    {
        readonly List<Vector4> llamas = new List<Vector4>();
        Vector3 baseAltar;
        // Coordenadas locales del taller. Z negativo mira al camino.
        Vector3 Estatua(float x,float y,float z) =>
            baseAltar + new Vector3((x-625)*.00365f,.50f+(880-y)*.00355f,z*.00365f);

        void UnirFila(int ancho)
        {
            int i = puntos.Count-1;
            Tri(i-ancho-1,i-1,i);
            Tri(i-ancho-1,i,i-ancho);
        }

        static readonly Color marmol=Tono(226,218,199),
            oro=Tono(201,146,66), tinta=Tono(54,33,24), azul=Tono(31,43,71);

        // Secciones en milésimas de la altura de la figura. El relieve recorre toda la espalda.
        void Tallar(float pliegue, params (float y,float izq,float der,float centro,float radio)[] perfil)
        {
            int n=pliegue>6?64:28;
            for(int j=0;j<perfil.Length;j++)
            {
                var (y,izq,der,centro,radio)=perfil[j];
                for(int i=0;i<=n;i++)
                {
                    float a=(i/(float)n-.5f)*2*Mathf.PI;
                    float s=Mathf.Sin(a), c=Mathf.Cos(a);
                    float x=(izq+der)*.5f+(der-izq)*.5f*s;
                    float ondula=Mathf.Sin(y*.009f+a*3);
                    float onda=Mathf.Cos(12*a+.75f*ondula)+.34f*Mathf.Cos(21*a-y*.005f);
                    float r=Mathf.Min(pliegue,radio*.26f)*onda;
                    // Aplanar los pliegues debajo de la tela y el manto superior.
                    if(pliegue>6)
                    {
                        float centroTela=Mathf.Clamp01((c-.76f)*6);
                        radio=Mathf.Lerp(radio,113+.088f*(y-248),centroTela*Mathf.SmoothStep(0,1,(y-218)/48));
                        r*=1-.82f*centroTela;
                        if(y<370 && c<0) r*=.14f;
                    }
                    var p=Estatua(x+s*r,y,centro-(radio+r)*c);
                    Punto(p,marmol*(.77f+.18f*onda),0,0,1);
                    if(i>0 && j>0) UnirFila(n+1);
                }
            }
        }

        // Cordones, mechones y ribetes continuos de sección circular.
        void Ribete(Color tono,float radio,params Vector3[] camino)
        {
            const int n=8;
            Vector3 eje=Vector3.forward;
            for(int j=0;j<camino.Length;j++)
            {
                var t=(camino[Mathf.Min(j+1,camino.Length-1)]-camino[Mathf.Max(j-1,0)]).normalized;
                if(Mathf.Abs(Vector3.Dot(eje,t))>.99f) eje=Vector3.up;
                var u=Vector3.Cross(t,eje).normalized;
                eje=Vector3.Cross(u,t);
                for(int i=0;i<=n;i++)
                {
                    float a=i*2*Mathf.PI/n;
                    Punto(camino[j]+radio*(Mathf.Sin(a)*u+Mathf.Cos(a)*eje),tono);
                    if(j>0 && i>0) UnirFila(n+1);
                }
            }
        }

        // Volumen continuo. Más muestras en la parte frontal para conservar los rasgos de perfil.
        static float Campana(float x,float radio) => Mathf.Exp(-x*x/(radio*radio));

        static float RelieveFacial(float x,float y,out float tono)
        {
            float M(float cx,float cy,float rx,float ry) => Campana(x-cx,rx)*Campana(y-cy,ry);
            float u=(x-19)/11;
            float arco=-15-2.6f*Campana(x-22,10)+.12f*(x-19);
            float cierre=-3-2.5f*u*u-.6f*u;
            float orbita=M(19,-6,14,9);
            float parpado=Campana(u, .89f)*Campana(y-cierre+3.1f,3.7f);
            float linea=Campana(u,.90f)*Campana(y-cierre,1.04f);
            float ceja=M(19,arco,14,3.6f);
            float p=-6.1f*orbita+4*parpado-1.65f*linea+2.25f*ceja;
            p+=3.3f*M(24,7,13,10)+1.3f*M(15,15,15,13)-1.7f*M(31,23,9,9);

            // Puente, punta y aletas de la nariz con transición suave hacia la mejilla.
            float fosa=M(5.1f,16.7f,2.1f,1.45f);
            p+=6.9f*M(0,3,5.3f,17)+7.2f*M(0,12,6.6f,5.9f)+4.7f*M(6,14,3.6f,3.6f);
            p+=2.8f*M(0,16,2.6f,3.3f)-2.5f*fosa-.85f*M(0,21,1.9f,3.3f);

            // Leve sonrisa, arco del labio y surco del mentón.
            float boca=29.2f-1.94f*Campana(x-15,6)+.48f*Campana(x,3);
            float comisura=M(14,27,2.4f,2.1f);
            float junta=M(0,boca,13,.98f);
            float superior=M(0,boca-1.95f-.84f*Campana(x-4,2.5f),11.6f,2.12f);
            float inferior=M(0,boca+2.38f,10.5f,2.38f);
            p+=2.35f*M(0,27,16,11)+2.6f*superior+3.1f*inferior-1.5f*junta-1.55f*comisura;
            p+=2.1f*M(0,45,12,7)-1.4f*M(0,37,10,3.1f);
            tono=1-.19f*orbita-.58f*linea-.15f*ceja-.37f*fosa-.42f*junta-.22f*comisura
                -.14f*superior-.055f*inferior-.1f*M(0,18,9,2);
            return p;
        }

        void Rostro()
        {
            // La cavidad de la capucha queda detrás de las mejillas.
            Tallar(0,(213,561,689,4,46),(152,566,684,2,44),(106,574,676,-4,44),(76,593,657,-13,29));
            Tallar(0,(224,578,672,0,52),(202,594,656,-18,35),(178,601,649,-26,28),(145,598,652,-32,32));
            // Interpolación cúbica entre las secciones para evitar aristas sobre las mejillas.
            float Curva(float p0,float p1,float p2,float p3,float t,float anterior,float siguiente)
            {
                float h=t*t*(3-2*t);
                return Mathf.Lerp(p1,p2,h)+t*(1-t)*((1-t)*(p2-p0)*anterior-t*(p3-p1)*siguiente);
            }
            var perfil=new (float y,float ancho,float frente,float nuca,int pasos)[]{
                (-65,0,-4,4,1),(-56,26,-27,34,2),(-39,40,-42,49,4),(-22,44,-46,53,4),
                (-11,44,-45,54,5),(0,44,-44,52,11),(10,43,-44,48,6),(20,40,-43,44,10),
                (26,37,-42,40,5),(33,33,-41,33,9),(41,27,-40,21,5),(49,19,-39,4,3),
                (54,11,-36,-13,2),(56,0,-28,-28,2)};
            const int n=64;
            for(int j=1;j<perfil.Length;j++)
            {
                var a=perfil[j-1]; var b=perfil[j];
                for(int k=j==1?0:1;k<=b.pasos;k++)
                {
                    float t=k/(float)b.pasos;
                    float y=Mathf.Lerp(a.y,b.y,t);
                    var p0=perfil[Mathf.Max(0,j-2)];var p3=perfil[Mathf.Min(perfil.Length-1,j+1)];
                    float ta=(b.y-a.y)/(b.y-p0.y),tb=(b.y-a.y)/(p3.y-a.y);
                    float ancho=Curva(p0.ancho,a.ancho,b.ancho,p3.ancho,t,ta,tb);
                    float frente=Curva(p0.frente,a.frente,b.frente,p3.frente,t,ta,tb);
                    float nuca=Curva(p0.nuca,a.nuca,b.nuca,p3.nuca,t,ta,tb);
                    for(int i=0;i<=n;i++)
                    {
                        float v=i*2f/n-1;
                        float angulo=1.18f*v+(Mathf.PI-1.18f)*Mathf.Pow(v,7);
                        float x=ancho*Mathf.Sin(angulo), c=Mathf.Cos(angulo);
                        float z=Mathf.Lerp(frente,nuca,(1-c)*.5f);
                        float tono=1;
                        if(c>0)
                        {
                            float fuerza=Mathf.SmoothStep(0,1,c*1.6f);
                            z-=fuerza*RelieveFacial(Mathf.Abs(x),y,out tono);
                            tono=Mathf.Lerp(1,tono,fuerza);
                        }
                        var p=Estatua(625+x,136+y*.93f+z*.368f,-51+z*.93f-y*.368f);
                        Punto(p,marmol*tono,0,0,2);
                        if(i>0 && (j!=1 || k!=0)) UnirFila(n+1);
                    }
                }
            }
            foreach(int s in new[]{-1,1})
            {
                // Mechones ondulados entre la sien y el borde del capuchón.
                for(int h=0;h<3;h++)
                {
                    var curva=new Vector3[19];
                    for(int j=0;j<curva.Length;j++)
                    {
                        float t=j/18f;
                        float x=22+22*Mathf.SmoothStep(0,1,t*2.5f)+3*h+4*Mathf.Sin(t*11+h*.7f+s*.4f);
                        curva[j]=Estatua(625+s*x,97+112*t,-63-13*t+6*h+4*Mathf.Sin(14*t+s));
                    }
                    Ribete(marmol*(.69f-.11f*h),.021f,curva);
                }
            }
        }

        void Capucha()
        {
            // Arcos sucesivos desde la abertura hasta la nuca, con un borde doblado hacia adentro.
            const int n=32;
            var filas=new (float z,float w,float h,float baseY)[]{
                (-62,54,80,207),(-106,57,67,213),(-111,68,57,220),(-75,72,51,223),
                (-33,77,49,225),(11,78,54,224),(55,70,73,218),(83,56,105,219),
                (94,37,153,223),(90,14,197,227),(86,0,222,222)};
            var orla=new Vector3[n+1];
            for(int j=0;j<filas.Length;j++)
            for(int i=0;i<=n;i++)
            {
                var (z,w,h,b)=filas[j];
                float t=i*2f/n-1,a=t*Mathf.PI*.5f;
                float v=1-Mathf.Cos(a);
                float x=w*Mathf.Sin(a)*(1+.13f*v);
                float y=Mathf.Lerp(h,b,.78f*v+.22f*Mathf.Abs(t));
                var p=Estatua(625+x,y,z+(j<5?23*v:0)+3*Mathf.Cos(15*t));
                if(j==2) orla[i]=p;
                Punto(p,marmol*(j==0?.31f:j==1?.6f:.96f),0,0,1);
                if(i>0 && j>0) UnirFila(n+1);
            }
            Ribete(marmol,.013f,orla);
        }

        void Manto()
        {
            // Manto corto, festoneado en el pecho y más largo sobre la espalda.
            for(int j=0;j<=10;j++)
            for(int i=0;i<=48;i++)
            {
                float a=i*Mathf.PI/24, c=Mathf.Cos(a),s=Mathf.Sin(a),t=j*.1f;
                float pliegue=4*Mathf.Cos(11*a)+6*Mathf.Sin(15*t+3*c);
                float y=188+19*c+t*(119-78*c-49*s*s)+pliegue*.4f;
                float w=59+108*t+pliegue;
                float r=64+46*t+pliegue+Mathf.Max(-c,0)*32;
                Punto(Estatua(625+s*w,y,-r*c),marmol*(.79f+.02f*pliegue),0,0,1);
                if(i>0 && j>0) UnirFila(49);
            }
            // Vueltas del cuello. Los pliegues se cierran por detrás del manto.
            for(int j=0;j<=20;j++)
            for(int i=0;i<=48;i++)
            {
                float t=j/20f,a=i*Mathf.PI/24;
                float x=Mathf.Sin(a),z=Mathf.Cos(a);
                float onda=Mathf.Sin(t*17+2*x+z);
                float r=23+100*Mathf.Sqrt(t)+6*onda;
                float y=180+72*t-22*x*x*t+6*x+4*z;
                Punto(Estatua(625+x*r,y,-z*r-27*(1-t)),marmol*(.72f+.2f*onda),0,0,1);
                if(i>0 && j>0) UnirFila(49);
            }
        }

        void Tabardo()
        {
            Vector3 Tela(float x,float y,float nivel=0) =>
                Estatua(625+x,y,-122-(y-248)*.088f-nivel+
                    Mathf.SmoothStep(0,1,(y-505)/114)*(.0019f*x*x+2.3f*Mathf.Sin(x*.077f+y*.008f)));
            const int n=24;
            var borde=new List<Vector3>();
            for(int j=0;j<=24;j++)
            for(int i=0;i<=n;i++)
            {
                float v=j/24f, lado=2f*i/n-1;
                float y=Mathf.Lerp(239+24*(1-Mathf.Abs(lado)),681+78*(1-Mathf.Abs(lado)),v);
                var p=Tela(lado*Mathf.Lerp(74,86,v),y);
                Punto(p,azul*(.8f+.19f*Mathf.Cos(lado*13+v*2)),0,0,3);
                if(i==0) borde.Insert(0,p);
                if(i==n) borde.Add(p);
                if(i>0 && j>0) UnirFila(n+1);
            }
            Ribete(oro,.009f,borde.ToArray());
            // Canto interior del tejido en los laterales, apoyado sobre el vestido.
            foreach(int lado in new[]{-1,1})
            for(int j=0;j<=24;j++)
            {
                var p=borde[lado<0?24-j:25+j];
                Punto(p,azul*.8f);
                Punto(p+new Vector3(-lado*.034f,0,.119f),azul*.47f);
                if(j>0) UnirFila(2);
            }
            Ribete(oro,.009f,Tela(-86,681),Tela(0,759),Tela(86,681));
            foreach(int s in new[]{-1,1})
                {
                Tramo(Tela(s*72,246,-57),Tela(s*72,246,6),.052f,.047f,oro,12);
                Tramo(Tela(s*72,246,6),Tela(s*72,246,11),.034f,.022f,Tono(244,191,91),10);
            }

            // Bajorrelieve de la vela. Cada silueta tiene frente y cantos modelados.
            void Relieve(Color tono,float altura,params (float x,float y)[] figura)
            {
                float cx=0,cy=0;
                foreach(var p in figura){cx+=p.x;cy+=p.y;}
                int k=puntos.Count;
                Punto(Tela(cx/figura.Length,cy/figura.Length,altura+1),tono);
                for(int i=0;i<=figura.Length;i++)
                {
                    var (x,y)=figura[i%figura.Length];
                    Punto(Tela(x,y,altura),tono);
                    Punto(Tela(x,y,altura-6),tono*.52f);
                    if(i==0)continue;
                    int b=k+i*2+1;
                    Tri(k,b-2,b);Tri(b-2,b-1,b);Tri(b-1,b,b+1);
                }
            }
            var campo=Tono(239,182,85);
            Relieve(campo,6,(-67,493),(-67,383),(-62,363),(-49,349),(-35,345),(-26,324),
                (0,303),(26,324),(35,345),(49,349),(62,363),(67,383),(67,493));
            Relieve(tinta,11,(-28,470),(28,470),(18,482),(-18,482));
            Relieve(tinta,11,(-13,436),(13,436),(13,469),(-13,469));
            Relieve(tinta,11,(0,382),(13,406),(12,421),(0,431),(-13,421),(-14,406));
            Relieve(campo,14,(0,406),(6,423),(0,431),(-6,423));
            for(int i=-4;i<=4;i++)
            {
                float a=i*.52f,s=Mathf.Sin(a),c=Mathf.Cos(a);
                float largo=i==0?79:54;
                Relieve(tinta,11,(s*23-4*c,401-c*27-4*s),(s*largo,401-c*largo),
                    (s*23+4*c,401-c*27+4*s));
            }
        }

        void Brazo(int lado)
        {
            // Hombro, codo, antebrazo, palma. Cada sección lleva su propio radio de profundidad.
            var anillos=new (float x,float y,float r,float profundidad)[]{
                (65,271,56,0),(98,285,62,-9),(124,319,51,-22),(150,349,39,-44),
                (171,349,30,-65),(199,341,23,-87),(213,336,15,-102),(239,333,18,-115),(255,332,10,-123)};
            const int n=16;
            for(int j=0;j<anillos.Length;j++)
            {
                var (x,y,r,z)=anillos[j];
                for(int i=0;i<=n;i++)
                {
                    float a=i*2*Mathf.PI/n, h=Mathf.Sin(a);
                    var p=Estatua(625+lado*x,y+h*r,z-Mathf.Cos(a)*r);
                    Punto(p,marmol,0,0,1);
                    if(i>0 && j>0) UnirFila(n+1);
                }
            }
            for(int k=0;k<3;k++)
            {
                float x=178+k*10;
                Tramo(Estatua(625+lado*x,348-k*3,-75-k*8),Estatua(625+lado*(x+8),346-k*3,-82-k*8),
                    .109f-k*.011f,.103f-k*.011f,marmol,12);
            }
            var marfil=Tono(230,211,184);
            for(int i=0;i<5;i++)
            {
                float z=-108-i*8, largo=i==4?16:30-Mathf.Abs(i-2)*4;
                var inicio=Estatua(625+lado*(i==4?228:249),332,z);
                var medio=inicio+new Vector3(lado*largo*.003f,.013f,-.006f);
                Tramo(inicio,medio,.019f,.015f,marfil,5);
                Tramo(medio,medio+new Vector3(lado*.036f,.045f,0),.015f,.008f,marfil,5);
            }
            var palma=Estatua(625+lado*250,300,-128);
            llamas.Add(new Vector4(palma.x,palma.y,palma.z,.47f));
            // Los pliegues de la manga caen detrás del antebrazo.
            float X(float x)=>625+lado*x;
            void Manga(params (float y,float a,float b,float z,float r)[] filas)
            {
                for(int j=0;j<filas.Length;j++)
                {
                    var f=filas[j];
                    filas[j]=(f.y,X(lado<0?f.b:f.a),X(lado<0?f.a:f.b),f.z,f.r);
                }
                Tallar(5,filas);
            }
            Manga((309,111,116,5,2),(350,104,174,-15,48),(397,98,173,-2,47),
                (455,98,164,9,37),(512,106,150,17,28),(549,119,142,18,19),(574,130,135,23,2));
        }

        void Losa(float ancho,float fondo,float altura,float y,float z,Color color)
        {
            // Junta, bisel y plano superior de cada escalón.
            var bordes=new[]{new Vector2(.03f,0),new Vector2(0,.018f),new Vector2(0,altura-.022f),
                new Vector2(.025f,altura),new Vector2(ancho,altura)};
            for(int j=0;j<bordes.Length;j++)
            for(int i=0;i<=8;i++)
            {
                float a=Mathf.PI*i/4;
                float x=Mathf.Sin(a),d=-Mathf.Cos(a);
                float w=ancho-bordes[j].x,h=Mathf.Max(0,fondo-bordes[j].x);
                var p=baseAltar+new Vector3(Mathf.Clamp(2*x,-1,1)*w-Mathf.Sign(x)*Mathf.Abs(x*d)*.13f,
                    y+bordes[j].y,z+Mathf.Clamp(2*d,-1,1)*h-Mathf.Sign(d)*Mathf.Abs(x*d)*.13f);
                Punto(p,color*(j==0?.33f:j==1?.62f:1),p.x,p.z,5);
                if(j>0 && i>0) UnirFila(9);
            }
        }

        void Ramo(Vector3 centro)
        {
            for(int f=0;f<4;f++)
            {
                float a=f*2.1f;
                var p=centro+new Vector3(Mathf.Sin(a)*.107f,.06f+R(0,.09f),Mathf.Cos(a)*.094f);
                for(int j=0;j<9;j++)
                {
                    float t=j*2.4f+a;
                    var eje=new Vector3(Mathf.Cos(t),0,Mathf.Sin(t));
                    var lado=Vector3.Cross(eje,Vector3.up)*.032f;
                    var color=j<6?Tono(245,227,197):Tono(91,103,54);
                    var fin=p+eje*(j<6?.108f:.17f)+Vector3.up*(j<6?.04f:-.077f);
                    int k=puntos.Count;
                    var borde=(p+fin)*.5f+Vector3.up*.047f;
                    Punto(p,color*.57f); Punto(borde-lado,color); Punto(fin,color); Punto(borde+lado,color);
                    Tri(k,k+1,k+2);Tri(k,k+2,k+3);
                }
                Tramo(p,p+Vector3.up*.083f,.025f,.015f,Tono(229,161,57),5);
            }
        }

        // Una enredadera corta que sigue el borde del hombro y cae sobre la manga.
        void Hiedra()
        {
            var tallo = new[]{
                Estatua(719,210,8), Estatua(722,197,-24), Estatua(732,203,-48),
                Estatua(744,211,-62), Estatua(758,221,-65), Estatua(761,242,-68),
                Estatua(750,261,-77), Estatua(750,285,-79), Estatua(763,309,-79),
                Estatua(766,335,-86), Estatua(759,361,-83), Estatua(766,388,-68),
                Estatua(764,408,-54)};
            Ribete(Tono(84,75,43),.0065f,tallo);
            for(int i=1;i<tallo.Length;i++)
            {
                float lado=i%2==0?1:-1;
                var raiz=tallo[i]-Vector3.forward*.005f;
                var punta=new Vector3(lado*(.69f+.28f*Mathf.Sin(i*4)), -.73f,-.27f).normalized;
                var ancho=Vector3.Cross(punta,Vector3.forward).normalized;
                float largo=.135f*(1-.46f*i/tallo.Length)*(.91f+.16f*Mathf.Sin(i*1.8f));
                var hoja=Color.Lerp(Tono(65,76,41),Tono(119,122,60),.5f+.42f*Mathf.Cos(i*4));
                Vector3 Hoja(float x,float y,float z)=>raiz+largo*(punta*y+ancho*x-Vector3.forward*z);
                int k=puntos.Count;
                Punto(Hoja(0,.39f,.14f),hoja*1.23f);
                Punto(raiz,hoja*.45f);
                Punto(Hoja(-.36f,-.05f,0),hoja*.72f);
                Punto(Hoja(-.31f,.24f,.05f),hoja);
                Punto(Hoja(-.55f,.49f,0),hoja*.85f);
                Punto(Hoja(-.22f,.55f,.02f),hoja);
                Punto(Hoja(.05f,1,-.055f),hoja*1.15f);
                Punto(Hoja(.23f,.54f,.04f),hoja);
                Punto(Hoja(.54f,.42f,0),hoja*.82f);
                Punto(Hoja(.30f,.23f,.065f),hoja);
                Punto(Hoja(.35f,-.04f,0),hoja*.67f);
                for(int j=1;j<=10;j++) Tri(k,k+j,k+1+j%10);
            }
        }

        void ConstruirSantuario()
        {
            baseAltar=Pie(0,1.42f);
            var caliza=Tono(145,126,108);
            Losa(1.81f,.70f,.33f,-.21f,-.18f,caliza);
            Losa(1.72f,.65f,.13f,.12f,-.125f,caliza);
            Losa(1.64f,.53f,.18f,.25f,.01f,caliza*.75f);
            Losa(1.68f,.57f,.07f,.43f,.01f,caliza*1.17f);
            manchas.Add(new Vector4(0,1.19f,2.32f,1.08f));
            inicioFoco=puntos.Count;
            Tallar(11,(881,457,793,0,139),(847,478,772,3,135),(801,493,757,5,129),(747,499,751,5,123),
                (675,505,745,7,116),(603,507,743,5,110),(541,502,748,4,107),(472,504,746,4,99),(403,518,732,0,84),
                (346,515,735,0,92),(292,516,732,0,96),(245,513,735,0,81),(210,564,686,4,49),(187,601,649,0,22));
            int inicioCabeza=puntos.Count;
            Rostro();
            Capucha();
            var nuca=Estatua(625,192,-26);
            for(int i=inicioCabeza;i<puntos.Count;i++)
                puntos[i]=nuca+(puntos[i]-nuca)*.85f;
            Manto();
            Tabardo();
            Hiedra();
            Brazo(-1);
            Brazo(1);
            finFoco=puntos.Count;
            foreach(int lado in new[]{-1,1})
            {
                Ramo(baseAltar+new Vector3(lado*1.05f,.5f,-.33f));
                Ramo(baseAltar+new Vector3(lado*.71f,.25f,-.63f));
                for(int i=0;i<7;i++)
                {
                    bool arriba=i<4;
                    var b=baseAltar+new Vector3(lado*(arriba?1.25f+.107f*i:.94f+.13f*(i-4)),
                        arriba?.50f:.25f,arriba?-.22f+.13f*(i%2):-.65f);
                    var cima=b+Vector3.up*R(.14f,.41f);
                    Tramo(b,cima,.056f,.051f,Tono(243,203,135),9);
                    Tramo(b,b+Vector3.up*.016f,.076f,.056f,Tono(206,160,104),8);
                    var gota = cima + new Vector3(.015f,0,-.045f);
                    Tramo(gota,gota-Vector3.up*R(.04f,.115f),.016f,.008f,Tono(255,223,156),5);
                    Tramo(cima,cima+Vector3.up*.033f,.009f,.007f,carbon,4);
                    llamas.Add(new Vector4(cima.x,cima.y+.015f,cima.z,.115f));
                }
            }
            for(int i=0;i<llamas.Count;i++) Fuego(llamas[i],i);
            // Dejar libre el aro delantero y encajar las esquinas traseras en el claro.
            var ajuste = new Vector3(.93f,.89f,.84f);
            for(int i=0;i<puntos.Count;i++)
            {
                // Anclar el desgaste a la piedra independientemente de la altura del terreno.
                if(uv[i].z==1 || uv[i].z==3)
                    uv[i]=new Vector3(puntos[i].x,puntos[i].y-baseAltar.y,uv[i].z);
                puntos[i]=baseAltar+Vector3.Scale(puntos[i]-baseAltar,ajuste);
            }
            for(int i=0;i<llamas.Count;i++)
            {
                var centro=baseAltar+Vector3.Scale((Vector3)llamas[i]-baseAltar,ajuste);
                llamas[i]=new Vector4(centro.x,centro.y,centro.z,llamas[i].w);
            }
        }

        // Llama volumétrica. El shader mueve únicamente los anillos superiores de la malla.
        void Fuego(Vector4 l,int indice)
        {
            int n=l.w>.2f?10:6;
            float fase=indice*2.39996f;
            var filas = new (float h,float r)[]{(0,0),(.09f,.14f),(.21f,.16f),(.33f,.14f),(.43f,.105f),
                (.54f,.077f),(.65f,.055f),(.75f,.043f),(.84f,.032f),(.93f,.015f),(1,0)};
            for(int j=0;j<filas.Length;j++)
            for(int i=0;i<=n;i++)
            {
                var (h,r)=filas[j];
                float a=2*Mathf.PI*i/n;
                var p=(Vector3)l+l.w*new Vector3(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r);
                Punto(p,new Color(l.w,1,1),fase,h,6);
                if(i>0 && j>0) UnirFila(n+1);
            }
        }

        void AgregarLlamas()
        {
            for(int i=0;i<llamas.Count;i++)
            {
                var l=llamas[i];
                int k=puntos.Count;
                for(int j=0;j<4;j++)
                {
                    float u=j%2,v=j/2;
                    var p=new Vector3(l.x+(u-.5f)*l.w*2,l.y+(v-.35f)*l.w*2,l.z);
                    Punto(p,Color.white,u,v,l.w>.2f?10+i:30+i);
                }
                Tri(k,k+1,k+2);Tri(k+1,k+2,k+3);
            }
        }
    }
}
