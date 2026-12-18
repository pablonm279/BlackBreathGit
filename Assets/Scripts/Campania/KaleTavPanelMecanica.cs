using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class KaleTavPanelMecanica : MonoBehaviour
{
    internal const float Ancho = 588f;
    internal const float Margen = 28f;
    internal static readonly Color Tinta = new Color32(229, 223, 212, 255);
    internal static readonly Color Laton = new Color32(211, 179, 137, 255);
    internal static readonly Color Brasa = new Color32(227, 111, 74, 255);
    static readonly Color Costura = new Color32(107, 81, 65, 255);

    readonly TMP_Text[] encabezados = new TMP_Text[3];
    readonly TMP_Text[] parrafos = new TMP_Text[3];
    readonly RectTransform[] separadores = new RectTransform[3];
    readonly Image[] brasas = new Image[KaleTavRituales.FuerzaMaxima];
    RectTransform panel;
    RectTransform canvas;
    RectTransform ancla;
    TMP_Text titulo;
    TMP_Text estadoFuerza;
    TMP_FontAsset cardo;
    TMP_FontAsset fuenteBitacoraLocal;
    int idioma = -1;
    int fuerza = -1;

    internal static KaleTavPanelMecanica Crear(AtributosZona zona, TMP_FontAsset fuenteLocal)
    {
        var letrero = zona != null ? zona.txtNombreZona : null;
        if (letrero == null || letrero.canvas == null
            || !(letrero.canvas.transform is RectTransform lienzo)
            || !(letrero.transform.parent is RectTransform anclaZona)) return null;

        var raiz = NuevoRect("Panel de rituales Kale'Tav", lienzo);
        raiz.gameObject.SetActive(false);
        var vista = raiz.gameObject.AddComponent<KaleTavPanelMecanica>();
        vista.Construir(raiz, lienzo, anclaZona, fuenteLocal);
        return vista;
    }

    void Construir(RectTransform raiz, RectTransform lienzo, RectTransform anclaZona, TMP_FontAsset fuenteLocal)
    {
        panel = raiz;
        canvas = lienzo;
        ancla = anclaZona;
        fuenteBitacoraLocal = fuenteLocal;
        cardo = TipografiaInterfaz.Detalle;
        ConstruirMarco(panel);

        var sello = Imagen("Sello Kale'Tav", panel, Color.white);
        sello.sprite = Resources.Load<Sprite>("Imagenes/Estado_fuerza_kaletav");
        sello.preserveAspect = true;
        sello.enabled = sello.sprite != null;
        Colocar(sello.rectTransform, Margen, 18f, 48f, 54f);

        titulo = Texto("Título", 29f, Tinta, FontStyles.Bold);
        Colocar(titulo.rectTransform, 86f, 23f, 308f, 44f);
        Colocar(Imagen("Campo de fuerza", panel, new Color32(44, 32, 30, 255)).rectTransform, 415f, 20f, 148f, 50f);
        estadoFuerza = Texto("Fuerza actual", 18f, Laton, FontStyles.Bold);
        estadoFuerza.alignment = TextAlignmentOptions.Top;
        Colocar(estadoFuerza.rectTransform, 421f, 25f, 136f, 24f);
        for (int i = 0; i < brasas.Length; i++)
        {
            brasas[i] = Imagen("Nivel de fuerza", panel, Brasa);
            Colocar(brasas[i].rectTransform, 431f + 30f * i, 54f, 26f, 4f);
        }

        for (int i = 0; i < parrafos.Length; i++)
        {
            separadores[i] = Imagen("Separador de sección", panel, new Color32(80, 65, 54, 255)).rectTransform;
            encabezados[i] = Texto("Encabezado de sección", 19f, i == 2 ? Brasa : Laton, FontStyles.Bold);
            parrafos[i] = Texto("Regla del Paso", 20f, Tinta);
        }
    }

    internal static void ConstruirMarco(RectTransform panel)
    {
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.pivot = new Vector2(0f, 1f);

        Color hierro = new Color32(23, 24, 25, 255);
        var pizarra = Resources.Load<Sprite>("Imagenes/kaletav_marco_pizarra");
        if (pizarra == null)
        {
            Rellenar(Imagen("Marco biselado", panel, Costura).rectTransform, 0f);
            Rellenar(Imagen("Hierro ennegrecido", panel, hierro).rectTransform, 2f);
            Rellenar(Imagen("Bisel interior", panel, new Color32(55, 46, 41, 255)).rectTransform, 6f);
        }
        var hoja = Imagen("Fondo de lectura", panel, Color.white);
        LibroDocumento.Vestir(hoja, "Ruta", 5);
        Rellenar(hoja.rectTransform, 7f);
        LibroDocumento.Vincular(panel,"Ruta");
        Colocar(Imagen("Filo de cobre", panel, new Color32(147, 77, 55, 255)).rectTransform, 18f, 7f, Ancho - 36f, 2f);
        Colocar(Imagen("Cabecera", panel, hierro).rectTransform, 8f, 9f, Ancho - 16f, 71f);

        if (pizarra != null)
        {
            var marco = Imagen("Pizarra y brasas", panel, Color.white);
            marco.sprite = pizarra;
            marco.type = Image.Type.Sliced;
            marco.fillCenter = false;
            Rellenar(marco.rectTransform, 0f);
            // El rescoldo sobresale del borde superior sin ocupar espacio de lectura.
            marco.rectTransform.offsetMax = new Vector2(0f, 12f);
        }
    }

    internal void Mostrar()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Actualizar();
    }

    void LateUpdate()
    {
        if (!KaleTavRituales.EstaEnPasoVientoHelado() || ancla == null || !ancla.gameObject.activeInHierarchy)
        {
            gameObject.SetActive(false);
            return;
        }

        Actualizar();
    }

    void Actualizar()
    {
        int idiomaActual = BitacoraTextos.Idioma;
        if (idiomaActual != idioma)
        {
            idioma = idiomaActual;
            fuerza = -1;
            ActualizarTexto();
        }

        int fuerzaActual = KaleTavRituales.FuerzaActual;
        if (fuerzaActual != fuerza)
        {
            fuerza = fuerzaActual;
            estadoFuerza.text = T("Fuerza", "Strength", "Força", "力量") + $" {fuerza} / {KaleTavRituales.FuerzaMaxima}";
            for (int i = 0; i < brasas.Length; i++)
                brasas[i].color = i < fuerza ? Brasa : new Color32(91, 62, 52, 255);
        }

        PosicionarBajoLaBarra(panel, canvas, ancla);
    }

    internal static void PosicionarBajoLaBarra(RectTransform panel, RectTransform canvas, RectTransform ancla)
    {
        Vector2 tamaño = panel.sizeDelta;
        Rect area = canvas.rect;
        // La cabecera de viaje mueve el sello sin mover el contenedor del
        // nombre. Medir el aro visible y la banda en el mismo espacio del panel.
        var barra = canvas.Find("V2-BarraSuperior") ?? ancla.parent;
        var aro = barra ? barra.Find("Región") as RectTransform : null;
        var banda = barra ? barra.Find("Cuero de viaje") as RectTransform : null;
        var referencia = aro && aro.gameObject.activeInHierarchy ? aro : ancla;
        Vector2 esquina = canvas.InverseTransformPoint(referencia.TransformPoint(referencia.rect.xMin, referencia.rect.yMin, 0f));
        float borde = esquina.y;
        if (banda && banda.gameObject.activeInHierarchy)
            borde = Mathf.Min(borde, canvas.InverseTransformPoint(banda.TransformPoint(0f, banda.rect.yMin, 0f)).y);

        // Reservar los 12 puntos del rescoldo que sobresale del marco y 16 de aire.
        const float margen = 12f;
        float y = Mathf.Min(borde, area.yMax) - 28f;
        float escala = Mathf.Min(.8f, (area.width - 2f * margen) / Mathf.Max(1f, tamaño.x));
        escala = Mathf.Max(.1f, Mathf.Min(escala, (y - area.yMin - margen) / Mathf.Max(1f, tamaño.y)));
        panel.localScale = new Vector3(escala, escala, 1f);
        float x = Mathf.Clamp(esquina.x, area.xMin + margen, area.xMax - tamaño.x * escala - margen);
        panel.anchoredPosition = new Vector2(x, y) - area.center;
    }

    void ActualizarTexto()
    {
        TMP_FontAsset fuente = (idioma == TRADU.IdiomaChinoSimplificado ? fuenteBitacoraLocal : cardo)
            ?? fuenteBitacoraLocal ?? TMP_Settings.defaultFontAsset;
        titulo.font = TipografiaInterfaz.Nombre;
        estadoFuerza.font = TipografiaInterfaz.Datos;
        titulo.text = T("Rituales Kale’Tav", "Kale’Tav Rituals", "Rituais Kale’Tav", "凯尔塔夫仪式");
        encabezados[0].text = T("Rituales del Paso", "Rituals of the Pass", "Rituais do Passo", "山口仪式");
        parrafos[0].text = T(
            "Los Kale’Tav saben que el Aliento Negro se acerca. Ignoran qué es y cómo combatirlo. Hacen rituales para fortalecerse antes de su llegada. Sus tambores delatan los nodos rituales. La Fuerza empieza en <b>1</b> y cada ritual completado suma <b>1</b>, hasta <b>4</b>.",
            "The Kale’Tav know the Black Breath is coming. Unsure what it is or how to fight it, they perform rituals to grow stronger before it arrives. Their drums reveal ritual nodes. Strength starts at <b>1</b>. Each completed ritual adds <b>1</b>, up to <b>4</b>.",
            "Os Kale’Tav sabem que o Sopro Negro se aproxima. Desconhecem sua natureza e como enfrentá-lo. Realizam rituais para se fortalecer antes de sua chegada. Seus tambores revelam os nós rituais. A Força começa em <b>1</b>. Cada ritual concluído soma <b>1</b>, até <b>4</b>.",
            "凯尔塔夫人知道黑色吐息正在逼近。他们不清楚它究竟是什么，也不知道该如何对抗。为了在它到来前变得更强，他们举行仪式。鼓声会暴露仪式节点。初始力量为<b>1</b>。每完成一场仪式，力量增加<b>1</b>，上限为<b>4</b>。");

        encabezados[1].text = T("Poder de la tribu", "Tribal power", "Poder da tribo", "部族之力");
        parrafos[1].text = T(
            "Por punto, los guerreros ganan <b>+10% de daño y de vida</b>, <b>+1 a las TS de Mental y Fortaleza</b> y <b>−3 de Resistencia Divina</b>.",
            "Per point, warriors gain <b>+10% damage and health</b>, <b>+1 to Mental and Fortitude Saves</b> and <b>−3 Divine Resistance</b>.",
            "Por ponto, os guerreiros ganham <b>+10% de dano e vida</b>, <b>+1 nos TS de Mental e Fortitude</b> e <b>−3 de Resistência Divina</b>.",
            "每点力量使战士获得<b>+10%伤害与生命</b>、<b>+1心智与坚韧豁免</b>，并使<b>神圣抗性−3</b>。");

        encabezados[2].text = T("Maldición Kale’Tav", "Kale’Tav Curse", "Maldição Kale’Tav", "凯尔塔夫诅咒");
        parrafos[2].text = T(
            "Cuando sube la Fuerza, se tira <b>TS Mental (CD 10 + 2 × Fuerza)</b>. Al fallar: <b>−15% de curación</b> en campaña y, en batalla, <b>−1 Defensa y −1 a todas las TS</b>. Las Purificadoras son inmunes.\n\nPara romper la maldición, interrumpe un ritual venciendo en su nodo o sal del Paso.",
            "When Strength rises, roll a <b>Mental Save (DC 10 + 2 × Strength)</b>. On failure: <b>−15% healing</b> in the campaign and, in battle, <b>−1 Defense and −1 to all Saves</b>. Purifiers are immune.\n\nTo lift the curse, interrupt a ritual by winning at its node or leave the Pass.",
            "Quando a Força sobe, faça um <b>TS de Mental (CD 10 + 2 × Força)</b>. Em caso de falha: <b>−15% de cura</b> na campanha e, em batalha, <b>−1 de Defesa e −1 em todos os TS</b>. As Purificadoras são imunes.\n\nPara quebrar a maldição, interrompa um ritual vencendo em seu nó ou saia do Passo.",
            "力量提升时，进行<b>心智豁免（DC 10 + 2 × 力量）</b>。失败时战役中的<b>治疗量−15%</b>，战斗中<b>防御−1且所有豁免−1</b>。净化者免疫。\n\n在仪式节点获胜以打断仪式，或离开山口，即可解除诅咒。");

        float anchoTexto = Ancho - Margen * 2f;
        float y = 80f;
        for (int i = 0; i < parrafos.Length; i++)
        {
            encabezados[i].font = TipografiaInterfaz.Nombre;
            parrafos[i].font = fuente;
            Colocar(separadores[i], Margen, y, anchoTexto, 1f);
            y += 10f;
            float altoEncabezado = encabezados[i].GetPreferredValues(encabezados[i].text, anchoTexto, 0f).y + 2f;
            Colocar(encabezados[i].rectTransform, Margen, y, anchoTexto, altoEncabezado);
            y += altoEncabezado + 3f;
            float altoParrafo = parrafos[i].GetPreferredValues(parrafos[i].text, anchoTexto, Mathf.Infinity).y + 5f;
            Colocar(parrafos[i].rectTransform, Margen, y, anchoTexto, altoParrafo);
            y += altoParrafo + 10f;
        }
        panel.sizeDelta = new Vector2(Ancho, y + 12f);
    }

    TMP_Text Texto(string nombre, float tamaño, Color color, FontStyles estilo = FontStyles.Normal)
        => CrearTexto(panel, nombre, cardo ?? fuenteBitacoraLocal ?? TMP_Settings.defaultFontAsset, tamaño, color, estilo);

    internal static TMP_Text CrearTexto(RectTransform panel, string nombre, TMP_FontAsset fuente, float tamaño,
        Color color, FontStyles estilo = FontStyles.Normal)
    {
        var texto = NuevoRect(nombre, panel).gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = fuente;
        texto.fontSize = tamaño;
        texto.fontStyle = estilo;
        texto.color = color;
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.overflowMode = TextOverflowModes.Masking;
        texto.lineSpacing = 2f;
        texto.raycastTarget = false;
        return texto;
    }

    internal static Image Imagen(string nombre, RectTransform padre, Color color)
    {
        var imagen = NuevoRect(nombre, padre).gameObject.AddComponent<Image>();
        imagen.raycastTarget = false;
        imagen.color = color;
        return imagen;
    }

    internal static RectTransform NuevoRect(string nombre, RectTransform padre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform)) { layer = padre.gameObject.layer };
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        return rect;
    }

    internal static void Colocar(RectTransform rect, float izquierda, float arriba, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(izquierda, -arriba);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    static void Rellenar(RectTransform rect, float margen)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margen;
        rect.offsetMax = Vector2.one * -margen;
    }

    static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);
}
