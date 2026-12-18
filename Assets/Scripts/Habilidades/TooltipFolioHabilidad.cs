using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentación de tooltips de habilidades. Se conserva un único TMP con los
// mismos enlaces y sprites para no perder hover, foco ni alternancia con Y.
internal sealed class TooltipFolioHabilidad : MonoBehaviour
{
    const string NombrePlaca="Folio de Ascua · habilidades";
    static readonly Color32 Papel=new(38,30,32,255);
    static readonly Color32 Linea=new(137,99,62,255);
    static readonly Color32 Marfil=new(252,241,223,255);
    static readonly Regex Colores=new(@"<color=#(?<hex>[0-9a-f]{6})(?<alpha>[0-9a-f]{2})?>",
        RegexOptions.IgnoreCase|RegexOptions.Compiled);
    static readonly Dictionary<string,string> Tintas=new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,string> Paleta=new(StringComparer.OrdinalIgnoreCase){
        {"5dade2","FFF0DA"},{"44d3ec","E1BB87"},{"c2b08f","E1BB87"},{"ffffff","FCF1DF"},
        {"8fcaf0","E7D5BD"},{"8a928e","D3C4B1"},{"dfea02","F8D999"},{"c8c8c8","F3D8AD"},
        {"5a6661","A68159"},{"3f4744","A68159"},{"e0504a","FFAAA0"},{"c8e4ee","F2DDC1"}
    };
    TMP_FontAsset fuenteOriginal;
    Color colorOriginal;
    bool activa;

    internal static string Entintar(string texto)
    {
        if(string.IsNullOrEmpty(texto))return texto;
        texto=Jerarquia(texto);
        return Colores.Replace(texto,m=>{
            string hexa=m.Groups["hex"].Value;
            if(!Paleta.TryGetValue(hexa,out var nuevo)&&!Tintas.TryGetValue(hexa,out nuevo)){
                if(!ColorUtility.TryParseHtmlString("#"+hexa,out var color))return m.Value;
                // Los colores de tipo de daño/estado mantienen su matiz y se
                // aclaran sólo si no se pueden leer sobre el pergamino oscuro.
                for(int i=0;i<12&&Contraste(color,(Color)Papel)<4.7f;i++)color=Color.Lerp(color,Marfil,.17f);
                nuevo=ColorUtility.ToHtmlStringRGB(color);
                Tintas[hexa]=nuevo;
            }
            return "<color=#"+nuevo+m.Groups["alpha"].Value+">";
        });
    }

    static string Jerarquia(string texto)
    {
        int fin=texto.IndexOf('\n');
        if(fin<0)fin=texto.Length;
        string cabecera=texto.Substring(0,fin);
        int marca=cabecera.IndexOf("<pos=74%>",StringComparison.Ordinal);
        if(cabecera.Contains("<size=115%>")){
            // La pista larga conserva todos los costes, pero en otra línea
            // para no sobreimprimirlos sobre un título traducido.
            if(marca>=0&&Regex.Replace(cabecera.Substring(0,marca),"<[^>]*>","").Trim().Length>31)
                cabecera=cabecera.Substring(0,marca)+"\n<align=right>"+cabecera.Substring(marca+9)+"</align>";
            cabecera=cabecera.Replace("<size=115%>","<size=127%>");
        }
        return cabecera+texto.Substring(fin);
    }

    static float Contraste(Color a,Color b)
    {
        float L(Color c)=>.2126f*Mathf.GammaToLinearSpace(c.r)+.7152f*Mathf.GammaToLinearSpace(c.g)+.0722f*Mathf.GammaToLinearSpace(c.b);
        float x=L(a)+.05f,y=L(b)+.05f;
        return Mathf.Max(x,y)/Mathf.Min(x,y);
    }

    internal static void Aplicar(TextMeshProUGUI texto,RectTransform fondo,string original)
    {
        if(!texto)return;
        if(!texto.TryGetComponent<TooltipFolioHabilidad>(out var piel))piel=texto.gameObject.AddComponent<TooltipFolioHabilidad>();
        if(!piel.activa){
            piel.fuenteOriginal=texto.font;piel.colorOriginal=texto.color;piel.activa=true;
        }
        if(TipografiaInterfaz.Detalle)TipografiaInterfaz.Asignar(texto,TipografiaInterfaz.Detalle);
        texto.color=Marfil;texto.richText=true;
        texto.text=Entintar(original);
        if(fondo)PonerPlaca(fondo);
    }

    internal static void Retirar(TextMeshProUGUI texto,RectTransform fondo)
    {
        if(texto&&texto.TryGetComponent<TooltipFolioHabilidad>(out var piel)&&piel.activa){
            TipografiaInterfaz.Asignar(texto,piel.fuenteOriginal);
            texto.color=piel.colorOriginal;piel.activa=false;
        }
        if(fondo&&fondo.Find(NombrePlaca) is Transform placa)placa.gameObject.SetActive(false);
    }

    static void PonerPlaca(RectTransform fondo)
    {
        if(fondo.Find(NombrePlaca) is Transform puesta){puesta.gameObject.SetActive(true);return;}
        var placa=LibroUI.Imagen(fondo,NombrePlaca,0,0,1,1,null,Papel);
        var rect=placa.rectTransform;
        rect.SetAsFirstSibling();LibroUI.Cubrir(rect);
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
        var trama=LibroUI.Papel(rect,"Oro viejo",0,0,1,1);
        LibroUI.Cubrir(trama.rectTransform);
        trama.rectTransform.offsetMin=new Vector2(6,6);trama.rectTransform.offsetMax=new Vector2(-6,-6);
        trama.color=new Color(1f,.89f,.77f,.12f);
        Filete(rect,"Superior",Vector2.up,Vector2.one,new Vector2(8,-2),new Vector2(-8,0));
        Filete(rect,"Inferior",Vector2.zero,Vector2.right,new Vector2(8,0),new Vector2(-8,2));
        Filete(rect,"Izquierdo",Vector2.zero,Vector2.up,new Vector2(0,8),new Vector2(2,-8));
        Filete(rect,"Derecho",Vector2.right,Vector2.one,new Vector2(-2,8),new Vector2(0,-8));
        for(int i=0;i<4;i++){
            var esquina=LibroUI.Imagen(rect,"Marca de esquina",0,0,1,1,null,Linea).rectTransform;
            Vector2 ancla=new(i&1,i>>1);
            esquina.anchorMin=esquina.anchorMax=ancla;esquina.pivot=Vector2.one*.5f;
            esquina.sizeDelta=new Vector2(5,5);esquina.anchoredPosition=new Vector2(ancla.x>0?-5:5,ancla.y>0?-5:5);
            esquina.localRotation=Quaternion.Euler(0,0,45);
        }
    }

    static void Filete(RectTransform padre,string nombre,Vector2 desde,Vector2 hasta,Vector2 min,Vector2 max)
    {
        var r=LibroUI.Imagen(padre,"Filete "+nombre,0,0,1,1,null,Linea).rectTransform;
        r.anchorMin=desde;r.anchorMax=hasta;r.offsetMin=min;r.offsetMax=max;
    }

    // Reducir sólo para contenido excepcional. La caja de composición conserva
    // el ancho con el que se midieron las filas, así no cambia el salto de línea.
    internal static float EscalaAlto(float alto,float limite)=>Mathf.Clamp(limite/Mathf.Max(1,alto),.05f,1f);

    internal static Vector2 EncajarTexto(RectTransform texto,Vector2 natural,Vector2 limite,Vector2 margen)
    {
        float k=Mathf.Min(1f,Mathf.Min(limite.x/Mathf.Max(1,natural.x),EscalaAlto(natural.y,limite.y)));
        Vector2 visible=natural*k;
        texto.localScale=new Vector3(k,k,1);
        texto.sizeDelta=natural-visible-margen;
        return visible;
    }
}
