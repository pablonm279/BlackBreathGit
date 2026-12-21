using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BitacoraTextos;

// El marco exterior pertenece a MenuSequitos. Todas las coordenadas interiores se expresan
// desde arriba a la izquierda en unidades del Canvas de campaña.
public static class SequitoPanelVisual
{
    public static readonly Vector2 TamanioPanel = new Vector2(580, 800);
    public const float AnchoCuerpo = 520;
    public const float MargenAcciones = 18;
    public const float AltoAcciones = 48;
    internal const float Inicio = 178, PieMejora = 650;
    internal static readonly Color Bronce = new Color32(225, 192, 136, 255);
    internal static readonly Color Marfil = new Color32(235, 224, 204, 255);
    internal static readonly Color Suave = new Color32(199, 194, 178, 255);
    internal static readonly Color Aviso = new Color32(242, 154, 128, 255);
    internal static readonly Color Favor = new Color32(169, 213, 172, 255);
    static Sprite spriteSeparador;
    static Sprite spriteBoton;

    public static void Aplicar(Sequito s, RectTransform panel, bool consulta = false)
    {
        if (s == null || panel == null) return;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        panel.localScale = Vector3.one;
        panel.localRotation = Quaternion.identity;
        if (s.ID < 1 || s.ID > 11) return;
        bool viaje = !consulta && !LibroUI.TutorialClasico && panel.GetComponentInParent<MenuSequitos>(true);
        panel.sizeDelta = viaje ? new Vector2(880,800) : TamanioPanel;
        if (panel.Find("SeqTitulo") != null) return;

        if (panel.TryGetComponent<Image>(out var fondo)) fondo.enabled = false;
        // Conservar referencias serializadas y UnityEvents. La tienda puede haberse
        // construido antes de registrar el séquito (p. ej. al cargar una partida).
        foreach (Transform hijo in panel)
        {
            if (s.ID == 3 && (hijo.name.StartsWith("Merc") || hijo.name == "SeqMejora")) continue;
            hijo.gameObject.SetActive(false);
        }

        if (!consulta) LibroDocumento.Vincular(panel, s.ID == 1 ? "Taller" : s.ID == 3 ? "Mostrador" : "Folio");
        Color tinta = SelloSequito.Tinta(s.ID);
        var cabecera = Rect(panel, "SeqCabecera", 30, 4, 520, 54);
        SelloSequito.Instalar(cabecera, s.ID, 27, 48, true);
        var titulo = Texto(panel, "SeqTitulo", "", 94, 8, 456, 48, 30, Bronce);
        if(viaje){
            cabecera.gameObject.SetActive(false);
            Ubicar(titulo,panel,35,17,804,52,32,Marfil,TextAlignmentOptions.MidlineLeft);
            TipografiaInterfaz.Asignar(titulo,TipografiaInterfaz.Rotulo);
        } else if (s.txtNombre != null) titulo.font = s.txtNombre.font;
        titulo.textWrappingMode = TextWrappingModes.NoWrap;
        titulo.fontSizeMin = 16;
        ActualizarEncabezado(s, panel);
        if(viaje)LibroUI.Raya(panel,35,70,810);
        else CrearSeparador(panel, "SeqSeparadorTitulo", 0, 53, 520, 13);

        var desc = s.txtdesc;
        if (desc != null)
        {
            desc.name = "SeqDescripcion";
            desc.gameObject.SetActive(true);
            Ubicar(desc, panel, 36, 68, 508, 68, 18, Marfil, TextAlignmentOptions.Center);
            if(viaje){
                Ubicar(desc,panel,36,73,805,59,19,Suave,TextAlignmentOptions.MidlineLeft);
                TipografiaInterfaz.Asignar(desc,TipografiaInterfaz.Detalle);
            }
            if (s.ID == 1) desc.text = T(
                "Al caer la noche aún suena el yunque. Los herreros venden equipo, mejoran tus piezas y mantienen en buen estado las del grupo.",
                "The anvil still rings after sundown. The smiths sell gear, upgrade your items and maintain the party’s equipment.",
                "A bigorna ainda soa ao anoitecer. Os ferreiros vendem equipamentos, melhoram suas peças e cuidam das do grupo.",
                "夜幕降临，铁砧仍响个不停。铁匠出售装备、强化物品，也为全队保养装备。");
            if (s.ID == 2) desc.text = T(
                "Los curanderos atienden a los heridos en los carros. Entre una cura y otra preparan pociones o ungüentos para el camino.",
                "Healers tend the wounded in their wagons. Between treatments they prepare potions or salves for the road.",
                "Os curandeiros tratam os feridos nas carroças. Entre um atendimento e outro, preparam poções ou unguentos para a viagem.",
                "医师在马车里照料伤员，空闲时为旅途制作药水或药膏。");
            if (s.ID == 3) desc.text = T(
                "Los mercaderes montan sus tiendas junto a los carros. Compran lo que ya no usas y reservan un objeto de su oferta si lo fijas.",
                "The merchants set up shop beside the wagons. They buy your spare gear and hold one item for you if you pin it.",
                "Os mercadores montam as lojas junto às carroças. Compram o que você não usa e guardam um item da oferta se você o fixar.",
                "商人在马车旁摆摊，收购闲置装备，也会为你保留一件已标记的商品。");
        }

        if(!viaje||s.ID>=4)Banda(panel, "SeqFranja", 30, 141, 520, 31, tinta).SetAsFirstSibling();
        if (s.ID != 3 && s.ID != 2 && !consulta)
            AccionSalida(s, panel);

        var ficha = new Ficha(panel, tinta, consulta);
        if (s.ID >= 4)
        {
            Texto(panel, "SeqEfectos", T("Efectos pasivos", "Passive effects", "Efeitos passivos", "被动效果"),
                42, 142, 300, 29, 18, tinta);
            Texto(panel, "SeqCiviles", s.intRepresentacionciviles + T(" civiles", " civilians", " civis", " 名平民"),
                351, 142, 185, 29, 17, Marfil, TextAlignmentOptions.MidlineRight);
        }
        switch (s.ID)
        {
            case 1: HerreriaVentana.AsegurarEnSequito(s, panel); break;
            case 2: s.GetComponent<SequitoCuranderos>().PrepararVista(panel); break;
            case 3: break; // MercaderesVentana se monta desde SequitoMercaderes.
            case 4: s.GetComponent<SequitoArtistas>().PrepararVista(ficha); break;
            case 5: s.GetComponent<SequitoHerboristas>().PrepararVista(ficha); break;
            case 6: s.GetComponent<SequitoDesertores>().PrepararVista(ficha); break;
            case 7: s.GetComponent<SequitoCronistas>().PrepararVista(ficha); break;
            case 8: s.GetComponent<SequitoRefugiados>().PrepararVista(ficha); break;
            case 9: s.GetComponent<SequitoNobles>().PrepararVista(ficha); break;
            case 10: s.GetComponent<SequitoClerigos>().PrepararVista(ficha); break;
            case 11: s.GetComponent<SequitoEsclavos>().PrepararVista(ficha); break;
        }
        if(viaje){
            // Las vistas de consulta conservan las dimensiones de sus tarjetas.
            foreach(RectTransform fila in panel){
                if(!fila.gameObject.activeSelf || fila.name=="SeqTitulo" || fila.name=="SeqDescripcion" ||
                    fila.name=="Filete" || fila.name=="SeqMejora" || fila.name.StartsWith("Merc") ||
                    fila.name=="Sala de Curanderos")continue;
                if(fila.anchorMin.x!=0 || fila.anchorMax.x!=0)continue;
                AmpliarFila(fila,820f/520f,30);
            }
        }
    }

    static void AmpliarFila(RectTransform r,float escala,float margen){
        var p=r.anchoredPosition;
        r.anchoredPosition=new Vector2(margen+(p.x-margen)*escala,p.y);
        if(r.rect.width<75 && !r.TryGetComponent<TMP_Text>(out _))return;
        r.sizeDelta=new Vector2(r.sizeDelta.x*escala,r.sizeDelta.y);
        if(r.TryGetComponent<TMP_Text>(out var etiqueta)){
            TipografiaInterfaz.Asignar(etiqueta,etiqueta.fontSizeMax>=21?TipografiaInterfaz.Nombre:TipografiaInterfaz.Detalle);
            etiqueta.fontSizeMax+=2;
            return;
        }
        foreach(RectTransform c in r)
            if(c.anchorMin.x==0&&c.anchorMax.x==0)AmpliarFila(c,escala,0);
    }

    internal sealed class Ficha
    {
        internal readonly RectTransform panel;
        internal readonly Color tinta;
        internal readonly bool consulta;
        float y = 186;

        internal Ficha(RectTransform panel, Color tinta, bool consulta)
        {
            this.panel = panel;
            this.tinta = tinta;
            this.consulta = consulta;
        }

        // Valores y texto son campos distintos. El contenido traducido nunca se separa
        // por signos, viñetas ni saltos de línea para construir las filas.
        internal TextMeshProUGUI Efecto(string valor, string titulo, string detalle, float alto = 150, bool riesgo = false)
        {
            if (consulta) alto = Mathf.Min(98, alto);
            var fila = Banda(panel, "SeqEfecto", 30, y, 520, alto, riesgo ? Aviso : tinta);
            y += alto + 10;
            Color acento = riesgo ? Aviso : tinta;
            float centro = alto / 2;
            var cifra = Texto(fila, "Valor", valor, 9, 0, 98, alto, alto > 95 ? 32 : 25, acento, TextAlignmentOptions.Center);
            cifra.textWrappingMode = TextWrappingModes.NoWrap;
            cifra.fontSizeMin = 14;
            Linea(fila, 115, 14, 1, alto - 28, acento, .45f);
            if (alto >= 120)
            {
                CrearSeparador(fila, "Adorno", -202, centro + 24, 84, 8);
                fila.Find("Adorno").GetComponent<Image>().color = new Color(1, 1, 1, .8f);
            }
            float h = Mathf.Min(86, alto - 6);
            float r = h > 60 ? 29 : 21;
            var rotulo = Texto(fila, "Efecto", titulo, 132, centro - h / 2, 375, r, r > 22 ? 21 : 17, Marfil);
            rotulo.fontStyle = FontStyles.Bold;
            Texto(fila, "Detalle", detalle, 132, centro - h / 2 + r, 375, h-r, h > 60 ? 18 : 16, Suave,
                TextAlignmentOptions.TopLeft);
            return cifra;
        }
    }

    internal static RectTransform Rect(Transform padre, string nombre, float x, float y, float ancho, float alto)
        => InventarioVentana.Rect(nombre, padre, x, y, ancho, alto);

    internal static RectTransform Banda(RectTransform padre, string nombre, float x, float y, float ancho, float alto, Color tinta)
    {
        var rect = Rect(padre, nombre, x, y, ancho, alto);
        if(!LibroUI.TutorialClasico && padre.GetComponentInParent<MenuSequitos>(true)){
            VistaCampaniaUI.Sólido(rect,new Color(.025f,.022f,.01f,.1f));
            Linea(rect,0,0,ancho,1,Bronce,.29f);
            return rect;
        }
        VistaCampaniaUI.Sólido(rect, new Color(tinta.r * .105f, tinta.g * .105f, tinta.b * .105f, .82f));
        Linea(rect, 0, 0, ancho, 1, tinta, .43f);
        Linea(rect, 0, alto - 1, ancho, 1, tinta, .18f);
        Linea(rect, 0, 0, 2, 9, tinta, .75f);
        Linea(rect, ancho - 2, 0, 2, 9, tinta, .75f);
        return rect;
    }

    static void Linea(RectTransform padre, float x, float y, float ancho, float alto, Color tinta, float alpha)
        => VistaCampaniaUI.Sólido(Rect(padre, "Filete", x, y, ancho, alto), new Color(tinta.r, tinta.g, tinta.b, alpha));

    internal static TextMeshProUGUI Texto(RectTransform padre, string nombre, string contenido, float x, float y,
        float ancho, float alto, float tam, Color color, TextAlignmentOptions posicion = TextAlignmentOptions.MidlineLeft)
    {
        var t = VistaCampaniaUI.Texto(padre, nombre, tam, color, posicion);
        t.text = contenido;
        Ubicar(t, padre, x, y, ancho, alto, tam, color, posicion);
        EscaladoFuentesGlobal.PrepararAntesDeDibujar(t);
        return t;
    }

    internal static void Ubicar(TextMeshProUGUI t, RectTransform padre, float x, float y, float ancho, float alto,
        float tam, Color color, TextAlignmentOptions posicion)
    {
        var rect = t.rectTransform;
        if (rect.parent != padre) rect.SetParent(padre, false);
        rect.localScale = Vector3.one;
        VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
        t.margin = Vector4.zero;
        t.alignment = posicion;
        t.fontSize = tam;
        t.color = color;
        t.enableAutoSizing = true;
        t.fontSizeMax = tam;
        t.fontSizeMin = Mathf.Max(11, tam - 5);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        t.lineSpacing = t.paragraphSpacing = 0;
    }

    internal static string Recursos(int oro, int materiales)
        => "<color=#EBC573>" + T("Oro", "Gold", "Ouro", "金币") + "  " + oro + "</color>     ·     " +
           T("Materiales", "Materials", "Materiais", "材料") + "  " + materiales;

    internal static string Precio(int costo, bool alcanza)
        => (alcanza ? "<color=#EBC573>" : "<color=#F29A80>") + costo + "</color>";

    internal static string OroInsuficiente => T("Oro insuficiente", "Not enough gold", "Ouro insuficiente", "金币不足");

    internal sealed class Mejora
    {
        readonly TextMeshProUGUI nivel, beneficio, precio, etiqueta;
        readonly Image[] marcas = new Image[3];
        readonly Button boton;
        readonly bool orden;
        readonly TextMeshProUGUI cabecera;
        readonly string nombreOrden;

        internal Mejora(RectTransform panel, string nombre, string titulo, Color tinta, UnityEngine.Events.UnityAction accion)
        {
            orden=!LibroUI.TutorialClasico && panel.GetComponentInParent<MenuSequitos>(true);
            if(orden){
                nombreOrden=titulo;
                var f=Banda(panel,"SeqMejora",30,635,820,145,tinta);
                cabecera=Texto(f,"Mejora",titulo,10,8,500,45,24,Bronce);
                beneficio=Texto(f,"Beneficio","",10,59,800,83,19,Marfil,TextAlignmentOptions.TopLeft);
                var accionOrden=Rect(f,nombre,532,9,279,49);
                var fondo=VistaCampaniaUI.Sólido(accionOrden,Color.white,true);
                fondo.sprite=LibroUI.Arte("Trato");fondo.type=Image.Type.Simple;
                boton=accionOrden.gameObject.AddComponent<Button>();boton.targetGraphic=fondo;
                boton.onClick.AddListener(accion);
                etiqueta=Texto(accionOrden,"Etiqueta","",8,0,263,49,21,Marfil,TextAlignmentOptions.Center);
                TipografiaInterfaz.Asignar(cabecera,TipografiaInterfaz.Nombre);
                TipografiaInterfaz.Asignar(etiqueta,TipografiaInterfaz.Nombre);
                TipografiaInterfaz.Asignar(beneficio,TipografiaInterfaz.Detalle);
                return;
            }
            var placa = Banda(panel, "SeqMejora", 30, PieMejora, 520, 132, tinta);
            Texto(placa, "Mejora", titulo, 14, 6, 328, 29, 21, tinta);
            beneficio = Texto(placa, "Beneficio", "", 14, 38, 328, 86, 16, Marfil, TextAlignmentOptions.TopLeft);
            Linea(placa, 351, 12, 1, 108, tinta, .4f);
            nivel = Texto(placa, "Nivel", "", 359, 5, 154, 25, 17, Bronce, TextAlignmentOptions.Center);
            for (int i = 0; i < marcas.Length; i++)
                marcas[i] = VistaCampaniaUI.Sólido(Rect(placa, "Tramo", 378 + i * 40, 33, 36, 4), Bronce);
            var rt = Rect(placa, nombre, 361, 45, 148, 44);
            VistaCampaniaUI.Sólido(rt, Color.white, true);
            boton = rt.gameObject.AddComponent<Button>();
            boton.onClick.AddListener(accion);
            etiqueta = Texto(rt, "Etiqueta", "", 9, 0, 130, 44, 17, Marfil, TextAlignmentOptions.Center);
            EstiloBoton(boton, false);
            precio = Texto(placa, "Costo", "", 356, 92, 160, 29, 16, Bronce, TextAlignmentOptions.Center);
        }

        internal void Actualizar(int actual, int maximo, int costo, int disponibles, string descripcion, bool encargada)
        {
            bool completo = actual >= maximo;
            bool alcanza = disponibles >= costo;
            if(orden){
                cabecera.text=nombreOrden+"  ·  "+actual+" / "+maximo;
                beneficio.text=descripcion;
                boton.interactable=!completo;
                etiqueta.text=completo ? T("Nivel máximo", "Max tier", "Nível máximo", "最高级")
                    : encargada ? T("Cancelar encargo", "Cancel order", "Cancelar encomenda", "取消订单")
                    : T("Encargar", "Order", "Encomendar", "下单") + " · " + costo + T(" materiales", " materials", " materiais", " 材料");
                if (encargada)
                    cabecera.text += "  ·  " + T("Pendiente", "Queued", "Pendente", "待完成");
                etiqueta.color=Marfil;
                return;
            }
            nivel.text = T("Nivel", "Tier", "Nível", "等级") + $"  {actual}/{maximo}";
            for (int i = 0; i < marcas.Length; i++)
                marcas[i].color = i < actual ? Bronce : new Color32(84, 76, 60, 255);
            beneficio.text = descripcion;
            bool diferida = !LibroUI.TutorialClasico;
            boton.interactable = !completo && (diferida || alcanza);
            etiqueta.text = completo ? T("Nivel máximo", "Max tier", "Nível máximo", "最高级")
                : !diferida ? T("Mejorar", "Upgrade", "Melhorar", "升级")
                : encargada ? T("Cancelar encargo", "Cancel order", "Cancelar encomenda", "取消订单")
                : T("Encargar", "Order", "Encomendar", "下单");
            precio.text = completo ? "" : costo + T(" materiales", " materials", " materiais", " 材料");
            precio.color = alcanza || diferida ? Bronce : Aviso;
        }
    }

    static void AccionSalida(Sequito s, RectTransform panel)
    {
        bool liberar = s.ID == 11;
        if (s.ID == 1) CrearBotonEchar(panel);
        var rt = panel.Find("BtnEchar") as RectTransform;
        if (rt == null) return;
        CrearSeparador(panel, "SeqSeparadorAcciones", 0, 716, 520, 12);
        if (liberar)
        {
            var aviso = rt.Find("consec").GetComponent<TextMeshProUGUI>();
            Ubicar(aviso, panel, 40, 611, 500, 84, 19, Favor, TextAlignmentOptions.Center);
        }
        else
        {
            int esperanza = s.ID switch { 4 => 15, 8 => 40, 10 => 20, _ => 0 };
            string efecto = "-" + s.intRepresentacionciviles + T(" civiles", " civilians", " civis", " 名平民");
            if (esperanza > 0) efecto += "   ·   -" + esperanza + T(" Esperanza", " Hope", " Esperança", " 希望");
            Texto(panel, "SeqSalida", T("Si se van", "If dismissed", "Se partirem", "遣散后"), 36, 732, 306, 22, 15, Suave);
            Texto(panel, "SeqConsecuencia", efecto, 36, 754, 306, 28, 18, Aviso);
        }
        Accion(rt, liberar ? 176 : 350, 734, liberar ? 228 : 200, AltoAcciones, !liberar);
    }

    internal static Button Accion(RectTransform rect, float x, float y, float ancho, float alto, bool destructivo = false)
    {
        rect.gameObject.SetActive(true);
        rect.localScale = Vector3.one;
        VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
        Button b = rect.GetComponent<Button>();
        EstiloBoton(b, destructivo);
        var t = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        Ubicar(t, rect, 12, 2, ancho - 24, alto - 4, 17, destructivo ? new Color32(242, 191, 174, 255) : Marfil, TextAlignmentOptions.Center);
        return b;
    }

    internal static void EstiloBoton(Button b, bool destructivo)
    {
        var imagen = b.GetComponent<Image>();
        AplicarArteBoton(imagen);
        imagen.color = Color.white;
        imagen.raycastTarget = true;
        b.targetGraphic = imagen;
        b.transition = Selectable.Transition.ColorTint;
        var c = ColorBlock.defaultColorBlock;
        c.normalColor = destructivo ? new Color32(217, 148, 135, 255) : new Color32(225, 214, 191, 255);
        c.highlightedColor = c.selectedColor = destructivo ? new Color32(255, 198, 176, 255) : Color.white;
        c.pressedColor = new Color32(164, 155, 133, 255);
        c.disabledColor = new Color32(141, 137, 128, 230);
        b.colors = c;
    }

    // El prefab de Herreros no trae boton de echar: se crea aca y despues recibe el mismo estilo y lugar que los demas.
    static void CrearBotonEchar(RectTransform panel)
    {
        if (BuscarHijoDirecto(panel, "BtnEchar") != null)
        {
            return;
        }

        GameObject go = new GameObject("BtnEchar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(panel, false);
        go.GetComponent<Button>().targetGraphic = go.GetComponent<Image>();

        GameObject textoGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textoGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI texto = textoGo.GetComponent<TextMeshProUGUI>();
        texto.font = TipografiaInterfaz.Rotulo;
        texto.text = TRADU.i != null ? TRADU.i.Traducir("Echar") : "Echar";
        texto.raycastTarget = false;

        go.GetComponent<Button>().onClick.AddListener(EcharHerreros);
    }

    static void EcharHerreros()
    {
        CampaignManager cm = CampaignManager.Instance;
        if (cm == null || cm.scMenuSequito == null)
        {
            return;
        }

        cm.EscribirLog(T("-El Séquito de Herreros ha abandonado la caravana. -10 Civiles",
            "-The Blacksmith Retinue has left the caravan. -10 Civilians",
            "-O Séquito de Ferreiros abandonou a caravana. -10 Civis", "-铁匠离开了车队。平民 -10"));
        cm.scMenuSequito.RemoverSequito(1);
    }

    // Refresca el nombre del encabezado (el menu lo traduce despues de instanciar el prefab).
    public static void ActualizarEncabezado(Sequito sequito, RectTransform panel)
    {
        if (sequito == null || panel == null)
        {
            return;
        }

        RectTransform titulo = BuscarHijoDirecto(panel, "SeqTitulo");
        TextMeshProUGUI texto = titulo != null ? titulo.GetComponent<TextMeshProUGUI>() : null;
        if (texto != null && sequito.txtNombre != null)
        {
            texto.text = sequito.ID == 10 ? SequitoClerigos.NombreFicha : sequito.txtNombre.text;
        }
    }

    public static void ReiniciarScroll(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        ScrollRect[] scrolls = panel.GetComponentsInChildren<ScrollRect>(true);
        for (int i = 0; i < scrolls.Length; i++)
        {
            ScrollRect scroll = scrolls[i];
            if (scroll != null && scroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }
    }

    internal static void CrearSeparador(RectTransform panel, string nombre, float x, float y, float ancho = 480f, float alto = 14f)
    {
        RectTransform sep = BuscarHijoDirecto(panel, nombre);
        if (sep == null)
        {
            GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sep = go.GetComponent<RectTransform>();
            sep.SetParent(panel, false);
        }

        AplicarSeparador(sep.GetComponent<Image>());
        Colocar(sep, x, y, ancho, alto);
    }

    static void AplicarSeparador(Image imagen)
    {
        if (spriteSeparador == null) { spriteSeparador = Resources.Load<Sprite>("SeparadorMenuSequitos"); }
        imagen.sprite = spriteSeparador;
        imagen.type = Image.Type.Simple;
        imagen.preserveAspect = false;
        imagen.color = Color.white;
        imagen.raycastTarget = false;
    }

    internal static void AplicarArteBoton(Image imagen)
    {
        if (imagen == null) { return; }
        if (spriteBoton == null) { spriteBoton = LibroUI.Arte("Asentar"); }
        if (spriteBoton == null) { return; }
        imagen.sprite = spriteBoton;
        imagen.type = Image.Type.Sliced;
        imagen.pixelsPerUnitMultiplier = 4.5f;
        imagen.preserveAspect = false;
    }

    // Posicion con origen arriba al centro del padre (y hacia abajo).
    public static void Colocar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.localScale = Vector3.one;
    }

    static RectTransform BuscarHijoDirecto(RectTransform padre, string nombre) => padre.Find(nombre) as RectTransform;
}
