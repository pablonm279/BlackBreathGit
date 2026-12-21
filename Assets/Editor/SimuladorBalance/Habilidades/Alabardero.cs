// Simulador de balance - El Aliento Negro
// Alabardero (IDClase 7). NIVEL de habilidad: 1-3, 4 = 4a, 5 = 4b.
// Las pasivas del Alabardero son componentes REPRESENTACION* con NIVEL (no campos PASIVA_): se leen de la lista de habilidades exportada.
// Alcance de alabarda: la columna normal del melee y la de atrás (alcance melee + 1).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class AlabarderoSim
  {
    /// <summary>AlabarderoComun.NivelPasiva: NIVEL del componente de ese tipo (0 si no lo tiene).</summary>
    public static int NivelPasiva(SimUnidad u, string tipo)
    {
      DatosHabilidad h = u.Datos.Habilidades.FirstOrDefault(x => x.Tipo == tipo);
      return h == null ? 0 : Math.Max(1, h.Nivel);
    }

    public static bool EsMelee(SimUnidad u) { return u.Habilidades.Any(h => !h.EsPasiva && h.EsHostil && h.EsMelee); }

    public static ClaseAlabarderoSim Clase(SimUnidad u) { return u.Habilidades.OfType<ClaseAlabarderoSim>().FirstOrDefault(); }
  }

  /// <summary>HabilidadAtaqueAlabarda: tirada de Fuerza, dados + Fuerza + plano, penetración, Ataques en línea opcionales.</summary>
  public abstract class AtaqueAlabardaBase : AtaqueHeroe
  {
    protected int BonusPlano;
    protected virtual bool UsaAlcanceAlabarda => true;
    protected virtual bool UsaAtaquesEnLinea => false;
    protected virtual bool IgnoraArmaduraTotal => false;

    protected AtaqueAlabardaBase()
    {
      EsMelee = true; Atr = Stat.Fuerza; Dados = 1; Caras = 8; TipoDanio = 2;
    }

    public override void Configurar()
    {
      base.Configurar();
      ParametrosPorNivel();
      Alcance = UsaAlcanceAlabarda ? 2 : 1;
      Ancho = 1;
    }

    /// <summary>ActualizarParametrosPorNivel del juego.</summary>
    protected virtual void ParametrosPorNivel() { }

    // ---- Ataques en línea ----
    void Columnas(SimBatalla b, out int normal, out int extra)
    {
      int alcance = 1 + BonusAlcanceMelee(b);
      int min = 7 - alcance - Duenio.PosX;
      normal = 0; extra = 0;
      if (min > 3) return;
      normal = Math.Max(1, min);
      if (UsaAlcanceAlabarda && normal > 1) extra = normal - 1;
    }

    protected SimUnidad Secundario(SimBatalla b, SimUnidad principal)
    {
      if (!UsaAtaquesEnLinea || AlabarderoSim.NivelPasiva(Duenio, "REPRESENTACIONAtaquesEnLinea") <= 0) return null;
      Columnas(b, out int normal, out int extra);
      if (normal <= 0 || extra <= 0) return null;
      int otra;
      if (principal.PosX == normal) otra = extra;
      else if (principal.PosX == extra) otra = normal;
      else return null;
      SimUnidad s = b.En(principal.Lado, otra, principal.PosY);
      if (s == null || !s.Viva || s == principal || s.Escondido > 0) return null;
      return s;
    }

    static int PenAtaqueLinea(int n) { return n == 3 || n == 4 ? 1 : n == 5 ? 0 : 2; }
    static int PenPctLinea(int n) { return n == 1 ? 15 : n == 5 ? 5 : 10; }

    // ---- Valor ----
    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int penAnterior = Penetracion;
      if (IgnoraArmaduraTotal) Penetracion = 99;
      double v = ValorAtaque(b, t, Bonus, CritHab, BonusPlano) + ValorExtra(b, t);
      SimUnidad s = Secundario(b, t);
      if (s != null)
      {
        int n = AlabarderoSim.NivelPasiva(Duenio, "REPRESENTACIONAtaquesEnLinea");
        v += 0.9 * ValorAtaque(b, s, Bonus - PenAtaqueLinea(n), n == 4 ? CritHab : -50, BonusPlano);
      }

      Penetracion = penAnterior;
      return v;
    }

    protected virtual double ValorExtra(SimBatalla b, SimUnidad t) { return 0; }

    // ---- Resolución ----
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Impacto(b, t, tirada, false, 0, 0, false, true);
      if (r == -1 || !Duenio.Viva) return;
      SimUnidad s = Secundario(b, t);
      if (s == null) return;
      int n = AlabarderoSim.NivelPasiva(Duenio, "REPRESENTACIONAtaquesEnLinea");
      Impacto(b, s, tirada, true, PenAtaqueLinea(n), PenPctLinea(n), n == 4, true);
    }

    /// <summary>HabilidadAtaqueAlabarda.EjecutarImpacto.</summary>
    public int Impacto(SimBatalla b, SimUnidad t, int tirada, bool secundario, int penAtaque, int penPct, bool permiteCritSecundario, bool gastarAPPorPifia)
    {
      if (t == null || !t.Viva) return 0;
      double crit = secundario && !permiteCritSecundario ? -50 : CritHab;
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Duenio.Get(Stat.Fuerza), Bonus - penAtaque, Duenio.Get(Stat.CritDado) + crit, 0);
      if (r == -1 && !secundario && gastarAPPorPifia) Duenio.AP = 0;
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, true);
      }
      else
      {
        double d = b.TirarDanio(Duenio, Dados, Caras) + Duenio.Get(Stat.Fuerza) + BonusPlano;
        d = d / 100.0 * (100 + Duenio.Get(Stat.DanioPct) - penPct);
        if (r == 1) d -= d / 2;
        AplicarDanio(b, t, d, r == 3);
        AlcanzarObjetivo(b, t, r, secundario);
      }

      t.AplicarDebuffPorAtaquesReiterados(1);
      return r;
    }

    protected virtual void AplicarDanio(SimBatalla b, SimUnidad t, double d, bool critico)
    {
      b.RecibirDanio(t, d, TipoDanio, critico, Duenio, this, ignoraArmadura: IgnoraArmaduraTotal, penetracionHabilidad: Penetracion);
    }

    protected virtual void AlcanzarObjetivo(SimBatalla b, SimUnidad t, int r, bool secundario) { }
  }

  /// <summary>Alabardazo: 3 PA, 1d8 + Fuerza perforante, penetración 1, alcance de alabarda, Ataques en línea. En crítico: Sangrado = daño / 4.</summary>
  [ModeloDe("AtaqueAlabarda", Hash = "f04d3eb1e7f4")]
  public sealed class AtaqueAlabardaSim : AtaqueAlabardaBase
  {
    protected override bool UsaAtaquesEnLinea => true;

    public AtaqueAlabardaSim()
    {
      CostoAP = 3; Esforzable = 1; Bonus = 0; Dados = 1; Caras = 8; TipoDanio = 2; Penetracion = 1;
    }

    protected override void AplicarDanio(SimBatalla b, SimUnidad t, double d, bool critico)
    {
      base.AplicarDanio(b, t, d, critico);
      if (!critico || !t.Viva) return;
      int stacks = (int)(d / 4);   // * (100 + mod_CriticoDañoBonus) / 100: ese bono no se exporta como stat aparte
      if (stacks > 0) b.AplicarEstado(t, EstadoSim.Sangrado, stacks, Duenio);
    }

    /// <summary>Reacción de Zona de Control: tirada propia, sin gastar PA por pifia.</summary>
    public int ReaccionOportunidad(SimBatalla b, SimUnidad t, int penAtaque, int penPct)
    {
      return Impacto(b, t, b.D20(Duenio), false, penAtaque, penPct, false, false);
    }
  }

  /// <summary>Golpe de Asta: 2 PA, cd 2 (1 en 4a), melee sin alcance de alabarda, 1d4 (2d4 nv3) + Fuerza contundente, +1 ataque (+2 4b). TS Fortaleza 11 (12 nv2) -> Aturdido 1.</summary>
  [ModeloDe("GolpeDeAsta", Hash = "12a4d2783746")]
  public sealed class GolpeDeAstaSim : AtaqueAlabardaBase
  {
    int cd = 11;
    protected override bool UsaAlcanceAlabarda => false;

    public GolpeDeAstaSim()
    {
      CostoAP = 2; Esforzable = 1; TipoDanio = 3; Caras = 4;
    }

    protected override void ParametrosPorNivel()
    {
      Bonus = Nivel == 5 ? 2 : 1;
      cd = Nivel >= 2 ? 12 : 11;
      Dados = Nivel >= 3 ? 2 : 1;
      CooldownMax = Nivel == 4 ? 1 : 2;
      Penetracion = 0;
    }

    protected override double ValorExtra(SimBatalla b, SimUnidad t)
    {
      if (t.Aturdido != 0) return 0;
      double pFalla = Math.Max(0.05, Math.Min(0.95, (cd - 1 - t.AtributoTS(1)) / 20.0));
      return pFalla * 0.6 * (2 + t.APMax * 1.2);
    }

    protected override void AlcanzarObjetivo(SimBatalla b, SimUnidad t, int r, bool secundario)
    {
      if (t.Viva && b.TiradaSalvacion(t, 1, cd)) b.AplicarEstado(t, EstadoSim.Aturdido, 1, Duenio);
    }
  }

  /// <summary>Ruptura: 4 PA, cd 3, 2d8 + Fuerza (+3 nv3) cortante que ignora la armadura, +2 ataque (4a), Ataques en línea. TS Fortaleza 11 (12 nv2) -> rompe 2 de armadura (3 en 4b).</summary>
  [ModeloDe("Ruptura", Hash = "1db6b29bf6a5")]
  public sealed class RupturaSim : AtaqueAlabardaBase
  {
    int cd = 11, rota = 2;
    protected override bool UsaAtaquesEnLinea => true;
    protected override bool IgnoraArmaduraTotal => true;

    public RupturaSim()
    {
      CostoAP = 4; Esforzable = 2; TipoDanio = 1; Dados = 2; Caras = 8; CooldownMax = 3;
    }

    protected override void ParametrosPorNivel()
    {
      cd = Nivel >= 2 ? 12 : 11;
      BonusPlano = Nivel >= 3 ? 3 : 0;
      Bonus = Nivel == 4 ? 2 : 0;
      rota = Nivel == 5 ? 3 : 2;
      CooldownMax = 3;
      Penetracion = 0;
    }

    protected override double ValorExtra(SimBatalla b, SimUnidad t)
    {
      double pFalla = Math.Max(0.05, Math.Min(0.95, (cd - 1 - t.AtributoTS(1)) / 20.0));
      return t.ArmaduraActual() > 0 ? pFalla * 0.6 * Math.Min(rota, t.ArmaduraActual()) * 1.5 : 0;
    }

    protected override void AlcanzarObjetivo(SimBatalla b, SimUnidad t, int r, bool secundario)
    {
      if (t.Viva && b.TiradaSalvacion(t, 1, cd)) t.ArmaduraRota += rota;
    }
  }

  /// <summary>Gancho: 3 PA, cd 3 (2 en 4b), 1d8 + Fuerza cortante, +1 ataque (+2 nv2). TS Reflejos 12 (13 nv3) -> Sangrado 2 (4 en 4a), Desestabilizado (-2 Defensa, -1 Ataque, 2 turnos) y lo arrastra una columna hacia adelante.</summary>
  [ModeloDe("Gancho", Hash = "cb2127f7511e")]
  public sealed class GanchoSim : AtaqueAlabardaBase
  {
    int cd = 12, sangrado = 2;

    public GanchoSim()
    {
      CostoAP = 3; Esforzable = 1; TipoDanio = 1; Dados = 1; Caras = 8;
    }

    protected override void ParametrosPorNivel()
    {
      Bonus = Nivel >= 2 ? 2 : 1;
      cd = Nivel >= 3 ? 13 : 12;
      sangrado = Nivel == 4 ? 4 : 2;
      CooldownMax = Nivel == 5 ? 2 : 3;
      Penetracion = 0;
    }

    protected override double ValorExtra(SimBatalla b, SimUnidad t)
    {
      double pFalla = Math.Max(0.05, Math.Min(0.95, (cd - 1 - t.AtributoTS(2)) / 20.0));
      double v = pFalla * 0.6 * (sangrado * 0.8 + 2.5);
      if (t.PosX < 3 && !AlabarderoSim.EsMelee(t)) v += pFalla * 0.6 * 2;   // traer a un tirador al frente
      return v;
    }

    static void Desestabilizar(SimUnidad u, SimUnidad origen)
    {
      if (u.TieneBuff("Desestabilizado")) return;
      u.AplicarBuff(new SimBuff { Nombre = "Desestabilizado", EsDebuff = true, Duracion = 2, Origen = origen }.Con(Stat.Defensa, -2).Con(Stat.Ataque, -1));
    }

    protected override void AlcanzarObjetivo(SimBatalla b, SimUnidad t, int r, bool secundario)
    {
      if (!t.Viva || !b.TiradaSalvacion(t, 2, cd)) return;
      b.AplicarEstado(t, EstadoSim.Sangrado, sangrado, Duenio);
      Desestabilizar(t, Duenio);
      if (t.PosX >= 3 || t.EsInmovilNativo) return;
      SimUnidad adelante = b.En(t.Lado, t.PosX + 1, t.PosY);
      if (adelante == null) b.MoverConEfectos(t, t.PosX + 1, t.PosY);
      else if (adelante.Viva && !adelante.EsInmovilNativo)
      {
        b.Intercambiar(t, adelante);
        Desestabilizar(adelante, Duenio);
      }
    }
  }

  /// <summary>Coordinar: 1 PA, cd 4 (3 nv3). Un aliado que no actuó pasa a actuar ya: +1 PA (+2 4b, +1 si al Alabardero le queda PA) y Coordinado +1 ataque (+2 nv2) 1 turno; Descolocado -1 Defensa hasta su turno siguiente (salvo 4a). Termina el turno.</summary>
  [ModeloDe("Coordinar", Hash = "911ce7f42e22")]
  public sealed class CoordinarSim : SimHabilidad
  {
    public CoordinarSim()
    {
      CostoAP = 1; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      CooldownMax = Nivel >= 3 ? 3 : 4;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(a => a != Duenio && b.TodaviaNoActuo(a)).ToList();
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int ap = (Nivel == 5 ? 2 : 1) + (Duenio.AP - CostoAP >= 1 ? 1 : 0);
      // vale si al Alabardero le queda poco para hacer: cede su PA sobrante a un aliado
      double v = ap * 2.2 + (Nivel >= 2 ? 1.5 : 1) - Math.Max(0, Duenio.AP - CostoAP - 1) * 1.8;
      if (!t.EsHeroe) v -= 2;
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TodaviaNoActuo(t)) return;
      bool cede = Duenio.AP >= 1;
      int ap = (Nivel == 5 ? 2 : 1) + (cede ? 1 : 0);
      b.AplicarEstado(t, EstadoSim.APModificador, ap, Duenio);
      t.RemoverBuff("Coordinado");
      t.AplicarBuff(new SimBuff { Nombre = "Coordinado", Duracion = 1 }.Con(Stat.Ataque, Nivel >= 2 ? 2 : 1));
      if (Nivel != 4 && !t.TieneBuff("Descolocado"))
      {
        var desc = new SimBuff { Nombre = "Descolocado", EsDebuff = true }.Con(Stat.Defensa, -1);
        desc.AlIniciarTurno = u => { if (desc.Nivel >= 1) u.RemoverBuff(desc); else desc.Nivel++; };
        t.AplicarBuff(desc);
      }

      b.ActuarAhora(t);
      Duenio.AP = 0;   // BattleManager.TerminarTurno
    }
  }

  /// <summary>Fanfarronear: 2 PA, cd 4, aliados del lado. Cada aliado: TS Mental 11 (10 nv2): si se salva, Desafiado +10% crítico (+20% 4a), +daño crítico, 2 turnos, y el Alabardero gana Desafiando (+5% crítico) por cada uno; si falla, Molesto (-1 Ataque, -2 TS Mental, 1 turno) salvo 4b.</summary>
  [ModeloDe("Fanfarronear", Hash = "4aff97d7c1ac")]
  public sealed class FanfarronearSim : SimHabilidad
  {
    public FanfarronearSim()
    {
      CostoAP = 2; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    int Cd => Nivel >= 2 ? 10 : 11;
    int CritDesafiado => Nivel == 4 ? 4 : 2;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      double v = 0;
      foreach (SimUnidad a in b.Aliados(Duenio))
      {
        if (a == Duenio || a.TieneBuff("Desafiado")) continue;
        double pSalva = 1 - Math.Max(0.05, Math.Min(0.95, (Cd - 1 - a.AtributoTS(3)) / 20.0));
        v += pSalva * (CritDesafiado * 0.9 + 0.6) - (Nivel != 5 ? (1 - pSalva) * 1.2 : 0);
      }

      return v - 1;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      int desafiados = 0;
      foreach (SimUnidad a in b.Aliados(Duenio).ToList())
      {
        if (a == Duenio || !a.Viva) continue;
        if (!b.TiradaSalvacion(a, 3, Cd))
        {
          if (a.TieneBuff("Desafiado")) continue;
          // el +daño crítico (cantCritDaño) no entra en el daño en el juego
          a.AplicarBuff(new SimBuff { Nombre = "Desafiado", Duracion = 2, Origen = Duenio }.Con(Stat.CritDado, CritDesafiado));
          desafiados++;
        }
        else if (Nivel != 5 && !a.TieneBuff("Molesto"))
        {
          a.AplicarBuff(new SimBuff { Nombre = "Molesto", EsDebuff = true, Duracion = 1, Origen = Duenio }.Con(Stat.Ataque, -1).Con(Stat.TSMental, -2));
        }
      }

      for (int i = 0; i < desafiados; i++)
        Duenio.AplicarBuff(new SimBuff { Nombre = "Desafiando", Duracion = 2, Stackeable = true }.Con(Stat.CritDado, 1));
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>
  /// Zona de Control: 3 PA, cd 3, solo desde la columna del frente. Controla las 3 casillas enemigas del frente (fila ±1) y la del medio de su fila;
  /// -1 Defensa. Termina el turno. Un enemigo que entra en su turno recibe un Alabardazo (-1 ataque hasta nv2, -20%/-15% daño); si pega, ese enemigo
  /// pierde todo su PA; si falla, la zona se cae (salvo 4a). Se cae al recibir daño (salvo 4b) y al empezar el turno del Alabardero.
  /// </summary>
  [ModeloDe("ZonaDeControl", Hash = "522d6c4803b5")]
  [ModeloDe("TrampaZonaControl", Hash = "771a789ee341")]
  public sealed class ZonaDeControlSim : SimHabilidad
  {
    readonly HashSet<SimUnidad> reaccionados = new HashSet<SimUnidad>();
    public bool Activa;

    public ZonaDeControlSim()
    {
      CostoAP = 3; CooldownMax = 3; EsMelee = false; EsHostil = true;
    }

    public override bool RequiereObjetivo => false;

    IEnumerable<(int, int)> Casillas()
    {
      for (int dy = -1; dy <= 1; dy++)
      {
        int y = Duenio.PosY + dy;
        if (y >= 1 && y <= 5) yield return (3, y);
      }

      yield return (2, Duenio.PosY);
    }

    public override bool Disponible(SimBatalla b) { return Duenio.PosX == 3 && base.Disponible(b); }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      if (Activa || AlabarderoSim.Clase(Duenio) == null) return 0;
      int otro = Duenio.Lado == 1 ? 2 : 1;
      // casillas vacías de la zona que algún enemigo melee podría pisar
      int vacias = Casillas().Count(c => b.En(otro, c.Item1, c.Item2) == null);
      int melee = b.Rivales(Duenio).Count(e => AlabarderoSim.EsMelee(e) && e.PosX < 3);
      if (vacias == 0 || melee == 0) return 0;
      return Math.Min(vacias, melee) * 2.5 - Math.Max(0, Duenio.AP - CostoAP) * 1.2;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Cancelar(b);
      int otro = Duenio.Lado == 1 ? 2 : 1;
      var ataque = Duenio.Habilidades.OfType<AtaqueAlabardaSim>().FirstOrDefault();
      int penAtk = Nivel >= 3 ? 0 : 1, penPct = Nivel >= 2 ? 15 : 20;
      foreach (var c in Casillas())
      {
        // se agregan sin ColocarTrampa: solo reaccionan a quien entra en su propio turno
        b.Trampas.Add(new SimTrampa
        {
          Nombre = "Zona de control", Lado = otro, X = c.Item1, Y = c.Item2, Creador = Duenio, Usos = 999, Duracion = 1,
          Efecto = u =>
          {
            if (!Activa || !Duenio.Viva || ataque == null || b.Activa != u || reaccionados.Contains(u)) return;
            reaccionados.Add(u);
            int r = ataque.ReaccionOportunidad(b, u, penAtk, penPct);
            if (r >= 1) { u.AP = 0; return; }
            if (Nivel != 4) Cancelar(b);
          }
        });
      }

      Activa = true;
      reaccionados.Clear();
      Duenio.RemoverBuff("Zona de Control");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Zona de Control" }.Con(Stat.Defensa, -1));
      Duenio.AP = 0;   // termina el turno
    }

    public void Cancelar(SimBatalla b)
    {
      Activa = false;
      reaccionados.Clear();
      Duenio.RemoverBuff("Zona de Control");
      b.Trampas.RemoveAll(t => t.Nombre == "Zona de control" && t.Creador == Duenio);
    }

    public override void AlIniciarTurnoDuenio() { if (Activa) Cancelar(Batalla); }

    public override void AlRecibirDanio(SimUnidad causante, int danio, int tipo)
    {
      if (Activa && danio > 0 && Nivel != 5) Cancelar(Batalla);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Paso al Costado: 1 PA, discreta, 2 usos por turno (3 nv2, 4 nv3). +1 Evasión por paso hasta su turno (4a: +1 Ataque). No cuenta como moverse (no pierde Posición Firme). El cambio de casilla no se modela.</summary>
  [ModeloDe("PasoAlCostado", Hash = "2e1d80710bf8")]
  public sealed class PasoAlCostadoSim : SimHabilidad
  {
    int pasos, evasionDada;

    public PasoAlCostadoSim()
    {
      CostoAP = 1; EsMelee = false; EsHostil = false; EsDiscreta = true;
    }

    public override void Configurar()
    {
      base.Configurar();
      CooldownMax = 0;   // el enfriamiento real arranca al terminar el turno en que se usó
    }

    int UsosPorTurno => Nivel <= 1 ? 2 : Nivel == 2 ? 3 : 4;
    int CooldownNivel => Nivel == 5 ? 2 : 3;

    public override bool RequiereObjetivo => false;

    public override bool Disponible(SimBatalla b) { return pasos < UsosPorTurno && base.Disponible(b); }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      // solo para gastar el último PA cuando no hay nada mejor
      return Duenio.AP <= 1 ? 1.2 : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      pasos++;
      Duenio.Evasion += 1;
      evasionDada++;
      if (Nivel == 4) Duenio.AplicarBuff(new SimBuff { Nombre = "Paso al Costado", Stackeable = true, Duracion = 1 }.Con(Stat.Ataque, 1));
    }

    public override void AlTerminarTurnoDuenio()
    {
      if (pasos > 0) CooldownActual = CooldownNivel + 1;   // baja 1 al empezar el turno siguiente
    }

    public override void AlIniciarTurnoDuenio()
    {
      if (evasionDada > 0) Duenio.Evasion = Math.Max(0, Duenio.Evasion - evasionDada);
      evasionDada = 0;
      pasos = 0;
      Duenio.RemoverBuff("Paso al Costado");
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>
  /// ClaseAlabardero: Posición Firme (si termina el turno sin moverse: -20/25/25/35/25% daño melee recibido, +1 Defensa nv3+, +1 Valentía 4b, hasta su turno)
  /// y Arma Pesada (si se mueve: -2 Ataque, -1 Defensa hasta su turno).
  /// </summary>
  [PasivaDeClase(7, Script = "ClaseAlabardero", Hash = "f9e5cfad19dd")]
  public sealed class ClaseAlabarderoSim : SimHabilidad
  {
    bool seMovio;
    public override bool EsPasiva => true;
    int NivelFirme => AlabarderoSim.NivelPasiva(Duenio, "REPRESENTACIONPosicionFirme");

    static int PctFirme(int n) { return n == 1 ? 20 : n == 2 || n == 3 || n == 5 ? 25 : n == 4 ? 35 : 0; }

    public override void AlIniciarTurnoDuenio()
    {
      seMovio = false;
      Duenio.RemoverBuff("Posición Firme");
      Duenio.RemoverBuff("Arma Pesada");
    }

    public override void AlMoverseVoluntario()
    {
      seMovio = true;
      if (!Duenio.TieneBuff("Arma Pesada"))
        Duenio.AplicarBuff(new SimBuff { Nombre = "Arma Pesada", EsDebuff = true }.Con(Stat.Ataque, -2).Con(Stat.Defensa, -1));
    }

    public override void AlTerminarTurnoDuenio()
    {
      int n = NivelFirme;
      if (seMovio || n <= 0 || Duenio.TieneBuff("Posición Firme")) return;
      Duenio.AplicarBuff(new SimBuff { Nombre = "Posición Firme" }.Con(Stat.Defensa, n >= 3 ? 1 : 0));
      if (n == 5) Batalla.SumarValentia(Duenio, 1);
    }

    public override double ModificarDanioEntrante(SimUnidad causante, SimHabilidad hab, double danio)
    {
      if (!Duenio.TieneBuff("Posición Firme") || hab == null || !hab.EsMelee) return danio;
      return danio * (100 - PctFirme(NivelFirme)) / 100.0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
