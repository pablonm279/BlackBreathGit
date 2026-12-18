using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoAldea=4;
    static Material aldea, ambienteAldea;

    internal static bool PrepararAldea()
    {
        if(aldea && ambienteAldea) return true;
        var edificios=Resources.Load<Shader>("AldeaBosque");
        var ambiente=Resources.Load<Shader>("AldeaBosqueAmbiente");
        if(!edificios || !ambiente || !edificios.isSupported || !ambiente.isSupported) return false;
        if(!aldea) aldea=new Material(edificios){hideFlags=HideFlags.HideAndDontSave};
        if(!ambienteAldea) ambienteAldea=new Material(ambiente){hideFlags=HideFlags.HideAndDontSave};
        return true;
    }

    sealed partial class Modelo
    {
        static readonly Color viga=Tono(72,48,36), piedraAldea=Tono(100,93,85),
            pinoAldea=Tono(116,80,53), pizarra=Tono(51,54,56), cortezaAldea=Tono(73,55,44);
        List<Vector3> chimeneas;
        List<Vector4> lucesAldea;

        // Materiales en UV.z: mampostería, madera, troncos, tejas, cristal, metal y banderín.
        void Bloque(Vector3 p,Vector3 tam,Color color,Quaternion giro,int tipo=2)
        {
            int inicio=puntos.Count;
            Tabla(p,tam,color,giro);
            if(tipo==2) return;
            for(int i=inicio;i<puntos.Count;i++) uv[i]=new Vector3(uv[i].x,uv[i].y,tipo);
        }

        void CaraAldea(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,int tipo)
        {
            int k=puntos.Count;
            Punto(a,color,0,0,tipo);Punto(b,color,1,0,tipo);
            Punto(c,color,1,1,tipo);Punto(d,color,0,1,tipo);
            Tri(k,k+1,k+2);Tri(k,k+2,k+3);
        }

        void Ventana(Vector3 centro,Quaternion giro,float w,float h,bool alfeizar=true)
        {
            Vector3 V(float x,float y,float z)=>centro+giro*new Vector3(x,y,z);
            Bloque(centro,new Vector3(w+.046f,h+.05f,.044f),viga*.58f,giro);
            Bloque(V(0,0,-.025f),new Vector3(w,h,.018f),Tono(248,165,72)*R(.68f,1.16f),giro,5);
            Bloque(V(0,0,-.038f),new Vector3(.016f,h,.014f),viga,giro);
            Bloque(V(0,h*.094f,-.038f),new Vector3(w,.015f,.014f),viga,giro);
            if(alfeizar)
                Bloque(V(0,-h*.5f-.031f,-.034f),new Vector3(w+.102f,.038f,.096f),roble,giro);
            lucesAldea.Add(new Vector4(centro.x,centro.y,centro.z,w*2.18f));
        }

        void Puerta(Vector3 pie,Quaternion giro,float w,float h)
        {
            Vector3 D(float x,float y,float z)=>pie+giro*new Vector3(x,y,z);
            Bloque(D(0,h*.5f,0),new Vector3(w+.087f,h+.055f,.079f),viga*.58f,giro);
            for(int i=0;i<5;i++)
                Bloque(D((i-2)*w*.2f,h*.5f,-.041f),new Vector3(w*.189f,h,.031f),roble*R(.68f,1.06f),giro);
            foreach(float y in new[]{.21f,.78f})
                Bloque(D(-w*.19f,h*y,-.066f),new Vector3(w*.65f,.028f,.019f),hierro*.57f,giro);
            Bulto(D(w*.28f,h*.48f,-.078f),Vector3.one*.025f,laton,giro,6);
            Bloque(D(0,.023f,-.112f),new Vector3(w+.171f,.073f,.202f),piedraAldea,giro,1);
        }

        void CasaBosque(float x,float z,float angulo,float ancho,float fondo,float h,Color techo,Color pared,bool humo)
        {
            float a=ancho*.5f,b=fondo*.5f;
            var sitio=distribucion.Solar(x,z,Mathf.Max(a,b)+.235f);
            var centro=Pie(sitio.x,sitio.y);
            var giro=Quaternion.Euler(0,angulo,0);
            Vector3 C(float u,float y,float v)=>centro+giro*new Vector3(u,y,v);
            void Caja(float u,float y,float v,float w,float alto,float d,Color color,int tipo=2)
                =>Bloque(C(u,y,v),new Vector3(w,alto,d),color,giro,tipo);
            manchas.Add(new Vector4(sitio.x,sitio.y,ancho*.97f,fondo*.99f));
            Caja(0,.063f,0,ancho+.073f,.36f,fondo+.072f,piedraAldea*.76f,1);
            Caja(0,(h+.175f)*.5f,0,ancho,h-.175f,fondo,pared,3);
            float pico=h+ancho*.751f;
            int hiladas=Mathf.RoundToInt((h-.195f)/.107f);
            float pasoTronco=(h-.195f)/hiladas;
            for(int i=0;i<hiladas;i++)
            {
                float y=.195f+(i+.5f)*pasoTronco;
                float punta=R(.043f,.089f);
                foreach(int lado in new[]{-1,1})
                {
                    float ext=i%2==0?punta:.026f;
                    Tramo(C(-a-ext,y,lado*b),C(a+ext,y,lado*b),pasoTronco*.56f,pasoTronco*.56f,pared*R(.82f,1.11f),8);
                    ext=i%2==1?punta:.026f;
                    Tramo(C(lado*a,y,-b-ext),C(lado*a,y,b+ext),pasoTronco*.56f,pasoTronco*.56f,pared*R(.78f,1.07f),8);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                float v=s*b;
                int k=puntos.Count;
                Punto(C(-a,h,v),pared,0,0,3);Punto(C(a,h,v),pared,1,0,3);
                Punto(C(0,pico,v),pared*.77f,.5f,1,3);Tri(k,k+1,k+2);
                foreach(int r in new[]{-1,1})
                {
                    Caja(r*(a-.018f),h*.54f,v,.068f,h*.95f,.076f,viga);
                    Tramo(C(r*(a-.048f),h-.099f,v),C(r*a*.41f,h+.152f,v),.031f,.029f,viga,5);
                }
                Caja(0,h-.015f,v,ancho+.055f,.073f,.091f,viga);
                Caja(s*(a-.034f),h-.079f,0,.076f,.094f,fondo+.12f,viga);
                Caja(s*a,.243f,0,.049f,.056f,fondo,roble);
                Caja(0,.243f,v,ancho,.056f,.054f,roble);
                var lateral=giro*Quaternion.Euler(0,-s*90,0);
                for(int j=-1;j<=1;j+=2)
                    Ventana(C(s*(a+.058f),.32f+(h-.32f)*.44f,j*b*.45f),lateral,.155f,.223f);
            }
            Puerta(C(-a*.38f,0,-b-.071f),giro,.249f,.564f);
            Ventana(C(a*.462f,.48f,-b-.055f),giro,.205f,.237f);
            Ventana(C(0,h+.154f,-b-.055f),giro,.114f,.128f,false);

            // Hileras solapadas con juntas alternadas y aleros de madera carbonizada.
            float alero=a+.139f,largo=b+.157f;
            foreach(int s in new[]{-1,1})
            {
                Vector3 Rampa(float t,float v,float extra=0)=>C(s*alero*t,pico+.062f-(pico-h+.239f)*t+extra,v);
                CaraAldea(Rampa(0,-largo),Rampa(1,-largo),Rampa(1,largo),Rampa(0,largo),viga,2);
                int filas=8;
                for(int j=0;j<filas;j++)
                {
                    float t=j/(float)filas,fin=(j+1f)/filas;
                    float paso=2*largo/9;
                    for(int i=0;i<10;i++)
                    {
                        float u=-largo+(i-(j%2)*.5f)*paso;
                        float l=Mathf.Max(-largo,u),r=Mathf.Min(largo,u+paso);
                        if(r-l<.01f)continue;
                        float e=R(.014f,.027f),bajo=fin+R(-.017f,.045f);
                        var color=techo*R(.66f,1.31f);
                        CaraAldea(Rampa(t,l,.002f),Rampa(t,r,.002f),Rampa(bajo,r,e),Rampa(bajo,l,e),color,4);
                        CaraAldea(Rampa(bajo,l,e),Rampa(bajo,r,e),Rampa(bajo,r),Rampa(bajo,l),color*.42f,4);
                    }
                }
                foreach(float v in new[]{-largo,largo})
                    {
                        Tramo(Rampa(-.135f,v),Rampa(1.046f,v),.036f,.056f,roble*.78f,6);
                        Tramo(Rampa(-.135f,v),Rampa(-.232f,v,.063f),.041f,.004f,roble,6);
                        Tramo(Rampa(.68f,v),Rampa(.5f,v,.022f),.051f,.051f,hierro,6);
                    }
            }
            Tramo(C(0,pico+.066f,-largo-.038f),C(0,pico+.066f,largo+.038f),.048f,.048f,techo*1.29f,8);
            float cx=angulo<0?-.26f:.26f;
            Caja(cx,pico-.144f,b*.44f,.183f,.97f,.178f,piedraAldea,1);
            Caja(cx,pico+.342f,b*.44f,.227f,.076f,.229f,carbon,1);
            Caja(cx,pico+.392f,b*.44f,.147f,.038f,.142f,carbon*.28f);
            if(humo) chimeneas.Add(C(cx,pico+.41f,b*.44f));
        }
        void Campanario()
        {
            var escalaTorre=new Vector3(.8f,.9f,.8f);
            var sitio=distribucion.Solar(-.38f,3.07f,.73f*escalaTorre.x);
            int inicio=puntos.Count, primeraLuz=lucesAldea.Count;
            var centro=Pie(sitio.x,sitio.y);
            var giro=Quaternion.Euler(0,-9,0);
            Vector3 T(float x,float y,float z)=>centro+giro*new Vector3(x,y,z);
            void Piso(float y,float w,float h,Color c,int tipo=1)
                =>Bloque(T(0,y,0),new Vector3(w,h,w),c,giro,tipo);
            manchas.Add(new Vector4(sitio.x,sitio.y,1.04f*escalaTorre.x,1.04f*escalaTorre.z));
            Piso(.12f,1.014f,.48f,piedraAldea*.72f);
            Piso(.924f,.882f,1.454f,piedraAldea*.77f);
            Piso(.39f,.962f,.085f,granito);
            Piso(1.54f,.976f,.116f,granito);
            Piso(1.661f,1.08f,.126f,viga,2);
            Puerta(T(0,0,-.49f),giro,.362f,.688f);
            for(int j=0;j<4;j++)
            {
                var rot=giro*Quaternion.Euler(0,j*90,0);
                Vector3 L(float x,float y,float z)=>centro+rot*new Vector3(x,y,z);
                Ventana(L(0,1.119f,-.446f),rot,.157f,.334f);
                for(int i=0;i<5;i++)
                    Bloque(L(.414f,.506f+i*.228f,-.416f),new Vector3(.146f,.187f,.133f),granito*.88f,rot,1);
                Bloque(L(.389f,2.077f,-.389f),new Vector3(.108f,.836f,.108f),roble,rot);
                foreach(int s in new[]{-1,1})
                    Tramo(L(s*.392f,2.127f,-.389f),L(s*.121f,2.412f,-.389f),.043f,.043f,roble,6);
                Tramo(L(.537f,2.42f,-.537f),L(.537f,2.862f,-.537f),.059f,.002f,hierro,5);
                // Tejado piramidal con remate de cobre y tablillas escalonadas.
                for(int i=0;i<7;i++)
                {
                    float r=.659f-i*.083f, sup=r-.101f,y=2.478f+i*.145f;
                    CaraAldea(L(-r,y,-r),L(r,y,-r),L(sup,y+.169f,-sup),L(-sup,y+.169f,-sup),
                        pizarra*R(.83f,1.15f),4);
                    CaraAldea(L(-r,y,-r),L(r,y,-r),L(r,y-.024f,-r),L(-r,y-.024f,-r),carbon,2);
                }
                Tramo(L(.665f,2.47f,-.665f),L(.065f,3.506f,-.065f),.029f,.018f,hierro,6);
            }
            Piso(2.42f,1.04f,.142f,viga,2);
            Piso(2.49f,1.22f,.074f,roble,2);
            Piso(3.494f,.166f,.091f,bronceAldea,6);
            Tramo(T(0,3.49f,0),T(0,3.878f,0),.029f,.018f,roble);
            Bulto(T(0,3.858f,0),Vector3.one*.055f,oro,giro,7);
            for(int i=0;i<=14;i++)
            for(int j=0;j<2;j++)
            {
                float u=i/14f;
                Punto(T(-.57f*u,3.804f-.074f*u-j*.219f*(1-.78f*u),.051f*Mathf.Sin(u*7)),
                    Tono(127,48,29),u,j,7);
                if(i>0&&j>0)UnirFila(2);
            }
            // Campana hueca torneada y badajo.
            Tramo(T(0,2.405f,0),T(0,2.267f,0),.034f,.034f,hierro);
            var perfil=new (float y,float r)[]{(2.28f,.047f),(2.247f,.141f),(2.19f,.168f),
                (2.039f,.183f),(1.981f,.214f),(1.929f,.274f),(1.897f,.274f),(1.899f,.233f),(2.148f,.092f)};
            for(int i=0;i<perfil.Length;i++)
            for(int j=0;j<=16;j++)
            {
                var (y,r)=perfil[i];float a=j*Mathf.PI/8;
                Punto(T(r*Mathf.Sin(a),y,r*Mathf.Cos(a)),i>6?carbon:i==5?oro:bronceAldea,0,0,6);
                if(i*j>0)UnirFila(17);
            }
            Tramo(T(0,2.12f,0),T(0,1.856f,0),.018f,.027f,hierro);
            Bulto(T(0,1.862f,0),Vector3.one*.051f,bronceAldea,giro,8);

            // Escalar desde la base para conservar el apoyo sobre el terreno.
            Vector3 AjustarTorre(Vector3 p)=>centro+Vector3.Scale(p-centro,escalaTorre);
            for(int i=inicio;i<puntos.Count;i++) puntos[i]=AjustarTorre(puntos[i]);
            for(int i=primeraLuz;i<lucesAldea.Count;i++)
            {
                var luz=lucesAldea[i];
                var p=AjustarTorre(luz);
                lucesAldea[i]=new Vector4(p.x,p.y,p.z,luz.w*escalaTorre.x);
            }
        }
        static readonly Color bronceAldea=Tono(131,89,45);

        void ConstruirAldea(Mesh malla,Mesh efectos,int zona)
        {
            chimeneas=new List<Vector3>();
            lucesAldea=new List<Vector4>();
            if(zona==Nedukazal) AldeaDeLaBoveda();
            else if(zona==2) AldeaDelPaso();
            else AldeaDelBosque();
            Guardar(malla,true);
            AmbienteAldea(efectos);
        }

        void AldeaDelBosque()
        {
            CasaBosque(-.84f,1.63f,-6,.817f,.949f,.745f,pizarra*.95f,pinoAldea*.87f,false);
            Campanario();
            CasaBosque(1.01f,2.29f,21,1.026f,1.05f,.901f,cortezaAldea,pinoAldea,true);
            CasaBosque(-2.54f,.83f,-53,1.032f,1.134f,.827f,pizarra,pinoAldea*.84f,true);
            CasaBosque(2.57f,1.69f,-16,.938f,.979f,.757f,pizarra*1.16f,pinoAldea*.93f,false);
            CasaBosque(1.71f,-1.22f,39,.914f,1.072f,.832f,cortezaAldea*.82f,pinoAldea,true);

            // Faroles bajos junto al acceso a la plaza.
            foreach(int lado in new[]{-1,1})
            {
                var sitio=distribucion.Solar(lado*1.645f,lado==1?1.44f:.31f,.127f);
                var pie=Pie(sitio.x,sitio.y);
                Tramo(pie-Vector3.up*.062f,pie+Vector3.up*.673f,.043f,.03f,roble,7);
                var luz=pie+Vector3.up*.744f;
                Bloque(luz,new Vector3(.114f,.154f,.114f),oro,Quaternion.identity,5);
                Tramo(luz+Vector3.up*.079f,luz+Vector3.up*.162f,.115f,.026f,carbon,4);
                Tramo(luz-Vector3.up*.099f,luz-Vector3.up*.074f,.079f,.094f,carbon,4);
                lucesAldea.Add(new Vector4(luz.x,luz.y,luz.z,.7f));
            }
        }

        void AldeaDelPaso()
        {
            Choza(-.42f,2.46f,-11,1.035f,.97f,.76f,Tono(98,68,49),true);
            Choza(-2.35f,.87f,-37,.615f,.684f,.677f,Tono(116,90,67),true);
            Choza(1.69f,2.1f,34,.717f,.693f,.87f,Tono(75,62,54),false);
            Choza(2.11f,-1.03f,27,.535f,.54f,.49f,Tono(122,77,51),true);
            Choza(-1.78f,-1.87f,-19,.632f,0,1.38f,Tono(158,117,77),false);
        }

        // Pieles tensadas entre varas. En la carpa la cubierta llega hasta el suelo.
        void Choza(float x,float z,float angulo,float radio,float pared,float alto,Color piel,bool humo)
        {
            bool carpa=pared==0;
            var sitio=distribucion.Solar(x,z,radio+.152f);
            var baseChoza=Pie(sitio.x,sitio.y);
            var giro=Quaternion.Euler(0,angulo,0);
            var arriba=Vector3.up;
            Vector3 P(float u,float y,float v)=>baseChoza+giro*new Vector3(u,y,v);
            int lados=carpa?12:16;
            float sector=2*Mathf.PI/lados;
            Vector3 Anillo(float i,float r,float y)
            {
                float a=(i-.5f)*sector;
                return P(r*Mathf.Sin(a),y,-r*Mathf.Cos(a));
            }
            float ancho=radio*(carpa?1f:.848f);
            float borde=carpa?-.04f:pared;
            float cima=pared+alto;
            manchas.Add(new Vector4(sitio.x,sitio.y,radio*1.45f,radio*1.45f));
            var cuero=Tono(67,43,31);
            var ocre=Tono(131,47,26);
            var soga=Tono(169,137,91);
            for(int i=0;i<lados;i++)
            {
                if(!carpa)
                {
                    // Hiladas ligeramente desparejas y postes de sujeción.
                    int troncos=puntos.Count;
                    int filas=Mathf.CeilToInt(pared/.113f);
                    float h=pared/filas;
                    for(int j=-1;j<filas;j++)
                    {
                        float y=(j+.5f)*h;
                        Tramo(Anillo(i-.072f,ancho,y),Anillo(i+1.072f,ancho,y),
                            h*.583f,h*.57f,pinoAldea*R(.62f,1.08f),6);
                    }
                    for(int j=troncos;j<puntos.Count;j++) uv[j]=new Vector3(uv[j].x,uv[j].y,9);
                    if(i%2==0)
                        Tramo(Anillo(i,ancho+.043f,-.07f),Anillo(i,ancho+.053f,pared+.013f),
                            .049f,.036f,viga,7);
                }
                float vuelo=R(.972f,1.04f);
                Vector3 Lona(float lado,float t,float paso=0)
                {
                    float r=radio*Mathf.Lerp(1,.102f,t)-.053f*Mathf.Sin(t*Mathf.PI)+paso;
                    return Anillo(lado,r,Mathf.Lerp(borde,cima,t));
                }
                // Paneles, costuras, banda teñida y faldón con puntas de longitud variable.
                float inicio=carpa && i==0?.41f:0;
                for(int j=0;j<4;j++)
                {
                    float a=Mathf.Max(inicio,j*.25f),b=(j+1)*.25f;
                    if(b<=a)continue;
                    CaraAldea(Lona(i,a),Lona(i+1,a),Lona(i+1,b),Lona(i,b),piel*R(.79f,1.06f),8);
                    Tramo(Lona(i,a,.009f),Lona(i,b,.009f),.014f,.012f,cuero,5);
                }
                if(!carpa || i!=0)
                {
                    float bajo=borde-R(.072f,.137f);
                    CaraAldea(Anillo(i,radio*vuelo,bajo),Anillo(i+1,radio*vuelo,bajo+.019f),
                        Lona(i+1,0),Lona(i,0),piel*.65f,8);
                    float t=carpa?.31f:.073f;
                    CaraAldea(Lona(i,t,.024f),Lona(i+1,t,.024f),Lona(i+1,t+.071f,.024f),
                        Lona(i,t+.071f,.024f),ocre,10);
                    if(i%2==0)
                    {
                        var a=Lona(i+.5f,t+.035f,.03f);
                        Tramo(a-Vector3.up*.024f,a+Vector3.up*.024f,.029f,.005f,soga,5);
                    }
                }
                if(i%3==0)
                {
                    float punta=R(.17f,.35f);
                    Tramo(Anillo(i,radio+.06f,borde-.06f),Anillo(i,-.093f,cima+punta),
                        .032f,.021f,viga,7);
                }
            }
            // Boca de humo y ataduras que cierran las varas.
            Bulto(P(0,cima-.018f,0),new Vector3(.109f,.045f,.109f),carbon,giro,8);
            for(int j=0;j<3;j++)
                Tramo(P(0,cima-.02f+j*.028f,0),P(0,cima+.004f+j*.028f,0),.103f-j*.009f,.099f-j*.009f,soga,9);
            if(humo) chimeneas.Add(P(0,cima+.047f,0));
            if(carpa)
            {
                var fondo=P(0,.55f,-radio*.56f);
                foreach(int signo in new[]{-1,1})
                {
                    var pie=P(signo*.178f,-.019f,-radio);
                    Tramo(pie,fondo,.028f,.021f,cuero,6);
                    int k=puntos.Count;
                    Punto(pie,carbon*.26f);Punto(P(0,0,-radio),carbon*.26f);Punto(fondo,carbon*.26f);
                    Tri(k,k+1,k+2);
                }
                var farol=P(0,.187f,-radio-.012f);
                Bloque(farol,new Vector3(.083f,.12f,.062f),oro,giro,5);
                lucesAldea.Add(new Vector4(farol.x,farol.y,farol.z,.645f));
                return;
            }
            float frente=ancho+.071f;
            Puerta(P(0,0,-frente),giro,radio*.437f,pared*.86f);
            foreach(int signo in new[]{-1,1})
            {
                float a=signo*sector*2;
                Ventana(Anillo(signo*2+.5f,frente-.021f,pared*.52f),giro*Quaternion.Euler(0,-a*Mathf.Rad2Deg,0),
                    radio*.264f,pared*.277f,false);
                Tramo(P(signo*.26f*radio,-.038f,-frente-.105f),P(signo*.303f*radio,pared,-frente-.078f),
                    .043f,.031f,roble,7);
            }
            Tramo(P(-.39f*radio,pared*.94f,-frente-.088f),P(.39f*radio,pared*.94f,-frente-.088f),.052f,.046f,viga,7);
            if(radio>.8f)
            {
                // Astas talladas a ambos lados de la entrada comunal.
                foreach(int s in new[]{-1,1})
                {
                    var raiz=P(s*.281f,pared*.93f,-frente-.39f);
                    Tramo(P(s*.28f,-.05f,-frente-.39f),raiz,.051f,.041f,viga,7);
                    Tramo(raiz,P(s*.28f,pared,-frente-.023f),.042f,.04f,roble,6);
                    for(int j=0;j<3;j++)
                        Tramo(raiz-arriba*(.11f+.038f*j),raiz-arriba*(.14f+.038f*j),.047f,.047f,soga,7);
                    var codo=raiz+giro*new Vector3( .20f*s,.171f,-.07f);
                    Tramo(raiz,codo,.045f,.028f,soga,7);
                    Tramo(codo,codo+giro*new Vector3(.075f*s,.176f,.014f),.029f,.003f,soga,7);
                    Tramo((raiz+codo)*.5f,codo+giro*new Vector3(-.096f*s,.093f,0),.022f,.002f,soga,6);
                }
                Tramo(P(-.32f,pared*.93f,-frente-.39f),P(.32f,pared*.93f,-frente-.39f),.054f,.046f,roble,7);
                CaraAldea(P(-.309f,pared*.95f,-frente-.395f),P(.309f,pared*.95f,-frente-.395f),
                    P(.31f,pared+.048f,-frente-.023f),P(-.31f,pared+.048f,-frente-.023f),piel,8);
                var luz=P(0,pared*.805f,-frente-.416f);
                Bloque(luz,new Vector3(.088f,.136f,.083f),oro,giro,5);
                lucesAldea.Add(new Vector4(luz.x,luz.y,luz.z,.72f));
            }
        }

        void AmbienteAldea(Mesh efectos)
        {
            // Un solo dibujo transparente para sombras de contacto, faroles y humo.
            const int n=44;
            for(int j=0;j<=n;j++)
            for(int i=0;i<=n;i++)
            {
                float x=(i-n*.5f)*.176f,z=(j-n*.5f)*.176f;
                float sombra=0,luz=0;
                foreach(var b in manchas)
                {
                    float dx=(x-b.x)/b.z,dz=(z-b.y)/b.w;
                    sombra=Mathf.Max(sombra,1-dx*dx-dz*dz);
                }
                foreach(var f in lucesAldea)
                {
                    if(f.y>1.06f)continue;
                    float dx=x-f.x,dz=z-f.z;
                    float l=Mathf.Max(0,1-(dx*dx+dz*dz)/(f.w>.6f?1.19f:.58f));
                    luz=Mathf.Max(luz,l*l*(f.w>.6f?1:.49f));
                }
                float borde=Mathf.SmoothStep(0,1,Mathf.Min(Mathf.Min(i,j),Mathf.Min(n-i,n-j))/4f);
                int k=puntos.Count;
                Punto(Pie(x,z)+Vector3.up*.015f,new Color(sombra,luz,borde,1));
                if(i*j>0){Tri(k-n-2,k-1,k);Tri(k-n-2,k,k-n-1);}
            }
            void Velo(Vector3 p,float ancho,float tipo)
            {
                int k=puntos.Count;
                for(int j=0;j<4;j++)
                {
                    float u=j%2-.5f,v=j/2-.5f;
                    Punto(p+new Vector3(u,v*.8f,v*.6f)*ancho,Color.white,u*2,v*2,tipo);
                }
                Tri(k,k+1,k+2);Tri(k+1,k+2,k+3);
            }
            foreach(var l in lucesAldea) Velo((Vector3)l+new Vector3(0,.056f,-.118f),l.w,1);
            foreach(var p in chimeneas)
            {
                float fase=R(0,1);
                for(int j=0;j<8;j++) Velo(p,.53f,2+fase+j/8f);
            }
            Guardar(efectos,false);
            efectos.bounds=new Bounds(new Vector3(0,1.66f,0),new Vector3(9,5.3f,9));
        }
    }
}
