using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ObituarioVisualDescanso : MonoBehaviour
{
    private readonly List<Material> retratos = new List<Material>();
    private readonly List<RectTransform> imagenes = new List<RectTransform>();
    private readonly List<Image> llamas = new List<Image>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Suscribir()
    {
        ObituarioHomenajes.AlRealizarHomenajes -= Mostrar;
        ObituarioHomenajes.AlRealizarHomenajes += Mostrar;
    }

    private static void Mostrar(IReadOnlyList<ObituarioRegistroSaveData> registros)
    {
        CampaignManager campania = CampaignManager.Instance;
        if (campania == null || campania.DebeUsarConfiguracionTutorial() || registros.Count == 0)
            return;

        var fader = campania.scAdministradorEscenas?.fader;
        if (fader == null || !(fader.transform is RectTransform superficie))
            return;

        // El fundido del descanso controla la oscuridad y su propia duración.
        RectTransform raiz = Rect("Homenajes del descanso", superficie, Vector2.zero, superficie.rect.size);
        raiz.gameObject.layer = fader.gameObject.layer;
        var grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
        var vista = raiz.gameObject.AddComponent<ObituarioVisualDescanso>();
        vista.Construir(raiz, campania, registros);
        vista.StartCoroutine(vista.Animar(grupo));
    }

    private void Construir(RectTransform raiz, CampaignManager campania, IReadOnlyList<ObituarioRegistroSaveData> registros)
    {
        Sprite vela = Resources.Load<Sprite>("Bitacora/VelaFuneraria");
        Sprite llama = Resources.Load<Sprite>("Bitacora/LlamaFuneraria");
        Shader shader = Resources.Load<Shader>("Bitacora/RetratoHomenaje");
        TMP_FontAsset fuente = campania.logDeCampania?.PlantillaTexto?.font ?? TMP_Settings.defaultFontAsset;

        Vector2 paso = new Vector2(210, 232);
        int columnas = Mathf.CeilToInt(Mathf.Sqrt(registros.Count));
        int filas = Mathf.CeilToInt((float)registros.Count / columnas);
        float escala = Mathf.Min(1.24f, raiz.rect.width * 0.88f / (columnas * paso.x),
            raiz.rect.height * 0.82f / (filas * paso.y));

        for (int i = 0; i < registros.Count; i++)
        {
            var registro = registros[i];
            int fila = i / columnas;
            int cantidadFila = Mathf.Min(columnas, registros.Count - fila * columnas);
            Vector2 centro = new Vector2((i % columnas - (cantidadFila - 1) * 0.5f) * paso.x,
                ((filas - 1) * 0.5f - fila) * paso.y);
            RectTransform homenaje = Rect("Homenaje", raiz, centro * escala, paso);
            homenaje.localScale = Vector3.one * escala;

            Sprite retrato = campania.ObtenerRetratoObituario(registro);
            if (retrato != null)
            {
                Image imagen = Imagen("Retrato", homenaje, retrato, new Vector2(0, 18), new Vector2(152, 172));
                imagen.color = new Color32(232, 221, 205, 245);
                imagenes.Add(imagen.rectTransform);
                if (shader != null && shader.isSupported)
                {
                    var material = new Material(shader);
                    material.SetVector("_LimitesSprite", DataUtility.GetOuterUV(retrato));
                    imagen.material = material;
                    retratos.Add(material);
                }
            }

            PonerVela(homenaje, vela, llama, new Vector2(-78, -48), 0.95f);
            PonerVela(homenaje, vela, llama, new Vector2(77, -47), 0.82f);
            PonerVela(homenaje, vela, llama, new Vector2(-52, -65), 0.66f);
            PonerVela(homenaje, vela, llama, new Vector2(54, -66), 0.9f);
            PonerVela(homenaje, vela, llama, new Vector2(-9, -72), 0.56f);

            var nombre = Rect("Nombre", homenaje, new Vector2(0, -103), new Vector2(198, 42))
                .gameObject.AddComponent<TextMeshProUGUI>();
            nombre.font = fuente;
            nombre.text = registro.nombre;
            nombre.richText = false;
            nombre.alignment = TextAlignmentOptions.Center;
            nombre.color = new Color32(229, 206, 172, 255);
            nombre.enableAutoSizing = true;
            nombre.fontSizeMin = 12;
            nombre.fontSizeMax = 22;
            nombre.overflowMode = TextOverflowModes.Ellipsis;
            nombre.raycastTarget = false;
        }
    }

    private void PonerVela(RectTransform homenaje, Sprite vela, Sprite llama, Vector2 centro, float escala)
    {
        llamas.Add(CrearVela(homenaje, vela, llama, centro, 39f * escala));
    }

    internal static Image CrearVela(Transform padre, Sprite vela, Sprite llama, Vector2 centro, float alto)
    {
        float anchoVela = vela != null ? alto * vela.rect.width / vela.rect.height : alto;
        Imagen("Vela", padre, vela, centro, new Vector2(anchoVela, alto));

        float altoLlama = alto * 0.88f;
        float anchoLlama = llama != null ? altoLlama * llama.rect.width / llama.rect.height : altoLlama;
        Image fuego = Imagen("Llama", padre, llama, centro, new Vector2(anchoLlama, altoLlama));
        fuego.rectTransform.pivot = new Vector2(0.5f, 0.18f);
        fuego.rectTransform.anchoredPosition = centro + Vector2.up * (alto * 0.4f);
        return fuego;
    }

    private IEnumerator Animar(CanvasGroup grupo)
    {
        const float duracion = 4.55f;
        float inicio = Time.unscaledTime;
        for (float t = 0; t < duracion; t = Time.unscaledTime - inicio)
        {
            float entrada = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 1.45f, t));
            float salida = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(3.3f, duracion, t));
            grupo.alpha = entrada * salida;
            float zoom = Mathf.SmoothStep(0.98f, 1.075f, t / duracion);
            foreach (RectTransform imagen in imagenes)
                imagen.localScale = Vector3.one * zoom;

            for (int i = 0; i < llamas.Count; i++)
            {
                float fase = i * 2.13f;
                float titilar = Mathf.PerlinNoise(fase, t * 5f);
                float aire = Mathf.PerlinNoise(fase + 13f, t * 2f) - 0.5f;
                Image llama = llamas[i];
                llama.rectTransform.localScale = new Vector3(1.06f - 0.13f * titilar, 0.83f + 0.31f * titilar, 1f);
                llama.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f * aire);
                llama.color = new Color(1f, 0.92f + 0.08f * titilar, 0.78f + 0.22f * titilar, 0.72f + 0.28f * titilar);
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        foreach (Material material in retratos)
            Destroy(material);
    }

    private static RectTransform Rect(string nombre, Transform padre, Vector2 centro, Vector2 tamano)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = centro;
        rect.sizeDelta = tamano;
        return rect;
    }

    private static Image Imagen(string nombre, Transform padre, Sprite sprite, Vector2 centro, Vector2 tamano)
    {
        var imagen = Rect(nombre, padre, centro, tamano).gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.enabled = sprite != null;
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
        return imagen;
    }
}
