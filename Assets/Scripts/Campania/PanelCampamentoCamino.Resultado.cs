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

    public static void MostrarResultado(GameObject anfitrion, ResultadoCampamentoEnCamino resultado, UnityAction cerrar)
    {
        if (anfitrion == null || resultado == null || !resultado.ejecutada)
            return;

        Transform vista = anfitrion.transform.Find("Panel Campamento en el Camino");
        var panel = vista != null ? vista.GetComponent<PanelCampamentoCamino>() : Crear(anfitrion);
        if (panel == null)
            return;

        panel.ConfigurarResultado(resultado, cerrar);
        anfitrion.SetActive(true);
        panel.gameObject.SetActive(true);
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
        MarcoDeConsulta(fondo, sobrio: true, raycast: true);

        var encabezado = Texto(vistaResultado, "Título", 34, resultado.encuentroPerdido ? Aviso : Marfil, estilo: FontStyles.Bold);
        encabezado.text = resultado.encuentroPerdido
            ? L("Campamento perdido", "The Camp Is Lost", "Acampamento perdido", "营地失守")
            : L("Campamento en el Camino", "Roadside Camp", "Acampamento na Estrada", "路边营地");
        Ubicar(encabezado.rectTransform, MargenResultado, 22, InteriorResultado, 45);

        var resumen = Texto(vistaResultado, "Desenlace", 24, Marfil);
        resumen.text = NarrativaResultado(resultado);
        float altoResumen = Mathf.Max(34, Mathf.Ceil(resumen.GetPreferredValues(resumen.text, InteriorResultado, 0).y) + 4);
        Ubicar(resumen.rectTransform, MargenResultado, 70, InteriorResultado, altoResumen);
        float y = 70 + altoResumen;
        var cambios = CambiosDelCampamento(resultado);
        if (cambios.Count > 0)
        {
            var regla = Rect(vistaResultado, "Separador");
            Ubicar(regla, MargenResultado, y + 5, InteriorResultado, 1);
            Sólido(regla, new Color32(161, 133, 93, 120));
            y += 16;
        }
        foreach (var cambio in cambios)
        {
            var línea = Texto(vistaResultado, "Cambio", 22, cambio.color);
            línea.text = cambio.texto;
            float alto = Mathf.Max(29, Mathf.Ceil(línea.GetPreferredValues(línea.text, InteriorResultado, 0).y) + 2);
            Ubicar(línea.rectTransform, MargenResultado, y, InteriorResultado, alto);
            y += alto;
        }

        var botón = Rect(vistaResultado, "Continuar");
        Ubicar(botón, AnchoResultado - MargenResultado - 158, y + 9, 158, 40);
        var etiqueta = Texto(botón, "Continuar", 21, Marfil, TextAlignmentOptions.Center);
        etiqueta.text = L("Continuar", "Continue", "Continuar", "继续");
        Ubicar(etiqueta.rectTransform, 4, 1, 150, 38);
        Botón(botón, etiqueta, cerrar);

        alturaActual = y + 70;
        Ubicar(fondo, 0, 0, AnchoResultado, alturaActual);
        Ubicar(vistaResultado, 0, 0, AnchoResultado, alturaActual);
        AjustarMarco();
    }

    static List<(string texto, Color color)> CambiosDelCampamento(ResultadoCampamentoEnCamino resultado)
    {
        var cambios = new List<(string texto, Color color)>();
        string incorporación = L("Se une · {0}", "Joined the caravan · {0}", "Agora na caravana · {0}", "加入 · {0}");
        if (resultado.sequitoIncorporado)
            cambios.Add((string.Format(incorporación, resultado.nombreSequito), Marfil));
        if (resultado.protectorIncorporado)
            cambios.Add((string.Format(incorporación, resultado.nombreProtector) + "   ·   " + resultado.nombreClaseProtector, Marfil));
        if (resultado.sequitoYaEstabaPresente)
            cambios.Add((L("El séquito ya viajaba con la caravana.", "The retinue was already with the caravan.",
                "O séquito já viajava com a caravana.", "随行团已在车队中。"), Bronce));
        if (resultado.protectorSinPlaza)
            cambios.Add((L("Sin espacio suficiente para el protector.", "There is no room for the protector.",
                "Não há vaga para o protetor.", "车队没有守卫的空位。"), Aviso));
        if (resultado.oroGastado > 0)
            cambios.Add(($"−{resultado.oroGastado} " + L("Oro", "Gold", "de ouro", "金币"), Bronce));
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
