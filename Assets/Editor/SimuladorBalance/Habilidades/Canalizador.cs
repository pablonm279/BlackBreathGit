// Simulador de balance - El Aliento Negro
// Canalizador (IDClase 5). NIVEL de habilidad: 1-3, 4 = 4a, 5 = 4b.
// Energía (0-3, ClaseCanalizador.TierEnergia) con buff "Energizado": 1 = +10% daño +5% crítico; 2 = +25% +5% +1 PA máx; 3 = +40% +10% +2 PA máx.
// Manifestación Arcana usa el prefab exportado y consume todos los Residuos Energéticos.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class CanalizadorSim
  {
    public const string Energia = "Energia";
    public const string Residuo = "Residuo Energetico";

    public static int E(SimUnidad u) { return (int)u.Contador(Energia); }

    /// <summary>ClaseCanalizador.CambiarEnergia.</summary>
    public static void CambiarEnergia(SimUnidad u, int n)
    {
      int e = Math.Max(0, Math.Min(3, E(u) + n));
      u.Contadores[Energia] = e;
      u.RemoverBuff("Energizado");
      if (e == 1) u.AplicarBuff(new SimBuff { Nombre = "Energizado" }.Con(Stat.DanioPct, 10).Con(Stat.CritDado, 1));
      else if (e == 2) u.AplicarBuff(new SimBuff { Nombre = "Energizado" }.Con(Stat.DanioPct, 25).Con(Stat.CritDado, 1).Con(Stat.APMax, 1));
      else if (e == 3) u.AplicarBuff(new SimBuff { Nombre = "Energizado" }.Con(Stat.DanioPct, 40).Con(Stat.CritDado, 2).Con(Stat.APMax, 2));
    }

    /// <summary>Casillas libres alrededor (8) del canalizador.</summary>
    public static List<(int, int)> LibresAlrededor(SimBatalla b, SimUnidad u)
    {
      var r = new List<(int, int)>();
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          if (dx == 0 && dy == 0) continue;
          int x = u.PosX + dx, y = u.PosY + dy;
          if (x < 1 || x > 3 || y < 1 || y > 5 || b.En(u.Lado, x, y) != null) continue;
          r.Add((x, y));
        }

      return r;
    }

    /// <summary>ResiduoEnergetico: favorable, 1 uso, 2 turnos. +1 Ataque, +3 daño arcano (+1 nv2) 2 turnos (3 en 4a), +1 PA (+1 nv3); luego 1d8 arcano (al Canalizador lo cura).</summary>
    public static void PonerResiduo(SimBatalla b, SimUnidad creador, int lado, int x, int y, int nivel)
    {
      if (b.TrampaEn(lado, x, y, Residuo) != null) return;
      b.ColocarTrampa(new SimTrampa
      {
        Nombre = Residuo, Lado = lado, X = x, Y = y, Creador = creador, Usos = 1, Duracion = 2, SoloRivales = false, Favorable = true,
        Efecto = u =>
        {
          u.RemoverBuff("Residuo Energético");
          u.AplicarBuff(new SimBuff { Nombre = "Residuo Energético", Duracion = 2 + (nivel == 4 ? 1 : 0) }
            .Con(Stat.BonusArcano, 3 + (nivel > 1 ? 1 : 0)).Con(Stat.Ataque, 1));
          u.CambiarAP(1 + (nivel > 2 ? 1 : 0));
          int d = b.Rng.Rango(1, 9);
          if (u.Habilidades.Any(h => h is ClaseCanalizadorSim)) b.Curar(u, d, true, creador);
          else b.RecibirDanio(u, d, 8, false, creador, null, ignoraArmadura: true);
        }
      });
    }

    public static void ResiduoAlAzar(SimBatalla b, SimUnidad u, int nivel)
    {
      var libres = LibresAlrededor(b, u);
      if (libres.Count == 0) return;
      var c = libres[b.Rng.Rango(0, libres.Count)];
      PonerResiduo(b, u, u.Lado, c.Item1, c.Item2, nivel);
    }

    /// <summary>Casilla.targetEspecial: 3 dos casillas (y+1), 4 tres casillas (y±1), 8 T horizontal, 9 pirámide invertida. x-1 = más atrás.</summary>
    public static List<SimUnidad> Forma(SimBatalla b, SimUnidad t, int forma)
    {
      var celdas = new List<(int, int)> { (t.PosX, t.PosY) };
      int x = t.PosX, y = t.PosY;
      switch (forma)
      {
        case 3: celdas.Add((x, y + 1)); break;
        case 4: celdas.Add((x, y + 1)); celdas.Add((x, y - 1)); break;
        case 8: celdas.AddRange(new[] { (x - 1, y), (x - 2, y), (x - 2, y + 1), (x - 2, y - 1) }); break;
        case 9:
          for (int dy = -1; dy <= 1; dy++) celdas.Add((x - 1, y + dy));
          for (int dy = -2; dy <= 2; dy++) celdas.Add((x - 2, y + dy));
          break;
      }

      var r = new List<SimUnidad>();
      foreach (var c in celdas)
      {
        SimUnidad u = b.En(t.Lado, c.Item1, c.Item2);
        if (u != null && u.Viva && !r.Contains(u)) r.Add(u);
      }

      return r;
    }
  }

  /// <summary>Hoja de Energía: 3 PA + 1 Valentía, cd 3, melee alcance 2, zona de 2 casillas verticales (3 en 4a). 2d6 + Fuerza verdadero (+2 tras % nv2), +3 ataque (+1 nv3). TS Fortaleza 12 -> Sangrado 2 y Resistencias Reducidas 3 (+1 y +2 en 4b).</summary>
  [ModeloDe("HojaDeEnergia", Hash = "5cefa30ec811")]
  public sealed class HojaDeEnergiaSim : AtaqueHeroe
  {
    public HojaDeEnergiaSim()
    {
      CostoAP = 3; CostoPM = 1; Esforzable = 1; CooldownMax = 3; EsMelee = true; Alcance = 2; Ancho = 1; Bonus = 3; Dados = 2; Caras = 6; TipoDanio = 10; Atr = Stat.Fuerza; OrigenMagico = true;
    }

    int FormaZona => Nivel == 4 ? 4 : 3;
    double TrasPct => Nivel > 1 ? 2 : 0;

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo) { return CanalizadorSim.Forma(b, objetivo, FormaZona); }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = 0;
      foreach (SimUnidad a in Afectados(b, t)) v += ValorAtaque(b, a, Bonus, CritHab, 0, TrasPct) + (a.Sangrado > -1 ? 1.5 : 0);
      return v - 1.5;   // cuesta Valentía
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Atacar(b, t, tirada, Bonus, CritHab, 0, TrasPct);
      if (r < 1 || !t.Viva) return;
      if (!b.TiradaSalvacion(t, 1, 12)) return;
      b.AplicarEstado(t, EstadoSim.Sangrado, 2 + (Nivel == 5 ? 1 : 0), Duenio);
      b.AplicarEstado(t, EstadoSim.ResistenciasReducidas, 3 + (Nivel == 5 ? 2 : 0), Duenio);
    }
  }

  /// <summary>Descarga Arcana: 3 PA, alcance 4 (±1 fila), 1d10 + 1 + Poder arcano, +1 ataque. La usa también la reacción de Escudo Energético.</summary>
  [ModeloDe("DescargaArcana", Hash = "a0a555e0c873")]
  public sealed class DescargaArcanaSim : AtaqueHeroe
  {
    public DescargaArcanaSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = false; Alcance = 4; Ancho = 1; Bonus = 1; Dados = 1; Caras = 10; TipoDanio = 8; Atr = Stat.Poder; OrigenMagico = true;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 1); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 1); }

    /// <summary>Contraataque de ReaccionEscudoEnergetico (con chequeo de Resistencia Mágica).</summary>
    public void Contraataque(SimBatalla b, SimUnidad t, int tirada)
    {
      if (t == null || !t.Viva || b.ResisteMagia(this, t)) return;
      AplicarEfectos(b, t, tirada);
    }
  }

  /// <summary>Descarga de Poder: 4 PA (3 4a), cd 4 (3 4b), misma fila a cualquier distancia, T horizontal. 3d6 + Poder (+3, y +2 tras % desde nv2) arcano; TS Reflejos 13 (14 nv3) para mitad.</summary>
  [ModeloDe("DescargaDePoder", Hash = "34ad0e101f4e")]
  public sealed class DescargaDePoderSim : SimHabilidad
  {
    public DescargaDePoderSim()
    {
      CostoAP = 4; Esforzable = 2; CooldownMax = 4; EsMelee = false; Alcance = 6; Ancho = 0; OrigenMagico = true;
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo) { return CanalizadorSim.Forma(b, objetivo, 8); }

    int Cd => 13 + (Nivel > 2 ? 1 : 0);

    double Medio()
    {
      double d = 3 * 3.5 + (Nivel > 1 ? 3 : 0) + Duenio.Get(Stat.Poder);
      return d * (1 + Duenio.Get(Stat.DanioPct) / 100.0) + (Nivel > 1 ? 2 : 0);
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = 0;
      foreach (SimUnidad a in Afectados(b, t))
      {
        double pFalla = Math.Max(0.05, Math.Min(0.95, (Cd - 1 - a.AtributoTS(2)) / 20.0));
        double esperado = DanioMitigadoEstimado(a, Medio(), 8, false, 0) * (pFalla + (1 - pFalla) * 0.5);
        double rm = 1 - Math.Max(0, Math.Min(100, a.Get(Stat.ResMagicaPct))) / 100.0;
        v += PuntajeDanio(a, esperado * rm, a.HP <= esperado ? 0.4 : 0);
      }

      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = b.TirarDanio(Duenio, 3, 6) + (Nivel > 1 ? 3 : 0) + Duenio.Get(Stat.Poder);
      d = d / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      if (Nivel > 1) d += 2;
      if (!b.TiradaSalvacion(t, 2, Cd)) d *= 0.5;
      b.RecibirDanio(t, d, 8, false, Duenio, this);
      t.AplicarDebuffPorAtaquesReiterados(1);
    }
  }

  /// <summary>Descarga Desintegradora: 6 PA + 1 Valentía, cd 5, requiere Energía 2, pirámide invertida en la fila. 3d12 + Poder (+3, +5 tras % nv2) arcano, +5 ataque, +10% crítico.
  /// TS Fortaleza 9 (10 nv3) -> desintegrado (daño verdadero = vida máx). Después: Aturdido (salvo 4a) y -1 Energía (salvo 4b).</summary>
  [ModeloDe("DescargaDesintegradora", Hash = "3248c3a99ea1")]
  public sealed class DescargaDesintegradoraSim : AtaqueHeroe
  {
    public DescargaDesintegradoraSim()
    {
      CostoAP = 6; CostoPM = 1; Esforzable = 3; CooldownMax = 5; EsMelee = false; Alcance = 6; Ancho = 0; Bonus = 5; Dados = 3; Caras = 12; TipoDanio = 8; CritHab = 2; Atr = Stat.Poder; OrigenMagico = true;
    }

    const int Requiere = 2;   // requiereRecurso, en todos los niveles (lo exige BotonHabilidad)
    int Plano => Nivel > 1 ? 3 : 0;
    double TrasPct => Nivel > 1 ? 5 : 0;
    int Cd => 9 + (Nivel > 2 ? 1 : 0);

    public override bool Disponible(SimBatalla b) { return CanalizadorSim.E(Duenio) >= Requiere && base.Disponible(b); }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo) { return CanalizadorSim.Forma(b, objetivo, 9); }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = 0;
      foreach (SimUnidad a in Afectados(b, t))
      {
        v += ValorAtaque(b, a, Bonus, CritHab, Plano, TrasPct, Plano);
        double pDesint = Math.Max(0.05, Math.Min(0.95, (Cd - 1 - a.AtributoTS(1)) / 20.0)) * 0.6;
        v += pDesint * (a.HP * 0.5 + 5);
      }

      if (Nivel != 4) v -= 6;      // queda aturdido
      if (Nivel != 5) v -= 3;      // pierde energía
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      // el crítico suma danioExtra (3) al % de daño, como en el juego
      int r = Atacar(b, t, tirada, Bonus, CritHab, Plano, TrasPct, Plano);
      if (r < 1 || !t.Viva) return;
      if (b.TiradaSalvacion(t, 1, Cd)) b.RecibirDanio(t, t.HPMax, 10, false, Duenio, this);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      base.Resolver(b, objetivo, tirada);
      if (Nivel != 4) Duenio.Aturdido += 1;
      if (Nivel != 5) CanalizadorSim.CambiarEnergia(Duenio, -1);
    }
  }

  /// <summary>Acumulación Inestable: 1 PA, cd 4 (3 nv2), empieza la batalla en recarga (salvo 4a). +1 Energía, +5 daño arcano (+2 nv3) 1 turno, 1d6 arcano a sí mismo (salvo 4b).</summary>
  [ModeloDe("AcumulacionInestable", Hash = "af09f2d61abf")]
  public sealed class AcumulacionInestableSim : SimHabilidad
  {
    public AcumulacionInestableSim()
    {
      CostoAP = 1; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override void AlEmpezarBatalla()
    {
      if (Nivel != 4) CooldownActual = CooldownMax;
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int e = CanalizadorSim.E(Duenio);
      if (e >= 3) return 0;
      double v = 6 - e * 1.5;
      if (Nivel != 5 && Duenio.HP < 10) v -= 5;
      return v;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.RemoverBuff("Acumulacion Inestable");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Acumulacion Inestable", Duracion = 1 }.Con(Stat.BonusArcano, 5 + (Nivel > 2 ? 2 : 0)));
      CanalizadorSim.CambiarEnergia(Duenio, 1);
      if (Nivel != 5) b.RecibirDanio(Duenio, b.Rng.Rango(1, 7), 8, false, null, this);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Acumular Energía: 3 PA, termina el turno. Acumulando 2 turnos (+1 TS Mental, +1 más con Acumulación Protegida nv3; barrera 1 + Poder + 3 x Energía con la pasiva). Al empezar su turno: +1 Energía. Si recibe daño, TS Mental 10 + daño/3 o se corta.</summary>
  [ModeloDe("AcumularEnergia", Hash = "2a2e0db9e421")]
  public sealed class AcumularEnergiaSim : SimHabilidad
  {
    public AcumularEnergiaSim()
    {
      CostoAP = 3; EsMelee = false; EsHostil = false; EsIntrinseca = true;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int e = CanalizadorSim.E(Duenio);
      if (e >= 3 || Duenio.TieneBuff("Acumulando")) return 0;
      // sacrifica el resto del turno: conviene al principio o si no hay nada mejor
      double v = 5 - e * 1.2 - Math.Max(0, Duenio.AP - CostoAP) * 1.5;
      if (b.Ronda <= 1) v += 2;
      return v;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      int n = (int)Duenio.Datos.S("PASIVA_AcumulacionProtegida");
      var buff = new SimBuff { Nombre = "Acumulando", Duracion = 2 }.Con(Stat.TSMental, 1 + (n > 2 ? 1 : 0));
      if (n > 0)
      {
        buff.Barrera = (int)(1 + Duenio.Get(Stat.Poder) + 3 * CanalizadorSim.E(Duenio)) + (n > 1 ? 2 : 0) + (n == 4 ? 4 : 0);
        if (n == 5) buff.Con(Stat.APMax, 1);
      }

      Duenio.RemoverBuff("Acumulando");
      Duenio.AplicarBuff(buff);
      Duenio.AP = 0;   // BattleManager.TerminarTurno
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Escudo Energético: 2 PA. Barrera 8 (12 nv2) + 10 x Energía, 2 turnos. Reacción (2 usos, 3 en 4b): si un ataque a distancia lo falla, contraataca con Descarga Arcana (d20, +1 nv3) y deja un Residuo. Se pierde al recibir daño (salvo 4a).</summary>
  [ModeloDe("EscudoEnergetico", Hash = "4d5d47e7c12c")]
  [ModeloDe("ReaccionEscudoEnergetico", Hash = "d2a35629484c")]
  public sealed class EscudoEnergeticoSim : SimHabilidad
  {
    int usosReaccion;

    public EscudoEnergeticoSim()
    {
      CostoAP = 2; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      if (Duenio.TieneBuff("Escudo Energético")) return 0;
      double barrera = (Nivel > 1 ? 12 : 8) + 10 * CanalizadorSim.E(Duenio);
      int amenazas = b.Rivales(Duenio).Count();
      double herido = 1 - Duenio.HP / Math.Max(1, Duenio.HPMax);
      return Math.Min(barrera, 12) * (0.25 + herido * 0.6) + (amenazas >= 3 ? 1 : 0);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.RemoverBuff("Escudo Energético");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Escudo Energético", Duracion = 2, Barrera = (Nivel > 1 ? 12 : 8) + 10 * CanalizadorSim.E(Duenio) });
      usosReaccion = 2 + (Nivel == 5 ? 1 : 0);
    }

    public override void AlSerFalladoDistancia(SimBatalla b, SimUnidad atacante)
    {
      if (usosReaccion <= 0 || atacante == null || !atacante.Viva) return;
      atacante.AP = 0;
      var descarga = Duenio.Habilidades.OfType<DescargaArcanaSim>().FirstOrDefault();
      if (descarga != null) descarga.Contraataque(b, atacante, b.D20(Duenio) + (Nivel > 2 ? 1 : 0));
      CanalizadorSim.ResiduoAlAzar(b, Duenio, Nivel);
      usosReaccion--;
    }

    public override void AlRecibirDanio(SimUnidad causante, int danio, int tipo)
    {
      if (Nivel != 4) usosReaccion = 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Instatransporte: 1 PA + 1 Valentía, cd 5 (4 nv2). Evasión 1 (2 en 4b), se teletransporta cerca (alrededor 3) y deja Residuos en las casillas de al lado (8 en 4a), también bajo aliados.</summary>
  [ModeloDe("Instatransporte", Hash = "abe6058dca13")]
  public sealed class InstatransporteSim : SimHabilidad
  {
    public InstatransporteSim()
    {
      CostoAP = 1; CostoPM = 1; CooldownMax = 5; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      CooldownMax = 5 - (Nivel > 1 ? 1 : 0);
    }

    public override bool RequiereObjetivo => false;

    IEnumerable<(int, int)> Adyacentes(int x, int y)
    {
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          if (dx == 0 && dy == 0) continue;
          if (Nivel != 4 && dx != 0 && dy != 0) continue;
          int ax = x + dx, ay = y + dy;
          if (ax < 1 || ax > 3 || ay < 1 || ay > 5) continue;
          yield return (ax, ay);
        }
    }

    (int, int, double)? Mejor(SimBatalla b)
    {
      (int, int, double)? mejor = null;
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
        {
          int dx = Math.Abs(x - Duenio.PosX), dy = Math.Abs(y - Duenio.PosY);
          bool alcance = (dx <= 1 && dy <= 1) || (dx + dy == 2 && (dx == 0 || dy == 0));
          if (!alcance || (b.En(Duenio.Lado, x, y) != null && !(x == Duenio.PosX && y == Duenio.PosY))) continue;
          double v = 0;
          foreach (var c in Adyacentes(x, y))
          {
            SimUnidad a = b.En(Duenio.Lado, c.Item1, c.Item2);
            if (a != null && a != Duenio && a.Viva && a.HP > 10) v += 2;   // +PA y +daño arcano para el aliado
          }

          v += (3 - x) * (Duenio.HP < Duenio.HPMax * 0.4 ? 2 : 0.3);   // alejarse si está herido
          if (mejor == null || v > mejor.Value.Item3) mejor = (x, y, v);
        }

      return mejor;
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      var m = Mejor(b);
      return m == null ? 0 : m.Value.Item3 - 2.5;   // cuesta Valentía
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      var m = Mejor(b);
      if (m == null) return;
      Duenio.Evasion = 1 + (Nivel == 5 ? 1 : 0);
      b.Trampas.RemoveAll(t => t.Lado == Duenio.Lado && t.X == m.Value.Item1 && t.Y == m.Value.Item2);
      b.Mover(Duenio, m.Value.Item1, m.Value.Item2);
      foreach (var c in Adyacentes(m.Value.Item1, m.Value.Item2).ToList())
        CanalizadorSim.PonerResiduo(b, Duenio, Duenio.Lado, c.Item1, c.Item2, Nivel);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>
  /// Sifón Arcano: 3 PA + 1 Valentía, cd 5, cualquier enemigo. TS Mental 12 + Poder -> al terminar cada turno del objetivo (3 veces, 4 en 4b):
  /// (1d10 + 4, +1 nv2) x (1 + Residuos en el campo) arcano; si lo mata: Energía Absorbida (+10% daño, +1 PA máx) y +1 Energía.
  /// </summary>
  [ModeloDe("SifonArcano", Hash = "ec090d6cf2a4")]
  [ModeloDe("ReaccionSifonArcano", Hash = "7e8161a1f912")]
  public sealed class SifonArcanoSim : SimHabilidad
  {
    public SifonArcanoSim()
    {
      CostoAP = 3; CostoPM = 1; Esforzable = 1; CooldownMax = 5; EsMelee = false; OrigenMagico = true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return ObjetivosHostiles(b, 99, 99); }

    int Cd => 12 + (int)Math.Round(Duenio.Get(Stat.Poder));
    int Pulsos => 3 + (Nivel == 5 ? 1 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      if (t.TieneBuff("Sifón Arcano")) return 0;
      double pFalla = Math.Max(0.05, Math.Min(0.95, (Cd - 1 - t.AtributoTS(3)) / 20.0));
      int residuos = b.Trampas.Count(x => x.Nombre == CanalizadorSim.Residuo);
      double porPulso = DanioMitigadoEstimado(t, (5.5 + (Nivel > 1 ? 5 : 4)) * (1 + residuos), 8, false, 0);
      return pFalla * Math.Min(t.HP, porPulso * Pulsos) * 0.8 - 2;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, Cd)) return;
      SimUnidad can = Duenio;
      int nivel = Nivel;
      var buff = new SimBuff { Nombre = "Sifón Arcano", EsDebuff = true, Origen = can, Nivel = Pulsos };
      buff.AlTerminarTurno = u =>
      {
        if (buff.Nivel <= 0 || !can.Viva) { u.RemoverBuff(buff); return; }
        buff.Nivel--;
        int residuos = b.Trampas.Count(x => x.Nombre == CanalizadorSim.Residuo);
        double d = (b.TirarDanio(can, 1, 10) + (nivel > 1 ? 5 : 4)) * (1 + residuos);
        b.RecibirDanio(u, d, 8, false, can, this);
        if (!u.Viva)
        {
          can.AplicarBuff(new SimBuff { Nombre = "Energía Absorbida", Stackeable = true }.Con(Stat.DanioPct, 10).Con(Stat.APMax, 1));
          CanalizadorSim.CambiarEnergia(can, 1);
        }
        else if (buff.Nivel <= 0) u.RemoverBuff(buff);
      };
      t.AplicarBuff(buff);
    }
  }

  /// <summary>Pasivas de ítems del Canalizador que suman stats fijos en Awake (ya vienen en el export).</summary>
  [ModeloDe("NucleoInestable", Hash = "fc996a09b910")]
  [ModeloDe("SobrecargaControlada", Hash = "d3c95a3d5f51")]
  [ModeloDe("DisipacionArcana", Hash = "10b03d0ce025")]
  [ModeloDe("VorticeArcano", Hash = "6ff2594c67a8")]
  public sealed class PasivaItemCanalizadorSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>
  /// ClaseCanalizador: Energía inicial = TierEnergia exportado (p. ej. Vórtice Arcano); el export trae el buff Energizado ya sumado en los stats y se
  /// descuenta para manejarlo como buff. Acumulando: +1 Energía al empezar su turno; TS Mental 10 + daño/3 al recibir daño o se corta.
  /// Exceso de Poder: +5% crítico (+5% más en 4b) al empezar la batalla; al hacer crítico, 1d4 arcano a sí mismo (-1 nv2, -1 nv3) y un Residuo (dos en 4a).
  /// </summary>
  [PasivaDeClase(5, Script = "ClaseCanalizador", Hash = "c88cb9a0dbad")]
  public sealed class ClaseCanalizadorSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int Exceso => (int)Duenio.Datos.S("PASIVA_ExcesoDePoder");

    public override void AlEmpezarBatalla()
    {
      int e = (int)Duenio.Datos.S("TierEnergia");
      if (e > 0)
      {
        // quita el Energizado que ya viene en los stats exportados
        if (e == 1) { Duenio.Sumar(Stat.DanioPct, -10); Duenio.Sumar(Stat.CritDado, -1); }
        else if (e == 2) { Duenio.Sumar(Stat.DanioPct, -25); Duenio.Sumar(Stat.CritDado, -1); Duenio.Sumar(Stat.APMax, -1); }
        else if (e >= 3) { Duenio.Sumar(Stat.DanioPct, -40); Duenio.Sumar(Stat.CritDado, -2); Duenio.Sumar(Stat.APMax, -2); }
      }

      Duenio.Contadores[CanalizadorSim.Energia] = 0;
      CanalizadorSim.CambiarEnergia(Duenio, Math.Min(3, e));
      if (Exceso > 0) Duenio.Sumar(Stat.CritDado, Exceso == 5 ? 2 : 1);
    }

    public override void AlIniciarTurnoDuenio()
    {
      if (!Duenio.TieneBuff("Acumulando")) return;
      CanalizadorSim.CambiarEnergia(Duenio, 1);
      Duenio.RemoverBuff("Acumulando");
    }

    public override void AlRecibirDanio(SimUnidad causante, int danio, int tipo)
    {
      if (danio > 0 && Duenio.TieneBuff("Acumulando") && Batalla.TiradaSalvacion(Duenio, 3, 10 + danio / 3.0))
        Duenio.RemoverBuff("Acumulando");
    }

    public override void AlHacerDanio(SimUnidad victima, int danio, int tipo, SimHabilidad hab)
    {
      if (Exceso <= 0 || !Batalla.GolpeCriticoActual || victima.Lado == Duenio.Lado) return;
      int d = Batalla.Rng.Rango(1, 5) - (Exceso > 1 ? 1 : 0) - (Exceso > 2 ? 1 : 0);
      if (d > 0) Batalla.RecibirDanio(Duenio, d, 8, false, Duenio, null);
      CanalizadorSim.ResiduoAlAzar(Batalla, Duenio, Exceso);
      if (Exceso == 4) CanalizadorSim.ResiduoAlAzar(Batalla, Duenio, Exceso);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
