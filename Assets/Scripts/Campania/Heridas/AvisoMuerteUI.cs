using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Pantalla de muerte, unica para toda muerte de un personaje: en combate (se encola al registrar la caida y se
// muestra al cerrar la pantalla de resultados) o por sus heridas despues (Moribundo sin camilla o complicacion
// en la camilla, se muestra al instante). Retrato, causa, ultimas palabras y un campo para grabar su epitafio,
// que se guarda en el Obituario. Si mueren varios, las pantallas se muestran de a una.
public static class AvisoMuerteUI
{
    private static readonly Color ColorPanel = new Color32(19, 17, 15, 255);
    private static readonly Color ColorTitulo = new Color32(240, 206, 153, 255);
    private static readonly Color ColorTexto = new Color32(240, 225, 196, 255);
    private static readonly Color ColorTenue = new Color32(196, 176, 150, 255);
    private static readonly Color ColorFilete = new Color32(152, 112, 68, 255);

    private static readonly Queue<(Sprite retrato, ObituarioRegistroSaveData registro)> pendientes =
        new Queue<(Sprite, ObituarioRegistroSaveData)>();
    private static GameObject raiz;
    private static Texture2D sombraRetrato;
    private static bool enPausaPorObituario;
    private static ObituarioRegistroSaveData origenLibro;
    private static Transform origenAvisos;

    public static bool Abierto => raiz != null;

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    public static void Mostrar(Personaje personaje, ObituarioRegistroSaveData registro)
    {
        Encolar(personaje, registro);
        MostrarPendientes();
    }

    // Deja la pantalla pendiente sin mostrarla (muertes en combate, mientras sigue abierta la pantalla de resultados).
    public static void Encolar(Personaje personaje, ObituarioRegistroSaveData registro)
    {
        if (registro != null)
        {
            pendientes.Enqueue((personaje != null ? personaje.spRetrato : null, registro));
        }
    }

    // Desde la ficha del Obituario: reabre la pantalla del caido para escribir o corregir su epitafio.
    public static void EditarEpitafio(ObituarioRegistroSaveData registro, Sprite retrato)
    {
        if (registro == null || Abierto)
        {
            return;
        }

        origenLibro = registro;
        Construir(retrato, registro, editar:true);
    }

    public static void MostrarPendientes()
    {
        if (!Abierto)
        {
            MostrarSiguiente();
        }
    }

    public static void Limpiar()
    {
        origenLibro = null;
        origenAvisos = null;
        pendientes.Clear();
        enPausaPorObituario = false;
        Desmontar();
    }

    public static void Cerrar()
    {
        Desmontar();
        MostrarSiguiente();
        if (Abierto) return;
        if (origenLibro != null) BitacoraPestanas.Instance?.EnfocarEpitafio(origenLibro);
        else AtajoBotonMando.Enfocar(origenAvisos);
        origenLibro = null;
        origenAvisos = null;
    }

    internal static void ReanudarTrasObituario(bool mostrarAhora)
    {
        if (!enPausaPorObituario)
            return;

        enPausaPorObituario = false;
        if (mostrarAhora)
            MostrarSiguiente();
    }

    private static void Desmontar()
    {
        if (raiz == null)
            return;

        raiz.SetActive(false);
        Object.Destroy(raiz);
        raiz = null;
    }

    private static void MostrarSiguiente()
    {
        if (raiz != null || enPausaPorObituario || pendientes.Count == 0)
            return;

        var (retrato, registro) = pendientes.Dequeue();
        Construir(retrato, registro);
    }

    private static void Construir(Sprite spriteRetrato, ObituarioRegistroSaveData registro, bool editar = false)
    {
        TMP_FontAsset fuenteTitulo = Resources.Load<TMP_FontAsset>("Fuentes/Cinzel/CinzelDecorative-Regular SDF");
        TMP_FontAsset fuente = TipografiaInterfaz.Relato;

        if (!origenAvisos && origenLibro == null) origenAvisos = EventSystem.current?.currentSelectedGameObject?.transform;
        raiz = new GameObject("AvisoMuerte", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = raiz.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        EscalaInterfazCanvas.Registrar(scaler, new Vector2(1920f, 1080f));
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Image fondo = Crear<Image>("Fondo", raiz.transform, Vector2.zero, Vector2.zero);
        Estirar(fondo.rectTransform);
        fondo.color = new Color(0f, 0f, 0f, 0.94f);

        RawImage panel = Crear<RawImage>("Capilla de campaña", fondo.transform, Vector2.zero, new Vector2(1176f, 930f));
        panel.texture = Resources.Load<Texture2D>("Bitacora/AvisoMuerteCapilla");
        panel.color = panel.texture != null ? Color.white : ColorPanel;
        RectTransform rp = panel.rectTransform;
        rp.localScale = Vector3.one * 0.75f;

        if (spriteRetrato != null)
        {
            Image retrato = Crear<Image>("Retrato", rp, new Vector2(0f, 242f), new Vector2(432f, 414f));
            retrato.sprite = spriteRetrato;
            FichaPersonajeCampania.AplicarFiltro(retrato);
            retrato.preserveAspect = true;
            retrato.color = new Color32(220, 199, 174, 255);
            retrato.raycastTarget = false;

            RawImage fundido = Crear<RawImage>("Sombra del retrato", rp, new Vector2(0f, 81f), new Vector2(436f, 108f));
            fundido.texture = ObtenerSombraRetrato();
            fundido.raycastTarget = false;
        }

        TextMeshProUGUI titulo = Texto(rp, T(registro.nombre + " ha muerto", registro.nombre + " has died",
                registro.nombre + " morreu", registro.nombre + " 死了"),
            fuenteTitulo, 54f, ColorTitulo, new Vector2(0f, 72f), new Vector2(850f, 78f));
        titulo.fontStyle = FontStyles.UpperCase;
        titulo.characterSpacing = 3f;
        titulo.fontSizeMin = 30f;
        titulo.textWrappingMode = TextWrappingModes.NoWrap;

        Image separador = Crear<Image>("Separador", rp, new Vector2(0f, 28f), new Vector2(575f, 16f));
        separador.sprite = Resources.Load<Sprite>("SeparadorMenuSequitos");
        separador.enabled = separador.sprite != null;
        separador.raycastTarget = false;

        Texto(rp, BitacoraTextos.NombreClase(registro.idClase) + " · " + BitacoraTextos.Nivel + " " + registro.nivel
                + " · " + BitacoraTextos.Dia + " " + registro.dia,
            fuente, 28f, ColorTexto, new Vector2(0f, 0f), new Vector2(820f, 38f));
        Texto(rp, Causa(registro), fuente, 27f, ColorTexto, new Vector2(0f, -41f), new Vector2(920f, 47f));

        string palabras = UltimasPalabras.DelRegistro(registro);
        if (!string.IsNullOrEmpty(palabras))
        {
            var cita = Texto(rp, T("«", "“", "«", "“") + palabras + T("»", "”", "»", "”"),
                fuente, 37f, ColorTexto, new Vector2(0f, -95f), new Vector2(955f, 72f));
            cita.fontStyle = FontStyles.Italic | FontStyles.Bold;
            cita.fontSizeMin = 21f;
        }

        var etiquetaEpitafio = Texto(rp, T("Epitafio", "Epitaph", "Epitáfio", "墓志铭"),
            fuente, 27f, ColorTitulo, new Vector2(0f, -158f), new Vector2(226f, 44f));
        etiquetaEpitafio.fontStyle = FontStyles.UpperCase;
        etiquetaEpitafio.characterSpacing = 7f;
        foreach (float x in new[] { -264f, 264f })
        {
            Image linea = Crear<Image>("Línea del epitafio", rp, new Vector2(x, -158f), new Vector2(238f, 1.5f));
            linea.color = ColorFilete;
            linea.raycastTarget = false;
        }

        GameObject campo = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        campo.name = "Epitafio";
        RectTransform rc = campo.GetComponent<RectTransform>();
        rc.SetParent(rp, false);
        rc.anchoredPosition = new Vector2(0f, -238f);
        rc.sizeDelta = new Vector2(994f, 106f);
        campo.GetComponent<Image>().color = new Color32(17, 15, 13, 255);
        Image borde = Crear<Image>("Marco del epitafio", rp, rc.anchoredPosition, new Vector2(996f, 108f));
        borde.color = ColorFilete;
        borde.raycastTarget = false;
        borde.transform.SetSiblingIndex(campo.transform.GetSiblingIndex());

        TMP_InputField input = campo.GetComponent<TMP_InputField>();
        input.characterLimit = UltimasPalabras.MaxCaracteres;
        input.lineType = TMP_InputField.LineType.MultiLineSubmit;
        input.richText = false;
        input.shouldActivateOnSelect = false;
        input.restoreOriginalTextOnEscape = false;
        input.textViewport.offsetMin = new Vector2(19f, 11f);
        input.textViewport.offsetMax = new Vector2(-19f, -11f);
        Estilar(input.textComponent as TextMeshProUGUI, fuente, 26f, ColorTexto);
        input.textComponent.alignment = TextAlignmentOptions.TopLeft;
        input.textComponent.textWrappingMode = TextWrappingModes.Normal;
        if (input.placeholder is TextMeshProUGUI placeholder)
        {
            Estilar(placeholder, fuente, 26f, ColorTenue);
            placeholder.text = T("Escribí unas palabras en su memoria…", "Write a few words in their memory…",
                "Escreva algumas palavras em sua memória…", "写几句话纪念他……");
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.alignment = TextAlignmentOptions.TopLeft;
        }
        input.text = registro.epitafio ?? string.Empty;

        void Grabar()
        {
            GuardarEpitafio(registro, input.text);
            Cerrar();
        }

        var navegacion = raiz.AddComponent<NavegacionEpitafio>();
        input.onSubmit.AddListener(_ => { if (!PlataformaRuntime.EsSteamDeck && !input.wasCanceled) Grabar(); });
        var grabar = Boton(rp, fuente, T("Grabar epitafio", "Engrave epitaph", "Gravar epitáfio", "刻下墓志铭"),
            -342f, 348f, TipoBoton.Grabar, Grabar);
        var libro = Boton(rp, fuente, T("Ver en el obituario", "View in the obituary", "Ver no obituário", "在讣告中查看"),
            47f, 380f, TipoBoton.Obituario, () => VerObituario(registro, input.text));
        var cerrar = Boton(rp, fuente, T("Cerrar", "Close", "Fechar", "关闭"),
            389f, 256f, TipoBoton.Cerrar, navegacion.Volver);
        navegacion.Preparar(input, grabar, libro, cerrar, T("Terminar edición","Finish editing","Concluir edição","结束编辑"));
        if (EntradaMando.MostrarGlifos || PlataformaRuntime.EsSteamDeck)
            AtajoBotonMando.Enfocar(editar ? input.transform : cerrar.transform);
        else
            input.ActivateInputField();
    }

    private static string Causa(ObituarioRegistroSaveData registro)
    {
        if (registro.muerteDiferida)
        {
            return registro.muerteEnCamilla
                ? T("Murió en una camilla de los Curanderos, por sus heridas.", "Died on one of the Healers' stretchers, of their wounds.",
                    "Morreu em uma maca dos Curandeiros, por seus ferimentos.", "因伤势过重，死在了医者的担架上。")
                : T("Murió por sus heridas, sin que nadie llegara a atenderlo.", "Died of their wounds before anyone could tend to them.",
                    "Morreu por seus ferimentos, sem que ninguém chegasse a atendê-lo.", "因伤势过重而死，没有人来得及救治他。");
        }

        string frente = BitacoraTextos.CaidoFrente(registro.causa);
        return string.IsNullOrEmpty(frente)
            ? T("Cayó en combate.", "Fell in battle.", "Caiu em combate.", "战死沙场。")
            : frente + ".";
    }

    private static void GuardarEpitafio(ObituarioRegistroSaveData registro, string borrador)
    {
        string epitafio = UltimasPalabras.Limpiar(borrador);
        if (epitafio == (registro.epitafio ?? string.Empty))
            return;

        registro.epitafio = epitafio;
        BitacoraArchivo.MarcarCambio();
    }

    private static void VerObituario(ObituarioRegistroSaveData registro, string borrador)
    {
        if (BitacoraPestanas.Instance == null)
            BitacoraPestanas.Asegurar(CampaignManager.Instance?.logDeCampania);
        if (BitacoraPestanas.Instance == null || !BitacoraPestanas.Instance.MostrarCaido(registro))
            return;

        GuardarEpitafio(registro, borrador);
        enPausaPorObituario = true;
        origenLibro = null;
        origenAvisos = null;
        Desmontar();
        BitacoraPestanas.Instance.EnfocarEpitafio(registro);
    }

    private static Texture2D ObtenerSombraRetrato()
    {
        if (sombraRetrato != null)
            return sombraRetrato;

        sombraRetrato = new Texture2D(1, 32, TextureFormat.RGBA32, false)
        {
            name = "Degradado del retrato de la capilla",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        for (int i = 0; i < sombraRetrato.height; i++)
        {
            float opacidad = 1f - Mathf.SmoothStep(0f, 1f, i / (sombraRetrato.height - 1f));
            sombraRetrato.SetPixel(0, i, new Color(0.039f, 0.033f, 0.029f, opacidad));
        }
        sombraRetrato.Apply(false, true);
        return sombraRetrato;
    }


    private static T Crear<T>(string nombre, Transform padre, Vector2 posicion, Vector2 tamano) where T : Component
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(T));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        return go.GetComponent<T>();
    }

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI Texto(RectTransform padre, string texto, TMP_FontAsset fuente, float tamano, Color color,
        Vector2 posicion, Vector2 tamanoCaja)
    {
        TextMeshProUGUI tmp = Crear<TextMeshProUGUI>("Texto", padre, posicion, tamanoCaja);
        Estilar(tmp, fuente, tamano, color);
        tmp.richText = false;
        tmp.text = texto;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = Mathf.Max(12f, tamano - 8f);
        tmp.fontSizeMax = tamano;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Estilar(TextMeshProUGUI tmp, TMP_FontAsset fuente, float tamano, Color color)
    {
        if (tmp == null)
        {
            return;
        }

        if (fuente != null)
        {
            tmp.font = fuente;
        }

        tmp.fontSize = tamano;
        tmp.color = color;
    }

    private enum TipoBoton { Grabar, Obituario, Cerrar }

    private static Button Boton(RectTransform padre, TMP_FontAsset fuente, string texto, float x, float ancho,
        TipoBoton tipo, UnityEngine.Events.UnityAction accion)
    {
        Image marco = Crear<Image>(texto, padre, new Vector2(x, -366f), new Vector2(ancho, 74f));
        SequitoPanelVisual.AplicarArteBoton(marco);
        marco.color = tipo == TipoBoton.Cerrar ? new Color32(167, 163, 154, 255) : Color.white;
        Button boton = marco.gameObject.AddComponent<Button>();
        boton.targetGraphic = marco;
        RespuestaSonoraUI.Vincular(boton, tipo == TipoBoton.Cerrar ? "Cierre" : "Pulso");
        boton.onClick.AddListener(accion);

        bool dorado = tipo == TipoBoton.Grabar;
        if (dorado)
        {
            RawImage relleno = Crear<RawImage>("Bronce", marco.rectTransform, Vector2.zero, new Vector2(ancho - 14f, 60f));
            relleno.texture = Resources.Load<Texture2D>("Bitacora/AvisoMuerteBronce");
            relleno.color = relleno.texture != null ? Color.white : new Color32(184, 132, 64, 255);
            relleno.raycastTarget = false;
            boton.targetGraphic = relleno;
        }

        bool libro = tipo == TipoBoton.Obituario;
        if (libro)
        {
            Image icono = Crear<Image>("Libro", marco.rectTransform, new Vector2(-ancho * 0.5f + 60f, 0f), new Vector2(47f, 38f));
            icono.sprite = Resources.Load<Sprite>("Imagenes/IconoBitacora");
            icono.enabled = icono.sprite != null;
            icono.preserveAspect = true;
            icono.raycastTarget = false;
            icono.color = ColorTitulo;
        }

        var colores = boton.colors;
        colores.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colores.highlightedColor = colores.selectedColor = Color.white;
        colores.pressedColor = new Color(0.7f, 0.65f, 0.57f);
        colores.colorMultiplier = 1.1f;
        boton.colors = colores;

        var etiqueta = Texto(marco.rectTransform, texto, fuente, 31f, dorado ? new Color32(24, 16, 10, 255) : ColorTexto,
            new Vector2(libro ? 36f : 0f, 0f), new Vector2(ancho - (libro ? 112f : 28f), 58f));
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
        return boton;
    }
}

[DefaultExecutionOrder(-9800)]
internal sealed class NavegacionEpitafio : MonoBehaviour
{
    TMP_InputField campo;
    Button cerrar;
    Selectable[] controles;
    AtajoBotonMando grabar;
    TMP_Text etiqueta;
    string textoCerrar, textoEdicion;
    bool editando;

    internal void Preparar(TMP_InputField input, Button aceptar, Button libro, Button vuelta, string terminar)
    {
        campo = input;
        cerrar = vuelta;
        controles = new Selectable[]{campo, aceptar, libro, cerrar};
        etiqueta = cerrar.GetComponentInChildren<TMP_Text>();
        textoCerrar = etiqueta.text;
        textoEdicion = terminar;
        grabar = AtajoBotonMando.Principal(aceptar);
        AtajoBotonMando.Volver(cerrar);
        TecladoPantallaSteamDeck.AlTerminar(campo, TerminarEdicion);
    }

    internal void Volver()
    {
        if (!editando && !campo.isFocused)
        {
            AvisoMuerteUI.Cerrar();
            return;
        }
        TerminarEdicion();
    }

    void TerminarEdicion()
    {
        if (campo.isFocused) campo.DeactivateInputField();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(grabar.gameObject);
        AtajoBotonMando.Enfocar(grabar.transform);
        MostrarEdicion(false);
    }

    void MostrarEdicion(bool activa)
    {
        editando = activa;
        grabar.Disponible = !activa;
        etiqueta.text = activa ? textoEdicion : textoCerrar;
    }

    void Update()
    {
        if (campo.isFocused && !editando) MostrarEdicion(true);
        // TMP pierde la selección al empezar el clic. Mantener su significado hasta el PointerUp de Cerrar.
        if (!campo.isFocused && editando && !EntradaMando.EscapeDown())
        {
            bool terminando = (EntradaPuntero.GetMouseButton(0) || EntradaPuntero.GetMouseButtonUp(0)) &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)cerrar.transform, EntradaPuntero.Posicion);
            if (!terminando) MostrarEdicion(false);
        }
        if (EntradaMando.EscapeDown())
        {
            EntradaMando.ConsumirEscape();
            SonidoInterfaz.Pedir("Cierre");
            Volver();
            return;
        }
        if (EntradaMando.HayMando) AtajosOpcionesMando.ReservarCruceta();
        if (!editando) AtajoBotonMando.RecorrerPanel(controles);
    }
}
