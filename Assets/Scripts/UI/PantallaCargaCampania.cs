using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Transición del menú principal a la campaña, incluida la carga de un guardado.</summary>
public sealed class PantallaCargaCampania : MonoBehaviour
{
    private const string Recursos = "CargaCampania/";
    private const float Entrada = 0.30f;
    private const float LecturaMinima = 2.15f;
    private const float IntervaloConsejos = 6.2f;
    private const float AnchoRelleno = 376f;
    private const float BarraX = -AnchoRelleno / 2f;

    private static readonly int TiempoBruma = Shader.PropertyToID("_Tiempo");
    private static readonly Mazo MazoConsejos = new Mazo();
    private static PantallaCargaCampania instancia;

    public static bool EnCurso => instancia != null;

    private CanvasGroup grupo;
    private CanvasGroup grupoConsejo;
    private Material materialBruma;
    private Text consejo;
    private RawImage relleno;
    private RectTransform brasa;
    private string[] consejos;
    private float progresoVisible;
    private float siguienteConsejo = IntervaloConsejos;

    public static void Cargar(string escena)
    {
        if (EnCurso) return;

        if (!Application.CanStreamedLevelBeLoaded(escena))
        {
            Debug.LogError($"[Carga de campaña] La escena '{escena}' no está disponible.");
            return;
        }

        var raiz = new GameObject("Pantalla de carga de campaña",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(CanvasGroup), typeof(GraphicRaycaster));
        DontDestroyOnLoad(raiz);
        instancia = raiz.AddComponent<PantallaCargaCampania>();
        instancia.Construir();
        instancia.StartCoroutine(instancia.CargarEscena(escena));
    }

    private IEnumerator CargarEscena(string escena)
    {
        EventSystem eventos = EventSystem.current;
        GameObject seleccion = eventos != null ? eventos.currentSelectedGameObject : null;
        if (eventos != null) eventos.SetSelectedGameObject(null);

        // Presentar el lienzo antes de que Unity empiece a integrar los assets de la escena.
        grupo.alpha = 0.2f;
        yield return null;

        AsyncOperation operacion = null;
        try
        {
            operacion = SceneManager.LoadSceneAsync(escena, LoadSceneMode.Single);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        if (operacion == null)
        {
            if (eventos != null && seleccion != null) eventos.SetSelectedGameObject(seleccion);
            Destroy(gameObject);
            yield break;
        }

        operacion.allowSceneActivation = false;
        float inicio = Time.realtimeSinceStartup;
        float tiempo;
        do
        {
            tiempo = Time.realtimeSinceStartup - inicio;
            grupo.alpha = Mathf.SmoothStep(0.2f, 1f, Mathf.Clamp01(tiempo / Entrada));
            AnimarContenido(tiempo);
            ActualizarBarra(Mathf.Min(operacion.progress, 0.9f));
            yield return null;
        }
        while (operacion.progress < 0.9f || progresoVisible < 0.89f || tiempo < LecturaMinima);

        AdministradorEscenas.SolicitarFaderNegroEnProximaCargaCampania();
        operacion.allowSceneActivation = true;
        while (!operacion.isDone)
        {
            AnimarContenido(Time.realtimeSinceStartup - inicio);
            yield return null;
        }

        // La campaña genera los nodos tras el primer Start de la escena.
        yield return null;
        yield return null;
        do
        {
            AnimarContenido(Time.realtimeSinceStartup - inicio);
            ActualizarBarra(1f);
            yield return null;
        }
        while (progresoVisible < 1f);

        const float salida = 0.28f;
        float comienzoSalida = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - comienzoSalida < salida)
        {
            float ahora = Time.realtimeSinceStartup;
            float t = (ahora - comienzoSalida) / salida;
            AnimarContenido(ahora - inicio);
            grupo.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (materialBruma != null) Destroy(materialBruma);
    }

    private void Construir()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler escala = GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1440, 900);
        escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        grupo = GetComponent<CanvasGroup>();
        grupo.interactable = false;
        grupo.blocksRaycasts = true;

        RawImage fondo = Imagen("Fondo de carga", transform, Vector2.zero, Vector2.zero);
        fondo.rectTransform.anchorMin = Vector2.zero;
        fondo.rectTransform.anchorMax = Vector2.one;
        fondo.rectTransform.offsetMin = Vector2.zero;
        fondo.rectTransform.offsetMax = Vector2.zero;
        fondo.raycastTarget = true;

        Shader shaderBruma = Resources.Load<Shader>(Recursos + "BrumaCarga");
        if (shaderBruma != null && shaderBruma.isSupported)
        {
            materialBruma = new Material(shaderBruma);
            fondo.material = materialBruma;
        }
        else
        {
            fondo.color = new Color32(5, 10, 8, 255);
        }

        int idioma = TRADU.NormalizarIdioma(TRADU.i != null ? TRADU.i.nIdioma
            : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaIngles));
        bool chino = idioma == TRADU.IdiomaChinoSimplificado;
        Font cuerpo = Resources.Load<Font>(chino ? ChineseFontFallback.FontResourcePath : TipografiaInterfaz.RutaRelato);
        Font rotulos = chino ? cuerpo : Resources.Load<Font>("Fuentes/SpectralSC/SpectralSC-Regular");
        Font respaldo = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (cuerpo == null) cuerpo = respaldo;
        if (rotulos == null) rotulos = cuerpo;

        string[] rotuloConsejo = { "Consejo", "Tip", "Dica", "提示" };
        int columna = idioma - TRADU.IdiomaEspanol;
        consejos = LeerConsejos(columna);
        var bloque = (RectTransform)new GameObject("Consejo", typeof(RectTransform), typeof(CanvasGroup)).transform;
        bloque.SetParent(transform, false);
        bloque.anchorMin = bloque.anchorMax = new Vector2(0.5f, 0f);
        bloque.anchoredPosition = new Vector2(0f, 142f);
        bloque.sizeDelta = Vector2.zero;
        grupoConsejo = bloque.GetComponent<CanvasGroup>();
        if (consejos.Length > 0)
        {
            Color verdeApagado = new Color32(119, 153, 136, 255);
            Imagen("Línea izquierda", bloque, new Vector2(-68, 39), new Vector2(25, 1)).color = verdeApagado;
            Imagen("Línea derecha", bloque, new Vector2(68, 39), new Vector2(25, 1)).color = verdeApagado;
            Texto("Rótulo", bloque, new Vector2(0, 39), new Vector2(100, 20), rotulos, 13, verdeApagado)
                .text = rotuloConsejo[columna];
            consejo = Texto("Texto", bloque, Vector2.zero, new Vector2(800, 60), cuerpo, 20,
                new Color32(198, 211, 201, 255));
            consejo.resizeTextForBestFit = true;
            consejo.resizeTextMinSize = 14;
            consejo.resizeTextMaxSize = 20;
            consejo.verticalOverflow = VerticalWrapMode.Truncate;
            consejo.text = consejos[MazoConsejos.Sacar(consejos.Length)];
        }

        var barra = (RectTransform)new GameObject("Barra de carga", typeof(RectTransform)).transform;
        barra.SetParent(transform, false);
        barra.anchorMin = barra.anchorMax = new Vector2(0.5f, 0f);
        barra.anchoredPosition = new Vector2(0f, 64f);
        barra.sizeDelta = Vector2.zero;

        Imagen("Marco de hierro", barra, Vector2.zero, new Vector2(414, 22), Textura("Marco")).color = new Color32(116, 181, 176, 255);
        relleno = Imagen("Latón", barra, new Vector2(BarraX, 0), new Vector2(0, 5), Textura("Laton"));
        relleno.color = new Color32(70, 230, 255, 255);
        relleno.rectTransform.pivot = new Vector2(0f, 0.5f);
        RawImage destello = Imagen("Brasa", barra, new Vector2(BarraX, 0), new Vector2(22, 21), Textura("Brasa"));
        destello.color = new Color32(117, 250, 255, 255);
        brasa = destello.rectTransform;
        brasa.gameObject.SetActive(false);

        AnimarContenido(0f);
    }

    private void ActualizarBarra(float objetivo)
    {
        progresoVisible = Mathf.MoveTowards(progresoVisible, objetivo, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 1.42f);
        float ancho = progresoVisible * AnchoRelleno;
        relleno.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);
        relleno.uvRect = new Rect(0f, 0f, progresoVisible, 1f);
        brasa.anchoredPosition = new Vector2(BarraX + ancho, 0f);
        if (ancho > 0f && !brasa.gameObject.activeSelf) brasa.gameObject.SetActive(true);
    }

    private void AnimarContenido(float tiempo)
    {
        if (materialBruma != null) materialBruma.SetFloat(TiempoBruma, tiempo);

        if (consejo == null || consejos.Length < 2) return;

        if (tiempo >= siguienteConsejo)
        {
            consejo.text = consejos[MazoConsejos.Sacar(consejos.Length)];
            siguienteConsejo = tiempo + IntervaloConsejos;
        }
        float desdeCambio = tiempo - (siguienteConsejo - IntervaloConsejos);
        float hastaCambio = siguienteConsejo - tiempo;
        float entrada = siguienteConsejo <= IntervaloConsejos ? 1f : Mathf.Clamp01(desdeCambio / 0.34f);
        grupoConsejo.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(entrada, Mathf.Clamp01(hastaCambio / 0.34f)));
    }

    private static string[] LeerConsejos(int columna)
    {
        TextAsset archivo = Resources.Load<TextAsset>(Recursos + "Consejos");
        if (archivo == null) return Array.Empty<string>();

        var resultado = new List<string>();
        foreach (string fila in archivo.text.Split('\n'))
        {
            string[] celdas = fila.Trim().Split('|');
            if (celdas.Length == 4 && !string.IsNullOrWhiteSpace(celdas[columna])) resultado.Add(celdas[columna]);
        }
        return resultado.ToArray();
    }

    private static Texture2D Textura(string nombre) => Resources.Load<Texture2D>(Recursos + nombre);

    private static RawImage Imagen(string nombre, Transform padre, Vector2 centro, Vector2 tamaño, Texture textura = null)
    {
        RawImage imagen = Crear<RawImage>(nombre, padre, centro, tamaño);
        imagen.texture = textura;
        return imagen;
    }

    private static Text Texto(string nombre, Transform padre, Vector2 centro, Vector2 tamaño, Font fuente, int puntos, Color color)
    {
        Text texto = Crear<Text>(nombre, padre, centro, tamaño);
        texto.font = fuente;
        texto.fontSize = puntos;
        texto.color = color;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.supportRichText = false;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.lineSpacing = 1.10f;
        return texto;
    }

    private static T Crear<T>(string nombre, Transform padre, Vector2 centro, Vector2 tamaño) where T : Graphic
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(T));
        RectTransform rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = centro;
        rect.sizeDelta = tamaño;
        T grafico = objeto.GetComponent<T>();
        grafico.raycastTarget = false;
        return grafico;
    }

    private sealed class Mazo
    {
        private readonly System.Random azar = new System.Random();
        private int[] orden = Array.Empty<int>();
        private int cursor;
        private int ultimo = -1;

        public int Sacar(int cantidad)
        {
            if (cursor == orden.Length || orden.Length != cantidad)
            {
                orden = new int[cantidad];
                for (int i = 0; i < cantidad; i++) orden[i] = i;
                for (int i = cantidad - 1; i > 0; i--)
                {
                    int j = azar.Next(i + 1);
                    (orden[i], orden[j]) = (orden[j], orden[i]);
                }
                if (cantidad > 1 && orden[0] == ultimo) (orden[0], orden[1]) = (orden[1], orden[0]);
                cursor = 0;
            }
            return ultimo = orden[cursor++];
        }
    }
}
