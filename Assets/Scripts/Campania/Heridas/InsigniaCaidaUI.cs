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

    public string NombreVisible()
    {
        return porDesgaste && resultado == ResultadoCaidaCampania.Nada
            ? T("Resistió", "Held up", "Resistiu", "挺住了")
            : NombreResultado(resultado);
    }

    private string TooltipDesgaste(string nombre)
    {
        string color = "#" + ColorUtility.ToHtmlStringRGB(ColorResultado(resultado));
        var sb = new System.Text.StringBuilder();
        sb.Append("<b>").Append(nombre).Append(": <color=").Append(color).Append(">").Append(NombreVisible()).Append("</color></b>");
        sb.Append("\n\n<b>").Append(T("Tirada de Fortaleza por desgaste", "Fortitude roll for battering", "Rolagem de Fortaleza por desgaste", "伤势坚韧检定"))
            .Append("</b>\n");
        sb.Append(T("No cayó, pero terminó con ", "Did not fall, but ended with ", "Não caiu, mas terminou com ", "未倒下，但战斗结束时仅剩 "))
            .Append(porcentajeVida).Append(T("% de Vida.", "% Health.", "% de Vida.", "% 生命。")).Append("\n");
        sb.Append("<size=85%>").Append(T("40% o menos: DC 10 o Herida Leve · 20% o menos: DC 12 o Herida Grave",
            "40% or less: DC 10 or Light Wound · 20% or less: DC 12 or Severe Wound",
            "40% ou menos: DC 10 ou Ferida Leve · 20% ou menos: DC 12 ou Ferida Grave",
            "40%或以下：DC 10，失败轻伤 · 20%或以下：DC 12，失败重伤")).Append("</size>\n");
        sb.Append("1d20 (").Append(dado).Append(") + ").Append(T("Fortaleza", "Fortitude", "Fortaleza", "坚韧")).Append(" (")
            .Append(bonus).Append(") = <b>").Append(Total).Append("</b> vs DC <b>").Append(dc).Append("</b>\n");
        sb.Append(T("Margen: ", "Margin: ", "Margem: ", "差值：")).Append(Margen >= 0 ? "+" : "").Append(Margen);

        sb.Append("\n\n<b>").Append(T("Consecuencias", "Consequences", "Consequências", "后果")).Append("</b>\n");
        if (resultado == ResultadoCaidaCampania.Nada)
        {
            sb.Append(T("Aguanta: no sufre heridas.", "Holds up: no wounds.", "Aguenta: não sofre ferimentos.", "挺住了：没有受伤。"));
            return sb.ToString();
        }

        if (gravedadFinal != (GravedadHeridaCampania)(int)resultado)
        {
            sb.Append(T("Ya tenía una herida peor: se conserva y su curación vuelve a empezar.\n",
                "Already had a worse wound: it remains and its healing starts over.\n",
                "Já tinha uma ferida pior: ela continua e a cura recomeça.\n", "已有更重的伤：保留该伤势并重新计算痊愈时间。\n"));
        }
        sb.Append(T("-1 Atributos", "-1 Attributes", "-1 Atributos", "-1 属性"));
        if (gravedadFinal == GravedadHeridaCampania.Grave)
        {
            sb.Append(T(" y Baja Moral", " and Low Morale", " e Moral Baixa", "，士气低落"));
        }
        sb.Append(". ").Append(T("Se cura en ~", "Heals in ~", "Sara em ~", "约")).Append(SistemaHeridasCampania.Horas(horasHerida))
            .Append(T(" (el doble de rápido en camilla).", " (twice as fast on a stretcher).", " (duas vezes mais rápido na maca).", "后痊愈（躺担架时速度加倍）。"));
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

    public string Tooltip(string nombre)
    {
        if (porDesgaste)
        {
            return TooltipDesgaste(nombre);
        }

        string color = "#" + ColorUtility.ToHtmlStringRGB(ColorResultado(resultado));
        var sb = new System.Text.StringBuilder();
        sb.Append("<b>").Append(nombre).Append(": <color=").Append(color).Append(">").Append(NombreResultado(resultado)).Append("</color></b>");

        sb.Append("\n\n<b>").Append(T("Tirada de Gravedad", "Severity roll", "Rolagem de Gravidade", "伤势严重度检定")).Append("</b>\n");
        sb.Append("1d20 (").Append(dado).Append(") + ").Append(T("Fortaleza", "Fortitude", "Fortaleza", "坚韧")).Append(" (")
            .Append(bonus).Append(") = <b>").Append(Total).Append("</b>\n");

        sb.Append("DC <b>").Append(dc).Append("</b> = ").Append(SistemaHeridasCampania.DcBaseGravedad).Append(" ")
            .Append(T("base", "base", "base", "基础"));
        if (dcSobrante > 0)
        {
            sb.Append("\n  +").Append(dcSobrante).Append(" ").Append(T("daño sobrante", "excess damage", "dano excedente", "溢出伤害"))
                .Append(" (").Append(Mathf.RoundToInt(danioSobrante)).Append(")");
        }
        if (dcCicatrices > 0)
        {
            sb.Append("\n  +").Append(dcCicatrices).Append(" ").Append(T("por ", "for ", "por ", "")).Append(cicatricesPrevias).Append(" ")
                .Append(T("cicatrices previas", "previous scars", "cicatrizes anteriores", "道旧伤疤"));
        }
        if (dcDerrota > 0)
        {
            sb.Append("\n  +").Append(dcDerrota).Append(" ").Append(T("batalla perdida", "battle lost", "batalha perdida", "战斗失败"));
        }
        if (dcEndeble > 0)
        {
            sb.Append("\n  +").Append(dcEndeble).Append(" ").Append(T("Endeble", "Frail", "Frágil", "孱弱"));
        }

        sb.Append("\n").Append(T("Margen: ", "Margin: ", "Margem: ", "差值：")).Append(Margen >= 0 ? "+" : "").Append(Margen);
        if (tutorial)
        {
            sb.Append("\n<i>").Append(T("Tutorial: como mucho Herida Leve, sin cicatriz.", "Tutorial: Light Wound at most, no scar.",
                "Tutorial: no máximo Ferida Leve, sem cicatriz.", "教程：最多轻伤，不留伤疤。")).Append("</i>");
        }

        sb.Append("\n\n<b>").Append(T("Consecuencias", "Consequences", "Consequências", "后果")).Append("</b>\n");
        switch (resultado)
        {
            case ResultadoCaidaCampania.Nada:
                sb.Append(T("Se levanta sin heridas.", "Gets up unharmed.", "Levanta-se sem ferimentos.", "毫发无伤地站了起来。"));
                break;
            case ResultadoCaidaCampania.Leve:
            case ResultadoCaidaCampania.Grave:
                if (gravedadFinal != (GravedadHeridaCampania)(int)resultado)
                {
                    sb.Append(T("Ya tenía una herida peor: se conserva y su curación vuelve a empezar.\n",
                        "Already had a worse wound: it remains and its healing starts over.\n",
                        "Já tinha uma ferida pior: ela continua e a cura recomeça.\n", "已有更重的伤：保留该伤势并重新计算痊愈时间。\n"));
                }
                sb.Append(T("-1 Atributos", "-1 Attributes", "-1 Atributos", "-1 属性"));
                if (gravedadFinal == GravedadHeridaCampania.Grave)
                {
                    sb.Append(T(" y Baja Moral", " and Low Morale", " e Moral Baixa", "，士气低落"));
                }
                sb.Append(". ").Append(T("Se cura en ~", "Heals in ~", "Sara em ~", "约")).Append(SistemaHeridasCampania.Horas(horasHerida))
                    .Append(T(" (el doble de rápido en camilla).", " (twice as fast on a stretcher).", " (duas vezes mais rápido na maca).", "后痊愈（躺担架时速度加倍）。"));
                break;
            case ResultadoCaidaCampania.Moribundo:
                sb.Append(enCamilla
                    ? T("Los Curanderos lo acostaron en una camilla: se estabiliza en ~", "The Healers laid them on a stretcher: stabilizes in ~",
                        "Os Curandeiros o deitaram em uma maca: estabiliza em ~", "医者已将其安置在担架上：约")
                        + SistemaHeridasCampania.Horas(horasHerida) + T(".", ".", ".", "后稳定。")
                    : T("<color=#E05A4F>No hay camilla libre: muere en ", "<color=#E05A4F>No free stretcher: dies in ",
                        "<color=#E05A4F>Não há maca livre: morre em ", "<color=#E05A4F>没有空闲担架：")
                        + SistemaHeridasCampania.Horas(horasMoribundo) + T(" si no lo acuestan.</color>", " unless laid on one.</color>",
                            " se não o deitarem.</color>", "后死亡，除非躺上担架。</color>"));
                break;
            default:
                sb.Append(T("No sobrevive a sus heridas.", "Does not survive their wounds.", "Não sobrevive aos ferimentos.", "伤重不治。"));
                break;
        }

        if (!tutorial && resultado != ResultadoCaidaCampania.Muerte)
        {
            sb.Append("\n").Append(T("Gana 1 Cicatriz (total: ", "Gains 1 Scar (total: ", "Ganha 1 Cicatriz (total: ", "留下1道伤疤（共"))
                .Append(cicatricesTotales).Append(T(").", ").", ").", "道）。"));
        }

        return sb.ToString();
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

        Color color = DetalleCaidaCampania.ColorResultado(detalle.resultado);
        var rect = VistaCampaniaUI.Rect(marco, NombreObjeto);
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

        var rIcono = VistaCampaniaUI.Rect(rect, "Icono");
        rIcono.anchorMin = new Vector2(0.025f, 0.09f);
        rIcono.anchorMax = new Vector2(0.335f, 0.91f);
        rIcono.offsetMin = rIcono.offsetMax = Vector2.zero;
        var icono = VistaCampaniaUI.Sólido(rIcono,
            detalle.resultado == ResultadoCaidaCampania.Muerte ? new Color32(175, 156, 150, 255) : Color.white);
        icono.sprite = detalle.porDesgaste && detalle.resultado == ResultadoCaidaCampania.Nada
            ? null // resistio el desgaste: sin icono (no gana cicatriz)
            : Resources.Load<Sprite>("Imagenes/" + RecursoIcono(detalle.resultado));
        icono.preserveAspect = true;
        icono.enabled = icono.sprite != null;

        var texto = VistaCampaniaUI.Texto(rect, "Resultado", 13f, color, TextAlignmentOptions.Center, FontStyles.Bold);
        // Sin icono (p. ej. "Resistio"), el texto usa todo el ancho de la placa, centrado.
        bool conIcono = icono.enabled;
        texto.rectTransform.anchorMin = new Vector2(conIcono ? 0.34f : 0.06f, 0.075f);
        texto.rectTransform.anchorMax = new Vector2(conIcono ? 0.96f : 0.94f, 0.925f);
        texto.rectTransform.offsetMin = texto.rectTransform.offsetMax = Vector2.zero;
        texto.text = detalle.NombreVisible();
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.lineSpacing = -6f;
        texto.overflowMode = TextOverflowModes.Overflow;
        texto.rectTransform.ForceUpdateRectTransforms();
        AjustarAlAncho(texto, 13f, 5f);

        string contenido = detalle.Tooltip(personaje.sNombre);
        rect.gameObject.AddComponent<HoverVistaCampania>()
            .Configurar(vista => MostrarDetalle(vista, rect, contenido));
    }

    // Baja el tamano de letra hasta que cada palabra entre a lo ancho de la caja y el texto, ya partido en lineas,
    // entre a lo alto. El autoajuste de TMP no achica una palabra sola que no cabe, y se cortaba ("Unharmed").
    private static void AjustarAlAncho(TextMeshProUGUI texto, float maximo, float minimo)
    {
        texto.enableAutoSizing = false;
        Vector2 caja = texto.rectTransform.rect.size;
        string contenido = texto.text;
        if (caja.x < 1f || caja.y < 1f || string.IsNullOrEmpty(contenido))
        {
            texto.fontSize = minimo;
            return;
        }

        string[] palabras = contenido.Split(' ');
        for (float tam = maximo; tam >= minimo; tam -= 0.5f)
        {
            texto.fontSize = tam;
            bool entra = texto.GetPreferredValues(contenido, caja.x, caja.y).y <= caja.y + 0.5f;
            for (int i = 0; entra && i < palabras.Length; i++)
            {
                entra = palabras[i].Length == 0 || texto.GetPreferredValues(palabras[i], 100000f, 100000f).x <= caja.x + 0.5f;
            }

            if (entra)
            {
                return;
            }
        }

        texto.fontSize = minimo;
    }

    private static void MostrarDetalle(HoverVistaCampania vista, RectTransform ancla, string contenido)
    {
        const float ancho = 370f;
        const float margen = 18f;
        TextMeshProUGUI texto = null;
        vista.Mostrar(ancla, new Vector2(ancho, 100f), 1f, false, ventana =>
        {
            VistaCampaniaUI.MarcoDeConsulta(ventana, sobrio: true);
            texto = VistaCampaniaUI.Texto(ventana, "Tirada y consecuencias", 20f, VistaCampaniaUI.Marfil);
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
