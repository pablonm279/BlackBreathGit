using System;
using System.Collections.Generic;
using System.IO;

public enum BanterCampaniaDisparador
{
    IdleNodo,
    PocosSuministros,
    Sobrecarga,
    Cansancio,
    ViajeEsperanzaAlta,
    ViajeActividad,
    ViajeEsperanzaBaja,
    EmboscadaRevelada,
    AtajoSubterraneoRevelado,
    SantuarioPurificadoraRevelado,
    AsentamientoRevelado,
    LlegadaAsentamiento,
    Descanso,
    CuradoCompleto,
    AlientoNegroDistanciaCero,
    Funeral
}

public sealed class BanterLineaCampaniaLocal
{
    public string Id { get; }
    public BanterCampaniaDisparador Disparador { get; }
    public int IdActividad { get; }
    public string Espanol { get; }
    public string Ingles { get; }
    public string Portugues { get; }
    public string Chino { get; }

    public BanterLineaCampaniaLocal(
        string id,
        BanterCampaniaDisparador disparador,
        int idActividad,
        string espanol,
        string ingles,
        string portugues,
        string chino = null)
    {
        Id = id;
        Disparador = disparador;
        IdActividad = idActividad;
        Espanol = espanol;
        Ingles = ingles;
        Portugues = portugues;
        Chino = chino;
    }

    public string ObtenerTextoActual()
    {
        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        if (idioma == TRADU.IdiomaChinoSimplificado)
        {
            if (!string.IsNullOrWhiteSpace(Chino))
            {
                return Chino;
            }
            return !string.IsNullOrWhiteSpace(Ingles) ? Ingles : Espanol;
        }
        if (idioma == TRADU.IdiomaIngles && !string.IsNullOrWhiteSpace(Ingles))
        {
            return Ingles;
        }
        if (idioma == TRADU.IdiomaPortugues && !string.IsNullOrWhiteSpace(Portugues))
        {
            return Portugues;
        }
        return Espanol;
    }
}

public static class BanterContenidoCampania
{
    private static readonly Dictionary<int, List<BanterLineaCampaniaLocal>> LineasPorClase =
        new Dictionary<int, List<BanterLineaCampaniaLocal>>();
    private static readonly Dictionary<int, List<BanterLineaCampaniaLocal>> LineasPorActividad =
        new Dictionary<int, List<BanterLineaCampaniaLocal>>();

    static BanterContenidoCampania()
    {
        RegistrarClase(0, ContenidoGenerico);
        RegistrarClase(1, ContenidoCaballero);
        RegistrarClase(2, ContenidoExplorador);
        RegistrarClase(3, ContenidoPurificadora);
        RegistrarClase(4, ContenidoAcechador);
        RegistrarClase(5, ContenidoCanalizador);
        RegistrarClase(6, ContenidoDuelista);
        RegistrarClase(7, ContenidoAlabardero);
        RegistrarActividades(ContenidoActividades);
    }

    public static IReadOnlyList<BanterLineaCampaniaLocal> ObtenerLineas(
        int idClase,
        BanterCampaniaDisparador disparador)
    {
        if (!LineasPorClase.TryGetValue(idClase, out List<BanterLineaCampaniaLocal> lineas))
        {
            return Array.Empty<BanterLineaCampaniaLocal>();
        }

        return lineas.FindAll(linea => linea != null && linea.Disparador == disparador);
    }

    public static IReadOnlyList<BanterLineaCampaniaLocal> ObtenerLineasActividad(int idActividad)
    {
        return LineasPorActividad.TryGetValue(idActividad, out List<BanterLineaCampaniaLocal> lineas)
            ? lineas
            : Array.Empty<BanterLineaCampaniaLocal>();
    }

    private static void RegistrarClase(int idClase, string contenido)
    {
        List<BanterLineaCampaniaLocal> lineas = new List<BanterLineaCampaniaLocal>();
        using StringReader lector = new StringReader(contenido);
        string fila;
        while ((fila = lector.ReadLine()) != null)
        {
            fila = fila.Trim();
            if (string.IsNullOrWhiteSpace(fila))
            {
                continue;
            }

            string[] campos = fila.Split('|');
            if ((campos.Length != 5 && campos.Length != 6)
                || !Enum.TryParse(campos[1], out BanterCampaniaDisparador disparador))
            {
                throw new InvalidOperationException("Contenido de banter de campaña inválido: " + fila);
            }

            lineas.Add(new BanterLineaCampaniaLocal(
                campos[0],
                disparador,
                0,
                campos[2],
                campos[3],
                campos[4],
                campos.Length == 6 ? campos[5] : null));
        }

        LineasPorClase[idClase] = lineas;
    }

    private static void RegistrarActividades(string contenido)
    {
        using StringReader lector = new StringReader(contenido);
        string fila;
        while ((fila = lector.ReadLine()) != null)
        {
            fila = fila.Trim();
            if (string.IsNullOrWhiteSpace(fila))
            {
                continue;
            }

            string[] campos = fila.Split('|');
            if ((campos.Length != 5 && campos.Length != 6) || !int.TryParse(campos[1], out int idActividad))
            {
                throw new InvalidOperationException("Contenido de actividad de banter inválido: " + fila);
            }

            if (!LineasPorActividad.TryGetValue(idActividad, out List<BanterLineaCampaniaLocal> lineas))
            {
                lineas = new List<BanterLineaCampaniaLocal>();
                LineasPorActividad.Add(idActividad, lineas);
            }

            lineas.Add(new BanterLineaCampaniaLocal(
                campos[0],
                BanterCampaniaDisparador.ViajeActividad,
                idActividad,
                campos[2],
                campos[3],
                campos[4],
                campos.Length == 6 ? campos[5] : null));
        }
    }

    private const string ContenidoGenerico = @"
cam_gen_ata_01|AtajoSubterraneoRevelado|Un atajo subterráneo. No sabremos qué hay al otro lado hasta cruzarlo.|An underground passage. We will not know what lies beyond until we cross it.|Uma passagem subterrânea. Só saberemos o que há do outro lado quando atravessarmos.|一条地下近道。不穿过去，就不知道那头是什么。
cam_gen_ata_02|AtajoSubterraneoRevelado|¿Cuánto camino nos ahorramos si salimos enteros de ahí?|How much time do we save if we get out of there in one piece?|Se sairmos inteiros desse túnel, quanto tempo vamos poupar?|要是能囫囵出来，这条路能省多少时间？
";

    private const string ContenidoCaballero = @"
cam_cab_idle_01|IdleNodo|Ya hemos descansado suficiente. Movámonos.|We have rested long enough. Let us move.|Já descansamos o suficiente. Vamos seguir.|我们已经休息够了，动身吧。
cam_cab_idle_02|IdleNodo|En cuanto den la orden, pongo la columna en marcha.|Give the word and I'll get the column moving.|É só dar a ordem que eu ponho a coluna em marcha.|只等一声令下，我就带队出发。
cam_cab_sum_01|PocosSuministros|Queda poca comida. Cuenten las raciones antes de repartirlas.|Food's running low. Count the rations before you hand them out.|Resta pouca comida. Contem as rações antes de distribuí-las.|口粮不多了。先清点，再分发。
cam_cab_sum_02|PocosSuministros|No podemos marchar solo con valor.|We cannot march on courage alone.|Não podemos marchar apenas com coragem.|光靠勇气，行军不了多远。
cam_cab_sob_01|Sobrecarga|Revisen los carros. Hay que aligerar la carga.|Check the wagons. We need to lighten the load.|Confiram as carroças. Temos que aliviar a carga.|检查一下车辆。得卸些东西了。
cam_cab_sob_02|Sobrecarga|Los bueyes apenas pueden tirar. ¿Qué podemos dejar aquí?|The oxen can barely pull. What can we leave behind?|Os bois mal conseguem puxar. O que podemos deixar aqui?|牛都快拉不动了。哪些东西能留下？
cam_cab_can_01|Cansancio|Acorten el paso. Que nadie se quede atrás.|Shorten your stride. Keep everyone together.|Diminuam o passo. Que ninguém fique para trás.|放慢脚步，别让人掉队。
cam_cab_can_02|Cansancio|Me pesa hasta el escudo. Busquemos dónde acampar.|Even my shield feels heavy. Let's find a place to camp.|Até o escudo está pesando. Vamos achar um lugar para acampar.|连盾都快举不动了。找地方扎营吧。
cam_cab_alt_01|ViajeEsperanzaAlta|Serria está más cerca con cada paso.|Serria draws closer with every step.|Serria se aproxima a cada passo.|每走一步，塞里亚都更近了。
cam_cab_alt_02|ViajeEsperanzaAlta|¿Oyen cómo cantan los de atrás? Ya era hora.|Hear them singing at the back? It's been a while.|Estão ouvindo o pessoal lá atrás cantar? Já fazia tempo.|听见后面的人唱歌了吗？好久没听到了。
cam_cab_baj_01|ViajeEsperanzaBaja|Los de atrás flaquean. Voy a marchar con ellos.|The rear is struggling. I'll march with them.|O pessoal lá atrás está desanimando. Vou marchar com eles.|后面的人快撑不住了。我去陪他们走。
cam_cab_baj_02|ViajeEsperanzaBaja|Alcen la cabeza. El camino es largo.|Raise your heads. The road is long.|Ergam a cabeça. A estrada é longa.|抬起头来，前路还长。
cam_cab_emb_01|EmboscadaRevelada|Algo se mueve junto al camino. Cierren filas.|Movement by the road. Close ranks.|Tem movimento à beira da estrada. Fechem as fileiras.|路边有动静。靠拢！
cam_cab_emb_02|EmboscadaRevelada|Preparen el acero. Ese camino es una trampa.|Ready your steel. That road is trapped.|Preparem o aço. Aquela estrada é uma armadilha.|亮出兵刃，那条路有埋伏。
cam_cab_ase_01|AsentamientoRevelado|Hay un asentamiento cerca... por este camino.|A settlement is near... down this road.|Há um assentamento perto... por esta estrada.|附近有个定居点……就在这条路上。
cam_cab_ase_02|AsentamientoRevelado|Una aldea adelante. Corramos la voz.|A village ahead. Let us spread the news.|Uma aldeia adiante. Vamos espalhar a notícia.|前方有个村庄，把消息传下去。
cam_cab_lle_01|LlegadaAsentamiento|Muros y un techo. Aseguren el perímetro antes de bajar la guardia.|Walls and a roof. Secure the perimeter before lowering your guard.|Muros e um teto. Protejam o perímetro antes de baixar a guarda.|城墙与屋顶，放松警惕前先确保周边安全。
cam_cab_des_01|Descanso|Descansen bien. Mañana marchamos.|Rest well. Tomorrow we march.|Descansem bem. Amanhã marchamos.|好好休息，明日启程。
cam_cab_des_02|Descanso|Hoy no marchamos. ¡Recupérense!|Today we do not march. Recover!|Hoje não marchamos. Recuperem-se!|今天不必赶路，养精蓄锐！
cam_cab_cur_01|CuradoCompleto|Ya puedo volver a la primera fila.|I'm ready to take my place up front again.|Já posso voltar para a primeira fila.|我又能站到前排了。
cam_cab_cur_02|CuradoCompleto|Ya no me duele al levantar el brazo.|I can lift my arm again without it hurting.|Já consigo levantar o braço sem sentir dor.|胳膊抬起来已经不疼了。
cam_cab_ali_01|AlientoNegroDistanciaCero|El Aliento Negro nos alcanzó. Si flaqueamos ahora, no quedará nadie a quien proteger.|The Black Breath has caught us. If we falter now, there will be no one left to protect.|O Hálito Negro nos alcançou. Se fraquejarmos agora, não restará ninguém para proteger.|黑息追上我们了。此刻若退缩，便再无人可护。
cam_cab_fun_01|Funeral|Cayó cumpliendo su juramento. Que su nombre no se pierda en el camino.|They fell keeping their oath. Let their name not be lost upon the road.|Tombou cumprindo seu juramento. Que seu nome não se perca no caminho.|其至死恪守誓言。愿其名不被遗落在路途之中。
cam_cab_fun_02|Funeral|Descansa, compañero. Yo mantendré la línea por ti.|Rest, comrade. I will hold the line for you.|Descanse, companheiro. Eu manterei a linha por você.|安息吧，战友。我会替你守住阵线。
";

    private const string ContenidoExplorador = @"
cam_exp_idle_01|IdleNodo|Quedarnos quietos nos vuelve un blanco fácil.|Standing still makes us an easy target.|Ficar parados nos torna um alvo fácil.|站着不动，只会让我们变成活靶子。
cam_exp_idle_02|IdleNodo|Si nos quedamos, al menos montemos guardia.|If we are staying, at least set a watch.|Se vamos ficar, pelo menos montemos guarda.|既然要留下，至少派人放哨。
cam_exp_sum_01|PocosSuministros|Quedan pocos suministros.|Supplies are low.|Os suprimentos estão baixos.|补给不多了。
cam_exp_sum_02|PocosSuministros|Revisé los sacos. Queda menos de lo que creía.|I checked the sacks. There's less left than I thought.|Conferi os sacos. Tem menos do que eu pensava.|我看过粮袋了。剩下的比我想的还少。
cam_exp_sob_01|Sobrecarga|Miren las huellas de las ruedas. Llevamos demasiado peso.|Look how deep those ruts are. We're carrying too much.|Olhem a fundura dessas marcas de roda. É peso demais.|瞧这车辙有多深。咱们带的东西太重了。
cam_exp_sob_02|Sobrecarga|Demasiado peso. Dejen algo.|Too much weight. Drop something.|Peso demais. Larguem alguma coisa.|东西太重了，扔掉点吧。
cam_exp_can_01|Cansancio|Ya hay gente que tropieza en terreno llano. Paremos.|People are stumbling on level ground. Let's stop.|Já tem gente tropeçando em chão plano. Vamos parar.|走平地都有人绊脚了。歇歇吧。
cam_exp_can_02|Cansancio|Desde atrás se oye cómo arrastran los pies.|You can hear them dragging their feet at the back.|Dá pra ouvir o pessoal lá atrás arrastando os pés.|听，后面的人都拖着脚走了。
cam_exp_alt_01|ViajeEsperanzaAlta|Hoy cuesta seguirles el paso. Buena señal.|I can barely keep up with them today. Good sign.|Hoje está difícil acompanhar o passo deles. Bom sinal.|今天我都快跟不上他们了。好兆头。
cam_exp_alt_02|ViajeEsperanzaAlta|El camino ya no se ve tan mal.|The road ahead does not look so bad.|A estrada à frente não parece tão ruim.|前面的路看起来没那么糟了。
cam_exp_baj_01|ViajeEsperanzaBaja|Están perdiendo la esperanza. Necesitamos buenas noticias.|They are losing hope. We need good news.|Estão perdendo a esperança. Precisamos de boas notícias.|他们在失去希望，我们需要好消息。
cam_exp_baj_02|ViajeEsperanzaBaja|Antes me preguntaban cuánto faltaba. Ya ni eso.|They used to ask how much farther. Now they don't even ask.|Antes perguntavam quanto faltava. Agora nem isso.|以前他们总问还有多远。现在连问都不问了。
cam_exp_emb_01|EmboscadaRevelada|Las huellas salen del camino y se pierden ahí. Nos esperan.|The tracks leave the road right there. They're waiting for us.|As pegadas saem da estrada bem ali. Estão à nossa espera.|脚印到那儿就拐下了路。有人在等咱们。
cam_exp_emb_02|EmboscadaRevelada|Mejor no entrar de frente en esa trampa.|Best not walk straight into that trap.|Melhor não entrar de frente nessa armadilha.|最好别一头闯进那个陷阱。
cam_exp_ase_01|AsentamientoRevelado|Hay un asentamiento cerca. Comida y refugio.|A settlement is close. Food and shelter.|Há um assentamento perto. Comida e abrigo.|附近有个定居点，有吃的有地方住。
cam_exp_ase_02|AsentamientoRevelado|Huellas de carretas. Hay un asentamiento cerca.|Wagon tracks. A settlement is near.|Rastros de carroças. Há um assentamento perto.|有车辙，附近有个定居点。
cam_exp_lle_01|LlegadaAsentamiento|Por fin un lugar con comida, camas y gente que conoce estos caminos.|At last, a place with food, beds, and people who know these roads.|Enfim, um lugar com comida, camas e gente que conhece estes caminhos.|终于有地方吃饭睡觉，还有熟悉这些路的人。
cam_exp_des_01|Descanso|Por fin. Hora de descansar.|Finally. Time to rest.|Finalmente. Hora de descansar.|终于到了，该休息了。
cam_exp_des_02|Descanso|Primero revisemos el perímetro. Después descansamos.|Check the perimeter first. Then we rest.|Primeiro, verifiquem o perímetro. Depois descansamos.|先查看一下周边，再休息。
cam_exp_cur_01|CuradoCompleto|Mis heridas cerraron.|My wounds have closed.|Minhas feridas fecharam.|伤口愈合了。
cam_exp_cur_02|CuradoCompleto|Puedo caminar sin cojear. Voy a ver qué hay más adelante.|I can walk without limping. I'll scout ahead.|Já consigo andar sem mancar. Vou dar uma olhada lá na frente.|走路不跛了。我去前面看看。
cam_exp_ali_01|AlientoNegroDistanciaCero|Ya está sobre nosotros. El aire huele a podredumbre... y no veo una ruta limpia.|It is upon us. The air reeks of rot... and I see no clear route.|Já está sobre nós. O ar fede a podridão... e não vejo uma rota segura.|已经追上我们了，空气里全是腐臭……我看不到干净的路。
cam_exp_fun_01|Funeral|Marqué su tumba en el mapa. Por si algún día volvemos.|I marked their grave on the map. In case we ever come back.|Marquei o túmulo no mapa. Caso um dia a gente volte.|我在地图上标出了墓的位置。万一哪天我们还会回来。
cam_exp_fun_02|Funeral|Me prometí no volver la vista al pasar la tumba. No pude.|I promised myself I wouldn't look back at the grave. I did.|Prometi que não ia olhar pra trás ao passar pela sepultura. Não consegui.|走过墓旁时，我说好不回头的。还是回头了。
";

    private const string ContenidoPurificadora = @"
cam_pur_idle_01|IdleNodo|¿Ya recuperaron el aliento? Sigamos.|Caught your breath? Let's go on.|Já recuperaram o fôlego? Vamos seguir.|缓过气来了吗？咱们走吧。
cam_pur_idle_02|IdleNodo|Luz, muéstranos por dónde seguir.|Light, show us the way forward.|Luz, mostra-nos o caminho.|圣光啊，请为我们指路。
cam_pur_sum_01|PocosSuministros|Nuestra gente necesitará más suministros.|Our people will need more supplies.|Nosso povo precisará de mais suprimentos.|我们的人还需要更多补给。
cam_pur_sum_02|PocosSuministros|Partan mi ración. Hay quienes tienen más hambre que yo.|Split my share. Others need it more than I do.|Dividam a minha parte. Tem gente com mais fome do que eu.|把我那份分了吧。有人比我更饿。
cam_pur_sob_01|Sobrecarga|Les exigimos demasiado a los bueyes.|We ask too much of the oxen.|Exigimos demais dos bois.|我们对牛群的要求太过分了。
cam_pur_sob_02|Sobrecarga|Miren a esos pobres animales. ¿Hace falta llevarlo todo?|Look at those poor beasts. Do we need all of it?|Olhem os coitados dos bois. Precisamos levar tudo isso?|瞧瞧这些可怜的牛。真得全带上吗？
cam_pur_can_01|Cansancio|Incluso los fieles deben descansar. Estamos agotados.|Even the faithful must rest. We are spent.|Até os fiéis precisam descansar. Estamos esgotados.|即便虔诚之人也需要休息，我们已经精疲力尽。
cam_pur_can_02|Cansancio|Les tiembla el pulso. Por piedad, dejémoslos descansar.|Their hands are shaking. Please, let them rest.|As mãos deles estão tremendo. Por piedade, vamos deixá-los descansar.|他们的手都在抖。行行好，让他们歇歇吧。
cam_pur_alt_01|ViajeEsperanzaAlta|Hoy me acompañaron en la plegaria hasta los más pequeños.|Even the little ones joined me in prayer today.|Hoje até os pequenos rezaram comigo.|今天连孩子们也跟着我祈祷了。
cam_pur_alt_02|ViajeEsperanzaAlta|La Luz brilla en cada uno de nosotros.|The Light shines in every one of us.|A Luz brilha em cada um de nós.|光照耀着我们每一个人。
cam_pur_baj_01|ViajeEsperanzaBaja|La oscuridad pesa sobre ellos.|The darkness weighs on them.|A escuridão pesa sobre eles.|黑暗正压在他们心头。
cam_pur_baj_02|ViajeEsperanzaBaja|Cada noche somos menos los que rezamos.|Fewer of us gather to pray each night.|A cada noite, menos gente vem rezar.|每晚来祈祷的人都在减少。
cam_pur_emb_01|EmboscadaRevelada|Esperen. Hay alguien ahí delante, en la oscuridad.|Wait. There's someone up ahead in the dark.|Esperem. Tem alguém ali na frente, no escuro.|等等。前面暗处有人。
cam_pur_emb_02|EmboscadaRevelada|Hay enemigos ocultos en ese camino.|Enemies hide along that road.|Inimigos se escondem naquela estrada.|那条路上藏着敌人。
cam_pur_san_01|SantuarioPurificadoraRevelado|¡Un altar! Deberíamos ir allí...|An altar! We should travel there...|Um altar! Deveríamos ir até lá...|一座祭坛！我们该去那里……
cam_pur_san_02|SantuarioPurificadoraRevelado|Uno de nuestros altares. Debemos acercarnos.|One of our altars. We should approach.|Um de nossos altares. Devemos nos aproximar.|那是我们的祭坛之一，该靠近看看。
cam_pur_ase_01|AsentamientoRevelado|¡Hay una pequeña aldea cerca, por aquí!|A small village is close, this way!|Há uma pequena aldeia perto, por aqui!|这边有个小村庄，就在附近！
cam_pur_ase_02|AsentamientoRevelado|Un asentamiento. La Luz lo ha preservado.|A settlement. The Light has preserved it.|Um assentamento. A Luz o preservou.|一处定居点，是光保全了它。
cam_pur_lle_01|LlegadaAsentamiento|Que la Luz ampare este lugar. Ayudemos a quienes aún resisten.|May the Light shelter this place. Let us help those who still endure.|Que a Luz proteja este lugar. Vamos ajudar aqueles que ainda resistem.|愿光庇护此地，帮帮那些仍在坚持的人吧。
cam_pur_des_01|Descanso|Descansen. Que la Luz custodie sus sueños.|Rest now. May the Light guard your dreams.|Descansem. Que a Luz guarde seus sonhos.|休息吧，愿光守护你们的梦。
cam_pur_des_02|Descanso|Dejen sus cargas. Están a salvo.|Lay down your burdens. You are safe.|Deixem seus fardos. Vocês estão seguros.|放下重担，你们很安全。
cam_pur_cur_01|CuradoCompleto|Gracias a la Luz, ya puedo tenerme en pie.|Thanks be to the Light. I can stand again.|Graças à Luz, já consigo ficar de pé.|感谢圣光，我又能站起来了。
cam_pur_cur_02|CuradoCompleto|Mis heridas desaparecieron. Doy gracias.|My wounds are gone. I give thanks.|Minhas feridas se foram. Dou graças.|伤口都消失了，我心怀感激。
cam_pur_ali_01|AlientoNegroDistanciaCero|Nos alcanzó el Aliento. Apenas siento la Luz.|The Breath has caught us. I can barely feel the Light.|O Respiro nos alcançou. Mal consigo sentir a Luz.|黑息追上来了。我几乎感受不到圣光了。
cam_pur_fun_01|Funeral|Que la Luz le guíe donde nuestros pasos ya no alcanzan.|May the Light guide them where our steps can no longer reach.|Que a Luz guie seu caminho onde nossos passos já não alcançam.|愿光指引其前往我们脚步无法抵达之处。
cam_pur_fun_02|Funeral|Encendí una vela por su alma. Arderá hasta el alba.|I lit a candle for their soul. It will burn until dawn.|Acendi uma vela por sua alma. Ela arderá até o amanhecer.|我为其灵魂点了一支蜡烛，它会燃到黎明。
";

    private const string ContenidoAcechador = @"
cam_ace_idle_01|IdleNodo|La vacilación huele a miedo.|Hesitation smells like fear.|Hesitação tem cheiro de medo.|犹豫的气味，就是恐惧的气味。
cam_ace_idle_02|IdleNodo|Si seguimos aquí, nos van a encontrar.|Stay here much longer and they'll find us.|Se a gente ficar aqui, vão nos achar.|再待下去，他们就找上门了。
cam_ace_sum_01|PocosSuministros|La comida escasea. Estoy guardando algo para mí.|Food is scarce. I am hoarding some for myself.|A comida está escassa. Estou guardando um pouco para mim.|食物不多了，我给自己留了一点。
cam_ace_sum_02|PocosSuministros|¿Ya revisaron el fondo de los sacos? Yo sí.|Checked the bottom of the sacks yet? I have.|Já olharam o fundo dos sacos? Eu já.|粮袋见底了，谁看过？我看过。
cam_ace_sob_01|Sobrecarga|Si nadie sabe qué hay en ese baúl, dejémoslo.|If nobody knows what's in that chest, leave it.|Se ninguém sabe o que tem nesse baú, deixa pra trás.|既然谁也不知道那箱子里装的什么，就扔了吧。
cam_ace_sob_02|Sobrecarga|Esta carga nos hará más lentos.|This burden will slow us.|Essa carga vai nos atrasar.|这负担只会拖慢我们。
cam_ace_can_01|Cansancio|Arrastramos tanto los pies que nos van a oír desde Serria.|Keep dragging your feet like that and they’ll hear us in Serria.|Arrastando os pés assim, vão ouvir a gente lá em Serria.|脚步拖得这么响，塞里亚那边都能听见了。
cam_ace_can_02|Cansancio|Si toca correr ahora, estamos perdidos. Paremos.|If we have to run now, we're done for. Let's stop.|Se tiver que correr agora, já era. Vamos parar.|现在要是得跑，咱们就完了。歇会儿吧。
cam_ace_alt_01|ViajeEsperanzaAlta|La confianza tiene sus usos.|Confidence has its uses.|A confiança tem sua utilidade.|信心，总有它的用处。
cam_ace_alt_02|ViajeEsperanzaAlta|Al fin dejaron de mirar atrás cada dos pasos.|At last they've stopped looking back every other step.|Até que enfim pararam de olhar pra trás a cada dois passos.|他们总算不再走两步就回头了。
cam_ace_baj_01|ViajeEsperanzaBaja|Ya oí a varios hablar de volverse.|I've heard a few of them talking about turning back.|Já ouvi uns quantos falando em voltar.|我听见好几个人商量着要往回走。
cam_ace_baj_02|ViajeEsperanzaBaja|Ya marchan como fantasmas.|They already march like ghosts.|Já marcham como fantasmas.|他们走路的样子已经像幽灵了。
cam_ace_emb_01|EmboscadaRevelada|Ese camino nos lleva a una trampa...|That road leads us into a trap...|Aquela estrada nos leva a uma armadilha...|那条路会把我们带进陷阱……
cam_ace_emb_02|EmboscadaRevelada|Hay cazadores esperando adelante.|Hunters are waiting ahead.|Há caçadores esperando adiante.|前面有猎手在等着。
cam_ace_ase_01|AsentamientoRevelado|Este camino de piedra lleva a una aldea...|This stone road leads to a village...|Esta estrada de pedra leva a uma aldeia...|这条石路通向一个村庄……
cam_ace_ase_02|AsentamientoRevelado|Muros, gente, secretos.|Walls, people, secrets.|Muros, gente, segredos.|城墙、人群、秘密。
cam_ace_lle_01|LlegadaAsentamiento|Demasiadas puertas cerradas y ojos curiosos. Vigilen sus pertenencias.|Too many closed doors and curious eyes. Watch your belongings.|Portas fechadas e olhos curiosos demais. Vigiem seus pertences.|太多紧闭的门和好奇的眼睛，看好自己的东西。
cam_ace_des_01|Descanso|Duerman si quieren. Yo no me fío de este sitio.|Sleep if you like. I don't trust this place.|Durmam se quiserem. Não confio neste lugar.|你们想睡就睡吧。这地方我信不过。
cam_ace_des_02|Descanso|Yo hago la primera guardia.|I'll take first watch.|Eu fico com o primeiro turno de guarda.|头一班岗我来站。
cam_ace_cur_01|CuradoCompleto|Mis heridas cerraron. Bien.|My wounds have closed. Good.|Minhas feridas fecharam. Ótimo.|伤口愈合了，很好。
cam_ace_cur_02|CuradoCompleto|Estoy recuperado y listo para pelear.|I am recovered and ready to fight.|Estou recuperado e pronto para lutar.|我已经恢复了，准备好战斗。
cam_ace_ali_01|AlientoNegroDistanciaCero|Nos alcanzó el Aliento. En esta niebla, la presa somos nosotros.|The Breath caught up. In this fog, we're the prey.|O Respiro nos alcançou. Nessa névoa, a presa é a gente.|黑息追上来了。在这雾里，咱们才是猎物。
cam_ace_fun_01|Funeral|No lloro. Pero tampoco olvido quién lo hizo.|I do not weep. But I do not forget who did this.|Não choro. Mas também não esqueço quem fez isso.|我不会哭。但我也不会忘记是谁干的。
cam_ace_fun_02|Funeral|Ceremonias... Los muertos no las oyen. Aun así, me quedo.|Ceremonies... The dead do not hear them. Still, I stay.|Cerimônias... Os mortos não as ouvem. Mesmo assim, eu fico.|仪式……死者听不见。不过，我还是留下了。
";

    private const string ContenidoCanalizador = @"
cam_can_idle_01|IdleNodo|El camino no se elegirá solo.|The path will not choose itself.|O caminho não vai se escolher sozinho.|路不会自己选好。
cam_can_idle_02|IdleNodo|¿Cuánto más vamos a tardar en elegir una ruta?|How much longer do we need to pick a route?|Quanto tempo ainda vamos levar para escolher uma rota?|选条路还要花多久？
cam_can_sum_01|PocosSuministros|A este ritmo, la comida se acaba antes de llegar a Serria.|At this rate we'll run out of food before we reach Serria.|Nesse ritmo, a comida acaba antes de chegarmos a Serria.|照这么吃下去，没到塞里亚就得断粮。
cam_can_sum_02|PocosSuministros|Volví a hacer las cuentas. Sigue faltando comida.|I ran the numbers again. We're still short of food.|Refiz as contas. Ainda falta comida.|我又算了一遍。口粮还是不够。
cam_can_sob_01|Sobrecarga|Hice la suma dos veces. Sobra carga.|I added it up twice. We're over the limit.|Somei duas vezes. Passamos do limite de peso.|算了两遍，还是超重。
cam_can_sob_02|Sobrecarga|Más carga, menos velocidad. ¿Qué parte se me escapa?|More weight, less speed. What am I missing?|Mais peso, menos velocidade. O que foi que eu não entendi?|东西越重，走得越慢。难道我算错了？
cam_can_can_01|Cansancio|Perdí la cuenta de los pasos. Dos veces.|I've lost count of my steps. Twice.|Perdi a conta dos passos. Duas vezes.|我数着步子走，已经数乱两次了。
cam_can_can_02|Cansancio|Acabo de leer el mismo renglón tres veces. Necesito dormir.|I've read the same line three times. I need sleep.|Acabei de ler a mesma linha três vezes. Preciso dormir.|同一行字我读了三遍。该睡了。
cam_can_alt_01|ViajeEsperanzaAlta|A este paso, llegaremos antes de lo que calculé.|At this pace, we'll arrive ahead of my estimate.|Nesse ritmo, vamos chegar antes do que calculei.|照这脚程，能比我算的早到。
cam_can_alt_02|ViajeEsperanzaAlta|Hoy nadie me pidió que calculara cuánto falta.|Nobody's asked me to work out how far we have left today.|Hoje ninguém me pediu para calcular quanto falta.|今天倒没人让我算还剩多远。
cam_can_baj_01|ViajeEsperanzaBaja|Ya me preguntaron tres veces si de verdad existe el puerto.|That's the third time I've been asked if the port really exists.|Já me perguntaram três vezes se o porto existe mesmo.|那座港口到底存不存在？这话我已经听了三遍。
cam_can_baj_02|ViajeEsperanzaBaja|El miedo distorsiona el juicio de la caravana.|Fear is distorting the caravan's judgment.|O medo está distorcendo o julgamento da caravana.|恐惧正在扭曲车队的判断。
cam_can_emb_01|EmboscadaRevelada|La energía adelante... algo anda mal.|The energy ahead... something is wrong.|A energia adiante... algo está errado.|前方的能量……有些不对劲。
cam_can_emb_02|EmboscadaRevelada|Hay algo ahí delante que no consigo localizar.|There's something up ahead. I can't pinpoint it.|Tem algo lá na frente. Não consigo localizar.|前面有东西。我定不准方位。
cam_can_ase_01|AsentamientoRevelado|Este camino lleva a una zona poblada.|This road leads to a populated area.|Esta estrada leva a uma área povoada.|这条路通向一片有人居住的区域。
cam_can_ase_02|AsentamientoRevelado|Un poblado. Tal vez tengan un mapa más reciente.|A settlement. Perhaps they have a more recent map.|Um povoado. Talvez tenham um mapa mais recente.|有个村子。也许能找到新些的地图。
cam_can_lle_01|LlegadaAsentamiento|Curioso. Con tanta gente reunida, hasta las corrientes arcanas cambian.|Curious. Gather enough people in one place and even the arcane currents shift.|Curioso. Com tanta gente reunida, até as correntes arcanas mudam.|有意思。这么多人聚在一起，连奥术流向都变了。
cam_can_des_01|Descanso|Al fin. Necesito silencio para meditar.|At last. I need silence to meditate.|Enfim. Preciso de silêncio para meditar.|终于，我需要安静来冥想。
cam_can_des_02|Descanso|El cuerpo descansa. La mente no.|The body rests. The mind does not.|O corpo descansa. A mente não.|身体在休息，思维却没有。
cam_can_cur_01|CuradoCompleto|Ya no me tiembla la mano. Puedo volver a trazar sellos.|My hand's steady again. I can draw seals now.|Minha mão parou de tremer. Já posso traçar selos de novo.|手不抖了。又能画法印了。
cam_can_cur_02|CuradoCompleto|El dolor cedió. Por fin puedo concentrarme.|The pain's gone. I can finally concentrate.|A dor passou. Finalmente consigo me concentrar.|不疼了。总算能静下心了。
cam_can_ali_01|AlientoNegroDistanciaCero|Ya no distingo una sola corriente libre del Aliento.|I can't find a single current untouched by the Breath.|Não encontro uma só corrente que o Respiro não tenha atingido.|每一道能量流里都有黑息。
cam_can_fun_01|Funeral|Todavía busco su rastro entre las corrientes. Ya no está.|I still look for a trace of them in the currents. It's gone.|Ainda procuro algum vestígio nas correntes. Não há mais nada.|我还在能量流里寻找那道熟悉的痕迹。已经找不到了。
cam_can_fun_02|Funeral|Calculé mil desenlaces. En ninguno debía caer.|I calculated a thousand outcomes. In none of them were they meant to fall.|Calculei mil desfechos. Em nenhum deveria ter tombado.|我推演过上千种结局，没有一种该让其倒下。
";

    private const string ContenidoDuelista = @"
cam_due_idle_01|IdleNodo|¿Esperamos que el camino se mueva primero?|Are we waiting for the road to move first?|Estamos esperando a estrada se mover primeiro?|我们是在等这条路自己先动吗？
cam_due_idle_02|IdleNodo|¿Le damos otra vuelta al mapa o salimos ya?|Shall we turn the map round again, or are we off?|Vamos virar o mapa mais uma vez ou já podemos partir?|地图还要再转一圈，还是这就走？
cam_due_sum_01|PocosSuministros|Queda poco. Busquemos comida.|We are running low. Let us find food.|Está acabando. Vamos encontrar comida.|快没了，去找点吃的吧。
cam_due_sum_02|PocosSuministros|Me ruge el estómago. ¿Se oye desde el último carro?|Can they hear my stomach growling all the way back at the last wagon?|Será que dá pra ouvir minha barriga roncar lá na última carroça?|我肚子叫得这么响，最后一辆车上也听得见吧？
cam_due_sob_01|Sobrecarga|Estamos equipados para un asedio.|We are packed for a siege.|Estamos equipados para um cerco.|我们这是准备打一场围城战吗。
cam_due_sob_02|Sobrecarga|Uno de estos baúles tendrá que aprender a caminar.|One of these trunks will have to learn to walk.|Um desses baús vai ter que aprender a andar.|总得有个箱子学会自己走路吧。
cam_due_can_01|Cansancio|Puedo seguir caminando. Con gracia es otro asunto.|I can keep walking. Gracefully is another matter.|Posso continuar andando. Com elegância é outra história.|我还能走，但要走得优雅，那是另一回事了。
cam_due_can_02|Cansancio|Estamos exhaustos, amigos. El orgullo no nos cargará.|We are exhausted, friends. Pride will not carry us.|Estamos exaustos, amigos. O orgulho não vai nos carregar.|我们都累坏了，朋友们，骄傲可撑不住我们。
cam_due_alt_01|ViajeEsperanzaAlta|Mírennos, casi alegres.|Look at us, almost cheerful.|Olhem para nós, quase alegres.|瞧瞧我们，都快高兴起来了。
cam_due_alt_02|ViajeEsperanzaAlta|Conserven ese ánimo, amigos.|Keep that spirit, friends.|Mantenham esse ânimo, amigos.|保持这股劲儿，朋友们。
cam_due_baj_01|ViajeEsperanzaBaja|Quédense conmigo, amigos. Un paso a la vez.|Stay with me, friends. One step at a time.|Fiquem comigo, amigos. Um passo de cada vez.|跟紧我，朋友们，一步一步来。
cam_due_baj_02|ViajeEsperanzaBaja|Vengan a mi lado. Les debo el final de una historia.|Walk with me. I owe you the end of a story.|Venham comigo. Ainda devo o fim de uma história a vocês.|来，跟我走。我还欠你们一个故事的结尾呢。
cam_due_emb_01|EmboscadaRevelada|Qué silencio. Apuesto a que hay público escondido.|Awfully quiet. I'll wager we've got an audience in hiding.|Que silêncio. Aposto que temos uma plateia escondida.|真安静。我敢打赌，观众都藏起来了。
cam_due_emb_02|EmboscadaRevelada|Parece que alguien preparó una bienvenida.|Looks like someone prepared a welcome.|Parece que alguém preparou uma recepção.|看来有人给我们准备了欢迎仪式。
cam_due_ase_01|AsentamientoRevelado|¡Un asentamiento! Visitemos la taberna.|A settlement! Let us visit the tavern.|Um assentamento! Vamos visitar a taverna.|一个定居点！去酒馆坐坐吧。
cam_due_ase_02|AsentamientoRevelado|¿Eso es humo de una chimenea? Díganme que hay una posada.|Is that smoke from a chimney? Tell me there's an inn.|Aquilo é fumaça de chaminé? Digam que tem uma estalagem.|那是烟囱冒的烟吗？快告诉我前面有家旅店。
cam_due_lle_01|LlegadaAsentamiento|Techos, cerveza y un público nuevo. Este sitio ya me agrada.|Roofs, ale, and a new audience. I like this place already.|Tetos, cerveja e um público novo. Já gostei deste lugar.|屋顶、麦酒，还有新观众，我已经喜欢这地方了。
cam_due_des_01|Descanso|Duerman un poco, amigos. Se lo ganaron.|Get some sleep, friends. You earned it.|Durmam um pouco, amigos. Vocês mereceram.|睡一觉吧，朋友们，你们应得的。
cam_due_des_02|Descanso|Descansen tranquilos. Nosotros vigilaremos.|Rest easy. We will watch.|Descansem tranquilos. Nós vamos vigiar.|安心休息，我们来放哨。
cam_due_cur_01|CuradoCompleto|¡Me siento mejor!|I am feeling better!|Estou me sentindo melhor!|感觉好多了！
cam_due_cur_02|CuradoCompleto|Otra vez en forma. Ya no se preocupen.|Back in form. Do not worry anymore.|De volta à forma. Não se preocupem mais.|又恢复状态了，别再担心了。
cam_due_ali_01|AlientoNegroDistanciaCero|El Aliento nos pisa los talones... Esta vez, una hoja no bastará.|The Breath is at our heels... This time, a blade will not be enough.|O Hálito está em nossos calcanhares... Desta vez, uma lâmina não será suficiente.|黑息已经贴到我们脚跟了……这次光靠一把剑可不够。
cam_due_fun_01|Funeral|Brindo por ti. Sé que odiarías vernos con estas caras largas.|A toast to you. I know you would hate these long faces.|Um brinde a você. Sei que odiaria ver essas caras tristes.|敬你一杯。我知道你最受不了我们这副愁眉苦脸。
cam_due_fun_02|Funeral|Te guardé un lugar junto al fuego. Por costumbre.|I saved you a spot by the fire. Out of habit.|Guardei um lugar para você perto do fogo. Por costume.|我在火堆旁给你留了个位置。习惯了。
";

    private const string ContenidoAlabardero = @"
cam_ala_idle_01|IdleNodo|Si nadie decide el rumbo, lo decido yo. Como siempre.|If no one picks a heading, I will. As always.|Se ninguém decide o rumo, decido eu. Como sempre.|没人定方向，那就我来定。一如既往。
cam_ala_idle_02|IdleNodo|Este paisaje no merece que me quede quieto tanto rato.|This scenery does not deserve me standing still this long.|Esta paisagem não merece que eu fique parado tanto tempo.|这片风景可不值得我站这么久。
cam_ala_sum_01|PocosSuministros|En casa de mi padre jamás faltó pan. Arreglemos esto.|My father's house never lacked bread. Let us fix this.|Na casa do meu pai nunca faltou pão. Vamos resolver isso.|我父亲家从不缺面包。想办法解决吧。
cam_ala_sum_02|PocosSuministros|Racionar es de plebeyos... pero hoy lo haré con dignidad.|Rationing is for commoners... but today I will do it with dignity.|Racionar é coisa de plebeus... mas hoje farei com dignidade.|节衣缩食是平民的事……但今天我会体面地照做。
cam_ala_sob_01|Sobrecarga|Mis baúles no se tocan. Lo demás, discútanlo.|My trunks stay. Everything else is up for debate.|Meus baús ficam. O resto, discutam.|我的箱子不许动。其他的你们商量。
cam_ala_sob_02|Sobrecarga|Los bueyes me miran como si fuera culpa mía.|The oxen look at me as if it were my fault.|Os bois me olham como se fosse culpa minha.|那些牛看我的眼神，好像都是我的错。
cam_ala_can_01|Cansancio|No estoy cansado. Solo camino con más solemnidad.|I am not tired. I simply walk with more solemnity.|Não estou cansado. Só ando com mais solenidade.|我不累，只是走得更庄重了。
cam_ala_can_02|Cansancio|Hasta mi pluma pide descanso.|Even my feather is begging for rest.|Até minha pluma pede descanso.|连我的羽饰都想歇歇了。
cam_ala_alt_01|ViajeEsperanzaAlta|Esa alegría... se la deben a mi ejemplo, por supuesto.|That cheer... you owe it to my example, of course.|Essa alegria... devem ao meu exemplo, claro.|这份欢乐……当然得归功于我的榜样。
cam_ala_alt_02|ViajeEsperanzaAlta|Así se marcha: frente alta y paso firme.|This is how one marches: head high and steady step.|É assim que se marcha: cabeça erguida e passo firme.|行军就该这样：昂首挺胸，步伐稳健。
cam_ala_baj_01|ViajeEsperanzaBaja|Levanten la vista. Nadie sigue a una caravana cabizbaja.|Eyes up. No one follows a caravan that hangs its head.|Levantem a vista. Ninguém segue uma caravana cabisbaixa.|抬起头。没人会追随一支垂头丧气的车队。
cam_ala_baj_02|ViajeEsperanzaBaja|Si hace falta, pago yo la próxima cena. Pero levanten esas caras.|I'll pay for supper if I must. Just spare me those long faces.|Se for preciso, eu pago o jantar. Mas chega dessas caras compridas.|大不了下顿饭我请。都别苦着脸了。
cam_ala_emb_01|EmboscadaRevelada|Una emboscada adelante. Yo iré primero; alguien tiene que lucirse.|An ambush ahead. I will go first; someone has to shine.|Uma emboscada adiante. Eu vou primeiro; alguém tem que brilhar.|前面有埋伏。我打头阵，总得有人出风头。
cam_ala_emb_02|EmboscadaRevelada|Qué descorteses. Prepararon una recepción y ni siquiera nos avisaron.|How rude. They arranged a reception and didn't even tell us.|Que falta de educação. Prepararam uma recepção e nem nos avisaram.|真失礼。安排了迎宾仪式，竟然不通知我。
cam_ala_ase_01|AsentamientoRevelado|Un asentamiento. Espero que tengan algo digno que servir.|A settlement. I hope they have something worthy to serve.|Um assentamento. Espero que tenham algo digno para servir.|有个定居点。希望他们有拿得出手的东西招待。
cam_ala_ase_02|AsentamientoRevelado|Por fin, gente que apreciará mi presencia.|At last, people who will appreciate my presence.|Finalmente, gente que apreciará minha presença.|终于有懂得欣赏我的人了。
cam_ala_lle_01|LlegadaAsentamiento|Que alguien anuncie mi llegada. Con voz clara, por favor.|Someone announce my arrival. In a clear voice, please.|Alguém anuncie minha chegada. Com voz clara, por favor.|找个人通报我的到来。声音洪亮些。
cam_ala_des_01|Descanso|Descansen. Yo velaré con la elegancia de siempre.|Rest. I will keep watch with my usual elegance.|Descansem. Eu vigio com a elegância de sempre.|休息吧。我会一如既往优雅地守夜。
cam_ala_des_02|Descanso|Un buen descanso merece un buen vino. Lástima.|A good rest deserves a good wine. A pity.|Um bom descanso merece um bom vinho. Que pena.|好好休息该配好酒。可惜了。
cam_ala_cur_01|CuradoCompleto|Como nuevo. Mejor que nuevo, en realidad.|Good as new. Better than new, actually.|Novo em folha. Melhor que novo, na verdade.|焕然一新。其实比新的还好。
cam_ala_cur_02|CuradoCompleto|Ni una marca. Mi retrato sigue a salvo.|Not a mark. My portrait remains safe.|Nem uma marca. Meu retrato continua a salvo.|一点痕迹都没留。我的画像保住了。
cam_ala_ali_01|AlientoNegroDistanciaCero|El Aliento no respeta linajes. Muévanse, ¡ya!|The Breath respects no lineage. Move, now!|O Hálito não respeita linhagens. Andem, já!|黑息可不管什么血统。快走，马上！
cam_ala_fun_01|Funeral|Pagaré la lápida. Que diga que luchó a mi lado.|I will pay for the stone. Let it say they fought at my side.|Pagarei a lápide. Que diga que lutou ao meu lado.|墓碑我来出钱。上面要写：曾与我并肩作战。
cam_ala_fun_02|Funeral|No era de buena cuna... pero tuvo un final noble.|Not of noble birth... but it was a noble end.|Não era de boa família... mas teve um fim nobre.|出身不算高贵……但走得很高贵。
";

    private const string ContenidoActividades = @"
cam_act_01_01|1|Despiértenme cuando el camino empeore.|Wake me when the road gets worse.|Acordem-me quando a estrada piorar.|路况变差时叫醒我。
cam_act_01_02|1|Guardo fuerzas para lo que viene.|I am saving my strength for what comes next.|Estou poupando forças para o que vem a seguir.|我在为接下来的事儿养精蓄锐。
cam_act_02_01|2|Una caravana en marcha no es excusa para no entrenar.|A moving caravan is no excuse to skip training.|Uma caravana em marcha não é desculpa para deixar de treinar.|车队在赶路，也不是不能训练的理由。
cam_act_02_02|2|Un ejercicio más antes de acampar.|One more drill before we make camp.|Mais um exercício antes de acamparmos.|扎营前再练一组。
cam_act_03_01|3|Vigilo el camino. Sigan avanzando.|I am watching the road. Keep moving.|Estou vigiando a estrada. Continuem andando.|我在盯着这条路，你们继续走。
cam_act_03_02|3|La caravana está protegida. Nada se acercará sin que lo note.|The caravan is protected. Nothing gets close unnoticed.|A caravana está protegida. Nada se aproxima sem que eu perceba.|车队很安全，没有什么能靠近而不被我发现。
cam_act_04_01|4|¿Les conté cómo terminó el último asedio?|Did I ever tell you how the last siege ended?|Já contei como terminou o último cerco?|上次围城是怎么收场的，我讲过吗？
cam_act_04_02|4|Otra milla, otro relato de batalla.|Another mile, another tale of battle.|Mais uma milha, mais uma história de batalha.|再走一里，再讲一个战场故事。
cam_act_05_01|5|Una correa floja mata más rápido que un enemigo.|A loose strap kills faster than an enemy.|Uma correia frouxa mata mais rápido que um inimigo.|一根松掉的皮带，比敌人杀得还快。
cam_act_05_02|5|No se muevan. Esta placa necesita trabajo.|Hold steady. This plate needs work.|Fique firme. Esta placa precisa de ajuste.|别动，这块护甲还得修一修。
cam_act_06_01|6|Yo vigilo el camino. Ustedes sigan.|I'll watch the road. Keep moving.|Eu vigio a estrada. Podem seguir.|我盯着前面。你们接着走。
cam_act_06_02|6|Que venga el peligro. Estoy listo.|Let danger come. I am ready.|Que o perigo venha. Estou pronto.|危险尽管来，我已经准备好了。
cam_act_07_01|7|Vi huellas frescas. Quizás comamos bien esta noche.|I saw fresh tracks. We may eat well tonight.|Vi rastros frescos. Talvez comamos bem esta noite.|看到新鲜的脚印，今晚也许能吃顿好的。
cam_act_07_02|7|Sigan. Cazaré cuando caiga la luz.|Keep moving. I will hunt when the light fades.|Continuem. Vou caçar quando a luz cair.|继续走，天黑了我再去打猎。
cam_act_08_01|8|Unas flechas más podrían mantenernos vivos.|A few more arrows may keep us alive.|Mais algumas flechas podem nos manter vivos.|多几支箭，也许能多保住几条命。
cam_act_08_02|8|Astas rectas, puntas afiladas. Sin desperdicio.|Straight shafts, sharp heads. No waste.|Hastes retas, pontas afiadas. Sem desperdício.|箭杆要直，箭头要利，一点都不能浪费。
cam_act_09_01|9|Me adelantaré a explorar el camino.|I will advance to explore the road.|Vou adiantar-me para explorar a estrada.|我先去前面探探路。
cam_act_09_02|9|Exploraré el próximo tramo antes del anochecer.|I will scout the next stretch before dark.|Vou explorar o próximo trecho antes de escurecer.|天黑之前，我会探完下一段路。
cam_act_10_01|10|La oscuridad se acerca. La contendré.|The darkness presses close. I will hold it back.|A escuridão se aproxima. Vou contê-la.|黑暗正在逼近，我来挡住它。
cam_act_10_02|10|Mis ritos protegerán esta caravana.|My rites will shield this caravan.|Meus ritos protegerão esta caravana.|我的仪式会护住这支车队。
cam_act_11_01|11|Permanezcan cerca. Nadie quedará atrás.|Stay near. No one is left behind.|Fiquem perto. Ninguém ficará para trás.|都靠近点，谁都不会掉队。
cam_act_11_02|11|Dame la mano. Vamos a tu paso.|Take my hand. We’ll go at your pace.|Me dê a mão. Vamos no seu ritmo.|把手给我。咱们慢慢走。
cam_act_12_01|12|Los curanderos necesitan ayuda. Tengo tiempo.|The healers need help. I can spare the time.|Os curandeiros precisam de ajuda. Tenho tempo.|治疗师需要帮手，我有的是时间。
cam_act_12_02|12|Tráiganme a los heridos. Trabajaremos juntos.|Bring me the wounded. We work as one.|Tragam os feridos. Trabalharemos juntos.|把伤员带来吧，我们一起处理。
cam_act_13_01|13|Una hoja desafilada es un insulto.|A dull blade is an insult.|Uma lâmina cega é um insulto.|一把不锋利的刀，简直是种侮辱。
cam_act_13_02|13|Que vengan. Mi filo está listo.|Let them come. My edge is ready.|Que venham. Meu fio está pronto.|让他们来吧，我的刀刃已经准备好了。
cam_act_14_01|14|No me verán vigilarlos.|They will not see me watching.|Não vão me ver observando.|他们不会发现我在看。
cam_act_14_02|14|Si algo nos sigue, lo sabré.|If something follows us, I will know.|Se algo nos seguir, eu saberei.|要是有什么在跟踪我们，我会知道。
cam_act_15_01|15|Los mercaderes contribuirán. Por voluntad o por fuerza.|The merchants will contribute. Willingly or otherwise.|Os mercadores vão contribuir. Por vontade ou pela força.|商人们会出份力的，不管是自愿还是被迫。
cam_act_15_02|15|Déjenme las negociaciones.|Leave the negotiations to me.|Deixem as negociações comigo.|谈判的事交给我。
cam_act_16_01|16|Mi poder se acumula. No me distraigan.|My power is gathering. Do not distract me.|Meu poder está se acumulando. Não me distraiam.|我的力量正在汇聚，别打扰我。
cam_act_16_02|16|Cada paso enfoca mejor el patrón.|Every step brings the pattern into focus.|Cada passo deixa o padrão mais nítido.|每一步都让这个法阵更清晰。
cam_act_17_01|17|La carga me obedece mejor que los bueyes.|The load obeys me better than the oxen do.|A carga me obedece melhor que os bois.|这些货物比牛群更听我的话。
cam_act_17_02|17|Sigan avanzando. Yo llevo el peso.|Keep moving. I have the weight.|Continuem andando. Eu cuido do peso.|继续走，重量我来扛。
cam_act_18_01|18|Una línea más y el sello estará completo.|One more line and the ward is complete.|Mais uma linha e o selo estará completo.|再画一笔，这道封印就完成了。
cam_act_18_02|18|Este símbolo podría mantener vivo a uno de ustedes.|This symbol may keep one of you alive.|Este símbolo pode manter um de vocês vivo.|这个符号，也许能救你们中的一个人。
cam_act_19_01|19|Si hay problemas, seré la primera en moverme.|If trouble starts, I will be first to move.|Se houver problemas, serei a primeira a agir.|如果出事，我会第一个行动。
cam_act_19_02|19|Tranquilos, ya estoy pendiente de lo que se mueve.|Easy. I'm watching for movement.|Podem relaxar. Estou de olho em qualquer movimento.|放心，有什么动静我都盯着呢。
cam_act_20_01|20|Una charla acorta el camino.|A little conversation makes the road shorter.|Uma conversa encurta a estrada.|聊聊天，路也会短一些。
cam_act_20_02|20|Vamos, alguien debe tener una buena historia.|Come on, someone must have a good story.|Vamos, alguém deve ter uma boa história.|来吧，总该有人有个好故事。
cam_act_21_01|21|Vengan, amigos. Cuéntenme qué les preocupa.|Come on, friends. Tell me what's troubling you.|Venham, amigos. Contem o que está preocupando vocês.|来，朋友们。说说有什么烦心事。
cam_act_21_02|21|Hoy fue un día duro. ¿Quieren que les haga compañía?|Rough day. Want some company?|O dia foi difícil. Querem companhia?|今天够难熬的。要我陪你们走一段吗？
cam_act_22_01|22|Esta noche come la caravana entera. Invito yo, que quede claro.|Tonight the whole caravan eats. My treat, let that be clear.|Esta noite a caravana inteira come. Eu pago, que fique claro.|今晚全车队都有得吃。我请客，记清楚了。
cam_act_22_02|22|Un banquete en medio del fin del mundo. Qué gesto tan noble el mío.|A banquet at the end of the world. What a noble gesture of mine.|Um banquete no meio do fim do mundo. Que gesto nobre o meu.|末日里办一场宴席。我这举动多高贵啊。
cam_act_23_01|23|Mírenme bien. Así se ve un ganador.|Take a good look. This is what a winner looks like.|Olhem bem pra mim. É assim que se reconhece um vencedor.|好好看看我。赢家就是这副模样。
cam_act_23_02|23|¿Notaron la pluma nueva? Claro que la notaron.|Did you notice the new feather? Of course you did.|Notaram a pluma nova? Claro que notaram.|注意到新羽饰了吗？你们当然注意到了。
cam_act_24_01|24|Tomen. Y recuerden de quién era la bolsa.|Here. And do remember whose purse it came from.|Tomem. E lembrem de quem era a bolsa.|拿着。可别忘了是谁掏的钱。
cam_act_24_02|24|La caridad es una virtud. Sobre todo si se ve.|Charity is a virtue. Especially when it's seen.|A caridade é uma virtude. Sobretudo quando é vista.|慈善是美德。尤其是被人看见的时候。
";
}
