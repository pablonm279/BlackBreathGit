using System.Collections.Generic;
using UnityEngine;

public sealed class ReaccionEstallidoIgneo : Reaccion
{
    public const int Dificultad = 12;
    public const string Nombre = "Estallido ígneo";
    public const string Texto = "Una vez por atacante y por ronda, al recibir daño físico cuerpo a cuerpo, el lobo estalla en llamas. El atacante debe superar Reflejos (CD 12) o recibir 1d8 de fuego.";

    readonly HashSet<Unidad> atacantes = new HashSet<Unidad>();
    int ronda = -1;

    void Awake()
    {
        scEstaUnidad = GetComponent<Unidad>();
        TipoTrigger = 2;
        permanente = true;
        nombre = Nombre;
    }

    void Start()
    {
        descripcion = TRADU.i != null ? TRADU.i.Traducir(Texto) : Texto;
    }

    public override void AplicarEfectos(Unidad atacante, bool melee, float danio = 0, float tipoDanio = 0)
    {
        if (!melee || tipoDanio < 1 || tipoDanio > 3 || danio <= 0 || !BattleManager.Instance ||
            !scEstaUnidad || scEstaUnidad.HP_actual <= 0 || !atacante || atacante == scEstaUnidad ||
            atacante.HP_actual <= 0) return;

        if (ronda != BattleManager.Instance.RondaNro)
        {
            ronda = BattleManager.Instance.RondaNro;
            atacantes.Clear();
        }
        // Se consume antes de la salvación, incluso si el ataque tiene varios impactos.
        if (!atacantes.Add(atacante)) return;

        RotularReaccion();
        AullidoFuegoVfx.Estallido(scEstaUnidad, atacante);
        if (atacante.TiradaSalvacion(Unidad.TipoSalvacionReflejos, Dificultad))
            atacante.RecibirDanioReflejado(TiradaDeDados.TirarDanio(scEstaUnidad, 1, 8), 4, scEstaUnidad);
    }
}
