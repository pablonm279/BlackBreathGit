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
    private static readonly Color BordeTooltip = new Color32(112, 155, 167, 255);
    private static readonly Color FondoTooltip = new Color32(19, 36, 43, 255);
    private static readonly Color TextoTooltip = new Color32(222, 243, 246, 255);
    private readonly RectTransform raiz;
    private readonly Button[] tareas = new Button[5];
    private readonly Image[] placas = new Image[5];
    private readonly Image[] marcas = new Image[5];
    private readonly TextMeshProUGUI[] nombres = new TextMeshProUGUI[5];
    private readonly TextMeshProUGUI titulo, subtitulo, tituloDetalle, detalle, tituloExploracion, tituloEmboscada;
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
        raiz.sizeDelta = new Vector2(500, 620);
        var marco = Resources.Load<Texture2D>("Descanso/Marco");
        if (marco == null)
            VistaCampaniaUI.MarcoDeConsulta(raiz, true, true);
        else
            VistaCampaniaUI.Textura(raiz, marco, true);

        titulo = Etiqueta(raiz, "Título", 32, Cobre, 55, 30, 390, 39);
        subtitulo = Etiqueta(raiz, "Tarea civil", 19, Marfil, 74, 80, 352, 27, FontStyles.Italic);
        var salir = Boton(raiz, "Cerrar", 433, 38, 30, 28, cerrar);
        Etiqueta(salir.transform, "×", 21, Oro, 0, 0, 30, 28).text = "×";

        string[] recursos = { "actividad_recoleccionsuministros", "actividad_materiales", "actividad_feria", "actividad_cama", "actividad_guardia" };
        for (int i = 0; i < tareas.Length; i++)
        {
            int id = i + 1;
            var tarea = Boton(raiz, "Tarea civil " + id, 37 + 86 * i, 114, 82, 87, () => elegir(id));
            tareas[i] = tarea;
            placas[i] = tarea.GetComponent<Image>();
            var glifo = VistaCampaniaUI.Sólido(Rect(tarea.transform, "Símbolo", 18, 7, 46, 46), Marfil);
            glifo.sprite = Resources.Load<Sprite>("Imagenes/" + recursos[i]);
            glifo.color = Color.white;
            glifo.preserveAspect = true;
            nombres[i] = Etiqueta(tarea.transform, "Nombre", 14.5f, Marfil, 4, 54, 74, 28);
            marcas[i] = VistaCampaniaUI.Sólido(Rect(tarea.transform, "Selección", 5, 83, 72, 2), Oro);
        }

        var tarjeta = Rect(raiz, "Detalle de tarea", 36, 211, 428, 145);
        VistaCampaniaUI.MarcoDeConsulta(tarjeta, true);
        var campamento = Resources.Load<Texture2D>("Descanso/Campamento");
        if (campamento != null)
            VistaCampaniaUI.Textura(Rect(tarjeta, "Campamento", 5, 5, 418, 135), campamento);
        tituloDetalle = Etiqueta(tarjeta, "Tarea elegida", 24, Marfil, 13, 10, 393, 30, alineacion: TextAlignmentOptions.Left);
        detalle = Etiqueta(tarjeta, "Efectos", 17, Marfil, 14, 44, 398, 93, alineacion: TextAlignmentOptions.TopLeft);
        detalle.lineSpacing = 0;

        var predExploracion = Rect(raiz, "Exploración", 38, 369, 207, 80);
        var predEmboscada = Rect(raiz, "Emboscada", 255, 369, 207, 80);
        VistaCampaniaUI.MarcoDeConsulta(predExploracion, true);
        VistaCampaniaUI.MarcoDeConsulta(predEmboscada, true);
        tituloExploracion = Etiqueta(predExploracion, "Encabezado", 19, Marfil, 8, 7, 162, 25);
        tituloEmboscada = Etiqueta(predEmboscada, "Encabezado", 19, Marfil, 8, 7, 162, 25);
        exploracion = Etiqueta(predExploracion, "Probabilidad", 32, Verde, 13, 31, 181, 40);
        emboscada = Etiqueta(predEmboscada, "Probabilidad", 32, Cobre, 13, 31, 181, 40);

        filaTributos = (RectTransform)Boton(raiz, "Homenajes", 41, 461, 418, 43, abrirTributos).transform;
        ObituarioVisualDescanso.CrearVela(filaTributos, Resources.Load<Sprite>("Bitacora/VelaFuneraria"),
            Resources.Load<Sprite>("Bitacora/LlamaFuneraria"), new Vector2(-188, -4), 23);
        tributos = Etiqueta(filaTributos, "Pendientes y programados", 18, Oro, 43, 3, 336, 36, alineacion: TextAlignmentOptions.Left);
        Etiqueta(filaTributos, "Abrir", 20, Oro, 379, 3, 29, 36).text = "›";

        var pedir = Boton(raiz, "Pedir ayuda", 43, 530, 131, 35, abrirAyuda);
        var cuerno = Resources.Load<Texture2D>("Descanso/Cuerno");
        if (cuerno != null) VistaCampaniaUI.Textura(Rect(pedir.transform, "Cuerno", 8, 6, 23, 23), cuerno);
        ayuda = Etiqueta(pedir.transform, "Acción", 15, Marfil, 31, 0, 95, 35);
        var descansar = Boton(raiz, "Confirmar descanso", 187, 520, 270, 55, confirmarDescanso);
        var imagenConfirmar = descansar.GetComponent<Image>();
        var placaDescanso = Resources.Load<Sprite>("Imagenes/btndesc");
        if (placaDescanso != null)
        {
            imagenConfirmar.sprite = placaDescanso;
            imagenConfirmar.type = Image.Type.Simple;
        }
        confirmar = Etiqueta(descansar.transform, "Acción", 26, Marfil, 8, 0, 254, 55);

        panelAyuda = Rect(raiz, "Detalle de ayuda", 49, 238, 402, 276);
        VistaCampaniaUI.MarcoDeConsulta(panelAyuda, true, true);
        tituloAyuda = Etiqueta(panelAyuda, "Título", 24, Marfil, 18, 13, 319, 31);
        var salirAyuda = Boton(panelAyuda, "Cerrar ayuda", 348, 14, 31, 28, cerrarAyuda);
        Etiqueta(salirAyuda.transform, "×", 21, Oro, 0, 0, 31, 28).text = "×";
        misionesAyuda = Etiqueta(panelAyuda, "Disponibilidad", 18, Oro, 23, 52, 351, 28);
        contenidoAyuda = Etiqueta(panelAyuda, "Efectos", 18, Marfil, 27, 87, 347, 112);
        contenidoAyuda.lineSpacing = 0;
        cambiarAyuda = Boton(panelAyuda, "Alternar solicitud", 35, 215, 332, 37, cambiarSolicitud);
        accionAyuda = Etiqueta(cambiarAyuda.transform, "Acción", 17, Marfil, 5, 0, 322, 37);
        panelAyuda.gameObject.SetActive(false);

        tooltip = Rect(raiz, "Explicación", 36, 304, 361, 56);
        VistaCampaniaUI.Sólido(tooltip, BordeTooltip);
        var relleno = VistaCampaniaUI.Rect(tooltip, "Fondo opaco");
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = Vector2.one;
        relleno.offsetMin = new Vector2(3, 1);
        relleno.offsetMax = new Vector2(-1, -1);
        VistaCampaniaUI.Sólido(relleno, FondoTooltip);
        textoTooltip = Etiqueta(tooltip, "Texto", 18, TextoTooltip, 16, 7, 330, 42, alineacion: TextAlignmentOptions.MidlineLeft);
        textoTooltip.enableAutoSizing = false;
        textoTooltip.lineSpacing = 0;
        tooltip.gameObject.SetActive(false);
        Informacion(predExploracion, "Información de exploración", 174, 8, 36, 359,
            () => L("Chances de revelar nodos contiguos después del descanso.", "Chance to reveal adjacent nodes after resting.",
                "Chance de revelar pontos adjacentes após o descanso.", "休整后揭示相邻节点的概率。"));
        Informacion(predEmboscada, "Información de emboscada", 174, 8, 103, 359, () => explicacionEmboscada);
        EscucharTooltip(tareas[2], motivoFeria, 69, 268);
        EscucharTooltip(filaTributos.GetComponent<Button>(), () => L(
            "Por homenaje: 150 oro y 30 suministros. Alivia la Angustia. Cada homenaje programado suma 10 puntos al riesgo de emboscada si hay tirada.",
            "Each tribute costs 150 gold and 30 supplies, relieves grief and adds 10 percentage points to ambush risk when a roll applies.",
            "Cada tributo custa 150 de ouro e 30 suprimentos, alivia a angústia e soma 10 pontos ao risco se houver rolagem.",
            "每次悼念消耗150金币和30补给，缓解悲痛。若进行伏击判定，每次悼念增加10个百分点。"), 63, 452);
    }

    internal void Mostrar(bool visible)
    {
        raiz.gameObject.SetActive(visible);
        tooltip.gameObject.SetActive(false);
        panelAyuda.gameObject.SetActive(false);
    }

    public void Actualizar(int tarea, int horas, string descripcion, int chanceExplorar, int chanceEmboscada, string sinTirada,
        bool feriaBloqueada, int pendientes, int programados, bool solicitud)
    {
        titulo.text = L("DESCANSO", "REST", "DESCANSO", "休整");
        subtitulo.text = L("Seleccioná una tarea civil", "Select a civilian task", "Selecione uma tarefa civil", "选择平民任务");
        for (int i = 0; i < tareas.Length; i++)
        {
            nombres[i].text = NombreTarea(i + 1);
            placas[i].color = i + 1 == tarea ? new Color32(176, 193, 138, 255) : Color.white;
            nombres[i].color = i + 1 == tarea ? Oro : Marfil;
            marcas[i].enabled = i + 1 == tarea;
        }
        tareas[2].interactable = !feriaBloqueada;
        tituloDetalle.text = NombreTarea(tarea);
        string cuerpo = descripcion ?? "";
        int separador = cuerpo.IndexOf('\n');
        if (separador >= 0) cuerpo = cuerpo.Substring(separador + 1).TrimStart('\n');
        detalle.text = cuerpo.Replace("\n\n", "\n").Replace("#bb280d", "#DC8A65").Replace("#d8a205", "#E1BA68");
        tituloExploracion.text = L("Exploración", "Exploration", "Exploração", "探索");
        tituloEmboscada.text = L("Emboscada", "Ambush", "Emboscada", "伏击");
        exploracion.text = chanceExplorar + "%";
        emboscada.text = sinTirada == null ? chanceEmboscada + "%" : L("Sin tirada", "No roll", "Sem rolagem", "不判定");
        emboscada.color = sinTirada == null ? Cobre : Marfil;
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
        panelAyuda.gameObject.SetActive(visible);
        if (!visible) return;
        tituloAyuda.text = L("Misión de salvamento", "Rescue mission", "Missão de resgate", "救援任务");
        misionesAyuda.text = L($"Misiones disponibles: {disponibles}", $"Missions available: {disponibles}", $"Missões disponíveis: {disponibles}", $"可用任务：{disponibles}");
        contenidoAyuda.text = L("Usa una misión al completar el descanso. Se omite la tirada de emboscada.",
            "Uses one mission when the rest ends and skips the ambush roll.", "Usa uma missão ao fim do descanso e pula a rolagem de emboscada.",
            "休整结束时消耗一次救援任务，并跳过伏击判定。") + "\n\n" + recompensa;
        accionAyuda.text = solicitud ? L("Cancelar solicitud", "Cancel request", "Cancelar pedido", "取消请求")
            : L("Solicitar salvamento", "Request a rescue", "Solicitar resgate", "请求救援");
        cambiarAyuda.interactable = solicitud || disponibles > 0;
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
        var boton = Boton(padre, nombre, x, y, 25, 25, () => AbrirTooltip(texto, tx, ty));
        var circulo = Resources.Load<Texture2D>("Descanso/Info");
        if (circulo != null)
        {
            boton.targetGraphic.color = Color.clear;
            VistaCampaniaUI.Textura(Rect(boton.transform, "Círculo", 1, 1, 23, 23), circulo);
        }
        Etiqueta(boton.transform, "i", 16, Oro, 0, 0, 25, 25, FontStyles.Italic).text = "i";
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
        VistaCampaniaUI.MarcoDeConsulta(rect, true, true);
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = rect.GetComponent<Image>();
        var colores = boton.colors;
        colores.highlightedColor = colores.selectedColor = new Color32(246, 222, 177, 255);
        colores.pressedColor = new Color32(192, 169, 127, 255);
        boton.colors = colores;
        boton.onClick.AddListener(() => accion());
        return boton;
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
        return texto;
    }

    private static string L(string es, string en, string pt, string zh) => VistaCampaniaUI.L(es, en, pt, zh);
}
