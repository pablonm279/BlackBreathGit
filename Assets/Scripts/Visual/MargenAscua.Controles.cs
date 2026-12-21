using System;
using System.Collections.Generic;
using AccionPartida = SaveSlotsPanelUI.Accion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed partial class MargenAscua
{
    string Cancelar=>T("Cancelar|Cancel|Cancelar|取消");
    bool capturando;
    GameObject origenModal;
    HotkeyAction accion;
    int tecla;
    void Idiomas()
    {
        Sub("Idioma del juego|Game language|Idioma do jogo|游戏语言");
        string[] nombres={"Español","English","Português (Brasil)","简体中文"};
        void Ver()=>Mostrar("idioma",T(Secciones[5]),T("El idioma cambia al aplicar los ajustes.|The language changes when you apply your settings.|O idioma muda ao aplicar os ajustes.|应用设置后将更改语言。"),"idioma");
        for(int i=0;i<4;i++)
        {
            int j=i;
            var r=Fila("idioma"+i,"",84,Ver,()=>Elegir("idioma",j));
            var icono=Arte(r,"Rombo",26,42,35,35,Oro);
            var texto=Texto(r,nombres[i],282,42,450,68,30,Marfil,false,Izq);
            sincronizar.Add(()=>{
                bool elegido=Valor("idioma")==j;
                icono.sprite=Pieza(elegido?"Foco":"Rombo");icono.color=texto.color=elegido?Claro:Tenue;
            });
        }
        Ver();
    }
    void Controles()
    {
        Partes("General|General|Geral|通用","Campaña|Campaign|Campanha|战役","Batalla|Battle|Batalha|战斗","Mando|Gamepad|Controle|手柄");
        var acciones=new List<HotkeyAction>();
        var contexto=parte==0?HotkeyContext.General:parte==1?HotkeyContext.Campaign:HotkeyContext.Battle;
        foreach(var a in Hotkeys.Actions)if(Hotkeys.ContextOf(a)==contexto)acciones.Add(a);
        var mando=HotkeysPanelUI.ControlesMando;
        int cantidad=parte==3?mando.Length+2:acciones.Count;
        const int porPagina=8;
        int paginas=(cantidad+porPagina-1)/porPagina;
        if(paginas>1)
        {
            var sig=Boton(contenido,"Página",1021,238,103,42,()=>{pagina=(pagina+1)%paginas;DibujarSeccion();AtajoBotonMando.Enfocar(contenido.Find("Página"));});
            Texto(sig.transform,(pagina+1)+" / "+paginas+"    ›",51,21,100,38,20,Oro);
        }
        int inicioFila=pagina*porPagina;
        for(int i=inicioFila;i<Mathf.Min(cantidad,inicioFila+porPagina);i++)
        {
            if(parte==3)
            {
                if(i<2){Opcion(i==0?"vibra":"cursor");if(i==0)Explicar("vibra");continue;}
                var glifo=mando[i-2];
                var etiqueta=HotkeysPanelUI.NombreControlMando(glifo);
                void Ver()=>Mostrar(glifo.ToString(),etiqueta,HotkeysPanelUI.DetalleControlMando(glifo),"controles");
                var r=Fila(glifo.ToString(),etiqueta,56,Ver,null,529);
                r.GetComponent<FocoMargen>().lecturaMando=true;
                var imagen=Arte(r,null,598,28,43,43,Color.white);
                imagen.sprite=GlifosMando.Obtener(glifo);imagen.preserveAspect=true;
                imagen.enabled=imagen.sprite!=null;
                if(!imagen.enabled)Texto(r,GlifosTMP.NombreBoton(GlifosMando.Familia,glifo),598,28,104,38,18,Oro);
                if(i==inicioFila)Ver();
                continue;
            }
            var a=acciones[i];
            string n=HotkeysPanelUI.NombreAccion(a);
            void Ayuda()=>Mostrar(a.ToString(),n,T("Podés asignar dos teclas por acción. Elegí una casilla y pulsá la nueva tecla.|Select a slot and press a key. Each action accepts two keys.|Escolha um espaço e pressione uma tecla. Cada ação aceita duas teclas.|每个操作可设置两个按键。选择按键栏后按新键。"),"controles");
            var fila=Fila(a.ToString(),n,56,Ayuda,null,EntradaMando.HayMando?343:393);
            if(EntradaMando.HayMando)
            {
                var sprite=GlifosMando.Obtener(EntradaMando.GlifoDeAccion(a));
                if(sprite)Arte(fila,null,383,28,34,34,Color.white).sprite=sprite;
            }
            for(int j=0;j<2;j++)
            {
                int k=j;
                var boton=Boton(fila,"Tecla "+j,470+115*j,28,102,36,()=>Capturar(a,k,n),Ayuda);
                boton.image.color=C(0x100d09,.85f);
                foreach(float yBorde in new[]{0,36})Arte(boton.transform,null,51,yBorde,102,1,C(0xb5925b,.67f));
                Texto(boton.transform,Hotkeys.KeyName(teclas[(a,k)]),51,18,96,34,23,Claro);
            }
            if(i==inicioFila)Ayuda();
        }
    }
    void Capturar(HotkeyAction a,int j,string nombre)
    {
        Dialogo(nombre,T("Pulsá una tecla para asignarla a esta acción.|Press a key to bind it to this action.|Pressione uma tecla para atribuí-la.|按下要绑定的按键。"),
            (Cancelar,null),(T("Quitar|Clear|Remover|清除"),()=>Asignar(KeyCode.None)));
        accion=a;tecla=j;capturando=true;Hotkeys.BeginCapture();
    }
    void FinCaptura(){if(capturando){Hotkeys.EndCapture();capturando=false;}}
    void Asignar(KeyCode k)
    {
        CerrarModal();
        if(k!=KeyCode.None)foreach(var a in Hotkeys.Actions)
        {
            if(!Hotkeys.ContextsOverlap(Hotkeys.ContextOf(accion),Hotkeys.ContextOf(a)))continue;
            for(int j=0;j<2;j++)if(teclas[(a,j)]==k)teclas[(a,j)]=KeyCode.None;
        }
        teclas[(accion,tecla)]=k;
        DibujarSeccion();
        AtajoBotonMando.Enfocar(contenido.Find(accion+"/Tecla "+tecla));
    }
    Transform FocoPartidas()
    {
        var panel=ui.PartidasMargen;
        if(panel && contenido)
        {
            var preferida=CampaignManager.Instance ? SaveSlots.ActiveManualSlot : 0;
            foreach(var fila in panel.FilasMargen)
                if(fila.slot==preferida && fila.botonGuardar.gameObject.activeSelf && fila.botonGuardar.interactable)
                    return contenido.Find("Slot"+fila.slot+"/bt_Guardar");
            foreach(var fila in panel.FilasMargen)
            {
                if(fila.botonCargar.interactable)return contenido.Find("Slot"+fila.slot+"/bt_Cargar");
                if(fila.botonGuardar.gameObject.activeSelf && fila.botonGuardar.interactable)
                    return contenido.Find("Slot"+fila.slot+"/bt_Guardar");
            }
        }
        return marco.Find("partidas");
    }

    void SolicitarPartida(SaveSlotsPanelUI panel,int slot,string nombre,AccionPartida accion,string verbo)
    {
        void Ejecutar()
        {
            panel.EjecutarDesdeMargen(slot,accion);
            if(accion==AccionPartida.Borrar && panel && panel.isActiveAndEnabled && !panel.FilasMargen[slot].botonBorrar.interactable)
                AtajoBotonMando.Enfocar(FocoPartidas());
        }
        void Continuar()
        {
            if(accion==AccionPartida.Cargar)Pendientes(Ejecutar);
            else Ejecutar();
        }
        if(!panel.NecesitaConfirmacion(slot,accion)){Continuar();return;}
        string aviso=accion switch {
            AccionPartida.Guardar=>T("Se reemplazará la partida guardada en esta ranura.|The save in this slot will be overwritten.|A partida neste espaço será substituída.|此栏位中的存档将被覆盖。"),
            AccionPartida.Cargar=>T("Se perderá el progreso que todavía no guardaste.|Unsaved progress will be lost.|O progresso ainda não salvo será perdido.|尚未保存的进度将丢失。"),
            _=>T("Esta partida se borrará de forma permanente.|This save will be permanently deleted.|Esta partida será excluída permanentemente.|此存档将被永久删除。")
        };
        Dialogo(verbo+" · "+nombre,aviso,(Cancelar,null),(verbo,Continuar));
    }

    void Partidas()
    {
        var panel=ui.PartidasMargen;
        if(!panel)return;
        if(!panel.gameObject.activeSelf)ui.ActivarPanelPartidas();
        Sub("Archivos de viaje|Journey records|Arquivos de viagem|旅程记录");
        foreach(var slot in panel.FilasMargen)
        {
            var id="Slot"+slot.slot;
            string nombre=slot.slot==0?T("Autoguardado|Autosave|Salvamento automático|自动存档"):T("Partida |Save |Partida |存档 ")+slot.slot;
            void Info()=>Mostrar(id,nombre,slot.detalle ?? (slot.slot==0?
                T("El juego actualiza este espacio automáticamente.|The game updates this slot automatically.|Este espaço é atualizado automaticamente.|游戏自动更新这个存档。"):
                T("Los espacios manuales permiten conservar distintos viajes.|Manual slots let you keep different journeys.|Os espaços manuais permitem manter jornadas diferentes.|手动存档可保留不同的旅程。")),"partidas");
            var r=Fila(id,"",74,Info);
            // La portada y el autoguardado sólo ofrecen cargar o borrar.
            bool guardar=slot.slot!=0 && CampaignManager.Instance!=null;
            float anchoDatos=guardar?292:349;
            var baseFila=Arte(r,null,319,37,638,73,C(0x100c09,.76f));
            baseFila.transform.SetAsFirstSibling();
            var txt=Texto(r,"",65+anchoDatos*.5f,37,anchoDatos,71,22,Marfil,false,Izq,true);
            txt.lineSpacing=-7;
            string anterior=null;
            var imagen=Caja(r,"Miniatura",30,37,59,43).gameObject.AddComponent<RawImage>();
            imagen.raycastTarget=false;
            filas.Add(dt=>{
                if(!panel||!slot.info)return;
                if(anterior!=slot.info.text)
                {
                    anterior=slot.info.text;
                    if(ayudaActual==id && !modal){ayudaActual=null;Info();}
                    txt.text=(slot.resumen ?? anterior)?.Replace("#8A8A8A","#D6C9B4").Replace("#9A9A9A","#E2D4BE");
                }
                imagen.enabled=slot.preview && slot.preview.texture;
                if(imagen.enabled){imagen.texture=slot.preview.texture;imagen.uvRect=slot.preview.uvRect;}
            });
            void Accion(Button boton,AccionPartida accion,string verbo,float x,float w)
            {
                var b=Boton(r,boton.name,x,37,w,53,()=>{
                    if(boton.interactable)SolicitarPartida(panel,slot.slot,nombre,accion,verbo);
                },Info);
                Texto(b.transform,verbo,w/2,26,w-3,48,23,accion==AccionPartida.Borrar?C(0xe4ad90):Claro,true);
                var g=Grupo(b.transform);
                void Actualizar(float dt)
                {
                    bool visible=boton.gameObject.activeSelf && (accion==AccionPartida.Guardar || slot.botonBorrar.interactable);
                    if(b.gameObject.activeSelf!=visible)b.gameObject.SetActive(visible);
                    b.interactable=boton.interactable;
                    g.alpha=b.interactable?1:.54f;
                }
                Actualizar(0);
                filas.Add(Actualizar);
            }
            if(guardar)Accion(slot.botonGuardar,AccionPartida.Guardar,T("Guardar|Save|Salvar|保存"),410,94);
            Accion(slot.botonCargar,AccionPartida.Cargar,T("Cargar|Load|Carregar|载入"),guardar?503:471,guardar?90:108);
            Accion(slot.botonBorrar,AccionPartida.Borrar,T("Borrar|Delete|Excluir|删除"),guardar?593:581,guardar?88:108);
            if(slot.slot==0)Info();
        }
        var estado=Texto(contenido,"",755,741,636,52,19,Tenue,false,TextAlignmentOptions.Center,true);
        filas.Add(dt=>{
            estado.enabled=!modal && !desplegable;
            if(!estado.enabled || !panel || !panel.EstadoMargen)return;
            if(panel.EstadoDeAyuda && EntradaMando.MostrarGlifos)
            {
                estado.text=GuiaMando();
                estado.color=Marfil;
            }
            else {estado.text=panel.EstadoMargen.text;estado.color=panel.EstadoMargen.color;}
        });
    }
    void Volver()=>Pendientes(()=>ui.cerrarOpciones());
    void Pendientes(Action seguir)
    {
        if(!Pendientes()){seguir();return;}
        Dialogo(T("Cambios pendientes|Unsaved changes|Alterações pendentes|未保存的更改"),
            T("¿Querés aplicar los cambios antes de continuar?|Apply your changes before continuing?|Aplicar as alterações antes de continuar?|继续前应用更改吗？"),
            (Cancelar,null),(T("Descartar|Discard|Descartar|放弃"),()=>{Leer();renovar=true;seguir();}),
            (T("Aplicar|Apply|Aplicar|应用"),()=>{Aplicar();seguir();}));
    }
    void ConfirmarSalida(bool salir)
    {
        string titulo=salir?T("Salir del juego|Quit game|Sair do jogo|退出游戏"):T("Menú principal|Main menu|Menu principal|主菜单");
        Dialogo(titulo,T("¿Querés continuar?|Continue?|Continuar?|是否继续？"),
            (Cancelar,null),(T("Confirmar|Confirm|Confirmar|确认"),()=>{if(salir)ui.OnSalir();else ui.VolverAlMenuPrincipal();}));
    }
    void CerrarModal()
    {
        FinCaptura();
        bool estabaAbierto=modal;
        Quitar(ref modal);
        if(contenido)Grupo(contenido).interactable=true;
        if(marco)foreach(Transform h in marco)if(h.TryGetComponent<Button>(out var b))Grupo(h).interactable=true;
        if(estabaAbierto && origenModal && origenModal.activeInHierarchy && EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(origenModal);
            AtajoBotonMando.Enfocar(origenModal.transform);
        }
        origenModal=null;
    }
    void Dialogo(string titulo,string mensaje,params (string nombre,Action confirmar)[] acciones)
    {
        CerrarModal();Quitar(ref desplegable);
        origenModal=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        Grupo(contenido).interactable=false;
        foreach(Transform h in marco)if(h.TryGetComponent<Button>(out var b))Grupo(h).interactable=false;
        modal=Caja(marco,"Confirmar",800,450,1600,900);
        Arte(modal,null,800,450,12000,8000,C(0x040302,.75f),true);
        // El fondo cubre los controles desde el primer cuadro. Sólo se anima el contenido.
        var fondo=Arte(modal,null,800,450,652,305,C(0x14110d),true).rectTransform;
        fondo.name="Fondo";
        var caja=Caja(fondo,"Mensaje",326,152.5f,652,305);
        foreach(int yBorde in new[]{0,305})Arte(caja,null,326,yBorde,652,1.5f,Oro);
        Texto(caja,titulo,326,55,579,56,32,Claro,true);
        Arte(caja,"Separador",326,100,360,26,Oro);
        Texto(caja,mensaje,326,157,545,83,24,Marfil,false,TextAlignmentOptions.Center,true);
        for(int j=0;j<acciones.Length;j++)
        {
            var a=acciones[j];
            var b=Boton(caja,"Acción "+j,326+197*(j-(acciones.Length-1)*.5f),239,179,55,()=>{CerrarModal();a.confirmar?.Invoke();},null,a.confirmar==null?"Cierre":"Pulso");
            b.image.color=C(0x493019,.65f);
            Texto(b.transform,a.nombre,89,27,171,46,21,Claro,true);
            if(j==0)
            {
                AtajoBotonMando.Volver(b);
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(b.gameObject);
                AtajoBotonMando.Enfocar(b.transform);
            }
        }
        Animar(caja,0,filas);
    }
}
