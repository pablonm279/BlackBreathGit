using UnityEngine;

// Ultimas palabras de un caido. Si el jugador las escribio (Personaje.UltimasPalabras, desde el menu de personaje)
// se usan esas; si no, al morir se sortea una de 3 propias de su clase. El Obituario guarda el indice sorteado
// para mostrarla siempre en el idioma actual.
public static class UltimasPalabras
{
    public const int MaxCaracteres = 140;
    public const int VariantesPorClase = 3;

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    // Se llama al registrar la caida en el Obituario.
    public static void AsignarAlRegistro(ObituarioRegistroSaveData registro, Personaje personaje)
    {
        if (registro == null || personaje == null)
        {
            return;
        }

        string propias = Limpiar(personaje.UltimasPalabras);
        if (!string.IsNullOrEmpty(propias))
        {
            registro.ultimasPalabrasPropias = propias;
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

        if (!string.IsNullOrEmpty(registro.ultimasPalabrasPropias))
        {
            return registro.ultimasPalabrasPropias;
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
        variante = Mathf.Clamp(variante, 0, VariantesPorClase - 1);
        switch (idClase)
        {
            case 1: // Caballero
                switch (variante)
                {
                    case 0: return T("Mantened la línea... también sin mí.", "Hold the line... without me, too.",
                        "Mantenham a linha... sem mim também.", "守住阵线……没有我也要守住。");
                    case 1: return T("Decidle a mi señor que no retrocedí.", "Tell my lord I did not fall back.",
                        "Digam ao meu senhor que eu não recuei.", "告诉我的领主，我没有后退。");
                    default: return T("Cumplí mi juramento... ahora dejadme descansar.", "I kept my oath... now let me rest.",
                        "Cumpri meu juramento... agora deixem-me descansar.", "我守住了誓言……现在，让我歇息吧。");
                }
            case 2: // Explorador
                switch (variante)
                {
                    case 0: return T("Seguid el río hacia el este. No os perdáis.", "Follow the river east. Don't lose your way.",
                        "Sigam o rio para o leste. Não se percam.", "沿着河往东走。别迷路。");
                    case 1: return T("Qué silencio... hasta el bosque se calló.", "So quiet... even the forest has gone still.",
                        "Que silêncio... até a floresta se calou.", "好安静……连森林都沉默了。");
                    default: return T("Guardad mi arco. Que alguien vuelva a tensarlo.", "Keep my bow. Let someone draw it again.",
                        "Guardem meu arco. Que alguém volte a retesá-lo.", "收好我的弓。让别人再把它拉开。");
                }
            case 3: // Purificadora
                switch (variante)
                {
                    case 0: return T("No lloréis. La Luz no me abandona ahora.", "Do not weep. The Light will not forsake me now.",
                        "Não chorem. A Luz não me abandona agora.", "别哭。圣光此刻不会离弃我。");
                    case 1: return T("Rezad también por ellos... por los que nos hicieron esto.", "Pray for them too... for those who did this to us.",
                        "Rezem por eles também... pelos que nos fizeram isso.", "也为他们祈祷吧……为那些这样对我们的人。");
                    default: return T("Ya veo el amanecer. Es más cálido de lo que creía.", "I can see the dawn. It is warmer than I thought.",
                        "Já vejo o amanhecer. É mais quente do que eu pensava.", "我看见黎明了。比我想象的还要温暖。");
                }
            case 4: // Acechador
                switch (variante)
                {
                    case 0: return T("Nadie me vio llegar... y nadie me verá irme.", "No one saw me come... and no one will see me go.",
                        "Ninguém me viu chegar... e ninguém vai me ver partir.", "没人看见我来……也不会有人看见我走。");
                    case 1: return T("Me quedó una deuda por cobrar. Cobradla por mí.", "I had a debt left to collect. Collect it for me.",
                        "Ficou uma dívida para cobrar. Cobrem por mim.", "我还有一笔账没收。替我去收。");
                    default: return T("Las sombras siempre fueron mejor compañía... hasta hoy.", "The shadows were always better company... until today.",
                        "As sombras sempre foram melhor companhia... até hoje.", "阴影一直是更好的同伴……直到今天。");
                }
            case 5: // Canalizador
                switch (variante)
                {
                    case 0: return T("Lo siento... el poder ya no me responde.", "I'm sorry... the power no longer answers me.",
                        "Desculpem... o poder já não me responde.", "对不起……力量已经不再回应我了。");
                    case 1: return T("Escribid lo que vi. Alguien tiene que entenderlo.", "Write down what I saw. Someone has to understand it.",
                        "Escrevam o que eu vi. Alguém precisa entender.", "把我看到的写下来。总得有人弄明白。");
                    default: return T("Siento la corriente... me está llamando.", "I feel the current... it is calling me.",
                        "Sinto a corrente... ela está me chamando.", "我感觉到那股洪流……它在召唤我。");
                }
            case 6: // Duelista
                switch (variante)
                {
                    case 0: return T("Un último tocado... y fue para ellos.", "One last touch... and it went to them.",
                        "Um último toque... e foi para eles.", "最后一击……却是他们得了分。");
                    case 1: return T("Nunca supe perder con elegancia. No voy a empezar ahora.", "I never knew how to lose gracefully. I won't start now.",
                        "Nunca soube perder com elegância. Não vou começar agora.", "我从来不懂得体面地认输。现在也不打算学。");
                    default: return T("Brindad por mí. Y que el vino sea bueno.", "Drink to me. And make it a good wine.",
                        "Brindem por mim. E que o vinho seja bom.", "为我干杯吧。酒要好酒。");
                }
            default:
                switch (variante)
                {
                    case 0: return T("Seguid adelante. No os detengáis por mí.", "Keep going. Don't stop for me.",
                        "Sigam em frente. Não parem por mim.", "继续前进。别为我停下。");
                    case 1: return T("Decidles en casa... que lo intenté.", "Tell them back home... that I tried.",
                        "Digam lá em casa... que eu tentei.", "告诉家里人……我尽力了。");
                    default: return T("Hace frío... ¿ya es de noche?", "It's cold... is it night already?",
                        "Está frio... já é noite?", "好冷……天已经黑了吗？");
                }
        }
    }
}
