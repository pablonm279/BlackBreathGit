using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class silverlandlogomanager : MonoBehaviour
{
    [SerializeField] float duracionLogo = 5f;
    [SerializeField] GameObject saveDisclaimer;
    [SerializeField] GameObject tapadorFades;
    [SerializeField] float duracionSaveDisclaimer = 7f;
    [SerializeField] float duracionFade = 1f;
    [SerializeField] KeyCode teclaSkip = KeyCode.Escape;

    public static bool LogoCerradoEstaSesion { get; private set; }

    CanvasGroup canvasGroup;
    CanvasGroup saveDisclaimerCanvasGroup;
    TMP_Text saveDisclaimerTexto;
    bool skipSolicitado;

    public bool IntroTerminada { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEstadoSesion()
    {
        LogoCerradoEstaSesion = false;
    }

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        Animator animator = GetComponent<Animator>();
        if (animator != null)
        {
            animator.enabled = false;
        }

        if (saveDisclaimer == null || tapadorFades == null)
        {
            GameObject[] objetosEscena = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < objetosEscena.Length; i++)
            {
                if (objetosEscena[i].scene != gameObject.scene)
                {
                    continue;
                }

                if (saveDisclaimer == null && objetosEscena[i].name == "saveDisclaimer")
                {
                    saveDisclaimer = objetosEscena[i];
                }
                else if (tapadorFades == null && objetosEscena[i].name == "Tapadorfades")
                {
                    tapadorFades = objetosEscena[i];
                }
            }
        }

        if (saveDisclaimer != null)
        {
            Animator[] animatorsDisclaimer = saveDisclaimer.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animatorsDisclaimer.Length; i++)
            {
                animatorsDisclaimer[i].enabled = false;
            }

            Animation[] animacionesDisclaimer = saveDisclaimer.GetComponentsInChildren<Animation>(true);
            for (int i = 0; i < animacionesDisclaimer.Length; i++)
            {
                animacionesDisclaimer[i].enabled = false;
            }

            saveDisclaimerCanvasGroup = saveDisclaimer.GetComponent<CanvasGroup>();
            if (saveDisclaimerCanvasGroup == null)
            {
                saveDisclaimerCanvasGroup = saveDisclaimer.AddComponent<CanvasGroup>();
            }

            ConfigurarCanvasGroup(saveDisclaimerCanvasGroup, 0f);

            saveDisclaimerTexto = saveDisclaimer.GetComponentInChildren<TMP_Text>(true);
            if (saveDisclaimerTexto != null)
            {
                saveDisclaimerTexto.alpha = 0f;
            }

            // Mantenerlo activo y oculto evita un frame visible mientras TMP
            // reconstruye su geometría al reactivar el GameObject.
            saveDisclaimer.SetActive(true);
        }

        if (tapadorFades != null)
        {
            // El tapador compartía la imagen del logo, que ahora tiene fondo transparente.
            if (tapadorFades.TryGetComponent(out Image fondo))
            {
                fondo.sprite = null;
                fondo.preserveAspect = false;
            }
            tapadorFades.SetActive(true);
        }

        IntroTerminada = LogoCerradoEstaSesion;

        if (LogoCerradoEstaSesion)
        {
            DesactivarTapadorFades();
            OcultarLogo();
            gameObject.SetActive(false);
            return;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = false;
        }
    }

    void Start()
    {
        StartCoroutine(ReproducirIntro());
    }

    public IEnumerator EsperarFinIntro()
    {
        while (!IntroTerminada)
        {
            yield return null;
        }
    }

    IEnumerator ReproducirIntro()
    {
        // Dejar que la escena y la UI terminen su inicialización bajo negro.
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        yield return PresentarEstudio();
        OcultarLogo();

        skipSolicitado = false;
        if (saveDisclaimerCanvasGroup != null)
        {
            yield return ReproducirPantalla(
                saveDisclaimerCanvasGroup,
                duracionSaveDisclaimer,
                true,
                saveDisclaimerTexto);
            saveDisclaimer.SetActive(false);
        }
        else
        {
            DesactivarTapadorFades();
        }

        yield return CinematicaInicio.Reproducir();
        FinalizarIntro();
    }

    IEnumerator PresentarEstudio()
    {
        if (canvasGroup == null || duracionLogo <= 0f || !TryGetComponent(out Image logo))
            yield break;

        // Limitar por ambos ejes para conservar la proporción desde 4:3 hasta ultrawide.
        RectTransform rect = logo.rectTransform;
        rect.anchorMin = new Vector2(.36f, .31f);
        rect.anchorMax = new Vector2(.64f, .69f);
        rect.anchoredPosition = rect.sizeDelta = Vector2.zero;
        logo.preserveAspect = true;

        Shader efecto = AccessibilitySettings.ReduceCameraSway || AccessibilitySettings.ReduceFlashes
            ? null : Resources.Load<Shader>("Silverland");
        Material material = efecto && efecto.isSupported ? new Material(efecto) : null;
        if (material) logo.material = material;

        AudioClip firma = Resources.Load<AudioClip>("Sonidos/Silverland");
        AudioSource sonido = null;
        if (firma)
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            sonido.clip = firma;
            sonido.volume = AjustesAudio.EscalarVolumenSfx();
            sonido.Play();
        }

        try
        {
            const float duracionFirma = 5f;
            int fase = Shader.PropertyToID("_Fase");
            float inicio = Time.unscaledTime;
            while (Time.unscaledTime - inicio < duracionLogo)
            {
                float t = (Time.unscaledTime - inicio) * duracionFirma / duracionLogo;
                if (material) material.SetFloat(fase, t);
                canvasGroup.alpha = material ? 1f :
                    Mathf.SmoothStep(0f, 1f, Mathf.Min(t, duracionFirma - t));
                if (EntradaMando.SaltarLogoDown() ||
                    (teclaSkip == KeyCode.Escape ? EntradaMando.EscapeDown() : Input.GetKeyDown(teclaSkip)))
                {
                    float alpha = canvasGroup.alpha;
                    float volumen = sonido ? sonido.volume : 0f;
                    for (float s = 0; s < .15f; s += Time.unscaledDeltaTime)
                    {
                        float salida = Mathf.SmoothStep(1f, 0f, s / .15f);
                        canvasGroup.alpha = alpha * salida;
                        if (sonido) sonido.volume = volumen * salida;
                        yield return null;
                    }
                    break;
                }
                yield return null;
            }
        }
        finally
        {
            if (canvasGroup) canvasGroup.alpha = 0f;
            if (sonido)
            {
                sonido.Stop();
                Destroy(sonido);
            }
            if (material)
            {
                logo.material = null;
                Destroy(material);
            }
        }
    }

    IEnumerator ReproducirPantalla(
        CanvasGroup grupo,
        float duracionPantalla,
        bool desactivarTapadorAlIniciarFadeOut = false,
        TMP_Text textoDiferido = null)
    {
        if (grupo == null)
        {
            yield break;
        }

        float duracionFadeReal = Mathf.Min(duracionFade, duracionPantalla * 0.5f);
        int cantidadFades = textoDiferido != null ? 4 : 2;
        float tiempoVisible = Mathf.Max(0f, duracionPantalla - duracionFadeReal * cantidadFades);

        yield return Fade(grupo, 0f, 1f, duracionFadeReal);
        if (textoDiferido != null)
        {
            yield return FadeTexto(textoDiferido, 0f, 1f, duracionFadeReal);
        }

        float tiempo = 0f;
        while (!skipSolicitado && tiempo < tiempoVisible)
        {
            if ((Input.GetKeyDown(teclaSkip) || EntradaMando.SaltarLogoDown()))
            {
                skipSolicitado = true;
                break;
            }

            tiempo += Time.unscaledDeltaTime;
            yield return null;
        }

        if (textoDiferido != null)
        {
            yield return FadeTexto(textoDiferido, textoDiferido.alpha, 0f, duracionFadeReal);
        }

        yield return Fade(grupo, grupo.alpha, 0f, duracionFadeReal);

        if (desactivarTapadorAlIniciarFadeOut)
        {
            float esperaRestanteTapador = Mathf.Max(0f, 2f - duracionFadeReal);
            if (esperaRestanteTapador > 0f)
            {
                yield return new WaitForSecondsRealtime(esperaRestanteTapador);
            }

            DesactivarTapadorFades();
        }
    }

    IEnumerator Fade(CanvasGroup grupo, float desde, float hasta, float duracion)
    {
        if (duracion <= 0f)
        {
            grupo.alpha = hasta;
            yield break;
        }

        float tiempo = 0f;
        while (tiempo < duracion)
        {
            if ((Input.GetKeyDown(teclaSkip) || EntradaMando.SaltarLogoDown()))
            {
                skipSolicitado = true;
                yield break;
            }

            tiempo += Time.unscaledDeltaTime;
            grupo.alpha = Mathf.Lerp(desde, hasta, tiempo / duracion);
            yield return null;
        }

        grupo.alpha = hasta;
    }

    IEnumerator FadeTexto(TMP_Text texto, float desde, float hasta, float duracion)
    {
        if (duracion <= 0f)
        {
            texto.alpha = hasta;
            yield break;
        }

        float tiempo = 0f;
        while (tiempo < duracion)
        {
            if ((Input.GetKeyDown(teclaSkip) || EntradaMando.SaltarLogoDown()))
            {
                skipSolicitado = true;
                yield break;
            }

            tiempo += Time.unscaledDeltaTime;
            texto.alpha = Mathf.Lerp(desde, hasta, tiempo / duracion);
            yield return null;
        }

        texto.alpha = hasta;
    }

    void FinalizarIntro()
    {
        OcultarLogo();
        LogoCerradoEstaSesion = true;
        IntroTerminada = true;
        gameObject.SetActive(false);
    }

    void OcultarLogo()
    {
        if (canvasGroup == null)
        {
            return;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    void ConfigurarCanvasGroup(CanvasGroup grupo, float alpha)
    {
        grupo.alpha = alpha;
        grupo.blocksRaycasts = true;
        grupo.interactable = false;
    }

    void DesactivarTapadorFades()
    {
        if (tapadorFades != null)
        {
            tapadorFades.SetActive(false);
        }
    }
}
