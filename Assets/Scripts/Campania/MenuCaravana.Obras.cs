using UnityEngine;

// Obras de caravana (pedido de Pablo 2026-12-15): fuera del tutorial, "Mejorar" encarga la obra.
// Se paga al encargar y sube de nivel al terminar el proximo descanso (CampaignManager.RacionesYObras).
// Los indices siguen el orden del libro de la Caravana (LibroCaravana).
public partial class MenuCaravana
{
    internal const int ObraAntorchas = 0, ObraAlforjas = 1, ObraTiendas = 2, ObraCatalejos = 3, ObraAlmacen = 4, ObraDefensas = 5;

    internal static string NombreObra(int obra) => obra switch
    {
        ObraAntorchas => BitacoraTextos.T("Antorchas", "Torches", "Tochas", "火把"),
        ObraAlforjas => BitacoraTextos.T("Alforjas", "Saddlebags", "Alforjes", "鞍袋"),
        ObraTiendas => BitacoraTextos.T("Tiendas", "Tents", "Tendas", "帐篷"),
        ObraCatalejos => BitacoraTextos.T("Catalejos", "Spyglasses", "Lunetas", "望远镜"),
        ObraAlmacen => BitacoraTextos.T("Despensa", "Pantry", "Despensa", "储粮室"),
        _ => BitacoraTextos.T("Defensas", "Defenses", "Defesas", "防御")
    };

    internal static int NivelObra(CampaignManager cm, int obra)
    {
        if (cm == null) return 1;
        return obra switch
        {
            ObraAntorchas => cm.mejoraCaravanaAntorchas,
            ObraAlforjas => cm.mejoraCaravanaAlforjas,
            ObraTiendas => cm.mejoraCaravanaTiendas,
            ObraCatalejos => cm.mejoraCaravanaCatalejos,
            ObraAlmacen => cm.mejoraCaravanaAlmacen,
            _ => cm.mejoraCaravanaDefensas
        };
    }

    internal int CostoObra(int obra)
    {
        ActualizarMejoras();
        int[] costes = Costes;
        return obra >= 0 && obra < costes.Length ? costes[obra] : 0;
    }

    // True si la mejora se encargo (o se cancelo el encargo) en lugar de aplicarse ya. En el tutorial se aplica al instante.
    bool EncargarEnLugarDeMejorar(int obra)
    {
        CampaignManager cm = CampaignManager.Instance;
        if (cm == null || LibroUI.TutorialClasico) return false;
        if (cm.ObraEncargada(obra) || NivelObra(cm, obra) < MaxTierMejoraCaravana) cm.AlternarObraEncargada(obra);
        ActualizarMejoras();
        return true;
    }

    // Al terminar el descanso: sube el nivel ya pagado y aplica los refrescos que hacia cada Mejorar*.
    internal bool CompletarObra(int obra, int costoPagado)
    {
        CampaignManager cm = CampaignManager.Instance;
        if (cm == null || NivelObra(cm, obra) >= MaxTierMejoraCaravana) return false;

        string clave;
        switch (obra)
        {
            case ObraAntorchas: cm.mejoraCaravanaAntorchas++; clave = "antorchas"; break;
            case ObraAlforjas: cm.mejoraCaravanaAlforjas++; clave = "alforjas"; break;
            case ObraTiendas: cm.mejoraCaravanaTiendas++; clave = "tiendas"; break;
            case ObraCatalejos: cm.mejoraCaravanaCatalejos++; clave = "catalejos"; break;
            case ObraAlmacen: cm.mejoraCaravanaAlmacen++; clave = "almacen"; break;
            case ObraDefensas: cm.mejoraCaravanaDefensas++; clave = "defensas"; break;
            default: return false;
        }

        RuntimeAnalytics.TrackResourceSink("materials", costoPagado, "caravan_upgrade", clave);
        RuntimeAnalytics.TrackDesign("campaign", "caravan_upgrade", clave);
        if (obra == ObraAntorchas && cm.scAtributosZona != null) cm.scAtributosZona.ActualizarLuzNedukazal();
        if (obra == ObraCatalejos && cm.scMapaManager != null) cm.scMapaManager.RefrescarVisibilidadExploracion();
        if (obra == ObraAlforjas || obra == ObraAlmacen) cm.CambiarBueyesActuales(0); // refresca carga y textos
        ActualizarMejoras();
        return true;
    }
}
