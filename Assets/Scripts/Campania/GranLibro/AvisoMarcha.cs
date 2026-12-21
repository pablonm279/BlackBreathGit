using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static LibroUI;

// Una señal por control. Solo los accesos a mejoras reciben clics.
internal sealed class AvisoMarcha : MonoBehaviour
{
    RectTransform rt;
    static Sprite galon, halo;
    CanvasRenderer luzSuperior, luzInferior, oroSuperior, oroInferior;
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
            a.CrearGalones(tam);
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
    void CrearGalones(float tam){
        if(!galon)galon=DibujarGalon(false);
        if(!halo)halo=DibujarGalon(true);
        float k=tam/24f;
        // El halo tiene margen propio. Los dos vértices comparten el eje del botón.
        Image Capa(string nombre,Sprite sprite,float y) =>
            Imagen(rt,nombre,-5*k,y*k,34*k,24*k,sprite,Color.white);
        luzInferior=Capa("Halo inferior",halo,4.5f).canvasRenderer;
        luzSuperior=Capa("Halo superior",halo,-4.5f).canvasRenderer;
        oroInferior=Capa("Galón inferior",galon,4.5f).canvasRenderer;
        oroSuperior=Capa("Galón superior",galon,-4.5f).canvasRenderer;
        Iluminar(0);
    }

    // Dos texturas compartidas por todos los tamaños del libro y la barra.
    static Sprite DibujarGalon(bool luz){
        const int ancho=34*4, alto=24*4;
        var tex=new Texture2D(ancho,alto,TextureFormat.RGBA32,true){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
        };
        var pixeles=new Color32[ancho*alto];
        for(int y=0;y<alto;y++)for(int x=0;x<ancho;x++){
            float lateral=Mathf.Abs((x+.5f)/4f-17f);
            float vertical=17.2f-(y+.5f)/4f;
            float v=vertical-.61f*lateral;
            float grosor=4.6f-.095f*lateral;
            float distancia=Mathf.Max(lateral-10.6f,Mathf.Max(-v,v-grosor)*.85f);
            Color32 c;
            if(luz){
                // Distancia al eje de cada ala para que la luz se disipe también en las puntas.
                var punto=new Vector2(lateral,vertical-2.3f);
                var ala=new Vector2(10f,5.6f);
                float u=Mathf.Clamp01(Vector2.Dot(punto,ala)/ala.sqrMagnitude);
                float d2=(punto-u*ala).sqrMagnitude;
                c=new Color(1f,.64f,.14f,.42f*Mathf.Exp(-.077f*d2));
            }else if(distancia>0){
                c=new Color32(53,24,8,(byte)(distancia<.85f?255:0));
            }else{
                float bisel=v/grosor;
                c=bisel<.24f ? new Color32(255,253,228,255)
                    : bisel<.72f ? new Color32(255,230,136,255) : new Color32(223,140,52,255);
            }
            pixeles[y*ancho+x]=c;
        }
        tex.SetPixels32(pixeles);
        tex.Apply(true,true);
        return Sprite.Create(tex,new Rect(0,0,ancho,alto),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    static float Pulso(float t){
        float p=.5f-.5f*Mathf.Cos(t*(2f*Mathf.PI/2.4f));
        return p*p*p*p;
    }
    static void IluminarGalon(CanvasRenderer oro,CanvasRenderer luz,float pulso){
        oro.SetColor(Color.Lerp(new Color(1f,.9f,.64f),Color.white,pulso));
        luz.SetAlpha(.17f+.83f*pulso);
    }
    void Iluminar(float t){
        bool fijo=AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes;
        IluminarGalon(oroInferior,luzInferior,fijo ? .18f : Pulso(t+.46f));
        IluminarGalon(oroSuperior,luzSuperior,fijo ? .18f : Pulso(t+.08f));
    }
    void OnEnable(){
        inicio=Time.unscaledTime;
        if(luzSuperior)Iluminar(0);
    }
    void Update(){
        if(luzSuperior){
            Iluminar(Time.unscaledTime-inicio);
            return;
        }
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
