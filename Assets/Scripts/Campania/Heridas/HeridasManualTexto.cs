using System.Text.RegularExpressions;

// Textos del Manual (Bitacora) para el sistema de heridas, en ES/EN/PT/ZH.
// El tema "Heridas y Muerte" se arma por codigo; el parrafo viejo de "---Heridas" del tema Personajes
// (texto serializado en la escena y en zh-Hans.json) se reemplaza al leerlo por un resumen que remite aca.
public static class HeridasManualTexto
{
    public const int TemaManual = 9;

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    public static string Titulo => T("Heridas y Muerte", "Wounds and Death", "Ferimentos e Morte", "伤势与死亡");

    internal static string Efectos(GravedadHeridaCampania gravedad)
    {
        var mod = SistemaHeridasCampania.ModificadoresCombate(gravedad);
        return gravedad == GravedadHeridaCampania.Grave
            ? string.Format(T("{0} Ataque, {1} Defensa y {2} PA máximo. Aplica Baja Moral", "{0} Attack, {1} Defense and {2} Max AP. Applies Low Morale", "{0} de Ataque, {1} de Defesa e {2} de PA máximo. Aplica Moral Baixa", "攻击 {0}，防御 {1}，最大行动点 {2}。附加低士气"), mod.ataque, mod.defensa, mod.apMax)
            : string.Format(T("{0} Ataque y {1} Defensa", "{0} Attack and {1} Defense", "{0} de Ataque e {1} de Defesa", "攻击 {0}，防御 {1}"), mod.ataque, mod.defensa);
    }

    public static string[] Parrafos()
    {
        return new[]
        {
            T("<b>---Caer en combate</b>\n\nAl terminar una batalla, cada personaje que cayó hace una <b>tirada de Gravedad</b>: 1d20 + TS Fortaleza contra DC 9, +1 por cada 3 de daño sobrante del golpe que lo derribó, +3 por cada Cicatriz y +3 si la batalla se perdió. Empatar es ganar. Además gana 1 <b>Cicatriz</b>.",
              "<b>---Falling in battle</b>\n\nWhen a battle ends, every character who fell makes a <b>Severity roll</b>: 1d20 + Fortitude Save against DC 9, +1 per 3 excess damage from the blow that downed them, +3 per Scar and +3 if the battle was lost. A tie is a success. They also gain 1 <b>Scar</b>.",
              "<b>---Cair em combate</b>\n\nAo terminar uma batalha, cada personagem que caiu faz uma <b>rolagem de Gravidade</b>: 1d20 + TS Fortaleza contra DC 9, +1 a cada 3 de dano excedente do golpe que o derrubou, +3 por Cicatriz e +3 se a batalha foi perdida. Empatar é passar. Além disso ganha 1 <b>Cicatriz</b>.",
              "<b>---战斗中倒下</b>\n\n战斗结束时，每名倒下的角色都要进行<b>伤势严重度检定</b>：1d20 + 坚韧豁免，对抗 DC 9；击倒他的那一击每溢出3点伤害 DC +1，每道伤疤 DC +3，战斗失败再 +3。打平视为成功。角色还会留下1道<b>伤疤</b>。"),
            T("<b>---Resultados</b>\n\n<b>Gana:</b> se levanta sin heridas.\n<b>Pierde por 1-3: Herida Leve.</b> " + Efectos(GravedadHeridaCampania.Leve) + "; se cura en 1 a 2 días.\n<b>Pierde por 4-7: Herida Grave.</b> " + Efectos(GravedadHeridaCampania.Grave) + "; se cura en 3 a 5 días.\n<b>Pierde por 8-12: Moribundo.</b> No combate ni hace actividades. Necesita una camilla en 8 a 24 horas o muere.\n<b>Pierde por 13 o más: muere.</b>\n\nSi cae estando herido, queda la peor herida y el tiempo de curación vuelve a empezar.",
              "<b>---Results</b>\n\n<b>Success:</b> gets up unharmed.\n<b>Fails by 1-3: Light Wound.</b> " + Efectos(GravedadHeridaCampania.Leve) + "; heals in 1 to 2 days.\n<b>Fails by 4-7: Severe Wound.</b> " + Efectos(GravedadHeridaCampania.Grave) + "; heals in 3 to 5 days.\n<b>Fails by 8-12: Dying.</b> Cannot fight or do activities. Needs a stretcher within 8 to 24 hours or dies.\n<b>Fails by 13 or more: dies.</b>\n\nIf they fall while wounded, the worse wound remains and its healing time starts over.",
              "<b>---Resultados</b>\n\n<b>Passa:</b> levanta-se sem ferimentos.\n<b>Falha por 1-3: Ferida Leve.</b> " + Efectos(GravedadHeridaCampania.Leve) + "; sara em 1 a 2 dias.\n<b>Falha por 4-7: Ferida Grave.</b> " + Efectos(GravedadHeridaCampania.Grave) + "; sara em 3 a 5 dias.\n<b>Falha por 8-12: Moribundo.</b> Não luta nem faz atividades. Precisa de uma maca em 8 a 24 horas ou morre.\n<b>Falha por 13 ou mais: morre.</b>\n\nSe cair estando ferido, fica a pior ferida e o tempo de cura recomeça.",
              "<b>---结果</b>\n\n<b>成功：</b>毫发无伤地站起来。\n<b>失败1-3点：轻伤。</b>" + Efectos(GravedadHeridaCampania.Leve) + "；1至2天痊愈。\n<b>失败4-7点：重伤。</b>" + Efectos(GravedadHeridaCampania.Grave) + "；3至5天痊愈。\n<b>失败8-12点：濒死。</b>无法战斗或进行活动。必须在8至24小时内躺上担架，否则死亡。\n<b>失败13点或以上：死亡。</b>\n\n若在受伤时再次倒下，保留较重的伤势，并重新计算痊愈时间。"),
            ManualCaravana.Tiendas,
            T("<b>---Camillas</b>\n\nEl <b>Séquito de Curanderos</b> tiene 1 camilla, +1 por tier. Desde su panel, haz click en un herido para acostarlo o levantarlo. Quien está en camilla no combate ni hace actividades.\n\nUn Moribundo en camilla se estabiliza en 48 horas (-6 por tier) y pasa a Herida Grave. Las Heridas Leves y Graves se curan x2 (+5% por tier).",
              "<b>---Stretchers</b>\n\nThe <b>Healers' Retinue</b> has 1 stretcher, +1 per tier. From its panel, click a wounded character to lay them down or take them off. Anyone on a stretcher does not fight or do activities.\n\nA Dying character on a stretcher stabilizes in 48 hours (-6 per tier) and becomes Severely Wounded. Light and Severe Wounds heal x2 (+5% per tier).",
              "<b>---Macas</b>\n\nO <b>Séquito de Curandeiros</b> tem 1 maca, +1 por tier. No seu painel, clique em um ferido para deitá-lo ou retirá-lo. Quem está na maca não luta nem faz atividades.\n\nUm Moribundo na maca se estabiliza em 48 horas (-6 por tier) e passa a Ferida Grave. Feridas Leves e Graves saram x2 (+5% por tier).",
              "<b>---担架</b>\n\n<b>医者随从</b>拥有1副担架，每升一级 +1。在其界面中点击伤员即可安置或撤下。躺在担架上的角色不参与战斗或活动。\n\n躺在担架上的濒死者会在48小时（每级 -6小时）后稳定下来，转为重伤。轻伤与重伤痊愈速度 x2（每级 +5%）。"),
            T("<b>---El tratamiento</b>\n\nA mitad del tratamiento de un Moribundo ocurre un imprevisto: 1d20 + TS Mental contra DC 10 + sus Cicatrices previas.\n\nSi gana, el tiempo restante baja mucho, o incluso se recupera del todo. Si pierde, el tratamiento puede alargarse, requerir 50 de oro en medicinas o terminar con su muerte.",
              "<b>---Treatment</b>\n\nHalfway through a Dying character's treatment something unexpected happens: 1d20 + Mental Save against DC 10 + their previous Scars.\n\nOn a success the remaining time drops sharply, or they even fully recover. On a failure the treatment may take longer, require 50 gold in medicine or end in their death.",
              "<b>---O tratamento</b>\n\nNa metade do tratamento de um Moribundo acontece um imprevisto: 1d20 + TS Mental contra DC 10 + suas Cicatrizes anteriores.\n\nSe passar, o tempo restante cai muito, ou ele até se recupera totalmente. Se falhar, o tratamento pode se prolongar, exigir 50 de ouro em remédios ou terminar com sua morte.",
              "<b>---治疗</b>\n\n濒死者的治疗进行到一半时会出现变数：1d20 + 心智豁免，对抗 DC 10 + 他此前的伤疤数。\n\n成功则剩余时间大幅缩短，甚至完全康复；失败则治疗可能延长、需要花费50金币购买药物，或以死亡告终。"),
            T("<b>---Cicatrices</b>\n\nCada Cicatriz suma +3 a la DC de Gravedad al caer y hace un 10% más lenta la curación de Vida y de heridas en campaña. Se ven sobre el retrato del personaje.\n\nLos Curanderos producen, a elección, <b>Pociones de Curación</b> (una cada 48 horas, -6 por tier; 20% de que sea media, +5% por tier) o <b>Ungüentos Cicatrizantes</b> (8 horas más). Un Ungüento se usa desde el inventario con un personaje seleccionado y le quita 1 Cicatriz.",
              "<b>---Scars</b>\n\nEach Scar adds +3 to the Severity DC when falling and makes Health and wound healing on the road 10% slower. They are shown on the character's portrait.\n\nThe Healers produce, as you choose, <b>Healing Potions</b> (one every 48 hours, -6 per tier; 20% chance of a medium one, +5% per tier) or <b>Scar Salves</b> (8 hours longer). A Salve is used from the inventory with a character selected and removes 1 Scar.",
              "<b>---Cicatrizes</b>\n\nCada Cicatriz soma +3 à DC de Gravidade ao cair e deixa a cura de Vida e de feridas na campanha 10% mais lenta. Elas aparecem sobre o retrato do personagem.\n\nOs Curandeiros produzem, à sua escolha, <b>Poções de Cura</b> (uma a cada 48 horas, -6 por tier; 20% de chance de ser média, +5% por tier) ou <b>Unguentos Cicatrizantes</b> (8 horas a mais). Um Unguento é usado pelo inventário com um personagem selecionado e remove 1 Cicatriz.",
              "<b>---伤疤</b>\n\n每道伤疤使倒下时的伤势严重度 DC +3，并使战役中的生命与伤势恢复速度降低10%。伤疤会显示在角色头像上。\n\n医者可按你的选择制作<b>治疗药水</b>（每48小时一瓶，每级 -6小时；20%几率为中级，每级 +5%）或<b>祛疤药膏</b>（多需8小时）。选中角色后在物品栏中使用药膏，可移除1道伤疤。"),
        };
    }

    private static readonly Regex SeccionVieja = new Regex(
        @"(<b>---(?:Heridas|Wounds|Feridas|负伤)</b>\s*)(.*?)(?=\s*<b>---)",
        RegexOptions.Singleline | RegexOptions.Compiled);

    // Resumen que reemplaza al parrafo viejo ("si vuelve a caer herido, muere") del tema Personajes.
    public static string ReemplazarSeccionVieja(string texto)
    {
        if (string.IsNullOrEmpty(texto) || !SeccionVieja.IsMatch(texto))
        {
            return texto;
        }

        string resumen = T(
            "Si un personaje cae en combate, tira Gravedad: puede salir ileso, Herido (Leve o Grave), Moribundo o muerto, y gana una Cicatriz. Ver el tema «Heridas y Muerte».",
            "If a character falls in battle they roll Severity: they may come out unharmed, Wounded (Light or Severe), Dying or dead, and they gain a Scar. See the \"Wounds and Death\" topic.",
            "Se um personagem cair em combate, rola Gravidade: pode sair ileso, Ferido (Leve ou Grave), Moribundo ou morto, e ganha uma Cicatriz. Veja o tema «Ferimentos e Morte».",
            "角色在战斗中倒下时需进行伤势严重度检定：可能毫发无伤、受伤（轻伤或重伤）、濒死或死亡，并留下一道伤疤。详见“伤势与死亡”主题。");
        return SeccionVieja.Replace(texto, m => m.Groups[1].Value + resumen, 1);
    }
}
