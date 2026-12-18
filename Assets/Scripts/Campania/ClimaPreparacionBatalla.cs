using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal sealed class ClimaPreparacionBatalla
{
    readonly RectTransform espacio;
    readonly Image icono;
    readonly TextMeshProUGUI titulo;
    readonly TextMeshProUGUI etiqueta;
    string nombre;
    string efectos;

    internal ClimaPreparacionBatalla(Transform panel)
    {
        Transform fondo = panel.Find("Fondo");
        espacio = Rect(fondo != null ? fondo : panel, "Clima de combate");
        espacio.anchorMin = espacio.anchorMax = espacio.pivot = Vector2.one * .5f;
        espacio.anchoredPosition = new Vector2(-367f, -165f);
        espacio.sizeDelta = new Vector2(154f, 89f);

        titulo = Rotulo(espacio, "Título", "", 0f, 0f, 154f, 23f, 18f, Bronce, TextAlignmentOptions.Center);
        RectTransform tarjeta = Rect(espacio, "Detalles del clima");
        Ubicar(tarjeta, 0f, 28f, 154f, 57f);
        MarcoDeConsulta(tarjeta, sobrio: true, raycast: true);
        Image superficie = tarjeta.GetComponent<Image>();

        RectTransform grafico = Rect(tarjeta, "Icono");
        Ubicar(grafico, 10f, 11f, 34f, 34f);
        icono = Sólido(grafico, Color.white);
        icono.preserveAspect = true;
        etiqueta = Rotulo(tarjeta, "Condición", "", 50f, 4f, 97f, 49f, 17f, Marfil, TextAlignmentOptions.MidlineLeft);
        etiqueta.textWrappingMode = TextWrappingModes.Normal;
        AjustarTexto(etiqueta, 14f, 17f);

        var hover = tarjeta.gameObject.AddComponent<HoverVistaCampania>();
        hover.Configurar(vista =>
        {
            TextMeshProUGUI cuerpo = null;
            vista.Mostrar(tarjeta, new Vector2(380f, 152f), 1f, false, tooltip =>
            {
                MarcoDeConsulta(tooltip, sobrio: true);
                Rotulo(tooltip, "Título", nombre, 19f, 10f, 342f, 31f, 23f, Bronce, TextAlignmentOptions.MidlineLeft);
                RectTransform divisor = Rect(tooltip, "Separador");
                Ubicar(divisor, 19f, 44f, 342f, 1f);
                Sólido(divisor, Bronce);
                cuerpo = Texto(tooltip, "Efectos en batalla", 17f, Marfil);
                cuerpo.lineSpacing = 0f;
                cuerpo.textWrappingMode = TextWrappingModes.Normal;
                cuerpo.text = efectos;
                Ubicar(cuerpo.rectTransform, 19f, 53f, 342f, 160f);
            }, _ =>
            {
                float alto = Mathf.Ceil(cuerpo.GetPreferredValues(efectos, 342f, 0f).y) + 4f;
                Ubicar(cuerpo.rectTransform, 19f, 53f, 342f, alto);
                return 69f + alto;
            });
        }, activo => superficie.color = activo ? new Color(1f, .93f, .78f) : Color.white);
    }

    internal void Actualizar(int evento, EncounterDefinition encuentro, CampaignManager campaña)
    {
        espacio.gameObject.SetActive(true);
        bool subterraneo = encuentro != null
            ? encuentro.battleType == BattleEncounterType.Subterraneo || encuentro.zoneType == EncounterZoneType.Subterraneo
            : evento > 399 && evento < 450;
        int clima = campaña != null ? campaña.intTipoClima : 1;
        int zona = campaña?.scAtributosZona != null ? campaña.scAtributosZona.ID : 0;
        nombre = NombreClima(clima, subterraneo);
        efectos = EfectosClima(clima, subterraneo, zona, evento);
        titulo.text = L("Clima", "Weather", "Clima", "天气");
        etiqueta.text = nombre;
        icono.sprite = subterraneo
            ? NodoVisualRework.ObtenerSpriteMarcadorCampania(Nodo.CodigoMarcadorEntradaSubterranea)
            : campaña?.widgetClima?.sprite ?? IconoClima(clima);
        icono.enabled = icono.sprite != null;
        Ubicar(etiqueta.rectTransform, icono.enabled ? 50f : 8f, 4f, icono.enabled ? 97f : 138f, 49f);
        etiqueta.alignment = icono.enabled ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
    }

    internal void Ocultar() => espacio.gameObject.SetActive(false);

    static TextMeshProUGUI Rotulo(Transform padre, string id, string texto, float x, float y,
        float ancho, float alto, float tamaño, Color color, TextAlignmentOptions alineacion)
    {
        var rótulo = Texto(padre, id, tamaño, color, alineacion, FontStyles.Bold);
        Ubicar(rótulo.rectTransform, x, y, ancho, alto);
        rótulo.lineSpacing = 0f;
        rótulo.text = texto;
        return rótulo;
    }

    internal static Sprite IconoClima(int clima) => clima switch
    {
        ClimaZonaCatalog.ClimaAlmasDanzantes => ClimaZonaCatalog.IconoFantasma(),
        ClimaZonaCatalog.ClimaFuegoFurioso => ClimaZonaCatalog.IconoFuegoFurioso(),
        _ => Resources.Load<Sprite>("Imagenes/" + RecursoClima(clima))
    };

    static string RecursoClima(int clima) => clima switch
    {
        2 => "clima_calor", 3 => "clima_lluvia", 4 => "clima_nieve", 5 => "clima_niebla",
        8 or 9 => "clima_normal, nedukazal", 11 => "clima_derrumbe", 10 => "clima_tormenta_nieve", _ => "clima_soleado"
    };

    internal static string NombreClima(int clima, bool subterraneo) => subterraneo
        ? L("Subterráneo", "Underground", "Subterrâneo", "地下")
        : clima switch
        {
            2 => L("Calor", "Heat", "Calor", "炎热"),
            3 => L("Lluvia", "Rain", "Chuva", "降雨"),
            4 => L("Nieve", "Snow", "Neve", "降雪"),
            5 => L("Niebla", "Fog", "Neblina", "浓雾"),
            6 => L("Almas danzantes", "Dancing souls", "Almas dançantes", "舞动灵魂"),
            7 => L("Aurora boreal", "Northern lights", "Aurora boreal", "北极光"),
            8 => L("Oscuridad", "Darkness", "Escuridão", "黑暗"),
            9 => L("Masacre", "Massacre", "Massacre", "屠杀"),
            10 => L("Tormenta de nieve", "Snowstorm", "Tempestade de neve", "暴风雪"),
            ClimaZonaCatalog.ClimaFuegoFurioso => L("Fuego furioso", "Raging Fire", "Fogo furioso", "烈火狂燃"),
            11 => L("Derrumbe", "Cave-in", "Desabamento", "塌方"),
            _ => L("Despejado", "Clear", "Céu limpo", "晴朗")
        };

    internal static string EfectosClima(int clima, bool subterraneo, int zona, int encuentro)
    {
        string sinEfectos = L("Sin modificadores de clima en combate.", "No weather modifiers in battle.",
            "Sem modificadores climáticos em combate.", "战斗中没有天气修正。");
        string niebla = L("Los ataques a distancia sufren −1 al Ataque.", "Ranged attacks suffer −1 Attack.",
            "Ataques à distância sofrem −1 de Ataque.", "远程攻击获得 −1 攻击。");
        string frio = L("Frío: −1 Agilidad, −15% resistencia al hielo y +10% al fuego. Las unidades adaptadas al frío son inmunes.",
            "Cold: −1 Agility, −15% Ice Resistance and +10% Fire Resistance. Cold-adapted units are immune.",
            "Frio: −1 Agilidade, −15% resistência ao gelo e +10% ao fogo. Unidades adaptadas ao frio são imunes.",
            "寒冷：敏捷 −1，冰抗 −15%，火抗 +10%。适应严寒的单位免疫。");
        string efectos;
        if (subterraneo)
        {
            efectos = clima == 5 ? niebla : sinEfectos;
        }
        else
        {
            efectos = clima switch
            {
                2 => L("Acalorado: todas las unidades ganan +10% resistencia al hielo y −10% al fuego.",
                    "Heated: all units gain +10% Ice Resistance and −10% Fire Resistance.",
                    "Calor: todas as unidades ganham +10% resistência ao gelo e −10% ao fogo.",
                    "炎热：所有单位冰抗 +10%，火抗 −10%。"),
                3 => L("Mojado: todas las unidades tienen −10% resistencia al hielo, −20% al rayo y +15% al fuego.",
                    "Wet: all units have −10% Ice Resistance, −20% Lightning Resistance and +15% Fire Resistance.",
                    "Molhado: todas as unidades têm −10% resistência ao gelo, −20% ao raio e +15% ao fogo.",
                    "潮湿：所有单位冰抗 −10%，雷抗 −20%，火抗 +15%。"),
                4 => frio,
                5 => niebla,
                10 => L("Todas las unidades sufren −2 TS de Reflejos y −2 al Ataque a distancia.",
                    "All units suffer −2 Reflex Save and −2 Attack on ranged attacks.",
                    "Todas as unidades sofrem −2 no TR de Reflexos e −2 no Ataque à distância.",
                    "所有单位反射豁免 −2，远程攻击 −2。") + "\n" + frio,
                _ => sinEfectos
            };
        }
        if (clima == 9 && zona == 3)
            efectos = L("Las unidades Zúrkil, si aparecen, ganan +10% de probabilidad de crítico y un 20 % de daño crítico adicional.",
                "Any Zarkil units gain +10% crit chance and 20% more bonus critical damage.",
                "Unidades Zarkil, se aparecerem, ganham +10% de chance de crítico e 20% a mais de dano crítico adicional.",
                "若出现祖尔基尔单位，其暴击率 +10%，额外暴击伤害增加 20%。");
        if (zona == EscarchaUtil.ZonaPasoVientoHeladoId && EscarchaUtil.EsClimaEscarcha(clima)
            && encuentro != 60 && encuentro != 700 && encuentro != 701)
        {
            bool tormenta = clima == EscarchaUtil.ClimaTormentaNieve;
            string rango = tormenta ? $"{EscarchaUtil.PicosTormentaMin}–{EscarchaUtil.PicosTormentaMax}"
                : $"{EscarchaUtil.PicosNieveMin}–{EscarchaUtil.PicosNieveMax}";
            efectos += "\n" + L($"Pueden aparecer {rango} picos de escarcha.", $"{rango} frost spikes may appear.",
                $"Podem surgir {rango} espinhos de gelo.", $"可能出现 {rango} 个冰刺。");
        }
        return efectos;
    }

}
