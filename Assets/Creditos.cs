using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Creditos : MonoBehaviour
{
    [SerializeField] private GameObject panelEspaniol;
    [SerializeField] private GameObject panelPortugues;
    [SerializeField] private GameObject panelIngles;

    public void AbrirCreditos(bool activar)
    {
        gameObject.SetActive(activar);

        if (activar)
        {
            int idioma = TRADU.i != null ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);

            switch (idioma)
            {
                case TRADU.IdiomaIngles:
                    panelIngles.SetActive(true);
                    panelEspaniol.SetActive(false);
                    panelPortugues.SetActive(false);
                    break;
                case TRADU.IdiomaPortugues:
                    panelPortugues.SetActive(true);
                    panelEspaniol.SetActive(false);
                    panelIngles.SetActive(false);
                    break;
                // La versión china usa el mismo diseño y traduce su texto TMP mediante el catálogo.
                case TRADU.IdiomaChinoSimplificado:
                default:
                    panelEspaniol.SetActive(true);
                    panelIngles.SetActive(false);
                    panelPortugues.SetActive(false);
                    break;
            }
            AjustarVentana(panelIngles.activeSelf ? panelIngles : panelPortugues.activeSelf ? panelPortugues : panelEspaniol);
        }
    }

    void AjustarVentana(GameObject panel)
    {
        var fondo = (RectTransform)transform;
        fondo.localScale = Vector3.one;
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = fondo.offsetMax = Vector2.zero;

        // En las tres versiones el marco está girado 90° y el texto compensa el giro.
        var marco = (RectTransform)panel.transform;
        // paneldisclaimer.png (800 x 524) tiene tinta en [0,782) x [12,467).
        // Centrar la parte visible después del giro, sin mover el texto con el borde.
        marco.sizeDelta = new Vector2(618, 680);
        var ajuste = new Vector2(marco.sizeDelta.y * 22.5f / 524f, marco.sizeDelta.x * 9f / 800f);
        marco.anchoredPosition = ajuste;
        var cuerpo = panel.GetComponentInChildren<TextMeshProUGUI>();
        if (cuerpo)
        {
            cuerpo.rectTransform.localScale = Vector3.one;
            cuerpo.rectTransform.anchoredPosition = new Vector2(28 - ajuste.y, ajuste.x);
            cuerpo.rectTransform.sizeDelta = new Vector2(524, 482);
            PrepararTexto(cuerpo, 27, false);
        }
        var cierre = transform.Find("Button") as RectTransform;
        if (!cierre) return;
        if(cierre.TryGetComponent<UnityEngine.UI.Button>(out var volver))RespuestaSonoraUI.Vincular(volver,"Cierre");
        cierre.anchoredPosition = new Vector2(0, -254);
        cierre.sizeDelta = new Vector2(204, 56);
        var etiqueta = cierre.GetComponentInChildren<TextMeshProUGUI>();
        if (etiqueta) PrepararTexto(etiqueta, 26, true);
    }

    static void PrepararTexto(TextMeshProUGUI texto, float alto, bool boton)
    {
        TipografiaInterfaz.Asignar(texto, boton ? TipografiaInterfaz.Rotulo : TipografiaInterfaz.Relato);
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontStyle = boton ? FontStyles.SmallCaps : FontStyles.Normal;
        texto.color = new Color32(236, 227, 209, 255);
        texto.margin = Vector4.zero;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = alto * .75f;
        texto.fontSize = texto.fontSizeMax = alto;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.raycastTarget = false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
    }
}
