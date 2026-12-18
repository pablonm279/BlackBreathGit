using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    static readonly Color laton=Tono(0xbe9351), lona=Tono(0xd2bd91)*new Color(1,1,1,.8f), lacre=Tono(0x862f23);

    // Fustes, mástiles, aparejos y costillas de la cúpula.
    static void Tramo(Grupo g,V a,V b,float pie,float punta,Color color,int lados=6)
    {
        V eje=(b-a).normalized;
        V x=V.Cross(eje,Abs(eje.y)>.85f?D:U).normalized;
        V z=V.Cross(eje,x);
        V anterior=x;
        for(int i=1;i<=lados;i++){
            float t=i*2*PI/lados;
            V v=x*Cos(t)+z*Sin(t);
            g.Cara(a+anterior*pie,a+v*pie,b+v*punta,b+anterior*punta,color);
            anterior=v;
        }
    }

    static void Cuerpo(Grupo g,V p,V escala,Color c,int semilla,int lados=8,int capas=5,float irregular=.13f)
    {
        V Punto(int anillo,int k)
        {
            float ang=(k%lados+anillo*.34f)*PI*2/lados;
            float lat=(anillo/(float)capas-.5f)*PI;
            float r=Cos(lat)*(1+irregular*Sin(k%lados*16.4f+semilla+anillo*21));
            return p+V.Scale(escala,new V(r*Sin(ang),Sin(lat),r*Cos(ang)));
        }
        for(int j=0;j<capas;j++)for(int i=0;i<lados;i++){
            Color tono=c*Gris(.79f+.32f*j/capas+irregular*.52f*Cos(i*13.5f+j+semilla));
            g.Cara(Punto(j,i),Punto(j,i+1),Punto(j+1,i+1),Punto(j+1,i),tono);
        }
    }

    void Remate(V p,float r)
    {
        var g=lotes[0];
        for(int j=0;j<12;j++){
            V eje=Quaternion.Euler(0,j*30,0)*F;
            V Borde(float f)=>p+r*1.235f*(U*Sin(f)+eje*Cos(f));
            for(int i=0;i<9;i++)Tramo(g,Borde(i*PI/18),Borde((i+1)*PI/18),.021f,.017f,laton,5);
        }
        // Un astro de ámbar suspendido entre dos anillos oblicuos.
        V centro=p+U*(r*1.22f+.34f);
        Cuerpo(lotes[Emision],centro,V.one*.094f,oro,0,10,6,0);
        for(int j=-1;j<=1;j+=2){
            var inclinar=Quaternion.Euler(18,-17,j*39);
            V Orbita(float a)=>centro+inclinar*(D*(Cos(a)*.235f)+U*(Sin(a)*.43f));
            for(int i=0;i<24;i++)Tramo(g,Orbita(i*PI/12),Orbita((i+1)*PI/12),.027f,.027f,laton,5);
        }
    }

    void Arbol(V p,float h,int especie,Grupo g,bool lejano=false)
    {
        int semilla=azar.Next(900);
        float ang=R(0,360);
        V copa=p+U*h*.62f+Quaternion.Euler(0,ang,0)*D*(h*.085f);
        Color hoja=Tono(especie switch{0=>0x525435,1=>0x324336,2=>0x6b3d28,3=>0x48513f,_=>0x625134});
        hoja.a=.5f;
        Tramo(g,p-U*.13f,copa,h*.044f,h*.021f,madera,7);
        if(!lejano&&h>.9f){
            for(int j=0;j<4;j++){
                V raiz=Quaternion.Euler(0,ang+j*88,0)*D;
                Tramo(g,p+U*h*.17f,p+raiz*h*.124f-U*.035f,h*.032f,.007f,madera,5);
            }
        }
        if(especie==1){
            for(int j=0;j<(lejano?1:3);j++){
                float ancho=h*(.151f-.031f*j);
                Cuerpo(g,copa+U*h*(.13f*j-.07f),new V(ancho,h*(.43f-.09f*j),ancho),
                    hoja,semilla+j,7,5,.18f);
            }
        }else{
            int n=lejano?3:especie==3?9:8;
            for(int j=0;j<n;j++){
                V eje=Quaternion.Euler(0,ang+j*137.51f,0)*D;
                V baseRama=V.Lerp(p,copa,R(.41f,.8f));
                V rama=copa+eje*R(.09f,.30f)*h+U*R(-.07f,.2f)*h;
                if(especie==3)rama+=eje*.14f*h;
                if(especie==2)rama+=U*h*(.17f*Sin(j*2.1f))-.045f*h*eje;
                Tramo(g,baseRama,rama,h*.028f,h*.012f,madera,4);
                var radio=new V(.255f,especie==3?.17f:.252f,.245f)*h*R(.77f,1.18f);
                Cuerpo(g,rama,radio,hoja*Gris(R(.72f,1.22f)),semilla+j,lejano?6:8,lejano?3:5,.32f);
                if(!lejano&&h>.83f){
                    V ramita=rama+.138f*h*eje+U*R(-.042f,.11f)*h;
                    Tramo(g,rama,ramita,h*.016f,h*.006f,madera,4);
                    Cuerpo(g,ramita,radio*.69f,hoja*Gris(1.09f),semilla-j,7,4,.32f);
                    Cuerpo(g,ramita+U*h*.09f+eje*h*.083f,radio*.44f,hoja*Gris(1.23f),semilla-j*4,6,4,.38f);
                    for(int k=0;k<3;k++){
                        V brote=ramita+Quaternion.Euler(0,k*120,0)*eje*(h*.148f)+U*h*.064f*Sin(k*3.8f+j);
                        Cuerpo(g,brote,radio*.374f,hoja*Gris(1.14f+.26f*Cos(j+k)),semilla+j+k,5,3,.31f);
                    }
                }
            }
        }
        if(g==lotes[0])Mancha(p-D*h*.13f,h*1.63f,h*.86f,.81f);
    }

    void Empalizada(Grupo g,V p)
    {
        for(int i=-5;i<=5;i++){
            V a=p+D*(i*.113f)+F*(.06f*Cos(i));
            V b=a+U*(.49f+.058f*Sin(35*i))-F*.23f;
            Tramo(g,a-U*.1f,b,.064f,.057f,madera);
            Tramo(g,b,b+U*.14f-F*.04f,.058f,.001f,Tono(0xb99963));
        }
        for(int i=0;i<2;i++){
            V c=p+U*(.12f+i*.21f)-F*(.12f+i*.11f);
            Tramo(g,c-D*.68f,c+D*.68f,.042f,.042f,Tono(0x92704b));
        }
    }

    void Granja()
    {
        V p=Piso(-12.55f,.32f);
        var g=new Grupo();
        for(int i=0;i<4;i++){
            var a=Quaternion.Euler(0,0,36+i*90);
            V eje=a*U,ancho=a*D;
            Tramo(g,V.zero,eje*1.34f,.047f,.026f,madera);
            for(int j=0;j<6;j++){
                V b=eje*(.34f+j*.167f);
                Tramo(g,b-ancho*.068f,b+ancho*.287f,.015f,.014f,madera,4);
                g.Cara(b,b+ancho*.263f-F*.052f,b+ancho*.263f-F*.052f+eje*.145f,b+eje*.145f,lona);
            }
        }
        Cuerpo(g,V.zero,V.one*.123f,laton,0);
        molino=Registrar(Montar("Aspas",g.Crear(),0,false),4,0);
        Distrito(4,"Molino y granja",n=>Molino(p,n));
        for(int j=0;j<12;j++){
            V ini=Piso(-14.74f+j*.245f,-.37f);
            for(int i=1;i<=12;i++){
                V fin=Piso(ini.x-.084f,ini.z-.125f);
                Tramo(lotes[0],ini,fin,.058f,.056f,Tono(0x54422d),4);
                ini=fin;
            }
        }
    }

    readonly System.Collections.Generic.List<Transform> estelas=new();
    Grupo ConstruirCasco(bool grande,int grado)
    {
        var g=new Grupo();
        int n=20;
        V Borda(int i,float lado,float fondo=0){
            float f=2f*i/n-1;
            float ancho=.164f*Pow(Max(0,1-f*f),.61f)*(1-.18f*f);
            return new V(f*(.5f-fondo*.049f),.12f+.071f*f*f+.035f*Max(0,-f)-fondo*.23f,lado*ancho*(1-.66f*fondo*fondo));
        }
        Color casco=Tono(0x78503a);
        for(int i=0;i<n;i++){
            V a=Borda(i,-1),b=Borda(i+1,-1),c=Borda(i+1,1),d=Borda(i,1);
            g.Cara(a,d,c,b,Tono(0xa2855a));
            for(int l=-1;l<=1;l+=2){
                for(int j=0;j<4;j++)g.Cara(Borda(i,l,j*.25f),Borda(i+1,l,j*.25f),
                    Borda(i+1,l,(j+1)*.25f),Borda(i,l,(j+1)*.25f),casco*Gris(1-j*.136f));
                Tramo(g,Borda(i,l),Borda(i+1,l),.009f,.009f,laton,4);
                Tramo(g,Borda(i,l,.21f),Borda(i+1,l,.21f),.012f,.012f,carbon,5);
                Tramo(g,Borda(i,l,.33f),Borda(i+1,l,.33f),.005f,.005f,laton,4);
                if(i%2==0&&i>=2&&i<=16)
                    Cuerpo(g,Borda(i,l,.13f),new V(.019f,.014f,.011f),carbon,i,5,3,0);
                if(i%2==0)Tramo(g,Borda(i,l),Borda(i,l)+U*.039f,.006f,.006f,madera,4);
                Tramo(g,Borda(i,l)+U*.039f,Borda(i+1,l)+U*.039f,.005f,.005f,madera,4);
            }
        }
        // Castillo de popa, galería, bauprés y costuras de las velas.
        V popa=-D*.314f+U*.158f;
        V u=D*.114f,v=F*.107f,y=U*(grande?.112f:.074f);
        for(int l=-1;l<=1;l+=2){
            V a=popa+v*l;
            g.Cara(a-u,a+u,a+u+y,a-u+y,casco);
            for(int i=-2;i<=2;i++){
                V b=a+D*(i*.039f)+F*l*.004f;
                g.Cara(b-D*.013f+y*.26f,b+D*.013f+y*.26f,b+D*.013f+y*.73f,b-D*.013f+y*.73f,
                    i%2==0?Tono(0xf2a754):carbon);
            }
            Tramo(g,a-u+y,a+u+y,.009f,.009f,laton,4);
            V extremo=popa+u*l;
            g.Cara(extremo-v,extremo+v,extremo+v+y,extremo-v+y,madera);
        }
        g.Cara(popa-u-v+y,popa+u-v+y,popa+u+v+y,popa-u+v+y,Tono(0x63362a));
        V proa=D*.635f+U*.279f;
        Tramo(g,D*.369f+U*.14f,proa,.018f,.006f,madera);
        int mastiles=grande?2:1;
        Color ribete=Tono(0x6b392a), insignia=Tono(0xc5a566), verde=Tono(0x435952), costura=Tono(0x94754d);
        for(int i=0;i<mastiles;i++){
            V m=D*(grande?i*.34f-.18f:0);
            float h=grande?(i==0?.87f:.695f):.748f;
            Tramo(g,m+U*.05f,m+U*h,.019f,.007f,madera,8);
            Tramo(g,m+U*(h-.11f),m+U*(h-.08f),.018f,.044f,carbon,9);
            Tramo(g,m+U*(h-.08f),m+U*(h-.069f),.045f,.045f,laton,9);
            V verga=m+U*(h-.137f);
            for(int j=-1;j<=1;j+=2){
                V pie=m+F*.123f*j+U*.127f;
                Tramo(g,verga,pie-D*.09f,.0035f,.0035f,madera,4);
                Tramo(g,verga,pie+D*.075f,.0035f,.0035f,madera,4);
                for(int k=1;k<=7;k++)
                    Tramo(g,V.Lerp(pie-D*.09f,verga,k*.09f),V.Lerp(pie+D*.075f,verga,k*.09f),.002f,.002f,carbon,3);
            }
            if(i==0)Tramo(g,verga,-D*.49f+U*.239f,.0038f,.0038f,carbon,4);
            if(i==mastiles-1){
                Tramo(g,verga,proa,.004f,.004f,carbon,4);
                V punto=V.Lerp(verga,proa,.54f)-F*.042f;
                V esquina=proa-D*(grande?.245f:.316f)-U*.046f-F*.04f;
                g.Cara(V.Lerp(verga,proa,.13f),punto,esquina,esquina,lona*Gris(.79f));
                g.Cara(punto,V.Lerp(verga,proa,.94f),esquina,esquina,lona*Gris(.71f));
            }
            V dir=Quaternion.Euler(0,grande?45:32,0)*D;
            float altoTela=(h-.359f)*.49f;
            for(int j=0;j<2;j++){
                V alto=verga-U*(j*(altoTela+.021f));
                float w=(grande?.143f:.219f)*(1+j*.31f);
                Tramo(g,alto-dir*w,alto+dir*w,.009f,.009f,madera);
                V Vela(float f,float s){
                    float viento=Sin(f*PI);
                    return alto+dir*(s*w*(.92f+.12f*f))-
                           U*(f*altoTela+.021f*(1-s*s)*f)-
                           F*(.04f+.062f*viento*(1-.46f*s*s)+.006f*Sin(s*12));
                }
                for(int k=0;k<8;k++)for(int l=0;l<8;l++){
                    float f=k*.125f,s=l*.25f-1;
                    Color paño=lona*Gris((k==7?.67f:.86f)+.08f*j-.075f*(l%2));
                    if(grande&&i==0&&j==1&&(k==1||k==6))paño=Tono(0x8a3727);
                    if(grado>=1&&j==1&&(l==0||l==7))paño=ribete;
                    if(grado>=1&&i==1&&j==1&&Mathf.Abs(l-3.5f)+Mathf.Abs(k-3.5f)<=2)paño=lacre;
                    if(grado>=2&&j==0&&(k==0||k==7))paño=laton;
                    if(grado>=3&&j==0){
                        paño=Abs(l-3.5f)+Abs(k-3.5f)<=2?insignia:verde;
                        if(k==0||k==7)paño=costura;
                    }
                    g.Cara(Vela(f,s),Vela(f+.125f,s),Vela(f+.125f,s+.25f),Vela(f,s+.25f),paño);
                }
            }
            V punta=m+U*h;
            Tramo(g,punta,punta+D*.16f+U*.02f,.017f,.004f,lacre,5);
            g.Cara(punta,punta+U*.066f,punta+D*.22f+U*.018f,punta+D*.14f,lacre);
        }
        if(grado>=1){
            for(int j=-1;j<=1;j+=2){
                V a=popa+v*j+y;
                Tramo(g,a-u,a-u+U*.134f,.009f,.006f,laton);
                Cuerpo(g,a-u+U*.137f,V.one*.018f,oro,j,6,4,0);
                Tramo(g,proa,proa-D*.054f+U*.09f+F*j*.043f,.018f,.003f,laton);
            }
        }
        if(grado>=2){
            V m=popa-D*.051f+y;
            Tramo(g,m,m+U*.346f,.011f,.004f,madera);
            g.Cara(m+U*.31f,m-D*.237f+U*.12f,m-D*.033f+U*.061f,m+U*.047f,lona);
        }
        if(grado==3){
            V balda=popa+y+U*.105f;
            g.Cara(balda-u-v,balda+u-v,balda+u+v,balda-u+v,patina);
            Tramo(g,balda-u-v,balda+u-v,.008f,.008f,laton);
            for(int j=-1;j<=1;j+=2)Tramo(g,balda+u+v*j,balda+u+v*j-U*.106f,.007f,.007f,laton);
        }
        return g;
    }

    Transform Barco(V pos,float tam,float giro,bool grande,bool activo=true)
    {
        var t=Registrar(Montar("Velero",ConstruirCasco(grande,0).Crear(),0,naves.Count!=2),0,0);
        t.localScale=V.one*tam;
        t.localPosition=pos;
        t.localRotation=Quaternion.Euler(0,giro,0);
        if(franja==Franja.Noche){
            // La luz de popa acompaña el balanceo y la escala de cada velero.
            var halo=new Grupo();
            V foco=new V(-.312f,grande?.22f:.197f,-.126f),u=D*.199f,v=U*.131f;
            halo.Cara(foco-u-v,foco+u-v,foco+u+v,foco-u+v,new Color(1,.39f,.071f,.64f));
            Montar("Farol de popa",halo.Crear(),Sombra).SetParent(t,false);
        }
        // La mancha de contacto sigue el casco sin inclinarse con el balanceo.
        var agua=new Grupo();
        V eslora=D*.77f,manga=F*.33f;
        agua.Cara(-eslora-manga,eslora-manga,eslora+manga,-eslora+manga,new Color(.001f,.002f,.003f,1));
        var estela=Montar("Sombra del casco",agua.Crear(),Sombra);
        estela.localScale=V.one*tam;
        estela.localRotation=t.localRotation;
        estelas.Add(estela);
        naves.Add((t,pos,giro));
        t.gameObject.SetActive(activo);
        return t;
    }

}

