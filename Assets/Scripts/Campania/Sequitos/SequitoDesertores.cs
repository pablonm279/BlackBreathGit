using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;

public class SequitoDesertores : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        // Valores centralizados en MiliciaBalance (BonificacionDesertores y CostoOroConDesertores).
        BonificacionMilicia bono = MiliciaBalance.BonificacionDesertores;
        int ahorroOro = MiliciaBalance.CostoOro - MiliciaBalance.CostoOroConDesertores;
        ficha.Efecto("+", T("Instruyen a la Milicia", "They drill the Militia", "Treinam a Milícia", "操练民兵"),
            T($"Milicianos: +{bono.vidaMaxima} Vida máxima, +{bono.ataque} Ataque y +{bono.danioPorcentaje}% Daño. Reclutar cuesta {ahorroOro} de Oro menos.",
              $"Militia: +{bono.vidaMaxima} max Health, +{bono.ataque} Attack and +{bono.danioPorcentaje}% Damage. Recruiting costs {ahorroOro} less Gold.",
              $"Milicianos: +{bono.vidaMaxima} de Vida máxima, +{bono.ataque} de Ataque e +{bono.danioPorcentaje}% de Dano. Recrutar custa {ahorroOro} de Ouro a menos.",
              $"民兵：最大生命+{bono.vidaMaxima}，攻击+{bono.ataque}，伤害+{bono.danioPorcentaje}%。招募少花{ahorroOro}金币。"), 162);
        ficha.Efecto("+10", T("Entrenamiento", "Training", "Treinamento", "训练"),
            T("Los personajes ganan 10 de experiencia adicional al entrenar.", "Characters gain 10 extra XP when they train.", "Os personagens ganham 10 de experiência extra ao treinar.", "角色训练时额外获得10点经验。"), 162);
        ficha.Efecto("-8", T("Al unirse", "On joining", "Ao entrar", "加入时"),
            T("Pierdes 8 de Esperanza al aceptarlos.", "Lose 8 Hope when you take them in.", "Perca 8 de Esperança ao acolhê-los.", "接纳他们时损失8点希望。"), 162, riesgo: true);
    }

    void OnEnable()
    {
        Actualizar();
    }

    void Actualizar()
    {
        txtDesc.text = BitacoraTextos.T(
            "Abandonaron sus puestos para sobrevivir. Ahora ofrecen defender la caravana a cambio de un sitio en ella. Algunos civiles aún desconfían de ellos.",
            "They deserted their posts to survive. Now they offer to defend the caravan in exchange for a place in it. Some civilians still don’t trust them.",
            "Abandonaram seus postos para sobreviver. Agora oferecem proteção em troca de um lugar na caravana. Alguns civis ainda desconfiam deles.",
            "他们为了活命离开了军队。如今，他们愿意保护车队，换一个同行的位置。有些平民仍然信不过他们。");

    }

    public void EcharSequito()
    {
        //--- Destruye el séquito de desertores
        CampaignManager.Instance.scMenuSequito.RemoverSequito(6);
        Destroy(gameObject);
    }

}

