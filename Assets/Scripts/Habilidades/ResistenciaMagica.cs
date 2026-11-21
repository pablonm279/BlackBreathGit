using System.Collections.Generic;
using UnityEngine;

// Resistencia Magica (RM): atributo universal en % de las unidades (Unidad.resistenciaMagicaPorcentaje).
// Solo afecta a habilidades hostiles marcadas con origenMagico = true; es independiente del tipo de daño
// y de las resistencias elementales.
//
// Regla: UNA sola tirada de RM por habilidad y por objetivo afectado, sin importar cuantos efectos o
// instancias de daño tenga la habilidad. En habilidades de area cada objetivo hace su propia tirada.
// Si la RM supera la tirada, se ignora por completo esa aplicacion (daño y efectos secundarios).
// Si falla, la habilidad se resuelve normalmente (salvaciones y resistencias incluidas).
//
// Punto de integracion unico:
//  - Habilidad (personajes)  -> Habilidad.AplicarEfectosConResistenciaMagica
//  - IAHabilidad (enemigos)  -> IAHabilidad.AplicarEfectosHabilidad (envoltorio no virtual)
// Ambos usan ResultadoPorUso para recordar la tirada de cada objetivo durante un mismo uso.
public sealed class ResistenciaMagicaUso
{
    // Una tirada recordada solo vale durante un uso. Los usos se reinician explicitamente (Reiniciar), pero por
    // si una habilidad se dispara desde un camino sin reinicio (p. ej. una reaccion), la tirada tambien caduca.
    private const float CaducidadSegundos = 8f;

    private struct Tirada
    {
        public bool resiste;
        public float momento;
    }

    private readonly Dictionary<Unidad, Tirada> resultados = new Dictionary<Unidad, Tirada>();

    // Empieza un uso nuevo de la habilidad: se olvidan las tiradas anteriores.
    public void Reiniciar()
    {
        resultados.Clear();
    }

    // true = el objetivo resiste la magia: hay que ignorar la aplicacion completa.
    // La tirada se hace como maximo una vez por objetivo y por uso.
    public bool Resiste(Unidad atacante, Unidad objetivo, string nombreHabilidad)
    {
        if (objetivo == null || objetivo == atacante) { return false; }

        Tirada previa;
        if (resultados.TryGetValue(objetivo, out previa) && Time.unscaledTime - previa.momento <= CaducidadSegundos)
        {
            return previa.resiste;
        }

        bool resultado = ResistenciaMagica.TirarResistencia(atacante, objetivo, nombreHabilidad);
        resultados[objetivo] = new Tirada { resiste = resultado, momento = Time.unscaledTime };
        return resultado;
    }
}

public static class ResistenciaMagica
{
    // Tirada de RM: d100 <= RM% => el objetivo resiste. Con RM 0 no hay tirada ni mensajes.
    public static bool TirarResistencia(Unidad atacante, Unidad objetivo, string nombreHabilidad)
    {
        if (objetivo == null) { return false; }

        int rm = objetivo.ObtenerResistenciaMagica(atacante);
        if (rm <= 0) { return false; }

        int tirada = Random.Range(1, 101);
        bool resiste = tirada <= rm;

        objetivo.NotificarResultadoResistenciaMagica(atacante, nombreHabilidad, resiste, tirada, rm);
        return resiste;
    }
}
