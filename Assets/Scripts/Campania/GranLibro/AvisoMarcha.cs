using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static LibroUI;

// Una señal por control. Solo los accesos a mejoras reciben clics.
internal sealed class AvisoMarcha : MonoBehaviour
{
    RectTransform rt;
    float inicio;
    bool pulsoRecursos;
    public static bool Pendiente(Personaje p) => p && !p.Camp_Muerto &&
        (p.NivelPuntoAtributo>0 || p.NivelPuntoTS>0 || p.NivelPuntoHabilidad>0 || p.NivelNuevaHabilidadBase>0);

    public static AvisoMarcha Crear(Transform padre,bool nivel,float tam,bool pulsoRecursos=false)
    {
        var r=Caja(padre,nivel?"Nivel pendiente":"Advertencia",0,0,tam,tam);
        var a=r.gameObject.AddComponent<AvisoMarcha>();
        a.rt=r;
        a.pulsoRecursos=pulsoRecursos;
        r.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
        if(nivel){
            Papel(r,"Marca",0,0,tam,tam*.86f);
        }else{
            var borde=Imagen(r,"Borde",tam*.095f,tam*.095f,tam*.81f,tam*.81f,null,BrilloAviso(new Color32(243,172,119,255),pulsoRecursos));
            borde.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Imagen(borde.transform,"Lacre",1,1,tam*.81f-2,tam*.81f-2,null,BrilloAviso(new Color32(153,32,24,255),pulsoRecursos));
            Texto(r,"!",0,-1,tam,tam,tam*.88f,BrilloAviso(Marfil,pulsoRecursos),TextAlignmentOptions.Center).fontStyle=FontStyles.Bold;
        }
        return a;
    }
    public static AvisoMarcha Acceso(Transform padre,float x,float y,float dx,float dy,float tam,System.Action abrir){
        var aviso=Crear(padre,true,tam);
        aviso.Anclar(x,y,dx,dy);
        var zona=Imagen(aviso.rt,"Abrir mejoras",-6,-6,tam+12,tam+12,null,Color.clear,true);
        var boton=zona.gameObject.AddComponent<Button>();
        boton.targetGraphic=zona;
        boton.transition=Selectable.Transition.None;
        boton.onClick.AddListener(()=>abrir());
        return aviso;
    }
    public void Anclar(float x,float y,float dx,float dy){
        rt.anchorMin=rt.anchorMax=new Vector2(x,y);
        rt.anchoredPosition=new Vector2(dx,dy);
    }
    public void Mostrar(bool activo){
        if(gameObject.activeSelf!=activo)gameObject.SetActive(activo);
    }
    static Color BrilloAviso(Color c,bool pulso) => pulso
        ? new Color(Mathf.Min(1f,c.r*1.05f),Mathf.Min(1f,c.g*1.05f),Mathf.Min(1f,c.b*1.05f),c.a) : c;
    void OnEnable(){inicio=Time.unscaledTime;}
    void Update(){
        if(AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes){
            rt.localScale=Vector3.one*(pulsoRecursos?1.05f:1f);return;
        }
        float t=Time.unscaledTime-inicio;
        if(pulsoRecursos){
            rt.localScale=Vector3.one*(1.05f*(1f+.06f*Mathf.Sin(t*(2f*Mathf.PI/1.35f))));
            return;
        }
        rt.localScale=Vector3.one*(1f-.25f*Mathf.Exp(-8*t)*Mathf.Cos(t*19)+.035f*Mathf.Sin(t*3));
    }
}
