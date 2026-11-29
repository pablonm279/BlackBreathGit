using UnityEngine;
using TMPro;
using UnityEngine.UI;

// Panel del nodo "Campamento en el Camino" (tipo 7). La logica vive en CampaignManager.campamentoEnCamino
// (CampamentoEnCamino.cs); este componente solo expone los puntos de entrada para los botones del panel.
public class MenuNodoPersonaje : MonoBehaviour
{
    public GameObject goMenuPersonaje;

    // Campos del panel anterior (personaje o sequito a eleccion). Se conservan para no perder las referencias serializadas
    // de la escena hasta que el panel nuevo los reemplace.
    public TextMeshProUGUI Claseboton1;
    public TextMeshProUGUI Claseboton2;
    public TextMeshProUGUI Claseboton3;

    public int IDClase1;
    public int IDClase2;
    public int IDClase3;

#pragma warning disable 0649
    [SerializeField] Image imagensequito;
    [SerializeField] TextMeshProUGUI descSequito;
#pragma warning restore 0649

    public CampamentoEnCamino Campamento
    {
        get { return CampaignManager.Instance != null ? CampaignManager.Instance.campamentoEnCamino : null; }
    }

    void OnEnable()
    {
        if (Campamento != null && Campamento.Estado == EstadoCampamentoEnCamino.Eligiendo)
            MostrarDecisiones();
    }

    void MostrarDecisiones()
    {
        CampamentoEnCamino campamento = Campamento;
        PanelCampamentoCamino.Mostrar(goMenuPersonaje, campamento.SequitoId, campamento.Protector,
            campamento.HayPlazaParaProtector, campamento.PuedeSobornar,
            () => MostrarDesenlace(Sobornar()),
            campamento.PuedeAdvertir ? (UnityEngine.Events.UnityAction)(() => MostrarDesenlace(AdvertirDelPeligro())) : null,
            campamento.PuedeForzar ? (UnityEngine.Events.UnityAction)(() => MostrarDesenlace(Forzar())) : null,
            campamento.PuedeIrse ? (UnityEngine.Events.UnityAction)(() => MostrarDesenlace(Irse())) : null);
    }

    public void MostrarDesenlace(ResultadoCampamentoEnCamino resultado)
    {
        if (resultado == null || !resultado.ejecutada || Campamento == null ||
            Campamento.Estado != EstadoCampamentoEnCamino.Resuelto || Campamento.UltimoResultado != resultado)
            return;
        PanelCampamentoCamino.MostrarResultado(goMenuPersonaje, resultado, Cerrar);
    }

    // --- Acciones. Devuelven el resultado; la vista decide que mostrar. ---

    public ResultadoCampamentoEnCamino Sobornar()
    {
        return EjecutarAccion(Campamento != null ? Campamento.Sobornar() : null, false);
    }

    // Si la defensa se abre, el panel se oculta para dejar paso al menu de batalla. El resultado final llega por
    // Campamento.AlResolverse / Campamento.UltimoResultado al terminar la defensa.
    public ResultadoCampamentoEnCamino AdvertirDelPeligro()
    {
        return EjecutarAccion(Campamento != null ? Campamento.Advertir() : null, true);
    }

    public ResultadoCampamentoEnCamino Forzar()
    {
        return EjecutarAccion(Campamento != null ? Campamento.Forzar() : null, false);
    }

    // Seguir de largo: el encuentro se pierde sin costo y el nodo queda despejado.
    public ResultadoCampamentoEnCamino Irse()
    {
        return EjecutarAccion(Campamento != null ? Campamento.Irse() : null, false);
    }

    public void Cerrar()
    {
        goMenuPersonaje.SetActive(false);
    }

    ResultadoCampamentoEnCamino EjecutarAccion(ResultadoCampamentoEnCamino resultado, bool ocultarSiHayDefensa)
    {
        if (resultado == null || !resultado.ejecutada)
        {
            return resultado;
        }

        // Solo se oculta cuando la defensa quedo abierta; si se resolvio al instante la vista decide cuando cerrar.
        if (ocultarSiHayDefensa && Campamento != null && Campamento.DefensaEnCurso)
        {
            Cerrar();
        }

        return resultado;
    }
}
