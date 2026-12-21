using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// Mientras se juega con mando, los textos que nombran el mouse o una tecla ("Haz clic", "Right-click",
// "tecla C", "Mantén Shift", "点击"...) se muestran con el glifo del boton equivalente. El texto guardado en el
// componente no cambia nunca: la sustitucion se hace al dibujar (ITextPreprocessor), asi que la traduccion
// (TRADU) y cualquier codigo que lea .text siguen viendo el original, y al volver al teclado reaparece tal cual.
// Las reglas cubren los cuatro idiomas del juego; el orden importa (primero las frases mas especificas).
public static class TextoMando
{
  private struct Regla
  {
    public Regex patron;
    public string plantilla;
    public bool conTecla;
  }

  // Disparadores baratos: si el texto no tiene ninguno, no se evalua ninguna regla.
  private static readonly string[] Disparadores =
  {
    "lic", "liq", "Shift", "ouse", "tecla", " key", "tajo", "hortcut", "talho", "Hotkey",
    "Presiona ", "Pulsa ", "Press ", "Pressione ", "erecho", "ireito", "ight-click", "ight click", "eft-click", "eft click",
    "rat\u00f3n", "\u70b9\u51fb", "\u53f3\u952e", "\u5de6\u952e", "\u9f20\u6807", "\u5feb\u6377\u952e", "\u6309\u4f4f", "\u6309 ", "\u300d\u952e",
    "ESPACIO", "SPACE", "ESPA\u00c7O", "\u7a7a\u683c\u952e",
    "\"TAB\"", "\"Espacio\"", "\"Space\"", "\"Espa\u00e7o\"", "\"F\"", "\"1, 2"
  };

  private static readonly List<Regla> reglas = new List<Regla>();
  private static readonly HashSet<TMP_Text> textosConCoincidencias = new HashSet<TMP_Text>();
  private static readonly List<TMP_Text> paraRedibujar = new List<TMP_Text>();
  private static readonly Dictionary<string, GlifoMando> glifosPorNombre = new Dictionary<string, GlifoMando>();
  private static readonly Regex PatronToken = new Regex("\\{([A-Za-z]+)\\}", RegexOptions.CultureInvariant);

  // Cambia cada vez que se activan/desactivan los glifos o cambia la familia del mando.
  public static int Version { get; private set; }

  static TextoMando()
  {
    // ---- Espanol: frases
    R(@"Haz clic(?:k)? con el (?:<b>)?[Bb]ot[o\u00f3]n [Dd]erecho(?:</b>)?(?: del (?:mouse|rat[o\u00f3]n))?", "Presiona {Oeste}");
    R(@"Haga clic(?:k)? con el (?:<b>)?[Bb]ot[o\u00f3]n [Dd]erecho(?:</b>)?(?: del (?:mouse|rat[o\u00f3]n))?", "Presione {Oeste}");
    R(@"\b([Cc])on el (?:<b>)?[Bb]ot[o\u00f3]n [Dd]erecho(?:</b>)?(?: del (?:mouse|rat[o\u00f3]n))?", "$1on {Oeste}");
    R(@"\bHacé clic(?:k)? derecho\b", "Pulsá {Oeste}");
    R(@"\bhacé clic(?:k)? derecho\b", "pulsá {Oeste}");
    R(@"\b[Cc]lic(?:k)? derecho\b", "{Oeste}");
    R(@"Haz clic(?:k)? izquierdo\b", "Presiona {Sur}");
    R(@"Haga clic(?:k)? izquierdo\b", "Presione {Sur}");
    R(@"\bHacé clic(?:k)?\b", "Pulsá {Sur}");
    R(@"\bhacé clic(?:k)?\b", "pulsá {Sur}");
    R(@"\bHaz clic(?:k)?\b", "Presiona {Sur}");
    R(@"\bhaz clic(?:k)?\b", "presiona {Sur}");
    R(@"\bHaga clic(?:k)?\b", "Presione {Sur}");
    R(@"\bclic(?:k)?eando\b", "presionando {Sur}");
    R(@"\b([Pp])as[a\u00e1] el (?:mouse|rat[o\u00f3]n)\b", "$1as\u00e1 el cursor");
    R(@"\b(el|del) (?:mouse|rat[o\u00f3]n)\b", "$1 cursor");
    R(@"\bMouse encima\b", "Cursor encima");
    R(@"\bla tecla ""?Shift""?", "{HombroIzq}");
    R(@"\bla tecla ""?([CIMRH])""?", "{K}", true);
    R(@"\bMant[e\u00e9]n ""?Shift""?", "Mant\u00e9n {HombroIzq}");
    R(@"\bMantener ""?Shift""?", "Mantener {HombroIzq}");
    R(@"\(Atajo: ""?([CIMRH])""?\)", "({K})", true);
    R(@"\batajo ""?([CIMRH])""?", "{K}", true);
    R(@"\b(Presiona|Pulsa) ([CIMRH]) para\b", "$1 {K} para", true);

    // ---- English: frases
    R(@"(?:<b>)?Right[- ]click(?:</b>)?(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "Press {Oeste} on ");
    R(@"(?:<b>)?right[- ]click(?:</b>)?(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "press {Oeste} on ");
    R(@"(?:<b>)?Right[- ]click(?:</b>)?(?=\s+to\b)", "Press {Oeste}");
    R(@"(?:<b>)?right[- ]click(?:</b>)?(?=\s+to\b)", "press {Oeste}");
    R(@"\bwith the right mouse button\b", "with {Oeste}");
    R(@"(?:<b>)?[Rr]ight[- ]click(?:</b>)?", "{Oeste}");
    R(@"\bLeft[- ]click(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "Press {Sur} on ");
    R(@"\bleft[- ]click(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "press {Sur} on ");
    R(@"\bClick(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "Press {Sur} on ");
    R(@"\bclick(?:\s+on)?\s+(?=(?:the|an|a|it)\b)", "press {Sur} on ");
    R(@"\bby clicking(?:\s+on)?\b", "by pressing {Sur} on");
    R(@"\bclicking\b", "pressing {Sur}");
    R(@"\bClick to\b", "Press {Sur} to");
    R(@"\bclick to\b", "press {Sur} to");
    R(@"\bclick again\b", "press {Sur} again");
    R(@"\b([Tt])he mouse\b", "$1he cursor");
    R(@"\bthe ""?Shift""? key\b", "{HombroIzq}");
    R(@"\bthe ""?([CIMRH])""? key\b", "{K}", true);
    R(@"\bHold:? ?Shift\b", "Hold {HombroIzq}");
    R(@"\(Shortcut: ""?([CIMRH])""?\)", "({K})", true);
    R(@"\bshortcut ""?([CIMRH])""?", "{K}", true);
    R(@"\bPress ([CIMRH]) to\b", "Press {K} to", true);

    // ---- Portugues: frases
    R(@"Clique com o (?:<b>)?[Bb]ot\u00e3o [Dd]ireito(?:</b>)?(?: do mouse)?", "Pressione {Oeste}");
    R(@"\b([Cc])om o (?:<b>)?[Bb]ot\u00e3o [Dd]ireito(?:</b>)?(?: do mouse)?", "$1om {Oeste}");
    R(@"\b[Cc]lique direito\b", "{Oeste}");
    R(@"Clique com o (?:<b>)?[Bb]ot\u00e3o [Ee]squerdo(?:</b>)?(?: do mouse)?", "Pressione {Sur}");
    R(@"\bClique(?=\s+(?:no|na|nos|nas|em|para|sobre)\b)", "Pressione {Sur}");
    R(@"\bclique(?=\s+(?:no|na|nos|nas|em|para|sobre)\b)", "pressione {Sur}");
    R(@"\bclicando\b", "pressionando {Sur}");
    R(@"\bclique de novo\b", "pressione {Sur} de novo");
    R(@"\b([Pp])asse o mouse\b", "$1asse o cursor");
    R(@"\bMouse em cima\b", "Cursor em cima");
    R(@"\b(o|do|sob o) mouse\b", "$1 cursor");
    R(@"\ba tecla ""?Shift""?", "{HombroIzq}");
    R(@"\ba tecla ""?([CIMRH])""?", "{K}", true);
    R(@"""?\bSegur(e|ar) ""?Shift""?", "Segur$1 {HombroIzq}");
    R(@"\(Atalho: ""?([CIMRH])""?\)", "({K})", true);
    R(@"\bo atalho ""?([CIMRH])""?", "{K}", true);
    R(@"\batalho ""?([CIMRH])""?", "{K}", true);
    R(@"\bPressione ([CIMRH]) para\b", "Pressione {K} para", true);

    // ---- Chino simplificado
    R("(?:<b>)?\u70b9\u51fb\u53f3\u952e(?:</b>)?", "\u6309{Oeste}");
    R("\u53f3\u952e\u70b9\u51fb", "\u6309{Oeste}");
    R("\u70b9\u51fb(?:<b>)?\u9f20\u6807\u53f3\u952e(?:</b>)?", "\u6309{Oeste}");
    R("(?:<b>)?\u9f20\u6807\u53f3\u952e(?:</b>)?", "{Oeste}");
    R("\u7528\u9f20\u6807\u5de6\u952e\u70b9\u51fb", "\u7528{Sur}\u9009\u62e9");
    R("(?:<b>)?\u9f20\u6807\u5de6\u952e(?:</b>)?", "{Sur}");
    R("\u70b9\u51fb\u4ee5", "\u6309{Sur}\u4ee5");
    R("\u70b9\u51fb", "\u7528{Sur}\u9009\u62e9");
    R("\u7528\u300c([CIMRH])\u300d\u952e", "\u7528{K}", true);
    R("\u300c([CIMRH])\u300d\u952e", "{K}", true);
    R("\u5feb\u6377\u952e[\uff1a:]?\\s*[\u300c\"]([CIMRH])[\u300d\"]", "{K}", true);
    R("\u6309 ?([CIMRH]) ?(?=\u5173\u95ed|\u6253\u5f00)", "\u6309{K}", true);
    R("\u6309\u4f4f\u300cShift\u300d\u952e?", "\u6309\u4f4f{HombroIzq}");
    R("\u300cShift\u300d", "{HombroIzq}");
    R("\"?\u6309\u4f4f ?\"?Shift\"?", "\u6309\u4f4f{HombroIzq}");
    R("\u9f20\u6807\u60ac\u505c", "\u5149\u6807\u60ac\u505c");
    R("\u9f20\u6807", "\u5149\u6807");

    // ---- Listas viejas de controles ("Accion -- "Tecla""), en los cuatro idiomas
    R(@"(Informaci\u00f3n Unidad|Unit Info|Informa\u00e7\u00f5es da Unidade|\u5355\u4f4d\u4fe1\u606f)(\s*)--(\s*)""I""", "$1$2--$3{StickDerClic}");
    R(@"(--|\u2014)(\s*)""(?:Espacio|Space|Espa\u00e7o|\u7a7a\u683c)""", "$1$2{Norte}");
    R(@"(--|\u2014)(\s*)""TAB""", "$1$2{Vista}");
    R(@"(--|\u2014)(\s*)""F""", "$1$2{StickIzqClic}");
    R(@"(--|\u2014)(\s*)""1, 2, 3, 4\.\.\.""", "$1$2{CrucetaArriba}{CrucetaDerecha}{CrucetaAbajo}{CrucetaIzquierda}");
    R(@"--(\s*)""([CIMRH])""", "--$1{K}", true);
    R(@"\byour mouse\b", "the cursor");

    // ---- Intro de batalla ("ESPACIO: Saltar intro"): con mando se salta con Y / \u25b3
    R(@"\b(?:ESPACIO|SPACE|ESPA\u00c7O)(?=:)", "{Norte}");
    R("\u7a7a\u683c\u952e(?=\uff1a)", "{Norte}");

    // ---- Comunes y genericos (al final, para no pisar las frases de cada idioma)
    R(@"\(Hotkey: ""?([CIMRH])""?\)", "({K})", true);
    R(@"""Shift""", "{HombroIzq}");
    R(@"\bClic(?:k)?\b", "{Sur}");
    R(@"\bclic(?:k)?\b", "{Sur}");
    R(@"\bClique\b", "{Sur}");
    R(@"\bclique\b", "{Sur}");

    foreach (GlifoMando glifo in (GlifoMando[])System.Enum.GetValues(typeof(GlifoMando)))
    {
      glifosPorNombre[glifo.ToString()] = glifo;
    }
  }

  // En las reglas "conTecla", el ultimo grupo capturado es la letra de la tecla (se cambia por {K}).
  private static void R(string patron, string plantilla, bool conTecla = false)
  {
    reglas.Add(new Regla
    {
      patron = new Regex(patron, RegexOptions.CultureInvariant),
      plantilla = plantilla,
      conTecla = conTecla
    });
  }

  public static bool TieneDisparadores(string texto)
  {
    if (string.IsNullOrEmpty(texto)) { return false; }
    for (int i = 0; i < Disparadores.Length; i++)
    {
      if (texto.IndexOf(Disparadores[i], System.StringComparison.Ordinal) >= 0) { return true; }
    }

    return false;
  }

  // Devuelve el texto con las referencias a mouse y teclas cambiadas por glifos del mando.
  public static string Adaptar(string texto)
  {
    if (!TieneDisparadores(texto)) { return texto; }

    string resultado = texto;
    for (int i = 0; i < reglas.Count; i++)
    {
      Regla regla = reglas[i];
      if (!regla.patron.IsMatch(resultado)) { continue; }

      if (regla.conTecla)
      {
        string plantilla = regla.plantilla;
        resultado = regla.patron.Replace(resultado, coincidencia => ReemplazarConTecla(coincidencia, plantilla));
      }
      else
      {
        resultado = regla.patron.Replace(resultado, regla.plantilla);
      }
    }

    if (ReferenceEquals(resultado, texto)) { return texto; }
    return PatronToken.Replace(resultado, token =>
      glifosPorNombre.TryGetValue(token.Groups[1].Value, out GlifoMando glifo) && glifo != GlifoMando.Ninguno
        ? GlifosTMP.Etiqueta(glifo)
        : token.Value);
  }

  private static string ReemplazarConTecla(Match coincidencia, string plantilla)
  {
    // El ultimo grupo capturado es la tecla; los anteriores se usan como $1 en la plantilla.
    Group grupoTecla = coincidencia.Groups[coincidencia.Groups.Count - 1];
    string resultado = plantilla.Replace("{K}", "{" + GlifoDeTecla(grupoTecla.Value) + "}");
    if (coincidencia.Groups.Count > 2)
    {
      resultado = resultado.Replace("$1", coincidencia.Groups[1].Value);
    }

    return resultado;
  }

  private static string GlifoDeTecla(string tecla)
  {
    switch (tecla)
    {
      case "C": return EntradaMando.GlifoDeAccion(HotkeyAction.CampCharacters).ToString();
      case "I": return EntradaMando.GlifoDeAccion(HotkeyAction.CampUpgrades).ToString();
      case "M": return EntradaMando.GlifoDeAccion(HotkeyAction.CampFollowers).ToString();
      case "R": return EntradaMando.GlifoDeAccion(HotkeyAction.CampRest).ToString();
      case "H": return EntradaMando.GlifoDeAccion(HotkeyAction.Handbook).ToString();
    }

    return "Sur";
  }

  // ---------------------------------------------------------------- textos registrados

  internal static void Registrar(TMP_Text texto)
  {
    if (texto != null) { textosConCoincidencias.Add(texto); }
  }

  // Llamado por ControladorEntradaMando cuando se encienden/apagan los glifos o cambia la familia del mando.
  internal static void RefrescarTodo()
  {
    Version++;
    // Se recorre una copia: redibujar un texto puede registrar otros.
    paraRedibujar.Clear();
    paraRedibujar.AddRange(textosConCoincidencias);
    for (int i = 0; i < paraRedibujar.Count; i++)
    {
      TMP_Text texto = paraRedibujar[i];
      if (texto == null)
      {
        textosConCoincidencias.Remove(texto);
        continue;
      }

      texto.ForceMeshUpdate(true, true);
    }

    paraRedibujar.Clear();
  }
}

// Un preprocesador por texto: recuerda su componente para poder redibujarlo cuando cambia el modo.
public sealed class PreprocesadorTextoMando : ITextPreprocessor
{
  private readonly TMP_Text texto;
  private string ultimaEntrada;
  private string ultimaSalida;
  private int ultimaVersion = -1;

  public PreprocesadorTextoMando(TMP_Text texto)
  {
    this.texto = texto;
  }

  public string PreprocessText(string text)
  {
    int version = TextoMando.Version;
    if (version == ultimaVersion && ReferenceEquals(text, ultimaEntrada))
    {
      return ultimaSalida;
    }

    ultimaEntrada = text;
    ultimaVersion = version;
    ultimaSalida = text;

    if (TextoMando.TieneDisparadores(text))
    {
      TextoMando.Registrar(texto);
      if (EntradaMando.MostrarGlifos)
      {
        ultimaSalida = TextoMando.Adaptar(text);
      }
    }

    return ultimaSalida;
  }
}
