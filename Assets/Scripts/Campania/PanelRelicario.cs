using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static LibroUI;
using static BitacoraTextos;

internal sealed class PanelRelicario : MonoBehaviour
{
    static readonly Color Tinta=new Color32(239,222,198,255), Ambar=new Color32(239,188,119,255),
        Mate=new Color32(204,181,152,255), Base=new Color32(27,17,14,241), Foco=new Color32(105,48,28,244);
    static string L(string es,string en,string pt,string zh)=>BitacoraTextos.T(es,en,pt,zh);
    internal static string Esperanza=>L("Esperanza","Hope","Esperança","希望");
    internal static string Destruccion=>L("Este santuario ha sido destruido por el Aliento Negro.","The Black Breath destroyed this shrine.","O Sopro Negro destruiu este santuário.","黑息已摧毁这座圣所。");
    internal static string Fervor=>L("Fervor","Fervor","Fervor","虔诚");
    internal static string Rezo=>L("Rezar","Pray","Rezar","祈祷");
    static string Jurada=>L("Juramentada","Oathbound","Juramentada","誓约者");
    static string Rasgo=>L(EstadoReliquia.JuramentoEs,EstadoReliquia.JuramentoEn,EstadoReliquia.JuramentoPt,"对腐化者伤害提高15%。腐化者攻击她时必须通过难度15的精神豁免，否则恐惧2回合。");
    static string Llamas(int c)=>c+" "+(c==1?L("llama","flame","chama","火焰"):L("llamas","flames","chamas","火焰"));
    static string Salir=>L("Volver al camino","Back to the road","Voltar à estrada","返回旅途");
    static string Elegir=>L("Elegir personaje","Choose character","Escolher personagem","选择角色");
    static string Descanso=>L("Descansar aquí otorga una bendición de 4 días y una llama de fervor.","Resting here grants a 4-day blessing and one flame of fervor.","Descansar aqui concede uma bênção de 4 dias e uma chama de fervor.","在这里休息可获得4天祝福和一簇火焰。");
    string[] nombres, resumen, detalle;
    static readonly int[] precios={1,1,1,2,2,2,3};
    void Textos()
    {
        nombres=new[]{L("Limpieza","Cleansing","Limpeza","净除"),L("Purificación","Purification","Purificação","净化"),
          L("Consuelo","Solace","Consolo","慰藉"),L("Restauración","Restoration","Restauração","复原"),L("Luz sagrada","Sacred Light","Luz sagrada","圣光"),
          L("Juramento","Oath","Juramento","誓言"),L("Presagio","Foretelling","Presságio","预兆")};
        resumen=new[]{L("Aliento Negro −5 h","Black Breath −5 h","Sopro Negro −5 h","黑息 −5 h"),L("Quita la corrupción","Remove corruption","Remove corrupção","消除腐化"),Esperanza+" +5",
          L("Heridas y estados","Wounds and conditions","Feridas e estados","伤势与状态"),L("Protección · 48 h","Protection · 48 h","Proteção · 48 h","保护 · 48 h"),
          L("Purificadora · +200 Exp.","Purifier · +200 XP","Purificadora · +200 Exp.","净化者 · +200 经验"),L("Exploración +10%","Scouting +10%","Exploração +10%","探索 +10%")};
        detalle=new[]{
          L("El Aliento Negro retrocede 5 horas.","The Black Breath recedes by 5 hours.","O Sopro Negro recua 5 horas.","黑息后退5小时。"),
          L("Elegí un personaje corrupto para liberarlo de la corrupción.","Choose a corrupted character to remove their corruption.","Escolha um personagem corrompido para purificá-lo.","选择一名被腐化的角色并净化。"),
          L("La caravana recupera 5 de Esperanza.","The caravan regains 5 Hope.","A caravana recupera 5 de Esperança.","车队恢复5点希望。"),
          L("Cura todas las heridas y elimina los estados negativos de un personaje.","Heal all wounds and remove all negative conditions from one character.","Cura todas as feridas e remove os estados negativos de um personagem.","治愈一名角色的所有伤势并清除负面状态。"),
          L("Una luz guiadora acompañará a la caravana durante dos días, mejorando la visión nocturna, revelando nodos y evitando emboscadas.","A guiding light follows the caravan for two days, improving night vision, revealing nodes and preventing ambushes.","Uma luz guia a caravana durante dois dias, melhorando a visão noturna, revelando locais e evitando emboscadas.","圣光跟随车队两天，增强夜视、揭示节点并防止伏击。"),
          L("Una Purificadora recibe 200 de experiencia y el rasgo ","A Purifier gains 200 XP and the trait ","Uma Purificadora recebe 200 de experiência e o traço ","净化者获得200经验与特质")+"<link=jurada><color=#ffcb79><u>"+Jurada+"</u></color></link>.",
          L("Revela las emboscadas, los santuarios, los asentamientos y los puestos comerciales. Otorga +10% de exploración durante el resto de la partida.","Reveals ambushes, shrines, settlements and trading posts. Grants +10% scouting for the rest of the campaign.","Revela emboscadas, santuários, assentamentos e postos comerciais. Concede +10% de exploração até o fim da campanha.","揭示伏击、圣所、聚居地和商站。本局探索率提高10%。")
        };
    }
    CampaignManager cm;
    EstadoReliquia estado=>cm.reliquia;
    RectTransform raiz,panel,izq,eleccion,selector,ayuda;
    CanvasGroup grupo;
    TextMeshProUGUI reloj,ventaja,num,nota;
    RawImage fuego;
    Image[] filas=new Image[7],costes=new Image[7];
    readonly List<Image> llamas=new();
    AudioSource voz;
    AudioClip bendicion;
    int seleccion;
    float inicio,potencia,pulso=-5;
    bool ocupado;
    static TextMeshProUGUI Rot(Transform p,string s,float x,float y,float w,float h,float pt,Color color,bool centro=false,bool multi=false,bool datos=false)
    {
        var t=Texto(p,s,x,y,w,h,pt,color,centro?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft,false,multi);
        TipografiaInterfaz.Asignar(t,datos?TipografiaInterfaz.Datos:TipografiaInterfaz.Nombre);
        if(!datos && pt>=21)t.fontStyle=FontStyles.Bold;
        return t;
    }
    static Image Icon(Transform p,int i,float x,float y,float z)=>Imagen(p,"Emblema",x,y,z,z,Arte("ReliquiaIcono"+i),Ambar);
    static Image Fondo(Transform p,float x,float y,float w,float h,Color c)
    {
        var borde=Imagen(p,"Filete",x-1,y-1,w+2,h+2,null,new Color32(146,99,55,175));
        return Imagen(borde.transform,"Interior",1,1,w,h,null,c);
    }
    static BotonEventoCampania Boton(Image im,Action accion,Func<bool> seleccionado=null)
    {
        var b=im.gameObject.AddComponent<BotonEventoCampania>();
        im.raycastTarget=true;b.targetGraphic=im;b.transition=Selectable.Transition.None;
        Color normal=im.color;
        b.FocoSello=activo=>{
            if(!im)return;
            im.color=activo?new Color32(126,61,33,255):seleccionado!=null && seleccionado()?Foco:normal;
            if(activo && Application.isPlaying)Sonar("Roce");
        };
        b.onClick.AddListener(()=>{if(!b || !b.interactable)return;if(Application.isPlaying)Sonar("Pulso");accion();});
        return b;
    }
    AtajoBotonMando salirSantuario;
    BotonEventoCampania accionPlegaria;

    BotonEventoCampania Placa(Transform p,string s,float x,float y,float w,float h,Action accion,bool viva=true)
    {
        var im=Fondo(p,x,y,w,h,viva?new Color32(101,42,26,255):Base);
        if(viva){
            Imagen(im.transform,"Luz",3,3,w-6,1,null,new Color32(246,177,96,150));
            Imagen(im.transform,"Sombra",3,h-4,w-6,1,null,new Color32(13,7,4,180));
        }
        var t=Rot(im.transform,s,7,1,w-14,h-2,21,viva?Tinta:Mate,true);
        var boton=Boton(im,accion);
        if(!viva || accion==cm.CerrarRelicario)RespuestaSonoraUI.Vincular(boton,"Cierre");
        return boton;
    }
    internal static GameObject Acceso(CampaignManager cm,Action abrir)
    {
        var canvas=cm.goUISantuario.GetComponentInParent<Canvas>(true).rootCanvas;
        var r=Caja(canvas.transform,"Volver al santuario",0,0,155,39);
        r.anchorMin=r.anchorMax=new Vector2(1,0);
        r.anchoredPosition=new Vector2(-109,185);
        var b=Fondo(r,0,0,155,39,Base);
        Icon(b.transform,9,8,6,26);
        Rot(b.transform,L("Santuario","Shrine","Santuário","圣所"),38,0,110,39,19,Ambar,true);
        Boton(b,abrir);
        return r.gameObject;
    }
    internal static PanelRelicario Crear(CampaignManager cm)
    {
        var viejo=cm.goUISantuario;
        var lienzo=viejo.GetComponentInParent<Canvas>(true).rootCanvas;
        viejo.SetActive(false);
        var r=Caja(lienzo.transform,"El relicario",0,0,1920,1080);
        r.gameObject.SetActive(false);
        cm.goUISantuario=r.gameObject;
        var v=r.gameObject.AddComponent<PanelRelicario>();v.cm=cm;v.raiz=r;
        v.grupo=r.gameObject.AddComponent<CanvasGroup>();
        r.gameObject.AddComponent<Image>().color=new Color32(11,7,6,96);
        v.voz=r.gameObject.AddComponent<AudioSource>();v.voz.playOnAwake=false;v.voz.ignoreListenerPause=true;
        return v;
    }
    void SonidoBendicion()
    {
        if(!Application.isPlaying)return;
        if(!bendicion)
        {
            var dato=Resources.Load<TextAsset>("Sonidos/ReliquiaBendicion");
            if(!dato)return;
            var b=dato.bytes;var f=new float[b.Length/2];
            for(int i=0;i<f.Length;i++)f[i]=BitConverter.ToInt16(b,i*2)/32768f;
            bendicion=AudioClip.Create("Bendición",f.Length,1,44100,false);
            bendicion.SetData(f,0);
        }
        AjustesAudio.AplicarVolumenSfx(voz);
        voz.Stop();voz.PlayOneShot(bendicion,.68f);
    }
    void OnDestroy(){if(bendicion && Application.isPlaying)Destroy(bendicion);}
    void Borrar(Transform r)
    {
        for(int i=r.childCount-1;i>=0;i--){
            var o=r.GetChild(i).gameObject;o.SetActive(false);
            if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
        }
    }
    void CerrarAyuda(){if(ayuda)ayuda.gameObject.SetActive(false);}
    void Ayudar(Graphic g,string mensaje,bool enlace=false)
    {
        g.raycastTarget=true;
        var h=g.gameObject.AddComponent<EventTrigger>();
        void Evento(EventTriggerType tipo,Action<PointerEventData> fn)
        {
            var e=new EventTrigger.Entry{eventID=tipo};
            e.callback.AddListener(d=>fn((PointerEventData)d));h.triggers.Add(e);
        }
        void MostrarAyuda(PointerEventData d)
        {
            if(enlace && TMP_TextUtilities.FindIntersectingLink((TMP_Text)g,d.position,d.enterEventCamera)<0){CerrarAyuda();return;}
            if(!ayuda || ayuda.gameObject.activeSelf)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,d.position,d.enterEventCamera,out var pos);
            ayuda.gameObject.SetActive(true);ayuda.SetAsLastSibling();
            Borrar(ayuda);
            float x=Mathf.Clamp(pos.x+655-398,0,920);
            var t=Rot(ayuda,mensaje,15,10,350,150,18,Tinta,false,true,true);
            float alto=Mathf.Max(60,Mathf.Ceil(t.GetPreferredValues(mensaje,350,0).y)+26);
            Lugar(ayuda,x,Mathf.Clamp(360-pos.y-alto-8,0,720-alto),380,alto);
            Lugar(t.rectTransform,15,10,350,alto-20);
            Fondo(ayuda,0,0,380,alto,Base).transform.parent.SetAsFirstSibling();
        }
        Evento(EventTriggerType.PointerEnter,MostrarAyuda);
        if(enlace)g.gameObject.AddComponent<AyudaJurada>().mover=MostrarAyuda;
        Evento(EventTriggerType.PointerExit,_=>CerrarAyuda());
    }

    internal void Mostrar()
    {
        Textos(); Cubrir(raiz); raiz.SetAsLastSibling(); Borrar(raiz);
        inicio=Time.unscaledTime; ocupado=false; seleccion=0; llamas.Clear();
        bool ruina=estado.destruido;
        panel=Caja(raiz,"Santuario",0,0,ruina?560:1310,ruina?224:720);
        panel.anchorMin=panel.anchorMax=Vector2.one*.5f;
        if(ruina){
            Fondo(panel,0,0,560,224,new Color32(30,20,18,255));
            Rot(panel,Destruccion,32,19,496,72,25,Tinta,true,true);
            Rot(panel,"−10 "+Esperanza,25,92,510,36,22,Rojo,true);
            var continuar=Placa(panel,L("Continuar","Continue","Continuar","继续"),179,151,202,45,cm.CerrarRelicario);
            AtajoBotonMando.Volver(continuar);
            AtajoBotonMando.Enfocar(continuar.transform);
            LateUpdate();return;
        }
        Imagen(panel,"Retablo",-34,-34,1378,788,Arte("ReliquiaMarco"),Color.white);
        ayuda=Caja(panel,"Ayuda",0,0,380,100);CerrarAyuda();
        Rot(panel,(cm.scAtributosZona.txtNombreZona?cm.scAtributosZona.txtNombreZona.text:cm.scAtributosZona.Nombre??"").ToUpperInvariant(),50,45,370,32,17,Ambar,false,false,true).characterSpacing=10;
        var titulo=Rot(panel,L("Santuario de\nPurificadores","Purifier\nShrine","Santuário dos\nPurificadores","净化者圣所"),50,80,370,80,34,Tinta,false,true);
        TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);titulo.fontStyle=FontStyles.SmallCaps|FontStyles.Bold;titulo.fontSizeMax=39;titulo.lineSpacing=-12;
        izq=Caja(panel,"Crónica",50,167,370,226); Historia();
        foreach(int y in new[]{399,468})Imagen(panel,"Separador",50,y,370,1,null,new Color32(196,156,90,100));
        Icon(panel,2,86,410,24);Icon(panel,7,321,409,26);
        Rot(panel,"+10 "+Esperanza,50,439,162,24,17,Tinta,false,false,true);
        Rot(panel,L("+60 Exp. por Purificadora","+60 XP per Purifier","+60 Exp. por Purificadora","每名净化者 +60 经验"),210,439,210,24,17,Tinta,false,false,true).alignment=TextAlignmentOptions.MidlineRight;
        var esfera=Icon(panel,10,50,481,45);
        void Aguja(float angulo,float largo){
            var aguja=Imagen(esfera.transform,"Aguja",0,0,1.7f,largo,null,Ambar).rectTransform;
            aguja.pivot=new Vector2(.5f,0);aguja.anchoredPosition=new Vector2(22.5f,-22.5f);
            aguja.localRotation=Quaternion.Euler(0,0,-angulo);
        }
        Aguja(cm.ObtenerHoraActual()*30,11);Aguja(cm.ObtenerHoraActual()*360,15);
        Rot(panel,L("Caravana","Caravan","Caravana","车队"),110,476,145,23,17,Mate,false,false,true);
        reloj=Rot(panel,"",110,500,150,30,20,Ambar);
        Rot(panel,L("Ventaja sobre el Aliento","Lead over the Breath","Vantagem sobre o Sopro","领先黑息"),235,476,185,23,17,Mate,false,false,true).alignment=TextAlignmentOptions.MidlineRight;
        ventaja=Rot(panel,"",265,500,155,30,20,Ambar);ventaja.alignment=TextAlignmentOptions.MidlineRight;
        var rezar=Fondo(panel,50,550,370,56,Base);Icon(rezar.transform,7,12,12,32);
        Rot(rezar.transform,estado.rezo?L("Rezo completado","Prayer completed","Oração concluída","已祈祷"):Rezo+" · 6 h",60,3,233,26,21,estado.rezo?Mate:Tinta);
        Rot(rezar.transform,L("Curación +10% durante el rezo","+10% healing during prayer","Cura +10% durante a oração","祈祷时治疗 +10%"),60,29,240,22,16,Mate,false,false,true);
        if(!estado.rezo){Boton(rezar,cm.RezarEnRelicario);Rot(rezar.transform,"+1",300,10,35,36,22,Ambar,true);Icon(rezar.transform,9,332,16,24);}
        Icon(panel,8,62,629,32);Rot(panel,Descanso,110,616,306,58,17,Mate,false,true,true);
        fuego=Caja(panel,"Llama",0,0,234,234).gameObject.AddComponent<RawImage>();
        fuego.texture=Arte("ReliquiaFuego").texture; fuego.raycastTarget=false;
        fuego.rectTransform.pivot=new Vector2(.5f,1-202/320f);fuego.rectTransform.anchoredPosition=new Vector2(570,-276);
        num=Rot(panel,"",450,550,240,46,29,Ambar,true);
        nota=Rot(panel,L("1 del santuario","1 from shrine","1 do santuário","圣所 1")+" · "+cm.Purificadoras+L(" del grupo"," from party"," do grupo"," 队伍"),452,632,236,29,16,Mate,true,false,true);
        Rot(panel,L("Plegarias","Prayers","Preces","祷文"),726,40,290,42,28,Ambar);
        Rot(panel,L("Coste en fervor","Fervor cost","Custo de fervor","消耗").ToUpperInvariant(),1020,47,235,32,16,Ambar,false,false,true).alignment=TextAlignmentOptions.MidlineRight;
        for(int i=0;i<7;i++){
            int j=i;
            var f=filas[i]=Imagen(panel,nombres[i],726,91+i*57,530,52,null,new Color32(29,16,13,100));
            Boton(f,()=>Seleccionar(j),()=>seleccion==j);
            Imagen(f.transform,"Marca",0,0,3,51,null,Ambar);
            Imagen(f.transform,"Reflejo",3,0,527,1,null,new Color32(201,141,88,58));
            Icon(f.transform,i,13,9,34);
            Rot(f.transform,nombres[i],61,1,186,50,22,Tinta);
            Rot(f.transform,resumen[i],248,1,208,50,16,Mate,false,false,true).alignment=TextAlignmentOptions.MidlineRight;
            Rot(f.transform,precios[i].ToString(),471,1,25,50,20,Ambar,true);
            costes[i]=Icon(f.transform,9,494,15,21);
            Imagen(f.transform,"Filete",0,51,530,1,null,new Color32(185,142,85,75));
        }
        eleccion=Caja(panel,"Plegaria",726,508,530,170);
        salirSantuario=AtajoBotonMando.Volver(Placa(panel,Salir,533,696,244,43,cm.CerrarRelicario,false));
        AtajoBotonMando.Enfocar(salirSantuario.transform);
        potencia=cm.PotenciaReliquia;Actualizar();LateUpdate();
    }
    void Historia(){
        if(salirSantuario)salirSantuario.enabled=true;
        Borrar(izq);
        var t=Rot(izq,L("Has llegado a un Santuario de Purificadores, varios se han construido en la región para dar apoyo y plegarias a los valientes que combatieron al Liche.\n\nHoy, si bien está abandonado, mantiene su aura de tranquilidad y puedes depositar ofrendas para realizar una plegaria de purificación.",
            "You have reached a Purifier Shrine. Several were built in the region to offer support and prayers to those who fought the Lich.\n\nThough abandoned today, it retains its tranquil aura. Here you can make offerings and pray for purification.",
            "Você chegou a um Santuário dos Purificadores. Vários foram construídos na região para apoiar os que combateram o Liche.\n\nEmbora abandonado, mantém sua aura de tranquilidade. Aqui você pode fazer oferendas e orar pela purificação.",
            "你来到净化者圣所。这里曾为抗击巫妖的勇士提供支援与祈祷。\n\n如今虽已荒废，仍然宁静，可供奉与净化。"),0,0,370,222,19,Tinta,false,true);
        t.alignment=TextAlignmentOptions.TopLeft;
    }
    void Actualizar(){
        reloj.text=L("Día ","Day ","Dia ","第 ")+cm.numeroTurno+" · "+cm.FormatearHoraCampania(cm.ObtenerHoraActual());
        ventaja.text=Mathf.RoundToInt(cm.GetDistanciaAlientoACaravana())+" h";
        num.text=Fervor+" · "+estado.fervor;
        int n=Math.Min(estado.fervor,12);
        while(llamas.Count<n)llamas.Add(Icon(panel,9,0,0,27));
        float paso=Mathf.Min(31f,210f/Math.Max(1,n));
        for(int i=0;i<llamas.Count;i++){
            llamas[i].gameObject.SetActive(i<n);
            Lugar(llamas[i].rectTransform,570+(i-n*.5f)*paso,592,paso,30);
            llamas[i].preserveAspect=true;
        }
        Seleccionar(seleccion);
    }
    static bool Valido(int i,Personaje p){
        if(!p || p.Camp_Muerto)return false;
        if(i==5)return p.IDClase==3 && !p.TieneRasgo(PersonajeTraitCatalog.TraitJuramentada);
        if(i==1)return p.Camp_Corrupto;
        return p.GravedadHerida!=GravedadHeridaCampania.Ninguna || p.EstaEnfermo() || p.TieneMoralBaja() || p.Camp_Fatigado || p.Camp_Avergonzado || p.Camp_Corrupto || p.Camp_MalditoKaleTav;
    }
    bool Individual=>seleccion is 1 or 3 or 5;
    string Bloqueo(){
        if(seleccion==6 && estado.presagio)return L("Presagio activo","Foretelling active","Presságio ativo","预兆生效中");
        if(seleccion==4 && cm.LuzSagrada)return Mathf.CeilToInt(estado.luz)+" h";
        if(seleccion==0 && (cm.scAtributosZona.ID==3 || cm.GetValorAlientoNegro()<=0))return L("El Aliento no puede retroceder","The Breath cannot recede","O Sopro não pode recuar","黑息无法后退");
        if(seleccion==2 && cm.GetEsperanzaActual()>=100)return L("Esperanza máxima","Maximum Hope","Esperança máxima","希望已满");
        if(Individual && !cm.scMenuPersonajes.listaPersonajes.Exists(p=>Valido(seleccion,p)))return L("Sin personajes aptos","No eligible characters","Sem personagens aptos","无可选角色");
        if(estado.fervor<precios[seleccion])return L("Fervor insuficiente","Not enough fervor","Fervor insuficiente","虔诚不足");
        return null;
    }
    void Seleccionar(int i){
        CerrarAyuda(); seleccion=i;
        for(int j=0;j<7;j++){
            filas[j].color=i==j?Foco:new Color32(29,16,13,100);
            filas[j].transform.Find("Marca").gameObject.SetActive(i==j);
        }
        Borrar(eleccion);
        Fondo(eleccion,0,0,530,170,new Color32(23,15,15,249));
        Rot(eleccion,nombres[i],18,10,486,34,24,Ambar);
        var t=Rot(eleccion,detalle[i],18,48,494,62,18,Tinta,false,true,true);t.alignment=TextAlignmentOptions.TopLeft;
        if(i==5)Ayudar(t,Rasgo,true);
        string limite=i==5?L("Una vez por Purificadora","Once per Purifier","Uma vez por Purificadora","每位净化者一次"):
            i==6?L("Una vez por partida","Once per campaign","Uma vez por partida","每局一次"):
            i==4?L("Duración · 48 h","Duration · 48 h","Duração · 48 h","持续48小时"):L("Repetible","Repeatable","Repetível","可重复");
        var bloqueo=Bloqueo();
        Rot(eleccion,bloqueo??limite,18,114,253,45,17,Mate,false,true,true);
        var b=Placa(eleccion,Individual?Elegir+" ›":L("Invocar","Invoke","Invocar","施放")+" · "+Llamas(precios[i]),282,112,232,44,()=>{if(Individual)Objetivo();else Invocar(null);},bloqueo==null);
        accionPlegaria=b;
        AtajoBotonMando.Principal(b);
        b.interactable=bloqueo==null;
    }

    void Cancelar(){
        if(!selector)return;
        selector.gameObject.SetActive(false);
        if(Application.isPlaying)Destroy(selector.gameObject);else DestroyImmediate(selector.gameObject);
        selector=null;
    }
    void Objetivo(){
        if(selector || Bloqueo()!=null)return;
        var candidatos=cm.scMenuPersonajes.listaPersonajes.FindAll(p=>Valido(seleccion,p));
        float alto=135+65*candidatos.Count;
        var sombra=Imagen(panel,"Elegir",-500,-500,2310,1720,null,new Color32(9,6,4,177),true);
        selector=sombra.rectTransform;
        var f=Fondo(selector,905,860-alto/2,500,alto,new Color32(39,24,19,255)).transform;
        Rot(f,nombres[seleccion]+" · "+Llamas(precios[seleccion]),20,8,460,49,23,Ambar,true);
        int k=0;
        foreach(var p in candidatos){
            var fila=Fondo(f,21,62+k++*65,458,58,Base);
            Imagen(fila.transform,"Retrato",12,1,55,56,p.spRetrato,Color.white).preserveAspect=true;
            Rot(fila.transform,p.sNombre,80,2,320,54,22,Tinta);
            Rot(fila.transform,"›",408,0,46,58,25,Ambar,true);
            Boton(fila,()=>Invocar(p));
            FichaPersonajeCampania.AñadirHover(fila.gameObject,p);
        }
        var cancelar=Placa(f,L("Cancelar","Cancel","Cancelar","取消"),144,alto-58,212,40,()=>{
            Cancelar();
            AtajoBotonMando.Enfocar(accionPlegaria.transform);
        },false);
        AtajoBotonMando.Volver(cancelar);
        AtajoBotonMando.Enfocar(cancelar.transform);
    }
    void Invocar(Personaje p){
        if(ocupado || !isActiveAndEnabled || !cm.SantuarioDisponible || Bloqueo()!=null || (Individual && !Valido(seleccion,p)))return;
        ocupado=true;
        try{
            switch(seleccion){
                case 0:cm.CambiarValorAlientoNegroHoras(-5f);break;
                case 1:p.Camp_Corrupto=false;break;
                case 2:cm.CambiarEsperanzaActual(5);break;
                case 3:
                    p.LimpiarHerida();p.LimpiarEnfermo();
                    if(p.TieneMoralBaja())p.LimpiarMoral();
                    p.SetCampFatigado(false);
                    p.Camp_Avergonzado=p.Camp_Corrupto=p.Camp_MalditoKaleTav=false;
                    break;
                case 4:estado.luz=48;break;
                case 5:
                    if(!p.AgregarRasgo(PersonajeTraitCatalog.TraitJuramentada))return;
                    p.SumarExperienciaExacta(200);break;
                case 6:estado.presagio=true;break;
            }
            estado.fervor-=precios[seleccion];pulso=Time.unscaledTime;Cancelar();
            if(Individual)cm.RefrescarBarraPersonajesCampania(false);
            if(seleccion==4 || seleccion==6)cm.scMapaManager.RefrescarVisibilidadExploracion();
            string resultado=(p?p.sNombre+" · ":"")+resumen[seleccion]+(seleccion==5?" · "+Jurada:"");
            cm.EscribirLog(nombres[seleccion]+" · "+resultado);
            Borrar(izq);Icon(izq,seleccion,159,2,52);
            Rot(izq,nombres[seleccion],0,61,370,40,27,Ambar,true);
            Rot(izq,resultado,5,104,360,62,21,Tinta,true,true);
            salirSantuario.enabled=false;
            var volver=Placa(izq,L("Volver","Back","Voltar","返回"),95,177,180,39,()=>{
                Historia();
                AtajoBotonMando.Enfocar(salirSantuario.transform);
            },false);
            AtajoBotonMando.Volver(volver);
            AtajoBotonMando.Enfocar(volver.transform);
            Actualizar();SonidoBendicion();
        }finally{ocupado=false;}
    }
    void LateUpdate(){
        if(!panel || !cm)return;
        float t=Time.unscaledTime;
        float k=EscalaInterfazCanvas.AjustarPanel(raiz.rect,1680,720);
        float a=Application.isPlaying?EscalaInterfazCanvas.Entrada(inicio):1;
        grupo.alpha=a;grupo.interactable=a>.75f;
        panel.localScale=Vector3.one*k;
        panel.anchoredPosition=k*((estado.destruido?Vector2.zero:new Vector2(185,51))+Vector2.down*(14*(1-a)));
        if(estado.destruido || !fuego)return;
        bool quieto=AccessibilitySettings.ReduceFlashes;
        int i=quieto?0:(int)(t*14)%36;
        fuego.uvRect=new Rect(i%6/6f,(5-i/6)/6f,1/6f,1/6f);
        potencia=Mathf.MoveTowards(potencia,cm.PotenciaReliquia,Time.unscaledDeltaTime*1.7f);
        float onda=quieto?.5f:.5f+.5f*Mathf.Sin(t*3.3f);
        float destello=quieto?0:Mathf.Exp(-4*(t-pulso));
        fuego.color=new Color(1,1,1,Mathf.Clamp01(potencia*1.18f+destello));
        fuego.rectTransform.localScale=Vector3.one*(.65f+.36f*potencia+destello*.25f);
        void Pulso(Image im,bool activo){
            im.color=activo?Color.Lerp(new Color(1,.65f,.2f),new Color(1,1,.72f),onda):Ambar;
            im.rectTransform.localScale=Vector3.one*(activo?1.08f+.16f*onda:1f);
        }
        for(int j=0;j<7;j++)Pulso(costes[j],j==seleccion);
        for(int j=0;j<llamas.Count;j++)Pulso(llamas[j],j<precios[seleccion]);
    }
}
internal sealed class AyudaJurada : MonoBehaviour, IPointerMoveHandler
{
    internal Action<PointerEventData> mover;
    public void OnPointerMove(PointerEventData e)=>mover?.Invoke(e);
}
