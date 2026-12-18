using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Presentación del estado inferior derecho. El mapa decide qué control usar.</summary>
internal sealed class ViajeAscuaCampania : MonoBehaviour
{
    // Mismo espacio de la barra: unidades de diseño, no píxeles de pantalla.
    static readonly Vector2 Ancla = new(-45f, 239f);
    static readonly Vector2 Tamano = new(232f, 112f);
    static readonly Color Marco = new Color32(131,99,63,255);
    static readonly Color MarcoFoco = new Color32(221,171,104,255);
    static readonly Color Placa = new Color32(43,32,23,255);
    static readonly Color PlacaFoco = new Color32(58,42,28,255);
    static readonly Color Marfil = new Color32(247,226,189,255);

    TMP_Text reloj;
    Tarjeta reposo, viaje, combate, descanso;
    Animator giroArena;
    RectTransform arena;
    float velocidadArena;
    bool reduccion;
    string ultimaFecha;
    int idioma = -1;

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
        panel.gameObject.AddComponent<ViajeAscuaCampania>().Crear(hora,a,b,c);
    }

    void Crear(TMP_Text hora,RectTransform a,RectTransform b,RectTransform c)
    {
        reloj=hora;
        arena=a.Find("Reloj") as RectTransform;
        giroArena=arena ? arena.GetComponent<Animator>() : null;
        velocidadArena=giroArena ? giroArena.speed : 1f;
        reposo=CrearTarjeta(Nueva(transform,"Hora sin acción"),0,new Color32(194,167,110,255),null);
        viaje=CrearTarjeta(a,1,new Color32(204,176,123,255),arena);
        combate=CrearTarjeta(b,2,new Color32(237,168,122,255),null);
        descanso=CrearTarjeta(c,3,new Color32(234,211,151,255),null);
        // El tutorial y los atajos retienen exactamente las instancias y eventos ya registrados.
        if (b.TryGetComponent<TutorialTarget>(out var marca)) marca.rectTransform=b;
        if (c.TryGetComponent<TutorialTarget>(out var marcaCamp)) marcaCamp.rectTransform=c;
        Actualizar();
    }

    Tarjeta CrearTarjeta(RectTransform rect,int tipo,Color acento,RectTransform giratorio)
    {
        var boton=rect.GetComponent<Button>();
        var zona=rect.GetComponent<Image>();
        if (!zona) zona=rect.gameObject.AddComponent<Image>();
        zona.enabled=true; zona.sprite=null; zona.overrideSprite=null;
        zona.type=Image.Type.Simple; zona.color=Color.clear;
        zona.raycastPadding=Vector4.zero;
        zona.raycastTarget=tipo==2 || tipo==3;
        if (boton)
        {
            boton.transition=Selectable.Transition.None;
            boton.targetGraphic=zona;
            if(tipo==1) boton.enabled=false;
        }
        foreach(var actual in rect.GetComponentsInChildren<Graphic>(true))
            if(actual!=zona) { actual.enabled=false; actual.raycastTarget=false; }

        rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
        rect.anchoredPosition=Ancla;rect.sizeDelta=Tamano;
        var borde=Plano(rect,"Marco",0,0,Tamano.x,Tamano.y,Marco);
        var placa=Plano(rect,"Placa",0,0,Tamano.x-4,Tamano.y-4,Placa);
        var remache=Plano(rect,"Remache",-75,55,8,8,Marco);
        remache.rectTransform.localRotation=Quaternion.Euler(0,0,45);

        var tar=new Tarjeta { rect=rect };
        if (tipo==0)
        {
            tar.hora=Texto(rect,"Día y hora",0,0,195,39,26,true);
            tar.hora.alignment=TextAlignmentOptions.Center;
            return tar;
        }

        RectTransform columna=rect;
        if(tipo==2)
        {
            // Limitar solo el arte a la columna entre placa y filete; no recortar el boton.
            const float limiteDerecho=33f-130f*.5f;
            float limiteIzquierdo=-Tamano.x*.5f+4f;
            columna=Nueva(rect,"Columna insignia de batalla");
            Pos(columna,(limiteDerecho+limiteIzquierdo)*.5f,0,limiteDerecho-limiteIzquierdo,Tamano.y-8f);
            columna.gameObject.AddComponent<RectMask2D>();
        }
        var disco=Nueva(columna,"Insignia");
        Pos(disco,tipo==2?0:-75,0,60,60);
        var selloBatalla=tipo==2?Resources.Load<Texture2D>("Imagenes/ResolverCombate"):null;
        Graphic orla,icono;
        if(selloBatalla){
            // Conservar las espadas texturadas originales en la columna recortada.
            var sello=Nueva(disco,"Sello texturado de combate");
            Pos(sello,0,0,56,56);
            var imagen=sello.gameObject.AddComponent<RawImage>();
            imagen.texture=selloBatalla;
            imagen.raycastTarget=false;
            orla=icono=imagen;
        }else{
            var aro=disco.gameObject.AddComponent<IconoViajeAscua>();
            aro.raycastTarget=false;aro.Tipo=0;aro.color=acento;aro.RectLocal=tipo==2;
            var raiz=giratorio ? giratorio : Nueva(disco,"Icono");
            if(giratorio) raiz.SetParent(disco,false);
            raiz.localRotation=Quaternion.identity;raiz.localScale=Vector3.one;
            Pos(raiz,0,0,39,39);
            var trazo=Nueva(raiz,"Silueta");
            Pos(trazo,0,0,39,39);
            var silueta=trazo.gameObject.AddComponent<IconoViajeAscua>();
            silueta.raycastTarget=false;silueta.Tipo=tipo;silueta.color=acento;silueta.RectLocal=tipo==2;
            orla=aro;icono=silueta;
        }

        tar.hora=Texto(rect,"Día y hora",33,23,132,24,19,true);
        tar.nombre=Texto(rect,"Acción o estado",33,-20,132,38,27,false);
        Plano(rect,"Filete",33,5,130,1.2f,new Color32(143,116,82,170));
        if(zona.raycastTarget && boton)
            rect.gameObject.AddComponent<ViajeAscuaFoco>().Preparar(boton,borde,placa,remache,orla,icono,selloBatalla?Color.white:acento);
        return tar;
    }

    void LateUpdate() => Actualizar();

    void Actualizar()
    {
        if(!reloj)return;
        bool enViaje=viaje.rect.gameObject.activeSelf;
        bool activa=enViaje || combate.rect.gameObject.activeSelf || descanso.rect.gameObject.activeSelf;
        if(reposo.rect.gameObject.activeSelf==activa)reposo.rect.gameObject.SetActive(!activa);
        if(ultimaFecha!=reloj.text)
        {
            ultimaFecha=reloj.text;
            reposo.hora.text=viaje.hora.text=combate.hora.text=descanso.hora.text=ultimaFecha;
        }
        int actual=BitacoraTextos.Idioma;
        if(idioma!=actual)
        {
            idioma=actual;
            viaje.nombre.text=BitacoraTextos.T("Viajando","Traveling","Viajando","行进中");
            combate.nombre.text=BitacoraTextos.T("Combatir","Battle","Combater","战斗");
            descanso.nombre.text=BitacoraTextos.T("Acampar","Camp","Acampar","扎营");
        }
        bool reducir=AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceShake;
        if(giroArena && reducir!=reduccion)
        {
            giroArena.speed=reducir?0:velocidadArena;
            reduccion=reducir;
        }
        if(arena && reducir && enViaje) arena.localRotation=Quaternion.identity;
    }

    sealed class Tarjeta
    {
        internal RectTransform rect;
        internal TMP_Text hora,nombre;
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
    static Image Plano(Transform padre,string nombre,float x,float y,float w,float h,Color tinta)
    {
        var r=Nueva(padre,nombre);Pos(r,x,y,w,h);
        var i=r.gameObject.AddComponent<Image>();
        i.color=tinta;i.raycastTarget=false;return i;
    }
    static TMP_Text Texto(Transform padre,string nombre,float x,float y,float w,float h,float tam,bool numero)
    {
        var r=Nueva(padre,nombre);Pos(r,x,y,w,h);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        TipografiaInterfaz.Asignar(t,numero?TipografiaInterfaz.Datos:TipografiaInterfaz.Rotulo);
        t.fontSize=tam;t.enableAutoSizing=true;t.fontSizeMax=tam;t.fontSizeMin=tam*.77f;
        t.overflowMode=TextOverflowModes.Ellipsis;t.textWrappingMode=TextWrappingModes.NoWrap;
        t.alignment=TextAlignmentOptions.MidlineLeft;
        t.color=numero?new Color32(215,194,158,255):Marfil;t.richText=false;t.raycastTarget=false;
        return t;
    }

    internal static Color TintaMarco(float f)=>Color.Lerp(Marco,MarcoFoco,f);
    internal static Color TintaPlaca(float f)=>Color.Lerp(Placa,PlacaFoco,f);
}

/// <summary>El realce no cambia el rectángulo de entrada ni el punto del tutorial.</summary>
internal sealed class ViajeAscuaFoco : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    Button boton;
    Image marco,placa,remache;
    Graphic orla,icono;
    Color color;
    bool dentro,foco,pulsado;
    float golpe,mezcla,retroceso;
    internal void Preparar(Button b,Image m,Image p,Image r,Graphic a,Graphic i,Color c)
    {
        boton=b;marco=m;placa=p;remache=r;orla=a;icono=i;color=c;
    }
    public void OnPointerEnter(PointerEventData e)=>dentro=true;
    public void OnPointerExit(PointerEventData e){dentro=false;pulsado=false;}
    public void OnPointerDown(PointerEventData e)
    { if(e.button==PointerEventData.InputButton.Left && boton && boton.IsInteractable())pulsado=true; }
    public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)pulsado=false;}
    public void OnSelect(BaseEventData e)
    {
        foco=true;
        // Los eventos persistentes de ratón mantienen su audio. Foco de mando no los reproduce.
        if(e is not PointerEventData && !dentro && boton && boton.IsInteractable())LibroUI.Sonar("Roce");
    }
    public void OnDeselect(BaseEventData e)=>foco=false;
    public void OnSubmit(BaseEventData e)
    { if(boton && boton.IsInteractable())golpe=Time.unscaledTime+.11f; }
    void OnDisable(){ dentro=foco=pulsado=false;golpe=mezcla=retroceso=0; }
    void Update()
    {
        if(!boton || !icono)return;
        bool habil=boton.IsInteractable();
        bool presiona=habil && (pulsado || Time.unscaledTime<golpe);
        float f=habil && (dentro||foco||presiona)?1f:0f;
        float q=presiona?1f:0f;
        bool quieto=AccessibilitySettings.ReduceShake || AccessibilitySettings.ReduceCameraSway;
        bool colorRapido=quieto || AccessibilitySettings.ReduceFlashes;
        mezcla=colorRapido?f:Mathf.MoveTowards(mezcla,f,Time.unscaledDeltaTime*7f);
        retroceso=colorRapido?q:Mathf.MoveTowards(retroceso,q,Time.unscaledDeltaTime*13f);
        float k=Mathf.SmoothStep(0,1,mezcla);
        marco.color=ViajeAscuaCampania.TintaMarco(k);
        placa.color=ViajeAscuaCampania.TintaPlaca(k*.85f+retroceso*.15f);
        remache.color=marco.color;
        orla.color=icono.color=Color.Lerp(color,new Color32(254,231,192,255),k*.58f);
        icono.rectTransform.localScale=Vector3.one*(quieto?1f:1f+.058f*k-.045f*retroceso);
    }
}

/// <summary>Las tres siluetas del taller, dibujadas en un mismo cuerpo de 24 unidades.</summary>
internal sealed class IconoViajeAscua : MaskableGraphic
{
    internal int Tipo;
    internal bool RectLocal;
    static readonly Vector2[][] Arena =
    {
        new[]{new Vector2(5,3.5f),new Vector2(19,3.5f)},
        new[]{new Vector2(5,20.5f),new Vector2(19,20.5f)},
        new[]{new Vector2(7.2f,4),new Vector2(7.2f,7),new Vector2(8.7f,9.2f),new Vector2(12,12),
            new Vector2(8.7f,14.8f),new Vector2(7.2f,17),new Vector2(7.2f,20)},
        new[]{new Vector2(16.8f,4),new Vector2(16.8f,7),new Vector2(15.3f,9.2f),new Vector2(12,12),
            new Vector2(15.3f,14.8f),new Vector2(16.8f,17),new Vector2(16.8f,20)}
    };
    static readonly Vector2[][] Espadas =
    {
        new[]{new Vector2(3.4f,3.4f),new Vector2(6.3f,4.4f),new Vector2(17.5f,15.7f),new Vector2(15.7f,17.5f),new Vector2(4.4f,6.2f),new Vector2(3.4f,3.4f)},
        new[]{new Vector2(20.6f,3.4f),new Vector2(17.7f,4.4f),new Vector2(12.7f,9.4f),new Vector2(14.5f,11.2f),new Vector2(19.6f,6.1f),new Vector2(20.6f,3.4f)},
        new[]{new Vector2(10.8f,13.1f),new Vector2(6.5f,17.5f),new Vector2(4.7f,15.7f),new Vector2(8.9f,11.5f)},
        new[]{new Vector2(4,15.4f),new Vector2(8.4f,19.8f)},
        new[]{new Vector2(15.6f,19.8f),new Vector2(20,15.4f)},
        new[]{new Vector2(17.8f,17.8f),new Vector2(20.7f,20.8f)},
        new[]{new Vector2(3.3f,20.7f),new Vector2(6.2f,17.8f)}
    };
    static readonly Vector2[][] Fuego =
    {
        new[]{new Vector2(10.5f,17),new Vector2(8,16.1f),new Vector2(6.3f,13),new Vector2(7.2f,9.6f),
            new Vector2(9.2f,12),new Vector2(9.3f,8.2f),new Vector2(11.8f,3.5f),new Vector2(15.7f,8.2f),
            new Vector2(17.1f,12),new Vector2(15.8f,15.5f),new Vector2(13.1f,17.2f),new Vector2(14.1f,14.2f),
            new Vector2(12.6f,12.3f),new Vector2(11.1f,14.5f),new Vector2(10.5f,17)},
        new[]{new Vector2(5,21),new Vector2(19,18.8f)},
        new[]{new Vector2(19,21),new Vector2(5,18.8f)}
    };

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r=RectLocal?rectTransform.rect:GetPixelAdjustedRect();
        float k=Mathf.Min(r.width,r.height)/24f;
        if(Tipo==0)
        {
            for(int i=0;i<36;i++)
            {
                float a=i*Mathf.PI/18f,b=(i+1)*Mathf.PI/18f;
                var e=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                var d=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                // Disco mate detrás del símbolo para mantener contraste incluso con brillo reducido.
                Tri(vh,r.center,r.center+e*(10.9f*k),r.center+d*(10.9f*k),new Color32(65,43,29,255));
                Cuad(vh,r.center+e*(10.8f*k),r.center+e*(11.7f*k),r.center+d*(11.7f*k),r.center+d*(10.8f*k),color);
            }
            return;
        }
        Vector2 Convertir(Vector2 p)=>r.center+new Vector2(p.x-12,12-p.y)*k;
        var lineas=Tipo==1?Arena:Tipo==2?Espadas:Fuego;
        foreach(var tramo in lineas)
        for(int j=1;j<tramo.Length;j++)
        {
            Vector2 a=Convertir(tramo[j-1]),b=Convertir(tramo[j]);
            Vector2 v=(b-a).normalized;
            Vector2 d=new Vector2(-v.y,v.x)*(.80f*k);
            a-=v*(.22f*k);b+=v*(.22f*k);
            Cuad(vh,a-d,a+d,b+d,b-d,color);
        }
        if(Tipo==1)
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
