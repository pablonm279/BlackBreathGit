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

    float Ancho=>amplia?820:520;
    bool amplia;
    TextMeshProUGUI relojProduccion;
    const float AltoFilaPaciente = 64f;
    const float AltoPacientes = 2 * AltoFilaPaciente + SeparacionFilas;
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
    SequitoPanelVisual.Mejora mejora;
    TextMeshProUGUI recursos;
    Image avance;
    Button pociones;
    Button unguentos;
    Sprite camillaLibre;
    Sprite camillaOcupada;
    internal static int Costo(CampaignManager cm) => (int)(30 + cm.sequitoCuranderosMejoraCuracion * 150);

    void OnEnable() => Actualizar();

    internal void PrepararVista(RectTransform panel)
    {
        if (vista != null)
            return;

        amplia=panel.rect.width>800 && !LibroUI.TutorialClasico;
        recursos = SequitoPanelVisual.Texto(panel, "SeqRecursos", "", 42, 142, 496, 29, 17, Marfil, TextAlignmentOptions.Center);
        if(amplia)recursos.gameObject.SetActive(false);
        vista = VistaCampaniaUI.Rect(panel, "Sala de Curanderos");
        SequitoPanelVisual.Colocar(vista, 0, amplia?136:SequitoPanelVisual.Inicio, Ancho, amplia?493:464);

        var sala = Seccion("Sala de tratamiento", amplia?150:124, 340);
        Mover(txtTratarHeridas.rectTransform, sala, 14, 5, 245, 40);
        Estilo(txtTratarHeridas, 26, Bronce, TextAlignmentOptions.MidlineLeft);
        disponibilidad = Etiqueta(sala, "Ocupación", amplia?551:251, 11, 255, 26, 16, Verde, TextAlignmentOptions.MidlineRight);

        var soporte = Rect(sala, "Fila de camillas", 14, 41, Ancho-28, 65);
        var filaCamillas = soporte.gameObject.AddComponent<HorizontalLayoutGroup>();
        filaCamillas.spacing = 8;
        filaCamillas.childAlignment = amplia?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
        filaCamillas.childControlWidth = filaCamillas.childControlHeight = false;
        filaCamillas.childForceExpandWidth = filaCamillas.childForceExpandHeight = false;
        camillaLibre = Resources.Load<Sprite>("Imagenes/camp_camilla_slot");
        camillaOcupada = Resources.Load<Sprite>("Imagenes/camp_camilla_slot_ocupada");
        for (int i = 0; i <= SistemaHeridasCampania.TierMaximoCuranderos; i++)
        {
            var casilla = Rect(soporte, "Camilla " + (i + 1), 0, 0, amplia?162:117, 62);
            var fondo = VistaCampaniaUI.Sólido(casilla, Color.black);
            var icono = VistaCampaniaUI.Sólido(Rect(casilla, "Camilla", amplia?5:20, amplia?3:-10, 77, amplia?56:63), Color.white);
            icono.preserveAspect = true;
            var estado = Etiqueta(casilla, "Estado", amplia?78:3, amplia?13:38, amplia?83:111, amplia?36:19, amplia?17:15, Marfil, TextAlignmentOptions.Center);
            camillas.Add((fondo, icono, estado));
        }

        ayudaCamillas = Etiqueta(sala, "Tratamiento", 14, 107, Ancho-28, 26, 15, TextoSecundario);
        VistaCampaniaUI.Sólido(Rect(sala, "División", 14, 134, Ancho-28, 1), new Color32(108, 91, 61, 145));
        tituloPacientes = Etiqueta(sala, "Pacientes", 14, 135, Ancho-28, 34, 21, Bronce);
        var viewport = Rect(sala, "Ventana de pacientes", 14, 169, Ancho-28, AltoPacientes);
        VistaCampaniaUI.Sólido(viewport, new Color32(0, 0, 0, 1), true);
        viewport.gameObject.AddComponent<RectMask2D>();
        lista = (RectTransform)contenedorUIPersonajes.transform;
        Mover(lista, viewport, 0, 0, Ancho-28, AltoPacientes);
        var grilla = lista.GetComponent<GridLayoutGroup>();
        grilla.cellSize = new Vector2(amplia?Ancho-28:242, AltoFilaPaciente);
        grilla.spacing = new Vector2(8, SeparacionFilas);
        grilla.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grilla.constraintCount = amplia?1:2;
        if(amplia){grilla.padding=new RectOffset();grilla.startAxis=GridLayoutGroup.Axis.Horizontal;grilla.startCorner=GridLayoutGroup.Corner.UpperLeft;}
        grilla.childAlignment = TextAnchor.UpperLeft;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = lista;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25;
        var fondoVacio = Rect(sala, "Sin pacientes", 14, 169, Ancho-28, AltoPacientes);
        VistaCampaniaUI.Sólido(fondoVacio, new Color32(21, 29, 25, 180));
        sinPacientes = Etiqueta(fondoVacio, "Lista vacía", 10, 0, Ancho-48, AltoPacientes, 19, TextoSecundario, TextAlignmentOptions.Center);
        fondoSinPacientes = fondoVacio.gameObject;
        ayudaLista = Etiqueta(sala, "Ayuda de pacientes", 14, 308, Ancho-28, 24, 14, TextoSecundario);

        var produccion = Seccion("Producción", 0, amplia?140:115);
        var carril = Rect(produccion, "Progreso", 14, amplia?91:104, Ancho-28, amplia?6:4);
        VistaCampaniaUI.Sólido(carril, new Color32(67, 68, 55, 255));
        avance = VistaCampaniaUI.Sólido(Rect(carril, "Tiempo elaborado", 0, 0, 0, 4), Verde);
        if(amplia){
            avance.sprite=LibroUI.Arte("AvanceVerde");avance.color=Color.white;
            relojProduccion=Etiqueta(produccion,"Horas",640,99,166,36,18,Marfil,TextAlignmentOptions.MidlineRight);
        }
        Etiqueta(produccion, "Producción", 14, 9, 237, 26, 21, Bronce).text = T("Producción", "Production", "Produção", "制作");
        tiempoProduccion = Etiqueta(produccion, "Tiempo restante", amplia?551:251, 9, 255, 26, 16, Marfil, TextAlignmentOptions.MidlineRight);
        pociones = Boton(produccion, "Pociones", 14, 40, amplia?390:242, amplia?42:35, () => ElegirProduccion(SistemaHeridasCampania.ModoProduccionPociones));
        unguentos = Boton(produccion, "Ungüentos", amplia?416:264, 40, amplia?390:242, amplia?42:35, () => ElegirProduccion(SistemaHeridasCampania.ModoProduccionUnguentos));
        pociones.GetComponentInChildren<TextMeshProUGUI>().text = T("Pociones de Curación", "Healing Potions", "Poções de Cura", "治疗药水");
        unguentos.GetComponentInChildren<TextMeshProUGUI>().text = T("Ungüentos Cicatrizantes", "Scar Salves", "Unguentos Cicatrizantes", "祛疤药膏");
        detalleProduccion = Etiqueta(produccion, "Detalle", 14, amplia?99:77, amplia?621:492, amplia?36:24, amplia?18:14, TextoSecundario);

        mejora = new SequitoPanelVisual.Mejora(panel, "btnMejorar",
            T("Carros de tratamiento", "Treatment wagons", "Carros de tratamento", "治疗马车"),
            SelloSequito.Tinta(2), MejorarCuracion);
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
        string ritmoCamilla = "x" + SistemaHeridasCampania.MultiplicadorCamilla(cm).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        ayudaCamillas.text = T($"Estabilización en {plazo} · Heridas: curación {ritmoCamilla}",
            $"Stabilization in {plazo} · Wounds heal {ritmoCamilla}",
            $"Estabilização em {plazo} · Feridas: cura {ritmoCamilla}", $"稳定需 {plazo} · 伤势痊愈 {ritmoCamilla}");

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
            : pacientes.Count > (amplia?2:4)
                ? T("Desplazá la lista para ver más pacientes.", "Scroll to see more patients.", "Role para ver mais pacientes.", "滚动查看其他伤员。")
                : !hayLugar
                    ? T("Todas las camillas están ocupadas.", "All stretchers are occupied.", "Todas as macas estão ocupadas.", "所有担架均已占用。")
                    : string.Empty;
        int cantidadFilas = amplia?pacientes.Count:Mathf.CeilToInt(pacientes.Count / 2f);
        lista.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(AltoPacientes, cantidadFilas * (AltoFilaPaciente + SeparacionFilas) - SeparacionFilas));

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
            fila.boton.targetGraphic.color = amplia?(enCamilla?new Color(.44f,.58f,.39f,.18f):new Color(0,0,0,.10f)):enCamilla ? new Color32(195, 223, 182, 255) : Color.white;
            fila.retrato.sprite = pers.spRetrato;
            FichaPersonajeCampania.AplicarFiltro(fila.retrato);
            FichaPersonajeCampania.AñadirHover(fila.boton.gameObject,pers);
            fila.retrato.enabled = pers.spRetrato != null;
            fila.nombre.text = pers.sNombre;

            var (estado, gravedad, color) = pers.GravedadHerida switch
            {
                GravedadHeridaCampania.Moribundo => (Estado.Moribundo, T("Moribundo", "Dying", "Moribundo", "濒死"), Aviso),
                GravedadHeridaCampania.Grave => (Estado.HeridaGrave, T("Herida grave", "Severe wound", "Ferida grave", "重伤"), Bronce),
                _ => (Estado.Herido, T("Herida leve", "Light wound", "Ferida leve", "轻伤"), TextoSecundario)
            };
            fila.estado.Representar(estado, pers);
            // Horas a la vista: Moribundo sin camilla = muere en; si no, curacion/estabilizacion al ritmo actual.
            float horasPaciente = pers.EstaMoribundo && !enCamilla
                ? pers.HorasLimiteMoribundo
                : SistemaHeridasCampania.HorasRealesRestantesHerida(pers);
            fila.gravedad.text = gravedad + " - " + SistemaHeridasCampania.Horas(horasPaciente);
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

        fila.retrato = VistaCampaniaUI.Sólido(Rect(rect, "Retrato", 9, 11, 42, 42), Color.white);
        fila.retrato.preserveAspect = true;
        fila.nombre = Etiqueta(rect, "Nombre", 56, 4, 144, 23, 17, Marfil);
        fila.nombre.richText = false;
        fila.gravedad = Etiqueta(rect, "Gravedad", 56, 21, 144, 22, 14, TextoSecundario);
        fila.accion = Etiqueta(rect, "Acción", 56, 37, 176, 22, 14, Verde);
        var estado = Rect(rect, "Herida", 202, 9, 27, 27);
        VistaCampaniaUI.Sólido(estado, Color.white);
        fila.estado = estado.gameObject.AddComponent<UIEstadoPersonajeCamp>();
        if(amplia){
            fondo.sprite=null;fondo.type=Image.Type.Simple;
            VistaCampaniaUI.Ubicar(fila.retrato.rectTransform,8,3,55,57);
            VistaCampaniaUI.Ubicar(fila.nombre.rectTransform,79,4,179,56);
            VistaCampaniaUI.Ubicar(estado,264,15,34,34);
            VistaCampaniaUI.Ubicar(fila.gravedad.rectTransform,309,4,245,56);
            VistaCampaniaUI.Ubicar(fila.accion.rectTransform,558,4,226,56);
            Estilo(fila.nombre,22,Marfil,TextAlignmentOptions.MidlineLeft);
            Estilo(fila.gravedad,18,TextoSecundario,TextAlignmentOptions.MidlineLeft);
            Estilo(fila.accion,18,Bronce,TextAlignmentOptions.MidlineRight);
        }
        return fila;
    }

    void ActualizarProduccion(CampaignManager cm)
    {
        bool haceUnguentos = cm.curanderosProduccionModo == SistemaHeridasCampania.ModoProduccionUnguentos;
        float faltan = Mathf.Max(0f, SistemaHeridasCampania.HorasPeriodoProduccion(cm) - cm.curanderosProduccionHoras);
        float periodo = SistemaHeridasCampania.HorasPeriodoProduccion(cm);
        avance.rectTransform.sizeDelta = new Vector2((Ancho-28) * Mathf.Clamp01(1 - faltan / Mathf.Max(1, periodo)), amplia?6:4);
        if(relojProduccion)relojProduccion.text=SistemaHeridasCampania.Horas(cm.curanderosProduccionHoras)+" / "+SistemaHeridasCampania.Horas(periodo);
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
        recursos.text = SequitoPanelVisual.Recursos(cm.GetOroActuales(), cm.GetMaterialesActuales());

        bool hayHerboristas = cm.scMenuSequito.TieneSequito(5) && cm.scSequitoHerboristas != null;
        string extra = hayHerboristas
            ? " +" + (3 + 3 * cm.scSequitoHerboristas.vecesEnClaro) + TRADU.i.Traducir("% por Herboristas")
            : "";
        string descripcion =
            T($"Bonificación global de curación: +{bonus:0}%", $"Global healing bonus: +{bonus:0}%",
                $"Bônus global de cura: +{bonus:0}%", $"全局治疗加成：+{bonus:0}%") + extra;
        if (maximo)
            descripcion += "\n" + T("Cuatro camillas instaladas. Los carros ya ofrecen la máxima velocidad de producción.",
                "Four stretchers installed. The wagons now produce at full speed.",
                "Quatro macas instaladas. Os carros produzem na velocidade máxima.", "已配备四副担架，制作速度达到上限。");
        else descripcion += "\n" +
            T("Por nivel: +5% curación (también en camilla), +1 camilla, -6 h de estabilización, producción más rápida.",
                "Per tier: +5% healing (stretchers too), +1 stretcher, -6 h stabilization, faster production.",
                "Por nível: +5% de cura (também na maca), +1 maca, -6 h de estabilização, produção mais rápida.",
                "每级：治疗 +5%（担架同样生效），担架 +1，稳定时间 -6 小时，制作更快。");
        mejora.Actualizar(tier, SistemaHeridasCampania.TierMaximoCuranderos, Costo(cm), cm.GetMaterialesActuales(), descripcion,
            cm.MejoraSequitoEncargada(CampaignManager.MejoraCuranderos));
    }

    public void MejorarCuracion()
    {
        CampaignManager cm = CampaignManager.Instance;
        if (!cm) return;
        if (!LibroUI.TutorialClasico)
        {
            cm.AlternarMejoraSequito(CampaignManager.MejoraCuranderos);
            Actualizar();
            return;
        }
        int valormejora = Costo(cm);
        if (cm.GetMaterialesActuales() >= valormejora &&
            SistemaHeridasCampania.TierCuranderos(cm) < SistemaHeridasCampania.TierMaximoCuranderos)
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
        return SequitoPanelVisual.Banda(vista, nombre, 0, y, Ancho, alto, SelloSequito.Tinta(2));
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
        rect.gameObject.SetActive(true);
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
        TipografiaInterfaz.Asignar(texto,tamaño>=21?TipografiaInterfaz.Nombre:TipografiaInterfaz.Detalle);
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
        SequitoPanelVisual.EstiloBoton(boton, false);
    }

    void MarcarProduccion(Button boton, bool activa)
    {
        if(amplia){
            var imagen=boton.targetGraphic as Image;
            imagen.sprite=activa?LibroUI.Arte("Encargo"):null;
            imagen.type=Image.Type.Simple;
            imagen.color=activa?Color.white:new Color(.04f,.03f,.02f,.34f);
            var rotulo=boton.GetComponentInChildren<TextMeshProUGUI>(true);
            if(rotulo){
                rotulo.color=activa?LibroUI.Oro:LibroUI.Marfil;
                rotulo.fontSizeMax=20;
                var marca=boton.transform.Find("En curso");
                if(!marca){
                    marca=LibroUI.Caja(boton.transform,"En curso",16,17,8,8);
                    marca.localRotation=Quaternion.Euler(0,0,45);
                    var punto=marca.gameObject.AddComponent<Image>();
                    punto.color=LibroUI.Oro;punto.raycastTarget=false;
                }
                marca.gameObject.SetActive(activa);
                rotulo.margin=new Vector4(23,0,23,0);
                TipografiaInterfaz.Asignar(rotulo,TipografiaInterfaz.Datos);
            }
            return;
        }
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
