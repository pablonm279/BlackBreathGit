using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Los datos pertenecen a esta campaña. No hay una posición dentro de un guion.
[System.Serializable]
public sealed class EstadoGuiaBosque
{
    public bool carga, activa, plegada, descanso, batalla, turno, exploracion, ficha;
    public int viajes;
}

public sealed class GuiaBosque : MonoBehaviour
{
    static bool solicitada;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => solicitada=false;
    internal static void Solicitar() => solicitada=true;
    internal static void ConsumirSolicitud(CampaignManager c)
    {
        bool iniciar=solicitada;
        solicitada=false;
        if(iniciar) Restaurar(c,new EstadoGuiaBosque{activa=true});
    }
    internal static void Restaurar(CampaignManager c,EstadoGuiaBosque datos)
    {
        var previa=c.guiaBosque;
        if(previa) previa.Cerrar();
        if(datos==null || !datos.activa)return;
        var raiz=new GameObject("Primer viaje");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz,c.gameObject.scene);
        var guia=raiz.AddComponent<GuiaBosque>();
        c.guiaBosque=guia;
        guia.cm=c;
        guia.estado=datos;
        guia.vista=PanelSendero.Crear(raiz.transform,guia.Plegar,guia.Cerrar);
    }

    CampaignManager cm;
    EstadoGuiaBosque estado;
    PanelSendero vista;
    float siguiente, pausa, inicioTurno;
    bool mapaListo;
    Nodo centrado;
    Vector3 correccion;
    internal Vector3 Encuadre(Camera cam)
    {
        if(!mapaListo || !cm || !cm.scMapaManager || cm.MoviendoCaravana || cm.scMapaManager.nodoActual==null)
            return Vector3.zero;
        var actual=cm.scMapaManager.nodoActual;
        if(centrado==actual)return correccion;
        centrado=actual;correccion=Vector3.zero;
        // Un ajuste al llegar, sin perseguir el cursor ni anular el paneo del jugador.
        float min=1,max=0;
        Vector3 centro=Vector3.zero;
        int total=0;
        foreach(var n in actual.DestinosPosibles)
        {
            if(!n || !n.gameObject.activeInHierarchy || !cm.scMapaManager.NodoDentroDeVision(n))continue;
            Vector3 p=cam.WorldToViewportPoint(n.transform.position);
            if(p.z<=0)continue;
            min=Mathf.Min(min,p.x);max=Mathf.Max(max,p.x);
            centro+=n.transform.position;total++;
        }
        if(total>0 && (min<.09f || max>.91f))
        {
            centro/=total;
            Vector3 v=cam.WorldToViewportPoint(centro);
            v.x=.46f;
            correccion=centro-cam.ViewportToWorldPoint(v);
        }
        return correccion;
    }
    Unidad ultimo;
    int ronda;
    bool enBatalla;
    readonly Dictionary<string,RectTransform> controles=new();
    readonly List<Transform> destinos=new();
    internal EstadoGuiaBosque Guardar()=> estado!=null && estado.activa ? estado : null;
    public string Contexto => vista ? vista.Clave : "";
    void OnEnable()=> TutorialEvents.EventEmitted+=Registrar;
    void OnDisable()=> TutorialEvents.EventEmitted-=Registrar;
    void Plegar(){estado.plegada=!estado.plegada;siguiente=0;}
    void Cerrar()
    {
        if(estado!=null)estado.activa=false;
        if(cm && cm.guiaBosque==this)cm.guiaBosque=null;
        enabled=false;
        Destroy(gameObject);
    }
    void Registrar(TutorialEventPayload e)
    {
        if(estado==null)return;
        switch(e.eventId)
        {
            case TutorialEventNames.CampaignNodeSelected: pausa=Time.unscaledTime+.6f;break;
            case TutorialEventNames.CampaignNodeArrived: estado.viajes++;pausa=Time.unscaledTime+1;break;
            case TutorialEventNames.CampaignScoutsExplorationCompleted: estado.exploracion=true;break;
            case "ui.descanso_confirmado": estado.descanso=true;pausa=Time.unscaledTime+2;break;
            case TutorialEventNames.BattleStarted: enBatalla=true;ultimo=null;break;
            case TutorialEventNames.BattleTurnEnded:
                if(e.GetInt("manual")==1)estado.turno=true;
                break;
            case TutorialEventNames.BattleEnded:
                enBatalla=false;estado.batalla=true;pausa=Time.unscaledTime+1;break;
        }
        siguiente=0;
    }

    RectTransform Control(string nombre)
    {
        if(!controles.TryGetValue(nombre,out var r)||!r||!r.gameObject.activeInHierarchy)
        {
            r=GameObject.Find(nombre)?.transform as RectTransform;
            controles[nombre]=r;
        }
        return r;
    }
    void LateUpdate()
    {
        if(!cm){Cerrar();return;}
        if(!vista||estado==null||(Time.unscaledTime<siguiente&&!vista.RedibujarDetalle))return;
        siguiente=Time.unscaledTime+.14f;
        if(Time.unscaledTime<pausa || (Control("Continuar") && !enBatalla) || PantallaCargaCampania.EnCurso || CinematicaInicio.EnCurso ||
           cm.LoreCampaniaActivo || cm.IntroCampaniaActivaOPendiente || cm.MoviendoCaravana ||
           cm.VistaExploradoresActiva || OpcionesCargarPlayerPrefsUI.HayAbierta ||
           (TutorialTooltipManager.Instance && TutorialTooltipManager.Instance.EstaMostrandoTooltip) ||
           (cm.scAdministradorEscenas && (cm.scAdministradorEscenas.OcultarTutorialDuranteEntradaBatalla ||
             cm.scAdministradorEscenas.HandbookBatallaAbierto)))
        {vista.Ocultar();return;}
        if(!mapaListo)
        {
            if(FindFirstObjectByType<TextoInicialManager>()){vista.Ocultar();return;}
            mapaListo=true;
        }
        if(enBatalla || (cm.scAdministradorEscenas && cm.scAdministradorEscenas.escenaActual==1))
        {Combate(BattleManager.Instance);return;}
        if(cm.goMenuBatallas && cm.goMenuBatallas.activeInHierarchy && cm.scMenuBatallas)
        {
            var menu=cm.scMenuBatallas;
            if(!Control("Despliegue/Reserva 1") && !Control("Despliegue/SelloContinuar")){vista.Ocultar();return;}
            if(menu.UITerminarBatalla && menu.UITerminarBatalla.activeInHierarchy){vista.Ocultar();return;}
            bool listo=menu.ParticipantesTutorial>0;
            Mostrar(listo?"formacion":"reserva",listo ? Control("Despliegue/SelloContinuar") : null);
            return;
        }
        if(cm.DescansoVisibleParaGuia)
        {
            var boton=Control("Confirmar descanso");
            if(boton)Mostrar("tareas",boton);else vista.Ocultar();
            return;
        }
        if(cm.scMenuCaravana && cm.scMenuCaravana.MenuMejorasEstaAbierto())estado.carga=true;
        if(cm.scMenuCaravana && cm.scMenuCaravana.MenuPersonajesEstaAbierto())estado.ficha=true;
        if(cm.DebeBloquearPaneoCamaraCampania()||!cm.scMapaManager||!cm.scMapaManager.nodoActual||
           (cm.MenuOpciones && cm.MenuOpciones.activeInHierarchy))
        {vista.Ocultar();return;}
        if(cm.HayBatallaPendiente()){Mostrar("encuentro",Control("RellenoCirculoFondoBatalla"));return;}
        if((estado.batalla && (estado.descanso || estado.viajes>=4)) || estado.viajes>=7){Mostrar("cierre");return;}
        if(cm.SeLlevaDemasiadaCarga() && !estado.carga && estado.viajes<3){Mostrar("carga",Control("BotonMejoras"));return;}
        if(cm.GetFatigaActual()>=3 && !estado.descanso){Mostrar("campamento",Control("RellenoCirculoFondoDescanso"));return;}
        if(estado.batalla && !estado.ficha && cm.scMenuPersonajes)
        {
            foreach(var pj in cm.scMenuPersonajes.listaPersonajes)
                if(pj && !pj.Camp_Muerto && pj.NivelPuntoAtributo>0)
                {
                    foreach(var icono in FindObjectsByType<btnPersonaje>(FindObjectsSortMode.None))
                        if(icono.personajeRepresentado==pj){Mostrar("experiencia",icono.transform as RectTransform);return;}
                }
        }

        destinos.Clear();
        foreach(var n in cm.scMapaManager.nodoActual.DestinosPosibles)
            if(n && n.gameObject.activeInHierarchy && cm.scMapaManager.NodoDentroDeVision(n))destinos.Add(n.transform);
        string clave=estado.viajes==0?"inicio":estado.viajes==1?"tiempo":
            !estado.exploracion && destinos.Count>1?"explorar":"ruta";
        vista.Dibujar(clave,estado.plegada,null,false,destinos);
    }
    void Mostrar(string id, RectTransform foco=null,bool combate=false) =>
        vista.Dibujar(id,estado.plegada,foco,combate,null);

    void Combate(BattleManager b)
    {
        if(!b || !b.isActiveAndEnabled || b.EntradaBatallaBloqueadaPorUI || b.bOcupado ||
           !b.unidadActiva || b.unidadActiva.EsEnemigoParaJugador() || !b.UICanvasTurnoJugador ||
           !b.UICanvasTurnoJugador.activeInHierarchy)
        {vista.Ocultar();return;}
        var u=b.unidadActiva;
        if(ultimo!=u || ronda!=b.RondaNro){ultimo=u;ronda=b.RondaNro;inicioTurno=u.ObtenerAPActual();}
        if(b.PanelDescripcionHabilidadDerechoVisible || (estado.turno && b.RondaNro>2)){vista.Ocultar();return;}
        if(b.SeleccionandoObjetivo && b.HabilidadActiva)
        {
            bool hay=b.lUnidadesPosiblesHabilidadActiva!=null && b.lUnidadesPosiblesHabilidadActiva.Count>0;
            Mostrar(hay ? b.HabilidadActiva.esHostil?"blanco":"apoyo":"zona",null,true);
            return;
        }
        if(u.ObtenerAPActual()<=0){Mostrar("turno",b.UIGOPasarTurno?.transform as RectTransform,true);return;}
        if(estado.turno && u.ObtenerAPActual()<inicioTurno){vista.Ocultar();return;}
        Mostrar(u.ObtenerAPActual()<inicioTurno?"saldo":estado.turno?"posicion":"accion",
            b.scUIBotonesHab ? b.scUIBotonesHab.transform as RectTransform : null,true);
    }
}
