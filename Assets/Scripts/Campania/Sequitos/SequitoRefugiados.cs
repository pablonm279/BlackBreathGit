using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;

public class SequitoRefugiados : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        ficha.Efecto("50 %", T("Suministros", "Supplies", "Suprimentos", "补给"),
            T("Consumen la mitad de suministros que los demás civiles.", "They use half as many Supplies as other civilians.", "Consomem metade dos Suprimentos dos demais civis.", "他们消耗的补给是其他平民的一半。"), 162);
        ficha.Efecto("+30", T("Al acogerlos", "Taking them in", "Ao acolhê-los", "接纳时"),
            T("Ganas 30 de Esperanza cuando se unen a la caravana.", "Gain 30 Hope when they join the caravan.", "Ganhe 30 de Esperança quando entrarem na caravana.", "他们加入车队时获得30点希望。"), 162);
        ficha.Efecto("-40", T("Si los pierdes", "If lost", "Se os perder", "失去时"),
            T("Perder a los refugiados cuesta 40 de Esperanza.", "Losing the refugees costs 40 Hope.", "Perder os refugiados custa 40 de Esperança.", "失去难民会损失40点希望。"), 162, riesgo: true);
    }

    void OnEnable()
    {
        Actualizar();
    }

    void Actualizar()
    {
        txtDesc.text = BitacoraTextos.T(
            "Llevan tiempo en el camino y apenas les queda comida. Entre ellos hay ancianos, mujeres y niños. La caravana les ha hecho sitio.",
            "They’ve spent a long time on the road, and their food is almost gone. There are elders, women, and children among them. The caravan has made room for them.",
            "Estão na estrada há muito tempo e quase não têm comida. Há idosos, mulheres e crianças entre eles. A caravana abriu espaço para acolhê-los.",
            "他们在路上奔波已久，食物所剩无几。队伍里有老人、妇女和孩子。车队收留了他们。");

    }

    public void EcharSequito()
    {
        //--- Destruye el séquito de desertores
        CampaignManager.Instance.scMenuSequito.RemoverSequito(8);
        Destroy(gameObject);
    }

}

