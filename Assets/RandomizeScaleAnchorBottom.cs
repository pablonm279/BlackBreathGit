using UnityEngine;

[DisallowMultipleComponent]
public class RandomizeScaleAnchorBottom : MonoBehaviour
{
    [Header("Rango de escala aleatoria (uniforme)")]
    [SerializeField, Range(0.5f, 2f)] float minFactor = 0.85f;
    [SerializeField, Range(0.5f, 2f)] float maxFactor = 1.15f;

    [Header("Anclaje")]
    [Tooltip("Anclar al eje Y del mundo. (Si prefieres al 'up' local, desactívalo)")]
    [SerializeField] bool anchorWorldUp = true;

    Renderer[] rends;
    Vector3 initialScale;
    float initialBottomY;
    bool done;
    MeshRenderer siluetaAjustada;
    MapDecorator sueloSilueta;

    void Awake()
    {
        rends = GetComponentsInChildren<Renderer>();
        initialScale = transform.localScale;
        initialBottomY = GetBottomY();
    }

    void Start()
    {
        Apply();
        if (siluetaAjustada != null)
            AdornosBosqueArdiente.AjustarApoyoFinal(siluetaAjustada, sueloSilueta);
    }

    internal void AjustarSiluetaBosqueAlIniciar(MeshRenderer silueta, MapDecorator suelo)
    {
        siluetaAjustada = silueta;
        sueloSilueta = suelo;
    }

#if UNITY_EDITOR
    // útil si duplicas en editor
    [ContextMenu("Reaplicar")]
    void EditorReapply() { done = false; enabled = true; Apply(); }
#endif

    void Apply()
    {
        if (done) return;
        done = true;

        if (rends == null || rends.Length == 0)
        {
            Debug.LogWarning($"[{name}] No hay Renderer para calcular el pie.");
            return;
        }

        // Escala aleatoria
        float factor = UnityEngine.Random.Range(minFactor, maxFactor);
        transform.localScale = initialScale * factor;

        // Recalcular fondo (pie) y ajustar posición para mantenerlo fijo
        float newBottomY = GetBottomY();
        float deltaY = initialBottomY - newBottomY;

        if (Mathf.Abs(deltaY) > 0.0001f)
        {
            Vector3 dir = anchorWorldUp ? Vector3.up : transform.up;
            transform.position += dir * deltaY;
        }
    }

    float GetBottomY()
    {
        Bounds b = default;
        bool has = false;
        foreach (var r in rends)
        {
            if (r == null) continue;
            // En Awake los emisores sin partículas aún no tienen límites mundiales válidos.
            // Comprobar antes de consultar bounds: el error se produce dentro del getter.
            if (r is ParticleSystemRenderer &&
                (!r.TryGetComponent<ParticleSystem>(out var sistema) || sistema.particleCount == 0))
                continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return has ? b.min.y : transform.position.y;
    }
    


    [Header("Rotación aleatoria")]
    [Tooltip("Si está activo, rota aleatoriamente alrededor del eje Y (grados). Default: false.")]
    [SerializeField] bool randomizeY = false;

    bool rotationApplied = false;

    void LateUpdate()
    {
        // Si aún no se aplicó la operación principal, resetea el flag para poder reaplicar
        if (!done)
        {
            rotationApplied = false;
            return;
        }

        if (rotationApplied) return;
        rotationApplied = true;
        // Escala y giro ya quedaron aplicados: hay miles de adornos y no hace falta seguir llamando LateUpdate.
        enabled = false;

        if (!randomizeY) return;

        float angleY = UnityEngine.Random.Range(0f, 360f);
        Vector3 e = transform.eulerAngles;
        transform.eulerAngles = new Vector3(e.x, angleY, e.z);
    }
}



