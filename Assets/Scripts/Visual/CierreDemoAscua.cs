using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static BitacoraTextos;

internal sealed class CierreDemoAscua : MonoBehaviour
{
    TMP_Text titulo, relato, nota, rotuloMenu, rotuloSteam, rotuloDiscord, rotuloOpinion;
    Button volver;

    internal static void Preparar(GameObject victoria)
    {
        if (victoria.TryGetComponent<CierreDemoAscua>(out _)) return;
        victoria.AddComponent<CierreDemoAscua>();
    }

    void Awake()
    {
        transform.Find("TITULO").gameObject.SetActive(false);
        transform.Find("Text (TMP)").gameObject.SetActive(false);
        var panel = transform.Find("Fondo");
        (titulo, relato, nota) = MenuAscua.PanelFinalDemo((RectTransform)transform, panel);
        // La vuelta de página de la victoria conserva su duración y su sonido.
        LibroDocumento.Vincular(panel, "Acta");

        var iconoAnterior = transform.Find("Discord/Image");
        if (iconoAnterior) iconoAnterior.gameObject.SetActive(false);
        var steam = Opcion("Wishlist", -228, 109, 214, out rotuloSteam);
        var discord = Opcion("Discord", 0, 109, 202, out rotuloDiscord);
        var opinion = Opcion("Feedback", 228, 109, 214, out rotuloOpinion);
        volver = Opcion("Continuar", 0, 181, 312, out rotuloMenu);

        steam.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = discord, selectOnDown = volver };
        discord.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = steam, selectOnRight = opinion, selectOnDown = volver };
        opinion.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = discord, selectOnDown = volver };
        volver.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = discord };
    }

    Button Opcion(string nombre, float x, float y, float ancho, out TMP_Text rotulo)
    {
        var boton = MenuAscua.BotonDemo(transform.Find(nombre), x, y, ancho, out rotulo,
            nombre == "Continuar" ? "Cierre" : "Pulso");
        if (rotulo.TryGetComponent<TraduccionRapida>(out var anterior)) anterior.enabled = false;
        return boton;
    }

    void OnEnable()
    {
        TRADU.IdiomaActualizado += Traducir;
        Traducir(Idioma);
        if (volver && EventSystem.current) EventSystem.current.SetSelectedGameObject(volver.gameObject);
    }

    void OnDisable() => TRADU.IdiomaActualizado -= Traducir;

    void Traducir(int idioma)
    {
        if (idioma == TRADU.IdiomaChinoSimplificado) ChineseFontFallback.EnsureRegistered();
        titulo.text = T("Fin de la demo", "End of the demo", "Fim da demo", "试玩结束");
        relato.text = T(
            "El último carro sale del Bosque Ardiente con ceniza en las lonas. A sus espaldas, entre los troncos, todavía se ven las brasas.\nPor delante queda el camino al Puerto de Serria. Gracias por guiar a la caravana hasta aquí.",
            "The last wagon leaves the Burning Forest with ash on its canvas. Behind it, embers still glow among the trees.\nThe road to the Port of Serria lies ahead. Thank you for guiding the caravan this far.",
            "A última carroça sai da Floresta Ardente com cinzas sobre a lona. Atrás dela, ainda há brasas acesas entre as árvores.\nÀ frente está o caminho para o Porto de Serria. Agradecemos por guiar a caravana até aqui.",
            "最后一辆马车驶出了燃烧之森，篷布上落满了灰烬。回望来路，林木间仍闪着余火。\n通往塞里亚港的路还在前方。感谢你一路引领商队走到这里。");
        nota.text = T(
            "¿Qué decisión del viaje te costó más tomar? Nos gustaría leer tu historia.",
            "Which decision on the road was the hardest to make? We’d love to hear your story.",
            "Qual foi a decisão mais difícil da viagem? Queremos conhecer a sua história.",
            "旅途中，哪个决定最让你为难？我们很想听听你的故事。");
        rotuloSteam.text = T("Lista de deseos", "Steam wishlist", "Lista de desejos", "Steam 愿望单");
        rotuloDiscord.text = "Discord";
        rotuloOpinion.text = T("Dar mi opinión", "Give feedback", "Dar minha opinião", "提交反馈");
        rotuloMenu.text = T("Volver al menú", "Return to menu", "Voltar ao menu", "返回主菜单");
    }
}
