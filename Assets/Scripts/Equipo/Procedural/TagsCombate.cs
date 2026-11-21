using System;
using System.Collections.Generic;

// LISTA CENTRAL de tags de combate que pueden elegir los modificadores "contra tag" de armas y armaduras
// (ModArmaId.DanioContraTag y ModArmaduraId.ReduccionContraTag).
//
// Los tags de combate son strings de Unidad.tags (NO son GameObject.tag). Se escriben en el prefab de cada unidad.
//
// RECORDATORIO: al agregar un tag nuevo a una unidad, agregarlo tambien a Todos (abajo). Ese unico cambio lo
// ofrece automaticamente en el selector del editor y en la generacion procedural. Si se olvida, el editor muestra una
// advertencia (consola + aviso en el selector) con los tags de unidades que faltan. Ver TagsCombateValidacion.
public static class TagsCombate
{
    // Nombres exactos (mayusculas y escritura incluidas). Agregar nuevos al final.
    public static readonly string[] Todos =
    {
        "Jefe",
        "Planta",
        "Fey",
        "Nomuerto",
        "Etereo",
        "Animal",
        "Humanoide",
        "Constructo",
        "Criatura",
        "Corrupto",
        "Bestia",
        "Volador",
        "Gigante",
        "Kale'Tav",
        "Zarkil",
        "Demonio",
        "Dragon"
    };

    public static bool EsValido(string tag)
    {
        return !string.IsNullOrEmpty(tag) && Array.IndexOf(Todos, tag) >= 0;
    }

    public static string Aleatorio(System.Random rng)
    {
        return Todos[rng.Next(Todos.Length)];
    }

    // Nombre para mostrar al jugador (usa la traduccion existente de tags; no agrega claves nuevas).
    public static string NombreMostrado(string tag)
    {
        if (string.IsNullOrEmpty(tag)) { return string.Empty; }
        return TRADU.i != null ? TRADU.i.Traducir(tag) : tag;
    }
}
