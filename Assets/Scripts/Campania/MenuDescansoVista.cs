using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MenuDescansoVista
{
    private static readonly Color Verde = new Color32(145, 191, 110, 255);
    private static readonly Color Cobre = new Color32(221, 129, 91, 255);
    private static readonly Color Oro = new Color32(220, 185, 122, 255);
    private static readonly Color Marfil = VistaCampaniaUI.Marfil;
    private static readonly Color BordeTooltip = new Color32(157,122,78,255);
    private static readonly Color FondoTooltip = new Color32(31,24,20,255);
    private static readonly Color TextoTooltip = new Color32(246,226,196,255);
    readonly TextMeshProUGUI horario, salida, duracion, dia,partida,ventaja;
    readonly RectTransform barraExplorar, barraAtaque;
    readonly RelojDeMarcha reloj;
    private readonly RectTransform raiz;
    private readonly Button[] tareas = new Button[5];
    private readonly Image[] placas = new Image[5];
    private readonly RectTransform marca;
    private int tareaPrevia;
    private float inicioCambio = -1f, aperturaAyuda = -1f;
    private readonly CanvasGroup grupoAyuda;
    private Vector3 desdeCambio, hastaCambio;
    private readonly TextMeshProUGUI[] nombres = new TextMeshProUGUI[5];
    private readonly TextMeshProUGUI titulo, subtitulo, tituloDetalle, detalle, tituloExploracion, tituloEmboscada;
    private readonly TextMeshProUGUI racion, obras, plazoObras;
    private readonly TextMeshProUGUI[] encargos = new TextMeshProUGUI[6];
    private readonly TextMeshProUGUI exploracion, emboscada, tributos, ayuda, confirmar, textoTooltip;
    private readonly TextMeshProUGUI tituloAyuda, misionesAyuda, contenidoAyuda, accionAyuda;
    private readonly RectTransform filaTributos, tooltip, panelAyuda;
    private readonly Button cambiarAyuda;
    private string explicacionEmboscada;

    public MenuDescansoVista(RectTransform padre, Action<int> elegir, Action confirmarDescanso, Action cerrar,
        Action abrirTributos, Action abrirAyuda, Action cambiarSolicitud, Action cerrarAyuda)
    {
        raiz = VistaCampaniaUI.Rect(padre, "Descanso - Panel");
        raiz.anchorMin = raiz.anchorMax = raiz.pivot = new Vector2(.5f, .5f);
        raiz.sizeDelta = new Vector2(790,910);
        LibroDocumento.Vincular(raiz,"Descanso");
        LibroDocumento.Vestir(VistaCampaniaUI.Sólido(raiz,Color.white,true),"Consejo",2.5f);
        LibroUI.Papel(raiz,"Cinta",43,-3,65,89);
        var luna=LibroUI.Arte("TiendaFuego");
        if(luna)LibroUI.Imagen(raiz,"Luna",55,21,41,41,luna,Color.white).preserveAspect=true;
        titulo = Etiqueta(raiz,"Título",35,Marfil,133,21,421,55,alineacion:TextAlignmentOptions.Left);
        TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);
        dia=Etiqueta(raiz,"Día",24,Oro,560,27,129,40);
        var salir = Boton(raiz,"Cerrar",701,24,46,46,cerrar);
        Etiqueta(salir.transform,"×",30,Oro,0,0,46,46).text="×";
        LibroUI.Raya(raiz,43,94,704);
        duracion=Etiqueta(raiz,"Duración",24,Oro,43,97,332,35);
        LibroUI.Imagen(raiz,"Esfera",57,134,304,304,AcabadoMarcha.Disco(true),Color.white);
        reloj=Rect(raiz,"Horas de descanso",57,134,304,304).gameObject.AddComponent<RelojDeMarcha>();
        reloj.raycastTarget=false;
        for(int i=0;i<8;i++){
            float ang=i*Mathf.PI/4;
            Etiqueta(raiz,"Hora",19,Oro,191+Mathf.RoundToInt(97*Mathf.Sin(ang)),273-Mathf.RoundToInt(97*Mathf.Cos(ang)),36,26).text=(i*3).ToString("00");
        }
        partida=Etiqueta(raiz,"Partida",16,Oro,139,317,140,25);
        LibroUI.Raya(raiz,155,312,108);
        var astro=Resources.Load<Sprite>("Ascua/Margen/luna");
        if(astro)LibroUI.Imagen(raiz,"Noche",197,227,24,24,astro,Oro);
        horario=Etiqueta(raiz,"Hora de partida",42,Marfil,107,252,204,66);
        TipografiaInterfaz.Asignar(horario,TipografiaInterfaz.Nombre);
        salida=Etiqueta(raiz,"Intervalo",24,Oro,43,436,332,28);
        ventaja=Etiqueta(raiz,"Aliento negro",22,Verde,43,464,332,27);
        LibroUI.Imagen(raiz,"Eje",388,104,1,382,null,new Color(.88f,.64f,.36f,.35f));
        foreach(int y in new[]{94,495}){
            var remate=LibroUI.Imagen(raiz,"Rombo",384,y-4,9,9,null,Oro);
            remate.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }
        subtitulo=Etiqueta(raiz,"Tarea civil",24,Oro,407,97,332,35,alineacion:TextAlignmentOptions.Left);
        string[] recursos={"actividad_recoleccionsuministros","actividad_materiales","actividad_feria","actividad_cama","actividad_guardia"};
        for(int i=0;i<tareas.Length;i++){
            int id=i+1;
            var tarea=Boton(raiz,"Tarea civil "+id,403,138+i*69,342,65,()=>elegir(id));
            tareas[i]=tarea;placas[i]=tarea.GetComponent<Image>();
            LibroUI.Raya(tarea.transform,0,64,342);
            var punta=LibroUI.Imagen(tarea.transform,"Rombo",321,29,7,7,null,Oro);
            punta.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            var glifo=VistaCampaniaUI.Sólido(Rect(tarea.transform,"Símbolo",13,14,37,37),Marfil);
            glifo.sprite=Resources.Load<Sprite>("Imagenes/"+recursos[i]);
            glifo.enabled=glifo.sprite!=null;glifo.preserveAspect=true;
            nombres[i]=Etiqueta(tarea.transform,"Nombre",27,Marfil,60,9,195,47,alineacion:TextAlignmentOptions.Left);
            Etiqueta(tarea.transform,"Horas",24,Oro,255,9,62,47).text=MenuDescanso.DuracionTareaCivil(id)+L(" h"," h"," h"," 小时");
        }
        marca = Rect(raiz,"Selección",403,140,5,61);
        VistaCampaniaUI.Sólido(marca,Oro);
        LibroUI.Raya(raiz,43,495,704);
        tituloDetalle=Etiqueta(raiz,"Tarea elegida",30,Oro,45,498,700,37,alineacion:TextAlignmentOptions.Left);
        TipografiaInterfaz.Asignar(tituloDetalle,TipografiaInterfaz.Nombre);
        detalle=Etiqueta(raiz,"Efectos",25,Marfil,45,535,700,31,alineacion:TextAlignmentOptions.Left);
        racion=Etiqueta(raiz,"Ración",26,Marfil,45,566,700,33,alineacion:TextAlignmentOptions.Left);
        LibroUI.Raya(raiz,43,602,704);
        obras=Etiqueta(raiz,"Obras",26,Oro,45,606,660,33,alineacion:TextAlignmentOptions.Left);
        plazoObras=Etiqueta(raiz,"Plazo",25,Marfil,45,672,700,33,alineacion:TextAlignmentOptions.Left);
        for(int i=0;i<encargos.Length;i++)
            encargos[i]=Etiqueta(raiz,"Obra "+(i+1),26,Marfil,45+(i%3)*235,639+(i/3)*33,230,33,alineacion:TextAlignmentOptions.Left);
        var predExploracion=Rect(raiz,"Exploración",45,710,326,55);
        var predEmboscada=Rect(raiz,"Emboscada",416,710,326,55);
        LibroUI.Raya(raiz,43,764,704);
        tituloExploracion=Etiqueta(predExploracion,"Encabezado",25,Marfil,0,0,166,33,alineacion:TextAlignmentOptions.Left);
        tituloEmboscada=Etiqueta(predEmboscada,"Encabezado",25,Marfil,0,0,166,33,alineacion:TextAlignmentOptions.Left);
        exploracion=Etiqueta(predExploracion,"Probabilidad",26,Verde,202,0,123,33,alineacion:TextAlignmentOptions.Right);
        emboscada=Etiqueta(predEmboscada,"Probabilidad",26,Cobre,202,0,123,33,alineacion:TextAlignmentOptions.Right);
        RectTransform Pista(RectTransform p,Color c){
            LibroUI.Imagen(p,"Bisel",-2,38,330,9,null,new Color32(149,113,68,168));
            var pista=LibroUI.Imagen(p,"Probabilidad",0,39,326,7,null,new Color32(33,24,15,255));
            var v=LibroUI.Imagen(pista.transform,"Valor",0,0,326,5,null,c).rectTransform;
            v.pivot=new Vector2(0,.5f);v.anchoredPosition=new Vector2(0,-3.5f);
            for(int i=1;i<10;i++)LibroUI.Imagen(pista.transform,"División",i*32.6f,0,i==5?2:1,7,null,new Color32(30,19,9,182));
            return v;
        }
        barraExplorar=Pista(predExploracion,Verde);barraAtaque=Pista(predEmboscada,Cobre);
        filaTributos=(RectTransform)Boton(raiz,"Homenajes",185,769,418,43,abrirTributos).transform;
        ObituarioVisualDescanso.CrearVela(filaTributos, Resources.Load<Sprite>("Bitacora/VelaFuneraria"),
            Resources.Load<Sprite>("Bitacora/LlamaFuneraria"), new Vector2(-188, -4), 23);
        tributos = Etiqueta(filaTributos, "Pendientes y programados", 18, Oro, 43, 3, 336, 36, alineacion: TextAlignmentOptions.Left);
        Etiqueta(filaTributos, "Abrir", 20, Oro, 379, 3, 29, 36).text = "›";

        var pedir = Boton(raiz, "Pedir ayuda", 45, 827, 184, 48, abrirAyuda);
        var cuerno = Resources.Load<Texture2D>("Descanso/Cuerno");
        if (cuerno != null) VistaCampaniaUI.Textura(Rect(pedir.transform, "Cuerno", 8, 10, 25, 25), cuerno);
        ayuda=Etiqueta(pedir.transform,"Acción",22,Marfil,34,0,145,48);
        var descansar=Boton(raiz,"Confirmar descanso",507,822,239,58,confirmarDescanso);
        LibroDocumento.Vestir(descansar.GetComponent<Image>(),"Mejorar",4);
        if (TutorialDirector.Instance && TutorialDirector.Instance.IsRunning)
        {
            salir.gameObject.SetActive(false);
            TutorialTarget.Vincular((RectTransform)descansar.transform,"tut_tareacivil1");
        }
        confirmar=Etiqueta(descansar.transform,"Acción",26,Marfil,7,0,225,58);
        panelAyuda=Rect(raiz,"Detalle de ayuda",129,292,532,332);
        // El fondo opaco tapa las tareas desde el primer cuadro. Sólo entra el contenido.
        var superficie=panelAyuda;
        LibroDocumento.Vestir(VistaCampaniaUI.Sólido(superficie, Color.white, true), "Consejo", 7);
        var interior=Rect(superficie,"Contenido de la misión",0,0,532,332);
        grupoAyuda=interior.gameObject.AddComponent<CanvasGroup>();
        tituloAyuda = Etiqueta(interior, "Título", 30, Marfil, 18, 13, 432, 39);
        var salirAyuda = Boton(interior, "Cerrar ayuda", 460, 7, 56, 52, cerrarAyuda);
        Etiqueta(salirAyuda.transform, "×", 29, Oro, 0, 0, 56, 52).text = "×";
        misionesAyuda = Etiqueta(interior, "Disponibilidad", 26, Oro, 23, 54, 486, 34);
        contenidoAyuda = Etiqueta(interior, "Efectos", 26, Marfil, 27, 91, 478, 165);
        contenidoAyuda.lineSpacing = 0;
        cambiarAyuda = Boton(interior, "Alternar solicitud", 60, 262, 412, 48, cambiarSolicitud);
        accionAyuda = Etiqueta(cambiarAyuda.transform, "Acción", 26, Marfil, 5, 0, 402, 48);
        panelAyuda.gameObject.SetActive(false);

        tooltip = Rect(raiz, "Explicación", 36, 304, 361, 56);
        VistaCampaniaUI.Sólido(tooltip, BordeTooltip);
        var relleno = VistaCampaniaUI.Rect(tooltip, "Fondo opaco");
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = Vector2.one;
        relleno.offsetMin = new Vector2(3, 1);
        relleno.offsetMax = new Vector2(-1, -1);
        VistaCampaniaUI.Sólido(relleno, FondoTooltip);
        textoTooltip = Etiqueta(tooltip, "Texto", 22, TextoTooltip, 16, 7, 330, 42, alineacion: TextAlignmentOptions.MidlineLeft);
        textoTooltip.enableAutoSizing = false;
        textoTooltip.lineSpacing = 0;
        tooltip.gameObject.SetActive(false);
        Informacion(predExploracion, "Información de exploración", 167, 0, 42, 704,
            () => L("Chances de revelar nodos contiguos después del descanso.", "Chance to reveal adjacent nodes after resting.",
                "Chance de revelar pontos adjacentes após o descanso.", "休整后揭示相邻节点的概率。"));
        Informacion(predEmboscada, "Información de emboscada", 167, 0, 385, 704, () => explicacionEmboscada);
        Informacion(raiz, "Información de obras", 712, 606, 384, 596, () => L(
            "Las obras se pagan al encargarlas. Si cancelás antes de confirmar el descanso, recuperás los materiales. Se completan al terminar.",
            "Orders are paid up front. Cancel before confirming rest for a full refund. Upgrades take effect when rest ends.",
            "Você paga ao encomendar. Cancele antes de confirmar o descanso para recuperar os materiais. As melhorias valem ao fim do descanso.",
            "委托升级时支付材料。确认休整前取消可全额退还，休整结束时升级生效。"));
        EscucharTooltip(tareas[2], motivoFeria, 385, 271);
        EscucharTooltip(filaTributos.GetComponent<Button>(), () => L(
            "Por homenaje: 150 oro y 30 suministros. Alivia la Angustia. Cada homenaje programado suma 10 puntos al riesgo de emboscada si hay tirada.",
            "Each tribute costs 150 gold and 30 supplies, relieves grief and adds 10 percentage points to ambush risk when a roll applies.",
            "Cada tributo custa 150 de ouro e 30 suprimentos, alivia a angústia e soma 10 pontos ao risco se houver rolagem.",
            "每次悼念消耗150金币和30补给，缓解悲痛。若进行伏击判定，每次悼念增加10个百分点。"), 211, 746);
    }

    internal void Mostrar(bool visible)
    {
        tareaPrevia = 0;
        inicioCambio = -1f;
        raiz.gameObject.SetActive(visible);
        if(visible) Ubicar();
        tooltip.gameObject.SetActive(false);
        panelAyuda.gameObject.SetActive(false);
    }

    private int PreverObras(CampaignManager cm)
    {
        int nivel = cm.mejoraCaravanaAlmacen;
        int fila = 0;
        foreach (int obra in cm.obrasEncargadas)
        {
            if (obra == MenuCaravana.ObraAlmacen && nivel < MenuCaravana.MaxTierMejoraCaravana) nivel++;
            encargos[fila++].text = MenuCaravana.NombreObra(obra) + "  " + cm.CostoPagadoObra(obra);
        }
        for (int i = 0; i < encargos.Length; i++) encargos[i].gameObject.SetActive(i < fila);
        plazoObras.gameObject.SetActive(fila <= 3);
        if (fila <= 3)
        {
            plazoObras.rectTransform.anchoredPosition = new Vector2(45, fila == 0 ? -643 : -672);
            plazoObras.text = fila == 0
                ? L("Encarga en Caravana y construye al descansar.",
                    "Order upgrades in Caravan to build them during rest.",
                    "Encomende em Caravana e construa ao descansar.", "在车队界面委托升级，休整时施工。")
                : L("Las obras pagadas suben de nivel al terminar el descanso.", "Paid upgrades take effect when rest ends.",
                    "As melhorias pagas valem ao fim do descanso.", "已付款的升级在休整结束时生效。");
        }
        obras.text = fila == 0
            ? L("Sin obras encargadas · Materiales", "No orders · Materials",
                "Sem pedidos · Materiais", "暂无工程 · 材料") + "  " + cm.GetMaterialesActuales()
            : L("Obras pagadas", "Paid orders", "Obras pagas", "已付款的工程") + "  ·  " +
              cm.CostoObrasEncargadas() + " " + L("materiales", "materials", "materiais", "份材料");
        return nivel;
    }

    private void PreverDescanso(CampaignManager cm, int tarea, int horas, int programados, int minimo, int maximo, float extraFeria)
    {
        int nivelFinal = PreverObras(cm);
        int ahora = cm.GetSuministrosActuales();
        int homenajes = Mathf.Min(programados, Mathf.Min(ahora / ObituarioHomenajes.CostoSuministros,
            cm.GetOroActuales() / ObituarioHomenajes.CostoOro));
        int saldo = cm.DebugIgnorarCombatesActivo ? ahora : ahora - homenajes * ObituarioHomenajes.CostoSuministros;
        string esperanza = L("Esperanza", "Hope", "Esperança", "希望");
        string suministros = NombreTarea(1);

        // La comida precede a la recolección y a la mejora de la Despensa.
        bool amanecer = cm.CruzaAmanecer(horas);
        int diaria = (int)cm.ObtenerConsumoDiarioSuministros();
        int falta = amanecer ? Mathf.Max(0, diaria - saldo) : 0;
        int comida = amanecer && !cm.DebugIgnorarCombatesActivo ? diaria - falta : 0;
        saldo -= comida;
        string tipo = cm.BajasRaciones ? L("Bajas raciones", "Short rations", "Rações reduzidas", "削减口粮")
            : L("Ración", "Ration", "Ração", "口粮");
        racion.text = amanecer
            ? L("Amanecer", "Dawn", "Amanhecer", "黎明") + "  ·  " + tipo + "  " + comida + "/" + diaria
            : L("Sin amanecer", "No dawn during rest", "Sem amanhecer", "休整期间不经过黎明")
              + "  ·  " + tipo + "  " + diaria + L(" sin consumo", " not due", " sem consumo", " 未扣除");
        if (falta > 0)
            racion.text += "  ·  " + L($"Faltan {falta}", $"Short {falta}", $"Faltam {falta}", $"缺少 {falta}");
        int hambre = Mathf.CeilToInt(falta / (float)MejorasCaravanaBalance.SuministrosFaltantesPorEsperanza);
        int perdida = cm.PerdidaEsperanzaPrevista(hambre);
        if (amanecer && cm.BajasRaciones) perdida += cm.PerdidaEsperanzaPrevista(cm.EsperanzaPorBajasRaciones());
        if (perdida > 0) racion.text += "  ·  −" + perdida + " " + esperanza;
        racion.color = falta > 0 || perdida > 0 ? Cobre : Marfil;

        // La Feria se cobra por separado, después de completar las obras.
        tituloDetalle.text = NombreTarea(tarea);
        switch (tarea)
        {
            case 1:
            case 2:
                tituloDetalle.text += "  ·  +" + minimo + "–" + maximo + L(" al finalizar", " at the end", " ao terminar", "（结束时）");
                detalle.text = tarea == 1
                    ? (amanecer
                        ? L("La recolección llega después de la comida del amanecer.", "Supplies arrive after the dawn meal.",
                            "A coleta chega depois da refeição do amanhecer.", "收集的补给在黎明用餐后到账。")
                        : L("Los civiles reúnen suministros cerca del campamento.", "Civilians gather supplies near camp.",
                            "Os civis coletam suprimentos perto do acampamento.", "平民在营地附近收集补给。"))
                    : L("Los civiles reúnen materiales cerca del campamento.", "Civilians gather materials near camp.",
                        "Os civis coletam materiais perto do acampamento.", "平民在营地附近收集材料。");
                break;
            case 3:
                int bonus = cm.scMenuSequito && cm.scMenuSequito.TieneSequito(4) ? 5 : 0;
                int extra = cm.DebugIgnorarCombatesActivo ? 0 : Mathf.Min(saldo, (int)(cm.ObtenerConsumoDiarioSuministros(nivelFinal) * extraFeria));
                tituloDetalle.text += $"  ·  +{10+bonus}–{15+bonus} {esperanza}  ·  −{extra} {suministros}";
                int porcentaje = Mathf.RoundToInt(extraFeria * 100f);
                detalle.text = L($"Al final, {porcentaje}% extra de ración · Emboscada +5 puntos",
                    $"Extra {porcentaje}% ration at the end · Ambush risk +5 points",
                    $"Ao fim, {porcentaje}% extra de ração · Emboscada +5 pontos", $"结束时额外消耗每日口粮的 {porcentaje}% · 基础伏击率 +5 个百分点");
                break;
            case 4:
                tituloDetalle.text += "  ·  +6 " + esperanza;
                detalle.text = L("Fatiga a cero · Curación de personajes +10%", "Fatigue resets · Character healing +10%",
                    "Fadiga zerada · Cura dos personagens +10%", "疲劳清零 · 角色治疗效果 +10%");
                break;
            default:
                tituloDetalle.text += "  ·  −" + cm.PerdidaEsperanzaPrevista(10) + " " + esperanza;
                detalle.text = L("Menos riesgo de emboscada · Exploración +20 puntos", "Lower ambush risk · Exploration +20 points",
                    "Menor risco de emboscada · Exploração +20 pontos", "伏击风险降低 · 探索率 +20 个百分点");
                break;
        }
    }

    internal void Ubicar()
    {
        if(!raiz||!raiz.gameObject.activeInHierarchy)return;
        if (inicioCambio >= 0f) AnimarSeleccion();
        if (aperturaAyuda >= 0f && panelAyuda.gameObject.activeSelf)
        {
            float t = AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes
                ? 1f : Mathf.Clamp01((Time.unscaledTime - aperturaAyuda) / .16f);
            grupoAyuda.alpha = Mathf.SmoothStep(.68f, 1f, t);
            if (t >= 1f) aperturaAyuda = -1f;
        }
        var canvas=raiz.GetComponentInParent<Canvas>(true);
        if(!canvas)return;
        var area=(RectTransform)canvas.rootCanvas.transform;
        var factor=Mathf.Max(.1f,Mathf.Min(.79f,Mathf.Min((area.rect.height-274)/910,area.rect.width*.405f/790)));
        var escala=raiz.parent.lossyScale;
        if(escala.x<=0||escala.y<=0)return;
        raiz.localScale=new Vector3(factor*area.lossyScale.x/escala.x,factor*area.lossyScale.y/escala.y,1);
        raiz.position=area.TransformPoint(new Vector2(area.rect.xMax-395*factor-32,area.rect.yMin+HudAscuaCampania.AltoBarraInferior+raiz.rect.height*factor*.5f));
    }

    // La selección y las cifras se aplican de inmediato. Sólo se interpolan
    // el borde y las barras, desde su posición actual si se cambia otra vez.
    private void AnimarSeleccion()
    {
        float t = inicioCambio < 0f || AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes
            ? 1f : Mathf.Clamp01((Time.unscaledTime - inicioCambio) / .14f);
        var valor = Vector3.Lerp(desdeCambio, hastaCambio, Mathf.SmoothStep(0f, 1f, t));
        marca.anchoredPosition = new Vector2(403, valor.x);
        barraExplorar.sizeDelta = new Vector2(valor.y, 5);
        barraAtaque.sizeDelta = new Vector2(valor.z, 5);
        if (t >= 1f) inicioCambio = -1f;
    }

    public void Actualizar(int tarea, int horas, int minimo, int maximo, float extraFeria, int chanceExplorar, int chanceEmboscada, string sinTirada,
        bool feriaBloqueada, int pendientes, int programados, bool solicitud)
    {
        Ubicar();
        var cm=CampaignManager.Instance;
        if(cm){
            float h=cm.ObtenerHoraActual();
            bool oculta=CampaignManager.EsZonaSiempreNoche();
            reloj.Mostrar(oculta?0:h,horas);
            horario.text=oculta?"—":cm.FormatearHoraCampania(h+horas);
            salida.text=oculta?"":cm.FormatearHoraCampania(h)+"     →     "+horario.text;
            string Dia(int numero)=>L($"DÍA {numero}",$"DAY {numero}",$"DIA {numero}",$"第{numero}天");
            partida.text=oculta?"":L("PARTIDA","DEPARTURE","PARTIDA","出发")+" · "+Dia(cm.ObtenerDiaCalendario()+Mathf.FloorToInt((h+horas)/24));
            float margen=cm.GetDistanciaAlientoACaravana();
            ventaja.color=margen>horas?Verde:Cobre;
            ventaja.text=oculta?"":L("Aliento Negro","Black Breath","Sopro Negro","黑息")+"   "+(margen>0?"+":"")+Mathf.RoundToInt(margen)+L(" h"," h"," h"," 小时");
            dia.text=Dia(cm.ObtenerDiaCalendario());
            PreverDescanso(cm, tarea, horas, programados, minimo, maximo, extraFeria);
        }
        duracion.text=L("DESCANSO","REST","DESCANSO","休整")+"   ·   "+horas+L(" h"," h"," h"," 小时");
        titulo.text=L("Campamento","Camp","Acampamento","营地");
        subtitulo.text=L("TAREA DE LOS CIVILES","CIVILIAN TASK","TAREFA DOS CIVIS","平民任务");
        for (int i = 0; i < tareas.Length; i++)
        {
            nombres[i].text = NombreTarea(i + 1);
            placas[i].color=i+1==tarea?new Color32(255,195,145,255):new Color32(132,139,139,155);
            nombres[i].color = i + 1 == tarea ? Oro : Marfil;
        }
        tareas[2].interactable = !feriaBloqueada;
        if (tareaPrevia != tarea)
        {
            desdeCambio = new Vector3(marca.anchoredPosition.y, barraExplorar.sizeDelta.x, barraAtaque.sizeDelta.x);
            inicioCambio = tareaPrevia > 0 ? Time.unscaledTime : -1f;
            tareaPrevia = tarea;
        }
        hastaCambio = new Vector3(((RectTransform)tareas[tarea - 1].transform).anchoredPosition.y - 2,
            326 * Mathf.Clamp01(chanceExplorar * .01f), sinTirada == null ? 326 * Mathf.Clamp01(chanceEmboscada * .01f) : 0);
        AnimarSeleccion();
        tituloExploracion.text = L("Exploración", "Exploration", "Exploração", "探索");
        tituloEmboscada.text = L("Emboscada", "Ambush", "Emboscada", "伏击");
        exploracion.text = chanceExplorar + "%";
        emboscada.text = sinTirada == null ? chanceEmboscada + "%" : L("Sin tirada", "No roll", "Sem rolagem", "不判定");
        emboscada.color = sinTirada == null ? ColorEmboscada(chanceEmboscada) : Marfil;
        explicacionEmboscada = sinTirada ?? L("Chances de que la caravana sea atacada durante este descanso.",
            "Chance that the caravan is attacked during this rest.",
            "Chance de a caravana ser atacada durante este descanso.", "本次休整期间商队遭袭的概率。");
        filaTributos.gameObject.SetActive(pendientes > 0);
        int sinProgramar = Mathf.Max(0, pendientes - programados);
        string estadoPendientes = sinProgramar == 1 ? L("1 pendiente", "1 pending", "1 pendente", "待安排 1")
            : L($"{sinProgramar} pendientes", $"{sinProgramar} pending", $"{sinProgramar} pendentes", $"待安排 {sinProgramar}");
        string estadoProgramados = programados == 1 ? L("1 programado", "1 scheduled", "1 programado", "已安排 1")
            : L($"{programados} programados", $"{programados} scheduled", $"{programados} programados", $"已安排 {programados}");
        string estado = programados == 0 ? estadoPendientes : sinProgramar == 0 ? estadoProgramados : estadoPendientes + " · " + estadoProgramados;
        tributos.text = L("Homenajes", "Tributes", "Tributos", "悼念") + "  ·  " + estado;
        ayuda.text = solicitud ? L("Ayuda solicitada", "Help requested", "Ajuda solicitada", "已请求援助")
            : L("Pedir ayuda", "Ask for help", "Pedir ajuda", "请求援助");
        confirmar.text = L("Descansar", "Rest", "Descansar", "休整") + " · " + horas + L(" h", " h", " h", " 小时");
    }

    internal void MostrarAyuda(bool visible, int disponibles, bool solicitud, string recompensa)
    {
        tooltip.gameObject.SetActive(false);
        if (visible && !panelAyuda.gameObject.activeSelf) aperturaAyuda = Time.unscaledTime;
        panelAyuda.gameObject.SetActive(visible);
        if (visible) Ubicar();
        if (!visible) return;
        tituloAyuda.text = L("Misión de salvamento", "Rescue mission", "Missão de resgate", "救援任务");
        misionesAyuda.text = L($"Misiones disponibles: {disponibles}", $"Missions available: {disponibles}", $"Missões disponíveis: {disponibles}", $"可用任务：{disponibles}");
        contenidoAyuda.text = L("Usa una misión al completar el descanso. Se omite la tirada de emboscada.",
            "Uses one mission when the rest ends and skips the ambush roll.", "Usa uma missão ao fim do descanso e pula a rolagem de emboscada.",
            "休整结束时消耗一次救援任务，并跳过伏击判定。") + "\n" + recompensa;
        accionAyuda.text = solicitud ? L("Cancelar solicitud", "Cancel request", "Cancelar pedido", "取消请求")
            : L("Solicitar salvamento", "Request a rescue", "Solicitar resgate", "请求救援");
        cambiarAyuda.interactable = solicitud || disponibles > 0;
        RespuestaSonoraUI.Vincular(cambiarAyuda, solicitud ? "Cierre" : "Pulso");
    }

    private static string NombreTarea(int id) => id switch
    {
        2 => L("Materiales", "Materials", "Materiais", "材料"),
        3 => L("Feria", "Fair", "Feira", "集市"),
        4 => L("Día libre", "Day off", "Dia de folga", "休假"),
        5 => L("Estado de alerta", "On alert", "Em alerta", "警戒"),
        _ => L("Suministros", "Supplies", "Suprimentos", "补给")
    };

    private string motivoFeria() => tareas[2].interactable ? null : L("La lluvia impide organizar la Feria.",
        "Rain prevents holding the fair.", "A chuva impede a feira.", "下雨时无法举办集市。");

    private void Informacion(Transform padre, string nombre, int x, int y, int tx, int ty, Func<string> texto)
    {
        var boton = Boton(padre, nombre, x, y, 33, 33, () => AbrirTooltip(texto, tx, ty));
        var circulo = Resources.Load<Texture2D>("Descanso/Info");
        if (circulo != null)
        {
            boton.targetGraphic.color = Color.clear;
            VistaCampaniaUI.Textura(Rect(boton.transform, "Círculo", 1, 1, 31, 31), circulo);
        }
        Etiqueta(boton.transform, "i", 21, Oro, 0, 0, 33, 33, FontStyles.Italic).text = "i";
        EscucharTooltip(boton, texto, tx, ty);
    }

    private void EscucharTooltip(Button boton, Func<string> texto, int x, int y)
    {
        var eventos = boton.gameObject.AddComponent<EventTrigger>();
        foreach (var tipo in new[] { EventTriggerType.PointerEnter, EventTriggerType.Select, EventTriggerType.PointerExit, EventTriggerType.Deselect })
        {
            var entrada = new EventTrigger.Entry { eventID = tipo };
            bool abre = tipo == EventTriggerType.PointerEnter || tipo == EventTriggerType.Select;
            entrada.callback.AddListener(_ => { if (abre) AbrirTooltip(texto, x, y); else tooltip.gameObject.SetActive(false); });
            eventos.triggers.Add(entrada);
        }
    }

    private void AbrirTooltip(Func<string> texto, int x, int bordeInferior)
    {
        string contenido = texto();
        if (string.IsNullOrEmpty(contenido) || panelAyuda.gameObject.activeSelf) return;
        textoTooltip.text = contenido;
        float altoTexto = Mathf.Ceil(textoTooltip.GetPreferredValues(contenido, 330, 0).y);
        float alto = Mathf.Max(49, altoTexto + 18);
        tooltip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, alto);
        textoTooltip.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, alto - 14);
        tooltip.anchoredPosition = new Vector2(x, alto - bordeInferior);
        tooltip.SetAsLastSibling();
        tooltip.gameObject.SetActive(true);
    }

    private static Button Boton(Transform padre, string nombre, int x, int y, int ancho, int alto, Action accion)
    {
        var rect = Rect(padre, nombre, x, y, ancho, alto);
        LibroDocumento.Vestir(VistaCampaniaUI.Sólido(rect, Color.white, true), "Archivo", 7);
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = rect.GetComponent<Image>();
        var colores = boton.colors;
        colores.highlightedColor = colores.selectedColor = new Color32(246, 222, 177, 255);
        colores.pressedColor = new Color32(192, 169, 127, 255);
        boton.colors = colores;
        // Emitir el gesto antes de que el callback alterne Solicitar/Cancelar.
        RespuestaSonoraUI.Vincular(boton);
        boton.onClick.AddListener(() => accion());
        return boton;
    }

    // Amarillo (0%) -> naranja (25%) -> rojo (50% o más).
    private static readonly Color EmboscadaBaja = new Color32(232, 205, 90, 255);
    private static readonly Color EmboscadaMedia = new Color32(230, 130, 50, 255);
    private static readonly Color EmboscadaAlta = new Color32(210, 45, 35, 255);
    private const float EmboscadaMaximaColor = 50f;

    private static Color ColorEmboscada(int chance)
    {
        float t = Mathf.Clamp01(chance / EmboscadaMaximaColor);
        return t < .5f
            ? Color.Lerp(EmboscadaBaja, EmboscadaMedia, t * 2f)
            : Color.Lerp(EmboscadaMedia, EmboscadaAlta, (t - .5f) * 2f);
    }

    private static RectTransform Rect(Transform padre, string nombre, int x, int y, int ancho, int alto)
    {
        var rect = VistaCampaniaUI.Rect(padre, nombre);
        VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
        return rect;
    }

    private static TextMeshProUGUI Etiqueta(Transform padre, string nombre, float tamano, Color color,
        int x, int y, int ancho, int alto, FontStyles estilo = FontStyles.Normal, TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        var texto = VistaCampaniaUI.Texto(padre, nombre, tamano, color, alineacion, estilo);
        VistaCampaniaUI.Ubicar(texto.rectTransform, x, y, ancho, alto);
        VistaCampaniaUI.AjustarTexto(texto, tamano * .72f, tamano);
        EscaladoFuentesGlobal.PrepararAntesDeDibujar(texto);
        return texto;
    }

    private static string L(string es, string en, string pt, string zh) => VistaCampaniaUI.L(es, en, pt, zh);
}
