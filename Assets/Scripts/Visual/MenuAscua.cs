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
    readonly Button[] botones = new Button[6];
    readonly TMP_Text[] rotulos = new TMP_Text[6];
    readonly float[] filas = {365,427,489,593,639,685};
    readonly FocoAscua[] cursores = new FocoAscua[6];
    readonly float[] realces = new float[6];
    RectTransform canvas, lista, aguja, riel, panel, pincel, decision;
    readonly CanvasGroup[] gruposFila=new CanvasGroup[6];
    CanvasGroup luzGrupo, trazoGrupo;
    bool primerViaje;
    MenuController menu;
    PrePartidaManager previa;
    CanvasGroup fader;
    GameObject permiso;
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
        lista=R(canvas.Find("Botonera"));
        panel=R(previa.transform.Find("Panelfondo"));
        CrearPortada();
        AjustarAviso();
        CrearDecision();
        CrearRegiones();
        Traducir();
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

    TMP_Text Texto(Transform padre,string nombre,float x,float y,float w,float h,float tam,Color color,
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

    // La traducción de la escena conserva su contenido. El título se alinea
    // al dibujar y ya no depende de los espacios escritos para una fuente concreta.
    sealed class FormatoAviso : ITextPreprocessor
    {
        readonly ITextPreprocessor anterior;
        public FormatoAviso(ITextPreprocessor previo) => anterior=previo;
        public string PreprocessText(string texto)
        {
            string s=(anterior?.PreprocessText(texto) ?? texto ?? "").Trim();
            s=System.Text.RegularExpressions.Regex.Replace(s,@"[\r\n]+[ \t]*","\n");
            s=s.Replace("#A0A0A0","#D9CFBD").Replace("#B8B8B8","#FFE1A1");
            int fin=s.IndexOf('\n');
            if(fin<0)return s;
            return "<align=center><size=128%><color=#FFE1A1>"+s.Substring(0,fin)+
                "</color></size>\n</align>"+s.Substring(fin+1);
        }
    }

    void AjustarAviso()
    {
        if(!permiso)return;
        var marco=permiso.transform.Find("Disclaimer");
        var cuerpo=marco?marco.GetComponentInChildren<TextMeshProUGUI>(true):null;
        if(!cuerpo)return;
        // El separador anterior atravesaba la primera línea al recomponer el texto.
        permiso.transform.Find("Separador")?.gameObject.SetActive(false);
        Extender(R(permiso.transform));
        // Compensar el borde transparente del pergamino de 800 × 524.
        const float ancho=660, alto=412;
        float dx=ancho*9/800, dy=alto*22.5f/524;
        Caja(marco,dx,dy,ancho,alto);
        Caja(cuerpo.transform,-dx,-dy-32,602,260);
        cuerpo.textPreprocessor=new FormatoAviso(cuerpo.textPreprocessor);
        Estilo(cuerpo,25,Marfil,Relato,TextAlignmentOptions.MidlineLeft,true);
        cuerpo.lineSpacing=-5;
        cuerpo.paragraphSpacing=25;
        foreach(var id in new[]{"DataNo","DataSi"})
        {
            var boton=permiso.transform.Find(id);
            if(!boton)continue;
            Caja(boton,id=="DataNo"?-129:129,136,196,54);
            var texto=boton.GetComponentInChildren<TextMeshProUGUI>(true);
            if(!texto)continue;
            Caja(texto.transform,0,0,174,43);
            Estilo(texto,26,Claro,Relato);
        }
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
        var pie=Caja(Nuevo(lista,"Comunidad"),304,-48,528,52,Vector2.zero);
        var version=Texto(lista,"Versión", -231,-48,364,46,24,Marfil,Datos,TextAlignmentOptions.Right,Vector2.right);
        traducciones.Add(()=>version.text=L("Prueba jugable","Playable demo","Demonstração","试玩版")+"    ·    v"+Application.version);
        foreach(var nombre in new[]{"Wishlist","Discord","Feedback"})
        {
            var b=canvas.Find(nombre);
            b.SetParent(pie,false);
            OcultarHijos(b);Control(b,pulso);
            int i=nombre=="Wishlist"?0:nombre=="Discord"?1:2;
            Caja(b,new[]{-170,0,163}[i],0,new[]{180,122,166}[i],52);
            var label=Texto(b,"Enlace",0,0,new[]{176,118,162}[i],46,26,Marfil,Relato);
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
                if(EventSystem.current) EventSystem.current.SetSelectedGameObject(atras.gameObject);
            });
        }
        decision.gameObject.SetActive(false);
        AnimarVentana(decision);
    }

    void CerrarDecision()
    {
        decision.gameObject.SetActive(false);
        Grupo(lista).interactable=true;
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(botones[primerViaje?2:5].gameObject);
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
        trazoGrupo.alpha=quieto?1:Curva(t/.24f);
        lumbre.color=Tinta(0xED8037,quieto?.43f:.43f+.07f*Mathf.Sin(t*2.0944f));
        float alfa=quieto?1:Curva(t/.24f);
        foreach(var g in portada)g.alpha=alfa;
        luzGrupo.alpha=trazoGrupo.alpha;
        for(int i=0;i<6;i++)
        {
            var b=botones[i];
            float a=quieto?1:Curva((t-.024f*i)/.24f);
            gruposFila[i].alpha=a*(b.interactable?1:.39f);
            float destino=i!=foco || !b.IsInteractable() ? 0 : cursores[i].Dentro ? 1 : .55f;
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
            if(zonas) idiomaZona=-1;
            else { CerrarHoja(); CerrarEstandarte(false); }
        }
        mostrando=visible;
        float t=visible ? Time.unscaledTime-entrada : 0;
        float dt=Time.unscaledDeltaTime;
        foreach(var tarea in animaciones)tarea(dt);
        if(zonas) AnimarRegion(t);
        else if(lista.gameObject.activeInHierarchy) AnimarMenu(t,dt);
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
    float actual;
    bool dentro, seleccionado;
    internal bool Dentro => dentro;
    void Activar() { if(boton.IsInteractable()) entrar?.Invoke(); }
    public void OnPointerEnter(PointerEventData e) { dentro=true; Activar(); }
    public void OnPointerExit(PointerEventData e) { dentro=false; }
    public void OnSelect(BaseEventData e) { seleccionado=true; if(!dentro)Activar(); }
    public void OnDeselect(BaseEventData e) { seleccionado=false; }
    void OnDisable() { dentro=seleccionado=false; }
    internal void Animar(float dt)
    {
        if(!isActiveAndEnabled)return;
        float destino=(dentro||seleccionado)&&boton.IsInteractable()?1:0;
        if(actual==destino)return;
        actual=Mathf.MoveTowards(actual,destino,dt*6);
        cambiar(.86f+.14f*actual);
    }
}

