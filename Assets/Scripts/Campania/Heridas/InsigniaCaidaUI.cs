using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Detalle de una tirada de Gravedad (SistemaHeridasCampania.ResolverCaida), para mostrarlo en la pantalla de resultados.
public sealed class DetalleCaidaCampania
{
    public ResultadoCaidaCampania resultado;
    public int dado;
    public int bonus;
    public int dc;
    public int dcSobrante;
    public float danioSobrante;
    public int dcCicatrices;
    public int cicatricesPrevias;
    public int dcDerrota;
    public int dcEndeble;
    public bool tutorial;
    public int cicatricesTotales;
    public GravedadHeridaCampania gravedadFinal;
    public float horasHerida;
    public float horasMoribundo;
    public bool enCamilla;
    // Tirada de Fortaleza por desgaste (no cayo, pero termino con 40% de Vida o menos). Sin cicatriz.
    public bool porDesgaste;
    public int porcentajeVida;

    public int Total => dado + bonus;
    public int Margen => Total - dc;

    private const string ColorCausa = "#E2CB9B";
    private const string ColorImpacto = "#FFB3A8";
    private const string ColorRecuperacion = "#B6E2BB";

    // La tirada y la herida que queda pueden diferir si ya tenía una más grave.
    public ResultadoCaidaCampania ResultadoVisible =>
        (resultado == ResultadoCaidaCampania.Leve || resultado == ResultadoCaidaCampania.Grave)
        && (int)gravedadFinal > (int)resultado ? (ResultadoCaidaCampania)(int)gravedadFinal : resultado;

    public string NombreVisible()
    {
        return porDesgaste && resultado == ResultadoCaidaCampania.Nada
            ? T("Resistió", "Held up", "Resistiu", "挺住了")
            : NombreResultado(ResultadoVisible);
    }

    private static void TituloSeccion(System.Text.StringBuilder sb, string titulo, string color)
    {
        sb.Append("\n\n<color=").Append(color).Append("><b>").Append(titulo).Append("</b></color>\n");
    }

    public string Tooltip(string nombre)
    {
        var sb = new System.Text.StringBuilder();
        var tono = ColorUtility.ToHtmlStringRGB(ColorResultado(ResultadoVisible));
        sb.Append("<size=112%><b>").Append(nombre).Append("</b></size>\n")
            .Append("<size=112%><b><color=#").Append(tono).Append(">").Append(NombreVisible())
            .Append("</color></b></size>");

        TituloSeccion(sb, T("Causa y tirada", "Cause & roll", "Causa e rolagem", "原因与检定"), ColorCausa);
        if (porDesgaste)
        {
            sb.Append(T("Terminó en pie con ", "Stayed on their feet with ", "Terminou de pé com ", "未倒下，战斗结束时剩余 "))
                .Append(porcentajeVida).Append(T("% de vida.", "% health.", "% de vida.", "% 生命。"));
        }
        else
        {
            sb.Append(T("Cayó en combate.", "Fell in battle.", "Caiu em combate.", "在战斗中倒下。"));
        }
        sb.Append("\n").Append(T("Fortaleza: ", "Fortitude: ", "Fortaleza: ", "坚韧："))
            .Append("1d20 (").Append(dado).Append(")").Append(bonus >= 0 ? " + " : " − ")
            .Append(Mathf.Abs(bonus)).Append(" = <b>").Append(Total).Append("</b>")
            .Append(T(" contra DC ", " vs. DC ", " contra CD ", " 对抗 DC ")).Append(dc)
            .Append(Margen >= 0 ? "  <color=#B6E2BB>(" : "  <color=#FFB3A8>(")
            .Append(Margen.ToString("+0;-0;0")).Append(")</color>");

        if (!porDesgaste && (dcSobrante > 0 || dcCicatrices > 0 || dcDerrota > 0 || dcEndeble > 0))
        {
            sb.Append("\n<size=90%>").Append(T("DC: base ", "DC: base ", "CD: base ", "DC：基础 "))
                .Append(SistemaHeridasCampania.DcBaseGravedad);
            if (dcSobrante > 0)
                sb.Append(" · +").Append(dcSobrante).Append(T(" daño sobrante (", " excess damage (", " dano excedente (", " 溢出伤害（"))
                    .Append(Mathf.RoundToInt(danioSobrante)).Append(T(")", ")", ")", "）"));
            if (dcCicatrices > 0)
                sb.Append(" · +").Append(dcCicatrices).Append(T(" por cicatrices (", " from scars (", " por cicatrizes (", " 来自伤疤（"))
                    .Append(cicatricesPrevias).Append(T(")", ")", ")", "）"));
            if (dcDerrota > 0)
                sb.Append(" · +").Append(dcDerrota).Append(T(" derrota", " defeat", " derrota", " 战败"));
            if (dcEndeble > 0)
                sb.Append(" · +").Append(dcEndeble).Append(T(" Endeble", " Frail", " Frágil", " 虚弱"));
            sb.Append("</size>");
        }

        if (tutorial)
            sb.Append("\n<size=90%>").Append(T("Tutorial: como máximo, herida leve; sin cicatriz.",
                "Tutorial: light wound at most; no scar.", "Tutorial: no máximo, ferida leve; sem cicatriz.",
                "教程：最多造成轻伤，不留伤疤。")).Append("</size>");

        TituloSeccion(sb, T("Efecto", "Effect", "Efeito", "效果"), ColorImpacto);
        if (resultado == ResultadoCaidaCampania.Nada)
            sb.Append(T("Sin heridas nuevas.", "No new wounds.", "Sem novas feridas.", "没有新伤。"));
        else if (ResultadoVisible == ResultadoCaidaCampania.Leve || ResultadoVisible == ResultadoCaidaCampania.Grave)
        {
            sb.Append(T("−1 a los atributos", "−1 to attributes", "−1 nos atributos", "属性 −1"));
            if (ResultadoVisible == ResultadoCaidaCampania.Grave)
                sb.Append(T(" · Baja Moral", " · Low Morale", " · Moral Baixa", " · 士气低落"));
            if (ResultadoVisible != resultado)
                sb.Append("\n").Append(T("La tirada dio herida leve. La grave anterior se mantiene y vuelve a empezar a curarse.",
                    "The roll gave a light wound. The previous severe wound remains and its recovery restarts.",
                    "A rolagem deu ferida leve. A ferida grave anterior permanece e a cura recomeça.",
                    "检定结果为轻伤。原有的重伤仍然保留，并重新开始恢复。"));
        }
        else if (ResultadoVisible == ResultadoCaidaCampania.Moribundo)
            sb.Append(T("Necesita una camilla para sobrevivir.", "Needs a stretcher to survive.",
                "Precisa de uma maca para sobreviver.", "需要担架才能存活。"));
        else
            sb.Append(T("No sobrevive a sus heridas.", "Does not survive their wounds.",
                "Não sobrevive aos ferimentos.", "因伤死亡。"));

        if (!porDesgaste && !tutorial && resultado != ResultadoCaidaCampania.Muerte && cicatricesTotales > cicatricesPrevias)
            sb.Append("\n+").Append(cicatricesTotales - cicatricesPrevias)
                .Append(T(" cicatriz (total: ", " scar (total: ", " cicatriz (total: ", " 处伤疤（共 "))
                .Append(cicatricesTotales).Append(T(")", ")", ")", " 处）"));

        if (ResultadoVisible == ResultadoCaidaCampania.Leve || ResultadoVisible == ResultadoCaidaCampania.Grave)
        {
            TituloSeccion(sb, T("Recuperación", "Recovery", "Recuperação", "恢复"), ColorRecuperacion);
            sb.Append("~").Append(SistemaHeridasCampania.Horas(horasHerida))
                .Append(T(" restantes · la camilla acelera la curación.", " remaining · a stretcher speeds healing.",
                    " restantes · a maca acelera a cura.", " 后恢复 · 担架可加快恢复。"));
        }
        else if (ResultadoVisible == ResultadoCaidaCampania.Moribundo)
        {
            TituloSeccion(sb, T("Atención", "Care", "Cuidados", "救护"), enCamilla ? ColorRecuperacion : ColorImpacto);
            sb.Append(enCamilla
                    ? T("En camilla · se estabiliza en ~", "On a stretcher · stabilizes in ~", "Na maca · estabiliza em ~", "已安置在担架上 · 约 ")
                    : T("Sin camilla · morirá en ", "No stretcher · dies in ", "Sem maca · morre em ", "未安置在担架上 · "))
                .Append(SistemaHeridasCampania.Horas(enCamilla ? horasHerida : horasMoribundo))
                .Append(enCamilla ? T(".", ".", ".", " 后稳定。") : T(" si no recibe atención.", " without care.", " sem cuidados.", " 后若未获救护将死亡。"));
        }
        return sb.ToString();
    }

    private static string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);

    public static string NombreResultado(ResultadoCaidaCampania resultado)
    {
        switch (resultado)
        {
            case ResultadoCaidaCampania.Nada: return T("Ileso", "Unharmed", "Ileso", "无伤");
            case ResultadoCaidaCampania.Leve: return T("Herida Leve", "Light Wound", "Ferida Leve", "轻伤");
            case ResultadoCaidaCampania.Grave: return T("Herida Grave", "Severe Wound", "Ferida Grave", "重伤");
            case ResultadoCaidaCampania.Moribundo: return T("Moribundo", "Dying", "Moribundo", "濒死");
            default: return T("Muerto", "Dead", "Morto", "死亡");
        }
    }

    public static Color ColorResultado(ResultadoCaidaCampania resultado)
    {
        switch (resultado)
        {
            case ResultadoCaidaCampania.Nada: return new Color(0.62f, 0.82f, 0.56f, 1f);
            case ResultadoCaidaCampania.Leve: return new Color(0.92f, 0.78f, 0.42f, 1f);
            case ResultadoCaidaCampania.Grave: return new Color(0.92f, 0.5f, 0.3f, 1f);
            case ResultadoCaidaCampania.Moribundo: return new Color(0.9f, 0.25f, 0.22f, 1f);
            default: return new Color(0.62f, 0.6f, 0.6f, 1f);
        }
    }
}

// Placa dentro del marco del retrato y desglose al pasar el mouse.
public static class InsigniaCaidaUI
{
    public const string NombreObjeto = "InsigniaCaida";

    public static void Colocar(Transform retrato, Personaje personaje, DetalleCaidaCampania detalle)
    {
        if (retrato == null || personaje == null || detalle == null || !(retrato.Find("Marco") is RectTransform marco))
            return;

        Transform vieja = marco.Find(NombreObjeto);
        if (vieja != null)
        {
            vieja.gameObject.SetActive(false);
            Object.Destroy(vieja.gameObject);
        }

        var contenedor = VistaCampaniaUI.Rect(marco, NombreObjeto);
        contenedor.anchorMin = Vector2.zero;
        contenedor.anchorMax = Vector2.one;
        contenedor.offsetMin = contenedor.offsetMax = Vector2.zero;

        Color color = DetalleCaidaCampania.ColorResultado(detalle.ResultadoVisible);
        var rect = VistaCampaniaUI.Rect(contenedor, "Placa");
        rect.anchorMin = new Vector2(0.085f, 0.018f);
        rect.anchorMax = new Vector2(0.915f, 0.346f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        VistaCampaniaUI.Sólido(rect, new Color32(15, 12, 11, 255), true);
        var marcoPlaca = VistaCampaniaUI.Rect(rect, "Marco de la placa");
        marcoPlaca.anchorMin = Vector2.zero;
        marcoPlaca.anchorMax = Vector2.one;
        marcoPlaca.offsetMin = marcoPlaca.offsetMax = Vector2.zero;
        var arte = VistaCampaniaUI.Sólido(marcoPlaca, Color.Lerp(Color.white, color, 0.72f));
        SequitoPanelVisual.AplicarArteBoton(arte);
        arte.pixelsPerUnitMultiplier = 9f;

        var texto = VistaCampaniaUI.Texto(rect, "Resultado", 13f, color, TextAlignmentOptions.Center, FontStyles.Bold);
        texto.rectTransform.anchorMin = new Vector2(0.06f, 0.075f);
        texto.rectTransform.anchorMax = new Vector2(0.94f, 0.925f);
        texto.rectTransform.offsetMin = texto.rectTransform.offsetMax = Vector2.zero;
        texto.text = detalle.NombreVisible();
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        VistaCampaniaUI.AjustarTexto(texto, 1f, 13f);

        bool ganoCicatriz = !detalle.porDesgaste && detalle.cicatricesTotales > detalle.cicatricesPrevias;
        if (detalle.resultado != ResultadoCaidaCampania.Nada || ganoCicatriz)
        {
            var rIcono = VistaCampaniaUI.Rect(contenedor, "Icono");
            rIcono.anchorMin = new Vector2(0.605f, 0.37f);
            rIcono.anchorMax = new Vector2(0.865f, 0.60f);
            rIcono.offsetMin = rIcono.offsetMax = Vector2.zero;
            var icono = VistaCampaniaUI.Sólido(rIcono,
                detalle.resultado == ResultadoCaidaCampania.Muerte ? new Color32(175, 156, 150, 255) : Color.white);
            icono.sprite = Resources.Load<Sprite>("Imagenes/" + RecursoIcono(detalle.ResultadoVisible));
            icono.preserveAspect = true;
            icono.enabled = icono.sprite != null;
            if (icono.enabled)
                rIcono.gameObject.AddComponent<PulsoBrilloInsigniaCaidaUI>();
        }

        string contenido = detalle.Tooltip(personaje.sNombre);
        rect.gameObject.AddComponent<HoverVistaCampania>()
            .Configurar(vista => MostrarDetalle(vista, rect, contenido));
    }

    private static void MostrarDetalle(HoverVistaCampania vista, RectTransform ancla, string contenido)
    {
        const float ancho = 410f;
        const float margen = 18f;
        TextMeshProUGUI texto = null;
        vista.Mostrar(ancla, new Vector2(ancho, 100f), 1f, false, ventana =>
        {
            VistaCampaniaUI.MarcoDeConsulta(ventana, sobrio: true);
            texto = VistaCampaniaUI.Texto(ventana, "Tirada y consecuencias", 19f, VistaCampaniaUI.Marfil);
            texto.text = contenido;
            texto.textWrappingMode = TextWrappingModes.Normal;
            texto.lineSpacing = 2f;
            texto.rectTransform.anchorMin = Vector2.zero;
            texto.rectTransform.anchorMax = Vector2.one;
            texto.rectTransform.offsetMin = new Vector2(margen, margen);
            texto.rectTransform.offsetMax = new Vector2(-margen, -margen);
        }, _ => Mathf.Ceil(texto.GetPreferredValues(contenido, ancho - 2f * margen, Mathf.Infinity).y) + 2f * margen);
    }

    private static string RecursoIcono(ResultadoCaidaCampania resultado)
    {
        switch (resultado)
        {
            case ResultadoCaidaCampania.Nada: return "camp_cicatriz";
            case ResultadoCaidaCampania.Leve: return "camp_herida_leve";
            case ResultadoCaidaCampania.Grave: return "camp_herida_grave";
            default: return "camp_moribundo";
        }
    }
}

internal sealed class PulsoBrilloInsigniaCaidaUI : MonoBehaviour
{
    private CanvasRenderer renderizador;

    private void Awake()
    {
        renderizador = GetComponent<CanvasRenderer>();
    }

    private void Update()
    {
        float brillo = AccessibilitySettings.ReduceFlashes
            ? 1f
            : 0.91f + 0.09f * Mathf.Cos(Time.unscaledTime * 2.6f);
        renderizador.SetColor(new Color(brillo, brillo, brillo, 1f));
    }
}
