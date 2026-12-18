using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static LibroUI;
using static BitacoraTextos;

public partial class CampaignManager
{
    internal bool PuedeAbrirMilicia => scMenuCaravana && milicia!=null && !LibroUI.Tutorial &&
        BATALLA_EnCurso==0 && (!goMenuBatallas || !goMenuBatallas.activeInHierarchy) &&
        (!scAdministradorEscenas || scAdministradorEscenas.escenaActual!=1) &&
        (asentamientoManager==null || !asentamientoManager.TieneInteraccionActiva);
}

internal sealed class AccesoMilicia : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
{
    Button boton;
    void Awake()
    {
        boton=gameObject.AddComponent<Button>();
        boton.targetGraphic=GetComponent<Image>();
        boton.transition=Selectable.Transition.None;
        boton.onClick.AddListener(Abrir);
        RespuestaSonoraUI.Vincular(boton);
    }
    void OnEnable()=>Actualizar();
    void LateUpdate()=>Actualizar();
    void Actualizar()
    {
        var cm=CampaignManager.Instance;
        boton.interactable=cm && cm.PuedeAbrirMilicia;
    }
    public void OnSelect(BaseEventData e){if(!(e is PointerEventData))OnPointerEnter(null);}
    public void OnDeselect(BaseEventData e)=>OnPointerExit(null);
    public void OnPointerEnter(PointerEventData e)
    {
        if(CampaignManager.Instance)CampaignManager.Instance.TooltipRecursoEntrar(2);
    }
    public void OnPointerExit(PointerEventData e)
    {
        if(CampaignManager.Instance)CampaignManager.Instance.TooltipRecursoSalir();
    }
    void Abrir()
    {
        var cm=CampaignManager.Instance;
        if(!cm || !cm.PuedeAbrirMilicia)return;
        cm.TooltipRecursoSalir();
        cm.scMenuCaravana.AbrirMilicia();
    }
}

public partial class MenuCaravana
{
    internal void AbrirMilicia()
    {
        if(!MenuMejorasEstaAbierto())AbrirMenuMejoras();
        if(MenuMejorasEstaAbierto() && registro && registro.isActiveAndEnabled)registro.IrAMilicia();
    }
}

internal static class VistaMilicia
{
    static Sprite emblema,escudo,baja,reclutar;
    internal static Sprite Emblema=>emblema?emblema:emblema=Resources.Load<Sprite>("MiliciaUI/Emblema");
    internal static Sprite Escudo=>escudo?escudo:escudo=Resources.Load<Sprite>("MiliciaUI/Escudo");
    internal static Sprite Baja=>baja?baja:baja=Resources.Load<Sprite>("MiliciaUI/Fallecido");
    internal static Sprite Reclutar
    {
        get
        {
            if(reclutar)return reclutar;
            var fuente=Resources.Load<Sprite>("MiliciaUI/Reclutar");
            if(!fuente)return null;
            // El original conserva aire transparente arriba y abajo. Usar la franja central.
            var tex=fuente.texture;
            var rect=new Rect(0,tex.height*.255f,tex.width,tex.height*.49f);
            reclutar=Sprite.Create(tex,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            reclutar.name="Milicia · Reclutar";
            return reclutar;
        }
    }
    internal static Image Insignia(Transform padre,float x,float y,float tam,bool caido=false)
    {
        var imagen=Imagen(padre,caido?"Milicia caída":"Milicia",x,y,tam,tam,caido?Baja:Emblema,Color.white);
        imagen.preserveAspect=true;
        return imagen;
    }

    internal static Sprite Retrato(TipoMiliciano tipo)
    {
        bool arco=tipo==TipoMiliciano.Ballestero;
        return Resources.Load<Sprite>(arco?"Enemigos48/Miliciano2/A/Retrato":"Enemigos48/Miliciano1/A/Retrato")
            ?? Resources.Load<Sprite>(arco?"Imagenes/RefuerzoBallesta":"Imagenes/RefuerzoLanza");
    }
    internal static string Valores(float vida,float ataque,float danio)=>
        T("Vida ","HP ","Vida ","生命 ")+vida.ToString("0.#")+"   ·   "+
        T("Ataque ","Attack ","Ataque ","攻击 ")+ataque.ToString("+0.#;-0.#;0")+"   ·   "+
        T("Daño ","Damage ","Dano ","伤害 ")+danio.ToString("+0.#;-0.#;0")+"%";

    internal static string Defensa(BonificacionMilicia b)=>b.defensa==0?"":T("   ·   Defensa +","   ·   Defense +","   ·   Defesa +","   ·   防御 +")+b.defensa;
    internal static string Detalle(TipoMiliciano tipo)
    {
        var e=CampaignManager.Instance.milicia.ObtenerEstadisticasFinales(tipo);
        return Valores(e.vidaMaxima,e.ataque,e.danioPorcentaje)+Defensa(e.bonificacion)+"   ·   "+
            T("Columna ","Column ","Coluna ","列 ")+MiliciaBalance.ObtenerColumnaInicial(tipo);
    }
}

internal sealed partial class LibroCaravana
{
    string NombreMilicia=>T("Milicia","Militia","Milícia","民兵");
    string RotuloMilicia()=>NombreMilicia+"     "+cm.milicia.Cantidad+" / "+cm.milicia.ObtenerCapacidadMaxima();
    (int,int,int,int,int,int,int,bool,int) estadoMilicia;
    (int,int,int,int,int,int,int,bool,int) EstadoActual()=>(cm.milicia.Cantidad,cm.milicia.ObtenerCapacidadMaxima(),
        cm.GetOroActuales(),(int)cm.GetCivilesActual(),cm.GetEsperanzaActual(),cm.mejoraCaravanaDefensas,
        cm.milicia.ObtenerCostoReclutamiento().oro,MiliciaCaravana.TieneDesertores(),cm.milicia.ObtenerBonificacionRelatosDeBatalla().defensa);

    internal void IrAMilicia()=>Cambiar(Vista.Milicia);

    void MostrarMilicia(TipoMiliciano? alta,bool mantenerFoco)
    {
        var mil=cm.milicia;
        var p=Panel(der,0,0,896,694);
        Texto(p,NombreMilicia,46,27,508,67,44,Cobre,TextAlignmentOptions.MidlineLeft,true);
        Texto(p,mil.Cantidad+" / "+mil.ObtenerCapacidadMaxima(),570,27,278,67,40,Oro,Derecha);
        Texto(p,T("Quienes ayer guiaban los carros hoy hacen guardia junto a sus familias.",
            "Yesterday they drove the wagons. Today they stand watch over their families.",
            "Quem ontem conduzia as carroças hoje monta guarda junto às famílias.",
            "昨天他们驾着马车，今天他们守护着家人。"),46,98,802,72,26,Suave,TextAlignmentOptions.TopLeft,false,true);
        void Regla(int y,string texto){
            Rombo(p,51,y+21,10,Oro);
            Texto(p,texto,81,y,768,60,23,Marfil,TextAlignmentOptions.MidlineLeft,false,true);
        }
        Regla(172,T("Defienden la caravana como refuerzos y pueden sumarse a las expediciones.",
            "They reinforce the caravan and can join expeditions.",
            "Reforçam a defesa da caravana e podem participar de expedições.","他们增援商队，也可随队出征。"));
        Regla(235,T("Las bajas son permanentes. Los supervivientes recuperan toda su vida tras el combate.",
            "Deaths are permanent. Survivors recover all their health after battle.",
            "As baixas são permanentes. Os sobreviventes recuperam toda a vida após a batalha.","阵亡不可逆。幸存者在战斗后恢复全部生命。"));
        Regla(298,T("Las Defensas mejoran su equipo.",
            "Defenses improve their gear.","As Defesas melhoram seu equipamento.","防御设施能强化民兵装备。"));
        Texto(p,T("Equipo colectivo","Shared equipment","Equipamento coletivo","集体装备"),46,384,510,55,31,Cobre);
        Boton(p,nombres[5]+" "+Grado[cm.mejoraCaravanaDefensas]+"  ›",656,392,192,39,()=>Elegir(5)).GetComponentInChildren<TMP_Text>().color=Oro;
        var b=mil.ObtenerBonificacionActual();
        string bonus=b.EsNula ? T("Sin bonus","No bonuses","Sem bônus","无加成")
            : VistaMilicia.Valores(b.vidaMaxima,b.ataque,b.danioPorcentaje)+VistaMilicia.Defensa(b);
        Texto(p,bonus,46,441,802,49,28,Marfil);
        if(!mil.ObtenerBonificacionRelatosDeBatalla().EsNula)
            Texto(p,T("Relatos de batalla","Battle tales","Relatos de batalha","战斗故事"),46,493,802,38,22,Verde);
        Texto(p,T("Costo por recluta","Cost per recruit","Custo por recruta","招募费用"),46,566,802,43,25,Oro);
        var coste=mil.ObtenerCostoReclutamiento();
        void Precio(string icono,int x,int valor,int disponible){
            IconoRecurso(p,icono,x,613,49);
            bool alcanza=disponible>valor || (icono=="oro" && disponible==valor);
            Texto(p,"−"+valor,x+60,613,125,49,29,alcanza?Marfil:Rojo);
        }
        Precio("civiles",98,coste.civiles,(int)cm.GetCivilesActual());
        Precio("oro",368,coste.oro,cm.GetOroActuales());
        Precio("esperanza",633,coste.esperanza,cm.GetEsperanzaActual());

        Texto(izq,T("Reclutamiento","Recruitment","Recrutamento","招募"),0,14,454,59,35,Cobre);
        Texto(izq,T("Plazas libres","Free slots","Vagas livres","空位")+"   "+mil.ObtenerPlazasLibres(),467,19,305,48,25,Suave,Derecha);
        Raya(izq,0,85,774);
        void Tipo(TipoMiliciano tipo,int x){
            var ficha=Panel(izq,x,112,374,458);
            var fondo=Imagen(ficha,"Retrato",29,26,316,208,Arte("BaseRetrato"),new Color(1,.65f,.56f),true);
            Toque(fondo.gameObject,VistaMilicia.Detalle(tipo));
            var retrato=Imagen(ficha,"Miliciano",81,28,212,204,VistaMilicia.Retrato(tipo),Color.white);
            retrato.preserveAspect=true;
            int cantidad=mil.ObtenerCantidadPorTipo(tipo);
            Imagen(ficha,"Cantidad",251,176,83,46,null,new Color(.1f,.05f,.04f,.94f));
            Texto(ficha,"× "+cantidad,251,176,83,46,27,Oro,Centro);
            Texto(ficha,MiliciaCaravana.NombreTipo(tipo),16,247,342,60,35,Marfil,Centro,true);
            string rol=tipo==TipoMiliciano.Lancero?T("Cuerpo a cuerpo","Melee","Corpo a corpo","近战"):T("A distancia","Ranged","À distância","远程");
            Texto(ficha,rol+"  ·  "+T("Columna ","Column ","Coluna ","列 ")+MiliciaBalance.ObtenerColumnaInicial(tipo),15,308,344,41,22,Suave,Centro);
            var motivo=mil.ObtenerMotivoRechazoReclutamiento(tipo);
            bool ok=motivo==MotivoRechazoReclutamiento.Ninguno;
            var boton=Accion(ficha,T("Reclutar","Recruit","Recrutar","招募"),24,361,326,()=>{
                if(ultima==Time.frameCount)return;
                ultima=Time.frameCount;
                var nuevo=mil.Reclutar(tipo,out _);
                Dibujar(nuevo?.Tipo,true);
                if(nuevo!=null)Sonar("Ruta");
            },ok,ok?VistaMilicia.Detalle(tipo):MiliciaCaravana.ObtenerTextoMotivo(motivo));
            boton.name=tipo==TipoMiliciano.Lancero?"ReclutarLancero":"ReclutarBallestero";
            if(alta==tipo){
                var sello=VistaMilicia.Insignia(ficha,33,39,52);
                var marca=Texto(ficha,"+1",32,93,55,44,33,Verde,Centro);
                if(Application.isPlaying)StartCoroutine(AnimarAlta(marca,sello));
                if(mantenerFoco)Enfocar(ok?boton:tabs[1]);
            }
        }
        Tipo(TipoMiliciano.Lancero,0);Tipo(TipoMiliciano.Ballestero,400);
        var rechazo=mil.ObtenerMotivoRechazoReclutamiento(TipoMiliciano.Lancero);
        if(rechazo!=MotivoRechazoReclutamiento.Ninguno)
            Texto(izq,MiliciaCaravana.ObtenerTextoMotivo(rechazo),0,578,774,56,22,Rojo,Centro,false,true);
        if(cm.mejoraCaravanaTiendas<m.Tope)
            Boton(izq,T("Ampliar tiendas","Upgrade tents","Melhorar tendas","升级帐篷")+"   ›",202,635,370,53,()=>Elegir(2)).GetComponentInChildren<TMP_Text>().color=Oro;
    }


    System.Collections.IEnumerator AnimarAlta(TMP_Text marca,Image sello)
    {
        var inicio=marca.rectTransform.anchoredPosition;
        for(float t=0;marca && t<1;t+=Time.unscaledDeltaTime/.85f)
        {
            marca.alpha=1-t*t;
            sello.color=new Color(1,1,1,marca.alpha);
            sello.transform.localScale=Vector3.one*(AccessibilitySettings.ReduceCameraSway?1:1+.14f*Mathf.Sin(Mathf.PI*t));
            marca.rectTransform.anchoredPosition=AccessibilitySettings.ReduceCameraSway?inicio:inicio+Vector2.up*(20*t);
            yield return null;
        }
        if(marca)Destroy(marca.gameObject);
        if(sello)Destroy(sello.gameObject);
    }
}
