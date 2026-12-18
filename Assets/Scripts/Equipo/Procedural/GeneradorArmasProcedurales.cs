using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Generador por presupuesto de armas procedurales.
// La logica de generacion (GenerarDatos) es C# puro y no depende de objetos de Unity, asi se puede probar aislada.
public static class GeneradorArmasProcedurales
{
    // Presupuesto de puntos positivos por rareza: Comun, Poco comun, Raro, Epico.
    private static readonly int[] PresupuestoPorRareza = { 0, 1, 2, 4 };

    private const double ProbabilidadNegativo = 0.20;

    // Probabilidad de rareza por fase de campaña (Inicio / Mitad / Final). Orden: Comun, Poco comun, Raro, Epico.
    private static readonly int[][] TablaRarezaPorFase =
    {
        new[] { 65, 28, 6, 1 },
        new[] { 35, 45, 17, 3 },
        new[] { 15, 40, 35, 10 }
    };

    // Multiplicador de precio sobre el arma base (calibrado con los precios +1/+2/+3 existentes: 50 -> 130 / 240 / 470).
    private static readonly float[] MultiplicadorPrecioPorRareza = { 1f, 2.6f, 4.8f, 9.4f };

    private sealed class Particion
    {
        public int peso;
        public int[] tiers;
        public Particion(int peso, params int[] tiers) { this.peso = peso; this.tiers = tiers; }
    }

    // Reparto de tiers segun presupuesto. El presupuesto 4 es el indicado por diseño.
    // Los presupuestos 1, 2, 3 y 5 aparecen en rarezas menores y en armas con modificador negativo (+1 de presupuesto).
    private static readonly Dictionary<int, Particion[]> Particiones = new Dictionary<int, Particion[]>
    {
        { 1, new[] { new Particion(100, 1) } },
        { 2, new[] { new Particion(50, 2), new Particion(50, 1, 1) } },
        { 3, new[] { new Particion(40, 3), new Particion(40, 2, 1), new Particion(20, 1, 1, 1) } },
        { 4, new[] { new Particion(40, 4), new Particion(25, 3, 1), new Particion(20, 2, 2), new Particion(10, 2, 1, 1), new Particion(5, 1, 1, 1, 1) } },
        { 5, new[] { new Particion(40, 4, 1), new Particion(30, 3, 2), new Particion(15, 3, 1, 1), new Particion(10, 2, 2, 1), new Particion(5, 2, 1, 1, 1) } }
    };

    // ------------------------------------------------------------------ Rareza

    // Chance de que un arma o armadura que pueda costearlo salga con Mejora: 30% (fase 1), 40% (fase 2), 50% (fase 3).
    // Solo la pueden costear los objetos Raros (presupuesto 2: solo +1) y Epicos (presupuesto 4: +1, +2 o +3).
    public static double? ProbabilidadMejoraForzada; // solo para pruebas

    public static double ProbabilidadMejora(int fase)
    {
        if (ProbabilidadMejoraForzada.HasValue) { return ProbabilidadMejoraForzada.Value; }
        return 0.2 + 0.1 * Mathf.Clamp(fase, 1, 3);
    }

    // Entre los niveles posibles, el +1 es el mas comun (50 / 30 / 20).
    private static int ElegirNivelMejora(int maxNivel, System.Random rng)
    {
        int[] pesos = { 50, 30, 20 };
        int total = 0;
        for (int n = 1; n <= maxNivel; n++) { total += pesos[n - 1]; }
        int tirada = rng.Next(total), acumulado = 0;
        for (int n = 1; n <= maxNivel; n++)
        {
            acumulado += pesos[n - 1];
            if (tirada < acumulado) { return n; }
        }
        return 1;
    }

    public static int TirarRareza(int fase, System.Random rng)
    {
        int idx = Mathf.Clamp(fase, 1, 3) - 1;
        int[] tabla = TablaRarezaPorFase[idx];
        int tirada = rng.Next(1, 101);
        int acumulado = 0;
        for (int r = 0; r < tabla.Length; r++)
        {
            acumulado += tabla[r];
            if (tirada <= acumulado) { return r; }
        }
        return 0;
    }

    public static int ObtenerFaseActual()
    {
        CampaignManager camp = CampaignManager.Instance;
        if (camp == null || camp.scAtributosZona == null) { return 1; }
        return Mathf.Clamp(camp.scAtributosZona.FASE, 1, 3);
    }

    // ------------------------------------------------------------------ Generacion de datos (C# puro)

    // armadura = true usa el catalogo de armaduras (sin modificadores negativos: no estan definidos para armaduras).
    // accesorio = true usa el catalogo de accesorios (ids 3001+, sin los deshabilitados) y tampoco genera negativos.
    // conMejora = true (armas y armaduras) agrega el rasgo "Mejora +N" con una chance segun la fase de campaña. La Mejora ocupa espacio
    // de presupuesto como un modificador: +1 = tier 2, +2 = tier 3, +3 = tier 4. mejoraExistente = nivel de Mejora que el objeto ya trae
    // (armaduras hechas a mano +1/+2/+3): su costo se descuenta del presupuesto y no se sortea otra. fase <= 0 usa la fase actual.
    public static ArmaProceduralData GenerarDatos(IList<int> clasesArma, int rareza, System.Random rng, string baseItemId = null, int precioBase = 0, bool armadura = false, bool accesorio = false, bool conMejora = false, int mejoraExistente = 0, int fase = 0)
    {
        if (accesorio) { armadura = true; }
        rareza = Mathf.Clamp(rareza, 0, 3);
        ArmaProceduralData data = new ArmaProceduralData();
        data.baseItemId = baseItemId;
        data.rareza = rareza;

        int presupuesto = PresupuestoPorRareza[rareza];

        // Modificador negativo leve (T1 invertido): 20% de los objetos. A cambio +1 punto de presupuesto.
        ModificadorArmaDefinicion negativo = null;
        if (!armadura && rng.NextDouble() < ProbabilidadNegativo)
        {
            List<ModificadorArmaDefinicion> elegiblesNeg = new List<ModificadorArmaDefinicion>();
            IReadOnlyList<ModificadorArmaDefinicion> negs = CatalogoModificadoresArma.Negativos;
            for (int i = 0; i < negs.Count; i++)
            {
                if (negs[i].EsElegibleParaClases(clasesArma)) { elegiblesNeg.Add(negs[i]); }
            }

            if (elegiblesNeg.Count > 0)
            {
                negativo = elegiblesNeg[rng.Next(elegiblesNeg.Count)];
                data.negativos.Add(new ModArmaInstancia(negativo.id, 1));
                presupuesto += 1;
            }
        }

        // Rasgo de Mejora (+1/+2/+3): ocupa el espacio de un modificador de tier 2/3/4.
        if (conMejora && !accesorio)
        {
            int costoMejora = 0;
            if (mejoraExistente > 0)
            {
                costoMejora = Mathf.Clamp(mejoraExistente, 1, 3) + 1;
            }
            else if (presupuesto >= 2 && rng.NextDouble() < ProbabilidadMejora(fase > 0 ? fase : ObtenerFaseActual()))
            {
                int fasePrimera = (fase > 0 ? fase : ObtenerFaseActual());
                int maxNivel = Mathf.Min(3, presupuesto - 1);
                if (fasePrimera <= 1) { maxNivel = Mathf.Min(maxNivel, 2); } // la primera fase no entrega picos de poder (+3)
                if (maxNivel >= 1)
                {
                    int nivel = ElegirNivelMejora(maxNivel, rng);
                    costoMejora = nivel + 1;
                    int idMejora = armadura ? (int)ModArmaduraId.Mejora : (int)ModArmaId.Mejora;
                    data.positivos.Add(new ModArmaInstancia(idMejora, nivel + 1));
                }
            }
            presupuesto = Mathf.Max(0, presupuesto - costoMejora);
        }

        if (presupuesto > 0)
        {
            int[] tiers = ElegirParticion(presupuesto, rng);
            Array.Sort(tiers);
            Array.Reverse(tiers); // primero los tiers altos (los mas restrictivos)

            HashSet<int> usados = new HashSet<int>();
            bool hayElemental = false;
            bool hayAura = false; // accesorios: maximo un modificador de aura por item
            List<ModificadorArmaDefinicion> elegidos = new List<ModificadorArmaDefinicion>();

            for (int s = 0; s < tiers.Length; s++)
            {
                int tier = tiers[s];
                List<ModificadorArmaDefinicion> elegibles = new List<ModificadorArmaDefinicion>();
                IReadOnlyList<ModificadorArmaDefinicion> pos = accesorio ? CatalogoModificadoresArma.PositivosAccesorio : (armadura ? CatalogoModificadoresArma.PositivosArmadura : CatalogoModificadoresArma.Positivos);
                for (int i = 0; i < pos.Count; i++)
                {
                    ModificadorArmaDefinicion def = pos[i];
                    if (def.deshabilitado) { continue; }
                    if (usados.Contains(def.id)) { continue; }
                    if (tier < def.tierMinimo) { continue; }
                    if (def.grupoExclusivo == 1 && hayElemental) { continue; }
                    if (accesorio && hayAura && def.grupo == "Auras") { continue; }
                    if (!def.EsElegibleParaClases(clasesArma)) { continue; }
                    if (HayConflicto(def, elegidos, negativo)) { continue; }
                    elegibles.Add(def);
                }

                if (elegibles.Count == 0) { continue; } // sin candidatos: el punto queda sin usar

                ModificadorArmaDefinicion elegido = ElegirModificador(elegibles, elegidos, rng);
                usados.Add(elegido.id);
                elegidos.Add(elegido);
                if (elegido.grupoExclusivo == 1) { hayElemental = true; }
                if (accesorio && elegido.grupo == "Auras") { hayAura = true; }
                data.positivos.Add(new ModArmaInstancia(elegido.id, tier, elegido.RequiereTag ? TagsCombate.Aleatorio(rng) : null));
            }
        }

        ElegirNombres(data, rng);

        if (precioBase > 0)
        {
            rng.NextDouble(); // Conservar la secuencia de botin anterior, sin ruido en el precio.
            data.precio = PrecioEquipoProcedural.Arma(precioBase, MultiplicadorPrecioPorRareza[rareza], PresupuestoPorRareza[rareza], data);
        }

        return data;
    }

    // Los pares favorecen builds reconocibles sin cambiar presupuesto, tiers ni exclusiones.
    // No se acumula el peso aunque el afijo combine con más de una elección previa.
    private static ModificadorArmaDefinicion ElegirModificador(List<ModificadorArmaDefinicion> elegibles, List<ModificadorArmaDefinicion> elegidos, System.Random rng)
    {
        if (elegidos.Count == 0) { return elegibles[rng.Next(elegibles.Count)]; }

        List<ModificadorArmaDefinicion> afines = null;
        for (int i = 0; i < elegibles.Count; i++)
        {
            for (int j = 0; j < elegidos.Count; j++)
            {
                if (!TienenAfinidad(elegibles[i].id, elegidos[j].id)) { continue; }
                if (afines == null) { afines = new List<ModificadorArmaDefinicion>(); }
                afines.Add(elegibles[i]);
                break;
            }
        }

        // Un boleto para cualquier afijo válido y dos adicionales para cada afinidad.
        int tirada = rng.Next(elegibles.Count + 2 * (afines?.Count ?? 0));
        return tirada < elegibles.Count ? elegibles[tirada] : afines[(tirada - elegibles.Count) / 2];
    }

    internal static bool TienenAfinidad(int a, int b)
    {
        if (a > b) { int t = a; a = b; b = t; }

        // Una resistencia y una represalia del mismo elemento.
        if (a >= (int)ModArmaduraId.ResElemFuego && a <= (int)ModArmaduraId.ResElemDivino)
        {
            return b == a + ((int)ModArmaduraId.RepFuego - (int)ModArmaduraId.ResElemFuego);
        }

        // El aura elemental se puede acompanar de proteccion personal del mismo tipo.
        if (a >= 3043 && a <= 3049) { return b == a + (3108 - 3043); }

        switch (a)
        {
            case (int)ModArmaId.RangoCritico:
                return b == (int)ModArmaId.DanioCritico || b == (int)ModArmaId.RemateCritico;
            case (int)ModArmaId.PenetracionArmadura:
                return b == (int)ModArmaId.CastigoBlindaje;
            case (int)ModArmaId.Sangrado:
            case (int)ModArmaId.Veneno:
                return b == (int)ModArmaId.CazadorAfligidos || b == (int)ModArmaId.ExplotacionDebilidades;
            case (int)ModArmaduraId.ResistenciaDeterioro:
                return b == (int)ModArmaduraId.RegeneracionArmadura;
            case (int)ModArmaduraId.VitalidadReforzada:
                return b == (int)ModArmaduraId.RegeneracionVital;
            case 3006: // Aura Regeneradora + Vitalidad.
                return b == 3057;
            case 3014: // Aura de Conservacion + Reparacion de armadura.
                return b == 3100;
            case 3057: // Vitalidad + Regeneracion personal.
                return b == 3101;
            case 3021: // Aura de Vigilancia / Hostigamiento + aplicar estados al golpear.
            case 3022:
                return b == 3115 || b == 3116;
            case 3065: // Crítico Devastador + Ojo Letal.
                return b == 3066;
            default:
                return false;
        }
    }

    private static bool HayConflicto(ModificadorArmaDefinicion candidato, List<ModificadorArmaDefinicion> elegidos, ModificadorArmaDefinicion negativo)
    {
        if (negativo != null && Contradice(candidato, negativo)) { return true; }
        for (int i = 0; i < elegidos.Count; i++)
        {
            if (Contradice(candidato, elegidos[i])) { return true; }
        }
        return false;
    }

    private static bool Contradice(ModificadorArmaDefinicion a, ModificadorArmaDefinicion b)
    {
        return Contiene(a.conflictos, b.id) || Contiene(b.conflictos, a.id);
    }

    private static bool Contiene(int[] arr, int id)
    {
        if (arr == null) { return false; }
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == id) { return true; }
        }
        return false;
    }

    private static int[] ElegirParticion(int presupuesto, System.Random rng)
    {
        Particion[] opciones;
        if (!Particiones.TryGetValue(presupuesto, out opciones))
        {
            // Presupuesto no tabulado: cae al mayor tabulado.
            opciones = Particiones[5];
        }

        int total = 0;
        for (int i = 0; i < opciones.Length; i++) { total += opciones[i].peso; }
        int tirada = rng.Next(total);
        int acumulado = 0;
        for (int i = 0; i < opciones.Length; i++)
        {
            acumulado += opciones[i].peso;
            if (tirada < acumulado) { return (int[])opciones[i].tiers.Clone(); }
        }
        return (int[])opciones[0].tiers.Clone();
    }

    // Los dos modificadores de mayor tier dan nombre al arma. Los empates se resuelven al azar.
    private static void ElegirNombres(ArmaProceduralData data, System.Random rng)
    {
        data.nombreA = 0;
        data.nombreB = 0;
        if (data.positivos.Count == 0) { return; }

        List<ModArmaInstancia> orden = new List<ModArmaInstancia>();
        for (int i = 0; i < data.positivos.Count; i++)
        {
            ModificadorArmaDefinicion d = CatalogoModificadoresArma.Obtener(data.positivos[i].id);
            if (d != null && d.esMejora) { continue; } // la Mejora se muestra como " +N", no da nombre
            orden.Add(data.positivos[i]);
        }
        if (orden.Count == 0) { return; }
        // Mezcla previa (Fisher-Yates) y orden estable por tier descendente => empates aleatorios.
        for (int i = orden.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            ModArmaInstancia tmp = orden[i]; orden[i] = orden[j]; orden[j] = tmp;
        }
        for (int i = 1; i < orden.Count; i++)
        {
            ModArmaInstancia x = orden[i];
            int k = i - 1;
            while (k >= 0 && orden[k].tier < x.tier) { orden[k + 1] = orden[k]; k--; }
            orden[k + 1] = x;
        }

        data.nombreA = orden[0].id;
        if (orden.Count > 1) { data.nombreB = orden[1].id; }
    }

    // ------------------------------------------------------------------ Compilacion de efectos

    public static EfectosArmaCompilados Compilar(ArmaProceduralData data)
    {
        EfectosArmaCompilados fx = new EfectosArmaCompilados();
        if (data == null) { return fx; }

        CompilarLista(data.positivos, fx);
        CompilarLista(data.negativos, fx);
        return fx;
    }

    // Compila una lista de modificadores cargada a mano en un prefab (Arma/Armadura.modificadoresEquipo).
    public static void CompilarManuales(List<ModArmaInstancia> lista, EfectosArmaCompilados fx)
    {
        CompilarLista(lista, fx);
    }

    private static void CompilarLista(List<ModArmaInstancia> lista, EfectosArmaCompilados fx)
    {
        if (lista == null) { return; }
        for (int i = 0; i < lista.Count; i++)
        {
            ModArmaInstancia inst = lista[i];
            ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(inst.id);
            if (def == null) { continue; } // id desconocido (p. ej. quitado en una version futura): se ignora
            def.Compilar(fx, Mathf.Clamp(inst.tier, 1, 4), inst.tag);
        }
    }

    // ------------------------------------------------------------------ Nombres y descripciones

    public static string ConstruirNombre(string nombreBase, ArmaProceduralData data, int idioma, bool femenino)
    {
        string titulo, epiteto;
        DividirNombre(nombreBase, data, idioma, femenino, out titulo, out epiteto);
        return string.IsNullOrEmpty(epiteto) ? titulo : titulo + " " + epiteto;
    }

    // Divide el nombre compuesto en "titulo" y "epiteto" (el tooltip los muestra en dos lineas) y lo deja en data.
    //   Espanol/portugues: "Mandoble" + "Brutal del Verdugo".   Ingles: "Flaming Greatsword" + "of the Executioner".
    public static void DividirNombre(string nombreBase, ArmaProceduralData data, int idioma, bool femenino, out string titulo, out string epiteto)
    {
        string baseLimpia = string.IsNullOrWhiteSpace(nombreBase) ? string.Empty : nombreBase.Trim();
        titulo = baseLimpia;
        epiteto = string.Empty;

        ModificadorArmaDefinicion a = data != null && data.nombreA != 0 ? CatalogoModificadoresArma.Obtener(data.nombreA) : null;
        if (a != null)
        {
            ModificadorArmaDefinicion b = data.nombreB != 0 ? CatalogoModificadoresArma.Obtener(data.nombreB) : null;
            string adj = a.Nombre(femenino ? 1 : 0, idioma);
            string comp = b != null ? b.Nombre(2, idioma) : string.Empty;

            if (idioma == 1 && TextosEquipoZh.EsChino)
            {
                // Chino: "刽子手之烈焰长剑" (complemento + adjetivo + base), en una sola linea.
                titulo = comp + adj + baseLimpia;
            }
            else if (idioma == 1)
            {
                titulo = adj + " " + baseLimpia;
                epiteto = comp;
            }
            else
            {
                epiteto = string.IsNullOrEmpty(comp) ? adj : adj + " " + comp;
            }
        }

        if (data != null)
        {
            data.nombreBase = titulo;
            data.epiteto = epiteto;
        }
    }

    // Genero gramatical del arma base para concordar el adjetivo (por clase principal del arma).
    public static bool EsFemenino(IList<int> clasesArma, int idioma)
    {
        int clase = ClasePrincipal(clasesArma);
        if (clase == 4) { return idioma == 0 || idioma == 2; }   // Espada Corta / Espada Curta
        if (clase == 5) { return idioma == 2; }                  // Guantelete (m) / Manopla (f)
        if (clase == 7) { return idioma == 0 || idioma == 2; }   // Alabarda (f) / Alabarda (f)
        return false;
    }

    private static int ClasePrincipal(IList<int> clases)
    {
        if (clases == null) { return -1; }
        for (int i = 0; i < clases.Count; i++)
        {
            if (clases[i] >= 1 && clases[i] <= 7) { return clases[i]; }
        }
        return -1;
    }

    public static List<string> ConstruirLineasDescripcion(ArmaProceduralData data, int idioma)
    {
        List<string> lineas = new List<string>();
        if (data == null) { return lineas; }
        AgregarLineas(data.positivos, idioma, lineas);
        AgregarLineas(data.negativos, idioma, lineas);
        return lineas;
    }

    private static void AgregarLineas(List<ModArmaInstancia> lista, int idioma, List<string> destino)
    {
        if (lista == null) { return; }
        for (int i = 0; i < lista.Count; i++)
        {
            ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(lista[i].id);
            if (def == null) { continue; }
            int tier = Mathf.Clamp(lista[i].tier, 1, 4);
            destino.Add("T" + tier + " - " + def.Descripcion(tier, idioma, lista[i].tag));
        }
    }

    // ------------------------------------------------------------------ Aplicacion sobre el Arma

    public static void AplicarAArma(Arma arma, ArmaProceduralData data)
    {
        if (arma == null || data == null) { return; }

        arma.procedural = data;
        arma.iRareza = data.rareza;
        if (data.precio > 0) { arma.iPrecio = data.precio; }

        // Rasgo de Mejora: el nivel del arma hace que el combate aplique +N Ataque y +5N% de daño (AdministradorEscenas).
        for (int i = 0; i < data.positivos.Count; i++)
        {
            if (data.positivos[i].id == (int)ModArmaId.Mejora) { arma.nivelMejora = Mathf.Clamp(data.positivos[i].tier - 1, 0, 3); }
        }

        if (!data.aplicado)
        {
            data.aplicado = true;
            for (int i = 0; i < data.positivos.Count; i++)
            {
                ModArmaInstancia inst = data.positivos[i];
                int tipo = CatalogoModificadoresArma.TipoDanioElemental(inst.id);
                if (tipo == 0) { continue; }
                ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(inst.id);
                int caras = def != null ? def.V1(Mathf.Clamp(inst.tier, 1, 4)) : 0;
                SumarBonusElemental(arma, tipo, caras);
            }
        }

        int idioma = CatalogoModificadoresArma.IdiomaActual();
        arma.sNombreItem = ConstruirNombre(arma.sNombreItem, data, idioma, EsFemenino(arma.IDClasesQuePuedenUsarEsteItem, idioma));

        // La descripcion visible (tooltip) lista los modificadores en vivo desde arma.procedural
        // (ver ItemTooltipFormatter); aqui solo se deja el texto plano en itemDescripcion.
        List<string> lineas = ConstruirLineasDescripcion(data, idioma);
        if (lineas.Count > 0)
        {
            StringBuilder sb = new StringBuilder(arma.itemDescripcion ?? string.Empty);
            sb.Append("\n");
            for (int i = 0; i < lineas.Count; i++) { sb.Append("\n").Append(lineas[i]); }
            arma.itemDescripcion = sb.ToString();
        }
    }

    private static void SumarBonusElemental(Arma arma, int tipoDanio, int caras)
    {
        switch (tipoDanio)
        {
            case 4: arma.bonusDanioFuegoInicioCombate += caras; break;
            case 5: arma.bonusDanioHieloInicioCombate += caras; break;
            case 6: arma.bonusDanioRayoInicioCombate += caras; break;
            case 7: arma.bonusDanioAcidoInicioCombate += caras; break;
            case 8: arma.bonusDanioArcanoInicioCombate += caras; break;
            case 9: arma.bonusDanioNecroInicioCombate += caras; break;
            case 11: arma.bonusDanioDivinoInicioCombate += caras; break;
        }
    }

    // ------------------------------------------------------------------ Generacion de armas completas

    // Armas base elegibles: la version Comun sin mejora de cada linea de clase (estadisticas fijas por tipo y clase).
    public static List<ItemDatabaseEntry> ObtenerBases(ItemDatabase db)
    {
        List<ItemDatabaseEntry> bases = new List<ItemDatabaseEntry>();
        if (db == null || db.items == null) { return bases; }

        for (int i = 0; i < db.items.Count; i++)
        {
            ItemDatabaseEntry e = db.items[i];
            if (e == null || !e.activo || e.prefab == null || !(e.prefab is Arma)) { continue; }
            if (e.rareza != 0 || e.nivelMejora != 0) { continue; }
            if (string.IsNullOrEmpty(e.id) || e.id.StartsWith("ITEM_SCRIPTS_EQUIPO_ARMAS_", StringComparison.Ordinal)) { continue; } // variantes legacy
            bases.Add(e);
        }
        return bases;
    }

    public static Arma GenerarArma(ItemDatabase db, ItemDatabaseEntry baseEntry, int rareza, System.Random rng)
    {
        if (db == null || baseEntry == null || baseEntry.prefab == null) { return null; }

        List<int> clases = baseEntry.prefab.IDClasesQuePuedenUsarEsteItem;
        ArmaProceduralData data = GenerarDatos(clases, rareza, rng, baseEntry.id, baseEntry.precio, false, false, true);
        return Instanciar(db, data);
    }

    // Arma procedural aleatoria utilizable por el grupo actual, con rareza segun la fase de campaña.
    public static Arma GenerarParaGrupo(ItemDatabase db, System.Random rng, int rarezaMinima = 0)
    {
        return GenerarParaGrupo(db, rng, null, rarezaMinima);
    }

    // En comercio se priorizan bases distintas hasta cubrir todas las que el grupo puede usar.
    public static Arma GenerarParaGrupo(ItemDatabase db, System.Random rng, IList<Item> yaOfrecidos, int rarezaMinima = 0)
    {
        List<ItemDatabaseEntry> bases = ObtenerBases(db);
        List<ItemDatabaseEntry> usables = new List<ItemDatabaseEntry>();
        for (int i = 0; i < bases.Count; i++)
        {
            if (ClaseUsableEnGrupo(bases[i].prefab)) { usables.Add(bases[i]); }
        }
        if (usables.Count == 0) { return null; }

        if (yaOfrecidos != null && yaOfrecidos.Count > 0)
        {
            var idsOfrecidos = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < yaOfrecidos.Count; i++)
            {
                if (!(yaOfrecidos[i] is Arma arma) || arma == null) { continue; }
                string id = arma.procedural?.baseItemId;
                if (string.IsNullOrEmpty(id))
                {
                    id = arma.GetPersistentItemId();
                    if (!string.IsNullOrEmpty(id) && EsCodigoProcedural(id))
                    {
                        id = id.Substring(0, id.IndexOf(MarcaCodec, StringComparison.Ordinal));
                    }
                }
                if (!string.IsNullOrEmpty(id)) { idsOfrecidos.Add(id); }
            }

            var nuevas = usables.FindAll(baseItem => !idsOfrecidos.Contains(baseItem.id));
            if (nuevas.Count > 0) { usables = nuevas; }
        }

        ItemDatabaseEntry baseElegida = usables[rng.Next(usables.Count)];
        int rareza = Mathf.Max(rarezaMinima, TirarRareza(ObtenerFaseActual(), rng));
        return GenerarArma(db, baseElegida, rareza, rng);
    }

    private static bool ClaseUsableEnGrupo(Item item)
    {
        if (item == null) { return false; }
        if (item.UsaTodasLasClases()) { return true; }

        CampaignManager camp = CampaignManager.Instance;
        if (camp == null || camp.scMenuPersonajes == null || camp.scMenuPersonajes.listaPersonajes == null) { return false; }
        foreach (Personaje p in camp.scMenuPersonajes.listaPersonajes)
        {
            if (p != null && item.PuedeUsarClase(p.IDClase)) { return true; }
        }
        return false;
    }

    // Crea la instancia a partir del prefab base y le aplica los datos procedurales.
    public static Arma Instanciar(ItemDatabase db, ArmaProceduralData data)
    {
        if (db == null || data == null || string.IsNullOrWhiteSpace(data.baseItemId)) { return null; }

        ItemDatabaseEntry entry = db.BuscarPorId(data.baseItemId);
        if (entry == null || entry.prefab == null) { return null; }

        Arma arma = UnityEngine.Object.Instantiate(entry.prefab) as Arma;
        if (arma == null) { return null; }

        AplicarAArma(arma, data);
        arma.SetPersistentItemId(Codificar(data));
        return arma;
    }

    // ------------------------------------------------------------------ Persistencia (codec compatible con ids de texto)
    // Formato: <idBase>#P1|<rareza>|<id>:<tier>[:<tag>],<id>:<tier>[:<tag>]|<idNeg>:<tier>|<nombreA>|<nombreB>|<precio>

    private const string MarcaCodec = "#P1|";

    public static bool EsCodigoProcedural(string itemId)
    {
        return !string.IsNullOrEmpty(itemId) && itemId.IndexOf(MarcaCodec, StringComparison.Ordinal) > 0;
    }

    public static string Codificar(ArmaProceduralData data)
    {
        if (data == null || string.IsNullOrEmpty(data.baseItemId)) { return string.Empty; }
        StringBuilder sb = new StringBuilder();
        sb.Append(data.baseItemId).Append(MarcaCodec);
        sb.Append(data.rareza).Append('|');
        sb.Append(CodificarLista(data.positivos)).Append('|');
        sb.Append(CodificarLista(data.negativos)).Append('|');
        sb.Append(data.nombreA).Append('|');
        sb.Append(data.nombreB).Append('|');
        sb.Append(data.precio);
        return sb.ToString();
    }

    private static string CodificarLista(List<ModArmaInstancia> lista)
    {
        if (lista == null || lista.Count == 0) { return string.Empty; }
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < lista.Count; i++)
        {
            if (i > 0) { sb.Append(','); }
            sb.Append(lista[i].id).Append(':').Append(lista[i].tier);
            if (!string.IsNullOrEmpty(lista[i].tag)) { sb.Append(':').Append(lista[i].tag); }
        }
        return sb.ToString();
    }

    public static ArmaProceduralData Decodificar(string itemId)
    {
        if (!EsCodigoProcedural(itemId)) { return null; }

        int marca = itemId.IndexOf(MarcaCodec, StringComparison.Ordinal);
        string baseId = itemId.Substring(0, marca);
        string[] partes = itemId.Substring(marca + MarcaCodec.Length).Split('|');
        if (partes.Length < 6) { return null; }

        ArmaProceduralData data = new ArmaProceduralData();
        data.baseItemId = baseId;
        if (!int.TryParse(partes[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.rareza)) { return null; }
        data.rareza = Mathf.Clamp(data.rareza, 0, 5);
        DecodificarLista(partes[1], data.positivos);
        DecodificarLista(partes[2], data.negativos);
        int.TryParse(partes[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.nombreA);
        int.TryParse(partes[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.nombreB);
        int.TryParse(partes[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out data.precio);
        return data;
    }

    private static void DecodificarLista(string texto, List<ModArmaInstancia> destino)
    {
        if (string.IsNullOrEmpty(texto)) { return; }
        string[] items = texto.Split(',');
        for (int i = 0; i < items.Length; i++)
        {
            string[] par = items[i].Split(':');
            int id, tier;
            if (par.Length < 2 || par.Length > 3) { continue; }
            if (!int.TryParse(par[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) { continue; }
            if (!int.TryParse(par[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out tier)) { continue; }
            destino.Add(new ModArmaInstancia(id, Mathf.Clamp(tier, 1, 4), par.Length == 3 ? par[2] : null));
        }
    }
}
