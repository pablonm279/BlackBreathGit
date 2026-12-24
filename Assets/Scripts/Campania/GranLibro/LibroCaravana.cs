using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static BitacoraTextos;
using static LibroUI;

public partial class MenuCaravana
{
    LibroCaravana registro;
    // Las vistas antiguas sólo se muestran en el tutorial. Ocultarlas antes de activar
    // el padre evita calcular el layout de dos pantallas completas.
    readonly List<GameObject> controlesTutorial=new();
    void PrepararRegistro(){
        if(LibroUI.TutorialClasico){
            foreach(var control in controlesTutorial)if(control)control.SetActive(true);
            controlesTutorial.Clear();
            if(registro)registro.gameObject.SetActive(false);
            return;
        }
        foreach(Transform hijo in MenuMejoras.transform){
            if((registro && hijo==registro.transform)||!hijo.gameObject.activeSelf)continue;
            controlesTutorial.Add(hijo.gameObject);
            hijo.gameObject.SetActive(false);
        }
    }
    void AbrirRegistro(){
        if(LibroUI.TutorialClasico){if(registro)registro.gameObject.SetActive(false);return;}
        if(!registro)registro=LibroUI.Caja(MenuMejoras.transform,"Registro de mejoras",0,0,1920,1080).gameObject.AddComponent<LibroCaravana>();
        registro.Abrir(this);
    }
    internal int Tope=>MaxTierMejoraCaravana;
    internal int[] Costes=>new[]{costoMejorarAntorchas,costoMejorarAlforjas,costoMejorarTiendas,costoMejorarCatalejos,costoMejorarAlmacen,costoMejorarDefensas};
    internal Action[] Obras=>new Action[]{MejorarAntorchas,MejorarAlforjas,MejorarTiendas,MejorarCatalejos,MejorarAlmacen,MejorarDefensas};
    internal TMP_Text[] Notas=>new TMP_Text[]{descAntorchas,descAlforjas,descTiendas,descCatalejos,descAlmacen,descDefensas};
    internal TMP_Text[] Mapas=>new TMP_Text[]{txtExplicacionVistaLejana,txtExplicacionExploracionPasiva,txtExploradores};
    // La comparativa consulta las mismas reglas que el menú y el combate.
    internal (string etiqueta,string valor)[] EfectosConsejo(int i,int nivel){
        var lista=new List<(string,string)>();
        switch(i){
            case 0:
                lista.Add((T("Visión durante la noche","Vision at night","Visão durante a noite","夜间视野"),
                    (CampaignManager.VisionBaseAntorchas(nivel)*10).ToString("0.##")));
                lista.Add((T("Probabilidad de encontrar ítems","Chance to find items","Chance de encontrar itens","发现物品的概率"),
                    "+"+CampaignManager.BonusObjetosAntorchas(nivel)+"%"));
                lista.Add((T("Horas por Material","Hours per Material","Horas por Material","每份材料时长"),FormatearHorasAntorchas(nivel)));
                break;
            case 1:
                lista.Add((T("Carga por buey","Load per ox","Carga por boi","每头牛负重"),"+"+ObtenerBonusCargaPorBueyAlforjas(nivel)));
                lista.Add((T("Espacios extra","Extra slots","Espaços extras","额外栏位"),"+"+ObtenerBonusItemsAlforjas(nivel)));
                break;
            case 2:
                lista.Add((T("Plazas de personajes extra","Extra character slots","Vagas de personagens extras","额外角色栏位"),"+"+(nivel-1)));
                lista.Add((T("Plazas de milicia","Militia slots","Vagas da milícia","民兵名额"),MiliciaBalance.ObtenerCapacidadPorNivelTiendas(nivel).ToString()));
                lista.Add((T("Curación de heridas","Wound healing","Cura de ferimentos","伤势痊愈"),"+"+ObtenerBonusHeridasTiendas(nivel)+"%"));
                break;
            case 3:
                lista.Add((T("Visión adicional","Extra sight","Visão adicional","额外视野"),"+"+ObtenerBonusVisionCatalejos(nivel)*10));
                break;
            case 4:
                lista.Add((T("Ahorro de suministros","Supply savings","Economia de provisões","节省补给"),ObtenerReduccionConsumoAlmacen(nivel)+"%"));
                lista.Add((T("Recolección de suministros","Supply gathering","Coleta de provisões","补给采集"),"+"+ObtenerBonusRecoleccionAlmacen(nivel)+"%"));
                break;
            case 5:
                var b=MiliciaBalance.ObtenerBonificacionDefensas(nivel);
                lista.Add((T("Menor riesgo de perder séquito","Reduced risk of losing followers","Menor risco de perder séquito","降低失去随从的风险"),ObtenerReduccionPerdidaSequitoDefensas(nivel)+"%"));
                lista.Add((T("Vida de la milicia","Militia HP","Vida da milícia","民兵生命"),"+"+b.vidaMaxima));
                lista.Add((T("Ataque de la milicia","Militia attack","Ataque da milícia","民兵攻击"),"+"+b.ataque));
                lista.Add((T("Daño de la milicia","Militia damage","Dano da milícia","民兵伤害"),"+"+b.danioPorcentaje+"%"));
                break;
        }
        return lista.ToArray();
    }
}
internal sealed partial class LibroCaravana : LibroAbierto
{
    MenuCaravana m;
    CampaignManager cm=>CampaignManager.Instance;
    int[] Rangos=>new[]{cm.mejoraCaravanaAntorchas,cm.mejoraCaravanaAlforjas,cm.mejoraCaravanaTiendas,
        cm.mejoraCaravanaCatalejos,cm.mejoraCaravanaAlmacen,cm.mejoraCaravanaDefensas};
    enum Vista { Mejoras, Milicia, Exploracion }
    Vista vista;
    int indice=2, nivelVista, materiales, ultima=-1;
    static readonly Color Cielo=new Color32(144,209,233,255), Cobre=new Color32(250,164,119,255),
        Borde=new Color32(147,106,62,255), Carmesi=new Color32(107,34,26,255);
    const TextAlignmentOptions Centro=TextAlignmentOptions.Center, Derecha=TextAlignmentOptions.MidlineRight;
    readonly TMP_Text[] saldos=new TMP_Text[4];
    readonly RectTransform[] tabs=new RectTransform[3];
    readonly RectTransform[] tarjetas=new RectTransform[6];
    readonly string[] iconos={"antorcha","alforjas","tiendas","catalejos","carro","barricadas"};
    string[] nombres,descripciones;
    string Nivel=>T("Nivel","Level","Nível","等级");
    static readonly string[] Grado={"","I","II","III","IV","V"};
    RectTransform banda;
    string Explorar=>T("Exploración","Scouting","Exploração","探索");
    void PrepararTaller(){
        if(tabla)return;
        Montar(T("Caravana","Caravan","Caravana","商队"),m.AbrirMenuMejorasDesdeHotkey,"Acta");
        var basePanel=der.GetComponent<Image>();
        basePanel.enabled=false;
        var titulo=cabecera.GetComponentInChildren<TMP_Text>();
        titulo.fontSizeMax=44;titulo.fontSize=44;
        var insignia=cabecera.Find("Pluma").GetComponent<Image>();
        insignia.sprite=Arte("AccesoCaravana");insignia.color=Color.white;
        var cinta=cabecera.Find("Cinta");if(cinta)cinta.gameObject.SetActive(false);
        var nombresRecursos=new[]{T("Materiales","Materials","Materiais","材料"),T("Civiles","Civilians","Civis","平民"),T("Oro","Gold","Ouro","金币"),T("Esperanza","Hope","Esperança","希望")};
        string[] recursos={"materiales","civiles","oro","esperanza"};
        for(int i=0;i<4;i++){
            int x=519+266*i;
            IconoRecurso(cabecera,recursos[i],x,12,48);
            Texto(cabecera,nombresRecursos[i],x+56,0,125,72,22,Suave);
            saldos[i]=Texto(cabecera,"",x+181,0,78,72,28,Marfil);
        }
        banda=Caja(tabla,"Secciones",54,161,1812,88);
        Imagen(banda,"Franja",0,0,1812,88,null,new Color(.04f,.03f,.03f,.65f));
        Raya(banda,0,87,1812);
        nombres=new string[6];
        for(int i=0;i<nombres.Length;i++)nombres[i]=MenuCaravana.NombreObra(i);
        descripciones=new[]{
            T("Las antorchas encendidas iluminan el camino de noche y cada Material rinde más horas. También aumentan la probabilidad de encontrar un ítem tras una victoria.","Lit torches light the way at night and each Material lasts longer. They also improve the chance of finding an item after a victory.","Tochas acesas iluminam o caminho à noite e cada Material dura mais horas. Também aumentam a chance de encontrar um item após uma vitória.","点燃火把可照亮夜路，每份材料可燃烧更久，还能提高获胜后找到物品的概率。"),
            T("Cada buey puede transportar más suministros y ganás espacio en el inventario.","Each ox can carry more supplies and you gain inventory space.","Cada boi leva mais provisões e você ganha espaço no inventário.","每头牛可携带更多补给，并增加物品栏空间。"),
            T("Más plazas para personajes y milicia. Las heridas leves y graves sanan antes. No cambia la recuperación de Vida ni el tratamiento de moribundos.","Adds character and militia slots. Light and severe wounds heal faster. HP recovery and treatment of the dying are unchanged.","Mais vagas para personagens e milícia. Feridas leves e graves saram antes. Não afeta a Vida nem o tratamento de moribundos.","增加角色和民兵名额，加速轻伤和重伤恢复。不影响生命值恢复或濒死治疗。"),
            T("La caravana disipa la niebla y distingue caminos a mayor distancia.","The caravan clears the fog and spots paths farther away.","A caravana dissipa a névoa e avista caminhos mais distantes.","驱散迷雾，发现更远的道路。"),
            T("La despensa de la caravana: la ración diaria rinde más y los civiles recolectan más Suministros al descansar.","The caravan's larder: the daily ration goes further and civilians gather more Supplies while resting.","A despensa da caravana: a ração diária rende mais e os civis coletam mais Suprimentos ao descansar.","车队的粮仓：每日口粮更耐用，平民休整时采集更多补给。"),
            T("Mejorá las trampas, las barricadas y el equipo de la milicia. Reducí el riesgo de perder un séquito tras una derrota.","Improve traps, barricades and militia gear. Reduce the risk of losing followers after a defeat.","Melhore armadilhas, barricadas e o equipamento da milícia. Reduza o risco de perder um séquito após uma derrota.","改善陷阱、路障和民兵装备，降低战败后失去随从的风险。")};
    }

    static void IconoRecurso(Transform p,string nombre,int x,int y,int tam){
        Imagen(p,nombre,x,y,tam,tam,Resources.Load<Sprite>("Imagenes/RecursosSprites/"+nombre),Color.white).preserveAspect=true;
    }
    void OnDisable(){
        if(resalte!=null){StopCoroutine(resalte);resalte=null;}
        if(der && der.childCount>0 && der.GetChild(0).TryGetComponent<CanvasGroup>(out var g))g.alpha=1;
        if(cambioVista!=null)StopCoroutine(cambioVista);
        cambioVista=null;
        if(izquierda)izquierda.alpha=1;
        if(derecha)derecha.alpha=1;
    }
    internal void Abrir(MenuCaravana menu){
        m=menu;
        gameObject.SetActive(true);
        PrepararTaller();
        Reanudar();
        Sonar("papel");
        // Al abrir ya hay un fundido del libro completo.
        vista=Vista.Mejoras;
        if (TutorialDirector.Instance && TutorialDirector.Instance.CurrentStepId is "Alforjas1" or "Alforjas2")
            indice=1;
        MostrarNivelDisponible();
    }
    protected override void LateUpdate(){
        base.LateUpdate();
        if(!tabla||!cm||!m)return;
        bool nuevo=materiales!=cm.GetMaterialesActuales();
        if(nuevo)m.ActualizarMejoras();
        if(nuevo||EstadoActual()!=estadoMilicia)Dibujar();
    }
    void Cabecera(){
        materiales=cm.GetMaterialesActuales();
        estadoMilicia=EstadoActual();
        saldos[0].text=materiales.ToString();saldos[1].text=((int)cm.GetCivilesActual()).ToString();
        saldos[2].text=cm.GetOroActuales().ToString();saldos[3].text=cm.GetEsperanzaActual().ToString();
        var textos=new[]{T("Mejoras","Upgrades","Melhorias","升级"),RotuloMilicia(),Explorar};
        Sprite[] sellos={Arte("Carromato"),VistaMilicia.Emblema,Resources.Load<Sprite>("Imagenes/catalejos")};
        for(int i=0;i<3;i++){
            int k=i;
            if(!tabs[i]){
                var t=tabs[i]=Boton(banda,"",384+k*348,0,347,87,()=>Cambiar((Vista)k));
                t.name=new[]{"Mejoras","AbrirMilicia","Exploración"}[i];
                Imagen(t,"Sello",32,20,47,47,sellos[i],k==1?Color.white:Oro).preserveAspect=true;
                Texto(t,"",86,0,246,86,29,Marfil,Centro);
                Imagen(t,"Selección",0,84,347,3,null,Oro);
                Rombo(t,168,80,12,Oro);
            }
            var tab=tabs[i].gameObject;
            AtajoBotonMando.Asignar(tab,GlifoMando.HombroIzq,new Vector2(0,1)).enabled=i==((int)vista+2)%3;
            AtajoBotonMando.Asignar(tab,GlifoMando.HombroDer,new Vector2(1,1)).enabled=i==((int)vista+1)%3;
            var rotulo=tabs[i].GetComponentInChildren<TMP_Text>();
            rotulo.text=textos[i];rotulo.color=k==2?Cielo:k==1?Cobre:Marfil;
            var activo=(int)vista==k;
            tabs[i].GetComponent<LibroToque>().MarcarSeleccion(activo);
            Tono(tabs[i],activo?Carmesi:Color.clear);
            tabs[i].Find("Selección").gameObject.SetActive(activo);
            tabs[i].Find("Rombo").gameObject.SetActive(activo);
        }
    }
    static void Tono(RectTransform boton,Color color){
        boton.GetComponent<Image>().color=color;
        boton.GetComponent<LibroToque>().baseColor=color;
    }
    static void Rombo(Transform p,int x,int y,int tam,Color color){
        var r=Imagen(p,"Rombo",x,y,tam,tam,null,color).rectTransform;
        r.localRotation=Quaternion.Euler(0,0,45);
    }
    static RectTransform Panel(Transform p,int x,int y,int w,int h,bool marcado=false){
        var fondo=Imagen(p,"Panel",x,y,w,h,Arte("HojaViaje"),new Color(.74f,.78f,.83f));
        var r=fondo.rectTransform;
        if(marcado)Imagen(r,"Lacre",0,0,w,h,null,new Color(.44f,.11f,.06f,.68f));
        Color borde=marcado?Oro:Borde;
        for(int i=0;i<2;i++){
            Imagen(r,"Filete",0,i*(h-1),w,1,null,borde);
            Imagen(r,"Filete",i*(w-1),0,1,h,null,borde);
            Imagen(r,"Esquina",6+i*(w-34),6+i*(h-14),22,2,null,borde);
            Imagen(r,"Esquina",6+i*(w-14),6+i*(h-34),2,22,null,borde);
        }
        return r;
    }
    static RectTransform Accion(Transform p,string texto,int x,int y,int w,Action comprar,bool habilitada,string ayuda=null){
        var b=Boton(p,texto,x,y,w,72,comprar,ayuda,false,"Mejorar");
        var t=b.GetComponentInChildren<TMP_Text>();
        t.fontSizeMax=29;t.color=Marfil;
        b.GetComponent<Button>().interactable=habilitada;
        if(!habilitada)b.gameObject.AddComponent<CanvasGroup>().alpha=.5f;
        return b;
    }
    void Cambiar(Vista destino){
        vista=destino;
        MostrarNivelDisponible();
        if(!isActiveAndEnabled || AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes)return;
        if(cambioVista!=null)StopCoroutine(cambioVista);
        cambioVista=StartCoroutine(Entrada());
    }
    void MostrarNivelDisponible(){
        nivelVista=Mathf.Min(m.Tope,Rangos[indice]+1);
        Dibujar();
    }
    void Dibujar(TipoMiliciano? alta=null,bool foco=false){
        Cabecera();
        if(vista!=Vista.Mejoras || !mostrandoTarjetas)Vaciar(izq);
        mostrandoTarjetas=vista==Vista.Mejoras;
        if(!mostrandoTarjetas){atajoCerrar.enabled=true;detalleActual=null;Vaciar(der);}
        bool milicia=vista==Vista.Milicia;
        Lugar(izq,106,284,milicia?774:954,694);
        Lugar(der,milicia?918:1098,284,milicia?896:716,694);
        if(milicia)MostrarMilicia(alta,foco);
        else if(vista==Vista.Exploracion)Exploracion();
        else {Mejoras();Detalle();}
    }
    Coroutine cambioVista;
    CanvasGroup izquierda,derecha;
    IEnumerator Entrada(){
        if(!izquierda)izquierda=izq.GetComponent<CanvasGroup>();
        if(!derecha)derecha=der.gameObject.AddComponent<CanvasGroup>();
        for(float t=0;t<.15f;t+=Mathf.Min(Time.unscaledDeltaTime,1f/30)){
            izquierda.alpha=derecha.alpha=Mathf.SmoothStep(.45f,1,t/.15f);
            yield return null;
        }
        izquierda.alpha=derecha.alpha=1;
        cambioVista=null;
    }
    void Elegir(int id){
        indice=id;
        if(vista==Vista.Mejoras){
            MostrarNivelDisponible();
            ResaltarDetalle();
        }
        else Cambiar(Vista.Mejoras);
        Enfocar(tarjetas[id]);
    }
    static void Enfocar(RectTransform destino){
        AtajoBotonMando.Enfocar(destino);
        if(EventSystem.current && destino && !EventSystem.current.alreadySelecting)
            EventSystem.current.SetSelectedGameObject(destino.gameObject);
    }
    bool mostrandoTarjetas;
    readonly (int nivel,int coste,bool alcanza,int estado,int pagado,bool elegida,int idioma)[] estadosTarjetas=
        new (int,int,bool,int,int,bool,int)[6];
    void Mejoras(){
        var costes=m.Costes;var niveles=Rangos;
        for(int i=0;i<6;i++){
            int id=i,n=niveles[i],c=costes[i];
            // La descripción cambia al elegir otra mejora. Conservar las tarjetas intactas.
            int obra=cm.ObraEnCurso(i)?1:cm.ObraEncargada(i)?2:0;
            int pago=obra==2?cm.CostoPagadoObra(i):0;
            var estado=(n,c,c<=materiales,obra,pago,i==indice,Idioma);
            if(tarjetas[i] && tarjetas[i].parent.parent==izq){
                if(estadosTarjetas[i]==estado)continue;
                var previo=tarjetas[i].parent;
                previo.gameObject.SetActive(false);
                previo.SetParent(null,false);
                Destroy(previo.gameObject);
            }
            estadosTarjetas[i]=estado;
            var p=Panel(izq,i%3*324,i/3*357,306,337,i==indice);
            p.SetSiblingIndex(i);
            var b=tarjetas[i]=Boton(p,"",0,0,306,337,()=>Elegir(id));
            b.name=nombres[i];
            Tono(b,Color.clear);
            var foco=Imagen(b,"Foco",31,319,244,4,null,Marfil);
            foco.canvasRenderer.SetAlpha(0);
            b.GetComponent<LibroToque>().subrayado=foco;
            var oficio=Imagen(b,"Oficio",87,32,132,132,Resources.Load<Sprite>("Imagenes/"+iconos[i]),Oro);
            oficio.preserveAspect=true;
            if(obra==2 && n<m.Tope) CintaPreparacion(b,306);
            Texto(b,nombres[i],12,176,282,47,32,i==indice?Activo:Marfil,Centro,true);
            for(int j=0;j<m.Tope;j++)Rombo(b,96+25*j,241,13,j<n?Oro:new Color(.38f,.30f,.22f));
            if(n>=m.Tope)Texto(b,Maximo,8,272,290,42,22,Verde,Centro);
            else if(obra==1)Texto(b,EnObra,8,272,290,42,22,Verde,Centro);
            else if(obra==2)Texto(b,pago>0?Encargada+"  ·  "+pago:Encargada,8,272,290,42,26,Activo,Centro);
            else{
                IconoRecurso(b,"materiales",103,273,41);
                Texto(b,c.ToString(),151,270,92,48,27,c>materiales?Rojo:Marfil);
            }
        }
    }
    string Maximo=>T("Nivel máximo","Maximum level","Nível máximo","最高等级");
    // Cinta diagonal en la esquina superior derecha de la tarjeta entera (no del icono).
    const float LadoCintaPreparacion=176;
    void CintaPreparacion(RectTransform tarjeta,float anchoTarjeta){
        float lado=LadoCintaPreparacion,e=lado/132f;
        var caja=Caja(tarjeta,"Cinta en preparación",anchoTarjeta-lado,0,lado,lado);
        var cinta=caja.gameObject.AddComponent<CintaObraCaravana>();
        cinta.color=new Color32(98,58,34,248);
        cinta.raycastTarget=false;
        var rotulo=Texto(caja,T("En preparación","Queued","Em preparação","待施工"),
            0,0,88*e,17*e,14*e,new Color32(255,233,194,255),Centro,true);
        rotulo.raycastTarget=false;
        rotulo.enableAutoSizing=true;
        rotulo.fontSizeMin=10*e;
        rotulo.fontSizeMax=14*e;
        rotulo.rectTransform.pivot=new Vector2(.5f,.5f);
        rotulo.rectTransform.anchoredPosition=new Vector2(93*e,-39*e);
        rotulo.rectTransform.localRotation=Quaternion.Euler(0,0,-45);
    }
    // La tarjeta muestra el importe abonado aunque el precio de la mejora cambie.
    string EnObra=>T("En obra","Under construction","Em obra","建造中");
    string Encargada=>T("Encargada","Ordered","Encomendada","已委托");
    bool Inmediata=>LibroUI.TutorialClasico;
    void ResaltarDetalle(){
        if(!isActiveAndEnabled||AccessibilitySettings.ReduceCameraSway||AccessibilitySettings.ReduceFlashes)return;
        if(der.childCount==0)return;
        var panel=der.GetChild(0).gameObject;
        if(!panel.TryGetComponent<CanvasGroup>(out var grupo))grupo=panel.AddComponent<CanvasGroup>();
        if(resalte!=null)StopCoroutine(resalte);
        resalte=StartCoroutine(Revelar(grupo));
    }
    Coroutine resalte;
    IEnumerator Revelar(CanvasGroup grupo){
        // Sólo se anima el detalle nuevo. La tabla permanece fija al comparar niveles.
        for(float t=0;grupo&&t<.13f;t+=Time.unscaledDeltaTime){
            grupo.alpha=Mathf.SmoothStep(.74f,1,t/.13f);
            yield return null;
        }
        if(grupo)grupo.alpha=1;
    }
    bool PuedeMostrarObraProductiva => !Inmediata && cm.estadosCaravana != null
        && cm.estadosCaravana.ObtenerStacks(TipoEstadoCaravana.Productivos) > 0;
    bool HayDescansoImproductivo => cm.estadosCaravana != null
        && cm.estadosCaravana.ObtenerStacks(TipoEstadoCaravana.Improductivos) > 0;
    void PieObras(RectTransform p,bool encargada){
        if ((!encargada && PuedeMostrarObraProductiva) || HayDescansoImproductivo)
        {
            var etiqueta = Texto(p, PuedeMostrarObraProductiva && !encargada
                ? EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Productivos)
                    + T(" · Pagás el costo habitual"," · Pay the normal cost"," · Pague o custo normal"," · 支付正常费用")
                : EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Improductivos)
                    + T(" · No empieza en el próximo descanso"," · Won't start during the next rest",
                        " · Não começa no próximo descanso"," · 下次休整时不开工"),43,639,630,38,23,Suave,Centro);
            EnlacesEstadoEvento.VincularFueraDeEvento(etiqueta);
            return;
        }
        string resumen=T("Se paga y se completa al terminar el próximo descanso",
            "Paid and completed at the end of the next rest.",
            "Paga e concluída ao fim do próximo descanso.", "下次休整结束时支付并完成。");
        Texto(p,resumen,43,639,630,38,23,Suave,Centro);
    }
    void Comparar(int nivel){
        nivelVista=nivel;Detalle();ResaltarDetalle();
        Enfocar(der.GetChild(0).Find("Nivel "+nivel) as RectTransform);
    }
    (int id,int nivel,int vista,int coste,int saldo,int idioma,bool inmediata,bool curso,bool encargada,int pago,string milicia,bool productiva,bool improductiva)? detalleActual;
    void Detalle(){
        int id=indice,r=Rangos[id],c=m.Costes[id];
        var estado=(id,r,nivelVista,c,materiales,Idioma,Inmediata,cm.ObraEnCurso(id),
            cm.ObraEncargada(id),cm.CostoPagadoObra(id),RotuloMilicia(),PuedeMostrarObraProductiva,HayDescansoImproductivo);
        if(detalleActual==estado && der.childCount>0)return;
        detalleActual=estado;
        Vaciar(der);
        var p=Panel(der,0,0,716,694);
        Texto(p,Nivel.ToUpperInvariant()+"  "+Grado[r],43,29,267,38,21,Oro).characterSpacing=3;
        if(id==2||id==5)
            Boton(p,RotuloMilicia()+"  ›",381,23,292,53,IrAMilicia).GetComponentInChildren<TMP_Text>().color=Cobre;
        Texto(p,nombres[id],42,77,628,65,44,Oro,TextAlignmentOptions.MidlineLeft,true);
        Texto(p,descripciones[id],43,144,630,94,25,Suave,TextAlignmentOptions.TopLeft,false,true);
        for(int j=1;j<=m.Tope;j++){
            int n=j;
            var b=Boton(p,Grado[j],43+(j-1)*128,243,116,54,()=>Comparar(n));
            b.name="Nivel "+j;
            Tono(b,j==nivelVista?new Color32(108,57,29,255):j<=r?new Color32(79,56,39,255):new Color32(47,39,34,255));
            b.GetComponentInChildren<TMP_Text>().color=j==nivelVista?Activo:Marfil;
        }
        bool comparar=nivelVista!=r;
        var actual=m.EfectosConsejo(id,r);var futuro=m.EfectosConsejo(id,nivelVista);
        Texto(p,T("Actual","Current","Atual","当前")+(comparar?"    →    "+Nivel+" "+Grado[nivelVista]:""),43,311,630,40,21,Oro);
        for(int j=0;j<actual.Length;j++){
            int y=356+j*51;
            Texto(p,actual[j].etiqueta,43,y,374,46,25,Marfil);
            Texto(p,actual[j].valor,425,y,94,46,26,Marfil,Derecha);
            if(comparar){
                Texto(p,"→",524,y,44,46,23,Suave,Centro);
                Texto(p,futuro[j].valor,565,y,107,46,27,Activo,Derecha);
            }
            Raya(p,43,y+47,629);
        }
        atajoCerrar.enabled=nivelVista==Mathf.Min(r+1,m.Tope);
        if(!atajoCerrar.enabled){
            var volver=Boton(p,T("Volver a la mejora disponible","Back to available upgrade","Voltar à melhoria disponível","返回可用升级"),43,585,630,68,()=>Comparar(Mathf.Min(r+1,m.Tope)));
            volver.name="Volver a nivel disponible";
            volver.GetComponent<LibroToque>().cierraVentana=true;
            AtajoBotonMando.Volver(volver);
            RespuestaSonoraUI.Vincular(volver.GetComponent<Button>(),"Cierre");
        }else if(r==m.Tope)Texto(p,Maximo,43,580,630,72,30,Verde,Centro);
        else if(cm.ObraEnCurso(id))Texto(p,EnObra+"  ·  "+T("se termina al cerrar el descanso","finishes when the rest ends","termina ao fim do descanso","休整结束时完成"),43,580,630,72,26,Verde,Centro);
        else if(cm.ObraEncargada(id)){
            int reembolso=cm.CostoPagadoObra(id);
            string cancelar=T($"Cancelar · +{reembolso} materiales",$"Cancel · +{reembolso} materials",
                $"Cancelar · +{reembolso} materiais",$"取消委托 · 返还 {reembolso} 份材料");
            if (reembolso == 0) cancelar=T("Cancelar encargo","Cancel order","Cancelar encomenda","取消委托");
            var b=Accion(p,cancelar,43,566,630,()=>Comprar(id,r,c),true);
            b.name="Cancelar encargo "+nombres[id];
            RespuestaSonoraUI.Vincular(b.GetComponent<Button>(),"Cierre");
            PieObras(p,true);
        }
        else{
            var b=Accion(p,PuedeMostrarObraProductiva?T("Completar ahora","Finish now","Concluir agora","立即完成"):Inmediata?T("Mejorar","Upgrade","Melhorar","升级"):T("Encargar","Order","Encomendar","委托"),43,566,630,()=>Comprar(id,r,c),materiales>=c || (!Inmediata && !PuedeMostrarObraProductiva));
            b.name="Mejorar "+nombres[id];
            if (id==1) TutorialTarget.Vincular(b,"tut_mejorabtnalforjas");
            var texto=b.GetComponentInChildren<TMP_Text>();
            Lugar(texto.rectTransform,100,0,259,72);texto.alignment=Derecha;
            IconoRecurso(b,"materiales",376,15,43);
            Texto(b,c.ToString(),427,0,115,72,27,Marfil);
            if(materiales<c && (Inmediata || PuedeMostrarObraProductiva))Texto(p,T("Faltan materiales","Not enough materials","Faltam materiais","材料不足")+"  ·  "+(c-materiales),43,639,630,38,26,Rojo,Centro);
            else if(!Inmediata)PieObras(p,false);
        }
    }
    void Comprar(int id,int r,int c){
        if(ultima==Time.frameCount||vista!=Vista.Mejoras||indice!=id)return;
        ultima=Time.frameCount;
        m.ActualizarMejoras();
        bool cancelar=cm.ObraEncargada(id);
        if(Rangos[id]==r&&m.Costes[id]==c&&!cm.ObraEnCurso(id)&&(cancelar||(!Inmediata && !PuedeMostrarObraProductiva)||c<=cm.GetMaterialesActuales())){
            bool productiva = !cancelar && PuedeMostrarObraProductiva;
            bool cumplidaAlInstante = productiva && cm.TryCompletarObraProductiva(id);
            if (!productiva)
                m.Obras[id]();
            if (!cancelar && id==MenuCaravana.ObraAlforjas && cm.ObraEncargada(id) &&
                TutorialDirector.Instance && TutorialDirector.Instance.CurrentStepId=="Alforjas1")
                TutorialEvents.Emit("ui.mejoraralforjas",m.gameObject);
            if(Rangos[id]>r){
                Sonar("Ruta",true);
                if (!cumplidaAlInstante)
                    cm.libroObras.Insert(0,T("Día ","Day ","Dia ","第 ")+cm.numeroTurno+"   ·   "+nombres[id]+"   "+r+" → "+(r+1)+"   ·   −"+c);
            }
            else Sonar("papel");
        }
        Elegir(id);
    }

    void Exploracion(){
        var mapa=Panel(izq,0,0,954,694);
        var textos=m.Mapas;
        Color jade=new Color32(144,222,205,255);
        Color pergamino=new Color32(238,229,207,255);
        void Fondo(RectTransform hoja,float ancho,Color tono){
            var fondo=Caja(hoja,"Carta de navegación",16,16,ancho-32,662).gameObject.AddComponent<CartaExploracion>();
            fondo.raycastTarget=false;
            fondo.color=tono;
        }
        Fondo(mapa,954,new Color32(18,70,79,186));
        Texto(mapa,Explorar,44,18,862,66,44,Marfil,TextAlignmentOptions.MidlineLeft,true);
        void Seccion(int i,string nombre,string valor,int y,int alto,Color acento,string defecto=""){
            var contenido=textos[i]?textos[i].text:"";
            if(string.IsNullOrWhiteSpace(contenido))contenido=defecto;
            string cuerpo=contenido;
            if(cuerpo.StartsWith("<u>")&&cuerpo.Contains("\n"))cuerpo=cuerpo.Substring(cuerpo.IndexOf('\n')+1);
            string detalles="";
            // El resumen de MenuCaravana empieza con el valor que ya figura en el encabezado.
            int resumen=cuerpo.IndexOf("\n\n<color=",StringComparison.Ordinal);
            if(i!=2 && resumen>=0){
                var lineas=Limpiar(cuerpo.Substring(resumen)).Split('\n');
                if(lineas.Length>1)detalles=string.Join("   ·   ",lineas,1,lineas.Length-1);
                cuerpo=cuerpo.Substring(0,resumen);
            }else if(i==2 && cuerpo==defecto){
                int salto=cuerpo.LastIndexOf('\n');
                if(salto>=0){
                    detalles=cuerpo.Substring(salto+1);
                    cuerpo=cuerpo.Substring(0,salto);
                }
            }
            cuerpo=cuerpo.Replace("#DFEA02","#FFCE6C").Replace("\n\n","\n");
            var bloque=Imagen(mapa,"Detalle",44,y,866,alto,null,Color.clear);
            var r=bloque.rectTransform;
            Imagen(r,"Acento",0,9,4,31,null,acento);
            Texto(r,nombre,19,0,656,49,33,acento);
            Texto(r,valor,680,0,186,49,38,Oro,Derecha);
            float espacio=alto-56;
            if(detalles.Length>0){
                var datos=Texto(r,detalles,0,alto-42,866,38,24,i==2?Oro:Cobre);
                espacio-=40;
                if(datos.GetPreferredValues(detalles,10000,10000).x>866){
                    bloque.raycastTarget=true;
                    Toque(bloque.gameObject,contenido);
                }
            }
            var informacion=Texto(r,cuerpo,0,50,866,espacio,26,pergamino,TextAlignmentOptions.TopLeft,false,true);
            if(!bloque.raycastTarget && informacion.GetPreferredValues(cuerpo,866,10000).y>espacio){
                bloque.raycastTarget=true;
                Toque(bloque.gameObject,contenido);
            }
            if(i!=0)Raya(r,0,alto,866);
        }
        Seccion(1,T("Exploración pasiva","Passive scouting","Exploração passiva","被动探索"),cm.ObtenerChanceExploracionPasiva()+"%",86,207,jade);
        Seccion(2,T("Exploración activa","Active scouting","Exploração ativa","主动探索"),cm.ObtenerChanceScout()+"%",301,165,Cielo,
            T("Enviá exploradores a un nodo adyacente desconocido. Solo pueden avanzar un tramo por vez.\n30 civiles disponibles · 50 de oro · 3 h",
            "Send scouts to an unknown adjacent node. They can move one leg at a time.\n30 available civilians · 50 gold · 3 h",
            "Envie exploradores a um ponto adjacente desconhecido. Só podem avançar um trecho por vez.\n30 civis disponíveis · 50 de ouro · 3 h",
            "派遣斥候前往相邻的未知节点，每次只能前进一段。\n30 名可用平民 · 50 金币 · 3 小时"));
        Seccion(0,T("Rango de visión","Sight range","Alcance de visão","视野"),(cm.ObtenerAlcanceVisionEnPasos()*10f).ToString("0.###"),474,199,jade);
        var p=Panel(der,0,0,716,694);
        Fondo(p,716,new Color32(105,61,32,155));
        Texto(p,T("Equipo de viaje","Travel equipment","Equipamento de viagem","旅行装备"),44,18,628,66,41,Marfil,TextAlignmentOptions.MidlineLeft,true);
        void Equipo(int id,int y){
            Imagen(p,nombres[id],43,y,86,86,Resources.Load<Sprite>("Imagenes/"+iconos[id]),Oro).preserveAspect=true;
            Texto(p,nombres[id]+"   "+Grado[Rangos[id]],148,y,514,81,36,Oro);
            var descripcion=Texto(p,descripciones[id],44,y+88,628,112,26,pergamino,TextAlignmentOptions.TopLeft,false,true);
            string ayuda=descripcion.GetPreferredValues(descripciones[id],628,10000).y>112?descripciones[id]:null;
            var enlace=Boton(p,"",44,y+208,628,54,()=>Elegir(id),ayuda);
            Texto(enlace,T("Ver mejora","View upgrade","Ver melhoria","查看升级")+"  ›",0,0,628,54,26,jade,Centro);
        }
        Equipo(3,92);Raya(p,44,367,628);Equipo(0,382);
    }
}

// La tinta se desvanece sobre el papel original. La rosa se dibuja en la misma malla.
internal sealed class CartaExploracion : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();
        Rect r=rectTransform.rect;
        Color fin=color;
        fin.a=0;
        vh.AddVert(new Vector2(r.xMin,r.yMin),fin,Vector2.zero);
        vh.AddVert(new Vector2(r.xMin,r.yMax),color,Vector2.zero);
        vh.AddVert(new Vector2(r.xMax,r.yMax),color,Vector2.zero);
        vh.AddVert(new Vector2(r.xMax,r.yMin),fin,Vector2.zero);
        vh.AddTriangle(0,1,2);
        vh.AddTriangle(2,3,0);

        Vector2 centro=new Vector2(r.xMax-167,r.yMax-102);
        Vector2 Punto(float grados,float radio){
            float a=grados*Mathf.Deg2Rad;
            return centro+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radio;
        }
        void Triangulo(Vector2 a,Vector2 b,Vector2 c,byte alfa){
            Color32 tinta=new Color32(255,220,156,alfa);
            int n=vh.currentVertCount;
            vh.AddVert(a,tinta,Vector2.zero);
            vh.AddVert(b,tinta,Vector2.zero);
            vh.AddVert(c,tinta,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
        }
        for(int i=0;i<72;i++){
            float a=i*5;
            var u=Punto(a,72);
            var v=Punto(a+5,72);
            Triangulo(u,v,Punto(a,70),34);
            Triangulo(v,Punto(a+5,70),Punto(a,70),34);
            Triangulo(Punto(a-1,69),Punto(a+1,69),Punto(a,i%3==0?59:65),42);
        }
        for(int i=0;i<8;i++){
            float a=i*45;
            var punta=Punto(a,i%2==0?93:56);
            Triangulo(centro,Punto(a-22.5f,19),punta,43);
            Triangulo(centro,punta,Punto(a+22.5f,19),17);
        }
    }
}


// Cinta de esquina: se dibuja en un cuadrado y escala con su tamaño (diseño base 132).
// Los extremos tocan los bordes superior y derecho; no hay hitbox ni máscara sobre la tarjeta.
internal sealed class CintaObraCaravana : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r=rectTransform.rect;
        float e=r.width/132f;
        void Vert(float x,float y,Color32 c)
            =>vh.AddVert(new Vector3(r.xMin+x*e,r.yMax-y*e,0),c,Vector2.zero);
        void Tira(float a,float b,Color32 c)
        {
            int i=vh.currentVertCount;
            Vert(a,0,c);Vert(b,0,c);Vert(132,132-b,c);Vert(132,132-a,c);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        Tira(40,68,color);
        var borde=new Color32(198,146,84,255);
        Tira(40,41.2f,borde);
        Tira(66.8f,68,borde);
    }
}
