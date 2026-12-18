using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class PanelInformacionRegion
{
    private const string HistoriaPasoEs =
        "El sendero se estrecha a medida que la caravana sube hacia el antiguo <b>Paso del " +
        "Vientohelado</b>.\n\nEl viento silba día y noche entre las grietas de la roca. A veces, en ese " +
        "silbido se oyen los lamentos de quienes nunca llegaron al otro lado.\n\nDesde los riscos y las " +
        "cuevas, la <b>Tribu Kale’Tav</b> acecha a los viajeros. Los Kale’Tav saben que se acerca el " +
        "<b>Aliento Negro</b> y se niegan a abandonar sus tierras. Cada vez ofrecen más sacrificios. " +
        "Confían en que su ritual los protegerá.";

    private const string HistoriaPasoEn =
        "The trail narrows as the caravan climbs towards the ancient <b>Frozenwind Passage</b>.\n\nDay " +
        "and night, the wind whistles through cracks in the rock. Sometimes it sounds like the cries of " +
        "those who never reached the other side.\n\nFrom the cliffs and caves, the <b>Kale’Tav Tribe</b> " +
        "lies in wait for travellers. The Kale’Tav know the <b>Black Breath</b> is coming. They refuse to " +
        "leave their land. Instead, they offer ever more sacrifices, trusting their ritual to protect " +
        "them.";

    private const string HistoriaPasoPt =
        "A trilha se estreita à medida que a caravana sobe rumo ao antigo <b>Passo do Vento " +
        "Gélido</b>.\n\nDia e noite, o vento assobia pelas fendas da rocha. Às vezes, nesse assobio, dá " +
        "para ouvir os lamentos de quem nunca chegou ao outro lado.\n\nDo alto dos penhascos e de dentro " +
        "das cavernas, a <b>Tribo Kale’Tav</b> espreita os viajantes. Os Kale’Tav sabem que o <b>Respiro " +
        "Negro</b> se aproxima e se recusam a abandonar suas terras. Fazem cada vez mais sacrifícios, na " +
        "esperança de que o ritual os proteja.";

    private void CrearMecanicaPaso(RectTransform panel, Sprite ritual)
    {
        var pagina = Rect("Página de mecánica", panel);
        Posicionar(pagina, 46f, 210f, 552f, 384f);
        paginas[1] = pagina;

        SpriteEn(pagina, "Icono de ritual", ritual, 22f, 14f, 35f, 36f).preserveAspect = true;
        Texto(pagina, "Título", 62f, 10f, 467f, 49f, 38f, Tinta, FontStyles.Normal,
            "Rituales de Kale’Tav", "Kale’Tav Rituals", "Rituais Kale’Tav", "凯尔塔夫仪式");

        var area = AreaLectura(pagina, 63f, 306f);
        var contenido = Rect("Reglas de los rituales", area);
        Posicionar(contenido, 0f, 0f, 0f, 0f);
        contenido.anchorMax = Vector2.one;
        var columna = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        columna.spacing = 1f;
        columna.padding = new RectOffset(0, 2, 0, 8);
        columna.childControlWidth = columna.childControlHeight = true;
        columna.childForceExpandWidth = true;
        columna.childForceExpandHeight = false;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ReglaRitual(contenido, "Aviso de ritual", 21f, Tinta, FontStyles.Normal,
            "Los tambores delatan el nodo ritual.", "Drums reveal ritual nodes.",
            "Os tambores revelam o nó ritual.", "鼓声会暴露仪式节点。");
        ReglaRitual(contenido, "Pérdida de esperanza", 21f, Oxido, FontStyles.Bold,
            "−5 Esperanza al aparecer un ritual.", "−5 Hope when a ritual begins.",
            "−5 Esperança quando um ritual começa.", "仪式开始时，希望−5。");

        SeccionRitual(contenido, new[] { "Si dejas atrás el nodo", "If you leave the node behind",
            "Se deixar o nó para trás", "若将该节点抛在身后" },
            "Los Kale’Tav ganan <b>+1 Fuerza</b> (máx. 4).",
            "The Kale’Tav gain <b>+1 Strength</b> (max. 4).",
            "Os Kale’Tav ganham <b>+1 Força</b> (máx. 4).",
            "凯尔塔夫人获得<b>+1力量</b>（上限为4）。");

        SeccionRitual(contenido, new[] { "Si aumenta la Fuerza", "When Strength rises",
            "Quando a Força aumenta", "力量提升时" },
            "TS de Mental (<b>CD 10 + 2 × Fuerza</b>).",
            "Mental Save (<b>DC 10 + 2 × Strength</b>).",
            "TS de Mental (<b>CD 10 + 2 × Força</b>).",
            "进行心智豁免（<b>DC 10 + 2 × 力量</b>）。");

        SeccionRitual(contenido, new[] { "Cómo romper la maldición", "How to lift the curse",
            "Como quebrar a maldição", "如何解除诅咒" },
            "Vence en el nodo ritual o sal del Paso.", "Win at the ritual node or leave the Pass.",
            "Vença no nó ritual ou saia do Passo.", "在仪式节点获胜，或离开山口。");

        SeccionRitual(contenido, new[] { "Efectos de la maldición", "Effects of the curse",
            "Efeitos da maldição", "诅咒效果" },
            "Si fallas la TS de Mental, <b>−15% de curación</b> en campaña y, en batalla, <b>−1 Defensa y −1 a todas las TS</b>. Las Purificadoras son inmunes.",
            "On a failed Mental Save, <b>−15% healing</b> in the campaign and <b>−1 Defense and −1 to all Saves</b> in battle. Purifiers are immune.",
            "Se falhar no TS de Mental, <b>−15% de cura</b> na campanha e, em batalha, <b>−1 Defesa e −1 em todos os TS</b>. As Purificadoras são imunes.",
            "心智豁免失败时，战役中的<b>治疗量−15%</b>，战斗中<b>防御−1且所有豁免−1</b>。净化者免疫。");

        SeccionRitual(contenido, new[] { "Poder de la tribu", "Tribal power",
            "Poder da tribo", "部族之力" },
            "Empieza en <b>1 Fuerza</b>. Por punto, sus guerreros ganan <b>+10% de daño y vida</b>, <b>+1 a las TS de Mental y Fortaleza</b> y <b>−15% de Resistencia Divina</b>.",
            "They start at <b>1 Strength</b>. Per point, their warriors gain <b>+10% damage and health</b>, <b>+1 to Mental and Fortitude Saves</b> and <b>−15% Divine Resistance</b>.",
            "A Força começa em <b>1</b>. Por ponto, seus guerreiros ganham <b>+10% de dano e vida</b>, <b>+1 nos TS de Mental e Fortitude</b> e <b>−15% de Resistência Divina</b>.",
            "初始<b>力量为1</b>。每点力量使战士获得<b>+10%伤害与生命</b>、<b>+1心智与坚韧豁免</b>，并使<b>神圣抗性−15%</b>。");

        SeccionRitual(contenido, new[] { "Cuándo aparece un ritual", "When rituals begin",
            "Quando começa um ritual", "仪式何时开始" },
            "Si no hay un ritual por delante, la probabilidad base es del <b>30%</b> al avanzar o descansar. Cada tirada seguida sin ritual suma <b>15 puntos porcentuales</b>.",
            "With no ritual ahead, there is a <b>30%</b> base chance when traveling or resting. Each consecutive roll without a ritual adds <b>15 percentage points</b>.",
            "Sem ritual adiante, a chance base é de <b>30%</b> ao avançar ou descansar. Cada rolagem seguida sem ritual soma <b>15 pontos percentuais</b>.",
            "前方没有仪式时，行进或休息有<b>30%</b>基础概率触发仪式。每次连续未触发增加<b>15个百分点</b>。");

        scrollMecanica = CrearScroll(pagina, area, contenido, 63f, 306f);
    }

    private void SeccionRitual(Transform contenido, string[] titulos, params string[] parrafos)
    {
        var linea = SpriteEn(contenido, "Separador", null, 0f, 0f, 0f, 0f);
        linea.color = RayaPapel;
        var separador = linea.gameObject.AddComponent<LayoutElement>();
        separador.minHeight = separador.preferredHeight = 1f;
        ReglaRitual(contenido, "Título de regla", 22f, Tinta, FontStyles.Bold, titulos);
        ReglaRitual(contenido, "Regla", 21f, Tinta, FontStyles.Normal, parrafos);
    }

    private void ReglaRitual(Transform contenido, string nombre, float tamano, Color color,
        FontStyles estilo, params string[] idiomas)
    {
        var texto = Texto(contenido, nombre, 0f, 0f, 0f, 0f, tamano, color, estilo, idiomas);
        texto.enableAutoSizing = false;
        texto.textWrappingMode = TextWrappingModes.Normal;
    }
}
