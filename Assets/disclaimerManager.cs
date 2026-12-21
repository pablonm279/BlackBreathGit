using UnityEngine;

public class disclaimerManager : MonoBehaviour
{
    public static bool DisclaimerCerradoEstaSesion { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEstadoSesion()
    {
        DisclaimerCerradoEstaSesion = false;
    }

    public void Continuar()
    {
        RuntimeAnalytics.SetTelemetryEnabled(true);
        CerrarDisclaimer();
    }

    public void ContinuarSinTelemetria()
    {
        RuntimeAnalytics.SetTelemetryEnabled(false);
        CerrarDisclaimer();
    }

    private void CerrarDisclaimer()
    {
        DisclaimerCerradoEstaSesion = true;
        gameObject.SetActive(false);
    }

}
