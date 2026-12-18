using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class EsculturaPaso
{
    public void Arcos()
    {
        Arco(Vector3.zero,5.05f,5.3f,1.55f);
        Arco(V(8.55f,-1.23f,.7f),2.94f,3.45f,1.01f);
        for(int i=0;i<145;i++)
        {
            float x=R(-12,14),z=R(-4.5f,3.2f);
            float h=Max(0,1-Abs(x-5.25f)/4.4f)+Max(0,1-Abs(x-11.3f)/3.4f)+Max(0,1-Abs(x+6)/6);
            float y=-3.5f+h*2.9f-Abs(z)*.59f-Max(0,x-11)*1.3f;
            var p=V(x,y,z);
            Bloque(p-Y*2.5f,V(R(.85f,2.3f),R(2,3.1f),R(.9f,2)),pizarra,R(-.65f,1.1f),ladera);
            if(i%2==0) Bloque(p,V(1.24f,.36f,1.31f),nieve,.42f,ladera);
        }
    }

    void Arco(Vector3 pie,float radio,float alto,float grosor)
    {
        // Galería de sección erosionada y lajas siguiendo la curvatura del estrato.
        const int segmentos=46, lados=14;
        Vector3 Centro(float t) => pie+V(-radio*Cos(t),alto*Sin(t)-.37f*Cos(t*3),.39f*Sin(3*t));
        Vector3 Radial(float t) => V(-Cos(t),Sin(t),0);
        for(int i=0;i<=segmentos;i++)
        {
            float t=Lerp(-.65f,PI+.65f,i/(float)segmentos);
            float ancho=grosor*(1.22f-.35f*Sin(t)+.11f*Cos(t*9));
            for(int j=0;j<lados;j++)
            {
                float a=j*2*PI/lados;
                var p=Centro(t)+(Radial(t)*Cos(a)+Z*Sin(a)*1.38f)*ancho*R(.89f,1.11f);
                int k=Punto(p,pizarra,ladera);
                if(i==0) continue;
                int b=j==0 ? k+lados-1 : k-1;
                Cara(k,b,k-lados); Cara(b,b-lados,k-lados);
            }
        }
        for(int i=0;i<135;i++)
        {
            float t=R(-.43f,PI+.43f);
            float a=R(-2.92f,.44f);
            float ancho=grosor*(1.22f-.35f*Sin(t)+.11f*Cos(t*9));
            var offset=(Radial(t)*Cos(a)+Z*Sin(a)*1.38f)*ancho*R(.85f,1.04f);
            var p=Centro(t)+offset;
            var q=Centro(t+R(.105f,.49f))+offset;
            float r=R(.095f,.34f)*grosor;
            Vara(p,q,r,r*.43f,pizarra,5,ladera);
            if(i%3==0) Vara(p-.12f*Y,q+Z*.03f,r*.63f,.035f,pizarra,5,ladera);
        }
        for(int i=0;i<37;i++)
        {
            float t=R(.58f,2.63f);
            Carambano(Centro(t)-Radial(t)*grosor*.66f+Z*R(-.78f,.4f),R(.54f,1.56f),R(.039f,.091f));
        }
    }

    void Carambano(Vector3 p,float h,float r) =>
        Vara(p,p-Y*h,r,.007f,0xacc7d9,5,hielo);

    public void Cascada(System.Func<float,float,float> cota)
    {
        const int filas=13;
        var anterior=new int[filas];
        for(int i=0;i<=92;i++)
        {
            float x=(i-46)*.087f;
            float z=.14f*Sin(x*2.1f)+.083f*Sin(x*4.89f)+R(-.048f,.048f);
            float y=cota(x,z)+.14f+.06f*Sin(1.97f*x)+R(-.032f,.032f);
            var labio=V(x,y,z);
            float banda=.5f+.5f*Cos(x*4.72f);
            int tono=i%7==0 ? 0x8db0c8 : banda<.27f ? 0x486480 : 0x6c8ba2;
            // Una cornisa continua rematada en lenguas de hielo de distintas longitudes.
            int esquina=0;
            for(int j=0;j<filas;j++)
            {
                float t=Max(0,(j-4)/8f);
                float caida=j<4 ? .073f*(j-3)*(j-3) : 10*t;
                float profundidad=j<4 ? (4-j)*.55f : -.87f*(1-Exp(-t*12))-4*t;
                var p=labio+V(-t*.32f,-caida,profundidad-.34f*banda);
                // La primera fila se hunde en la nieve. Las siguientes siguen el borde real
                // hasta que el hielo se separa de la pared.
                if(j<10)
                {
                    float superficie=cota(p.x,p.z);
                    p.y=j==0 ? superficie-.16f : Max(p.y,superficie+.085f+.055f*banda);
                }
                int k=Punto(p,j<=4 ? 0x97abbf : tono,hielo);
                if(i>0 && j>0)
                {
                    Cara(k,k-1,anterior[j]);
                    Cara(k-1,esquina,anterior[j]);
                }
                esquina=anterior[j];
                anterior[j]=k;
            }
            if(i%2==0)
            {
                var p=labio-Z*(.39f*banda);
                Bloque(p,V(.31f,.186f,.69f),0xb0c1d3,0,hielo);
                Carambano(p-Z*.46f,R(.44f,1.88f),R(.051f,.107f));
                var q=p+V(R(-.08f,.11f),-R(.44f,1.15f),-R(.96f,1.5f));
                q.y=Max(q.y,cota(q.x,q.z)+.05f);
                Vara(p-Z*.18f,q,R(.114f,.192f),R(.09f,.163f),0x94adbf,6,hielo);
                Vara(q,q+V(R(-.12f,.12f),-R(1.2f,4.2f),-R(.45f,1.44f)),R(.071f,.147f),.012f,0x7391aa,5,hielo);
            }
            if(i%13==0)
            {
                var p=labio+V(0,R(-2.74f,-1.04f),-1.91f);
                Bloque(p,V(.8f,.38f,.7f),0x98b3ce,0,hielo);
                for(int j=0;j<6;j++) Carambano(p+V(R(-.53f,.53f),0,-.49f),R(1,3),.137f);
            }
            if(Abs(x)>3.59f)
            {
                var roca=labio+V(.06f,-3.19f,-.78f);
                Bloque(roca,V(.62f,R(2.16f,3.48f),1.19f),pizarra,.37f,ladera);
                Bloque(roca-Z*1.11f-Y*1.72f,V(.49f,R(1.8f,3.14f),1.2f),pizarra,-.37f,ladera);
            }
        }
    }

    public void Coloso(System.Func<float,float,float> cota)
    {
        // Sólo la bóveda del cráneo y tres costillas asoman entre los ventisqueros.
        var p=V(-2.04f,cota(-2.04f,-.16f)-.25f,-.16f);
        Bloque(p,V(.71f,.66f,.78f),0x939295);
        Bloque(p+V(-.11f,.39f,.1f),V(.63f,.208f,.51f),nieve);
        for(int lado=-1;lado<=1;lado+=2)
        {
            Bloque(p+V(.29f*lado,.34f,-.59f),V(.146f,.097f,.088f),0x464755);
            Vara(p+V(.12f*lado,.42f,-.57f),p+V(.59f*lado,.42f,-.36f),.075f,.09f,0xb7b6b3);
        }
        for(int i=0;i<3;i++)
        {
            float x=i*1.04f-.31f,radio=1.36f-.16f*i;
            float frente=cota(x-.63f*radio,-.7f*radio);
            float fondo=cota(x+.63f*radio,.7f*radio);
            Vector3 ArcoCostilla(float a) => V(x+.18f*Sin(a)+.63f*radio*Cos(a),
                Lerp(frente,fondo,.5f+.5f*Cos(a))-.41f+radio*.7f*Sin(a),radio*.7f*Cos(a));
            for(int j=0;j<14;j++)
            {
                float a=PI*j/14;
                var u=ArcoCostilla(a); var v=ArcoCostilla(a+PI/14);
                Vara(u,v,.127f-i*.018f,.116f-i*.018f,0x989595);
                if(j>2 && j<10) Vara(u+Y*.062f,v+Y*.062f,.088f,.083f,nieve);
            }
        }
    }
}
