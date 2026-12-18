using UnityEngine;

internal static class AudioCaballero
{
    private const string Ruta = "AudioCaballero/";
    private static Transform inactivo;

    internal static void Accion(string nombre)
    {
        float intervalo = nombre == "Marcha" ? .22f :
            nombre == "Grito" || nombre == "Marca" || nombre == "Cura" || nombre == "Hombro" ? .45f : .12f;
        AudioCombateVariado.Sonar(Ruta + nombre, .68f, intervalo);
    }

    internal static void Voz(int indice)
    {
        AudioCombateVariado.Sonar(Ruta + "Voz", .68f, .16f, 3, indice + 1);
    }

    internal static void Impacto(string acento, int resultado)
    {
        // Un solo acento para los objetivos alcanzados a la vez por un barrido.
        string sonido = resultado <= 0 ? "Fallo" : resultado == 1 ? "Roce" : acento;
        AudioCombateVariado.Sonar(Ruta + sonido, resultado <= 0 ? .4f : .65f, .13f);
        if (resultado >= 3) AudioCombateVariado.Sonar(Ruta + "Critico", .56f, .15f);
    }

    internal static GameObject InstanciarVisual(GameObject prefab, Vector3 posicion, Quaternion rotacion)
    {
        // Algunos iconos disparan el sonido en OnEnable, incluso sin demora.
        if (!inactivo)
        {
            var contenedor = new GameObject("Preparar VFX Caballero");
            contenedor.SetActive(false);
            inactivo = contenedor.transform;
        }
        var instancia = Object.Instantiate(prefab, posicion, rotacion, inactivo);
        foreach (var icono in instancia.GetComponentsInChildren<HabilidadIconVFX>(true))
            icono.playSfx = false;
        instancia.transform.SetParent(null, true);
        return instancia;
    }
}
