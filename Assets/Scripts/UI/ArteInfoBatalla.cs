using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal static class ArteInfoBatalla
{
    private const string Ruta = "Imagenes/InfoBatalla/";
    internal const string Fuente = "Fuentes/Cardo/Cardo-Regular SDF";
    internal static readonly Color Marfil = new Color32(235, 222, 197, 255);
    internal static readonly Color Bronce = new Color32(153, 125, 83, 255);
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    internal static Sprite Sprite(string nombre, int borde = 0)
    {
        if (Sprites.TryGetValue(nombre, out Sprite sprite))
            return sprite;

        Texture2D textura = Resources.Load<Texture2D>(Ruta + nombre);
        if (textura != null)
            sprite = UnityEngine.Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height),
                new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(borde, borde, borde, borde));
        Sprites.Add(nombre, sprite);
        return sprite;
    }

    internal static void Marco(Image imagen, string nombre, int borde, Color respaldo)
    {
        imagen.sprite = Sprite(nombre, borde);
        imagen.type = imagen.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        imagen.color = imagen.sprite != null ? Color.white : respaldo;
    }
}
