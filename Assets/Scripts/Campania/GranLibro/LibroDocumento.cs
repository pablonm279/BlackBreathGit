using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static BitacoraTextos;
using static LibroUI;
using Object=UnityEngine.Object;

// La superficie se enlaza en el constructor de cada vista. No se recorren escenas,
// no se cambian los eventos de los botones y no se modifica la jerarquía del mapa.
internal sealed class LibroDocumento : MonoBehaviour
{
    string acabado;
    bool silencioso;
    bool animarHoja = true;
    Image hoja;
    Coroutine paso;
    bool revisar;
    int fotograma;
    static float ultimo;
    internal static Sprite Placa(string nombre)=>Arte(nombre);
    internal static Texture2D PapelDe(string nombre,Texture2D original){
        var sp=Arte(nombre);
        return sp?sp.texture:original;
    }
    internal static void Vestir(Image i,string acabado,float densidad=3){
        var s=Arte(acabado);
        if(!i||!s)return;
        i.sprite=s;i.color=Color.white;i.type=Image.Type.Sliced;i.preserveAspect=false;
        i.pixelsPerUnitMultiplier=densidad;
    }
    internal static LibroDocumento Vincular(Transform padre,string id,bool mudo=false,bool animarHoja=true){
        if(!padre||!(padre is RectTransform))return null;
        if(!padre.TryGetComponent<LibroDocumento>(out var d))d=padre.gameObject.AddComponent<LibroDocumento>();
        d.acabado=id;d.silencioso=mudo;d.animarHoja=animarHoja;d.revisar=true;
        if(d.isActiveAndEnabled)d.Pasar();
        return d;
    }
    internal static void Base(Transform raiz,string id,bool mudo=false){
        if(!raiz || !(raiz is RectTransform))return;
        var fondo=raiz.Find("Fondo de escribanía");
        if(!fondo){
            var im=Papel(raiz,id,0,0,1,1);
            im.name="Fondo de escribanía";Cubrir(im.rectTransform);
            im.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            im.transform.SetAsFirstSibling();
        }else Vestir(fondo.GetComponent<Image>(),id);
        Vincular(raiz,id,mudo);
    }
    internal static void Cambio(Transform t,bool inverso=false){
        if(!t)return;
        var d=t.GetComponentInParent<LibroDocumento>();
        if(d && d.isActiveAndEnabled)d.Pasar(inverso);
    }
    void OnTransformChildrenChanged(){revisar=true;}
    void OnEnable(){if(acabado!=null)Pasar();}
    void OnDisable(){if(paso!=null)StopCoroutine(paso);if(hoja)hoja.enabled=false;paso=null;}
    void LateUpdate(){
        if(!revisar || acabado==null)return;
        revisar=false;
        // La bitácora se comparte con combate y controla sus propias pulsaciones.
        if(silencioso)return;
        foreach(var b in GetComponentsInChildren<Button>(true)){
            if(!b||b.GetComponent<LibroRespuesta>()||b.GetComponent<LibroToque>())continue;
            if(b.GetComponentInParent<LibroDocumento>(true)!=this)continue;
            b.gameObject.AddComponent<LibroRespuesta>().Preparar(b);
        }
    }
    void Pasar(bool inverso=false){
        if(GetComponentInParent<MenuSequitos>(true) && !TutorialClasico)return;
        revisar=true;
        if(!isActiveAndEnabled || fotograma==Time.frameCount)return;
        fotograma=Time.frameCount;
        if(!silencioso && Time.unscaledTime-ultimo>.18f){Sonar("papel");ultimo=Time.unscaledTime;}
        if(paso!=null)StopCoroutine(paso);
        if(hoja)hoja.enabled=false;
        paso=null;
        if(!animarHoja||AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes)return;
        paso=StartCoroutine(Entrada(inverso));
    }
    IEnumerator Entrada(bool inverso){
        yield return null;
        if(!hoja){
            hoja=Papel(transform,acabado,0,0,1,1);
            hoja.name="Vuelta del folio";hoja.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            Cubrir(hoja.rectTransform);
        }
        hoja.raycastTarget=false;
        hoja.enabled=true;
        hoja.transform.SetAsLastSibling();
        var r=hoja.rectTransform;
        bool bitacora=silencioso && acabado=="Historia";
        if(bitacora){
            // Bitacora/Libro en 1600 × 900: papel entre y=70 e y=850, lomo en x=800.
            r.anchorMin=new Vector2(inverso?150f/1600:.5f,50f/900);
            r.anchorMax=new Vector2(inverso?.5f:1450f/1600,830f/900);
            r.pivot=new Vector2(inverso?1:0,.5f);
            r.sizeDelta=r.anchoredPosition=Vector2.zero;
        }else{r.pivot=new Vector2(0,.5f);r.anchoredPosition=Vector2.zero;}
        float duracion=bitacora?.29f:.34f;
        for(float u=0;u<1;u+=Time.unscaledDeltaTime/duracion){
            float a=Mathf.SmoothStep(0,1,u);
            if(bitacora){
                // Proyección plana del giro para que la perspectiva no agrande el borde.
                r.localScale=new Vector3(Mathf.Cos(Mathf.PI*a),1,1);
                float entrada=Mathf.SmoothStep(0,1,u/.17f);
                hoja.color=new Color(1,1,1,.32f*entrada*(1-a));
            }else{
                r.localRotation=Quaternion.Euler(0,Mathf.Lerp(-53,0,a),0);
                hoja.color=new Color(1,1,1,.67f*(1-a)*(1-u));
            }
            yield return null;
        }
        hoja.enabled=false;paso=null;
    }
}

internal sealed class LibroRespuesta : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    Button boton;
    Image filo;
    bool activo;
    public void Preparar(Button b){
        boton=b;
        boton.onClick.AddListener(Confirmar);
    }
    void Confirmar(){if(boton && boton.IsInteractable())Sonar("Pulso");}
    public void OnPointerEnter(PointerEventData e)=>Entrar();
    public void OnSelect(BaseEventData e)=>Entrar();
    public void OnPointerExit(PointerEventData e)=>Salir();
    public void OnDeselect(BaseEventData e)=>Salir();
    void OnDisable(){activo=false;if(filo)filo.enabled=false;}
    void Entrar(){
        if(!boton||!boton.IsInteractable()||activo)return;
        activo=true;
        Sonar("Roce");
        var r=transform as RectTransform;
        if(!r||r.rect.width<49 || r.rect.height<20 || r.rect.width>1150 || r.rect.height>190)return;
        if(!filo){
            filo=Imagen(r,"Luz del canto",0,0,0,2,null,Oro);
            filo.canvasRenderer.SetAlpha(0);
            filo.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            var f=filo.rectTransform;f.anchorMin=new Vector2(.08f,0);f.anchorMax=new Vector2(.92f,0);
            f.anchoredPosition=new Vector2(0,2);
        }
        filo.enabled=true;
        filo.CrossFadeAlpha(.9f,AccessibilitySettings.ReduceFlashes?0:.12f,true);
    }
    void Salir(){activo=false;if(filo)filo.CrossFadeAlpha(0,.13f,true);}
}
