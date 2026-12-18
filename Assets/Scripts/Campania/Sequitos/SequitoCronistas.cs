using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;
using static SequitoPanelVisual;

public class SequitoCronistas : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;

    [SerializeField] GameObject btnVender;


    public int progresoCronica = 150;
    public int valorCambiosCronicas = 0;
    public bool yaVendioCronica = false;


    TextMeshProUGUI valor, desglose, estado;
    RectTransform victoria, derrota, libro;
    Button vender;
    bool consulta;

    internal void PrepararVista(Ficha ficha)
    {
        consulta = ficha.consulta;
        victoria = (RectTransform)ficha.Efecto("+5", T("Victoria", "Victory", "Vitória", "胜利"),
            T("Ganas 5 de Esperanza y la crónica vale 50 de oro más.", "Gain 5 Hope and add 50 Gold to the chronicle.",
                "Ganhe 5 de Esperança e some 50 de ouro à crônica.", "获得5点希望，纪事价值增加50金币。"), 98).transform.parent;
        derrota = (RectTransform)ficha.Efecto("-3", T("Derrota", "Defeat", "Derrota", "战败"),
            T("Pierdes 3 de Esperanza y la crónica vale 50 de oro menos.", "Lose 3 Hope and subtract 50 Gold from the chronicle.",
                "Perca 3 de Esperança e desconte 50 de ouro da crônica.", "失去3点希望，纪事价值减少50金币。"), 98, true).transform.parent;
        libro = Banda(ficha.panel, "SeqCronica", 30, 410, 520, 292, ficha.tinta);
        valor = Texto(libro, "Valor", "", 12, 12, 496, 45, 25, Bronce, TextAlignmentOptions.Center);
        desglose = Texto(libro, "Registro", "", 20, 63, 480, 96, 18, Marfil, TextAlignmentOptions.Center);
        estado = Texto(libro, "Venta", "", 16, 165, 488, 55, 17, Suave, TextAlignmentOptions.Center);
        if (!consulta)
        {
            vender = Accion((RectTransform)btnVender.transform, 170, 632, 240, 50);
            vender.GetComponentInChildren<TextMeshProUGUI>(true).text = T("Vender crónica", "Sell chronicle", "Vender crônica", "出售纪事");
        }
        Actualizar();
    }

    bool EnMercado()
    {
        var nodo = CampaignManager.Instance.scMapaManager?.nodoActual;
        return nodo != null && (nodo.tipoNodo == 4 || nodo.tipoNodo == 6);
    }

    void OnEnable()
    {
        Actualizar();
    }

    public void Actualizar()
    {

        progresoCronica = 150 + (1 * CampaignManager.Instance.GetEsperanzaActual()) + valorCambiosCronicas;

        txtDesc.text = BitacoraTextos.T(
            "Los cronistas llevan cuenta de cada jornada rumbo al puerto. Anotan las victorias y también las derrotas. En los asentamientos hay quien paga por leer su crónica.",
            "The chroniclers record each day on the road to the port, through victories and defeats. In the settlements, some would pay to read their account.",
            "Os cronistas registram cada dia da viagem até o porto, com suas vitórias e derrotas. Nos assentamentos, há quem pague para ler a crônica.",
            "编年史家记录赶往港口的每一天，胜败都写在册中。到了定居点，会有人愿意出钱读这部纪事。");
        if (valor == null) return;
        victoria.gameObject.SetActive(!yaVendioCronica);
        derrota.gameObject.SetActive(!yaVendioCronica);
        if (yaVendioCronica)
        {
            VistaCampaniaUI.Ubicar(libro, 30, 298, 520, 292);
            if (libro.Find("SeqSello") == null) SelloSequito.Instalar(libro, 7, 260, 68, true);
            var sello = (RectTransform)libro.Find("SeqSello");
            sello.anchoredPosition = new Vector2(260, -76);
            valor.text = T("Crónica vendida", "Chronicle sold", "Crônica vendida", "纪事已售出");
            desglose.text = T("La crónica de este viaje está cerrada. Las batallas ya no afectan a la Esperanza a través de los cronistas.",
                "This chronicle is complete. Battles no longer change Hope through the chroniclers.",
                "A crônica desta viagem terminou. As batalhas não mudam mais a Esperança pelos cronistas.",
                "本次旅程的纪事已完成。战斗不再通过编年史家影响希望。");
            estado.text = "";
            btnVender.SetActive(false);
            return;
        }
        valor.text = T($"Crónica · {progresoCronica} de oro", $"Chronicle · {progresoCronica} Gold",
            $"Crônica · {progresoCronica} de ouro", $"纪事 · {progresoCronica}金币");
        int esperanza = CampaignManager.Instance.GetEsperanzaActual();
        desglose.text = T($"Valor inicial 150   ·   Esperanza {esperanza}   ·   Viaje {valorCambiosCronicas:+0;-0;0}\nCada nodo suma 20 y cada punto de Esperanza suma 1. Al venderla, terminan los efectos de los cronistas.",
            $"Base 150   ·   Hope {esperanza}   ·   Journey {valorCambiosCronicas:+0;-0;0}\nEach node adds 20 and each point of Hope adds 1. Selling ends the chroniclers’ effects.",
            $"Base 150   ·   Esperança {esperanza}   ·   Viagem {valorCambiosCronicas:+0;-0;0}\nCada ponto do mapa soma 20 e cada ponto de Esperança soma 1. A venda encerra os efeitos dos cronistas.",
            $"基础150   ·   希望 {esperanza}   ·   旅程 {valorCambiosCronicas:+0;-0;0}\n每个节点增加20，每点希望增加1。售出后编年史家的效果结束。");
        estado.text = T("Se vende en asentamientos y puestos comerciales.", "Sell at a settlement or trading post.",
            "Venda em um assentamento ou posto comercial.", "可在定居点或贸易站出售。");
        if (!consulta)
        {
            vender.interactable = EnMercado();
            vender.GetComponentInChildren<TextMeshProUGUI>(true).color = vender.interactable ? Marfil : Suave;
        }
    }

    public void EcharSequito()
    {
        //--- Destruye el séquito de desertores
        CampaignManager.Instance.scMenuSequito.RemoverSequito(7);
        Destroy(gameObject);
    }
    public void VenderCronica()
    {
        //--- Vende la crónica
        if (!yaVendioCronica && EnMercado())
        {
            CampaignManager.Instance.CambiarOroActual(progresoCronica);
            CampaignManager.Instance.EscribirLog(TRADU.i.Traducir("-Se ha vendido la crónica del viaje por Oro: ") + progresoCronica);
            yaVendioCronica = true;
            Actualizar();
        }
    }
    
}


