using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static LibroUI;
using static BitacoraTextos;

internal sealed class PanelEventosCampania : MonoBehaviour
{
    internal sealed class Prueba
    {
        public string Tipo, Bien, Mal;
        public bool Porcentaje, BajoEsExito = true;
        public int Bono, Meta;
        public Personaje Participante;
        public Func<Personaje,int> Modificador;
        public int Probabilidad => Porcentaje ? (BajoEsExito ? Meta : 100-Meta) :
            Mathf.Clamp(21 + Bono - Meta, 0, 20) * 5;
    }

    const float Ancho = 1100, Alto = 658, Col = 436;
    static readonly Color Dorado = new Color32(217,179,126,255);
    static readonly Color MarfilPapel = new Color32(239,222,204,255);
    static readonly Color Menta = new Color32(191,213,169,255);
    static readonly Color Coral = new Color32(236,163,140,255);
    static readonly Dictionary<string,AudioClip> sonidos = new();
    EventosAdmin admin;
    TMP_SpriteAsset iconos;
    RectTransform lienzo, marco, izquierda, derecha;
    readonly RectTransform[] bandas=new RectTransform[5];
    float altoRelato;
    CanvasGroup grupo,entrada;
    AudioSource voz;
    CampaignManager campañaConAvisosPendientes;
    readonly List<BotonEventoCampania> botones = new();
    bool ocupado;
    float apertura;
    int elegida;
    string[] acciones, detalles;
    Prueba[] pruebas;
    string Exito => T("Éxito","Success","Sucesso","成功");
    string Fallo => T("Fallo","Failure","Falha","失败");
    string DC => T("CD","DC","CD","难度");
    internal bool MostrandoResultado { get; private set; }

    internal static PanelEventosCampania Crear(EventosAdmin admin, TMP_FontAsset fuenteOriginal, TMP_SpriteAsset iconos)
    {
        Canvas canvas = admin.GetComponentInParent<Canvas>();
        if (!canvas || !Arte("SelloMarco")) return null;
        var baseEvento = Caja(admin.transform,"Panel de eventos",0,0,1920,1080);
        var panel = baseEvento.gameObject.AddComponent<PanelEventosCampania>();
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.admin = admin;
        panel.iconos = iconos;
        panel.grupo = baseEvento.gameObject.AddComponent<CanvasGroup>();
        panel.voz = baseEvento.gameObject.AddComponent<AudioSource>();
        panel.voz.playOnAwake = false;
        panel.voz.spatialBlend = 0;
        panel.voz.ignoreListenerPause = true;
        var velo = baseEvento.gameObject.AddComponent<Image>();
        velo.color = new Color32(12,9,14,151);
        panel.marco = Caja(baseEvento,"El sello del destino",410,175,Ancho,Alto);
        // El sello central y las dos esquinas conservan su proporción a cualquier altura.
        var textura=Arte("SelloMarco").texture;
        float[] cortes={0,76,275,395,594,670};
        for(int i=0;i<panel.bandas.Length;i++)
        {
            var r=panel.bandas[i]=Caja(panel.marco,"Lacre y pergamino",0,0,0,0);
            var franja=r.gameObject.AddComponent<RawImage>();
            franja.texture=textura;
            franja.uvRect=new Rect(0,1-cortes[i+1]/670,1,(cortes[i+1]-cortes[i])/670);
            franja.raycastTarget=false;
        }
        panel.izquierda = Caja(panel.marco,"Relato",55,45,449,567);
        panel.derecha = Caja(panel.marco,"Decisiones",612,46,Col,564);
        panel.entrada=panel.derecha.gameObject.AddComponent<CanvasGroup>();
        panel.AltoMarco(Alto);
        return panel;
    }

    void Sonido(string nombre)
    {
        if(nombre=="Roce" || nombre=="Pulso"){SonidoInterfaz.Pedir(nombre);return;}
        if (!Application.isPlaying || !voz.isActiveAndEnabled) return;
        var clip = ClipSello(nombre);
        if (!clip) return;
        AjustesAudio.AplicarVolumenSfx(voz);
        voz.PlayOneShot(clip);
    }

    internal static AudioClip ClipSello(string nombre)
    {
        if (!sonidos.TryGetValue(nombre,out var clip) || !clip)
        {
            var asset = Resources.Load<TextAsset>("Sonidos/Sello"+nombre);
            if (!asset) return null;
            var pcm = asset.bytes;
            var samples = new float[pcm.Length/2];
            for(int i=0;i<samples.Length;i++) samples[i]=BitConverter.ToInt16(pcm,2*i)/32768f;
            clip = AudioClip.Create("Evento "+nombre,samples.Length,1,44100,false);
            clip.SetData(samples,0);
            sonidos[nombre]=clip;
        }
        return clip;
    }

    void LateUpdate()
    {
        if (!lienzo) return;
        var rt=(RectTransform)transform;
        var sc=lienzo.lossyScale;
        var padre=rt.parent.lossyScale;
        if (Mathf.Abs(padre.x)<.0001f || Mathf.Abs(padre.y)<.0001f) return;
        rt.sizeDelta=lienzo.rect.size;
        rt.position=lienzo.TransformPoint(lienzo.rect.center);
        rt.localScale=new Vector3(sc.x/padre.x,sc.y/padre.y,1);
        float k=EscalaInterfazCanvas.AjustarPanel(rt.rect, 1100, 658);
        float t=EscalaInterfazCanvas.Entrada(apertura);
        grupo.alpha=t;
        marco.anchorMin=marco.anchorMax=Vector2.one*.5f;
        marco.anchoredPosition=new Vector2(0,(36-10*(1-t))*k);
        marco.localScale=Vector3.one*(k*(.975f+.025f*t));
    }

    static void Limpiar(Transform p)
    {
        for(int i=p.childCount-1;i>=0;i--)
        {
            var hijo=p.GetChild(i);
            hijo.gameObject.SetActive(false);
            if(Application.isPlaying)Destroy(hijo.gameObject);else DestroyImmediate(hijo.gameObject);
        }
    }

    void OnDisable()
    {
        OcultarAyuda();
        StopAllCoroutines();
        ocupado=MostrandoResultado=false;
        var campaña=campañaConAvisosPendientes;
        campañaConAvisosPendientes=null;
        if(!campaña)return;
        var avisos=campaña.FinalizarBufferTextosFlotantesCampania();
        if(!campaña.isActiveAndEnabled)return;
        foreach(var aviso in avisos)
            campaña.GenerarTextoFlotanteCampaña(aviso.texto,aviso.color);
        campaña.LiberarTextosRecursosSuspendidos();
    }

    TextMeshProUGUI Letra(Transform p,string s,float x,float y,float w,float h,float pt,Color tinta,
        bool datos=false,bool centro=false,bool envolver=false)
    {
        var t=Texto(p,s,x,y,w,h,pt,tinta,centro?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft,false,envolver);
        TipografiaInterfaz.Asignar(t,datos?TipografiaInterfaz.Datos:TipografiaInterfaz.Nombre);
        if(iconos)t.spriteAsset=iconos;
        if(!datos){t.fontStyle=FontStyles.Bold;t.characterSpacing=-2;}
        t.fontSizeMin=Mathf.Min(pt,14);
        t.overflowMode=TextOverflowModes.Truncate;
        return t;
    }

    TextMeshProUGUI Parrafo(Transform p,string texto,float x,float y,float ancho,float tam,Color tinta,bool centro=false,bool relato=false)
    {
        if(admin.MencionaEstados)texto=EnlazarEstados(texto);
        var t=Letra(p,texto,x,y,ancho,50,tam,tinta,!relato,centro,true);
        if(texto.Contains("<link=\"caravana-"))
        {
            t.raycastTarget=true;
            var enlaces=t.gameObject.AddComponent<EnlacesEstadoEvento>();
            enlaces.panel=this;
            enlaces.texto=t;
        }
        if(relato){t.fontStyle=FontStyles.Normal;t.characterSpacing=0;}
        t.enableAutoSizing=false;
        t.fontSize=tam;
        EscaladoFuentesGlobal.RegistrarTamanoBase(t);
        t.alignment=centro?TextAlignmentOptions.Top:TextAlignmentOptions.TopLeft;
        t.overflowMode=TextOverflowModes.Overflow;
        float alto=Mathf.Ceil(t.GetPreferredValues(t.text,ancho,Mathf.Infinity).y)+4;
        Lugar(t.rectTransform,x,y,ancho,alto);
        return t;
    }

    GameObject ayudaEstado;
    EnlacesEstadoEvento origenAyuda;
    string enlaceActual;

    static string EnlazarEstados(string texto)
    {
        if(string.IsNullOrEmpty(texto))return "";
        foreach(TipoEstadoCaravana tipo in Enum.GetValues(typeof(TipoEstadoCaravana)))
        {
            string nombre=ManagerListaEstadosCaravana.NombreTraducido(tipo);
            if(string.IsNullOrEmpty(nombre))continue;
            string patron=System.Text.RegularExpressions.Regex.Escape(nombre);
            // Los relatos antiguos y el HUD usan variantes del mismo nombre.
            if(tipo==TipoEstadoCaravana.Vigilante)patron+="|Vigilant|Watchful|警戒";
            if(tipo==TipoEstadoCaravana.Descuidados)patron+="|Descuidada|疏于防备";
            if(tipo==TipoEstadoCaravana.Acobardados)patron+="|Acobardada|Acovardados|Doubtful|怯战";
            if(tipo==TipoEstadoCaravana.Aletargados)patron+="|Aletargada|Letárgicos|Letárgica|迟滞";
            if(tipo==TipoEstadoCaravana.Desmotivacion)patron+="|士气低落";
            if(tipo==TipoEstadoCaravana.Compromiso)patron+="|尽责";
            if(tipo==TipoEstadoCaravana.Inspiracion)patron+="|鼓舞";
            if(tipo==TipoEstadoCaravana.Presteza)patron+="|迅捷";
            if(TRADU.i==null || TRADU.i.nIdioma!=TRADU.IdiomaChinoSimplificado)
                patron=@"\b(?:"+patron+@")\b";
            texto=System.Text.RegularExpressions.Regex.Replace(texto,patron,"<link=\"caravana-"+(int)tipo+"\"><u>$0</u></link>");
        }
        return texto;
    }

    internal void OcultarAyuda(EnlacesEstadoEvento origen=null)
    {
        if(origen && origen!=origenAyuda)return;
        if(ayudaEstado){ayudaEstado.SetActive(false);Destroy(ayudaEstado);}
        enlaceActual=null;
        origenAyuda=null;
    }

    internal void Consultar(EnlacesEstadoEvento origen,PointerEventData e)
    {
        var t=origen.texto;
        int indice=TMP_TextUtilities.FindIntersectingLink(t,e.position,e.enterEventCamera);
        string id=indice<0?null:t.textInfo.linkInfo[indice].GetLinkID();
        if(id==null || !id.StartsWith("caravana-") || !int.TryParse(id.Substring(9),out int valor))
        {
            OcultarAyuda(origen);
            return;
        }
        if(id==enlaceActual && origen==origenAyuda)return;
        OcultarAyuda();
        origenAyuda=origen;
        enlaceActual=id;
        var tipo=(TipoEstadoCaravana)valor;
        float x=t.transform.IsChildOf(derecha)?105:615;
        var borde=Imagen(marco,"Estado de la caravana",x,204,380,140,null,new Color32(135,99,67,255));
        ayudaEstado=borde.gameObject;
        ayudaEstado.AddComponent<CanvasGroup>().blocksRaycasts=false;
        var fondo=Imagen(borde.transform,"Fondo",1,1,378,138,null,new Color32(32,22,24,255));
        Letra(fondo.transform,T("Estado de la caravana","Caravan status","Estado da caravana","车队状态"),16,9,346,24,16,Dorado,true);
        Letra(fondo.transform,ManagerListaEstadosCaravana.NombreTraducido(tipo),16,35,346,32,23,MarfilPapel);
        var desc=Parrafo(fondo.transform,ManagerListaEstadosCaravana.DescripcionTraducida(tipo),16,72,346,18,Suave);
        float alto=desc.rectTransform.rect.height+90;
        Lugar(borde.rectTransform,x,204,380,alto+2);
        Lugar(fondo.rectTransform,1,1,378,alto);
    }

    // Cada columna tiene su propio desplazamiento si el relato o la traducción lo requieren.
    RectTransform Columna(RectTransform zona)
    {
        var vista=Caja(zona,"Lectura",0,0,zona.rect.width,zona.rect.height);
        vista.gameObject.AddComponent<Image>().color=Color.clear;
        vista.gameObject.AddComponent<RectMask2D>();
        var scroll=vista.gameObject.AddComponent<ScrollRect>();
        scroll.viewport=vista;
        scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity=36;
        scroll.content=Caja(vista,"Contenido",0,0,vista.rect.width,vista.rect.height);
        return scroll.content;
    }

    void Ajustar(RectTransform contenido,float alto)
    {
        var vista=(RectTransform)contenido.parent;
        var scroll=vista.GetComponent<ScrollRect>();
        float disponible=vista.rect.height;
        scroll.vertical=alto>disponible;
        Lugar(contenido,0,Mathf.Max(0,(disponible-alto)*.5f),vista.rect.width,alto);
        if(!scroll.vertical)return;
        var pista=Imagen(vista.parent,"Desplazamiento",vista.rect.width+10,0,5,disponible,null,new Color(0,0,0,.4f),true);
        var asa=Imagen(pista.transform,"Indicador",0,0,5,20,null,Dorado,true);
        Cubrir(asa.rectTransform);
        var barra=pista.gameObject.AddComponent<Scrollbar>();
        barra.direction=Scrollbar.Direction.BottomToTop;
        barra.handleRect=asa.rectTransform;
        barra.targetGraphic=asa;
        scroll.verticalScrollbar=barra;
        scroll.verticalNormalizedPosition=1;
    }

    void Encabezado(RectTransform p,string titulo)
    {
        var t=Letra(p,titulo.ToUpperInvariant(),36,2,Col-72,30,15,Dorado,true,true);
        t.characterSpacing=11;
        float largo=Mathf.Clamp((Col-t.preferredWidth)/2-14,14,112);
        Raya(p,0,17,largo);
        Raya(p,Col-largo,17,largo);
    }

    void Relato(string titulo,string cuerpo)
    {
        var p=Columna(izquierda);
        var cm=CampaignManager.Instance;
        string region=cm && cm.scAtributosZona && cm.scAtributosZona.txtNombreZona ?
            cm.scAtributosZona.txtNombreZona.text : T("Caravana","Caravan","Caravana","车队");
        var zona=Letra(p,region.ToUpperInvariant()+(cm?"   ·   "+BitacoraTextos.Dia+" "+cm.numeroTurno:""),1,49,446,24,15,Dorado,true);
        zona.characterSpacing=10;
        Imagen(p,"Rama",0,0,126,38,Arte("SelloRama"),Color.white);
        Letra(p,titulo,0,74,448,66,45,new Color32(255,229,195,255));
        float y=151;
        bool inicial=true;
        foreach(string bloque in cuerpo.Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries))
        {
            string s=bloque.Trim();
            if(s.Length==0)continue;
            if(inicial && char.IsLetter(s[0]) && s[0]<0x300)
                s="<color=#efc281><size=188%>"+s[0]+"</size></color>"+s.Substring(1);
            inicial=false;
            var t=Parrafo(p,s,0,y,447,22,MarfilPapel,false,true);
            y+=t.rectTransform.rect.height+12;
        }
        altoRelato=y-12;
        Ajustar(p,altoRelato);
    }

    static string Signo(int n) => n>=0 ? "+"+n : "−"+Mathf.Abs(n);
    string Iconos(string s) => iconos && !string.IsNullOrEmpty(s) && !s.Contains("<sprite") ?
        TextoRecursosCampania.FormatearRecursos(s,true) : s;
    static string Clase(Personaje p) => p ? btnPersonaje.ObtenerNombreClaseTraducido(p) : "";
    void Foto(Transform padre,Sprite sprite,float x,float y,float ancho,float alto,Personaje persona)
    {
        var corte=Caja(padre,"Retrato",x,y,ancho,alto);
        corte.gameObject.AddComponent<RectMask2D>();
        float h=Mathf.Max(alto,ancho*sprite.rect.height/Mathf.Max(1,sprite.rect.width));
        float w=h*sprite.rect.width/Mathf.Max(1,sprite.rect.height);
        var imagen=Imagen(corte,"Participante",(ancho-w)/2,0,w,h,sprite,Color.white);
        imagen.gameObject.AddComponent<FundidoSello>().visible=alto/h;
        if(persona)
        {
            imagen.raycastTarget=true;
            FichaPersonajeCampania.AñadirHover(imagen.gameObject,persona,corte);
        }
    }

    BotonEventoCampania Boton(RectTransform r,TextMeshProUGUI titulo,Action accion,bool continuar=false)
    {
        var baseBoton=r.gameObject.AddComponent<Image>();
        baseBoton.sprite=Arte(continuar?"SelloContinuar":"SelloOpcion");
        var luz=Imagen(r,"Luz",0,0,r.rect.width,r.rect.height,Arte(continuar?"SelloContinuar":"SelloFoco"),Color.clear);
        luz.transform.SetAsFirstSibling();
        var b=r.gameObject.AddComponent<BotonEventoCampania>();
        b.targetGraphic=baseBoton;
        b.transition=Selectable.Transition.None;
        Coroutine cambio=null;
        b.FocoSello=activo=>{
            if(!r || !isActiveAndEnabled || !r.gameObject.activeInHierarchy)return;
            if(activo)Sonido("Roce");
            if(cambio!=null)StopCoroutine(cambio);
            cambio=StartCoroutine(Iluminar(luz,titulo,activo));
        };
        b.onClick.AddListener(()=>{if(b && b.IsInteractable() && b.isActiveAndEnabled)accion();});
        botones.Add(b);
        return b;
    }

    IEnumerator Iluminar(Image placa,TMP_Text texto,bool activo)
    {
        var inicial=placa.color;
        var tinta=texto.color;
        float inicio=Time.unscaledTime;
        while(placa && texto)
        {
            float f=Mathf.SmoothStep(0,1,(Time.unscaledTime-inicio)/.22f);
            placa.color=Color.Lerp(inicial,activo?Color.white:Color.clear,f);
            texto.color=Color.Lerp(tinta,activo?new Color32(255,223,152,255):MarfilPapel,f);
            if(f>=1)yield break;
            yield return null;
        }
    }

    void Medidor(Transform r,float x,float y,float ancho,int porcentaje,bool riesgo)
    {
        float valor=ancho*porcentaje/100;
        Imagen(r,"Base",x,y,ancho,4,null,riesgo?new Color32(191,121,102,255):new Color32(19,11,10,255));
        Imagen(r,"Probabilidad",x,y,valor,4,null,riesgo?Menta:Dorado);
    }

    float Opcion(RectTransform p,int i,float y,Sprite foto,string nombre,Personaje persona,Prueba prueba,bool compartida,bool reloj)
    {
        if(acciones[i]==null)return y;
        var r=Caja(p,i==0?"Opción A":i==1?"Opción B":"Opción C",0,y,Col,118);
        bool dado=prueba!=null&&!prueba.Porcentaje;
        float margen=foto?120:21;
        float ancho=Col-margen-19;
        if(foto)Foto(r,foto,6,4,102,110,persona);
        if(persona && prueba!=null && admin.PuedeDelegar && admin.Candidatos(i).Count>1)
        {
            var cambiar=Imagen(r,"Cambiar participante",6,4,102,110,null,Color.clear);
            cambiar.raycastTarget=true;
            FichaPersonajeCampania.AñadirHover(cambiar.gameObject,persona,cambiar.rectTransform);
            var pie=Imagen(cambiar.transform,"Indicador",0,84,102,26,null,new Color32(25,17,19,220));
            Letra(pie.transform,T("Cambiar","Change","Trocar","更换"),2,0,98,26,16,Dorado,true,true);
            var boton=cambiar.gameObject.AddComponent<Button>();
            boton.targetGraphic=pie;
            boton.onClick.AddListener(()=>AbrirSelector(i,p));
        }
        if(!foto && (reloj || prueba?.Porcentaje==true))
        {
            Imagen(r,"Glifo",20,18,43,43,Arte(reloj?"SelloTiempo":"SelloCarro"),Color.white);
            margen+=56;
        }
        var titulo=Letra(r,acciones[i],margen,foto?8:16,Col-margen-(dado?103:34),42,27,MarfilPapel);
        float fin=foto?117:68;
        if(foto)
        {
            string sub=nombre==acciones[i]?Clase(persona):nombre;
            Letra(r,sub,margen,43,ancho-(dado?76:0),24,16,Suave,true);
        }
        if(dado)
        {
            Letra(r,prueba.Tipo+" "+Signo(prueba.Bono),margen,69,ancho-73,26,17,MarfilPapel,true);
            Medidor(r,margen,101,ancho-79,prueba.Probabilidad,false);
            Letra(r,prueba.Probabilidad+" %",Col-98,29,83,37,27,Dorado,false,true);
            Letra(r,T("de éxito","success","de sucesso","成功率"),Col-100,65,86,23,15,Suave,true,true);
            fin=118;
        }
        else
        {
            var punto=Imagen(r,"Rombo",Col-31,33,8,8,null,Dorado);
            punto.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        if(prueba!=null && prueba.Porcentaje)
        {
            Medidor(r,21,fin,Col-42,prueba.Probabilidad,true);
            fin+=14;
            string info="<color=#D9B37E>"+prueba.Meta+" % "+prueba.Tipo+"</color>\n"+
                "<color=#BFD5A9>"+prueba.Probabilidad+" %   "+Iconos(prueba.Bien)+"</color>\n"+
                "<color=#ECA38C>"+(100-prueba.Probabilidad)+" %   "+Iconos(prueba.Mal)+"</color>";
            fin+=Parrafo(r,info,21,fin,Col-42,18,MarfilPapel).rectTransform.rect.height+15;
        }
        else if(!compartida)
        {
            string desc=detalles[i];
            if(dado)desc="<color=#BFD5A9>"+Exito+"    "+Iconos(prueba.Bien)+"</color>\n<color=#ECA38C>"+Fallo+"    "+Iconos(prueba.Mal)+"</color>";
            if(!string.IsNullOrWhiteSpace(desc))
            {
                Raya(r,21,fin,Col-42);
                fin+=13;
                fin+=Parrafo(r,desc,21,fin,Col-42,18,MarfilPapel).rectTransform.rect.height+13;
            }
        }
        fin=Mathf.Max(fin,84);
        Lugar(r,0,y,Col,fin);
        Boton(r,titulo,()=>Elegir(i));
        return y+fin+13;
    }

    void AbrirSelector(int indice,RectTransform opciones)
    {
        if(ocupado || MostrandoResultado)return;
        OcultarAyuda();
        var vista=opciones.parent.gameObject;
        var barra=vista.GetComponent<ScrollRect>().verticalScrollbar;
        if(barra)barra.gameObject.SetActive(false);
        vista.SetActive(false);
        var menu=Caja(derecha,"Elegir participante",0,0,Col,564);
        var volver=Caja(menu,"Volver",0,0,Col,52);
        var titulo=Letra(volver,T("Volver","Back","Voltar","返回"),0,0,Col,52,21,Dorado,false,true);
        int inicial=botones.Count;
        Boton(volver,titulo,()=>{
            menu.gameObject.SetActive(false);
            Destroy(menu.gameObject);
            botones.RemoveRange(inicial,botones.Count-inicial);
            vista.SetActive(true);
            if(barra)barra.gameObject.SetActive(true);
        },true);
        var lista=Columna(Caja(menu,"Héroes sanos",0,64,Col,500));
        float y=0;
        foreach(var candidato in admin.Candidatos(indice))
        {
            var fila=Caja(lista,"Elegir héroe",0,y,Col,85);
            if(candidato.spRetrato)Foto(fila,candidato.spRetrato,9,4,72,77,candidato);
            var nombre=Letra(fila,candidato.sNombre,94,8,235,34,23,MarfilPapel);
            Letra(fila,Clase(candidato),94,41,232,30,17,Suave,true);
            Letra(fila,admin.ProbabilidadCon(candidato,pruebas[indice])+" %",330,17,92,50,24,Dorado,false,true);
            Boton(fila,nombre,()=>admin.CambiarParticipante(indice,candidato));
            y+=94;
        }
        Ajustar(lista,y);
    }

    internal void Mostrar(string nombreEvento,string textoRelato,string accionA,string detalleA,string accionB,
        string detalleB,Sprite imagenIzquierda,string nombreIzquierdo,Sprite imagenDerecha,string nombreDerecho,
        List<Prueba> tiradas,Personaje uno,Personaje dos,int id,string accionC=null,string detalleC=null)
    {
        OcultarAyuda();
        StopAllCoroutines();
        // La bitácora se escribe en el momento. Solo se difieren los avisos del mapa.
        if(!campañaConAvisosPendientes && CampaignManager.Instance){
            campañaConAvisosPendientes=CampaignManager.Instance;
            campañaConAvisosPendientes.ComenzarBufferTextosFlotantesCampania();
        }
        AltoMarco(Alto);
        Lugar(derecha,612,46,Col,564);
        entrada.alpha=1;
        ocupado=MostrandoResultado=false;
        botones.Clear();
        Limpiar(izquierda);Limpiar(derecha);
        acciones=new[]{accionA,accionB,accionC};
        detalles=new[]{detalleA,detalleB,detalleC};
        pruebas=new Prueba[2];
        for(int i=0;i<tiradas.Count && i<2;i++)
        {
            var prueba=tiradas[i];
            // Río contaminado y otras alternativas con riesgo en la segunda decisión.
            int opcion=tiradas.Count==1 && (accionA==null || id is 8 or IdsEventoCampania.FiebreEnLosCarros or IdsEventoCampania.Rafagas) ? 1 : i;
            pruebas[opcion]=prueba;
        }
        apertura=Time.unscaledTime;
        LateUpdate();
        Relato(nombreEvento,textoRelato);
        var p=Columna(derecha);
        var a=pruebas[0];var b=pruebas[1];
        var principal=a??b;
        bool dado=principal!=null && !principal.Porcentaje;
        bool par=dado && a!=null && b!=null;
        bool iguales=par && a.Bien==b.Bien && a.Mal==b.Mal;
        bool comun=iguales || (dado&&!par);
        Encabezado(p,par && id==14?
            T("¿Quién guiará a los bueyes?","Who will lead the oxen?","Quem guiará os bois?","谁来牵牛？"):
            T("Decisión de la caravana","Caravan decision","Decisão da caravana","车队抉择"));
        float y=56;
        // Sólo emparejar retratos y opciones si la elección realmente es entre personajes.
        if(principal==null && (imagenIzquierda || imagenDerecha) && !(accionA==nombreIzquierdo && accionB==nombreDerecho && imagenIzquierda && imagenDerecha))
        {
            bool pareja=imagenIzquierda && imagenDerecha;
            void Testigo(Sprite retrato,string nombre,float x,Personaje participante)
            {
                if(!retrato)return;
                Foto(p,retrato,x,y,82,88,participante);
                Letra(p,nombre,x+88,y+21,121,42,23,MarfilPapel);
            }
            Testigo(imagenIzquierda,nombreIzquierdo,pareja?0:110,uno);
            Testigo(imagenDerecha,nombreDerecho,pareja?223:110,dos);
            imagenIzquierda=imagenDerecha=null;
            y+=108;
        }
        if(dado)
        {
            Imagen(p,"Prueba",0,y+4,44,44,Arte("SelloDado"),Color.white);
            string tipoEncabezado = id==IdsEventoCampania.DosMiradas && par
                ? a.Tipo+" / "+b.Tipo : principal.Tipo;
            Letra(p,T("Prueba de ","Check · ","Teste de ","检定 · ")+tipoEncabezado,59,y-3,293,36,25,MarfilPapel);
            Letra(p,"1d20 + "+tipoEncabezado+" · "+T("Se necesita ","Target ","Mínimo ","目标 ")+principal.Meta+"+",59,y+31,296,25,16,Suave,true);
            var dc=Imagen(p,"Umbral",362,y+7,70,37,null,new Color32(14,11,13,170));
            Letra(dc.transform,DC+" "+principal.Meta,2,0,66,37,18,Dorado,true,true);
            dc.raycastTarget=true;
            var ayuda=Imagen(izquierda,"Dificultad",98,85,398,120,null,new Color32(130,92,61,255));
            var baseAyuda=Imagen(ayuda.transform,"Fondo",1,1,396,118,null,new Color32(32,22,24,255));
            var cuerpo=Parrafo(baseAyuda.transform,T(
                "La dificultad es el mínimo que tenés que alcanzar. Se suma el valor de {0} al resultado de un dado de 20 caras.",
                "Difficulty is the minimum target. Add {0} to the roll of a twenty-sided die.",
                "A dificuldade é o mínimo necessário. Some {0} ao resultado de um dado de 20 lados.",
                "难度是需要达到的最小值。将{0}加到二十面骰的结果上。").Replace("{0}",tipoEncabezado),15,12,366,18,MarfilPapel);
            float h=cuerpo.rectTransform.rect.height+24;
            Lugar(ayuda.rectTransform,98,85,398,h+2);
            Lugar(baseAyuda.rectTransform,1,1,396,h);
            ayuda.gameObject.SetActive(false);
            var foco=dc.gameObject.AddComponent<EventTrigger>();
            void Escuchar(EventTriggerType evento,bool mostrar)
            {
                var e=new EventTrigger.Entry{eventID=evento};
                e.callback.AddListener(_=>{if(ayuda)ayuda.gameObject.SetActive(mostrar && !ocupado);});
                foco.triggers.Add(e);
            }
            Escuchar(EventTriggerType.PointerEnter,true);
            Escuchar(EventTriggerType.PointerExit,false);
            y+=75;
        }
        y=Opcion(p,0,y,imagenIzquierda,nombreIzquierdo,uno,a,comun && a!=null,false);
        y=Opcion(p,1,y,imagenDerecha,nombreDerecho,dos,b,comun && b!=null,a!=null && b==null &&
            (accionB==T("Esperar","Wait","Esperar","等待") || accionB==T("Rodear","Go around","Contornar","绕行")));
        y=Opcion(p,2,y,null,null,null,null,false,false);
        if(comun)
        {
                Raya(p,0,y+11,Col);y+=26;
                var t=Letra(p,(par?"":acciones[a!=null?0:1]+"  ·  ")+T("CONSECUENCIAS","CONSEQUENCES","CONSEQUÊNCIAS","后果"),0,y,Col,24,15,Dorado,true);
                t.characterSpacing=11;y+=32;
                foreach(bool bien in new[]{true,false})
                {
                    var color=bien?Menta:Coral;
                    Imagen(p,"Resultado",1,y+4,20,20,Arte(bien?"SelloSi":"SelloNo"),color);
                    Letra(p,bien?Exito:Fallo,29,y,70,28,19,color,true);
                    y+=Mathf.Max(32,Parrafo(p,Iconos(bien?principal.Bien:principal.Mal),107,y,Col-108,19,MarfilPapel).rectTransform.rect.height);
                }
        }
        Ajustar(p,y);
        if(principal==null && botones.Count==1)
            AltoMarco(Mathf.Clamp(Mathf.Max(altoRelato,y)+135,440,Alto));
    }

    // Mantener ancho, cuerpo tipográfico y posición de ambas columnas respecto al centro.
    void AltoMarco(float alto)
    {
        marco.sizeDelta=new Vector2(Ancho,alto);
        float y=-6;
        for(int i=0;i<bandas.Length;i++)
        {
            float h=i==2?120:i==0 || i==4?76:(alto+12-272)*.5f;
            Lugar(bandas[i],-6,y,Ancho+12,h);
            y+=h;
        }
        float recorte=(Alto-alto)*.5f;
        Lugar(izquierda,55,45-recorte,449,567);
        Lugar(derecha,612,46-recorte,Col,564);
    }

    void Elegir(int i)
    {
        if(ocupado || MostrandoResultado || i<0 || i>=acciones.Length || acciones[i]==null)return;
        ocupado=true;
        elegida=i;
        Sonido("Pulso");
        foreach(var b in botones)if(b)b.interactable=false;
        admin.RegistrarSituacion();
        if(i==0)admin.ElegirOpcionA();
        else if(i==1)admin.ElegirOpcionB();
        else admin.ElegirSinReponerHerramientas(acciones[i]);
        if(!MostrandoResultado && isActiveAndEnabled)
        {
            ocupado=false;
            foreach(var b in botones)if(b)b.interactable=true;
        }
    }

    internal bool EsperarCierre()
    {
        if(MostrandoResultado)return true;
        if(!ocupado || !admin.EsDecision)return false;
        MostrandoResultado=true;
        StartCoroutine(Resolver(0,0,0,true,admin.Desenlace(elegida==0,elegida==2),acciones[elegida],null,false));
        return true;
    }

    internal void Revelar(int valor,int bono,int meta,bool bien,string efecto,string tipo,Personaje persona,bool porcentaje)
    {
        if(!isActiveAndEnabled || MostrandoResultado)return;
        MostrandoResultado=true;
        StartCoroutine(Resolver(valor,bono,meta,bien,efecto,tipo,persona,porcentaje));
    }

    IEnumerator Aparecer(CanvasGroup g,float tiempo)
    {
        var r=(RectTransform)g.transform;
        Vector2 fin=r.anchoredPosition;
        float inicio=Time.unscaledTime;
        while(g)
        {
            float f=AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes?1:Mathf.Clamp01((Time.unscaledTime-inicio)/tiempo);
            g.alpha=1-Mathf.Pow(1-f,3);
            r.anchoredPosition=fin+Vector2.down*(6*(1-g.alpha));
            if(f>=1)yield break;
            yield return null;
        }
    }

    IEnumerator Resolver(int valor,int bono,int meta,bool bien,string efecto,string tipo,Personaje persona,bool porcentaje)
    {
        AltoMarco(Alto);
        Limpiar(derecha);
        botones.Clear();
        bool dado=valor>0;
        var p=Columna(derecha);
        Encabezado(p,!dado?T("Decisión tomada","Decision made","Decisão tomada","已决定"):
            porcentaje?tipo:T("Prueba de ","Check · ","Teste de ","检定 · ")+tipo);
        StartCoroutine(Aparecer(entrada,.33f));
        if(persona && persona.spRetrato)Foto(p,persona.spRetrato,92,52,68,70,persona);
        else Imagen(p,"Emblema",96,60,48,48,Arte(dado?"SelloCarro":"SelloTiempo"),Color.white);
        Letra(p,persona?persona.sNombre:acciones[elegida],169,55,260,37,26,MarfilPapel);
        string descripcion=porcentaje?meta+" % "+pruebas[elegida]?.Tipo:
            Clase(persona)+" · "+tipo+" "+Signo(bono)+" · "+DC+" "+meta;
        if(dado)Letra(p,descripcion,169,91,260,35,17,Suave,true,false,true);
        var aviso=Letra(p,T("Resolviendo…","Resolving…","Resolvendo…","结算中…"),0,399,Col,40,18,Suave,true,true);
        if(dado)
        {
            var atlas=Arte(porcentaje?"SelloPorcentaje":"SelloGiro");
            var dadoUI=Caja(p,"Tirada",113,123,210,184).gameObject.AddComponent<RawImage>();
            dadoUI.texture=atlas.texture;
            dadoUI.raycastTarget=false;
            var cifra=Letra(p,"",169,181,98,68,porcentaje?42:30,MarfilPapel,false,true);
            cifra.enableAutoSizing=false;cifra.fontSize=porcentaje?42:30;
            Sonido("Tirar");
            float inicio=Time.unscaledTime;
            int previo=-1;
            while(true)
            {
                float t=AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes?1:Mathf.Clamp01((Time.unscaledTime-inicio)/1.53f);
                int cuadro=Mathf.RoundToInt(t*35);
                if(!porcentaje)dadoUI.uvRect=new Rect((cuadro%6)/6f,(5-cuadro/6)/6f,1/6f,1/6f);
                else dadoUI.rectTransform.localRotation=Quaternion.Euler(0,0,-458.37f*(1-t)*(1-t));
                int numero=t>.78f?valor:1+(int)(t*1530/65*7)%(porcentaje?100:20);
                if(numero!=previo)cifra.text=numero.ToString();
                previo=numero;
                aviso.alpha=AccessibilitySettings.ReduceFlashes?1:.7f+.3f*Mathf.Sin(t*4);
                if(t>=1)break;
                yield return null;
            }
            string suma=porcentaje?valor+" / 100   ·   "+meta+" %":
                valor+" "+Signo(bono)+" = <color=#FFE1A3>"+(valor+bono)+"</color>    ·    "+DC+" "+meta;
            Letra(p,suma,0,309,Col,40,22,Suave,true,true);
            yield return new WaitForSecondsRealtime(.67f);
        }
        else yield return new WaitForSecondsRealtime(.45f);
        aviso.gameObject.SetActive(false);
        Sonido(bien?"Bien":"Mal");
        float y=dado?351:133;
        var color=bien?Menta:Coral;
        if(dado)
        {
            var titulo=Letra(p,bien?Exito:Fallo,0,y,Col,54,35,color,false,true);
            TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);
            titulo.characterSpacing=6;
            StartCoroutine(Aparecer(titulo.gameObject.AddComponent<CanvasGroup>(),.48f));
            y+=58;
        }
        yield return new WaitForSecondsRealtime(.18f);
        efecto=(efecto??"").Trim();
        if(dado)
        {
            string rotulo=bien?Exito:Fallo;
            if(efecto.StartsWith(rotulo+":",StringComparison.OrdinalIgnoreCase) ||
               efecto.StartsWith(rotulo+"：",StringComparison.OrdinalIgnoreCase))
                efecto=efecto.Substring(rotulo.Length+1).TrimStart();
            if(efecto.Length>0 && char.IsLower(efecto[0]))efecto=char.ToUpper(efecto[0])+efecto.Substring(1);
        }
        var resultado=Parrafo(p,Iconos(efecto),12,y,Col-24,20,MarfilPapel,true,true);
        StartCoroutine(Aparecer(resultado.gameObject.AddComponent<CanvasGroup>(),.38f));
        y+=resultado.rectTransform.rect.height+16;
        yield return new WaitForSecondsRealtime(.27f);
        var seguir=Caja(p,"Continuar",98,y,240,52);
        var etiqueta=Letra(seguir,T("Continuar","Continue","Continuar","继续")+"  ›",7,0,226,52,21,Dorado,false,true);
        Boton(seguir,etiqueta,()=>{
            if(!MostrandoResultado)return;
            MostrandoResultado=false;
            // La fuente compartida sigue activa después de cerrar el evento.
            LibroUI.Sonar("Pulso",true);
            admin.FinalizarDecision();
        },true);
        Ajustar(p,y+55);
        StartCoroutine(Aparecer(seguir.gameObject.AddComponent<CanvasGroup>(),.4f));
    }
}

// Atenúa la base del recorte sin modificar el sprite del personaje.
internal sealed class FundidoSello : BaseMeshEffect
{
    internal float visible=1;
    public override void ModifyMesh(VertexHelper vh)
    {
        if(!IsActive() || vh.currentVertCount!=4)return;
        var a=new UIVertex();var b=new UIVertex();var c=new UIVertex();var d=new UIVertex();
        vh.PopulateUIVertex(ref a,0);vh.PopulateUIVertex(ref b,1);
        vh.PopulateUIVertex(ref c,2);vh.PopulateUIVertex(ref d,3);
        vh.Clear();
        void Nivel(float t,byte alfa)
        {
            var iz=b;var de=c;
            iz.position=Vector3.Lerp(b.position,a.position,t);de.position=Vector3.Lerp(c.position,d.position,t);
            iz.uv0=Vector4.Lerp(b.uv0,a.uv0,t);de.uv0=Vector4.Lerp(c.uv0,d.uv0,t);
            iz.color.a=de.color.a=alfa;
            vh.AddVert(iz);vh.AddVert(de);
        }
        Nivel(0,255);Nivel(.7f*visible,255);Nivel(visible,0);
        for(int i=0;i<=2;i+=2){vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i+1,i+3,i+2);}
    }
}

internal sealed class EnlacesEstadoEvento : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    internal PanelEventosCampania panel;
    internal TMP_Text texto;
    internal static string TextoEstado(TipoEstadoCaravana tipo) =>
        "<link=\"caravana-" + (int)tipo + "\"><u>" + ManagerListaEstadosCaravana.NombreTraducido(tipo) + "</u></link>";

    internal static void VincularFueraDeEvento(TMP_Text texto)
    {
        if (!texto || string.IsNullOrEmpty(texto.text) || !texto.text.Contains("<link=\"caravana-")) return;
        texto.raycastTarget = true;
        var enlaces = texto.GetComponent<EnlacesEstadoEvento>();
        if (!enlaces) enlaces = texto.gameObject.AddComponent<EnlacesEstadoEvento>();
        enlaces.texto = texto;
    }

    public void OnPointerEnter(PointerEventData e) => Consultar(e);
    public void OnPointerMove(PointerEventData e) => Consultar(e);
    public void OnPointerExit(PointerEventData e) => Ocultar();
    void OnDisable() => Ocultar();

    void Consultar(PointerEventData e)
    {
        if (panel) { panel.Consultar(this, e); return; }
        if (!texto || !TooltipStats.Instance) return;
        int indice = TMP_TextUtilities.FindIntersectingLink(texto, e.position, e.enterEventCamera);
        string id = indice < 0 ? null : texto.textInfo.linkInfo[indice].GetLinkID();
        if (id == null || !id.StartsWith("caravana-") || !int.TryParse(id.Substring(9), out int valor)
            || !System.Enum.IsDefined(typeof(TipoEstadoCaravana), valor))
        {
            Ocultar();
            return;
        }
        var tipo = (TipoEstadoCaravana)valor;
        string encabezado = BitacoraTextos.T("Estado de la caravana", "Caravan status", "Estado da caravana", "商队状态");
        TooltipStats.Instance.Mostrar(this, "<b>" + encabezado + "</b>\n<b>"
            + ManagerListaEstadosCaravana.NombreTraducido(tipo) + "</b>\n"
            + ManagerListaEstadosCaravana.DescripcionTraducida(tipo), e.position, estadoPersonaje: true);
    }

    void Ocultar()
    {
        if (panel) panel.OcultarAyuda(this);
        else if (TooltipStats.Instance) TooltipStats.Instance.OcultarDe(this);
    }
}
