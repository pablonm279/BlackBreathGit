using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Obj = UnityEngine.Object;

// Sólo el editor. No guarda escenas, partidas ni preferencias.
[InitializeOnLoad]
public static class RecorridoInterfaz
{
    const string Clave="BlackBreath.AuditoriaUI.";
    static string Lote => SessionState.GetString(Clave+"lote","");
    static string Modo => SessionState.GetString(Clave+"modo","");
    static string Dir => Path.GetFullPath("AuditoriaInterfaz/Capturas/"+Lote);
    static bool Propio => SessionState.GetBool(Clave+"propio",false);
    static IEnumerator pasos;
    static double limite, siguiente;
    static int frame;
    static bool terminado { get=>SessionState.GetBool(Clave+"fin",false); set=>SessionState.SetBool(Clave+"fin",value); }
    static string caso;
    static readonly string[] secciones={"juego","graficos","audio","controles","acceso","idioma","partidas"};
    static readonly string[] contextos={"PanelRelicario","PanelNodoRecursos",
        "PanelInformacionRegion","PanelEventosCampania","PanelClaroCampania","PanelCampamentoCamino",
        "MenuDescanso","MercaderesVentana","HerreriaVentana","InventarioVentana","MenuPersonajes",
        "MenuSequitos","BitacoraPestanas","MenuCaravana","HudAscuaCampania","AsentamientoManager",
        "SerriaInterfaz","PanelTutorial","TerminoHoverPopup","MargenAscua","MenuAscua"};

    static RecorridoInterfaz()
    {
        EditorApplication.playModeStateChanged += Cambio;
        // Una recarga en pleno ensayo pierde la corrutina y el aislamiento de los guardados.
        if (Modo=="partida" && Propio && EditorApplication.isPlaying)
            EditorApplication.delayCall+=CerrarEnsayoInterrumpido;
    }
    static bool retenerRecarga;
    static void CerrarEnsayoInterrumpido()
    {
        if (pasos==null && Modo=="partida" && Propio && EditorApplication.isPlaying)
            EditorApplication.ExitPlaymode();
    }
    static void PermitirRecarga()
    {
        if (!retenerRecarga) return;
        retenerRecarga=false;
        EditorApplication.UnlockReloadAssemblies();

    }

    public static string Iniciar(string lote,string modo)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(lote,@"^[a-zA-Z0-9_-]{1,64}$")) return "ERROR lote";
        if (Lote!="" || BuildPipeline.isBuildingPlayer || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPaused || EditorApplication.isPlayingOrWillChangePlaymode!=EditorApplication.isPlaying)
            return "ERROR editor ocupado";
        bool propio=!EditorApplication.isPlaying;
        if(!propio && SonidoInterfaz.EnCombate)return "ERROR combate fuera de alcance";
        bool medios=modo=="menu-medios" || modo=="integral-medios";
        if(medios)modo=modo.Split('-')[0];
        bool propioRequerido=modo=="menu" || modo=="integral" || modo=="aperturas" || modo=="ascua" || modo=="partida";
        if (!propioRequerido && modo!="observar" && modo!="actual" && modo!="campania") return "ERROR modo";
        if (propioRequerido && (!propio || SceneManager.GetActiveScene().name!="ES-MenuPrincipal" || SceneManager.sceneCount!=1))
            return "ERROR se requiere ES-MenuPrincipal en edición";
        if (!propioRequerido && propio) return "ERROR se requiere una sesión Play activa";
        if (modo=="campania" && SceneManager.GetActiveScene().name!="ES-Campaña") return "ERROR falta campaña";
        string ruta=Path.GetFullPath("AuditoriaInterfaz/Capturas/"+lote);
        if (Directory.Exists(ruta)) return "ERROR lote repetido";
        Directory.CreateDirectory(ruta);
        SessionState.SetString(Clave+"lote",lote);
        SessionState.SetString(Clave+"modo",modo);
        SessionState.SetBool(Clave+"propio",propio);
        SessionState.SetBool(Clave+"medios",medios);
        Estado("INICIANDO");
        File.WriteAllText(Path.Combine(ruta,"modo.txt"),modo);
        if (propio) Entrar();
        else Arrancar();
        return "INICIANDO "+lote;
    }

    static void Entrar()
    {
        if (Lote=="") return;
        if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
        { Estado("INTERRUMPIDO"); Limpiar(); return; }
        EditorApplication.isPlaying=true;
    }

    static void Cambio(PlayModeStateChange cambio)
    {
        if (Lote=="") return;
        if (cambio==PlayModeStateChange.EnteredPlayMode && Propio)
        {
            Arrancar();
            if (Modo=="partida")
            {
                EditorApplication.LockReloadAssemblies();
                retenerRecarga=true;
            }
        }
        if (cambio==PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update-=Tick;
            if (!terminado) Estado("INTERRUMPIDO");
            PermitirRecarga();
        }
        if (cambio==PlayModeStateChange.EnteredEditMode)
        {
            if (terminado) Estado("FINALIZADO");
            else Estado("INTERRUMPIDO");
            Limpiar();
        }
    }

    static void Estado(string s) => File.WriteAllText(Path.Combine(Dir,"estado.txt"),s);
    static void Limpiar()
    {
        SceneManager.sceneLoaded-=PrepararRutaAscua;
        SonidoInterfaz.Emitido-=RegistrarAudio;
        EditorApplication.update-=Tick;
        if(Modo=="partida") PreferenciasPruebaTutorial.Cerrar();
        if(Modo=="integral" || Modo=="aperturas" || Modo=="ascua" || Modo=="partida") SaveGameService.DirectorioEnsayo=null;
        SessionState.EraseString(Clave+"lote");
        SessionState.EraseString(Clave+"modo");
        SessionState.EraseBool(Clave+"propio");
        SessionState.EraseBool(Clave+"medios");
        pasos=null;
        terminado=false;
    }

    static void Arrancar()
    {
        File.WriteAllText(Path.Combine(Dir,"audio.tsv"),"frame\tvista\tefecto\tclip\testado\tvolumen\tganancia\tvozActiva\tpausaIgnorada\tmute\n");
        SonidoInterfaz.Emitido+=RegistrarAudio;
        terminado=false;
        caso="inicio";
        limite=EditorApplication.timeSinceStartup+(Modo=="partida"?3600:225);
        pasos=Modo=="partida"?PartidaTutorial.Jugar(Dir):(Modo=="integral"||Modo=="aperturas"||Modo=="ascua")?Integral():Modo=="menu"?Menu():Modo=="campania"?Campania():Observar();
        siguiente=0;
        frame=-1;
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
    }

    static void RegistrarAudio(string id,AudioClip clip,AudioSource voz,float ganancia)
    {
        if(Lote=="")return;
        File.AppendAllText(Path.Combine(Dir,"audio.tsv"),FormattableString.Invariant(
            $"{Time.frameCount}\t{caso}\t{id}\t{(clip?clip.name:"-")}\t{(clip?clip.loadState.ToString():"Ausente")}\t{voz.volume:F3}\t{ganancia:F3}\t{voz.isPlaying}\t{voz.ignoreListenerPause}\t{voz.mute}\n"));
    }

    static void Tick()
    {
        try
        {
            double ahora=EditorApplication.timeSinceStartup;
            if (ahora>=limite || File.Exists(Path.Combine(Dir,"cancelar")))
                throw new OperationCanceledException("Detenido o sin cuadros de Game View");
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || ahora<siguiente || frame==Time.frameCount) return;
            if(Modo!="partida" && SonidoInterfaz.EnCombate)throw new OperationCanceledException("Combate fuera de alcance");
            frame=Time.frameCount;
            if (pasos.MoveNext())
            {
                siguiente=ahora+Convert.ToDouble(pasos.Current);
                return;
            }
            terminado=true;
            Finalizar();
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(Dir,"error.txt"),caso+"\n"+e);
            Finalizar();
        }
    }

    static MuestraInterfazEditor mezcla;
    static AudioListener original, temporal;
    static string tomas;
    static double hasta;
    static int cuadro;
    static void ComenzarMuestras()
    {
        if(!Propio || !SessionState.GetBool(Clave+"medios",false))return;
        var oyente=Obj.FindFirstObjectByType<AudioListener>();
        if(!oyente || !oyente.isActiveAndEnabled)return;
        tomas=Directory.CreateDirectory(Path.Combine(Dir,"movimiento")).FullName;
        cuadro=0;
        // En portada la cámara también tiene AudioSource. Unity sólo enlaza el filtro
        // al primer productor del objeto. Durante el ensayo separar al oyente, sin moverlo.
        if(oyente.GetComponent<AudioSource>()){
            original=oyente;
            var hijo=new GameObject("Auditor UI · escucha de prueba");
            hijo.transform.SetParent(oyente.transform,false);
            original.enabled=false;
            temporal=hijo.AddComponent<AudioListener>();
            oyente=temporal;
        }
        mezcla=oyente.gameObject.AddComponent<MuestraInterfazEditor>();
        mezcla.Preparar();
        mezcla.StartCoroutine(GrabarCuadros());
    }
    static IEnumerator GrabarCuadros()
    {
        var fin=new WaitForEndOfFrame();
        using var registro=new StreamWriter(Path.Combine(tomas,"tiempos.tsv"));
        registro.AutoFlush=true;
        while(mezcla && cuadro<4500)
        {
            yield return fin;
            double ahora=Time.realtimeSinceStartupAsDouble;
            if(!mezcla || ahora>hasta || Screen.width*Screen.height>2500000)continue;
            int muestra=mezcla.Posicion;
            var foto=ScreenCapture.CaptureScreenshotAsTexture();
            if(!foto)continue;
            string archivo=(++cuadro)+".jpg";
            try { File.WriteAllBytes(Path.Combine(tomas,archivo),foto.EncodeToJPG(90)); }
            finally { Obj.Destroy(foto); }
            registro.WriteLine(FormattableString.Invariant($"{caso}\t{Time.frameCount}\t{ahora:F5}\t{muestra}\t{archivo}"));
        }
    }

    static void Finalizar()
    {
        SonidoInterfaz.Emitido-=RegistrarAudio;
        EditorApplication.update-=Tick;
        if(mezcla)
        {
            mezcla.StopAllCoroutines();
            try { mezcla.Guardar(Path.Combine(tomas,"mezcla.wav")); }
            catch(Exception e){Debug.LogWarning(e.Message);}
            mezcla=null;
        }
        if(temporal){temporal.enabled=false;Obj.Destroy(temporal.gameObject);}
        if(original)original.enabled=true;
        original=temporal=null;
        Estado(terminado?(Propio?"SALIENDO":"FINALIZADO"):"INTERRUMPIDO");
        if (Propio && EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        else Limpiar();
    }

    static void Caso(string nombre)
    {
        caso=nombre;
        if(mezcla)hasta=Time.realtimeSinceStartupAsDouble+.57;
        Estado("CAPTURANDO "+nombre);
    }

    static IEnumerable Capturar(string nombre,Func<bool> visible,bool animar=true)
    {
        Caso(nombre);
        string ruta=Path.Combine(Dir,nombre);
        if (animar)
        {
            yield return .06;
            ScreenCapture.CaptureScreenshot(ruta+"-entrada.png");
            yield return .18;
            ScreenCapture.CaptureScreenshot(ruta+"-transicion.png");
        }
        yield return .55;
        if (!visible())
        {
            File.WriteAllText(ruta+".pendiente","No se pudo verificar la apertura");
            yield break;
        }
        AuditorInterfaz.Capturar(ruta);
        yield return .2;
        for (int i=0;i<30 && !File.Exists(ruta+".png");i++) yield return .1;
        if (!File.Exists(ruta+".png")) throw new IOException("Sin captura de Game View");
    }

    static bool Pulsar(Transform raiz,string ruta)
    {
        var t=raiz?raiz.Find(ruta):null;
        if (!t || !t.TryGetComponent<Button>(out var b) || !b.isActiveAndEnabled || !b.IsInteractable()) return false;
        b.onClick.Invoke();
        return true;
    }

    static Button BotonActivo(string nombre) => Obj.FindObjectsByType<Button>(FindObjectsSortMode.None)
        .FirstOrDefault(b=>b.name==nombre && b.isActiveAndEnabled && b.IsInteractable());

    static IEnumerator Menu()
    {
        Estado("ESPERANDO INTRO");
        while (!Obj.FindFirstObjectByType<MenuAscua>())
        {
            var v=GameObject.Find("CinematicaInicio")?.GetComponent<UnityEngine.Video.VideoPlayer>();
            if (Propio && v && v.isPlaying && v.canSetTime && v.length>3 && v.time>0 && v.time<v.length-2) v.time=v.length-1;
            yield return .2;
        }
        yield return 1.1;
        var menu=Obj.FindFirstObjectByType<MenuController>();
        // Aislar el fondo sólo en este Play de prueba. No ejecutar ningún botón de consentimiento.
        var aviso=GameObject.Find("Canvas/FondoDisclaimer");
        if (aviso)
        {
            foreach(var t in Capturar("aviso",()=>aviso.activeInHierarchy,false)) yield return t;
            aviso.SetActive(false);
            yield return .1;
        }
        ComenzarMuestras();
        foreach (var t in Capturar("principal",()=>menu && !menu.Opciones.activeInHierarchy &&
            Obj.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="bt_Opciones"))) yield return t;
        var creditos=Obj.FindFirstObjectByType<Creditos>(FindObjectsInactive.Include);
        if (creditos)
        {
            creditos.AbrirCreditos(true);
            foreach(var t in Capturar("creditos",()=>creditos.isActiveAndEnabled)) yield return t;
            if(!Pulsar(creditos.transform,"Button"))creditos.AbrirCreditos(false);
            yield return .3;
        }
        var raiz=menu.logoEspaniol.transform.parent;
        var prueba=raiz.Find("Botonera/bt_Tutorial")?.GetComponent<RespuestaSonoraUI>();
        if(prueba)
        {
            Caso("principal-hover");
            prueba.OnPointerEnter(null);
            yield return .35;
            Caso("principal-foco");
            prueba.OnSelect(null);
            yield return .35;
        }
        // Sólo los dos botones que MenuAscua vincula a Confirmar. Nunca aceptar.
        foreach(string id in new[]{"bt_Tutorial","bt_Salir"})
        {
            if (!raiz.Find("Confirmar/bt_no") || !Pulsar(raiz,"Botonera/"+id)) continue;
            foreach(var t in Capturar("confirmar-"+id,()=>raiz.Find("Confirmar").gameObject.activeInHierarchy)) yield return t;
            if (!Pulsar(raiz,"Confirmar/bt_no")) throw new InvalidOperationException("No se pudo cancelar el diálogo");
            yield return .3;
        }
        menu.abriropciones();
        Transform marco=null;
        for (int i=0;i<50 && !marco;i++)
        {
            yield return .1;
            marco=menu.Opciones.transform.Find("Margen");
        }
        if (!marco) throw new InvalidOperationException("No se creó Margen");
        foreach (string id in secciones)
        {
            string nombre="opciones-"+id;
            if (!Pulsar(marco,id)) { File.WriteAllText(Path.Combine(Dir,nombre+".pendiente"),"Pestaña inaccesible"); continue; }
            yield return .01;
            bool Existe() => marco && marco.gameObject.activeInHierarchy && marco.Find("Sección") && marco.Find("Sección").childCount>2;
            int total=id=="graficos"?2:id=="controles"?4:1;
            for(int i=0;i<total;i++)
            {
                if(id=="controles" && i==2)continue; // Atajos de batalla fuera del recorrido.
                if (i>0 && !Pulsar(marco,"Sección/Grupo "+i)) throw new InvalidOperationException("Falta grupo "+id+i);
                string sub=nombre+(total>1?"-"+i:"");
                foreach (var t in Capturar(sub,()=>Existe() && (id!="acceso" || marco.Find("Sección/interfaz/Control/Deslizador")))) yield return t;
                if(id=="graficos" && i==0 && Pulsar(marco,"Sección/modo"))
                {
                    foreach(var t in Capturar("opciones-modos",()=>marco.Find("Selector/Cerrar"))) yield return t;
                    Pulsar(marco,"Selector/Cerrar");
                    yield return .1;
                }
                if(id=="acceso")
                {
                    if(Pulsar(marco,"Restablecer"))
                    {
                        const string cancelar="Confirmar/Fondo/Mensaje/Acción 0";
                        foreach(var t in Capturar("opciones-restablecer",()=>marco.Find(cancelar))) yield return t;
                        if(!Pulsar(marco,cancelar)) throw new InvalidOperationException("No se pudo cancelar");
                        yield return .3;
                    }
                    // Probar la geometría de ambos extremos sin aplicar ni guardar preferencias.
                    var slider=marco.Find("Sección/interfaz/Control/Deslizador")?.GetComponent<Slider>();
                    var scaler=marco.GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>();
                    if(slider && scaler)
                    {
                        float valor=slider.value;
                        Vector2 original=scaler.referenceResolution;
                        foreach(int pct in new[]{AccessibilitySettings.InterfazMin,AccessibilitySettings.InterfazPorDefecto,AccessibilitySettings.InterfazMax})
                        {
                            slider.value=pct;
                            scaler.referenceResolution=original*(valor/pct);
                            foreach(var t in Capturar("opciones-escala-"+pct,()=>slider && slider.value==pct,false)) yield return t;
                        }
                        slider.value=valor;
                        scaler.referenceResolution=original;
                        yield return .2;
                    }
                }
                if(id=="controles")
                {
                    for(int pagina=1;pagina<30;pagina++)
                    {
                        var boton=marco.Find("Sección/Página");
                        if(!boton) break;
                        string valor=boton.GetComponentInChildren<TMPro.TMP_Text>().text;
                        if(!valor.StartsWith(pagina+" / ") || valor.StartsWith(pagina+" / "+pagina+" ")) break;
                        if(!Pulsar(marco,"Sección/Página")) break;
                        foreach(var t in Capturar(sub+"-p"+(pagina+1),Existe)) yield return t;
                    }
                }
            }
        }
        menu.abriropciones();
        yield return .6;
        var previa=Obj.FindFirstObjectByType<PrePartidaManager>(FindObjectsInactive.Include);
        if (!previa) yield break;
        previa.Abrir();
        foreach (var t in Capturar("regiones",()=>previa && !menu.Opciones.activeInHierarchy &&
            Obj.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="btnNuevazona"))) yield return t;
        int inicial=previa.ZonaSeleccionada;
        for(int i=1;i<=4;i++)
        {
            previa.GirarCarruselDerecha();
            int zona=previa.ZonaSeleccionada;
            if(zona==inicial) break;
            foreach(var t in Capturar("region-"+zona,()=>previa && previa.ZonaSeleccionada==zona)) yield return t;
        }
        previa.Cerrar();
    }

    // Sólo Play propio. Las aperturas preparan estados de prueba sin aceptar decisiones.
    static IEnumerator Integral()
    {
        if (!Propio || SaveGameService.HasPendingLoad()) throw new InvalidOperationException("Hay una carga pendiente");
        Caso("preparar-campania");
        SaveGameService.DirectorioEnsayo=Directory.CreateDirectory("Temp/AuditoriaUI/"+Lote).FullName;
        UnityEngine.Random.InitState(17112026);
        if (Modo=="ascua") SceneManager.sceneLoaded+=PrepararRutaAscua;
        SceneManager.LoadScene("ES-Campaña");
        yield return 1.5;
        var cm=Obj.FindFirstObjectByType<CampaignManager>();
        if (!cm || !cm.scTutorialManager) throw new InvalidOperationException("Campaña no disponible");
        cm.scTutorialManager.tutorialActivo=false;
        ComenzarMuestras();
        yield return 3.0;
        for(int i=0;i<60;i++)
        {
            var b=BotonActivo("Continuar");
            if(b && b.GetComponentInParent<TextoInicialManager>())
            {
                foreach(var t in Capturar("descripcion-region",()=>b && b.isActiveAndEnabled)) yield return t;
                // Sólo ocultar la descripción. Continuar también puede iniciar un tutorial pendiente.
                b.GetComponentInParent<TextoInicialManager>().gameObject.SetActive(false);
            }
            else if (!cm.IntroCampaniaActivaOPendiente && !cm.scAtributosZona.DecoracionZonaEnCurso) break;
            yield return .6;
        }
        yield return 1.2;
        if(Obj.FindFirstObjectByType<TextoInicialManager>())
            throw new InvalidOperationException("La descripción de región no se cerró");
        if(Modo=="ascua")
        {
            foreach(var t in TutorialDePrueba(cm)) yield return t;
            yield break;
        }
        if(Modo=="aperturas")
        {
            foreach(var t in MedirAperturas(cm.scMenuCaravana))yield return t;
            yield break;
        }
        var sonda=BotonActivo("BotonMejoras")?.GetComponent<RespuestaSonoraUI>();
        if(sonda)
        {
            Caso("mapa-hover");
            sonda.OnPointerEnter(null);
            yield return .2;
            Caso("mapa-foco");
            sonda.OnSelect(null);
            yield return .2;
        }
        foreach(var t in RevisarRaciones(cm))yield return t;
        var paso=Campania();
        while(paso.MoveNext()) yield return paso.Current;
        yield return .5;
        var mp=cm.scMenuPersonajes;
        cm.scMenuCaravana.AbrirMenuPersonajes();
        yield return .65;
        foreach(string hoja in new[]{"Inventario","Habilidades","Actividades","Registro"})
        {
            var boton=BotonActivo("Capítulo "+hoja);
            if(!boton)continue;
            Caso(hoja.ToLowerInvariant());
            boton.onClick.Invoke();
            foreach(var t in Capturar(caso,()=>mp.scEquipo.goInventario.activeInHierarchy==(hoja=="Inventario"))) yield return t;
        }
        cm.scMenuCaravana.CerrarMenusExclusivos();
        yield return .5;
        cm.abrirOpciones();
        foreach(var t in Capturar("campania-opciones",()=>cm.MenuOpciones.activeInHierarchy)) yield return t;
        if(Pulsar(cm.MenuOpciones.transform.Find("Margen"),"partidas"))
            foreach(var t in Capturar("campania-partidas",()=>cm.MenuOpciones.activeInHierarchy)) yield return t;
        if(cm.MenuOpciones.activeInHierarchy)cm.abrirOpciones();
        yield return .5;
        var desc=Obj.FindFirstObjectByType<MenuDescanso>(FindObjectsInactive.Include);
        if(desc)
        {
            desc.gameObject.SetActive(true);
            desc.SeleccionarActividadCivil(1);
            foreach(var t in Capturar("descanso",()=>desc.isActiveAndEnabled)) yield return t;
            BotonActivo("Pedir ayuda")?.onClick.Invoke();
            foreach(var t in Capturar("misiones",()=>BotonActivo("Cerrar ayuda")!=null)) yield return t;
            BotonActivo("Cerrar ayuda")?.onClick.Invoke();
            var meta=MetaprogresionManager.Instance;
            if(meta){
                int originales=meta.MisionesSalvamento;
                try {
                    meta.MisionesSalvamento=1;
                    BotonActivo("Pedir ayuda")?.onClick.Invoke();
                    foreach(var t in Capturar("misiones-disponible",()=>BotonActivo("Alternar solicitud")!=null))yield return t;
                    foreach(var id in new[]{"misiones-solicitar","misiones-cancelar"}){
                        Caso(id);
                        BotonActivo("Alternar solicitud")?.onClick.Invoke();
                        foreach(var t in Capturar(id,()=>BotonActivo("Alternar solicitud") && meta.MisionesSalvamento==1))yield return t;
                    }
                    BotonActivo("Cerrar ayuda")?.onClick.Invoke();
                } finally { meta.MisionesSalvamento=originales; }
            }
            foreach(var t in RevisarDescanso(cm,desc))yield return t;
            desc.gameObject.SetActive(false);
        }
        yield return .4;
        var nodo=cm.scMapaManager.nodoActual;
        int tipoAnterior=nodo.tipoNodo;
        nodo.tipoNodo=14;
        cm.SendMessage("RegistrarAltar");
        cm.RealizarRitualSantuario();
        foreach(var t in Capturar("santuario",()=>cm.goUISantuario.activeInHierarchy)) yield return t;
        var volverAlCamino=cm.goUISantuario.GetComponentsInChildren<Button>()
            .FirstOrDefault(b=>b.TryGetComponent<RespuestaSonoraUI>(out var r) && r.Accion=="Cierre" && b.IsInteractable());
        if(volverAlCamino)volverAlCamino.onClick.Invoke();
        if(cm.goUISantuario.activeInHierarchy)cm.abandonarsantuario();
        nodo.tipoNodo=tipoAnterior;
        yield return .4;
        cm.AbrirPuestoComercial();
        yield return .6;
        // Sólo navegación y selección en el puesto. No ejecutar operaciones económicas.
        Button Puesto(string id) => cm.goUIComercioNodo.GetComponentsInChildren<Button>()
            .FirstOrDefault(b=>b.name==id && b.isActiveAndEnabled && b.IsInteractable());
        bool Marcado(string id,string marca) => Puesto(id)?.transform.Find(marca)?.GetComponent<Image>()?.isActiveAndEnabled==true;
        Puesto("PuestoRecursos")?.onClick.Invoke();
        yield return .25;
        foreach(var t in Capturar("comercio",()=>Marcado("PuestoRecursos","Aro"))) yield return t;
        var herreria=Puesto("PuestoHerreria");
        if(herreria)
        {
            var puntero=new PointerEventData(EventSystem.current);
            Caso("comercio-ayuda");
            ExecuteEvents.Execute(herreria.gameObject,puntero,ExecuteEvents.pointerEnterHandler);
            yield return .03;
            File.WriteAllLines(Path.Combine(Dir,"comercio-voces.txt"),Obj.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
                .Where(a=>a.name=="Interfaz · sonido" || a.transform.IsChildOf(cm.goUIComercioNodo.transform))
                .Select(a=>$"{Time.frameCount} {a.name} playing={a.isPlaying} mute={a.mute} volume={a.volume}"));
            foreach(var t in Capturar("comercio-ayuda",()=>cm.goUIComercioNodo.GetComponentsInChildren<RectTransform>().Any(r=>r.name=="Ayuda"))) yield return t;
            ExecuteEvents.Execute(herreria.gameObject,puntero,ExecuteEvents.pointerExitHandler);
            herreria.onClick.Invoke();
            foreach(var t in Capturar("herreria",()=>Marcado("PuestoMejorar","Activa"))) yield return t;
            // Sólo en la campaña temporal. Mantener una pieza larga en la segunda fila
            // y forzar un saldo insuficiente aunque cambie el stock aleatorio.
            cm.AsegurarStockHerreria();
            var stock=cm.herreriaStock;
            int segunda=stock.FindIndex(it=>it);
            if(segunda>=0) segunda=stock.FindIndex(segunda+1,it=>it);
            int larga=segunda;
            if(segunda>=0)
            {
                var candidata=stock.Where(it=>it && HerreriaServicio.PrecioCompra(it)>=68)
                    .OrderByDescending(it=>ItemTooltipFormatter.ConstruirTextoInventario(it).NombreFila.Length).FirstOrDefault();
                if(candidata) larga=stock.IndexOf(candidata);
                (stock[segunda],stock[larga])=(stock[larga],stock[segunda]);
            }
            Puesto("PuestoComprar")?.onClick.Invoke();
            foreach(var t in Capturar("herreria-compra",()=>Marcado("PuestoComprar","Activa"))) yield return t;
            int oroInicial=cm.GetOroActuales();
            if(segunda>=0 && Marcado("PuestoComprar","Activa") && Marcado("Oferta0","Elegida"))
            {
                int precio=HerreriaServicio.PrecioCompra(stock[segunda]);
                cm.CambiarOroActual(Mathf.Max(0,precio-68)-oroInicial);
                yield return .25;
                Puesto("Oferta1")?.onClick.Invoke();
                File.WriteAllText(Path.Combine(Dir,"herreria-saldo.txt"),
                    $"Precio {precio} · saldo {cm.GetOroActuales()} · faltante {precio-cm.GetOroActuales()}");
            }
            foreach(var t in Capturar("herreria-seleccion",()=>Marcado("PuestoComprar","Activa") && Marcado("Oferta1","Elegida") && !Puesto("ConfirmarTaller"))) yield return t;
            if(segunda>=0) (stock[segunda],stock[larga])=(stock[larga],stock[segunda]);
            if(cm.GetOroActuales()!=oroInicial)cm.CambiarOroActual(oroInicial-cm.GetOroActuales());
        }
        cm.goUIComercioNodo.SetActive(false);
        yield return .4;
        var villa=cm.ObtenerAsentamientoManager();
        villa.AbrirAlLlegar();
        foreach(var t in Capturar("asentamiento",()=>villa.TieneInteraccionActiva)) yield return t;
        if(villa.TieneInteraccionActiva)
        {
            for(int i=1;i<=3;i++)
            {
                var tab=BotonActivo("LugarVilla"+i);
                if(!tab)continue;
                tab.onClick.Invoke();
                foreach(var t in Capturar("asentamiento-"+i,()=>villa.TieneInteraccionActiva)) yield return t;
                if(i==1 && BotonActivo("EncargoTiendasVilla") is Button encargo){
                    Caso("asentamiento-tiendas");
                    encargo.onClick.Invoke();
                    foreach(var t in Capturar(caso,()=>BotonActivo("VolverVilla")!=null))yield return t;
                    Caso("asentamiento-tiendas-volver");
                    BotonActivo("VolverVilla")?.onClick.Invoke();
                    yield return .40;
                }
            }
            villa.SendMessage("CerrarSilencioso");
            foreach(var t in Capturar("asentamiento-regreso",()=>!villa.TieneInteraccionActiva)) yield return t;
        }
        foreach(var ev in new[]{("evento",IdsEventoCampania.RetrasoNocturno),("claro",IdsEventoCampania.Claro),("recursos",IdsEventoCampania.Recursos)})
        {
            yield return .4;
            cm.EmpezarEvento(ev.Item2);
            foreach(var t in Capturar(ev.Item1,()=>cm.UIEvetos.activeInHierarchy)) yield return t;
            // Verificar la ruta de feedback sin ejecutar la elección o reclamar recompensas.
            var control=cm.UIEvetos.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.IsInteractable());
            if(control && control.TryGetComponent<RespuestaSonoraUI>(out var respuesta))
            {
                Caso(ev.Item1+"-sonda-hover");
                respuesta.OnPointerEnter(null);
                yield return .2;
                Caso(ev.Item1+"-sonda-clic");
                respuesta.Activar();
                yield return .2;
            }
            cm.UIEvetos.SetActive(false);
        }
        VerificarPagos(cm);
    }

    static IEnumerable RevisarObras(CampaignManager cm)
    {
        string[] claves={"antorchas","alforjas","tiendas","catalejos","despensa","defensas"};
        var nombres=Obj.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(b=>b.isActiveAndEnabled && b.transform.Find("Oficio"))
            .OrderBy(b=>b.transform.parent.GetSiblingIndex()).Select(b=>b.name).ToArray();
        if(nombres.Length!=claves.Length)yield break;
        for(int i=0;i<claves.Length;i++)
        {
            string nombre=nombres[i];
            Caso("obra-"+claves[i]);
            BotonActivo(nombre)?.onClick.Invoke();
            foreach(var t in Capturar(caso,()=>BotonActivo("Nivel 2") && BotonActivo(nombre)))yield return t;
            Caso("obra-"+claves[i]+"-v");
            BotonActivo("Nivel 5")?.onClick.Invoke();
            foreach(var t in Capturar(caso,()=>EventSystem.current.currentSelectedGameObject==BotonActivo("Nivel 5")?.gameObject))yield return t;
            Caso("volver-"+claves[i]);
            var regreso=BotonActivo("Volver a nivel disponible");
            bool encontrado=regreso!=null;
            if(encontrado)regreso.onClick.Invoke();
            yield return .35;
            bool vuelve=encontrado && EventSystem.current.currentSelectedGameObject==BotonActivo("Nivel 2")?.gameObject;
            if(!vuelve)File.WriteAllText(Path.Combine(Dir,caso+".pendiente"),"Comprobar el retorno al nivel disponible");
        }
        string primera=nombres[0];
        BotonActivo(primera)?.onClick.Invoke();
        yield return .4;
        int saldo=cm.GetMaterialesActuales(), nivel=cm.mejoraCaravanaAntorchas;
        bool Cobrado()=>cm.CostoPagadoObra(0)>0 && saldo-cm.CostoPagadoObra(0)==cm.GetMaterialesActuales() && nivel==cm.mejoraCaravanaAntorchas;
        bool Devuelto()=>saldo==cm.GetMaterialesActuales() && nivel==cm.mejoraCaravanaAntorchas;
        Caso("obra-encargo");
        BotonActivo("Mejorar "+primera)?.onClick.Invoke();
        foreach(var t in Capturar(caso,()=>Cobrado() && cm.ObraEncargada(0) && BotonActivo("Cancelar encargo "+primera))) yield return t;
        Caso("obra-cancelar");
        BotonActivo("Cancelar encargo "+primera)?.onClick.Invoke();
        foreach(var t in Capturar(caso,()=>Devuelto() && !cm.ObraEncargada(0) && BotonActivo("Mejorar "+primera))) yield return t;
    }

    // Prueba aislada en el Play temporal. La instantánea no toca archivos de guardado.
    static void VerificarPagos(CampaignManager cm)
    {
        if (!Propio || cm.CostoObrasEncargadas()!=0) return;
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        void Llamar(string nombre,params object[] args)=>typeof(CampaignManager).GetMethod(nombre,flags).Invoke(cm,args);
        CampaignSaveData Copia(){
            var d=new CampaignSaveData();
            Llamar("GuardarObrasCaravana",d);
            return JsonUtility.FromJson<CampaignSaveData>(JsonUtility.ToJson(d));
        }
        var original=Copia();
        int inicial=cm.GetMaterialesActuales();
        void Saldo(int n)=>cm.CambiarMaterialesActuales(n-cm.GetMaterialesActuales());
        var pasos=new List<string>();
        void Exigir(bool ok,string caso){
            if(!ok)throw new InvalidOperationException("Pagos · "+caso);
            pasos.Add(caso+" · "+cm.GetMaterialesActuales());
        }
        try{
            Saldo(50);
            cm.AlternarObraEncargada(3);
            int pago=cm.CostoPagadoObra(3);
            Exigir(pago>0 && cm.GetMaterialesActuales()==50-pago,"Cobro Catalejos "+pago);
            cm.AlternarObraEncargada(2);
            Exigir(!cm.ObraEncargada(2) && cm.GetMaterialesActuales()==50-pago,"Rechazo sin saldo");
            var encargada=Copia();
            Saldo(0);
            Llamar("CargarObrasCaravana",encargada);
            Llamar("MigrarEncargosSinPago",encargada);
            Exigir(cm.CostoPagadoObra(3)==pago && cm.GetMaterialesActuales()==0,"Carga sin segundo cobro");
            cm.AlternarObraEncargada(3);
            Exigir(!cm.ObraEncargada(3) && cm.GetMaterialesActuales()==pago,"Reembolso exacto");
            var anterior=new CampaignSaveData{obrasCaravanaEncargadas=new List<int>{3,2}};
            Saldo(50);
            Llamar("CargarObrasCaravana",anterior);
            Llamar("MigrarEncargosSinPago",anterior);
            Exigir(cm.ObraEncargada(3) && !cm.ObraEncargada(2) && cm.GetMaterialesActuales()==50-pago,"Migración por orden");
            Saldo(0);
            Llamar("IniciarObrasEncargadas");
            cm.AlternarObraEncargada(3);
            Llamar("CargarObrasCaravana",Copia());
            Exigir(cm.ObraEnCurso(3) && !cm.ObraEncargada(3) && cm.GetMaterialesActuales()==0,"Obra en curso sin saldo y sin devolución");
            File.WriteAllLines(Path.Combine(Dir,"pagos.txt"),pasos);
        }
        finally{
            Llamar("CargarObrasCaravana",original);
            Saldo(inicial);
        }
    }

    static IEnumerable RevisarRaciones(CampaignManager cm)
    {
        foreach(var (id,nombre,ayuda) in new[]{
            (3,"suministros",cm.tooltipGOSuministros),(4,"materiales",cm.tooltipGOMateriales),
            (5,"carga",cm.tooltipGOBueyes)})
        {
            if(!ayuda)continue;
            cm.TooltipRecursoEntrar(id);
            foreach(var t in Capturar("ayuda-"+nombre,()=>ayuda.activeInHierarchy))yield return t;
            cm.TooltipRecursoSalir();
        }
        var b=BotonActivo("BajasRaciones");
        if(!b)yield break;
        int comida=cm.GetSuministrosActuales(), esperanza=cm.GetEsperanzaActual();
        bool anterior=cm.BajasRaciones;
        var puntero=new PointerEventData(EventSystem.current);
        Caso("raciones-ayuda");
        ExecuteEvents.Execute(b.gameObject,puntero,ExecuteEvents.pointerEnterHandler);
        foreach(var t in Capturar(caso,()=>b && b.IsInteractable()))yield return t;
        ExecuteEvents.Execute(b.gameObject,puntero,ExecuteEvents.pointerExitHandler);
        Caso("raciones-cambio");
        b.onClick.Invoke();
        bool SinCobro()=>comida==cm.GetSuministrosActuales() && esperanza==cm.GetEsperanzaActual();
        foreach(var t in Capturar(caso,()=>cm.BajasRaciones!=anterior && SinCobro()))yield return t;
        cm.TooltipRecursoEntrar(11);
        foreach(var t in Capturar("raciones-activas",()=>cm.BajasRaciones!=anterior && cm.tooltipGOSuministros.activeInHierarchy))yield return t;
        cm.TooltipRecursoSalir();
        Caso("raciones-regreso");
        BotonActivo("BajasRaciones")?.onClick.Invoke();
        foreach(var t in Capturar(caso,()=>cm.BajasRaciones==anterior && SinCobro()))yield return t;
        if(cm.BajasRaciones!=anterior)cm.SetBajasRaciones(anterior);
    }

    static IEnumerable RevisarDescanso(CampaignManager cm,MenuDescanso desc)
    {
        // Sólo sobre la instancia temporal en Play. No avanza el reloj ni se confirma el descanso.
        var campo=typeof(CampaignManager).GetField("horasTotales",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        double hora=cm.ObtenerHorasTotales();
        bool bajas=cm.BajasRaciones;
        var reserva=typeof(CampaignManager).GetField("SuministrosActuales",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int antes=cm.GetSuministrosActuales();
        int materiales=cm.GetMaterialesActuales();
        var flotante=cm.prefabTextoRecursos;
        int[] nuevas=Enumerable.Range(0,6).Where(i=>!cm.ObraEncargada(i)).ToArray();
        try
        {
            desc.gameObject.SetActive(false);
            // Preparar seis encargos en el mismo cuadro no es una interacción real.
            // Evitar que los avisos de esta preparación tapen el HUD en la muestra.
            cm.prefabTextoRecursos=null;
            cm.CambiarMaterialesActuales(500);
            foreach(int id in nuevas)cm.AlternarObraEncargada(id);
            if(cm.GetMaterialesActuales()+cm.CostoObrasEncargadas()!=materiales+500)
                throw new InvalidOperationException("Descuadre de materiales al encargar");
            cm.CambiarMaterialesActuales(5-cm.GetMaterialesActuales());
            cm.prefabTextoRecursos=flotante;
            campo.SetValue(cm,Math.Floor(hora/24)*24+23);
            cm.SetBajasRaciones(true);
            yield return .35;
            cm.TooltipRecursoEntrar(10);
            foreach(var t in Capturar("ayuda-antorchas",()=>cm.tooltipGOAntorcha.activeInHierarchy))yield return t;
            cm.TooltipRecursoSalir();
            desc.gameObject.SetActive(true);
            desc.SeleccionarActividadCivil(1);
            foreach(var t in Capturar("descanso-obras",()=>desc.isActiveAndEnabled && cm.CruzaAmanecer(8)))yield return t;
            Caso("descanso-materiales");
            BotonActivo("Tarea civil 2")?.onClick.Invoke();
            foreach(var t in Capturar(caso,()=>desc.isActiveAndEnabled))yield return t;
            Caso("descanso-feria");
            var feria=BotonActivo("Tarea civil 3");
            feria?.onClick.Invoke();
            foreach(var t in Capturar(caso,()=>desc.isActiveAndEnabled && feria))yield return t;
            foreach(int id in new[]{4,5}){
                Caso(id==4?"descanso-libre":"descanso-alerta");
                BotonActivo("Tarea civil "+id)?.onClick.Invoke();
                foreach(var t in Capturar(caso,()=>desc.isActiveAndEnabled))yield return t;
            }
            reserva.SetValue(cm,Math.Max(0,(int)cm.ObtenerConsumoDiarioSuministros()-20));
            cm.SendMessage("ActualizarUISuministrosDesdeEstadoActual");
            desc.SeleccionarActividadCivil(1);
            foreach(var t in Capturar("descanso-escasez",()=>desc.isActiveAndEnabled && cm.BajasRaciones))yield return t;
            foreach(var t in LocalizarPanel("descanso",()=>desc.SeleccionarActividadCivil(1),()=>desc.isActiveAndEnabled))yield return t;
            cm.SetBajasRaciones(false);
            foreach(var t in Capturar("descanso-escasez-completas",()=>desc.isActiveAndEnabled && !cm.BajasRaciones))yield return t;
        }
        finally
        {
            desc.gameObject.SetActive(false);
            cm.prefabTextoRecursos=null;
            foreach(int id in nuevas)if(cm.ObraEncargada(id))cm.AlternarObraEncargada(id);
            cm.CambiarMaterialesActuales(materiales-cm.GetMaterialesActuales());
            cm.prefabTextoRecursos=flotante;
            campo.SetValue(cm,hora);
            reserva.SetValue(cm,antes);
            cm.SendMessage("ActualizarUISuministrosDesdeEstadoActual");
            cm.SetBajasRaciones(bajas);
        }
    }

    // Paneles dinámicos dentro del Play propio. No cambiar PlayerPrefs ni emitir
    // el cambio global de idioma. Las escenas y el HUD estático conservan su traducción.
    static IEnumerable LocalizarPanel(string id,Action refrescar,Func<bool> visible)
    {
        if(!Propio || !TRADU.i)yield break;
        int original=TRADU.i.nIdioma;
        try{
            foreach(var (idioma,codigo) in new[]{(1,"es"),(2,"en"),(3,"pt"),(4,"zh")}){
                if(idioma==TRADU.IdiomaChinoSimplificado && !ChineseFontFallback.EnsureRegistered())continue;
                TRADU.i.nIdioma=idioma;
                refrescar();
                yield return .25;
                foreach(var t in Capturar(id+"-idioma-"+codigo,visible,false))yield return t;
            }
        }
        finally{
            if(TRADU.i)TRADU.i.nIdioma=original;
            refrescar();
        }
        yield return .3;
    }

    static IEnumerable RevisarManual(BitacoraPestanas libro)
    {
        var temas=new[]{("mapa",1),("civiles",2),("recursos",3),("mejoras",4),("heridas",9)};
        foreach(var (nombre,i) in temas)
        {
            var fila=Obj.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(b=>b.name=="Entrada" && b.isActiveAndEnabled && b.transform.Find("Seleccion"))
                .OrderBy(b=>b.transform.GetSiblingIndex()).ElementAtOrDefault(i);
            if(!fila)continue;
            Caso("manual-"+nombre);
            fila.onClick.Invoke();
            bool Visible()=>libro.EstaAbierta && fila.transform.Find("Seleccion").GetComponent<Image>().enabled;
            foreach(var t in Capturar(caso,Visible))yield return t;
            var lista=fila.GetComponentInParent<ScrollRect>();
            if(!lista)continue;
            var detalle=lista.transform.parent.parent.GetComponentsInChildren<ScrollRect>()
                .FirstOrDefault(s=>s!=lista && s.content);
            if(!detalle || detalle.content.rect.height<=detalle.viewport.rect.height)continue;
            detalle.StopMovement();
            detalle.verticalNormalizedPosition=0;
            foreach(var t in Capturar("manual-"+nombre+"-fin",Visible,false))yield return t;
        }
        var obras=Obj.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(b=>b.name=="Entrada" && b.isActiveAndEnabled && b.transform.Find("Seleccion"))
            .OrderBy(b=>b.transform.GetSiblingIndex()).ElementAtOrDefault(4);
        if(obras){
            obras.onClick.Invoke();
            yield return .35;
            foreach(var t in LocalizarPanel("manual",()=>libro.SendMessage("Refrescar"),()=>libro.EstaAbierta))yield return t;
        }
    }

    // Sin capturas ni escritura en disco durante cada muestra. El primer intervalo incluye abrir().
    static IEnumerable MedirAperturas(MenuCaravana m)
    {
        if(!m || m.TieneMenuAbierto)throw new InvalidOperationException("Se necesita el mapa libre");
        var fichero=Path.Combine(Dir,"aperturas.tsv");
        File.WriteAllText(fichero,"menu\tintento\tllamada_ms\tintervalos_ms\n");
        var rutas=new (string id,Action abrir,Func<bool> visible)[]{
            ("personajes",m.AbrirMenuPersonajes,m.MenuPersonajesEstaAbierto),
            ("mejoras",m.AbrirMenuMejoras,m.MenuMejorasEstaAbierto),
            ("sequitos",m.AbrirMenuSequitos,m.MenuSequitosEstaAbierto)};
        foreach(var ruta in rutas)
        for(int i=1;i<=4;i++)
        {
            Caso(ruta.id);
            yield return .5;
            var muestras=new double[24];
            double previo=Time.realtimeSinceStartupAsDouble;
            ruta.abrir();
            double llamada=(Time.realtimeSinceStartupAsDouble-previo)*1000;
            for(int j=0;j<muestras.Length;j++){
                yield return 0;
                double ahora=Time.realtimeSinceStartupAsDouble;
                muestras[j]=(ahora-previo)*1000;
                previo=ahora;
            }
            if(!ruta.visible())throw new InvalidOperationException("No abrió "+ruta.id);
            File.AppendAllText(fichero,FormattableString.Invariant($"{ruta.id}\t{i}\t{llamada:F2}\t")+
                string.Join("\t",muestras.Select(ms=>FormattableString.Invariant($"{ms:F2}")))+"\n");
            m.CerrarMenusExclusivos();
        }
    }

    static void PrepararRutaAscua(Scene escena, LoadSceneMode carga)
    {
        if (escena.name!="ES-Campaña")return;
        SceneManager.sceneLoaded-=PrepararRutaAscua;
        if (!Propio || Modo!="ascua" || string.IsNullOrEmpty(SaveGameService.DirectorioEnsayo))return;
        var cm=Obj.FindFirstObjectByType<CampaignManager>();
        if(!cm)return;
        var temporal=new SerializedObject(cm);
        temporal.FindProperty("debugForzarMapaLinealTutorialAlIniciar").boolValue=true;
        temporal.ApplyModifiedPropertiesWithoutUndo();
    }

    // Ensayo por estados, sin iniciar combates, consumir recursos ni completar el tutorial.
    static IEnumerable TutorialDePrueba(CampaignManager cm)
    {
        var director=Obj.FindFirstObjectByType<TutorialDirector>(FindObjectsInactive.Include);
        var m=cm.scMenuCaravana;
        if(!Propio || !director || !m || string.IsNullOrEmpty(SaveGameService.DirectorioEnsayo))
            throw new InvalidOperationException("Falta director o aislamiento de ensayo");
        director.gameObject.SetActive(true);
        director.enabled=true;
        yield return .25;
        int original=TRADU.i.nIdioma;
        bool Panel()=>GameObject.Find("PanelTutorial/Cuero") || GameObject.Find("PanelCombate/Cuero");
        try
        {
            TRADU.i.nIdioma=TRADU.IdiomaEspanol;
            director.StartDefaultTutorial("Intro");
            foreach(var t in Capturar("bienvenida",Panel))yield return t;
            BotonActivo("AscuaContinuar").onClick.Invoke();
            yield return .3;
            if(director.CurrentStepId!="mov1")throw new InvalidOperationException("No avanzó la bienvenida");
            foreach(var t in Capturar("marcha",Panel))yield return t;
            yield return 5.0;
            foreach(var t in Capturar("marcha-estable",Panel))yield return t;
            foreach(string id in new[]{"tut_nodo_viaje_1","tut_nodo_viaje_2","tut_nodo_viaje_3","tuto_nodoclaromist","tut_nodo_final"})
            {
                var nodo=TutorialTarget.Find(id);
                Vector3 punto=default;
                bool visible=nodo && nodo.TryGetScreenPosition(out punto);
                File.AppendAllText(Path.Combine(Dir,"referencias.txt"),$"{id} {nodo} {visible} {punto} bloqueo {cm.DebeBloquearPaneoCamaraCampania()}\n");
            }
            director.StartDefaultTutorial("Recursos1");
            foreach(var t in Capturar("recursos",Panel))yield return t;
            director.StartDefaultTutorial("abrirmejoras");
            m.AbrirMenuMejoras();
            foreach(var t in Capturar("alforjas",()=>Panel() && m.MenuMejorasEstaAbierto()))yield return t;
            var marca=TutorialTarget.Find("tut_mejorabtnalforjas");
            if(!marca || !marca.GetComponent<Button>())throw new InvalidOperationException("Falta botón de Alforjas");
            director.StartDefaultTutorial("Alforjas2");
            BotonActivo("AscuaContinuar").onClick.Invoke();
            yield return .35;
            if(m.MenuMejorasEstaAbierto() || director.CurrentStepId!="mov3")throw new InvalidOperationException("Cierre de Caravana");
            director.StartDefaultTutorial("Sequitos1");
            m.AbrirMenuSequitos();
            foreach(var t in Capturar("curanderos",()=>Panel() && m.MenuSequitosEstaAbierto()))yield return t;
            BotonActivo("AscuaContinuar").onClick.Invoke();
            foreach(var t in Capturar("mercaderes",Panel))yield return t;
            BotonActivo("AscuaContinuar").onClick.Invoke();
            yield return .2;
            BotonActivo("AscuaContinuar").onClick.Invoke();
            yield return .35;
            if(m.MenuSequitosEstaAbierto() || director.CurrentStepId!="mov5")throw new InvalidOperationException("Cierre de Séquitos");
            var desc=Obj.FindFirstObjectByType<MenuDescanso>(FindObjectsInactive.Include);
            director.StartDefaultTutorial("Descanso1");
            desc.gameObject.SetActive(true);
            desc.SeleccionarActividadCivil(1);
            foreach(var t in Capturar("tarea",()=>Panel() && desc.isActiveAndEnabled))yield return t;
            File.AppendAllText(Path.Combine(Dir,"referencias.txt"),"Confirmación "+TutorialTarget.Find("tut_tareacivil1")+"\n");
            desc.gameObject.SetActive(false);
            var pj=cm.scMenuPersonajes.listaPersonajes.FirstOrDefault(p=>p && !p.Camp_Muerto);
            if(!pj)throw new InvalidOperationException("No hay personaje para el ensayo");
            pj.NivelPuntoAtributo=1;
            director.StartDefaultTutorial("MenuPersonaje");
            m.AbrirMenuPersonajes(pj);
            foreach(var t in Capturar("atributos",()=>Panel() && m.MenuPersonajesEstaAbierto()))yield return t;
            var opciones=TutorialTarget.Find("tut_personajesatr");
            if(opciones && opciones.name=="Opciones de atributo")
            {
                foreach(Transform h in opciones.transform.parent)
                    if(h.gameObject.activeInHierarchy && h is RectTransform r && Mathf.Abs(r.rect.width-235)<1 && Mathf.Abs(r.rect.height-72)<1 && h.TryGetComponent<Button>(out var boton))
                    {
                        boton.onClick.Invoke();
                        break;
                    }
                yield return .3;
                foreach(var t in Capturar("atributo-elegido",Panel))yield return t;
            }
        }
        finally {if(TRADU.i) TRADU.i.nIdioma=original;}
    }

    static IEnumerator Campania()
    {
        var m=Obj.FindFirstObjectByType<MenuCaravana>();
        if(!m || m.TieneMenuAbierto || !CampaignManager.Instance || !CampaignManager.Instance.scTutorialManager ||
            CampaignManager.Instance.scTutorialManager.tutorialActivo)
            throw new InvalidOperationException("Se necesita el mapa libre de menús y tutorial");
        foreach(var t in Capturar("mapa",()=>m.isActiveAndEnabled,false)) yield return t;
        if(Modo=="integral"){
            var acceso=BotonActivo("Administrar milicia");
            if(acceso){
                var puntero=new PointerEventData(EventSystem.current);
                Caso("ayuda-milicia");
                ExecuteEvents.Execute(acceso.gameObject,puntero,ExecuteEvents.pointerEnterHandler);
                foreach(var t in Capturar(caso,()=>CampaignManager.Instance.tooltipGOCiviles.activeInHierarchy))yield return t;
                ExecuteEvents.Execute(acceso.gameObject,puntero,ExecuteEvents.pointerExitHandler);
                Caso("acceso-milicia");
                acceso.onClick.Invoke();
                foreach(var t in Capturar(caso,m.MenuMejorasEstaAbierto))yield return t;
                m.CerrarMenusExclusivos();
                yield return .45;
            }
        }
        var rutas=new (string id,Action abrir,Func<bool> comprobar)[]{
            ("mejoras",m.AbrirMenuMejoras,m.MenuMejorasEstaAbierto),
            ("sequitos",m.AbrirMenuSequitos,m.MenuSequitosEstaAbierto),
            ("personajes",m.AbrirMenuPersonajes,m.MenuPersonajesEstaAbierto)};
        foreach(var r in rutas)
        {
            r.abrir();
            if(Modo=="integral" && r.id=="mejoras")
            {
                yield return .5;
                if(!r.comprobar() && !m.TieneMenuAbierto) r.abrir();
            }
            foreach(var t in Capturar(r.id,r.comprobar)) yield return t;
            if(Modo=="integral" && r.id=="mejoras")
            {
                foreach(var t in RevisarObras(CampaignManager.Instance))yield return t;
                foreach(string nombre in new[]{"AbrirMilicia","Exploración"})
                {
                    var boton=BotonActivo(nombre);
                    if(!boton)continue;
                    boton.onClick.Invoke();
                    foreach(var t in Capturar(nombre=="AbrirMilicia"?"milicia":"exploracion",m.MenuMejorasEstaAbierto)) yield return t;
                }
            }
            m.CerrarMenusExclusivos();
            yield return .5;
        }
        var libro=BitacoraPestanas.Instance;
        if (!libro) yield break;
        foreach(BitacoraPestanas.Pestana p in Enum.GetValues(typeof(BitacoraPestanas.Pestana)))
        {
            libro.Mostrar(p);
            foreach(var t in Capturar("bitacora-"+p,()=>libro.EstaAbierta)) yield return t;
            if(Modo=="integral" && p==BitacoraPestanas.Pestana.Manual)
                foreach(var t in RevisarManual(libro))yield return t;
        }
        libro.Cerrar();
    }

    static IEnumerator Observar()
    {
        // Sin invocar controles. Reconoce también ventanas nuevas por los selectables activos.
        string previo="";
        int n=0;
        double fin=EditorApplication.timeSinceStartup+120;
        while (EditorApplication.timeSinceStartup<fin && n<60)
        {
            string[] activos=Obj.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(c=>c && c.isActiveAndEnabled && Array.IndexOf(contextos,c.GetType().Name)>=0)
                .Select(c=>c.GetType().Name).Distinct().OrderBy(x=>x).ToArray();
            string Firma()=>string.Join("|",Selectable.allSelectablesArray.Where(s=>s && s.IsInteractable())
                .Select(s=>(s.transform.parent?s.transform.parent.name:"")+"/"+s.name).OrderBy(x=>x));
            string controles=Firma();
            string clave=string.Join("-",activos)+"|"+controles;
            if (clave!=previo)
            {
                previo=clave;
                string id="estado-"+(++n).ToString("D2");
                File.WriteAllLines(Path.Combine(Dir,id+".componentes"),activos);
                foreach(var t in Capturar(id,()=>Firma()==controles,Modo!="actual")) yield return t;
            }
            if (Modo=="actual") yield break;
            yield return .35;
        }
    }
}
