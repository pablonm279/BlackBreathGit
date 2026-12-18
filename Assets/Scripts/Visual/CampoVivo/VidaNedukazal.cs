using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Detalles de la boveda. Una malla dinamica, sin colliders ni azar de combate.
public sealed class VidaNedukazal
{
    readonly List<Vector3> puntos = new List<Vector3>(1600);
    readonly List<Color32> colores = new List<Color32>(1600);
    readonly List<int> indices = new List<int>(2400);
    readonly MaterialPropertyBlock bloque = new MaterialPropertyBlock();
    readonly Mesh mesh;
    readonly Material tinta;
    readonly MeshRenderer capa;
    readonly MeshRenderer fondo;


    readonly int sala;
    readonly System.Random azar = new System.Random();
    float vuelo, t;
    Vector3 ojo, esquina, dx, dy;
    static readonly Color32 oscuro = new Color32(9,14,19,240);
    static readonly Color32 piedra = new Color32(27,36,43,255);
    static readonly Color32 canto = new Color32(48,60,66,235);
    static readonly Color32 agua = new Color32(135,167,179,145);

    public VidaNedukazal(Transform padre, MeshRenderer baseFondo)
    {
        fondo = baseFondo;
        sala = RoundToInt(fondo.sharedMaterial.GetFloat("_Sitio"));
        vuelo = azar.Next(24,51);
        var shader = Resources.Load<Shader>("Glain/Siluetas");
        if (!shader || !shader.isSupported) return;
        tinta = new Material(shader) { hideFlags = HideFlags.DontSave };
        mesh = new Mesh { name = "Restos de la boveda", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        var go = new GameObject("Galeria de Nedukazal",typeof(MeshFilter),typeof(MeshRenderer));
        go.layer = fondo.gameObject.layer;
        go.transform.SetParent(padre,false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        capa = go.GetComponent<MeshRenderer>();
        capa.sharedMaterial = tinta;
        capa.shadowCastingMode = ShadowCastingMode.Off;
        capa.receiveShadows = false;
        capa.sortingOrder = -45;

    }

    public void Liberar()
    {
        if (!capa) return;
        capa.enabled=false;
        if (Application.isPlaying)
        {
            Object.Destroy(capa.gameObject); Object.Destroy(mesh); Object.Destroy(tinta);
        }
        else
        {
            Object.DestroyImmediate(capa.gameObject); Object.DestroyImmediate(mesh); Object.DestroyImmediate(tinta);
        }
    }

    void Punto(Vector2 p, Color32 c)
    {
        puntos.Add(esquina+dx*p.x+dy*p.y); colores.Add(c);
    }

    void Trazo(Vector2 a,Vector2 b,float inicio,float fin,Color32 c)
    {
        Vector2 n = new Vector2(a.y-b.y,b.x-a.x).normalized;
        int i = puntos.Count;
        Punto(a-n*inicio,c); Punto(a+n*inicio,c); Punto(b+n*fin,c); Punto(b-n*fin,c);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        if (fin>0) { indices.Add(i); indices.Add(i+2); indices.Add(i+3); }
    }

    static float Semilla(int i) => Repeat(Sin(i*71.33f)*761.7f,1);

    // Coordenadas de la ilustracion original, con origen arriba a la izquierda.
    // Cada plano se proyecta desde la posicion de reposo, nunca desde la camara actual.
    void Plano(float distancia)
    {
        var m=fondo.sharedMaterial;
        var escala=m.mainTextureScale;
        var uv=m.mainTextureOffset;
        if(bloque.HasVector("_MainTex_ST"))
        {
            var st=bloque.GetVector("_MainTex_ST");
            escala=new Vector2(st.x,st.y);
            uv=new Vector2(st.z,st.w);
        }
        var matriz=capa.transform.worldToLocalMatrix*fondo.transform.localToWorldMatrix;
        ojo=matriz.MultiplyPoint3x4(m.GetVector("_Ojo"));
        var inicio=matriz.MultiplyPoint3x4(new Vector3(-uv.x/escala.x-.5f,(1-uv.y)/escala.y-.5f,0));
        esquina=Vector3.LerpUnclamped(ojo,inicio,distancia);
        dx=matriz.MultiplyVector(Vector3.right)*(distancia/(1672*escala.x));
        dy=matriz.MultiplyVector(Vector3.down)*(distancia/(941*escala.y));
    }

    void Cara(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
    {
        int n=puntos.Count;
        puntos.Add(a); puntos.Add(b); puntos.Add(c); puntos.Add(d);
        for(int k=0;k<4;k++) colores.Add(color);
        indices.Add(n); indices.Add(n+1); indices.Add(n+2);
        indices.Add(n); indices.Add(n+2); indices.Add(n+3);
    }

    void Sillar(float x,float y,float w,float h)
    {
        Vector3 a=esquina+x*dx+y*dy;
        Vector3 b=a+dx*w+dy*(w*.055f);
        Vector3 c=b-dy*h-dx*(w*.09f);
        Vector3 d=a-dy*(h*.86f)+dx*(w*.07f);
        Vector3 fondoRoca=(a-ojo)*.012f+dx*(w*.28f)-dy*(w*.18f);
        Cara(b,b+fondoRoca,c+fondoRoca,c,oscuro);
        Cara(c,d,d+fondoRoca,c+fondoRoca,canto);
        Cara(a,b,c,d,piedra);
        Cara(a,b,b-dy*1.7f,a-dy*1.7f,oscuro);
    }

    void Derrumbe(float x,float y,float escala)
    {
        for(int i=0;i<12;i++)
        {
            float u=Semilla(i+17);
            float w=escala*(5+34*Semilla(i+2))*(1-.64f*u);
            Sillar(x+u*145*escala,y+Semilla(i+51)*12*escala,w,w*(.25f+.7f*Semilla(i+7)));
        }
    }

    // Retazos sujetos a un aro de bronce o al dintel.
    void Jiron(float x,float y,float largo,float ancho)
    {
        for(int j=0;j<3;j++)
        {
            Vector2 p=new Vector2(x+j*ancho*.55f,y);
            float fase=x+j*.28f;
            for(int k=1;k<=10;k++)
            {
                float f=k*.1f;
                float viento=Sin(2*t+fase-4*f)+.43f*Sin(3.7f*t-6*f);
                var q=new Vector2(x+j*ancho*.55f+largo*f*f*(.11f*viento+.09f),
                    y+largo*f*(1-.16f*j-.026f*viento));
                byte tono=(byte)(37+9*Sin(fase+3*f+t*2)+j*4);
                Trazo(p,q,ancho*.35f*(1-f*.76f),k==10?0:ancho*.35f*(1-f*.76f),
                    new Color32(tono,(byte)(tono-3),(byte)(tono-7),230));
                p=q;
            }
        }
    }

    void Goteo(float x,float y,float piso,float periodo)
    {
        float edad=Repeat(t+x*.013f,periodo);
        float f=edad/.78f;
        if(f<1)
        {
            var a=new Vector2(x,Lerp(y,piso,f*f));
            Trazo(a,a-Vector2.up*(2+f*13),1.25f,0,agua);
        }
        else if(edad<1.37f)
        {
            float r=(edad-.78f)/.59f;
            for(int k=0;k<16;k++)
            {
                float ang=k*PI/8;
                var a=new Vector2(x+Cos(ang)*r*24,piso+Sin(ang)*r*4);
                ang+=PI/8;
                var b=new Vector2(x+Cos(ang)*r*24,piso+Sin(ang)*r*4);
                Trazo(a,b,1-r,1-r,agua);
            }
        }
    }

    void Caida(float x,float piso,int cantidad)
    {
        for(int j=0;j<cantidad;j++)
        {
            float f=Repeat(t+1.4f*Semilla(j+3),16.7f);
            if(f>1.6f) continue;
            float y=f<1 ? piso*f*f : piso-17*Abs(Sin((f-1)*10))*(1.6f-f);
            float w=(1+4*Semilla(j+7))*Clamp01((1.6f-f)*6);
            Sillar(x+Semilla(j+45)*88+f*6,y,w,w*.74f);
        }
    }

    void Murcielagos()
    {
        float edad=t-vuelo;
        if(edad<0) return;
        if(edad>6) { vuelo=t+azar.Next(52,96); return; }
        for(int j=0;j<4;j++)
        {
            float x=edad*360-120-j*66;
            float y=99+55*Semilla(j+6)+19*Sin(edad*2+j);
            float ala=8*Sin(edad*21+j*2);
            var p=new Vector2(x,y);
            for(int lado=-1;lado<=1;lado+=2)
            {
                var q=p+new Vector2(6*lado,ala-3);
                Trazo(p,q,2,1.6f,oscuro);
                Trazo(q,p+new Vector2(13*lado,ala*1.32f),1.6f,0,oscuro);
            }
        }
    }

    public void Dibujar(float reloj,float intensidad,float calidad)
    {
        if(!capa) return;
        capa.enabled=fondo && fondo.enabled && intensidad>0;
        if(!capa.enabled) return;
        t=reloj;
        fondo.GetPropertyBlock(bloque);
        var color=bloque.GetColor("_Color");
        if(color.a==0) color=Color.white;
        color.a=Clamp01(intensidad);
        tinta.SetColor("_Tinte",color);
        puntos.Clear(); colores.Clear(); indices.Clear();
        Plano(.985f);
        if(sala!=1) Murcielagos();
        switch(sala)
        {
            case 0:
                Jiron(317,184,86,12);
                Goteo(1090,6,350,4.7f);
                break;
            case 1:
                Caida(1325,331,RoundToInt(17*calidad));
                // Dedos que tantean el borde durante la Masacre.
                for(int j=0;j<3;j++)
                {
                    float f=Repeat(t+j*5,14);
                    if(f>3) continue;
                    float h=Sin(f*PI/3);
                    for(int k=0;k<4;k++)
                    {
                        var a=new Vector2(950+j*116+k*4,348-j*5);
                        var b=a+new Vector2(2,-h*(15-Abs(k-2)*3));
                        Trazo(a,b,2.8f,1.7f,oscuro);
                        Trazo(b,b+new Vector2(4,h*5),1.7f,0,oscuro);
                    }
                }
                break;
            case 2:
                Caida(330,286,RoundToInt(11*calidad));
                Goteo(550,3,338,6.1f);
                break;
            case 3:
                Jiron(1013,130,57,9);
                Goteo(901,157,309,3.2f);
                Goteo(912,157,310,5.1f);
                break;
            case 4:
                Jiron(1203,184,91,14);
                Caida(1326,324,RoundToInt(8*calidad));
                break;
        }
        Plano(.86f);
        Derrumbe(sala==3?109:1360,357,.84f);
        if(calidad>.65f) Derrumbe(sala==3?1425:174,344,.55f);
        Plano(.68f);
        Derrumbe(sala%2==0?1430:86,823,1.45f);
        mesh.Clear();
        mesh.SetVertices(puntos); mesh.SetColors(colores); mesh.SetTriangles(indices,0,true);
    }
}
