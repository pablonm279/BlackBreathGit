using System;
using System.Collections.Generic;

// Tasacion, no balance de combate. La rareza de arma conserva el techo/suelo
// anterior. Armaduras/accesorios ya tienen la rareza y mejora de fabrica en su precio.
internal static class PrecioEquipoProcedural
{
    internal static int Arma(int precioBase, double multiplicador, int presupuesto, ArmaProceduralData datos)
    {
        if (precioBase <= 0) return 0;
        if (presupuesto == 0 && !datos.TieneModificadores()) return precioBase;

        double puntos = Valor(datos, Item.MaxBonoAtributo, Item.MaxBonoAtributo, Item.MaxBonoAtributo, 100, 100);
        double ajuste = (puntos - presupuesto) * .22 / Math.Max(1, presupuesto);
        ajuste = Math.Max(-.10, Math.Min(.10, ajuste));
        // Igual que la tabla anterior: precios de armas en saltos de cinco.
        double bruto = precioBase * multiplicador * (1.0 + ajuste);
        return Math.Max(1, (int)Math.Min(int.MaxValue, Math.Round(bruto / 5.0) * 5.0));
    }

    internal static int OtraPieza(Item pieza, ArmaProceduralData datos)
    {
        Accesorio a = pieza as Accesorio;
        return OtraPieza(pieza.iPrecio, datos, Item.MaxBonoAtributo - (a != null ? a.buffFuerza : 0),
            Item.MaxBonoAtributo - (a != null ? a.buffAgi : 0), Item.MaxBonoAtributo - (a != null ? a.buffPoder : 0),
            100 - pieza.resistenciaEstadosPorcentaje, 100 - pieza.resistenciaMagicaPorcentaje);
    }

    // Cifras conservadoras: un buen T1 suele aportar 2-3%; tope de 12% incluso
    // para un epico con varios afijos. Nunca cobrar dos veces rareza o mejora.
    internal static int OtraPieza(int precioBase, ArmaProceduralData datos, int fuerzaLibre, int agilidadLibre,
        int poderLibre, int resEstadosLibre, int resMagicaLibre)
    {
        if (precioBase <= 0) return 0;
        double puntos = Valor(datos, fuerzaLibre, agilidadLibre, poderLibre, resEstadosLibre, resMagicaLibre);
        double prima = Math.Max(0, Math.Min(.12, .025 * puntos));
        return (int)Math.Min(int.MaxValue, precioBase + Math.Round(precioBase * prima, MidpointRounding.AwayFromZero));
    }

    internal static double Valor(ArmaProceduralData datos, int fuerzaLibre, int agilidadLibre,
        int poderLibre, int resEstadosLibre, int resMagicaLibre)
    {
        double total = 0, afinidad = 0;
        List<ModArmaInstancia> positivos = datos.positivos;
        for (int i = 0; i < positivos.Count; i++)
        {
            ModArmaInstancia a = positivos[i];
            double valor = ValorAfijo(a, fuerzaLibre, agilidadLibre, poderLibre, resEstadosLibre, resMagicaLibre);
            total += valor;
            for (int j = 0; j < i; j++)
            {
                ModArmaInstancia b = positivos[j];
                if (!GeneradorArmasProcedurales.TienenAfinidad(a.id, b.id)) continue;
                double otro = ValorAfijo(b, fuerzaLibre, agilidadLibre, poderLibre, resEstadosLibre, resMagicaLibre);
                afinidad += .12 * Math.Min(valor, otro);
            }
        }
        for (int i = 0; i < datos.negativos.Count; i++)
        {
            // La contra actual es leve; si se incorpora al pool no compensa por completo
            // el punto de presupuesto adicional ni se valora como un efecto positivo.
            total -= .80 * ValorAfijo(datos.negativos[i], fuerzaLibre, agilidadLibre, poderLibre, resEstadosLibre, resMagicaLibre);
        }
        return total + Math.Min(.35, afinidad);
    }

    private static double ValorAfijo(ModArmaInstancia mod, int fuerzaLibre, int agilidadLibre,
        int poderLibre, int resEstadosLibre, int resMagicaLibre)
    {
        ModificadorArmaDefinicion d = CatalogoModificadoresArma.Obtener(mod.id);
        if (d == null || d.deshabilitado || (d.RequiereTag && string.IsNullOrEmpty(mod.tag))) return 0;

        int tierMin = Math.Max(1, Math.Min(4, d.tierMinimo));
        int tier = Math.Max(tierMin, Math.Min(4, mod.tier));
        double menor = Magnitud(d, tierMin), mayor = Magnitud(d, 4), real = Magnitud(d, tier);
        // Pasos donde el catalogo concede el mismo efecto valen lo mismo (ej. Fuerza T1/T2).
        double tramo = mayor > menor ? (real - menor) / (mayor - menor) : 0;
        int ultimoCambio = 4;
        while (ultimoCambio > tierMin && Magnitud(d, ultimoCambio - 1) == mayor) ultimoCambio--;
        double puntos = tierMin + (ultimoCambio - tierMin) * Math.Max(0, Math.Min(1, tramo));
        double uso = FactorDeUso(d);
        int espacio, valor;
        switch (mod.id)
        {
            case CatalogoModificadoresArma.BaseIdAccesorio + 50: espacio = fuerzaLibre; break;
            case CatalogoModificadoresArma.BaseIdAccesorio + 51: espacio = agilidadLibre; break;
            case CatalogoModificadoresArma.BaseIdAccesorio + 52: espacio = poderLibre; break;
            case (int)ModArmaduraId.ResistenciaEstados: espacio = resEstadosLibre; break;
            case (int)ModArmaduraId.ResistenciaMagica: espacio = resMagicaLibre; break;
            default: return puntos * uso;
        }
        valor = d.V1(tier);
        int efectivo = Math.Min(espacio, valor);
        if (efectivo <= 0) return 0;
        if (efectivo == valor) return puntos * uso;
        // Para valores truncados, tasar exactamente el aumento que queda, no el tier
        // que se intento aplicar. Un +2 recortado a +1 equivale a un +1 real.
        int piso = d.V1(tierMin), techo = d.V1(ultimoCambio);
        if (efectivo <= piso) return tierMin * uso * efectivo / piso;
        return uso * (tierMin + (ultimoCambio - tierMin) * ((double)efectivo - piso) / (techo - piso));
    }

    private static double Magnitud(ModificadorArmaDefinicion d, int tier)
    {
        int id = d.id;
        if (id == (int)ModArmaId.Sangrado || id == (int)ModArmaId.Veneno ||
            id == (int)ModArmaId.GolpeDebilitanteSalvaciones)
            return (double)d.V1(tier) * d.V2(tier); // probabilidad por intensidad

        double principal = d.V1(tier);
        if (id >= (int)ModArmaId.ImpactoContundente && id <= (int)ModArmaId.GolpeExpuesto)
            principal += CatalogoModificadoresArma.DCBaseImpactos; // -3 -> 0 es una mejora de CD.
        double max1 = Math.Abs(d.V1(4));
        if (id >= (int)ModArmaId.ImpactoContundente && id <= (int)ModArmaId.GolpeExpuesto)
            max1 = CatalogoModificadoresArma.DCBaseImpactos + d.V1(4);
        // Comparar con la escala de su propio efecto: no sumar PA, % y dados como si fueran la misma unidad.
        return Parte(principal, max1, .60) + Parte(d.V2(tier), Math.Abs(d.V2(4)), .30)
             + Parte(d.V3(tier), Math.Abs(d.V3(4)), .10);
    }

    private static double Parte(double valor, double maximo, double peso)
    {
        return maximo > 0 ? peso * Math.Abs(valor) / maximo : 0;
    }

    private static double FactorDeUso(ModificadorArmaDefinicion d)
    {
        if (d.esMejora) return 1.20; // Ataca mejor y sube el dano (arma), o aporta defensa/armadura.
        if (d.RequiereTag) return .60; // Solo un tipo concreto de enemigo.
        if (d.grupo == "Auras") return 1.12; // Tambien puede alcanzar aliados, sin sumar auras iguales.
        if (d.grupoExclusivo == 1 && d.id < (int)ModArmaId.PenetracionArmadura)
            return 1.12; // Dado elemental en cada golpe aplicable.
        switch (d.id)
        {
            case (int)ModArmaId.Ataque:
            case (int)ModArmaduraId.ProteccionReforzada:
            case (int)ModArmaduraId.DefensaReforzada:
                return 1.12;
            case (int)ModArmaId.ImpactoParalizante:
            case (int)ModArmaduraId.SegundaOportunidad:
                return 1.14; // Perder un turno o sobrevivir a una caida, aun siendo condicional.
            case (int)ModArmaId.CazadorElites:
            case (int)ModArmaId.RemateCritico:
                return .62; // Doble condicion: critico y objetivo especifico.
            case (int)ModArmaId.CuracionAlMatar:
            case (int)ModArmaId.ImpulsoAsesino:
            case (int)ModArmaId.PrimerGolpe:
            case (int)ModArmaId.GolpeInicial:
            case (int)ModArmaId.Contraataque:
            case (int)ModArmaduraId.ProteccionSangrado:
            case (int)ModArmaduraId.ProteccionVeneno:
            case (int)ModArmaduraId.ProteccionArea:
                return .76;
            case (int)ModArmaId.CazadorAfligidos:
            case (int)ModArmaId.ExplotacionDebilidades:
            case (int)ModArmaId.DanioCritico:
            case (int)ModArmaId.PrecisionBajoPresion:
                return .88;
        }
        if (d.id >= (int)ModArmaduraId.ResElemFuego && d.id <= (int)ModArmaduraId.ResElemDivino)
            return .76; // Un elemento, no toda la proteccion elemental.
        return 1.0;
    }
}

