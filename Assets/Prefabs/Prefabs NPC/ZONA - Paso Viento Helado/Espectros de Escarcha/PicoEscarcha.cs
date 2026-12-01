using UnityEngine;

// Obstaculo "Picos de Escarcha": 10 de vida. Quien lo dana cuerpo a cuerpo recibe 1d8 de frio.
public class PicoEscarcha : Obstaculo
{
    void Start()
    {
        oName = "Picos de Escarcha";
        hpMax = 10;
        hpCurr = 10;
        iDureza = 0;
        intDuracionTurnos = 9999; // persisten hasta destruirse o ser devorados
        bPermiteAtacarDetras = false;
    }

    public override void RecibirDanio(float danio, int tipoDanio, bool esCritico, Unidad uCausante)
    {
        bool estabaEnPie = hpCurr > 0f;
        base.RecibirDanio(danio, tipoDanio, esCritico, uCausante);

        if (!estabaEnPie || uCausante == null || uCausante.HP_actual <= 0f || !EsAtaqueMelee(uCausante))
        {
            return;
        }

        int rebote = Random.Range(1, 9); // 1d8 de frio, sin salvacion
        EscarchaVfx.PicoRebote(uCausante);
        uCausante.RecibirDanio(rebote, 5, false, null, 0, true);
    }

    // Los picos no distinguen bando: castigan cualquier dano cuerpo a cuerpo.
    static bool EsAtaqueMelee(Unidad causante)
    {
        IAUnidad ia = causante.GetComponent<IAUnidad>();
        if (ia != null && ia.HabilidadIAEnEjecucion != null)
        {
            return ia.HabilidadIAEnEjecucion.esMelee;
        }

        BattleManager bm = BattleManager.Instance;
        return bm != null && bm.HabilidadActiva != null && bm.HabilidadActiva.esMelee;
    }

    public override string ObtenerTextoHover()
    {
        const string texto = "<color=#8fe3ff>Picos de Escarcha</color>\nQuien los dañe cuerpo a cuerpo recibe 1d8 de frío.";
        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }

    // Absorcion por el Grito de Escarcha: desaparece sin rebote.
    public void Absorber()
    {
        hpCurr = 0f;
        ForzarDestruccion(true);
    }
}
