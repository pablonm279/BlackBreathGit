using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// Ascua viste los controles de ES-MenuPrincipal. Los dueños de la partida,
// los fondos y los callbacks originales siguen siendo los de la escena.
public sealed partial class MenuAscua : MonoBehaviour
{
    // Coordenadas del diseño 1600x900, en el Canvas Expand de 1920x1080.
    const float U = 1.2f;
    const float EscalaTipografica = .85f;
    static readonly Vector2 Centro = new(.5f,.5f), Izquierda = new(0,.5f), Superior = new(1,1);
    static readonly Color Oro = Tinta(0xDEAC68), Brasa = Tinta(0xFFDFA3), Marfil = Tinta(0xECE3D1);
    static readonly Color Claro = Tinta(0xFFF0CC), Secundario = Tinta(0xCEC3AE), Tostado = Tinta(0xC9BDA9);
    static Color Tinta(uint rgb, float a=1) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(a*255));
    static Color Alfa(Color c,float a) { c.a=a; return c; }
    static float Curva(float t) => 1-Mathf.Pow(1-Mathf.Clamp01(t),3);
    static TMP_FontAsset SC => TipografiaInterfaz.Rotulo;
    static TMP_FontAsset Relato => TipografiaInterfaz.Relato;
    static TMP_FontAsset Datos => TipografiaInterfaz.Detalle;
    readonly Dictionary<string,Sprite> piezas = new();
    readonly List<Action> traducciones = new();
    readonly List<Action<float>> animaciones = new();
    readonly List<CanvasGroup> portada = new();
    readonly List<PortadaEstertor> estertores = new(2);
    readonly Button[] botones = new Button[6];
    readonly TMP_Text[] rotulos = new TMP_Text[6];
    readonly float[] filas = {365,427,489,593,639,685};
    readonly FocoAscua[] cursores = new FocoAscua[6];
    readonly float[] realces = new float[6];
    RectTransform canvas, lista, aguja, riel, panel, pincel, decision;
    readonly CanvasGroup[] gruposFila=new CanvasGroup[6];
    CanvasGroup luzGrupo, trazoGrupo;
    bool primerViaje;
    TMP_Text pistaPortada;
    readonly Button[] comunidad=new Button[3];
    bool portadaConMando;
    int idiomaPista=-1;
    FamiliaGlifosMando familiaPista;
    MenuController menu;
    PrePartidaManager previa;
    CanvasGroup fader;
    GameObject permiso,creditos;
    RectTransform cintaDemo;
    int volverAPortada=-1;
    Image lumbre;
    const string roce="Roce", pulso="Pulso", ruta="Ruta", cierre="Cierre";
    int foco = -1, idioma = -1;
    float entrada, inicioFoco, desdeFoco;
    bool enZonas, mostrando, listo;
    static int Idioma => TRADU.i ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);
    static string L(string es,string en,string pt,string zh) => Idioma switch
    {
        TRADU.IdiomaIngles => en, TRADU.IdiomaPortugues => pt,
        TRADU.IdiomaChinoSimplificado => zh, _ => es
    };

    public static void Instalar(MenuController menu,PrePartidaManager previa,CanvasGroup fader)
    {
        if (!menu.logoEspaniol || !previa || menu.GetComponent<MenuAscua>()) return;
        var raiz = menu.logoEspaniol.transform.parent as RectTransform;
        if (!raiz || !raiz.Find("Botonera/bt_Continuar") || !previa.transform.Find("Panelfondo")) return;
        var vista=menu.gameObject.AddComponent<MenuAscua>();
        vista.menu=menu;
        vista.canvas=raiz;
        vista.previa=previa;
        vista.fader=fader;
        vista.Construir();
    }

    void Construir()
    {
        permiso=canvas.Find("FondoDisclaimer")?.gameObject;
        creditos=canvas.Find("Creditos")?.gameObject;
        lista=R(canvas.Find("Botonera"));
        panel=R(previa.transform.Find("Panelfondo"));
        CrearPortada();
        bool mostrarAviso=permiso && menu.EdicionDemo && !disclaimerManager.DisclaimerCerradoEstaSesion;
        if(mostrarAviso) CrearAvisoDemo();
        CrearDecision();
        CrearRegiones();
        Traducir();
        if(mostrarAviso)
        {
            var grupo=Grupo(permiso.transform);
            grupo.alpha=0;
            permiso.SetActive(true);
            StartCoroutine(RevelarAviso(grupo));
            var rechazar=permiso.transform.Find("DataNo");
            EnfocarMenu(rechazar);
        }
        TRADU.IdiomaActualizado+=TrasTraducir;
        listo=true;
    }

    // El catálogo global también reescribe los textos inactivos medio segundo
    // después de cambiar de idioma. Actualizar las etiquetas después de esa pasada.
    void TrasTraducir(int nuevo) => idioma=-1;
    void OnDestroy()
    {
        TRADU.IdiomaActualizado-=TrasTraducir;
        SoltarEstandartes();
    }

    void Sonar(string id)=>SonidoInterfaz.Pedir(id);

    static RectTransform R(Transform t) => (RectTransform)t;
    static RectTransform Nuevo(Transform padre,string nombre)
    {
        var go=new GameObject(nombre,typeof(RectTransform));
        go.layer=padre.gameObject.layer;
        var r=R(go.transform);
        r.SetParent(padre,false);
        return r;
    }

    static void Extender(RectTransform r)
    {
        r.localScale=Vector3.one;
        r.localRotation=Quaternion.identity;
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
        r.pivot=Centro;
        r.anchoredPosition3D=Vector3.zero; r.sizeDelta=Vector2.zero;
    }

    // x e y son el centro, con y positiva hacia abajo.
    static RectTransform Caja(Transform t,float x,float y,float ancho,float alto,Vector2? ancla=null)
    {
        var r=R(t);
        r.anchorMin=r.anchorMax=ancla??Centro;
        r.pivot=Centro;
        r.localScale=Vector3.one; r.localRotation=Quaternion.identity;
        r.sizeDelta=new Vector2(ancho,alto)*U;
        r.anchoredPosition3D=new Vector3(x,-y,0)*U;
        return r;
    }

    static RectTransform Fila(Transform t,float x,float y,float ancho,float alto)
        => Caja(t,x,y-450,ancho,alto,Izquierda);

    Sprite Pieza(string nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return null;
        if (!piezas.TryGetValue(nombre,out var sprite))
        {
            piezas[nombre]=sprite=Resources.Load<Sprite>("Ascua/"+nombre);
            if (!sprite) Debug.LogWarning("Ascua: falta "+nombre);
        }
        return sprite;
    }

    static Image Pintar(Transform t,Sprite s,Color color,bool rayos=false)
    {
        if(!t.TryGetComponent<Image>(out var im)) im=t.gameObject.AddComponent<Image>();
        im.enabled=true; im.material=null; im.overrideSprite=null; im.sprite=s;
        im.type=Image.Type.Simple; im.preserveAspect=false; im.color=color;
        im.raycastTarget=rayos; im.canvasRenderer.SetColor(Color.white);
        return im;
    }

    Image Arte(Transform padre,string nombre,float x,float y,float w,float h,Color color,Vector2? ancla=null)
        => Pintar(Caja(Nuevo(padre,nombre??"Tinta"),x,y,w,h,ancla),Pieza(nombre),color);

    static CanvasGroup Grupo(Transform t) => t.TryGetComponent<CanvasGroup>(out var g)?g:t.gameObject.AddComponent<CanvasGroup>();

    static TMP_Text Texto(Transform padre,string nombre,float x,float y,float w,float h,float tam,Color color,
        TMP_FontAsset fuente=null,TextAlignmentOptions alineacion=TextAlignmentOptions.Center,Vector2? ancla=null)
    {
        var r=Caja(Nuevo(padre,nombre),x,y,w,h,ancla);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        Estilo(t,tam,color,fuente,alineacion);
        return t;
    }

    static void Estilo(TMP_Text t,float tam,Color color,TMP_FontAsset fuente=null,
        TextAlignmentOptions alineacion=TextAlignmentOptions.Center,bool varias=false)
    {
        TipografiaInterfaz.Asignar(t,fuente ? fuente : SC);
        t.fontStyle=t.font==SC ? FontStyles.SmallCaps : FontStyles.Normal;
        t.color=color; t.enableVertexGradient=false;
        t.raycastTarget=false; t.margin=Vector4.zero;
        float baseAscua=tam*U*EscalaTipografica;
        t.fontSize=t.fontSizeMax=baseAscua;
        t.fontSizeMin=baseAscua*.65f;
        t.enableAutoSizing=true;
        t.alignment=alineacion;
        t.textWrappingMode=varias ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode=TextOverflowModes.Overflow;
        t.characterSpacing=0; t.lineSpacing=0; t.wordSpacing=0;
        t.paragraphSpacing=0;
        // Algunos rótulos ya estaban registrados con las medidas de la escena original.
        if(t is TextMeshProUGUI texto) EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
    }

    void Idiomas(TMP_Text t,string es,string en,string pt,string zh)
        => traducciones.Add(()=>t.text=L(es,en,pt,zh));

    void Traducir()
    {
        idioma=Idioma;
        if(idioma==TRADU.IdiomaChinoSimplificado) ChineseFontFallback.EnsureRegistered();
        foreach(var tarea in traducciones) tarea();
        idiomaZona=-1;
    }

    static void Silenciar(UnityEventBase evento)
    {
        for(int i=0;i<evento.GetPersistentEventCount();i++)
            if(evento.GetPersistentTarget(i) is AudioSource && evento.GetPersistentMethodName(i)=="Play")
                evento.SetPersistentListenerState(i,UnityEventCallState.Off);
    }

    static void SilenciarEntrada(Transform t)
    {
        if(t.TryGetComponent<EventTrigger>(out var e))
            foreach(var entrada in e.triggers) Silenciar(entrada.callback);
    }

    // Conserva los eventos persistentes de juego y los nombres que reconoce el mando.
    Button Control(Transform t,string sonido,Action focoNuevo=null)
    {
        if(!t.TryGetComponent<Button>(out var b)) b=t.gameObject.AddComponent<Button>();
        b.transition=Selectable.Transition.None;
        b.targetGraphic=Pintar(t,null,Color.clear,true);
        Silenciar(b.onClick); SilenciarEntrada(t);
        RespuestaSonoraUI.Vincular(b,sonido);
        var evento=t.gameObject.AddComponent<FocoAscua>();
        evento.boton=b;
        evento.entrar=focoNuevo ?? (()=>Sonar(roce));
        if(focoNuevo==null)
        {
            var g=Grupo(t);
            g.alpha=.86f;
            evento.cambiar=valor=>g.alpha=valor;
            animaciones.Add(evento.Animar);
        }
        return b;
    }

    static void OcultarHijos(Transform padre)
    {
        foreach(Transform hijo in padre) hijo.gameObject.SetActive(false);
    }

    void CrearAvisoDemo()
    {
        var raiz=R(permiso.transform);
        var panelAviso=raiz.Find("Disclaimer");
        var copia=panelAviso.GetComponentInChildren<TraduccionRapida>(true);
        copia.gameObject.SetActive(false);
        raiz.Find("Separador").gameObject.SetActive(false);
        Extender(raiz);
        Pintar(raiz,null,Tinta(0x080D0E,.60f),true);
        var hoja=FolioDemo(panelAviso,704,416);
        var titulo=Texto(hoja,"Título",0,-178,620,39,29,Tinta(0xDDCFB7));
        Arte(hoja,"Separador",0,-154,185,14,Tinta(0xA99573));
        var relato=Texto(hoja,"Alcance de la demo",0,-55,650,185,28,Marfil,Relato,TextAlignmentOptions.Left);
        relato.textWrappingMode=TextWrappingModes.Normal;
        relato.paragraphSpacing=14;
        var franja=Plano(hoja,0,83,652,77,Tinta(0x121717,.36f)).rectTransform;
        var datos=Texto(franja,"Telemetría",0,0,628,69,19,Tinta(0xB6B1A7),Datos,TextAlignmentOptions.Left);
        datos.textWrappingMode=TextWrappingModes.Normal;
        traducciones.Add(()=>{
            var parrafos=copia.TextoEnIdioma(Idioma).Trim().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            titulo.text=parrafos[0].Trim().Replace("<b>","").Replace("</b>","");
            relato.text=string.Join("\n",parrafos,1,parrafos.Length-2).Replace("#D6A84B","#D3BC95");
            datos.text=parrafos[parrafos.Length-1].Replace("#A0A0A0","#B6B1A7").Replace("#B8B8B8","#CFC6B6");
        });

        var no=BotonDemo(raiz.Find("DataNo"),-82,162,148,out _,alto:40);
        var si=BotonDemo(raiz.Find("DataSi"),82,162,148,out _,alto:40);
        no.navigation=new Navigation { mode=Navigation.Mode.Explicit,selectOnRight=si };
        si.navigation=new Navigation { mode=Navigation.Mode.Explicit,selectOnLeft=no };
        var recorrerAviso=Texto(hoja,"Navegación",-249,162,164,38,22,Marfil,Relato);
        var elegirAviso=Texto(hoja,"Elección",249,162,164,38,22,Marfil,Relato);
        int idiomaAviso=-1;
        FamiliaGlifosMando? familiaAviso=null;
        var botonesAviso=new[]{no,si};
        var focos=new FocoAscua[2];
        var realcesAviso=new CanvasGroup[2];
        for(int i=0;i<botonesAviso.Length;i++)
        {
            var boton=botonesAviso[i];
            boton.GetComponent<Image>().color=Tinta(0x8E806B,.66f);
            var colores=boton.colors;
            colores.normalColor=colores.highlightedColor=colores.selectedColor=Tinta(0x292A27);
            colores.pressedColor=Tinta(0x554735);
            boton.colors=colores;
            focos[i]=boton.gameObject.AddComponent<FocoAscua>();
            focos[i].boton=boton;
            var pincelAviso=Arte(boton.transform,"Pincel",0,0,144,36,Tinta(0xD8B886,.7f));
            pincelAviso.transform.SetSiblingIndex(1);
            Plano(pincelAviso.transform,0,16,60,1.4f,Tinta(0xD5BB92));
            realcesAviso[i]=Grupo(pincelAviso.transform);
            realcesAviso[i].alpha=0;
        }
        animaciones.Add(dt=>{
            if(!permiso.activeInHierarchy)return;
            recorrerAviso.enabled=elegirAviso.enabled=EntradaMando.MostrarGlifos;
            if(recorrerAviso.enabled && (idiomaAviso!=Idioma || familiaAviso!=GlifosMando.Familia))
            {
                idiomaAviso=Idioma;familiaAviso=GlifosMando.Familia;
                recorrerAviso.text=GlifosTMP.Etiqueta(GlifoMando.Cruceta)+" "+L("Recorrer","Navigate","Navegar","导航");
                elegirAviso.text=GlifosTMP.Etiqueta(GlifoMando.Sur)+" "+L("Elegir","Select","Escolher","选择");
                AtajoBotonMando.Enfocar(EventSystem.current?.currentSelectedGameObject==si.gameObject?si.transform:no.transform);
            }
            RecorrerDecision(no.transform,si.transform);
            var elegido=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            bool hayHover=focos[0].Dentro||focos[1].Dentro;
            for(int i=0;i<botonesAviso.Length;i++)
            {
                float destino=elegido==botonesAviso[i].gameObject ? .65f : 0f;
                if(hayHover)destino=focos[i].Dentro ? 1f : 0f;
                realcesAviso[i].alpha=Mathf.MoveTowards(realcesAviso[i].alpha,destino,dt/.14f);
            }
        });
    }

    static System.Collections.IEnumerator RevelarAviso(CanvasGroup grupo)
    {
        // El primer cuadro ya tiene la disposición definitiva, bajo el fundido.
        yield return null;
        for(float t=0;t<1 && grupo.gameObject.activeInHierarchy;t+=Mathf.Min(Time.unscaledDeltaTime,.05f)/.34f)
        {
            grupo.alpha=Mathf.SmoothStep(0,1,t);
            yield return null;
        }
        grupo.alpha=1;
    }

    static Image Plano(Transform padre,float x,float y,float ancho,float alto,Color color)
        => Pintar(Caja(Nuevo(padre,"Tinta"),x,y,ancho,alto),null,color);

    static RectTransform FolioDemo(Transform marco,float ancho,float alto)
    {
        var hoja=Caja(marco,0,0,ancho,alto);
        Pintar(hoja,null,Tinta(0x211F1D),true);
        var folio=LibroDocumento.Placa("Folio");
        if(folio)
        {
            var lienzo=Nuevo(hoja,"Grano del folio");
            Extender(lienzo);
            lienzo.SetAsFirstSibling();
            var grano=lienzo.gameObject.AddComponent<RawImage>();
            grano.texture=folio.texture;
            grano.uvRect=new Rect(.3f,.3f,.4f,.4f);
            grano.color=Tinta(0x91A3AA);
            grano.raycastTarget=false;
        }
        float x=ancho/2-8, y=alto/2-8;
        var filete=Tinta(0x9B896A,.47f);
        var bronce=Tinta(0xAF9978,.84f);
        foreach(int signo in new[]{-1,1})
        {
            Plano(hoja,0,signo*y,2*x,1,filete);
            Plano(hoja,signo*x,0,1,2*y,filete);
            foreach(int lado in new[]{-1,1})
            {
                Plano(hoja,lado*(x-12),signo*y,24,1.3f,bronce);
                Plano(hoja,lado*x,signo*(y-7),1.3f,14,bronce);
                Plano(hoja,lado*(x-5),signo*(y-5),3,3,bronce).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }
        return hoja;
    }

    internal static (TMP_Text titulo,TMP_Text relato,TMP_Text nota) PanelFinalDemo(RectTransform raiz,Transform marco)
    {
        Extender(raiz);
        Pintar(raiz,null,Tinta(0x080706,.83f),true);
        var panel=FolioDemo(marco,748,480);
        var titulo=Texto(panel,"Título",0,-186,660,60,43,Brasa);
        var separador=Caja(Nuevo(panel,"Separador"),0,-148,296,23);
        Pintar(separador,Resources.Load<Sprite>("Ascua/Separador"),Oro);
        var relato=Texto(panel,"Desenlace",0,-76,654,124,25,Marfil,Relato,TextAlignmentOptions.Left);
        relato.textWrappingMode=TextWrappingModes.Normal;
        relato.paragraphSpacing=24;
        const float altoNota=66;
        var franja=Plano(panel,0,30,678,altoNota,Tinta(0x262019)).rectTransform;
        Plano(franja,-338,0,2,altoNota,Alfa(Oro,.82f));
        var nota=Texto(franja,"Comentarios",0,0,634,altoNota-16,23,Marfil,Datos,TextAlignmentOptions.Left);
        nota.textWrappingMode=TextWrappingModes.Normal;
        return (titulo,relato,nota);
    }

    internal static Button BotonDemo(Transform control,float x,float y,float ancho,out TMP_Text etiqueta,string sonido=pulso,float alto=54)
    {
        var rect=Caja(control,x,y,ancho,alto);
        var boton=rect.GetComponent<Button>();
        Pintar(rect,null,Alfa(Oro,.62f),true);
        var fondo=Plano(rect,0,0,ancho-3,alto-3,Color.white);
        fondo.transform.SetAsFirstSibling();
        etiqueta=rect.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();
        Caja(etiqueta.transform,0,0,ancho-24,alto-6);
        Estilo(etiqueta,alto<54?23:27,alto<54?Marfil:Claro,Relato);
        boton.targetGraphic=fondo;
        var colores=ColorBlock.defaultColorBlock;
        colores.normalColor=Tinta(0x30251B);
        colores.highlightedColor=colores.selectedColor=Tinta(0x674622);
        colores.pressedColor=Tinta(0x805329);
        colores.fadeDuration=.12f;
        boton.colors=colores;
        boton.transition=Selectable.Transition.ColorTint;
        Silenciar(boton.onClick);
        SilenciarEntrada(rect);
        RespuestaSonoraUI.Vincular(boton,sonido);
        return boton;
    }

    void CrearPortada()
    {
        foreach(var n in new[]{"FondoBotonera","Demo","Version","Text (TMP)"})
            if(canvas.Find(n) is Transform t)t.gameObject.SetActive(false);
        // Los halos de los botones anteriores se crean al iniciar la escena.
        foreach(Transform hijo in canvas)
            if(hijo.name=="Luz del ocaso" && hijo.TryGetComponent<Image>(out var h))h.enabled=false;
        foreach(var layout in lista.GetComponents<LayoutGroup>())layout.enabled=false;
        if(lista.TryGetComponent<ContentSizeFitter>(out var fit))fit.enabled=false;
        Extender(lista);
        SombraLectura(lista,false);

        // Se usa el propio logo localizado con el material del ocaso de la escena.
        foreach(var go in new[]{menu.logoEspaniol,menu.logoIngles,menu.logoPortugues,menu.logoChino})
        {
            if(!go) continue;
            Fila(go.transform,305,201,480,130);
            foreach(Transform hijo in go.transform)
            {
                if(!hijo.TryGetComponent<Image>(out var img)) continue;
                if(hijo.name!="Logo") { img.enabled=false;continue; }
                float ancho=go==menu.logoEspaniol ? 535 : go==menu.logoChino ? 352 : 465;
                string estertor = go==menu.logoEspaniol ? "ES" : go==menu.logoIngles ? "EN" : null;
                if (estertor!=null && PortadaEstertor.Install(img,estertor) is PortadaEstertor efecto)
                    estertores.Add(efecto);
                if(!img.sprite) continue;
                var tam=img.sprite.rect.size;
                Caja(hijo,0,0,ancho,ancho*tam.y/tam.x);
                img.preserveAspect=true;img.raycastTarget=false;img.color=Color.white;
            }
            go.transform.SetSiblingIndex(lista.GetSiblingIndex()+1);
            portada.Add(Grupo(go.transform));
        }
        Arte(lista,null,132,73,1,365,Tinta(0xB59461,.68f),Izquierda);
        var sep=Arte(lista,"Separador",298,110,277,22,Alfa(Oro,.78f),Izquierda);
        portada.Add(Grupo(sep.transform));
        riel=Fila(Nuevo(lista,"Indicador de selección"),132,filas[0],1,1);
        pincel=Arte(lista,"Pincel",272,0,395,52,Alfa(Color.white,.19f),Izquierda).rectTransform;
        trazoGrupo=Grupo(pincel);
        luzGrupo=Grupo(riel);
        lumbre=Arte(riel,"Luz",0,0,94,66,Tinta(0xEE7F32,.5f));
        Arte(riel,"Rombo",0,0,40,40,Color.white);
        Arte(riel,"Ascua",0,0,26,26,Brasa);
        var nombres=new[]{"bt_Continuar","bt_NuevaPartida","bt_Tutorial","bt_Opciones","bt_Créditos","bt_Salir"};
        for(int i=0;i<nombres.Length;i++)
        {
            int indice=i;
            // Cada área cubre una fila completa y permanece fija al desplazar el texto.
            var r=Fila(lista.Find(nombres[i]),286,filas[i],356,i<3?62:46);
            OcultarHijos(r);
            botones[i]=Control(r,pulso,()=>Elegir(indice));
            if(i==3)AtajoBotonMando.Asignar(r.gameObject,GlifoMando.Menu,new Vector2(1,.5f));
            if(i==5)AtajoBotonMando.Volver(botones[i]);
            cursores[i]=r.GetComponent<FocoAscua>();
            gruposFila[i]=Grupo(r);
            rotulos[i]=Texto(r,"Rótulo Ascua",36,-2,272,i<3?60:44,i<3?36:27,Marfil,SC,TextAlignmentOptions.Left);
            rotulos[i].characterSpacing=1.8f;
            var marca=Arte(r,null,-154,0,7,7,Tinta(0xBF9D68));
            marca.transform.localRotation=Quaternion.Euler(0,0,45);
            Arte(marca.transform,null,0,0,5,5,Tinta(0x17100A));
            r.SetAsLastSibling();
        }
        riel.SetAsLastSibling();
        Idiomas(rotulos[0],"Continuar","Continue","Continuar","继续");
        Idiomas(rotulos[1],"Nueva partida","New game","Novo jogo","新游戏");
        Idiomas(rotulos[2],"Primer viaje","First journey","Primeira viagem","初次旅程");
        Idiomas(rotulos[3],"Opciones","Options","Opções","选项");
        Idiomas(rotulos[4],"Créditos","Credits","Créditos","制作人员");
        Idiomas(rotulos[5],"Salir","Quit","Sair","退出");
        var guia=Fila(Nuevo(lista,"Ayuda de mando"),292,750,392,40);
        pistaPortada=Texto(guia,"Navegación",0,0,386,40,23,Marfil,Relato);
        guia.gameObject.SetActive(false);
        var pie=Caja(Nuevo(lista,"Comunidad"),304,-48,528,52,Vector2.zero);
        var version=Texto(lista,"Versión", -231,-48,364,46,24,Marfil,Datos,TextAlignmentOptions.Right,Vector2.right);
        version.text="v"+Application.version;
        if(menu.EdicionDemo)
        {
            cintaDemo=Caja(Nuevo(lista,"Cinta DEMO"),-71,71,300,42,Superior);
            cintaDemo.localRotation=Quaternion.Euler(0,0,-45);
            Pintar(cintaDemo,null,Tinta(0x38271E));
            foreach(float y in new[]{-18f,18f})
                Arte(cintaDemo,null,0,y,300,1.4f,Oro);
            var demo=Texto(cintaDemo,"Edición",0,0,130,38,26,Claro);
            demo.characterSpacing=9;
            demo.text="DEMO";
            foreach(float x in new[]{-53f,53f})
                Arte(cintaDemo,null,x,0,4,4,Oro).transform.localRotation=Quaternion.Euler(0,0,45);
            portada.Add(Grupo(cintaDemo));
            cintaDemo.gameObject.SetActive(false);
        }
        foreach(var nombre in new[]{"Wishlist","Discord","Feedback"})
        {
            var b=canvas.Find(nombre);
            b.SetParent(pie,false);
            OcultarHijos(b);Control(b,pulso);
            int i=nombre=="Wishlist"?0:nombre=="Discord"?1:2;
            comunidad[i]=b.GetComponent<Button>();
            Caja(b,new[]{-170,0,163}[i],0,new[]{180,122,166}[i],52);
            var label=Texto(b,"Enlace",0,0,new[]{176,118,162}[i],46,26,Marfil,Relato);
            var focoComunidad=b.GetComponent<FocoAscua>();
            focoComunidad.realceComunidad=true;
            focoComunidad.cambiar+=valor=>label.color=Color.Lerp(Marfil,Brasa,Mathf.InverseLerp(.86f,1f,valor));
            if(i==0) Idiomas(label,"Lista de deseos","Wishlist","Lista de desejos","愿望单");
            else if(i==1)label.text="Discord";
            else Idiomas(label,"Comentarios","Feedback","Comentários","反馈");
            if(i<2) Arte(pie,null,i==0?-71:71,0,5,5,Oro).transform.localRotation=Quaternion.Euler(0,0,45);
        }
        portada.Add(Grupo(pie)); portada.Add(Grupo(version.transform));
    }

    void CrearDecision()
    {
        decision=Nuevo(canvas,"Confirmar");
        Extender(decision);
        decision.SetSiblingIndex(previa.transform.GetSiblingIndex());
        Pintar(decision,null,Tinta(0x050505,.78f),true);
        var cuadro=Caja(Nuevo(decision,"Panel"),0,0,588,388);
        Pintar(cuadro,null,Tinta(0x15110D),true);
        Borde(cuadro);
        var arriba=new Vector2(.5f,1);
        var insignia=Arte(cuadro,"Glain",0,54,64,64,Oro,arriba);
        var nombre=Texto(cuadro,"Título",0,119,528,64,43,Brasa,ancla:arriba);
        Arte(cuadro,"Separador",0,161,310,25,Oro,arriba);
        var cuerpo=Texto(cuadro,"Mensaje",0,228,534,106,26,Marfil,Relato,ancla:arriba);
        Estilo(cuerpo,26,Marfil,Relato,TextAlignmentOptions.Center,true);
        var atras=Control(Caja(Nuevo(decision,"bt_no"),-120,0,220,60),cierre);
        var aceptar=Control(Caja(Nuevo(decision,"bt_si"),120,0,220,60),pulso);
        var acciones=new[]{atras,aceptar};
        var subrayados=new Image[acciones.Length];
        for(int i=0;i<acciones.Length;i++)
            subrayados[i]=Arte(acciones[i].transform,null,0,19,134,3,Brasa);
        animaciones.Add(dt=>{
            if(!decision.gameObject.activeInHierarchy)return;
            int activo=acciones[1].GetComponent<FocoAscua>().Dentro?1:
                acciones[0].GetComponent<FocoAscua>().Dentro?0:
                EventSystem.current && EventSystem.current.currentSelectedGameObject==aceptar.gameObject?1:0;
            for(int i=0;i<acciones.Length;i++)
            {
                subrayados[i].enabled=activo==i;
                acciones[i].image.color=activo==i?Tinta(0x76502A,.65f):Color.clear;
            }
            RecorrerDecision(atras.transform,aceptar.transform);
        });
        var no=Texto(atras.transform,"Cancelar",0,0,215,56,26,Marfil);
        var si=Texto(aceptar.transform,"Aceptar",0,0,215,56,26,Brasa);
        atras.onClick.AddListener(CerrarDecision);
        aceptar.onClick.AddListener(()=>{
            decision.gameObject.SetActive(false);
            if(primerViaje)menu.OnNuevaPartidaTutorial();
            else menu.OnSalir();
        });
        foreach(int i in new[]{2,5})
        {
            var click=botones[i].onClick;
            for(int j=0;j<click.GetPersistentEventCount();j++)
                if(click.GetPersistentMethodName(j) is "OnNuevaPartidaTutorial" or "OnSalir")
                    click.SetPersistentListenerState(j,UnityEventCallState.Off);
            click.AddListener(()=>{
                primerViaje=i==2;
                // Recortar el aire del marco sin escalar la letra ni la zona interactiva.
                float ancho=primerViaje?588:532;
                float alto=primerViaje?388:332;
                cuadro.sizeDelta=new Vector2(ancho,alto)*U;
                nombre.rectTransform.sizeDelta=new Vector2(ancho-60,64)*U;
                cuerpo.rectTransform.sizeDelta=new Vector2(ancho-54,primerViaje?106:56)*U;
                cuerpo.rectTransform.anchoredPosition=Vector2.down*(primerViaje?228:202)*U;
                R(atras.transform).anchoredPosition=new Vector2(-120,60-alto/2)*U;
                R(aceptar.transform).anchoredPosition=new Vector2(120,60-alto/2)*U;
                nombre.text=primerViaje?rotulos[2].text:L("Salir del juego","Quit game","Sair do jogo","退出游戏");
                cuerpo.text=primerViaje?
                    L("En los lindes del bosque de Glain, la caravana se reúne por primera vez.",
                      "The caravan gathers for the first time at the edge of Glain Forest.",
                      "A caravana se reúne pela primeira vez nos limites da floresta de Glain.","商队在格莱因森林边缘首次集结。"):
                    L("¿Querés salir?","Do you want to quit?","Deseja sair?","确定要退出吗？");
                no.text=primerViaje?L("Volver","Back","Voltar","返回"):L("Cancelar","Cancel","Cancelar","取消");
                si.text=primerViaje?L("Partir","Depart","Partir","出发"):rotulos[5].text;
                insignia.sprite=Pieza(primerViaje?"Glain":"Ascua");
                decision.gameObject.SetActive(true);
                Grupo(lista).interactable=false;
                EnfocarMenu(atras.transform);
            });
        }
        decision.gameObject.SetActive(false);
        AnimarVentana(decision);
    }

    void CerrarDecision()
    {
        decision.gameObject.SetActive(false);
        Grupo(lista).interactable=true;
        var origen=botones[primerViaje?2:5];
        EnfocarMenu(origen.transform);
    }

    void AnimarVentana(RectTransform ventana)
    {
        var g=Grupo(ventana);
        float edad=0;
        animaciones.Add(dt=>{
            if(!ventana.gameObject.activeInHierarchy){edad=0;return;}
            if(edad>=.27f)return;
            edad+=dt;
            float a=Curva(edad/.27f);
            g.alpha=a;
            ventana.anchoredPosition=new Vector2(0,-14*U*(1-a));
        });
    }

    // Sombras del lienzo de lectura. Sólo detrás de los controles, independientemente
    // del aspect ratio y de las capas animadas de CanvasFondos.
    void SombraLectura(Transform padre,bool region)
    {
        float ancho=region?1030:990;
        for(int i=0;i<2;i++)
        {
            var velo=Arte(padre,"Velo",ancho*.5f,0,ancho,900,Alfa(Color.white,i==0?1:region?.88f:.72f),Izquierda);
            EstirarAlto(velo.rectTransform);
            velo.transform.SetAsFirstSibling();
        }
        var sombra=Arte(padre,"Luz",region?-260:-185,region?25:-25,1500,380,
                         Tinta(0x070705,.88f),region?Superior:Vector2.right);
        sombra.transform.SetAsFirstSibling();
    }

    static void EstirarAlto(RectTransform r)
    {
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.up;
        r.sizeDelta=new Vector2(r.sizeDelta.x,0);
    }

    void Elegir(int i,bool sonar=true)
    {
        if(i==foco||!botones[i].interactable)return;
        foco=i;inicioFoco=Time.unscaledTime;
        desdeFoco=riel.anchoredPosition.y;
        if(sonar)Sonar(roce);
        else {inicioFoco-=1; realces[i]=.55f;}
    }

    internal static void EnfocarMenu(Transform control)
    {
        if(!control || !control.gameObject.activeInHierarchy)return;
        if(EventSystem.current && !EventSystem.current.alreadySelecting)EventSystem.current.SetSelectedGameObject(control.gameObject);
        AtajoBotonMando.Enfocar(control);
    }

    static void RecorrerDecision(Transform izquierda,Transform derecha)
    {
        if(EntradaMando.ClicProgramado)return;
        var destino=EntradaMando.CrucetaDown(3)?izquierda:EntradaMando.CrucetaDown(1)?derecha:null;
        if(destino && AtajoBotonMando.RecibiriaClic(destino))AtajoBotonMando.Enfocar(destino);
    }

    void NavegarPortada(bool visible)
    {
        bool enOpciones=menu.Opciones && menu.Opciones.activeInHierarchy;
        bool enCreditos=creditos && creditos.activeInHierarchy;
        if(enCreditos && volverAPortada!=4)AtajoBotonMando.Enfocar(creditos.transform.Find("Button"));
        if(enOpciones || enCreditos)volverAPortada=enOpciones?3:4;

        bool mostrar=visible && EntradaMando.MostrarGlifos && !decision.gameObject.activeSelf
            && !enOpciones && !enCreditos;
        var guia=pistaPortada.transform.parent.gameObject;
        if(guia.activeSelf!=mostrar)guia.SetActive(mostrar);
        if(!mostrar){portadaConMando=false;return;}
        if(volverAPortada>=0 || !portadaConMando)
        {
            int i=volverAPortada>=0?volverAPortada:foco;
            if(i>=0 && botones[i].IsInteractable())AtajoBotonMando.Enfocar(botones[i].transform);
            volverAPortada=-1;
        }
        portadaConMando=true;
        var familia=GlifosMando.Familia;
        if(idiomaPista!=Idioma || familiaPista!=familia)
        {
            idiomaPista=Idioma;familiaPista=familia;
            pistaPortada.text=GlifosTMP.Etiqueta(GlifoMando.Cruceta)+" "+L("Recorrer","Navigate","Navegar","导航")
                +"     "+GlifosTMP.Etiqueta(GlifoMando.Sur)+" "+L("Elegir","Select","Escolher","选择");
        }
        if(EntradaMando.ClicProgramado)return;
        int paso=EntradaMando.CrucetaDown(0)?-1:EntradaMando.CrucetaDown(2)?1:0;
        int lado=EntradaMando.CrucetaDown(3)?-1:EntradaMando.CrucetaDown(1)?1:0;
        if(paso==0 && lado==0)return;
        int enlace=System.Array.FindIndex(comunidad,b=>b.GetComponent<FocoAscua>().Dentro);
        if(enlace>=0 && lado!=0)
        {
            AtajoBotonMando.Enfocar(comunidad[(enlace+lado+comunidad.Length)%comunidad.Length].transform);
            return;
        }
        if(paso==0)return;
        int filasTotales=botones.Length+1;
        int fila=enlace>=0?botones.Length:Mathf.Max(0,foco);
        for(int k=1;k<=filasTotales;k++)
        {
            int i=(fila+filasTotales+k*paso)%filasTotales;
            Button b=i==botones.Length?comunidad[0]:botones[i];
            if(!b.isActiveAndEnabled || !b.IsInteractable() || !AtajoBotonMando.RecibiriaClic(b.transform))continue;
            AtajoBotonMando.Enfocar(b.transform);
            break;
        }
    }

    void AnimarMenu(float t,float dt)
    {
        if(foco<0||!botones[foco].interactable)
            for(int i=0;i<6;i++)if(botones[i].interactable){Elegir(i,false);break;}
        if(foco<0)return;
        bool quieto=AccessibilitySettings.ReduceFlashes || AccessibilitySettings.ReduceCameraSway;
        float k=quieto?1:Curva((Time.unscaledTime-inicioFoco)/.16f);
        float y=Mathf.Lerp(desdeFoco,(450-filas[foco])*U,k);
        riel.anchoredPosition=new Vector2(132*U,y);
        pincel.anchoredPosition=new Vector2(272*U,y);
        bool enComunidad=false;
        foreach(var enlace in comunidad)if(enlace.GetComponent<FocoAscua>().Dentro){enComunidad=true;break;}
        trazoGrupo.alpha=decision.gameObject.activeSelf||enComunidad?0:quieto?1:Curva(t/.24f);
        lumbre.color=Tinta(0xED8037,quieto?.43f:.43f+.07f*Mathf.Sin(t*2.0944f));
        float alfa=quieto?1:Curva(t/.24f);
        foreach(var g in portada)g.alpha=alfa;
        luzGrupo.alpha=trazoGrupo.alpha;
        for(int i=0;i<6;i++)
        {
            var b=botones[i];
            float a=quieto?1:Curva((t-.024f*i)/.24f);
            gruposFila[i].alpha=a*(b.interactable?1:.39f);
            float destino=enComunidad || i!=foco || !b.IsInteractable() ? 0 : cursores[i].Dentro ? 1 : .55f;
            float f=realces[i]=quieto?destino:Mathf.MoveTowards(realces[i],destino,dt*8f);
            rotulos[i].color=Color.Lerp(i<3?Marfil:Secundario,Claro,f);
            rotulos[i].rectTransform.anchoredPosition=new Vector2(36+4*Curva(f)-14*(1-a),2)*U;
        }
    }

    void LateUpdate()
    {
        if(!listo)return;
        if(idioma!=Idioma)Traducir();
        if(decision.gameObject.activeSelf && EntradaMando.EscapeDown()){Sonar(cierre);CerrarDecision();}
        bool zonas=previa.gameObject.activeInHierarchy;
        bool visible=(!permiso||!permiso.activeInHierarchy) && (!fader||fader.alpha<.55f);
        if(zonas!=enZonas||visible&&!mostrando)
        {
            entrada=Time.unscaledTime;
            enZonas=zonas;
            if(zonas)
            {
                idiomaZona=-1;
                volverAPortada=1;
                AtajoBotonMando.Enfocar(panel.Find("Ruta/Destino "+previa.ZonaSeleccionada));
            }
            else { CerrarHoja(); CerrarEstandarte(false); }
        }
        mostrando=visible;
        bool mostrarEstertor = visible && !zonas && lista.gameObject.activeInHierarchy && (!menu.Opciones || !menu.Opciones.activeInHierarchy);
        if(cintaDemo)
        {
            bool verCinta=mostrarEstertor && !decision.gameObject.activeSelf && (!creditos || !creditos.activeInHierarchy);
            if(cintaDemo.gameObject.activeSelf!=verCinta)cintaDemo.gameObject.SetActive(verCinta);
        }
        foreach (var estertor in estertores) estertor.Present(mostrarEstertor);
        float t=visible ? Time.unscaledTime-entrada : 0;
        float dt=Time.unscaledDeltaTime;
        foreach(var tarea in animaciones)tarea(dt);
        if(zonas) AnimarRegion(t);
        else
        {
            if(lista.gameObject.activeInHierarchy)AnimarMenu(t,dt);
            NavegarPortada(visible && lista.gameObject.activeInHierarchy);
        }
        if(menu.Opciones && menu.Opciones.activeInHierarchy)
        {
            Grupo(lista).alpha=0;
            foreach(var g in portada)g.alpha=0;
        }
        else if(!decision.gameObject.activeSelf)Grupo(lista).alpha=1;
    }
}

// El foco sigue tanto al EventSystem como al cursor virtual del mando.
internal sealed class FocoAscua : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    internal Button boton;
    internal Action entrar;
    internal Action<float> cambiar;
    internal bool realceComunidad;
    float actual;
    bool dentro, seleccionado;
    internal bool Dentro => dentro;
    void Activar() { if(boton.IsInteractable()) entrar?.Invoke(); }
    public void OnPointerEnter(PointerEventData e) { dentro=true; Activar(); }
    public void OnPointerExit(PointerEventData e) { dentro=false; }
    public void OnSelect(BaseEventData e)
    {
        seleccionado=!realceComunidad||!(e is PointerEventData);
        if(seleccionado&&!dentro)Activar();
    }
    public void OnDeselect(BaseEventData e) { seleccionado=false; }
    void OnDisable() { dentro=seleccionado=false; }
    internal void Animar(float dt)
    {
        if(!isActiveAndEnabled)return;
        float destino=(dentro||seleccionado)&&boton.IsInteractable()?1:0;
        if(actual==destino)return;
        bool inmediato=realceComunidad&&(AccessibilitySettings.ReduceFlashes||AccessibilitySettings.ReduceCameraSway);
        actual=inmediato?destino:Mathf.MoveTowards(actual,destino,dt*(realceComunidad?10:6));
        cambiar(.86f+.14f*actual);
    }
}

