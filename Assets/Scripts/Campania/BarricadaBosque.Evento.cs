using System.Collections.Generic;
using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoEvento=2;
    static Material evento;
    internal static bool PrepararEvento()
    {
        if (evento) return true;
        var shader=Resources.Load<Shader>("EventoBosque");
        if (!shader || !shader.isSupported) return false;
        evento=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        return true;
    }

    sealed partial class Modelo
    {
        // El segundo canal guarda la distancia al pivote y el movimiento de cada pieza.
        readonly List<Vector4> articulaciones=new();
        void Articular(int desde,Vector3 eje,float modo)
        {
            while(articulaciones.Count<desde) articulaciones.Add(Vector4.zero);
            for(int i=desde;i<puntos.Count;i++)
            {
                var d=puntos[i]-eje;
                articulaciones.Add(new Vector4(d.x,d.y,d.z,modo));
            }
        }

        void Pergamino(Vector3 centro,float escalaPapel,Quaternion giro,bool principal,bool nota=false)
        {
            int inicio=puntos.Count;
            var papel=principal||nota?Tono(223,195,150):Tono(156,129,92);
            var tinta=Tono(95,67,45);
            Vector3 P(float x,float y,float z=0)=>centro+giro*(new Vector3(x,y,z)*escalaPapel);
            float Curva(float x,float y)=>.035f*Mathf.Sin(5*y+1)+.065f*x*x;
            // Bordes irregulares y dos vueltas de papel enrolladas en sentido opuesto.
            const int columnas=22;
            for(int j=0;j<=16;j++)
            for(int i=0;i<=columnas;i++)
            {
                float x=i/(float)columnas-.5f,y=j/16f-.5f;
                if(i==0||i==columnas)x+=R(-.021f,.021f);
                if(i==0&&j==6)x+=.08f;
                if(i==columnas&&j==11)x-=.056f;
                Punto(P(x,y,Curva(x,y)),papel,x,y,5);
                if(i>0&&j>0)UnirFila(columnas+1);
            }
            foreach(int s in new[]{-1,1})
            {
                for(int j=0;j<=32;j++)
                for(int i=0;i<=columnas;i++)
                {
                    float x=1.09f*(i/(float)columnas-.5f);
                    float a=j*.32f,r=.113f-.0028f*j;
                    float y=s*(.5f+Mathf.Sin(a)*r);
                    float z=Curva(x,.5f*s)+s*(-.113f+Mathf.Cos(a)*r);
                    Punto(P(x,y,z),papel*Mathf.Lerp(1,.48f,j/32f),x,y,5);
                    if(i>0&&j>0)UnirFila(columnas+1);
                }
            }
            void Linea(float x,float y,float u,float v,float ancho,Color color)
            {
                var a=P(x,y,Curva(x,y)-.012f);
                var b=P(u,v,Curva(u,v)-.012f);
                Tramo(a,b,ancho*escalaPapel,ancho*escalaPapel*.74f,color,5);
            }
            Linea(-.21f,.317f,.23f,.317f,.015f,tinta);
            for(int j=0;j<7;j++)
            {
                float y=.209f-.072f*j;
                float x=-.355f;
                for(int i=0;i<4;i++)
                {
                    float fin=x+R(.085f,.16f);
                    float dy=R(-.009f,.009f);
                    Linea(x,y,fin,y+dy,R(.004f,.008f),tinta*R(.78f,1.43f));
                    if(principal)
                    {
                        for(int k=0;k<5;k++)
                        {
                            float u=Mathf.Lerp(x,fin,.1f+k*.18f);
                            float alto=.014f+.011f*Mathf.Sin(k*3.62f+i*24+j*16);
                            Linea(u,y-.005f,u+.009f,y+alto,.004f,tinta*1.48f);
                        }
                    }
                    x=fin+.037f;
                }
            }
            if(principal)
            {
                var rojo=Tono(116,32,25);
                for(int s=-1;s<=1;s+=2)
                {
                    var b=P(.204f+.072f*s,-.605f,-.14f);
                    var orientacion=giro*Quaternion.Euler(0,0,s*14);
                    for(int j=0;j<8;j++)
                    {
                        float u=(j-3.5f)*.015f;
                        float h=.411f+Mathf.Abs(u)*1.21f;
                        Tabla(b+orientacion*new Vector3(u,.22f-h*.5f,.008f*Mathf.Sin(j*.91f)),
                            new Vector3(.016f,h,.016f),rojo*(.68f+.2f*Mathf.Cos(j*.91f)),orientacion);
                    }
                    Bulto(P(s*.374f,.47f,-.223f),new Vector3(.027f,.028f,.023f),laton,giro);
                }
                var sello=P(.204f,-.39f,-.176f);
                Bulto(sello,new Vector3(.176f,.167f,.062f),rojo,giro,16);
                for(int i=0;i<20;i++)
                {
                    float t=i*Mathf.PI*.1f;
                    Bulto(sello+giro*new Vector3(.141f*Mathf.Cos(t),.141f*Mathf.Sin(t),-.03f),
                        new Vector3(.041f,.042f,.039f),rojo*R(.84f,1.3f),giro,6);
                }
                for(int i=0;i<4;i++)
                {
                    var a=giro*Quaternion.AngleAxis(i*90,Vector3.forward);
                    Tramo(sello+a*new Vector3(0,0,-.063f),sello+a*new Vector3(0,.09f,-.064f),
                        .029f,.003f,rojo*1.85f);
                }
            }
            Articular(inicio,P(0,.5f),principal?1:2);
        }

        void FarolEvento(Vector3 gancho)
        {
            int inicio=puntos.Count;
            var bronce=Tono(96,72,45);
            var vidrio=Tono(255,159,37);
            Vector3 P(float y)=>gancho+Vector3.up*y;
            Tramo(gancho,P(-.33f),.018f,.018f,hierro,7);
            for(int i=0;i<4;i++)
                Bulto(P(-.082f-i*.06f),new Vector3(.031f,.044f,.026f),bronce,Quaternion.identity,6);
            Tramo(P(-.49f),P(-.305f),.23f,.05f,bronce,8);
            Tramo(P(-.51f),P(-.47f),.232f,.23f,hierro,8);
            Tramo(P(-.86f),P(-.51f),.141f,.174f,vidrio,8);
            Tramo(P(-.922f),P(-.86f),.144f,.189f,bronce,8);
            Tramo(P(-.876f),P(-.834f),.185f,.18f,hierro,8);
            for(int i=0;i<6;i++)
            {
                var v=Quaternion.Euler(0,60*i+30,0)*Vector3.forward;
                Tramo(P(-.85f)+v*.155f,P(-.495f)+v*.19f,.017f,.017f,hierro);
            }
            Articular(inicio,gancho,3);
        }

        void Cuervo(Vector3 pie)
        {
            var giro=Quaternion.Euler(0,26,0);
            Vector3 P(float x,float y,float z=0)=>pie+giro*new Vector3(x,y,z);
            var negro=Tono(21,23,29);
            var pluma=Tono(38,44,56);
            var pico=Tono(44,42,40);
            for(int s=-1;s<=1;s+=2)
            {
                var pata=P(.034f*s,.022f,s*.086f);
                Tramo(pata,P(-.019f,.246f,s*.08f),.019f,.032f,pico,7);
                for(int i=-1;i<=1;i++)
                {
                    var nudillo=pata+giro*new Vector3(.092f,.006f,.047f*i);
                    Tramo(pata,nudillo,.015f,.009f,pico);
                    Tramo(nudillo,nudillo+giro*new Vector3(.036f,-.05f,0),.011f,.001f,pico);
                }
            }
            for(int i=-2;i<=2;i++)
                Bulto(P(-.392f,.246f,.049f*i),new Vector3(.326f-.017f*Mathf.Abs(i),.03f,.058f),
                    negro*1.18f,giro*Quaternion.Euler(0,i*4,18),8);
            Bulto(P(-.013f,.347f),new Vector3(.332f,.211f,.186f),negro,giro*Quaternion.Euler(0,0,28),15);
            Bulto(P(.146f,.478f),new Vector3(.163f,.207f,.142f),negro,giro,13);
            for(int s=-1;s<=1;s+=2)
            {
                int ala=puntos.Count;
                Bulto(P(-.075f,.397f,s*.124f),new Vector3(.278f,.16f,.079f),pluma*.69f,
                    giro*Quaternion.Euler(0,0,21),12);
                for(int i=0;i<7;i++)
                {
                    Bulto(P(-.277f+.016f*i,.409f-.023f*i,s*(.147f+.007f*i)),
                        new Vector3(.26f-.018f*i,.038f,.021f),pluma*R(.53f,.95f),
                        giro*Quaternion.Euler(0,s*4,23-i*1.8f),8);
                    Bulto(P(-.041f+.019f*i,.493f-.029f*i,s*(.185f+.013f*Mathf.Sin(i*.53f))),
                        new Vector3(.119f,.034f,.018f),pluma*R(.64f,1.22f),giro*Quaternion.Euler(0,0,31),8);
                }
                Articular(ala,P(.095f,.492f,s*.124f),s*4);
            }
            int cabeza=puntos.Count;
            Bulto(P(.208f,.614f),new Vector3(.178f,.164f,.15f),negro*1.21f,giro,16);
            Bulto(P(.254f,.665f),new Vector3(.136f,.091f,.133f),pluma*.58f,giro*Quaternion.Euler(0,0,-16),12);
            Tramo(P(.315f,.623f),P(.495f,.583f),.083f,.033f,pico,10);
            Tramo(P(.49f,.584f),P(.566f,.537f),.034f,.003f,pico,8);
            Tramo(P(.314f,.547f),P(.53f,.54f),.048f,.005f,negro,8);
            for(int s=-1;s<=1;s+=2)
            {
                Bulto(P(.274f,.636f,s*.132f),new Vector3(.032f,.031f,.018f),Tono(6,5,4),giro);
                Bulto(P(.284f,.647f,s*.149f),Vector3.one*.009f,Tono(212,196,154),giro,6);
            }
            Articular(cabeza,P(.156f,.506f),5);
        }

        void ConstruirPoste()
        {
            var pie=Pie(0,1.13f);
            Vector3 P(float x,float y,float z=0)=>pie+new Vector3(x,y,z);
            var viejo=Tono(104,76,51);
            Tramo(P(0,-.13f),P(-.116f,2.33f),.168f,.124f,viejo,9,true);
            Tabla(P(.089f,2.14f),new Vector3(2.884f,.148f,.187f),viejo,Quaternion.identity);
            for(int i=0;i<5;i++)
            {
                float x=-1.34f+i*.47f;
                Tramo(P(x,2.102f+.018f*(i%4),-.094f),P(x+.28f,2.116f+.018f*(i%4),-.094f),
                    .006f,.001f,carbon,4);
            }
            Tramo(P(-.06f,1.51f,.05f),P(.748f,2.1f,.05f),.075f,.062f,roble,7,true);
            Atadura(P(-.098f,2.12f),Vector3.up,.182f);
            Atadura(P(1.298f,2.14f),Vector3.right,.136f);
            Atadura(P(-.032f,.43f),Vector3.up,.164f);
            for(int s=-1;s<=1;s+=2)
            {
                var giro=Quaternion.Euler(4,0,s*7);
                var p=P(s==1?.168f:-.45f,1.69f+s*.12f,-.132f);
                Tabla(p,new Vector3(1.54f,.254f,.095f),roble*1.21f,giro);
                for(int i=-2;i<=2;i++)
                {
                    float largo=.794f+.066f*(2-Mathf.Abs(i))+R(-.022f,.02f);
                    Tabla(p+giro*new Vector3(largo*s,i*.048f,0),new Vector3(.158f,.051f,.088f),
                        viejo*R(.71f,1.12f),giro);
                }
                Bulto(p+giro*new Vector3(.543f*s,0,-.056f),Vector3.one*.03f,hierro,giro,7);
            }
            Tabla(P(-.32f,1.17f,-.097f),new Vector3(1.58f,.217f,.084f),viejo,Quaternion.Euler(0,0,3));
            Pergamino(P(-.831f,1.262f,-.27f),.467f,Quaternion.Euler(14,-11,9),false);
            Pergamino(P(-.624f,1.39f,-.339f),.369f,Quaternion.Euler(15,0,-14),false);
            inicioFoco=puntos.Count;
            Pergamino(P(.04f,1.363f,-.514f),1.116f,Quaternion.Euler(22,-4,6),true);
            finFoco=puntos.Count;
            FarolEvento(P(1.298f,2.09f,-.084f));
            Cuervo(P(-.65f,2.213f));
            manchas.Add(new Vector4(0,1.13f,1.27f,.64f));
            for(int j=0;j<20;j++)
            {
                float x=R(-1.49f,1.46f),z=R(.54f,1.62f);
                if(x*x+z*z<.95f || distribucion.EnCamino(x,z))continue;
                float r=j<5?R(.17f,.32f):R(.056f,.139f);
                RocaSilvestre(x,z,r,r*R(.62f,1.12f),r*.81f,granito*R(.52f,.93f));
                var raiz=Pie(x+.082f,z);
                for(int i=0;i<5;i++)
                {
                    var punta=raiz+new Vector3(R(-.18f,.18f),R(.09f,.37f),R(-.12f,.12f));
                    Tramo(raiz,punta,.014f,.001f,corte*R(.39f,.85f),3);
                }
            }
            while(articulaciones.Count<puntos.Count) articulaciones.Add(Vector4.zero);
        }
    }
}
