using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Modificadores procedurales de accesorios (catalogo del taller de accesorios: auras, atributos, ofensivos, defensivos,
// estados, raros y utilidad). Reutiliza el generador por presupuesto y el codec de guardado de armas/armaduras.
// Presupuesto por rareza: Comun 0, Poco comun 1, Raro 2, Epico 4; el tier N cuesta N puntos; rarezas 4 y 5 sin presupuesto.
// Igual que en las armaduras: se agrega sobre el accesorio ya obtenido (tienda / recompensa), segun SU rareza actual.
public static class GeneradorAccesoriosProcedurales
{
    public static bool RarezaAdmiteModificadores(int rareza)
    {
        return rareza >= 1 && rareza <= 3;
    }

    public static bool TryAplicarAAccesorioObtenido(Accesorio accesorio, ItemDatabase db, System.Random rng)
    {
        // Unity serializa el campo "procedural" como un objeto vacio (no null) en los prefabs: "ya es procedural" = tiene baseItemId.
        if (accesorio == null || db == null || rng == null
            || (accesorio.procedural != null && !string.IsNullOrEmpty(accesorio.procedural.baseItemId)))
        {
            return false;
        }

        if (!RarezaAdmiteModificadores(accesorio.iRareza))
        {
            return false;
        }

        string baseId = ItemSaveCatalog.ResolveItemId(accesorio, db);
        if (string.IsNullOrEmpty(baseId) || GeneradorArmasProcedurales.EsCodigoProcedural(baseId))
        {
            return false;
        }

        ArmaProceduralData data = GeneradorArmasProcedurales.GenerarDatos(
            accesorio.IDClasesQuePuedenUsarEsteItem, accesorio.iRareza, rng, baseId, 0, true, true);
        if (data == null || !data.TieneModificadores())
        {
            return false;
        }

        data.precio = PrecioEquipoProcedural.OtraPieza(accesorio, data);
        AplicarAAccesorio(accesorio, data);
        accesorio.SetPersistentItemId(GeneradorArmasProcedurales.Codificar(data));
        return true;
    }

    public static Accesorio Instanciar(ItemDatabase db, ArmaProceduralData data)
    {
        if (db == null || data == null || string.IsNullOrWhiteSpace(data.baseItemId))
        {
            return null;
        }

        ItemDatabaseEntry entry = db.BuscarPorId(data.baseItemId);
        if (entry == null || entry.prefab == null)
        {
            return null;
        }

        Accesorio accesorio = UnityEngine.Object.Instantiate(entry.prefab) as Accesorio;
        if (accesorio == null)
        {
            return null;
        }

        AplicarAAccesorio(accesorio, data);
        accesorio.SetPersistentItemId(GeneradorArmasProcedurales.Codificar(data));
        return accesorio;
    }

    // Las estadisticas del item se suman UNA sola vez (data.aplicado); los efectos de combate se leen en vivo de accesorio.procedural.
    public static void AplicarAAccesorio(Accesorio accesorio, ArmaProceduralData data)
    {
        if (accesorio == null || data == null)
        {
            return;
        }

        accesorio.procedural = data;
        if (data.precio > 0) { accesorio.iPrecio = data.precio; }

        if (!data.aplicado)
        {
            data.aplicado = true;
            EfectosArmaCompilados fx = GeneradorArmasProcedurales.Compilar(data);
            VolcarEstadisticas(accesorio, fx);
        }

        int idioma = CatalogoModificadoresArma.IdiomaActual();
        string nombreBase = accesorio.sNombreItem;
        if (idioma != 0 && TRADU.i != null && !string.IsNullOrWhiteSpace(nombreBase))
        {
            nombreBase = TRADU.i.Traducir(nombreBase);
        }
        accesorio.sNombreItem = ConstruirNombre(nombreBase, data, idioma);

        List<string> lineas = GeneradorArmasProcedurales.ConstruirLineasDescripcion(data, idioma);
        if (lineas.Count > 0)
        {
            StringBuilder sb = new StringBuilder(accesorio.itemDescripcion ?? string.Empty);
            sb.Append("\n");
            for (int i = 0; i < lineas.Count; i++) { sb.Append("\n").Append(lineas[i]); }
            accesorio.itemDescripcion = sb.ToString();
        }
    }

    // "Anillo del Vigia del Aura Valerosa" (el modificador de mayor tier da nombre al accesorio).
    public static string ConstruirNombre(string nombreBase, ArmaProceduralData data, int idioma)
    {
        string baseLimpia = string.IsNullOrWhiteSpace(nombreBase) ? string.Empty : nombreBase.Trim();
        if (data != null) { data.nombreBase = baseLimpia; data.epiteto = string.Empty; }
        if (data == null || data.nombreA == 0) { return baseLimpia; }

        ModificadorArmaDefinicion a = CatalogoModificadoresArma.Obtener(data.nombreA);
        if (a == null) { return baseLimpia; }

        // Nombre corto: solo el modificador de mayor tier (nombreB ya no se usa en accesorios).
        string complemento = a.Nombre(2, idioma);
        if (idioma == 1 && TextosEquipoZh.EsChino)
        {
            // Chino: "刽子手之戒指" (complemento + base), en una sola linea.
            if (data != null) { data.nombreBase = complemento + baseLimpia; }
            return complemento + baseLimpia;
        }
        if (data != null) { data.epiteto = complemento; }
        StringBuilder sb = new StringBuilder(baseLimpia);
        sb.Append(' ').Append(complemento);
        return sb.ToString();
    }

    private static void VolcarEstadisticas(Accesorio a, EfectosArmaCompilados fx)
    {
        a.buffFuerza += fx.fuerzaPlana;
        a.buffAgi += fx.agilidadPlana;
        a.buffPoder += fx.poderPlana;
        Item.AplicarTopeAtributos(a); // base + modificador: como mucho +2 por atributo
        a.buffIniciativa += fx.iniciativaPlana;
        a.buffValMax += fx.valentiaMaxPlana;
        a.buffArmadura += fx.armaduraPlana;
        a.buffDefensa += fx.defensaPlana;
        a.buffTSFortaleza += fx.tsFortaleza;
        a.buffTSReflejo += fx.tsReflejos;
        a.buffTSMental += fx.tsMental;

        a.buffResFuego += fx.resElemento[4];
        a.buffResHielo += fx.resElemento[5];
        a.buffResRayo += fx.resElemento[6];
        a.buffResAcido += fx.resElemento[7];
        a.buffResArcano += fx.resElemento[8];
        a.buffResNecro += fx.resElemento[9];
        a.buffResDivino += fx.resElemento[11];

        a.bonusDanioFuegoInicioCombate += fx.bonusDanioElemento[4];
        a.bonusDanioHieloInicioCombate += fx.bonusDanioElemento[5];
        a.bonusDanioRayoInicioCombate += fx.bonusDanioElemento[6];
        a.bonusDanioAcidoInicioCombate += fx.bonusDanioElemento[7];
        a.bonusDanioArcanoInicioCombate += fx.bonusDanioElemento[8];
        a.bonusDanioNecroInicioCombate += fx.bonusDanioElemento[9];
        a.bonusDanioDivinoInicioCombate += fx.bonusDanioElemento[11];

        a.evasionInicioCombate += fx.evasionInicial;
        a.regeneracionVidaInicioCombate += fx.regenVidaPlana;
        a.resistenciaEstadosPorcentaje = Mathf.Clamp(a.resistenciaEstadosPorcentaje + fx.resEstadosPct, 0, 100);
        a.resistenciaMagicaPorcentaje = Mathf.Clamp(a.resistenciaMagicaPorcentaje + fx.resistenciaMagicaPct, 0, 100);
    }
}
