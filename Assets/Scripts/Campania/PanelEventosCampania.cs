using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class PanelEventosCampania : MonoBehaviour
{
    const float Ancho = 1430;
    const float Alto = 716;
    const float MargenContenido = 95;
    const float AnchoContenido = Ancho - 2 * MargenContenido;
    const float AltoContenido = 513;
    const float EspacioEntreDecisiones = 10;
    const float EscalaCompacta = 0.85f;
    const float AnchoRetrato = 126;
    const float AltoRetrato = 166;
    const float TamanoRelato = 28;
    const float TamanoDetalle = 26;
    const int MaxReduccionTexto = 6;

    // Recortan el margen transparente de las texturas sin alterar sus originales.
    static readonly Rect RecortePlaca = new Rect(0, 0.243f, 1, 0.521f);
    static readonly Rect RecorteRetrato = new Rect(0.031f, 0.008f, 0.940f, 0.986f);

    static readonly Color Tinta = new Color32(26, 17, 12, 255);
    static readonly Color Grabado = new Color32(70, 47, 32, 255);
    static readonly Color Marfil = new Color32(241, 210, 171, 255);

    RectTransform marco;
    RectTransform lienzo;
    RectTransform contenido;
    ScrollRect desplazamiento;
    Slider barraDesplazamiento;
    TextMeshProUGUI titulo;
    TextMeshProUGUI relato;
    TMP_FontAsset fuente;
    TMP_SpriteAsset iconos;
    Retrato retratoIzquierdo;
    Retrato retratoDerecho;
    Decision opcionA;
    Decision opcionB;
    RectTransform separador;

    internal static PanelEventosCampania Crear(EventosAdmin admin, TMP_FontAsset fuenteOriginal, TMP_SpriteAsset iconos)
    {
        Canvas canvas = admin.GetComponentInParent<Canvas>();
        Texture2D fondo = Resources.Load<Texture2D>("PanelEventosCampania/MarcoPapiro");
        Texture2D placa = Resources.Load<Texture2D>("PanelEventosCampania/PlacaDecision");
        Texture2D marcoRetrato = Resources.Load<Texture2D>("PanelEventosCampania/MarcoRetrato");
        if (canvas == null || fondo == null || placa == null || marcoRetrato == null)
            return null;

        RectTransform rect = CrearRect("Panel de eventos", admin.transform);
        var panel = rect.gameObject.AddComponent<PanelEventosCampania>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.fuente = Resources.Load<TMP_FontAsset>("Fuentes/Cardo/Cardo-Regular SDF");
        if (panel.fuente == null)
            panel.fuente = fuenteOriginal;
        panel.iconos = iconos;
        var imagen = rect.gameObject.AddComponent<RawImage>();
        imagen.texture = fondo;

        panel.titulo = panel.Texto(rect, "Título", 50, Tinta, TextAlignmentOptions.Center, FontStyles.Bold);
        Ubicar(panel.titulo.rectTransform, MargenContenido, 65, AnchoContenido, 62);
        AjustarEnCaja(panel.titulo, 36, 50);
        DibujarRegla(rect, (Ancho - 540) / 2, 128, 540);

        RectTransform visor = CrearRect("Contenido visible", rect);
        Ubicar(visor, MargenContenido, 137, AnchoContenido, AltoContenido);
        visor.gameObject.AddComponent<RectMask2D>();
        ColorSolido(visor, Color.clear).raycastTarget = true;
        panel.contenido = CrearRect("Contenido", visor);
        panel.desplazamiento = visor.gameObject.AddComponent<ScrollRect>();
        panel.desplazamiento.viewport = visor;
        panel.desplazamiento.content = panel.contenido;
        panel.desplazamiento.horizontal = false;
        panel.desplazamiento.movementType = ScrollRect.MovementType.Clamped;
        panel.desplazamiento.scrollSensitivity = 42;
        panel.CrearBarraDesplazamiento();

        panel.relato = panel.Texto(panel.contenido, "Relato", TamanoRelato, Tinta, TextAlignmentOptions.TopLeft);
        panel.retratoIzquierdo = panel.CrearRetrato(marcoRetrato);
        panel.retratoDerecho = panel.CrearRetrato(marcoRetrato);
        panel.separador = CrearRect("Separador de decisiones", panel.contenido);
        DibujarRegla(panel.separador, (AnchoContenido - 760) / 2, 0, 760);
        panel.opcionA = panel.CrearDecision("Opción A", placa, admin.ElegirOpcionA);
        panel.opcionB = panel.CrearDecision("Opción B", placa, admin.ElegirOpcionB);
        panel.AjustarMarco();
        return panel;
    }

    private void LateUpdate() => AjustarMarco();

    private void AjustarMarco()
    {
        Transform padre = marco.parent;
        float escala = EscalaCompacta * Mathf.Min(lienzo.rect.width * 0.724f / Ancho, lienzo.rect.height * 0.716f / Alto);
        Vector3 escalaLienzo = lienzo.lossyScale;
        Vector3 escalaPadre = padre.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(Ancho, Alto);
        marco.localScale = new Vector3(escala * escalaLienzo.x / escalaPadre.x, escala * escalaLienzo.y / escalaPadre.y, 1);
        marco.position = lienzo.TransformPoint(lienzo.rect.center);
    }

    internal void Mostrar(string nombreEvento, string textoRelato, string accionA, string detalleA, string accionB,
        string detalleB, Sprite imagenIzquierda, string nombreIzquierdo, Sprite imagenDerecha, string nombreDerecho)
    {
        titulo.text = nombreEvento;
        MostrarRetrato(retratoIzquierdo, imagenIzquierda, nombreIzquierdo, 20);
        MostrarRetrato(retratoDerecho, imagenDerecha, nombreDerecho, AnchoContenido - AnchoRetrato - 20);
        textoRelato = textoRelato.Replace("\n\n", "\n");

        bool tieneIzquierda = imagenIzquierda != null;
        bool tieneDerecha = imagenDerecha != null;
        float alto = 0;
        for (int reduccion = 0; reduccion <= MaxReduccionTexto; reduccion++)
        {
            relato.fontSize = TamanoRelato - reduccion;
            opcionA.Detalle.fontSize = opcionB.Detalle.fontSize = TamanoDetalle - reduccion;
            alto = DistribuirContenido(textoRelato, accionA, detalleA, accionB, detalleB, tieneIzquierda, tieneDerecha);
            if (alto <= AltoContenido)
                break;
        }

        Ubicar(contenido, 0, 0, AnchoContenido, Mathf.Max(AltoContenido, alto));
        desplazamiento.StopMovement();
        bool desborda = alto > AltoContenido;
        desplazamiento.vertical = desborda;
        desplazamiento.verticalNormalizedPosition = 1;
        barraDesplazamiento.SetValueWithoutNotify(1);
        barraDesplazamiento.gameObject.SetActive(desborda);
    }

    void CrearBarraDesplazamiento()
    {
        const float ancho = 28;
        const float alto = 154;
        const float altoAgarre = 24;
        RectTransform barra = CrearRect("Desplazamiento del evento", marco);
        Ubicar(barra, Ancho - MargenContenido + 10, 137 + (AltoContenido - alto) / 2, ancho, alto);
        ColorSolido(barra, Color.clear).raycastTarget = true;

        RectTransform pista = CrearRect("Pista", barra);
        Ubicar(pista, (ancho - 4) / 2, 0, 4, alto);
        ColorSolido(pista, new Color32(70, 47, 32, 65));

        RectTransform recorrido = CrearRect("Recorrido", barra);
        Ubicar(recorrido, 0, altoAgarre / 2, ancho, alto - altoAgarre);
        RectTransform agarre = CrearRect("Agarre", recorrido);
        agarre.sizeDelta = new Vector2(ancho, altoAgarre);

        RectTransform indicador = CrearRect("Indicador", agarre);
        Ubicar(indicador, (ancho - 8) / 2, 0, 8, altoAgarre);
        Image colorAgarre = ColorSolido(indicador, new Color32(91, 58, 37, 205));

        barraDesplazamiento = barra.gameObject.AddComponent<Slider>();
        barraDesplazamiento.direction = Slider.Direction.BottomToTop;
        barraDesplazamiento.handleRect = agarre;
        barraDesplazamiento.targetGraphic = colorAgarre;
        barraDesplazamiento.navigation = new Navigation { mode = Navigation.Mode.None };
        var colores = barraDesplazamiento.colors;
        colores.normalColor = new Color(1, 1, 1, 0.72f);
        colores.highlightedColor = Color.white;
        colores.pressedColor = Color.white;
        barraDesplazamiento.colors = colores;
        barraDesplazamiento.onValueChanged.AddListener(valor => desplazamiento.verticalNormalizedPosition = valor);
        desplazamiento.onValueChanged.AddListener(posicion => barraDesplazamiento.SetValueWithoutNotify(posicion.y));
        barra.gameObject.SetActive(false);
    }

    float DistribuirContenido(string textoRelato, string accionA, string detalleA, string accionB, string detalleB,
        bool tieneIzquierda, bool tieneDerecha)
    {
        float inicioRelato = tieneIzquierda ? 169 : 36;
        float finRelato = AnchoContenido - (tieneDerecha ? 169 : 36);
        float anchoRelato = finRelato - inicioRelato;
        relato.text = textoRelato;
        float altoRelato = relato.GetPreferredValues(textoRelato, anchoRelato, 0).y + 6;
        float altoRetratos = tieneIzquierda || tieneDerecha ? AltoRetrato : 0;
        float altoBloqueRelato = Mathf.Max(altoRelato, altoRetratos);
        Ubicar(relato.rectTransform, inicioRelato, 8 + (altoBloqueRelato - altoRelato) * 0.5f, anchoRelato, altoRelato);

        float y = 10 + altoBloqueRelato;
        Ubicar(separador, 0, y + 6, AnchoContenido, 8);
        y += 20;
        bool dosAcciones = !string.IsNullOrEmpty(accionA) && !string.IsNullOrEmpty(accionB);
        y += MostrarDecision(opcionA, accionA, detalleA, y, dosAcciones);
        y += MostrarDecision(opcionB, accionB, detalleB, y, dosAcciones);

        return y - EspacioEntreDecisiones; // La última fila no necesita el espacio entre decisiones.
    }

    Decision CrearDecision(string nombre, Texture2D placa, UnityEngine.Events.UnityAction alPulsar)
    {
        RectTransform fila = CrearRect(nombre, contenido);
        Bordes(fila, Grabado, 0);
        Bordes(fila, new Color32(99, 69, 47, 170), 5);
        var detalle = Texto(fila, "Consecuencias", TamanoDetalle, Tinta, TextAlignmentOptions.MidlineLeft);
        RectTransform soporte = CrearRect("Placa", fila);
        var superficie = soporte.gameObject.AddComponent<RawImage>();
        superficie.texture = placa;
        superficie.uvRect = RecortePlaca;
        var sombra = soporte.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color32(20, 10, 5, 115);
        sombra.effectDistance = new Vector2(1, -3);

        var etiqueta = Texto(soporte, "Acción", 26, Marfil, TextAlignmentOptions.Center, FontStyles.Bold);
        AjustarEnCaja(etiqueta, 16, 26);
        soporte.gameObject.AddComponent<BotonEventoCampania>().Configurar(superficie, etiqueta, alPulsar);
        return new Decision(fila, detalle, soporte, etiqueta);
    }

    static float MostrarDecision(Decision opcion, string accion, string detalle, float y, bool dosAcciones)
    {
        bool visible = !string.IsNullOrEmpty(accion);
        opcion.Fila.gameObject.SetActive(visible);
        if (!visible)
            return 0;

        bool tieneDetalle = !string.IsNullOrWhiteSpace(detalle);
        const float anchoBoton = 196;
        const float anchoDetalle = AnchoContenido - anchoBoton - 82;
        opcion.Detalle.text = detalle;
        float alto = Mathf.Max(70, opcion.Detalle.GetPreferredValues(detalle ?? "", anchoDetalle, 0).y + 24);
        Ubicar(opcion.Fila, 0, y, AnchoContenido, alto);
        Ubicar(opcion.Detalle.rectTransform, 32, 8, anchoDetalle, alto - 16);
        float xBoton = tieneDetalle || dosAcciones ? AnchoContenido - anchoBoton - 25 : (AnchoContenido - anchoBoton) / 2;
        Ubicar(opcion.Soporte, xBoton, (alto - 54) / 2, anchoBoton, 54);
        Ubicar(opcion.Etiqueta.rectTransform, 13, 4, anchoBoton - 26, 46);
        opcion.Etiqueta.text = accion;
        return alto + EspacioEntreDecisiones;
    }

    Retrato CrearRetrato(Texture2D textura)
    {
        RectTransform marcoRetrato = CrearRect("Participante", contenido);
        var fondo = marcoRetrato.gameObject.AddComponent<RawImage>();
        fondo.texture = textura;
        fondo.uvRect = RecorteRetrato;
        fondo.raycastTarget = false;
        RectTransform area = CrearRect("Retrato", marcoRetrato);
        Ubicar(area, 15, 16, 96, 116);
        area.gameObject.AddComponent<RectMask2D>();
        var imagen = CrearRect("Imagen", area).gameObject.AddComponent<Image>();
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
        Ubicar(imagen.rectTransform, 0, 0, 96, 116);
        var nombre = Texto(marcoRetrato, "Nombre", 22, Marfil, TextAlignmentOptions.Center, FontStyles.Bold);
        AjustarEnCaja(nombre, 14, 22);
        Ubicar(nombre.rectTransform, 12, 134, 102, 25);
        return new Retrato(marcoRetrato, imagen, nombre);
    }

    static void MostrarRetrato(Retrato retrato, Sprite imagen, string nombre, float x)
    {
        retrato.Marco.gameObject.SetActive(imagen != null);
        retrato.Imagen.sprite = imagen;
        retrato.Nombre.text = nombre;
        Ubicar(retrato.Marco, x, 8, AnchoRetrato, AltoRetrato);
    }

    TextMeshProUGUI Texto(Transform padre, string nombre, float tamano, Color tinta,
        TextAlignmentOptions alineacion, FontStyles estilo = FontStyles.Normal)
    {
        var texto = CrearRect(nombre, padre).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            texto.font = fuente;
        texto.spriteAsset = iconos;
        texto.fontSize = tamano;
        texto.lineSpacing = -12;
        texto.color = tinta;
        texto.alignment = alineacion;
        texto.fontStyle = estilo;
        texto.raycastTarget = false;
        return texto;
    }

    static void AjustarEnCaja(TextMeshProUGUI texto, float minimo, float maximo)
    {
        texto.enableAutoSizing = true;
        texto.fontSizeMin = minimo;
        texto.fontSizeMax = maximo;
    }

    static void DibujarRegla(RectTransform padre, float x, float y, float ancho)
    {
        RectTransform regla = CrearRect("Filete", padre);
        Ubicar(regla, x, y, ancho, 1.5f);
        ColorSolido(regla, Grabado);
        RectTransform rombo = CrearRect("Rombo", padre);
        Ubicar(rombo, x + ancho / 2 - 4, y - 3, 8, 8);
        rombo.localRotation = Quaternion.Euler(0, 0, 45);
        ColorSolido(rombo, Grabado);
    }

    static void Bordes(RectTransform padre, Color color, float margen)
    {
        for (int lado = 0; lado < 4; lado++)
        {
            RectTransform borde = CrearRect("Filete", padre);
            ColorSolido(borde, color);
            bool horizontal = lado < 2;
            float ancla = lado % 2;
            borde.anchorMin = horizontal ? new Vector2(0, ancla) : new Vector2(ancla, 0);
            borde.anchorMax = horizontal ? new Vector2(1, ancla) : new Vector2(ancla, 1);
            float inicio = ancla == 0 ? margen : -margen - 1.5f;
            Vector2 minimo = horizontal ? new Vector2(margen, inicio) : new Vector2(inicio, margen);
            Vector2 maximo = horizontal ? new Vector2(-margen, inicio + 1.5f) : new Vector2(inicio + 1.5f, -margen);
            borde.offsetMin = minimo;
            borde.offsetMax = maximo;
        }
    }

    static Image ColorSolido(RectTransform rect, Color color)
    {
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    static RectTransform CrearRect(string nombre, Transform padre)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        return rect;
    }

    static void Ubicar(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    sealed class Decision
    {
        internal readonly RectTransform Fila;
        internal readonly TextMeshProUGUI Detalle;
        internal readonly RectTransform Soporte;
        internal readonly TextMeshProUGUI Etiqueta;

        internal Decision(RectTransform fila, TextMeshProUGUI detalle, RectTransform soporte, TextMeshProUGUI etiqueta)
        {
            Fila = fila;
            Detalle = detalle;
            Soporte = soporte;
            Etiqueta = etiqueta;
        }
    }

    sealed class Retrato
    {
        internal readonly RectTransform Marco;
        internal readonly Image Imagen;
        internal readonly TextMeshProUGUI Nombre;

        internal Retrato(RectTransform marco, Image imagen, TextMeshProUGUI nombre)
        {
            Marco = marco;
            Imagen = imagen;
            Nombre = nombre;
        }
    }
}
