using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Botones del mando que se pueden mostrar en pantalla. El orden coincide con las celdas de los atlas
// Resources/GlifosMando/GlifosMando_<familia>.png (8 columnas x 3 filas de 128 px, generados por
// tools/glifos-mando/generar_glifos.py).
public enum GlifoMando
{
  Ninguno = -1,
  Sur = 0,
  Este,
  Oeste,
  Norte,
  HombroIzq,
  HombroDer,
  GatilloIzq,
  GatilloDer,
  StickIzqClic,
  StickDerClic,
  Vista,
  Menu,
  CrucetaArriba,
  CrucetaDerecha,
  CrucetaAbajo,
  CrucetaIzquierda,
  Cruceta,
  StickIzq,
  StickDer,
  HombroDerCrucetaArriba,
  HombroDerCrucetaDerecha,
  HombroDerCrucetaAbajo,
  HombroDerCrucetaIzquierda
}

public enum FamiliaGlifosMando { Xbox, SteamDeck, PlayStation }

// Sprites de los glifos segun el mando en uso: Steam Deck (A/B/X/Y, L1/R1...), PlayStation (formas) o
// Xbox / generico (A/B/X/Y de colores, LB/RB...). Se cargan la primera vez que se piden.
public static class GlifosMando
{
  private const string RutaAtlas = "GlifosMando/GlifosMando_";
  private const int TamanoCelda = 128;
  private const int Columnas = 8;

  private static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
  private static readonly Dictionary<FamiliaGlifosMando, Texture2D> atlas = new Dictionary<FamiliaGlifosMando, Texture2D>();
  private static readonly HashSet<FamiliaGlifosMando> atlasFaltantes = new HashSet<FamiliaGlifosMando>();

  public static FamiliaGlifosMando Familia
  {
    get
    {
      if (PlataformaRuntime.EsSteamDeck) { return FamiliaGlifosMando.SteamDeck; }
#if ENABLE_INPUT_SYSTEM
      if (Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad) { return FamiliaGlifosMando.PlayStation; }
#endif
      return FamiliaGlifosMando.Xbox;
    }
  }

  public static Sprite Obtener(GlifoMando glifo)
  {
    return Obtener(glifo, Familia);
  }

  public static Sprite Obtener(GlifoMando glifo, FamiliaGlifosMando familia)
  {
    if (glifo == GlifoMando.Ninguno) { return null; }

    int clave = (int)familia * 100 + (int)glifo;
    if (cache.TryGetValue(clave, out Sprite sprite) && sprite != null)
    {
      return sprite;
    }

    Texture2D textura = Atlas(familia);
    if (textura == null) { return null; }

    int indice = (int)glifo;
    int columna = indice % Columnas;
    int fila = indice / Columnas;
    // Las filas del PNG van de arriba hacia abajo; las coordenadas de Unity, de abajo hacia arriba.
    Rect rect = new Rect(columna * TamanoCelda, textura.height - (fila + 1) * TamanoCelda, TamanoCelda, TamanoCelda);
    if (rect.yMin < 0f || rect.xMax > textura.width) { return null; }

    sprite = Sprite.Create(textura, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    sprite.name = "Glifo_" + familia + "_" + glifo;
    cache[clave] = sprite;
    return sprite;
  }

  // Textura del atlas de una familia (la comparten las imagenes de UI y los glifos dentro de textos).
  public static Texture2D Atlas(FamiliaGlifosMando familia)
  {
    if (atlas.TryGetValue(familia, out Texture2D textura) && textura != null)
    {
      return textura;
    }

    if (atlasFaltantes.Contains(familia)) { return null; }

    textura = Resources.Load<Texture2D>(RutaAtlas + familia);
    if (textura == null)
    {
      atlasFaltantes.Add(familia);
      Debug.LogWarning("[GlifosMando] No se encontro Resources/" + RutaAtlas + familia + ".png; no se mostraran glifos.");
      return null;
    }

    atlas[familia] = textura;
    return textura;
  }
}
