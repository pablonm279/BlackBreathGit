using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VistaCampaniaUI;

internal sealed class PanelClaroCampania : MonoBehaviour
{
    const float Ancho = 1100, Alto = 530;
    static readonly Color Crema = new Color32(248,236,213,255);
    static readonly Color Oro = new Color32(229,189,128,255);
    RectTransform marco, lienzo;
    CanvasGroup grupo;
    float inicio;
    TextMeshProUGUI titulo, relato, llegada, esperanza, descanso, continuar;
    readonly TextMeshProUGUI[] beneficios = new TextMeshProUGUI[4];

    internal static PanelClaroCampania Crear(EventosAdmin admin, TMP_FontAsset fuenteOriginal, TMP_SpriteAsset iconos)
    {
        var canvas = admin.GetComponentInParent<Canvas>();
        var fondo = LibroUI.Arte("ClaroSantuario");
        if (!canvas || !fondo) return null;
        var rect = Rect(admin.transform, "Panel del claro");
        var panel = rect.gameObject.AddComponent<PanelClaroCampania>();
        panel.marco = rect;
        panel.lienzo = (RectTransform)canvas.rootCanvas.transform;
        panel.grupo = rect.gameObject.AddComponent<CanvasGroup>();
        panel.Construir(admin, fondo);
        return panel;
    }

    TextMeshProUGUI Linea(string nombre, float x, float y, float ancho, float alto, float tam,
        TMP_FontAsset fuente, Color color, TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        var t = Texto(marco, nombre, tam, color, alineacion);
        TipografiaInterfaz.Asignar(t, fuente);
        Ubicar(t.rectTransform, x, y, ancho, alto);
        AjustarTexto(t, tam * .68f, tam);
        t.textWrappingMode = alto > tam * 2.3f ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return t;
    }

    void Construir(EventosAdmin admin, Sprite fondo)
    {
        var velo = Rect(marco, "Velo");
        Ubicar(velo, -5000, -5000, 11100, 10530);
        Sólido(velo, new Color32(5,6,9,128), true);
        var arte = Rect(marco, "El santuario");
        Ubicar(arte, -10, -10, Ancho+20, Alto+20);
        Sólido(arte, Color.white, true).sprite = fondo;
        titulo = Linea("Título", 38, 276, 415, 76, 54, TipografiaInterfaz.Nombre, Crema);
        relato = Linea("Relato", 46, 378, 399, 99, 22, TipografiaInterfaz.Relato, Crema);
        llegada = Linea("Al llegar", 725, 42, 142, 33, 17, TipografiaInterfaz.Datos, Oro);
        descanso = Linea("Al descansar", 680, 147, 232, 33, 17, TipografiaInterfaz.Datos, Oro);
        llegada.characterSpacing = descanso.characterSpacing = 14;
        esperanza = Linea("Esperanza", 729, 76, 300, 52, 29, TipografiaInterfaz.Nombre,
            new Color32(192,218,170,255), TextAlignmentOptions.Left);
        for (int i = 0; i < beneficios.Length; i++)
            // El arte trae tres filas con icono cada 64; el cuarto beneficio va debajo, sobre el botón.
            beneficios[i] = Linea("Beneficio " + i, 636, i < 3 ? 198 + 64*i : 367, 410, i < 3 ? 46 : 37, 22,
                TipografiaInterfaz.Relato, Crema, TextAlignmentOptions.Left);

        var boton = Rect(marco, "Continuar");
        Ubicar(boton, 646, 405, 300, 58);
        var superficie = Textura(boton, Resources.Load<Texture2D>("Ascua/Luz"), true);
        superficie.color = new Color32(217,146,65,65);
        foreach (int y in new[]{0,57})
        {
            var borde = Rect(boton, "Filete");
            Ubicar(borde, 10, y, 280, 1);
            Sólido(borde, new Color32(194,153,96,115));
        }
        continuar = Texto(boton, "Acción", 23, new Color32(255,223,158,255), TextAlignmentOptions.Center);
        continuar.fontStyle = FontStyles.UpperCase;
        continuar.textWrappingMode = TextWrappingModes.NoWrap;
        continuar.characterSpacing = 5;
        AjustarTexto(continuar, 15, 23);
        Ubicar(continuar.rectTransform, 27, 0, 178, 58);
        boton.gameObject.AddComponent<BotonEventoCampania>().Configurar(superficie, continuar, admin.ElegirOpcionB);
    }

    internal bool Mostrar(string nombre, string introduccion, string efectos, string accion)
    {
        titulo.text = L("El claro", "The Glade", "A clareira", "林间空地");
        relato.text = L("Ni la peste ni la corrupción han alcanzado este rincón del bosque. Aquí la caravana puede recuperar fuerzas.",
            "Neither plague nor corruption has reached this corner of the forest. Here the caravan can regain its strength.",
            "Nem a peste nem a corrupção chegaram a este canto da floresta. Aqui a caravana pode recuperar as forças.",
            "瘟疫和腐化尚未侵袭这片林地。车队可以在这里休养生息。");
        llegada.text = L("AL LLEGAR","ON ARRIVAL","AO CHEGAR","抵达时");
        descanso.text = L("AL DESCANSAR AQUÍ","RESTING HERE","AO DESCANSAR AQUI","在此休整时");
        esperanza.text = L("+5 de Esperanza", "+5 Hope", "+5 de Esperança", "+5 希望");
        beneficios[0].text = L("El Aliento Negro avanza menos.", "The Black Breath advances less.",
            "O Respiro Negro avança menos.", "黑息的推进距离缩短。");
        beneficios[1].text = L("Recibís un 10% más de curación.", "Receive 10% more healing.",
            "Você recebe 10% a mais de cura.", "受到的治疗效果提高 10%。")
            .Replace("10%", "<color=#C0DAAA>10%</color>");
        beneficios[2].text = L("El evento de descanso será positivo.", "The rest event will be positive.",
            "O evento de descanso será positivo.", "休整时会发生有益事件。");
        beneficios[3].text = L("Ganás 1 carga de ", "Gain 1 stack of ", "Você recebe 1 acúmulo de ", "获得1层")
            + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Presteza) + ".";
        EnlacesEstadoEvento.VincularFueraDeEvento(beneficios[3]);
        continuar.text = accion;
        inicio = Time.unscaledTime;
        grupo.alpha = 0;
        AjustarMarco();
        return true;
    }

    void LateUpdate()
    {
        if (!marco || !lienzo) return;
        grupo.alpha = EscalaInterfazCanvas.Entrada(inicio);
        AjustarMarco();
    }

    void AjustarMarco()
    {
        var area = lienzo.rect;
        float unidad = EscalaInterfazCanvas.AjustarPanel(area, Ancho, Alto);
        float escala = .95f * unidad;
        var padre = marco.parent.lossyScale;
        var visual = lienzo.lossyScale;
        marco.anchorMin = marco.anchorMax = marco.pivot = Vector2.one*.5f;
        marco.sizeDelta = new Vector2(Ancho, Alto);
        marco.localScale = new Vector3(escala*visual.x/padre.x, escala*visual.y/padre.y, 1);
        float basePanel = area.yMin + HudAscuaCampania.AltoBarraInferior + 45f*unidad;
        marco.position = lienzo.TransformPoint(new Vector2(area.center.x, basePanel + Alto*escala*.5f));
    }
}
