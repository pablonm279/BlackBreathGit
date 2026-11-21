using System;
using System.Collections.Generic;

// Identificadores estables de los modificadores procedurales de armas.
// IMPORTANTE: estos valores se guardan en las partidas. No renumerar ni reutilizar.
// Los ids >= 1000 quedan reservados para modificadores negativos.
public enum ModArmaId
{
    Ataque = 1,
    DanioFisico = 2,
    RangoCritico = 3,
    DanioCritico = 4,
    ElemFuego = 5,
    ElemHielo = 6,
    ElemRayo = 7,
    ElemAcido = 8,
    ElemArcano = 9,
    ElemNecro = 10,
    ElemDivino = 11,
    PenetracionArmadura = 12,
    Ruptura = 13,
    RoboVida = 14,
    CuracionAlMatar = 15,
    Sangrado = 16,
    Veneno = 17,
    CazadorAfligidos = 18,
    ExplotacionDebilidades = 19,
    Ejecucion = 20,
    PrimerGolpe = 21,
    GolpeInicial = 22,
    Venganza = 23,
    FuriaHerido = 24,
    RemateCritico = 25,
    GolpePreciso = 26,
    AtaqueEsforzado = 27,
    GolpeCertero = 28,
    Contraataque = 29,
    PrecisionBajoPresion = 30,
    GolpeDebilitante = 31,
    CazadorElites = 32,
    GolpeRevitalizante = 33,
    ImpulsoAsesino = 34,
    GolpeDebilitanteSalvaciones = 35,
    CastigoBlindaje = 36,
    ImpactoContundente = 37,
    ImpactoDesestabilizador = 38,
    ImpactoDesorientador = 39,
    ImpactoParalizante = 40,
    GolpeExpuesto = 41,
    ImpactoPerturbador = 42,
    ImpactoCorrosivo = 43,
    DanioContraTag = 44,         // +Ataque y +% daño contra objetivos con el tag elegido (ver TagsCombate)
    Mejora = 45                  // rasgo "Mejora +N" (tier N+1): no sale del pool normal, lo sortea el generador (ver GenerarDatos)
}

// Modificadores procedurales de armadura (ids 2000+; persistidos igual que los de arma).
public enum ModArmaduraId
{
    ResistenciaMagica = 2001,
    ReduccionContraTag = 2002,   // -% daño recibido de atacantes con el tag elegido (ver TagsCombate)
    ProteccionReforzada = 2003,
    DefensaReforzada = 2004,
    ResistenciaDeterioro = 2005,
    RegeneracionArmadura = 2006,
    ResistenciaFisica = 2007,
    ResElemFuego = 2008,
    ResElemHielo = 2009,
    ResElemRayo = 2010,
    ResElemAcido = 2011,
    ResElemArcano = 2012,
    ResElemNecro = 2013,
    ResElemDivino = 2014,
    ResElemGeneral = 2015,
    FortalezaReforzada = 2016,
    ReflejosReforzados = 2017,
    MentalReforzada = 2018,
    VitalidadReforzada = 2019,
    RegeneracionVital = 2020,
    ResistenciaCritico = 2021,
    ResistenciaEstados = 2022,
    DefensaDesesperada = 2023,
    UltimoBastion = 2024,
    Represalia = 2025,
    SegundaOportunidad = 2026,
    ProteccionSangrado = 2027,
    ProteccionVeneno = 2028,
    ProteccionGolpesCriticos = 2029,
    ProteccionDistancia = 2030,
    ProteccionCuerpoACuerpo = 2031,
    ProteccionArea = 2032,
    ProteccionAdaptativa = 2033,
    RepFuego = 2034,
    RepHielo = 2035,
    RepRayo = 2036,
    RepAcido = 2037,
    RepArcano = 2038,
    RepNecro = 2039,
    RepDivino = 2040,
    Mejora = 2041                // rasgo "Mejora +N" de armaduras (tier N+1)
}

// Un modificador concreto dentro de un arma/armadura: id + tier (1..4) y, si el modificador lo requiere, el tag elegido.
[Serializable]
public class ModArmaInstancia
{
    public int id;
    public int tier;
    public string tag;   // solo para modificadores "contra tag"; nombre exacto de TagsCombate.Todos

    public ModArmaInstancia() { }

    public ModArmaInstancia(int id, int tier)
    {
        this.id = id;
        this.tier = tier;
    }

    public ModArmaInstancia(int id, int tier, string tag)
    {
        this.id = id;
        this.tier = tier;
        this.tag = tag;
    }
}

// Bonus condicional del arma contra objetivos con un tag (ataque y % de daño).
public sealed class BonusContraTagFx
{
    public string tag;
    public int ataque;
    public int danioPct;
}

// Reduccion de daño recibido (%) de atacantes con un tag (armadura).
public sealed class ReduccionContraTagFx
{
    public string tag;
    public int pct;
}

// Datos procedurales de un arma generada. Es lo unico que se persiste ademas del id del prefab base.
[Serializable]
public class ArmaProceduralData
{
    public string baseItemId;
    public int rareza;
    public List<ModArmaInstancia> positivos = new List<ModArmaInstancia>();
    public List<ModArmaInstancia> negativos = new List<ModArmaInstancia>();
    public int nombreA;       // id del modificador usado como adjetivo (0 = ninguno)
    public int nombreB;       // id del modificador usado como complemento "de ..." (0 = ninguno)
    public int precio;
    public bool aplicado;     // true cuando ya se volcaron sus efectos sobre el Arma (evita doble aplicacion)

    // Solo para el tooltip: nombre compuesto dividido en titulo y epiteto. No se guarda; se recalcula al aplicar los datos al item.
    [NonSerialized] public string nombreBase;
    [NonSerialized] public string epiteto;

    public bool TieneModificadores()
    {
        return (positivos != null && positivos.Count > 0) || (negativos != null && negativos.Count > 0);
    }
}

// Efectos ya "compilados" de un arma, listos para consumir en combate.
public sealed class EfectosArmaCompilados
{
    // Stats pasivos (se aplican con un Buff oculto al iniciar el combate).
    public int ataque;
    public int critDado;
    public int critDanioPct;
    public int penetracion;

    // Condicionales de dano (suman porcentajes).
    public int danioFisicoPct;
    public int cazadorAfligidosPct;
    public int explotacionPct;
    public int ejecucionPct;
    public int primerGolpePct;
    public int golpeInicialPct;
    public int venganzaPct;
    public int furiaPct;
    public int esforzadoPct;
    public int certeroPct;
    public int contraataquePct;
    public int cazadorElitesCritPct;
    public int impulsoPct;
    public int castigoBlindajePct;
    public int remateCriticoDados;

    // Efectos tras el golpe / la muerte.
    public int roboVidaPct;
    public int curaAlMatarPct;
    public int ruptura;
    public int golpePreciso;
    public int revitalizantePA;
    public int precisionPresionAtaque;

    // Defensivos de equipo (armadura): Resistencia Magica en %.
    public int resistenciaMagicaPct;

    // Nivel de Mejora (+1..+3) que aporta el rasgo "Mejora" de un arma o armadura.
    public int mejoraNivel;

    // ---- Armaduras procedurales: valores que se vuelcan UNA vez sobre los campos del item (ver GeneradorArmadurasProcedurales).
    // Por eso se suman en las estadisticas de equipo existentes y se quitan solas al desequipar.
    public int armaduraPlana;
    public int defensaPlana;
    public int tsFortaleza;
    public int tsReflejos;
    public int tsMental;
    public int regenVidaPlana;
    public int resEstadosPct;
    public int[] resElemento = new int[12];        // indice = tipo de dano 4..11 (resistencia directa, plana)

    // ---- Armaduras procedurales: efectos que se resuelven en combate (ver ModificadoresArmaduraUnidad).
    public int evitarDeterioroPct;
    public int regenArmaduraCada3Turnos;
    public int resFisicaPct;
    public int resElementalGeneralPct;
    public int vitalidadPct;
    public int resCriticoAdicionalPct;
    public int defensaDesesperada;
    public int ultimoBastionPct;
    public int represaliaPct;
    public bool segundaOportunidad;
    public int protSangradoPct;
    public int protVenenoPct;
    public int protCriticoPct;
    public int protDistanciaPct;
    public int protCuerpoACuerpoPct;
    public int protAreaPct;
    public int adaptativaPctPorAcumulacion;
    public int adaptativaPctMax;
    public int[] represaliaElemCaras = new int[12];  // indice = tipo de dano 4..11 (0 = sin represalia)
    public int[] represaliaElemDC = new int[12];

    // ---- Accesorios procedurales: estadisticas planas que se vuelcan UNA vez en el accesorio (como en las armaduras)
    public int fuerzaPlana;
    public int agilidadPlana;
    public int poderPlana;
    public int iniciativaPlana;
    public int valentiaMaxPlana;
    public int evasionInicial;
    public int[] bonusDanioElemento = new int[12];   // indice = tipo de dano 4..11 (1d{valor} del elemento)

    // ---- Efectos de equipo de tipo Ef: personales (se suman) y de aura (se toma el mayor). Ver EquipoEfectos.
    public int[] ef = new int[(int)Ef.Count];
    public int[] aura = new int[(int)Ef.Count];

    private bool TieneEfectoEquipo()
    {
        for (int i = 0; i < ef.Length; i++)
        {
            if (ef[i] != 0 || aura[i] != 0) { return true; }
        }
        return false;
    }

    public bool TieneAura()
    {
        for (int i = 0; i < aura.Length; i++)
        {
            if (aura[i] != 0) { return true; }
        }
        return false;
    }

    // true si hay algun efecto de los que consume el componente del arma (ModificadoresArmaUnidad).
    public bool TieneEfectosDeArma()
    {
        if (ataque != 0 || critDado != 0 || critDanioPct != 0 || penetracion != 0
            || danioFisicoPct != 0 || cazadorAfligidosPct != 0 || explotacionPct != 0 || ejecucionPct != 0
            || primerGolpePct != 0 || golpeInicialPct != 0 || venganzaPct != 0 || furiaPct != 0
            || esforzadoPct != 0 || certeroPct != 0 || contraataquePct != 0 || cazadorElitesCritPct != 0
            || impulsoPct != 0 || castigoBlindajePct != 0 || remateCriticoDados != 0
            || roboVidaPct != 0 || curaAlMatarPct != 0 || ruptura != 0 || golpePreciso != 0
            || revitalizantePA != 0 || precisionPresionAtaque != 0 || impactos.Count > 0 || bonusContraTag.Count > 0)
        {
            return true;
        }
        return Array.IndexOf(elementoCritico, true) >= 0;
    }

    private bool TieneResistenciaElementalDirecta()
    {
        for (int i = 0; i < resElemento.Length; i++)
        {
            if (resElemento[i] != 0) { return true; }
        }
        return false;
    }

    // true si hay algun efecto que se resuelve durante el combate (no solo estadisticas del item).
    public bool TieneEfectosDeCombateArmadura()
    {
        if (evitarDeterioroPct != 0 || regenArmaduraCada3Turnos != 0 || resFisicaPct != 0 || resElementalGeneralPct != 0
            || vitalidadPct != 0 || resCriticoAdicionalPct != 0 || defensaDesesperada != 0 || ultimoBastionPct != 0
            || represaliaPct != 0 || segundaOportunidad || protSangradoPct != 0 || protVenenoPct != 0
            || protCriticoPct != 0 || protDistanciaPct != 0 || protCuerpoACuerpoPct != 0 || protAreaPct != 0
            || adaptativaPctPorAcumulacion != 0 || TieneEfectoEquipo())
        {
            return true;
        }

        for (int i = 0; i < represaliaElemCaras.Length; i++)
        {
            if (represaliaElemCaras[i] > 0) { return true; }
        }
        return false;
    }

    // Modificadores "contra tag": un elemento por modificador (arma: ataque + % daño; armadura: % de reduccion).
    public List<BonusContraTagFx> bonusContraTag = new List<BonusContraTagFx>();
    public List<ReduccionContraTagFx> reduccionContraTag = new List<ReduccionContraTagFx>();

    // Elementos (indice = tipo de dano 4..11) para los que el bonus elemental habilita efecto critico.
    public bool[] elementoCritico = new bool[12];

    // Efectos de impacto que reutilizan el sistema existente de debuffs de arma.
    public List<DebuffImpactoArmaData> impactos = new List<DebuffImpactoArmaData>();

    public bool TieneAlgo()
    {
        return ataque != 0 || critDado != 0 || critDanioPct != 0 || penetracion != 0
            || danioFisicoPct != 0 || cazadorAfligidosPct != 0 || explotacionPct != 0 || ejecucionPct != 0
            || primerGolpePct != 0 || golpeInicialPct != 0 || venganzaPct != 0 || furiaPct != 0
            || esforzadoPct != 0 || certeroPct != 0 || contraataquePct != 0 || cazadorElitesCritPct != 0
            || impulsoPct != 0 || castigoBlindajePct != 0 || remateCriticoDados != 0
            || roboVidaPct != 0 || curaAlMatarPct != 0 || ruptura != 0 || golpePreciso != 0
            || revitalizantePA != 0 || precisionPresionAtaque != 0 || resistenciaMagicaPct != 0 || impactos.Count > 0
            || bonusContraTag.Count > 0 || reduccionContraTag.Count > 0
            || fuerzaPlana != 0 || agilidadPlana != 0 || poderPlana != 0 || iniciativaPlana != 0 || valentiaMaxPlana != 0 || evasionInicial != 0
            || mejoraNivel != 0 || armaduraPlana != 0 || defensaPlana != 0 || tsFortaleza != 0 || tsReflejos != 0 || tsMental != 0
            || regenVidaPlana != 0 || resEstadosPct != 0 || TieneResistenciaElementalDirecta()
            || TieneEfectosDeCombateArmadura();
    }
}
