using UnityEngine;

// Textos propios de la Bitacora integrada (pestanas, Bestiario, Obituario) en los 4 idiomas del juego.
// Viven aca y no en TRADU para no tocar el sistema de traduccion global.
public static class BitacoraTextos
{
    public static int Idioma
    {
        get { return TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol; }
    }

    public static string T(string es, string en, string pt, string zh)
    {
        switch (Idioma)
        {
            case TRADU.IdiomaIngles: return en;
            case TRADU.IdiomaPortugues: return pt;
            case TRADU.IdiomaChinoSimplificado: return zh;
            default: return es;
        }
    }

    // Nombres de enemigos/clases que ya existen en el sistema de traduccion del juego.
    public static string Existente(string textoEspanol)
    {
        if (string.IsNullOrEmpty(textoEspanol) || TRADU.i == null)
        {
            return textoEspanol;
        }

        return TRADU.i.Traducir(textoEspanol);
    }

    public static string NombreClase(int idClase)
    {
        switch (idClase)
        {
            case 1: return T("Caballero", "Knight", "Cavaleiro", "骑士");
            case 2: return T("Explorador", "Ranger", "Explorador", "游侠");
            case 3: return T("Purificadora", "Purifier", "Purificadora", "净化者");
            case 4: return T("Acechador", "Stalker", "Espreitador", "潜行者");
            case 5: return T("Canalizador", "Channeler", "Canalizador", "引导者");
            case 6: return T("Duelista", "Duelist", "Duelista", "决斗者");
            case 7: return T("Alabardero", "Halberdier", "Alabardeiro", "长戟兵");
            default: return T("Aventurero", "Adventurer", "Aventureiro", "冒险者");
        }
    }

    // Pestanas
    public static string PestanaViaje => T("Viaje", "Journey", "Viagem", "旅程");
    public static string PestanaHandbook => T("Manual", "Handbook", "Manual", "手册");
    public static string PestanaBatalla => T("Batalla", "Battle", "Batalha", "战斗");
    public static string Ronda => T("Ronda", "Round", "Rodada", "轮次");
    public static string RegistroBatallaVacio => T("Aún no hay registros de esta batalla.", "No entries for this battle yet.",
        "Ainda não há registros desta batalha.", "本场战斗暂无记录。");
    public static string ManualSeccionCampania => T("Campaña", "Campaign", "Campanha", "战役");
    public static string ManualSeccionCombate => T("Combate", "Combat", "Combate", "战斗");
    public static string PestanaBestiario => T("Bestiario", "Bestiary", "Bestiário", "怪物图鉴");
    public static string PestanaObituario => T("Obituario", "Obituary", "Obituário", "悼词");

    // Filtros de viaje
    public static string FiltroTodo => T("Todo", "All", "Tudo", "全部");
    public static string FiltroCamino => T("Camino", "Road", "Estrada", "旅途");
    public static string FiltroBatallas => T("Batallas", "Battles", "Batalhas", "战斗");
    public static string FiltroEventos => T("Eventos", "Events", "Eventos", "事件");

    // Bestiario
    public static string BestiarioVacio => T("Aún no has registrado enemigos.", "You have not recorded any enemies yet.", "Você ainda não registrou inimigos.", "尚未记录任何敌人。");
    public static string Descubiertos => T("Descubiertos", "Discovered", "Descobertos", "已发现");
    public static string Derrotados => T("Derrotados", "Defeated", "Derrotados", "已击败");
    public static string Encuentros => T("Encuentros", "Encounters", "Encontros", "遭遇次数");
    public static string PrimerEncuentro => T("Primer encuentro", "First encounter", "Primeiro encontro", "初次遭遇");
    public static string Dia => T("Día", "Day", "Dia", "天");
    public static string Vida => T("Vida", "Health", "Vida", "生命");
    public static string Etiquetas => T("Etiquetas", "Tags", "Etiquetas", "标签");
    public static string Conocimiento => T("Conocimiento", "Knowledge", "Conhecimento", "认知");
    public static string Completo => T("Estudio completo", "Fully studied", "Estudo completo", "研究完成");
    public static string Bonificacion => T("Bonificación de estudio", "Study bonus", "Bônus de estudo", "研究加成");
    public static string Desconocido => "???";
    public static string SinSeleccion => T("Selecciona una entrada.", "Select an entry.", "Selecione uma entrada.", "请选择一个条目。");

    public static string RequiereMuertes(int muertes)
    {
        return T("Requiere derrotar a " + muertes + " de ellos",
                 "Defeat " + muertes + " of them to reveal",
                 "Derrote " + muertes + " deles para revelar",
                 "击败 " + muertes + " 个以揭示");
    }

    // Ficha progresiva del bestiario
    public static string Iniciativa => T("Iniciativa", "Initiative", "Iniciativa", "先攻");
    public static string PuntosAccion => T("Puntos de acción", "Action points", "Pontos de ação", "行动点");
    public static string Defensa => T("Defensa", "Defense", "Defesa", "防御");
    public static string Fortaleza => T("Fortaleza", "Fortitude", "Fortitude", "坚韧");
    public static string Reflejos => T("Reflejos", "Reflexes", "Reflexos", "反射");
    public static string Mental => T("Mental", "Mental", "Mental", "心智");
    public static string Armadura => T("Armadura", "Armor", "Armadura", "护甲");
    public static string ResMagica => T("Resistencia mágica", "Magic resistance", "Resistência mágica", "魔法抗性");
    public static string ResEstados => T("Resistencia a estados", "Status resistance", "Resistência a estados", "状态抗性");
    public static string Rasgos => T("Rasgos", "Traits", "Traços", "特性");
    public static string SeccionDefensas => T("Defensas", "Defenses", "Defesas", "防御");
    public static string SeccionResistencias => T("Resistencias", "Resistances", "Resistências", "抗性");
    public static string SeccionHabilidades => T("Habilidades", "Abilities", "Habilidades", "技能");
    public static string RasgoVolador => T("Volador", "Flying", "Voador", "飞行");
    public static string RasgoEtereo => T("Etéreo", "Ethereal", "Etéreo", "虚体");
    public static string RasgoInmuneCeguera => T("Inmune a la ceguera", "Immune to blindness", "Imune à cegueira", "免疫致盲");
    public static string RasgoInmuneOscuridad => T("Inmune a la oscuridad", "Immune to darkness", "Imune à escuridão", "免疫黑暗");
    public static string RasgoInmuneTrampas => T("Inmune a las trampas", "Immune to traps", "Imune a armadilhas", "免疫陷阱");
    public static string Ninguno => T("Ninguno", "None", "Nenhum", "无");
    public static string HabilidadesSinCatalogar => T("Aún no hay habilidades registradas.", "No abilities recorded yet.", "Ainda não há habilidades registradas.", "暂未收录技能。");

    public static string ResElemental(int indice)
    {
        switch (indice)
        {
            case 0: return T("Fuego", "Fire", "Fogo", "火焰");
            case 1: return T("Hielo", "Cold", "Frio", "冰霜");
            case 2: return T("Rayo", "Lightning", "Raio", "闪电");
            case 3: return T("Ácido", "Acid", "Ácido", "酸性");
            case 4: return T("Arcano", "Arcane", "Arcano", "奥术");
            case 5: return T("Necro", "Necrotic", "Necrótico", "死灵");
            default: return T("Divino", "Divine", "Divino", "神圣");
        }
    }

    public static string TipoDanio(int tipo)
    {
        switch (tipo)
        {
            case 1: return T("Cortante", "Slashing", "Cortante", "斩击");
            case 2: return T("Perforante", "Piercing", "Perfurante", "穿刺");
            case 3: return T("Contundente", "Bludgeoning", "Contundente", "钝击");
            case 4: return ResElemental(0);
            case 5: return ResElemental(1);
            case 6: return ResElemental(2);
            case 7: return ResElemental(3);
            case 8: return ResElemental(4);
            case 9: return ResElemental(5);
            case 10: return T("Verdadero", "True", "Verdadeiro", "真实");
            case 11: return ResElemental(6);
            default: return string.Empty;
        }
    }

    public static string BloqueadoHastaNivel(int nivel)
    {
        return T("Se revela al alcanzar el nivel " + nivel,
                 "Revealed at level " + nivel,
                 "Revelado ao atingir o nível " + nivel,
                 "达到等级 " + nivel + " 时揭示");
    }

    public static string ProximoNivel(int faltan, int nivel)
    {
        return T("Derrota a " + faltan + " más para llegar al nivel " + nivel,
                 "Defeat " + faltan + " more to reach level " + nivel,
                 "Derrote mais " + faltan + " para chegar ao nível " + nivel,
                 "再击败 " + faltan + " 个以达到等级 " + nivel);
    }

    public static string BonusEstudioCompleto(int porcentaje)
    {
        return T("Estudio completo: tus personajes hacen +" + porcentaje + "% de daño a esta criatura.",
                 "Fully studied: your characters deal +" + porcentaje + "% damage to this creature.",
                 "Estudo completo: seus personagens causam +" + porcentaje + "% de dano a esta criatura.",
                 "研究完成：你的角色对该生物造成的伤害 +" + porcentaje + "%。");
    }

    // Panel de habilidad
    public static string Ataque => T("Ataque", "Attack", "Ataque", "攻击");
    public static string Danio => T("Daño", "Damage", "Dano", "伤害");
    public static string CuerpoACuerpo => T("Cuerpo a cuerpo", "Melee", "Corpo a corpo", "近战");
    public static string Pasiva => T("Pasiva", "Passive", "Passiva", "被动");
    public static string Reaccion => T("Reacción", "Reaction", "Reação", "反应");
    public static string CostoPA(int pa) { return pa + " " + T("PA", "AP", "PA", "行动点"); }
    public static string Alcance(int casillas) { return T("Alcance ", "Range ", "Alcance ", "射程 ") + casillas; }
    public static string Enfriamiento(int turnos) { return T("Enfriamiento ", "Cooldown ", "Recarga ", "冷却 ") + turnos; }

    public static string NivelConocimiento(int nivel, int maximo)
    {
        return T("Nivel ", "Level ", "Nível ", "等级 ") + nivel + " / " + maximo;
    }

    // Obituario
    public static string ObituarioVacio => T("Nadie ha caído todavía.", "No one has fallen yet.", "Ninguém caiu ainda.", "目前无人倒下。");
    public static string CaidoEnDia(int dia) { return T("Caído el día ", "Fell on day ", "Caiu no dia ", "倒下于第") + dia + (Idioma == TRADU.IdiomaChinoSimplificado ? "天" : string.Empty); }
    public static string CaidoFrente(string causa)
    {
        if (string.IsNullOrWhiteSpace(causa))
        {
            return string.Empty;
        }

        return T("Cayó frente a ", "Fell against ", "Caiu diante de ", "倒在") + causa;
    }

    public static string EnemigosEliminados => T("Enemigos eliminados", "Enemies slain", "Inimigos eliminados", "击杀敌人");
    public static string DanioHecho => T("Daño infligido", "Damage dealt", "Dano causado", "造成伤害");
    public static string DanioRecibido => T("Daño recibido", "Damage taken", "Dano recebido", "承受伤害");
    public static string DiasViajados => T("Días de viaje", "Days travelled", "Dias de viagem", "旅行天数");
    public static string VecesDerribado => T("Veces derribado", "Times downed", "Vezes derrubado", "倒地次数");
    public static string Nivel => T("Nivel", "Level", "Nível", "等级");
    public static string Cerrar => T("Cerrar", "Close", "Fechar", "关闭");
}
