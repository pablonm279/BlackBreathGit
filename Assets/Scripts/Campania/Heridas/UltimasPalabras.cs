using UnityEngine;

// Ultimas palabras de un caido: siempre propias de su clase. Al morir se sortea una de las 8 de su clase y el
// Obituario guarda el indice sorteado para mostrarla siempre en el idioma actual. Lo que escribe el jugador
// es otra cosa: el epitafio (ver AvisoMuerteUI).
public static class UltimasPalabras
{
    public const int MaxCaracteres = 140;
    public const int VariantesPorClase = 8;

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    // Se llama al registrar la caida en el Obituario.
    public static void AsignarAlRegistro(ObituarioRegistroSaveData registro, Personaje personaje)
    {
        if (registro == null || personaje == null)
        {
            return;
        }

        registro.ultimasPalabrasVariante = Random.Range(0, VariantesPorClase) + 1;
    }

    // Texto a mostrar ("" si el registro es de una partida anterior al sistema).
    public static string DelRegistro(ObituarioRegistroSaveData registro)
    {
        if (registro == null)
        {
            return string.Empty;
        }

        return registro.ultimasPalabrasVariante > 0
            ? DeClase(registro.idClase, registro.ultimasPalabrasVariante - 1)
            : string.Empty;
    }

    // «...», últimas palabras de X.
    public static string LineaBitacora(ObituarioRegistroSaveData registro)
    {
        string palabras = DelRegistro(registro);
        if (string.IsNullOrEmpty(palabras))
        {
            return string.Empty;
        }

        return T("«" + palabras + "» Fueron las últimas palabras de " + registro.nombre + ".",
            "\"" + palabras + "\" Those were " + registro.nombre + "'s last words.",
            "«" + palabras + "» Foram as últimas palavras de " + registro.nombre + ".",
            "“" + palabras + "”这是" + registro.nombre + "的遗言。");
    }

    public static string Limpiar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        string limpio = texto.Replace("\r", " ").Replace("\n", " ").Replace("<", string.Empty).Replace(">", string.Empty).Trim();
        return limpio.Length > MaxCaracteres ? limpio.Substring(0, MaxCaracteres) : limpio;
    }

    public static string DeClase(int idClase, int variante)
    {
        Frase[] frases = idClase >= 1 && idClase <= 7 ? FrasesPorClase[idClase] : FrasesPorClase[0];
        Frase f = frases[Mathf.Clamp(variante, 0, frases.Length - 1)];
        return T(f.es, f.en, f.pt, f.zh);
    }

    private readonly struct Frase
    {
        public readonly string es, en, pt, zh;
        public Frase(string es, string en, string pt, string zh) { this.es = es; this.en = en; this.pt = pt; this.zh = zh; }
    }

    private static Frase F(string es, string en, string pt, string zh) => new Frase(es, en, pt, zh);

    // Indice 0 = generica (sin clase); 1..7 = IDClase. El orden importa: el Obituario guarda la posicion sorteada,
    // asi que las frases nuevas van siempre al final.
    private static readonly Frase[][] FrasesPorClase =
    {
        new[] // Generica
        {
            F("Seguid adelante. No os detengáis por mí.", "Keep going. Don't stop for me.",
                "Sigam em frente. Não parem por mim.", "继续前进。别为我停下。"),
            F("Decidles en casa... que lo intenté.", "Tell them back home... that I tried.",
                "Digam lá em casa... que eu tentei.", "告诉家里人……我尽力了。"),
            F("Hace frío... ¿ya es de noche?", "It's cold... is it night already?",
                "Está frio... já é noite?", "好冷……天已经黑了吗？"),
            F("Cuidad de los civiles.", "Look after the civilians.",
                "Cuidem dos civis.", "照顾好平民。"),
            F("No quiero morir aquí...", "I don't want to die here...",
                "Não quero morrer aqui...", "我不想死在这里……"),
            F("Al menos... llegué hasta aquí.", "At least... I made it this far.",
                "Pelo menos... cheguei até aqui.", "至少……我走到了这里。"),
            F("Recordadme cuando lleguéis.", "Remember me when you get there.",
                "Lembrem-se de mim quando chegarem.", "到了那里，记得我。"),
            F("Ya no duele.", "It doesn't hurt anymore.",
                "Já não dói.", "已经不疼了。"),
        },
        new[] // 1 Caballero
        {
            F("Mantened la línea... también sin mí.", "Hold the line... without me, too.",
                "Mantenham a linha... sem mim também.", "守住阵线……没有我也要守住。"),
            F("Decidle a mi señor que no retrocedí.", "Tell my lord I did not fall back.",
                "Digam ao meu senhor que eu não recuei.", "告诉我的领主，我没有后退。"),
            F("Cumplí mi juramento... ahora dejadme descansar.", "I kept my oath... now let me rest.",
                "Cumpri meu juramento... agora deixem-me descansar.", "我守住了誓言……现在，让我歇息吧。"),
            F("No retrocedí ni un paso. Que eso se sepa.", "I did not yield a single step. Let that be known.",
                "Não recuei nem um passo. Que todos saibam.", "我一步也没有退。让大家都知道。"),
            F("Protegedlos... por mí.", "Protect them... for me.",
                "Protejam-nos... por mim.", "替我……保护好他们。"),
            F("Juré llegar hasta el final. Perdonadme.", "I swore to see it through to the end. Forgive me.",
                "Jurei ir até o fim. Perdoem-me.", "我发誓要走到最后。原谅我。"),
            F("Sangré con honor.", "I bled with honour.",
                "Sangrei com honra.", "我为荣誉流尽了血。"),
            F("Que mi nombre no se borre del estandarte.", "Let my name never fade from the banner.",
                "Que meu nome não se apague do estandarte.", "别让我的名字从旗帜上消失。"),
        },
        new[] // 2 Explorador
        {
            F("Seguid el vuelo de los pájaros. No os perdáis.", "Follow the flight of the birds. Don't lose your way.",
                "Sigam o voo dos pássaros. Não se percam.", "跟着飞鸟的方向走。别迷路。"),
            F("Qué silencio... hasta el bosque se calló.", "So quiet... even the forest has gone still.",
                "Que silêncio... até a floresta se calou.", "好安静……连森林都沉默了。"),
            F("Guardad mi arco. Que alguien vuelva a tensarlo.", "Keep my bow. Let someone draw it again.",
                "Guardem meu arco. Que alguém volte a retesá-lo.", "收好我的弓。让别人再把它拉开。"),
            F("Las huellas siguen hacia el este... seguidlas.", "The tracks keep heading east... follow them.",
                "As pegadas seguem para o leste... sigam-nas.", "足迹一直往东……跟着它们走。"),
            F("Enterradme bajo un árbol. Uno alto.", "Bury me beneath a tree. A tall one.",
                "Enterrem-me debaixo de uma árvore. Uma alta.", "把我埋在树下。一棵高高的树。"),
            F("Huele a lluvia... siempre me gustó ese olor.", "It smells like rain... I always loved that smell.",
                "Cheira a chuva... sempre gostei desse cheiro.", "有雨的味道……我一直喜欢这个味道。"),
            F("Desde aquí se ven todas las estrellas.", "From here you can see every star.",
                "Daqui dá para ver todas as estrelas.", "从这里能看到所有的星星。"),
            F("Nunca me perdí en un bosque. Qué ironía.", "I never got lost in a forest. How ironic.",
                "Nunca me perdi numa floresta. Que ironia.", "我从没在森林里迷过路。真讽刺。"),
        },
        new[] // 3 Purificadora
        {
            F("No lloréis. La Luz no me abandona ahora.", "Do not weep. The Light will not forsake me now.",
                "Não chorem. A Luz não me abandona agora.", "别哭。圣光此刻不会离弃我。"),
            F("Rezad también por ellos... por los que nos hicieron esto.", "Pray for them too... for those who did this to us.",
                "Rezem por eles também... pelos que nos fizeram isso.", "也为他们祈祷吧……为那些这样对我们的人。"),
            F("Ya veo el amanecer. Es más cálido de lo que creía.", "I can see the dawn. It is warmer than I thought.",
                "Já vejo o amanhecer. É mais quente do que eu pensava.", "我看见黎明了。比我想象的还要温暖。"),
            F("Que la Luz purifique lo que yo no pude.", "May the Light cleanse what I could not.",
                "Que a Luz purifique o que eu não pude.", "愿圣光净化我未能净化之物。"),
            F("Tengo fe... incluso ahora.", "I have faith... even now.",
                "Tenho fé... mesmo agora.", "我仍有信仰……即使是现在。"),
            F("No temáis por mí. Temed por los que quedan en la oscuridad.", "Do not fear for me. Fear for those left in the dark.",
                "Não temam por mim. Temam pelos que ficam na escuridão.", "别为我担心。为那些留在黑暗中的人担心吧。"),
            F("Os perdono. A todos.", "I forgive you. All of you.",
                "Eu perdoo vocês. A todos.", "我原谅你们。所有人。"),
            F("Mi última plegaria es para vosotros.", "My last prayer is for you.",
                "Minha última prece é para vocês.", "我最后的祈祷献给你们。"),
        },
        new[] // 4 Acechador
        {
            F("Nadie me vio llegar... y nadie me verá irme.", "No one saw me come... and no one will see me go.",
                "Ninguém me viu chegar... e ninguém vai me ver partir.", "没人看见我来……也不会有人看见我走。"),
            F("Me quedó una deuda por cobrar. Cobradla por mí.", "I had a debt left to collect. Collect it for me.",
                "Ficou uma dívida para cobrar. Cobrem por mim.", "我还有一笔账没收。替我去收。"),
            F("Las sombras siempre fueron mejor compañía... hasta hoy.", "The shadows were always better company... until today.",
                "As sombras sempre foram melhor companhia... até hoje.", "阴影一直是更好的同伴……直到今天。"),
            F("Nunca supisteis mi verdadero nombre. Mejor así.", "You never knew my real name. Better that way.",
                "Vocês nunca souberam meu nome verdadeiro. Melhor assim.", "你们从来不知道我的真名。这样也好。"),
            F("Silencio... así es como se muere bien.", "Silence... that is how one dies well.",
                "Silêncio... é assim que se morre bem.", "安静……这才是好好死去的方式。"),
            F("Ni siquiera lo vi venir. Qué vergüenza.", "I didn't even see it coming. How embarrassing.",
                "Nem vi chegar. Que vergonha.", "我甚至没看见它来。真丢人。"),
            F("Contad hasta diez... y luego olvidadme.", "Count to ten... and then forget me.",
                "Contem até dez... e depois me esqueçam.", "数到十……然后忘了我。"),
            F("Al final, la sombra me alcanzó a mí.", "In the end, the shadow caught up with me.",
                "No fim, a sombra me alcançou.", "到头来，阴影追上了我。"),
        },
        new[] // 5 Canalizador
        {
            F("Lo siento... el poder ya no me responde.", "I'm sorry... the power no longer answers me.",
                "Desculpem... o poder já não me responde.", "对不起……力量已经不再回应我了。"),
            F("Escribid lo que vi. Alguien tiene que entenderlo.", "Write down what I saw. Someone has to understand it.",
                "Escrevam o que eu vi. Alguém precisa entender.", "把我看到的写下来。总得有人弄明白。"),
            F("Siento la corriente... me está llamando.", "I feel the current... it is calling me.",
                "Sinto a corrente... ela está me chamando.", "我感觉到那股洪流……它在召唤我。"),
            F("Las voces... por fin se callan.", "The voices... are finally quiet.",
                "As vozes... finalmente se calaram.", "那些声音……终于安静了。"),
            F("Tanto poder... y no fue suficiente.", "So much power... and it wasn't enough.",
                "Tanto poder... e não foi suficiente.", "如此强大的力量……却还是不够。"),
            F("No dejéis que nadie lea mis notas.", "Don't let anyone read my notes.",
                "Não deixem ninguém ler minhas anotações.", "别让任何人读我的笔记。"),
            F("Ahora lo entiendo todo... qué tarde.", "Now I understand everything... too late.",
                "Agora entendo tudo... tarde demais.", "现在我全明白了……太迟了。"),
            F("Devuelvo lo que tomé prestado.", "I return what I borrowed.",
                "Devolvo o que tomei emprestado.", "我归还借来的一切。"),
        },
        new[] // 6 Duelista
        {
            F("Un último corte... y fue para ellos.", "One last cut... and it went to them.",
                "Um último corte... e foi para eles.", "最后一刀……却是他们的。"),
            F("Nunca supe perder con elegancia. No voy a empezar ahora.", "I never knew how to lose gracefully. I won't start now.",
                "Nunca soube perder com elegância. Não vou começar agora.", "我从来不懂得体面地认输。现在也不打算学。"),
            F("Brindad por mí. Y que el vino sea bueno.", "Drink to me. And make it a good wine.",
                "Brindem por mim. E que o vinho seja bom.", "为我干杯吧。酒要好酒。"),
            F("Mandad cartas a mi familia... si viven.", "Send letters to my family... if they still live.",
                "Mandem cartas à minha família... se ainda estiverem vivos.", "给我的家人寄信吧……如果他们还活着。"),
            F("Qué final tan poco elegante.", "What an inelegant ending.",
                "Que final tão deselegante.", "多么不体面的结局。"),
            F("Una reverencia más... no, no puedo levantarme.", "One more bow... no, I can't get up.",
                "Mais uma reverência... não, não consigo me levantar.", "再鞠一躬……不行，我站不起来了。"),
            F("Al menos morí con estilo, ¿no?", "At least I died with style, didn't I?",
                "Pelo menos morri com estilo, não?", "至少我死得有风度，对吧？"),
            F("Que me recuerden por mis victorias... no por esto.", "Remember me for my victories... not for this.",
                "Lembrem-se de mim pelas minhas vitórias... não por isto.", "记住我的胜利……而不是这一幕。"),
        },
        new[] // 7 Alabardero
        {
            F("Mi apellido... que lo escriban bien.", "My family name... make sure they spell it right.",
                "Meu sobrenome... que o escrevam direito.", "我的姓氏……可别写错了。"),
            F("Mantuve la fila. Decidles que mantuve la fila.", "I held the line. Tell them I held the line.",
                "Mantive a fileira. Digam que mantive a fileira.", "我守住了阵线。告诉他们，我守住了。"),
            F("Pagad el banquete con lo que quede en mi bolsa.", "Pay for the feast with whatever is left in my purse.",
                "Paguem o banquete com o que restar na minha bolsa.", "用我钱袋里剩下的钱办场宴席吧。"),
            F("Ni siquiera se me cayó el sombrero.", "My hat didn't even fall off.",
                "Nem o chapéu me caiu.", "我的帽子都没掉。"),
            F("Que nadie toque mi alabarda. Nadie la merece.", "No one touches my halberd. No one deserves it.",
                "Que ninguém toque na minha alabarda. Ninguém a merece.", "谁也别碰我的长戟。没人配得上它。"),
            F("Esto no estaba en el contrato de mi padre.", "This was not in my father's contract.",
                "Isto não estava no contrato do meu pai.", "这可不在我父亲的契约里。"),
            F("Admitidlo... fui el mejor de todos.", "Admit it... I was the best of you all.",
                "Admitam... eu fui o melhor de todos.", "承认吧……我是你们中最好的。"),
            F("Qué vulgar... morir en el barro.", "How vulgar... to die in the mud.",
                "Que vulgar... morrer na lama.", "多么粗俗……竟死在泥里。"),
        },
    };
}
