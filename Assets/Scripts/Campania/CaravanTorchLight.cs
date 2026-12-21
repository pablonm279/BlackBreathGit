using UnityEngine;

[DisallowMultipleComponent]
public class CaravanTorchLight : MonoBehaviour
{
    [Header("Aspecto")]
    [SerializeField] private Color colorAntorcha = new Color(1f, 0.48f, 0.18f, 1f);
    [SerializeField, Min(0f)] private float intensidadBase = 1.8f;
    [SerializeField, Range(0f, 0.35f)] private float variacionTitileo = 0.12f;
    [SerializeField, Min(0.1f)] private float velocidadTitileo = 2.6f;
    [HideInInspector, SerializeField] private float alturaSobreCaravana = 1.15f;
    [SerializeField, Range(0.5f, 1.5f)] private float multiplicadorRango = 1f;
    [SerializeField, Min(0.05f)] private float suavizado = 24f;

    private Light luz;
    private float anguloSpotBase;
    private float factorVisual;
    private bool configuracionCapturada;
    private bool luzHabilitadaOriginal;
    private bool estadoSecuenciadoInicializado;
    private bool encendidaPorSecuencia;
    private bool cambioEstadoProgramado;
    private bool estadoProgramado;
    private float momentoCambioEstado;

    public void ProgramarEstado(bool encendida, float retardo)
    {
        if (!estadoSecuenciadoInicializado)
        {
            encendidaPorSecuencia = !encendida;
            estadoSecuenciadoInicializado = true;
        }

        estadoProgramado = encendida;
        momentoCambioEstado = Time.unscaledTime + Mathf.Max(0f, retardo);
        cambioEstadoProgramado = retardo > 0f;
        if (!cambioEstadoProgramado)
        {
            encendidaPorSecuencia = estadoProgramado;
        }
    }

    public void ActualizarEstado(CampaignManager campaignManager, MapaManager mapaManager)
    {
        if (campaignManager == null || mapaManager == null)
        {
            ApagarCompletamente();
            return;
        }

        CapturarConfiguracionSiHaceFalta();
        if (luz == null)
        {
            return;
        }

        if (!estadoSecuenciadoInicializado)
        {
            encendidaPorSecuencia = campaignManager.AntorchasEncendidas;
            estadoSecuenciadoInicializado = true;
        }
        if (cambioEstadoProgramado && Time.unscaledTime >= momentoCambioEstado)
        {
            encendidaPorSecuencia = estadoProgramado;
            cambioEstadoProgramado = false;
        }
        else if (!cambioEstadoProgramado && encendidaPorSecuencia != campaignManager.AntorchasEncendidas)
        {
            encendidaPorSecuencia = campaignManager.AntorchasEncendidas;
        }

        float hora = campaignManager.ObtenerHoraActual();
        // Nedukazal: siempre es de noche, las antorchas no dependen de la hora.
        bool siempreNoche = campaignManager.scAtributosZona != null && campaignManager.scAtributosZona.ID == 3;
        float factorHorario = siempreNoche || campaignManager.LuzSagrada ? 1f : ObtenerFactorHorario(hora);
        bool carroActivo = transform.parent != null && transform.parent.gameObject.activeInHierarchy;
        bool debeEncender = carroActivo
            && (encendidaPorSecuencia || campaignManager.LuzSagrada)
            && factorHorario > 0.0001f;

        if (!debeEncender)
        {
            ApagarCompletamente();
            return;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        float t = 1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime);
        factorVisual = Mathf.Lerp(factorVisual, factorHorario, t);
        float desfase = Mathf.Abs(transform.GetInstanceID() % 997) / 997f;
        float ruido = Mathf.PerlinNoise(Time.unscaledTime * velocidadTitileo, desfase) * 2f - 1f;

        bool esPasoVientoHelado = campaignManager.scAtributosZona != null
            && campaignManager.scAtributosZona.ID == 2;
        luz.color = campaignManager.LuzSagrada ? new Color(1f,.86f,.46f) : esPasoVientoHelado
            ? Color.Lerp(colorAntorcha, new Color(1f, .68f, .42f, 1f), .45f)
            : colorAntorcha;
        luz.spotAngle = Mathf.Clamp(
            anguloSpotBase * (1f + campaignManager.mejoraCaravanaAntorchas * 0.10f),
            1f,
            179f);
        luz.range = mapaManager.ObtenerPasoMapa()
            * (campaignManager.LuzSagrada ? campaignManager.RadioSagrado : campaignManager.ObtenerAlcanceVisionAntorchasEnPasos())
            * multiplicadorRango;
        luz.intensity = Mathf.Max(0f, intensidadBase * (esPasoVientoHelado ? .42f : 1f) * factorVisual * (1f + ruido * variacionTitileo));
        luz.enabled = luzHabilitadaOriginal && luz.intensity > 0.005f;
    }

    private void CapturarConfiguracionSiHaceFalta()
    {
        if (configuracionCapturada)
        {
            return;
        }

        luz = GetComponent<Light>();
        if (luz == null)
        {
            return;
        }

        luzHabilitadaOriginal = luz.enabled;
        anguloSpotBase = luz.spotAngle;
        configuracionCapturada = true;
    }

    private void ApagarCompletamente()
    {
        if (!configuracionCapturada)
        {
            CapturarConfiguracionSiHaceFalta();
        }

        factorVisual = 0f;
        if (luz != null)
        {
            luz.intensity = 0f;
            luz.enabled = false;
        }
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private static float ObtenerFactorHorario(float hora)
    {
        float h = Mathf.Repeat(hora, 24f);
        if (h >= 19f && h < 19.15f)
        {
            return Mathf.Lerp(0.04f, 1f, Mathf.SmoothStep(0f, 1f, (h - 19f) / 0.15f));
        }
        if (h >= 19.15f || h < 6f)
        {
            return 1f;
        }
        if (h < 7f)
        {
            return Mathf.SmoothStep(0f, 1f, 7f - h);
        }
        return 0f;
    }
}

// Separate from the map light: this is only the visible symbol over the convoy.
internal sealed class SolLuzSagradaCaravana : MonoBehaviour
{
    private CampaignManager campania;
    private SpriteRenderer dibujo;
    private SpriteRenderer halo;
    private Sprite sol;
    private Sprite spriteHalo;
    private Texture2D textura;
    private Texture2D texturaHalo;

    internal void Configurar(CampaignManager dueno)
    {
        campania = dueno;
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.enabled = false;
        dibujo.sortingOrder = 20;
        var objetoHalo = new GameObject("Aureola de Luz Sagrada");
        objetoHalo.transform.SetParent(transform, false);
        objetoHalo.transform.localScale = Vector3.one * 1.52f;
        halo = objetoHalo.AddComponent<SpriteRenderer>();
        halo.sortingOrder = dibujo.sortingOrder - 1;
        halo.enabled = false;
        CrearSol();
        CrearHalo();
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        bool visible = campania && campania.LuzSagrada && cam
            && (campania.scAdministradorEscenas == null || campania.scAdministradorEscenas.escenaActual == 0);
        if (!dibujo) return;
        dibujo.enabled = visible;
        if (halo) halo.enabled = visible;
        if (!visible) return;

        float metrosPorPixel = cam.orthographic
            ? 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight)
            : 2f * Mathf.Max(.1f, Vector3.Dot(transform.parent.position - cam.transform.position, cam.transform.forward))
                * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);
        bool quieto = AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes;
        // Synchronized glow and scale with no bob or offset change.
        float pulso = quieto ? .5f : .5f - .5f * Mathf.Cos(Time.unscaledTime * 1.85f);
        if (halo) halo.color = new Color(1f, 1f, 1f, Mathf.Lerp(.32f, .94f, pulso));
        float escena = Mathf.Clamp(metrosPorPixel * 47f, .43f, .95f) * .60f * (quieto ? 1f : Mathf.Lerp(.95f, 1.10f, pulso));
        transform.SetPositionAndRotation(
            transform.parent.position + Vector3.up * 1.45f + cam.transform.up * .948f,
            cam.transform.rotation);
        Vector3 escalaPadre = transform.parent.lossyScale;
        transform.localScale = new Vector3(escena / Mathf.Max(.001f, Mathf.Abs(escalaPadre.x)),
            escena / Mathf.Max(.001f, Mathf.Abs(escalaPadre.y)), escena / Mathf.Max(.001f, Mathf.Abs(escalaPadre.z)));
    }

    private void CrearSol()
    {
        const int medida = 96;
        textura = new Texture2D(medida, medida, TextureFormat.RGBA32, false);
        textura.name = "Luz sagrada - sello solar";
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.filterMode = FilterMode.Bilinear;
        var pixeles = new Color32[medida * medida];
        var bronce = new Color(1f, .57f, .20f);
        var oro = new Color(1f, .78f, .38f);
        var marfil = new Color(1f, .95f, .72f);
        for (int y = 0; y < medida; ++y)
        for (int x = 0; x < medida; ++x)
        {
            Vector2 p = new Vector2(x + .5f, y + .5f) / (medida * .5f) - Vector2.one;
            float radio = p.magnitude;
            float a = Mathf.Atan2(p.y, p.x);
            float trama = Mathf.Pow(.5f + .5f * Mathf.Cos(a * 8f), 13f);
            float largo = .65f + .097f * Mathf.Cos(a * 4f);
            float rayo = trama * Mathf.SmoothStep(0f, 1f, (radio - .27f) / .07f)
                * (1f - Mathf.SmoothStep(0f, 1f, (radio - largo + .12f) / .12f));
            float filo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(radio - .286f) / .028f);
            float disco = 1f - Mathf.SmoothStep(0f, 1f, (radio - .202f) / .056f);
            float aureola = .38f * Mathf.Exp(-radio * radio * 4.85f) * (1f - Mathf.SmoothStep(0f, 1f, (radio - .67f) / .29f));
            Color tinta = Color.Lerp(bronce, oro, Mathf.Clamp01(rayo + .55f * filo));
            tinta = Color.Lerp(tinta, marfil, disco);
            tinta.a = Mathf.Max(Mathf.Max(aureola, disco), Mathf.Max(rayo * .82f, filo * .69f));
            pixeles[y * medida + x] = tinta;
        }
        textura.SetPixels32(pixeles);
        textura.Apply(false, true);
        sol = Sprite.Create(textura, new Rect(0, 0, medida, medida), new Vector2(.5f, .5f), medida,
            0, SpriteMeshType.FullRect);
        dibujo.sprite = sol;
    }

    private void CrearHalo()
    {
        const int medida = 96;
        texturaHalo = new Texture2D(medida, medida, TextureFormat.RGBA32, false);
        texturaHalo.name = "Luz sagrada - aureola";
        texturaHalo.wrapMode = TextureWrapMode.Clamp;
        texturaHalo.filterMode = FilterMode.Bilinear;
        var pixeles = new Color32[medida * medida];
        for (int y = 0; y < medida; ++y)
        for (int x = 0; x < medida; ++x)
        {
            Vector2 p = new Vector2(x + .5f, y + .5f) / (medida * .5f) - Vector2.one;
            float radio = p.magnitude;
            float alpha = .72f * Mathf.Exp(-radio * radio * 3.25f)
                * (1f - Mathf.SmoothStep(0f, 1f, (radio - .51f) / .49f));
            pixeles[y * medida + x] = new Color(1f, .84f, .56f, alpha);
        }
        texturaHalo.SetPixels32(pixeles);
        texturaHalo.Apply(false, true);
        spriteHalo = Sprite.Create(texturaHalo, new Rect(0, 0, medida, medida), new Vector2(.5f, .5f), medida,
            0, SpriteMeshType.FullRect);
        halo.sprite = spriteHalo;
    }

    private void OnDestroy()
    {
        if (sol) Destroy(sol);
        if (spriteHalo) Destroy(spriteHalo);
        if (textura) Destroy(textura);
        if (texturaHalo) Destroy(texturaHalo);
    }
}
