#if UNITY_EDITOR || ESTUDIO_BATALLA
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Acceso a miembros privados del juego sin tocar sus archivos. Si un nombre cambia,
  /// avisa una sola vez por consola en lugar de romper la compilación.
  /// </summary>
  internal static class EstudioReflexion
  {
    const BindingFlags Todos = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly HashSet<string> avisados = new HashSet<string>();

    static void Avisar(Type tipo, string miembro)
    {
      string clave = tipo.Name + "." + miembro;
      if (avisados.Add(clave))
      {
        Debug.LogWarning("[Estudio] No se encontró " + clave + ". Revisar EstudioReflexion: el juego cambió ese nombre.");
      }
    }

    public static object Llamar(object instancia, string metodo, params object[] args)
    {
      if (instancia == null)
      {
        return null;
      }

      return LlamarEn(instancia.GetType(), instancia, metodo, args);
    }

    public static object LlamarEstatico(Type tipo, string metodo, params object[] args)
    {
      return LlamarEn(tipo, null, metodo, args);
    }

    static object LlamarEn(Type tipo, object instancia, string metodo, object[] args)
    {
      args ??= Array.Empty<object>();
      for (Type t = tipo; t != null; t = t.BaseType)
      {
        foreach (MethodInfo m in t.GetMethods(Todos | BindingFlags.DeclaredOnly))
        {
          if (m.Name != metodo)
          {
            continue;
          }

          ParameterInfo[] ps = m.GetParameters();
          if (ps.Length < args.Length)
          {
            continue;
          }

          bool ok = true;
          object[] finales = new object[ps.Length];
          for (int i = 0; i < ps.Length; i++)
          {
            if (i < args.Length)
            {
              if (args[i] != null && !ps[i].ParameterType.IsInstanceOfType(args[i]))
              {
                ok = false;
                break;
              }

              finales[i] = args[i];
            }
            else if (ps[i].HasDefaultValue)
            {
              finales[i] = ps[i].DefaultValue;
            }
            else
            {
              ok = false;
              break;
            }
          }

          if (!ok)
          {
            continue;
          }

          try
          {
            return m.Invoke(instancia, finales);
          }
          catch (TargetInvocationException ex)
          {
            Debug.LogException(ex.InnerException ?? ex);
            return null;
          }
        }
      }

      Avisar(tipo, metodo + "()");
      return null;
    }

    public static T Leer<T>(object instancia, string campo, T porDefecto = default)
    {
      if (instancia == null)
      {
        return porDefecto;
      }

      for (Type t = instancia.GetType(); t != null; t = t.BaseType)
      {
        FieldInfo f = t.GetField(campo, Todos | BindingFlags.DeclaredOnly);
        if (f != null)
        {
          object v = f.GetValue(instancia);
          return v is T tv ? tv : porDefecto;
        }

        PropertyInfo p = t.GetProperty(campo, Todos | BindingFlags.DeclaredOnly);
        if (p != null && p.CanRead)
        {
          object v = p.GetValue(instancia);
          return v is T tv ? tv : porDefecto;
        }
      }

      Avisar(instancia.GetType(), campo);
      return porDefecto;
    }

    public static bool Escribir(object instancia, string campo, object valor)
    {
      if (instancia == null)
      {
        return false;
      }

      for (Type t = instancia.GetType(); t != null; t = t.BaseType)
      {
        FieldInfo f = t.GetField(campo, Todos | BindingFlags.DeclaredOnly);
        if (f != null)
        {
          f.SetValue(instancia, valor);
          return true;
        }

        PropertyInfo p = t.GetProperty(campo, Todos | BindingFlags.DeclaredOnly);
        if (p != null && p.CanWrite)
        {
          p.SetValue(instancia, valor);
          return true;
        }
      }

      Avisar(instancia.GetType(), campo);
      return false;
    }
  }
}
#endif
