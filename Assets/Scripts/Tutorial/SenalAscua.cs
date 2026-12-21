using UnityEngine;
using UnityEngine.UI;

internal static class SenalAscua
{
    internal static void Vestir(RectTransform r, string recurso, bool azul=false)
    {
        var g=r.GetComponentInChildren<GrabadoAscua>(true);
        if (!g)
        {
            foreach (var a in r.GetComponentsInChildren<Animator>(true)) a.enabled=false;
            foreach (var dibujo in r.GetComponentsInChildren<Graphic>(true)) dibujo.enabled=false;
            var hijo=new GameObject("MarcaAscua",typeof(RectTransform),typeof(GrabadoAscua));
            var rect=(RectTransform)hijo.transform;
            rect.SetParent(r,false);
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            g=hijo.GetComponent<GrabadoAscua>();
            g.raycastTarget=false;
            r.pivot=Vector2.one*.5f;
        }
        if (g.Azul!=azul) { g.Azul=azul; g.SetVerticesDirty(); }
        g.Elegir(recurso);
    }

    internal const float EscalaMarcaNodo = 0.78f;
    internal static float Escala => Mathf.Min(Screen.width/1920f,Screen.height/1080f);
    static void Situar(RectTransform r,string dibujo,Vector2 p,Vector2 tam,float angulo)
    {
        var hijo=r.Find("MarcaAscua");
        if(!hijo) Vestir(r,dibujo);
        else hijo.GetComponent<GrabadoAscua>().Elegir(dibujo);
        r.localScale=Vector3.one;
        r.localRotation=Quaternion.Euler(0,0,angulo);
        float k=Mathf.Max(.001f,Mathf.Abs(r.parent.lossyScale.x));
        r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,tam.x/k);
        r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,tam.y/k);
        r.position=new Vector3(p.x,p.y,r.position.z);
    }
    internal static void Flecha(RectTransform r,Vector2 punta,float angulo,bool nodo=false)
    {
        float rad=angulo*Mathf.Deg2Rad;
        Vector2 dir=new Vector2(Mathf.Cos(rad),Mathf.Sin(rad));
        float avance=AccessibilitySettings.ReduceCameraSway ? 0 : 4*Mathf.Sin(Time.unscaledTime*3.8f);
        float escala = Escala * (nodo ? EscalaMarcaNodo : 1f);
        Situar(r,nodo?"GuiaNodo":"Guia",punta-dir*((46+avance)*escala),new Vector2(76,34)*escala,angulo);
    }
    internal static void Marco(RectTransform r,Rect objetivo,bool nodo)
    {
        Vector2 centro=objetivo.center;
        centro=new Vector2(Mathf.Round(centro.x),Mathf.Round(centro.y));
        Situar(r,nodo?"Rumbo":"Borde",centro,nodo?Vector2.one*106*Escala*EscalaMarcaNodo:objetivo.size+new Vector2(20,16)*Escala,0);
    }
}

// El contorno se traza a escala de pantalla, sin estirar los extremos al cambiar de objetivo.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class GrabadoAscua : MaskableGraphic
{
    internal bool Azul;
    string forma;
    internal void Elegir(string nombre)
    {
        if(forma!=nombre){forma=nombre;SetVerticesDirty();}
        float a=AccessibilitySettings.ReduceFlashes ? 1 : .91f+.09f*Mathf.Sin(Time.unscaledTime*3.8f);
        canvasRenderer.SetAlpha(a);
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float k=SenalAscua.Escala/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x));
        var semiejes=rectTransform.rect.size/(2*k);
        float escalaDibujo = forma is "GuiaNodo" or "Rumbo" ? SenalAscua.EscalaMarcaNodo : 1f;
        void Linea(Vector2 a,Vector2 b,float ancho,Color32 colorLinea)
        {
            var v=(b-a).normalized;
            var n=Vector2.Perpendicular(v)*ancho*.5f;
            a-=v*.38f; b+=v*.38f;
            int i=vh.currentVertCount;
            vh.AddVert((a-n)*k*escalaDibujo,colorLinea,Vector2.zero);
            vh.AddVert((a+n)*k*escalaDibujo,colorLinea,Vector2.zero);
            vh.AddVert((b+n)*k*escalaDibujo,colorLinea,Vector2.zero);
            vh.AddVert((b-n)*k*escalaDibujo,colorLinea,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        for(int capa=0;capa<3;capa++)
        {
            var c=capa==0?new Color32(39,12,4,245):capa==1?new Color32(255,100,25,255):new Color32(255,223,146,255);
            if (Azul)
                c=capa==0?new Color32(7,24,43,245):capa==1?new Color32(55,157,239,255):new Color32(187,231,255,255);
            float g=capa==0?7:capa==1?4:1.5f;
            if(forma is "Guia" or "GuiaNodo")
            {
                var pico=new Vector2(33,0);
                Linea(new Vector2(-23,0),pico,g+1,c);
                for(int s=-1;s<=1;s+=2)
                {
                    Linea(new Vector2(15,s*12),pico,g+1,c);
                    Linea(new Vector2(-35,0),new Vector2(-28,s*6),g,c);
                    Linea(new Vector2(-28,s*6),new Vector2(-21,0),g,c);
                }
            }
            else if(forma=="Rumbo")
            {
                Vector2 Punto(float i)=>new Vector2(Mathf.Cos(i*Mathf.PI/48),Mathf.Sin(i*Mathf.PI/48))*46;
                for(int j=0;j<96;j++)if(j%24>1&&j%24<22)Linea(Punto(j),Punto(j+1),g,c);
                for(int j=0;j<96;j+=24)Linea(Punto(j)*.90f,Punto(j)*1.12f,g,c);
            }
            else
            {
                for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
                {
                    var p=new Vector2(sx*semiejes.x,sy*semiejes.y);
                    Linea(p,p-Vector2.right*(sx*Mathf.Min(26,semiejes.x*.8f)),g,c);
                    Linea(p,p-Vector2.up*(sy*Mathf.Min(22,semiejes.y*.8f)),g,c);
                }
            }
        }
    }
}

