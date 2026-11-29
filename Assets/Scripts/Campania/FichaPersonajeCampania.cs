using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal static class FichaPersonajeCampania
{
    static readonly string[] Romanos = { "—", "I", "II", "III", "IV", "V", "VI" };
    const float Ancho = 456;
    const float Margen = 30;
    const float Interior = Ancho - 2 * Margen;
    const int Columnas = 6;

    internal static void AñadirHover(GameObject superficie, Personaje personaje, RectTransform ancla = null)
    {
        if (superficie == null || personaje == null)
            return;

        var hover = superficie.GetComponent<HoverVistaCampania>();
        if (hover == null)
            hover = superficie.AddComponent<HoverVistaCampania>();
        hover.Configurar(v => Mostrar(v, ancla != null ? ancla : superficie.transform as RectTransform, personaje));
    }

    internal static void Mostrar(HoverVistaCampania hover, RectTransform ancla, Personaje personaje)
    {
        if (personaje == null)
            return;

        Habilidad[] habilidades = personaje.GetComponents<Habilidad>()
            .Where(h => h.NIVEL != 0 && h.agregaDesdeArmaUI == null && !(h is AtaqueBasico) && !(h is RetrasarTurno))
            .OrderBy(h => h.IDenClase <= 0 ? int.MaxValue : h.IDenClase).ToArray();
        int filas = Mathf.Max(1, Mathf.CeilToInt(habilidades.Length / (float)Columnas));
        hover.Mostrar(ancla, new Vector2(Ancho, 278 + filas * 66), 1f, false,
            rect => Dibujar(rect, personaje, habilidades));
    }

    internal static string ClaseYNivel(Personaje personaje)
    {
        return personaje == null ? "" :
            $"{btnPersonaje.ObtenerNombreClaseTraducido(personaje)} · {L("Nivel", "Level", "Nível", "等级")} {Mathf.RoundToInt(personaje.fNivelActual)}";
    }

    static void Dibujar(RectTransform panel, Personaje p, Habilidad[] habilidades)
    {
        float alto = panel.rect.height;
        var soporte = Rect(panel, "Soporte");
        Ubicar(soporte, 8, 8, Ancho - 16, alto - 16);
        Sólido(soporte, new Color32(22, 21, 20, 255));
        var fondo = Rect(panel, "Marco");
        Ubicar(fondo, 0, 0, Ancho, alto);
        MarcoDeConsulta(fondo);

        var retrato = Rect(panel, "Retrato");
        Ubicar(retrato, Margen, 28, 65, 65);
        var imagen = retrato.gameObject.AddComponent<Image>();
        imagen.sprite = p.spRetrato;
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
        imagen.enabled = p.spRetrato != null;
        PonerTexto(panel, "Nombre", p.sNombre, 25, Marfil, 112, 31, 314, 36, FontStyles.Bold);
        PonerTexto(panel, "Clase", ClaseYNivel(p), 19, Bronce, 112, 68, 314, 26);

        Regla(panel, 105);
        PonerTexto(panel, "Estadísticas base", L("Estadísticas base", "Base stats", "Atributos base", "基础属性"),
            18, Bronce, Margen, 113, Interior, 24, FontStyles.Bold);

        (string etiqueta, int valor)[] stats =
        {
            (L("Vida", "Health", "Vida", "生命"), Mathf.RoundToInt(p.fVidaMaxima)),
            (L("Fuerza", "Strength", "Força", "力量"), p.iFuerza),
            (L("Agilidad", "Agility", "Agilidade", "敏捷"), p.iAgi),
            (L("Poder", "Power", "Poder", "威力"), p.iPoder),
            (L("Iniciativa", "Initiative", "Iniciativa", "先攻"), p.iIniciativa),
            (L("Defensa", "Defense", "Defesa", "防御"), p.iDefensa),
            (L("Armadura", "Armor", "Armadura", "护甲"), p.iArmadura),
            (L("AP", "AP", "PA", "行动点"), p.iApMax),
            (L("Valor", "Valour", "Valor", "勇气"), p.iValMax),
            (L("TS Reflejos", "Reflex Save", "TR Reflexos", "反射豁免"), p.iTSReflejo),
            (L("TS Fortaleza", "Fortitude Save", "TR Fortitude", "强韧豁免"), p.iTSFortaleza),
            (L("TS Mental", "Mental Save", "TR Mental", "精神豁免"), p.iTSMental)
        };
        for (int i = 0; i < stats.Length; i++)
        {
            float x = Margen + (i % 3) * (Interior / 3);
            float y = 140 + (i / 3) * 19;
            PonerTexto(panel, "Atributo", stats[i].etiqueta, 15, Marfil, x, y, 98, 19);
            PonerTexto(panel, "Valor base", stats[i].valor.ToString(), 15, Marfil, x + 100, y, 20, 19,
                alineación: TextAlignmentOptions.TopRight);
        }

        Regla(panel, 221);
        PonerTexto(panel, "Habilidades", L("Habilidades", "Skills", "Habilidades", "技能"),
            18, Bronce, Margen, 229, Interior, 24, FontStyles.Bold);

        for (int i = 0; i < habilidades.Length; i++)
        {
            Habilidad h = habilidades[i];
            float x = Margen + (i % Columnas) * (Interior / Columnas);
            float y = 255 + (i / Columnas) * 66;
            var ranura = Rect(panel, "Habilidad");
            Ubicar(ranura, x + 7, y, 44, 44);
            Sólido(ranura, new Color32(66, 54, 42, 255));
            var sprite = Rect(ranura, "Ícono");
            Ubicar(sprite, 2, 2, 40, 40);
            var ícono = sprite.gameObject.AddComponent<Image>();
            ícono.sprite = h.ObtenerIconoUI();
            ícono.enabled = ícono.sprite != null;
            ícono.preserveAspect = true;
            ícono.raycastTarget = false;
            string nivel = h.NIVEL <= 0 ? Romanos[0] :
                h.NIVEL < Romanos.Length ? Romanos[h.NIVEL] : h.NIVEL.ToString();
            PonerTexto(panel, "Tier", nivel, 18, Marfil, x, y + 44, 58, 22, alineación: TextAlignmentOptions.Center);
        }
    }

    static void Regla(Transform panel, float y)
    {
        var regla = Rect(panel, "Separador");
        Ubicar(regla, Margen, y, Interior, 1);
        Sólido(regla, new Color32(133, 111, 77, 170));
    }

    static void PonerTexto(Transform panel, string nombre, string contenido, float tamaño, Color color,
        float x, float y, float ancho, float alto, FontStyles estilo = FontStyles.Normal,
        TextAlignmentOptions alineación = TextAlignmentOptions.TopLeft)
    {
        var texto = Texto(panel, nombre, tamaño, color, alineación, estilo);
        texto.text = contenido;
        AjustarTexto(texto, Mathf.Max(10, tamaño - 5), tamaño);
        Ubicar(texto.rectTransform, x, y, ancho, alto);
    }
}

