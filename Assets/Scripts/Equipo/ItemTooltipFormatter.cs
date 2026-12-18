using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ItemTooltipFormatter
{
    // ====================================================================== Tooltip de items (esquema grilla)
    // Mismo lenguaje visual que las habilidades: titulo grande, separador, filas "etiqueta | valor" y requisitos al pie.
    // Orden: cabecera (nombre, epiteto, rareza / tipo / clase) -> Estadisticas -> Mejora -> Modificadores
    //        -> al impactar / efecto / habilidades -> requisitos.

    private const string ColorEtiquetaGrilla = "#c2b08f";
    private const string ColorValorGrilla = "#ffffff";
    private const string ColorSeccion = "#8d9aa5";
    private const string ColorMetaTexto = "#8c98a3";
    private const string ColorMetaValor = "#c9d2da";
    private const string ColorPositivo = "#7fd6a8";
    private const string ColorNegativo = "#f07a7a";
    private const string ColorAura = "#6fd6e8";
    private const string ColorMejoraAcento = "#e89a3c";
    private const string ColorMejoraTexto = "#f1d3a2";
    private const string ColorDebuffGrilla = "#d28e6a";
    private const string ColorConsumibleGrilla = "#9bc88a";
    private const string ColorHabilidadGrilla = "#c7b27a";
    private const string SeparadorGrilla = "<color=#5a6661><size=85%>----------------------------------------------</size></color>\n";
    private const string HuecoGrilla = "<size=40%>\n</size>";
    private const string ColumnaGrilla = "56%";
    private const string SangriaChipTier = "1.1em";

    // Colores de texto por rareza sobre el fondo oscuro del tooltip (mas claros que los de la UI para que se lean).
    private static readonly string[] ColoresRarezaTexto = { "#A9B2BA", "#DDE3E8", "#E0B650", "#CF62B3", "#EBC13D", "#2FDCEB" };

    public static string ColorRarezaHex(int iRareza)
    {
        return ColoresRarezaTexto[iRareza < 0 ? 0 : (iRareza >= ColoresRarezaTexto.Length ? ColoresRarezaTexto.Length - 1 : iRareza)];
    }

    // Color de la barra de rareza (se dibuja en TooltipItems).
    public static Color ObtenerColorBarraRareza(int iRareza)
    {
        Color color;
        return ColorUtility.TryParseHtmlString(ColorRarezaHex(iRareza), out color) ? color : Color.white;
    }

    private static string ColorTier(int tier)
    {
        switch (tier)
        {
            case 1: return "#B9C4D2";
            case 2: return "#8FD3FF";
            case 3: return "#D7A6FF";
            default: return "#FFD37A";
        }
    }

    private static int IdiomaTooltip()
    {
        return CatalogoModificadoresArma.IdiomaActual();
    }

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int idioma = IdiomaTooltip();
        return idioma == 1 ? TextosEquipoZh.Z(en, zh) : idioma == 2 ? pt : es;
    }

    // ------------------------------------------------------------------ Datos estructurados

    private sealed class LineaStat
    {
        public string clave;
        public int valor;
        public int aporte;      // parte del valor que viene de modificadores procedurales (0 = ninguna)
        public int tierAporte;  // mayor tier entre esos modificadores
    }

    private sealed class LineaMod
    {
        public int tier;
        public string texto;
        public bool aura;
        public bool negativo;
    }

    private sealed class DatosTooltip
    {
        public readonly List<LineaStat> stats = new List<LineaStat>();
        public readonly List<LineaMod> mods = new List<LineaMod>();
        public int mejoraNivel;
        public bool esArmadura;
        public readonly List<string> lineasDebuffImpacto = new List<string>();
        public readonly List<string> lineasConsumible = new List<string>();
        public readonly List<string> lineasHabilidades = new List<string>();
    }

    private struct InfoStat
    {
        public string clave, es, en, pt, icono, sufijo;
        public bool dado;
        public int factor; // multiplicador al mostrar (0 = 1). Resistencias elementales: 1 punto = 5%.
    }

    private static InfoStat S(string clave, string es, string en, string pt, string icono = null, string sufijo = "", bool dado = false, int factor = 1)
    {
        return new InfoStat { clave = clave, es = es, en = en, pt = pt, icono = icono, sufijo = sufijo, dado = dado, factor = factor };
    }

    private static int Factor(InfoStat info)
    {
        return info.factor == 0 ? 1 : info.factor;
    }

    // Orden de aparicion de las estadisticas.
    private static readonly InfoStat[] TablaStats =
    {
        S("buffArmadura", "Armadura", "Armor", "Armadura", "IconoArmadura"),
        S("buffDefensa", "Defensa", "Defense", "Defesa", "IconoDefensa"),
        S("buffFuerza", "Fuerza", "Strength", "Força"),
        S("buffAgi", "Agilidad", "Agility", "Agilidade"),
        S("buffPoder", "Poder", "Power", "Poder"),
        S("buffIniciativa", "Iniciativa", "Initiative", "Iniciativa"),
        S("buffApMax", "PA máx.", "Max AP", "PA máx.", "ap"),
        S("buffValMax", "Valentía máx.", "Max Valour", "Valentia máx.", "Valentía"),
        S("buffhpMax", "Vida máx.", "Max HP", "Vida máx."),
        S("buffTSFortaleza", "TS Fortaleza", "Fortitude save", "TS Fortitude", "ic_fortaleza"),
        S("buffTSReflejo", "TS Reflejos", "Reflex save", "TS Reflexos", "ic_Reflejos"),
        S("buffTSMental", "TS Mental", "Mental save", "TS Mental", "ic_mental"),
        S("buffResFuego", "Res. Fuego", "Fire res.", "Res. Fogo", "dano_fuego", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResHielo", "Res. Hielo", "Ice res.", "Res. Gelo", "dano_hielo", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResRayo", "Res. Rayo", "Lightning res.", "Res. Raio", "dano_rayo", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResAcido", "Res. Ácido", "Acid res.", "Res. Ácido", "dano_acido", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResArcano", "Res. Arcano", "Arcane res.", "Res. Arcano", "dano_arcano", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResNecro", "Res. Necro", "Necrotic res.", "Res. Necro", "dano_necro", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("buffResDivino", "Res. Divino", "Divine res.", "Res. Divino", "dano_divino", "%", false, Unidad.PorcentajePorPuntoResistenciaElementalInt),
        S("bonusDanioFuegoInicioCombate", "Daño de Fuego", "Fire damage", "Dano de Fogo", "dano_fuego", "", true),
        S("bonusDanioHieloInicioCombate", "Daño de Hielo", "Ice damage", "Dano de Gelo", "dano_hielo", "", true),
        S("bonusDanioRayoInicioCombate", "Daño de Rayo", "Lightning damage", "Dano de Raio", "dano_rayo", "", true),
        S("bonusDanioAcidoInicioCombate", "Daño de Ácido", "Acid damage", "Dano de Ácido", "dano_acido", "", true),
        S("bonusDanioArcanoInicioCombate", "Daño Arcano", "Arcane damage", "Dano Arcano", "dano_arcano", "", true),
        S("bonusDanioNecroInicioCombate", "Daño Necro", "Necrotic damage", "Dano Necro", "dano_necro", "", true),
        S("bonusDanioDivinoInicioCombate", "Daño Divino", "Divine damage", "Dano Divino", "dano_divino", "", true),
        S("regeneracionVidaInicioCombate", "Regen. de Vida", "Life regen.", "Regen. de Vida", "Estado_regeneravida"),
        S("regeneracionArmaduraInicioCombate", "Regen. de Armadura", "Armor regen.", "Regen. de Armadura", "Estado_regeneraAramdura"),
        S("barreraInicioCombate", "Barrera inicial", "Starting barrier", "Barreira inicial", "Estado_barrera"),
        S("evasionInicioCombate", "Evasión inicial", "Starting evasion", "Evasão inicial", "Estado_evasion"),
        S("reduccionDanioRecibidoPorcentaje", "Reducción de daño", "Damage reduction", "Redução de dano", null, "%"),
        S("reduccionDanioCriticoRecibidoPorcentaje", "Red. de crítico", "Crit reduction", "Red. de crítico", "critico", "%"),
        S("resistenciaEstadosPorcentaje", "Resist. a estados", "Status resist.", "Resist. a estados", null, "%"),
        S("resistenciaMagicaPorcentaje", "Resist. mágica", "Magic resist.", "Resist. mágica", null, "%"),
        S("espinasDanioPlano", "Espinas", "Thorns", "Espinhos"),
        S("espinasDanioPorcentaje", "Espinas", "Thorns", "Espinhos", null, "%")
    };

    // Modificadores que SOLO suman una estadistica del item: no se listan aparte, se anotan en su estadistica.
    private static readonly Dictionary<int, string> ClaveStatPorModificador = new Dictionary<int, string>
    {
        { 5, "bonusDanioFuegoInicioCombate" }, { 6, "bonusDanioHieloInicioCombate" }, { 7, "bonusDanioRayoInicioCombate" },
        { 8, "bonusDanioAcidoInicioCombate" }, { 9, "bonusDanioArcanoInicioCombate" }, { 10, "bonusDanioNecroInicioCombate" }, { 11, "bonusDanioDivinoInicioCombate" },
        { 2001, "resistenciaMagicaPorcentaje" }, { 2003, "buffArmadura" }, { 2004, "buffDefensa" },
        { 2008, "buffResFuego" }, { 2009, "buffResHielo" }, { 2010, "buffResRayo" }, { 2011, "buffResAcido" }, { 2012, "buffResArcano" }, { 2013, "buffResNecro" }, { 2014, "buffResDivino" },
        { 2016, "buffTSFortaleza" }, { 2017, "buffTSReflejo" }, { 2018, "buffTSMental" }, { 2020, "regeneracionVidaInicioCombate" }, { 2022, "resistenciaEstadosPorcentaje" },
        { 3050, "buffFuerza" }, { 3051, "buffAgi" }, { 3052, "buffPoder" }, { 3053, "buffIniciativa" }, { 3055, "buffDefensa" }, { 3056, "buffArmadura" },
        { 3059, "buffTSFortaleza" }, { 3060, "buffTSReflejo" }, { 3061, "buffTSMental" }, { 3062, "resistenciaMagicaPorcentaje" },
        { 3082, "bonusDanioFuegoInicioCombate" }, { 3083, "bonusDanioHieloInicioCombate" }, { 3084, "bonusDanioRayoInicioCombate" }, { 3085, "bonusDanioAcidoInicioCombate" },
        { 3086, "bonusDanioArcanoInicioCombate" }, { 3087, "bonusDanioNecroInicioCombate" }, { 3088, "bonusDanioDivinoInicioCombate" },
        { 3098, "resistenciaEstadosPorcentaje" }, { 3101, "regeneracionVidaInicioCombate" }, { 3107, "resistenciaMagicaPorcentaje" },
        { 3108, "buffResFuego" }, { 3109, "buffResHielo" }, { 3110, "buffResRayo" }, { 3111, "buffResAcido" }, { 3112, "buffResArcano" }, { 3113, "buffResNecro" }, { 3114, "buffResDivino" },
        { 3154, "buffValMax" }, { 3156, "evasionInicioCombate" }
    };

    private static ArmaProceduralData ObtenerProcedural(Item item)
    {
        if (item is Arma arma) { return arma.procedural; }
        if (item is Armadura armadura) { return armadura.procedural; }
        if (item is Accesorio accesorio) { return accesorio.procedural; }
        return null;
    }

    private static Personaje ObtenerPersonajeSeleccionado()
    {
        CampaignManager camp = CampaignManager.Instance;
        return camp != null && camp.scMenuPersonajes != null ? camp.scMenuPersonajes.pSel : null;
    }

    private static void LlenarBuffs(
        Dictionary<string, int> d,
        int fuerza, int agi, int poder, int iniciativa, int apMax, int valMax, int hpMax, int armadura, int defensa,
        int tsReflejo, int tsFortaleza, int tsMental, int resFuego, int resRayo, int resHielo, int resArcano, int resAcido, int resNecro, int resDivino)
    {
        d["buffFuerza"] = Mathf.Min(fuerza, Item.MaxBonoAtributo); d["buffAgi"] = Mathf.Min(agi, Item.MaxBonoAtributo); d["buffPoder"] = Mathf.Min(poder, Item.MaxBonoAtributo); d["buffIniciativa"] = iniciativa;
        d["buffApMax"] = apMax; d["buffValMax"] = valMax; d["buffhpMax"] = hpMax; d["buffArmadura"] = armadura; d["buffDefensa"] = defensa;
        d["buffTSReflejo"] = tsReflejo; d["buffTSFortaleza"] = tsFortaleza; d["buffTSMental"] = tsMental;
        d["buffResFuego"] = resFuego; d["buffResRayo"] = resRayo; d["buffResHielo"] = resHielo; d["buffResArcano"] = resArcano;
        d["buffResAcido"] = resAcido; d["buffResNecro"] = resNecro; d["buffResDivino"] = resDivino;
    }

    private static Dictionary<string, int> LeerValores(Item item)
    {
        Dictionary<string, int> d = new Dictionary<string, int>();
        if (item is Arma a)
        {
            LlenarBuffs(d, a.buffFuerza, a.buffAgi, a.buffPoder, a.buffIniciativa, a.buffApMax, a.buffValMax, a.buffhpMax, a.buffArmadura, a.buffDefensa,
                a.buffTSReflejo, a.buffTSFortaleza, a.buffTSMental, a.buffResFuego, a.buffResRayo, a.buffResHielo, a.buffResArcano, a.buffResAcido, a.buffResNecro, a.buffResDivino);
        }
        else if (item is Armadura r)
        {
            LlenarBuffs(d, r.buffFuerza, r.buffAgi, r.buffPoder, r.buffIniciativa, r.buffApMax, r.buffValMax, r.buffhpMax, r.buffArmadura, r.buffDefensa,
                r.buffTSReflejo, r.buffTSFortaleza, r.buffTSMental, r.buffResFuego, r.buffResRayo, r.buffResHielo, r.buffResArcano, r.buffResAcido, r.buffResNecro, r.buffResDivino);
        }
        else if (item is Accesorio c)
        {
            LlenarBuffs(d, c.buffFuerza, c.buffAgi, c.buffPoder, c.buffIniciativa, c.buffApMax, c.buffValMax, c.buffhpMax, c.buffArmadura, c.buffDefensa,
                c.buffTSReflejo, c.buffTSFortaleza, c.buffTSMental, c.buffResFuego, c.buffResRayo, c.buffResHielo, c.buffResArcano, c.buffResAcido, c.buffResNecro, c.buffResDivino);
        }

        d["barreraInicioCombate"] = item.barreraInicioCombate;
        d["evasionInicioCombate"] = item.evasionInicioCombate;
        d["bonusDanioFuegoInicioCombate"] = item.bonusDanioFuegoInicioCombate;
        d["bonusDanioHieloInicioCombate"] = item.bonusDanioHieloInicioCombate;
        d["bonusDanioRayoInicioCombate"] = item.bonusDanioRayoInicioCombate;
        d["bonusDanioAcidoInicioCombate"] = item.bonusDanioAcidoInicioCombate;
        d["bonusDanioArcanoInicioCombate"] = item.bonusDanioArcanoInicioCombate;
        d["bonusDanioNecroInicioCombate"] = item.bonusDanioNecroInicioCombate;
        d["bonusDanioDivinoInicioCombate"] = item.bonusDanioDivinoInicioCombate;
        d["regeneracionVidaInicioCombate"] = item.regeneracionVidaInicioCombate;
        d["regeneracionArmaduraInicioCombate"] = item.regeneracionArmaduraInicioCombate;
        d["reduccionDanioRecibidoPorcentaje"] = item.reduccionDanioRecibidoPorcentaje;
        d["reduccionDanioCriticoRecibidoPorcentaje"] = item.reduccionDanioCriticoRecibidoPorcentaje;
        d["resistenciaEstadosPorcentaje"] = item.resistenciaEstadosPorcentaje;
        d["resistenciaMagicaPorcentaje"] = item.resistenciaMagicaPorcentaje;
        d["espinasDanioPlano"] = item.espinasDanioPlano;
        d["espinasDanioPorcentaje"] = item.espinasDanioPorcentaje;
        return d;
    }

    private static string ReemplazarPrefijoAura(string texto, out bool esAura)
    {
        esAura = false;
        string[] prefijos = { "Aura (1 casilla): ", "Aura (1 tile): ", "Aura (1 casa): " };
        for (int i = 0; i < prefijos.Length; i++)
        {
            if (texto.StartsWith(prefijos[i], System.StringComparison.Ordinal))
            {
                esAura = true;
                return texto.Substring(prefijos[i].Length);
            }
        }
        return texto;
    }

    private static LineaMod CrearLineaMod(ModificadorArmaDefinicion def, int tier, string tag, bool negativo, int idioma)
    {
        bool esAura;
        string texto = ReemplazarPrefijoAura(def.Descripcion(tier, idioma, tag), out esAura);
        return new LineaMod { tier = tier, texto = texto, aura = esAura, negativo = negativo };
    }

    private static void ReunirModificadores(ArmaProceduralData data, List<ModArmaInstancia> manuales, DatosTooltip d, int idioma)
    {
        Dictionary<string, int> sumas = new Dictionary<string, int>();
        Dictionary<string, int> tiers = new Dictionary<string, int>();

        if (data != null && data.positivos != null)
        {
            for (int i = 0; i < data.positivos.Count; i++)
            {
                ModArmaInstancia inst = data.positivos[i];
                ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(inst.id);
                if (def == null) { continue; }

                int tier = inst.tier < 1 ? 1 : (inst.tier > 4 ? 4 : inst.tier);
                if (def.esMejora)
                {
                    d.mejoraNivel = System.Math.Max(d.mejoraNivel, tier - 1);
                    continue;
                }

                string clave;
                if (ClaveStatPorModificador.TryGetValue(inst.id, out clave))
                {
                    int suma; sumas.TryGetValue(clave, out suma); sumas[clave] = suma + def.V1(tier);
                    int maxTier; tiers.TryGetValue(clave, out maxTier); tiers[clave] = System.Math.Max(maxTier, tier);
                    continue;
                }

                d.mods.Add(CrearLineaMod(def, tier, inst.tag, false, idioma));
            }
        }

        if (data != null && data.negativos != null)
        {
            for (int i = 0; i < data.negativos.Count; i++)
            {
                ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(data.negativos[i].id);
                if (def != null) { d.mods.Add(CrearLineaMod(def, 1, data.negativos[i].tag, true, idioma)); }
            }
        }

        if (manuales != null)
        {
            for (int i = 0; i < manuales.Count; i++)
            {
                ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(manuales[i].id);
                if (def == null) { continue; }
                int tier = manuales[i].tier < 1 ? 1 : (manuales[i].tier > 4 ? 4 : manuales[i].tier);
                d.mods.Add(CrearLineaMod(def, tier, manuales[i].tag, false, idioma));
            }
        }

        foreach (LineaStat s in d.stats)
        {
            int aporte;
            if (sumas.TryGetValue(s.clave, out aporte)) { s.aporte = aporte; s.tierAporte = tiers[s.clave]; }
        }
    }

    private static DatosTooltip ReunirDatos(Item item)
    {
        DatosTooltip d = new DatosTooltip();
        int idioma = IdiomaTooltip();
        HashSet<string> habilidadesUnicas = new HashSet<string>();

        // Estadisticas (valor final del item; ya incluyen lo que suman los modificadores)
        Dictionary<string, int> valores = LeerValores(item);
        for (int i = 0; i < TablaStats.Length; i++)
        {
            int v;
            if (valores.TryGetValue(TablaStats[i].clave, out v) && v != 0)
            {
                d.stats.Add(new LineaStat { clave = TablaStats[i].clave, valor = v });
            }
        }

        if (item is Arma arma)
        {
            d.mejoraNivel = arma.nivelMejora > 3 ? 3 : arma.nivelMejora;
            ReunirModificadores(arma.procedural, arma.modificadoresEquipo, d, idioma);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, arma.habilidadAtaque);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, arma.habilidadExtra1);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, arma.habilidadExtra2);
            AgregarDebuffsImpacto(d.lineasDebuffImpacto, arma.debuffsImpactoArma);
        }
        else if (item is Armadura armadura)
        {
            d.esArmadura = true;
            d.mejoraNivel = armadura.nivelMejora > 3 ? 3 : armadura.nivelMejora;
            ReunirModificadores(armadura.procedural, armadura.modificadoresEquipo, d, idioma);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, armadura.habilidadExtra1);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, armadura.habilidadExtra2);
        }
        else if (item is Accesorio accesorio)
        {
            ReunirModificadores(accesorio.procedural, null, d, idioma);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, accesorio.habilidadExtra1);
            AgregarHabilidad(d.lineasHabilidades, habilidadesUnicas, accesorio.habilidadExtra2);
        }
        else if (item is Consumible consumible)
        {
            AgregarLineasConsumible(d.lineasConsumible, consumible.ObtenerEfectoConsumibleNormalizado());
        }

        if (item.IDEfectoEspecial == 5)
        {
            d.lineasConsumible.Add(Traducir("Daño %: ") + "<b>+10%</b>");
        }

        return d;
    }

    // ------------------------------------------------------------------ Piezas de texto

    private static string Icono(string sprite, bool iconos)
    {
        return iconos && !string.IsNullOrEmpty(sprite) ? TextoIconosCombate.Icono(sprite) : string.Empty;
    }

    private static string EncabezadoSeccion(string es, string en, string pt)
    {
        return "<size=78%><color=" + ColorSeccion + "><b>" + T3(es, en, pt).ToUpperInvariant() + "</b></color></size>\n";
    }

    private static string FilaGrilla(string etiquetaHtml, string valorHtml)
    {
        return "<indent=" + ColumnaGrilla + "><pos=0>" + etiquetaHtml + "<pos=" + ColumnaGrilla + ">" + valorHtml + "</indent>\n";
    }

    private static int TamanioPuntoTier(int tier)
    {
        switch (tier)
        {
            case 1: return 100;
            case 2: return 115;
            case 3: return 130;
            default: return 150;
        }
    }

    private static string FilaChipTier(int tier, string texto, string colorChip)
    {
        // El tier se muestra como un punto del color del modificador (mas grande cuanto mas alto): el jugador no conoce la sigla T1-T4.
        return "<indent=" + SangriaChipTier + "><pos=0><color=" + colorChip + "><size=" + TamanioPuntoTier(tier) + "%>•</size></color><pos=" + SangriaChipTier + ">" + texto + "</indent>\n";
    }

    private static readonly Regex RegexNumeros = new Regex(@"(?<![\w>#])([+−\-]?\d+(?:[.,]\d+)?(?:d\d+)?%?)", RegexOptions.Compiled);

    // Los numeros del texto resaltan en blanco y negrita; el resto queda en gris claro.
    private static string ResaltarNumeros(string texto, string colorBase)
    {
        if (string.IsNullOrEmpty(texto)) { return string.Empty; }
        return "<color=" + colorBase + ">" + RegexNumeros.Replace(texto, "<b><color=" + ColorValorGrilla + ">$1</color></b>") + "</color>";
    }

    private static string FormatearValorStat(InfoStat info, int valor)
    {
        if (info.dado) { return valor == 1 ? "+1" : "+1d" + valor; }
        return (valor > 0 ? "+" : string.Empty) + (valor * Factor(info)) + info.sufijo;
    }

    private static string EtiquetaStat(InfoStat info)
    {
        return IdiomaTooltip() == 1 ? TextosEquipoZh.Z(info.en) : IdiomaTooltip() == 2 ? info.pt : info.es;
    }

    private static InfoStat BuscarInfoStat(string clave)
    {
        for (int i = 0; i < TablaStats.Length; i++)
        {
            if (TablaStats[i].clave == clave) { return TablaStats[i]; }
        }
        return new InfoStat { clave = clave, es = clave, en = clave, pt = clave };
    }

    private static string RenderEstadisticas(DatosTooltip d, Dictionary<string, int> comparado, bool iconos)
    {
        // Con comparacion tambien se listan las estadisticas que solo tiene el equipado (se pierden).
        List<LineaStat> filas = new List<LineaStat>(d.stats);
        if (comparado != null)
        {
            HashSet<string> presentes = new HashSet<string>();
            foreach (LineaStat s in d.stats) { presentes.Add(s.clave); }
            for (int i = 0; i < TablaStats.Length; i++)
            {
                int v;
                if (!presentes.Contains(TablaStats[i].clave) && comparado.TryGetValue(TablaStats[i].clave, out v) && v != 0)
                {
                    filas.Add(new LineaStat { clave = TablaStats[i].clave, valor = 0 });
                }
            }
        }

        if (filas.Count == 0) { return string.Empty; }

        StringBuilder sb = new StringBuilder();
        sb.Append(EncabezadoSeccion("Estadísticas", "Stats", "Estatísticas"));
        for (int i = 0; i < filas.Count; i++)
        {
            LineaStat s = filas[i];
            InfoStat info = BuscarInfoStat(s.clave);
            string icono = Icono(info.icono, iconos);
            string prefijo = string.IsNullOrEmpty(icono) ? (iconos ? "<space=1.35em>" : string.Empty) : icono + " ";
            string etiqueta = "<color=" + ColorEtiquetaGrilla + ">" + prefijo + EtiquetaStat(info) + "</color>";

            string valor = s.valor == 0
                ? "<color=" + ColorMetaTexto + ">—</color>"
                : "<color=" + ColorValorGrilla + "><b>" + FormatearValorStat(info, s.valor) + "</b></color>";

            if (s.aporte > 0)
            {
                // Lo que suman los modificadores va anotado en el color de su tier (si es todo el valor, solo la marca de tier).
                bool parcial = s.aporte != s.valor && !info.dado;
                valor += parcial
                    ? " <size=78%><color=" + ColorTier(s.tierAporte) + ">(+" + (s.aporte * Factor(info)) + info.sufijo + ")</color></size>"
                    : " <color=" + ColorTier(s.tierAporte) + "><size=" + TamanioPuntoTier(s.tierAporte) + "%>•</size></color>";
            }

            if (comparado != null)
            {
                int anterior;
                comparado.TryGetValue(s.clave, out anterior);
                int delta = s.valor - anterior;
                if (delta != 0)
                {
                    string flecha = delta > 0 ? "▲" : "▼";
                    // Dados: si el item gana o pierde la estadistica entera se muestra el dado; si solo cambian las caras, solo la flecha.
                    string txt = info.dado
                        ? (anterior == 0 || s.valor == 0 ? flecha + (System.Math.Abs(delta) == 1 ? "1" : "1d" + System.Math.Abs(delta)) : flecha)
                        : flecha + (System.Math.Abs(delta) * Factor(info)) + info.sufijo;
                    valor += IndicadorDiferencia(delta, txt);
                }
            }

            sb.Append(FilaGrilla(etiqueta, valor));
        }

        return sb.ToString();
    }

    private static string IndicadorDiferencia(int delta, string texto)
    {
        return " <size=82%><color=" + (delta > 0 ? ColorPositivo : ColorNegativo) + ">" + texto + "</color></size>";
    }

    private static string FilaMejoraComparada(string etiqueta, int valor, int delta, string sufijo)
    {
        string flecha = delta > 0 ? "▲" : "▼";
        string bonus = valor > 0 ? "+" + valor + sufijo : "—";
        return FilaGrilla(etiqueta, bonus + IndicadorDiferencia(delta, flecha + System.Math.Abs(delta) + sufijo));
    }

    private static string RenderMejora(DatosTooltip d, bool iconos, int? mejoraArmaComparada)
    {
        int nivel = System.Math.Max(0, d.mejoraNivel);
        int delta = nivel - System.Math.Max(0, mejoraArmaComparada.GetValueOrDefault(nivel));
        if (delta != 0)
        {
            return EncabezadoSeccion("Mejora", "Upgrade", "Melhoria")
                + FilaMejoraComparada(T3("Ataque", "Attack", "Ataque"), nivel, delta, "")
                + FilaMejoraComparada(T3("Daño", "Damage", "Dano"), 5 * nivel, 5 * delta, "%");
        }

        // En las armaduras la Mejora ya esta sumada en las estadisticas y en el +N del nombre: no se repite el detalle.
        if (d.mejoraNivel <= 0 || d.esArmadura) { return string.Empty; }

        string texto = CatalogoModificadoresArma.TextoMejora(d.esArmadura, d.mejoraNivel, IdiomaTooltip());
        int corte = texto.IndexOf(':');
        string titulo = corte > 0 ? texto.Substring(0, corte) : texto;
        string resto = corte > 0 ? texto.Substring(corte + 1).Trim() : string.Empty;
        string nota = d.esArmadura ? " <size=82%><color=" + ColorMetaTexto + "><i>(" + T3("ya incluida en las estadísticas", "already included in the stats", "já incluída nas estatísticas") + ")</i></color></size>" : string.Empty;

        StringBuilder sb = new StringBuilder();
        sb.Append(EncabezadoSeccion("Mejora", "Upgrade", "Melhoria"));
        string icono = Icono("Estado_buff", iconos);
        string sangria = string.IsNullOrEmpty(icono) ? "0.6em" : "1.7em";
        sb.Append("<indent=" + sangria + "><pos=0><color=" + ColorMejoraAcento + ">" + icono + "</color><pos=" + sangria + "><color=" + ColorMejoraTexto + "><b>" + titulo + "</b></color>");
        if (resto.Length > 0) { sb.Append("  " + ResaltarNumeros(resto, ColorMejoraTexto)); }
        sb.Append(nota + "</indent>\n");
        return sb.ToString();
    }

    private static string RenderModificadores(DatosTooltip d)
    {
        if (d.mods.Count == 0) { return string.Empty; }

        StringBuilder sb = new StringBuilder();
        sb.Append(EncabezadoSeccion("Modificadores", "Modifiers", "Modificadores"));
        for (int i = 0; i < d.mods.Count; i++)
        {
            LineaMod m = d.mods[i];
            string texto = ResaltarNumeros(m.texto, m.negativo ? ColorNegativo : "#c9d4de");
            if (m.aura)
            {
                texto = "<color=" + ColorAura + "><b>Aura</b></color> <size=80%><color=" + ColorMetaTexto + ">("
                    + T3("1 casilla", "1 tile", "1 casa") + ")</color></size> " + texto;
            }
            sb.Append(FilaChipTier(m.tier, texto, m.negativo ? ColorNegativo : ColorTier(m.tier)));
        }
        return sb.ToString();
    }

    private static string RenderLineasSimples(string es, string en, string pt, List<string> lineas, string color)
    {
        if (lineas == null || lineas.Count == 0) { return string.Empty; }

        StringBuilder sb = new StringBuilder();
        sb.Append(EncabezadoSeccion(es, en, pt));
        for (int i = 0; i < lineas.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lineas[i])) { continue; }
            sb.Append("<indent=1.1em><pos=0><color=" + color + ">•</color><pos=1.1em><color=" + color + ">" + lineas[i] + "</color></indent>\n");
        }
        return sb.ToString();
    }

    private static string RenderBloque(DatosTooltip d, Dictionary<string, int> comparado, bool iconos, int? mejoraArmaComparada = null)
    {
        List<string> secciones = new List<string>();
        string[] partes =
        {
            RenderEstadisticas(d, comparado, iconos),
            RenderMejora(d, iconos, mejoraArmaComparada),
            RenderModificadores(d),
            RenderLineasSimples("Al impactar", "On hit", "Ao acertar", d.lineasDebuffImpacto, ColorDebuffGrilla),
            RenderLineasSimples("Efecto", "Effect", "Efeito", d.lineasConsumible, ColorConsumibleGrilla),
            RenderLineasSimples("Habilidades", "Abilities", "Habilidades", d.lineasHabilidades, ColorHabilidadGrilla)
        };

        for (int i = 0; i < partes.Length; i++)
        {
            if (!string.IsNullOrEmpty(partes[i])) { secciones.Add(partes[i]); }
        }

        return string.Join(HuecoGrilla, secciones.ToArray()).TrimEnd('\n');
    }

    private static string RenderRequisitos(Item item, Personaje pers)
    {
        int fue = 0, agi = 0, poder = 0;
        if (item is Arma a) { fue = a.requisitoFue; agi = a.requisitoAgi; poder = a.requisitoPoder; }
        else if (item is Armadura r) { fue = r.requisitoFue; agi = r.requisitoAgi; poder = r.requisitoPoder; }
        else if (item is Accesorio c) { fue = c.requisitoFue; agi = c.requisitoAgi; poder = c.requisitoPoder; }
        if (fue <= 0 && agi <= 0 && poder <= 0) { return string.Empty; }

        List<string> partes = new List<string>();
        if (fue > 0) { partes.Add(ParteRequisito(T3("Fuerza", "Strength", "Força"), fue, pers != null ? pers.iFuerza : -1)); }
        if (agi > 0) { partes.Add(ParteRequisito(T3("Agilidad", "Agility", "Agilidade"), agi, pers != null ? pers.iAgi : -1)); }
        if (poder > 0) { partes.Add(ParteRequisito(T3("Poder", "Power", "Poder"), poder, pers != null ? pers.iPoder : -1)); }

        return "<size=88%><color=" + ColorMetaTexto + ">" + T3("Requiere: ", "Requires: ", "Requer: ") + "</color>" + string.Join("<color=" + ColorMetaTexto + ">, </color>", partes.ToArray()) + "</size>";
    }

    private static string ParteRequisito(string nombre, int requerido, int actual)
    {
        string color = actual < 0 ? ColorMetaValor : (actual >= requerido ? ColorPositivo : ColorNegativo);
        return "<color=" + color + ">" + nombre + " " + requerido + "</color>";
    }

    // ------------------------------------------------------------------ API

    // incluirNombre = false omite el titulo (lo usan pantallas que ya muestran el nombre aparte).
    // comparar != null marca con flechas verdes/rojas la diferencia de estadisticas contra ese item (el equipado).
    // iconos = false evita las etiquetas <sprite> para textos que no tienen el sprite asset de combate.
    public static string ConstruirTooltip(Item item, bool incluirNombre = true, string sufijoNombre = null, Item comparar = null, bool iconos = true)
    {
        if (item == null)
        {
            return string.Empty;
        }

        Personaje pers = ObtenerPersonajeSeleccionado();
        DatosTooltip datos = ReunirDatos(item);
        Dictionary<string, int> valoresComparados = comparar != null && comparar != item ? LeerValores(comparar) : null;
        int? mejoraArmaComparada = valoresComparados != null && item is Arma && comparar is Arma
            ? ReunirDatos(comparar).mejoraNivel
            : null;
        string colorRareza = ColorRarezaHex(item.iRareza);
        StringBuilder texto = new StringBuilder();

        if (incluirNombre && !string.IsNullOrWhiteSpace(item.sNombreItem))
        {
            string titulo, epiteto;
            ObtenerTituloYEpiteto(item, out titulo, out epiteto);
            if (datos.mejoraNivel > 0)
            {
                // Si el nombre ya trae el "+N" (objetos hechos a mano) solo se le da color; si no, se agrega.
                string sufijoMejora = " +" + datos.mejoraNivel;
                string conColor = " <color=" + ColorMejoraAcento + ">+" + datos.mejoraNivel + "</color>";
                int indiceMejora = titulo.LastIndexOf(sufijoMejora, System.StringComparison.Ordinal);
                titulo = indiceMejora >= 0
                    ? titulo.Substring(0, indiceMejora) + conColor + titulo.Substring(indiceMejora + sufijoMejora.Length)
                    : titulo + conColor;
            }
            if (!string.IsNullOrWhiteSpace(sufijoNombre)) { titulo += " <size=80%>" + sufijoNombre + "</size>"; }

            texto.Append("<size=118%><color=" + colorRareza + "><b>" + titulo + "</b></color></size>\n");
            if (!string.IsNullOrWhiteSpace(epiteto))
            {
                texto.Append("<size=92%><i><color=" + colorRareza + ">" + epiteto + "</color></i></size>\n");
            }
        }

        texto.Append(ConstruirLineaMeta(item, colorRareza, pers));
        texto.Append("\n" + HuecoGrilla + SeparadorGrilla + HuecoGrilla);

        string bloque = RenderBloque(datos, valoresComparados, iconos, mejoraArmaComparada);
        if (!string.IsNullOrEmpty(bloque)) { texto.Append(bloque); }

        string requisitos = RenderRequisitos(item, pers);
        if (!string.IsNullOrEmpty(requisitos))
        {
            texto.Append("\n" + HuecoGrilla + requisitos);
        }

        return texto.ToString();
    }

    // ------------------------------------------------------------------ Textos para la lista del inventario

    public sealed class TextoInventarioItem
    {
        public string titulo;     // nombre base (con el +N de Mejora coloreado)
        public string epiteto;    // epiteto procedural (puede ser vacio)
        public string meta;       // "Epico - Mandoble - Caballero"
        public string resumen;
        public string buscable;   // texto plano en minusculas para la busqueda
        public int mejora;

        public string NombreFila => titulo + (string.IsNullOrEmpty(epiteto) ? string.Empty : "  <size=82%><i>" + epiteto + "</i></size>");
    }

    // Se calcula una vez por item (el contenido de un item no cambia); quien llama puede cachearlo.
    public static TextoInventarioItem ConstruirTextoInventario(Item item)
    {
        TextoInventarioItem t = new TextoInventarioItem();
        if (item == null) { t.titulo = t.epiteto = t.meta = t.buscable = string.Empty; return t; }

        DatosTooltip datos = ReunirDatos(item);
        t.mejora = datos.mejoraNivel;

        string titulo, epiteto;
        ObtenerTituloYEpiteto(item, out titulo, out epiteto);
        if (datos.mejoraNivel > 0)
        {
            string sufijoMejora = " +" + datos.mejoraNivel;
            string conColor = " <color=" + ColorMejoraAcento + ">+" + datos.mejoraNivel + "</color>";
            int indice = titulo.LastIndexOf(sufijoMejora, System.StringComparison.Ordinal);
            titulo = indice >= 0
                ? titulo.Substring(0, indice) + conColor + titulo.Substring(indice + sufijoMejora.Length)
                : titulo + conColor;
        }

        t.titulo = titulo;
        t.epiteto = epiteto;
        t.meta = ConstruirLineaMeta(item, ColorRarezaHex(item.iRareza), null);
        if (datos.stats.Count > 0)
        {
            var stat = datos.stats[0];
            var info = BuscarInfoStat(stat.clave);
            t.resumen = FormatearValorStat(info, stat.valor) + " " + EtiquetaStat(info);
        }
        else if (datos.lineasConsumible.Count > 0) t.resumen = datos.lineasConsumible[0];
        else if (datos.mods.Count > 0) t.resumen = datos.mods[0].texto;
        else if (datos.lineasHabilidades.Count > 0) t.resumen = datos.lineasHabilidades[0];
        else t.resumen = t.meta;
        t.resumen = LibroUI.Limpiar(t.resumen).Split('\n')[0];

        StringBuilder sb = new StringBuilder();
        sb.Append(titulo).Append(' ').Append(epiteto).Append(' ').Append(t.meta).Append(' ');
        for (int i = 0; i < datos.mods.Count; i++) { sb.Append(datos.mods[i].texto).Append(' '); }
        for (int i = 0; i < datos.lineasHabilidades.Count; i++) { sb.Append(datos.lineasHabilidades[i]).Append(' '); }
        for (int i = 0; i < datos.lineasConsumible.Count; i++) { sb.Append(datos.lineasConsumible[i]).Append(' '); }
        t.buscable = Regex.Replace(sb.ToString(), "<[^>]+>", string.Empty).ToLowerInvariant();
        return t;
    }

    // Solo el bloque de efectos, sin cabecera ni iconos (tooltips de consumibles en batalla).
    public static string ConstruirTooltipSoloEfectos(Item item)
    {
        return item == null ? string.Empty : RenderBloque(ReunirDatos(item), null, false);
    }

    private static void ObtenerTituloYEpiteto(Item item, out string titulo, out string epiteto)
    {
        ArmaProceduralData data = ObtenerProcedural(item);
        if (data != null && !string.IsNullOrEmpty(data.nombreBase))
        {
            titulo = data.nombreBase;
            epiteto = data.epiteto ?? string.Empty;
            return;
        }

        string nombre = item.sNombreItem != null ? item.sNombreItem.Trim() : string.Empty;
        string sufijoMejora = item.nivelMejora > 0 ? " +" + item.nivelMejora : string.Empty;
        if (sufijoMejora.Length > 0 && nombre.EndsWith(sufijoMejora, System.StringComparison.Ordinal))
        {
            nombre = nombre.Substring(0, nombre.Length - sufijoMejora.Length);
        }
        else
        {
            sufijoMejora = string.Empty;
        }

        titulo = Traducir(nombre) + sufijoMejora;
        epiteto = string.Empty;
    }

    private static string ConstruirLineaMeta(Item item, string colorRareza, Personaje pers)
    {
        string rareza = Traducir(ObtenerNombreRareza(item.iRareza));
        string tipo = Traducir(ObtenerTipoItem(item));
        string sep = "<color=" + ColorMetaTexto + ">  -  </color>";

        StringBuilder sb = new StringBuilder("<size=90%><b><color=" + colorRareza + ">" + rareza + "</color></b>");
        if (!string.IsNullOrWhiteSpace(tipo)) { sb.Append(sep + "<color=" + ColorMetaValor + ">" + tipo + "</color>"); }

        int claseForzada = ObtenerClaseForzada(item);
        if (claseForzada > 0)
        {
            string clase = ObtenerNombreClase(claseForzada);
            if (!string.IsNullOrWhiteSpace(clase))
            {
                bool usable = pers == null || item.PuedeUsarClase(pers.IDClase);
                sb.Append(sep + "<color=" + (usable ? ColorMetaValor : ColorNegativo) + ">" + Traducir(clase) + "</color>");
            }
        }

        sb.Append("</size>");
        return sb.ToString();
    }

    public static List<string> ConstruirTooltipsHabilidades(Item item)
    {
        List<Habilidad> habilidades = new List<Habilidad>();
        if (item is Arma arma)
        {
            habilidades.Add(arma.habilidadAtaque);
            habilidades.Add(arma.habilidadExtra1);
            habilidades.Add(arma.habilidadExtra2);
        }
        else if (item is Armadura armadura)
        {
            habilidades.Add(armadura.habilidadExtra1);
            habilidades.Add(armadura.habilidadExtra2);
        }
        else if (item is Accesorio accesorio)
        {
            habilidades.Add(accesorio.habilidadExtra1);
            habilidades.Add(accesorio.habilidadExtra2);
        }

        List<string> tooltips = new List<string>();
        HashSet<string> nombresUnicos = new HashSet<string>();
        for (int i = 0; i < habilidades.Count; i++)
        {
            Habilidad habilidad = habilidades[i];
            if (habilidad == null)
            {
                continue;
            }

            string descripcionAnterior = habilidad.txtDescripcion;
            try
            {
                habilidad.ActualizarDescripcion();
            }
            catch
            {
                habilidad.txtDescripcion = descripcionAnterior;
            }

            string descripcion = QuitarDescripcionCursiva(habilidad.DescripcionSegunModo());
            string nombre = ObtenerNombreHabilidad(habilidad);
            if (string.IsNullOrWhiteSpace(descripcion) || !nombresUnicos.Add(nombre))
            {
                continue;
            }

            tooltips.Add(descripcion);
        }

        return tooltips;
    }

    private static string QuitarDescripcionCursiva(string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            return string.Empty;
        }

        string resultado = Regex.Replace(
            descripcion,
            @"<color(?:=[^>]*)?>\s*<i>.*?</i>\s*</color>\s*",
            string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        resultado = Regex.Replace(
            resultado,
            @"<i>.*?</i>\s*",
            string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        resultado = Regex.Replace(resultado, @"[ \t]*(?:\r?\n[ \t]*){2,}", "\n");
        return resultado.Trim();
    }

    private static string ObtenerTipoItem(Item item)
    {
        if (item == null) { return string.Empty; }
        if (item is Arma) { return ObtenerTipoArma(item); }
        if (item is Armadura) { return ObtenerTipoArmadura(item); }
        if (item is Accesorio) { return "Accesorio"; }
        if (item is Consumible) { return "Consumible"; }
        return "Item";
    }

    private static string ObtenerTipoArma(Item item)
    {
        int clase = ObtenerClasePrincipal(item);
        switch (clase)
        {
            case 1: return "Mandoble";
            case 2: return "Arco";
            case 3: return "Baculo";
            case 4: return "Espada Corta";
            case 5: return "Guantelete";
            case 6: return "Estoque";
            case 7: return "Alabarda";
        }

        string nombre = item != null && !string.IsNullOrWhiteSpace(item.sNombreItem)
            ? item.sNombreItem.ToLowerInvariant()
            : string.Empty;

        if (nombre.Contains("mandoble")) { return "Mandoble"; }
        if (nombre.Contains("guantelete")) { return "Guantelete"; }
        if (nombre.Contains("bast") || nombre.Contains("baculo")) { return "Baculo"; }
        if (nombre.Contains("arco")) { return "Arco"; }
        if (nombre.Contains("estoque")) { return "Estoque"; }
        if (nombre.Contains("alabarda")) { return "Alabarda"; }
        if (nombre.Contains("espada")) { return "Espada Corta"; }
        return "Arma";
    }

    private static string ObtenerTipoArmadura(Item item)
    {
        string nombre = item != null && !string.IsNullOrWhiteSpace(item.sNombreItem)
            ? item.sNombreItem.ToLowerInvariant()
            : string.Empty;

        if (nombre.Contains("coraza"))
        {
            return "Coraza";
        }

        if (nombre.Contains("gamb"))
        {
            return "Gambeson";
        }

        if (nombre.Contains("vestidura"))
        {
            return "Vestidura";
        }

        if (nombre.Contains("brigantina"))
        {
            return "Brigantina";
        }

        int clase = ObtenerClasePrincipal(item);
        if (clase == 1) { return "Coraza"; }
        if (clase == 6) { return "Gambeson"; }
        if (clase == 3) { return "Vestidura"; }
        if (clase == 7) { return "Brigantina"; }
        return "Armadura";
    }

    private static int ObtenerClasePrincipal(Item item)
    {
        if (item == null || item.IDClasesQuePuedenUsarEsteItem == null)
        {
            return -1;
        }

        for (int i = 0; i < item.IDClasesQuePuedenUsarEsteItem.Count; i++)
        {
            int id = item.IDClasesQuePuedenUsarEsteItem[i];
            if (id >= 1 && id <= 7)
            {
                return id;
            }
        }

        return -1;
    }

    private static int ObtenerClaseForzada(Item item)
    {
        if (item == null || item.UsaTodasLasClases() || item.IDClasesQuePuedenUsarEsteItem == null)
        {
            return -1;
        }

        int clase = -1;
        for (int i = 0; i < item.IDClasesQuePuedenUsarEsteItem.Count; i++)
        {
            int id = item.IDClasesQuePuedenUsarEsteItem[i];
            if (id < 1 || id > 7)
            {
                continue;
            }

            if (clase == -1)
            {
                clase = id;
                continue;
            }

            if (clase != id)
            {
                return -1;
            }
        }

        return clase;
    }

    private static string ObtenerNombreClase(int idClase)
    {
        switch (idClase)
        {
            case 1: return "Caballero";
            case 2: return "Explorador";
            case 3: return "Purificadora";
            case 4: return "Acechador";
            case 5: return "Canalizador";
            case 6: return "Duelista";
            case 7: return "Alabardero";
            default: return string.Empty;
        }
    }

    private static string ObtenerNombreRareza(int iRareza)
    {
        switch (iRareza)
        {
            case 0: return "Común";
            case 1: return "Infrecuente";
            case 2: return "Raro";
            case 3: return "Épico";
            case 4: return "Legendario";
            case 5: return "Artefacto";
            default: return "Desconocida";
        }
    }

    private static void AgregarLineasConsumible(List<string> lineas, ConsumibleEfectoData data)
    {
        if (lineas == null || data == null)
        {
            return;
        }

        List<string> partesCuracion = new List<string>();
        if (data.curacionBase > 0)
        {
            partesCuracion.Add("+" + data.curacionBase);
        }

        if (data.curacionDadosCantidad > 0 && data.curacionDadosCaras > 0)
        {
            partesCuracion.Add(data.curacionDadosCaras == 1 ? data.curacionDadosCantidad.ToString() : data.curacionDadosCantidad + "d" + data.curacionDadosCaras);
        }

        if (data.curacionPorcentajeHPMax > 0)
        {
            partesCuracion.Add(data.curacionPorcentajeHPMax + "% " + Traducir("HP Max"));
        }

        if (partesCuracion.Count > 0)
        {
            lineas.Add($"{Traducir("Cura: ")}<b>{string.Join(" + ", partesCuracion)}</b>");
        }

        if (data.removerDebuffs)
        {
            lineas.Add("<b>" + Traducir("Remueve debuffs") + "</b>");
        }

        if (data.removerBuffs)
        {
            lineas.Add("<b>" + Traducir("Remueve buffs") + "</b>");
        }

        if (data.removerSangrado && !data.removerEstadosNegativos)
        {
            lineas.Add("<b>" + Traducir("Detiene el sangrado") + "</b>");
        }

        if (data.removerEstadosNegativos)
        {
            lineas.Add("<b>" + Traducir("Limpia estados negativos") + "</b>");
        }

        AgregarLineaStat(lineas, "Regeneración vida (directo): ", data.modificarRegeneracionVida);
        AgregarLineaStat(lineas, "Regeneración armadura (directo): ", data.modificarRegeneracionArmadura);
        AgregarLineaStat(lineas, "Evasión (directo): ", data.modificarEvasion);

        ConsumibleBuffData buff = data.buff;
        bool tieneBuffStats = buff != null && buff.TieneCambios();
        bool tieneBuffReferencia = data.buffReferencia != null;

        if (!data.aplicarBuff || (!tieneBuffStats && !tieneBuffReferencia))
        {
            return;
        }

        string nombreBuff = data.nombreBuff;
        if (string.IsNullOrWhiteSpace(nombreBuff) || nombreBuff == "Efecto de consumible")
        {
            nombreBuff = tieneBuffReferencia && !string.IsNullOrWhiteSpace(data.buffReferencia.buffNombre)
                ? data.buffReferencia.buffNombre
                : "Efecto de consumible";
        }

        nombreBuff = Traducir(nombreBuff);

        int duracionRondas = data.duracionBuffRondas;
        if (duracionRondas == 0 && tieneBuffReferencia)
        {
            duracionRondas = data.buffReferencia.DuracionBuffRondas;
        }

        string duracion = duracionRondas == -1
            ? Traducir("combate")
            : duracionRondas + "T";

        lineas.Add($"<b>{Traducir("Aplica buff: ")}</b>{nombreBuff} ({Traducir("Duración: ")}{duracion})");

        if (data.impedirAcumularBuff)
        {
            lineas.Add(T3("No se acumula", "Does not stack", "Não acumula", "不可叠加"));
        }

        if (!tieneBuffStats)
        {
            return;
        }

        AgregarLineaStat(lineas, "Fuerza: ", buff.cantAtFue);
        AgregarLineaStat(lineas, "Agilidad: ", buff.cantAtAgi);
        AgregarLineaStat(lineas, "Poder: ", buff.cantAtPod);
        AgregarLineaStat(lineas, "Iniciativa: ", buff.cantIniciativa);
        AgregarLineaStat(lineas, "PA: ", buff.cantAPMax);
        AgregarLineaStat(lineas, "Valentía: ", buff.cantPMMax);
        AgregarLineaStat(lineas, "HP Máximo: ", buff.cantHPMax);
        AgregarLineaStat(lineas, "Armadura: ", buff.cantArmadura);
        AgregarLineaStat(lineas, "Defensa: ", buff.cantDefensa);
        AgregarLineaStat(lineas, "Ataque: ", buff.cantAtaque);
        AgregarLineaStat(lineas, "Daño %: ", buff.cantDanioPorcentaje, "%");
        AgregarLineaStat(lineas, "Probabilidad de crítico: ", buff.cantCritDado * 5, "%"); // 1 dado = 5%
        AgregarLineaStat(lineas, "Daño Crítico %: ", buff.cantCritDanio, "%");
        AgregarLineaStat(lineas, "TS Reflejos: ", buff.cantTsReflejos);
        AgregarLineaStat(lineas, "TS Fortaleza: ", buff.cantTsFortaleza);
        AgregarLineaStat(lineas, "TS Mental: ", buff.cantTsMental);
        AgregarLineaStat(lineas, "Resistencia Fuego: ", buff.cantResFue * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Hielo: ", buff.cantResHie * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Rayo: ", buff.cantResRay * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Acido: ", buff.cantResAci * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Arcano: ", buff.cantResArc * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Necrótica: ", buff.cantResNec * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Resistencia Divina: ", buff.cantResDiv * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarLineaStat(lineas, "Barrera inicial: ", buff.cantBarrera);
        AgregarLineaStat(lineas, "Bonus daño fuego: ", buff.cantDamBonusElementalFue);
        AgregarLineaStat(lineas, "Bonus daño hielo: ", buff.cantDamBonusElementalHie);
        AgregarLineaStat(lineas, "Bonus daño rayo: ", buff.cantDamBonusElementalRay);
        AgregarLineaStat(lineas, "Bonus daño ácido: ", buff.cantDamBonusElementalAci);
        AgregarLineaStat(lineas, "Bonus daño arcano: ", buff.cantDamBonusElementalArc);
        AgregarLineaStat(lineas, "Bonus daño necro: ", buff.cantDamBonusElementalNec);
        AgregarLineaStat(lineas, "Bonus daño divino: ", buff.cantDamBonusElementalDiv);
        AgregarLineaStat(lineas, "Penetración armadura: ", buff.cantPenetracionArmadura);
        AgregarLineaStat(lineas, "Reducción daño recibido: ", buff.cantReduccionDanioRecibidoPorcentaje, "%");
        AgregarLineaStat(lineas, "Reducción daño crítico recibido: ", buff.cantReduccionDanioCriticoRecibidoPorcentaje, "%");
        AgregarLineaStat(lineas, "Resistencia estados: ", buff.cantResistenciaEstadosPorcentaje, "%");
        AgregarLineaStat(lineas, "Espinas daño plano: ", buff.cantEspinasDanioPlano);
        AgregarLineaStat(lineas, "Espinas daño %: ", buff.cantEspinasDanioPorcentaje, "%");
    }

    private static void AgregarLineaStat(List<string> lineas, string etiqueta, int valor, string sufijo = "")
    {
        if (valor == 0)
        {
            return;
        }

        string valorTexto = valor > 0 ? $"+{valor}" : valor.ToString();
        lineas.Add($"{Traducir(etiqueta)}<b>{valorTexto}{sufijo}</b>");
    }

    private static void AgregarDebuffsImpacto(List<string> lineas, List<DebuffImpactoArmaData> debuffs)
    {
        if (lineas == null || debuffs == null || debuffs.Count == 0)
        {
            return;
        }

        for (int i = 0; i < debuffs.Count; i++)
        {
            DebuffImpactoArmaData efecto = debuffs[i];
            if (efecto == null || !efecto.activo || !efecto.TieneEfectos())
            {
                continue;
            }

            int chance = efecto.probabilidadAplicar;
            if (chance < 0) { chance = 0; }
            if (chance > 100) { chance = 100; }

            int duracion = efecto.duracionRondas < 1 ? 1 : efecto.duracionRondas;
            string nombre = string.IsNullOrWhiteSpace(efecto.nombreDebuff)
                ? Traducir("Debuff de impacto")
                : Traducir(efecto.nombreDebuff);

            StringBuilder encabezado = new StringBuilder();
            encabezado.Append("<b>");
            encabezado.Append(Traducir("Debuff por impacto: "));
            encabezado.Append("</b>");
            encabezado.Append(nombre);
            encabezado.Append(" (");
            encabezado.Append(chance);
            encabezado.Append("%)");

            if (efecto.requiereTiradaSalvacion && efecto.tipoTiradaSalvacion > 0)
            {
                encabezado.Append(" | ");
                encabezado.Append(Traducir("TS"));
                encabezado.Append(" ");
                encabezado.Append(Traducir(NombreTipoTS(efecto.tipoTiradaSalvacion)));
                encabezado.Append(" DC ");
                encabezado.Append(efecto.dificultadSalvacion);
            }

            encabezado.Append(" | ");
            encabezado.Append(Traducir("Duración: "));
            encabezado.Append(duracion);
            encabezado.Append("T");

            lineas.Add(encabezado.ToString());

            string resumen = ConstruirResumenDebuff(efecto);
            if (!string.IsNullOrWhiteSpace(resumen))
            {
                lineas.Add($"<size=90%>{Traducir("Afecta: ")}{resumen}</size>");
            }
        }
    }

    private static string ConstruirResumenDebuff(DebuffImpactoArmaData efecto)
    {
        List<string> mods = new List<string>();
        AgregarModDebuff(mods, "Fuerza", efecto.modFuerza);
        AgregarModDebuff(mods, "Agilidad", efecto.modAgilidad);
        AgregarModDebuff(mods, "Poder", efecto.modPoder);
        AgregarModDebuff(mods, "Iniciativa", efecto.modIniciativa);
        AgregarModDebuff(mods, "Ataque", efecto.modAtaque);
        AgregarModDebuff(mods, "Defensa", efecto.modDefensa);
        AgregarModDebuff(mods, "Armadura", efecto.modArmadura);
        AgregarModDebuff(mods, "Daño %", efecto.modDanioPorcentaje, "%");
        AgregarModDebuff(mods, "TS Reflejos", efecto.modTSReflejos);
        AgregarModDebuff(mods, "TS Fortaleza", efecto.modTSFortaleza);
        AgregarModDebuff(mods, "TS Mental", efecto.modTSMental);
        AgregarModDebuff(mods, "Res Fuego", efecto.modResFuego * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Hielo", efecto.modResHielo * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Rayo", efecto.modResRayo * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Ácido", efecto.modResAcido * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Arcano", efecto.modResArcano * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Necro", efecto.modResNecro * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Res Divino", efecto.modResDivino * Unidad.PorcentajePorPuntoResistenciaElementalInt, "%"); // 1 punto = 5%
        AgregarModDebuff(mods, "Probabilidad de crítico", efecto.modCritDado * 5, "%"); // 1 dado = 5%
        AgregarModDebuff(mods, "Daño Crítico %", efecto.modCritDanioPorcentaje, "%");
        AgregarModDebuff(mods, "Sangrado", efecto.stacksSangrado, "T");
        AgregarModDebuff(mods, "Ardiendo", efecto.stacksArdiendo, "T");
        AgregarModDebuff(mods, "Congelado", efecto.stacksCongelado, "T");
        AgregarModDebuff(mods, "Ácido", efecto.stacksAcido, "T");
        AgregarModDebuff(mods, "Aturdido", efecto.stacksAturdido, "T");
        AgregarModDebuff(mods, "AP por turno", -efecto.reduccionAPPorTurno);
        AgregarModDebuff(mods, "Resistencias reducidas", efecto.reduccionResistencias, "T");
        AgregarModDebuff(mods, "Condenado", efecto.stacksCondenado, "T");
        AgregarModDebuff(mods, "Ignora armadura", efecto.ignorarArmaduraPlano);
        AgregarModDebuff(mods, "Robo vida", efecto.roboVidaPorcentaje, "%");
        AgregarModDebuff(mods, "Empuje", efecto.empujeCasillas);
        AgregarModDebuff(mods, "Jalón", efecto.jalonCasillas);

        return string.Join(", ", mods);
    }

    private static void AgregarModDebuff(List<string> mods, string etiqueta, int valor, string sufijo = "")
    {
        if (valor == 0)
        {
            return;
        }

        string valorTexto = valor > 0 ? $"+{valor}" : valor.ToString();
        mods.Add($"{Traducir(etiqueta)} {valorTexto}{sufijo}");
    }

    private static string NombreTipoTS(int tipoTS)
    {
        switch (tipoTS)
        {
            case 2: return "Reflejos";
            case 3: return "Mental";
            case 1:
            default:
                return "Fortaleza";
        }
    }

    private static void AgregarHabilidad(List<string> lineas, HashSet<string> dedupe, Habilidad habilidad)
    {
        if (habilidad == null)
        {
            return;
        }

        string nombre = ObtenerNombreHabilidad(habilidad);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return;
        }

        if (!dedupe.Add(nombre))
        {
            return;
        }

        // El titulo de la descripcion de la habilidad puede traer un icono <sprite> propio: aqui va solo el nombre.
        nombre = Regex.Replace(nombre, @"\s*<sprite[^>]*>", string.Empty, RegexOptions.IgnoreCase).Trim();
        lineas.Add($"<b>{Traducir("Agrega habilidad: ")}</b>{Traducir(nombre)}");
    }

    private static string ObtenerNombreHabilidad(Habilidad habilidad)
    {
        string tituloDescripcion = ObtenerTituloDescripcionHabilidad(habilidad);
        if (!string.IsNullOrWhiteSpace(tituloDescripcion))
        {
            return tituloDescripcion;
        }

        if (!string.IsNullOrWhiteSpace(habilidad.nombre))
        {
            return habilidad.nombre;
        }

        string tipo = habilidad.GetType().Name;
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return string.Empty;
        }

        if (tipo.StartsWith("REPRESENTACION"))
        {
            tipo = tipo.Substring("REPRESENTACION".Length);
        }

        StringBuilder sb = new StringBuilder(tipo.Length + 8);
        for (int i = 0; i < tipo.Length; i++)
        {
            char c = tipo[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(tipo[i - 1]))
            {
                sb.Append(' ');
            }
            sb.Append(c);
        }

        return sb.ToString();
    }

    private static string ObtenerTituloDescripcionHabilidad(Habilidad habilidad)
    {
        string descripcion = habilidad.txtDescripcion;
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            try
            {
                habilidad.ActualizarDescripcion();
                descripcion = habilidad.txtDescripcion;
            }
            catch
            {
                return string.Empty;
            }
        }

        if (string.IsNullOrWhiteSpace(descripcion))
        {
            return string.Empty;
        }

        int inicioTitulo = descripcion.IndexOf("<b>");
        if (inicioTitulo < 0)
        {
            return string.Empty;
        }

        inicioTitulo += 3;
        int finTitulo = descripcion.IndexOf("</b>", inicioTitulo);
        if (finTitulo <= inicioTitulo)
        {
            return string.Empty;
        }

        return descripcion.Substring(inicioTitulo, finTitulo - inicioTitulo).Trim();
    }

    private static string Traducir(string txt)
    {
        if (string.IsNullOrEmpty(txt))
        {
            return string.Empty;
        }

        // Alabardero: textos inline en 4 idiomas (no tienen clave en TRADU).
        if (txt == "Alabardero") { return BitacoraTextos.NombreClase(7); }
        if (txt == "Alabarda") { return BitacoraTextos.T("Alabarda", "Halberd", "Alabarda", "长戟"); }
        if (txt == "Brigantina") { return BitacoraTextos.T("Brigantina", "Brigandine", "Brigantina", "布面甲"); }
        if (txt == "Probabilidad de crítico: ") { return BitacoraTextos.T("Probabilidad de crítico: ", "Crit Chance: ", "Chance de crítico: ", "暴击率："); }
        if (txt == "Probabilidad de crítico") { return BitacoraTextos.T("Probabilidad de crítico", "Crit Chance", "Chance de crítico", "暴击率"); }

        if (TRADU.i == null)
        {
            return txt;
        }

        string traducido = TRADU.i.Traducir(txt);
        if (TRADU.i.nIdioma == 1 && traducido == txt && txt == "Defensa") { return "Defesa"; }
        if (TRADU.i.nIdioma == 1 && traducido == txt && txt == "TS Mental") { return "TR Mental"; }
        if (TRADU.i.nIdioma == 2 && traducido == txt)
        {
            if (txt == "Tipo de item: ") { return "Item type: "; }
            if (txt == "Arma") { return "Weapon"; }
            if (txt == "Armadura") { return "Armor"; }
            if (txt == "Accesorio") { return "Accessory"; }
            if (txt == "Consumible") { return "Consumable"; }
            if (txt == "Mandoble") { return "Greatsword"; }
            if (txt == "Guantelete") { return "Gauntlet"; }
            if (txt == "Baculo") { return "Staff"; }
            if (txt == "Báculo") { return "Staff"; }
            if (txt == "Arco") { return "Bow"; }
            if (txt == "Estoque") { return "Estoc"; }
            if (txt == "Espada Corta") { return "Short Sword"; }
            if (txt == "Coraza") { return "Cuirass"; }
            if (txt == "Gambeson") { return "Gambeson"; }
            if (txt == "Vestidura") { return "Vestment"; }
            if (txt == "Caballero") { return "Knight"; }
            if (txt == "Explorador") { return "Explorer"; }
            if (txt == "Purificadora") { return "Purifier"; }
            if (txt == "Acechador") { return "Stalker"; }
            if (txt == "Canalizador") { return "Channeler"; }
            if (txt == "Duelista") { return "Duelist"; }
            if (txt == "Rareza: ") { return "Rarity: "; }
            if (txt == "Común") { return "Common"; }
            if (txt == "Infrecuente") { return "Uncommon"; }
            if (txt == "Raro") { return "Rare"; }
            if (txt == "Épico") { return "Epic"; }
            if (txt == "Legendario") { return "Legendary"; }
            if (txt == "Artefacto") { return "Artifact"; }
            if (txt == "Desconocida") { return "Unknown"; }
            if (txt == "Barrera inicial: ") { return "Starting Barrier: "; }
            if (txt == "Evasión inicial: ") { return "Starting Evasion: "; }
            if (txt == "Cura: ") { return "Heals: "; }
            if (txt == "Remueve debuffs") { return "Removes debuffs"; }
            if (txt == "Remueve buffs") { return "Removes buffs"; }
            if (txt == "Limpia estados negativos") { return "Cleanses negative states"; }
            if (txt == "Regeneración vida (directo): ") { return "Life Regeneration (direct): "; }
            if (txt == "Regeneración armadura (directo): ") { return "Armor Regeneration (direct): "; }
            if (txt == "Evasión (directo): ") { return "Evasion (direct): "; }
            if (txt == "Aplica buff: ") { return "Applies buff: "; }
            if (txt == "Efecto de consumible") { return "Consumable Effect"; }
            if (txt == "combate") { return "combat"; }
            if (txt == "HP Max") { return "Max HP"; }
            if (txt == "Bonus daño fuego: ") { return "Bonus Fire Damage: "; }
            if (txt == "Bonus daño hielo: ") { return "Bonus Ice Damage: "; }
            if (txt == "Bonus daño rayo: ") { return "Bonus Lightning Damage: "; }
            if (txt == "Bonus daño ácido: ") { return "Bonus Acid Damage: "; }
            if (txt == "Bonus daño arcano: ") { return "Bonus Arcane Damage: "; }
            if (txt == "Bonus daño necro: ") { return "Bonus Necrotic Damage: "; }
            if (txt == "Bonus daño divino: ") { return "Bonus Divine Damage: "; }
            if (txt == "Regeneración vida: ") { return "Life Regeneration: "; }
            if (txt == "Regeneración armadura: ") { return "Armor Regeneration: "; }
            if (txt == "Reducción daño recibido: ") { return "Damage Reduction: "; }
            if (txt == "Reducción daño crítico recibido: ") { return "Critical Damage Reduction: "; }
            if (txt == "Resistencia estados: ") { return "Status Resistance: "; }
            if (txt == "Espinas daño plano: ") { return "Thorns Flat Damage: "; }
            if (txt == "Espinas daño %: ") { return "Thorns Damage %: "; }
            if (txt == "Ataque: ") { return "Attack: "; }
            if (txt == "Crit dado: ") { return "Critical Die: "; }
            if (txt == "Daño Crítico %: ") { return "Critical Damage %: "; }
            if (txt == "Penetración armadura: ") { return "Armor Penetration: "; }
            if (txt == "Debuff por impacto: ") { return "On-hit debuff: "; }
            if (txt == "Debuff de impacto") { return "On-hit Debuff"; }
            if (txt == "Duración: ") { return "Duration: "; }
            if (txt == "Afecta: ") { return "Affects: "; }
            if (txt == "Defensa") { return "Defense"; }
            if (txt == "TS Mental") { return "Mental Save"; }
            if (txt == "Daño %") { return "Damage %"; }
            if (txt == "Daño Crítico %") { return "Critical Damage %"; }
            if (txt == "Crit dado") { return "Critical Die"; }
            if (txt == "TS") { return "Save"; }
            if (txt == "Res Fuego") { return "Fire Res"; }
            if (txt == "Res Hielo") { return "Ice Res"; }
            if (txt == "Res Rayo") { return "Lightning Res"; }
            if (txt == "Res Ácido") { return "Acid Res"; }
            if (txt == "Res Arcano") { return "Arcane Res"; }
            if (txt == "Res Necro") { return "Necrotic Res"; }
            if (txt == "Res Divino") { return "Divine Res"; }
            if (txt == "Sangrado") { return "Bleed"; }
            if (txt == "Ardiendo") { return "Burning"; }
            if (txt == "Congelado") { return "Frozen"; }
            if (txt == "Ácido") { return "Acid"; }
            if (txt == "Aturdido") { return "Stunned"; }
            if (txt == "AP por turno") { return "AP per turn"; }
            if (txt == "Resistencias reducidas") { return "Reduced Resistances"; }
            if (txt == "Condenado") { return "Condemned"; }
            if (txt == "Ignora armadura") { return "Ignores Armor"; }
            if (txt == "Robo vida") { return "Life Steal"; }
            if (txt == "Empuje") { return "Push"; }
            if (txt == "Jalón") { return "Pull"; }
            if (txt == "Valentía: " || txt == "Valentia: ") { return "Valour: "; }
            if (txt == "HP Máximo: ") { return "Max HP: "; }
            if (txt == "Resistencia Acido: ") { return "Acid Resistance: "; }
            if (txt == "Resistencia Necrótica: ") { return "Necrotic Resistance: "; }
        }

        return traducido;
    }
}
