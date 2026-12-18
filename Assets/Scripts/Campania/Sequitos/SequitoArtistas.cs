using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;

public class SequitoArtistas : MonoBehaviour
{
     [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        ficha.Efecto("+15 / -15", T("Esperanza", "Hope", "Esperança", "希望"),
            T("Ganas 15 de Esperanza cuando se unen y pierdes 15 si se van.", "Gain 15 Hope when they join and lose 15 if they leave.", "Ganhe 15 de Esperança quando entrarem na caravana e perca 15 se forem embora.", "他们加入时获得15点希望，离开时损失15点希望。"), 162);
        ficha.Efecto("+5", T("Feria", "Fair", "Feira", "集市"),
            T("La Feria da 5 de Esperanza adicional.", "The Fair grants 5 extra Hope.", "A Feira concede mais 5 de Esperança.", "举办集市可额外获得5点希望。"), 162);
        ficha.Efecto("1 / 3", T("Festín", "Feast", "Banquete", "宴席"),
            T("Cada 24 h, hay 1 posibilidad entre 3 de que celebren un festín y gasten entre 1 y 5 suministros.", "Every 24 h, there’s a 1 in 3 chance they’ll throw a feast and use 1–5 Supplies.", "A cada 24 h, há 1 chance em 3 de fazerem um banquete e gastarem de 1 a 5 Suprimentos.", "每过24小时，有三分之一的概率举办宴席，消耗1至5份补给。"), 162, riesgo: true);
    }

    void OnEnable()
    {
        Actualizar();
    }

    void Actualizar()
    {

        txtDesc.text = BitacoraTextos.T(
            "Llegaron con una feria ambulante. Sus números levantan el ánimo de la caravana. A veces, la fiesta sigue a costa de las provisiones.",
            "They came with a traveling fair. Their shows lift the caravan’s spirits. Sometimes the party carries on at the expense of the supplies.",
            "Chegaram com uma feira itinerante. Seus espetáculos animam a caravana. Às vezes, a festa continua à custa dos suprimentos.",
            "他们随流动集市而来，靠表演给车队打气。有时他们还会继续庆祝，花掉车队的补给。");

    }
    public void EcharSequito()
    {
        //--- Destruye el séquito de artistas
        CampaignManager.Instance.scMenuSequito.RemoverSequito(4);
        Destroy(gameObject);

    }
}

