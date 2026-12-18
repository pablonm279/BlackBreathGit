using UnityEngine;

public class EnemigoUnidadRufianEspadachin : Unidad
{
    private bool recibioEvasionInicial;

    internal void AplicarEvasionInicialUnaVez()
    {
        if (recibioEvasionInicial) return;
        recibioEvasionInicial = true;
        estado_evasion = Mathf.Max(estado_evasion, 2);
    }

    public override void ComienzoBatallaEnemigo()
    {
        base.ComienzoBatallaEnemigo();
        AplicarEvasionInicialUnaVez();

        ReaccionOportunistaRufian reaccion = GetComponent<ReaccionOportunistaRufian>();
        if (reaccion == null)
        {
            reaccion = gameObject.AddComponent<ReaccionOportunistaRufian>();
        }

        reaccion.RestaurarUso();
    }

    public override void ActualizarClaseComienzoTurno()
    {
        base.ActualizarClaseComienzoTurno();

        ReaccionOportunistaRufian reaccion = GetComponent<ReaccionOportunistaRufian>();
        if (reaccion != null)
        {
            reaccion.RestaurarUso();
        }
    }
}
