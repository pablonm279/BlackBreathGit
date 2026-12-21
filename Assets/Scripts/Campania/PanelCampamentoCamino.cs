using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static VistaCampaniaUI;

public sealed partial class PanelCampamentoCamino : MonoBehaviour
{
    const float Ancho = 1280, Alto = 704;
    static readonly Color Aviso = new Color32(255, 158, 125, 255);
    static readonly Color Crema = new Color32(255, 240, 211, 255);
    static readonly Color Dorado = new Color32(234, 190, 126, 255);
    static readonly Color Filete = new Color32(211, 169, 106, 100);
    static readonly Color Suave = new Color32(226, 209, 183, 255);

    RectTransform marco, lienzo, anclaSequito, enlaceProtector, confirmar, mejora;
    TextMeshProUGUI titulo, relato, encuentro, grupo, cargo, nombreSequito, nombreProtector, claseProtector;
    TextMeshProUGUI plaza, ocupacion, ampliar, precio, pregunta, detalle, balance, cancelar, aceptar;
    Image retrato;
    RawImage luz;
    CanvasGroup entrada;
    HoverVistaCampania hoverSequito, hoverProtector;
    MenuSequitos menu;
    Personaje protector;
    string textoSalida;
    int idSequito, idioma, pendiente = -1, cotizacion;
    Button si;
    readonly UnityAction[] acciones = new UnityAction[4];
    readonly BotonEventoCampania[] botones = new BotonEventoCampania[4];
    readonly TextMeshProUGUI[] titulos = new TextMeshProUGUI[4], consecuencias = new TextMeshProUGUI[3], costos = new TextMeshProUGUI[3];
    readonly Image[] fondos = new Image[4];
    readonly RectTransform[] signos = new RectTransform[4];
    readonly bool[] foco = new bool[4];
    float inicio;
    static CampaignManager CM => CampaignManager.Instance;
    static CampamentoEnCamino Evento => CM.campamentoEnCamino;

    public static PanelCampamentoCamino Mostrar(GameObject anfitrion, int idSequito, Personaje protector,
        bool hayPlaza, bool alcanzaOro, UnityAction sobornar, UnityAction advertir, UnityAction forzar, UnityAction irse)
    {
        if (anfitrion == null)
            return null;

        Transform vista = anfitrion.transform.Find("Panel Campamento en el Camino");
        var panel = vista != null ? vista.GetComponent<PanelCampamentoCamino>() : Crear(anfitrion);
        if (panel == null)
            return null;

        panel.ConfigurarEncuentro(idSequito, protector, hayPlaza, alcanzaOro, sobornar, advertir, forzar, irse);
        anfitrion.SetActive(true);
        panel.gameObject.SetActive(true);
        return panel;
    }

    static PanelCampamentoCamino Crear(GameObject anfitrion)
    {
        Canvas canvas = anfitrion.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return null;

        RectTransform rect = Rect(anfitrion.transform, "Panel Campamento en el Camino");
        var panel = rect.gameObject.AddComponent<PanelCampamentoCamino>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        foreach (Transform hijo in anfitrion.transform)
            if (hijo != rect)
                hijo.gameObject.SetActive(false);
        if (anfitrion.TryGetComponent<Graphic>(out var fondoAnterior))
            fondoAnterior.enabled = false;

        panel.vistaDecisiones = Rect(rect, "Vista de decisiones");
        Ubicar(panel.vistaDecisiones, 0, 0, Ancho, Alto);
        panel.Construir();
        panel.AjustarMarco();
        return panel;
    }

    static RectTransform Caja(Transform padre, string nombre, float x, float y, float w, float h)
    {
        var r = Rect(padre, nombre);
        Ubicar(r, x, y, w, h);
        return r;
    }

    static TextMeshProUGUI Letra(Transform p, string nombre, float x, float y, float w, float h,
        float tamaño, Color color, TMP_FontAsset fuente, TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        var t = Texto(p, nombre, tamaño, color, alineacion);
        TipografiaInterfaz.Asignar(t, fuente);
        Ubicar(t.rectTransform, x, y, w, h);
        AjustarTexto(t, tamaño * .64f, tamaño);
        t.textWrappingMode = h > tamaño * 2 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return t;
    }

    static Image Arte(RectTransform r, string recurso)
    {
        var im = Sólido(r, Color.white);
        im.sprite = LibroUI.Arte(recurso);
        im.enabled = im.sprite != null;
        return im;
    }

    static RawImage Ilustrar(RectTransform r, string ruta) => Textura(r, Resources.Load<Texture2D>(ruta));

    static void Diamante(Transform p, float x, float y, float lado)
    {
        var r = Caja(p, "Rombo", x, y, lado, lado);
        r.pivot = Vector2.one * .5f;
        r.localRotation = Quaternion.Euler(0, 0, 45);
        Sólido(r, Dorado);
    }

    void Construir()
    {
        var v = vistaDecisiones;
        entrada = v.gameObject.AddComponent<CanvasGroup>();
        Sólido(Caja(v, "Velo", -6000,-5000,13280,10704), new Color32(4,3,6,145), true);
        Sólido(Caja(v,"Fondo",5,5,1270,694),new Color32(31,27,23,255),true);
        Ilustrar(Caja(v,"Lumbre",5,260,1270,439),"Ascua/Luz").color = new Color32(255,211,162,10);
        var fuego = Ilustrar(Caja(v,"Hoguera",5,5,1270,264),"Descanso/Campamento");
        fuego.uvRect = new UnityEngine.Rect(0,.15f,1,.644f);
        Sólido(Caja(v,"Sombra",5,5,1270,264),new Color32(6,5,12,137));
        luz = Ilustrar(Caja(v,"Resplandor",457,173,394,96),"Ascua/Luz");
        encuentro = Letra(v,"Encuentro",90,29,1100,26,16,Dorado,TipografiaInterfaz.Datos);
        encuentro.characterSpacing = 18;
        titulo = Letra(v,"Título",70,53,1140,58,43,Crema,TipografiaInterfaz.Nombre);
        Ilustrar(Caja(v,"Separador",470,111,340,18),"Ascua/Separador").color = Crema;
        relato = Letra(v,"Relato",104,131,1072,69,22,Crema,TipografiaInterfaz.Relato);
        Sólido(Caja(v,"Filete",15,269,1250,1),Filete);
        Diamante(v,644,269,9);
        CrearContactos();
        Sólido(Caja(v,"División",65,405,1150,1),Filete);
        for (int i = 0; i < 4; ++i) CrearOpcion(i);
        Arte(Caja(v,"Orla de fresno",-20,-18,1322,746),"OrlaHoguera");
        CrearConfirmacion();
    }

    void CrearContactos()
    {
        var v = vistaDecisiones;
        var izq = Caja(v,"Consultar séquito",65,278,338,115);
        Sólido(izq, Color.clear,true);
        Arte(Caja(izq,"Campamento",19,31,57,55),"TiendaFuego").color = Dorado;
        grupo = Letra(izq,"Séquito",99,23,229,25,15,Dorado,TipografiaInterfaz.Datos,TextAlignmentOptions.Left);
        nombreSequito = Letra(izq,"Nombre del séquito",99,47,235,44,30,Crema,TipografiaInterfaz.Nombre,TextAlignmentOptions.Left);
        anclaSequito = Caja(v,"Ancla lateral del séquito",Ancho,280,0,100);
        hoverSequito = izq.gameObject.AddComponent<HoverVistaCampania>();
        hoverSequito.Configurar(vista => VistaSequitoCampania.Mostrar(vista, anclaSequito, menu, idSequito),
            activo => Resaltar(nombreSequito, activo));

        enlaceProtector = Caja(v,"Consultar protector",432,280,365,112);
        Sólido(enlaceProtector, Color.clear,true);
        Arte(Caja(enlaceProtector,"Medallón",10,10,92,92),"AscuaOrla");
        var recorte = Arte(Caja(enlaceProtector,"Recorte",14,14,84,84),"AscuaOrla");
        recorte.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        retrato = Sólido(Caja(recorte.transform,"Retrato",-10,-2,104,104),Color.white);
        FichaPersonajeCampania.AplicarFiltro(retrato);
        retrato.preserveAspect = true;

        cargo = Letra(enlaceProtector,"Protector",119,9,246,24,15,Dorado,TipografiaInterfaz.Datos,TextAlignmentOptions.Left);
        cargo.characterSpacing = grupo.characterSpacing = 18;
        nombreProtector = Letra(enlaceProtector,"Nombre del protector",119,32,244,42,30,Crema,TipografiaInterfaz.Nombre,TextAlignmentOptions.Left);
        claseProtector = Letra(enlaceProtector,"Clase y nivel",119,74,244,28,19,Suave,TipografiaInterfaz.Relato,TextAlignmentOptions.Left);
        hoverProtector = enlaceProtector.gameObject.AddComponent<HoverVistaCampania>();
        hoverProtector.Configurar(vista => FichaPersonajeCampania.Mostrar(vista,enlaceProtector,protector),
            activo => Resaltar(nombreProtector, activo));

        plaza = Letra(v,"Disponibilidad",810,290,386,37,22,Aviso,TipografiaInterfaz.Nombre,TextAlignmentOptions.Right);
        ocupacion = Letra(v,"Ocupación",807,334,389,39,19,Suave,TipografiaInterfaz.Relato,TextAlignmentOptions.Right);
        mejora = Caja(v,"Mejorar tiendas",863,334,333,47);
        CrearBoton(mejora, () => Preguntar(4));
        ampliar = Letra(mejora,"Mejora",9,3,155,41,19,Crema,TipografiaInterfaz.Nombre);
        Ilustrar(Caja(mejora,"Materiales",167,11,25,25),"Imagenes/RecursosSprites/materiales");
        precio = Letra(mejora,"Precio",195,3,131,41,19,Dorado,TipografiaInterfaz.Nombre);
    }

    static void Resaltar(TextMeshProUGUI texto, bool activo)
    {
        texto.color = activo ? Dorado : Crema;
        if (activo) LibroUI.Sonar("Roce");
    }

    void CrearOpcion(int i)
    {
        bool salir = i == 3;
        var r = salir ? Caja(vistaDecisiones,"Salida",440,631,400,51)
                      : Caja(vistaDecisiones,"Decisión "+i,61+386*i,414,386,211);
        fondos[i] = Sólido(r,Color.clear,true);
        fondos[i].sprite = Resources.Load<Sprite>("Ascua/Luz");
        signos[i] = salir ? Caja(r,"Flecha",71,18,47,14) : Caja(r,"Emblema",168,13,50,50);
        if (salir) Ilustrar(signos[i],"Ascua/Navegacion").color = Crema;
        else if (i == 1) Arte(signos[i],"SelloTiempo").color = Dorado;
        else Ilustrar(signos[i],"Imagenes/RecursosSprites/"+(i==0?"oro":"esperanza"));

        titulos[i] = salir ? Letra(r,"Acción",122,3,219,45,20,Suave,TipografiaInterfaz.Rotulo)
                          : Letra(r,"Acción",10,70,366,39,25,Crema,TipografiaInterfaz.Rotulo);
        if (!salir)
        {
            consecuencias[i] = Letra(r,"Consecuencia",16,110,354,55,20,Suave,TipografiaInterfaz.Relato);
            costos[i] = Letra(r,"Costo",32,172,322,33,21,i==0?Dorado:i==1?new Color32(255,187,124,255):Aviso,TipografiaInterfaz.Datos);
            if (i != 0)
            {
                Sólido(Caja(r,"Divisor",0,22,1,169),Filete);
                Diamante(r,0,113,7);
            }
        }
        var b = botones[i] = r.gameObject.AddComponent<BotonEventoCampania>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = fondos[i];
        b.FocoSello = activo => {
            if (activo && !foco[i]) LibroUI.Sonar("Roce");
            foco[i] = activo;
        };
        b.onClick.AddListener(() => Preguntar(i));
    }
    void ConfigurarEncuentro(int id, Personaje candidato, bool hayPlaza, bool oro,
        UnityAction sobornar, UnityAction advertir, UnityAction forzar, UnityAction irse)
    {
        hoverSequito.Ocultar();
        hoverProtector.Ocultar();
        alturaActual = Alto;
        if (vistaResultado) vistaResultado.gameObject.SetActive(false);
        vistaDecisiones.gameObject.SetActive(true);
        AjustarMarco();
        protector = candidato;
        idSequito = id;
        menu = CM.scMenuSequito;
        acciones[0] = sobornar;
        acciones[1] = advertir;
        acciones[2] = forzar;
        acciones[3] = irse;
        retrato.sprite = candidato ? candidato.spRetrato : null;
        retrato.enabled = retrato.sprite != null;
        CerrarPregunta();
        Actualizar(hayPlaza, oro);
        inicio = Time.unscaledTime;
        entrada.alpha = 0;
        LibroUI.Sonar("papel");
    }

    static string Materiales(int cantidad) => cantidad + L(" materiales"," materials"," materiais"," 份材料");

    void Actualizar(bool libre, bool oro)
    {
        idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        bool refugiados = idSequito == 8;
        encuentro.text = L("ENCUENTRO EN EL CAMINO","ROADSIDE ENCOUNTER","ENCONTRO NA ESTRADA","路途奇遇");
        titulo.text = refugiados ? L("El campamento de los refugiados","The Refugee Camp","O acampamento dos refugiados","难民营")
            : L("Un campamento en el camino","A Roadside Camp","Um acampamento na estrada","路边营地");
        relato.text = (refugiados
            ? L("Aquí acampa un puñado de refugiados con apenas lo necesario para sobrevivir.",
                "A handful of refugees have made camp here with barely enough to survive.",
                "Um pequeno grupo de refugiados acampou aqui com o mínimo para sobreviver.","几名难民在此扎营，手头的物资仅够勉强维生。")
            : L("Un pequeño grupo de viajeros se refugia junto a la hoguera.",
                "A small band of travelers has gathered around the fire.",
                "Um pequeno grupo de viajantes se abriga junto à fogueira.","一小群旅人在篝火旁歇脚。"))
            + L("\nQuizá puedas convencerlos de que se unan a tu caravana.","\nPerhaps you can convince them to join your caravan.",
                "\nTalvez você consiga convencê-los a se juntar à sua caravana.","\n或许你能说服他们加入车队。");
        grupo.text = L("SÉQUITO","RETINUE","SÉQUITO","随行团");
        cargo.text = L("PROTECTOR","PROTECTOR","PROTETOR","守卫");
        nombreSequito.text = refugiados ? L("Refugiados","Refugees","Refugiados","难民") : VistaSequitoCampania.Nombre(menu,idSequito);
        string n = nombreProtector.text = protector ? protector.sNombre : "—";
        claseProtector.text = FichaPersonajeCampania.ClaseYNivel(protector);
        plaza.color = libre ? LibroUI.Verde : Aviso;
        plaza.text = libre ? L("Hay una plaza para ","Room for ","Há uma vaga para ","有空位可招募 ") + n
            : L("Sin plaza para el protector","No room for the protector","Sem vaga para o protetor","守卫没有空位");
        bool pendiente = CM.ObraEnCurso(MenuCaravana.ObraTiendas); // una orden sin empezar no bloquea: se cancela y se mejora ya
        bool mejorar = !libre && !pendiente && CM.mejoraCaravanaTiendas < MenuCaravana.MaxTierMejoraCaravana;
        mejora.gameObject.SetActive(mejorar);
        ocupacion.gameObject.SetActive(!mejorar);
        ocupacion.text = (libre ? L("Tiendas ocupadas","Tents occupied","Barracas ocupadas","已用帐篷")
            : pendiente ? L("Tiendas en obra","Tents ordered","Barracas encomendadas","帐篷已委托")
            : L("Tiendas al máximo","Tents fully upgraded","Barracas no máximo","帐篷已满级"))
            + $" · {CM.CuantosPersonajesActivos()} / {CM.ObtenerCapacidadMaximaPersonajes()}   ·   " + Materiales(CM.GetMaterialesActuales());
        ampliar.text = L("Mejorar tiendas","Upgrade tents","Melhorar barracas","升级帐篷");
        precio.text = Materiales(MenuCaravana.PrecioTiendas(CM));

        titulos[0].text = L("Sobornar","Bribe","Subornar","贿赂");
        titulos[1].text = L("Advertir del peligro","Warn of danger","Alertar sobre o perigo","警告危险");
        titulos[2].text = L("Forzar la unión","Force them to join","Recrutar à força","强迫加入");
        titulos[3].text = L("Seguir de largo","Move on","Seguir viagem","继续赶路");
        string g = refugiados ? "los refugiados" : "el séquito";
        consecuencias[0].text = libre
            ? L($"Pagás para que {g}\ny {n} se sumen a la caravana.",$"Pay for the retinue and {n}\nto join your caravan.",
                $"Pague para que o séquito e {n}\nse juntem à caravana.",$"付钱让随行团和{n}加入车队。")
            : L($"Pagás para que se una el séquito.\n{n} se queda en el campamento.",$"Pay the retinue to join.\n{n} stays at the camp.",
                $"Pague para recrutar o séquito.\n{n} fica no acampamento.",$"付钱招募随行团。{n}会留在营地。");
        consecuencias[1].text = libre
            ? L($"Si ganás la defensa, se unen\n{g} y {n}.",$"Defend the camp to recruit\nthe retinue and {n}.",
                $"Defenda o acampamento para\nrecrutar o séquito e {n}.",$"保卫营地，胜利后随行团和{n}将加入车队。")
            : L($"Si ganás la defensa, se une el\nséquito sin {n}.",$"Win the battle to recruit\nthe retinue without {n}.",
                $"Se vencer a defesa, o séquito\nse junta sem {n}.",$"保卫营地，胜利后只有随行团会加入，{n}不会加入。");
        consecuencias[2].text = L("Sometés al protector y obligás\nal séquito a acompañarte.","Overpower the protector and\nforce the retinue to follow you.",
            "Domine o protetor e obrigue\no séquito a acompanhar você.","制服守卫，迫使随行团跟随你。");
        textoSalida = L("Seguís camino sin intervenir.","Move on without intervening.","Siga viagem sem intervir.","不加干预，继续赶路。");
        costos[0].text = CampamentoEnCamino.CostoSoborno + L(" de oro"," gold"," de ouro"," 金币")
            + (oro ? "" : " · <color=#FF6060>" + L("Oro insuficiente","Not enough gold","Ouro insuficiente","金币不足") + "</color>");
        costos[1].text = CampamentoEnCamino.HorasAdvertir + L(" h · Combate"," h · Battle"," h · Combate"," 小时 · 战斗");
        costos[2].text = "−" + CampamentoEnCamino.EsperanzaForzar + L(" de Esperanza"," Hope"," de Esperança"," 希望");
        for (int i = 0; i < 4; ++i)
        {
            botones[i].interactable = acciones[i] != null && (i != 0 || oro);
            titulos[i].fontStyle = FontStyles.SmallCaps;
            titulos[i].alpha = botones[i].interactable ? 1 : .48f;
            if (i < 3) consecuencias[i].alpha = titulos[i].alpha;
        }
    }

    static Button CrearBoton(RectTransform r, UnityAction accion)
    {
        Sólido(r,new Color32(181,138,84,255),true);
        var fondo = Sólido(Caja(r,"Interior",2,2,r.sizeDelta.x-4,r.sizeDelta.y-4),new Color32(98,63,42,255));
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = fondo;
        var colores = b.colors;
        colores.normalColor = new Color(.76f,.76f,.76f);
        colores.highlightedColor = colores.selectedColor = new Color(1.45f,1.35f,1.25f);
        b.colors = colores;
        b.onClick.AddListener(accion);
        return b;
    }

    void CrearConfirmacion()
    {
        confirmar = Caja(vistaDecisiones,"Confirmación",0,0,Ancho,Alto);
        Sólido(Caja(confirmar,"Velo",-6000,-5000,13280,10704),new Color32(5,4,7,182),true);
        var r = Caja(confirmar,"Consulta",348,185,584,334);
        Sólido(r,Dorado,true);
        Sólido(Caja(r,"Interior",2,2,580,330),new Color32(34,28,24,255));
        pregunta = Letra(r,"Título",22,23,540,52,34,Crema,TipografiaInterfaz.Nombre);
        Ilustrar(Caja(r,"Separador",127,78,330,14),"Ascua/Separador").color = Dorado;
        detalle = Letra(r,"Relato",35,97,514,99,22,Suave,TipografiaInterfaz.Relato);
        balance = Letra(r,"Costo",20,200,544,40,21,Dorado,TipografiaInterfaz.Datos);
        var volver = Caja(r,"Cancelar",38,257,242,52);
        CrearBoton(volver, () => { LibroUI.Sonar("Cierre"); CerrarPregunta(); });
        cancelar = Letra(volver,"Volver",8,0,226,52,22,Suave,TipografiaInterfaz.Nombre);
        var seguir = Caja(r,"Confirmar",304,257,242,52);
        si = CrearBoton(seguir,Confirmar);
        aceptar = Letra(seguir,"Aceptar",8,0,226,52,22,Crema,TipografiaInterfaz.Nombre);
        confirmar.gameObject.SetActive(false);
    }

    void Preguntar(int i)
    {
        if (pendiente >= 0 || Evento.Estado != EstadoCampamentoEnCamino.Eligiendo) return;
        if (i < 4 && !botones[i].interactable) return;
        pendiente = i;
        LibroUI.Sonar("Pulso");
        hoverSequito.Ocultar();
        hoverProtector.Ocultar();
        confirmar.gameObject.SetActive(true);
        cancelar.text = L("Cancelar","Cancel","Cancelar","取消");
        si.interactable = true;
        balance.color = Dorado;
        if (i == 4)
        {
            int plazas = CM.ObtenerCapacidadMaximaPersonajes();
            int materiales = CM.GetMaterialesActuales();
            cotizacion = MenuCaravana.PrecioTiendas(CM);
            int resto = materiales - cotizacion;
            pregunta.text = ampliar.text;
            detalle.text = L($"En este campamento la mejora es inmediata. ¿Gastar {precio.text} para sumar una plaza ahora?",
                $"This camp upgrades tents immediately. Spend {precio.text} to add a slot now?",
                $"Neste acampamento, a melhoria é imediata. Gastar {precio.text} para abrir uma vaga agora?",
                $"此营地可立即升级帐篷。花费{precio.text}马上增加一个空位？")
                + "\n" + L("Plazas","Capacity","Vagas","容量") + $"  {plazas} → {plazas+1}";
            balance.text = resto >= 0 ? $"{materiales} → " + Materiales(resto)
                : L("Faltan ","Missing ","Faltam ","还缺 ") + Materiales(-resto);
            if (resto < 0) balance.color = Aviso;
            si.interactable = resto >= 0;
            aceptar.text = ampliar.text;
        }
        else
        {
            pregunta.text = aceptar.text = titulos[i].text;
            detalle.text = i == 3 ? textoSalida : consecuencias[i].text;
            if (i == 1) detalle.text = L("El campamento será atacado. Deberás defenderlo en combate.\n",
                "The camp will be attacked. You must defend it in battle.\n",
                "O acampamento será atacado. Defenda-o em combate.\n","营地将受到袭击。你必须参战保卫营地。\n") + detalle.text;
            if (i == 2 && Evento.ForzarPuedeVaciarEsperanza)
                detalle.text += L("\nTe quedarás sin Esperanza.","\nYou will run out of Hope.","\nVocê ficará sem Esperança.","\n希望将耗尽。");
            balance.text = i < 3 ? costos[i].text : "";
            if (i < 3) balance.color = costos[i].color;
        }
        aceptar.alpha = si.interactable ? 1 : .45f;
    }

    void CerrarPregunta()
    {
        pendiente = -1;
        confirmar.gameObject.SetActive(false);
    }

    void Confirmar()
    {
        int i = pendiente;
        if (i < 0 || !si.interactable) return;
        CerrarPregunta();
        if (Evento.Estado != EstadoCampamentoEnCamino.Eligiendo || Evento.Protector != protector) return;
        if (i == 4)
        {
            if (!Evento.HayPlazaParaProtector && MenuCaravana.MejorarTiendasAlInstante(CM,cotizacion))
                LibroUI.Sonar("Pulso",true);
            Actualizar(Evento.HayPlazaParaProtector,Evento.PuedeSobornar);
            return;
        }
        LibroUI.Sonar("Pulso",true);
        acciones[i]?.Invoke();
    }

    void Animar()
    {
        if (TRADU.i != null && idioma != TRADU.i.nIdioma)
        {
            CerrarPregunta();
            Actualizar(Evento.HayPlazaParaProtector,Evento.PuedeSobornar);
        }
        float t = Time.unscaledTime - inicio;
        entrada.alpha = Mathf.SmoothStep(0,1,t/.26f);
        luz.color = new Color(1,.48f,.15f,.068f+.024f*Mathf.Sin(t*4)+.018f*Mathf.Sin(t*11));
        for (int i = 0; i < 4; ++i)
        {
            var c = fondos[i].color;
            float a = Mathf.MoveTowards(c.a, foco[i] && pendiente < 0 ? .13f : 0, Time.unscaledDeltaTime);
            if (a == c.a) continue;
            fondos[i].color = new Color(1,.68f,.32f,a);
            signos[i].anchoredPosition = new Vector2(i == 3 ? 71 : 168, (i == 3 ? -18 : -13) + 28*a);
        }
    }

    void LateUpdate()
    {
        if (vistaDecisiones && vistaDecisiones.gameObject.activeInHierarchy) Animar();
        if (marco != null && lienzo != null)
        {
            if (cuadrosReubicar > 0 && vistaResultado != null && vistaResultado.gameObject.activeInHierarchy)
            {
                cuadrosReubicar--;
                ReubicarResultado();
            }
            AjustarMarco();
        }
    }

    void AjustarMarco()
    {
        bool mostrandoResultado = vistaResultado != null && vistaResultado.gameObject.activeSelf;
        float anchoActual = mostrandoResultado ? AnchoResultado : Ancho;
        float escala = mostrandoResultado
            ? Mathf.Min(lienzo.rect.width * 0.34f / anchoActual, lienzo.rect.height * 0.6f / alturaActual)
            : 0.85f * Mathf.Min(lienzo.rect.width / 1350f, lienzo.rect.height / 957f);
        var padre = marco.parent.lossyScale;
        var visual = lienzo.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(anchoActual, alturaActual);
        marco.localScale = new Vector3(escala * visual.x / padre.x, escala * visual.y / padre.y, 1);
        Vector2 centro = lienzo.rect.center;
        if (mostrandoResultado)
            centro.y += lienzo.rect.height * 0.105f;
        else
        {
            // El filete inferior de la orla sobresale dos unidades del panel.
            centro.y = lienzo.rect.yMin + HudAscuaCampania.AltoBarraInferior + (Alto * 0.5f + 2f) * escala;
        }
        marco.position = lienzo.TransformPoint(centro);
    }
}
