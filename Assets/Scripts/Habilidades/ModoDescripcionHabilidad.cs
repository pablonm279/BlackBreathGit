using System.Text.RegularExpressions;
using UnityEngine;

// Modo de las descripciones de habilidades: "compacto" (por defecto) resume la tirada y el dano sumando los
// atributos (ej: 6-13 + Agilidad (5) -> 11-18; 1d10 + 1 + Poder (4) -> 6-15; 1d20 + Agilidad (5) -> 5; DC 9 + Poder (4) -> DC 13)
// y "extendido" muestra la formula completa, con la tirada 1d20 tambien en las salvaciones.
// Con la tecla Y se alterna mientras hay una descripcion de habilidad abierta (ver TerminoHoverDetector).
// Habilidad.ConstruirDescripcionGrilla arma las dos variantes; BotonHabilidad.ConstruirDescripcionFormateada elige una.
public static class ModoDescripcionHabilidad
{
  public const KeyCode Tecla = KeyCode.Y;

  private const string PrefKey = "descripcion_habilidad_compacta";
  private static int estado = -1;
  private static int ultimoFrameAlternado = -1;

  public static bool Activo => true;

  public static bool Compacto
  {
    get
    {
      if (!Activo) { return false; }
      if (estado < 0) { estado = PlayerPrefs.GetInt(PrefKey, 1) == 0 ? 0 : 1; }
      return estado == 1;
    }
  }

  // Varios paneles pueden estar escuchando la misma pulsacion: solo el primero cambia el modo.
  public static void Alternar()
  {
    if (ultimoFrameAlternado == Time.frameCount) { return; }
    ultimoFrameAlternado = Time.frameCount;
    estado = Compacto ? 0 : 1;
    PlayerPrefs.SetInt(PrefKey, estado);
  }

  // Texto chico en cursiva al pie de la descripcion: indica a que modo se pasa al apretar I.
  public static string PistaFormateada()
  {
    bool aCompacto = !Compacto;
    int idioma = TRADU.i != null ? TRADU.i.nIdioma : PlayerPrefs.GetInt("nIdioma", TRADU.IdiomaEspanol);
    string texto;
    if (idioma == TRADU.IdiomaIngles) { texto = aCompacto ? "Press \"Y\" for compact mode" : "Press \"Y\" for extended mode"; }
    else if (idioma == TRADU.IdiomaPortugues) { texto = aCompacto ? "Pressione \"Y\" para modo compacto" : "Pressione \"Y\" para modo estendido"; }
    else if (idioma == TRADU.IdiomaChinoSimplificado) { texto = aCompacto ? "按 Y 切换为简略模式" : "按 Y 切换为详细模式"; }
    else { texto = aCompacto ? "Presiona \"Y\" para modo compacto" : "Presiona \"Y\" para modo extendido"; }

    return "\n<size=40%>\n</size><align=right><size=70%><i><color=#8a928e>" + texto + "</color></i></size></align>";
  }

  // ---------------------------------------------------------------- compactado de valores de fila

  private const string Etiquetas = @"(?:<[^>]*>)*";
  private const string Nombres = "Strength|Agility|Power|Fuerza|Agilidad|Poder|Força|Forca|Agilidade|力量|敏捷|威力";

  // "Agilidad (5)" / "Fuerza/Agilidad (5)" con o sin links y colores TMP alrededor; el valor queda en el grupo "n".
  private static readonly string Atributo =
    Etiquetas + "(?:" + Nombres + ")(?:" + Etiquetas + "/" + Etiquetas + "(?:" + Nombres + "))?" + Etiquetas +
    @"\s*[(（]\s*" + Etiquetas + @"(?<n>-?\d+)" + Etiquetas + @"\s*[)）]" + Etiquetas;

  // Terminos fijos "+ 2" que siguen al atributo; no se suman si les sigue una palabra ("+ 3 por casilla"), salvo "vs".
  private const string Extras = @"(?<extras>(?:\s*[+\-]\s*\d+(?!\d)(?!\s*(?!vs\b|对抗)[%A-Za-zÀ-ÿ×*一-鿿]))*)";

  private static readonly Regex RegexDanio = new Regex(
    "(?<ro>" + Etiquetas + @")(?<a>\d+)\s*[-–]\s*(?<b>\d+)(?<rc>" + Etiquetas + @")\s*\+\s*" + Atributo + @"(?!\s*(?:[×*/%]|x\s*\d))" + Extras,
    RegexOptions.Compiled);

  private static readonly Regex RegexTirada = new Regex(
    @"1d20\s*\+\s*(?:" + Atributo + ")?" + Extras,
    RegexOptions.Compiled);

  // Dano con dados (no 1d20): "1d10 + 1 + 1d6 + Poder (4)" -> "7-21". Cada termino sumado es un dado, un atributo o un
  // numero fijo (que no sea "+ 3 por casilla"). Los dados y atributos repetidos se acumulan en Captures.
  private const string Dado = @"(?<dn>\d+)d(?<dm>(?!20(?!\d))\d+)";
  private const string Constante = @"(?<k>\d+)(?!\d)(?!\s*(?!vs\b|对抗)[%A-Za-zÀ-ÿ×*一-鿿])";

  private static readonly Regex RegexDados = new Regex(
    @"(?<![\w.])" + Dado + @"(?:\s*\+\s*(?:" + Etiquetas + Dado + Etiquetas + "|" + Atributo + "|" + Etiquetas + Constante + Etiquetas + @"))+" +
    @"(?!\s*(?:[×*/%]|x\s*\d))",
    RegexOptions.Compiled);

  // Dificultad de salvacion con atributo: "DC 9 + Poder (4)" -> "DC 13" (tambien "CD" y "难度"). Si el texto ya trae
  // el total entre parentesis ("DC 10 + Agilidad (3) (13)") se usa ese total.
  private static readonly Regex RegexDificultad = new Regex(
    @"(?<pre>\b(?:DC|CD)\s*|难度\s*)(?<ro>" + Etiquetas + @")(?<base>\d+)(?<rc>" + Etiquetas + @")\s*\+\s*" + Atributo + Extras +
    @"(?:\s*[(（]\s*(?<total>\d+)\s*[)）])?",
    RegexOptions.Compiled);

  private static readonly Regex RegexTermino = new Regex(@"([+\-])\s*(\d+)", RegexOptions.Compiled);

  private static int SumarCapturas(Group grupo)
  {
    int total = 0;
    foreach (Capture captura in grupo.Captures) { total += int.Parse(captura.Value); }
    return total;
  }

  private static int SumarExtras(Group extras)
  {
    int total = 0;
    if (!extras.Success) { return total; }
    foreach (Match termino in RegexTermino.Matches(extras.Value))
    {
      int valor = int.Parse(termino.Groups[2].Value);
      total += termino.Groups[1].Value == "-" ? -valor : valor;
    }

    return total;
  }

  // ---------------------------------------------------------------- extendido de salvaciones

  private static readonly Regex RegexMarcaDificultad = new Regex(@"\s+vs\.?\s+(?:DC|CD)\b|，?\s*对抗难度", RegexOptions.Compiled);
  private static readonly Regex RegexLinkSalvacion = new Regex(@"<link=""skill-term:(?:mental|fortitude|reflex)-save"">", RegexOptions.Compiled);
  private static readonly Regex RegexPalabraSalvacion = new Regex(@"\b(?:Reflex|Reflejos|Reflexos|Fortitude|Fortaleza|Mental)\b|反射|心智|坚韧", RegexOptions.Compiled);

  // En modo extendido una fila de salvacion muestra la tirada completa, igual que las de ataque:
  // "Reflejos vs DC 9 + Poder (4)" -> "1d20 + Reflejos vs DC 9 + Poder (4)". Asi toda habilidad con una
  // tirada (de ataque o de salvacion) tiene diferencia entre compacto y extendido, aunque su DC sea fija.
  public static string ExpandirSalvacion(string valor)
  {
    if (string.IsNullOrEmpty(valor) || valor.Contains("1d20")) { return valor; }

    Match marca = RegexMarcaDificultad.Match(valor);
    if (!marca.Success) { return valor; }

    string previo = valor.Substring(0, marca.Index);
    MatchCollection terminos = RegexLinkSalvacion.Matches(previo);
    if (terminos.Count == 0) { terminos = RegexPalabraSalvacion.Matches(previo); }
    if (terminos.Count == 0) { return valor; }

    int posicion = terminos[terminos.Count - 1].Index;
    const string delObjetivo = "Target's ";
    if (posicion >= delObjetivo.Length && string.CompareOrdinal(valor, posicion - delObjetivo.Length, delObjetivo, 0, delObjetivo.Length) == 0)
    {
      posicion -= delObjetivo.Length;
    }

    return valor.Substring(0, posicion) + "1d20 + " + valor.Substring(posicion);
  }

  // Compacta el valor crudo de una fila (antes de resaltar numeros): el dano suma el atributo al rango,
  // la tirada de ataque omite el 1d20 y suma el atributo con los bonos fijos. Lo que no calza queda igual.
  public static string CompactarValor(string valor, bool esTiradaAtaque)
  {
    if (string.IsNullOrEmpty(valor)) { return valor; }

    string resultado = RegexDanio.Replace(valor, m =>
    {
      int bono = int.Parse(m.Groups["n"].Value) + SumarExtras(m.Groups["extras"]);
      int minimo = int.Parse(m.Groups["a"].Value) + bono;
      int maximo = int.Parse(m.Groups["b"].Value) + bono;
      return m.Groups["ro"].Value + minimo + "-" + maximo + m.Groups["rc"].Value;
    });

    resultado = RegexDados.Replace(resultado, m =>
    {
      int fijo = SumarCapturas(m.Groups["k"]) + SumarCapturas(m.Groups["n"]);
      int minimo = fijo;
      int maximo = fijo;
      Group cantidades = m.Groups["dn"];
      Group caras = m.Groups["dm"];
      for (int i = 0; i < cantidades.Captures.Count && i < caras.Captures.Count; i++)
      {
        int cantidad = int.Parse(cantidades.Captures[i].Value);
        minimo += cantidad;
        maximo += cantidad * int.Parse(caras.Captures[i].Value);
      }

      return minimo + "-" + maximo;
    });

    resultado = RegexDificultad.Replace(resultado, m =>
    {
      int total = m.Groups["total"].Success
        ? int.Parse(m.Groups["total"].Value)
        : int.Parse(m.Groups["base"].Value) + int.Parse(m.Groups["n"].Value) + SumarExtras(m.Groups["extras"]);
      return m.Groups["pre"].Value + m.Groups["ro"].Value + total + m.Groups["rc"].Value;
    });

    if (esTiradaAtaque)
    {
      resultado = RegexTirada.Replace(resultado, m =>
      {
        bool hayAtributo = m.Groups["n"].Success;
        bool hayExtras = m.Groups["extras"].Success && m.Groups["extras"].Length > 0;
        if (!hayAtributo && !hayExtras) { return m.Value; }

        int total = (hayAtributo ? int.Parse(m.Groups["n"].Value) : 0) + SumarExtras(m.Groups["extras"]);
        return total.ToString();
      });
    }

    return resultado;
  }
}
