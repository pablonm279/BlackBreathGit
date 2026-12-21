// Simulador de balance - El Aliento Negro
// JSON mínimo sin dependencias (funciona igual en Unity y en .NET).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Globalization;
  using System.Text;

  public static class SimJson
  {
    // ---------- Lectura ----------
    // Devuelve Dictionary<string,object>, List<object>, string, double, bool o null.
    public static object Parsear(string json)
    {
      int i = 0;
      object v = Valor(json, ref i);
      Espacios(json, ref i);
      return v;
    }

    static void Espacios(string s, ref int i)
    {
      while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    }

    static object Valor(string s, ref int i)
    {
      Espacios(s, ref i);
      if (i >= s.Length) throw new FormatException("JSON incompleto");
      char c = s[i];
      if (c == '{') return Objeto(s, ref i);
      if (c == '[') return Lista(s, ref i);
      if (c == '"') return Cadena(s, ref i);
      if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
      if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
      if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
      return Numero(s, ref i);
    }

    static Dictionary<string, object> Objeto(string s, ref int i)
    {
      var d = new Dictionary<string, object>();
      i++;
      Espacios(s, ref i);
      if (s[i] == '}') { i++; return d; }
      while (true)
      {
        Espacios(s, ref i);
        string k = Cadena(s, ref i);
        Espacios(s, ref i);
        if (s[i] != ':') throw new FormatException("Se esperaba ':' en " + i);
        i++;
        d[k] = Valor(s, ref i);
        Espacios(s, ref i);
        if (s[i] == ',') { i++; continue; }
        if (s[i] == '}') { i++; return d; }
        throw new FormatException("Se esperaba ',' o '}' en " + i);
      }
    }

    static List<object> Lista(string s, ref int i)
    {
      var l = new List<object>();
      i++;
      Espacios(s, ref i);
      if (s[i] == ']') { i++; return l; }
      while (true)
      {
        l.Add(Valor(s, ref i));
        Espacios(s, ref i);
        if (s[i] == ',') { i++; continue; }
        if (s[i] == ']') { i++; return l; }
        throw new FormatException("Se esperaba ',' o ']' en " + i);
      }
    }

    static string Cadena(string s, ref int i)
    {
      if (s[i] != '"') throw new FormatException("Se esperaba '\"' en " + i);
      i++;
      var sb = new StringBuilder();
      while (i < s.Length)
      {
        char c = s[i++];
        if (c == '"') return sb.ToString();
        if (c != '\\') { sb.Append(c); continue; }
        char e = s[i++];
        switch (e)
        {
          case '"': sb.Append('"'); break;
          case '\\': sb.Append('\\'); break;
          case '/': sb.Append('/'); break;
          case 'b': sb.Append('\b'); break;
          case 'f': sb.Append('\f'); break;
          case 'n': sb.Append('\n'); break;
          case 'r': sb.Append('\r'); break;
          case 't': sb.Append('\t'); break;
          case 'u':
            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
            i += 4;
            break;
          default: sb.Append(e); break;
        }
      }
      throw new FormatException("Cadena sin cerrar");
    }

    static double Numero(string s, ref int i)
    {
      int ini = i;
      while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
      return double.Parse(s.Substring(ini, i - ini), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    // ---------- Escritura ----------
    public static string Escribir(object v, bool lindo = true)
    {
      var sb = new StringBuilder();
      Escribir(sb, v, lindo ? 0 : -1);
      return sb.ToString();
    }

    static void Escribir(StringBuilder sb, object v, int nivel)
    {
      if (v == null) { sb.Append("null"); return; }
      if (v is string s) { EscribirCadena(sb, s); return; }
      if (v is bool b) { sb.Append(b ? "true" : "false"); return; }
      if (v is double || v is float || v is int || v is long || v is decimal)
      {
        double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
        if (double.IsNaN(d) || double.IsInfinity(d)) d = 0;
        sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        return;
      }
      if (v is System.Collections.IDictionary dic)
      {
        sb.Append('{');
        bool primero = true;
        foreach (System.Collections.DictionaryEntry kv in dic)
        {
          if (!primero) sb.Append(',');
          primero = false;
          Salto(sb, nivel + 1);
          EscribirCadena(sb, kv.Key.ToString());
          sb.Append(nivel >= 0 ? ": " : ":");
          Escribir(sb, kv.Value, nivel >= 0 ? nivel + 1 : -1);
        }
        if (!primero) Salto(sb, nivel);
        sb.Append('}');
        return;
      }
      if (v is System.Collections.IEnumerable en)
      {
        sb.Append('[');
        bool primero = true;
        foreach (object x in en)
        {
          if (!primero) sb.Append(',');
          primero = false;
          Salto(sb, nivel + 1);
          Escribir(sb, x, nivel >= 0 ? nivel + 1 : -1);
        }
        if (!primero) Salto(sb, nivel);
        sb.Append(']');
        return;
      }
      EscribirCadena(sb, v.ToString());
    }

    static void Salto(StringBuilder sb, int nivel)
    {
      if (nivel < 0) return;
      sb.Append('\n');
      sb.Append(' ', nivel * 2);
    }

    static void EscribirCadena(StringBuilder sb, string s)
    {
      sb.Append('"');
      foreach (char c in s)
      {
        switch (c)
        {
          case '"': sb.Append("\\\""); break;
          case '\\': sb.Append("\\\\"); break;
          case '\n': sb.Append("\\n"); break;
          case '\r': sb.Append("\\r"); break;
          case '\t': sb.Append("\\t"); break;
          default:
            if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
            break;
        }
      }
      sb.Append('"');
    }

    // ---------- Ayudas de lectura ----------
    public static double Num(Dictionary<string, object> d, string k, double def = 0)
    {
      if (d == null || !d.TryGetValue(k, out object v) || v == null) return def;
      if (v is double x) return x;
      if (v is bool b) return b ? 1 : 0;
      if (v is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double p)) return p;
      return def;
    }

    public static string Txt(Dictionary<string, object> d, string k, string def = "")
    {
      if (d == null || !d.TryGetValue(k, out object v) || v == null) return def;
      return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
    }

    public static Dictionary<string, object> Obj(Dictionary<string, object> d, string k)
    {
      if (d == null || !d.TryGetValue(k, out object v)) return null;
      return v as Dictionary<string, object>;
    }

    public static List<object> Lst(Dictionary<string, object> d, string k)
    {
      if (d == null || !d.TryGetValue(k, out object v)) return new List<object>();
      return v as List<object> ?? new List<object>();
    }
  }
}
