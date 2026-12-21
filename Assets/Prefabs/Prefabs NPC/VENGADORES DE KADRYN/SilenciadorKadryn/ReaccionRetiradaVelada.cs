using UnityEngine;

[DisallowMultipleComponent]
public sealed class ReaccionRetiradaVelada : Reaccion
{
    public const string Nombre = "Retirada velada";
    bool reaccionEnCurso;

    public static string Efecto() => BitacoraTextos.T(
        "Cada vez que un enemigo falla un ataque contra el Silenciador, este se esconde y se teletransporta a otra casilla libre si hay una disponible.",
        "Whenever an enemy misses the Silencer with an attack, he hides and teleports to another free tile if one is available.",
        "Sempre que um inimigo erra um ataque contra o Silenciador, ele se esconde e se teletransporta para outra casa livre, se houver uma disponível.",
        "每当敌人攻击噤声者未命中时，噤声者就会隐藏，并在有其他可用空格时传送至该处。");

    void Awake()
    {
        scEstaUnidad = GetComponent<Unidad>();
        TipoTrigger = 1;
        permanente = true;
        nombre = Nombre;
        descripcion = BitacoraTextos.T("Retirada velada · Reacción permanente",
            "Veiled Retreat · Permanent reaction", "Retirada Velada · Reação permanente",
            "隐幕撤离 · 永久反应") + "\n" + Efecto();
    }

    public override void AplicarEfectos(Unidad origenAtaque, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
    {
        var unidad = scEstaUnidad;
        if (reaccionEnCurso || !origenAtaque || !unidad || origenAtaque == unidad ||
            unidad.HP_actual <= 0 || !unidad.isActiveAndEnabled) return;
        var salida = unidad.CasillaPosicion;
        var batalla = BattleManager.Instance;
        if (!salida || !batalla || batalla.lCasillasTotal == null || !origenAtaque.CasillaPosicion ||
            origenAtaque.CasillaPosicion.lado == salida.lado) return;
        Casilla destino = null;
        int distancia = -1;
        foreach (Casilla candidata in batalla.lCasillasTotal)
        {
            if (!candidata || candidata == salida || candidata.lado != salida.lado || candidata.Presente ||
                !unidad.PuedeOcuparCasilla(candidata)) continue;
            int d = Mathf.Abs(candidata.posX-salida.posX) + Mathf.Abs(candidata.posY-salida.posY);
            if (d > distancia) { distancia = d; destino = candidata; }
        }
        reaccionEnCurso = true;
        try
        {
            if (unidad.ObtenerEstaEscondido() == 0) unidad.GanarEscondido(1);
            // La retirada se lee en el origen. No señalar la nueva casilla oculta.
            SilenciadorVfx.Retirada(salida);
            if (destino)
            {
                destino.NuevoObjetoPresenteEnCasilla(gameObject);
                if (unidad.CasillaPosicion == destino && unidad.HP_actual > 0)
                {
                    batalla.ActualizarCasillasMelee();
                }
            }
        }
        finally { reaccionEnCurso = false; }
    }
}
