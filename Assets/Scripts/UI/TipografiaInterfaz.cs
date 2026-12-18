using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Las escenas y prefabs ya tienen su fuente. Las vistas dinámicas usan los mismos recursos.
internal static class TipografiaInterfaz
{
    internal const string RutaRelato = "Fuentes/Interfaz/Alegreya-Medium";
    internal const string RutaDetalle = "Fuentes/Interfaz/SourceSans3-Regular";
    internal const string RutaDatos = "Fuentes/Interfaz/SourceSans3-Semibold";
    private static TMP_FontAsset relato, nombre, detalle, datos, rotulo, portada;

    internal static TMP_FontAsset Relato => Existente(ref relato, RutaRelato + " SDF");
    internal static TMP_FontAsset Nombre => Existente(ref nombre, "Fuentes/Interfaz/Alegreya-SemiBold SDF");
    internal static TMP_FontAsset Detalle => Existente(ref detalle, RutaDetalle + " SDF");
    internal static TMP_FontAsset Datos => Existente(ref datos, RutaDatos + " SDF");
    internal static TMP_FontAsset Rotulo => Existente(ref rotulo, "Fuentes/SpectralSC/SpectralSC-Regular SDF");
    internal static TMP_FontAsset Portada => Existente(ref portada, "Fuentes/Cinzel/CinzelDecorative-Regular SDF");

    private static TMP_FontAsset Existente(ref TMP_FontAsset asset, string ruta)
    {
        if (asset == null) asset = Resources.Load<TMP_FontAsset>(ruta);
        return asset != null ? asset : TMP_Settings.defaultFontAsset;
    }

    internal static TMP_FontAsset FuentePanel(string etiqueta, TMP_FontAsset narrativa)
    {
        if (etiqueta.StartsWith("Nombre", StringComparison.Ordinal)) return Nombre;
        return etiqueta switch
        {
            "Título" or "Titulo" or "SeqTitulo" or "Mejora" or "Descansar en el claro" => Nombre,
            "Acción" or "Accion" or "Rótulo" or "Continuar" or "SeqSalida" or "SeqLiberar" => Rotulo,
            "Relato" or "Historia" or "Desenlace" or "Registro" => narrativa,
            "Esperanza" or "Materiales" or "Suministros" or "Cantidad" or "Precio" or "Saldo" or
                "Valor" or "Costo" or "Oro" or "Compra" or "Venta" or "SeqCiviles" or "SeqRecursos" => Datos,
            _ => Detalle
        };
    }

    internal static void Asignar(TMP_Text texto, TMP_FontAsset fuente)
    {
        if (fuente == null || texto.font == fuente) return;
        texto.font = fuente;
        texto.fontSharedMaterial = fuente.material;
        // Un contorno anterior puede haber fijado una textura que prevalece sobre
        // el material nuevo. Dejar que el material aporte el atlas de esta fuente.
        if (texto is TextMeshProUGUI ui) ui.canvasRenderer.SetTexture(null);
    }

    internal static Material Contorno(TMP_Text texto, Color32 color, float grosor)
    {
        // Instanciar el material de la fuente actual antes de tocar el borde.
        // TMP puede reutilizar el anterior si se cambia el grosor primero.
        Material material = texto.fontMaterial;
        if (!texto.outlineColor.Equals(color)) texto.outlineColor = color;
        if (texto.outlineWidth != grosor) texto.outlineWidth = grosor;
        // El shader Mobile de las fuentes de interfaz requiere activar el contorno.
        material.EnableKeyword(ShaderUtilities.Keyword_Outline);
        return material;
    }

    internal static bool Desborda(TextMeshProUGUI texto)
    {
        if (!texto.isActiveAndEnabled || texto.textInfo.characterCount == 0) return false;
        if (texto.isTextTruncated || texto.isTextOverflowing) return true;
        var margen = texto.margin;
        var caja = texto.rectTransform.rect;
        var tamano = texto.textBounds.size;
        return tamano.x > caja.width - margen.x - margen.z + 1f ||
               tamano.y > caja.height - margen.y - margen.w + 1f;
    }

    // Sólo se interviene si la malla real desborda. Los textos con altura libre,
    // paginación o desplazamiento propio conservan el cálculo de su vista.
    internal static bool AjustarCaja(TextMeshProUGUI texto)
    {
        var rect = texto.rectTransform.rect;
        if (rect.width < 10 || rect.height < 8 || texto.autoSizeTextContainer ||
            texto.overflowMode == TextOverflowModes.Page || texto.overflowMode == TextOverflowModes.Linked ||
            texto.GetComponentInParent<TMP_InputField>(true) != null ||
            texto.TryGetComponent<ContentSizeFitter>(out var fitter) && fitter.enabled)
            return false;
        float maximo = texto.enableAutoSizing ? texto.fontSizeMax : texto.fontSize;
        if (maximo <= 0) return false;
        // Dejar sitio para el saliente de las cursivas y el contorno SDF.
        Vector4 margen = texto.margin;
        if (rect.width > 40f && margen.x < 2 && margen.z < 2 && margen.x >= 0 && margen.z >= 0)
        {
            margen.x = margen.z = 2;
            texto.margin = margen;
        }
        float minimo = Mathf.Min(maximo, Mathf.Max(10, maximo * .54f));
        if (texto.enableAutoSizing && texto.fontSizeMin > 0)
            minimo = Mathf.Min(texto.fontSizeMin, minimo);
        texto.fontSizeMax = maximo;
        texto.fontSizeMin = minimo;
        texto.enableAutoSizing = true;
        return true;
    }

}
