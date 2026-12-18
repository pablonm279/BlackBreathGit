using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Progreso Ritual I..VI: una vez por turno del Tótem.
// - Sube la etapa del ritual (buff "Ritual N" + VFX persistente mas intenso). En la etapa 5 el ritual se completa.
// - Cura 10% de la vida maxima a cada Kale'Tav vivo en el campo.
// - No hace daño a los personajes del jugador (desde 2026-12-08 solo cura).
public class IAProgresoRitual : IAHabilidad
{
    private TotemRitualKaleTav totem;

    void Awake()
    {
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        totem = scEstaUnidad as TotemRitualKaleTav;
        nombre = NombreParaEtapa(1);
        hAncho = 5;
        hAlcance = 10;
        esMelee = false;
        hCooldownMax = 1;
        hActualCooldown = 0;
        esHostil = false;
        ignoraProvocacion = true;
        afectaObstaculos = false;
        prioridad = 100;
        costoAP = 1;
        fuerzaPoseAtaque = true;
        omitirFocoCamara = false;
    }

    static string NombreParaEtapa(int etapa)
    {
        string romano = KaleTavTotemRitual.Romano(etapa);
        return KaleTavTotemRitual.T(
            "Progreso Ritual " + romano,
            "Ritual Progress " + romano,
            "Progresso Ritual " + romano,
            "仪式进程 " + romano);
    }

    // Solo se apunta a si mismo, mientras el ritual no este completo.
    public override List<object> ListaHayObjetivosAlAlcance()
    {
        objPosibles.Clear();
        if (totem != null && !totem.RitualCompleto && totem.HP_actual > 0f)
        {
            nombre = NombreParaEtapa(totem.etapaRitual + 1);
            objPosibles.Add(totem);
        }

        return objPosibles;
    }

    public override object EstablecerObjetivoPrioritario()
    {
        return totem;
    }

    public override async Task ActivarHabilidad()
    {
        scEstaUnidad.CambiarAPActual(-(int)scEstaUnidad.ObtenerAPActual()); // un solo uso por turno
        hActualCooldown = hCooldownMax;

        PrepararInicioAnimacion(null, totem);
        float f = DracoHieloVfx.FactorTiempo();
    SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Ritual",.50f*f);
        await BattleManager.DelayCombateAsync(Mathf.RoundToInt(500 * f));

        if (!PuedeResolverAccionIA() || totem == null)
        {
            return;
        }

        AplicarEfectosHabilidad(totem);
        await BattleManager.DelayCombateAsync(Mathf.RoundToInt(700 * f));
    }

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (totem == null || BattleManager.Instance == null)
        {
            return;
        }

        BattleManager bm = BattleManager.Instance;
        totem.AvanzarEtapa();
        for(int i=0;i<3;++i)
            VfxKit.AnilloVertical(VfxKit.Pecho(totem,.33f+i*.23f),new Color(.98f,.12f,.17f),.19f+.048f*totem.etapaRitual,.065f,.23f+i*.082f,.48f);
        int etapa = totem.etapaRitual;

        if (totem.RitualCompleto)
        {
            bm.EscribirLog("<color=#FF3D00>" + KaleTavTotemRitual.T(
                "¡El ritual Kale'Tav se ha completado! Ya no puede detenerse.",
                "The Kale'Tav ritual is complete! It can no longer be stopped.",
                "O ritual Kale'Tav foi concluído! Já não pode ser detido.",
                "凯尔塔夫仪式已完成！再也无法阻止。") + "</color>");
        }
        else
        {
            bm.EscribirLog("<color=#B3122E>" + KaleTavTotemRitual.T(
                "El ritual avanza: etapa " + etapa + "/" + KaleTavTotemRitual.EtapaFinal + ".",
                "The ritual advances: stage " + etapa + "/" + KaleTavTotemRitual.EtapaFinal + ".",
                "O ritual avança: etapa " + etapa + "/" + KaleTavTotemRitual.EtapaFinal + ".",
                "仪式推进：第 " + etapa + "/" + KaleTavTotemRitual.EtapaFinal + " 阶段。") + "</color>");
        }

        // Curacion a los Kale'Tav vivos.
        if (bm.ladoA != null)
        {
            foreach (Unidad u in new List<Unidad>(bm.ladoA.unidadesLado))
            {
                if (u == null || u == totem || u.HP_actual <= 0f || !u.TieneTag(KaleTavRituales.TagKaleTav))
                {
                    continue;
                }

                if (u.HP_actual < u.mod_maxHP)
                {
                    u.RecibirCuracion(u.mod_maxHP * KaleTavTotemRitual.CuracionKaleTavPorcentaje, true);
                    TotemRitualVfx.CuracionRitual(u);
                }
            }
        }
    }
}
