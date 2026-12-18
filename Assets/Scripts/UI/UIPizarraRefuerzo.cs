using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Detalla la cantidad y la llegada al señalar el estandarte.</summary>
internal sealed class UIPizarraRefuerzo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly Color32 Reposo = new Color32(230, 223, 213, 255);
    private static readonly Color32 Señalado = new Color32(255, 239, 203, 255);
    private BattleManager batalla;
    private Image estandarte;
    private RectTransform viewport;
    private Image cartela;
    private TextMeshProUGUI cantidad;
    private TextMeshProUGUI cuenta;
    private TextMeshProUGUI texto;
    private bool aliado;
    private string ultimaCuenta;
    private string ultimaCantidad;
    private int ultimoIdioma;

    internal void Preparar(BattleManager combate, Image arte, RectTransform canvas, TextMeshProUGUI contadorCantidad, TextMeshProUGUI contadorRondas,
        Sprite marco, TMP_FontAsset fuente, bool esAliado)
    {
        batalla = combate;
        estandarte = arte;
        viewport = canvas;
        cantidad = contadorCantidad;
        cuenta = contadorRondas;
        aliado = esAliado;
        estandarte.color = Reposo;

        cartela = HUDPizarraBatalla.NuevaImagen(viewport, esAliado ? "Tooltip de refuerzos aliados" : "Tooltip de refuerzos enemigos");
        cartela.sprite = marco;
        cartela.type = Image.Type.Sliced;
        cartela.pixelsPerUnitMultiplier = 1.8f;
        HUDPizarraBatalla.Ubicar(cartela.rectTransform, new Vector2(0.5f, 0.5f), 0f, 0f, 236f, 62f, HUDPizarraBatalla.EscalaHUD);
        var objeto = new GameObject("Cuenta y bando", typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.layer = gameObject.layer;
        objeto.transform.SetParent(cartela.transform, false);
        texto = objeto.GetComponent<TextMeshProUGUI>();
        HUDPizarraBatalla.Estirar(texto.rectTransform);
        texto.font = fuente != null ? fuente : cuenta.font;
        texto.fontSize = 18f;
        texto.fontSizeMin = 13f;
        texto.fontSizeMax = 18f;
        texto.enableAutoSizing = true;
        texto.margin = new Vector4(16f, 7f, 16f, 7f);
        texto.lineSpacing = -4f;
        texto.color = new Color32(245, 230, 204, 255);
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.raycastTarget = false;
        Ocultar();
    }

    public void OnPointerEnter(PointerEventData evento)
    {
        if (cartela == null || !isActiveAndEnabled || batalla.EntradaBatallaBloqueadaPorUI)
        {
            return;
        }
        estandarte.color = Señalado;
        cartela.transform.SetAsLastSibling();
        cartela.gameObject.SetActive(true);
        ActualizarCartela();
    }

    public void OnPointerExit(PointerEventData evento) => Ocultar();

    private void LateUpdate()
    {
        if (cartela != null && cartela.gameObject.activeSelf)
        {
            if (batalla.EntradaBatallaBloqueadaPorUI)
            {
                Ocultar();
                return;
            }
            ActualizarCartela();
        }
    }

    private void ActualizarCartela()
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        if (cuenta.text != ultimaCuenta || cantidad.text != ultimaCantidad || idioma != ultimoIdioma)
        {
            ultimaCuenta = cuenta.text;
            ultimaCantidad = cantidad.text;
            ultimoIdioma = idioma;
            bool singular = ultimaCuenta == "1";
            bool unRefuerzo = ultimaCantidad == "1";
            string plural = unRefuerzo ? "" : "s";
            texto.text = idioma switch
            {
                TRADU.IdiomaIngles => $"<b>{ultimaCantidad} {(aliado ? "allied" : "enemy")} reinforcement{plural}</b>\n{(unRefuerzo ? "Arrives" : "Arrive")} in {ultimaCuenta} {(singular ? "round" : "rounds")}",
                TRADU.IdiomaPortugues => $"<b>{ultimaCantidad} reforço{plural} {(aliado ? "aliado" : "inimigo")}{plural}</b>\n{(unRefuerzo ? "Chega" : "Chegam")} em {ultimaCuenta} {(singular ? "rodada" : "rodadas")}",
                TRADU.IdiomaChinoSimplificado => $"<b>{ultimaCantidad}名{(aliado ? "友方援军" : "敌方援军")}</b>\n{ultimaCuenta}回合后抵达",
                _ => $"<b>{ultimaCantidad} refuerzo{plural} {(aliado ? "aliado" : "enemigo")}{plural}</b>\n{(unRefuerzo ? "Llega" : "Llegan")} en {ultimaCuenta} {(singular ? "ronda" : "rondas")}",
            };
        }

        RectTransform bandera = estandarte.rectTransform;
        Vector3 punta = bandera.TransformPoint(new Vector3(0f, bandera.rect.yMin, 0f));
        Vector3 local = viewport.InverseTransformPoint(punta);
        RectTransform destino = cartela.rectTransform;
        Rect area = viewport.rect;
        float escala = HUDPizarraBatalla.EscalaHUD;
        float margen = Mathf.Min((destino.rect.width * 0.5f + 8f) * escala, area.width * 0.5f);
        destino.localPosition = new Vector3(Mathf.Clamp(local.x, area.xMin + margen, area.xMax - margen),
            local.y - (destino.rect.height * 0.5f + 5f) * escala, 0f);
    }

    private void OnDisable() => Ocultar();

    private void OnDestroy()
    {
        if (cartela != null && Application.isPlaying)
        {
            Destroy(cartela.gameObject);
        }
    }

    private void Ocultar()
    {
        if (estandarte != null)
        {
            estandarte.color = Reposo;
        }
        if (cartela != null)
        {
            cartela.gameObject.SetActive(false);
        }
    }
}
