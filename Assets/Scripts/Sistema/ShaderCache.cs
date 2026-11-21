using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cache de Shader.Find. Shader.Find hace una busqueda por nombre cada vez que se llama;
/// los VFX procedurales lo usaban en cada lanzamiento de habilidad.
/// Solo se cachean resultados no nulos para no alterar los fallbacks existentes.
/// </summary>
public static class ShaderCache
{
  private static readonly Dictionary<string, Shader> cache = new Dictionary<string, Shader>(16);

  public static Shader Find(string nombre)
  {
    if (string.IsNullOrEmpty(nombre))
    {
      return Shader.Find(nombre);
    }

    if (cache.TryGetValue(nombre, out Shader shader) && shader != null)
    {
      return shader;
    }

    shader = Shader.Find(nombre);
    if (shader != null)
    {
      cache[nombre] = shader;
    }

    return shader;
  }
}
