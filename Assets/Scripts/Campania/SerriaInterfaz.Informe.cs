using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

public sealed partial class SerriaInterfaz
{
    static readonly Color vino=new Color32(115,39,35,255), sepia=new Color32(61,42,28,255),
        tintaVerde=new Color32(43,78,63,255), dorado=new Color32(255,211,128,255);
    static readonly string[] claves={"F0C179","BBD8AD","9DCBDA","DFC1A0","DC8986"};
    RectTransform libro;
    Material bordeLibro;
    TMP_FontAsset cardo;
    TMP_Text saldo, plazas, pendientes, sinPlaza;
    AudioSource cancion, ambiente, efectos;
    AudioClip pasar, entrada, confirmar;
    float volumenTema, volumenPuerto;
    CanvasGroup grupoFicha,grupoLibro,grupoCiudad;
    float inicioCiudad;
    float inicioFicha,inicioLibro,pulso,objetivo,visible;
    readonly List<Realce> controles=new();

    RectTransform glosa;
    TMP_Text significado;
    int concepto=-1;

    void CrearGlosa()
    {
        glosa=ColorPlano(cabecera,"Ayuda",0,68,424,106,bronce).rectTransform;
        ColorPlano(glosa,"Interior",2,2,420,102,tinta);
        significado=Texto(glosa,"",18,8,388,90,21,papel,TextAlignmentOptions.Left);
        if(cardo)significado.font=cardo;
        glosa.gameObject.SetActive(false);
    }

    void ConsultarCifra(Vector2 local)
    {
        int id=local.y>=388+margen&&local.y<=450+margen?Mathf.FloorToInt((local.x+757)/300):-1;
        if(id>=5||id<0)id=-1;
        if(id==concepto)return;
        if(concepto>=0)cifras[concepto].color=papel;
        concepto=id;
        glosa.gameObject.SetActive(id>=0);
        if(id<0)return;
        cifras[id].color=dorado;
        glosa.anchoredPosition=new Vector2(Mathf.Clamp(193+300*id,226,1374),-121);
        var meta=MetaprogresionManager.Instance;
        string texto=id switch {
            0=>L("Invertí <b>5 de trabajo</b> por vez en un edificio. Al llenar la barra, sube un nivel.",
                "Invest <b>5 labor</b> at a time. A full bar upgrades the building by one level.",
                "Invista <b>5 de trabalho</b> por vez. A barra cheia eleva o edifício em um nível.",
                "每次投入 <b>5 劳力</b>，进度条满时建筑升一级。"),
            1=>L("Civiles reunidos en Serria por todas las caravanas. Cada persona necesita una plaza para zarpar.",
                "Civilians brought to Serria by all caravans. Each needs one seat to sail.",
                "Civis trazidos a Serria por todas as caravanas. Cada um precisa de uma vaga para partir.",
                "所有商队带到塞里亚的平民。每人需要一个船位。"),
            2=>L("Plazas de evacuación de la flota. Cada mejora de Barcos añade <b>120 plazas</b>.",
                "Evacuation capacity of the fleet. Each Ships upgrade adds <b>120 seats</b>.",
                "Capacidade da frota. Cada melhoria de Navios acrescenta <b>120 vagas</b>.",
                "船队撤离运力。每次升级船只增加 <b>120 个船位</b>。"),
            3=>L("Misiones de salvamento disponibles. Mejorar el Palacio otorga <b>2 misiones más</b>.",
                "Rescue missions available. Upgrading the Palace grants <b>2 more missions</b>.",
                "Missões de resgate disponíveis. Melhorar o Palácio concede <b>mais 2 missões</b>.",
                "可用救援任务。升级宫殿增加 <b>2 次任务</b>。"),
            _=>L("Al llegar al límite, Serria debe zarpar. Caravanas que aún puede esperar",
                "Serria must sail at the limit. Caravans the city can still wait for",
                "Ao atingir o limite, Serria precisa partir. Caravanas que a cidade ainda pode aguardar",
                "达到上限时，塞里亚必须启航。仍可等待的商队数")+"    <b>"+Mathf.Max(0,meta.CorrupcionMax-meta.CorrupcionGlobal)+"</b>"
        };
        significado.text=texto.Replace("<b>","<b><color=#"+claves[id]+">").Replace("</b>","</color></b>");
    }

    string Cambio(int i,int nivel,bool maximo)
    {
        if(maximo)return L("Nivel máximo","Maximum level","Nível máximo","已达最高等级");
        string Cambia(int valor,int delta,string unidad="")=>
            L("de ","from ","de ","从 ")+valor+unidad+L(" a "," to "," para "," 至 ")+(valor+delta)+unidad;
        return i switch {
            0=>L("Plazas","Seats","Vagas","船位")+"  "+Cambia(nivel*120,120),
            1=>L("Salvamentos","Rescues","Resgates","救援")+"  "+Cambia(MetaprogresionManager.Instance.MisionesSalvamento,2),
            2=>L("Refuerzos","Reinforcements","Reforços","增援")+"  "+Cambia(nivel*10,10,"%"),
            3=>L("Retraso","Delay","Atraso","延缓")+"  "+Cambia(nivel*5,5," h"),
            4=>L("Descuento","Discount","Desconto","折扣")+"  "+Cambia(nivel*5,5),
            5=>L("Empalizadas","Palisades","Paliçadas","栅栏")+"  "+Cambia(nivel,1),
            _=>L("Esperanza","Hope","Esperança","希望")+"  "+Cambia(nivel*5,5)
        };
    }

    void PrepararAudio()
    {
        // El menú original conserva ambos bucles aunque su CanvasGroup esté oculto.
        cancion=menu.GetComponent<AudioSource>();
        var costa=Resources.Load<AudioClip>("Sonidos/puertoruidos");
        ambiente=null;
        foreach(var fuente in menu.GetComponentsInChildren<AudioSource>(true))
            if(fuente.clip==costa&&costa){ambiente=fuente;break;}
        if(!ambiente||!ambiente.isActiveAndEnabled){
            ambiente=fondo.gameObject.AddComponent<AudioSource>();
            ambiente.clip=costa;ambiente.pitch=.92f;
        }
        volumenTema=cancion?AjustesAudio.ObtenerVolumenBase(cancion):0;
        volumenPuerto=AjustesAudio.ObtenerVolumenBase(ambiente);
        void Bucle(AudioSource fuente,float volumen){
            if(!fuente||!fuente.clip)return;
            fuente.loop=true;
            fuente.spatialBlend=0;
            fuente.volume=volumen;
            if(Application.isPlaying&&!fuente.isPlaying)fuente.Play();
        }
        Bucle(cancion,volumenTema*AjustesAudio.EscalarVolumenMusica(AjustesAudio.ObtenerVolumenMusica()));
        Bucle(ambiente,AjustesAudio.EscalarVolumenSfx(volumenPuerto*.46f));
        efectos=fondo.gameObject.AddComponent<AudioSource>();
        efectos.playOnAwake=false;
        efectos.spatialBlend=0;
        efectos.volume=1;
        entrada=Resources.Load<AudioClip>("Sonidos/UI/Click_01");
        confirmar=Resources.Load<AudioClip>("Sonidos/UI/click1");
        pasar=Resources.Load<AudioClip>("Sonidos/Efectos/papel");
    }

    void Sonar(AudioClip clip,float nivel)
    {
        if(!Application.isPlaying||!clip||!efectos||!efectos.isActiveAndEnabled)return;
        if(clip==entrada){SonidoInterfaz.Pedir("Roce");return;}
        if(clip==confirmar){SonidoInterfaz.Pedir("Pulso");return;}
        efectos.PlayOneShot(clip,AjustesAudio.EscalarVolumenSfx(nivel));
    }

    sealed class Realce
    {
        public Button boton;
        public TMP_Text rotulo;
        public Image linea;
        public bool encima;
        public float intensidad;
    }

    void AnimarBoton(Button boton,RectTransform rect,TMP_Text nombre,float w,float h)
    {
        var luz=ColorPlano(rect,"Luz",14,h-6,w-28,2,Color.clear);
        var control=new Realce{boton=boton,rotulo=nombre,linea=luz};
        controles.Add(control);
        var eventos=boton.gameObject.AddComponent<EventTrigger>();
        void Escuchar(EventTriggerType tipo,bool entrar){
            var evento=new EventTrigger.Entry{eventID=tipo};
            evento.callback.AddListener(_=>{
                control.encima=entrar;
                if(entrar&&boton.interactable)Sonar(entrada,.39f);
            });
            eventos.triggers.Add(evento);
        }
        Escuchar(EventTriggerType.PointerEnter,true);
        Escuchar(EventTriggerType.PointerExit,false);
        bool hoja=boton.name=="ResumenSerria"||boton.transform.parent==libro;
        boton.onClick.AddListener(()=>Sonar(hoja?pasar:confirmar,hoja?.54f:.49f));
    }

    void AnimarInterfaz(float dt)
    {
        foreach(var c in controles){
            if(!c.boton.gameObject.activeInHierarchy)c.encima=false;
            bool activo=c.boton.interactable;
            float nuevo=Mathf.MoveTowards(c.intensidad,c.encima&&activo?1:0,dt*8);
            if(c.intensidad==nuevo&&activo==(c.rotulo.color.a>=.99f))continue;
            c.intensidad=nuevo;
            c.rotulo.color=activo?Color.Lerp(papel,dorado,nuevo):new Color(.81f,.76f,.68f,.79f);
            c.rotulo.rectTransform.localScale=Vector3.one*(1+.042f*nuevo);
            c.linea.color=Color.Lerp(Color.clear,dorado,nuevo);
            c.linea.rectTransform.localScale=new Vector3(.1f+.9f*nuevo,1,1);
        }
        if(termino&&grupoCiudad.alpha<1)
            grupoCiudad.alpha=Mathf.SmoothStep(0,1,(Time.unscaledTime-inicioCiudad)*3.5f);
        if(ficha.gameObject.activeSelf){
            float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-inicioFicha)*6);
            grupoFicha.alpha=t;
            ficha.anchoredPosition=new Vector2(800,-687-margen-14*(1-t));
            visible=Mathf.MoveTowards(visible,objetivo,dt*1.45f);
            DibujarProgreso();
        }
        if(resumen.gameObject.activeSelf&&grupoLibro.alpha<1){
            float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-inicioLibro)*4);
            grupoLibro.alpha=t;
            libro.localScale=Vector3.one*(.967f+.033f*t);
        }
        if(pulso>0){
            pulso=Mathf.Max(0,pulso-dt*2.7f);
            cifras[0].rectTransform.localScale=Vector3.one*(1+.105f*Mathf.Sin(pulso*Mathf.PI));
        }
    }

    void DibujarProgreso()
    {
        avance.localScale=new Vector3(visible,1,1);
    }

    TMP_Text Escribir(string valor,float x,float y,float w,float h,int tam,Color c,
                     TextAlignmentOptions alinear=TextAlignmentOptions.Left)
    {
        var t=Texto(libro,valor,x,y,w,h,tam,c,alinear);
        if(cardo)t.font=cardo;
        return t;
    }

    void CrearResumen()
    {
        var sombra=ColorPlano(lienzo,"Balance",-1600,-900,4800,2700,new Color(0,0,0,.68f));
        sombra.raycastTarget=true;
        resumen=sombra.rectTransform;
        grupoLibro=resumen.gameObject.AddComponent<CanvasGroup>();
        libro=Rect(resumen,"PanelSerria",1600,892,1600,900);
        var fondoLibro=Rect(libro,"Encuadernación",0,0,1600,900).gameObject.AddComponent<RawImage>();
        fondoLibro.texture=Resources.Load<Texture2D>("Bitacora/Libro");
        fondoLibro.raycastTarget=false;
        var shader=Resources.Load<Shader>("Bitacora/BordeLibro");
        if(shader&&fondoLibro.texture){
            bordeLibro=new Material(shader); fondoLibro.material=bordeLibro;
        }else fondoLibro.color=new Color32(246,229,200,255);
        var meta=MetaprogresionManager.Instance;
        var camp=CampaignManager.Instance;
        int civiles=(int)camp.GetCivilesActual(),oroDonado=camp.GetOroActuales();
        int convertido=oroDonado/10;
        const float izq=206,der=885,w=508;
        var centro=TextAlignmentOptions.Center;
        var derecha=TextAlignmentOptions.Right;
        void Regla(float x,float y){
            ColorPlano(libro,"Regla",x,y,w,1.4f,new Color32(144,104,67,158));
            ColorPlano(libro,"Rombo",x+w*.5f-3,y-3,7,7,vino).rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        void Titulo(float x,string seccion,string texto){
            var rotulo=Escribir(seccion,x,112,w,30,19,vino,centro);
            rotulo.characterSpacing=5;
            Escribir("<b>"+texto+"</b>",x,147,w,60,41,sepia,centro);
            Regla(x,220);
        }
        TMP_Text Fila(float x,float y,string etiqueta,string valor,Color color){
            Escribir(etiqueta,x,y,343,44,25,sepia);
            return Escribir("<b>"+valor+"</b>",x+345,y,163,44,28,color,derecha);
        }
        Titulo(izq,L("PUERTO DE SERRIA","PORT OF SERRIA","PORTO DE SERRIA","塞里亚港"),
            L("Informe del viaje","Journey report","Relatório da viagem","旅途报告"));
        Fila(izq,240,L("Días de viaje","Days on the road","Dias de viagem","旅途天数"),camp.logDeCampania.GetDiaActual().ToString(),sepia);
        Fila(izq,292,L("Civiles a salvo","Civilians saved","Civis a salvo","获救平民"),civiles.ToString(),tintaVerde);
        Fila(izq,344,L("Oro donado","Gold donated","Ouro doado","捐赠金币"),oroDonado.ToString(),sepia);
        Regla(izq,409);
        Escribir(L("Cada civil aporta 1 de trabajo. Por cada 10 de oro donado, Serria recibe 1 más.",
                   "Each civilian contributes 1 labor. Every 10 gold donated provides 1 more.",
                   "Cada civil contribui com 1 de trabalho. A cada 10 de ouro doado, Serria recebe mais 1.",
                   "每名平民贡献 1 劳力。每捐赠 10 金币额外获得 1 劳力。"),izq,426,w,86,24,sepia);
        Escribir(civiles+L(" por civiles"," from civilians"," pelos civis"," 来自平民")+"     +     "+convertido+L(" por oro"," from gold"," pelo ouro"," 来自金币"),
            izq,523,w,38,23,vino,centro);
        ColorPlano(libro,"Balance del viaje",izq-7,572,w+14,62,new Color32(83,98,55,29));
        Fila(izq,580,L("Trabajo obtenido","Labor earned","Trabalho obtido","获得劳力"),"+"+(civiles+convertido),tintaVerde);
        Escribir(L("Los supervivientes de la caravana se unen a la defensa de Serria.",
                   "The caravan’s survivors join the defense of Serria.",
                   "Os sobreviventes da caravana se unem à defesa de Serria.",
                   "商队幸存者加入塞里亚的防御。"),izq,649,w,76,23,sepia);
        Titulo(der,L("CONSEJO DE SERRIA","COUNCIL OF SERRIA","CONSELHO DE SERRIA","塞里亚议会"),
            L("La evacuación","Evacuation","A evacuação","撤离准备"));
        saldo=Fila(der,240,L("Trabajo disponible","Available labor","Trabalho disponível","可用劳力"),"",tintaVerde);
        plazas=Fila(der,292,L("Plazas / civiles","Seats / civilians","Vagas / civis","船位 / 平民"),"",sepia);
        Fila(der,344,L("Corrupción","Corruption","Corrupção","腐化"),menu.txtValorCorrupcion.text,vino);
        Regla(der,409);
        int quedan=Mathf.Max(0,meta.CorrupcionMax-meta.CorrupcionGlobal);
        Escribir(L("Caravanas que Serria aún puede esperar antes de zarpar",
                   "Caravans Serria can still wait for before sailing",
                   "Caravanas que Serria ainda pode aguardar antes de partir","启航前仍可等待的商队数"),
                   der,424,w-80,75,23,sepia);
        Escribir("<b>"+quedan+"</b>",der+w-80,420,80,80,44,vino,derecha);
        pendientes=Escribir("",der,501,w-89,57,22,vino);
        sinPlaza=Escribir("",der+w-80,501,80,57,27,vino,derecha);
        Regla(der,573);
        Escribir(L("PELIGRO POR REGIÓN","REGIONAL DANGER","PERIGO POR REGIÃO","地区危险等级"),der,583,w,31,18,vino,centro);
        string[] zonas={L("Bosque Ardiente","The Burning Forest","Floresta Ardente","燃烧森林"),
            L("Paso Vientohelado","Frozenwind Passage","Passo do Vento Gélido","冰风隘口"),"Nedukazal"};
        int[] alerta={meta.NivelAlertaBosqueArdiente,meta.NivelAlertaPasoVientohelado,meta.NivelAlertaNedukazal};
        for(int i=0;i<3;i++){
            float y=616+i*35;
            Escribir(zonas[i],der,y,332,34,22,sepia);
            string estado=alerta[i]<=0?L("Sin alerta","No alert","Sem alerta","无警报"):
                L("Nivel ","Level ","Nível ","等级 ")+alerta[i];
            Escribir("<b>"+estado+"</b>",der+333,y,175,34,21,alerta[i]==0?tintaVerde:alerta[i]>1?vino:sepia,derecha);
        }
        Boton(libro,"CerrarResumenSerria",Volver(),izq+89,748,330,56,VolverCiudad);
        Boton(libro,"VerMejorasSerria",L("Mejorar Serria","Upgrade Serria","Melhorar Serria","升级塞里亚"),der+89,748,330,56,VerMejoras);
        resumen.gameObject.SetActive(false);
    }

    void VerResumen()
    {
        CerrarFicha();
        indicadores.gameObject.SetActive(false);
        opciones.gameObject.SetActive(false);
        cabecera.gameObject.SetActive(false);
        franja.gameObject.SetActive(false);
        var meta=MetaprogresionManager.Instance;
        saldo.text="<b>"+meta.ValordeTrabajoDisponible+"</b>";
        int capacidad=meta.SerriaTierBarcos*120;
        plazas.text="<b>"+capacidad+" / "+meta.CantidadCiviles+"</b>";
        int faltan=Mathf.Max(0,meta.CantidadCiviles-capacidad);
        pendientes.color=faltan>0?vino:tintaVerde;
        pendientes.text=faltan>0?
            L("Civiles sin plaza en la flota","Civilians still in need of a seat","Civis que ainda precisam de uma vaga","仍需要船位的平民数"):
            L("Hay plazas para todos los civiles.","All civilians have seats.","Há vagas para todos os civis.","全体平民均有船位。");
        sinPlaza.text=faltan>0?"<b>"+faltan+"</b>":"";
        resumen.gameObject.SetActive(true);
        inicioLibro=Time.unscaledTime;
        libro.localScale=Vector3.one*(Application.isPlaying?.967f:1);
        grupoLibro.alpha=Application.isPlaying?0:1;
    }
}

