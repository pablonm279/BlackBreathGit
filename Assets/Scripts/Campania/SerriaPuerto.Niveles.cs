using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    static readonly Color patina=Tono(0x377469);

    void Aro(V p,float r,float grosor,Color c)
    {
        V Punto(int i)=>p+Quaternion.Euler(0,i*15,0)*D*r;
        for(int i=0;i<24;i++)Tramo(lotes[0],Punto(i),Punto(i+1),grosor,grosor,c,5);
    }

    void Pendon(V p,float escala)
    {
        Tramo(lotes[0],p,p+U*(1.09f*escala),.036f,.023f,madera);
        Estandarte(lotes[0],p+U*(.9f*escala),false,escala);
        Cuerpo(lotes[0],p+U*(1.11f*escala),V.one*.055f,laton,0,6,4,0);
    }

    void Palacio(int n)
    {
        float h=2.14f+.26f*n;
        Casa(X,6.7f,3.79f,1.81f,h,0,true);
        for(int l=-1;l<=1;l+=2){
            V p=Piso(X+l*1.57f,6.42f);
            float alto=3.19f+.31f*n;
            Torre(p,.49f,alto);
            if(n>=1){
                Estandarte(lotes[0],p+U*(alto-.48f)-F*.51f,true,1.24f);
                Aro(p+U*alto,.563f,.04f,laton);
            }
            if(n>=2){
                Pendon(p+U*(alto+.9f),.82f);
                Aro(p+U*(alto-1.82f),.53f,.063f,Gris(.61f));
            }
        }
        var basePortico=Piso(X,5.36f);
        for(int j=0;j<5;j++)
            Caja(basePortico+F*(j*.095f-.49f)-U*.17f,2.4f-j*.086f,.19f+.055f*j,.2f,Gris(.85f),Muro);
        // Galería abierta. Cada arco arranca en los capiteles de dos columnas.
        for(int j=-2;j<=2;j++){
            V pie=basePortico+D*(j*.515f);
            Caja(pie,.192f,.32f,.23f,Gris(.94f),Muro);
            Tramo(lotes[Muro],pie+U*.32f,pie+U*1.182f,.066f,.05f,Gris(1.23f),10);
            Tramo(lotes[Muro],pie+U*1.14f,pie+U*1.22f,.053f,.102f,Gris(1.36f),8);
            Caja(pie+U*1.218f,.191f,.035f,.212f,laton);
            if(j==2)continue;
            V arranque=pie+U*1.25f+D*.2575f-F*.081f;
            V Arco(int i)=>arranque+.204f*(D*Cos(i*PI/10)+U*Sin(i*PI/10));
            for(int k=0;k<10;k++){
                V a=Arco(k),b=Arco(k+1),f=F*.162f;
                V c=b+U*(arranque.y+.24f-b.y),d=a+U*(arranque.y+.24f-a.y);
                lotes[Muro].Cara(a,b,c,d,Gris(1.12f));
                lotes[Muro].Cara(a,b,b+f,a+f,Gris(.46f));
                Tramo(lotes[0],a,b,.014f,.014f,laton,4);
            }
        }
        Caja(basePortico+U*1.48f+F*.16f,2.32f,.099f,.63f,Gris(1.09f),Muro);
        V cornisa=basePortico+U*1.58f-F*.165f;
        Caja(cornisa+F*.32f,2.39f,.036f,.665f,laton);
        V vertice=cornisa+U*.293f, ala=D*1.11f;
        lotes[0].Cara(cornisa+ala,cornisa-ala,vertice,vertice,patina);
        for(int lado=-1;lado<=1;lado+=2){
            V borde=cornisa+ala*lado;
            lotes[Teja].Cara(borde,vertice,vertice+F*.63f,borde+F*.63f,Gris(.63f));
            Tramo(lotes[0],borde,vertice,.031f,.031f,laton);
        }
        Cuerpo(lotes[0],cornisa+U*.137f-F*.016f,new V(.103f,.103f,.037f),laton,0,12,6,0);
        V centro=Piso(X,6.7f)+U*h;
        if(n>=1){
            for(int i=-2;i<=2;i++){
                V p=centro+D*i*.399f-F*.93f;
                Caja(p-U*.49f,.145f,.35f,.067f,carbon);
                Caja(p-U*.45f-F*.05f,.083f,.24f,.036f,oro,Emision);
                Caja(p-U*.09f,.22f,.061f,.13f,laton);
            }
            Caja(centro-F*.97f,2.31f,.075f,.105f,laton);
        }
        if(n>=2){
            var p=centro+U*.53f;
            Caja(p,1.78f,.69f,1.02f,Gris(1.07f),Muro);
            for(int j=-2;j<=2;j++){
                V a=p+D*(j*.323f)-F*.54f;
                Caja(a+U*.16f,.149f,.405f,.076f,carbon);
                Caja(a+U*.19f-F*.046f,.078f,.302f,.023f,oro,Emision);
            }
            Caja(p+U*.67f,1.97f,.128f,1.18f,patina);
            Caja(p+U*.81f,1.99f,.07f,1.19f,laton);
            for(int i=-3;i<=3;i++)Caja(p+D*i*.267f+U*.88f-F*.53f,.143f,.155f,.161f,Gris(.97f),Muro);
            if(n==3){
                var cima=p+U*.876f;
                for(int i=0;i<8;i++){
                    V d=Quaternion.Euler(0,22.5f+i*45,0)*D;
                    Tramo(lotes[Muro],cima+d*.532f,cima+d*.532f+U*.58f,.066f,.05f,Gris(1.25f),7);
                    Tramo(lotes[0],cima+d*.768f+U*.56f,cima+U*1.27f,.03f,.018f,laton);
                }
                Aro(cima+U*.55f,.745f,.056f,laton);
                Tramo(lotes[0],cima+U*.54f,cima+U*1.27f,.76f,.027f,patina,8);
                Pendon(cima+U*1.24f,1.03f);
            }
        }
        hitos[1]=Piso(X,6.4f)+U*(3.55f+.32f*n+(n==3?1.04f:0));
    }

    void Cuartel(int n)
    {
        float h=1.76f+.235f*n;
        Casa(X-3.18f,4.1f,2.32f,1.42f,h,3,true);
        var centro=Piso(X-3.18f,4.1f);
        if(n>0){
            V frente=centro-F*.83f+U*(h-.11f);
            Caja(frente,2.17f,.23f,.32f,Gris(1.12f),Muro);
            for(int i=-3;i<=3;i++)
                Caja(frente+U*.22f+D*(i*.253f),.136f,.226f,.228f,Gris(.91f),Muro);
            Estandarte(lotes[0],frente-F*.21f,true,1.17f);
        }
        for(int l=-1;l<=1;l+=2){
            V p=Piso(X-3.18f+l*.91f,3.5f);
            float altura=1.84f+.39f*n;
            Torre(p,.26f+.043f*n,altura,false);
            Caja(p-F*(.27f+.043f*n)+U*.6f,.21f,1,.045f,lacre);
            if(n>=1){
                Aro(p+U*(altura-.24f),.34f+.042f*n,.045f,carbon);
                if(n<3)Pendon(p+U*altura,.71f);
            }
            if(n>=2){
                Caja(p+U*(altura-.48f),.89f,.491f,.88f,Gris(.85f),Muro);
                for(int i=-1;i<=1;i++){
                    Caja(p+D*i*.32f+U*altura-F*.37f,.186f,.255f,.18f,Gris(1.05f),Muro);
                    Caja(p+D*i*.245f+U*(altura-.39f)-F*.45f,.073f,.23f,.042f,carbon);
                }
                Caja(p+U*(altura-.55f),.96f,.09f,.96f,carbon);
                Estandarte(lotes[0],p+U*(altura-.54f)-F*.4f,true,.98f);
            }
        }
        if(n==3){
            V p=centro+U*(h+.38f);
            Caja(p,1.22f,.99f,1.1f,Gris(.9f),Muro);
            Caja(p+U*.9f,1.38f,.17f,1.32f,carbon);
            for(int i=-2;i<=2;i++){
                Caja(p+U*1.08f+D*i*.273f-F*.55f,.14f,.27f,.19f,Gris(1.08f),Muro);
                Caja(p+U*.39f+D*i*.205f-F*.56f,.081f,.36f,.04f,oro,Emision);
            }
            Pendon(p+U*1.09f,1.04f);
        }
        hitos[2]=centro+U*(2.4f+.39f*n+(n==3?1.05f:0));
    }

    void Templo(int n)
    {
        var p=Piso(X+3.1f,4.02f);
        float h=2.17f+.324f*n,r=.93f+.058f*n;
        Torre(p,r,h,true,true);
        Casa(X+3.1f,3.2f,1.48f,.82f,1.27f,0,true);
        if(n>0){
            Aro(p+U*h,r*1.22f,.052f,laton);
            Aro(p+U*(h-.67f),r*1.055f,.056f,patina);
            for(int j=0;j<14;j++){
                var d=Quaternion.Euler(0,(j+.5f)*360f/14,0);
                var a=p+d*F*r+U*(h-.59f);
                Caja(a,.144f,.386f,.079f,carbon,0,d.eulerAngles.y);
                Caja(a+d*F*.052f+U*.034f,.082f,.306f,.034f,oro,Emision,d.eulerAngles.y);
            }
        }
        if(n>=2)for(int l=-1;l<=1;l+=2){
            V a=p+D*(1.13f*l)-F*.32f;
            float altura=h-.47f;
            Torre(a,.289f,altura,false);
            Tramo(lotes[0],a+U*altura,a+U*(altura+.71f),.381f,.038f,patina,12);
            Aro(a+U*altura,.385f,.038f,laton);
            Cuerpo(lotes[Emision],a+U*(altura+.73f),V.one*.083f,oro,l);
        }
        if(n==3){
            var polo=p+U*(h+r*1.22f+.34f);
            V Orbita(float a)=>polo+D*(.669f*Cos(a))+U*(.669f*Sin(a))+.19f*F*Sin(a);
            for(int i=0;i<32;i++){
                var a=Orbita(i*PI/16);
                Tramo(lotes[0],a,Orbita((i+1)*PI/16),.033f,.033f,laton);
                if(i%4==2)Cuerpo(lotes[Emision],a,V.one*.055f,oro,i,6,4,0);
            }
            for(int i=0;i<12;i++){
                V d=Quaternion.Euler(0,i*30,0)*D;
                var a=p+U*h+d*r*1.17f;
                Tramo(lotes[0],a,a+U*.48f,.086f,.008f,laton,6);
            }
        }
        hitos[3]=p+U*(h+r*1.22f+.11f+(n==3?.46f:0));
    }

    void Barricadas(int n)
    {
        for(int l=-1;l<=1;l+=2){
            V a=Piso(X+(l<0?-2.53f:2.4f),l<0?-.67f:-.6f);
            Empalizada(lotes[0],a);
            for(int j=1;j<=n;j++){
                float x=a.x+l*1.32f*j;
                var pie=Piso(x,a.z+j*.17f+(j==3?.42f:0));
                Empalizada(lotes[0],pie);
                if(n>=2){
                    V b=pie-l*D*.61f-F*.32f;
                    Caja(b-U*.09f,.18f,.856f,.176f,Gris(.74f),Muro);
                    Caja(b+U*.76f,.238f,.083f,.232f,laton);
                    Caja(pie-F*.29f,1.33f,.19f,.31f,Gris(.89f),Muro);
                }
                if(n==3&&j==2){
                    V garita=pie+F*.13f;
                    Caja(garita-U*.14f,.72f,1.13f,.69f,Gris(.87f),Muro);
                    Caja(garita+U*.97f,.82f,.092f,.78f,madera);
                    for(int k=-1;k<=1;k++)for(int lado=-1;lado<=1;lado+=2){
                        V remate=garita+U*1.06f+D*k*.287f+F*lado*.301f;
                        Caja(remate,.144f,.16f,.128f,Gris(1.04f),Muro);
                        Caja(remate+U*.16f,.166f,.029f,.15f,Gris(1.22f),Muro);
                    }
                    Pendon(garita+U*1.09f,.79f);
                    FarolMuralla(garita-F*.432f+U*.74f,.51f);
                }
            }
        }
        hitos[5]=Piso(X-2.65f,-.57f)+U*.66f;
    }

    void Molino(V p,int n)
    {
        float h=1.94f+.279f*n, radio=.53f+.034f*n;
        Torre(p,radio,h);
        var centro=p+U*(h-.47f);
        Casa(p.x+1.05f,p.z,1.38f,1.09f,.8f+.12f*n,5);
        Caja(p-F*(radio+.01f),.26f,.58f,.085f,carbon);
        Tramo(lotes[0],centro,centro-F*1.04f,.092f,.074f,madera);
        molino.localPosition=centro-F*1.04f;
        molino.localScale=V.one*(1+.114f*n);
        hitos[4]=centro+U*(1.31f+.16f*n);
        for(int i=0;i<3;i++)huertos[i].gameObject.SetActive(i<n);
        if(n>0){
            Aro(p+U*(h-.82f),radio+.085f,.074f,madera);
            Aro(p+U*h,radio+.068f,.048f,laton);
            for(int i=0;i<10;i++){
                var d=Quaternion.Euler(0,i*36,0)*D;
                Tramo(lotes[0],p+d*radio+U*(h-.82f),p+d*radio+U*h,.032f,.032f,madera);
            }
            Pendon(p+U*(h+radio*1.87f),.84f);
        }
        if(n>=2){
            var silo=Piso(p.x+1.97f,p.z+.49f);
            Torre(silo,.426f,1.55f+.16f*n);
            Aro(silo+U*1.12f,.45f,.055f,laton);
            for(int j=0;j<7;j++){
                V baseP=Piso(p.x-2.14f+j*.273f,-.56f);
                for(int i=0;i<6;i++){
                    V tallo=baseP-F*i*.137f-D*i*.085f;
                    tallo.y=Cota(tallo.x,tallo.z);
                    V espiga=tallo+U*(.26f+.07f*Sin(i+j))+D*.061f;
                    Tramo(lotes[0],tallo,espiga,.039f,.014f,Tono(0x8a6635),4);
                    Cuerpo(lotes[0],espiga,new V(.061f,.102f,.056f),Tono(0xc49c50),i+j,5,3,.15f);
                }
            }
        }
        if(n==3){
            var granero=Piso(p.x+2.92f,p.z+.36f);
            Casa(granero.x,granero.z,1.13f,.96f,1.24f,0);
            Caja(granero-F*.511f,.47f,.8f,.036f,madera);
            for(int j=0;j<3;j++){
                var a=granero+D*(.33f*j-.48f)-F*.77f;
                Cuerpo(lotes[0],a+U*.179f,new V(.225f,.245f,.184f),Tono(0xcd9f58),j);
            }
            Aro(p+U*(h-.88f),radio+.24f,.068f,madera);
            Aro(p+U*(h-.6f),radio+.24f,.027f,laton);
            for(int j=0;j<14;j++){
                V d=Quaternion.Euler(0,j*360f/14,0)*D;
                var a=p+d*(radio+.24f)+U*(h-.88f);
                Tramo(lotes[0],a,a+U*.29f,.023f,.023f,madera);
            }
        }
    }

    void RenovarFlota(int n)
    {
        for(int i=0;i<refuerzosFlota.Length;i++){
            refuerzosFlota[i].gameObject.SetActive(i<n);
            estelas[3+i].gameObject.SetActive(i<n);
        }
        var insignia=naves[0].pieza;
        Renovar(insignia,ConstruirCasco(true,n));
        float escala=3.63f+.146f*n;
        insignia.localScale=estelas[0].localScale=V.one*escala;
        hitos[0]=naves[0].origen+U*(.834f*escala);
    }
}

