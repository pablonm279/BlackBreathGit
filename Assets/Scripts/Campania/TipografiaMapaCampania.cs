using TMPro;
using UnityEngine;

public static class TipografiaMapaCampania
{
    private static readonly Color Marfil = new Color32(236, 222, 195, 255);

    public static void Aplicar(TextMeshProUGUI distancia)
    {
        if (distancia == null) return;
        var widget = distancia.transform.parent;
        var canvas = widget != null ? widget.parent : null;
        if (canvas == null) return;

        AplicarFuente(distancia);
        HudAscuaCampania.Instalar(distancia);
        Rotulo(canvas, "V2-BarraSuperior/UIDescripcionZona/NombreZonatxt", true);
        Rotulo(canvas, "V2-BarraPersonajes/CantidadPersonajesTXT");
        Rotulo(canvas, "V2-PanelViaje/RelojRota/dia");
        foreach (var ruta in new[] { "V2-BarraSubmenus/txtSequitos", "V2-BarraSubmenus/txtCaravana", "V2-BarraSubmenus/txtBitacora" })
            Rotulo(canvas, ruta, true);
        foreach (var ruta in new[] { "RellenoCirculoFondoDescanso/txt", "RellenoCirculoFondoBatalla/txt", "RellenoCirculoFondoRELOJ/txt" })
            Rotulo(canvas, "V2-PanelViaje/" + ruta, true);
        ViajeAscuaCampania.Instalar(canvas);

        foreach (var ruta in new[] { "V2-BarraSuperior/CEsperanza", "V2-BarraSuperior/CCiviles",
                   "V2-BarraSuperior/CSuministros", "V2-BarraSuperior/CMateriales", "V2-BarraSuperior/COro",
                   "V2-PanelViaje/CCarga", "V2-PanelViaje/CFatiga" })
        {
            var grupo = canvas.Find(ruta);
            if (grupo == null) continue;
            foreach (Transform hijo in grupo)
                if (hijo.TryGetComponent(out TextMeshProUGUI valor)) AplicarFuente(valor);
        }
    }

    internal static void AplicarNombre(TextMeshProUGUI nombre) => AplicarFuente(nombre, marfil: true, esNombre: true);

    private static void Rotulo(Transform canvas, string ruta, bool encabezado = false)
    {
        var destino = canvas.Find(ruta);
        if (destino != null && destino.TryGetComponent(out TextMeshProUGUI texto))
            AplicarFuente(texto, encabezado, true);
    }

    private static void AplicarFuente(TextMeshProUGUI texto, bool encabezado = false, bool marfil = false, bool esNombre = false)
    {
        var fuente = esNombre || texto.name == "NombreZonatxt" ? TipografiaInterfaz.Nombre :
            encabezado ? TipografiaInterfaz.Rotulo : TipografiaInterfaz.Datos;
        TipografiaInterfaz.Asignar(texto, fuente);
        if (marfil && texto.color != Marfil) texto.color = Marfil;
    }
}
