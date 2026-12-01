using System.Collections.Generic;
using UnityEngine;

// Pasiva "Ultimo Suspiro": al morir deja Picos de Escarcha en su casilla y en las adyacentes de su columna.
public class ReaccionUltimoSuspiro : Reaccion
{
    void Start()
    {
        TipoTrigger = 3; // al morir
        usos = 1;
        permanente = true;
        nombre = "Último Suspiro";
        scEstaUnidad = GetComponent<Unidad>();
        descripcion = TRADU.i != null
            ? TRADU.i.Traducir("Reacción: Al morir deja Picos de Escarcha en su casilla y en las contiguas de su columna.")
            : "";
    }

    public override async void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
    {
        if (uTriggerer == null || uTriggerer.HP_actual >= 1f || usos <= 0)
        {
            return;
        }

        usos--;
        Casilla casillaMuerte = uTriggerer.CasillaPosicion;
        if (casillaMuerte == null)
        {
            return;
        }

        List<Casilla> destinos = new List<Casilla> { casillaMuerte };
        destinos.AddRange(casillaMuerte.ObtenerCasillasAdyacentesEnColumna());

        // La casilla del muerto se libera un instante despues de las reacciones de muerte.
        await BattleManager.DelayCombateAsync(800);
        if (BattleManager.Instance == null)
        {
            return;
        }

        foreach (Casilla casilla in destinos)
        {
            if (casilla == null) { continue; }
            EscarchaUtil.CrearPicoEn(casilla);
        }
    }
}
