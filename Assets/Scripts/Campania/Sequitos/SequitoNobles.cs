using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;

public class SequitoNobles : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;

    TextMeshProUGUI valorActual;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        valorActual = ficha.Efecto("", T("Donación por nodo", "Donation per node", "Doação por ponto", "每个节点的捐赠"),
            T("Con tu Esperanza actual, donarán esta cantidad de oro al llegar. Dan 1 por cada 3 puntos de Esperanza.", "Gold on arrival at current Hope. They donate 1 Gold for every 3 Hope.", "Ouro na chegada com a Esperança atual. Doam 1 de ouro a cada 3 de Esperança.", "按当前希望估计的抵达捐款。每3点希望捐献1金币。"), 162);
        ficha.Efecto("-2", T("Fatiga", "Fatigue", "Fadiga", "疲劳"),
            T("Pierdes 2 de Esperanza al viajar con 4 o más de fatiga.", "Lose 2 Hope when traveling with 4 or more Fatigue.", "Perca 2 de Esperança ao viajar com 4 ou mais de Fadiga.", "疲劳达到4点或更高时出行，会损失2点希望。"), 162, riesgo: true);
        ficha.Efecto("+4 %", T("Emboscadas", "Ambushes", "Emboscadas", "伏击"),
            T("Su riqueza aumenta en 4 puntos porcentuales el riesgo de emboscada.", "Their wealth raises ambush risk by 4 percentage points.", "A riqueza deles aumenta o risco de emboscada em 4 pontos percentuais.", "他们的财富会使伏击概率提高4个百分点。"), 162, riesgo: true);
        Actualizar();
    }

    void OnEnable()
    {
        Actualizar();
    }

    internal void Actualizar()
    {
        txtDesc.text = BitacoraTextos.T(
            "Dejaron sus tierras y ahora viajan con la caravana. Aportan parte de su fortuna para conservar su lugar. Cuando falta descanso, son los primeros en quejarse.",
            "They left their estates and now travel with the caravan. They pay their way with what’s left of their fortunes. When the caravan goes too long without rest, they’re the first to complain.",
            "Deixaram suas terras e agora viajam com a caravana. Contribuem com parte de sua fortuna para garantir seu lugar. Quando falta descanso, são os primeiros a reclamar.",
            "他们舍弃领地，随车队同行，并拿出一部分家财来保住自己的位置。车队休息不够时，他们总是最先抱怨。");
        if (valorActual != null && CampaignManager.Instance != null)
            valorActual.text = "+" + CampaignManager.Instance.GetEsperanzaActual() / 3;

    }

    public void EcharSequito()
    {
        //--- Destruye el séquito de nobles
        CampaignManager.Instance.scMenuSequito.RemoverSequito(9);
        Destroy(gameObject);
    }

}

