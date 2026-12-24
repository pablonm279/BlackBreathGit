// Simulador de balance - El Aliento Negro
// Acechador (IDClase 4). NIVEL de habilidad: 1-3, 4 = 4a, 5 = 4b.
// Escondido: 1 se va al recibir daño o al usar algo hostil no discreto; 2 no se va al recibir daño.
// "Al Acecho" (+2 Ataque, +20% crítico; su +15% daño crítico no hace nada en el juego) dura mientras está escondido y alcanza a la
// habilidad que lo revela (el juego lo quita 1,2 s después).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class AcechadorSim
  {
    public static int Maestria(SimUnidad u, string pasiva) { return (int)u.Datos.S(pasiva); }

    /// <summary>Unidad.ChequearEstaAislado(2): ninguna unidad en las 8 casillas de alrededor.</summary>
    public static bool Aislado(SimBatalla b, SimUnidad t)
    {
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          if (dx == 0 && dy == 0) continue;
          SimUnidad o = b.En(t.Lado, t.PosX + dx, t.PosY + dy);
          if (o != null && o.Viva) return false;
        }

      return true;
    }

    /// <summary>Unidad.GanarEscondido (sin bajar un escondido mayor).</summary>
    public static void GanarEscondido(SimUnidad u, int n)
    {
      u.Escondido = n;
    }
  }

  /// <summary>Base de los ataques del Acechador: suma Al Acecho si ataca escondido.</summary>
  public abstract class AtaqueAcechador : AtaqueHeroe
  {
    bool enUso;
    protected int DanioExtra;
    protected int PctCritMaestria;

    protected override void Contra(SimUnidad t, ref double bonus, ref double crit, ref double pctCrit)
    {
      if (Duenio.Escondido > 0 || (enUso && DesdeSigilo))
      {
        bonus += 2;
        crit += 4;
      }

      pctCrit += PctCritMaestria;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      enUso = true;
      bool acecho = Duenio.Escondido > 0 || DesdeSigilo;
      if (acecho) Duenio.Sumar(Stat.CritDanioPct, 15);   // Al Acecho: +15% daño crítico
      try { base.Resolver(b, objetivo, tirada); }
      finally
      {
        enUso = false;
        if (acecho) Duenio.Sumar(Stat.CritDanioPct, -15);
      }
    }

    /// <summary>Maestría con Espada Corta (ChequearMaestria en Start, no llega al export).</summary>
    protected void MaestriaEspada()
    {
      switch (AcechadorSim.Maestria(Duenio, "PASIVA_MaestriaConEspadacorta"))
      {
        case 1: Bonus = 1; DanioExtra += 2; break;
        case 2: Bonus = 1; DanioExtra += 2; CritHab = 1; break;
        case 3: Bonus = 1; DanioExtra += 2; CritHab = 1; PctCritMaestria = 10; break;
        case 4: Bonus = 1; DanioExtra += 4; CritHab = 2; PctCritMaestria = 10; break;
        case 5: Bonus = 2; DanioExtra += 4; CritHab = 1; PctCritMaestria = 10; break;
      }
    }

    /// <summary>Maestría con Ballesta de Mano.</summary>
    protected void MaestriaBallesta()
    {
      int n = AcechadorSim.Maestria(Duenio, "PASIVA_MaestriaConBallestaMano");
      if (n <= 0) return;
      Bonus = 1;
      DanioExtra += 2;
      if (n > 1) CritHab = 1;
      if (n > 2) CostoAP -= 1;
      if (n == 4) Alcance += 1;
      if (n == 5) { CooldownMax -= 1; CooldownActual = 0; }
    }
  }

  /// <summary>Corte de Espada Corta: 3 PA, melee, 1d6 + 2 + Fuerza, +1 ataque. Maestría con Espada Corta.</summary>
  [ModeloDe("AtaqueEspadaCorta", Hash = "5c2575949f2a")]
  public sealed class AtaqueEspadaCortaSim : AtaqueAcechador
  {
    public AtaqueEspadaCortaSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = true; Bonus = 1; Dados = 1; Caras = 6; TipoDanio = 2; Atr = Stat.Fuerza;
    }

    public override void Configurar()
    {
      base.Configurar();
      Bonus = 1; CritHab = 0; DanioExtra = 0;
      MaestriaEspada();
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 2 + DanioExtra); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 2 + DanioExtra); }
  }

  /// <summary>Tiro Ballesta de Mano: 2 PA, cd 2, alcance 3 (±1 fila), 1d10 + Agilidad. Maestría con Ballesta.</summary>
  [ModeloDe("TiroBallestaDeMano", Hash = "fa725f396ae0")]
  public sealed class TiroBallestaDeManoSim : AtaqueAcechador
  {
    public TiroBallestaDeManoSim()
    {
      CostoAP = 2; Esforzable = 1; CooldownMax = 2; EsMelee = false; Alcance = 3; Ancho = 1; Dados = 1; Caras = 10; TipoDanio = 2; Atr = Stat.Agilidad;
    }

    public override void Configurar()
    {
      base.Configurar();
      CostoAP = 2; CooldownMax = 2; Alcance = 3; Bonus = 0; CritHab = 0; DanioExtra = 0;
      MaestriaBallesta();
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, DanioExtra); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, DanioExtra); }
  }

  /// <summary>Disparo Envenenado: 3 PA, cd 5 (4 nv5), alcance 3, 3d4 + Agilidad; TS Fortaleza CD 12 (13 nv3) -> Veneno 2 (+1 nv2, +2 4a). Maestría con Ballesta.</summary>
  [ModeloDe("DisparoEnvenenado", Hash = "c8dc4ec3b301")]
  public sealed class DisparoEnvenenadoSim : AtaqueAcechador
  {
    public DisparoEnvenenadoSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 5; EsMelee = false; Alcance = 3; Ancho = 1; Dados = 3; Caras = 4; TipoDanio = 2; Atr = Stat.Agilidad;
    }

    public override void Configurar()
    {
      base.Configurar();
      CostoAP = 3; CooldownMax = 5 - (Nivel == 5 ? 1 : 0); Alcance = 3; CritHab = 0; DanioExtra = 0;
      MaestriaBallesta();
    }

    int Stacks => 2 + (Nivel > 1 ? 1 : 0) + (Nivel == 4 ? 2 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = ValorAtaque(b, t, Bonus, CritHab, DanioExtra);
      if (t.Veneno > -1 && !t.TieneTag("Nomuerto") && !t.TieneTag("Etereo")) v += Stacks * 1.5;
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Atacar(b, t, tirada, Bonus, CritHab, DanioExtra);
      if (r < 1 || !t.Viva) return;
      if (b.TiradaSalvacion(t, 1, 12 + (Nivel > 2 ? 1 : 0))) b.AplicarEstado(t, EstadoSim.Veneno, Stacks, Duenio);
    }
  }

  /// <summary>Corte Incapacitante: 3 PA, cd 5, melee, 2d6 + 3 + Fuerza, +1 ataque (+1 nv2); TS Reflejos CD 7 (8 nv3) + Agilidad -> Sangrado 4/5/6 e Inmóvil 2 (3 nv5).</summary>
  [ModeloDe("CorteIncapacitante", Hash = "1bfecedb6070")]
  public sealed class CorteIncapacitanteSim : AtaqueAcechador
  {
    public CorteIncapacitanteSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 5; EsMelee = true; Dados = 2; Caras = 6; TipoDanio = 2; Atr = Stat.Fuerza;
    }

    public override void Configurar()
    {
      base.Configurar();
      Bonus = 1 + (Nivel > 1 ? 1 : 0); CritHab = 0; DanioExtra = 0;
      MaestriaEspada();   // como en el juego, la maestría pisa el bonus de ataque
    }

    int Cd => (Nivel > 2 ? 8 : 7) + (int)Duenio.Get(Stat.Agilidad);
    int Sangrado => Nivel == 4 ? 6 : Nivel > 2 ? 5 : 4;

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = ValorAtaque(b, t, Bonus, CritHab, 3 + DanioExtra);
      if (t.Sangrado > -1) v += Sangrado * 0.8;
      if (t.Inmovil >= 0 && t.Inmovil < 1 && !t.EsInmovilNativo) v += 2;
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Atacar(b, t, tirada, Bonus, CritHab, 3 + DanioExtra);
      if (r < 1 || !t.Viva) return;
      if (!b.TiradaSalvacion(t, 2, Cd)) return;
      b.AplicarEstado(t, EstadoSim.Sangrado, Sangrado, Duenio);
      if (t.Inmovil >= 0) b.AplicarEstado(t, EstadoSim.Inmovil, Nivel == 5 ? 3 : 2, Duenio);
    }
  }

  /// <summary>
  /// Asesinar: 3 PA, cd 4, requiere estar escondido, alcance 4 en la misma fila. 2d8 + 2 + Agilidad (+2 nv2, +3 nv5), +2 contra Humanoides;
  /// objetivo aislado: +2 ataque (+1 nv3) y daño doble. Si mata: Escondido 1, cooldown 1 (+2 Valentía 4a).
  /// </summary>
  [ModeloDe("Asesinar", Hash = "1a9f36c6a0fd")]
  public sealed class AsesinarSim : AtaqueAcechador
  {
    public AsesinarSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 4; EsMelee = false; Alcance = 4; Ancho = 0; Dados = 2; Caras = 8; TipoDanio = 1; Atr = Stat.Agilidad;
    }

    public override void Configurar()
    {
      base.Configurar();
      Bonus = 0; CritHab = 0;
      DanioExtra = (Nivel > 1 ? 2 : 0) + (Nivel == 5 ? 3 : 0);
    }

    public override bool Disponible(SimBatalla b) { return Duenio.Escondido > 0 && base.Disponible(b); }

    void Calcular(SimBatalla b, SimUnidad t, out double bonus, out double plano, out double mult)
    {
      bonus = Bonus;
      plano = 2 + DanioExtra;
      mult = 1;
      if (AcechadorSim.Aislado(b, t)) { bonus += 2 + (Nivel > 2 ? 1 : 0); mult = 2; }
    }

    // El +2 a Humanoides y el doble por aislado van después del % de daño: se modelan como plano tras %.
    public override double Valor(SimBatalla b, SimUnidad t)
    {
      Calcular(b, t, out double bonus, out double plano, out double mult);
      double hum = t.TieneTag("Humanoide") ? 2 : 0;
      if (mult > 1)
      {
        // daño doble: sumar el medio del golpe como plano extra aproximado
        double medio = Dados * (Caras + 1) / 2.0 + plano + Atributo();
        return ValorAtaque(b, t, bonus, CritHab, plano, medio * (1 + Duenio.Get(Stat.DanioPct) / 100.0) + hum * 2);
      }

      return ValorAtaque(b, t, bonus, CritHab, plano, hum);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      Calcular(b, t, out double bonus, out double plano, out double mult);
      double bon = bonus, crit = CritHab, pctCrit = 0;
      Contra(t, ref bon, ref crit, ref pctCrit);
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Atributo(), bon, Duenio.Get(Stat.CritDado) + crit, PifiaExtra);
      if (r == -1) Duenio.AP = 0;
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, EsMelee);
        t.AplicarDebuffPorAtaquesReiterados(1);
        return;
      }

      double d = b.TirarDanio(Duenio, Dados, Caras) + plano + Atributo();
      d = d / 100.0 * (100 + Duenio.Get(Stat.DanioPct));   // el juego no suma daño crítico extra en Asesinar
      if (r == 1) d -= d / 2;
      if (t.TieneTag("Humanoide")) d += 2;
      d *= mult;
      b.RecibirDanio(t, d, TipoDanio, r == 3, Duenio, this);
      t.AplicarDebuffPorAtaquesReiterados(1);

      if (!t.Viva)
      {
        AcechadorSim.GanarEscondido(Duenio, 1);
        CooldownPendiente = 1;
        if (Nivel == 4) b.SumarValentia(Duenio, 2);
      }
    }

    int CooldownPendiente = -1;

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      CooldownPendiente = -1;
      base.Resolver(b, objetivo, tirada);
      if (CooldownPendiente >= 0) CooldownActual = CooldownPendiente;
    }
  }

  /// <summary>Distraer: 1 PA, cd 2, discreta, alcance 5 (±1 fila). TS Mental CD 14 (15 nv2) -> Distraído 2 turnos: -1 PA máx (-2 nv3, -3 4a), -2 Defensa (-3 4a). Si el objetivo está aislado, se esconde (Escondido 2 en 4b).</summary>
  [ModeloDe("Distraer", Hash = "81e510cd8ee3")]
  public sealed class DistraerSim : SimHabilidad
  {
    public DistraerSim()
    {
      CostoAP = 1; CooldownMax = 2; EsMelee = false; Alcance = 5; Ancho = 1; EsDiscreta = true;
    }

    public override void Configurar()
    {
      base.Configurar();
      EsDiscreta = true;
    }

    int Cd => 14 + (Nivel > 1 ? 1 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      if (t.TieneBuff("Distraído")) return 0;
      double pFalla = Math.Max(0.05, Math.Min(0.95, (Cd - 1 - t.AtributoTS(3)) / 20.0));
      double ap = Nivel == 4 ? 3 : Nivel > 2 ? 2 : 1;
      double v = pFalla * (ap * 2.5 + 2);
      if (AcechadorSim.Aislado(b, t) && Duenio.Escondido == 0) v += pFalla * 4;
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, Cd)) return;
      int ap = 1 + (Nivel > 2 ? 1 : 0) + (Nivel == 4 ? 1 : 0);
      int def = 2 + (Nivel == 4 ? 1 : 0);
      t.AplicarBuff(new SimBuff { Nombre = "Distraído", EsDebuff = true, Duracion = 2 }.Con(Stat.APMax, -ap).Con(Stat.Defensa, -def));
      if (AcechadorSim.Aislado(b, t)) AcechadorSim.GanarEscondido(Duenio, Nivel == 5 ? 2 : 1);
    }
  }

  /// <summary>Bomba de Humo: 2 PA (1 nv3), cd 5 (4 nv2). Humo 2 turnos (3 4a) en la casilla de un aliado y las 4 de al lado (8 en 4b): esconde y da +2 Ataque, +5% crítico 2 turnos.</summary>
  [ModeloDe("BombaDeHumo", Hash = "d96f4d6cf435")]
  [ModeloDe("TrampaBombaHumo", Hash = "59d8acfb6730")]
  public sealed class BombaDeHumoSim : SimHabilidad
  {
    public BombaDeHumoSim()
    {
      CostoAP = 2; CooldownMax = 5; EsMelee = false; EsHostil = false; Alcance = 4;
    }

    public override void Configurar()
    {
      base.Configurar();
      CostoAP = 2 - (Nivel > 2 ? 1 : 0);
      CooldownMax = 5 - (Nivel > 1 ? 1 : 0);
    }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return ObjetivosAliados(b, 4, true); }

    IEnumerable<(int, int)> Casillas(SimUnidad t)
    {
      yield return (t.PosX, t.PosY);
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          if (dx == 0 && dy == 0) continue;
          if (Nivel != 5 && dx != 0 && dy != 0) continue;
          int x = t.PosX + dx, y = t.PosY + dy;
          if (x < 1 || x > 3 || y < 1 || y > 5) continue;
          yield return (x, y);
        }
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      if (b.Trampas.Any(tr => tr.Nombre == "Bomba de Humo" && tr.Creador == Duenio)) return 0;
      double v = 0;
      foreach (var c in Casillas(t))
      {
        SimUnidad a = b.En(Duenio.Lado, c.Item1, c.Item2);
        if (a == null || !a.Viva || a.Escondido > 0) continue;
        double herido = 1 - a.HP / Math.Max(1, a.HPMax);
        v += 1.5 + herido * 8 + (a.PosX == 3 ? 1 : 0);
      }

      return v >= 5 ? v - 2 : 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int dur = 2 + (Nivel == 4 ? 1 : 0);
      foreach (var c in Casillas(t))
      {
        b.ColocarTrampa(new SimTrampa
        {
          Nombre = "Bomba de Humo", Lado = Duenio.Lado, X = c.Item1, Y = c.Item2, Creador = Duenio, Usos = 30, Duracion = dur, SoloRivales = false, Persistente = true,
          Efecto = u =>
          {
            if (u.Escondido == 0) AcechadorSim.GanarEscondido(u, 1);
            u.RemoverBuff("Escondido Por Humo");
            u.AplicarBuff(new SimBuff { Nombre = "Escondido Por Humo", Duracion = 2 }.Con(Stat.Ataque, 2).Con(Stat.CritDado, 1));
          }
        });
      }
    }
  }

  /// <summary>Arrojar Abrojos: 2 PA, cd 4, discreta, alcance 3 (±2 filas). Abrojos en la casilla vacía elegida y sus 4 diagonales vacías: al pisar, 1d11 (+1 nv2) perforante; TS Reflejos CD 11 (12 nv3) -> daño x2, Sangrado 4 (5 4a), -1 PA (4b).</summary>
  [ModeloDe("ArrojarAbrojos", Hash = "b22166021f8c")]
  [ModeloDe("Abrojo", Hash = "10c610fcc399")]
  public sealed class ArrojarAbrojosSim : SimHabilidad
  {
    public ArrojarAbrojosSim()
    {
      CostoAP = 2; Esforzable = 1; CooldownMax = 4; EsMelee = false; EsHostil = true; EsDiscreta = true;
    }

    public override void Configurar()
    {
      base.Configurar();
      EsDiscreta = true;
    }

    public override bool RequiereObjetivo => false;

    List<(int, int)> Patron(SimBatalla b, int lado, int x, int y)
    {
      var r = new List<(int, int)>();
      foreach (var c in new[] { (x, y), (x + 1, y - 1), (x + 1, y + 1), (x - 1, y - 1), (x - 1, y + 1) })
      {
        if (c.Item1 < 1 || c.Item1 > 3 || c.Item2 < 1 || c.Item2 > 5) continue;
        if (b.En(lado, c.Item1, c.Item2) != null) continue;
        if (b.TrampaEn(lado, c.Item1, c.Item2, "Abrojo") != null) continue;
        r.Add(c);
      }

      return r;
    }

    /// <summary>Elige la casilla con más abrojos en el camino de los enemigos (casillas vacías delante de ellos).</summary>
    (int, int, int)? Mejor(SimBatalla b)
    {
      int otro = Duenio.Lado == 1 ? 2 : 1;
      (int, int, int)? mejor = null;
      double mejorV = 0;
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
        {
          SimBatalla.Distancia(Duenio, otro, x, y, out int vert, out int hor);
          if (Math.Abs(vert) > 2 || hor > 3) continue;
          SimUnidad o = b.En(otro, x, y);
          if (o != null && (!o.Viva || o.Escondido > 0)) continue;
          var pat = Patron(b, otro, x, y);
          double v = 0;
          foreach (var c in pat)
          {
            // vale más si hay un enemigo que avanza detrás (columna menor, misma fila o al lado)
            foreach (SimUnidad e in b.Rivales(Duenio))
              if (!e.EsInmovilNativo && !e.InmuneTrampas && e.PosX < c.Item1 && Math.Abs(e.PosY - c.Item2) <= 1) { v += 1; break; }
          }

          if (v > mejorV) { mejorV = v; mejor = (x, y, (int)v); }
        }

      return mejor;
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      var m = Mejor(b);
      if (m == null || m.Value.Item3 < 2) return 0;
      return m.Value.Item3 * 2.0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      var m = Mejor(b);
      if (m == null) return;
      int otro = Duenio.Lado == 1 ? 2 : 1;
      int nivel = Nivel;
      SimUnidad creador = Duenio;
      foreach (var c in Patron(b, otro, m.Value.Item1, m.Value.Item2))
      {
        b.ColocarTrampa(new SimTrampa
        {
          Nombre = "Abrojo", Lado = otro, X = c.Item1, Y = c.Item2, Creador = creador, Usos = 1, Duracion = 10,
          Efecto = u =>
          {
            int dmg = b.Rng.Rango(1, 12) + (nivel > 1 ? 1 : 0);
            if (b.TiradaSalvacion(u, 2, 11 + (nivel > 2 ? 1 : 0)))
            {
              dmg *= 2;
              b.AplicarEstado(u, EstadoSim.Sangrado, 4 + (nivel == 4 ? 1 : 0), creador);
              if (nivel == 5) u.CambiarAP(-1);
            }

            b.RecibirDanio(u, dmg, 2, false, creador, null);
          }
        });
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Hacia las Sombras: 1 PA, cd 7 (6 nv3). Escondido 2, Evasión 2 (3 nv3), quita debuffs y se teletransporta a una casilla propia libre. Termina el turno (salvo 4a).</summary>
  [ModeloDe("HaciaLasSombras", Hash = "deba55d6e353")]
  public sealed class HaciaLasSombrasSim : SimHabilidad
  {
    public HaciaLasSombrasSim()
    {
      CostoAP = 1; CooldownMax = 7; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      CooldownMax = 7 - (Nivel > 2 ? 1 : 0);
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      if (Duenio.Escondido > 0) return 0;
      double frac = Duenio.HP / Math.Max(1, Duenio.HPMax);
      int debuffs = Duenio.Buffs.Count(x => x.EsDebuff);
      double v = 0;
      if (frac < 0.4) v += 10 * (1 - frac);
      v += debuffs * 1.5;
      if (Nivel != 4) v -= Duenio.AP * 0.8;   // pierde el resto del turno
      return v > 3 ? v : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      AcechadorSim.GanarEscondido(Duenio, 2);
      Duenio.Evasion = 2 + (Nivel > 2 ? 1 : 0);
      foreach (SimBuff x in Duenio.Buffs.Where(x => x.EsDebuff).ToList()) Duenio.RemoverBuff(x);

      // la casilla libre más lejos de los enemigos: atrás y en la fila con menos amenazas
      (int, int)? mejor = null;
      double mejorV = double.MinValue;
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
        {
          if (b.En(Duenio.Lado, x, y) != null) continue;
          double v = -x * 2 - b.Rivales(Duenio).Count(e => Math.Abs(e.PosY - y) <= 1);
          if (v > mejorV) { mejorV = v; mejor = (x, y); }
        }

      if (mejor != null) b.Mover(Duenio, mejor.Value.Item1, mejor.Value.Item2);
      if (Nivel != 4) Duenio.AP = 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>
  /// ClaseAcechador: empieza escondido (Al Acecho). Masacre al matar: +2 PA (+1 4b), Masacre +10% daño (+5% nv3) 1 turno y
  /// TS Mental (5, +1 nv2, + Agilidad) de cada enemigo -> Aterrorizado 2 turnos: -2 Ataque, -1 PA máx (-2 4a), -2 TS Mental.
  /// Maestrías: se aplican en cada habilidad. Armadura de Velo (ítem) no está modelada.
  /// </summary>
  [PasivaDeClase(4, Script = "ClaseAcechador", Hash = "f24f6855c3cd")]
  public sealed class ClaseAcechadorSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override void AlEmpezarBatalla()
    {
      AcechadorSim.GanarEscondido(Duenio, 1);
    }

    public override void AlMorirUnidad(SimUnidad muerta, SimUnidad causante)
    {
      if (causante != Duenio || muerta.Lado == Duenio.Lado) return;
      int n = (int)Duenio.Datos.S("PASIVA_Masacre");
      if (n <= 0) return;
      Duenio.CambiarAP(2 + (n == 5 ? 1 : 0));
      Duenio.RemoverBuff("Masacre");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Masacre", Duracion = 1 }.Con(Stat.DanioPct, 10 + (n > 2 ? 5 : 0)));
      int dc = 5 + (n > 1 ? 1 : 0) + (int)Duenio.Get(Stat.Agilidad);
      foreach (SimUnidad e in Batalla.Rivales(Duenio).ToList())
      {
        if (e.TieneBuff("Aterrorizado") || !Batalla.TiradaSalvacion(e, 3, dc)) continue;
        e.AplicarBuff(new SimBuff { Nombre = "Aterrorizado", EsDebuff = true, Duracion = 2 }
          .Con(Stat.Ataque, -2).Con(Stat.APMax, -(1 + (n == 4 ? 1 : 0))).Con(Stat.TSMental, -2));
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
