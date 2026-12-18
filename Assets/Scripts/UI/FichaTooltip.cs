using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Fichas informativas sin interacción. Los paneles de habilidades con enlaces y el tutorial
// mantienen su propio foco, navegación y orden de dibujo.
internal sealed class FichaTooltip : MonoBehaviour
{
    internal enum Tono { Normal, Riesgo, Favorable, Protegido }

    private RectTransform panel;
    private Canvas raiz;
    private CanvasGroup grupo;
    private TextMeshProUGUI titulo, cuerpo, pie;
    private Image acento, regla;
    private bool cerrando;
    private Vector2 limitesAnteriores;
    private float anchoMaximo;

    internal static FichaTooltip Crear(GameObject objeto, float ancho, out TextMeshProUGUI texto)
    {
        var ficha = objeto.AddComponent<FichaTooltip>();
        ficha.Preparar(ancho);
        texto = ficha.cuerpo;
        objeto.SetActive(false);
        return ficha;
    }

    private void Preparar(float ancho)
    {
        anchoMaximo = ancho;
        panel = (RectTransform)transform;
        raiz = GetComponentInParent<Canvas>(true)?.rootCanvas;
        panel.localScale = Vector3.one;
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.pivot = new Vector2(0, 1);
        foreach (Graphic anterior in GetComponentsInChildren<Graphic>(true))
        {
            anterior.raycastTarget = false;
            anterior.enabled = false;
        }
        if (!TryGetComponent(out grupo)) grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = grupo.interactable = false;
        grupo.alpha = 0;

        var baseFicha = VistaCampaniaUI.Rect(panel, "Cartela");
        baseFicha.anchorMin = Vector2.zero;
        baseFicha.anchorMax = Vector2.one;
        baseFicha.offsetMin = baseFicha.offsetMax = Vector2.zero;
        VistaCampaniaUI.MarcoDeConsulta(baseFicha, sobrio: true);
        acento = VistaCampaniaUI.Sólido(VistaCampaniaUI.Rect(panel, "Acento"), Color.white);
        titulo = CrearTexto("Título", 22, FontStyles.Bold);
        cuerpo = CrearTexto("Descripción", 19, FontStyles.Normal);
        regla = VistaCampaniaUI.Sólido(VistaCampaniaUI.Rect(panel, "Divisor"), new Color32(146, 117, 78, 175));
        pie = CrearTexto("Movimiento", 18, FontStyles.Bold);
    }

    private TextMeshProUGUI CrearTexto(string nombre, int tamano, FontStyles estilo)
    {
        var tmp = VistaCampaniaUI.Texto(panel, nombre, tamano, VistaCampaniaUI.Marfil, TextAlignmentOptions.TopLeft, estilo);
        tmp.lineSpacing = 0;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    internal void MostrarTexto(string texto, Vector2 puntero, bool separarNombre = false)
    {
        string cabecera = null;
        if (!string.IsNullOrWhiteSpace(texto))
        {
            int corte = texto.IndexOf("</b>\n", System.StringComparison.Ordinal);
            if (texto.StartsWith("<b>") && corte > 3 && corte < 90)
            {
                cabecera = texto.Substring(3, corte - 3);
                texto = texto.Substring(corte + 5).TrimStart();
            }
            else if (separarNombre)
            {
                int i = texto.IndexOfAny(new[] { ':', '：' });
                if (i > 0 && i < 45 && texto.IndexOfAny(new[] { '<', '\n' }, 0, i) < 0)
                {
                    cabecera = texto.Substring(0, i);
                    texto = texto.Substring(i + 1).TrimStart();
                }
            }
        }
        Mostrar(cabecera, texto, null, Tono.Normal, puntero);
    }

    internal void Mostrar(string nombre, string descripcion, string movimiento, Tono tono, Vector2 puntero)
    {
        nombre ??= "";
        descripcion ??= "";
        movimiento ??= "";
        if (string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(descripcion) && string.IsNullOrWhiteSpace(movimiento))
        {
            Ocultar(true);
            return;
        }

        bool abrir = !gameObject.activeSelf;
        cerrando = false;
        if (abrir)
        {
            grupo.alpha = .35f;
            gameObject.SetActive(true);
        }

        titulo.color = acento.color = tono switch
        {
            Tono.Riesgo => new Color32(255, 147, 111, 255),
            Tono.Favorable => new Color32(157, 224, 170, 255),
            Tono.Protegido => new Color32(149, 212, 237, 255),
            _ => new Color32(239, 195, 130, 255)
        };
        if (abrir || titulo.text != nombre || cuerpo.text != descripcion || pie.text != movimiento)
        {
            titulo.text = nombre;
            cuerpo.text = descripcion;
            pie.text = movimiento;
            Medir();
        }
        Ubicar(puntero);
    }

    private Vector2 Area => raiz != null ? ((RectTransform)raiz.transform).rect.size : new Vector2(Screen.width, Screen.height);

    private void Medir()
    {
        limitesAnteriores = Area;
        float maximo = Mathf.Max(80, limitesAnteriores.x - 66);
        float ancho = Mathf.Min(maximo, Mathf.Clamp(Mathf.Ceil(Mathf.Max(titulo.preferredWidth,
            Mathf.Max(cuerpo.preferredWidth, pie.preferredWidth))) + 3, 105, anchoMaximo));
        float alto = Distribuir(ancho);
        float libre = Mathf.Max(80, limitesAnteriores.y - 32);
        if (alto > libre)
        {
            ancho = Mathf.Min(maximo, Mathf.Ceil(ancho * alto / libre) + 40);
            alto = Distribuir(ancho);
        }
        panel.sizeDelta = new Vector2(ancho + 40, alto);
        panel.localScale = Vector3.one * Mathf.Min(1, libre / alto);
    }

    private float Distribuir(float ancho)
    {
        bool conTitulo = titulo.text.Length > 0;
        bool conPie = pie.text.Length > 0;
        float y = 12;
        acento.enabled = conTitulo;
        if (conTitulo) VistaCampaniaUI.Ubicar(acento.rectTransform, 12, 17, 3, 18);
        y += Colocar(titulo, ancho - 2, y, 23);
        if (conTitulo && cuerpo.text.Length > 0) y += 4;
        y += Colocar(cuerpo, ancho, y, 20);
        regla.enabled = conPie && (conTitulo || cuerpo.text.Length > 0);
        if (regla.enabled)
        {
            VistaCampaniaUI.Ubicar(regla.rectTransform, 20, y + 7, ancho, 1);
            y += 14;
        }
        y += Colocar(pie, ancho, y, 20);
        return Mathf.Max(48, y + 13);
    }

    private static float Colocar(TMP_Text texto, float ancho, float y, float x)
    {
        texto.enabled = texto.text.Length > 0;
        if (!texto.enabled) return 0;
        float alto = Mathf.Ceil(texto.GetPreferredValues(texto.text, ancho, Mathf.Infinity).y) + 2;
        VistaCampaniaUI.Ubicar(texto.rectTransform, x, y, ancho, alto);
        return alto;
    }

    internal static Vector2 Esquina(Rect area, Vector2 punto, Vector2 tamano, float margen, Vector2 hueco)
    {
        float x = punto.x + hueco.x;
        if (x + tamano.x > area.xMax - margen) x = punto.x - hueco.x - tamano.x;
        float y = punto.y - hueco.y;
        if (y - tamano.y < area.yMin + margen) y = punto.y + hueco.y + tamano.y;
        return new Vector2(Mathf.Clamp(x, area.xMin + margen, area.xMax - margen - tamano.x),
            Mathf.Clamp(y, area.yMin + margen + tamano.y, area.yMax - margen));
    }

    private void Ubicar(Vector2 puntero)
    {
        if (raiz == null || panel.parent == null) return;
        if (Area != limitesAnteriores) Medir();
        Camera cam = raiz.renderMode == RenderMode.ScreenSpaceOverlay ? null : raiz.worldCamera;
        Vector2 tamano = panel.rect.size * (raiz.scaleFactor * panel.localScale.x);
        Vector2 esquina = Esquina(raiz.pixelRect, puntero, tamano, 12 * raiz.scaleFactor, Vector2.one * (24 * raiz.scaleFactor));
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)panel.parent, esquina, cam, out var mundo))
            panel.position = mundo;
    }

    internal void Ocultar(bool inmediato = false)
    {
        cerrando = true;
        if (inmediato) gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, cerrando ? 0 : 1, Time.unscaledDeltaTime * 10);
        if (cerrando)
        {
            if (grupo.alpha <= 0) gameObject.SetActive(false);
            return;
        }
        Ubicar(EntradaPuntero.Posicion);
    }
}
