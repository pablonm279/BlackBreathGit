using System.Collections.Generic;
using UnityEngine;

// Recurso compartido por los nodos del bosque. No depende del tipo oculto.
internal sealed class BrumaExploracion
{
    static Mesh capas;
    static Material ceniza;
    static readonly int Apertura = Shader.PropertyToID("_Apertura");
    readonly MaterialPropertyBlock datos = new();
    readonly MeshRenderer renderer;
    float avance = 1;
    const float Duracion = 1.45f;

    public float Ocultamiento => 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.55f,avance));
    public bool Activa => avance < 1;

    public static BrumaExploracion Crear(Transform padre)
    {
        if (!ceniza)
        {
            var shader=Resources.Load<Shader>("BrumaExploracion");
            if (!shader || !shader.isSupported) return null;
            ceniza=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            // Ruido periódico de baja resolución. El filtrado suaviza las octavas.
            var ruido=new Texture2D(64,64,TextureFormat.RGBA32,true,true) {
                name="Ruido de ceniza", hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear };
            var azar=new System.Random(247);
            var valores=new Color32[64*64];
            for(int i=0;i<valores.Length;i++)
                valores[i]=new Color32((byte)azar.Next(256),(byte)azar.Next(256),(byte)azar.Next(256),255);
            ruido.SetPixels32(valores);
            ruido.Apply(true,true);
            ceniza.SetTexture("_Ruido",ruido);
        }
        if (!capas) capas=CrearCapas();
        return new BrumaExploracion(padre);
    }

    BrumaExploracion(Transform padre)
    {
        var go=new GameObject("Bruma de exploración"){layer=padre.gameObject.layer};
        go.transform.SetParent(padre,false);
        go.AddComponent<MeshFilter>().sharedMesh=capas;
        renderer=go.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        renderer.sharedMaterial=ceniza;
    }

    public void Ocultar()
    {
        avance=1;
        renderer.enabled=false;
    }

    public void Actualizar(Nodo nodo,bool misterio,float dt,bool helado,bool destinoDirecto)
    {
        if (misterio) avance=0;
        else avance=Mathf.Min(1,avance+dt/Duracion);
        renderer.enabled=Activa;
        if (!Activa) return;
        var t=renderer.transform;
        var s=t.parent.lossyScale;
        if(Mathf.Min(s.x,s.y,s.z)<.0001f) {renderer.enabled=false;return;}
        t.SetPositionAndRotation(nodo.transform.position,Quaternion.identity);
        t.localScale=new Vector3(1/s.z,1/s.y,1/s.x)*BarricadaBosque.FactorAdornos;
        datos.SetFloat(Apertura,avance);
        datos.SetFloat(BarricadaBosque.DestinoDirecto,misterio && destinoDirecto ? 1 : 0);
        datos.SetFloat(BarricadaBosque.NieveNodo,helado ? 1 : 0);
        renderer.SetPropertyBlock(datos);
    }

    static Mesh CrearCapas()
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector3>();
        var indices=new List<int>();
        void Cuadro(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float id)
        {
            int k=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            uv.Add(new Vector3(-1,-1,id));uv.Add(new Vector3(1,-1,id));
            uv.Add(new Vector3(1,1,id));uv.Add(new Vector3(-1,1,id));
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        // Ramas delgadas entre planos de niebla, con extremos afinados.
        void Rama(Vector3 a,Vector3 b,float grosor,float punta)
        {
            var eje=(b-a).normalized;
            var v=new Vector3(eje.y,-eje.x,0);
            Cuadro(a-v*grosor,a+v*grosor,b+v*punta,b-v*punta,-1);
        }
        void Ramas(float lado,float altura,float z)
        {
            Vector3 P(float x,float y)=>new Vector3(lado*x,y*altura-.1f,z);
            Rama(P(.7f,0),P(.81f,.33f),.049f,.024f);
            Rama(P(.81f,.33f),P(.79f,.51f),.026f,.014f);
            Rama(P(.79f,.51f),P(.91f,.72f),.015f,.001f);
            Rama(P(.81f,.33f),P(.99f,.45f),.022f,.011f);
            Rama(P(.99f,.45f),P(1.06f,.6f),.012f,.001f);
            Rama(P(.99f,.45f),P(1.14f,.48f),.01f,.001f);
            Rama(P(.79f,.51f),P(.68f,.61f),.014f,.005f);
            Rama(P(.68f,.61f),P(.67f,.72f),.006f,.001f);
        }
        // Secciones cerradas a lo largo de la curva, con cantos redondeados.
        void Interrogacion()
        {
            const int lados=16;
            void Anillo(Vector3 centro,Vector3 lateral,float radio,float fondo,bool primero)
            {
                int inicio=vertices.Count;
                for(int j=0;j<lados;j++)
                {
                    float a=j*(2*Mathf.PI/lados);
                    float Curvar(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.58f);
                    vertices.Add(centro+lateral*(radio*Curvar(Mathf.Cos(a)))+
                        Vector3.forward*(fondo*Curvar(Mathf.Sin(a))));
                    uv.Add(new Vector3(0,0,-2));
                    if(primero) continue;
                    int k=inicio+j,l=inicio+(j+1)%lados;
                    indices.Add(k-lados);indices.Add(l-lados);indices.Add(k);
                    indices.Add(k);indices.Add(l-lados);indices.Add(l);
                }
            }

            void Arco(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float r,float fin,bool inicio=false)
            {
                for(int i=0;i<=12;i++)
                {
                    if(!inicio && i==0)continue;
                    float t=i/12f,s=1-t;
                    var p=s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d;
                    var dir=(s*s*(b-a)+2*s*t*(c-b)+t*t*(d-c)).normalized;
                    var lado=new Vector3(-dir.y,dir.x,0);
                    if(inicio && i==0)
                    {
                        Anillo(p-dir*.038f,lado,0,0,true);
                        Anillo(p-dir*.028f,lado,r*.76f,.029f,false);
                    }
                    Anillo(p,lado,Mathf.Lerp(r,fin,t),.042f,false);
                }
            }
            var a=new Vector2(-.128f,.098f);
            var b=new Vector2(.005f,.234f);
            var c=new Vector2(.143f,.109f);
            var d=new Vector2(-.012f,-.096f);
            Arco(a,new(-.143f,.171f),new(-.079f,.234f),b,.052f,.043f,true);
            Arco(b,new(.093f,.234f),new(.143f,.187f),c,.043f,.057f);
            Arco(c,new(.143f,.012f),new(-.012f,.023f),d,.057f,.029f);
            Anillo(d+Vector2.down*.012f,Vector3.right,.023f,.029f,false);
            Anillo(d+Vector2.down*.018f,Vector3.right,0,0,false);
            for(int i=0;i<=10;i++)
            {
                float aPunto=Mathf.PI*i/10f;
                float r=.056f*Mathf.Sin(aPunto);
                Anillo(new Vector3(d.x,-.225f-.056f*Mathf.Cos(aPunto),0),Vector3.left,r,r*.88f,i==0);
            }
        }
        for(int j=0;j<7;j++)
        {
            float z=.82f-j*.252f;
            if(j==3) Ramas(-1,.86f,z+.06f);
            if(j==4) Ramas(1,.61f,z+.08f);
            if(j==5) Interrogacion();
            float f=1-.55f*z*z,w=1.56f*f,h=.62f*f;
            var p=new Vector3(0,.178f*f,z);
            var x=Vector3.right*w;
            var y=new Vector3(0,h,h*.37f);
            Cuadro(p-x-y,p+x-y,p+x+y,p-x+y,j);
        }
        var m=new Mesh{name="Banco de ceniza",hideFlags=HideFlags.HideAndDontSave};
        m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(indices,0);
        m.RecalculateNormals();
        m.bounds=new Bounds(Vector3.up*.45f,new Vector3(4.5f,2.4f,3.5f));
        return m;
    }
}
