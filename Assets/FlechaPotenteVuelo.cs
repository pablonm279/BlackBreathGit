using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class FlechaPotenteVuelo : MonoBehaviour
{
    [Header("Parámetros de vuelo")]
    public float velocidad = 5f;     // unidades por segundo
    public float duracion = 2f;      // tiempo antes de destruirse

    Vector3 direccionMovimiento = Vector3.right;
    TaskCompletionSource<bool> completadoTcs;
    TaskCompletionSource<bool> perforacionesTcs;
    Coroutine rutina;

    private void OnEnable()
    {
        completadoTcs = new TaskCompletionSource<bool>();
        perforacionesTcs = new TaskCompletionSource<bool>();
        RenderOrderHelper.ForzarProyectilAlFrente(gameObject);
        direccionMovimiento = transform.right;
        rutina = StartCoroutine(MoverYDestruir());
    }

    public void Configure(Vector3 direccion)
    {
        if (direccion.sqrMagnitude > 0.0001f)
        {
            direccionMovimiento = direccion.normalized;
        }
        else
        {
            direccionMovimiento = transform.right;
        }
    }

    public Task EsperarFinalAsync()
    {
        return completadoTcs != null ? completadoTcs.Task : Task.CompletedTask;
    }

    // Se completa al cruzar la ultima unidad de la fila (o al terminar el vuelo si no hay ninguna).
    public Task EsperarPerforacionesAsync()
    {
        return perforacionesTcs != null ? perforacionesTcs.Task : Task.CompletedTask;
    }

    /// <summary>
    /// Vuelo guiado: parte lenta y acelera, y avisa al cruzar cada punto de perforacion
    /// (con un breve hit-stop). Termina al recorrer largoTotal.
    /// </summary>
    public void ConfigurarGuiado(Vector3 direccion, float largoTotal, List<float> distanciasPerforacion, System.Action<int> alPerforar)
    {
        if (rutina != null)
        {
            StopCoroutine(rutina);
        }

        Configure(direccion);
        rutina = StartCoroutine(VueloGuiado(largoTotal, distanciasPerforacion, alPerforar));
    }

    private IEnumerator MoverYDestruir()
    {
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            transform.position += direccionMovimiento * velocidad * Time.deltaTime;
            tiempo += Time.deltaTime;
            yield return null;
        }

        completadoTcs?.TrySetResult(true);
        perforacionesTcs?.TrySetResult(true);
        Destroy(gameObject);
    }

    private IEnumerator VueloGuiado(float largoTotal, List<float> distancias, System.Action<int> alPerforar)
    {
        const float VelocidadInicial = 5f;
        const float VelocidadFinal = 20f;
        const float TiempoAceleracion = 0.28f;
        const float HitStop = 0.04f;

        Vector3 inicio = transform.position;
        float recorrido = 0f;
        float tiempo = 0f;
        float congelado = 0f;
        int siguiente = 0;

        if (distancias == null || distancias.Count == 0)
        {
            perforacionesTcs.TrySetResult(true);
        }

        while (recorrido < largoTotal)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva)
            {
                yield return null;
                continue;
            }

            float dt = Time.deltaTime;
            if (congelado > 0f)
            {
                congelado -= dt;
                yield return null;
                continue;
            }

            tiempo += dt;
            float v = Mathf.Lerp(VelocidadInicial, VelocidadFinal, Mathf.SmoothStep(0f, 1f, tiempo / TiempoAceleracion));
            recorrido += v * dt;
            transform.position = inicio + direccionMovimiento * recorrido;

            while (distancias != null && siguiente < distancias.Count && recorrido >= distancias[siguiente])
            {
                alPerforar?.Invoke(siguiente);
                congelado = HitStop;
                siguiente++;
                if (siguiente >= distancias.Count)
                {
                    perforacionesTcs.TrySetResult(true);
                }
            }

            yield return null;
        }

        perforacionesTcs.TrySetResult(true);
        completadoTcs.TrySetResult(true);

        // La flecha desaparece y la estela se apaga sola antes de destruir el objeto.
        foreach (MeshRenderer malla in GetComponentsInChildren<MeshRenderer>())
        {
            malla.enabled = false;
        }
        yield return new WaitForSeconds(0.35f);
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        completadoTcs?.TrySetResult(true);
        perforacionesTcs?.TrySetResult(true);
    }
}
