using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

// Presentación de la victoria. El menú original sigue siendo dueño de las recompensas,
// las referencias serializadas, la compra de mejoras y la salida de la campaña.
public sealed partial class SerriaInterfaz : MonoBehaviour
{
    MenuCiudadPuerto menu;
    SerriaPuerto puerto;
    CanvasGroup anterior;
    RectTransform fondo, lienzo, llegada, ciudad, opciones, indicadores, ficha, resumen;
    TMP_FontAsset fuente;
    readonly TMP_Text[] cifras=new TMP_Text[5];
    readonly int[] grados=new int[7];
    TMP_Text titulo, detalle, progreso, costo, leyenda;
    readonly TMP_Text[] etiquetas=new TMP_Text[7];
    TMP_Text[] niveles, puntos;

    AudioClip construccion;
    Button invertir;
    float reloj, alphaAnterior;
    bool interactivo, bloqueaba;
    int elegido=-1, candidato=-1, idioma;
    bool fijada;
    float desde;
    Canvas interfaz;
    RectTransform avance,cabecera,franja,volver;
    float margen;
    bool termino;
    static readonly Color oro=new Color32(207,185,145,255);
    static readonly Color papel=new Color32(235,226,209,255);
    static readonly Color bronce=new Color32(121,103,77,255);
    static readonly Color tinta=new Color32(18,19,18,248);

    public void Abrir(MenuCiudadPuerto original)
    {
        if(fondo) return;
        menu=original;
        fuente=menu.txtresumenPartida.font;
        idioma=TRADU.i.nIdioma;
        try
        {
            reloj=pulso=0; termino=fijada=false; elegido=candidato=concepto=-1;
            puerto=new GameObject("Puerto de Serria").AddComponent<SerriaPuerto>();
            puerto.Crear(CampaignManager.Instance.scMapaManager);
            niveles=new TMP_Text[]{menu.txtTierBarcos,menu.txtTierPalacio,menu.txtTierCuartel,
                menu.txtTierTemplo,menu.txtTierGranja,menu.txtTierBarricada,menu.txtTierAlmenara};
            puntos=new TMP_Text[]{menu.txtAlmacenMejoraBarcos,menu.txtAlmacenMejoraPalacio,
                menu.txtAlmacenMejoraCuartel,menu.txtAlmacenMejoraTemplo,menu.txtAlmacenMejoraGranja,
                menu.txtAlmacenMejoraBarricada,menu.txtAlmacenMejoraAlmenara};


            var hud=GetComponentInParent<Canvas>().rootCanvas;
            fondo=new GameObject("Serria",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),
                typeof(GraphicRaycaster)).GetComponent<RectTransform>();
            fondo.gameObject.layer=hud.gameObject.layer;
            var canvas=fondo.GetComponent<Canvas>();
            interfaz=canvas;
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=Mathf.Clamp(hud.sortingOrder+1,1,31000);
            var escala=fondo.GetComponent<CanvasScaler>();
            escala.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            EscalaInterfazCanvas.Registrar(escala, new Vector2(1920,1080));
            escala.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            fondo.gameObject.AddComponent<Image>().color=Color.clear;
            lienzo=Rect(fondo,"Mapa",0,0,1600,900);
            lienzo.anchorMin=lienzo.anchorMax=Vector2.one*.5f;
            lienzo.anchoredPosition=Vector2.zero;
            cardo=TipografiaInterfaz.Relato;
            PrepararAudio();
            construccion=Resources.Load<AudioClip>("Serria/Construccion");
            CrearControles();
            Ajustar();
            anterior=hud.GetComponent<CanvasGroup>();
            if(!anterior) anterior=hud.gameObject.AddComponent<CanvasGroup>();
            alphaAnterior=anterior.alpha;interactivo=anterior.interactable;bloqueaba=anterior.blocksRaycasts;
            anterior.alpha=0;
            anterior.interactable=anterior.blocksRaycasts=false;
        }
        catch(System.Exception e)
        {
            Debug.LogException(e,this);
            Cerrar();
        }
    }

    void Ajustar()
    {
        float escala=Mathf.Min(1.2f,Mathf.Min(fondo.rect.width/1600,fondo.rect.height/900));
        lienzo.localScale=Vector3.one*Mathf.Max(.01f,escala);
        margen=Mathf.Max(0,(fondo.rect.height/lienzo.localScale.x-900)*.5f);
        cabecera.anchoredPosition=new Vector2(800,-32.5f+margen);
        franja.anchoredPosition=new Vector2(800,-842-margen);
        opciones.anchoredPosition=llegada.anchoredPosition=new Vector2(800,-450-margen);
        volver.anchoredPosition=new Vector2(1427,-843-margen);
        ficha.anchoredPosition=new Vector2(800,-687-margen);
    }

    void Update()
    {
        if(!fondo) return;
        Ajustar();
        reloj+=Time.unscaledDeltaTime;
        if(!termino && reloj>=puerto.Duracion) Finalizar();
        puerto.Pintar(reloj);
        AnimarInterfaz(Time.unscaledDeltaTime);
        if(indicadores.gameObject.activeSelf) SituarIndicadores();
        if(termino)
            Explorar(EntradaPuntero.Posicion,EntradaPuntero.GetMouseButtonDown(0));
    }

    void SituarIndicadores()
    {
        var escala=fondo.rect.size/lienzo.localScale.x;
        for(int i=0;i<7;i++){
            var p=puerto.Indicador(i);
            float x=800+(p.x-.5f)*escala.x;
            float y=450+(.5f-p.y)*escala.y-34;
            if(i==0)x-=48;
            if(i==1)y-=44;
            // Dejar sitio al mirador del palacio y a las coronas con niveles mixtos.
            if(i==2){x-=63;y-=10;}
            if(i==3){x+=77;y-=24;}
            if(i==4)y-=14;
            if(i==5)y+=93;
            if(i==6){x-=119;y+=23;}
            var rect=(RectTransform)etiquetas[i].transform.parent;
            rect.anchoredPosition=new Vector2(Mathf.Clamp(x,91,1509),-Mathf.Clamp(y,92,747));
        }
    }

    void OnDisable() => Cerrar();

    void Cerrar()
    {
        controles.Clear();
        if(bordeLibro)Destroy(bordeLibro);
        if(cancion){cancion.Stop();cancion.volume=volumenTema;}
        if(ambiente){ambiente.Stop();ambiente.volume=volumenPuerto;}
        if(fondo){fondo.gameObject.SetActive(false); Destroy(fondo.gameObject); fondo=null;}
        if(puerto){puerto.Restaurar();Destroy(puerto.gameObject);puerto=null;}
        if(anterior){
            anterior.alpha=alphaAnterior;
            anterior.interactable=interactivo;anterior.blocksRaycasts=bloqueaba;
            anterior=null;
        }
    }

    string L(string es,string en,string pt,string zh)
    {
        if(idioma==TRADU.IdiomaIngles)return en;
        if(idioma==TRADU.IdiomaPortugues)return pt;
        if(idioma==TRADU.IdiomaChinoSimplificado)return zh;
        return es;
    }

    static RectTransform Rect(Transform padre,string nombre,float x,float y,float w,float h)
    {
        var t=new GameObject(nombre,typeof(RectTransform)).GetComponent<RectTransform>();
        t.gameObject.layer=padre.gameObject.layer;
        t.SetParent(padre,false);
        t.anchorMin=t.anchorMax=Vector2.up;
        t.sizeDelta=new Vector2(w,h);
        t.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
        return t;
    }

    static Image ColorPlano(RectTransform padre,string nombre,float x,float y,float w,float h,Color color)
    {
        var fondo=Rect(padre,nombre,x,y,w,h).gameObject.AddComponent<Image>();
        fondo.raycastTarget=false;
        fondo.color=color;
        return fondo;
    }

    static void Linea(RectTransform p,float x,float y,float ancho)
    {
        ColorPlano(p,"Filete",x,y,ancho,1.5f,bronce);
        ColorPlano(p,"Engaste",x+ancho/2-3,y-2,6,6,oro).transform.localRotation=Quaternion.Euler(0,0,45);
    }

    TMP_Text Texto(RectTransform p,string valor,float x,float y,float w,float h,int tam,Color color,
                   TextAlignmentOptions alinear=TextAlignmentOptions.Center)
    {
        var t=Rect(p,"Texto",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=p.TryGetComponent<Button>(out _) ? TipografiaInterfaz.Rotulo :
            tam>=27 ? TipografiaInterfaz.Nombre : TipografiaInterfaz.Detalle ?? fuente;
        t.alignment=alinear;
        t.color=color; t.raycastTarget=false;
        t.fontSize=t.fontSizeMax=tam;
        t.fontSizeMin=Mathf.Max(12,tam*.6f); t.enableAutoSizing=true;
        t.text=valor;
        return t;
    }

    Button Boton(RectTransform padre,string id,string nombre,float x,float y,float w,float h,UnityAction accion)
    {
        var placa=Rect(padre,id,x,y,w,h);
        var interior=placa.gameObject.AddComponent<RawImage>();
        interior.texture=LibroDocumento.PapelDe(h>46?"SerriaMayor":"Serria", null);
        var b=placa.gameObject.AddComponent<Button>();
        b.targetGraphic=interior;
        var paleta=b.colors;
        paleta.colorMultiplier=1.65f;
        paleta.normalColor=Color.white*.606f;
        paleta.fadeDuration=.11f;
        paleta.highlightedColor=new Color(1,.89f,.61f,1);
        paleta.selectedColor=new Color(.86f,.77f,.68f,1);
        paleta.pressedColor=new Color(.51f,.45f,.33f,1);
        paleta.disabledColor=new Color32(94,89,86,146);
        b.colors=paleta;
        var texto=Texto(placa,nombre,9,-1,w-18,h,h>46?21:17,papel);
        AnimarBoton(b,placa,texto,w,h);
        b.onClick.AddListener(accion);
        return b;
    }

    void CrearControles()
    {
        llegada=Rect(lienzo,"EntradaSerria",0,0,1600,900);
        ciudad=Rect(lienzo,"CiudadSerria",0,0,1600,900);
        grupoCiudad=ciudad.gameObject.AddComponent<CanvasGroup>();
        ciudad.gameObject.SetActive(false);
        franja=ColorPlano(lienzo,"Puerto",0,787,1600,110,new Color32(15,16,15,233)).rectTransform;
        franja.SetSiblingIndex(0);
        Linea(franja,-1600,0,4800);
        Texto(franja,L("Puerto de Serria","Port of Serria","Porto de Serria","塞里亚港"),38,6,545,59,37,oro,TextAlignmentOptions.Left);
        leyenda=Texto(franja,L("La caravana se acerca a las murallas","The caravan approaches the gates",
            "A caravana se aproxima das muralhas","商队正接近城门"),40,59,712,36,23,papel,TextAlignmentOptions.Left);
        if(cardo)leyenda.font=cardo;
        Boton(llegada,"OmitirSerria",L("Omitir","Skip","Pular","跳过"),1372,818,185,50,Finalizar);
        cabecera=ColorPlano(ciudad,"Cifras",0,3,1600,59,new Color32(16,17,16,244)).rectTransform;
        for(int lado=0;lado<2;lado++){
            float x=lado==0?-1600:1600;
            ColorPlano(franja,"Extensión",x,0,1600,110,franja.GetComponent<Image>().color);
            ColorPlano(cabecera,"Extensión",x,0,1600,59,cabecera.GetComponent<Image>().color);
        }
        ColorPlano(franja,"Orla",-1600,110,4800,3,bronce);
        ColorPlano(cabecera,"Orla",-1600,-3,4800,3,bronce);
        Linea(cabecera,-1600,57,4800);
        var iconos=new[]{"Workvalue","civiles",null,"misionsalv_icono","corrupcion"};
        for(int i=0;i<5;i++)
        {
            float x=60+i*300;
            var icono=Rect(cabecera,"Emblema",x,6,45,45).gameObject.AddComponent<RawImage>();
            icono.raycastTarget=false;
            if(i==2){
                icono.texture=Resources.Load<Texture2D>("Serria/Adornos");
                icono.uvRect=new Rect(0,.667f,.333f,.333f);
            }
            else icono.texture=Resources.Load<Texture2D>("Imagenes/"+iconos[i]);
            cifras[i]=Texto(cabecera,"",x+52,1,232,54,19,papel,TextAlignmentOptions.Left);
            cifras[i].font=TipografiaInterfaz.Datos;
            if(i>0){
                ColorPlano(cabecera,"Separador",x-17,11,1,34,bronce);
                ColorPlano(cabecera,"Rombo",x-20,25,7,7,oro).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }
        CrearGlosa();
        opciones=Rect(ciudad,"CiudadSerria",0,0,1600,900);
        Boton(opciones,"ResumenSerria",L("Informe del viaje","Journey report","Relatório da viagem","旅途报告"),780,818,262,50,VerResumen);
        Boton(opciones,"MejorasSerria",L("Mejoras","Upgrades","Melhorias","升级"),1060,818,219,50,VerMejoras);
        Boton(opciones,"SalirSerria",L("Menú principal","Main menu","Menu principal","主菜单"),1297,818,260,50,menu.VolverAlMenuPrincipal);
        indicadores=Rect(lienzo,"MejorasPuerto",0,0,1600,900);
        indicadores.gameObject.SetActive(false);
        for(int i=0;i<7;i++)
        {
            int j=i;

            var boton=Boton(indicadores,"Distrito"+i,"",0,0,170,40,()=>{Seleccionar(j);fijada=true;});
            etiquetas[i]=boton.GetComponentInChildren<TMP_Text>();
            ColorPlano((RectTransform)boton.transform ,"Punta",81,i==5?-4:36,8,8,bronce).transform.localRotation=Quaternion.Euler(0,0,45);
        }
        volver=(RectTransform)Boton(indicadores,"CerrarMejorasSerria",Volver(),1297,818,260,50,VolverCiudad).transform;
        CrearFicha();
        CrearResumen();
        Actualizar();
    }

    string Volver()=>L("Volver a Serria","Return to Serria","Voltar a Serria","返回塞里亚");

    void Finalizar()
    {
        if(termino)return;
        reloj=Mathf.Max(reloj,puerto.Duracion);

        termino=true;
        inicioCiudad=Time.unscaledTime;
        grupoCiudad.alpha=Application.isPlaying?0:1;
        puerto.Resaltar(-1);
        llegada.gameObject.SetActive(false);
        ciudad.gameObject.SetActive(true);
        leyenda.text=L("Viaje completado","Journey complete","Viagem concluída","旅途结束")
            +"     ·     <color=#DFC1A0>"+CampaignManager.Instance.logDeCampania.GetDiaActual()
            +L(" días"," days"," dias"," 天")+"</color>     ·     <color=#BBD8AD>"+(int)CampaignManager.Instance.GetCivilesActual()
            +L(" supervivientes"," survivors"," sobreviventes"," 名幸存者")+"</color>";
    }

    string Nombre(int i)
    {
        switch(i){
            case 0:return L("Barcos","Ships","Navios","船只");
            case 1:return L("Palacio","Palace","Palácio","宫殿");
            case 2:return L("Cuartel","Barracks","Quartel","兵营");
            case 3:return L("Templo","Temple","Templo","神殿");
            case 4:return L("Granjas","Farms","Fazendas","农场");
            case 5:return L("Barricadas","Barricades","Barricadas","路障");
            default:return L("Almenaras","Beacons","Fogueiras","烽火台");
        }
    }

    void Actualizar()
    {
        string Dato(int i,string campo,TMP_Text valor)=>campo+"   <color=#"+claves[i]+"><size=130%>"+valor.text+"</size></color>";
        cifras[0].text=Dato(0,L("Trabajo","Labor","Trabalho","劳力"),menu.txtValorTrabajoDisponible);
        cifras[1].text=Dato(1,L("Civiles","Civilians","Civis","平民"),menu.txtValorCiviles);
        cifras[2].text=Dato(2,L("Transporte","Transport","Transporte","运力"),menu.txtValorTransporte);
        cifras[3].text=Dato(3,L("Salvamentos","Rescue missions","Resgates","救援任务"),menu.txtMisionesCantidad);
        cifras[4].text=Dato(4,L("Corrupción","Corruption","Corrupção","腐化"),menu.txtValorCorrupcion);
        var meta=MetaprogresionManager.Instance;
        grados[0]=meta.SerriaTierBarcos;grados[1]=meta.SerriaTierPalacio;
        grados[2]=meta.SerriaTierCuartel;grados[3]=meta.SerriaTierTemplo;
        grados[4]=meta.SerriaTierGranjas;grados[5]=meta.SerriaTierBarricadas;
        grados[6]=meta.SerriaTierAlmenaras;
        for(int i=0;i<7;i++)
        {
            puerto.MostrarNivel(i,grados[i]);
            etiquetas[i].text=Nombre(i)+"   <color=#D8BC8F>"+niveles[i].text+"</color>";
        }
    }

    void VerMejoras()
    {
        CerrarFicha();
        cabecera.gameObject.SetActive(true);
        franja.gameObject.SetActive(true);
        resumen.gameObject.SetActive(false);
        opciones.gameObject.SetActive(false);
        indicadores.gameObject.SetActive(true);
        SituarIndicadores();
        menu.ActualizarValores();
        Actualizar();
    }

    void VolverCiudad()
    {
        cabecera.gameObject.SetActive(true);
        franja.gameObject.SetActive(true);
        resumen.gameObject.SetActive(false);
        indicadores.gameObject.SetActive(false);
        CerrarFicha();
        opciones.gameObject.SetActive(true);
        ciudad.gameObject.SetActive(true);
    }

    void CrearFicha()
    {
        var placa=ColorPlano(lienzo,"PanelSerria",204,595,1192,184,bronce);
        ficha=placa.rectTransform;
        placa.raycastTarget=true;
        grupoFicha=ficha.gameObject.AddComponent<CanvasGroup>();
        ColorPlano(ficha,"Interior",2,2,1188,180,tinta);
        ColorPlano(ficha,"Friso",6,6,1180,45,new Color32(77,62,39,61));
        titulo=Texto(ficha,"",30,7,541,41,27,oro,TextAlignmentOptions.Left);
        progreso=Texto(ficha,"",575,9,581,39,21,papel,TextAlignmentOptions.Right);
        detalle=Texto(ficha,"",30,56,761,84,23,papel,TextAlignmentOptions.Left);
        detalle.font=TipografiaInterfaz.Detalle;
        ColorPlano(ficha,"Trabajo pendiente",30,150,753,7,new Color32(65,60,48,255));
        avance=ColorPlano(ficha,"Trabajo aportado",30,150,753,7,dorado).rectTransform;
        avance.pivot=new Vector2(0,.5f);
        avance.anchoredPosition=new Vector2(30,-153.5f);
        ColorPlano(ficha,"Separador",814,63,1,104,bronce);
        invertir=Boton(ficha,"InvertirSerria","",842,59,320,59,Invertir);
        costo=invertir.GetComponentInChildren<TMP_Text>();
        Boton(ficha,"CerrarFichaSerria",L("Cerrar","Close","Fechar","关闭"),899,124,206,42,CerrarFicha);
        ficha.gameObject.SetActive(false);
    }

    void CerrarFicha()
    {
        elegido=candidato=-1;fijada=false;
        ficha.gameObject.SetActive(false);
        puerto.Resaltar(-1);
    }

    // La ficha queda abierta al recorrer el espacio entre el objeto y el botón.
    // Un clic en la ciudad fija la selección. Sólo Invertir consume trabajo.
    void Explorar(Vector2 raton,bool pulsado)
    {
        if(resumen.gameObject.activeSelf)return;
        Camera cam=interfaz.renderMode==RenderMode.ScreenSpaceOverlay?null:interfaz.worldCamera;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo,raton,cam,out Vector2 local))return;
        ConsultarCifra(local);
        if(local.y>385+margen||local.y<-337-margen||
            (elegido>=0&&RectTransformUtility.RectangleContainsScreenPoint(ficha,raton,cam)))return;
        if(fijada&&!pulsado)return;
        int id=-1;
        if(indicadores.gameObject.activeSelf)
            for(int i=6;i>=0;i--)
                if(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)etiquetas[i].transform.parent,raton,cam)){
                    id=i;break;
                }
        if(id<0)id=puerto.DistritoEn(raton);
        if(pulsado){
            if(id<0)CerrarFicha();
            else {Seleccionar(id);fijada=true;}
            return;
        }
        if(candidato!=id){candidato=id;desde=reloj;}
        if(id>=0&&id!=elegido&&(elegido<0||reloj-desde>.13f))Seleccionar(id);
    }

    string Descripcion(int i)
    {
        switch(i)
        {
            case 0: return L(
                "Cada barco nuevo permite que otros <b>120 civiles</b> crucen el mar cuando Serria zarpe.",
                "Each new ship can carry <b>120 more civilians</b> across the sea when Serria evacuates.",
                "Cada novo navio leva mais <b>120 civis</b> pelo mar na evacuação de Serria.",
                "塞里亚撤离时，每艘新船可多搭载 <b>120 名平民</b>渡海。");
            case 1: return L(
                "Cada nivel aporta <b>2 misiones de salvamento</b> y reduce un <b>10%</b> los precios de los puestos comerciales.",
                "Each level grants <b>2 rescue missions</b> and reduces trading post prices by <b>10%</b>.",
                "Cada nível concede <b>2 missões de resgate</b> e reduz em <b>10%</b> os preços nos postos comerciais.",
                "每级增加 <b>2 次救援任务</b>，并使贸易站价格降低 <b>10%</b>。");
            case 2: return L(
                "Cada nivel suma <b>10 puntos porcentuales</b> a la probabilidad de que dos milicianos acudan como refuerzo.",
                "Each level adds <b>10 percentage points</b> to the chance of two militia fighters joining as reinforcements.",
                "Cada nível aumenta em <b>10 pontos percentuais</b> a chance de dois milicianos chegarem como reforços.",
                "每级使两名民兵前来增援的概率增加 <b>10 个百分点</b>。");
            case 3: return L(
                "Por nivel, las plegarias retrasan el Aliento Negro <b>5 horas</b> y otorgan <b>100 de experiencia</b> a cada Purificadora.",
                "Each level delays the Black Breath by <b>5 hours</b> and grants each Purifier <b>100 experience</b>.",
                "Cada nível atrasa o Respiro Negro em <b>5 horas</b> e dá <b>100 de experiência</b> a cada Purificadora.",
                "每级延缓黑息 <b>5 小时</b>，并让每位净化者获得 <b>100 点经验</b>。");
            case 4: return L(
                "Cada nivel reduce en <b>5</b> el trabajo necesario para las demás mejoras y añade <b>15 suministros</b> a las misiones de salvamento.",
                "Each level reduces the labor cost of other upgrades by <b>5</b> and adds <b>15 supplies</b> to rescue missions.",
                "Cada nível reduz em <b>5</b> o trabalho das outras melhorias e soma <b>15 suprimentos</b> às missões de resgate.",
                "每级使其他升级所需劳力减少 <b>5</b>，救援任务的补给增加 <b>15</b>。");
            case 5: return L(
                "Cada nivel añade una empalizada junto a la puerta de Serria. La mejora es visual y no modifica el combate.",
                "Each level adds a palisade by the gates of Serria. This visual upgrade has no effect on combat.",
                "Cada nível ergue uma paliçada junto ao portão de Serria. A melhoria é visual e não altera o combate.",
                "每级在塞里亚城门旁增加一道栅栏。此升级仅改变外观，不影响战斗。");
            default: return L(
                "Por nivel, al entrar en una región ganás <b>5 de esperanza</b> y una acumulación de una mejora aleatoria. La probabilidad de exploración sube <b>3 puntos porcentuales</b>.",
                "Each level grants <b>5 hope</b> and one stack of a random caravan bonus on entering a region. Exploration chance rises by <b>3 percentage points</b>.",
                "Cada nível concede <b>5 de esperança</b> e um acúmulo de um bônus aleatório ao entrar na região. A chance de exploração sobe <b>3 pontos percentuais</b>.",
                "进入地区时，每级增加 <b>5 点希望</b>及一层随机商队增益，探索概率增加 <b>3 个百分点</b>。");
        }
    }

    void Seleccionar(int i)
    {
        bool cambio=elegido!=i;
        if(cambio){
            if(!indicadores.gameObject.activeSelf)Sonar(entrada,.31f);
            if(elegido<0){
                inicioFicha=Time.unscaledTime;
                grupoFicha.alpha=Application.isPlaying?0:1;
            }
        }
        elegido=i;
        puerto.Resaltar(i);
        ficha.gameObject.SetActive(true);
        titulo.text=Nombre(i)+"    <color=#E5C593><size=75%>"+L("Nivel ","Level ","Nível ","等级 ")+niveles[i].text+"</size></color>";
        string clave=i==0?claves[2]:i==4?claves[0]:claves[1];
        detalle.text=Descripcion(i).Replace("<b>","<color=#"+clave+"><b>").Replace("</b>","</b></color>");
        bool maximo=puntos[i].text=="---";
        progreso.text="<color=#"+clave+">"+Cambio(i,grados[i],maximo)+"</color>";
        if(!maximo)progreso.text+="      ·      "+L("Trabajo","Labor","Trabalho","劳力")+"  <color=#F0C179>"+puntos[i].text+"</color>";
        float fraccion=maximo?1:0;
        var partes=puntos[i].text.Split('/');
        if(partes.Length==2&&int.TryParse(partes[0],out int valor)&&int.TryParse(partes[1],out int total)&&total>0)
            fraccion=Mathf.Clamp01((float)valor/total);
        objetivo=fraccion;
        if(cambio||!Application.isPlaying)visible=objetivo;
        DibujarProgreso();
        invertir.interactable=!maximo && MetaprogresionManager.Instance.ValordeTrabajoDisponible>=5;
        costo.text=maximo ? L("Completado","Completed","Concluído","已完成") : invertir.interactable ?
            L("Invertir 5 de trabajo","Invest 5 labor","Investir 5 de trabalho","投入 5 劳力") :
            L("Se necesitan 5 de trabajo","Requires 5 labor","Requer 5 de trabalho","需要 5 劳力");
    }

    void Invertir()
    {
        if(!invertir.interactable || !ficha.gameObject.activeInHierarchy)return;
        pulso=1;
        int previo=grados[elegido];
        menu.ClickBotonMejora(elegido+1);
        Actualizar();
        Seleccionar(elegido);
        if(grados[elegido]>previo){
            puerto.ConstruirMejora(elegido,reloj);
            Sonar(construccion,.83f);
        }
    }
}
