using System.Collections.Generic;
using UnityEngine;

// Sólo modifica la presentación al preparar el mapa. No desplaza nodos
// durante el viaje ni vuelve a calcular al abrir el HUD o al mover la cámara.
internal sealed class SeparacionNodosCampania
{
    // Las escenas de BarricadaBosque ocupan un claro de aproximadamente 2 m,
    // y el mástil ocupa más altura en pantalla que su huella en el terreno.
    // Añadimos margen para el movimiento del estandarte y el giro de recorrido.
    internal const float AnchoMinimo = 2.35f;
    internal const float AltoMinimo = 1.65f;
    const float Paso = .23f;
    const int Anillos = 7;
    const int Direcciones = 8;
    const int Pasadas = 9;
    const int PasadasRefuerzo = 6;
    const float MargenEncuadre = 1.075f;
    const float Cerca = 6.8f;

    internal struct Punto
    {
        internal Vector3 original, posicion;
        internal bool fijo, refuerzo;
        internal List<Vector3> candidatos;
    }

    internal delegate bool Suelo(Vector3 posicion, out Vector3 sobreSuelo);

    internal static void Resolver(Punto[] puntos, Vector3 derechaCamara, Vector3 arribaCamara, Suelo suelo)
    {
        var derechaSuelo = new Vector3(derechaCamara.x, 0f, derechaCamara.z).normalized;
        if (derechaSuelo.sqrMagnitude < .9f) derechaSuelo = Vector3.right;
        Vector3 profundidad = Vector3.Cross(derechaSuelo, Vector3.up);
        var vecinos = new List<int>[puntos.Length];
        for (int i = 0; i < puntos.Length; ++i)
        {
            vecinos[i] = new List<int>(9);
            for (int j = 0; j < puntos.Length; ++j)
            {
                if (i == j) continue;
                Vector3 delta = puntos[j].original - puntos[i].original;
                if (delta.x * delta.x + delta.z * delta.z < Cerca * Cerca)
                    vecinos[i].Add(j);
            }
        }

        for (int pasada = 0; pasada < Pasadas + PasadasRefuerzo; ++pasada)
        {
            bool cambio = false;
            for (int k = 0; k < puntos.Length; ++k)
            {
                int i = pasada % 2 == 0 ? k : puntos.Length - k - 1;
                ref Punto p = ref puntos[i];
                if (p.fijo || vecinos[i].Count == 0) continue;
                float actual = Coste(p.posicion, i);
                if (actual <= .0001f || (p.candidatos == null && actual < .001f)) continue;
                if (p.candidatos == null)
                {
                    p.candidatos = new List<Vector3>(1 + Anillos * Direcciones) { p.original };
                    AgregarCandidatos(p.candidatos, p.original, 1, Anillos);
                }
                if (pasada >= Pasadas && !p.refuerzo)
                {
                    // Ampliar la búsqueda sólo si aún no cumple el mínimo.
                    foreach (int j in vecinos[i])
                    {
                        if (Penalidad(p.posicion - puntos[j].posicion, derechaCamara, arribaCamara, 1f) <= .001f)
                            continue;
                        AgregarCandidatos(p.candidatos, p.original, Anillos + 1, Anillos + 3);
                        p.refuerzo = true;
                        break;
                    }
                }

                var mejor = p.posicion;
                foreach (Vector3 q in p.candidatos)
                {
                    float coste = Coste(q, i);
                    if (coste + .00005f < actual)
                    {
                        mejor = q;
                        actual = coste;
                    }
                }
                if (p.posicion != mejor)
                {
                    p.posicion = mejor;
                    cambio = true;
                }
            }
            if (!cambio)
            {
                if (pasada < Pasadas) { pasada = Pasadas - 1; continue; }
                break;
            }
        }

        void AgregarCandidatos(List<Vector3> candidatos, Vector3 original, int desde, int hasta)
        {
            for (int r = desde; r <= hasta; ++r)
            for (int d = 0; d < Direcciones; ++d)
            {
                float theta = d * (Mathf.PI * 2f / Direcciones);
                Vector3 c = original + Paso * r * (derechaSuelo * Mathf.Cos(theta) + profundidad * Mathf.Sin(theta));
                if (suelo == null || suelo(c, out c)) candidatos.Add(c);
            }
        }

        float Coste(Vector3 q, int id)
        {
            // Un desplazamiento pequeño satisface antes la separación que
            // una fila artificial. Los nodos sanos conservan su posición.
            Vector3 deltaOriginal = q - puntos[id].original;
            float coste = .014f * (deltaOriginal.x * deltaOriginal.x + deltaOriginal.z * deltaOriginal.z);
            foreach (int j in vecinos[id])
                coste += Penalidad(q - puntos[j].posicion, derechaCamara, arribaCamara, MargenEncuadre);
            return coste;
        }
    }

    internal static float Penalidad(Vector3 delta, Vector3 derechaCamara, Vector3 arribaCamara, float margen = 1f)
    {
        float distanciaEnFoto = Mathf.Max(Mathf.Abs(Vector3.Dot(delta, derechaCamara)) / AnchoMinimo,
                                         Mathf.Abs(Vector3.Dot(delta, arribaCamara)) / AltoMinimo);
        float distanciaSuelo = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z) / 1.80f;
        float solape = Mathf.Max(0f, 1f - Mathf.Min(distanciaEnFoto, distanciaSuelo) / margen);
        // Pendiente no nula hasta que se alcanza la separación: no aceptar
        // choques marginales por ahorrar unos centímetros de movimiento.
        return 5f * solape + 3f * solape * solape;
    }
}
