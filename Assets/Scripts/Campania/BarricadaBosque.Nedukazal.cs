using UnityEngine;

internal sealed partial class BarricadaBosque
{
    static Texture2D losasNedu;
    static readonly int EnBoveda=Shader.PropertyToID("_AldeaBoveda");

    void ConfigurarBoveda(bool activa)
    {
        paso.SetFloat(EnBoveda,activa?1:0);
        bloqueMiradas.SetFloat(EnBoveda,activa?1:0);
        if(!activa) return;
        if(!losasNedu) losasNedu=Resources.Load<Texture2D>("Boveda/Losas");
        if(losasNedu) paso.SetTexture("_LosasNedu",losasNedu);
    }

    sealed partial class Modelo
    {
        const int MuroNedu=11, LosaNedu=12, BronceNedu=13;

        void AldeaDeLaBoveda()
        {
            CasaNedu(-.36f,2.46f,-9,1.43f,1.29f,1.46f,2);
            CasaNedu(-2.33f,.79f,-32,1.13f,1.01f,.86f,0);
            CasaNedu(1.64f,2.05f,24,1.08f,1.18f,1.09f,1);
            CasaNedu(2.04f,-1.11f,43,.93f,1.09f,.78f,0);
            CasaNedu(-1.84f,-1.89f,-14,.94f,.87f,.81f,1);
        }

        // Zócalos ochavados, cornisas a dos niveles y remates distintos por vivienda.
        void CasaNedu(float x,float z,float angulo,float ancho,float fondo,float h,int remate)
        {
            float a=ancho*.5f,b=fondo*.5f;
            var solar=distribucion.Solar(x,z,Mathf.Max(a,b)+.245f);
            var pie=Pie(solar.x,solar.y);
            var giro=Quaternion.Euler(0,angulo,0);
            Vector3 P(float u,float y,float v)=>pie+giro*new Vector3(u,y,v);
            var roca=Color.white*R(.93f,1.13f);
            var metal=new Color(2.94f,2.08f,1.28f);
            var sombra=roca*.28f;
            manchas.Add(new Vector4(solar.x,solar.y,ancho,fondo));
            void Caja(float u,float y,float v,float w,float alto,float d,Color color,int tipo=LosaNedu)
                =>Bloque(P(u,y,v),new Vector3(w,alto,d),color,giro,tipo);
            void Moldura(Vector3 p,Vector3 q,float grosor,Color c,int tipo=BronceNedu)
            {
                var dir=q-p;
                Bloque((p+q)*.5f,new Vector3(grosor,grosor,dir.magnitude+.008f),c,
                    Quaternion.LookRotation(dir,giro*Vector3.back),tipo);
            }
            Vector3 Vertice(int i,float y,float r,float t)
            {
                float chaflan=Mathf.Min(r,t)*.28f;
                float u=i==0 || i>=6?-r:r;
                float v=i<3 || i==7?-t:t;
                if(i==0 || i==1 || i==4 || i==5) u-=Mathf.Sign(u)*chaflan;
                else v-=Mathf.Sign(v)*chaflan;
                return P(u,y,v);
            }
            void Franja(float y,float y2,float r,float t,float sup,float prof,Color tono,int tipo=LosaNedu,bool tapa=false)
            {
                for(int i=0;i<8;i++)
                {
                    int j=(i+1)%8;
                    var c=Vertice(j,y2,sup,prof);
                    var d=Vertice(i,y2,sup,prof);
                    CaraAldea(Vertice(i,y,r,t),Vertice(j,y,r,t),c,d,tono,tipo);
                    if(!tapa)continue;
                    int k=puntos.Count;
                    Punto(P(0,y2,0),tono,0,0,tipo);Punto(d,tono,0,0,tipo);Punto(c,tono,0,0,tipo);
                    Tri(k,k+2,k+1);
                }
            }
            void Cornisa(float y,float r,float t)
            {
                Franja(y-.084f,y,r-.087f,t-.087f,r,t,roca);
                Franja(y,y+.033f,r,t,r,t,metal,BronceNedu);
                Franja(y+.033f,y+.091f,r,t,r-.028f,t-.028f,roca*1.13f,LosaNedu,true);
            }
            Franja(-.165f,.175f,a+.061f,b+.061f,a,b,roca*.83f);
            Franja(.175f,h,a,b,a,b,roca,MuroNedu);
            Franja(.186f,.22f,a+.013f,b+.013f,a+.013f,b+.013f,metal*.75f,BronceNedu);
            Cornisa(h,a+.081f,b+.081f);

            // Vanos con dintel a inglete, tallados en las cuatro fachadas.
            void Vano(int cara,float u,float y,float w,float alto,bool puerta=false)
            {
                var rot=giro*Quaternion.Euler(0,90*cara,0);
                float profundidad=cara%2==0?b:a;
                Vector3 V(float dx,float dy,float saliente)
                    =>pie+rot*new Vector3(u+dx,y+dy,-profundidad-saliente);
                float arco=w*.52f;
                float recto=alto-arco;
                void Panel(float extra,float avance,Color tono,int tipo)
                {
                    float r=w*.5f+extra;
                    CaraAldea(V(-r,-extra,avance),V(r,-extra,avance),V(r,recto,avance),V(-r,recto,avance),tono,tipo);
                    int k=puntos.Count;
                    Punto(V(-r,recto,avance),tono,0,0,tipo);
                    Punto(V(r,recto,avance),tono,0,0,tipo);
                    Punto(V(0,alto+extra,avance),tono,0,0,tipo);
                    Tri(k,k+1,k+2);
                }
                Panel(.043f,.011f,sombra,LosaNedu);
                Panel(0,.019f,puerta?roca*.67f:Tono(212,124,46)*R(.58f,.97f),puerta?LosaNedu:5);
                float borde=puerta?.053f:.016f;
                for(int s=-1;s<=1;s+=2)
                {
                    float r=s*(w+borde)*.5f;
                    Moldura(V(r,0,.035f),V(r,recto,.035f),borde,puerta?roca*1.32f:metal*.76f,puerta?LosaNedu:BronceNedu);
                    Moldura(V(r,recto,.035f),V(0,alto+borde*.6f,.035f),borde,metal);
                }
                if(puerta)
                {
                    Moldura(V(0,0,.026f),V(0,alto-.02f,.026f),.016f,metal*.69f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        float bordeHoja=s*w*.391f;
                        Moldura(V(bordeHoja,0,.037f),V(bordeHoja,recto,.037f),.015f,metal*.62f);
                        for(int j=0;j<2;j++)
                        {
                            float nivel=recto*(.21f+.51f*j);
                            Moldura(V(bordeHoja,nivel,.037f),V(s*w*.115f,nivel,.037f),.022f,metal*.79f);
                        }
                        Moldura(V(0,recto*.31f,.053f),V(s*w*.147f,recto*.51f,.053f),.018f,metal);
                        Moldura(V(0,recto*.71f,.053f),V(s*w*.147f,recto*.51f,.053f),.018f,metal);
                    }
                    for(int i=0;i<3;i++)
                        Caja(0,.024f+i*.049f,-b-.126f+i*.043f,w+.216f-i*.041f,.06f,.277f-i*.086f,roca);
                }
                else
                {
                    var luz=V(0,alto*.5f,.056f);
                    lucesAldea.Add(new Vector4(luz.x,luz.y,luz.z,w*2.24f));
                    Bloque(V(0,recto*.52f,.027f),new Vector3(w,.022f,.023f),sombra,rot,LosaNedu);
                    Bloque(V(0,-.018f,.037f),new Vector3(w+.073f,.047f,.078f),roca,rot,LosaNedu);
                }
            }
            float altoPuerta=remate==2?.719f:.468f;
            float umbral=altoPuerta*.55f;
            Vano(0,0,.134f,umbral,altoPuerta,true);
            foreach(int s in new[]{-1,1})
            {
                float u=s*(umbral*.5f+.093f);
                Caja(u,altoPuerta*.51f+.088f,-b-.058f,.107f,altoPuerta+.08f,.139f,roca);
                Caja(u,altoPuerta+.09f,-b-.06f,.142f,.055f,.169f,metal,BronceNedu);
                Moldura(P(u,.09f+altoPuerta,-b-.078f),P(0,.279f+altoPuerta,-b-.078f),.109f,roca*1.47f,LosaNedu);
                Moldura(P(u,.14f+altoPuerta,-b-.135f),P(0,.329f+altoPuerta,-b-.135f),.026f,metal);
                for(int lado=-1;lado<=1;lado+=2)
                {
                    float dx=s*a*.79f,dz=lado*b*.805f;
                    Caja(dx,h*.5f,dz,.145f,h,.156f,roca*1.23f);
                    Caja(dx,.144f,dz,.199f,.25f,.202f,roca*.85f);
                    Caja(dx,h-.16f,dz,.177f,.054f,.18f,metal,BronceNedu);
                    Caja(dx,h-.094f,dz,.204f,.087f,.207f,roca);
                }
                for(int cara=1;cara<=3;cara++)
                    Vano(cara,s*(cara==2?a:b)*.335f,.316f,.116f,Mathf.Min(.406f,h-.51f));
            }
            if(remate==2)
            {
                Cornisa(.968f,a+.054f,b+.054f);
                for(int cara=0;cara<4;cara++)
                    for(int i=-1;i<=1;i++) Vano(cara,.234f*i,1.102f,.096f,.229f);
            }

            float baseTecho=h+.091f;
            if(remate==0)
            {
                for(int i=0;i<3;i++)
                {
                    float y=baseTecho+i*.108f;
                    float r=a-i*.129f,t=b-i*.102f;
                    Franja(y,y+.081f,r,t,r-.021f,t-.021f,roca*.89f);
                    Franja(y+.081f,y+.108f,r,t,r,t,metal*.83f,BronceNedu);
                    Franja(y+.108f,y+.108f,r,t,r-.027f,t-.027f,metal*.81f,BronceNedu);
                    Franja(y+.108f,y+.108f,r-.027f,t-.027f,r-.041f,t-.041f,roca,LosaNedu,true);
                }
                Caja(0,baseTecho+.368f,0,.256f,.089f,.34f,roca);
            }
            else
            {
                // Bóveda facetada con nervios de bronce y linterna de piedra.
                float alto=remate==2?.698f:.428f;
                float r=a,t=b,y=baseTecho;
                for(int j=1;j<=5;j++)
                {
                    float fase=j*Mathf.PI*.1f;
                    float escala=.224f+.776f*Mathf.Cos(fase);
                    float yy=baseTecho+alto*Mathf.Sin(fase);
                    Franja(y,yy,r,t,a*escala,b*escala,roca*(.78f+j*.079f));
                    for(int i=0;i<8;i++)
                    {
                        var p=Vertice(i,y,r,t);
                        var q=Vertice(i,yy,a*escala,b*escala);
                        Tramo(p,q,.019f,.018f,Tono(163,112,51),6);
                    }
                    y=yy;r=a*escala;t=b*escala;
                }
                // Crestería de piedra en los vértices de la bóveda.
                for(int i=0;i<8;i++)
                {
                    var p=Vertice(i,baseTecho,a,b);
                    var cima=p+Vector3.up*(remate==2?.226f:.154f);
                    Tramo(p,cima,.067f,.007f,Tono(91,109,128),4);
                    Tramo(cima-Vector3.up*.083f,cima,.036f,.003f,Tono(183,137,68),4);
                }
                Cornisa(y+.042f,r+.067f,t+.067f);
                Franja(y+.13f,y+.298f,r,t,.042f,.042f,roca);
                Tramo(P(0,y+.29f,0),P(0,y+.468f,0),.057f,.004f,Tono(181,126,57),6);
            }
        }
    }
}
