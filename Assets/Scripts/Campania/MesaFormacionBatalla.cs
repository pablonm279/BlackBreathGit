using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal sealed class MesaFormacionBatalla
{
    internal sealed class Datos
    {
        internal string titulo, faccion, reconocimiento, aviso, requisito;
        internal int cupo;
        internal int clima, zona, encuentro;
        internal bool subterraneo;
        internal Sprite iconoClima;
        internal bool larga, puedeComenzar;
        internal List<Personaje> formacion, reservas;
        internal List<RefuerzoAliadoCaravanaOrdenItem> refuerzos;
    }

    static readonly Color Cobre = new Color32(208, 102, 73, 255);
    static readonly Color Tenue = new Color32(178, 161, 139, 255);
    static readonly Color Linea = new Color32(158, 125, 83, 178);
    static Sprite iconoMiliciano;
    static Sprite superficieVida;
    static Texture2D marcoRetrato;
    static Texture2D fondoOriginal;
    static TMP_FontAsset fuenteTitulo;
    static readonly Color RojoOriginal = new Color32(209, 78, 29, 255);
    const float InicioReservas = 380f;
    const float AnchoReservas = 684f;
    readonly RectTransform raiz;
    readonly MenuBatallas menu;
    readonly btnPersonaje plantillaRetrato;
    readonly List<CanvasGroup> grupos = new List<CanvasGroup>();
    readonly List<(float alpha, bool interactable, bool raycasts)> valores = new List<(float, bool, bool)>();
    RectTransform panel;
    ScrollRect cola;
    Button comenzar;
    float ultimaPosicionCola;
    bool visible;

    internal MesaFormacionBatalla(MenuBatallas menu, params GameObject[] antiguos)
    {
        this.menu = menu;
        plantillaRetrato = menu.prefabBtnPersonaje != null ? menu.prefabBtnPersonaje.GetComponent<btnPersonaje>() : null;
        raiz = Rect(menu.transform, "Mesa de formación");
        raiz.anchorMin = raiz.anchorMax = raiz.pivot = Vector2.one * .5f;
        raiz.gameObject.SetActive(false);
        foreach (GameObject antiguo in antiguos)
        {
            if (antiguo == null) continue;
            if (!antiguo.TryGetComponent(out CanvasGroup grupo))
                grupo = antiguo.AddComponent<CanvasGroup>();
            if (grupos.Contains(grupo)) continue;
            grupos.Add(grupo);
            valores.Add((grupo.alpha, grupo.interactable, grupo.blocksRaycasts));
        }
    }

    internal void Visibilidad(bool activa)
    {
        if (visible == activa) return;
        visible = activa;
        raiz.gameObject.SetActive(activa);
        if (!activa) ReiniciarDesplazamiento();
        for (int i = 0; i < grupos.Count; i++)
        {
            var grupo = grupos[i];
            if (grupo == null) continue;
            var valor = valores[i];
            grupo.alpha = activa ? 0f : valor.alpha;
            grupo.interactable = !activa && valor.interactable;
            grupo.blocksRaycasts = !activa && valor.raycasts;
        }
    }

    internal void ReiniciarDesplazamiento()
    {
        ultimaPosicionCola = 0f;
        if (cola != null) cola.horizontalNormalizedPosition = 0f;
    }

    internal void DeshabilitarComienzo()
    {
        if (comenzar != null) comenzar.interactable = false;
    }

    internal void Dibujar(Datos datos)
    {
        if (cola != null) ultimaPosicionCola = cola.horizontalNormalizedPosition;
        cola = null;
        if (panel != null)
        {
            panel.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(panel.gameObject);
        }

        const float ancho = 1550f;
        const float alto = 1030f;
        raiz.sizeDelta = new Vector2(ancho, alto);
        raiz.anchoredPosition = new Vector2(0f, -37.5f);
        var canvas = raiz.GetComponentInParent<Canvas>();
        float escala = datos.larga ? .70f : .65f;
        if (canvas != null && canvas.rootCanvas.transform is RectTransform area && area.rect.width > 64f && area.rect.height > 100f)
            escala = Mathf.Min(escala, (area.rect.width - 64f) / ancho, (area.rect.height - 100f) / alto);
        raiz.localScale = Vector3.one * escala;
        panel = Rect(raiz, datos.larga ? "Preparación extendida" : "Preparación");
        Ubicar(panel, 0f, 0f, ancho, alto);
        if (fondoOriginal == null) fondoOriginal = Resources.Load<Texture2D>("Imagenes/BATALLAFONDO");
        if (fondoOriginal != null) Textura(panel, fondoOriginal, true);
        else MarcoDeConsulta(panel, sobrio: true, raycast: true);
        string titulo = datos.titulo;
        if (titulo == L("Batalla", "Battle", "Batalha", "战斗"))
            titulo = L("¡Batalla!", "Battle!", "Batalha!", "战斗！");
        var textoTitulo = Rótulo(panel, "Título", titulo, 190, 130, 1170, 80, 66, RojoOriginal,
            alineación: TextAlignmentOptions.Center);
        if (fuenteTitulo == null) fuenteTitulo = Resources.Load<TMP_FontAsset>("Fuentes/Cinzel/CinzelDecorative-Regular SDF");
        if (fuenteTitulo != null && (TRADU.i == null || TRADU.i.nIdioma != TRADU.IdiomaChinoSimplificado))
        {
            textoTitulo.font = fuenteTitulo;
            textoTitulo.fontSharedMaterial = fuenteTitulo.material;
        }
        string faccion = datos.faccion;
        if (!string.IsNullOrEmpty(faccion) && faccion != L("Atacantes desconocidos", "Unknown attackers", "Atacantes desconhecidos", "袭击者未知"))
            faccion = L("Facción enemiga: ", "Enemy faction: ", "Facção inimiga: ", "敌方势力：") + faccion;
        Rótulo(panel, "Facción", faccion, 175, 240, 1200, 52, 35, Bronce, FontStyles.Bold, TextAlignmentOptions.Center);
        Rótulo(panel, "Formación", L("Formación inicial", "Starting formation", "Formação inicial", "初始阵容"),
            102, 329, 1050, 44, 34, Bronce, FontStyles.Bold);
        Rótulo(panel, "Cupo", $"{datos.formacion.Count}/{datos.cupo}", 1301, 329, 145, 44, 34, Marfil,
            FontStyles.Bold, TextAlignmentOptions.MidlineRight);
        float anchoTarjeta = (1344f - (datos.cupo - 1) * 19) / datos.cupo;
        for (int i = 0; i < datos.cupo; i++)
        {
            var personaje = i < datos.formacion.Count ? datos.formacion[i] : null;
            TarjetaInicial(personaje, 102f + i * (anchoTarjeta + 19), anchoTarjeta);
        }
        DibujarInformación(datos);
        Rótulo(panel, "Reservas", datos.larga ? L("Refuerzos aliados", "Allied reinforcements", "Reforços aliados", "友军增援")
            : L("Reservas", "Reserves", "Reservas", "后备"),
            InicioReservas, 631, AnchoReservas, 42, 35, Bronce, FontStyles.Bold, TextAlignmentOptions.Center);
        if (datos.larga)
        {
            Rótulo(panel, "Uso de la cola",
                L("Arrastrá para ordenar la llegada · Usá − para excluir y + para reincorporar",
                    "Drag to set arrival order · Use − to exclude and + to bring back",
                    "Arraste para ordenar a chegada · Use − para excluir e + para reincluir", "拖动调整入场顺序 · − 排除，+ 恢复"),
                InicioReservas, 698, AnchoReservas, 32, 26, Tenue, alineación: TextAlignmentOptions.Center);
            DibujarRefuerzos(datos.refuerzos);
        }
        else
            DibujarReservas(datos.reservas);

        var requisito = Rótulo(panel, "Requisito", datos.requisito, 1093, 694, 360, 68, 24, Tenue,
            alineación: TextAlignmentOptions.Center);
        requisito.textWrappingMode = TextWrappingModes.Normal;
        var boton = Rect(panel, "Comenzar");
        Ubicar(boton, 1104, 815, 347, 99);
        comenzar = Enlazar(boton.gameObject, Sólido(boton, new Color(.39f, .24f, .12f, .14f), true), menu.ComenzarBatalla);
        ColorBlock colores = comenzar.colors;
        colores.disabledColor = new Color(.5f, .48f, .45f, .4f);
        comenzar.colors = colores;
        Rótulo(comenzar.transform, "Etiqueta", L("Comenzar batalla", "Start battle", "Iniciar batalha", "开始战斗"),
            14, 0, 319, 99, 34, datos.puedeComenzar ? Marfil : Tenue, FontStyles.Bold, TextAlignmentOptions.Center);
        comenzar.interactable = datos.puedeComenzar;
        if (cola != null)
        {
            Canvas.ForceUpdateCanvases();
            cola.horizontalNormalizedPosition = ultimaPosicionCola;
        }
    }

    void DibujarInformación(Datos datos)
    {
        DibujarClima(datos);
        if (!string.IsNullOrEmpty(datos.reconocimiento))
        {
            var reconocimiento = Rótulo(panel, "Reconocimiento", datos.reconocimiento.Replace("  ·  ", "\n"),
                88, 768, 236, 79, 25, Marfil, alineación: TextAlignmentOptions.Center);
            reconocimiento.textWrappingMode = TextWrappingModes.Normal;
        }
        if (!string.IsNullOrEmpty(datos.aviso))
        {
            var aviso = Rótulo(panel, "Aviso", datos.aviso, 88, 852, 236, 96, 24, Cobre,
                alineación: TextAlignmentOptions.Center);
            aviso.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    void DibujarClima(Datos datos)
    {
        string nombre = NombreClima(datos.clima, datos.subterraneo);
        string efectos = EfectosClima(datos);
        Rótulo(panel, "Rótulo de clima", L("Clima", "Weather", "Clima", "天气"), 91, 645, 231, 35, 28,
            Bronce, FontStyles.Bold, TextAlignmentOptions.Center);
        RectTransform widget = Rect(panel, "Clima");
        Ubicar(widget, 88, 680, 236, 70);
        MarcoDeConsulta(widget, sobrio: true, raycast: true);
        Sprite sprite = datos.subterraneo ? NodoVisualRework.ObtenerSpriteMarcadorCampania(Nodo.CodigoMarcadorEntradaSubterranea)
            : datos.iconoClima ?? Resources.Load<Sprite>("Imagenes/" + RecursoClima(datos.clima));
        if (sprite != null)
        {
            RectTransform icono = Rect(widget, "Icono");
            Ubicar(icono, 10, 10, 50, 50);
            var imagen = Sólido(icono, Color.white);
            imagen.sprite = sprite;
            imagen.preserveAspect = true;
        }
        var etiqueta = Rótulo(widget, "Condición", nombre, sprite != null ? 66 : 12, 2,
            sprite != null ? 158 : 212, 66, 24, Marfil, FontStyles.Bold,
            sprite != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        etiqueta.textWrappingMode = TextWrappingModes.Normal;

        TextMeshProUGUI cuerpo = null;
        var hover = widget.gameObject.AddComponent<HoverVistaCampania>();
        hover.Configurar(vista => vista.Mostrar(widget, new Vector2(380, 152), 1f, false, tooltip =>
        {
            MarcoDeConsulta(tooltip, sobrio: true);
            Rótulo(tooltip, "Título", nombre, 19, 10, 342, 31, 23, Marfil, FontStyles.Bold);
            Regla(tooltip, 19, 44, 342);
            cuerpo = Texto(tooltip, "Efectos en batalla", 17, Marfil);
            cuerpo.lineSpacing = 0f;
            cuerpo.textWrappingMode = TextWrappingModes.Normal;
            cuerpo.overflowMode = TextOverflowModes.Overflow;
            cuerpo.text = efectos;
            Ubicar(cuerpo.rectTransform, 19, 53, 342, 160);
        }, _ =>
        {
            float alto = Mathf.Ceil(cuerpo.GetPreferredValues(efectos, 342, 0).y) + 4f;
            Ubicar(cuerpo.rectTransform, 19, 53, 342, alto);
            return 69f + alto;
        }), resaltado => widget.GetComponent<Image>().color = resaltado ? new Color(1f, .93f, .78f) : Color.white);
    }

    static string RecursoClima(int clima) => clima switch
    {
        2 => "clima_calor", 3 => "clima_lluvia", 4 => "clima_nieve", 5 => "clima_niebla",
        8 or 9 => "clima_normal, nedukazal", 10 => "clima_tormenta_nieve", _ => "clima_soleado"
    };

    static string NombreClima(int clima, bool subterraneo) => subterraneo
        ? L("Subterráneo", "Underground", "Subterrâneo", "地下")
        : clima switch
        {
            2 => L("Calor", "Heat", "Calor", "炎热"),
            3 => L("Lluvia", "Rain", "Chuva", "降雨"),
            4 => L("Nieve", "Snow", "Neve", "降雪"),
            5 => L("Niebla", "Fog", "Neblina", "浓雾"),
            6 => L("Almas danzantes", "Dancing souls", "Almas dançantes", "舞动灵魂"),
            7 => L("Aurora boreal", "Northern lights", "Aurora boreal", "北极光"),
            8 => L("Oscuridad", "Darkness", "Escuridão", "黑暗"),
            9 => L("Masacre", "Massacre", "Massacre", "屠杀"),
            10 => L("Tormenta de nieve", "Snowstorm", "Tempestade de neve", "暴风雪"),
            _ => L("Despejado", "Clear", "Céu limpo", "晴朗")
        };

    static string EfectosClima(Datos datos)
    {
        string sinEfectos = L("Sin modificadores de clima en combate.", "No weather modifiers in battle.",
            "Sem modificadores climáticos em combate.", "战斗中没有天气修正。");
        string niebla = L("Los ataques a distancia sufren −1 al Ataque.", "Ranged attacks suffer −1 Attack.",
            "Ataques à distância sofrem −1 de Ataque.", "远程攻击获得 −1 攻击。");
        string frio = L("Frío: −1 Agilidad, −3 resistencia al hielo y +2 al fuego. Las unidades adaptadas al frío son inmunes.",
            "Cold: −1 Agility, −3 Ice Resistance and +2 Fire Resistance. Cold-adapted units are immune.",
            "Frio: −1 Agilidade, −3 resistência ao gelo e +2 ao fogo. Unidades adaptadas ao frio são imunes.",
            "寒冷：敏捷 −1，冰抗 −3，火抗 +2。适应严寒的单位免疫。");
        string efectos;
        if (datos.subterraneo)
        {
            efectos = datos.clima == 5 ? niebla : sinEfectos;
        }
        else
        {
            efectos = datos.clima switch
            {
                2 => L("Acalorado: todas las unidades ganan +2 resistencia al hielo y pierden un 3 % de su resistencia al fuego.",
                    "Heated: all units gain +2 Ice Resistance and lose 3% of their Fire Resistance.",
                    "Calor: todas as unidades ganham +2 resistência ao gelo e perdem 3% da resistência ao fogo.",
                    "炎热：所有单位冰抗 +2，火抗降低 3%。"),
                3 => L("Mojado: todas las unidades tienen −2 resistencia al hielo, −4 al rayo y +3 al fuego.",
                    "Wet: all units have −2 Ice Resistance, −4 Lightning Resistance and +3 Fire Resistance.",
                    "Molhado: todas as unidades têm −2 resistência ao gelo, −4 ao raio e +3 ao fogo.",
                    "潮湿：所有单位冰抗 −2，雷抗 −4，火抗 +3。"),
                4 => frio,
                5 => niebla,
                10 => L("Todas las unidades sufren −2 TS de Reflejos y −2 al Ataque a distancia.",
                    "All units suffer −2 Reflex Save and −2 Attack on ranged attacks.",
                    "Todas as unidades sofrem −2 no TR de Reflexos e −2 no Ataque à distância.",
                    "所有单位反射豁免 −2，远程攻击 −2。") + "\n" + frio,
                _ => sinEfectos
            };
        }
        if (datos.clima == 9 && datos.zona == 3)
            efectos = L("Las unidades Zúrkil, si aparecen, amplían su rango crítico en 2 y ganan un 20 % de daño crítico adicional.",
                "Any Zarkil units gain 2 critical range and 20% more bonus critical damage.",
                "Unidades Zarkil, se aparecerem, ganham 2 de faixa crítica e 20% a mais de dano crítico adicional.",
                "若出现祖尔基尔单位，其暴击范围增加 2 点，额外暴击伤害增加 20%。");
        if (datos.zona == EscarchaUtil.ZonaPasoVientoHeladoId && EscarchaUtil.EsClimaEscarcha(datos.clima)
            && datos.encuentro != 60 && datos.encuentro != 700 && datos.encuentro != 701)
        {
            bool tormenta = datos.clima == EscarchaUtil.ClimaTormentaNieve;
            string rango = tormenta ? $"{EscarchaUtil.PicosTormentaMin}–{EscarchaUtil.PicosTormentaMax}"
                : $"{EscarchaUtil.PicosNieveMin}–{EscarchaUtil.PicosNieveMax}";
            efectos += "\n" + L($"Pueden aparecer {rango} picos de escarcha.", $"{rango} frost spikes may appear.",
                $"Podem surgir {rango} espinhos de gelo.", $"可能出现 {rango} 个冰刺。");
        }
        return efectos;
    }

    void TarjetaInicial(Personaje personaje, float x, float ancho)
    {
        RectTransform tarjeta = Rect(panel, personaje != null ? personaje.sNombre : "Espacio libre");
        Ubicar(tarjeta, x, 387, ancho, 174);
        MarcoDeConsulta(tarjeta, sobrio: true);
        Image borde = tarjeta.GetComponent<Image>();
        borde.color = personaje != null ? new Color(.96f, .90f, .81f) : new Color(.57f, .55f, .50f);
        if (personaje == null)
        {
            Retrato(tarjeta, null, 14, 13, 119, 146, true);
            Rótulo(tarjeta, "Vacante", L("Espacio libre", "Open slot", "Espaço livre", "空位"),
                144, 32, ancho - 161, 100, 29, Tenue, alineación: TextAlignmentOptions.Center);
            return;
        }
        Enlazar(tarjeta.gameObject, borde, () => menu.Seleccionar(personaje));
        Retrato(tarjeta, personaje.spRetrato, 14, 13, 119, 146, false, personaje);
        Rótulo(tarjeta, "Nombre", personaje.sNombre, 145, 20, ancho - 162, 38, 34, Marfil, FontStyles.Bold);
        Estados(tarjeta, personaje, 145f, 66f, ancho - 162f, 61f);
        Rótulo(tarjeta, "Vida", TextoVida(personaje), 145f, 130f, ancho - 162f, 27f, 23, Marfil);
    }

    void DibujarReservas(List<Personaje> reservas)
    {
        RectTransform fila = FilaScrollable(706f, 227f, reservas.Count, 230f);
        for (int i = 0; i < reservas.Count; i++)
        {
            Personaje persona = reservas[i];
            var tarjeta = TarjetaReserva(fila, i, 230f, 174f, persona.sNombre, persona.spRetrato, persona, null, "");
            Button boton = Enlazar(tarjeta.gameObject, tarjeta.GetComponent<Image>(), () => menu.Seleccionar(persona));
            boton.interactable = !persona.EstaIncapacitadoPorHeridas();
        }
    }

    void DibujarRefuerzos(List<RefuerzoAliadoCaravanaOrdenItem> refuerzos)
    {
        if (refuerzos.Count == 0)
        {
            Rótulo(panel, "Sin refuerzos", L("No hay reservas disponibles.", "No reserves available.", "Sem reservas disponíveis.", "没有可用的后备。"),
                InicioReservas, 763, AnchoReservas, 56, 29, Tenue, alineación: TextAlignmentOptions.Center);
            return;
        }
        const float paso = 230f;
        RectTransform fila = FilaScrollable(741, 216, refuerzos.Count, paso);
        int puesto = 0;
        for (int i = 0; i < refuerzos.Count; i++)
        {
            RefuerzoAliadoCaravanaOrdenItem refuerzo = refuerzos[i];
            bool excluido = menu.RefuerzoExcluido(refuerzo.id);
            string orden = excluido ? L("Excluido", "Excluded", "Excluído", "已排除")
                : refuerzo.PuedeReforzar ? (++puesto).ToString("00") : L("Guardia inicial", "Starting guard", "Guarda inicial", "初始守卫");
            Sprite retrato = refuerzo.EsUnidadPrefab && refuerzo.esMiliciano ? ObtenerIconoMiliciano() : refuerzo.retrato;
            if (retrato == null) retrato = refuerzo.retrato;
            var tarjeta = TarjetaReserva(fila, i, paso, 189f, refuerzo.nombreVisible, retrato, refuerzo.personaje, refuerzo, orden);
            Image fondo = tarjeta.GetComponent<Image>();
            fondo.raycastTarget = true;
            if (excluido) fondo.color = new Color(.56f, .54f, .52f);
            var toggle = Boton(tarjeta, excluido ? "Reincorporar" : "Excluir", 170, 138, 39, 37,
                () => menu.AlternarRefuerzoExcluido(refuerzo.id));
            Rótulo(toggle.transform, "Etiqueta", excluido ? "+" : "−", 0, 0, 38, 37, 28, Marfil, FontStyles.Bold, TextAlignmentOptions.Center);
            if (refuerzo.EsPersonaje && !excluido)
            {
                var sumar = Boton(tarjeta, "Pasar a formación", 82, 138, 82, 37, () => menu.Seleccionar(refuerzo.personaje));
                Rótulo(sumar.transform, "Etiqueta", L("Formación", "Formation", "Formação", "入阵"),
                    3, 0, 76, 37, 19, Marfil, alineación: TextAlignmentOptions.Center);
            }
            if (!excluido && refuerzo.PuedeReforzar) ConectarArrastre(tarjeta, fila, refuerzos, i, paso);
        }
    }

    RectTransform FilaScrollable(float y, float alto, int cantidad, float paso)
    {
        RectTransform zona = Rect(panel, "Fila desplazable");
        Ubicar(zona, InicioReservas, y, AnchoReservas, alto);
        float anchoContenido = Mathf.Max(AnchoReservas, cantidad * paso - 10);
        cola = zona.gameObject.AddComponent<ScrollRect>();
        cola.vertical = false;
        cola.horizontal = true;
        cola.movementType = ScrollRect.MovementType.Clamped;
        cola.scrollSensitivity = 55f;
        RectTransform ventana = Rect(zona, "Área visible");
        ventana.anchorMin = Vector2.zero;
        ventana.anchorMax = Vector2.one;
        ventana.offsetMin = new Vector2(0, anchoContenido > AnchoReservas ? 17f : 0f);
        ventana.offsetMax = Vector2.zero;
        ventana.gameObject.AddComponent<RectMask2D>();
        Sólido(ventana, Color.clear, true);
        RectTransform fila = Rect(ventana, "Tarjetas");
        Ubicar(fila, 0, 0, anchoContenido, alto - ventana.offsetMin.y);
        cola.viewport = ventana;
        cola.content = fila;
        if (anchoContenido > AnchoReservas)
        {
            RectTransform barra = Rect(zona, "Desplazamiento horizontal");
            barra.anchorMin = Vector2.zero;
            barra.anchorMax = Vector2.right;
            barra.pivot = Vector2.zero;
            barra.sizeDelta = new Vector2(0, 10f);
            Sólido(barra, new Color32(37, 31, 26, 255), true);
            var deslizador = barra.gameObject.AddComponent<Scrollbar>();
            RectTransform asa = Rect(barra, "Control");
            asa.anchorMax = Vector2.one;
            asa.offsetMin = asa.offsetMax = Vector2.zero;
            deslizador.handleRect = asa;
            deslizador.targetGraphic = Sólido(asa, Bronce);
            cola.horizontalScrollbar = deslizador;
        }
        return fila;
    }

    RectTransform TarjetaReserva(RectTransform padre, int i, float paso, float alto, string nombre, Sprite retrato,
        Personaje persona, RefuerzoAliadoCaravanaOrdenItem refuerzo, string orden)
    {
        RectTransform tarjeta = Rect(padre, nombre);
        Ubicar(tarjeta, i * paso, 0, paso - 10, alto);
        MarcoDeConsulta(tarjeta, sobrio: true);
        float yRetrato = refuerzo != null ? 39 : 25;
        if (refuerzo != null)
            Rótulo(tarjeta, "Orden", orden, 13, 7, 192, 27, 21, Bronce, FontStyles.Bold);
        Retrato(tarjeta, retrato, 10, yRetrato, 69, 112, refuerzo != null && refuerzo.esMiliciano, persona);
        Rótulo(tarjeta, "Nombre", nombre, 85, yRetrato, paso - 109, 33, 28, Marfil, FontStyles.Bold);
        if (persona != null)
        {
            float yVida = yRetrato + 35;
            Rótulo(tarjeta, "Vida", TextoVida(persona), 85, yVida, 108, 27, 23, Marfil);
            Estados(tarjeta, persona, 85, yVida + 27, paso - 109, refuerzo != null ? 36f : 55f);
        }
        return tarjeta;
    }

    void ConectarArrastre(RectTransform tarjeta, RectTransform fila, List<RefuerzoAliadoCaravanaOrdenItem> lista, int indice, float paso)
    {
        string id = lista[indice].id;
        var trigger = tarjeta.gameObject.AddComponent<EventTrigger>();
        var grupo = tarjeta.gameObject.AddComponent<CanvasGroup>();
        Image marca = Sólido(Rect(fila, "Destino de refuerzo"), Bronce);
        marca.gameObject.SetActive(false);
        int destino = indice;
        string antesDe = id;
        void Actualizar(PointerEventData ev)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(cola.viewport, ev.position, ev.pressEventCamera)
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(fila, ev.position, ev.pressEventCamera, out Vector2 punto))
            {
                destino = indice;
                antesDe = id;
                marca.gameObject.SetActive(false);
                return;
            }
            destino = Mathf.Clamp(Mathf.FloorToInt((punto.x + paso * .5f) / paso), 0, lista.Count);
            antesDe = destino < lista.Count ? lista[destino].id : null;
            marca.gameObject.SetActive(true);
            Ubicar(marca.rectTransform, Mathf.Clamp(destino * paso - 5, 0, fila.rect.width - 3), 7, 3, tarjeta.rect.height - 14);
        }
        AgregarEvento(trigger, EventTriggerType.BeginDrag, ev =>
        {
            tarjeta.GetComponentInChildren<HoverVistaCampania>()?.Ocultar();
            grupo.alpha = .55f;
            Actualizar(ev);
        });
        AgregarEvento(trigger, EventTriggerType.Drag, Actualizar);
        AgregarEvento(trigger, EventTriggerType.EndDrag, ev =>
        {
            Actualizar(ev);
            grupo.alpha = 1f;
            marca.gameObject.SetActive(false);
            if (destino != indice && destino != indice + 1)
                menu.MoverRefuerzoAntes(id, antesDe);
        });
        AgregarEvento(trigger, EventTriggerType.Scroll, ev => cola.OnScroll(ev));
    }

    static void AgregarEvento(EventTrigger trigger, EventTriggerType tipo, Action<PointerEventData> acción)
    {
        var entrada = new EventTrigger.Entry { eventID = tipo };
        entrada.callback.AddListener(ev => acción((PointerEventData)ev));
        trigger.triggers.Add(entrada);
    }

    internal static Sprite ObtenerIconoMiliciano()
    {
        if (iconoMiliciano == null)
        {
            var tex = Resources.Load<Texture2D>("RetratoMilicianoMesa");
            if (tex != null)
            {
                iconoMiliciano = Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height), Vector2.one * .5f);
                iconoMiliciano.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return iconoMiliciano;
    }

    void Retrato(Transform padre, Sprite sprite, float x, float y, float ancho, float alto, bool insignia,
        Personaje personaje = null)
    {
        if (marcoRetrato == null) marcoRetrato = Resources.Load<Texture2D>("Imagenes/UINueva/borde_retratos");
        RectTransform retrato = Rect(padre, "Retrato");
        Ubicar(retrato, x + 4, y + 4, ancho - 8, alto - 8);
        Color color = insignia ? new Color(.82f, .79f, .74f) : Color.white;
        Image imagen = Sólido(retrato, sprite != null ? color : new Color32(25, 24, 22, 255), personaje != null);
        imagen.sprite = sprite;
        imagen.preserveAspect = true;
        if (personaje != null)
        {
            VidaSobreRetrato(retrato, personaje);
            FichaPersonajeCampania.AñadirHover(retrato.gameObject, personaje);
        }
        if (marcoRetrato != null)
        {
            RectTransform marco = Rect(padre, "Marco de retrato");
            Ubicar(marco, x, y, ancho, alto);
            var marcoImagen = Textura(marco, marcoRetrato);
            if (insignia) marcoImagen.color = new Color(.78f, .75f, .70f);
        }
    }

    void VidaSobreRetrato(RectTransform retrato, Personaje personaje)
    {
        Image original = plantillaRetrato != null ? plantillaRetrato.vidaRepresenta : null;
        if (superficieVida == null) superficieVida = Resources.Load<Sprite>("Imagenes/Cuadro_bar");
        RectTransform superficie = Rect(retrato, "Vida sobre retrato");
        superficie.anchorMin = Vector2.zero;
        superficie.anchorMax = Vector2.one;
        superficie.offsetMin = superficie.offsetMax = Vector2.zero;
        Color rojo = original != null ? original.color : new Color32(72, 4, 4, 110);
        var relleno = Sólido(superficie, rojo);
        relleno.sprite = original != null && original.sprite != null ? original.sprite : superficieVida;
        relleno.type = Image.Type.Filled;
        relleno.fillMethod = Image.FillMethod.Vertical;
        relleno.fillClockwise = original == null || original.fillClockwise;
        btnPersonaje.AplicarRellenoVida(relleno, personaje, rojo,
            original != null ? original.fillOrigin : (int)Image.OriginVertical.Bottom);
    }

    void Estados(RectTransform tarjeta, Personaje personaje, float x, float y, float ancho, float alto)
    {
        GameObject prefab = plantillaRetrato != null ? plantillaRetrato.ObtenerPrefabEstadoCampania() : null;
        if (prefab == null) return;
        var estados = new List<UIEstadoPersonajeCamp.TipoEstadoCampania>(
            btnPersonaje.ObtenerEstadosCampania(personaje, incluirFatigaDeCombate: true));
        if (estados.Count == 0) return;

        const float hueco = 4f;
        float ladoFila = Mathf.Min(36f, (ancho - hueco * (estados.Count - 1)) / estados.Count);
        int filas = ladoFila >= 23f ? 1 : 2;
        int columnas = Mathf.CeilToInt(estados.Count / (float)filas);
        float lado = Mathf.Min(36f, (ancho - hueco * (columnas - 1)) / columnas, (alto - hueco * (filas - 1)) / filas);
        RectTransform grupo = Rect(tarjeta, "Estados");
        Ubicar(grupo, x, y, ancho, alto);
        for (int i = 0; i < estados.Count; i++)
        {
            var icono = UnityEngine.Object.Instantiate(prefab, grupo, false);
            var rect = (RectTransform)icono.transform;
            rect.localScale = Vector3.one;
            Ubicar(rect, (i % columnas) * (lado + hueco), (i / columnas) * (lado + hueco), lado, lado);
            icono.GetComponent<UIEstadoPersonajeCamp>().Representar(estados[i], personaje);
        }
    }

    static string TextoVida(Personaje persona)
    {
        float máxima = Mathf.Max(1f, persona.ObtenerVidaMaximaConFuerza());
        float actual = Mathf.Clamp(persona.ObtenerVidaActualConFuerza(), 0f, máxima);
        return $"{Mathf.RoundToInt(actual)}/{Mathf.RoundToInt(máxima)}";
    }

    static void Regla(Transform padre, float x, float y, float ancho, float alto = 1)
    {
        var rect = Rect(padre, "Separador");
        Ubicar(rect, x, y, ancho, alto);
        Sólido(rect, Linea);
    }

    static TextMeshProUGUI Rótulo(Transform padre, string nombre, string contenido,
        float x, float y, float ancho, float alto, float tamaño, Color color, FontStyles estilo = FontStyles.Normal,
        TextAlignmentOptions alineación = TextAlignmentOptions.MidlineLeft)
    {
        var texto = Texto(padre, nombre, tamaño, color, alineación, estilo);
        Ubicar(texto.rectTransform, x, y, ancho, alto);
        texto.text = contenido;
        texto.richText = false;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        AjustarTexto(texto, tamaño * .72f, tamaño);
        texto.overflowMode = TextOverflowModes.Ellipsis;
        return texto;
    }

    static Button Boton(Transform padre, string nombre, float x, float y, float ancho, float alto, Action acción)
    {
        RectTransform rect = Rect(padre, nombre);
        Ubicar(rect, x, y, ancho, alto);
        MarcoDeConsulta(rect, sobrio: true);
        return Enlazar(rect.gameObject, rect.GetComponent<Image>(), acción);
    }

    static Button Enlazar(GameObject objeto, Graphic destino, Action acción)
    {
        destino.raycastTarget = true;
        var botón = objeto.AddComponent<Button>();
        botón.targetGraphic = destino;
        var colores = botón.colors;
        colores.highlightedColor = new Color(1f, .93f, .79f);
        colores.disabledColor = new Color(.5f, .48f, .45f);
        botón.colors = colores;
        botón.onClick.AddListener(() => acción());
        return botón;
    }
}
