using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class PanelNodoRecursos : MonoBehaviour
{
    const float Ancho = 858;
    const float Margen = 45;
    const float AnchoContenido = Ancho - 2 * Margen;
    const float AnchoBoton = 172;
    const float AltoBoton = 45;
    const float AltoBotin = 68;
    const float AnchoUnion = 40;
    static readonly Color Marfil = new Color32(232, 204, 173, 255);
    static readonly Color MarfilTitulo = new Color32(241, 210, 176, 255);
    static readonly Color Laton = new Color32(192, 151, 99, 255);
    static readonly Color Oliva = new Color32(169, 181, 115, 255);
    static readonly Rect RecortePlaca = new Rect(0, 0.243f, 1, 0.521f);

    RectTransform marco;
    RectTransform lienzo;
    RectTransform separadorTitulo;
    RectTransform franjaBotin;
    RectTransform separadorPie;
    RectTransform boton;
    TextMeshProUGUI titulo;
    TextMeshProUGUI relato;
    TextMeshProUGUI materiales;
    TextMeshProUGUI suministros;
    TextMeshProUGUI descanso;
    TextMeshProUGUI continuar;
    TMP_FontAsset fuente;
    Material materialTexto;
    float alto;

    internal static PanelNodoRecursos Crear(EventosAdmin admin, TMP_FontAsset fuenteOriginal, TMP_SpriteAsset iconos)
    {
        Canvas canvas = admin.GetComponentInParent<Canvas>();
        Texture2D fondo = Resources.Load<Texture2D>("PanelEventosCampania/FondoNodoRecursos");
        Texture2D placa = Resources.Load<Texture2D>("PanelEventosCampania/PlacaDecision");
        if (canvas == null || fondo == null || placa == null)
            return null;

        RectTransform rect = CrearRect("Panel de nodo de recursos", admin.transform);
        var panel = rect.gameObject.AddComponent<PanelNodoRecursos>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.fuente = Resources.Load<TMP_FontAsset>("Fuentes/Cardo/Cardo-Regular SDF");
        if (panel.fuente == null)
            panel.fuente = fuenteOriginal;
        if (panel.fuente != null && panel.fuente.material != null)
            panel.materialTexto = CrearMaterialTexto(panel.fuente.material);

        var superficieMarco = rect.gameObject.AddComponent<RawImage>();
        superficieMarco.texture = fondo;
        superficieMarco.color = new Color32(255, 249, 241, 255);

        panel.titulo = panel.Texto(rect, "Título", 38, MarfilTitulo, FontStyles.Bold);
        panel.titulo.alignment = TextAlignmentOptions.Center;
        panel.titulo.characterSpacing = 2.2f;
        panel.separadorTitulo = panel.CrearSeparador(rect, "Filete del título", true);
        panel.relato = panel.Texto(rect, "Relato", 23, Marfil);
        panel.CrearFranjaBotin(rect, iconos);
        panel.separadorPie = panel.CrearSeparador(rect, "Filete del descanso");
        panel.descanso = panel.Texto(rect, "Bonificación de descanso", 22, Oliva);

        panel.boton = CrearRect("Continuar", rect);
        var superficie = panel.boton.gameObject.AddComponent<RawImage>();
        superficie.texture = placa;
        superficie.uvRect = RecortePlaca;
        panel.continuar = panel.Texto(panel.boton, "Acción", 24, MarfilTitulo);
        panel.continuar.alignment = TextAlignmentOptions.Center;
        panel.continuar.enableAutoSizing = true;
        panel.continuar.fontSizeMin = 15;
        panel.continuar.fontSizeMax = 24;
        Ubicar(panel.continuar.rectTransform, 10, 2, AnchoBoton - 20, AltoBoton - 4);
        panel.boton.gameObject.AddComponent<BotonEventoCampania>().Configurar(superficie, panel.continuar, admin.ElegirOpcionB);
        return panel;
    }

    internal void Mostrar(string nombre, string introduccion, string bono, string accion,
        Vector2Int rangoMateriales, Vector2Int rangoSuministros)
    {
        titulo.text = nombre;
        relato.text = introduccion.Trim();
        materiales.text = TextoRecurso(materiales, "materiales", "Materiales", rangoMateriales);
        suministros.text = TextoRecurso(suministros, "suministros", "Suministros", rangoSuministros);
        descanso.text = bono.Replace("<color=#a0e812>", "").Replace("</color>", "")
            .Replace("<b>", "").Replace("</b>", "").Trim();
        continuar.text = accion;

        float y = 23;
        float altoTitulo = Medir(titulo, AnchoContenido);
        Ubicar(titulo.rectTransform, Margen, y, AnchoContenido, altoTitulo);
        y += altoTitulo + 2;
        Ubicar(separadorTitulo, (Ancho - 372) / 2, y, 372, 1);
        y += 10;
        float altoRelato = Medir(relato, AnchoContenido);
        Ubicar(relato.rectTransform, Margen, y, AnchoContenido, altoRelato);
        y += altoRelato + 11;
        Ubicar(franjaBotin, Margen, y, AnchoContenido, AltoBotin);
        y += AltoBotin + 12;
        Ubicar(separadorPie, Margen, y, AnchoContenido, 1);
        y += 10;

        float anchoDescanso = AnchoContenido - AnchoBoton - 20;
        float altoDescanso = Medir(descanso, anchoDescanso);
        float altoPie = Mathf.Max(altoDescanso, AltoBoton);
        Ubicar(descanso.rectTransform, Margen, y + (altoPie - altoDescanso) / 2, anchoDescanso, altoDescanso);
        Ubicar(boton, Ancho - Margen - AnchoBoton, y + (altoPie - AltoBoton) / 2, AnchoBoton, AltoBoton);
        alto = y + altoPie + 28;
        AjustarMarco();
    }

    void CrearFranjaBotin(Transform padre, TMP_SpriteAsset iconos)
    {
        franjaBotin = CrearRect("Botín del nodo", padre);
        var borde = franjaBotin.gameObject.AddComponent<Image>();
        borde.color = new Color32(132, 105, 77, 225);
        borde.raycastTarget = false;

        RectTransform interior = CrearRect("Fondo del botín", franjaBotin);
        Ubicar(interior, 1, 1, AnchoContenido - 2, AltoBotin - 2);
        var fondo = interior.gameObject.AddComponent<Image>();
        fondo.color = new Color32(49, 43, 35, 255);
        fondo.raycastTarget = false;

        const float margen = 14;
        const float anchoRecurso = (AnchoContenido - AnchoUnion - 2 * margen) / 2;
        materiales = CrearTextoRecurso("Materiales", iconos, margen, anchoRecurso);
        suministros = CrearTextoRecurso("Suministros", iconos, margen + anchoRecurso + AnchoUnion, anchoRecurso);

        var union = Texto(franjaBotin, "Unión", 26, Laton);
        union.alignment = TextAlignmentOptions.Center;
        union.text = "+";
        Ubicar(union.rectTransform, (AnchoContenido - AnchoUnion) / 2, 1, AnchoUnion, AltoBotin - 2);
    }

    TextMeshProUGUI CrearTextoRecurso(string nombre, TMP_SpriteAsset iconos, float x, float ancho)
    {
        var texto = Texto(franjaBotin, nombre, 26, MarfilTitulo);
        texto.spriteAsset = iconos;
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 17;
        texto.fontSizeMax = 26;
        Ubicar(texto.rectTransform, x, 5, ancho, AltoBotin - 10);
        return texto;
    }

    static string TextoRecurso(TextMeshProUGUI texto, string icono, string clave, Vector2Int rango)
    {
        string imagen = texto.spriteAsset == null ? "" : "<size=135%><sprite name=\"" + icono + "\"></size>   ";
        return $"{imagen}{rango.x}-{rango.y} {TRADU.i.Traducir(clave)}";
    }

    RectTransform CrearSeparador(Transform padre, string nombre, bool conRombo = false)
    {
        RectTransform separador = CrearRect(nombre, padre);
        var linea = separador.gameObject.AddComponent<Image>();
        linea.color = new Color32(192, 151, 99, 145);
        linea.raycastTarget = false;

        if (conRombo)
        {
            RectTransform rombo = CrearRect("Rombo", separador);
            Ubicar(rombo, 182, -4, 8, 8);
            rombo.localRotation = Quaternion.Euler(0, 0, 45);
            var adorno = rombo.gameObject.AddComponent<Image>();
            adorno.color = Laton;
            adorno.raycastTarget = false;
        }

        return separador;
    }

    static Material CrearMaterialTexto(Material baseFuente)
    {
        // La fuente de campaña usa un trazo más grueso. Este panel tiene su propio material.
        var material = new Material(baseFuente) { name = "Cardo - Nodo de recursos" };
        material.SetFloat("_WeightNormal", 0f);
        material.SetFloat("_WeightBold", 0.28f);
        material.SetFloat("_FaceDilate", 0.01f);
        material.SetFloat("_OutlineWidth", 0.075f);
        material.SetColor("_OutlineColor", new Color32(20, 14, 10, 245));
        return material;
    }

    private void OnDestroy()
    {
        if (materialTexto != null)
            Destroy(materialTexto);
    }

    private void LateUpdate()
    {
        if (marco != null && lienzo != null && alto > 0)
            AjustarMarco();
    }

    void AjustarMarco()
    {
        Transform padre = marco.parent;
        float escala = Mathf.Min(lienzo.rect.width * 0.46f / Ancho, lienzo.rect.height * 0.34f / alto);
        Vector3 escalaLienzo = lienzo.lossyScale;
        Vector3 escalaPadre = padre.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(Ancho, alto);
        marco.localScale = new Vector3(escala * escalaLienzo.x / escalaPadre.x, escala * escalaLienzo.y / escalaPadre.y, 1);
        marco.position = lienzo.TransformPoint(lienzo.rect.center);
    }

    TextMeshProUGUI Texto(Transform padre, string nombre, float tamano, Color color, FontStyles estilo = FontStyles.Normal)
    {
        var texto = CrearRect(nombre, padre).gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            texto.font = fuente;
        if (materialTexto != null)
            texto.fontSharedMaterial = materialTexto;

        texto.fontSize = tamano;
        texto.characterSpacing = 0.3f;
        texto.fontStyle = estilo;
        texto.color = color;
        texto.lineSpacing = -12;
        texto.raycastTarget = false;
        return texto;
    }

    static float Medir(TextMeshProUGUI texto, float ancho)
    {
        return Mathf.Ceil(texto.GetPreferredValues(texto.text, ancho, 0).y) + 1;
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
