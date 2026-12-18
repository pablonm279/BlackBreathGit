using UnityEngine;
using UnityEngine.UI;

// Arco móvil sobre la esfera graduada. Los bordes se desvanecen a lo largo de la normal.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class RelojDeMarcha : MaskableGraphic
{
    float inicio,meta,valor,velocidad;
    internal void Mostrar(float hora,float duracion){
        if(Mathf.Approximately(inicio,hora)&&Mathf.Approximately(meta,duracion))return;
        inicio=hora;meta=duracion;
        if(!Application.isPlaying)valor=meta;
        SetAllDirty();
    }
    void Update(){
        if(Mathf.Abs(valor-meta)<.005f)return;
        valor=Mathf.SmoothDamp(valor,meta,ref velocidad,.16f,90,Time.unscaledDeltaTime);
        SetVerticesDirty();
    }
    static Vector2 Direccion(float horas){
        float a=horas*Mathf.PI/12;
        return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    }
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        var rect=rectTransform.rect;
        float r=Mathf.Min(rect.width,rect.height)*.5f;
        Vector2 c=rect.center;
        if(valor<=0)return;
        int pasos=Mathf.Max(8,Mathf.CeilToInt(valor*20));
        var luz=new Color32(255,217,139,255);
        var borde=new Color32(251,176,69,0);
        for(int j=0;j<=pasos;j++){
            Vector2 u=Direccion(inicio+valor*j/pasos)*r;
            int n=vh.currentVertCount;
            vh.AddVert(c+u*.755f,borde,Vector2.zero);
            vh.AddVert(c+u*.768f,new Color32(209,110,29,118),Vector2.zero);
            vh.AddVert(c+u*.896f,new Color32(246,163,49,163),Vector2.zero);
            vh.AddVert(c+u*.901f,luz,Vector2.zero);
            vh.AddVert(c+u*.924f,luz,Vector2.zero);
            vh.AddVert(c+u*.935f,borde,Vector2.zero);
            if(j==0)continue;
            for(int i=n;i<n+5;i++){
                vh.AddTriangle(i-6,i,i+1);vh.AddTriangle(i-6,i+1,i-5);
            }
        }
        void Aguja(float hora){
            Vector2 u=Direccion(hora),t=new Vector2(-u.y,u.x);
            int n=vh.currentVertCount;
            vh.AddVert(c+u*r*.973f,luz,Vector2.zero);
            vh.AddVert(c+(u*.892f+t*.048f)*r,luz,Vector2.zero);
            vh.AddVert(c+u*r*.795f,luz,Vector2.zero);
            vh.AddVert(c+(u*.892f-t*.048f)*r,luz,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        Aguja(inicio);Aguja(inicio+valor);
    }
}
