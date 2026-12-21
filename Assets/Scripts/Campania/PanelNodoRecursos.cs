using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static LibroUI;
using static BitacoraTextos;

internal sealed class PanelNodoRecursos : MonoBehaviour
{
    static readonly Color Cobre = new Color32(237,189,144,255);
    static readonly Color Papel = new Color32(242,230,204,255);
    static readonly Color Hielo = new Color32(164,208,221,255);
    enum Fase { Inicial, Calculando, Contando, Completo, Cerrado }
    Fase fase;
    RectTransform marco, lienzo;
    CanvasGroup grupo;
    TextMeshProUGUI titulo, relato, descanso, accion;
    BotonEventoCampania boton;
    AtajoBotonMando recoger, volver;
    Image foco;
    bool encima;
    float apertura, inicio;
    AudioSource voz;
    AudioClip pulso, cuenta, salida;
    Fila materiales, suministros;

    sealed class Fila
    {
        public TextMeshProUGUI nombre, reserva, valor, ayuda;
        public Image icono, fondo, linea;
        public Vector2 origen;
        public int total, delta, mostrado;
        public string prefijo;
        public void Preparar(string recurso, Vector2Int rango, int actual)
        {
            nombre.text=recurso;
            valor.text=rango.x==rango.y ? rango.x.ToString() : rango.x+"–"+rango.y;
            valor.color=Cobre;
            total=actual;
            prefijo=T("EN RESERVA","IN STOCK","EM RESERVA","储备");
            ActualizarReserva(actual);
            icono.rectTransform.anchoredPosition=origen;
            icono.rectTransform.localScale=Vector3.one;
            fondo.color=linea.color=Color.clear;
            ayuda.transform.parent.gameObject.SetActive(false);
            mostrado=-1;
        }
        void ActualizarReserva(int cantidad)
        {
            reserva.text=prefijo+"   <color=#a4d0dd><size=126%>"+cantidad+"</size></color>";
            ayuda.text=T("Total en la caravana","Caravan total","Total na caravana","车队总计")+"   ·   "+cantidad;
        }
        public void Animar(float segundos)
        {
            if(segundos<=0 || mostrado==-2)return;
            float t=Mathf.Clamp01(segundos/.71f);
            int n=Mathf.RoundToInt(delta*(1-Mathf.Pow(1-t,3)));
            if(mostrado!=n)
            {
                valor.text="+"+n;
                ActualizarReserva(total-delta+n);
                mostrado=n;
            }
            float salto=AccessibilitySettings.ReduceCameraSway?0:Mathf.Sin(Mathf.PI*t);
            icono.rectTransform.anchoredPosition=origen+Vector2.up*(6*salto);
            icono.rectTransform.localScale=Vector3.one*(1+.04f*salto);
            float f=Mathf.Clamp01((segundos-.71f)/.65f);
            valor.color=AccessibilitySettings.ReduceFlashes?Hielo:Color.Lerp(Hielo,Color.white,Mathf.Sin(Mathf.PI*f)*.85f);
            fondo.color=new Color(.62f,.82f,.9f,.065f*f);
            linea.color=new Color(.65f,.82f,.87f,.68f*f);
            linea.rectTransform.localScale=new Vector3(1-Mathf.Pow(1-f,3),1,1);
            if(f>=1)mostrado=-2;
        }
    }

    static AudioClip Clip(string nombre)
    {
        var datos=Resources.Load<TextAsset>("Sonidos/Recuento"+nombre);
        if(!datos)return null;
        byte[] pcm=datos.bytes;
        var muestras=new float[pcm.Length/2];
        for(int i=0;i<muestras.Length;i++)muestras[i]=BitConverter.ToInt16(pcm,i*2)/32768f;
        var clip=AudioClip.Create("Recuento "+nombre,muestras.Length,1,44100,false);
        clip.SetData(muestras,0);
        return clip;
    }

    void Sonar(AudioClip clip)
    {
        if(!Application.isPlaying || !clip || !voz)return;
        AjustesAudio.AplicarVolumenSfx(voz);
        voz.PlayOneShot(clip);
    }

    static TextMeshProUGUI Dato(Transform p,float x,float y,float w,float h,float tam,Color color,
        TextAlignmentOptions al=TextAlignmentOptions.MidlineLeft,bool multilinea=false)
    {
        var texto=Texto(p,"",x,y,w,h,tam,color,al,false,multilinea);
        TipografiaInterfaz.Asignar(texto,TipografiaInterfaz.Datos);
        return texto;
    }

    Fila CrearFila(string imagen,float y)
    {
        var f=new Fila();
        f.fondo=Imagen(marco,imagen,51,y,528,95,null,Color.clear,true);
        var r=f.fondo.transform;
        f.icono=Imagen(r,"Grabado",15,9,77,77,Arte("Recuento"+imagen),Color.white);
        f.origen=f.icono.rectTransform.anchoredPosition;
        f.nombre=Texto(r,"",110,15,254,35,25,Papel);
        f.reserva=Dato(r,110,51,254,28,14,new Color32(185,175,152,255));
        f.reserva.characterSpacing=6;
        f.valor=Texto(r,"",362,23,145,49,34,Cobre,TextAlignmentOptions.MidlineRight);
        f.linea=Imagen(r,"Filete",6,93,516,2,null,Color.clear);
        var tip=Imagen(marco,"Reservas",145,y-52,340,48,null,new Color32(152,119,84,255));
        Imagen(tip.transform,"Fondo",1,1,338,46,null,new Color32(19,25,35,255));
        f.ayuda=Dato(tip.transform,10,0,320,48,18,Papel,TextAlignmentOptions.Center);
        tip.gameObject.SetActive(false);
        var eventos=r.gameObject.AddComponent<EventTrigger>();
        void Evento(EventTriggerType tipo,bool mostrar)
        {
            var e=new EventTrigger.Entry{eventID=tipo};
            e.callback.AddListener(_=>tip.gameObject.SetActive(mostrar));
            eventos.triggers.Add(e);
        }
        Evento(EventTriggerType.PointerEnter,true);
        Evento(EventTriggerType.PointerExit,false);
        return f;
    }

    internal static PanelNodoRecursos Crear(EventosAdmin admin)
    {
        var canvas=admin.GetComponentInParent<Canvas>();
        if(!canvas || !Arte("RecuentoMarco"))return null;
        var raiz=Caja(admin.transform,"Panel de nodo de recursos",0,0,1920,1080);
        var p=raiz.gameObject.AddComponent<PanelNodoRecursos>();
        p.lienzo=(RectTransform)canvas.rootCanvas.transform;
        p.grupo=raiz.gameObject.AddComponent<CanvasGroup>();
        raiz.gameObject.AddComponent<Image>().color=new Color32(7,8,11,112);
        var r=p.marco=Caja(raiz,"El recuento",645,218,630,596);
        Imagen(r,"Marco y medallón",-80,-80,790,776,Arte("RecuentoMarco"),Color.white);
        var cabecera=Dato(r,45,49,540,25,16,Cobre,TextAlignmentOptions.Center);
        cabecera.text=T("REGISTRO DE LA CARAVANA","CARAVAN RECORD","REGISTRO DA CARAVANA","车队记录");
        cabecera.characterSpacing=12;
        p.titulo=Texto(r,"",51,74,528,54,43,Papel,TextAlignmentOptions.Center,true);
        p.titulo.fontStyle=FontStyles.SmallCaps;
        p.relato=Texto(r,"",51,132,528,74,21,new Color32(231,222,206,255),TextAlignmentOptions.Center,false,true);
        TipografiaInterfaz.Asignar(p.relato,TipografiaInterfaz.Nombre);
        p.relato.characterSpacing=1.3f;
        p.materiales=p.CrearFila("Lenos",217);
        p.suministros=p.CrearFila("Caja",312);
        p.descanso=Dato(r,136,421,425,71,19,new Color32(221,217,200,255),TextAlignmentOptions.MidlineLeft,true);
        var baseBtn=Imagen(r,"Continuar",190,505,250,52,null,Color.clear,true);
        var btn=baseBtn.transform;
        Imagen(btn,"Lacre",-12,-12,274,76,Arte("RecuentoBoton"),Color.white);
        p.foco=Imagen(btn,"Brillo",-12,-12,274,76,Arte("RecuentoFoco"),Color.clear);
        p.accion=Texto(btn,"",26,0,198,52,23,new Color32(255,235,187,255),TextAlignmentOptions.Center);
        p.boton=btn.gameObject.AddComponent<BotonEventoCampania>();
        p.boton.transition=Selectable.Transition.None;
        p.boton.targetGraphic=baseBtn;
        p.boton.FocoSello=activo=>{
            if(activo && !p.encima && p.boton.interactable)p.Sonar(p.pulso);
            p.encima=activo;
        };
        p.boton.UsaCruceta=false;
        p.recoger=AtajoBotonMando.Principal(p.boton);
        p.volver=AtajoBotonMando.Volver(p.boton);
        p.volver.Disponible=false;
        p.boton.onClick.AddListener(admin.ElegirOpcionB);
        p.voz=raiz.gameObject.AddComponent<AudioSource>();
        p.voz.playOnAwake=false;
        p.voz.ignoreListenerPause=true;
        p.pulso=Clip("Roce");
        p.cuenta=Clip("Contar");
        p.salida=Clip("Salir");
        return p;
    }

    internal void Mostrar(string nombre,string introduccion,string bono,string textoBoton,Vector2Int rangoM,Vector2Int rangoS)
    {
        fase=Fase.Inicial;
        recoger.Disponible=true;
        volver.Disponible=false;
        AtajoBotonMando.Enfocar(boton.transform);
        apertura=Time.unscaledTime;
        titulo.text=nombre;
        relato.text=introduccion.Trim();
        descanso.text=bono.Replace("<color=#a0e812>","").Replace("</color>","")
            .Replace("<b>","").Replace("</b>","").Trim().Replace("20%","<color=#a4d0dd>20%</color>");
        var cm=CampaignManager.Instance;
        materiales.Preparar(T("Materiales","Materials","Materiais","材料"),rangoM,cm.GetMaterialesActuales());
        suministros.Preparar(T("Suministros","Supplies","Suprimentos","补给"),rangoS,cm.GetSuministrosActuales());
        accion.text=textoBoton;
        accion.alpha=1;
        boton.interactable=true;
        foco.color=Color.clear;
        LateUpdate();
    }

    // Solo el primer clic entra al código que calcula el botín.
    internal bool PuedeRecolectar()
    {
        if(fase==Fase.Completo)
        {
            fase=Fase.Cerrado;
            if(Application.isPlaying && salida)
            {
                var fin=new GameObject("Salida del recuento").AddComponent<AudioSource>();
                fin.ignoreListenerPause=true;
                AjustesAudio.AplicarVolumenSfx(fin);
                fin.PlayOneShot(salida);
                Destroy(fin.gameObject,salida.length+.05f);
            }
            GetComponentInParent<EventosAdmin>().CerrarRecuento();
            return false;
        }
        if(fase!=Fase.Inicial)return false;
        fase=Fase.Calculando;
        recoger.Disponible=false;
        boton.interactable=false;
        return true;
    }

    internal void Contar(int cantidadM,int cantidadS)
    {
        var cm=CampaignManager.Instance;
        materiales.total=cm.GetMaterialesActuales();
        suministros.total=cm.GetSuministrosActuales();
        materiales.delta=cantidadM;
        suministros.delta=cantidadS;
        inicio=Time.unscaledTime;
        fase=Fase.Contando;
        accion.text=T("Contando…","Counting…","Contando…","清点中…");
        accion.alpha=.7f;
        Sonar(cuenta);
    }

    void LateUpdate()
    {
        if(!lienzo)return;
        var rt=(RectTransform)transform;
        var sc=lienzo.lossyScale;
        var padre=rt.parent.lossyScale;
        if(Mathf.Abs(padre.x)<.0001f || Mathf.Abs(padre.y)<.0001f)return;
        rt.sizeDelta=lienzo.rect.size;
        rt.position=lienzo.TransformPoint(lienzo.rect.center);
        rt.localScale=new Vector3(sc.x/padre.x,sc.y/padre.y,1);
        float k=EscalaInterfazCanvas.AjustarPanel(rt.rect, 630, 596);
        float t=EscalaInterfazCanvas.Entrada(apertura);
        grupo.alpha=t;
        marco.anchorMin=marco.anchorMax=Vector2.one*.5f;
        marco.anchoredPosition=new Vector2(0,(24+14*(1-t))*k);
        marco.localScale=Vector3.one*k;
        float dt=AccessibilitySettings.ReduceFlashes||AccessibilitySettings.ReduceCameraSway?3:Time.unscaledTime-inicio;
        if(fase==Fase.Contando || fase==Fase.Completo)
        {
            materiales.Animar(dt-.14f);
            suministros.Animar(dt-.82f);
            if(fase==Fase.Contando && dt>=1.53f)
            {
                fase=Fase.Completo;
                volver.Disponible=true;
                accion.text=T("Volver al camino","Back to the road","Voltar à estrada","返回旅途");
                accion.alpha=1;
                boton.interactable=true;
            }
        }
        float brillo=encima && boton.interactable?1:0;
        if(!AccessibilitySettings.ReduceFlashes && fase==Fase.Completo && dt<2.08f)brillo=Mathf.Max(brillo,Mathf.Sin((dt-1.53f)*Mathf.PI/.55f));
        foco.color=new Color(1,1,1,Mathf.MoveTowards(foco.color.a,brillo,Time.unscaledDeltaTime*5));
        accion.rectTransform.anchoredPosition=new Vector2(125,-26+foco.color.a*2);
    }

    void OnDestroy()
    {
        if(!Application.isPlaying)return;
        if(pulso)Destroy(pulso);
        if(cuenta)Destroy(cuenta);
        if(salida)Destroy(salida);
    }
}
