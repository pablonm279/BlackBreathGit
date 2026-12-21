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

internal static class LibroUI
{
    internal static readonly Color Marfil=new Color32(251,233,201,255), Oro=new Color32(232,188,128,255),
        Suave=new Color32(210,186,154,255), Tinta=new Color32(34,20,12,220), Activo=new Color32(255,217,99,255),
        Verde=new Color32(183,215,155,255), Rojo=new Color32(255,153,127,255);
    static readonly Dictionary<string,Sprite> sprites=new();
    static readonly Dictionary<string,AudioClip> clips=new();
    static AudioSource voz;
    internal static bool Tutorial => (TutorialDirector.Instance && TutorialDirector.Instance.IsRunning) ||
        (CampaignManager.Instance && CampaignManager.Instance.scTutorialManager && CampaignManager.Instance.scTutorialManager.tutorialActivo);
    // Las partidas antiguas sin director conservan sus controles serializados.
    internal static bool TutorialClasico => Tutorial && !(TutorialDirector.Instance && TutorialDirector.Instance.IsRunning);
    // Cada PNG se decodifica una sola vez, en cuadros distintos de la carga de campaña.
    internal static IEnumerator PrepararPaneles()
    {
        string[] fondos={"Consejo","Taller","Folio","Cantos","HojaViaje","Carromato","ConsejoCuero",
            "ConsejoVerde","ConsejoFicha","Archivo","Astrolabio","Lomo","PasoDelTiempo","Cinta","Fundido","Firma","Pliegue","AccesoCaravana"};
        foreach(string id in fondos){
            if(sprites.TryGetValue(id,out var listo)&&listo)continue;
            var carga=Resources.LoadAsync<TextAsset>("GranLibro/"+id);
            yield return carga;
            if(carga.asset is TextAsset data && (!sprites.TryGetValue(id,out listo)||!listo))
                CrearArte(id,data);
        }
    }
    internal static Sprite Arte(string id)
    {
        if(sprites.TryGetValue(id,out var s) && s) return s;
        var data=Resources.Load<TextAsset>("GranLibro/"+id);
        return data?CrearArte(id,data):null;
    }
    static Sprite CrearArte(string id,TextAsset data)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,true);
        t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;
        if(!t.LoadImage(data.bytes,true)){Object.Destroy(t);return null;}
        var s=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
            t.width==1024 && t.height==1024 ? Vector4.one*76 : Vector4.zero);
        s.name="Libro "+id;
        return sprites[id]=s;
    }
    internal static void Sonar(string id,bool destacado=false)
    {
        if(!Application.isPlaying)return;
        if(id!="papel"){SonidoInterfaz.Pedir(id);return;}
        if(!clips.TryGetValue(id,out var clip)||!clip)
            clip=clips[id]=Resources.Load<AudioClip>(id=="papel"?"Sonidos/Efectos/papel":"Ascua/"+id);
        if(!clip)return;
        if(!voz){
            var audio=new GameObject("Libro · sonido");
            if(CampaignManager.Instance)audio.transform.SetParent(CampaignManager.Instance.transform,false);
            voz=audio.AddComponent<AudioSource>();voz.playOnAwake=false;voz.spatialBlend=0;voz.ignoreListenerPause=true;
        }
        AjustesAudio.AplicarVolumenSfx(voz,1f);
        voz.PlayOneShot(clip,.31f);
    }
    internal static RectTransform Caja(Transform p,string n,float x,float y,float w,float h)
    {
        var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);
        Lugar(r,x,y,w,h);return r;
    }
    internal static void Lugar(RectTransform r,float x,float y,float w,float h)
    {
        r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);
        r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
    }
    internal static void Cubrir(RectTransform r)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=r.anchoredPosition=Vector2.zero;
    }
    internal static Image Imagen(Transform p,string n,float x,float y,float w,float h,Sprite s,Color c,bool tocar=false)
    {
        var im=Caja(p,n,x,y,w,h).gameObject.AddComponent<Image>();
        im.sprite=s;im.color=c;im.raycastTarget=tocar;
        if(s && s.border.sqrMagnitude>0 && s.name.StartsWith("Libro ")){
            im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=2.8f;
        }
        return im;
    }
    internal static Image Papel(Transform p,string id,float x,float y,float w,float h)
        =>Imagen(p,id,x,y,w,h,Arte(id),Color.white);
    internal static void Raya(Transform p,float x,float y,float w)
        =>Imagen(p,"Filete",x,y,w,1,null,new Color(.85f,.66f,.4f,.32f));
    internal static TextMeshProUGUI Texto(Transform p,string s,float x,float y,float w,float h,float z=22,
        Color? color=null,TextAlignmentOptions al=TextAlignmentOptions.MidlineLeft,bool rotulo=false,bool multilinea=false)
    {
        var t=Caja(p,"Texto",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t,rotulo?TipografiaInterfaz.Rotulo:z>=22?TipografiaInterfaz.Nombre:TipografiaInterfaz.Detalle);
        t.text=s??"";t.color=color??Marfil;t.alignment=al;t.raycastTarget=false;
        t.enableAutoSizing=true;t.fontSizeMax=z;t.fontSizeMin=z*.72f;t.fontSize=z;
        t.textWrappingMode=multilinea?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
        t.overflowMode=TextOverflowModes.Ellipsis;
        // Registrar el tamaño de diseño antes de que TMP genere su primera malla.
        EscaladoFuentesGlobal.RegistrarTamanoBase(t);
        return t;
    }
    internal static void Titulo(Transform p,string s,float x,float y,float w)
    {
        Texto(p,s,x,y,w,36,24,Oro,TextAlignmentOptions.MidlineLeft,true);Raya(p,x,y+38,w);
    }
    internal static LibroToque Toque(GameObject go,string consejo=null,Action accion=null)
    {
        if(!go.TryGetComponent<LibroToque>(out var b)) b=go.AddComponent<LibroToque>();
        b.consejo=consejo;b.click=accion;return b;
    }
    internal static RectTransform Boton(Transform p,string label,float x,float y,float w,float h,Action act,
        string tip=null,bool sel=false,string forma=null)
    {
        var im=Imagen(p,"Acción · "+label,x,y,w,h,forma!=null?Arte(forma):null,
            forma!=null?Color.white:sel?new Color(.75f,.46f,.18f,.23f):new Color(.13f,.08f,.04f,.12f),true);
        var r=im.rectTransform;var toque=Toque(im.gameObject,tip,act);toque.baseColor=im.color;toque.marcar=true;
        var b=im.gameObject.AddComponent<Button>();b.transition=Selectable.Transition.None;b.targetGraphic=im;
        b.navigation=new Navigation{mode=Navigation.Mode.Automatic};b.onClick.AddListener(toque.Activar);
        if(!string.IsNullOrEmpty(label))Texto(r,label,7,1,w-14,h-2,forma==null?21:23,sel?Activo:Marfil,TextAlignmentOptions.Center,forma!=null);
        if(sel)Raya(r,4,h-2,w-8);
        return r;
    }
    internal static void Luz(Transform p,float x,float y,float w,float h,bool fuerte=false)
    {
        var im=Imagen(p,"Resplandor",x,y,w,h,Arte("Resplandor"),new Color(1,.68f,.12f,0));
        im.gameObject.AddComponent<LibroLuz>().fuerte=fuerte;
    }
    internal static void Vaciar(Transform p)
    {
        if(!p)return;
        for(int i=p.childCount-1;i>=0;i--){
            var t=p.GetChild(i);
            t.gameObject.SetActive(false);
            t.SetParent(null,false);
#if UNITY_EDITOR
            if(!Application.isPlaying){Object.DestroyImmediate(t.gameObject);continue;}
#endif
            Object.Destroy(t.gameObject);
        }
    }
    internal static string Limpiar(string s)=>string.IsNullOrEmpty(s)?"":System.Text.RegularExpressions.Regex.Replace(s,"<[^>]*>","").Trim();
    internal static string Valor(string s){s=Limpiar(s);return s.Substring(Mathf.Max(s.IndexOf(':'),s.IndexOf('：'))+1).Trim();}
    internal static RectTransform Desplegar(Transform p,float x,float y,float w,float h,float alto)
    {
        var view=Caja(p,"Lista en hoja",x,y,w,h);
        var bg=view.gameObject.AddComponent<Image>();bg.color=Color.clear;
        view.gameObject.AddComponent<RectMask2D>();
        var c=Caja(view,"Contenido",0,0,w,Mathf.Max(h,alto));c.pivot=new Vector2(0,1);c.anchoredPosition=Vector2.zero;
        var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.content=c;scroll.viewport=view;scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
        if(alto>h){
            var bar=Imagen(p,"Desplazamiento",x+w-5,y,5,h,null,new Color(.3f,.2f,.12f,.8f),true);
            var handle=Imagen(bar.transform,"Asa",0,0,5,20,null,Oro,true);
            var sb=bar.gameObject.AddComponent<Scrollbar>();sb.handleRect=handle.rectTransform;sb.targetGraphic=handle;
            sb.direction=Scrollbar.Direction.BottomToTop;sb.SetValueWithoutNotify(1);scroll.verticalScrollbar=sb;
            scroll.verticalNormalizedPosition=1;c.anchoredPosition=Vector2.zero;
        }
        return c;
    }
}

internal sealed class LibroLuz:MonoBehaviour
{
    internal bool fuerte;
    Image im;
    void Awake()=>im=GetComponent<Image>();
    void Update(){var c=im.color;c.a=(fuerte?.48f:.26f)*(AccessibilitySettings.ReduceFlashes?.73f:.73f+.27f*Mathf.Cos(Time.unscaledTime*3.5f));im.color=c;}
}

// Sólo el equipo con una acción secundaria responde al clic derecho.
internal sealed class LibroQuitarEquipo:MonoBehaviour,IPointerClickHandler
{
    internal Action quitar;
    public void OnPointerClick(PointerEventData e){
        if(e.button!=PointerEventData.InputButton.Right || quitar==null ||
           !TryGetComponent<Button>(out var b) || !b.IsInteractable())return;
        GetComponent<LibroToque>().OnPointerExit(e);
        SonidoInterfaz.Pedir("Pulso");
        quitar();
    }
}

internal sealed class LibroToque:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    internal string consejo;
    internal Action click;
    internal Color baseColor;
    internal bool marcar;
    internal Image subrayado;
    bool puntero, teclado;
    void Foco(bool activo){
        if(!subrayado)return;
        subrayado.CrossFadeAlpha(activo?1:0,AccessibilitySettings.ReduceFlashes?0:.12f,true);
    }
    internal bool cierraVentana;
    internal bool actividadRapida;
    internal Habilidad habilidad;
    internal bool deActividad;
    bool taller;
    internal RectTransform anclaSuperior;
    internal Func<string> contenido;
    internal void MostrarActividad(){actividadRapida=deActividad=true;Entrar();}
    Image fondo;
    internal bool permiteFijar;
    internal float desfaseFila;
    bool fija;
    static NotaFichaLibro nota;
    Coroutine espera;
    static RectTransform ayuda;
    static LibroToque dueno;
    static TextMeshProUGUI detalle;
    public void Activar(){
        if(!isActiveAndEnabled || TryGetComponent<Button>(out var b) && !b.IsInteractable())return;
        if(permiteFijar && habilidad){
            if(fija){CerrarNota();return;}
            Sonar("Pulso");
            bool mantener=dueno==this && espera==null && nota!=null;
            if(dueno && dueno!=this)dueno.Salir(true);
            CancelarEspera();
            dueno=this;fija=true;
            if(cambio!=null){StopCoroutine(cambio);cambio=null;}
            if(!fondo)fondo=GetComponent<Image>();
            if(fondo)fondo.color=new Color(.84f,.51f,.19f,.22f);
            VerNota(mantener);
            if(fija)Canvas.preWillRenderCanvases+=nota.RevisarArea;
            return;
        }
        Sonar(cierraVentana?"Cierre":"Pulso",taller||GetComponentInParent<LibroCaravana>());Salir();click?.Invoke();
    }
    internal static void CerrarNota(){
        if(!dueno||!dueno.fija)return;
        Sonar("Cierre");dueno.Salir(true);
    }
    void CancelarEspera(){
        if(espera!=null){StopCoroutine(espera);espera=null;}
    }
    void VerNota(bool mantener){
        var canvas=GetComponentInParent<Canvas>();
        if(!canvas){Salir(true);return;}
        var lienzo=(RectTransform)canvas.rootCanvas.transform;
        if(nota==null||!nota.PerteneceA(lienzo)){
            nota?.Destruir();nota=new NotaFichaLibro(lienzo);mantener=false;
        }
        if(contenido!=null)consejo=contenido();
        nota.Mostrar(this,fija,mantener,ActualizarHabilidad);
    }
    public void OnPointerEnter(PointerEventData e){
        puntero=true;
        if(!actividadRapida)Entrar();
    }
    public void OnPointerExit(PointerEventData e){puntero=false;if(!teclado||!subrayado)Salir();}
    public void OnSelect(BaseEventData e){
        teclado=!(e is PointerEventData);
        if(teclado)Entrar();
    }
    public void OnDeselect(BaseEventData e){teclado=false;if(!puntero||!subrayado)Salir();}
    void OnDisable(){puntero=teclado=false;Salir(true);}
    void Entrar(){
        if(!isActiveAndEnabled || fija)return;
        taller=GetComponentInParent<LibroCaravana>();
        Sonar("Roce",taller||deActividad);
        if(subrayado)Foco(true);
        else if(marcar){if(!fondo)fondo=GetComponent<Image>();if(fondo)Animar(fondo.sprite?new Color(1,.88f,.65f,1):new Color(.98f,.66f,.26f,.30f));}
        if((contenido==null && string.IsNullOrWhiteSpace(consejo)) || (dueno && dueno.fija))return;
        if(dueno && dueno!=this)dueno.Salir();
        CancelarEspera();dueno=this;espera=StartCoroutine(Consejo());
    }
    Coroutine cambio;
    internal void MarcarSeleccion(bool activa){
        if(cambio!=null){StopCoroutine(cambio);cambio=null;}
        fondo=GetComponent<Image>();
        baseColor=activa?new Color(.75f,.46f,.18f,.23f):new Color(.13f,.08f,.04f,.12f);
        fondo.color=baseColor;
    }
    void Animar(Color destino){
        if(cambio!=null)StopCoroutine(cambio);
        if(Application.isPlaying && isActiveAndEnabled && !AccessibilitySettings.ReduceFlashes)cambio=StartCoroutine(Transicion(destino));
        else fondo.color=destino;
    }
    IEnumerator Transicion(Color destino){
        var origen=fondo.color;
        for(float u=0;u<1;u+=Time.unscaledDeltaTime/.125f){
            fondo.color=Color.Lerp(origen,destino,Mathf.SmoothStep(0,1,u));
            yield return null;
        }
        fondo.color=destino;cambio=null;
    }
    void Salir(bool forzar=false){
        if(fija&&!forzar)return;
        CancelarEspera();
        if(fija && nota!=null)Canvas.preWillRenderCanvases-=nota.RevisarArea;
        fija=false;
        if(subrayado)Foco(false);
        else if(fondo)Animar(baseColor);
        if(dueno!=this)return;
        dueno=null;
        nota?.Ocultar();
        if(ayuda)ayuda.gameObject.SetActive(false);
    }
    IEnumerator Consejo(){
        yield return new WaitForSecondsRealtime(actividadRapida?.09f:.22f);
        espera=null;
        if(dueno!=this||!isActiveAndEnabled||fija)yield break;
        if(habilidad||deActividad){
            VerNota(false);
            if(dueno==this)yield return nota.Aparecer();
            yield break;
        }
        var cv=GetComponentInParent<Canvas>();if(!cv)yield break;
        var r=(RectTransform)cv.rootCanvas.transform;
        if(!ayuda || ayuda.parent!=r){
            if(ayuda)Destroy(ayuda.gameObject);
            ayuda=Papel(r,"Consejo",0,0,420,100).rectTransform;
            var c=ayuda.gameObject.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=30000;
            ayuda.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            detalle=Texto(ayuda,"",18,15,384,70,17,Marfil,TextAlignmentOptions.MidlineLeft,false,true);
        }
        ayuda.SetAsLastSibling();ayuda.gameObject.SetActive(true);
        var capaConsejo=ayuda.GetComponent<Canvas>();
        capaConsejo.overrideSorting=true;capaConsejo.sortingOrder=30000;
        float ancho=Mathf.Min(390,r.rect.width-30);
        if(contenido!=null)consejo=contenido();
        detalle.spriteAsset=CampaignManager.Instance && CampaignManager.Instance.logDeCampania
            ? CampaignManager.Instance.logDeCampania.SpriteAssetCombate : null;
        detalle.text=consejo;
        float alto=Mathf.Min(r.rect.height-24,44+detalle.GetPreferredValues(consejo,ancho-44,10000).y);
        Lugar(detalle.rectTransform,22,18,ancho-44,alto-36);
        // Los pivotes no siempre están en el centro. Usar los bordes reales del control.
        var rt=(RectTransform)transform;
        var min=r.InverseTransformPoint(rt.TransformPoint(rt.rect.min));
        var max=r.InverseTransformPoint(rt.TransformPoint(rt.rect.max));
        float izq=Mathf.Min(min.x,max.x)-r.rect.xMin,der=Mathf.Max(min.x,max.x)-r.rect.xMin;
        float arriba=r.rect.yMax-Mathf.Max(min.y,max.y),abajo=r.rect.yMax-Mathf.Min(min.y,max.y);
        const float margen=14;
        float x=(izq+der-ancho)*.5f,y=(arriba+abajo-alto)*.5f;
        if(anclaSuperior)y=r.rect.yMax-r.InverseTransformPoint(anclaSuperior.TransformPoint(anclaSuperior.rect.max)).y-alto-margen;
        else if(der+ancho+2*margen<=r.rect.width)x=der+margen;
        else if(izq>=ancho+2*margen)x=izq-ancho-margen;
        else y=arriba>=alto+2*margen?arriba-alto-margen:abajo+margen;
        Lugar(ayuda,Mathf.Clamp(x,10,r.rect.width-ancho-10),Mathf.Clamp(y,10,r.rect.height-alto-10),ancho,alto);
        var g=ayuda.GetComponent<CanvasGroup>();g.alpha=0;
        while(dueno==this&&g&&g.alpha<1){g.alpha=Mathf.Min(1,g.alpha+Time.unscaledDeltaTime*9);yield return null;}
    }
    void ActualizarHabilidad(){
        if(this && dueno==this && isActiveAndEnabled)VerNota(true);
    }
}



// El texto comparte su placa con la vista de habilidades enlazadas. La cruz es
// hermana de esa placa para que HabilidadRefPopup no la copie en la referencia.
internal sealed class NotaFichaLibro
{
    readonly RectTransform raiz, caja, cierre;
    readonly Canvas capa;
    readonly CanvasGroup grupo;
    readonly GraphicRaycaster puntero;
    readonly TextMeshProUGUI texto;
    readonly Image placa;
    TooltipFolioCombate folioHabilidad;
    float origenX, finX, origenY;
    bool deActividad, rapida, deHabilidad;
    Vector2 area;
    internal bool PerteneceA(RectTransform lienzo) => caja && raiz==lienzo;

    internal NotaFichaLibro(RectTransform lienzo)
    {
        raiz=lienzo;
        caja=Caja(raiz,"Notas de habilidad",0,0,1,1);
        capa=caja.gameObject.AddComponent<Canvas>();
        grupo=caja.gameObject.AddComponent<CanvasGroup>();
        puntero=caja.gameObject.AddComponent<GraphicRaycaster>();
        placa=Papel(caja,"Consejo",0,0,1,1);
        Cubrir(placa.rectTransform);
        placa.pixelsPerUnitMultiplier=5.5f;
        placa.color=new Color(.92f,.94f,.96f,.985f);
        var sombra=placa.gameObject.AddComponent<Shadow>();
        sombra.effectDistance=new Vector2(1,-3);
        sombra.effectColor=new Color(0,0,0,.32f);
        texto=Texto(placa.transform,"",0,0,1,1,17,Marfil,TextAlignmentOptions.TopLeft,false,true);
        texto.enableAutoSizing=false;
        texto.overflowMode=TextOverflowModes.Overflow;
        Cubrir(texto.rectTransform);
        texto.rectTransform.offsetMin=new Vector2(15,10);
        texto.rectTransform.offsetMax=new Vector2(-32,-10);

        var zona=Imagen(caja,"Cerrar nota",0,0,30,30,null,Color.clear,true);
        cierre=zona.rectTransform;
        cierre.anchorMin=cierre.anchorMax=Vector2.one;
        cierre.anchoredPosition=new Vector2(-18,-18);
        var boton=zona.gameObject.AddComponent<Button>();
        boton.targetGraphic=zona;
        boton.navigation=new Navigation{mode=Navigation.Mode.None};
        boton.onClick.AddListener(LibroToque.CerrarNota);
        AtajoBotonMando.Asignar(zona.gameObject,GlifoMando.Este,new Vector2(0,.5f));
        var colores=boton.colors;
        zona.color=new Color(1,.74f,.4f,.14f);
        colores.normalColor=Color.clear;colores.highlightedColor=Color.white;
        colores.pressedColor=new Color(1,.85f,.5f,.6f);colores.fadeDuration=.09f;
        boton.colors=colores;
        foreach(float grados in new[]{-45f,45f}){
            var trazo=Imagen(cierre,"Aspa",7.5f,14.15f,15,1.7f,null,Oro);
            trazo.rectTransform.localRotation=Quaternion.Euler(0,0,grados);
        }
    }

    internal void Ocultar(){if(caja)caja.gameObject.SetActive(false);}
    internal void Destruir(){Ocultar();if(caja)Object.Destroy(caja.gameObject);}

    internal void Mostrar(LibroToque origen,bool fija,bool conservarLugar,Action refrescar)
    {
        caja.SetAsLastSibling();
        caja.gameObject.SetActive(true);
        // Los términos de juego se dibujan en su propio Canvas de orden 5000.
        capa.overrideSorting=true;capa.sortingOrder=4900;
        grupo.blocksRaycasts=puntero.enabled=placa.raycastTarget=texto.raycastTarget=fija;
        cierre.gameObject.SetActive(fija);
        grupo.alpha=fija||conservarLugar?1:0;
        deActividad=origen.deActividad;
        deHabilidad=!deActividad && origen.habilidad;
        rapida=origen.actividadRapida;
        texto.rectTransform.offsetMax=new Vector2(deActividad?-15:-32,-10);
        TerminoHoverDetector.AsegurarEn(texto,origen.habilidad,deActividad?null:refrescar);
        texto.spriteAsset=CampaignManager.Instance && CampaignManager.Instance.logDeCampania
            ? CampaignManager.Instance.logDeCampania.SpriteAssetCombate : null;
        // La grilla usa saltos vacíos al 40% para separar bloques. Dentro de
        // <line-height> TMP los expande a un renglón entero. Conservar las
        // líneas de contenido y su interlineado, quitando sólo esos espaciadores.
        string original=origen.consejo;
        string contenido=deActividad
            ? original.Replace("\\n","\n").Replace("\n\n","\n<size=25%>\n</size>")
                .Replace("<color=#0cca74>","<color=#E8BC80>").Replace("<color=#a8a8a8>","<color=#D2BA9A>")
            : original.Replace("<size=40%>\n</size>","").Replace("<size=15%>\n</size>","");
        if(deHabilidad)
        {
            if(!folioHabilidad) folioHabilidad=placa.gameObject.AddComponent<TooltipFolioCombate>();
            folioHabilidad.Preparar(texto,origen.habilidad,texto.spriteAsset,original,fija,true);
        }
        else
        {
            if(folioHabilidad) folioHabilidad.OcultarVista();
            texto.text=contenido;
        }
        if(!conservarLugar){
            var control=(RectTransform)origen.transform;
            var centro=raiz.InverseTransformPoint(control.TransformPoint(control.rect.center));
            var borde=raiz.InverseTransformPoint(control.TransformPoint(new Vector2(control.rect.xMin-origen.desfaseFila,control.rect.center.y)));
            origenX=borde.x-raiz.rect.xMin;
            finX=raiz.InverseTransformPoint(control.TransformPoint(control.rect.xMax,control.rect.center.y,0)).x-raiz.rect.xMin;
            origenY=raiz.rect.yMax-centro.y;
            var cam=capa.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:capa.rootCanvas.worldCamera;
            var pos=EntradaPuntero.Posicion;
            if(RectTransformUtility.RectangleContainsScreenPoint(control,pos,cam) &&
               RectTransformUtility.ScreenPointToLocalPointInRectangle(raiz,pos,cam,out var local))
                origenY=raiz.rect.yMax-local.y;
        }
        Ajustar();
    }

    internal void RevisarArea(){
        if(caja&&caja.gameObject.activeSelf && area!=raiz.rect.size)Ajustar();
    }

    void Ajustar(){
        area=raiz.rect.size;
        float disponible=Mathf.Max(96,area.x-24);
        float ancho=Mathf.Min(rapida?313:deActividad?410:deHabilidad?558:512,disponible);
        float alto;
        // Misma fuente e interlineado en los dos modos. Ampliar sólo si una
        // descripción extensa no entra en la altura disponible.
        float maxAlto=Mathf.Max(60,area.y-24);
        float maxAncho=Mathf.Min(deHabilidad?738:688,disponible);
        if(deHabilidad && folioHabilidad)
        {
            float reserva=cierre.gameObject.activeSelf ? 28f : 0f;
            while(ancho<maxAncho && folioHabilidad.Medir(ancho,Mathf.Infinity,false,reserva).y>maxAlto)
                ancho=Mathf.Min(ancho+64,maxAncho);
            alto=folioHabilidad.Medir(ancho,maxAlto,true,reserva).y;
        }
        else
        {
        do{
            caja.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,ancho);
            float contenido=texto.GetPreferredValues(texto.text,ancho-(deActividad?30:47),Mathf.Infinity).y;
            alto=Mathf.Max(40,Mathf.Ceil(contenido)+22);
            if(alto<=maxAlto||ancho>=maxAncho)break;
            ancho=Mathf.Min(ancho+64,maxAncho);
        }while(true);
        // Los iconos de TMP y las sangrías porcentuales necesitan el ancho
        // definitivo para que las segundas líneas también entren en el panel.
        caja.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,alto);
        texto.ForceMeshUpdate();
        alto=Mathf.Max(alto,Mathf.Ceil(texto.GetRenderedValues(false).y)+22);
        }
        float escala=Mathf.Min(1,maxAlto/alto);
        float w=ancho*escala,h=alto*escala;
        bool derecha=rapida || origenX<w+24 && finX+w+24<=area.x;
        float x=Mathf.Clamp(derecha?finX+12:origenX-w-12,12,Mathf.Max(12,area.x-w-12));
        float y=Mathf.Clamp(origenY-h*.42f,12,Mathf.Max(12,area.y-h-12));
        caja.localScale=Vector3.one*escala;
        Lugar(caja,x+(w-ancho)*.5f,y+(h-alto)*.5f,ancho,alto);
    }

    internal IEnumerator Aparecer(){
        while(grupo && grupo.gameObject.activeSelf && grupo.alpha<1){
            grupo.alpha=Mathf.Min(1,grupo.alpha+Time.unscaledDeltaTime*10);
            yield return null;
        }
    }
}
