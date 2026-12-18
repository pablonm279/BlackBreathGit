using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;

public class SequitoEsclavos : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;
    [SerializeField] TextMeshProUGUI txtBotonLiberar;
    [SerializeField] TextMeshProUGUI txtConsec;

    [SerializeField] TextMeshProUGUI txtMecanica;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        ficha.Efecto("+50", T("Capacidad de carga", "Carrying capacity", "Capacidade de carga", "载重上限"),
            T("Aumentan en 50 la capacidad de carga.", "Increase carrying capacity by 50.", "Aumentam a capacidade de carga em 50.", "载重上限增加50。"), 126);
        ficha.Efecto("10–15", T("Al descansar", "On resting", "Ao descansar", "休息时"),
            T("Recolectan entre 10 y 15 materiales en cada descanso.", "They gather 10–15 Materials each time you rest.", "Recolhem de 10 a 15 Materiais a cada descanso.", "每次休息时收集10至15份材料。"), 126);
        ficha.Efecto("-2", T("Durante el viaje", "On the road", "Durante a viagem", "旅途中"),
            T("Pierdes 2 de Esperanza por viaje.", "Lose 2 Hope per journey.", "Perca 2 de Esperança por viagem.", "每次行程损失2点希望。"), 126, riesgo: true);
        if (ficha.consulta)
            SequitoPanelVisual.Texto(ficha.panel, "SeqLiberar", TraducirConsec(), 45, 514, 490, 65, 18,
                SequitoPanelVisual.Favor, TextAlignmentOptions.Center);
    }

    void OnEnable()
    {
        Actualizar();
    }

    void Actualizar()
    {
        if (txtBotonLiberar != null)
        {
            txtBotonLiberar.text = TraducirBotonLiberar();
        }

        if (txtConsec != null)
        {
            txtConsec.text = TraducirConsec();
        }

        txtDesc.text = BitacoraTextos.T(
            "Han vivido encadenados. En la caravana cargan bultos y recogen materiales. Puedes liberarlos y darles un lugar entre los demás civiles.",
            "They’ve lived in chains. In the caravan, they haul loads and gather materials. You can free them and give them a place among the other civilians.",
            "Viveram acorrentados. Na caravana, carregam fardos e recolhem materiais. Você pode libertá-los e acolhê-los entre os demais civis.",
            "他们一直戴着镣铐生活，在车队里搬运货物、收集材料。你可以让他们重获自由，以平民的身份继续同行。");

    }
    private string TraducirBotonLiberar()
    {
        if (TRADU.i == null || TRADU.i.nIdioma == TRADU.IdiomaEspanol)
        {
            return "Liberar";
        }

        if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
        {
            return "释放";
        }

        return TRADU.i.nIdioma == TRADU.IdiomaPortugues ? "Liberar" : "Release";
    }

    private string TraducirConsec()
    {
        return BitacoraTextos.T(
            "Pasan a ser civiles de la caravana. Ganas 25 de Esperanza.",
            "They’ll stay with the caravan as civilians. Gain 25 Hope.",
            "Eles ficam na caravana como civis. Ganhe 25 de Esperança.",
            "他们将作为平民留在车队。获得25点希望。");
    }

    public void EcharSequito()
    {
        //Se remueven asi cuando son liberados, el metodo Removersequito() de scMenuSequitos.cs está para cuando son asesinados
        CampaignManager.Instance.scMenuSequito.lstSequitos.Remove(11);
        CampaignManager.Instance.scSequitoEsclavos = null;
        CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Los Esclavos han sido liberados y ahora son Civiles comunes. +25 Esperanza"));
        CampaignManager.Instance.CambiarEsperanzaActual(+25);
        CampaignManager.Instance.CambiarBueyesActuales(0); // Actualiza la capacidad de carga al liberar esclavos, 0 porque no cambia nada

        Destroy(gameObject);

    }
}

