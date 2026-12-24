using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BanterBattleDirector : MonoBehaviour
{
    private enum EtapaMoral
    {
        MuyBaja,
        Baja,
        Media,
        Alta,
        MuyAlta
    }

    private static BanterBattleDirector instance;
    private readonly HashSet<string> lineasUsadas = new HashSet<string>();
    private readonly HashSet<int> muertesProcesadas = new HashSet<int>();
    private readonly HashSet<int> primerosTurnosProcesados = new HashSet<int>();
    private readonly HashSet<int> vidaCriticaProcesada = new HashSet<int>();
    private readonly HashSet<int> criticosRecibidosPendientes = new HashSet<int>();
    private static readonly BanterLineaLocal[] lineasProtectorCaravana =
    {
        new BanterLineaLocal(
            "protector_inicio_01",
            BanterDisparador.ComenzarBatalla,
            "Protejamos a los que no pueden hacerlo...",
            "Let us protect those who cannot protect themselves...",
            "Vamos proteger aqueles que não podem se proteger...",
            "让我们守护那些无力自保的人……"),
        new BanterLineaLocal(
            "protector_inicio_02",
            BanterDisparador.ComenzarBatalla,
            "¡Por la caravana!",
            "For the caravan!",
            "Pela caravana!",
            "为了车队！"),
        new BanterLineaLocal(
            "protector_inicio_03",
            BanterDisparador.ComenzarBatalla,
            "¡Luchemos! Por llegar a Serria...",
            "Let us fight! So we may reach Serria...",
            "Lutemos! Para chegarmos a Serria...",
            "战斗吧！为了抵达塞里亚……")
    };
    private static readonly BanterLineaLocal[] lineasEmboscadaEnemiga =
    {
        new BanterLineaLocal(
            "emboscada_enemiga_01",
            BanterDisparador.EmboscadaEnemiga,
            "¡Emboscada! ¡A las armas!",
            "Ambush! To arms!",
            "Emboscada! Às armas!",
            "有埋伏！拿起武器！"),
        new BanterLineaLocal(
            "emboscada_enemiga_02",
            BanterDisparador.EmboscadaEnemiga,
            "¡Enemigos a la vista! ¡En guardia!",
            "Enemies in sight! On your guard!",
            "Inimigos à vista! Em guarda!",
            "发现敌人！准备迎战！"),
        new BanterLineaLocal(
            "emboscada_enemiga_03",
            BanterDisparador.EmboscadaEnemiga,
            "¡Nos atacan! ¡Mantengan la formación!",
            "We’re under attack! Hold formation!",
            "Estamos sob ataque! Mantenham a formação!",
            "我们遭到攻击！保持阵型！")
    };
    // Emboscada que interrumpe el homenaje a los caidos (ObituarioHomenajes.HomenajeInterrumpido): reemplaza la alerta de inicio.
    private static readonly BanterLineaLocal[] lineasFuriaHomenaje =
    {
        new BanterLineaLocal(
            "furia_homenaje_01",
            BanterDisparador.EmboscadaEnemiga,
            "¡Ni siquiera nos dejan despedirlos en paz!",
            "They won't even let us say goodbye in peace!",
            "Nem nos deixam nos despedir em paz!",
            "连让我们好好送别他们都不行！"),
        new BanterLineaLocal(
            "furia_homenaje_02",
            BanterDisparador.EmboscadaEnemiga,
            "¡Interrumpieron el lamento! ¡Que lo paguen con sangre!",
            "They interrupted the mourning! Make them pay in blood!",
            "Interromperam o lamento! Que paguem com sangue!",
            "他们打断了哀悼！让他们血债血偿！"),
        new BanterLineaLocal(
            "furia_homenaje_03",
            BanterDisparador.EmboscadaEnemiga,
            "¿Ni ante una tumba tienen respeto? ¡Acabemos con ellos!",
            "Not even a grave earns their respect? Let's finish them!",
            "Nem diante de um túmulo têm respeito? Vamos acabar com eles!",
            "连在坟前都不知敬畏？干掉他们！"),
        new BanterLineaLocal(
            "furia_homenaje_04",
            BanterDisparador.EmboscadaEnemiga,
            "¡Por los caídos! ¡Que no quede ninguno en pie!",
            "For the fallen! Leave none of them standing!",
            "Pelos caídos! Que nenhum fique de pé!",
            "为了逝者！一个都别放过！")
    };
    private static readonly BanterLineaLocal[] lineasLlegadaEnemiga =
    {
        new BanterLineaLocal(
            "llegada_enemiga_01",
            BanterDisparador.LlegadaEnemiga,
            "\u00A1Son {0}! \u00A1Cuidado!",
            "{0}! Watch out!",
            "S\u00E3o {0}! Cuidado!",
            "是{0}！小心！"),
        new BanterLineaLocal(
            "llegada_enemiga_02",
            BanterDisparador.LlegadaEnemiga,
            "\u00A1Ah\u00ED vienen {0}! \u00A1Prep\u00E1rense!",
            "{0} incoming! Get ready!",
            "L\u00E1 v\u00EAm {0}! Preparem-se!",
            "{0}来了！做好准备！"),
        new BanterLineaLocal(
            "llegada_enemiga_03",
            BanterDisparador.LlegadaEnemiga,
            "\u00A1{0}! \u00A1Mantengan la formaci\u00F3n!",
            "{0}! Hold formation!",
            "{0}! Mantenham a forma\u00E7\u00E3o!",
            "{0}！保持阵型！")
    };
    private static readonly BanterLineaLocal lineaLlegadaEnemigaSinFaccion =
        new BanterLineaLocal(
            "llegada_enemiga_failsafe",
            BanterDisparador.LlegadaEnemiga,
            "\u00A1A luchar!",
            "To battle!",
            "\u00C0 luta!",
            "战斗！");
    private BattleManager battleManager;
    private AdministradorEscenas administradorEscenas;
    private Coroutine idleTurnoRoutine;
    private Unidad unidadTurnoObservada;
    private bool batallaIniciada;
    private bool suprimirBanterComienzoPorIntroEmboscada;
    private bool etapaMoralInicializada;
    private EtapaMoral ultimaEtapaMoral;
    private int ultimoFramePifia = -1;
    private int ultimoActorPifia;
    private int ultimoFrameCritico = -1;
    private int ultimoActorCritico;

    public static void Instalar(BattleManager manager)
    {
        if (manager == null)
        {
            return;
        }

        if (instance != null)
        {
            instance.Reiniciar(manager);
            return;
        }

        BanterBattleDirector director = manager.GetComponent<BanterBattleDirector>();
        if (director == null)
        {
            director = manager.gameObject.AddComponent<BanterBattleDirector>();
        }
        director.Reiniciar(manager);
        instance = director;
    }

    public static void Finalizar()
    {
        instance?.CerrarBatalla();
    }

    public static void NotificarInicioTurno(Unidad unidad)
    {
        instance?.ProcesarInicioTurno(unidad);
    }

    public static void NotificarIntroEmboscadaEnemiga(IReadOnlyList<Unidad> heroes)
    {
        instance?.EmitirAlertaIntroEmboscada(heroes);
    }

    public static void NotificarIntroBatallaNormal(
        IReadOnlyList<Unidad> heroes,
        string nombreFaccionEnemiga)
    {
        instance?.EmitirAlertaIntroBatallaNormal(heroes, nombreFaccionEnemiga);
    }

    public static void NotificarEscapeAliado(Unidad unidadQueEscapa)
    {
        if (instance == null)
        {
            return;
        }

        instance.IntentarDisparar(
            BanterDisparador.AliadoEscapa,
            1f,
            instance.ObtenerCompanerosVivos(unidadQueEscapa));
    }

    private void Reiniciar(BattleManager manager)
    {
        if (idleTurnoRoutine != null)
        {
            StopCoroutine(idleTurnoRoutine);
            idleTurnoRoutine = null;
        }

        battleManager = manager;
        administradorEscenas =
            manager != null ? manager.GetComponentInParent<AdministradorEscenas>() : null;
        lineasUsadas.Clear();
        muertesProcesadas.Clear();
        primerosTurnosProcesados.Clear();
        vidaCriticaProcesada.Clear();
        criticosRecibidosPendientes.Clear();
        unidadTurnoObservada = null;
        batallaIniciada = false;
        suprimirBanterComienzoPorIntroEmboscada = false;
        etapaMoralInicializada = false;
        ultimoFramePifia = -1;
        ultimoActorPifia = 0;
        ultimoFrameCritico = -1;
        ultimoActorCritico = 0;
    }

    private void CerrarBatalla()
    {
        if (idleTurnoRoutine != null)
        {
            StopCoroutine(idleTurnoRoutine);
            idleTurnoRoutine = null;
        }
        unidadTurnoObservada = null;
        battleManager = null;
    }

    public static void NotificarResultadoAtaque(Unidad atacante, Unidad receptor, int resultado)
    {
        if (instance == null)
        {
            return;
        }

        if (resultado < 0 && instance.EsAliadoJugador(atacante))
        {
            int actorId = atacante != null ? atacante.GetInstanceID() : 0;
            if (instance.ultimoFramePifia == Time.frameCount
                && instance.ultimoActorPifia == actorId)
            {
                return;
            }
            instance.ultimoFramePifia = Time.frameCount;
            instance.ultimoActorPifia = actorId;
            instance.IntentarDisparar(
                BanterDisparador.Pifia,
                0.5f,
                instance.ObtenerCompanerosVivos(atacante));
        }
        else if (resultado == 3)
        {
            if (instance.EsAliadoJugador(atacante))
            {
                int actorId = atacante.GetInstanceID();
                if (instance.ultimoFrameCritico != Time.frameCount
                    || instance.ultimoActorCritico != actorId)
                {
                    instance.ultimoFrameCritico = Time.frameCount;
                    instance.ultimoActorCritico = actorId;
                    instance.IntentarDisparar(
                        BanterDisparador.CriticoRealizado,
                        0.5f,
                        new List<Unidad> { atacante });
                }
            }

            if (instance.EsAliadoVivo(receptor))
            {
                instance.criticosRecibidosPendientes.Add(receptor.GetInstanceID());
                instance.IntentarDisparar(
                    BanterDisparador.CriticoRecibido,
                    0.3f,
                    new List<Unidad> { receptor });
            }
        }
    }

    public static void NotificarDanio(
        Unidad causante,
        Unidad receptor,
        bool esCritico,
        bool causaMuerte)
    {
        if (instance == null || receptor == null)
        {
            return;
        }

        bool entraEnVidaCritica = !causaMuerte
            && instance.EsAliadoVivo(receptor)
            && receptor.mod_maxHP > 0f
            && receptor.HP_actual / receptor.mod_maxHP < 0.3f
            && instance.vidaCriticaProcesada.Add(receptor.GetInstanceID());
        bool criticoYaProcesado = esCritico
            && instance.criticosRecibidosPendientes.Remove(receptor.GetInstanceID());

        if (entraEnVidaCritica)
        {
            instance.IntentarDisparar(
                BanterDisparador.VidaCritica,
                0.8f,
                new List<Unidad> { receptor });
        }
        else if (esCritico
            && !criticoYaProcesado
            && instance.EsAliadoVivo(receptor))
        {
            instance.IntentarDisparar(
                BanterDisparador.CriticoRecibido,
                0.3f,
                new List<Unidad> { receptor });
        }
        if (!causaMuerte || !instance.muertesProcesadas.Add(receptor.GetInstanceID()))
        {
            return;
        }

        BanterBattleUI.InvalidarHablante(receptor);

        if (instance.EsEnemigo(receptor) && instance.EsAliadoJugador(causante))
        {
            instance.IntentarDisparar(
                BanterDisparador.EnemigoDerrotado,
                0.6f,
                instance.ObtenerCompanerosVivos(causante));
        }
        else if (instance.EsAliadoJugador(receptor))
        {
            instance.IntentarDisparar(
                BanterDisparador.AliadoDerrotado,
                1f,
                instance.ObtenerAliadosVivos(receptor));
        }
    }

    public static void NotificarRefuerzoEnemigo()
    {
        if (instance == null)
        {
            return;
        }

        instance.IntentarDisparar(
            BanterDisparador.RefuerzoEnemigo,
            0.5f,
            instance.ObtenerAliadosVivos());
    }

    public static void NotificarMoral(float porcentaje)
    {
        instance?.ProcesarMoral(porcentaje);
    }

    public static void NotificarHabilidadAliada(
        Unidad usuario,
        List<object> objetivos,
        bool esHostil)
    {
        if (instance == null || esHostil || !instance.EsAliadoJugador(usuario) || objetivos == null)
        {
            return;
        }

        List<Unidad> receptores = new List<Unidad>();
        for (int i = 0; i < objetivos.Count; i++)
        {
            Unidad receptor = objetivos[i] as Unidad;
            if (receptor != null
                && receptor != usuario
                && instance.EsAliadoJugador(receptor)
                && receptor.HP_actual > 0
                && !receptores.Contains(receptor))
            {
                receptores.Add(receptor);
            }
        }

        if (receptores.Count > 0)
        {
            Unidad receptorElegido = receptores[Random.Range(0, receptores.Count)];
            instance.IntentarDisparar(
                BanterDisparador.HabilidadAliadaRecibida,
                0.4f,
                new List<Unidad> { receptorElegido });
        }
    }

    private void ProcesarInicioTurno(Unidad unidad)
    {
        if (!batallaIniciada)
        {
            batallaIniciada = true;
            if (!etapaMoralInicializada && battleManager != null)
            {
                ProcesarMoral(battleManager.ObtenerValourGlobalAliadosPctActual());
            }
        }

        if (EsAliadoVivo(unidad)
            && primerosTurnosProcesados.Add(unidad.GetInstanceID()))
        {
            if (suprimirBanterComienzoPorIntroEmboscada)
            {
                suprimirBanterComienzoPorIntroEmboscada = false;
            }
            else if (EsProtectorCaravana(unidad))
            {
                BanterLineaLocal lineaProtector =
                    lineasProtectorCaravana[Random.Range(0, lineasProtectorCaravana.Length)];
                EmitirLinea(
                    unidad,
                    lineaProtector,
                    BanterDisparador.ComenzarBatalla);
            }
            else
            {
                IntentarDisparar(
                    BanterDisparador.ComenzarBatalla,
                    0.6f,
                    new List<Unidad> { unidad });
            }
        }

        unidadTurnoObservada = unidad;
        if (idleTurnoRoutine != null)
        {
            StopCoroutine(idleTurnoRoutine);
            idleTurnoRoutine = null;
        }

        if (!TutorialCombateActivo())
        {
            idleTurnoRoutine = StartCoroutine(EsperarIdleTurno(unidad));
        }
    }

    private void EmitirAlertaIntroEmboscada(IReadOnlyList<Unidad> heroes)
    {
        if (heroes == null || heroes.Count < 1)
        {
            return;
        }

        List<Unidad> candidatos = new List<Unidad>();
        for (int i = 0; i < heroes.Count; i++)
        {
            Unidad heroe = heroes[i];
            if (EsAliadoVivo(heroe))
            {
                candidatos.Add(heroe);
            }
        }

        if (candidatos.Count < 1)
        {
            return;
        }

        Unidad hablante = candidatos[Random.Range(0, candidatos.Count)];
        BanterLineaLocal[] pool = ObituarioHomenajes.HomenajeInterrumpido ? lineasFuriaHomenaje : lineasEmboscadaEnemiga;
        BanterLineaLocal linea = pool[Random.Range(0, pool.Length)];
        suprimirBanterComienzoPorIntroEmboscada = true;
        EmitirLinea(hablante, linea, BanterDisparador.EmboscadaEnemiga);
    }

    private void EmitirAlertaIntroBatallaNormal(
        IReadOnlyList<Unidad> heroes,
        string nombreFaccionEnemiga)
    {
        if (heroes == null || heroes.Count < 1)
        {
            return;
        }

        List<Unidad> candidatos = new List<Unidad>();
        for (int i = 0; i < heroes.Count; i++)
        {
            Unidad heroe = heroes[i];
            if (EsAliadoVivo(heroe))
            {
                candidatos.Add(heroe);
            }
        }

        if (candidatos.Count < 1)
        {
            return;
        }

        Unidad hablante = candidatos[Random.Range(0, candidatos.Count)];
        if (ObituarioHomenajes.HomenajeInterrumpido)
        {
            suprimirBanterComienzoPorIntroEmboscada = true;
            EmitirLinea(hablante, lineasFuriaHomenaje[Random.Range(0, lineasFuriaHomenaje.Length)], BanterDisparador.EmboscadaEnemiga);
            return;
        }

        BanterLineaLocal linea = string.IsNullOrWhiteSpace(nombreFaccionEnemiga)
            ? lineaLlegadaEnemigaSinFaccion
            : lineasLlegadaEnemiga[Random.Range(0, lineasLlegadaEnemiga.Length)];
        string texto = linea.ObtenerTextoActual();
        if (!string.IsNullOrWhiteSpace(nombreFaccionEnemiga))
        {
            texto = string.Format(texto, nombreFaccionEnemiga);
        }

        suprimirBanterComienzoPorIntroEmboscada = true;
        string clave = ClaveLinea(hablante, linea);
        BanterBattleUI.Emitir(
            hablante,
            texto,
            DuracionParaTexto(texto),
            Prioridad(BanterDisparador.LlegadaEnemiga),
            false,
            () => lineasUsadas.Add(clave));
    }

    private IEnumerator EsperarIdleTurno(Unidad unidad)
    {
        yield return new WaitForSecondsRealtime(30f);

        if (TutorialCombateActivo())
        {
            idleTurnoRoutine = null;
            yield break;
        }

        while (battleManager != null
            && battleManager.unidadActiva == unidad
            && battleManager.bOcupado)
        {
            yield return null;
        }

        if (battleManager != null
            && battleManager.unidadActiva == unidad
            && unidadTurnoObservada == unidad
            && !TutorialCombateActivo())
        {
            IntentarDisparar(
                BanterDisparador.IdleTurno,
                1f,
                ObtenerAliadosVivos());
        }

        idleTurnoRoutine = null;
    }

    private bool TutorialCombateActivo()
    {
        return battleManager != null
            && battleManager.scTutorialCombate != null
            && battleManager.scTutorialCombate.tutorialCombateActivo;
    }

    private void ProcesarMoral(float porcentaje)
    {
        EtapaMoral etapaActual = CalcularEtapaMoral(porcentaje);
        if (!etapaMoralInicializada)
        {
            etapaMoralInicializada = true;
            ultimaEtapaMoral = etapaActual;
            return;
        }
        if (!batallaIniciada)
        {
            ultimaEtapaMoral = etapaActual;
            return;
        }

        if (etapaActual > ultimaEtapaMoral)
        {
            IntentarDisparar(
                BanterDisparador.MoralAumentaEtapa,
                1f,
                ObtenerAliadosVivos());
        }
        else if (etapaActual < ultimaEtapaMoral)
        {
            IntentarDisparar(
                BanterDisparador.MoralDisminuyeEtapa,
                1f,
                ObtenerAliadosVivos());
        }

        ultimaEtapaMoral = etapaActual;
    }

    private void IntentarDisparar(
        BanterDisparador disparador,
        float probabilidad,
        List<Unidad> candidatos)
    {
        if (candidatos == null || candidatos.Count == 0)
        {
            return;
        }

        List<Unidad> hablantes = new List<Unidad>();
        List<List<BanterLineaLocal>> lineasDisponibles = new List<List<BanterLineaLocal>>();
        for (int i = 0; i < candidatos.Count; i++)
        {
            Unidad candidato = candidatos[i];
            if (!EsAliadoVivo(candidato))
            {
                continue;
            }

            IReadOnlyList<BanterLineaLocal> lineas =
                BanterContenidoLocal.ObtenerLineas(candidato, disparador);
            List<BanterLineaLocal> disponibles = new List<BanterLineaLocal>();
            for (int j = 0; j < lineas.Count; j++)
            {
                BanterLineaLocal linea = lineas[j];
                if (linea != null
                    && !string.IsNullOrWhiteSpace(linea.Id)
                    && !string.IsNullOrWhiteSpace(linea.ObtenerTextoActual())
                    && !lineasUsadas.Contains(ClaveLinea(candidato, linea)))
                {
                    disponibles.Add(linea);
                }
            }

            if (disponibles.Count > 0)
            {
                hablantes.Add(candidato);
                lineasDisponibles.Add(disponibles);
            }
        }

        if (hablantes.Count == 0 || Random.value > Mathf.Clamp01(probabilidad))
        {
            return;
        }

        int indiceHablante = Random.Range(0, hablantes.Count);
        List<BanterLineaLocal> opciones = lineasDisponibles[indiceHablante];
        BanterLineaLocal elegida = opciones[Random.Range(0, opciones.Count)];
        EmitirLinea(hablantes[indiceHablante], elegida, disparador);

        if (hablantes.Count > 1
            && PermiteRespuesta(disparador)
            && Random.value <= 0.1f)
        {
            int indiceRespuesta = Random.Range(0, hablantes.Count - 1);
            if (indiceRespuesta >= indiceHablante)
            {
                indiceRespuesta++;
            }

            List<BanterLineaLocal> opcionesRespuesta = lineasDisponibles[indiceRespuesta];
            BanterLineaLocal respuesta =
                opcionesRespuesta[Random.Range(0, opcionesRespuesta.Count)];
            EmitirLinea(hablantes[indiceRespuesta], respuesta, disparador);
        }
    }

    private void EmitirLinea(
        Unidad hablante,
        BanterLineaLocal linea,
        BanterDisparador disparador)
    {
        string texto = linea.ObtenerTextoActual();
        string clave = ClaveLinea(hablante, linea);
        BanterBattleUI.Emitir(
            hablante,
            texto,
            DuracionParaTexto(texto),
            Prioridad(disparador),
            false,
            () => lineasUsadas.Add(clave));
    }

    private static float DuracionParaTexto(string texto)
    {
        int caracteresExtra = Mathf.Max(0, (texto?.Length ?? 0) - 70);
        return Mathf.Clamp(4f + caracteresExtra * 0.018f, 4f, 5.5f) + 1.5f;
    }

    private static bool PermiteRespuesta(BanterDisparador disparador)
    {
        return disparador == BanterDisparador.ComenzarBatalla
            || disparador == BanterDisparador.AliadoDerrotado
            || disparador == BanterDisparador.RefuerzoEnemigo
            || disparador == BanterDisparador.MoralAumentaEtapa
            || disparador == BanterDisparador.MoralDisminuyeEtapa;
    }

    private List<Unidad> ObtenerCompanerosVivos(Unidad unidadExcluida)
    {
        return ObtenerAliadosVivos(unidadExcluida);
    }

    private List<Unidad> ObtenerAliadosVivos(Unidad unidadExcluida = null)
    {
        List<Unidad> aliados = new List<Unidad>();
        if (battleManager == null || battleManager.ladoB == null || battleManager.ladoB.unidadesLado == null)
        {
            return aliados;
        }

        for (int i = 0; i < battleManager.ladoB.unidadesLado.Count; i++)
        {
            Unidad unidad = battleManager.ladoB.unidadesLado[i];
            if (unidad != unidadExcluida && EsAliadoVivo(unidad))
            {
                aliados.Add(unidad);
            }
        }
        return aliados;
    }

    private bool EsAliadoVivo(Unidad unidad)
    {
        return EsAliadoJugador(unidad)
            && unidad.HP_actual > 0
            && !muertesProcesadas.Contains(unidad.GetInstanceID())
            && unidad.gameObject.activeInHierarchy;
    }

    private bool EsProtectorCaravana(Unidad unidad)
    {
        if (unidad == null)
        {
            return false;
        }

        if (administradorEscenas == null && battleManager != null)
        {
            administradorEscenas =
                battleManager.GetComponentInParent<AdministradorEscenas>();
        }

        Personaje personaje = administradorEscenas != null
            ? administradorEscenas.ObtenerPersonajeDesdeUnidad(unidad)
            : null;
        return personaje != null
            && personaje.TieneRasgo(PersonajeTraitCatalog.TraitLiderCaravana);
    }

    private bool EsAliadoJugador(Unidad unidad)
    {
        return unidad != null
            && battleManager != null
            && battleManager.ladoB != null
            && battleManager.ladoB.unidadesLado != null
            && battleManager.ladoB.unidadesLado.Contains(unidad);
    }

    private bool EsEnemigo(Unidad unidad)
    {
        return unidad != null
            && battleManager != null
            && battleManager.ladoA != null
            && battleManager.ladoA.unidadesLado != null
            && battleManager.ladoA.unidadesLado.Contains(unidad);
    }

    private static EtapaMoral CalcularEtapaMoral(float porcentaje)
    {
        if (porcentaje < 15f) return EtapaMoral.MuyBaja;
        if (porcentaje < 40f) return EtapaMoral.Baja;
        if (porcentaje < 70f) return EtapaMoral.Media;
        if (porcentaje < 90f) return EtapaMoral.Alta;
        return EtapaMoral.MuyAlta;
    }

    private static int Prioridad(BanterDisparador disparador)
    {
        switch (disparador)
        {
            case BanterDisparador.EmboscadaEnemiga:
            case BanterDisparador.LlegadaEnemiga:
            case BanterDisparador.AliadoDerrotado:
                return 3;
            case BanterDisparador.MoralAumentaEtapa:
            case BanterDisparador.MoralDisminuyeEtapa:
            case BanterDisparador.RefuerzoEnemigo:
            case BanterDisparador.VidaCritica:
            case BanterDisparador.AliadoEscapa:
                return 2;
            case BanterDisparador.CriticoRecibido:
            case BanterDisparador.CriticoRealizado:
            case BanterDisparador.EnemigoDerrotado:
                return 1;
            default:
                return 0;
        }
    }

    private static string ClaveLinea(Unidad unidad, BanterLineaLocal linea)
    {
        string clase = unidad != null ? unidad.GetType().FullName : "Unidad";
        return clase + ":" + linea.Id;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
