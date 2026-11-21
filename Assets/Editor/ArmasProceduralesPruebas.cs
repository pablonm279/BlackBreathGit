using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Pruebas del generador de armas procedurales (logica pura, sin escena). Menu: Tools/Armas Procedurales/Ejecutar pruebas.
public static class ArmasProceduralesPruebas
{
    [MenuItem("Tools/Armas Procedurales/Ejecutar pruebas")]
    public static void EjecutarMenu()
    {
        string informe = Ejecutar();
        Debug.Log(informe);
    }

    public static string Ejecutar()
    {
        StringBuilder log = new StringBuilder();
        int fallos = 0;
        Action<bool, string> check = (ok, msg) =>
        {
            if (!ok) { fallos++; log.AppendLine("FALLO: " + msg); }
        };

        const int N = 20000;
        List<int>[] conjuntosClase =
        {
            new List<int> { 1 }, new List<int> { 2 }, new List<int> { 3 }, new List<int> { 4 },
            new List<int> { 5 }, new List<int> { 6 }, new List<int>()
        };

        // 1) Invariantes de generacion
        int[] presupuesto = { 0, 1, 2, 4 };
        int[] patronEpico = new int[5]; // 4 | 3+1 | 2+2 | 2+1+1 | 1+1+1+1
        System.Random rng = new System.Random(12345);
        int contraataquesIndebidos = 0, contraataquesVistos = 0;
        for (int c = 0; c < conjuntosClase.Length; c++)
        {
            for (int rareza = 0; rareza <= 3; rareza++)
            {
                for (int n = 0; n < N; n++)
                {
                    ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(conjuntosClase[c], rareza, rng, "BASE", 100);
                    int suma = 0;
                    HashSet<int> ids = new HashSet<int>();
                    int elementales = 0;
                    List<int> tiers = new List<int>();
                    for (int i = 0; i < d.positivos.Count; i++)
                    {
                        ModArmaInstancia m = d.positivos[i];
                        suma += m.tier;
                        tiers.Add(m.tier);
                        check(ids.Add(m.id), "modificador repetido " + m.id);
                        ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(m.id);
                        check(def != null, "id desconocido " + m.id);
                        if (def == null) { continue; }
                        check(m.tier >= def.tierMinimo, "tier " + m.tier + " bajo el minimo de " + m.id);
                        if (def.grupoExclusivo == 1) { elementales++; }
                        if (m.id == (int)ModArmaId.Contraataque)
                        {
                            contraataquesVistos++;
                            bool permitido = conjuntosClase[c].Contains(1) || conjuntosClase[c].Contains(6);
                            if (!permitido) { contraataquesIndebidos++; }
                        }
                    }
                    check(suma == presupuesto[rareza], "presupuesto " + suma + " != " + presupuesto[rareza] + " (rareza " + rareza + ")");
                    check(elementales <= 1, "mas de un elemental");
                    check(d.precio > 0, "precio no positivo");
                    // nombres: son los de mayor tier
                    if (d.positivos.Count > 0)
                    {
                        int maxTier = 0;
                        for (int i = 0; i < d.positivos.Count; i++) { maxTier = Math.Max(maxTier, d.positivos[i].tier); }
                        ModArmaInstancia a = d.positivos.Find(x => x.id == d.nombreA);
                        check(a != null && a.tier == maxTier, "nombreA no es de mayor tier");
                        if (d.positivos.Count > 1) { check(d.nombreB != 0 && d.nombreB != d.nombreA, "nombreB invalido"); }
                    }
                    else { check(d.nombreA == 0, "nombre sin modificadores"); }

                    if (rareza == 3 && c == 6)
                    {
                        tiers.Sort(); tiers.Reverse();
                        if (tiers.Count == 1 && tiers[0] == 4) { patronEpico[0]++; }
                        else if (tiers.Count == 2 && tiers[0] == 3) { patronEpico[1]++; }
                        else if (tiers.Count == 2 && tiers[0] == 2) { patronEpico[2]++; }
                        else if (tiers.Count == 3) { patronEpico[3]++; }
                        else if (tiers.Count == 4) { patronEpico[4]++; }
                    }
                }
            }
        }
        check(contraataquesIndebidos == 0, "Contraataque generado en clase no permitida: " + contraataquesIndebidos);
        check(contraataquesVistos > 0, "Contraataque nunca generado en clases 1/6");
        float[] esperado = { 40, 25, 20, 10, 5 };
        log.Append("Epico (arma sin clase) % -> ");
        for (int i = 0; i < 5; i++)
        {
            float pct = patronEpico[i] * 100f / N;
            log.Append(pct.ToString("F1")).Append(" (esp ").Append(esperado[i]).Append(")  ");
            check(Mathf.Abs(pct - esperado[i]) < 2f, "reparto epico fuera de rango en patron " + i);
        }
        log.AppendLine();

        // Ruptura / Golpe preciso nunca en T1 ya cubierto por tierMinimo; frecuencia de elegibilidad uniforme:
        Dictionary<int, int> frecuenciaT1 = new Dictionary<int, int>();
        System.Random rng2 = new System.Random(777);
        for (int n = 0; n < 200000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 1, rng2, "B", 10);
            int id = d.positivos[0].id;
            int cnt; frecuenciaT1.TryGetValue(id, out cnt); frecuenciaT1[id] = cnt + 1;
        }
        int elegiblesT1 = 0;
        foreach (ModificadorArmaDefinicion def in CatalogoModificadoresArma.Positivos)
        {
            if (def.tierMinimo <= 1 && def.EsElegibleParaClases(new List<int>())) { elegiblesT1++; }
        }
        float esp = 200000f / elegiblesT1;
        foreach (KeyValuePair<int, int> kv in frecuenciaT1)
        {
            check(Mathf.Abs(kv.Value - esp) < esp * 0.12f, "T1 no uniforme id " + kv.Key + ": " + kv.Value + " vs " + esp);
        }
        check(!frecuenciaT1.ContainsKey((int)ModArmaId.Ruptura) && !frecuenciaT1.ContainsKey((int)ModArmaId.GolpePreciso), "Ruptura/Golpe preciso en T1");
        log.AppendLine("Pool T1 (sin clase): " + elegiblesT1 + " modificadores elegibles, " + frecuenciaT1.Count + " vistos.");

        // 2) Rareza por fase
        float[][] objetivo = { new float[] { 65, 28, 6, 1 }, new float[] { 35, 45, 17, 3 }, new float[] { 15, 40, 35, 10 } };
        System.Random rng3 = new System.Random(99);
        for (int fase = 1; fase <= 3; fase++)
        {
            int[] cuenta = new int[4];
            for (int n = 0; n < 100000; n++) { cuenta[GeneradorArmasProcedurales.TirarRareza(fase, rng3)]++; }
            for (int r = 0; r < 4; r++)
            {
                float pct = cuenta[r] / 1000f;
                check(Mathf.Abs(pct - objetivo[fase - 1][r]) < 1f, "rareza fase " + fase + " r" + r + " = " + pct);
            }
        }

        // 3) Cada modificador x tier: compila, describe y nombra en los 3 idiomas
        foreach (ModificadorArmaDefinicion def in CatalogoModificadoresArma.Positivos)
        {
            for (int tier = def.tierMinimo; tier <= 4; tier++)
            {
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                def.Compilar(fx, tier, def.RequiereTag ? TagsCombate.Todos[0] : null);
                bool algo = fx.TieneAlgo() || Array.IndexOf(fx.elementoCritico, true) >= 0;
                // Ruptura/Preciso T1 no existen; Impactos con valor 0 no aplican
                check(algo, "modificador " + def.id + " T" + tier + " no produce efecto");
                for (int idioma = 0; idioma < 3; idioma++)
                {
                    check(!string.IsNullOrEmpty(def.Descripcion(tier, idioma, def.RequiereTag ? TagsCombate.Todos[0] : null)), "descripcion vacia " + def.id + " idioma " + idioma);
                    for (int parte = 0; parte < 3; parte++)
                    {
                        check(!string.IsNullOrEmpty(def.Nombre(parte, idioma)), "nombre vacio " + def.id + " p" + parte + " i" + idioma);
                    }
                }
            }
        }
        check(CatalogoModificadoresArma.Positivos.Count == 44, "catalogo debe tener 44 modificadores, tiene " + CatalogoModificadoresArma.Positivos.Count);

        // Armadura: Resistencia Magica T1..T4 = 10/15/20/25 %, fuera del pool de armas
        ModificadorArmaDefinicion rm = CatalogoModificadoresArma.Obtener((int)ModArmaduraId.ResistenciaMagica);
        check(rm != null && CatalogoModificadoresArma.PositivosArmadura.Count == 40, "falta modificador de armadura RM o el catalogo de armaduras no tiene 40 entradas");
        int[] rmEsperado = { 10, 15, 20, 25 };
        for (int t = 1; t <= 4; t++)
        {
            EfectosArmaCompilados fxRm = new EfectosArmaCompilados();
            rm.Compilar(fxRm, t);
            check(fxRm.resistenciaMagicaPct == rmEsperado[t - 1], "RM armadura T" + t);
        }
        bool enPoolArmas = false; foreach (ModificadorArmaDefinicion dp in CatalogoModificadoresArma.Positivos) { if (dp.id == rm.id) { enPoolArmas = true; } }
        check(!enPoolArmas, "RM de armadura no debe estar en el pool de armas");

        // Valores puntuales de la tabla de diseño
        EfectosArmaCompilados f;
        f = Comp(ModArmaId.RangoCritico, 3); check(f.critDado == 3, "rango critico T3");
        f = Comp(ModArmaId.Ruptura, 4); check(f.ruptura == 3, "ruptura T4");
        f = Comp(ModArmaId.ImpactoParalizante, 2);
        check(f.impactos.Count == 1 && f.impactos[0].dificultadSalvacion == 10 && f.impactos[0].stacksAturdido == 1 && f.impactos[0].tipoTiradaSalvacion == 1, "paralizante T2 DC 12-2");
        f = Comp(ModArmaId.ImpactoPerturbador, 3);
        check(f.impactos[0].dificultadSalvacion == 12 && f.impactos[0].modTSMental == -3 && f.impactos[0].reduccionAPPorTurno == 2, "perturbador T3");
        f = Comp(ModArmaId.GolpeExpuesto, 4);
        check(f.impactos[0].dificultadSalvacion == 16 && f.impactos[0].modDefensa == -2 && f.impactos[0].tipoTiradaSalvacion == 2, "expuesto T4");
        f = Comp(ModArmaId.Sangrado, 4);
        check(f.impactos[0].probabilidadAplicar == 35 && f.impactos[0].stacksSangrado == 8 && !f.impactos[0].requiereTiradaSalvacion, "sangrado T4");

        // 4) Codec ida y vuelta
        System.Random rng4 = new System.Random(5);
        for (int n = 0; n < 5000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int> { 6 }, rng4.Next(4), rng4, "ITEM_X_ARMAESTOQUE", 50);
            string cod = GeneradorArmasProcedurales.Codificar(d);
            check(GeneradorArmasProcedurales.EsCodigoProcedural(cod), "codigo no reconocido");
            ArmaProceduralData r = GeneradorArmasProcedurales.Decodificar(cod);
            check(r != null && GeneradorArmasProcedurales.Codificar(r) == cod, "codec roundtrip " + cod);
        }
        check(!GeneradorArmasProcedurales.EsCodigoProcedural("ITEM_SCRIPTS_CLASES_CABALLERO_X"), "id normal confundido con procedural");

        // 5) Modificador negativo: +1 presupuesto, ~20%, sin contradicciones. Se registra uno temporal y se retira.
        ModificadorArmaDefinicion neg = new ModificadorArmaDefinicion
        {
            id = 1001,
            conflictos = new[] { (int)ModArmaId.Ataque },
            v1 = new[] { 1, 1, 1, 1 },
            compilar = (fx, a, b, c) => fx.ataque -= a
        };
        neg.nombres[0] = neg.nombres[1] = neg.nombres[2] = "x|x|x";
        neg.descripciones[0] = neg.descripciones[1] = neg.descripciones[2] = "-{0} Ataque";
        CatalogoModificadoresArma.RegistrarNegativo(neg);
        try
        {
            System.Random rng5 = new System.Random(31);
            int conNeg = 0; int total = 40000;
            for (int n = 0; n < total; n++)
            {
                ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 3, rng5, "B", 10);
                if (d.negativos.Count > 0)
                {
                    conNeg++;
                    int suma = 0; foreach (ModArmaInstancia m in d.positivos) { suma += m.tier; }
                    check(suma == 5, "presupuesto con negativo debe ser 5, es " + suma);
                    check(!d.positivos.Exists(m => m.id == (int)ModArmaId.Ataque), "contradiccion con negativo");
                }
            }
            float pctNeg = conNeg * 100f / total;
            check(Mathf.Abs(pctNeg - 20f) < 1.5f, "porcentaje de negativos " + pctNeg);
            log.AppendLine("Negativos: " + pctNeg.ToString("F1") + "%");
        }
        finally
        {
            RetirarNegativo(1001);
        }

        PruebasContraTag(log, check);

        log.Insert(0, fallos == 0 ? "ARMAS PROCEDURALES: TODAS LAS PRUEBAS OK\n" : "ARMAS PROCEDURALES: " + fallos + " FALLOS\n");
        return log.ToString();
    }

    // ---------------------------------------------------------------- Modificadores "contra tag" (arma y armadura)

    private static Unidad CrearUnidad(string nombre, params string[] tags)
    {
        GameObject go = new GameObject(nombre);
        go.hideFlags = HideFlags.HideAndDontSave;
        Unidad u = go.AddComponent<Unidad>(); // en modo edicion no corre Awake
        u.tags = new List<string>(tags);
        return u;
    }

    private static int MitigarReal(Unidad defensor, Unidad causante, int danio, int tipo, bool critico)
    {
        MethodInfo m = typeof(Unidad).GetMethod("AplicarMitigacionDefensivaAlDanioRecibido", BindingFlags.NonPublic | BindingFlags.Instance);
        object[] args = { tipo, critico, danio, 0, 0, causante, default(ContextoHabilidadAtacante) };
        m.Invoke(defensor, args);
        return (int)args[2];
    }

    private static void PruebasContraTag(StringBuilder log, Action<bool, string> check)
    {
        string[] nombres = { "Jefe", "Planta", "Fey", "Nomuerto", "Etereo", "Animal", "Humanoide", "Constructo", "Criatura",
            "Corrupto", "Bestia", "Volador", "Gigante", "Kale'Tav", "Zarkil", "Demonio", "Dragon" };
        check(TagsCombate.Todos.Length == nombres.Length, "TagsCombate.Todos debe tener " + nombres.Length + " tags");
        for (int i = 0; i < nombres.Length; i++) { check(Array.IndexOf(TagsCombate.Todos, nombres[i]) >= 0, "falta el tag " + nombres[i]); }

        // Valores por nivel
        int[] ataque = { 1, 1, 2, 2 };
        int[] danio = { 10, 15, 20, 25 };
        int[] reduccion = { 15, 20, 25, 30 };
        for (int tier = 1; tier <= 4; tier++)
        {
            EfectosArmaCompilados fa = new EfectosArmaCompilados();
            CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioContraTag).Compilar(fa, tier, "Fey");
            check(fa.bonusContraTag.Count == 1 && fa.bonusContraTag[0].tag == "Fey"
                && fa.bonusContraTag[0].ataque == ataque[tier - 1] && fa.bonusContraTag[0].danioPct == danio[tier - 1], "arma contra tag T" + tier);
            check(fa.ataque == 0 && fa.danioFisicoPct == 0, "arma contra tag no debe tocar stats globales T" + tier);

            EfectosArmaCompilados fr = new EfectosArmaCompilados();
            CatalogoModificadoresArma.Obtener((int)ModArmaduraId.ReduccionContraTag).Compilar(fr, tier, "Dragon");
            check(fr.reduccionContraTag.Count == 1 && fr.reduccionContraTag[0].tag == "Dragon" && fr.reduccionContraTag[0].pct == reduccion[tier - 1], "armadura contra tag T" + tier);

            for (int idioma = 0; idioma < 3; idioma++)
            {
                string da = CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioContraTag).Descripcion(tier, idioma, "Kale'Tav");
                string dr = CatalogoModificadoresArma.Obtener((int)ModArmaduraId.ReduccionContraTag).Descripcion(tier, idioma, "Kale'Tav");
                check(da.Contains("Kale'Tav") && da.Contains("+" + ataque[tier - 1]) && da.Contains(danio[tier - 1] + "%"), "descripcion arma T" + tier + " i" + idioma + ": " + da);
                check(dr.Contains("Kale'Tav") && dr.Contains(reduccion[tier - 1] + "%"), "descripcion armadura T" + tier + " i" + idioma + ": " + dr);
            }
        }

        // Sin tag no hay efecto
        EfectosArmaCompilados fx0 = new EfectosArmaCompilados();
        CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioContraTag).Compilar(fx0, 4, null);
        check(fx0.bonusContraTag.Count == 0, "sin tag no debe compilar");

        // Generador: todo modificador contra tag generado lleva un tag valido; el codec lo conserva
        System.Random rng = new System.Random(2024);
        int vistos = 0;
        for (int n = 0; n < 20000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 3, rng, "BASE_X", 100);
            foreach (ModArmaInstancia m in d.positivos)
            {
                if (m.id != (int)ModArmaId.DanioContraTag) { continue; }
                vistos++;
                check(TagsCombate.EsValido(m.tag), "contra tag sin tag valido: " + m.tag);
            }
            ArmaProceduralData r = GeneradorArmasProcedurales.Decodificar(GeneradorArmasProcedurales.Codificar(d));
            check(r != null && GeneradorArmasProcedurales.Codificar(r) == GeneradorArmasProcedurales.Codificar(d), "codec con tag");
        }
        check(vistos > 0, "DanioContraTag nunca generado");
        ArmaProceduralData fijo = new ArmaProceduralData { baseItemId = "B" };
        fijo.positivos.Add(new ModArmaInstancia((int)ModArmaId.DanioContraTag, 3, "Kale'Tav"));
        ArmaProceduralData fijoR = GeneradorArmasProcedurales.Decodificar(GeneradorArmasProcedurales.Codificar(fijo));
        check(fijoR != null && fijoR.positivos.Count == 1 && fijoR.positivos[0].tag == "Kale'Tav" && fijoR.positivos[0].tier == 3, "codec conserva Kale'Tav");
        // compatibilidad: codigo viejo sin tag
        ArmaProceduralData viejo = GeneradorArmasProcedurales.Decodificar("B#P1|1|2:1||2|0|50");
        check(viejo != null && viejo.positivos.Count == 1 && string.IsNullOrEmpty(viejo.positivos[0].tag), "codec viejo sin tag");

        // ---- Calculo real de combate (objetos Unidad sin escena)
        List<UnityEngine.Object> aLimpiar = new List<UnityEngine.Object>();
        try
        {
            Unidad atacante = CrearUnidad("Atacante");
            Unidad conTag = CrearUnidad("ObjetivoFey", "Fey");
            Unidad variosTags = CrearUnidad("ObjetivoVarios", "Humanoide", "Corrupto", "Fey", "Fey");
            Unidad sinTag = CrearUnidad("ObjetivoSinTag", "Humanoide");
            aLimpiar.AddRange(new UnityEngine.Object[] { atacante.gameObject, conTag.gameObject, variosTags.gameObject, sinTag.gameObject });

            for (int tier = 1; tier <= 4; tier++)
            {
                ModificadoresArmaUnidad m = atacante.gameObject.GetComponent<ModificadoresArmaUnidad>();
                if (m == null) { m = atacante.gameObject.AddComponent<ModificadoresArmaUnidad>(); }
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioContraTag).Compilar(fx, tier, "Fey");
                m.fx = fx;
                atacante.modsArma = m;

                check(ModificadoresArmaUnidad.BonusAtaqueContraTag(atacante, conTag) == ataque[tier - 1], "ataque contra tag T" + tier);
                check(ModificadoresArmaUnidad.BonusAtaqueContraTag(atacante, variosTags) == ataque[tier - 1], "ataque no se duplica con varios tags / tag repetido T" + tier);
                check(ModificadoresArmaUnidad.BonusAtaqueContraTag(atacante, sinTag) == 0, "ataque sin el tag T" + tier);

                ContextoGolpeArma ctx = new ContextoGolpeArma { valido = true };
                float esperado = 100f * (1f + danio[tier - 1] / 100f);
                float conT = ModificadoresArmaUnidad.AjustarDanioEntrante(ctx, atacante, conTag, 100f, 1, false);
                float variosT = ModificadoresArmaUnidad.AjustarDanioEntrante(ctx, atacante, variosTags, 100f, 1, false);
                float sinT = ModificadoresArmaUnidad.AjustarDanioEntrante(ctx, atacante, sinTag, 100f, 1, false);
                check(Mathf.Abs(conT - esperado) < 0.01f, "daño contra tag T" + tier + ": " + conT);
                check(Mathf.Abs(variosT - esperado) < 0.01f, "daño no se duplica con varios tags T" + tier + ": " + variosT);
                check(Mathf.Abs(sinT - 100f) < 0.01f, "daño sin el tag T" + tier + ": " + sinT);
                check(Mathf.Abs(ModificadoresArmaUnidad.AjustarDanioEntrante(ctx, atacante, conTag, 100f, 5, false) - esperado) < 0.01f, "el % aplica a todo tipo de daño T" + tier);
            }

            // Se acumula (suma) con otros porcentajes del arma, una sola vez sobre el daño
            {
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioContraTag).Compilar(fx, 4, "Fey");     // +25%
                CatalogoModificadoresArma.Obtener((int)ModArmaId.DanioFisico).Compilar(fx, 1);                // +10% fisico
                atacante.modsArma.fx = fx;
                float acum = ModificadoresArmaUnidad.AjustarDanioEntrante(new ContextoGolpeArma { valido = true }, atacante, conTag, 100f, 1, false);
                check(Mathf.Abs(acum - 135f) < 0.01f, "porcentajes aditivos (esperado 135): " + acum);
            }

            // Armadura: comprueba los tags del ATACANTE, no los del portador
            Unidad portador = CrearUnidad("Portador", "Fey"); // el portador tiene el tag: no debe contar
            Unidad bruto = CrearUnidad("AtacanteFey", "Fey");
            Unidad multiple = CrearUnidad("AtacanteVarios", "Humanoide", "Fey", "Fey", "Corrupto");
            Unidad otro = CrearUnidad("AtacanteOtro", "Humanoide");
            aLimpiar.AddRange(new UnityEngine.Object[] { portador.gameObject, bruto.gameObject, multiple.gameObject, otro.gameObject });

            for (int tier = 1; tier <= 4; tier++)
            {
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                CatalogoModificadoresArma.Obtener((int)ModArmaduraId.ReduccionContraTag).Compilar(fx, tier, "Fey");
                portador.reduccionesContraTag = fx.reduccionContraTag;
                portador.reduccionDanioRecibidoPorcentaje = 0;
                int pct = reduccion[tier - 1];
                int esperado = 100 - Mathf.RoundToInt(100 * (pct / 100f));

                check(MitigarReal(portador, bruto, 100, 1, false) == esperado, "armadura vs atacante con tag T" + tier);
                check(MitigarReal(portador, multiple, 100, 1, false) == esperado, "armadura no se duplica con varios tags T" + tier);
                check(MitigarReal(portador, otro, 100, 1, false) == 100, "armadura vs atacante sin tag T" + tier);
                check(MitigarReal(portador, null, 100, 1, false) == 100, "armadura sin atacante T" + tier);
                check(MitigarReal(portador, portador, 100, 1, false) == 100, "armadura no aplica a si mismo T" + tier);
                check(MitigarReal(portador, bruto, 100, 10, false) == 100, "daño verdadero no se reduce T" + tier);

                // Acumulacion con la reduccion global existente: se suman los % y se redondea una sola vez
                portador.reduccionDanioRecibidoPorcentaje = 10;
                int sumado = 100 - Mathf.RoundToInt(100 * ((pct + 10) / 100f));
                check(MitigarReal(portador, bruto, 100, 1, false) == sumado, "armadura + reduccion global T" + tier);
                check(MitigarReal(portador, otro, 100, 1, false) == 90, "solo reduccion global sin tag T" + tier);
                // Redondeo con un solo Round sobre la suma
                portador.reduccionDanioRecibidoPorcentaje = 0;
                int r7 = 7 - Mathf.RoundToInt(7 * (pct / 100f));
                check(MitigarReal(portador, bruto, 7, 1, false) == r7, "redondeo T" + tier);
            }

            // Bandos opuestos: el efecto no rige entre aliados
            Casilla cA = new GameObject("cA").AddComponent<Casilla>(); cA.lado = 0;
            Casilla cB = new GameObject("cB").AddComponent<Casilla>(); cB.lado = 0;
            Casilla cC = new GameObject("cC").AddComponent<Casilla>(); cC.lado = 1;
            aLimpiar.AddRange(new UnityEngine.Object[] { cA.gameObject, cB.gameObject, cC.gameObject });
            portador.CasillaPosicion = cA; bruto.CasillaPosicion = cB;
            portador.reduccionesContraTag = new List<ReduccionContraTagFx> { new ReduccionContraTagFx { tag = "Fey", pct = 30 } };
            check(ModificadoresArmaUnidad.ReduccionContraTagAtacante(portador, bruto) == 0, "armadura no aplica a aliados");
            bruto.CasillaPosicion = cC;
            check(ModificadoresArmaUnidad.ReduccionContraTagAtacante(portador, bruto) == 30, "armadura aplica a enemigos");
        }
        finally
        {
            for (int i = 0; i < aLimpiar.Count; i++) { UnityEngine.Object.DestroyImmediate(aLimpiar[i]); }
        }
    }

    private static EfectosArmaCompilados Comp(ModArmaId id, int tier)
    {
        EfectosArmaCompilados fx = new EfectosArmaCompilados();
        CatalogoModificadoresArma.Obtener((int)id).Compilar(fx, tier);
        return fx;
    }

    private static void RetirarNegativo(int id)
    {
        BindingFlags f = BindingFlags.NonPublic | BindingFlags.Static;
        Type t = typeof(CatalogoModificadoresArma);
        List<ModificadorArmaDefinicion> negs = (List<ModificadorArmaDefinicion>)t.GetField("negativos", f).GetValue(null);
        Dictionary<int, ModificadorArmaDefinicion> porId = (Dictionary<int, ModificadorArmaDefinicion>)t.GetField("porId", f).GetValue(null);
        negs.RemoveAll(d => d.id == id);
        porId.Remove(id);
    }
}
