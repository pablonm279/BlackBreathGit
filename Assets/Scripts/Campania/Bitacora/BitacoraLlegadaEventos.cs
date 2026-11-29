using System.Collections.Generic;
using UnityEngine;

// Linea de la Bitacora al llegar a un Nodo de Evento: una oracion breve y propia de cada evento,
// independiente de lo que el jugador elija despues (reemplaza a "La caravana ha llegado a un punto de interes").
//
// REGLA: cada evento de nodo nuevo (TipoOrigenEventoCampania.Nodo en CatalogoEventosCampania) tiene que
// tener su linea aca, en los 4 idiomas (ES, EN, PT, ZH). Si falta, la Bitacora usa la linea generica y el
// Editor avisa por consola.
public static class BitacoraLlegadaEventos
{
    private static readonly Dictionary<int, string[]> lineas = new Dictionary<int, string[]>
    {
        // ---- Nodo malos genericos ----
        { IdsEventoCampania.RetrasoNocturno, new[] { "Un guía perdió los mapas de la región.", "A guide lost the maps of the region.", "Um guia perdeu os mapas da região.", "一名向导弄丢了这片区域的地图。" } },
        { IdsEventoCampania.DesaparicionesMisteriosas, new[] { "Varios Civiles desaparecieron sin dejar rastro durante la marcha.", "Several Civilians vanished without a trace during the march.", "Vários Civis desapareceram sem deixar rastro durante a marcha.", "行军途中，数名平民消失得无影无踪。" } },
        { IdsEventoCampania.BueyesEnfermos, new[] { "Uno de los Bueyes cayó enfermo en el camino.", "One of the Oxen fell ill on the road.", "Um dos Bois adoeceu no caminho.", "一头驮牛在路上病倒了。" } },
        { IdsEventoCampania.PeajeCriminal, new[] { "Unos bandidos cerraron el paso y exigieron un peaje.", "Bandits blocked the road and demanded a toll.", "Bandidos bloquearam o caminho e exigiram um pedágio.", "一伙强盗堵住道路，索要过路费。" } },
        { IdsEventoCampania.PersonajeEnfermo, new[] { "Uno de los Héroes cayó con fiebre.", "One of the Heroes came down with a fever.", "Um dos Heróis caiu de febre.", "一名英雄发起了高烧。" } },
        { IdsEventoCampania.ArcasRobadas, new[] { "Alguien forzó un cofre del carro de las arcas.", "Someone forced open a chest in the treasury wagon.", "Alguém arrombou um baú da carroça do tesouro.", "有人撬开了钱箱车上的一只箱子。" } },
        { IdsEventoCampania.CarroDeteriorado, new[] { "Un carro de Suministros se hundió en el barro y partió el eje.", "A Supply wagon sank in the mud and broke its axle.", "Uma carroça de Suprimentos afundou na lama e quebrou o eixo.", "一辆补给车陷进泥里，车轴断了。" } },
        { IdsEventoCampania.RioContaminado, new[] { "La caravana dio con un río de agua que parecía limpia.", "The caravan came upon a river whose water looked clean.", "A caravana encontrou um rio de água aparentemente limpa.", "车队发现了一条看似清澈的河流。" } },
        { IdsEventoCampania.Rina, new[] { "Estalló una pelea junto a los carros de los Héroes.", "A fight broke out by the Heroes' wagons.", "Uma briga estourou perto das carroças dos Heróis.", "英雄们的车旁爆发了一场斗殴。" } },
        { IdsEventoCampania.LiderazgoCuestionado, new[] { "Un Civil noble cuestionó tu liderazgo frente a todos.", "A noble Civilian questioned your leadership in front of everyone.", "Um Civil nobre questionou sua liderança diante de todos.", "一名出身贵族的平民当众质疑你的领导。" } },
        { IdsEventoCampania.PasoPrecario, new[] { "La caravana llegó a un paso estrecho de tablones flojos.", "The caravan reached a narrow crossing of loose planks.", "A caravana chegou a uma passagem estreita de tábuas soltas.", "车队来到一处木板松动的狭窄通道。" } },
        { IdsEventoCampania.AireEnrarecido, new[] { "Desde una bodega tapada llegaron pedidos de ayuda.", "Cries for help came from a half-buried cellar.", "Pedidos de socorro vieram de um porão soterrado.", "一座半埋的地窖里传来求救声。" } },
        { IdsEventoCampania.RumorDeDesbande, new[] { "Un rumor de peligro corrió de carro en carro.", "A rumor of danger spread from wagon to wagon.", "Um boato de perigo correu de carroça em carroça.", "危险的谣言在车与车之间传开。" } },
        { IdsEventoCampania.VadoTraicionero, new[] { "La caravana tuvo que cruzar un vado resbaladizo.", "The caravan had to cross a slippery ford.", "A caravana precisou atravessar um vau escorregadio.", "车队不得不渡过一处湿滑的浅滩。" } },
        { IdsEventoCampania.CarroEncajado, new[] { "Un carro quedó encajado entre piedras y barro duro.", "A wagon got wedged between rocks and hard mud.", "Uma carroça ficou presa entre pedras e lama dura.", "一辆车卡在了石块和硬泥之间。" } },
        { IdsEventoCampania.SiluetasEntreLosArboles, new[] { "Siluetas inquietas se movían entre la maleza junto al camino.", "Restless shapes moved in the brush beside the road.", "Silhuetas inquietas se moviam no mato ao lado do caminho.", "路旁的灌木丛中有身影在晃动。" } },
        { IdsEventoCampania.BarroQueRetiene, new[] { "Un tramo de barro pegajoso frenó a toda la columna.", "A stretch of sticky mud slowed the whole column.", "Um trecho de lama grudenta atrasou toda a coluna.", "一段黏稠的泥路拖慢了整支队伍。" } },
        { IdsEventoCampania.PromesaIncumplida, new[] { "La caravana encontró un punto de espera abandonado.", "The caravan found an abandoned waiting point.", "A caravana encontrou um ponto de espera abandonado.", "车队发现了一处被遗弃的等候点。" } },
        { IdsEventoCampania.RutinaFloja, new[] { "Tras horas tranquilas, la caravana empezó a marchar sin atención.", "After quiet hours, the caravan began to march carelessly.", "Depois de horas tranquilas, a caravana passou a marchar sem atenção.", "平静了几个小时后，车队开始松懈下来。" } },

        // ---- Nodo buenos genericos ----
        { IdsEventoCampania.DestelloEsperanzador, new[] { "Una luz clara brilló en el horizonte, hacia el puerto.", "A clear light shone on the horizon, toward the port.", "Uma luz clara brilhou no horizonte, rumo ao porto.", "地平线上，港口的方向亮起一道光。" } },
        { IdsEventoCampania.CaravanaPerdida, new[] { "La caravana halló los restos de otra caravana.", "The caravan found the remains of another caravan.", "A caravana encontrou os restos de outra caravana.", "车队发现了另一支车队的残骸。" } },
        { IdsEventoCampania.AserraderoAbandonado, new[] { "La caravana encontró un aserradero abandonado.", "The caravan found an abandoned sawmill.", "A caravana encontrou uma serraria abandonada.", "车队发现了一座废弃的锯木厂。" } },
        { IdsEventoCampania.ManadaDeBueyes, new[] { "Una manada de bueyes pastaba en un claro.", "A herd of oxen was grazing in a glade.", "Uma manada de bois pastava em uma clareira.", "一群牛在空地上吃草。" } },
        { IdsEventoCampania.CivilesEnApuros, new[] { "Unos Civiles llegaron corriendo, perseguidos por bandidos.", "Civilians came running, chased by bandits.", "Civis chegaram correndo, perseguidos por bandidos.", "一群平民奔来，身后有强盗追赶。" } },
        { IdsEventoCampania.Tranquilidad, new[] { "Un rato de calma inesperada alivió a la caravana.", "A stretch of unexpected calm eased the caravan.", "Um momento de calma inesperada aliviou a caravana.", "一段意外的平静让车队松了口气。" } },
        { IdsEventoCampania.VotoDeConfianza, new[] { "Alguien ofreció una bolsa de monedas como voto de confianza.", "Someone offered a purse of coins as a vote of confidence.", "Alguém ofereceu uma bolsa de moedas como voto de confiança.", "有人献上一袋钱币，以示信任。" } },
        { IdsEventoCampania.LugarenoAnciano, new[] { "Un anciano del lugar se acercó a la caravana.", "An old local approached the caravan.", "Um ancião do lugar se aproximou da caravana.", "一位当地老人走近车队。" } },
        { IdsEventoCampania.SuenoInspirador, new[] { "Alguien soñó que la caravana llegaba a salvo al puerto.", "Someone dreamed the caravan reached the port safely.", "Alguém sonhou que a caravana chegava a salvo ao porto.", "有人梦见车队平安抵达了港口。" } },
        { IdsEventoCampania.MarcasDelCorreo, new[] { "Viejas marcas de correo aparecieron junto al camino.", "Old courier marks appeared along the road.", "Antigas marcas de correio apareceram junto ao caminho.", "路旁出现了古老的驿路标记。" } },
        { IdsEventoCampania.PulsoDeMando, new[] { "Carros, Civiles y animales se amontonaron en el camino.", "Wagons, Civilians and animals jammed up on the road.", "Carroças, Civis e animais se amontoaram no caminho.", "车辆、平民和牲畜在路上挤成一团。" } },
        { IdsEventoCampania.HombrosFirmes, new[] { "Un Civil agotado se desplomó en el camino.", "An exhausted Civilian collapsed on the road.", "Um Civil exausto desabou no caminho.", "一名精疲力竭的平民倒在了路上。" } },
        { IdsEventoCampania.ManoCierta, new[] { "Una ráfaga arrastró una cartera con mapas hasta un borde.", "A gust blew a satchel of maps to the edge of a drop.", "Uma rajada arrastou uma bolsa de mapas até uma beirada.", "一阵风把装着地图的挎包吹到了崖边。" } },
        { IdsEventoCampania.DosMiradas, new[] { "El camino se abrió en varias direcciones y las opiniones chocaron.", "The road split in several directions, and opinions clashed.", "O caminho se abriu em várias direções e as opiniões se dividiram.", "道路分出好几个方向，众人意见不一。" } },
        { IdsEventoCampania.ArengaEnLaLluvia, new[] { "La caravana marchó bajo una lluvia pesada.", "The caravan marched under heavy rain.", "A caravana marchou sob uma chuva pesada.", "车队在大雨中行进。" } },
        { IdsEventoCampania.CaminoAFavor, new[] { "La caravana dio con un tramo de camino firme y despejado.", "The caravan found a firm, clear stretch of road.", "A caravana encontrou um trecho de estrada firme e livre.", "车队找到了一段坚实通畅的道路。" } },
        { IdsEventoCampania.JuramentoDeLaEscolta, new[] { "Dos Héroes propusieron un juramento ante la caravana.", "Two Heroes proposed an oath before the caravan.", "Dois Heróis propuseram um juramento diante da caravana.", "两名英雄提议在车队面前立下誓言。" } },
        { IdsEventoCampania.RastroSospechoso, new[] { "Marcas recientes sugerían que algo seguía a la columna.", "Fresh tracks suggested something was following the column.", "Marcas recentes sugeriam que algo seguia a coluna.", "新留下的痕迹表明，有东西在尾随队伍。" } },

        // ---- Nodo zonales: Bosque Ardiente ----
        { IdsEventoCampania.CenizasEnElCamino, new[] { "Una ráfaga caliente envolvió a la caravana en cenizas.", "A hot gust wrapped the caravan in ash.", "Uma rajada quente envolveu a caravana em cinzas.", "一阵热风卷起灰烬，笼罩了车队。" } },
        { IdsEventoCampania.BestiasAterradas, new[] { "Bestias enloquecidas por el fuego irrumpieron junto al camino.", "Beasts maddened by the fire burst out beside the road.", "Feras enlouquecidas pelo fogo irromperam junto ao caminho.", "被大火逼疯的野兽冲到了路边。" } },
        { IdsEventoCampania.FuegoEnLaRetaguardia, new[] { "Un incendio se reavivó detrás de la caravana.", "A fire flared up again behind the caravan.", "Um incêndio voltou a arder atrás da caravana.", "车队后方又燃起了一处火头。" } },
        { IdsEventoCampania.HumoInquieto, new[] { "El humo cambió de rumbo y envolvió a la caravana.", "The smoke shifted and engulfed the caravan.", "A fumaça mudou de direção e envolveu a caravana.", "烟雾突然转向，吞没了车队。" } },
        { IdsEventoCampania.BroteEntreLasBrasas, new[] { "Un brote verde asomaba entre las brasas frías.", "A green sprout was pushing up through the cold embers.", "Um broto verde despontava entre as brasas frias.", "冷却的余烬间冒出了一株新芽。" } },
        { IdsEventoCampania.MaderaMedioQuemada, new[] { "La caravana encontró madera a medio quemar.", "The caravan found half-burned timber.", "A caravana encontrou madeira meio queimada.", "车队发现了烧到一半的木材。" } },
        { IdsEventoCampania.VetaDeResina, new[] { "Una veta de resina marcaba un paso firme entre raíces.", "A vein of resin marked firm footing among the roots.", "Um veio de resina marcava um caminho firme entre raízes.", "一道树脂在树根间标出了一条坚实的路。" } },

        // ---- Nodo zonales: Paso Vientohelado ----
        { IdsEventoCampania.TamboresEnLaNiebla, new[] { "Se oyeron tambores en la niebla.", "Drums sounded in the fog.", "Ouviram-se tambores na neblina.", "雾中传来了鼓声。" } },
        { IdsEventoCampania.HieloQuebradizo, new[] { "El hielo del camino crujió bajo los carros.", "The ice on the road creaked under the wagons.", "O gelo do caminho estalou sob as carroças.", "路上的冰层在车轮下咯吱作响。" } },
        { IdsEventoCampania.EfigiesDelPaso, new[] { "Efigies Kale'Tav flanqueaban el camino.", "Kale'Tav effigies lined the road.", "Efígies Kale'Tav ladeavam o caminho.", "道路两旁立着凯尔塔夫雕像。" } },
        { IdsEventoCampania.PartidaDeCaza, new[] { "Una partida de caza Kale'Tav rondaba cerca.", "A Kale'Tav hunting party was prowling nearby.", "Um grupo de caça Kale'Tav rondava por perto.", "一支凯尔塔夫狩猎队在附近徘徊。" } },
        { IdsEventoCampania.FrioHastaLosHuesos, new[] { "El frío del Paso caló a uno de los Héroes.", "The cold of the Pass chilled one of the Heroes to the bone.", "O frio do Passo gelou um dos Heróis até os ossos.", "隘口的严寒冻透了一名英雄。" } },
        { IdsEventoCampania.TotemDeGuerra, new[] { "La caravana encontró un tótem de guerra recién alzado.", "The caravan found a freshly raised war totem.", "A caravana encontrou um totem de guerra recém-erguido.", "车队发现了一根新立的战争图腾。" } },
        { IdsEventoCampania.CuervosDelPaso, new[] { "Un círculo de cuervos vigilaba el camino.", "A ring of crows watched over the road.", "Um círculo de corvos vigiava o caminho.", "一圈乌鸦守在路边。" } },
        { IdsEventoCampania.RefugioDePiedra, new[] { "Unas rocas altas ofrecieron reparo del viento.", "Tall rocks offered shelter from the wind.", "Rochas altas ofereceram abrigo do vento.", "几块高耸的岩石挡住了寒风。" } },
        { IdsEventoCampania.SenderoDelCarnero, new[] { "Huellas de carnero se internaban por una cornisa.", "Ram tracks led onto a narrow ledge.", "Pegadas de carneiro seguiam por uma saliência estreita.", "野山羊的足迹延伸到一条狭窄的岩檐上。" } },
        { IdsEventoCampania.CieloAbierto, new[] { "La niebla se abrió y dejó ver buena parte del Paso.", "The fog parted, revealing much of the Pass.", "A neblina se abriu e deixou ver boa parte do Passo.", "雾气散开，隘口的大部分景象尽收眼底。" } },
        { IdsEventoCampania.EfigieDerribada, new[] { "Una efigie Kale'Tav yacía derribada junto al camino.", "A toppled Kale'Tav effigy lay beside the road.", "Uma efígie Kale'Tav jazia derrubada junto ao caminho.", "一尊凯尔塔夫雕像倒在路旁。" } },
        { IdsEventoCampania.JuramentoDelPaso, new[] { "Un Héroe hizo un juramento frente al viento helado.", "A Hero swore an oath into the icy wind.", "Um Herói fez um juramento diante do vento gelado.", "一名英雄迎着寒风立下誓言。" } },
        { IdsEventoCampania.VientoAFavor, new[] { "El viento barrió la niebla del frente.", "The wind swept the fog from the way ahead.", "O vento varreu a neblina à frente.", "大风吹散了前方的雾气。" } },
        { IdsEventoCampania.VigiaDelHielo, new[] { "Un filo de roca y hielo ofrecía vista sobre el Paso.", "A ridge of rock and ice overlooked the Pass.", "Uma aresta de rocha e gelo oferecia vista sobre o Passo.", "一道岩冰山脊可以俯瞰隘口。" } },

        // ---- Nodo zonales: Nedukazal ----
        { IdsEventoCampania.GolpesBajoElEmpedrado, new[] { "Golpes sordos sonaron bajo el empedrado.", "Dull blows sounded beneath the paving stones.", "Golpes surdos soaram sob o calçamento.", "石板路下传来沉闷的撞击声。" } },
        { IdsEventoCampania.BrechaEnLaCalzada, new[] { "Un tramo de la calzada se había hundido.", "A stretch of the road had caved in.", "Um trecho da estrada havia desabado.", "一段道路塌陷了。" } },
        { IdsEventoCampania.EcosEnElPozo, new[] { "Desde un viejo pozo subían gritos.", "Screams rose from an old well.", "Gritos subiam de um velho poço.", "一口旧井中传出了尖叫声。" } },
        { IdsEventoCampania.CampanasSinTorre, new[] { "Sonaron campanas de alarma sin torre a la vista.", "Alarm bells rang with no tower in sight.", "Sinos de alarme tocaram sem nenhuma torre à vista.", "警钟响起，却看不到任何钟楼。" } },
        { IdsEventoCampania.AcechoEnLosTejados, new[] { "Sombras veloces acechaban desde los tejados.", "Swift shadows lurked on the rooftops.", "Sombras velozes espreitavam dos telhados.", "迅捷的黑影在屋顶上潜伏。" } },
        { IdsEventoCampania.PuertaAstillada, new[] { "Tras una puerta astillada había un refugio arrasado.", "Behind a splintered door lay a ravaged shelter.", "Atrás de uma porta estilhaçada havia um abrigo devastado.", "一扇破碎的门后，是一处被摧毁的避难所。" } },
        { IdsEventoCampania.EcoBajoLosPies, new[] { "Un golpeteo hueco subió desde debajo de la tierra.", "A hollow knocking rose from beneath the ground.", "Um batido oco subiu de debaixo da terra.", "地底传来空洞的敲击声。" } },
        { IdsEventoCampania.FarolesPrestados, new[] { "Faroles encendidos marcaban el rumbo más seguro.", "Lit lanterns marked the safest route.", "Lanternas acesas marcavam o rumo mais seguro.", "点亮的灯笼指向最安全的路线。" } },
        { IdsEventoCampania.BarricadaTodaviaEnPie, new[] { "Una vieja barricada seguía en pie entre las ruinas.", "An old barricade still stood among the ruins.", "Uma velha barricada ainda resistia entre as ruínas.", "废墟中，一道旧路障依然屹立。" } },
        { IdsEventoCampania.SotanoConVida, new[] { "Bajo los escombros había un sótano con supervivientes.", "Beneath the rubble was a cellar with survivors.", "Sob os escombros havia um porão com sobreviventes.", "瓦砾下有一座藏着幸存者的地窖。" } },
        { IdsEventoCampania.SenalesDeTiza, new[] { "Marcas de tiza señalaban rutas y peligros.", "Chalk marks pointed out routes and dangers.", "Marcas de giz apontavam rotas e perigos.", "粉笔记号标出了路线和危险。" } },
        { IdsEventoCampania.ValorEnLaPlaza, new[] { "Habitantes de Nedukazal resistían en una plaza cercana.", "People of Nedukazal were holding out in a nearby square.", "Habitantes de Nedukazal resistiam em uma praça próxima.", "内杜卡赞的居民在附近的广场上坚守。" } },
        { IdsEventoCampania.CampamentoEntreColumnas, new[] { "La caravana cruzó un tramo resguardado entre columnas caídas.", "The caravan crossed a sheltered stretch among fallen columns.", "A caravana cruzou um trecho protegido entre colunas caídas.", "车队穿过倒塌石柱间一段有遮蔽的路。" } },
        { IdsEventoCampania.SenalDeLosResistentes, new[] { "Marcas recientes en un muro hablaban de gente que resiste.", "Fresh marks on a wall spoke of people still resisting.", "Marcas recentes em um muro falavam de gente que resiste.", "墙上新留下的记号表明，仍有人在抵抗。" } },
    };

    private static HashSet<string> todasLasLineas;

    // Devuelve la linea del evento en el idioma actual. False si el evento no tiene linea cargada.
    public static bool TryObtener(int idEvento, out string linea)
    {
        linea = null;
        if (!lineas.TryGetValue(idEvento, out string[] textos))
        {
#if UNITY_EDITOR
            Debug.LogWarning("[Bitacora] El evento de nodo " + idEvento + " no tiene linea de llegada en BitacoraLlegadaEventos. Agregala en los 4 idiomas.");
#endif
            return false;
        }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        int indice = idioma == TRADU.IdiomaIngles ? 1
            : idioma == TRADU.IdiomaPortugues ? 2
            : idioma == TRADU.IdiomaChinoSimplificado ? 3
            : 0;
        linea = textos[indice];
        return true;
    }

    // Para clasificar la entrada como "Camino" en la Bitacora (filtros y negrita), en cualquier idioma.
    public static bool EsLineaDeLlegada(string texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return false;
        }

        if (todasLasLineas == null)
        {
            todasLasLineas = new HashSet<string>();
            foreach (string[] textos in lineas.Values)
            {
                for (int i = 0; i < textos.Length; i++)
                {
                    todasLasLineas.Add(textos[i]);
                }
            }
        }

        return todasLasLineas.Contains(texto.Trim());
    }
}
