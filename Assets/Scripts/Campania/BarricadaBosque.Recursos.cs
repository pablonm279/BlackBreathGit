using UnityEngine;

internal sealed partial class BarricadaBosque
{
    internal const int CodigoRecursos=5;

    sealed partial class Modelo
    {
        static readonly Color granito=Tono(128,119,105), frutaRoja=Tono(188,61,38),
            frutaMadura=Tono(212,116,44), baya=Tono(135,70,98);

        void RocaSilvestre(float x,float z,float ancho,float alto,float fondo,Color tono)
        {
            var pie=Pie(x,z);
            manchas.Add(new Vector4(x,z,ancho*1.4f,fondo*1.46f));
            float fase=R(0,6.28f);
            var anillos=new[]{-.18f,.24f,.76f,1f};
            var radios=new[]{.89f,1,.79f,.39f};
            const int n=8;
            var anterior=new Vector3[n];
            var actual=new Vector3[n];
            void Faceta(Vector3 a,Vector3 b,Vector3 c)
            {
                int k=puntos.Count;
                Color cara=tono*R(.75f,1.14f);
                void V(Vector3 p)=>Punto(p,cara,0,(p.y-pie.y)/alto-.32f,6);
                V(a);V(b);V(c);Tri(k,k+1,k+2);
            }
            for(int j=0;j<4;j++)
            {
                for(int i=0;i<n;i++)
                {
                    float t=fase+i*2*Mathf.PI/n+.1f*j;
                    float r=radios[j]*R(.86f,1.13f);
                    actual[i]=pie+new Vector3(ancho*(r*Mathf.Cos(t)+.045f*j),
                        alto*(anillos[j]+R(-.088f,.07f)),fondo*r*Mathf.Sin(t));
                }
                for(int i=0;i<n;i++)
                {
                    int k=(i+1)%n;
                    if(j>0)
                    {
                        Faceta(anterior[i],anterior[k],actual[i]);
                        Faceta(actual[i],anterior[k],actual[k]);
                    }
                    if(j==3) Faceta(actual[k],actual[i],pie+new Vector3(.14f*ancho,alto*1.018f,0));
                }
                var aux=anterior; anterior=actual; actual=aux;
            }
        }

        void PiedraRecursos()
        {
            var pie=Pie(-.83f,1.115f);
            var giro=Quaternion.Euler(21,-6,3);
            Vector3 P(float x,float y,float z=0)=>pie+Vector3.up*.57f+giro*new Vector3(x,y,z);
            var perfil=new[]{new Vector2(-.83f,-.69f),new Vector2(-.82f,.03f),new Vector2(-.64f,.453f),
                new Vector2(-.34f,.613f),new Vector2(.206f,.642f),new Vector2(.54f,.48f),
                new Vector2(.736f,.21f),new Vector2(.81f,-.23f),new Vector2(.62f,-.72f)};
            var escalaPiedra=new[]{.87f,1,.88f,.49f,0};
            var fondo=new[]{-.22f,-.099f,.27f,.49f,.55f};
            int inicio=puntos.Count;
            Punto(P(0,0,-.232f),granito*.84f,0,0,6);
            for(int j=0;j<fondo.Length;j++)
            for(int i=0;i<=perfil.Length;i++)
            {
                var v=perfil[i%perfil.Length]*escalaPiedra[j];
                int k=puntos.Count;
                Punto(P(v.x,v.y,fondo[j]+R(-.017f,.017f)),granito*R(.56f,.95f),v.x,v.y,6);
                if(i==0)continue;
                if(j==0) Tri(inicio,k-1,k); else UnirFila(perfil.Length+1);
            }
            manchas.Add(new Vector4(pie.x,pie.z,1.06f,.68f));

            // El pictograma de recolección está esculpido en la cara frontal de la roca.
            var marfil=Tono(236,207,150);
            void Trazo(float x,float y,float u,float v,float r,float fin)=>
                Tramo(P(x,y,-.267f),P(u,v,-.267f),r,fin,marfil,8);
            Trazo(-.33f,-.23f,.295f,.395f,.028f,.013f);
            Trazo(.311f,-.23f,-.32f,.411f,.04f,.031f);
            Trazo(-.464f,.095f,-.376f,.261f,.005f,.045f);
            Trazo(-.376f,.261f,-.241f,.37f,.045f,.052f);
            Trazo(-.241f,.37f,-.082f,.419f,.052f,.006f);
            // Pares de granos a cada lado del tallo y un grano terminal.
            void Grano(float x,float y,float dx,float dy)
            {
                float u=x+dx*.46f,v=y+dy*.46f;
                Trazo(x,y,u,v,.009f,.037f);
                Trazo(u,v,x+dx,y+dy,.037f,.003f);
            }
            for(int i=0;i<4;i++)
            {
                float t=.061f+i*.065f;
                Grano(t-.013f,t+.113f,.008f,.146f);
                Grano(t+.013f,t+.087f,.146f,.008f);
            }
            Grano(.281f,.381f,.109f,.109f);
            Trazo(-.142f,-.329f,.142f,-.329f,.062f,.062f);
            for(int s=-1;s<=1;s+=2)
                Bulto(P(s*.31f,-.335f,-.258f),new Vector3(.07f,.059f,.048f),marfil,giro,5);
            for(int j=0;j<12;j++)
            {
                float t=R(0,1);
                Bulto(P(-.658f+.315f*t,.448f+.169f*t,R(-.19f,.01f)),new Vector3(.098f,.061f,.097f),
                    musgo*R(.31f,.78f),giro,5);
            }
        }

        void Fruto(Vector3 centro,float r,Color color,bool pequeno)
        {
            int n=pequeno?5:9;
            int filas=pequeno?3:6;
            for(int j=0;j<=filas;j++)
            for(int i=0;i<=n;i++)
            {
                float t=j/(float)filas,a=2*Mathf.PI*i/n;
                float radio=Mathf.Sin(t*Mathf.PI)*r*(.83f+.29f*t+.05f*Mathf.Cos(5*a));
                float y=-Mathf.Cos(t*Mathf.PI)*r;
                if(j==filas&&!pequeno)y*=.72f;
                var p=centro+new Vector3(Mathf.Cos(a)*radio,y,Mathf.Sin(a)*radio);
                Punto(p,color*(.59f+.62f*t),0,t,8);
                if(i>0&&j>0) UnirFila(n+1);
            }
        }

        void Frutal()
        {
            Vector3 pie=Pie(1.02f,.882f);
            Vector3 A(float x,float y,float z)=>pie+new Vector3(x,y,z);
            var cortezaFrutal=Tono(99,68,46);
            Leño(.175f,.051f,cortezaFrutal,A(0,-.079f,0),A(.092f,.389f,.035f),A(.071f,.77f,.064f),
                A(-.041f,1.083f,.098f),A(-.1f,1.469f,.039f),A(.012f,1.97f,.06f));
            for(int j=0;j<7;j++)
            {
                var d=new Vector3(Mathf.Sin(.8976f*j),0,Mathf.Cos(.8976f*j));
                Leño(.088f,.012f,cortezaFrutal,A(.056f,.21f,0),A(0,.034f,0)+d*.27f,pie+d*R(.4f,.554f)-Vector3.up*.04f);
            }
            manchas.Add(new Vector4(pie.x,pie.z,.79f,.68f));
            void Copa(Vector3 rama,Vector3 centro,float tam,int frutos)
            {
                var codo=Vector3.Lerp(rama,centro,.53f)-Vector3.up*.134f;
                Leño(.068f,.016f,cortezaFrutal,rama,codo,centro);
                Follaje(centro,tam,16,.84f);
                for(int j=0;j<frutos;j++)
                {
                    float variacion=Mathf.Sin(centro.x*7.4f+j*4.3f+centro.y*2);
                    float a=-1.16f+2.29f*(j+.35f)/frutos+.16f*variacion;
                    var p=centro+new Vector3(Mathf.Sin(a)*tam,R(-.15f,.087f)+.098f*variacion,
                        -Mathf.Cos(a)*tam*(.84f+.13f*variacion));
                    var nudo=p+Vector3.up*.135f;
                    Leño(.017f,.006f,roble,centro,nudo,p+Vector3.up*.05f);
                    Fruto(p,R(.058f,.082f),Color.Lerp(frutaRoja,frutaMadura,R(0,.56f))*.86f,false);
                }
            }
            Copa(A(.065f,.68f,.05f),A(-.581f,1.258f,-.052f),.367f,4);
            Copa(A(.045f,.747f,.05f),A(.632f,1.249f,.01f),.351f,4);
            Copa(A(-.036f,1.07f,.08f),A(.071f,1.402f,-.357f),.387f,4);
            Copa(A(-.09f,1.333f,.05f),A(-.58f,1.755f,.209f),.405f,3);
            Copa(A(-.068f,1.354f,.05f),A(.537f,1.758f,.133f),.41f,3);
            Copa(A(-.069f,1.476f,.038f),A(-.275f,1.861f,-.32f),.342f,3);
            Copa(A(-.089f,1.505f,.03f),A(.286f,1.884f,-.207f),.331f,3);
            Copa(A(0,1.88f,.06f),A(-.064f,2.158f,.074f),.417f,4);
            Follaje(A(.041f,1.71f,.481f),.429f,14,.88f);
        }

        void Matorral(float x,float z,float tam)
        {
            var p=Pie(x,z);
            manchas.Add(new Vector4(x,z,tam*1.46f,tam*1.28f));
            for(int j=0;j<6;j++)
            {
                float a=j*2.4f;
                var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var b=p+(Vector3.up*(1.13f-.098f*j)+d*.6f)*tam;
                Leño(.028f,.007f,roble,p-Vector3.up*.019f,(b+p)*.5f,b);
                int inicio=colores.Count;
                Follaje(b,tam*.61f,7,.57f);
                for(int i=inicio;i<colores.Count;i++) colores[i]*=new Color(.46f,.656f,.83f,1);
                var racimo=b+(d*.49f+Vector3.up*.39f-Vector3.forward*.26f)*tam;
                for(int k=0;k<6;k++)
                {
                    var offset=new Vector3(Mathf.Cos(k*2.4f),.32f*k,Mathf.Sin(k*2.4f))*.033f;
                    Fruto(racimo+offset,.03f,baya*R(.66f,1.26f),true);
                }
            }
        }

        void ConstruirRecursos()
        {
            PiedraRecursos();
            RocaSilvestre(-1.613f,1.023f,.554f,.736f,.452f,granito*.85f);
            RocaSilvestre(-1.385f,1.53f,.497f,.958f,.393f,granito*.76f);
            RocaSilvestre(-1.793f,.551f,.405f,.427f,.37f,piedraRio);
            RocaSilvestre(-.126f,1.125f,.385f,.51f,.431f,granito);
            RocaSilvestre(.3f,1.53f,.52f,.405f,.414f,piedraRio);
            Adorno(1.687f,.983f,.36f,()=>RocaSilvestre(1.687f,.983f,.341f,.335f,.374f,granito));
            inicioFoco=puntos.Count;
            Adorno(1.02f,.882f,.34f,Frutal);
            finFoco=puntos.Count;
            void Caido(float x,float z,float u,float v,float escalaTronco)
            {
                var a=Pie(x,z)+Vector3.up*(.145f*escalaTronco);
                var b=Pie(u,v)+Vector3.up*(.152f*escalaTronco);
                int k=puntos.Count;
                TroncoCaido(a,a+(b-a)/escalaTronco);
                for(int i=k;i<puntos.Count;i++)puntos[i]=a+(puntos[i]-a)*escalaTronco;
                for(int j=0;j<=4;j++)
                {
                    var p=Vector3.Lerp(a,b,j*.25f);
                    manchas.Add(new Vector4(p.x,p.z,.38f,.32f));
                }
            }
            Adorno(-1.4f,.02f,.49f,()=>Caido(-1.96f,.312f,-.833f,-.278f,.92f));
            Adorno(.978f,-.124f,.29f,()=>Matorral(.978f,-.124f,.291f));
            Adorno(1.692f,.214f,.36f,()=>Matorral(1.692f,.214f,.367f));
            Adorno(1.548f,-.56f,.22f,()=>Matorral(1.548f,-.56f,.221f));
            for(int j=0;j<106;j++)
            {
                float x=R(-2.08f,2.08f),z=R(-.94f,1.734f);
                if(x*x+z*z>5.15f || Mathf.Abs(x)<.71f&&z<.66f || distribucion.EnCamino(x,z))continue;
                if(j%4==0)
                {
                    float tam=R(.053f,.172f);
                    RocaSilvestre(x,z,tam,tam*.788f,tam*.89f,granito*R(.58f,.98f));
                    continue;
                }
                var p=Pie(x,z);
                for(int i=0;i<9;i++)
                {
                    var d=new Vector3(Mathf.Sin(i*2.4f),0,Mathf.Cos(i*2.4f));
                    var w=Vector3.Cross(d,Vector3.up)*.019f;
                    var b=p+d*R(0,.104f)-Vector3.up*.018f;
                    int k=puntos.Count;
                    Punto(b-w,musgo*.35f,0,0,3);Punto(b+w,musgo*.56f,0,0,3);
                    Punto(b+d*.108f+Vector3.up*R(.089f,.228f),Color.Lerp(pasto,corte,R(.2f,.84f)),0,1,3);
                    Tri(k,k+1,k+2);
                }
            }
        }
    }
}
