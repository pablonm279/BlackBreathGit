using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Estado = UIEstadoPersonajeCamp.TipoEstadoCampania;
using static BitacoraTextos;

public class SequitoCuranderos : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI txtDescMejoraCuracion;
    [SerializeField] TextMeshProUGUI txtTierCuracion;
    [SerializeField] TextMeshProUGUI txtCostoMejoraCuracion;
    [SerializeField] GameObject btnMejorarCuracion;
    [SerializeField] TextMeshProUGUI txtTratarHeridas;

    public GameObject contenedorUIPersonajes;

    const float Ancho = 520f;
    const float AltoFilaPaciente = 56f;
    const float SeparacionFilas = 8f;

    static readonly Color Bronce = new Color32(217, 185, 130, 255);
    static readonly Color Marfil = new Color32(235, 225, 203, 255);
    static readonly Color TextoSecundario = new Color32(187, 187, 170, 255);
    static readonly Color Verde = new Color32(178, 206, 167, 255);
    static readonly Color Aviso = new Color32(237, 155, 128, 255);

    readonly List<(Image fondo, Image dibujo, TextMeshProUGUI etiqueta)> camillas = new();
    readonly List<FilaPaciente> filas = new();
    RectTransform vista;
    RectTransform lista;
    TextMeshProUGUI disponibilidad;
    TextMeshProUGUI ayudaCamillas;
    TextMeshProUGUI tituloPacientes;
    TextMeshProUGUI sinPacientes;
    GameObject fondoSinPacientes;
    TextMeshProUGUI ayudaLista;
    TextMeshProUGUI tiempoProduccion;
    TextMeshProUGUI detalleProduccion;
    TextMeshProUGUI etiquetaMejora;
    Button mejorar;
    Button pociones;
    Button unguentos;
    Sprite camillaLibre;
    Sprite camillaOcupada;
    int valormejora;

    void OnEnable() => Actualizar();

    internal void PrepararVista(RectTransform panel)
    {
        if (vista != null)
            return;

        var extras = panel.Find("Extras");
        if (extras != null)
            extras.gameObject.SetActive(false);
        var carpa = panel.Find("Image");
        if (carpa != null)
            carpa.gameObject.SetActive(false);

        vista = VistaCampaniaUI.Rect(panel, "Sala de Curanderos");
        SequitoPanelVisual.Colocar(vista, 0, 170f, Ancho, 608f);

        var sala = Seccion("Sala de tratamiento", 0, 340);
        Mover(txtTratarHeridas.rectTransform, sala, 14, 5, 245, 40);
        Estilo(txtTratarHeridas, 26, Bronce, TextAlignmentOptions.MidlineLeft);
        disponibilidad = Etiqueta(sala, "Ocupación", 251, 11, 255, 26, 16, Verde, TextAlignmentOptions.MidlineRight);

        var soporte = Rect(sala, "Fila de camillas", 14, 46, 492, 65);
        var filaCamillas = soporte.gameObject.AddComponent<HorizontalLayoutGroup>();
        filaCamillas.spacing = 8;
        filaCamillas.childAlignment = TextAnchor.MiddleCenter;
        filaCamillas.childControlWidth = filaCamillas.childControlHeight = false;
        filaCamillas.childForceExpandWidth = filaCamillas.childForceExpandHeight = false;
        camillaLibre = Resources.Load<Sprite>("Imagenes/camp_camilla_slot");
        camillaOcupada = Resources.Load<Sprite>("Imagenes/camp_camilla_slot_ocupada");
        for (int i = 0; i <= SistemaHeridasCampania.TierMaximoCuranderos; i++)
        {
            var casilla = Rect(soporte, "Camilla " + (i + 1), 0, 0, 117, 62);
            var fondo = VistaCampaniaUI.Sólido(casilla, Color.black);
            var icono = VistaCampaniaUI.Sólido(Rect(casilla, "Camilla", 20, -10, 77, 63), Color.white);
            icono.preserveAspect = true;
            var estado = Etiqueta(casilla, "Estado", 3, 38, 111, 19, 15, Marfil, TextAlignmentOptions.Center);
            camillas.Add((fondo, icono, estado));
        }

        ayudaCamillas = Etiqueta(sala, "Tratamiento", 14, 118, 492, 28, 15, TextoSecundario);
        VistaCampaniaUI.Sólido(Rect(sala, "División", 14, 150, 492, 1), new Color32(108, 91, 61, 145));
        tituloPacientes = Etiqueta(sala, "Pacientes", 14, 151, 492, 34, 21, Bronce);
        var viewport = Rect(sala, "Ventana de pacientes", 14, 185, 492, 120);
        VistaCampaniaUI.Sólido(viewport, new Color32(0, 0, 0, 1), true);
        viewport.gameObject.AddComponent<RectMask2D>();
        lista = (RectTransform)contenedorUIPersonajes.transform;
        Mover(lista, viewport, 0, 0, 492, 120);
        var grilla = lista.GetComponent<GridLayoutGroup>();
        grilla.cellSize = new Vector2(242, AltoFilaPaciente);
        grilla.spacing = new Vector2(8, SeparacionFilas);
        grilla.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grilla.constraintCount = 2;
        grilla.childAlignment = TextAnchor.UpperLeft;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = lista;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25;
        var fondoVacio = Rect(sala, "Sin pacientes", 14, 185, 492, 120);
        VistaCampaniaUI.Sólido(fondoVacio, new Color32(21, 29, 25, 180));
        sinPacientes = Etiqueta(fondoVacio, "Lista vacía", 10, 0, 472, 120, 19, TextoSecundario, TextAlignmentOptions.Center);
        fondoSinPacientes = fondoVacio.gameObject;
        ayudaLista = Etiqueta(sala, "Ayuda de pacientes", 14, 308, 492, 24, 14, TextoSecundario);

        var produccion = Seccion("Producción", 352, 109);
        Etiqueta(produccion, "Producción", 14, 9, 237, 26, 21, Bronce).text = T("Producción", "Production", "Produção", "制作");
        tiempoProduccion = Etiqueta(produccion, "Tiempo restante", 251, 9, 255, 26, 16, Marfil, TextAlignmentOptions.MidlineRight);
        pociones = Boton(produccion, "Pociones", 14, 40, 242, 35, () => ElegirProduccion(SistemaHeridasCampania.ModoProduccionPociones));
        unguentos = Boton(produccion, "Ungüentos", 264, 40, 242, 35, () => ElegirProduccion(SistemaHeridasCampania.ModoProduccionUnguentos));
        pociones.GetComponentInChildren<TextMeshProUGUI>().text = T("Pociones de Curación", "Healing Potions", "Poções de Cura", "治疗药水");
        unguentos.GetComponentInChildren<TextMeshProUGUI>().text = T("Ungüentos Cicatrizantes", "Scar Salves", "Unguentos Cicatrizantes", "祛疤药膏");
        detalleProduccion = Etiqueta(produccion, "Detalle", 14, 77, 492, 24, 14, TextoSecundario);

        var mejoras = Seccion("Carros de tratamiento", 473, 135);
        Etiqueta(mejoras, "Carros de tratamiento", 14, 9, 352, 26, 21, Bronce).text =
            T("Carros de Tratamiento", "Treatment Wagons", "Carros de Tratamento", "治疗马车");
        Mover(txtDescMejoraCuracion.rectTransform, mejoras, 14, 41, 341, 84);
        Estilo(txtDescMejoraCuracion, 16, TextoSecundario, TextAlignmentOptions.TopLeft);
        Mover(txtTierCuracion.rectTransform, mejoras, 366, 12, 140, 22);
        Estilo(txtTierCuracion, 16, Bronce, TextAlignmentOptions.Center);
        Mover(txtCostoMejoraCuracion.rectTransform, mejoras, 366, 91, 140, 24);
        Estilo(txtCostoMejoraCuracion, 15, Marfil, TextAlignmentOptions.Center);
        mejorar = btnMejorarCuracion.GetComponent<Button>();
        var rectMejora = (RectTransform)btnMejorarCuracion.transform;
        Mover(rectMejora, mejoras, 366, 48, 140, 37);
        ConfigurarBoton(mejorar);
        etiquetaMejora = rectMejora.GetComponentInChildren<TextMeshProUGUI>(true);
        Mover(etiquetaMejora.rectTransform, rectMejora, 4, 0, 132, 37);
        Estilo(etiquetaMejora, 16, Marfil, TextAlignmentOptions.Center);
        Actualizar();
    }

    public void Actualizar()
    {
        CampaignManager cm = CampaignManager.Instance;
        if (vista == null || cm == null || cm.scMenuPersonajes == null)
            return;

        int capacidad = SistemaHeridasCampania.CapacidadCamillas(cm);
        int ocupadas = SistemaHeridasCampania.CamillasOcupadas(cm);
        bool hayLugar = ocupadas < capacidad;
        txtTratarHeridas.text = T("Camillas", "Stretchers", "Macas", "担架");
        disponibilidad.text = T($"{ocupadas}/{capacidad} ocupadas", $"{ocupadas}/{capacidad} occupied",
            $"{ocupadas}/{capacidad} ocupadas", $"{ocupadas}/{capacidad} 已占用");
        disponibilidad.color = hayLugar ? Verde : Aviso;

        for (int i = 0; i < camillas.Count; i++)
        {
            var (fondo, dibujo, etiqueta) = camillas[i];
            fondo.gameObject.SetActive(i < capacidad);
            bool ocupada = i < ocupadas;
            dibujo.sprite = ocupada ? camillaOcupada : camillaLibre;
            dibujo.enabled = dibujo.sprite != null;
            fondo.color = ocupada ? new Color32(53, 47, 36, 235) : new Color32(30, 43, 36, 235);
            etiqueta.color = ocupada ? Bronce : Verde;
            etiqueta.text = ocupada ? T("Ocupada", "Occupied", "Ocupada", "已占用") : T("Libre", "Free", "Livre", "空闲");
        }

        string plazo = SistemaHeridasCampania.Horas(SistemaHeridasCampania.HorasEstabilizacion(cm));
        ayudaCamillas.text = T($"Estabilización en {plazo} · Heridas leves y graves sanan el doble de rápido",
            $"Stabilization in {plazo} · Light and severe wounds heal twice as fast",
            $"Estabilização em {plazo} · Feridas leves e graves saram duas vezes mais rápido", $"稳定需 {plazo} · 轻伤和重伤恢复速度翻倍");

        var pacientes = cm.scMenuPersonajes.listaPersonajes
            .Where(pers => pers != null && !pers.Camp_Muerto && pers.GravedadHerida != GravedadHeridaCampania.Ninguna)
            .OrderByDescending(pers => pers.EstaEnCamilla).ThenByDescending(pers => pers.GravedadHerida).ToList();
        ActualizarPacientes(pacientes, hayLugar);
        ActualizarProduccion(cm);
        ActualizarMejora(cm);
    }

    void ActualizarPacientes(List<Personaje> pacientes, bool hayLugar)
    {
        bool vacio = pacientes.Count == 0;
        tituloPacientes.text = T("Pacientes", "Patients", "Pacientes", "伤员") + (vacio ? "" : $"  ·  {pacientes.Count}");
        sinPacientes.text = T("No hay pacientes que atender.", "There are no patients to treat.",
            "Não há pacientes para tratar.", "暂时没有伤员。");
        fondoSinPacientes.SetActive(vacio);
        lista.gameObject.SetActive(!vacio);
        ayudaLista.text = vacio
            ? string.Empty
            : pacientes.Count > 4
                ? T("Desplazá la lista para ver más pacientes.", "Scroll to see more patients.", "Role para ver mais pacientes.", "滚动查看其他伤员。")
                : !hayLugar
                    ? T("Todas las camillas están ocupadas.", "All stretchers are occupied.", "Todas as macas estão ocupadas.", "所有担架均已占用。")
                    : string.Empty;
        int cantidadFilas = Mathf.CeilToInt(pacientes.Count / 2f);
        lista.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(120f, cantidadFilas * (AltoFilaPaciente + SeparacionFilas) - SeparacionFilas));

        for (int i = 0; i < pacientes.Count; i++)
        {
            if (i == filas.Count)
                filas.Add(CrearPaciente());
            var fila = filas[i];
            Personaje pers = pacientes[i];
            bool enCamilla = pers.EstaEnCamilla;
            fila.personaje = pers;
            fila.boton.gameObject.SetActive(true);
            fila.boton.interactable = enCamilla || hayLugar;
            fila.boton.targetGraphic.color = enCamilla ? new Color32(195, 223, 182, 255) : Color.white;
            fila.retrato.sprite = pers.spRetrato;
            fila.retrato.enabled = pers.spRetrato != null;
            fila.nombre.text = pers.sNombre;

            var (estado, gravedad, color) = pers.GravedadHerida switch
            {
                GravedadHeridaCampania.Moribundo => (Estado.Moribundo, T("Moribundo", "Dying", "Moribundo", "濒死"), Aviso),
                GravedadHeridaCampania.Grave => (Estado.HeridaGrave, T("Herida grave", "Severe wound", "Ferida grave", "重伤"), Bronce),
                _ => (Estado.Herido, T("Herida leve", "Light wound", "Ferida leve", "轻伤"), TextoSecundario)
            };
            fila.estado.Representar(estado, pers);
            fila.gravedad.text = gravedad;
            fila.gravedad.color = color;
            fila.accion.color = enCamilla ? Verde : hayLugar ? Marfil : TextoSecundario;
            fila.accion.text = enCamilla
                ? T("En camilla · Levantar", "On stretcher · Remove", "Na maca · Retirar", "在担架上 · 撤下")
                : hayLugar
                    ? T("Asignar camilla", "Assign stretcher", "Colocar na maca", "安排担架")
                    : T("Sin camilla libre", "No free stretcher", "Sem maca livre", "没有空闲担架");
        }

        for (int i = pacientes.Count; i < filas.Count; i++)
            filas[i].boton.gameObject.SetActive(false);
    }

    FilaPaciente CrearPaciente()
    {
        var rect = VistaCampaniaUI.Rect(lista, "Paciente");
        var fondo = VistaCampaniaUI.Sólido(rect, Color.white, true);
        var fila = new FilaPaciente();
        fila.boton = rect.gameObject.AddComponent<Button>();
        fila.boton.targetGraphic = fondo;
        ConfigurarBoton(fila.boton);
        fila.boton.onClick.AddListener(() => TratarHerida(fila.personaje));

        fila.retrato = VistaCampaniaUI.Sólido(Rect(rect, "Retrato", 7, 7, 42, 42), Color.white);
        fila.retrato.preserveAspect = true;
        fila.nombre = Etiqueta(rect, "Nombre", 56, 1, 144, 25, 17, Marfil);
        fila.nombre.richText = false;
        fila.gravedad = Etiqueta(rect, "Gravedad", 56, 18, 144, 23, 14, TextoSecundario);
        fila.accion = Etiqueta(rect, "Acción", 56, 33, 178, 23, 14, Verde);
        var estado = Rect(rect, "Herida", 203, 5, 30, 30);
        VistaCampaniaUI.Sólido(estado, Color.white);
        fila.estado = estado.gameObject.AddComponent<UIEstadoPersonajeCamp>();
        return fila;
    }

    void ActualizarProduccion(CampaignManager cm)
    {
        bool haceUnguentos = cm.curanderosProduccionModo == SistemaHeridasCampania.ModoProduccionUnguentos;
        float faltan = Mathf.Max(0f, SistemaHeridasCampania.HorasPeriodoProduccion(cm) - cm.curanderosProduccionHoras);
        string horas = SistemaHeridasCampania.Horas(faltan);
        tiempoProduccion.text = T($"Faltan {horas}", $"{horas} remaining", $"Faltam {horas}", $"剩余 {horas}");
        MarcarProduccion(pociones, !haceUnguentos);
        MarcarProduccion(unguentos, haceUnguentos);
        int chance = Mathf.RoundToInt(SistemaHeridasCampania.ChancePocionModerada(cm) * 100f);
        detalleProduccion.text = haceUnguentos
            ? T("En producción · Quita una cicatriz", "In production · Removes one scar", "Em produção · Remove uma cicatriz", "制作中 · 移除一道伤疤")
            : T($"En producción · {chance}% de probabilidad de una poción mediana",
                $"In production · {chance}% chance of a medium potion", $"Em produção · {chance}% de chance de uma poção média", $"制作中 · {chance}% 概率获得中型药水");
    }

    void ActualizarMejora(CampaignManager cm)
    {
        int tier = SistemaHeridasCampania.TierCuranderos(cm);
        float bonus = cm.sequitoCuranderosMejoraCuracion * 100f;
        bool maximo = tier >= SistemaHeridasCampania.TierMaximoCuranderos;
        txtTierCuracion.text = T($"Nivel {tier}", $"Tier {tier}", $"Nível {tier}", $"等级 {tier}");
        valormejora = (int)(30 + cm.sequitoCuranderosMejoraCuracion * 150);
        bool alcanza = cm.GetMaterialesActuales() >= valormejora;
        mejorar.interactable = !maximo && alcanza;
        etiquetaMejora.text = maximo
            ? T("Nivel máximo", "Max tier", "Nível máximo", "已满级")
            : T("Mejorar", "Upgrade", "Melhorar", "升级");
        txtCostoMejoraCuracion.text = maximo ? "" : valormejora + TRADU.i.Traducir(" Materiales");
        txtCostoMejoraCuracion.color = alcanza ? Bronce : Aviso;

        bool hayHerboristas = cm.scMenuSequito.TieneSequito(5) && cm.scSequitoHerboristas != null;
        string extra = hayHerboristas
            ? " +" + (3 + 3 * cm.scSequitoHerboristas.vecesEnClaro) + TRADU.i.Traducir("% por Herboristas")
            : "";
        txtDescMejoraCuracion.text =
            T($"Bonificación global de curación: +{bonus:0}%", $"Global healing bonus: +{bonus:0}%",
                $"Bônus global de cura: +{bonus:0}%", $"全局治疗加成：+{bonus:0}%") + extra + "\n" +
            T("Cada nivel suma 5% de curación y 1 camilla, acorta la estabilización en 6 h y acelera la producción.",
                "Each tier adds 5% healing and 1 stretcher, cuts stabilization by 6 h, and speeds up production.",
                "Cada nível soma 5% de cura e 1 maca, reduz a estabilização em 6 h e acelera a produção.",
                "每级增加 5% 治疗和 1 副担架，缩短 6 小时稳定时间并加快制作。");
    }

    public void MejorarCuracion()
    {
        CampaignManager cm = CampaignManager.Instance;
        if (cm.GetMaterialesActuales() >= valormejora && cm.sequitoCuranderosMejoraCuracion < 0.30f)
        {
            cm.CambiarMaterialesActuales(-valormejora);
            cm.sequitoCuranderosMejoraCuracion += 0.05f;
            Actualizar();
        }
    }

    public void TratarHerida(Personaje pers)
    {
        CampaignManager cm = CampaignManager.Instance;
        string mensaje = SistemaHeridasCampania.AlternarCamilla(pers, cm);
        if (!string.IsNullOrEmpty(mensaje))
            cm.EscribirLog(mensaje);
        cm.RefrescarBarraPersonajesCampania(true);
        Actualizar();
    }

    public void AlternarProduccion()
    {
        CampaignManager cm = CampaignManager.Instance;
        ElegirProduccion(cm.curanderosProduccionModo == SistemaHeridasCampania.ModoProduccionUnguentos
            ? SistemaHeridasCampania.ModoProduccionPociones
            : SistemaHeridasCampania.ModoProduccionUnguentos);
    }

    void ElegirProduccion(int modo)
    {
        CampaignManager cm = CampaignManager.Instance;
        cm.curanderosProduccionModo = modo;
        Actualizar();
    }

    RectTransform Seccion(string nombre, float y, float alto)
    {
        var rect = Rect(vista, nombre, 0, y, Ancho, alto);
        VistaCampaniaUI.Sólido(rect, new Color32(16, 22, 19, 224));
        VistaCampaniaUI.Sólido(Rect(rect, "Borde superior", 0, 0, Ancho, 1), new Color32(143, 114, 70, 202));
        return rect;
    }

    static RectTransform Rect(Transform padre, string nombre, float x, float y, float ancho, float alto)
    {
        var rect = VistaCampaniaUI.Rect(padre, nombre);
        VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
        return rect;
    }

    static void Mover(RectTransform rect, RectTransform padre, float x, float y, float ancho, float alto)
    {
        rect.SetParent(padre, false);
        rect.localScale = Vector3.one;
        VistaCampaniaUI.Ubicar(rect, x, y, ancho, alto);
    }

    static TextMeshProUGUI Etiqueta(RectTransform padre, string nombre, float x, float y, float ancho, float alto,
        float tamaño, Color color, TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft)
    {
        var texto = VistaCampaniaUI.Texto(padre, nombre, tamaño, color, alineacion);
        VistaCampaniaUI.Ubicar(texto.rectTransform, x, y, ancho, alto);
        Estilo(texto, tamaño, color, alineacion);
        return texto;
    }

    static void Estilo(TextMeshProUGUI texto, float tamaño, Color color, TextAlignmentOptions alineacion)
    {
        texto.enableAutoSizing = true;
        texto.fontSizeMin = Mathf.Max(11, tamaño - 4);
        texto.fontSizeMax = tamaño;
        texto.fontSize = tamaño;
        texto.color = color;
        texto.alignment = alineacion;
        texto.margin = Vector4.zero;
        texto.lineSpacing = 0;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.raycastTarget = false;
    }

    static Button Boton(RectTransform padre, string nombre, float x, float y, float ancho, float alto,
        UnityEngine.Events.UnityAction pulsar)
    {
        var rect = Rect(padre, nombre, x, y, ancho, alto);
        var imagen = VistaCampaniaUI.Sólido(rect, Color.white, true);
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        ConfigurarBoton(boton);
        Etiqueta(rect, "Etiqueta", 8, 0, ancho - 16, alto, 16, Marfil, TextAlignmentOptions.Center);
        boton.onClick.AddListener(pulsar);
        return boton;
    }

    static void ConfigurarBoton(Button boton)
    {
        SequitoPanelVisual.AplicarArteBoton((Image)boton.targetGraphic);
        var colores = boton.colors;
        colores.normalColor = new Color32(211, 207, 197, 255);
        colores.highlightedColor = colores.selectedColor = Color.white;
        colores.pressedColor = new Color32(164, 155, 133, 255);
        colores.disabledColor = new Color32(152, 148, 138, 255);
        boton.colors = colores;
    }

    static void MarcarProduccion(Button boton, bool activa)
    {
        boton.targetGraphic.color = activa ? new Color32(207, 229, 192, 255) : new Color32(181, 174, 158, 255);
        boton.GetComponentInChildren<TextMeshProUGUI>().fontStyle = activa ? FontStyles.Bold : FontStyles.Normal;
    }

    sealed class FilaPaciente
    {
        internal Button boton;
        internal Image retrato;
        internal UIEstadoPersonajeCamp estado;
        internal TextMeshProUGUI nombre;
        internal TextMeshProUGUI gravedad;
        internal TextMeshProUGUI accion;
        internal Personaje personaje;
    }
}
