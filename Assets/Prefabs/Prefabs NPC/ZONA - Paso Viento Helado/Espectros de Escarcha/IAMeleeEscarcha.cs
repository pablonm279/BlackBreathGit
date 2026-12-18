using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Base de los ataques cuerpo a cuerpo de frio de los Espectros de Escarcha.
// Cada habilidad define sus numeros; la tirada, el roce/golpe/critico y el dano viven aca.
public abstract class IAMeleeEscarcha : IAHabilidad
{
    protected abstract string NombreHabilidad { get; }
    protected abstract int Dados { get; }
    protected abstract int Caras { get; }
    protected abstract int DanioFijo { get; }
    protected abstract int BonusAtaque { get; }
    protected virtual int BonusRangoCritico => 0;
    protected virtual int CooldownMax => 0;
    protected virtual int CooldownInicial => 0;
    protected virtual int PrioridadIA => 0;
    protected virtual int CostoAPHabilidad => 2;

    // Dano extra de frio que se suma al dado (por ejemplo, Escarcha Devorada del Grito).
    protected virtual int DanioExtra() { return 0; }

    // Se llama cuando el ataque impacta (roce, golpe o critico). 1 = roce, 2 = golpe, 3 = critico.
    protected virtual void AlImpactar(Unidad objetivo, int resultado) { }

    void Awake()
    {
        nombre = NombreHabilidad;
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        hAncho = 1;
        esMelee = true;
        hAlcance = 1;
        hCooldownMax = CooldownMax;
        esHostil = true;
        prioridad = PrioridadIA;
        costoAP = CostoAPHabilidad;
        afectaObstaculos = true;
        hActualCooldown = CooldownInicial;
    }

    void Start()
    {
        prioridad = PrioridadIA;
    }

    public async override Task ActivarHabilidad()
    {
        scEstaUnidad.CambiarAPActual(-costoAP);
        hActualCooldown = hCooldownMax;

        object objetivo = EstablecerObjetivoPrioritario();
        await PrepararInicioAnimacionConImpactoAsync(objetivo);
    }

    float TirarDanio()
    {
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras) + DanioFijo + DanioExtra();
        return danio / 100f * (100f + scEstaUnidad.mod_DanioPorcentaje);
    }

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (obj is Unidad objetivo)
        {
            int resultado = TiradaAtaque(
                objetivo.ObtenerdefensaActual(),
                scEstaUnidad.mod_CarFuerza,
                BonusAtaque,
                scEstaUnidad.mod_CriticoRangoDado + BonusRangoCritico,
                objetivo);

            if (resultado == -1)
            {
                objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
                scEstaUnidad.EstablecerAPActualA(0); // pifia: termina su turno
                return;
            }

            if (resultado == 0)
            {
                objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
                return;
            }

            float danio = TirarDanio();
            if (resultado == 1)
            {
                danio -= danio / 2f; // roce: -50%
            }

            objetivo.RecibirDanio(danio, 5, resultado == 3, scEstaUnidad);
            EscarchaVfx.Impacto(objetivo, resultado);
            VfxKit.Destello(VfxKit.Pecho(objetivo,.56f),new Color(.53f,.87f,1f),.04f,this is IAAbrazoInvierno ? .54f : .31f,.17f,.25f,.42f);
            AlImpactar(objetivo, resultado);
            objetivo.AplicarDebuffPorAtaquesreiterados(1);
        }
        else if (obj is Obstaculo obstaculo)
        {
            obstaculo.RecibirDanio(TirarDanio(), 5, false, scEstaUnidad);
        }
    }

    public override object EstablecerObjetivoPrioritario()
    {
        Unidad duenia = gameObject.GetComponent<Unidad>();
        if (duenia == null) { return null; }

        List<Unidad> unidades = objPosibles.OfType<Unidad>().ToList();
        if (unidades.Count > 0)
        {
            return unidades
                .OrderByDescending(u => u.CasillaPosicion.posX)
                .ThenBy(u => Mathf.Abs(u.CasillaPosicion.posY - duenia.CasillaPosicion.posY))
                .First();
        }

        return objPosibles.OfType<Obstaculo>().FirstOrDefault();
    }
}
