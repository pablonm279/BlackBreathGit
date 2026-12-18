using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class EscalaInterfazCanvas
{
    // Conservar la referencia de diseño evita acumular factores al reabrir opciones.
    private static readonly Dictionary<CanvasScaler, Vector2> bases = new();
    private static readonly List<CanvasScaler> eliminados = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        bases.Clear();
        eliminados.Clear();
    }

    public static void Registrar(CanvasScaler scaler, Vector2 referencia)
    {
        if (bases.Count >= 16) { Limpiar(); }
        bases[scaler] = referencia;
        scaler.referenceResolution = referencia / AccessibilitySettings.FactorInterfaz(AccessibilitySettings.EscalaInterfaz);
    }

    private static void Limpiar()
    {
        foreach (var par in bases)
            if (par.Key == null) { eliminados.Add(par.Key); }
        foreach (var clave in eliminados) { bases.Remove(clave); }
        eliminados.Clear();
    }

    public static void Actualizar(int? prueba = null)
    {
        Limpiar();
        float factor = 1f / AccessibilitySettings.FactorInterfaz(prueba ?? AccessibilitySettings.EscalaInterfaz);
        foreach (var par in bases) { par.Key.referenceResolution = par.Value * factor; }
    }

    // El Canvas ya aplica la preferencia. Sólo reducir si falta sitio para el marco y el HUD.
    public static float AjustarPanel(Rect area, float ancho, float alto)
    {
        return Mathf.Clamp(Mathf.Min((area.width - 64f) / ancho, (area.height - 180f) / alto), .01f, 1f);
    }

    public static float Entrada(float inicio)
    {
        if (AccessibilitySettings.ReduceFlashes || AccessibilitySettings.ReduceCameraSway) { return 1f; }
        float restante = 1f - Mathf.Clamp01((Time.unscaledTime - inicio) / .24f);
        return 1f - restante * restante * restante;
    }
}
