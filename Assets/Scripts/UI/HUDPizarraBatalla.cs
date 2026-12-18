using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>Viste y distribuye los controles de combate de la escena de campaña.</summary>
public sealed class HUDPizarraBatalla : MonoBehaviour
{
    internal const float EscalaHUD = 0.92f;
    private const string RutaArte = "Imagenes/PizarraBatalla/";
    private const float AnchoBandera = 115f;
    private const float AltoBandera = 149f;
    private const float InicioCirculosAP = 306f;
    private const float AltoPlacaAP = 46f;
    private const float CentroPlacaAP = 19f;
    private const float AnchoEsfuerzo = 204f;
    private const float AltoIniciativa = 92f;
    private const float AnchoIdentidad = 242f;
    private const float AnchoConsumible = 46f;
    private const float Separacion = 12f;
    private const float AnchoPasarTurno = 186f;
    private const float AltoPasarTurno = 65f;
    private const float MargenModoRapido = 24f;
    private const float CeldaPasiva = 80f;
    private const float SeparacionPasiva = 10f;
    private const float EscalaPasivas = 0.43f;
    private const float CeldaActiva = 76f;
    private const float EntreActivas = 5f;
    private TextMeshProUGUI nombreActor;
    private Image obstaculoInactivo;
    private bool reservaVisible;
    private static readonly Vector2 CentroArriba = new Vector2(0.5f, 1f);
    private static readonly Vector2 CentroAbajo = new Vector2(0.5f, 0f);
    private static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 Izquierda = new Vector2(0f, 0.5f);
    private static readonly Vector2 ArribaIzquierda = new Vector2(0f, 1f);
    private static readonly Color Marfil = new Color32(235, 222, 197, 255);
    private static readonly Color BronceTenue = new Color32(133, 109, 73, 145);

    private BattleManager batalla;
    private RectTransform canvas;
    private RectTransform iniciativa;
    private RectTransform botonera;
    private RectTransform pasivas;
    private Image fondoPasivas;
    private Image separadorAcciones;
    private Image separadorUtilidades;
    private RectTransform consumibles;
    private RectTransform barraJugador;
    private RectTransform filaSuperior;
    private RectTransform valentia;
    private readonly List<CanvasGroup> etiquetasValentia = new List<CanvasGroup>(3);
    private float aperturaValentia;
    private RectTransform modoRapido;
    private Vector2 posicionModoRapidoJugador;
    private TextMeshProUGUI[] avisosTurnoIA;
    private RectTransform terminarTurno;
    private RectTransform refuerzoAliado;
    private RectTransform refuerzoEnemigo;
    private Image placaRonda;
    private CanvasGroup fadeRonda;
    private Sprite marco;
    private Sprite marcoPasarTurno;
    private Sprite cantonera;
    private Sprite cartelaGotica;
    private Sprite remateAP;
    private Sprite gemaAP;
    private Sprite gemaAPMarcada;
    private Sprite cavidadAP;
    private Sprite rellenoValentia;
    private Image placaAP;
    private Image remateAPIzquierdo;
    private Image remateAPDerecho;
    private RectTransform esfuerzo;
    private CanvasGroup grupoEsfuerzo;
    private Image resplandorEsfuerzo;
    private Sprite spriteEsfuerzo;
    private Texture2D texturaEsfuerzo;
    private float aparicionEsfuerzo;
    private RectTransform contadorAP;
    private GridLayoutGroup grillaAP;
    private readonly List<Image> cavidadesAP = new List<Image>();
    private int capacidadAPAnterior = -1;
    private int circulosAPAnteriores = -1;
    private float anchoAPAnterior;
    private Sprite spriteAvisoTurno;
    private Texture2D texturaAvisoTurno;
    private Image avisoTurno;
    private Button botonPasarTurno;
    private float intensidadAvisoTurno;
    private TMP_FontAsset fuente;
    private UIPizarraPerimetro perimetro;
    private int retratosAnteriores = -1;
    private int activasAnteriores = -1;
    private int pasivasAnteriores = -1;
    private int consumiblesAnteriores = -1;
    private float anchoAnterior;
    private Unidad unidadAnterior;

    public static void Instalar(BattleManager batalla)
    {
        RectTransform iniciativa = batalla.scUIBarraOrdenTurno?.transform as RectTransform;
        if (batalla.TryGetComponent<HUDPizarraBatalla>(out _) || iniciativa == null || iniciativa.parent.name != "imTopBar" ||
            iniciativa.parent.Find("BarravalorUI") == null ||
            !(batalla.UICanvasTurnoJugador?.transform is RectTransform) ||
            batalla.scUIBotonesHab == null || batalla.rondaText == null)
        {
            return;
        }

        Sprite marco = CargarSprite("marco", 15);
        Sprite aliado = CargarSprite("gotico-estandarte-aliado") ?? CargarSprite("refuerzo-aliado");
        Sprite enemigo = CargarSprite("gotico-estandarte-enemigo") ?? CargarSprite("refuerzo-enemigo");
        if (marco == null || aliado == null || enemigo == null)
        {
            Destroy(marco);
            Destroy(aliado);
            Destroy(enemigo);
            Debug.LogWarning("Pizarra táctica: falta el arte del HUD de batalla.");
            return;
        }

        HUDPizarraBatalla hud = batalla.gameObject.AddComponent<HUDPizarraBatalla>();
        hud.batalla = batalla;
        hud.iniciativa = iniciativa;
        hud.marco = marco;
        hud.marcoPasarTurno = CargarSprite("terminar-turno", 22);
        hud.cantonera = CargarSprite("cantonera");
        hud.cartelaGotica = CargarSprite("gotico-cartela", new Vector4(53f, 38f, 53f, 38f));
        hud.remateAP = CargarSprite("gotico-remate-ap");
        hud.gemaAP = CrearGemaAP(batalla.scUIContadorAP?.circuloAPprefab?.GetComponent<Image>()?.sprite);
        hud.gemaAPMarcada = CrearGemaAP(Resources.Load<Sprite>(UIContadorAP.RutaAPUsado));
        hud.cavidadAP = CargarSprite("gotico-ap-cavidad");
        hud.fuente = TipografiaInterfaz.Datos;
        hud.PrepararSuperior(aliado, enemigo);
        hud.PrepararInferior();
        hud.perimetro = UIPizarraPerimetro.Crear(batalla, hud.canvas, hud.filaSuperior,
            hud.barraJugador, hud.valentia, marco);
        hud.AplicarAperturaValentia(0f);
        hud.LateUpdate();
    }

    private void PrepararSuperior(Sprite aliado, Sprite enemigo)
    {
        filaSuperior = (RectTransform)iniciativa.parent;
        canvas = (RectTransform)filaSuperior.parent;
        Ubicar(filaSuperior, CentroArriba, 0f, -86f * EscalaHUD, 24f, AltoIniciativa, EscalaHUD);
        Vestir(filaSuperior.GetComponent<Image>(), false);
        Ornamentar(filaSuperior, 25f, 0.63f);
        ConfigurarGrilla(iniciativa.GetComponent<GridLayoutGroup>(), 88f, 78f, 6f);

        RectTransform ronda = batalla.rondaText.rectTransform;
        Ubicar(ronda, CentroArriba, 0f, -23f * EscalaHUD, 180f, 34f, EscalaHUD);
        Texto(batalla.rondaText, 23f);
        placaRonda = NuevaImagen((RectTransform)ronda.parent, "Placa de ronda");
        Ubicar(placaRonda.rectTransform, CentroArriba, 0f, -23f * EscalaHUD, 180f, 34f, EscalaHUD);
        placaRonda.transform.SetSiblingIndex(ronda.GetSiblingIndex());
        ronda.TryGetComponent(out fadeRonda);
        Vestir(placaRonda, false);

        valentia = (RectTransform)filaSuperior.Find("BarravalorUI");
        Ubicar(valentia, Centro, 0f, -64f, 416f, 38f);
        Vestir(valentia.GetComponent<Image>(), true);
        Image relleno = valentia.Find("Fill")?.GetComponent<Image>();
        if (relleno != null)
        {
            RectTransform interior = relleno.rectTransform;
            Estirar(interior);
            interior.offsetMin = new Vector2(8f, 6f);
            interior.offsetMax = new Vector2(-8f, -6f);
            if (relleno.sprite != null)
            {
                // El recurso es pergamino. Muestrear su centro evita bordes irregulares en el canal.
                Rect region = relleno.sprite.rect;
                Vector2 margen = region.size * 0.1f;
                region.min += margen;
                region.max -= margen;
                rellenoValentia = Sprite.Create(relleno.sprite.texture, region, Centro, 100f, 0, SpriteMeshType.FullRect);
                relleno.sprite = rellenoValentia;
            }
            relleno.raycastTarget = false;
        }
        EtiquetaValentia("Porcentaje", -153f, 0f, 80f, 38f, 23f);
        EtiquetaValentia("Estado", 44f, 0f, 302f, 38f, 27f);
        EtiquetaValentia("Bonus", 0f, -34f, 390f, 30f, 18f);

        Transform tooltipPortugues = valentia.Find("tooltipPO");
        batalla.tooltipValorPO = tooltipPortugues != null ? tooltipPortugues.gameObject : null;
        PrepararTooltipValentia(batalla.tooltipValorES, TRADU.IdiomaEspanol);
        PrepararTooltipValentia(batalla.tooltipValorEN, TRADU.IdiomaIngles);
        PrepararTooltipValentia(batalla.tooltipValorPO, TRADU.IdiomaPortugues);
        PrepararTooltipValentia(batalla.tooltipValorCH, TRADU.IdiomaChinoSimplificado);

        refuerzoAliado = PrepararBandera(batalla.goAliadosRefuerzos, batalla.txtAliadosContador, batalla.txtAliadosRefTiempo, aliado, true);
        refuerzoEnemigo = PrepararBandera(batalla.goRefuerzos, batalla.txtRefuerzosContador, batalla.txtRefuerzosTiempo, enemigo, false);
    }

    private void EtiquetaValentia(string nombre, float x, float y, float ancho, float alto, float tamano)
    {
        var texto = valentia.Find(nombre)?.GetComponent<TextMeshProUGUI>();
        if (texto == null)
        {
            return;
        }
        Ubicar(texto.rectTransform, Centro, x, y, ancho, alto);
        Texto(texto, tamano);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        etiquetasValentia.Add(texto.gameObject.AddComponent<CanvasGroup>());
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
    }

    private void AplicarAperturaValentia(float apertura)
    {
        aperturaValentia = apertura;
        float altura = Mathf.SmoothStep(0.30f, 1f, apertura);
        // Mantener fijo el borde superior para no perder el puntero al desplegar.
        float bordeSuperior = -AltoIniciativa * 0.5f + 1f;
        valentia.localScale = new Vector3(1f, altura, 1f);
        valentia.anchoredPosition = new Vector2(0f, bordeSuperior - valentia.rect.height * 0.5f * altura);
        if (perimetro != null)
        {
            RectTransform respaldo = perimetro.RespaldoValentia;
            respaldo.localScale = valentia.localScale;
            respaldo.anchoredPosition = valentia.anchoredPosition + Vector2.up * altura;
        }

        foreach (CanvasGroup etiqueta in etiquetasValentia)
        {
            etiqueta.alpha = Mathf.InverseLerp(0.8f, 1f, altura);
            etiqueta.blocksRaycasts = apertura >= 1f;
        }
    }

    private void PrepararTooltipValentia(GameObject tooltip, int idioma)
    {
        if (tooltip == null || tooltip.transform.parent != valentia)
        {
            return;
        }
        var texto = tooltip.GetComponentInChildren<TextMeshProUGUI>(true);
        if (texto == null)
        {
            return;
        }

        var rect = (RectTransform)tooltip.transform;
        Ubicar(rect, Centro, 0f, -51f, 660f, 1f);
        rect.pivot = CentroArriba;
        rect.SetAsLastSibling();
        Vestir(tooltip.GetComponent<Image>(), false);
        Estirar(texto.rectTransform);
        Texto(texto, 20f, TipografiaInterfaz.Detalle);
        texto.enableAutoSizing = false;
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.lineSpacing = -14f;
        texto.richText = true;
        texto.overrideColorTags = false;
        texto.text = TextoTooltipValentia(idioma);
        texto.raycastTarget = false;
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);

        var columnas = tooltip.AddComponent<VerticalLayoutGroup>();
        columnas.padding = new RectOffset(24, 24, 19, 19);
        columnas.childControlWidth = true;
        columnas.childControlHeight = true;
        columnas.childForceExpandHeight = false;
        tooltip.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static string TextoTooltipValentia(int idioma)
    {
        switch (idioma)
        {
            case TRADU.IdiomaIngles:
                return FormatearTooltipValentia(
                    titulo: "Global Valour",
                    resumen: "Your allies’ collective morale in combat, shown as the group’s current average VAL (%).",
                    umbrales: "MORALE THRESHOLDS",
                    muyAlta: "Very High", beneficioMuyAlta: "All allies gain <b>+15% damage</b> and <b>+1 Max AP</b> for 1 round.",
                    alta: "High", beneficioAlta: "All allies gain <b>+1 Max AP</b> for 1 round.",
                    baja: "Low", efectoBaja: "At round start, all allies roll a <b>Mental Save</b> (DC = 15 − current VAL). On failure, <b>Doubting</b> for 1 round (−10% damage, −1 Defense).",
                    muyBaja: "Very Low", efectoMuyBaja: "Same save. Up to <b>1 ally per round flees</b> on failure. Other allies who fail gain Doubting.",
                    inicio: "BATTLE START",
                    esperanza: "<b>Caravan Hope</b> adjusts each ally’s starting VAL: +1 per 20 points above 50, −1 per 20 below.",
                    huida: "An ally who flees due to morale is <b>Ashamed</b> until changing zone (−2 Mental Save, −10% Max HP).");
            case TRADU.IdiomaPortugues:
                return FormatearTooltipValentia(
                    titulo: "Valentia Global",
                    resumen: "O moral coletivo dos aliados em combate, expresso como a média atual de VAL do grupo (%).",
                    umbrales: "LIMIARES DE MORAL",
                    muyAlta: "Muito Alta", beneficioMuyAlta: "Todos os aliados ganham <b>+15% de dano</b> e <b>+1 de PA Máx.</b> por 1 rodada.",
                    alta: "Alta", beneficioAlta: "Todos os aliados ganham <b>+1 de PA Máx.</b> por 1 rodada.",
                    baja: "Baixa", efectoBaja: "No início da rodada, todos os aliados fazem uma <b>Salvaguarda Mental</b> (CD = 15 − VAL atual). Se falharem, ficam <b>Hesitantes</b> por 1 rodada (−10% de dano, −1 de Defesa).",
                    muyBaja: "Muito Baixa", efectoMuyBaja: "Mesma salvaguarda. Até <b>1 aliado por rodada foge</b> se falhar. Os demais que falharem ficam Hesitantes.",
                    inicio: "INÍCIO DA BATALHA",
                    esperanza: "A <b>Esperança da Caravana</b> ajusta a VAL inicial de cada aliado: +1 a cada 20 pontos acima de 50, −1 a cada 20 abaixo.",
                    huida: "Quem foge por moral fica <b>Envergonhado</b> até mudar de região (−2 em Salvaguarda Mental, −10% de Vida Máx.).");
            case TRADU.IdiomaChinoSimplificado:
                return FormatearTooltipValentia(
                    titulo: "全局勇气",
                    resumen: "表示战斗中所有盟友的整体士气，以队伍当前 VAL 的平均值（百分比）显示。",
                    umbrales: "士气阈值",
                    muyAlta: "极高", beneficioMuyAlta: "所有盟友获得 <b>+15% 伤害</b>和 <b>+1 最大行动点</b>，持续 1 回合。",
                    alta: "高", beneficioAlta: "所有盟友获得 <b>+1 最大行动点</b>，持续 1 回合。",
                    baja: "低", efectoBaja: "回合开始时，所有盟友进行<b>精神豁免</b>（DC = 15 − 当前 VAL）。失败者获得<b>犹豫</b>，持续 1 回合（−10% 伤害，−1 防御）。",
                    muyBaja: "极低", efectoMuyBaja: "进行相同的豁免。每回合最多 <b>1 名失败的盟友逃离战斗</b>，其他失败者获得犹豫。",
                    inicio: "战斗开始时",
                    esperanza: "<b>车队希望值</b>每比 50 高或低 20 点，所有盟友的初始 VAL 就相应增减 1 点。",
                    huida: "因士气低落而逃跑的盟友获得<b>羞愧</b>，直至进入下一个区域（−2 精神豁免，−10% 最大生命值）。");
            default:
                return FormatearTooltipValentia(
                    titulo: "Valentía Global",
                    resumen: "La moral colectiva de tus aliados en combate, expresada como el promedio de VAL actual del grupo (%).",
                    umbrales: "UMBRALES DE MORAL",
                    muyAlta: "Muy Alta", beneficioMuyAlta: "Todos los aliados ganan <b>+15% de daño</b> y <b>+1 PA máximo</b> por 1 ronda.",
                    alta: "Alta", beneficioAlta: "Todos los aliados ganan <b>+1 PA máximo</b> por 1 ronda.",
                    baja: "Baja", efectoBaja: "Al inicio de la ronda, todos los aliados tiran <b>TS Mental</b> (DC = 15 − VAL actual). Si fallan, quedan <b>Dudando</b> por 1 ronda (−10% de daño, −1 Defensa).",
                    muyBaja: "Muy Baja", efectoMuyBaja: "La misma TS. Hasta <b>1 aliado por ronda huye</b> si falla. Los demás que fallan quedan Dudando.",
                    inicio: "INICIO DE BATALLA",
                    esperanza: "La <b>Esperanza de la caravana</b> ajusta la VAL inicial de cada aliado: +1 por cada 20 puntos por encima de 50, −1 por cada 20 por debajo.",
                    huida: "Quien huye por moral queda <b>Avergonzado</b> hasta cambiar de región (−2 TS Mental, −10% HP máxima).");
        }
    }

    private static string FormatearTooltipValentia(string titulo, string resumen, string umbrales,
        string muyAlta, string beneficioMuyAlta, string alta, string beneficioAlta,
        string baja, string efectoBaja, string muyBaja, string efectoMuyBaja,
        string inicio, string esperanza, string huida)
    {
        return $"<size=145%><b><color=#F3D6A3>{titulo}</color></b></size>\n" +
               $"{resumen}\n\n" +
               $"<size=90%><b><color=#D7B985>{umbrales}</color></b></size>\n" +
               $"<nobr><b><color=#C6E4A6>{muyAlta} (≥90%)</color></b></nobr>  {beneficioMuyAlta}\n" +
               $"<nobr><b><color=#A7D9C2>{alta} (≥70%)</color></b></nobr>  {beneficioAlta}\n" +
               $"<nobr><b><color=#F1C27D>{baja} (<noparse><40%</noparse>)</color></b></nobr>  {efectoBaja}\n" +
               $"<nobr><b><color=#F2A198>{muyBaja} (<noparse><15%</noparse>)</color></b></nobr>  {efectoMuyBaja}\n\n" +
               $"<size=90%><b><color=#D7B985>{inicio}</color></b></size>\n" +
               $"{esperanza}\n{huida}";
    }

    private RectTransform PrepararBandera(GameObject objeto, TextMeshProUGUI cantidad, TextMeshProUGUI tiempo, Sprite bandera, bool aliado)
    {
        if (objeto == null || cantidad == null || tiempo == null)
        {
            Destroy(bandera);
            return null;
        }

        RectTransform rect = (RectTransform)objeto.transform;
        foreach (Graphic elemento in objeto.GetComponentsInChildren<Graphic>(true))
        {
            elemento.enabled = elemento == cantidad || elemento == tiempo;
        }

        Image imagen = NuevaImagen(rect, "Banderín");
        imagen.sprite = bandera;
        imagen.raycastTarget = true;
        Ubicar(imagen.rectTransform, Centro, 0f, 0f, AnchoBandera, AltoBandera);
        imagen.transform.SetAsFirstSibling();

        cantidad.gameObject.SetActive(true);
        Ubicar(cantidad.rectTransform, Centro, 0f, 0f, 64f, 42f);
        Texto(cantidad, 32f);
        cantidad.raycastTarget = false;

        Sprite reloj = Resources.Load<Sprite>("Imagenes/UINueva/reloj");
        if (reloj != null)
        {
            Image icono = NuevaImagen(rect, "Reloj de refuerzo");
            icono.sprite = reloj;
            icono.preserveAspect = true;
            Ubicar(icono.rectTransform, Centro, -15f, -29f, 25f, 28f);
        }
        tiempo.enabled = true;
        tiempo.gameObject.SetActive(true);
        Ubicar(tiempo.rectTransform, Centro, reloj != null ? 10f : 0f, -29f, 36f, 41f);
        Texto(tiempo, 29f);
        tiempo.color = new Color32(224, 203, 168, 255);
        tiempo.raycastTarget = false;
        if (objeto.TryGetComponent<EventTrigger>(out var tooltipAnterior))
        {
            tooltipAnterior.enabled = false;
        }
        objeto.AddComponent<UIPizarraRefuerzo>().Preparar(batalla, imagen, canvas, cantidad, tiempo, cartelaGotica ?? marco, fuente, aliado);
        return rect;
    }

    private void PrepararInferior()
    {
        barraJugador = (RectTransform)batalla.UICanvasTurnoJugador.transform;
        Ubicar(barraJugador, CentroAbajo, 0f, 68f, 500f, 110f);

        RectTransform fondo = barraJugador.Find("fondocombat") as RectTransform;
        if (fondo != null)
        {
            Estirar(fondo);
            Vestir(fondo.GetComponent<Image>(), false);
            Ornamentar(fondo, 28f, 0.7f);
        }

        foreach (string nombre in new[] { "Image", "imBarraHabilidades", "imBarraPasivas" })
        {
            Graphic legado = barraJugador.Find(nombre)?.GetComponent<Graphic>();
            if (legado != null)
            {
                legado.enabled = false;
            }
        }

        if (batalla.retratoPers != null)
        {
            RectTransform retrato = batalla.retratoPers.rectTransform;
            Image fondoRetrato = NuevaImagen((RectTransform)retrato.parent, "Cartela de retrato");
            Vestir(fondoRetrato, false);
            fondoRetrato.color = new Color32(179, 169, 149, 255);
            Ubicar(fondoRetrato.rectTransform, Izquierda, 53f, 0f, 88f, 92f);
            fondoRetrato.transform.SetSiblingIndex(retrato.GetSiblingIndex());
            Ubicar(retrato, Izquierda, 53f, 0f, 79f, 84f);
            batalla.retratoPers.preserveAspect = true;
        }
        TextMeshProUGUI nombrePersonaje = fondo?.Find("NombrePersonaje")?.GetComponent<TextMeshProUGUI>();
        if (nombrePersonaje == null)
        {
            foreach (TextMeshProUGUI texto in barraJugador.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (texto.name == "NombrePersonaje")
                {
                    nombrePersonaje = texto;
                    break;
                }
            }
        }
        if (nombrePersonaje != null)
        {
            Ubicar(nombrePersonaje.rectTransform, Izquierda, 169f, 20f, 132f, 40f);
            nombreActor = nombrePersonaje;
            Texto(nombrePersonaje, 27f, TipografiaInterfaz.Nombre);
            nombrePersonaje.alignment = TextAlignmentOptions.Center;
        }

        foreach (GameObject panel in new[] { batalla.panelhabizquierda, batalla.panelhabderecha })
        {
            if (panel == null || !panel.TryGetComponent(out Image superficie)) continue;
            bool derecha = panel == batalla.panelhabderecha;
            var caja = superficie.rectTransform;
            Vector2 medida = Vector2.Scale(caja.rect.size, caja.localScale);
            caja.anchorMin = caja.anchorMax = new Vector2(derecha ? 1f : 0f, 1f);
            caja.pivot = Centro;
            caja.anchoredPosition = new Vector2((derecha ? -1f : 1f) * (20f + medida.x * .5f), -88f - medida.y * .5f);
            // La superficie de las dos ayudas se dibuja dentro de TooltipFolioCombate.
            // No instalar encima los adornos claros de la pizarra / pestaña de registro.
        }
        if (batalla.climaTooltip != null && batalla.textClimaTooltip != null &&
            batalla.climaTooltip.TryGetComponent(out Image clima) && clima.transform.parent == batalla.widgetClima?.transform)
        {
            Vestir(clima, clima.raycastTarget);
            Ubicar(clima.rectTransform, Centro, 167f, -115f, 410f, 116f);
            var detalle = batalla.textClimaTooltip;
            Estirar(detalle.rectTransform);
            detalle.rectTransform.localScale = Vector3.one;
            Texto(detalle, 21f, TipografiaInterfaz.Detalle);
            detalle.textWrappingMode = TextWrappingModes.Normal;
            detalle.margin = new Vector4(18f, 10f, 18f, 10f);
        }

        PrepararPuntosAccion();

        botonera = (RectTransform)batalla.scUIBotonesHab.transform;
        ConfigurarGrilla(botonera.GetComponent<GridLayoutGroup>(), CeldaActiva, CeldaActiva, EntreActivas);
        pasivas = batalla.scUIBotonesHab.botonesPasivas?.transform as RectTransform;
        if (pasivas != null)
        {
            ConfigurarGrilla(pasivas.GetComponent<GridLayoutGroup>(), CeldaPasiva, CeldaPasiva, SeparacionPasiva);
            fondoPasivas = NuevaImagen(barraJugador, "Recuadro de pasivas");
            Vestir(fondoPasivas, false);
            fondoPasivas.color = new Color32(150, 145, 137, 255);
            fondoPasivas.transform.SetSiblingIndex(2);
        }
        PrepararReservaObstaculo();
        separadorAcciones = CrearSeparador("Separador de habilidades");
        separadorUtilidades = CrearSeparador("Separador de utilidades");
        consumibles = barraJugador.Find("BotoneraConsumibles") as RectTransform;
        foreach (GameObject consumible in new[] { batalla.botonConsumibleA, batalla.botonConsumibleB })
        {
            if (consumible != null)
            {
                CrearBordeAnimado((RectTransform)consumible.transform, "Borde de consumible",
                    new Color32(149, 138, 117, 175));
            }
        }

        modoRapido = batalla.btnModoRapido?.transform as RectTransform;
        if (modoRapido != null)
        {
            avisosTurnoIA = batalla.UICanvasTurnoAI?.GetComponentsInChildren<TextMeshProUGUI>(true);
            Image fondoRapido = modoRapido.GetComponent<Image>();
            Vestir(fondoRapido, true);
            if (fondoRapido != null)
            {
                fondoRapido.color = new Color32(206, 195, 178, 255);
                UIPizarraRespuestaBoton.Instalar(modoRapido.gameObject, fondoRapido);
            }
            foreach (Transform estado in modoRapido)
            {
                // Los dos hijos siguen siendo los que alterna BattleManager.
                float ancho = estado.GetSiblingIndex() == 0 ? 26f : 39f;
                Ubicar(estado as RectTransform, Centro, 0f, 0f, ancho, 26f);
            }
        }
        terminarTurno = batalla.UIGOPasarTurno?.transform as RectTransform;
        if (terminarTurno != null)
        {
            PrepararPasarTurno();
        }
    }

    // Decoración fuera de la botonera. No agrega una habilidad a la unidad ni consume un atajo.
    private void PrepararReservaObstaculo()
    {
        Sprite icono = Resources.Load<Sprite>("imHab/DestruirObstaculo");
        if (icono == null) return;
        obstaculoInactivo = NuevaImagen(barraJugador, "Destruir obstáculo (no disponible)");
        Vestir(obstaculoInactivo, true);
        obstaculoInactivo.color = new Color32(153, 136, 115, 255);
        Image dibujo = NuevaImagen(obstaculoInactivo.rectTransform, "Icono");
        dibujo.sprite = icono;
        dibujo.preserveAspect = true;
        dibujo.color = new Color32(150, 148, 143, 205);
        Ubicar(dibujo.rectTransform, Centro, 0f, 0f, 60f, 60f);
        var entrada = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entrada.callback.AddListener(_ => TooltipBatalla.Instance?.MostrarConsumible(obstaculoInactivo,
            BitacoraTextos.T("Destruir obstáculo", "Destroy obstacle", "Destruir obstáculo", "摧毁障碍物") +
            " · " + BitacoraTextos.CostoPA(3),
            BitacoraTextos.T("Requiere un obstáculo destruible adyacente de tu lado. Finaliza el turno.",
                "Requires an adjacent destructible obstacle on your side. Ends the turn.",
                "Requer um obstáculo destrutível adjacente do seu lado. Encerra o turno.",
                "需要己方相邻的可摧毁障碍物。结束回合。")));
        var salida = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        salida.callback.AddListener(_ => TooltipBatalla.Instance?.OcultarDe(obstaculoInactivo));
        var eventos = obstaculoInactivo.gameObject.AddComponent<EventTrigger>();
        eventos.triggers.Add(entrada);
        eventos.triggers.Add(salida);
        obstaculoInactivo.gameObject.SetActive(false);
    }

    private bool NecesitaReserva()
    {
        if (obstaculoInactivo == null || batalla.unidadActiva == null || !barraJugador.gameObject.activeInHierarchy ||
            batalla.unidadActiva.TryGetComponent<IAUnidad>(out _)) return false;

        for (int i = 0; i < botonera.childCount; i++)
        {
            Transform hijo = botonera.GetChild(i);
            if (hijo.gameObject.activeSelf && hijo.TryGetComponent(out BotonHabilidad boton) &&
                boton.HabilidadRepresentada is DestruirObstaculo) return false;
        }
        return true;
    }

    private void PrepararPuntosAccion()
    {
        placaAP = NuevaImagen(barraJugador, "Placa de puntos de acción");
        placaAP.transform.SetSiblingIndex(1);
        Vestir(placaAP, false);
        placaAP.sprite = cartelaGotica ?? marco;
        if (remateAP != null)
        {
            remateAPIzquierdo = NuevaImagen(placaAP.rectTransform, "Filigrana izquierda");
            remateAPIzquierdo.sprite = remateAP;
            remateAPDerecho = NuevaImagen(placaAP.rectTransform, "Filigrana derecha");
            remateAPDerecho.sprite = remateAP;
        }
        TextMeshProUGUI etiquetaAP = barraJugador.Find("PAText")?.GetComponent<TextMeshProUGUI>();
        if (etiquetaAP != null)
        {
            Ubicar(etiquetaAP.rectTransform, ArribaIzquierda, 162f, CentroPlacaAP, 144f, 37f);
            Texto(etiquetaAP, 19f);
            etiquetaAP.alignment = TextAlignmentOptions.MidlineLeft;
            etiquetaAP.textWrappingMode = TextWrappingModes.NoWrap;
            EscaladoFuentesGlobal.RegistrarTamanoBase(etiquetaAP);
        }
        Ubicar(batalla.apDisponible?.rectTransform, ArribaIzquierda, 263f, CentroPlacaAP, 63f, 37f);
        Texto(batalla.apDisponible, 22f);

        contadorAP = batalla.scUIContadorAP?.transform as RectTransform;
        grillaAP = contadorAP?.GetComponent<GridLayoutGroup>();
        ConfigurarGrilla(grillaAP, 34f, 34f, 11f);
        if (grillaAP != null)
        {
            grillaAP.childAlignment = TextAnchor.MiddleLeft;
        }
        batalla.scUIContadorAP?.VestirPuntosDelHUD(gemaAP, gemaAPMarcada);
        PrepararEsfuerzo();
    }

    private void PrepararEsfuerzo()
    {
        esfuerzo = batalla.UIGOEsforzar?.transform as RectTransform;
        if (esfuerzo == null)
        {
            return;
        }

        // El pulso de la escena tiñe todo el cartel; acá late solo el resplandor.
        if (esfuerzo.TryGetComponent<UIGlowPulse>(out var pulsoAnterior))
        {
            pulsoAnterior.enabled = false;
        }
        // La imagen raíz queda invisible y solo recibe el puntero para el tooltip.
        if (esfuerzo.TryGetComponent<Image>(out var impacto))
        {
            impacto.color = Color.clear;
            impacto.raycastTarget = true;
            impacto.canvasRenderer.cullTransparentMesh = false;
        }
        if (!esfuerzo.TryGetComponent(out grupoEsfuerzo))
        {
            grupoEsfuerzo = esfuerzo.gameObject.AddComponent<CanvasGroup>();
        }
        grupoEsfuerzo.alpha = 0f;

        TextMeshProUGUI texto = esfuerzo.GetComponentInChildren<TextMeshProUGUI>(true);

        resplandorEsfuerzo = NuevaImagen(esfuerzo, "Resplandor de esfuerzo");
        Estirar(resplandorEsfuerzo.rectTransform);
        resplandorEsfuerzo.rectTransform.offsetMin = new Vector2(-11f, -8f);
        resplandorEsfuerzo.rectTransform.offsetMax = new Vector2(11f, 8f);
        resplandorEsfuerzo.sprite = spriteEsfuerzo = CrearSpriteResplandorRectangular(out texturaEsfuerzo);
        resplandorEsfuerzo.color = new Color32(205, 70, 196, 0);

        Image placa = NuevaImagen(esfuerzo, "Placa de esfuerzo");
        Estirar(placa.rectTransform);
        Vestir(placa, false);
        placa.sprite = cartelaGotica ?? marco;
        placa.color = new Color32(255, 214, 246, 255);

        Image icono = NuevaImagen(esfuerzo, "Gema de esfuerzo");
        icono.sprite = Resources.Load<Sprite>("Imagenes/RecursosSprites/IconosTextoCombate/Iconos/esforzar");
        icono.enabled = icono.sprite != null;
        icono.preserveAspect = true;
        Ubicar(icono.rectTransform, Izquierda, 33f, 0f, 38f, 38f);

        if (texto != null)
        {
            Ubicar(texto.rectTransform, Izquierda, 119f, 0f, 126f, 37f);
            Texto(texto, 22f);
            texto.color = new Color32(246, 196, 238, 255);
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.raycastTarget = false;
            texto.transform.SetAsLastSibling();
        }
    }

    private void ActualizarEsfuerzo(float delta)
    {
        if (esfuerzo == null)
        {
            return;
        }
        if (!esfuerzo.gameObject.activeInHierarchy)
        {
            aparicionEsfuerzo = 0f;
            grupoEsfuerzo.alpha = 0f;
            return;
        }

        aparicionEsfuerzo = Mathf.MoveTowards(aparicionEsfuerzo, 1f, delta / 0.16f);
        float entrada = Mathf.SmoothStep(0f, 1f, aparicionEsfuerzo);
        grupoEsfuerzo.alpha = entrada;
        float escala = Mathf.Lerp(0.9f, 1f, entrada);
        esfuerzo.localScale = new Vector3(escala, escala, 1f);

        float pulso = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * (Mathf.PI * 2f / 1.8f));
        Color color = resplandorEsfuerzo.color;
        color.a = Mathf.Lerp(0.16f, 0.42f, pulso);
        resplandorEsfuerzo.color = color;
    }

    private void AjustarPuntosAccion()
    {
        Unidad activa = batalla.unidadActiva;
        int circulos = ContarVisibles(contadorAP);
        int capacidad = activa != null ? Mathf.Max(0, Mathf.Max((int)activa.mod_maxAccionP, (int)activa.ObtenerAPActual())) : circulos;
        float anchoBarra = barraJugador.rect.width;
        if (capacidad == capacidadAPAnterior && circulos == circulosAPAnteriores && Mathf.Approximately(anchoBarra, anchoAPAnterior))
        {
            return;
        }
        capacidadAPAnterior = capacidad;
        circulosAPAnteriores = circulos;
        anchoAPAnterior = anchoBarra;

        int cantidad = Mathf.Max(capacidad, circulos);
        float espacio = Mathf.Max(0f, anchoBarra - InicioCirculosAP - 63f);
        float paso = Mathf.Min(41f, espacio / Mathf.Max(1, cantidad));
        float diametro = paso * (31f / 41f);
        float anchoCirculos = paso * cantidad;
        float fin = InicioCirculosAP + anchoCirculos;
        const float inicioPlaca = 57f;
        Ubicar(placaAP.rectTransform, ArribaIzquierda, (inicioPlaca + fin + 14f) * 0.5f,
            CentroPlacaAP, fin + 14f - inicioPlaca, AltoPlacaAP);
        Ubicar(remateAPIzquierdo?.rectTransform, Izquierda, -6f, -12f, 80f, 30f);
        Ubicar(remateAPDerecho?.rectTransform, new Vector2(1f, 0.5f), 6f, -12f, 80f, 30f);
        if (remateAPDerecho != null)
        {
            remateAPDerecho.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        Ubicar(contadorAP, ArribaIzquierda, InicioCirculosAP + anchoCirculos * 0.5f,
            CentroPlacaAP, anchoCirculos, diametro);
        if (grillaAP != null)
        {
            grillaAP.cellSize = Vector2.one * diametro;
            grillaAP.spacing = new Vector2(paso - diametro, 0f);
        }
        Ubicar(esfuerzo, ArribaIzquierda, fin + 22f + AnchoEsfuerzo * 0.5f,
            CentroPlacaAP, AnchoEsfuerzo, AltoPlacaAP);

        int mostrar = cavidadAP != null ? capacidad : 0;
        while (cavidadesAP.Count < mostrar)
        {
            Image fondo = NuevaImagen(placaAP.rectTransform, "Cavidad de PA");
            fondo.sprite = cavidadAP;
            cavidadesAP.Add(fondo);
        }
        for (int i = 0; i < cavidadesAP.Count; i++)
        {
            Image fondo = cavidadesAP[i];
            fondo.enabled = i < mostrar;
            if (fondo.enabled)
            {
                Ubicar(fondo.rectTransform, Izquierda, InicioCirculosAP - inicioPlaca + diametro * 0.5f + i * paso,
                    0f, diametro, diametro);
            }
        }
    }

    private void PrepararPasarTurno()
    {
        Image impacto = terminarTurno.GetComponent<Image>();
        if (impacto != null)
        {
            impacto.color = Color.clear;
            impacto.raycastTarget = true;
            impacto.canvasRenderer.cullTransparentMesh = false;
        }

        botonPasarTurno = terminarTurno.GetComponent<Button>();
        if (botonPasarTurno != null)
        {
            botonPasarTurno.transition = Selectable.Transition.None;
        }

        TextMeshProUGUI texto = terminarTurno.GetComponentInChildren<TextMeshProUGUI>(true);
        RectTransform grupo = NuevaImagen(terminarTurno, "Placa animada de terminar turno").rectTransform;
        Estirar(grupo);
        grupo.GetComponent<Image>().enabled = false;

        avisoTurno = NuevaImagen(grupo, "Resplandor de AP agotados");
        Estirar(avisoTurno.rectTransform);
        avisoTurno.rectTransform.offsetMin = new Vector2(-14f, -12f);
        avisoTurno.rectTransform.offsetMax = new Vector2(14f, 12f);
        avisoTurno.sprite = CrearSpriteAvisoTurno();
        avisoTurno.color = new Color32(255, 202, 119, 0);

        Image frente = NuevaImagen(grupo, "Pizarra de terminar turno");
        Estirar(frente.rectTransform);
        Vestir(frente, false);
        if (marcoPasarTurno != null)
        {
            frente.sprite = marcoPasarTurno;
        }
        frente.color = new Color32(227, 214, 195, 255);
        frente.raycastTarget = impacto == null;
        if (botonPasarTurno != null)
        {
            botonPasarTurno.targetGraphic = frente;
        }
        if (texto != null)
        {
            texto.rectTransform.SetParent(grupo, false);
            Ubicar(texto.rectTransform, Centro, 0f, 0f, 172f, 52f);
            Texto(texto, 24f, TipografiaInterfaz.Rotulo);
            texto.fontStyle |= FontStyles.UpperCase;
        }
        UIPizarraRespuestaBoton.Instalar(terminarTurno.gameObject, frente, grupo);
    }

    private void Ornamentar(RectTransform panel, float tamano, float opacidad)
    {
        if (cantonera == null)
        {
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            bool izquierda = (i & 1) == 0;
            bool arriba = i < 2;
            Vector2 ancla = new Vector2(izquierda ? 0f : 1f, arriba ? 1f : 0f);
            Image esquina = NuevaImagen(panel, "Cantonera de bronce");
            esquina.sprite = cantonera;
            esquina.preserveAspect = true;
            esquina.color = new Color(0.85f, 0.79f, 0.69f, opacidad);
            float margen = tamano * 0.43f;
            Ubicar(esquina.rectTransform, ancla, izquierda ? margen : -margen, arriba ? -margen : margen, tamano, tamano);
            esquina.rectTransform.localScale = new Vector3(izquierda ? 1f : -1f, arriba ? 1f : -1f, 1f);
        }
    }

    private Image CrearSeparador(string nombre)
    {
        Image separador = NuevaImagen(barraJugador, nombre);
        separador.color = BronceTenue;
        return separador;
    }

    private void LateUpdate()
    {
        if (canvas == null || canvas.rect.width < 1f)
        {
            return;
        }

        float objetivoValentia = batalla.PunteroSobreValentia ? 1f : 0f;
        if (aperturaValentia != objetivoValentia)
        {
            AplicarAperturaValentia(Mathf.MoveTowards(aperturaValentia, objetivoValentia, Time.unscaledDeltaTime / 0.14f));
        }

        placaRonda.enabled = batalla.rondaText.isActiveAndEnabled;
        if (fadeRonda == null)
        {
            batalla.rondaText.TryGetComponent(out fadeRonda);
        }
        placaRonda.canvasRenderer.SetAlpha(fadeRonda != null ? fadeRonda.alpha : 1f);
        ActualizarAvisoTurno(Time.unscaledDeltaTime);
        float ancho = canvas.rect.width;
        int retratos = ContarVisibles(iniciativa);
        int activas = ContarVisibles(botonera);
        int cantidadPasivas = ContarVisibles(pasivas);
        bool consumibleA = batalla.botonConsumibleA != null && batalla.botonConsumibleA.activeSelf;
        bool consumibleB = batalla.botonConsumibleB != null && batalla.botonConsumibleB.activeSelf;
        int estadoConsumibles = (consumibleA ? 1 : 0) + (consumibleB ? 2 : 0);
        bool cambioAncho = !Mathf.Approximately(ancho, anchoAnterior);

        if (cambioAncho || retratos != retratosAnteriores)
        {
            AjustarSuperior(ancho, retratos);
        }
        bool reserva = NecesitaReserva();
        if (reserva != reservaVisible)
        {
            reservaVisible = reserva;
            if (!reserva && obstaculoInactivo != null) TooltipBatalla.Instance?.OcultarDe(obstaculoInactivo);
            if (obstaculoInactivo != null) obstaculoInactivo.gameObject.SetActive(reserva);
            activasAnteriores = -1;
        }
        if (cambioAncho || activas != activasAnteriores || cantidadPasivas != pasivasAnteriores ||
            estadoConsumibles != consumiblesAnteriores || batalla.unidadActiva != unidadAnterior)
        {
            AjustarInferior(ancho, activas, cantidadPasivas, consumibleA, consumibleB);
        }
        AjustarModoRapido();
        perimetro?.Actualizar(ancho, placaRonda.enabled, fadeRonda != null ? fadeRonda.alpha : 1f);
        AjustarPuntosAccion();
        ActualizarEsfuerzo(Time.unscaledDeltaTime);

        anchoAnterior = ancho;
        retratosAnteriores = retratos;
        activasAnteriores = activas;
        pasivasAnteriores = cantidadPasivas;
        consumiblesAnteriores = estadoConsumibles;
        unidadAnterior = batalla.unidadActiva;
    }

    private void ActualizarAvisoTurno(float delta)
    {
        if (avisoTurno == null)
        {
            return;
        }

        Unidad activa = batalla.unidadActiva;
        bool sinAP = terminarTurno.gameObject.activeInHierarchy && barraJugador.gameObject.activeInHierarchy
            && botonPasarTurno != null && botonPasarTurno.isActiveAndEnabled && botonPasarTurno.IsInteractable()
            && activa != null && activa.ObtenerAPActual() <= 0f && !batalla.bOcupado
            && !batalla.EntradaBatallaBloqueadaPorUI && !activa.TryGetComponent<IAUnidad>(out _);

        intensidadAvisoTurno = Mathf.MoveTowards(intensidadAvisoTurno, sinAP ? 1f : 0f, delta * 5f);
        float pulso = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * (Mathf.PI * 2f / 2.7f));
        float alpha = intensidadAvisoTurno * Mathf.Lerp(0.33f, 0.60f, pulso);
        Color color = avisoTurno.color;
        if (!Mathf.Approximately(alpha, color.a))
        {
            color.a = alpha;
            avisoTurno.color = color;
        }
    }

    private Sprite CrearSpriteAvisoTurno() => CrearSpriteResplandorRectangular(out texturaAvisoTurno);

    internal static Sprite CrearSpriteResplandorRectangular(out Texture2D textura, bool segmentado = false)
    {
        // Halo suavizado de un rectángulo redondeado, ajustado a la proporción de la placa.
        const int ancho = 128;
        const int alto = 48;
        const float radio = 3.5f;
        const float difusion = 2.35f;
        var pixeles = new Color32[ancho * alto];
        for (int y = 0; y < alto; y++)
        {
            float dy = Mathf.Abs(y + 0.5f - alto * 0.5f) - 18f + radio;
            for (int x = 0; x < ancho; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - ancho * 0.5f) - 57f + radio;
                float exterior = new Vector2(Mathf.Max(0f, dx), Mathf.Max(0f, dy)).magnitude;
                float distancia = exterior + Mathf.Min(0f, Mathf.Max(dx, dy)) - radio;
                float curva = Mathf.Exp(-0.5f * Mathf.Pow((distancia - 1f) / difusion, 2f));
                pixeles[y * ancho + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(curva * 255f));
            }
        }
        textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.SetPixels32(pixeles);
        textura.Apply(false, true);
        return segmentado
            ? Sprite.Create(textura, new Rect(0f, 0f, ancho, alto), Centro, 100f, 0, SpriteMeshType.FullRect, Vector4.one * 13f)
            : Sprite.Create(textura, new Rect(0f, 0f, ancho, alto), Centro);
    }

    private void OnDestroy()
    {
        perimetro?.Limpiar();
        if (Application.isPlaying)
        {
            Destroy(spriteAvisoTurno);
            Destroy(texturaAvisoTurno);
            Destroy(spriteEsfuerzo);
            Destroy(texturaEsfuerzo);
            Destroy(cantonera);
            Destroy(marcoPasarTurno);
            Destroy(cartelaGotica);
            Destroy(remateAP);
            Destroy(gemaAP);
            Destroy(gemaAPMarcada);
            Destroy(cavidadAP);
            Destroy(rellenoValentia);
        }
    }

    private void OnDisable()
    {
        if (obstaculoInactivo != null) TooltipBatalla.Instance?.OcultarDe(obstaculoInactivo);
        if (valentia != null)
        {
            AplicarAperturaValentia(0f);
        }
        perimetro?.OcultarCompartidos();
    }

    private void AjustarSuperior(float ancho, int retratos)
    {
        float anchoRetratos = AnchoFila(retratos, 88f, 6f);
        float escalaBandera = Mathf.Clamp(ancho / 1080f, 0.62f, 1f);
        float margenBanderas = 2f * (AnchoBandera * escalaBandera + 149f);
        float escala = Mathf.Min(1f, Mathf.Max(60f, ancho - margenBanderas) / Mathf.Max(1f, anchoRetratos));
        float anchoMarco = anchoRetratos * escala + 24f;
        filaSuperior.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, anchoMarco);
        Ubicar(iniciativa, Centro, 0f, -1f, anchoRetratos, 78f, escala);
        // La argolla abraza el riel donde termina el empalme superior de cada lado.
        float extremo = anchoMarco * 0.5f + 95f;
        float centroBandera = 62f - AltoBandera * escalaBandera * 0.5f;
        Ubicar(refuerzoAliado, Centro, -extremo, centroBandera, AnchoBandera, AltoBandera, escalaBandera);
        Ubicar(refuerzoEnemigo, Centro, extremo, centroBandera, AnchoBandera, AltoBandera, escalaBandera);

        foreach (Transform retrato in iniciativa)
        {
            if (!retrato.gameObject.activeSelf)
            {
                continue;
            }
            UITarjetaBarraOrdenTurno tarjeta = retrato.GetComponentInChildren<UITarjetaBarraOrdenTurno>(true);
            if (tarjeta == null)
            {
                continue;
            }
            Ubicar(tarjeta.BarraVida?.transform as RectTransform, Centro, 0f, -38f, 75f, 13f);
            Image indicador = tarjeta.Actual?.GetComponent<Image>();
            if (indicador != null)
            {
                indicador.sprite = null;
                indicador.type = Image.Type.Simple;
                indicador.color = Marfil;
                indicador.raycastTarget = false;
                Ubicar(indicador.rectTransform, Centro, 0f, -29f, 69f, 4f);
            }
        }
    }

    private void AjustarInferior(float ancho, int activas, int cantidadPasivas, bool tieneA, bool tieneB)
    {
        // Un único bloque de identidad, incluso con pasivas extra de equipo.
        float anchoGrilla = AnchoFila(cantidadPasivas, CeldaPasiva, SeparacionPasiva);
        float anchoIdentidad = Mathf.Max(AnchoIdentidad, 116f + anchoGrilla * EscalaPasivas);
        float centroNombre = (98f + anchoIdentidad) * 0.5f;
        bool hayPasivas = cantidadPasivas > 0;
        if (nombreActor != null)
            Ubicar(nombreActor.rectTransform, Izquierda, centroNombre, hayPasivas ? 21f : 0f,
                anchoIdentidad - 106f, hayPasivas ? 41f : 76f);
        Ubicar(pasivas, Izquierda, centroNombre, -21f, anchoGrilla, CeldaPasiva, EscalaPasivas);
        if (fondoPasivas != null)
        {
            fondoPasivas.enabled = hayPasivas;
            Ubicar(fondoPasivas.rectTransform, Izquierda, centroNombre, -21f,
                anchoGrilla * EscalaPasivas + 12f, CeldaPasiva * EscalaPasivas + 10f);
        }

        int cantidad = (tieneA ? 1 : 0) + (tieneB ? 1 : 0);
        float centroObjetos = anchoIdentidad + AnchoConsumible * 0.5f;
        Ubicar(consumibles, Izquierda, centroObjetos, 0f, AnchoConsumible, 86f);
        Ubicar(batalla.botonConsumibleA?.transform as RectTransform, Centro, 0f, tieneB ? 21f : 0f, 39f, 39f);
        Ubicar(batalla.botonConsumibleB?.transform as RectTransform, Centro, 0f, tieneA ? -21f : 0f, 39f, 39f);

        float inicioActivas = anchoIdentidad + (cantidad > 0 ? AnchoConsumible : 0f) + Separacion;
        float anchoHabilidades = AnchoFila(activas, CeldaActiva, EntreActivas);
        float anchoFila = AnchoFila(activas + (reservaVisible ? 1 : 0), CeldaActiva, EntreActivas);
        float inicioRapido = inicioActivas + anchoFila + 16f;
        float anchoTotal = inicioRapido + 57f + AnchoPasarTurno + 12f;
        float escala = EscalaHUD * Mathf.Min(1f, (ancho - Mathf.Min(100f, ancho * 0.1f)) / anchoTotal);
        Ubicar(barraJugador, CentroAbajo, 0f, 9f * EscalaHUD + 55f * escala, anchoTotal, 110f, escala);
        Ubicar(separadorAcciones.rectTransform, Izquierda, inicioActivas - 7f, 0f, 1f, 82f);
        Ubicar(botonera, Izquierda, inicioActivas + anchoHabilidades * 0.5f, 0f, anchoHabilidades, CeldaActiva);
        if (reservaVisible && obstaculoInactivo != null)
            Ubicar(obstaculoInactivo.rectTransform, Izquierda, inicioActivas + anchoFila - CeldaActiva * 0.5f,
                0f, CeldaActiva, CeldaActiva);
        Ubicar(separadorUtilidades.rectTransform, Izquierda, inicioRapido - 9f, 0f, 1f, 82f);
        separadorUtilidades.enabled = anchoFila > 0f;
        float centroTurno = inicioRapido + 57f + AnchoPasarTurno * 0.5f;
        Ubicar(terminarTurno, CentroAbajo, (centroTurno - anchoTotal * 0.5f) * escala,
            barraJugador.anchoredPosition.y, AnchoPasarTurno, AltoPasarTurno, escala);
        posicionModoRapidoJugador = new Vector2((inicioRapido + 15f - anchoTotal * 0.5f) * escala,
            barraJugador.anchoredPosition.y);
        Ubicar(modoRapido, CentroAbajo, posicionModoRapidoJugador.x, posicionModoRapidoJugador.y, 48f, 48f, escala);

        foreach (Transform hijo in botonera)
        {
            if (hijo.Find("Borde de habilidad") == null)
            {
                Image borde = CrearBordeAnimado((RectTransform)hijo, "Borde de habilidad",
                    new Color32(228, 204, 161, 255));
                borde.transform.SetSiblingIndex(1);

                var atajo = hijo.Find("Hotkey")?.GetComponent<TextMeshProUGUI>();
                Ubicar(atajo?.rectTransform, Centro, -26f, 30f, 23f, 21f);
                Texto(atajo, 17f);
            }
        }
    }

    // Ambos rectángulos se calculan en el espacio del padre de la ayuda, también con escalado de interfaz.
    internal bool IntentarAnclarAyuda(RectTransform origen, RectTransform panel, out Vector2 desplazamiento)
    {
        desplazamiento = Vector2.zero;
        if (panel.parent is not RectTransform padre || !origen.IsChildOf(barraJugador)) return false;
        Vector2 centro = padre.InverseTransformPoint(origen.TransformPoint(origen.rect.center));
        Vector2 altoBoton = padre.InverseTransformPoint(origen.TransformPoint(new Vector2(0f, origen.rect.yMax)));
        Vector2 mitad = Vector2.Scale(panel.rect.size, panel.localScale) * 0.5f;
        Rect limites = padre.rect;
        const float margen = 10f;
        if (mitad.x * 2f > limites.width - 2f * margen) return false;
        float x = Mathf.Clamp(centro.x, limites.xMin + margen + mitad.x, limites.xMax - margen - mitad.x);
        float piso = altoBoton.y;
        // No cubrir los PA, el nombre ni las pasivas al comparar habilidades.
        foreach (RectTransform placa in new[] { barraJugador, placaAP.rectTransform, esfuerzo })
        {
            if (placa == null || !placa.gameObject.activeInHierarchy) continue;
            Vector2 izq = padre.InverseTransformPoint(placa.TransformPoint(placa.rect.min));
            Vector2 der = padre.InverseTransformPoint(placa.TransformPoint(placa.rect.max));
            if (x + mitad.x > izq.x && x - mitad.x < der.x) piso = Mathf.Max(piso, der.y);
        }
        // Las descripciones muy largas conservan el posicionador de campaña y toda la información.
        if (piso + 2f * (margen + mitad.y) > limites.yMax) return false;
        Vector2 destino = new Vector2(x, piso + margen + mitad.y);
        Vector2 actual = padre.InverseTransformPoint(panel.TransformPoint(panel.rect.center));
        desplazamiento = destino - actual;
        panel.anchoredPosition += desplazamiento;
        return true;
    }

    private void AjustarModoRapido()
    {
        if (modoRapido == null || avisosTurnoIA == null || !(modoRapido.parent is RectTransform padre))
            return;

        Vector2 posicion = posicionModoRapidoJugador;
        Vector2 mitadBoton = modoRapido.rect.size * (modoRapido.localScale.x * 0.5f);
        foreach (TextMeshProUGUI aviso in avisosTurnoIA)
        {
            if (aviso == null || !aviso.isActiveAndEnabled)
                continue;

            Bounds tinta = aviso.textBounds;
            Vector2 esquina = tinta.size.x > 0f ? (Vector2)tinta.max : aviso.rectTransform.rect.max;
            Vector2 limite = padre.InverseTransformPoint(aviso.rectTransform.TransformPoint(esquina));
            float x = limite.x - padre.rect.center.x + MargenModoRapido + mitadBoton.x;
            float maxX = padre.rect.width * 0.5f - mitadBoton.x - MargenModoRapido;
            posicion.x = Mathf.Min(Mathf.Max(posicion.x, x), maxX);
            if (x > maxX)
                posicion.y = Mathf.Max(posicion.y, limite.y - padre.rect.yMin + mitadBoton.y + MargenModoRapido);
        }
        modoRapido.anchoredPosition = posicion;
    }

    private Image CrearBordeAnimado(RectTransform boton, string nombre, Color color)
    {
        Image borde = NuevaImagen(boton, nombre);
        Estirar(borde.rectTransform);
        Vestir(borde, false);
        borde.fillCenter = false;
        borde.color = color;
        UIPizarraRespuestaBoton.Instalar(boton.gameObject, borde);
        return borde;
    }

    internal static Sprite CargarSprite(string nombre, int borde = 0)
    {
        return CargarSprite(nombre, Vector4.one * borde);
    }

    private static Sprite CrearGemaAP(Sprite original)
    {
        if (original == null)
        {
            return null;
        }

        // Recortar el aire transparente del recurso original para encajarlo en la cavidad.
        Rect rect = original.rect;
        Vector4 margen = DataUtility.GetPadding(original);
        Rect gema = Rect.MinMaxRect(rect.xMin + Mathf.Floor(margen.x), rect.yMin + Mathf.Floor(margen.y),
            rect.xMax - Mathf.Floor(margen.z), rect.yMax - Mathf.Floor(margen.w));
        return Sprite.Create(original.texture, gema, Centro, original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    internal static Sprite CargarSprite(string nombre, Vector4 borde)
    {
        Texture2D textura = Resources.Load<Texture2D>(RutaArte + nombre);
        if (textura == null)
        {
            return null;
        }
        return Sprite.Create(textura, new Rect(0f, 0f, textura.width, textura.height), Centro,
            100f, 0, SpriteMeshType.FullRect, borde);
    }

    private void Vestir(Image imagen, bool raycast)
    {
        if (imagen == null)
        {
            return;
        }
        imagen.sprite = marco;
        imagen.type = Image.Type.Sliced;
        imagen.color = Color.white;
        imagen.pixelsPerUnitMultiplier = 1.8f;
        imagen.raycastTarget = raycast;
    }

    private void Texto(TextMeshProUGUI texto, float tamano, TMP_FontAsset variante = null)
    {
        if (texto == null)
        {
            return;
        }
        if (fuente != null)
        {
            TipografiaInterfaz.Asignar(texto, variante ?? fuente);
        }
        texto.color = Marfil;
        texto.fontStyle &= ~(FontStyles.Underline | FontStyles.Strikethrough);
        texto.fontSize = tamano;
        texto.fontSizeMax = tamano;
        texto.fontSizeMin = tamano * 0.66f;
        texto.enableAutoSizing = true;
        texto.alignment = TextAlignmentOptions.Center;
        texto.margin = Vector4.zero;
        // El escalado global guardo los tamaños de la escena (min/max 0, sin autoajuste); si los vuelve a
        // aplicar con el autoajuste ya activo, el texto queda en tamaño 0 e invisible. Registrar los nuevos.
        EscaladoFuentesGlobal.RegistrarTamanoBase(texto);
    }

    internal static Image NuevaImagen(RectTransform padre, string nombre)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        objeto.layer = padre.gameObject.layer;
        objeto.transform.SetParent(padre, false);
        Image imagen = objeto.GetComponent<Image>();
        imagen.raycastTarget = false;
        return imagen;
    }

    internal static void Ubicar(RectTransform rect, Vector2 ancla, float x, float y, float ancho, float alto, float escala = 1f)
    {
        if (rect == null)
        {
            return;
        }
        rect.anchorMin = ancla;
        rect.anchorMax = ancla;
        rect.pivot = Centro;
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localScale = new Vector3(escala, escala, 1f);
    }

    internal static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private static void ConfigurarGrilla(GridLayoutGroup grilla, float ancho, float alto, float separacion, int filas = 1)
    {
        if (grilla == null)
        {
            return;
        }
        grilla.padding = new RectOffset();
        grilla.cellSize = new Vector2(ancho, alto);
        grilla.spacing = new Vector2(separacion, filas > 1 ? separacion : 0f);
        grilla.startAxis = filas > 1 ? GridLayoutGroup.Axis.Vertical : GridLayoutGroup.Axis.Horizontal;
        grilla.childAlignment = TextAnchor.MiddleCenter;
        grilla.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grilla.constraintCount = filas;
    }

    private static int ContarVisibles(RectTransform fila)
    {
        if (fila == null)
        {
            return 0;
        }
        int cantidad = 0;
        foreach (Transform hijo in fila)
        {
            if (hijo.gameObject.activeSelf)
            {
                cantidad++;
            }
        }
        return cantidad;
    }

    private static float AnchoFila(int cantidad, float ancho, float separacion)
    {
        return cantidad * ancho + Mathf.Max(0, cantidad - 1) * separacion;
    }
}
