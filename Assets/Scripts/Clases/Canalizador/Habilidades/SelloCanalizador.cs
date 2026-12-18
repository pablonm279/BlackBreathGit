using UnityEngine;

// Vive sólo durante la preparación de la habilidad.
public sealed class SelloCanalizador : MonoBehaviour
{
    UnidadAnimacionIlustrada motor;
    ClaseCanalizador actor;
    CanalizadorVfx carga;

    public static SelloCanalizador Iniciar(ClaseCanalizador actor, Habilidad habilidad, UnidadAnimacionIlustrada motor)
    {
        if (motor.canalizador == null || !(habilidad is DescargaArcana || habilidad is DescargaDePoder ||
            habilidad is DescargaDesintegradora || habilidad is HojaDeEnergia || habilidad is SifonArcano ||
            habilidad is EscudoEnergetico || habilidad is Instatransporte || habilidad is ManifestacionArcana ||
            habilidad is AcumularEnergia || habilidad is AcumulacionInestable)) return null;
        var sello = actor.gameObject.AddComponent<SelloCanalizador>();
        sello.motor = motor;
        sello.actor = actor;
        if (habilidad is AcumularEnergia)
            actor.GetComponent<UnidadCanalizadorAuraFx>()?.PrepararCarga(sello);
        else
            sello.carga = CanalizadorVfx.Preparar(sello.Palma(), habilidad, actor.ObtenerEnergia());
        return sello;
    }

    Vector3 Palma()
    {
        if (!motor || motor.canalizador == null) return VfxKit.PuntoSalida(actor);
        var rect = (RectTransform)motor.transform;
        var mano = motor.canalizador.Mano(1);
        return rect.TransformPoint(Rect.NormalizedToPoint(rect.rect, mano)) +
            VfxKit.Cas * (motor.canalizador.Soporte ? Vector3.up : Vector3.right * VfxKit.Frente(actor)) * .085f;
    }

    internal static Vector3 Salida(Unidad actor)
    {
        var sello = actor.GetComponent<SelloCanalizador>();
        return sello ? sello.Palma() : VfxKit.PuntoSalida(actor);
    }

    void LateUpdate()
    {
        if (carga && actor) carga.transform.position = Palma();
    }

    public void Liberar()
    {
        if (carga) carga.Soltar(Palma());
        carga = null;
    }

    public void CancelarCarga() => Destroy(this);

    void OnDestroy()
    {
        if (carga) Destroy(carga.gameObject);
    }
}
