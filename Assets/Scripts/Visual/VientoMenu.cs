using UnityEngine;
using UnityEngine.UI;

// Una sola malla para todos los elementos pequeños. Coordenadas en el lienzo del artista.
public sealed class VientoMenu : Graphic
{
    float t, rafaga, vuelo, hojas, aves, polvo, aliento;
    public void Animar(float tiempo,float r,float v,float h,float a,float p,float humo)
    {
        t=tiempo; rafaga=r; vuelo=v; hojas=h; aves=a; polvo=p; aliento=humo;
        SetVerticesDirty();
    }

    static void Tri(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color color)
    {
        int k=vh.currentVertCount;
        vh.AddVert(a,color,Vector2.zero);
        vh.AddVert(b,color,Vector2.zero);
        vh.AddVert(c,color,Vector2.zero);
        vh.AddTriangle(k,k+1,k+2);
    }

    static void Mota(VertexHelper vh,Vector2 p,float radio,Color color)
    {
        int k=vh.currentVertCount;
        vh.AddVert(p,color,Vector2.zero);
        color.a=0;
        vh.AddVert(p+Vector2.up*radio,color,Vector2.zero);
        vh.AddVert(p+Vector2.right*radio,color,Vector2.zero);
        vh.AddVert(p-Vector2.up*radio,color,Vector2.zero);
        vh.AddVert(p-Vector2.right*radio,color,Vector2.zero);
        for(int j=0;j<4;j++) vh.AddTriangle(k,k+1+j,k+1+(j+1)%4);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float densidad=VisualPolishRuntime.ResolveQualityAmountMultiplier(.35f);
        int motas=AccessibilitySettings.ReduceFlashes||polvo<=0?0:Mathf.RoundToInt(76*densidad);
        int humo=aliento>0?Mathf.RoundToInt(32*densidad):0;
        int cantidadHojas=Mathf.RoundToInt(10*densidad);
        for(int j=0;j<Mathf.Max(motas,humo);j++)
        {
            float k=j*13.741f;
            float f=Mathf.Repeat(j*.618f+t*(.022f+.009f*Mathf.Sin(k)),1);
            float y=-540+Mathf.Repeat(j*173,690)+36*Mathf.Sin(k+t*.65f);
            float a=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.83f+k)),2)*polvo;
            if(j<motas) Mota(vh,new Vector2(2200*f-1100,y),2.7f+1.2f*Mathf.Sin(j),new Color(1,.77f,.42f,a*.7f));
            if(j<humo)
            {
                float u=Mathf.Repeat(j*.37f+t*.13f,1);
                Mota(vh,new Vector2((j%2==0?1:-1)*(940-j*16)*(1-.39f*u)+16*Mathf.Sin(k+t*2),
                    -580+u*330),4,new Color(.015f,.035f,.028f,aliento*Mathf.Sin(u*Mathf.PI)));
            }
        }
        if(rafaga>0 && hojas>0)
        for(int j=0;j<cantidadHojas;j++)
        {
            float u=rafaga*1.47f-j*.049f;
            if(u<=0 || u>=1) continue;
            float giro=t*(4+j*.23f)+j*7.17f;
            var p=new Vector2(-1110+2220*u,-380+23*j+95*Mathf.Sin(u*5+j*.9f)+23*Mathf.Sin(giro));
            var eje=new Vector2(Mathf.Cos(giro),Mathf.Sin(giro))*(6+j*.73f);
            var ancho=new Vector2(-eje.y,eje.x)*(.34f*Mathf.Cos(giro*.71f));
            var color=new Color(.49f,.31f,.11f,hojas*.87f);
            Tri(vh,p-eje,p+ancho,p+eje,color);
            Tri(vh,p-eje,p-ancho,p+eje,new Color(.22f,.13f,.05f,color.a));
        }
        if(vuelo>0 && aves>0)
        for(int j=0;j<7;j++)
        {
            float u=vuelo*1.25f-j*.039f;
            if(u<=0 || u>=1) continue;
            float v=1-u;
            float fase=t*(10+j*.52f)+j*1.5f;
            var p=new Vector2(550-1530*v*v+v*80*Mathf.Sin(j*3.7f),
                230-v*v*378+94*Mathf.Sin(u*3.14f)+v*56*Mathf.Cos(j*2.45f)+4*Mathf.Sin(fase));
            float s=2+v*v*26;
            float batir=Mathf.Sin(fase)*(.52f+.38f*Mathf.Sin(2*t+j));
            var tinta=new Color(.058f,.065f,.062f,aves*.87f*Mathf.Clamp01(9*u)*Mathf.Clamp01(6*v));
            Tri(vh,p+new Vector2(0,s*.25f),p-new Vector2(s*.16f,s*.3f),p+new Vector2(s*.16f,-s*.3f),tinta);
            for(int lado=-1;lado<=1;lado+=2)
            {
                var codo=p+new Vector2(lado*.46f,.18f+batir*.52f)*s;
                var punta=p+new Vector2(lado*.98f,batir)*s;
                Tri(vh,p-Vector2.up*.17f*s,p+Vector2.up*.09f*s,codo,tinta);
                Tri(vh,p-Vector2.up*.17f*s,codo,codo-Vector2.up*.23f*s,tinta);
                Tri(vh,codo,codo-Vector2.up*.23f*s,punta,tinta);
            }
        }
    }
}
