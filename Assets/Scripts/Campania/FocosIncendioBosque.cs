using System.Collections.Generic;
using UnityEngine;

// Focos de incendio del Bosque Ardiente. Nacen de distintos tamaños cerca de los nodos (nunca sobre nodos ni
// caminos), algunos alargados, y crecen un poco cada hora hacia tres lados: uno de arriba/abajo/izquierda/derecha
// queda quieto y otro de los que avanzan crece un 5% más rápido.
// Un nodo que queda dentro de un foco pasa a ser nodo incendiado.
// La lógica vive acá; las llamas y el suelo quemado los dibuja AmbienteBosqueArdiente.
public static class FocosIncendioBosque
{
    public const int IdZona = 1;
    const int FocosInicialesMin = 4, FocosInicialesMax = 6;
    const int MaxFocosOrdinarios = 8;
    public const int MaxFocos = 32; // Incluye los del clima. Mantener igual en BosqueArdienteSuelo.
    const float CrecimientoPorHora = .035f * 1.05f * 2f; // x2 (2026-12-10): que lleguen a caminos y nodos
    const float ExtraLadoRapido = .05f;
    const float RadioMaximo = 3.8f;
    // Espacio extra entre el borde nuevo y el nodo que lo origina: va de casi pegado a bien entre nodos.
    const float HolguraNodoMin = .05f, HolguraNodoMax = 3.2f;
    const float SeparacionFocosIniciales = 5f; // entre centros de focos iniciales
    const float LibreDeNodo = .45f;    // del borde del foco recién nacido a cualquier nodo
    const float LibreDeCamino = .08f;  // del borde del foco recién nacido a cualquier camino
    const float ContactoNodo = .15f;   // tolerancia para que el borde "toque" un nodo
    const float FactorLluvia = .5f, RadioMinimoTrasLluvia = .3f;
    const float PasoDibujo = .12f;     // cada cuánto crecimiento se rehacen las llamas
    public const int CDReflejos = 12;
    const int DanioFuego = 10;         // 1d10

    public struct Foco
    {
        public Vector3 centro;
        public float radioInicial;
        public float crecimiento;  // lo que creció desde que nació (hacia los tres lados que avanzan)
        public float semilla;      // forma del contorno (0..40)
        public int ladoQuieto;     // 0 arriba (+z), 1 abajo (-z), 2 izquierda (-x), 3 derecha (+x)
        public int ladoRapido;     // uno de los otros tres: crece un 5% más
        public float elongacion;   // 1 circular; más de 1, alargado sobre su eje
        public float ejeAngulo;    // dirección del eje largo (radianes)
        public float Radio => radioInicial + crecimiento; // radio medio, sin contorno ni forma
    }

    static readonly Vector3[] Lados = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };

    static readonly List<Foco> focos = new List<Foco>(MaxFocos);
    static readonly List<(Vector3 a, Vector3 b, float radio)> tramosCaminos = new List<(Vector3, Vector3, float)>();
    static bool inicializados;
    static int semillaMapa;
    static float horasSinRevisar;

    public static IReadOnlyList<Foco> Focos => focos;
    // Los focos de fondo sólo se dibujan. Nunca son candidatos a propagación ni a daño.
    static bool soloPaisaje;
    static bool EnTutorial => CampaignManager.Instance && CampaignManager.Instance.DebeUsarConfiguracionTutorial();
    public static bool Activos => inicializados && ZonaActiva && !soloPaisaje && !EnTutorial;
    public static int Version { get; private set; } // cambia cuando hay que rehacer las llamas

    static bool ZonaActiva
    {
        get
        {
            var cm = CampaignManager.Instance;
            return cm != null && cm.scAtributosZona != null && cm.scAtributosZona.ID == IdZona;
        }
    }

    static bool Lloviendo => CampaignManager.Instance != null && CampaignManager.Instance.intTipoClima == 3;

    // ------------------------------------------------------------------ Ciclo de vida

    public static void Reiniciar()
    {
        focos.Clear();
        inicializados = false;
        soloPaisaje = false;
        semillaMapa = 0;
        horasSinRevisar = 0f;
        Version++;
    }

    // Lo llama AmbienteBosqueArdiente cuando el mapa ya está armado (nodos y caminos).
    public static void AsegurarIniciados()
    {
        if (!ZonaActiva) return;
        int semilla = SemillaMapaActual();
        if (inicializados && semilla == semillaMapa && soloPaisaje == EnTutorial) return;
        var nodos = ListaNodos();
        if (nodos == null || nodos.Count == 0) return;

        focos.Clear();
        semillaMapa = semilla;
        inicializados = true;
        horasSinRevisar = 0f;
        RecolectarCaminos();
        soloPaisaje = EnTutorial;
        if (soloPaisaje)
        {
            // No consumir las tiradas de los encuentros para elegir decoración.
            var estado = Random.state;
            try
            {
                Random.InitState(semilla);
                foreach (var nodo in nodos)
                {
                    if (!NodoActivo(nodo)) continue;
                    NacerFocoCercaDe(nodo,false);
                    if (focos.Count >= FocosInicialesMin) break;
                }
            }
            finally { Random.state = estado; }
            Version++;
            return;
        }

        var candidatos = new List<Nodo>();
        foreach (Nodo nodo in nodos)
            if (NodoActivo(nodo) && nodo.posXNodo >= 3 && nodo.tipoNodo != 4 && nodo.tipoNodo != 16) candidatos.Add(nodo);
        int objetivo = Random.Range(FocosInicialesMin, FocosInicialesMax + 1);
        for (int intento = 0; intento < objetivo * 8 && focos.Count < objetivo && candidatos.Count > 0; intento++)
        {
            int i = ElegirCandidatoEsparcido(candidatos);
            if (NacerFocoCercaDe(candidatos[i], false)) candidatos.RemoveAt(i);
        }
        Version++;
    }

    // Repartidos por el mapa (pedido 2026-12-10: se juntaban todos arriba): de varios nodos al azar,
    // el más lejos de los focos ya nacidos.
    static int ElegirCandidatoEsparcido(List<Nodo> candidatos)
    {
        int mejor = Random.Range(0, candidatos.Count);
        if (focos.Count == 0) return mejor;
        float mejorDistancia = -1f;
        for (int prueba = 0; prueba < 8; prueba++)
        {
            int i = prueba == 0 ? mejor : Random.Range(0, candidatos.Count);
            float distancia = float.PositiveInfinity;
            foreach (var foco in focos) distancia = Mathf.Min(distancia, DistXZ(candidatos[i].transform.position, foco.centro));
            if (distancia <= mejorDistancia) continue;
            mejorDistancia = distancia;
            mejor = i;
        }
        return mejor;
    }

    // ------------------------------------------------------------------ Tiempo

    // CampaignManager.AvanzarTramoTiempoCampania: los focos crecen de a poco cada hora (con lluvia no).
    public static void AvanzarHoras(float horas)
    {
        if (!Activos || focos.Count == 0 || horas <= 0f || Lloviendo) return;
        float avance = horas * CrecimientoPorHora;
        if (CampaignManager.Instance.intTipoClima == ClimaZonaCatalog.ClimaFuegoFurioso) avance *= 1.30f;
        bool redibujar = false;
        for (int i = 0; i < focos.Count; i++)
        {
            Foco f = focos[i];
            float anterior = f.crecimiento;
            f.crecimiento = Mathf.Min(Mathf.Max(0f, RadioMaximo - f.radioInicial), f.crecimiento + avance);
            if (Mathf.FloorToInt(f.crecimiento / PasoDibujo) != Mathf.FloorToInt(anterior / PasoDibujo)) redibujar = true;
            focos[i] = f;
        }
        if (redibujar) Version++;
        horasSinRevisar += horas;
        if (horasSinRevisar < .25f) return;
        horasSinRevisar = 0f;
        RevisarNodos();
    }

    // Los nodos que quedan dentro de un foco se incendian.
    static void RevisarNodos()
    {
        var cm = CampaignManager.Instance;
        var nodos = ListaNodos();
        if (cm == null || nodos == null) return;
        foreach (Nodo nodo in nodos)
        {
            if (!NodoActivo(nodo)) continue;
            if (nodo.tipoNodo == 4)
            {
                RevisarIncendioAsentamiento(nodo);
                continue;
            }
            if (nodo.nodoIncendiado || nodo.tipoNodo == 16) continue;
            if (!DentroDeAlgunFoco(nodo.transform.position, ContactoNodo)) continue;
            nodo.ActivarIncendio();
            if (!nodo.nodoIncendiado || nodo.posXNodo < cm.posicionCaravana) continue;
            cm.MarcarNodoCampaniaTemporal(nodo, TipoHighlightNodoCampania.Incendio);
            cm.EscribirLog("<color=#FF3D00>" + L(
                "-El fuego se extendió hasta un nodo: ahora está incendiado.",
                "-The fire spread to a node: it is now ablaze.",
                "-O fogo se espalhou até um nó: agora está em chamas.",
                "-大火蔓延到一个地点：那里现在着火了。") + "</color>");
        }
    }

    internal static void RevisarIncendioAsentamiento(Nodo nodo)
    {
        if (!Activos || !NodoActivo(nodo) || nodo.tipoNodo != 4 || nodo.ServicioAsentamientoQuemado != 0)
            return;
        if (!DentroDeAlgunFoco(nodo.transform.position, ContactoNodo)) return;
        nodo.MarcarServicioAsentamientoQuemado(
            AsentamientoManager.SortearServicioQuemado(semillaMapa, nodo.posXNodo, nodo.posYNodo));
    }

    // Lluvia que llega: los focos se achican a la mitad y los muy chicos se apagan.
    public static bool ReducirPorLluvia()
    {
        if (!Activos || focos.Count == 0) return false;
        for (int i = focos.Count - 1; i >= 0; i--)
        {
            Foco f = focos[i];
            f.radioInicial *= FactorLluvia;
            f.crecimiento *= FactorLluvia;
            if (f.Radio < RadioMinimoTrasLluvia) focos.RemoveAt(i);
            else focos[i] = f;
        }
        Version++;
        return true;
    }

    // ------------------------------------------------------------------ Nacimiento

    // BosqueArdienteMecanicaIncendio: un foco nuevo cerca del nodo dado.
    public static bool NacerFocoNuevo(Nodo cerca)
    {
        if (!Activos || focos.Count >= MaxFocosOrdinarios || cerca == null) return false;
        RecolectarCaminos();
        if (!NacerFocoCercaDe(cerca, true)) return false;
        Version++;
        return true;
    }

    public static void IniciarFuegoFurioso(CampaignManager cm)
    {
        AsegurarIniciados();
        var nodos = ListaNodos();
        if (!Activos || nodos == null || cm.scMapaManager == null) return;

        bool Disponible(Nodo n) => NodoActivo(n) && n != cm.scMapaManager.nodoActual
            && !n.nodoIncendiado && n.tipoNodo != 4 && n.tipoNodo != 16
            && !DentroDeAlgunFoco(n.transform.position, ContactoNodo);

        // Primero una salida inmediata. Si todas están protegidas, buscar más adelante.
        Nodo destino = cm.ObtenerNodoFuturoAleatorio(1, Disponible)
            ?? cm.ObtenerNodoFuturoAleatorio(0, Disponible);
        var libres = nodos.FindAll(Disponible);
        int objetivo = Mathf.Min(MaxFocos, focos.Count + 3);
        while (libres.Count > 0 && focos.Count < objetivo)
        {
            Nodo nodo = destino ?? libres[Random.Range(0, libres.Count)];
            destino = null;
            libres.Remove(nodo);
            int quieto = Random.Range(0, 4);
            focos.Add(new Foco
            {
                centro = nodo.transform.position, radioInicial = RadioInicialAlAzar(),
                semilla = Random.Range(0f, 40f), elongacion = 1f,
                ladoQuieto = quieto, ladoRapido = (quieto + Random.Range(1, 4)) % 4
            });
        }
        // En un mapa casi quemado, completar los focos al azar sobre terreno libre.
        if (focos.Count < objetivo)
        {
            RecolectarCaminos();
            var candidatos = nodos.FindAll(n => NodoActivo(n) && n != cm.scMapaManager.nodoActual
                && n.tipoNodo != 4 && n.tipoNodo != 16);
            while (candidatos.Count > 0 && focos.Count < objetivo)
            {
                int indice = Random.Range(0, candidatos.Count);
                NacerFocoCercaDe(candidatos[indice], true);
                candidatos.RemoveAt(indice);
            }
        }
        Version++;
        RevisarNodos();
    }

    static bool NacerFocoCercaDe(Nodo nodo, bool lejosDeCaravana)
    {
        var nodos = ListaNodos();
        if (nodo == null || nodos == null) return false;
        var cm = CampaignManager.Instance;
        Nodo actual = cm != null && cm.scMapaManager != null ? cm.scMapaManager.nodoActual : null;
        Bounds limites = LimitesTerreno(out bool hayLimites);

        float radio = RadioInicialAlAzar();
        float margenNodo = soloPaisaje ? 5f : LibreDeNodo;
        float margenCamino = soloPaisaje ? 4f : LibreDeCamino;
        // Algunos nacen alargados (elipse de igual área, eje al azar).
        float elongacion = Random.value < .4f ? Random.Range(1.3f, 1.8f) : 1f;
        float ejeAngulo = Random.Range(0f, Mathf.PI);
        int ladoQuieto = Random.Range(0, 4);
        for (int intento = 0; intento < 30; intento++)
        {
            // Si un foco grande no entra, se prueba más chico.
            if (intento >= 10) radio = Mathf.Max(.32f * EscalaNacimiento, radio * .88f);
            float alcance = radio * ContornoMaximo * Mathf.Sqrt(elongacion);
            float angulo = Random.value * Mathf.PI * 2f;
            Vector3 centro = nodo.transform.position + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo))
                * (alcance + margenNodo + Mathf.Lerp(HolguraNodoMin, HolguraNodoMax, Random.value * Random.value));
            if (hayLimites && (centro.x < limites.min.x || centro.x > limites.max.x
                || centro.z < limites.min.z || centro.z > limites.max.z)) continue;
            if (actual != null && DistXZ(centro, actual.transform.position) < 3.2f) continue;

            bool libre = true;
            foreach (Nodo otro in nodos)
            {
                if (!NodoActivo(otro)) continue;
                if (DistXZ(centro, otro.transform.position) < alcance + margenNodo) { libre = false; break; }
            }
            if (!libre) continue;
            foreach (var tramo in tramosCaminos)
            {
                float minimo = alcance + tramo.radio + margenCamino;
                if (MapDecorator.DistSegXZSqr(centro, tramo.a, tramo.b) < minimo * minimo) { libre = false; break; }
            }
            if (!libre) continue;
            // Los iniciales, además, bien separados entre sí (se afloja si no entra).
            float separacion = !lejosDeCaravana && intento < 20 ? SeparacionFocosIniciales : 0f;
            foreach (var otro in focos)
            {
                if (DistXZ(centro, otro.centro) < Mathf.Max(alcance + Alcance(otro) + .6f, separacion)) { libre = false; break; }
            }
            if (!libre) continue;

            focos.Add(new Foco
            {
                centro = centro, radioInicial = radio, semilla = Random.Range(0f, 40f),
                ladoQuieto = ladoQuieto, ladoRapido = (ladoQuieto + Random.Range(1, 4)) % 4,
                elongacion = elongacion, ejeAngulo = ejeAngulo
            });
            return true;
        }
        return false;
    }

    // Unos nacen chicos, otros medianos y otros ya grandes (x1.1 desde 2026-12-10).
    const float EscalaNacimiento = 1.1f;
    static float RadioInicialAlAzar()
    {
        float tirada = Random.value;
        if (tirada < .40f) return Random.Range(.32f, .55f) * EscalaNacimiento;
        if (tirada < .75f) return Random.Range(.60f, .90f) * EscalaNacimiento;
        return Random.Range(1.0f, 1.4f) * EscalaNacimiento;
    }

    // ------------------------------------------------------------------ Llegada a un nodo incendiado

    // Cada personaje tira Reflejos; si falla recibe 1d10 de daño (si lo mataría, queda Moribundo).
    public static void QuemarPersonajesAlLlegar(CampaignManager cm)
    {
        if (EnTutorial || cm == null || cm.scMenuPersonajes == null || cm.scMenuPersonajes.listaPersonajes == null) return;
        var resultados = new List<string>();
        foreach (Personaje pers in cm.scMenuPersonajes.listaPersonajes)
        {
            if (pers == null || pers.Camp_Muerto || pers.EstaMoribundo) continue;
            int tirada = Random.Range(1, 21);
            if (tirada + TSReflejosTotal(pers) >= CDReflejos) continue;

            int danio = Random.Range(1, DanioFuego + 1);
            if (pers.fVidaActual - danio <= 0f)
            {
                pers.AplicarMoribundo(Random.Range(SistemaHeridasCampania.HorasMoribundoMin, SistemaHeridasCampania.HorasMoribundoMax), null, null);
                resultados.Add(pers.sNombre + " " + L("queda Moribundo", "is left Dying", "fica Moribundo", "濒死"));
            }
            else
            {
                pers.fVidaActual -= danio;
                resultados.Add(pers.sNombre + " -" + danio + " " + L("Vida", "HP", "Vida", "生命"));
            }
        }

        string cabecera = L("-Reflejos CD ", "-Reflex DC ", "-Reflexos CD ", "-反射检定 难度") + CDReflejos;
        cm.EscribirLog("<color=#FF3D00>" + (resultados.Count == 0
            ? cabecera + L(": todos esquivan las llamas.", ": everyone dodges the flames.", ": todos se esquivam das chamas.", "：所有人都躲开了火焰。")
            : cabecera + L(", quemados: ", ", burned: ", ", queimados: ", "，烧伤：") + string.Join(", ", resultados) + ".") + "</color>",
            textoFlotante: "<color=#FF3D00>" + (resultados.Count == 0
            ? L("-Todos esquivan las llamas.", "-Everyone dodges the flames.", "-Todos se esquivam das chamas.", "-所有人都躲开了火焰。")
            : L("-Quemados por el incendio: ", "-Burned by the fire: ", "-Queimados pelo incêndio: ", "-被大火烧伤：") + string.Join(", ", resultados) + L(".", ".", ".", "。")) + "</color>");
    }

    static int TSReflejosTotal(Personaje pers)
    {
        int total = pers.iTSReflejo;
        if (pers.itemArma != null) total += pers.itemArma.buffTSReflejo;
        if (pers.itemArmadura != null) total += pers.itemArmadura.buffTSReflejo;
        if (pers.Accesorio1 != null) total += pers.Accesorio1.buffTSReflejo;
        if (pers.Accesorio2 != null) total += pers.Accesorio2.buffTSReflejo;
        if (pers.EstaBendecido()) total += 3;
        total += ObituarioHomenajes.PenalizacionTSDe(pers);
        total += KaleTavRituales.PenalizacionTSDe(pers);
        return total;
    }

    // ------------------------------------------------------------------ Forma (la misma que usa el shader del suelo)

    public const float ContornoMaximo = 1.22f;

    // Radio del borde en la dirección dada: contorno irregular; hacia el lado quieto no se suma el crecimiento.
    public static float RadioBorde(Foco f, Vector3 direccion)
    {
        float x = direccion.x, z = direccion.z;
        float n = Ruido(x * 1.9f + f.semilla, z * 1.9f + f.semilla * .61f) * .65f
            + Ruido(x * 4.3f + f.semilla * 1.7f + 3.1f, z * 4.3f + f.semilla * 1.04f + 3.1f) * .35f;
        Vector3 rapido = Lados[Mathf.Clamp(f.ladoRapido, 0, 3)];
        float extra = 1f + ExtraLadoRapido * Suave01((direccion.x * rapido.x + direccion.z * rapido.z) / .75f);
        return (f.radioInicial + f.crecimiento * FactorCrecimiento(f, direccion) * extra) * (.78f + .44f * n)
            * FactorForma(f, direccion);
    }

    // Elipse de igual área que el círculo: más largo sobre el eje, más angosto de costado.
    static float FactorForma(Foco f, Vector3 direccion)
    {
        float e = Mathf.Max(1f, f.elongacion);
        if (e <= 1.001f) return 1f;
        float c = direccion.x * Mathf.Cos(f.ejeAngulo) + direccion.z * Mathf.Sin(f.ejeAngulo);
        float c2 = c * c;
        return 1f / Mathf.Sqrt(c2 / e + (1f - c2) * e);
    }

    // Distancia máxima a la que puede llegar el borde (para descartes rápidos).
    public static float Alcance(Foco f) =>
        (f.radioInicial + f.crecimiento * (1f + ExtraLadoRapido)) * ContornoMaximo * Mathf.Sqrt(Mathf.Max(1f, f.elongacion));

    public static Vector3 LadoRapido(Foco f) => Lados[Mathf.Clamp(f.ladoRapido, 0, 3)];

    static float Suave01(float x)
    {
        float t = Mathf.Clamp01(x);
        return t * t * (3f - 2f * t);
    }

    public static Vector3 LadoQuieto(Foco f) => Lados[Mathf.Clamp(f.ladoQuieto, 0, 3)];

    // 1 en los tres lados que avanzan, 0 de frente al lado quieto (igual que en el shader del suelo).
    static float FactorCrecimiento(Foco f, Vector3 direccion)
    {
        Vector3 lado = LadoQuieto(f);
        return 1f - Suave01((direccion.x * lado.x + direccion.z * lado.z) / .75f);
    }

    public static bool DentroDeAlgunFoco(Vector3 p, float margen)
    {
        if (soloPaisaje || EnTutorial) return false;
        foreach (var f in focos)
        {
            float dx = p.x - f.centro.x, dz = p.z - f.centro.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d > Alcance(f) + margen) continue;
            Vector3 dir = d < 1e-4f ? Vector3.right : new Vector3(dx / d, 0f, dz / d);
            if (d <= RadioBorde(f, dir) + margen) return true;
        }
        return false;
    }

    static float Frac(float v) => v - Mathf.Floor(v);

    static float Valor(float x, float y)
    {
        float px = Frac(x * .1031f), py = Frac(y * .1031f), pz = px;
        float d = px * (py + 33.33f) + py * (pz + 33.33f) + pz * (px + 33.33f);
        px += d; py += d; pz += d;
        return Frac((px + py) * pz);
    }

    static float Ruido(float x, float y)
    {
        float cx = Mathf.Floor(x), cy = Mathf.Floor(y);
        float fx = x - cx, fy = y - cy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        return Mathf.Lerp(Mathf.Lerp(Valor(cx, cy), Valor(cx + 1f, cy), fx),
            Mathf.Lerp(Valor(cx, cy + 1f), Valor(cx + 1f, cy + 1f), fx), fy);
    }

    // ------------------------------------------------------------------ Guardado

    public static void VolcarEn(CampaignSaveData data)
    {
        if (data == null) return;
        data.focosIncendioBosque = new List<float>(focos.Count * DatosPorFoco);
        data.focosIncendioBosqueIniciados = Activos;
        data.focosIncendioBosqueSemillaMapa = semillaMapa;
        if (!data.focosIncendioBosqueIniciados) return;
        foreach (var f in focos)
        {
            data.focosIncendioBosque.Add(f.centro.x);
            data.focosIncendioBosque.Add(f.centro.y);
            data.focosIncendioBosque.Add(f.centro.z);
            data.focosIncendioBosque.Add(f.radioInicial);
            data.focosIncendioBosque.Add(f.crecimiento);
            data.focosIncendioBosque.Add(f.semilla);
            data.focosIncendioBosque.Add(f.ladoQuieto);
            data.focosIncendioBosque.Add(f.ladoRapido);
            data.focosIncendioBosque.Add(f.elongacion);
            data.focosIncendioBosque.Add(f.ejeAngulo);
        }
    }

    // x, y, z, radio inicial, crecimiento, semilla, lado quieto, lado rápido, elongación, eje
    const int DatosPorFoco = 10;

    public static void RestaurarDesde(CampaignSaveData data)
    {
        focos.Clear();
        horasSinRevisar = 0f;
        soloPaisaje = false;
        inicializados = !EnTutorial && data != null && data.focosIncendioBosqueIniciados;
        semillaMapa = inicializados ? data.focosIncendioBosqueSemillaMapa : 0;
        var v = data != null ? data.focosIncendioBosque : null;
        // Un formato distinto (versión de prueba anterior) se descarta y los focos se vuelven a crear.
        if (inicializados && v != null && v.Count % DatosPorFoco != 0) inicializados = false;
        if (inicializados && v != null)
        {
            for (int i = 0; i + DatosPorFoco - 1 < v.Count && focos.Count < MaxFocos; i += DatosPorFoco)
            {
                float radioInicial = Mathf.Clamp(v[i + 3], .1f, RadioMaximo);
                focos.Add(new Foco
                {
                    centro = new Vector3(v[i], v[i + 1], v[i + 2]),
                    radioInicial = radioInicial,
                    crecimiento = Mathf.Clamp(v[i + 4], 0f, RadioMaximo - radioInicial),
                    semilla = v[i + 5],
                    ladoQuieto = Mathf.Clamp(Mathf.RoundToInt(v[i + 6]), 0, 3),
                    ladoRapido = Mathf.Clamp(Mathf.RoundToInt(v[i + 7]), 0, 3),
                    elongacion = Mathf.Clamp(v[i + 8], 1f, 2f),
                    ejeAngulo = v[i + 9]
                });
            }
        }
        Version++;
    }

    // ------------------------------------------------------------------ Utilidades

    static string L(string es, string en, string pt, string zh)
    {
        switch (PresagioCatalog.ObtenerIdiomaActual())
        {
            case TRADU.IdiomaIngles: return en;
            case TRADU.IdiomaPortugues: return pt;
            case TRADU.IdiomaChinoSimplificado: return zh;
            default: return es;
        }
    }

    static List<Nodo> ListaNodos()
    {
        var cm = CampaignManager.Instance;
        return cm != null && cm.scMapaManager != null && cm.scMapaManager.scContenedordeNodos != null
            ? cm.scMapaManager.scContenedordeNodos.listTodosNodos : null;
    }

    static bool NodoActivo(Nodo nodo) => nodo != null && nodo.gameObject.activeInHierarchy;

    static int SemillaMapaActual()
    {
        var decorador = Decorador();
        return decorador != null ? decorador.GetReliefSeed() : 0;
    }

    static MapDecorator Decorador()
    {
        var cm = CampaignManager.Instance;
        return cm != null && cm.scAtributosZona != null ? cm.scAtributosZona.GetComponent<MapDecorator>() : null;
    }

    static void RecolectarCaminos()
    {
        var decorador = Decorador();
        if (decorador != null) decorador.RecolectarTramosParaFuego(tramosCaminos);
        else tramosCaminos.Clear();
    }

    static Bounds LimitesTerreno(out bool hay)
    {
        var cm = CampaignManager.Instance;
        var terreno = cm != null && cm.scAtributosZona != null ? cm.scAtributosZona.TexturaTerreno : null;
        hay = terreno != null;
        if (!hay) return default;
        Bounds b = terreno.bounds;
        b.Expand(new Vector3(-2.4f, 0f, -2.4f));
        return b;
    }

    static float DistXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
