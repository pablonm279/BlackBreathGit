using System;
using System.Collections.Generic;
using UnityEngine;

// Habilidades de cada enemigo tal como se muestran en el Bestiario (nivel de conocimiento 4).
// Los numeros de combate de las habilidades enemigas viven dentro de cada script IA (no hay una tabla central),
// asi que aca se transcriben a mano. Al agregar o cambiar una habilidad enemiga hay que actualizar esta tabla.
// Enemigos sin entrada aca muestran "habilidades aun sin catalogar" en su ficha.
// Clave = id del enemigo (nombre del prefab). Cargados: todos los del catalogo (Bandidos, Corrompidos, Subterraneos,
// Vengadores, Bosque de los Lamentos, Zarkil, Kale'Tav, Salvajes). Los datos salen de los scripts IA de cada enemigo.
public enum AtributoAtaqueBestiario
{
    Ninguno = 0,
    Fuerza = 1,
    Agilidad = 2,
    Poder = 3
}

public sealed class BestiarioHabilidadInfo
{
    public string nombre;                // nombre original (se traduce con el sistema de traduccion del juego)
    public int costoAP;
    public bool melee;                   // cuerpo a cuerpo
    public int alcance;                  // casillas (solo a distancia)
    public bool reaccion;
    public bool pasiva;
    public int enfriamiento;             // turnos
    public AtributoAtaqueBestiario atributo;
    public int bonusAtaque;              // modificador propio de la habilidad (se suma al atributo)
    public int dados, caras, plano;      // dano de un golpe normal: dados d caras + plano (dados 0 = sin dano)
    public int tipoDanio;                // 1 cortante, 2 perforante, 3 contundente, 4 fuego, 5 hielo, 6 rayo, 7 acido, 8 arcano, 9 necro, 10 verdadero, 11 divino
    public Func<string> efecto;          // descripcion breve ya traducida

    public bool HaceDanio => tipoDanio > 0 && (dados > 0 || plano > 0);
    public bool Ataca => atributo != AtributoAtaqueBestiario.Ninguno;
    public int DanioMinimo => dados + plano;
    public int DanioMaximo => dados * caras + plano;
}

public static class BestiarioHabilidades
{
    private static Dictionary<string, List<BestiarioHabilidadInfo>> tabla;

    public static IReadOnlyList<BestiarioHabilidadInfo> Obtener(string idEnemigo)
    {
        if (tabla == null)
        {
            tabla = Construir();
        }

        tabla.TryGetValue(idEnemigo ?? string.Empty, out List<BestiarioHabilidadInfo> lista);
        return lista;
    }

    // Valor de ataque mostrado: atributo del enemigo + modificador de la habilidad (a eso se suma 1d20 en combate).
    public static int ValorAtaque(BestiarioHabilidadInfo habilidad, BestiarioCatalogo.Entrada ficha)
    {
        float atributo = 0f;
        if (ficha != null)
        {
            switch (habilidad.atributo)
            {
                case AtributoAtaqueBestiario.Fuerza: atributo = ficha.fuerza; break;
                case AtributoAtaqueBestiario.Agilidad: atributo = ficha.agilidad; break;
                case AtributoAtaqueBestiario.Poder: atributo = ficha.poder; break;
            }
        }

        return Mathf.RoundToInt(atributo) + habilidad.bonusAtaque;
    }


    private const AtributoAtaqueBestiario Fu = AtributoAtaqueBestiario.Fuerza;
    private const AtributoAtaqueBestiario Ag = AtributoAtaqueBestiario.Agilidad;
    private const AtributoAtaqueBestiario Ni = AtributoAtaqueBestiario.Ninguno;

    // nombre, PA, alcance (0 = no aplica), cuerpo a cuerpo, atributo de ataque, bonus de ataque, dados, caras, plano, tipo de dano, efecto, enfriamiento
    private static BestiarioHabilidadInfo H(string nombre, int ap, int alcance, bool melee, AtributoAtaqueBestiario atributo, int bonus,
        int dados, int caras, int plano, int tipoDanio, Func<string> efecto, int enfriamiento = 0)
    {
        return new BestiarioHabilidadInfo
        {
            nombre = nombre, costoAP = ap, alcance = alcance, melee = melee, atributo = atributo, bonusAtaque = bonus,
            dados = dados, caras = caras, plano = plano, tipoDanio = tipoDanio, efecto = efecto, enfriamiento = enfriamiento
        };
    }

    private static BestiarioHabilidadInfo P(string nombre, Func<string> efecto)
    {
        return new BestiarioHabilidadInfo { nombre = nombre, pasiva = true, efecto = efecto };
    }

    private static void Pas(Dictionary<string, List<BestiarioHabilidadInfo>> datos, string id, params BestiarioHabilidadInfo[] pasivas)
    {
        datos[id].AddRange(pasivas);
    }

    private static BestiarioHabilidadInfo R(string nombre, Func<string> efecto)
    {
        return new BestiarioHabilidadInfo { nombre = nombre, reaccion = true, efecto = efecto };
    }

    private static Func<string> E(string es, string en, string pt, string zh)
    {
        return () => BitacoraTextos.T(es, en, pt, zh);
    }

    private static string Sv(int tipo)
    {
        return tipo == 1 ? BitacoraTextos.Fortaleza : tipo == 2 ? BitacoraTextos.Reflejos : BitacoraTextos.Mental;
    }

    // "Si impacta: salvacion de X (CD n) o <consecuencia>."
    private static Func<string> Golpe(int salvacion, int cd, string es, string en, string pt, string zh)
    {
        return () => BitacoraTextos.T(
            "Si impacta: salvación de " + Sv(salvacion) + " (CD " + cd + ") o " + es + ".",
            "On a hit: " + Sv(salvacion) + " save (DC " + cd + ") or " + en + ".",
            "Se acertar: teste de " + Sv(salvacion) + " (CD " + cd + ") ou " + pt + ".",
            "命中时：" + Sv(salvacion) + "豁免（难度" + cd + "），失败则" + zh + "。");
    }

    // "Salvacion de X (CD n) o <consecuencia>." (sin tirada de ataque)
    private static Func<string> Salv(int salvacion, int cd, string es, string en, string pt, string zh)
    {
        return () => BitacoraTextos.T(
            "Salvación de " + Sv(salvacion) + " (CD " + cd + ") o " + es + ".",
            Sv(salvacion) + " save (DC " + cd + ") or " + en + ".",
            "Teste de " + Sv(salvacion) + " (CD " + cd + ") ou " + pt + ".",
            Sv(salvacion) + "豁免（难度" + cd + "），失败则" + zh + "。");
    }

    private static BestiarioHabilidadInfo RV()
    {
        return R("Aliento Negro", E(
            "Reacción: al morir deja restos de Aliento Negro en el campo (quien los pise recupera 12 de vida y gana +3 Fortaleza, +3 Mental y +1 Ataque).",
            "Reaction: on death it leaves Black Breath remnants on the field (whoever steps on them heals 12 and gains +3 Fortitude, +3 Mental and +1 Attack).",
            "Reação: ao morrer deixa restos de Respiro Negro no campo (quem pisar recupera 12 de vida e ganha +3 Fortitude, +3 Mental e +1 Ataque).",
            "反应：死亡时在场上留下黑息残迹（踩上者恢复12生命，坚韧+3，心智+3，攻击+1）。"));
    }

    private static BestiarioHabilidadInfo RLobo()
    {
        return R("Muerte de manada", E(
            "Reacción: al morir enfurece a otros Lobos Espectrales (+15% de daño, -1 Defensa).",
            "Reaction: on death it enrages other Spectral Wolves (+15% damage, -1 Defense).",
            "Reação: ao morrer enfurece outros Lobos Espectrais (+15% de dano, -1 Defesa).",
            "反应：死亡时激怒其他幽灵狼（伤害+15%，防御-1）。"));
    }

    private static Dictionary<string, List<BestiarioHabilidadInfo>> Construir()
    {
        var datos = new Dictionary<string, List<BestiarioHabilidadInfo>>();

        // ---- Bandidos ----
        datos["PerroAdiestrado"] = new List<BestiarioHabilidadInfo>
        {
            new BestiarioHabilidadInfo
            {
                nombre = "Mordida Perro Adiestrado", costoAP = 2, melee = true,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = 0, dados = 2, caras = 6, plano = 2, tipoDanio = 1,
                efecto = () => BitacoraTextos.T(
                    "Si impacta, el objetivo debe superar una salvación de Fortaleza (CD 12) o queda inmovilizado y sangrando.",
                    "On a hit, the target must pass a Fortitude save (DC 12) or be immobilized and bleeding.",
                    "Se acertar, o alvo deve passar num teste de Fortitude (CD 12) ou ficará imobilizado e sangrando.",
                    "命中时目标须通过坚韧豁免（难度12），否则被定身并流血。")
            }
        };

        datos["RufianConBallesta"] = new List<BestiarioHabilidadInfo>
        {
            new BestiarioHabilidadInfo
            {
                nombre = "Tiro de Ballesta", costoAP = 3, alcance = 4,
                atributo = AtributoAtaqueBestiario.Agilidad, bonusAtaque = 0, dados = 2, caras = 8, plano = 3, tipoDanio = 2,
                efecto = () => BitacoraTextos.T(
                    "Virote de ballesta contra un objetivo a distancia.",
                    "A crossbow bolt against a distant target.",
                    "Virote de besta contra um alvo distante.",
                    "用弩箭射击远处的目标。")
            },
            new BestiarioHabilidadInfo
            {
                nombre = "Empujón Rufián", costoAP = 1, melee = true, enfriamiento = 3,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = 0, dados = 3, caras = 6, plano = 4, tipoDanio = 3,
                efecto = () => BitacoraTextos.T(
                    "Si impacta, el objetivo debe superar una salvación de Fortaleza (CD 14) o es empujado 2 casillas.",
                    "On a hit, the target must pass a Fortitude save (DC 14) or be pushed back 2 tiles.",
                    "Se acertar, o alvo deve passar num teste de Fortitude (CD 14) ou será empurrado 2 casas.",
                    "命中时目标须通过坚韧豁免（难度14），否则被推开2格。")
            }
        };

        datos["RufianConMazo"] = new List<BestiarioHabilidadInfo>
        {
            new BestiarioHabilidadInfo
            {
                nombre = "Mazo Rufián", costoAP = 2, melee = true,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = -2, dados = 3, caras = 8, plano = 5, tipoDanio = 3,
                efecto = () => BitacoraTextos.T(
                    "Golpe pesado con mazo: difícil de acertar, pero muy dañino.",
                    "A heavy mace blow: hard to land, but very damaging.",
                    "Golpe pesado de maça: difícil de acertar, mas muito danoso.",
                    "沉重的锤击：难以命中，但伤害极高。")
            }
        };

        datos["RufianEspadachin"] = new List<BestiarioHabilidadInfo>
        {
            new BestiarioHabilidadInfo
            {
                nombre = "Tajo de Espada Larga", costoAP = 3, melee = true,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = 1, dados = 2, caras = 8, plano = 3, tipoDanio = 2,
                efecto = () => BitacoraTextos.T(
                    "Tajo con espada larga. Un crítico suma daño extra.",
                    "A long sword slash. A critical hit adds extra damage.",
                    "Golpe de espada longa. Um crítico soma dano extra.",
                    "长剑斩击。暴击会造成额外伤害。")
            },
            new BestiarioHabilidadInfo
            {
                nombre = "Daga Rasante", costoAP = 3, alcance = 6,
                atributo = AtributoAtaqueBestiario.Agilidad, bonusAtaque = -1, dados = 1, caras = 6, plano = 3, tipoDanio = 2,
                efecto = () => BitacoraTextos.T(
                    "Lanza una daga en línea recta contra un objetivo a distancia.",
                    "Throws a dagger in a straight line at a distant target.",
                    "Arremessa uma adaga em linha reta contra um alvo distante.",
                    "向远处的目标直线投掷匕首。")
            },
            new BestiarioHabilidadInfo
            {
                nombre = "Oportunista", reaccion = true, melee = true,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = 1, dados = 2, caras = 8, plano = 3, tipoDanio = 2,
                efecto = () => BitacoraTextos.T(
                    "Reacción: cuando un enemigo falla un ataque cuerpo a cuerpo contra él, contraataca con su espada larga. Una vez por ronda.",
                    "Reaction: when an enemy misses a melee attack against it, it counterattacks with its long sword. Once per round.",
                    "Reação: quando um inimigo erra um ataque corpo a corpo contra ele, contra-ataca com a espada longa. Uma vez por rodada.",
                    "反应：当敌人对其近战攻击落空时，用长剑反击。每回合一次。")
            }
        };

        datos["Ladron"] = new List<BestiarioHabilidadInfo>
        {
            new BestiarioHabilidadInfo
            {
                nombre = "Espada Corta Ladrón", costoAP = 2, melee = true,
                atributo = AtributoAtaqueBestiario.Fuerza, bonusAtaque = 0, dados = 1, caras = 6, plano = 2, tipoDanio = 2,
                efecto = () => BitacoraTextos.T(
                    "Con el arma envenenada, si impacta el objetivo debe superar una salvación de Fortaleza (CD 12) o queda envenenado.",
                    "With a poisoned weapon, on a hit the target must pass a Fortitude save (DC 12) or be poisoned.",
                    "Com a arma envenenada, se acertar o alvo deve passar num teste de Fortitude (CD 12) ou ficará envenenado.",
                    "武器淬毒时，命中后目标须通过坚韧豁免（难度12），否则中毒。")
            },
            new BestiarioHabilidadInfo
            {
                nombre = "Envenenar Arma", costoAP = 3, enfriamiento = 3,
                efecto = () => BitacoraTextos.T(
                    "Envenena su arma durante 2 rondas: sus golpes pueden envenenar.",
                    "Poisons its weapon for 2 rounds: its hits can poison.",
                    "Envenena a arma por 2 rodadas: seus golpes podem envenenar.",
                    "为武器淬毒，持续2回合：其攻击可能使目标中毒。")
            }
        };

        // ---- Corrompidos ----
        datos["AlimaniaCorrompida"] = new List<BestiarioHabilidadInfo>
        {
            H("Arrojar Corrosión", 4, 6, false, Ag, 0, 2, 6, 4, 7, E(
                "Proyectil de ácido que salpica en área.",
                "Acid projectile that splashes in an area.",
                "Projétil de ácido que respinga em área.",
                "酸液弹，造成范围伤害。")),
            H("Proliferar Corrupción", 4, 6, false, Ni, 0, 0, 0, 0, 0, E(
                "Deja Masa Contaminada (2 turnos): daña con ácido a quien la pise y potencia a los corrompidos.",
                "Leaves Contaminated Mass (2 turns): burns whoever steps on it with acid and empowers the corrupted.",
                "Deixa Massa Contaminada (2 turnos): queima com ácido quem pisar e fortalece os corrompidos.",
                "留下污染团块（2回合）：踩上者受酸蚀伤害，并强化堕落者。"), 3)
        };
        datos["Devorador Corrompido"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra de Devorador", 2, 0, true, Fu, 0, 1, 11, 2, 1, null),
            H("Devorar Sangre", 3, 0, true, Fu, 0, 2, 10, 4, 1, Golpe(1, 11,
                "sufre Sangre Devorada (-2 PA y -2 Ataque, 2 rondas); si el objetivo es Corrupto, el Devorador queda Eufórico (+2 dado de crítico, +20% daño crítico, -1 Defensa, 3 rondas)",
                "suffers Leeched Blood (-2 AP and -2 Attack, 2 rounds); if the target is Corrupt, the Devourer becomes Euphoric (+2 crit die, +20% crit damage, -1 Defense, 3 rounds)",
                "sofre Sangue Devorado (-2 PA e -2 Ataque, 2 rodadas); se o alvo for Corrupto, o Devorador fica Eufórico (+2 dado de crítico, +20% de dano crítico, -1 Defesa, 3 rodadas)",
                "受到「被吸食的血」（行动点-2、攻击-2，2回合）；若目标为堕落者，吞噬者进入亢奋（暴击骰+2，暴击伤害+20%，防御-1，3回合）"), 2)
        };
        datos["Guerrero Corrompido"] = new List<BestiarioHabilidadInfo>
        {
            H("Ataque de Garra", 3, 0, true, Fu, 0, 2, 11, 5, 1, null)
        };
        datos["Pustula Corrompida"] = new List<BestiarioHabilidadInfo>
        {
            H("Explosión Ácida", 3, 6, false, Ni, 0, 4, 10, 5, 7, E(
                "Explota en área. Reflejos (CD 13) reduce el daño a la mitad; Fortaleza (CD 11) o contrae Enfermo (72 h de campaña).",
                "Explodes in an area. Reflexes (DC 13) halves the damage; Fortitude (DC 11) or contract Sick (72 campaign hours).",
                "Explode em área. Reflexos (CD 13) reduz o dano pela metade; Fortitude (CD 11) ou adoece (72 h de campanha).",
                "范围爆炸。反射（难度13）使伤害减半；坚韧（难度11）失败则患病（战役72小时）。")),
            R("Explosión póstuma", E(
                "Reacción: al morir explota, dañando a las unidades adyacentes y a su atacante (si fue cuerpo a cuerpo).",
                "Reaction: on death it explodes, damaging adjacent units and its attacker (if melee).",
                "Reação: ao morrer explode, causando dano às unidades adjacentes e ao atacante (se corpo a corpo).",
                "反应：死亡时爆炸，伤害相邻单位及其攻击者（若为近战）。"))
        };

        // ---- Subterraneos ----
        datos["Vagranilo"] = new List<BestiarioHabilidadInfo>
        {
            H("Mordida Vagranilo", 2, 0, true, Fu, 0, 1, 10, 0, 2, Golpe(1, 7,
                "sangra y queda con Sangre Contaminada (-1 Ataque, -5% daño, -1 Fortaleza; permanente y acumulable)",
                "bleed and gain Contaminated Blood (-1 Attack, -5% damage, -1 Fortitude; permanent and stacking)",
                "sangra e fica com Sangue Contaminado (-1 Ataque, -5% de dano, -1 Fortitude; permanente e acumulável)",
                "流血并染上污染之血（攻击-1，伤害-5%，坚韧-1；永久且可叠加）")),
            H("Chirrido de Vagranilo", 1, 4, false, Ni, 0, 0, 0, 0, 0, Salv(3, 11, "queda Aturdido", "be Stunned", "fica Atordoado", "眩晕"), 3)
        };
        datos["VagraniloMayor"] = new List<BestiarioHabilidadInfo>
        {
            H("Mordida Vagranilo Mayor", 3, 0, true, Fu, 0, 2, 8, 4, 2, Golpe(1, 10,
                "sangra y queda con Sangre Contaminada (-1 Ataque, -5% daño, -1 Fortaleza; permanente y acumulable)",
                "bleed and gain Contaminated Blood (-1 Attack, -5% damage, -1 Fortitude; permanent and stacking)",
                "sangra e fica com Sangue Contaminado (-1 Ataque, -5% de dano, -1 Fortitude; permanente e acumulável)",
                "流血并染上污染之血（攻击-1，伤害-5%，坚韧-1；永久且可叠加）")),
            H("Chirrido Mayor", 2, 8, false, Ni, 0, 0, 0, 0, 0, E(
                "Área. Mental (CD 12) o pierde 1 PA y 2 de Mental (1 ronda) y 1 de Valentía.",
                "Area. Mental (DC 12) or lose 1 AP and 2 Mental (1 round) and 1 Valour.",
                "Área. Mental (CD 12) ou perde 1 PA e 2 de Mental (1 rodada) e 1 de Valentia.",
                "范围效果。心智（难度12）失败则失去1行动点、心智-2（1回合）并失去1勇气。"), 4)
        };

        // ---- Vengadores de Kadryn ----
        datos["Soldado Vengador"] = new List<BestiarioHabilidadInfo>
        {
            H("Golpe Mazo", 2, 0, true, Fu, -1, 2, 6, 3, 3, null),
            RV()
        };
        datos["Alabardero Vengador"] = new List<BestiarioHabilidadInfo>
        {
            H("Estocada Alabarda", 3, 0, true, Fu, 0, 2, 8, 2, 2, null, 1),
            H("Primer Golpe", 0, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Marca casillas (1 turno, empuja a quien esté en ellas): el primer enemigo que las pise recibe una Estocada de Alabarda.",
                "Marks tiles (1 turn, pushes whoever stands on them): the first enemy to step on one takes a Halberd Thrust.",
                "Marca casas (1 turno, empurra quem estiver nelas): o primeiro inimigo que pisar recebe uma Estocada de Alabarda.",
                "标记地块（1回合，推开其上的单位）：第一个踩上的敌人会受到戟刺。"), 2),
            RV()
        };
        datos["Arquero Vengador"] = new List<BestiarioHabilidadInfo>
        {
            H("Tiro con Arco", 3, 6, false, Ag, 1, 2, 4, 3, 2, Golpe(1, 13, "queda envenenado", "be poisoned", "fica envenenado", "中毒")),
            RV()
        };
        datos["Predicador del Aliento Negro"] = new List<BestiarioHabilidadInfo>
        {
            H("Rayo Necrótico", 3, 5, false, Ni, 0, 2, 8, 0, 9, E(
                "Rayo en área. Origen mágico.",
                "Area beam. Magical origin.",
                "Raio em área. Origem mágica.",
                "范围射线。魔法来源。")),
            H("Liturgia de la Putrefacción", 3, 4, false, Ni, 0, 1, 2, 0, 9, E(
                "Área, origen mágico. Mental (CD 15) o sufre Putrefacción (2 rondas): -2 Defensa, -2 Armadura, -15 Res. Necro.",
                "Area, magical origin. Mental (DC 15) or suffer Putrefaction (2 rounds): -2 Defense, -2 Armor, -15 Necrotic res.",
                "Área, origem mágica. Mental (CD 15) ou sofre Putrefação (2 rodadas): -2 Defesa, -2 Armadura, -15 Res. Necro.",
                "范围，魔法来源。心智（难度15）失败则受腐烂（2回合）：防御-2，护甲-2，死灵抗性-15。"), 3),
            H("Oración de Kadryn", 3, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Deja 4 restos de Aliento Negro en el campo (curan 12 y dan +3 Fortaleza, +3 Mental y +1 Ataque a quien los pise).",
                "Leaves 4 Black Breath remnants on the field (heal 12 and grant +3 Fortitude, +3 Mental and +1 Attack to whoever steps on them).",
                "Deixa 4 restos de Respiro Negro no campo (curam 12 e dão +3 Fortitude, +3 Mental e +1 Ataque a quem pisar).",
                "在场上留下4处黑息残迹（踩上者恢复12生命，坚韧+3，心智+3，攻击+1）。"), 5),
            RV()
        };

        // ---- Bosque de los Lamentos ----
        datos["ArbolLamentos"] = new List<BestiarioHabilidadInfo>
        {
            H("Ataque Vaina", 2, 5, false, Ag, 6, 2, 11, 0, 1, E(
                "Ataque en área. Fortaleza (CD 14) o es arrastrado a la primera fila.",
                "Area attack. Fortitude (DC 14) or be dragged to the front row.",
                "Ataque em área. Fortitude (CD 14) ou é arrastado para a primeira fila.",
                "范围攻击。坚韧（难度14）失败则被拖到前排。")),
            H("Crecimiento Espinoso", 3, 6, false, Ni, 0, 1, 9, 2, 2, E(
                "Cubre casillas enemigas de Enredadera Espinosa (5 turnos): daña al pisarla; Reflejos (CD 14) o queda Inmóvil.",
                "Covers enemy tiles with Thorny Vines (5 turns): damages on contact; Reflexes (DC 14) or be Immobilized.",
                "Cobre casas inimigas de Trepadeira Espinhosa (5 turnos): causa dano ao pisar; Reflexos (CD 14) ou fica Imóvel.",
                "用荆棘藤蔓覆盖敌方地块（5回合）：踩上受伤；反射（难度14）失败则被定身。"), 3),
            H("Lamento del Bosque", 2, 8, false, Ni, 0, 0, 0, 0, 0, E(
                "Área, origen mágico. Mental (CD 15) o queda Amedrontado: -15% de daño (3 rondas).",
                "Area, magical origin. Mental (DC 15) or be Frightened: -15% damage (3 rounds).",
                "Área, origem mágica. Mental (CD 15) ou fica Amedrontado: -15% de dano (3 rodadas).",
                "范围，魔法来源。心智（难度15）失败则惊惧：伤害-15%（3回合）。"), 4)
        };
        datos["Raiz Maldita"] = new List<BestiarioHabilidadInfo>
        {
            H("Ataque Raiz", 1, 4, false, Fu, 1, 1, 11, 0, 2, Golpe(1, 9, "sangra", "bleed", "sangra", "流血"))
        };
        datos["ArbolMaldito"] = new List<BestiarioHabilidadInfo>
        {
            H("Condena del bosque", 4, 8, false, Ni, 0, 1, 8, 0, 9, E(
                "Hasta 2 objetivos, origen mágico. Mental (CD 13) o recibe el daño y queda Condenado (2 turnos).",
                "Up to 2 targets, magical origin. Mental (DC 13) or take the damage and be Condemned (2 turns).",
                "Até 2 alvos, origem mágica. Mental (CD 13) ou recebe o dano e fica Condenado (2 turnos).",
                "最多2个目标，魔法来源。心智（难度13）失败则受伤并已定罪（2回合）。")),
            H("Llamada Espectral", 4, 0, false, Ni, 0, 0, 0, 0, 0, E(
                "Invoca 2 refuerzos espectrales.",
                "Summons 2 spectral reinforcements.",
                "Invoca 2 reforços espectrais.",
                "召唤2名幽灵援军。"), 7)
        };
        datos["Bruja Quemada"] = new List<BestiarioHabilidadInfo>
        {
            H("Llamarada Raiz", 3, 5, false, Ni, 0, 2, 6, 3, 4, Salv(2, 10, "arde (2)", "burn (2)", "fica em chamas (2)", "燃烧（2）")),
            H("Condena Feroz", 3, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Condena a un aliado a cambio de +15% de daño, +2 Ataque y +5 Mental (3 rondas).",
                "Condemns an ally in exchange for +15% damage, +2 Attack and +5 Mental (3 rounds).",
                "Condena um aliado em troca de +15% de dano, +2 Ataque e +5 Mental (3 rodadas).",
                "使一名盟友已定罪，换取伤害+15%、攻击+2、心智+5（3回合）。"), 3),
            H("Invocar Raíz Maldita", 3, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Invoca una Raíz Maldita.",
                "Summons a Cursed Root.",
                "Invoca uma Raiz Maldita.",
                "召唤一条诅咒之根。"), 5),
            R("Estertor Maldito", E(
                "Reacción: al morir, quien la mató debe superar Mental (CD 12) o recibe 2d6 de daño necrótico.",
                "Reaction: on death, her killer must pass Mental (DC 12) or take 2d6 necrotic damage.",
                "Reação: ao morrer, quem a matou deve passar em Mental (CD 12) ou recebe 2d6 de dano necrótico.",
                "反应：死亡时，击杀者须通过心智（难度12），否则受到2d6死灵伤害。"))
        };
        datos["DriadaQuemada"] = new List<BestiarioHabilidadInfo>
        {
            H("Ráfaga de Espinas", 3, 4, false, Ag, 0, 4, 4, 0, 2, null),
            H("Enredar", 2, 4, false, Ni, 0, 0, 0, 0, 0, E(
                "Origen mágico. Reflejos (CD 12) o queda Inmóvil y Ardiendo (-2 Defensa, 2 rondas).",
                "Magical origin. Reflexes (DC 12) or be Immobilized and Burning (-2 Defense, 2 rounds).",
                "Origem mágica. Reflexos (CD 12) ou fica Imóvel e Em Chamas (-2 Defesa, 2 rodadas).",
                "魔法来源。反射（难度12）失败则被定身并燃烧（防御-2，2回合）。"), 2),
            H("Caricia del Bosque", 2, 6, false, Ni, 0, 0, 0, 0, 0, E(
                "Cura a aliados en área (6-19).",
                "Heals allies in an area (6-19).",
                "Cura aliados em área (6-19).",
                "治疗范围内盟友（6-19）。"), 5)
        };
        datos["EspectrodelBosque"] = new List<BestiarioHabilidadInfo>
        {
            H("Golpe de Espectro", 3, 0, true, Fu, 2, 3, 6, 4, 9, null),
            H("Perdición", 2, 3, false, Ni, 0, 0, 0, 0, 0, E(
                "Origen mágico. Mental (CD 13) o sufre Perdición (3 rondas): -1 PA, -2 Ataque, -2 Mental, -10 Res. Necro.",
                "Magical origin. Mental (DC 13) or suffer Damnation (3 rounds): -1 AP, -2 Attack, -2 Mental, -10 Necrotic res.",
                "Origem mágica. Mental (CD 13) ou sofre Perdição (3 rodadas): -1 PA, -2 Ataque, -2 Mental, -10 Res. Necro.",
                "魔法来源。心智（难度13）失败则受湮灭（3回合）：行动点-1，攻击-2，心智-2，死灵抗性-10。"), 4)
        };
        datos["Fuego Fatuo"] = new List<BestiarioHabilidadInfo>
        {
            H("Encarnar", 2, 0, true, Fu, 0, 1, 10, 1, 4, E(
                "Origen mágico. Si impacta: Mental (CD 10) o queda Condenado (2 turnos).",
                "Magical origin. On a hit: Mental (DC 10) or be Condemned (2 turns).",
                "Origem mágica. Se acertar: Mental (CD 10) ou fica Condenado (2 turnos).",
                "魔法来源。命中时：心智（难度10）失败则已定罪（2回合）。"))
        };
        datos["LoboAlfaEspectral"] = new List<BestiarioHabilidadInfo>
        {
            H("Mordisco Ardiente", 3, 0, true, Fu, 2, 2, 6, 0, 1, E(
                "Si impacta, deja Ardiendo (2).",
                "On a hit, sets the target Burning (2).",
                "Se acertar, deixa o alvo Em Chamas (2).",
                "命中时使目标燃烧（2）。")),
            H("Aullido de la Manada", 2, 10, false, Ni, 0, 0, 0, 0, 0, E(
                "Un aliado gana +1 Ataque, +2 Mental y +10% de daño crítico (3 rondas).",
                "An ally gains +1 Attack, +2 Mental and +10% critical damage (3 rounds).",
                "Um aliado ganha +1 Ataque, +2 Mental e +10% de dano crítico (3 rodadas).",
                "一名盟友获得攻击+1、心智+2、暴击伤害+10%（3回合）。"), 3),
            RLobo()
        };
        datos["LoboEspectral"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Espectral", 2, 0, true, Fu, 0, 1, 8, 0, 2, Golpe(1, 7, "sangra (2)", "bleed (2)", "sangra (2)", "流血（2）")),
            RLobo()
        };
        datos["Oso Espectral"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Oso Espectral", 2, 0, true, Fu, 0, 2, 8, 0, 1, null)
        };
        datos["RaizArdiendo"] = new List<BestiarioHabilidadInfo>
        {
            H("Ataque Raiz Ardiente", 2, 3, false, Fu, 0, 2, 8, 0, 2, null),
            H("Llamarada Raiz", 3, 5, false, Ni, 0, 2, 6, 3, 4, Salv(2, 10, "arde (2)", "burn (2)", "fica em chamas (2)", "燃烧（2）")),
            H("Enterrarse", 4, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Se entierra 2 turnos (invulnerable) y se cura 10-25; emerge con +15% de daño.",
                "Buries itself for 2 turns (invulnerable) and heals 10-25; emerges with +15% damage.",
                "Enterra-se por 2 turnos (invulnerável) e cura 10-25; emerge com +15% de dano.",
                "潜地2回合（无敌）并恢复10-25生命；现身时伤害+15%。"), 7)
        };
        datos["TreantEspectral"] = new List<BestiarioHabilidadInfo>
        {
            H("Golpe Enredado", 1, 0, true, Fu, 0, 2, 8, 0, 3, Golpe(1, 8, "queda Inmóvil", "be Immobilized", "fica Imóvel", "被定身"))
        };

        // ---- Zarkil ----
        datos["Zarkil Acechador"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Zarkil", 2, 0, true, Fu, 0, 2, 5, 2, 1, null),
            R("Escurridizo", E(
                "Reacción: al esquivar un ataque se mueve a una casilla adyacente y gana +10% de daño (1 ronda).",
                "Reaction: when dodging an attack it moves to an adjacent tile and gains +10% damage (1 round).",
                "Reação: ao esquivar de um ataque move-se para uma casa adjacente e ganha +10% de dano (1 rodada).",
                "反应：闪避攻击时移动到相邻地块，并获得伤害+10%（1回合）。"))
        };
        datos["Zarkil Alado"] = new List<BestiarioHabilidadInfo>
        {
            H("Rayo Debilitador", 3, 4, false, Ni, 0, 2, 4, 0, 10, E(
                "Área, origen mágico. Fortaleza (CD 12) o queda Debilitado: -15% de daño (2 rondas).",
                "Area, magical origin. Fortitude (DC 12) or be Weakened: -15% damage (2 rounds).",
                "Área, origem mágica. Fortitude (CD 12) ou fica Enfraquecido: -15% de dano (2 rodadas).",
                "范围，魔法来源。坚韧（难度12）失败则虚弱：伤害-15%（2回合）。"))
        };
        datos["Zarkil Comandante"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Zarkil", 2, 0, true, Fu, 0, 2, 5, 2, 1, null),
            H("Rayo Zarkil", 4, 6, false, Ni, 0, 3, 8, 0, 10, E(
                "Área, origen mágico. Fortaleza (CD 13) o queda Debilitado: -15% de daño y -2 Ataque (2 rondas).",
                "Area, magical origin. Fortitude (DC 13) or be Weakened: -15% damage and -2 Attack (2 rounds).",
                "Área, origem mágica. Fortitude (CD 13) ou fica Enfraquecido: -15% de dano e -2 Ataque (2 rodadas).",
                "范围，魔法来源。坚韧（难度13）失败则虚弱：伤害-15%，攻击-2（2回合）。"), 2),
            H("Víctima de la masacre", 2, 6, false, Ni, 0, 0, 0, 0, 0, E(
                "Área. -2 Defensa y -6 a todas las resistencias elementales (2 rondas).",
                "Area. -2 Defense and -6 to all elemental resistances (2 rounds).",
                "Área. -2 Defesa e -6 em todas as resistências elementais (2 rodadas).",
                "范围效果。防御-2，所有元素抗性-6（2回合）。"), 3),
            H("Llamada Zarkil", 5, 0, false, Ni, 0, 0, 0, 0, 0, E(
                "Invoca 2 refuerzos; los aliados ganan +2 PA (1 ronda) y los enemigos deben superar Mental (CD 10) o quedan Aturdidos.",
                "Summons 2 reinforcements; allies gain +2 AP (1 round) and enemies must pass Mental (DC 10) or be Stunned.",
                "Invoca 2 reforços; aliados ganham +2 PA (1 rodada) e inimigos devem passar em Mental (CD 10) ou ficam Atordoados.",
                "召唤2名援军；盟友获得行动点+2（1回合），敌人须通过心智（难度10），否则眩晕。"), 4)
        };
        datos["Zarkil Guerrero"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Zarkil", 2, 0, true, Fu, 0, 2, 8, 6, 1, null),
            H("Mirada de la Masacre", 1, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Marca una casilla (1 turno): si un enemigo la pisa y falla Mental (CD 13), el Guerrero gana +20% de daño (2 rondas).",
                "Marks a tile (1 turn): if an enemy steps on it and fails Mental (DC 13), the Warrior gains +20% damage (2 rounds).",
                "Marca uma casa (1 turno): se um inimigo pisar e falhar em Mental (CD 13), o Guerreiro ganha +20% de dano (2 rodadas).",
                "标记一块地（1回合）：敌人踩上且心智（难度13）失败，战士获得伤害+20%（2回合）。"), 2)
        };
        datos["Zarkil Vociferador"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Zarkil", 2, 0, true, Fu, 0, 2, 5, 2, 1, null),
            H("Grito de batalla Zarkil", 5, 8, false, Ni, 0, 0, 0, 0, 0, E(
                "Área. Los aliados ganan +2 PA (1 ronda); los enemigos deben superar Mental (CD 9-10) o quedan Aturdidos.",
                "Area. Allies gain +2 AP (1 round); enemies must pass Mental (DC 9-10) or be Stunned.",
                "Área. Aliados ganham +2 PA (1 rodada); inimigos devem passar em Mental (CD 9-10) ou ficam Atordoados.",
                "范围效果。盟友获得行动点+2（1回合）；敌人须通过心智（难度9-10），否则眩晕。"), 5)
        };
        datos["Zarkilever"] = new List<BestiarioHabilidadInfo>
        {
            H("Mordisco Zarkilever", 2, 0, true, Fu, 0, 3, 8, 0, 2, null),
            H("Saborear", 1, 3, false, Fu, 3, 0, 0, 5, 3, E(
                "Daño fijo. El objetivo queda Saboreado: -1 Defensa y -2 Mental (3 rondas).",
                "Fixed damage. The target is Savored: -1 Defense and -2 Mental (3 rounds).",
                "Dano fixo. O alvo fica Saboreado: -1 Defesa e -2 Mental (3 rodadas).",
                "固定伤害。目标被品味：防御-1，心智-2（3回合）。"), 3)
        };

        // ---- Kale'Tav ----
        datos["Bruja Kale'Tav"] = new List<BestiarioHabilidadInfo>
        {
            H("Golpe Bastón", 2, 0, true, Fu, 0, 2, 4, 5, 3, null),
            H("Descarga Maldita", 3, 4, false, Ag, 3, 2, 6, 0, 8, E(
                "Origen mágico. Fortaleza o sufre Maldición Ritual: -1 a -3 Ataque y Defensa según la vida que le falte (2 rondas).",
                "Magical origin. Fortitude or suffer Ritual Curse: -1 to -3 Attack and Defense depending on missing health (2 rounds).",
                "Origem mágica. Fortitude ou sofre Maldição Ritual: -1 a -3 Ataque e Defesa conforme a vida que falta (2 rodadas).",
                "魔法来源。坚韧失败则受仪式诅咒：按已损失生命，攻击与防御-1至-3（2回合）。"), 2),
            H("Ataque de Cuervo", 1, 10, false, Ni, 0, 1, 5, 1, 1, E(
                "Reflejos (CD 13) o recibe el daño y queda Ciego (-2 Defensa, 2 rondas).",
                "Reflexes (DC 13) or take the damage and be Blind (-2 Defense, 2 rounds).",
                "Reflexos (CD 13) ou recebe o dano e fica Cego (-2 Defesa, 2 rodadas).",
                "反应（难度13）失败则受伤并致盲（防御-2，2回合）。"), 2),
            H("Frenesí del Asesinato", 2, 10, false, Ni, 0, 0, 0, 0, 0, E(
                "Un aliado gana +15% de daño y -2 Defensa (3 rondas).",
                "An ally gains +15% damage and -2 Defense (3 rounds).",
                "Um aliado ganha +15% de dano e -2 Defesa (3 rodadas).",
                "一名盟友获得伤害+15%、防御-2（3回合）。"), 4),
            R("Ataque de Cuervo", E(
                "Reacción: el cuervo ataca los ojos de quien lastime a su maestra (4-12 de daño).",
                "Reaction: the crow attacks the eyes of anyone who harms its master (4-12 damage).",
                "Reação: o corvo ataca os olhos de quem ferir sua mestra (4-12 de dano).",
                "反应：伤害其主人的人会被乌鸦攻击双眼（4-12伤害）。"))
        };
        datos["Caníbal Kale'Tav"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Caníbal", 2, 0, true, Fu, 0, 2, 6, 2, 1, null)
        };
        datos["Efigie Animada"] = new List<BestiarioHabilidadInfo>
        {
            H("Corte Hoz", 3, 0, true, Fu, 0, 1, 10, 2, 1, E(
                "Si impacta, causa Sangrado.",
                "On a hit, causes Bleeding.",
                "Se acertar, causa Sangramento.",
                "命中时造成流血。")),
            R("Condena", E(
                "Reacción: al morir condena 2 turnos a quien dio el último golpe.",
                "Reaction: on death it condemns whoever struck the last blow for 2 turns.",
                "Reação: ao morrer condena por 2 turnos quem deu o último golpe.",
                "反应：死亡时诅咒给予最后一击者2回合。"))
        };
        datos["Guerrero Kale'Tav"] = new List<BestiarioHabilidadInfo>
        {
            H("Hachazo Tribal", 3, 0, true, Fu, -1, 4, 6, 5, 1, null)
        };
        datos["Gulek-Gul"] = new List<BestiarioHabilidadInfo>
        {
            H("Martillo Pequeño", 2, 0, true, Fu, 1, 2, 10, 2, 3, E(
                "Golpea a 2 objetivos.", "Hits 2 targets.", "Atinge 2 alvos.", "击中2个目标。")),
            H("Martillo Grande", 4, 0, true, Fu, 3, 4, 10, 4, 3, E(
                "Golpea a 2 objetivos.", "Hits 2 targets.", "Atinge 2 alvos.", "击中2个目标。"), 1),
            H("Levantar Martillo", 2, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Se prepara: +15% de daño hasta su próximo golpe.",
                "Readies itself: +15% damage until its next blow.",
                "Prepara-se: +15% de dano até o próximo golpe.",
                "蓄力：伤害+15%，直到下次攻击。"), 1),
            H("Lanzar Roca", 2, 3, false, Fu, 2, 3, 10, 0, 3, null, 3),
            H("Pisotón", 2, 1, false, Ni, 0, 2, 10, 2, 3, E(
                "Área. Reflejos (CD 10+) o queda Tambaleante: -1 PA (1 ronda).",
                "Area. Reflexes (DC 10+) or be Staggered: -1 AP (1 round).",
                "Área. Reflexos (CD 10+) ou fica Cambaleante: -1 PA (1 rodada).",
                "范围效果。反射（难度10+）失败则踉跄：行动点-1（1回合）。"), 5),
            H("Discutir Tácticas", 0, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Adopta un enfoque (4 rondas): defensivo (+3 Armadura, +3 Defensa, -10% daño), agresivo, de descanso (cura 75) o frenético.",
                "Adopts a stance (4 rounds): defensive (+3 Armor, +3 Defense, -10% damage), aggressive, resting (heals 75) or frenzied.",
                "Adota uma postura (4 rodadas): defensiva (+3 Armadura, +3 Defesa, -10% de dano), agressiva, de descanso (cura 75) ou frenética.",
                "采取一种姿态（4回合）：防御（护甲+3，防御+3，伤害-10%）、攻击、休息（恢复75）或狂乱。"), 3)
        };
        datos["Lancero Kale'Tav"] = new List<BestiarioHabilidadInfo>
        {
            H("Ataque Lanza", 2, 3, false, Fu, -1, 2, 6, 4, 2, null),
            H("Arrojar Lanza", 3, 3, false, Ag, -1, 3, 6, 3, 2, null, 2),
            H("Improvisar Trampas", 1, 5, false, Ni, 0, 1, 9, 2, 2, E(
                "Deja 2 trampas (3 turnos): daño perforante al pisarlas; Reflejos (CD 12) o queda Marcado (-3 Defensa, 3 rondas).",
                "Leaves 2 traps (3 turns): piercing damage on contact; Reflexes (DC 12) or be Marked (-3 Defense, 3 rounds).",
                "Deixa 2 armadilhas (3 turnos): dano perfurante ao pisar; Reflexos (CD 12) ou fica Marcado (-3 Defesa, 3 rodadas).",
                "布置2个陷阱（3回合）：踩上受穿刺伤害；反射（难度12）失败则被标记（防御-3，3回合）。"), 4)
        };

        // ---- Salvajes del Paso ----
        datos["Draco de Hielo"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Draco", 2, 0, true, Fu, 0, 2, 12, 0, 1, null),
            H("Picado Gélido", 3, 4, false, Ag, 2, 3, 10, 2, 1, E(
                "Un crítico congela al objetivo.",
                "A critical hit freezes the target.",
                "Um crítico congela o alvo.",
                "暴击会冻结目标。"), 4),
            H("Aliento Helado", 3, 0, false, Ni, 0, 3, 8, 0, 5, E(
                "Área. Reflejos (CD 13) o queda Congelado.",
                "Area. Reflexes (DC 13) or be Frozen.",
                "Área. Reflexos (CD 13) ou fica Congelado.",
                "范围效果。反射（难度13）失败则被冻结。"), 3),
            H("Escamas de Escarcha", 1, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "+4 Armadura y +2 Defensa (3 rondas).",
                "+4 Armor and +2 Defense (3 rounds).",
                "+4 Armadura e +2 Defesa (3 rodadas).",
                "护甲+4，防御+2（3回合）。"), 5)
        };
        datos["Faagdan"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra Faagdan", 2, 0, true, Fu, 0, 3, 6, 0, 1, null),
            H("Mordisco Faagdan", 4, 0, true, Fu, 0, 3, 10, 5, 2, E(
                "Reflejos (CD 9+) o la Armadura queda Masticada: -3 (acumula hasta 3 veces).",
                "Reflexes (DC 9+) or gain Chewed Armor: -3 (stacks up to 3 times).",
                "Reflexos (CD 9+) ou a Armadura fica Mastigada: -3 (acumula até 3 vezes).",
                "反射（难度9+）失败则护甲被啃咬：-3（最多叠加3次）。"), 2),
            H("Embestida Faagdan", 3, 5, false, Ni, 0, 3, 8, 0, 3, E(
                "Reflejos (CD 12) o es empujado y queda Derribado: -2 Defensa (1 ronda).",
                "Reflexes (DC 12) or be shoved and Knocked Down: -2 Defense (1 round).",
                "Reflexos (CD 12) ou é empurrado e fica Derrubado: -2 Defesa (1 rodada).",
                "反射（难度12）失败则被撞开并被击倒：防御-2（1回合）。"), 3)
        };
        datos["Suspiro de Escarcha"] = new List<BestiarioHabilidadInfo>
        {
            H("Roce Gélido", 2, 0, true, Fu, 4, 1, 6, 1, 5, E(
                "Crítico con 19-20.",
                "Critical on 19-20.",
                "Crítico com 19-20.",
                "19-20即为暴击。"))
        };
        Pas(datos, "Suspiro de Escarcha", P("Último Suspiro", E(
            "Al morir deja Picos de Escarcha en su casilla y en las contiguas de su columna.",
            "On death it leaves Frost Spikes on its tile and the adjacent tiles in its column.",
            "Ao morrer deixa Espinhos de Geada na sua casa e nas contíguas da sua coluna.",
            "死亡时在其所在格及同列相邻格留下霜刺。")));
        datos["Grito de Escarcha"] = new List<BestiarioHabilidadInfo>
        {
            H("Garra", 2, 0, true, Fu, 6, 1, 8, 2, 5, null),
            H("Abrazo del Invierno", 3, 0, true, Fu, 8, 1, 8, 8, 5, E(
                "Fortaleza (CD 15) o queda Congelado (2 acumulaciones). Si impacta, deja Trampas de Hielo alrededor del objetivo (Reflejos CD 14 o 2d10 de frío).",
                "Fortitude (DC 15) or be Frozen (2 stacks). On a hit, it leaves Ice Traps around the target (Reflexes DC 14 or 2d10 cold).",
                "Fortitude (CD 15) ou fica Congelado (2 acúmulos). Se acertar, deixa Armadilhas de Gelo ao redor do alvo (Reflexos CD 14 ou 2d10 de frio).",
                "强韧（难度14）失败则被冻结（2层）。命中时在目标周围留下冰陷阱（反射难度13，失败受1d10寒冷伤害）。"), 3)
        };
        Pas(datos, "Grito de Escarcha", P("Devorar Escarcha", E(
            "Al empezar su turno absorbe hasta 3 Picos de Escarcha contiguos: cura 5% de su vida por cada uno y gana +1d6 de daño de frío por 2 turnos.",
            "At the start of its turn it absorbs up to 3 adjacent Frost Spikes: heals 5% of its life for each and gains +1d6 cold damage for 2 turns.",
            "No início do seu turno absorve até 3 Espinhos de Geada contíguos: cura 5% da sua vida por cada um e ganha +1d6 de dano de frio por 2 turnos.",
            "回合开始时吸收最多3个相邻的霜刺：每个恢复5%生命，并获得+1d6寒冷伤害，持续2回合。")));
        datos["Pajaro Rompehielos"] = new List<BestiarioHabilidadInfo>
        {
            H("Picotazo Rompehielo", 3, 0, true, Fu, 0, 2, 8, 0, 2, E(
                "Reflejos (CD 8+) o queda con la Defensa vencida: -2 Defensa (2 rondas).",
                "Reflexes (DC 8+) or have Broken Defense: -2 Defense (2 rounds).",
                "Reflexos (CD 8+) ou fica com a Defesa derrotada: -2 Defesa (2 rodadas).",
                "反射（难度8+）失败则防御被破：防御-2（2回合）。")),
            H("Vuelo Alto", 4, 1, false, Ni, 0, 0, 0, 0, 0, E(
                "Se eleva: +2 Defensa (2 rondas).",
                "Takes flight: +2 Defense (2 rounds).",
                "Levanta voo: +2 Defesa (2 rodadas).",
                "升空：防御+2（2回合）。"), 3)
        };

        // ---- Pasivas ----
        Pas(datos, "Ladron", P("Emboscada", E(
            "Empieza el combate escondido. Mientras lo está gana Al Acecho: +1 Ataque, +1 dado de crítico y +10% de daño.",
            "Starts combat hidden. While hidden it gains Stalking: +1 Attack, +1 crit die and +10% damage.",
            "Começa o combate escondido. Enquanto estiver assim ganha À Espreita: +1 Ataque, +1 dado de crítico e +10% de dano.",
            "战斗开始时处于隐匿。隐匿期间获得「伺机而动」：攻击+1，暴击骰+1，伤害+10%。")));
        Pas(datos, "RufianEspadachin", P("Evasión inicial", E(
            "Empieza el combate con 1 de Evasión (+1 Defensa hasta que reciba daño).",
            "Starts combat with 1 Evasion (+1 Defense until it takes damage).",
            "Começa o combate com 1 de Evasão (+1 Defesa até receber dano).",
            "战斗开始时拥有1层闪避（防御+1，受伤后消失）。")));
        Pas(datos, "RufianConMazo", P("Enfurecido", E(
            "Una vez, al quedar con 20 de vida o menos: +15% de daño, +1 PA y +2 Mental, pero -2 Defensa (2 rondas).",
            "Once, when it drops to 20 health or less: +15% damage, +1 AP and +2 Mental, but -2 Defense (2 rounds).",
            "Uma vez, ao ficar com 20 de vida ou menos: +15% de dano, +1 PA e +2 Mental, mas -2 Defesa (2 rodadas).",
            "生命降至20或更低时触发一次：伤害+15%，行动点+1，心智+2，但防御-2（2回合）。")));

        Pas(datos, "AlimaniaCorrompida", P("Movimiento costoso", E(
            "Moverse le cuesta 3 PA.", "Moving costs it 3 AP.", "Mover-se custa 3 PA.", "移动需要消耗3点行动点。")));
        Pas(datos, "Pustula Corrompida",
            P("Regeneración", E(
                "Recupera 3 de vida por turno.", "Recovers 3 health per turn.", "Recupera 3 de vida por turno.", "每回合恢复3点生命。")),
            P("Movimiento costoso", E(
                "Moverse le cuesta 3 PA.", "Moving costs it 3 AP.", "Mover-se custa 3 PA.", "移动需要消耗3点行动点。")));

        Pas(datos, "Soldado Vengador",
            P("Escudado", E(
                "Empieza con 3 cargas de Escudado: cada una da 10% de prevenir un ataque de daño físico (pierde 1 carga al hacerlo).",
                "Starts with 3 Shielded charges: each gives a 10% chance to prevent a physical attack (it loses 1 charge when it does).",
                "Começa com 3 cargas de Escudado: cada uma dá 10% de chance de prevenir um ataque físico (perde 1 carga ao fazê-lo).",
                "战斗开始时拥有3层护盾：每层有10%几率阻止一次物理攻击（触发后失去1层）。")),
            P("Movimiento costoso", E(
                "Moverse le cuesta 2 PA.", "Moving costs it 2 AP.", "Mover-se custa 2 PA.", "移动需要消耗2点行动点。")));
        Pas(datos, "Alabardero Vengador", P("Movimiento costoso", E(
            "Moverse le cuesta 2 PA.", "Moving costs it 2 AP.", "Mover-se custa 2 PA.", "移动需要消耗2点行动点。")));

        Pas(datos, "Vagranilo",
            P("Evasión inicial", E(
                "Empieza el combate con 2 de Evasión (+2 Defensa hasta que reciba daño).",
                "Starts combat with 2 Evasion (+2 Defense until it takes damage).",
                "Começa o combate com 2 de Evasão (+2 Defesa até receber dano).",
                "战斗开始时拥有2层闪避（防御+2，受伤后消失）。")),
            P("Oído agudo", E(
                "Percibe y ataca a los enemigos escondidos.",
                "Senses and attacks hidden enemies.",
                "Percebe e ataca inimigos escondidos.",
                "能察觉并攻击隐匿的敌人。")));
        Pas(datos, "VagraniloMayor",
            P("Banquete de sangre", E(
                "Tras morder, se cura 5 por cada acumulación de Sangre Contaminada del objetivo.",
                "After biting, it heals 5 for each Contaminated Blood stack on the target.",
                "Depois de morder, cura 5 por cada acúmulo de Sangue Contaminado do alvo.",
                "撕咬后，目标每有一层污染之血，便恢复5点生命。")),
            P("Oído agudo", E(
                "Percibe y ataca a los enemigos escondidos.",
                "Senses and attacks hidden enemies.",
                "Percebe e ataca inimigos escondidos.",
                "能察觉并攻击隐匿的敌人。")));

        Pas(datos, "ArbolLamentos",
            P("Inmóvil", E("No puede desplazarse.", "Cannot move.", "Não pode se deslocar.", "无法移动。")),
            P("Regeneración de armadura", E(
                "Recupera 1 de Armadura perdida por turno.", "Recovers 1 lost Armor per turn.", "Recupera 1 de Armadura perdida por turno.", "每回合恢复1点已损失的护甲。")));
        Pas(datos, "Raiz Maldita", P("Inmóvil", E("No puede desplazarse.", "Cannot move.", "Não pode se deslocar.", "无法移动。")));
        Pas(datos, "ArbolMaldito", P("Inmóvil", E("No puede desplazarse.", "Cannot move.", "Não pode se deslocar.", "无法移动。")));
        Pas(datos, "RaizArdiendo",
            P("Inmóvil", E("No puede desplazarse.", "Cannot move.", "Não pode se deslocar.", "无法移动。")),
            P("Ojo de raíz", E(
                "Percibe y ataca a los enemigos escondidos.",
                "Senses and attacks hidden enemies.",
                "Percebe e ataca inimigos escondidos.",
                "能察觉并攻击隐匿的敌人。")));
        Pas(datos, "TreantEspectral", P("Regeneración de armadura", E(
            "Recupera 1 de Armadura perdida por turno.", "Recovers 1 lost Armor per turn.", "Recupera 1 de Armadura perdida por turno.", "每回合恢复1点已损失的护甲。")));
        Pas(datos, "Fuego Fatuo", P("Etéreo", E(
            "Recibe la mitad del daño físico.", "Takes half physical damage.", "Recebe metade do dano físico.", "受到的物理伤害减半。")));
        Pas(datos, "EspectrodelBosque", P("Plano etéreo", E(
            "Es inmune al daño físico. Al atacar pasa 2 rondas en el plano material: pierde la inmunidad y toda su Armadura.",
            "Immune to physical damage. After attacking it spends 2 rounds in the material plane: it loses the immunity and all its Armor.",
            "É imune a dano físico. Ao atacar passa 2 rodadas no plano material: perde a imunidade e toda a Armadura.",
            "免疫物理伤害。攻击后在物质界停留2回合：失去免疫并失去全部护甲。")));

        foreach (string idZarkil in new[] { "Zarkil Acechador", "Zarkil Alado", "Zarkil Comandante", "Zarkil Guerrero", "Zarkil Vociferador" })
        {
            Pas(datos, idZarkil, P("Ojo de Zarkil", E(
                "Percibe y ataca a los enemigos escondidos.",
                "Senses and attacks hidden enemies.",
                "Percebe e ataca inimigos escondidos.",
                "能察觉并攻击隐匿的敌人。")));
        }
        foreach (string idZarkil in new[] { "Zarkil Acechador", "Zarkil Alado", "Zarkil Comandante", "Zarkil Guerrero", "Zarkil Vociferador", "Zarkilever" })
        {
            Pas(datos, idZarkil, P("Masacre Zarkil", E(
                "Con el clima Masacre de Nedukazal: +2 dado de crítico y +20% de daño crítico.",
                "Under Nedukazal's Massacre weather: +2 crit die and +20% critical damage.",
                "Com o clima Massacre de Nedukazal: +2 dado de crítico e +20% de dano crítico.",
                "处于内杜卡扎尔的「屠戮」天气时：暴击骰+2，暴击伤害+20%。")));
        }
        Pas(datos, "Zarkilever", P("Regeneración", E(
            "Recupera 4 de vida por turno.", "Recovers 4 health per turn.", "Recupera 4 de vida por turno.", "每回合恢复4点生命。")));

        Pas(datos, "Caníbal Kale'Tav",
            P("Evasión inicial", E(
                "Empieza el combate con 2 de Evasión (+2 Defensa hasta que reciba daño).",
                "Starts combat with 2 Evasion (+2 Defense until it takes damage).",
                "Começa o combate com 2 de Evasão (+2 Defesa até receber dano).",
                "战斗开始时拥有2层闪避（防御+2，受伤后消失）。")),
            P("Tentado por Sangre", E(
                "Al atacar a un enemigo con 60% de vida o menos: +2 dado de crítico, +15% de daño crítico y -2 Defensa (2 rondas).",
                "When attacking an enemy at 60% health or less: +2 crit die, +15% critical damage and -2 Defense (2 rounds).",
                "Ao atacar um inimigo com 60% de vida ou menos: +2 dado de crítico, +15% de dano crítico e -2 Defesa (2 rodadas).",
                "攻击生命不超过60%的敌人时：暴击骰+2，暴击伤害+15%，防御-2（2回合）。")));
        Pas(datos, "Guerrero Kale'Tav",
            P("Furioso por Herida", E(
                "Al recibir una Herida gana permanentemente +1 Fuerza, +1 Agilidad y +1 PA.",
                "When Wounded it permanently gains +1 Strength, +1 Agility and +1 AP.",
                "Ao receber uma Ferida ganha permanentemente +1 Força, +1 Agilidade e +1 PA.",
                "受到「伤口」时永久获得力量+1、敏捷+1、行动点+1。")),
            P("Regocijo Asesino", E(
                "Al matar a un enemigo gana permanentemente +10% de daño crítico y +4 Armadura.",
                "When it kills an enemy it permanently gains +10% critical damage and +4 Armor.",
                "Ao matar um inimigo ganha permanentemente +10% de dano crítico e +4 Armadura.",
                "击杀敌人后永久获得暴击伤害+10%、护甲+4。")));
        Pas(datos, "Gulek-Gul",
            P("Fuerza descomunal", E("+15% de daño.", "+15% damage.", "+15% de dano.", "伤害+15%。")),
            P("Inmóvil", E("No puede desplazarse.", "Cannot move.", "Não pode se deslocar.", "无法移动。")),
            P("Voluntad férrea", E(
                "Tiene un intento adicional en las salvaciones de Mental.",
                "Gets an extra attempt on Mental saves.",
                "Tem uma tentativa adicional nos testes de Mental.",
                "心智豁免有一次额外尝试机会。")),
            P("Martillo inestable", E(
                "Si recibe daño (Fortaleza de dificultad daño/2+2) o falla una salvación de Mental, suelta el martillo y pierde Martillo Listo.",
                "If it takes damage (Fortitude save, difficulty damage/2+2) or fails a Mental save, it drops the hammer and loses Hammer Ready.",
                "Se receber dano (Fortitude com dificuldade dano/2+2) ou falhar em um teste de Mental, solta o martelo e perde Martelo Pronto.",
                "受到伤害（坚韧豁免，难度为伤害/2+2）或心智豁免失败时，会丢下锤子并失去「巨锤就绪」。")));

        Pas(datos, "Draco de Hielo", P("Regeneración de armadura", E(
            "Recupera 1 de Armadura perdida por turno.", "Recovers 1 lost Armor per turn.", "Recupera 1 de Armadura perdida por turno.", "每回合恢复1点已损失的护甲。")));
        Pas(datos, "Faagdan", P("Regeneración", E(
            "Recupera 4 de vida por turno.", "Recovers 4 health per turn.", "Recupera 4 de vida por turno.", "每回合恢复4点生命。")));
        Pas(datos, "Pajaro Rompehielos", P("Vuelo frágil", E(
            "Su picotazo lo hace descender: sin vuelo es vulnerable.",
            "Its peck makes it descend: without flight it is vulnerable.",
            "Sua bicada o faz descer: sem voo fica vulnerável.",
            "啄击会使其降落：失去飞行后变得脆弱。")));

        // Aliento Negro: todos los "Corrupto" reciben un buff/debuff segun el nivel de Aliento Negro de la campana.
        foreach (string idCorrupto in new[] { "AlimaniaCorrompida", "Devorador Corrompido", "Guerrero Corrompido", "Pustula Corrompida",
            "Alabardero Vengador", "Arquero Vengador", "Predicador del Aliento Negro", "Soldado Vengador" })
        {
            Pas(datos, idCorrupto, P("Influencia del Aliento Negro", E(
                "Cambia según el nivel de Aliento Negro:\nDébil: -5% de daño, -1 Ataque, -5 Res. Necro.\nPresente: +1d4 necrótico, +5% de vida, regenera 1.\nFuerte: +1d6 necrótico, +1 Ataque, +10% de vida, regenera 3.\nEmpoderante: +1d8 necrótico, +2 Ataque, +15% de vida, regenera 5.\nSalvaciones de Mental y Fortaleza: -1% / +1% / +2% / +3%.",
                "Changes with the Black Breath level:\nWeak: -5% damage, -1 Attack, -5 Necrotic res.\nPresent: +1d4 necrotic, +5% health, regenerates 1.\nStrong: +1d6 necrotic, +1 Attack, +10% health, regenerates 3.\nEmpowering: +1d8 necrotic, +2 Attack, +15% health, regenerates 5.\nMental and Fortitude saves: -1% / +1% / +2% / +3%.",
                "Muda conforme o nível de Respiro Negro:\nFraco: -5% de dano, -1 Ataque, -5 Res. Necro.\nPresente: +1d4 necrótico, +5% de vida, regenera 1.\nForte: +1d6 necrótico, +1 Ataque, +10% de vida, regenera 3.\nFortalecedor: +1d8 necrótico, +2 Ataque, +15% de vida, regenera 5.\nTestes de Mental e Fortitude: -1% / +1% / +2% / +3%.",
                "随黑息等级变化：\n微弱：伤害-5%，攻击-1，死灵抗性-5。\n存在：额外1d4死灵伤害，生命+5%，每回合再生1。\n强烈：额外1d6死灵伤害，攻击+1，生命+10%，每回合再生3。\n赋能：额外1d8死灵伤害，攻击+2，生命+15%，每回合再生5。\n心智与坚韧豁免：-1% / +1% / +2% / +3%。")));
        }

        // Las pasivas van al final de cada lista.
        foreach (string clave in new List<string>(datos.Keys))
        {
            var ordenada = new List<BestiarioHabilidadInfo>();
            foreach (var h in datos[clave]) { if (!h.pasiva) ordenada.Add(h); }
            foreach (var h in datos[clave]) { if (h.pasiva) ordenada.Add(h); }
            datos[clave] = ordenada;
        }

        return datos;
    }
}
