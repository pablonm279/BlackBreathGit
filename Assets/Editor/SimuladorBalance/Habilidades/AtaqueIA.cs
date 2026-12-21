// Simulador de balance - El Aliento Negro
// Base de los ataques enemigos con tirada: el patrón que repiten casi todos los IAHabilidad de ataque.
//   tirada (IAHabilidad.TiradaAtaque) -> pifia: AP = 0 / fallo / roce / golpe / crítico
//   daño = (dados + PlanoPrevio) * (1 + DanioPct/100); roce * RoceMult; + plano por resultado; * Factor
//   después: AplicarDebuffPorAtaquesreiterados(1) (siempre o solo si impacta, según el script).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public abstract class AtaqueIA : SimHabilidad
  {
    protected enum Atr { Ninguno, Fuerza, Agilidad, Poder }
    /// <summary>A quién elige: Frente (más adelantado), Fondo (más atrás), MenorVida, Base (IAHabilidad: 30% frente, si no fondo).</summary>
    protected enum Pref { Frente, Fondo, MenorVida, Base }

    protected Atr Atributo = Atr.Fuerza;
    protected int Bonus;
    protected int Dados = 2;
    protected int Caras = 8;
    protected int TipoDanio = 1;
    protected double PlanoPrevio;
    protected double RoceMult = 0.5;
    protected double FlatRoce, FlatGolpe, FlatCrit;
    protected double Factor = 1;
    protected int CritExtraHabilidad;
    protected bool DebuffSiempre = true;      // AplicarDebuffPorAtaquesreiterados también en fallo/pifia
    protected bool PifiaTerminaTurno = true;  // EstablecerAPActualA(0)
    protected bool FilaCompleta;              // golpea a toda la fila del objetivo (daga rasante)
    protected bool ZonaColumna;               // objetivo + arriba/abajo en su columna, tirada compartida
    protected Pref Preferencia = Pref.Frente;

    public override void Configurar()
    {
      base.Configurar();
      // Nombres de campos que usan los scripts del juego: si el export los trae, mandan.
      Dados = D.I("XdDanio", D.I("DadosDanio", D.I("DadosCantidad", Dados)));
      Caras = D.I("daniodX", D.I("CarasDanio", D.I("DadosCaras", Caras)));
      Bonus = D.I("bonusAtaque", D.I("BonusAtaque", Bonus));
      TipoDanio = D.I("tipoDanio", TipoDanio);
      PlanoPrevio = D.N("DanioPlano", D.N("BonoBase", PlanoPrevio));
      PlanoDesdeSombras = D.N("bonoPlanoDesdeSombras", PlanoDesdeSombras);
    }

    protected double ValorAtributo()
    {
      switch (Atributo)
      {
        case Atr.Fuerza: return Duenio.Get(Stat.Fuerza);
        case Atr.Agilidad: return Duenio.Get(Stat.Agilidad);
        case Atr.Poder: return Duenio.Get(Stat.Poder);
        default: return 0;
      }
    }

    protected double PlanoDesdeSombras;       // Silenciador: plano extra si atacó escondido
    bool ocultoAlTirar;

    protected virtual double PlanoExtra()
    {
      return ocultoAlTirar ? PlanoDesdeSombras : 0;
    }

    protected double TirarBase(SimBatalla b)
    {
      double d = b.TirarDanio(Duenio, Dados, Caras) + PlanoPrevio + PlanoExtra();
      return d / 100.0 * (100.0 + Duenio.Get(Stat.DanioPct));
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      if (pos.Count == 0) return null;
      int fila = Duenio.PosY;
      switch (Preferencia)
      {
        case Pref.MenorVida: return pos.OrderBy(x => x.HP).First();
        case Pref.Fondo: return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - fila)).First();
        case Pref.Base:
          if (b.Rng.Pct(30)) return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - fila)).First();
          return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - fila)).First();
        default: return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - fila)).First();
      }
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo)
    {
      if (FilaCompleta)
        return b.Vivas(objetivo.Lado).Where(x => x.PosY == objetivo.PosY).OrderByDescending(x => x.PosX).ToList();
      if (ZonaColumna)
        return b.Vivas(objetivo.Lado).Where(x => x.PosX == objetivo.PosX && Math.Abs(x.PosY - objetivo.PosY) <= 1).ToList();
      return base.Afectados(b, objetivo);
    }

    SimObstaculo obstaculoActual;
    public override bool RequiereObjetivo => obstaculoActual == null;
    public SimObstaculo ObstaculoObjetivo(SimBatalla b)
    {
      if (!EsHostil || !AfectaObstaculos || b.Obstaculos.Count == 0 || Duenio.Provocador() != null) return null;
      int alcance = Alcance + BonusAlcanceMelee(b);
      foreach (SimObstaculo o in b.Obstaculos)
      {
        if (o.Lado == Duenio.Lado) continue;
        SimBatalla.Distancia(Duenio, o.Lado, o.X, o.Y, out int v, out int h);
        if (Math.Abs(v) <= Ancho && h <= alcance && (!EsMelee || Duenio.Inmovil <= 0 || h <= 1 && Math.Abs(v) <= 1)) return o;
      }
      return null;
    }

    public bool UsarContraObstaculo(SimBatalla b)
    {
      obstaculoActual = ObstaculoObjetivo(b);
      if (obstaculoActual == null) return false;
      try { return Usar(b, null); }
      finally { obstaculoActual = null; }
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      if (obstaculoActual != null)
      {
        ocultoAlTirar = DesdeSigilo;
        b.GolpearObstaculo(obstaculoActual, Duenio, TirarBase(b));
        return;
      }
      bool compartida = FilaCompleta || ZonaColumna;
      foreach (SimUnidad t in Afectados(b, objetivo))
      {
        if (t == null || !t.Viva) continue;
        if (b.ResisteMagia(this, t)) continue;
        AplicarEfectos(b, t, compartida ? tirada : b.D20(Duenio));
        if (!Duenio.Viva) break;
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      ocultoAlTirar = Duenio.Escondido > 0;
      int r = b.TiradaAtaque(this, Duenio, objetivo, tirada, ValorAtributo(), Bonus, Duenio.Get(Stat.CritDado) + CritExtraHabilidad);
      if (r <= 0)
      {
        b.FalloAtaque(objetivo, Duenio, EsMelee);
        if (r < 0 && PifiaTerminaTurno) Duenio.AP = 0;
        if (DebuffSiempre) objetivo.AplicarDebuffPorAtaquesReiterados(1);
        return;
      }

      double danio = TirarBase(b);
      if (r == 1) danio *= RoceMult;
      danio += r == 1 ? FlatRoce : r == 2 ? FlatGolpe : FlatCrit;
      danio *= Factor;
      b.RecibirDanio(objetivo, danio, TipoDanio, r == 3, Duenio, this);
      AlImpactar(b, objetivo, r);
      objetivo.AplicarDebuffPorAtaquesReiterados(1);
    }

    /// <summary>Efectos extra al impactar (1 roce, 2 golpe, 3 crítico).</summary>
    protected virtual void AlImpactar(SimBatalla b, SimUnidad objetivo, int resultado) { }
  }

  /// <summary>Rayo necrótico: sin tirada de ataque, 2d8 necrótico.</summary>
  [ModeloDe("IARayoNecrotico", Hash = "40275d068bac")]
  public sealed class SimIARayoNecrotico : SimHabilidad
  {
    int dados = 2, caras = 8;

    public SimIARayoNecrotico()
    {
      CostoAP = 3; Alcance = 5; Ancho = 2; EsMelee = false; OrigenMagico = true; Prioridad = 0;
    }

    public override void Configurar()
    {
      base.Configurar();
      dados = D.I("DadosCantidad", dados);
      caras = D.I("DadosCaras", caras);
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      double d = b.TirarDanio(Duenio, dados, caras) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      b.RecibirDanio(objetivo, d, 9, false, Duenio, this);
      objetivo.AplicarDebuffPorAtaquesReiterados(1);
    }
  }

  /// <summary>IAMeleeEscarcha: base de los Espectros de Escarcha (daño de hielo, Fuerza).</summary>
  public abstract class MeleeEscarcha : AtaqueIA
  {
    protected MeleeEscarcha(int dados, int caras, int fijo, int bonus, int critExtra, int cd, int prio, int costo)
    {
      Atributo = Atr.Fuerza; Dados = dados; Caras = caras; PlanoPrevio = fijo; Bonus = bonus; CritExtraHabilidad = critExtra;
      CooldownMax = cd; Prioridad = prio; CostoAP = costo; TipoDanio = 5; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    public override void Configurar()
    {
      base.Configurar();
      Dados = D.I("Dados", Dados);
      Caras = D.I("Caras", Caras);
      PlanoPrevio = D.N("DanioFijo", PlanoPrevio);
      Bonus = D.I("BonusAtaque", Bonus);
      CritExtraHabilidad = D.I("BonusRangoCritico", CritExtraHabilidad);
      // El Awake del juego copia las propiedades a los campos: hCooldownMax / prioridad / costoAP ya vienen así.
    }
  }

  [ModeloDe("IARoceGelido", Hash = "70e9bc70b109")]
  public sealed class SimIARoceGelido : MeleeEscarcha
  {
    public SimIARoceGelido() : base(1, 6, 1, 4, 1, 0, 0, 2) { }
  }

  /// <summary>Garra del Aullido Gélido. Falta: bono de Escarcha Devorada del Grito (EnemigoGritoEscarcha).</summary>
  [ModeloDe("IAAullidoGelido", Hash = "56b22796334e")]
  public sealed class SimIAAullidoGelido : MeleeEscarcha
  {
    public SimIAAullidoGelido() : base(1, 8, 2, 6, 0, 0, 0, 2) { }
  }

  /// <summary>Abrazo del Invierno: al impactar, TS Fortaleza 15 o Congelado 2. Falta: trampas de hielo alrededor.</summary>
  [ModeloDe("IAAbrazoInvierno", Hash = "c74f59b6a33d")]
  public sealed class SimIAAbrazoInvierno : MeleeEscarcha
  {
    int cd = 15, stacks = 2;

    public SimIAAbrazoInvierno() : base(1, 8, 8, 8, 0, 3, 10, 3) { }

    public override void Configurar()
    {
      base.Configurar();
      cd = D.I("CdFortaleza", cd);
      stacks = D.I("StacksCongelado", stacks);
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad objetivo, int resultado)
    {
      if (objetivo.Viva && b.TiradaSalvacion(objetivo, 1, cd)) b.AplicarEstado(objetivo, EstadoSim.Congelado, stacks, Duenio);
    }
  }
}
