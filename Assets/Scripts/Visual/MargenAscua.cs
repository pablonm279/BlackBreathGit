using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Una sola vista para el menú, campaña y combate. Coordenadas del original de 1600 × 900.
[DefaultExecutionOrder(-8500)]
public sealed partial class MargenAscua : MonoBehaviour
{
    static Color C(uint rgb,float a=1) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(255*Mathf.Clamp01(a)));
    static readonly Color Oro=C(0xdfb474),Claro=C(0xffe3a5),Marfil=C(0xf0e6ce),Tenue=C(0xc4b79f);
    static readonly Vector2 Centro=new(.5f,.5f);
    static readonly string[] Iconos={"juego","graficos","audio","controles","acceso","idioma","partidas"};
    static readonly string[] Secciones={
        "Jugabilidad|Gameplay|Jogabilidade|游戏设置","Gráficos|Graphics|Gráficos|图像","Audio|Audio|Áudio|音频",
        "Controles|Controls|Controles|控制","Accesibilidad|Accessibility|Acessibilidade|辅助功能",
        "Idioma|Language|Idioma|语言","Partidas|Saved games|Partidas|存档"};
    static int escape=-1;
    internal static bool ReservoEscape => escape==Time.frameCount;
    OpcionesCargarPlayerPrefsUI ui;
    RectTransform marco,contenido,ayuda,desplegable,modal,lienzo,velo,veloVertical;
    readonly List<(TMP_Text texto,float tamano)> medidas=new();
    CanvasGroup grupo;
    Button aplicar,restablecer;
    Image medallon;
    TMP_Text nombre,detalle;
    readonly List<Action<float>> fijas=new(),filas=new();
    readonly Dictionary<string,Sprite> recursos=new();
    float entrada,tiempoAyuda;
    int seccion,parte,pagina,idioma;
    bool construir,renovar;
    string ayudaActual;
    static float Curva(float f)=>1-Mathf.Pow(1-Mathf.Clamp01(f),3);
    bool Reducir=>AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes;
    string T(string opciones)
    {
        if(string.IsNullOrEmpty(opciones)||!opciones.Contains("|"))return opciones;
        var t=opciones.Split('|');
        return idioma>0&&idioma<=t.Length?t[idioma-1]:t[0];
    }
    public void Abrir(OpcionesCargarPlayerPrefsUI padre)
    {
        ui=padre;
        lienzo=(RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        // Mantener los paneles de lógica existentes y sus referencias serializadas.
        foreach(var g in GetComponents<Graphic>())g.enabled=false;
        foreach(Transform hijo in transform)
        {
            if(hijo==marco)continue;
            var grupoHijo=Grupo(hijo);
            grupoHijo.alpha=0;
            grupoHijo.blocksRaycasts=grupoHijo.interactable=false;
        }
        seccion=parte=pagina=0;
        construir=true;
        TRADU.IdiomaActualizado-=Traducido;
        TRADU.IdiomaActualizado+=Traducido;
    }
    void Traducido(int id)=>renovar=true;
    void OnDisable()
    {
        TRADU.IdiomaActualizado-=Traducido;
        TerminarPruebas();
        FinCaptura();
        if(marco)marco.gameObject.SetActive(false);
        if(ui && ui.PartidasMargen)ui.PartidasMargen.gameObject.SetActive(false);
        if(EventSystem.current && EventSystem.current.currentSelectedGameObject &&
           EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
            EventSystem.current.SetSelectedGameObject(null);
    }
    void Sonar(string id)=>SonidoInterfaz.Pedir(id);
    static CanvasGroup Grupo(Transform r)=>r.TryGetComponent<CanvasGroup>(out var g)?g:r.gameObject.AddComponent<CanvasGroup>();
    static void Quitar(ref RectTransform r)
    {
        if(r){r.gameObject.SetActive(false);Destroy(r.gameObject);}
        r=null;
    }
    static RectTransform Caja(Transform padre,string nombre,float x,float y,float w,float h)
    {
        var go=new GameObject(nombre,typeof(RectTransform));
        go.layer=padre.gameObject.layer;
        var r=(RectTransform)go.transform;
        r.SetParent(padre,false);
        r.anchorMin=r.anchorMax=new Vector2(0,1);
        r.pivot=Centro;r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,-y);
        return r;
    }
    Sprite Pieza(string id)
    {
        if(string.IsNullOrEmpty(id))return null;
        if(!recursos.TryGetValue(id,out var s))recursos[id]=s=Resources.Load<Sprite>("Ascua/"+id);
        return s;
    }
    Image Arte(Transform p,string id,float x,float y,float w,float h,Color c,bool captura=false)
    {
        var im=Caja(p,id??"Tinta",x,y,w,h).gameObject.AddComponent<Image>();
        im.sprite=Pieza(id);im.color=c;im.raycastTarget=captura;return im;
    }
    TMP_Text Texto(Transform p,string s,float x,float y,float w,float h,float tam,Color c,
        bool rotulo=false,TextAlignmentOptions a=TextAlignmentOptions.Center,bool varias=false)
    {
        var t=Caja(p,"Texto",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t,rotulo?TipografiaInterfaz.Rotulo:TipografiaInterfaz.Relato);
        t.fontStyle=rotulo?FontStyles.SmallCaps:FontStyles.Normal;
        t.enableAutoSizing=true;t.fontSize=t.fontSizeMax=tam/.95f;t.fontSizeMin=tam*.72f;
        t.textWrappingMode=varias?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
        t.alignment=a;t.color=c;t.text=s;t.raycastTarget=false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(t);
        medidas.Add((t,t.fontSizeMax));
        if(Cambio("letra"))AjustarTexto(t,t.fontSizeMax);
        return t;
    }
    Button Boton(Transform padre,string id,float x,float y,float w,float h,Action pulsar,Action foco=null,string sonido="Pulso")
    {
        var im=Arte(padre,null,x,y,w,h,Color.clear,true);
        im.name=id;
        var b=im.gameObject.AddComponent<Button>();
        b.targetGraphic=im;b.transition=Selectable.Transition.None;
        var luz=Arte(im.transform,"Luz",w*.5f,h*.5f,w,h,Color.clear);
        var hover=im.gameObject.AddComponent<FocoMargen>();
        hover.luz=luz;
        RespuestaSonoraUI.Vincular(b,sonido=="Cierre"?"Cierre":"Pulso");
        hover.entrar=()=>{if(b.interactable){Sonar("Roce");foco?.Invoke();}};
        hover.pulsar=()=>{if(b.interactable){pulsar?.Invoke();}};
        b.onClick.AddListener(()=>hover.pulsar?.Invoke());
        return b;
    }
    void Animar(Transform t,float demora,List<Action<float>> lista)
    {
        var r=(RectTransform)t;
        var g=Grupo(r);g.alpha=0;
        float inicio=Time.unscaledTime;Vector2 pos=r.anchoredPosition;
        lista.Add(dt=>{
            if(!r||g.alpha>=1)return;
            float a=Reducir?1:Curva((Time.unscaledTime-inicio-demora)/.24f);
            g.alpha=a;r.anchoredPosition=pos+Vector2.left*(11*(1-a));
        });
    }
    void Ajustar()
    {
        // Compensar escalas heredadas de la pausa y de los canvas de cada escena.
        var rect=lienzo.rect;
        var centro=transform.InverseTransformPoint(lienzo.TransformPoint(rect.center));
        var ancho=transform.InverseTransformVector(lienzo.TransformVector(Vector3.right*rect.width)).magnitude;
        var alto=transform.InverseTransformVector(lienzo.TransformVector(Vector3.up*rect.height)).magnitude;
        // Dejar margen incluso al 110 %. El velo sigue cubriendo todo el lienzo.
        float k=Mathf.Min(1.08f,Mathf.Min(rect.width/1600,rect.height/900));
        if(k<.001f)return;
        marco.localPosition=centro;
        marco.localScale=new Vector3(k*ancho/rect.width,k*alto/rect.height,1);
        // La veladura ocupa también las franjas adicionales en 4:3 y ultrapanorámico.
        var tamano=rect.size/k;
        if(velo && velo.sizeDelta!=tamano)velo.sizeDelta=veloVertical.sizeDelta=tamano;
    }
    void Construir()
    {
        Quitar(ref desplegable);Quitar(ref modal);Quitar(ref marco);
        fijas.Clear();filas.Clear();medidas.Clear();
        if(idioma==TRADU.IdiomaChinoSimplificado)ChineseFontFallback.EnsureRegistered();
        marco=Caja(transform,"Margen",0,0,1600,900);
        marco.anchorMax=marco.anchorMin=Centro;
        marco.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
        grupo=Grupo(marco);grupo.alpha=0;entrada=Time.unscaledTime;
        Arte(marco,null,800,450,12000,8000,C(0x090806,.10f),true);
        // En espacio lineal el texto claro de un evento aún atraviesa los velos.
        // El refuerzo sigue al contenido incluso en pantallas ultrapanorámicas.
        bool enPartida=CampaignManager.Instance || BattleManager.Instance || SonidoInterfaz.EnCombate;
        var fondo=Caja(marco,"Fondo de lectura",800,450,1800,1040).gameObject.AddComponent<FondoLecturaMargen>();
        fondo.color=C(0x100e0c,enPartida ? .95f : .90f);
        fondo.raycastTarget=false;
        veloVertical=Arte(marco,"Margen/VeloVertical",800,450,1600,900,Color.white).rectTransform;
        velo=Arte(marco,"Margen/Velo",800,450,1600,900,Color.white).rectTransform;
        Ajustar();
        var halo=Arte(marco,"Luz",211,108,254,111,C(0xdc722f,.32f));
        Arte(marco,"Ascua",211,108,49,49,Claro);
        fijas.Add(dt=>halo.color=C(0xdc722f,Reducir?.23f:.26f+.08f*Mathf.Sin(Time.unscaledTime*1.2f)));
        Texto(marco,T("Opciones|Options|Opções|选项"),211,177,320,65,52,Claro,true).characterSpacing=4;
        Arte(marco,"Separador",211,232,298,26,Claro);
        Arte(marco,"Linea",394,416,676,1,Oro).rectTransform.localRotation=Quaternion.Euler(0,0,-90);
        for(int i=0;i<Iconos.Length;i++)if(Disponible(i))Pestana(i);
        if(CampaignManager.Instance && !SonidoInterfaz.EnCombate)
            Arte(marco,null,800,2779,12000,4000,C(0x100e0c));
        Arte(marco,null,800,779,1440,1,C(0xc7995f,.58f));
        var volver=Boton(marco,"Volver",166,829,184,58,Volver,null,"Cierre");
        Arte(volver.transform,"Navegacion",34,29,52,20,Claro).rectTransform.localScale=new Vector3(-1,1,1);
        Texto(volver.transform,T("Volver|Back|Voltar|返回"),133,29,100,48,22,Marfil,true);
        if(CampaignManager.Instance || BattleManager.Instance)
        {
            var menu=Boton(marco,"Menu",412,829,228,52,()=>Pendientes(()=>ConfirmarSalida(false)));
            Texto(menu.transform,T("Menú principal|Main menu|Menu principal|主菜单"),114,26,220,42,20,Tenue,true);
        }
        var salir=Boton(marco,"Salir",607,829,148,52,()=>Pendientes(()=>ConfirmarSalida(true)));
        Texto(salir.transform,T("Salir|Quit|Sair|退出"),74,26,140,42,20,Tenue,true);
        var manual=transform.Find("bt_guardar")?.GetComponent<Button>();
        if(manual)
        {
            var guardar=Boton(marco,"Guardar",772,829,155,52,AbrirPartidas,null,"Ruta");
            var rotulo=Texto(guardar.transform,T("Guardar…|Save…|Salvar…|保存…"),77,26,150,42,20,Tenue,true);
            fijas.Add(dt=>{
                guardar.interactable=manual && manual.isActiveAndEnabled && manual.interactable;
                rotulo.alpha=guardar.interactable?1:.4f;
            });
        }
        restablecer=Boton(marco,"Restablecer",1017,829,274,60,Restaurar);
        Arte(restablecer.transform,"Margen/volver",18,30,24,24,Oro);
        Texto(restablecer.transform,T("Restablecer sección|Reset section|Redefinir seção|重置本页"),156,30,231,48,20,Marfil,true);
        aplicar=Boton(marco,"Aplicar",1345,829,350,73,Aplicar);
        Arte(aplicar.transform,"Partir",175,36,350,70,Color.white);
        Texto(aplicar.transform,T("Aplicar cambios|Apply changes|Aplicar alterações|应用更改"),175,36,193,35,20,Claro,true);
        DibujarSeccion();
    }
    bool Disponible(int i)=>i!=5 || !CampaignManager.Instance;
    void Pestana(int i)
    {
        var b=Boton(marco,Iconos[i],225,316.5f+61*(i==6&&!Disponible(5)?5:i),306,55,()=>Ir(i),null,"Ruta");
        var t=b.transform;
        var tinta=Arte(t,"Pincel",153,27,326,55,Color.clear);
        var foco=Arte(t,"Foco",-8,27,28,28,Claro);
        Arte(t,"Margen/"+Iconos[i],36,27,32,32,Oro);
        var texto=Texto(t,T(Secciones[i]),188,27,230,46,26,Tenue,true,TextAlignmentOptions.Left);
        var hover=t.GetComponent<FocoMargen>();
        fijas.Add(dt=>{
            bool activo=seccion==i;
            foco.enabled=activo;
            texto.color=activo||hover.dentro?Claro:Tenue;
            tinta.color=C(0xffffff,Mathf.MoveTowards(tinta.color.a,activo?.32f:hover.dentro?.14f:0,dt*2.8f));
        });
        Animar(t,i*.033f,fijas);
        if(i==0||i==6)InsigniaGlifoMando.Asegurar(b.gameObject,i==0?GlifoMando.HombroIzq:GlifoMando.HombroDer,new Vector2(.96f,.5f));
    }
    void Ir(int i){seccion=i;pagina=parte=0;DibujarSeccion();}
    internal void AbrirPartidas()=>Ir(6);
    void Update()
    {
        if(!ui||construir)return;
        if(EntradaMando.EscapeDown())
        {
            Sonar("Cierre");
            escape=Time.frameCount;
            if(modal)CerrarModal();
            else if(desplegable)Quitar(ref desplegable);
            else Volver();
            return;
        }
        if(capturando)
        {
            var k=Hotkeys.PollPressedKey();
            if(k!=KeyCode.None)Asignar(k);
            return;
        }
        if(!modal&&!desplegable&&EntradaMando.HayMando)
        {
            int d=EntradaMando.PaginaAnteriorDown()?-1:EntradaMando.PaginaSiguienteDown()?1:0;
            if(d!=0){
                int siguiente=(seccion+7+d)%7;
                if(!Disponible(siguiente))siguiente=(siguiente+7+d)%7;
                Sonar("Ruta");Ir(siguiente);
            }
        }
    }
    void LateUpdate()
    {
        if(!ui)return;
        if(construir||renovar)
        {
            idioma=TRADU.i?TRADU.i.nIdioma:PlayerPrefs.GetInt("nIdioma",1);
            if(construir)Leer();
            construir=renovar=false;
            Construir();
        }
        if(!marco)return;
        Ajustar();
        float dt=Time.unscaledDeltaTime;
        grupo.alpha=Reducir?1:Curva((Time.unscaledTime-entrada)/.24f);
        foreach(var animar in fijas)animar(dt);
        foreach(var animar in filas)animar(dt);
        if(ayuda)
        {
            float a=Reducir?1:Curva((Time.unscaledTime-tiempoAyuda)/.16f);
            Grupo(ayuda).alpha=a;
            ayuda.anchoredPosition=new Vector2(1339,-439-7*(1-a));
            medallon.rectTransform.localRotation=Quaternion.Euler(0,0,6*(1-a));
        }
    }
}

internal sealed class FondoLecturaMargen : MaskableGraphic
{
    // Opacidad uniforme sobre las tres columnas y el pie. Fundir sólo los bordes.
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r=rectTransform.rect;
        for(int y=0;y<4;y++)
        for(int x=0;x<4;x++)
        {
            float px=x<2 ? r.xMin+x*160 : r.xMax-(3-x)*160;
            float py=y<2 ? r.yMin+y*95 : r.yMax-(3-y)*95;
            bool borde=x==0 || x==3 || y==0 || y==3;
            vh.AddVert(new Vector3(px,py,0),borde ? Color.clear : color,Vector2.zero);
            int i=y*4+x;
            if(x==0 || y==0)continue;
            vh.AddTriangle(i-5,i-1,i);
            vh.AddTriangle(i-5,i,i-4);
        }
    }
}

internal sealed class FocoMargen:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    internal Action entrar,pulsar;
    internal Image luz;
    bool seleccionado;
    internal bool dentro;
    public void OnPointerEnter(PointerEventData e){dentro=true;entrar?.Invoke();}
    public void OnPointerExit(PointerEventData e){dentro=false;}
    public void OnSelect(BaseEventData e){seleccionado=true;if(!dentro)entrar?.Invoke();}
    public void OnDeselect(BaseEventData e){seleccionado=false;}
    void Update()
    {
        if(!luz||luz.rectTransform.rect.width>2000)return;
        float meta=dentro||seleccionado?.21f:0;
        if(Mathf.Abs(meta-luz.color.a)<.001f)return;
        luz.color=new Color(1,.63f,.25f,Mathf.MoveTowards(luz.color.a,meta,Time.unscaledDeltaTime*1.6f));
    }
}
