using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public sealed class IAAullidoDeFuego : IAHabilidad
{
    public const int Enfriamiento = 4;
    public const int Dificultad = 13;
    protected override int PausaAntesVolverMs => 0;

    void Awake()
    {
        nombre = "Aullido de fuego";
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        hAncho = 1;
        hAlcance = 10;
        esMelee = afectaObstaculos = false;
        esHostil = omitirAnimacionDeUso = true;
        prioridad = 30;
        costoAP = 3;
        hCooldownMax = Enfriamiento;
        hActualCooldown = 0;
    }

    bool EnFila(Unidad u)
    {
        var origen = scEstaUnidad.CasillaPosicion;
        return u && u.HP_actual > 0 && u.CasillaPosicion && origen &&
            u.CasillaPosicion.lado != origen.lado && u.CasillaPosicion.posY == origen.posY;
    }

    public override List<object> ListaHayObjetivosAlAlcance()
    {
        objPosibles.Clear();
        if (!scEstaUnidad || !scEstaUnidad.CasillaPosicion || !BattleManager.Instance) return objPosibles;
        bool detecta = TryGetComponent(out IAUnidad ia) && ia.bPuedeVerEscondidos;
        foreach (var u in BattleManager.Instance.lUnidadesTotal)
            if (EnFila(u) && (detecta || u.ObtenerEstaEscondido() == 0)) objPosibles.Add(u);
        return objPosibles;
    }

    public override object EstablecerObjetivoPrioritario() => objPosibles.OfType<Unidad>()
        .Where(EnFila).OrderByDescending(u => u.CasillaPosicion.posX).FirstOrDefault();

    public override async Task ActivarHabilidad()
    {
        if (hActualCooldown > 0 || ListaHayObjetivosAlAlcance().Count == 0) return;
        // Un rival visible habilita el área. También alcanza a los ocultos de la misma fila.
        var blancos = BattleManager.Instance.lUnidadesTotal.Where(EnFila).Distinct()
            .OrderByDescending(u => u.CasillaPosicion.posX).ToList();
        scEstaUnidad.CambiarAPActual(-costoAP);
        hActualCooldown = hCooldownMax;
        await PrepararInicioAnimacionConImpactoAsync(blancos.Cast<object>().ToList(), null, () => Exhalar(blancos));
    }

    async Task Exhalar(List<Unidad> blancos)
    {
        var anim = SecuenciaNPC.De(scEstaUnidad);
        int marca = anim?.PrepararContacto("Aullido", .56f) ?? 0;
        await BattleManager.DelayCombateAsync(560);
        bool sigue = PuedeResolverAccionIA();
        anim?.ResolverContacto(marca, sigue);
        if (!sigue) return;

        var origen = scEstaUnidad.CasillaPosicion;
        var fila = origen.ObtenerCasillasLadoOpuesto().Where(c => c && c.posY == origen.posY)
            .OrderByDescending(c => c.posX).ToList();
        if (fila.Count == 0) return;
        var fondo = fila[fila.Count - 1];
        var boca = anim?.BocaIgnea() ?? VfxKit.PuntoSalida(scEstaUnidad);
        var fin = fondo.transform.position + Vector3.up * (.38f * VfxKit.Cas);
        var fuego = AullidoFuegoVfx.Emitir(scEstaUnidad, boca, fin);
        AudioCombateVariado.Sonar("AudioNPC/Acciones/LlamaradaLoboIgneo", .66f, .11f, variante: 1);
        int anterior = 0;
        foreach (var casilla in fila)
        {
            if (!fuego || !PuedeResolverAccionIA()) return;
            int llegada = fuego.LlegadaMs(casilla.transform.position);
            await BattleManager.DelayCombateAsync(Mathf.Max(0, llegada - anterior));
            anterior = Mathf.Max(anterior, llegada);
            if (!PuedeResolverAccionIA()) return;
            var blanco = blancos.FirstOrDefault(u => EnFila(u) && u.CasillaPosicion == casilla);
            if (blanco)
            {
                blancos.Remove(blanco);
                AplicarEfectosHabilidad(blanco);
            }
            else if (!casilla.Presente && !casilla.GetComponent<TrampaFuego>())
            {
                // La misma llama persistente que coloca el nodo incendiado del bosque.
                casilla.gameObject.AddComponent<TrampaFuego>().Inicializar();
            }
        }
        await BattleManager.DelayCombateAsync(850 - anterior);
    }

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (!(obj is Unidad blanco) || !EnFila(blanco)) return;
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, 2, 10) * (1f + scEstaUnidad.mod_DanioPorcentaje / 100f);
        bool falla = blanco.TiradaSalvacion(Unidad.TipoSalvacionReflejos, Dificultad);
        AullidoFuegoVfx.Impacto(blanco, falla);
        blanco.RecibirDanioSinBonusElemental(falla ? danio : danio * .5f, 4, false, scEstaUnidad);
        if (falla && blanco.HP_actual > 0)
            Estados.Aplicar_Ardiendo(blanco, Random.Range(3, 5), scEstaUnidad);
    }
}
