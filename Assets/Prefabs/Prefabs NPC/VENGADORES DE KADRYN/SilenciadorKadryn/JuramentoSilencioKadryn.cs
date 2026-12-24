using System.Threading.Tasks;
using UnityEngine;

public sealed class JuramentoSilencioKadryn : IAHabilidad
{
    const int Mental = 3, Dificultad = 15, Duracion = 2, Recarga = 4, CostoAP = 3;
    [SerializeField] AudioClip susurro;
    void Awake()
    {
        nombre = "Juramento de Silencio";
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        hAlcance = 4;
        hAncho = 1;
        hCooldownMax = Recarga;
        esHostil = true;
        esMelee = afectaObstaculos = false;
        prioridad = 11;
        costoAP = CostoAP;
        if (!susurro) susurro = Resources.Load<AudioClip>("AudioNPC/SilenciadorKadryn/SusurroJuramento");
    }
    // En sigilo la IA debe acercarse si no tiene la espada al alcance.
    internal static bool PuedeUsarDesdePosicionActual(Unidad usuario) =>
        usuario != null && usuario.ObtenerEstaEscondido() <= 0;

    public override object EstablecerObjetivoPrioritario()
    {
        foreach (object candidato in objPosibles)
            if (candidato is Unidad enemigo && enemigo && enemigo.HP_actual > 0 && enemigo.estado_silenciado <= 0 && enemigo.CasillaPosicion)
                return enemigo;
        return null;
    }
    public override async Task ActivarHabilidad()
    {
        if (!PuedeResolverAccionIA() || !PuedeUsarDesdePosicionActual(scEstaUnidad)) return;
        object blanco = EstablecerObjetivoPrioritario();
        if (blanco == null || !scEstaUnidad || scEstaUnidad.ObtenerAPActual() < CostoAP || hActualCooldown > 0) return;
        scEstaUnidad.CambiarAPActual(-CostoAP);
        // Resolver como lanzamiento no melee: prepara gesto y conserva la preparación de IA.
        PrepararInicioAnimacion(null, blanco);
        scEstaUnidad.ReproducirAnimacionHabilidadNoHostil();
        const int demoraMs = 450;
        const float preparacion = demoraMs * .001f;
        var secuencia = SecuenciaNPC.De(scEstaUnidad);
        int marca = secuencia?.PrepararContacto("Juramento", preparacion) ?? 0;
        var hilo = SilenciadorVfx.Preparar(scEstaUnidad, blanco as Unidad, preparacion);
        bool contacto = false;
        try
        {
            await BattleManager.DelayCombateAsync(demoraMs);
            if (!PuedeResolverAccionIA() || !PuedeUsarDesdePosicionActual(scEstaUnidad)) return;
            contacto = true;
            hActualCooldown = hCooldownMax;
            secuencia?.ResolverContacto(marca, true);
            if (susurro) AjustesAudio.ReproducirClipEnPunto(susurro, transform.position, .8f);
            AplicarEfectosHabilidad(blanco);
        }
        finally
        {
            if (hilo) hilo.Terminar(contacto);
            secuencia?.ResolverContacto(marca, false);
        }
    }

    public override void EjecutarEfectosHabilidad(object blanco)
    {
        if (blanco is not Unidad objetivo || !objetivo || objetivo.HP_actual <= 0) return;
        // TiradaSalvacion devuelve true si el objetivo NO se salva.
        bool aplicado = objetivo.TiradaSalvacion(Mental, Dificultad) && Estados.AplicarSilenciado(objetivo, Duracion);
        SilenciadorVfx.Sello(objetivo, aplicado);
    }
}
