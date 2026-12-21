using UnityEngine;
using UnityEngine.UI;

// Arco móvil sobre la esfera graduada. Los bordes se desvanecen a lo largo de la normal.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class RelojDeMarcha : MaskableGraphic
{
    internal bool esferaCampania;
    float inicio,meta,valor,velocidad;
    internal void Mostrar(float hora,float duracion){
        if(Mathf.Approximately(inicio,hora)&&Mathf.Approximately(meta,duracion))return;
        inicio=hora;meta=duracion;
        if(!Application.isPlaying || (esferaCampania && (meta<valor || valor==0))) {valor=meta;velocidad=0;}
        SetAllDirty();
    }
    void Update(){
        if(Mathf.Abs(valor-meta)<.005f)return;
        valor=Mathf.SmoothDamp(valor,meta,ref velocidad,.16f,90,Time.unscaledDeltaTime);
        SetVerticesDirty();
    }
    internal static Vector2 Direccion(float horas){
        float a=horas*Mathf.PI/12;
        return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    }
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        var rect=rectTransform.rect;
        float r=Mathf.Min(rect.width,rect.height)*.5f;
        Vector2 c=rect.center;
        // Al mediodía el trazo sigue el borde inferior de la placa sin cambiar de ángulo.
        float Placa(Vector2 dir)=>esferaCampania
            ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.59f,.76f,-dir.y)) : 0;
        // La placa es más ancha que alta. Alejar el trazo de las esquinas del rótulo.
        float BordePlaca(Vector2 dir)=>1.05f+.18f*dir.x*dir.x;
        if(valor<=0 && !esferaCampania)return;
        int pasos=Mathf.Max(8,Mathf.CeilToInt(valor*20));
        var luz=new Color32(255,217,139,255);
        var borde=new Color32(251,176,69,0);
        for(int j=0;valor>0 && j<=pasos;j++){
            float h=inicio+valor*j/pasos;
            Vector2 dir=Direccion(h);
            float placa=Placa(dir);
            Vector2 u=dir*r;
            float radioPlaca=BordePlaca(dir);
            float Radio(float normal)=>Mathf.Lerp(normal,radioPlaca+(normal-.912f)*.20f,placa);
            int n=vh.currentVertCount;
            vh.AddVert(c+u*Radio(.755f),borde,Vector2.zero);
            vh.AddVert(c+u*Radio(.768f),new Color32(209,110,29,118),Vector2.zero);
            vh.AddVert(c+u*Radio(.896f),new Color32(246,163,49,163),Vector2.zero);
            vh.AddVert(c+u*Radio(.901f),luz,Vector2.zero);
            vh.AddVert(c+u*Radio(.924f),luz,Vector2.zero);
            vh.AddVert(c+u*Radio(.935f),borde,Vector2.zero);
            if(j==0)continue;
            for(int i=n;i<n+5;i++){
                vh.AddTriangle(i-6,i,i+1);vh.AddTriangle(i-6,i+1,i-5);
            }
        }
        void Aguja(float hora){
            Vector2 u=Direccion(hora),t=new Vector2(-u.y,u.x);
            float placa=Placa(u);
            float medio=Mathf.Lerp(.892f,BordePlaca(u),placa);
            int n=vh.currentVertCount;
            vh.AddVert(c+u*r*Mathf.Lerp(.973f,BordePlaca(u)+.035f,placa),luz,Vector2.zero);
            vh.AddVert(c+(u*medio+t*.048f)*r,luz,Vector2.zero);
            vh.AddVert(c+u*r*Mathf.Lerp(.795f,BordePlaca(u)-.035f,placa),luz,Vector2.zero);
            vh.AddVert(c+(u*medio-t*.048f)*r,luz,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        Aguja(inicio);
        if(valor>0)Aguja(inicio+valor);
    }
}
