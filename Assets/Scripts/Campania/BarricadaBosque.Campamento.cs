using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoCampamento = 7;

    sealed partial class Modelo
    {
        internal const float ZFogata = .77f;

        void ConstruirCampamento()
        {
            Estandarte(Vector3.zero,Vector3.zero,Tono(32,78,52),campamento:true);
            manchas.Add(new Vector4(0,1.68f,.48f,.31f));
            Adorno(-1.48f,1.39f,1.01f,()=>Carpa(-1.48f,1.39f,-14,1.14f,Tono(156,131,97),true));
            Adorno(1.36f,1.19f,.72f,()=>Carpa(1.36f,1.19f,25,.89f,Tono(132,125,96),false));
            Fogata();
            movimientoPuesto=new System.Collections.Generic.List<Vector4>();
            foreach(int lado in new[]{-1,1})
            {
                float x=lado*1.88f,z=lado<0?-.62f:-.47f;
                Adorno(x,z,.54f,()=>
                {
                    int inicio=puntos.Count;
                    Caballo(lado,Pie(x,z),lado<0?Tono(179,130,71):Tono(77,80,86));
                    // La lona y el follaje del bosque usan otros códigos de material.
                    for(int i=inicio;i<puntos.Count;i++)
                        uv[i]=new Vector3(uv[i].x,uv[i].y,9);
                });
            }
        }

        void Carpa(float x,float z,float angulo,float escalaCarpa,Color lino,bool comun)
        {
            var giro=Quaternion.Euler(0,angulo,0);
            var centro=Pie(x,z);
            Vector3 P(float u,float h,float v)
            {
                if(comun){u*=1.23f;v*=1.18f;}
                var p=centro+giro*new Vector3(u,h,v)*escalaCarpa;
                if (h<.32f) p.y+=(Pie(p.x,p.z).y-centro.y)*(1-Mathf.Clamp01(h/.32f));
                return p;
            }
            // Cumbrera combada, paños tensados por las esquinas y dos solapas recogidas.
            float Alto(float v)=>1.057f+.12f*v*v;
            Vector3 Lona(int lado,float t,float v)
            {
                float onda=Mathf.Sin(t*Mathf.PI);
                float pliegue=.029f*Mathf.Sin(14*v+3*t)+.013f*Mathf.Sin(32*v-4*t);
                float u=.73f*t+onda*(pliegue-.078f);
                return P(lado*u,Alto(v)*(1-t)+.024f-.067f*onda,v);
            }
            foreach(int lado in new[]{-1,1})
            {
                for(int j=0;j<=12;j++)
                for(int i=0;i<=24;i++)
                {
                    float t=j/12f,v=i/24f;
                    Punto(Lona(lado,t,(v-.5f)*1.5f),lino,v,t,8);
                    if(i>0&&j>0)UnirFila(25);
                }
                for(int j=0;j<=12;j++)
                for(int i=0;i<=7;i++)
                {
                    float t=j/12f,u=i/7f;
                    float recogida=Mathf.SmoothStep(0,1,t*1.61f);
                    float a=t*.73f;
                    float borde=Mathf.Min(a,(comun?.331f:.234f)*recogida+.07f*t);
                    float h=Alto(-.75f)*(1-t)+.024f;
                    var p=Vector3.Lerp(P(lado*borde,h,-.75f),Lona(lado,t,-.75f),u);
                    p.z-=.028f*Mathf.Sin(4*Mathf.PI*u)*t;
                    Punto(p,lino*.81f,u,t,8);
                    if(i>0&&j>0)UnirFila(8);
                }
                // Forro en sombra al fondo de la tienda.
                int k=puntos.Count;
                Punto(P(0,Alto(.74f),.74f),carbon*.25f);
                Punto(P(.73f*lado,0,.74f),carbon*.18f);
                Punto(P(0,0,.74f),carbon*.15f);
                Tri(k,k+1,k+2);
                foreach(int s in new[]{-1,1})
                {
                    float v=s*.75f;
                    for(int i=0;i<8;i++)
                        Tramo(Lona(lado,i/8f,v),Lona(lado,(i+1)/8f,v),.014f,.014f,cuerda,5);
                    var estaca=P(lado*.86f,.155f,v*1.08f);
                    Tramo(P(lado*.87f,-.04f,v*1.08f),estaca,.033f,.023f,roble,6,true);
                    Tramo(Lona(lado,.68f,v),estaca-Vector3.up*.03f,.009f,.009f,cuerda,4);
                }
                Tramo(P(lado*.42f,-.04f,-.756f),P(-lado*.065f,1.267f,-.756f),
                    .033f,.029f,roble,7,true);
                var sombra=P(lado*.33f,0,0);
                manchas.Add(new Vector4(sombra.x,sombra.z,comun?.91f:.72f,comun?1.17f:.94f));
                if(comun)
                {
                    var estaca=P(lado*.94f,.133f,0);
                    Tramo(P(lado*.95f,-.045f,0),estaca,.033f,.022f,roble,6,true);
                    Tramo(Lona(lado,.59f,0),estaca,.009f,.009f,cuerda,4);
                    for(int tramo=0;tramo<8;tramo++)
                        Tramo(Lona(lado,tramo/8f,0),Lona(lado,(tramo+1)/8f,0),.018f,.018f,cuero,6);
                }
            }
            Tramo(P(0,1.16f,.84f),P(0,1.16f,-.854f),.037f,.039f,roble,7,true);
            Atadura(P(0,1.126f,-.755f),giro*Vector3.up,.063f);
            for(int j=0;j<=10;j++)
            for(int i=0;i<=1;i++)
            {
                float u=i-.5f,v=(j/10f-.5f)*1.5f;
                Punto(P(u*1.46f,-.008f,v),carbon*.29f);
                if(i>0&&j>0)UnirFila(2);
            }
        }

        void Fogata()
        {
            var baseFuego=Pie(0,ZFogata);
            manchas.Add(new Vector4(0,ZFogata,.55f,.48f));
            for(int j=0;j<11;j++)
            {
                float a=j*2*Mathf.PI/11;
                var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=baseFuego+v*.342f;
                float r=R(.077f,.114f);
                Tramo(p-Vector3.up*.042f,p+Vector3.up*R(.081f,.141f),r*1.19f,r*.77f,
                    granito*R(.49f,.96f),7,piedra:true);
            }
            for(int j=0;j<7;j++)
            {
                float a=j*2*Mathf.PI/7;
                var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=baseFuego+v*.292f+Vector3.up*.069f;
                Tramo(baseFuego-v*.085f+Vector3.up*.205f,p,.043f,.062f,carbon,7,true);
                Tramo(p-v*.07f,p-v*.174f+Vector3.up*.105f,.019f,.031f,Tono(194,53,9),5);
            }
            for(int j=0;j<6;j++)
            {
                float a=j*2.39996f;
                var p=baseFuego+new Vector3(.127f*Mathf.Cos(a),.125f,.124f*Mathf.Sin(a));
                var l=new Vector4(p.x,p.y,p.z,R(.29f,.53f));
                Fuego(l,j+1);
            }
            var principal=new Vector4(baseFuego.x,baseFuego.y+.14f,baseFuego.z,.56f);
            Fuego(principal,0);
            llamas.Add(principal);
        }
    }
}
