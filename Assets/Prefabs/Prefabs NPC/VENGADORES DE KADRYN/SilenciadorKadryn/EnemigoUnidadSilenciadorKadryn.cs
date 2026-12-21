using UnityEngine;

public sealed class EnemigoUnidadSilenciadorKadryn : Unidad
{
    const string BonoSombras = "Acecho del Silenciador";
    Buff buffAcecho;
    public override void ComienzoBatallaEnemigo()
    {
        base.ComienzoBatallaEnemigo();
        if (!TryGetComponent<ReaccionRetiradaVelada>(out _))
            gameObject.AddComponent<ReaccionRetiradaVelada>();
        if (BattleManager.Instance && !BattleManager.Instance.EsEmboscadaDelJugadorSilenciador)
            GanarEscondido(1);
    }
    public override void GanarEscondido(int n)
    {
        base.GanarEscondido(n);
        CancelInvoke(nameof(QuitarBonoSombras));
        if (buffAcecho && TieneBuffNombre(BonoSombras)) return;
        var buff = new Buff {
            buffNombre = BonoSombras, boolfDebufftBuff = true, DuracionBuffRondas = -1,
            cantAtaque = 2, esStackeable = false
        };
        buff.AplicarBuff(this);
        buffAcecho = ComponentCopier.CopyComponent(buff, gameObject);
    }
    public override void PerderEscondido()
    {
        base.PerderEscondido();
        CancelInvoke(nameof(QuitarBonoSombras));
        Invoke(nameof(QuitarBonoSombras), 1.2f);
    }
    void QuitarBonoSombras()
    {
        if (ObtenerEstaEscondido() != 0) return;
        if (TieneBuffNombre(BonoSombras)) RemoverBuffNombre(BonoSombras);
        buffAcecho = null;
    }
}
