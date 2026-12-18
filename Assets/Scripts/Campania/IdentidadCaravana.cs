using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

[Serializable]
public sealed class IdentidadCaravana
{
    public int version;
    public string nombre, fondo, formaMedia, colorMedia, formaFrontal, colorFrontal;

    internal static IdentidadCaravana Pendiente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarPendiente() => Pendiente = null;

    internal static IdentidadCaravana Consumir()
    {
        var identidad = Pendiente;
        Pendiente = null;
        return Normalizar(identidad);
    }

    internal static IdentidadCaravana Normalizar(IdentidadCaravana origen)
    {
        if (origen == null || origen.version != 1 || (!string.IsNullOrEmpty(origen.fondo) && !EstandartesCaravana.ColorValido(origen.fondo))
            || !EstandartesCaravana.FormaValida(origen.formaMedia, origen.colorMedia)
            || !EstandartesCaravana.FormaValida(origen.formaFrontal, origen.colorFrontal)) return null;
        var copia = (IdentidadCaravana)origen.MemberwiseClone();
        copia.nombre = SanearNombre(copia.nombre).Trim();
        return copia;
    }

    internal static string SanearNombre(string valor)
    {
        if (string.IsNullOrEmpty(valor)) return "";
        // Limitar trabajo ante datos antiguos o editados y conservar caracteres suplementarios.
        var limpio = new StringBuilder(Math.Min(valor.Length, 256));
        for (int i = 0; i < valor.Length && i < 256; i++)
        {
            char c = valor[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < valor.Length && char.IsLowSurrogate(valor[i + 1]))
                    limpio.Append(c).Append(valor[++i]);
            }
            else if (!char.IsSurrogate(c) && !char.IsControl(c) && c != '<' && c != '>'
                && c != '\u2028' && c != '\u2029' && !(c >= '\u202a' && c <= '\u202e')
                && !(c >= '\u2066' && c <= '\u2069') && c != '\u200e' && c != '\u200f')
                limpio.Append(c);
        }
        var nombre = limpio.ToString().Normalize(NormalizationForm.FormC);
        var limites = StringInfo.ParseCombiningCharacters(nombre);
        return limites.Length > 24 ? nombre.Substring(0, limites[24]) : nombre;
    }

    internal IdentidadCaravana Copia() => (IdentidadCaravana)MemberwiseClone();

    internal static IdentidadCaravana Nuevo() => new IdentidadCaravana
    {
        version = 1, fondo = "lacre", formaMedia = "rombo", colorMedia = "bronce",
        formaFrontal = "", colorFrontal = "lienzo"
    };
}

internal static partial class EstandartesCaravana
{
    internal static bool ColorValido(string id) => id != null && Paleta.ContainsKey(id);
    internal static bool FormaValida(string id, string color) =>
        string.IsNullOrEmpty(id) || Formas.ContainsKey(id) && ColorValido(color);

    // Plano de autoría 368 x 176 y UV estables al viento. El borde real lo corta la malla, no la textura.
    internal const int Ancho = 368, Alto = 176;
    static readonly Dictionary<string, byte[]> mascaras = new Dictionary<string, byte[]>();
    static byte[] Mascara(string id, bool media)
    {
        var clave = media ? id + "/media" : id;
        if (mascaras.TryGetValue(clave, out var existente)) return existente;
        var formas = Formas[id];
        var pixeles = new byte[Ancho * Alto];
        bool emblema = !Campos.Contains(id);
        float escala = media ? 1.56f : 1f;
        var cortes = new List<float>();
        // Barrido par/impar con cuatro muestras por píxel para preservar siluetas y contraformas.
        for (int fila = 0; fila < Alto * 2; fila++)
        {
            float y = (fila + .5f) * .5f;
            cortes.Clear();
            foreach (var contorno in formas)
            for (int j = 0; j < contorno.Length; j += 2)
            {
                int k = (j + 2) % contorno.Length;
                float ay = contorno[j + 1], by = contorno[k + 1];
                if (emblema) { ay = ay * escala + 88; by = by * escala + 88; }
                if ((ay > y) == (by > y)) continue;
                float x = contorno[j] + (contorno[k] - contorno[j]) * ((y - ay) / (by - ay));
                cortes.Add(emblema ? x * escala + 132 : x);
            }
            cortes.Sort();
            for (int j = 0; j + 1 < cortes.Count; j += 2)
            {
                int min = Mathf.Max(0, Mathf.CeilToInt(cortes[j] * 2 - .5f));
                int max = Mathf.Min(Ancho * 2, Mathf.CeilToInt(cortes[j + 1] * 2 - .5f));
                int row = (Alto - 1 - fila / 2) * Ancho;
                for (int x = min; x < max; ++x) pixeles[row + x / 2]++;
            }
        }
        return mascaras[clave] = pixeles;
    }

    static Color32 ColorDe(uint rgb)
        => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    internal static Color32 ColorPaleta(string id) =>
        ColorDe(id != null && Paleta.TryGetValue(id, out var rgb) ? rgb : 0xb6a789);

    internal static Texture2D Miniatura(string id)
    {
        // El picker usa un recorte al centro para los símbolos, no otra textura de bandera completa.
        // Las máscaras y la composición del paño de juego quedan intactas.
        bool simbolo = !Campos.Contains(id);
        int w = simbolo ? 108 : Ancho, h = simbolo ? 108 : Alto;
        int dx = simbolo ? 78 : 0, dy = simbolo ? 34 : 0;
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,true);
        var pixels = new Color32[w*h];
        var mask = Mascara(id, false);
        for (int y=0;y<h;y++)
        for (int x=0;x<w;x++)
            pixels[y*w+x] = new Color32(255,255,255,(byte)(mask[(y+dy)*Ancho+x+dx]*255/4));
        tex.name = "Muestra de estandarte: " + id;
        tex.wrapMode = TextureWrapMode.Clamp; tex.SetPixels32(pixels); tex.Apply(true, true);
        return tex;
    }

    internal static Texture2D Componer(IdentidadCaravana identidad, bool silueta)
    {
        var tex = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, true);
        tex.name = "Paño de caravana";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        Dibujar(tex, identidad, silueta);
        return tex;
    }

    internal static void Dibujar(Texture2D destino, IdentidadCaravana diseño, bool silueta)
    {
        var pixels = new Color32[Ancho * Alto];
        Color32 fondo = diseño == null ? ColorDe(0x783c39) : ColorPaleta(diseño.fondo);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fondo;
        void Capa(string forma, string color, bool media)
        {
            if (string.IsNullOrEmpty(forma)) return;
            var mask = Mascara(forma, media);
            var tono = ColorPaleta(color);
            for (int i = 0; i < pixels.Length; i++)
                if (mask[i] != 0) pixels[i] = Color32.Lerp(pixels[i], tono, mask[i] * .25f);
        }
        if (diseño == null)
        {
            for (int y = 0; y < Alto; y++)
            for (int x = 0; x < Ancho; x++)
            {
                float dx = Mathf.Abs(x + .5f - 132), dy = Mathf.Abs(y + .5f - 88);
                if (dx / 14 + dy / 31 < 1) pixels[y*Ancho+x] = ColorDe(0xb6a789);
                else if (dx / 38 + dy / 49 < 1) pixels[y*Ancho+x] = fondo;
                else if (dx / 64 + dy / 67 < 1) pixels[y*Ancho+x] = ColorDe(0xa18b65);
            }
        }
        else
        {
            Capa(diseño.formaMedia, diseño.colorMedia, true);
            Capa(diseño.formaFrontal, diseño.colorFrontal, false);
        }

        for (int y = 0; y < Alto; y++)
        for (int x = 0; x < Ancho; x++)
        {
            int i = y * Ancho + x;
            if (silueta && Mathf.Abs(y + .5f - 88) < (x + .5f - 274) * .91f) pixels[i].a = 0;
            else if (y < 9 || y >= Alto - 10) pixels[i] = Color32.Lerp(pixels[i], ColorDe(0x44372f), .72f);
        }
        destino.SetPixels32(pixels);
        destino.Apply(true, !silueta);
    }
}

public partial class CampaignManager
{
    public IdentidadCaravana IdentidadVisualCaravana { get; private set; }
}

