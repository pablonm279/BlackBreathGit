using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class TraduccionRapida : MonoBehaviour
{
    [Header("Textos por idioma")]
    [SerializeField, InspectorName("Español"), TextArea(2, 6)] private string textoEspanol;
    [SerializeField, InspectorName("Inglés"), TextArea(2, 6)] private string textoIngles;
    [SerializeField, InspectorName("Portugués (BR)"), TextArea(2, 6)] private string textoPortugues;

    private TMP_Text textoAsociado;

    private void Awake()
    {
        ObtenerTextoAsociado();
    }

    private void OnEnable()
    {
        TRADU.IdiomaActualizado += AplicarTexto;
        AplicarTexto(ObtenerIdiomaActual());
    }

    private void OnDisable()
    {
        TRADU.IdiomaActualizado -= AplicarTexto;
    }

    private void Reset()
    {
        ObtenerTextoAsociado();
        if (textoAsociado != null)
        {
            textoEspanol = textoAsociado.text;
        }
    }

    private void AplicarTexto(int idioma)
    {
        if (!ObtenerTextoAsociado())
        {
            return;
        }

        textoAsociado.text = TextoEnIdioma(idioma);
    }

    internal string TextoEnIdioma(int idioma)
    {
        return idioma switch
        {
            TRADU.IdiomaEspanol => textoEspanol,
            TRADU.IdiomaPortugues => textoPortugues,
            TRADU.IdiomaChinoSimplificado => ChineseLocalization.GetDisplayText(textoEspanol,
                !string.IsNullOrEmpty(textoIngles) ? textoIngles : textoEspanol),
            _ => textoIngles
        };
    }

    private static int ObtenerIdiomaActual()
    {
        int idioma = TRADU.i != null
            ? TRADU.i.nIdioma
            : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaIngles);

        return TRADU.NormalizarIdioma(idioma);
    }

    private bool ObtenerTextoAsociado()
    {
        if (textoAsociado == null)
        {
            textoAsociado = GetComponent<TMP_Text>();
        }

        if (textoAsociado != null)
        {
            return true;
        }

        Debug.LogError(
            "TraduccionRapida necesita un componente TextMeshPro en el mismo GameObject.",
            this);
        enabled = false;
        return false;
    }
}
