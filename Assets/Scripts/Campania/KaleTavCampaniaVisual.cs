using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class KaleTavCampaniaVisual : MonoBehaviour
{
    readonly Dictionary<Nodo, KaleTavVFX> rituales = new Dictionary<Nodo, KaleTavVFX>();
    readonly List<Nodo> retirar = new List<Nodo>();
    readonly Dictionary<Nodo, KaleTavVFX> marcas = new Dictionary<Nodo, KaleTavVFX>();
    MapDecorator decorador;
    readonly List<LlamaDeAldea> llamas = new List<LlamaDeAldea>();
    AtributosZona zona;
    CampaignManager campaña;
    KaleTavFuerzaWidget widget;
    CanvasGroup borde;
    float brilloLlamas = -1f;
    float pulsoBorde;
    float siguienteRevision;

    internal static void Preparar(AtributosZona zona)
    {
        var campaña = CampaignManager.Instance;
        if (campaña == null || campaña.DebeUsarConfiguracionTutorial()) return;
        var contenedor = zona.pasovientoheladoContenedorGameObjects;
        if (!contenedor.TryGetComponent<KaleTavCampaniaVisual>(out var visual))
            visual = contenedor.AddComponent<KaleTavCampaniaVisual>();
        visual.zona = zona;
        visual.campaña = campaña;
        visual.decorador = zona.GetComponent<MapDecorator>();
        visual.SincronizarRituales();
        if (visual.widget == null) visual.widget = KaleTavFuerzaWidget.Crear(zona, campaña);
    }

    void OnEnable()
    {
        KaleTavRituales.AlAparecerRitual += AlAparecer;
        KaleTavRituales.AlCompletarRitual += AlCompletar;
        KaleTavRituales.AlInterrumpirRitual += AlInterrumpir;
        siguienteRevision = 0f;
        if (widget != null) widget.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        KaleTavRituales.AlAparecerRitual -= AlAparecer;
        KaleTavRituales.AlCompletarRitual -= AlCompletar;
        KaleTavRituales.AlInterrumpirRitual -= AlInterrumpir;
        if (widget != null) widget.gameObject.SetActive(false);
        if (borde != null) borde.alpha = 0f;
        pulsoBorde = 0f;
    }

    void OnDestroy()
    {
        if (widget != null) Destroy(widget.gameObject);
        if (borde != null) Destroy(borde.gameObject);
    }

    bool EnElPaso => zona != null && zona.ID == KaleTavRituales.IdZonaPasoVientoHelado;

    void LateUpdate()
    {
        if (!EnElPaso) return;
        AnimarLlamas();
        if (Time.unscaledTime >= siguienteRevision)
        {
            // La restauración de partidas y el reciclaje de nodos no emiten eventos.
            siguienteRevision = Time.unscaledTime + .18f;
            PrepararLlamas();
            SincronizarRituales();
        }

        if (borde != null && pulsoBorde > 0f)
        {
            pulsoBorde = Mathf.MoveTowards(pulsoBorde, 0f, Time.unscaledDeltaTime * 1.15f);
            borde.alpha = pulsoBorde * pulsoBorde;
        }
    }

    void SincronizarRituales()
    {
        var mapa = campaña != null ? campaña.scMapaManager : null;
        var nodos = mapa != null ? mapa.scContenedordeNodos?.listTodosNodos : null;
        if (nodos == null) return;

        retirar.Clear();
        foreach (var par in rituales)
            if (par.Key == null || !par.Key.nodoRitual || !par.Key.gameObject.activeInHierarchy) retirar.Add(par.Key);
        foreach (var nodo in retirar) RetirarRitual(nodo);

        retirar.Clear();
        foreach (var par in marcas)
            if (par.Key == null || !par.Key.marcaRitualKaleTav || par.Key.nodoRitual || !par.Key.gameObject.activeInHierarchy)
                retirar.Add(par.Key);
        foreach (var nodo in retirar) RetirarMarca(nodo);

        foreach (var nodo in nodos)
        {
            if (nodo == null || !nodo.gameObject.activeInHierarchy) continue;
            if (nodo.nodoRitual) MostrarRitual(nodo);
            else if (nodo.marcaRitualKaleTav) MostrarMarca(nodo);
        }
    }

    Vector3 Centro(Nodo nodo) => nodo.transform.position + Vector3.up * .085f;
    float DiametroNodo() => Mathf.Clamp(campaña.scMapaManager.ObtenerPasoMapa() * .39f, 1.2f, 3.6f);

    void MostrarRitual(Nodo nodo)
    {
        Vector3 centro = nodo.transform.position;
        if (rituales.TryGetValue(nodo, out var ritual) && ritual != null
            && Mathf.Abs(ritual.transform.position.x - centro.x) < .07f
            && Mathf.Abs(ritual.transform.position.z - centro.z) < .07f) return;

        Vector3 punto = Centro(nodo);
        if (decorador != null && decorador.TrySampleSurface(centro, out var suelo, out _))
            punto = suelo + Vector3.up * .17f;
        // Un hermano del mapa: el estado del gráfico del nodo no oculta las partículas.
        if (ritual == null)
        {
            ritual = KaleTavVFX.Crear(transform, punto, DiametroNodo() * 1.24f, KaleTavVFX.Tipo.RitualActivo, .55f);
            ritual.name = "Energía de ritual activo Kale'Tav";
            rituales[nodo] = ritual;
        }
        ritual.transform.position = punto;
    }

    void RetirarRitual(Nodo nodo)
    {
        if (!rituales.TryGetValue(nodo, out var efecto)) return;
        if (efecto != null)
        {
            efecto.gameObject.SetActive(false);
            Destroy(efecto.gameObject);
        }
        rituales.Remove(nodo);
    }

    void AlAparecer(Nodo nodo)
    {
        if (!EnElPaso || nodo == null) return;
        RetirarMarca(nodo);
        MostrarRitual(nodo);
        KaleTavVFX.Crear(transform, Centro(nodo), DiametroNodo(), KaleTavVFX.Tipo.Aparicion, .36f);
    }

    void AlCompletar(Nodo nodo)
    {
        if (!EnElPaso || nodo == null) return;
        RetirarRitual(nodo);
        // El evento precede a la subida de fuerza, por eso el estallido toma el nivel entrante.
        float intensidad = KaleTavRituales.IntensidadVisual(KaleTavRituales.FuerzaActual + 1);
        MostrarMarca(nodo).EncenderMarca();
        KaleTavVFX.Crear(transform, Centro(nodo), DiametroNodo() * 1.22f, KaleTavVFX.Tipo.Cierre, Mathf.Max(.65f, intensidad));
        MostrarBorde(intensidad);
    }

    void AlInterrumpir(Nodo nodo)
    {
        if (EnElPaso && nodo != null) RetirarRitual(nodo);
    }

    KaleTavVFX MostrarMarca(Nodo nodo)
    {
        if (marcas.TryGetValue(nodo, out var marca) && marca != null) return marca;

        Vector3 punto = Centro(nodo);
        Vector3 normal = Vector3.up;
        if (decorador != null && decorador.TrySampleSurface(nodo.transform.position, out var suelo, out var pendiente, .11f))
        {
            punto = suelo;
            normal = pendiente;
        }
        marca = KaleTavVFX.Crear(transform, punto, DiametroNodo() * 1.1f, KaleTavVFX.Tipo.MarcaRitual, .48f);
        marca.name = "Rastro de ritual Kale'Tav";
        marca.AlinearMarcaAlSuelo(normal);
        marcas[nodo] = marca;
        return marca;
    }

    void RetirarMarca(Nodo nodo)
    {
        if (!marcas.TryGetValue(nodo, out var marca)) return;
        if (marca != null)
        {
            marca.gameObject.SetActive(false);
            Destroy(marca.gameObject);
        }
        marcas.Remove(nodo);
    }

    internal static void DecorarInstancia(AtributosZona zona, GameObject prefab, GameObject instancia)
    {
        if (zona.ID != KaleTavRituales.IdZonaPasoVientoHelado
            || zona.pasovientoheladoContenedorGameObjects == null
            || !zona.pasovientoheladoContenedorGameObjects.TryGetComponent<KaleTavCampaniaVisual>(out var visual)
            || !visual.isActiveAndEnabled) return;

        if (prefab == zona.PasoVientoHelado_simbolopagano)
        {
            var ceniza = instancia.transform.Find("DecalCeniza");
            if (ceniza != null)
                KaleTavVFX.Crear(instancia.transform, ceniza.position + Vector3.up * .048f,
                    Mathf.Max(.8f, Mathf.Abs(ceniza.lossyScale.x)), KaleTavVFX.Tipo.Circulo);
        }
    }

    void PrepararLlamas()
    {
        if (llamas.Count > 0) return;
        var aldea = transform.Find("ALDEAFONDO");
        if (aldea == null) return;
        foreach (var sistema in aldea.GetComponentsInChildren<ParticleSystem>(false))
        {
            // La aldea tiene varias instancias de la llama, incluidas variantes de FuegoGrande.
            if (!sistema.name.StartsWith("Fuego", System.StringComparison.OrdinalIgnoreCase)) continue;
            llamas.Add(new LlamaDeAldea(sistema));
        }
        if (llamas.Count > 0) brilloLlamas = -1f;
    }

    void AnimarLlamas()
    {
        if (llamas.Count == 0) return;
        float objetivo = PresionVisual;
        if (brilloLlamas == objetivo) return;
        brilloLlamas = brilloLlamas < 0f ? objetivo : Mathf.MoveTowards(brilloLlamas, objetivo, Time.unscaledDeltaTime * 1.45f);
        foreach (var fuego in llamas) fuego.Aplicar(brilloLlamas);
    }

    internal static float PresionVisual => KaleTavRituales.EstaEnPasoVientoHelado()
        ? Mathf.InverseLerp(KaleTavRituales.FuerzaInicial, KaleTavRituales.FuerzaMaxima, KaleTavRituales.FuerzaActual)
        : 0f;

    sealed class LlamaDeAldea
    {
        readonly ParticleSystem sistema;
        readonly ParticleSystem.MinMaxGradient color;
        readonly ParticleSystem.MinMaxCurve velocidad, vida, tamaño, emision;
        readonly Vector3 rotacionEmisor;
        readonly float anguloEmisor, radioEmisor, largoEmisor;
        readonly Light luz;
        readonly Color colorLuz;
        readonly float intensidadLuz;
        readonly KaleTavVFX rescoldo;

        internal LlamaDeAldea(ParticleSystem origen)
        {
            sistema = origen;
            var main = origen.main;
            color = main.startColor;
            velocidad = main.startSpeed;
            vida = main.startLifetime;
            tamaño = main.startSize;
            emision = origen.emission.rateOverTime;
            var forma = origen.shape;
            rotacionEmisor = forma.rotation;
            anguloEmisor = forma.angle;
            radioEmisor = forma.radius;
            largoEmisor = forma.length;
            luz = origen.GetComponentInChildren<Light>(true);
            if (luz != null)
            {
                colorLuz = luz.color;
                intensidadLuz = luz.intensity;
            }
            // La capa carmesí usa un material propio. Su color no depende del tinte de la llama original.
            float escala = Mathf.Clamp(origen.transform.lossyScale.magnitude / Mathf.Sqrt(3f), .7f, 1.5f);
            rescoldo = KaleTavVFX.Crear(origen.transform, origen.transform.position, escala, KaleTavVFX.Tipo.Faro);
        }

        internal void Aplicar(float presión)
        {
            if (sistema == null) return;
            float t = Mathf.Sqrt(presión);
            float vertical = KaleTavVFX.VerticalidadFaro(presión);
            Color rojo = new Color(1f, .055f, .028f);
            var main = sistema.main;
            var tasa = sistema.emission;
            main.startColor = t == 0f ? color : new ParticleSystem.MinMaxGradient(
                Color.Lerp(color.Evaluate(0f, 0f), rojo, t),
                Color.Lerp(color.Evaluate(0f, 1f), new Color(1f, .28f, .10f), t));
            main.startSpeed = Escalar(velocidad, 1f + presión * .82f);
            main.startLifetime = Escalar(vida, 1f + presión * .46f);
            main.startSize = Escalar(tamaño, 1f + presión * .52f - vertical * .30f);
            var forma = sistema.shape;
            if (forma.enabled)
            {
                Vector3 arribaLocal = sistema.transform.InverseTransformVector(Vector3.up).normalized;
                forma.rotation = vertical > 0f
                    ? Quaternion.Slerp(Quaternion.Euler(rotacionEmisor),
                        Quaternion.FromToRotation(Vector3.forward, arribaLocal), vertical).eulerAngles
                    : rotacionEmisor;
                forma.angle = anguloEmisor * (1f - vertical * .55f);
                forma.radius = radioEmisor * (1f - vertical * .42f);
                forma.length = largoEmisor * (1f - vertical * .62f);
            }
            tasa.rateOverTime = Escalar(emision, 1f + presión * (GraphicsQuality.IsLow ? .18f : .38f));
            if (luz != null)
            {
                luz.color = Color.Lerp(colorLuz, rojo, t);
                luz.intensity = intensidadLuz * (1f + presión * .65f);
            }
            bool mostrarRescoldo = presión > 0f;
            if (rescoldo != null && rescoldo.gameObject.activeSelf != mostrarRescoldo)
                rescoldo.gameObject.SetActive(mostrarRescoldo);
        }
    }

    static ParticleSystem.MinMaxCurve Escalar(ParticleSystem.MinMaxCurve curva, float escala)
    {
        switch (curva.mode)
        {
            case ParticleSystemCurveMode.Constant:
                curva.constant *= escala;
                break;
            case ParticleSystemCurveMode.TwoConstants:
                curva.constantMin *= escala;
                curva.constantMax *= escala;
                break;
            default:
                curva.curveMultiplier *= escala;
                break;
        }
        return curva;
    }

    void MostrarBorde(float intensidad)
    {
        if (borde == null)
        {
            var titulo = zona.txtNombreZona;
            var canvas = titulo != null ? titulo.canvas?.rootCanvas : null;
            if (canvas == null) return;
            var go = new GameObject("Pulso ritual", typeof(RectTransform), typeof(CanvasGroup)) { layer = canvas.gameObject.layer };
            go.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            borde = go.GetComponent<CanvasGroup>();
            borde.blocksRaycasts = false;
            borde.interactable = false;

            CrearBorde(rect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(64f, 0f), new Vector2(.5f, .5f));
            CrearBorde(rect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(64f, 0f), new Vector2(.5f, .5f));
            CrearBorde(rect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 40f), new Vector2(.5f, .5f));
            CrearBorde(rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 40f), new Vector2(.5f, .5f));
        }
        borde.transform.SetAsLastSibling();
        pulsoBorde = Mathf.Lerp(.48f, .88f, intensidad);
        borde.alpha = pulsoBorde * pulsoBorde;
    }

    static void CrearBorde(RectTransform padre, Vector2 min, Vector2 max, Vector2 tamaño, Vector2 pivote)
    {
        var go = new GameObject("Resplandor", typeof(RectTransform), typeof(Image)) { layer = padre.gameObject.layer };
        go.transform.SetParent(padre, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivote;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = tamaño;
        var imagen = go.GetComponent<Image>();
        imagen.raycastTarget = false;
        imagen.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
        imagen.color = new Color(.78f, .045f, .065f, .82f);
    }
}
