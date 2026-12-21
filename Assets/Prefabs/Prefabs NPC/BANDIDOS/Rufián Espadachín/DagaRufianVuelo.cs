using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class DagaRufianVuelo : MonoBehaviour
{
    private const float DuracionVuelo = 0.5323f;
    private const float LargoVisual = 0.26f;

    private Vector3 inicio;
    private Vector3 destino;
    private Transform visual;
    private SecuenciaNPC secuencia;
    private TaskCompletionSource<bool> completado;

    internal void Configurar(Vector3 posicionInicio, Vector3 posicionDestino, SecuenciaNPC secuenciaAtaque)
    {
        secuencia = secuenciaAtaque;
        inicio = posicionInicio;
        destino = posicionDestino;
        transform.position = inicio;
        completado = new TaskCompletionSource<bool>();
        CrearVisual();
        if (secuencia != null && visual != null) visual.gameObject.SetActive(false);
        StartCoroutine(Volar());
    }

    public Task EsperarFinalAsync()
    {
        return completado != null ? completado.Task : Task.CompletedTask;
    }

    private void CrearVisual()
    {
        Sprite sprite = Resources.Load<Sprite>("VFX/daga_rufian");
        if (sprite == null)
        {
            Debug.LogWarning("No se encontró Resources/VFX/daga_rufian como Sprite.");
            return;
        }

        GameObject canvasObjeto = new GameObject("Visual Daga", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObjeto.transform.SetParent(transform, false);
        Canvas canvas = canvasObjeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 80;

        GameObject imagenObjeto = new GameObject("Daga", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imagenObjeto.transform.SetParent(canvasObjeto.transform, false);
        Image imagen = imagenObjeto.GetComponent<Image>();
        imagen.sprite = sprite;
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;

        RectTransform rect = imagenObjeto.GetComponent<RectTransform>();
        float aspecto = sprite.rect.height > 0f ? sprite.rect.width / sprite.rect.height : 2f;
        rect.sizeDelta = new Vector2(LargoVisual, LargoVisual / Mathf.Max(0.1f, aspecto));
        // La empuñadura (no el centro del recorte) sale de la mano.
        if (secuencia != null)
            rect.anchoredPosition = new Vector2(-LargoVisual * .29f, rect.sizeDelta.y * .19f);
        visual = canvasObjeto.transform;
        OrientarVisual();
        RenderOrderHelper.ForzarProyectilAlFrente(gameObject);
    }

    private IEnumerator Volar()
    {
        float tiempo = 0f;
        float salida = 0f;
        bool lanzada = secuencia == null;
        while (tiempo < DuracionVuelo)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) { yield return null; continue; }
            tiempo += Time.deltaTime;
            if (!lanzada)
            {
                if (!secuencia.DagaLiberada) { yield return null; continue; }
                lanzada = true;
                salida = tiempo;
                inicio = secuencia.PuntoSueltaDaga();
                transform.position = inicio;
                if (visual != null) visual.gameObject.SetActive(true);
            }
            float t = Mathf.Clamp01((tiempo - salida) / Mathf.Max(.001f, DuracionVuelo - salida));
            Vector3 previo = transform.position;
            transform.position = Vector3.Lerp(inicio, destino, secuencia == null ? Mathf.SmoothStep(0f, 1f, t) : t);
            if (secuencia != null && t < .97f && (previo - transform.position).sqrMagnitude > .0001f)
                VfxKit.Linea(previo, transform.position, new Color(.83f,.76f,.66f),.006f,.048f,.32f,.008f);
            OrientarVisual();
            yield return null;
        }

        completado?.TrySetResult(true);
        Destroy(gameObject);
    }

    private void OrientarVisual()
    {
        if (visual == null || Camera.main == null) return;

        visual.rotation = Camera.main.transform.rotation;
        Vector3 direccionPantalla = Camera.main.WorldToScreenPoint(destino) - Camera.main.WorldToScreenPoint(inicio);
        float angulo = Mathf.Atan2(direccionPantalla.y, direccionPantalla.x) * Mathf.Rad2Deg;
        visual.Rotate(0f, 0f, angulo + 180f, Space.Self);
    }

    private void OnDisable()
    {
        completado?.TrySetResult(true);
    }
}
