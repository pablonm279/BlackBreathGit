using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static BitacoraTextos;
using static SequitoPanelVisual;

public class SequitoHerboristas : MonoBehaviour
{
    //---
    [SerializeField] TextMeshProUGUI txtDesc;

    [SerializeField] TextMeshProUGUI txtTituloBalsamoFort;
    [SerializeField] TextMeshProUGUI txtDescripcionBalsamoFort;
    [SerializeField] TextMeshProUGUI txtTituloBalsamoReflej;
    [SerializeField] TextMeshProUGUI txtDescripcionBalsamoReflej;
    [SerializeField] TextMeshProUGUI txtTituloBalsamoMental;
    [SerializeField] TextMeshProUGUI txtDescripcionBalsamoMental;

    public int vecesEnClaro = 0;
    [SerializeField] TextMeshProUGUI txtMecanica;

    public int cantBalsamoFort = 2;
    [SerializeField] TextMeshProUGUI txstCantBalsamoFort;

    public int cantBalsamoReflej = 2;
    [SerializeField] TextMeshProUGUI txstCantBalsamoReflej;
    public int cantBalsamoMental = 2;
    [SerializeField] TextMeshProUGUI txstCantBalsamoMental;
    TextMeshProUGUI valorActual;

    internal void PrepararVista(SequitoPanelVisual.Ficha ficha)
    {
        valorActual = ficha.Efecto("", T("Curación pasiva", "Passive healing", "Cura passiva", "被动治疗"),
            T("Mejora la curación de toda la caravana.", "Improves healing for the whole caravan.", "Melhora a cura de toda a caravana.", "提高整支车队的治疗效果。"), 72);
        ficha.Efecto("+3%", T("Claros", "Glades", "Clareiras", "林间空地"),
            T("Cada claro suma 3 puntos al porcentaje de curación.", "Each Glade adds 3 percentage points to healing.", "Cada clareira soma 3 pontos percentuais à cura.", "每处林间空地使治疗加成提高3个百分点。"), 72);
        ficha.Efecto("+2%", T("Riesgo al descansar", "Risk at camp", "Risco ao descansar", "休息风险"),
            T("La probabilidad de ataque sube 2 puntos porcentuales.", "Attack risk rises by 2 percentage points.", "A chance de ataque sobe 2 pontos percentuais.", "袭击概率提高2个百分点。"), 72, riesgo: true);
        PrepararTienda(ficha);
        Actualizar();
    }

    const int PrecioBalsamo = 50;
    readonly Image[] iconos = new Image[3];
    readonly Button[] compras = new Button[3];
    readonly TextMeshProUGUI[] precios = new TextMeshProUGUI[3];
    TextMeshProUGUI saldo;

    void PrepararTienda(Ficha ficha)
    {
        var panel = ficha.panel;
        Texto(panel, "Reposición", T("Bálsamos · Se reponen al descansar", "Balms · Rest to restock",
            "Bálsamos · Repostos ao descansar", "药膏 · 休息时补货"), 30, 433, 370, 34, 18, ficha.tinta);
        saldo = Texto(panel, "Saldo", "", 402, 433, 148, 34, 17, Bronce, TextAlignmentOptions.MidlineRight);
        if (ficha.consulta) return;
        string[] nombres = { "BalsamoFortaleza", "BalsamoEnergizante", "BalsamoClaridad" };
        var titulos = new[] { txtTituloBalsamoFort, txtTituloBalsamoReflej, txtTituloBalsamoMental };
        var efectos = new[] { txtDescripcionBalsamoFort, txtDescripcionBalsamoReflej, txtDescripcionBalsamoMental };
        var cantidades = new[] { txstCantBalsamoFort, txstCantBalsamoReflej, txstCantBalsamoMental };
        for (int i = 0; i < 3; i++)
        {
            var fila = (RectTransform)panel.Find(nombres[i]);
            fila.gameObject.SetActive(true);
            fila.localScale = Vector3.one;
            VistaCampaniaUI.Ubicar(fila, 30, 470 + 81 * i, 520, 75);
            compras[i] = fila.GetComponent<Button>();
            EstiloBoton(compras[i], false);
            iconos[i] = VistaCampaniaUI.Sólido(Rect(fila, "Bálsamo", 10, 7, 61, 61), Color.white);
            iconos[i].preserveAspect = true;
            cantidades[i].fontStyle = FontStyles.Normal;
            titulos[i].font = TipografiaInterfaz.Nombre;
            efectos[i].font = TipografiaInterfaz.Detalle;
            cantidades[i].font = TipografiaInterfaz.Datos;
            Ubicar(titulos[i], fila, 74, 6, 270, 27, 18, Marfil, TextAlignmentOptions.MidlineLeft);
            Ubicar(efectos[i], fila, 74, 33, 270, 36, 15, Suave, TextAlignmentOptions.TopLeft);
            Ubicar(cantidades[i], fila, 346, 8, 155, 27, 19, Bronce, TextAlignmentOptions.MidlineRight);
            precios[i] = Texto(fila, "Compra", "", 344, 36, 157, 28, 15, Marfil, TextAlignmentOptions.MidlineRight);
        }
    }

    void OnEnable()
    {
        Actualizar();
    }

    public void Actualizar()
    {
        txtTituloBalsamoFort.text = T("Bálsamo Reforzante", "Fortifying Balm", "Bálsamo Fortalecedor", "强化药膏");
        txtDescripcionBalsamoFort.text = T("+2 TS Fortaleza durante el combate.", "+2 Fortitude Save during combat.", "+2 Fortitude durante o combate.", "战斗中坚韧豁免 +2。");
        txtTituloBalsamoReflej.text = T("Bálsamo Energizante", "Energizing Balm", "Bálsamo Energizante", "活力药膏");
        txtDescripcionBalsamoReflej.text = T("+2 TS Reflejos durante el combate.", "+2 Reflex Save during combat.", "+2 Reflexos durante o combate.", "战斗中反射豁免 +2。");
        txtTituloBalsamoMental.text = T("Bálsamo de Claridad", "Balm of Clarity", "Bálsamo de Clareza", "清明药膏");
        txtDescripcionBalsamoMental.text = T("+2 TS Mental durante el combate.", "+2 Mental Save during combat.", "+2 Mental durante o combate.", "战斗中心智豁免 +2。");

        txtDesc.text = BitacoraTextos.T(
            "Preparan bálsamos con lo que recogen en el camino. Cuando la caravana acampa, se alejan en busca de hierbas, incluso en terreno peligroso.",
            "They make balms from herbs gathered on the road. When the caravan makes camp, they go looking for more, even in dangerous territory.",
            "Preparam bálsamos com as ervas que recolhem pelo caminho. Quando a caravana acampa, saem à procura de mais, mesmo em terreno perigoso.",
            "他们用沿途采来的草药制作药膏。车队扎营后，他们还会外出采药，哪怕附近并不安全。");
        int bonoCuracion = 3 + vecesEnClaro * 3;
        if (valorActual != null) valorActual.text = $"+{bonoCuracion}%";

        if (saldo == null || compras[0] == null || CampaignManager.Instance == null) return;
        var cm = CampaignManager.Instance;
        int oro = cm.GetOroActuales();
        saldo.text = T("Oro", "Gold", "Ouro", "金币") + "  " + oro;
        bool espacio = cm.scMenuPersonajes != null && cm.scMenuPersonajes.scEquipo != null &&
            cm.scMenuPersonajes.scEquipo.HayEspacioInventario();
        for (int i = 0; i < compras.Length; i++)
        {
            int cantidad = Existencias(i + 1);
            bool alcanza = oro >= PrecioBalsamo;
            var item = Balsamo(cm.scContprefab, i + 1);
            iconos[i].sprite = item != null ? item.IconoVisible : null;
            iconos[i].enabled = iconos[i].sprite != null;
            iconos[i].color = cantidad > 0 ? Color.white : Color.gray;
            compras[i].interactable = item != null && espacio && cantidad > 0 && alcanza;
            var importe = i == 0 ? txstCantBalsamoFort : i == 1 ? txstCantBalsamoReflej : txstCantBalsamoMental;
            importe.text = Precio(PrecioBalsamo, alcanza) + T(" oro", " gold", " ouro", " 金币");
            precios[i].color = compras[i].interactable ? Marfil : Aviso;
            precios[i].text = cantidad <= 0 || item == null ? T("Agotado", "Sold out", "Esgotado", "售罄")
                : !espacio ? T("Inventario lleno", "Inventory full", "Inventário cheio", "背包已满")
                : !alcanza ? OroInsuficiente
                : T("Comprar", "Buy", "Comprar", "购买");
            if (cantidad > 0) precios[i].text += $"  ·  {cantidad}/2";
        }
    }

    static Consumible Balsamo(ContenedorPrefabsCamp catalogo, int n) => catalogo == null ? null : n switch
    {
        1 => catalogo.BalsamoFortalecedor,
        2 => catalogo.BalsamoEnergizante,
        3 => catalogo.BalsamoClaridad,
        _ => null
    };

    int Existencias(int n) => n switch
    {
        1 => cantBalsamoFort, 2 => cantBalsamoReflej, 3 => cantBalsamoMental, _ => 0
    };

    public void EcharSequito()
    {
        //--- Destruye el séquito de artistas
        CampaignManager.Instance.scMenuSequito.RemoverSequito(5);
        Destroy(gameObject);
    }

    public void comprarbalsamos(int n)
    {
        var cm = CampaignManager.Instance;
        var equipo = cm.scMenuPersonajes.scEquipo;
        if (Existencias(n) > 0 && cm.GetOroActuales() >= PrecioBalsamo && equipo.HayEspacioInventario())
        {
            var prefab = Balsamo(cm.scContprefab, n);
            if (prefab == null) return;
            var item = Instantiate(prefab);
            equipo.listInventario.Add(item.gameObject);
            if (n == 1) cantBalsamoFort--;
            else if (n == 2) cantBalsamoReflej--;
            else cantBalsamoMental--;
            cm.CambiarOroActual(-PrecioBalsamo);
            RuntimeAnalytics.TrackResourceSink("gold", PrecioBalsamo, "merchant_item", RuntimeAnalytics.ItemToken(item));
            RuntimeAnalytics.TrackItemAcquired(item, "herbalists");
            equipo.RefrescarInventarioSiAbierto();
        }
        Actualizar();
    }
}
