using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

// Vive en la campaña, porque el menú se desactiva al confirmar la tarea.
[DefaultExecutionOrder(800)]
public sealed class CampamentoDescanso : MonoBehaviour
{
    CampaignManager campaña;
    ModelosCampamento modelos;
    temblequecaravana[] carros;
    readonly List<Renderer> marcadores = new();
    readonly List<Light> lucesNodo = new();
    readonly List<(Light luz,float intensidad)> antorchas = new();
    Camera camara;
    EdgePanCameraZ paneo;
    V posicionInicial;
    float planoInicial, escala, mezcla, cine;
    bool abierto, paneoActivo;
    const int OrdenDescanso = 1400;
    readonly List<(CanvasGroup grupo, bool ignorabaPadre, Canvas canvas, int orden)> dialogos = new();
    CanvasGroup interfaz, rotulo;
    GameObject overlay;
    Texture2D viñeta;
    TextMeshProUGUI hora;
    int minutoAnterior;
    public bool Reproduciendo { get; private set; }

    public static CampamentoDescanso Abrir(CampaignManager cm)
    {
        if (!cm || !cm.scMapaManager || !cm.scMapaManager.goCaravana) return null;
        if (!cm.TryGetComponent<CampamentoDescanso>(out var vista))
            vista = cm.gameObject.AddComponent<CampamentoDescanso>();
        vista.campaña = cm;
        vista.abierto = true;
        if (vista.modelos == null)
        {
            try { vista.Montar(); }
            catch (System.Exception error)
            {
                Debug.LogException(error, cm);
                vista.Restaurar();
            }
        }
        return vista;
    }

    void Montar()
    {
        var mapa = campaña.scMapaManager;
        var convoy = mapa.goCaravana;
        carros = convoy.GetComponentsInChildren<temblequecaravana>(true);
        var lider = System.Array.Find(carros, c => c && c.transform.parent == convoy.transform);
        if (!lider) return;
        camara = convoy.GetComponentInChildren<Camera>();
        if (!camara) camara = Camera.main;
        if (!camara) return;
        posicionInicial = camara.transform.localPosition;
        planoInicial = camara.nearClipPlane;
        paneo = camara.GetComponent<EdgePanCameraZ>();
        paneoActivo = paneo && paneo.enabled;
        if (paneo) paneo.enabled = false;
        var terreno = campaña.scAtributosZona ? campaña.scAtributosZona.GetComponent<MapDecorator>() : null;
        V Suelo(V punto)
        {
            if (terreno && terreno.TrySampleSurface(punto, out var superficie, out _, .02f))
                return superficie;
            return punto;
        }
        V frente = V.ProjectOnPlane(camara.transform.forward,V.up).normalized;
        escala = Mathf.Max(.001f,lider.transform.TransformVector(V.forward).magnitude);
        modelos = new ModelosCampamento(Suelo(convoy.transform.position),Quaternion.LookRotation(frente),escala,Suelo);
        modelos.Montar(campaña.GetCivilesActual(),carros);
        if (mapa.nodoActual)
        {
            // El marcador nuevo y los modelos no comparten una convención de nombres.
            foreach (var r in mapa.nodoActual.GetComponentsInChildren<Renderer>(true))
            {
                if (r.forceRenderingOff || r.transform.IsChildOf(convoy.transform)
                    || r.GetComponentInParent<CaminoMesh>(true)) continue;
                marcadores.Add(r);
            }
            foreach (var luz in mapa.nodoActual.GetComponentsInChildren<Light>(true))
                if (luz.enabled && !luz.transform.IsChildOf(convoy.transform)) lucesNodo.Add(luz);
        }
        foreach (var antorcha in convoy.GetComponentsInChildren<CaravanTorchLight>(true))
            if (antorcha.TryGetComponent<Light>(out var luz)) antorchas.Add((luz,luz.intensity));
    }

    public void CerrarMenu()
    {
        if (!Reproduciendo) abierto = false;
    }

    public void Iniciar()
    {
        if (Reproduciendo) return;
        Reproduciendo = abierto = true;
        if (campaña.goCanvas)
        {
            interfaz = campaña.goCanvas.AddComponent<CanvasGroup>();
            interfaz.interactable = false;
            interfaz.blocksRaycasts = false;
            // Las dos vistas de campaña conservan sus propios fundidos y el descarte al pasar el cursor.
            foreach (var vista in campaña.goCanvas.GetComponentsInChildren<BanterBattleUI>(true))
            {
                if (!vista.TryGetComponent<CanvasGroup>(out var grupo) || !vista.TryGetComponent<Canvas>(out var canvas))
                    continue;
                dialogos.Add((grupo, grupo.ignoreParentGroups, canvas, canvas.sortingOrder));
                grupo.ignoreParentGroups = true;
                canvas.sortingOrder += OrdenDescanso;
            }
        }
        CrearRotulo();
        ActualizarHora();
    }

    public void Terminar(bool inmediato = false)
    {
        Reproduciendo = abierto = false;
        if (interfaz)
        {
            interfaz.alpha = 1;
            interfaz.enabled = false;
            Destroy(interfaz);
            interfaz = null;
        }
        foreach (var vista in dialogos)
        {
            if (vista.grupo) vista.grupo.ignoreParentGroups = vista.ignorabaPadre;
            if (vista.canvas) vista.canvas.sortingOrder = vista.orden;
        }
        dialogos.Clear();
        if (overlay)
        {
            overlay.SetActive(false);
            Destroy(overlay);
            overlay = null;
        }
        if (viñeta) Destroy(viñeta);
        if (inmediato) Restaurar();
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        cine = Mathf.MoveTowards(cine,Reproduciendo ? 1 : 0,dt*2.1f);
        float enfoque = Mathf.SmoothStep(0,1,cine);
        if (Reproduciendo)
        {
            if (interfaz) interfaz.alpha = 1-enfoque;
            if (rotulo) rotulo.alpha = enfoque;
            ActualizarHora();
        }
        if (modelos == null) return;
        mezcla = Mathf.MoveTowards(mezcla,abierto ? 1 : 0,dt*1.45f);
        if (!abierto && mezcla <= 0) { Restaurar(); return; }
        float cantidad = Mathf.SmoothStep(0,1,mezcla);
        foreach (var carro in carros)
            if (carro) carro.VisibilidadEnCampamento(1-cantidad);
        bool ocultarNodo = abierto || cantidad > .28f;
        foreach (var r in marcadores)
            if (r) r.forceRenderingOff = ocultarNodo;
        foreach (var luz in lucesNodo)
            if (luz) luz.enabled = !ocultarNodo;
        // CampaignManager actualiza las intensidades en Update. No cambiar la visión ni la orden de encendido.
        for (int i=0; i<antorchas.Count; i++)
        {
            var luz = antorchas[i].luz;
            if (!luz) continue;
            antorchas[i] = (luz,luz.intensity);
            luz.intensity *= 1-cantidad;
        }
        modelos.Animar(Time.time,cantidad);
        if (!camara) return;
        Transform tr = camara.transform;
        V origen = tr.parent ? tr.parent.TransformPoint(posicionInicial) : posicionInicial;
        // El paneo y la rueda comparten EdgePanCameraZ. Mantenerlos bloqueados hasta Restaurar.
        if (paneo && paneo.enabled) paneo.enabled = false;
        const float aumento = 1.40f * .85f;
        V centro = modelos.Centro.position;
        float profundidad = V.Dot(centro - origen, tr.forward);
        if (profundidad <= 0) return;
        float distancia = profundidad / aumento;
        float mitad = distancia * Mathf.Tan(AjusteAspectoPantalla.FovVerticalEfectivo(camara)*.5f*Mathf.Deg2Rad);
        // Reencuadrar al confirmar sólo en el plano de pantalla, sin un segundo acercamiento.
        V destino = centro + tr.up*escala*Mathf.Lerp(.4f,-1.15f,enfoque)
            + tr.right * (mitad*.47f*(1-enfoque)) - tr.forward*distancia;
        camara.nearClipPlane = Mathf.Lerp(planoInicial,Mathf.Min(planoInicial,distancia*.18f),cantidad);
        tr.position = V.Lerp(origen,destino,cantidad);
    }

    void Restaurar()
    {
        if (carros != null)
            foreach (var c in carros) if (c) c.VisibilidadEnCampamento(1);
        foreach (var r in marcadores) if (r) r.forceRenderingOff=false;
        foreach (var a in antorchas) if (a.luz) a.luz.intensity=a.intensidad;
        antorchas.Clear();
        marcadores.Clear();
        foreach (var luz in lucesNodo) if (luz) luz.enabled = true;
        lucesNodo.Clear();
        if (camara)
        {
            camara.transform.localPosition = posicionInicial;
            camara.nearClipPlane = planoInicial;
        }
        if (paneo) paneo.enabled = paneoActivo;
        camara = null;
        paneo = null;
        modelos?.Dispose();
        modelos = null;
        mezcla = cine = 0;
    }

    void OnDisable() => Terminar(true);

    void CrearRotulo()
    {
        overlay = new GameObject("Descanso en curso", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OrdenDescanso;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        EscalaInterfazCanvas.Registrar(scaler, new Vector2(1920,1080));
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        rotulo = overlay.GetComponent<CanvasGroup>();
        rotulo.alpha = 0;
        var fondo = VistaCampaniaUI.Rect(overlay.transform,"Viñeta");
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = fondo.offsetMax = Vector2.zero;
        viñeta = new Texture2D(128,128,TextureFormat.RGBA32,false);
        viñeta.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<128;y++)
            for (int x=0;x<128;x++)
            {
                float u=x/63.5f-1, v=y/63.5f-1;
                // Oscurecer los cuatro bordes sin cubrir el fuego ni las carpas del centro.
                float radio = u*u + v*v - .65f*u*u*v*v;
                float borde = Mathf.SmoothStep(0,.54f,Mathf.InverseLerp(.42f,1.35f,radio));
                float pie = Mathf.SmoothStep(0,.81f,Mathf.InverseLerp(.38f,1,-v));
                viñeta.SetPixel(x,y,new Color(0,0,0,Mathf.Max(borde,pie)));
            }
        viñeta.Apply(false,true);
        fondo.gameObject.AddComponent<RawImage>().texture = viñeta;
        TextMeshProUGUI Linea(string nombre, int tamaño, int y, Color tono)
        {
            var label = VistaCampaniaUI.Texto(overlay.transform,nombre,tamaño,tono,TextAlignmentOptions.Center);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
            rect.sizeDelta = new Vector2(860,65);
            rect.anchoredPosition = new Vector2(0,y);
            return label;
        }
        Linea("Estado",42,118,new Color32(244,224,189,255)).text = campaña.rezandoEnSantuario
            ? BitacoraTextos.T("Rezando", "Praying", "Rezando", "祈祷中")
            : TRADU.i.Traducir("Descansando");
        hora = Linea("Hora",29,64,new Color32(215,176,118,255));
        minutoAnterior = -1;
    }

    void ActualizarHora()
    {
        if (!hora) return;
        int minuto = Mathf.FloorToInt(campaña.ObtenerHoraActual()*60)%1440;
        if (minuto == minutoAnterior) return;
        minutoAnterior = minuto;
        hora.text = $"{minuto/60:00}:{minuto%60:00}";
    }
}
