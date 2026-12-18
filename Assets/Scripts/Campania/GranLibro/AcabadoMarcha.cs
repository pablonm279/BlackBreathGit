using UnityEngine;
using UnityEngine.UI;

internal static class AcabadoMarcha
{
    static Sprite esfera,sello,marcoRetrato;

    // Fondos renderizados por el prototipo a 3840 px, sin etiquetas ni controles.
    internal static void Banda(Image fondo,bool superior){
        fondo.sprite=LibroUI.Arte(superior?"FranjaAlta":"FranjaBaja");
        fondo.type=Image.Type.Simple;
        fondo.color=Color.white;
    }

    internal static Sprite Marco(){
        if(marcoRetrato)return marcoRetrato;
        const int w=368,h=408;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        var pix=new Color32[w*h];
        for(int i=0;i<w;i++)for(int j=0;j<h;j++){
            float x=Mathf.Min(i,w-1-i),y=h-1-j;
            float d=Mathf.Min(x,Mathf.Min(j,y));
            if(x<59 && y<59)d=59-Mathf.Sqrt((x-59)*(x-59)+(y-59)*(y-59));
            if(d<0||d>19)continue;
            pix[i+j*w]=(d>3&&d<8)||(d>14&&d<17)?
                Color.Lerp(new Color32(107,75,42,255),new Color32(222,170,90,255),.42f+.4f*Mathf.Cos((i+j)*.018f)):
                new Color32(26,16,10,239);
        }
        tex.SetPixels32(pix);tex.Apply(true,true);
        return marcoRetrato=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    // Escalas estáticas con mipmaps. El arco de tiempo se actualiza por separado.
    internal static Sprite Disco(bool horas){
        var previo=horas?esfera:sello;
        if(previo)return previo;
        // El PNG conserva la esfera procedural de 1024 px; no recalcular
        // el millón de píxeles en la primera apertura interactiva.
        if(horas){
            esfera=Resources.Load<Sprite>("Descanso/Esfera24Horas");
            if(esfera)return esfera;
        }
        int n=horas?1024:320;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){name=horas?"Esfera de 24 horas":"Engaste",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        var pix=new Color32[n*n];
        Color luz=new Color32(239,192,113,255),sombra=new Color32(118,81,44,255);
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float x=((i+.5f)/n-.5f)*400,y=((j+.5f)/n-.5f)*400;
            float r=Mathf.Sqrt(x*x+y*y);
            if(r>199)continue;
            float a=Mathf.Atan2(x,y);
            Color c=Color.Lerp(new Color32(49,35,23,255),new Color32(17,14,12,255),Mathf.Clamp01(r/166));
            Color oro=Color.Lerp(sombra,luz,.5f+.44f*Mathf.Cos(2*a+.55f));
            if(horas){
                if(r>152 && r<185)c=Mathf.Abs(a)<Mathf.PI*.5f?new Color32(38,42,44,255):new Color32(66,45,26,255);
                if(Mathf.Abs(r-195)<1.4f||Mathf.Abs(r-190)<.6f||Mathf.Abs(r-185)<.75f||Mathf.Abs(r-152)<.85f)c=oro;
                if(Mathf.Abs(r-147)<.6f||Mathf.Abs(r-109)<.75f||Mathf.Abs(r-104)<.45f)c=sombra;
                if(r>156 && r<182){
                    float f=a*48/Mathf.PI;int tick=Mathf.RoundToInt(f);
                    bool hora=tick%4==0,mayor=tick%12==0;
                    if(Mathf.Abs(f-tick)*r*.06545f<(mayor?1.6f:hora?1:.6f)&&r>(mayor?158:hora?167:176))c=hora?luz:oro;
                }
            }else{
                if(r>185)c=Color.clear;
                else if(Mathf.Abs(r-180)<3||Mathf.Abs(r-161)<2)c=oro;
                else if(r>161)c=new Color32(32,21,13,255);
                if(Mathf.Abs(x)+Mathf.Abs(Mathf.Abs(y)-180)<19)c=luz;
            }
            if(r>197)c.a=0;
            pix[j*n+i]=c;
        }
        tex.SetPixels32(pix);tex.Apply(true,true);
        var s=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        if(horas)esfera=s;else sello=s;
        return s;
    }
}
