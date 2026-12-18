using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class IALenguetazo : IAHabilidad
{

    [SerializeField] public int pPrioridad = 15;
    [SerializeField] private int bonusAtaque = 3;
    [SerializeField] private float danioBase = 5f;
    [SerializeField] private int tipoDanio = 3; // 3: Contundente
    // Lenguetazo A a 48 fps. Contacto en 96 y fin de la recogida en 124.
    private const int ContactoMs = 2000;
    private const int RecogidaMs = 584;
    internal const int EsperaMinimaMs = ContactoMs + RecogidaMs + 400;

    protected override int PausaAntesVolverMs => ContactoMs + RecogidaMs;

    void Awake()
    {
        nombre = "Saborear";
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        hAncho = 1;
        esMelee = false;
        hAlcance = 3;
        hCooldownMax = 3;
        hActualCooldown = 0;
        esHostil = true;
        prioridad = pPrioridad;
        costoAP = 1;
        afectaObstaculos = false;
    }

    void Start()
    {
        prioridad = pPrioridad;
    }

    public async override Task ActivarHabilidad()
    {
        scEstaUnidad.CambiarAPActual(-costoAP);

        object objetivo = EstablecerObjetivoPrioritario();

        PrepararInicioAnimacion(null, objetivo);
        scEstaUnidad.ReproducirAnimacionAtaque();
        SecuenciaNPC.De(scEstaUnidad)?.Lenguetazo(objetivo as Unidad);
        await BattleManager.DelayCombateAsync(ContactoMs);

        hActualCooldown = hCooldownMax;
        if (!PuedeResolverAccionIA()) return;
        AplicarEfectosHabilidad(objetivo);
        await BattleManager.DelayCombateAsync(RecogidaMs);
    }

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (obj is Unidad objetivo)
        {
            float defensaObjetivo = objetivo.ObtenerdefensaActual();
            int resultadoTirada = TiradaAtaque(defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, scEstaUnidad.mod_CriticoRangoDado, objetivo);
            EnemigoVfx.Golpe(EnemigoVfx.Estilo.Lengua, scEstaUnidad, objetivo, resultadoTirada);

            if (resultadoTirada <= 0)
            {
                objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
                if (resultadoTirada == -1)
                {
                    scEstaUnidad.EstablecerAPActualA(0);
                }
                return;
            }

            float danio = danioBase;
            danio = danio / 100f * (100f + scEstaUnidad.mod_DanioPorcentaje);

            bool esCritico = resultadoTirada == 3;

            if (resultadoTirada == 1)
            {
                danio *= 0.5f; // Roce
            }

            objetivo.RecibirDanio(danio, tipoDanio, esCritico, scEstaUnidad);

            if (objetivo.HP_actual > 0)
            {
                AplicarDebuffSaboreado(objetivo);
            }

            objetivo.AplicarDebuffPorAtaquesreiterados(1);
        }
        else if (obj is Obstaculo obstaculo)
        {
            float danio = danioBase;
            danio = danio / 100f * (100f + scEstaUnidad.mod_DanioPorcentaje);
            obstaculo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
        }
    }

    private void AplicarDebuffSaboreado(Unidad objetivo)
    {
        if (objetivo == null)
        {
            return;
        }

        objetivo.RemoverBuffNombre("Saboreado");

        Buff saboreado = new Buff
        {
            buffNombre = "Saboreado",
            buffDescr = "",
            boolfDebufftBuff = false,
            DuracionBuffRondas = 3,
            cantDefensa = -1,
            cantTsMental = -2,
            esBuffVisibleUI = true,
            esRemovible = true,
            esStackeable = false
        };

        saboreado.AplicarBuff(objetivo, scEstaUnidad, true);
        ComponentCopier.CopyComponent(saboreado, objetivo.gameObject);
    }

    public override object EstablecerObjetivoPrioritario()
    {
        Unidad unidadDuena = gameObject.GetComponent<Unidad>();
        if (unidadDuena == null)
        {
            return null;
        }

        var unidades = objPosibles.OfType<Unidad>()
            .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
            .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDuena.CasillaPosicion.posY))
            .ToList();

        if (unidades.Any())
        {
            return unidades.First();
        }

        return objPosibles.OfType<Obstaculo>().FirstOrDefault();
    }
}
