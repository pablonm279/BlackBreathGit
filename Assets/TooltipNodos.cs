using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TooltipNodos : MonoBehaviour
{
    const float Ancho = 408f;
    const float InicioTexto = 81f;
    const float MargenDerecho = 19f;
    const float AltoViaje = 33f;
    const float EscalaCartela = .95f;
    static readonly Color TextoSecundario = new Color32(198, 181, 155, 255);
    static readonly Color ColorSeparador = new Color32(141, 113, 78, 190);

    public static TooltipNodos Instance;
    public GameObject tooltipObject;
    public TextMeshProUGUI tooltipText;
    public AudioSource audioSource;

    UIFadeSlide tooltipAnim;
    RectTransform contenedor;
    RectTransform ficha;
    RectTransform franja;
    Canvas canvasRaiz;
    Image icono;
    TextMeshProUGUI titulo;
    TextMeshProUGUI leyenda;
    TextMeshProUGUI detalle;
    TextMeshProUGUI etiquetaViaje;
    TextMeshProUGUI duracionViaje;
    TextMeshProUGUI tipoCamino;
    RectTransform separadorCamino;
    TextMeshProUGUI incendio;
    TextMeshProUGUI ritual;

    void Awake()
    {
        Instance = this;
        PrepararVista();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void PrepararVista()
    {
        if (contenedor != null || tooltipObject == null) return;
        contenedor = tooltipObject.transform as RectTransform;
        if (contenedor == null) return;
        canvasRaiz = contenedor.GetComponentInParent<Canvas>(true)?.rootCanvas;
        contenedor.localScale = Vector3.one * EscalaCartela;
        contenedor.anchorMin = contenedor.anchorMax = contenedor.pivot = new Vector2(.5f, .5f);

        foreach (Graphic grafico in contenedor.GetComponentsInChildren<Graphic>(true))
        {
            grafico.enabled = false;
            grafico.raycastTarget = false;
        }

        ficha = VistaCampaniaUI.Rect(contenedor, "Cartela del nodo");
        VistaCampaniaUI.MarcoDeConsulta(ficha, sobrio: true);
        icono = VistaCampaniaUI.Sólido(VistaCampaniaUI.Rect(ficha, "Placa del nodo"), Color.white);
        icono.preserveAspect = true;
        VistaCampaniaUI.Ubicar(icono.rectTransform, 15f, 14f, 54f, 54f);
        LineaVertical(ficha, 72f, 17f, 48f);
        titulo = CrearTexto(ficha, "Tipo de nodo", 24f, VistaCampaniaUI.Marfil, FontStyles.Bold);
        leyenda = CrearTexto(ficha, "Leyenda", 17f, VistaCampaniaUI.Marfil);
        detalle = CrearTexto(ficha, "Información adicional", 15f, TextoSecundario);
        incendio = CrearEstado(ficha, "Incendiado", new Color32(69, 33, 25, 255), new Color32(246, 155, 121, 255));
        ritual = CrearEstado(ficha, "Ritual activo", new Color32(52, 32, 57, 255), new Color32(228, 185, 231, 255));

        franja = VistaCampaniaUI.Rect(ficha, "Fila de viaje");
        RectTransform divisor = VistaCampaniaUI.Rect(franja, "Divisor horizontal");
        VistaCampaniaUI.Ubicar(divisor, 0f, 0f, Ancho - 38f, 1f);
        VistaCampaniaUI.Sólido(divisor, ColorSeparador);
        etiquetaViaje = CrearTexto(franja, "Viaje", 17f, VistaCampaniaUI.Marfil);
        duracionViaje = CrearTexto(franja, "Duración", 18f, VistaCampaniaUI.Marfil, FontStyles.Bold);
        tipoCamino = CrearTexto(franja, "Tipo de camino", 16f, TextoSecundario);
        separadorCamino = LineaVertical(franja, 0f, 9f, 14f);
        VistaCampaniaUI.Ubicar(etiquetaViaje.rectTransform, 0f, 1f, 61f, AltoViaje - 3f);
        LineaVertical(franja, 62f, 9f, 14f);
        VistaCampaniaUI.AjustarTexto(duracionViaje, 13f, 18f);
        VistaCampaniaUI.AjustarTexto(tipoCamino, 13f, 16f);

        if (!tooltipObject.TryGetComponent(out CanvasGroup grupo))
            grupo = tooltipObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        tooltipAnim = UIFadeSlideUtility.Ensure(tooltipObject);
        tooltipAnim.SetDurations(.14f, .14f);
        tooltipAnim.SetFollowMouse(false, Vector2.zero);
        tooltipAnim.SetOffsets(Vector2.zero, Vector2.zero);
        tooltipAnim.HideImmediate();
    }

    RectTransform LineaVertical(Transform padre, float x, float y, float alto)
    {
        RectTransform linea = VistaCampaniaUI.Rect(padre, "Separador");
        VistaCampaniaUI.Ubicar(linea, x, y, 1f, alto);
        VistaCampaniaUI.Sólido(linea, ColorSeparador);
        return linea;
    }

    TextMeshProUGUI CrearTexto(Transform padre, string nombre, float tamaño, Color color, FontStyles estilo = FontStyles.Normal)
    {
        var texto = VistaCampaniaUI.Texto(padre, nombre, tamaño, color, TextAlignmentOptions.MidlineLeft, estilo);
        texto.lineSpacing = 0f;
        texto.richText = false;
        return texto;
    }

    TextMeshProUGUI CrearEstado(Transform padre, string nombre, Color fondo, Color tinta)
    {
        RectTransform borde = VistaCampaniaUI.Rect(padre, nombre);
        VistaCampaniaUI.Sólido(borde, new Color32(144, 106, 78, 255));
        RectTransform interior = VistaCampaniaUI.Rect(borde, "Fondo");
        interior.anchorMin = Vector2.zero;
        interior.anchorMax = Vector2.one;
        interior.offsetMin = Vector2.one;
        interior.offsetMax = -Vector2.one;
        VistaCampaniaUI.Sólido(interior, fondo);
        var texto = CrearTexto(interior, "Estado", 15f, tinta, FontStyles.Bold);
        texto.alignment = TextAlignmentOptions.Center;
        texto.rectTransform.anchorMin = Vector2.zero;
        texto.rectTransform.anchorMax = Vector2.one;
        texto.rectTransform.offsetMin = texto.rectTransform.offsetMax = Vector2.zero;
        return texto;
    }

    public void ShowTooltip(Nodo nodo, CaminoConexion atajo = null)
    {
        PrepararVista();
        if (tooltipAnim == null || nodo == null) return;

        ActualizarContenido(nodo, atajo);
        Vector2 posicion = CalcularPosicionInicial(nodo, atajo != null);
        tooltipAnim.ShowAtScreenPosition(posicion);
        Posicionar(posicion);
        ReproducirAudioHover();
    }

    void ActualizarContenido(Nodo nodo, CaminoConexion atajo)
    {
        int codigo = nodo.ObtenerCodigoMarcadorCampania();
        if (atajo != null)
            codigo = atajo.destino == nodo ? Nodo.CodigoMarcadorSalidaSubterranea : Nodo.CodigoMarcadorEntradaSubterranea;
        else if (nodo.revelado && nodo.ObtenerEstadoMisterioso())
            codigo = 12;
        else if (codigo == Nodo.CodigoMarcadorEntradaSubterranea || codigo == Nodo.CodigoMarcadorSalidaSubterranea)
            codigo = nodo.revelado ? nodo.tipoNodo : 0;
        (titulo.text, leyenda.text) = ObtenerTextos(codigo);
        if (codigo == nodo.tipoNodo && nodo.EsBatallaNormalOElite() && nodo.EstaReveladoParaExploradores())
        {
            string faccion = nodo.TieneFaccionScoutRevelada() ? nodo.ObtenerFaccionScoutReveladaNombre() : "";
            titulo.text = string.IsNullOrWhiteSpace(faccion)
                ? VistaCampaniaUI.L("Batalla", "Battle", "Batalha", "战斗")
                : VistaCampaniaUI.L($"Batalla contra {faccion}", $"Battle against {faccion}",
                    $"Batalha contra {faccion}", $"迎战{faccion}");
        }
        icono.sprite = NodoVisualRework.ObtenerSpriteMarcadorCampania(codigo);
        icono.enabled = icono.sprite != null;
        incendio.text = VistaCampaniaUI.L("Incendiado", "Burning", "Em chamas", "燃烧中");
        ritual.text = VistaCampaniaUI.L("Ritual activo", "Active ritual", "Ritual ativo", "仪式进行中");

        const float anchoTexto = Ancho - InicioTexto - MargenDerecho;
        float anchoIncendio = AnchoEtiqueta(incendio, nodo.revelado && nodo.nodoIncendiado);
        float anchoRitual = AnchoEtiqueta(ritual, nodo.revelado && nodo.nodoRitual);
        float anchoEstados = anchoIncendio + anchoRitual + (anchoIncendio > 0f && anchoRitual > 0f ? 6f : 0f);
        bool estadosDebajo = anchoEstados > 0f && titulo.GetPreferredValues(titulo.text).x + anchoEstados + 10f > anchoTexto;
        float anchoTitulo = anchoEstados > 0f && !estadosDebajo ? anchoTexto - anchoEstados - 10f : anchoTexto;
        VistaCampaniaUI.Ubicar(titulo.rectTransform, InicioTexto, 9f, anchoTitulo, AltoTexto(titulo, anchoTitulo, 29f));
        float altoTitulo = titulo.rectTransform.rect.height;
        float xEstados = estadosDebajo ? InicioTexto : Ancho - MargenDerecho - anchoEstados;
        float yEstados = estadosDebajo ? 9f + altoTitulo + 3f : 12f;
        PosicionarEtiqueta(incendio, anchoIncendio, xEstados, yEstados);
        if (anchoIncendio > 0f) xEstados += anchoIncendio + 6f;
        PosicionarEtiqueta(ritual, anchoRitual, xEstados, yEstados);

        float yLeyenda = estadosDebajo ? yEstados + 26f : 9f + altoTitulo;
        float altoLeyenda = AltoTexto(leyenda, anchoTexto, 22f);
        VistaCampaniaUI.Ubicar(leyenda.rectTransform, InicioTexto, yLeyenda, anchoTexto, altoLeyenda);
        float final = yLeyenda + altoLeyenda;

        CampaignManager campaña = CampaignManager.Instance;
        detalle.text = ObtenerDetalle(nodo, codigo, campaña);
        detalle.enabled = detalle.text.Length > 0;
        if (detalle.enabled)
        {
            float altoDetalle = AltoTexto(detalle, anchoTexto, 19f);
            VistaCampaniaUI.Ubicar(detalle.rectTransform, InicioTexto, final + 2f, anchoTexto, altoDetalle);
            final += altoDetalle + 2f;
        }
        float altoFicha = Mathf.Max(79f, final + 13f);
        VistaCampaniaUI.Ubicar(ficha, 0f, 0f, Ancho, altoFicha);
        Nodo actual = nodo.scMapaManager != null ? nodo.scMapaManager.nodoActual : null;
        CaminoConexion conexion = nodo.revelado && actual != null && actual != nodo
            ? actual.ObtenerConexionHacia(nodo) : null;
        if (atajo != null || conexion?.EsAtajoSubterraneo == true) conexion = atajo;
        ActualizarFranjaViaje(conexion != null && campaña != null
            ? (campaña.ObtenerDuracionViajeFormateada(conexion), conexion.tipo)
            : (string.Empty, TipoCaminoCampania.Normal));
    }

    static float AltoTexto(TMP_Text texto, float ancho, float mínimo) =>
        Mathf.Max(mínimo, Mathf.Ceil(texto.GetPreferredValues(texto.text, ancho, 0f).y + 2f));

    static float AnchoEtiqueta(TMP_Text texto, bool mostrar)
    {
        texto.transform.parent.parent.gameObject.SetActive(mostrar);
        return mostrar ? Mathf.Ceil(texto.GetPreferredValues(texto.text).x + 16f) : 0f;
    }

    static void PosicionarEtiqueta(TMP_Text texto, float ancho, float x, float y)
    {
        if (ancho > 0f)
            VistaCampaniaUI.Ubicar((RectTransform)texto.transform.parent.parent, x, y, ancho, 22f);
    }

    void ActualizarFranjaViaje((string duracion, TipoCaminoCampania camino) viaje)
    {
        bool hayViaje = !string.IsNullOrEmpty(viaje.duracion);
        franja.gameObject.SetActive(hayViaje);
        float altoFicha = ficha.rect.height;
        float altoTotal = altoFicha + (hayViaje ? AltoViaje : 0f);
        contenedor.sizeDelta = new Vector2(Ancho, altoTotal);
        VistaCampaniaUI.Ubicar(ficha, 0f, 0f, Ancho, altoTotal);
        if (!hayViaje) return;

        etiquetaViaje.text = VistaCampaniaUI.L("Viaje", "Travel", "Viagem", "旅程");
        duracionViaje.text = viaje.duracion;
        tipoCamino.text = viaje.camino switch
        {
            TipoCaminoCampania.Dificil => VistaCampaniaUI.L("Camino difícil", "Difficult road", "Caminho difícil", "艰难道路"),
            TipoCaminoCampania.AtajoSubterraneo => VistaCampaniaUI.L("Atajo subterráneo", "Underground shortcut", "Atalho subterrâneo", "地下捷径"),
            TipoCaminoCampania.AtajoSuperficie => VistaCampaniaUI.L("Atajo de superficie", "Surface shortcut", "Atalho de superfície", "地面捷径"),
            _ => string.Empty
        };
        bool hayTipo = tipoCamino.text.Length > 0;
        tipoCamino.enabled = hayTipo;
        separadorCamino.gameObject.SetActive(hayTipo);
        const float anchoFila = Ancho - 38f;
        const float inicioDuracion = 73f;
        float anchoDuracion = hayTipo ? Mathf.Clamp(duracionViaje.GetPreferredValues(viaje.duracion).x + 4f, 37f, 147f)
            : anchoFila - inicioDuracion;
        float xDivisorCamino = inicioDuracion + anchoDuracion + 7f;
        VistaCampaniaUI.Ubicar(franja, 19f, altoFicha - 3f, anchoFila, AltoViaje);
        VistaCampaniaUI.Ubicar(duracionViaje.rectTransform, inicioDuracion, 1f, anchoDuracion, AltoViaje - 3f);
        if (hayTipo)
        {
            VistaCampaniaUI.Ubicar(separadorCamino, xDivisorCamino, 9f, 1f, 14f);
            VistaCampaniaUI.Ubicar(tipoCamino.rectTransform, xDivisorCamino + 10f, 1f,
                anchoFila - xDivisorCamino - 10f, AltoViaje - 3f);
        }
    }

    static string ObtenerDetalle(Nodo nodo, int codigo, CampaignManager campaña)
    {
        string detalle = !nodo.EsBatallaNormalOElite() && nodo.EstaReveladoParaExploradores() && nodo.TieneFaccionScoutRevelada()
            ? nodo.ObtenerFaccionScoutReveladaNombre() : string.Empty;
        if (nodo.EsDescubiertoRemoto())
        {
            if (detalle.Length > 0) detalle += "\n";
            detalle += VistaCampaniaUI.L("Fuera del alcance de visión.", "Outside vision range.", "Fora do alcance de visão.", "超出视野范围。");
        }
        if (codigo == 12 && campaña != null && campaña.PuedeEnviarExploradoresATooltip(nodo))
        {
            if (detalle.Length > 0) detalle += "\n";
            detalle += VistaCampaniaUI.L("Clic derecho para enviar 5 exploradores.", "Right-click to send 5 scouts.",
                "Clique com o botão direito para enviar 5 exploradores.", "右键点击派出5名斥候。");
        }
        return detalle;
    }

    internal static (string titulo, string leyenda) ObtenerTextos(int codigo)
    {
        return codigo switch
        {
            1 => (VistaCampaniaUI.L("Batalla", "Battle", "Batalha", "战斗"),
                VistaCampaniaUI.L("La caravana se enfrentará a un grupo enemigo.", "The caravan will face an enemy group.",
                    "A caravana enfrentará um grupo inimigo.", "车队将迎战一群敌人。")),
            2 => (VistaCampaniaUI.L("Evento", "Event", "Evento", "事件"),
                VistaCampaniaUI.L("Al llegar, se desencadenará un encuentro imprevisto.", "An unexpected encounter awaits on arrival.",
                    "Um encontro inesperado aguarda a caravana na chegada.", "抵达后将触发意外遭遇。")),
            3 => (VistaCampaniaUI.L("Claro tranquilo", "Quiet clearing", "Clareira tranquila", "宁静之地"),
                VistaCampaniaUI.L("Un lugar pacífico donde recuperar fuerzas.", "A peaceful place to regain your strength.",
                    "Um lugar tranquilo para recuperar as forças.", "可以恢复体力的宁静之地。")),
            4 => (VistaCampaniaUI.L("Asentamiento", "Settlement", "Assentamento", "聚落"),
                VistaCampaniaUI.L("Una comunidad en la ruta de la caravana.", "A community along the caravan's route.",
                    "Uma comunidade na rota da caravana.", "车队沿途的一处聚居地。")),
            5 => (VistaCampaniaUI.L("Recursos", "Resources", "Recursos", "资源"),
                VistaCampaniaUI.L("La caravana puede recolectar recursos en este lugar.", "The caravan can gather resources here.",
                    "A caravana pode coletar recursos neste local.", "车队可以在这里采集资源。")),
            6 => (VistaCampaniaUI.L("Puesto de comercio", "Trading post", "Posto comercial", "贸易站"),
                VistaCampaniaUI.L("Un puesto improvisado donde intercambiar bienes.", "A makeshift post where goods can be traded.",
                    "Um posto improvisado para trocar mercadorias.", "可以交换货物的临时贸易站。")),
            7 => (VistaCampaniaUI.L("Campamento", "Camp", "Acampamento", "营地"),
                VistaCampaniaUI.L("Un campamento de supervivientes descansa en este lugar.", "A group of survivors is resting at this camp.",
                    "Um grupo de sobreviventes descansa neste acampamento.", "一群幸存者正在此处扎营休息。")),
            8 => (VistaCampaniaUI.L("Batalla Difícil", "Difficult Battle", "Batalha Difícil", "艰难战斗"),
                VistaCampaniaUI.L("La caravana se enfrentará a un grupo enemigo de mayor dificultad.",
                    "The caravan will face a tougher enemy group.", "A caravana enfrentará um grupo inimigo mais difícil.", "车队将迎战更难对付的一群敌人。")),
            10 => (VistaCampaniaUI.L("Batalla final", "Final battle", "Batalha final", "最终战斗"),
                VistaCampaniaUI.L("El último combate de esta región.", "The final fight in this region.",
                    "O último combate desta região.", "本地区的最后一场战斗。")),
            11 => (VistaCampaniaUI.L("Zona expuesta", "Exposed area", "Área exposta", "暴露区域"),
                VistaCampaniaUI.L("La caravana sufrirá una emboscada al entrar.", "The caravan will be ambushed upon entering.",
                    "A caravana sofrerá uma emboscada ao entrar.", "车队进入后将遭到伏击。")),
            12 => (VistaCampaniaUI.L("Misterioso", "Mysterious", "Misterioso", "神秘地点"),
                VistaCampaniaUI.L("Tus exploradores no han podido revelar este sector.", "Your scouts have been unable to reveal this area.",
                    "Seus exploradores não conseguiram revelar esta área.", "你的斥候未能揭示这片区域。")),
            Nodo.CodigoMarcadorSalidaSubterranea => (VistaCampaniaUI.L("Salida subterránea", "Underground exit", "Saída subterrânea", "地下出口"),
                VistaCampaniaUI.L("Aquí desemboca el atajo subterráneo.", "The underground shortcut ends here.",
                    "O atalho subterrâneo termina aqui.", "地下捷径在此处结束。")),
            14 => (VistaCampaniaUI.L("Santuario", "Shrine", "Santuário", "圣所"),
                VistaCampaniaUI.L("Un santuario de los Purificadores.", "A shrine of the Purifiers.",
                    "Um santuário dos Purificadores.", "净化者的圣所。")),
            15 => (VistaCampaniaUI.L("Ritual de Kale’Tav", "Kale’Tav ritual", "Ritual de Kale’Tav", "卡莱塔夫仪式"),
                VistaCampaniaUI.L("Aquí se está realizando un ritual pagano.", "A pagan ritual is taking place here.",
                    "Um ritual pagão está sendo realizado aqui.", "这里正在举行异教仪式。")),
            16 => (VistaCampaniaUI.L("Misión de salvamento", "Rescue mission", "Missão de resgate", "救援任务"),
                VistaCampaniaUI.L("Aquí se encuentra el objetivo de la misión de salvamento.", "The objective of the rescue mission is here.",
                    "O objetivo da missão de resgate está aqui.", "救援任务的目标就在这里。")),
            Nodo.CodigoMarcadorEntradaSubterranea => (VistaCampaniaUI.L("Entrada subterránea", "Underground entrance", "Entrada subterrânea", "地下入口"),
                VistaCampaniaUI.L("Desde aquí se accede a un atajo bajo tierra.", "An underground shortcut can be entered here.",
                    "Aqui fica a entrada de um atalho subterrâneo.", "从此处可进入地下捷径。")),
            _ => (VistaCampaniaUI.L("Sin revelar", "Unrevealed", "Não revelado", "尚未揭示"),
                VistaCampaniaUI.L("Todavía no se ha descubierto qué hay en este lugar.", "What lies in this place is yet to be discovered.",
                    "Ainda não se descobriu o que há neste local.", "这个地方有什么尚未可知。"))
        };
    }

    Vector2 CalcularPosicionInicial(Nodo nodo, bool sobreCueva)
    {
        Camera camara = sobreCueva ? null : Camera.main;
        SpriteRenderer placa = nodo.transform.Find("MarcadorCampaniaRework/Contenido/Placa del nodo")
            ?.GetComponent<SpriteRenderer>();
        Vector3 centro = placa != null && placa.enabled ? placa.transform.position : nodo.transform.position;
        float superior = 0f;
        float inferior = 0f;
        Vector2 pantalla = EntradaPuntero.Posicion;
        if (camara != null)
        {
            Vector3 proyectado = camara.WorldToScreenPoint(centro);
            if (proyectado.z > 0f)
            {
                pantalla = proyectado;
                if (placa != null && placa.enabled && placa.sprite != null)
                {
                    Vector3 extension = placa.sprite.bounds.extents;
                    for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    {
                        Vector3 borde = placa.transform.TransformPoint(x * extension.x, y * extension.y, 0f);
                        float distancia = camara.WorldToScreenPoint(borde).y - pantalla.y;
                        superior = Mathf.Max(superior, distancia);
                        inferior = Mathf.Min(inferior, distancia);
                    }
                }
            }
        }
        float escala = canvasRaiz != null ? canvasRaiz.scaleFactor : 1f;
        Rect area = canvasRaiz != null ? canvasRaiz.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
        float margen = 10f * escala;
        float hueco = 16f * escala;
        float medioAncho = contenedor.rect.width * escala * EscalaCartela * .5f;
        float medioAlto = contenedor.rect.height * escala * EscalaCartela * .5f;
        float arriba = pantalla.y + superior + hueco + medioAlto;
        float abajo = pantalla.y + inferior - hueco - medioAlto;
        float yCentro = arriba + medioAlto <= area.yMax - margen || abajo - medioAlto < area.yMin + margen ? arriba : abajo;
        return new Vector2(
            Limitar(pantalla.x, area.xMin, area.xMax, margen + medioAncho),
            Limitar(yCentro, area.yMin, area.yMax, margen + medioAlto));
    }

    static float Limitar(float posicion, float minimo, float maximo, float espacio) =>
        maximo - minimo < espacio * 2f ? (minimo + maximo) * .5f : Mathf.Clamp(posicion, minimo + espacio, maximo - espacio);

    void Posicionar(Vector2 posicion)
    {
        Camera ui = canvasRaiz != null && canvasRaiz.renderMode != RenderMode.ScreenSpaceOverlay ? canvasRaiz.worldCamera : null;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)contenedor.parent, posicion, ui, out Vector3 mundo))
            contenedor.position = mundo;
    }

    void ReproducirAudioHover()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null || !audioSource.enabled || !audioSource.gameObject.activeInHierarchy) return;
        audioSource.Stop();
        audioSource.Play();
    }

    public void HideTooltip()
    {
        UIFadeSlideUtility.Hide(tooltipObject);
    }
}
