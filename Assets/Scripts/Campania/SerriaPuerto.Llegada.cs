using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class SerriaPuerto
{
    readonly Transform[] hojas=new Transform[2];
    float cruce;
    Mesh papeles;
    MeshRenderer lluvia;
    V[] verticesPapel;
    const int Cantidad=144;
    readonly V[] salidaPapel=new V[Cantidad];
    readonly float[] espera=new float[Cantidad];

    void PrepararEntrada(V puerta)
    {
        int umbral=ruta.FindIndex(p=>p.z>=0);
        cruce=distancias[umbral]/Velocidad;
        // Bisagras junto al arco. Cada hoja gira hacia dentro y deja libre la calzada.
        for(int lado=-1;lado<=1;lado+=2){
            var g=new Grupo();
            V eje=-lado*D;
            for(int j=0;j<9;j++){
                float x=j*.071f;
                float Altura(float d)=>.64f+Sqrt(Max(.001f,.43f-Pow(.64f-d,2)));
                V a=eje*x,b=a+eje*.069f,c=b+U*Altura(x+.069f),d=a+U*Altura(x);
                var tono=Tono(0x98552c)*Gris(.85f+.17f*Sin(j*21+lado));
                g.Cara(a,b,c,d,tono);
                g.Cara(b,b+F*.065f,c+F*.065f,c,madera);
                g.Cara(a+F*.065f,b+F*.065f,c+F*.065f,d+F*.065f,madera);
                g.Cara(d,c,c+F*.065f,d+F*.065f,madera);
            }
            for(int j=0;j<3;j++){
                V baseY=U*(.16f+.345f*j)-F*.021f;
                Tramo(g,baseY,baseY+eje*(j==2?.51f:.586f),.042f,.028f,carbon,5);
                for(int k=0;k<4;k++)
                    Cuerpo(g,baseY+eje*(.053f+.134f*k)-F*.032f,V.one*.019f,laton,k,5,3,0);
            }
            V aro=eje*.502f+U*.62f-F*.05f;
            V Anillo(int k)=>aro+.079f*(D*Sin(k*PI/6)+U*Cos(k*PI/6));
            for(int j=0;j<12;j++)Tramo(g,Anillo(j),Anillo(j+1),.016f,.016f,laton,4);
            var t=Montar("Hoja de roble",g.Crear(),0,false);
            t.localPosition=puerta+D*(lado*.64f)-F*.354f-U*.032f;
            hojas[(lado+1)/2]=t;
        }

        // Un único lote dinámico para el papel lanzado desde las dos torres.
        var semilla=new System.Random(547);
        float Unidad()=>(float)semilla.NextDouble();
        var lote=new Grupo();
        for(int i=0;i<Cantidad;i++){
            int lado=(i%2)*2-1;
            salidaPapel[i]=puerta+D*(lado*(.89f+Unidad()*.52f))+U*(1.89f+Unidad()*.24f)-F*.42f;
            espera[i]=Unidad()*(.79f+cola/Velocidad);
            Color color=Tono((i%5) switch {0=>0xa13724,1=>0xdcaa56,2=>0xb5894b,_=>0xe2d0ad});
            lote.Cara(V.zero,D,D+U,U,color);
        }
        papeles=lote.Crear();
        papeles.MarkDynamic();
        verticesPapel=papeles.vertices;
        papeles.bounds=new Bounds(puerta,new V(10,10,10));
        lluvia=Montar("Bienvenida",papeles,0,false).GetComponent<MeshRenderer>();
        lluvia.enabled=false;
    }

    void AnimarEntrada(float reloj)
    {
        float hasta=cruce-reloj;
        float ultimo=hasta+cola/Velocidad;
        float abrir=SmoothStep(0,1,InverseLerp(2.36f,.84f,hasta));
        float cerrar=SmoothStep(0,1,InverseLerp(-.58f,-1.54f,ultimo));
        for(int i=0;i<2;i++)
            hojas[i].localRotation=Quaternion.Euler(0,(2*i-1)*88*abrir*(1-cerrar),0);
        lluvia.enabled=hasta<1.37f&&ultimo>-1.65f;
        if(!lluvia.enabled)return;
        for(int i=0;i<Cantidad;i++){
            float t=1.37f-hasta-espera[i];
            float f=Clamp01(t/(1.65f+.42f*Sin(i*7.1f)));
            int k=i*4;
            if(f<=0||f>=1){
                verticesPapel[k]=verticesPapel[k+1]=verticesPapel[k+2]=verticesPapel[k+3]=salidaPapel[i];
                continue;
            }
            float impulso=1-Exp(-t*2.6f);
            V p=salidaPapel[i]+U*(.62f*Sin(f*PI)-2.06f*f*f)
               +D*((i%2==0?1:-1)*(.85f+.73f*Cos(i))*impulso+.36f*t+.12f*Sin(i+t*6))
               -F*(.75f+.55f*Sin(i*35))*impulso;
            float ancho=.038f*(1+.36f*Cos(i*21))*Clamp01(f*11)*Clamp01((1-f)*7);
            Quaternion giro=Quaternion.Euler(t*270+i*56,t*122+i*19,245*t+i*16);
            V a=giro*D*ancho,b=giro*U*(ancho*.56f);
            verticesPapel[k]=p-a-b;verticesPapel[k+1]=p+a-b;
            verticesPapel[k+2]=p+a+b;verticesPapel[k+3]=p-a+b;
        }
        papeles.SetVertices(verticesPapel,0,verticesPapel.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    // La UV guarda la distancia al mástil o a la barra superior. El shader fija ese borde.
    static void Estandarte(Grupo g,V p,bool vertical,float escala)
    {
        V Punto(float t,float s){
            float cola=1-.22f*(1-Abs(2*s-1))*Pow(t,5);
            return p+escala*(vertical?
                D*(s-.5f)*.39f-U*t*cola-F*(.03f+.05f*t):
                D*t*cola+U*((s-.5f)*.305f-.073f*t)+F*.044f*Sin(t*7));
        }
        for(int j=0;j<14;j++)for(int k=0;k<8;k++){
            float a=j/14f,b=(j+1)/14f,c=k/8f,d=(k+1)/8f;
            bool orla=k==0||k==7||j==13;
            bool sello=Abs(j-5)+Abs(k-3.5f)==2.5f;
            var color=orla?Tono(0xba8548):sello?Tono(0xf4c87e):Tono(0x942c28);
            color.a=vertical?.11f:.21f;
            g.Cara(Punto(a,c),Punto(b,c),Punto(b,d),Punto(a,d),color,b-a,d-c,a,c);
        }
    }

    Transform llamaCabo;
    void EncenderAlmenara(V centro,int grado)
    {
        if(llamaCabo){
            llamaCabo.localPosition=centro;
            llamaCabo.localScale=V.one*(1.52f+.106f*grado);
            return;
        }
        var original=Resources.Load<GameObject>("ObjetosMapa/Llama1GO");
        var emisor=original?original.transform.Find("Llama_BosqueArdiente/Fuego"):null;
        if(!emisor){Debug.LogWarning("Falta el emisor del bosque en Serria.");return;}
        var fuego=llamaCabo=Instantiate(emisor,transform,false);
        fuego.name="Almenara del puerto";
        fuego.localPosition=centro;
        fuego.localScale=V.one*1.52f;
        foreach(var luz in fuego.GetComponentsInChildren<Light>(true))luz.enabled=false;
        foreach(var ps in fuego.GetComponentsInChildren<ParticleSystem>(true)){
            var main=ps.main;
            main.useUnscaledTime=true;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            main.loop=true;
            var corriente=ps.forceOverLifetime;
            corriente.enabled=true;
            corriente.space=ParticleSystemSimulationSpace.World;
            corriente.x=ps.transform==fuego?1.5f:.16f;
            if(ps.transform!=fuego){
                main.startLifetimeMultiplier*=.67f;
                main.startSizeMultiplier*=1.25f;
            }
            ps.gameObject.layer=11;
        }
        fuego.GetComponent<ParticleSystem>().Play(true);
    }
}

