using System;
using System.Collections.Generic;
using UnityEngine;

public enum TutorialTooltipSize
{
  Chico,
  Grande
}

public enum TutorialTooltipSide
{
  Centro,
  Arriba,
  Abajo,
  Izquierda,
  Derecha,
  ArribaIzquierda,
  ArribaDerecha,
  AbajoIzquierda,
  AbajoDerecha
}

public enum TutorialTooltipPointerDirection
{
  Derecha,
  Izquierda,
  Arriba,
  Abajo
}

[Serializable]
public class TutorialTooltipDefinition
{
  public string id;
  public TutorialTooltipSize size = TutorialTooltipSize.Chico;
  public TutorialTooltipSide side = TutorialTooltipSide.Centro;
  public Vector2 panelOffset = Vector2.zero;
  [TextArea(2, 8)] public string textoEs;
  [TextArea(2, 8)] public string textoEn;
  [TextArea(2, 8)] public string textoPt;
  public bool showPointer;
  public Vector2 pointerOffset = Vector2.zero;
  public TutorialTooltipPointerDirection pointerDirection = TutorialTooltipPointerDirection.Derecha;
  public float pointerScale = 1f;

  public string GetText()
  {
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);
    if (idioma == TRADU.IdiomaChinoSimplificado)
    {
      return ChineseLocalization.Get("tooltip." + id, !string.IsNullOrEmpty(textoEn) ? textoEn
        : (!string.IsNullOrEmpty(textoEs) ? textoEs : id));
    }

    if (idioma == TRADU.IdiomaIngles && !string.IsNullOrEmpty(textoEn))
    {
      return textoEn;
    }

    if (idioma == TRADU.IdiomaPortugues && !string.IsNullOrEmpty(textoPt))
    {
      return textoPt;
    }

    return !string.IsNullOrEmpty(textoEs) ? textoEs : id;
  }
}

[CreateAssetMenu(menuName = "GDD/Tutorial/Tooltip Catalog", fileName = "TutorialTooltipCatalog")]
public class TutorialTooltipCatalog : ScriptableObject
{
  public List<TutorialTooltipDefinition> tooltips = new List<TutorialTooltipDefinition>();

  public TutorialTooltipDefinition Find(string id)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return null;
    }

    for (int i = 0; i < tooltips.Count; i++)
    {
      TutorialTooltipDefinition tooltip = tooltips[i];
      if (tooltip != null && tooltip.id == id)
      {
        return tooltip;
      }
    }

    return null;
  }
}

public static class TutorialTooltipProgress
{
  public const string PrefMostrarAyudas = "tutorial_tooltips_mostrar_ayudas";
  internal const string PrefVistos = "contextual_tips_seen_v1";
  private static string vistosLeidos;
  private static readonly HashSet<string> vistos = new HashSet<string>(StringComparer.Ordinal);
  public static bool MostrarAyudas => PlayerPrefs.GetInt(PrefMostrarAyudas, 1) == 1;
  public static bool Silenciados => !MostrarAyudas;

  public static void SetMostrarAyudas(bool mostrar)
  {
    PlayerPrefs.SetInt(PrefMostrarAyudas, mostrar ? 1 : 0);
    PlayerPrefs.Save();
  }

  private static void LeerVistos()
  {
    string datos = PlayerPrefs.GetString(PrefVistos, "");
    if (string.Equals(datos, vistosLeidos, StringComparison.Ordinal)) return;
    vistosLeidos = datos;
    vistos.Clear();
    foreach (string id in datos.Split('|'))
      if (!string.IsNullOrEmpty(id)) vistos.Add(id);
  }

  public static bool FueVisto(string id)
  {
    LeerVistos();
    return vistos.Contains(id);
  }

  public static void MarcarVisto(string id)
  {
    if (string.IsNullOrWhiteSpace(id) || id.IndexOf('|') >= 0) return;
    LeerVistos();
    if (!vistos.Add(id)) return;
    vistosLeidos = string.Join("|", vistos);
    PlayerPrefs.SetString(PrefVistos, vistosLeidos);
    PlayerPrefs.Save();
  }

  public static void ResetearVistos()
  {
    vistos.Clear();
    vistosLeidos = "";
    PlayerPrefs.DeleteKey(PrefVistos);
    PlayerPrefs.Save();
  }
}
