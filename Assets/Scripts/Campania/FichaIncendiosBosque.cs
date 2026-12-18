using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ficha de incendios que comparten la selección de región y las ayudas de campaña.</summary>
public sealed class FichaIncendiosBosque : MonoBehaviour
{
    private const float Ancho = 552f;
    private const float Alto = 384f;
    private const string RecursosPanel = "PanelRegion/";
    private static readonly Color Papel = new Color32(226, 200, 165, 255);
    private static readonly Color Tinta = new Color32(50, 33, 28, 255);
    private static readonly Color Brasa = new Color32(130, 47, 30, 255);
    private static readonly Color Bronce = new Color32(160, 118, 73, 255);
    private static readonly Color GrisLluvia = new Color32(54, 76, 83, 255);

    private static readonly string[][] Textos =
    {
        new[]
        {
            "Incendios del Bosque Ardiente",
            "<b>Propagación.</b> El bosque empieza con varios focos. Crecen cada hora y pueden incendiar los nodos que alcanzan.",
            "Al llegar a un nodo en llamas",
            "Pierdes <b>10 de Esperanza</b> y mueren <b>8–15 civiles</b>. Cada personaje que falle <b>Reflejos CD 12</b> sufre <b>1d10 de daño</b>.",
            "No se puede descansar en nodos incendiados.",
            "Si hay combate, habrá <b>trampas de fuego</b> en el campo de batalla.",
            "<b>Lluvia.</b> Reduce la intensidad de los focos encendidos."
        },
        new[]
        {
            "Wildfires of the Burning Forest",
            "<b>Spread.</b> The forest starts with several fires. They grow every hour and can set any nodes they reach ablaze.",
            "When you reach a burning node",
            "You lose <b>10 Hope</b> and <b>8–15 civilians</b> die. Each character who fails a <b>DC 12 Reflex save</b> takes <b>1d10 damage</b>.",
            "You cannot rest at burning nodes.",
            "If a battle takes place, there will be <b>fire traps</b> on the battlefield.",
            "<b>Rain.</b> It reduces the intensity of active fires."
        },
        new[]
        {
            "Incêndios da Floresta Ardente",
            "<b>Propagação.</b> A floresta começa com vários focos. Eles crescem a cada hora e podem incendiar os nós que alcançam.",
            "Ao chegar a um nó em chamas",
            "Você perde <b>10 de Esperança</b> e <b>8–15 civis</b> morrem. Cada personagem que falhar em <b>Reflexos CD 12</b> sofre <b>1d10 de dano</b>.",
            "Não é possível descansar em nós incendiados.",
            "Se houver combate, haverá <b>armadilhas de fogo</b> no campo de batalha.",
            "<b>Chuva.</b> Reduz a intensidade dos focos ativos."
        },
        new[]
        {
            "燃烧森林的林火",
            "<b>蔓延。</b> 森林一开始就有多处火点。火势每小时扩大，可能点燃所波及的节点。",
            "抵达着火的节点时",
            "你失去<b>10点希望</b>，并有<b>8–15名平民</b>死亡。每名未通过<b>难度12的反射豁免</b>的角色受到<b>1d10点伤害</b>。",
            "无法在着火的节点休息。",
            "如果发生战斗，战场上会出现<b>火焰陷阱</b>。",
            "<b>降雨。</b> 减弱仍在燃烧的火点的火势。"
        }
    };

    private readonly TextMeshProUGUI[] filas = new TextMeshProUGUI[7];

    public static FichaIncendiosBosque Crear(RectTransform padre)
    {
        var pergamino = Resources.Load<Sprite>(RecursosPanel + "Pergamino");
        if (pergamino == null)
            return null;

        var raiz = (RectTransform)new GameObject("Ficha de incendios", typeof(RectTransform)).transform;
        raiz.gameObject.SetActive(false);
        raiz.SetParent(padre, false);
        Vector2 ancla = new Vector2(.5f, .5f);
        raiz.anchorMin = raiz.anchorMax = raiz.pivot = ancla;
        raiz.anchoredPosition = Vector2.zero;
        raiz.sizeDelta = new Vector2(Ancho, Alto);
        float escala = Mathf.Min(1f, padre.rect.width / Ancho, padre.rect.height / Alto);
        raiz.localScale = Vector3.one * escala;

        var ficha = raiz.gameObject.AddComponent<FichaIncendiosBosque>();
        ficha.Construir(raiz, pergamino);
        raiz.gameObject.SetActive(true);
        return ficha;
    }

    public static string Descripcion(int idioma)
    {
        var texto = Localizar(idioma);
        return $"<b>{texto[0]}</b>\n\n{texto[1]}\n\n<b>{texto[2]}.</b> {texto[3]}\n\n{texto[4]}\n{texto[5]}\n\n{texto[6]}";
    }

    internal static string[] Localizar(int idioma)
    {
        int indice = idioma - TRADU.IdiomaEspanol;
        return Textos[indice >= 0 && indice < Textos.Length ? indice : 0];
    }

    private void OnEnable()
    {
        AplicarIdioma(ZonaMecanicaTextos.ObtenerIdiomaActual());
        TRADU.IdiomaActualizado += AplicarIdioma;
    }

    private void OnDisable() => TRADU.IdiomaActualizado -= AplicarIdioma;

    private void AplicarIdioma(int idioma)
    {
        var texto = Localizar(idioma);
        for (int i = 0; i < filas.Length; i++)
            filas[i].text = texto[i];

        filas[3].text = texto[3].Replace("<b>", "<color=#822F1E><b>").Replace("</b>", "</b></color>");
    }

    private void Construir(RectTransform raiz, Sprite pergamino)
    {
        var fuente = TipografiaInterfaz.Detalle ?? TMP_Settings.defaultFontAsset;

        Imagen(raiz, "Borde de bronce", null, Bronce, 0f, 0f, Ancho, Alto);
        Imagen(raiz, "Papel", null, Papel, 1.5f, 1.5f, Ancho - 3f, Alto - 3f);
        Imagen(raiz, "Textura de pergamino", pergamino, new Color32(255, 255, 255, 43),
            1.5f, 1.5f, Ancho - 3f, Alto - 3f);
        Divisor(raiz, 55f);
        Imagen(raiz, "Fondo de peligro", null, new Color32(130, 47, 30, 15), 15f, 141f, 522f, 109f);
        Divisor(raiz, 141f);
        Divisor(raiz, 249f);
        Divisor(raiz, 333f);
        Imagen(raiz, "Fondo de lluvia", null, new Color32(54, 76, 83, 13), 15f, 334f, 522f, 42f);

        Icono(raiz, "Incendio", RecursosPanel + "Incendio", Brasa, 16f, 29f);
        Vineta(raiz, "Propagación", fuente, 77f);
        Vineta(raiz, "Llegada", fuente, 157f);
        Vineta(raiz, "Descanso", fuente, 266f);
        Vineta(raiz, "Combate", fuente, 295f);
        Icono(raiz, "Lluvia", RecursosPanel + "Lluvia", GrisLluvia, 342f, 25f);

        filas[0] = Texto(raiz, "Título", fuente, Brasa, 6f, 47f, 31f, FontStyles.Bold);
        filas[1] = Texto(raiz, "Propagación", fuente, Tinta, 57f, 81f, 22f);
        filas[2] = Texto(raiz, "Llegada", fuente, Brasa, 144f, 27f, 23f, FontStyles.Bold);
        filas[3] = Texto(raiz, "Consecuencias", fuente, Tinta, 172f, 75f, 22f);
        filas[4] = Texto(raiz, "Descanso", fuente, Tinta, 251f, 31f, 22f);
        filas[5] = Texto(raiz, "Combate", fuente, Tinta, 282f, 51f, 22f);
        filas[6] = Texto(raiz, "Lluvia", fuente, GrisLluvia, 334f, 42f, 22f);
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, TMP_FontAsset fuente, Color color,
        float y, float alto, float tamano, FontStyles estilo = FontStyles.Normal)
    {
        var texto = Rect(padre, nombre, 60f, y, 477f, alto).gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = fuente;
        texto.color = color;
        texto.fontStyle = estilo;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = .76f * tamano;
        texto.fontSizeMax = tamano;
        texto.fontSize = tamano;
        texto.lineSpacing = -12f;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.alignment = TextAlignmentOptions.MidlineLeft;
        texto.raycastTarget = false;
        return texto;
    }

    private static void Vineta(Transform padre, string nombre, TMP_FontAsset fuente, float centroY)
    {
        var punto = Rect(padre, "Viñeta de " + nombre, 15f, centroY - 19f, 38f, 38f)
            .gameObject.AddComponent<TextMeshProUGUI>();
        punto.font = fuente;
        punto.color = Brasa;
        punto.fontSize = 23f;
        punto.alignment = TextAlignmentOptions.Midline;
        punto.raycastTarget = false;
        punto.text = "•";
    }

    private static void Divisor(Transform padre, float y)
    {
        Imagen(padre, "Divisor de bronce", null, Bronce, 15f, y, 522f, 1f);
    }

    private static void Icono(Transform padre, string nombre, string ruta, Color color, float y, float tamano)
    {
        var sprite = Resources.Load<Sprite>(ruta);
        if (sprite != null)
            Imagen(padre, nombre, sprite, color, 34f - tamano * .5f, y, tamano, tamano).preserveAspect = true;
    }

    private static Image Imagen(Transform padre, string nombre, Sprite sprite, Color color,
        float x, float y, float ancho, float alto)
    {
        var imagen = Rect(padre, nombre, x, y, ancho, alto).gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    private static RectTransform Rect(Transform padre, string nombre, float x, float y, float ancho, float alto)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
        return rect;
    }
}
