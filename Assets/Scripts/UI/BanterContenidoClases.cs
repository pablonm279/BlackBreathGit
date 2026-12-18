using System;

public static partial class BanterContenidoLocal
{
    static partial void RegistrarContenido()
    {
        RegistrarBloque<ClaseCaballero>(ContenidoCaballero);
        RegistrarBloque<ClaseExplorador>(ContenidoExplorador);
        RegistrarBloque<ClasePurificadora>(ContenidoPurificadora);
        RegistrarBloque<ClaseAcechador>(ContenidoAcechador);
        RegistrarBloque<ClaseCanalizador>(ContenidoCanalizador);
        RegistrarBloque<ClaseDuelista>(ContenidoDuelista);
        RegistrarBloque<ClaseAlabardero>(ContenidoAlabardero);
    }

    private static void RegistrarBloque<TUnidad>(string contenido)
        where TUnidad : Unidad
    {
        string[] filas = contenido.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (string filaCruda in filas)
        {
            string fila = filaCruda.Trim();
            if (fila.Length == 0)
            {
                continue;
            }

            string[] campos = fila.Split('|');
            if ((campos.Length != 5 && campos.Length != 6) ||
                !Enum.TryParse(campos[1], out BanterDisparador disparador))
            {
                throw new InvalidOperationException(
                    $"Contenido de banter inválido: {fila}");
            }

            Registrar<TUnidad>(new BanterLineaLocal(
                campos[0],
                disparador,
                campos[2],
                campos[3],
                campos[4],
                campos.Length == 6 ? campos[5] : null));
        }
    }

    private const string ContenidoCaballero = @"
cab_inicio_01|ComenzarBatalla|¡Formen filas! Hoy lucharemos con honor.|Form ranks! Today we fight with honor.|Formem fileiras! Hoje lutaremos com honra.|列队！今日，我们将为荣耀而战。
cab_inicio_02|ComenzarBatalla|Acero en mano. Que comience la batalla.|Steel in hand. Let the battle begin.|Aço em punho. Que comece a batalha.|钢刃在手，战斗开始吧。
cab_idle_01|IdleTurno|¿Qué esperamos? ¡Al ataque!|What are we waiting for? Attack!|O que estamos esperando? Ao ataque!|还等什么？进攻！
cab_idle_02|IdleTurno|Mi espada se oxida...|My sword is gathering rust...|Minha espada está enferrujando...|我的剑都要生锈了……
cab_mata_01|EnemigoDerrotado|¡Buen golpe!|Good strike!|Belo golpe!|好一击！
cab_mata_02|EnemigoDerrotado|Así se combate. Un honor luchar a tu lado.|That's how you fight. An honor to stand by your side.|É assim que se luta. Uma honra lutar ao seu lado.|这才是战斗该有的样子，能与你并肩是我的荣幸。
cab_muere_01|AliadoDerrotado|¡No! Su sacrificio será vengado...|No! Their sacrifice will be avenged...|Não! Seu sacrifício será vingado...|不！你的牺牲，我必将为你复仇……
cab_muere_02|AliadoDerrotado|Cayó con honor…|They fell with honor…|Tombou com honra…|他倒下时依然光荣……
cab_refuerzo_01|RefuerzoEnemigo|¡Más enemigos! Más gloria...|More enemies! More glory...|Mais inimigos! Mais glória...|敌人越多，荣耀越盛……
cab_refuerzo_02|RefuerzoEnemigo|Mi brazo aún tiene fuerza.|My arm still has strength.|Meu braço ainda tem força.|我的臂膀仍有力量。
cab_crit_rec_01|CriticoRecibido|Argh... ¡Buen golpe!|Argh... Good strike!|Argh... Belo golpe!|啊……好一击！
cab_crit_rec_02|CriticoRecibido|La sangre no quiebra mi juramento.|Blood cannot break my oath.|Sangue nenhum quebra meu juramento.|鲜血无法动摇我的誓言。
cab_crit_hecho_01|CriticoRealizado|¡Muere!|Die!|Morra!|受死吧！
cab_crit_hecho_02|CriticoRealizado|¡Que prueben nuestro acero!|Let them taste our steel!|Que provem do nosso aço!|尝尝我们的钢刃！
cab_moral_mas_01|MoralAumentaEtapa|Unidos venceremos...|United, we shall prevail...|Unidos, venceremos...|团结一心，我们必将获胜……
cab_moral_mas_02|MoralAumentaEtapa|Sus huestes flaquean.|Their ranks are faltering.|As fileiras deles estão vacilando.|敌军已现颓势。
cab_moral_menos_01|MoralDisminuyeEtapa|¡No cedan! El miedo deshonra a los vivos.|Do not yield! Fear dishonors the living.|Não cedam! O medo desonra os vivos.|不要退缩！恐惧只会玷污生者的荣耀。
cab_moral_menos_02|MoralDisminuyeEtapa|No bajen la cabeza o la perderán...|Keep your heads up, or you will lose them...|Não baixem a cabeça, ou vão perdê-la...|别低头，否则会丢掉性命……
cab_apoyo_01|HabilidadAliadaRecibida|Gracias… lo haré valer...|Thank you… I will make it count...|Obrigado… farei valer a pena...|谢谢……我不会辜负你的心意……
cab_apoyo_02|HabilidadAliadaRecibida|Buen apoyo.|Good support.|Bom apoio.|支援得好。
cab_vida_critica_01|VidaCritica|Aún sigo en pie.|I am still standing.|Ainda estou de pé.|我还站得住。
cab_vida_critica_02|VidaCritica|No caeré mientras pueda sostener el acero.|I will not fall while I can still hold steel.|Não cairei enquanto puder empunhar o aço.|只要还能握剑，我就不会倒下。
cab_pifia_01|Pifia|¡Vuelve a intentarlo!|Try again!|Tente de novo!|再试一次！
cab_pifia_02|Pifia|Concéntrate.|Focus.|Concentre-se.|集中精神。
cab_escapa_01|AliadoEscapa|¡Cobarde! Nosotros mantendremos la línea.|Coward! We will hold the line.|Covarde! Nós manteremos a linha.|懦夫！我们会守住阵线。
";

    private const string ContenidoExplorador = @"
exp_inicio_01|ComenzarBatalla|No me gusta este lugar...|I don't like this place...|Não gosto deste lugar...|我不喜欢这地方……
exp_inicio_02|ComenzarBatalla|Procuremos seguir respirando.|Let's try to keep breathing.|Vamos tentar continuar respirando.|尽量别把命丢在这儿。
exp_idle_01|IdleTurno|Deberíamos apresurarnos...|We should hurry...|Deveríamos nos apressar...|我们该快点了……
exp_idle_02|IdleTurno|Tómatelo con calma…|Take your time…|Sem pressa…|慢慢来……
exp_mata_01|EnemigoDerrotado|Bien hecho.|Well done.|Muito bem.|干得漂亮。
exp_mata_02|EnemigoDerrotado|Eso fue... eficaz.|That was... effective.|Isso foi... eficaz.|那一下……挺管用的。
exp_muere_01|AliadoDerrotado|No... no tenía que terminar así.|No... it wasn't supposed to end like this.|Não... não devia ter acabado assim.|不……不该是这样的结局……
exp_muere_02|AliadoDerrotado|Maldición…|Damn it…|Maldição…|该死……
exp_refuerzo_01|RefuerzoEnemigo|Claro. Porque no había suficientes.|Of course. Because there weren't enough already.|Claro. Porque já não eram suficientes.|可不是嘛，敌人还不够多呢。
exp_refuerzo_02|RefuerzoEnemigo|Refuerzos... ¡atentos!|Reinforcements... stay sharp!|Reforços... atenção!|增援来了……都打起精神！
exp_crit_rec_01|CriticoRecibido|¡Eso dolió!|That hurt!|Isso doeu!|好疼！
exp_crit_rec_02|CriticoRecibido|Eso estuvo demasiado cerca...|That was far too close...|Essa passou perto demais...|刚才太险了……
exp_crit_hecho_01|CriticoRealizado|Entre ceja y ceja...|Right between the eyes...|Bem entre os olhos...|正中眉心……
exp_crit_hecho_02|CriticoRealizado|¡Justo al corazón!|Right through the heart!|Bem no coração!|正中心脏！
exp_moral_mas_01|MoralAumentaEtapa|Bien... quizá salgamos de esta.|Good... maybe we'll make it out of this.|Ótimo... talvez a gente saia dessa.|不错……说不定我们能挺过去。
exp_moral_mas_02|MoralAumentaEtapa|Eso mejora nuestras probabilidades.|That improves our odds.|Isso melhora nossas chances.|这下胜算高了点。
exp_moral_menos_01|MoralDisminuyeEtapa|Esto empieza a verse mal.|This is starting to look bad.|Isso está começando a ficar feio.|情况开始不妙了。
exp_moral_menos_02|MoralDisminuyeEtapa|No quiero morir…|I don't want to die…|Eu não quero morrer…|我不想死……
exp_apoyo_01|HabilidadAliadaRecibida|Eso ayuda.|That helps.|Isso ajuda.|这个有用。
exp_apoyo_02|HabilidadAliadaRecibida|Gracias.|Thanks.|Obrigado.|谢了。
exp_vida_critica_01|VidaCritica|Esto se está poniendo feo...|This is getting ugly...|Isso está ficando feio...|情况越来越糟了……
exp_vida_critica_02|VidaCritica|Necesito salir de aquí... pronto.|I need to get out of here... soon.|Preciso sair daqui... logo.|我得赶紧离开这儿……
exp_pifia_01|Pifia|Y mi vida depende de ti...|And my life depends on you...|E a minha vida depende de você...|我的命可就交给你了……
exp_pifia_02|Pifia|Puede pasar…|It happens…|Acontece…|难免的……
exp_escapa_01|AliadoEscapa|Lo entiendo... pero ahora somos menos.|I understand... but now there are fewer of us.|Eu entendo... mas agora somos menos.|我理解……可我们又少了一个人。
";

    private const string ContenidoPurificadora = @"
pur_inicio_01|ComenzarBatalla|La luz camina con nosotros.|The light walks with us.|A luz caminha conosco.|光明与我们同行。
pur_inicio_02|ComenzarBatalla|¡Serán purificados!|You will be purified!|Vocês serão purificados!|你们将被净化！
pur_idle_01|IdleTurno|La prudencia es virtud...|Prudence is a virtue...|A prudência é uma virtude...|谨慎乃美德……
pur_idle_02|IdleTurno|Analiza a los impuros...|Study the impure...|Analise os impuros...|审视这些不洁之物……
pur_mata_01|EnemigoDerrotado|La luz guio tu mano.|The light guided your hand.|A luz guiou sua mão.|光明引导了你的手。
pur_mata_02|EnemigoDerrotado|Un impuro menos…|One less impure soul…|Um impuro a menos…|又少了一个不洁之徒……
pur_muere_01|AliadoDerrotado|Que la luz reciba su alma.|May the light receive their soul.|Que a luz receba sua alma.|愿光明接纳他的灵魂。
pur_muere_02|AliadoDerrotado|Tu memoria será mi plegaria…|Your memory will be my prayer…|Sua memória será minha prece…|你的记忆将化为我的祈祷……
pur_refuerzo_01|RefuerzoEnemigo|Más impuros para purificar.|More impure souls to cleanse.|Mais impuros para purificar.|又有不洁之物需要净化了。
pur_refuerzo_02|RefuerzoEnemigo|Que vengan. La luz no retrocede.|Let them come. The light does not retreat.|Que venham. A luz não recua.|尽管来吧，光明从不退缩。
pur_crit_rec_01|CriticoRecibido|¡Mi fe me sanará!|My faith will heal me!|Minha fé me curará!|我的信仰会治愈我！
pur_crit_rec_02|CriticoRecibido|La luz no sangrará…|The light will not bleed…|A luz não sangrará…|光明不会流血……
pur_crit_hecho_01|CriticoRealizado|¡Purificado!|Purified!|Purificado!|净化完成！
pur_crit_hecho_02|CriticoRealizado|La luz ha dictado sentencia.|The light has passed judgment.|A luz proferiu a sentença.|光明已作出裁决。
pur_moral_mas_01|MoralAumentaEtapa|La esperanza aumenta...|Hope is rising...|A esperança cresce...|希望正在增长……
pur_moral_mas_02|MoralAumentaEtapa|¡Que arda nuestra llama!|Let our flame blaze!|Que nossa chama arda!|愿我们的火焰燃烧不息！
pur_moral_menos_01|MoralDisminuyeEtapa|La fe tambalea… resistid…|Faith wavers… stand firm…|A fé vacila… resistam…|信仰在动摇……坚持住……
pur_moral_menos_02|MoralDisminuyeEtapa|La oscuridad crece…|The darkness grows…|A escuridão cresce…|黑暗正在蔓延……
pur_apoyo_01|HabilidadAliadaRecibida|Eres muy amable...|You are very kind...|Você é muito gentil...|你真是太仁慈了……
pur_apoyo_02|HabilidadAliadaRecibida|Te devolveré el favor…|I will return the favor…|Retribuirei o favor…|我会报答你的恩情……
pur_vida_critica_01|VidaCritica|La luz aún no me abandona.|The light has not abandoned me yet.|A luz ainda não me abandonou.|光明尚未舍弃我。
pur_vida_critica_02|VidaCritica|Mi fe resistirá este dolor.|My faith will endure this pain.|Minha fé resistirá a esta dor.|我的信仰能承受这份痛楚。
pur_pifia_01|Pifia|Déjate guiar por la luz...|Let the light guide you...|Deixe a luz guiar você...|让光明指引你吧……
pur_pifia_02|Pifia|¡Recupérate! Tú puedes.|Recover! You can do this.|Recupere-se! Você consegue.|振作起来！你可以的。
pur_escapa_01|AliadoEscapa|Que la luz guíe su retirada.|May the light guide their retreat.|Que a luz guie sua retirada.|愿光明指引他的撤退。
";

    private const string ContenidoAcechador = @"
ace_inicio_01|ComenzarBatalla|Yo pido a ese...|That one is mine...|Aquele é meu...|那个归我了……
ace_inicio_02|ComenzarBatalla|Ni sabrán qué les pasó…|They won't even know what hit them…|Nem vão saber o que os atingiu…|他们死都不知道怎么死的……
ace_idle_01|IdleTurno|¡Apresúrate!|Hurry up!|Apresse-se!|快点！
ace_idle_02|IdleTurno|Zzz…|Zzz…|Zzz…|Zzz……
ace_mata_01|EnemigoDerrotado|Un golpe limpio...|A clean strike...|Um golpe limpo...|干净利落……
ace_mata_02|EnemigoDerrotado|¡Ese era mío!|That one was mine!|Aquele era meu!|那个是我的！
ace_muere_01|AliadoDerrotado|Lamentable...|Pathetic...|Lamentável...|真可怜……
ace_muere_02|AliadoDerrotado|Todo depende de mí...|Everything depends on me now...|Agora tudo depende de mim...|现在全靠我了……
ace_refuerzo_01|RefuerzoEnemigo|¡Más sangre para desparramar!|More blood to spill!|Mais sangue para derramar!|又有血可以放了！
ace_refuerzo_02|RefuerzoEnemigo|No se acaban jamás...|They never stop coming...|Eles nunca acabam...|没完没了……
ace_crit_rec_01|CriticoRecibido|Argh... ya verás...|Argh... you'll see...|Argh... você vai ver...|啊……你等着瞧……
ace_crit_rec_02|CriticoRecibido|Hmpf... Ya me tocará...|Hmph... My turn will come...|Hmpf... Minha vez vai chegar...|哼……早晚轮到我……
ace_crit_hecho_01|CriticoRealizado|¡Sufre!|Suffer!|Sofra!|受苦吧！
ace_crit_hecho_02|CriticoRealizado|Así termina toda resistencia.|This is how all resistance ends.|É assim que toda resistência termina.|反抗到此为止。
ace_moral_mas_01|MoralAumentaEtapa|Esto pinta bien...|This is looking good...|Isso está ficando bom...|情况不错嘛……
ace_moral_mas_02|MoralAumentaEtapa|*Risa* los mataremos…|*Laughs* We'll kill them all…|*Risada* Vamos matar todos eles…|*笑* 我们会把他们全杀了……
ace_moral_menos_01|MoralDisminuyeEtapa|Este grupo es débil...|This group is weak...|Este grupo é fraco...|这群人真弱……
ace_moral_menos_02|MoralDisminuyeEtapa|Quizás deba escabullirme…|Perhaps I should slip away…|Talvez eu deva escapar…|也许该开溜了……
ace_apoyo_01|HabilidadAliadaRecibida|Nadie te pidió ayuda… pero gracias...|No one asked for your help… but thanks...|Ninguém pediu sua ajuda… mas obrigado...|没人要你帮忙……不过谢了……
ace_apoyo_02|HabilidadAliadaRecibida|Bien. Ahora apártate y observa.|Good. Now step aside and watch.|Muito bem. Agora saia da frente e observe.|好，现在退开看着吧。
ace_vida_critica_01|VidaCritica|Todavía no han terminado conmigo.|They are not done with me yet.|Ainda não acabaram comigo.|他们还没能解决我。
ace_vida_critica_02|VidaCritica|Van a pagar por esto.|They will pay for this.|Eles vão pagar por isso.|他们会为此付出代价。
ace_pifia_01|Pifia|Patético...|Pathetic...|Patético...|真逊……
ace_pifia_02|Pifia|Débil…|Weak…|Fraco…|弱……
ace_escapa_01|AliadoEscapa|Uno menos para estorbar.|One less to get in the way.|Um a menos para atrapalhar.|少一个碍事的。
";

    private const string ContenidoCanalizador = @"
can_inicio_01|ComenzarBatalla|Es hora de descargar mi poder...|Time to unleash my power...|É hora de liberar meu poder...|是时候释放我的力量了……
can_inicio_02|ComenzarBatalla|¡Todos serán desintegrados!|You will all be disintegrated!|Todos vocês serão desintegrados!|你们都将化为齑粉！
can_idle_01|IdleTurno|El tiempo pasa...|Time passes...|O tempo passa...|时间在流逝……
can_idle_02|IdleTurno|Mi poder se impacienta...|My power grows impatient...|Meu poder está ficando impaciente...|我的力量已按捺不住……
can_mata_01|EnemigoDerrotado|Buen trabajo…|Good work…|Bom trabalho…|干得好……
can_mata_02|EnemigoDerrotado|Sigue así...|Keep it up...|Continue assim...|保持下去……
can_muere_01|AliadoDerrotado|No… amigo...|No… my friend...|Não… meu amigo...|不……朋友……
can_muere_02|AliadoDerrotado|No pude preverlo…|I failed to foresee this…|Não consegui prever isso…|我未能预见此事……
can_refuerzo_01|RefuerzoEnemigo|Mi energía aún no se acaba...|My energy is far from spent...|Minha energia ainda não se esgotou...|我的能量还远未耗尽……
can_refuerzo_02|RefuerzoEnemigo|¡Que sigan llegando!|Let them keep coming!|Que continuem vindo!|让他们继续来吧！
can_crit_rec_01|CriticoRecibido|Argh... mi energía flaquea...|Argh... my energy falters...|Argh... minha energia vacila...|啊……我的能量在衰减……
can_crit_rec_02|CriticoRecibido|Argh... ya verás...|Argh... you'll see...|Argh... você vai ver...|啊……你等着瞧……
can_crit_hecho_01|CriticoRealizado|De diez… o de 20 en realidad...|A ten… or a twenty, actually...|Dez… ou vinte, na verdade...|十份……不，其实是二十份……
can_crit_hecho_02|CriticoRealizado|¡Sí!|Yes!|Sim!|好！
can_moral_mas_01|MoralAumentaEtapa|Todo se va alineando...|Everything is aligning...|Tudo está se alinhando...|一切正在归位……
can_moral_mas_02|MoralAumentaEtapa|¡Nuestra energía brilla!|Our energy shines!|Nossa energia brilha!|我们的能量正在闪耀！
can_moral_menos_01|MoralDisminuyeEtapa|Nuestro poder flaquea...|Our power is faltering...|Nosso poder está vacilando...|我们的力量正在衰减……
can_moral_menos_02|MoralDisminuyeEtapa|Controlen sus emociones…|Control your emotions…|Controlem suas emoções…|控制好情绪……
can_apoyo_01|HabilidadAliadaRecibida|Gracias por tu colaboración...|Thank you for your assistance...|Obrigado pela colaboração...|谢谢你的协助……
can_apoyo_02|HabilidadAliadaRecibida|Interesante...|Interesting...|Interessante...|有意思……
can_vida_critica_01|VidaCritica|Mi cuerpo flaquea... mi poder no.|My body falters... my power does not.|Meu corpo vacila... meu poder não.|我的身体在衰弱……但力量未减。
can_vida_critica_02|VidaCritica|Debo terminar esto pronto.|I must end this soon.|Preciso acabar com isso logo.|我必须尽快结束这一切。
can_pifia_01|Pifia|Difícil de ver...|Hard to watch...|Difícil de assistir...|真不忍直视……
can_pifia_02|Pifia|¡Coordina tus ataques!|Coordinate your attacks!|Coordene seus ataques!|协调好你的攻击！
can_escapa_01|AliadoEscapa|¡Que huya! Nosotros terminaremos esto.|Let them flee! We will finish this.|Que fuja! Nós terminaremos isso.|让他逃吧！我们来终结此事。
";

    private const string ContenidoDuelista = @"
due_inicio_01|ComenzarBatalla|Bueno, equipo: momento de bailar.|All right, team: time to dance.|Muito bem, equipe: hora de dançar.|好了各位，跳舞时间到。
due_inicio_02|ComenzarBatalla|¿Listos? Yo nací lista.|Ready? I was born ready.|Prontos? Eu nasci pronta.|准备好了吗？我可是天生准备就绪。
due_idle_01|IdleTurno|¿Este turno incluye una siesta?|Does this turn include a nap?|Este turno inclui uma soneca?|这回合能顺便打个盹吗？
due_idle_02|IdleTurno|La punta afilada hacia el enemigo. Es fácil...|Pointy end toward the enemy. It's easy...|A ponta afiada fica virada para o inimigo. É fácil...|尖的那头对着敌人，很简单的……
due_mata_01|EnemigoDerrotado|¡Qué destreza tienes!|Such skill!|Quanta destreza!|你可真有两下子！
due_mata_02|EnemigoDerrotado|Último golpe, sutil...|A subtle finishing blow...|Um golpe final sutil...|收尾一击，干净利落……
due_muere_01|AliadoDerrotado|Oye... todavía no terminamos nuestra charla.|Hey... we weren't done talking yet.|Ei... ainda não terminamos nossa conversa.|喂……我们的话还没聊完呢。
due_muere_02|AliadoDerrotado|Malditos sean…|Damn them…|Malditos sejam…|你们这些混蛋……
due_refuerzo_01|RefuerzoEnemigo|¡Llegaron tarde!|You're late!|Chegaram tarde!|你们来晚了！
due_refuerzo_02|RefuerzoEnemigo|Más invitados… más sangre…|More guests… more blood…|Mais convidados… mais sangue…|客人更多了……鲜血也更多了……
due_crit_rec_01|CriticoRecibido|¡Ay!|Ow!|Ai!|哎哟！
due_crit_rec_02|CriticoRecibido|Hmpf... Buen golpe.|Hmph... Good hit.|Hmpf... Bom golpe.|哼……好一击。
due_crit_hecho_01|CriticoRealizado|Directo al orgullo.|Right in the pride.|Bem no orgulho.|正中你的自尊心。
due_crit_hecho_02|CriticoRealizado|¡Directo a un órgano!|Right in an organ!|Bem em um órgão!|正中某个器官！
due_moral_mas_01|MoralAumentaEtapa|¡Lo tenemos, compañeros!|We've got this, friends!|Nós conseguimos, companheiros!|稳了，伙伴们！
due_moral_mas_02|MoralAumentaEtapa|Eso es... con confianza...|That's it... with confidence...|Isso... com confiança...|就是这样……拿出自信来……
due_moral_menos_01|MoralDisminuyeEtapa|Emmm… sin caras largas...|Umm… no long faces...|Humm… nada de caras tristes...|呃……别摆臭脸嘛……
due_moral_menos_02|MoralDisminuyeEtapa|Vamos, todavía no llegó la parte terrible.|Come on, we haven't reached the terrible part yet.|Vamos, a parte terrível ainda nem chegou.|拜托，最糟的部分还没到呢。
due_apoyo_01|HabilidadAliadaRecibida|Sabía que era tu favorita.|I knew I was your favorite.|Eu sabia que era sua favorita.|我就知道我是你的最爱。
due_apoyo_02|HabilidadAliadaRecibida|Buen trabajo. Te debo una…|Nice work. I owe you one…|Bom trabalho. Fico te devendo uma…|干得好，算我欠你一次……
due_vida_critica_01|VidaCritica|Eso estuvo demasiado cerca...|That was far too close...|Essa passou perto demais...|刚才太险了……
due_vida_critica_02|VidaCritica|Aún me queda una estocada.|I still have one thrust left.|Ainda me resta uma estocada.|我还能再刺一剑。
due_pifia_01|Pifia|¡Magnífico! Ahora con la parte afilada...|Magnificent! Now try the sharp end...|Magnífico! Agora tente com a parte afiada...|精彩！现在试试用锋利的那头……
due_pifia_02|Pifia|Al menos lo intentas…|At least you're trying…|Pelo menos você está tentando…|至少你在努力……
due_escapa_01|AliadoEscapa|Nos deja la parte divertida. Qué amable.|They left us the fun part. How kind.|Deixou a parte divertida para nós. Que gentil.|把有趣的部分留给我们，真贴心。
";

    // Alabardero: noble rico, presumido y competitivo (las 15 situaciones de BanterDisparador).
    private const string ContenidoAlabardero = @"
ala_inicio_01|ComenzarBatalla|Observad y tomad nota. Esto es esgrima de buena cuna.|Watch and take notes. This is well-born fencing.|Observem e anotem. Isto é esgrima de berço.|看好了，记下来。这才是出身高贵的武艺。
ala_inicio_02|ComenzarBatalla|En fila, caballeros. Y yo, delante del retrato.|In line, gentlemen. And me, front and centre for the portrait.|Em fila, senhores. E eu, à frente para o retrato.|列队吧，各位。我嘛，站在画像正中间。
ala_emboscada_01|EmboscadaEnemiga|¿Una emboscada? Qué falta de modales.|An ambush? How terribly rude.|Uma emboscada? Que falta de modos.|伏击？真是毫无教养。
ala_emboscada_02|EmboscadaEnemiga|Nadie me avisó que hoy había visitas.|No one told me we were expecting guests.|Ninguém me avisou que hoje havia visitas.|没人告诉我今天有客人来。
ala_llegada_01|LlegadaEnemiga|Ahí vienen. Que nadie me tape la vista.|Here they come. Nobody block my view.|Lá vêm eles. Que ninguém tape minha vista.|他们来了。谁也别挡我的视线。
ala_llegada_02|LlegadaEnemiga|Por fin, algo digno de mi alabarda.|At last, something worthy of my halberd.|Finalmente, algo digno da minha alabarda.|终于有配得上我长戟的对手了。
ala_idle_01|IdleTurno|Cuando gustéis... aunque la gloria no espera.|Whenever you like... though glory doesn't wait.|Quando quiserem... embora a glória não espere.|随你们便……不过荣耀可不等人。
ala_idle_02|IdleTurno|Mi pluma pierde la forma con tanta espera.|My feather is losing its shape with all this waiting.|Minha pluma está perdendo a forma com tanta espera.|等这么久，我的羽饰都要塌了。
ala_mata_01|EnemigoDerrotado|Uno más para mi cuenta. Llevo la cuenta, por supuesto.|Another for my tally. I keep count, of course.|Mais um para a minha conta. Estou contando, claro.|又记一笔。我当然在计数。
ala_mata_02|EnemigoDerrotado|Aceptable. Casi tan bueno como lo habría hecho yo.|Acceptable. Almost as good as I would have done.|Aceitável. Quase tão bom quanto eu teria feito.|还行。差不多赶上我的水平了。
ala_muere_01|AliadoDerrotado|¡No! Pagaré su entierro... y su venganza.|No! I'll pay for their burial... and their revenge.|Não! Pagarei o enterro... e a vingança.|不！他的葬礼我来出钱……仇也我来报。
ala_muere_02|AliadoDerrotado|Cerrad filas. Nadie cae sin que lo cobremos.|Close ranks. No one falls without us collecting.|Cerrem fileiras. Ninguém cai sem cobrarmos.|收紧阵线。谁倒下，我们都要讨回来。
ala_refuerzo_01|RefuerzoEnemigo|Más invitados sin invitación.|More uninvited guests.|Mais convidados sem convite.|又来了一批不请自来的客人。
ala_refuerzo_02|RefuerzoEnemigo|Bien. Así la historia sonará mejor.|Good. The story will sound better this way.|Ótimo. Assim a história soará melhor.|很好，这样故事讲起来更精彩。
ala_crit_rec_01|CriticoRecibido|¡Mi coraza! ¿Sabéis cuánto costó?|My cuirass! Do you know what it cost?|Minha couraça! Sabem quanto custou?|我的胸甲！你知道它多贵吗？
ala_crit_rec_02|CriticoRecibido|Un rasguño. Mañana será una cicatriz elegante.|A scratch. Tomorrow it'll be an elegant scar.|Um arranhão. Amanhã será uma cicatriz elegante.|擦伤而已，明天就是一道体面的伤疤。
ala_crit_hecho_01|CriticoRealizado|¿Lo visteis? Decidme que alguien lo vio.|Did you see that? Tell me someone saw that.|Viram isso? Digam que alguém viu.|看见没？告诉我有人看见了。
ala_crit_hecho_02|CriticoRealizado|Así se maneja un asta, plebeyos.|That's how you handle a pole, commoners.|É assim que se maneja uma haste, plebeus.|平民们，长柄兵器就该这么用。
ala_moral_mas_01|MoralAumentaEtapa|Seguidme. Yo marco el paso.|Follow me. I set the pace.|Sigam-me. Eu marco o passo.|跟上我。由我定步调。
ala_moral_mas_02|MoralAumentaEtapa|Esto ya parece una victoria digna de mi apellido.|Now this looks like a victory worthy of my name.|Isto já parece uma vitória digna do meu sobrenome.|这才像配得上我家姓氏的胜利。
ala_moral_menos_01|MoralDisminuyeEtapa|Mantened la fila. Al menos fingid que sabéis.|Hold the line. At least pretend you know how.|Mantenham a fileira. Ao menos finjam que sabem.|守住阵线。至少装作你们会。
ala_moral_menos_02|MoralDisminuyeEtapa|Qué poco elegante se está poniendo esto.|This is becoming terribly inelegant.|Isto está ficando muito deselegante.|局面变得越来越不体面了。
ala_apoyo_01|HabilidadAliadaRecibida|Gracias. Lo mencionaré en mis memorias... al pie.|Thank you. I'll mention it in my memoirs... in a footnote.|Obrigado. Vou mencionar nas minhas memórias... numa nota de rodapé.|谢了。我会在回忆录里提一句……在脚注里。
ala_apoyo_02|HabilidadAliadaRecibida|Bien hecho. Casi a mi altura.|Well done. Almost up to my standard.|Bem feito. Quase à minha altura.|干得好。快赶上我了。
ala_vida_critica_01|VidaCritica|Si caigo, que sea de pie y bien peinado.|If I fall, let it be standing and well groomed.|Se eu cair, que seja de pé e bem penteado.|就算倒下，也要站着、梳得整整齐齐。
ala_vida_critica_02|VidaCritica|Mi padre nunca se enterará de esto.|My father must never hear of this.|Meu pai nunca vai saber disso.|这事绝不能让我父亲知道。
ala_pifia_01|Pifia|El viento. Fue claramente el viento.|The wind. It was clearly the wind.|O vento. Claramente foi o vento.|是风。明明是风的错。
ala_pifia_02|Pifia|Eso fue una finta. Muy avanzada.|That was a feint. A very advanced one.|Isso foi uma finta. Muito avançada.|那是佯攻，非常高深的佯攻。
ala_escapa_01|AliadoEscapa|Una retirada estratégica. Lo contaré con más dignidad.|A strategic retreat. I'll tell it with more dignity.|Uma retirada estratégica. Contarei com mais dignidade.|战略撤退。我会讲得更体面些。
";
}
