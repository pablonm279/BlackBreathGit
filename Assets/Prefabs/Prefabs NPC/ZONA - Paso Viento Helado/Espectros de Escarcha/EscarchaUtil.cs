using System.Collections.Generic;
using UnityEngine;

// Utilidades compartidas de la faccion "Espectros de Escarcha" (Paso Viento Helado).
// Disenio: DISENO_FACCION_ESCARCHA.md (raiz del proyecto).
public static class EscarchaUtil
{
    public const string FactionId = "Espectros de Escarcha";
    public const int ZonaPasoVientoHeladoId = 2;
    public const int ClimaNieve = 4;
    public const int ClimaTormentaNieve = 10;

    // Probabilidad (0-100) de que la faccion sea la elegida cuando esta disponible en el pool del combate.
    public const float ChanceFaccionOtrosClimas = 8f;
    public const float ChanceFaccionNieve = 15f;
    public const float ChanceFaccionTormenta = 40f;

    // Picos de Escarcha que aparecen al inicio de cualquier combate del Paso con ese clima.
    public const int PicosNieveMin = 2;
    public const int PicosNieveMax = 3;
    public const int PicosTormentaMin = 4;
    public const int PicosTormentaMax = 6;

    private const string RutaPrefabPicos = "Escarcha/PicosEscarcha";
    private static GameObject prefabPicos;
    private static bool avisoPrefabPicos;

    public static bool EsClimaEscarcha(int clima)
    {
        return clima == ClimaNieve || clima == ClimaTormentaNieve;
    }

    public static float ObtenerChanceFaccion(int clima)
    {
        if (clima == ClimaTormentaNieve) { return ChanceFaccionTormenta; }
        if (clima == ClimaNieve) { return ChanceFaccionNieve; }
        return ChanceFaccionOtrosClimas;
    }

    public static bool EsFaccionEscarcha(string factionId)
    {
        return string.Equals(factionId, FactionId, System.StringComparison.OrdinalIgnoreCase);
    }

    public static GameObject PrefabPicos
    {
        get
        {
            if (prefabPicos == null)
            {
                prefabPicos = Resources.Load<GameObject>(RutaPrefabPicos);
            }

            return prefabPicos;
        }
    }

    public static PicoEscarcha CrearPicoEn(Casilla casilla)
    {
        if (casilla == null || casilla.Presente != null)
        {
            return null;
        }

        GameObject prefab = PrefabPicos;
        if (prefab == null)
        {
            if (!avisoPrefabPicos)
            {
                avisoPrefabPicos = true;
                Debug.LogWarning("[Escarcha] Falta el prefab Resources/" + RutaPrefabPicos + ": no se crean Picos de Escarcha.");
            }

            return null;
        }

        GameObject go = Object.Instantiate(prefab);
        if (!casilla.PonerObjetoEnCasilla(go))
        {
            Object.Destroy(go);
            return null;
        }

        EscarchaVfx.PicosBrotan(casilla.transform.position);
        return go.GetComponent<PicoEscarcha>();
    }

    // Casillas del mismo lado a distancia 1 (incluye diagonales).
    public static List<Casilla> CasillasAdyacentes(Casilla centro)
    {
        List<Casilla> resultado = new List<Casilla>();
        if (centro == null || BattleManager.Instance == null || BattleManager.Instance.lCasillasTotal == null)
        {
            return resultado;
        }

        foreach (Casilla c in BattleManager.Instance.lCasillasTotal)
        {
            if (c == null || c == centro || c.lado != centro.lado)
            {
                continue;
            }

            if (Mathf.Abs(c.posX - centro.posX) <= 1 && Mathf.Abs(c.posY - centro.posY) <= 1)
            {
                resultado.Add(c);
            }
        }

        return resultado;
    }

    public static List<PicoEscarcha> PicosAdyacentes(Casilla centro)
    {
        List<PicoEscarcha> picos = new List<PicoEscarcha>();
        foreach (Casilla c in CasillasAdyacentes(centro))
        {
            if (c.Presente == null) { continue; }
            PicoEscarcha pico = c.Presente.GetComponent<PicoEscarcha>();
            if (pico != null && pico.hpCurr > 0f)
            {
                picos.Add(pico);
            }
        }

        return picos;
    }
}
