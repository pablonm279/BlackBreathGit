using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// La fuente sobrevive al panel que acaba de cerrarse. Sólo reproduce feedback de navegación.
[DefaultExecutionOrder(10000)]
public sealed class SonidoInterfaz : MonoBehaviour
{
    static SonidoInterfaz actual;
    public static bool EnCombate
    {
        get
        {
            var cm=CampaignManager.Instance;
            return (cm && cm.scAdministradorEscenas && cm.scAdministradorEscenas.escenaActual!=0) ||
                   (cm && cm.goMenuBatallas && cm.goMenuBatallas.activeInHierarchy) ||
                   (BattleManager.Instance && BattleManager.Instance.isActiveAndEnabled);
        }
    }
    readonly Dictionary<string,AudioClip> clips=new();
    AudioSource voz;
    string pendiente;
    float ultimoRoce=-1, siguiente;
    Selectable[] lista=new Selectable[128];
    int cantidad;
#if UNITY_EDITOR
    public static event Action<string,AudioClip,AudioSource,float> Emitido;
    static Action<string> sonda;
    public static string Probar(Action gesto)
    {
        string resultado="";
        sonda=id=>resultado+=id;
        try { gesto(); return resultado; }
        finally { sonda=null; }
    }
    public static AudioClip Clip(string id)=>actual && actual.clips.TryGetValue(id,out var c)?c:null;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Crear()
    {
        if(actual)return;
        actual=new GameObject("Interfaz · sonido").AddComponent<SonidoInterfaz>();
        DontDestroyOnLoad(actual.gameObject);
        actual.voz=actual.gameObject.AddComponent<AudioSource>();
        actual.voz.playOnAwake=false;
        actual.voz.ignoreListenerPause=true;
        actual.voz.spatialBlend=0;
        foreach(string id in new[]{"Roce","Pulso","Cierre","Ruta","Equipar","QuitarEquipo"})
            actual.clips[id]=Resources.Load<AudioClip>("Ascua/"+id);
    }

    // Los menús antiguos pueden pedir feedback tanto desde el foco como desde Button.onClick.
    // Resolver una sola vez al final del cuadro, con prioridad para la vuelta explícita.
    public static void Pedir(string id)
    {
#if UNITY_EDITOR
        if(sonda!=null){sonda(id);return;}
#endif
        if(!actual || !Application.isPlaying)return;
        if(Prioridad(id)>Prioridad(actual.pendiente))actual.pendiente=id;
    }
    static int Prioridad(string id)=>id switch {"Equipar" or "QuitarEquipo"=>5,"Cierre"=>4,"Pulso"=>3,"Ruta"=>2,"Roce"=>1,_=>0};

    void LateUpdate()
    {
        int n=Selectable.allSelectableCount;
        if(!EnCombate && (n!=cantidad || Time.unscaledTime>=siguiente))
        {
            cantidad=n;
            siguiente=Time.unscaledTime+.1f;
            if(lista.Length<n)lista=new Selectable[n*2];
            int total=Selectable.AllSelectablesNoAlloc(lista);
            for(int i=0;i<total;i++)
            {
                var s=lista[i];
                lista[i]=null;
                if(s && !s.TryGetComponent<RespuestaSonoraUI>(out _))RespuestaSonoraUI.Vincular(s);
            }
        }
        string id=pendiente;
        pendiente=null;
        if(id==null || (id=="Roce" && Time.unscaledTime-ultimoRoce<.075f))return;
        ultimoRoce=Time.unscaledTime;
        var clip=clips[id];
        float ganancia=id switch {"Roce"=>.36f,"Equipar"=>.53f,"QuitarEquipo"=>.46f,_=>.64f};
        AjustesAudio.AplicarVolumenSfx(voz,1f);
        if(clip)voz.PlayOneShot(clip,ganancia);
#if UNITY_EDITOR
        Emitido?.Invoke(id,clip,voz,ganancia);
#endif
    }
}

[DisallowMultipleComponent]
public sealed class RespuestaSonoraUI : MonoBehaviour,IPointerEnterHandler,ISelectHandler,IPointerUpHandler,IMoveHandler
{
    Selectable control;
    public string Accion {get;private set;}
    public static RespuestaSonoraUI Vincular(Selectable s,string accion=null)
    {
        if(!s.TryGetComponent<RespuestaSonoraUI>(out var r))
        {
            r=s.gameObject.AddComponent<RespuestaSonoraUI>();
            r.control=s;
            r.Accion=EsVuelta(s.name)?"Cierre":"Pulso";
            r.Conectar();
        }
        if(accion!=null)r.Accion=accion;
        return r;
    }

    static bool EsVuelta(string nombre)
    {
        string n=nombre.ToLowerInvariant().Replace("_","").Replace(" ","");
        return n.Contains("volver") || n.Contains("cerrar") || n.Contains("cancelar") ||
            n.Contains("regresar") || n.Contains("atrás") || n.Contains("atras") ||
            n=="btno" || n=="back" || n=="cancel" || n=="close" || n=="salir" || n=="btnsalir" ||
            n=="btvolver" || n.EndsWith("×") || n.StartsWith("acción·‹");
    }
    void Conectar()
    {
        if(control is Button b)
        {
            RetirarFeedbackAnterior(b.onClick);
            b.onClick.AddListener(Activar);
        }
        else if(control is Toggle t)t.onValueChanged.AddListener(Cambiar);
        if(TryGetComponent<EventTrigger>(out var eventos))
            foreach(var e in eventos.triggers)
                if(e.eventID==EventTriggerType.PointerEnter || e.eventID==EventTriggerType.PointerClick ||
                   e.eventID==EventTriggerType.Select || e.eventID==EventTriggerType.Submit)
                    RetirarFeedbackAnterior(e.callback);
    }
    static void RetirarFeedbackAnterior(UnityEventBase evento)
    {
        // Sustituir sólo el feedback conocido de las escenas, conservando acciones y efectos de juego.
        for(int i=0;i<evento.GetPersistentEventCount();i++)
        {
            if(evento.GetPersistentMethodName(i)!="Play" || !(evento.GetPersistentTarget(i) is AudioSource a) || !a)continue;
            if(a.name is "sfxContainerHover" or "sfxContainerClick" or "Clickpapel" or "Click1" ||
               (a.clip && (a.clip.name is "click1" or "Click_01")))
                evento.SetPersistentListenerState(i,UnityEventCallState.Off);
        }
    }
    void Cambiar(bool valor)
    {
        if(Disponible && (!((Toggle)control).group || valor))Activar();
    }
    bool Disponible=>control && control.isActiveAndEnabled && control.IsInteractable();
    public void Activar()=>SonidoInterfaz.Pedir(Accion);
    public void OnPointerEnter(PointerEventData e){if(Disponible)SonidoInterfaz.Pedir("Roce");}
    public void OnSelect(BaseEventData e){if(Disponible && !(e is PointerEventData))SonidoInterfaz.Pedir("Roce");}
    public void OnPointerUp(PointerEventData e)
    {
        if(Disponible && e.button==PointerEventData.InputButton.Left && !(control is Button || control is Toggle))Activar();
    }
    public void OnMove(AxisEventData e)
    {
        if(Disponible && (control is Slider || control is Scrollbar) && e.used)Activar();
    }
}
