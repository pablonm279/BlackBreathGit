using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using static VistaCampaniaUI;

public sealed partial class PanelCampamentoCamino
{
    const float AnchoResultado = 780;
    const float MargenResultado = 32;
    const float InteriorResultado = AnchoResultado - MargenResultado * 2;
    RectTransform vistaDecisiones;
    RectTransform vistaResultado;
    float alturaActual = Alto;
    static readonly Color AzulResultado = new Color32(150, 200, 236, 255);
    static readonly Color TituloResultado = new Color32(196, 176, 143, 255);
    TextMeshProUGUI resumenResultado;
    RectTransform separadorResultado;
    readonly List<TextMeshProUGUI> lineasResultado = new List<TextMeshProUGUI>();
    RectTransform botonResultado;
    RectTransform fondoResultado;
    int cuadrosReubicar;

    // Alto real del texto ya envuelto en su ancho final (GetPreferredValues solo puede quedarse corto).
    static float AltoTexto(TextMeshProUGUI texto, float ancho)
    {
        texto.rectTransform.sizeDelta = new Vector2(ancho, 1000);
        texto.ForceMeshUpdate(true);
        float alto = texto.GetPreferredValues(texto.text, ancho, 0).y;
        var info = texto.textInfo;
        if (info.lineCount > 0)
            alto = Mathf.Max(alto, info.lineInfo[0].ascender - info.lineInfo[info.lineCount - 1].descender);
        return Mathf.Ceil(alto);
    }

    public static void MostrarResultado(GameObject anfitrion, ResultadoCampamentoEnCamino resultado, UnityAction cerrar)
    {
        if (anfitrion == null || resultado == null || !resultado.ejecutada)
            return;

        Transform vista = anfitrion.transform.Find("Panel Campamento en el Camino");
        var panel = vista != null ? vista.GetComponent<PanelCampamentoCamino>() : Crear(anfitrion);
        if (panel == null)
            return;

        anfitrion.SetActive(true);
        panel.gameObject.SetActive(true);
        panel.ConfigurarResultado(resultado, cerrar);
    }

    void ConfigurarResultado(ResultadoCampamentoEnCamino resultado, UnityAction cerrar)
    {
        hoverSequito.Ocultar();
        hoverProtector.Ocultar();
        vistaDecisiones.gameObject.SetActive(false);
        if (vistaResultado != null)
        {
            vistaResultado.gameObject.SetActive(false);
            Destroy(vistaResultado.gameObject);
        }

        vistaResultado = Rect(marco, "Resultado de campamento");
        var fondo = Rect(vistaResultado, "Fondo");
        LibroDocumento.Vestir(Sólido(fondo, Color.white, true), "Acta");
        LibroDocumento.Vincular(vistaResultado, "Acta");

        var encabezado = Texto(vistaResultado, "Título", 34, resultado.encuentroPerdido ? Aviso : TituloResultado, estilo: FontStyles.Bold);
        encabezado.text = resultado.encuentroPerdido
            ? L("Campamento perdido", "The Camp Is Lost", "Acampamento perdido", "营地失守")
            : L("Campamento en el Camino", "Roadside Camp", "Acampamento na Estrada", "路边营地");
        AjustarTexto(encabezado, 24, 34);
        Ubicar(encabezado.rectTransform, MargenResultado, 22, InteriorResultado, 45);

        resumenResultado = Texto(vistaResultado, "Desenlace", 24, Marfil);
        resumenResultado.textWrappingMode = TextWrappingModes.Normal;
        resumenResultado.text = NarrativaResultado(resultado);
        var cambios = CambiosDelCampamento(resultado);
        separadorResultado = null;
        if (cambios.Count > 0)
        {
            separadorResultado = Rect(vistaResultado, "Separador");
            Sólido(separadorResultado, new Color32(161, 133, 93, 120));
        }
        lineasResultado.Clear();
        foreach (var cambio in cambios)
        {
            var línea = Texto(vistaResultado, "Cambio", 22, cambio.color);
            línea.textWrappingMode = TextWrappingModes.Normal;
            línea.text = cambio.texto;
            EnlacesEstadoEvento.VincularFueraDeEvento(línea);
            lineasResultado.Add(línea);
        }

        botonResultado = Rect(vistaResultado, "Continuar");
        var etiqueta = Texto(botonResultado, "Continuar", 21, Marfil, TextAlignmentOptions.Center);
        etiqueta.text = L("Continuar", "Continue", "Continuar", "继续");
        AjustarTexto(etiqueta, 15, 21);
        Ubicar(etiqueta.rectTransform, 4, 1, 150, 38);
        Botón(botonResultado, etiqueta, cerrar);

        fondoResultado = fondo;
        ReubicarResultado();
        // TMP puede medir mal el primer cuadro (lienzo recién activado): se vuelve a medir unos cuadros.
        cuadrosReubicar = 3;
        AjustarMarco();
    }

    void ReubicarResultado()
    {
        if (vistaResultado == null || resumenResultado == null)
            return;

        float altoResumen = Mathf.Max(34, AltoTexto(resumenResultado, InteriorResultado) + 4);
        Ubicar(resumenResultado.rectTransform, MargenResultado, 70, InteriorResultado, altoResumen);
        float y = 70 + altoResumen;
        if (separadorResultado != null)
        {
            Ubicar(separadorResultado, MargenResultado, y + 14, InteriorResultado, 1);
            y += 30;
        }
        foreach (var línea in lineasResultado)
        {
            float alto = Mathf.Max(29, AltoTexto(línea, InteriorResultado) + 2);
            Ubicar(línea.rectTransform, MargenResultado, y, InteriorResultado, alto);
            y += alto;
        }

        Ubicar(botonResultado, AnchoResultado - MargenResultado - 158, y + 14, 158, 40);
        alturaActual = y + 14 + 40 + 34;
        Ubicar(fondoResultado, 0, 0, AnchoResultado, alturaActual);
        Ubicar(vistaResultado, 0, 0, AnchoResultado, alturaActual);
    }

    static List<(string texto, Color color)> CambiosDelCampamento(ResultadoCampamentoEnCamino resultado)
    {
        var cambios = new List<(string texto, Color color)>();
        string incorporación = L("Se une · {0}", "Joined the caravan · {0}", "Agora na caravana · {0}", "加入 · {0}");
        if (resultado.sequitoIncorporado)
            cambios.Add((string.Format(incorporación, resultado.nombreSequito), AzulResultado));
        if (resultado.protectorIncorporado)
        {
            cambios.Add((string.Format(incorporación, resultado.nombreProtector) + "   ·   " + resultado.nombreClaseProtector, AzulResultado));
            cambios.Add((L("1 carga de ", "1 stack of ", "1 acúmulo de ", "1层")
                + EnlacesEstadoEvento.TextoEstado(TipoEstadoCaravana.Compromiso), AzulResultado));
        }
        if (resultado.sequitoYaEstabaPresente)
            cambios.Add((L("El séquito ya viajaba con la caravana.", "The retinue was already with the caravan.",
                "O séquito já viajava com a caravana.", "随行团已在车队中。"), AzulResultado));
        if (resultado.protectorSinPlaza)
            cambios.Add((L("Sin espacio suficiente para el protector.", "There is no room for the protector.",
                "Não há vaga para o protetor.", "车队没有守卫的空位。"), Aviso));
        if (resultado.oroGastado > 0)
            cambios.Add(($"−{resultado.oroGastado} " + L("Oro", "Gold", "de ouro", "金币"), AzulResultado));
        if (resultado.esperanzaPerdida > 0)
            cambios.Add(($"−{resultado.esperanzaPerdida} " + L("Esperanza", "Hope", "Esperança", "希望"), Aviso));
        return cambios;
    }

    static string NarrativaResultado(ResultadoCampamentoEnCamino resultado)
    {
        if (resultado.encuentroPerdido)
            return L("La caravana no logra defender el campamento. Los supervivientes se dispersan.",
                "The defense fails, and the survivors scatter.", "A caravana não consegue defender o acampamento. Os sobreviventes se dispersam.",
                "车队未能守住营地，幸存者四散而去。");
        if (resultado.accion == AccionCampamentoEnCamino.Irse)
            return L("La caravana sigue su camino. El campamento queda atrás, entre la niebla.",
                "The caravan moves on. The camp fades into the mist behind it.",
                "A caravana segue viagem. O acampamento fica para trás, em meio à névoa.",
                "车队继续前行，营地渐渐隐没在身后的迷雾中。");
        if (resultado.accion == AccionCampamentoEnCamino.Forzar)
            return L("El protector se rinde y el séquito recoge sus cosas en silencio.",
                "The protector yields. In silence, the retinue gathers its belongings.",
                "O protetor se rende. Em silêncio, o séquito recolhe seus pertences.", "守卫屈服，随行团默默收拾行装。");
        return L("Los supervivientes recogen lo poco que tienen y se preparan para seguir viaje con la caravana.",
            "The survivors pack what little they have and prepare to move on with the caravan.",
            "Os sobreviventes juntam o pouco que têm e se preparam para seguir viagem com a caravana.",
            "幸存者收拾仅有的行装，准备随车队继续前行。");
    }
}
