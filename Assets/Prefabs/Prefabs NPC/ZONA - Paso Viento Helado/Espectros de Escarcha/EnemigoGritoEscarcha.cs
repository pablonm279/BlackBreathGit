using UnityEngine;

// Grito de Escarcha (Tier 3). Etereo, inmune al frio, vulnerable al fuego (se configuran en el prefab).
// Pasiva "Devorar Escarcha": al empezar su turno absorbe los Picos de Escarcha contiguos (tope 3 por turno).
// Por cada pico se cura 5% de su vida maxima y gana "Escarcha Devorada": +1d6 de dano de frio por 2 turnos.
public class EnemigoGritoEscarcha : Unidad
{
    public const string NombreBuffEscarchaDevorada = "Escarcha Devorada";
    private const int MaxPicosPorTurno = 3;
    private const float CuracionPorPico = 0.05f;
    private const int DuracionBuffRondas = 2;

    public override void ActualizarClaseComienzoTurno()
    {
        base.ActualizarClaseComienzoTurno();

        if (HP_actual <= 0f || CasillaPosicion == null)
        {
            return;
        }

        var picos = EscarchaUtil.PicosAdyacentes(CasillaPosicion);
        int absorbidos = 0;
        foreach (PicoEscarcha pico in picos)
        {
            if (absorbidos >= MaxPicosPorTurno) { break; }

            EscarchaVfx.Absorcion(this, pico.transform.position);
            VfxKit.AnilloVertical(VfxKit.Pecho(this,.68f),new Color(.52f,.85f,1f),.62f,.08f,.47f,.45f);
            pico.Absorber();
            absorbidos++;

            RecibirCuracion(Mathf.Max(1f, mod_maxHP * CuracionPorPico), false);
            AplicarBuffEscarchaDevorada();
        }

        if (absorbidos > 0) SecuenciaNPC.De(this)?.Lanzar("Absorber");
        if (absorbidos > 0 && BattleManager.Instance != null)
        {
            BattleManager.Instance.EscribirLog(TRADU.i.Traducir("Devorar Escarcha") + ": " + uNombre + " x" + absorbidos);
        }
    }

    void AplicarBuffEscarchaDevorada()
    {
        Buff buff = new Buff();
        buff.buffNombre = NombreBuffEscarchaDevorada;
        buff.boolfDebufftBuff = true;
        buff.DuracionBuffRondas = DuracionBuffRondas;
        buff.buffDescr = TRADU.i.Traducir("+1d6 de daño de frío en sus ataques.");
        buff.AplicarBuff(this);
        ComponentCopier.CopyComponent(buff, gameObject);
    }

    // Suma 1d6 de frio por cada buff "Escarcha Devorada" activo en la unidad.
    public static int DanioBonoEscarchaDevorada(Unidad unidad)
    {
        if (unidad == null) { return 0; }

        int pilas = 0;
        foreach (Buff buff in unidad.GetComponents<Buff>())
        {
            if (buff != null && buff.buffNombre == NombreBuffEscarchaDevorada) { pilas++; }
        }

        return pilas > 0 ? TiradaDeDados.TirarDanio(unidad, pilas, 6) : 0;
    }
}
