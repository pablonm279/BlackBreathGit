using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public sealed class IAGarraIgnea : IAHabilidad
{
    public override bool EsIntrinsecaDuranteSilencio => true;

    const int Cortante = 1;

    void Awake()
    {
        nombre = "Garra ígnea";
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        hAncho = hAlcance = 1;
        hCooldownMax = hActualCooldown = 0;
        esMelee = esHostil = afectaObstaculos = true;
        prioridad = 1;
        costoAP = 2;
    }

    public override object EstablecerObjetivoPrioritario()
    {
        var blanco = objPosibles.OfType<Unidad>()
            .Where(u => u && u.CasillaPosicion && u.HP_actual > 0)
            .OrderByDescending(u => u.CasillaPosicion.posX)
            .ThenBy(u => Mathf.Abs(u.CasillaPosicion.posY - scEstaUnidad.CasillaPosicion.posY))
            .FirstOrDefault();
        return (object)blanco ?? objPosibles.OfType<Obstaculo>().FirstOrDefault();
    }

    public override async Task ActivarHabilidad()
    {
        object blanco = EstablecerObjetivoPrioritario();
        if (blanco == null) return;
        scEstaUnidad.CambiarAPActual(-costoAP);
        await PrepararInicioAnimacionConImpactoAsync(blanco);
    }

    float Danio() => TiradaDeDados.TirarDanio(scEstaUnidad, 2, 8) * (1f + scEstaUnidad.mod_DanioPorcentaje / 100f);

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (obj is Obstaculo obstaculo && obstaculo)
        {
            obstaculo.RecibirDanio(Danio(), Cortante, false, scEstaUnidad);
            return;
        }
        if (!(obj is Unidad blanco) || !blanco || blanco.HP_actual <= 0) return;
        int tirada = TiradaAtaque(blanco.ObtenerdefensaActual(), scEstaUnidad.mod_CarFuerza, 0,
            scEstaUnidad.mod_CriticoRangoDado, blanco);
        EnemigoVfx.Golpe(EnemigoVfx.Estilo.GarraIgnea, scEstaUnidad, blanco, tirada);
        if (tirada <= 0)
        {
            blanco.FalloAtaqueRecibido(scEstaUnidad, true);
            if (tirada < 0) scEstaUnidad.EstablecerAPActualA(0);
        }
        else
        {
            // Unidad suma el dado elemental del atacante una sola vez.
            blanco.RecibirDanio(Danio() * (tirada == 1 ? .5f : 1f), Cortante, tirada == 3, scEstaUnidad);
        }
        blanco.AplicarDebuffPorAtaquesreiterados(1);
    }
}
