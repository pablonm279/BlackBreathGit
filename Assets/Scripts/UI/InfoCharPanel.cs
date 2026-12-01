using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel de informacion de unidad en batalla (aliados y enemigos), armado por codigo.
// UIInfoChar decide QUE unidad se muestra (hover / fijada); este panel solo la dibuja.
// - Pegado al borde de la pantalla (enemigos a la derecha, aliados a la izquierda) y escalado para que entre entero.
// - Enemigos: respeta el nivel de conocimiento del Bestiario (lo no estudiado se ve como "?") y tiene un boton
//   que abre el Bestiario en su pagina. En el tutorial se muestra todo, como antes.
// - Modo compacto / extendido con la tecla Y, el mismo modo que las descripciones de habilidades.
public class InfoCharPanel : MonoBehaviour
{
    private const float Ancho = 340f;
    private const float MargenBorde = 14f;
    private const float MargenSuperior = 78f;
    private const float ReservaInferior = 250f; // barra de habilidades

    private const int RellenoPanel = 16;
    private const int TamanoEstadoCompacto = 40;
    private const int TamanoEstadoExtendido = 34;
    private static readonly Color ColorFondo = new Color32(21, 19, 18, 255);
    private static readonly Color ColorTexto = ArteInfoBatalla.Marfil;
    private static readonly Color ColorTenue = new Color(0.66f, 0.61f, 0.54f, 1f);
    private static readonly Color ColorSeccion = new Color(0.85f, 0.70f, 0.42f, 1f);
    private static readonly Color ColorEnemigo = new Color(0.66f, 0.16f, 0.14f, 1f);
    private static readonly Color ColorAliado = new Color(0.20f, 0.42f, 0.66f, 1f);
    private static readonly Color ColorVida = new Color32(58, 112, 36, 255);
    private static readonly Color ColorVidaFondo = new Color(0.17f, 0.08f, 0.07f, 1f);
    private static readonly Color ColorBuff = new Color(0.50f, 0.85f, 0.45f, 1f);
    private static readonly Color ColorDebuff = new Color(0.95f, 0.45f, 0.40f, 1f);
    private static readonly Color ColorNeutro = new Color(0.62f, 0.75f, 0.92f, 1f);

    private const string RutaIconos = "Imagenes/RecursosSprites/IconosTextoCombate/Iconos/";
    private const string IconoIniciativa = "iniciativa";
    private static readonly string[] IconosResistencia =
        { "dano_fuego", "dano_hielo", "dano_rayo", "dano_acido", "dano_arcano", "dano_necro", "dano_divino" };

    private UIInfoChar info;
    private RectTransform raiz;
    private RectTransform contenido;
    private TMP_FontAsset fuente;
    private Unidad unidad;
    private bool esEnemigo;
    private bool ladoDerecho;
    private bool compactoMostrado;

    public static InfoCharPanel Crear(UIInfoChar info, Transform canvas)
    {
        var go = new GameObject("InfoCharPanel", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        var panel = go.AddComponent<InfoCharPanel>();
        panel.info = info;
        panel.Construir();
        go.SetActive(false);
        return panel;
    }

    private static bool Compacto => ModoDescripcionHabilidad.Compacto;
    private static bool EnTutorial => Hotkeys.TutorialBattle || Hotkeys.TutorialCampaign;
    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    // ------------------------------------------------------------------ ciclo

    public void Mostrar(Unidad nueva, bool enemigo)
    {
        unidad = nueva;
        esEnemigo = enemigo;
        if (unidad == null)
        {
            Ocultar();
            return;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refrescar();
    }

    public void Ocultar()
    {
        unidad = null;
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        if (info == null || !info.gameObject.activeInHierarchy || unidad == null)
        {
            Ocultar();
            return;
        }

        if (LadoDerechoDeseado() != ladoDerecho)
            Ubicar();

        // Y alterna compacto / extendido (mismo modo que las descripciones de habilidades).
        if (ModoDescripcionHabilidad.Activo && !EntradaTextoUI.BloquearAtajos && !Hotkeys.Capturing
            && !TerminoHoverDetector.HayDescripcionConModo() && Input.GetKeyDown(ModoDescripcionHabilidad.Tecla))
        {
            ModoDescripcionHabilidad.Alternar();
        }

        if (compactoMostrado != Compacto)
            Refrescar();
    }

    public void Refrescar()
    {
        if (unidad == null || contenido == null)
            return;

        compactoMostrado = Compacto;
        // Destroy es diferido: se saca del panel antes para que no se acumule si se refresca varias veces en un frame.
        for (int i = contenido.childCount - 1; i >= 0; i--)
        {
            GameObject viejo = contenido.GetChild(i).gameObject;
            viejo.SetActive(false);
            viejo.transform.SetParent(null, false);
            Destroy(viejo);
        }

        int nivel = NivelConocimiento();
        ConstruirCabecera(nivel);
        ConstruirVida();
        ConstruirEstadisticas(nivel);
        ConstruirResistencias(nivel);
        ConstruirEfectos();
        if (esEnemigo)
            ConstruirExtrasEnemigo(nivel);
        ConstruirPista();

        Ubicar();
    }

    // ------------------------------------------------------------------ datos

    // 4 = todo visible. Aliados y tutorial: siempre 4.
    private int NivelConocimiento()
    {
        if (!esEnemigo || EnTutorial)
            return BestiarioReglas.NivelMaximo;
        string id = BitacoraArchivo.ObtenerId(unidad);
        if (BestiarioReglas.DebugTodosAl100 && BestiarioCatalogo.Cargar()?.Buscar(id) != null)
            return BestiarioReglas.NivelMaximo;
        int muertes = BitacoraArchivo.Bestiario.TryGetValue(id ?? string.Empty, out BestiarioRegistroSaveData registro)
            ? registro.muertes : 0;
        return Mathf.Max(1, BestiarioReglas.ObtenerNivel(muertes));
    }

    private string Desconocido(int nivelRequerido, int nivel, string valor) => nivel >= nivelRequerido ? valor : "?";

    // ------------------------------------------------------------------ secciones

    private void ConstruirCabecera(int nivel)
    {
        var fila = Fila(contenido, 76, 12);

        var marco = Imagen("Retrato", fila, esEnemigo ? ColorEnemigo : ColorAliado);
        Fijo(marco.rectTransform, 76, 76);
        Sprite marcoRetrato = ArteInfoBatalla.Sprite("retrato", 10);
        if (marcoRetrato != null)
        {
            marco.sprite = marcoRetrato;
            marco.type = Image.Type.Sliced;
        }
        var retrato = Imagen("Imagen", marco.rectTransform, Color.white);
        retrato.sprite = unidad.uRetrato;
        retrato.preserveAspect = true;
        Estirar(retrato.rectTransform, 5);

        var columna = Columna(fila, 2);
        columna.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        var nombre = Texto(columna, TRADU.i != null ? TRADU.i.Traducir(unidad.uNombre) : unidad.uNombre, 24, FontStyles.Bold, ColorTexto);
        nombre.enableAutoSizing = true;
        nombre.fontSizeMin = 17;
        nombre.fontSizeMax = 24;

        string etiquetas = Etiquetas();
        if (!string.IsNullOrEmpty(etiquetas))
            Texto(columna, etiquetas, 16, FontStyles.Italic, ColorTenue);

        if (esEnemigo && !EnTutorial)
        {
            string estudio = nivel >= BestiarioReglas.NivelMaximo
                ? BitacoraTextos.Completo
                : BitacoraTextos.NivelConocimiento(nivel, BestiarioReglas.NivelMaximo);
            Texto(columna, BitacoraTextos.Conocimiento + ": " + estudio, 15, FontStyles.Normal, ColorSeccion);
        }

        if (info.hayUnidadSeleccionadaParaInfo)
        {
            columna.GetComponent<VerticalLayoutGroup>().padding.right = 14;
            var cerrar = Imagen("Cerrar", fila, new Color(0, 0, 0, 0.001f));
            cerrar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = cerrar.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(28, 28);
            rt.anchoredPosition = new Vector2(6, 5);
            cerrar.raycastTarget = true;
            var boton = cerrar.gameObject.AddComponent<Button>();
            boton.onClick.AddListener(info.botonSalirDeseleccionar);
            var x = Texto(rt, "×", 26, FontStyles.Bold, ColorTenue);
            x.alignment = TextAlignmentOptions.Center;
            Estirar(x.rectTransform, 0);
        }
    }

    private string Etiquetas()
    {
        if (unidad.tags == null || unidad.tags.Count == 0)
            return string.Empty;
        var lista = new List<string>();
        foreach (string tag in unidad.tags)
        {
            if (!string.IsNullOrWhiteSpace(tag))
                lista.Add(TRADU.i != null ? TRADU.i.Traducir(tag) : tag);
        }
        return string.Join(", ", lista);
    }

    private void ConstruirVida()
    {
        float max = Mathf.Max(1f, unidad.mod_maxHP);
        float actual = Mathf.Clamp(unidad.HP_actual, 0f, max);

        var barra = Imagen("Vida", contenido, ArteInfoBatalla.Bronce);
        Alto(barra.gameObject, 24);
        var fondo = Imagen("Fondo", barra.rectTransform, ColorVidaFondo);
        Estirar(fondo.rectTransform, 1);
        var relleno = Imagen("Relleno", fondo.rectTransform, ColorVida);
        relleno.sprite = ArteInfoBatalla.Sprite("vida");
        if (relleno.sprite != null)
            relleno.color = Color.white;
        relleno.rectTransform.anchorMin = Vector2.zero;
        relleno.rectTransform.anchorMax = new Vector2(actual / max, 1);
        relleno.rectTransform.offsetMin = relleno.rectTransform.offsetMax = Vector2.zero;

        string texto = Mathf.Min(Mathf.CeilToInt(actual), Mathf.CeilToInt(max)) + " / " + Mathf.CeilToInt(max);
        if (unidad.barreraDeDanio > 0)
            texto += "  <color=#9fd7ff>(+" + Mathf.RoundToInt(unidad.barreraDeDanio) + ")</color>";
        var valor = Texto(barra.rectTransform, texto, 17, FontStyles.Bold, Color.white);
        valor.alignment = TextAlignmentOptions.Center;
        Estirar(valor.rectTransform, 0);
    }

    private void ConstruirEstadisticas(int nivel)
    {
        var grilla = Grilla(contenido, 2, 27);
        bool compacto = Compacto;

        Estadistica(grilla, "IconoDefensa", BitacoraTextos.Defensa, Desconocido(BestiarioReglas.NivelDefensas, nivel, Cifra(unidad.ObtenerdefensaActual())));
        Estadistica(grilla, "IconoArmadura", BitacoraTextos.Armadura, Desconocido(BestiarioReglas.NivelResistencias, nivel, Cifra(unidad.ObtenerArmaduraActual())));
        Estadistica(grilla, "ap", T("PA", "AP", "PA", "行动点"),
            Desconocido(BestiarioReglas.NivelDefensas, nivel, Cifra(unidad.ObtenerAPActual()) + "/" + Cifra(unidad.mod_maxAccionP)));
        if (!esEnemigo)
        {
            int valentia = Mathf.RoundToInt(unidad.ValentiaP_actual);
            string estado = EstadoValentia(valentia);
            Estadistica(grilla, "Valentía", T("Valentía", "Bravery", "Valentia", "勇气"),
                valentia + (string.IsNullOrEmpty(estado) ? "" : " · " + estado));
        }
        else
        {
            Estadistica(grilla, IconoIniciativa, BitacoraTextos.Iniciativa, Cifra(unidad.mod_iniciativa));
        }

        if (compacto)
            return;

        if (!esEnemigo)
            Estadistica(grilla, IconoIniciativa, BitacoraTextos.Iniciativa, Cifra(unidad.mod_iniciativa));
        Estadistica(grilla, "ic_fortaleza", BitacoraTextos.Fortaleza, Desconocido(BestiarioReglas.NivelDefensas, nivel, Cifra(unidad.mod_TSFortaleza)));
        Estadistica(grilla, "ic_Reflejos", BitacoraTextos.Reflejos, Desconocido(BestiarioReglas.NivelDefensas, nivel, Cifra(unidad.mod_TSReflejos)));
        Estadistica(grilla, "ic_mental", BitacoraTextos.Mental, Desconocido(BestiarioReglas.NivelDefensas, nivel, Cifra(unidad.mod_TSMental)));
        int rm = unidad.ObtenerResistenciaMagica();
        if (rm > 0 || (esEnemigo && nivel < BestiarioReglas.NivelResistencias))
            Estadistica(grilla, "ic_resistenciamagica", T("Res. mágica", "Magic res.", "Res. mágica", "魔抗"),
                Desconocido(BestiarioReglas.NivelResistencias, nivel, rm + "%"));
    }

    private void ConstruirResistencias(int nivel)
    {
        bool conocidas = nivel >= BestiarioReglas.NivelResistencias;
        bool compacto = Compacto;
        var valores = new List<(int indice, int valor)>();
        for (int i = 0; i < 7; i++)
        {
            int valor = Mathf.RoundToInt(unidad.ObtenerResistenciaA(i + 1));
            if (!compacto || valor != 0 || !conocidas)
                valores.Add((i, valor));
        }

        if (conocidas && valores.Count == 0)
            return;
        if (compacto && !conocidas)
            return; // en compacto no se ocupa lugar con lo que no se sabe

        Seccion(T("Resistencias", "Resistances", "Resistências", "抗性"));
        var fila = Fila(contenido, 30, 4);
        foreach (var (indice, valor) in valores)
        {
            var celda = Fila(fila, 30, 2);
            Fijo(celda, 40, 30);
            Sprite sprite = Resources.Load<Sprite>(RutaIconos + IconosResistencia[indice]);
            if (sprite != null)
            {
                var icono = Imagen("Icono", celda, Color.white);
                icono.sprite = sprite;
                icono.preserveAspect = true;
                Fijo(icono.rectTransform, 20, 20);
            }
            string texto = conocidas ? valor.ToString() : "?";
            Color color = !conocidas ? ColorTenue : valor > 0 ? ColorBuff : valor < 0 ? ColorDebuff : ColorTexto;
            var t = Texto(celda, texto, 17, FontStyles.Bold, color);
            t.gameObject.AddComponent<LayoutElement>().minWidth = 20;
        }
    }

    // ---- Estados, buffs/debuffs, reacciones y marcas

    private struct Efecto
    {
        public Action<UIEstadoCuadro> representar;
        public string nombre;   // null = se toma del tooltip del cuadro
        public string detalle;  // acumulaciones / turnos
        public Color color;
    }

    private void ConstruirEfectos()
    {
        var efectos = new List<Efecto>();
        void Estado(int indice, int acumulaciones, Color color, int turnosCondena = 0)
        {
            efectos.Add(new Efecto
            {
                representar = c => c.RepresentarEstado(indice, acumulaciones, false, turnosCondena),
                detalle = acumulaciones > 0 ? "×" + acumulaciones : null,
                color = color
            });
        }

        Unidad u = unidad;
        if (u.estado_ardiendo > 0) Estado(1, u.estado_ardiendo, ColorDebuff);
        if (u.estado_aturdido > 0) Estado(2, u.estado_aturdido, ColorDebuff);
        if (u.estado_acido > 0) Estado(3, u.estado_acido, ColorDebuff);
        if (u.estado_congelado > 0) Estado(4, u.estado_congelado, ColorDebuff);
        if (u.estado_ResistenciasReducidas > 0) Estado(5, u.estado_ResistenciasReducidas, ColorDebuff);
        if (u.estado_armaduraModificador > 0) Estado(6, u.estado_armaduraModificador, ColorDebuff);
        if (u.estado_sangrado > 0) Estado(8, u.estado_sangrado, ColorDebuff);
        if (u.estado_veneno > 0) Estado(9, u.estado_veneno, ColorDebuff);
        if (u.estado_Condenado > 0) Estado(29, u.estado_Condenado, ColorDebuff, u.estado_CondenadoTurnosSeguidos + 1);
        if (u.TieneBuffNombre(Unidad.BuffNombreProvocado)) Estado(32, -1, ColorDebuff);
        if (u.estado_Corrupto) Estado(27, -1, ColorDebuff);
        if (u.estado_regeneravida > 0) Estado(10, u.estado_regeneravida, ColorBuff);
        if (u.estado_regeneraarmadura > 0) Estado(11, u.estado_regeneraarmadura, ColorBuff);
        if (u.estado_evasion > 0) Estado(12, u.estado_evasion, ColorBuff);
        if (u.estado_Escudado > 0) Estado(30, u.estado_Escudado, ColorBuff);
        if (u.estado_MovimientoAbaratado > 0) Estado(31, u.estado_MovimientoAbaratado, ColorBuff);
        if (u.barreraDeDanio > 0) Estado(22, (int)u.barreraDeDanio, ColorBuff);
        if (u.tejidoCuracMagica > 0) Estado(23, (int)u.tejidoCuracMagica, ColorNeutro);
        if (u.ObtenerEstaEscondido() == 1) Estado(24, -1, ColorNeutro);
        if (u.ObtenerEstaEscondido() == 2) Estado(25, -1, ColorNeutro);
        if (u.estado_Volando) Estado(28, -1, ColorNeutro);
        if (u.bonusdam_acido > 0) Estado(14, u.bonusdam_acido, ColorBuff);
        if (u.bonusdam_arcano > 0) Estado(15, u.bonusdam_arcano, ColorBuff);
        if (u.bonusdam_fuego > 0) Estado(16, u.bonusdam_fuego, ColorBuff);
        if (u.bonusdam_hielo > 0) Estado(17, u.bonusdam_hielo, ColorBuff);
        if (u.bonusdam_necro > 0) Estado(18, u.bonusdam_necro, ColorBuff);
        if (u.bonusdam_rayo > 0) Estado(19, u.bonusdam_rayo, ColorBuff);
        if (u.bonusdam_divino > 0) Estado(21, u.bonusdam_divino, ColorBuff);
        if (u is ClaseExplorador explorador) Estado(13, explorador.ObtenerCantidadFlechas(), ColorNeutro);
        if (u is ClasePurificadora purificadora) Estado(20, purificadora.ObtenerFervor(), ColorNeutro);
        if (u is ClaseCanalizador canalizador) Estado(26, canalizador.ObtenerEnergia(), ColorNeutro);

        foreach (BuffUIHelper.BuffStack stack in BuffUIHelper.GetVisibleBuffStacks(u))
        {
            Buff buff = stack.AggregatedBuff;
            Buff fuenteDuracion = !ReferenceEquals(stack.SourceBuff, null) ? stack.SourceBuff : buff;
            string detalle = stack.StackCount > 1 ? "×" + stack.StackCount : null;
            if (!ReferenceEquals(fuenteDuracion, null) && fuenteDuracion.DuracionBuffRondas > 0)
                detalle = (detalle != null ? detalle + " · " : "") + fuenteDuracion.DuracionBuffRondas + " T";
            int cantidad = stack.StackCount;
            Buff fuente = stack.SourceBuff;
            efectos.Add(new Efecto
            {
                representar = c => c.RepresentarBuff(buff, false, cantidad, fuente),
                nombre = !ReferenceEquals(buff, null) && TRADU.i != null ? TRADU.i.Traducir(buff.buffNombre) : (ReferenceEquals(buff, null) ? null : buff.buffNombre),
                detalle = detalle,
                color = !ReferenceEquals(buff, null) && buff.boolfDebufftBuff ? ColorBuff : ColorDebuff
            });
        }

        foreach (Reaccion reaccion in u.GetComponents<Reaccion>())
        {
            Reaccion r = reaccion;
            efectos.Add(new Efecto
            {
                representar = c => c.RepresentarReaccion(r),
                nombre = T("Reacción", "Reaction", "Reação", "反应") + ": " + (TRADU.i != null ? TRADU.i.Traducir(r.nombre) : r.nombre),
                color = ColorNeutro
            });
        }

        foreach (Marca marca in u.GetComponents<Marca>())
        {
            Marca m = marca;
            efectos.Add(new Efecto
            {
                representar = c => c.RepresentarMarca(m),
                nombre = T("Marca", "Mark", "Marca", "标记") + ": " + (TRADU.i != null ? TRADU.i.Traducir(m.nombre) : m.nombre),
                detalle = m.duracion > 0 ? m.duracion + " T" : null,
                color = ColorDebuff
            });
        }

        if (efectos.Count == 0)
            return;

        Seccion(T("Estados y efectos", "Statuses and effects", "Estados e efeitos", "状态与效果"));
        if (Compacto)
        {
            // Compacto: solo iconos con su numero (hover = descripcion completa).
            var banda = Imagen("BandaEstados", contenido, new Color32(30, 21, 22, 255));
            ArteInfoBatalla.Marco(banda, "estados", 6, banda.color);
            var margen = banda.gameObject.AddComponent<VerticalLayoutGroup>();
            margen.padding = new RectOffset(4, 4, 3, 3);
            margen.childControlWidth = margen.childControlHeight = true;
            margen.childForceExpandWidth = true;
            margen.childForceExpandHeight = false;
            var flujo = Grilla(banda.rectTransform, 7, TamanoEstadoCompacto, TamanoEstadoCompacto);
            foreach (Efecto efecto in efectos)
            {
                var celda = CuadroEstado(flujo, efecto, TamanoEstadoCompacto);
                if (!string.IsNullOrEmpty(efecto.detalle))
                {
                    var numero = Texto(celda, efecto.detalle.Split(' ')[0].Replace("×", ""), 13, FontStyles.Bold, Color.white);
                    numero.alignment = TextAlignmentOptions.BottomRight;
                    numero.outlineWidth = 0.25f;
                    numero.outlineColor = Color.black;
                    Estirar(numero.rectTransform, -2);
                    numero.raycastTarget = false;
                }
            }
            return;
        }

        // Extendido: una fila por efecto con icono, nombre y acumulaciones/turnos.
        foreach (Efecto efecto in efectos)
        {
            var fila = Fila(contenido, TamanoEstadoExtendido, 7);
            UIEstadoCuadro cuadro = null;
            CuadroEstado(fila, efecto, TamanoEstadoExtendido, c => cuadro = c);
            if (cuadro != null)
                ActivarHoverDeFila(fila, cuadro);
            string nombre = efecto.nombre;
            if (string.IsNullOrEmpty(nombre) && cuadro != null)
                nombre = NombreDesdeTooltip(cuadro.TextoTooltip);
            var texto = Texto(fila, nombre ?? "", 17, FontStyles.Normal, efecto.color);
            texto.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.overflowMode = TextOverflowModes.Ellipsis;
            if (!string.IsNullOrEmpty(efecto.detalle))
            {
                var detalle = Texto(fila, efecto.detalle, 16, FontStyles.Bold, ColorTexto);
                detalle.alignment = TextAlignmentOptions.MidlineRight;
                detalle.textWrappingMode = TextWrappingModes.NoWrap;
                detalle.gameObject.AddComponent<LayoutElement>().minWidth = 32;
            }
        }
    }

    private RectTransform CuadroEstado(RectTransform padre, Efecto efecto, float tamano, Action<UIEstadoCuadro> creado = null)
    {
        GameObject prefab = info.casillaEstadoPrefab;
        RectTransform celda;
        if (prefab != null)
        {
            celda = NuevoRect("Estado", padre);
            var foco = Imagen("Foco", celda, Color.white);
            Estirar(foco.rectTransform, 0);
            ArteInfoBatalla.Marco(foco, "foco", 7, new Color32(92, 70, 48, 255));
            GameObject go = Instantiate(prefab, celda);
            go.transform.localScale = Vector3.one;
            Estirar((RectTransform)go.transform, 2);
            UIEstadoCuadro cuadro = go.GetComponent<UIEstadoCuadro>();
            if (cuadro != null)
            {
                try
                {
                    efecto.representar?.Invoke(cuadro);
                }
                catch (Exception ex)
                {
                    // Un efecto mal armado no debe dejar el panel a medio dibujar.
                    Debug.LogWarning("[InfoCharPanel] No se pudo representar un efecto: " + ex.Message);
                }
                cuadro.ConfigurarParaFicha(foco, Compacto);
                creado?.Invoke(cuadro);
            }
        }
        else
        {
            celda = Imagen("Estado", padre, efecto.color).rectTransform;
        }
        celda.localScale = Vector3.one;
        Fijo(celda, tamano, tamano);
        return celda;
    }

    private static void ActivarHoverDeFila(RectTransform fila, UIEstadoCuadro cuadro)
    {
        var zona = fila.gameObject.AddComponent<Image>();
        zona.color = new Color32(0, 0, 0, 1);
        zona.raycastTarget = true;

        var eventos = fila.gameObject.AddComponent<EventTrigger>();
        var entrar = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entrar.callback.AddListener(_ => cuadro.ActivarTooltip());
        eventos.triggers.Add(entrar);
        var salir = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        salir.callback.AddListener(_ => cuadro.DesactivarTooltip());
        eventos.triggers.Add(salir);
    }

    private static string NombreDesdeTooltip(string tooltip)
    {
        if (string.IsNullOrEmpty(tooltip))
            return string.Empty;
        string limpio = System.Text.RegularExpressions.Regex.Replace(tooltip, "<[^>]+>", "").Trim();
        int corte = limpio.IndexOfAny(new[] { ':', '：', '\n' });
        if (corte > 0)
            limpio = limpio.Substring(0, corte);
        return limpio.TrimEnd('.', ' ');
    }

    private void ConstruirExtrasEnemigo(int nivel)
    {
        if (info.mostrardesc)
        {
            string descripcion = UIInfoChar.DescripcionEnemigo(unidad.uNombre);
            if (!string.IsNullOrEmpty(descripcion))
            {
                Seccion(T("Descripción", "Description", "Descrição", "描述"));
                Texto(contenido, descripcion, 16, FontStyles.Normal, ColorTexto);
            }
        }

        if (!EnTutorial && nivel < BestiarioReglas.NivelMaximo && !Compacto)
            Texto(contenido, T("Derrotá más enemigos de este tipo para conocer sus datos.",
                "Defeat more of these enemies to learn their stats.",
                "Derrote mais inimigos deste tipo para conhecer seus dados.",
                "击败更多此类敌人以了解其数据。"), 14, FontStyles.Italic, ColorTenue);

        if (EnTutorial || BitacoraPestanas.Instance == null)
            return;

        var boton = Imagen("BotonBestiario", contenido, new Color32(60, 19, 21, 255));
        ArteInfoBatalla.Marco(boton, "bestiario", 13, boton.color);
        Alto(boton.gameObject, 34);
        boton.raycastTarget = true;
        string id = BitacoraArchivo.ObtenerId(unidad);
        var accion = boton.gameObject.AddComponent<Button>();
        accion.targetGraphic = boton;
        var colores = accion.colors;
        colores.normalColor = new Color32(221, 214, 205, 255);
        colores.highlightedColor = Color.white;
        colores.selectedColor = Color.white;
        colores.pressedColor = new Color32(191, 171, 165, 255);
        accion.colors = colores;
        accion.onClick.AddListener(() => BitacoraPestanas.Instance?.MostrarEnemigo(id));
        var texto = Texto(boton.rectTransform, T("Ver en el Bestiario", "View in Bestiary", "Ver no Bestiário", "在图鉴中查看"), 17, FontStyles.Bold, ColorTexto);
        texto.alignment = TextAlignmentOptions.Center;
        Estirar(texto.rectTransform, 0);
    }

    private void ConstruirPista()
    {
        if (!ModoDescripcionHabilidad.Activo)
            return;
        var fila = Fila(contenido, 20, 7);
        fila.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
        var tecla = Imagen("Tecla", fila, ColorFondo);
        ArteInfoBatalla.Marco(tecla, "tecla", 7, ColorFondo);
        Fijo(tecla.rectTransform, 23, 20);
        var letra = Texto(tecla.rectTransform, ModoDescripcionHabilidad.Tecla.ToString(), 14, FontStyles.Bold, ColorTexto);
        letra.alignment = TextAlignmentOptions.Center;
        Estirar(letra.rectTransform, 0);
        string modo = Compacto
            ? T("Modo extendido", "Extended mode", "Modo estendido", "详细模式")
            : T("Modo compacto", "Compact mode", "Modo compacto", "简略模式");
        Texto(fila, modo, 14, FontStyles.Italic, ColorTenue);
    }

    private static string EstadoValentia(int valor)
    {
        string clave = valor >= 5 ? "Euforia" : valor >= 3 ? "Motivado" : valor <= -5 ? "Desesperanzado" : valor <= -3 ? "Desmotivado" : null;
        if (clave == null)
            return string.Empty;
        return TRADU.i != null ? TRADU.i.Traducir(clave) : clave;
    }

    private static string Cifra(float valor) => Mathf.RoundToInt(valor).ToString();

    // ------------------------------------------------------------------ ubicacion

    private bool LadoDerechoDeseado()
    {
        if (!esEnemigo)
            return false;
        // Con el panel de descripcion de habilidad a la derecha, el enemigo pasa a la izquierda (como antes).
        return BattleManager.Instance == null || !BattleManager.Instance.PanelDescripcionHabilidadDerechoVisible;
    }

    private void Ubicar()
    {
        ladoDerecho = LadoDerechoDeseado();
        raiz.anchorMin = raiz.anchorMax = new Vector2(ladoDerecho ? 1 : 0, 1);
        raiz.pivot = new Vector2(ladoDerecho ? 1 : 0, 1);
        raiz.anchoredPosition = new Vector2(ladoDerecho ? -MargenBorde : MargenBorde, -MargenSuperior);

        // Que entre entero: si es mas alto que el espacio disponible, se achica.
        raiz.localScale = Vector3.one;
        LayoutRebuilder.ForceRebuildLayoutImmediate(raiz);
        RectTransform canvas = raiz.parent as RectTransform;
        float disponible = canvas != null && canvas.rect.height > 0 ? canvas.rect.height - MargenSuperior - ReservaInferior : 750f;
        float alto = raiz.rect.height;
        float escala = alto > disponible && alto > 0 ? Mathf.Max(0.6f, disponible / alto) : 1f;
        raiz.localScale = new Vector3(escala, escala, 1f);
    }

    // ------------------------------------------------------------------ construccion

    private void Construir()
    {
        raiz = (RectTransform)transform;
        raiz.sizeDelta = new Vector2(Ancho, 100);
        fuente = Resources.Load<TMP_FontAsset>(ArteInfoBatalla.Fuente);

        var borde = gameObject.AddComponent<Image>();
        ArteInfoBatalla.Marco(borde, "ficha", 19, ColorFondo);
        borde.raycastTarget = true;
        var fitter = gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var marco = gameObject.AddComponent<VerticalLayoutGroup>();
        marco.childControlWidth = marco.childControlHeight = true;
        marco.childForceExpandWidth = true;
        marco.childForceExpandHeight = false;

        contenido = NuevoRect("Contenido", raiz);
        var capas = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        capas.padding = new RectOffset(RellenoPanel, RellenoPanel, 15, 13);
        capas.spacing = 7;
        capas.childControlWidth = capas.childControlHeight = true;
        capas.childForceExpandWidth = true;
        capas.childForceExpandHeight = false;
    }

    private void Seccion(string titulo)
    {
        var t = Texto(contenido, titulo, 15, FontStyles.Bold | FontStyles.SmallCaps, ColorSeccion);
        t.margin = new Vector4(0, 4, 0, 0);
        var raya = Imagen("Raya", contenido, new Color(ColorSeccion.r, ColorSeccion.g, ColorSeccion.b, 0.35f));
        Alto(raya.gameObject, 1);
    }

    private void Estadistica(RectTransform grilla, string icono, string etiqueta, string valor)
    {
        var celda = Fila(grilla, 27, 5);
        var linea = Imagen("Filete", celda, new Color32(108, 93, 69, 145));
        linea.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        linea.rectTransform.anchorMin = Vector2.zero;
        linea.rectTransform.anchorMax = Vector2.right;
        linea.rectTransform.offsetMin = Vector2.zero;
        linea.rectTransform.offsetMax = Vector2.up;
        Sprite sprite = icono == IconoIniciativa ? ArteInfoBatalla.Sprite(IconoIniciativa)
            : string.IsNullOrEmpty(icono) ? null : Resources.Load<Sprite>(RutaIconos + icono);
        if (sprite != null)
        {
            var imagen = Imagen("Icono", celda, Color.white);
            imagen.sprite = sprite;
            imagen.preserveAspect = true;
            Fijo(imagen.rectTransform, 20, 20);
        }
        var nombre = Texto(celda, etiqueta, 15, FontStyles.Normal, ColorTenue);
        nombre.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        nombre.textWrappingMode = TextWrappingModes.NoWrap;
        nombre.overflowMode = TextOverflowModes.Ellipsis;
        var numero = Texto(celda, valor, 17, FontStyles.Bold, valor == "?" ? ColorTenue : ColorTexto);
        numero.alignment = TextAlignmentOptions.MidlineRight;
        numero.textWrappingMode = TextWrappingModes.NoWrap;
        numero.gameObject.AddComponent<LayoutElement>().minWidth = 26;
    }

    private RectTransform Fila(RectTransform padre, float alto, float espacio)
    {
        var rt = NuevoRect("Fila", padre);
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = espacio;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        rt.gameObject.AddComponent<LayoutElement>().minHeight = alto;
        return rt;
    }

    private RectTransform Columna(RectTransform padre, float espacio)
    {
        var rt = NuevoRect("Columna", padre);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = espacio;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    private RectTransform Grilla(RectTransform padre, int columnas, float alto, float ancho = -1)
    {
        var rt = NuevoRect("Grilla", padre);
        var g = rt.gameObject.AddComponent<GridLayoutGroup>();
        float anchoUtil = Ancho - RellenoPanel * 2;
        float anchoCelda = ancho > 0 ? ancho : (anchoUtil - 10 * (columnas - 1)) / columnas;
        g.cellSize = new Vector2(anchoCelda, alto);
        g.spacing = new Vector2(ancho > 0 ? 3 : 10, 3);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = columnas;
        return rt;
    }

    private TextMeshProUGUI Texto(RectTransform padre, string texto, float tamano, FontStyles estilo, Color color)
    {
        var rt = NuevoRect("Texto", padre);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    private Image Imagen(string nombre, RectTransform padre, Color color)
    {
        var rt = NuevoRect(nombre, padre);
        var imagen = rt.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    private static RectTransform NuevoRect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    private static void Fijo(RectTransform rt, float ancho, float alto)
    {
        var le = rt.GetComponent<LayoutElement>();
        if (le == null)
            le = rt.gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = ancho;
        le.minHeight = le.preferredHeight = alto;
        le.flexibleWidth = 0;
        rt.sizeDelta = new Vector2(ancho, alto);
    }

    private static void Alto(GameObject go, float alto)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null)
            le = go.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = alto;
    }

    private static void Estirar(RectTransform rt, float margen)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margen, margen);
        rt.offsetMax = new Vector2(-margen, -margen);
    }
}
