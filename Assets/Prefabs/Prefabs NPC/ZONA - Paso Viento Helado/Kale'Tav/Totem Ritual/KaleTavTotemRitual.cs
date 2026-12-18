using System.Collections.Generic;
using UnityEngine;

// Estado del combate de ritual Kale'Tav (formato con refuerzos de ambos lados).
// - Un Tótem Ritual aparece en la retaguardia enemiga (columna 1, filas 2-4).
// - En cada turno suyo avanza el ritual una etapa; en la etapa 5 el ritual queda completado
//   aunque despues se gane la batalla.
// - Si el tótem cae antes, cada Kale'Tav en el campo tira TS Mental CD 13; si falla, huye y cuenta como destruido.
// MenuBatallas lee RitualCompletadoEnBatalla al resolver el resultado.
public static class KaleTavTotemRitual
{
    public const string RutaPrefabTotem = "KaleTav/Totem Ritual Kale'Tav";
    public const int EtapaFinal = 5;
    public const int MaxBrujas = 2;      // tope de Brujas Kale'Tav por combate de ritual (iniciales + refuerzos)
    public const int ColumnaTotem = 1;   // retaguardia enemiga
    public const int FilaMinTotem = 2;
    public const int FilaMaxTotem = 4;

    public const int DificultadTSProgreso = 10;   // TS Mental de los personajes en cada etapa
    public const int DanioProgresoDados = 1;      // 1d8 Arcano
    public const int DanioProgresoCaras = 8;
    public const int TipoDanioArcano = 8;
    public const float CuracionKaleTavPorcentaje = 0.10f;
    public const int DificultadTSHuida = 13;      // TS Mental de los Kale'Tav al caer el tótem
    public const int TipoSalvacionMental = 3;
    public const float PausaEntreHuidas = 0.45f;  // segundos entre la reacción de cada Kale'Tav al caer el tótem

    public static bool BatallaRitualActiva { get; private set; }
    public static bool RitualCompletadoEnBatalla { get; private set; }
    public static bool TotemDestruido { get; private set; }

    public static void IniciarBatalla(bool esRitual)
    {
        BatallaRitualActiva = esRitual;
        RitualCompletadoEnBatalla = false;
        TotemDestruido = false;
    }

    public static void Reiniciar()
    {
        IniciarBatalla(false);
    }

    public static void MarcarRitualCompletado()
    {
        if (BatallaRitualActiva)
        {
            RitualCompletadoEnBatalla = true;
        }
    }

    // Lo llama AdministradorEscenas antes de colocar al resto de los enemigos, para que la casilla este libre.
    public static GameObject CrearTotem()
    {
        if (!BatallaRitualActiva)
        {
            return null;
        }

        GameObject prefab = Resources.Load<GameObject>(RutaPrefabTotem);
        if (prefab == null)
        {
            Debug.LogWarning("[KaleTavTotemRitual] No se encontro el prefab del Tótem Ritual en Resources/" + RutaPrefabTotem);
            return null;
        }

        return Object.Instantiate(prefab);
    }

    public static int FilaAleatoriaTotem()
    {
        return Random.Range(FilaMinTotem, FilaMaxTotem + 1);
    }

    public static string Romano(int n)
    {
        switch (n)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            case 5: return "V";
            case 6: return "VI";
            default: return n.ToString();
        }
    }

    // El tótem cayo: la tribu se quiebra.
    public static void ProcesarTotemDestruido(Unidad totem)
    {
        if (TotemDestruido)
        {
            return;
        }

        TotemDestruido = true;
        BattleManager bm = BattleManager.Instance;
        if (bm == null || bm.ladoA == null)
        {
            return;
        }

        bm.EscribirLog(CombatLogFormatter.EventoValour("<color=#FF6A3D>" + T(
            "¡El Tótem Ritual se derrumba! Los Kale'Tav vacilan (TS Mental CD " + DificultadTSHuida + ").",
            "The Ritual Totem collapses! The Kale'Tav waver (Mental Save DC " + DificultadTSHuida + ").",
            "O Totem Ritual desmorona! Os Kale'Tav vacilam (TS Mental CD " + DificultadTSHuida + ").",
            "仪式图腾崩塌了！凯尔塔夫族人动摇了（心智豁免 DC " + DificultadTSHuida + "）。") + "</color>"));

        // Sin el tótem no llegan mas Kale'Tav: se cancelan los refuerzos enemigos pendientes.
        if (BatallaRitualActiva && bm.CancelarRefuerzosEnemigosPendientes() > 0)
        {
            bm.EscribirLog(CombatLogFormatter.EventoValour("<color=#FF6A3D>" + T(
                "Sin el tótem, los refuerzos Kale'Tav no llegarán.",
                "Without the totem, the Kale'Tav reinforcements will not come.",
                "Sem o totem, os reforços Kale'Tav não virão.",
                "图腾已毁，凯尔塔夫的援军不会再来。") + "</color>"));
        }

        bm.StartCoroutine(RutinaHuidaEscalonada(bm, totem));
    }

    // Cada Kale'Tav reacciona por separado, con una pausa breve entre uno y otro.
    static System.Collections.IEnumerator RutinaHuidaEscalonada(BattleManager bm, Unidad totem)
    {
        foreach (Unidad u in new List<Unidad>(bm.ladoA.unidadesLado))
        {
            if (u == null || u == totem || u.HP_actual <= 0f || !u.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!u.TieneTag(KaleTavRituales.TagKaleTav) || bm.unidadActiva == u)
            {
                continue;
            }

            yield return new WaitForSeconds(PausaEntreHuidas);
            if (bm == null || u == null || u.HP_actual <= 0f || !u.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!u.TieneTag(KaleTavRituales.TagKaleTav) || bm.unidadActiva == u)
            {
                continue;
            }

            string nombre = TRADU.i != null ? TRADU.i.Traducir(u.uNombre) : u.uNombre;
            if (!u.TiradaSalvacion(TipoSalvacionMental, DificultadTSHuida)) // FALSE = se salva
            {
                bm.EscribirLog(CombatLogFormatter.EventoValour(nombre + T(
                    " resiste y sigue luchando.",
                    " holds firm and keeps fighting.",
                    " resiste e continua lutando.",
                    "坚守阵地，继续战斗。")));
                continue;
            }

            _ = u.GenerarTextoFlotante(T("Huye", "Flees", "Foge", "逃跑"), new Color(1f, 0.55f, 0.35f), FloatingTextContext.Resist);
            BitacoraArchivo.RegistrarMuerteEnemigo(u); // cuenta como destruido
            if (u.RetirarseDeBatallaPorMoral())
            {
                bm.EscribirLog(CombatLogFormatter.EventoValour(nombre + T(
                    " pierde la fe en el ritual y huye.",
                    " loses faith in the ritual and flees.",
                    " perde a fé no ritual e foge.",
                    "对仪式失去信心，逃走了。")));
            }
        }
    }

    public static string T(string es, string en, string pt, string zh)
    {
        return BitacoraTextos.T(es, en, pt, zh);
    }
}
