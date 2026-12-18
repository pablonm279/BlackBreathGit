using UnityEngine;

public class TooltipTrampa : MonoBehaviour
{
    private Casilla origen;
    private bool sobreIcono;

    internal void Vincular(Casilla casilla) => origen = casilla;

    public void MostrarTooltip(int n)
    {
        sobreIcono = true;
        if (origen != null) origen.MostrarTooltipTerreno();
        else TooltipBatalla.Instance?.MostrarDescripcion(n, this);
    }

    private void Update()
    {
        if (sobreIcono && origen != null) origen.MostrarTooltipTerreno();
    }

    public void EliminarTooltip()
    {
        if (!sobreIcono) return;
        sobreIcono = false;
        if (origen != null) origen.OcultarTooltipTerreno();
        else TooltipBatalla.Instance?.OcultarDe(this);
    }

    private void OnDisable() => EliminarTooltip();
}
