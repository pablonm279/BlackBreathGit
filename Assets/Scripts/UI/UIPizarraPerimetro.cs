using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Conecta las barras del HUD con el borde de la batalla.</summary>
internal sealed class UIPizarraPerimetro
{
    private const float Escala = HUDPizarraBatalla.EscalaHUD;
    private static readonly Vector2 Arriba = new Vector2(0.5f, 1f);
    private static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 Abajo = new Vector2(0.5f, 0f);
    private static readonly Vector2 ArribaIzquierda = new Vector2(0f, 1f);
    private static readonly Vector2 ArribaDerecha = new Vector2(1f, 1f);
    private static readonly Color Metal = new Color32(224, 213, 196, 255);
    private static readonly Color Chapa = new Color32(189, 175, 155, 255);

    private readonly BattleManager batalla;
    private readonly RectTransform canvas;
    private readonly RectTransform orden;
    private readonly RectTransform habilidades;
    private readonly RectTransform capa;
    private readonly Image clima;
    private readonly Image iconoClima;
    private readonly Dictionary<string, Sprite> glifosClima = new Dictionary<string, Sprite>();
    private Sprite climaPrevio;
    private readonly RectTransform log;
    private readonly Image iconoLogAnterior;
    private bool logAnteriorHabilitado;
    private bool registroMostrado;
    private readonly RegistroBronce registro;
    private readonly RectTransform manual;
    private readonly RectTransform opciones;
    private (Vector2 posicion, Vector3 escala) posicionManual;
    private (Vector2 posicion, Vector3 escala) posicionOpciones;
    private readonly Image rielSuperiorIzquierda;
    private readonly Image rielSuperiorDerecha;
    private readonly Image rielIniciativa;
    private readonly Image empalmeSuperiorIzquierda;
    private readonly Image empalmeSuperiorDerecha;
    private readonly Image rielInferiorIzquierda;
    private readonly Image rielInferiorDerecha;
    private readonly Image empalmeInferiorIzquierda;
    private readonly Image empalmeInferiorDerecha;
    private readonly Image respaldoRonda;
    internal RectTransform RespaldoValentia { get; }
    private readonly RectTransform leyendaModo;
    private readonly TextMeshProUGUI teclaModo;
    private readonly TextMeshProUGUI textoModo;
    private KeyCode teclaModoAnterior;
    private int idiomaModoAnterior = -1;
    private bool modoExtendidoAnterior;
    private readonly Image respaldoLog;
    private readonly Image respaldoMandos;
    private readonly Sprite riel;
    private readonly Sprite hombro;
    private readonly Sprite pie;
    private readonly Sprite aro;
    private readonly Sprite esmalte;
    private readonly Sprite pestaña;

    private float anchoPrevio = -1f;
    private float centroSuperiorPrevio = -1f;
    private float centroInferiorPrevio = -1f;
    private bool superiorVisible;
    private bool inferiorVisible;

    internal static UIPizarraPerimetro Crear(BattleManager batalla, RectTransform canvas, RectTransform orden,
        RectTransform habilidades, RectTransform valentia, Sprite marco)
    {
        Sprite riel = HUDPizarraBatalla.CargarSprite("gotico-riel");
        if (riel == null)
        {
            return null;
        }
        return new UIPizarraPerimetro(batalla, canvas, orden, habilidades, valentia, marco, riel);
    }

    private UIPizarraPerimetro(BattleManager batalla, RectTransform canvas, RectTransform orden,
        RectTransform habilidades, RectTransform valentia, Sprite marco, Sprite riel)
    {
        this.batalla = batalla;
        this.canvas = canvas;
        this.orden = orden;
        this.habilidades = habilidades;
        this.riel = riel;
        hombro = HUDPizarraBatalla.CargarSprite("gotico-empalme-superior");
        pie = HUDPizarraBatalla.CargarSprite("gotico-empalme-inferior");
        aro = HUDPizarraBatalla.CargarSprite("gotico-clima-aro");
        esmalte = HUDPizarraBatalla.CargarSprite("gotico-clima-esmalte");
        pestaña = HUDPizarraBatalla.CargarSprite("gotico-registro");

        var objeto = new GameObject("Bordes de la Pizarra", typeof(RectTransform));
        objeto.layer = canvas.gameObject.layer;
        capa = (RectTransform)objeto.transform;
        capa.SetParent(canvas, false);
        HUDPizarraBatalla.Estirar(capa);
        capa.SetSiblingIndex(Mathf.Min(3, orden.GetSiblingIndex()));
        rielSuperiorIzquierda = CrearPieza(capa, "Riel superior izquierdo", riel, Metal);
        rielSuperiorDerecha = CrearPieza(capa, "Riel superior derecho", riel, Metal);
        rielIniciativa = CrearPieza(capa, "Riel superior de iniciativa", riel, Metal);
        rielInferiorIzquierda = CrearPieza(capa, "Riel inferior izquierdo", riel, Metal);
        rielInferiorDerecha = CrearPieza(capa, "Riel inferior derecho", riel, Metal);
        empalmeSuperiorIzquierda = CrearPieza(capa, "Empalme superior izquierdo", hombro, Metal);
        empalmeSuperiorDerecha = CrearPieza(capa, "Empalme superior derecho", hombro, Metal);
        empalmeInferiorIzquierda = CrearPieza(capa, "Empalme inferior izquierdo", pie, Metal);
        empalmeInferiorDerecha = CrearPieza(capa, "Empalme inferior derecho", pie, Metal);

        respaldoRonda = CrearPieza(capa, "Engaste de ronda", marco, Chapa);
        HUDPizarraBatalla.Ubicar(respaldoRonda.rectTransform, Arriba, 0f, -22f * Escala, 219f, 43f, Escala);

        Image respaldoValentia = CrearPieza(orden, "Engaste de Valentía", marco, Chapa);
        RespaldoValentia = respaldoValentia.rectTransform;
        HUDPizarraBatalla.Ubicar(respaldoValentia.rectTransform, Centro, 0f, -63f, 454f, 48f);
        respaldoValentia.transform.SetSiblingIndex(valentia.GetSiblingIndex());

        clima = batalla.widgetClima;
        if (clima != null && clima.transform.parent == canvas && aro != null && esmalte != null)
        {
            HUDPizarraBatalla.Ubicar(clima.rectTransform, ArribaIzquierda, 62f * Escala, -47f * Escala, 89f, 88f, Escala);
            clima.color = Color.clear;
            Image fondo = CrearPieza(clima.rectTransform, "Esmalte del clima", esmalte, Color.white);
            HUDPizarraBatalla.Ubicar(fondo.rectTransform, Centro, 0f, 0f, 78f, 78f);
            iconoClima = CrearPieza(clima.rectTransform, "Icono del clima de batalla", clima.sprite, Color.white);
            iconoClima.enabled = false;
            iconoClima.preserveAspect = true;
            Image engaste = CrearPieza(clima.rectTransform, "Engaste grabado del clima", aro, Color.white);
            HUDPizarraBatalla.Ubicar(engaste.rectTransform, Centro, 18f, 0f, 132f, 100f);
            ActualizarClima();
        }

        log = batalla.AnclaLogCombate;
        RectTransform mandos = log != null ? log.parent as RectTransform : null;
        if (mandos != null)
        {
            if (log.Find("Fondo") is RectTransform fondo && fondo.TryGetComponent(out Image placa)
                && fondo.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>() is TextMeshProUGUI fuenteLog)
                registro = new RegistroBronce(placa, fuenteLog, marco);
            iconoLogAnterior = log.GetComponent<Image>();
            if (iconoLogAnterior != null && pestaña != null)
            {
                respaldoLog = CrearPieza(log, "Pestaña de registro de batalla", pestaña, Color.white);
                float escalaX = Mathf.Max(0.01f, Mathf.Abs(log.localScale.x));
                float escalaY = Mathf.Max(0.01f, Mathf.Abs(log.localScale.y));
                const float escalaPestaña = 0.9f * Escala;
                const float anchoPestaña = 104f * escalaPestaña;
                float centroPestaña = 2f + anchoPestaña * 0.5f;
                HUDPizarraBatalla.Ubicar(respaldoLog.rectTransform, Centro,
                    (centroPestaña - log.anchoredPosition.x) / escalaX, 0f, anchoPestaña / escalaX, 163f * escalaPestaña / escalaY);
                respaldoLog.transform.SetAsFirstSibling();
                Image zonaRegistro = CrearPieza(respaldoLog.rectTransform, "Zona interactiva del registro", null, Color.clear);
                HUDPizarraBatalla.Ubicar(zonaRegistro.rectTransform, Centro, 0f, 0f, anchoPestaña / escalaX, 73f * escalaPestaña / escalaY);
                zonaRegistro.raycastTarget = true;
                // El EventTrigger del registro compartido también recibe los eventos de esta pestaña hija.
                UIPizarraRespuestaBoton.Instalar(log.gameObject, respaldoLog);
                respaldoLog.gameObject.SetActive(false);
            }

            opciones = mandos.Find("btnOpciones") as RectTransform;
            manual = mandos.Find("btnManual") as RectTransform;
            if (opciones != null && manual != null)
            {
                respaldoMandos = CrearPieza(mandos, "Placa de controles de batalla", marco, Chapa);
                respaldoMandos.transform.SetSiblingIndex(Mathf.Min(opciones.GetSiblingIndex(), manual.GetSiblingIndex()));
                Vector2 centroMandos = (opciones.anchoredPosition + manual.anchoredPosition) * 0.5f;
                HUDPizarraBatalla.Ubicar(respaldoMandos.rectTransform, ArribaDerecha,
                    (centroMandos.x + 5f) * Escala, centroMandos.y * Escala, 122f, 77f, Escala);
                respaldoMandos.enabled = false;
            }
        }
        var objetoLeyenda = new GameObject("Leyenda de modo de combate", typeof(RectTransform));
        objetoLeyenda.layer = canvas.gameObject.layer;
        leyendaModo = (RectTransform)objetoLeyenda.transform;
        leyendaModo.SetParent(canvas, false);
        HUDPizarraBatalla.Ubicar(leyendaModo, ArribaIzquierda, 332f, -13f, 280f, 22f);
        TMP_FontAsset fuente = TipografiaInterfaz.Detalle;
        teclaModo = CrearTextoLeyenda("Tecla de modo", fuente, -85f, 52f, TextAlignmentOptions.MidlineRight);
        textoModo = CrearTextoLeyenda("Modo de visualización", fuente, 53f, 220f, TextAlignmentOptions.MidlineLeft);
        IconoGlifoMando.Asignar(teclaModo, EntradaMando.GlifoDeAccion(HotkeyAction.BattleUnitDisplay));

        OcultarCompartidos();
    }

    private TextMeshProUGUI CrearTextoLeyenda(string nombre, TMP_FontAsset fuente, float x, float ancho,
        TextAlignmentOptions alineacion)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.layer = canvas.gameObject.layer;
        var texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.rectTransform.SetParent(leyendaModo, false);
        HUDPizarraBatalla.Ubicar(texto.rectTransform, Centro, x, 0f, ancho, 22f);
        if (fuente != null)
            texto.font = fuente;
        texto.fontSize = 16f;
        texto.alignment = alineacion;
        texto.color = new Color32(224, 213, 196, 190);
        texto.raycastTarget = false;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        return texto;
    }

    private void ActualizarLeyendaModo(bool visible)
    {
        KeyCode tecla = Hotkeys.GetKey(HotkeyAction.BattleUnitDisplay, 0);
        if (tecla == KeyCode.None)
            tecla = Hotkeys.GetKey(HotkeyAction.BattleUnitDisplay, 1);

        bool mostrar = visible && !Hotkeys.TutorialBattle && (tecla != KeyCode.None || EntradaMando.MostrarGlifos);
        if (leyendaModo.gameObject.activeSelf != mostrar)
            leyendaModo.gameObject.SetActive(mostrar);
        if (!mostrar)
            return;

        int idioma = BitacoraTextos.Idioma;
        bool extendido = batalla.VistaCombateExtendida;
        if (teclaModoAnterior != tecla || idiomaModoAnterior != idioma || modoExtendidoAnterior != extendido)
        {
            teclaModoAnterior = tecla;
            idiomaModoAnterior = idioma;
            modoExtendidoAnterior = extendido;
            teclaModo.text = tecla == KeyCode.Tab ? "TAB" : Hotkeys.KeyName(tecla);
            textoModo.text = extendido
                ? BitacoraTextos.T(" - Modo extendido", " - Extended mode", " - Modo estendido", " - 详细模式")
                : BitacoraTextos.T(" - Modo compacto", " - Compact mode", " - Modo compacto", " - 简略模式");
        }
    }

    internal void Actualizar(float anchoCanvas, bool rondaVisible, float alfaRonda)
    {
        float semianchoOrden = orden.rect.width * orden.localScale.x * 0.5f;
        float semianchoBarra = habilidades.rect.width * habilidades.localScale.x * 0.5f;
        bool mostrarOrden = orden.gameObject.activeInHierarchy;
        bool mostrarBarra = habilidades.gameObject.activeInHierarchy;
        if (!Mathf.Approximately(anchoPrevio, anchoCanvas)
            || !Mathf.Approximately(centroSuperiorPrevio, semianchoOrden)
            || !Mathf.Approximately(centroInferiorPrevio, semianchoBarra)
            || superiorVisible != mostrarOrden || inferiorVisible != mostrarBarra)
        {
            AjustarRieles(anchoCanvas, semianchoOrden, semianchoBarra, mostrarOrden, mostrarBarra);
            anchoPrevio = anchoCanvas;
            centroSuperiorPrevio = semianchoOrden;
            centroInferiorPrevio = semianchoBarra;
            superiorVisible = mostrarOrden;
            inferiorVisible = mostrarBarra;
        }

        respaldoRonda.enabled = rondaVisible;
        respaldoRonda.canvasRenderer.SetAlpha(alfaRonda);
        ActualizarClima();
        bool visible = canvas.gameObject.activeInHierarchy && canvas.localScale != Vector3.zero;
        ActualizarLeyendaModo(visible && rondaVisible);
        MostrarRegistro(visible && log != null && log.gameObject.activeInHierarchy);
        registro?.Actualizar(registroMostrado);
        MostrarMandos(visible && respaldoMandos != null && (opciones.gameObject.activeInHierarchy || manual.gameObject.activeInHierarchy));
    }

    private void ActualizarClima()
    {
        if (iconoClima == null || clima.sprite == climaPrevio)
        {
            return;
        }
        climaPrevio = clima.sprite;
        string glifo = climaPrevio?.name switch
        {
            "clima_soleado" or "clima_despejado" => "sol",
            "calor" or "clima_calor" => "calor",
            "clima_lluvia" or "clima_lluvia 1" => "lluvia",
            "clima_frio" or "clima_nieve" => "nieve",
            "clima_niebla" or "clima_niebla 1" => "niebla",
            "clima_tormenta_nieve" => "tormenta",
            _ => null
        };
        Sprite variante = null;
        if (glifo != null && !glifosClima.TryGetValue(glifo, out variante))
        {
            variante = HUDPizarraBatalla.CargarSprite("gotico-clima-" + glifo);
            glifosClima.Add(glifo, variante);
        }
        iconoClima.sprite = variante != null ? variante : climaPrevio;
        iconoClima.enabled = iconoClima.sprite != null;
        float tamaño = variante != null ? 62f : 77f;
        HUDPizarraBatalla.Ubicar(iconoClima.rectTransform, Centro, 0f, 0f, tamaño, tamaño);
    }

    private void AjustarRieles(float ancho, float semianchoOrden, float semianchoBarra,
        bool mostrarOrden, bool mostrarBarra)
    {
        float mitad = ancho * 0.5f;
        float huecoOrden = mostrarOrden && hombro != null ? semianchoOrden + 95f * Escala : 0f;
        float huecoBarra = mostrarBarra && pie != null ? semianchoBarra + 59f * Escala : 0f;
        UbicarTramo(rielSuperiorIzquierda, ArribaIzquierda, mitad - huecoOrden + 4f * Escala, -29f, true);
        UbicarTramo(rielSuperiorDerecha, ArribaDerecha, mitad - huecoOrden + 4f * Escala, -29f, false);
        rielIniciativa.enabled = mostrarOrden && hombro != null;
        HUDPizarraBatalla.Ubicar(rielIniciativa.rectTransform, Arriba, 0f, -29f * Escala, 2f * semianchoOrden - 14f * Escala, 6f * Escala);
        UbicarTramo(rielInferiorIzquierda, Vector2.zero, mitad - huecoBarra + 3f * Escala, 9f, true);
        UbicarTramo(rielInferiorDerecha, Vector2.right, mitad - huecoBarra + 3f * Escala, 9f, false);

        UbicarEmpalme(empalmeSuperiorIzquierda, Arriba, -semianchoOrden - 37f * Escala, -54f, 117f, 106f, false, mostrarOrden);
        UbicarEmpalme(empalmeSuperiorDerecha, Arriba, semianchoOrden + 37f * Escala, -54f, 117f, 106f, true, mostrarOrden);
        UbicarEmpalme(empalmeInferiorIzquierda, Abajo, -semianchoBarra - 35f * Escala, 43f, 80f, 73f, false, mostrarBarra);
        UbicarEmpalme(empalmeInferiorDerecha, Abajo, semianchoBarra + 35f * Escala, 43f, 80f, 73f, true, mostrarBarra);
    }

    private static void UbicarTramo(Image pieza, Vector2 ancla, float largo, float y, bool izquierda)
    {
        pieza.enabled = largo > 3f;
        largo = Mathf.Max(0f, largo);
        HUDPizarraBatalla.Ubicar(pieza.rectTransform, ancla, (izquierda ? 1f : -1f) * largo * 0.5f, y * Escala, largo, 6f * Escala);
    }

    private static void UbicarEmpalme(Image pieza, Vector2 ancla, float x, float y, float ancho, float alto,
        bool reflejar, bool visible)
    {
        pieza.enabled = visible && pieza.sprite != null;
        HUDPizarraBatalla.Ubicar(pieza.rectTransform, ancla, x, y * Escala, ancho, alto, Escala);
        if (reflejar)
        {
            pieza.rectTransform.localScale = new Vector3(-Escala, Escala, 1f);
        }
    }

    private void MostrarRegistro(bool mostrar)
    {
        if (respaldoLog != null && registroMostrado != mostrar)
        {
            registroMostrado = mostrar;
            if (mostrar)
            {
                logAnteriorHabilitado = iconoLogAnterior.enabled;
                iconoLogAnterior.enabled = false;
            }
            else
            {
                iconoLogAnterior.enabled = logAnteriorHabilitado;
            }
            respaldoLog.gameObject.SetActive(mostrar);
        }
    }

    internal void OcultarCompartidos()
    {
        if (leyendaModo != null)
            leyendaModo.gameObject.SetActive(false);
        MostrarRegistro(false);
        registro?.Actualizar(false);
        MostrarMandos(false);
    }

    private void MostrarMandos(bool mostrar)
    {
        if (respaldoMandos == null || respaldoMandos.enabled == mostrar)
        {
            return;
        }
        if (mostrar)
        {
            posicionManual = (manual.anchoredPosition, manual.localScale);
            posicionOpciones = (opciones.anchoredPosition, opciones.localScale);
        }
        float escala = mostrar ? Escala : 1f;
        manual.anchoredPosition = posicionManual.posicion * escala;
        manual.localScale = posicionManual.escala * escala;
        opciones.anchoredPosition = posicionOpciones.posicion * escala;
        opciones.localScale = posicionOpciones.escala * escala;
        respaldoMandos.enabled = mostrar;
    }

    internal void Limpiar()
    {
        OcultarCompartidos();
        if (!Application.isPlaying)
        {
            return;
        }
        if (respaldoLog != null)
        {
            Object.Destroy(respaldoLog.gameObject);
        }
        if (respaldoMandos != null)
        {
            Object.Destroy(respaldoMandos.gameObject);
        }
        if (leyendaModo != null)
            Object.Destroy(leyendaModo.gameObject);
        registro?.Limpiar();
        Object.Destroy(riel);
        Object.Destroy(hombro);
        Object.Destroy(pie);
        Object.Destroy(aro);
        Object.Destroy(esmalte);
        foreach (Sprite glifo in glifosClima.Values)
        {
            Object.Destroy(glifo);
        }
        Object.Destroy(pestaña);
    }

    private static Image CrearPieza(RectTransform padre, string nombre, Sprite sprite, Color color)
    {
        Image pieza = HUDPizarraBatalla.NuevaImagen(padre, nombre);
        pieza.sprite = sprite;
        pieza.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        pieza.pixelsPerUnitMultiplier = 1.8f;
        pieza.color = color;
        return pieza;
    }
}

// La pestaña y su Fondo conservan los eventos y el fundido que pausan y reanudan el combate.
// Se lee la salida formateada de la bitácora sin recortar entradas ni modificar su historial.
internal sealed class RegistroBronce
{
    private readonly Image fondo;
    private readonly Vector2 posicionReposo;
    private readonly TextMeshProUGUI original;
    private readonly RectTransform panel;
    private readonly TextMeshProUGUI cuerpo;
    private readonly TextMeshProUGUI titulo;
    private readonly ScrollRect lista;
    private bool abierto;
    private bool fondoAnterior;
    private bool textoAnterior;

    internal RegistroBronce(Image fondo, TextMeshProUGUI original, Sprite marco)
    {
        this.fondo = fondo;
        posicionReposo = fondo.rectTransform.anchoredPosition;
        this.original = original;
        Image placa = HUDPizarraBatalla.NuevaImagen(fondo.rectTransform, "Registro de batalla");
        placa.sprite = marco;
        placa.type = Image.Type.Sliced;
        placa.raycastTarget = true;
        panel = placa.rectTransform;
        panel.gameObject.SetActive(false);
        HUDPizarraBatalla.Ubicar(panel, new Vector2(.5f, .5f), 0, 0, 508, 428);
        titulo = CrearTexto(panel, "Título", TipografiaInterfaz.Nombre, 23);
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.color = new Color32(240, 206, 152, 255);
        HUDPizarraBatalla.Ubicar(titulo.rectTransform, new Vector2(.5f, 1), 0, -32, 466, 36);
        Image filete = HUDPizarraBatalla.NuevaImagen(panel, "Filete");
        filete.color = new Color32(172, 136, 79, 200);
        HUDPizarraBatalla.Ubicar(filete.rectTransform, new Vector2(.5f, 1), 0, -55, 460, 1);
        var recorte = new GameObject("Entradas", typeof(RectTransform), typeof(RectMask2D));
        recorte.layer = panel.gameObject.layer;
        var ventana = (RectTransform)recorte.transform;
        ventana.SetParent(panel, false);
        HUDPizarraBatalla.Estirar(ventana);
        ventana.offsetMin = new Vector2(23, 21);
        ventana.offsetMax = new Vector2(-23, -68);
        cuerpo = CrearTexto(ventana, "Rondas", TipografiaInterfaz.Detalle, 18);
        cuerpo.alignment = TextAlignmentOptions.TopLeft;
        cuerpo.textWrappingMode = TextWrappingModes.Normal;
        cuerpo.paragraphSpacing = 12;
        cuerpo.richText = true;
        cuerpo.rectTransform.anchorMin = Vector2.up;
        cuerpo.rectTransform.anchorMax = Vector2.one;
        cuerpo.rectTransform.pivot = Vector2.up;
        cuerpo.rectTransform.sizeDelta = Vector2.zero;
        lista = panel.gameObject.AddComponent<ScrollRect>();
        lista.viewport = ventana;
        lista.content = cuerpo.rectTransform;
        lista.horizontal = false;
        lista.movementType = ScrollRect.MovementType.Clamped;
        lista.scrollSensitivity = 35;
    }

    private static TextMeshProUGUI CrearTexto(RectTransform padre, string nombre, TMP_FontAsset fuente, float tamano)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.layer = padre.gameObject.layer;
        objeto.transform.SetParent(padre, false);
        var texto = objeto.GetComponent<TextMeshProUGUI>();
        if (fuente != null) TipografiaInterfaz.Asignar(texto, fuente);
        texto.fontSize = tamano;
        texto.raycastTarget = false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
        return texto;
    }

    internal void Actualizar(bool visible)
    {
        if (fondo == null || original == null || panel == null) return;
        if (!visible || !fondo.gameObject.activeInHierarchy)
        {
            if (abierto)
            {
                panel.gameObject.SetActive(false);
                fondo.enabled = fondoAnterior;
                original.enabled = textoAnterior;
                abierto = false;
            }
            return;
        }
        bool abrir = !abierto;
        if (abrir)
        {
            fondoAnterior = fondo.enabled;
            textoAnterior = original.enabled;
            panel.gameObject.SetActive(true);
            titulo.text = BitacoraTextos.T("Registro de batalla", "Battle log", "Registro de batalha", "战斗记录");
            abierto = true;
        }
        fondo.enabled = false;
        original.enabled = false;
        // Corregir la escala desigual del ancla heredada y mantener contacto con la pestaña.
        RectTransform ancla = (RectTransform)fondo.transform.parent;
        Vector3 escala = ancla.parent.lossyScale;
        float x = escala.x / Mathf.Max(.0001f, fondo.transform.lossyScale.x);
        float y = escala.y / Mathf.Max(.0001f, fondo.transform.lossyScale.y);
        panel.localScale = new Vector3(x, y, 1f);
        // Sólo compensar el desplazamiento de diseño, no el del fundido de entrada y salida.
        float centroX = (62f + panel.rect.width * .5f - ancla.anchoredPosition.x) / ancla.localScale.x;
        panel.anchoredPosition = new Vector2((centroX - posicionReposo.x) / fondo.transform.localScale.x,
            -posicionReposo.y / fondo.transform.localScale.y);
        string texto = string.IsNullOrWhiteSpace(original.text) ? BitacoraTextos.RegistroBatallaVacio : original.text;
        if (abrir || texto != cuerpo.text || cuerpo.spriteAsset != original.spriteAsset)
        {
            cuerpo.spriteAsset = original.spriteAsset;
            cuerpo.text = texto;
            cuerpo.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, cuerpo.preferredHeight + 4f);
            lista.StopMovement();
            lista.verticalNormalizedPosition = 0f;
        }
    }

    internal void Limpiar()
    {
        Actualizar(false);
        if (panel != null) Object.Destroy(panel.gameObject);
    }
}
