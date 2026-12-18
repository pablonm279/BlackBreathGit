// Black Breath • iconos de equipo. Las planchas fuente permanecen fuera del build.
// Una sola silueta por objeto, seis fondos. El juego elige la celda al dibujar el Item,
// nunca modifica la referencia serializada que usa el catálogo de guardado.
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class GeneradorPliegosEquipo
{
    const int Paso = 128;
    const int Borde = 2;
    const int Columnas = 8;
    const int Cantidad = 16;
    const int Niveles = 6;
    const int Hojas = 5;
    const string Origen = "tools/iconos-items/";
    const string Destino = "Assets/Resources/EquipoIlustrado/";
    // Tono del canto de metal; luminosidad acotada para no competir con el precio.
    static readonly int[] Tonos = { 0xa9b2ba, 0xdde3e8, 0xe0b650, 0xcf62b3, 0xebc13d, 0x2fdceb };

    [MenuItem("Tools/Items/Regenerar pliegos ilustrados por rareza")]
    public static void Generar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Regenerar con Unity en edición y sin compilar.");

        Directory.CreateDirectory(Destino);
        for (int i = 1; i <= Hojas; ++i)
        {
            var origen = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D resultado = null;
            try
            {
                if (!origen.LoadImage(File.ReadAllBytes(Origen + "BB-Items-Base-" + i.ToString("D2") + ".png")))
                    throw new InvalidDataException("No se pudo leer la plancha " + i);
                resultado = new Texture2D(Paso * Columnas, Paso * Niveles * 2, TextureFormat.RGBA32, false);
                resultado.SetPixels32(Componer(origen.GetPixels32(), origen.width, origen.height, i));
                resultado.Apply();
                string salida = Destino + "Plancha" + i + ".png";
                File.WriteAllBytes(salida, resultado.EncodeToPNG());
                AssetDatabase.ImportAsset(salida, ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(origen);
                if (resultado != null) UnityEngine.Object.DestroyImmediate(resultado);
            }
        }
    }

    // Los píxeles de textura de Unity están ordenados desde abajo.
    internal static Color32[] Componer(Color32[] fuente, int ancho, int alto, int hoja)
    {
        if (ancho < 512 || alto < 512 || fuente.Length != ancho * alto)
            throw new InvalidDataException("Se espera una cuadrícula 4 × 4 con transparencia.");
        int anchoFinal = Paso * Columnas;
        int altoFinal = Paso * Niveles * 2;
        Color32[] salida = new Color32[anchoFinal * altoFinal];
        for (int n = 0; n < Cantidad; n++)
        {
            int izq = n % 4 * ancho / 4, der = (n % 4 + 1) * ancho / 4;
            int sup = n / 4 * alto / 4, inf = (n / 4 + 1) * alto / 4;
            // Conservar el extremo del ancla, el remate del trono y la punta del sol.
            if (hoja == 2 && n == 4) inf += 4;
            if (hoja == 2 && n == 8) sup += 4;
            if (hoja == 5 && n == 9) inf -= 20;
            if (hoja == 5 && n == 13) sup -= 20;
            if (hoja == 5 && n == 10) inf -= 9;
            if (hoja == 5 && n == 14) sup -= 9;
            int x0 = der, x1 = izq, y0 = inf, y1 = sup;
            for (int y = sup; y < inf; ++y)
            for (int x = izq; x < der; ++x)
            {
                if (fuente[x + (alto - 1 - y) * ancho].a < 104) continue;
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x);
                y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            }
            if (x0 >= x1 || y0 >= y1)
                throw new InvalidDataException("Celda sin arte: " + hoja + "/" + n);
            double unidad = Math.Max(x1 - x0 + 1, y1 - y0 + 1) / (hoja == 1 && n == 3 ? 85.0 : hoja == 1 && n <= 6 ? 102.0 : 95.0);
            for (int y = Borde; y < Paso - Borde; y++)
            for (int x = Borde; x < Paso - Borde; x++)
            {
                // Muestreo premultiplicado: los texels transparentes no manchan el contorno.
                int columna = hoja == 1 && n == 3 ? Paso - 1 - x : x;
                double sx = (x0 + x1 + 1) * .5 + (columna - Paso / 2) * unidad;
                double sy = (y0 + y1 + 1) * .5 + (y - Paso / 2 + 3) * unidad;
                int suma = 0, r = 0, g = 0, b = 0;
                for (int dy = 0; dy < 4; dy++)
                for (int dx = 0; dx < 4; dx++)
                {
                    int px = (int)Math.Floor(sx + (dx + .5) / 4 * unidad);
                    int py = (int)Math.Floor(sy + (dy + .5) / 4 * unidad);
                    if (px < izq || py < sup || px >= der || py >= inf) continue;
                    Color32 c = fuente[px + (alto - 1 - py) * ancho];
                    if (c.a < 23) continue;
                    suma += c.a; r += c.a * c.r; g += c.a * c.g; b += c.a * c.b;
                }
                const int max = 16 * 255;
                for (int nivel = 0; nivel < Niveles; ++nivel)
                {
                    Color32 fondo = Fondo(x, y, nivel);
                    int pos = (n % Columnas * Paso + x) + (altoFinal - 1 - ((n / Columnas * Niveles + nivel) * Paso + y)) * anchoFinal;
                    int resto = max - suma;
                    salida[pos] = new Color32((byte)((r + fondo.r * resto) / max),
                        (byte)((g + fondo.g * resto) / max), (byte)((b + fondo.b * resto) / max),
                        (byte)((suma * 255 + fondo.a * resto) / max));
                }
            }
        }
        return salida;
    }

    static Color32 Color(int valor) { return new Color32((byte)(valor >> 16), (byte)(valor >> 8), (byte)valor, 255); }

    static Color32 Mezclar(Color32 a, Color32 b, double t)
    {
        t = Math.Min(1, Math.Max(0, t));
        return new Color32((byte)(a.r + (b.r - a.r) * t),
            (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);
    }

    static Color32 Fondo(int x, int y, int nivel)
    {
        int u = Math.Min(x, Paso - 1 - x), v = Math.Min(y, Paso - 1 - y);
        int d = Math.Min(Math.Min(u, v), (u + v - 9) * 5 / 7);
        Color32 tinta = Color(0x100e0e), filo = Color(Tonos[nivel]);
        if (d < 2) return new Color32(0, 0, 0, 0);
        if (d < 4) return tinta;
        double luz = .92 - (x + y) / 430.0;
        if (d < 7) return Mezclar(tinta, filo, luz + .12);
        if (d < 9) return tinta;
        if (u + v < 26) return Mezclar(tinta, filo, .55 + luz * .45);
        // Muescas de esmalte: la lectura de categoría no depende sólo del matiz.
        if (nivel > 0 && y >= 105)
        {
            int centro = 64 - (nivel - 1) * 7;
            for (int i = 0; i < nivel; i++)
            {
                int delta = Math.Abs(x - centro - i * 14) + Math.Abs(y - 114);
                if (delta < 5) return Mezclar(filo, Color(0xfff0d5), .32);
                if (delta < 7) return tinta;
            }
        }
        double dx = x - 54, dy = y - 47;
        double halo = Math.Max(0, 1.0 - (dx * dx + dy * dy) / 5900);
        double veta = ((x * 13 + y * 31 + x * y * 17) % 23 - 11) * .001;
        return Mezclar(Color(0x171515), filo, .037 + .017 * nivel + halo * (.13 + .012 * nivel) + veta);
    }
}
