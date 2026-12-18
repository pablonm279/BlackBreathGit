using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Clase concreta para la linea de armas tipo Guantelete del Canalizador.
// Sigue el mismo patron que armaduraPesadaCaballero.cs / armaEstoque.cs:
// una unica clase reusada por todos los prefabs de esta linea (Comun a Epico),
// donde los datos particulares de cada item viven en el prefab, no en el codigo.
// El prefab guarda el nombre/descripcion en español; aca se traducen (es/en/pt/zh, sin TRADU).
public class ArmaGuanteleteCanalizador : Arma
{
    void Awake()
    {
        string nmejora = nivelMejora > 0 ? "+" + nivelMejora : "";

        if (sNombreItem != null && sNombreItem.Trim() == "Guantelete Canalizador")
        {
            // pt usa "Manopla" (femenino): GeneradorArmasProcedurales.EsFemenino ya lo asume para clase 5.
            sNombreItem = BitacoraTextos.T("Guantelete Canalizador", "Channeler Gauntlet", "Manopla do Canalizador", "引导者护手");
            itemDescripcion = BitacoraTextos.T(
                "Un guantelete de cuero reforzado con hilos conductores. El punto de partida de todo Canalizador.",
                "A reinforced leather gauntlet woven with conductive threads. Every Channeler's starting point.",
                "Uma manopla de couro reforçado com fios condutores. O ponto de partida de todo Canalizador.",
                "以导能丝线加固的皮革护手，是每位引导者的起点。");
        }

        if (!string.IsNullOrEmpty(nmejora) && !string.IsNullOrEmpty(sNombreItem) && !sNombreItem.Contains(nmejora))
        {
            sNombreItem = sNombreItem + " " + nmejora;
        }

        AgregarStatsArmaaDescripcion();
    }
}
