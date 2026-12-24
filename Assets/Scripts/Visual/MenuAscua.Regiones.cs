using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class MenuAscua
{
    static readonly string[] Sellos={"Desconocida","Glain","Paso","Nedukazal"};
    static readonly string[] Iconos={"","Sol","Calor","Lluvia","Nieve","Niebla","Fantasma","Aurora","Oscuridad","Masacre","Tormenta","Derrumbe","Almas"};
    static readonly Color[] Acentos={Tinta(0xA7ADC7),Tinta(0xEDBC78),Tinta(0xB4D8F2),Tinta(0xCA8A64)};
    readonly List<CanvasGroup> climas=new();
    readonly Image[] paradas=new Image[4];
    UIManagerContZonas tiempo;
    Image sello, estrella, resplandor;
    TMP_Text titulo, fragmento, cronica, pronostico, detalle, alerta, bloqueo, primero, segundo;
    RectTransform hoja, info, partida, confirmar, leyendaPreviewZona;
    TMP_Dropdown protector;
    RectTransform rotuloProtector, filaProtector, ayudaProtector;
    Button repetir;
    Transform origenHoja;
    bool eligiendoProtector,alinearProtector;
    Vector2 cursorAlElegirProtector;
    readonly List<(CanvasGroup grupo,bool anterior)> bloqueadosProtector=new();
    readonly List<Button> botonesRegion=new();
    readonly List<PrePartidaTooltip> ayudasRegion=new();
    CanvasGroup fichaAyuda;
    Image simboloAyuda;
    readonly List<(Image icono,PrePartidaTooltip foco)> dibujosClima=new();
    TMP_Text nombreAyuda, cuerpoAyuda, datoAyuda;
    PrePartidaTooltip ayudaActiva;
    bool ayudaSuperior;
    int idZona=-1, idiomaZona=-1, sentido;
    float cambio, origen, destino;
    bool pasando;
    const float EscalaAyudasViaje=.7f;
    const float Eje=309;
    const float AltoRuta=277;

    TMP_Text Leyenda(string nombre,float y,string es,string en,string pt,string zh)
    {
        var t=Texto(panel,nombre,Eje,y-450,526,34,18,Oro,SC,TextAlignmentOptions.Center,Izquierda);
        t.characterSpacing=13;
        Idiomas(t,es,en,pt,zh);
        return t;
    }

    void CrearRegiones()
    {
        previa.VistaAscua=this;
        var cont=R(previa.transform);
        Extender(cont);Extender(panel);
        cont.Find("FondoPrepartida").gameObject.SetActive(false);
        panel.GetComponent<Image>().enabled=false;
        foreach(Transform t in panel)
        {
            if(t.name=="Separador"||t.name=="Separador 2"||t.name=="panelfondoDesc"||
               t.name=="txtPuntoPartida"||t.name=="txtPresagiosTitulo"||t.name=="ImPresagio")
                t.gameObject.SetActive(false);
        }
        SombraLectura(panel,true);
        var volver=Caja(panel.Find("Cerrar"),118,53,156,56,Vector2.up);
        OcultarHijos(volver);
        Control(volver,cierre);
        Arte(volver,"Navegacion",-47,0,44,19,Oro).rectTransform.localScale=new Vector3(-1,1,1);
        Idiomas(Texto(volver,"Volver",26,0,94,40,23,Marfil,Relato),"Volver","Back","Voltar","返回");
        CrearMarcadores();
        sello=Arte(panel,"Glain",Eje,-331,85,85,Brasa,Izquierda);
        for(int i=-1;i<=1;i+=2)
            Arte(panel,"Linea",Eje+134*i,-331,154,1.4f,Alfa(Oro,.88f),Izquierda).rectTransform.localScale=new Vector3(-i,1,1);
        Leyenda("Partida",181,"PUNTO DE PARTIDA","STARTING POINT","PONTO DE PARTIDA","出发地");
        titulo=panel.Find("txtNombreZona").GetComponent<TMP_Text>();
        Fila(titulo.transform,Eje,222,544,71);
        Estilo(titulo,51,Claro);
        CrearRuta();

        cronica=panel.Find("txtDescZona").GetComponent<TMP_Text>();
        cronica.gameObject.SetActive(false);
        fragmento=Texto(panel,"Relato",Eje,-94,456,121,25,Marfil,Relato,TextAlignmentOptions.Center,Izquierda);
        Estilo(fragmento,25,Marfil,Relato,TextAlignmentOptions.Center,true);
        fragmento.lineSpacing=-5;
        CrearMecanica();

        pronostico=Leyenda("Clima",494,"CLIMA","WEATHER","CLIMA","天气");
        tiempo=panel.Find("contClimas").GetComponent<UIManagerContZonas>();
        Fila(tiempo.transform,Eje,546,518,85);
        if(tiempo.TryGetComponent<LayoutGroup>(out var grupo))grupo.enabled=false;
        CrearPresagios();
        CrearProtector();
        CrearBotonPartida();
        bloqueo=panel.Find("DisclaimerZona").GetComponent<TMP_Text>();
        Fila(bloqueo.transform,Eje,790,500,64);
        Estilo(bloqueo,23,Marfil,Relato);
        bloqueo.raycastTarget=false;
        // El aviso ocupa el lugar de Partir, pero no parece un botón deshabilitado.
        leyendaPreviewZona=Fila(Nuevo(panel,"Placa vista previa de región"),Eje,790,422,65);
        var placaPreview=Pintar(leyendaPreviewZona,null,Tinta(0x16110D,.91f));
        placaPreview.raycastTarget=false;
        Arte(leyendaPreviewZona,"Linea",0,31,378,1.2f,Alfa(Oro,.68f));
        var tituloPreview=Texto(leyendaPreviewZona,"Tipo de acceso",0,-15,374,26,18,Oro,SC);
        tituloPreview.characterSpacing=7;
        tituloPreview.raycastTarget=false;
        Idiomas(tituloPreview,"VISTA PREVIA","PREVIEW","PRÉVIA","区域预览");
        leyendaPreviewZona.SetSiblingIndex(bloqueo.transform.GetSiblingIndex());
        leyendaPreviewZona.gameObject.SetActive(false);
        CrearHoja();
        DecorarConfirmacion();
        CrearPanelEstandarte();
        AnimarVentana(hoja);
        AnimarVentana(confirmar);
        var tooltip=panel.Find("Tooltip");
        tooltip.SetAsLastSibling();
        tooltip.gameObject.SetActive(false);
        var textoTooltip=tooltip.GetComponentInChildren<TMP_Text>(true);
        Caja(tooltip,0,0,417,182);
        Pintar(tooltip,null,Tinta(0x100E0B,.98f));
        Borde(R(tooltip));
        if(textoTooltip)
        {
            Caja(textoTooltip.transform,0,0,378,148);
            Estilo(textoTooltip,21,Marfil,Relato,TextAlignmentOptions.Center,true);
        }
        CrearFichaAyuda();
        CrearGuiaRegion();
        info.SetAsLastSibling();
        hoja.SetAsLastSibling();
        confirmar.SetAsLastSibling();
    }

    void CrearBotonPartida()
    {
        partida=Fila(panel.Find("btnNuevazona"),Eje,790,425,88);
        Control(partida,pulso);
        var placa=Arte(partida,"Partir",0,0,420,84,Color.white);
        placa.color=Tinta(0xF2E3D0);
        var izq=Arte(placa.transform,"Destello",-160,0,25,25,Color.clear);
        var der=Arte(placa.transform,"Destello",160,0,25,25,Color.clear);
        var empezar=partida.Find("txtComenzar").GetComponent<TMP_Text>();
        empezar.transform.SetAsLastSibling();
        Caja(empezar.transform,0,-1,238,49);
        Estilo(empezar,26,Claro);
        // La entrada de la región controla el alfa del grupo. El foco sólo anima el arte.
        partida.GetComponent<FocoAscua>().cambiar=valor=>{
            float a=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.86f,1,valor));
            izq.color=der.color=Alfa(Claro,a);
            placa.color=Color.Lerp(Tinta(0xF2E3D0),Color.white,a);
            placa.rectTransform.localScale=Vector3.one*(1+.014f*a);
            empezar.color=Color.Lerp(Claro,Color.white,a);
        };
    }

    void CrearFichaAyuda()
    {
        // Los indicadores abren debajo de la cabecera. Las otras ayudas quedan al lado de la columna.
        var ficha=Fila(Nuevo(panel,"Ayuda Ascua"),812,546,446,160);
        fichaAyuda=Grupo(ficha);
        fichaAyuda.alpha=0;
        fichaAyuda.interactable=fichaAyuda.blocksRaycasts=false;
        Pintar(ficha,null,Tinta(0x100E0B,.97f));
        var arriba=new Vector2(.5f,1);
        Arte(ficha,"Luz",-112,34,294,107,Tinta(0xBD6921,.16f),arriba);
        Arte(ficha,null,0,0,446,1.5f,Oro,arriba);
        Arte(ficha,null,0,0,446,1.5f,Alfa(Oro,.7f),new Vector2(.5f,0));
        simboloAyuda=Arte(ficha,"Sol",-180,39,38,38,Oro,arriba);
        nombreAyuda=Texto(ficha,"Título de ayuda",-13,39,264,48,28,Claro,SC,TextAlignmentOptions.Left,arriba);
        datoAyuda=Texto(ficha,"Dato",158,39,73,48,27,Brasa,Datos,TextAlignmentOptions.Right,arriba);
        Arte(ficha,"Separador",0,75,391,20,Oro,arriba);
        cuerpoAyuda=Texto(ficha,"Explicación",0,94,390,1,24,Marfil,Relato,TextAlignmentOptions.TopLeft,arriba);
        cuerpoAyuda.rectTransform.pivot=arriba;
        cuerpoAyuda.textWrappingMode=TextWrappingModes.Normal;
        cuerpoAyuda.lineSpacing=5;
        float progreso=0, ultimoTamano=0;
        animaciones.Add(dt=>{
            bool activo=ayudaActiva && ayudaActiva.isActiveAndEnabled && panel.gameObject.activeInHierarchy && !EditandoEstandarte &&
                !hoja.gameObject.activeSelf && !confirmar.gameObject.activeSelf;
            if(!activo && progreso==0)return;
            if(activo && ultimoTamano!=cuerpoAyuda.fontSizeMax)
            {
                ultimoTamano=cuerpoAyuda.fontSizeMax;
                AjustarFichaAyuda();
            }
            progreso=Mathf.MoveTowards(progreso,activo?1:0,dt*(activo?6:10));
            float a=Curva(progreso);
            fichaAyuda.alpha=a;
            if(!PosicionarFichaProtector(ficha)) ficha.anchoredPosition=ayudaSuperior ?
                new Vector2(-261,-85-ficha.rect.height*ficha.localScale.y/(2*U)-9*(1-a))*U :
                new Vector2(589+223*ficha.localScale.x-14*(1-a),-96)*U;
        });
    }

    void MostrarAyuda(PrePartidaTooltip origen,bool visible,string nombre,string icono,string texto,bool superior,float escala=1)
    {
        if(!PrepararAyuda(origen,visible,superior,false,escala))return;
        simboloAyuda.sprite=Pieza(icono);
        simboloAyuda.color=Oro;
        nombreAyuda.text=nombre;
        datoAyuda.text="";
        cuerpoAyuda.text=(texto??string.Empty).Trim();
        AjustarFichaAyuda();
    }

    bool PrepararAyuda(PrePartidaTooltip origen,bool visible,bool superior,bool clima,float escala=1)
    {
        if(!visible)
        {
            if(ayudaActiva==origen)ayudaActiva=null;
            return false;
        }
        ayudaActiva=origen;
        anclaProtectorFicha=null;
        ayudaSuperior=superior;
        var r=R(fichaAyuda.transform);
        r.anchorMin=r.anchorMax=superior?Superior:Izquierda;
        r.localScale=Vector3.one*(escala*EscalaAyudasViaje);
        Caja(nombreAyuda.transform,clima?-13:25,39,clima?264:340,48,new Vector2(.5f,1));
        return true;
    }

    void MostrarClima(PrePartidaTooltip origen,bool visible)
    {
        if(!PrepararAyuda(origen,visible,false,true))return;
        var imagen=origen.GetComponent<Image>();
        simboloAyuda.sprite=imagen.sprite;
        simboloAyuda.color=datoAyuda.color=Acentos[idZona];
        datoAyuda.text=origen.GetComponentInChildren<TMP_Text>(true).text;

        // Conservar los efectos y los climas aún desconocidos tal como los entrega el catálogo.
        string texto=origen.ObtenerTextoActual() ?? "";
        int corte=texto.IndexOfAny(new[]{':','：'});
        nombreAyuda.text=corte>0?texto.Substring(0,corte):pronostico.text;
        string cuerpo=texto.Substring(corte+1).Trim();
        cuerpo=Regex.Replace(cuerpo,@"[,，]\s*(?=[+-]\d)","\n");
        cuerpo=Regex.Replace(cuerpo,@"([.。])\s*(?=\S)","$1\n");
        cuerpoAyuda.text=Regex.Replace(cuerpo,@"[+-]\d+%?","<color=#FFDFA3>$0</color>");
        AjustarFichaAyuda();
    }

    void AjustarFichaAyuda()
    {
        float alto=cuerpoAyuda.GetPreferredValues(cuerpoAyuda.text,390*U,0).y/U;
        alto=Mathf.Clamp(alto,30,448);
        cuerpoAyuda.rectTransform.sizeDelta=new Vector2(390,alto+3)*U;
        R(fichaAyuda.transform).sizeDelta=new Vector2(446,alto+121)*U;
    }

    void CrearMarcadores()
    {
        var datos=new[]{"esferaCorr","imAlerta","imSalvamento"};
        var valores=new[]{"txtcorr","valorAlerta","valorSalv"};
        var ayudaAlerta=panel.Find("imAlerta").GetComponent<PrePartidaTooltip>();
        for(int i=0;i<3;i++)
        {
            var caja=Caja(panel.Find(datos[i]),new[]{-535,-315,-115}[i],52,i==0?224:184,50,Superior);
            var im=caja.GetComponent<Image>();
            im.enabled=false;
            SilenciarEntrada(caja);
            var simbolo=new[]{"Corrupt","Alerta","Rescates"}[i];
            Arte(caja,simbolo,i==0?-94:-74,0,31,31,Oro);
            if(i==0)
            {
                var viejo=caja.Find("WidgetCorrupcion");
                Caja(viejo,0,0,224,50);
                Pintar(viejo,null,Color.clear,true);
            }
            else
            {
                caja.Find(i==1?"txtAlerta":"txtSalv").gameObject.SetActive(false);
                Pintar(caja,null,Color.clear,true);
                Arte(caja,null,-101,0,5,5,Oro).transform.localRotation=Quaternion.Euler(0,0,45);
            }
            var etiqueta=Texto(caja,"Indicador",-2,0,i==0?146:109,48,28,Marfil,Relato);
            switch(i)
            {
                case 0: Idiomas(etiqueta,"Corrupción","Corruption","Corrupção","腐化");break;
                case 1: Idiomas(etiqueta,"Alerta","Alert","Alerta","警戒");break;
                case 2: Idiomas(etiqueta,"Rescates","Rescues","Resgates","救援");break;
            }
            var ayudas=caja.GetComponentsInChildren<PrePartidaTooltip>(true);
            // Rescates heredó una segunda descripción de Alerta al duplicar el control.
            foreach(var ayuda in ayudas)
            {
                if(i==2 && ayudaAlerta && ayuda.ClaveOriginal==ayudaAlerta.ClaveOriginal)
                {
                    ayuda.enabled=false;
                    continue;
                }
                ayuda.VistaPersonalizada=(origen,visible)=>
                    MostrarAyuda(origen,visible,etiqueta.text,simbolo,origen.ObtenerTextoActual(),true);
            }
            var valor=caja.Find(valores[i]).GetComponent<TMP_Text>();
            Caja(valor.transform,i==0?92:72,0,39,48);
            Estilo(valor,30,Brasa,Datos);
            if(i==1) alerta=valor;
        }
    }

    void CrearRuta()
    {
        var izq=Fila(panel.Find("FlechaZonaIizq"),Eje-158,AltoRuta,112,51);
        var der=Fila(panel.Find("FlechaZonaDer"),Eje+158,AltoRuta,112,51);
        foreach(var r in new[]{izq,der})
        {
            Control(r,null);
            var flecha=Arte(r,"Navegacion",0,0,98,31,Oro);
            int lado=r==izq?-1:1;
            flecha.rectTransform.localScale=new Vector3(lado,1,1);
            var estado=r.GetComponent<FocoAscua>();
            estado.cambiar=a=>{
                float t=Mathf.InverseLerp(.83f,1,a);
                flecha.color=Color.Lerp(Oro,Claro,t);
                flecha.rectTransform.anchoredPosition=new Vector2(lado*t*6*U,0);
            };
        }
        var rutaUI=Fila(Nuevo(panel,"Ruta"),Eje,AltoRuta,192,53);
        Arte(rutaUI,null,0,0,144,1.25f,Alfa(Oro,.59f));
        for(int i=0;i<4;i++)
        {
            int id=(i+1)%4;
            var parada=Caja(Nuevo(rutaUI,"Destino "+id),i*48-72,0,47,48);
            Control(parada,null).onClick.AddListener(()=>{
                if(!CinematicaInicio.EnCurso && id!=previa.ZonaSeleccionada)previa.SeleccionarZona(id);
            });
            paradas[i]=Arte(parada,null,0,0,10,10,Tostado);
            paradas[i].rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        aguja=Caja(Nuevo(rutaUI,"Marca"),-72,0,42,42);
        resplandor=Arte(aguja,"Luz",0,0,71,56,Brasa);
        estrella=Arte(aguja,"Foco",0,0,42,42,Claro);
    }

    TMP_Text rotuloMecanica, tituloMecanica;
    Image iconoMecanica, insigniaMecanica, subrayadoMecanica;

    // Mantener el contenido del catálogo. En el bosque la primera línea ya es el título.
    internal static string PresentarReglas(string texto,int zona,bool conocidas)
    {
        if(zona==PrePartidaManager.ZonaBosqueArdiente && conocidas)
        {
            int salto=texto.IndexOf("\n\n",System.StringComparison.Ordinal);
            if(salto>0)texto=texto.Substring(salto+2);
            return texto.Replace("<b>","<color=#F8B38B><b>").Replace("</b>","</b></color>");
        }
        return texto.Replace("#8b5cf6","#C4A0E8").Replace("#ff4d4d","#FA9272")
            .Replace("#77c7ff","#A9CDDE").Replace("#b98cff","#D6BAE6").Replace("#b44a4a","#F0B080");
    }

    void ActualizarMecanica()
    {
        bool conocidas=previa.ZonaMecanicasConocidas(idZona);
        var (nombre,arte,color)=idZona switch
        {
            1=>(L("Incendios","Wildfires","Incêndios","野火"),"Almas",Tinta(0xF67554)),
            2=>(L("Rituales Kale’Tav","Kale’Tav rituals","Rituais Kale’Tav","凯尔塔夫仪式"),"AscuaRitual",Tinta(0xD2B7F2)),
            3=>(L("Oscuridad","Darkness","Escuridão","黑暗"),"Oscuridad",Tinta(0xE6AE86)),
            _=>("","Desconocida",Oro)
        };
        if(!conocidas)
            (nombre,arte,color)=(L("Mecánica desconocida","Unknown mechanic","Mecânica desconhecida","未知机制"),"Desconocida",Oro);
        rotuloMecanica.text=tituloMecanica.text=nombre;
        rotuloMecanica.color=iconoMecanica.color=insigniaMecanica.color=color;
        iconoMecanica.sprite=insigniaMecanica.sprite=arte=="AscuaRitual"?LibroUI.Arte(arte):Pieza(arte);
        if(idZona==1 && conocidas)
            tituloMecanica.text=FichaIncendiosBosque.Localizar(Idioma)[0];
        float ancho=Mathf.Clamp(rotuloMecanica.GetPreferredValues(nombre).x/U+8,58,228);
        Caja(rotuloMecanica.transform,18,0,ancho,37);
        Caja(iconoMecanica.transform,-ancho*.5f-5,0,26,26);
        info.sizeDelta=new Vector2(ancho+59,44)*U;
        subrayadoMecanica.color=Alfa(color,.55f);
        subrayadoMecanica.rectTransform.sizeDelta=new Vector2(ancho+39,1.4f)*U;
    }

    void CrearMecanica()
    {
        info=Fila(panel.Find("infoZona"),Eje,435,254,44);
        Control(info,null);
        iconoMecanica=Arte(info,"Almas",-60,0,26,26,Oro);
        rotuloMecanica=Texto(info,"Mecánica",18,0,198,37,23,Brasa,Relato);
        subrayadoMecanica=Arte(info,"Linea",0,18,158,1.4f,Oro);
        Grupo(info).alpha=1;
        info.GetComponent<FocoAscua>().cambiar=valor=>{
            float a=Mathf.InverseLerp(.86f,1,valor);
            iconoMecanica.rectTransform.localScale=Vector3.one*(1+.08f*a);
            rotuloMecanica.color=Color.Lerp(iconoMecanica.color,Claro,.33f*a);
            subrayadoMecanica.color=Alfa(iconoMecanica.color,.44f+.42f*a);
        };

        // El EventTrigger de prepartida controla la visibilidad y entrega las reglas
        // localizadas. La ficha completa queda fuera del área sensible del disparador.
        const float ancho=560, columna=498;
        const float escalaMecanica=.85f*EscalaAyudasViaje*1.10f;
        var fondo=Caja(info.Find("FondoInfoZona"),0,0,ancho,300);
        fondo.localScale=Vector3.one*escalaMecanica;
        Pintar(fondo,null,Tinta(0x130F0C,.985f));
        var ficha=Grupo(fondo);
        ficha.blocksRaycasts=ficha.interactable=false;
        var arriba=new Vector2(.5f,1);
        Arte(fondo,null,0,0,ancho,1.5f,Oro,arriba);
        Arte(fondo,null,0,0,ancho,1.5f,Alfa(Oro,.72f),new Vector2(.5f,0));
        insigniaMecanica=Arte(fondo,"Almas",-231,39,34,34,Oro,arriba);
        tituloMecanica=Texto(fondo,"Título",27,39,439,48,30,Claro,SC,TextAlignmentOptions.Left,arriba);
        Arte(fondo,"Separador",0,75,columna,20,Oro,arriba);
        var contenido=info.Find("txtDescZona (1)").GetComponent<TMP_Text>();
        contenido.transform.SetParent(fondo,false);
        Caja(contenido.transform,0,94,columna,1,arriba);
        contenido.rectTransform.pivot=arriba;
        Estilo(contenido,22,Marfil,Relato,TextAlignmentOptions.TopLeft,true);
        contenido.lineSpacing=3;
        string ultimo=null;
        float edad=0, ultimoTamano=0;
        animaciones.Add(dt=>{
            if(!fondo.gameObject.activeInHierarchy){edad=0;return;}
            if(ultimo!=contenido.text || ultimoTamano!=contenido.fontSizeMax)
            {
                ultimo=contenido.text;
                ultimoTamano=contenido.fontSizeMax;
                float alto=Mathf.Clamp(contenido.GetPreferredValues(ultimo,columna*U,0).y/U+5,36,572);
                contenido.rectTransform.sizeDelta=new Vector2(columna,alto)*U;
                fondo.sizeDelta=new Vector2(ancho,alto+122)*U;
            }
            edad+=dt;
            ficha.alpha=Curva(edad/.18f);
            // Anclar a la derecha de la columna, aunque se desplace el botón por la cinemática.
            fondo.anchoredPosition=new Vector2((584+ancho*escalaMecanica*.5f+7*(1-ficha.alpha))*U-info.anchoredPosition.x,0);
        });
    }

    internal void ColocarRepeticion(Button b,bool visible)
    {
        info.anchoredPosition=new Vector2(Eje-(visible?22:0),15)*U;
        if(!b)return;
        if(repetir!=b)
        {
            repetir=b;
            Control(b.transform,pulso);
            var icon=Arte(b.transform,null,0,0,26,26,Brasa);
            icon.sprite=Resources.Load<Sprite>("Imagenes/ClaquetaZona");
            icon.preserveAspect=true;
        }
        Fila(b.transform,Eje+133,435,43,42);
        b.gameObject.SetActive(visible);
    }

    void CrearProtector()
    {
        var rol=Leyenda("Protector",657,"PROTECTOR DE LA CARAVANA","CARAVAN PROTECTOR","PROTETOR DA CARAVANA","商队守护者");
        var lider=Fila(panel.Find("ImLider"),Eje,707,440,54);
        var superficie=Pintar(lider,null,Color.clear);
        var fila=lider.gameObject.AddComponent<FilaProtectorAscua>();
        // El manager conserva el índice y traduce los nombres al cambiar de idioma.
        // Sólo los medallones son controles visibles y navegables.
        protector=lider.GetComponentInChildren<TMP_Dropdown>(true);
        OcultarHijos(lider);
        var ayuda=Fila(panel.Find("ImLider - aparatada para tooltip"),Eje,657,342,32);
        rotuloProtector=rol.rectTransform;
        filaProtector=lider;
        ayudaProtector=ayuda;
        Pintar(ayuda,null,Color.clear,true);
        SilenciarEntrada(ayuda);
        var focoAyuda=ayuda.GetComponent<Selectable>() ?? ayuda.gameObject.AddComponent<Selectable>();
        focoAyuda.transition=Selectable.Transition.None;
        focoAyuda.targetGraphic=ayuda.GetComponent<Image>();
        var ayudaRol=ayuda.GetComponent<PrePartidaTooltip>();
        VincularAyudaDeFoco(ayuda,(origen,visible)=>{
            MostrarAyuda(origen,visible,rol.text,"Custodio",origen.ObtenerTextoActual(),false,.8f);
            if(visible && ayudaActiva==origen)anclaProtectorFicha=ayuda;
        });

        Color[] tonos={Brasa,Tinta(0xACCEE0),Tinta(0xB5CD93),Tinta(0xFFD57D),
            Tinta(0xD3A9DF),Tinta(0x80D3CD),Tinta(0xF39A87),Tinta(0xE0B58E)};
        const int clases=PrePartidaManager.ClaseMaximaLider;
        var medallones=new System.Action[clases+1];
        float avance=0, apertura=0;
        int ultimaEleccion=-1;
        // El padre cubre los huecos mientras se despliega. En reposo sólo recibe
        // el puntero el medallón elegido, que conserva su posición en el centro.
        animaciones.Add(dt=>{
            bool visible=lider.gameObject.activeInHierarchy && !hoja.gameObject.activeSelf && !confirmar.gameObject.activeSelf;
            bool abrir=visible && (eligiendoProtector || (!EntradaMando.ModoMandoActivo && (fila.dentro || fila.foco)));
            superficie.raycastTarget=abrir;
            float siguiente=visible?Mathf.MoveTowards(avance,abrir?1:0,dt/(abrir?.22f:.18f)):0;
            if(alinearProtector && (siguiente==(eligiendoProtector?1f:0f)))
            {
                alinearProtector=false;
                if(visible && (EntradaMando.PosicionCursor-cursorAlElegirProtector).sqrMagnitude<=4)
                    AtajoBotonMando.Enfocar(filaProtector.Find("Protector "+protector.value));
            }
            if(siguiente==avance && ultimaEleccion==protector.value)return;
            avance=siguiente;
            apertura=Mathf.SmoothStep(0,1,avance);
            ultimaEleccion=protector.value;
            foreach(var actualizar in medallones)actualizar();
        });
        for(int i=0;i<=clases;i++)
        {
            int id=i==clases?PrePartidaManager.ClaseAleatoria:i+1;
            float destino=(i-clases*.5f)*54*U;
            var r=Caja(Nuevo(lider,"Protector "+id),0,0,53,54);
            r.gameObject.AddComponent<FocoProtectorAscua>().fila=fila;
            var b=Control(r,pulso);
            var orla=Arte(r,null,0,0,48,48,Color.white);
            orla.sprite=LibroUI.Arte("AscuaOrla");
            var marca=Arte(orla.transform,null,0,0,48,48,Color.white);
            marca.sprite=LibroUI.Arte("AscuaElegido");
            var emblema=Arte(orla.transform,null,0,0,28,28,tonos[id]);
            emblema.sprite=LibroUI.Arte("AscuaRol"+id);
            var g=Grupo(r);
            g.alpha=1;
            var consejo=r.gameObject.AddComponent<PrePartidaTooltip>();
            consejo.VistaPersonalizada=(origen,visible)=>{
                if(!PrepararAyuda(origen,visible,false,false,.8f))return;
                anclaProtectorFicha=lider;
                simboloAyuda.sprite=emblema.sprite;
                simboloAyuda.color=tonos[id];
                nombreAyuda.text=id<protector.options.Count?protector.options[id].text:rol.text;
                datoAyuda.text="";
                cuerpoAyuda.text=ayudaRol.ObtenerTextoActual().Trim();
                AjustarFichaAyuda();
            };
            float sobre=0;
            void Actualizar()
            {
                bool elegido=protector.value==id;
                marca.enabled=elegido;
                emblema.color=Color.Lerp(tonos[id],Claro,sobre*.54f);
                orla.rectTransform.localScale=Vector3.one*(1+(elegido?.055f:0)+.056f*sobre);
                r.anchoredPosition=Vector2.right*(destino*apertura);
                g.alpha=elegido?1:Mathf.Lerp(.94f,1,sobre)*apertura;
                g.interactable=elegido || avance==1;
                g.blocksRaycasts=avance==1 || (avance==0 && elegido);
            }
            r.GetComponent<FocoAscua>().cambiar=v=>{
                sobre=Mathf.InverseLerp(.86f,1,v);
                Actualizar();
            };
            b.onClick.AddListener(()=>{
                if(EntradaMando.ModoMandoActivo && !eligiendoProtector)
                {
                    foreach(Transform h in panel)
                    {
                        if(h==filaProtector || h.name=="Cerrar")continue;
                        var grupo=Grupo(h);
                        bloqueadosProtector.Add((grupo,grupo.interactable));
                        grupo.interactable=false;
                    }
                    eligiendoProtector=true;
                    alinearProtector=true;
                    cursorAlElegirProtector=EntradaMando.PosicionCursor;
                    return;
                }
                protector.value=id;
                CerrarProtector();
            });
            medallones[i]=Actualizar;
            Actualizar();
        }
    }

    internal bool CerrarProtector()
    {
        if(!eligiendoProtector)return false;
        eligiendoProtector=false;
        foreach(var (grupo,anterior) in bloqueadosProtector)if(grupo)grupo.interactable=anterior;
        bloqueadosProtector.Clear();
        alinearProtector=true;
        cursorAlElegirProtector=EntradaMando.PosicionCursor;
        return true;
    }

    void DecorarConfirmacion()
    {
        confirmar=R(panel.Find("ConfirmarSobreescribir"));
        Extender(confirmar); Pintar(confirmar,null,Tinta(0x050505,.78f),true);
        var cuadro=Caja(confirmar.Find("Panel"),0,0,700,409);
        Pintar(cuadro,null,Tinta(0x17120D));
        Borde(cuadro);
        var mensaje=confirmar.Find("Text (TMP)").GetComponent<TMP_Text>();
        Caja(mensaje.transform,0,-51,617,214);
        Estilo(mensaje,28,Marfil,Relato,TextAlignmentOptions.Center,true);
        Arte(cuadro,"Separador",0,64,339,26,Oro);
        foreach(string n in new[]{"bt_no","bt_si"})
        {
            var r=Caja(confirmar.Find(n),n=="bt_no"?-148:148,128,256,64);
            var boton=Control(r,n=="bt_no"?cierre:pulso);
            // Al copiar este diálogo en la escena quedaron acciones de la pantalla de salida.
            for(int i=0;i<boton.onClick.GetPersistentEventCount();i++)
                if(boton.onClick.GetPersistentMethodName(i) is "noSalir" or "OnSalir")
                    boton.onClick.SetPersistentListenerState(i,UnityEngine.Events.UnityEventCallState.Off);
            var etiqueta=boton.GetComponentInChildren<TMP_Text>(true);
            Caja(etiqueta.transform,0,0,246,62);
            Estilo(etiqueta,28,n=="bt_no"?Marfil:Brasa);
            Reducir(r);
        }
        Reducir(cuadro);
        Reducir(mensaje.rectTransform);

        // Preservar el velo a pantalla completa y la jerarquía de los atajos de mando.
        static void Reducir(RectTransform r)
        {
            r.anchoredPosition*=.75f;
            r.localScale=Vector3.one*.75f;
        }
    }

    static void Borde(RectTransform rect)
    {
        // El borde acompaña el tamaño de la confirmación, con un margen fijo de 8.
        foreach(int i in new[]{0,1})
        {
            float margen=i==0?8:-8;
            var h=Plano(rect,0,-margen,-16,1.4f,Alfa(Oro,.68f)).rectTransform;
            h.anchorMin=new Vector2(0,i); h.anchorMax=new Vector2(1,i);
            var v=Plano(rect,margen,0,1.4f,-16,Alfa(Oro,.68f)).rectTransform;
            v.anchorMin=new Vector2(i,0); v.anchorMax=new Vector2(i,1);
        }
    }

    void CrearHoja()
    {
        hoja=Nuevo(panel,"Crónica Ascua");
        Extender(hoja);
        var fondo=hoja.gameObject.AddComponent<Image>();
        fondo.color=Tinta(0x050505,.76f);
        var cuadro=Caja(Nuevo(hoja,"Lectura"),0,0,760,570);
        Pintar(cuadro,null,Tinta(0x15110D),true);
        Borde(cuadro);
        Arte(cuadro,"Separador",0,-161,343,28,Oro);
        Texto(cuadro,"Título",0,-210,689,72,41,Brasa);
        detalle=Texto(cuadro,"Descripción",0,12,639,302,25,Marfil,Relato);
        Estilo(detalle,25,Marfil,Relato,TextAlignmentOptions.Center,true);
        var volver=Control(Caja(Nuevo(hoja,"Cerrar"),0,214,245,66),cierre);
        volver.onClick.AddListener(()=>CerrarHoja());
        Idiomas(Texto(volver.transform,"Atrás",0,0,232,56,27,Brasa),"Volver","Back","Voltar","返回");
        hoja.gameObject.SetActive(false);
    }

    void AbrirHoja(Transform origen,string nombre,string cuerpo)
    {
        if(string.IsNullOrEmpty(cuerpo))return;
        hoja.Find("Lectura/Título").GetComponent<TMP_Text>().text=nombre;
        detalle.text=cuerpo;
        origenHoja=origen;
        hoja.gameObject.SetActive(true);
        Aislar(true);
        EnfocarMenu(hoja.Find("Cerrar"));
    }

    void Aislar(bool activa)
    {
        foreach(Transform h in panel)
            if(h!=hoja && h!=confirmar && (h.TryGetComponent<Selectable>(out _) || h==protector.transform.parent || h.name=="Ruta" || (editarEstandarte && h==editarEstandarte.transform.parent)))
                Grupo(h).interactable=!activa;
    }

    internal bool CerrarHoja()
    {
        if(!hoja || !hoja.gameObject.activeSelf)return false;
        hoja.gameObject.SetActive(false);
        Aislar(false);
        EnfocarMenu(origenHoja);
        origenHoja=null;
        return true;
    }

    static string Resumen(int id) => id switch
    {
        1=>L("El fuego devoró gran parte del bosque de Glain. Entre los troncos quemados aún acechan sus antiguos guardianes, consumidos por la furia del Aliento Negro.",
             "Fire devoured much of Glain Forest. Its ancient guardians still lurk among the charred trunks, consumed by the fury of the Black Breath.",
             "O fogo devorou grande parte da floresta de Glain. Entre os troncos queimados ainda espreitam os antigos guardiões, consumidos pela fúria do Sopro Negro.",
             "烈火吞噬了格莱因森林的大半。焦黑的树干间，古老的守护者仍在潜伏，黑息的狂怒已将它们吞没。"),
        2=>L("Un único desfiladero cruza las Montañas Cruzadas. Más allá de la nieve, los tambores de los Kale’Tav anuncian la llegada de la caravana.",
             "A single pass leads through the mountains. Beyond the snow, the drums of the Kale’Tav announce the caravan’s arrival.",
             "Um único desfiladeiro cruza as Montanhas Cruzadas. Além da neve, os tambores dos Kale’Tav anunciam a chegada da caravana.",
             "只有一条山道能穿过群山。风雪彼端，卡莱塔夫的战鼓宣告着商队的到来。"),
        3=>L("Tras el viejo portal de piedra yace un reino bajo la montaña. La única ruta al otro lado atraviesa sus galerías, ahora en manos de criaturas desconocidas.",
             "Beyond the old stone gate lies a kingdom beneath the mountain. The only path through its halls is now in the hands of unknown creatures.",
             "Atrás do antigo portal de pedra existe um reino sob a montanha. A única rota atravessa suas galerias, agora nas mãos de criaturas desconhecidas.",
             "古老的石门后是山下的王国。通往山另一侧的唯一道路穿过它的长廊，如今那里已被未知生物占据。"),
        _=>L("Ninguna caravana ha traído noticias de estas tierras.","No caravan has brought word from these lands.",
             "Nenhuma caravana trouxe notícias destas terras.","尚无商队带回这片土地的消息。")
    };

    void RefrescarRegion()
    {
        int anterior=idZona;
        idZona=previa.ZonaSeleccionada;
        int indice=(idZona+3)%4;
        int paso=(indice-(anterior+3)%4+4)%4;
        sentido=paso==3?-1:1;
        cambio=Time.unscaledTime;
        origen=aguja.anchoredPosition.x;
        destino=(indice*48-72)*U;
        if(idiomaZona<0||anterior==idZona)origen=destino;
        else Sonar(ruta);
        idiomaZona=idioma;
        Color acento=Acentos[idZona];
        titulo.color=Claro;
        sello.sprite=Pieza(Sellos[idZona]);
        sello.color=estrella.color=acento;
        resplandor.color=Alfa(acento,.37f);
        for(int i=0;i<4;i++)paradas[i].enabled=i!=indice;
        fragmento.text=Resumen(idZona).Replace("Aliento Negro","Aliento\u00a0Negro");
        info.gameObject.SetActive(idZona!=0);
        ActualizarMecanica();
        pronostico.gameObject.SetActive(idZona!=0);
        // El bloque derecho no depende de la altura de los datos de región.
        bool soloVistaPrevia=(idZona is PrePartidaManager.ZonaPasoVientoHelado or PrePartidaManager.ZonaNedukazal)
            && !partida.gameObject.activeSelf;
        leyendaPreviewZona.gameObject.SetActive(soloVistaPrevia);
        Fila(bloqueo.transform,Eje,soloVistaPrevia?803:790,394,36);
        bloqueo.color=soloVistaPrevia?Marfil:Tostado;
        var meta=previa.MetaprogresionActual;
        alerta.text=idZona switch
        {
            1=>meta.nivelAlertaBosqueArdiente.ToString(),2=>meta.nivelAlertaPasoVientohelado.ToString(),
            3=>meta.nivelAlertaNedukazal.ToString(),_=>"—"
        };
        ActualizarPresagios();
        climas.Clear();
        dibujosClima.Clear();
        ayudaActiva=null;
        fichaAyuda.alpha=0;
        var items=tiempo.Instancias;
        for(int i=0;i<items.Count;i++)
        {
            var item=items[i];
            int tipo=item.TipoClima;
            string icono=tipo>0&&tipo<Iconos.Length?Iconos[tipo]:"Desconocida";
            var rect=Caja(item.transform,(i-(items.Count-1)*.5f)*70,-16,34,34);
            var imagen=Pintar(rect,Pieza(icono),Color.clear,true);
            var foco=item.GetComponent<PrePartidaTooltip>();
            var dibujo=rect.Find("Símbolo clima");
            if(!dibujo)dibujo=Nuevo(rect,"Símbolo clima");
            var visible=Pintar(Caja(dibujo,0,0,34,34),imagen.sprite,acento);
            dibujosClima.Add((visible,foco));
            // Extender la zona sensible hasta el porcentaje sin agrandar el dibujo.
            imagen.raycastPadding=new Vector4(-17,-32,-17,-5)*U;
            foco.VistaPersonalizada=MostrarClima;
            SilenciarEntrada(rect);
            var chances=item.GetComponentInChildren<TMP_Text>(true);
            Caja(chances.transform,0,34,66,30);
            Estilo(chances,22,Marfil,Datos);
            climas.Add(Grupo(rect));
        }
    }

    void CrearGuiaRegion()
    {
        var guia=Texto(panel,"Navegación de preparación",Eje,402,535,39,23,Marfil,Relato,ancla:Izquierda);
        var focoMecanica=info.GetComponent<FocoAscua>();
        int lengua=-1;
        FamiliaGlifosMando? familia=null;
        string elegir=null,recorrer=null,proteccion=null;
        animaciones.Add(dt=>{
            bool mostrar=panel.gameObject.activeInHierarchy && mostrando && EntradaMando.MostrarGlifos &&
                !CinematicaInicio.EnCurso && !hoja.gameObject.activeSelf && !confirmar.gameObject.activeSelf && !EditandoEstandarte;
            guia.enabled=mostrar;
            if(!mostrar)return;
            if(lengua!=Idioma || familia!=GlifosMando.Familia)
            {
                lengua=Idioma;familia=GlifosMando.Familia;
                string aceptar=GlifosTMP.Etiqueta(GlifoMando.Sur)+" "+L("Elegir","Select","Escolher","选择");
                recorrer=GlifosTMP.Etiqueta(GlifoMando.Cruceta)+" "+L("Recorrer","Navigate","Navegar","导航");
                elegir=recorrer+"     "+aceptar;
                proteccion=GlifosTMP.Etiqueta(GlifoMando.CrucetaIzquierda)+" "+GlifosTMP.Etiqueta(GlifoMando.CrucetaDerecha)
                    +" "+L("Protector","Protector","Protetor","护卫")+"     "+aceptar;
            }
            bool lectura=focoMecanica.Dentro || (ayudaActiva && !ayudaActiva.GetComponent<Button>());
            guia.text=eligiendoProtector?proteccion:lectura?recorrer:elegir;
        });
    }

    void RecorrerRegion()
    {
        if(EntradaMando.ClicProgramado)return;
        Vector2 eje;
        if(EntradaMando.CrucetaDown(0))eje=Vector2.up;
        else if(EntradaMando.CrucetaDown(1))eje=Vector2.right;
        else if(EntradaMando.CrucetaDown(2))eje=Vector2.down;
        else if(EntradaMando.CrucetaDown(3))eje=Vector2.left;
        else return;

        Transform raiz=eligiendoProtector?filaProtector:panel;
        Vector2 origen=EntradaMando.ModoMandoActivo?EntradaMando.PosicionCursor:(Vector2)Input.mousePosition;
        Transform mejor=null;
        bool soloLectura=false;
        float minimo=float.PositiveInfinity;
        void Considerar(Transform destino,bool lectura)
        {
            Vector2 delta=AtajoBotonMando.CentroEnPantalla(destino)-origen;
            float avance=Vector2.Dot(delta,eje);
            float lateral=Mathf.Abs(delta.x*eje.y-delta.y*eje.x);
            if(avance<4 || avance<lateral*.5f)return;
            float costo=avance+lateral*3;
            if(costo>=minimo || !AtajoBotonMando.Alcanzable(destino,lectura))return;
            mejor=destino;minimo=costo;soloLectura=lectura;
        }

        raiz.GetComponentsInChildren(false,botonesRegion);
        foreach(var b in botonesRegion)if(b.IsInteractable())Considerar(b.transform,false);
        if(!eligiendoProtector)
        {
            raiz.GetComponentsInChildren(false,ayudasRegion);
            foreach(var ayuda in ayudasRegion)
                if(ayuda.isActiveAndEnabled && !ayuda.TryGetComponent<Button>(out _))Considerar(ayuda.transform,true);
        }
        if(mejor)AtajoBotonMando.Enfocar(mejor,soloLectura);
    }

    void AnimarRegion(float t)
    {
        if(mostrando && !CinematicaInicio.EnCurso)
        {
            if(EditandoEstandarte)TickEstandarte();
            else if(confirmar.gameObject.activeSelf)RecorrerDecision(confirmar.Find("bt_no"),confirmar.Find("bt_si"));
            else if(!hoja.gameObject.activeSelf)RecorrerRegion();
        }
        if(!CinematicaInicio.EnCurso&&!confirmar.gameObject.activeSelf&&!hoja.gameObject.activeSelf&&!EditandoEstandarte&&!eligiendoProtector&&mostrando)
        {
            if(Hotkeys.Down(HotkeyAction.CameraLeft))previa.GirarCarruselIzquierda();
            else if(Hotkeys.Down(HotkeyAction.CameraRight))previa.GirarCarruselDerecha();
        }
        if(idZona!=previa.ZonaSeleccionada||idiomaZona!=idioma||
           tiempo.Instancias.Count!=climas.Count||(climas.Count>0&&!climas[0])) RefrescarRegion();
        if(ultimoPresagio1!=primero.text || ultimoPresagio2!=segundo.text)ActualizarPresagios();
        // La animación afecta sólo al dibujo, no mueve ni el porcentaje ni el área de hover.
        foreach(var (icono,foco) in dibujosClima)
        {
            if(!icono)continue;
            bool activo=ayudaActiva==foco && !confirmar.gameObject.activeSelf && !hoja.gameObject.activeSelf;
            float escala=Mathf.MoveTowards(icono.rectTransform.localScale.x,activo?1.10f:1,Time.unscaledDeltaTime*.85f);
            if(escala==icono.rectTransform.localScale.x)continue;
            icono.rectTransform.localScale=Vector3.one*escala;
            icono.color=Color.Lerp(Acentos[idZona],Claro,Mathf.InverseLerp(1,1.1f,escala)*.82f);
        }
        float reloj=Mathf.Min(t,Time.unscaledTime-cambio);
        if(reloj>1 && !pasando)return;
        pasando=reloj<=1;
        float k=Curva(reloj/.54f);
        sello.rectTransform.localRotation=Quaternion.Euler(0,0,sentido*32*(1-k));
        sello.rectTransform.localScale=Vector3.one*(.84f+.16f*k);
        sello.canvasRenderer.SetAlpha(k);
        aguja.anchoredPosition=new Vector2(Mathf.Lerp(origen,destino,Curva(reloj/.46f)),0);
        Deslizar(titulo,reloj);Deslizar(fragmento,reloj-.034f);
        Grupo(partida).alpha=Curva((reloj-.068f)/.42f);
        Grupo(bloquePresagios).alpha=Curva((reloj-.102f)/.42f);
        for(int i=0;i<climas.Count;i++)
        {
            if(!climas[i])continue;
            float a=Curva((reloj-i*.05f)/.38f);
            climas[i].alpha=a;
            var r=R(climas[i].transform);
            r.anchoredPosition=new Vector2(r.anchoredPosition.x,(16-13*(1-a))*U);
        }
    }

    void Deslizar(TMP_Text t,float reloj)
    {
        float a=Curva(reloj/.42f);
        var r=t.rectTransform;
        r.anchoredPosition=new Vector2((Eje+sentido*25*(1-a))*U,r.anchoredPosition.y);
        Grupo(r).alpha=a;
    }
}

internal sealed class FilaProtectorAscua : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal bool dentro, foco;
    public void OnPointerEnter(PointerEventData e){dentro=true;foco=false;}
    public void OnPointerExit(PointerEventData e)=>dentro=false;
    void OnDisable(){dentro=foco=false;}
}

// El clic de mouse también selecciona el botón en Unity. Sólo la navegación
// sin puntero debe mantener abierta la fila cuando el cursor se aleja.
internal sealed class FocoProtectorAscua : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    internal FilaProtectorAscua fila;
    public void OnSelect(BaseEventData e)=>fila.foco=!(e is PointerEventData) && !fila.dentro;
    public void OnDeselect(BaseEventData e)=>fila.foco=false;
}
