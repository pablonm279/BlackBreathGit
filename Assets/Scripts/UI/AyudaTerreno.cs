using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static BitacoraTextos;
using Tono = FichaTooltip.Tono;

internal sealed class AyudaTerreno
{
    private readonly List<Trampa> efectos = new List<Trampa>();
    private readonly List<Trampa> porCasilla = new List<Trampa>();
    private readonly StringBuilder detalle = new StringBuilder();

    internal void Mostrar(FichaTooltip ficha, Casilla destino, Unidad unidad, int coste, string aviso)
    {
        efectos.Clear();
        bool movimiento = coste >= 0 && unidad != null;
        if (movimiento && unidad.bGrande)
        {
            foreach (Casilla casilla in unidad.ObtenerCasillasHuella(destino))
                if (casilla != null && !unidad.EsUnaDeSusCasillas(casilla)) Reunir(casilla, unidad);
        }
        else
            Reunir(destino, movimiento ? unidad : null);

        if (movimiento && unidad is ClaseAlabardero alabardero && !alabardero.PuedeMoverseNormalmente())
        {
            movimiento = false;
            aviso = T("Tras usar Paso al Costado, no puedes volver a moverte de forma normal este turno.", "After using Sidestep, you can't use normal movement for the rest of this turn.",
                "Depois de usar Passo Lateral, você não pode se mover normalmente pelo resto do turno.", "使用侧步后，本回合内无法再进行普通移动。");
        }
        string pie = movimiento ? Movimiento(unidad, coste, destino.Presente != null && destino.Presente != unidad.gameObject) : null;
        if (!string.IsNullOrEmpty(aviso)) pie = pie == null ? aviso : pie + "\n" + aviso;
        if (efectos.Count == 0)
        {
            string obstaculo = destino.Presente != null ? destino.Presente.GetComponent<Obstaculo>()?.ObtenerTextoHover() : null;
            ficha.Mostrar(null, obstaculo, pie, Tono.Normal, EntradaPuntero.Posicion);
            return;
        }

        var paso = movimiento ? unidad.GetComponent<REPRESENTACIONPasoCauteloso>() : null;
        bool cautela = paso != null && !paso.seusoEsteTurno;
        string titulo = null;
        Tono tono = Tono.Normal;
        detalle.Clear();
        foreach (Trampa trampa in efectos)
        {
            var (nombre, texto, tipo) = Describir(trampa, movimiento ? unidad : null, destino.lado);
            string proteccion = null;
            if (movimiento && !trampa.esTrampaFavorable)
            {
                if (unidad.inmunidad_Trampas)
                    proteccion = T("Inmunidad a trampas", "Trap immunity", "Imunidade a armadilhas", "陷阱免疫");
                else if (cautela)
                {
                    cautela = false;
                    proteccion = T("Paso cauteloso evita el efecto al entrar en la casilla", "Careful Step prevents the effect when you enter this tile",
                        "Passo cauteloso evita o efeito ao entrar nesta casa", "谨慎步伐可避免进入此格时触发的效果");
                }
                else if (trampa is TrampaHieloEscarcha && (unidad.TieneTag("Etereo") || unidad.ObtenerResistenciaA(2) >= 50f))
                    proteccion = T("Esta unidad no activa el hielo", "This unit does not trigger the ice",
                        "Esta unidade não ativa o gelo", "此单位不会触发冰陷阱");
            }
            if (proteccion != null)
            {
                tipo = Tono.Protegido;
                if (unidad.inmunidad_Trampas || !trampa.esPersistente)
                    texto = null;
            }
            if (tipo == Tono.Riesgo)
                nombre = T("¡Peligro!", "Danger!", "Perigo!", "危险") + "  ·  " + nombre;
            if (titulo == null)
            {
                titulo = nombre;
                tono = tipo;
            }
            else
            {
                string color = tipo == Tono.Riesgo ? "#FF936F" : tipo == Tono.Favorable ? "#9DE0AA" : "#A7D8EF";
                detalle.Append("\n<b><color=").Append(color).Append('>').Append(nombre).Append("</color></b>\n");
            }
            if (proteccion != null)
                detalle.Append("<b><color=#95D4ED>").Append(proteccion).Append("</color></b>");
            if (proteccion != null && texto != null) detalle.Append("\n");
            detalle.Append(texto);
            if (trampa is TrampaEscape || texto == null) continue;
            detalle.Append("\n<color=#D2C2A8><size=90%>");
            detalle.Append(proteccion != null
                ? T("Se activa si empiezas el turno en esta casilla", "Triggers if you start your turn on this tile", "Ativa se você começar o turno nesta casa", "在此格开始回合时触发")
                : trampa.esPersistente && trampa.intUsos > 1
                ? T("Al entrar y al empezar el turno aquí", "On entry and at the start of your turn here", "Ao entrar e ao começar o turno aqui", "进入此格时和在此格开始回合时都会触发")
                : T("Al entrar", "On entry", "Ao entrar", "进入时"));
            // Hay contadores internos de 100 o 999 para superficies sin límite práctico.
            if (trampa.intUsos > 0 && trampa.intUsos < 100)
                detalle.Append("  ·  ").Append(trampa.intUsos).Append(trampa.intUsos == 1
                    ? T(" uso", " use", " uso", "次") : T(" usos", " uses", " usos", "次"));
            detalle.Append("</size></color>");
        }
        ficha.Mostrar(titulo, detalle.ToString(), pie, tono, EntradaPuntero.Posicion);
    }

    private void Reunir(Casilla casilla, Unidad unidad)
    {
        casilla.GetComponents(porCasilla);
        foreach (var efecto in porCasilla)
            if (efecto != null && efecto.intUsos > 0 && !efectos.Contains(efecto)) efectos.Add(efecto);

        if (!unidad) return;
        foreach (Casilla vecina in casilla.ObtenerCasillasAlrededor(1))
            if (vecina.TryGetComponent(out EcosDivinos eco) && eco.PuedeBuscar(unidad) && !efectos.Contains(eco))
                efectos.Add(eco);
    }

    internal static string DescripcionEco() =>
        T("El eco cura a los aliados heridos y daña a cualquier enemigo que entre en su casilla o en una de las cuatro vecinas ortogonales.",
          "Entering its tile or a tile sharing an edge with it triggers the echo. It heals wounded allies or damages any enemy.",
          "O eco cura aliados feridos e causa dano a qualquer inimigo que entre na casa dele ou em uma das quatro casas ortogonalmente adjacentes.",
          "进入回响所在格或其上下左右相邻格时，回响会治疗受伤的友军或伤害任何敌人。");

    private static string Movimiento(Unidad unidad, int coste, bool intercambio)
    {
        string accion = intercambio ? T("Intercambiar", "Swap", "Trocar", "换位") : T("Mover", "Move", "Mover", "移动");
        string pa = T(" PA", " AP", " PA", " 行动点");
        int actual = Mathf.FloorToInt(unidad.ObtenerAPActual());
        string saldo = actual < coste
            ? "<color=#FF977A>" + (coste - actual == 1 ? T("Falta", "Short by", "Falta", "不足") : T("Faltan", "Short by", "Faltam", "不足")) + " " + (coste - actual) + pa
            : "<color=#FFD695>" + T("Disponibles", "Available", "Disponíveis", "可用") + " " + actual + pa;
        return accion + "  ·  " + coste + pa + "     " + saldo + "</color>";
    }

    private static (string, string, Tono) Describir(Trampa trampa, Unidad unidad, int lado)
    {
        switch (trampa)
        {
            case TrampaFuego:
                return (T("Llamas", "Flames", "Chamas", "火焰"),
                    T("Si fallas Reflejos (CD 12), recibes 4–10 de daño de fuego y ardes durante 2 turnos.",
                      "Fail a Reflex save (DC 12) and take 4–10 fire damage and burn for 2 turns.",
                      "Se falhar em Reflexos (CD 12), sofre 4–10 de dano de fogo e arde por 2 turnos.", "反射豁免（难度12）失败则受到4–10点火焰伤害并燃烧2回合。"), Tono.Riesgo);
            case TrampaBarro:
                return (T("Barro", "Mud", "Lama", "泥地"),
                    T("Al entrar en el barro, pierdes 2 PA además de los que gastaste en moverte.", "After paying the movement cost, you lose another 2 AP when you enter mud.", "Ao entrar na lama, você perde mais 2 PA além dos que gastou para se mover.", "进入泥地时，除移动消耗外还会失去2点行动点。"), Tono.Riesgo);
            case TrampaHieloEscarcha:
                return (T("Trampa de hielo", "Ice trap", "Armadilha de gelo", "冰陷阱"),
                    T("Si fallas Reflejos (CD 14), recibes 2d10 de daño de frío.", "Fail a Reflex save (DC 14) and take 2d10 cold damage.",
                      "Se falhar em Reflexos (CD 14), sofre 2d10 de dano de frio.", "反射豁免（难度14）失败则受到2d10点冰霜伤害。"), Tono.Riesgo);
            case TrampaEnredaderaEspinosa:
                return (T("Enredadera espinosa", "Thorny vines", "Trepadeira espinhosa", "荆棘藤蔓"),
                    T("3–7 de daño. Si fallas Reflejos (CD 14), puedes quedar inmóvil.", "3–7 damage. A failed Reflex save (DC 14) can immobilize you.",
                      "3–7 de dano. Uma falha em Reflexos (CD 14) pode imobilizar você.", "受到3–7点伤害。反射豁免（难度14）失败可能导致定身。"), Tono.Riesgo);
            case TrampaImprovisadaTribal:
                return (T("Trampa improvisada", "Makeshift trap", "Armadilha improvisada", "简易陷阱"),
                    T("3–11 de daño. Si fallas Reflejos (CD 12), pierdes 3 de Defensa durante 3 turnos.",
                      "3–11 damage. Fail a Reflex save (DC 12) and lose 3 Defense for 3 turns.",
                      "3–11 de dano. Se falhar em Reflexos (CD 12), perde 3 de Defesa por 3 turnos.", "受到3–11点伤害。反射豁免（难度12）失败则防御降低3点，持续3回合。"), Tono.Riesgo);
            case TrampaPinchos:
                return (T("Pinchos", "Spikes", "Espinhos", "尖刺"), T("Infligen 3–6 de daño.", "Deal 3–6 damage.", "Causam 3–6 de dano.", "造成3–6点伤害。"), Tono.Riesgo);
            case TrampaFogata:
                return (T("Fogata", "Campfire", "Fogueira", "篝火"), T("Inflige 1–3 de daño de fuego.", "Deals 1–3 fire damage.", "Causa 1–3 de dano de fogo.", "造成1–3点火焰伤害。"), Tono.Riesgo);
            case Abrojo abrojo:
                return (T("Abrojos", "Caltrops", "Estrepes", "铁蒺藜"),
                    string.Format(T("Infligen daño. Si fallas Reflejos (CD {0}), el daño se duplica y sufres Sangrado.",
                        "On a failed Reflex save (DC {0}), damage doubles and you bleed.",
                        "Causam dano. Se falhar em Reflexos (CD {0}), sofre dano dobrado e Sangramento.", "造成伤害。反射豁免（难度{0}）失败则受到双倍伤害并流血。"), abrojo.NIVEL > 2 ? 12 : 11), Tono.Riesgo);
            case TrampaMiradamasacre:
                return (T("Mirada de Masacre", "Gaze of Carnage", "Olhar de Massacre", "屠戮凝视"),
                    T("Si fallas la salvación mental (CD 13), pierdes todos los PA restantes.", "Fail a Mental save (DC 13) and lose all remaining AP.",
                      "Se falhar no teste Mental (CD 13), perde todos os PA restantes.", "心智豁免（难度13）失败则失去所有剩余行动点。"), Tono.Riesgo);
            case TrampaPrimerGolpeAlabardero:
                return (T("Primer golpe", "First strike", "Primeiro golpe", "先攻"),
                    T("El Alabardero ataca a la primera unidad que entre.", "The Halberdier attacks the first unit to enter.",
                      "O Alabardeiro ataca a primeira unidade que entrar.", "戟兵攻击第一个进入的单位。"), Tono.Riesgo);
            case TrampaMasaContaminada:
                return (T("Masa contaminada", "Contaminated mass", "Massa contaminada", "污染物"),
                    T("Cura y potencia a las criaturas de tipo Corrupto. Las demás sufren daño de ácido y, si tienen el estado Corrupto, también daño necrótico.", "Heals and strengthens Corrupt creatures. Other units take acid damage and, if affected by Corruption, also take necrotic damage.",
                      "Cura e fortalece criaturas do tipo Corrupto. As demais sofrem dano de ácido e, se tiverem o estado Corrupto, também sofrem dano necrótico.", "腐化类生物获得治疗和强化。其他单位受到酸性伤害，若处于腐化状态，还会受到死灵伤害。"),
                    unidad != null && unidad.TieneTag("Corrupto") ? Tono.Favorable : Tono.Riesgo);
            case TrampaEscape:
                return (T("Vía de escape", "Escape route", "Rota de fuga", "逃生路线"),
                    T("Desde aquí puedes escapar de la batalla.", "You can escape the battle from here.", "Daqui você pode fugir da batalha.", "可以从这里逃离战斗。"), Tono.Favorable);
            case TrampaEscudoFe:
                return (T("Escudo de fe", "Shield of faith", "Escudo da fé", "信仰之盾"),
                    T("Otorga Barrera y mejora las tiradas de salvación.", "Grants Barrier and improves saving throws.",
                      "Concede Barreira e melhora os testes de resistência.", "获得屏障并提高豁免检定。"), Tono.Favorable);
            case TrampaBombaHumo:
                return (T("Humo", "Smoke", "Fumaça", "烟雾"), T("Oculta a la unidad que entre.", "Hides the entering unit.", "Oculta a unidade que entrar.", "使进入的单位隐蔽。"), Tono.Favorable);
            case TrampaNidoDefensivo:
                return (T("Puesto de tiro", "Firing position", "Posto de tiro", "射击阵地"),
                    T("+1 al Ataque y a la Defensa.", "+1 Attack and Defense.", "+1 de Ataque e Defesa.", "攻击和防御各提高1点。"), Tono.Favorable);
            case TrampaAlientoNegro:
                return (T("Restos de Aliento Negro", "Black Breath remnants", "Restos de Respiro Negro", "黑息残迹"),
                    T("Recuperas 12 de Vida y mejoras tu Ataque y tus salvaciones de Fortaleza y Mental.", "Restores 12 HP and boosts Attack, Fortitude saves and Mental saves.",
                      "Recupera 12 de Vida e aumenta o Ataque e as salvaguardas de Fortitude e Mental.", "恢复12点生命，提高攻击、坚韧豁免和心智豁免。"), Tono.Favorable);
            case ResiduoEnergetico:
                return (T("Residuo energético", "Energy residue", "Resíduo energético", "能量残留"),
                    T("Otorga PA y daño arcano adicional. Cura al Canalizador, pero hiere a otras unidades.", "Grants AP and bonus arcane damage. Heals the Channeler but hurts other units.",
                      "Concede PA e dano arcano adicional. Cura o Canalizador, mas fere outras unidades.", "获得行动点及额外奥术伤害。治疗引导者，但伤害其他单位。"),
                    unidad is ClaseCanalizador ? Tono.Favorable : Tono.Riesgo);
            case EcosDivinos:
                return (T("Eco divino", "Divine echo", "Eco divino", "神圣回响"),
                    DescripcionEco(),
                    trampa.unidadCreadora?.CasillaPosicion?.lado == lado ? Tono.Favorable : Tono.Riesgo);
            case VigilanciaTrampa:
                return (T("Vigilancia", "Overwatch", "Vigilância", "警戒"),
                    T("El Explorador puede disparar a quien entre aquí.", "The Ranger can shoot units entering this tile.",
                      "O Explorador pode disparar contra quem entrar aqui.", "游侠可射击进入此格的单位。"), Tono.Normal);
            case TrampaZonaControl:
                return (trampa.ObtenerTextoHover(), T("Si un enemigo entra en esta casilla durante su turno, el Alabardero puede atacarlo.",
                    "The Halberdier can attack any enemy that enters this tile on its own turn.", "Se um inimigo entrar nesta casa durante o próprio turno, o Alabardeiro pode atacá-lo.",
                    "敌人在自己的回合内进入此格时，长戟兵可以攻击该敌人。"), Tono.Normal);
            default:
                return (T("Efecto de casilla", "Tile effect", "Efeito da casa", "地格效果"), trampa.ObtenerTextoHover() ?? BitacoraTextos.Existente(trampa.nombre), Tono.Normal);
        }
    }
}
