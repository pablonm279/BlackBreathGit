using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel flotante de ayuda del Bestiario (habilidades de enemigos) y la fila que lo dispara al pasar el mouse.
public partial class BitacoraPestanas
{
    private const string ColorAyudaTitulo = "#E0B567";
    private const string ColorAyudaTenue = "#BFAE92";

    private RectTransform ayuda;
    private TextMeshProUGUI ayudaTexto;

    private sealed class ZonaAyuda : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action alEntrar;
        public Action alSalir;

        public void OnPointerEnter(PointerEventData datos) { alEntrar?.Invoke(); }
        public void OnPointerExit(PointerEventData datos) { alSalir?.Invoke(); }
        private void OnDisable() { alSalir?.Invoke(); }
    }

    // Una habilidad del enemigo: nombre a la izquierda, resumen de dano a la derecha y panel con el detalle al pasar el mouse.
    private void FilaHabilidad(BestiarioHabilidadInfo habilidad, BestiarioCatalogo.Entrada ficha)
    {
        Image fondo = Imagen("Habilidad", detalle, Color.clear);
        fondo.raycastTarget = true;
        fondo.gameObject.AddComponent<LayoutElement>().minHeight = 48;

        var nombre = Texto(fondo.rectTransform, BitacoraTextos.Existente(habilidad.nombre), 27, FontStyles.Bold);
        nombre.enableAutoSizing = true;
        nombre.fontSizeMin = 20;
        nombre.fontSizeMax = 27;
        nombre.textWrappingMode = TextWrappingModes.NoWrap;
        nombre.overflowMode = TextOverflowModes.Overflow;
        Interior(nombre.rectTransform, 12, 0, 215, 0);

        string resumen = habilidad.pasiva ? BitacoraTextos.Pasiva
            : habilidad.reaccion ? BitacoraTextos.Reaccion
            : habilidad.HaceDanio ? habilidad.DanioMinimo + "-" + habilidad.DanioMaximo
            : string.Empty;
        if (resumen.Length > 0)
        {
            var derecha = Texto(fondo.rectTransform, resumen, 23, FontStyles.Italic, HorizontalAlignmentOptions.Right, Tenue);
            derecha.textWrappingMode = TextWrappingModes.NoWrap;
            Interior(derecha.rectTransform, 330, 0, 12, 0);
        }

        Image linea = Imagen("Raya", fondo.rectTransform, Raya);
        linea.rectTransform.anchorMin = Vector2.zero;
        linea.rectTransform.anchorMax = new Vector2(1, 0);
        linea.rectTransform.offsetMin = Vector2.zero;
        linea.rectTransform.offsetMax = new Vector2(0, 1);

        var zona = fondo.gameObject.AddComponent<ZonaAyuda>();
        zona.alEntrar = () =>
        {
            fondo.color = Seleccion;
            MostrarAyuda(TextoAyudaHabilidad(habilidad, ficha));
        };
        zona.alSalir = () =>
        {
            if (fondo != null)
                fondo.color = Color.clear;
            OcultarAyuda();
        };
    }

    private static string TextoAyudaHabilidad(BestiarioHabilidadInfo habilidad, BestiarioCatalogo.Entrada ficha)
    {
        var texto = new StringBuilder();
        texto.Append("<b><size=118%><color=").Append(ColorAyudaTitulo).Append('>')
            .Append(BitacoraTextos.Existente(habilidad.nombre)).Append("</color></size></b>\n");

        var costos = new List<string>();
        if (habilidad.pasiva)
            costos.Add(BitacoraTextos.Pasiva);
        else if (habilidad.reaccion)
            costos.Add(BitacoraTextos.Reaccion);
        else if (habilidad.costoAP > 0)
            costos.Add(BitacoraTextos.CostoPA(habilidad.costoAP));
        if (habilidad.melee)
            costos.Add(BitacoraTextos.CuerpoACuerpo);
        else if (habilidad.alcance > 0)
            costos.Add(BitacoraTextos.Alcance(habilidad.alcance));
        if (habilidad.enfriamiento > 0)
            costos.Add(BitacoraTextos.Enfriamiento(habilidad.enfriamiento));
        if (costos.Count > 0)
            texto.Append("<color=").Append(ColorAyudaTenue).Append('>').Append(string.Join(" · ", costos)).Append("</color>\n");

        if (habilidad.Ataca)
        {
            int ataque = BestiarioHabilidades.ValorAtaque(habilidad, ficha);
            texto.Append("<b>").Append(BitacoraTextos.Ataque).Append("</b> ")
                .Append(ataque >= 0 ? "+" : string.Empty).Append(ataque).Append('\n');
        }

        if (habilidad.HaceDanio)
        {
            texto.Append("<b>").Append(BitacoraTextos.Danio).Append("</b> ")
                .Append(habilidad.DanioMinimo).Append('-').Append(habilidad.DanioMaximo);
            string tipo = BitacoraTextos.TipoDanio(habilidad.tipoDanio);
            if (tipo.Length > 0)
                texto.Append(' ').Append(tipo);
            texto.Append('\n');
        }

        string efecto = habilidad.efecto != null ? habilidad.efecto() : string.Empty;
        if (efecto.Length > 0)
            texto.Append(efecto);
        return texto.ToString().TrimEnd('\n');
    }

    private void CrearAyuda()
    {
        ayuda = Rect("Ayuda", raiz);
        ayuda.anchorMin = ayuda.anchorMax = new Vector2(0.5f, 0.5f);
        ayuda.pivot = new Vector2(0, 1);
        ayuda.sizeDelta = new Vector2(420, 0);

        Image fondo = Imagen("Fondo", ayuda, new Color32(28, 21, 17, 246));
        fondo.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Interior(fondo.rectTransform);
        var borde = fondo.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color32(176, 138, 82, 210);
        borde.effectDistance = new Vector2(1.5f, -1.5f);

        var capa = ayuda.gameObject.AddComponent<VerticalLayoutGroup>();
        capa.padding = new RectOffset(16, 16, 12, 14);
        capa.childControlWidth = capa.childControlHeight = true;
        capa.childForceExpandWidth = true;
        capa.childForceExpandHeight = false;
        ayuda.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ayudaTexto = Texto(ayuda, string.Empty, 23, color: Papel);
        ayudaTexto.verticalAlignment = VerticalAlignmentOptions.Top;
        ayudaTexto.textWrappingMode = TextWrappingModes.Normal;
        ayudaTexto.lineSpacing = 4;
        ayudaTexto.richText = true;
        ayudaTexto.overrideColorTags = false;
        ayuda.gameObject.SetActive(false);
    }

    private void MostrarAyuda(string contenido)
    {
        if (raiz == null || string.IsNullOrEmpty(contenido))
            return;
        if (ayuda == null)
            CrearAyuda();
        ayudaTexto.font = Fuente();
        ayudaTexto.text = contenido;
        ayuda.localScale = libro.localScale;
        ayuda.SetAsLastSibling();
        ayuda.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(ayuda);
        PosicionarAyuda();
    }

    private void OcultarAyuda()
    {
        if (ayuda != null)
            ayuda.gameObject.SetActive(false);
    }

    private void PosicionarAyuda()
    {
        Canvas canvas = raiz.GetComponent<Canvas>();
        Canvas principal = canvas != null ? canvas.rootCanvas : null;
        Camera camara = principal != null && principal.renderMode != RenderMode.ScreenSpaceOverlay ? principal.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(raiz, EntradaPuntero.Posicion, camara, out Vector2 cursor))
            return;

        Vector2 tamano = Vector2.Scale(ayuda.rect.size, ayuda.localScale);
        Rect area = raiz.rect;
        float x = cursor.x + 24;
        if (x + tamano.x > area.xMax - 8)
            x = cursor.x - 24 - tamano.x;
        float y = cursor.y - 18;
        if (y - tamano.y < area.yMin + 8)
            y = area.yMin + 8 + tamano.y;
        ayuda.anchoredPosition = new Vector2(Mathf.Max(area.xMin + 8, x), Mathf.Min(area.yMax - 8, y));
    }
}
