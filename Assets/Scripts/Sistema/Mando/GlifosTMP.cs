using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

// Glifos del mando dentro de los textos (TextMeshPro): arma en tiempo de ejecucion un sprite asset por familia
// a partir de los mismos atlas de Resources/GlifosMando y los agrega como respaldo del sprite asset por defecto
// de TMP. TMP busca ahi despues del sprite asset propio de cada texto, asi que <sprite name="..."> funciona en
// cualquier texto del juego (tambien en los que ya usan los iconos de recursos o de combate).
// Si algo falla, Etiqueta() devuelve el nombre del boton entre corchetes.
public static class GlifosTMP
{
  private const int TamanoCelda = 128;
  private const int Columnas = 8;
  private const int CantidadGlifos = (int)GlifoMando.HombroDerCrucetaIzquierda + 1;
  private const uint UnicodeBase = 0xE700;

  private static readonly Dictionary<FamiliaGlifosMando, TMP_SpriteAsset> assets = new Dictionary<FamiliaGlifosMando, TMP_SpriteAsset>();
  private static readonly List<TMP_SpriteAsset> modificados = new List<TMP_SpriteAsset>();
  private static bool intentado;
  private static bool disponible;

  public static bool Disponible
  {
    get { Asegurar(); return disponible; }
  }

  public static string Etiqueta(GlifoMando glifo)
  {
    if (glifo == GlifoMando.Ninguno) { return string.Empty; }

    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (Asegurar())
    {
      return "<sprite name=\"" + Nombre(familia, glifo) + "\">";
    }

    return "[" + NombreBoton(familia, glifo) + "]";
  }

  // Asegura que el sprite asset por defecto de TMP tenga los glifos como respaldo.
  public static void RegistrarEnSpriteAssetsCargados()
  {
    if (!disponible) { return; }

    TMP_SpriteAsset predeterminado = TMP_Settings.defaultSpriteAsset;
    if (predeterminado != null) { AgregarRespaldos(predeterminado); }
  }

  // En el editor los sprite assets del proyecto quedarian modificados en memoria al salir de Play.
  public static void QuitarDeSpriteAssets()
  {
    for (int i = 0; i < modificados.Count; i++)
    {
      TMP_SpriteAsset asset = modificados[i];
      if (asset == null || asset.fallbackSpriteAssets == null) { continue; }
      foreach (TMP_SpriteAsset propio in assets.Values)
      {
        asset.fallbackSpriteAssets.Remove(propio);
      }
    }

    modificados.Clear();
  }

  private static bool Asegurar()
  {
    if (intentado) { return disponible; }
    intentado = true;

    // Sin sprite asset por defecto en TMP Settings no hay donde registrar los glifos: se usan nombres de botones.
    if (TMP_Settings.defaultSpriteAsset == null)
    {
      disponible = false;
      return false;
    }

    try
    {
      foreach (FamiliaGlifosMando familia in (FamiliaGlifosMando[])Enum.GetValues(typeof(FamiliaGlifosMando)))
      {
        TMP_SpriteAsset asset = Construir(familia);
        if (asset == null) { return disponible = false; }
        assets[familia] = asset;
      }

      disponible = true;
      RegistrarEnSpriteAssetsCargados();
    }
    catch (Exception excepcion)
    {
      Debug.LogWarning("[GlifosTMP] No se pudieron preparar los glifos para textos; se usaran nombres de botones. " + excepcion.Message);
      disponible = false;
    }

    return disponible;
  }

  private static TMP_SpriteAsset Construir(FamiliaGlifosMando familia)
  {
    Texture2D atlas = GlifosMando.Atlas(familia);
    if (atlas == null) { return null; }

    TMP_SpriteAsset asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
    asset.name = "GlifosMando_" + familia;
    asset.hideFlags = HideFlags.DontSave;
    asset.spriteSheet = atlas;
    // Version y metricas antes de asignar el material: un sprite asset sin version y con material se
    // "actualiza" desde el formato viejo y perderia las tablas armadas aca.
    FijarCampo(asset, "m_Version", "version", "1.1.0");
    FijarCampo(asset, "m_FaceInfo", "faceInfo", CrearFaceInfo());

    List<TMP_SpriteGlyph> glifos = asset.spriteGlyphTable;
    List<TMP_SpriteCharacter> caracteres = asset.spriteCharacterTable;
    for (int i = 0; i < CantidadGlifos; i++)
    {
      int columna = i % Columnas;
      int fila = i / Columnas;
      int y = atlas.height - (fila + 1) * TamanoCelda;
      if (y < 0) { break; }

      TMP_SpriteGlyph glifo = new TMP_SpriteGlyph();
      glifo.index = (uint)i;
      glifo.metrics = new GlyphMetrics(TamanoCelda, TamanoCelda, 4, 104, TamanoCelda + 8);
      glifo.glyphRect = new GlyphRect(columna * TamanoCelda, y, TamanoCelda, TamanoCelda);
      glifo.scale = 1f;
      glifo.atlasIndex = 0;
      glifos.Add(glifo);

      TMP_SpriteCharacter caracter = new TMP_SpriteCharacter();
      caracter.unicode = UnicodeBase + (uint)((int)familia * 64 + i);
      caracter.glyphIndex = (uint)i;
      caracter.glyph = glifo;
      caracter.scale = 1f;
      caracter.name = Nombre(familia, (GlifoMando)i);
      caracteres.Add(caracter);
    }

    asset.UpdateLookupTables();

    TMP_SpriteAsset predeterminado = TMP_Settings.defaultSpriteAsset;
    Material material = predeterminado != null && predeterminado.material != null
      ? new Material(predeterminado.material)
      : new Material(Shader.Find("TextMeshPro/Sprite"));
    material.name = asset.name;
    material.hideFlags = HideFlags.DontSave;
    material.SetTexture("_MainTex", atlas);
    asset.material = material;

    if (asset.GetSpriteIndexFromName(Nombre(familia, GlifoMando.Sur)) < 0)
    {
      Debug.LogWarning("[GlifosTMP] El sprite asset " + asset.name + " quedo sin glifos.");
      return null;
    }

    return asset;
  }

  private static void AgregarRespaldos(TMP_SpriteAsset asset)
  {
    if (asset == null) { return; }
    foreach (TMP_SpriteAsset propio in assets.Values)
    {
      if (propio == asset) { return; }
    }

    if (asset.fallbackSpriteAssets == null)
    {
      asset.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
    }

    bool agrego = false;
    foreach (TMP_SpriteAsset propio in assets.Values)
    {
      if (!asset.fallbackSpriteAssets.Contains(propio))
      {
        asset.fallbackSpriteAssets.Add(propio);
        agrego = true;
      }
    }

    if (agrego && !modificados.Contains(asset))
    {
      modificados.Add(asset);
    }
  }

  private static FaceInfo CrearFaceInfo()
  {
    // Celdas de 128 px con tamano de punto 112: el glifo mide un 15 % mas que el texto y baja un poco de la linea base.
    FaceInfo info = new FaceInfo();
    info.pointSize = 112;
    info.scale = 1;
    info.lineHeight = 128;
    info.ascentLine = 100;
    info.descentLine = -28;
    info.baseline = 0;
    return info;
  }

  private static void FijarCampo(object destino, string nombreCampo, string nombrePropiedad, object valor)
  {
    const BindingFlags Banderas = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    for (Type tipo = destino.GetType(); tipo != null; tipo = tipo.BaseType)
    {
      FieldInfo campo = tipo.GetField(nombreCampo, Banderas | BindingFlags.DeclaredOnly);
      if (campo != null && campo.FieldType.IsInstanceOfType(valor))
      {
        campo.SetValue(destino, valor);
        return;
      }

      PropertyInfo propiedad = tipo.GetProperty(nombrePropiedad, Banderas | BindingFlags.DeclaredOnly);
      MethodInfo asignar = propiedad != null ? propiedad.GetSetMethod(true) : null;
      if (asignar != null && propiedad.PropertyType.IsInstanceOfType(valor))
      {
        asignar.Invoke(destino, new[] { valor });
        return;
      }
    }
  }

  private static string Nombre(FamiliaGlifosMando familia, GlifoMando glifo)
  {
    return "mando_" + (int)familia + "_" + (int)glifo;
  }

  internal static string NombreBoton(FamiliaGlifosMando familia, GlifoMando glifo)
  {
    bool ps = familia == FamiliaGlifosMando.PlayStation;
    bool xbox = familia == FamiliaGlifosMando.Xbox;
    switch (glifo)
    {
      case GlifoMando.Sur: return ps ? "Cross" : "A";
      case GlifoMando.Este: return ps ? "Circle" : "B";
      case GlifoMando.Oeste: return ps ? "Square" : "X";
      case GlifoMando.Norte: return ps ? "Triangle" : "Y";
      case GlifoMando.HombroIzq: return xbox ? "LB" : "L1";
      case GlifoMando.HombroDer: return xbox ? "RB" : "R1";
      case GlifoMando.GatilloIzq: return xbox ? "LT" : "L2";
      case GlifoMando.GatilloDer: return xbox ? "RT" : "R2";
      case GlifoMando.StickIzqClic: return xbox ? "LS" : "L3";
      case GlifoMando.StickDerClic: return xbox ? "RS" : "R3";
      case GlifoMando.Vista: return ps ? "Create" : "View";
      case GlifoMando.Menu: return ps ? "Options" : "Menu";
      case GlifoMando.CrucetaArriba: return "D-Pad Up";
      case GlifoMando.CrucetaDerecha: return "D-Pad Right";
      case GlifoMando.CrucetaAbajo: return "D-Pad Down";
      case GlifoMando.CrucetaIzquierda: return "D-Pad Left";
      case GlifoMando.Cruceta: return "D-Pad";
      case GlifoMando.StickIzq: return "L";
      case GlifoMando.StickDer: return "R";
      case GlifoMando.HombroDerCrucetaArriba: return (xbox ? "RB" : "R1") + " + D-Pad Up";
      case GlifoMando.HombroDerCrucetaDerecha: return (xbox ? "RB" : "R1") + " + D-Pad Right";
      case GlifoMando.HombroDerCrucetaAbajo: return (xbox ? "RB" : "R1") + " + D-Pad Down";
      case GlifoMando.HombroDerCrucetaIzquierda: return (xbox ? "RB" : "R1") + " + D-Pad Left";
    }

    return glifo.ToString();
  }
}
