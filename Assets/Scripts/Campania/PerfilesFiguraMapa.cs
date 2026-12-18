using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;

// Secciones de tela y ciclo de paso para las figuras pequeñas del mapa.
internal static class PerfilesFiguraMapa
{
    internal static void Ovalo(Piezas p, float pie, float cima, float x0, float z0,
        float x1, float z1, int color, int lados=8)
    {
        V Vertice(float y,float x,float z,int i)
        {
            float a=2*Mathf.PI*(i+.5f)/lados;
            return new V(Mathf.Sin(a)*x,y,Mathf.Cos(a)*z);
        }
        for(int i=0;i<lados;i++){
            V a=Vertice(pie,x0,z0,i), b=Vertice(pie,x0,z0,i+1);
            V c=Vertice(cima,x1,z1,i+1), d=Vertice(cima,x1,z1,i);
            p.Quad(a,b,c,d,color);
            p.Tri(V.up*pie,b,a,color);
            p.Tri(V.up*cima,d,c,color);
        }
    }

    internal static void Abrigo(Piezas p,int tela,float pecho,float faldon)
    {
        Ovalo(p,faldon,.17f,.49f,.28f,.39f,.28f,tela-0x060504);
        Ovalo(p,.17f,.43f,.39f,.28f,.411f,.321f,tela);
        Ovalo(p,.43f,.98f,.411f,.321f,pecho,.359f,tela);
        Ovalo(p,.98f,1.16f,pecho,.359f,pecho*.91f,.294f,tela);
        Ovalo(p,1.16f,1.37f,pecho*.91f,.294f,.252f,.201f,tela-0x080706);
        Ovalo(p,1.28f,1.6f,.173f,.14f,.158f,.142f,0xb69172);
        p.Quad(new(.031f,faldon+.04f,.249f),new(.029f,.18f,.273f),
            new(.24f,.18f,.224f),new(.295f,faldon+.04f,.199f),tela-0x0d0a08);
    }

    internal static void Cabeza(Piezas p,int piel,int pelo)
    {
        Ovalo(p,-.068f,.029f,.108f,.109f,.167f,.148f,piel-0x16110d);
        Ovalo(p,.029f,.232f,.167f,.148f,.242f,.203f,piel);
        Ovalo(p,.232f,.399f,.242f,.203f,.23f,.211f,piel);
        Ovalo(p,.399f,.54f,.23f,.211f,.161f,.145f,pelo);
        p.Quad(new(-.19f,.33f,.222f),new(.19f,.33f,.222f),new(.16f,.379f,.223f),
            new(-.16f,.379f,.223f),piel-0x241d16);
        p.Tri(new(-.049f,.257f,.214f),new(0,.288f,.281f),new(.049f,.257f,.214f),piel);
    }

    internal static float Cadencia(float anterior,float velocidad,float dt,float correr)
    {
        float apoyo=Mathf.Lerp(.60f,.50f,correr);
        float mediaZancada=Mathf.Lerp(.63f,.78f,correr);
        float objetivo=Mathf.Min(velocidad*apoyo/(2*mediaZancada),Mathf.Lerp(2.05f,2.65f,correr));
        return Mathf.Lerp(anterior,objetivo,1-Mathf.Exp(-14*Mathf.Max(0,dt)));
    }

    internal static void Pierna(float fase,float marcha,float correr,float altura,float segmento,float suela,
        out float muslo, out float rodilla, out float pie, out float balanceo)
    {
        float ciclo=Mathf.Repeat(fase/(2*Mathf.PI),1f);
        float apoyo=Mathf.Lerp(.60f,.50f,correr);
        float vuelo=Mathf.InverseLerp(apoyo,1,ciclo);
        // El pie de apoyo retrocede a velocidad constante en el espacio de
        // la figura; el pie libre pasa adelante con una sola elevacion.
        float horizontal=ciclo<=apoyo
            ? Mathf.Lerp(1,-1,ciclo/apoyo)
            : Mathf.Lerp(-1,1,vuelo*vuelo*(3-2*vuelo));
        float levantar=vuelo*(1-vuelo)*4*marcha;
        balanceo=horizontal*marcha;
        float punta=(Mathf.Lerp(-5.5f,8f,Mathf.Clamp01(ciclo/apoyo))*(1-vuelo)
                     -5.5f*vuelo+levantar*(10+11*correr))*marcha;
        float z=balanceo*Mathf.Lerp(.63f,.78f,correr);
        float y=suela+levantar*levantar*(.27f+.24f*correr)
                +Mathf.Sin(Mathf.Abs(punta)*Mathf.Deg2Rad)*(punta>0?.37f:.125f);
        float vertical=altura-y;
        float alcance=Mathf.Sqrt(vertical*vertical+z*z);
        float flex=Mathf.Acos(Mathf.Clamp01(alcance/(2*segmento)))*Mathf.Rad2Deg;
        float angulo=-Mathf.Atan2(z,vertical)*Mathf.Rad2Deg;
        muslo=angulo-flex;
        rodilla=2*flex;
        pie=punta-angulo-flex;
    }
}
