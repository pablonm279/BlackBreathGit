using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Newtonsoft.Json;
using V=SequitoPanelVisual;
using A=TMPro.TextAlignmentOptions;

public partial class AsentamientoManager
{
    RectTransform vista, lienzo, globo, modal;
    Button origenDialogo;
    bool dialogoCancelable;
    readonly Dictionary<string,Texture2D> texturas = new();
    readonly Button[] tabs = new Button[4];
    static readonly Color OroUI = new Color32(228,183,111,255), Marfil = new Color32(244,228,202,255),
        Claro = new Color32(210,192,169,255), Verde = new Color32(185,206,146,255),
        Rojo = new Color32(240,147,116,255), Borde = new Color32(180,136,78,115);
    float brilloHasta;
    int idioma;
    Dictionary<string,string[]> textos;
    int Idioma => TRADU.i ? Mathf.Clamp(TRADU.i.nIdioma-1,0,3) : 0;
    string T(string k) => textos[k][idioma];
    string Rasgo(int i) => T("trait"+i);
    string Clase(int i) => BitacoraTextos.NombreClase(i);
    string Lugar => T(new[]{"market","bar","square","inn"}[(int)destino-1]);
    string Dinero(int n) => n+" "+T("gold");
    static void Sonar(string id) => LibroUI.Sonar(id);

    void ConstruirVista()
    {
        textos = JsonConvert.DeserializeObject<Dictionary<string,string[]>>(Resources.Load<TextAsset>("Villa/Textos").text);
        foreach(Transform t in panelRoot) t.gameObject.SetActive(false);
        if(fondoPanel) fondoPanel.enabled=false;
        fondoPanelVisibleAntesDeTransicion=false;
        panelRoot.localScale=Vector3.one;
        panelRoot.sizeDelta=new Vector2(1200,694);
        panelRoot.anchoredPosition=Vector2.zero;
        vista=V.Rect(panelRoot,"VistaAsentamiento",0,0,1200,694);
        vista.anchorMin=vista.anchorMax=vista.pivot=Vector2.one*.5f;
        vista.anchoredPosition=Vector2.zero;
        panelContenido=vista.gameObject;
        ConstruirRuinas();
    }
    void LiberarTexturas()
    {
        if(anillo)Destroy(anillo);
        foreach(var t in texturas.Values) if(t) Destroy(t);
        texturas.Clear();
    }
    Texture2D ArteVilla(string k)
    {
        if(texturas.TryGetValue(k,out var t)) return t;
        var asset=Resources.Load<TextAsset>("Villa/"+k);
        if(!asset) return null;
        t=new Texture2D(2,2,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        t.LoadImage(asset.bytes,true);
        return texturas[k]=t;
    }
    RawImage Arte(RectTransform r,string k,float x,float y,float w,float h,Color? c=null)
    {
        var a=VistaCampaniaUI.Textura(V.Rect(r,k,x,y,w,h),ArteVilla(k));
        a.color=c??Color.white;
        return a;
    }
    Image Caja(RectTransform r,float x,float y,float w,float h,Color c,bool ray=false) =>
        VistaCampaniaUI.Sólido(V.Rect(r,"Fondo",x,y,w,h),c,ray);
    void Filete(RectTransform r,float w,float h)
    {
        Caja(r,0,0,w,1,Borde); Caja(r,0,h-1,w,1,Borde);
        Caja(r,0,0,1,h,Borde); Caja(r,w-1,0,1,h,Borde);
    }
    void Icono(RectTransform r,Sprite s,float x,float y,float lado)
    {
        if(!s) return;
        Image a=Caja(r,x,y,lado,lado,Color.white);
        a.sprite=s;a.preserveAspect=true;
    }
    void Recurso(RectTransform r,string id,float x,float y,float lado=32) =>
        Icono(r,Resources.Load<Sprite>("Imagenes/RecursosSprites/"+id),x,y,lado);

    TextMeshProUGUI L(RectTransform r,string texto,float x,float y,float w,float h,float tam=20,Color? color=null,bool serif=false,A al=A.MidlineLeft)
    {
        var l=V.Texto(r,"Texto",texto,x,y,w,h,tam,color??Marfil,al);
        TipografiaInterfaz.Asignar(l,serif?TipografiaInterfaz.Nombre:TipografiaInterfaz.Detalle);
        l.fontSizeMin=Mathf.Min(13,tam);
        l.overflowMode=TextOverflowModes.Overflow;
        return l;
    }
    void K(RectTransform r,string txt,float x,float y,float w)
    {
        var l=L(r,txt.ToUpperInvariant(),x,y,w,28,16,OroUI);
        TipografiaInterfaz.Asignar(l,TipografiaInterfaz.Datos);
        l.characterSpacing=11;
    }
    void Evento(RectTransform r,EventTriggerType tipo,Action f)
    {
        var ev=r.GetComponent<EventTrigger>()??r.gameObject.AddComponent<EventTrigger>();
        var e=new EventTrigger.Entry{eventID=tipo};
        e.callback.AddListener(_=>f());ev.triggers.Add(e);
    }
    Button Boton(RectTransform r,string titulo,float x,float y,float w,float h,Action f,bool activo=true,int tipo=0,string nombre="OpcionVilla")
    {
        var caja=V.Rect(r,nombre,x,y,w,h);
        if(tipo==1) Arte(caja,"primary",0,0,w,h);
        if(tipo==0) Filete(caja,w,h);
        var tint=Caja(caja,0,0,w,h,Color.white,true);
        var b=caja.gameObject.AddComponent<Button>();
        // El cambio de estado del CanvasGroup no es un gesto de puntero.
        // Mantener el tinte inicial al abrir y animarlo sólo con la interacción.
        b.transition=Selectable.Transition.None;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        b.interactable=activo;
        Color normal=activo?new Color(1,.7f,.35f,tipo==0?.045f:0):new Color(.09f,.06f,.05f,.48f);
        Color foco=new Color(1,.7f,.33f,.14f);
        tint.canvasRenderer.SetColor(normal);
        bool dentro=false;
        void Pintar(Color color)=>tint.CrossFadeColor(color,AccessibilitySettings.ReduceFlashes?0:.13f,true,true);
        Evento(caja,EventTriggerType.PointerEnter,()=>{
            dentro=true;
            if(!b.IsInteractable()||bloqueado)return;
            Pintar(foco);
            Sonar("Roce");
        });
        Evento(caja,EventTriggerType.PointerExit,()=>{dentro=false;Pintar(normal);});
        Evento(caja,EventTriggerType.PointerDown,()=>{
            if(b.IsInteractable()&&!bloqueado)Pintar(new Color(.12f,.06f,.03f,.32f));
        });
        Evento(caja,EventTriggerType.PointerUp,()=>Pintar(dentro&&b.IsInteractable()&&!bloqueado?foco:normal));
        if(titulo.Length>0)L(caja,titulo,6,1,w-12,h-2,tipo==1?25:tipo==2?24:18,activo?Marfil:Claro,tipo!=0,A.Center);
        if(!activo)caja.gameObject.AddComponent<CanvasGroup>().alpha=.52f;
        b.onClick.AddListener(()=>{
            if(modal && !b.transform.IsChildOf(modal))return;
            if(!b || !b.isActiveAndEnabled || !b.interactable || bloqueado || accionEnCurso || !asentamientoAbierto) return;
            Sonar(nombre=="CerrarVilla"||nombre=="VolverVilla"?"Cierre":"Pulso");
            if(!modal)origenDialogo=b;
            f();
        });
        return b;
    }
    void Ayuda(RectTransform r,string titulo,string detalle,float x,float y,float w=394,float h=158)
    {
        Evento(r,EventTriggerType.PointerEnter,()=>{
            if(modal||bloqueado)return;
            if(globo)Destroy(globo.gameObject);
            globo=V.Rect(lienzo,"Ayuda",x,y,w,h);
            globo.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            Arte(globo,"marco",0,0,w,h);
            Filete(globo,w,h);
            L(globo,titulo,22,14,w-44,39,27,Marfil,true);
            L(globo,detalle,22,57,w-44,h-73,20,Claro,false,A.TopLeft);
            StartCoroutine(Aparecer(globo,.15f));
        });
        Evento(r,EventTriggerType.PointerExit,()=>{if(globo)Destroy(globo.gameObject);globo=null;});
    }
    IEnumerator Aparecer(RectTransform r,float dur=.29f,float espera=0)
    {
        if(!r.TryGetComponent<CanvasGroup>(out var group))group=r.gameObject.AddComponent<CanvasGroup>();
        if(AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes)yield break;
        Vector2 pos=r.anchoredPosition;
        float opacidad=group.alpha;
        group.alpha=0;
        if(espera>0) yield return new WaitForSecondsRealtime(espera);
        for(float t=0;r && t<dur;t+=Time.unscaledDeltaTime)
        {
            float k=1-Mathf.Pow(1-t/dur,3);
            group.alpha=k*opacidad;r.anchoredPosition=pos-Vector2.up*8*(1-k);
            yield return null;
        }
        if(r){group.alpha=opacidad;r.anchoredPosition=pos;}
    }
    void Limpiar()
    {
        if(lienzo){lienzo.gameObject.SetActive(false);Destroy(lienzo.gameObject);}
        globo=modal=null;
        origenDialogo=null;
        lienzo=V.Rect(vista,"DetalleDestino",0,0,1200,694);
    }
    void ActualizarInterfaz()
    {
        if(!asentamientoAbierto||visita==null||!vista||!vista.gameObject.activeInHierarchy)return;
        if(CerradoPorIncendio(destino))
        {
            destino=CerradoPorIncendio(AccionAsentamiento.PuestoComercial)
                ? AccionAsentamiento.PlazaPrincipal : AccionAsentamiento.PuestoComercial;
            visita.resultado=0;
        }
        idioma=Idioma;
        Limpiar();
        if(visita.minimizada)
        {
            Dialogo(T("here"),T("day")+" "+C.numeroTurno+" · "+C.FormatearHoraCampania(C.ObtenerHoraActual()),T("open"),Minimizar,false);
            // El modal intercepta el mapa. Habilitar sólo el reloj sin atravesar el bloqueo.
            var viaje=C.goCanvas.GetComponentInChildren<ViajeAscuaCampania>(true);
            if(viaje)viaje.AgregarAcceso(modal,()=>{if(PuedeRetomarVisita)Minimizar();});
            return;
        }
        Caja(lienzo,-1600,-1200,4400,3100,new Color(0,0,0,.38f),true);
        Arte(lienzo,"marco",0,0,1200,694).raycastTarget=true;
        Arte(lienzo,"town",54,20,44,44,OroUI);
        L(lienzo,T("town"),109,11,479,60,42,Marfil,true);
        Recurso(lienzo,"oro",655,40);
        L(lienzo,Dinero(Oro),695,32,120,48,22,Marfil,true);
        Caja(lienzo,817,41,1,29,Borde);
        int max=ObtenerMaxAcciones();
        txtAccionesDisponibles=L(lienzo,T("actions")+"  "+accionesRestantes+" / "+max,839,32,124,48,21,Marfil,true);
        for(int i=0;i<max;i++)
        {
            var rombo=Caja(lienzo,970+i*Mathf.Min(21,66f/max),51,11,11,i<accionesRestantes?OroUI:Borde);
            rombo.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        Boton(lienzo,"",1050,29,104,54,Minimizar,true,2,"CerrarVilla");
        Arte(lienzo,"x",1060,45,22,22,OroUI);
        L(lienzo,T("close"),1091,29,71,54,17);
        for(int i=0;i<2;i++)
        {
            int id=i==0?visita.a:visita.b;
            bool oculto=i==1&&!visita.conocido;
            string nombre=oculto?T("unknownTrait"):Rasgo(id);
            var r=Caja(lienzo,54+i*194,68,192,37,Color.clear,true).rectTransform;
            var l=L(r,"◇  "+nombre,0,0,191,37,18,oculto?Claro:OroUI);
            TipografiaInterfaz.Asignar(l,TipografiaInterfaz.Datos);
            if(i==1&&brilloHasta>Time.unscaledTime)StartCoroutine(Brillar(l));
            Ayuda(r,nombre,oculto?T("discover"):T("desc"+id),54+i*194,106);
        }
        int[] x={54,372,617,929,1148};
        string[] ids={"market","bar","square","inn"}, arte={"scale","mug","fountain","moon"};
        for(int i=0;i<4;i++)
        {
            var a=(AccionAsentamiento)(i+1);
            int w=x[i+1]-x[i]-4;
            bool elegido=a==destino;
            if(elegido)
            {
                Arte(lienzo,"tab",x[i],114,w,75);
                var marca=Caja(lienzo,x[i]+w*.5f-4,184,9,9,OroUI);
                marca.rectTransform.pivot=Vector2.one*.5f;
                marca.rectTransform.anchoredPosition=new Vector2(x[i]+w*.5f,-188);
                marca.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            bool quemado=CerradoPorIncendio(a);
            var b=Boton(lienzo,"",x[i],113,w,75,()=>ElegirDestino(a),visita.fase==0&&!quemado,2,"LugarVilla"+i);
            tabs[i]=b;
            var r=(RectTransform)b.transform;
            if(quemado)
            {
                Caja(r,2,3,w-4,69,new Color32(36,27,24,244));
                Caja(r,3,3,w-6,3,new Color32(97,59,46,225));
                Caja(r,5,69,w-10,2,new Color32(75,51,43,210));
                Caja(r,7,62,w*.52f,5,new Color32(17,15,14,123));
                Arte(r,arte[i],16,15,24,24,new Color32(125,106,94,255));
                Arte(r,"x",19,21,18,18,Rojo);
                L(r,T(ids[i]),49,6,w-59,36,23,new Color32(159,139,125,255),true,A.Center);
                L(r,TextoCierreIncendio,10,43,w-20,25,16,Rojo,false,A.Center);
                Ayuda(r,TextoCierreIncendio,DetalleCierreIncendio,Mathf.Min(x[i],790),190);
                continue;
            }
            // La columna del icono nunca invade la del nombre al variar la letra.
            var l=L(r,T(ids[i]),49,0,w-59,75,25,elegido?new Color32(255,217,153,255):Claro,true,A.Center);
            EscaladoFuentesGlobal.RegistrarTamanoBase(l);
            float inicio=49+(w-59-Mathf.Min(w-59,l.preferredWidth))*.5f;
            Arte(r,arte[i],inicio-39,23,30,30,OroUI);
        }
        btnPuestoComercial=tabs[0];btnTaverna=tabs[1];btnPlazaPrincipal=tabs[2];btnPosada=tabs[3];
        if(ServicioQuemado!=0)tabs[ServicioQuemado-1]=null; // La cruceta salta el servicio cerrado.
        btnMarcharse=Boton(lienzo,T("leave")+"  →",47,625,162,54,PreguntarSalida,true,2,"MarcharseVilla");
        var cuerpo=V.Rect(lienzo,"Contenido",0,188,1200,428);
        string pie=accionesRestantes>0?T("any"):T("ready");
        if(destino==AccionAsentamiento.Taverna)pie=Taberna(cuerpo);
        else if(destino==AccionAsentamiento.PlazaPrincipal && visita.resultado==0)pie=Plaza(cuerpo);
        else Servicios(cuerpo);
        if(ServicioQuemado!=0&&string.IsNullOrEmpty(aviso))
        {
            string servicio=ServicioQuemado==1?"market":ServicioQuemado==2?"bar":"inn";
            pie=T(servicio)+" - "+TextoCierreIncendio+". "+pie;
        }
        L(lienzo,string.IsNullOrEmpty(aviso)?pie:aviso,221,624,924,54,17,Claro,false,A.MidlineRight);
        StartCoroutine(Aparecer(cuerpo));
    }
    IEnumerator Brillar(TMP_Text l)
    {
        while(l && !AccessibilitySettings.ReduceFlashes && Time.unscaledTime<brilloHasta)
        {
            l.color=Color.Lerp(OroUI,Color.white,Mathf.PingPong((brilloHasta-Time.unscaledTime)*2,1));
            yield return null;
        }
        if(l)l.color=OroUI;
    }
    void Update()
    {
        if(!asentamientoAbierto||visita==null||bloqueado||accionEnCurso)return;
        if(idioma!=Idioma){ActualizarInterfaz();return;}
        if(Input.GetKeyDown(KeyCode.Escape) && EntradaMando.EscapeDown() && !OpcionesCargarPlayerPrefsUI.HayAbierta)
        {
            Sonar("Cierre");
            if(modal && dialogoCancelable && !visita.minimizada)CancelarDialogo();
            else if(modal&&!visita.minimizada)ActualizarInterfaz();else Minimizar();
            return;
        }
        if(!modal && visita.fase==0)CicloPestanasMando.Procesar(tabs,(int)destino-1,i=>ElegirDestino((AccionAsentamiento)(i+1)));
    }
    internal bool PuedeRetomarVisita => asentamientoAbierto && visita!=null && visita.minimizada && !bloqueado && !accionEnCurso;
    void Minimizar(){visita.minimizada=!visita.minimizada;ActualizarInterfaz();if(visita.minimizada)GuardarDecision();}
    void PreguntarSalida()
    {
        Dialogo(T("leave")+"?",T(accionesRestantes>0||visita.rondas%2==1?"lose":"ready"),T("leave")+" →",()=>{
            var cm=C;
            Sonar("Cierre");
            CerrarSilencioso();
            cm.TryAutosaveCampania("asentamiento-salida",out _);
        },true,T("stay"));
    }
    RectTransform Ventana()
    {
        dialogoCancelable=false;
        if(modal)Destroy(modal.gameObject);
        if(globo)Destroy(globo.gameObject);
        modal=Caja(lienzo,-1600,-1200,4400,3100,new Color(0,0,0,.63f),true).rectTransform;
        var marco=V.Rect(modal,"DialogoVilla",1880,1390,640,314);
        Arte(marco,"marco",0,0,640,314);
        var r=V.Rect(marco,"Contenido",0,0,640,314);
        StartCoroutine(Aparecer(r,.2f));
        return r;
    }
    void CancelarDialogo()
    {
        modal.gameObject.SetActive(false);
        Destroy(modal.gameObject);
        modal=null;
        if(origenDialogo)AtajoBotonMando.Enfocar(origenDialogo.transform);
        origenDialogo=null;
    }
    void Dialogo(string titulo,string texto,string ok,Action confirmar,bool cancelar=true,string volver=null,bool habil=true)
    {
        var r=Ventana();
        L(r,titulo,22,24,596,63,34,Marfil,true,A.Center);
        L(r,texto,38,92,564,109,22,Claro,true,A.Center);
        var aceptar=Boton(r,ok,cancelar?334:169,225,cancelar?251:302,52,confirmar,habil,0,"AceptarVilla");
        AtajoBotonMando.Principal(aceptar);
        dialogoCancelable=cancelar;
        if(cancelar){
            var atras=Boton(r,volver??T("cancel"),55,225,240,52,CancelarDialogo,true,0,"VolverVilla");
            AtajoBotonMando.Volver(atras);
            AtajoBotonMando.Enfocar(atras.transform);
        }else AtajoBotonMando.Enfocar(aceptar.transform);
    }
    void DialogoRespuestaTaverna(Personaje hablante,string titulo,string frase,string cambio)
    {
        var r=Ventana();
        L(r,titulo,22,24,596,63,34,Marfil,true,A.Center);
        if(hablante.spRetrato)
        {
            var retrato=V.Rect(r,"RetratoHablanteTaverna",43,104,60,60);
            Caja(retrato,0,0,60,60,new Color(0f,0f,0f,.22f));
            Icono(retrato,hablante.spRetrato,2,2,56);
            Filete(retrato,60,60);
        }
        L(r,hablante.sNombre,122,100,472,28,21,OroUI,true);
        L(r,"«"+frase+"»",122,129,472,49,22,Claro,true);
        L(r,cambio,38,182,564,30,19,Claro,false,A.Center);
        Boton(r,T("continue"),169,225,302,52,ActualizarInterfaz,true,0,"AceptarVilla");
    }
    IEnumerator Tirada(int objetivo,int dado,Action<int> fin)
    {
        bloqueado=true;
        var r=Ventana();
        L(r,T("roll"),35,30,570,50,23,OroUI,false,A.Center);
        var l=L(r,"",90,78,460,137,88,Marfil,true,A.Center);
        L(r,T("chance")+" · "+objetivo+" %",35,220,570,52,22,Claro,false,A.Center);
        for(int i=0;i<16 && !AccessibilitySettings.ReduceFlashes && !AccessibilitySettings.ReduceCameraSway;i++){l.text=UnityEngine.Random.Range(1,101).ToString();yield return new WaitForSecondsRealtime(.055f);}
        l.text=dado.ToString();l.color=dado<=objetivo?Verde:Rojo;
        Sonar(dado<=objetivo?"Pulso":"Cierre");
        yield return new WaitForSecondsRealtime(.56f);
        bloqueado=false;
        fin(dado);
    }
    IEnumerator RelojVisita(AccionAsentamiento accion)
    {
        canvasGroup.interactable=false;
        var inicio=vista.anchoredPosition;
        for(float t=0;t<.36f;t+=Time.unscaledDeltaTime)
        {
            float k=t/.36f;
            canvasGroup.alpha=1-k;
            vista.anchoredPosition=inicio-Vector2.up*9*k;
            vista.localScale=Vector3.one*(1-.014f*k);
            yield return null;
        }
        vista.anchoredPosition=inicio;vista.localScale=Vector3.one;
        OcultarInterfazCampaniaParaTransicion();
        Limpiar();
        canvasGroup.alpha=1;
        bool posada=accion==AccionAsentamiento.Posada, ronda=accion==AccionAsentamiento.Taverna;
        float horas=posada?DuracionPosadaHoras:ronda?2:DuracionAccionHoras;
        var tipo=posada?TipoAvanceTiempoCampania.Posada:TipoAvanceTiempoCampania.Asentamiento;
        Caja(lienzo,-1600,-1200,4400,3100,new Color(0,0,0,.52f),true);
        var reloj = new RelojPasoTiempo(this, lienzo);
        reloj.Iniciar(C, horas, Lugar, T("clock"+(int)accion));
        Sonar("Ruta");
        AudioSource brindis=null;
        if(ronda)
        {
            brindis=lienzo.gameObject.AddComponent<AudioSource>();
            brindis.clip=Resources.Load<AudioClip>("Villa/Brindis0");
            brindis.ignoreListenerPause=true;
            AjustesAudio.AplicarVolumenSfx(brindis,.63f);
            brindis.Play();
        }
        // Usar fracciones binarias exactas. El reloj de campaña descarta intervalos diminutos.
        float acumulado=0, inicioReloj=Time.unscaledTime;
        while(acumulado<horas)
        {
            float t=Mathf.Clamp01((Time.unscaledTime-inicioReloj)/2.35f);
            float hasta=Mathf.Round(horas*256*Mathf.SmoothStep(0,1,t))/256f;
            if(hasta>acumulado) C.AvanzarTiempoCampania(hasta-acumulado,tipo,1,posada?1:MultiplicadorCuracionViajeAsentamiento,!posada);
            acumulado=hasta;
            reloj.Actualizar();
            yield return null;
        }
        for(float t=0;t<.36f;t+=Time.unscaledDeltaTime)
        {
            canvasGroup.alpha=1-t/.36f;
            if(brindis)AjustesAudio.AplicarVolumenSfx(brindis,.63f*canvasGroup.alpha);
            yield return null;
        }
        if(brindis)brindis.Stop();
        OcultarContenidoPrincipal();
        canvasGroup.alpha=0;
        canvasGroup.blocksRaycasts=false;
    }
    // Comparte la presentación, sin decidir cuánto ni a qué ritmo avanza la campaña.
    internal sealed class RelojPasoTiempo
    {
        readonly Image dial, marcaHora;
        readonly TextMeshProUGUI titulo, dia, hora, duracion, estado;
        CampaignManager campania;
        double inicio;
        float horas;
        string accion;
        bool cuentaAtras;
        int diaAnterior, minutoAnterior, restantesAnteriores;

        internal static RelojPasoTiempo EnPantalla(CampaignManager cm, RectTransform padre)
        {
            var fondo = VistaCampaniaUI.Rect(padre, "Velo del reloj");
            fondo.anchorMin = Vector2.zero;
            fondo.anchorMax = Vector2.one;
            fondo.offsetMin = fondo.offsetMax = Vector2.zero;
            VistaCampaniaUI.Sólido(fondo, new Color(0,0,0,.52f), true);
            return new RelojPasoTiempo(cm.ObtenerAsentamientoManager(), padre);
        }

        internal RelojPasoTiempo(AsentamientoManager vista, RectTransform padre)
        {
            var r = V.Rect(padre, "Reloj de campaña", 0, 0, 1200, 694);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.anchoredPosition = Vector2.zero;
            titulo = vista.L(r,"",240,119,720,62,25,OroUI,false,A.Center);
            var esfera = vista.Caja(r,473,220,254,254,new Color(OroUI.r,OroUI.g,OroUI.b,.22f));
            esfera.sprite = vista.Anillo();
            dial = vista.Caja(r,473,220,254,254,OroUI);
            dial.sprite = esfera.sprite;
            dial.type = Image.Type.Filled;
            dial.fillMethod = Image.FillMethod.Radial360;
            dial.fillOrigin = (int)Image.Origin360.Top;
            dial.fillClockwise = true;
            // A medianoche el arco está vacío. El rombo sigue señalando las 00:00.
            var marca = VistaCampaniaUI.Rect(dial.rectTransform, "Hora actual");
            marca.sizeDelta = new Vector2(9,9);
            marca.localRotation = Quaternion.Euler(0,0,45);
            marcaHora = VistaCampaniaUI.Sólido(marca, Marfil);
            dia = vista.L(r,"",472,260,256,40,22,OroUI,false,A.Center);
            hora = vista.L(r,"",472,304,256,80,58,Marfil,true,A.Center);
            duracion = vista.L(r,"",472,391,256,40,23,OroUI,false,A.Center);
            estado = vista.L(r,"",160,501,880,69,31,Marfil,true,A.Center);
        }

        internal void Iniciar(CampaignManager cm, float total, string lugar, string texto, bool contar = false)
        {
            campania = cm;
            inicio = cm.ObtenerHorasTotales();
            horas = total;
            titulo.text = lugar.ToUpperInvariant();
            duracion.text = "+" + cm.FormatearDuracionHoras(total);
            accion = estado.text = texto;
            cuentaAtras = contar;
            diaAnterior = minutoAnterior = restantesAnteriores = -1;
            dial.enabled = marcaHora.enabled = !CampaignManager.EsZonaSiempreNoche();
            Actualizar();
        }

        internal void Actualizar()
        {
            if (diaAnterior != campania.numeroTurno)
            {
                diaAnterior = campania.numeroTurno;
                dia.text = BitacoraTextos.Dia + " " + diaAnterior;
            }
            float actual = campania.ObtenerHoraActual();
            int minuto = Mathf.RoundToInt(actual * 60f) % 1440;
            if (minuto != minutoAnterior)
            {
                minutoAnterior = minuto;
                hora.text = dial.enabled ? campania.FormatearHoraCampania(actual) : "—";
                dial.fillAmount = minuto / 1440f;
                marcaHora.rectTransform.anchoredPosition = RelojDeMarcha.Direccion(minuto / 60f) * 116f;
            }
            if (!cuentaAtras) return;
            float pendiente = horas - (float)(campania.ObtenerHorasTotales() - inicio);
            if (pendiente <= .0001f) pendiente = 0f;
            int restantes = Mathf.CeilToInt(pendiente);
            if (restantes == restantesAnteriores) return;
            restantesAnteriores = restantes;
            estado.text = accion + "  " + restantes + " h";
        }
    }

    Sprite anillo;
    Sprite Anillo()
    {
        if(anillo)return anillo;
        var tex=new Texture2D(512,512,TextureFormat.RGBA32,false);
        var pix=new Color32[512*512];
        for(int i=0;i<pix.Length;i++)
        {
            float x=i%512-255.5f,y=i/512-255.5f;
            float radio=Mathf.Sqrt(x*x+y*y);
            bool marca=radio>230&&radio<241&&Mathf.Cos(60*Mathf.Atan2(y,x))>.95f;
            pix[i]=new Color32(255,255,255,(byte)(marca||Mathf.Abs(radio-248)<3||Mathf.Abs(radio-219)<1?255:0));
        }
        tex.SetPixels32(pix);tex.Apply(false,true);
        texturas["dial"]=tex;
        return anillo=Sprite.Create(tex,new Rect(0,0,512,512),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }
}
