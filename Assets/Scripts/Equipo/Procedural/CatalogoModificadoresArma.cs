using System;
using System.Collections.Generic;

// Definicion (orientada a datos) de un modificador procedural de arma.
// Los valores por tier viven en v1/v2/v3 (indice 0..3 = T1..T4). Los textos (nombre y descripcion)
// se guardan por idioma: 0 = espanol, 1 = ingles (tambien chino), 2 = portugues de Brasil.
public sealed class ModificadorArmaDefinicion
{
    public int id;
    public bool esNegativo;
    public int tierMinimo = 1;
    public bool deshabilitado;               // true = existe en el catalogo pero no se genera (mecanica pendiente)
    public bool esMejora;                    // rasgo "Mejora +N": lo sortea el generador aparte (no entra al pool normal)
    public Func<int, int, string> descripcionDinamica; // (tier, idioma) -> texto; si existe reemplaza al formato
    public string grupo;                     // accesorios: Auras, Atributos, Ofensivos, Defensivos, Estados y control, Raros y extraños, Utilidad
    public int grupoExclusivo;               // 0 = ninguno. 1 = daño elemental adicional (maximo uno por arma)
    public int[] clasesPermitidas;           // null = cualquier clase
    public int[] conflictos;                 // ids que no pueden convivir con este modificador
    public int[] v1;
    public int[] v2;
    public int[] v3;
    public string[] nombres = new string[3];        // "adjetivoM|adjetivoF|complemento"
    public string[] descripciones = new string[3];  // formato: {0}=v1 {1}=v2 {2}=v3 {3}=DC total (solo impactos con salvacion)
    public Action<EfectosArmaCompilados, int, int, int> compilar;
    public Action<EfectosArmaCompilados, int, int, int, string> compilarConTag;   // solo modificadores "contra tag"

    // true si la instancia debe llevar un tag elegido (ModArmaInstancia.tag).
    public bool RequiereTag { get { return compilarConTag != null; } }

    public int V1(int tier) { return Valor(v1, tier); }
    public int V2(int tier) { return Valor(v2, tier); }
    public int V3(int tier) { return Valor(v3, tier); }

    private static int Valor(int[] arr, int tier)
    {
        if (arr == null || arr.Length == 0) { return 0; }
        int i = Math.Max(0, Math.Min(arr.Length - 1, tier - 1));
        return arr[i];
    }

    public void Compilar(EfectosArmaCompilados fx, int tier, string tag = null)
    {
        if (fx == null) { return; }
        if (compilarConTag != null)
        {
            // Sin tag no hay efecto (instancia incompleta): se ignora en vez de aplicarse a todos.
            if (!string.IsNullOrEmpty(tag)) { compilarConTag(fx, V1(tier), V2(tier), V3(tier), tag); }
            return;
        }
        if (compilar != null)
        {
            compilar(fx, V1(tier), V2(tier), V3(tier));
        }
    }

    // {0}=v1 {1}=v2 {2}=v3 {3}=DC total {4}=nombre del tag (solo modificadores "contra tag") {5}=v1 en % de resistencia elemental (1 punto = 5%)
    public string Descripcion(int tier, int idioma, string tag = null)
    {
        if (descripcionDinamica != null) { return descripcionDinamica(tier, Math.Max(0, Math.Min(2, idioma))); }
        string fmt = descripciones[Math.Max(0, Math.Min(2, idioma))];
        if (string.IsNullOrEmpty(fmt)) { fmt = descripciones[0] ?? string.Empty; }
        else if (idioma == 1) { fmt = TextosEquipoZh.Z(fmt); }
        string nombreTag = TagsCombate.NombreMostrado(tag);
        if (RequiereTag && string.IsNullOrEmpty(nombreTag)) { nombreTag = "?"; }
        return string.Format(fmt, V1(tier), V2(tier), V3(tier), CatalogoModificadoresArma.DCBaseImpactos + V1(tier), nombreTag, V1(tier) * Unidad.PorcentajePorPuntoResistenciaElementalInt);
    }

    // idx 0 = adjetivo masculino, 1 = adjetivo femenino, 2 = complemento ("del Verdugo")
    public string Nombre(int parte, int idioma)
    {
        string raw = nombres[Math.Max(0, Math.Min(2, idioma))];
        if (string.IsNullOrEmpty(raw)) { raw = nombres[0] ?? string.Empty; }
        string[] partes = raw.Split('|');
        if (parte >= partes.Length) { parte = partes.Length - 1; }
        string elegido = partes[Math.Max(0, parte)];
        return idioma == 1 ? TextosEquipoZh.Z(elegido) : elegido;
    }

    public bool EsElegibleParaClases(IList<int> clasesArma)
    {
        if (clasesPermitidas == null || clasesPermitidas.Length == 0) { return true; }
        // Un arma sin clases explicitas (o con -1) la usa cualquiera, pero un modificador
        // restringido a ciertas clases solo se acepta si el arma es explicitamente de esas clases.
        if (clasesArma == null || clasesArma.Count == 0) { return false; }
        for (int i = 0; i < clasesArma.Count; i++)
        {
            for (int j = 0; j < clasesPermitidas.Length; j++)
            {
                if (clasesArma[i] == clasesPermitidas[j]) { return true; }
            }
        }
        return false;
    }
}

// Catalogo de modificadores de armas. Para ampliar: agregar una definicion con Add(...)
// (positivos) o RegistrarNegativo(...) (negativos). El generador, los nombres, el tooltip y el
// guardado funcionan a partir de este catalogo sin cambios adicionales.
public static partial class CatalogoModificadoresArma
{
    private static readonly List<ModificadorArmaDefinicion> positivosAccesorio = new List<ModificadorArmaDefinicion>();

    // Modificadores propios de accesorios (ids 3001+). Ver CatalogoModificadoresAccesorio.cs.
    public static IReadOnlyList<ModificadorArmaDefinicion> PositivosAccesorio { get { Asegurar(); return positivosAccesorio; }}

    // DC base de las tiradas de salvacion de los impactos de arma. Cada modificador suma su propio ajuste.
    public const int DCBaseImpactos = 12;

    private static readonly List<ModificadorArmaDefinicion> positivos = new List<ModificadorArmaDefinicion>();
    private static readonly List<ModificadorArmaDefinicion> negativos = new List<ModificadorArmaDefinicion>();
    private static readonly List<ModificadorArmaDefinicion> positivosArmadura = new List<ModificadorArmaDefinicion>();
    private static readonly Dictionary<int, ModificadorArmaDefinicion> porId = new Dictionary<int, ModificadorArmaDefinicion>();
    private static bool inicializado;

    public static IReadOnlyList<ModificadorArmaDefinicion> Positivos { get { Asegurar(); return positivos; } }
    public static IReadOnlyList<ModificadorArmaDefinicion> Negativos { get { Asegurar(); return negativos; } }

    // Modificadores propios de armaduras (el generador de armaduras los usara; el de armas no los ve).
    public static IReadOnlyList<ModificadorArmaDefinicion> PositivosArmadura { get { Asegurar(); return positivosArmadura; } }

    public static ModificadorArmaDefinicion Obtener(int id)
    {
        Asegurar();
        ModificadorArmaDefinicion def;
        return porId.TryGetValue(id, out def) ? def : null;
    }

    // Punto de extension para modificadores negativos leves (T1 invertido). Hoy el catalogo viene vacio.
    public static void RegistrarNegativo(ModificadorArmaDefinicion def)
    {
        Asegurar();
        if (def == null || porId.ContainsKey(def.id)) { return; }
        def.esNegativo = true;
        negativos.Add(def);
        porId[def.id] = def;
    }

    public static int IdiomaActual()
    {
        if (TRADU.i == null) { return 0; }
        int n = TRADU.i.nIdioma;
        if (n == 3) { return 2; }
        if (n == 2 || n == TRADU.IdiomaChinoSimplificado) { return 1; }
        return 0;
    }

    private static string T(string es, string en, string pt, string zh = null)
    {
        int idioma = IdiomaActual();
        return idioma == 1 ? TextosEquipoZh.Z(en, zh) : idioma == 2 ? pt : es;
    }

    private static void Asegurar()
    {
        if (inicializado) { return; }
        inicializado = true;
        Construir();
    }

    private static ModificadorArmaDefinicion Add(
        ModArmaId id, int tierMin, int[] v1, int[] v2, int[] v3,
        string nEs, string nEn, string nPt,
        string dEs, string dEn, string dPt,
        Action<EfectosArmaCompilados, int, int, int> compilar,
        int grupo = 0, int[] clases = null)
    {
        ModificadorArmaDefinicion def = new ModificadorArmaDefinicion
        {
            id = (int)id,
            tierMinimo = tierMin,
            v1 = v1,
            v2 = v2,
            v3 = v3,
            grupoExclusivo = grupo,
            clasesPermitidas = clases,
            compilar = compilar
        };
        def.nombres[0] = nEs; def.nombres[1] = nEn; def.nombres[2] = nPt;
        def.descripciones[0] = dEs; def.descripciones[1] = dEn; def.descripciones[2] = dPt;
        positivos.Add(def);
        porId[def.id] = def;
        return def;
    }

    // Efecto de impacto basado en el sistema existente DebuffImpactoArmaData.
    // tsTipo: 0 = sin salvacion, 1 = Fortaleza, 2 = Reflejos, 3 = Mental.
    private static DebuffImpactoArmaData Imp(string nombre, int probabilidad, int duracion, int tsTipo, int dc)
    {
        return new DebuffImpactoArmaData
        {
            activo = true,
            nombreDebuff = nombre,
            probabilidadAplicar = probabilidad,
            duracionRondas = Math.Max(1, duracion),
            requiereTiradaSalvacion = tsTipo > 0,
            tipoTiradaSalvacion = tsTipo,
            dificultadSalvacion = dc,
            aplicaATodosLosTiposDanio = true,
            renovarDuracionNoAcumulable = true
        };
    }

    private static ModificadorArmaDefinicion AddArmadura(
        ModArmaduraId id, int tierMin, int[] v1,
        string nEs, string nEn, string nPt,
        string dEs, string dEn, string dPt,
        Action<EfectosArmaCompilados, int, int, int> compilar,
        int[] v2 = null)
    {
        ModificadorArmaDefinicion def = new ModificadorArmaDefinicion
        {
            id = (int)id,
            tierMinimo = tierMin,
            v1 = v1,
            v2 = v2,
            compilar = compilar
        };
        def.nombres[0] = nEs; def.nombres[1] = nEn; def.nombres[2] = nPt;
        def.descripciones[0] = dEs; def.descripciones[1] = dEn; def.descripciones[2] = dPt;
        positivosArmadura.Add(def);
        porId[def.id] = def;
        return def;
    }

    private static void Construir()
    {
        // ---------------- Armaduras ----------------
        AddArmadura(ModArmaduraId.ResistenciaMagica, 1, new[] { 10, 15, 20, 25 },
            "Resguardado|Resguardada|del Resguardo Arcano", "Warded|Warded|of the Arcane Ward", "Resguardado|Resguardada|do Resguardo Arcano",
            "+{0}% Resistencia Mágica", "+{0}% Magic Resistance", "+{0}% Resistência Mágica",
            (fx, a, b, c) => fx.resistenciaMagicaPct += a);

        // Reduccion de daño recibido de atacantes con el tag elegido. v1 = % de reduccion.
        AddArmadura(ModArmaduraId.ReduccionContraTag, 1, new[] { 15, 20, 25, 30 },
            "Protector|Protectora|del Guardián", "Warding|Warding|of the Warden", "Protetor|Protetora|do Guardião",
            "Recibes un {0}% menos de daño de enemigos de tipo {4}", "Take {0}% less damage from enemies of type {4}", "Você recebe {0}% menos dano de inimigos do tipo {4}",
            null).compilarConTag = (fx, a, b, c, tag) => fx.reduccionContraTag.Add(new ReduccionContraTagFx { tag = tag, pct = a });

        ConstruirArmadurasProcedurales();
        ConstruirAccesoriosProcedurales();
        ConstruirMejoras();

        int[] T1a4 = { 1, 2, 3, 4 };
        int[] pct10 = { 10, 15, 20, 25 };
        int[] pct3 = { 3, 5, 7, 10 };
        int[] pct5 = { 5, 10, 15, 20 };
        int[] pct10b = { 10, 20, 30, 40 };
        int[] chance = { 20, 25, 30, 35 };
        int[] stacks = { 2, 4, 6, 8 };

        // ---------------- Estadisticas, daño y criticos ----------------
        Add(ModArmaId.Ataque, 1, T1a4, null, null,
            "Afinado|Afinada|de la Puntería", "Honed|Honed|of Aim", "Afinado|Afinada|da Pontaria",
            "+{0} Ataque", "+{0} Attack", "+{0} Ataque",
            (fx, a, b, c) => fx.ataque += a);

        Add(ModArmaId.DanioFisico, 1, pct10, null, null,
            "Brutal|Brutal|de la Brutalidad", "Brutal|Brutal|of Brutality", "Brutal|Brutal|da Brutalidade",
            "+{0}% daño físico", "+{0}% physical damage", "+{0}% dano físico",
            (fx, a, b, c) => fx.danioFisicoPct += a);

        Add(ModArmaId.RangoCritico, 1, T1a4, new[] { 5, 10, 15, 20 }, null, // v2 = % mostrado (1 dado = 5%)
            "Afilado|Afilada|del Filo Cruel", "Keen|Keen|of the Cruel Edge", "Afiado|Afiada|do Fio Cruel",
            "+{1}% probabilidad de crítico", "+{1}% crit chance", "+{1}% de chance de crítico",
            (fx, a, b, c) => fx.critDado += a);

        Add(ModArmaId.DanioCritico, 1, pct10b, null, null,
            "Despiadado|Despiadada|de la Crueldad", "Ruthless|Ruthless|of Cruelty", "Impiedoso|Impiedosa|da Crueldade",
            "+{0}% daño crítico", "+{0}% critical damage", "+{0}% dano crítico",
            (fx, a, b, c) => fx.critDanioPct += a);

        int[] caras = { 6, 8, 10, 12 };
        AddElemental(ModArmaId.ElemFuego, 4, caras,
            "Ardiente|Ardiente|de las Llamas", "Flaming|Flaming|of Flames", "Ardente|Ardente|das Chamas",
            "fuego", "fire", "fogo");
        AddElemental(ModArmaId.ElemHielo, 5, caras,
            "Gélido|Gélida|de la Escarcha", "Frozen|Frozen|of Frost", "Gélido|Gélida|da Geada",
            "hielo", "ice", "gelo");
        AddElemental(ModArmaId.ElemRayo, 6, caras,
            "Tormentoso|Tormentosa|del Trueno", "Storming|Storming|of Thunder", "Tempestuoso|Tempestuosa|do Trovão",
            "rayo", "lightning", "raio");
        AddElemental(ModArmaId.ElemAcido, 7, caras,
            "Cáustico|Cáustica|del Cáustico", "Caustic|Caustic|of Caustics", "Cáustico|Cáustica|do Cáustico",
            "ácido", "acid", "ácido");
        AddElemental(ModArmaId.ElemArcano, 8, caras,
            "Arcano|Arcana|de lo Arcano", "Arcane|Arcane|of Arcana", "Arcano|Arcana|do Arcano",
            "arcano", "arcane", "arcano");
        AddElemental(ModArmaId.ElemNecro, 9, caras,
            "Necrótico|Necrótica|de la Muerte", "Necrotic|Necrotic|of Death", "Necrótico|Necrótica|da Morte",
            "necrótico", "necrotic", "necrótico");
        AddElemental(ModArmaId.ElemDivino, 11, caras,
            "Sagrado|Sagrada|de la Luz", "Holy|Holy|of Light", "Sagrado|Sagrada|da Luz",
            "divino", "divine", "divino");

        Add(ModArmaId.PenetracionArmadura, 1, T1a4, null, null,
            "Perforante|Perforante|de la Perforación", "Piercing|Piercing|of Penetration", "Perfurante|Perfurante|da Perfuração",
            "Ignora {0} de Armadura", "Ignores {0} Armor", "Ignora {0} de Armadura",
            (fx, a, b, c) => fx.penetracion += a);

        Add(ModArmaId.Ruptura, 2, new[] { 0, 1, 2, 3 }, null, null,
            "Quebrantador|Quebrantadora|del Quebranto", "Sundering|Sundering|of Sundering", "Quebrador|Quebradora|do Quebranto",
            "+{0} deterioro adicional de Armadura al impactar", "+{0} additional Armor deterioration on hit", "+{0} deterioração adicional de Armadura ao acertar",
            (fx, a, b, c) => fx.ruptura += a);

        Add(ModArmaId.RoboVida, 1, pct5, null, null,
            "Vampírico|Vampírica|del Vampiro", "Vampiric|Vampiric|of the Leech", "Vampírico|Vampírica|do Vampiro",
            "Recuperas Vida equivalente al {0}% del daño efectivo que infliges", "Heal for {0}% of the damage you actually deal", "Recupera Vida equivalente a {0}% do dano efetivamente causado",
            (fx, a, b, c) => fx.roboVidaPct += a);

        Add(ModArmaId.CuracionAlMatar, 1, pct5, null, null,
            "Voraz|Voraz|del Festín", "Gluttonous|Gluttonous|of the Feast", "Voraz|Voraz|do Festim",
            "Al matar, recupera {0}% de la vida máxima", "On kill, restores {0}% of max HP", "Ao matar, recupera {0}% da vida máxima",
            (fx, a, b, c) => fx.curaAlMatarPct += a);

        // ---------------- Estados y condiciones ----------------
        Add(ModArmaId.Sangrado, 1, chance, stacks, null,
            "Sangriento|Sangrienta|de la Sangría", "Bleeding|Bleeding|of Bloodletting", "Sangrento|Sangrenta|da Sangria",
            "Al causar daño, tienes un {0}% de probabilidad de aplicar Sangrado +{1}", "Dealing damage has a {0}% chance to apply Bleed +{1}", "Ao causar dano, há {0}% de chance de aplicar Sangramento +{1}",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp("Sangrado", a, 1, 0, 0);
                d.stacksSangrado = b;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.Veneno, 1, chance, stacks, null,
            "Venenoso|Venenosa|de la Víbora", "Venomous|Venomous|of the Viper", "Venenoso|Venenosa|da Víbora",
            "Al causar daño, tienes un {0}% de probabilidad de aplicar Veneno +{1}", "Dealing damage has a {0}% chance to apply Poison +{1}", "Ao causar dano, há {0}% de chance de aplicar Veneno +{1}",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp("Veneno", a, 1, 0, 0);
                d.stacksVeneno = b;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.CazadorAfligidos, 1, pct5, null, null,
            "Oportunista|Oportunista|del Carroñero", "Opportunist|Opportunist|of the Scavenger", "Oportunista|Oportunista|do Necrófago",
            "+{0}% daño contra objetivos con algún estado negativo", "+{0}% damage against targets with any negative status", "+{0}% de dano contra alvos com algum estado negativo",
            (fx, a, b, c) => fx.cazadorAfligidosPct += a);

        Add(ModArmaId.ExplotacionDebilidades, 1, pct3, null, null,
            "Perspicaz|Perspicaz|del Estratega", "Cunning|Cunning|of the Tactician", "Perspicaz|Perspicaz|do Estrategista",
            "+{0}% daño por cada estado negativo distinto del objetivo", "+{0}% damage per distinct negative status on the target", "+{0}% de dano por cada estado negativo distinto do alvo",
            (fx, a, b, c) => fx.explotacionPct += a);

        Add(ModArmaId.Ejecucion, 1, pct3, null, null,
            "Ejecutor|Ejecutora|del Verdugo", "Executing|Executing|of the Executioner", "Executor|Executora|do Carrasco",
            "+{0}% daño por cada 25% de vida máxima que le falte al objetivo", "+{0}% damage for each full 25% of max HP the target is missing", "+{0}% de dano por cada 25% de vida máxima que falte ao alvo",
            (fx, a, b, c) => fx.ejecucionPct += a);

        Add(ModArmaId.PrimerGolpe, 1, pct10, null, null,
            "Sorpresivo|Sorpresiva|de la Sorpresa", "Ambushing|Ambushing|of Surprise", "Surpreendente|Surpreendente|da Surpresa",
            "+{0}% daño contra enemigos con la vida completa", "+{0}% damage against enemies at full HP", "+{0}% de dano contra inimigos com a vida cheia",
            (fx, a, b, c) => fx.primerGolpePct += a);

        Add(ModArmaId.GolpeInicial, 1, new[] { 20, 30, 40, 50 }, null, null,
            "Impetuoso|Impetuosa|del Ímpetu", "Impetuous|Impetuous|of Impetus", "Impetuoso|Impetuosa|do Ímpeto",
            "+{0}% daño en el primer ataque de cada combate", "+{0}% damage on the first attack of each combat", "+{0}% de dano no primeiro ataque de cada combate",
            (fx, a, b, c) => fx.golpeInicialPct += a);

        Add(ModArmaId.Venganza, 1, pct10, null, null,
            "Vengativo|Vengativa|de la Venganza", "Vengeful|Vengeful|of Vengeance", "Vingativo|Vingativa|da Vingança",
            "Tras recibir daño, el siguiente ataque inflige +{0}% daño (no acumulable)", "After taking damage, the next attack deals +{0}% damage (does not stack)", "Após receber dano, o próximo ataque causa +{0}% de dano (não acumulável)",
            (fx, a, b, c) => fx.venganzaPct += a);

        Add(ModArmaId.FuriaHerido, 1, pct3, null, null,
            "Furioso|Furiosa|de la Furia", "Furious|Furious|of Fury", "Furioso|Furiosa|da Fúria",
            "+{0}% daño por cada 25% de vida máxima que te falte", "+{0}% damage for each full 25% of your max HP you are missing", "+{0}% de dano por cada 25% de vida máxima que falte a você",
            (fx, a, b, c) => fx.furiaPct += a);

        Add(ModArmaId.RemateCritico, 1, T1a4, null, null,
            "Rematador|Rematadora|del Remate", "Finishing|Finishing|of Finality", "Finalizador|Finalizadora|do Remate",
            "Crítico contra un enemigo Herido: +{0} dado(s) de daño crítico (d6)", "Critical hit against a Wounded enemy: +{0} critical damage die/dice (d6)", "Crítico contra um inimigo Ferido: +{0} dado(s) de dano crítico (d6)",
            (fx, a, b, c) => fx.remateCriticoDados += a);

        // ---------------- Combate tactico ----------------
        Add(ModArmaId.GolpePreciso, 2, new[] { 0, 1, 2, 3 }, null, null,
            "Preciso|Precisa|de la Precisión", "Precise|Precise|of Precision", "Preciso|Precisa|da Precisão",
            "+{0} deterioro adicional de Defensa al impactar", "+{0} additional Defense deterioration on hit", "+{0} deterioração adicional de Defesa ao acertar",
            (fx, a, b, c) => fx.golpePreciso += a);

        Add(ModArmaId.AtaqueEsforzado, 1, pct10b, null, null,
            "Esforzado|Esforzada|del Esfuerzo", "Exerting|Exerting|of Effort", "Esforçado|Esforçada|do Esforço",
            "+{0}% daño al usar Esfuerzo para atacar", "+{0}% damage when using Effort to attack", "+{0}% de dano ao usar Esforço para atacar",
            (fx, a, b, c) => fx.esforzadoPct += a);

        Add(ModArmaId.GolpeCertero, 1, pct10, null, null,
            "Certero|Certera|de la Certeza", "Unerring|Unerring|of Certainty", "Certeiro|Certeira|da Certeza",
            "+{0}% daño contra enemigos con la Defensa reducida", "+{0}% damage against enemies with reduced Defense", "+{0}% de dano contra inimigos com a Defesa reduzida",
            (fx, a, b, c) => fx.certeroPct += a);

        Add(ModArmaId.Contraataque, 1, pct10b, null, null,
            "Replicante|Replicante|de la Réplica", "Retaliating|Retaliating|of Retaliation", "Replicante|Replicante|da Réplica",
            "+{0}% daño en contraataques", "+{0}% damage on counterattacks", "+{0}% de dano em contra-ataques",
            (fx, a, b, c) => fx.contraataquePct += a,
            0, new[] { 1, 6, 7 }); // Caballero, Duelista y Alabardero (reaccion de Zona de control)

        Add(ModArmaId.PrecisionBajoPresion, 1, T1a4, null, null,
            "Sereno|Serena|de la Serenidad", "Composed|Composed|of Composure", "Sereno|Serena|da Serenidade",
            "+{0} Ataque al usar Esfuerzo", "+{0} Attack when using Effort", "+{0} Ataque ao usar Esforço",
            (fx, a, b, c) => fx.precisionPresionAtaque += a);

        Add(ModArmaId.GolpeDebilitante, 1, chance, null, null,
            "Debilitante|Debilitante|de la Flaqueza", "Weakening|Weakening|of Weakness", "Debilitante|Debilitante|da Fraqueza",
            "Al causar daño, tienes un {0}% de probabilidad de reducir el Ataque del objetivo en 2 durante 1 turno", "Dealing damage has a {0}% chance to reduce the target's Attack by 2 for 1 turn", "Ao causar dano, há {0}% de chance de reduzir o Ataque do alvo em 2 por 1 turno",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Debilitado", "Weakened", "Enfraquecido"), a, 1, 0, 0);
                d.modAtaque = -2;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.CazadorElites, 1, pct10b, null, null,
            "Matagigantes|Matagigantes|del Matagigantes", "Giantslaying|Giantslaying|of the Giant-Slayer", "Mata-gigantes|Mata-gigantes|do Mata-gigantes",
            "+{0}% daño crítico contra élites y jefes", "+{0}% critical damage against elites and bosses", "+{0}% de dano crítico contra elites e chefes",
            (fx, a, b, c) => fx.cazadorElitesCritPct += a);

        Add(ModArmaId.GolpeRevitalizante, 1, T1a4, null, null,
            "Revitalizante|Revitalizante|del Vigor", "Invigorating|Invigorating|of Vigor", "Revitalizante|Revitalizante|do Vigor",
            "Al matar, recupera {0} PA (sin superar el máximo)", "On kill, restores {0} AP (up to the maximum)", "Ao matar, recupera {0} PA (sem superar o máximo)",
            (fx, a, b, c) => fx.revitalizantePA += a);

        Add(ModArmaId.ImpulsoAsesino, 1, pct10b, null, null,
            "Asesino|Asesina|del Instinto Asesino", "Murderous|Murderous|of Bloodlust", "Assassino|Assassina|do Instinto Assassino",
            "Tras matar, el siguiente ataque inflige +{0}% daño (no acumulable)", "After a kill, the next attack deals +{0}% damage (does not stack)", "Após matar, o próximo ataque causa +{0}% de dano (não acumulável)",
            (fx, a, b, c) => fx.impulsoPct += a);

        Add(ModArmaId.GolpeDebilitanteSalvaciones, 1, chance, T1a4, null,
            "Desmoralizante|Desmoralizante|de la Desmoralización", "Demoralizing|Demoralizing|of Demoralization", "Desmoralizante|Desmoralizante|da Desmoralização",
            "{0}% de probabilidad de reducir en {1} los Reflejos, la Fortaleza y la salvación Mental del objetivo durante 1 turno. No se acumula", "{0}% chance to reduce the target's Reflex, Fortitude and Mental saves by {1} for 1 turn. Does not stack", "{0}% de chance de reduzir em {1} as salvaguardas de Reflexos, Fortitude e Mental do alvo por 1 turno. Não acumula",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Salvaciones reducidas", "Saves reduced", "Salvaguardas reduzidas"), a, 1, 0, 0);
                d.modTSReflejos = -b;
                d.modTSFortaleza = -b;
                d.modTSMental = -b;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.CastigoBlindaje, 1, pct3, null, null,
            "Rompecoraza|Rompecoraza|del Rompecoraza", "Armorbane|Armorbane|of the Armorbreaker", "Quebra-armadura|Quebra-armadura|do Quebra-armadura",
            "+{0}% daño físico por cada punto de Armadura actual del enemigo", "+{0}% physical damage per point of the enemy's current Armor", "+{0}% de dano físico por cada ponto de Armadura atual do inimigo",
            (fx, a, b, c) => fx.castigoBlindajePct += a);

        // Bonus contra un tag: v1 = Ataque (estadistica de ataque, no un ataque extra), v2 = % de daño.
        // Ambos aplican solo si el objetivo tiene el tag elegido (ver ModificadoresArmaUnidad).
        Add(ModArmaId.DanioContraTag, 1, new[] { 1, 1, 2, 2 }, new[] { 10, 15, 20, 25 }, null,
            "Rastreador|Rastreadora|del Rastreador", "Tracking|Tracking|of the Tracker", "Rastreador|Rastreadora|do Rastreador",
            "+{0} al Ataque y +{1}% de daño contra enemigos de tipo {4}", "+{0} Attack and +{1}% damage against enemies of type {4}", "+{0} de Ataque e +{1}% de dano contra inimigos do tipo {4}",
            null).compilarConTag = (fx, a, b, c, tag) => fx.bonusContraTag.Add(new BonusContraTagFx { tag = tag, ataque = a, danioPct = b });

        // ---------------- Impactos con tirada de salvacion ----------------
        // v1 = ajuste a la DC base. La salvacion se realiza en cada impacto que causa daño.
        Add(ModArmaId.ImpactoContundente, 1, T1a4, null, null,
            "Contundente|Contundente|del Embate", "Crushing|Crushing|of the Onslaught", "Contundente|Contundente|do Embate",
            "Al impactar, si el objetivo falla la TS de Fortaleza (CD {3}), retrocede 1 casilla", "On hit, push the target back 1 tile if it fails a Fortitude save (DC {3})", "Ao acertar, empurra o alvo 1 casa se ele falhar no teste de Fortitude (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Empujado", "Pushed", "Empurrado"), 100, 1, 1, DCBaseImpactos + a);
                d.empujeCasillas = 1;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.ImpactoDesestabilizador, 1, T1a4, null, null,
            "Desestabilizador|Desestabilizadora|del Desequilibrio", "Destabilizing|Destabilizing|of Imbalance", "Desestabilizador|Desestabilizadora|do Desequilíbrio",
            "Al impactar, si el objetivo falla la TS de Fortaleza (CD {3}), pierde 1 PA", "On hit, the target loses 1 AP if it fails a Fortitude save (DC {3})", "Ao acertar, o alvo perde 1 PA se falhar no teste de Fortitude (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Desestabilizado", "Destabilized", "Desestabilizado"), 100, 1, 1, DCBaseImpactos + a);
                d.reduccionAPPorTurno = 1;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.ImpactoDesorientador, 1, T1a4, null, null,
            "Desorientador|Desorientadora|del Desconcierto", "Disorienting|Disorienting|of Bewilderment", "Desorientador|Desorientadora|do Desconcerto",
            "Al impactar, si el objetivo falla la TS Mental (CD {3}), pierde 2 de Ataque durante 1 turno", "On hit, the target loses 2 Attack for 1 turn if it fails a Mental save (DC {3})", "Ao acertar, o alvo perde 2 de Ataque por 1 turno se falhar no teste Mental (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Desorientado", "Disoriented", "Desorientado"), 100, 1, 3, DCBaseImpactos + a);
                d.modAtaque = -2;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.ImpactoParalizante, 1, new[] { -3, -2, -1, 0 }, null, null,
            "Paralizante|Paralizante|de la Parálisis", "Paralyzing|Paralyzing|of Paralysis", "Paralisante|Paralisante|da Paralisia",
            "Al impactar, si el objetivo falla la TS de Fortaleza (CD {3}), pierde su próximo turno", "On hit, the target skips its next turn if it fails a Fortitude save (DC {3})", "Ao acertar, o alvo perde o próximo turno se falhar no teste de Fortitude (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Paralizado", "Paralyzed", "Paralisado"), 100, 1, 1, DCBaseImpactos + a);
                d.stacksAturdido = 1; // reutiliza Aturdido: pierde todo su siguiente turno
                fx.impactos.Add(d);
            });

        Add(ModArmaId.GolpeExpuesto, 1, T1a4, new[] { 1, 1, 2, 2 }, null,
            "Revelador|Reveladora|de la Grieta", "Exposing|Exposing|of the Gap", "Revelador|Reveladora|da Fenda",
            "Al impactar, si el objetivo falla la TS de Reflejos (CD {3}), pierde {1} de Defensa durante 1 turno", "On hit, the target loses {1} Defense for 1 turn if it fails a Reflex save (DC {3})", "Ao acertar, o alvo perde {1} de Defesa por 1 turno se falhar no teste de Reflexos (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Expuesto", "Exposed", "Exposto"), 100, 1, 2, DCBaseImpactos + a);
                d.modDefensa = -b;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.ImpactoPerturbador, 1, new[] { 0, 0, 0, 0 }, T1a4, new[] { 1, 1, 2, 2 },
            "Perturbador|Perturbadora|del Desasosiego", "Unsettling|Unsettling|of Unrest", "Perturbador|Perturbadora|da Inquietação",
            "Al impactar, si el objetivo falla la TS Mental (CD {3}), pierde {1} de TS Mental y {2} PA durante 1 turno", "On hit, the target loses {1} to Mental saves and {2} AP for 1 turn if it fails a Mental save (DC {3})", "Ao acertar, se o alvo falhar no teste Mental (CD {3}), perde {1} na salvaguarda Mental e {2} PA por 1 turno",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Perturbado", "Unsettled", "Perturbado"), 100, 1, 3, DCBaseImpactos + a);
                d.modTSMental = -b;
                d.reduccionAPPorTurno = c;
                fx.impactos.Add(d);
            });

        Add(ModArmaId.ImpactoCorrosivo, 1, new[] { 0, 0, 0, 0 }, T1a4, null,
            "Corrosivo|Corrosiva|de la Corrosión", "Corroding|Corroding|of Corrosion", "Corrosivo|Corrosiva|da Corrosão",
            "Al impactar, si el objetivo falla la TS de Fortaleza (CD {3}), pierde {1} de Armadura efectiva durante 1 turno", "On hit, the target loses {1} effective Armor for 1 turn if it fails a Fortitude save (DC {3})", "Ao acertar, o alvo perde {1} de Armadura efetiva por 1 turno se falhar no teste de Fortitude (CD {3})",
            (fx, a, b, c) =>
            {
                DebuffImpactoArmaData d = Imp(T("Corroído", "Corroded", "Corroído"), 100, 1, 1, DCBaseImpactos + a);
                d.modArmadura = -b;
                fx.impactos.Add(d);
            });
    }

    // ---------------- Rasgo de Mejora (+1/+2/+3) ----------------
    // La Mejora ocupa espacio de presupuesto como un modificador: +1 = tier 2, +2 = tier 3, +3 = tier 4.
    // Armas: +N Ataque y +5N% de daño (ver AdministradorEscenas: lo aplica el nivelMejora del arma al iniciar el combate).
    // Armaduras (mismo patron que las armaduras +1/+2/+3 hechas a mano): +1 = +2 Armadura; +2 = +3 Armadura y +1 Defensa; +3 = +5 Armadura y +1 Defensa.
    public static int ArmaduraPorMejora(int nivel) { return nivel <= 0 ? 0 : nivel == 1 ? 2 : nivel == 2 ? 3 : 5; }
    public static int DefensaPorMejora(int nivel) { return nivel >= 2 ? 1 : 0; }

    public static string TextoMejora(bool armadura, int nivel, int idioma)
    {
        nivel = Math.Max(1, Math.Min(3, nivel));
        if (!armadura)
        {
            int dano = 5 * nivel;
            if (idioma == 1 && TextosEquipoZh.EsChino) { return "强化 +" + nivel + "：+" + nivel + " 攻击，伤害 +" + dano + "%。"; }
            return idioma == 1 ? "Upgrade +" + nivel + ": +" + nivel + " Attack and +" + dano + "% damage."
                 : idioma == 2 ? "Melhoria +" + nivel + ": +" + nivel + " de Ataque e +" + dano + "% de dano."
                 : "Mejora +" + nivel + ": +" + nivel + " de Ataque y +" + dano + "% de daño.";
        }

        int arm = ArmaduraPorMejora(nivel), def = DefensaPorMejora(nivel);
        string es = "Mejora +" + nivel + ": +" + arm + " de Armadura" + (def > 0 ? " y +" + def + " de Defensa" : "") + ".";
        string en = "Upgrade +" + nivel + ": +" + arm + " Armor" + (def > 0 ? " and +" + def + " Defense" : "") + ".";
        string pt = "Melhoria +" + nivel + ": +" + arm + " de Armadura" + (def > 0 ? " e +" + def + " de Defesa" : "") + ".";
        if (idioma == 1 && TextosEquipoZh.EsChino) { return "强化 +" + nivel + "：+" + arm + " 护甲" + (def > 0 ? "，+" + def + " 防御" : "") + "。"; }
        return idioma == 1 ? en : idioma == 2 ? pt : es;
    }

    private static void ConstruirMejoras()
    {
        ModificadorArmaDefinicion arma = new ModificadorArmaDefinicion
        {
            id = (int)ModArmaId.Mejora, tierMinimo = 2, esMejora = true, v1 = new[] { 0, 1, 2, 3 },
            compilar = (fx, a, b, c) => fx.mejoraNivel = a
        };
        arma.nombres[0] = "||Mejora"; arma.nombres[1] = "||Upgrade"; arma.nombres[2] = "||Melhoria";
        arma.descripciones[0] = "Mejora"; arma.descripciones[1] = "Upgrade"; arma.descripciones[2] = "Melhoria";
        arma.descripcionDinamica = (tier, idioma) => TextoMejora(false, tier - 1, idioma);
        porId[arma.id] = arma;

        ModificadorArmaDefinicion armadura = new ModificadorArmaDefinicion
        {
            id = (int)ModArmaduraId.Mejora, tierMinimo = 2, esMejora = true, v1 = new[] { 0, 1, 2, 3 }, v2 = new[] { 0, 2, 3, 5 }, v3 = new[] { 0, 0, 1, 1 },
            compilar = (fx, a, b, c) => { fx.mejoraNivel = a; fx.armaduraPlana += b; fx.defensaPlana += c; }
        };
        armadura.nombres[0] = "||Mejora"; armadura.nombres[1] = "||Upgrade"; armadura.nombres[2] = "||Melhoria";
        armadura.descripciones[0] = "Mejora"; armadura.descripciones[1] = "Upgrade"; armadura.descripciones[2] = "Melhoria";
        armadura.descripcionDinamica = (tier, idioma) => TextoMejora(true, tier - 1, idioma);
        porId[armadura.id] = armadura;
    }

    // ---------------- Armaduras procedurales ----------------
    // Valores T1/T2/T3/T4 segun el diseño. Los que modifican estadisticas del item (Armadura, Defensa, TS, resistencias,
    // regeneracion de Vida, resistencia a estados y RM) se vuelcan una vez sobre el item al generarlo; el resto se resuelve
    // en combate (ModificadoresArmaduraUnidad). Ver GeneradorArmadurasProcedurales.AplicarAArmadura.
    private static void ConstruirArmadurasProcedurales()
    {
        int[] pct10 = { 10, 15, 20, 25 };
        int[] T1a4 = { 1, 2, 3, 4 };

        AddArmadura(ModArmaduraId.ProteccionReforzada, 1, new[] { 1, 3, 5, 7 },
            "Reforzado|Reforzada|del Refuerzo", "Reinforced|Reinforced|of Reinforcement", "Reforçado|Reforçada|do Reforço",
            "+{0} Armadura", "+{0} Armor", "+{0} Armadura",
            (fx, a, b, c) => fx.armaduraPlana += a);

        AddArmadura(ModArmaduraId.DefensaReforzada, 1, T1a4,
            "Vigilante|Vigilante|de la Vigilancia", "Vigilant|Vigilant|of Vigilance", "Vigilante|Vigilante|da Vigilância",
            "+{0} Defensa", "+{0} Defense", "+{0} Defesa",
            (fx, a, b, c) => fx.defensaPlana += a);

        AddArmadura(ModArmaduraId.ResistenciaDeterioro, 1, new[] { 25, 30, 35, 40 },
            "Templado|Templada|del Temple", "Tempered|Tempered|of Tempering", "Temperado|Temperada|da Têmpera",
            "{0}% de probabilidad de evitar cada deterioro de Armadura", "{0}% chance to avoid each Armor deterioration", "{0}% de chance de evitar cada deterioração de Armadura",
            (fx, a, b, c) => fx.evitarDeterioroPct += a);

        AddArmadura(ModArmaduraId.RegeneracionArmadura, 1, T1a4,
            "Autorreparador|Autorreparadora|de la Reparación", "Self-mending|Self-mending|of Mending", "Autorreparador|Autorreparadora|do Reparo",
            "Recupera {0} de Armadura cada 3 turnos", "Restores {0} Armor every 3 turns", "Recupera {0} de Armadura a cada 3 turnos",
            (fx, a, b, c) => fx.regenArmaduraCada3Turnos += a);

        AddArmadura(ModArmaduraId.ResistenciaFisica, 1, new[] { 5, 10, 15, 20 },
            "Blindado|Blindada|del Blindaje", "Plated|Plated|of Plating", "Blindado|Blindada|da Blindagem",
            "−{0}% de daño Cortante, Perforante y Contundente recibido", "−{0}% Slashing, Piercing and Bludgeoning damage taken", "−{0}% de dano Cortante, Perfurante e Contundente recebido",
            (fx, a, b, c) => fx.resFisicaPct += a);

        int[] resDirecta = { 2, 4, 6, 8 };
        AddResElemental(ModArmaduraId.ResElemFuego, 4, resDirecta,
            "Ignífugo|Ignífuga|de la Ceniza", "Fireproof|Fireproof|of Ash", "Ignífugo|Ignífuga|da Cinza",
            "fuego", "fire", "fogo");
        AddResElemental(ModArmaduraId.ResElemHielo, 5, resDirecta,
            "Aislante|Aislante|del Abrigo", "Insulated|Insulated|of Warmth", "Isolante|Isolante|do Abrigo",
            "hielo", "ice", "gelo");
        AddResElemental(ModArmaduraId.ResElemRayo, 6, resDirecta,
            "Aterrado|Aterrada|de la Tierra Firme", "Grounded|Grounded|of the Earth", "Aterrado|Aterrada|do Aterramento",
            "rayo", "lightning", "raio");
        AddResElemental(ModArmaduraId.ResElemAcido, 7, resDirecta,
            "Inerte|Inerte|de la Inercia", "Inert|Inert|of Inertness", "Inerte|Inerte|da Inércia",
            "ácido", "acid", "ácido");
        AddResElemental(ModArmaduraId.ResElemArcano, 8, resDirecta,
            "Disipador|Disipadora|de la Disipación", "Dispelling|Dispelling|of Dispersal", "Dissipador|Dissipadora|da Dissipação",
            "arcano", "arcane", "arcano");
        AddResElemental(ModArmaduraId.ResElemNecro, 9, resDirecta,
            "Consagrado|Consagrada|de la Vida", "Hallowed|Hallowed|of Life", "Consagrado|Consagrada|da Vida",
            "necrótico", "necrotic", "necrótico");
        AddResElemental(ModArmaduraId.ResElemDivino, 11, resDirecta,
            "Profano|Profana|de lo Profano", "Unhallowed|Unhallowed|of the Profane", "Profano|Profana|do Profano",
            "divino", "divine", "divino");

        AddArmadura(ModArmaduraId.ResElemGeneral, 1, pct10,
            "Prismático|Prismática|del Prisma", "Prismatic|Prismatic|of the Prism", "Prismático|Prismática|do Prisma",
            "−{0}% de daño elemental recibido (después de la resistencia directa)", "−{0}% elemental damage taken (after direct resistance)", "−{0}% de dano elemental recebido (depois da resistência direta)",
            (fx, a, b, c) => fx.resElementalGeneralPct += a);

        int[] ts = { 2, 3, 4, 5 };
        AddArmadura(ModArmaduraId.FortalezaReforzada, 1, ts,
            "Robusto|Robusta|de la Robustez", "Hardy|Hardy|of Hardiness", "Robusto|Robusta|da Robustez",
            "+{0} a las salvaciones de Fortaleza", "+{0} to Fortitude saves", "+{0} nas salvaguardas de Fortitude",
            (fx, a, b, c) => fx.tsFortaleza += a);
        AddArmadura(ModArmaduraId.ReflejosReforzados, 1, ts,
            "Ágil|Ágil|de los Reflejos", "Nimble|Nimble|of Reflexes", "Ágil|Ágil|dos Reflexos",
            "+{0} a las salvaciones de Reflejos", "+{0} to Reflex saves", "+{0} nas salvaguardas de Reflexos",
            (fx, a, b, c) => fx.tsReflejos += a);
        AddArmadura(ModArmaduraId.MentalReforzada, 1, ts,
            "Lúcido|Lúcida|de la Lucidez", "Lucid|Lucid|of Lucidity", "Lúcido|Lúcida|da Lucidez",
            "+{0} a las salvaciones Mentales", "+{0} to Mental saves", "+{0} nas salvaguardas Mentais",
            (fx, a, b, c) => fx.tsMental += a);

        AddArmadura(ModArmaduraId.VitalidadReforzada, 1, new[] { 5, 10, 15, 20 },
            "Vital|Vital|de la Vitalidad", "Vital|Vital|of Vitality", "Vital|Vital|da Vitalidade",
            "+{0}% de Vida máxima mientras esté equipada", "+{0}% max HP while equipped", "+{0}% de Vida máxima enquanto equipada",
            (fx, a, b, c) => fx.vitalidadPct += a);

        AddArmadura(ModArmaduraId.RegeneracionVital, 1, new[] { 1, 2, 4, 6 },
            "Regenerador|Regeneradora|de la Regeneración", "Regenerating|Regenerating|of Regeneration", "Regenerador|Regeneradora|da Regeneração",
            "Recupera {0} de Vida al comienzo de cada turno", "Restores {0} HP at the start of each turn", "Recupera {0} de Vida no início de cada turno",
            (fx, a, b, c) => fx.regenVidaPlana += a);

        AddArmadura(ModArmaduraId.ResistenciaCritico, 1, new[] { 10, 20, 30, 40 },
            "Impasible|Impasible|de la Impasibilidad", "Stoic|Stoic|of Stoicism", "Impassível|Impassível|da Impassibilidade",
            "−{0}% del daño adicional de los críticos recibidos", "−{0}% of the extra damage from critical hits taken", "−{0}% do dano adicional dos críticos recebidos",
            (fx, a, b, c) => fx.resCriticoAdicionalPct += a);

        AddArmadura(ModArmaduraId.ResistenciaEstados, 1, pct10,
            "Purificado|Purificada|de la Pureza", "Cleansed|Cleansed|of Purity", "Purificado|Purificada|da Pureza",
            "{0}% de probabilidad de evitar un estado negativo", "{0}% chance to resist a negative status", "{0}% de chance de evitar um estado negativo",
            (fx, a, b, c) => fx.resEstadosPct += a);

        AddArmadura(ModArmaduraId.DefensaDesesperada, 1, T1a4,
            "Desesperado|Desesperada|de la Desesperación", "Desperate|Desperate|of Desperation", "Desesperado|Desesperada|do Desespero",
            "+{0} Defensa mientras la Vida sea inferior al 50%", "+{0} Defense while HP is below 50%", "+{0} Defesa enquanto a Vida estiver abaixo de 50%",
            (fx, a, b, c) => fx.defensaDesesperada += a);

        AddArmadura(ModArmaduraId.UltimoBastion, 1, pct10,
            "Inquebrantable|Inquebrantable|del Último Bastión", "Unbroken|Unbroken|of the Last Bastion", "Inquebrável|Inquebrável|do Último Bastião",
            "−{0}% de todo el daño recibido mientras la Vida sea inferior al 25%", "−{0}% of all damage taken while HP is below 25%", "−{0}% de todo o dano recebido enquanto a Vida estiver abaixo de 25%",
            (fx, a, b, c) => fx.ultimoBastionPct += a);

        AddArmadura(ModArmaduraId.Represalia, 1, pct10,
            "Vengador|Vengadora|de la Represalia", "Avenging|Avenging|of Reprisal", "Vingador|Vingadora|da Retaliação",
            "Devuelve al atacante el {0}% del daño efectivo recibido", "Returns {0}% of the effective damage taken to the attacker", "Devolve ao atacante {0}% do dano efetivo recebido",
            (fx, a, b, c) => fx.represaliaPct += a);

        AddArmadura(ModArmaduraId.SegundaOportunidad, 3, new[] { 1, 1, 1, 1 },
            "Obstinado|Obstinada|de la Segunda Oportunidad", "Stubborn|Stubborn|of the Second Chance", "Obstinado|Obstinada|da Segunda Chance",
            "Una vez por combate, sobrevive con 1 de Vida a un golpe que sería mortal", "Once per combat, survive a lethal blow with 1 HP", "Uma vez por combate, sobrevive com 1 de Vida a um golpe que seria mortal",
            (fx, a, b, c) => fx.segundaOportunidad = true);

        int[] chance = { 20, 30, 40, 50 };
        AddArmadura(ModArmaduraId.ProteccionSangrado, 1, chance,
            "Cauterizado|Cauterizada|de la Cauterización", "Cauterized|Cauterized|of Cauterization", "Cauterizado|Cauterizada|da Cauterização",
            "{0}% de probabilidad de evitar el Sangrado", "{0}% chance to resist Bleed", "{0}% de chance de evitar Sangramento",
            (fx, a, b, c) => fx.protSangradoPct += a);
        AddArmadura(ModArmaduraId.ProteccionVeneno, 1, chance,
            "Inoculado|Inoculada|del Antídoto", "Inoculated|Inoculated|of the Antidote", "Inoculado|Inoculada|do Antídoto",
            "{0}% de probabilidad de evitar el Veneno", "{0}% chance to resist Poison", "{0}% de chance de evitar Veneno",
            (fx, a, b, c) => fx.protVenenoPct += a);

        AddArmadura(ModArmaduraId.ProteccionGolpesCriticos, 1, pct10,
            "Amortiguador|Amortiguadora|de la Amortiguación", "Cushioned|Cushioned|of Cushioning", "Amortecedor|Amortecedora|do Amortecimento",
            "{0}% de probabilidad de que un crítico recibido cuente como un golpe normal", "{0}% chance to take a normal hit instead of a critical hit", "{0}% de chance de receber um acerto normal em vez de um crítico",
            (fx, a, b, c) => fx.protCriticoPct += a);

        AddArmadura(ModArmaduraId.ProteccionDistancia, 1, pct10,
            "Deflector|Deflectora|de la Deflexión", "Deflecting|Deflecting|of Deflection", "Defletor|Defletora|da Deflexão",
            "−{0}% de daño físico recibido de ataques a distancia", "−{0}% physical damage taken from ranged attacks", "−{0}% de dano físico recebido de ataques à distância",
            (fx, a, b, c) => fx.protDistanciaPct += a);
        AddArmadura(ModArmaduraId.ProteccionCuerpoACuerpo, 1, pct10,
            "Fortificado|Fortificada|de la Fortificación", "Fortified|Fortified|of Fortification", "Fortificado|Fortificada|da Fortificação",
            "−{0}% de daño físico recibido de ataques cuerpo a cuerpo", "−{0}% physical damage taken from melee attacks", "−{0}% de dano físico recebido de ataques corpo a corpo",
            (fx, a, b, c) => fx.protCuerpoACuerpoPct += a);
        AddArmadura(ModArmaduraId.ProteccionArea, 1, pct10,
            "Disperso|Dispersa|de la Dispersión", "Dispersing|Dispersing|of Dispersion", "Dispersor|Dispersora|da Dispersão",
            "−{0}% de daño recibido de habilidades de área", "−{0}% damage taken from area abilities", "−{0}% de dano recebido de habilidades de área",
            (fx, a, b, c) => fx.protAreaPct += a);

        AddArmadura(ModArmaduraId.ProteccionAdaptativa, 1, new[] { 2, 3, 4, 5 },
            "Adaptable|Adaptable|de la Adaptación", "Adaptive|Adaptive|of Adaptation", "Adaptável|Adaptável|da Adaptação",
            "Cada golpe que te daña reduce un {0}% el daño que recibes el resto del combate (máx. 3 acumulaciones, {1}%)", "Each hit that damages you reduces damage taken by {0}% for the rest of combat (max 3 stacks, {1}%)", "Cada golpe que causa dano a você reduz o dano recebido em {0}% até o fim do combate (máx. 3 acúmulos, {1}%)",
            (fx, a, b, c) => { fx.adaptativaPctPorAcumulacion += a; fx.adaptativaPctMax += b; },
            new[] { 6, 9, 12, 15 });

        // Represalia elemental: v1 = caras del dado (1d3..1d6), v2 = DC de la salvacion de Reflejos del atacante (9 + tier).
        int[] caras = { 3, 4, 5, 6 };
        int[] dc = { 10, 11, 12, 13 };
        AddRepresalia(ModArmaduraId.RepFuego, 4, caras, dc,
            "Abrasador|Abrasadora|de la Brasa", "Scorching|Scorching|of Embers", "Abrasador|Abrasadora|da Brasa",
            "fuego", "fire", "fogo");
        AddRepresalia(ModArmaduraId.RepHielo, 5, caras, dc,
            "Congelante|Congelante|del Hielo Vivo", "Freezing|Freezing|of Living Ice", "Congelante|Congelante|do Gelo Vivo",
            "hielo", "ice", "gelo");
        AddRepresalia(ModArmaduraId.RepRayo, 6, caras, dc,
            "Fulgurante|Fulgurante|de la Descarga", "Shocking|Shocking|of the Discharge", "Fulgurante|Fulgurante|da Descarga",
            "rayo", "lightning", "raio");
        AddRepresalia(ModArmaduraId.RepAcido, 7, caras, dc,
            "Mordiente|Mordiente|del Ácido Vivo", "Biting|Biting|of Living Acid", "Mordente|Mordente|do Ácido Vivo",
            "ácido", "acid", "ácido");
        AddRepresalia(ModArmaduraId.RepArcano, 8, caras, dc,
            "Rúnico|Rúnica|de la Runa", "Runic|Runic|of the Rune", "Rúnico|Rúnica|da Runa",
            "arcano", "arcane", "arcano");
        AddRepresalia(ModArmaduraId.RepNecro, 9, caras, dc,
            "Sepulcral|Sepulcral|de la Tumba", "Sepulchral|Sepulchral|of the Tomb", "Sepulcral|Sepulcral|do Túmulo",
            "necrótico", "necrotic", "necrótico");
        AddRepresalia(ModArmaduraId.RepDivino, 11, caras, dc,
            "Radiante|Radiante|del Resplandor", "Radiant|Radiant|of Radiance", "Radiante|Radiante|do Resplendor",
            "divino", "divine", "divino");
    }

    // Resistencia elemental directa (plana, NO porcentual) de un elemento. Se vuelca en buffRes* del item.
    private static void AddResElemental(
        ModArmaduraId id, int tipoDanio, int[] valores,
        string nEs, string nEn, string nPt,
        string elemEs, string elemEn, string elemPt)
    {
        AddArmadura(id, 1, valores,
            nEs, nEn, nPt,
            "+{5}% a la resistencia de " + elemEs, "+{5}% " + elemEn + " resistance", "+{5}% de resistência a " + elemPt,
            (fx, a, b, c) => fx.resElemento[tipoDanio] += a);
    }

    // Represalia elemental: el atacante hace una TS de Reflejos (DC 9 + tier) o recibe 1d{caras} del elemento del modificador.
    private static void AddRepresalia(
        ModArmaduraId id, int tipoDanio, int[] caras, int[] dc,
        string nEs, string nEn, string nPt,
        string elemEs, string elemEn, string elemPt)
    {
        AddArmadura(id, 1, caras,
            nEs, nEn, nPt,
            "Al recibir daño, el atacante debe superar una salvación de Reflejos (DC {1}) o recibe 1d{0} de daño de " + elemEs,
            "When damaged, the attacker must pass a Reflex save (DC {1}) or take 1d{0} " + elemEn + " damage",
            "Ao receber dano, o atacante deve passar numa salvaguarda de Reflexos (DC {1}) ou recebe 1d{0} de dano de " + elemPt,
            (fx, a, b, c) => { fx.represaliaElemCaras[tipoDanio] = a; fx.represaliaElemDC[tipoDanio] = b; },
            dc);
    }

    // Daño elemental adicional: +1d{caras} del elemento. El valor se vuelca al campo bonusDanio*InicioCombate
    // del arma (sistema existente) y ademas habilita el efecto critico del elemento (ver ModificadoresArmaUnidad).
    private static void AddElemental(
        ModArmaId id, int tipoDanio, int[] caras,
        string nEs, string nEn, string nPt,
        string elemEs, string elemEn, string elemPt)
    {
        Add(id, 1, caras, null, null,
            nEs, nEn, nPt,
            "+1d{0} de daño de " + elemEs, "+1d{0} " + elemEn + " damage", "+1d{0} de dano de " + elemPt,
            (fx, a, b, c) => fx.elementoCritico[tipoDanio] = true,
            1);
    }

    // Tipo de dano (4..11) asociado a cada modificador elemental, o 0 si no es elemental.
    public static int TipoDanioElemental(int idMod)
    {
        switch ((ModArmaId)idMod)
        {
            case ModArmaId.ElemFuego: return 4;
            case ModArmaId.ElemHielo: return 5;
            case ModArmaId.ElemRayo: return 6;
            case ModArmaId.ElemAcido: return 7;
            case ModArmaId.ElemArcano: return 8;
            case ModArmaId.ElemNecro: return 9;
            case ModArmaId.ElemDivino: return 11;
            default: return 0;
        }
    }
}
