using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tooltip que se agrega a cualquier elemento UI de la pantalla de prepartida.
/// </summary>
public class PrePartidaTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Texto del tooltip")]
    [TextArea(2, 6)]
    [SerializeField] private string textoEspanol;
    [TextArea(2, 6)]
    [SerializeField] private string textoIngles;
    [TextArea(2, 6)]
    [SerializeField] private string textoPortugues;
    [SerializeField] private bool traducirTextoEspanol;

    [Header("Referencia opcional")]
    [SerializeField] private PrePartidaTooltipManager manager;
    internal System.Action<PrePartidaTooltip, bool> VistaPersonalizada;
    internal string ClaveOriginal => textoEspanol;

    private void Awake()
    {
        BuscarManager();
    }

    private void OnDisable()
    {
        Ocultar();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (VistaPersonalizada != null)
        {
            VistaPersonalizada(this, true);
            return;
        }
        BuscarManager();
        if (manager != null)
        {
            manager.Mostrar(this);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Ocultar();
    }

    private void Ocultar()
    {
        VistaPersonalizada?.Invoke(this, false);
        if (manager != null)
        {
            manager.Ocultar(this);
        }
    }

    public string ObtenerTextoActual()
    {
        if (traducirTextoEspanol)
        {
            return Traducir(textoEspanol);
        }

        string textoSeleccionado;
        switch (ObtenerIdiomaActual())
        {
            case TRADU.IdiomaChinoSimplificado:
                textoSeleccionado = ChineseLocalization.Get(textoEspanol,
                    !string.IsNullOrWhiteSpace(textoIngles) ? textoIngles : textoEspanol);
                break;
            case TRADU.IdiomaIngles:
                textoSeleccionado = textoIngles;
                break;
            case TRADU.IdiomaPortugues:
                textoSeleccionado = textoPortugues;
                break;
            default:
                textoSeleccionado = textoEspanol;
                break;
        }

        if (!string.IsNullOrWhiteSpace(textoSeleccionado))
        {
            return textoSeleccionado;
        }

        return !string.IsNullOrWhiteSpace(textoEspanol) ? textoEspanol : textoSeleccionado;
    }

    public void ConfigurarTexto(
        string textoEspanol,
        string textoIngles = "",
        string textoPortugues = "",
        bool traducirTextoEspanol = false)
    {
        this.textoEspanol = textoEspanol ?? string.Empty;
        this.textoIngles = textoIngles ?? string.Empty;
        this.textoPortugues = textoPortugues ?? string.Empty;
        this.traducirTextoEspanol = traducirTextoEspanol;
    }

    public int ObtenerIdiomaActual()
    {
        int idioma = TRADU.i != null
            ? TRADU.i.nIdioma
            : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);

        if (idioma != TRADU.IdiomaIngles && idioma != TRADU.IdiomaPortugues && idioma != TRADU.IdiomaChinoSimplificado)
        {
            return TRADU.IdiomaEspanol;
        }

        return idioma;
    }

    private void BuscarManager()
    {
        if (manager == null)
        {
            manager = FindFirstObjectByType<PrePartidaTooltipManager>(FindObjectsInactive.Include);
        }
    }

    private static string Traducir(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }
}
