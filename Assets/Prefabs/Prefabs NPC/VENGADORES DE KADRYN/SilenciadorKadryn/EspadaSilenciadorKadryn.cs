using System.Threading.Tasks;
using UnityEngine;

public sealed class EspadaSilenciadorKadryn : IAHabilidad
{
    const int Dados = 2, Caras = 6, BonoBase = 4, Cortante = 1, CostoAP = 2;
    // Propuesta provisional editable: solo impacto de espada desde Escondido.
    [SerializeField, Min(0)] int bonoPlanoDesdeSombras = 2;
    public override bool EsIntrinsecaDuranteSilencio => true;
    void Awake()
    {
        nombre = "Espada del Silenciador";
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        hAlcance = hAncho = 1;
        hCooldownMax = 0;
        esMelee = esHostil = afectaObstaculos = true;
        costoAP = CostoAP;
        prioridad = 10;
    }
    public override object EstablecerObjetivoPrioritario()
    {
        object obstaculo = null;
        foreach (object candidato in objPosibles)
        {
            if (candidato is Unidad enemigo && enemigo && enemigo.HP_actual > 0 && enemigo.CasillaPosicion) return enemigo;
            if (obstaculo == null && candidato is Obstaculo obj && obj) obstaculo = obj;
        }
        return obstaculo;
    }
    public override async Task ActivarHabilidad()
    {
        if (!PuedeResolverAccionIA()) return;
        object blanco = EstablecerObjetivoPrioritario();
        if (blanco == null || !scEstaUnidad || scEstaUnidad.ObtenerAPActual() < CostoAP) return;
        scEstaUnidad.CambiarAPActual(-CostoAP);
        await PrepararInicioAnimacionConImpactoAsync(blanco);
    }
    public override void EjecutarEfectosHabilidad(object blanco)
    {
        if (!scEstaUnidad) return;
        if (blanco is Obstaculo obstaculo && obstaculo)
        {
            float d = (TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras) + BonoBase) * (1f+scEstaUnidad.mod_DanioPorcentaje/100f);
            bool desdeSombras = scEstaUnidad.ObtenerEstaEscondido() > 0;
            if (desdeSombras) scEstaUnidad.PerderEscondido();
            Vector3 contacto = obstaculo.puntoEntrante ? obstaculo.puntoEntrante.position
                : obstaculo.transform.position + Vector3.up * (.35f * VfxKit.Cas);
            SilenciadorVfx.Espada(scEstaUnidad, contacto, 2, desdeSombras);
            obstaculo.RecibirDanio(d, Cortante, false, scEstaUnidad);
            return;
        }
        if (blanco is not Unidad objetivo || !objetivo || objetivo.HP_actual <= 0) return;
        bool oculto = scEstaUnidad.ObtenerEstaEscondido() > 0;
        int resultado = TiradaAtaque(objetivo.ObtenerdefensaActual(), 0, 0, scEstaUnidad.mod_CriticoRangoDado, objetivo);
        var real = Unidad.ObtenerObjetivoRedirigidoSiCorresponde(scEstaUnidad, objetivo);
        SilenciadorVfx.Espada(scEstaUnidad, VfxKit.Pecho(real ? real : objetivo, .70f), resultado, oculto);
        if (resultado <= 0)
        {
            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
            if (resultado < 0) scEstaUnidad.EstablecerAPActualA(0);
        }
        else
        {
            float d = (TiradaDeDados.TirarDanio(scEstaUnidad, Dados, Caras) + BonoBase + (oculto ? bonoPlanoDesdeSombras : 0))
                * (1f + scEstaUnidad.mod_DanioPorcentaje/100f) * (resultado == 1 ? .5f : 1f);
            objetivo.RecibirDanio(d, Cortante, resultado == 3, scEstaUnidad);
        }
        objetivo.AplicarDebuffPorAtaquesreiterados(1);
    }
}