using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoComercio = 6;
    static Material mercado;
    internal static bool PrepararComercio()
    {
        if (mercado != null) return true;
        var shader=Resources.Load<Shader>("PuestoBosque");
        if (!shader || !shader.isSupported) return false;
        mercado=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        return true;
    }

    sealed partial class Modelo
    {
        List<Vector4> movimientoPuesto;
        static readonly Color nogal=Tono(96,59,37), pino=Tono(155,110,68),
            lona=Tono(179,159,125), verde=Tono(67,84,78), cuero=Tono(75,42,28),
            laton=Tono(218,173,92), crin=Tono(45,34,29);

        void Tabla(Vector3 centro,Vector3 tam,Color tono,Quaternion giro)
        {
            // Cada cara tiene sus propias normales y veta.
            for(int eje=0;eje<3;eje++)
            for(int lado=-1;lado<=1;lado+=2)
            {
                int k=puntos.Count;
                for(int i=0;i<4;i++)
                {
                    Vector3 p=Vector3.zero;
                    p[eje]=lado;
                    p[(eje+1)%3]=(i==0||i==3)?-1:1;
                    p[(eje+2)%3]=(i<2?-1:1)*lado;
                    Punto(centro+giro*Vector3.Scale(p,tam)*.5f,tono,p.x,p.y,2);
                }
                Tri(k,k+1,k+2);Tri(k,k+2,k+3);
            }
        }

        void Bulto(Vector3 centro,Vector3 radios,Color tono,Quaternion giro,int n=9)
        {
            for(int j=0;j<=6;j++)
            for(int i=0;i<=n;i++)
            {
                float a=i*2*Mathf.PI/n,t=(j-3)*Mathf.PI/6;
                float r=Mathf.Cos(t);
                var eje=new Vector3(Mathf.Sin(a)*r,Mathf.Sin(t),Mathf.Cos(a)*r);
                Punto(centro+giro*Vector3.Scale(radios,eje),tono*(.84f+.14f*eje.y));
                if(i>0&&j>0) UnirFila(n+1);
            }
        }

        void Balanza(Vector3 centro)
        {
            int inicioCartel=puntos.Count;
            var giro=Quaternion.Euler(14,0,0);
            Vector3 P(float x,float y,float z=-.07f)=>centro+giro*new Vector3(x,y,z);
            var placa=Tono(70,42,26);
            // Las dos tablas exteriores van biseladas hasta el marco.
            for(int i=-1;i<=1;i++)
                Tabla(P(0,i*.173f,0),new Vector3(1.27f,.17f,.095f),placa,giro);
            for(int s=-1;s<=1;s+=2)
            {
                int k=puntos.Count;
                for(int j=0;j<2;j++)
                {
                    float w=j==0?.637f:.502f,y=s*(j==0?.261f:.438f);
                    Punto(P(-w,y,-.0475f),placa,-1,2*j-1,2);
                    Punto(P(w,y,-.0475f),placa,1,2*j-1,2);
                    Punto(P(w,y,.0475f),placa,1,2*j-1,2);
                    Punto(P(-w,y,.0475f),placa,-1,2*j-1,2);
                }
                for(int j=0;j<4;j++)
                {
                    int a=k+j,b=k+(j+1)%4;
                    Tri(a,b,a+4);Tri(b,b+4,a+4);
                }
                Tri(k+4,k+5,k+6);Tri(k+4,k+6,k+7);
            }
            var borde=new[]{new Vector2(-.5f,-.44f),new Vector2(-.64f,-.28f),new Vector2(-.64f,.28f),
                new Vector2(-.5f,.44f),new Vector2(.5f,.44f),new Vector2(.64f,.28f),
                new Vector2(.64f,-.28f),new Vector2(.5f,-.44f),new Vector2(-.5f,-.44f)};
            for(int j=1;j<borde.Length;j++)
                Tramo(P(borde[j-1].x,borde[j-1].y),P(borde[j].x,borde[j].y),.028f,.028f,laton*.61f,6);
            var dorado=Tono(233,207,153);
            Tramo(P(0,-.29f),P(0,.239f),.049f,.026f,dorado,8);
            Tramo(P(-.16f,-.31f),P(.16f,-.31f),.04f,.04f,dorado,8);
            Bulto(P(0,.292f),Vector3.one*.055f,dorado,giro);
            foreach(int s in new[]{-1,1})
            {
                float x=s*.353f;
                Tramo(P(0,.17f),P(x,.21f),.039f,.025f,dorado,7);
                for(int l=-1;l<=1;l+=2)
                    Tramo(P(x,.207f),P(x+l*.154f,-.078f),.013f,.014f,dorado,5);
                Tramo(P(x,-.178f),P(x,-.078f),.065f,.17f,dorado,14);
                Tramo(P(x-.167f,-.076f),P(x+.167f,-.076f),.018f,.018f,dorado,6);
            }
            for(int i=inicioCartel;i<puntos.Count;i++)
                puntos[i]=centro+(puntos[i]-centro)*1.13f;
        }

        void Toldo(Vector3 baseTienda)
        {
            // Nueve paños tensados sobre la cumbrera. El faldón se mueve con el viento.
            Vector3 Techo(float x,float v)
            {
                float caida=Mathf.Abs(v);
                return baseTienda+new Vector3(x,2.15f-.54f*caida-.105f*Mathf.Sin(caida*Mathf.PI)
                    -.06f*(1-x*x*.5f)+.015f*Mathf.Cos(19*x),v*.76f);
            }
            for(int panel=0;panel<9;panel++)
            {
                Color tela=panel%2==0?verde:lona;
                for(int j=0;j<=14;j++)
                for(int i=0;i<=6;i++)
                {
                    float u=i/6f,x=(panel+u-4.5f)*.322f;
                    var p=Techo(x,1-Mathf.Min(j,12)/6f);
                    float vuelo=Mathf.Max(0,j-12)*.5f;
                    p.y-=vuelo*(.156f+.075f*Mathf.Sin(Mathf.PI*u));
                    p.z-=vuelo*.03f;
                    Punto(p,tela*(i==0||i==6?.74f:1),u,vuelo,3);
                    if(i>0&&j>0) UnirFila(7);
                }
                int fila=puntos.Count-7;
                for(int i=0;i<6;i++)
                {
                    var a=puntos[fila+i];
                    var b=puntos[fila+1+i];
                    int k=puntos.Count;
                    foreach(var p in new[]{a,b,b+Vector3.up*.021f,a+Vector3.up*.021f})
                        Punto(p-Vector3.forward*.005f,laton,0,1,3);
                    Tri(k,k+1,k+2);Tri(k,k+2,k+3);
                }
            }
            for(int j=-1;j<=1;j++)
            {
                var a=Techo(-1.52f,j);
                var b=Techo(1.52f,j);
                Tramo(a-Vector3.up*.05f,b-Vector3.up*.05f,.044f,.044f,nogal,8,true);
                foreach(int s in new[]{-1,1})
                {
                    var alto=Techo(s*1.32f,j);
                    var pie=Pie(alto.x,alto.z);
                    Tramo(pie-Vector3.up*.08f,alto+Vector3.up*.112f,.058f,.046f,roble,8,true);
                    Atadura(alto,Vector3.up,.064f);
                    manchas.Add(new Vector4(pie.x,pie.z,.24f,.24f));
                }
            }
            foreach(int s in new[]{-1,1})
            {
                var a=Techo(1.32f*s,0);
                Tramo(a,Techo(1.32f*s,-1),.042f,.048f,nogal,7,true);
                Tramo(a,Techo(1.32f*s,1),.042f,.048f,nogal,7,true);
                var amarre=Pie(s*1.94f,1.22f);
                Tramo(amarre-Vector3.up*.05f,amarre+new Vector3(s*.06f,.24f,0),.045f,.037f,nogal);
                Tramo(a+Vector3.up*.06f,amarre+Vector3.up*.16f,.014f,.012f,cuerda,5);
                Tramo(Techo(.41f*s,-1),Techo(.41f*s,-1)+new Vector3(0,.38f,-.03f),.04f,.04f,nogal);
            }
            inicioFoco=puntos.Count;
            Balanza(baseTienda+new Vector3(0,1.87f,-.975f));
            finFoco=puntos.Count;
        }

        void Mostrador(Vector3 p,int lado)
        {
            var q=Quaternion.Euler(0,lado*9,0);
            Vector3 P(float x,float y,float z)=>p+q*new Vector3(x,y,z);
            void Madera(float x,float y,float z,float w,float h,float d,Color c)=>
                Tabla(P(x,y,z),new Vector3(w,h,d),c,q);
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2) Madera(.47f*i,.27f,.18f*j,.077f,.66f,.074f,nogal);
            for(int j=0;j<4;j++)
                Madera(0,.126f+.129f*j,-.186f,1,.123f,.056f,pino*R(.59f,.94f));
            for(int j=-1;j<=1;j++) Madera(0,.591f,.159f*j,1.135f,.066f,.152f,pino);
            foreach(int s in new[]{-1,1})
            {
                Madera(s*.439f,.309f,-.224f,.066f,.512f,.037f,nogal);
                for(int j=0;j<2;j++)
                    Tramo(P(s*.439f,.112f+.396f*j,-.24f),P(s*.439f,.112f+.396f*j,-.257f),.017f,.015f,hierro,6);
            }
            Madera(.18f*lado,.633f,0,.4f,.019f,.5f,lado>0?verde:Tono(115,68,51));
            Madera(.18f*lado,.432f,-.252f,.4f,.405f,.023f,lado>0?verde:Tono(115,68,51));
            Madera(.18f*lado,.267f,-.269f,.399f,.026f,.012f,laton);
            if(lado<0)
            {
                for(int j=0;j<3;j++)
                {
                    var a=P(-.32f,.72f+(j==2?.137f:0),j==0?-.093f:j==1?.093f:0);
                    var b=a+q*Vector3.right*.46f;
                    Tramo(a,b,.09f,.09f,j==0?verde:j==1?lona:Tono(153,65,46),10);
                    Tramo(Vector3.Lerp(a,b,.45f),Vector3.Lerp(a,b,.54f),.095f,.095f,cuerda,10);
                }
            }
            else
            {
                for(int i=0;i<3;i++)
                {
                    var a=P(.05f+i*.136f,.653f,i%2==1?-.07f:.061f);
                    var color=i==1?Tono(137,72,40):Tono(60,101,80);
                    Bulto(a+Vector3.up*.078f,new Vector3(.082f,.122f,.081f),color,q);
                    Tramo(a+Vector3.up*.15f,a+Vector3.up*.276f,.036f,.029f,color,8);
                    Tramo(a+Vector3.up*.25f,a+Vector3.up*.285f,.037f,.035f,corte,7);
                }
            }
            var c=P(-lado*.291f,.706f,.028f);
            Tramo(c-Vector3.up*.08f,c+Vector3.up*.063f,.138f,.174f,pino,12);
            for(int i=0;i<10;i++)
            {
                float t=i*2.4f;
                Bulto(c+new Vector3(.11f*Mathf.Sin(t),.078f,.11f*Mathf.Cos(t)),Vector3.one*.049f,
                    lado>0?Tono(137,74,53):Tono(168,131,76),q,6);
            }
            manchas.Add(new Vector4(p.x,p.z,.85f,.48f));
        }
        void Caballo(int lado,Vector3 centro,Color capa)
        {
            var giro=Quaternion.Euler(0,90+lado*39,0);
            Vector3 P(float x,float y,float z=0)=>centro+giro*new Vector3(x,y,z);
            void Forma(float x,float y,float z,float rx,float ry,float rz,Color c,float angulo=0)=>
                Bulto(P(x,y,z),new Vector3(rx,ry,rz),c,giro*Quaternion.Euler(0,0,angulo));
            void Animar(int inicio,Vector3 pivote,int modo)
            {
                while(movimientoPuesto.Count<inicio) movimientoPuesto.Add(Vector4.zero);
                for(int j=inicio;j<puntos.Count;j++)
                {
                    var d=puntos[j]-pivote;
                    movimientoPuesto.Add(new Vector4(d.x,d.y,d.z,lado*modo));
                }
            }
            // Secciones continuas para el lomo, pecho y grupa. La arista de cierre queda debajo.
            void Perfil(Color color,Vector3 eje,int n,
                params (float x,float y,float z,float r,float ancho)[] cortes)
            {
                for(int j=0;j<cortes.Length;j++)
                {
                    var (x,y,z,r,w)=cortes[j];
                    for(int i=0;i<=n;i++)
                    {
                        float a=2*Mathf.PI*i/n;
                        var v=eje*(-r*Mathf.Cos(a))+Vector3.forward*(w*Mathf.Sin(a));
                        Punto(P(x+v.x,y+v.y,z+v.z),color*(.89f-.11f*Mathf.Cos(a)),x,y,4);
                        if(j>0 && i>0) UnirFila(n+1);
                    }
                }
            }
            Perfil(capa,Vector3.up,16,
                (-.53f,.77f,0,.021f,.02f),(-.488f,.76f,0,.129f,.113f),
                (-.397f,.768f,0,.184f,.171f),(-.306f,.777f,0,.19f,.168f),
                (-.19f,.772f,0,.164f,.137f),(-.085f,.742f,0,.184f,.153f),
                (.07f,.723f,0,.207f,.169f),(.184f,.738f,0,.22f,.155f),
                (.292f,.758f,0,.23f,.149f),(.397f,.751f,0,.174f,.121f),
                (.452f,.766f,0,.092f,.076f),(.46f,.77f,0,.003f,.003f));
            // La caña queda estrecha entre la articulación y el menudillo.
            for(int delante=-1;delante<=1;delante+=2)
            for(int pie=-1;pie<=1;pie+=2)
            {
                bool trasera=delante<0;
                float x=trasera?-.334f:.317f,z=pie*.093f;
                float paso=pie*lado*(trasera?.058f:.042f);
                float rodilla=x+(trasera?-.055f:.004f)+paso*.48f;
                float talon=x+paso-(trasera?.037f:0);
                var d=P(talon,0,z);
                d=Pie(d.x,d.z);
                float y=d.y-centro.y;
                Perfil(capa,Vector3.right,10,(x,.811f,z,.103f,.054f),
                    (x,.696f,z,trasera?.149f:.107f,.075f),
                    (x+(trasera?.039f:-.019f),.567f,z,trasera?.11f:.069f,.061f),
                    (x+(trasera?.077f:-.017f),.477f,z,.068f,.05f),
                    (rodilla,.324f+y*.33f,z,.044f,.039f),
                    (rodilla,.278f+y*.42f,z,.035f,.032f));
                Perfil(crin,Vector3.right,10,(rodilla,.278f+y*.42f,z,.035f,.032f),
                    (Mathf.Lerp(rodilla,talon,.55f),.211f+y*.7f,z,.026f,.024f),
                    (talon-.014f,.122f+y,z,.034f,.031f),(talon+.008f,.062f+y,z,.024f,.023f));
                Perfil(carbon,Vector3.right,9,(talon,.078f+y,z,.033f,.032f),
                    (talon+.016f,.017f+y,z,.052f,.041f),(talon+.016f,y-.009f,z,.051f,.042f));
                manchas.Add(new Vector4(d.x,d.z,.127f,.114f));
            }
            // Carga ceñida a la silla, con cuero y correas curvadas sobre las alforjas.
            Forma(-.058f,.898f,0,.268f,.071f,.187f,lado<0?verde:Tono(102,71,56));
            for(int s=-1;s<=1;s+=2)
            {
                Tabla(P(-.059f,.782f,s*.155f),new Vector3(.381f,.219f,.028f),cuero,giro);
                Forma(-.064f,.795f,s*.186f,.182f,.121f,.071f,lona*.79f);
                for(int f=-1;f<=1;f+=2)
                {
                    float cincha=-.07f+f*.097f;
                    Ribete(cuero,.012f,P(cincha,.921f,s*.128f),P(cincha,.88f,s*.225f),
                        P(cincha,.803f,s*.253f),P(cincha,.711f,s*.232f),P(cincha,.682f,s*.171f));
                    Forma(cincha,.777f,s*.255f,.014f,.014f,.006f,laton);
                }
            }
            Tramo(P(-.169f,.999f,-.188f),P(-.169f,.999f,.188f),.076f,.076f,pino*.78f,12);
            for(int s=-1;s<=1;s+=2)
                Tramo(P(-.169f,.999f,s*.09f),P(-.169f,.999f,s*.118f),.079f,.079f,cuero,12);
            int desde=puntos.Count;
            var raiz=P(-.465f,.849f);
            Perfil(crin,Vector3.right,10,(-.443f,.883f,0,.039f,.044f),(-.53f,.786f,0,.049f,.051f),
                (-.574f,.648f,0,.05f,.049f),(-.581f,.481f,.008f,.048f,.055f),
                (-.592f,.348f,.016f,.043f,.037f),(-.626f,.218f,.011f,.011f,.012f));
            Animar(desde,raiz,2);
            desde=puntos.Count;
            Perfil(capa,Vector3.right,14,(.293f,.741f,0,.139f,.111f),(.312f,.868f,0,.146f,.122f),
                (.354f,.98f,0,.137f,.096f),(.376f,1.08f,0,.113f,.078f),
                (.414f,1.18f,0,.104f,.074f),(.471f,1.256f,0,.084f,.066f),
                (.509f,1.306f,0,.055f,.055f),(.527f,1.319f,0,.02f,.026f));
            // Línea de crin que cae hacia el costado visible.
            Perfil(crin,Vector3.right,9,(.172f,.931f,0,.011f,.019f),(.215f,1.015f,0,.042f,.048f),
                (.263f,1.128f,0,.045f,.047f),(.321f,1.226f,0,.052f,.044f),
                (.418f,1.306f,0,.046f,.05f),(.511f,1.348f,0,.038f,.037f));
            for(int j=0;j<9;j++)
            {
                float t=j/8f;
                float x=.238f+.24f*t, y=1.084f+.27f*Mathf.Sin(t*1.54f);
                Tramo(P(x,y,lado*.023f),P(x-.046f,y-.11f-.022f*Mathf.Sin(j*4),lado*.083f),
                    .039f,.007f,crin,7);
            }
            // Eje oblicuo desde la nuca a los ollares. La quijada se recoge bajo el pómulo.
            Vector3 Cabeza(float d,float alto,float z)=>P(.513f+.56f*d+.8285f*alto,1.303f-.8285f*d+.56f*alto,z);
            var cara=new (float d,float puente,float mandibula,float ancho)[]{
                (-.058f,0,-.021f,.014f),(-.029f,.054f,-.073f,.059f),(.018f,.085f,-.101f,.076f),
                (.068f,.093f,-.125f,.092f),(.112f,.087f,-.131f,.095f),(.149f,.075f,-.12f,.085f),
                (.205f,.067f,-.085f,.065f),(.258f,.062f,-.064f,.053f),(.316f,.06f,-.056f,.052f),
                (.354f,.064f,-.059f,.064f),(.388f,.057f,-.053f,.063f),(.416f,.043f,-.041f,.051f),
                (.431f,.026f,-.012f,.036f),(.436f,.01f,.01f,0)};
            const int segmentos=20;
            for(int j=0;j<cara.Length;j++)
            for(int i=0;i<=segmentos;i++)
            {
                var (d,alto,bajo,w)=cara[j];
                float a=i*2*Mathf.PI/segmentos, c=-Mathf.Cos(a),z=w*Mathf.Sin(a);
                float h=Mathf.Lerp(bajo,alto,.5f+.5f*c);
                Color pelo=Color.Lerp(capa,Tono(57,49,45),Mathf.SmoothStep(0,1,(d-.285f)/.12f));
                if(lado<0 && c>.98f && d>.035f && d<.325f) pelo=Tono(193,179,154);
                Punto(Cabeza(d,h,z),pelo*(.86f+.14f*c),d,h,4);
                if(i>0 && j>0) UnirFila(segmentos+1);
            }
            // Muserola y testera siguiendo la sección del hueso nasal.
            void Correa(float d,float alto,float bajo,float w)
            {
                for(int j=0;j<2;j++)
                for(int i=0;i<=segmentos;i++)
                {
                    float a=i*2*Mathf.PI/segmentos;
                    Punto(Cabeza(d+j*.019f,Mathf.Lerp(bajo,alto,.5f-.5f*Mathf.Cos(a)),w*Mathf.Sin(a)),cuero);
                    if(i>0 && j>0) UnirFila(segmentos+1);
                }
            }
            Correa(.284f,.066f,-.066f,.058f);
            Correa(.025f,.096f,-.123f,.092f);
            var ojo=Tono(25,20,17);
            foreach(int s in new[]{-1,1})
            {
                void Detalle(float d,float h,float z,float largo,float alto,float ancho,Color tinte,float angulo)=>
                    Bulto(Cabeza(d,h,s*z),new Vector3(largo,alto,ancho),tinte,giro*Quaternion.Euler(0,0,angulo),8);
                // Orejas lanceoladas, con centro hundido y puntas oscuras.
                float punta=.522f+.025f*s;
                Perfil(capa,Vector3.right,9,(.486f,1.31f,s*.047f,.027f,.018f),
                    (.49f,1.365f,s*.057f,.035f,.022f),(.498f,1.405f,s*.072f,.024f,.018f),
                    (punta,1.459f,s*.083f,.002f,.002f));
                Tramo(P(.524f,1.363f,s*.058f),P(punta,1.446f,s*.082f),.014f,.003f,crin,6);
                Detalle(.09f,.026f,.087f,.033f,.026f,.013f,capa*.64f,-20);
                Detalle(.094f,.024f,.098f,.02f,.012f,.008f,ojo,-24);
                Detalle(.089f,.03f,.105f,.004f,.003f,.002f,lona,0);
                Detalle(.359f,.026f,.055f,.023f,.013f,.008f,ojo,-55);
                Ribete(ojo,.0036f,Cabeza(.374f,-.021f,s*.058f),Cabeza(.411f,-.019f,s*.052f),
                    Cabeza(.427f,-.016f,s*.026f),Cabeza(.43f,-.014f,0));
                Ribete(cuero,.007f,Cabeza(.039f,-.016f,s*.092f),Cabeza(.119f,-.049f,s*.094f),
                    Cabeza(.204f,-.032f,s*.067f),Cabeza(.29f,-.018f,s*.057f));
                Detalle(.119f,-.049f,.098f,.011f,.011f,.005f,laton,0);
                Detalle(.294f,-.018f,.059f,.011f,.011f,.005f,laton,0);
            }
            Tramo(Cabeza(-.028f,.05f,0),Cabeza(.073f,.098f,.018f),.034f,.003f,crin,7);
            Animar(desde,P(.28f,.81f),1);
            manchas.Add(new Vector4(centro.x,centro.z,.51f,.85f));
        }

        void ConstruirPuesto()
        {
            movimientoPuesto=new List<Vector4>();
            var p=Pie(0,1.24f);
            Toldo(p);
            manchas.Add(new Vector4(0,1.01f,1.78f,1.16f));
            foreach(int lado in new[]{-1,1})
            {
                Mostrador(Pie(.624f*lado,.764f),lado);
                // Reservas visibles detrás del mostrador.
                for(int j=0;j<3;j++)
                {
                    var a=p+new Vector3(lado*(.58f+.243f*j),.276f,.38f);
                    Bulto(a,new Vector3(.162f,.31f,.182f),lona*R(.46f,.75f),Quaternion.identity);
                    Tramo(a+Vector3.up*.246f,a+Vector3.up*.348f,.043f,.094f,corte,8);
                }
                var farol=p+new Vector3(1.178f*lado,1.144f,-.736f);
                Tramo(farol,farol+Vector3.up*.43f,.012f,.012f,hierro,5);
                Tramo(farol-Vector3.up*.108f,farol+Vector3.up*.112f,.091f,.091f,Tono(255,174,63),6);
                Tramo(farol+Vector3.up*.109f,farol+Vector3.up*.196f,.125f,.034f,hierro,6);
                Tramo(farol-Vector3.up*.143f,farol-Vector3.up*.104f,.078f,.102f,hierro,6);
                for(int j=0;j<4;j++)
                {
                    float angulo=j*Mathf.PI*.5f+.52f;
                    var barra=farol+new Vector3(Mathf.Cos(angulo)*.092f,0,Mathf.Sin(angulo)*.092f);
                    Tramo(barra-Vector3.up*.109f,barra+Vector3.up*.113f,.011f,.011f,carbon,5);
                }
                Adorno(1.79f*lado,-.39f,.54f,()=>Caballo(lado,Pie(lado*1.79f,-.39f),
                    lado<0?Tono(119,79,58):Tono(159,148,132)));
            }
        }
    }
}
