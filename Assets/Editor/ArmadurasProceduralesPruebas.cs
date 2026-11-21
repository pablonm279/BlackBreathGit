using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Pruebas de los modificadores procedurales de armaduras (logica pura, sin escena de combate).
// Menu: Tools/Armaduras Procedurales/Ejecutar pruebas.
public static class ArmadurasProceduralesPruebas
{
    [MenuItem("Tools/Armaduras Procedurales/Ejecutar pruebas")]
    public static void EjecutarMenu()
    {
        string informe = Ejecutar();
        Debug.Log(informe);
    }

    private static EfectosArmaCompilados Comp(ModArmaduraId id, int tier, string tag = null)
    {
        EfectosArmaCompilados fx = new EfectosArmaCompilados();
        ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener((int)id);
        if (def != null) { def.Compilar(fx, tier, tag); }
        return fx;
    }

    private static Unidad CrearUnidad(string nombre, float hp)
    {
        GameObject go = new GameObject(nombre);
        go.hideFlags = HideFlags.HideAndDontSave;
        Unidad u = go.AddComponent<Unidad>(); // en modo edicion no corre Awake
        u.mod_maxHP = hp;
        u.HP_actual = hp;
        return u;
    }

    private static int Mitigar(Unidad defensor, int danio, int tipo, bool critico, ContextoHabilidadAtacante ctx)
    {
        MethodInfo m = typeof(Unidad).GetMethod("AplicarMitigacionDefensivaAlDanioRecibido", BindingFlags.NonPublic | BindingFlags.Instance);
        object[] args = { tipo, critico, danio, 0, 0, null, ctx };
        m.Invoke(defensor, args);
        return (int)args[2];
    }

    private static void PruebasConUnidad(Action<bool, string> check)
    {
        List<GameObject> limpiar = new List<GameObject>();
        try
        {
            // Defensa desesperada (< 50% estricto) y Ultimo bastion (< 25% estricto): se activan y desactivan solos.
            Unidad u = CrearUnidad("UnidadPruebaA", 100f); limpiar.Add(u.gameObject);
            EfectosArmaCompilados fx = new EfectosArmaCompilados { defensaDesesperada = 3, ultimoBastionPct = 20 };
            ModificadoresArmaduraUnidad.Configurar(u, fx);
            check(u.modsArmadura != null, "Configurar no creo el componente");
            ContextoHabilidadAtacante nada = default(ContextoHabilidadAtacante);
            u.HP_actual = 100f; check(u.modsArmadura.BonusDefensaDesesperada() == 0, "defensa desesperada con vida llena");
            u.HP_actual = 50f; check(u.modsArmadura.BonusDefensaDesesperada() == 0, "defensa desesperada exactamente al 50% (debe ser estricto)");
            u.HP_actual = 49f; check(u.modsArmadura.BonusDefensaDesesperada() == 3, "defensa desesperada al 49%");
            u.HP_actual = 100f; check(u.modsArmadura.BonusDefensaDesesperada() == 0, "defensa desesperada no se desactivo");
            u.HP_actual = 25f; check(u.modsArmadura.ReduccionPorcentual(1, nada) == 0, "ultimo bastion exactamente al 25% (debe ser estricto)");
            u.HP_actual = 24f; check(u.modsArmadura.ReduccionPorcentual(1, nada) == 20, "ultimo bastion al 24%");
            u.HP_actual = 24f; check(Mitigar(u, 100, 1, false, nada) == 80, "ultimo bastion reduce 20% del daño");

            // Segunda oportunidad: una sola vez por combate, deja 1 de Vida.
            Unidad s = CrearUnidad("UnidadPruebaB", 100f); limpiar.Add(s.gameObject);
            ModificadoresArmaduraUnidad.Configurar(s, new EfectosArmaCompilados { segundaOportunidad = true });
            s.HP_actual = 10f;
            int danio = 15;
            check(s.modsArmadura.IntentarSegundaOportunidad(ref danio) && danio == 9, "segunda oportunidad no salvo (daño " + danio + ")");
            danio = 15;
            check(!s.modsArmadura.IntentarSegundaOportunidad(ref danio) && danio == 15, "segunda oportunidad se activo dos veces");
            ModificadoresArmaduraUnidad.Configurar(s, new EfectosArmaCompilados { segundaOportunidad = true }); // reconfigurar reinicia el combate
            s.HP_actual = 10f; danio = 5;
            check(!s.modsArmadura.IntentarSegundaOportunidad(ref danio), "segunda oportunidad se activo sin daño letal");

            // Reducciones con contexto de ataque y proteccion adaptativa (3 acumulaciones maximo, se suma a la reduccion global).
            Unidad a = CrearUnidad("UnidadPruebaC", 100f); limpiar.Add(a.gameObject);
            ModificadoresArmaduraUnidad.Configurar(a, new EfectosArmaCompilados { resFisicaPct = 10, protCuerpoACuerpoPct = 20, adaptativaPctPorAcumulacion = 4, adaptativaPctMax = 12 });
            ContextoHabilidadAtacante melee = new ContextoHabilidadAtacante { valido = true, melee = true };
            check(Mitigar(a, 100, 1, false, melee) == 70, "fisica + cuerpo a cuerpo sobre 100 de daño");
            check(Mitigar(a, 100, 10, false, melee) == 100, "el daño verdadero no se reduce");
            for (int i = 0; i < 5; i++) { a.modsArmadura.AlRecibirDanioReal(null, 10, false, 1); }
            check(Mitigar(a, 100, 1, false, melee) == 58, "adaptativa debe quedar en 3 acumulaciones (12%): 100 - 10 - 20 - 12");
            a.modsArmadura.AlRecibirDanioReal(null, 10, true, 1); // daño reflejado: no suma ni genera nada
            ModificadoresArmaduraUnidad.Configurar(a, new EfectosArmaCompilados { resFisicaPct = 10, protCuerpoACuerpoPct = 20, adaptativaPctPorAcumulacion = 4, adaptativaPctMax = 12 });
            check(Mitigar(a, 100, 1, false, melee) == 70, "las acumulaciones deben reiniciarse con el combate");

            // Resistencia elemental general: (20 - 6) x 0.75 = 10.5, despues de la resistencia directa.
            Unidad e = CrearUnidad("UnidadPruebaD", 100f); limpiar.Add(e.gameObject);
            ModificadoresArmaduraUnidad.Configurar(e, new EfectosArmaCompilados { resElementalGeneralPct = 25 });
            MethodInfo gen = typeof(Unidad).GetMethod("AplicarResistenciaElementalGeneral", BindingFlags.NonPublic | BindingFlags.Instance);
            check(Mathf.Abs((float)gen.Invoke(e, new object[] { 14f, 4 }) - 10.5f) < 0.001f, "resistencia elemental general 14 -> 10.5");
            check(Mathf.Abs((float)gen.Invoke(e, new object[] { 14f, 10 }) - 14f) < 0.001f, "el daño verdadero no se reduce con la resistencia elemental general");
            check(Mathf.Abs((float)gen.Invoke(e, new object[] { 14f, 1 }) - 14f) < 0.001f, "el daño fisico no se reduce con la resistencia elemental general");

            // Resistencia al daño critico: solo reduce el bonus de daño critico del atacante, no el daño normal.
            Unidad atacante = CrearUnidad("AtacantePrueba", 100f); limpiar.Add(atacante.gameObject);
            atacante.mod_CriticoDañoBonus = 50f;
            Unidad c = CrearUnidad("UnidadPruebaE", 100f); limpiar.Add(c.gameObject);
            ModificadoresArmaduraUnidad.Configurar(c, new EfectosArmaCompilados { resCriticoAdicionalPct = 40 });
            ContextoGolpeArma ctxGolpe = new ContextoGolpeArma { valido = true };
            float critico = ModificadoresArmaUnidad.AjustarDanioEntrante(ctxGolpe, atacante, c, 100f, 1, true);
            float normal = ModificadoresArmaUnidad.AjustarDanioEntrante(ctxGolpe, atacante, c, 100f, 1, false);
            check(Mathf.Abs(critico - 130f) < 0.01f, "critico con -40% del bonus (+50% -> +30%): " + critico);
            check(Mathf.Abs(normal - 100f) < 0.01f, "el daño normal no debe reducirse: " + normal);

            // Protecciones especificas de estados
            Unidad p = CrearUnidad("UnidadPruebaF", 100f); limpiar.Add(p.gameObject);
            ModificadoresArmaduraUnidad.Configurar(p, new EfectosArmaCompilados { protSangradoPct = 100 });
            check(p.modsArmadura.IntentarProteccionEstado("Sangrado"), "proteccion contra Sangrado al 100%");
            check(!p.modsArmadura.IntentarProteccionEstado("Veneno"), "la proteccion contra Sangrado no cubre Veneno");
            check(!p.modsArmadura.IntentarProteccionEstado("Ardiendo"), "la proteccion contra Sangrado no cubre otros estados");
        }
        finally
        {
            for (int i = 0; i < limpiar.Count; i++) { UnityEngine.Object.DestroyImmediate(limpiar[i]); }
        }
    }

    private static void PruebasMejora(Action<bool, string> check)
    {
        // ---- Catalogo: la Mejora no entra al pool normal pero existe y se describe
        ModificadorArmaDefinicion mw = CatalogoModificadoresArma.Obtener((int)ModArmaId.Mejora);
        ModificadorArmaDefinicion ma = CatalogoModificadoresArma.Obtener((int)ModArmaduraId.Mejora);
        check(mw != null && mw.esMejora && ma != null && ma.esMejora, "faltan las definiciones de Mejora");
        bool enPool = false;
        foreach (ModificadorArmaDefinicion d in CatalogoModificadoresArma.Positivos) { if (d.esMejora) { enPool = true; } }
        foreach (ModificadorArmaDefinicion d in CatalogoModificadoresArma.PositivosArmadura) { if (d.esMejora) { enPool = true; } }
        check(!enPool, "la Mejora no debe estar en los pools normales");
        check(mw.Descripcion(3, 0) == "Mejora +2: +2 de Ataque y +10% de da\u00f1o.", "texto Mejora arma +2: " + mw.Descripcion(3, 0));
        check(ma.Descripcion(2, 0) == "Mejora +1: +2 de Armadura.", "texto Mejora armadura +1: " + ma.Descripcion(2, 0));
        check(ma.Descripcion(4, 0) == "Mejora +3: +5 de Armadura y +1 de Defensa.", "texto Mejora armadura +3: " + ma.Descripcion(4, 0));
        check(CatalogoModificadoresArma.ArmaduraPorMejora(1) == 2 && CatalogoModificadoresArma.ArmaduraPorMejora(2) == 3 && CatalogoModificadoresArma.ArmaduraPorMejora(3) == 5, "Armadura por Mejora 2/3/5");
        check(CatalogoModificadoresArma.DefensaPorMejora(1) == 0 && CatalogoModificadoresArma.DefensaPorMejora(2) == 1 && CatalogoModificadoresArma.DefensaPorMejora(3) == 1, "Defensa por Mejora 0/1/1");
        for (int idioma = 0; idioma < 3; idioma++)
        {
            for (int tier = 2; tier <= 4; tier++) { check(!string.IsNullOrEmpty(mw.Descripcion(tier, idioma)) && !string.IsNullOrEmpty(ma.Descripcion(tier, idioma)), "descripcion de Mejora vacia"); }
        }

        // ---- Probabilidad por fase (30 / 40 / 50 %) entre los objetos que pueden costearla; niveles posibles segun rareza y fase
        System.Random rng = new System.Random(31);
        double[] esperado = { 0.30, 0.40, 0.50 };
        for (int fase = 1; fase <= 3; fase++)
        {
            for (int tipo = 0; tipo < 2; tipo++) // 0 = arma, 1 = armadura
            {
                int total = 20000, conMejora = 0;
                int[] niveles = new int[4];
                for (int n = 0; n < total; n++)
                {
                    ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 3, rng, "B", 0, tipo == 1, false, true, 0, fase);
                    int suma = 0; int nivelMejora = 0;
                    foreach (ModArmaInstancia m in d.positivos)
                    {
                        suma += m.tier;
                        if (m.id == (int)ModArmaId.Mejora || m.id == (int)ModArmaduraId.Mejora) { nivelMejora = m.tier - 1; }
                    }
                    check(suma == 4, "presupuesto Epico con Mejora = " + suma);
                    if (nivelMejora > 0) { conMejora++; niveles[nivelMejora]++; }
                    check(nivelMejora <= (fase == 1 ? 2 : 3), "fase " + fase + " no admite +3");
                    check(CatalogoModificadoresArma.Obtener(d.nombreA) == null || !CatalogoModificadoresArma.Obtener(d.nombreA).esMejora, "la Mejora no debe dar nombre");
                }
                double freq = (double)conMejora / total;
                check(Math.Abs(freq - esperado[fase - 1]) < 0.02, "chance de Mejora fase " + fase + " (" + (tipo == 1 ? "armadura" : "arma") + ") = " + freq);
                check(niveles[1] > niveles[2] && niveles[2] >= niveles[3], "el +1 debe ser el mas comun");
            }
        }

        // Raro (presupuesto 2): solo +1. Comun e Infrecuente: nunca.
        int raroConMejora = 0, otrosConMejora = 0;
        for (int n = 0; n < 20000; n++)
        {
            ArmaProceduralData r = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 2, rng, "B", 0, true, false, true, 0, 3);
            foreach (ModArmaInstancia m in r.positivos) { if (m.id == (int)ModArmaduraId.Mejora) { raroConMejora++; check(m.tier == 2, "un Raro solo puede tener +1"); } }
            for (int rareza = 0; rareza <= 1; rareza++)
            {
                ArmaProceduralData o = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), rareza, rng, "B", 0, true, false, true, 0, 3);
                foreach (ModArmaInstancia m in o.positivos) { if (m.id == (int)ModArmaduraId.Mejora) { otrosConMejora++; } }
            }
        }
        check(raroConMejora > 8000 && raroConMejora < 12000, "Raro en fase 3 deberia tener Mejora ~50%: " + raroConMejora);
        check(otrosConMejora == 0, "Comun/Infrecuente no pueden costear la Mejora");

        // ---- Objetos hechos a mano con Mejora: su +N ocupa el espacio (tier N+1) y no se sortea otra
        for (int existente = 1; existente <= 3; existente++)
        {
            for (int n = 0; n < 2000; n++)
            {
                ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 3, rng, "B", 0, true, false, true, existente, 3);
                int suma = 0;
                foreach (ModArmaInstancia m in d.positivos) { suma += m.tier; check(m.id != (int)ModArmaduraId.Mejora, "no debe sortear otra Mejora"); }
                check(suma == Math.Max(0, 4 - (existente + 1)), "Epico +" + existente + " deja " + Math.Max(0, 4 - (existente + 1)) + " de presupuesto, tiene " + suma);
            }
        }

        // ---- Aplicacion: el arma queda con su nivelMejora (el combate da +N Ataque y +5N% de dano); la armadura suma Armadura/Defensa una sola vez
        GameObject goArma = new GameObject("ArmaMejora");
        GameObject goArm = new GameObject("ArmaduraMejora");
        try
        {
            ArmaGuanteleteCanalizador arma = goArma.AddComponent<ArmaGuanteleteCanalizador>();
            ArmaProceduralData dw = new ArmaProceduralData { baseItemId = "ITEM_X", rareza = 3 };
            dw.positivos.Add(new ModArmaInstancia((int)ModArmaId.Mejora, 4));
            GeneradorArmasProcedurales.AplicarAArma(arma, dw);
            check(arma.nivelMejora == 3, "arma +3: nivelMejora = " + arma.nivelMejora);

            armaduraCoraza coraza = goArm.AddComponent<armaduraCoraza>();
            int armaduraBase = coraza.buffArmadura, defensaBase = coraza.buffDefensa;
            ArmaProceduralData da = new ArmaProceduralData { baseItemId = "ITEM_X", rareza = 3 };
            da.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.Mejora, 3)); // +2
            GeneradorArmadurasProcedurales.AplicarAArmadura(coraza, da);
            GeneradorArmadurasProcedurales.AplicarAArmadura(coraza, da);
            check(coraza.nivelMejora == 2 && coraza.buffArmadura == armaduraBase + 3 && coraza.buffDefensa == defensaBase + 1, "armadura +2: " + coraza.nivelMejora + " / +" + (coraza.buffArmadura - armaduraBase) + " Arm / +" + (coraza.buffDefensa - defensaBase) + " Def");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(goArma);
            UnityEngine.Object.DestroyImmediate(goArm);
        }

        // ---- Guardado ida y vuelta con el rasgo
        for (int n = 0; n < 3000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 3, rng, "ITEM_X", 0, n % 2 == 1, false, true, 0, 3);
            string cod = GeneradorArmasProcedurales.Codificar(d);
            ArmaProceduralData r = GeneradorArmasProcedurales.Decodificar(cod);
            check(r != null && GeneradorArmasProcedurales.Codificar(r) == cod && r.positivos.Count == d.positivos.Count, "codec con Mejora " + cod);
        }
    }

    private static Unidad CrearUnidadEn(string nombre, GameObject ladoGO, int lado, int x, int y, List<GameObject> limpiar)
    {
        GameObject goCasilla = new GameObject("Casilla_" + nombre);
        goCasilla.hideFlags = HideFlags.HideAndDontSave;
        limpiar.Add(goCasilla);
        Casilla cas = goCasilla.AddComponent<Casilla>();
        cas.lado = lado; cas.posX = x; cas.posY = y; cas.ladoGO = ladoGO;

        Unidad u = CrearUnidad(nombre, 100f);
        limpiar.Add(u.gameObject);
        u.CasillaPosicion = cas;
        ladoGO.GetComponent<LadoManager>().unidadesLado.Add(u);
        return u;
    }

    private static void PruebasAccesorios(Action<bool, string> check)
    {
        // ---- Catalogo
        IReadOnlyList<ModificadorArmaDefinicion> cat = CatalogoModificadoresArma.PositivosAccesorio;
        check(cat.Count == 156, "el catalogo de accesorios debe tener 156 entradas, tiene " + cat.Count);
        HashSet<int> deshabilitadosEsperados = new HashSet<int> { 3017, 3058, 3124, 3125, 3140 };
        for (int id = 3001; id <= 3156; id++)
        {
            ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(id);
            check(def != null, "falta el id de accesorio " + id);
            if (def == null) { continue; }
            check(def.deshabilitado == deshabilitadosEsperados.Contains(id), "estado deshabilitado inesperado en " + id);
            string tag = def.RequiereTag ? TagsCombate.Todos[0] : null;
            for (int idioma = 0; idioma < 3; idioma++)
            {
                try { check(!string.IsNullOrEmpty(def.Descripcion(Math.Max(1, def.tierMinimo), idioma, tag)), "descripcion vacia " + id + " i" + idioma); }
                catch (Exception e) { check(false, "descripcion invalida " + id + ": " + e.Message); }
                check(!string.IsNullOrEmpty(def.Nombre(2, idioma)), "complemento de nombre vacio " + id + " i" + idioma);
            }
            if (def.deshabilitado) { continue; }
            for (int tier = def.tierMinimo; tier <= 4; tier++)
            {
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                def.Compilar(fx, tier, tag);
                check(fx.TieneAlgo() || Array.IndexOf(fx.elementoCritico, true) >= 0, "accesorio " + id + " T" + tier + " no produce efecto");
            }
        }

        // ---- Generacion
        int[] presupuesto = { 0, 1, 2, 4 };
        System.Random rng = new System.Random(77);
        Dictionary<int, int> vistos = new Dictionary<int, int>();
        for (int rareza = 0; rareza <= 3; rareza++)
        {
            for (int n = 0; n < 20000; n++)
            {
                ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), rareza, rng, "BASE", 0, true, true);
                int suma = 0;
                HashSet<int> ids = new HashSet<int>();
                for (int i = 0; i < d.positivos.Count; i++)
                {
                    ModArmaInstancia m = d.positivos[i];
                    suma += m.tier;
                    check(ids.Add(m.id), "modificador de accesorio repetido " + m.id);
                    ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(m.id);
                    check(def != null && m.id >= 3001 && m.id <= 3156 && !def.deshabilitado, "id invalido o deshabilitado " + m.id);
                    if (def == null) { continue; }
                    check(m.tier >= def.tierMinimo, "tier bajo el minimo en " + m.id);
                    check(def.RequiereTag == !string.IsNullOrEmpty(m.tag), "tag incorrecto en " + m.id);
                    int cuenta; vistos.TryGetValue(m.id, out cuenta); vistos[m.id] = cuenta + 1;
                }
                check(!(ids.Contains(3062) && ids.Contains(3107)), "RM duplicada (3062 y 3107 juntas)");
                check(suma == presupuesto[rareza], "presupuesto de accesorio " + suma + " != " + presupuesto[rareza] + " (rareza " + rareza + ")");
            }
        }
        for (int id = 3001; id <= 3156; id++)
        {
            if (deshabilitadosEsperados.Contains(id)) { check(!vistos.ContainsKey(id), "se genero el deshabilitado " + id); }
            else { check(vistos.ContainsKey(id), "el modificador de accesorio " + id + " nunca se genero"); }
        }

        // ---- Guardado
        System.Random rng2 = new System.Random(9);
        for (int n = 0; n < 3000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int>(), 1 + rng2.Next(3), rng2, "ITEM_X_ANILLO", 0, true, true);
            string cod = GeneradorArmasProcedurales.Codificar(d);
            ArmaProceduralData r = GeneradorArmasProcedurales.Decodificar(cod);
            check(r != null && GeneradorArmasProcedurales.Codificar(r) == cod, "codec de accesorio " + cod);
        }

        // ---- Estadisticas del item (se suman una sola vez)
        GameObject goAcc = new GameObject("AccesorioPrueba");
        try
        {
            AccesorioGenerico acc = goAcc.AddComponent<AccesorioGenerico>();
            ArmaProceduralData datos = new ArmaProceduralData { baseItemId = "ITEM_X", rareza = 3 };
            datos.positivos.Add(new ModArmaInstancia(3050, 3));   // Fuerza +3
            datos.positivos.Add(new ModArmaInstancia(3082, 2));   // 1d3 Fuego
            datos.positivos.Add(new ModArmaInstancia(3154, 4));   // Valentia maxima +2
            datos.positivos.Add(new ModArmaInstancia(3062, 4));   // RM +20
            GeneradorAccesoriosProcedurales.AplicarAAccesorio(acc, datos);
            GeneradorAccesoriosProcedurales.AplicarAAccesorio(acc, datos); // reaplicar no duplica
            check(acc.buffFuerza == 3, "Fuerza +3, tiene " + acc.buffFuerza);
            check(acc.bonusDanioFuegoInicioCombate == 3, "1d3 de Fuego, tiene " + acc.bonusDanioFuegoInicioCombate);
            check(acc.buffValMax == 2, "Valentia maxima +2, tiene " + acc.buffValMax);
            check(acc.resistenciaMagicaPorcentaje == 20, "RM 20%, tiene " + acc.resistenciaMagicaPorcentaje);
        }
        finally { UnityEngine.Object.DestroyImmediate(goAcc); }

        // ---- Objetos reales de la base de datos: reciben modificadores segun su rareza, sin cambiar rareza ni precio, y se guardan/cargan iguales
        ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Data/ItemDatabase.asset");
        if (db != null)
        {
            System.Random rngDb = new System.Random(5);
            int conMods = 0;
            foreach (ItemDatabaseEntry entry in db.items)
            {
                if (entry == null || entry.prefab == null || !entry.activo) { continue; }
                if (!(entry.prefab is Accesorio) && !(entry.prefab is Armadura)) { continue; }
                if (entry.rareza < 1 || entry.rareza > 3) { continue; }
                for (int k = 0; k < 4; k++)
                {
                    Item inst = UnityEngine.Object.Instantiate(entry.prefab);
                    try
                    {
                        int precio = inst.iPrecio, rareza = inst.iRareza;
                        bool ok = inst is Accesorio ac
                            ? GeneradorAccesoriosProcedurales.TryAplicarAAccesorioObtenido(ac, db, rngDb)
                            : GeneradorArmadurasProcedurales.TryAplicarAArmaduraObtenida((Armadura)inst, db, rngDb);
                        if (entry.prefab.nivelMejora == 0) { check(ok, "el objeto real " + entry.nombre + " (rareza " + entry.rareza + ") no recibio modificadores"); }
                        if (!ok) { continue; }
                        conMods++;
                        check(inst.iPrecio == precio && inst.iRareza == rareza, "cambio precio o rareza en " + entry.nombre);
                        string id = ItemSaveCatalog.ResolveItemId(inst, db);
                        Item copia = ItemSaveCatalog.InstantiateItemById(id, db);
                        check(copia != null && copia.GetType() == inst.GetType() && copia.sNombreItem == inst.sNombreItem
                            && copia.resistenciaMagicaPorcentaje == inst.resistenciaMagicaPorcentaje && copia.evasionInicioCombate == inst.evasionInicioCombate,
                            "guardar/cargar distinto en " + entry.nombre);
                        if (copia != null) { UnityEngine.Object.DestroyImmediate(copia.gameObject); }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(inst.gameObject); }
                }
            }
            check(conMods > 0, "ningun objeto real recibio modificadores");
        }

        // ---- Reglas de aura
        List<GameObject> limpiar = new List<GameObject>();
        try
        {
            EquipoEfectos.ReiniciarRegistro();
            GameObject lado = new GameObject("LadoPrueba"); lado.hideFlags = HideFlags.HideAndDontSave; limpiar.Add(lado);
            lado.AddComponent<LadoManager>();
            Unidad portador = CrearUnidadEn("Portador", lado, 2, 2, 2, limpiar);
            Unidad vecino = CrearUnidadEn("Vecino", lado, 2, 3, 3, limpiar);      // diagonal: dentro del alcance
            Unidad lejano = CrearUnidadEn("Lejano", lado, 2, 2, 0, limpiar);      // a 2 casillas: fuera
            GameObject ladoEnemigo = new GameObject("LadoEnemigoPrueba"); ladoEnemigo.hideFlags = HideFlags.HideAndDontSave; limpiar.Add(ladoEnemigo);
            ladoEnemigo.AddComponent<LadoManager>();
            Unidad enemigo = CrearUnidadEn("Enemigo", ladoEnemigo, 1, 2, 3, limpiar); // mismas coordenadas pero otro bando

            EfectosArmaCompilados fxA = new EfectosArmaCompilados();
            fxA.aura[(int)Ef.TSMental] = 3;
            fxA.aura[(int)Ef.Ataque] = 2;
            ModificadoresArmaduraUnidad.Configurar(portador, fxA);

            check(EquipoEfectos.Aura(portador, Ef.TSMental) == 3, "el aura alcanza al portador");
            check(EquipoEfectos.Aura(vecino, Ef.TSMental) == 3, "el aura alcanza a un aliado diagonal");
            check(EquipoEfectos.Aura(lejano, Ef.TSMental) == 0, "el aura no alcanza a 2 casillas");
            check(EquipoEfectos.Aura(enemigo, Ef.TSMental) == 0, "el aura no alcanza al bando contrario");

            // Auras del mismo tipo: se usa la mayor (no se suman); distintas coexisten.
            Unidad otro = CrearUnidadEn("OtroPortador", lado, 2, 3, 2, limpiar);
            EfectosArmaCompilados fxB = new EfectosArmaCompilados();
            fxB.aura[(int)Ef.TSMental] = 5;
            fxB.aura[(int)Ef.Defensa] = 1;
            ModificadoresArmaduraUnidad.Configurar(otro, fxB);
            check(EquipoEfectos.Aura(vecino, Ef.TSMental) == 5, "mismo tipo: se toma la mayor (5), no la suma");
            check(EquipoEfectos.Aura(vecino, Ef.Ataque) == 2 && EquipoEfectos.Aura(vecino, Ef.Defensa) == 1, "auras distintas coexisten");
            check(EquipoEfectos.BonusTS(vecino, 3) == 5, "BonusTS Mental = 5");
            check(EquipoEfectos.BonusTS(vecino, 1) == 0, "BonusTS Fortaleza = 0");

            // ---- Consultas de equipo (Ataque, daño, reduccion, curacion, defensa, RM, Valentia)
            EfectosArmaCompilados fxC = new EfectosArmaCompilados();
            fxC.aura[(int)Ef.AtaqueVsAfligidos] = 1; fxC.aura[(int)Ef.AtaquePrimerAtaque] = 1;
            fxC.aura[(int)Ef.DanioFisicoPct] = 7; fxC.aura[(int)Ef.DanioEliteJefePct] = 4; fxC.aura[(int)Ef.ResFisicaPct] = 5;
            fxC.aura[(int)Ef.ResAreaPct] = 10; fxC.aura[(int)Ef.ResElemPct] = 3; fxC.aura[(int)Ef.ResPctFuego] = 5;
            fxC.aura[(int)Ef.CuracionRecibidaPct] = 20; fxC.aura[(int)Ef.EvitarSangradoPct] = 100; fxC.aura[(int)Ef.RM] = 10;
            fxC.aura[(int)Ef.ResDirectaDivNecro] = 2;
            fxC.ef[(int)Ef.EscudoCobarde] = 3; fxC.ef[(int)Ef.VotoSilencio] = 5; fxC.ef[(int)Ef.ValentiaTemplePct] = 100;
            fxC.ef[(int)Ef.DanioElementalGeneralPct] = 10;
            Unidad sol = CrearUnidadEn("SoloEquipo", lado, 2, 0, 0, limpiar); // lejos de todos: recibe solo su equipo personal
            ModificadoresArmaduraUnidad.Configurar(sol, fxC);
            Unidad blanco = CrearUnidadEn("Blanco", ladoEnemigo, 1, 3, 0, limpiar);
            check(EquipoEfectos.BonusDefensa(sol) == 3, "Escudo del cobarde sin aliados adyacentes: " + EquipoEfectos.BonusDefensa(sol));
            check(EquipoEfectos.BonusAtaque(sol, blanco) == 1, "Ataque: solo el aura del primer ataque (blanco sin estados): " + EquipoEfectos.BonusAtaque(sol, blanco));
            blanco.estado_sangrado = 2;
            check(EquipoEfectos.BonusAtaque(sol, blanco) == 2, "Ataque vs afligidos + primer ataque: " + EquipoEfectos.BonusAtaque(sol, blanco));
            sol.equipoPrimerAtaqueUsado = true;
            check(EquipoEfectos.BonusAtaque(sol, blanco) == 1, "el aura de primer ataque se agota tras el primer ataque");
            blanco.tags.Add("Jefe");
            check(Mathf.Abs(EquipoEfectos.BonusDanioPct(sol, blanco, 1) - 11f) < 0.01f, "daño fisico +7 y a jefes +4 = 11: " + EquipoEfectos.BonusDanioPct(sol, blanco, 1));
            check(Mathf.Abs(EquipoEfectos.BonusDanioPct(sol, blanco, 4) - 14f) < 0.01f, "daño elemental +10 y a jefes +4 = 14: " + EquipoEfectos.BonusDanioPct(sol, blanco, 4));
            ContextoHabilidadAtacante areaCtx = new ContextoHabilidadAtacante { valido = true, area = true };
            check(EquipoEfectos.ReduccionPorcentual(sol, 1, areaCtx) == 15, "reduccion fisica 5 + area 10");
            check(EquipoEfectos.ResistenciaElementalPct(sol, 4) == 8 && EquipoEfectos.ResistenciaElementalPct(sol, 5) == 3, "resistencia elemental: general 3 + fuego 5");
            check(Mathf.Abs(EquipoEfectos.FactorCuracionRecibida(sol) - 1.2f) < 0.001f, "curacion recibida +20%");
            check(EquipoEfectos.ProtegeContraEstado(sol, "Sangrado") && !EquipoEfectos.ProtegeContraEstado(sol, "Veneno"), "evitar Sangrado (aura) no cubre Veneno");
            check(EquipoEfectos.BonusResistenciaDirecta(sol, 6) == 2 && EquipoEfectos.BonusResistenciaDirecta(sol, 7) == 2 && EquipoEfectos.BonusResistenciaDirecta(sol, 1) == 0, "resistencia directa de Divino y Necro");
            check(EquipoEfectos.BonusRM(sol, null) == 15, "RM 10 (aura) + 5 (voto de silencio): " + EquipoEfectos.BonusRM(sol, null));
            sol.modsArmadura.AlUsarHabilidad(false);
            check(EquipoEfectos.BonusRM(sol, null) == 10, "el voto de silencio se pierde al usar una habilidad");
            check(EquipoEfectos.IgnoraPerdidaValentia(sol), "Temple al 100% ignora la perdida de Valentia");
            Unidad compania = CrearUnidadEn("Compania", lado, 2, 1, 0, limpiar); // aliado adyacente a SoloEquipo
            check(EquipoEfectos.BonusDefensa(sol) == 0, "Escudo del cobarde se apaga con un aliado adyacente");

            // Salvaciones con contexto: Claridad (magia), Instinto (area) y Aplomo (perdida de PA)
            Unidad salv = CrearUnidadEn("Salvaciones", lado, 2, 0, 2, limpiar);
            EfectosArmaCompilados fxS = new EfectosArmaCompilados();
            fxS.aura[(int)Ef.TSMentalVsMagia] = 2; fxS.ef[(int)Ef.InstintoArea] = 3; fxS.ef[(int)Ef.AplomoPA] = 4;
            ModificadoresArmaduraUnidad.Configurar(salv, fxS);
            try
            {
                EquipoEfectos.contextoForzado = new ContextoHabilidadAtacante { valido = true, magico = true };
                check(EquipoEfectos.BonusTS(salv, 3) == 2, "Claridad: +2 Mental contra magia");
                check(EquipoEfectos.BonusTS(salv, 2) == 0, "Instinto no aplica sin area");
                EquipoEfectos.contextoForzado = new ContextoHabilidadAtacante { valido = true, area = true };
                check(EquipoEfectos.BonusTS(salv, 3) == 0, "Claridad no aplica a habilidades no magicas");
                check(EquipoEfectos.BonusTS(salv, 2) == 3, "Instinto: +3 Reflejos contra area");
                EquipoEfectos.contextoForzado = default(ContextoHabilidadAtacante);
                check(EquipoEfectos.BonusTS(salv, 2) == 0 && EquipoEfectos.BonusTS(salv, 3) == 0, "sin contexto no aplican");
                check(EquipoEfectos.BonusTS(salv, 1) == 0, "Aplomo no aplica fuera de efectos de perdida de PA");
                EquipoEfectos.salvacionPorPerdidaPA = true;
                check(EquipoEfectos.BonusTS(salv, 1) == 4, "Aplomo: +4 Fortaleza contra perdida de PA");
                check(EquipoEfectos.BonusTS(salv, 2) == 0, "Aplomo solo es de Fortaleza");
            }
            finally
            {
                EquipoEfectos.salvacionPorPerdidaPA = false;
                EquipoEfectos.contextoForzado = null;
            }

            // Un portador caido deja de dar su aura
            otro.HP_actual = 0f;
            check(EquipoEfectos.Aura(vecino, Ef.TSMental) == 3, "el aura de un portador caido desaparece");
            otro.HP_actual = 100f;

            // Vida maxima fija: se aplica al entrar en el alcance sin curar y se quita al salir.
            Unidad vigor = CrearUnidadEn("Vigor", lado, 2, 1, 3, limpiar); // vecino del Portador (diagonal), lejos de Lejano
            EfectosArmaCompilados fxV = new EfectosArmaCompilados();
            fxV.aura[(int)Ef.VidaMaxFija] = 2;
            ModificadoresArmaduraUnidad.Configurar(vigor, fxV);
            check(Mathf.Approximately(portador.mod_maxHP, 102f) && Mathf.Approximately(portador.HP_actual, 100f), "Vida maxima fija +2 sin curar: " + portador.mod_maxHP + "/" + portador.HP_actual);
            check(Mathf.Approximately(lejano.mod_maxHP, 100f), "fuera del alcance no cambia la Vida maxima");
            vigor.HP_actual = 0f;
            EquipoEfectos.RegistrarMuerte(vigor, vigor.CasillaPosicion);
            check(Mathf.Approximately(portador.mod_maxHP, 100f), "al caer el portador del aura, la Vida maxima vuelve a la base: " + portador.mod_maxHP);
        }
        finally
        {
            EquipoEfectos.ReiniciarRegistro();
            for (int i = 0; i < limpiar.Count; i++) { UnityEngine.Object.DestroyImmediate(limpiar[i]); }
        }
    }

    public static string Ejecutar()
    {
        StringBuilder log = new StringBuilder();
        int fallos = 0;
        Action<bool, string> check = (ok, msg) =>
        {
            if (!ok) { fallos++; log.AppendLine("FALLO: " + msg); }
        };

        // 1) Catalogo: 40 modificadores (ids 2001..2040) con nombre y descripcion en los 3 idiomas, sin excepciones de formato.
        check(CatalogoModificadoresArma.PositivosArmadura.Count == 40, "catalogo de armaduras debe tener 40 entradas, tiene " + CatalogoModificadoresArma.PositivosArmadura.Count);
        for (int id = 2001; id <= 2040; id++)
        {
            ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(id);
            check(def != null, "falta el id " + id);
            if (def == null) { continue; }
            string tag = def.RequiereTag ? TagsCombate.Todos[0] : null;
            for (int tier = def.tierMinimo; tier <= 4; tier++)
            {
                EfectosArmaCompilados fx = new EfectosArmaCompilados();
                def.Compilar(fx, tier, tag);
                check(fx.TieneAlgo(), "modificador " + id + " T" + tier + " no produce efecto");
                for (int idioma = 0; idioma < 3; idioma++)
                {
                    try
                    {
                        check(!string.IsNullOrEmpty(def.Descripcion(tier, idioma, tag)), "descripcion vacia " + id + " idioma " + idioma);
                    }
                    catch (Exception e) { check(false, "descripcion invalida " + id + ": " + e.Message); }
                    for (int parte = 0; parte < 3; parte++)
                    {
                        check(!string.IsNullOrEmpty(def.Nombre(parte, idioma)), "nombre vacio " + id + " p" + parte + " i" + idioma);
                    }
                }
            }
        }

        // 2) Tabla de valores del diseño (T1/T2/T3/T4)
        int[] t = { 1, 2, 3, 4 };
        int[] esp;
        esp = new[] { 1, 3, 5, 7 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.ProteccionReforzada, t[i]).armaduraPlana == esp[i], "Proteccion reforzada T" + t[i]); }
        esp = new[] { 1, 2, 3, 4 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.DefensaReforzada, t[i]).defensaPlana == esp[i], "Defensa reforzada T" + t[i]); }
        esp = new[] { 25, 30, 35, 40 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.ResistenciaDeterioro, t[i]).evitarDeterioroPct == esp[i], "Resistencia al deterioro T" + t[i]); }
        esp = new[] { 1, 2, 3, 4 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.RegeneracionArmadura, t[i]).regenArmaduraCada3Turnos == esp[i], "Regeneracion de Armadura T" + t[i]); }
        esp = new[] { 5, 10, 15, 20 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.ResistenciaFisica, t[i]).resFisicaPct == esp[i], "Resistencia fisica T" + t[i]); }
        ModArmaduraId[] resElem = { ModArmaduraId.ResElemFuego, ModArmaduraId.ResElemHielo, ModArmaduraId.ResElemRayo, ModArmaduraId.ResElemAcido, ModArmaduraId.ResElemArcano, ModArmaduraId.ResElemNecro, ModArmaduraId.ResElemDivino };
        int[] tiposElem = { 4, 5, 6, 7, 8, 9, 11 };
        esp = new[] { 2, 4, 6, 8 };
        for (int e = 0; e < resElem.Length; e++)
        {
            for (int i = 0; i < 4; i++)
            {
                EfectosArmaCompilados fx = Comp(resElem[e], t[i]);
                check(fx.resElemento[tiposElem[e]] == esp[i], "Res. elemental " + resElem[e] + " T" + t[i]);
                int otros = 0; for (int k = 0; k < fx.resElemento.Length; k++) { if (k != tiposElem[e]) { otros += fx.resElemento[k]; } }
                check(otros == 0, "Res. elemental " + resElem[e] + " afecta otro elemento");
            }
        }
        esp = new[] { 10, 15, 20, 25 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.ResElemGeneral, t[i]).resElementalGeneralPct == esp[i], "Res. elemental general T" + t[i]); }
        esp = new[] { 2, 3, 4, 5 };
        for (int i = 0; i < 4; i++)
        {
            check(Comp(ModArmaduraId.FortalezaReforzada, t[i]).tsFortaleza == esp[i], "Fortaleza T" + t[i]);
            check(Comp(ModArmaduraId.ReflejosReforzados, t[i]).tsReflejos == esp[i], "Reflejos T" + t[i]);
            check(Comp(ModArmaduraId.MentalReforzada, t[i]).tsMental == esp[i], "Mental T" + t[i]);
        }
        esp = new[] { 5, 10, 15, 20 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.VitalidadReforzada, t[i]).vitalidadPct == esp[i], "Vitalidad T" + t[i]); }
        esp = new[] { 1, 2, 4, 6 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.RegeneracionVital, t[i]).regenVidaPlana == esp[i], "Regeneracion vital T" + t[i]); }
        esp = new[] { 10, 20, 30, 40 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.ResistenciaCritico, t[i]).resCriticoAdicionalPct == esp[i], "Resistencia al critico T" + t[i]); }
        esp = new[] { 10, 15, 20, 25 };
        for (int i = 0; i < 4; i++)
        {
            check(Comp(ModArmaduraId.ResistenciaEstados, t[i]).resEstadosPct == esp[i], "Resistencia a estados T" + t[i]);
            check(Comp(ModArmaduraId.UltimoBastion, t[i]).ultimoBastionPct == esp[i], "Ultimo bastion T" + t[i]);
            check(Comp(ModArmaduraId.Represalia, t[i]).represaliaPct == esp[i], "Represalia T" + t[i]);
            check(Comp(ModArmaduraId.ProteccionGolpesCriticos, t[i]).protCriticoPct == esp[i], "Proteccion contra criticos T" + t[i]);
            check(Comp(ModArmaduraId.ProteccionDistancia, t[i]).protDistanciaPct == esp[i], "Proteccion a distancia T" + t[i]);
            check(Comp(ModArmaduraId.ProteccionCuerpoACuerpo, t[i]).protCuerpoACuerpoPct == esp[i], "Proteccion cuerpo a cuerpo T" + t[i]);
            check(Comp(ModArmaduraId.ProteccionArea, t[i]).protAreaPct == esp[i], "Proteccion de area T" + t[i]);
            check(Comp(ModArmaduraId.ResistenciaMagica, t[i]).resistenciaMagicaPct == esp[i], "Resistencia Magica T" + t[i]);
        }
        esp = new[] { 1, 2, 3, 4 }; for (int i = 0; i < 4; i++) { check(Comp(ModArmaduraId.DefensaDesesperada, t[i]).defensaDesesperada == esp[i], "Defensa desesperada T" + t[i]); }
        esp = new[] { 20, 30, 40, 50 };
        for (int i = 0; i < 4; i++)
        {
            check(Comp(ModArmaduraId.ProteccionSangrado, t[i]).protSangradoPct == esp[i], "Proteccion Sangrado T" + t[i]);
            check(Comp(ModArmaduraId.ProteccionVeneno, t[i]).protVenenoPct == esp[i], "Proteccion Veneno T" + t[i]);
        }
        int[] adaptativa = { 2, 3, 4, 5 };
        for (int i = 0; i < 4; i++)
        {
            EfectosArmaCompilados fx = Comp(ModArmaduraId.ProteccionAdaptativa, t[i]);
            check(fx.adaptativaPctPorAcumulacion == adaptativa[i] && fx.adaptativaPctMax == adaptativa[i] * 3, "Proteccion adaptativa T" + t[i]);
        }
        check(CatalogoModificadoresArma.Obtener((int)ModArmaduraId.SegundaOportunidad).tierMinimo == 3, "Segunda oportunidad solo T3-T4");
        check(Comp(ModArmaduraId.SegundaOportunidad, 3).segundaOportunidad && Comp(ModArmaduraId.SegundaOportunidad, 4).segundaOportunidad, "Segunda oportunidad T3/T4");
        ModArmaduraId[] rep = { ModArmaduraId.RepFuego, ModArmaduraId.RepHielo, ModArmaduraId.RepRayo, ModArmaduraId.RepAcido, ModArmaduraId.RepArcano, ModArmaduraId.RepNecro, ModArmaduraId.RepDivino };
        int[] carasEsp = { 3, 4, 5, 6 };
        for (int e = 0; e < rep.Length; e++)
        {
            for (int i = 0; i < 4; i++)
            {
                EfectosArmaCompilados fx = Comp(rep[e], t[i]);
                check(fx.represaliaElemCaras[tiposElem[e]] == carasEsp[i] && fx.represaliaElemDC[tiposElem[e]] == 9 + t[i], "Represalia elemental " + rep[e] + " T" + t[i]);
            }
        }
        int[] tagEsp = { 15, 20, 25, 30 };
        for (int i = 0; i < 4; i++)
        {
            EfectosArmaCompilados fx = Comp(ModArmaduraId.ReduccionContraTag, t[i], "Bestia");
            check(fx.reduccionContraTag.Count == 1 && fx.reduccionContraTag[0].pct == tagEsp[i] && fx.reduccionContraTag[0].tag == "Bestia", "Reduccion contra tag T" + t[i]);
        }

        // 3) Generacion: presupuesto 0/1/2/4, sin repetir, tiers validos, sin negativos, tags validos
        int[] presupuesto = { 0, 1, 2, 4 };
        System.Random rng = new System.Random(2024);
        const int N = 8000;
        List<int>[] clases = { new List<int> { 1 }, new List<int> { 2 }, new List<int> { 3 }, new List<int> { 4 }, new List<int> { 5 }, new List<int> { 6 }, new List<int>() };
        Dictionary<int, int> vistos = new Dictionary<int, int>();
        for (int c = 0; c < clases.Length; c++)
        {
            for (int rareza = 0; rareza <= 3; rareza++)
            {
                for (int n = 0; n < N; n++)
                {
                    ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(clases[c], rareza, rng, "BASE", 0, true);
                    int suma = 0;
                    HashSet<int> ids = new HashSet<int>();
                    for (int i = 0; i < d.positivos.Count; i++)
                    {
                        ModArmaInstancia m = d.positivos[i];
                        suma += m.tier;
                        check(ids.Add(m.id), "modificador repetido " + m.id);
                        ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(m.id);
                        check(def != null && m.id >= 2001 && m.id <= 2040, "id fuera del catalogo de armaduras " + m.id);
                        if (def == null) { continue; }
                        check(m.tier >= def.tierMinimo && m.tier <= 4, "tier invalido " + m.tier + " en " + m.id);
                        check(def.RequiereTag == !string.IsNullOrEmpty(m.tag), "tag incorrecto en " + m.id);
                        if (def.RequiereTag) { check(TagsCombate.EsValido(m.tag), "tag invalido " + m.tag); }
                        int cuenta; vistos.TryGetValue(m.id, out cuenta); vistos[m.id] = cuenta + 1;
                    }
                    check(d.negativos.Count == 0, "armadura con modificador negativo");
                    check(suma <= presupuesto[rareza], "presupuesto excedido: " + suma + " > " + presupuesto[rareza]);
                    check(suma == presupuesto[rareza], "presupuesto sin gastar: " + suma + " de " + presupuesto[rareza] + " (rareza " + rareza + ")");
                }
            }
        }
        for (int id = 2001; id <= 2040; id++)
        {
            check(vistos.ContainsKey(id), "el modificador " + id + " nunca se genero");
        }

        // 4) Codec ida y vuelta (con tags)
        System.Random rng4 = new System.Random(7);
        for (int n = 0; n < 5000; n++)
        {
            ArmaProceduralData d = GeneradorArmasProcedurales.GenerarDatos(new List<int> { 1 }, 1 + rng4.Next(3), rng4, "ITEM_X_CORAZA", 0, true);
            string cod = GeneradorArmasProcedurales.Codificar(d);
            ArmaProceduralData r = GeneradorArmasProcedurales.Decodificar(cod);
            check(r != null && GeneradorArmasProcedurales.Codificar(r) == cod, "codec roundtrip " + cod);
            if (r != null)
            {
                check(r.positivos.Count == d.positivos.Count, "codec perdio modificadores " + cod);
                check(!r.aplicado, "los datos decodificados no deben venir ya aplicados");
            }
        }

        // 5) Aplicacion sobre una armadura: las estadisticas se suman UNA sola vez
        GameObject go = new GameObject("ArmaduraPruebaModificadores");
        try
        {
            armaduraCoraza coraza = go.AddComponent<armaduraCoraza>();
            int armaduraBase = coraza.buffArmadura;
            int resFuegoBase = coraza.buffResFuego;
            int tsMentalBase = coraza.buffTSMental;
            ArmaProceduralData datos = new ArmaProceduralData { baseItemId = "ITEM_X", rareza = 3 };
            datos.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.ProteccionReforzada, 3));
            datos.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.ResElemFuego, 2));
            datos.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.MentalReforzada, 4));
            datos.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.ResistenciaMagica, 4));
            datos.positivos.Add(new ModArmaInstancia((int)ModArmaduraId.RegeneracionVital, 1));
            GeneradorArmadurasProcedurales.AplicarAArmadura(coraza, datos);
            check(coraza.buffArmadura == armaduraBase + 5, "Armadura +5");
            check(coraza.buffResFuego == resFuegoBase + 4, "Res. Fuego +4");
            check(coraza.buffTSMental == tsMentalBase + 5, "TS Mental +5");
            check(coraza.resistenciaMagicaPorcentaje == 25, "Resistencia Magica 25%");
            check(coraza.regeneracionVidaInicioCombate == 1, "Regeneracion vital T1 = 1");
            GeneradorArmadurasProcedurales.AplicarAArmadura(coraza, datos); // reaplicar no duplica
            check(coraza.buffArmadura == armaduraBase + 5 && coraza.buffTSMental == tsMentalBase + 5, "reaplicar duplico estadisticas");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }

        // 6) Reducciones porcentuales por tipo de ataque (sin unidad: solo las que no dependen de la Vida)
        GameObject goMods = new GameObject("ModsArmaduraPrueba");
        try
        {
            ModificadoresArmaduraUnidad mods = goMods.AddComponent<ModificadoresArmaduraUnidad>();
            mods.fx.resFisicaPct = 10;
            mods.fx.protDistanciaPct = 15;
            mods.fx.protCuerpoACuerpoPct = 20;
            mods.fx.protAreaPct = 25;
            ContextoHabilidadAtacante melee = new ContextoHabilidadAtacante { valido = true, melee = true };
            ContextoHabilidadAtacante distancia = new ContextoHabilidadAtacante { valido = true };
            ContextoHabilidadAtacante areaMelee = new ContextoHabilidadAtacante { valido = true, melee = true, area = true };
            ContextoHabilidadAtacante sinContexto = default(ContextoHabilidadAtacante);
            check(mods.ReduccionPorcentual(1, melee) == 30, "fisico melee = 10 + 20");
            check(mods.ReduccionPorcentual(2, distancia) == 25, "fisico distancia = 10 + 15");
            check(mods.ReduccionPorcentual(4, distancia) == 0, "fuego a distancia no recibe proteccion fisica");
            check(mods.ReduccionPorcentual(4, areaMelee) == 25, "area se aplica a cualquier tipo de daño");
            check(mods.ReduccionPorcentual(3, areaMelee) == 55, "fisico melee en area = 10 + 20 + 25");
            check(mods.ReduccionPorcentual(1, sinContexto) == 10, "sin contexto solo resistencia fisica");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(goMods);
        }

        // 7) Integracion con la Unidad real (modo edicion: sin Awake ni escena de combate)
        PruebasConUnidad(check);

        // 8) Accesorios procedurales (catalogo del taller + auras)
        PruebasAccesorios(check);

        // 9) Rasgo de Mejora (+1/+2/+3) en armas y armaduras
        PruebasMejora(check);

        log.Insert(0, fallos == 0 ? "ARMADURAS PROCEDURALES: todas las pruebas pasaron.\n" : "ARMADURAS PROCEDURALES: " + fallos + " fallo(s).\n");
        return log.ToString();
    }
}
