using UnityEngine;

public class ReaccionOportunistaRufian : Reaccion
{
    private const int PausaAntesDeContraatacarMs = 500;
    private const int TiempoAlImpactoMs = 360;
    private bool contraataqueEnCurso;
    private IAEspadaLargaRufian espada;

    private void Awake()
    {
        TipoTrigger = 1;
        permanente = true;
        nombre = "Oportunista";
        descripcion = BitacoraTextos.T(
            "Reacción: cuando un enemigo falla un ataque melee contra esta unidad, contraataca con su espada larga. Un uso por turno.",
            "Reaction: when an enemy misses a melee attack against this unit, it counterattacks with its longsword. One use per turn.",
            "Reação: quando um inimigo erra um ataque corpo a corpo contra esta unidade, ela contra-ataca com sua espada longa. Um uso por turno.",
            "反应：当敌人对该单位的近战攻击未命中时，以长剑反击。每回合一次。");
        scEstaUnidad = GetComponent<Unidad>();
        espada = GetComponent<IAEspadaLargaRufian>();
        RestaurarUso();
    }

    public void RestaurarUso()
    {
        usos = 1;
    }

    public override async void AplicarEfectos(Unidad atacante, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
    {
        BattleManager batalla = BattleManager.Instance;
        if (!melee || usos <= 0 || contraataqueEnCurso || batalla == null || !PuedeContraatacar(atacante))
        {
            return;
        }

        usos--;
        contraataqueEnCurso = true;
        Unidad turno = batalla.unidadActiva;
        int ronda = batalla.RondaNro;
        batalla.AbrirContraataquePendiente();
        try
        {
            string nombreReaccion = RotularReaccion();
            await BattleManager.DelayCombateAsync(PausaAntesDeContraatacarMs);
            if (!SigueContexto(batalla, turno, ronda, atacante)) return;

            AudioCombateVariado.Sonar("AudioNPC/Acciones/IAEspadaLargaRufian", .54f, .22f);
            scEstaUnidad.ReproducirAnimacionAtaque();
            SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Oportunista", TiempoAlImpactoMs * .001f);
            await BattleManager.DelayCombateAsync(TiempoAlImpactoMs);
            if (!SigueContexto(batalla, turno, ronda, atacante)) return;

            if (espada == null) espada = GetComponent<IAEspadaLargaRufian>();
            if (espada == null || !espada.isActiveAndEnabled) return;

            string nombreUnidad = TRADU.i != null ? TRADU.i.Traducir(scEstaUnidad.uNombre) : scEstaUnidad.uNombre;
            espada.EjecutarContraataque(atacante, SuerteCombate.TirarD20(scEstaUnidad));
            batalla.EscribirLog(nombreUnidad + " " + (TRADU.i != null ? TRADU.i.Traducir("reacciona con ") : "reacciona con ") + nombreReaccion + ".");
        }
        finally
        {
            contraataqueEnCurso = false;
            if (batalla != null) batalla.CerrarContraataquePendiente();
        }
    }

    private bool PuedeContraatacar(Unidad atacante)
    {
        return this != null && isActiveAndEnabled
            && atacante != null && atacante.isActiveAndEnabled && atacante.HP_actual > 0f
            && scEstaUnidad != null && scEstaUnidad.isActiveAndEnabled && scEstaUnidad.HP_actual > 0f;
    }

    private bool SigueContexto(BattleManager batalla, Unidad turno, int ronda, Unidad atacante)
    {
        return batalla != null && batalla.SigueTurnoContraataque(turno, ronda) && PuedeContraatacar(atacante);
    }
}
