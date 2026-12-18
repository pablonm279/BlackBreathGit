// ARCHIVO GENERADO desde el catalogo del taller de accesorios (TBB_Taller_Accesorios) + modificadores nuevos.
// Los valores T1..T4 vienen de la tabla; los textos estan en es / en / pt. Los modificadores con deshabilitado = true
// existen en el catalogo pero NO se generan hasta que su mecanica exista (ver nota en cada uno).
using System;
using System.Collections.Generic;

public static partial class CatalogoModificadoresArma
{
    // id de accesorio = 3000 + numero del taller (M001 = 3001 ... M150 = 3150); los nuevos siguen desde 3151. NO renumerar: se guardan en las partidas.
    public const int BaseIdAccesorio = 3000;

    private static Action<EfectosArmaCompilados, int, int, int> PersEf(Ef k)
    {
        return (fx, a, b, c) => fx.ef[(int)k] += a;
    }

    private static Action<EfectosArmaCompilados, int, int, int> AuraEf(Ef k)
    {
        return (fx, a, b, c) => fx.aura[(int)k] = Math.Max(fx.aura[(int)k], a);
    }

    private static ModificadorArmaDefinicion AddAccesorio(
        int n, string grupo, int tierMin, int[] v1, int[] v2,
        string cEs, string cEn, string cPt, string dEs, string dEn, string dPt,
        Action<EfectosArmaCompilados, int, int, int> compilar, int[] conflictos, bool deshabilitado)
    {
        ModificadorArmaDefinicion def = new ModificadorArmaDefinicion
        {
            id = BaseIdAccesorio + n, grupo = grupo, tierMinimo = tierMin, v1 = v1, v2 = v2, compilar = compilar, conflictos = conflictos, deshabilitado = deshabilitado
        };
        def.nombres[0] = "|" + "|" + cEs; def.nombres[1] = "|" + "|" + cEn; def.nombres[2] = "|" + "|" + cPt;
        def.descripciones[0] = dEs; def.descripciones[1] = dEn; def.descripciones[2] = dPt;
        positivosAccesorio.Add(def);
        porId[def.id] = def;
        return def;
    }

    private static void ConstruirAccesoriosProcedurales()
    {
        {
            var m = AddAccesorio(1, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Valerosa", "of the Valiant Aura", "da Aura Valorosa",
                "Aura (1 casilla): +{0} a las salvaciones Mentales.",
                "Aura (1 tile): +{0} to Mental saves.",
                "Aura (1 casa): +{0} nas salvaguardas Mentais.",
                AuraEf(Ef.TSMental), null, false);
        }
        {
            var m = AddAccesorio(2, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Recia", "of the Sturdy Aura", "da Aura Rija",
                "Aura (1 casilla): +{0} a las salvaciones de Fortaleza.",
                "Aura (1 tile): +{0} to Fortitude saves.",
                "Aura (1 casa): +{0} nas salvaguardas de Fortitude.",
                AuraEf(Ef.TSFortaleza), null, false);
        }
        {
            var m = AddAccesorio(3, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Certera", "of the Keen Aura", "da Aura Certeira",
                "Aura (1 casilla): +{0} de Ataque.",
                "Aura (1 tile): +{0} Attack.",
                "Aura (1 casa): +{0} de Ataque.",
                AuraEf(Ef.Ataque), null, false);
        }
        {
            var m = AddAccesorio(4, "Auras", 2, new[] { 0, 1, 2, 3 }, null,
                "del Aura Protectora", "of the Guarding Aura", "da Aura Protetora",
                "Aura (1 casilla): +{0} de Defensa.",
                "Aura (1 tile): +{0} Defense.",
                "Aura (1 casa): +{0} de Defesa.",
                AuraEf(Ef.Defensa), null, false);
        }
        {
            var m = AddAccesorio(5, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Acorazada", "of the Armored Aura", "da Aura Encouraçada",
                "Aura (1 casilla): +{0} de Armadura efectiva (no repara el deterioro).",
                "Aura (1 tile): +{0} effective Armor (does not repair deterioration).",
                "Aura (1 casa): +{0} de Armadura efetiva (não repara a deterioração).",
                AuraEf(Ef.Armadura), null, false);
        }
        {
            var m = AddAccesorio(6, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Regeneradora", "of the Regenerating Aura", "da Aura Regeneradora",
                "Aura (1 casilla): +{0} de Vida al comienzo del turno de cada beneficiario.",
                "Aura (1 tile): +{0} HP at the start of each recipient's turn.",
                "Aura (1 casa): +{0} de Vida no início do turno de cada beneficiário.",
                AuraEf(Ef.RegenVida), null, false);
        }
        {
            var m = AddAccesorio(7, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Brutal", "of the Brutal Aura", "da Aura Brutal",
                "Aura (1 casilla): +{0}% de daño físico (Cortante, Perforante y Contundente).",
                "Aura (1 tile): +{0}% physical damage (Slashing, Piercing and Bludgeoning).",
                "Aura (1 casa): +{0}% de dano físico (Cortante, Perfurante e Contundente).",
                AuraEf(Ef.DanioFisicoPct), null, false);
        }
        {
            var m = AddAccesorio(8, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura Resguardada", "of the Warded Aura", "da Aura Resguardada",
                "Aura (1 casilla): +{0}% de Resistencia Mágica.",
                "Aura (1 tile): +{0}% Magic Resistance.",
                "Aura (1 casa): +{0}% de Resistência Mágica.",
                AuraEf(Ef.RM), null, false);
        }
        {
            var m = AddAccesorio(9, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Blindada", "of the Plated Aura", "da Aura Blindada",
                "Aura (1 casilla): −{0}% de daño físico recibido.",
                "Aura (1 tile): −{0}% physical damage taken.",
                "Aura (1 casa): −{0}% de dano físico recebido.",
                AuraEf(Ef.ResFisicaPct), null, false);
        }
        {
            var m = AddAccesorio(10, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Prismática", "of the Prismatic Aura", "da Aura Prismática",
                "Aura (1 casilla): −{0}% de daño elemental recibido (los siete elementos).",
                "Aura (1 tile): −{0}% elemental damage taken (all seven elements).",
                "Aura (1 casa): −{0}% de dano elemental recebido (os sete elementos).",
                AuraEf(Ef.ResElemPct), null, false);
        }
        {
            var m = AddAccesorio(11, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Inspiradora", "of the Inspiring Aura", "da Aura Inspiradora",
                "Aura (1 casilla): +{0} de Iniciativa (se evalúa al ordenar los turnos).",
                "Aura (1 tile): +{0} Initiative (evaluated when turn order is set).",
                "Aura (1 casa): +{0} de Iniciativa (avaliada ao ordenar os turnos).",
                AuraEf(Ef.Iniciativa), null, false);
        }
        {
            var m = AddAccesorio(12, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura Impasible", "of the Stoic Aura", "da Aura Impassível",
                "Aura (1 casilla): −{0}% del daño adicional de los críticos recibidos.",
                "Aura (1 tile): −{0}% of the extra damage from critical hits taken.",
                "Aura (1 casa): −{0}% do dano adicional dos críticos recebidos.",
                AuraEf(Ef.ResCritAdicionalPct), null, false);
        }
        {
            var m = AddAccesorio(13, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Resguardo", "of the Sheltering Aura", "da Aura de Resguardo",
                "Aura (1 casilla): {0}% de probabilidad de evitar un estado negativo.",
                "Aura (1 tile): {0}% chance to avoid a negative status.",
                "Aura (1 casa): {0}% de chance de evitar um estado negativo.",
                AuraEf(Ef.ResEstadosPct), null, false);
        }
        {
            var m = AddAccesorio(14, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Conservación", "of the Preserving Aura", "da Aura de Conservação",
                "Aura (1 casilla): {0}% de probabilidad de impedir el deterioro de Armadura.",
                "Aura (1 tile): {0}% chance to prevent Armor deterioration.",
                "Aura (1 casa): {0}% de chance de impedir a deterioração de Armadura.",
                AuraEf(Ef.EvitarDeterioroPct), null, false);
        }
        {
            var m = AddAccesorio(15, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura Ágil", "of the Nimble Aura", "da Aura Ágil",
                "Aura (1 casilla): +{0} a las salvaciones de Reflejos.",
                "Aura (1 tile): +{0} to Reflex saves.",
                "Aura (1 casa): +{0} nas salvaguardas de Reflexos.",
                AuraEf(Ef.TSReflejos), null, false);
        }
        {
            var m = AddAccesorio(16, "Auras", 1, new[] { 1, 1, 2, 2 }, null,
                "del Aura de Aliento", "of the Breath Aura", "da Aura de Fôlego",
                "Aura (1 casilla): Reduce el Esfuerzo en {0} al inicio del turno.",
                "Aura (1 tile): Reduces Effort by {0} at the start of each turn.",
                "Aura (1 casa): Reduz o Esforço em {0} no início do turno.",
                AuraEf(Ef.RecuperaEsfuerzo), null, false);
        }
        {
            var m = AddAccesorio(17, "Auras", 1, new[] { 1, 1, 2, 3 }, null,
                "del Aura de Tenacidad", "of the Tenacious Aura", "da Aura de Tenacidade",
                "Aura (1 casilla): Resistencia a la pérdida de PA por efectos hostiles ({0}).",
                "Aura (1 tile): Resistance to AP loss from hostile effects ({0}).",
                "Aura (1 casa): Resistência à perda de PA por efeitos hostis ({0}).",
                null, null, true);
        }
        {
            var m = AddAccesorio(18, "Auras", 1, new[] { 1, 2, 3, 5 }, null,
                "del Aura de Celeridad", "of the Swift Aura", "da Aura de Celeridade",
                "Aura (1 casilla): {0}% de probabilidad de recuperar 1 PA al derrotar a un enemigo (una vez por turno).",
                "Aura (1 tile): {0}% chance to recover 1 AP on defeating an enemy (once per turn).",
                "Aura (1 casa): {0}% de chance de recuperar 1 PA ao derrotar um inimigo (uma vez por turno).",
                AuraEf(Ef.CeleridadPct), null, false);
        }
        {
            var m = AddAccesorio(19, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Sangre Fría", "of the Cold Blood Aura", "da Aura de Sangue Frio",
                "Aura (1 casilla): −{0}% de daño recibido con menos del 50% de Vida.",
                "Aura (1 tile): −{0}% damage taken while below 50% HP.",
                "Aura (1 casa): −{0}% de dano recebido com menos de 50% de Vida.",
                AuraEf(Ef.SangreFriaPct), null, false);
        }
        {
            var m = AddAccesorio(20, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Vigor Compartido", "of the Shared Vigor Aura", "da Aura de Vigor Compartilhado",
                "Aura (1 casilla): +{0} de Vida máxima (no cura al entrar en el aura).",
                "Aura (1 tile): +{0} max HP (does not heal on entering the aura).",
                "Aura (1 casa): +{0} de Vida máxima (não cura ao entrar na aura).",
                AuraEf(Ef.VidaMaxFija), null, false);
        }
        {
            var m = AddAccesorio(21, "Auras", 1, new[] { 1, 1, 2, 2 }, null,
                "del Aura de Vigilancia", "of the Watchful Aura", "da Aura de Vigilância",
                "Aura (1 casilla): +{0} de Ataque contra enemigos con estados negativos.",
                "Aura (1 tile): +{0} Attack against enemies with negative statuses.",
                "Aura (1 casa): +{0} de Ataque contra inimigos com estados negativos.",
                AuraEf(Ef.AtaqueVsAfligidos), null, false);
        }
        {
            var m = AddAccesorio(22, "Auras", 1, new[] { 2, 4, 6, 8 }, null,
                "del Aura de Hostigamiento", "of the Harrying Aura", "da Aura de Assédio",
                "Aura (1 casilla): +{0}% de daño contra enemigos con estados negativos.",
                "Aura (1 tile): +{0}% damage against enemies with negative statuses.",
                "Aura (1 casa): +{0}% de dano contra inimigos com estados negativos.",
                AuraEf(Ef.DanioVsAfligidosPct), null, false);
        }
        {
            var m = AddAccesorio(23, "Auras", 1, new[] { 1, 2, 2, 3 }, null,
                "del Aura de Amparo", "of the Shelter Aura", "da Aura de Amparo",
                "Aura (1 casilla): +{0} de Defensa contra ataques a distancia.",
                "Aura (1 tile): +{0} Defense against ranged attacks.",
                "Aura (1 casa): +{0} de Defesa contra ataques à distância.",
                AuraEf(Ef.DefensaVsDistancia), null, false);
        }
        {
            var m = AddAccesorio(24, "Auras", 1, new[] { 2, 4, 6, 8 }, null,
                "del Aura de Juramento", "of the Oath Aura", "da Aura de Juramento",
                "Aura (1 casilla): +{0}% de daño contra élites y jefes.",
                "Aura (1 tile): +{0}% damage against elites and bosses.",
                "Aura (1 casa): +{0}% de dano contra elites e chefes.",
                AuraEf(Ef.DanioEliteJefePct), null, false);
        }
        {
            var m = AddAccesorio(25, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Serenidad", "of the Serene Aura", "da Aura de Serenidade",
                "Aura (1 casilla): {0}% de probabilidad de evitar Sangrado.",
                "Aura (1 tile): {0}% chance to avoid Bleeding.",
                "Aura (1 casa): {0}% de chance de evitar Sangramento.",
                AuraEf(Ef.EvitarSangradoPct), null, false);
        }
        {
            var m = AddAccesorio(26, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Pureza", "of the Pure Aura", "da Aura de Pureza",
                "Aura (1 casilla): {0}% de probabilidad de evitar Veneno.",
                "Aura (1 tile): {0}% chance to avoid Poison.",
                "Aura (1 casa): {0}% de chance de evitar Veneno.",
                AuraEf(Ef.EvitarVenenoPct), null, false);
        }
        {
            var m = AddAccesorio(27, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Santuario", "of the Sanctuary Aura", "da Aura de Santuário",
                "Aura (1 casilla): +{5}% de resistencia al daño Divino y Necrótico.",
                "Aura (1 tile): +{5}% Divine and Necrotic resistance.",
                "Aura (1 casa): +{5}% de resistência a dano Divino e Necrótico.",
                AuraEf(Ef.ResDirectaDivNecro), null, false);
        }
        {
            var m = AddAccesorio(28, "Auras", 1, new[] { 1, 1, 2, 2 }, null,
                "del Aura de Ruptura", "of the Rending Aura", "da Aura de Ruptura",
                "Aura (1 casilla): +{0} de penetración de Armadura en ataques físicos.",
                "Aura (1 tile): +{0} Armor penetration on physical attacks.",
                "Aura (1 casa): +{0} de penetração de Armadura em ataques físicos.",
                AuraEf(Ef.Penetracion), null, false);
        }
        {
            var m = AddAccesorio(29, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Contrapeso", "of the Counterweight Aura", "da Aura de Contrapeso",
                "Aura (1 casilla): −{0}% de daño recibido de habilidades de área.",
                "Aura (1 tile): −{0}% damage taken from area abilities.",
                "Aura (1 casa): −{0}% de dano recebido de habilidades de área.",
                AuraEf(Ef.ResAreaPct), null, false);
        }
        {
            var m = AddAccesorio(30, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura del Ojo del Vigía", "of the Sentinel's Eye Aura", "da Aura do Olho do Vigia",
                "Aura (1 casilla): +{0} de Ataque en el primer ataque de cada combate.",
                "Aura (1 tile): +{0} Attack on the first attack of each combat.",
                "Aura (1 casa): +{0} de Ataque no primeiro ataque de cada combate.",
                AuraEf(Ef.AtaquePrimerAtaque), null, false);
        }
        {
            var m = AddAccesorio(31, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Filo Compartido", "of the Shared Edge Aura", "da Aura de Fio Compartilhado",
                "Aura (1 casilla): +{0}% de probabilidad adicional de crítico.",
                "Aura (1 tile): +{0}% additional critical chance.",
                "Aura (1 casa): +{0}% de chance adicional de crítico.",
                AuraEf(Ef.CritChancePct), null, false);
        }
        {
            var m = AddAccesorio(32, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Última Luz", "of the Last Light Aura", "da Aura de Última Luz",
                "Aura (1 casilla): +{0} a Fortaleza con menos del 25% de Vida.",
                "Aura (1 tile): +{0} Fortitude while below 25% HP.",
                "Aura (1 casa): +{0} de Fortitude com menos de 25% de Vida.",
                AuraEf(Ef.FortalezaBajaVida), null, false);
        }
        {
            var m = AddAccesorio(33, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Resurgimiento", "of the Resurgence Aura", "da Aura de Ressurgimento",
                "Aura (1 casilla): +{0}% de curación recibida.",
                "Aura (1 tile): +{0}% healing received.",
                "Aura (1 casa): +{0}% de cura recebida.",
                AuraEf(Ef.CuracionRecibidaPct), null, false);
        }
        {
            var m = AddAccesorio(34, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Vínculo", "of the Bond Aura", "da Aura de Vínculo",
                "Aura (1 casilla): +{0} a todas las salvaciones si hay otro aliado dentro del aura.",
                "Aura (1 tile): +{0} to all saves if another ally is inside the aura.",
                "Aura (1 casa): +{0} em todas as salvaguardas se houver outro aliado na aura.",
                AuraEf(Ef.TSVinculo), null, false);
        }
        {
            var m = AddAccesorio(35, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Eco", "of the Echo Aura", "da Aura de Eco",
                "Aura (1 casilla): {0}% de probabilidad de que un beneficio recibido dure 1 turno más.",
                "Aura (1 tile): {0}% chance that a received buff lasts 1 extra turn.",
                "Aura (1 casa): {0}% de chance de um benefício recebido durar mais 1 turno.",
                AuraEf(Ef.EcoBuffPct), null, false);
        }
        {
            var m = AddAccesorio(36, "Auras", 1, new[] { 5, 10, 15, 20 }, null,
                "del Aura de Ancla", "of the Anchor Aura", "da Aura de Âncora",
                "Aura (1 casilla): {0}% de probabilidad de resistir empujes y jalones.",
                "Aura (1 tile): {0}% chance to resist being pushed or pulled.",
                "Aura (1 casa): {0}% de chance de resistir empurrões e puxões.",
                AuraEf(Ef.AnclaPct), null, false);
        }
        {
            var m = AddAccesorio(37, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Cenizas", "of the Ashen Aura", "da Aura de Cinzas",
                "Aura (1 casilla): Si un atacante causa daño cuerpo a cuerpo y falla la TS de Reflejos (CD 12), recibe {0} de daño de Fuego.",
                "Aura (1 tile): An attacker who deals melee damage takes {0} Fire damage if they fail a Reflex save (DC 12).",
                "Aura (1 casa): Quem causa dano corpo a corpo sofre {0} de dano de Fogo se falhar no teste de Reflexos (CD 12).",
                AuraEf(Ef.CenizasDano), null, false);
        }
        {
            var m = AddAccesorio(38, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Escarcha", "of the Frost Aura", "da Aura de Geada",
                "Aura (1 casilla): Si un atacante causa daño cuerpo a cuerpo y falla la TS de Reflejos (CD 12), recibe {0} de daño de Hielo.",
                "Aura (1 tile): An attacker who deals melee damage takes {0} Ice damage if they fail a Reflex save (DC 12).",
                "Aura (1 casa): Quem causa dano corpo a corpo sofre {0} de dano de Gelo se falhar no teste de Reflexos (CD 12).",
                AuraEf(Ef.EscarchaDano), null, false);
        }
        {
            var m = AddAccesorio(39, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Claridad", "of the Clarity Aura", "da Aura de Clareza",
                "Aura (1 casilla): +{0} a Mental contra habilidades de origen mágico.",
                "Aura (1 tile): +{0} Mental against abilities of magical origin.",
                "Aura (1 casa): +{0} de Mental contra habilidades de origem mágica.",
                AuraEf(Ef.TSMentalVsMagia), null, false);
        }
        {
            var m = AddAccesorio(40, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Sombra", "of the Shadow Aura", "da Aura de Sombra",
                "Aura (1 casilla): +{0} de Defensa contra el primer ataque recibido en el combate.",
                "Aura (1 tile): +{0} Defense against the first attack received in combat.",
                "Aura (1 casa): +{0} de Defesa contra o primeiro ataque recebido no combate.",
                AuraEf(Ef.DefensaPrimerAtaque), null, false);
        }
        {
            var m = AddAccesorio(41, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Disciplina", "of the Discipline Aura", "da Aura de Disciplina",
                "Aura (1 casilla): {0}% de probabilidad de ahorrar 1 punto de Esfuerzo al usarlo.",
                "Aura (1 tile): {0}% chance to save 1 point of Effort when using it.",
                "Aura (1 casa): {0}% de chance de poupar 1 ponto de Esforço ao usá-lo.",
                AuraEf(Ef.DisciplinaPct), null, false);
        }
        {
            var m = AddAccesorio(42, "Auras", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aura de Redención", "of the Redemption Aura", "da Aura de Redenção",
                "Aura (1 casilla): Al derrotar a un enemigo, cura {0} de Vida a los aliados vecinos (una vez por turno).",
                "Aura (1 tile): On defeating an enemy, heals {0} HP to neighboring allies (once per turn).",
                "Aura (1 casa): Ao derrotar um inimigo, cura {0} de Vida aos aliados vizinhos (uma vez por turno).",
                AuraEf(Ef.RedencionCura), null, false);
        }
        {
            var m = AddAccesorio(43, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Ignífuga", "of the Fireproof Aura", "da Aura Ignífuga",
                "Aura (1 casilla): −{0}% de daño de Fuego recibido.",
                "Aura (1 tile): −{0}% Fire damage taken.",
                "Aura (1 casa): −{0}% de dano de Fogo recebido.",
                AuraEf(Ef.ResPctFuego), null, false);
        }
        {
            var m = AddAccesorio(44, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Aislante", "of the Insulating Aura", "da Aura Isolante",
                "Aura (1 casilla): −{0}% de daño de Hielo recibido.",
                "Aura (1 tile): −{0}% Ice damage taken.",
                "Aura (1 casa): −{0}% de dano de Gelo recebido.",
                AuraEf(Ef.ResPctHielo), null, false);
        }
        {
            var m = AddAccesorio(45, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Aterrada", "of the Grounded Aura", "da Aura Aterrada",
                "Aura (1 casilla): −{0}% de daño de Rayo recibido.",
                "Aura (1 tile): −{0}% Lightning damage taken.",
                "Aura (1 casa): −{0}% de dano de Raio recebido.",
                AuraEf(Ef.ResPctRayo), null, false);
        }
        {
            var m = AddAccesorio(46, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Inerte", "of the Inert Aura", "da Aura Inerte",
                "Aura (1 casilla): −{0}% de daño de Ácido recibido.",
                "Aura (1 tile): −{0}% Acid damage taken.",
                "Aura (1 casa): −{0}% de dano de Ácido recebido.",
                AuraEf(Ef.ResPctAcido), null, false);
        }
        {
            var m = AddAccesorio(47, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Disipadora", "of the Dispelling Aura", "da Aura Dissipadora",
                "Aura (1 casilla): −{0}% de daño de Arcano recibido.",
                "Aura (1 tile): −{0}% Arcane damage taken.",
                "Aura (1 casa): −{0}% de dano de Arcano recebido.",
                AuraEf(Ef.ResPctArcano), null, false);
        }
        {
            var m = AddAccesorio(48, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Consagrada", "of the Hallowed Aura", "da Aura Consagrada",
                "Aura (1 casilla): −{0}% de daño de Necrótico recibido.",
                "Aura (1 tile): −{0}% Necrotic damage taken.",
                "Aura (1 casa): −{0}% de dano de Necrótico recebido.",
                AuraEf(Ef.ResPctNecro), null, false);
        }
        {
            var m = AddAccesorio(49, "Auras", 1, new[] { 3, 5, 7, 10 }, null,
                "del Aura Profana", "of the Unhallowed Aura", "da Aura Profana",
                "Aura (1 casilla): −{0}% de daño de Divino recibido.",
                "Aura (1 tile): −{0}% Divine damage taken.",
                "Aura (1 casa): −{0}% de dano de Divino recebido.",
                AuraEf(Ef.ResPctDivino), null, false);
        }
        {
            var m = AddAccesorio(50, "Atributos", 1, new[] { 1, 1, 2, 2 }, null,
                "de la Fuerza", "of Strength", "da Força",
                "+{0} de Fuerza.",
                "+{0} Strength.",
                "+{0} de Força.",
                (fx, a, b, c) => { fx.fuerzaPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(51, "Atributos", 1, new[] { 1, 1, 2, 2 }, null,
                "de la Agilidad", "of Agility", "da Agilidade",
                "+{0} de Agilidad.",
                "+{0} Agility.",
                "+{0} de Agilidade.",
                (fx, a, b, c) => { fx.agilidadPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(52, "Atributos", 1, new[] { 1, 1, 2, 2 }, null,
                "del Poder", "of Power", "do Poder",
                "+{0} de Poder.",
                "+{0} Power.",
                "+{0} de Poder.",
                (fx, a, b, c) => { fx.poderPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(53, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Iniciativa", "of Initiative", "da Iniciativa",
                "+{0} de Iniciativa.",
                "+{0} Initiative.",
                "+{0} de Iniciativa.",
                (fx, a, b, c) => { fx.iniciativaPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(54, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Puntería", "of Aim", "da Pontaria",
                "+{0} de Ataque.",
                "+{0} Attack.",
                "+{0} de Ataque.",
                (fx, a, b, c) => { fx.ataque += a; }, null, false);
        }
        {
            var m = AddAccesorio(55, "Atributos", 2, new[] { 0, 1, 2, 3 }, null,
                "de la Defensa", "of Defense", "da Defesa",
                "+{0} de Defensa.",
                "+{0} Defense.",
                "+{0} de Defesa.",
                (fx, a, b, c) => { fx.defensaPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(56, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "del Blindaje", "of Plating", "da Blindagem",
                "+{0} de Armadura.",
                "+{0} Armor.",
                "+{0} de Armadura.",
                (fx, a, b, c) => { fx.armaduraPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(57, "Atributos", 1, new[] { 3, 5, 7, 10 }, null,
                "de la Vitalidad", "of Vitality", "da Vitalidade",
                "+{0}% de Vida máxima.",
                "+{0}% max HP.",
                "+{0}% de Vida máxima.",
                (fx, a, b, c) => { fx.vitalidadPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(58, "Atributos", 1, new[] { 1, 1, 2, 2 }, null,
                "del Esfuerzo", "of Exertion", "do Esforço",
                "+{0} de Esfuerzo máximo.",
                "+{0} max Effort.",
                "+{0} de Esforço máximo.",
                null, null, true);
        }
        {
            var m = AddAccesorio(59, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Fortaleza", "of Fortitude", "da Fortitude",
                "+{0} a las salvaciones de Fortaleza.",
                "+{0} to Fortitude saves.",
                "+{0} nas salvaguardas de Fortitude.",
                (fx, a, b, c) => { fx.tsFortaleza += a; }, null, false);
        }
        {
            var m = AddAccesorio(60, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "de los Reflejos", "of Reflexes", "dos Reflexos",
                "+{0} a las salvaciones de Reflejos.",
                "+{0} to Reflex saves.",
                "+{0} nas salvaguardas de Reflexos.",
                (fx, a, b, c) => { fx.tsReflejos += a; }, null, false);
        }
        {
            var m = AddAccesorio(61, "Atributos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Mente", "of the Mind", "da Mente",
                "+{0} a las salvaciones Mentales.",
                "+{0} to Mental saves.",
                "+{0} nas salvaguardas Mentais.",
                (fx, a, b, c) => { fx.tsMental += a; }, null, false);
        }
        {
            var m = AddAccesorio(62, "Atributos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Resguardo Arcano", "of the Arcane Ward", "do Resguardo Arcano",
                "+{0}% de Resistencia Mágica.",
                "+{0}% Magic Resistance.",
                "+{0}% de Resistência Mágica.",
                (fx, a, b, c) => { fx.resistenciaMagicaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(63, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "de la Brutalidad", "of Brutality", "da Brutalidade",
                "+{0}% de daño físico.",
                "+{0}% physical damage.",
                "+{0}% de dano físico.",
                (fx, a, b, c) => { fx.danioFisicoPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(64, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Elemento", "of the Elements", "do Elemento",
                "+{0}% de daño elemental (cualquier elemento).",
                "+{0}% elemental damage (any element).",
                "+{0}% de dano elemental (qualquer elemento).",
                PersEf(Ef.DanioElementalGeneralPct), null, false);
        }
        {
            var m = AddAccesorio(65, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Crítico Devastador", "of Devastating Crits", "do Crítico Devastador",
                "+{0}% de daño crítico.",
                "+{0}% critical damage.",
                "+{0}% de dano crítico.",
                (fx, a, b, c) => { fx.critDanioPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(66, "Ofensivos", 1, new[] { 1, 1, 2, 2 }, new[] { 5, 5, 10, 10 }, // v2 = % mostrado (1 dado = 5%)
                "del Ojo Letal", "of the Lethal Eye", "do Olho Letal",
                "+{1}% de probabilidad de crítico.",
                "+{1}% crit chance.",
                "+{1}% de chance de crítico.",
                (fx, a, b, c) => { fx.critDado += a; }, null, false);
        }
        {
            var m = AddAccesorio(67, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Cazador de Heridos", "of the Wound Hunter", "do Caçador de Feridos",
                "+{0}% de daño contra enemigos Heridos.",
                "+{0}% damage against Wounded enemies.",
                "+{0}% de dano contra inimigos Feridos.",
                PersEf(Ef.DanioVsHeridosPct), null, false);
        }
        {
            var m = AddAccesorio(68, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Cazador de Afligidos", "of the Affliction Hunter", "do Caçador de Aflitos",
                "+{0}% de daño contra objetivos con algún estado negativo.",
                "+{0}% damage against targets with any negative status.",
                "+{0}% de dano contra alvos com algum estado negativo.",
                (fx, a, b, c) => { fx.cazadorAfligidosPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(69, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "del Rompecoraza", "of the Armorbreaker", "do Quebra-armadura",
                "+{0}% de daño físico por cada punto de Armadura actual del enemigo.",
                "+{0}% physical damage per point of the enemy's current Armor.",
                "+{0}% de dano físico por cada ponto de Armadura atual do inimigo.",
                (fx, a, b, c) => { fx.castigoBlindajePct += a; }, null, false);
        }
        {
            var m = AddAccesorio(70, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Golpe Inaugural", "of the Opening Strike", "do Golpe Inaugural",
                "+{0}% de daño en el primer ataque de cada combate.",
                "+{0}% damage on the first attack of each combat.",
                "+{0}% de dano no primeiro ataque de cada combate.",
                (fx, a, b, c) => { fx.golpeInicialPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(71, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Remate", "of the Finisher", "do Arremate",
                "+{0}% de daño por cada 25% de vida máxima que le falte al objetivo.",
                "+{0}% damage for each full 25% of max HP the target is missing.",
                "+{0}% de dano por cada 25% de vida máxima que falte ao alvo.",
                (fx, a, b, c) => { fx.ejecucionPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(72, "Ofensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Presión", "of Pressure", "da Pressão",
                "+{0} de Ataque al usar Esfuerzo.",
                "+{0} Attack when using Effort.",
                "+{0} de Ataque ao usar Esforço.",
                (fx, a, b, c) => { fx.precisionPresionAtaque += a; }, null, false);
        }
        {
            var m = AddAccesorio(73, "Ofensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "de la Furia", "of Fury", "da Fúria",
                "+{0}% de daño por cada 25% de vida máxima que te falte.",
                "+{0}% damage for each full 25% of your max HP you are missing.",
                "+{0}% de dano por cada 25% de vida máxima que falte a você.",
                (fx, a, b, c) => { fx.furiaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(74, "Ofensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Penetración", "of Penetration", "da Penetração",
                "Ignora {0} de Armadura en el daño físico.",
                "Ignores {0} Armor on physical damage.",
                "Ignora {0} de Armadura no dano físico.",
                (fx, a, b, c) => { fx.penetracion += a; }, null, false);
        }
        {
            var m = AddAccesorio(75, "Ofensivos", 2, new[] { 0, 1, 2, 3 }, null,
                "del Quebranto", "of Sundering", "do Quebranto",
                "+{0} de deterioro adicional de Armadura al impactar.",
                "+{0} additional Armor deterioration on hit.",
                "+{0} de deterioração adicional de Armadura ao acertar.",
                (fx, a, b, c) => { fx.ruptura += a; }, null, false);
        }
        {
            var m = AddAccesorio(76, "Ofensivos", 2, new[] { 0, 1, 2, 3 }, null,
                "de la Grieta", "of the Gap", "da Fenda",
                "+{0} de deterioro adicional de Defensa al impactar.",
                "+{0} additional Defense deterioration on hit.",
                "+{0} de deterioração adicional de Defesa ao acertar.",
                (fx, a, b, c) => { fx.golpePreciso += a; }, null, false);
        }
        {
            var m = AddAccesorio(77, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Venganza", "of Vengeance", "da Vingança",
                "Tras recibir daño, el siguiente ataque inflige +{0}% de daño (no acumulable).",
                "After taking damage, the next attack deals +{0}% damage (does not stack).",
                "Após receber dano, o próximo ataque causa +{0}% de dano (não acumulável).",
                (fx, a, b, c) => { fx.venganzaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(78, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Matagigantes", "of the Giant-Slayer", "do Mata-gigantes",
                "+{0}% de daño contra élites y jefes.",
                "+{0}% damage against elites and bosses.",
                "+{0}% de dano contra elites e chefes.",
                PersEf(Ef.DanioEliteJefePct), null, false);
        }
        {
            var m = AddAccesorio(79, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Rastreador", "of the Tracker", "do Rastreador",
                "+{0}% de daño contra enemigos de tipo {4}.",
                "+{0}% damage against enemies of type {4}.",
                "+{0}% de dano contra inimigos do tipo {4}.",
                null, null, false);
            m.compilarConTag = (fx, a, b, c, tag) => { fx.bonusContraTag.Add(new BonusContraTagFx { tag = tag, ataque = 0, danioPct = a }); };
        }
        {
            var m = AddAccesorio(80, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Azote de los Muertos", "of the Undead Scourge", "do Flagelo dos Mortos",
                "+{0}% de daño contra No Muertos.",
                "+{0}% damage against the Undead.",
                "+{0}% de dano contra Mortos-vivos.",
                (fx, a, b, c) => { fx.bonusContraTag.Add(new BonusContraTagFx { tag = "Nomuerto", ataque = 0, danioPct = a }); }, null, false);
        }
        {
            var m = AddAccesorio(81, "Ofensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Cazador de Bestias", "of the Beast Hunter", "do Caçador de Feras",
                "+{0}% de daño contra Bestias.",
                "+{0}% damage against Beasts.",
                "+{0}% de dano contra Feras.",
                (fx, a, b, c) => { fx.bonusContraTag.Add(new BonusContraTagFx { tag = "Bestia", ataque = 0, danioPct = a }); }, null, false);
        }
        {
            var m = AddAccesorio(82, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "de las Llamas", "of Flames", "das Chamas",
                "+1d{0} de daño de fuego por ataque.",
                "+1d{0} fire damage per attack.",
                "+1d{0} de dano de fogo por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[4] += a; fx.elementoCritico[4] = true; }, null, false);
        }
        {
            var m = AddAccesorio(83, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "de la Escarcha", "of Frost", "da Geada",
                "+1d{0} de daño de hielo por ataque.",
                "+1d{0} ice damage per attack.",
                "+1d{0} de dano de gelo por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[5] += a; fx.elementoCritico[5] = true; }, null, false);
        }
        {
            var m = AddAccesorio(84, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "del Trueno", "of Thunder", "do Trovão",
                "+1d{0} de daño de rayo por ataque.",
                "+1d{0} lightning damage per attack.",
                "+1d{0} de dano de raio por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[6] += a; fx.elementoCritico[6] = true; }, null, false);
        }
        {
            var m = AddAccesorio(85, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "del Ácido", "of Acid", "do Ácido",
                "+1d{0} de daño de ácido por ataque.",
                "+1d{0} acid damage per attack.",
                "+1d{0} de dano de ácido por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[7] += a; fx.elementoCritico[7] = true; }, null, false);
        }
        {
            var m = AddAccesorio(86, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "de lo Arcano", "of Arcana", "do Arcano",
                "+1d{0} de daño arcano por ataque.",
                "+1d{0} arcane damage per attack.",
                "+1d{0} de dano arcano por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[8] += a; fx.elementoCritico[8] = true; }, null, false);
        }
        {
            var m = AddAccesorio(87, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "de la Muerte", "of Death", "da Morte",
                "+1d{0} de daño necrótico por ataque.",
                "+1d{0} necrotic damage per attack.",
                "+1d{0} de dano necrótico por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[9] += a; fx.elementoCritico[9] = true; }, null, false);
        }
        {
            var m = AddAccesorio(88, "Ofensivos", 1, new[] { 2, 3, 4, 5 }, null,
                "de la Luz", "of Light", "da Luz",
                "+1d{0} de daño divino por ataque.",
                "+1d{0} divine damage per attack.",
                "+1d{0} de dano divino por ataque.",
                (fx, a, b, c) => { fx.bonusDanioElemento[11] += a; fx.elementoCritico[11] = true; }, null, false);
        }
        {
            var m = AddAccesorio(89, "Defensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Blindaje", "of Plating", "da Blindagem",
                "−{0}% de daño físico recibido.",
                "−{0}% physical damage taken.",
                "−{0}% de dano físico recebido.",
                (fx, a, b, c) => { fx.resFisicaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(90, "Defensivos", 1, new[] { 3, 5, 7, 10 }, null,
                "del Prisma", "of the Prism", "do Prisma",
                "−{0}% de daño elemental recibido (los siete elementos).",
                "−{0}% elemental damage taken (all seven elements).",
                "−{0}% de dano elemental recebido (os sete elementos).",
                (fx, a, b, c) => { fx.resElementalGeneralPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(91, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Deflexión", "of Deflection", "da Deflexão",
                "−{0}% de daño físico recibido de ataques a distancia.",
                "−{0}% physical damage taken from ranged attacks.",
                "−{0}% de dano físico recebido de ataques à distância.",
                (fx, a, b, c) => { fx.protDistanciaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(92, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Fortificación", "of Fortification", "da Fortificação",
                "−{0}% de daño físico recibido de ataques cuerpo a cuerpo.",
                "−{0}% physical damage taken from melee attacks.",
                "−{0}% de dano físico recebido de ataques corpo a corpo.",
                (fx, a, b, c) => { fx.protCuerpoACuerpoPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(93, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Dispersión", "of Dispersion", "da Dispersão",
                "−{0}% de daño recibido de habilidades de área.",
                "−{0}% damage taken from area abilities.",
                "−{0}% de dano recebido de habilidades de área.",
                (fx, a, b, c) => { fx.protAreaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(94, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Impasibilidad", "of Stoicism", "da Impassibilidade",
                "−{0}% del daño adicional de los críticos recibidos.",
                "−{0}% of the extra damage from critical hits taken.",
                "−{0}% do dano adicional dos críticos recebidos.",
                (fx, a, b, c) => { fx.resCriticoAdicionalPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(95, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Amortiguación", "of Cushioning", "do Amortecimento",
                "{0}% de probabilidad de que un crítico recibido cuente como un golpe normal.",
                "{0}% chance to take a normal hit instead of a critical hit.",
                "{0}% de chance de receber um acerto normal em vez de um crítico.",
                (fx, a, b, c) => { fx.protCriticoPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(96, "Defensivos", 1, new[] { 10, 15, 20, 25 }, null,
                "de la Cauterización", "of Cauterization", "da Cauterização",
                "{0}% de probabilidad de evitar el Sangrado.",
                "{0}% chance to resist Bleed.",
                "{0}% de chance de evitar Sangramento.",
                (fx, a, b, c) => { fx.protSangradoPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(97, "Defensivos", 1, new[] { 10, 15, 20, 25 }, null,
                "del Antídoto", "of the Antidote", "do Antídoto",
                "{0}% de probabilidad de evitar el Veneno.",
                "{0}% chance to resist Poison.",
                "{0}% de chance de evitar Veneno.",
                (fx, a, b, c) => { fx.protVenenoPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(98, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Pureza", "of Purity", "da Pureza",
                "{0}% de probabilidad de evitar un estado negativo.",
                "{0}% chance to resist a negative status.",
                "{0}% de chance de evitar um estado negativo.",
                (fx, a, b, c) => { fx.resEstadosPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(99, "Defensivos", 1, new[] { 10, 15, 20, 25 }, null,
                "del Temple", "of Tempering", "da Têmpera",
                "{0}% de probabilidad de evitar cada deterioro de Armadura.",
                "{0}% chance to avoid each Armor deterioration.",
                "{0}% de chance de evitar cada deterioração de Armadura.",
                (fx, a, b, c) => { fx.evitarDeterioroPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(100, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Reparación", "of Mending", "do Reparo",
                "Recupera {0} de Armadura cada 3 turnos.",
                "Restores {0} Armor every 3 turns.",
                "Recupera {0} de Armadura a cada 3 turnos.",
                (fx, a, b, c) => { fx.regenArmaduraCada3Turnos += a; }, null, false);
        }
        {
            var m = AddAccesorio(101, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Regeneración", "of Regeneration", "da Regeneração",
                "Recupera {0} de Vida al comienzo de cada turno.",
                "Restores {0} HP at the start of each turn.",
                "Recupera {0} de Vida no início de cada turno.",
                (fx, a, b, c) => { fx.regenVidaPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(102, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Recuperación", "of Recovery", "da Recuperação",
                "+{0}% de curación recibida.",
                "+{0}% healing received.",
                "+{0}% de cura recebida.",
                PersEf(Ef.CuracionRecibidaPct), null, false);
        }
        {
            var m = AddAccesorio(103, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Desesperación", "of Desperation", "do Desespero",
                "+{0} de Defensa mientras la Vida sea inferior al 50%.",
                "+{0} Defense while HP is below 50%.",
                "+{0} de Defesa enquanto a Vida estiver abaixo de 50%.",
                (fx, a, b, c) => { fx.defensaDesesperada += a; }, null, false);
        }
        {
            var m = AddAccesorio(104, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Último Bastión", "of the Last Bastion", "do Último Bastião",
                "−{0}% de todo el daño recibido mientras la Vida sea inferior al 25%.",
                "−{0}% of all damage taken while HP is below 25%.",
                "−{0}% de todo o dano recebido enquanto a Vida estiver abaixo de 25%.",
                (fx, a, b, c) => { fx.ultimoBastionPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(105, "Defensivos", 3, new[] { 0, 0, 1, 1 }, null,
                "de la Segunda Oportunidad", "of the Second Chance", "da Segunda Chance",
                "Una vez por combate, sobrevive con 1 de Vida a un golpe que sería mortal.",
                "Once per combat, survive a lethal blow with 1 HP.",
                "Uma vez por combate, sobrevive com 1 de Vida a um golpe que seria mortal.",
                (fx, a, b, c) => { fx.segundaOportunidad = true; }, null, false);
        }
        {
            var m = AddAccesorio(106, "Defensivos", 1, new[] { 1, 2, 3, 4 }, new[] { 3, 6, 9, 12 },
                "de la Adaptación", "of Adaptation", "da Adaptação",
                "Cada golpe que te daña reduce un {0}% el daño que recibes el resto del combate (máx. 3 acumulaciones, {1}%).",
                "Each hit that damages you reduces damage taken by {0}% for the rest of combat (max 3 stacks, {1}%).",
                "Cada golpe que causa dano a você reduz o dano recebido em {0}% até o fim do combate (máx. 3 acúmulos, {1}%).",
                (fx, a, b, c) => { fx.adaptativaPctPorAcumulacion += a; fx.adaptativaPctMax += b; }, null, false);
        }
        {
            var m = AddAccesorio(107, "Defensivos", 1, new[] { 5, 10, 15, 20 }, null,
                "del Escudo Arcano", "of the Arcane Shield", "do Escudo Arcano",
                "+{0}% de Resistencia Mágica.",
                "+{0}% Magic Resistance.",
                "+{0}% de Resistência Mágica.",
                (fx, a, b, c) => { fx.resistenciaMagicaPct += a; }, new[] { 3062 }, false);
        }
        {
            var m = AddAccesorio(108, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "del Fuego Domado", "of Tamed Fire", "do Fogo Domado",
                "+{5}% de resistencia a fuego.",
                "+{5}% fire resistance.",
                "+{5}% de resistência a fogo.",
                (fx, a, b, c) => { fx.resElemento[4] += a; }, null, false);
        }
        {
            var m = AddAccesorio(109, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "del Hielo Quieto", "of Still Ice", "do Gelo Quieto",
                "+{5}% de resistencia a hielo.",
                "+{5}% ice resistance.",
                "+{5}% de resistência a gelo.",
                (fx, a, b, c) => { fx.resElemento[5] += a; }, null, false);
        }
        {
            var m = AddAccesorio(110, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Descarga Contenida", "of the Held Discharge", "da Descarga Contida",
                "+{5}% de resistencia a rayo.",
                "+{5}% lightning resistance.",
                "+{5}% de resistência a raio.",
                (fx, a, b, c) => { fx.resElemento[6] += a; }, null, false);
        }
        {
            var m = AddAccesorio(111, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Base Neutra", "of the Neutral Base", "da Base Neutra",
                "+{5}% de resistencia a ácido.",
                "+{5}% acid resistance.",
                "+{5}% de resistência a ácido.",
                (fx, a, b, c) => { fx.resElemento[7] += a; }, null, false);
        }
        {
            var m = AddAccesorio(112, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Trama Rota", "of the Broken Weave", "da Trama Rompida",
                "+{5}% de resistencia a arcano.",
                "+{5}% arcane resistance.",
                "+{5}% de resistência a arcano.",
                (fx, a, b, c) => { fx.resElemento[8] += a; }, null, false);
        }
        {
            var m = AddAccesorio(113, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "del Último Aliento", "of the Last Breath", "do Último Fôlego",
                "+{5}% de resistencia a necrótico.",
                "+{5}% necrotic resistance.",
                "+{5}% de resistência a necrótico.",
                (fx, a, b, c) => { fx.resElemento[9] += a; }, null, false);
        }
        {
            var m = AddAccesorio(114, "Defensivos", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Fe Callada", "of Quiet Faith", "da Fé Calada",
                "+{5}% de resistencia a divino.",
                "+{5}% divine resistance.",
                "+{5}% de resistência a divino.",
                (fx, a, b, c) => { fx.resElemento[11] += a; }, null, false);
        }
        {
            var m = AddAccesorio(115, "Estados y control", 1, new[] { 10, 15, 20, 25 }, new[] { 1, 2, 3, 4 },
                "de la Sangría", "of Bloodletting", "da Sangria",
                "Al causar daño, tienes un {0}% de probabilidad de aplicar Sangrado +{1}.",
                "Dealing damage has a {0}% chance to apply Bleed +{1}.",
                "Ao causar dano, há {0}% de chance de aplicar Sangramento +{1}.",
                (fx, a, b, c) => { var d = Imp("Sangrado", a, 1, 0, 0); d.stacksSangrado = b; fx.impactos.Add(d); }, null, false);
        }
        {
            var m = AddAccesorio(116, "Estados y control", 1, new[] { 10, 15, 20, 25 }, new[] { 1, 2, 3, 4 },
                "de la Víbora", "of the Viper", "da Víbora",
                "Al causar daño, tienes un {0}% de probabilidad de aplicar Veneno +{1}.",
                "Dealing damage has a {0}% chance to apply Poison +{1}.",
                "Ao causar dano, há {0}% de chance de aplicar Veneno +{1}.",
                (fx, a, b, c) => { var d = Imp("Veneno", a, 1, 0, 0); d.stacksVeneno = b; fx.impactos.Add(d); }, null, false);
        }
        {
            var m = AddAccesorio(117, "Estados y control", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Sangre Espesa", "of Thick Blood", "do Sangue Espesso",
                "−{0}% de la pérdida de Vida máxima por Sangrado.",
                "−{0}% of the max HP lost to Bleeding.",
                "−{0}% da perda de Vida máxima por Sangramento.",
                PersEf(Ef.SangreEspesaPct), null, false);
        }
        {
            var m = AddAccesorio(118, "Estados y control", 1, new[] { 5, 10, 15, 20 }, null,
                "del Antídoto Latente", "of the Latent Antidote", "do Antídoto Latente",
                "−{0}% del daño por Veneno.",
                "−{0}% of Poison damage.",
                "−{0}% do dano por Veneno.",
                PersEf(Ef.AntidotoPct), null, false);
        }
        {
            var m = AddAccesorio(119, "Estados y control", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Herida Persistente", "of the Lingering Wound", "da Ferida Persistente",
                "{0}% de probabilidad de dejar Herido al objetivo al causar daño.",
                "{0}% chance to leave the target Wounded when dealing damage.",
                "{0}% de chance de deixar o alvo Ferido ao causar dano.",
                PersEf(Ef.HeridaPersistentePct), null, false);
        }
        {
            var m = AddAccesorio(120, "Estados y control", 1, new[] { 5, 10, 15, 20 }, null,
                "del Desaliento", "of Dismay", "do Desânimo",
                "{0}% de probabilidad de exigir al objetivo una TS Mental (CD 12). Si falla, pierde 2 de TS Mental durante 1 turno.",
                "{0}% chance to force a Mental save (DC 12). On failure, the target loses 2 to Mental saves for 1 turn.",
                "{0}% de chance de exigir um teste Mental (CD 12). Se falhar, o alvo perde 2 na salvaguarda Mental por 1 turno.",
                (fx, a, b, c) => { var d = Imp(T("Desanimado", "Dismayed", "Desanimado"), a, 1, 3, 12); d.modTSMental = -2; fx.impactos.Add(d); }, null, false);
        }
        {
            var m = AddAccesorio(121, "Estados y control", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Concentración Rota", "of Broken Focus", "do Foco Quebrado",
                "Al causar daño, tienes un {0}% de probabilidad de reducir el Ataque del objetivo en 1 durante 1 turno.",
                "Dealing damage has a {0}% chance to reduce the target's Attack by 1 for 1 turn.",
                "Ao causar dano, há {0}% de chance de reduzir o Ataque do alvo em 1 por 1 turno.",
                (fx, a, b, c) => { var d = Imp(T("Concentración rota", "Broken focus", "Foco quebrado"), a, 1, 0, 0); d.modAtaque = -1; fx.impactos.Add(d); }, null, false);
        }
        {
            var m = AddAccesorio(122, "Estados y control", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aplomo", "of Composure", "do Aprumo",
                "+{0} a Fortaleza contra la pérdida de PA.",
                "+{0} Fortitude against AP loss.",
                "+{0} de Fortitude contra a perda de PA.",
                PersEf(Ef.AplomoPA), null, false);
        }
        {
            var m = AddAccesorio(123, "Estados y control", 1, new[] { 1, 2, 3, 4 }, null,
                "del Instinto", "of Instinct", "do Instinto",
                "+{0} a Reflejos contra efectos de área.",
                "+{0} Reflex against area effects.",
                "+{0} de Reflexos contra efeitos de área.",
                PersEf(Ef.InstintoArea), null, false);
        }
        {
            var m = AddAccesorio(124, "Estados y control", 1, new[] { 10, 20, 30, 40 }, null,
                "del Coraje", "of Courage", "da Coragem",
                "{0}% de probabilidad de evitar el miedo.",
                "{0}% chance to avoid fear.",
                "{0}% de chance de evitar o medo.",
                null, null, true);
        }
        {
            var m = AddAccesorio(125, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Última Palabra", "of the Last Word", "da Última Palavra",
                "{0}% de probabilidad de repetir un efecto no dañino de una habilidad.",
                "{0}% chance to repeat a non-damaging ability effect.",
                "{0}% de chance de repetir um efeito não danoso de uma habilidade.",
                null, null, true);
        }
        {
            var m = AddAccesorio(126, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Corazón de Ceniza", "of the Ashen Heart", "do Coração de Cinza",
                "Una vez por combate, si tu Vida baja del 25%, infliges {0} de daño de Fuego a los enemigos adyacentes.",
                "Once per battle, when your HP drops below 25%, deal {0} Fire damage to adjacent enemies.",
                "Uma vez por combate, quando sua Vida cai abaixo de 25%, você causa {0} de dano de Fogo aos inimigos adjacentes.",
                PersEf(Ef.CorazonCenizaDano), null, false);
        }
        {
            var m = AddAccesorio(127, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "de las Espinas", "of Thorns", "dos Espinhos",
                "Devuelve al atacante el {0}% del daño efectivo recibido (sin cadenas).",
                "Returns {0}% of the effective damage taken to the attacker (no chains).",
                "Devolve ao atacante {0}% do dano efetivo recebido (sem cadeias).",
                (fx, a, b, c) => { fx.represaliaPct += a; }, null, false);
        }
        {
            var m = AddAccesorio(128, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Reloj Roto", "of the Broken Clock", "do Relógio Quebrado",
                "{0}% de probabilidad de recuperar 1 PA al quedarte con 0 PA (una vez por turno).",
                "{0}% chance to recover 1 AP when you run out of AP (once per turn).",
                "{0}% de chance de recuperar 1 PA ao ficar com 0 PA (uma vez por turno).",
                PersEf(Ef.RelojRotoPct), null, false);
        }
        {
            var m = AddAccesorio(129, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Caído", "of the Fallen", "do Caído",
                "+{0}% de daño mientras haya un aliado caído.",
                "+{0}% damage while an ally is down.",
                "+{0}% de dano enquanto houver um aliado caído.",
                PersEf(Ef.JuramentoCaidoPct), null, false);
        }
        {
            var m = AddAccesorio(130, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Verdugo", "of the Executioner", "do Carrasco",
                "Al derrotar a un enemigo, recupera {0} de Vida.",
                "On defeating an enemy, restores {0} HP.",
                "Ao derrotar um inimigo, recupera {0} de Vida.",
                PersEf(Ef.EcoVerdugoCura), null, false);
        }
        {
            var m = AddAccesorio(131, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "de los Condenados", "of the Condemned", "dos Condenados",
                "Al derrotar a un enemigo, tienes un {0}% de probabilidad de obtener un beneficio aleatorio (curación, PA, Valentía, Evasión o Barrera).",
                "Defeating an enemy gives you a {0}% chance to gain a random benefit (healing, AP, Valour, Evasion or Barrier).",
                "Ao derrotar um inimigo, você tem {0}% de chance de ganhar um benefício aleatório (cura, PA, Valentia, Evasão ou Barreira).",
                PersEf(Ef.MonedaCondenadosPct), null, false);
        }
        {
            var m = AddAccesorio(132, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Vacío", "of the Void", "do Vazio",
                "Roba {0} de Vida al infligir daño Necrótico.",
                "Steals {0} HP when dealing Necrotic damage.",
                "Rouba {0} de Vida ao causar dano Necrótico.",
                PersEf(Ef.HambreVacio), null, false);
        }
        {
            var m = AddAccesorio(133, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Aliento Prestado", "of Borrowed Breath", "do Fôlego Emprestado",
                "Al usar Esfuerzo, +{0} de Defensa hasta tu siguiente turno.",
                "When using Effort, +{0} Defense until your next turn.",
                "Ao usar Esforço, +{0} de Defesa até o seu próximo turno.",
                PersEf(Ef.AlientoPrestado), null, false);
        }
        {
            var m = AddAccesorio(134, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Cobarde", "of the Coward", "do Covarde",
                "+{0} de Defensa si no tienes aliados adyacentes.",
                "+{0} Defense if you have no adjacent allies.",
                "+{0} de Defesa se não tiver aliados adjacentes.",
                PersEf(Ef.EscudoCobarde), null, false);
        }
        {
            var m = AddAccesorio(135, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Última Chispa", "of the Last Spark", "da Última Centelha",
                "Al recibir un golpe letal, tienes un {0}% de probabilidad de infligir 2d6 de daño Arcano al atacante antes de caer.",
                "A lethal hit gives you a {0}% chance to deal 2d6 Arcane damage to the attacker before you fall.",
                "Ao receber um golpe fatal, você tem {0}% de chance de causar 2d6 de dano Arcano ao atacante antes de cair.",
                PersEf(Ef.UltimaChispaPct), null, false);
        }
        {
            var m = AddAccesorio(136, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Memoria del Acero", "of Steel Memory", "da Memória do Aço",
                "Tras recibir 3 golpes, tu siguiente ataque ignora {0} de Armadura adicional.",
                "After taking 3 hits, your next attack ignores {0} extra Armor.",
                "Após receber 3 golpes, seu próximo ataque ignora {0} de Armadura adicional.",
                PersEf(Ef.MemoriaAcero), null, false);
        }
        {
            var m = AddAccesorio(137, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Círculo de Sal", "of the Salt Circle", "do Círculo de Sal",
                "+{0}% de Resistencia Mágica solo contra habilidades mágicas de área.",
                "+{0}% Magic Resistance only against magical area abilities.",
                "+{0}% de Resistência Mágica apenas contra habilidades mágicas de área.",
                PersEf(Ef.CirculoSalPct), null, false);
        }
        {
            var m = AddAccesorio(138, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Séptima Herida", "of the Seventh Wound", "da Sétima Ferida",
                "Cada séptimo impacto que infliges causa {0} de daño verdadero adicional.",
                "Every seventh hit you land deals {0} extra true damage.",
                "Cada sétimo impacto que você causa dá {0} de dano verdadeiro adicional.",
                PersEf(Ef.SeptimaHerida), null, false);
        }
        {
            var m = AddAccesorio(139, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Sangre de Hierro", "of Iron Blood", "do Sangue de Ferro",
                "Al recibir Sangrado, ganas +{0} de Armadura durante 2 turnos.",
                "When afflicted with Bleeding, gain +{0} Armor for 2 turns.",
                "Ao receber Sangramento, ganha +{0} de Armadura por 2 turnos.",
                PersEf(Ef.SangreHierro), null, false);
        }
        {
            var m = AddAccesorio(140, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Espejo", "of the Mirror", "do Espelho",
                "Al resistir una habilidad mágica, refleja {0}% de su daño potencial.",
                "On resisting a magic ability, reflects {0}% of its potential damage.",
                "Ao resistir uma habilidade mágica, reflete {0}% de seu dano potencial.",
                null, null, true);
        }
        {
            var m = AddAccesorio(141, "Raros y extraños", 1, new[] { 10, 15, 20, 25 }, null,
                "del Precio del Poder", "of the Price of Power", "do Preço do Poder",
                "+{0}% de daño infligido, pero pierdes 2 de Vida al atacar (nunca baja de 1).",
                "+{0}% damage dealt, but you lose 2 HP when attacking (never below 1).",
                "+{0}% de dano causado, mas perde 2 de Vida ao atacar (nunca abaixo de 1).",
                PersEf(Ef.PrecioPoderPct), null, false);
        }
        {
            var m = AddAccesorio(142, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Bendición Agrietada", "of the Cracked Blessing", "da Bênção Rachada",
                "+{0} a todas las salvaciones con menos del 25% de Vida.",
                "+{0} to all saves while below 25% HP.",
                "+{0} em todas as salvaguardas com menos de 25% de Vida.",
                PersEf(Ef.BendicionAgrietada), null, false);
        }
        {
            var m = AddAccesorio(143, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Voto de Silencio", "of the Vow of Silence", "do Voto de Silêncio",
                "+{0}% de Resistencia Mágica mientras no hayas usado una habilidad este turno.",
                "+{0}% Magic Resistance while you have not used an ability this turn.",
                "+{0}% de Resistência Mágica enquanto não usou uma habilidade neste turno.",
                PersEf(Ef.VotoSilencio), null, false);
        }
        {
            var m = AddAccesorio(144, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "de la Sombra que Sigue", "of the Following Shadow", "da Sombra que Segue",
                "Al esquivar un ataque, tienes un {0}% de probabilidad de ganar +1 de Ataque hasta tu próximo turno.",
                "Dodging an attack gives you a {0}% chance to gain +1 Attack until your next turn.",
                "Ao esquivar de um ataque, você tem {0}% de chance de ganhar +1 de Ataque até seu próximo turno.",
                PersEf(Ef.SombraSigueePct), null, false);
        }
        {
            var m = AddAccesorio(145, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Rezo sin Dioses", "of the Godless Prayer", "da Prece sem Deuses",
                "Al fallar una salvación Mental, +{0} de Fortaleza durante 1 turno.",
                "On failing a Mental save, +{0} Fortitude for 1 turn.",
                "Ao falhar em uma salvaguarda Mental, +{0} de Fortitude por 1 turno.",
                PersEf(Ef.RezoSinDioses), null, false);
        }
        {
            var m = AddAccesorio(146, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Peregrino", "of the Pilgrim", "do Peregrino",
                "−{0}% de daño recibido mientras estás en la primera fila.",
                "−{0}% damage taken while in the front row.",
                "−{0}% de dano recebido enquanto está na primeira fila.",
                PersEf(Ef.HuesoPeregrinoPct), null, false);
        }
        {
            var m = AddAccesorio(147, "Raros y extraños", 1, new[] { 2, 4, 6, 8 }, null,
                "de la Campana", "of the Bell", "do Sino",
                "Si inicias tu turno con 1 de Vida, recuperas {0} de Vida (una vez por combate).",
                "If you start your turn with 1 HP, you recover {0} HP (once per combat).",
                "Se iniciar seu turno com 1 de Vida, recupera {0} de Vida (uma vez por combate).",
                PersEf(Ef.CampanaUltimoTurno), null, false);
        }
        {
            var m = AddAccesorio(148, "Raros y extraños", 1, new[] { 5, 10, 15, 20 }, null,
                "del Corazón Compartido", "of the Shared Heart", "do Coração Compartilhado",
                "Si un aliado adyacente sobrevive a un golpe, recupera Vida equivalente al {0}% del daño recibido.",
                "An adjacent ally who survives a hit heals for {0}% of the damage taken.",
                "Se um aliado adjacente sobreviver a um golpe, ele recupera Vida equivalente a {0}% do dano recebido.",
                PersEf(Ef.CorazonCompartidoPct), null, false);
        }
        {
            var m = AddAccesorio(149, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "de la Ceniza que Recuerda", "of Remembering Ash", "da Cinza que Lembra",
                "Tras recibir daño de Fuego, +{5}% de resistencia a Fuego durante 2 turnos.",
                "After taking Fire damage, +{5}% Fire resistance for 2 turns.",
                "Após receber dano de Fogo, +{5}% de resistência a Fogo por 2 turnos.",
                PersEf(Ef.CenizaRecuerdaPct), null, false);
        }
        {
            var m = AddAccesorio(150, "Raros y extraños", 1, new[] { 1, 2, 3, 4 }, null,
                "del Peso de los Nombres", "of the Weight of Names", "do Peso dos Nomes",
                "+{0} de Ataque por cada aliado caído (máx. 4 aliados).",
                "+{0} Attack per fallen ally (max 4 allies).",
                "+{0} de Ataque por cada aliado caído (máx. 4 aliados).",
                PersEf(Ef.PesoNombres), null, false);
        }
        {
            var m = AddAccesorio(151, "Utilidad", 1, new[] { 1, 1, 2, 2 }, null,
                "del Primer Aliento", "of the First Breath", "do Primeiro Fôlego",
                "Comienzas el combate con +{0} de Valentía.",
                "You start combat with +{0} Valour.",
                "Você começa o combate com +{0} de Valentia.",
                PersEf(Ef.ValentiaInicial), null, false);
        }
        {
            var m = AddAccesorio(152, "Utilidad", 1, new[] { 1, 1, 2, 2 }, null,
                "de la Gloria", "of Glory", "da Glória",
                "Al derrotar a un enemigo, ganas +{0} de Valentía adicional.",
                "On defeating an enemy, gain +{0} extra Valour.",
                "Ao derrotar um inimigo, ganha +{0} de Valentia adicional.",
                PersEf(Ef.ValentiaGloria), null, false);
        }
        {
            var m = AddAccesorio(153, "Utilidad", 1, new[] { 10, 15, 20, 25 }, null,
                "del Temple", "of Mettle", "do Brio",
                "{0}% de probabilidad de ignorar una pérdida de Valentía.",
                "{0}% chance to ignore a loss of Valour.",
                "{0}% de chance de ignorar uma perda de Valentia.",
                PersEf(Ef.ValentiaTemplePct), null, false);
        }
        {
            var m = AddAccesorio(154, "Utilidad", 1, new[] { 1, 1, 2, 2 }, null,
                "del Coraje Duradero", "of Lasting Courage", "da Coragem Duradoura",
                "+{0} de Valentía máxima.",
                "+{0} max Valour.",
                "+{0} de Valentia máxima.",
                (fx, a, b, c) => { fx.valentiaMaxPlana += a; }, null, false);
        }
        {
            var m = AddAccesorio(155, "Utilidad", 1, new[] { 1, 1, 2, 2 }, null,
                "de los Pies Ligeros", "of Light Feet", "dos Pés Leves",
                "Comienzas el combate con {0} de Impulso (el próximo movimiento cuesta 1 PA menos).",
                "You start combat with {0} Impulse (the next move costs 1 less AP).",
                "Você começa o combate com {0} de Impulso (o próximo movimento custa 1 PA a menos).",
                PersEf(Ef.PiesLigeros), null, false);
        }
        {
            var m = AddAccesorio(156, "Utilidad", 1, new[] { 1, 1, 2, 2 }, null,
                "del Paso Evasivo", "of the Evasive Step", "do Passo Evasivo",
                "Comienzas el combate con {0} de Evasión (+1 Defensa por acumulación hasta recibir daño).",
                "You start combat with {0} Evasion (+1 Defense per stack until you take damage).",
                "Você começa o combate com {0} de Evasão (+1 de Defesa por acúmulo até receber dano).",
                (fx, a, b, c) => { fx.evasionInicial += a; }, null, false);
        }
    }
}
