using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Sanar Tótem (Bruja Kale'Tav): cada 3 turnos, si el Tótem Ritual esta herido, lo cura 10-20.
// Se agrega en tiempo de ejecucion a las Brujas de los combates de ritual (AdministradorEscenas),
// asi que fuera del ritual no existe y no cambia el prefab de la Bruja.
public class IASanarTotemBruja : IAHabilidad
{
    public const int CuracionMin = 10;
    public const int CuracionMax = 20;

    void Awake()
    {
        Usuario = gameObject;
        scEstaUnidad = GetComponent<Unidad>();
        nombre = KaleTavTotemRitual.T("Sanar Tótem", "Mend Totem", "Curar Totem", "治愈图腾");
        hAncho = 5;
        hAlcance = 10;
        esMelee = false;
        hCooldownMax = 3;
        hActualCooldown = 0;
        esHostil = false;
        ignoraProvocacion = true;
        afectaObstaculos = false;
        prioridad = 80;
        costoAP = 2;
        fuerzaPoseAtaque = true;
    }

    static TotemRitualKaleTav BuscarTotemHerido()
    {
        BattleManager bm = BattleManager.Instance;
        if (bm == null || bm.ladoA == null)
        {
            return null;
        }

        foreach (Unidad u in bm.ladoA.unidadesLado)
        {
            if (u is TotemRitualKaleTav totem && totem.HP_actual > 0f && totem.HP_actual < totem.mod_maxHP)
            {
                return totem;
            }
        }

        return null;
    }

    public override List<object> ListaHayObjetivosAlAlcance()
    {
        objPosibles.Clear();
        TotemRitualKaleTav totem = BuscarTotemHerido();
        if (totem != null)
        {
            objPosibles.Add(totem);
        }

        return objPosibles;
    }

    public override object EstablecerObjetivoPrioritario()
    {
        return BuscarTotemHerido();
    }

    object objetivo;

    public override async Task ActivarHabilidad()
    {
        scEstaUnidad.CambiarAPActual(-costoAP);
        hActualCooldown = hCooldownMax;

        objetivo = EstablecerObjetivoPrioritario();
        PrepararInicioAnimacion(null, objetivo);
        float factor = DracoHieloVfx.FactorTiempo();
        var secuencia = SecuenciaNPC.De(scEstaUnidad);
        int marca = secuencia?.PrepararContacto("Sanar", .9f * factor) ?? 0;
        await BattleManager.DelayCombateAsync(Mathf.RoundToInt(900 * factor));
        secuencia?.ResolverContacto(marca, objetivo != null && PuedeResolverAccionIA());

        if (objetivo != null && PuedeResolverAccionIA())
        {
            AplicarEfectosHabilidad(objetivo);
        }
    }

    public override void EjecutarEfectosHabilidad(object obj)
    {
        if (!(obj is TotemRitualKaleTav totem) || totem.HP_actual <= 0f)
        {
            return;
        }

        TotemRitualVfx.SanacionBruja(scEstaUnidad, totem);
        totem.RecibirCuracion(Random.Range(CuracionMin, CuracionMax + 1), true);
    }
}
