using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Modificadores procedurales de armaduras.
//
// Reutiliza el catalogo (CatalogoModificadoresArma.PositivosArmadura), el generador por presupuesto
// (GeneradorArmasProcedurales.GenerarDatos con armadura = true) y el codec de guardado (#P1|...) de las armas.
// Presupuesto por rareza: Comun 0, Poco comun 1, Raro 2, Epico 4 (rarezas 4 y 5 no tienen presupuesto definido: sin modificadores).
//
// El modificador no cambia la rareza, sprite ni obtencion. Se tasa el afijo sobre el precio de la base, que ya incluye
// rareza y mejora de fabrica, y se conservan las estadisticas y clases de la base.
public static class GeneradorArmadurasProcedurales
{
    public static bool RarezaAdmiteModificadores(int rareza)
    {
        return rareza >= 1 && rareza <= 3; // la rareza 0 tiene presupuesto 0: nada que generar
    }

    // Tira modificadores sobre una armadura recien obtenida (tienda / recompensa). Devuelve true si la modifico.
    // No hace nada si ya es procedural, si su rareza no tiene presupuesto o si no se puede resolver su id base (guardado).
    // presupuestoCompleto = true (tiendas): usa todo el presupuesto de la rareza para modificadores, sin descontar la Mejora
    // que la armadura ya trae de fabrica ni sortear una Mejora nueva. Asi las armaduras "+N" tambien salen con modificadores.
    public static bool TryAplicarAArmaduraObtenida(Armadura armadura, ItemDatabase db, System.Random rng, bool presupuestoCompleto = false)
    {
        // Unity serializa el campo "procedural" como un objeto vacio (no null) en los prefabs: "ya es procedural" = tiene baseItemId.
        if (armadura == null || db == null || rng == null
            || (armadura.procedural != null && !string.IsNullOrEmpty(armadura.procedural.baseItemId)))
        {
            return false;
        }

        if (!RarezaAdmiteModificadores(armadura.iRareza))
        {
            return false;
        }

        string baseId = ItemSaveCatalog.ResolveBaseItemId(armadura, db);
        if (string.IsNullOrEmpty(baseId) || GeneradorArmasProcedurales.EsCodigoProcedural(baseId))
        {
            return false;
        }

        ArmaProceduralData data = GeneradorArmasProcedurales.GenerarDatos(
            armadura.IDClasesQuePuedenUsarEsteItem, armadura.iRareza, rng, baseId, 0, true, false, !presupuestoCompleto, presupuestoCompleto ? 0 : armadura.nivelMejora);
        if (data == null || !data.TieneModificadores())
        {
            return false;
        }

        data.precio = PrecioEquipoProcedural.OtraPieza(armadura, data);
        AplicarAArmadura(armadura, data);
        armadura.SetPersistentItemId(GeneradorArmasProcedurales.Codificar(data));
        return true;
    }

    // Crea la instancia a partir del prefab base (restauracion desde guardado) y le aplica los datos.
    public static Armadura Instanciar(ItemDatabase db, ArmaProceduralData data)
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

        Armadura armadura = UnityEngine.Object.Instantiate(entry.prefab) as Armadura;
        if (armadura == null)
        {
            return null;
        }

        AplicarAArmadura(armadura, data);
        armadura.SetPersistentItemId(GeneradorArmasProcedurales.Codificar(data));
        return armadura;
    }

    // Vuelca los modificadores sobre la armadura. Las estadisticas del item se suman UNA sola vez (data.aplicado),
    // asi equipar/desequipar o cargar una partida no las duplica. Los efectos de combate se leen en vivo de armadura.procedural.
    public static void AplicarAArmadura(Armadura armadura, ArmaProceduralData data)
    {
        if (armadura == null || data == null)
        {
            return;
        }

        armadura.procedural = data;
        if (data.precio > 0) { armadura.iPrecio = data.precio; }

        if (!data.aplicado)
        {
            data.aplicado = true;
            EfectosArmaCompilados fx = GeneradorArmasProcedurales.Compilar(data);
            VolcarEstadisticas(armadura, fx);
            if (fx.mejoraNivel > 0) { armadura.nivelMejora = fx.mejoraNivel; } // rasgo de Mejora: suma Armadura/Defensa y marca el nivel
        }

        int idioma = CatalogoModificadoresArma.IdiomaActual();
        string nombreBase = armadura.sNombreItem;
        string nombreParaComponer = nombreBase;
        if (idioma != 0 && TRADU.i != null && !string.IsNullOrWhiteSpace(nombreBase))
        {
            nombreParaComponer = TRADU.i.Traducir(nombreBase);
        }
        armadura.sNombreItem = GeneradorArmasProcedurales.ConstruirNombre(nombreParaComponer, data, idioma, EsFemenino(nombreBase, idioma));

        List<string> lineas = GeneradorArmasProcedurales.ConstruirLineasDescripcion(data, idioma);
        if (lineas.Count > 0)
        {
            StringBuilder sb = new StringBuilder(armadura.itemDescripcion ?? string.Empty);
            sb.Append("\n");
            for (int i = 0; i < lineas.Count; i++) { sb.Append("\n").Append(lineas[i]); }
            armadura.itemDescripcion = sb.ToString();
        }
    }

    // Suma los valores planos en los campos de equipo existentes (los totales de Equipo/AdministradorEscenas ya los leen).
    private static void VolcarEstadisticas(Armadura a, EfectosArmaCompilados fx)
    {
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

        a.regeneracionVidaInicioCombate += fx.regenVidaPlana;
        a.resistenciaEstadosPorcentaje = Mathf.Clamp(a.resistenciaEstadosPorcentaje + fx.resEstadosPct, 0, 100);
        a.resistenciaMagicaPorcentaje = Mathf.Clamp(a.resistenciaMagicaPorcentaje + fx.resistenciaMagicaPct, 0, 100);
    }

    // Concordancia del adjetivo con la armadura base ("Armadura ... Reforzada" / "Gambeson ... Reforzado").
    public static bool EsFemenino(string nombreBase, int idioma)
    {
        if (idioma == 1 || string.IsNullOrWhiteSpace(nombreBase))
        {
            return false;
        }

        string n = nombreBase.TrimStart().ToLowerInvariant();
        return n.StartsWith("armadura", StringComparison.Ordinal)
            || n.StartsWith("coraza", StringComparison.Ordinal)
            || n.StartsWith("vestidura", StringComparison.Ordinal)
            || n.StartsWith("túnica", StringComparison.Ordinal)
            || n.StartsWith("tunica", StringComparison.Ordinal)
            || n.StartsWith("cota", StringComparison.Ordinal);
    }
}
