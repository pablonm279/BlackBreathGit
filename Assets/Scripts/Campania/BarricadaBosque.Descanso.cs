using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoDescanso=3;
    static Material descanso;

    internal static bool PrepararDescanso()
    {
        if(descanso!=null) return true;
        var shader=Resources.Load<Shader>("RemansoBosque");
        if(!shader || !shader.isSupported) return false;
        descanso=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        return true;
    }

    sealed partial class Modelo
    {
        const int Sectores=64;
        const float CentroX=.16f, CentroZ=1.085f;
        Vector3[,] ribera;
        float nivelAgua;
        static readonly Color pasto=Tono(108,120,57), musgo=Tono(96,105,45),
            piedraRio=Tono(115,103,83), olivo=Tono(113,126,54), hojaSol=Tono(173,165,74);

        // Una malla de anillos define el contorno del agua y la pendiente de la orilla.
        void Laguna()
        {
            ribera=new Vector3[Sectores,6];
            nivelAgua=Pie(CentroX,CentroZ).y;
            for(int i=0;i<Sectores;i++)
            {
                float a=2*Mathf.PI*i/Sectores,x=Mathf.Cos(a),z=Mathf.Sin(a);
                float f=1+.061f*Mathf.Sin(3*a+.7f)+.043f*Mathf.Cos(5*a)+.028f*Mathf.Sin(9*a);
                var borde=new Vector3(CentroX+x*1.11f*f,0,CentroZ+z*.652f*f);
                var exterior=new Vector3(2.19f*x,0,.765f+z*(z>0?1.42f:1.18f));
                // Mantener libre el aro y dar una forma orgánica al encuentro con el camino.
                if(z<0) exterior.z+=.85f*Mathf.Exp(-exterior.x*exterior.x*2);
                exterior+=new Vector3(x,0,z)*R(-.083f,.083f);
                for(int j=0;j<6;j++)
                {
                    var p=Vector3.Lerp(borde,exterior,j*.2f);
                    ribera[i,j]=Pie(p.x,p.z);
                }
                nivelAgua=Mathf.Max(nivelAgua,ribera[i,0].y);
            }
            nivelAgua+=.046f;
            for(int i=0;i<Sectores;i++)
            for(int j=0;j<6;j++)
            {
                var p=ribera[i,j];
                float elevacion=j==0?0:j==1?R(.043f,.083f):R(.056f,.132f);
                p.y=Mathf.Lerp(nivelAgua+elevacion,p.y+.011f,Mathf.SmoothStep(0,1,(j-1)*.25f));
                ribera[i,j]=p;
            }
            for(int j=0;j<=22;j++)
            for(int i=0;i<=Sectores;i++)
            {
                float r=j/22f;
                var p=Vector3.Lerp(new Vector3(CentroX,nivelAgua,CentroZ),ribera[i%Sectores,0],r);
                Punto(p,Color.white,r,0,1);
                if(i>0&&j>0) UnirFila(Sectores+1);
            }
            for(int j=0;j<6;j++)
            for(int i=0;i<=Sectores;i++)
            {
                var p=ribera[i%Sectores,j];
                float sombra=1-.52f*Mathf.Exp(-((p.x+1.18f)*(p.x+1.18f)+p.z*p.z)*3);
                Punto(p,(j==0?Tono(67,63,37):pasto)*R(.52f,.96f)*sombra,j*.2f,0,2);
                if(i>0&&j>0) UnirFila(Sectores+1);
            }
        }

        Vector3 Orilla(float sector,float franja)
        {
            int i=Mathf.FloorToInt(sector)%Sectores,k=(i+1)%Sectores;
            int j=Mathf.Clamp(Mathf.FloorToInt(franja),0,4);
            float t=sector-Mathf.Floor(sector);
            return Vector3.Lerp(Vector3.Lerp(ribera[i,j],ribera[k,j],t),
                Vector3.Lerp(ribera[i,j+1],ribera[k,j+1],t),franja-j);
        }

        void Vegetacion()
        {
            for(int i=0;i<335;i++)
            {
                float sector=R(0,Sectores),franja=R(.28f,4.82f);
                var p=Orilla(sector,franja);
                if(p.z<.59f && Mathf.Abs(p.x)<.82f)continue;
                bool junco=franja<1.4f && (sector<4 || sector>55 || (sector>14 && sector<19) || (sector>34 && sector<39));
                float h=junco?R(.21f,.46f):R(.049f,.19f);
                Color tono=Color.Lerp(musgo,hojaSol,R(0,.65f))*R(.52f,1.21f);
                for(int j=0;j<(junco?10:6);j++)
                {
                    float a=R(0,6.283f);
                    var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var lateral=Vector3.Cross(dir,Vector3.up)*R(.008f,.022f);
                    var b=p+dir*R(.006f,.094f)-Vector3.up*.038f;
                    var punta=b+Vector3.up*h*R(.65f,1.28f)+dir*R(.046f,.147f);
                    var mitad=(b+punta)*.5f+Vector3.up*h*.19f;
                    int k=puntos.Count;
                    Punto(b-lateral,tono*.21f,0,0,3);Punto(b+lateral,tono*.21f,0,0,3);
                    Punto(mitad-lateral*.56f,tono*.76f,0,.45f,3);Punto(mitad+lateral*.56f,tono,0,.45f,3);
                    Punto(punta,tono*1.38f,0,1,3);
                    Tri(k,k+1,k+2);Tri(k+1,k+3,k+2);Tri(k+2,k+3,k+4);
                }
                if(i%10!=0||junco)continue;
                for(int j=0;j<4;j++)
                {
                    var flor=p+new Vector3(R(-.072f,.072f),R(.105f,.194f),R(-.064f,.064f));
                    Tramo(p-Vector3.up*.02f,flor,.006f,.004f,musgo,3);
                    for(int l=0;l<5;l++)
                    {
                        float a=l*1.25664f;
                        var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*.032f;
                        var w=Vector3.Cross(d,Vector3.up)*.43f;
                        int k=puntos.Count;
                        Punto(flor,laton);Punto(flor+d-w+Vector3.up*.012f,lona*1.78f);
                        Punto(flor+d+w+Vector3.up*.012f,lona*1.78f);Tri(k,k+1,k+2);
                    }
                }
            }
            for(int i=0;i<54;i++)
            {
                var p=Orilla(R(0,Sectores),R(.01f,.71f));
                float tam=R(.034f,.126f);
                Bulto(p-Vector3.up*.023f,new Vector3(tam,tam*.54f,tam*.76f),piedraRio*R(.54f,1.14f),
                    Quaternion.Euler(0,R(0,360),R(-17,17)),6);
            }
        }

        // Secciones irregulares a lo largo de una rama curvada, sin juntas entre tramos.
        void Leño(float radio,float fin,Color tono,params Vector3[] p)
        {
            const int n=10;
            Vector3 normal=Vector3.forward;
            for(int j=0;j<p.Length;j++)
            {
                var eje=(p[Mathf.Min(p.Length-1,j+1)]-p[Mathf.Max(0,j-1)]).normalized;
                if(Mathf.Abs(Vector3.Dot(eje,normal))>.99f)normal=Vector3.up;
                var lateral=Vector3.Cross(normal,eje).normalized;
                normal=Vector3.Cross(eje,lateral);
                float t=j/(float)(p.Length-1);
                for(int i=0;i<=n;i++)
                {
                    float a=6.283185f*i/n;
                    var d=normal*Mathf.Cos(a)+lateral*Mathf.Sin(a);
                    float r=Mathf.Lerp(radio,fin,t)*(1+.115f*Mathf.Sin(4*a+t*2));
                    Punto(p[j]+d*r,tono*(.76f+.19f*Mathf.Cos(5*a)),i/(float)n,t,4);
                    if(i>0&&j>0)UnirFila(n+1);
                }
            }
        }

        void Follaje(Vector3 centro,float tam,int ramillas=14,float escalaHoja=1)
        {
            // Pequeñas ramillas con hojas plegadas en distintas direcciones.
            for(int j=0;j<ramillas;j++)
            {
                float a=j*2.4f;
                var dir=new Vector3(Mathf.Sin(a),R(-.48f,.96f),Mathf.Cos(a));
                var punta=centro+dir*tam*R(.4f,1.12f);
                var lado=Vector3.Cross(dir,Vector3.up).normalized;
                int t=puntos.Count;
                Punto(centro-lado*.009f,roble);Punto(centro+lado*.009f,roble);Punto(punta,corte,0,0,0);
                Tri(t,t+1,t+2);
                for(int i=0;i<8;i++)
                {
                    var b=Vector3.Lerp(centro,punta,.22f+.108f*i);
                    var d=(dir*.62f+lado*(i%2==0?1:-1)+Vector3.up*R(-.8f,.88f)).normalized;
                    var w=Vector3.Cross(d,Vector3.up).normalized*R(.034f,.066f)*escalaHoja;
                    var medio=b+d*R(.072f,.113f)*escalaHoja;
                    var color=Color.Lerp(olivo,hojaSol,Mathf.Clamp01(.27f+dir.y*.44f+R(-.29f,.37f)))*R(.49f,1.17f);
                    int k=puntos.Count;
                    Punto(b,color*.46f,0,.35f,5);Punto(medio+w,color*.92f,0,.72f,5);
                    Punto(medio+Vector3.up*(.025f*escalaHoja),color,0,.74f,5);Punto(medio-w,color*.92f,0,.72f,5);
                    Punto(medio+(d*.091f-Vector3.up*.043f)*escalaHoja,color*1.26f,0,1,5);
                    Tri(k,k+1,k+2);Tri(k,k+2,k+3);Tri(k+1,k+2,k+4);Tri(k+2,k+3,k+4);
                }
            }
        }

        void ArbolVivo()
        {
            var pie=Orilla(28,1.44f);
            Vector3 A(float x,float y,float z=0)=>pie+new Vector3(x,y,z);
            var madera=Tono(111,80,48);
            for(int j=0;j<9;j++)
            {
                var d=new Vector3(Mathf.Sin(j*.698f),0,Mathf.Cos(j*.698f));
                Leño(.11f,.009f,madera,A(0,.27f),A(0,.097f)+d*.253f,A(0,.05f)+d*.432f,A(0,-.066f)+d*R(.57f,.77f));
            }
            Leño(.217f,.064f,madera,A(0,-.054f),A(-.035f,.32f),A(-.218f,.73f),A(-.178f,1.023f),
                A(.084f,1.41f,.05f),A(.354f,1.77f,.074f),A(.285f,2.13f,.19f));
            Leño(.141f,.018f,madera,A(.04f,.075f),A(.121f,.47f),A(.094f,.79f),A(.31f,1.095f),A(.694f,1.27f),
                A(.91f,1.208f),A(1.195f,1.30f),A(1.43f,1.405f));
            void BrazoVerde(Vector3 a,Vector3 b,Vector3 c,float r,float hojas)
            {
                var union=Vector3.Lerp(a,b,.49f)+new Vector3(.04f,-.055f,.06f);
                Leño(r,.013f,madera,a,union,b,c);
                var brote=b+new Vector3(R(-.26f,.26f),R(.13f,.32f),R(-.3f,.3f));
                Leño(r*.55f,.006f,roble,union,b+Vector3.up*.093f,brote);
                Follaje(c,hojas);
                Follaje(brote,hojas*.78f);
            }
            BrazoVerde(A(-.21f,.82f),A(-.638f,1.11f),A(-.985f,.97f,-.03f),.093f,.335f);
            BrazoVerde(A(-.14f,1.05f),A(-.324f,1.53f),A(-.71f,1.56f,.22f),.077f,.381f);
            BrazoVerde(A(.135f,1.51f),A(-.071f,1.88f,.13f),A(-.39f,2.08f,.07f),.08f,.394f);
            BrazoVerde(A(.28f,1.71f),A(.716f,1.97f),A(1.017f,2.12f,-.11f),.068f,.37f);
            BrazoVerde(A(.3f,1.86f),A(.19f,2.3f,.11f),A(.419f,2.51f,.07f),.074f,.418f);
            BrazoVerde(A(.28f,1.745f),A(.47f,2.015f,-.32f),A(.26f,2.09f,-.515f),.061f,.352f);
            BrazoVerde(A(.69f,1.27f),A(.848f,1.55f,.14f),A(.974f,1.606f,.37f),.053f,.29f);
            BrazoVerde(A(1.127f,1.282f),A(1.467f,1.409f),A(1.723f,1.317f,-.103f),.042f,.23f);
            Follaje(A(-.185f,1.44f,-.31f),.36f);
        }

        void TroncoCaido()
        {
            Vector3 a=Orilla(9,2.08f)+Vector3.up*.134f;
            Vector3 b=Orilla(60,3.28f)+Vector3.up*.137f;
            TroncoCaido(a,b);
        }

        void TroncoCaido(Vector3 a,Vector3 b)
        {
            var eje=(b-a).normalized;
            var x=Vector3.Cross(eje,Vector3.up).normalized;
            var y=Vector3.Cross(x,eje);
            var color=Tono(101,74,49);
            // Fuste roto con albura visible y una sola corteza continua.
            const int n=28;
            for(int j=0;j<=5;j++)
            for(int i=0;i<=n;i++)
            {
                float ang=(i%n)*6.283185f/n;
                var d=x*Mathf.Cos(ang)+y*Mathf.Sin(ang);
                float surco=.013f*Mathf.Cos(ang*11)+.012f*Mathf.Sin(ang*7);
                float t=j*.2f;
                float quiebre=j==0?-.068f*(1+Mathf.Cos(ang*5)):j==5?.016f*Mathf.Sin(ang*8):0;
                var centro=Vector3.Lerp(a,b,t)+eje*quiebre;
                Punto(centro+d*(.188f+.026f*t+surco),color*(.91f+surco*11),i/(float)n,t,4);
                if(i>0&&j>0)UnirFila(n+1);
            }
            int tapa=puntos.Count;
            Punto(b,corte,0,0,7);
            for(int i=0;i<=n;i++)
            {
                var p=puntos[tapa-n-1+i];
                Punto(p,corte,Vector3.Dot(p-b,x)*4.8f,Vector3.Dot(p-b,y)*4.8f,7);
                if(i>0) Tri(tapa,tapa+i,tapa+i+1);
            }
            Leño(.074f,.024f,roble,a+eje*.28f,a+y*.216f+eje*.15f,a+y*.321f-eje*.083f);
            for(int j=0;j<23;j++)
            {
                float ang=R(-.74f,.8f);
                var p=Vector3.Lerp(a,b,R(.19f,.69f))+.196f*(Mathf.Cos(ang)*y+Mathf.Sin(ang)*x);
                Bulto(p,new Vector3(.079f,.029f,.099f),musgo*R(.47f,1.03f),Quaternion.identity,6);
            }
        }

        void PiedraDelClaro()
        {
            var pie=Orilla(39,2.99f)-Vector3.up*.032f;
            var giro=Quaternion.Euler(19,9,-4);
            Vector3 P(float x,float y,float z=0)=>pie+Vector3.up*.314f+giro*new Vector3(x,y,z);
            var perfil=new[]{new Vector2(-.57f,-.47f),new Vector2(-.595f,-.19f),new Vector2(-.472f,.141f),
                new Vector2(-.21f,.461f),new Vector2(-.056f,.535f),new Vector2(.159f,.47f),
                new Vector2(.399f,.236f),new Vector2(.524f,-.056f),new Vector2(.601f,-.43f)};
            int inicio=puntos.Count;
            Punto(P(0,0,-.219f),piedraRio,0,0,6);
            var radios=new[]{.82f,1,.91f,.63f,0};
            var fondos=new[]{-.206f,-.097f,.153f,.335f,.38f};
            for(int j=0;j<radios.Length;j++)
            for(int i=0;i<=perfil.Length;i++)
            {
                var p=perfil[i%perfil.Length]*radios[j];
                int k=puntos.Count;
                Punto(P(p.x,p.y,fondos[j]+R(-.019f,.019f)),piedraRio*R(.55f,.94f),p.x,p.y,6);
                if(i==0) continue;
                if(j==0) Tri(inicio,k-1,k);
                else UnirFila(perfil.Length+1);
            }
            var marca=Tono(235,216,166);
            // La estrella y las dos ondas tienen un bisel de piedra más clara.
            for(int j=0;j<8;j++)
            {
                Vector3 Pico(int i)
                {
                    float a=i*Mathf.PI/4;
                    float r=i%2==0?.146f:.056f;
                    return P(Mathf.Sin(a)*r,.205f+Mathf.Cos(a)*r,-.237f);
                }
                int k=puntos.Count;
                Punto(P(0,.205f,-.285f),marca);Punto(Pico(j),marca*.89f);Punto(Pico(j+1),marca*.86f);
                Punto(Pico(j)+giro*Vector3.forward*.06f,piedraRio);
                Punto(Pico(j+1)+giro*Vector3.forward*.06f,piedraRio);
                Tri(k,k+1,k+2);Tri(k+1,k+3,k+4);Tri(k+1,k+2,k+4);
            }
            for(int j=0;j<2;j++)
            for(int i=0;i<=22;i++)
            {
                float t=i/22f;
                float x=(t-.5f)*.685f,y=-.043f-.134f*j+.043f*Mathf.Sin(6.283f*t);
                float r=.045f*Mathf.Pow(Mathf.Sin(Mathf.PI*t)*.9999f+.0001f,.49f);
                int k=puntos.Count;
                Punto(P(x,y-r,-.193f),piedraRio);Punto(P(x,y-r,-.252f),marca*.68f);
                Punto(P(x,y,-.274f),marca);Punto(P(x,y+r,-.249f),marca);
                Punto(P(x,y+r,-.193f),piedraRio);
                if(i>0)for(int f=0;f<4;f++){int b=k+f;Tri(b-5,b,b+1);Tri(b-5,b-4,b+1);}
            }
            for(int j=0;j<15;j++)
            {
                float t=R(0,1);
                Bulto(P(-.48f+.315f*t,.148f+.322f*t,R(-.155f,.047f)),new Vector3(.085f,.052f,.104f),
                    musgo*R(.39f,.95f),giro,6);
            }
        }

        void ConstruirDescanso()
        {
            Laguna();
            inicioFoco=puntos.Count;
            ArbolVivo();
            finFoco=puntos.Count;
            Vegetacion();
            TroncoCaido();
            PiedraDelClaro();
        }

        void Luciernagas()
        {
            for(int i=0;i<11;i++)
            {
                var p=Orilla(R(0,Sectores),R(1,4))+Vector3.up*R(.15f,.67f);
                int k=puntos.Count;
                for(int j=0;j<4;j++)
                {
                    float u=j%2,v=j/2;
                    Punto(p+new Vector3(u-.5f,.82f*(v-.5f),.57f*(v-.5f))*.126f,Color.white,u,v,-3-i);
                }
                Tri(k,k+1,k+2);Tri(k+1,k+2,k+3);
            }
        }
    }
}
