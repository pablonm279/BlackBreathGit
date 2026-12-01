// Suspiro de Escarcha: 1d6+1 de frio, critico en 19-20.
public class IARoceGelido : IAMeleeEscarcha
{
    protected override string NombreHabilidad => "Roce Gélido";
    protected override int Dados => 1;
    protected override int Caras => 6;
    protected override int DanioFijo => 1;
    protected override int BonusAtaque => 4;
    protected override int BonusRangoCritico => 1; // 19-20
}
