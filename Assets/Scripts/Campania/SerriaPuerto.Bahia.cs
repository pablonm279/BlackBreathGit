using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    const float ZFaro=20.05f, XFaro=16.48f;
    static float DistanciaFaro(float x,float z)
    {
        float dx=x-XFaro,dz=z-ZFaro;
        return dx*dx+dz*dz;
    }

    void FaroDelCabo()=>Distrito(6,"Almenara del cabo",ConstruirFaro);
    void ConstruirFaro(int n)
    {
        var pie=Piso(XFaro,ZFaro);
        // Compensar la convergencia de las verticales en el extremo derecho del encuadre fijo.
        V eje=U-D*.161f;
        float alza=.46f*n;
        var cesta=pie+eje*(4.12f+alza);
        hitos[6]=cesta+U*.42f;
        Mancha(pie-D*.32f,2.92f,1.89f,.82f);
        const int lados=16;
        V Radial(int i)=>Quaternion.Euler(0,i*(360f/lados),0)*F;
        void Sillar(float y,float h,float r,float fin,float tono)
        {
            for(int i=0;i<lados;i++){
                V a=Radial(i),b=Radial(i+1),p=pie+eje*y,q=p+eje*h;
                lotes[Muro].Cara(p+a*r,p+b*r,q+b*fin,q+a*fin,Gris(tono),r*.43f,h*1.8f);
                if(r>=fin)lotes[Muro].Cara(q+a*fin,q+b*fin,q,q,Gris(tono));
            }
        }
        // Plinto enterrado, cuerpo de sillería ahusado y galería sobre ménsulas.
        Sillar(-.61f,.76f,.87f,.76f,.71f);
        Sillar(.15f,.12f,.76f,.72f,1.14f);
        Sillar(.27f,.43f,.62f,.52f,.88f);
        Sillar(.70f,2.72f+alza,.52f,.306f,1.18f+n*.085f);
        Sillar(.68f,.09f,.57f,.55f,.69f);
        Sillar(2.32f+alza*.56f,.085f,.435f,.42f,.77f);
        Sillar(3.37f+alza,.21f,.325f,.53f,.78f);
        Sillar(3.58f+alza,.114f,.575f,.575f,1.22f);
        for(int j=0;j<lados;j++){
            V a=Radial(j),b=Radial(j+1),p=pie+eje*(3.69f+alza)+a*.526f;
            Tramo(lotes[0],p,p+U*.25f,.023f,.017f,carbon,5);
            Tramo(lotes[0],p+U*.24f,p+U*.24f+(b-a)*.526f,.022f,.022f,laton,5);
            if(j%2==0)Tramo(lotes[Muro],pie+eje*(3.15f+alza)+a*.29f,p-U*.11f,.048f,.074f,Gris(.84f),5);
        }
        Caja(pie-F*.544f+eje*.26f,.245f,.49f,.069f,carbon);
        Caja(pie-F*.559f+eje*.75f,.31f,.059f,.14f,Gris(1.1f),Muro);
        for(int j=0;j<3;j++){
            float y=1.18f+j*(.77f+alza*.39f);
            var p=pie+eje*y-F*(.54f-.061f*j)-D*.078f;
            Caja(p,.123f,.314f,.068f,carbon);
            Caja(p-U*.036f,.183f,.041f,.142f,Gris(1.16f),Muro);
            if(j<n){Caja(p-F*.043f+U*.025f,.081f,.248f,.024f,oro,Emision);Luz(p+U*.15f-F*.053f,.38f);}
        }
        Tramo(lotes[0],cesta-U*.45f,cesta-U*.21f,.244f,.19f,carbon,12);
        Tramo(lotes[0],cesta-U*.21f,cesta,.19f,.353f,laton,12);
        Tramo(lotes[0],cesta-U*.075f,cesta+U*.045f,.362f,.363f,carbon,12);
        if(n>0){
            // Galería de cobre y bandas de sillería en el tercio inferior.
            Sillar(1.01f,.17f,.59f,.54f,.91f);
            Aro(pie+eje*1.18f,.55f,.035f,laton);
            Aro(cesta-eje*.49f,.57f,.048f,laton);
            Aro(cesta-eje*.78f,.39f,.059f,patina);
            for(int i=0;i<4;i++){
                V p=cesta-eje*.25f+Radial(i*4+1)*.517f;
                Cuerpo(lotes[Emision],p,V.one*.054f,oro,i,6,4,0);
            }
            for(int l=-1;l<=1;l+=2){
                var a=pie+eje*1.17f+D*.58f*l;
                Tramo(lotes[Muro],a-eje*1.04f,a,.18f,.086f,Gris(1.12f),6);
            }
        }
        if(n>=2){
            var balcon=pie+eje*(2.34f+alza*.56f);
            Sillar(2.13f+alza*.56f,.23f,.433f,.665f,1.14f);
            Aro(balcon,.674f,.053f,patina);
            Aro(balcon+eje*.22f,.649f,.028f,laton);
            for(int j=0;j<12;j++){
                V p=balcon+Radial(j*4/3)*.64f;
                Tramo(lotes[0],p,p+eje*.24f,.023f,.023f,carbon);
            }
            for(int l=-1;l<=1;l+=2)
                Estandarte(lotes[0],balcon+D*(l*.37f)-F*.54f,true,1.08f);
        }
        if(n==3){
            // Corona abierta: el hueco central queda libre para el fuego del bosque.
            for(int j=0;j<8;j++){
                var d=Radial(2*j);
                V a=cesta-eje*.43f+d*.52f,b=cesta+eje*.18f+d*.67f;
                Tramo(lotes[0],a,b,.092f,.022f,laton);
                Cuerpo(lotes[Emision],b,V.one*.047f,oro,j,6,4,0);
                Tramo(lotes[0],pie+eje*.76f+d*.531f,pie+eje*2.75f+d*.436f,.044f,.031f,laton);
            }
            Aro(cesta-eje*.12f,.57f,.034f,laton);
            Aro(pie+eje*1.02f,.584f,.064f,patina);
        }
        EncenderAlmenara(cesta,n);
        Luz(cesta+U*.29f,1.57f+.19f*n);
        Resplandor(cesta+U*.26f-F*.38f,D*.93f,U*.84f,.45f);
    }

    // Dos grupos de haces oblicuos. Los pies se abren hacia la tierra.
    void PrepararBrisa()
    {
        void Haz(V pie,V alto,float ancho,float luz,float fase)
        {
            V baseHaz=D*ancho,cima=baseHaz*.42f;
            lotes[Rayos].Cara(pie-baseHaz,pie+baseHaz,alto+cima,alto-cima,new Color(1,.68f,.37f,luz),1,1,fase,0);
        }
        V loma=new V(-10.9f,-.29f,-2.7f),claro=new V(1.26f,9.1f,1.57f);
        Haz(loma,claro,3.75f,.074f,0);
        Haz(loma+1.45f*D,claro+.92f*D,1.12f,.042f,1);
        Haz(loma-2.79f*D,claro-2.07f*D,1.55f,.027f,2);
        V playa=new V(.41f,-.56f,-5.26f),ocaso=new V(13.83f,9.37f,1.6f);
        Haz(playa,ocaso,4.51f,.066f,3);
        Haz(playa+2.49f*D,ocaso+1.55f*D,1.39f,.043f,4);
        Haz(playa-1.63f*D,ocaso-.86f*D,.75f,.033f,5);

        // El follaje en vuelo se actualiza en una sola malla, sin crear objetos por hoja.
        var g=new Grupo();
        for(int i=0;i<NumHojas;i++){
            Color c=Tono((i%5) switch {0=>0xe09847,1=>0xb45728,2=>0xd4b56d,3=>0xaba155,_=>0xba723a});
            g.Cara(V.zero,D,D+U,U,c);
            g.Cara(V.zero,D,D+U,U,c*Gris(.58f));
        }
        hojarasca=g.Crear();
        hojarasca.MarkDynamic();
        puntas=hojarasca.vertices;
        hojarasca.bounds=new Bounds(new V(-2,2,-3),new V(43,10,15));
        Montar("Hojas hacia la bahía",hojarasca,0,false);
    }
    const int NumHojas=23;
    Mesh hojarasca;
    V[] puntas;

    static float Brisa(float t)=>.68f+.21f*Sin(.93f*t)+.11f*Sin(2.37f*t+.6f);

    void AnimarBrisa(float t)
    {
        materiales[Rayos].SetFloat("_Reloj",t);
        float viento=Brisa(t);
        // Integral de la ráfaga para mantener el avance continuo hacia mar abierto.
        float deriva=t-.332f*Cos(.93f*t)-.068f*Cos(2.37f*t+.6f);
        for(int i=0;i<NumHojas;i++){
            int tanda=i/4;
            float fase=i*8.174f;
            float f=Repeat(deriva/(8.7f+.62f*tanda)+.382f*tanda+.038f*(i%4)+.009f*Sin(fase+t),1);
            bool costa=tanda%3==2;
            float x=(costa?-4.3f:-18.1f)+(costa?18.51f:26.47f)*f;
            float z=-3.7f+1.45f*Sin(tanda*7.81f)+1.13f*Sin(fase+2.56f*f)+.45f*Sin(10*f+tanda);
            float y=.94f+1.27f*(1-f)+.37f*Sin(fase+1.66f*t)+.61f*viento*Sin(14*f+tanda);
            float escala=(.093f+.031f*Sin(fase))*SmoothStep(0,1,Clamp01(Min(f,1-f)*8));
            V centro=new V(x,y,z);
            var giro=Quaternion.Euler(70*Sin(t*3.6f+fase),fase*38+t*135,24+53*Sin(t*2.2f+fase));
            V a=giro*D*escala,b=giro*U*escala*.46f,c=giro*F*escala*.26f;
            int k=i*8;
            puntas[k]=puntas[k+4]=centro-a;
            puntas[k+1]=centro-b-a*.23f;
            puntas[k+2]=puntas[k+6]=centro+a;
            puntas[k+3]=puntas[k+5]=centro+c;
            puntas[k+7]=centro+b-a*.23f;
        }
        hojarasca.SetVertices(puntas,0,puntas.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }
}

