using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Obj=UnityEngine.Object;

static class PartidaTutorial
{
    static T[] Todos<T>() where T:Component => Obj.FindObjectsByType<T>(FindObjectsSortMode.None);
    static string Pos(Casilla c)=>c ? $"{c.posX},{c.posY}" : "-";
    static string UnidadInfo(Unidad u)=>u ? u.name+"@"+Pos(u.CasillaPosicion)+"/"+u.ObtenerAPActual()+"AP/"+u.PorcentajeVidaActual()+"%" : "-";
    static string Clase(Button boton)
    {
        var pj=boton.GetComponentInParent<btnPersonaje>();
        return pj && pj.personajeRepresentado ? " PJ"+pj.personajeRepresentado.IDClase+" "+boton.transform.position.x : "";
    }
    static void ComprobarPuntero(Button btn,PointerEventData ev,string log)
    {
        var r=(RectTransform)btn.transform;
        var canvas=r.GetComponentInParent<Canvas>()?.rootCanvas;
        var cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var hits=new System.Collections.Generic.List<RaycastResult>();
        string primero="";
        foreach(var q in new[]{Vector2.zero,Vector2.left,Vector2.right,Vector2.up,Vector2.down})
        {
            ev.position=RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center+Vector2.Scale(r.rect.size,q)*.36f));
            EventSystem.current.RaycastAll(ev,hits);
            if(hits.Count==0)continue;
            if(hits[0].gameObject.GetComponentInParent<Button>()==btn)return;
            if(primero=="") primero=hits[0].gameObject.name;
        }
        File.AppendAllText(log,"Revisar puntero "+btn.name+" bajo "+primero+" "+ev.position+"\n");
    }
    public static IEnumerator Jugar(string dir)
    {
        if(SaveGameService.HasPendingLoad())throw new InvalidOperationException("Carga pendiente");
        PreferenciasPruebaTutorial.Iniciar();
        SaveGameService.DirectorioEnsayo=Directory.CreateDirectory("Temp/PartidasTutorial/"+Path.GetFileName(dir)).FullName;
        string log=Path.Combine(dir,"acciones.txt"),orden=Path.Combine(dir,"entrada.txt");
        string anterior="";
        bool inicio=false;
        yield return 3.0;
        while(true)
        {
            var d=TutorialDirector.Instance;
            var b=BattleManager.Instance;
            var t=b?b.scTutorialCombate:null;
            string paso=d&&d.IsRunning?d.CurrentStepId:"-";
            var marca=d&&d.IsRunning&&!string.IsNullOrEmpty(d.CurrentStep?.targetId)?TutorialTarget.Find(d.CurrentStep.targetId):null;
            var camp=CampaignManager.Instance;
            if (camp && d && d.IsRunning && camp.scMapaManager && camp.scMapaManager.scContenedordeNodos)
            {
                var nodos=camp.scMapaManager.scContenedordeNodos.listTodosNodos;
                var focos=FocosIncendioBosque.Focos;
                float separacion=float.PositiveInfinity;
                foreach(var n in nodos)
                {
                    if (!n || !n.gameObject.activeInHierarchy) continue;
                    if (n.nodoIncendiado) throw new InvalidOperationException("Nodo incendiado en tutorial: "+n.name);
                    foreach(var foco in focos)
                    {
                        var delta=foco.centro-n.transform.position;
                        delta.y=0;
                        separacion=Mathf.Min(separacion,delta.magnitude-FocosIncendioBosque.Alcance(foco));
                        if (foco.crecimiento>0 || separacion<4.99f || FocosIncendioBosque.Activos)
                            throw new InvalidOperationException("Foco activo o cercano en tutorial: "+n.name);
                    }
                }
                if (focos.Count>0 && !float.IsInfinity(separacion))
                    File.AppendAllText(Path.Combine(dir,"paisaje.tsv"),paso+"\t"+focos.Count+"\t"+separacion.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"\n");
            }
            var guia=camp?Obj.FindFirstObjectByType<GuiaBosque>():null;
            if(guia){
                if(camp.DebeUsarConfiguracionTutorial() || (d&&d.IsRunning) || (t&&t.tutorialCombateActivo))
                    throw new InvalidOperationException("Se activó un tutorial anterior");
                paso=guia.Contexto;
            }
            string vista=SceneManager.GetActiveScene().name+" "+paso+" "+(marca?marca.name:"-")+" "+Time.timeScale;
            var botones=Todos<Button>().Where(x=>x.isActiveAndEnabled && x.IsInteractable()).ToArray();
            var hab=Todos<BotonHabilidad>().Where(x=>x.isActiveAndEnabled && x.HabilidadRepresentada).ToArray();
            if(b && b.isActiveAndEnabled)
            {
                vista+=$" combate {(t&&t.tutorialCombateActivo?t.ObtenerPasoActual():-1)} turno {UnidadInfo(b.unidadActiva)} ocupado {b.bOcupado} seleccion {b.SeleccionandoObjetivo}";
                if(b.lUnidadesPosiblesHabilidadActiva!=null) vista+=" objetivos "+string.Join(" ",b.lUnidadesPosiblesHabilidadActiva.Select(UnidadInfo));
                vista+="\n"+string.Join(" ",hab.Select(x=>x.GetInstanceID()+":"+x.HabilidadRepresentada.GetType().Name));
                vista+="\n"+string.Join(" ",Todos<Unidad>().Where(x=>x.CasillaPosicion).Select(UnidadInfo));
                if(b.lCasillasMovimiento!=null)vista+="\nmov "+string.Join(" ",b.lCasillasMovimiento.Where(x=>x&&(!t||!t.tutorialCombateActivo||t.PermiteClickCasilla(x))).Select(Pos));
            }
            if(guia && camp.scMapaManager && camp.scMapaManager.nodoActual && !(b&&b.isActiveAndEnabled))
                vista+=" zona "+camp.scAtributosZona.ID+" "+camp.scMapaManager.nodoActual.name+" salidas "+string.Join(" ",camp.scMapaManager.nodoActual.DestinosPosibles.Where(n=>n).Select(n=>n.name+"="+n.tipoNodo));
            string lineas=string.Join("\n",botones.Select(x=>x.GetInstanceID()+" "+x.transform.parent?.name+"/"+x.name+Clase(x)+" "+x.GetComponentInChildren<TMPro.TMP_Text>()?.text.Replace("\n"," ")));
            File.WriteAllText(Path.Combine(dir,"juego.txt"),vista+"\n"+lineas);
            if(vista!=anterior){
                if(paso!="-" && paso!="")File.AppendAllText(Path.Combine(dir,"audio.tsv"),paso+" "+string.Join(",",Todos<AudioSource>().Where(x=>x.isPlaying && x.clip).Select(x=>x.clip.name))+"\n");File.AppendAllText(log,Time.frameCount+" "+vista+"\n");anterior=vista;}
            if(!inicio)
            {
                var menu=Obj.FindFirstObjectByType<MenuController>();
                if(menu && botones.Any(x=>x.name=="bt_Tutorial")){
                    inicio=true;
                    UnityEngine.Random.InitState(17112026);
                    botones.First(x=>x.name=="bt_Tutorial").onClick.Invoke();
                }
            }
            else if(File.Exists(orden))
            {
                string cmd=File.ReadAllText(orden).Trim();
                File.Delete(orden);
                File.AppendAllText(log,Time.frameCount+" > "+cmd+"\n");
                if(cmd=="salir")yield break;
                if(cmd=="serie")
                {
                    for(int i=0;i<48;i++)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"mov-"+i.ToString("D2")+".png"));
                        yield return .04;
                    }
                    continue;
                }
                try
                {
                    if(cmd.StartsWith("viajar ") && guia)
                    {
                        var n=camp.scMapaManager.nodoActual.DestinosPosibles.First(x=>x&&x.name==cmd.Substring(7));
                        var pos=Camera.main.WorldToScreenPoint(n.transform.position);
                        EntradaPuntero.PulsarEnEnsayo(pos,0,()=>n.ProcesarClickIzquierdoDesdeRaycast());
                    }
                    else if((cmd=="nodo" || cmd=="derecho") && marca)
                    {
                        bool der=cmd=="derecho";
                        var nodo=marca.GetComponentInParent<Nodo>();
                        if(marca.TryGetScreenPosition(out var punto))
                            EntradaPuntero.PulsarEnEnsayo(punto,der?1:0,()=>{
                                if(der)nodo.ProcesarClickDerechoDesdeRaycast();else nodo.ProcesarClickIzquierdoDesdeRaycast();
                            });
                    }
                    else if(cmd.StartsWith("u ")&&b.SeleccionandoObjetivo&&!b.bOcupado)
                    {
                        var objetivo=b.lUnidadesPosiblesHabilidadActiva.First(x=>x&&Pos(x.CasillaPosicion)==cmd.Substring(2));
                        var rect=objetivo.uImage.rectTransform;
                        var lienzo=rect.GetComponentInParent<Canvas>().rootCanvas;
                        var cam=lienzo.renderMode==RenderMode.ScreenSpaceOverlay ? null : (lienzo.worldCamera?lienzo.worldCamera:Camera.main);
                        var centro=RectTransformUtility.WorldToScreenPoint(cam,rect.TransformPoint(rect.rect.center));
                        File.AppendAllText(log,"Pulsación virtual "+centro+"\n");
                        EntradaPuntero.PulsarEnEnsayo(centro,0,objetivo.OnMouseDown);
                    }
                    else if(cmd=="fin" && b)b.TerminarTurnoManual();
                    else if(cmd=="es" && TRADU.i)TRADU.i.nIdioma=TRADU.IdiomaEspanol;
                    else if(cmd=="en" && TRADU.i)TRADU.i.nIdioma=TRADU.IdiomaIngles;
                    else if(cmd=="foto")ScreenCapture.CaptureScreenshot(Path.Combine(dir,"juego.png"));
                    else if(cmd.StartsWith("c ")){
                        var casilla=b.ladoB.casillasLado.First(x=>Pos(x)==cmd.Substring(2));
                        EntradaPuntero.PulsarEnEnsayo(Camera.main.WorldToScreenPoint(casilla.transform.position),0,casilla.OnMouseDown);
                    }
                    else if(cmd.StartsWith("h "))hab.First(x=>x.GetInstanceID().ToString()==cmd.Substring(2)).ActivarHabilidad(false);
                    else
                    {
                        var btn=botones.First(x=>x.GetInstanceID().ToString()==cmd||x.name==cmd);
                        var ev=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=btn.transform.position};
                        ComprobarPuntero(btn,ev,log);
                        ExecuteEvents.Execute(btn.gameObject,ev,ExecuteEvents.pointerClickHandler);
                    }
                }catch(Exception e){File.AppendAllText(log,e.Message+"\n");}
            }
            yield return .35;
        }
    }
}
