using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static LibroUI;
using static BitacoraTextos;

// El halo es hijo del botón y se detiene al ocultarse la acción de combate.
internal sealed class PulsoCombatePendiente : MonoBehaviour
{
    Image halo;
    float inicio;
    void Awake()=>halo=GetComponent<Image>();
    void OnEnable(){inicio=Time.unscaledTime;Actualizar();}
    void Update()=>Actualizar();
    void Actualizar(){
        float pulso=AccessibilitySettings.ReduceFlashes ? .55f :
            .5f+.5f*Mathf.Cos((Time.unscaledTime-inicio)*Mathf.PI*2f/1.65f);
        halo.canvasRenderer.SetAlpha(Mathf.Lerp(.28f,.85f,pulso));
        halo.rectTransform.localScale=Vector3.one*Mathf.Lerp(.85f,1.08f,pulso);
    }
}

internal sealed class SombraCueroCompania : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();
        var r=rectTransform.rect;
        // Dejar visibles los filetes y la costura del cuero.
        void Fila(float y,float peso)
        {
            int n=m.currentVertCount;
            void Punto(float x,float opacidad)=>m.AddVert(
                new Vector3(r.xMin+x*r.width,y),new Color(0,0,0,opacidad*peso),Vector2.zero);
            Punto(0,.5f);
            Punto(.48f,.34f);
            Punto(.78f,.12f);
            Punto(1,0);
            if(n==0)return;
            for(int i=n;i<n+3;i++)
            {
                m.AddTriangle(i-4,i,i+1);
                m.AddTriangle(i-4,i+1,i-3);
            }
        }
        Fila(r.yMin+8,0);
        Fila(r.yMin+15,1);
        Fila(r.yMax-15,1);
        Fila(r.yMax-8,0);
    }
}

internal sealed class GradienteInferiorMarcha : MaskableGraphic
{
    RectTransform icono;
    static readonly float[] altura = {0f,.18f,.44f,.73f,1f};
    static readonly float[] apertura = {.62f,.88f,1f,.93f,.78f};
    static readonly float[] opacidad = {0f,1f,.74f,.29f,0f};
    static readonly float[] columnas = {-1f,-.68f,0f,.68f,1f};
    static readonly float[] borde = {0f,.72f,1f,.72f,0f};

    internal void Anclar(RectTransform origen){
        icono=origen;
        rectTransform.anchorMin=rectTransform.anchorMax=rectTransform.pivot=Vector2.one*.5f;
        SeguirIcono();
    }
    void LateUpdate()=>SeguirIcono();
    void SeguirIcono(){
        if(!icono)return;
        rectTransform.localPosition=icono.parent.InverseTransformPoint(icono.TransformPoint(icono.rect.center));
        rectTransform.localRotation=icono.localRotation;
        rectTransform.localScale=icono.localScale;
        Vector2 medida=icono.rect.size+new Vector2(6f,6f);
        if(rectTransform.sizeDelta!=medida)rectTransform.sizeDelta=medida;
    }

    protected override void OnPopulateMesh(VertexHelper m){
        m.Clear();
        Rect r=rectTransform.rect;
        for(int fila=0;fila<altura.Length;fila++){
            float y=Mathf.Lerp(r.yMin,r.center.y,altura[fila]);
            for(int col=0;col<columnas.Length;col++){
                float x=r.center.x+columnas[col]*r.width*.5f*apertura[fila];
                var tinta=color;
                tinta.a*=opacidad[fila]*borde[col];
                m.AddVert(new Vector3(x,y),tinta,Vector2.zero);
                if(fila==0||col==0)continue;
                int n=m.currentVertCount-1;
                int p=n-columnas.Length;
                m.AddTriangle(p-1,n-1,n);
                m.AddTriangle(p-1,n,p);
            }
        }
    }
}

public sealed partial class HudAscuaCampania
{
    const string Top="V2-BarraSuperior/",Equipo="V2-BarraPersonajes/",Menu="V2-BarraSubmenus/",Viaje="V2-PanelViaje/";
    RectTransform raizMarcha,riel,rueda,niebla,carrilPeso;
    Image fondoEsperanza,porcentajeEsperanza,peso,emblema;
    readonly Image[] cansancio=new Image[6];
    readonly Image[] rosas=new Image[2];
    CanvasGroup exceso,agotados,desanimo,escasez;
    GameObject alertaSuministrosAnterior;
    int zonaMarcha=-1,numero=-1,idiomaMarcha=-1;
    float avance=-1;
    Vector2 medidaMarcha;
    TextMeshProUGUI rotuloEsperanza;
    readonly string[] recursos={"Civiles","Suministros","Materiales","Oro"};
    readonly TMP_Text[] rotulos=new TMP_Text[4];
    Image cueroAlto,cueroBajo;
    RectTransform sombraCompania;
    RectTransform accesoMilicia,iconoMilicia;
    Image interruptorRaciones,indicadorRaciones;
    TMP_Text rotuloRaciones;
    bool? racionesActivas;
    const float anchoRaciones=151,altoRaciones=34,duracionRaciones=.12f;
    float inicioRaciones=-1,desdeRaciones;
    bool sobreRaciones,focoRaciones;
    void MostrarAyudaRaciones(bool mostrar){
        var cm=CampaignManager.Instance;
        if(!cm || mostrar==cm.ComparandoRaciones)return;
        if(mostrar)cm.TooltipRecursoEntrar(11);
        else cm.tooltipGOSuministros.SetActive(false);
    }
    void CrearInterruptorRaciones(RectTransform cont){
        // Hermano del icono que descarta 5 suministros. Nunca se propaga el clic al icono.
        racionesActivas=null;
        inicioRaciones=-1;
        interruptorRaciones=Imagen(cont,"BajasRaciones",0,0,anchoRaciones,altoRaciones,null,Color.white,true);
        var boton=interruptorRaciones.gameObject.AddComponent<Button>();
        boton.targetGraphic=interruptorRaciones;
        // Conservar el área de clic completa. La marca de latón se desplaza en
        // un filete fino y el fondo sólo aparece al señalar o enfocar.
        boton.transition=Selectable.Transition.None;
        interruptorRaciones.color=Color.clear;
        RespuestaSonoraUI.Vincular(boton,"Pulso");
        Imagen(boton.transform,"Carril",4,16,27,2,null,new Color32(175,138,83,180));
        indicadorRaciones=Imagen(boton.transform,"Indicador",7,12,10,10,null,arena);
        indicadorRaciones.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        rotuloRaciones=Texto(boton.transform,"",36,1,113,32,18,arena,TextAlignmentOptions.MidlineLeft);
        TipografiaInterfaz.Asignar(rotuloRaciones,TipografiaInterfaz.Datos);
        var eventos=boton.gameObject.AddComponent<EventTrigger>();
        void Vincular(EventTriggerType tipo){
            var evento=new EventTrigger.Entry{eventID=tipo};
            evento.callback.AddListener(e=>{
                switch(tipo){
                    case EventTriggerType.PointerEnter: sobreRaciones=true; break;
                    case EventTriggerType.PointerExit: sobreRaciones=false; break;
                    case EventTriggerType.Select: focoRaciones=!(e is PointerEventData); break;
                    case EventTriggerType.Deselect: focoRaciones=false; break;
                }
                bool foco=sobreRaciones || focoRaciones;
                interruptorRaciones.color=foco?new Color32(186,138,70,35):Color.clear;
                MostrarAyudaRaciones(foco);
            });
            eventos.triggers.Add(evento);
        }
        Vincular(EventTriggerType.PointerEnter);
        Vincular(EventTriggerType.PointerExit);
        Vincular(EventTriggerType.Select);
        Vincular(EventTriggerType.Deselect);
        boton.onClick.AddListener(()=>{
            var cm=CampaignManager.Instance;
            if(!cm || LibroUI.TutorialClasico)return;
            bool anterior=cm.BajasRaciones;
            cm.AlternarBajasRaciones();
            if(anterior==cm.BajasRaciones)return;
            // Sólo el gesto inicia el deslizamiento. Cargar, restaurar o reconstruir el HUD es inmediato.
            if(racionesActivas.HasValue && boton.isActiveAndEnabled){
                desdeRaciones=indicadorRaciones.rectTransform.anchoredPosition.x;
                inicioRaciones=Time.unscaledTime;
            }
            cm.RefrescarAyudaRecursos();
        });
    }
    void ActualizarInterruptorRaciones(bool bajas){
        if(!interruptorRaciones)return;
        if(!interruptorRaciones.gameObject.activeInHierarchy){
            racionesActivas=null;
            inicioRaciones=-1;
            sobreRaciones=focoRaciones=false;
            interruptorRaciones.color=Color.clear;
            MostrarAyudaRaciones(false);
            return;
        }
        if(racionesActivas==bajas && idiomaMarcha==Idioma && inicioRaciones<0)return;
        if(racionesActivas!=bajas || idiomaMarcha!=Idioma){
            racionesActivas=bajas;
            rotuloRaciones.color=bajas?new Color32(255,184,124,255):new Color32(212,190,151,255);
            rotuloRaciones.text=bajas?T("Bajas raciones","Short rations","Ração curta","削减口粮"):
                T("Ración normal","Full rations","Ração normal","全额口粮");
        }
        float x=bajas?25:12;
        if(inicioRaciones>=0){
            float t=(Time.unscaledTime-inicioRaciones)/duracionRaciones;
            if(t>=1 || AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes)
                inicioRaciones=-1;
            else x=Mathf.SmoothStep(desdeRaciones,x,t);
        }
        indicadorRaciones.rectTransform.anchoredPosition=new Vector2(x,-17);
        indicadorRaciones.color=Color.Lerp(arena,tintas[2],(x-12)/13);
    }
    Image aroRegion,climaActual;
    Image botonOpciones,botonManual;
    Sprite iconoOriginal;
    internal const float AltoBarraInferior=165;
    Vector2 posOpciones;
    Vector3 escalaOpciones;
    bool manualVisible;
    bool mandosVestidos;
    void AjustarMandos(bool activo){
        if(!botonOpciones || activo==mandosVestidos)return;
        var op=botonOpciones.rectTransform;
        if(activo){
            iconoOriginal=botonOpciones.overrideSprite;
            posOpciones=op.anchoredPosition;escalaOpciones=op.localScale;
            botonOpciones.overrideSprite=LibroUI.Arte("OpcionesViaje");
            op.anchoredPosition=new Vector2(-52,-43);
            op.localScale=new Vector3(52/Mathf.Max(1,op.rect.width),52/Mathf.Max(1,op.rect.height),1);
            if(botonManual){
                manualVisible=botonManual.gameObject.activeSelf;
                botonManual.gameObject.SetActive(false);
            }
        }else{
            botonOpciones.overrideSprite=iconoOriginal==botonOpciones.sprite?null:iconoOriginal;
            op.anchoredPosition=posOpciones;op.localScale=escalaOpciones;
            if(botonManual){
                botonManual.gameObject.SetActive(manualVisible);
            }
        }
        mandosVestidos=activo;
    }
    void OnEnable() => Canvas.preWillRenderCanvases+=RedimensionarMarcha;
    void RedimensionarMarcha(){
        if(!raizMarcha || medidaMarcha==raizMarcha.rect.size || LibroUI.TutorialClasico)return;
        medidaMarcha=raizMarcha.rect.size;
        Disponer(lista?lista.childCount:0);
    }
    void OnDisable(){
        Canvas.preWillRenderCanvases-=RedimensionarMarcha;
        AjustarMandos(false);
        if(sobreRaciones || focoRaciones)MostrarAyudaRaciones(false);
        sobreRaciones=focoRaciones=false;
        racionesActivas=null;
        inicioRaciones=-1;
    }
    TMP_Text epoca;
    int ultimoClima=-1;
    bool nocheMarcha;
    Image pulsoRuta, rellenoAliento;
    static readonly string[] tiempoViaje={"","Sol","Calor","Lluvia","Nieve","Niebla","Fantasma","Aurora","Oscuridad","Masacre","Tormenta","Derrumbe","Almas"};
    readonly TMP_Text[] numeros=new TMP_Text[5];
    static readonly Color32 arena=new Color32(194,167,126,255),pergamino=new Color32(240,223,192,255);
    static void Fuente(TMP_Text t,float puntos,Color color,bool datos=false,float espacio=0){
        if(!t)return;
        TipografiaInterfaz.Asignar(t,datos?TipografiaInterfaz.Datos:TipografiaInterfaz.Nombre);
        t.color=color;t.fontStyle=datos?FontStyles.Normal:FontStyles.Bold;t.characterSpacing=datos?espacio:-3;
        t.enableAutoSizing=true;t.fontSizeMax=puntos;t.fontSizeMin=puntos*.54f;t.fontSize=puntos;
        if(t is TextMeshProUGUI etiqueta)EscaladoFuentesGlobal.RegistrarTamanoBase(etiqueta);
        t.textWrappingMode=TextWrappingModes.NoWrap;t.margin=Vector4.zero;
    }
    TMP_Text gradoFatiga,rotuloFatiga;
    readonly TMP_Text[] atajos=new TMP_Text[2];
    string nombreFatiga;
    int ultimaEtapa=-2,ultimoPeso=-1,ultimoMax=-1;
    TMP_Text pesoActual,pesoMaximo;
    const string Descanso=Viaje+"RellenoCirculoFondoDescanso";
    const string Batalla=Viaje+"RellenoCirculoFondoBatalla";

    void PrepararBatalla(){
        var accion=Buscar(Batalla);
        // La tarjeta nueva ya es dueña del arte y realce de este botón.
        if(!accion || accion.GetComponent<ViajeAscuaFoco>() || !accion.TryGetComponent<Button>(out var boton)
            || !accion.TryGetComponent<Image>(out var fondo))return;

        // El botón de escena conserva el clic, los sonidos y el objetivo del tutorial.
        var espadas=Buscar(Batalla+"/Espada");
        var insignia=Resources.Load<Texture2D>("Imagenes/ResolverCombate");
        if(!insignia && !espadas)return;
        fondo.color=Color.clear;
        fondo.raycastTarget=true;
        if(espadas)espadas.gameObject.SetActive(!insignia);
        if(Arte("Resplandor") is Sprite luz){
            var halo=Imagen(accion,"Halo de combate",-31,-4,140,140,luz,new Color(1f,.65f,.28f));
            halo.gameObject.AddComponent<PulsoCombatePendiente>();
        }
        if(insignia){
            var sello=Caja(accion,"Batalla",-2,25,82,82).gameObject.AddComponent<RawImage>();
            sello.texture=insignia;
            sello.raycastTarget=false;
            boton.targetGraphic=sello;
        }else{
            if(espadas.TryGetComponent<Animator>(out var animador))animador.enabled=false;
            espadas.localScale=Vector3.one;
            Lugar(espadas,0,27,78,78);
            boton.targetGraphic=espadas.GetComponent<Image>();
        }
        Imagen(accion,"División",85,19,1,94,null,new Color32(208,155,83,128));
        var colores=ColorBlock.defaultColorBlock;
        colores.normalColor=new Color32(231,220,207,255);
        colores.highlightedColor=colores.selectedColor=new Color(1.32f,1.18f,1.04f);
        colores.pressedColor=new Color32(184,143,116,255);
        colores.fadeDuration=.13f;
        boton.colors=colores;
    }
    RectTransform anchoAliento;
    RectTransform Buscar(string ruta)=>transform.Find(ruta) as RectTransform;

    // Colocar en coordenadas del lienzo, conservando los padres de los botones serializados.
    void Situar(RectTransform r,float x,float y,float ancho,float alto,bool arriba=false){
        if(!r)return;
        if(r.TryGetComponent<TMP_Text>(out var texto)){
            // La escena tiene márgenes de posicionamiento del HUD anterior.
            texto.margin=Vector4.zero;
            texto.textWrappingMode=TextWrappingModes.NoWrap;
            texto.overflowMode=TextOverflowModes.Ellipsis;
            texto.characterSpacing=0;
            texto.alignment=TextAlignmentOptions.Center;
            texto.enableAutoSizing=true;
            texto.fontSizeMin=10;
            texto.fontSizeMax=r.name switch{
                "NombreZonatxt"=>24,"txtEsperanza"=>27,"txtBueyes"=>17,"dia"=>16,
                "txtSequitos" or "txtCaravana" or "txtBitacora"=>21,
                _=>alto<25?14:19
            };
        }
        Vector3 sc=r.parent.lossyScale,baseEscala=raizMarcha.lossyScale;
        if(Mathf.Abs(sc.x)<.0001f||Mathf.Abs(sc.y)<.0001f)return;
        r.localScale=new Vector3(baseEscala.x/sc.x,baseEscala.y/sc.y,1);
        r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,ancho);
        r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,alto);
        Rect area=raizMarcha.rect;
        Vector2 p=new Vector2(area.xMin+x,arriba?area.yMax-y:area.yMin+y);
        r.position+=raizMarcha.TransformPoint(p)-r.TransformPoint(r.rect.center);
    }
    void OcultarArte(string ruta){
        var n=Buscar(ruta);
        if(n && n.TryGetComponent<Graphic>(out var g))g.enabled=false;
    }
    Image Franja(Transform t,string id,float x,float y,float w,float h){
        var fondo=Papel(t,"Consejo",x,y,w,h);
        fondo.name=id;fondo.raycastTarget=false;fondo.transform.SetAsFirstSibling();
        fondo.color=new Color32(173,162,146,255);
        return fondo;
    }
    void CrearMarcha(){
        var grupo=Buscar(Menu.TrimEnd('/'));
        if(grupo){
            foreach(string ruta in new[]{"ImagenFondoSubmenus","Fondobarraabajoparaultrawide","SombraDiario","SombraMejoras","sombraSequitos","ImagenFondoSubmenus/Cresta Lunar"})OcultarArte(Menu+ruta);
            foreach(string ruta in new[]{"ImagenFondoSubmenus/Ascua · Libros","ImagenFondoSubmenus/Cresta Lunar/Ascua · Lunas"})OcultarArte(Menu+ruta);
            OcultarArte(Equipo+"ImagenPanel");OcultarArte(Equipo+"ImagenPanel/Ascua · Compania");
            var soporte=grupo;
            foreach(var t in new[]{Buscar(Equipo.TrimEnd('/')),Buscar(Viaje.TrimEnd('/'))})
                if(t && t.GetSiblingIndex()<soporte.GetSiblingIndex())soporte=t;
            cueroBajo=Franja(soporte,"Cuero inferior",0,0,1920,146);
            AcabadoMarcha.Banda(cueroBajo,false);
            sombraCompania=Caja(cueroBajo.transform,"Sombra del cuero",0,0,1,AltoBarraInferior);
            sombraCompania.gameObject.AddComponent<SombraCueroCompania>().raycastTarget=false;
            for(int i=0;i<2;i++)rosas[i]=Imagen(grupo,"Rosa",0,0,118,118,LibroUI.Arte("RosaViaje"),Color.white);
            foreach(var par in new[]{("BotonSequitos","BotonSequito"),("BotonMejoras","BotonCaravana"),("BotonDiario","BotonBitacora")}){
                var n=Buscar(Menu+par.Item1);
                if(n&&n.TryGetComponent<Image>(out var ic)){
                    ic.overrideSprite=null;ic.sprite=LibroUI.Arte(par.Item2);ic.preserveAspect=true;ic.type=Image.Type.Simple;ic.color=Color.white;
                    if(par.Item1!="BotonDiario"){
                        int id=par.Item1=="BotonSequitos"?0:1;
                        atajos[id]=Texto(n,"",79,26,35,22,14,Suave,TextAlignmentOptions.Center);
                    }
                }
            }
        }
        var esperanza=Buscar(Top+"CEsperanza");
        if(esperanza){
            fondoEsperanza=Franja(esperanza,"Esmalte",0,0,175,65);
            fondoEsperanza.type=Image.Type.Simple;fondoEsperanza.sprite=LibroUI.Arte("PlacaEsperanza");
            Imagen(fondoEsperanza.transform,"Base del aro",22,9,56,56,LibroUI.Arte("AroEsperanza"),new Color(.39f,.46f,.43f));
            porcentajeEsperanza=Imagen(fondoEsperanza.transform,"Esperanza",22,9,56,56,LibroUI.Arte("AroEsperanza"),Color.white);
            porcentajeEsperanza.type=Image.Type.Filled;porcentajeEsperanza.fillMethod=Image.FillMethod.Radial360;porcentajeEsperanza.fillOrigin=(int)Image.Origin360.Top;porcentajeEsperanza.fillClockwise=true;
            rotuloEsperanza=Texto(fondoEsperanza.transform,"",89,8,88,22,13,new Color32(168,215,199,255));
            Fuente(rotuloEsperanza,13,new Color32(168,215,199,255),true,7);
            OcultarArte(Top+"CEsperanza/Sombra");
            desanimo=MarcaMarcha(fondoEsperanza.transform.Find("Base del aro") as RectTransform, true);
            OcultarMarcaAnterior(Buscar(Top+"CEsperanza/Alerta"));
        }
        var superior=Buscar(Top.TrimEnd('/'));
        if(superior){
            OcultarArte(Top+"TopBarImagen/Ascua · Cabecera");
            OcultarArte(Top+"TopBarImagen");
            OcultarArte(Top+"--LineaSuperior");
            cueroAlto=Franja(superior,"Cuero de viaje",0,0,1920,88);
            AcabadoMarcha.Banda(cueroAlto,true);
            aroRegion=Imagen(superior,"Región",0,0,80,80,LibroUI.Arte("AroZona"),Color.white);
            epoca=Texto(superior,"",0,0,218,22,14,arena);
            var opciones=Buscar("btnOpciones");
            if(opciones && opciones.TryGetComponent<Image>(out var engranaje)){
                engranaje.overrideSprite=null;engranaje.sprite=LibroUI.Arte("OpcionesViaje");engranaje.color=Color.white;
                engranaje.type=Image.Type.Simple;engranaje.preserveAspect=true;
            }
            // Los controles activos pertenecen al lienzo compartido con la batalla.
            foreach(var raiz in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                if(raiz.name!="CanvasLog/Handbook")continue;
                var op=raiz.transform.Find("btnOpciones");var manual=raiz.transform.Find("btnManual");
                if(op)op.TryGetComponent<Image>(out botonOpciones);
                if(manual)manual.TryGetComponent<Image>(out botonManual);
                break;
            }
            var clima=Buscar(Top+"CClima/Clima");
            if(!clima)clima=Buscar("Clima");
            if(clima)clima.TryGetComponent<Image>(out climaActual);
            anchoAliento=Buscar("AlientoNegroWidget");
            for(int i=0;i<recursos.Length;i++){
                var ruta=Top+"C"+recursos[i];
                var cont=Buscar(ruta);
                if(!cont)continue;
                OcultarArte(ruta+"/Sombra");
                rotulos[i]=Texto(cont,"",0,0,113,21,14,Suave);
                rotulos[i].characterSpacing=1.8f;
                if(i==0){
                    var acceso=Imagen(cont,"Administrar milicia",0,0,156,66,null,Color.clear,true);
                    accesoMilicia=acceso.rectTransform;
                    iconoMilicia=VistaMilicia.Insignia(cont,0,0,28).rectTransform;
                    acceso.gameObject.AddComponent<AccesoMilicia>();
                }
                if(i==1)CrearInterruptorRaciones(cont);
            }
            emblema=Imagen(superior,"Sello de región",0,0,48,48,null,Color.white,true);
            var eventos=emblema.gameObject.AddComponent<EventTrigger>();
            var entrar=new EventTrigger.Entry{eventID=EventTriggerType.PointerEnter};
            var salir=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit};
            entrar.callback.AddListener(_=>{if(CampaignManager.Instance)CampaignManager.Instance.TooltipRecursoEntrar(8);});
            salir.callback.AddListener(_=>{if(CampaignManager.Instance)CampaignManager.Instance.TooltipRecursoSalir();});
            eventos.triggers.Add(entrar);eventos.triggers.Add(salir);
        }
        var carga=Buscar(Viaje+"CCarga");var fatiga=Buscar(Viaje+"CFatiga");
        if(carga && fatiga){
            var viaje=Buscar(Viaje.TrimEnd('/'));
            OcultarArte(Viaje+"UIImagenFrente/Ascua · Viaje");
            OcultarArte(Viaje+"UIImagenAtras");
            OcultarArte(Viaje+"UIImagenFrente");
            OcultarArte(Viaje+"CCarga/Sombra");OcultarArte(Viaje+"CFatiga/Sombra");
            var boton=Buscar(Descanso);
            if(boton){
                if(boton.TryGetComponent<Image>(out var baseBoton))baseBoton.color=Color.clear;
                OcultarArte(Descanso+"/Descanso");
                var anillo=Buscar(Viaje+"RelojRota");
                if(anillo && anillo.TryGetComponent<Image>(out var antiguo))antiguo.canvasRenderer.SetAlpha(0);
                var cara=Imagen(boton,"Acampar",0,8,94,94,LibroUI.Arte("BotonFogata"),Color.white);
                cara.transform.SetAsFirstSibling();
                Imagen(boton,"División",-42,9,1,92,null,new Color(.8f,.6f,.3f,.32f));
            }
            PrepararBatalla();
            exceso=MarcaMarcha(Buscar(Viaje+"CCarga/Bueyes"));
            agotados=MarcaMarcha(Buscar(Viaje+"CFatiga/Fatiga"));
            OcultarMarcaAnterior(Buscar(Viaje+"CCarga/Alerta"));
            OcultarMarcaAnterior(Buscar(Viaje+"CFatiga/Alerta"));
            carrilPeso=Imagen(carga,"Capacidad",0,0,207,7,null,new Color(.07f,.05f,.04f,.95f)).rectTransform;
            peso=Imagen(carrilPeso,"Carga",0,0,207,7,LibroUI.Arte("PesoViaje"),Color.white);
            foreach(int borde in new[]{-1,7})Imagen(carrilPeso,"Latón",0,borde,207,1,null,new Color32(127,103,68,255));
            peso.rectTransform.pivot=new Vector2(0,.5f);peso.rectTransform.anchoredPosition=new Vector2(0,-3.5f);
            for(int i=1;i<10;i++)Imagen(carrilPeso,"División",20.7f*i,0,1,7,null,new Color(.09f,.05f,.02f,.67f));
            gradoFatiga=Texto(fatiga,"",0,0,54,30,17,Suave,TextAlignmentOptions.MidlineRight);
            var estado=Buscar(Viaje+"CFatiga/txtFatiga");
            if(estado)rotuloFatiga=estado.GetComponent<TMP_Text>();
            for(int i=0;i<6;i++)cansancio[i]=Imagen(fatiga,"Tramo",0,0,39,10,LibroUI.Arte("PasoVacio"),Color.white);
        }
        if(vapor){
            var p=vapor.transform.parent;
            var baseAliento=p.Find("Ascua · Aliento");
            if(baseAliento&&baseAliento.TryGetComponent<Image>(out var fondo)){
                fondo.sprite=LibroUI.Arte("FondoAliento");fondo.color=Color.white;
                Pos(fondo.rectTransform,0,0,398,88);
            }
            vapor.sprite=LibroUI.Arte("CoronaViaje");vapor.preserveAspect=true;
            Pos(vapor.rectTransform,-157,0,82,82);
            Pos(halo.rectTransform,-157,0,82,80);
            foreach(var t in tramos)t.enabled=false;
            riel=Imagen(p,"Trayecto",0,0,279,12,LibroUI.Arte("TrayectoViaje"),Color.white).rectTransform;
            Pos(riel,28,-15,279,12);
            rellenoAliento=Imagen(riel,"Frente",0,0,0,8,null,new Color32(35,113,92,235));
            niebla=rellenoAliento.rectTransform;
            niebla.pivot=new Vector2(0,.5f);niebla.anchoredPosition=new Vector2(0,-6);
            var punta=Capa(niebla,"Luz");
            Pos(punta.rectTransform,0,0,21,19);punta.rectTransform.anchorMin=punta.rectTransform.anchorMax=new Vector2(1,.5f);
            pulsoRuta=punta;punta.color=new Color(.19f,.56f,.47f,.25f);
            var guia=Imagen(niebla,"Guía",0,0,18,18,LibroUI.Arte("PuntaRuta"),Color.white);
            Pos(guia.rectTransform,0,0,18,18);
            guia.rectTransform.anchorMin=guia.rectTransform.anchorMax=new Vector2(1,.5f);
            var fin=Imagen(riel,"Fin de región",271,-1,14,14,null,oro);
            fin.transform.localRotation=Quaternion.Euler(0,0,45);
            Imagen(fin.transform,"Centro",3,3,8,8,null,new Color32(85,54,30,255));
            Imagen(fin.transform,"Punto",5,5,4,4,null,oro);
            rueda=Imagen(riel,"Caravana",0,0,30,30,LibroUI.Arte("RuedaViaje"),Color.white).rectTransform;
            rueda.anchorMin=rueda.anchorMax=new Vector2(0,1);
            Pos(titulo.rectTransform,-42,15,154,24);Pos(detalle.rectTransform,111,15,127,26);
            Fuente(titulo,14,new Color32(161,189,150,255),true,9);
            titulo.fontStyle=FontStyles.UpperCase;titulo.alignment=TextAlignmentOptions.MidlineLeft;
            Fuente(detalle,19,new Color32(192,216,167,255),true);detalle.alignment=TextAlignmentOptions.MidlineRight;
            ConfigurarAyudasAliento(guia,fin);
        }
    }

    void ConfigurarAyudasAliento(Image guia,Image fin)
    {
        var widget=vapor.transform.parent.parent;
        if(ayudaAliento==null || !widget.TryGetComponent<EventTrigger>(out var eventos))return;

        // Conservar la descripción dinámica y el sonido de la escena sólo en el título y el Liche.
        foreach(var ruta in new[]{"Background","Fill Area/Fill","LicheAliento"}){
            var hijo=widget.Find(ruta);
            if(hijo && hijo.TryGetComponent<EventTrigger>(out var previo))previo.enabled=false;
        }
        titulo.raycastTarget=vapor.raycastTarget=true;
        titulo.gameObject.AddComponent<EventTrigger>().triggers=eventos.triggers;
        vapor.gameObject.AddComponent<EventTrigger>().triggers=eventos.triggers;
        eventos.enabled=false;
        ayudaAliento.Indicar(null,null);

        // Los propios marcadores reciben el puntero incluso mientras avanza el frente.
        Vincular(guia,()=>T("Posición del aliento","Breath position","Posição do sopro","黑息位置"));
        Vincular(rueda.GetComponent<Image>(),()=>T("Posición de la caravana","Caravan position","Posição da caravana","车队位置"));
        Vincular(fin,()=>T("Final de la región","End of the region","Fim da região","区域终点"));

        void Vincular(Image icono,System.Func<string> rotulo)
        {
            icono.raycastTarget=true;
            var acciones=icono.gameObject.AddComponent<EventTrigger>().triggers;
            var entrar=new EventTrigger.Entry{eventID=EventTriggerType.PointerEnter};
            var salir=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit};
            entrar.callback.AddListener(_=>ayudaAliento.Indicar(icono.rectTransform,rotulo()));
            salir.callback.AddListener(_=>ayudaAliento.Indicar(null,null));
            acciones.Add(entrar);
            acciones.Add(salir);
        }
    }
    // Hide only the old graphics; the GameObjects remain inputs to campaign/cursor rules.
    static void OcultarMarcaAnterior(Transform viejo){
        if(!viejo)return;
        if(!viejo.TryGetComponent<CanvasGroup>(out var cg))cg=viejo.gameObject.AddComponent<CanvasGroup>();
        if(cg){cg.alpha=0;cg.interactable=false;cg.blocksRaycasts=false;}
    }
    static CanvasGroup MarcaMarcha(RectTransform dato,bool esperanza=false,bool debajo=false){
        if(!dato)return null;
        var tinta=esperanza?new Color32(248,104,77,205):new Color32(224,85,65,174);
        RectTransform marca;
        if(debajo){
            marca=Caja(dato,"Marca de suministros",0,0,14,2.5f);
            marca.anchorMin=marca.anchorMax=new Vector2(.5f,0);
            marca.anchoredPosition=new Vector2(0,-4);
            Imagen(marca,"Trazo",0,0,14,2.5f,null,new Color32(226,140,103,255));
        }else{
            marca=Caja(dato.parent,"Resplandor inferior de aviso",0,0,1,1);
            marca.SetSiblingIndex(dato.GetSiblingIndex());
            var arte=marca.gameObject.AddComponent<GradienteInferiorMarcha>();
            arte.raycastTarget=false;
            arte.color=tinta;
            arte.Anclar(dato);
        }
        marca.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
        var grupo=marca.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha=0;
        grupo.interactable=grupo.blocksRaycasts=false;
        marca.gameObject.SetActive(false);
        return grupo;
    }
    static void MostrarMarcaMarcha(CanvasGroup marca,bool activa,bool esperanza=false){
        if(!marca)return;
        if(marca.gameObject.activeSelf!=activa)marca.gameObject.SetActive(activa);
        if(!activa)return;
        bool fija=AccessibilitySettings.ReduceFlashes||AccessibilitySettings.ReduceCameraSway
            ||AccessibilitySettings.ReduceShake;
        float intensidad=fija?.9f:.85f+.1f*Mathf.Sin(Time.unscaledTime*2.1f);
        marca.alpha=intensidad*(esperanza?1f:.83f);
    }
    void Disponer(int n){
        float ancho=raizMarcha.rect.width;
        float centro=ancho*.5f;
        float hueco=Mathf.Clamp01((n-4)/3f);
        float espacio=Mathf.Max(280,ancho-558);
        float paso=Mathf.Min(166.5f-35*hueco,espacio*.14f);
        float menuX=espacio*Mathf.Lerp(.591f,.70f,hueco);
        float fin=97;
        if(cueroBajo)Situar(cueroBajo.rectTransform,centro,AltoBarraInferior*.5f,ancho,AltoBarraInferior);
        if(lista && lista.TryGetComponent<GridLayoutGroup>(out var grid)){
            int total=Mathf.Max(1,n);
            grid.constraint=GridLayoutGroup.Constraint.FixedRowCount;grid.constraintCount=1;
            grid.cellSize=new Vector2(111,133);
            grid.spacing=new Vector2(13,0);grid.childAlignment=TextAnchor.MiddleLeft;
            grid.padding=new RectOffset();grid.startCorner=GridLayoutGroup.Corner.UpperLeft;
            float longitud=124*total-13;
            float escala=Mathf.Clamp((menuX-92-paso*.76f-97)/longitud,.26f,1);
            fin+=longitud*escala;
            var rt=(RectTransform)lista;
            Situar(rt,97+longitud*escala*.5f,81.5f,longitud,133);
            rt.localScale*=escala;
        }
        Situar(Buscar(Equipo+"TodosDescansar"),47,109,44,44);
        Situar(Buscar(Equipo+"TodosGuardia"),47,55,44,44);
        float ornamento=(fin+menuX-paso*.375f)*.5f;
        // El degradado termina en la rosa que separa la compañía de los submenús.
        if(sombraCompania)Lugar(sombraCompania,0,0,ornamento,AltoBarraInferior);
        var cupo=Buscar(Equipo+"CantidadPersonajesTXT");
        Situar(cupo,ornamento,16,48,20);
        if(cupo&&cupo.TryGetComponent<TMP_Text>(out var contador))Fuente(contador,13,arena,true);
        string[] acciones={"BotonSequitos","BotonMejoras","BotonDiario"},titulos={"txtSequitos","txtCaravana","txtBitacora"};
        for(int i=0;i<3;i++){
            float x=menuX+paso*i;
            Situar(Buscar(Menu+acciones[i]),x,103,80,80);
            var tituloBoton=Buscar(Menu+titulos[i]);
            Situar(tituloBoton,x,44,paso-4,34);
            if(tituloBoton&&tituloBoton.TryGetComponent<TMP_Text>(out var texto))Fuente(texto,23,pergamino);
        }
        if(rosas[0]){
            float lado=Mathf.Clamp((ornamento-fin)*2.35f,30,128);
            Situar(rosas[0].rectTransform,ornamento,85,lado,lado);
            float libre=espacio-menuX-2*paso-62;
            foreach(var tecla in atajos)if(tecla)tecla.enabled=paso>=126;
            rosas[1].enabled=libre>=51;
            lado=Mathf.Clamp(libre,34,128);
            Situar(rosas[1].rectTransform,espacio-libre*.5f,82,lado,lado);
        }
        if(carrilPeso){
            void Via(string ruta,float distancia,float y,float w,float h,TextAlignmentOptions al=TextAlignmentOptions.Center){
                var r=Buscar(Viaje+ruta);
                Situar(r,ancho-distancia,y,w,h);
                if(r&&r.TryGetComponent<TMP_Text>(out var t)){
                    t.alignment=al;
                    bool dato=r.name=="dia"||r.name=="txtBueyes"||r.name=="txtCargaLlevada"||r.name=="txtCargaMax";
                    Fuente(t,r.name=="txt"?30:dato?r.name=="dia"?14:17:18,dato?arena:pergamino,dato,r.name=="dia"?5:0);
                    if(r.name=="dia"){
                        t.fontStyle=FontStyles.UpperCase;
                        t.raycastTarget=false;
                    }
                }
            }
            Via("CCarga/Bueyes",537,116,32,32);
            Via("CCarga/txtBueyes",537,92,46,18);
            Via("CCarga/txtCarga",457,115,104,26,TextAlignmentOptions.MidlineLeft);
            Via("CCarga/txtCargaLlevada",355,115,96,28,TextAlignmentOptions.MidlineRight);
            Via("CCarga/txtCargaMax",319,115,51,28,TextAlignmentOptions.MidlineLeft);
            pesoActual=Buscar(Viaje+"CCarga/txtCargaLlevada")?.GetComponent<TMP_Text>();
            pesoMaximo=Buscar(Viaje+"CCarga/txtCargaMax")?.GetComponent<TMP_Text>();
            if(pesoMaximo)pesoMaximo.enabled=false;
            Via("CFatiga/Fatiga",537,54,33,33);
            Via("CFatiga/txtFatiga",434,62,150,25,TextAlignmentOptions.MidlineLeft);
            Situar(gradoFatiga.rectTransform,ancho-329,62,54,26);
            Fuente(gradoFatiga,17,new Color32(183,202,154,255),true);
            gradoFatiga.alignment=TextAlignmentOptions.MidlineRight;
            Situar(Buscar(Descanso),ancho-132,82,220,110);
            Via("RellenoCirculoFondoDescanso/txt",73,69,126,40,TextAlignmentOptions.MidlineLeft);
            Via("RelojRota/dia",73,102,126,25,TextAlignmentOptions.MidlineLeft);
            Situar(Buscar(Batalla),ancho-136,82,256,132);
            var rotulo=Buscar(Batalla+"/txt");
            if(rotulo && rotulo.TryGetComponent<TMP_Text>(out var accion)){
                // Dos líneas debajo del día, sin modificar la cadena traducida.
                Situar(rotulo,ancho-73,58,126,56);
                Fuente(accion,24,new Color32(255,232,191,255));
                accion.textWrappingMode=TextWrappingModes.Normal;
                accion.alignment=TextAlignmentOptions.Left;
                accion.raycastTarget=false;
            }
            Situar(carrilPeso,ancho-405.5f,92.5f,207,7);
            for(int i=0;i<6;i++)Situar(cansancio[i].rectTransform,ancho-494+35*i,40,39,10);
        }
        // Coordenadas de la maqueta sobre un lienzo virtual de 1920 unidades.
        float k=Mathf.Min(1,ancho/1920);
        void Arriba(RectTransform r,float x,float y,float w,float h){
            Situar(r,ancho*x/1920,y,w*k,h*k,true);
        }
        if(fondoEsperanza){
            float x=ancho*984/1920;
            Situar(fondoEsperanza.rectTransform,x,43,194,74,true);
            fondoEsperanza.rectTransform.localScale*=k;
            Situar(Buscar(Top+"CEsperanza/Esperanza"),x-47*k,43,48*k,48*k,true);
            var v=Buscar(Top+"CEsperanza/txtEsperanza");
            Situar(v,x+32*k,43+11*k,80*k,48,true);
            if(v&&v.TryGetComponent<TMP_Text>(out numeros[4])){
                numeros[4].alignment=TextAlignmentOptions.MidlineLeft;
                Fuente(numeros[4],32*k,new Color32(255,237,200,255));
            }
        }
        if(cueroAlto)Situar(cueroAlto.rectTransform,centro,43.5f,ancho,87,true);
        if(climaActual)Arriba(climaActual.rectTransform,361,43,38,38);
        if(aroRegion)Arriba(aroRegion.rectTransform,64,46,80,80);
        if(emblema)Arriba(emblema.rectTransform,64,46,55,55);
        if(anchoAliento){
            Situar(anchoAliento,ancho*636/1920,43,164,26,true);
            anchoAliento.localScale*=k;
        }
        var augurio=Buscar(Top+"CPresagios/Oro");
        Arriba(augurio,410,43,33,33);
        if(augurio && augurio.TryGetComponent<Image>(out var ojo)){
            ojo.overrideSprite=LibroUI.Arte("Augurio");ojo.color=Color.white;ojo.preserveAspect=true;
        }
        OcultarArte(Top+"CPresagios/Sombra");
        var zona=Buscar(Top+"UIDescripcionZona/NombreZonatxt");
        float inicio=ancho*113/1920;
        if(epoca){
            Situar(epoca.rectTransform,inicio+110*k,24,220*k,22,true);
            Fuente(epoca,14*k,arena,true,8);epoca.alignment=TextAlignmentOptions.MidlineLeft;
        }
        Situar(zona,inicio+110*k,52,220*k,43,true);
        if(zona&&zona.TryGetComponent<TMP_Text>(out var nombre)){
            Fuente(nombre,27*k,new Color32(247,232,203,255));nombre.alignment=TextAlignmentOptions.MidlineLeft;
        }
        float[] ubicacion={1133,1296,1503,1698};
        for(int i=0;i<recursos.Length;i++){
            if(!rotulos[i])continue;
            float x=ancho*ubicacion[i]/1920;
            var ruta=Top+"C"+recursos[i]+"/";
            if(i==0 && accesoMilicia)Situar(accesoMilicia,x+77*k,43,154*k,66,true);
            Situar(Buscar(ruta+recursos[i]),x+21.5f*k,43,43*k,43*k,true);
            if(i==1 && interruptorRaciones){
                Situar(interruptorRaciones.rectTransform,x+126.5f*k,64,anchoRaciones,altoRaciones,true);
                interruptorRaciones.rectTransform.localScale*=k;
            }
            Situar(rotulos[i].rectTransform,x+109*k,i==1?13:25,112*k,i==1?18:25,true);
            Fuente(rotulos[i],13*k,arena,true,8);
            rotulos[i].alignment=TextAlignmentOptions.MidlineLeft;
            var cant=Buscar(ruta+"txt"+recursos[i]);
            Situar(cant,x+(i<2?83:101)*k,i==1?34:53,(i<2?60:96)*k,i==1?30:40,true);
            if(cant&&cant.TryGetComponent<TMP_Text>(out numeros[i])){
                numeros[i].alignment=TextAlignmentOptions.MidlineLeft;
                Fuente(numeros[i],26*k,pergamino);
                if(i==1)numeros[i].overflowMode=TextOverflowModes.Overflow;
            }
            if(i<2){
                var extra=Buscar(ruta+(i==0?"txtMilicias":"txtDescansos"));
                if(i==0)Situar(iconoMilicia,x+115*k,53,29*k,29*k,true);
                Situar(extra,x+(i==0?143:156)*k,i==0?54:34,(i==0?26:82)*k,i==0?28:23,true);
                if(extra&&extra.TryGetComponent<TMP_Text>(out var sec)){
                    Fuente(sec,(i==0?19:16)*k,i==0?Oro:pergamino,true);
                    if(i==0)sec.alignment=TextAlignmentOptions.MidlineLeft;
                }
            }
        }
        Arriba(Buscar("btnOpciones"),1868,43,52,52);
    }
    void ActualizarMarcha(CampaignManager cm,RectTransform raiz,float dt){
        if(!raizMarcha){raizMarcha=raiz;CrearMarcha();}
        if(alertaSuministrosAnterior!=cm.alertaSuministros){
            alertaSuministrosAnterior=cm.alertaSuministros;
            if(alertaSuministrosAnterior)OcultarMarcaAnterior(alertaSuministrosAnterior.transform);
        }
        if(!escasez)escasez=MarcaMarcha(Buscar(Top+"CSuministros/Suministros"));
        MostrarMarcaMarcha(escasez,alertaSuministrosAnterior && alertaSuministrosAnterior.activeSelf);
        if(atajos[0]&&atajos[1]&&(Time.frameCount%30==0 || numero<0)){
            atajos[0].text=Hotkeys.ShortName(HotkeyAction.CampFollowers);
            atajos[1].text=Hotkeys.ShortName(HotkeyAction.CampUpgrades);
        }
        int n=lista?lista.childCount:0;
        if(numero!=n||medidaMarcha!=raiz.rect.size){
            numero=n;medidaMarcha=raiz.rect.size;Disponer(n);
        }
        int zona=cm.scAtributosZona==null?0:cm.scAtributosZona.ID;
        ActualizarInterruptorRaciones(cm.BajasRaciones);
        if(Time.frameCount%6==0 || idiomaMarcha!=Idioma)cm.RefrescarAyudaRecursos();
        if(Time.frameCount%15==0 || idiomaMarcha!=Idioma)cm.RefrescarIndicadorRaciones();
        bool noche=cm.EsNocheActual();
        if(epoca&&(nocheMarcha!=noche||zona!=zonaMarcha||idiomaMarcha!=Idioma)){
            nocheMarcha=noche;
            epoca.text=T("REGIÓN","REGION","REGIÃO","区域")+" "+(zona==3?"III":zona==2?"II":"I")+"  ·  "+
                (noche?T("NOCHE","NIGHT","NOITE","夜"):T("DÍA","DAY","DIA","昼"));
        }
        if(climaActual && ultimoClima!=cm.intTipoClima){
            ultimoClima=cm.intTipoClima;
            string id=ultimoClima>0&&ultimoClima<tiempoViaje.Length?tiempoViaje[ultimoClima]:"Desconocida";
            climaActual.overrideSprite=Resources.Load<Sprite>("Ascua/"+id);
            climaActual.preserveAspect=true;climaActual.color=new Color32(235,193,129,255);
        }
        for(int j=0;j<5;j++)if(numeros[j]){
            var valor=numeros[j];
            var tono=j==4?new Color32(255,237,200,255):pergamino;
            if(j!=4 && valor.color.r>.7f && valor.color.g<.35f)continue;
            if(valor.color!=tono)valor.color=tono;
        }
        if(idiomaMarcha!=Idioma||zona!=zonaMarcha){
            idiomaMarcha=Idioma;zonaMarcha=zona;
            if(emblema){
                emblema.sprite=Resources.Load<Sprite>("Ascua/"+(zona switch{1=>"Glain",2=>"Paso",3=>"Nedukazal",_=>"Desconocida"}));
                emblema.preserveAspect=true;
                emblema.color=new Color32(255,238,173,255);
                emblema.enabled=emblema.sprite!=null;
            }
            string[] titulos={T("CIVILES","CIVILIANS","CIVIS","平民"),T("SUMINISTROS","SUPPLIES","SUPRIMENTOS","补给"),T("MATERIALES","MATERIALS","MATERIAIS","材料"),T("ORO","GOLD","OURO","金币")};
            for(int i=0;i<4;i++)if(rotulos[i])rotulos[i].text=titulos[i];
            if(rotuloEsperanza)rotuloEsperanza.text=T("ESPERANZA","HOPE","ESPERANÇA","希望");
        }
        if(carrilPeso){
            
            int carga=cm.CargaVisible,max=cm.CapacidadVisible;
            int etapa=Mathf.Clamp(cm.GetFatigaActual(),-1,5);
            if(etapa!=ultimaEtapa){
                ultimaEtapa=etapa;
                gradoFatiga.text=(etapa+1)+" / 6";
                gradoFatiga.color=etapa>=3?Rojo:tintas[0];
            }
            if(rotuloFatiga && nombreFatiga!=rotuloFatiga.text){
                string original=rotuloFatiga.text;
                int corte=original.LastIndexOf('(');
                nombreFatiga=corte>0 && original.EndsWith(")")?original.Substring(0,corte).TrimEnd():original;
                if(etapa==0 && nombreFatiga=="Descansados")nombreFatiga=T("Descansados","Rested","Descansados","休整充足");
                if(nombreFatiga!=original)rotuloFatiga.text=nombreFatiga;
            }
            if(pesoActual){
                if((pesoActual.text?.StartsWith("(")??false)||carga!=ultimoPeso||max!=ultimoMax){
                    pesoActual.text=carga+" / "+max;
                    ultimoPeso=carga;ultimoMax=max;
                }
                pesoActual.color=carga>max?Rojo:new Color32(229,193,136,255);
            }
            if(rotuloFatiga)rotuloFatiga.color=etapa>=3?Rojo:new Color32(217,202,169,255);
            MostrarMarcaMarcha(exceso,carga>max);
            MostrarMarcaMarcha(agotados,etapa>=4);
            peso.rectTransform.sizeDelta=new Vector2(207*Mathf.Clamp01(carga/(float)Mathf.Max(1,max)),7);
            peso.color=carga>max?Rojo:Color.white;
            for(int i=0;i<6;i++){
                cansancio[i].sprite=LibroUI.Arte(i<=etapa?"PasoActivo":i<3?"PasoVacio":"PasoRojo");
                cansancio[i].color=i<=etapa&&i>=3?Rojo:Color.white;
            }
        }
        if(fondoEsperanza){
            int h=cm.GetEsperanzaActual();
            MostrarMarcaMarcha(desanimo,h<20,true);
            porcentajeEsperanza.fillAmount=h/100f;
            porcentajeEsperanza.color=h<20?Rojo:Color.white;
            fondoEsperanza.color=h<20?new Color(2f,.59f,.55f):Color.white;
        }
        if(riel){
            float pulso=.5f-.5f*Mathf.Cos(Time.unscaledTime*1.72f);
            pulsoRuta.rectTransform.localScale=Vector3.one*(.78f+.36f*pulso);
            // Nodo final en x=11. LlegarANodo guarda x+1.
            const float final=35+12*CampaignManager.HorasPorPasoMapa;
            float x=Mathf.Clamp01(cm.GetPosicionAlientoNegro()/final);
            avance=avance<0?x:Mathf.MoveTowards(avance,x,dt*.4f);
            niebla.sizeDelta=new Vector2(279*avance,8);
            rueda.anchoredPosition=new Vector2(279*Mathf.Clamp01((35+cm.GetPosicionCaravana()*CampaignManager.HorasPorPasoMapa)/final),-6);
        }
    }
    void ActualizarPaletaAliento(CampaignManager cm,float onda){
        if(!AlientoNegroVolumenRuntime.ObtenerTinteHud(cm.gameObject.scene,out var tinte))
            tinte=new Color(.08f,.41f,.34f);

        // Compensación leve para que el relleno pequeño se lea sobre el riel oscuro.
        var barra=Color.Lerp(tinte,new Color(.30f,.57f,.48f),.14f);
        barra.a=235f/255f;
        rellenoAliento.color=barra;

        // La corona ya tiene verde horneado. Mantener el detalle y acercar la
        // proporción de canales al tinte regional, sin añadir luminancia.
        float verde=Mathf.Max(.06f,tinte.g);
        float rojo=Mathf.Lerp(.78f,Mathf.Clamp01(tinte.r/verde),.62f)*(.84f/.78f);
        float azul=Mathf.Lerp(.63f,Mathf.Clamp01(tinte.b/verde),.72f)*(.84f/.63f);
        vapor.color=new Color(Mathf.Clamp01(rojo),.84f,Mathf.Clamp01(azul),1);
        var aura=Color.Lerp(tinte,barra,.55f);
        aura.a=suspendido?0:.028f+.013f*onda;
        halo.color=aura;

        var punta=Color.Lerp(tinte,new Color(.30f,.67f,.58f),.40f);
        punta.a=.16f+.15f*(.5f-.5f*Mathf.Cos(Time.unscaledTime*1.72f));
        pulsoRuta.color=punta;
    }
}
