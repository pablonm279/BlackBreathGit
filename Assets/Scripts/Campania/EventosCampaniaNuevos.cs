using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Eventos de campaña agregados el 2026-12-08 (10 de nodo genéricos, 5 de zona y 10 de descanso).
// Textos en ES/EN/PT/ZH en línea con L(); no pasan por TRADU.
// Ganchos en EventosAdmin.cs: PrepararEventoNuevo (EmpezarEvento), ResolverEventoNuevo (ElegirOpcionA/B)
// y EsEventoNuevoConOpcionesEnOrden (TieneConsecuenciasEnOrdenDeOpciones).
public partial class EventosAdmin
{
    const int DificultadDesertores = 12;
    const int DificultadCazador = 11;
    const int DificultadNieveSuelta = 12;
    const int DificultadLobos = 12;
    const int DificultadInstruccionNocturna = 11;

    const int ProbabilidadFiebreEnLosCarros = 55;
    const int ProbabilidadHuertoAbandonado = 65;
    const int ProbabilidadArbolEnLlamas = 60;
    const int ProbabilidadRafagas = 50;
    const int ProbabilidadEjesGastados = 70;
    const int CostoEjesGastados = 10;
    const int PerdidaEjesReforzados = 25;
    const int PerdidaEjesSinReforzar = 15;

    static string L(string es, string en, string pt, string zh)
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        return SeleccionarTextoLocal(es, en, pt, idioma, zh);
    }

    static (string es, string en, string pt, string zh) PremioInstruccionNocturna(bool incorporaLancero)
    {
        return incorporaLancero
            ? ("Vigilante por 1 viaje; -1 Civil, +1 Lancero.",
                "Watchful for 1 journey; -1 Civilian, +1 Spearman.",
                "Vigilante por 1 viagem; -1 Civil, +1 Lanceiro.",
                "警觉持续1次旅程；-1 平民，+1 长矛兵。")
            : ("Vigilante por 1 viaje. No se puede incorporar un Lancero.",
                "Watchful for 1 journey. No Spearman can join.",
                "Vigilante por 1 viagem. Não é possível recrutar um Lanceiro.",
                "警觉持续1次旅程。无法招募长矛兵。");
    }

    static string LineaEvento(string color, string texto)
    {
        return "<color=" + color + ">" + texto + "</color>\n\n";
    }

    static string LineaUnica(string color, string texto)
    {
        return "<color=" + color + "><b>" + texto + "</b></color>";
    }

    static string NombreEvento(Personaje personaje)
    {
        return "<b><color=#d1006f>" + personaje.sNombre + "</color></b>";
    }

    // Tomar la diferencia tras resolver respeta topes, cantidades aleatorias y estados opuestos.
    int[] recursosAntes, estadosAntes;
    int lancerosAntesDelEvento;

    static int[] Recursos(CampaignManager cm) => new[] {
        cm.GetOroActuales(), cm.GetMaterialesActuales(), cm.GetSuministrosActuales(),
        Mathf.RoundToInt(cm.GetCivilesActual()), cm.GetBueyesActual(), cm.GetEsperanzaActual(),
        cm.GetFatigaActual(), Mathf.RoundToInt(cm.GetValorAlientoNegro())
    };

    static int[] Estados(CampaignManager cm)
    {
        var tipos = (TipoEstadoCaravana[])System.Enum.GetValues(typeof(TipoEstadoCaravana));
        return System.Array.ConvertAll(tipos, tipo => cm.estadosCaravana?.ObtenerStacks(tipo) ?? 0);
    }

    internal void RegistrarSituacion()
    {
        var cm = CampaignManager.Instance;
        recursosAntes = Recursos(cm);
        estadosAntes = Estados(cm);
        lancerosAntesDelEvento = cm.milicia?.ObtenerCantidadPorTipo(TipoMiliciano.Lancero) ?? 0;
    }

    internal string Desenlace(bool primera, bool tercera = false)
    {
        var cm = CampaignManager.Instance;
        var cambios = new List<string>();
        string[] nombres = {
            L("Oro","Gold","Ouro","金币"), L("Materiales","Materials","Materiais","材料"),
            L("Suministros","Supplies","Suprimentos","补给"), L("Civiles","Civilians","Civis","平民"),
            L("Bueyes","Oxen","Bois","役牛"), L("Esperanza","Hope","Esperança","希望"),
            L("Fatiga","Fatigue","Fadiga","疲劳"), L("h de Aliento Negro","h of Black Breath","h de Sopro Negro","小时黑息")
        };
        void Diferencia(int valor, string nombre)
        {
            if (valor != 0) cambios.Add(valor.ToString("+0;-0") + " " + nombre);
        }
        var recursos = Recursos(cm);
        for (int i = 0; i < recursos.Length; i++) Diferencia(recursos[i] - recursosAntes[i], nombres[i]);
        if (eventoActual == IdsEventoCampania.InstruccionNocturna)
            Diferencia((cm.milicia?.ObtenerCantidadPorTipo(TipoMiliciano.Lancero) ?? 0) - lancerosAntesDelEvento,
                MiliciaCaravana.NombreTipo(TipoMiliciano.Lancero));
        var estados = Estados(cm);
        for (int i = 0; i < estados.Length; i++)
            if (estados[i] != estadosAntes[i])
                Diferencia(estados[i] - estadosAntes[i], ManagerListaEstadosCaravana.NombreTraducido((TipoEstadoCaravana)i));

        if (eventoActual == 5)
        {
            int horas = Mathf.CeilToInt(participanteEvento1.ObtenerHorasRestantesEnfermo());
            cambios.Add(participanteEvento1.sNombre + " · " + (horas == 0 ?
                L("Sin fiebre","Fever gone","Sem febre","已退烧") :
                L("Enfermedad","Illness","Doença","患病") + " · " + horas + " h"));
        }
        if (eventoActual == 9)
            cambios.Add((primera ? participanteEvento2 : participanteEvento1).sNombre + " · " +
                L("Moral baja","Low morale","Moral baixa","士气低落") + " · 120 h");
        if (eventoActual == 208 && primera)
            cambios.Add(participanteEvento1.sNombre + " · " + L("Moral alta","High morale","Moral alta","士气高涨") + " · 96 h · +55 XP");

        string relato = tercera && eventoActual == IdsEventoCampania.HerramientasPerdidas
            ? L("La caravana sigue sin las herramientas. En el próximo descanso no se iniciarán obras.",
                "The caravan leaves without the tools. No upgrades will begin during the next rest.",
                "A caravana segue sem as ferramentas. Nenhuma melhoria começa no próximo descanso.",
                "商队没有取回工具就继续上路，下次休整不会启动升级。")
            : (eventoActual, primera) switch
        {
            (3, true) => L("Los cuidadores separaron al buey enfermo.", "The handlers isolated the sick ox.", "Os tratadores isolaram o boi doente.", "饲养员隔离了病牛。"),
            (3, false) => L("Más bueyes cayeron antes de la siguiente parada.", "More oxen fell before the next stop.", "Mais bois caíram antes da próxima parada.", "还没到下一站，更多的牛就倒下了。"),
            (4, true) => L("Los bandidos contaron las monedas y abrieron paso.", "The bandits counted the coins and stood aside.", "Os bandidos contaram as moedas e abriram caminho.", "强盗数过钱，让开了路。"),
            (4, false) => L("Los bandidos cierran el paso. Se acerca el combate.", "The bandits block the road. Battle is imminent.", "Os bandidos fecham a estrada. A batalha se aproxima.", "强盗拦住去路，战斗在即。"),
            (5, true) => L("Los curanderos se quedaron junto al lecho.", "The healers stayed by the bedside.", "Os curandeiros ficaram à cabeceira.", "医师留在床边照料。"),
            (5, false) => L("La fiebre siguió su curso sin tratamiento.", "The fever ran its course untreated.", "A febre seguiu seu curso sem tratamento.", "没人医治，只能等高烧自行消退。"),
            (6, false) => L("El ladrón se perdió entre los carros con el oro.", "The thief slipped away with the gold.", "O ladrão sumiu com o ouro.", "小偷带着金币溜走了。"),
            (7, _) => L("Repartieron la carga que pudieron salvar entre los demás carros.", "They divided the salvaged cargo among the other wagons.", "Dividiram a carga salva entre as outras carroças.", "他们把能抢救的货物分装到其他车上。"),
            (8, _) => L("Nadie bebió. Las protestas duraron todo el camino.", "No one drank. The grumbling lasted all the way.", "Ninguém bebeu. As queixas duraram todo o caminho.", "谁也没喝水。抱怨声一路未停。"),
            (9, _) => L("La riña terminó, pero quedó el resentimiento.", "The quarrel ended, but resentment lingered.", "A briga acabou, mas ficou o rancor.", "争吵平息了，怨气却没散。"),
            (10, false) => L("El golpe acalló al noble y dividió a la gente.", "The blow silenced the noble and divided the crowd.", "O golpe calou o nobre e dividiu a multidão.", "贵族挨了一拳后闭了嘴，人群却分裂了。"),
            (11, false) => L("El rodeo dejó a todos sin aliento.", "The detour left everyone breathless.", "O desvio deixou todos sem fôlego.", "绕路让每个人都气喘吁吁。"),
            (12, false) => L("Tras la puerta sellada aún se oían golpes.", "Knocking still came from behind the sealed door.", "Ainda se ouviam batidas atrás da porta lacrada.", "封死的门后仍传来敲击声。"),
            (13, false) => L("Callaron las voces. Las dudas quedaron.", "The voices fell silent. Doubts remained.", "As vozes se calaram. As dúvidas ficaram.", "人声静了，疑虑仍在。"),
            (14, false) => L("Encontraron un cruce más arriba.", "They found a crossing upstream.", "Encontraram uma passagem rio acima.", "他们在上游找到了渡口。"),
            (15, false) => L("Hubo que descargar el carro a mano.", "They had to unload the wagon by hand.", "Foi preciso descarregar a carroça à mão.", "众人只好徒手卸货。"),
            (16, true) => L("Los carros se juntaron. Todos miraban hacia los árboles.", "The wagons drew close. All eyes were on the trees.", "As carroças se juntaram. Todos olhavam para as árvores.", "车队靠拢，所有人都盯着树林。"),
            (16, false) => L("Revisaron la maleza hasta despejar el camino.", "They searched the brush until the road was clear.", "Vasculharam o mato até liberar a estrada.", "众人搜过灌木丛才继续赶路。"),
            (17, true) => L("El barro siguió pesando en las ruedas.", "Mud still weighed down the wheels.", "A lama continuou pesando nas rodas.", "泥泞拖慢了车轮。"),
            (17, false) => L("Empujaron juntos hasta sacar el último carro.", "They pushed until the last wagon was free.", "Empurraram até soltar a última carroça.", "大家合力推出了最后一辆车。"),
            (18, true) => L("La promesa rota quedó en la memoria de todos.", "No one forgot the broken promise.", "Ninguém esqueceu a promessa quebrada.", "谁也忘不了落空的承诺。"),
            (18, false) => L("Los carros se detuvieron junto al fogón frío.", "The wagons stopped by the cold hearth.", "As carroças pararam junto à fogueira apagada.", "车队在熄灭的篝火旁停下。"),
            (19, true) => L("La guardia volvió a distraerse.", "The watch grew lax again.", "A guarda voltou a se distrair.", "守卫又松懈下来。"),
            (19, false) => L("Revisaron cada puesto antes de seguir.", "They checked every post before moving on.", "Conferiram cada posto antes de seguir.", "检查完每个哨位后才继续前进。"),
            (20, true) => L("Al fin descansan bajo tierra.", "At last they rest beneath the earth.", "Enfim descansam sob a terra.", "死者终于入土为安。"),
            (20, false) => L("Los cuerpos quedaron atrás, a la vista de todos.", "They left the bodies hanging in plain sight.", "Os corpos ficaram para trás, à vista de todos.", "众人走远了，尸体仍悬在那里。"),
            (21, _) => L("Repartieron provisiones entre los enfermos.", "Supplies went to the sick.", "Dividiram provisões entre os doentes.", "物资分给了病人。"),
            (23, false) => L("Los desertores se llevaron un buey.", "The deserters took an ox with them.", "Os desertores levaram um boi.", "逃兵牵走了一头牛。"),
            (80, true) => L("Las raciones cambiaron de manos.", "The rations changed hands.", "As rações mudaram de mãos.", "口粮分给了来人。"),
            (80, false) => L("Los dejaron atrás con las manos vacías.", "They left them empty-handed.", "Deixaram o grupo de mãos vazias.", "来人只能空手而归。"),
            (81, true) => L("Esperaron a que se asentara la ceniza.", "They waited for the ash to settle.", "Esperaram a cinza baixar.", "众人等到灰烬落定。"),
            (81, false) => L("Siguieron con la garganta llena de ceniza.", "They pressed on, choking on ash.", "Seguiram engasgando com a cinza.", "众人呛着灰继续前行。"),
            (82, false) => L("Las bestias pasaron y hubo que reunir a los bueyes.", "Once the beasts passed, they rounded up the oxen.", "Depois que as feras passaram, reuniram os bois.", "兽群过后，众人重新聚拢牛群。"),
            (83, true) => L("El fuego se apagó antes de alcanzar los demás carros.", "The fire died before reaching the other wagons.", "O fogo se apagou antes de atingir as outras carroças.", "火在蔓延到其他车辆前被扑灭。"),
            (83, false) => L("La carga quedó a merced de las llamas.", "They left the cargo to the flames.", "Deixaram a carga nas chamas.", "货物被留在火中。"),
            (84, true) => L("Apretaron el paso hasta dejar atrás los tambores.", "They hurried beyond the sound of the drums.", "Apressaram o passo até deixar os tambores para trás.", "他们加快脚步，直到听不见鼓声。"),
            (84, false) => L("Solo partieron cuando cesaron los tambores.", "They waited for the drums to fall silent.", "Só partiram quando os tambores cessaram.", "鼓声停了才动身。"),
            (85, false) => L("El camino largo evitó el hielo.", "The long way took them clear of the ice.", "O caminho mais longo evitou o gelo.", "车队绕远避开了冰面。"),
            (87, true) => L("La escolta toma posición para el combate.", "The escort takes position for battle.", "A escolta toma posição para a batalha.", "护卫列阵迎战。"),
            (87, false) => L("Los civiles esperaron escondidos hasta quedar a salvo.", "The civilians hid until it was safe.", "Os civis ficaram escondidos até o perigo passar.", "平民躲到了危险过去。"),
            (91, false) => L("Bordearon la brecha a pie, tirando de los carros.", "They hauled the wagons around the gap on foot.", "Contornaram a brecha a pé, puxando as carroças.", "众人徒步拉车绕过断口。"),
            (92, true) => L("Algo responde desde el pozo. La escolta se prepara para luchar.", "Something answers from the well. The escort braces for battle.", "Algo responde do poço. A escolta se prepara para lutar.", "井里传来回应，护卫准备迎战。"),
            (92, false) => L("Los ecos se apagaron a sus espaldas.", "The echoes faded behind them.", "Os ecos sumiram atrás deles.", "回声在身后渐渐消失。"),
            (94, true) => L("Avanzaron hombro con hombro bajo los tejados.", "They marched shoulder to shoulder beneath the rooftops.", "Avançaram ombro a ombro sob os telhados.", "众人肩并肩走过屋檐下。"),
            (94, false) => L("Al reagruparse faltaban tres personas.", "Three were missing when they regrouped.", "Ao se reunirem, faltavam três pessoas.", "重新集合时少了三个人。"),
            (96, true) => L("El humo les robó el aliento.", "The smoke left them breathless.", "A fumaça tirou o fôlego de todos.", "浓烟让大家喘不过气。"),
            (96, false) => L("El viento al fin se llevó el humo.", "At last the wind cleared the smoke.", "Enfim o vento levou a fumaça.", "风终于吹散了烟雾。"),
            (97, false) => L("El mal presagio corrió de carro en carro.", "Word of the omen spread from wagon to wagon.", "O mau presságio passou de carroça em carroça.", "不祥的预兆传遍了车队。"),
            (98, true) => L("La prisa desordenó la columna.", "In their haste the column lost formation.", "Na pressa, a coluna perdeu a formação.", "匆忙中队形散了。"),
            (98, false) => L("Mantuvieron la formación hasta que cesó el eco.", "They held formation until the echo faded.", "Mantiveram a formação até o eco cessar.", "回声消散前，众人始终保持队形。"),
            (99, false) => L("Esperaron a que cedieran las llamas.", "They waited for the flames to die down.", "Esperaram as chamas baixarem.", "他们等到火势减弱。"),
            (100, false) => L("Esperaron a que se asentara la nieve.", "They waited for the snow to settle.", "Esperaram a neve assentar.", "众人等到积雪稳定。"),
            (102, true) => L("Dos turnos de guardia dejaron poco tiempo para dormir.", "A double watch left little time for sleep.", "A guarda dobrada deixou pouco tempo para dormir.", "双班值守让大家没睡多久。"),
            (102, false) => L("La guardia recuperó el sueño perdido.", "The guards caught up on sleep.", "Os guardas recuperaram o sono perdido.", "守卫补足了睡眠。"),
            (103, true) => L("Las raciones se secaron junto al fuego.", "The rations dried by the fire.", "As rações secaram junto ao fogo.", "口粮在火边烘干了。"),
            (103, false) => L("Tiraron las raciones empapadas.", "They threw out the soaked rations.", "Jogaram fora as rações encharcadas.", "浸湿的口粮被扔掉了。"),
            (105, true) => L("La búsqueda terminó al fondo de un carro.", "The search ended in the back of a wagon.", "A busca terminou no fundo de uma carroça.", "他们在车厢深处找到了工具。"),
            (105, false) => L("Fabricaron herramientas de repuesto.", "They made replacement tools.", "Fizeram ferramentas novas.", "大家做了新工具。"),
            (112, true) => L("La ronda siguió las huellas hasta perderlas.", "The patrol followed the tracks until they faded.", "A ronda seguiu as pegadas até perdê-las.", "巡逻队一路追到足迹消失。"),
            (112, false) => L("Nadie salió a mirar. Pocos durmieron tranquilos.", "No one went to look. Few slept soundly.", "Ninguém foi olhar. Poucos dormiram em paz.", "没人出去查看，几乎无人安眠。"),
            (116, false) => L("Levantaron las tiendas en otro sitio.", "They pitched the tents elsewhere.", "Montaram as barracas em outro lugar.", "他们另找地方扎营。"),
            (117, true) => L("La puerta se abre. Hay que luchar.", "The door opens. A fight awaits.", "A porta se abre. É preciso lutar.", "门开了，战斗即将开始。"),
            (117, false) => L("Pasaron la noche reforzando la puerta.", "They spent the night bracing the door.", "Passaram a noite reforçando a porta.", "众人整夜加固大门。"),
            (121, true) => L("Las quejas se extendieron a los demás fogones.", "Complaints spread to the other fires.", "As queixas chegaram às outras fogueiras.", "抱怨声传到其余篝火旁。"),
            (121, false) => L("Se hizo un silencio amargo.", "A bitter silence fell.", "Caiu um silêncio amargo.", "众人愤懑地沉默下来。"),
            (123, false) => L("Las hogueras mantuvieron lejos a los lobos.", "The fires kept the wolves away.", "As fogueiras afastaram os lobos.", "篝火让狼群不敢靠近。"),
            (125, true) => L("El llanto se calmó en compañía.", "With someone beside her, her sobs subsided.", "Com companhia, o choro se acalmou.", "有人陪伴，她渐渐止住哭泣。"),
            (125, false) => L("El llanto se ahogó bajo una manta.", "A blanket muffled the sobs.", "Um cobertor abafou o choro.", "毯子下传来压抑的哭声。"),
            (126, _) => L("Volvieron a tensar las lonas en plena noche.", "They tightened the canvas in the dead of night.", "Esticaram as lonas de novo em plena noite.", "众人在深夜重新拉紧帐篷。"),
            (203, true) => L("Repartieron el botín sin mirarse a los ojos.", "They divided the spoils without meeting each other’s eyes.", "Dividiram o saque sem se olhar nos olhos.", "众人分了战利品，谁都不敢对视。"),
            (203, false) => L("Guardaron silencio en memoria de los caídos.", "They stood in silence for the fallen.", "Fizeram silêncio pelos mortos.", "众人为逝者默哀。"),
            (204, true) => L("Cargaron hasta la última tabla.", "They loaded every last plank.", "Carregaram até a última tábua.", "最后一块木板也装上了车。"),
            (204, false) => L("Solo cargaron las tablas que tenían a mano.", "They took only the planks within reach.", "Levaram só as tábuas que estavam à mão.", "他们只拿了手边的木板。"),
            (205, false) => L("Los animales más mansos aceptaron el yugo.", "The gentler animals took the yoke.", "Os animais mais mansos aceitaram a canga.", "温顺的牛套上了轭。"),
            (206, true) => L("Los civiles se refugian entre los carros. La escolta enfrenta a los bandidos.", "The civilians shelter among the wagons. The escort faces the bandits.", "Os civis se abrigam entre as carroças. A escolta enfrenta os bandidos.", "平民躲进车队，护卫迎战强盗。"),
            (206, false) => L("Solo algunos lograron seguir a los carros.", "Only a few managed to keep up with the wagons.", "Só alguns conseguiram acompanhar as carroças.", "只有少数人跟上了车队。"),
            (208, true) => L("El gesto de devolver la bolsa afianzó la confianza.", "Returning the purse strengthened their trust.", "Devolver a bolsa reforçou a confiança.", "退还钱袋让彼此更加信任。"),
            (208, false) => L("Las monedas pasaron a las arcas comunes.", "The coins went into the common purse.", "As moedas foram para o cofre comum.", "钱币归入了公款。"),
            (209, true) => L("El anciano señaló por dónde acortar camino.", "The elder pointed out a shortcut.", "O ancião indicou um atalho.", "老人指出了一条近路。"),
            (209, false) => L("El anciano dibujó los alrededores en la tierra.", "The elder sketched the area in the dirt.", "O ancião desenhou a região na terra.", "老人在地上画出了周围的地形。"),
            (211, false) => L("Dejaron atrás las marcas y retomaron el paso.", "They left the markings behind and found their stride.", "Deixaram as marcas para trás e retomaram o passo.", "众人离开标记，继续赶路。"),
            (212, false) => L("Con algo de paciencia, la columna volvió a ordenarse.", "Given time, the column fell back into line.", "Com paciência, a coluna voltou à ordem.", "稍等片刻，队伍恢复了秩序。"),
            (213, false) => L("El último carro pasó de largo. Nadie volvió por él.", "The last wagon passed. No one went back for him.", "A última carroça passou. Ninguém voltou por ele.", "最后一辆车驶过，没人回去救他。"),
            (214, false) => L("La cartera cayó al vacío con todos los mapas.", "The satchel plunged out of sight, maps and all.", "A bolsa despencou com todos os mapas.", "皮包连同地图一起坠入深渊。"),
            (215, false) => L("Siguieron el camino conocido.", "They stayed on the familiar road.", "Seguiram pelo caminho conhecido.", "他们沿熟悉的道路前进。"),
            (216, false) => L("Bajo la lluvia, unos ayudaron a otros a seguir.", "In the rain they helped each other onward.", "Na chuva, ajudaram uns aos outros a seguir.", "众人冒雨互相搀扶前行。"),
            (217, true) => L("Los carros ganaron velocidad sobre el firme.", "The wagons picked up speed on firm ground.", "As carroças ganharam velocidade em solo firme.", "车队在坚实的路面上加快了速度。"),
            (217, false) => L("La revisión dejó tranquilos a los carreteros.", "The inspection reassured the drivers.", "A revisão tranquilizou os carroceiros.", "检查过后，车夫们放心了。"),
            (218, true) => L("La escolta juró resistir ante toda la caravana.", "The escort swore to stand firm before the caravan.", "A escolta jurou resistir diante da caravana.", "护卫当众发誓坚守阵地。"),
            (218, false) => L("Bastó con ver a la escolta tomar su puesto.", "Seeing the escort take their posts was enough.", "Bastou ver a escolta tomar posição.", "看见护卫各就各位，众人便安心了。"),
            (219, false) => L("Dejaron atrás las huellas sin romper la marcha.", "They passed the tracks without breaking stride.", "Passaram pelas pegadas sem perder o passo.", "车队没有停下，把足迹抛在身后。"),
            (221, true) => L("El herrero entregó su trabajo y cobró en provisiones.", "The smith delivered the work and took supplies as payment.", "O ferreiro entregou o trabalho e recebeu provisões.", "铁匠交了活，收下补给作为报酬。"),
            (221, false) => L("El herrero recogió sus cosas y siguió viaje.", "The smith packed up and moved on.", "O ferreiro juntou suas coisas e seguiu viagem.", "铁匠收拾东西继续赶路。"),
            (222, false) => L("Llenaron unas cestas con fruta madura.", "They filled a few baskets with ripe fruit.", "Encheram alguns cestos de fruta madura.", "他们摘了几篮熟果。"),
            (223, false) => L("El cazador entregó la carne acordada.", "The hunter handed over the meat as agreed.", "O caçador entregou a carne combinada.", "猎人如约交出了肉。"),
            (282, true) => L("Rescataron la madera que el fuego había perdonado.", "They salvaged the timber the fire had spared.", "Recuperaram a madeira que o fogo poupou.", "众人回收了没被烧毁的木料。"),
            (282, false) => L("Dejaron atrás los troncos humeantes.", "They left the smoking logs behind.", "Deixaram os troncos fumegantes para trás.", "众人离开了冒烟的木头。"),
            (284, true) => L("El rastro reveló un paso más corto.", "The tracks revealed a shorter path.", "O rastro revelou um atalho.", "足迹引向一条近路。"),
            (284, false) => L("Los carros siguieron por terreno conocido.", "The wagons stayed on familiar ground.", "As carroças seguiram por terreno conhecido.", "车队继续走熟悉的道路。"),
            (292, true) => L("Las marcas sirvieron de guía para explorar la zona.", "The markings guided the scouts through the area.", "As marcas guiaram a exploração da região.", "标记指引斥候探索周围。"),
            (292, false) => L("Reforzaron el paso para los que venían detrás.", "They secured the path for those behind.", "Reforçaram a passagem para quem vinha atrás.", "众人加固了身后的道路。"),
            (295, true) => L("Las ruedas encontraron apoyo sobre la resina.", "The wheels found purchase on the resin.", "As rodas se firmaram na resina.", "车轮在树脂上稳住了。"),
            (295, false) => L("Cruzaron despacio y sin sobresaltos.", "They crossed slowly and safely.", "Passaram devagar e sem sustos.", "车队缓慢平安地通过。"),
            (296, false) => L("La guardia se quedó al pie del risco.", "The watch stayed at the foot of the ridge.", "A guarda ficou ao pé do penhasco.", "守卫留在崖下。"),
            (297, true) => L("Siguieron las señales de la resistencia.", "They followed the resistance markings.", "Seguiram os sinais da resistência.", "他们跟随抵抗者的标记前行。"),
            (297, false) => L("Junto a la señal dejaron su propia respuesta.", "They left their reply beside the sign.", "Deixaram sua resposta junto ao sinal.", "他们在标记旁留下了回应。"),
            (299, true) => L("Del cobertizo se llevaron hasta el último leño.", "They took every last log from the shelter.", "Levaram até a última lenha do abrigo.", "他们拿走了棚屋里所有的柴火。"),
            (299, false) => L("Dejaron la leña para cuando volvieran los pastores.", "They left the wood for the shepherds’ return.", "Deixaram a lenha para a volta dos pastores.", "他们把柴火留给了归来的牧人。"),
            (303, true) => L("Las manos voluntarias pusieron en orden la carga.", "Volunteers sorted the cargo.", "Os voluntários organizaram a carga.", "志愿者整理好了货物。"),
            (303, false) => L("Los voluntarios volvieron a sus mantas.", "The volunteers returned to their blankets.", "Os voluntários voltaram para as cobertas.", "志愿者回去休息了。"),
            (305, true) => L("Guardaron las provisiones para el camino.", "They stowed the supplies for the road.", "Guardaram as provisões para a viagem.", "物资留作路上使用。"),
            (305, false) => L("Esa noche hubo un poco más en cada plato.", "That night every plate held a little more.", "Naquela noite cada prato recebeu um pouco mais.", "那晚每个人碗里都多了一点食物。"),
            (312, true) => L("La escolta abre un lugar para un nuevo integrante.", "The escort makes room for a new recruit.", "A escolta abre espaço para um novo integrante.", "护卫队为新成员腾出了位置。"),
            (312, false) => L("La figura recogió su equipo y se alejó.", "The stranger gathered their gear and left.", "A figura recolheu o equipamento e partiu.", "来人收起行装离去了。"),
            (316, true) => L("Las huellas del rebaño marcaron un atajo.", "The herd’s tracks marked a shortcut.", "As pegadas do rebanho indicaram um atalho.", "兽群的足迹指向一条近路。"),
            (316, false) => L("Estudiaron las huellas para reconocer el terreno.", "They studied the tracks to survey the area.", "Estudaram as pegadas para conhecer o terreno.", "众人研究足迹，了解周围地形。"),
            (324, false) => L("El repaso quedó para otro día.", "The drill could wait another day.", "A revisão ficou para outro dia.", "操练改日再说。"),
            (327, false) => L("Los aprendices se fueron a dormir.", "The trainees went to sleep.", "Os aprendizes foram dormir.", "学徒们睡下了。"),
            (328, true) => L("El trato se cerró junto a los carros.", "They sealed the deal by the wagons.", "Fecharam o negócio junto às carroças.", "双方在车旁完成了交易。"),
            (328, false) => L("Cada cual se llevó lo suyo.", "Each side kept its goods.", "Cada um ficou com o que era seu.", "双方各自带走了自己的货物。"),
            (330, false) => L("Un eje cedió en el primer bache y varios sacos acabaron abiertos en el camino.", "An axle gave way at the first rut and several sacks split open on the road.", "Um eixo cedeu no primeiro buraco e vários sacos se abriram na estrada.", "车轮刚碾过第一道车辙，车轴就断了，几袋补给掉在路上摔破了。"),
            _ => L("La caravana retoma la marcha.", "The caravan moves on.", "A caravana segue viagem.", "车队继续前行。")
        };
        return cambios.Count == 0 ? relato : relato + "\n\n" + string.Join("   ·   ", cambios);
    }

    // Elige un Héroe para el evento y muestra su retrato. Devuelve null si no hay ninguno.
    Personaje PrepararParticipanteNuevo(Personaje elegido)
    {
        participanteEvento1 = PuedeDelegar ? elegido ?? SortearSano() : CampaignManager.Instance.ObtenerPersonajeAleatorio();
        retratoParticipante1.SetActive(participanteEvento1 != null);
        if (participanteEvento1 != null)
        {
            retratoParticipante1.GetComponent<Image>().sprite = participanteEvento1.spRetrato;
        }

        return participanteEvento1;
    }

    // Frase que empieza con el nombre del Héroe, o con "Uno de los Héroes" si no hay ninguno.
    string FraseConHeroe(string es, string en, string pt, string zh)
    {
        if (participanteEvento1 != null)
        {
            return NombreEvento(participanteEvento1) + " " + L(es, en, pt, zh) + "\n\n";
        }

        return L("Uno de los Héroes ", "One of the Heroes ", "Um dos Heróis ", "一位英雄") + L(es, en, pt, zh) + "\n\n";
    }

    static bool EsEventoNuevoConOpcionesEnOrden(int id)
    {
        return id is 20 or 21 or 23 or 80 or 99 or 100
            or 123 or 125 or 126
            or 221 or 222 or 223 or 299
            or 327 or 328 or 330;
    }

    // Disponibilidad extra de los eventos nuevos (recursos mínimos para las opciones con costo).
    public static bool CumpleDisponibilidadEventoNuevo(int idEvento, CampaignManager manager)
    {
        switch (idEvento)
        {
            case IdsEventoCampania.FiebreEnLosCarros:
                return manager.GetSuministrosActuales() >= 15;
            case IdsEventoCampania.HerreroDePaso:
                return manager.GetSuministrosActuales() >= 15;
            case IdsEventoCampania.ElCazador:
                return manager.GetOroActuales() >= 20;
            case IdsEventoCampania.ManosVacias:
                return manager.GetSuministrosActuales() >= 25;
            case IdsEventoCampania.Trueque:
                return manager.GetMaterialesActuales() >= 10;
            case IdsEventoCampania.EjesGastados:
                return manager.GetMaterialesActuales() >= CostoEjesGastados;
            default:
                return true;
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Presentación
    // ---------------------------------------------------------------------------------------------
    void PrepararEventoNuevo(int ID, Personaje elegido)
    {
        switch (ID)
        {
            // ===== Nodo malos genéricos =====
            case IdsEventoCampania.ArbolDeLosAhorcados:
                imRetrato.sprite = Evento002;
                txtTitulo.text = L("Árbol de los Ahorcados", "The Hanging Tree", "Árvore dos Enforcados", "绞刑树");
                txtDescripcion.text = L(
                    "Tres cuerpos cuelgan de un roble junto al camino. Una Civil reconoce a su hermano y pide que lo bajen para darle sepultura.",
                    "Three bodies hang from an oak by the road. A Civilian recognises her brother and asks the others to cut him down for burial.",
                    "Três corpos pendem de um carvalho à beira da estrada. Uma Civil reconhece o irmão e pede que o tirem de lá para enterrá-lo.",
                    "路边的橡树上吊着三具尸体。一名平民认出了自己的哥哥，恳求大家把他放下来安葬。") + "\n\n";
                txtDescripcion.text += L("Llevan días ahí. Los cuervos se apartan cuando se acercan los carros. Nadie sabe quién los colgó.\n\n", "They've been hanging there for days. Crows scatter as the wagons draw near. No one knows who hanged them.\n\n", "Estão ali há dias. Os corvos se dispersam quando as carroças se aproximam. Ninguém sabe quem os enforcou.\n\n", "尸体已经挂了好几天。车队靠近，乌鸦四散飞走。没人知道是谁把他们吊在了树上。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("Retraso de 5 horas, +4 Esperanza.", "5-hour delay, +4 Hope.", "Atraso de 5 horas, +4 de Esperança.", "延误5小时，+4 希望。"));
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-6 Esperanza.", "-6 Hope.", "-6 de Esperança.", "-6 希望。"));
                textBotonA.text = L("Enterrarlos", "Bury them", "Enterrá-los", "安葬他们");
                textBotonB.text = L("Seguir", "Move on", "Seguir em frente", "继续前进");
                break;

            case IdsEventoCampania.FiebreEnLosCarros:
                imRetrato.sprite = Evento005;
                txtTitulo.text = L("Fiebre en los Carros", "Fever in the Wagons", "Febre nas Carroças", "车队里的热病");
                txtDescripcion.text = L(
                    "Varios niños tienen fiebre y la tos ya se oye en los carros vecinos. Con parte de las reservas se pueden preparar caldos y compresas.",
                    "Several children have a fever, and the coughing can already be heard in the nearby wagons. Broths and compresses can be made from part of the stores.",
                    "Várias crianças estão com febre, e a tosse já se ouve nas carroças vizinhas. Com parte das reservas dá para preparar caldos e compressas.",
                    "好几个孩子发起了高烧，邻近的车里也已经传出咳嗽声。可以动用部分储备，熬些汤水、做些敷布。") + "\n\n";
                txtDescripcion.text += L("Las madres pasan la noche en vela junto a los más pequeños, y el olor a sudor y a hierbas hervidas llena los carros. Si la fiebre se extiende, no habrá suficientes manos para cuidar a todos.\n\n", "The mothers sit up all night beside the little ones, and the smell of sweat and boiled herbs fills the wagons. If the fever spreads, there will not be enough hands to care for everyone.\n\n", "As mães passam a noite em claro junto aos pequenos, e o cheiro de suor e de ervas fervidas enche as carroças. Se a febre se espalhar, não haverá mãos suficientes para cuidar de todos.\n\n", "母亲们彻夜守在孩子身边，车厢里弥漫着汗味和草药煎煮的气味。要是热病蔓延开来，就没有足够的人手照顾所有人了。\n\n");
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-15 Suministros.", "-15 Supplies.", "-15 Suprimentos.", "-15 补给。"));
                AgregarDescripcionTiradaPorcentual(ProbabilidadFiebreEnLosCarros,
                    "de que la fiebre pase sola", "that the fever passes on its own", "de a febre passar sozinha",
                    "la fiebre baja sin más.", "the fever breaks on its own.", "a febre baixa sem mais problemas.",
                    "-5 Civiles, -5 Esperanza.", "-5 Civilians, -5 Hope.", "-5 Civis, -5 de Esperança.",
                    ColorBeneficio, ColorPerjuicio, true,
                    null, null, null,
                    "热病自行消退",
                    "热病自行退去。",
                    "-5 平民，-5 希望。",
                    null);
                textBotonA.text = L("Atenderlos", "Treat them", "Tratá-los", "救治他们");
                textBotonB.text = L("Esperar", "Wait", "Esperar", "等待");
                break;

            case IdsEventoCampania.RatasEnLaCarga:
                imRetrato.sprite = Evento007;
                txtTitulo.text = L("Ratas en la Carga", "Rats in the Cargo", "Ratos na Carga", "货物里的老鼠");
                txtDescripcion.text = L(
                    "Las ratas abrieron agujeros en los sacos de grano. En uno de ellos hicieron un nido.",
                    "Rats gnawed through the grain sacks. They even built a nest in one.",
                    "Os ratos roeram os sacos de grãos. Chegaram a fazer um ninho em um deles.",
                    "老鼠咬破了粮袋，还在其中一袋里做了窝。") + "\n\n";
                txtDescripcion.text += L("Entre los granos hay pelos y excrementos. Los Civiles revisan los sacos uno por uno y tiran el grano sucio.\n\n", "There's fur and rat droppings in the grain. The Civilians check each sack and throw out the spoiled grain.\n\n", "Há pelos e fezes de rato entre os grãos. Os Civis examinam cada saco e jogam fora os grãos contaminados.\n\n", "粮食里混着鼠毛和鼠粪。平民们逐袋检查，把弄脏的粮食倒掉。\n\n");
                txtDescripcion.text += LineaUnica(ColorPerjuicio, L("-20 Suministros", "-20 Supplies", "-20 Suprimentos", "-20 补给"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.Desertores:
                imRetrato.sprite = Evento010;
                txtTitulo.text = L("Desertores", "Deserters", "Desertores", "逃兵");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = L(
                    "Tres Civiles intentan escabullirse con uno de los bueyes. Dicen que solos llegarán antes al puerto.",
                    "Three Civilians try to slip away with one of the oxen. They say they will reach the port sooner on their own.",
                    "Três Civis tentam escapulir com um dos bois. Dizem que sozinhos chegarão antes ao porto.",
                    "三名平民想牵走一头役牛偷偷离开。他们说自己走能更快到港口。") + "\n\n";
                txtDescripcion.text += L("Apenas llevan comida y no conocen el camino. Al ver que los siguen, apuran al buey.\n\n", "They barely have any food and don't know the way. When they see they're being followed, they hurry the ox along.\n\n", "Levam pouca comida e não conhecem o caminho. Ao perceberem que estão sendo seguidos, apressam o boi.\n\n", "他们带的干粮很少，也不认路。发现有人追来，便赶着牛加快了脚步。\n\n");
                txtDescripcion.text += FraseConHeroe("los alcanza antes de que se alejen.", "catches up with them before they get far.", "os alcança antes que se afastem.", "在他们走远前追上了他们。");
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadDesertores,
                    "se quedan; +30 Experiencia.", "they stay; +30 Experience.", "eles ficam; +30 de Experiência.",
                    "se van con el buey y algo de Oro: -3 Civiles, -1 Buey, -25 Oro.", "they leave with the ox and some Gold: -3 Civilians, -1 Ox, -25 Gold.", "vão embora com o boi e um pouco de Ouro: -3 Civis, -1 Boi, -25 de Ouro.",
                    "他们留了下来；+30 经验。",
                    "他们带着役牛和一些金币走了：-3 平民，-1 役牛，-25 金币。");
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-3 Civiles, -1 Buey.", "-3 Civilians, -1 Ox.", "-3 Civis, -1 Boi.", "-3 平民，-1 役牛。"));
                textBotonA.text = L("Convencerlos", "Talk them down", "Convencê-los", "劝说他们");
                textBotonB.text = L("Dejarlos ir", "Let them go", "Deixá-los ir", "放他们走");
                break;

            case IdsEventoCampania.NoticiasDeCasa:
                imRetrato.sprite = Evento006;
                txtTitulo.text = L("Noticias de Casa", "News from Home", "Notícias de Casa", "家乡的消息");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = FraseConHeroe(
                    "encuentra una carta con el sello de su pueblo entre las pertenencias de un mensajero asaltado. La lee dos veces en silencio.",
                    "finds a letter bearing the seal of their hometown among the belongings of a courier who was robbed. They read it twice in silence.",
                    "encontra uma carta com o selo de sua terra natal entre os pertences de um mensageiro assaltado. Lê a carta duas vezes em silêncio.",
                    "在一名遭劫信使的遗物中发现了一封盖着家乡印章的信，默默读了两遍。");
                txtDescripcion.text += L("Esa noche apenas prueba la comida. Se sienta lejos del fuego, con la carta contra el pecho. Nadie pregunta qué dice.\n\n", "That night they barely touch their food. They sit away from the fire, the letter pressed to their chest. No one asks what it says.\n\n", "Naquela noite, mal toca na comida. Senta-se longe da fogueira, com a carta junto ao peito. Ninguém pergunta o que está escrito nela.\n\n", "那天夜里，这名英雄没吃几口饭就坐到了远离火堆的地方，把信紧紧贴在胸口。没人问起信里的内容。\n\n");
                txtDescripcion.text += LineaUnica(ColorPerjuicio, L("Baja Moral por 3 días.", "Low Morale for 3 days.", "Moral Baixa por 3 dias.", "低落士气，持续3天。"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            // ===== Nodo buenos genéricos =====
            case IdsEventoCampania.Manantial:
                imRetrato.sprite = Evento207;
                txtTitulo.text = L("Manantial", "The Spring", "A Nascente", "山泉");
                txtDescripcion.text = L(
                    "Entre unas piedras brota agua fría y limpia. La Caravana llena los barriles y por un rato todos beben sin miedo.",
                    "Cold, clean water springs up between some stones. The Caravan fills its barrels, and for a while everyone drinks without fear.",
                    "Entre algumas pedras brota água fria e limpa. A Caravana enche os barris e, por um tempo, todos bebem sem medo.",
                    "几块石头间涌出清凉干净的泉水。车队灌满了水桶，大家总算能放心地喝上一阵。") + "\n\n";
                txtDescripcion.text += L("Llevan días racionando el agua. Hoy los niños pueden darse el lujo de salpicarse mientras los bueyes beben hasta saciarse.\n\n", "After days on water rations, the children can afford to splash each other while the oxen drink their fill.\n\n", "Faz dias que a água é racionada. Hoje, enquanto os bois bebem à vontade, as crianças até brincam de jogar água umas nas outras.\n\n", "连日来，饮水都得按份分。今天牛群喝了个饱，孩子们也终于能泼水玩了。\n\n");
                txtDescripcion.text += LineaUnica(ColorBeneficio, L("-1 Fatiga, +4 Esperanza", "-1 Fatigue, +4 Hope", "-1 de Fadiga, +4 de Esperança", "-1 疲劳，+4 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.HerreroDePaso:
                imRetrato.sprite = Evento209;
                txtTitulo.text = L("Herrero de Paso", "A Passing Smith", "Ferreiro de Passagem", "过路的铁匠");
                txtDescripcion.text = L(
                    "Un herrero que viaja solo pide comida a cambio de trabajo. Trae sus herramientas y sabe aprovechar la chatarra.",
                    "A smith travelling alone asks for food in exchange for work. He carries his own tools and knows how to make use of scrap.",
                    "Um ferreiro que viaja sozinho pede comida em troca de trabalho. Traz as próprias ferramentas e sabe aproveitar sucata.",
                    "一名独自赶路的铁匠想用干活换口饭吃。他自带工具，很会利用废铁。") + "\n\n";
                txtDescripcion.text += L("Tiene viejas quemaduras en las manos. Mientras habla, examina los ejes de los carros. Tuvo que dejar atrás la fragua.\n\n", "Old burns scar his hands. He inspects the wagon axles as he talks. He had to leave his forge behind.\n\n", "Tem marcas de queimaduras antigas nas mãos. Enquanto fala, examina os eixos das carroças. Teve de deixar a forja para trás.\n\n", "他手上布满旧烫伤的疤痕，说话时还在打量车轴。他没能带走自己的锻炉。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("-15 Suministros, +25 Materiales.", "-15 Supplies, +25 Materials.", "-15 Suprimentos, +25 Materiais.", "-15 补给，+25 材料。"));
                txtDescripcion.text += LineaEvento(ColorNeutral, L("Sigue su camino.", "He goes on his way.", "Ele segue o seu caminho.", "他继续赶路。"));
                textBotonA.text = L("Contratarlo", "Hire him", "Contratá-lo", "雇用他");
                textBotonB.text = L("Despedirlo", "Send him off", "Dispensá-lo", "打发他走");
                break;

            case IdsEventoCampania.HuertoAbandonado:
                imRetrato.sprite = Evento204;
                txtTitulo.text = L("Huerto Abandonado", "Abandoned Orchard", "Pomar Abandonado", "荒废的果园");
                txtDescripcion.text = L(
                    "Detrás de una granja vacía hay un huerto que nadie cosechó. Parte de la fruta está madura; el resto empieza a pudrirse en las ramas.",
                    "Behind an empty farm lies an orchard no one harvested. Some of the fruit is ripe; the rest is starting to rot on the branches.",
                    "Atrás de uma fazenda vazia há um pomar que ninguém colheu. Parte das frutas está madura; o resto começa a apodrecer nos galhos.",
                    "一座空农庄后面有片没人采收的果园。有些果子熟了，其余的已经开始在枝头腐烂。") + "\n\n";
                txtDescripcion.text += L("Unas herramientas se oxidan junto al banco de madera. Bajo los árboles, las avispas se amontonan sobre la fruta caída.\n\n", "Tools lie rusting by a wooden bench. Wasps swarm over the fallen fruit beneath the trees.\n\n", "Ferramentas enferrujam ao lado de um banco de madeira. Sob as árvores, as vespas se juntam nas frutas caídas.\n\n", "木凳旁的农具已经生锈了。树下，黄蜂成群地围着落果打转。\n\n");
                AgregarDescripcionTiradaPorcentual(ProbabilidadHuertoAbandonado,
                    "de que la fruta sirva", "that the fruit is good", "de a fruta prestar",
                    "+35-45 Suministros.", "+35-45 Supplies.", "+35-45 Suprimentos.",
                    "mucha estaba podrida: +10 Suministros, +1 Fatiga.", "much of it was rotten: +10 Supplies, +1 Fatigue.", "muita estava podre: +10 Suprimentos, +1 de Fadiga.",
                    ColorBeneficio, ColorRiesgo, true,
                    null, null, null,
                    "果子可用",
                    "+35-45 补给。",
                    "很多已经烂了：+10 补给，+1 疲劳。",
                    null);
                txtDescripcion.text += LineaEvento(ColorBeneficio, L("+15 Suministros.", "+15 Supplies.", "+15 Suprimentos.", "+15 补给。"));
                textBotonA.text = L("Cosechar todo", "Harvest it all", "Colher tudo", "全部采收");
                textBotonB.text = L("Solo lo maduro", "Only the ripe fruit", "Só o que está maduro", "只摘熟的");
                break;

            case IdsEventoCampania.ElCazador:
                imRetrato.sprite = Evento205;
                txtTitulo.text = L("El Cazador", "The Hunter", "O Caçador", "猎人");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = L(
                    "Un cazador de la zona ofrece llevar a alguien de la Caravana a su coto. Dice que hay ciervos, pero que se espantan rápido.",
                    "A local hunter offers to take someone from the Caravan to his hunting grounds. He says there are deer, but they spook easily.",
                    "Um caçador da região se oferece para levar alguém da Caravana ao seu território de caça. Diz que há cervos, mas que se assustam fácil.",
                    "一位当地猎人提出带车队里的人去他的猎场。他说那里有鹿，只是很容易受惊。") + "\n\n";
                txtDescripcion.text += L("Tiene el rostro curtido y un arco gastado al hombro, y no parece interesado en la guerra ni en el Aliento Negro. También ofrece venderles parte de su última presa, si prefieren no perder tiempo.\n\n", "His face is weathered and a worn bow hangs from his shoulder, and he seems interested in neither the war nor the Black Breath. He also offers to sell part of his last kill, if they would rather not lose time.\n\n", "Tem o rosto curtido e um arco gasto no ombro, e não parece interessado na guerra nem no Respiro Negro. Também se oferece para vender parte de sua última caça, se preferirem não perder tempo.\n\n", "他面容饱经风霜，肩上挎着一把磨旧的弓，似乎对战争和黑息都毫不在意。他还提出，如果不想耽误时间，可以把上一次猎到的肉卖一部分给他们。\n\n");
                txtDescripcion.text += FraseConHeroe("se ofrece a ir con él.", "offers to go with him.", "se oferece para ir com ele.", "主动提出跟他去。");
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadCazador,
                    "+30 Suministros y +30 Experiencia.", "+30 Supplies and +30 Experience.", "+30 Suprimentos e +30 de Experiência.",
                    "vuelve con las manos vacías; +1 Fatiga.", "comes back empty-handed; +1 Fatigue.", "volta de mãos vazias; +1 de Fadiga.",
                    "+30 补给，+30 经验。",
                    "空手而归；+1 疲劳。",
                    ColorBeneficio, ColorPerjuicio);
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("-20 Oro, +25 Suministros.", "-20 Gold, +25 Supplies.", "-20 de Ouro, +25 Suprimentos.", "-20 金币，+25 补给。"));
                textBotonA.text = L("Ir de caza", "Go hunting", "Ir caçar", "去打猎");
                textBotonB.text = L("Comprarle carne", "Buy meat", "Comprar carne", "向他买肉");
                break;

            case IdsEventoCampania.CancionDeMarcha:
                imRetrato.sprite = Evento202;
                txtTitulo.text = L("Canción de Marcha", "Marching Song", "Canção de Marcha", "行军歌");
                txtDescripcion.text = L(
                    "Alguien empieza a cantar una vieja canción de marcha. Al segundo verso ya la canta media columna, y nadie quiere ser el primero en callarse.",
                    "Someone starts singing an old marching song. By the second verse half the column has joined in, and no one wants to be the first to stop.",
                    "Alguém começa a cantar uma velha canção de marcha. No segundo verso, metade da coluna já canta junto, e ninguém quer ser o primeiro a parar.",
                    "有人唱起一首古老的行军歌。唱到第二段时，半支队伍都跟着唱了起来，谁也不想第一个停下。") + "\n\n";
                txtDescripcion.text += L("Los carreteros marcan el ritmo en las barandas. Los niños se inventan la letra y, al rato, los grandes ya cantan su versión.\n\n", "The drivers beat time on the wagon rails. The children make up new words, and soon the adults are singing their version.\n\n", "Os carroceiros marcam o ritmo nas laterais das carroças. As crianças inventam uma letra e logo os adultos estão cantando a versão delas.\n\n", "车夫敲着车帮打拍子。孩子们现编了几句歌词，没过多久，大人们也跟着唱了起来。\n\n");
                txtDescripcion.text += LineaUnica(ColorBeneficio, L("Inspiración en el próximo combate: +2 VAL a todos.", "Inspiration in the next battle: +2 VAL to all.", "Inspiração no próximo combate: +2 VAL para todos.", "下一场战斗获得鼓舞：全体 VAL +2。"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            // ===== Nodo zonales =====
            case IdsEventoCampania.ArbolEnLlamas: // Bosque Ardiente
                imRetrato.sprite = Evento001;
                txtTitulo.text = L("Árbol en Llamas", "Burning Tree", "Árvore em Chamas", "燃烧的大树");
                txtDescripcion.text = L(
                    "Un árbol enorme arde junto al camino. Con cada crujido se inclina un poco más. Es difícil saber hacia dónde caerá.",
                    "A huge tree burns by the roadside. With each crack it leans a little farther. It's hard to tell which way it will fall.",
                    "Uma árvore enorme arde à beira da estrada. A cada estalo, ela se inclina um pouco mais. É difícil saber para que lado vai cair.",
                    "路边一棵大树正在燃烧。每响一声，树身就多倾斜一点。谁也说不准它会往哪边倒。") + "\n\n";
                txtDescripcion.text += L("Las ramas encendidas caen como lluvia y el calor obliga a los bueyes a retroceder. Los guías dudan entre pasar ahora, a toda velocidad, o esperar a que el árbol termine de caer.\n\n", "Burning branches fall like rain and the heat forces the oxen back. The guides hesitate between rushing past now at full speed or waiting for the tree to finish falling.\n\n", "Os galhos em chamas caem como chuva e o calor obriga os bois a recuar. Os guias hesitam entre passar agora, a toda velocidade, ou esperar a árvore terminar de cair.\n\n", "燃烧的树枝像雨点般落下，热浪逼得役牛连连后退。向导们犹豫不决：是现在全速冲过去，还是等这棵树彻底倒下。\n\n");
                AgregarDescripcionTiradaPorcentual(ProbabilidadArbolEnLlamas,
                    "de pasar a tiempo", "of getting through in time", "de passar a tempo",
                    "la Caravana pasa sin daños.", "the Caravan gets through unharmed.", "a Caravana passa sem danos.",
                    "-1 Buey, -15 Suministros.", "-1 Ox, -15 Supplies.", "-1 Boi, -15 Suprimentos.",
                    ColorBeneficio, ColorPerjuicio, true,
                    null, null, null,
                    "及时通过",
                    "车队毫发无损地通过。",
                    "-1 役牛，-15 补给。",
                    null);
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("Retraso de 5 horas.", "5-hour delay.", "Atraso de 5 horas.", "延误5小时。"));
                textBotonA.text = L("Pasar rápido", "Rush past", "Passar rápido", "快速通过");
                textBotonB.text = L("Esperar", "Wait", "Esperar", "等待");
                break;

            case IdsEventoCampania.LluviaSobreLasBrasas: // Bosque Ardiente
                imRetrato.sprite = Evento207;
                txtTitulo.text = L("Lluvia sobre las Brasas", "Rain on the Embers", "Chuva sobre as Brasas", "雨落余烬");
                txtDescripcion.text = L(
                    "Un chaparrón apaga las brasas con un siseo. El humo se disipa y por primera vez en días se puede respirar sin toser.",
                    "A sudden downpour puts out the embers with a hiss. The smoke clears. For the first time in days, people can breathe without coughing.",
                    "Uma pancada de chuva apaga as brasas, que chiam ao contato com a água. A fumaça se dissipa e, pela primeira vez em dias, dá para respirar sem tossir.",
                    "一阵急雨浇灭了余烬，响起一片嘶嘶声。浓烟散去，连日来大家头一次能顺畅呼吸，不再咳嗽。") + "\n\n";
                txtDescripcion.text += L("Algunos Civiles levantan la cara para que la lluvia les lave el hollín. Otros destapan los barriles antes de que escampe.\n\n", "Some Civilians turn their faces to the rain to wash off the soot. Others uncover the barrels before the shower passes.\n\n", "Alguns Civis erguem o rosto para a chuva lavar a fuligem. Outros destampam os barris antes que a chuva passe.\n\n", "有的平民仰起脸，让雨水冲掉脸上的烟灰。还有人趁雨没停，赶紧揭开桶盖接水。\n\n");
                txtDescripcion.text += LineaUnica(ColorBeneficio, L("-1 Fatiga, +5 Esperanza", "-1 Fatigue, +5 Hope", "-1 de Fadiga, +5 de Esperança", "-1 疲劳，+5 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.NieveSuelta: // Paso Viento Helado
                imRetrato.sprite = Evento008;
                txtTitulo.text = L("Nieve Suelta", "Loose Snow", "Neve Solta", "松动的积雪");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = L(
                    "Sobre la ladera, una placa de nieve se agrieta con un ruido seco. Si se suelta, va a arrastrar todo lo que esté debajo.",
                    "Up on the slope, a slab of snow cracks with a dry snap. If it breaks loose, it will sweep away everything below.",
                    "Na encosta, uma placa de neve racha com um estalo seco. Se ela se soltar, vai arrastar tudo o que estiver embaixo.",
                    "山坡上一块积雪板发出一声脆响，裂开了。要是滑下来，下面的一切都会被卷走。") + "\n\n";
                txtDescripcion.text += L("Los guías hacen señas para que nadie hable. El crujido vuelve a oírse.\n\n", "The guides signal for silence. The snow cracks again.\n\n", "Os guias fazem sinal para que todos se calem. Ouve-se outro estalo.\n\n", "向导示意大家噤声。积雪又裂响了一声。\n\n");
                txtDescripcion.text += FraseConHeroe("puede adelantarse y hacer pasar los carros de a uno.", "can go ahead and send the wagons through one at a time.", "pode ir na frente e fazer as carroças passarem uma de cada vez.", "可以先行一步，让车辆一辆一辆地通过。");
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadNieveSuelta,
                    "+40 Experiencia.", "+40 Experience.", "+40 de Experiência.",
                    "Herida y -1 Buey.", "Injury and -1 Ox.", "Ferimento e -1 Boi.",
                    "+40 经验。",
                    "负伤，-1 役牛。");
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("Retraso de 5 horas.", "5-hour delay.", "Atraso de 5 horas.", "延误5小时。"));
                textBotonA.text = L("Cruzar", "Cross", "Atravessar", "通过");
                textBotonB.text = L("Esperar", "Wait", "Esperar", "等待");
                break;

            case IdsEventoCampania.CobertizoDePastores: // Paso Viento Helado
                imRetrato.sprite = Evento209;
                txtTitulo.text = L("Cobertizo de Pastores", "Shepherds' Hut", "Abrigo de Pastores", "牧人小屋");
                txtDescripcion.text = L(
                    "Contra la roca hay un cobertizo de pastores con leña seca, pieles viejas y un cuenco con sal. Parece que alguien piensa volver.",
                    "Against the rock stands a shepherds' hut with dry firewood, old hides and a bowl of salt. It looks like someone means to come back.",
                    "Encostado na rocha há um abrigo de pastores com lenha seca, peles velhas e uma tigela de sal. Parece que alguém pretende voltar.",
                    "岩壁边有间牧人小屋，里面有干柴、旧兽皮和一碗盐。看样子，主人还打算回来。") + "\n\n";
                txtDescripcion.text += L("En la puerta hay un carnero tallado y una muesca por cada invierno. Si se llevan las provisiones, al pastor no le quedará nada cuando vuelva.\n\n", "A ram is carved into the door, with a notch for each winter. If the Caravan takes the supplies, the shepherd will come back to bare shelves.\n\n", "Há um carneiro entalhado na porta e um risco para cada inverno. Se levarem as provisões, o pastor não terá nada quando voltar.\n\n", "门上刻着一只公羊，旁边每道刻痕都代表一个冬天。车队若拿走这些物资，牧人回来时就什么也不剩了。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("+20 Materiales, -3 Esperanza.", "+20 Materials, -3 Hope.", "+20 Materiais, -3 de Esperança.", "+20 材料，-3 希望。"));
                txtDescripcion.text += LineaEvento(ColorBeneficio, L("+5 Esperanza.", "+5 Hope.", "+5 de Esperança.", "+5 希望。"));
                textBotonA.text = L("Llevarlo todo", "Take everything", "Levar tudo", "全部带走");
                textBotonB.text = L("Dejarlo", "Leave it", "Deixar", "留下");
                break;

            case IdsEventoCampania.ManosVacias: // Nedukazal
                imRetrato.sprite = Evento206;
                txtTitulo.text = L("Manos Vacías", "Empty Hands", "Mãos Vazias", "空空的双手");
                txtDescripcion.text = L(
                    "Un grupo de refugiados de Nedukazal rodea los carros. No piden ir con ustedes, solo algo para comer.",
                    "A group of Nedukazal refugees gathers around the wagons. They do not ask to come along, only for something to eat.",
                    "Um grupo de refugiados de Nedukazal cerca as carroças. Não pedem para ir junto, só algo para comer.",
                    "一群内杜卡赞的难民围住了车队。他们不求同行，只想要点吃的。") + "\n\n";
                txtDescripcion.text += L("Unos niños descalzos miran los sacos de grano. Los carreteros esperan tu respuesta. A la Caravana también le queda poca comida.\n\n", "Barefoot children stare at the grain sacks. The drivers wait for your answer. The Caravan is running low on food too.\n\n", "Crianças descalças olham para os sacos de grãos. Os carroceiros esperam sua resposta. A comida da Caravana também está acabando.\n\n", "几个光脚的孩子盯着粮袋。车夫们等你答复。车队自己的口粮也不多了。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("-25 Suministros, +5 Esperanza.", "-25 Supplies, +5 Hope.", "-25 Suprimentos, +5 de Esperança.", "-25 补给，+5 希望。"));
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-6 Esperanza.", "-6 Hope.", "-6 de Esperança.", "-6 希望。"));
                textBotonA.text = L("Compartir", "Share", "Dividir", "分给他们");
                textBotonB.text = L("Negarse", "Refuse", "Recusar", "拒绝");
                break;

            // ===== Descanso malos =====
            case IdsEventoCampania.Lobos:
                imRetrato.sprite = Evento008;
                txtTitulo.text = L("Lobos", "Wolves", "Lobos", "狼群");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = L(
                    "De madrugada, los bueyes empiezan a mugir. En la oscuridad brillan varios pares de ojos que rodean el campamento.",
                    "Before dawn, the oxen start lowing. Several pairs of eyes glint in the dark, circling the camp.",
                    "De madrugada, os bois começam a mugir. No escuro brilham vários pares de olhos que cercam o acampamento.",
                    "天快亮时，役牛开始哞哞直叫。黑暗中闪着好几双眼睛，正绕着营地打转。") + "\n\n";
                txtDescripcion.text += L("A la luz del fuego se les distinguen las costillas a los lobos. Los bueyes tiran de las cuerdas y los centinelas esperan tu orden.\n\n", "In the firelight you can count the wolves' ribs. The oxen strain at their ropes as the sentries wait for your order.\n\n", "À luz do fogo dá para contar as costelas dos lobos. Os bois puxam as cordas e as sentinelas aguardam sua ordem.\n\n", "借着火光，连狼的肋骨都看得清。役牛拼命挣扯绳索，哨兵们等你下令。\n\n");
                txtDescripcion.text += FraseConHeroe("se ofrece a espantar a los lobos con una antorcha.", "offers to drive the wolves off with a torch.", "se oferece para espantar os lobos com uma tocha.", "主动提出拿火把赶走狼群。");
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, ObtenerTSReflejosTotal(participanteEvento1), DificultadLobos,
                    "+35 Experiencia.", "+35 Experience.", "+35 de Experiência.",
                    "Herida y -1 Buey.", "Injury and -1 Ox.", "Ferimento e -1 Boi.",
                    "+35 经验。",
                    "负伤，-1 役牛。");
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-10 Materiales.", "-10 Materials.", "-10 Materiais.", "-10 材料。"));
                textBotonA.text = L("Espantarlos", "Drive them off", "Espantá-los", "驱赶它们");
                textBotonB.text = L("Avivar las fogatas", "Stoke the fires", "Atiçar as fogueiras", "把篝火烧旺");
                break;

            case IdsEventoCampania.AguaEstancada:
                imRetrato.sprite = Evento005;
                txtTitulo.text = L("Agua Estancada", "Stale Water", "Água Parada", "死水");
                txtDescripcion.text = L(
                    "El agua de un barril tenía un gusto extraño. A medianoche, muchos de los que bebieron de él se despiertan con dolor de estómago.",
                    "The water in one barrel tasted odd. At midnight, many of those who drank from it wake up with stomach cramps.",
                    "A água de um dos barris estava com um gosto estranho. À meia-noite, muitos dos que beberam dela acordam com dor de barriga.",
                    "一桶水喝起来有股怪味。到了半夜，许多喝过那桶水的人都被腹痛惊醒。") + "\n\n";
                txtDescripcion.text += L("Los curanderos pasan la noche yendo de tienda en tienda con baldes y paños. Al amanecer, pocos tienen fuerzas para marchar.\n\n", "The healers spend the night carrying buckets and cloths from tent to tent. By dawn, few feel fit to march.\n\n", "Os curandeiros passam a noite levando baldes e panos de barraca em barraca. Ao amanhecer, poucos têm forças para seguir viagem.\n\n", "治疗师提着桶、带着布巾，在帐篷间忙了一夜。天亮时，没几个人还有力气赶路。\n\n");
                txtDescripcion.text += LineaUnica(ColorPerjuicio, L("+1 Fatiga, -3 Esperanza", "+1 Fatigue, -3 Hope", "+1 de Fadiga, -3 de Esperança", "+1 疲劳，-3 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.LlantoEnLaNoche:
                imRetrato.sprite = Evento002;
                txtTitulo.text = L("Llanto en la Noche", "Weeping in the Night", "Choro na Noite", "夜半哭声");
                txtDescripcion.text = L(
                    "Una mujer perdió a su hijo en el camino. Ya es tarde y sigue llorando en su tienda.",
                    "A woman lost her son on the road. It's late, and she's still crying in her tent.",
                    "Uma mulher perdeu o filho no caminho. Já é tarde e ela continua chorando na barraca.",
                    "一名妇人在途中失去了儿子。夜深了，她还在帐篷里哭泣。") + "\n\n";
                txtDescripcion.text += L("El llanto llega hasta las tiendas más alejadas. Algunos quieren sentarse con ella. Otros piden silencio para poder dormir.\n\n", "Even the people in the farthest tents can hear her sobbing. Some want to sit with her. Others ask for quiet so they can sleep.\n\n", "Dá para ouvir o choro até nas barracas mais distantes. Alguns querem fazer companhia a ela. Outros pedem silêncio para dormir.\n\n", "连最远的帐篷里都听得见她的哭声。有人想过去陪陪她，也有人想请她安静些，好让大家睡觉。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("+1 Fatiga, +4 Esperanza.", "+1 Fatigue, +4 Hope.", "+1 de Fadiga, +4 de Esperança.", "+1 疲劳，+4 希望。"));
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("-5 Esperanza.", "-5 Hope.", "-5 de Esperança.", "-5 希望。"));
                textBotonA.text = L("Acompañarla", "Sit with her", "Fazer companhia", "陪着她");
                textBotonB.text = L("Pedir silencio", "Ask for quiet", "Pedir silêncio", "请她安静");
                break;

            case IdsEventoCampania.Rafagas:
                imRetrato.sprite = Evento007;
                txtTitulo.text = L("Ráfagas", "Gusts", "Rajadas", "狂风");
                txtDescripcion.text = L(
                    "Un viento fuerte arranca las estacas de varias tiendas. Los que quedaron a la intemperie se apiñan junto a los carros.",
                    "A strong wind rips out the stakes of several tents. Those left out in the open huddle against the wagons.",
                    "Um vento forte arranca as estacas de várias tendas. Quem ficou ao relento se amontoa junto às carroças.",
                    "狂风拔起了好几顶帐篷的桩子。露宿在外的人们挤在车边避风。") + "\n\n";
                txtDescripcion.text += L("Los niños tiritan bajo las lonas sueltas. Volver a levantar las tiendas llevaría horas y todavía falta mucho para el amanecer.\n\n", "Children shiver under loose canvas. Pitching the tents again would take hours, and dawn is still a long way off.\n\n", "As crianças tremem de frio sob as lonas soltas. Armar as barracas de novo levaria horas e ainda falta muito para amanhecer.\n\n", "孩子们缩在松脱的篷布下发抖。重新搭好帐篷得花几个小时，离天亮也还早。\n\n");
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L("+1 Fatiga.", "+1 Fatigue.", "+1 de Fadiga.", "+1 疲劳。"));
                AgregarDescripcionTiradaPorcentual(ProbabilidadRafagas,
                    "de que el viento amaine", "that the wind dies down", "de o vento diminuir",
                    "el viento amaina y nadie se enferma.", "the wind dies down and no one falls ill.", "o vento diminui e ninguém adoece.",
                    "-6 Esperanza.", "-6 Hope.", "-6 de Esperança.",
                    ColorBeneficio, ColorPerjuicio, true,
                    null, null, null,
                    "风势减弱",
                    "风停了，没人生病。",
                    "-6 希望。",
                    null);
                textBotonA.text = L("Rearmarlas", "Pitch them again", "Armá-las de novo", "重新搭好");
                textBotonB.text = L("Aguantar", "Wait it out", "Aguentar", "硬撑过去");
                break;

            case IdsEventoCampania.Apuestas:
                imRetrato.sprite = Evento009;
                txtTitulo.text = L("Apuestas", "Gambling", "Apostas", "赌局");
                txtDescripcion.text = L(
                    "Unos Civiles se jugaron sus raciones a los dados. Uno lo perdió todo, acusó de trampa al ganador y la pelea terminó con un saco de harina por el suelo.",
                    "Some Civilians gambled their rations at dice. One lost everything, accused the winner of cheating, and the fight ended with a sack of flour spilled on the ground.",
                    "Alguns Civis apostaram suas rações nos dados. Um perdeu tudo, acusou o vencedor de trapaça, e a briga terminou com um saco de farinha no chão.",
                    "几个平民拿口粮掷骰子赌。有人输了个精光，指责赢家出千，一番扭打后，一袋面粉撒了一地。") + "\n\n";
                txtDescripcion.text += L("Nadie recoge la harina. Los que presenciaron la partida siguen discutiendo si hubo trampa.\n\n", "No one picks up the flour. The onlookers are still arguing over whether the winner cheated.\n\n", "Ninguém recolhe a farinha. Quem viu a partida ainda discute se o vencedor trapaceou.\n\n", "没人去收拾撒了一地的面粉。旁观的人还在争论赢家有没有作弊。\n\n");
                txtDescripcion.text += LineaUnica(ColorPerjuicio, L("-10 Suministros, -3 Esperanza", "-10 Supplies, -3 Hope", "-10 Suprimentos, -3 de Esperança", "-10 补给，-3 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            // ===== Descanso buenos =====
            case IdsEventoCampania.PanCaliente:
                imRetrato.sprite = Evento202;
                txtTitulo.text = L("Pan Caliente", "Warm Bread", "Pão Quente", "热面包");
                txtDescripcion.text = L(
                    "Alguien arma un horno con piedras y barro, y a medianoche sale la primera tanda de pan. El olor despierta a medio campamento, y nadie se queja.",
                    "Someone builds an oven out of stones and mud, and at midnight the first batch of bread comes out. The smell wakes half the camp, and no one complains.",
                    "Alguém monta um forno de pedras e barro, e à meia-noite sai a primeira fornada de pão. O cheiro acorda meio acampamento, e ninguém reclama.",
                    "有人用石头和泥巴砌了个炉子，半夜烤出了第一炉面包。香味弄醒了半个营地，却没有一个人抱怨。") + "\n\n";
                txtDescripcion.text += L("Los niños se despiertan primero y hacen fila con los ojos todavía cerrados. Hay pan para todos, aunque sea un pedazo pequeño, y el horno sigue encendido hasta el amanecer.\n\n", "The children wake first and line up with their eyes still half closed. There is bread for everyone, even if only a small piece, and the oven keeps burning until dawn.\n\n", "As crianças acordam primeiro e fazem fila com os olhos ainda fechados. Há pão para todos, mesmo que seja um pedaço pequeno, e o forno continua aceso até o amanhecer.\n\n", "孩子们最先醒来，眼睛还没睁开就排起了队。每个人都分到了面包，哪怕只有一小块，炉火一直烧到了天亮。\n\n");
                txtDescripcion.text += LineaUnica(ColorBeneficio, L("+6 Esperanza", "+6 Hope", "+6 de Esperança", "+6 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.InstruccionNocturna:
                imRetrato.sprite = Evento208;
                txtTitulo.text = L("Instrucción Nocturna", "Night Drill", "Instrução Noturna", "夜间操练");
                PrepararParticipanteNuevo(elegido);
                txtDescripcion.text = L(
                    "Algunos Civiles piden aprender a sostener una lanza. Quieren poder ayudar la próxima vez que los ataquen.",
                    "Some Civilians ask to learn how to hold a spear. They want to be able to help the next time they are attacked.",
                    "Alguns Civis pedem para aprender a segurar uma lança. Querem poder ajudar da próxima vez que forem atacados.",
                    "一些平民请求学习如何握矛。他们希望下次遇袭时也能帮上忙。") + "\n\n";
                txtDescripcion.text += L("Son granjeros, artesanos y algún muchacho que apenas puede con el peso del arma. No serán soldados en una noche, pero quieren dejar de sentirse una carga cuando llegue el próximo ataque.\n\n", "They are farmers, craftsmen and a boy or two who can barely bear the weight of a weapon. They will not become soldiers in one night, but they want to stop feeling like a burden when the next attack comes.\n\n", "São fazendeiros, artesãos e algum rapaz que mal aguenta o peso da arma. Não vão virar soldados numa noite, mas querem deixar de se sentir um fardo quando vier o próximo ataque.\n\n", "他们是农夫、工匠，还有一两个连武器都快拿不动的少年。一夜之间他们成不了士兵，但他们希望下一次遇袭时，自己不再只是累赘。\n\n");
                txtDescripcion.text += FraseConHeroe("se ofrece a enseñarles.", "offers to teach them.", "se oferece para ensiná-los.", "主动提出教他们。");
                var premioInstruccion = PremioInstruccionNocturna(
                    CampaignManager.Instance?.milicia?.PuedeIncorporarLanceroPorInstruccion() == true);
                AgregarDescripcionTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, ObtenerTSMentalTotal(participanteEvento1), DificultadInstruccionNocturna,
                    premioInstruccion.es, premioInstruccion.en, premioInstruccion.pt,
                    "nadie aprende mucho; +1 Fatiga.", "no one learns much; +1 Fatigue.", "ninguém aprende muito; +1 de Fadiga.",
                    premioInstruccion.zh,
                    "没人学会多少；+1 疲劳。");
                txtDescripcion.text += LineaEvento(ColorBeneficio, L("-1 Fatiga.", "-1 Fatigue.", "-1 de Fadiga.", "-1 疲劳。"));
                textBotonA.text = L("Enseñarles", "Teach them", "Ensiná-los", "教他们");
                textBotonB.text = L("Dormir", "Sleep", "Dormir", "去睡觉");
                break;

            case IdsEventoCampania.Trueque:
                imRetrato.sprite = Evento205;
                txtTitulo.text = L("Trueque", "Barter", "Escambo", "以物易物");
                txtDescripcion.text = L(
                    "Dos pastores se acercan al fuego con queso, leche agria y carne seca. El Oro no les interesa; quieren clavos y madera.",
                    "Two shepherds come up to the fire with cheese, sour milk and dried meat. They have no use for Gold; they want nails and timber.",
                    "Dois pastores se aproximam da fogueira com queijo, leite azedo e carne seca. Ouro não lhes interessa; querem pregos e madeira.",
                    "两个牧人带着奶酪、酸奶和肉干来到火堆旁。他们不要金币，只想要钉子和木料。") + "\n\n";
                txtDescripcion.text += L("La última tormenta derribó las cercas de sus corrales. Tienen que repararlas antes del invierno.\n\n", "The last storm brought down the fences around their pens. They need to mend them before winter.\n\n", "A última tempestade derrubou as cercas dos currais. Eles precisam consertá-las antes do inverno.\n\n", "上次暴风雨刮倒了羊圈的围栏。他们得赶在入冬前修好。\n\n");
                txtDescripcion.text += LineaEvento(ColorRiesgo, L("-10 Materiales, +30 Suministros.", "-10 Materials, +30 Supplies.", "-10 Materiais, +30 Suprimentos.", "-10 材料，+30 补给。"));
                txtDescripcion.text += LineaEvento(ColorNeutral, L("Se van por donde vinieron.", "They leave the way they came.", "Vão embora por onde vieram.", "他们原路返回。"));
                textBotonA.text = L("Cambiar", "Trade", "Trocar", "交换");
                textBotonB.text = L("Despedirlos", "Send them off", "Dispensá-los", "打发他们走");
                break;

            case IdsEventoCampania.UnNacimiento:
                imRetrato.sprite = Evento206;
                txtTitulo.text = L("Un Nacimiento", "A Birth", "Um Nascimento", "新生");
                txtDescripcion.text = L(
                    "Poco antes del alba nace un niño en uno de los carros. La madre está bien. Durante un rato, el campamento entero habla en voz baja para no despertarlo.",
                    "Shortly before dawn, a child is born in one of the wagons. The mother is well. For a while, the whole camp speaks softly so as not to wake him.",
                    "Pouco antes do amanhecer, nasce uma criança numa das carroças. A mãe está bem. Por um tempo, o acampamento inteiro fala baixo para não acordá-la.",
                    "天亮前不久，一辆车里诞生了一个孩子，母亲平安。有好一阵子，整个营地的人说话都压低了声音，生怕吵醒他。") + "\n\n";
                txtDescripcion.text += L("Al amanecer, una manta, un poco de miel y una cuchara tallada esperan junto al carro.\n\n", "By dawn, someone has left a blanket, a little honey and a carved spoon beside the wagon.\n\n", "Ao amanhecer, há uma manta, um pouco de mel e uma colher entalhada ao lado da carroça.\n\n", "天亮时，车旁多了一条毯子、一点蜂蜜和一把手工雕刻的勺子。\n\n");
                txtDescripcion.text += LineaUnica(ColorBeneficio, L("+1 Civil, +8 Esperanza", "+1 Civilian, +8 Hope", "+1 Civil, +8 de Esperança", "+1 平民，+8 希望"));
                botonA.SetActive(false);
                textBotonB.text = TRADU.i.Traducir("Continuar");
                break;

            case IdsEventoCampania.EjesGastados:
                imRetrato.sprite = Evento204;
                txtTitulo.text = L("Ejes Gastados", "Worn Axles", "Eixos Gastos", "磨损的车轴");
                txtDescripcion.text = L(
                    "Un carretero avisa que varios ejes están gastados. Con algo de madera podría reforzarlos esta noche, aunque no promete que aguanten.",
                    "A wagoner warns that several axles are worn. With some timber he could reinforce them tonight, though he makes no promises they will hold.",
                    "Um carroceiro avisa que vários eixos estão gastos. Com um pouco de madeira poderia reforçá-los esta noite, mas não promete que vão aguentar.",
                    "一名车夫提醒说好几根车轴都磨损了。给他些木料，他今晚就能加固，只是不敢保证能撑住。") + "\n\n";
                txtDescripcion.text += L("Las ruedas chirrían y los carros más pesados se ladean en cada bache. Si un eje cede, parte de las provisiones caerá al camino.", "The wheels squeal and the heaviest wagons lean at every rut. If an axle gives way, some of the supplies will spill onto the road.", "As rodas rangem e as carroças mais pesadas pendem a cada buraco. Se um eixo ceder, parte dos suprimentos vai cair na estrada.", "车轮吱呀作响，最重的车一过车辙就往旁边倾。要是车轴断了，一部分补给就会撒在路上。") + "\n\n";
                AgregarDescripcionTiradaPorcentual(ProbabilidadEjesGastados,
                    "de que el refuerzo aguante", "that the reinforcement holds", "de o reforco aguentar",
                    $"-{CostoEjesGastados} Materiales. No se pierde carga.", $"-{CostoEjesGastados} Materials. No cargo lost.", $"-{CostoEjesGastados} Materiais. Nenhuma carga perdida.",
                    $"-{CostoEjesGastados} Materiales y -{PerdidaEjesReforzados} Suministros.", $"-{CostoEjesGastados} Materials and -{PerdidaEjesReforzados} Supplies.", $"-{CostoEjesGastados} Materiais e -{PerdidaEjesReforzados} Suprimentos.",
                    ColorRiesgo, ColorPerjuicio, true,
                    null, null, null,
                    "\u52a0\u56fa\u6491\u4f4f",
                    $"-{CostoEjesGastados} 材料；没有损失补给。",
                    $"-{CostoEjesGastados} 材料，-{PerdidaEjesReforzados} 补给。",
                    null);
                txtDescripcion.text += LineaEvento(ColorPerjuicio, L($"Sin repararlos: -{PerdidaEjesSinReforzar} Suministros.", $"Leaving them as they are: -{PerdidaEjesSinReforzar} Supplies.", $"Sem consertar: -{PerdidaEjesSinReforzar} Suprimentos.", $"不修理：-{PerdidaEjesSinReforzar} 补给。"));
                textBotonA.text = L("Reforzarlos", "Reinforce them", "Reforçá-los", "加固");
                textBotonB.text = L("Dejarlos así", "Leave them", "Deixar assim", "保持原样");
                break;
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Resolución. Devuelve true si el evento actual es uno de los nuevos y ya se resolvió.
    // ---------------------------------------------------------------------------------------------
    bool ResolverEventoNuevo(bool opcionA)
    {
        CampaignManager cm = CampaignManager.Instance;
        switch (eventoActual)
        {
            case IdsEventoCampania.ArbolDeLosAhorcados:
                if (opcionA)
                {
                    cm.CambiarValorAlientoNegroHoras(5f);
                    cm.CambiarEsperanzaActual(4);
                }
                else
                {
                    cm.CambiarEsperanzaActual(-6);
                }
                break;

            case IdsEventoCampania.FiebreEnLosCarros:
                if (opcionA)
                {
                    cm.CambiarSuministrosActuales(-15);
                }
                else
                {
                    int tirada = Random.Range(1, 101);
                    bool exito = tirada <= ProbabilidadFiebreEnLosCarros;
                    if (!exito)
                    {
                        cm.CambiarCivilesActuales(-5);
                        cm.CambiarEsperanzaActual(-5);
                    }
                    RegistrarTiradaPorcentual(tirada, ProbabilidadFiebreEnLosCarros,
                        "Se esperó a que la fiebre pasara sola", "The Caravan waited for the fever to pass", "Esperou-se a febre passar sozinha",
                        "de que la fiebre pase sola", "that the fever passes on its own", "de a febre passar sozinha",
                        exito ? "La fiebre bajó sin más." : "La fiebre se llevó a 5 Civiles. -5 Esperanza.",
                        exito ? "The fever broke on its own." : "The fever took 5 Civilians. -5 Hope.",
                        exito ? "A febre baixou sem mais problemas." : "A febre levou 5 Civis. -5 de Esperança.",
                        "车队等待热病自行消退",
                        "热病自行消退",
                        exito ? "热病自行退去。" : "热病夺走了5名平民。-5 希望。");
                }
                break;

            case IdsEventoCampania.RatasEnLaCarga:
                cm.CambiarSuministrosActuales(-20);
                break;

            case IdsEventoCampania.Desertores:
                if (opcionA && participanteEvento1 != null)
                {
                    int tirada = Random.Range(1, 21);
                    int ts = ObtenerTSMentalTotal(participanteEvento1);
                    bool exito = tirada + ts >= DificultadDesertores;
                    if (exito)
                    {
                        participanteEvento1.RecibirExperiencia(30);
                    }
                    else
                    {
                        cm.CambiarCivilesActuales(-3);
                        cm.CambiarBueyesActuales(-1);
                        cm.CambiarOroActual(-25);
                    }
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, ts, DificultadDesertores, exito,
                        "intentó convencer a los desertores", "tried to talk the deserters down", "tentou convencer os desertores",
                        exito ? "se quedaron; +30 Experiencia." : "se fueron con un buey y 25 de Oro. -3 Civiles.",
                        exito ? "they stayed; +30 Experience." : "they left with an ox and 25 Gold. -3 Civilians.",
                        exito ? "eles ficaram; +30 de Experiência." : "foram embora com um boi e 25 de Ouro. -3 Civis.",
                        "试图劝说逃兵",
                        exito ? "他们留了下来；+30 经验。" : "他们带着一头役牛和25金币走了。-3 平民。");
                }
                else
                {
                    cm.CambiarCivilesActuales(-3);
                    cm.CambiarBueyesActuales(-1);
                }
                break;

            case IdsEventoCampania.NoticiasDeCasa:
                if (participanteEvento1 != null)
                {
                    participanteEvento1.AplicarMoralBajaHoras(72f, txtTitulo.text);
                }
                break;

            case IdsEventoCampania.Manantial:
                cm.CambiarFatigaActual(-1);
                cm.CambiarEsperanzaActual(4);
                break;

            case IdsEventoCampania.HerreroDePaso:
                if (opcionA)
                {
                    cm.CambiarSuministrosActuales(-15);
                    cm.CambiarMaterialesActuales(25);
                }
                break;

            case IdsEventoCampania.HuertoAbandonado:
                if (opcionA)
                {
                    int tirada = Random.Range(1, 101);
                    bool exito = tirada <= ProbabilidadHuertoAbandonado;
                    int suministros = exito ? Random.Range(35, 46) : 10;
                    cm.CambiarSuministrosActuales(suministros);
                    if (!exito)
                    {
                        cm.CambiarFatigaActual(1);
                    }
                    RegistrarTiradaPorcentual(tirada, ProbabilidadHuertoAbandonado,
                        "Se cosechó todo el huerto", "The whole orchard was harvested", "O pomar inteiro foi colhido",
                        "de que la fruta sirva", "that the fruit is good", "de a fruta prestar",
                        exito ? "+" + suministros + " Suministros." : "Mucha estaba podrida: +10 Suministros, +1 Fatiga.",
                        exito ? "+" + suministros + " Supplies." : "Much of it was rotten: +10 Supplies, +1 Fatigue.",
                        exito ? "+" + suministros + " Suprimentos." : "Muita estava podre: +10 Suprimentos, +1 de Fadiga.",
                        "全部采收了果园",
                        "果子可用",
                        exito ? "+" + suministros + " 补给。" : "很多已经烂了：+10 补给，+1 疲劳。");
                }
                else
                {
                    cm.CambiarSuministrosActuales(15);
                }
                break;

            case IdsEventoCampania.ElCazador:
                if (opcionA && participanteEvento1 != null)
                {
                    int tirada = Random.Range(1, 21);
                    int ts = ObtenerTSReflejosTotal(participanteEvento1);
                    bool exito = tirada + ts >= DificultadCazador;
                    if (exito)
                    {
                        cm.CambiarSuministrosActuales(30);
                        participanteEvento1.RecibirExperiencia(30);
                    }
                    else
                    {
                        cm.CambiarFatigaActual(1);
                    }
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, ts, DificultadCazador, exito,
                        "salió de caza con el cazador", "went hunting with the hunter", "saiu para caçar com o caçador",
                        exito ? "volvió con un ciervo. +30 Suministros y +30 Experiencia." : "volvió con las manos vacías. +1 Fatiga.",
                        exito ? "came back with a deer. +30 Supplies and +30 Experience." : "came back empty-handed. +1 Fatigue.",
                        exito ? "voltou com um cervo. +30 Suprimentos e +30 de Experiência." : "voltou de mãos vazias. +1 de Fadiga.",
                        "跟着猎人去打猎",
                        exito ? "带回了一头鹿。+30 补给，+30 经验。" : "空手而归。+1 疲劳。");
                }
                else if (!opcionA)
                {
                    cm.CambiarOroActual(-20);
                    cm.CambiarSuministrosActuales(25);
                }
                break;

            case IdsEventoCampania.CancionDeMarcha:
                OtorgarEstadoCaravana(TipoEstadoCaravana.Inspiracion, null);
                cm.EscribirLog(L(
                    "-La canción de marcha dejó a la Caravana con Inspiración para el próximo combate.",
                    "-The marching song left the Caravan with Inspiration for the next battle.",
                    "-A canção de marcha deixou a Caravana com Inspiração para o próximo combate.",
                    "-行军歌让车队在下一场战斗中获得鼓舞。"));
                break;

            case IdsEventoCampania.ArbolEnLlamas:
                if (opcionA)
                {
                    int tirada = Random.Range(1, 101);
                    bool exito = tirada <= ProbabilidadArbolEnLlamas;
                    if (!exito)
                    {
                        cm.CambiarBueyesActuales(-1);
                        cm.CambiarSuministrosActuales(-15);
                    }
                    RegistrarTiradaPorcentual(tirada, ProbabilidadArbolEnLlamas,
                        "La Caravana pasó corriendo junto al árbol en llamas", "The Caravan rushed past the burning tree", "A Caravana passou correndo pela árvore em chamas",
                        "de pasar a tiempo", "of getting through in time", "de passar a tempo",
                        exito ? "Pasó sin daños." : "El árbol cayó sobre la cola de la columna. -1 Buey, -15 Suministros.",
                        exito ? "It got through unharmed." : "The tree came down on the rear of the column. -1 Ox, -15 Supplies.",
                        exito ? "Passou sem danos." : "A árvore caiu sobre o fim da coluna. -1 Boi, -15 Suprimentos.",
                        "车队从燃烧的大树旁冲了过去",
                        "及时通过",
                        exito ? "毫发无损。" : "大树砸在了队尾。-1 役牛，-15 补给。");
                }
                else
                {
                    cm.CambiarValorAlientoNegroHoras(5f);
                }
                break;

            case IdsEventoCampania.LluviaSobreLasBrasas:
                cm.CambiarFatigaActual(-1);
                cm.CambiarEsperanzaActual(5);
                break;

            case IdsEventoCampania.NieveSuelta:
                if (opcionA && participanteEvento1 != null)
                {
                    int tirada = Random.Range(1, 21);
                    int ts = ObtenerTSReflejosTotal(participanteEvento1);
                    bool exito = tirada + ts >= DificultadNieveSuelta;
                    if (exito)
                    {
                        participanteEvento1.RecibirExperiencia(40);
                    }
                    else
                    {
                        AplicarHeridaDeEvento(participanteEvento1);
                        cm.CambiarBueyesActuales(-1);
                    }
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, ts, DificultadNieveSuelta, exito,
                        "guio a los carros bajo la nieve suelta", "guided the wagons beneath the loose snow", "guiou as carroças sob a neve solta",
                        exito ? "todos pasaron a tiempo; +40 Experiencia." : "la nieve cayó sobre el último carro. Herida y -1 Buey.",
                        exito ? "everyone got through in time; +40 Experience." : "the snow came down on the last wagon. Injury and -1 Ox.",
                        exito ? "todos passaram a tempo; +40 de Experiência." : "a neve caiu sobre a última carroça. Ferimento e -1 Boi.",
                        "引导车辆从松动的积雪下通过",
                        exito ? "所有人都及时通过了；+40 经验。" : "积雪砸在了最后一辆车上。负伤，-1 役牛。");
                }
                else
                {
                    cm.CambiarValorAlientoNegroHoras(5f);
                }
                break;

            case IdsEventoCampania.CobertizoDePastores:
                if (opcionA)
                {
                    cm.CambiarMaterialesActuales(20);
                    cm.CambiarEsperanzaActual(-3);
                }
                else
                {
                    cm.CambiarEsperanzaActual(5);
                }
                break;

            case IdsEventoCampania.ManosVacias:
                if (opcionA)
                {
                    cm.CambiarSuministrosActuales(-25);
                    cm.CambiarEsperanzaActual(5);
                }
                else
                {
                    cm.CambiarEsperanzaActual(-6);
                }
                break;

            case IdsEventoCampania.Lobos:
                if (opcionA && participanteEvento1 != null)
                {
                    int tirada = Random.Range(1, 21);
                    int ts = ObtenerTSReflejosTotal(participanteEvento1);
                    bool exito = tirada + ts >= DificultadLobos;
                    if (exito)
                    {
                        participanteEvento1.RecibirExperiencia(35);
                    }
                    else
                    {
                        AplicarHeridaDeEvento(participanteEvento1);
                        cm.CambiarBueyesActuales(-1);
                    }
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Reflejos, tirada, ts, DificultadLobos, exito,
                        "salió con una antorcha a espantar a los lobos", "went out with a torch to drive off the wolves", "saiu com uma tocha para espantar os lobos",
                        exito ? "los lobos huyeron; +35 Experiencia." : "recibió una mordida y los lobos se llevaron un buey. Herida y -1 Buey.",
                        exito ? "the wolves fled; +35 Experience." : "got bitten, and the wolves dragged off an ox. Injury and -1 Ox.",
                        exito ? "os lobos fugiram; +35 de Experiência." : "levou uma mordida, e os lobos levaram um boi. Ferimento e -1 Boi.",
                        "举着火把出去驱赶狼群",
                        exito ? "狼群逃走了；+35 经验。" : "被咬伤了，狼群还叼走了一头役牛。负伤，-1 役牛。");
                }
                else
                {
                    cm.CambiarMaterialesActuales(-10);
                }
                break;

            case IdsEventoCampania.AguaEstancada:
                cm.CambiarFatigaActual(1);
                cm.CambiarEsperanzaActual(-3);
                break;

            case IdsEventoCampania.LlantoEnLaNoche:
                if (opcionA)
                {
                    cm.CambiarFatigaActual(1);
                    cm.CambiarEsperanzaActual(4);
                }
                else
                {
                    cm.CambiarEsperanzaActual(-5);
                }
                break;

            case IdsEventoCampania.Rafagas:
                if (opcionA)
                {
                    cm.CambiarFatigaActual(1);
                }
                else
                {
                    int tirada = Random.Range(1, 101);
                    bool exito = tirada <= ProbabilidadRafagas;
                    if (!exito)
                    {
                        cm.CambiarEsperanzaActual(-6);
                    }
                    RegistrarTiradaPorcentual(tirada, ProbabilidadRafagas,
                        "La Caravana aguantó el viento sin rearmar las tiendas", "The Caravan waited out the wind without pitching the tents again", "A Caravana aguentou o vento sem armar as tendas de novo",
                        "de que el viento amaine", "that the wind dies down", "de o vento diminuir",
                        exito ? "El viento amainó y nadie se enfermó." : "Fue una noche helada y larga. -6 Esperanza.",
                        exito ? "The wind died down and no one fell ill." : "It was a long, freezing night. -6 Hope.",
                        exito ? "O vento diminuiu e ninguém adoeceu." : "Foi uma noite longa e gelada. -6 de Esperança.",
                        "车队没有重搭帐篷，硬撑过了狂风",
                        "风势减弱",
                        exito ? "风停了，没人生病。" : "那是一个漫长而寒冷的夜晚。-6 希望。");
                }
                break;

            case IdsEventoCampania.Apuestas:
                cm.CambiarSuministrosActuales(-10);
                cm.CambiarEsperanzaActual(-3);
                break;

            case IdsEventoCampania.PanCaliente:
                cm.CambiarEsperanzaActual(6);
                break;

            case IdsEventoCampania.InstruccionNocturna:
                if (opcionA && participanteEvento1 != null)
                {
                    int tirada = Random.Range(1, 21);
                    int ts = ObtenerTSMentalTotal(participanteEvento1);
                    bool exito = tirada + ts >= DificultadInstruccionNocturna;
                    bool seIncorporo = false;
                    if (exito)
                    {
                        seIncorporo = cm.milicia?.IncorporarLanceroPorInstruccion() != null;
                        OtorgarEstadoCaravana(TipoEstadoCaravana.Vigilante, null);
                    }
                    else
                    {
                        cm.CambiarFatigaActual(1);
                    }
                    var premioInstruccion = PremioInstruccionNocturna(seIncorporo);
                    RegistrarTiradaD20(participanteEvento1, TipoTiradaEvento.Mental, tirada, ts, DificultadInstruccionNocturna, exito,
                        "enseñó a los Civiles a sostener una lanza", "taught the Civilians how to hold a spear", "ensinou os Civis a segurar uma lança",
                        exito ? premioInstruccion.es : "nadie aprendió mucho. +1 Fatiga.",
                        exito ? premioInstruccion.en : "no one learned much. +1 Fatigue.",
                        exito ? premioInstruccion.pt : "ninguém aprendeu muito. +1 de Fadiga.",
                        "教平民如何持矛",
                        exito ? premioInstruccion.zh : "没人学会多少。+1 疲劳。");
                }
                else if (!opcionA)
                {
                    cm.CambiarFatigaActual(-1);
                }
                break;

            case IdsEventoCampania.Trueque:
                if (opcionA)
                {
                    cm.CambiarMaterialesActuales(-10);
                    cm.CambiarSuministrosActuales(30);
                }
                break;

            case IdsEventoCampania.UnNacimiento:
                cm.CambiarCivilesActuales(1);
                cm.CambiarEsperanzaActual(8);
                break;

            case IdsEventoCampania.EjesGastados:
                if (opcionA)
                {
                    cm.CambiarMaterialesActuales(-CostoEjesGastados);
                    int tirada = Random.Range(1, 101);
                    bool exito = tirada <= ProbabilidadEjesGastados;
                    int suministrosAntes = cm.GetSuministrosActuales();
                    if (!exito)
                        cm.CambiarSuministrosActuales(-PerdidaEjesReforzados);
                    int perdidaReal = suministrosAntes - cm.GetSuministrosActuales();
                    RegistrarTiradaPorcentual(tirada, ProbabilidadEjesGastados,
                        $"Se reforzaron los ejes con {CostoEjesGastados} materiales", $"The axles were reinforced with {CostoEjesGastados} materials", $"Os eixos foram refor\u00e7ados com {CostoEjesGastados} materiais",
                        "de que el refuerzo aguante", "that the reinforcement holds", "de o reforco aguentar",
                        exito ? "El refuerzo aguantó. No se perdió carga." : $"El eje cedió pese al refuerzo. Se perdieron {perdidaReal} suministros.",
                        exito ? "The reinforcement held. No cargo was lost." : $"The axle gave way despite the reinforcement. {perdidaReal} supplies were lost.",
                        exito ? "O reforço aguentou. Nenhuma carga foi perdida." : $"O eixo cedeu apesar do reforço. Perderam-se {perdidaReal} suprimentos.",
                        $"\u82b1\u8d39 {CostoEjesGastados} \u6750\u6599\u52a0\u56fa\u8f66\u8f74",
                        "\u52a0\u56fa\u6491\u4f4f",
                        exito ? "加固撑住了，补给没有损失。" : $"尽管加固过，车轴还是断了，损失了 {perdidaReal} 补给。");
                }
                else
                {
                    cm.CambiarSuministrosActuales(-PerdidaEjesSinReforzar);
                }
                break;

            default:
                return false;
        }

        CerrarTrasTirada();
        return true;
    }
}
