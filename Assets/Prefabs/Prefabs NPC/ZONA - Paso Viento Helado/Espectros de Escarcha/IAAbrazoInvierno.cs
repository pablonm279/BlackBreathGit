using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Grito de Escarcha: ataque especial cada 3 turnos. Fortaleza CD 15 o Congelado x2, y deja Trampas de Hielo
// alrededor del objetivo si el ataque impacta.
public class IAAbrazoInvierno : IAMeleeEscarcha
{
    private const int CdFortaleza = 15;
    private const int StacksCongelado = 2;
    private const int MaxTrampas = 4;

    protected override string NombreHabilidad => "Abrazo del Invierno";
    protected override int Dados => 1;
    protected override int Caras => 8;
    protected override int DanioFijo => 8; // 2 base + 6 de frio extra
    protected override int BonusAtaque => 8;
    protected override int CooldownMax => 3;
    protected override int CooldownInicial => Random.Range(1, 4); // 1 a 3: no actuan siempre igual
    protected override int PrioridadIA => 10;
    protected override int CostoAPHabilidad => 3;
    protected override int DanioExtra() { return EnemigoGritoEscarcha.DanioBonoEscarchaDevorada(scEstaUnidad); }

    protected override void AlImpactar(Unidad objetivo, int resultado)
    {
        if (objetivo == null) { return; }

        EscarchaVfx.Abrazo(objetivo);

        // Fortaleza (1). true = no se salva.
        if (objetivo.HP_actual > 0f && objetivo.TiradaSalvacion(1, CdFortaleza))
        {
            Estados.Aplicar_Congelado(objetivo, StacksCongelado, scEstaUnidad);
        }

        PonerTrampasAlrededor(objetivo);
    }

    void PonerTrampasAlrededor(Unidad objetivo)
    {
        Casilla centro = objetivo.CasillaPosicion;
        if (centro == null) { return; }

        // Ortogonales primero, despues diagonales; solo casillas libres y sin trampa.
        List<Casilla> candidatas = EscarchaUtil.CasillasAdyacentes(centro)
            .Where(c => c.Presente == null && c.GetComponent<Trampa>() == null)
            .OrderBy(c => (c.posX == centro.posX || c.posY == centro.posY) ? 0 : 1)
            .ThenBy(c => Random.value)
            .Take(MaxTrampas)
            .ToList();

        float retraso = 0f;
        foreach (Casilla casilla in candidatas)
        {
            EscarchaVfx.TrampaCrea(casilla, retraso);
            retraso += 0.08f;
            TrampaHieloEscarcha trampa = casilla.gameObject.AddComponent<TrampaHieloEscarcha>();
            trampa.Inicializar();
            trampa.AsignarCreador(scEstaUnidad);
        }
    }
}
