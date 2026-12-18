using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoSalvamento=16;
    static Material salvamento;

    internal static bool PrepararSalvamento()
    {
        if (salvamento) return true;
        if (!PrepararEvento()) return false;
        salvamento=new Material(evento){hideFlags=HideFlags.HideAndDontSave};
        salvamento.SetFloat("_Salvamento",1);
        return true;
    }

    sealed partial class Modelo
    {
        void ConstruirMochila()
        {
            var pie=Pie(0,1.25f);
            var giro=Quaternion.Euler(0,-10,-3);
            Vector3 P(float x,float y,float z)=>pie+giro*new Vector3(x,y,z);
            var piel=Tono(126,77,46);
            var tira=Tono(68,39,25);
            var borde=Tono(163,107,65);
            var hebilla=Tono(185,142,77);
            // Cortes horizontales de cuero, de esquinas redondeadas.
            void Bolsa(float x,float y,float z,float ancho,float alto,float fondo,Color color)
            {
                const int n=24;
                float Curva(float t)=>Mathf.Sign(t)*Mathf.Pow(Mathf.Abs(t),.57f);
                for(int j=0;j<=12;j++)
                for(int i=0;i<=n;i++)
                {
                    float a=i*2*Mathf.PI/n,t=(j-6)*Mathf.PI/12;
                    float r=Curva(Mathf.Cos(t))*(1+.016f*Mathf.Sin(3*a+t*5));
                    float u=r*Curva(Mathf.Cos(a)),v=r*Curva(Mathf.Sin(a));
                    float h=Curva(Mathf.Sin(t));
                    Punto(P(x+u*ancho,y+h*alto,z+v*fondo),color*(.88f+.17f*h),u,h,6);
                    if(i*j>0)UnirFila(n+1);
                }
            }
            Bolsa(0,.727f,0,.76f,.777f,.427f,piel);
            Bolsa(0,1.308f,-.05f,.781f,.262f,.46f,piel*1.23f);
            Bolsa(-.23f,.474f,-.407f,.441f,.36f,.18f,piel*.85f);
            Bolsa(-.23f,.709f,-.438f,.46f,.133f,.174f,piel*1.16f);
            for(int s=-1;s<=1;s+=2)
            {
                Bolsa(s*.828f,.523f,.018f,.19f,.425f,.291f,piel*.75f);
                Bolsa(s*.834f,.81f,.014f,.203f,.136f,.315f,piel);
                Ribete(tira,.062f,P(s*.43f,1.34f,.31f),P(s*.646f,1.1f,.63f),
                    P(s*.69f,.45f,.58f),P(s*.62f,.197f,.19f));
                float x=.53f*s;
                Tabla(P(x,1.141f,-.504f),new Vector3(.134f,.6f,.043f),tira,giro);
                for(int k=-1;k<=1;k+=2)
                {
                    Tabla(P(x+k*.081f,.953f,-.542f),new Vector3(.023f,.17f,.028f),hebilla,giro);
                    Tabla(P(x,.953f+k*.077f,-.542f),new Vector3(.178f,.021f,.028f),hebilla,giro);
                }
                Bulto(P(x,.947f,-.569f),Vector3.one*.026f,hebilla,giro,6);
            }
            // Manta enrollada y dos correas que rodean el rollo.
            var manta=Tono(94,101,77);
            Tramo(P(-.93f,1.657f,.06f),P(.93f,1.657f,.06f),.253f,.244f,manta,20);
            foreach(int s in new[]{-1,1})
            {
                Tramo(P(s*.47f,1.657f,.06f),P(s*.59f,1.657f,.06f),.263f,.263f,tira,20);
                Ribete(tira,.057f,P(s*.53f,1.66f,-.178f),P(s*.53f,1.512f,-.356f),P(s*.53f,1.37f,-.487f));
                var espiral=new Vector3[42];
                for(int j=0;j<espiral.Length;j++)
                {
                    float a=j*.36f,r=.028f+.005f*j;
                    espiral[j]=P(.932f*s,1.657f+Mathf.Cos(a)*r,.06f+Mathf.Sin(a)*r);
                }
                Ribete(manta*.49f,.011f,espiral);
            }
            for(int j=0;j<17;j++)
            {
                float x=-.598f+j*.044f;
                Tramo(P(x,.666f,-.61f),P(x+.022f,.666f,-.61f),.006f,.006f,borde,4);
            }
            // El cuerno de aviso de la misión cuelga de la solapa.
            var eje=giro*Quaternion.Euler(0,24,12);
            Vector3 H(float x,float y,float z)=>P(-.134f,1.36f,-.724f)+eje*new Vector3(x,y,z);
            var perfil=new (float x,float r)[]{(-.65f,.062f),(-.626f,.078f),(-.58f,.074f),(-.565f,.042f),
                (-.26f,.06f),(.014f,.102f),(.18f,.147f),(.34f,.23f),(.468f,.325f),(.493f,.344f),
                (.524f,.342f),(.536f,.311f),(.486f,.293f),(.34f,.188f),(.16f,.094f),(.08f,0)};
            for(int j=0;j<perfil.Length;j++)
            for(int i=0;i<=24;i++)
            {
                float a=i*Mathf.PI/12;
                var (x,r)=perfil[j];
                var tono=j>=12?Tono(63,39,20):j>=8?Tono(240,203,129):Tono(205,157,91);
                Punto(H(x,r*Mathf.Cos(a),r*Mathf.Sin(a)),tono,0,0,j>=12?6:7);
                if(i*j>0)UnirFila(25);
            }
            Tramo(H(-.283f,0,0),H(-.225f,0,0),.081f,.083f,tira,14);
            Ribete(tira,.028f,H(-.26f,0,-.068f),H(-.26f,-.137f,-.066f),H(-.16f,-.244f,-.071f));
            // Nota prendida por el extremo superior. Sólo el papel responde al viento.
            var papel=giro*Quaternion.Euler(22,0,-13);
            var centro=P(.398f,.627f,-.732f);
            var pin=centro+papel*new Vector3(0,.309f,-.149f);
            Tramo(P(.343f,.878f,-.343f),pin,.016f,.019f,hebilla,7);
            Bulto(pin,Vector3.one*.037f,hebilla,giro,8);
            manchas.Add(new Vector4(0,1.25f,1.41f,.877f));
            Pergamino(centro,.665f,papel,false,nota:true);
        }
    }
}
