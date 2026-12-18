using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;
using static SequitoPanelVisual;

public class SequitoClerigos : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtMecanica;
     [SerializeField] TextMeshProUGUI txtPlegaria;

    [SerializeField] TextMeshProUGUI costooroplegaria;

    TextMeshProUGUI txtBotonPlegaria;

    const int CostoPlegaria = 150;

    int zonaIdUltimaPlegaria = -1;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        ficha.Efecto("+15 / -20", T("Esperanza", "Hope", "Esperança", "希望"),
            T("Ganas 15 de Esperanza cuando los clérigos se unen a la caravana. Si los pierdes, pierdes 20 de Esperanza.", "Gain 15 Hope when the clerics join the caravan. Lose 20 Hope if you lose them.", "Ganhe 15 de Esperança quando os clérigos se juntarem à caravana. Se perdê-los, perca 20 de Esperança.", "神职人员加入车队时，获得15点希望。失去他们时，损失20点希望。"), 94);
        ficha.Efecto("21 %", T("Durante el viaje", "On the road", "Durante a viagem", "旅途中"),
            T("En cada viaje hay un 21% de probabilidad de reducir en 5 h el avance del Aliento Negro.", "Each journey has a 21% chance to reduce the Black Breath’s advance by 5 h.", "A cada viagem, há 21% de chance de reduzir em 5 h o avanço do Sopro Negro.", "每次行程有21%的概率使黑息少推进5小时。"), 94);
        ficha.Efecto("!", T("El Aliento Negro", "The Black Breath", "O Sopro Negro", "黑息"),
            T("Si el Aliento Negro sobrepasa a la caravana, los clérigos mueren.", "The clerics die if the Black Breath overtakes the caravan.", "Se o Sopro Negro ultrapassar a caravana, os clérigos morrem.", "黑息一旦越过车队，神职人员就会死亡。"), 94, riesgo: true);
        PrepararPlegaria(ficha);
    }

    Button donar;
    TextMeshProUGUI oro;

    void PrepararPlegaria(Ficha ficha)
    {
        var panel = ficha.panel;
        Banda(panel, "SeqPlegaria", 30, 504, 520, 201, ficha.tinta).SetAsFirstSibling();
        Texto(panel, "SeqOracion", T("Plegaria", "Prayer", "Oração", "祈祷"), 46, 512, 270, 32, 22, ficha.tinta);
        oro = Texto(panel, "Oro", "", 325, 512, 208, 32, 18, Bronce, TextAlignmentOptions.MidlineRight);
        txtPlegaria.gameObject.SetActive(true);
        Ubicar(txtPlegaria, panel, 46, 550, 488, 71, 18, Marfil, TextAlignmentOptions.TopLeft);
        if (ficha.consulta) return;
        donar = Accion((RectTransform)panel.Find("Plegaria"), 45, 637, 220, 48);
        costooroplegaria.gameObject.SetActive(true);
        Ubicar(costooroplegaria, panel, 276, 630, 256, 60, 17, Aviso, TextAlignmentOptions.Center);
        Actualizar();
    }

    void OnEnable()
    {
        Actualizar();
    }

    internal void Actualizar()
    {

        ActualizarTextoBotonPlegaria();
        txtDesc.text = TRADU.i.nIdioma switch
        {
            TRADU.IdiomaIngles => "The clerics of the Purifying Radiant Sun stood against the Lich. Few survived. Some are still making for the port, holding back the Black Breath as they go.",
            TRADU.IdiomaPortugues => "Os clérigos do Sol Radiante Purificador enfrentaram o Lich. Poucos sobreviveram. Alguns ainda seguem rumo ao porto, contendo o avanço do Sopro Negro pelo caminho.",
            TRADU.IdiomaChinoSimplificado => "净化耀阳的神职人员曾与巫妖交战。幸存者寥寥无几。有人仍在赶往港口，沿途阻挡黑息。",
            _ => "Los clérigos del Sol Radiante Purificador se enfrentaron al Liche. Pocos sobrevivieron. Algunos aún van rumbo al puerto, conteniendo el avance del Aliento Negro."
        };

        txtPlegaria.text = TRADU.i.nIdioma switch
        {
            TRADU.IdiomaIngles => "Push back the Black Breath by 5 h, gain 10 Hope, and bless the party for 72 h. Once per region.",
            TRADU.IdiomaPortugues => "Faça o Sopro Negro recuar 5 h, ganhe 10 de Esperança e abençoe o grupo por 72 h. Uma vez por região.",
            TRADU.IdiomaChinoSimplificado => "使黑息后退5小时，获得10点希望，并为队伍施加持续72小时的祝福。每个区域限一次。",
            _ => "Haz retroceder el Aliento Negro 5 h, gana 10 de Esperanza y bendice al grupo durante 72 h. Una vez por región."
        };

        if (donar == null) return;
        int saldo = CampaignManager.Instance.GetOroActuales();
        bool usada = YaSeHizoPlegariaEnRegionActual();
        oro.text = T("Oro", "Gold", "Ouro", "金币") + "  " + saldo;
        donar.interactable = !usada && saldo >= CostoPlegaria;
        costooroplegaria.text = usada
            ? T("Ya rezaste en esta región.", "Already prayed in this region.", "Você já fez a oração nesta região.", "已在本区域祈祷。")
            : saldo < CostoPlegaria ? OroInsuficiente : "";
    }

    internal static string NombreFicha => TRADU.i?.nIdioma switch
    {
        TRADU.IdiomaIngles => "Cleric Retinue",
        TRADU.IdiomaPortugues => "Clérigos do Sol Radiante",
        TRADU.IdiomaChinoSimplificado => "耀阳神职人员",
        _ => "Clérigos del Sol Radiante"
    };

    // El texto del boton "Plegaria" estaba fijo en el prefab: se traduce aca igual que las demas descripciones.
    void ActualizarTextoBotonPlegaria()
    {
        if (txtBotonPlegaria == null && txtPlegaria != null && txtPlegaria.transform.parent != null)
        {
            Transform boton = txtPlegaria.transform.parent.Find("Plegaria");
            if (boton != null)
            {
                txtBotonPlegaria = boton.GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }

        if (txtBotonPlegaria == null)
        {
            return;
        }

        txtBotonPlegaria.text = TRADU.i.nIdioma switch
        {
            TRADU.IdiomaIngles => $"Donate {CostoPlegaria} Gold",
            TRADU.IdiomaPortugues => $"Doar {CostoPlegaria} de ouro",
            TRADU.IdiomaChinoSimplificado => $"捐献{CostoPlegaria}金币",
            _ => $"Donar {CostoPlegaria} de oro"
        };
    }

    public void HacerPlegaria()
    {
        int oroActual = CampaignManager.Instance.GetOroActuales();
        if (!YaSeHizoPlegariaEnRegionActual() && oroActual >= CostoPlegaria)
        {
            CampaignManager.Instance.CambiarOroActual(-CostoPlegaria);
            CampaignManager.Instance.CambiarEsperanzaActual(10);
            CampaignManager.Instance.CambiarValorAlientoNegroHoras(-5f);
            List<Personaje> personajes = CampaignManager.Instance.scMenuPersonajes.listaPersonajes;

            foreach (Personaje personaje in personajes)
            {
                personaje.AplicarBendecidoHoras(72f);
            }
             zonaIdUltimaPlegaria = ObtenerZonaActualId();
        }

        Actualizar();
    }

    public void EcharSequito()
    {
        //--- Destruye el séquito de artistas
        CampaignManager.Instance.scMenuSequito.RemoverSequito(10);
        Destroy(gameObject);
    }

    int ObtenerZonaActualId()
    {
        if (CampaignManager.Instance == null || CampaignManager.Instance.scAtributosZona == null)
        {
            return -1;
        }

        return CampaignManager.Instance.scAtributosZona.ID;
    }

    bool YaSeHizoPlegariaEnRegionActual()
    {
        int zonaActualId = ObtenerZonaActualId();
        return zonaActualId > 0 && zonaIdUltimaPlegaria == zonaActualId;
    }

    public int ObtenerZonaIdUltimaPlegaria()
    {
        return zonaIdUltimaPlegaria;
    }

    public void RestaurarZonaIdUltimaPlegaria(int zonaId)
    {
        zonaIdUltimaPlegaria = zonaId > 0 ? zonaId : -1;
        Actualizar();
    }
}

