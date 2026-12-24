using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class EdgePanCameraZ : MonoBehaviour
{
    private const float ZoomSmoothMultiplier = 1.35f;
    private const float ZoomOutRange = 0.18f;
    private const float ZoomInOffsetMultiplier = 1.10f;
    private const float GeneralPanMarginMultiplier = 1.10f;
    private const float ForwardPanMarginMultiplier = 1.20f;

    [Header("Bordes de pantalla")]
    [SerializeField] private int edgeThickness = 16;

    [Header("Movimiento")]
    [SerializeField] private float panSpeed = 4f;
    [SerializeField] private float returnSpeed = 1.2f;
    [Range(0f, 1f)]
    [SerializeField] private float maxForwardOffsetPercent = 0.30f;
    [SerializeField] private float edgeEasePower = 2f;

    [Header("Movimiento por teclado")]
    [SerializeField] private bool keyboardPanEnabled = true;
    [SerializeField] private float keyboardPanSpeedX = 12f;
    [SerializeField] private float keyboardPanSpeedZ = 8f;
    [SerializeField] private float keyboardPanSmoothTime = 0.12f;
    [SerializeField] private float maxLeftOffsetX = 1.2f;
    [SerializeField] private float maxRightOffsetX = 8.2f;
    [SerializeField] private float maxBackwardOffsetZ = 2.5f;
    [SerializeField] private float maxForwardOffsetZ = 2.5f;

    [Header("Perspectiva (si NO es ortografica)")]
    [SerializeField] private Transform focusAtDepth;
    [SerializeField] private float fallbackFocusDistance = 10f;

    [Header("Oscilacion sutil (no interfiere con paneo)")]
    [SerializeField] private bool oscillationEnabled = true;
    [SerializeField] private float oscAmplitudeXY = 0.05f;
    [SerializeField] private float oscAmplitudeZ = 0.00f;
    [SerializeField] private float oscSpeed = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float oscZWhilePanningFactor = 0f;

    [Header("Zoom con rueda")]
    [SerializeField] private bool zoomEnabled = true;
    [SerializeField] private float zoomWheelForwardPercent = 0.05f;
    [SerializeField] private float zoomWheelBackwardPercent = 0.10f;
    [SerializeField] private float zoomSmoothTime = 0.22f;
    [SerializeField] private float zoomInFovDelta = -10f;
    [SerializeField] private float zoomInPitchUp = 6.5f;
    [SerializeField] private float zoomInForwardOffset = 7f;
    [SerializeField] private float zoomInDownOffset = 2f;

    private Camera cam;
    private CarrosSequitoMapa carrosSequito;
    private Vector3 baseLocalPos;
    private Quaternion baseLocalRotation;
    private float startLocalX;
    private float startLocalZ;
    private float panXObjetivo;
    private float panXActual;
    private float panXVelocidad;
    private float panZReposoObjetivo;
    private float panZReposoActual;
    private float panZReposoVelocidad;
    private float forwardLimitLocalZ;
    private float panZActual;
    private bool estaPaneando;
    private float zoomObjetivo;
    private float zoomActual;
    private float zoomVelocidadActual;
    private bool zoomInicializado;
    private readonly System.Collections.Generic.List<RaycastResult> resultadosZoomTutorial = new();
    private float zoomVisualActual;

    // Lectura para que los fondos acompañen la misma perspectiva sin modificar el control.
    public float ZoomVisualActual => zoomVisualActual;
    // Recorrido visual completo desde el máximo acercamiento al máximo alejamiento.
    public float AlejamientoNormalizado => Mathf.InverseLerp(-1f, ZoomOutRange, zoomVisualActual);
    public Quaternion RotacionZoom => Quaternion.Euler(zoomVisualActual * zoomInPitchUp, 0f, 0f);

#if UNITY_EDITOR
    private bool diagnosticoViajeAnterior;
    private bool diagnosticoTieneMuestra;
    private int diagnosticoViajeNumero;
    private int diagnosticoFramesRestantes;
    private Vector3 diagnosticoCamaraAnterior;
    private Vector3 diagnosticoCaravanaAnterior;
#endif

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (!cam)
        {
            Debug.LogWarning("[EdgePanCameraZ] Debe estar en un objeto con Camera.");
        }
    }

    void Start()
    {
        baseLocalPos = transform.localPosition;
        baseLocalRotation = transform.localRotation;
        startLocalX = baseLocalPos.x;
        startLocalZ = baseLocalPos.z;
        panXObjetivo = startLocalX;
        panXActual = startLocalX;
        panZReposoObjetivo = startLocalZ;
        panZReposoActual = startLocalZ;
        panZActual = startLocalZ;
        RecalcularTopeAdelanteLocal();
        AplicarZoomVisual();
    }

    void Update()
    {
        // Conservar el encuadre incluso durante los fundidos y la lectura del informe.
        if (CampaignManager.Instance && CampaignManager.Instance.VistaExploradoresActiva)
            return;

        if (!carrosSequito && CampaignManager.Instance && CampaignManager.Instance.scMapaManager)
            carrosSequito = CampaignManager.Instance.scMapaManager.CarrosSequito;
        if (carrosSequito && carrosSequito.Enfocando)
        {
            AplicarFinalPosicion();
            return;
        }

        bool bloquearMovimiento = false;
        bool mapaTutorial = CampaignManager.Instance != null && CampaignManager.Instance.DebeUsarConfiguracionTutorial();
        if (!zoomInicializado && CampaignManager.Instance != null)
        {
            zoomInicializado = true;
            if (mapaTutorial)
                zoomObjetivo = zoomActual = -.2f;
        }

        if (CampaignManager.Instance != null)
        {
            if (CampaignManager.Instance.scTutorialManager != null &&
                CampaignManager.Instance.scTutorialManager.tutorialActivo &&
                CampaignManager.Instance.scTutorialManager.pasoActual < 7)
            {
                bloquearMovimiento = true;
            }
            else if (CampaignManager.Instance.IntroCampaniaActivaOPendiente)
            {
                bloquearMovimiento = true;
            }
        }

        // Con Opciones abierta la camara no se mueve (bordes, rueda ni teclado).
        if (OpcionesCargarPlayerPrefsUI.HayAbierta)
        {
            bloquearMovimiento = true;
        }

        bool bloquearZoom = mapaTutorial
            ? OpcionesCargarPlayerPrefsUI.HayAbierta || CampaignManager.Instance.DebeBloquearPaneoCamaraCampania()
            : bloquearMovimiento;
        ActualizarZoom(bloquearZoom, mapaTutorial);
        RecalcularTopeAdelanteLocal();

        if (bloquearMovimiento)
        {
            AplicarFinalPosicion();
            return;
        }

        Vector2 inputTeclado = LeerInputTeclado();
        bool usandoTeclado = keyboardPanEnabled && inputTeclado.sqrMagnitude > 0.001f;

        ActualizarPaneoTeclado(inputTeclado);

        if (usandoTeclado)
        {
            estaPaneando = false;
            panZActual = Mathf.MoveTowards(
                panZActual,
                panZReposoActual,
                Mathf.Max(returnSpeed, keyboardPanSpeedZ) * Time.deltaTime);
            AplicarFinalPosicion();
            return;
        }

        float mouseX = EntradaPuntero.Posicion.x;
        bool bordesActivos = AccessibilitySettings.EdgeScrolling;
        // El borde se mide en pixeles de 1080p: en 1440p o 4K no queda una franja finita (en 1080p, igual que antes).
        float grosorBorde = Mathf.Max(edgeThickness, edgeThickness * Screen.height / 1080f);
        bool enBordeIzq = bordesActivos && mouseX <= grosorBorde;
        bool enBordeDer = bordesActivos && mouseX >= (Screen.width - grosorBorde);
        estaPaneando = enBordeIzq || enBordeDer;

        if (enBordeDer)
        {
            float t = Mathf.InverseLerp(Screen.width - grosorBorde, Screen.width, mouseX);
            float factor = Mathf.Pow(Mathf.Clamp01(t), Mathf.Max(0.1f, edgeEasePower));
            float step = panSpeed * factor * Time.deltaTime;
            panZActual = Mathf.Clamp(panZActual + step, panZReposoActual, forwardLimitLocalZ);
        }
        else if (enBordeIzq)
        {
            float t = Mathf.InverseLerp(grosorBorde, 0f, mouseX);
            float factor = Mathf.Pow(Mathf.Clamp01(t), Mathf.Max(0.1f, edgeEasePower));
            float step = panSpeed * factor * Time.deltaTime;
            panZActual = Mathf.Clamp(panZActual - step, panZReposoActual, forwardLimitLocalZ);
        }
        else
        {
            panZActual = Mathf.MoveTowards(panZActual, panZReposoActual, returnSpeed * Time.deltaTime);
        }

        AplicarFinalPosicion();
    }

    private Vector2 LeerInputTeclado()
    {
        if (!keyboardPanEnabled)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        if (Hotkeys.Held(HotkeyAction.CameraLeft))
        {
            horizontal -= 1f;
        }

        if (Hotkeys.Held(HotkeyAction.CameraRight))
        {
            horizontal += 1f;
        }

        float vertical = 0f;
        if (Hotkeys.Held(HotkeyAction.CameraDown))
        {
            vertical -= 1f;
        }

        if (Hotkeys.Held(HotkeyAction.CameraUp))
        {
            vertical += 1f;
        }

        Vector2 input = new Vector2(horizontal, vertical);
        return input.sqrMagnitude > 1f ? input.normalized : input;
    }

    private void ActualizarPaneoTeclado(Vector2 inputTeclado)
    {
        if (!keyboardPanEnabled)
        {
            return;
        }

        panXObjetivo -= inputTeclado.y * keyboardPanSpeedX * Time.deltaTime;
        panZReposoObjetivo += inputTeclado.x * keyboardPanSpeedZ * Time.deltaTime;

        panXObjetivo = Mathf.Clamp(
            panXObjetivo,
            startLocalX - Mathf.Max(0f, maxLeftOffsetX) * ForwardPanMarginMultiplier,
            startLocalX + Mathf.Max(0f, maxRightOffsetX) * GeneralPanMarginMultiplier);
        float limiteTeclado = nodoEncuadre ? startLocalZ :
            startLocalZ + Mathf.Max(0f, maxForwardOffsetZ) * GeneralPanMarginMultiplier;
        panZReposoObjetivo = Mathf.Clamp(
            panZReposoObjetivo,
            startLocalZ - Mathf.Max(0f, maxBackwardOffsetZ) * GeneralPanMarginMultiplier,
            limiteTeclado);

        float smoothTime = Mathf.Max(0.01f, keyboardPanSmoothTime);
        panXActual = Mathf.SmoothDamp(panXActual, panXObjetivo, ref panXVelocidad, smoothTime);
        panZReposoActual = Mathf.SmoothDamp(panZReposoActual, panZReposoObjetivo, ref panZReposoVelocidad, smoothTime);

        panXActual = Mathf.Clamp(
            panXActual,
            startLocalX - Mathf.Max(0f, maxLeftOffsetX) * ForwardPanMarginMultiplier,
            startLocalX + Mathf.Max(0f, maxRightOffsetX) * GeneralPanMarginMultiplier);
        panZReposoActual = Mathf.Clamp(
            panZReposoActual,
            startLocalZ - Mathf.Max(0f, maxBackwardOffsetZ) * GeneralPanMarginMultiplier,
            limiteTeclado);
        panZActual = Mathf.Clamp(panZActual, panZReposoActual, forwardLimitLocalZ);
    }

    private void ActualizarZoom(bool bloquearMovimiento, bool mapaTutorial)
    {
        if (!zoomEnabled)
        {
            zoomObjetivo = 0f;
        }
        else if (!bloquearMovimiento && !(mapaTutorial ? EstaMouseSobreUIRealTutorial() : EstaMouseSobreUI()))
        {
            float wheel = EntradaPuntero.Scroll.y;
            if (Mathf.Abs(wheel) > 0.001f)
            {
                float pasoZoom = wheel > 0f ? zoomWheelForwardPercent : zoomWheelBackwardPercent;
                zoomObjetivo = Mathf.Clamp(zoomObjetivo - (Mathf.Sign(wheel) * pasoZoom), -1f, ZoomOutRange);
            }
        }

        zoomActual = Mathf.SmoothDamp(
            zoomActual,
            zoomObjetivo,
            ref zoomVelocidadActual,
            Mathf.Max(0.01f, zoomSmoothTime * ZoomSmoothMultiplier));
        AplicarZoomVisual();
    }

    private void AplicarZoomVisual()
    {
        if (zoomActual < 0f)
        {
            zoomVisualActual = -Mathf.SmoothStep(0f, 1f, -zoomActual);
        }
        else
        {
            float zoomOutNormalizado = ZoomOutRange <= 0.001f ? 0f : Mathf.Clamp01(zoomActual / ZoomOutRange);
            zoomVisualActual = Mathf.SmoothStep(0f, 1f, zoomOutNormalizado) * ZoomOutRange;
        }

        // El zoom se resuelve solo con offset/rotacion para no alterar el FOV.
        float pitchDelta = 0f;
        if (zoomVisualActual < 0f)
        {
            pitchDelta = Mathf.Max(0f, -zoomVisualActual) * zoomInPitchUp;
        }
        else if (zoomVisualActual > 0f)
        {
            float zoomOutNormalizado = ZoomOutRange <= 0.001f ? 0f : Mathf.Clamp01(zoomVisualActual / ZoomOutRange);
            pitchDelta = -zoomOutNormalizado * (zoomInPitchUp * ZoomOutRange);
        }

        transform.localRotation = baseLocalRotation * Quaternion.Euler(-pitchDelta, 0f, 0f);
    }

    private void AplicarFinalPosicion()
    {
        if (oscillationEnabled && !AccessibilitySettings.ReduceCameraSway)
        {
            float t = Time.time * oscSpeed;
            float ox = Mathf.Sin(t) * oscAmplitudeXY;
            float oy = Mathf.Cos(t * 0.5f) * oscAmplitudeXY;
            float zFactor = estaPaneando ? oscZWhilePanningFactor : 1f;
            float oz = Mathf.Sin(t * 0.8f) * oscAmplitudeZ * zFactor;
            float zFinal = Mathf.Clamp(panZActual + oz, startLocalZ, forwardLimitLocalZ);

            Vector3 zoomOffset = CalcularOffsetZoomLocal();
            transform.localPosition = new Vector3(
                panXActual + ox,
                baseLocalPos.y + oy,
                zFinal
            ) + zoomOffset;
        }
        else
        {
            transform.localPosition = new Vector3(
                panXActual,
                baseLocalPos.y,
                panZActual
            ) + CalcularOffsetZoomLocal();
        }
        EncuadrarDestinoTutorial();
        if (carrosSequito) carrosSequito.Encuadrar(cam);
        // Los raycasts de Update deben usar el mismo encuadre que se dibuja en LateUpdate.
        if (nodoEncuadre) LimitarSalidaBosque();
    }

    private Vector3 desplazamientoTutorial;
    private void EncuadrarDestinoTutorial()
    {
        var guia = TutorialDirector.Instance;
        string id = guia && guia.IsRunning ? guia.CurrentStep?.targetId : null;
        Vector3 ajuste = Vector3.zero;
        if (cam && CampaignManager.Instance && CampaignManager.Instance.guiaBosque)
            ajuste=CampaignManager.Instance.guiaBosque.Encuadre(cam);
        if (cam && !string.IsNullOrEmpty(id) && id.Contains("nodo"))
        {
            var destino = TutorialTarget.Find(id);
            if (destino && destino.worldTransform)
            {
                // Se calcula sobre la posición base recién aplicada para que el ajuste no se acumule.
                Vector3 punto = cam.WorldToViewportPoint(destino.worldTransform.position);
                if (punto.z > 0)
                {
                    Vector3 visible = new Vector3(Mathf.Clamp(punto.x,.21f,.79f),Mathf.Clamp(punto.y,.34f,.66f),punto.z);
                    ajuste = destino.worldTransform.position - cam.ViewportToWorldPoint(visible);
                }
            }
        }
        if (ajuste == Vector3.zero && desplazamientoTutorial == Vector3.zero) return;
        desplazamientoTutorial = AccessibilitySettings.ReduceCameraSway ? ajuste :
            Vector3.Lerp(desplazamientoTutorial,ajuste,1f-Mathf.Exp(-9f*Time.unscaledDeltaTime));
        transform.position += desplazamientoTutorial;
    }

    private Vector3 CalcularOffsetZoomLocal()
    {
        if (zoomVisualActual < 0f)
        {
            float t = -zoomVisualActual;
            float avanceT = Mathf.SmoothStep(0f, 1f, t);
            float bajadaT = 1f - ((1f - t) * (1f - t));
            Vector3 avance = baseLocalRotation * Vector3.forward * ((zoomInForwardOffset * ZoomInOffsetMultiplier) * avanceT);
            Vector3 bajada = Vector3.down * ((zoomInDownOffset * ZoomInOffsetMultiplier) * bajadaT);
            return avance + bajada;
        }

        if (zoomVisualActual > 0f)
        {
            float t = ZoomOutRange <= 0.001f ? 0f : Mathf.Clamp01(zoomVisualActual / ZoomOutRange);
            float retrocesoT = Mathf.SmoothStep(0f, 1f, t);
            float subidaT = 1f - ((1f - t) * (1f - t));
            Vector3 retroceso = baseLocalRotation * Vector3.back * ((zoomInForwardOffset * ZoomOutRange) * retrocesoT);
            Vector3 subida = Vector3.up * ((zoomInDownOffset * ZoomOutRange) * subidaT);
            return retroceso + subida;
        }

        return Vector3.zero;
    }

    private void RecalcularTopeAdelanteLocal()
    {
        ActualizarEncuadreBosque();
        if (nodoEncuadre)
        {
            // Anular también el paneo acumulado antes de llegar al límite.
            forwardLimitLocalZ = startLocalZ;
            panZActual = Mathf.Min(panZActual, startLocalZ);
            panZReposoObjetivo = Mathf.Min(panZReposoObjetivo, startLocalZ);
            panZReposoActual = Mathf.Min(panZReposoActual, startLocalZ);
            panZReposoVelocidad = Mathf.Min(panZReposoVelocidad, 0f);
            return;
        }

        float worldWidth = CalcularAnchoVisibleMundo();
        float offsetForwardWorld = worldWidth * Mathf.Clamp01(maxForwardOffsetPercent * GeneralPanMarginMultiplier);

        float parentScaleZ = 1f;
        if (transform.parent != null)
        {
            parentScaleZ = Mathf.Abs(transform.parent.lossyScale.z);
        }

        float offsetForwardLocal = offsetForwardWorld / Mathf.Max(0.0001f, parentScaleZ);
        forwardLimitLocalZ = startLocalZ + offsetForwardLocal;
        panZActual = Mathf.Clamp(panZActual, startLocalZ, forwardLimitLocalZ);
    }

    private float CalcularAnchoVisibleMundo()
    {
        if (!cam)
        {
            return 0f;
        }

        if (cam.orthographic)
        {
            return 2f * cam.orthographicSize * cam.aspect;
        }

        float distance = fallbackFocusDistance;
        if (focusAtDepth)
        {
            Vector3 camToFocus = focusAtDepth.position - cam.transform.position;
            distance = Mathf.Max(0.01f, Vector3.Dot(camToFocus, cam.transform.forward));
        }

        float heightAtDist = 2f * Mathf.Tan(AjusteAspectoPantalla.FovVerticalEfectivo(cam) * 0.5f * Mathf.Deg2Rad) * distance;
        return heightAtDist * cam.aspect;
    }

    private bool EstaMouseSobreUIRealTutorial()
    {
        EventSystem eventos = EventSystem.current;
        if (eventos == null || !eventos.IsPointerOverGameObject()) return false;
        resultadosZoomTutorial.Clear();
        eventos.RaycastAll(new PointerEventData(eventos) { position = EntradaPuntero.Posicion }, resultadosZoomTutorial);
        foreach (var impacto in resultadosZoomTutorial)
            if (impacto.module is UnityEngine.UI.GraphicRaycaster
                && !impacto.gameObject.GetComponentInParent<TutorialInputBlockerRaycastFilter>())
                return true;
        return false;
    }

    private static bool EstaMouseSobreUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private const int ColumnaTopeBosque = 9;
    private Nodo nodoEncuadre;

    private void ActualizarEncuadreBosque()
    {
        var campania = CampaignManager.Instance;
        var mapa = campania ? campania.scMapaManager : null;
        var actual = mapa ? mapa.nodoActual : null;
        if (!actual || actual.ColumnaOriginal < ColumnaTopeBosque || !transform.parent || !campania.scAtributosZona
            || campania.scAtributosZona.ID != 1 || campania.DebeUsarConfiguracionTutorial())
        {
            nodoEncuadre = null;
            return;
        }

        if (actual.ColumnaOriginal == ColumnaTopeBosque)
        {
            nodoEncuadre = actual;
            return;
        }

        // Al cargar en el 10 o en el jefe, recuperar la rama recorrida.
        // Si hubo un atajo, usar la columna 9 más cercana al tramo de llegada.
        if (nodoEncuadre || !mapa.scContenedordeNodos) return;
        float distancia = float.PositiveInfinity;
        foreach (var nodo in mapa.scContenedordeNodos.listTodosNodos)
        {
            if (!nodo || nodo.ColumnaOriginal != ColumnaTopeBosque || !nodo.gameObject.activeSelf) continue;
            foreach (var camino in nodo.ConexionesSalientes)
            {
                if (camino != null && camino.recorridoPorCaravana)
                {
                    nodoEncuadre = nodo;
                    return;
                }
            }
            float dz = Mathf.Abs(nodo.transform.position.z - actual.transform.position.z);
            if (dz >= distancia) continue;
            distancia = dz;
            nodoEncuadre = nodo;
        }
    }

    private void LimitarSalidaBosque()
    {
        // La posición base excluye cualquier avance del mouse o teclado.
        float tope = nodoEncuadre.transform.position.x + transform.parent.TransformVector(baseLocalPos).x;
        var posicion = transform.position;
        if (posicion.x <= tope) return;
        posicion.x = tope;
        transform.position = posicion;
    }

    private void LateUpdate()
    {
        // El convoy se desplaza después de Update, incluso en el fotograma de llegada.
        ActualizarEncuadreBosque();
        if (nodoEncuadre) LimitarSalidaBosque();
#if UNITY_EDITOR
        bool moviendo = CampaignManager.Instance != null && CampaignManager.Instance.MoviendoCaravana;
        Vector3 posicionCamara = transform.position;
        Vector3 posicionCaravana = transform.parent != null ? transform.parent.position : Vector3.zero;

        if (moviendo && !diagnosticoViajeAnterior)
        {
            diagnosticoViajeNumero++;
            diagnosticoFramesRestantes = 45;
            Debug.Log($"[CameraTravelDiag] START viaje={diagnosticoViajeNumero} frame={Time.frameCount}", this);
        }

        if (moviendo && diagnosticoFramesRestantes > 0 && diagnosticoTieneMuestra)
        {
            Vector3 deltaCamara = posicionCamara - diagnosticoCamaraAnterior;
            Vector3 deltaCaravana = posicionCaravana - diagnosticoCaravanaAnterior;
            Vector3 deltaExtra = deltaCamara - deltaCaravana;
/*            Debug.Log(
                $"[CameraTravelDiag] viaje={diagnosticoViajeNumero} frame={Time.frameCount} " +
                $"cam={posicionCamara.ToString("F4")} dCam={deltaCamara.ToString("F4")} " +
                $"caravana={posicionCaravana.ToString("F4")} dCaravana={deltaCaravana.ToString("F4")} " +
                $"extra={deltaExtra.ToString("F4")} local={transform.localPosition.ToString("F4")} " +
                $"mouseX={EntradaPuntero.Posicion.x:F1} paneando={estaPaneando}",
                this);*/
            diagnosticoFramesRestantes--;
        }

        diagnosticoCamaraAnterior = posicionCamara;
        diagnosticoCaravanaAnterior = posicionCaravana;
        diagnosticoTieneMuestra = true;
        diagnosticoViajeAnterior = moviendo;

        if (!moviendo)
        {
            diagnosticoFramesRestantes = 0;
        }
#endif
    }

    public void RecentrarLocal()
    {
        panXObjetivo = startLocalX;
        panXActual = startLocalX;
        panXVelocidad = 0f;
        panZReposoObjetivo = startLocalZ;
        panZReposoActual = startLocalZ;
        panZReposoVelocidad = 0f;
        panZActual = startLocalZ;
        AplicarFinalPosicion();
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        Transform p = transform.parent;
        Vector3 lp = transform.localPosition;

        Vector3 localStart = new Vector3(lp.x, lp.y, startLocalZ);
        Vector3 localTope = new Vector3(lp.x, lp.y, forwardLimitLocalZ);

        Vector3 worldStart = p ? p.TransformPoint(localStart) : transform.TransformPoint(Vector3.zero);
        Vector3 worldTope = p ? p.TransformPoint(localTope) : transform.TransformPoint(Vector3.zero);

        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(worldStart, 0.05f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(worldTope, 0.05f);
    }
#endif
}
