using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Presentación del estado inferior derecho. El mapa decide qué control usar.</summary>
internal sealed class ViajeAscuaCampania : MonoBehaviour
{
    internal const float Margen=174, CentroY=92, Diametro=168;
    static readonly Color Marfil = new Color32(247,226,189,255);
    RectTransform viaje, combate, descanso;
    TMP_Text dia,hora,nombre;
    RawImage icono,marco,halo;
    UnityEngine.UI.Outline contorno;
    RelojDeMarcha arco;
    Animator giroArena;
    RectTransform arena;
    float velocidadArena;
    bool reduccion;
    int idioma=-1,ultimoDia=-1,minuto=-1;
    enum Estado { Ninguno, Campamento, Batalla, Villa, Viaje, Entrar }
    Estado anterior=(Estado)(-1);

    internal static void Instalar(Transform canvas)
    {
        if (!canvas || !(canvas.Find("V2-PanelViaje") is RectTransform panel) || panel.GetComponent<ViajeAscuaCampania>()) return;
        var relojBase=panel.Find("RelojHora") ?? panel.Find("RelojRota");
        var hora=panel.Find("Dia")?.GetComponent<TMP_Text>() ?? relojBase?.Find("dia")?.GetComponent<TMP_Text>();
        var a=panel.Find("RellenoCirculoFondoRELOJ") as RectTransform;
        var b=panel.Find("RellenoCirculoFondoBatalla") as RectTransform;
        var c=panel.Find("RellenoCirculoFondoDescanso") as RectTransform;
        if (!hora || !a || !b || !c || !b.GetComponent<Button>() || !c.GetComponent<Button>()) return;
        if (relojBase)
        {
            // CampaignManager sigue escribiendo fecha y fill original. Ocultar solo su dibujo.
            if (!relojBase.TryGetComponent<CanvasGroup>(out var grupo))
                grupo=relojBase.gameObject.AddComponent<CanvasGroup>();
            if (grupo) { grupo.alpha=0; grupo.interactable=grupo.blocksRaycasts=false; }
        }
        if (!relojBase || !hora.transform.IsChildOf(relojBase)) hora.enabled=false;
        panel.gameObject.AddComponent<ViajeAscuaCampania>().Crear(a,b,c);
    }

    void Crear(RectTransform a,RectTransform b,RectTransform c)
    {
        viaje=a;combate=b;descanso=c;
        // También antes del primer layout y en partidas con tutorial clásico.
        var panel=(RectTransform)transform;
        Vector2 centro=new Vector2(-Margen,CentroY)-panel.anchoredPosition;
        arena=a.Find("Reloj") as RectTransform;
        giroArena=arena ? arena.GetComponent<Animator>() : null;
        velocidadArena=giroArena ? giroArena.speed : 1f;
        foreach(var r in new[]{a,b,c}){
            foreach(var g in r.GetComponentsInChildren<Graphic>(true)){
                g.enabled=false;g.raycastTarget=false;
            }
            r.localRotation=Quaternion.identity;
            r.localScale=Vector3.one;
            Pos(r,centro.x,centro.y,Diametro,Diametro);
            if(r.TryGetComponent<TutorialTarget>(out var objetivo))objetivo.rectTransform=r;
            if(!r.TryGetComponent<Button>(out var boton))continue;
            if(r==a){boton.enabled=false;continue;}
            var zona=r.GetComponent<Image>() ?? r.gameObject.AddComponent<Image>();
            zona.enabled=zona.raycastTarget=true;
            zona.color=Color.clear;zona.raycastPadding=Vector4.zero;
            boton.transition=Selectable.Transition.None;
            boton.targetGraphic=zona;
            r.gameObject.AddComponent<ViajeAscuaFoco>().Preparar(boton,this);
        }
        var esfera=Nueva(transform,"Esfera de marcha");
        Pos(esfera,centro.x,centro.y,Diametro,Diametro);
        // La zona del amanecer recibe el hover por delante de los botones de escena.
        // El resto de la esfera deja pasar los eventos hasta la acción del nodo.
        Construir(esfera);
        a.SetAsLastSibling();
        if(arena){
            Pos(arena,0,10,39,39);
            arena.localScale=Vector3.one;
            var silueta=Nueva(arena,"Arena");
            Pos(silueta,0,0,39,39);
            var g=silueta.gameObject.AddComponent<IconoViajeAscua>();
            g.color=Marfil;g.raycastTarget=false;
        }
        Actualizar();
    }

    void Construir(RectTransform esfera){
        RawImage Arte(string recurso,float y,float w,float h){
            var r=Nueva(esfera,recurso);Pos(r,0,y,w,h);
            var imagen=r.gameObject.AddComponent<RawImage>();
            imagen.texture=Resources.Load<Texture2D>("Imagenes/"+recurso);
            imagen.raycastTarget=false;
            return imagen;
        }
        marco=Arte("EsferaMarcha",-3,352,176);
        var anillo=Nueva(esfera,"Horas transcurridas");
        Pos(anillo,0,0,154,154);
        arco=anillo.gameObject.AddComponent<RelojDeMarcha>();
        arco.raycastTarget=false;
        arco.esferaCampania=true;
        CrearMarcaAmanecer(esfera);
        halo=CrearLuz(esfera,0,11,91,69,Color.clear);
        dia=Texto(esfera,"Día",0,43,77,21,17,true);
        icono=Arte("IconosMarcha",11,58,58);
        contorno=icono.gameObject.AddComponent<UnityEngine.UI.Outline>();
        contorno.effectDistance=new Vector2(1.25f,-1.25f);
        contorno.enabled=false;
        hora=Texto(esfera,"Hora",0,-23,90,29,27,false);
        nombre=Texto(esfera,"Acción",0,-61,72,23,18,false);
    }

    static RawImage CrearLuz(RectTransform padre,float x,float y,float w,float h,Color color){
        var luz=Nueva(padre,"Resplandor");
        Pos(luz,x,y,w,h);
        var imagen=luz.gameObject.AddComponent<RawImage>();
        imagen.texture=Resources.Load<Texture2D>("Ascua/Luz");
        imagen.raycastTarget=false;
        imagen.color=color;
        return imagen;
    }

    static string ConsumoAlAmanecer(){
        var cm=CampaignManager.Instance;
        if(!cm)return string.Empty;
        int n=cm.DebugIgnorarCombatesActivo?0:Mathf.Min(Mathf.Max(0,cm.GetSuministrosActuales()),(int)cm.ObtenerConsumoDiarioSuministros());
        return BitacoraTextos.T(
            n==1?"Se consumirá 1 suministro al amanecer.":$"Se consumirán {n} suministros al amanecer.",
            n==1?"1 supply will be consumed at dawn.":$"{n} supplies will be consumed at dawn.",
            n==1?"1 suprimento será consumido ao amanhecer.":$"{n} suprimentos serão consumidos ao amanhecer.",
            $"黎明时将消耗 {n} 份补给。");
    }

    static void CrearMarcaAmanecer(RectTransform esfera){
        var direccion=RelojDeMarcha.Direccion(CampaignManager.HoraFinNoche);
        var marca=Nueva(esfera,"Consumo diario al amanecer");
        Pos(marca,direccion.x*87,direccion.y*87,66,36);
        var zona=marca.gameObject.AddComponent<Image>();
        zona.color=Color.clear;
        zona.raycastTarget=true;
        var ayuda=LibroUI.Toque(marca.gameObject);
        ayuda.contenido=ConsumoAlAmanecer;
        ayuda.anclaSuperior=esfera;

        // Filete oscuro para que la señal se distinga también sobre el arco lleno.
        void Trazo(float x,float w,float h,Color color,bool rombo=false){
            var r=Nueva(marca,rombo?"Rombo":"Marca");
            Pos(r,x,0,w,h);
            if(rombo)r.localRotation=Quaternion.Euler(0,0,45);
            var im=r.gameObject.AddComponent<Image>();
            im.raycastTarget=false;
            im.color=color;
        }
        Color tinta=new Color32(55,28,9,255);
        Trazo(-21,23,5,tinta);
        Trazo(-15,9,9,tinta,true);
        Trazo(-21,21,2.5f,new Color32(255,221,143,255));
        Trazo(-15,6,6,new Color32(255,237,177,255),true);
        CrearLuz(marca,16,0,42,39,new Color(1,.65f,.22f,.37f));
        var caja=Nueva(marca,"Suministros");
        Pos(caja,16,0,30,30);
        var imagen=caja.gameObject.AddComponent<Image>();
        imagen.sprite=Resources.Load<Sprite>("Imagenes/RecursosSprites/suministros");
        imagen.preserveAspect=true;
        imagen.raycastTarget=false;
        imagen.canvasRenderer.SetColor(new Color(1.35f,1.28f,1.19f));
    }

    internal void Realzar(float foco,float presion,bool quieto){
        halo.color=new Color(1,.55f,.12f,.42f*foco);
        contorno.enabled=foco>0;
        if(contorno.enabled)contorno.effectColor=new Color(1,.68f,.21f,.96f*foco);
        icono.canvasRenderer.SetColor(Color.Lerp(Color.white,new Color(1.28f,1.2f,1.12f),foco));
        marco.color=Color.Lerp(Color.white,new Color(1.3f,1.21f,1.09f),foco);
        nombre.color=Color.Lerp(Marfil,Color.white,foco);
        icono.rectTransform.localScale=Vector3.one*(quieto?1:1+.07f*foco-.05f*presion);
    }

    internal void AgregarAcceso(RectTransform modal,UnityEngine.Events.UnityAction entrar){
        var acceso=Nueva(modal,"EntrarVilla");
        var imagen=acceso.gameObject.AddComponent<Image>();
        imagen.color=Color.clear;
        var boton=acceso.gameObject.AddComponent<Button>();
        boton.targetGraphic=imagen;
        boton.onClick.AddListener(entrar);
        acceso.gameObject.AddComponent<ViajeAscuaFoco>().Preparar(boton,this);
        accesoVilla=acceso;
        AlinearAcceso();
    }
    RectTransform accesoVilla;
    void AlinearAcceso(){
        if(!accesoVilla)return;
        var esfera=marco.rectTransform.parent;
        accesoVilla.position=esfera.position;
        accesoVilla.sizeDelta=Vector2.one*(Diametro*esfera.lossyScale.x/accesoVilla.parent.lossyScale.x);
    }
    void LateUpdate(){Actualizar();AlinearAcceso();}
    void Actualizar(){
        var cm=CampaignManager.Instance;
        if(!cm)return;
        bool enViaje=viaje && viaje.gameObject.activeSelf;
        var estado=enViaje?Estado.Viaje:combate && combate.gameObject.activeSelf?Estado.Batalla:
            descanso && descanso.gameObject.activeSelf?Estado.Campamento:
            cm.scMapaManager && cm.scMapaManager.nodoActual && cm.scMapaManager.nodoActual.tipoNodo==4?Estado.Villa:Estado.Ninguno;
        var actual=BitacoraTextos.Idioma;
        int hoy=cm.ObtenerDiaCalendario();
        if(ultimoDia!=hoy || idioma!=actual){
            dia.text=BitacoraTextos.T("Día","Day","Dia","第")+" "+hoy;
            ultimoDia=hoy;
        }
        float h=cm.ObtenerHoraActual();
        int m=Mathf.RoundToInt(h*60)%1440;
        if(m!=minuto){
            minuto=m;hora.text=cm.FormatearHoraCampania(h);
            arco.Mostrar(0,m/60f);
        }
        if(estado==Estado.Villa && cm.ObtenerAsentamientoManager() is AsentamientoManager villa && villa.PuedeRetomarVisita)estado=Estado.Entrar;
        if(estado!=anterior || idioma!=actual){
            anterior=estado;idioma=actual;
            Realzar(0,0,true);
            icono.enabled=!enViaje;
            icono.uvRect=estado switch{
                Estado.Campamento=>new Rect(0,.5f,.5f,.5f),
                Estado.Batalla=>new Rect(.5f,.5f,.5f,.5f),
                Estado.Villa or Estado.Entrar=>new Rect(0,0,.5f,.5f),
                _=>new Rect(.5f,0,.5f,.5f)
            };
            nombre.text=estado switch{
                Estado.Campamento=>BitacoraTextos.T("Acampar","Camp","Acampar","扎营"),
                Estado.Batalla=>BitacoraTextos.T("Combatir","Battle","Combater","战斗"),
                Estado.Viaje=>BitacoraTextos.T("Viajando","Traveling","Viajando","行进中"),
                Estado.Entrar=>BitacoraTextos.T("Entrar","Enter","Entrar","进入"),
                Estado.Villa=>BitacoraTextos.T("Villa","Town","Vila","村庄"),
                _=>BitacoraTextos.T("Mapa","Map","Mapa","地图")
            };
        }
        bool reducir=AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceShake;
        if(giroArena && reducir!=reduccion)
        {
            giroArena.speed=reducir?0:velocidadArena;
            reduccion=reducir;
        }
        if(arena && reducir && enViaje) arena.localRotation=Quaternion.identity;
    }

    static RectTransform Nueva(Transform padre,string nombre)
    {
        var r=new GameObject(nombre,typeof(RectTransform)).GetComponent<RectTransform>();
        r.gameObject.layer=padre.gameObject.layer;
        r.SetParent(padre,false);
        return r;
    }
    static void Pos(RectTransform r,float x,float y,float w,float h)
    {
        r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
    }
    static TMP_Text Texto(Transform padre,string nombre,float x,float y,float w,float h,float tam,bool numero)
    {
        var r=Nueva(padre,nombre);Pos(r,x,y,w,h);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t,numero?TipografiaInterfaz.Datos:TipografiaInterfaz.Rotulo);
        t.fontSize=tam;t.enableAutoSizing=true;t.fontSizeMax=tam;t.fontSizeMin=tam*.64f;
        t.overflowMode=TextOverflowModes.Ellipsis;t.textWrappingMode=TextWrappingModes.NoWrap;
        t.alignment=TextAlignmentOptions.Midline;
        t.color=numero?new Color32(215,194,158,255):Marfil;t.richText=false;t.raycastTarget=false;
        return t;
    }

}

/// <summary>El realce no cambia el rectángulo de entrada ni el punto del tutorial.</summary>
internal sealed class ViajeAscuaFoco : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    Button boton;
    ViajeAscuaCampania vista;
    bool dentro,foco,pulsado;
    float golpe,mezcla,retroceso;
    internal void Preparar(Button b,ViajeAscuaCampania v){boton=b;vista=v;}
    public void OnPointerEnter(PointerEventData e)=>dentro=true;
    public void OnPointerExit(PointerEventData e){dentro=false;pulsado=false;}
    public void OnPointerDown(PointerEventData e)
    { if(e.button==PointerEventData.InputButton.Left && boton && boton.IsInteractable())pulsado=true; }
    public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)pulsado=false;}
    public void OnSelect(BaseEventData e)
    {
        foco=e is not PointerEventData;
        // Los eventos persistentes de ratón mantienen su audio. Foco de mando no los reproduce.
        if(e is not PointerEventData && !dentro && boton && boton.IsInteractable())LibroUI.Sonar("Roce");
    }
    public void OnDeselect(BaseEventData e)=>foco=false;
    public void OnSubmit(BaseEventData e)
    { if(boton && boton.IsInteractable())golpe=Time.unscaledTime+.11f; }
    void OnDisable(){ dentro=foco=pulsado=false;golpe=mezcla=retroceso=0; }
    void Update()
    {
        if(!boton || !vista)return;
        bool habil=boton.IsInteractable();
        bool presiona=habil && (pulsado || Time.unscaledTime<golpe);
        float f=habil && (dentro||foco||presiona)?1f:0f;
        float q=presiona?1f:0f;
        bool quieto=AccessibilitySettings.ReduceShake || AccessibilitySettings.ReduceCameraSway;
        bool colorRapido=quieto || AccessibilitySettings.ReduceFlashes;
        mezcla=colorRapido?f:Mathf.MoveTowards(mezcla,f,Time.unscaledDeltaTime*7f);
        retroceso=colorRapido?q:Mathf.MoveTowards(retroceso,q,Time.unscaledDeltaTime*13f);
        float k=Mathf.SmoothStep(0,1,mezcla);
        vista.Realzar(k,retroceso,quieto);
    }
}

/// <summary>Reloj de arena animado durante el viaje.</summary>
internal sealed class IconoViajeAscua : MaskableGraphic
{
    static readonly Vector2[][] Arena =
    {
        new[]{new Vector2(5,3.5f),new Vector2(19,3.5f)},
        new[]{new Vector2(5,20.5f),new Vector2(19,20.5f)},
        new[]{new Vector2(7.2f,4),new Vector2(7.2f,7),new Vector2(8.7f,9.2f),new Vector2(12,12),
            new Vector2(8.7f,14.8f),new Vector2(7.2f,17),new Vector2(7.2f,20)},
        new[]{new Vector2(16.8f,4),new Vector2(16.8f,7),new Vector2(15.3f,9.2f),new Vector2(12,12),
            new Vector2(15.3f,14.8f),new Vector2(16.8f,17),new Vector2(16.8f,20)}
    };
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r=GetPixelAdjustedRect();
        float k=Mathf.Min(r.width,r.height)/24f;
        Vector2 Convertir(Vector2 p)=>r.center+new Vector2(p.x-12,12-p.y)*k;
        foreach(var tramo in Arena)
        for(int j=1;j<tramo.Length;j++)
        {
            Vector2 a=Convertir(tramo[j-1]),b=Convertir(tramo[j]);
            Vector2 v=(b-a).normalized;
            Vector2 d=new Vector2(-v.y,v.x)*(.80f*k);
            a-=v*(.22f*k);b+=v*(.22f*k);
            Cuad(vh,a-d,a+d,b+d,b-d,color);
        }
        Tri(vh,Convertir(new Vector2(9.2f,17.6f)),Convertir(new Vector2(12,15)),Convertir(new Vector2(14.8f,17.6f)),color);
    }
    static void Tri(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color32 t)
    {
        int i=v.currentVertCount;
        v.AddVert(a,t,Vector2.zero);v.AddVert(b,t,Vector2.zero);v.AddVert(c,t,Vector2.zero);
        v.AddTriangle(i,i+1,i+2);
    }
    static void Cuad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 t)
    {
        int i=v.currentVertCount;
        v.AddVert(a,t,Vector2.zero);v.AddVert(b,t,Vector2.zero);v.AddVert(c,t,Vector2.zero);v.AddVert(d,t,Vector2.zero);
        v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
    }
}
