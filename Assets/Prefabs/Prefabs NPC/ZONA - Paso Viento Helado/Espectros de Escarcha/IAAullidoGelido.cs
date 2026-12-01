// Grito de Escarcha: ataque normal (Garra), 1d8+2 de frio.
public class IAAullidoGelido : IAMeleeEscarcha
{
    protected override string NombreHabilidad => "Garra";
    protected override int Dados => 1;
    protected override int Caras => 8;
    protected override int DanioFijo => 2;
    protected override int BonusAtaque => 6;
    protected override int DanioExtra() { return EnemigoGritoEscarcha.DanioBonoEscarchaDevorada(scEstaUnidad); }
}
