using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tutorial del primer combate (y la apertura del combate final del tutorial).
// Cada paso es un GameObject hijo con su panel de texto; lo que el jugador puede hacer en
// cada paso lo decide este script (ver "Reglas por paso"), no imagenes invisibles en la escena:
// - Un unico bloqueador creado por codigo tapa la UI de batalla y deja huecos solo sobre lo
//   que el paso pide (boton de habilidad, objetivo, Terminar turno).
// - Habilidades (clic y hotkey), clics en casillas y Terminar turno consultan las mismas reglas.
// - Las flechas se ubican cada frame sobre su objetivo real (botones, unidades, casillas).
// Los "Bloqueadorclicks" que quedaron en la escena se apagan al arrancar.
public class TutorialCombate : MonoBehaviour
{
    private const string PasoIntro = "Paso0 - Intro";
    private const string PasoOrdenTurno = "Paso1 - Orden Turno";
    private const string PasoPuntosAccion = "Paso2 - PA";
    private const string PasoSeleccionBallesta = "Paso3 - Accion 1";
    private const string PasoAtaqueBallesta = "Paso4 - Accion 2";
    private const string PasoMovimiento = "Paso6 - Accion 4";
    private const string PasoSeleccionDistraer = "Paso7 - Accion 5";
    private const string PasoNuevaRonda = "Paso8 - Vacío";
    private const string PasoFrenteAliado = "Paso9 - Accion 6";
    private const string PasoCierre = "Paso10 - Accion 7";
    private const string PasoJuegoLibre = "Paso10b - Vacio";
    private const string PasoRefuerzos = "Paso11";

    private const int CasillaMovimientoX = 3;
    private const int CasillaMovimientoY = 3;
    private const string PrefijoBloqueadorEscena = "Bloqueadorclicks";
    private const string PrefijoFlecha = "FLECHA";
    private const float SeparacionFlecha = 8f;

    // Angulos de la flecha (el sprite apunta a la derecha sin rotar).
    private const float ApuntaDerecha = 0f;
    private const float ApuntaArriba = 90f;
    private const float ApuntaIzquierda = 180f;
    private const float ApuntaAbajo = 270f;

    [SerializeField] private TutorialManager tutorialManager;
    [SerializeField] private GameObject[] pasosCombate;

    public bool tutorialCombateActivo;
    private bool primerCombateProcesado;
    [SerializeField] private int pasoActual = -1;
    private Coroutine coroutineForzarPaso;
    private bool distraerUsado;
    private FaseEspadaCorta faseEspadaCorta;
    private bool remateEspadaCorta;
    private bool bloqueadoresEscenaApagados;
    private MarcadoresTutorialCombate marcadores;
    private BrilloGrillasTutorial brilloGrillas;
    private CanvasGroup visibilidadDuranteCarga;
    private readonly List<Rect> zonasOcupadasPorUI = new List<Rect>();

    private RectTransform bloqueoUI;
    private TutorialCombateBloqueoRaycast filtroBloqueo;
    private readonly List<Rect> huecosBloqueo = new List<Rect>();
    private readonly Vector3[] esquinas = new Vector3[4];

    private enum FaseEspadaCorta
    {
        ElegirHabilidad,
        ElegirBallestero,
        BallesteroFueraDeAlcance,
        AtaqueResuelto
    }

    private void Awake()
    {
        ApagarBloqueadoresDeEscena();
    }

    private void Start()
    {
        OcultarTodosLosPasos();
    }

    private void OnEnable()
    {
        Habilidad.OnUsarHabilidad += AlUsarHabilidad;
        TRADU.IdiomaActualizado += ActualizarIdiomaDelPanel;
    }

    private void OnDisable()
    {
        Habilidad.OnUsarHabilidad -= AlUsarHabilidad;
        TRADU.IdiomaActualizado -= ActualizarIdiomaDelPanel;
        ActualizarBloqueoUI(false);
        marcadores?.Ocultar();
        brilloGrillas?.Ocultar();
        ActualizarBrilloUnidad(null);
        ActualizarBrilloCasilla(null);
        if (contenedorBrillos != null)
        {
            Destroy(contenedorBrillos.gameObject);
            contenedorBrillos = null;
            anclaBrillos = null;
        }
        brillos.Clear();
    }

    private void OnDestroy()
    {
        marcadores?.Liberar();
        brilloGrillas?.Liberar();
    }

    private void LateUpdate()
    {
        CampaignManager campania = CampaignManager.Instance;
        bool ocultar = campania != null && campania.scAdministradorEscenas != null
            && campania.scAdministradorEscenas.OcultarTutorialDuranteEntradaBatalla;
        if (ocultar && visibilidadDuranteCarga == null)
            visibilidadDuranteCarga = gameObject.AddComponent<CanvasGroup>();

        if (visibilidadDuranteCarga != null)
        {
            visibilidadDuranteCarga.alpha = ocultar ? 0f : 1f;
            visibilidadDuranteCarga.blocksRaycasts = !ocultar;
        }

        if (ocultar)
        {
            ActualizarBloqueoUI(false);
            marcadores?.Ocultar();
            brilloGrillas?.Ocultar();
            ActualizarBrilloUnidad(null);
            ActualizarBrilloCasilla(null);
            return;
        }

        ActualizarFaseEspadaCorta();
        bool hayPaso = tutorialCombateActivo && IndicePasoValido(pasoActual) && pasosCombate[pasoActual] != null;
        ActualizarBloqueoUI(hayPaso && !EsPasoActual(PasoJuegoLibre));
        ActualizarBrillos();
        ActualizarBrilloUnidad(ObtenerUnidadConBrillo());
        ActualizarBrilloCasilla(EsPasoActual(PasoMovimiento) ? BuscarCasillaMovimiento(BattleManager.Instance) : null);
        if (hayPaso)
        {
            var actual = pasosCombate[pasoActual];
            if (actual.TryGetComponent<TutorialAscua>(out var ascua))
            {
                if (actual.name == PasoSeleccionDistraer && ascua.Id != ClaveDistraccion())
                    MostrarPanelIdioma(actual);
                ascua.Ubicar(true,.73f);
            }
            else UbicarPanelAbajoIzquierda(actual.transform as RectTransform);
            ActualizarFlechas();
        }
        ActualizarMarcadores(hayPaso ? pasosCombate[pasoActual].transform as RectTransform : null);
    }

    // ---------------------------------------------------------------- Panel abajo a la izquierda (todos los pasos)

    private const float MargenPanel = 12f;
    private const float AumentoPanel = 1.15f;
    private readonly Dictionary<RectTransform, Vector3> escalaOriginalPanel = new Dictionary<RectTransform, Vector3>();
    private readonly Dictionary<Transform, KeyValuePair<Vector3, Vector3>> rotulosFijos = new Dictionary<Transform, KeyValuePair<Vector3, Vector3>>();

    // Todos los paneles del tutorial de combate van al hueco libre abajo a la izquierda,
    // al costado de la botonera, para no tapar la grilla. Si no entran, se achican.
    // Los rotulos que marcan cosas de la pantalla (txtBattleStart: "Grilla Aliada", "Orden del
    // Turno", "Frente"...) son hijos del panel pero se quedan donde estaban.
    private void UbicarPanelAbajoIzquierda(RectTransform panel)
    {
        if (panel == null || panel.parent == null)
        {
            return;
        }

        if (!escalaOriginalPanel.TryGetValue(panel, out Vector3 escalaOriginal))
        {
            escalaOriginal = panel.localScale;
            escalaOriginalPanel[panel] = escalaOriginal;
            foreach (Transform rotulo in panel.GetComponentsInChildren<Transform>(true))
            {
                if (rotulo != panel && rotulo.name.StartsWith("txtBattleStart") && !rotulosFijos.ContainsKey(rotulo))
                {
                    rotulosFijos[rotulo] = new KeyValuePair<Vector3, Vector3>(panel.parent.InverseTransformPoint(rotulo.position), rotulo.localScale);
                }
            }
        }

        // La botonera esta centrada: su borde izquierdo es el espejo del derecho (marco de Terminar turno).
        BattleManager batalla = BattleManager.Instance;
        float limiteDerecho = Screen.width * 0.4f;
        if (batalla != null && batalla.UIGOPasarTurno != null
            && TryObtenerRectPantalla(batalla.UIGOPasarTurno.transform as RectTransform, out Rect terminar))
        {
            float bordeDerechoBotonera = terminar.xMax + terminar.height * 0.6f;
            limiteDerecho = Screen.width - bordeDerechoBotonera - MargenPanel;
        }

        float escalaCanvas = Mathf.Max(0.0001f, panel.parent.lossyScale.x);
        float anchoOriginal = panel.rect.width * Mathf.Abs(escalaOriginal.x) * escalaCanvas;
        float escalaVertical = Mathf.Abs(escalaOriginal.y) * escalaCanvas;
        bool tienePanelCuero = panel.TryGetComponent<PanelTutorialCombate>(out var panelCuero);
        float altoOriginal = (tienePanelCuero ? panelCuero.AltoOriginal : panel.rect.height) * escalaVertical;
        float anchoDisponible = limiteDerecho - MargenPanel;
        float altoDisponible = Screen.height * 0.5f;
        float factorDisponible = Mathf.Min(anchoDisponible / Mathf.Max(1f, anchoOriginal), altoDisponible / Mathf.Max(1f, altoOriginal));
        float factor = tienePanelCuero
            ? Mathf.Clamp(factorDisponible, 0.35f, AumentoPanel)
            : Mathf.Clamp(factorDisponible, 0.6f, 1f);

        // Usar el borde real de la botonera nueva para aprovechar el margen del cálculo anterior.
        float anchoMaximo = anchoDisponible;
        if (batalla != null && batalla.TryGetComponent<HUDPizarraBatalla>(out _)
            && TryObtenerRectPantalla(batalla.UICanvasTurnoJugador?.transform as RectTransform, out Rect barraJugador))
        {
            anchoMaximo = barraJugador.xMin - MargenPanel * 1.5f;
        }

        float factorMaximo = Mathf.Min(anchoMaximo / Mathf.Max(1f, anchoOriginal), altoDisponible / Mathf.Max(1f, altoOriginal));
        factor = Mathf.Min(factor * 1.07f, Mathf.Max(factor, factorMaximo)) * 0.93f;

        panel.localScale = escalaOriginal * factor;
        float ancho = anchoOriginal * factor;
        float alto = panel.rect.height * escalaVertical * factor;

        Vector2 esquinaInferiorIzquierda = new Vector2(MargenPanel, MargenPanel);
        Vector2 centroPantalla = esquinaInferiorIzquierda + new Vector2(ancho * panel.pivot.x, alto * panel.pivot.y);
        panel.position = new Vector3(centroPantalla.x, centroPantalla.y, panel.position.z);

        foreach (KeyValuePair<Transform, KeyValuePair<Vector3, Vector3>> rotulo in rotulosFijos)
        {
            if (rotulo.Key == null || !rotulo.Key.IsChildOf(panel)) continue;
            rotulo.Key.position = panel.parent.TransformPoint(rotulo.Value.Key);
            rotulo.Key.localScale = rotulo.Value.Value / Mathf.Max(0.0001f, factor);
        }
    }

    // ---------------------------------------------------------------- Brillo de controles guiados

    private static readonly Color ColorBrillo = new Color(1f, 0.85f, 0.2f, 1f);
    private const float EscalaBrilloBoton = 1.45f;
    private readonly List<KeyValuePair<RectTransform, Image>> brillos = new List<KeyValuePair<RectTransform, Image>>();
    private readonly List<RectTransform> objetivosBrillo = new List<RectTransform>();
    private RectTransform contenedorBrillos;
    private RectTransform anclaBrillos;

    // Halo pulsante solo detras de controles accionables, nunca de los circulos de PA.
    // El paso de PA conserva sus marcadores estaticos por la ruta de ActualizarMarcadores.
    private void ActualizarBrillos()
    {
        RectTransform ancla = null;
        float escala = EscalaBrilloBoton;
        objetivosBrillo.Clear();

        BattleManager batalla = BattleManager.Instance;
        if (batalla != null && (EsPasoActual(PasoSeleccionBallesta) || GuiandoSeleccionEspadaCorta))
        {
            // El halo va detras de toda la botonera (no dentro: el HUD cuenta sus hijos).
            RectTransform boton = GuiandoSeleccionEspadaCorta
                ? BuscarBotonHabilidad<AtaqueEspadaCorta>()
                : BuscarBotonHabilidad<TiroBallestaDeMano>();
            escala = EscalaBrilloBoton;
            if (boton != null)
            {
                ancla = boton.parent as RectTransform;
                objetivosBrillo.Add(boton);
            }
        }
        else if (batalla != null && EsPasoActual(PasoSeleccionDistraer))
        {
            // Primero Distraer; una vez usado, Terminar turno.
            // Con Distraer elegido (eligiendo objetivo) el boton no brilla: brilla el ballestero.
            RectTransform boton = !PermiteTerminarTurno()
                ? (DistraerSeleccionado() ? null : BuscarBotonHabilidad<Distraer>())
                : (PermiteTerminarTurno() && batalla.UIGOPasarTurno != null ? batalla.UIGOPasarTurno.transform as RectTransform : null);
            escala = EscalaBrilloBoton;
            if (boton != null)
            {
                ancla = boton.parent == null ? null : (distraerUsado ? boton : boton.parent as RectTransform);
                objetivosBrillo.Add(boton);
            }
        }

        if (ancla == null || ancla.parent == null || ancla != anclaBrillos)
        {
            if (contenedorBrillos != null)
            {
                Destroy(contenedorBrillos.gameObject);
                contenedorBrillos = null;
            }
            brillos.Clear();
            anclaBrillos = null;
            if (ancla == null || ancla.parent == null)
            {
                return;
            }
        }

        if (contenedorBrillos == null)
        {
            GameObject cont = new GameObject("BrilloTutorial (script)", typeof(RectTransform), typeof(LayoutElement));
            cont.GetComponent<LayoutElement>().ignoreLayout = true;
            contenedorBrillos = cont.GetComponent<RectTransform>();
            contenedorBrillos.SetParent(ancla.parent, false);
            anclaBrillos = ancla;
        }

        int indiceAncla = ancla.GetSiblingIndex();
        if (contenedorBrillos.GetSiblingIndex() != indiceAncla - 1)
        {
            contenedorBrillos.SetSiblingIndex(contenedorBrillos.GetSiblingIndex() < indiceAncla ? indiceAncla - 1 : indiceAncla);
        }

        for (int i = 0; i < objetivosBrillo.Count; i++)
        {
            if (TieneBrillo(objetivosBrillo[i])) continue;

            GameObject go = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.GetComponent<RectTransform>().SetParent(contenedorBrillos, false);
            Image brillo = go.GetComponent<Image>();
            brillo.sprite = ObtenerSpriteHalo();
            brillo.raycastTarget = false;
            brillos.Add(new KeyValuePair<RectTransform, Image>(objetivosBrillo[i], brillo));
        }

        float pulso = 0.45f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
        for (int i = brillos.Count - 1; i >= 0; i--)
        {
            RectTransform objetivo = brillos[i].Key;
            Image brillo = brillos[i].Value;
            if (objetivo == null || brillo == null)
            {
                if (brillo != null) Destroy(brillo.gameObject);
                brillos.RemoveAt(i);
                continue;
            }

            bool visible = objetivo.gameObject.activeInHierarchy;
            if (brillo.gameObject.activeSelf != visible) brillo.gameObject.SetActive(visible);
            if (!visible) continue;

            RectTransform rt = brillo.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            float relacionEscala = objetivo.lossyScale.x / Mathf.Max(0.0001f, contenedorBrillos.lossyScale.x);
            rt.sizeDelta = objetivo.rect.size * relacionEscala * escala;
            rt.position = objetivo.TransformPoint(objetivo.rect.center);
            Color c = ColorBrillo;
            c.a = pulso;
            brillo.color = c;
        }
    }

    // Contorno amarillo pulsante sobre la unidad objetivo (Paso4: el perro). Se usan
    // componentes Outline sobre su imagen para no tocar la jerarquia de la unidad
    // (Unidad accede a sus hijos por indice).
    private Image imagenUnidadBrillo;
    private readonly List<Outline> contornosUnidad = new List<Outline>();

    private void ActualizarBrilloUnidad(Unidad objetivo)
    {
        Image imagen = objetivo != null ? objetivo.uImage : null;
        if (imagen != imagenUnidadBrillo)
        {
            for (int i = 0; i < contornosUnidad.Count; i++)
            {
                if (contornosUnidad[i] != null) Destroy(contornosUnidad[i]);
            }
            contornosUnidad.Clear();
            imagenUnidadBrillo = imagen;

            if (imagen != null)
            {
                float ancho = Mathf.Max(1f, imagen.rectTransform.rect.width);
                // Leve: un solo contorno fino.
                contornosUnidad.Add(CrearContorno(imagen, ancho * 0.008f));
            }
        }

        if (imagen == null)
        {
            return;
        }

        float pulso = 0.25f + 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
        for (int i = 0; i < contornosUnidad.Count; i++)
        {
            if (contornosUnidad[i] == null) continue;
            Color c = ColorBrillo;
            c.a = pulso;
            contornosUnidad[i].effectColor = c;
        }
    }

    private static Outline CrearContorno(Image imagen, float distancia)
    {
        Outline contorno = imagen.gameObject.AddComponent<Outline>();
        contorno.effectDistance = new Vector2(distancia, distancia);
        contorno.useGraphicAlpha = true;
        return contorno;
    }

    private static Sprite spriteHalo;

    // Circulo blanco con borde difuso, generado una vez (se tiñe con el color de la Image).
    private static Sprite ObtenerSpriteHalo()
    {
        if (spriteHalo != null)
        {
            return spriteHalo;
        }

        const int lado = 64;
        Texture2D textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        float radio = lado * 0.5f;
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radio, radio)) / radio;
                float a = Mathf.Clamp01(1f - d);
                textura.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
            }
        }
        textura.Apply();
        spriteHalo = Sprite.Create(textura, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f));
        return spriteHalo;
    }

    private bool TieneBrillo(RectTransform circulo)
    {
        for (int i = 0; i < brillos.Count; i++)
        {
            if (brillos[i].Key == circulo) return true;
        }
        return false;
    }

    private void AlUsarHabilidad(object sender, System.EventArgs e)
    {
        if (EsPasoActual(PasoSeleccionDistraer) && sender is Distraer)
        {
            distraerUsado = true;
        }
        else if (GuiandoEspadaCorta && sender is AtaqueEspadaCorta espada)
        {
            // El evento llega después de descontar los PA. El segundo corte usa el esfuerzo real.
            if (!remateEspadaCorta && espada.tieneAPSuficientes(out int esfuerzo) && esfuerzo == 1
                && BattleManager.Instance.ladoA.unidadesLado.Exists(u => u != null && u.HP_actual > 0f
                    && u.uNombre == "Rufián con Ballesta" && u.gameObject.activeInHierarchy))
            {
                remateEspadaCorta = true;
                faseEspadaCorta = FaseEspadaCorta.ElegirHabilidad;
                MostrarPanelIdioma(pasosCombate[pasoActual]);
                return;
            }
            faseEspadaCorta = FaseEspadaCorta.AtaqueResuelto;
            SiguientePasoCombate();
        }
    }

    private void ActualizarFaseEspadaCorta()
    {
        BattleManager batalla = BattleManager.Instance;
        if (!GuiandoEspadaCorta || batalla == null || batalla.bOcupado)
            return;

        FaseEspadaCorta fase = FaseEspadaCorta.ElegirHabilidad;
        if (batalla.SeleccionandoObjetivo && batalla.HabilidadActiva is AtaqueEspadaCorta)
        {
            fase = BuscarObjetivoSeleccionado(batalla) != null
                ? FaseEspadaCorta.ElegirBallestero
                : FaseEspadaCorta.BallesteroFueraDeAlcance;
        }

        if (fase != faseEspadaCorta)
        {
            faseEspadaCorta = fase;
            MostrarPanelIdioma(pasosCombate[pasoActual]);
        }
    }

    /// <summary>
    /// Llama este método cuando se dispare el primer combate.
    /// </summary>
    public void IniciarPrimerCombate()
    {
        ReactivarTutorialSiHaceFalta();

        if (primerCombateProcesado) return;
        primerCombateProcesado = true;

        if (tutorialManager != null && tutorialManager.tutorialActivo)
        {
            IniciarCombateDesdePaso(0);
        }
    }

    public void IniciarCombateDesdePaso(int paso, bool forzarInicio = false)
    {
        ReactivarTutorialSiHaceFalta();

        if (!forzarInicio && tutorialManager != null && !tutorialManager.tutorialActivo) return;
        if (!TienePasosCombate()) return;

        AplicarPasoTutorial(paso);
        ReforzarPasoTutorialSiguienteFrame();
    }

    public void IniciarCombateDesdePasoNombre(string nombrePaso, int pasoFallback, bool forzarInicio = false)
    {
        int paso = ObtenerIndicePasoPorNombre(nombrePaso);
        IniciarCombateDesdePaso(paso >= 0 ? paso : pasoFallback, forzarInicio);
    }

    public void SiguientePasoCombate()
    {
        if (!tutorialCombateActivo || !TienePasosCombate()) return;
        if (!IndicePasoValido(pasoActual)) return;

        if (GuiandoEspadaCorta)
        {
            if (faseEspadaCorta == FaseEspadaCorta.BallesteroFueraDeAlcance)
            {
                BattleManager batalla = BattleManager.Instance;
                if (batalla != null)
                {
                    batalla.LimpiarSeleccionHabilidadActual();
                    batalla.scUIBotonesHab?.UIDesactivarHabilidades();
                    batalla.scUIContadorAP?.ResetearCirculos();
                }
            }
            else if (faseEspadaCorta != FaseEspadaCorta.AtaqueResuelto)
            {
                return;
            }
        }

        bool comprobarVictoria = EsPasoActual(PasoCierre) && faseEspadaCorta == FaseEspadaCorta.AtaqueResuelto;
        SetPasoActivo(pasoActual, false);
        pasoActual++;

        if (pasoActual < pasosCombate.Length)
        {
            MostrarPaso(pasoActual);
            if (comprobarVictoria)
                BattleManager.Instance?.ChequearFinBatalla();
        }
        else
        {
            FinalizarTutorialCombate();
        }
    }

    public void PasoAnteriorCombate()
    {
        if (EsPasoSeleccionBallesta()) return;
        if (!tutorialCombateActivo || !TienePasosCombate()) return;
        if (pasoActual <= 0)
        {
            pasoActual = 0;
            MostrarPaso(pasoActual);
            return;
        }

        SetPasoActivo(pasoActual, false);

        pasoActual--;
        MostrarPaso(pasoActual);
    }

    public void omitirTutorialCombate()
    {
        if (EsPasoSeleccionBallesta()) return;

        FinalizarTutorialCombate();
    }

    private void FinalizarTutorialCombate()
    {
        bool comprobarVictoria = EsPasoActual(PasoCierre) && faseEspadaCorta == FaseEspadaCorta.AtaqueResuelto;
        tutorialCombateActivo = false;
        pasoActual = -1;
        OcultarTodosLosPasos();
        ActualizarBloqueoUI(false);

        gameObject.SetActive(false);
        if (comprobarVictoria)
            BattleManager.Instance?.ChequearFinBatalla();
    }

    private void MostrarPaso(int index)
    {
        if (!TienePasosCombate()) return;
        if (!IndicePasoValido(index)) return;

        for (int i = 0; i < pasosCombate.Length; i++)
        {
            if (pasosCombate[i] == null) continue;
            pasosCombate[i].SetActive(i == index);
        }

        GameObject tutoActual = pasosCombate[index];
        if (tutoActual == null) return;

        if (tutoActual.name == PasoFrenteAliado)
        {
            remateEspadaCorta = false;
            faseEspadaCorta = FaseEspadaCorta.ElegirHabilidad;
        }
        else if (tutoActual.name == PasoSeleccionDistraer)
        {
            distraerUsado = false;
        }

        PrepararFlechasDelPaso(tutoActual.transform);
        MostrarPanelIdioma(tutoActual);
    }

    public int ObtenerPasoActual()
    {
        return pasoActual;
    }

    public bool EsPasoSeleccionBallesta()
    {
        return EsPasoActual(PasoSeleccionBallesta);
    }

    public bool EsPasoAtaqueBallesta()
    {
        return EsPasoActual(PasoAtaqueBallesta);
    }

    public bool EsPasoMovimiento()
    {
        return EsPasoActual(PasoMovimiento);
    }

    public bool EstaAntesDelPasoMovimiento()
    {
        return EstaAntesDelPaso(PasoMovimiento);
    }

    public bool EstaAntesDelPasoAtaqueBallesta()
    {
        return EstaAntesDelPaso(PasoAtaqueBallesta);
    }

    public bool EsPasoFinTurno()
    {
        return EsPasoActual(PasoSeleccionDistraer);
    }

    public bool EsPasoNuevaRonda()
    {
        return EsPasoActual(PasoNuevaRonda);
    }

    // ---------------------------------------------------------------- Reglas por paso

    internal bool GuiandoEspadaCorta => EsPasoActual(PasoFrenteAliado);
    internal bool GuiandoRemate => GuiandoEspadaCorta && remateEspadaCorta;
    private bool GuiandoSeleccionEspadaCorta => GuiandoEspadaCorta && faseEspadaCorta == FaseEspadaCorta.ElegirHabilidad;

    internal bool EsperandoCierreEspadaCorta =>
        (GuiandoEspadaCorta && (faseEspadaCorta == FaseEspadaCorta.ElegirBallestero
            || BattleManager.Instance?.HabilidadActiva is AtaqueEspadaCorta))
        || (EsPasoActual(PasoCierre) && faseEspadaCorta == FaseEspadaCorta.AtaqueResuelto);

    private bool HayPasoGuiado()
    {
        return tutorialCombateActivo
            && IndicePasoValido(pasoActual)
            && pasosCombate[pasoActual] != null
            && !EsPasoActual(PasoJuegoLibre);
    }

    /// <summary>Que habilidad del jugador se puede elegir (clic o hotkey) en el paso actual.</summary>
    public bool PermiteHabilidadEnPasoActual(Habilidad habilidad)
    {
        if (!HayPasoGuiado())
        {
            return true;
        }

        if (EsPasoActual(PasoSeleccionBallesta) || EsPasoActual(PasoAtaqueBallesta))
        {
            return habilidad is TiroBallestaDeMano;
        }

        if (EsPasoActual(PasoSeleccionDistraer))
        {
            return habilidad is Distraer && !distraerUsado;
        }

        return GuiandoEspadaCorta && habilidad is AtaqueEspadaCorta && BattleManager.Instance?.bOcupado == false;
    }

    /// <summary>Si un clic en esta casilla (moverse o cancelar con el campo) se procesa.</summary>
    public bool PermiteClickCasilla(Casilla casilla)
    {
        if (!HayPasoGuiado())
        {
            return true;
        }

        if (!EsPasoActual(PasoMovimiento) || casilla == null)
        {
            return false;
        }

        BattleManager batalla = BattleManager.Instance;
        bool casillaPropia = batalla == null
            || batalla.ladoB == null
            || batalla.ladoB.casillasLado == null
            || batalla.ladoB.casillasLado.Contains(casilla);
        return casillaPropia && casilla.posX == CasillaMovimientoX && casilla.posY == CasillaMovimientoY;
    }

    /// <summary>El boton Terminar turno solo funciona cuando el paso lo pide.</summary>
    public bool PermiteTerminarTurno()
    {
        if (!HayPasoGuiado())
        {
            return true;
        }

        return EsPasoActual(PasoSeleccionDistraer) && (distraerUsado || UnidadActivaSinAP());
    }

    private static bool UnidadActivaSinAP()
    {
        Unidad activa = BattleManager.Instance != null ? BattleManager.Instance.unidadActiva : null;
        return activa != null && activa.ObtenerAPActual() < 1f;
    }

    // ---------------------------------------------------------------- Bloqueo de UI

    private void ApagarBloqueadoresDeEscena()
    {
        if (bloqueadoresEscenaApagados || !TienePasosCombate())
        {
            return;
        }

        bloqueadoresEscenaApagados = true;
        for (int i = 0; i < pasosCombate.Length; i++)
        {
            if (pasosCombate[i] == null) continue;

            foreach (Transform hijo in pasosCombate[i].GetComponentsInChildren<Transform>(true))
            {
                if (hijo.name.StartsWith(PrefijoBloqueadorEscena))
                {
                    hijo.gameObject.SetActive(false);
                }
                else if (hijo.name.StartsWith(PrefijoFlecha))
                {
                    foreach (Graphic grafico in hijo.GetComponentsInChildren<Graphic>(true))
                    {
                        grafico.raycastTarget = false;
                    }
                }
            }
        }
    }

    private void ActualizarBloqueoUI(bool activo)
    {
        if (!activo)
        {
            if (bloqueoUI != null && bloqueoUI.gameObject.activeSelf)
            {
                bloqueoUI.gameObject.SetActive(false);
            }
            return;
        }

        AsegurarBloqueoUI();
        if (!bloqueoUI.gameObject.activeSelf)
        {
            bloqueoUI.gameObject.SetActive(true);
        }

        // Detras de los paneles de paso, delante del resto de la UI de batalla.
        if (bloqueoUI.GetSiblingIndex() != 0)
        {
            bloqueoUI.SetAsFirstSibling();
        }

        huecosBloqueo.Clear();
        CalcularHuecosDelPaso(huecosBloqueo);
        filtroBloqueo.EstablecerHuecos(huecosBloqueo);
    }

    private void AsegurarBloqueoUI()
    {
        if (bloqueoUI != null)
        {
            return;
        }

        GameObject go = new GameObject("BloqueoTutorialCombate (script)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bloqueoUI = go.GetComponent<RectTransform>();
        bloqueoUI.SetParent(transform, false);
        bloqueoUI.anchorMin = Vector2.zero;
        bloqueoUI.anchorMax = Vector2.one;
        bloqueoUI.pivot = new Vector2(0.5f, 0.5f);
        // Margen generoso: el lienzo puede ser mas ancho/alto que 1920x1080 (ultrawide, 16:10).
        bloqueoUI.offsetMin = new Vector2(-4000f, -4000f);
        bloqueoUI.offsetMax = new Vector2(4000f, 4000f);

        Image imagen = go.GetComponent<Image>();
        imagen.color = new Color(0f, 0f, 0f, 0f);
        imagen.raycastTarget = true;

        filtroBloqueo = go.AddComponent<TutorialCombateBloqueoRaycast>();
        bloqueoUI.SetAsFirstSibling();
    }

    internal bool PermiteApuntarObjetivo => !HayPasoGuiado()
        || EsPasoActual(PasoAtaqueBallesta)
        || (GuiandoEspadaCorta && faseEspadaCorta == FaseEspadaCorta.ElegirBallestero)
        || (EsPasoActual(PasoSeleccionDistraer) && !distraerUsado);

    private void CalcularHuecosDelPaso(List<Rect> huecos)
    {
        BattleManager batalla = BattleManager.Instance;
        if (batalla == null)
        {
            return;
        }

        if (EsPasoActual(PasoSeleccionBallesta))
        {
            AgregarHueco(huecos, BuscarBotonHabilidad<TiroBallestaDeMano>());
        }
        else if (GuiandoEspadaCorta)
        {
            AgregarHueco(huecos, BuscarBotonHabilidad<AtaqueEspadaCorta>());
        }
        else if (EsPasoActual(PasoMovimiento))
        {
            Rect? casilla = RectCasillaMovimiento(batalla);
            if (casilla.HasValue)
            {
                huecos.Add(casilla.Value);
            }
        }
        else if (EsPasoActual(PasoSeleccionDistraer))
        {
            if (!distraerUsado)
            {
                AgregarHueco(huecos, BuscarBotonHabilidad<Distraer>());
            }

            if (PermiteTerminarTurno())
            {
                AgregarHueco(huecos, batalla.UIGOPasarTurno != null ? batalla.UIGOPasarTurno.transform as RectTransform : null);
            }
        }

        if (PermiteApuntarObjetivo) AgregarHuecosObjetivos(huecos, batalla);
    }

    private void AgregarHuecosObjetivos(List<Rect> huecos, BattleManager batalla)
    {
        if (!batalla.SeleccionandoObjetivo || batalla.lUnidadesPosiblesHabilidadActiva == null)
        {
            return;
        }

        foreach (Unidad unidad in batalla.lUnidadesPosiblesHabilidadActiva)
        {
            if (unidad != null && unidad.uImage != null && unidad.uImage.gameObject.activeInHierarchy)
            {
                AgregarHueco(huecos, unidad.uImage.rectTransform);
            }
        }
    }

    private void AgregarHueco(List<Rect> huecos, RectTransform rect)
    {
        if (TryObtenerRectPantalla(rect, out Rect pantalla))
        {
            huecos.Add(pantalla);
        }
    }

    // ---------------------------------------------------------------- Flechas

    private void PrepararFlechasDelPaso(Transform paso)
    {
        if (GuiandoEspadaCorta && paso.Find("FLECHA (1)") == null)
        {
            int indice = ObtenerIndicePasoPorNombre(PasoSeleccionBallesta);
            if (indice >= 0 && pasosCombate[indice].transform.Find("FLECHA (1)") is Transform modelo)
            {
                Transform flecha = Instantiate(modelo, paso, false);
                flecha.name = modelo.name;
                foreach (Graphic grafico in flecha.GetComponentsInChildren<Graphic>(true))
                    grafico.raycastTarget = false;
            }
        }

        for (int i = 0; i < paso.childCount; i++)
        {
            Transform hijo = paso.GetChild(i);
            if (!hijo.name.StartsWith(PrefijoFlecha))
            {
                continue;
            }

            // La imagen animada vuelve al centro de la flecha para que la punta caiga en el objetivo.
            RectTransform imagen = hijo.Find("flechaimagen") as RectTransform;
            if (imagen != null)
            {
                imagen.anchoredPosition = Vector2.zero;
            }
        }

        ActualizarFlechas();
    }

    private void ActualizarFlechas()
    {
        Transform paso = pasosCombate[pasoActual].transform;
        BattleManager batalla = BattleManager.Instance;
        if (batalla == null)
        {
            return;
        }

        switch (paso.name)
        {
            case PasoOrdenTurno:
                // El orden de turno usa el globo que se coloca fuera del HUD.
                UbicarFlecha(paso, "FLECHA", null, ApuntaIzquierda, 0.5f);
                break;
            case PasoPuntosAccion:
                Rect? circulos = RectDe(batalla.scUIContadorAP != null ? batalla.scUIContadorAP.transform as RectTransform : null);
                UbicarFlecha(paso, "FLECHA", circulos, ApuntaAbajo, 0.5f);
                UbicarFlecha(paso, "FLECHA (1)", null, ApuntaAbajo, 0.5f);
                break;
            case PasoSeleccionBallesta:
                UbicarFlecha(paso, "FLECHA (1)", RectDe(BuscarBotonHabilidad<TiroBallestaDeMano>()), ApuntaAbajo, 0.5f);
                break;
            case PasoFrenteAliado:
                if (GuiandoSeleccionEspadaCorta)
                {
                    UbicarFlecha(paso, "FLECHA (1)", RectDe(BuscarBotonHabilidad<AtaqueEspadaCorta>()), ApuntaAbajo, 0.5f);
                }
                else
                {
                    Unidad ballestero = faseEspadaCorta == FaseEspadaCorta.ElegirBallestero && !batalla.bOcupado
                        ? BuscarObjetivoSeleccionado(batalla)
                        : null;
                    UbicarFlecha(paso, "FLECHA (1)", RectCuerpoUnidad(ballestero), ApuntaDerecha, 0.45f);
                }
                break;
            case PasoAtaqueBallesta:
                Unidad objetivo = BuscarObjetivoBallesta(batalla);
                UbicarFlecha(paso, "FLECHA (1)", RectCuerpoUnidad(objetivo), ApuntaDerecha, 0.45f);
                break;
            case PasoMovimiento:
                UbicarFlecha(paso, "FLECHA", RectCasillaMovimiento(batalla), ApuntaAbajo, 0.5f);
                break;
            case PasoSeleccionDistraer:
                // Tres momentos: boton Distraer -> (elegido) ballestero -> (usado) Terminar turno.
                if (PermiteTerminarTurno())
                {
                    UbicarFlecha(paso, "FLECHA (1)", null, ApuntaAbajo, 0.5f);
                }
                else if (DistraerSeleccionado())
                {
                    UbicarFlecha(paso, "FLECHA (1)", RectCuerpoUnidad(BuscarObjetivoSeleccionado(batalla)), ApuntaDerecha, 0.45f);
                }
                else
                {
                    UbicarFlecha(paso, "FLECHA (1)", RectDe(BuscarBotonHabilidad<Distraer>()), ApuntaAbajo, 0.5f);
                }
                UbicarFlecha(paso, "FLECHA (2)", PermiteTerminarTurno() ? RectDe(batalla.UIGOPasarTurno != null ? batalla.UIGOPasarTurno.transform as RectTransform : null) : null, ApuntaAbajo, 0.5f);
                break;
            case PasoRefuerzos:
                UbicarFlecha(paso, "FLECHA", RectContenidoVisible(batalla.goRefuerzos != null ? batalla.goRefuerzos.transform as RectTransform : null), ApuntaArriba, 0.5f);
                break;
        }
    }

    private RectTransform marcoPA;

    // Deja la punta de la flecha pegada al borde del objetivo; sin objetivo la flecha se oculta.
    private void UbicarFlecha(Transform paso, string nombre, Rect? objetivo, float angulo, float fraccion)
    {
        RectTransform flecha = paso.Find(nombre) as RectTransform;
        if (flecha == null)
        {
            return;
        }

        bool visible = objetivo.HasValue;
        if (paso.name == PasoPuntosAccion && nombre == "FLECHA" && marcoPA)
            marcoPA.gameObject.SetActive(visible);
        if (flecha.gameObject.activeSelf != visible)
        {
            flecha.gameObject.SetActive(visible);
        }

        if (!visible)
        {
            return;
        }

        Rect r = objetivo.Value;
        if (paso.name == PasoPuntosAccion)
        {
            Rect? esferas = null;
            foreach (var esfera in objetivosBrillo)
            {
                if (!TryObtenerRectPantalla(esfera, out Rect a)) continue;
                Rect u = esferas ?? a;
                esferas = Rect.MinMaxRect(Mathf.Min(u.xMin,a.xMin),Mathf.Min(u.yMin,a.yMin),
                    Mathf.Max(u.xMax,a.xMax),Mathf.Max(u.yMax,a.yMax));
            }
            r = esferas ?? r;
            if (!marcoPA)
            {
                marcoPA = (RectTransform)new GameObject("Foco PA",typeof(RectTransform),typeof(RawImage)).transform;
                marcoPA.SetParent(paso,false);
            }
            SenalAscua.Marco(marcoPA,r,false);
            SenalAscua.Flecha(flecha,new Vector2(r.xMax+20*SenalAscua.Escala,r.center.y),180);
            return;
        }
        Vector2 punta;
        if (Mathf.Approximately(angulo, ApuntaAbajo))
        {
            punta = new Vector2(r.xMin + r.width * fraccion, r.yMax);
        }
        else if (Mathf.Approximately(angulo, ApuntaArriba))
        {
            punta = new Vector2(r.xMin + r.width * fraccion, r.yMin);
        }
        else if (Mathf.Approximately(angulo, ApuntaIzquierda))
        {
            punta = new Vector2(r.xMax, r.yMin + r.height * fraccion);
        }
        else
        {
            punta = new Vector2(r.xMin, r.yMin + r.height * fraccion);
        }

        if (paso.TryGetComponent<TutorialAscua>(out _))
        {
            // Un borde sobre la habilidad deja libres los PA inmediatamente encima.
            if (r.center.y < Screen.height*.12f && paso.name != PasoPuntosAccion)
            {
                SenalAscua.Marco(flecha,r,false);
                return;
            }
            SenalAscua.Flecha(flecha,punta,angulo);
            return;
        }
        Vector3 escala = flecha.localScale;
        flecha.localScale = new Vector3(Mathf.Abs(escala.x), Mathf.Abs(escala.y), Mathf.Abs(escala.z));
        flecha.localRotation = Quaternion.Euler(0f, 0f, angulo);

        Canvas canvas = flecha.GetComponentInParent<Canvas>();
        Camera camara = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        RectTransform padre = flecha.parent as RectTransform;
        if (padre == null
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(padre, punta, camara, out Vector2 puntaLocal))
        {
            return;
        }

        // Largo de la flecha en unidades del padre (la imagen apunta a lo largo de su ancho).
        float medioLargo = flecha.rect.width * Mathf.Abs(flecha.localScale.x) * 0.5f;
        float separacion = SeparacionFlecha / Mathf.Max(0.0001f, padre.lossyScale.x);
        float rad = angulo * Mathf.Deg2Rad;
        Vector2 direccion = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 centroLocal = puntaLocal - direccion * (medioLargo + separacion);

        Vector3 local = flecha.localPosition;
        flecha.localPosition = new Vector3(centroLocal.x, centroLocal.y, local.z);
    }

    private bool DistraerSeleccionado()
    {
        BattleManager batalla = BattleManager.Instance;
        return EsPasoActual(PasoSeleccionDistraer)
            && !distraerUsado
            && batalla != null
            && batalla.SeleccionandoObjetivo
            && batalla.HabilidadActiva is Distraer;
    }

    private Unidad ObtenerUnidadConBrillo()
    {
        BattleManager batalla = BattleManager.Instance;
        if (batalla == null)
        {
            return null;
        }

        if (EsPasoActual(PasoAtaqueBallesta))
        {
            return BuscarObjetivoBallesta(batalla);
        }

        return DistraerSeleccionado() || (GuiandoEspadaCorta && faseEspadaCorta == FaseEspadaCorta.ElegirBallestero && !batalla.bOcupado)
            ? BuscarObjetivoSeleccionado(batalla) : null;
    }

    private static Unidad BuscarObjetivoSeleccionado(BattleManager batalla)
    {
        if (batalla == null || !batalla.SeleccionandoObjetivo || batalla.lUnidadesPosiblesHabilidadActiva == null)
        {
            return null;
        }

        foreach (Unidad unidad in batalla.lUnidadesPosiblesHabilidadActiva)
        {
            if (unidad != null && unidad.gameObject.activeInHierarchy)
            {
                return unidad;
            }
        }

        return null;
    }

    private static Unidad BuscarObjetivoBallesta(BattleManager batalla)
    {
        if (batalla.ladoA == null || batalla.ladoA.unidadesLado == null)
        {
            return null;
        }

        // Este paso señala al perro. Cuando cae, desaparecen sus indicadores.
        foreach (Unidad unidad in batalla.ladoA.unidadesLado)
        {
            if (unidad != null && unidad.HP_actual > 0f && unidad.gameObject.activeInHierarchy &&
                unidad.uNombre == "Perro Adiestrado")
            {
                return unidad;
            }
        }

        return null;
    }

    // La imagen de la unidad tiene mucho margen transparente a los costados: el ancho se toma
    // de su barra de vida (que se dibuja sobre el cuerpo) y el alto de la imagen.
    private Rect? RectCuerpoUnidad(Unidad unidad)
    {
        if (unidad == null || unidad.uImage == null || !TryObtenerRectPantalla(unidad.uImage.rectTransform, out Rect imagen))
        {
            return null;
        }

        UnidadCanvas visual = unidad.ObtenerUnidadCanvas();
        if (visual != null && visual.barraVida != null && TryObtenerRectPantalla(visual.barraVida, out Rect barra)
            && barra.xMin >= imagen.xMin - 1f && barra.xMax <= imagen.xMax + 1f)
        {
            return Rect.MinMaxRect(barra.xMin, imagen.yMin, barra.xMax, imagen.yMax);
        }

        float margen = imagen.width * 0.25f;
        return Rect.MinMaxRect(imagen.xMin + margen, imagen.yMin, imagen.xMax - margen, imagen.yMax);
    }

    private Rect? RectCasillaMovimiento(BattleManager batalla)
        => RectCasillaPantalla(BuscarCasillaMovimiento(batalla), Camera.main);

    private static Rect? RectCasillaPantalla(Casilla casilla, Camera camara)
    {
        if (casilla == null || camara == null)
            return null;

        if (!ObtenerPlanoCasilla(casilla, out Transform caja, out Bounds local))
            return null;

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 8; i++)
        {
            Vector3 esquina = new Vector3(
                (i & 1) == 0 ? local.min.x : local.max.x,
                (i & 2) == 0 ? local.min.y : local.max.y,
                (i & 4) == 0 ? local.min.z : local.max.z);
            Vector3 punto = camara.WorldToScreenPoint(caja.TransformPoint(esquina));
            if (punto.z <= 0f) return null;
            min = Vector2.Min(min, punto);
            max = Vector2.Max(max, punto);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    internal static bool ObtenerPlanoCasilla(Casilla casilla, out Transform plano, out Bounds local)
    {
        plano = casilla.transform;
        var borde = BuscarMeshBordeCasilla(casilla);
        if (borde != null && borde.sharedMesh != null)
        {
            plano = borde.transform;
            local = borde.sharedMesh.bounds;
            return true;
        }

        if (casilla.TryGetComponent<BoxCollider>(out var box))
        {
            local = new Bounds(box.center, box.size);
            return true;
        }

        local = default;
        return false;
    }

    private static Rect? RectGrillaEnPantalla(LadoManager lado, Camera camara)
    {
        if (lado == null || lado.casillasLado == null)
            return null;

        Rect? grilla = null;
        foreach (Casilla casilla in lado.casillasLado)
        {
            if (casilla == null || !casilla.gameObject.activeInHierarchy)
                continue;

            Rect? visible = RectCasillaPantalla(casilla, camara);
            if (!visible.HasValue)
                continue;

            Rect borde = visible.Value;
            if (grilla is Rect anterior)
                borde = Rect.MinMaxRect(Mathf.Min(anterior.xMin, borde.xMin), Mathf.Min(anterior.yMin, borde.yMin),
                    Mathf.Max(anterior.xMax, borde.xMax), Mathf.Max(anterior.yMax, borde.yMax));

            grilla = borde;
        }
        return grilla;
    }

    private void ActualizarMarcadores(RectTransform panel)
    {
        BattleManager batalla = BattleManager.Instance;
        string paso = panel != null ? panel.name : null;
        if (paso != PasoIntro || batalla == null)
            brilloGrillas?.Ocultar();

        if (batalla == null || !(paso is PasoIntro or PasoOrdenTurno or PasoSeleccionBallesta
            or PasoAtaqueBallesta or PasoMovimiento or PasoSeleccionDistraer or PasoRefuerzos))
        {
            marcadores?.Ocultar();
            return;
        }

        if (marcadores == null)
        {
            if (!(transform is RectTransform raiz) || !raiz.GetComponentInParent<Canvas>())
                return;

            marcadores = new MarcadoresTutorialCombate(raiz);
        }

        zonasOcupadasPorUI.Clear();
        ProtegerZona(RectDe(panel));
        ProtegerZona(RectDe(batalla.scUIContadorAP?.transform as RectTransform));
        ProtegerZona(RectDe(batalla.scUIBotonesHab?.transform as RectTransform));
        ProtegerZona(RectDe(batalla.scUIInfoChar?.transform as RectTransform));
        ProtegerZona(RectDe(batalla.UIGOPasarTurno?.transform as RectTransform));
        ProtegerZona(RectDe(batalla.widgetClima?.rectTransform));
        ProtegerZona(RectDe(batalla.rondaText?.rectTransform));
        ProtegerZona(RectDe(marcadores.BarraValentia));
        ProtegerZona(RectDe(batalla.panelhabizquierda?.transform as RectTransform));
        ProtegerZona(RectDe(batalla.panelhabderecha?.transform as RectTransform));

        var barraTurno = batalla.scUIBarraOrdenTurno?.transform as RectTransform;
        Rect? ordenTurno = RectContenidoVisible(barraTurno);
        ProtegerZona(ordenTurno);
        foreach (Transform hijo in panel)
        {
            if (hijo.name.StartsWith(PrefijoFlecha, System.StringComparison.Ordinal))
                ProtegerZona(RectContenidoVisible(hijo as RectTransform));
        }
        if (batalla.lUnidadesTotal != null)
        {
            foreach (Unidad unidad in batalla.lUnidadesTotal)
            {
                ProtegerZona(RectCuerpoUnidad(unidad));
                if (unidad != null)
                    ProtegerZona(RectDe(unidad.ObtenerUnidadCanvas()?.barraVida));
            }
        }

        if (paso == PasoIntro)
        {
            Camera camara = Camera.main;
            brilloGrillas ??= new BrilloGrillasTutorial();
            brilloGrillas.Mostrar(batalla.ladoB, batalla.ladoA);
            marcadores.MostrarGrillas(RectGrillaEnPantalla(batalla.ladoB, camara),
                RectGrillaEnPantalla(batalla.ladoA, camara), zonasOcupadasPorUI);
        }
        else if (paso == PasoOrdenTurno)
        {
            marcadores.MostrarOrden(ordenTurno, zonasOcupadasPorUI);
            marcadores.MostrarBrilloOrden(barraTurno, ordenTurno);
        }
        else
        {
            var (texto, objetivo) = ObjetivoDelPaso(paso, batalla);
            marcadores.MostrarObjetivo(texto, objetivo, zonasOcupadasPorUI);
        }
    }

    private (string texto, Rect? objetivo) ObjetivoDelPaso(string paso, BattleManager batalla)
    {
        switch (paso)
        {
            case PasoPuntosAccion:
                return (BitacoraTextos.T("Puntos de acción", "Action points", "Pontos de ação", "行动点数"),
                    RectDe(batalla.scUIContadorAP?.transform as RectTransform));
            case PasoSeleccionBallesta:
                return (BitacoraTextos.T("Disparo de ballesta", "Hand Crossbow Shot", "Disparo de Besta", "手弩射击"),
                    RectDe(BuscarBotonHabilidad<TiroBallestaDeMano>()));
            case PasoAtaqueBallesta:
                return (BitacoraTextos.T("Objetivo", "Target", "Alvo", "目标"), RectCuerpoUnidad(BuscarObjetivoBallesta(batalla)));
            case PasoMovimiento:
                return (BitacoraTextos.T("Casilla de destino", "Destination tile", "Casa de destino", "目标格"),
                    RectCasillaMovimiento(batalla));
            case PasoSeleccionDistraer:
                if (PermiteTerminarTurno())
                    return (BitacoraTextos.T("Terminar turno", "End turn", "Encerrar turno", "结束回合"),
                        PermiteTerminarTurno() ? RectDe(batalla.UIGOPasarTurno?.transform as RectTransform) : null);
                if (DistraerSeleccionado())
                    return (BitacoraTextos.T("Objetivo", "Target", "Alvo", "目标"),
                        RectCuerpoUnidad(BuscarObjetivoSeleccionado(batalla)));
                return (BitacoraTextos.T("Distraer", "Distract", "Distrair", "分散注意"), RectDe(BuscarBotonHabilidad<Distraer>()));
            case PasoRefuerzos:
                return (BitacoraTextos.T("Refuerzos", "Reinforcements", "Reforços", "援军"),
                    RectContenidoVisible(batalla.goRefuerzos?.transform as RectTransform));
            default:
                return (string.Empty, null);
        }
    }

    private void ProtegerZona(Rect? rect)
    {
        if (rect is Rect zona)
            zonasOcupadasPorUI.Add(zona);
    }

    private static MeshFilter BuscarMeshBordeCasilla(Casilla casilla)
    {
        Transform grafico = casilla.transform.Find("GraficoBorde");
        Transform malla = grafico != null ? grafico.Find("default") : null;
        return malla != null ? malla.GetComponent<MeshFilter>() : null;
    }

    private Casilla BuscarCasillaMovimiento(BattleManager batalla)
    {
        if (batalla == null || batalla.ladoB == null || batalla.ladoB.casillasLado == null)
        {
            return null;
        }

        foreach (Casilla casilla in batalla.ladoB.casillasLado)
        {
            if (casilla != null && casilla.posX == CasillaMovimientoX && casilla.posY == CasillaMovimientoY)
            {
                return casilla;
            }
        }

        return null;
    }

    // ---------------------------------------------------------------- Brillo leve de la casilla (Paso6)

    private static readonly string[] BordesCasillaConBrillo = { "GraficoBorde", "GraficoBordeMover", "GraficoBordeMoverCostoso" };
    private readonly List<KeyValuePair<Renderer, Material>> materialesCasillaOriginales = new List<KeyValuePair<Renderer, Material>>();
    private readonly List<Material> materialesCasillaBrillo = new List<Material>();
    private Casilla casillaConBrillo;

    // Emision amarilla suave y pulsante en los bordes de la casilla a la que hay que moverse.
    // Usa una copia del material y al salir del paso deja el material original.
    private void ActualizarBrilloCasilla(Casilla casilla)
    {
        if (casilla != casillaConBrillo)
        {
            for (int i = 0; i < materialesCasillaOriginales.Count; i++)
            {
                if (materialesCasillaOriginales[i].Key != null)
                {
                    materialesCasillaOriginales[i].Key.sharedMaterial = materialesCasillaOriginales[i].Value;
                }
            }
            for (int i = 0; i < materialesCasillaBrillo.Count; i++)
            {
                if (materialesCasillaBrillo[i] != null) Destroy(materialesCasillaBrillo[i]);
            }
            materialesCasillaOriginales.Clear();
            materialesCasillaBrillo.Clear();
            casillaConBrillo = casilla;

            if (casilla != null)
            {
                for (int b = 0; b < BordesCasillaConBrillo.Length; b++)
                {
                    Transform borde = casilla.transform.Find(BordesCasillaConBrillo[b]);
                    if (borde == null) continue;
                    foreach (MeshRenderer renderer in borde.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (renderer.sharedMaterial == null) continue;
                        Material copia = new Material(renderer.sharedMaterial);
                        copia.EnableKeyword("_EMISSION");
                        materialesCasillaOriginales.Add(new KeyValuePair<Renderer, Material>(renderer, renderer.sharedMaterial));
                        materialesCasillaBrillo.Add(copia);
                        renderer.sharedMaterial = copia;
                    }
                }
            }
        }

        if (casilla == null)
        {
            return;
        }

        float intensidad = Mathf.Lerp(0.15f, 0.6f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
        Color emision = ColorBrillo.linear * Mathf.LinearToGammaSpace(intensidad);
        for (int i = 0; i < materialesCasillaBrillo.Count; i++)
        {
            if (materialesCasillaBrillo[i] != null && materialesCasillaBrillo[i].HasProperty("_EmissionColor"))
            {
                materialesCasillaBrillo[i].SetColor("_EmissionColor", emision);
            }
        }
    }

    // ---------------------------------------------------------------- Utilidades de pantalla

    private static RectTransform BuscarBotonHabilidad<T>() where T : Habilidad
    {
        BotonHabilidad[] botones = FindObjectsByType<BotonHabilidad>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < botones.Length; i++)
        {
            if (botones[i].HabilidadRepresentada is T)
            {
                return botones[i].transform as RectTransform;
            }
        }

        return null;
    }

    private Rect? RectDe(RectTransform rect)
    {
        return TryObtenerRectPantalla(rect, out Rect pantalla) ? pantalla : (Rect?)null;
    }

    // Une los graficos visibles del objetivo: algunos contenedores (barra de turnos, refuerzos)
    // miden mas o menos que lo que realmente se ve.
    private Rect? RectContenidoVisible(RectTransform raiz)
    {
        if (raiz == null || !raiz.gameObject.activeInHierarchy)
        {
            return null;
        }

        bool hay = false;
        Rect union = default;
        foreach (Graphic grafico in raiz.GetComponentsInChildren<Graphic>(false))
        {
            if (!grafico.enabled || grafico.color.a <= 0.01f) continue;
            if (!TryObtenerRectPantalla(grafico.rectTransform, out Rect r)) continue;

            union = hay ? Rect.MinMaxRect(Mathf.Min(union.xMin, r.xMin), Mathf.Min(union.yMin, r.yMin), Mathf.Max(union.xMax, r.xMax), Mathf.Max(union.yMax, r.yMax)) : r;
            hay = true;
        }

        return hay ? union : RectDe(raiz);
    }

    private bool TryObtenerRectPantalla(RectTransform rect, out Rect pantalla)
    {
        pantalla = default;
        if (rect == null || !rect.gameObject.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera camara = null;
        if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            camara = canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : Camera.main;
        }

        rect.GetWorldCorners(esquinas);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(camara, esquinas[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }

        if (max.x - min.x < 1f || max.y - min.y < 1f)
        {
            return false;
        }

        pantalla = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    // ---------------------------------------------------------------- Pasos

    private bool EsPasoActual(string nombrePaso)
    {
        return tutorialCombateActivo
            && IndicePasoValido(pasoActual)
            && pasosCombate[pasoActual] != null
            && pasosCombate[pasoActual].name == nombrePaso;
    }

    private bool EstaAntesDelPaso(string nombrePaso)
    {
        int indicePaso = ObtenerIndicePasoPorNombre(nombrePaso);
        return tutorialCombateActivo
            && IndicePasoValido(pasoActual)
            && indicePaso >= 0
            && pasoActual < indicePaso;
    }

    private bool TienePasosCombate()
    {
        return pasosCombate != null && pasosCombate.Length > 0;
    }

    // Panel del paso en pantalla, para que la ficha y la descripcion de habilidad no se le encimen.
    public RectTransform PanelPasoVisible =>
        tutorialCombateActivo && IndicePasoValido(pasoActual) && pasosCombate[pasoActual] != null
            ? pasosCombate[pasoActual].transform as RectTransform : null;

    private bool IndicePasoValido(int index)
    {
        return pasosCombate != null && index >= 0 && index < pasosCombate.Length;
    }

    private int ObtenerIndicePasoPorNombre(string nombrePaso)
    {
        if (!TienePasosCombate() || string.IsNullOrEmpty(nombrePaso))
        {
            return -1;
        }

        for (int i = 0; i < pasosCombate.Length; i++)
        {
            GameObject paso = pasosCombate[i];
            if (paso != null && paso.name == nombrePaso)
            {
                return i;
            }
        }

        return -1;
    }

    private void SetPasoActivo(int index, bool activo)
    {
        if (!IndicePasoValido(index)) return;
        if (pasosCombate[index] == null) return;
        pasosCombate[index].SetActive(activo);
    }

    private void OcultarTodosLosPasos()
    {
        if (!TienePasosCombate()) return;
        for (int i = 0; i < pasosCombate.Length; i++)
        {
            if (pasosCombate[i] == null) continue;
            pasosCombate[i].SetActive(false);
        }
    }

    private void ReactivarTutorialSiHaceFalta()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        ApagarBloqueadoresDeEscena();
    }

    private void AplicarPasoTutorial(int paso)
    {
        tutorialCombateActivo = true;
        pasoActual = Mathf.Clamp(paso, 0, pasosCombate.Length - 1);
        distraerUsado = false;
        OcultarTodosLosPasos();
        MostrarPaso(pasoActual);
    }

    private void ReforzarPasoTutorialSiguienteFrame()
    {
        if (coroutineForzarPaso != null)
        {
            StopCoroutine(coroutineForzarPaso);
        }

        coroutineForzarPaso = StartCoroutine(ReforzarPasoTutorialRutina());
    }

    private IEnumerator ReforzarPasoTutorialRutina()
    {
        yield return null;

        if (!tutorialCombateActivo || !IndicePasoValido(pasoActual))
        {
            coroutineForzarPaso = null;
            yield break;
        }

        SetPasoActivo(pasoActual, true);
        MostrarPanelIdioma(pasosCombate[pasoActual]);
        coroutineForzarPaso = null;
    }

    private void ActualizarIdiomaDelPanel(int idioma)
    {
        if (tutorialCombateActivo && IndicePasoValido(pasoActual))
            MostrarPanelIdioma(pasosCombate[pasoActual]);
    }

    private string ClaveDistraccion() => distraerUsado && BattleManager.Instance?.unidadActiva?.ObtenerEstaEscondido() > 0 ? "TerminarOculto" : PermiteTerminarTurno() ? "Terminar" : DistraerSeleccionado() ? "DistraerObjetivo" : "Paso7";

    private void MostrarPanelIdioma(GameObject paso)
    {
        if (paso == null) return;
        string clave = paso.name.Split(' ')[0];
        if (paso.name == PasoSeleccionDistraer) clave = ClaveDistraccion();
        if (paso.name == PasoFrenteAliado)
            clave = faseEspadaCorta switch
            {
                FaseEspadaCorta.BallesteroFueraDeAlcance => "EspadaLejos",
                _ when remateEspadaCorta => "EspadaEsfuerzo",
                FaseEspadaCorta.ElegirBallestero => "EspadaObjetivo",
                _ => "Paso9"
            };
        if (TutorialAscua.Leer(clave, out var ficha))
        {
            var vista = TutorialAscua.Instalar((RectTransform)paso.transform);
            bool manual = clave is "Paso0" or "Paso1" or "Paso2" or "Paso5" or "EspadaLejos" or "Paso10" or "Paso11" or "Paso12";
            vista.Mostrar(ficha,manual ? SiguientePasoCombate : null,breve:true,navegar:manual);
            vista.Ubicar(true,.73f);
            return;
        }

        int idioma = TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol;
        int childIdioma = idioma - TRADU.IdiomaEspanol;
        int indiceTexto = 0;
        Transform primero = null;
        Transform seleccionado = null;
        foreach (Transform hijo in paso.transform)
        {
            if (!hijo.name.Contains("TEXTO"))
                continue;

            if (primero == null)
                primero = hijo;
            bool activar = indiceTexto == childIdioma;
            hijo.gameObject.SetActive(activar);
            if (activar)
                seleccionado = hijo;
            indiceTexto++;
        }

        // Chino usa el hijo español traducido por TRADU. Los pasos sin texto no dibujan panel.
        if (seleccionado == null && primero != null)
        {
            seleccionado = primero;
            seleccionado.gameObject.SetActive(true);
        }

        if (seleccionado != null && (paso.name == PasoIntro || paso.name == PasoOrdenTurno || paso.name == PasoFrenteAliado))
        {
            foreach (Transform rotulo in seleccionado)
            {
                if (rotulo.name.StartsWith("txtBattleStart", System.StringComparison.Ordinal))
                    rotulo.gameObject.SetActive(false);
            }
        }

        string textoEspadaCorta = null;
        if (paso.name == PasoFrenteAliado)
        {
            Transform siguiente = paso.transform.Find("Siguiente");
            if (siguiente != null)
                siguiente.gameObject.SetActive(faseEspadaCorta == FaseEspadaCorta.BallesteroFueraDeAlcance);
            textoEspadaCorta = ObtenerTextoEspadaCorta();
        }

        int parrafosDeOrden = paso.name switch
        {
            PasoSeleccionBallesta or PasoAtaqueBallesta or PasoMovimiento or PasoSeleccionDistraer or PasoFrenteAliado => 1,
            PasoCierre => 2,
            "Paso12" => 1,
            _ => 0
        };
        PanelTutorialCombate.Mostrar(paso, seleccionado, parrafosDeOrden, paso.name == "Paso12" ? 1 : -1, textoEspadaCorta);
    }

    private string ObtenerTextoEspadaCorta()
    {
        switch (faseEspadaCorta)
        {
            case FaseEspadaCorta.ElegirBallestero:
                return BitacoraTextos.T(
                    "Fíjate en las casillas que marca la espada. Puedes alcanzar al ballestero porque, dentro de tu frente, no hay enemigos en las columnas más cercanas.\n\nSelecciona al <b>ballestero</b> para atacarlo.",
                    "Look at the tiles marked by your sword. You can reach the crossbowman because there are no enemies in the closer columns within your front.\n\nSelect the <b>crossbowman</b> to attack.",
                    "Veja as casas marcadas pela espada. Você alcança o besteiro porque, dentro da sua frente, não há inimigos nas colunas mais próximas.\n\nSelecione o <b>besteiro</b> para atacar.",
                    "看看短剑标出的格子。在你的正面范围内，较近的列没有敌人，所以你能攻击到弩手。\n\n选择<b>弩手</b>进行攻击。");
            case FaseEspadaCorta.BallesteroFueraDeAlcance:
                return BitacoraTextos.T(
                    "Las casillas marcadas muestran el alcance de la espada desde tu posición. El ballestero está fuera de alcance.\n\nContinúa para terminar el combate a tu manera.",
                    "The marked tiles show your sword’s reach from your position. The crossbowman is out of reach.\n\nContinue to finish the battle your way.",
                    "As casas marcadas mostram o alcance da espada a partir da sua posição. O besteiro está fora de alcance.\n\nContinue para terminar a batalha do seu jeito.",
                    "标出的格子显示了短剑从当前位置能攻击的范围。弩手在范围之外。\n\n继续，按自己的方式结束战斗。");
            default:
                return BitacoraTextos.T(
                    "Comienza una nueva ronda. Tu Acechador recuperó sus <b>PA</b>. Desde la <b>columna frontal</b>, un ataque cuerpo a cuerpo alcanza la primera columna enemiga ocupada dentro de tu frente, que incluye tu fila y las dos adyacentes.\n\nSelecciona <b>Espada Corta</b>.",
                    "A new round starts. Your Stalker has recovered their <b>AP</b>. From the <b>front column</b>, a melee attack reaches the first occupied enemy column within your front, which includes your row and the two adjacent rows.\n\nSelect <b>Short Sword</b>.",
                    "Uma nova rodada começa. Seu Espreitador recuperou seus <b>PA</b>. Da <b>coluna frontal</b>, um ataque corpo a corpo alcança a primeira coluna inimiga ocupada dentro da sua frente, que inclui sua fileira e as duas adjacentes.\n\nSelecione <b>Espada Curta</b>.",
                    "新一轮开始了。你的潜行者恢复了<b>行动点</b>。站在<b>前列</b>时，近战攻击可触及正面范围内最近的有敌人占据的一列。正面范围包括你所在的一行以及上下相邻的两行。\n\n选择<b>短剑</b>。");
        }
    }
}

// Bloquea los clics sobre la UI de batalla salvo dentro de los huecos (en pixeles de pantalla).
public class TutorialCombateBloqueoRaycast : MonoBehaviour, ICanvasRaycastFilter
{
    private readonly List<Rect> huecos = new List<Rect>();

    public void EstablecerHuecos(List<Rect> nuevosHuecos)
    {
        huecos.Clear();
        if (nuevosHuecos != null)
        {
            huecos.AddRange(nuevosHuecos);
        }
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        for (int i = 0; i < huecos.Count; i++)
        {
            if (huecos[i].Contains(screenPoint))
            {
                return false;
            }
        }

        return true;
    }
}
