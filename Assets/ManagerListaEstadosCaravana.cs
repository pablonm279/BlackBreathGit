using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(GridLayoutGroup))]
public class ManagerListaEstadosCaravana : MonoBehaviour
{
    private static readonly TipoEstadoCaravana[] OrdenEstados =
    {
        TipoEstadoCaravana.Inspiracion,
        TipoEstadoCaravana.Presteza,
        TipoEstadoCaravana.Compromiso,
        TipoEstadoCaravana.Vigilante,
        TipoEstadoCaravana.Acobardados,
        TipoEstadoCaravana.Aletargados,
        TipoEstadoCaravana.Desmotivacion,
        TipoEstadoCaravana.Descuidados,
        TipoEstadoCaravana.Productivos,
        TipoEstadoCaravana.Improductivos
    };

    [Header("Referencias")]
    [SerializeField] private CampaignManager campaignManager;
    [SerializeField] private RectTransform contenedorIconos;
    [SerializeField] private GridLayoutGroup gridLayoutGroup;

    [Header("Visual")]
    [SerializeField] private TMP_FontAsset fuenteContador;
    [SerializeField] private int tamanioContador = 10;
    [SerializeField] private Color colorContador = Color.white;
    [SerializeField] private bool ocultarContadorSiEsUno = true;
    [SerializeField] private float intervaloRefresco = 0.20f;

    [Header("Sprites EstadosCaravana")]
    public Sprite spriteInspiracion;
    public Sprite spritePresteza;
    public Sprite spriteCompromiso;
    public Sprite spriteVigilante;
    public Sprite spriteAcobardados;
    public Sprite spriteAletargados;
    public Sprite spriteDesmotivacion;
    public Sprite spriteDescuidados;

    private readonly Dictionary<TipoEstadoCaravana, IconoEstadoCaravanaUI> iconos = new Dictionary<TipoEstadoCaravana, IconoEstadoCaravanaUI>();
    private float proximoRefresco;
    private int ultimaFirmaEstados = int.MinValue;
    private RectTransform referenciaEsperanza, barraAscua, bordeLegacy, cueroSuperior;
    private bool vistaAscua;

    private void LateUpdate()
    {
        if (!vistaAscua || !referenciaEsperanza || !barraAscua || !contenedorIconos) return;
        // La cabecera Ascua reemplaza TopBarImagen por este cuero en runtime.
        // Buscarlo cuando exista: su RectTransform dibujado es la montura real.
        if (!cueroSuperior) cueroSuperior = barraAscua.Find("Cuero de viaje") as RectTransform;
        RectTransform borde = cueroSuperior && cueroSuperior.gameObject.activeInHierarchy ? cueroSuperior : bordeLegacy;
        if (!borde || !contenedorIconos.parent) return;
        var padre = contenedorIconos.parent;
        Vector3 centro = padre.InverseTransformPoint(referenciaEsperanza.TransformPoint(referenciaEsperanza.rect.center));
        Vector3 baseBarra = padre.InverseTransformPoint(borde.TransformPoint(new Vector3(borde.rect.center.x,borde.rect.yMin)));
        var posicion = new Vector3(centro.x,baseBarra.y+2,contenedorIconos.localPosition.z);
        if (contenedorIconos.localPosition != posicion) contenedorIconos.localPosition = posicion;
    }

    private void Awake()
    {
        AsegurarReferencias();
        ConfigurarAscua();
    }

    private void ConfigurarAscua()
    {
        var barra = transform.parent;
        if (!barra || barra.name != "V2-BarraSuperior" || !contenedorIconos || !gridLayoutGroup) return;
        referenciaEsperanza = (barra.Find("CEsperanza/Esperanza") ?? barra.Find("CEsperanza")) as RectTransform;
        barraAscua = barra as RectTransform;
        bordeLegacy = barra.Find("TopBarImagen") as RectTransform;
        vistaAscua = referenciaEsperanza && barraAscua;
        if (!vistaAscua) return;
        contenedorIconos.anchorMin = contenedorIconos.anchorMax = new Vector2(.5f,.5f);
        contenedorIconos.pivot = new Vector2(.5f,1f);
        contenedorIconos.localScale = Vector3.one;
        contenedorIconos.sizeDelta = new Vector2(300,86);
        gridLayoutGroup.cellSize = new Vector2(46,80);
        gridLayoutGroup.spacing = new Vector2(7,0);
        gridLayoutGroup.childAlignment = TextAnchor.UpperCenter;
        gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        gridLayoutGroup.constraintCount = 1;
        if (!contenedorIconos.GetComponent<Canvas>()) contenedorIconos.gameObject.AddComponent<Canvas>();
        if (!contenedorIconos.GetComponent<GraphicRaycaster>()) contenedorIconos.gameObject.AddComponent<GraphicRaycaster>();
        LateUpdate();
    }

    private void OnEnable()
    {
        RefrescarForzado();
    }

    private void OnDisable()
    {
        if (TooltipStats.Instance != null)
        {
            TooltipStats.Instance.HideTooltip();
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < proximoRefresco)
        {
            return;
        }

        proximoRefresco = Time.unscaledTime + Mathf.Max(0.05f, intervaloRefresco);
        RefrescarLista();
    }

    [ContextMenu("Refrescar Lista")]
    public void RefrescarForzado()
    {
        ultimaFirmaEstados = int.MinValue;
        RefrescarLista();
    }

    public void RefrescarLista()
    {
        AsegurarReferencias();

        EstadosCaravana estados = ObtenerEstadosCaravana();
        if (estados == null)
        {
            OcultarTodosLosIconos();
            return;
        }

        int firmaActual = CalcularFirma(estados);
        if (firmaActual == ultimaFirmaEstados)
        {
            return;
        }

        ultimaFirmaEstados = firmaActual;

        int indiceVisible = 0;
        for (int i = 0; i < OrdenEstados.Length; i++)
        {
            TipoEstadoCaravana tipo = OrdenEstados[i];
            int stacks = vistaAscua ? estados.CargasPendientesVisibles(tipo) : estados.ObtenerStacks(tipo);
            bool enCurso = vistaAscua && estados.EstadoEnCurso(tipo);

            if (stacks <= 0 && !enCurso)
            {
                if (iconos.TryGetValue(tipo, out IconoEstadoCaravanaUI iconoOculto) && iconoOculto != null)
                {
                    iconoOculto.gameObject.SetActive(false);
                }

                continue;
            }

            IconoEstadoCaravanaUI icono = ObtenerOCrearIcono(tipo);
            icono.transform.SetSiblingIndex(indiceVisible);
            icono.gameObject.SetActive(true);
            icono.Representar(
                vistaAscua ? null : ObtenerSpriteEstado(tipo),
                stacks,
                vistaAscua ? EstandartesCaravanaUI.Tooltip(tipo, stacks, enCurso) : ConstruirTooltip(tipo, stacks),
                ocultarContadorSiEsUno && !enCurso,
                vistaAscua ? new Color32(241,219,164,255) : colorContador,
                TipografiaInterfaz.Datos ?? fuenteContador,
                tamanioContador);

            indiceVisible++;
        }

        if (contenedorIconos != null)
        {
            LayoutRebuilder.MarkLayoutForRebuild(contenedorIconos);
        }
    }

    private void AsegurarReferencias()
    {
        if (campaignManager == null)
        {
            campaignManager = CampaignManager.Instance;
        }

        if (contenedorIconos == null)
        {
            contenedorIconos = transform as RectTransform;
        }

        if (gridLayoutGroup == null)
        {
            gridLayoutGroup = GetComponent<GridLayoutGroup>();
        }
    }

    private EstadosCaravana ObtenerEstadosCaravana()
    {
        if (campaignManager == null)
        {
            campaignManager = CampaignManager.Instance;
        }

        return campaignManager != null ? campaignManager.estadosCaravana : null;
    }

    private IconoEstadoCaravanaUI ObtenerOCrearIcono(TipoEstadoCaravana tipo)
    {
        if (iconos.TryGetValue(tipo, out IconoEstadoCaravanaUI existente) && existente != null)
        {
            return existente;
        }

        if (vistaAscua)
        {
            var nuevo = EstandartesCaravanaUI.Crear(contenedorIconos,tipo,0,0,46,80,true,false);
            iconos[tipo] = nuevo;
            return nuevo;
        }

        GameObject goIcono = new GameObject(
            "EstadoCaravana_" + tipo,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(IconoEstadoCaravanaUI));

        goIcono.transform.SetParent(contenedorIconos != null ? contenedorIconos : transform, false);

        Image imagen = goIcono.GetComponent<Image>();
        imagen.preserveAspect = true;
        imagen.raycastTarget = true;

        GameObject goContador = new GameObject(
            "Contador",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        goContador.transform.SetParent(goIcono.transform, false);

        TextMeshProUGUI txtContador = goContador.GetComponent<TextMeshProUGUI>();
        txtContador.alignment = TextAlignmentOptions.BottomRight;
        txtContador.raycastTarget = false;
        txtContador.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rtContador = goContador.GetComponent<RectTransform>();
        rtContador.anchorMin = Vector2.zero;
        rtContador.anchorMax = Vector2.one;
        rtContador.offsetMin = new Vector2(2f, 1f);
        rtContador.offsetMax = new Vector2(-3f, -1f);

        IconoEstadoCaravanaUI icono = goIcono.GetComponent<IconoEstadoCaravanaUI>();
        icono.Configurar(imagen, txtContador);
        iconos[tipo] = icono;
        return icono;
    }

    private void OcultarTodosLosIconos()
    {
        foreach (KeyValuePair<TipoEstadoCaravana, IconoEstadoCaravanaUI> kvp in iconos)
        {
            if (kvp.Value != null)
            {
                kvp.Value.gameObject.SetActive(false);
            }
        }
    }

    private int CalcularFirma(EstadosCaravana estados)
    {
        unchecked
        {
            int firma = 17;
            for (int i = 0; i < OrdenEstados.Length; i++)
            {
                firma = (firma * 31) + estados.ObtenerStacks(OrdenEstados[i]);
                firma = (firma * 31) + (vistaAscua && estados.EstadoEnCurso(OrdenEstados[i]) ? 1 : 0);
            }

            firma = (firma * 31) + (TRADU.i != null ? TRADU.i.nIdioma : TRADU.IdiomaEspanol);
            return firma;
        }
    }

    private Sprite ObtenerSpriteEstado(TipoEstadoCaravana tipo)
    {
        switch (tipo)
        {
            case TipoEstadoCaravana.Inspiracion: return spriteInspiracion;
            case TipoEstadoCaravana.Presteza: return spritePresteza;
            case TipoEstadoCaravana.Compromiso: return spriteCompromiso;
            case TipoEstadoCaravana.Vigilante: return spriteVigilante;
            case TipoEstadoCaravana.Acobardados: return spriteAcobardados;
            case TipoEstadoCaravana.Aletargados: return spriteAletargados;
            case TipoEstadoCaravana.Desmotivacion: return spriteDesmotivacion;
            case TipoEstadoCaravana.Descuidados: return spriteDescuidados;
            default: return null;
        }
    }

    internal static string NombreTraducido(TipoEstadoCaravana tipo) => tipo switch
    {
        TipoEstadoCaravana.Productivos => BitacoraTextos.T("Productivos", "Productive", "Produtivos", "高效"),
        TipoEstadoCaravana.Improductivos => BitacoraTextos.T("Improductivos", "Unproductive", "Improdutivos", "低效"),
        _ => Traducir(ObtenerNombreEstado(tipo))
    };
    internal static string DescripcionTraducida(TipoEstadoCaravana tipo) => tipo switch
    {
        TipoEstadoCaravana.Inspiracion => BitacoraTextos.T(
            "+2 Valentía inicial para los aliados que controlás en el próximo combate.",
            "+2 starting Bravery for the allies you control in the next battle.",
            "+2 de Bravura inicial para os aliados que você controla na próxima batalha.", "下场战斗中，你控制的盟友初始勇气+2。"),
        TipoEstadoCaravana.Acobardados => BitacoraTextos.T(
            "−2 Valentía inicial para los aliados que controlás en el próximo combate.",
            "−2 starting Bravery for the allies you control in the next battle.",
            "−2 de Bravura inicial para os aliados que você controla na próxima batalha.", "下场战斗中，你控制的盟友初始勇气−2。"),
        TipoEstadoCaravana.Vigilante => BitacoraTextos.T(
            "+10 puntos de exploración pasiva y −10 de riesgo de emboscada durante el próximo viaje y los descansos previos.",
            "+10 points to passive exploration and −10 to ambush risk on the next journey and rests before it.",
            "+10 pontos na exploração passiva e −10 no risco de emboscada na próxima viagem e nos descansos anteriores.", "下一段旅程及此前休整：被动探索几率+10个百分点，遭遇伏击几率−10个百分点。"),
        TipoEstadoCaravana.Descuidados => BitacoraTextos.T(
            "−10 puntos de exploración pasiva y +10 de riesgo de emboscada durante el próximo viaje y los descansos previos.",
            "−10 points to passive exploration and +10 to ambush risk on the next journey and rests before it.",
            "−10 pontos na exploração passiva e +10 no risco de emboscada na próxima viagem e nos descansos anteriores.", "下一段旅程及此前休整：被动探索几率−10个百分点，遭遇伏击几率+10个百分点。"),
        TipoEstadoCaravana.Productivos => BitacoraTextos.T(
            "La próxima mejora que confirmes en el Libro de la Caravana se completa al instante. Pagás su costo habitual.",
            "The next upgrade you confirm in the Caravan Book is completed immediately. Its normal cost still applies.",
            "A próxima melhoria que você confirmar no Livro da Caravana fica pronta na hora. O custo normal continua valendo.",
            "在商队之书中确认的下一项升级将立即完成，仍需支付正常费用。"),
        TipoEstadoCaravana.Improductivos => BitacoraTextos.T(
            "Las obras pendientes no empiezan durante el próximo descanso. Las tareas civiles y la curación no cambian.",
            "Queued upgrades do not begin during the next rest. Civilian tasks and healing are unaffected.",
            "As melhorias na fila não começam no próximo descanso. As tarefas civis e a cura não mudam.",
            "已排队的升级不会在下一次休整时开工。平民任务与治疗不受影响。"),
        _ => Traducir(ObtenerDescripcionEstado(tipo))
    };

    private string ConstruirTooltip(TipoEstadoCaravana tipo, int stacks)
    {
        string nombre = NombreTraducido(tipo);
        string descripcion = DescripcionTraducida(tipo);
        return "<b>" + nombre + "</b>\n" + descripcion;
    }

    private static string Traducir(string texto)
    {
        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }

    private static string ObtenerNombreEstado(TipoEstadoCaravana tipo)
    {
        switch (tipo)
        {
            case TipoEstadoCaravana.Inspiracion: return "Inspiración";
            case TipoEstadoCaravana.Presteza: return "Presteza";
            case TipoEstadoCaravana.Compromiso: return "Compromiso";
            case TipoEstadoCaravana.Vigilante: return "Vigilante";
            case TipoEstadoCaravana.Acobardados: return "Acobardados";
            case TipoEstadoCaravana.Aletargados: return "Aletargados";
            case TipoEstadoCaravana.Desmotivacion: return "Desmotivación";
            case TipoEstadoCaravana.Descuidados: return "Descuidados";
            default: return tipo.ToString();
        }
    }

    private static string ObtenerDescripcionEstado(TipoEstadoCaravana tipo)
    {
        switch (tipo)
        {
            case TipoEstadoCaravana.Inspiracion:
                return "+2 VAL a toda la Caravana en el próximo combate.";
            case TipoEstadoCaravana.Presteza:
                return "+20% velocidad de caravana en el próximo viaje.";
            case TipoEstadoCaravana.Compromiso:
                return "+20% Experiencia en el próximo combate.";
            case TipoEstadoCaravana.Vigilante:
                return "+10% Exploración y -10% emboscadas durante 1 viaje.";
            case TipoEstadoCaravana.Acobardados:
                return "-2 VAL a toda la Caravana en el próximo combate.";
            case TipoEstadoCaravana.Aletargados:
                return "-20% velocidad de caravana en el próximo viaje.";
            case TipoEstadoCaravana.Desmotivacion:
                return "-20% Experiencia en el próximo combate.";
            case TipoEstadoCaravana.Descuidados:
                return "-10% Exploración y +10% emboscadas durante 1 viaje.";
            default:
                return string.Empty;
        }
    }
}

[DisallowMultipleComponent]
public class IconoEstadoCaravanaUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float MultiplicadorVisualContador = 0.65f;

    [SerializeField] private Image imagenEstado;
    [SerializeField] private TextMeshProUGUI txtStacks;
    private string textoTooltip;
    internal bool PriorizarTooltip { get; set; }

    public void Configurar(Image imagen, TextMeshProUGUI texto)
    {
        imagenEstado = imagen;
        txtStacks = texto;
    }

    public void Representar(
        Sprite sprite,
        int stacks,
        string tooltip,
        bool ocultarSiEsUno,
        Color colorTexto,
        TMP_FontAsset fuente,
        int tamanioFuente)
    {
        if (imagenEstado != null)
        {
            imagenEstado.sprite = sprite;
            imagenEstado.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.18f);
        }

        if (txtStacks != null)
        {
            txtStacks.text = (stacks <= 0 || (ocultarSiEsUno && stacks == 1)) ? string.Empty : "×" + stacks;
            txtStacks.color = colorTexto;
            txtStacks.fontSize = Mathf.Max(8f, tamanioFuente * MultiplicadorVisualContador);
            txtStacks.fontStyle = FontStyles.Bold;
            TipografiaInterfaz.Asignar(txtStacks, fuente != null ? fuente : TMP_Settings.defaultFontAsset);
            TipografiaInterfaz.Contorno(txtStacks, Color.black, 0.18f);
        }

        textoTooltip = tooltip;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipStats.Instance == null || string.IsNullOrWhiteSpace(textoTooltip))
        {
            return;
        }

        TooltipStats.Instance.Mostrar(this, textoTooltip, EntradaPuntero.Posicion, estadoPersonaje: PriorizarTooltip);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipStats.Instance != null)
        {
            TooltipStats.Instance.OcultarDe(this);
        }
    }

    private void OnDisable()
    {
        if (TooltipStats.Instance != null)
        {
            TooltipStats.Instance.OcultarDe(this);
        }
    }
}
