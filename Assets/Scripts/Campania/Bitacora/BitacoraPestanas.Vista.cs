using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class BitacoraPestanas
{
    private void AbrirDetalle(int indice, string nombre)
    {
        for (int i = 0; i < filas.Count; i++)
        {
            filas[i].fondo.color = i == indice ? Seleccion : Color.clear;
            filas[i].marca.enabled = i == indice;
        }
        if (!EnBatalla && indice >= 0 && indice < filas.Count && lista.gameObject.activeInHierarchy)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(lista);
            var fila = filas[indice].fondo.rectTransform;
            var ventana = scrollLista.viewport;
            float desde = ventana.InverseTransformPoint(fila.TransformPoint(fila.rect.min)).y;
            float hasta = ventana.InverseTransformPoint(fila.TransformPoint(fila.rect.max)).y;
            float ajuste = Mathf.Max(0, ventana.rect.yMin - desde) + Mathf.Min(0, ventana.rect.yMax - hasta);
            if (Mathf.Abs(ajuste) > .01f)
            {
                scrollLista.StopMovement();
                lista.anchoredPosition += Vector2.up * ajuste;
            }
        }
        tituloDetalle.text = nombre;
        Limpiar(detalle);
        Reiniciar(scrollDetalle);
    }

    private void CrearFila(string nombre, Action seleccionar, string nota = null)
    {
        Image fondo = Imagen("Entrada", lista, Color.clear);
        fondo.gameObject.AddComponent<LayoutElement>().minHeight = nota == null ? 55 : 72;
        Image marca = Imagen("Seleccion", fondo.rectTransform, Bordo);
        Boton(fondo, () =>
        {
            if (!marca.enabled)
                PasarPagina();
            seleccionar();
        });
        marca.transform.SetAsLastSibling();
        marca.rectTransform.anchorMin = Vector2.zero;
        marca.rectTransform.anchorMax = new Vector2(0, 1);
        marca.rectTransform.offsetMin = new Vector2(0, 3);
        marca.rectTransform.offsetMax = new Vector2(6, -3);
        var texto = Texto(fondo.rectTransform, nombre, 30, nota == null ? FontStyles.Normal : FontStyles.Bold);
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 22;
        texto.fontSizeMax = 30;
        Interior(texto.rectTransform, 18, 0, 8, nota == null ? 0 : 28);
        if (nota != null)
        {
            var sub = Texto(fondo.rectTransform, nota, 23, FontStyles.Italic, color: Tenue);
            Interior(sub.rectTransform, 18, 37, 8, 3);
        }

        Image linea = Imagen("Raya", fondo.rectTransform, Raya);
        linea.rectTransform.anchorMin = Vector2.zero;
        linea.rectTransform.anchorMax = new Vector2(1, 0);
        linea.rectTransform.offsetMin = Vector2.zero;
        linea.rectTransform.offsetMax = new Vector2(0, 1);
        filas.Add((fondo, marca));
    }

    private RectTransform DatosConIlustracion(Sprite sprite, float ancho, float alto, bool bestiario = false)
    {
        if (sprite == null)
            return detalle;
        RectTransform grupo = Rect("IlustracionYDatos", detalle);
        grupo.gameObject.AddComponent<LayoutElement>().minHeight = alto;
        Image ilustracion = Imagen("Ilustracion", grupo, Color.white);
        ilustracion.sprite = sprite;
        ilustracion.preserveAspect = true;
        if (bestiario)
        {
            ilustracion.color = Tinta;
            if (grafitoBestiario != null) ilustracion.material = grafitoBestiario;
        }
        else if (EnBatalla && grafito != null)
            ilustracion.material = grafito;
        Caja(ilustracion.rectTransform, 0, 0, ancho, alto);
        RectTransform datos = Rect("Datos", grupo);
        Interior(datos, ancho + 23);
        var columna = Columna(datos, 0);
        columna.childAlignment = TextAnchor.MiddleLeft;
        return datos;
    }

    private void Estudio(string etiqueta, string valor, int nivel)
    {
        Dato(detalle, etiqueta, valor);
        RectTransform renglon = Rect("MarcasDeEstudio", detalle);
        renglon.gameObject.AddComponent<LayoutElement>().minHeight = 20;
        for (int i = 0; i < BestiarioReglas.NivelMaximo; i++)
        {
            RectTransform marca = Imagen("Marca", renglon, i < nivel ? Bordo : Raya).rectTransform;
            marca.anchorMin = marca.anchorMax = new Vector2(1, 0.5f);
            marca.sizeDelta = new Vector2(11, 11);
            marca.anchoredPosition = new Vector2(-8 - (BestiarioReglas.NivelMaximo - 1 - i) * 22, 0);
            marca.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }

    private void Dato(RectTransform padre, string etiqueta, string valor)
    {
        RectTransform linea = Rect("Dato", padre);
        var layout = linea.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var nombre = Texto(linea, etiqueta, 23);
        nombre.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        var cifra = Texto(linea, valor, 23, FontStyles.Bold, HorizontalAlignmentOptions.Right);
        cifra.font = TipografiaInterfaz.Datos;
        cifra.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        Separador(padre, 4);
    }

    private TextMeshProUGUI Parrafo(RectTransform padre, string texto, float tamano, FontStyles estilo = FontStyles.Normal, Color? color = null)
    {
        var parrafo = Texto(padre, texto, tamano, estilo, color: color);
        parrafo.verticalAlignment = VerticalAlignmentOptions.Top;
        parrafo.lineSpacing = 2;
        return parrafo;
    }

    private TMP_FontAsset Fuente()
    {
        return fuente ?? log.PlantillaTexto?.font ?? TMP_Settings.defaultFontAsset;
    }

    private TextMeshProUGUI Texto(Transform padre, string contenido, float tamano, FontStyles estilo = FontStyles.Normal,
        HorizontalAlignmentOptions alineacion = HorizontalAlignmentOptions.Left, Color? color = null)
    {
        var texto = Rect("Texto", padre).gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = estilo == FontStyles.Bold && tamano >= 27 ? TipografiaInterfaz.Nombre : Fuente();
        texto.raycastTarget = false;
        texto.fontSize = tamano;
        texto.fontStyle = estilo;
        texto.color = color ?? Tinta;
        texto.horizontalAlignment = alineacion;
        texto.verticalAlignment = VerticalAlignmentOptions.Middle;
        texto.text = contenido;
        if (!EnBatalla) EscaladoFuentesGlobal.PrepararAntesDeDibujar(texto);
        return texto;
    }

    private static Button Boton(Image imagen, Action accion)
    {
        imagen.raycastTarget = true;
        Image sobre = Imagen("Hover", imagen.rectTransform, Color.white);
        sobre.sprite = imagen.sprite;
        Interior(sobre.rectTransform);
        var boton = imagen.gameObject.AddComponent<Button>();
        boton.enabled = false;
        boton.targetGraphic = sobre;
        boton.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colores = boton.colors;
        colores.normalColor = Color.clear;
        colores.highlightedColor = ViajeOscuro ? new Color32(255, 198, 118, 38) : new Color32(131, 83, 57, 27);
        colores.pressedColor = Seleccion;
        colores.selectedColor = Color.clear;
        colores.fadeDuration = 0.08f;
        boton.colors = colores;
        boton.enabled = true;
        boton.onClick.AddListener(() => accion());
        return boton;
    }

    private static ScrollRect CrearScroll(RectTransform hoja, float arriba, out RectTransform contenido)
    {
        RectTransform raizScroll = Rect("Scroll", hoja);
        Interior(raizScroll, arriba: arriba);
        Image area = Imagen("Viewport", raizScroll, Color.clear);
        area.raycastTarget = true;
        Interior(area.rectTransform, derecha: 13);
        area.gameObject.AddComponent<RectMask2D>();
        contenido = Rect("Contenido", area.rectTransform);
        contenido.anchorMin = new Vector2(0, 1);
        contenido.anchorMax = Vector2.one;
        contenido.pivot = new Vector2(0.5f, 1);
        contenido.sizeDelta = Vector2.zero;
        contenido.anchoredPosition = Vector2.zero;
        Columna(contenido, 6);
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = raizScroll.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = area.rectTransform;
        scroll.content = contenido;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 47f;

        Image pista = Imagen("Pista", raizScroll, new Color32(92, 67, 50, 34));
        pista.rectTransform.anchorMin = new Vector2(1, 0);
        pista.rectTransform.anchorMax = Vector2.one;
        pista.rectTransform.offsetMin = new Vector2(-6, 2);
        pista.rectTransform.offsetMax = new Vector2(0, -2);
        pista.raycastTarget = true;
        var scrollbar = pista.gameObject.AddComponent<Scrollbar>();
        var carril = Rect("Carril", pista.rectTransform);
        Interior(carril);
        Image tirador = Imagen("Tirador", carril, ViajeOscuro ? LibroUI.Oro : new Color32(115, 72, 61, 184));
        tirador.raycastTarget = true;
        Interior(tirador.rectTransform);
        scrollbar.handleRect = tirador.rectTransform;
        scrollbar.targetGraphic = tirador;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private static VerticalLayoutGroup Columna(RectTransform contenedor, float espacio)
    {
        var layout = contenedor.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = espacio;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return layout;
    }

    private static void Reiniciar(ScrollRect scroll)
    {
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    private static void Limpiar(RectTransform contenedor)
    {
        for (int i = contenedor.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contenedor.GetChild(i);
            hijo.gameObject.SetActive(false);
            Destroy(hijo.gameObject);
        }
    }

    private static void Linea(RectTransform padre, float arriba)
    {
        var linea = Imagen("Raya", padre, Raya).rectTransform;
        linea.anchorMin = new Vector2(0, 1);
        linea.anchorMax = Vector2.one;
        linea.offsetMin = new Vector2(0, -arriba - 1);
        linea.offsetMax = new Vector2(0, -arriba);
    }

    private static void Separador(RectTransform padre, float alto)
    {
        RectTransform separador = Rect("Separador", padre);
        separador.gameObject.AddComponent<LayoutElement>().minHeight = alto;
        Linea(separador, alto * 0.5f);
    }

    private static RectTransform Rect(string nombre, Transform padre)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        return rect;
    }

    private static Image Imagen(string nombre, Transform padre, Color color)
    {
        Image imagen = Rect(nombre, padre).gameObject.AddComponent<Image>();
        imagen.raycastTarget = false;
        imagen.color = color;
        return imagen;
    }

    private static void Caja(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private static void Interior(RectTransform rect, float izquierda = 0, float arriba = 0, float derecha = 0, float abajo = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(izquierda, abajo);
        rect.offsetMax = new Vector2(-derecha, -arriba);
    }
}

