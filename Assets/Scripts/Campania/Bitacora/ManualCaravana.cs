using TMPro;
using UnityEngine;
using static BitacoraTextos;

// Contenido de campaña compartido entre las solapas originales y el lector de la bitácora.
internal static class ManualCaravana
{
    internal const int Tema = 10;
    internal static string Titulo => T("Mejoras de caravana","Caravan upgrades","Melhorias da caravana","车队升级");

    internal static int BonusHeridas(int nivel) =>
        Mathf.RoundToInt(SistemaHeridasCampania.BonusCuracionHeridaPorNivelTiendas * 100f * Mathf.Max(0,nivel-1));

    static string Racion => T(
        "Al <b>amanecer</b> la caravana come, esté de viaje o en reposo. Cada civil y miliciano necesita 1 suministro y cada buey, 2. La Despensa reduce el total.",
        "The caravan eats at <b>dawn</b>, on the road or at rest. Each civilian and militia member needs 1 supply and each ox needs 2. The Pantry reduces the total.",
        "A caravana come ao <b>amanhecer</b>, em viagem ou em repouso. Cada civil e miliciano precisa de 1 suprimento e cada boi, de 2. A Despensa reduz o total.",
        "车队每天<b>黎明</b>进食一次，无论是在赶路还是休整。每名平民和民兵消耗 1 份补给，每头牛消耗 2 份。储粮室可减少总消耗。");

    static string Escasez
    {
        get
        {
            int n=MejorasCaravanaBalance.SuministrosFaltantesPorEsperanza;
            int perdida=Mathf.CeilToInt(20f/n);
            return T(
                $"Si falta comida, se usa toda la disponible. Perdés 1 de Esperanza por cada {n} suministros que falten, redondeando hacia arriba. Si faltan 20, perdés {perdida}.",
                $"A shortage uses up all remaining supplies. Lose 1 Hope per {n} missing supplies, rounded up. A shortage of 20 costs {perdida} Hope.",
                $"Se faltar comida, a caravana usa tudo o que resta. Você perde 1 de Esperança a cada {n} suprimentos em falta, arredondando para cima. Se faltarem 20, perde {perdida}.",
                $"补给不足时会用完所有余粮。每缺 {n} 份补给失去 1 点希望，损失向上取整。例如，缺少 20 份会失去 {perdida} 点希望。");
        }
    }

    internal static string Tiendas => T(
        $"Desde el nivel II, cada mejora de Tiendas acelera un {BonusHeridas(2)}% la recuperación de heridas leves y graves. La recuperación de Vida y el tratamiento de moribundos siguen su propio ritmo.",
        $"From level II, each Tent upgrade speeds up recovery from minor and severe wounds by {BonusHeridas(2)}%. HP recovery and treatment of dying characters are unchanged.",
        $"A partir do nível II, cada melhoria de Tendas acelera em {BonusHeridas(2)}% a recuperação de ferimentos leves e graves. A recuperação de Vida e o tratamento de moribundos não mudam.",
        $"从 II 级起，帐篷每升一级，轻伤和重伤的恢复速度提高 {BonusHeridas(2)}%。生命值恢复和濒死治疗速度不变。");

    static string BajasRaciones
    {
        get
        {
            int ahorro = Mathf.RoundToInt(100 * (1 - MejorasCaravanaBalance.MultiplicadorConsumoBajasRaciones));
            int coste = Mathf.RoundToInt(100 * MejorasCaravanaBalance.EsperanzaBajasRacionesPorPoblacion);
            return T(
                $"Activá <b>Bajas raciones</b> debajo de Suministros para consumir un {ahorro}% menos. Cada amanecer perdés Esperanza por el {coste}% de la población, redondeado hacia arriba. Se suma a la pérdida por hambre.",
                $"Toggle <b>Short rations</b> below Supplies to use {ahorro}% less. At each dawn, lose Hope equal to {coste}% of the population, rounded up. This adds to any loss from hunger.",
                $"Ative <b>Rações reduzidas</b> abaixo de Suprimentos para consumir {ahorro}% a menos. A cada amanhecer, perde Esperança equivalente a {coste}% da população, arredondado para cima. Essa perda se soma à da fome.",
                $"在补给下方开启<b>削减口粮</b>可减少 {ahorro}% 的消耗。每天黎明失去相当于人口 {coste}% 的希望值（向上取整）。该损失会与饥饿造成的损失叠加。");
        }
    }

    internal static string[] Parrafos()
    {
        string Obra(int id, string texto) => $"<b>{MenuCaravana.NombreObra(id)}</b>\n{texto}";
        int ahorro = MejorasCaravanaBalance.ReduccionConsumoPorNivelAlmacen;
        int extra = MejorasCaravanaBalance.BonusRecoleccionPorNivelAlmacen;
        int espacios = Equipo.CapacidadPorNivelAlforjas;
        float inicio = MejorasCaravanaBalance.HorasPorMaterialAntorchas(1);
        float fin = MejorasCaravanaBalance.HorasPorMaterialAntorchas(MenuCaravana.MaxTierMejoraCaravana);
        return new[]
        {
            T("En Caravana, elegí la mejora y pulsá <b>Encargar</b>. No gastás materiales al encargar. Podés pedir un nivel de cada mejora.",
              "In Caravan, select an upgrade and press <b>Order</b>. Ordering uses no materials. You can order one level of each upgrade.",
              "Em Caravana, escolha a melhoria e selecione <b>Encomendar</b>. A encomenda não gasta materiais. Você pode pedir um nível de cada melhoria.",
              "在车队中选择升级并点击<b>委托</b>。委托不消耗材料，每项可委托一级。"),
            T("Las mejoras se pagan y se completan al terminar el descanso. Si faltan materiales, el encargo sigue pendiente hasta que lo canceles o se complete.",
              "Upgrades are paid for and completed when rest ends. If materials run short, the order stays queued until cancelled or completed.",
              "As melhorias são pagas e concluídas ao fim do descanso. Se faltarem materiais, a encomenda fica pendente até ser cancelada ou concluída.",
              "休整结束时支付并完成升级。材料不足时，委托将保留，直到取消或完成。"),
            Obra(MenuCaravana.ObraAlmacen, T(
                $"Desde el nivel II, cada nivel reduce el consumo diario un {ahorro}% y aumenta un {extra}% los suministros que reúnen los civiles al descansar.",
                $"Each level from II reduces daily consumption by {ahorro}% and increases supplies gathered by civilians during rest by {extra}%.",
                $"Do nível II em diante, cada nível reduz o consumo diário em {ahorro}% e aumenta em {extra}% os suprimentos coletados pelos civis no descanso.",
                $"从 II 级起，每级减少 {ahorro}% 的每日消耗，平民休整时采集的补给增加 {extra}%。")),
            Obra(MenuCaravana.ObraAlforjas, T(
                $"Cada mejora suma 1 de carga por buey y {espacios} espacios de inventario.",
                $"Each upgrade adds 1 load per ox and {espacios} inventory slots.",
                $"Cada melhoria acrescenta 1 de carga por boi e {espacios} espaços de inventário.",
                $"每级增加每头牛 1 点载重和 {espacios} 个物品栏位。")),
            Obra(MenuCaravana.ObraAntorchas, T(
                $"Encenderlas cuesta 3 materiales. Mejoran la visión nocturna y la probabilidad de hallar objetos tras vencer. Cada material dura de {inicio} h (I) a {fin} h (V).",
                $"Lighting costs 3 materials. Torches improve night vision and the chance of finding items after victory. Each material lasts from {inicio} h (I) to {fin} h (V).",
                $"Acendê-las custa 3 materiais. Melhoram a visão noturna e a chance de encontrar itens após vencer. Cada material dura de {inicio} h (I) a {fin} h (V).",
                $"点燃消耗 3 份材料。提高夜间视野和获胜后找到物品的概率。每份材料持续时间从 {inicio} 小时（I）延长至 {fin} 小时（V）。")),
            Obra(MenuCaravana.ObraTiendas, T("Amplían las plazas de personajes y milicia. ", "Adds character and militia slots. ", "Ampliam as vagas de personagens e milícia. ", "增加角色和民兵名额。") + Tiendas),
            Obra(MenuCaravana.ObraCatalejos, T("Aumentan el alcance de visión en el mapa.", "Extends sight range on the map.", "Aumentam o alcance da visão no mapa.", "扩大地图上的视野范围。")),
            Obra(MenuCaravana.ObraDefensas, T("Refuerzan las fortificaciones y la milicia. Reducen el riesgo de perder un séquito tras una derrota.",
                "Strengthens fortifications and militia. Reduces the risk of losing a retinue after defeat.",
                "Reforçam as fortificações e a milícia. Reduzem o risco de perder um séquito após uma derrota.", "加强防御工事和民兵，降低战败时失去随从的风险。"))
        };
    }

    static string Descanso => T(
        "<b>Descanso</b>\n\nElegí una tarea civil. Descansar lleva 8 h, o 6 h en Alerta y 10 h con Día Libre. Por hora, quien descansa recupera un 4% de Vida máxima y quien realiza otra actividad, un 2%.\n\nSi amanece durante el descanso, se consume la ración diaria. La Feria cuesta un 20% adicional de la ración diaria. Al terminar se resuelven las tareas, la exploración, las obras y posibles eventos.\n\nEl Aliento avanza las horas del descanso, la mitad en un Claro. De noche o con el Aliento cerca hay más riesgo de emboscada.",
        "<b>Rest</b>\n\nChoose a civilian task. Rest lasts 8 h, or 6 h on Alert and 10 h on a Day off. Resting characters recover 4% of max HP per hour. Other activities restore 2%.\n\nA daily ration is consumed if dawn falls during rest. The Fair costs an extra 20% of a ration. Tasks, scouting, upgrades and possible events resolve at the end.\n\nThe Breath advances for the duration of rest, half as far in a Glade. Ambush risk rises at night and near the Breath.",
        "<b>Descanso</b>\n\nEscolha uma tarefa civil. O descanso dura 8 h, ou 6 h em Alerta e 10 h na Folga. Quem descansa recupera 4% da Vida máxima por hora. Outras atividades recuperam 2%.\n\nSe amanhecer durante o descanso, a caravana consome a ração diária. A Feira custa mais 20% de uma ração. Ao fim, resolvem-se as tarefas, a exploração, as obras e possíveis eventos.\n\nO Sopro avança pelas horas de descanso, metade em uma Clareira. O risco de emboscada aumenta à noite ou perto do Sopro.",
        "<b>休整</b>\n\n选择平民任务。通常休整 8 小时，警戒时 6 小时，放假时 10 小时。休息的角色每小时恢复最大生命值的 4%，参加其他活动则恢复 2%。\n\n若休整期间天亮，车队会消耗每日口粮。集市额外消耗一日口粮的 20%。休整结束时结算任务、探索、工程和可能发生的事件。\n\n黑息按休整时长推进，在林间空地减半。夜间或黑息逼近时，遭伏击的风险更高。");

    internal static string Reemplazo(HandbookManager manual, TextMeshProUGUI texto)
    {
        if (manual.esdeBatalla || !texto) return null;
        bool segundo=texto.name=="Textoprincipal (1)";
        if (!segundo && texto.name!="Textoprincipal") return null;
        bool Dentro(GameObject solapa) => solapa && texto.transform.IsChildOf(solapa.transform);
        if (segundo && Dentro(manual.solapaMapa)) return Descanso;
        if (!segundo && Dentro(manual.solapaCiviles))
            return T("Llevá a tantos civiles como puedas al <b>Puerto de Serria</b>. Los supervivientes se quedarán allí y ayudarán a las próximas caravanas.\n\n<b>Suministros</b>",
                "Bring as many civilians as you can to the <b>Port of Serria</b>. Survivors settle there and help future caravans.\n\n<b>Supplies</b>",
                "Leve o máximo de civis ao <b>Porto de Serria</b>. Os sobreviventes ficarão lá e ajudarão as próximas caravanas.\n\n<b>Suprimentos</b>",
                "尽可能将更多平民送至<b>塞里亚港</b>。幸存者会在此定居，帮助后来的车队。\n\n<b>补给</b>")+"\n\n"+Racion+"\n\n"+Escasez;
        if (!Dentro(manual.solapaRecursos)) return null;
        if (segundo)
            return T("<b>Carga</b>\n\nCada buey aporta 25 de capacidad y cada nivel de Alforjas a partir del II suma 1 por buey. Un suministro pesa 1 y un material, 3.\n\nLa velocidad baja un 0,7% por cada 1,5 puntos completos de sobrecarga. Al llegar se pierde 1 de Esperanza por cada 4,5 puntos completos de exceso. El castigo llega al máximo con 45 puntos de exceso: -21% de velocidad y -10 de Esperanza. Podés soltar 10 suministros por 1 de Esperanza o 2 materiales sin penalización. Sacrificar un buey da 10 suministros y cuesta 2 de Esperanza.",
                "<b>Load</b>\n\nEach ox carries 25. Each Saddlebags upgrade from level II adds 1 per ox. Supplies weigh 1 each and materials weigh 3.\n\nTravel speed drops by 0.7% per full 1.5 points of overload. On arrival, lose 1 Hope per full 4.5 points of overload. Penalties cap at 45 points of overload: -21% speed and -10 Hope. Discard 10 supplies for 1 Hope or 2 materials for free. Sacrificing an ox yields 10 supplies and costs 2 Hope.",
                "<b>Carga</b>\n\nCada boi carrega 25. Cada melhoria de Alforjes a partir do nível II soma 1 por boi. Cada suprimento pesa 1 e cada material, 3.\n\nA velocidade cai 0,7% a cada 1,5 ponto completo de excesso. Na chegada, perde-se 1 de Esperança a cada 4,5 pontos completos de excesso. O máximo é atingido com 45 pontos de excesso: -21% de velocidade e -10 de Esperança. Descarte 10 suprimentos por 1 de Esperança ou 2 materiais sem penalidade. Sacrificar um boi rende 10 suprimentos e custa 2 de Esperança.",
                "<b>载重</b>\n\n每头牛提供 25 点载重。从 II 级起，每级鞍袋让每头牛多扛 1 点。每份补给重 1 点，每份材料重 3 点。\n\n每满 1.5 点超重，速度降低 0.7%。抵达时，每满 4.5 点超重失去 1 点希望。超重达到 45 点时惩罚封顶：速度降低 21%，希望减少 10 点。丢弃 10 份补给会失去 1 点希望；丢弃 2 份材料没有惩罚。宰杀一头牛可获得 10 份补给，但会失去 2 点希望。");
        return T("<b>Suministros</b>","<b>Supplies</b>","<b>Suprimentos</b>","<b>补给</b>")+"\n\n"+Racion+"\n\n"+Escasez+"\n\n"+
            (MejorasCaravanaBalance.SelectorRacionesHabilitado ? BajasRaciones+"\n\n" : "")+
            T("La barra superior indica cuántos días completos quedan. Consultá el consumo en la bitácora.\n\n<b>Materiales</b>\n\nPagás las mejoras al terminar el descanso, si tenés materiales suficientes. Usá materiales para obras de caravana, antorchas y mejoras de séquitos. Tanto materiales como suministros se obtienen en nodos de recursos y con tareas civiles.\n\n<b>Oro</b>\n\nSirve para comprar y contratar. Conservás el sobrante en el Puerto de Serria.",
            "The top bar shows how many full days remain. Check the log for consumption.\n\n<b>Materials</b>\n\nPay for upgrades when rest ends, if you have enough materials. Use materials for caravan upgrades, torches and retinues. Resource nodes and civilian tasks provide both supplies and materials.\n\n<b>Gold</b>\n\nSpend it on goods and services. Keep any gold left at the Port of Serria.",
            "A barra superior mostra quantos dias completos restam. Consulte o consumo no diário.\n\n<b>Materiais</b>\n\nVocê paga as melhorias ao fim do descanso, se tiver materiais suficientes. Use materiais para obras, tochas e melhorias de séquitos. Tarefas civis e pontos de recursos fornecem materiais e suprimentos.\n\n<b>Ouro</b>\n\nCompre e contrate pelo caminho. Guarde o restante no Porto de Serria.",
            "顶部显示余粮可供完整天数，消耗记录见日志。\n\n<b>材料</b>\n\n休整结束时支付升级所需的材料，材料不足则保留委托。可用于车队升级、火把和随从升级。资源点和平民任务都可获得补给与材料。\n\n<b>金币</b>\n\n用于购物和雇佣。剩余金币可在塞里亚港使用。");
    }
}
