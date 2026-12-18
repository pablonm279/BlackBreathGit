using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static BitacoraTextos;

// Las anotaciones se conservan en libroMejoras, en el idioma del suceso.
// El origen depende del identificador guardado y nunca consume azar de campaña.
internal static class DiarioPersonal
{
    static readonly ConditionalWeakTable<Personaje,List<string>> historias = new();
    internal static IReadOnlyList<string> Notas(Personaje p) => historias.GetOrCreateValue(p);
    internal static List<string> Guardar(Personaje p) => new List<string>(Notas(p));
    internal static void Leer(Personaje p, List<string> notas)
    {
        historias.Remove(p);
        if (notas != null) historias.Add(p, new List<string>(notas));
    }

    internal static void Dibujar(RectTransform hoja, string origen, IReadOnlyList<string> notas,
        float x, float y, float ancho, float alto)
    {
        // El layout consulta la altura preferida de TMP incluso al cambiar la escala global.
        var contenido = LibroUI.Desplegar(hoja, x, y, ancho, alto, alto + 1);
        var scroll = contenido.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);
        scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
        var grupo = contenido.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        grupo.padding = new RectOffset(2, 22, 6, 12);
        grupo.spacing = 16;
        grupo.childControlHeight = grupo.childControlWidth = true;
        grupo.childForceExpandHeight = false;
        var ajuste = contenido.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        ajuste.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        void Parrafo(string texto, bool fecha = false)
        {
            var t = LibroUI.Texto(contenido, texto, 0, 0, ancho - 24, 0, 21, fecha ? LibroUI.Oro : LibroUI.Marfil,
                TMPro.TextAlignmentOptions.TopLeft, multilinea:true);
            t.enableAutoSizing = false;
            t.richText = false;
            t.overflowMode = TMPro.TextOverflowModes.Overflow;
        }
        Parrafo(origen);
        foreach (var nota in notas)
        {
            if (string.IsNullOrWhiteSpace(nota)) continue;
            int corte = nota.IndexOf('\n');
            if (corte > 0) Parrafo(nota.Substring(0, corte), true);
            Parrafo(nota.Substring(corte + 1));
        }
    }

    static uint Semilla(Personaje p)
    {
        uint valor = 17;
        foreach (char c in p.EnsurePersistentId()) valor = unchecked(valor * 31 + c);
        return valor;
    }

    internal static string Origen(Personaje p)
    {
        int indice = (p.IDClase - 1) * 5 + (int)(Semilla(p) % 5);
        string texto = indice switch
        {
            // Caballero
            0 => T("{0} custodiaba el puente de un pueblo de curtidores. Aún lleva la moneda de cobre que le dio el primer viajero que cruzó sin miedo.", "{0} guarded a bridge in a town of tanners. The first traveler to cross without fear paid a copper coin. It still rides in the knight’s pocket.", "{0} guardava a ponte de uma vila de curtidores. Ainda carrega a moeda de cobre que recebeu do primeiro viajante que atravessou sem medo.", "{0}曾在皮匠镇守桥。第一个敢放心过桥的旅人给了这位骑士一枚铜币，至今还随身带着。"),
            1 => T("Cuando el Aliento Negro cubrió las almenas, {0} abrió la poterna sin esperar órdenes. Treinta vecinos le deben la vida. Su señor aún le debe un juicio.", "When the Black Breath covered the battlements, {0} opened the postern without orders. Thirty neighbors owe the knight their lives. The lord still owes the knight a trial.", "Quando o Sopro Negro cobriu as ameias, {0} abriu a porta dos fundos sem ordens. Trinta vizinhos devem a vida a esse gesto. Seu senhor ainda lhe deve um julgamento.", "黑息漫过城垛时，{0}擅自打开了侧门。三十个乡邻因此活了下来，领主却还要审判这位骑士。"),
            2 => T("En las caballerizas del norte, {0} aprendió a calmar caballos antes de montar. Desde entonces reconoce el miedo por la respiración, incluso bajo un yelmo.", "In the northern stables, {0} learned to soothe horses before learning to ride. Even under a helm, fear has a familiar rhythm.", "Nas cavalariças do norte, {0} aprendeu a acalmar cavalos antes de montar. Desde então reconhece o medo pela respiração, mesmo sob um elmo.", "在北方的马厩里，{0}先学会安抚马匹，后来才学会骑马。如今光听呼吸就能察觉头盔下的恐惧。"),
            3 => T("El Aliento alcanzó la capilla a mitad del juramento de {0}. Cada amanecer repite las palabras que el prior no llegó a oír.", "The Breath reached the chapel halfway through the oath. Each dawn {0} repeats the words the prior never heard.", "O Sopro chegou à capela no meio do juramento de {0}. A cada amanhecer repete as palavras que o prior não chegou a ouvir.", "{0}宣誓到一半，黑息就涌进了礼拜堂。每天黎明，这位骑士都要重念一遍院长没能听完的誓词。"),
            4 => T("En la retirada del valle, {0} cedió su montura a dos hermanas. Desde aquel día busca entre los carros una yegua con una sola oreja blanca.", "During the retreat from the valley, {0} gave two sisters a ride to safety on a beloved mare. Ever since, the knight has watched for a single white ear among the wagons.", "Na retirada do vale, {0} cedeu sua montaria a duas irmãs. Desde então procura entre as carroças uma égua com uma só orelha branca.", "撤出山谷时，{0}把坐骑让给了一对姐妹。从那以后，这位骑士总在车队里寻找一匹只有一只白耳朵的母马。"),
            // Explorador
            5 => T("{0} creció en las salinas. Su madre le enseñó a encontrar agua siguiendo el vuelo bajo de las aves al atardecer.", "{0} comes from the salt flats. There, a mother taught a child to find water by following birds flying low at dusk.", "{0} veio das salinas. Sua mãe lhe ensinou a encontrar água seguindo o voo baixo das aves ao entardecer.", "{0}来自盐滩。母亲曾教过这位斥候，黄昏时跟着低飞的鸟群就能找到水源。"),
            6 => T("La mañana del Aliento, {0} volvió con un mapa de tres pasos seguros. Para la noche ya había tachado dos con carbón.", "On the morning the Breath came, {0} returned with a map of three safe passes. By nightfall two bore charcoal crosses.", "Na manhã em que chegou o Sopro, {0} voltou com um mapa de três passagens seguras. Ao anoitecer já havia riscado duas com carvão.", "黑息降临那天清晨，{0}带回一张标着三条安全山路的地图。入夜前，其中两条已被木炭划掉。"),
            7 => T("Antes de guiar caravanas, {0} llevaba cartas entre aldeas de montaña. Guarda una sin abrir por si algún día encuentra al destinatario.", "Before guiding caravans, {0} carried letters between mountain villages. One remains sealed in case its reader ever turns up.", "Antes de guiar caravanas, {0} levava cartas entre aldeias da serra. Guarda uma fechada na esperança de encontrar o destinatário.", "给车队带路之前，{0}在山村间送信。至今还有一封没拆的信，等着交到收信人手里。"),
            8 => T("Cuando el Aliento borró el camino real, {0} condujo a seis familias por un cauce seco. Desde entonces estudia los ríos hasta en tiempos de sequía.", "When the Breath swallowed the king’s road, {0} led six families along a dry riverbed. Even in drought, every river is worth studying.", "Quando o Sopro apagou a estrada real, {0} guiou seis famílias por um leito seco. Desde então estuda os rios mesmo na seca.", "黑息吞没王道后，{0}沿干涸的河床带出了六户人家。从此哪怕大旱，也要仔细察看河道。"),
            9 => T("En el bosque donde creció {0}, cada familia tenía un silbido. A veces, al adelantarse a la caravana, prueba el de su casa y espera.", "In the woods where {0} grew up, each family had a whistle. Sometimes, ahead of the caravan, the old family call still goes out, followed by a long wait.", "Na mata onde {0} cresceu, cada família tinha um assobio. Às vezes, à frente da caravana, repete o de casa e espera.", "在{0}长大的林子里，家家都有独特的口哨声。有时走在车队前面，这位斥候会吹起自家的调子，停下来等一等。"),
            // Purificadora
            10 => T("En la casa de partos del puerto, {0} lavaba sábanas y aprendía plegarias. Aún recuerda el nombre de la primera niña que recibió en sus manos.", "At the harbor birthing house, {0} washed sheets and learned prayers. She still remembers the name of the first girl she delivered.", "Na maternidade do porto, {0} lavava lençóis e aprendia preces. Ainda se lembra do nome da primeira menina que trouxe ao mundo.", "{0}曾在港口的产房洗床单、学祷词。她还记得自己接生的第一个女孩的名字。"),
            11 => T("El Aliento entró en el hospicio al caer la tarde. {0} pasó la noche diciendo en voz alta los nombres de quienes ya no podían hablar.", "The Breath entered the hospice at dusk. {0} spent the night speaking the names of those who could no longer speak.", "O Sopro entrou no abrigo ao anoitecer. {0} passou a noite dizendo em voz alta os nomes de quem já não podia falar.", "黄昏时黑息涌入救济院。整整一夜，{0}都在替那些再也开不了口的人念出他们的名字。"),
            12 => T("A {0} la crió una campanera. Aprendió de ella que un toque lento reúne a los vecinos y que uno apresurado puede vaciar una plaza.", "A bell ringer raised {0}. She taught her that a slow toll gathers neighbors and a frantic peal can empty a square.", "Uma sineira criou {0}. Com ela aprendeu que um toque lento reúne os vizinhos e um repique apressado pode esvaziar uma praça.", "{0}由一位敲钟的妇人养大。她从小就知道，缓慢的钟声能召集乡邻，急促的钟声却能让广场瞬间空无一人。"),
            13 => T("Al huir del Aliento, {0} dejó atrás el relicario del templo para cargar a una anciana. Todavía se pregunta qué habría elegido su maestra.", "Fleeing the Breath, {0} left the temple reliquary behind to carry an old woman. She still wonders what her teacher would have chosen.", "Ao fugir do Sopro, {0} deixou o relicário do templo para carregar uma idosa. Ainda se pergunta o que sua mestra teria escolhido.", "逃离黑息时，{0}放下神殿的圣物匣，背起一位老妇人。她至今仍想知道，换作老师会怎么选。"),
            14 => T("En la abadía de la costa, {0} copiaba libros de difuntos. Dejó la última página en blanco cuando vio oscurecerse el mar.", "At the coastal abbey, {0} copied the rolls of the dead. She left the last page blank when she saw the sea turn black.", "Na abadia do litoral, {0} copiava os registros dos mortos. Deixou a última página em branco ao ver o mar escurecer.", "{0}曾在海边的修道院抄录亡者名册。看见海水变黑的那一刻，她留下了最后一页空白。"),
            // Acechador
            15 => T("En los tejados del puerto, {0} conocía cada ventana que chirriaba. Con lo que ganaba llevando mensajes a escondidas pagó el aprendizaje de su hermano.", "On the harbor rooftops, {0} knew every window that creaked. Secret errands paid for a brother’s apprenticeship.", "Nos telhados do porto, {0} conhecia cada janela que rangia. Com recados secretos pagou o aprendizado do irmão.", "{0}熟悉港口屋顶上每一扇吱呀作响的窗户。替人秘密送信赚来的钱，刚好供弟弟学了门手艺。"),
            16 => T("La noche del Aliento, {0} abrió todas las celdas de la cárcel vieja. Entre los que salieron reconoció al hombre que le había enseñado el oficio.", "The night the Breath came, {0} opened every cell in the old jail. Among those who emerged was the man who had taught the trade.", "Na noite do Sopro, {0} abriu todas as celas da velha prisão. Entre os que saíram reconheceu o homem que lhe ensinara o ofício.", "黑息来袭那晚，{0}打开了旧监狱的每一间牢房。走出来的人里，竟有当年传授手艺的师父。"),
            17 => T("En el barrio de los tintoreros, {0} se ganaba el pan encontrando deudores. Una vez cobró por dejar que uno se perdiera para siempre.", "In the dyers’ quarter, {0} made a living tracing debtors. Once, the pay was for letting one disappear for good.", "No bairro dos tintureiros, {0} vivia de encontrar devedores. Uma vez recebeu para deixar que um deles sumisse de vez.", "{0}曾在染坊街靠追查欠债人为生。有一回，收钱却是为了让一个人永远消失在人海里。"),
            18 => T("Cuando llegó el Aliento, {0} seguía unas huellas por los juncos. Al verlas volver sobre sí mismas, dio media vuelta. Esa duda le salvó la vida.", "When the Breath came, {0} was tracking someone through the reeds. The tracks doubled back. A moment of doubt saved a life.", "Quando chegou o Sopro, {0} seguia pegadas entre os juncos. Ao vê-las dar meia-volta, recuou também. Essa dúvida lhe salvou a vida.", "黑息来时，{0}正沿着芦苇丛里的脚印追踪。发现脚印原路折返，便也转身离开。那一刻的迟疑救了自己。"),
            19 => T("Cuando el Aliento se tragó la ciudad, {0} escapó con una bolsa de llaves. Cada tanto encuentra una cerradura que merece el intento.", "From the city the Breath swallowed, {0} carried away a bag of keys. Every so often a lock looks worth a try.", "Da cidade que o Sopro engoliu, {0} trouxe uma bolsa de chaves. De vez em quando encontra uma fechadura que vale a tentativa.", "黑息吞噬城镇时，{0}只带走了一袋钥匙。偶尔遇到一把看着眼熟的锁，还是会试上一试。"),
            // Canalizador
            20 => T("En el molino de su padre, {0} oía un zumbido aun con la rueda quieta. Años después aprendió a darle forma con las manos.", "At the family mill, {0} heard a hum even when the wheel stood still. Years later came the skill to shape it by hand.", "No moinho do pai, {0} ouvia um zumbido mesmo com a roda parada. Anos depois aprendeu a moldá-lo com as mãos.", "在父亲的磨坊里，即使水轮停了，{0}也能听见嗡鸣。多年之后，这双手终于能让那声音成形。"),
            21 => T("Poco antes de que llegara el Aliento, todas las velas del estudio de {0} ardieron de color azul. Desde entonces deja una encendida al dormir.", "Just before the Breath arrived, every candle in the study burned blue. Since then {0} has slept with one candle lit.", "Pouco antes da chegada do Sopro, todas as velas do gabinete de {0} arderam em azul. Desde então deixa uma acesa ao dormir.", "黑息来临前，{0}书房里的烛火全变成了蓝色。从那以后，睡前总要留一支蜡烛亮着。"),
            22 => T("En la escuela de la colina, {0} tardó tres inviernos en dominar un solo ejercicio. Hoy aún lo repite para aquietar el pulso.", "At the hill school, {0} took three winters to master one exercise. It still steadies trembling hands.", "Na escola da colina, {0} levou três invernos para dominar um único exercício. Ainda o repete para firmar as mãos.", "在山上的学堂里，{0}花了三个冬天才学会一个练习。时至今日，手抖时仍会重做一遍。"),
            23 => T("Desde la torre, {0} midió el avance del Aliento con un reloj de arena. Al tercer vuelco abandonó las cuentas y corrió a despertar al pueblo.", "From the tower, {0} timed the Breath with an hourglass. On the third turn, counting gave way to a race to wake the village.", "Da torre, {0} mediu o avanço do Sopro com uma ampulheta. Na terceira virada largou as contas e correu para acordar a aldeia.", "{0}在塔顶用沙漏测算黑息的速度。第三次翻转沙漏时，便丢下算稿，跑去叫醒全村。"),
            24 => T("Su hermana le enviaba dibujos de las estrellas desde el sur. {0} lleva el último cosido al forro del abrigo, con una constelación a medio trazar.", "A sister in the south used to send drawings of the stars. {0} keeps the last one sewn into a coat lining, one constellation half drawn.", "A irmã lhe enviava desenhos das estrelas do sul. {0} guarda o último costurado no forro do casaco, com uma constelação pela metade.", "妹妹常从南方寄来星图。{0}把最后一张缝在大衣里衬上，上面还有一组只画了一半的星座。"),
            // Duelista
            25 => T("En los patios del sur, {0} daba lecciones a hijos de mercaderes. Su mejor alumna fue la muchacha que barría al terminar la clase.", "In the southern courtyards, {0} taught merchants’ children. Her best pupil was the girl who swept up after class.", "Nos pátios do sul, {0} ensinava os filhos de comerciantes. Sua melhor aluna foi a moça que varria o chão depois da aula.", "{0}曾在南方的庭院里教商人的孩子。她最出色的学生却是那个下课后扫地的姑娘。"),
            26 => T("El Aliento sorprendió a {0} en mitad de un duelo. Las dos rivales huyeron juntas y durante tres días se turnaron para hacer guardia.", "The Breath caught {0} in the middle of a duel. The two rivals fled together and took turns keeping watch for three days.", "O Sopro alcançou {0} em pleno duelo. As duas rivais fugiram juntas e se revezaram na vigília por três dias.", "黑息在决斗中途袭来。{0}和对手一起逃跑，两个姑娘轮流守了三天的夜。"),
            27 => T("De la taberna de su madre, {0} heredó una deuda y un oído fino para las mentiras. La deuda quedó saldada en su primer torneo.", "From her mother’s tavern, {0} inherited a debt and a fine ear for lies. Her first tournament settled the debt.", "Da taverna da mãe, {0} herdou uma dívida e um bom ouvido para mentiras. Quitou a dívida no primeiro torneio.", "母亲的酒馆留给{0}一笔债，也让她练就了听穿谎话的本领。第一场比武的奖金就还清了债。"),
            28 => T("El día que el Aliento cubrió la plaza, {0} debía defender el honor de un desconocido. Acabó llevando a su hijo a cuestas hasta el río.", "The day the Breath covered the square, {0} was due to defend a stranger’s honor. She ended up carrying his son to the river on her back.", "No dia em que o Sopro cobriu a praça, {0} ia defender a honra de um desconhecido. Acabou levando o filho dele nas costas até o rio.", "黑息笼罩广场那天，{0}本该为一个陌生人的名誉而战。最后她背着那人的儿子一路跑到了河边。"),
            29 => T("En la feria de invierno, {0} perdió por un paso en falso. Conserva la cinta del segundo puesto para recordar cuánto cuesta la prisa.", "At the winter fair, one misstep cost {0} first place. She keeps the runner-up’s ribbon as a reminder of the price of haste.", "Na feira de inverno, {0} perdeu por um passo em falso. Guarda a fita do segundo lugar para lembrar o preço da pressa.", "冬季集市上，{0}一步踏错，与头名失之交臂。她留下了第二名的缎带，提醒自己心急的代价。"),
            // Alabardero
            30 => T("En la guardia del mercado, {0} cobraba parte del sueldo en pan. Todavía divide cada hogaza en tantas porciones como había en su ronda.", "On market watch, {0} drew part of the pay in bread. Each loaf still gets divided into as many shares as there were guards on patrol.", "Na guarda do mercado, {0} recebia parte do soldo em pão. Ainda divide cada pão pelo número de guardas da antiga ronda.", "{0}在集市当卫兵时，部分薪饷用面包抵付。如今分面包，还是按当年巡逻队的人数来切。"),
            31 => T("Cuando el Aliento cruzó el foso, {0} se quedó junto al portón contando carros. Del último bajó su padre, a quien creía muerto.", "When the Breath crossed the moat, {0} stayed by the gate counting wagons. From the last stepped a father long thought dead.", "Quando o Sopro cruzou o fosso, {0} ficou no portão contando carroças. Da última desceu seu pai, que julgava morto.", "黑息越过护城河时，{0}还守在城门旁清点车辆。最后一辆车上走下来的，竟是早以为去世的父亲。"),
            32 => T("Antes de vestir uniforme, {0} trabajaba en una compañía de cómicos. Aún sabe arrancar una carcajada imitando a su antiguo capitán.", "Before wearing a uniform, {0} traveled with a troupe of players. An impression of the old captain still gets a laugh.", "Antes de vestir a farda, {0} viajava com uma trupe de comediantes. Ainda arranca risos imitando o antigo capitão.", "穿上军服前，{0}曾跟着喜剧班子四处巡演。如今只要模仿一下老队长，还是能逗得大伙儿笑出声。"),
            33 => T("La última orden que oyó {0} fue mantener la fila. Cuando el Aliento disipó las voces, siguió marchando al ritmo de unos pasos que ya no oía.", "The last order {0} heard was to hold the line. When the Breath swallowed every voice, the march went on to the beat of footsteps long gone silent.", "A última ordem que {0} ouviu foi manter a formação. Quando o Sopro abafou as vozes, seguiu marchando ao ritmo de passos que já não ouvia.", "{0}听到的最后一道命令是保持队形。黑息吞没了人声，脚下却仍跟着早已消失的脚步声向前走。"),
            34 => T("En el cuartel del puerto, {0} juntaba monedas para comprar una posada. Ahora describe cada noche el menú de apertura a quien quiera escuchar.", "At the harbor barracks, {0} saved coins to buy an inn. Each night the opening menu gets recited to anyone willing to listen.", "No quartel do porto, {0} juntava moedas para comprar uma estalagem. Agora descreve toda noite o cardápio de estreia a quem quiser ouvir.", "驻守港口时，{0}一直在攒钱开旅店。如今每晚只要有人愿意听，就会讲一遍开张那天的菜单。"),
            _ => T("{0} llegó con la caravana.", "{0} came with the caravan.", "{0} chegou com a caravana.", "{0}随车队而来。")
        };
        return texto.Replace("{0}", p.sNombre);
    }

    internal static void Anotar(Personaje p, string texto)
    {
        var cm = CampaignManager.Instance;
        if (!cm || !p || p.Camp_Muerto || string.IsNullOrWhiteSpace(p.sNombre)) return;
        string fecha = T("Día ", "Day ", "Dia ", "第") + cm.numeroTurno + T("", "", "", "天")
            + " · " + cm.FormatearHoraCampania(cm.ObtenerHoraActual());
        historias.GetOrCreateValue(p).Insert(0, fecha + "\n" + LibroUI.Limpiar(texto));
    }

    internal static void Nivel(Personaje p, bool combate)
    {
        int nivel = Mathf.RoundToInt(p.fNivelActual);
        int variante = (int)((Semilla(p) + nivel) % 3);
        string relato = (combate, variante) switch
        {
            (true, 0) => T(" aprendió más en esa pelea que en un mes de práctica.", " learned more in that fight than in a month of practice.", " aprendeu mais nessa luta do que em um mês de treino.", "在这一战中学到的比练习一个月还多。"),
            (true, 1) => T(" reconoció a tiempo un error que en otro combate le habría costado caro.", " caught a mistake that once would have been costly in battle.", " percebeu a tempo um erro que antes teria custado caro em combate.", "及时察觉了一个过去会在战斗中付出惨痛代价的错误。"),
            (true, _) => T(" entendió en plena lucha cuándo conviene esperar un instante más.", " learned in battle when to wait one more heartbeat.", " aprendeu em combate quando vale a pena esperar mais um instante.", "在交锋中明白了何时该再等一瞬。"),
            (_, 0) => T(" por fin entendió una vieja lección. Esta vez sabrá aplicarla.", " finally understood an old lesson and how to use it.", " enfim entendeu uma velha lição e como usá-la.", "终于懂得如何运用从前学到的道理。"),
            (_, 1) => T(" ya resuelve sin vacilar lo que antes le llevaba horas.", " can now handle without hesitation what once took hours.", " já resolve sem hesitar o que antes levava horas.", "如今能毫不犹豫地解决过去要花几小时的难题。"),
            _ => T(" empieza a confiar en su propio criterio. El camino le ha enseñado mucho.", " has begun to trust hard-earned judgment on the road.", " começa a confiar no próprio juízo. A estrada ensinou muito.", "在旅途中学会了相信自己的判断。")
        };
        Anotar(p, p.sNombre + relato + T(" Alcanzó el nivel ", " Reached level ", " Chegou ao nível ", " 升至等级") + nivel + T(".", ".", ".", "。"));
    }

    internal static void Moral(Personaje p, bool alta, string causa, float horas)
    {
        string motivo = string.IsNullOrWhiteSpace(causa) ? "" : T(" tras ", " after ", " após ", "，缘由为") + causa;
        bool variante = (Semilla(p) + Notas(p).Count) % 2 == 0;
        string cambio = variante ? (alta
            ? T(" volvió a ver el camino con esperanza", " found fresh hope on the road", " voltou a ter esperança na estrada", "对前路又有了希望")
            : T(" se encerró en el silencio", " fell silent", " se fechou em silêncio", "陷入了沉默")) : alta
            ? T(" recuperó la sonrisa", " found a reason to smile", " voltou a sorrir", "露出了笑容")
            : T(" perdió el ánimo", " lost heart", " perdeu o ânimo", "情绪低落");
        string efecto = alta ? T(". Moral alta", ". High morale", ". Moral alta", "。士气高昂")
                             : T(". Moral baja", ". Low morale", ". Moral baixa", "。士气低落");
        Anotar(p, p.sNombre + cambio + motivo + efecto + " · " + Duracion(horas));
    }

    internal static string Duracion(float horas) => horas.ToString("0.#") + T(" h"," h"," h","小时");

    internal static void Herida(Personaje p, GravedadHeridaCampania grado, float horas, string causa)
    {
        string relato = grado switch
        {
            GravedadHeridaCampania.Leve when p.GravedadHerida == GravedadHeridaCampania.Grave =>
                T(" empezó a sanar. La herida ya es leve.", " began to heal. The wound is now minor.", " começou a sarar. O ferimento agora é leve.", "伤势好转，如今只剩轻伤。"),
            GravedadHeridaCampania.Leve => T(" sufrió una herida leve.", " suffered a minor wound.", " sofreu um ferimento leve.", "受了轻伤。"),
            GravedadHeridaCampania.Moribundo => T(" quedó al borde de la muerte. Necesita atención urgente.", " is near death and needs urgent care.", " está à beira da morte e precisa de socorro urgente.", "命悬一线，急需救治。"),
            _ when p.EstaMoribundo => T(" dejó atrás lo peor, aunque la herida sigue siendo grave.", " pulled through, though the wound remains severe.", " superou o pior, mas o ferimento ainda é grave.", "脱离了生命危险，但伤势仍重。"),
            _ => T(" sufrió una herida grave.", " suffered a severe wound.", " sofreu um ferimento grave.", "受了重伤。")
        };
        Anotar(p, p.sNombre + relato + (string.IsNullOrEmpty(causa) ? "" : " · " + causa)
            + (horas > 0 ? " · " + Duracion(horas) : ""));
    }

    internal static void Perdida(Personaje p, string nombre, bool duelo)
    {
        Anotar(p, p.sNombre + (duelo
            ? T(" no logra sobreponerse a la muerte de ", " is overwhelmed by the loss of ", " não consegue superar a morte de ", "因失去同伴而悲痛欲绝，逝者是")
            : T(" guardó un momento de silencio por ", " kept a moment of silence for ", " guardou um momento de silêncio por ", "默哀悼念"))
            + nombre + (duelo ? T(". La angustia limita sus tareas hasta el homenaje.", ". Grief limits duties until the memorial.", ". A angústia limita suas tarefas até a homenagem.", "。追悼前，悲痛会限制行动。") : T(".", ".", ".", "。")));
    }

    internal static void Homenaje(Personaje p, string nombre, bool consuelo, string odio)
    {
        string final = consuelo ? T(". El duelo cedió por fin.", ". The grief finally eased.", ". O luto enfim deu trégua.", "。悲痛终于缓解。")
            : T(". Compartir recuerdos le dio fuerzas. Moral alta.", ". Shared memories brought strength. High morale.", ". Compartilhar lembranças trouxe forças. Moral alta.", "。共同追忆带来了力量，士气高昂。");
        if (!string.IsNullOrEmpty(odio)) final += T(" Ahora siente odio hacia ", " Now harbors hatred for ", " Agora sente ódio por ", "从此憎恨") + odio + T(".", ".", ".", "。");
        Anotar(p, p.sNombre + T(" participó en el homenaje a ", " attended the memorial for ", " participou da homenagem a ", "参加了追悼会，缅怀") + nombre + final);
    }

    internal static string Cambio => T("el cambio de tarea", "the change of duties", "a mudança de tarefa", "更换差事");
    internal static string Fe => T("la visita al santuario", "the visit to the sanctuary", "a visita ao santuário", "拜访圣所");
    internal static string Viaje => T("la llegada a otra región", "entering a new region", "a chegada a outra região", "来到新地区");
    internal static string Zona => T("el paso por tierras que detesta", "traveling through a hated region", "a passagem por terras que detesta", "踏入厌恶的土地");
    internal static string Ciudad => T("la llegada al poblado", "arriving in town", "a chegada ao povoado", "进入城镇");
    internal static string Lider => T("la muerte de quien protegía la caravana", "the loss of the caravan protector", "a morte de quem protegia a caravana", "车队守护者去世");
    internal static string Pago => T("la falta de paga", "unpaid wages", "a falta de pagamento", "欠薪");
    internal static string Lluvia => T("el mal tiempo que tanto detesta", "the foul weather they dread", "o mau tempo que tanto detesta", "最讨厌的雨雪天气");
    internal static string Aliento => T("la cercanía del Aliento Negro", "the proximity of the Black Breath", "a proximidade do Sopro Negro", "黑息逼近");
    internal static string Charla => T("una charla con ", "a talk with ", "uma conversa com ", "谈心的同伴是");
    internal static string HeridaGrave => T("el dolor de la herida grave", "the pain of a severe wound", "a dor do ferimento grave", "重伤的疼痛");
    internal static string Sueno => T("una noche de sueños dulces", "a night of sweet dreams", "uma noite de bons sonhos", "一夜好梦");
    internal static string Pesadilla => T("otra pesadilla", "another nightmare", "outro pesadelo", "再次做噩梦");
    internal static string Orgullo => T("la ocasión de presumir", "a chance to show off", "a chance de se exibir", "有机会炫耀");
    internal static string Donar => T("la colecta de donaciones", "collecting donations", "a coleta de doações", "募集捐款");
    internal static string Molestia => T("las fanfarronadas de ", "the boasting of ", "as bravatas de ", "同伴吹嘘：");
    internal static string Taberna => T("una ronda en la taberna", "a round at the tavern", "uma rodada na taverna", "在酒馆喝了一轮");
    internal static string Verguenza => T("la vergüenza que aún siente", "lingering shame", "a vergonha que ainda sente", "挥之不去的羞耻");
}
