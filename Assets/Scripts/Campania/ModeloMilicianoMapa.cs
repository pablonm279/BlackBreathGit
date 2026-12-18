using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;

// Un dibujo con pesos rigidos por figura. Se comparten dos mallas (una por
// oficio); el esqueleto de mapa es propio y no usa prefabs de batalla.
internal sealed class ModeloMilicianoMapa : IDisposable
{
    const int Cadera = 0, Torso = 1, Cabeza = 2, Piernas = 3, Brazos = 9, Asta = 13;
    const float Segmento = .94f, Suela = .16f;
    const int Botas = 0x3c3029, Cuero = 0x735441, Hierro = 0x858179;
    static readonly int[] Padres = { -1, 0, 1, 0, 3, 4, 0, 6, 7, 1, 9, 1, 11, 12 };
    static readonly int Altura = Shader.PropertyToID("_Altura");
    static readonly int Visibilidad = Shader.PropertyToID("_Visibilidad");
    static V Y(float y) => V.up * y;

    static V Base(int i) => i switch {
        Cadera => Y(2.01f),
        Cabeza => Y(1.39f),
        3 => V.left * .198f,
        6 => V.right * .198f,
        4 or 5 or 7 or 8 => Y(-Segmento),
        9 => new V(-.512f, 1.047f, 0),
        11 => new V(.512f, 1.047f, 0),
        10 or 12 => Y(-.67f),
        Asta => Y(-.68f),
        _ => V.zero
    };
    static V Acumulada(int i) => Padres[i] < 0 ? Base(i) : Base(i) + Acumulada(Padres[i]);

    internal static Mesh CrearMalla(TipoMiliciano tipo)
    {
        bool lanza = tipo == TipoMiliciano.Lancero;
        int tela = lanza ? 0x627060 : 0x875e49;
        var puntos = new List<V>(3200);
        var colores = new List<Color>(3200);
        var caras = new List<int>(3200);
        var pesos = new List<BoneWeight>(3200);
        var bases = new Matrix4x4[Padres.Length];
        for (int i=0; i<bases.Length; i++) bases[i] = Matrix4x4.Translate(-Acumulada(i));
        void Parte(int hueso, Action<Piezas> crear)
        {
            var p = new Piezas();
            crear(p);
            int id = puntos.Count;
            V origen = Acumulada(hueso);
            foreach (var punto in p.puntos)
            {
                puntos.Add(origen + punto);
                pesos.Add(new BoneWeight { boneIndex0 = hueso, weight0 = 1 });
            }
            colores.AddRange(p.colores);
            foreach(var cara in p.caras) caras.Add(id + cara);
        }

        Parte(Torso, p=>{
            PerfilesFiguraMapa.Abrigo(p,tela,.521f,-.37f);
            PerfilesFiguraMapa.Ovalo(p,.177f,.342f,.411f,.304f,.416f,.3f,Cuero);
            p.Caja(new(.018f,.249f,.316f),new(.16f,.115f,.08f),Hierro);
            PerfilesFiguraMapa.Ovalo(p,.74f,1.123f,.47f,.378f,.481f,.326f,lanza ? 0x545755 : 0x705847);
            p.Palo(new(-.333f,1.18f,.319f),new(-.04f,.743f,.402f),.05f,Cuero);
            p.Palo(new(-.04f,.743f,.402f),new(.301f,.29f,.31f),.049f,Cuero);
            p.Caja(new(-.312f,.31f,.29f),new(.227f,.291f,.17f),0x584630);
            if (!lanza)
            {
                // Culata y arco de la ballesta ceñidos a la espalda. No se
                // usa el modelo ni la animacion de ataque de combate.
                V P(float x,float y,float z) => new V(-.078f,.773f,-.466f)
                    + Quaternion.AngleAxis(-24,V.forward) * new V(x,y,z);
                p.Palo(P(0,-.67f,0),P(0,.63f,0),.057f,0x7f6347);
                p.Caja(P(0,-.53f,0),new(.19f,.29f,.14f),0x80654c);
                p.Palo(P(-.472f,.42f,-.048f),P(0,.58f,-.01f),.048f,0x967955);
                p.Palo(P(0,.58f,-.01f),P(.472f,.42f,-.048f),.048f,0x967955);
                p.Palo(P(-.472f,.42f,-.048f),P(.472f,.42f,-.048f),.019f,0xa39780);
                p.Palo(new(-.36f,.35f,-.293f),new(.3f,1.164f,-.32f),.071f,Cuero);
            }
        });
        Parte(Cabeza,p=>{
            PerfilesFiguraMapa.Cabeza(p,0xb99375,0x423a32);
            int yelmo=lanza?0x727774:0x645244;
            PerfilesFiguraMapa.Ovalo(p,.417f,.531f,.294f,.26f,.266f,.242f,yelmo);
            PerfilesFiguraMapa.Ovalo(p,.531f,.65f,.266f,.242f,.106f,.128f,yelmo);
            if(lanza){
                p.Caja(new(.017f,.348f,.224f),new(.073f,.211f,.074f),Hierro);
                p.Palo(new(-.25f,.405f,0),new(-.17f,.19f,-.098f),.054f,yelmo);
                p.Palo(new(.25f,.405f,0),new(.17f,.19f,-.098f),.054f,yelmo);
            }else{
                PerfilesFiguraMapa.Ovalo(p,.392f,.465f,.280f,.273f,.291f,.257f,Cuero);
            }
        });
        for(int i=0;i<2;i++){
            int muslo=Piernas+i*3, brazo=Brazos+i*2;
            Parte(muslo,p=>{
                PerfilesFiguraMapa.Ovalo(p,-.53f,.08f,.147f,.158f,.177f,.189f,0x615648);
                PerfilesFiguraMapa.Ovalo(p,-Segmento,-.53f,.119f,.124f,.147f,.158f,0x504639);
            });
            Parte(muslo+1,p=>{
                PerfilesFiguraMapa.Ovalo(p,-.24f,.084f,.149f,.151f,.122f,.129f,0x504639);
                PerfilesFiguraMapa.Ovalo(p,-Segmento,-.241f,.106f,.112f,.15f,.156f,Botas);
                p.Caja(new(.012f,-.13f,.117f),new(.218f,.221f,.071f),lanza?Hierro:Cuero);
            });
            Parte(muslo+2,p=>{
                p.Tubo(Y(-.103f),Y(.105f),.119f,.104f,Botas);
                p.Tubo(new V(0,-.035f,-.032f),new V(0,-.082f,.33f),.138f,.091f,Botas,8);
                p.Caja(new V(0,-.136f,.12f),new V(.236f,.048f,.49f),0x261e19);
            });
            Parte(brazo,p=>{
                PerfilesFiguraMapa.Ovalo(p,-.183f,.136f,.154f,.152f,.123f,.133f,tela);
                PerfilesFiguraMapa.Ovalo(p,-.692f,-.183f,.113f,.121f,.154f,.152f,tela);
                p.Caja(new V(0,.035f,.098f),new V(.223f,.12f,.125f),lanza?0x727774:tela);
            });
            Parte(brazo+1,p=>{
                PerfilesFiguraMapa.Ovalo(p,-.55f,.065f,.089f,.086f,.119f,.128f,Cuero);
                PerfilesFiguraMapa.Ovalo(p,-.615f,-.478f,.094f,.091f,.107f,.109f,Botas);
                p.Tubo(new V(0,-.532f,0),new V(.018f,-.756f,.018f),.102f,.079f,0xb18f74,7);
            });
        }
        if(lanza) Parte(Asta,p=>{
            p.Palo(Y(-1.72f),Y(1.62f),.049f,0x867153);
            p.Tubo(Y(1.48f),Y(1.686f),.055f,.055f,Cuero);
            p.Tubo(Y(1.621f),Y(1.943f),.128f,.032f,Hierro,4);
            p.Tubo(Y(1.94f),Y(2.044f),.066f,0,0xaa9e86,4);
        });
        var malla = new Mesh { name = "Milicia de mapa " + tipo };
        malla.SetVertices(puntos);
        malla.SetTriangles(caras,0);
        malla.SetColors(colores);
        malla.RecalculateNormals();
        malla.boneWeights=pesos.ToArray();
        malla.bindposes=bases;
        malla.RecalculateBounds();
        return malla;
    }

    internal readonly string Id;
    internal readonly TipoMiliciano Tipo;
    internal readonly Transform Raiz;
    readonly Transform[] huesos = new Transform[Padres.Length];
    readonly SkinnedMeshRenderer dibujo;
    readonly MaterialPropertyBlock propiedades=new();
    readonly float semilla;
    float marcha, frecuencia, fase;
    bool primera=true;
    Matrix4x4 alturaAnterior;
    float alfaAnterior=-1;

    internal ModeloMilicianoMapa(Transform padre,string id,TipoMiliciano tipo,Mesh malla,Material material)
    {
        Id=id;Tipo=tipo;
        int h=17;
        unchecked { foreach(char c in id) h=h*31+c; }
        semilla = (h&255)*.024f;
        var obj=new GameObject(tipo+" ["+id+"]",typeof(SkinnedMeshRenderer));
        obj.layer=padre.gameObject.layer;
        Raiz=obj.transform;
        Raiz.SetParent(padre,false);
        dibujo=obj.GetComponent<SkinnedMeshRenderer>();
        for(int i=0;i<huesos.Length;i++){
            var go=new GameObject("Articulacion "+i);
            go.layer=obj.layer;
            huesos[i]=go.transform;
            huesos[i].SetParent(Padres[i]<0?Raiz:huesos[Padres[i]],false);
            huesos[i].localPosition=Base(i);
        }
        dibujo.bones=huesos;
        dibujo.rootBone=huesos[Cadera];
        dibujo.sharedMesh=malla;
        dibujo.sharedMaterial=material;
        dibujo.localBounds=new Bounds(new V(0,.4f,0),new V(3.2f,5.9f,3.2f));
        dibujo.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    internal void Posar(V punto,Quaternion giro,float escala,float dt,float t,float alfa,bool viajar)
    {
        if(!Raiz) return;
        bool ver=alfa>.001f;
        if(!ver){if(Raiz.gameObject.activeSelf)Raiz.gameObject.SetActive(false);primera=true;return;}
        if(!Raiz.gameObject.activeSelf)Raiz.gameObject.SetActive(true);
        float d=primera?0:V.ProjectOnPlane(punto-Raiz.position,V.up).magnitude;
        if(d>.43f) d=0;
        primera=false;
        float vel=d/(escala*Mathf.Max(dt,.001f));
        frecuencia=PerfilesFiguraMapa.Cadencia(frecuencia,viajar?vel:0,dt,0);
        marcha=Mathf.Lerp(marcha,viajar?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,3.4f,vel)):0,1-Mathf.Exp(-12*dt));
        fase=Mathf.Repeat(fase+dt*frecuencia*2*Mathf.PI,2*Mathf.PI);
        float a=fase+semilla;
        float balanceo=Mathf.Sin(a)*marcha;
        float ros=Mathf.Cos(a)*marcha;
        float y=2.009f-.058f*(1+Mathf.Cos(2*a+.3f))*marcha;
        Raiz.SetPositionAndRotation(punto,giro);
        Raiz.localScale=V.one*escala;
        huesos[Cadera].localPosition=new V(-.044f*balanceo,y,0);
        huesos[Torso].localRotation=Quaternion.Euler(1.8f+4*marcha,4.7f*ros,-2.3f*balanceo);
        huesos[Cabeza].localRotation=Quaternion.Euler(-1,3.1f*Mathf.Sin(t*1.33f+semilla)-4.7f*ros,0);
        for(int i=0;i<2;i++){
            PerfilesFiguraMapa.Pierna(a+i*Mathf.PI,marcha,0,y,Segmento,Suela,
                out float muslo,out float rodilla,out float pie,out float avance);
            int pierna=Piernas+i*3, brazo=Brazos+i*2;
            huesos[pierna].localRotation=Quaternion.Euler(muslo,0,0);
            huesos[pierna+1].localRotation=Quaternion.Euler(rodilla,0,0);
            huesos[pierna+2].localRotation=Quaternion.Euler(pie,0,0);
            bool sostiene=i==1 && Tipo==TipoMiliciano.Lancero;
            huesos[brazo].localRotation=Quaternion.Euler(sostiene?-31+avance*5:avance*19,0,i==0?-5:5);
            huesos[brazo+1].localRotation=Quaternion.Euler(sostiene?-53:-17,0,0);
        }
        huesos[Asta].rotation=giro*Quaternion.Euler(4+3*ros,0,-7);

        Matrix4x4 altura=Raiz.worldToLocalMatrix;
        if(altura!=alturaAnterior || alfa!=alfaAnterior){
            alturaAnterior=altura;alfaAnterior=alfa;
            propiedades.SetVector(Altura,altura.GetRow(1));
            propiedades.SetFloat(Visibilidad,alfa);
            dibujo.SetPropertyBlock(propiedades);
        }
    }

    public void Dispose(){if(Raiz) UnityEngine.Object.Destroy(Raiz.gameObject);}
}
