using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    // La cámara recorre una ciudad estática. Proyectar una vez hacia el suelo
    // y renovar sólo si cambió la geometría de algún distrito.
    readonly List<(Transform objeto,Mesh malla)> proyectores=new();
    RenderTexture oclusion;
    Material sol;
    bool cambioSilueta=true;

    void PrepararSol()
    {
        var shader=Resources.Load<Shader>("Serria/Sol");
        if(!shader || !shader.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf))return;
        oclusion=new RenderTexture(1536,1536,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear){
            name="Sombras de Serria",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        recursos.Add(oclusion);
        sol=new Material(shader);
        recursos.Add(sol);
        var proyeccion=franja switch {
            Franja.Dia=>new Vector4(.42f,.28f,-2,5),
            Franja.Noche=>new Vector4(.8f,1.14f,-2,5),
            _=>new Vector4(1.21f,1.42f,-2,5)
        };
        sol.SetVector("_Proyeccion",proyeccion);
        foreach(var material in materiales){
            material.SetVector("_Proyeccion",proyeccion);
            material.SetTexture("_Oclusion",oclusion);
        }
    }

    void ProyectarSombras()
    {
        if(!oclusion || (!cambioSilueta && oclusion.IsCreated()))return;
        if(!oclusion.IsCreated() && !oclusion.Create())return;
        using var orden=new CommandBuffer{name="Ocaso de Serria"};
        orden.SetRenderTarget(oclusion);
        orden.ClearRenderTarget(false,true,Color.clear);
        foreach(var (objeto,malla) in proyectores){
            if(!objeto.gameObject.activeSelf || malla.vertexCount==0)continue;
            var matriz=Matrix4x4.TRS(objeto.localPosition,objeto.localRotation,objeto.localScale);
            orden.DrawMesh(malla,matriz,sol,0,0);
        }
        Graphics.ExecuteCommandBuffer(orden);
        cambioSilueta=false;
    }

    void Resplandor(V centro,V ancho,V alto,float intensidad)
    {
        lotes[Sombra].Cara(centro-ancho-alto,centro+ancho-alto,centro+ancho+alto,centro-ancho+alto,
                           new Color(1,.337f,.051f,intensidad));
    }

    void AlumbradoNocturno()
    {
        // Lámparas de bienvenida sobre la entrada y en las dos orillas de la calzada.
        V puerta=Piso(X,.04f)-F*.5f;
        V Cable(float t)=>puerta+D*((t-.5f)*2.14f)+U*(2.54f-.37f*4*t*(1-t));
        Cabo(Cable(0),Cable(1),.37f,.009f,20);
        for(int i=1;i<10;i++){
            V p=Cable(i*.1f);
            Tramo(lotes[0],p,p-U*.058f,.012f,.012f,laton,4);
            p-=U*.084f;
            Cuerpo(lotes[Emision],p,new V(.042f,.061f,.042f),new Color(1,.68f,.23f),i,8,5,0);
            Resplandor(p-F*.04f,D*.24f,U*.26f,.49f);
        }
        for(int s=-1;s<=1;s+=2){
            V baseAsta=puerta+D*(1.07f*s)+U*2.47f;
            Tramo(lotes[0],baseAsta,baseAsta+F*.51f+U*.13f,.017f,.017f,laton);
            Tramo(lotes[0],baseAsta-U*.24f,baseAsta+U*.096f,.015f,.015f,laton);
        }
        void Baliza(float x,float z){
            V pie=Piso(x,z);
            Tramo(lotes[0],pie-U*.08f,pie+U*.68f,.039f,.029f,roble);
            Tramo(lotes[0],pie+U*.61f,pie+U*.68f,.046f,.046f,laton);
            FarolMuralla(pie+U*.47f-F*.092f,.48f);
            Resplandor(pie+U*.057f,D*.89f,F*.76f,.183f);
        }
        Baliza(-11.6f,-1.11f);Baliza(-8.54f,-2.98f);Baliza(-5.8f,-1.96f);
        Baliza(X-.78f,-1.24f);Baliza(X+.78f,-1.24f);
        Baliza(.55f,-2.66f);Baliza(3.6f,-1.73f);Baliza(4.26f,-3.47f);
        for(int i=0;i<3;i++){
            V farol=Tabla(6.44f+i*2.472f,-.27f)+U*.015f;
            Resplandor(farol,D*.89f,F*.6f,.21f);
        }
    }

    static readonly Color cuerda=Tono(0xb3976b), roble=Tono(0x895838), hierro=Tono(0x393839);
    static V Tabla(float x,float z=0)=>new V(x,.172f,-2.95f+(x-6.44f)*.021f/.103f+z);

    void Cabo(V a,V b,float flecha,float radio=.011f,int pasos=8)
    {
        V anterior=a;
        for(int i=1;i<=pasos;i++){
            float t=i/(float)pasos;
            V punto=V.Lerp(a,b,t)-U*(4*flecha*t*(1-t));
            Tramo(lotes[0],anterior,punto,radio,radio,cuerda,4);
            anterior=punto;
        }
    }

    void Barril(V p,float tam)
    {
        var g=lotes[0];
        const int n=12;
        V Punto(int j,float h){
            float ang=j*PI*2/n;
            return p+tam*(U*h*.356f+(D*Cos(ang)+F*Sin(ang))*(.125f+.022f*Sin(PI*h)));
        }
        for(int j=0;j<n;j++){
            Color duela=roble*Gris(.93f+.27f*Cos(3.7f*j));
            for(int k=0;k<4;k++){
                float a=k*.25f,b=a+.25f;
                g.Cara(Punto(j+1,a),Punto(j,a),Punto(j,b),Punto(j+1,b),duela);
            }
            V tapa=p+U*.356f*tam;
            g.Cara(Punto(j+1,1),Punto(j,1),tapa,tapa,roble);
        }
        for(int k=0;k<3;k++){
            float f=.076f+k*.413f;
            V c=p+U*(.356f*f*tam);
            float r=(.131f+.022f*Sin(PI*f))*tam;
            Tramo(g,c-U*.012f*tam,c+U*.012f*tam,r,r,hierro,n);
        }
    }

    void Fardo(V p,float lado)
    {
        var g=lotes[0];
        V x=D*lado*.498f,z=F*lado*.498f,y=U*lado;
        Caja(p,lado,lado,lado,roble*Gris(.67f));
        for(int j=-1;j<=1;j+=2){
            V frente=p+z*j;
            Tramo(g,frente-x,frente-x+y,.021f,.021f,madera,4);
            Tramo(g,frente+x,frente+x+y,.021f,.021f,madera,4);
            Tramo(g,frente-x,frente+x+y,.018f,.018f,cuerda,4);
            Tramo(g,frente-x+y,frente+x+y,.022f,.022f,madera,4);
            Tramo(g,p+x*j-z+y,p+x*j+z+y,.022f,.022f,madera,4);
        }
    }

    void Grua(V p,float escala)
    {
        var g=lotes[0];
        V Pie(float x,float y,float z=0)=>p+new V(x,y,z)*escala;
        void Viga(V a,V b,float r,Color tono)=>Tramo(g,a,b,r*escala,r*escala,tono,6);
        V eje=Pie(0,.48f),punta=Pie(1.03f,1.84f);
        Viga(p,Pie(0,2.11f),.087f,roble);
        Viga(Pie(-.22f,1.48f),punta,.071f,roble);
        Viga(Pie(0,.63f),punta,.055f,madera);
        Viga(Pie(-.22f,1.48f),Pie(0,2.06f),.031f,hierro);
        for(int s=-1;s<=1;s+=2){
            Viga(Pie(.29f*s,0,.12f*s),Pie(0,.52f),.052f,madera);
            Viga(Pie(-.1f,.19f,.19f*s),Pie(-.1f,.74f,.19f*s),.035f,roble);
            Viga(Pie(0,2.045f,s*.05f),punta+F*(s*.052f*escala),.014f,cuerda);
            V centro=eje+F*(s*.203f*escala)-D*.11f*escala;
            V AroRueda(int i)=>centro+(D*Cos(i*PI/9)+U*Sin(i*PI/9))*.295f*escala;
            for(int i=0;i<18;i++){
                Viga(AroRueda(i),AroRueda(i+1),.027f,roble);
                if(i%3==0)Viga(centro,AroRueda(i),.018f,cuerda);
            }
        }
        Viga(Pie(-.11f,.48f,-.235f),Pie(-.11f,.48f,.235f),.061f,laton);
        Viga(Pie(0,1.47f),Pie(0,1.56f),.101f,hierro);
        Viga(punta-F*.069f,punta+F*.069f,.089f,hierro);
        V carga=Pie(1.03f,.52f),gancho=carga+U*(.63f*escala);
        Viga(punta,gancho,.015f,cuerda);
        Viga(gancho-U*.047f,gancho+U*.047f,.043f,laton);
        for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
            Viga(gancho,carga+new V(.157f*j,.325f,.157f*k)*escala,.012f,cuerda);
        Fardo(carga,.327f*escala);
    }

    void Darsena()
    {
        var g=lotes[0];
        // Rampa a ras del último tramo de la calzada.
        V inicio=Piso(4.65f,-2.92f)+U*.044f,fin=Tabla(5.63f);
        Caja(fin-U*.88f,.28f,.806f,.886f,Gris(.67f),Muro);
        Caja(V.Lerp(inicio,fin,.37f)-U*.78f,.21f,.707f,.707f,Gris(.76f),Muro);
        for(int i=0;i<11;i++){
            V a=V.Lerp(inicio,fin,i/11f),b=V.Lerp(inicio,fin,(i+.975f)/11);
            V x=F*.346f;
            g.Cara(a-x,a+x,b+x,b-x,roble*Gris(.62f+.15f*Cos(i*7.5f)));
            g.Cara(a-x,b-x,b-x-U*.081f,a-x-U*.081f,madera);
        }
        for(int s=-1;s<=1;s+=2){
            Tramo(g,inicio+F*s*.31f-U*.048f,fin+F*s*.31f-U*.048f,.061f,.061f,madera);
            Cabo(Tabla(9.54f,s*.452f)+U*.093f,Tabla(10.75f,s*.452f)+U*.093f,.082f);
        }
        Grua(Tabla(7.61f,-.195f),1);
        Grua(Tabla(5.82f,.285f),.66f);
        Fardo(Tabla(6.35f,.217f),.345f);
        Fardo(Tabla(6.75f,.217f),.363f);
        Fardo(Tabla(6.67f,.214f)+U*.366f,.277f);
        for(int i=0;i<4;i++)Barril(Tabla(6.18f+i*.323f,-.235f),.85f+.13f*Sin(i*2));
        Barril(Tabla(9.32f,.176f),1.09f);
        Barril(Tabla(9.61f,.164f),.88f);
        Fardo(Tabla(10.43f,.11f),.307f);
        for(int i=0;i<3;i++){
            V farol=Tabla(6.44f+i*2.472f,-.444f);
            Tramo(g,farol,farol+U*.68f,.031f,.026f,roble);
            Tramo(g,farol+U*.67f-D*.07f,farol+U*.67f+D*.18f,.024f,.024f,hierro);
            FarolMuralla(farol+U*.499f+D*.138f-F*.018f,.55f);
        }
        // Red de rombos colgada de los pilotes de la cara exterior.
        V Red(int i,int j){
            float f=i/16f;
            return Tabla(7.058f+1.854f*f,-.56f)-U*(j*.077f+.128f*Sin(PI*f)+.041f*Sin(PI*f*3)+.041f);
        }
        for(int i=0;i<16;i++){
            Tramo(g,Red(i,0),Red(i+1,0),.015f,.015f,cuerda,4);
            if(i%2==0)Cuerpo(g,Red(i,0),V.one*.034f,laton,i,5,3,0);
            for(int j=0;j<5;j++){
                int k=(i+j)%2;
                Tramo(g,Red(i,j+k),Red(i+1,j+1-k),.006f,.006f,cuerda,3);
            }
        }
        for(int i=0;i<4;i++)Aro(Tabla(10.03f,-.21f)+U*(.013f+.019f*i),.114f+.008f*i,.013f,cuerda);
        for(int i=0;i<2;i++)PrepararBote(i);
    }

    readonly Transform[] botes=new Transform[2];
    readonly Transform[] cabosBote=new Transform[2];
    readonly V[] amarres=new V[2];
    Mesh bandada;
    V[] vuelo;
    const int Aves=8;

    void PrepararBote(int indice)
    {
        var g=new Grupo();
        V Borda(int i,int s,float h){
            float t=i/7f-1;
            return new V(t*(.743f+.095f*h),.025f+h*(.175f+.106f*t*t),s*(.125f+h*.126f)*(1-t*t));
        }
        for(int i=0;i<14;i++){
            g.Cara(Borda(i,-1,0),Borda(i,1,0),Borda(i+1,1,0),Borda(i+1,-1,0),madera);
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<3;j++){
                    float a=j/3f,b=(j+1)/3f;
                    g.Cara(Borda(i,s,a),Borda(i+1,s,a),Borda(i+1,s,b),Borda(i,s,b),j==1?patina:roble);
                }
                Tramo(g,Borda(i,s,1),Borda(i+1,s,1),.021f,.021f,cuerda,4);
            }
        }
        for(int i=4;i<=10;i+=3){
            V a=Borda(i,-1,.71f),b=Borda(i,1,.71f);
            g.Cara(a,b,b+D*.106f,a+D*.106f,roble);
        }
        Tramo(g,new V(-.56f,.257f,.078f),new V(.46f,.22f,-.165f),.019f,.014f,cuerda);
        var bote=botes[indice]=Montar("Bote de pesca",g.Crear(),0,false);
        bote.localScale=V.one*(indice==0?1.04f:.8f);
        amarres[indice]=indice==0?new V(9.6f,Mar,-3.63f):new V(11.97f,Mar,-2.22f);
        // El cabo se estira entre el noray fijo y la proa que sigue la ola.
        var linea=new Grupo();
        V Punto(float t)=>F*t-U*(.083f*4*t*(1-t));
        for(int j=0;j<8;j++)
            Tramo(linea,Punto(j/8f),Punto((j+1)/8f),.012f,.012f,cuerda,5);
        var cabo=cabosBote[indice]=Montar("Amarra",linea.Crear(),0,false);
        cabo.localPosition=(indice==0?Tabla(8.912f,-.46f):Tabla(11.384f,.46f))+U*.067f;
        var sombra=new Grupo();
        V u=D*1.11f,v=F*.49f;
        sombra.Cara(-u-v,u-v,u+v,-u+v,new Color(.002f,.004f,.007f,.92f));
        var contacto=Montar("Contacto del bote",sombra.Crear(),Sombra);
        contacto.localScale=bote.localScale;
        contacto.localPosition=amarres[indice]+U*.066f;
        contacto.localRotation=Quaternion.Euler(0,indice==0?-11:94,0);
    }

    void PrepararGaviotas()
    {
        var g=new Grupo();
        Color Pluma(int rgb){var c=Tono(rgb);c.a=.74f;return c;}
        for(int i=0;i<Aves;i++){
            g.Cara(V.zero,D,D+U,U,Pluma(0xe8ddcb));
            g.Cara(V.zero,D,D+U,U,Pluma(0xcfc8b8));
            for(int s=0;s<2;s++){
                g.Cara(V.zero,D,D+U,U,Pluma(0xffeed2));
                g.Cara(V.zero,D,D+U,U,Pluma(0xd0cebc));
                g.Cara(V.zero,D,D+U,U,Pluma(0x504e4a));
                g.Cara(V.zero,D,D+U,U,Pluma(0xddd7ca));
                g.Cara(V.zero,D,D+U,U,Pluma(0xfcf4db));
            }
        }
        bandada=g.Crear();
        bandada.MarkDynamic();
        vuelo=bandada.vertices;
        bandada.bounds=new Bounds(new V(11,3,6),new V(30,13,27));
        Montar("Gaviotas",bandada,0,false);
    }

    void AnimarDarsena(float t)
    {
        for(int i=0;i<botes.Length;i++){
            var p=amarres[i];
            p.y+=.037f*Sin(p.x*2+p.z*3+t*1.7f)+.02f*Sin(p.z*4.9f-t*2);
            botes[i].SetLocalPositionAndRotation(p,Quaternion.Euler(2.8f*Sin(t*2+i),i==0?-11:94,2.1f*Cos(t*1.8f+i)));
            var cabo=cabosBote[i];
            V proa=p+botes[i].localRotation*(new V(-.838f,.292f,0)*botes[i].localScale.x);
            V tramo=proa-cabo.localPosition;
            cabo.localRotation=Quaternion.LookRotation(tramo);
            cabo.localScale=new V(1,1,tramo.magnitude);
        }
        for(int i=0;i<Aves;i++){
            float f=t*(i<5?.235f:.29f)+i*.235f;
            float y=3.32f+.54f*Sin(3.3f*i)+.48f*Sin(t*.57f+i);
            V p=new V(11.86f+6.38f*Sin(f),y,7.14f+4.52f*Cos(f)+.54f*Sin(21*i));
            V dir=new V(Cos(f),.042f*Sin(f*2),-.71f*Sin(f));
            dir.Normalize();
            V lado=V.Cross(dir,U).normalized;
            float aleteo=Sin(t*8.6f+2.91f*i)*SmoothStep(0,1,Clamp01(.55f+Cos(t*1.32f+i)));
            int k=i*48;
            vuelo[k]=p+dir*.125f+U*.018f;
            vuelo[k+1]=p+lado*.027f;
            vuelo[k+2]=p-dir*.092f;
            vuelo[k+3]=p-lado*.027f;
            vuelo[k+4]=p-dir*.049f;
            vuelo[k+5]=p-dir*.128f+lado*.044f;
            vuelo[k+6]=p-dir*.12f+U*.009f;
            vuelo[k+7]=p-dir*.128f-lado*.044f;
            for(int s=-1;s<=1;s+=2){
                V codo=p+lado*(s*.129f)+dir*.031f+U*(.044f+.077f*aleteo-.021f*s);
                V mano=p+lado*(s*.223f)+U*(.079f+.123f*aleteo-.048f*s);
                V punta=p+lado*(s*(.318f-.047f*Abs(aleteo)))-dir*.097f+U*(.047f+.18f*aleteo-.065f*s);
                int j=k+(s<0?8:28);
                vuelo[j]=p-dir*.057f;vuelo[j+1]=p+dir*.031f;
                vuelo[j+2]=vuelo[j+5]=codo+dir*.031f;
                vuelo[j+3]=vuelo[j+4]=codo-dir*.04f-U*.008f;
                vuelo[j+6]=vuelo[j+9]=mano+dir*.021f;
                vuelo[j+7]=vuelo[j+8]=mano-dir*.032f;
                vuelo[j+10]=vuelo[j+11]=punta;
                V pecho=p+dir*.057f-U*.021f;
                vuelo[j+12]=p-dir*.099f;
                vuelo[j+13]=p+lado*(s*.03f);
                vuelo[j+14]=p+dir*.091f+U*.009f;
                vuelo[j+15]=pecho;
                vuelo[j+16]=vuelo[j+13];
                vuelo[j+17]=p+dir*.079f+U*.037f;
                vuelo[j+18]=p+dir*.14f+U*.013f;
                vuelo[j+19]=pecho;
            }
        }
        bandada.SetVertices(vuelo,0,vuelo.Length,MeshUpdateFlags.DontRecalculateBounds);
        bandada.RecalculateNormals();
    }

    void Ribera()
    {
        // Variación local sin cambiar las tiradas de paisaje de la partida.
        var semilla=new System.Random(841);
        float Azar(float min,float max)=>Lerp(min,max,(float)semilla.NextDouble());
        var g=lotes[0];
        void Matojo(V p,float h,int n){
            Color hoja=Tono(semilla.Next(3) switch {0=>0x998348,1=>0x66713b,_=>0x797235});
            hoja.a=.5f;
            for(int j=0;j<n;j++){
                float a=Azar(0,2*PI);
                V eje=new V(Sin(a),0,Cos(a));
                V baseHoja=p+eje*h*Azar(.0f,.45f)-U*.024f;
                V ancho=V.Cross(eje,U)*h*.139f;
                V punta=baseHoja+h*(U*Azar(.41f,1.29f)+eje*Azar(.21f,.77f));
                V mitad=V.Lerp(baseHoja,punta,.49f)+U*h*.133f;
                g.Cara(baseHoja,mitad+ancho,punta,mitad-ancho,hoja*Gris(Azar(.64f,1.27f)));
            }
        }
        for(int j=0;j<160;j++){
            int lado=j%2==0?1:-1;
            float x=Azar(1.56f,6.98f);
            float z=.046f+Min(x-1.07f,3.83f)*.125f+Max(0,x-4.9f)*.49f-Azar(.27f,.64f);
            Matojo(Piso(X+lado*x,z),Azar(.087f,.257f),10);
        }
        for(int j=2;j<ruta.Count-2;j++){
            V a=ruta[j];
            if(a.z>-.98f || (a.x>-4.1f&&a.x<-2.51f))continue;
            V lado=V.Cross(U,ruta[j+1]-ruta[j-1]).normalized;
            for(int s=-1;s<=1;s+=2){
                if(semilla.Next(3)==0)continue;
                V p=a+lado*s*Azar(.506f,.91f);
                if(p.z<-2 && p.x>X+.15f)continue;
                p=Piso(p.x,p.z);
                Matojo(p,Azar(.061f,.152f),7);
                if(j%3==0)Cuerpo(g,p,new V(.078f,.044f,.063f),Tono(0x867658),j,5,3,.28f);
            }
        }
        for(int i=0;i<412;i++){
            float x=Azar(-16,7.3f),z=Azar(-9.7f,-4.75f);
            if((x<-5.9f && x>-10.9f && z>-7.55f)||x>Costa(z)-1.83f||(x>-.24f&&x<4.03f&&z>-5.65f))continue;
            Matojo(Piso(x,z),Azar(.09f,.26f),9);
        }
        // Afloramientos escalonados siguiendo el contorno, bajo la ciudad y el cabo.
        for(float z=.41f;z<24;z+=Azar(.26f,.61f)){
            float x=Costa(z);
            V pie=Piso(x-1.37f,z);
            float alto=Max(.11f,pie.y-Mar);
            float ancho=Azar(.38f,.88f);
            Color roca=Tono(0x75675d)*Gris(Azar(.74f,1.12f));
            roca.a=.94f;
            for(int escalon=0;escalon<3;escalon++){
                float h=alto*Azar(.66f,1.03f)*(1-.323f*escalon);
                V centro=new V(x-1.31f+.674f*escalon+Azar(-.21f,.21f),Mar+.33f*h,z+Azar(-.27f,.27f));
                Cuerpo(g,centro,new V(ancho,.62f*h+.077f,Azar(.39f,.86f)),roca,semilla.Next(850),7,5,.34f);
            }
            if(z>8)Matojo(Piso(x-1.85f,z),Azar(.09f,.28f),14);
        }
        for(int i=0;i<17;i++){
            float z=1.55f+i*.285f;
            V p=Piso(4.87f-.127f*(z-1.55f),z);
            Cuerpo(g,p-U*.24f,new V(.415f,.369f,.42f),Tono(0x706353),i,7,5,.36f);
            Matojo(p,.164f,11);
        }
    }
}
