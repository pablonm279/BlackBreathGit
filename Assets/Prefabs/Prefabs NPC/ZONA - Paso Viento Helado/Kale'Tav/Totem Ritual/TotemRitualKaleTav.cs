using UnityEngine;

// Tótem Ritual Kale'Tav: unidad inmóvil (esInmobil) que avanza el ritual en cada turno (IAProgresoRitual).
// Guarda la etapa actual, mantiene el VFX persistente y avisa cuando cae.
public class TotemRitualKaleTav : Unidad
{
    [Header("Ritual")]
    public int etapaRitual;

    private TotemRitualVfx vfxRitual;
    private bool destruccionProcesada;

    public bool RitualCompleto => etapaRitual >= KaleTavTotemRitual.EtapaFinal;

    void LateUpdate()
    {
        if (destruccionProcesada || etapaRitual < 0)
        {
            return;
        }

        if (vfxRitual == null && CasillaPosicion != null && HP_actual > 0f)
        {
            vfxRitual = TotemRitualVfx.Adjuntar(this);
        }

        if (HP_actual <= 0f && BattleManager.Instance != null)
        {
            destruccionProcesada = true;
            if (vfxRitual != null) { vfxRitual.Apagar(); }
            TotemRitualVfx.Derrumbe(this);
            KaleTavTotemRitual.ProcesarTotemDestruido(this);
        }
    }

    public void AvanzarEtapa()
    {
        if (RitualCompleto)
        {
            return;
        }

        if (etapaRitual > 0)
        {
            RemoverBuffNombre(NombreBuffEtapa(etapaRitual));
        }

        etapaRitual++;
        AplicarBuffEtapa(etapaRitual);

        if (vfxRitual == null) { vfxRitual = TotemRitualVfx.Adjuntar(this); }
        vfxRitual.FijarEtapa(etapaRitual);

        if (RitualCompleto)
        {
            KaleTavTotemRitual.MarcarRitualCompletado();
        }
    }

    public static string NombreBuffEtapa(int etapa)
    {
        return "Ritual " + KaleTavTotemRitual.Romano(etapa);
    }

    void AplicarBuffEtapa(int etapa)
    {
        Buff buff = new Buff();
        buff.buffNombre = NombreBuffEtapa(etapa);
        buff.buffDescr = etapa >= KaleTavTotemRitual.EtapaFinal
            ? KaleTavTotemRitual.T(
                "El ritual se ha completado.",
                "The ritual is complete.",
                "O ritual foi concluído.",
                "仪式已完成。")
            : KaleTavTotemRitual.T(
                "Etapa " + etapa + " de " + KaleTavTotemRitual.EtapaFinal + ". Destrúyelo antes de que el ritual se complete.",
                "Stage " + etapa + " of " + KaleTavTotemRitual.EtapaFinal + ". Destroy it before the ritual is complete.",
                "Etapa " + etapa + " de " + KaleTavTotemRitual.EtapaFinal + ". Destrua-o antes que o ritual se complete.",
                "第 " + etapa + "/" + KaleTavTotemRitual.EtapaFinal + " 阶段。在仪式完成前摧毁它。");
        buff.boolfDebufftBuff = true;
        buff.DuracionBuffRondas = -1;
        buff.esStackeable = false;
        buff.AplicarBuff(this, null, false);
        ComponentCopier.CopyComponent(buff, gameObject);
    }
}
