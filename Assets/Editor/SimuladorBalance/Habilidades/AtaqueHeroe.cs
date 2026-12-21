// Simulador de balance - El Aliento Negro
// Ayudas para habilidades de ataque de los héroes (Habilidad.TiradaAtaque con una tirada compartida por uso).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public abstract class AtaqueHeroe : SimHabilidad
  {
    protected int Bonus;
    protected int Dados = 2;
    protected int Caras = 8;
    protected int TipoDanio = 1;
    protected int CritHab;
    protected int PifiaExtra;          // Caballero: Armadura Limitante (+5% pifia) pasa 1
    protected int Penetracion;         // Habilidad.penetracionArmadura
    protected Stat Atr = Stat.Fuerza;  // atributo de la tirada y del daño
    protected bool SumaAtributoAlDanio = true;
    protected bool PifiaDejaSinAP = true;

    public override void Configurar()
    {
      base.Configurar();
      Bonus = D.I("bonusAtaque", Bonus);
      Dados = D.I("XdDanio", Dados);
      Caras = D.I("daniodX", Caras);
      TipoDanio = D.I("tipoDanio", TipoDanio);
      CritHab = D.I("criticoRangoHab", CritHab);
      Penetracion = D.I("penetracionArmadura", Penetracion);
    }

    /// <summary>Atributo de la tirada y del daño (el Duelista usa el promedio de Fuerza y Agilidad).</summary>
    protected virtual double Atributo() { return Duenio.Get(Atr); }

    /// <summary>% de daño extra contra un objetivo (Danza del Estoque, etc.), en todos los resultados.</summary>
    protected virtual double PctContra(SimUnidad t) { return 0; }

    /// <summary>Bonos contra un objetivo concreto (marcas, etc.): ataque, crítico y % de daño extra solo en crítico.</summary>
    protected virtual void Contra(SimUnidad t, ref double bonus, ref double crit, ref double pctCrit) { }

    /// <summary>Se llama justo antes de atacar a t (para consumir marcas, etc.).</summary>
    protected virtual void AntesDeAtacar(SimBatalla b, SimUnidad t) { }

    /// <summary>Daño medio de los dados + planos, antes de % y armadura.</summary>
    protected double DanioMedio(double plano)
    {
      return Dados * (Caras + 1) / 2.0 + plano;
    }

    /// <summary>Valor esperado de un ataque: probabilidad de cada resultado x daño mitigado, con bono por rematar.</summary>
    protected double ValorAtaque(SimBatalla b, SimUnidad t, double bonus, double critExtra, double plano, double planoTrasPct = 0, double pctCrit = 0)
    {
      Contra(t, ref bonus, ref critExtra, ref pctCrit);
      double[] p = Probabilidades(b, t, Atributo(), bonus, Duenio.Get(Stat.CritDado) + critExtra, PifiaExtra);
      double pct = 1 + (Duenio.Get(Stat.DanioPct) + PctContra(t)) / 100.0;
      double attr = SumaAtributoAlDanio ? Atributo() : 0;
      int pen = (int)Duenio.Get(Stat.PenetracionArmadura) + Penetracion;
      double medio = DanioMedio(plano + attr) * pct + planoTrasPct;
      double medioCrit = DanioMedio(plano + attr) * (pct + pctCrit / 100.0) + planoTrasPct;
      double golpe = DanioMitigadoEstimado(t, medio, TipoDanio, false, pen);
      double roce = DanioMitigadoEstimado(t, medio / 2, TipoDanio, false, pen);
      double crit = DanioMitigadoEstimado(t, medioCrit, TipoDanio, true, pen);
      double esperado = p[2] * roce + p[3] * golpe + p[4] * crit;
      double maxDanio = DanioMitigadoEstimado(t, (Dados * Caras + plano + attr) * pct + planoTrasPct, TipoDanio, true, pen);
      double probMatar = t.HP <= golpe ? p[3] + p[4] : t.HP <= maxDanio ? (p[3] + p[4]) * 0.35 : 0;
      return PuntajeDanio(t, esperado, probMatar) - p[0] * 2;   // la pifia cuesta Valentía y PA
    }

    /// <summary>Resolución estándar: -1 pifia / 0 fallo / 1 roce (mitad) / 2 golpe / 3 crítico.</summary>
    protected int Atacar(SimBatalla b, SimUnidad t, int tirada, double bonus, double critExtra, double plano, double planoTrasPct = 0, double pctCrit = 0)
    {
      Contra(t, ref bonus, ref critExtra, ref pctCrit);
      AntesDeAtacar(b, t);
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Atributo(), bonus, Duenio.Get(Stat.CritDado) + critExtra, PifiaExtra);
      UltimoResultado = r;
      if (r == -1 && PifiaDejaSinAP) Duenio.AP = 0;   // patrón estándar: EstablecerAPActualA(0) en la pifia
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, EsMelee);
        t.AplicarDebuffPorAtaquesReiterados(1);
        return r;
      }

      double d = b.TirarDanio(Duenio, Dados, Caras) + (SumaAtributoAlDanio ? Atributo() : 0) + plano;
      d = d / 100.0 * (100 + Duenio.Get(Stat.DanioPct) + PctContra(t) + (r == 3 ? pctCrit : 0));
      d += planoTrasPct;
      if (r == 1) d -= d / 2;
      UltimoDanio = b.RecibirDanio(t, d, TipoDanio, r == 3, Duenio, this, penetracionHabilidad: Penetracion);
      t.AplicarDebuffPorAtaquesReiterados(1);
      return r;
    }

    protected int UltimoResultado;
    protected int UltimoDanio;

  }
}
