using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Siluetas del Paso. Una malla dinamica, sin colliders ni azar de combate.
public sealed class VidaPaso
{
    readonly List<Vector3> puntos = new List<Vector3>(6000);
    readonly List<Color32> colores = new List<Color32>(6000);
    readonly List<int> indices = new List<int>(9000);
    readonly MaterialPropertyBlock bloque = new MaterialPropertyBlock();
    readonly Mesh mesh;
    readonly Material tinta;
    readonly MeshRenderer capa;
    readonly MeshRenderer fondo;

    readonly string sitio;
    readonly System.Random azar = new System.Random();
    float vuelo, alud, t, fuerza, ancho;
    Vector3 ojo, esquina, dx, dy, basePlano, ejeX, ejeY;
    static readonly Color32 tintaFria = new Color32(18,23,39,255);
    static readonly Color32 escarcha = new Color32(158,182,209,255);
    static readonly Color32 nieve = new Color32(210,225,234,255);

    public VidaPaso(Transform padre, MeshRenderer baseFondo)
    {
        fondo = baseFondo;
        sitio = fondo.sharedMaterial.mainTexture.name;
        vuelo = azar.Next(22,56);
        alud = azar.Next(5,14);
        var shader = Resources.Load<Shader>("Glain/Siluetas");
        if (!shader || !shader.isSupported) return;
        tinta = new Material(shader) { hideFlags = HideFlags.DontSave };
        mesh = new Mesh { name = "Trazos del Paso", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        var go = new GameObject("Orillas de Paso",typeof(MeshFilter),typeof(MeshRenderer));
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

    // El encuadre solo se calcula al entrar o cambiar de aspecto. La camara puede
    // atravesar el espacio entre capas sin arrastrar los bordes de la imagen.
    void Plano(float distancia)
    {
        Transform tr=capa.transform;
        esquina=tr.InverseTransformPoint(Vector3.LerpUnclamped(ojo,basePlano,distancia));
        dx=tr.InverseTransformVector(ejeX*distancia);
        dy=tr.InverseTransformVector(ejeY*distancia);
    }

    public void Dibujar(Camera cam,float reloj,float intensidad,float calidad)
    {
        if(!capa) return;
        capa.enabled=cam && fondo && fondo.enabled && intensidad>0;
        if(!capa.enabled) return;
        t=reloj;
        fuerza=.72f*(.81f+.28f*Sin(t*1.4f)+.18f*Sin(t*.65f));
        if(!Approximately(ancho,540*cam.aspect))
        {
            ancho=540*cam.aspect;
            ojo=cam.transform.position;
            float z=Vector3.Dot(fondo.transform.position-ojo,cam.transform.forward);
            basePlano=cam.ViewportToWorldPoint(new Vector3(0,0,z));
            ejeX=(cam.ViewportToWorldPoint(new Vector3(1,0,z))-basePlano)/ancho;
            ejeY=(cam.ViewportToWorldPoint(new Vector3(0,1,z))-basePlano)/540;
        }
        fondo.GetPropertyBlock(bloque);
        var color=bloque.GetColor("_Color");
        if(color.a==0) color=Color.white;
        color.a=Clamp01(intensidad);
        tinta.SetColor("_Tinte",color);
        puntos.Clear(); colores.Clear(); indices.Clear();
        Plano(.95f);
        Aguilas();
        Plano(.83f);
        Borrasca(0,calidad);
        Plano(.64f);
        if(sitio=="Glaciar" || sitio=="KaleTav")
            NieveDeCornisa(sitio=="Glaciar"?ancho:0,sitio=="Glaciar"?-1:1);
        Plano(.59f);
        if(sitio=="KaleTav") Ofrenda(54,9,113);
        if(sitio=="Aurora") Ofrenda(ancho-52,23,107);
        Borrasca(1,calidad);
        mesh.Clear();
        mesh.SetVertices(puntos); mesh.SetColors(colores); mesh.SetTriangles(indices,0,true);
    }

    void NieveDeCornisa(float x,float lado)
    {
        // La nieve se desprende en grupos al pasar una rafaga.
        float edad=t-alud;
        if(edad<0) return;
        if(edad>2.5f) { alud=t+azar.Next(12,26); return; }
        for(int j=0;j<72;j++)
        {
            float r=Semilla(301+j), f=(edad-Semilla(101+j)*.7f)/1.65f;
            if(f<0 || f>1) continue;
            Vector2 p=new Vector2(x+lado*(19+70*r)-f*(45+70*r),501+r*29-163*f*f);
            Trazo(p,p+new Vector2(2,3+7*f),(.7f+2*r)*(1-f),0,new Color32(215,232,250,(byte)(214*(1-f))));
        }
    }

    void Ofrenda(float x,float y,float h)
    {
        Vector2 pie=new Vector2(x,y-44), punta=new Vector2(x+7,y+h);
        Trazo(pie,punta,8,4,tintaFria);
        Trazo(pie+Vector2.left*3,punta,3,0,new Color32(88,66,66,255));
        Vector2 a=punta+new Vector2(-35,-18), b=punta+new Vector2(25,-11);
        Trazo(a,b,4,3,tintaFria); Trazo(a+Vector2.up*3,b+Vector2.up*3,1.5f,1,escarcha);
        for(int j=0;j<3;j++)
        {
            Vector2 nudo=Vector2.Lerp(a,b,.1f+j*.21f);
            float ang=-.35f+fuerza*.24f*Sin(t*3.1f+j*.7f);
            Vector2 d=new Vector2(Sin(ang),-Cos(ang));
            Vector2 joya=nudo+d*(22+j*7);
            Trazo(nudo,joya,.9f,.7f,tintaFria);
            Vector2 anterior=joya-d*5;
            for(int k=1;k<=10;k++)
            {
                float r=k*PI*.2f;
                Vector2 q=joya-d*(Cos(r)*5)+new Vector2(d.y,-d.x)*Sin(r)*4;
                Trazo(anterior,q,1.5f,1.5f,tintaFria);
                Trazo(anterior,q,.8f,.8f,new Color32(222,192,141,255));
                anterior=q;
            }
            Trazo(joya+d*4,joya+d*(14+j*2),2.5f,0,nieve);
        }
        for(int j=0;j<2;j++)
        {
            Vector2 origen=punta-Vector2.up*(4+j*5), anterior=origen;
            for(int k=1;k<=14;k++)
            {
                float f=k/14f;
                float onda=Sin(t*5-f*11+j)+.32f*Sin(t*8-f*14);
                Vector2 q=origen+new Vector2(-f*(57+j*19),f*(onda*7*fuerza-12-j*9));
                Trazo(anterior,q,4*(1.09f-f),4*(1-f),new Color32((byte)(116+31*onda),30,50,255));
                anterior=q;
            }
        }
    }
    void Aguilas()
    {
        float f=(t-vuelo)/10f;
        if(f<0) return;
        if(f>=1) { vuelo=t+azar.Next(45,91); return; }
        for(int j=0;j<3;j++)
        {
            Vector2 p=new Vector2(ancho+52+44*j-f*(ancho+208),457+j*14+Sin(t*.94f+j)*11);
            float a=.33f+.72f*Sin(t*7+j)*Max(0,Sin(t*1.8f+j));
            float r=14-2*j;
            Trazo(p+Vector2.right*6,p-Vector2.right*6,1.6f,.35f,tintaFria);
            for(int lado=-1;lado<=1;lado+=2)
            {
                Vector2 c=p+new Vector2(lado*.54f,a*.59f)*r;
                Trazo(p,c,1.1f,1.8f,tintaFria);
                Trazo(c,p+new Vector2(lado,a*.78f-.27f)*r,1.9f,0,tintaFria);
            }
        }
    }

    void Borrasca(int plano,float calidad)
    {
        if(sitio=="KaleTav") return;
        int total=RoundToInt(80*calidad*ancho/960);
        for(int i=0;i<total;i++)
        {
            float r=Semilla(i+plano*81+23);
            float v=(plano==0?86:181)*(1+r);
            float paso=t*v-13*Sin(t*1.4f);
            float x=Repeat(Semilla(i+16)*(ancho+200)-paso,ancho+200)-90;
            float y=plano==0?343+41*Semilla(i+17):42+96*Semilla(i+29);
            y+=7*Sin(x*.014f+t*2+r);
            float fade=Clamp01((fuerza-.32f)*1.4f)*(.5f+.5f*Sin(i+t*2.4f));
            Vector2 p=new Vector2(x,y);
            Trazo(p,p+new Vector2(9+32*r,Sin(x*.01f+t)*2),.55f+r*.58f,0,
                new Color32(222,240,255,(byte)(fade*(plano==0?100:72))));
        }
    }
}
