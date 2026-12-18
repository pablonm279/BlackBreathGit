using System;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Paleta de las poses de acción. Los ciclos de reposo son la referencia.
internal sealed class TintaCaballero : AssetPostprocessor
{
    const string Ruta = "Assets/Resources/CaballeroV1/2/a";
    static bool EsAccion(string p) => p==Ruta+"0.png" || p==Ruta+"1.png" || p==Ruta+"2.png";

    void OnPostprocessTexture(Texture2D tex)
    {
        if (!EsAccion(assetPath)) return;
        var pixels=tex.GetPixels32();
        TintaCobre.Aplicar(pixels,tex.width,assetPath==Ruta+"2.png",true);
        tex.SetPixels32(pixels);
    }

    // Actualizar también los tres atlas que Unity ya tenía en caché.
    [InitializeOnLoadMethod]
    static void AlCargar() => EditorApplication.delayCall += Actualizar;
    static void Actualizar()
    {
        const string clave="Library/BlackBreath.TintaCobre.v1";
        if (System.IO.File.Exists(clave)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall+=Actualizar;
            return;
        }
        for(int i=0;i<3;i++) AssetDatabase.ImportAsset(Ruta+i+".png",ImportAssetOptions.ForceUpdate);
        System.IO.File.WriteAllText(clave,"1");
    }
}
#endif

internal static class TintaCobre
{
    static float Peso(float x) => x<=0?0:x>=1?1:x*x*(3-2*x);
    static byte Canal(float x) => (byte)Math.Max(0,Math.Min(255,(int)(x+.5f)));

    internal static void Aplicar(Color32[] salida,int ancho,bool final,bool invertida)
    {
        var src=(Color32[])salida.Clone();
        int alto=src.Length/ancho;
        for(int i=0;i<src.Length;i++)
        {
            var p=src[i];
            if(p.a==0) continue;
            int x=i%ancho,y=i/ancho;
            // En la celda de preparación horizontal, limitar la sombra a la silueta.
            if(final && ancho==2048 && alto==2048)
            {
                int u=x-1362,v=(invertida?alto-1-y:y)-2;
                if(u>=200 && u<270 && v>=218 && v<=280)
                {
                    float borde=v<246?255+(v-224)*.53f:267-(v-246)*.94f;
                    p.a=Canal(p.a*Peso((u-borde+1)/2));
                }
            }
            // Reducir el grano interior respetando las líneas negras y los ribetes.
            float r=0,g=0,b=0,total=0;
            for(int dy=-2;dy<=2;dy++)
            for(int dx=-2;dx<=2;dx++)
            {
                if(x+dx<0 || x+dx>=ancho || y+dy<0 || y+dy>=alto)continue;
                var q=src[i+dx+dy*ancho];
                if(q.a<80)continue;
                int d=Math.Abs(p.r-q.r)+Math.Abs(p.g-q.g)+Math.Abs(p.b-q.b);
                if(d>=186)continue;
                float w=(186-d)*(3-Math.Abs(dx))*(3-Math.Abs(dy));
                total+=w;r+=w*q.r;g+=w*q.g;b+=w*q.b;
            }
            if(total==0)continue;
            r=.13f*p.r+.87f*r/total;g=.13f*p.g+.87f*g/total;b=.13f*p.b+.87f*b/total;
            float acero=Peso((32-r+b)/19)*Peso((g-15)/25);
            float rojo=Peso((r-1.49f*g)/18)*Peso((b-.55f*g)/9)*Peso((r-29)/31);
            float oro=Peso((g-b-6)/20)*Peso((g-44)/40);
            float sombra=Peso((57-g)/39);
            float tono=g+3+(final?3:0);
            float plano=tono+(.5f-(tono/28-(int)(tono/28)))*15;
            r+=acero*(plano+3-r)+rojo*19+oro*12;
            b+=acero*(plano+7-b)-rojo*7-oro*5;
            g+=acero*(plano-g)-rojo*8+oro*3;
            salida[i]=new Color32(Canal(r-6*sombra),Canal(g-5*sombra),Canal(b-4*sombra),p.a);
        }
    }
}
