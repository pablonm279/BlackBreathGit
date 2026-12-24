using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static BitacoraTextos;
using static LibroUI;
using Object=UnityEngine.Object;

internal sealed class BrilloValorMejora : MonoBehaviour
{
    TMP_Text texto;
    void Awake()=>texto=GetComponent<TMP_Text>();
    void Update()=>texto.color=Color.Lerp(new Color32(255,209,67,255),new Color32(255,239,169,255),
        AccessibilitySettings.ReduceFlashes?.72f:.72f+.28f*Mathf.Sin(Time.unscaledTime*3));
}

public partial class MenuPersonajes
{
    internal LibroFicha libro;
    internal bool loteLibro;
    internal int revisionLibro;
    internal void RefrescarActividadLibro(Personaje p){
        if(!libro||!libro.isActiveAndEnabled||!contenedorUIPersonajes||p!=pSel){RefrescarListaVisual();return;}
        foreach(Transform t in contenedorUIPersonajes.transform)
            if(t.TryGetComponent<btnPersonaje>(out var b)&&b.personajeRepresentado==p){b.ActualizarActividadLibro();return;}
        RefrescarListaVisual();
    }
    internal void VerClase(){
        if(!clasePreview)return;
        abrirClasePreview();
        if(!clasePreview.TryGetComponent<Canvas>(out var c))c=clasePreview.AddComponent<Canvas>();
        c.overrideSorting=true;c.sortingOrder=16;
        if(!clasePreview.TryGetComponent<GraphicRaycaster>(out _))clasePreview.AddComponent<GraphicRaycaster>();
    }
    internal Sprite Lamina => RetratoGrande?RetratoGrande.sprite:null;
    internal string Oficio => txtClase.text;
    internal string Salud => txtHP.text;
    internal float Vida => imCorazon.fillAmount;
    internal float Exp => imMedalla.fillAmount;
    internal GameObject EstadosLibro => EstadosContainer;
    internal Transform Nuevas => ListaElegirHabilidad;
    internal string AvisoSalida(){ActualizarTextoEchar();return txtEchar.text;}
    internal TextMeshProUGUI[] DatosLibro => new[]{txtFuerza,txtAgi,txtPoder,txtIniciativa,txtApMax,txtValMax,
        txtArmadura,txtDefensa,txtTSFortaleza,txtTSReflejo,txtTSMental,txtResFuego,txtResRayo,txtResHielo,txtResArcano,txtResAcido,txtResNecro,txtResDivino,
        txtDiasViajado,txtEnemigosEliminados,txtDanioHecho,txtDanioRecibido,txtVecesDerribado};
    internal bool UsaLibro => !LibroUI.TutorialClasico && pSel && scEquipo && scEquipo.goInventario;
    internal void MostrarLibro(bool breve){
        if(!UsaLibro){if(libro)libro.Cerrar();return;}
        if(!libro)libro=LibroUI.Caja(transform,"Gran libro · Personajes",0,0,1920,1080).gameObject.AddComponent<LibroFicha>();
        libro.Abrir(this,breve);
        if (!breve && TutorialDirector.Instance && TutorialDirector.Instance.CurrentStepId=="MenuPersonaje")
            libro.MostrarMejoras(pSel);
    }
}
internal sealed partial class LibroFicha : LibroAbierto
{
    enum Hoja {Ficha,Inventario,Habilidades,Actividades,Mejoras,Registro,Defensas,Estados,Rasgos,Salida}
    internal static List<string> Guardar(Personaje p) => DiarioPersonal.Guardar(p);
    internal static void Leer(Personaje p,List<string> notas){
        DiarioPersonal.Leer(p, notas);
    }
    readonly List<CanvasGroup> velos=new();
    Hoja actual,ultimaHoja;
    MenuPersonajes menu;
    Personaje pj, abrirMejoras;
    Equipo eq=>menu.scEquipo;
    int revision=-1,esperar;
    BotonHabilidad seleccionRama;
    bool montado,activo;
    RectTransform mov,actividad,mejoras,firma,nav,elenco,soporte;
    Transform padreOriginal;
    TextMeshProUGUI[] datos;
    string Nivel=>T("Nivel","Level","Nível","等级");
    string[] Nombres=>new[]{T("Ficha","Sheet","Ficha","角色"),T("Inventario","Inventory","Inventário","背包"),
        T("Habilidades","Skills","Habilidades","技能"),T("Actividades","Activities","Atividades","活动"),T("Subir de nivel","Level up","Subir de nível","升级"),
        T("Diario","Journal","Diário","日记"),T("Salvaciones y resistencias","Saves and resistances","Salvaguardas e resistências","豁免与抗性"),
        T("Estados","Conditions","Estados","状态"),T("Rasgos","Traits","Traços","特质"),T("Despedir","Dismiss","Dispensar","遣散")};
    internal bool FichaCompletaAbierta => activo && !breve && isActiveAndEnabled;
    int Puntos=>pj.NivelPuntoAtributo+pj.NivelPuntoTS+pj.NivelPuntoHabilidad+pj.NivelNuevaHabilidadBase;
    internal void Abrir(MenuPersonajes m,bool previa=false){
        bool expandir=breve && !previa && activo && pj==m.pSel;
        breve=previa;abrirMejoras=null;
        if(expandir)Sonar("papel");
        menu=m;menu.cerrarClasePreview();
        if(!montado){
            Montar(T("Personajes","Characters","Personagens","角色"),()=>CampaignManager.Instance.scMenuCaravana.AbrirMenuPersonajesDesdeHotkey(),"Folio");
            nav=Caja(cabecera,"Capítulos",357,9,1207,55);
            elenco=Caja(tabla,"Compañía",-42,160,115,780);
            soporte=Caja(tabla,"Cofre",1022,205,738,707);
            padreOriginal=eq.goInventario.transform.parent;
            datos=menu.DatosLibro;montado=true;
        }
        activo=true;gameObject.SetActive(true);transform.SetAsLastSibling();Reanudar(expandir);
        elenco.gameObject.SetActive(!breve);
        if(velos.Count==0){
            foreach(string n in new[]{"V2-PersonajesInfo","Hotkey","Señalador","InfoPersonaje"}){
                Transform t=menu.transform.Find(n);if(!t)continue;
                if(!t.TryGetComponent<CanvasGroup>(out var g))g=t.gameObject.AddComponent<CanvasGroup>();
                velos.Add(g);g.alpha=0;g.blocksRaycasts=g.interactable=false;
            }
        }
        if(!breve)eq.CerrarInventario();
        if(!breve && eq.goInventario.transform.parent!=soporte)eq.goInventario.transform.SetParent(soporte,false);
        actual=Hoja.Ficha;revision=-1;esperar=Time.frameCount+1;
        pj=menu.pSel;
        if(!expandir){Vaciar(izq);Vaciar(der);}
        Bloquear(false);Limpiar();
    }
    internal bool Acomodar(RectTransform r){
        if(!activo || !soporte || r.parent!=soporte)return false;
        r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.anchoredPosition=Vector2.zero;r.localScale=Vector3.one;r.sizeDelta=soporte.sizeDelta;
        return true;
    }
    internal bool Volver(){
        if(!activo || actual==Hoja.Ficha)return false;
        var anterior=actual;
        Ir(Hoja.Ficha);
        var origen=nav.Find("Capítulo "+anterior);
        AtajoBotonMando.Enfocar(origen ? origen : nav.Find("Capítulo "+Hoja.Ficha));
        return true;
    }
    void OnDisable(){activo=false;}
    internal void Cerrar(){Restaurar();gameObject.SetActive(false);}
    void Restaurar(){
        activo=false;
        if(menu && eq && eq.goInventario && padreOriginal && eq.goInventario.transform.parent==soporte){
            eq.CerrarInventario();eq.goInventario.transform.SetParent(padreOriginal,false);
            eq.goInventario.transform.localScale=Vector3.one;
        }
        foreach(var g in velos)if(g){g.alpha=1;g.interactable=g.blocksRaycasts=true;}
        velos.Clear();
    }
    protected override void LateUpdate(){
        if(!activo||!menu||!menu.pSel)return;
        // Los botones de la ficha anterior siguen vivos hasta el final del cuadro.
        if(Time.frameCount<esperar)return;
        base.LateUpdate();
        if(pj!=menu.pSel){
            pj=menu.pSel;Limpiar();eq.CerrarInventario();
            if(actual==Hoja.Mejoras||actual==Hoja.Salida)actual=Hoja.Ficha;
            if(actual==Hoja.Inventario)eq.MostrarInventario(5);
            Bloquear(actual==Hoja.Actividades);revision=-1;
        }
        if(abrirMejoras){
            if(pj==abrirMejoras && AvisoMarcha.Pendiente(pj)){
                eq.CerrarInventario();actual=Hoja.Mejoras;Bloquear(true);revision=-1;
            }
            abrirMejoras=null;
        }
        if(revision!=menu.revisionLibro){
            revision=menu.revisionLibro;Identidad();Contenido();
            if(!breve){Indice();Lista();}
        }
        if(actual==Hoja.Inventario&&!eq.goInventario.activeSelf)Ir(Hoja.Ficha);
    }
    internal void NuevasListas(){if(actual==Hoja.Mejoras){revision=-1;esperar=Time.frameCount+1;}}
    void Limpiar(){pasosNivel.Clear();seleccionRama=null;FocoEspecializacion=0;}
    void Ir(Hoja h,int tipo=5){
        if(!pj)return;
        if(h==Hoja.Mejoras&&Puntos<=0)return;
        bool cambiaEquipo=(actual==Hoja.Inventario)!=(h==Hoja.Inventario);
        if(actual!=h){Pagina((int)h<(int)actual);Limpiar();}
        if(h!=Hoja.Inventario && eq.goInventario.activeSelf)eq.CerrarInventario();
        actual=h;
        if(h==Hoja.Inventario)eq.MostrarInventario(tipo);
        Bloquear(h==Hoja.Mejoras||h==Hoja.Actividades||h==Hoja.Salida);
        if(cambiaEquipo)Identidad();
        Indice();Contenido();PuntosUI();
    }
    (Hoja hoja,bool mejora,int idioma)? indiceActual;
    void Indice(){
        var estado=(actual,Puntos>0,Idioma);
        if(indiceActual==estado)return;
        indiceActual=estado;
        Vaciar(nav);
        var nombres=Nombres;
        Hoja capitulo = actual switch {
            Hoja.Salida => Hoja.Registro,
            Hoja.Defensas or Hoja.Estados or Hoja.Rasgos => Hoja.Ficha,
            _ => actual
        };
        int col=0, elegida=0;
        for(int i=0;i<6;i++){
            if(i==4 && Puntos==0)continue;
            Hoja h=(Hoja)i;
            if(capitulo==h)elegida=col;
            var b=Boton(nav,nombres[i],(col++)*197,0,190,54,()=>Ir(h),sel:capitulo==h);
            b.name="Capítulo "+h;
            if(i==4)AvisoMarcha.Crear(b,true,21).Anclar(1,1,-7,-6);
        }
        VincularVecinos(nav,elegida,GlifoMando.HombroIzq,GlifoMando.HombroDer,Vector2.zero,Vector2.right);
    }

    static void VincularVecinos(RectTransform grupo,int elegido,GlifoMando anterior,GlifoMando siguiente,
        Vector2 esquinaAnterior,Vector2 esquinaSiguiente)
    {
        int total=grupo.childCount;
        if(total<2 || elegido<0)return;
        var previo=grupo.GetChild((elegido+total-1)%total);
        var proximo=grupo.GetChild((elegido+1)%total);
        AtajoBotonMando.VincularDirecto(previo.gameObject,anterior,esquinaAnterior,previo.GetComponent<Button>().onClick.Invoke);
        AtajoBotonMando.VincularDirecto(proximo.gameObject,siguiente,esquinaSiguiente,proximo.GetComponent<Button>().onClick.Invoke);
    }

    internal void MostrarMejoras(Personaje p){
        if(!AvisoMarcha.Pendiente(p)||breve)return;
        if(p==pj && p==menu.pSel && revision>=0){Ir(Hoja.Mejoras);return;}
        // Esperar a que el menú termine de preparar las habilidades del personaje.
        if(p!=menu.pSel)menu.SeleccionarPersonaje(p,null);
        abrirMejoras=p;esperar=Time.frameCount+1;
    }
    (Personaje personaje,Sprite retrato,string nombre,bool elegido,bool aviso)[] retratos;
    void Lista(){
        var lista=menu.listaPersonajes.Where(p=>p&&!p.Camp_Muerto).ToArray();
        var estado=lista.Select(p=>(p,p.spRetrato?p.spRetrato:(p==pj?menu.Lamina:null),p.sNombre,p==pj,AvisoMarcha.Pendiente(p))).ToArray();
        if(retratos!=null && retratos.SequenceEqual(estado))return;
        retratos=estado;
        Vaciar(elenco);
        float paso=Mathf.Min(130,780f/Mathf.Max(1,lista.Length));
        for(int i=0;i<lista.Length;i++){
            var p=lista[i];
            bool elegida=p==pj;
            float ancho=elegida?112:99;
            var b=Boton(elenco,"",112-ancho,i*paso,ancho,paso-8,()=>{
                if(!p||p==pj)return;
                Pagina(menu.listaPersonajes.IndexOf(p)<menu.listaPersonajes.IndexOf(pj));
                menu.SeleccionarPersonaje(p,null);esperar=Time.frameCount+1;
            },null,p==pj);
            FichaPersonajeCampania.AñadirHover(b.gameObject,p);
            var tapa=Papel(b,"Consejo",0,0,ancho,paso-8);
            tapa.color=elegida?new Color(1,.65f,.49f):new Color(.64f,.59f,.54f);
            var retrato=p.spRetrato?p.spRetrato:(elegida?menu.Lamina:null);
            if(!retrato)Texto(b,p.sNombre,6,4,ancho-12,paso-18,19,Suave,TextAlignmentOptions.Center);
            var r=Imagen(b,"Retrato",6,4,ancho-12,paso-18,retrato,!retrato?Color.clear:elegida?Color.white:new Color(.53f,.48f,.43f));
            r.preserveAspect=true;
            EspejoRetratoUI.Aplicar(r);
            if(elegida)Imagen(b,"Selección",0,6,3,paso-20,null,Oro);
            if(AvisoMarcha.Pendiente(p))AvisoMarcha.Acceso(b,1,1,-11,-12,22,()=>MostrarMejoras(p));
        }
        var izquierda=new Vector2(0,.5f);
        VincularVecinos(elenco,Array.IndexOf(lista,pj),GlifoMando.GatilloIzq,GlifoMando.GatilloDer,
            lista.Length==2?Vector2.up:izquierda,lista.Length==2?Vector2.zero:izquierda);
    }
    float yTituloRasgos;
    void Identidad(){
        Vaciar(izq);Folio(izq,actual==Hoja.Inventario?T("Equipo personal","Personal gear","Equipamento pessoal","个人装备"):T("Ficha de personaje","Character sheet","Ficha de personagem","角色档案"),menu.listaPersonajes.IndexOf(pj)+1);
        if(actual==Hoja.Inventario){EquipoPersonal();return;}
        Papel(izq,"Astrolabio",65,99,289,289);
        var foto=Imagen(izq,"Retrato",75,96,275,287,menu.Lamina?menu.Lamina:pj.spRetrato,Color.white);foto.preserveAspect=true;
        EspejoRetratoUI.Aplicar(foto);
        Papel(izq,"Fundido",59,324,309,77);
        Cicatrices(izq,76,387,280);
        Texto(izq,pj.sNombre,378,108,415,76,52,Marfil,TextAlignmentOptions.MidlineLeft,true).fontStyle=FontStyles.SmallCaps;
        Boton(izq,menu.Oficio+"   ·   "+Nivel+" "+pj.fNivelActual,378,184,409,39,menu.VerClase,T("Ver clase","Class overview","Ver classe","查看职业"));
        Barra(231,T("Salud","Health","Saúde","生命"),menu.Salud,menu.Vida,Rojo);
        Barra(280,T("Experiencia","Experience","Experiência","经验"),Mathf.FloorToInt(pj.fExperienciaActual)+" / "+pj.ObtenerExperienciaNecesariaParaProximoNivel(),menu.Exp,Oro);
        var rasgos=pj.EnumerarRasgosActivos().ToList();
        yTituloRasgos=435-22*Mathf.Clamp(rasgos.Count-2,0,3);
        mejoras=Caja(izq,"Pendientes",0,0,862,425);PuntosUI();
        Titulo(izq,Nombres[7],59,435,345);Titulo(izq,Nombres[8],446,yTituloRasgos,350);
        Condiciones(false);Rasgos(false,rasgos);
        actividad=Caja(izq,"Actividad",59,581,347,142);mov=Caja(izq,"Posición",443,581,350,142);
        ActividadUI();PosicionUI();
        firma=Caja(izq,"Notas",60,734,739,70);Raya(firma,0,0,739);
        var notas=DiarioPersonal.Notas(pj);
        var pluma=Resources.Load<Sprite>("Ascua/Margen/pluma");
        if(pluma)Imagen(firma,"Pluma",0,14,39,39,pluma,Oro);
        var nota=notas.Count>0?notas[0].Split('\n')[0]:T("Tiempo en ruta","Time on the road","Tempo de viagem","旅途时间")+"   ·   "+datos[18]?.text;
        var t=Texto(firma,nota,56,5,580,60,21,Suave);t.fontStyle=FontStyles.Italic;
        Boton(firma,Nombres[5],603,10,135,47,()=>Ir(Hoja.Registro));
    }
    void Barra(float y,string nombre,string cant,float fraccion,Color color){
        Texto(izq,nombre,380,y,196,32,20);
        Texto(izq,cant,580,y,208,32,20,Marfil,TextAlignmentOptions.MidlineRight);
        Imagen(izq,"Base",381,y+34,406,6,null,Tinta);Imagen(izq,nombre,381,y+34,406*Mathf.Clamp01(fraccion),6,null,color);
    }
    void PuntosUI(){
        if(actual==Hoja.Inventario||!mejoras)return;
        Vaciar(mejoras);
        if(Puntos>0){
            AvisoMarcha.Acceso(mejoras,0,1,311,-147,43,()=>Ir(Hoja.Mejoras));
            var s=actual==Hoja.Mejoras?T("Eligiendo mejoras","Choosing upgrades","Escolhendo melhorias","选择升级"):
                Nombres[4];
            // La barra de experiencia termina en 320. Reservar aire antes de Rasgos.
            float fin=Mathf.Min(404,yTituloRasgos-8);
            float y=Mathf.Max(327,fin-59);
            if(actual==Hoja.Mejoras)
                Texto(mejoras,s+"  ·  "+Puntos,391,y,384,fin-y,23,Oro,TextAlignmentOptions.Center);
            else Boton(mejoras,s+"  ·  "+Puntos,400,y,359,fin-y,()=>Ir(Hoja.Mejoras),Nombres[4],false,"Mejorar");
        }
    }
    void PosicionUI(){
        Vaciar(mov);Titulo(mov,T("Posición","Position","Posição","位置"),0,0,350);
        var nombres=new[]{T("Frente","Front","Frente","前排"),T("Centro","Middle","Centro","中排"),T("Fondo","Back","Fundo","后排")};
        for(int i=0;i<3;i++){
            // El despliegue usa columnas 1 (fondo), 2 (centro) y 3 (frente).
            int n=3-i;
            int x=(2-i)*117;
            var puesto=Boton(mov,nombres[i],x,69,110,38,()=>{menu.SelPos(n);PosicionUI();});
            puesto.GetComponent<Image>().color=Color.clear;
            puesto.GetComponent<LibroToque>().baseColor=Color.clear;
            var marca=Imagen(puesto,"Puesto",51,-11,8,8,null,pj.iPuestoDeseado==n?Activo:Suave*.6f);
            marca.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
    }
    static string NombreAct(Actividad a){
        if(!a)return "—";
        return LibroUI.Limpiar(a.ObtenerDescripcion()).Replace("\\n","\n").Split(':','\n','：')[0].Trim();
    }
    void ActividadUI(){
        Vaciar(actividad);
        var a=menu.scActividades.ObtenerActividadActual(pj);
        Titulo(actividad,Nombres[3],0,0,345);
        var r=Boton(actividad,"",0,51,345,74,()=>Ir(Hoja.Actividades),a?a.ObtenerDescripcion(pj):Nombres[3]);
        TutorialTarget.Vincular(r,"tut_actividades");
        r.GetComponent<LibroToque>().deActividad=true;
        var icono=menu.scActividades.ObtenerSpriteActividad(pj.ActividadSeleccionada);
        if(icono)Imagen(r,"Actividad",6,6,59,59,icono,Color.white);
        Texto(r,NombreAct(a),79,4,252,34);
        Texto(r,(pj.ActividadFijada?T("Fijada","Pinned","Fixada","已固定")+"   ·   ":"")+CampaignManager.Instance.FormatearDuracionHoras(pj.ObtenerHorasActividad(pj.ActividadSeleccionada))+" / 24 h",79,36,244,28,18,Oro);
        var horas=Mathf.Clamp01(pj.ObtenerHorasActividad(pj.ActividadSeleccionada)/24f);
        Imagen(r,"Jornada",4,72,335,4,null,Tinta);
        Imagen(r,"Progreso",4,72,335*horas,4,null,Oro);
    }

    static void VincularVuelta(RectTransform control){
        control.GetComponent<LibroToque>().cierraVentana=true;
        AtajoBotonMando.Volver(control);
    }
    void Contenido(){
        var previo=actual==ultimaHoja?der.GetComponentInChildren<ScrollRect>():null;
        float desplazamiento=previo&&previo.content?previo.content.anchoredPosition.y:0;
        ultimaHoja=actual;
        Vaciar(der);
        Folio(der,actual==Hoja.Inventario?T("Alforjas de la caravana","Caravan saddlebags","Alforjes da caravana","商队鞍袋"):actual==Hoja.Ficha?T("Preparación","Preparation","Preparação","准备"):Nombres[(int)actual],(int)actual+1);
        atajoCerrar.enabled=actual==Hoja.Ficha;
        if(actual!=Hoja.Ficha&&actual!=Hoja.Inventario)
            VincularVuelta(Boton(der,"‹ "+Nombres[0],556,32,150,43,()=>Volver()));
        switch(actual){
            case Hoja.Ficha:Resumen();break;
            case Hoja.Inventario:break;
            case Hoja.Habilidades:Catalogo();break;
            case Hoja.Actividades:Tareas();break;
            case Hoja.Mejoras:Subida();break;
            case Hoja.Registro:Historial();break;
            case Hoja.Defensas:Resistencias();break;
            case Hoja.Estados:Condiciones(true);break;
            case Hoja.Rasgos:Rasgos(true,pj.EnumerarRasgosActivos().ToList());break;
            case Hoja.Salida:
                Texto(der,menu.AvisoSalida(),74,182,703,152,25,Rojo,TextAlignmentOptions.Center,false,true);
                Boton(der,Nombres[9],262,417,340,58,()=>{if(pj!=menu.pSel)return;menu.EcharPersonajeSeleccionado();if(menu && menu.pSel)Ir(Hoja.Ficha);},null,false,"Solapa");
                break;
        }
        if(desplazamiento>0){
            var lista=der.GetComponentInChildren<ScrollRect>();
            if(lista&&lista.content){
                if(actual==Hoja.Registro)LayoutRebuilder.ForceRebuildLayoutImmediate(lista.content);
                float max=Mathf.Max(0,lista.content.rect.height-lista.viewport.rect.height);
                lista.content.anchoredPosition=new Vector2(0,Mathf.Min(desplazamiento,max));
            }
        }
    }
    string Ayuda(int i){
        var texto=datos[i];if(!texto)return "";
        var t=texto.GetComponentInParent<TooltipAtributoHojaPersonaje>(true);
        return t?t.ObtenerTextoTooltip():texto.text;
    }
    string Dato(int i)=>datos[i]?Valor(datos[i].text):"—";
    string Etiqueta(int i)=>datos[i]?LibroUI.Limpiar(datos[i].text).Split(':','：')[0].Trim(' ','-'):"—";
    void Resumen(){
        Titulo(der,T("Atributos","Attributes","Atributos","属性"),62,103,742);
        for(int i=0;i<3;i++){
            var b=Boton(der,"",66+i*248,147,235,77,()=>Ir(Hoja.Defensas),Ayuda(i));
            Texto(b,Dato(i),0,0,235,43,34,Marfil,TextAlignmentOptions.Center);
            Texto(b,Etiqueta(i),0,41,235,29,21,Suave,TextAlignmentOptions.Center);
        }
        Titulo(der,T("Estadísticas","Statistics","Estatísticas","属性统计"),62,235,742);
        for(int i=0;i<5;i++)Fila(der,Etiqueta(i+3),Dato(i+3),65+i%2*384,281+i/2*42,349,null,Ayuda(i+3));
        Boton(der,Nombres[6]+"  ›",449,367,349,41,()=>Ir(Hoja.Defensas));
        Titulo(der,Nombres[2],62,421,744);
        Boton(der,T("Detalles","Details","Detalhes","详情")+"  ›",628,420,169,37,()=>Ir(Hoja.Habilidades));
        var lista=Habilidades();
        float paso=Mathf.Min(119,733f/Mathf.Max(lista.Length,1));
        for(int i=0;i<lista.Length;i++){
            var h=lista[i].HabilidadRepresentada;
            float w=Mathf.Min(paso-5,92);
            var b=Boton(der,"",68+paso*i,477,w,94,null);
            AyudaHabilidad(b,h);
            b.GetComponent<LibroToque>().desfaseFila=paso*i;
            Imagen(b,"Habilidad",0,0,w,91,h.ObtenerIconoUI(),Color.white).preserveAspect=true;
            if(h.NIVEL>0)Texto(b,Rango(h.NIVEL),w-32,62,36,31,20,Oro,TextAlignmentOptions.Center);
        }
        Titulo(der,T("Equipo","Equipment","Equipamento","装备"),62,588,742);
        Boton(der,Nombres[1]+"  ›",615,588,180,37,()=>Ir(Hoja.Inventario));
        Item[] items={pj.itemArma,pj.itemArmadura,pj.Accesorio1,pj.Accesorio2,pj.Consumible1,pj.Consumible2};
        var etiquetas=new[]{T("Arma","Weapon","Arma","武器"),T("Armadura","Armor","Armadura","护甲"),T("Accesorio","Accessory","Acessório","饰品"),T("Consumible","Consumable","Consumível","消耗品")};
        Action[] quitar={menu.OnRightClickArma,menu.OnRightClickArmadura,menu.OnRightClickAccesorio1,menu.OnRightClickAccesorio2,menu.OnRightClickConsumible1,menu.OnRightClickConsumible2};
        for(int i=0;i<6;i++){
            int j=i,tipo=i<2?i+1:i<4?3:4;
            Item it=items[i];
            string nombre=etiquetas[tipo-1]+(i<2?"":i%2==0?" I":" II");
            var r=Boton(der,"",59+i*124,645,118,139,()=>{
                if(tipo==3)eq.accesorioACambiar=j-1;
                if(tipo==4)eq.consumibleACambiar=j-3;
                Ir(Hoja.Inventario,tipo);
            });
            if(it){
                r.GetComponent<LibroToque>().contenido=()=>it?ItemTooltipFormatter.ConstruirTooltip(it,true,null,null,false)+"\n"+T("Clic derecho para quitar","Right-click to unequip","Botão direito para retirar","右键卸下"):"";
                Imagen(r,"Objeto",11,2,96,96,it.IconoVisible,Color.white).preserveAspect=true;
                r.gameObject.AddComponent<LibroQuitarEquipo>().quitar=quitar[j];
            }else Texto(r,"+",10,10,98,79,35,Suave,TextAlignmentOptions.Center);
            Texto(r,nombre,0,96,118,35,18,Suave,TextAlignmentOptions.Center);
        }
    }
    void Resistencias(){
        Titulo(der,T("Tiradas de salvación","Saving throws","Salvaguardas","豁免检定"),62,119,742);
        for(int i=8;i<11;i++)Fila(der,Etiqueta(i),Dato(i),66,176+(i-8)*53,723,null,Ayuda(i));
        Titulo(der,T("Resistencias","Resistances","Resistências","抗性"),62,362,742);
        string[] tipos={T("Fuego","Fire","Fogo","火"),T("Rayo","Lightning","Raio","雷"),T("Hielo","Ice","Gelo","冰"),T("Arcano","Arcane","Arcano","奥术"),T("Ácido","Acid","Ácido","酸"),T("Necrótico","Necrotic","Necrótico","死灵"),T("Divino","Divine","Divino","神圣")};
        for(int i=0;i<7;i++)Fila(der,tipos[i],Dato(i+11),66+i%2*381,422+i/2*58,343,null,Ayuda(i+11));
        if(Puntos>0)Boton(der,Nombres[4],269,714,317,55,()=>Ir(Hoja.Mejoras),null,false,"Asentar");
    }
    void Condiciones(bool larga){
        var iconos=(menu.EstadosLibro?menu.EstadosLibro.GetComponentsInChildren<UIEstadoPersonajeCamp>(true):Array.Empty<UIEstadoPersonajeCamp>())
            .Where(i=>i&&i.gameObject.activeSelf&&i.name!="camp_cicatriz"&&i.transform.IsChildOf(menu.EstadosLibro.transform)).ToArray();
        if(iconos.Length==0){Texto(larga?der:izq,T("Sin estados","No conditions","Sem estados","无状态"),62,larga?112:488,334,42,21,Suave);return;}
        var destino=larga?Desplegar(der,60,100,741,685,iconos.Length*142):izq;
        for(int i=0;i<iconos.Length;i++){
            var e=iconos[i];
            if(!larga&&i>=2){Boton(izq,"+"+(iconos.Length-i),349,485,48,75,()=>Ir(Hoja.Estados));break;}
            string tooltip=e.TextoLibro;
            if(larga){
                Imagen(destino,"Estado",9,i*142+17,65,65,e.IconoLibro,Color.white);
                Texto(destino,tooltip,96,i*142,605,134,21,Marfil,TextAlignmentOptions.MidlineLeft,false,true);
                Raya(destino,7,i*142+137,705);
            }else{
                var r=Boton(izq,"",59,480+i*43,286,41,()=>Ir(Hoja.Estados),tooltip);
                if(e.IconoLibro)Imagen(r,"Estado",1,1,39,39,e.IconoLibro,Color.white).preserveAspect=true;
                Texto(r,EstadoBreve(e),47,0,236,41,20,Marfil);
            }
        }
    }
    void Rasgos(bool larga,List<int> ids){
        int idioma=PersonajeTraitCatalog.ObtenerIdiomaActual();
        if(ids.Count==0){Texto(larga?der:izq,"—",449,larga?111:498,300,39);return;}
        var destino=larga?Desplegar(der,60,100,749,691,ids.Count*115):izq;
        // La sección Posición comienza en 581. Mantener el alto original cuando hay espacio.
        float inicio=yTituloRasgos+46;
        float paso=Mathf.Min(38,(573-inicio)/ids.Count);
        for(int i=0;i<ids.Count;i++){
            if(!PersonajeTraitCatalog.TryGet(ids[i],out var r))continue;
            string nom=r.ObtenerNombre(idioma),desc=r.ObtenerDescripcion(idioma);
            if(!larga){
                var rasgo=Boton(izq,nom,448,inicio+i*paso,346,paso-2,()=>Ir(Hoja.Rasgos),nom+"\n"+desc);
                Lugar(rasgo.GetComponentInChildren<TMP_Text>().rectTransform,24,1,315,paso-4);
                Imagen(rasgo,"Marca de rasgo",7,(paso-12)/2,10,10,null,Oro).transform.localRotation=Quaternion.Euler(0,0,45);
            }else{
                Texto(destino,nom,4,i*115,710,42,24,Oro);
                Texto(destino,desc,4,i*115+40,713,65,20,Marfil,TextAlignmentOptions.MidlineLeft,false,true);Raya(destino,5,i*115+109,711);
            }
        }
    }
    void Tareas(){
        if(!pj.PuedeRealizarActividades()){
            Texto(der,T("Descanso obligatorio","Rest required","Descanso obrigatório","必须休息"),70,121,720,80);return;
        }
        var botones=menu.scActividades.listaActividades.GetComponentsInChildren<btnActividad>(true)
            .Where(b=>b.gameObject.activeSelf&&b.actividadRepresentada&&b.personajeSeleccionado==pj).GroupBy(b=>b.actividadRepresentada.IDActividad).Select(g=>g.First()).ToList();
        var c=Desplegar(der,62,110,745,568,botones.Count*108);
        for(int i=0;i<botones.Count;i++){
            var b=botones[i];var a=b.actividadRepresentada;
            string t=a.ObtenerDescripcion(pj);
            var fila=Boton(c,"",0,i*108,724,102,()=>{
                int anterior=pj.ActividadSeleccionada;b.OnClick();
                if(anterior==pj.ActividadSeleccionada)return;
                ActividadUI();Contenido();
                if(pj.TieneRasgo(PersonajeTraitCatalog.TraitDesganado))menu.ActualizarInfo();
            },t,pj.ActividadSeleccionada==a.IDActividad);
            Imagen(fila,"Actividad",11,16,69,69,b.actImage.sprite,Color.white);
            fila.GetComponent<LibroToque>().deActividad=true;
            string nombre=NombreAct(a);
            string cuerpo=LibroUI.Limpiar(t).Replace("\\n","\n");
            int inicio=cuerpo.IndexOfAny(new[]{':','：','\n'});
            if(inicio>=0)cuerpo=cuerpo.Substring(inicio+1).Trim();
            Texto(fila,nombre,96,4,612,35,25,Oro);
            Lineas(fila,PrimeraFrase(cuerpo),96,40,611,59);
        }
        Boton(der,pj.ActividadFijada?T("Liberar actividad","Unpin activity","Desafixar atividade","取消固定"):T("Fijar actividad","Pin activity","Fixar atividade","固定活动"),253,716,357,58,
            ()=>{pj.ActividadFijada=!pj.ActividadFijada;menu.RefrescarActividadLibro(pj);ActividadUI();Contenido();},
            T("Conserva esta actividad al dar órdenes de grupo.","Keep this activity when giving group orders.","Mantém a atividade nas ordens de grupo.","下达集体命令时保留此活动。"),pj.ActividadFijada,"Asentar");
    }
    void Historial(){
        string[] labels={T("En viaje","Travel time","Em viagem","旅途时间"),T("Enemigos abatidos","Enemies defeated","Inimigos abatidos","击败敌人"),T("Daño infligido","Damage dealt","Dano causado","造成伤害"),T("Daño recibido","Damage taken","Dano recebido","受到伤害"),T("Derribos sufridos","Times downed","Quedas","倒地次数")};
        for(int i=0;i<5;i++)Fila(der,labels[i],Dato(18+i),62,108+i*43,735);
        Titulo(der,T("Diario personal","Personal journal","Diário pessoal","个人日记"),62,347,735);
        DiarioPersonal.Dibujar(der, DiarioPersonal.Origen(pj), DiarioPersonal.Notas(pj),63,400,737,273);
        if(Puntos>0)Boton(der,Nombres[4],63,721,300,54,()=>Ir(Hoja.Mejoras),null,false,"Asentar");
        Boton(der,Nombres[9]+"…",568,721,218,54,()=>Ir(Hoja.Salida));
    }

    BotonHabilidad[] Botones(Transform cont)=>cont?cont.GetComponentsInChildren<BotonHabilidad>(true)
        .Where(b=>b&&b.HabilidadRepresentada).GroupBy(b=>b.HabilidadRepresentada).Select(g=>g.Last()).ToArray():Array.Empty<BotonHabilidad>();
    BotonHabilidad[] Habilidades()=>Botones(menu.listaHab);
    string Rango(int n)=>n==5?"IV B":n==4?"IV A":n>0?n.ToString():"—";
    void AyudaHabilidad(RectTransform r,Habilidad h,int nivel=-1){
        var toque=r.GetComponent<LibroToque>();toque.habilidad=h;
        toque.permiteFijar=actual==Hoja.Ficha||actual==Hoja.Habilidades;
        toque.contenido=()=>Descripcion(h,nivel);
    }
    string Descripcion(Habilidad h,int nivel=-1,bool completa=false,bool notaDeMejora=false){
        if(!h)return "";
        int actual=h.NIVEL;
        bool notaAnterior=h.MostrarNotaNivelEnPrevisualizacion;
        try{
            h.MostrarNotaNivelEnPrevisualizacion=notaAnterior||notaDeMejora;
            if(nivel>0)h.NIVEL=nivel;
            h.ActualizarDescripcion();
            if(completa)return h.AdaptarDescripcionLegacy(Habilidad.LimpiarCostoValentiaDescripcion(h.txtDescripcion));
            var sprites=CampaignManager.Instance.logDeCampania?.SpriteAssetCombate;
            return BotonHabilidad.ConstruirDescripcionFormateada(h,sprites,true);
        }finally{
            h.MostrarNotaNivelEnPrevisualizacion=notaAnterior;
            if(h.NIVEL!=actual||notaDeMejora){h.NIVEL=actual;h.ActualizarDescripcion();}
        }
    }
    static void Lineas(Transform padre,string cuerpo,float x,float y,float w,float h){
        var texto=Texto(padre,cuerpo,x,y,w,h,20,Marfil,TextAlignmentOptions.TopLeft,false,true);
        texto.enableAutoSizing=false;
        texto.maxVisibleLines=2;
    }
    static string PrimeraFrase(string s){
        int fin=s.IndexOfAny(new[]{'\n','。','!','?'});
        int punto=s.IndexOf(". ",StringComparison.Ordinal);
        if(punto>=0&&(fin<0||punto<fin))fin=punto;
        return fin>0?s.Substring(0,fin+1).Trim():s.Trim();
    }
    // Leer el encabezado localizado y las columnas de la descripción original.
    // Las etiquetas, sprites y costes completos quedan en el tooltip.
    internal static (string titulo,string resumen) VistaHabilidad(string descripcion,string respaldo){
        string[] lineas=(descripcion??"").Replace("\\n","\n").Trim().Split('\n');
        string titulo=LibroUI.Limpiar(lineas[0].Split(new[]{"<pos="},StringSplitOptions.None)[0]);
        if(string.IsNullOrWhiteSpace(titulo)||lineas.Length==1)titulo=respaldo;
        string primero="",segundo="";
        foreach(string linea in lineas){
            if(!linea.Contains("<indent=")||!linea.Contains("<pos="))continue;
            var partes=linea.Split(new[]{"<pos="},StringSplitOptions.None);
            if(partes.Length<3)continue;
            string valor=LibroUI.Limpiar("<pos="+partes[2]);
            string rotulo=LibroUI.Limpiar("<pos="+partes[1]);
            if(valor.Length==0)continue;
            string parte=rotulo.Length>0?rotulo+" · "+valor:valor;
            if(primero=="")primero=parte;
            else if(segundo=="")segundo=parte;
            if(rotulo==T("Efecto","Effect","Efeito","效果")){
                if(primero!=parte)segundo=valor;else primero=valor;
                break;
            }
        }
        if(primero.Length==0)primero=lineas.Skip(lineas.Length>1?1:0)
            .Select(LibroUI.Limpiar).FirstOrDefault(v=>v!=titulo&&v.Any(char.IsLetter))??"";
        return (titulo,primero+(segundo!=""&&primero.Length<52?"   ·   "+segundo:""));
    }
    void Catalogo(){
        var lista=Habilidades();
        var c=Desplegar(der,60,109,745,592,lista.Length*126);
        for(int i=0;i<lista.Length;i++){
            var h=lista[i].HabilidadRepresentada;
            var fila=Imagen(c,"Habilidad",0,126*i,728,123,null,new Color(.15f,.07f,.02f,.22f),true);
            var toque=Toque(fila.gameObject,Descripcion(h));
            toque.baseColor=fila.color;toque.marcar=true;
            var consultar=fila.gameObject.AddComponent<Button>();
            consultar.targetGraphic=fila;consultar.transition=Selectable.Transition.None;
            consultar.onClick.AddListener(toque.Activar);
            AyudaHabilidad(fila.rectTransform,h);
            Imagen(fila.transform,"Icono",12,20,78,78,h.ObtenerIconoUI(),Color.white);
            var vista=VistaHabilidad(h.DescripcionSegunModo(),h.nombre);
            Texto(fila.transform,vista.titulo,106,9,602,38,26,Oro);
            Lineas(fila.transform,vista.resumen,106,52,601,62);
        }
        if(Puntos>0)Boton(der,Nombres[4],260,729,335,52,()=>Ir(Hoja.Mejoras),null,false,"Asentar");
    }
    static string NombreMejora(Habilidad h){
        var titulo=VistaHabilidad(h.DescripcionSegunModo(),h.nombre).titulo;
        return string.IsNullOrWhiteSpace(titulo)?System.Text.RegularExpressions.Regex.Replace(h.GetType().Name,@"(?<=[a-z])(?=[A-Z])"," "):titulo;
    }
    enum TipoPasoNivel { Atributo, Salvacion, Aprender, Mejorar }
    readonly List<PasoNivel> pasosNivel=new();
    readonly struct PasoNivel
    {
        internal readonly TipoPasoNivel tipo;
        internal readonly BotonHabilidad boton;
        internal readonly Habilidad hab;
        internal readonly int antes, despues;
        internal PasoNivel(TipoPasoNivel tipo,int despues,BotonHabilidad boton=null,int antes=0)
        {
            this.tipo=tipo;this.boton=boton;hab=boton?boton.HabilidadRepresentada:null;
            this.antes=antes;this.despues=despues;
        }
    }
    int CantidadNivel(TipoPasoNivel tipo)=>pasosNivel.Count(p=>p.tipo==tipo);
    int RangoPreparado(Habilidad h,int baseNivel)
    {
        for(int i=pasosNivel.Count-1;i>=0;i--)
            if(pasosNivel[i].tipo==TipoPasoNivel.Mejorar&&pasosNivel[i].hab==h)return pasosNivel[i].despues;
        return baseNivel;
    }
    // Solo se exceptúan puntos que no tienen un destino legal; el saldo no se modifica.
    // Mostrar el rango ya preparado; solo una fila sin mejoras pendientes anticipa su siguiente rango.
    static int RangoVistaNivel(int baseNivel,int preparado,bool elegible)=>
        elegible&&preparado==baseNivel&&preparado<3?preparado+1:preparado;

    static int PendientesNivel(int saldo,int capacidad,int asignados)=>Mathf.Max(0,Mathf.Min(saldo,capacidad)-asignados);
    bool LibroNivelVigente()=>activo&&pj&&menu&&pj==menu.pSel&&actual==Hoja.Mejoras&&revision==menu.revisionLibro
        && CampaignManager.Instance&&CampaignManager.Instance.scMenuPersonajes==menu;
    bool OfertasNivelListas=>pj.NivelNuevaHabilidadBase<=0||menu.OfertasDeNivelPreparadas(pj);
    BotonHabilidad[] OfertasNivel()=>pj.NivelNuevaHabilidadBase>0&&OfertasNivelListas
        ? Botones(menu.Nuevas).Where(b=>menu.poolSortear.Contains(b.HabilidadRepresentada)&&!pj.GetComponent(b.HabilidadRepresentada.GetType()))
            .GroupBy(b=>b.HabilidadRepresentada.GetType()).Select(g=>g.Last()).ToArray()
        : Array.Empty<BotonHabilidad>();
    BotonHabilidad[] ConocidasNivel()=>Habilidades().Where(b=>b.HabilidadRepresentada.gameObject==pj.gameObject
        && b.HabilidadRepresentada.NIVEL>=1&&b.HabilidadRepresentada.NIVEL<=3).ToArray();
    bool PreparacionNivel(BotonHabilidad[] conocidas,BotonHabilidad[] ofertas,out int faltan,out int sinDestino)
    {
        faltan=sinDestino=0;
        if(!OfertasNivelListas)return false;
        var rangos=conocidas.ToDictionary(b=>b.HabilidadRepresentada,b=>b.HabilidadRepresentada.NIVEL);
        int capacidad=conocidas.Sum(b=>4-b.HabilidadRepresentada.NIVEL);
        int capAprender=ofertas.Length;
        int a=0,s=0,h=0,n=0;
        var aprendidas=new HashSet<Type>();
        foreach(var paso in pasosNivel){
            switch(paso.tipo){
                case TipoPasoNivel.Atributo: if(++a>pj.NivelPuntoAtributo||paso.despues<1||paso.despues>3)return false;break;
                case TipoPasoNivel.Salvacion: if(++s>pj.NivelPuntoTS||paso.despues<1||paso.despues>3)return false;break;
                case TipoPasoNivel.Aprender:
                    if(++n>pj.NivelNuevaHabilidadBase||!paso.boton||!paso.hab||paso.boton.HabilidadRepresentada!=paso.hab
                        ||!ofertas.Contains(paso.boton)||!aprendidas.Add(paso.hab.GetType()))return false;
                    // Aprender no agrega destinos de mejora al lote actual.
                    break;
                case TipoPasoNivel.Mejorar:
                    if(++h>pj.NivelPuntoHabilidad||!paso.boton||!paso.hab||paso.boton.HabilidadRepresentada!=paso.hab
                        ||!rangos.TryGetValue(paso.hab,out int rango)||rango!=paso.antes||rango<1||rango>3
                        ||(rango==3?paso.despues!=4&&paso.despues!=5:paso.despues!=rango+1))return false;
                    rangos[paso.hab]=paso.despues;break;
            }
        }
        faltan=PendientesNivel(pj.NivelPuntoAtributo,int.MaxValue,a)+PendientesNivel(pj.NivelPuntoTS,int.MaxValue,s)
            +PendientesNivel(pj.NivelPuntoHabilidad,capacidad,h)+PendientesNivel(pj.NivelNuevaHabilidadBase,capAprender,n);
        sinDestino=Mathf.Max(0,pj.NivelPuntoHabilidad-capacidad)+Mathf.Max(0,pj.NivelNuevaHabilidadBase-capAprender);
        return true;
    }
    void CambiarAtributoNivel(TipoPasoNivel tipo,int n,int saldo){
        if(!LibroNivelVigente())return;
        if(CantidadNivel(tipo)<saldo)pasosNivel.Add(new PasoNivel(tipo,n));
        else{
            int i=pasosNivel.FindLastIndex(p=>p.tipo==tipo&&p.despues==n);
            if(i>=0)pasosNivel.RemoveAt(i);
        }
        seleccionRama=null;Contenido();
    }
    static void BrilloNivel(TMP_Text texto,float x,float y,float ancho,float alto){
        var padre=texto.transform.parent;
        Luz(padre,x,y,ancho,alto,true);
        padre.GetChild(padre.childCount-1).SetSiblingIndex(texto.transform.GetSiblingIndex());
        texto.gameObject.AddComponent<BrilloValorMejora>();
    }
    int FocoEspecializacion;
    int IndiceRamaNivel(Habilidad h)=>pasosNivel.FindIndex(p=>p.tipo==TipoPasoNivel.Mejorar&&p.antes==3&&p.hab==h);
    int RamaPreparada(Habilidad h){
        int i=IndiceRamaNivel(h);
        return i<0?0:pasosNivel[i].despues;
    }
    bool ElegirRamaNivel(BotonHabilidad opcion,int n) {
        if(!LibroNivelVigente()||!opcion||opcion!=seleccionRama||n!=4&&n!=5)return false;
        var h=opcion.HabilidadRepresentada;
        if(!h)return false;
        int indice=IndiceRamaNivel(h);
        if(indice>=0){
            if(pasosNivel[indice].despues==n)pasosNivel.RemoveAt(indice);
            else pasosNivel[indice]=new PasoNivel(TipoPasoNivel.Mejorar,n,opcion,3);
            return true;
        }
        if(h.gameObject!=pj.gameObject||CantidadNivel(TipoPasoNivel.Mejorar)>=pj.NivelPuntoHabilidad
            || RangoPreparado(h,h.NIVEL)!=3)return false;
        pasosNivel.Add(new PasoNivel(TipoPasoNivel.Mejorar,n,opcion,3));
        return true;
    }
    static readonly System.Text.RegularExpressions.Regex FilaComparativaNivel=new(
        @"<indent=[^>]+><pos=3%>(?<rotulo>.*?)<pos=[^>]+>(?<valor>.*?)(?:</indent>|$)",
        System.Text.RegularExpressions.RegexOptions.Compiled);
    static readonly System.Text.RegularExpressions.Regex NumeroComparativoNivel=new(
        @"(?<![\w\d])(?:[+\-]?\d+(?:[–-]\d+)?%?)(?![\w\d])",
        System.Text.RegularExpressions.RegexOptions.Compiled);
    static string LegibleNivel(string s)=>LibroUI.Limpiar(s)
        .Replace("\u00A0"," ").Trim();
    static List<(string rotulo,string valor)> FilasComparativas(string descripcion)
    {
        var salida=new List<(string,string)>();
        var lineas=(descripcion??"").Split('\n');
        // Costes y recarga forman parte de la comparación si realmente cambian.
        // Se toma solo su bloque del encabezado, nunca el número del título.
        int costo=lineas[0].IndexOf("<pos=74%>",StringComparison.Ordinal);
        if(costo>=0){
            var valor=LegibleNivel(lineas[0].Substring(costo));
            if(valor.Length>0)salida.Add((T("Coste / recarga","Cost / cooldown","Custo / recarga","消耗 / 冷却"),valor));
        }
        foreach(string linea in lineas){
            var m=FilaComparativaNivel.Match(linea);
            if(!m.Success)continue;
            string rotulo=LegibleNivel(m.Groups["rotulo"].Value),valor=LegibleNivel(m.Groups["valor"].Value);
            if(!string.IsNullOrWhiteSpace(rotulo)&&!string.IsNullOrWhiteSpace(valor))salida.Add((rotulo,valor));
        }
        return salida;
    }
    static string CompararRangoNivel(string baseTxt,string nuevoTxt,bool sinMensaje=false) {
        var antes=FilasComparativas(baseTxt);
        var despues=FilasComparativas(nuevoTxt);
        var cambios=new List<string>();
        for(int i=0;i<despues.Count;i++){
            var (rotulo,valor)=despues[i];
            // La aparición de dos rótulos iguales no une sus efectos: se compara
            // cada ocurrencia del rótulo en orden, no se asume unicidad.
            int ocurrencia=despues.Take(i).Count(r=>r.rotulo==rotulo);
            string previo=antes.Where(r=>r.rotulo==rotulo).Skip(ocurrencia).Select(r=>r.valor).FirstOrDefault()??"";
            if(previo==valor)continue;
            string cambio="";
            var n1=NumeroComparativoNivel.Matches(previo);
            var n2=NumeroComparativoNivel.Matches(valor);
            if(n1.Count==n2.Count&&n1.Count>0&&NumeroComparativoNivel.Replace(previo,"#")==NumeroComparativoNivel.Replace(valor,"#")){
                var cifras=new List<string>();
                for(int j=0;j<n1.Count;j++)if(n1[j].Value!=n2[j].Value)cifras.Add(n1[j].Value+" → "+n2[j].Value);
                cambio=string.Join(" · ",cifras);
            }
            // Al añadir una cláusula al final conserva solo la parte nueva,
            // siempre junto al rótulo original (ej. «Al matar»).
            if(cambio==""&&previo.Length>0&&valor.StartsWith(previo.TrimEnd('.','。'),StringComparison.Ordinal)){
                string nota=valor.Substring(previo.TrimEnd('.','。').Length).TrimStart(' ',';',',','.', '；','，','。');
                if(nota.Length>0)cambio=nota;
            }
            if(cambio=="")cambio=valor;
            cambios.Add(rotulo+": "+cambio);
        }
        if(sinMensaje)return string.Join("\n",cambios);
        return cambios.Count>0?string.Join("\n",cambios)
            :T("Consultá los detalles de esta rama.","Inspect this branch for details.","Consulte os detalhes desta opção.","查看此分支的详细说明。");
    }
    // El bloque dorado describe el nivel posterior al NIVEL renderizado.
    // En la hoja de subida lo reemplazamos, sin modificar el tooltip normal ni los datos de la habilidad.
    static readonly System.Text.RegularExpressions.Regex NotaNivelPosterior=new(
        @"(?:<space=0\.7em>)?<color=#dfea02>(?<nota>.*?)</color>",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.Singleline);
    static readonly System.Text.RegularExpressions.Regex PrefijoNotaNivel=new(
        @"^\s*-?\s*(?:(?:Pr[o\u00f3]ximo n[i\u00ed]vel|Next Level|\u4e0b\u4e00\u7ea7)\s*[:\uff1a]\s*)?",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static string QuitarNotaNivelPosterior(string texto)=>NotaNivelPosterior.Replace(texto??"","");
    // La nota del rango III describe la mejora real aunque sus valores se inicialicen en Awake.
    static readonly System.Text.RegularExpressions.Regex EtiquetaRamaNivel=new(
        @"(?:Option|Opci[o\u00f3]n|Op(?:c|\u00e7)[a\u00e3]o|\u9009\u9879|\u5206\u652f|\bIV)\s*(?<rama>[AB\uff21\uff22])\s*[:\uff1a]?",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static readonly System.Text.RegularExpressions.Regex ConjuncionRamaNivel=new(
        @"\s+(?:or|u|o|ou)\s*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static string NotaDeRamaNivel(string nota,int rama)
    {
        string limpio=LegibleNivel(nota).Replace("\\n","\n");
        var etiquetas=EtiquetaRamaNivel.Matches(limpio);
        for(int i=0;i<etiquetas.Count;i++){
            var etiqueta=etiquetas[i];
            char letra=char.ToUpperInvariant(etiqueta.Groups["rama"].Value[0]);
            if(letra!='A'&&letra!='B')letra=(char)(letra-0xfee0);
            if(letra!=(rama==4?'A':'B'))continue;
            int inicio=etiqueta.Index+etiqueta.Length;
            int fin=i+1<etiquetas.Count?etiquetas[i+1].Index:limpio.Length;
            string efecto=ConjuncionRamaNivel.Replace(limpio.Substring(inicio,fin-inicio).TrimEnd(),"")
                .Trim(' ','\t','\r','\n','.', ';','/', '\u3002','\uff1b','\u3001');
            if(efecto.StartsWith("(")&&efecto.EndsWith(")"))efecto=efecto.Substring(1,efecto.Length-2).Trim();
            if(!string.IsNullOrWhiteSpace(efecto))return efecto;
        }
        return "";
    }
    string ResumenRamaNivel(Habilidad h,int rama)
    {
        string original=Descripcion(h,3,completa:true,notaDeMejora:true);
        foreach(System.Text.RegularExpressions.Match bloque in NotaNivelPosterior.Matches(original)){
            string nota=NotaDeRamaNivel(bloque.Groups["nota"].Value,rama);
            if(!string.IsNullOrWhiteSpace(nota))return nota;
        }
        return CompararRangoNivel(QuitarNotaNivelPosterior(original),
            QuitarNotaNivelPosterior(Descripcion(h,rama,completa:true)),sinMensaje:true);
    }
    string DescripcionSubida(Habilidad h,int desde,int hasta,bool elegirRama=false)
    {
        string visible=QuitarNotaNivelPosterior(Descripcion(h,hasta));
        if(elegirRama)
            return visible+"\n<color=#F8D999>"+T("Elegí una rama para ver sus cambios.","Choose a branch to see its changes.","Escolha uma opção para ver as mudanças.","选择一条分支以查看变化。")+"</color>";
        if(desde<=0||hasta<=desde)return visible;
        bool esRama=desde==3&&(hasta==4||hasta==5);
        string anterior=esRama?"":Descripcion(h,desde,completa:true,notaDeMejora:true);
        string cambio=esRama?ResumenRamaNivel(h,hasta):CompararRangoNivel(QuitarNotaNivelPosterior(anterior),
            QuitarNotaNivelPosterior(Descripcion(h,hasta,completa:true)),sinMensaje:true);
        // Si una habilidad antigua no expone el delta en sus filas, usar su nota
        // escrita para este salto, nunca la del rango de destino.
        if(string.IsNullOrWhiteSpace(cambio)&&hasta==desde+1&&desde<3)
            cambio=string.Join("\n",NotaNivelPosterior.Matches(anterior)
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m=>PrefijoNotaNivel.Replace(LegibleNivel(m.Groups["nota"].Value),""))
                .Where(n=>!string.IsNullOrWhiteSpace(n)));
        string titulo=T("Mejora","Upgrade","Melhoria","升级")+" "+Rango(desde)+" \u2192 "+Rango(hasta);
        if(esRama&&!string.IsNullOrWhiteSpace(cambio))
            // Mostrar la base comprobada con el delta de la rama, no stats de Awake del rango actual bajo un titulo de rango futuro.
            return QuitarNotaNivelPosterior(Descripcion(h,desde))+"\n<indent=21%><pos=3%><color=#F8D999>"+titulo+
                "</color><pos=21%><color=#ffffff>"+cambio.Replace("\n","; ")+"</color></indent>";
        return visible+"\n<color=#F8D999>"+titulo+"</color>\n"+
            (string.IsNullOrWhiteSpace(cambio)?T("La descripción no detalla un cambio para este rango.","The description does not list a change for this rank.","A descrição não detalha uma mudança para este nível.","说明未列出该等级的变化。"):cambio);
    }
    void DibujarRamasNivel(BotonHabilidad opcion,int y)
    {
        var h=opcion.HabilidadRepresentada;
        string titulo=T("Elegí una especialización","Choose a specialization","Escolha uma especialização","选择专精");
        Texto(der,titulo+" · "+NombreMejora(h),65,y-35,720,31,25,Oro);
        for(int n=4;n<=5;n++){
            int rama=n;bool elegida=RamaPreparada(h)==n;
            string descripcion=DescripcionSubida(h,3,n);
            var tarjeta=Boton(der,"",65+(n-4)*359,y,349,115,()=>{
                if(!ElegirRamaNivel(opcion,rama))return;
                FocoEspecializacion=rama;
                Contenido();
            },descripcion,elegida);
            tarjeta.name="Rama de habilidad "+n;
            var fondo=tarjeta.GetComponent<Image>();
            LibroDocumento.Vestir(fondo,"Consejo",4f);
            fondo.color=elegida?new Color(.89f,.69f,.48f):new Color(.77f,.71f,.67f);
            tarjeta.GetComponent<LibroToque>().baseColor=fondo.color;
            var radio=Imagen(tarjeta,elegida?"Rama elegida":"Rama disponible",12,12,22,22,null,
                elegida?Oro:new Color(.49f,.37f,.29f));
            Imagen(radio.transform,"Interior",3,3,16,16,null,elegida?new Color(.60f,.36f,.18f):new Color(.12f,.08f,.07f));
            if(elegida)Texto(radio.transform,"✓",1,0,20,21,16,Marfil,TextAlignmentOptions.Center);
            Texto(tarjeta,Rango(n),43,8,70,29,23,elegida?Oro:Marfil);
            if(elegida)Texto(tarjeta,T("Elegida","Selected","Escolhida","已选"),186,10,148,24,17,Oro,TextAlignmentOptions.Right);
            string resumen=ResumenRamaNivel(h,n);
            var cambio=Texto(tarjeta,string.IsNullOrWhiteSpace(resumen)?
                T("Cambio de esta rama sin documentar.","This branch has no documented change.",
                    "Mudanca desta opcao nao documentada.","\u6b64\u5206\u652f\u5c1a\u65e0\u53d8\u66f4\u8bf4\u660e") : resumen,
                13,43,323,62,20,Marfil,
                TextAlignmentOptions.TopLeft,false,true);
            cambio.maxVisibleLines=3;
            var ayuda=tarjeta.GetComponent<LibroToque>();
            ayuda.habilidad=h;ayuda.contenido=()=>DescripcionSubida(h,3,rama);
            if(FocoEspecializacion==n&&EventSystem.current&&!EventSystem.current.alreadySelecting)
                EventSystem.current.SetSelectedGameObject(tarjeta.gameObject);
        }
        FocoEspecializacion=0;
    }
    void Subida(){
        if(Puntos<=0){
            Papel(der,"Firma",280,240,300,20);
            Texto(der,Nivel+" "+pj.fNivelActual,86,275,680,85,42,Oro,TextAlignmentOptions.Center,true);
            Texto(der,T("Sin mejoras pendientes","No pending upgrades","Sem melhorias pendentes","没有待分配点数"),75,370,709,59,25,Marfil,TextAlignmentOptions.Center);
            Boton(der,Nombres[5],266,541,329,53,()=>Ir(Hoja.Registro),null,false,"Asentar");return;
        }
        var conocidas=ConocidasNivel();
        var ofertas=OfertasNivel();
        bool valida=PreparacionNivel(conocidas,ofertas,out int faltan,out int sinDestino);
        if(!valida&&OfertasNivelListas&&pasosNivel.Count>0){
            Limpiar();
            valida=PreparacionNivel(conocidas,ofertas,out faltan,out sinDestino);
        }
        int y=105;
        int yAtributo=y+47;
        void Tres(bool salv,int cantidad){
            if(cantidad<1)return;
            var tipo=salv?TipoPasoNivel.Salvacion:TipoPasoNivel.Atributo;
            int libres=cantidad-CantidadNivel(tipo);
            Titulo(der,(salv?T("Salvación","Saving throw","Salvaguarda","豁免"):T("Atributo","Attribute","Atributo","属性"))+"   ·   "+libres,64,y,730);
            for(int i=0;i<3;i++){
                int n=i+1,j=i+(salv?8:0);
                int asignados=pasosNivel.Count(p=>p.tipo==tipo&&p.despues==n);
                var b=Boton(der,"",64+i*246,y+47,235,72,()=>CambiarAtributoNivel(tipo,n,cantidad),Ayuda(j),asignados>0);
                b.GetComponent<Button>().interactable=libres>0||asignados>0;
                var valor=Texto(b,Dato(j)+(asignados>0?"   +"+asignados:libres>0?"  +":""),5,0,225,40,30,
                    asignados>0?Activo:Marfil,TextAlignmentOptions.Center);
                if(libres>0)BrilloNivel(valor,56,1,123,40);
                Texto(b,Etiqueta(j),3,38,229,30,20,Suave,TextAlignmentOptions.Center);
            }
            y+=135;
        }
        Tres(false,pj.NivelPuntoAtributo);Tres(true,pj.NivelPuntoTS);
        bool guiarNivel=TutorialDirector.Instance&&TutorialDirector.Instance.CurrentStepId=="MenuPersonaje";
        bool faltaAtributo=guiarNivel&&pj.NivelPuntoAtributo>CantidadNivel(TipoPasoNivel.Atributo);
        int libresHab=pj.NivelPuntoHabilidad-CantidadNivel(TipoPasoNivel.Mejorar);
        int libresNuevas=pj.NivelNuevaHabilidadBase-CantidadNivel(TipoPasoNivel.Aprender);
        var candidatos=conocidas;
        bool mostrarRamas=seleccionRama&&candidatos.Contains(seleccionRama)
            &&(libresHab>0||RamaPreparada(seleccionRama.HabilidadRepresentada)>0);
        int AltoGrupo(int cantidad)=>46+Mathf.Max(42,((cantidad+1)/2)*93);
        if(pj.NivelPuntoHabilidad>0||pj.NivelNuevaHabilidadBase>0){
            int alto=(mostrarRamas?533:619)-y;
            int total=(pj.NivelPuntoHabilidad>0?AltoGrupo(candidatos.Length):0)+(pj.NivelNuevaHabilidadBase>0?AltoGrupo(ofertas.Length):0);
            var scroll=Desplegar(der,63,y,738,alto,total);
            int fila=0;
            void Grupo(bool aprender,BotonHabilidad[] opciones,int libres){
                Titulo(scroll,(aprender?T("Nueva habilidad","New skill","Nova habilidade","新技能"):Nombres[2])+"   ·   "+libres,1,fila,725);
                fila+=46;
                if(opciones.Length==0)Texto(scroll,OfertasNivelListas||!aprender
                    ?T("Sin opciones disponibles","No choices available","Sem opções disponíveis","暂无可选项")
                    :T("Preparando opciones…","Preparing choices…","Preparando opções…","正在准备选项…"),3,fila,709,40,20,Suave);
                for(int i=0;i<opciones.Length;i++){
                    var opcion=opciones[i];var h=opcion.HabilidadRepresentada;
                    bool aprendida=pasosNivel.Any(p=>p.tipo==TipoPasoNivel.Aprender&&p.hab==h);
                    int baseNivel=aprender?1:h.NIVEL;
                    int rangoActual=RangoPreparado(h,baseNivel);
                    bool elegible=libres>0&&(aprender?!aprendida:rangoActual<4);
                    int ramaElegida=aprender?0:RamaPreparada(h);
                    bool puedeEditar=elegible||ramaElegida>0;
                    bool marcada=aprender?aprendida:rangoActual!=baseNivel||opcion==seleccionRama;
                    var f=Boton(scroll,"",i%2*362,fila+i/2*93,355,89,()=>{
                        if(!LibroNivelVigente()||!puedeEditar)return;
                        seleccionRama=null;
                        if(aprender)pasosNivel.Add(new PasoNivel(TipoPasoNivel.Aprender,1,opcion));
                        else if(rangoActual==3||ramaElegida>0){seleccionRama=opcion;FocoEspecializacion=ramaElegida>0?ramaElegida:4;}
                        else pasosNivel.Add(new PasoNivel(TipoPasoNivel.Mejorar,rangoActual+1,opcion,rangoActual));
                        Contenido();
                    },null,marcada);
                    f.GetComponent<Button>().interactable=puedeEditar;
                    int nivelVista=aprender?1:RangoVistaNivel(baseNivel,rangoActual,elegible);
                    AyudaHabilidad(f,h,nivelVista);
                    f.GetComponent<LibroToque>().contenido=()=>DescripcionSubida(h,aprender?0:baseNivel,
                        nivelVista,!aprender&&elegible&&rangoActual==3&&nivelVista==3);
                    Imagen(f,"Técnica",7,9,69,69,h.ObtenerIconoUI(),Color.white);
                    Texto(f,NombreMejora(h),86,5,263,45,22,marcada?Oro:Marfil);
                    string numero=aprender?"+ 1":Rango(rangoActual)+(elegible?"  →  "+(rangoActual==3?"IV A / B":Rango(rangoActual+1)):"");
                    var rango=Texto(f,numero,86,49,237,30,19,marcada?Activo:Suave);
                    if(elegible)BrilloNivel(rango,80,45,112,34);
                }
                fila+=Mathf.Max(42,((opciones.Length+1)/2)*93);
            }
            if(pj.NivelPuntoHabilidad>0)Grupo(false,candidatos,libresHab);
            if(pj.NivelNuevaHabilidadBase>0)Grupo(true,ofertas,libresNuevas);
            if(guiarNivel&&!faltaAtributo&&(libresHab>0&&candidatos.Length>0||libresNuevas>0&&ofertas.Length>0))
                TutorialTarget.Vincular(Caja(der,"Opciones de habilidad",63,y,738,Mathf.Min(alto,total)),"tut_personajesatr");
        }
        if(mostrarRamas)DibujarRamasNivel(seleccionRama,579);
        else if(valida&&(faltan>0||sinDestino>0)){
            string aviso=faltan>0?T("Asigna todos los puntos disponibles.","Assign all available points.","Distribua todos os pontos disponíveis.","请分配所有可用点数。")
                :T("Los puntos sin destino se conservan.","Points with no valid option are kept.","Os pontos sem opção serão mantidos.","无可用选项的点数将保留。");
            Texto(der,aviso,65,646,730,36,21,Oro,TextAlignmentOptions.Center);
        }else if(!valida){
            Texto(der,T("Preparando opciones…","Preparing choices…","Preparando opções…","正在准备选项…"),65,646,730,36,21,Suave,TextAlignmentOptions.Center);
        }
        bool listo=valida&&faltan==0;
        var confirmar=Boton(der,T("Confirmar nivel","Confirm level","Confirmar nível","确认升级"),224,714,417,59,Confirmar,
            T("Aplica todas las mejoras elegidas.","Apply all selected upgrades.","Aplica todas as melhorias escolhidas.","应用所选的全部升级。"),false,"Anotar");
        confirmar.GetComponent<Button>().interactable=listo;
        if(guiarNivel){
            if(listo)TutorialTarget.Vincular(confirmar,"tut_personajesatr");
            else if(faltaAtributo)TutorialTarget.Vincular(Caja(der,"Opciones de atributo",64,yAtributo,727,72),"tut_personajesatr");
        }
        if(!listo)confirmar.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
        if(pasosNivel.Count>0||seleccionRama)
            Boton(der,T("Deshacer","Undo","Desfazer","撤销"),660,716,133,53,()=>{
                if(!LibroNivelVigente())return;
                if(seleccionRama){
                    int i=IndiceRamaNivel(seleccionRama.HabilidadRepresentada);
                    if(i>=0){pasosNivel.RemoveAt(i);FocoEspecializacion=4;}else seleccionRama=null;
                }else if(pasosNivel.Count>0)pasosNivel.RemoveAt(pasosNivel.Count-1);
                Contenido();
            });
    }
    void Confirmar(){
        if(!LibroNivelVigente()||Puntos<=0||!PreparacionNivel(ConocidasNivel(),OfertasNivel(),out int faltan,out _)||faltan!=0)return;
        var cambios=new List<string>();
        bool incorporoHabilidad=false;
        menu.loteLibro=true;
        try{
            foreach(var paso in pasosNivel){
                switch(paso.tipo){
                    case TipoPasoNivel.Atributo:menu.SubirAtributo(paso.despues);cambios.Add(Etiqueta(paso.despues-1)+" +1");break;
                    case TipoPasoNivel.Salvacion:menu.SubirTiradaSalvacion(paso.despues);cambios.Add(Etiqueta(7+paso.despues)+" +1");break;
                    case TipoPasoNivel.Aprender:
                        incorporoHabilidad|=paso.boton.AgregarComoHabilidadNueva(false)!=null;
                        cambios.Add(NombreMejora(paso.hab));break;
                    case TipoPasoNivel.Mejorar:
                        var habilidad=paso.hab;
                        paso.boton.SubirHabDeNivel(paso.antes==3?paso.despues:0,habilidad);
                        cambios.Add(NombreMejora(habilidad)+" "+Rango(habilidad.NIVEL));break;
                }
            }
            if(incorporoHabilidad)menu.LimpiarComponentesHab();
        }finally{menu.loteLibro=false;}
        if(cambios.Count>0){
            DiarioPersonal.Anotar(pj,pj.sNombre+T(" afianzó lo aprendido. "," put new lessons into practice. "," consolidou o aprendizado. ","巩固了所学。 ")+string.Join(" · ",cambios));
            Sonar("Ruta");
        }
        Limpiar();actual=Hoja.Registro;Bloquear(false);Pagina();
        menu.ActualizarInfo();esperar=Time.frameCount+1;
    }
    string EstadoBreve(UIEstadoPersonajeCamp e){
        string titulo=LibroUI.Limpiar(e.TextoLibro).Split('\n')[0];
        float horas=e.name switch {
            "camp_herido" or "camp_herida_grave"=>SistemaHeridasCampania.HorasRealesRestantesHerida(pj),
            "camp_moribundo"=>pj.EstaEnCamilla?SistemaHeridasCampania.HorasRealesRestantesHerida(pj):pj.HorasLimiteMoribundo,
            "camp_enfermo"=>pj.ObtenerHorasRestantesEnfermo(),
            "camp_baja_moral" or "camp_alta_moral"=>pj.ObtenerHorasRestantesMoral(),
            "camp_bendecido"=>pj.ObtenerHorasRestantesBendecido(),
            _=>0
        };
        return horas>0 && float.IsFinite(horas)?titulo+" — "+Mathf.CeilToInt(horas)+T(" h"," h"," h"," 小时"):titulo;
    }
    void Cicatrices(Transform padre,float x,float y,float ancho){
        int cantidad=pj.Camp_Cicatrices;
        float paso=Mathf.Min(36,ancho/Mathf.Max(1,cantidad));
        for(int i=0;i<cantidad;i++){
            var marca=Imagen(padre,"Cicatriz",x+i*paso,y,paso,34,null,Color.white,true);
            marca.gameObject.AddComponent<UIEstadoPersonajeCamp>().Representar(UIEstadoPersonajeCamp.TipoEstadoCampania.Cicatrices,pj);
            marca.color=new Color32(255,98,82,255);marca.preserveAspect=true;
        }
    }
    int espacio;
    internal void ElegirEspacio(int tipo){
        if(tipo<1||tipo>4)return;
        int elegido=tipo==4?4+(eq.consumibleACambiar==2?1:0):tipo==3?2+(eq.accesorioACambiar==2?1:0):tipo-1;
        if(elegido==espacio)return;
        espacio=elegido;
        if(actual==Hoja.Inventario)Identidad();
    }
    internal int Espacio=>espacio;
    void EquipoPersonal(){
        var foto=Imagen(izq,"Retrato",105,96,104,102,pj.spRetrato,Color.white);foto.preserveAspect=true;
        EspejoRetratoUI.Aplicar(foto);
        Cicatrices(izq,81,198,158);
        Texto(izq,pj.sNombre,237,104,481,50,35,Marfil,TextAlignmentOptions.MidlineLeft,true);
        Texto(izq,menu.Oficio.ToUpperInvariant()+"  ·  "+Nivel+" "+pj.fNivelActual,239,155,486,32,19,Oro).characterSpacing=3;
        var grupo=menu.listaPersonajes.Where(p=>p&&!p.Camp_Muerto).ToList();
        if(grupo.Count>1)foreach(int dir in new[]{-1,1}){
            Boton(izq,dir<0?"‹":"›",dir<0?53:754,124,46,54,()=>{
                var siguiente=grupo[(grupo.IndexOf(pj)+grupo.Count+dir)%grupo.Count];
                menu.SeleccionarPersonaje(siguiente,null);esperar=Time.frameCount+1;
            });
        }
        Item[] items={pj.itemArma,pj.itemArmadura,pj.Accesorio1,pj.Accesorio2,pj.Consumible1,pj.Consumible2};
        var tipos=new[]{T("Arma","Weapon","Arma","武器"),T("Armadura","Armor","Armadura","护甲"),T("Accesorio","Accessory","Acessório","饰品"),T("Consumible","Consumable","Consumível","消耗品")};
        Action[] quitar={menu.OnRightClickArma,menu.OnRightClickArmadura,menu.OnRightClickAccesorio1,menu.OnRightClickAccesorio2,menu.OnRightClickConsumible1,menu.OnRightClickConsumible2};
        for(int i=0;i<6;i++){
            int j=i,tipo=i<2?i+1:i<4?3:4;
            var it=items[i];var nombre=tipos[tipo-1]+(i<2?"":i%2==0?" I":" II");
            string tip=it?ItemTooltipFormatter.ConstruirTooltip(it,true,null,null,false):null;
            var r=Boton(izq,"",60+i%2*376,240+i/2*156,361,146,()=>{
                if(tipo==3)eq.accesorioACambiar=j-1;
                if(tipo==4)eq.consumibleACambiar=j-3;
                eq.MostrarInventario(tipo);
            },tip);
            var placa=r.GetComponent<Image>();
            if(i==espacio){placa.sprite=Arte("ConsejoFicha");placa.color=Color.white;}
            else placa.color=new Color(.07f,.04f,.02f,.31f);
            r.GetComponent<LibroToque>().baseColor=placa.color;
            Raya(r,0,145,361);
            Texto(r,nombre.ToUpperInvariant(),104,15,241,26,16,Oro).characterSpacing=3;
            if(it){
                Imagen(r,"Objeto",14,36,73,73,it.IconoVisible,Color.white).preserveAspect=true;
                var datosItem=ItemTooltipFormatter.ConstruirTextoInventario(it);
                Texto(r,datosItem.NombreFila,104,41,243,54,23,Marfil,TextAlignmentOptions.MidlineLeft,false,true);
                Texto(r,datosItem.resumen,104,97,242,36,18,Suave,TextAlignmentOptions.MidlineLeft,false,true);
                r.gameObject.AddComponent<LibroQuitarEquipo>().quitar=quitar[j];
            }else Texto(r,"+",15,22,84,94,35,Suave,TextAlignmentOptions.Center);
        }
        if(items[espacio])Boton(izq,T("Quitar","Unequip","Retirar","卸下")+"  ·  "+tipos[espacio<2?espacio:espacio<4?2:3],60,740,291,52,quitar[espacio]);
        VincularVuelta(Boton(izq,"‹ "+Nombres[0],499,740,280,52,()=>Volver()));
    }
}
