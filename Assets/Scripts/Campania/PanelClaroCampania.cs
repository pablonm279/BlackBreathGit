using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class PanelClaroCampania : MonoBehaviour
{
    const float Ancho = 844;
    const float Margen = 42;
    const float AnchoContenido = Ancho - Margen * 2;
    const float AnchoBoton = 176;
    const float AltoBoton = 45;
    static readonly Color Marfil = new Color32(239, 224, 193, 255);
    static readonly Color Verde = new Color32(191, 207, 131, 255);

    RectTransform marco;
    RectTransform lienzo;
    RectTransform recuadro;
    RectTransform rellenoRecuadro;
    RectTransform boton;
    TextMeshProUGUI titulo;
    TextMeshProUGUI relato;
    TextMeshProUGUI esperanza;
    TextMeshProUGUI encabezadoDescanso;
    TextMeshProUGUI beneficios;
    TextMeshProUGUI continuar;
    TMP_FontAsset fuente;
    Material materialTexto;
    float alto;

    internal static PanelClaroCampania Crear(EventosAdmin admin, TMP_FontAsset fuenteOriginal, TMP_SpriteAsset iconos)
    {
        Canvas canvas = admin.GetComponentInParent<Canvas>();
        Texture2D fondo = Resources.Load<Texture2D>("PanelEventosCampania/FondoClaro");
        Texture2D placa = Resources.Load<Texture2D>("PanelEventosCampania/PlacaDecision");
        if (canvas == null || fondo == null || placa == null)
            return null;

        RectTransform rect = CrearRect("Panel del claro", admin.transform);
        var panel = rect.gameObject.AddComponent<PanelClaroCampania>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.fuente = Resources.Load<TMP_FontAsset>("Fuentes/Cardo/Cardo-Regular SDF");
        if (panel.fuente == null)
            panel.fuente = fuenteOriginal;
        if (panel.fuente != null && panel.fuente.material != null)
        {
            panel.materialTexto = new Material(panel.fuente.material) { name = "Cardo - Claro" };
            panel.materialTexto.SetFloat("_WeightNormal", 0f);
            panel.materialTexto.SetFloat("_WeightBold", 0.28f);
            panel.materialTexto.SetFloat("_FaceDilate", 0.01f);
        }

        RectTransform soporte = CrearCapa(rect, "Base de pizarra", 5);
        ColorSolido(soporte, new Color32(29, 35, 25, 255));
        CrearCapa(rect, "Marco de bronce", 0).gameObject.AddComponent<RawImage>().texture = fondo;
        panel.titulo = panel.CrearTexto(rect, "Título", 39, Marfil, FontStyles.Bold);
        panel.relato = panel.CrearTexto(rect, "Relato", 25, Marfil);
        panel.esperanza = panel.CrearTexto(rect, "Esperanza", 29, Verde, FontStyles.Bold);
        panel.esperanza.spriteAsset = iconos;
        panel.encabezadoDescanso = panel.CrearTexto(rect, "Descansar en el claro", 25, Marfil);

        panel.recuadro = CrearRect("Recuadro de descanso", rect);
        ColorSolido(panel.recuadro, new Color32(119, 126, 64, 215));
        panel.rellenoRecuadro = CrearRect("Fondo de descanso", panel.recuadro);
        ColorSolido(panel.rellenoRecuadro, new Color32(27, 35, 23, 255));
        panel.beneficios = panel.CrearTexto(panel.recuadro, "Beneficios", 24, Marfil);

        panel.boton = CrearRect("Continuar", rect);
        var superficie = panel.boton.gameObject.AddComponent<RawImage>();
        superficie.texture = placa;
        superficie.uvRect = new Rect(0, 0.243f, 1, 0.521f);
        panel.continuar = panel.CrearTexto(panel.boton, "Acción", 24, Marfil);
        panel.continuar.alignment = TextAlignmentOptions.Center;
        panel.continuar.enableAutoSizing = true;
        panel.continuar.fontSizeMin = 15;
        panel.continuar.fontSizeMax = 24;
        Ubicar(panel.continuar.rectTransform, 10, 2, AnchoBoton - 20, AltoBoton - 4);
        panel.boton.gameObject.AddComponent<BotonEventoCampania>().Configurar(superficie, panel.continuar, admin.ElegirOpcionB);
        return panel;
    }

    internal bool Mostrar(string nombre, string introduccion, string efectos, string accion)
    {
        string[] textoEfectos = efectos.Replace("<color=#a0e812>", "").Replace("</color>", "")
            .Replace("<b>", "").Replace("</b>", "")
            .Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (textoEfectos.Length < 3)
            return false;

        titulo.text = nombre;
        relato.text = introduccion.Trim();
        string icono = esperanza.spriteAsset != null ? "<size=135%><sprite name=\"esperanza\"></size>  " : "";
        esperanza.text = icono + textoEfectos[0].Trim();
        encabezadoDescanso.text = textoEfectos[1].Trim();
        for (int i = 2; i < textoEfectos.Length; i++)
            textoEfectos[i] = "•  " + textoEfectos[i].Trim().TrimStart('-', '—', '–').TrimStart();
        beneficios.text = string.Join("\n", textoEfectos, 2, textoEfectos.Length - 2);
        continuar.text = accion;

        float y = 23;
        y += UbicarTexto(titulo, Margen, y, AnchoContenido) + 3;
        y += UbicarTexto(relato, Margen, y, AnchoContenido) + 10;
        y += UbicarTexto(esperanza, Margen, y, AnchoContenido) + 8;
        y += UbicarTexto(encabezadoDescanso, Margen, y, AnchoContenido) + 6;
        float altoBeneficios = UbicarTexto(beneficios, 15, 9, AnchoContenido - 30) + 18;
        Ubicar(recuadro, Margen, y, AnchoContenido, altoBeneficios);
        Ubicar(rellenoRecuadro, 2, 2, AnchoContenido - 4, altoBeneficios - 4);
        y += altoBeneficios + 13;
        Ubicar(boton, Ancho - Margen - AnchoBoton, y, AnchoBoton, AltoBoton);
        alto = y + AltoBoton + 22;
        AjustarMarco();
        return true;
    }

    void LateUpdate()
    {
        if (marco != null && lienzo != null && alto > 0)
            AjustarMarco();
    }

    void OnDestroy()
    {
        if (materialTexto != null)
            Destroy(materialTexto);
    }

    void AjustarMarco()
    {
        Transform padre = marco.parent;
        float escala = Mathf.Min(lienzo.rect.width * 0.47f / Ancho, lienzo.rect.height * 0.47f / alto);
        Vector3 escalaLienzo = lienzo.lossyScale;
        Vector3 escalaPadre = padre.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(Ancho, alto);
        marco.localScale = new Vector3(escala * escalaLienzo.x / escalaPadre.x, escala * escalaLienzo.y / escalaPadre.y, 1);
        marco.position = lienzo.TransformPoint(lienzo.rect.center);
    }

    TextMeshProUGUI CrearTexto(Transform padre, string nombre, float tamano, Color color, FontStyles estilo = FontStyles.Normal)
    {
        var texto = CrearRect(nombre, padre).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            texto.font = fuente;
        if (materialTexto != null)
            texto.fontSharedMaterial = materialTexto;
        texto.fontSize = tamano;
        texto.fontStyle = estilo;
        texto.lineSpacing = -12;
        texto.color = color;
        texto.raycastTarget = false;
        return texto;
    }

    static float UbicarTexto(TextMeshProUGUI texto, float x, float y, float ancho)
    {
        float altura = Mathf.Ceil(texto.GetPreferredValues(texto.text, ancho, 0).y) + 1;
        Ubicar(texto.rectTransform, x, y, ancho, altura);
        return altura;
    }

    static void ColorSolido(RectTransform rect, Color color)
    {
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
    }

    static RectTransform CrearCapa(Transform padre, string nombre, float margen)
    {
        RectTransform capa = CrearRect(nombre, padre);
        capa.anchorMin = Vector2.zero;
        capa.anchorMax = Vector2.one;
        capa.offsetMin = new Vector2(margen, margen);
        capa.offsetMax = new Vector2(-margen, -margen);
        return capa;
    }

    static RectTransform CrearRect(string nombre, Transform padre)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        return rect;
    }

    static void Ubicar(RectTransform rect, float x, float y, float ancho, float altura)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, altura);
    }
}
