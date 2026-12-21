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

internal abstract class LibroAbierto : MonoBehaviour
{
    protected RectTransform tabla,izq,der,cabecera;
    RectTransform raiz,paginas,giro;
    CanvasGroup grupo,grIzq;
    Coroutine paso;
    bool taller;
    protected bool breve;
    protected AtajoBotonMando atajoCerrar;
    float expandir=-1, entrada;
    int primerCuadro;
    
    Vector2 medida;
    static readonly Color gris=new Color(.035f,.027f,.022f,.97f);
    protected void Montar(string titulo,Action cerrar,string material)
    {
        raiz=(RectTransform)GetComponentInParent<Canvas>(true).rootCanvas.transform;
        tabla=(RectTransform)transform;
        gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
        var c=gameObject.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=6;
        gameObject.AddComponent<GraphicRaycaster>();
        grupo=gameObject.AddComponent<CanvasGroup>();grupo.alpha=0;
        tabla.anchorMin=tabla.anchorMax=tabla.pivot=Vector2.one*.5f;
        tabla.sizeDelta=new Vector2(1920,1080);
        Imagen(tabla,"Velo",-5000,-2500,12000,6200,null,gris,true);
        cabecera=Caja(tabla,"Índice",88,14,1744,72);
        taller=material=="Acta";
        var cuero=taller?Papel(tabla,"Consejo",53,54,1814,970):Papel(cabecera,"Consejo",-19,-9,1782,90);
        cuero.color=new Color(.79f,.74f,.68f,1);
        if(taller){
            cuero.color=new Color(1,.97f,.92f,1);
            cuero.transform.SetSiblingIndex(1);
            Lugar(cabecera,107,76,1705,72);
            Raya(tabla,108,160,1704);
            Papel(cabecera,"Cinta",0,-22,68,106);
        }else cuero.transform.SetAsFirstSibling();
        var pluma=taller?Arte("Carromato"):Resources.Load<Sprite>("Ascua/Margen/Medallon_pluma");
        if(pluma)Imagen(cabecera,"Pluma",0,4,64,64,pluma,Oro);
        Texto(cabecera,titulo,75,0,337,72,26,Marfil,TextAlignmentOptions.MidlineLeft,true);
        var volver=Boton(cabecera,T("Cerrar","Close","Fechar","关闭")+"   ×",1598,10,141,52,cerrar);
        volver.name="Cerrar libro";
        volver.GetComponent<LibroToque>().cierraVentana=true;
        atajoCerrar=AtajoBotonMando.Volver(volver);
        paginas=Caja(tabla,"Encuadernación",0,0,1920,1080);
        if(taller){
            izq=Caja(paginas,"Equipamiento",109,188,451,766);
            der=Papel(paginas,"Archivo",594,185,646,777).rectTransform;
            der.GetComponent<Image>().color=new Color(.60f,.75f,.72f);
            grIzq=izq.gameObject.AddComponent<CanvasGroup>();
            Escala();Sonar("Ruta");return;
        }
        Papel(paginas,"Taller",64,91,1792,908);
        Imagen(paginas,"Cantos",87,116,1746,864,null,new Color(.41f,.29f,.18f));
        Imagen(paginas,"Sombra de lectura",98,110,862,858,null,new Color(.042f,.028f,.015f));
        izq=Papel(paginas,material,98,110,862,858).rectTransform;
        der=Papel(paginas,material,960,110,862,858).rectTransform;
        grIzq=izq.gameObject.AddComponent<CanvasGroup>();
        {
            Papel(paginas,"Lomo",928,113,64,852);
            var cinta=Papel(paginas,"Cinta",153,84,70,127);
            var emblema=Resources.Load<Sprite>("Ascua/Glain");
            if(emblema)Imagen(cinta.transform,"Glain",9,31,52,52,emblema,Oro);
        }
        giro=Papel(paginas,material,960,110,862,858).rectTransform;
        giro.pivot=new Vector2(0,.5f);giro.anchoredPosition=new Vector2(960,-539);giro.gameObject.SetActive(false);
        Escala();
        if(!breve)Sonar("papel");
    }
    void Escala(){
        medida=raiz.rect.size;
        float baseEscala=Mathf.Min(1f,Mathf.Min(medida.x/1600,medida.y/900));
        float normal=(taller?.77f:.735f*1.10f)*baseEscala;
        float mini=.475f*1.15f*1.10f*baseEscala;
        float t=breve?0:expandir<0||AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes?1:Mathf.SmoothStep(0,1,expandir/.245f);
        if(t>=1)expandir=-1;
        float f=Mathf.Lerp(mini,normal,t);
        var padre=tabla.parent.lossyScale;var sc=raiz.lossyScale;
        if(Mathf.Abs(padre.x)<.0001f||Mathf.Abs(padre.y)<.0001f)return;
        var escala=new Vector3(f*sc.x/padre.x,f*sc.y/padre.y,1);
        var pos=new Vector2(raiz.rect.xMin+14+900*mini,raiz.rect.yMin+HudAscuaCampania.AltoBarraInferior+6+459*mini);
        var destino=raiz.TransformPoint(Vector2.Lerp(pos,raiz.rect.center,t));
        if(tabla.localScale!=escala)tabla.localScale=escala;
        if((tabla.position-destino).sqrMagnitude>.000001f)tabla.position=destino;
    }
    protected virtual void LateUpdate(){
        if(!raiz)return;
        // El delta del primer cuadro incluye el trabajo de montaje, ajeno a la transición.
        float dt=Time.frameCount<=primerCuadro?0:Mathf.Min(Time.unscaledDeltaTime,1f/30);
        if(expandir>=0)expandir+=dt;
        Escala();
        if(entrada<1){
            entrada=Mathf.Min(1,entrada+dt/(breve?.13f:.19f));
            grupo.alpha=Mathf.SmoothStep(0,1,entrada);
        }
    }
    protected void Reanudar(bool desdePrevia=false){
        primerCuadro=Time.frameCount;
        expandir=desdePrevia?0:-1;
        if(!desdePrevia)entrada=grupo.alpha=0;
        grupo.interactable=grupo.blocksRaycasts=!breve;
        GetComponent<GraphicRaycaster>().enabled=!breve;
        tabla.Find("Velo").gameObject.SetActive(!breve);
        cabecera.gameObject.SetActive(!breve);
        if(giro)giro.gameObject.SetActive(false);
        Escala();
    }
    protected void Bloquear(bool on){
        grIzq.interactable=grIzq.blocksRaycasts=!on;grIzq.alpha=on?.58f:1;
        if(on && EventSystem.current && EventSystem.current.currentSelectedGameObject &&
           EventSystem.current.currentSelectedGameObject.transform.IsChildOf(izq))EventSystem.current.SetSelectedGameObject(null);
    }
    protected void Pagina(bool volver=false){
        if(taller)return;
        if(paso!=null)StopCoroutine(paso);
        if(isActiveAndEnabled)paso=StartCoroutine(Hoja(volver));
    }
    IEnumerator Hoja(bool volver){
        Sonar("papel");
        if(AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes){
            giro.gameObject.SetActive(false);
            yield break;
        }
        giro.gameObject.SetActive(true);
        var img=giro.GetComponent<Image>();
        for(float u=0;u<1;u+=Time.unscaledDeltaTime/.39f){
            float a=Mathf.SmoothStep(0,1,u);
            giro.localRotation=Quaternion.Euler(0,Mathf.Lerp(2,178,volver?1-a:a),0);
            float luz=1-.18f*Mathf.Sin(Mathf.PI*a);
            img.color=new Color(luz,luz,luz,.83f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.985f,u))));
            yield return null;
        }
        giro.gameObject.SetActive(false);paso=null;
    }
    protected void Folio(Transform p,string titulo,int n){
        bool li=p==izq;
        Papel(p,"Cantos",0,0,862,858);
        float desgaste=CampaignManager.Instance?Mathf.InverseLerp(1,30,CampaignManager.Instance.numeroTurno):0;
        var marcas=Papel(p,"PasoDelTiempo",0,0,862,858);
        marcas.color=new Color(1,1,1,Mathf.Lerp(.06f,.85f,desgaste));
        if(!li)Papel(p,"Pliegue",797,793,63,63);
        Texto(p,titulo.ToUpperInvariant(),li?144:64,38,485,42,18,Oro).characterSpacing=2.1f;
        Texto(p,n.ToString("00"),708,38,80,42,19,Suave,TextAlignmentOptions.MidlineRight);
        Raya(p,60,83,742);
        Papel(p,"Firma",313,814,236,14);
    }
    protected void Fila(Transform p,string texto,string valor,float x,float y,float w,Color? c=null,string tip=null)
    {
        var r=Imagen(p,"Fila",x,y,w,40,null,Color.clear,tip!=null);
        if(tip!=null)Toque(r.gameObject,tip);
        Texto(r.transform,texto,0,0,w*.68f,39,22,Suave);
        Texto(r.transform,valor,w*.68f,0,w*.32f,39,22,c??Marfil,TextAlignmentOptions.MidlineRight);
        Raya(r.transform,0,39,w);
    }
}
