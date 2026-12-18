using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal static class FichaPersonajeCampania
{
    static readonly string[] Romanos = { "—", "I", "II", "III", "IV", "V", "VI" };
    const float Ancho = 356;
    const float Margen = 24;
    const float Interior = Ancho - 2 * Margen;
    const int Columnas = 6;
    static Material filtroRetrato;
    static Material filtroBarra;
    static Material filtroMilicia;

    internal static void AplicarFiltro(Image imagen, bool iconoMilicia = false, bool enBarra = false)
    {
        if (imagen == null)
            return;

        ref Material filtro = ref (iconoMilicia ? ref filtroMilicia : ref (enBarra ? ref filtroBarra : ref filtroRetrato));
        if (filtro == null)
        {
            Shader shader = Resources.Load<Shader>("RetratoCampania");
            if (shader == null || !shader.isSupported)
                return;

            filtro = new Material(shader);
            if (iconoMilicia)
                filtro.SetFloat("_Brillo", 0.65f);
            else if (enBarra)
            {
                filtro.SetFloat("_Saturacion", 0.75f);
                filtro.SetFloat("_Contraste", 0.90f);
            }
            else
                filtro.SetFloat("_Saturacion", 0.85f);
        }
        imagen.material = filtro;
    }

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

        var habilidades = Aprendidas(personaje);
        hover.Mostrar(ancla, new Vector2(Ancho, Alto(habilidades) + 2 * Margen), 1f, false, panel =>
        {
            var fondo = Rect(panel, "Marco");
            Ubicar(fondo, 0, 0, Ancho, panel.rect.height);
            MarcoDeConsulta(fondo);
            var datos = Rect(panel, "Resumen");
            Ubicar(datos, Margen, Margen, Interior, Alto(habilidades));
            Dibujar(datos, personaje, habilidades, null);
        }, juntoAlRetrato: true);
    }

    static Habilidad[] Aprendidas(Personaje personaje) => personaje.GetComponents<Habilidad>()
        .Where(h => !(h is AtaqueBasico) && !(h is RetrasarTurno) &&
            (h.agregaDesdeArmaUI != null ? h.agregaDesdeArmaUI == personaje.itemArma : h.NIVEL != 0))
        .OrderBy(h => h.IDenClase <= 0 ? int.MaxValue : h.IDenClase).ToArray();

    static float Alto(Habilidad[] habilidades) => habilidades.Length == 0 ? 161 :
        196 + Mathf.CeilToInt(habilidades.Length / (float)Columnas) * 61;

    internal static void EnCombate(RectTransform contenido, Personaje personaje, Unidad unidad)
    {
        var habilidades = Aprendidas(personaje);
        var datos = Rect(contenido, "Resumen");
        var espacio = datos.gameObject.AddComponent<LayoutElement>();
        espacio.minHeight = espacio.preferredHeight = Alto(habilidades);
        Dibujar(datos, personaje, habilidades, unidad);
    }

    internal static string ClaseYNivel(Personaje personaje)
    {
        return personaje == null ? "" :
            $"{btnPersonaje.ObtenerNombreClaseTraducido(personaje)} · {L("Nivel", "Level", "Nível", "等级")} {Mathf.RoundToInt(personaje.fNivelActual)}";
    }

    static void Dibujar(RectTransform panel, Personaje p, Habilidad[] habilidades, Unidad unidad)
    {
        var retrato = Rect(panel, "Retrato");
        Ubicar(retrato, 0, 0, 70, 70);
        var imagen = Sólido(retrato, Color.white);
        imagen.sprite = p.spRetrato;
        AplicarFiltro(imagen);
        imagen.preserveAspect = true;
        imagen.enabled = imagen.sprite != null;
        PonerTexto(panel, "Nombre", p.sNombre, 23, Marfil, 78, 0, 230, 28, FontStyles.Bold);
        PonerTexto(panel, "Clase", ClaseYNivel(p), 16, Bronce, 78, 27, 230, 22);
        float actual = unidad ? unidad.HP_actual : p.fVidaActual;
        float max = unidad ? unidad.mod_maxHP : p.fVidaMaxima;
        var pista = Rect(panel, "Salud");
        Ubicar(pista, 78, 58, 144, 6);
        Sólido(pista, new Color32(71, 42, 37, 255));
        var salud = Rect(pista, "Vida");
        Ubicar(salud, 0, 0, 144 * Mathf.Clamp01(actual / Mathf.Max(1, max)), 6);
        Sólido(salud, new Color32(196, 82, 61, 255));
        PonerTexto(panel, "Vida", $"{Mathf.Max(0, (int)actual)} / {(int)max}", 16, Marfil,
            224, 49, 84, 23, FontStyles.Bold, TextAlignmentOptions.Right);

        Regla(panel, 79);
        (string etiqueta, float valor)[] stats =
        {
            (L("Fuerza", "Strength", "Força", "力量"), unidad ? unidad.mod_CarFuerza : p.iFuerza),
            (L("Defensa", "Defense", "Defesa", "防御"), unidad ? unidad.ObtenerdefensaActual() : p.ObtenerDefensaTotalConAgilidad()),
            (L("Agilidad", "Agility", "Agilidade", "敏捷"), unidad ? unidad.mod_CarAgilidad : p.iAgi),
            (L("Armadura", "Armor", "Armadura", "护甲"), unidad ? unidad.ObtenerArmaduraActual() : p.iArmadura),
            (L("Poder", "Power", "Poder", "威力"), unidad ? unidad.mod_CarPoder : p.iPoder),
            (L("Iniciativa", "Initiative", "Iniciativa", "先攻"), unidad ? unidad.mod_iniciativa : p.IniciativaCampania)
        };
        for (int i = 0; i < stats.Length; i++)
        {
            float x = (i % 2) * 164;
            float y = 86 + (i / 2) * 25;
            PonerTexto(panel, "Atributo", stats[i].etiqueta, 17, Marfil, x, y, 108, 24);
            PonerTexto(panel, "Valor", Mathf.RoundToInt(stats[i].valor).ToString(), 17, Bronce,
                x + 108, y, 36, 24, FontStyles.Bold, TextAlignmentOptions.TopRight);
        }

        if (habilidades.Length == 0) return;
        Regla(panel, 165);
        PonerTexto(panel, "Habilidades", L("Habilidades", "Skills", "Habilidades", "技能"),
            17, Bronce, 0, 170, Interior, 24, FontStyles.Bold);
        for (int i = 0; i < habilidades.Length; i++)
        {
            Habilidad h = habilidades[i];
            float x = (i % Columnas) * (Interior - 44) / (Columnas - 1);
            float y = 196 + (i / Columnas) * 61;
            var ranura = Rect(panel, "Habilidad");
            Ubicar(ranura, x, y, 44, 44);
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
            PonerTexto(panel, "Tier", nivel, 14, Marfil, x, y + 43, 44, 18, alineación: TextAlignmentOptions.Center);
        }
    }

    static void Regla(Transform panel, float y)
    {
        var regla = Rect(panel, "Separador");
        Ubicar(regla, 0, y, Interior, 1);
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

