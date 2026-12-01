using UnityEngine;

// Latido suave de una marca de aviso en la UI (escala). Lo usa IndicadorCuranderosUI.
public class PulsoMarcaUI : MonoBehaviour
{
    public float amplitud = 0.12f;
    public float velocidad = 3.2f;
    private Vector3 escalaBase = Vector3.one;

    private void OnEnable()
    {
        escalaBase = transform.localScale;
    }

    private void Update()
    {
        float latido = 1f + amplitud * Mathf.Sin(Time.unscaledTime * velocidad);
        transform.localScale = escalaBase * latido;
    }

    private void OnDisable()
    {
        transform.localScale = escalaBase;
    }
}
